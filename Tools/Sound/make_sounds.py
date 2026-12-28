"""Makes Slag Bowl's layered engines, sound variations and battle music. Everything is synthesized here, no samples from elsewhere.
Run with Blender's Python (it has numpy):  blender -b --factory-startup --python-exit-code 1 -P Tools/Sound/make_sounds.py -- engines|hits|gunhits|music_battle_2|music_battle_3|music_boss|music_finale
Variations are built on the original effect, so name.wav must stay; name_2.wav, name_3.wav ... are picked at random by AudioMan."""
import sys, os, wave
import numpy as np
SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'SlagBowl', 'Resources', 'Sfx')

TO = os.environ.get('SFX_OUT', OUT)  # write somewhere else first when the game is being played

def load(n):
    with wave.open(os.path.join(OUT, n + '.wav')) as w:
        a = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(float) / 32768
        return a.reshape(-1, w.getnchannels()).mean(1)
def save(n, a, peak=.9):
    a = np.asarray(a); a = a * peak / np.abs(a).max(); ch = 1 if a.ndim == 1 else a.shape[1]
    with wave.open(os.path.join(TO, n + '.wav'), 'wb') as w:
        w.setnchannels(ch); w.setsampwidth(2); w.setframerate(SR); w.writeframes((a * 32767).astype('<i2').tobytes())
    print('SAVED %-20s %5.2f s  rms %.3f' % (n, len(a) / SR, np.sqrt((a ** 2).mean())), flush=True)
def shape(x, gain, circular=False):
    """Filters x with gain(freqs). Circular keeps a loop seamless."""
    n = len(x) if circular else len(x) + SR // 2; X = np.fft.rfft(x, n); return np.fft.irfft(X * gain(np.fft.rfftfreq(n, 1 / SR)), n)[:len(x)]
def lp(x, f, o=2, c=False): return shape(x, lambda q: 1 / np.sqrt(1 + (q / f) ** (2 * o)), c)
def hp(x, f, o=2, c=False): return shape(x, lambda q: 1 / np.sqrt(1 + (f / np.maximum(q, 1e-3)) ** (2 * o)), c)
def bell(x, f, db, w=.5, c=False): return shape(x, lambda q: 10 ** (db / 20 * np.exp(-(np.log2(np.maximum(q, 1) / f) / w) ** 2)), c)
def speed(x, r): return np.interp(np.arange(0, len(x) - 1, r), np.arange(len(x)), x)
def T(s): return np.arange(int(s * SR)) / SR
def fit(x, n): return np.pad(x, (0, max(0, n - len(x))))[:n]
def mix(*l): n = max(len(x) for x in l); return sum(fit(x, n) for x in l)
def at(x, s): return np.concatenate([np.zeros(int(s * SR)), x])
def fade(x, s=.03): k = min(len(x), int(s * SR)); x = x.copy(); x[-k:] *= np.linspace(1, 0, k); return x

# ---- engines: a loop is a whole number of engine cycles, so it has no seam
def engine(name, rng, fire, cyl, uneven, body, bright, grit, secs=2.0):
    cycles = round(fire / cyl * secs); n = int(secs * SR); f = cycles * cyl / secs; t = np.arange(n); x = np.zeros(n)
    gap = 1 + uneven * np.array([(-1) ** i * (.6 + .4 * (i % 3) / 2) for i in range(cyl)]); gap -= gap.mean() - 1
    place = np.concatenate([[0], np.cumsum(gap)[:-1]]) / cyl; loud = 1 + uneven * 1.2 * np.sin(np.arange(cyl) * 2.4)
    for c in range(cycles):
        for i in range(cyl):
            p = int(((c + place[i]) / cycles) * n) % n; k = (np.arange(int(SR / f * 1.6)) + p) % n; u = np.arange(len(k)) / SR
            x[k] += loud[i] * (1 + rng.normal(0, .05)) * np.exp(-u * f * 3.2) * np.sin(2 * np.pi * f * 1.05 * u)
    noise = rng.normal(0, 1, n); env = np.maximum(0, x) / np.abs(x).max(); hiss = lp(hp(noise, 500, 1, True), bright * 1.6, 1, True) * env
    x = x / np.abs(x).max() + hiss * grit
    for q, db in body: x = bell(x, q, db, .45, True)
    x = shape(np.tanh(x * 2.2), lambda q: np.maximum(q, 30) ** .85 / 100, True); x = hp(lp(x, bright * .6, 3, True), 45, 2, True); x = np.tanh(x / np.sqrt((x ** 2).mean()) * .55); save(name, x)
def engines():
    r = np.random.default_rng(7)
    engine('engine_light_low', r, 72, 4, .05, [(180, 6), (520, 5), (1400, 3)], 2600, .35); engine('engine_light_high', r, 150, 4, .03, [(320, 5), (900, 7), (2300, 5)], 5200, .5)
    engine('engine_mid_low', r, 54, 8, .26, [(95, 7), (260, 6), (700, 3)], 1900, .4); engine('engine_mid_high', r, 116, 8, .16, [(170, 6), (480, 6), (1500, 4)], 3800, .55)
    engine('engine_heavy_low', r, 38, 6, .16, [(65, 8), (150, 6), (900, 5)], 1500, .8); engine('engine_heavy_high', r, 80, 6, .10, [(110, 7), (300, 5), (1200, 5)], 2800, .9)

# ---- hits
def metal(rng, secs, lo, hi, count, decay):
    t = T(secs); x = np.zeros(len(t))
    for f in np.exp(rng.uniform(np.log(lo), np.log(hi), count)): x += np.sin(2 * np.pi * f * t + rng.uniform(0, 6)) * np.exp(-t * decay * (f / lo) ** .45 * rng.uniform(.7, 1.5)) * (lo / f) ** .35
    return x / np.abs(x).max()
def boom(f0, f1, secs, d): t = T(secs); return np.sin(2 * np.pi * np.cumsum(f1 + (f0 - f1) * np.exp(-t * 22)) / SR) * np.exp(-t * d)
def burst(rng, secs, d, lo, hi): return hp(lp(rng.normal(0, .35, int(secs * SR)), hi), lo) * np.exp(-T(secs) * d)
def bits(rng, secs, n, lo, hi):
    x = np.zeros(int(secs * SR))
    for s in rng.uniform(.05, secs * .75, n) ** 1.15: p = metal(rng, .16, rng.uniform(lo, hi), hi * 2.2, 5, 34) * rng.uniform(.1, .5) * (1 - s / secs); x += fit(at(p, s), len(x))
    return x
def hits():
    r = np.random.default_rng(23); c = load('crash')
    save('crash_2', fade(np.tanh(1.9 * mix(speed(c, .88) * .8, metal(r, .7, 260, 3200, 22, 11) * .45, boom(120, 48, .3, 13) * .6))))
    save('crash_3', fade(np.tanh(2.2 * mix(hp(speed(c, 1.12), 160) * .8, bits(r, .8, 9, 900, 3200) * .8, burst(r, .2, 26, 900, 9000) * .8))))
    save('crash_4', fade(np.tanh(2 * mix(bell(c, 420, 7) * .6, metal(r, .8, 170, 2100, 26, 9) * .5, burst(r, .35, 15, 200, 3000)))))
    for i, (sp, lo) in enumerate([(.72, 120), (.64, 95), (.8, 145)]):
        t = T(1.7); groan = np.sin(2 * np.pi * np.cumsum(lo * 1.7 * (1 - .22 * t) + 9 * np.sin(2 * np.pi * 6 * t)) / SR) * np.exp(-t * 4.2) * .22
        save('crash_big' + ('' if i == 0 else '_%d' % (i + 1)), fade(np.tanh(2.6 * mix(speed(c, sp) * .8, boom(135, 36, .8, 6.5) * 1.1, metal(r, 1.5, lo, 2600, 34, 5) * .5, at(burst(r, .5, 9, 300, 6500), .02) * .9, at(bits(r, 1.4, 20, 700, 3600), .1) * 1.0, lp(np.sign(groan) * np.abs(groan) ** .6, 900) * .4)), .25))
    m = load('mg')
    for i, (s, a, db) in enumerate([(.95, 380, 4), (1.05, 1100, 4), (.9, 2300, 5)]): save('mg_%d' % (i + 2), fade(np.tanh(mix(bell(speed(m, s), a, db), burst(r, .05, 90, 1500, 11000) * .6, boom(150, 70, .09, 40) * .4)), .02), .85)
    e = load('explosion')
    for i, (s, q) in enumerate([(.9, 5), (1.1, 12)]): save('explosion_%d' % (i + 2), fade(np.tanh(mix(speed(e, s), boom(95 - 15 * i, 32, 1.1, 5) * .7, at(burst(r, 1.5, 3.2, 90, 1500 + 900 * i), .06) * .6, at(bits(r, 1.8, q, 500, 2600), .3) * .5)), .3))
    b = load('explosion_big'); save('explosion_big_2', fade(np.tanh(mix(speed(b, .91), at(boom(80, 27, 1.4, 3.4), .07) * .7, at(burst(r, 2.4, 2.1, 60, 1100), .15) * .7, at(bits(r, 2.6, 22, 420, 2400), .4) * .6)), .5))
    g = load('clang')
    for i, (s, l) in enumerate([(.9, 330), (1.13, 510)]): save('clang_%d' % (i + 2), fade(mix(speed(g, s) * .75, metal(r, 1.6, l, 4200, 16, 4.5) * .4, burst(r, .06, 60, 1500, 9000) * .5), .3))
    h = load('hit')
    for i, s in enumerate([.9, 1.13]): save('hit_%d' % (i + 2), fade(mix(speed(h, s), burst(r, .05, 80, 1800, 9000) * .25), .02), .7)
    for n, s in [('cannon', .92), ('rocket', .93), ('smash', 1.1), ('smash', .9), ('panel', .88), ('panel', 1.13), ('tirepop', .9), ('rotary', .93), ('twin', 1.07)]:
        k = 2 if (n, s) in [('cannon', .92), ('rocket', .93), ('smash', 1.1), ('panel', .88), ('tirepop', .9), ('rotary', .93), ('twin', 1.07)] else 3
        x = load(n); save('%s_%d' % (n, k), fade(np.tanh(mix(bell(speed(x, s), 300 if s < 1 else 1800, 4), burst(r, .07, 50, 700, 7000) * .3)), .04), .88)

# ---- the player's shots landing: a dry metal tick for bullets, a deeper knock for big guns, a glassy ping when a shield takes it, and a crunch for a wreck
def gunhits():
    r = np.random.default_rng(57)
    for i, (lo, f) in enumerate([(1500, 430), (1750, 480), (1320, 390), (1950, 455)]):
        save('gun_hit' + ('' if i == 0 else '_%d' % (i + 1)), fade(np.tanh(1.8 * mix(metal(r, .13, lo * 1.3, 7200, 9, 30) * 1.1, boom(f, 170, .07, 55) * .42, burst(r, .03, 130, 2500, 11000) * 1.5)), .03), .8)
    for i, lo in enumerate([420, 510]):
        save('gun_hit_big' + ('' if i == 0 else '_%d' % (i + 1)), fade(np.tanh(2.2 * mix(hp(metal(r, .34, lo * 1.6, 5200, 18, 12), 500) * 1.2, boom(230, 66, .24, 17) * .6, burst(r, .09, 42, 1400, 10000) * 1.7)), .08), .88)
    t = T(.17); save('gun_block', fade(mix(np.sin(2 * np.pi * np.cumsum(1500 + 900 * np.exp(-t * 30)) / SR) * np.exp(-t * 26), metal(r, .17, 2300, 6200, 7, 24) * .5, burst(r, .02, 160, 3000, 11000) * .5), .04), .7)
    save('gun_kill', fade(np.tanh(2.4 * mix(burst(r, .03, 120, 1500, 9000) * 1.2, at(mix(boom(185, 44, .5, 9.5) * .7, hp(metal(r, .6, 700, 5200, 24, 7), 500) * 1.2, burst(r, .16, 22, 1200, 9000) * 1.6), .045), at(bits(r, .55, 9, 1600, 4200) * 1.1, .08))), .15), .92)

# ---- liquid: the oil and sludge gush. A bubble is a short tone that rises as it nears the surface
def bubbles(rng, n, count, lo, hi, amp):
    x = np.zeros(n)
    for _ in range(count):
        f = np.exp(rng.uniform(np.log(lo), np.log(hi))); d = rng.uniform(.03, .09) * (400 / f) ** .4; u = np.arange(int(d * 4 * SR)) / SR
        b = np.sin(2 * np.pi * np.cumsum(f * (1 + u / d * rng.uniform(.1, .35))) / SR) * np.exp(-u / d) * np.minimum(1, u / .002) * amp * rng.uniform(.2, 1) * (lo / f) ** .3
        x[(rng.integers(n) + np.arange(len(b))) % n] += b
    return x
def gush():
    r = np.random.default_rng(41); n = int(2.4 * SR); t = np.arange(n) / SR; w = 2 * np.pi / 2.4
    throb = 1 + .28 * np.sin(w * 13 * t) + .2 * np.sin(w * 7 * t + 1) + .14 * np.sin(w * 29 * t + 2); body = lp(hp(r.normal(0, 1, n), 90, 1, True), 620, 1, True); body /= np.abs(body).max(); hiss = lp(hp(r.normal(0, 1, n), 1500, 1, True), 5200, 1, True); hiss /= np.abs(hiss).max()
    save('gush', np.tanh(1.7 * (body * throb + hiss * .22 * throb + bubbles(r, n, 210, 170, 1100, .55))), .85)
    n = int(.75 * SR); t = np.arange(n) / SR; s = lp(hp(r.normal(0, 1, n), 120), 1900, 1); s /= np.abs(s).max(); env = np.minimum(1, t / .012) * np.exp(-t * 5.5)
    save('gush_start', fade(np.tanh(2 * (s * env * 1.3 + fit(boom(150, 62, .3, 12), n) * .8 + bubbles(r, n, 26, 160, 800, .5) * np.exp(-t * 3))), .15), .88)

# ---- music
NOTE = lambda m: 440 * 2 ** ((m - 69) / 12)
class Song:
    def __init__(s, bpm, bars, seed): s.b = 60 / bpm; s.n = int(round(bars * 4 * s.b * SR)); s.bars = bars; s.r = np.random.default_rng(seed); s.bus = {}; s.cache = {}
    def put(s, bus, x, beat, vol=1, pan=0):
        o = s.bus.setdefault(bus, np.zeros((s.n, 2))); i = (int(beat * s.b * SR) + np.arange(len(x))) % s.n  # tails wrap round to the start, so it loops
        o[i, 0] += x * vol * np.sqrt((1 - pan) / 2) * 1.414; o[i, 1] += x * vol * np.sqrt((1 + pan) / 2) * 1.414
    def once(s, key, f):
        if key not in s.cache: s.cache[key] = f()
        return s.cache[key]
    def kick(s, b, v=1): s.put('drum', s.once('k', lambda: np.tanh(2 * mix(boom(190, 47, .32, 11), burst(s.r, .012, 200, 2500, 9000) * .9))), b, v * .95)
    def snare(s, b, v=1): s.put('drum', s.once('s', lambda: np.tanh(1.8 * mix(boom(260, 185, .16, 22) * .7, burst(s.r, .26, 15, 900, 9500) * 1.3, metal(s.r, .2, 380, 2400, 9, 22) * .25))), b, v * .72)
    def hat(s, b, v=1, op=False): s.put('drum', s.once('h%d' % op, lambda: burst(s.r, .3 if op else .06, 11 if op else 70, 7000, 15000)), b, v * .34, .25)
    def crash(s, b, v=1): s.put('drum', s.once('c', lambda: fade(burst(s.r, 2.2, 2.3, 3200, 14000) + metal(s.r, 2.2, 2100, 9000, 40, 2.2) * .15, .3)), b, v * .5, -.3)
    def tom(s, b, f, v=1): s.put('drum', s.once('t%d' % f, lambda: np.tanh(1.6 * mix(boom(f * 1.7, f, .4, 8), burst(s.r, .03, 90, 800, 5000) * .5))), b, v * .7, (f - 110) / 150)
    def anvil(s, b, v=1): s.put('drum', s.once('a', lambda: metal(s.r, .7, 620, 5200, 14, 8)), b, v * .3, .4)
    def saw(s, f, secs, det):
        t = T(secs); x = np.zeros(len(t)); top = int(min(40, 9000 / f))
        for d in det:
            p = s.r.uniform(0, 1)
            for k in range(1, top + 1): x += np.sin(2 * np.pi * k * (f * d * t + p)) / k
        return x / len(det)
    def amp(s, x, drive): return bell(hp(lp(np.tanh(np.tanh(bell(hp(x, 110, 1), 750, 5, .8) * drive) * 1.6), 4300, 3), 85), 2400, 4, .5)
    def chug(s, beat, m, beats, mute, v=1):
        for side in (-1, 1):
            def make():
                secs = beats * s.b * (.62 if mute else .97) + .03; t = T(secs); f = NOTE(m); d = 1 + side * .0016
                x = s.saw(f * d, secs, [1]) + .8 * s.saw(f * 1.4983 * d, secs, [1]) + (0 if mute else .6 * s.saw(f * 2 * d, secs, [1.001]))
                e = np.minimum(1, t / .003) * (np.exp(-t * 15) if mute else np.exp(-t * .8)); x = lp(x, 1500 if mute else 5200, 1) * e; return fade(s.amp(x, 5 if mute else 3.5), .025)
            s.put('gtr', s.once((m, beats, mute, side), make), beat, v * .42, side * .8)
    def bass(s, beat, m, beats, v=1):
        def make(): secs = beats * s.b * .95; t = T(secs); x = s.saw(NOTE(m), secs, [1, 1.004]) + .9 * np.sin(2 * np.pi * NOTE(m) * t); return fade(np.tanh(lp(x, 750, 1) * np.exp(-t * 1.5) * np.minimum(1, t / .004) * 2), .02)
        s.put('bass', s.once(('b', m, beats), make), beat, v * .5)
    def lead(s, beat, m, beats, v=1, bright=3200):
        def make(): secs = beats * s.b * .98; t = T(secs); x = s.saw(NOTE(m), secs, [.995, 1, 1.006]) * (1 + .0 * t); return fade(np.tanh(lp(x, bright, 2) * np.minimum(1, t / .012) * np.exp(-t * .9) * 1.6), .05)
        x = s.once(('l', m, beats, bright), make); s.put('lead', x, beat, v * .46, -.15)
        for e in (1, 2): s.put('lead', x, beat + .75 * e, v * .46 * .34 ** e, .5 * (-1) ** e)
    def pad(s, beat, ms, beats, v=1):
        for i, m in enumerate(ms):
            def make(): secs = beats * s.b + .5; t = T(secs); return lp(s.saw(NOTE(m), secs, [.994, 1, 1.007]), 1100, 2) * np.minimum(1, t / .5) * np.minimum(1, (secs - t) / .5)
            s.put('pad', s.once(('p', m, beats), make), beat, v * .19, (i - (len(ms) - 1) / 2) * .5)
    def bleep(s, beat, m, v=1, pan=0): s.put('lead', s.once(('q', m), lambda: lp(s.saw(NOTE(m), .16, [1, 1.01]), 2400, 2) * np.exp(-T(.16) * 20)), beat, v * .3, pan)
    def done(s, name):
        duck = np.ones(s.n); d = np.abs(s.bus['drum']).max(1); win = int(.03 * SR); d = shape(d, lambda q: 1 / (1 + (q / 9) ** 2), True); duck = 1 / (1 + 1.1 * np.maximum(0, d) / d.max())
        tot = s.bus['drum'] + sum(b * duck[:, None] for k, b in s.bus.items() if k != 'drum'); tot = np.stack([bell(shape(tot[:, i], lambda q: (np.clip(q, 60, 5000) / 60) ** .32, True), 70, -2, 1, True) for i in (0, 1)], 1); tot /= np.sqrt((tot ** 2).mean()); lo = .5
        g = lo
        for _ in range(12):  # turn up until it is as loud as the first battle song
            y = np.tanh(tot * g); y *= .85 / np.abs(y).max(); rms = np.sqrt((y ** 2).mean()); g *= (.31 / rms) ** .8 if rms < .31 else .97
        for k, b in s.bus.items(): print('  bus', k, round(float(np.sqrt((b ** 2).mean())), 3))
        save(name, y, .85)
    def drums(s, bar, kicks, snares, hats=8, fill=False):
        b = bar * 4
        for k in kicks: s.kick(b + k)
        for k in snares: s.snare(b + k)
        for i in range(hats): s.hat(b + i * 4 / hats, .8 if i % 2 else 1, hats == 8 and i % 8 == 7)
        if fill:
            for i, f in enumerate([170, 170, 130, 130, 95, 95, 75, 75]): s.tom(b + 2 + i * .25, f, .7 + .04 * i)
    def riff(s, bar, root, pat, v=1):
        for p, off, ln, mute in pat: s.chug(bar * 4 + p, root + off, ln, mute, v); s.bass(bar * 4 + p, root + off - 12, ln, v)

def music_battle_2():  # act 2: faster, dockside and mean, D minor
    s = Song(150, 28, 2); D = 38
    a = [(0, 0, .5, 1), (.5, 0, .5, 1), (1, 0, .25, 1), (1.25, 0, .25, 1), (1.5, 3, .5, 0), (2, 0, .5, 1), (2.5, 0, .25, 1), (2.75, 0, .25, 1), (3, 5, .5, 0), (3.5, 6, .5, 0)]
    b = a[:7] + [(2.75, 0, .25, 1), (3, 3, .5, 0), (3.5, 1, .5, 0)]
    for bar in range(28):
        sec = bar // 4; brk = sec == 4
        if brk:  # half-time breather
            s.pad(bar * 4, [50, 57, 60 if bar % 2 else 58], 4, 1.4); s.drums(bar, [0, 2.5], [2], 4, bar % 4 == 3); s.bass(bar * 4, D - 12, 2); s.bass(bar * 4 + 2, D - 12 + (3 if bar % 2 else -2), 2)
            for i in range(8): s.bleep(bar * 4 + i * .5, [62, 65, 69, 74, 72, 69, 65, 62][i] + (0 if bar % 2 == 0 else -2), .8, (-1) ** i * .5)
            continue
        if sec in (2, 6):  # chorus: open chords and a tune
            for i, o in enumerate([0, 0, 8 - 12, 10 - 12] if bar % 4 < 2 else [3, 3, -2, 1]):
                s.chug(bar * 4 + i, D + o, 1, 0); s.bass(bar * 4 + i, D + o - 12, .5); s.bass(bar * 4 + i + .5, D + o - 12, .5)
            for p, m, l in [[(0, 74, 1.5), (1.5, 72, .5), (2, 70, 1), (3, 69, 1)], [(0, 65, 1.5), (1.5, 67, .5), (2, 69, 2)], [(0, 77, 1.5), (1.5, 76, .5), (2, 74, 1), (3, 72, 1)], [(0, 70, 1), (1, 69, 1), (2, 67, 1), (3, 64, 1)]][bar % 4]: s.lead(bar * 4 + p, m, l)
            s.drums(bar, [0, .5, 1.5, 2, 2.5, 3.5], [1, 3], 8, bar % 4 == 3)
        else:
            s.riff(bar, D, b if bar % 2 else a); s.drums(bar, [0, .5, 1.25, 1.5, 2, 2.5, 3.5], [1, 3], 16 if sec % 2 else 8, bar % 4 == 3)
            if sec in (1, 3, 5):
                for i in range(4): s.anvil(bar * 4 + i + .5, .7)
        if bar % 4 == 0: s.crash(bar * 4)
    s.done('music_battle_2')

def music_battle_3():  # act 3: city at night, sequencer and guitars, E minor
    s = Song(144, 28, 3); E = 40; seq = [0, 12, 7, 12, 3, 12, 10, 12, 0, 12, 7, 15, 3, 14, 10, 12]; roots = [0, 0, -4, -2]
    for bar in range(28):
        sec = bar // 4; o = roots[bar % 4]; B = bar * 4
        for i in range(16): s.bleep(B + i * .25, 52 + o + seq[i], .75 if sec in (2, 6) else 1, .45 * np.sin(i * .8 + bar))
        if sec == 4: s.pad(B, [52 + o, 59 + o, 64 + o], 4, 1.4); s.drums(bar, [0, 1, 2, 3], [], 8, bar % 4 == 3); s.bass(B, E + o - 12, 3); continue
        if sec in (2, 6):
            s.pad(B, [64 + o, 67 + o if o == 0 else 68 + o, 71 + o], 4, .8); s.chug(B, E + o, 2, 0); s.chug(B + 2, E + o, 1.5, 0); s.chug(B + 3.5, E + o, .5, 1)
            for p, m, l in [[(0, 71, 1), (1, 74, .5), (1.5, 76, 2.5)], [(0, 79, 1), (1, 78, .5), (1.5, 74, 2.5)], [(0, 76, 1.5), (1.5, 74, .5), (2, 72, 2)], [(0, 74, 1), (1, 72, 1), (2, 71, 2)]][bar % 4]: s.lead(B + p, m, l, 1.1, 4200)
        elif sec: s.riff(bar, E + o, [(0, 0, .75, 0), (.75, 0, .25, 1), (1, 0, .25, 1), (1.25, 0, .25, 1), (1.5, 0, .5, 0), (2.25, 0, .25, 1), (2.5, 0, .25, 1), (2.75, 0, .25, 1), (3, 3, .5, 0), (3.5, 2, .5, 0)])
        if sec in (0, 2, 6):
            for i in range(8): s.bass(B + i * .5, E + o - 12 + (12 if i % 4 == 3 else 0), .5)
        s.drums(bar, [0, 1, 2, 3] + ([2.5, 3.5] if sec % 2 else []), [1, 3], 16, bar % 4 == 3)
        if bar % 4 == 0: s.crash(B)
    s.done('music_battle_3')

def music_boss():  # heavy stomp, C minor with a flat second
    s = Song(112, 24, 4); C = 36; a = [(0, 0, 1, 0), (1, 0, .25, 1), (1.25, 0, .25, 1), (1.5, 1, .5, 0), (2, 0, .75, 0), (2.75, 0, .25, 1), (3, 6, .5, 0), (3.5, 5, .5, 0)]; b = [(0, 0, .5, 0), (.5, 0, .25, 1), (.75, 0, .25, 1), (1, 3, .5, 0), (1.5, 0, .25, 1), (1.75, 0, .25, 1), (2, 1, 1, 0), (3, 0, .25, 1), (3.25, 0, .25, 1), (3.5, -1, .5, 0)]
    for bar in range(24):
        sec = bar // 4; B = bar * 4
        if sec == 3:  # drums and dread
            s.pad(B, [36, 43, 49 if bar % 2 else 48], 4, 1.8)
            for i in range(16):
                if i % 16 in (0, 3, 6, 8, 11, 14): s.tom(B + i * .25, [75, 95, 75, 75, 130, 95][(0, 3, 6, 8, 11, 14).index(i)], .95)
            for i in range(4): s.anvil(B + i, 1)
            s.kick(B); s.kick(B + 2); s.bass(B, C - 12 + 12, 3.5); continue
        s.riff(bar, C, b if bar % 2 else a); s.drums(bar, [0, .75, 1.5, 2, 2.75, 3.5] if sec != 5 else [i * .25 for i in range(16)], [1, 3], 8, bar % 4 == 3); s.anvil(B + 1, .8); s.anvil(B + 3, .8)
        if sec in (1, 4, 5): s.pad(B, [60, 63, 67] if bar % 2 == 0 else [61, 65, 68], 4, 1.3)
        if sec in (2, 5):
            for p, m, l in [[(0, 72, 1.5), (1.5, 73, .5), (2, 72, 2)], [(0, 68, 1), (1, 67, 1), (2, 66, 2)], [(0, 75, 1.5), (1.5, 73, .5), (2, 72, 2)], [(0, 73, 1), (1, 72, 1), (2, 71, 2)]][bar % 4]: s.lead(B + p, m, l, 1.1, 2600)
        if bar % 2 == 0: s.crash(B, .9)
    s.done('music_boss')

def music_finale():  # THE MELTER: the boss stomp at full speed, a step up
    s = Song(160, 32, 5); D = 38; g = [(i * .5, 0, .25, 1) for i in range(8)] + [(i * .5 + .25, 0, .25, 1) for i in range(8)]
    for bar in range(32):
        sec = bar // 4; B = bar * 4; o = [0, 1, 0, -2][bar % 4] if sec % 2 == 0 else [0, 0, 3, 1][bar % 4]
        if sec == 4:
            s.pad(B, [50 + o, 57 + o, 62 + o], 4, 1.7); s.drums(bar, [0, 1.5, 2.5], [2], 4, bar % 4 == 3); s.chug(B, D + o, 4, 0); s.bass(B, D + o - 12, 4)
            s.lead(B, [74, 75, 77, 81][bar % 4], 4, 1.2, 2400); s.crash(B, .7); continue
        if sec in (2, 3, 6, 7):
            for i in range(2): s.chug(B + i * 2, D + o, 1.5, 0); s.chug(B + i * 2 + 1.5, D + o, .5, 1)
            for i in range(8): s.bass(B + i * .5, D + o - 12, .5)
            s.pad(B, [62 + o, 65 + o, 69 + o], 4, 1.1)
            for p, m, l in [[(0, 74, 1), (1, 77, 1), (2, 81, 2)], [(0, 82, 1.5), (1.5, 81, .5), (2, 79, 2)], [(0, 81, 1), (1, 77, 1), (2, 74, 2)], [(0, 76, 1), (1, 77, 1), (2, 73, 2)]][bar % 4]: s.lead(B + p, m + (12 if sec == 7 and bar % 4 == 2 else 0), l, 1.1, 3800)
        else:
            s.riff(bar, D + o, g[:6] + g[8:14] + [(3, 6, .5, 0), (3.5, 5, .5, 0)])
        s.drums(bar, [i * .25 for i in range(16)] if sec in (1, 5, 7) else [0, .5, .75, 1.5, 2, 2.5, 2.75, 3.5], [1, 3], 8, bar % 4 == 3); s.anvil(B + 2, .8)
        if bar % 4 in (0, 2): s.crash(B, .9)
    s.done('music_finale')

for w in sys.argv[sys.argv.index('--') + 1:]: globals()[w]()
