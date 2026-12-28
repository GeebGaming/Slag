"""Draws the chrome pieces of the fight display. Run: python make_hud_chrome.py <out folder>. Needs numpy, scipy, opencv-python and pillow.
All positions are on a 1920x1080 screen, y down, the same numbers HudChrome.cs uses. Every piece reaches past the screen edge so the display can sway without a gap."""
import sys, os, math, numpy as np, cv2
from PIL import Image
OUT = sys.argv[1]; S = 2; W, H = 1920, 1080; M = 60  # M: extra margin drawn and cropped again
AG, SP, RD, LAMP = (152, 926, 136), (1765, 918, 150), (1786, 134, 124), (358, 1024, 28)
TRAY = 926

def ss(a, b, v): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def smin(a, b, k): h = np.maximum(k - np.abs(a - b), 0) / k; return np.minimum(a, b) - h * h * k / 4
def edt(m): return cv2.distanceTransform(m.astype(np.uint8), cv2.DIST_L2, cv2.DIST_MASK_PRECISE) / S

def draw(name, region, shape, holes=(), bolts=(), vents=(), steady=None, feather=(0, 0), outside=True):
    """shape(X, Y, circ, box) gives the signed distance of the chrome; holes are (distance, lip width) of black glass windows set in it."""
    x0, y0, x1, y1 = region; Y, X = np.mgrid[(y0 - M) * S:(y1 + M) * S, (x0 - M) * S:(x1 + M) * S].astype(np.float32); X = (X + .5) / S; Y = (Y + .5) / S
    circ = lambda x, y, r: np.hypot(X - x, Y - y) - r
    def box(a, b, c, d, r=0, lean=0):
        q = X + (Y - b) * lean; qx = np.abs(q - (a + c) / 2) - (c - a) / 2 + r; qy = np.abs(Y - (b + d) / 2) - (d - b) / 2 + r
        return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r
    D = shape(X, Y, circ, box).astype(np.float32); body = D < 0; hs = [(f(circ, box), l, k) for f, l, k in holes]
    dB = cv2.GaussianBlur(edt(body), (0, 0), 2.2); t = np.clip(dB / 13, 0, 1); h = 13 * np.sqrt(np.maximum(1 - (1 - t) ** 2, 0))
    h = h + 26 * cv2.GaussianBlur(body.astype(np.float32), (0, 0), 60)
    hole = np.zeros_like(body)
    for s, l, k in hs:
        hole |= s < 0; t = np.clip(s / l, 0, 1); h = np.where((s >= 0) & (s < l), h + l * .75 * np.sqrt(np.maximum(1 - (2 * t - 1) ** 2, 0)), h); h = h - np.where((s >= l) & (s < l + 3), 1.6 * np.sin(np.clip((s - l) / 3, 0, 1) * math.pi), 0)
    for a, b, y in vents: g = np.clip(1 - np.abs(Y - y) / 2.6, 0, 1); h = h - 2.4 * g * g * (3 - 2 * g) * ((X > a) & (X < b))
    sock = np.zeros_like(body)
    for x, y in bolts:
        r = np.hypot(X - x, Y - y); h = np.where(r < 8, h + 5 * np.maximum(1 - (r / 8) ** 2, 0) ** .35, h) - np.where((r >= 8) & (r < 10.5), 1.5, 0)
        a = np.arctan2(Y - y, X - x) + x; sock |= r < 3.9 * math.cos(math.pi / 6) / np.cos(a % (math.pi / 3) - math.pi / 6)
    h = cv2.GaussianBlur(h.astype(np.float32), (0, 0), 1.1); gy, gx = np.gradient(h); gx *= S; gy *= S; nz = 1 / np.sqrt(1 + gx * gx + gy * gy); nx = -gx * nz; ny = gy * nz; rx = 2 * nz * nx; ry = 2 * nz * ny
    # the world it mirrors: blue sky, a hard dark horizon, warm dirt
    E = X if steady is None else (np.maximum(X, steady[1]) if steady[0] == 'left' else np.full_like(X, steady[1])); e = ry * .86 + .20 + .05 * np.sin(E / 170) + .17 * np.sin((E * 1.2 + Y * 1.5) / 150)
    at = np.array([-1.1, -.62, -.30, -.06, -.015, .03, .12, .34, .52, .60, .85, 1.2]); C = np.array([[26, 24, 26], [70, 60, 54], [150, 134, 118], [214, 200, 182], [44, 42, 48], [34, 38, 48], [92, 106, 128], [176, 196, 218], [244, 249, 255], [255, 255, 255], [150, 176, 208], [70, 96, 134]], float)
    rgb = np.stack([np.interp(e.ravel(), at, C[:, i]).reshape(e.shape).astype(np.float32) for i in range(3)], -1); rgb *= (.88 + .16 * np.cos(rx * 7 + E / 240))[..., None]
    rgb += (np.clip(nx * -.42 + ny * .62 + nz * .66, 0, 1) ** 60)[..., None] * 150; rgb *= (1 - np.clip((cv2.GaussianBlur(h, (0, 0), 9) - h) / 6, 0, .55))[..., None]; rgb[sock] = (18, 18, 22); rgb *= (.35 + .65 * np.clip(dB / 1.6, 0, 1))[..., None]
    for s, l, k in hs: m = s < 0; g = np.clip(-s / k, 0, 1); rgb[m] = (np.array([13, 17, 25], np.float32) * (.25 + .75 * g[..., None]))[m]
    if outside is True:
        a = np.clip(.5 - D * S, 0, 1); sh = cv2.GaussianBlur(np.roll(a, 9 * S, 0).astype(np.float32), (0, 0), 14) * .5
    else: a = np.clip(.5 - (hs[0][0] - outside) * S, 0, 1); sh = np.zeros_like(a)   # a loose window: just the glass and its rim
    al = a + sh * (1 - a); rgb = rgb * (a / np.maximum(al, 1e-4))[..., None]
    for side, w in zip((0, 1), feather):
        if w: al = al * np.clip(((X - x0) if side == 0 else (x1 - X)) / w, 0, 1)
    c = M * S; im = np.dstack([np.clip(rgb, 0, 255), al * 255]).astype(np.uint8)[c:-c, c:-c]; Image.fromarray(im, 'RGBA').save(os.path.join(OUT, 'hud_' + name + '.png')); return im

dial = lambda c, l: (lambda circ, box: circ(*c), l, 16)
win = lambda *b, l=6: (lambda circ, box: box(*b), l, 9)

def tl(X, Y, circ, box): d = smin(box(-90, -90, 574, 116, 24, .35), box(-90, -90, 444, 172, 24, .35), 40); d = smin(d, Y + 60 * ss(560, 690, X), 40); return smin(d, X + 60 * ss(180, 270, Y), 40)
draw('tl', (-60, -60, 720, 290), tl, [win(26, 18, 334, 88, 9), win(352, 18, 476, 88, 9), win(26, 112, 322, 150, 8, l=5)], [(508, 30)])
def tr(X, Y, circ, box): d = smin(circ(RD[0], RD[1], 141), Y + 60 * ss(1700, 1560, X), 80); return smin(d, (W - X) + 60 * ss(210, 340, Y), 80)
draw('tr', (1540, -60, 1980, 380), tr, [dial(RD, 14)], [(1898, 26)])
def bl(X, Y, circ, box): d = smin(circ(AG[0], AG[1], 153), box(-90, 982, 436, 1300, 26), 46); d = smin(d, X + 60 * ss(860, 720, Y), 70); return smin(d, (H - Y) + 60 * ss(430, 530, X), 40)
draw('bl', (-60, 680, 560, 1140), bl, [dial(AG, 14), (lambda c, b: c(*LAMP), 7, 9)], [(24, 1056), (302, 1058), (420, 1064)], [(402, 424, 1003 + k * 11) for k in range(5)])
def br(X, Y, circ, box): d = smin(circ(SP[0], SP[1], 168), box(600, TRAY, 2100, 1300, 26), 30); return smin(d, (W - X) + 60 * ss(750, 620, Y), 70)
draw('br', (1500, 600, 1980, 1140), br, [dial(SP, 15)], [(1898, 1056), (1600, 1064)], steady=('left', 1640), feather=(30, 0))
def cap(X, Y, circ, box): return smin(box(1000, TRAY, 2100, 1300, 26), (H - Y) + 60 * ss(1010, 900, X), 40)
draw('cap', (880, 880, 1120, 1140), cap, bolts=[(1012, 1066)], steady=('all', 1640), feather=(0, 30))
def tube(X, Y, circ, box): return smin(box(0, TRAY, 2100, 1300, 26), box(1232, 862, 1318, 1300, 22), 26)
draw('tube', (1141, 810, 1409, 1140), tube, [win(1242, 874, 1308, 1064, 12, l=7)], steady=('all', 1640), feather=(30, 30))
draw('strip', (1200, 880, 1208, 1140), lambda X, Y, circ, box: box(0, TRAY, 2400, 1300, 26), steady=('all', 1640))
def boss(X, Y, circ, box): return smin(box(560, -90, 1360, 84, 26), Y + 60 * np.maximum(ss(570, 450, X), ss(1350, 1470, X)), 40)
draw('boss', (440, -60, 1480, 140), boss, [win(584, 10, 1336, 70, 9)], [(566, 22), (1354, 22)])
def mirror(X, Y, circ, box): d = box(682, 24, 1238, 226, 26); return smin(smin(d, box(796, -300, 836, 60, 6), 40), box(1084, -300, 1124, 60, 6), 40)
draw('mirror', (600, -160, 1320, 290), mirror, [win(698, 40, 1222, 210, 14, l=9)])
# a loose window with a chrome rim, stretched to any size
draw('win', (0, 0, 40, 40), lambda X, Y, circ, box: box(-900, -900, 900, 900), [(lambda c, b: b(5, 5, 35, 35, 7), 4, 5)], steady=('all', 1640), outside=4.6)

def flat(name, w, h, f):
    Y, X = np.mgrid[0:h * S, 0:w * S].astype(np.float32); a, c = f((X + .5) / S, (Y + .5) / S); im = np.dstack([np.broadcast_to(c, a.shape)] * 3 + [np.clip(a, 0, 1)]) * 255; Image.fromarray(im.astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'hud_' + name + '.png'))
def rr(X, Y, w, h, i, r): qx = np.abs(X - w / 2) - w / 2 + i + r; qy = np.abs(Y - h / 2) - h / 2 + i + r; return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r
flat('bay', 84, 82, lambda X, Y: (.5 - rr(X, Y, 84, 82, 5, 7) * S, 1))
flat('bay_line', 84, 82, lambda X, Y: (.5 + (1.1 - np.abs(rr(X, Y, 84, 82, 6, 7))) * S, 1))
flat('bay_glow', 84, 82, lambda X, Y: ((rr(X, Y, 84, 82, 5, 7) < 0) * np.exp(np.minimum(rr(X, Y, 84, 82, 5, 7), 0) / 7) * .8, 1))
flat('key', 20, 20, lambda X, Y: (.5 - rr(X, Y, 20, 20, .5, 5) * S, .94 - .2 * ss(12, 20, Y)))
flat('drum', 26, 40, lambda X, Y: (.5 - rr(X, Y, 26, 40, .5, 2) * S, .03 + .2 * np.sin(np.pi * Y / 40) ** .8))
def glare(X, Y):
    m = (np.hypot((X - 100) / 88, (Y - 77) / 72) < 1) & (np.hypot((X - 100) / 110, (Y - 141) / 99) > 1); return cv2.GaussianBlur(m.astype(np.float32), (0, 0), 5) * .11, 1
flat('glare', 200, 200, glare)
