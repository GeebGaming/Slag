"""Draws the art of the run menus: rusty cards, frames and dashboard bolted together from scrap, and the upgrade icons.
Run: python make_menu_art.py <Resources folder> [only: art, icons, or names of pieces such as card0,strip]. Needs numpy and scipy, and Microsoft Edge for the icons (it turns icons.html into pixels).
Everything that gets longer on screen is tiled, not stretched, so its rust repeats after TILE units instead of smearing."""
import sys, os, math, zlib, struct, subprocess, tempfile, numpy as np
from scipy.ndimage import gaussian_filter, distance_transform_edt
OUT = os.path.abspath(sys.argv[1]); ONLY = sys.argv[2] if len(sys.argv) > 2 else ''; S = 2; HERE = os.path.dirname(os.path.abspath(__file__))
EDGE = r'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'

def save(path, im):
    h, w = im.shape[:2]; raw = np.concatenate([np.zeros((h, 1), np.uint8), im.reshape(h, w * 4)], 1).tobytes(); k = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    open(os.path.join(OUT, path + '.png'), 'wb').write(b'\x89PNG\r\n\x1a\n' + k(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) + k(b'IDAT', zlib.compress(raw, 9)) + k(b'IEND', b''))
def load(path):
    d = open(path, 'rb').read(); i = 8; z = b''
    while i < len(d):
        n = struct.unpack('>I', d[i:i + 4])[0]; t = d[i + 4:i + 8]; b = d[i + 8:i + 8 + n]; i += 12 + n
        if t == b'IHDR': w, h, _, ct = struct.unpack('>IIBB', b[:10])
        if t == b'IDAT': z += b
    c = {6: 4, 2: 3}[ct]; raw = np.frombuffer(zlib.decompress(z), np.uint8).reshape(h, w * c + 1); out = np.zeros((h, w * c), np.uint8); prev = np.zeros(w * c, np.uint8)
    for y in range(h):
        f = raw[y, 0]; r = raw[y, 1:].copy()
        if f == 2: r = r + prev
        elif f:
            r = r.astype(int); p = prev.astype(int).tolist(); r = r.tolist()
            for x in range(w * c):
                a = r[x - c] if x >= c else 0; b = p[x]; q = p[x - c] if x >= c else 0
                if f == 1: v = a
                elif f == 3: v = (a + b) // 2
                else: e = a + b - q; da, db, dq = abs(e - a), abs(e - b), abs(e - q); v = a if da <= db and da <= dq else b if db <= dq else q
                r[x] = (r[x] + v) & 255
            r = np.array(r, np.uint8)
        out[y] = prev = r
    assert c == 4, 'the icon sheet has no transparency'; return out.reshape(h, w, 4)

def field(w, h, m): Y, X = np.mgrid[-m * S:(h + m) * S, -m * S:(w + m) * S].astype(np.float32); return (X + .5) / S, (Y + .5) / S
def rr(X, Y, a, b, c, d, r): qx = np.abs(X - (a + c) / 2) - (c - a) / 2 + r; qy = np.abs(Y - (b + d) / 2) - (d - b) / 2 + r; return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r
def ss(a, b, v): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

TILE = 220
def noise(X, Y, scale, seed, period=None):
    """Smooth noise from about -2 to 2, scale in units. With a period it repeats, so tiled art has no seam."""
    n = int((period or 512) * S); g = gaussian_filter(np.random.default_rng(seed).standard_normal((n, n)).astype(np.float32), scale * S / 2, mode='wrap'); g /= g.std(); return g[np.floor(Y * S).astype(int) % n, np.floor(X * S).astype(int) % n]
def rough(X, Y, scale, seed, period=None): return sum(noise(X, Y, scale / 2 ** k, seed + k, period) * .55 ** k for k in range(4)) / 1.18
def scratches(shape, count, seed, long=60):
    r = np.random.default_rng(seed); out = np.zeros(shape, np.float32); h, w = shape
    for _ in range(count):
        x, y, a, n = r.uniform(0, w), r.uniform(0, h), r.normal(.35, .5), int(r.uniform(.2, 1) * long * S); t = np.arange(n); px = (x + t * math.cos(a)).astype(int) % w; py = (y + t * math.sin(a)).astype(int) % h; out[py, px] = np.maximum(out[py, px], r.uniform(.3, 1) * np.sin(np.pi * t / n))
    return gaussian_filter(out, .55) * 1.6
PAINT = dict(teal=(74, 88, 86), oxide=(98, 58, 48), primer=(98, 95, 90), olive=(88, 88, 66), sand=(116, 102, 76))   # kept dull: only the rarity, the lamps and the selection may be bright

def scrap(name, w, h, m, r, holes, bolts=(), welds=(), paint='primer', seed=1, period=None, glass=True, lip=5, shade=.6, grow=0, rust=0, bend=1.6, patches=(), across=False):
    """A scrap metal plate w x h with rounded corners and dark windows; m is the empty margin kept for its shadow. grow: metal that reaches past w x h.
    bolts: (x, y, size, kind); welds: (x0, x1, y); patches: (x0, x1, paint) for a panel that came off another car, welded on; across: runs on past both ends; glass=False leaves the windows open."""
    if not wanted(name): return
    X, Y = field(w, h, m); N = lambda sc, k: noise(X, Y, sc, seed * 50 + k, period); R = lambda sc, k: rough(X, Y, sc, seed * 50 + k, period)
    side = 400 if across else grow; D = rr(X, Y, -side, -grow, w + side, h + grow, r) + (N(26, 1) * .5 + N(7, 2) * .22) * bend; body = D < 0; dB = gaussian_filter((distance_transform_edt(np.pad(body, 1, mode='edge' if across else 'constant'))[1:-1, 1:-1] / S).astype(np.float32), 1); E = 5; t = np.clip(dB / E, 0, 1); H = E * .8 * np.sqrt(np.maximum(1 - (1 - t) ** 2, 0)) + N(18, 3) * .9 + N(5, 4) * .22
    hs = [rr(X, Y, *q) for q in holes]; near = np.full(X.shape, 99, np.float32)
    for s in hs: near = np.minimum(near, np.where(s > 0, s, 99)); t = np.clip(s / lip, 0, 1); H = np.where((s >= 0) & (s < lip), H + lip * .45 * np.sin(t * np.pi), H)
    bead = np.zeros_like(X)
    for x0, x1, y0 in welds:
        v = (Y - y0 - .8 * N(14, 5)) / 4.2; f = np.clip(1 - v * v, 0, 1) * ss(x0, x0 + 6, X) * ss(x1, x1 - 6, X); H += f ** .5 * (2.6 + 1.1 * np.cos((X + 5 * v * v) * 2 * np.pi / 5.2)); bead = np.maximum(bead, f)
    for x0 in [x for a, b, _ in patches for x in (a, b)]:
        v = (X - x0 - .8 * N(14, 5)) / 4.6; f = np.clip(1 - v * v, 0, 1); H += f ** .5 * (2.6 + 1.1 * np.cos((Y + 5 * v * v) * 2 * np.pi / 5.2)); bead = np.maximum(bead, f)
    sock = np.zeros_like(body); stain = np.zeros_like(X); steel = np.zeros_like(X)
    for i, (x, y, q, kind) in enumerate(bolts):
        dx, dy = X - x, Y - y; a = np.arctan2(dy, dx) + i * 1.3; d = np.hypot(dx, dy); hexa = d * np.cos((a % (np.pi / 3)) - np.pi / 6) / math.cos(np.pi / 6)
        k = hexa if kind == 'hex' else d
        if kind == 'hole': H = np.where(d < q * .7, H - 4, H); sock |= d < q * .55
        else:
            H = np.where(k < q, H + 3.2 * np.clip((q - k) / 1.6, 0, 1), H) - np.where((k >= q) & (k < q + 1.4), 1.3, 0); steel = np.maximum(steel, k < q); u, v = dx * math.cos(i * 1.9) + dy * math.sin(i * 1.9), -dx * math.sin(i * 1.9) + dy * math.cos(i * 1.9)
            if kind in ('slot', 'cross'): sock |= (np.abs(u) < .8) & (d < q * .72)
            if kind == 'cross': sock |= (np.abs(v) < .8) & (d < q * .72)
        stain = np.maximum(stain, np.exp(-np.maximum(d - q, 0) / 5)); stain = np.maximum(stain, (dy > 0) * np.exp(-(dx / 2.6) ** 2 - np.maximum(dy, 0) / 15))
    H = gaussian_filter(H.astype(np.float32), .9); gy, gx = np.gradient(H); gx *= S; gy *= S; nz = 1 / np.sqrt(1 + gx * gx + gy * gy); nx, ny = -gx * nz, -gy * nz
    wear = (H - gaussian_filter(H, 5)) / 1.2; edge = np.exp(-dB / 3) + .7 * np.exp(-near / 2.5)
    # layers: bare steel, what is left of the paint, then rust over both
    base = np.empty(X.shape + (3,), np.float32); base[:] = PAINT[paint]
    for x0, x1, c in patches: base[(X > x0) & (X < x1)] = PAINT[c]
    base *= (1 + .10 * R(30, 10))[..., None]; bare = np.array((142, 138, 130), np.float32) * (1 + .10 * N(1.2, 14))[..., None]
    chip = ss(.75, .95, R(11, 15) * .62 + wear * .5 + edge * .42); red = ss(.55, 1.15, R(17, 20) * .72 + edge * .34 + stain * .9 + bead * .3 + rust + .20); scr = scratches(X.shape, int(X.size / 9000), seed) if period is None else 0
    rgb = base * (1 - chip[..., None]) + bare * chip[..., None]; rgb = rgb + (bare - rgb) * np.clip(np.asarray(scr)[..., None] if period is None else 0, 0, .8); g = np.clip(.5 + .33 * R(4, 25), 0, 1)[..., None]
    ox = np.where(g < .5, np.array((52, 28, 19)) + (np.array((112, 57, 28)) - (52, 28, 19)) * g * 2, np.array((112, 57, 28)) + (np.array((148, 88, 50)) - (112, 57, 28)) * (g * 2 - 1)); rgb = rgb * (1 - red[..., None]) + ox * red[..., None]
    rgb = rgb + (np.array((86, 80, 78)) * (1 + .15 * N(1.5, 30))[..., None] - rgb) * (bead * .75)[..., None]; rgb = rgb + (np.array((128, 118, 106)) * (1 - .35 * red)[..., None] - rgb) * (steel * .8)[..., None]
    grit = noise(X, Y, 1.1, seed * 50 + 40, period); H2 = red * grit * .22; light = np.clip(nx * -.38 + ny * -.62 + nz * .69, 0, 1); rgb *= (.30 + .98 * light + H2)[..., None]; hx, hy, hz = -.21, -.34, .92
    rgb += (np.clip(nx * hx + ny * hy + nz * hz, 0, 1) ** 38 * (.10 + .75 * np.maximum(chip, steel)) * (1 - .85 * red))[..., None] * np.array((120, 118, 112)); rgb *= (1 - np.clip((gaussian_filter(H, 5) - H) / 4, 0, .6))[..., None] * (1 - .28 * np.clip(R(40, 33), 0, 1.5) / 1.5)[..., None]; rgb[sock] = (14, 11, 9); rgb *= (.25 + .75 * np.clip(dB / 1.4, 0, 1))[..., None]
    a = np.clip(.5 - D * S, 0, 1)
    for s in hs:
        q = s < 0; k = np.clip(-s / 9, 0, 1); dirt = (1 + .16 * R(34, 36) + .05 * grit) ; rgb[q] = (np.array((21, 18, 16)) * ((.25 + .75 * k) * dirt)[..., None])[q]
        if not glass: a = a * np.clip(.5 + s * S, 0, 1) + (s < 0) * .6 * (1 - np.clip(-s / 4, 0, 1)) * (1 - np.clip(.5 + s * S, 0, 1))
    sh = gaussian_filter(np.roll(np.clip(.5 - D * S, 0, 1), 5 * S, 0), 8) * shade * (1 if glass else (D >= 0)); al = a + sh * (1 - a); rgb = rgb * (a / np.maximum(al, 1e-4))[..., None]
    save('Tex/menu_' + name, np.dstack([np.clip(rgb, 0, 255), np.clip(al, 0, 1) * 255]).astype(np.uint8))
def white(name, a, v=None): wanted(name) and save('Tex/menu_' + name, np.dstack([np.repeat((np.clip(np.ones(a.shape) if v is None else v, 0, 1) * 255).astype(np.uint8)[..., None], 3, 2), (np.clip(a, 0, 1) * 255).astype(np.uint8)]))

def wanted(name): return ONLY in ('', 'art') or name in ONLY.split(',')
if ONLY != 'icons':
    # the cards: a picture window, a text window, and a slot for the button. MenuSteel.cs uses the same numbers. Four, so no two side by side are alike.
    for i, (p, bolts) in enumerate([
        ('teal', [(4, 165, 6, 'hex'), (390, 163, 5, 'slot'), (5, 491, 5, 'cross'), (390, 491, 6, 'hex'), (3, 5, 5, 'slot'), (391, 567, 5, 'hole')]),
        ('olive', [(4, 165, 5, 'cross'), (390, 165, 6, 'hex'), (4, 491, 6, 'hex'), (390, 492, 5, 'hole'), (391, 5, 5, 'hex'), (4, 567, 5, 'cross')]),
        ('oxide', [(5, 164, 6, 'hex'), (390, 165, 6, 'hex'), (4, 491, 5, 'slot'), (389, 491, 5, 'cross'), (3, 6, 5, 'hole'), (391, 566, 5, 'hex')]),
        ('primer', [(4, 165, 5, 'slot'), (390, 165, 5, 'hole'), (4, 490, 6, 'hex'), (390, 491, 6, 'hex'), (391, 6, 5, 'cross'), (4, 566, 5, 'slot')])]):
        scrap('card%d' % i, 394, 572, 24, 18, [(16, 16, 378, 158, 7), (16, 172, 378, 484, 7), (16, 498, 378, 556, 7)], bolts, [(26, 150 + i * 40, 165), (230 - i * 30, 366, 491)], p, seed=i + 1, grow=7)
    T = TILE; B = 24   # tiled pieces: corners of B units, and T units in between that repeat
    scrap('frame', T + 56, T + 56, 18, 12, [(14, 14, T + 42, T + 42, 7)], [(7, 7, 4.5, 'hex'), (T + 49, 7, 4.5, 'slot'), (7, T + 49, 4.5, 'cross'), (T + 48, T + 48, 5, 'hex')], paint='sand', seed=7, period=T, bend=1)
    scrap('rim', T + 28, T + 28, 10, 8, [(5, 5, T + 23, T + 23, 5)], paint='primer', seed=8, period=T, glass=False, lip=3, shade=.5, rust=.12, bend=.5)
    scrap('win', T + 28, T + 28, 6, 8, [(5, 5, T + 23, T + 23, 5)], paint='primer', seed=9, period=T, lip=3, shade=.5, rust=.12, bend=.5)
    # the dashboard: panels from different wrecks, welded together. It repeats every 1000 units.
    scrap('strip', 1000, 220, 0, 0, [], [(22, 13, 6, 'hex'), (171, 12, 5, 'slot'), (338, 13, 6, 'hex'), (505, 13, 5, 'cross'), (660, 12, 5, 'hole'), (829, 13, 6, 'hex'), (977, 13, 5, 'slot')], paint='teal', seed=12, period=1000, bend=0, across=True, patches=[(270, 560, 'primer'), (560, 760, 'oxide')])
    X, Y = field(40, 40, 0); white('fill', .5 - rr(X, Y, 0, 0, 40, 40, 5) * S)
    X, Y = field(T + 20, T + 20, 0); worn = 1 - .13 * ss(.9, 1.2, rough(X, Y, 6, 900, T)) - .09 * np.clip(rough(X, Y, 26, 910, T), 0, 2) + .04 * noise(X, Y, 1, 920, T); white('face', .5 - rr(X, Y, 0, 0, T + 20, T + 20, 5) * S, worn * .94)   # the scuffed face of a button
    X, Y = field(100, 100, 0); d = rr(X, Y, 30, 30, 70, 70, 14); white('glow', np.where(d > 0, np.exp(-d / 8) * ss(30, 18, d), np.exp(d / 3)))   # light round whatever is selected
    for i in range(4):   # the sheet behind the picture: sprayed in the color of its rarity, scratched and flaking at the edges
        X, Y = field(362, 142, 0); d = rr(X, Y, 0, 0, 362, 142, 6); flake = ss(.95, 1.15, rough(X, Y, 13, 700 + i * 10) * .62 + np.exp(d / 9) * .95); a = .50 + .13 * rough(X, Y, 50, 730 + i) + .22 * (Y / 142) ** 1.6; a = a * (1 - .85 * flake) * (1 - .55 * np.clip(scratches(X.shape, 26, 740 + i, 90), 0, 1)); white('spray%d' % i, a * (.5 - d * S).clip(0, 1))

if ONLY in ('', 'icons'):
    page = os.path.join(HERE, 'icons.html'); url = 'file:///' + page.replace('\\', '/').replace(' ', '%20')
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as tmp:
        base = [EDGE, '--headless', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1', '--user-data-dir=' + os.path.join(tmp, 'edge'), '--window-size=1920,1728', '--default-background-color=00000000']
        dom = subprocess.run(base + ['--dump-dom', url], capture_output=True, text=True, timeout=60).stdout; names = dom.rsplit('<pre id="names"', 1)[1].split('>', 1)[1].split('<')[0].split()
        subprocess.run(base + ['--screenshot=' + os.path.join(tmp, 's.png'), url], capture_output=True, timeout=60); im = load(os.path.join(tmp, 's.png')); im[..., :3] = 255; X, Y = field(96, 96, 0); worn = 1 - .55 * ss(1.05, 1.3, rough(X, Y, 6, 800))
        for i, n in enumerate(names): y, x = divmod(i, 10); q = im[y * 192:y * 192 + 192, x * 192:x * 192 + 192].copy(); q[..., 3] = (q[..., 3] * np.roll(worn, (i * 37, i * 53), (0, 1))).astype(np.uint8); save('Icons/up_' + n, q)
        print(len(names), 'icons:', ' '.join(names))
