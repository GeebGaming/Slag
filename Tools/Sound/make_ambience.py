"""Makes Slag Bowl's arena ambience: the crowd (murmur, roar, cheers, groan) and one background loop per arena. Everything is synthesized here, no samples from elsewhere.
Run with Blender's Python (it has numpy):  blender -b --factory-startup --python-exit-code 1 -P Tools/Sound/make_ambience.py
Loops wrap round: every filter is circular and every event that runs past the end carries on at the start, so there is no seam. SFX_OUT writes somewhere else first."""
import os, wave
import numpy as np
SR = 44100
OUT = os.environ.get('SFX_OUT', os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'SlagBowl', 'Resources', 'Sfx'))

def save(n, a, rms, peak=.95):
    a = a * rms / np.sqrt((a ** 2).mean()); a = np.tanh(a / peak) * peak  # soft limit, so loud moments do not clip
    with wave.open(os.path.join(OUT, n + '.wav'), 'wb') as w:
        w.setnchannels(a.shape[1]); w.setsampwidth(2); w.setframerate(SR); w.writeframes((a * 32767).astype('<i2').tobytes())
    print('SAVED %-16s %5.2f s  rms %.3f  peak %.2f' % (n, len(a) / SR, np.sqrt((a ** 2).mean()), np.abs(a).max()), flush=True)
def shape(x, gain): return np.fft.irfft(np.fft.rfft(x, axis=0) * gain(np.fft.rfftfreq(len(x), 1 / SR)).reshape((-1,) + (1,) * (x.ndim - 1)), len(x), axis=0)
def lp(x, f, o=2): return shape(x, lambda q: 1 / np.sqrt(1 + (q / f) ** (2 * o)))
def hp(x, f, o=2): return shape(x, lambda q: 1 / np.sqrt(1 + (f / np.maximum(q, 1e-3)) ** (2 * o)))
def add(x, s, at, pan=0):
    """Adds a mono sound at a sample, wrapping round the end."""
    k = (at + np.arange(len(s))) % len(x); a = (pan + 1) * np.pi / 4; x[k, 0] += s * np.cos(a); x[k, 1] += s * np.sin(a)
def slow(rng, n, period, lo, hi):
    """A smooth random curve that joins up with itself."""
    m = max(3, int(round(n / SR / period))); p = rng.uniform(lo, hi, m); u = np.arange(n) * m / n; i = u.astype(int); f = u - i; f = f * f * (3 - 2 * f); return p[i % m] * (1 - f) + p[(i + 1) % m] * f
def room(x, rng, secs, wet, cut=2600):
    """The echo of a big open bowl."""
    n = len(x); t = np.arange(min(n, int(secs * 3 * SR))) / SR; out = x.copy()
    for c in range(2): h = np.zeros(n); h[:len(t)] = rng.normal(0, 1, len(t)) * np.exp(-t * 6.9 / secs) * np.minimum(1, t / .04); h = lp(h, cut, 1); h /= np.sqrt((h ** 2).sum()); out[:, c] += wet * np.fft.irfft(np.fft.rfft(x.mean(1)) * np.fft.rfft(h), n)
    return out

VOWELS = {'ah': [(760, 1), (1220, .6), (2600, .22), (3600, .1)], 'oh': [(480, 1), (850, .55), (2500, .09), (3300, .04)], 'eh': [(560, 1), (1800, .45), (2550, .25), (3700, .1)], 'oo': [(330, 1), (760, .3), (2300, .04), (3200, .02)], 'ay': [(620, 1), (1650, .5), (2500, .28), (3500, .12)]}
def vowel(x, v, scale=1.0): return shape(x, lambda q: (np.maximum(q, 20) / 500) ** .75 * sum(a / (1 + ((q - f * scale) / (60 + f * .07)) ** 2) for f, a in VOWELS[v]))  # the tilt gives far voices back their edge
def voice(rng, secs, f0, rise, fall, shake):
    """The raw buzz of one throat: pitch climbs, holds and drops, with a rough edge when shouting."""
    n = int(secs * SR); u = np.linspace(0, 1, n); f = f0 * (1 + rise * np.minimum(1, u * 5) - fall * np.maximum(0, u - .55) / .45) * (1 + shake * np.interp(np.arange(n), np.arange(0, n + 900, 900), rng.normal(0, 1, len(np.arange(0, n + 900, 900))))) * (1 + .012 * np.sin(2 * np.pi * rng.uniform(4.5, 6.5) * u * secs + rng.uniform(0, 6)))
    p = np.cumsum(f) / SR + rng.uniform(); p -= np.floor(p); x = np.where(p < .62, np.sin(np.pi * p / .62) ** 2, 0) - .31  # an open, then a closed throat
    x = np.diff(x, prepend=x[0]) * SR / f / 6 + rng.normal(0, .10, n); return x
def shouts(rng, n, count, secs, f0, vowels, rise=.12, fall=.25, shake=.012, when=None, attack=.09):
    """Many people calling out, each on their own, spread across the stands."""
    out = np.zeros((n, 2))
    for v in vowels:
        for size in (.92, 1.08):
            b = np.zeros((n, 2))
            for _ in range(max(1, count // len(vowels) // 2)):
                s = rng.uniform(*secs); x = voice(rng, s, np.exp(rng.uniform(np.log(f0[0]), np.log(f0[1]))), rise * rng.uniform(.3, 1.6), fall * rng.uniform(.3, 1.4), shake); u = np.arange(len(x)) / SR
                x *= np.minimum(1, u / attack) * np.minimum(1, (s - u) / (s * .45)) * rng.uniform(.25, 1) ** 1.5; add(b, x, int(rng.integers(n) if when is None else when(rng) * SR), rng.uniform(-.9, .9))
            out += vowel(b, v, size)
    return out
def talk(rng, n, count):
    """Conversation: runs of short syllables, too many at once to follow a word."""
    names = list(VOWELS); banks = {v: np.zeros((n, 2)) for v in names}
    for _ in range(count):
        f = np.exp(rng.uniform(np.log(95), np.log(235))); at = int(rng.integers(n)); pan = rng.uniform(-.9, .9); loud = rng.uniform(.3, 1)
        for _ in range(rng.integers(5, 14)):
            s = rng.uniform(.09, .24); x = voice(rng, s, f * rng.uniform(.88, 1.2), .05, .1, .006); x *= np.sin(np.linspace(0, np.pi, len(x))) ** .7 * loud * rng.uniform(.5, 1); add(banks[names[rng.integers(5)]], x, at % n, pan); at += int((s + rng.uniform(0, .06)) * SR)
    return sum(vowel(b, v) for v, b in banks.items())
def claps(rng, n, rate, when=None):
    x = np.zeros((n, 2)); hits = [(lambda t: rng.normal(0, 1, len(t)) * np.exp(-t * d) * np.minimum(1, t / .0006))(np.arange(int(.03 * SR)) / SR) for d in (190, 260, 340)]
    for _ in range(int(rate * n / SR)): add(x, hits[rng.integers(3)] * rng.uniform(.15, 1) ** 2, int(rng.integers(n) if when is None else when(rng) * SR), rng.uniform(-1, 1))
    return shape(x, lambda q: np.exp(-(np.log2(np.maximum(q, 1) / 1350) / 1.1) ** 2))
def whistle(rng):
    s = rng.uniform(.5, 1); t = np.arange(int(s * SR)) / SR; k = t / s; f = rng.uniform(1900, 2500) * (1 + .28 * np.sin(np.pi * np.minimum(1, k * 1.4)) - .1 * k); return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * k) ** .6
def unit(x): return x / np.sqrt((x ** 2).mean())

def crowd():
    r = np.random.default_rng(11); n = 12 * SR
    x = unit(talk(r, n, 420)) + .34 * unit(shouts(r, n, 60, (.4, 1.2), (150, 330), ['ah', 'eh', 'oh', 'ay'])) + .10 * unit(claps(r, n, 26)); save('amb_crowd', lp(hp(room(x, r, 1.5, .9), 130), 3600, 1), .11)
    n = 9 * SR; x = unit(shouts(r, n, 760, (.9, 2.6), (170, 420), ['ah', 'eh', 'ay', 'ah', 'oh'], .2, .2, .02)) + .30 * unit(claps(r, n, 420)) + .32 * unit(vowel(r.normal(0, 1, (n, 2)), 'ah'))
    for _ in range(7): add(x, whistle(r) * r.uniform(.25, .6), int(r.integers(n)), r.uniform(-.8, .8))
    save('amb_crowd_roar', lp(hp(room(x, r, 1.6, .8), 150), 5200, 1), .15)
    # one-shots: everyone jumps up together, then it thins out
    for i in range(3):
        n = int(4.6 * SR); on = lambda q: .05 + abs(q.normal(0, .16)) + q.exponential(.35); x = unit(shouts(r, n, 420, (.8, 2.4), (180, 440), [['ah', 'eh', 'ah'], ['ay', 'ah', 'eh'], ['oh', 'ah', 'ay']][i], .28, .25, .02, lambda q: min(on(q), 2.1), .12)) + .28 * unit(claps(r, n, 300, lambda q: min(.4 + q.exponential(.9), 4.4)))
        for _ in range(2 + i): add(x, whistle(r) * r.uniform(.3, .7), int(r.uniform(.3, 2.4) * SR), r.uniform(-.8, .8))
        t = np.arange(n) / SR; x = room(x, r, 1.3, .7) * (np.minimum(1, t / .05) * np.minimum(1, (4.6 - t) / 1.4))[:, None]; save('crowd_cheer' + ('' if i == 0 else '_%d' % (i + 1)), lp(hp(x, 150), 5600, 1), .15)
    n = int(3.2 * SR); t = np.arange(n) / SR; x = unit(shouts(r, n, 420, (1.1, 2.1), (120, 300), ['oh', 'oo', 'oh'], .10, .42, .01, lambda q: .05 + abs(q.normal(0, .12)), .16)); x = room(x, r, 1.4, .8) * (np.minimum(1, t / .05) * np.minimum(1, (3.2 - t) / 1.2))[:, None]; save('crowd_groan', lp(hp(x, 110), 3000, 1), .14)

def gusts(r, n, period, lo, hi): return np.stack([slow(r, n, period, lo, hi)] * 2, 1) * np.stack([slow(r, n, period * .6, .8, 1.2) for _ in range(2)], 1)
def wind(r, n, period, low, whine):
    x = unit(shape(r.normal(0, 1, (n, 2)), lambda q: np.maximum(q, 40) ** -.9 / (1 + (q / 900) ** 2))) * gusts(r, n, period, .35, 1.5)
    # the whistle: narrow bands that open as the gust rises
    for f, a in low: x += a * unit(shape(r.normal(0, 1, (n, 2)), lambda q: 1 / (1 + ((q - f) / (f * .07)) ** 2))) * gusts(r, n, period, 0, 1) ** 2 * whine
    return hp(x, 45)
def yard():   # wind through a scrapyard: gusts, loose sheet metal, a creaking chain
    r = np.random.default_rng(5); n = 16 * SR; x = wind(r, n, 3.2, [(330, .5), (520, .4), (810, .22)], .8)
    for _ in range(5):
        at = int(r.integers(n)); pan = r.uniform(-.9, .9)
        for k in range(r.integers(2, 6)): t = np.arange(int(.9 * SR)) / SR; f = r.uniform(170, 420); add(x, sum(np.sin(2 * np.pi * f * m * t + r.uniform(0, 6)) * np.exp(-t * (5 + 3 * m)) / m for m in (1, 2.76, 5.4, 8.9)) * r.uniform(.12, .4) * np.minimum(1, t / .002), at + int(k * r.uniform(.12, .3) * SR), pan)
    for _ in range(3): s = r.uniform(.7, 1.3); t = np.arange(int(s * SR)) / SR; f = r.uniform(380, 620) * (1 + .3 * np.sin(np.pi * t / s)) + 14 * np.sin(2 * np.pi * 23 * t); p = np.cumsum(f) / SR; add(x, (2 * (p % 1) - 1) * np.sin(np.pi * t / s) ** 2 * .10, int(r.integers(n)), r.uniform(-.9, .9))
    save('amb_yard', lp(room(x, r, 1.2, .35), 5200, 1), .10)
def pier():   # swell against the quay, a bell buoy, gulls, a ship far off
    r = np.random.default_rng(6); n = 16 * SR; x = .45 * wind(r, n, 4, [(420, .3)], .5)
    for i in range(4): t = np.arange(int(5.5 * SR)) / SR; e = (t / 1.5) ** 2 * np.exp(2 * (1 - t / 1.5)); w = lp(r.normal(0, 1, len(t)), 1500 + 500 * (i % 2), 1); add(x, w / w.std() * e * r.uniform(.8, 1.3), int((i * 4 + r.uniform(-.5, .5)) * SR), r.uniform(-.6, .6))
    for at, g in ((2.1, .3), (4.0, .22), (10.4, .28), (12.6, .18)): t = np.arange(int(3 * SR)) / SR; add(x, sum(np.sin(2 * np.pi * 523 * m * t) * np.exp(-t * (1.4 + m)) * a for m, a in ((1, 1), (2.0, .5), (2.41, .5), (3.9, .25))) * g * np.minimum(1, t / .002), int(at * SR), .5)
    for at in (6.3, 7.0, 7.5, 14.1, 14.7): s = r.uniform(.3, .55); t = np.arange(int(s * SR)) / SR; k = t / s; f = 1500 * (1 + .35 * np.sin(np.pi * k) - .3 * k) * r.uniform(.9, 1.1); p = 2 * np.pi * np.cumsum(f) / SR; add(x, (np.sin(p) + .6 * np.sin(2 * p) + .3 * np.sin(3 * p)) * np.sin(np.pi * k) ** .5 * .16, int(at * SR), -.6)
    t = np.arange(int(4.5 * SR)) / SR; add(x, sum(np.sin(2 * np.pi * 87 * m * t) / m ** 1.2 for m in range(1, 9)) * np.minimum(1, t / .5) * np.minimum(1, (4.5 - t) / 1.2) * .24, int(8.2 * SR), .3); save('amb_pier', lp(room(x, r, 1.8, .5), 5000, 1), .10)
def city():   # the hum of a town that carries on without you: traffic, a siren going away, air units
    r = np.random.default_rng(7); n = 16 * SR; x = unit(shape(r.normal(0, 1, (n, 2)), lambda q: np.maximum(q, 50) ** -1.1 / (1 + (q / 1200) ** 2))) * gusts(r, n, 3, .7, 1.15); t = np.arange(n) / SR
    for m, a in ((1, .16), (2, .12), (3, .05), (4, .04)): x += a * np.sin(2 * np.pi * 60 * m * t)[:, None]
    for i in range(6): s = r.uniform(2.6, 4.5); u = np.arange(int(s * SR)) / SR; w = lp(r.normal(0, 1, len(u)), 900, 1); add(x, w / w.std() * np.sin(np.pi * u / s) ** 3 * r.uniform(.5, 1), int((i * 2.7 + r.uniform(0, 1)) * SR), r.uniform(-.8, .8))
    s = 8; u = np.arange(s * SR) / SR; f = 760 + 230 * np.sin(2 * np.pi * u / 3.6); p = 2 * np.pi * np.cumsum(f * (1 - .006 * u)) / SR; add(x, lp((np.sin(p) + .35 * np.sin(3 * p)), 1300, 2) * np.sin(np.pi * u / s) ** 2 * .15, int(5 * SR), -.5)
    for at in (1.4, 1.75, 11.2): u = np.arange(int(.24 * SR)) / SR; add(x, sum(np.sin(2 * np.pi * f * m * u) / m for f in (392, 494) for m in (1, 2, 3)) * np.sin(np.pi * u / .24) ** .4 * .08, int(at * SR), .7)
    save('amb_city', lp(room(x, r, 1.6, .5), 4200, 1), .09)
def vale():   # a breeze in leaves and songbirds
    r = np.random.default_rng(8); n = 16 * SR; x = .5 * wind(r, n, 3.6, [], 0) + .5 * unit(shape(r.normal(0, 1, (n, 2)), lambda q: np.exp(-(np.log2(np.maximum(q, 1) / 3200) / .9) ** 2))) * gusts(r, n, 2.6, .15, .9)
    for _ in range(11):
        at = int(r.integers(n)); pan = r.uniform(-.9, .9); base = r.uniform(2600, 4300); g = r.uniform(.1, .35); up = r.uniform(-.25, .3)
        for k in range(r.integers(2, 8)): s = r.uniform(.05, .14); u = np.arange(int(s * SR)) / SR; f = base * r.uniform(.94, 1.08) * (1 + up * u / s); add(x, np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * u / s) ** .8 * g, at, pan); at += int((s + r.uniform(.03, .09)) * SR)
    save('amb_vale', room(x, r, 1.3, .35), .08)
if __name__ == '__main__': crowd(); yard(); pier(); city(); vale()
