"""Textures of the K18 reveal (system Python: numpy, opencv). All tileable ones wrap in both directions.

    python make_reveal_textures.py <out_dir> <paddle_maps_dir>

    stone_color / stone_height        plain weathered rock (statue, throne, pillars)            1024
    block_color / block_height        ashlar masonry, running bond (walls, floor)               1024
    moss_color                        moss, RGB colour, A height                                 512
    flame.png                         8 x 4 flipbook of a torch flame, loops                   1024 x 768, alpha = intensity
    fx.png                            2 x 2 sprites: soft glow, four-point spark, ring, dust puff  512
    streak.png                        energy ribbon: filaments along u, soft across v             512 x 128
    fpt_band.png, fpt_logo.png        decals of the toad's headband and shirt                  256 / 512
"""
import math, os, sys
import cv2
import numpy as np

OUT, MAPS = os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2])
os.makedirs(OUT, exist_ok=True)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def vnoise(x, y, cx, cy, seed):
    g = np.random.default_rng(seed).random((cy, cx)).astype(np.float32)
    ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = x - ix, y - iy
    fx, fy = fx * fx * fx * (fx * (fx * 6 - 15) + 10), fy * fy * fy * (fy * (fy * 6 - 15) + 10)
    a, b, c, d = g[iy % cy, ix % cx], g[iy % cy, (ix + 1) % cx], g[(iy + 1) % cy, ix % cx], g[(iy + 1) % cy, (ix + 1) % cx]
    return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy


def fbm(u, v, cx, cy, seed, octaves=5, gain=.5, ridged=False):
    out, amp, tot = 0, 1., 0
    for o in range(octaves):
        n = vnoise(u * cx, v * cy, cx, cy, seed + 31 * o)
        out = out + amp * (1 - np.abs(2 * n - 1) if ridged else n)
        tot += amp
        amp *= gain
        cx, cy = cx * 2, cy * 2
    return out / tot


def save(name, a):
    a = (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)
    if a.ndim == 3:
        a = a[..., [2, 1, 0] + ([3] if a.shape[2] == 4 else [])]
    cv2.imwrite(os.path.join(OUT, name), a)


def blur(a, s):
    return cv2.GaussianBlur(a.astype(np.float32), (0, 0), s, borderType=cv2.BORDER_REFLECT)


N = 1024
U, V = np.meshgrid((np.arange(N) + .5) / N, (np.arange(N) + .5) / N)
wrap = lambda x: x - np.floor(x)

# ---- plain rock --------------------------------------------------------------------------------------------------------------
w1, w2 = fbm(U, V, 4, 4, 1, 5), fbm(U, V, 5, 5, 2, 5)
u2, v2 = wrap(U + .10 * (w1 - .5)), wrap(V + .10 * (w2 - .5))
base = fbm(u2, v2, 6, 6, 3, 7, .55)
pits = smooth(.60, .80, fbm(U, V, 48, 48, 5, 3))
crack = fbm(u2, v2, 3, 3, 8, 4, .5, True)
crack = smooth(.925, .975, crack)
big = fbm(U, V, 3, 3, 12, 3)
h = .55 * base + .25 * big - .16 * pits - .35 * crack + .10 * fbm(U, V, 90, 90, 14, 2)
h = (h - h.min()) / (h.max() - h.min())
tone = fbm(U, V, 5, 5, 21, 5)
c = np.array([.40, .39, .365]) + (np.array([.56, .545, .50]) - np.array([.40, .39, .365])) * smooth(.3, .7, tone)[..., None]
c = c * (.62 + .55 * h)[..., None] * (1 - .55 * crack)[..., None] * (1 - .25 * pits)[..., None]
stain = smooth(.55, .75, fbm(U, V, 4, 7, 33, 4))
c = c * (1 - .28 * stain)[..., None] + np.array([.16, .20, .14]) * (.18 * stain)[..., None]
save('stone_color.png', c)
save('stone_height.png', h)

# ---- masonry: 4 courses of blocks, running bond ------------------------------------------------------------------------------------
rows_, cols_ = 4, 3
wx, wy = fbm(U, V, 8, 8, 41, 4) - .5, fbm(U, V, 8, 8, 42, 4) - .5
uu, vv = U + .012 * wx, V + .012 * wy
r = np.floor(vv * rows_).astype(int)
off = (r % 2) * .5 + (r % 4 // 2) * .17
bx = uu * cols_ + off
ci = np.floor(bx).astype(int) % cols_
fx, fy = bx - np.floor(bx), vv * rows_ - np.floor(vv * rows_)
ex, ey = np.minimum(fx, 1 - fx) / cols_, np.minimum(fy, 1 - fy) / rows_
edge = np.minimum(ex, ey) + .010 * (fbm(U, V, 20, 20, 44, 4) - .5) * 1.6
block = smooth(.006, .026, edge)
rid = (r % rows_) * cols_ + ci
tonei = np.random.default_rng(3).random(rows_ * cols_ + 4)[rid]
tilt = (np.random.default_rng(4).random(rows_ * cols_ + 4)[rid] - .5) * (fx - .5) + (np.random.default_rng(5).random(rows_ * cols_ + 4)[rid] - .5) * (fy - .5)
hb = block * (.62 + .22 * tonei + .16 * tilt) + block * .22 * (h - .5)
chips = smooth(.62, .74, fbm(U, V, 12, 12, 51, 4)) * smooth(.060, .012, edge)
hb = np.clip(hb - .25 * chips * block, 0, 1)
cb = c * (.80 + .42 * tonei)[..., None] * (.30 + .70 * block)[..., None]
cb = cb * (1 - .35 * chips)[..., None]
save('block_color.png', cb)
save('block_height.png', hb)

# ---- moss ------------------------------------------------------------------------------------------------------------------------------
M = 512
um, vm = U[:M, :M] * N / M, V[:M, :M] * N / M
m1, m2 = fbm(um, vm, 40, 40, 61, 3), fbm(um, vm, 8, 8, 62, 5)
mh = np.clip(.55 * m1 + .45 * m2, 0, 1)
mc = np.array([.055, .115, .020]) + (np.array([.26, .40, .07]) - np.array([.055, .115, .020])) * smooth(.30, .75, mh)[..., None]
mc = mc * (1 - .35 * smooth(.5, .7, fbm(um, vm, 5, 5, 66, 3)))[..., None] + np.array([.10, .085, .02]) * (.35 * smooth(.5, .7, fbm(um, vm, 5, 5, 66, 3)))[..., None]
save('moss_color.png', np.dstack([mc, mh]))

# ---- flame flipbook: 32 frames of 128 x 192, seamless in time -------------------------------------------------------------------------
fw, fh, nf = 128, 192, 32
atlas = np.zeros((fh * 4, fw * 8, 4), np.float32)
fu, fv = np.meshgrid((np.arange(fw) + .5) / fw * 2 - 1, 1 - (np.arange(fh) + .5) / fh)           # fv: 0 at the bottom
for f in range(nf):
    p = f / nf
    a = fbm((fu * .5 + .5) * .999, fv * .75 - 2 * p, 3, 4, 71, 4)                                    # two tiles a cycle: loops
    b = fbm((fu * .5 + .5) * .999, fv * 1.1 - 3 * p, 5, 6, 72, 4)
    sway = (.10 * math.sin(2 * math.pi * p) + .05 * math.sin(4 * math.pi * p + 1)) * fv ** 1.4
    x = fu - sway + (a - .5) * 1.25 * fv ** .8 + (b - .5) * .60 * fv ** .6
    y = fv + (b - .5) * .12
    wid = .78 * np.sqrt(np.clip(y / .20, 0, 1)) * np.clip(1 - np.maximum(y - .10, 0) / .95, 0, 1) ** .80
    d = 1 - np.abs(x) / np.maximum(wid, 1e-3)
    ero = smooth(.0, .50, d - .95 * np.clip(b - .36, 0, 1) * smooth(.15, .90, fv) * 1.7)
    body = np.clip(ero, 0, 1) * smooth(.0, .06, fv) * smooth(1.0, .82, fv)
    core = smooth(.35, 1.0, d) * smooth(.75, .10, fv)
    t = np.clip(body * (.55 + .65 * core), 0, 1.15)
    rgb = np.stack([smooth(.02, .38, t), smooth(.18, .80, t) * .86, smooth(.55, 1.15, t) * .62], -1)
    rgb = rgb * np.array([1., .80, .62]) + core[..., None] * body[..., None] * np.array([.0, .10, .14])
    cell = np.dstack([rgb, np.clip(body, 0, 1)])
    atlas[(f // 8) * fh:(f // 8 + 1) * fh, (f % 8) * fw:(f % 8 + 1) * fw] = cell
save('flame.png', atlas)

# ---- sprites ----------------------------------------------------------------------------------------------------------------------------
S = 256
sx, sy = np.meshgrid((np.arange(S) + .5) / S * 2 - 1, (np.arange(S) + .5) / S * 2 - 1)
sr = np.hypot(sx, sy)
glow = np.clip(1 - sr, 0, 1) ** 2.4
star = np.clip(np.exp(-np.abs(sx) * 34) * np.clip(1 - np.abs(sy), 0, 1) ** 2 + np.exp(-np.abs(sy) * 34) * np.clip(1 - np.abs(sx), 0, 1) ** 2 + 1.2 * np.exp(-(sr / .11) ** 2) + .18 * np.clip(1 - sr, 0, 1) ** 3, 0, 1) * smooth(1, .9, sr)
ring = np.exp(-((sr - .80) / .05) ** 2) + .35 * np.exp(-((sr - .74) / .13) ** 2) * (sr < .80)
gu, gv = (sx + 1) / 2, (sy + 1) / 2
puff = np.clip(1 - sr, 0, 1) ** 1.2 * smooth(.25, .75, fbm(gu * .999, gv * .999, 5, 5, 91, 5) + .25 * (1 - sr))
fx = np.zeros((512, 512), np.float32)
fx[:256, :256], fx[:256, 256:], fx[256:, :256], fx[256:, 256:] = glow, star, np.clip(ring, 0, 1) * smooth(1, .95, sr), puff
save('fx.png', np.dstack([fx] * 3 + [fx]))

# ---- energy streak: u along (tiles), v across -----------------------------------------------------------------------------------------------
eu, ev = np.meshgrid((np.arange(512) + .5) / 512, (np.arange(128) + .5) / 128)
warp_ = (fbm(eu, ev, 3, 2, 101, 4) - .5)
fil = fbm(wrap(eu), np.clip(ev + .30 * warp_, 0, .999), 4, 14, 103, 4, .55, True)
env = np.clip(1 - np.abs(ev * 2 - 1), 0, 1)
st = smooth(.55, .95, fil) * env ** 1.1 + .35 * env ** 4 + .25 * smooth(.45, .75, fbm(eu, ev, 6, 3, 105, 4)) * env ** 2
save('streak.png', np.dstack([np.clip(st, 0, 1)] * 3 + [np.clip(st, 0, 1)]))

# ---- decals -------------------------------------------------------------------------------------------------------------------------------
gm = cv2.imread(os.path.join(MAPS, 'grip_color.png'))[..., ::-1].astype(np.float32) / 255
rv = cv2.imread(os.path.join(MAPS, 'grip_reveal.png'))[..., ::-1].astype(np.float32) / 255
tile, idm = gm[0:480, 1208:2040], np.round(rv[0:480, 1208:2040, 0] * 8)
x0, x1, y0, y1 = 118, 706, 40, 446
a = (tile.max(-1) > .22).astype(np.float32)
logo = np.dstack([tile, blur(a, 1.0)])[y0:y1, x0:x1]
save('fpt_logo.png', cv2.resize(logo, (512, 352), interpolation=cv2.INTER_AREA))
let = [[(0, 0), (.86, 0), (.86, .24), (.31, .24), (.31, .40), (.76, .40), (.76, .62), (.31, .62), (.31, 1), (0, 1)],
       [(0, 0), (.52, 0)] + [(.56 + .38 * math.sin(q), .34 - .34 * math.cos(q)) for q in np.linspace(0, math.pi, 25)] + [(.31, .68), (.31, 1), (0, 1)],
       [(0, 0), (.95, 0), (.95, .24), (.63, .24), (.63, 1), (.32, 1), (.32, .24), (0, .24)]]
hole = [(.31, .22), (.50, .22)] + [(.53 + .10 * math.sin(q), .34 - .12 * math.cos(q)) for q in np.linspace(0, math.pi, 13)] + [(.31, .46)]
im = np.zeros((416, 1024), np.uint8)
for i, l in enumerate(let):
    ps = [l] + ([hole] if i == 1 else [])
    qs = [np.array([((.13 + i * .255) * 1024 + x * 215 + (.5 - y) * 60, 62 + y * 292) for x, y in q]) for q in ps]
    cv2.fillPoly(im, [np.round(q).astype(np.int32) for q in qs], 255)
al = cv2.resize(blur(im.astype(np.float32) / 255, 2), (512, 208), interpolation=cv2.INTER_AREA)
save('fpt_band.png', np.dstack([np.ones_like(al) * .97] * 3 + [al]))
print('textures ->', OUT, sum(os.path.getsize(os.path.join(OUT, f)) for f in os.listdir(OUT)) // 1024, 'KB')
