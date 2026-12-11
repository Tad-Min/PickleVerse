"""Sakura paddle - texture maps from the reference painting (inside Blender: numpy only, no extra packages).

    blender --background --factory-startup --python make_sakura_maps.py -- <work_dir> [size] [debug]

Head (planar front projection of the painting; the back of the paddle shows the same sheet turned around):
    face_base.png    painted colour, the soft halo the painting bled into the frame removed
    face_height.npy  relief 0..1 - blossoms and the trunk raised most, the "Sakura" ribbon and its letters raised, waves and
                     clouds as swirled low relief, sky and mountains low, the moon a shallow sunk disc
    face_normal.png  tangent normal (OpenGL, +Y up) of the relief
    face_mask.png    R metallic (pearl), G ambient occlusion, B glow (moon, blossom hearts, letters), A smoothness
Grip set (one sheet, procedural so it wraps all the way round):
    A  the unrolled satin wrap: pink and white ribbons wound in a spiral, soft folds, small blossoms and petals on it
    B  one petal of the pommel flowers (u across, v from the heart to the notched tip), veins and a deeper pink heart
    C  the flower heart: stamens radiating from a golden centre
    D  swatches: glossy pink (frame, collar cords), white satin, deep pink, gold
    grip_base.png, grip_height.npy, grip_normal.png, grip_mask.png
    outline.json     outline per reference row, mapping constants and the grip layout read by build_sakura.py
Paddle space (metres): x right, z up, painted front faces -y, pommel bottom at z = 0, height 0.4118.
"""
import json, math, os, sys
import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ARGS = sys.argv[sys.argv.index('--') + 1:]
OUT = os.path.abspath(ARGS[0])
SIZE = int(ARGS[1]) if len(ARGS) > 1 else 2048
DEBUG = len(ARGS) > 2 and ARGS[2] == 'debug'
os.makedirs(OUT, exist_ok=True)

# ---- reference layout (pixels of reference.png) ----------------------------------------------------------------------
TOP, BOT = 6, 1517                        # crown of the head, bottom of the pommel
HEIGHT_M = .4118                          # same height as the other paddles
MMP = HEIGHT_M / (BOT - TOP)              # metres per reference pixel
HEAD_TOP, HEAD_BOT, HALF = 3, 990, 378    # rows and half width of the head canvas
COLLAR, WRAP, POMMEL = (962, 1025), (1025, 1392), (1392, BOT)
RIM_PX = 21.0                             # pink tube frame width
PITCH_MM, BAND, STARTS = 19.0, .52, 4     # the wrap: a pink and a white ribbon every 19 mm, four starts so they run at ~33 deg


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# ---- image io --------------------------------------------------------------------------------------------------------
def load(path):
    img = bpy.data.images.load(path)
    img.colorspace_settings.name = 'Non-Color'
    w, h = img.size
    px = np.empty(w * h * img.channels, np.float32)
    img.pixels.foreach_get(px)
    a = px.reshape(h, w, img.channels)[::-1].copy()
    bpy.data.images.remove(img)
    return a


def save(name, a):
    a = np.clip(np.asarray(a, np.float32), 0, 1)
    if a.ndim == 2:
        a = np.dstack([a, a, a])
    h, w = a.shape[:2]
    if a.shape[2] == 3:
        a = np.dstack([a, np.ones((h, w), np.float32)])
    img = bpy.data.images.new(name, w, h, alpha=True)
    img.colorspace_settings.name = 'Non-Color'
    img.alpha_mode = 'CHANNEL_PACKED'
    img.pixels.foreach_set(a[::-1].reshape(-1))
    img.filepath_raw = os.path.join(OUT, name)
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)


# ---- filters ----------------------------------------------------------------------------------------------------------
def gblur(a, s, wrap_x=False):
    """Gaussian blur (sigma in pixels) through the FFT; reflected borders, or periodic across x"""
    if s <= 0:
        return a.astype(np.float32)
    a = a.astype(np.float32)
    p = int(3 * s) + 2
    px_ = 0 if wrap_x else p
    ap = np.pad(a, ((p, p), (px_, px_)) + ((0, 0),) * (a.ndim - 2), mode='reflect')
    H, W = ap.shape[:2]
    g = np.exp(-2 * (np.pi * s) ** 2 * (np.fft.fftfreq(H)[:, None] ** 2 + np.fft.rfftfreq(W)[None, :] ** 2)).astype(np.float32)
    if a.ndim == 3:
        g = g[..., None]
    out = np.fft.irfft2(np.fft.rfft2(ap, axes=(0, 1)) * g, s=(H, W), axes=(0, 1))
    return out[p:p + a.shape[0], px_:px_ + a.shape[1]].astype(np.float32)


def keys(t):
    t = np.abs(t)
    return np.where(t < 1, 1.5 * t ** 3 - 2.5 * t ** 2 + 1, np.where(t < 2, -.5 * t ** 3 + 2.5 * t ** 2 - 4 * t + 2, 0)).astype(np.float32)


def sample(img, xs, ys):
    """bicubic (Keys) sample of img (h, w, c) at pixel-centre coordinates xs, ys (any shape), clamped borders"""
    h, w = img.shape[:2]
    out = np.zeros(xs.shape + img.shape[2:], np.float32)
    rows = xs.shape[0]
    for r0 in range(0, rows, 128):
        x = xs[r0:r0 + 128] - .5
        y = ys[r0:r0 + 128] - .5
        ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
        acc = 0
        for j in range(-1, 3):
            wy = keys(y - (iy + j))
            yy = np.clip(iy + j, 0, h - 1)
            for i in range(-1, 3):
                wx = keys(x - (ix + i))
                acc = acc + img[yy, np.clip(ix + i, 0, w - 1)] * (wx * wy)[..., None]
        out[r0:r0 + 128] = acc
    return out


def sobel_normal(height, strength, wrap_x=False):
    """tangent normal (OpenGL +Y up) of a height map; image rows run downwards so +v is -row"""
    hp = np.pad(height, ((1, 1), (0, 0) if wrap_x else (1, 1)), mode='edge')
    if wrap_x:
        hp = np.concatenate([hp[:, -1:], hp, hp[:, :1]], 1)
    gx = (hp[:-2, 2:] + 2 * hp[1:-1, 2:] + hp[2:, 2:] - hp[:-2, :-2] - 2 * hp[1:-1, :-2] - hp[2:, :-2]) / 8
    gy = (hp[2:, :-2] + 2 * hp[2:, 1:-1] + hp[2:, 2:] - hp[:-2, :-2] - 2 * hp[:-2, 1:-1] - hp[:-2, 2:]) / 8
    n = np.stack([-gx * strength, gy * strength, np.ones_like(gx)], -1)
    return n / np.linalg.norm(n, axis=-1, keepdims=True)


def hsv(rgb):
    mx, mn = rgb.max(-1), rgb.min(-1)
    d = mx - mn + 1e-6
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    hue = np.where(mx == r, (g - b) / d % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    return hue.astype(np.float32), (d / (mx + 1e-6)).astype(np.float32), mx.astype(np.float32)


def ao_of(height, scale):
    ao = np.ones_like(height)
    for r, k in ((2.0, 1.6), (6, 1.1), (16, .7)):
        ao *= np.clip(1 - k * np.clip(gblur(height, r * scale) - height, 0, 1), 0, 1)
    return np.clip(ao, .1, 1)


# periodic value noise -------------------------------------------------------------------------------------------------
def vnoise(x, y, cx, cy, seed):
    """value noise with period cx along x and cy along y (x, y in cell units), smooth cubic interpolation"""
    g = np.random.default_rng(seed).random((cy, cx)).astype(np.float32)
    ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = x - ix, y - iy
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a = g[iy % cy, ix % cx]
    b = g[iy % cy, (ix + 1) % cx]
    c = g[(iy + 1) % cy, ix % cx]
    d = g[(iy + 1) % cy, (ix + 1) % cx]
    return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy


def fbm(u, v, cx, cy, seed, octaves=5, gain=.5):
    """u, v in 0..1 periods; cx, cy cells of the first octave"""
    out, amp, tot = 0, 1.0, 0
    for o in range(octaves):
        out = out + amp * vnoise(u * cx, v * cy, cx, cy, seed + 17 * o)
        tot += amp
        amp *= gain
        cx, cy = cx * 2, cy * 2
    return out / tot


def blossom(dx, dy, r, rot=0.0):
    """five-petal cherry blossom of radius r centred at (0, 0): coverage 0..1, petal shading and the heart, for any arrays"""
    ang = np.arctan2(dy, dx) - rot
    rr = np.hypot(dx, dy) / r
    k = (ang * 5 / (2 * math.pi)) % 1.0                 # 0..1 across one petal
    across = np.abs(k - .5) * 2                         # 0 at the petal middle, 1 between petals
    notch = .16 * np.exp(-((k - .5) / .07) ** 2)        # the small notch at each petal tip
    edge = .55 + .45 * np.sqrt(np.clip(1 - across ** 2.2, 0, 1)) - notch
    cover = smooth(edge + .04, edge - .04, rr) * smooth(.0, .02, rr + .02)
    shade = np.clip(1 - rr / np.maximum(edge, .2), 0, 1)
    heart = smooth(.30, .12, rr)
    return cover, shade, heart, across


# ---- the painting --------------------------------------------------------------------------------------------------------
src = load(os.path.join(HERE, 'reference.png'))[..., :3]
H_REF, W_REF = src.shape[:2]
L_ref = src @ np.array([.30, .59, .11], np.float32)

# outline: first and last strong horizontal edge of every row (the halo around the painting is a soft gradient, under 0.04/px)
Ls = gblur(L_ref, .8)
gx = np.abs(Ls[:, 2:] - Ls[:, :-2]) / 2
gx[:, :4] = 0
gx[:, -4:] = 0
rows = np.arange(TOP - 2, BOT + 1)
left, right = np.zeros(len(rows)), np.zeros(len(rows))
for k, y in enumerate(rows):
    idx = np.where(gx[y] > .04)[0]
    left[k], right[k] = (idx.min() + 1, idx.max() + 1) if len(idx) else (np.nan, np.nan)
ok = ~np.isnan(left)
left, right = np.interp(rows, rows[ok], left[ok]), np.interp(rows, rows[ok], right[ok])


def med(a, k):
    p = np.pad(a, k, mode='edge')
    return np.array([np.median(p[i:i + 2 * k + 1]) for i in range(len(a))])


def gauss1(a, s):
    k = np.arange(-int(3 * s) - 1, int(3 * s) + 2)
    w = np.exp(-.5 * (k / s) ** 2)
    w /= w.sum()
    return np.convolve(np.pad(a, len(k) // 2, mode='edge'), w, mode='valid')


half = gauss1(med((right - left) / 2, 4), 2.0)
centre = gauss1(med((right + left) / 2, 12), 10.0)
centre[:] = np.clip(centre, 511.5, 515.5)
# the pommel flowers stick out unevenly: the grip outline below the wrap is the cap, rebuilt in the model
pom = rows >= 1340
h1340 = half[rows == 1340][0]
half[pom] = np.interp(rows[pom], [1340, POMMEL[0], BOT], [h1340, h1340 + 2.5, 52])


def hw(y):
    return np.interp(y, rows, half)


def cx(y):
    return np.interp(y, rows, centre)


print('half width: top', hw(TOP + 4), 'mid head', hw(400), 'neck', hw(960), 'collar', hw(990), 'grip', hw(1150), 'pommel', hw(1450))

# ---- head canvas: rectified, upscaled painting --------------------------------------------------------------------------
SCALE = SIZE / (HEAD_BOT - HEAD_TOP)
W = int(round(2 * HALF * SCALE))
gy = (np.arange(SIZE, dtype=np.float32) + .5) / SCALE + HEAD_TOP
gxr = (np.arange(W, dtype=np.float32) + .5) / SCALE - HALF
GX, GY = np.meshgrid(gxr, gy)
rgb = np.clip(sample(src, GX + cx(GY), GY), 0, 1)
rgb = np.clip(rgb * 1.40 - gblur(rgb, 2.2) * .40, 0, 1)          # restore the detail lost by the upscale
px = SCALE
HW = hw(GY)
inside = (np.abs(GX) < HW) & (GY >= TOP - .5)
slope = np.gradient(hw(gy), gy)[:, None]
dist = (HW - np.abs(GX)) / np.sqrt(1 + slope ** 2)
nr = int((TOP + 140 - HEAD_TOP) * SCALE)
crown_d = np.where(np.abs(GX[:nr]) < hw(TOP), GY[:nr] - TOP + .5, 1e9)
for yy in np.arange(TOP, TOP + 140, .5):
    crown_d = np.minimum(crown_d, np.hypot(np.abs(GX[:nr]) - hw(yy), GY[:nr] - yy))
dist[:nr] = np.minimum(dist[:nr], crown_d)
dist = np.where(inside, dist, -1)
face = smooth(RIM_PX - 1.2, RIM_PX + 1.2, dist)                   # 1 on the painted face, 0 on the pink frame

H_, S_, V_ = hsv(rgb)
L = rgb @ np.array([.30, .59, .11], np.float32)
pinkhue = np.maximum(smooth(300, 325, H_), 1 - smooth(10, 24, H_))
pink = pinkhue * smooth(.16, .32, S_) * smooth(.45, .65, V_)
deep = pinkhue * smooth(.45, .70, S_) * smooth(.5, .7, V_)                       # deep pink: blossom hearts, ribbon
white = (1 - smooth(.10, .20, S_)) * smooth(.78, .92, V_)
blue = smooth(170, 182, H_) * (1 - smooth(228, 242, H_)) * smooth(.18, .35, S_)
trunk = (1 - smooth(25, 40, H_)) * np.maximum(smooth(.30, .45, S_), 0) * (1 - smooth(.55, .75, V_)) * smooth(.08, .2, V_)
trunk = np.maximum(trunk, (smooth(330, 345, H_)) * smooth(.35, .5, S_) * (1 - smooth(.45, .6, V_)) * smooth(.08, .2, V_))
gold = smooth(20, 32, H_) * (1 - smooth(48, 60, H_)) * smooth(.4, .6, S_) * smooth(.55, .75, V_)   # stamens


def ell(cx0, cy0, rx, ry, ang=0.0):
    c, s = math.cos(math.radians(ang)), math.sin(math.radians(ang))
    dx, dy = GX - (cx0 - 513), GY - cy0
    u, v = (dx * c + dy * s) / rx, (-dx * s + dy * c) / ry
    return smooth(1.0, .55, np.sqrt(u * u + v * v))


# regions of the painting (reference px)
moon = smooth(176, 168, np.hypot(GX - (480 - 513), GY - 232))
canopy = np.maximum.reduce([ell(470, 300, 330, 230), ell(300, 300, 150, 130), ell(690, 330, 170, 150)])
ribbon = ell(780, 640, 135, 210, 28) * smooth(.5, .7, pink + white)
letters = ell(745, 660, 105, 120, 30) * white
blossoms = pink * np.maximum(canopy, np.maximum(ell(330, 760, 120, 95), ell(620, 820, 120, 90))) * (1 - ribbon)
waves = np.clip(white * (1 - canopy * .6) * (1 - moon) * (1 - ribbon) + blue * .25, 0, 1)
mount = ell(530, 700, 115, 60) * blue

# ---- relief ---------------------------------------------------------------------------------------------------------------
fg = np.clip(blossoms * 1.0 + trunk * .9 + ribbon * .8 + gold * .6, 0, 1) * face
fg = gblur(fg, .9 * px)
inflate = np.sqrt(np.clip(gblur(fg, 8 * px) * 1.3, 0, 1)) * smooth(.12, .55, fg)
low = gblur(L, 5 * px)
detail = L - gblur(L, 4 * px)
fine = L - gblur(L, 1.3 * px)
swirl = gblur(waves, 1.5 * px)
height = (.40 * inflate + .14 * low + .55 * detail + .25 * fine + .18 * swirl + .16 * smooth(.2, .6, blossoms) * smooth(.4, .9, L)
          + .12 * trunk + .10 * ribbon + .20 * letters + .08 * mount) * face
height -= .12 * moon * (1 - canopy * smooth(.2, .5, blossoms + trunk)) * face              # the moon disc sunk behind the tree
height = gblur(height, .5 * px)
lo, hi = np.percentile(height[face > .9], [.5, 99.6])
height = np.clip((height - lo) / (hi - lo), 0, 1) * face + (1 - face) * .55

# ---- colour ------------------------------------------------------------------------------------------------------------------
col = rgb.copy()
# the frame: the painting bled the soft halo into the outer edge of the tube; keep the tube's own pink, lift its sheen
rim = (1 - face) * inside
tube_pink = np.array([.96, .58, .74], np.float32)
col = col * (1 - rim[..., None] * .35) + tube_pink * (.55 + .45 * L)[..., None] * rim[..., None] * .35
height = np.where(rim > 0, .55 + .3 * smooth(.35, .85, L) * rim, height)

# ---- masks -------------------------------------------------------------------------------------------------------------------
ao = ao_of(height, px) * face + (1 - face)
pearl = np.clip(white * .25 + rim * .15, 0, 1)
smoothness = .52 + .18 * blossoms + .22 * rim + .14 * ribbon + .10 * blue - .10 * trunk
smoothness -= .14 * (1 - ao) + .05 * gblur(np.random.default_rng(7).random(height.shape).astype(np.float32), 2 * px)
smoothness = np.clip(smoothness, .15, .92)
glow = np.clip(moon * smooth(.75, .95, L) * .55 + gold * .5 + letters * .35 + blossoms * deep * .25, 0, 1)

# ---- normal -------------------------------------------------------------------------------------------------------------------
n = sobel_normal(gblur(height, .35 * px), 7.0 * (SIZE / 2048) * px * 1.6)


# ---- sheet: the head on the left, swatches on the right ----------------------------------------------------------------------
def sheet(img, fill):
    img = img.astype(np.float32)
    out = np.empty((SIZE, SIZE) + img.shape[2:], np.float32)
    out[...] = fill
    out[:, :W] = img
    return out


edge_col = tube_pink * .9
col = np.where(inside[..., None], col, edge_col)
base = sheet(col, edge_col)
hgt = sheet(height, .55)
nrm = sheet(n, (0, 0, 1))
msk = sheet(np.stack([pearl, ao, glow, smoothness], -1), (.15, 1, 0, .8))

# swatch column: the side of the frame (u across the thickness: pink tube, a thin white pearl line in the middle)
SW0 = W + 8
u = (np.arange(SIZE - SW0) + .5) / (SIZE - SW0)
line = np.exp(-((u - .5) / .05) ** 2)
sheen = np.cos((u - .5) * math.pi) ** 2
guard = np.clip(tube_pink * (.70 + .30 * sheen[:, None]) * (1 - line[:, None]) + np.array([.98, .92, .95]) * line[:, None], 0, 1)
r0, r1 = 0, SIZE // 4
base[r0:r1, SW0:] = guard[None]
msk[r0:r1, SW0:] = np.stack([.12 + .2 * line, np.ones_like(u), line * .35, .80 + .1 * sheen], -1)[None]
hgt[r0:r1, SW0:] = .55
nrm[r0:r1, SW0:] = (0, 0, 1)
for i, (c, m) in enumerate((((.96, .60, .76), (.12, 1, 0, .85)), ((.97, .94, .95), (.25, 1, 0, .7)), ((.92, .36, .58), (.1, 1, .15, .75)))):
    a, b = SIZE // 4 * (i + 1), SIZE // 4 * (i + 2)
    base[a:b, SW0:] = c
    msk[a:b, SW0:] = m
SWATCH = {'guard': ((SW0 + 4) / SIZE, (SIZE - 4) / SIZE, 1 - (r1 - 4) / SIZE, 1 - 4 / SIZE),
          'pink': ((SW0 + SIZE) / 2 / SIZE, 1 - SIZE * 1.5 / 4 / SIZE), 'white': ((SW0 + SIZE) / 2 / SIZE, 1 - SIZE * 2.5 / 4 / SIZE),
          'deep': ((SW0 + SIZE) / 2 / SIZE, 1 - SIZE * 3.5 / 4 / SIZE)}

save('face_base.png', base)
save('face_normal.png', nrm * .5 + .5)
save('face_mask.png', msk)
np.save(os.path.join(OUT, 'face_height.npy'), hgt.astype(np.float16))
if DEBUG:
    save('dbg_face_height.png', hgt)
    save('dbg_face_classes.png', np.dstack([blossoms + ribbon * .5, trunk + letters, waves * .6 + moon * .4]))
    save('dbg_face_glow.png', msk[..., 2])
print('face maps', SIZE, 'head width', W)

# =========================================================================================================================
# grip sheet
# =========================================================================================================================
G = SIZE
gbase = np.zeros((G, G, 3), np.float32)
ghgt = np.full((G, G), .5, np.float32)
gnrm = np.zeros((G, G, 3), np.float32)
gnrm[..., 2] = 1
gmsk = np.zeros((G, G, 4), np.float32)
gmsk[...] = (.1, 1, 0, .75)
A = G // 2

# ---- region A: unrolled satin wrap ------------------------------------------------------------------------------------------
wrap_len = (WRAP[1] - WRAP[0]) * MMP * 1e3                   # mm
r_mid = np.mean([hw(y) for y in range(WRAP[0], WRAP[1])]) * MMP * 1e3
circ = 2 * math.pi * r_mid * .92                             # elliptic section
a = (np.arange(A) + .5) / A                                  # around: a = 0.5 at the front
t = 1 - (np.arange(A) + .5) / A                              # along: 1 at the top (row 0)
AA, TT = np.meshgrid(a, t)
Ymm = TT * wrap_len
turns = wrap_len / PITCH_MM / STARTS
w = Ymm / PITCH_MM - AA * STARTS                             # helix coordinate: constant along a ribbon, rising to the right
phi = (w + .35) % 1.0
pinkband = (phi < BAND).astype(np.float32)
edge_d = np.minimum(np.minimum(phi, np.abs(phi - BAND)), 1 - phi)            # distance to a ribbon edge (turns)
rib_shape = smooth(0, .07, edge_d)                                         # each ribbon rounds off at its edges
across = np.where(phi < BAND, phi / BAND, (phi - BAND) / (1 - BAND))         # 0..1 across the ribbon it is on
folds = fbm(AA, (w / STARTS) % 1.0, 5, 18, 23, 4)
streak = fbm(AA, (w / STARTS) % 1.0, 3, 60, 37, 3)                         # satin sheen along the ribbon
pink_c = np.array([.96, .52, .70], np.float32)
white_c = np.array([.98, .95, .96], np.float32)
cA = np.where(pinkband[..., None] > .5, pink_c, white_c) * (.86 + .14 * rib_shape[..., None]) * (.9 + .2 * streak[..., None])
hA = .42 + .10 * rib_shape + .06 * (folds - .5) + .03 * (streak - .5)
# the ribbon on top laps over the one below: a small step at the lower edge of every pink ribbon
hA += .05 * smooth(.0, .04, (phi - BAND) % 1.0) * smooth(.30, .20, (phi - BAND) % 1.0)
# small blossoms and petals on the wrap (positions in periodic (a, w) space so the wrap stays seamless)
rng = np.random.default_rng(5)
flowers = np.zeros_like(hA)
fshade = np.zeros_like(hA)
fheart = np.zeros_like(hA)
pix_mm = wrap_len / A                                        # mm per pixel along the grip
for k in range(9):
    a0, y0 = rng.random(), rng.random() * wrap_len
    rad = rng.uniform(3.2, 4.4)                              # mm
    da = ((AA - a0 + .5) % 1.0 - .5) * circ                  # mm around
    dy = Ymm - y0
    cov, sh, he, _ = blossom(da, dy, rad, rng.random() * 6.28)
    flowers = np.maximum(flowers, cov)
    fshade = np.maximum(fshade, cov * sh)
    fheart = np.maximum(fheart, cov * he)
petals = np.zeros_like(hA)
for k in range(14):
    a0, y0 = rng.random(), rng.random() * wrap_len
    ang = rng.random() * 6.28
    da = ((AA - a0 + .5) % 1.0 - .5) * circ
    dy = Ymm - y0
    u_ = (da * math.cos(ang) + dy * math.sin(ang)) / 2.4
    v_ = (-da * math.sin(ang) + dy * math.cos(ang)) / 1.5
    petals = np.maximum(petals, smooth(1.0, .7, np.hypot(u_, v_ * (1 + .3 * u_))))
bloom_c = np.array([1.0, .80, .88], np.float32) * (.85 + .15 * fshade[..., None])
cA = cA * (1 - flowers[..., None]) + bloom_c * flowers[..., None]
cA = cA * (1 - fheart[..., None] * .8) + np.array([.95, .45, .35], np.float32) * fheart[..., None] * .8
cA = cA * (1 - petals[..., None] * .8) + np.array([.98, .70, .82], np.float32) * petals[..., None] * .8
hA += .22 * flowers * (.5 + .5 * fshade) + .10 * petals
gA = fheart * .25
metalA = .08 + .10 * (1 - pinkband)
smoothA = np.clip(.58 + .18 * streak + .1 * flowers, .1, .92)
aoA = np.ones_like(hA)
for r, kk in ((2.0, 1.8), (6, 1.2)):
    aoA *= np.clip(1 - kk * np.clip(gblur(hA, r, wrap_x=True) - hA, 0, 1), 0, 1)
gbase[:A, :A] = cA
ghgt[:A, :A] = hA
gnrm[:A, :A] = sobel_normal(gblur(hA, .6, wrap_x=True), 14.0, wrap_x=True)
gmsk[:A, :A] = np.stack([metalA * np.ones_like(hA), np.clip(aoA, .1, 1), gA, smoothA], -1)

# ---- region B: one petal (u across, v from the heart at the bottom to the notched tip at the top) ----------------------------
yb, xb = np.meshgrid((np.arange(A) + .5) / A, (np.arange(A) + .5) / A, indexing='ij')
vB = 1 - yb                                                  # 0 at the heart, 1 at the tip
uB = xb * 2 - 1                                              # -1..1 across
veins = np.zeros_like(uB)
for k in range(-4, 5):
    line_u = k * .19 * vB ** .8                              # veins fan out from the heart
    veins = np.maximum(veins, np.exp(-((uB - line_u) / (.010 + .008 * vB)) ** 2) * smooth(.05, .2, vB) * (1 - smooth(.85, 1, vB)) * .6)
heartB = smooth(.62, .0, vB) ** 1.3
tipB = smooth(.50, 1.0, vB)
rimB = smooth(.75, 1.0, np.abs(uB) / np.maximum(.25 + .75 * np.sin(np.pi / 2 * np.clip(vB / .7, 0, 1)), .2))   # lighter petal edges
cB = (np.array([.97, .58, .75], np.float32) * (1 - heartB[..., None]) + np.array([.88, .26, .52], np.float32) * heartB[..., None])
cB = cB * (1 - tipB[..., None] * .45) + np.array([1.0, .86, .92], np.float32) * tipB[..., None] * .45
cB = cB * (1 - rimB[..., None] * .45) + np.array([1.0, .92, .95], np.float32) * rimB[..., None] * .45
cB = cB * (1 - veins[..., None] * .18) + np.array([.90, .42, .62], np.float32) * veins[..., None] * .18
hB = .5 + .08 * veins - .05 * heartB
gbase[:A, A:] = cB
ghgt[:A, A:] = hB
gnrm[:A, A:] = sobel_normal(gblur(hB, .8), 10.0)
gmsk[:A, A:] = np.stack([np.full_like(hB, .1), 1 - .25 * heartB, .10 + .12 * heartB, .62 + .1 * tipB], -1)

# ---- region C: the flower heart, stamens radiating from a golden centre ----------------------------------------------------
yc, xc = np.meshgrid((np.arange(G - A) + .5) / (G - A) * 2 - 1, (np.arange(A) + .5) / A * 2 - 1, indexing='ij')
rc, ac = np.hypot(xc, yc), np.arctan2(yc, xc)
stam = np.zeros_like(rc)
tips = np.zeros_like(rc)
for k in range(28):
    th = 2 * math.pi * k / 28 + .3 * math.sin(k * 2.3)
    ln = .62 + .25 * ((k * 7) % 5) / 4
    d_line = np.abs(np.sin(ac - th)) * rc
    stam = np.maximum(stam, np.exp(-(d_line / .012) ** 2) * (np.cos(ac - th) > 0) * smooth(.18, .25, rc) * smooth(ln + .02, ln - .04, rc))
    tx, ty = ln * math.cos(th), ln * math.sin(th)
    tips = np.maximum(tips, np.exp(-((xc - tx) ** 2 + (yc - ty) ** 2) / .0012))
centreC = smooth(.24, .16, rc)
cC = np.array([.97, .62, .76], np.float32) * np.ones_like(rc)[..., None]
cC = cC * (1 - stam[..., None]) + np.array([.98, .78, .55], np.float32) * stam[..., None]
cC = cC * (1 - tips[..., None]) + np.array([.95, .55, .15], np.float32) * tips[..., None]
cC = cC * (1 - centreC[..., None]) + np.array([.88, .62, .30], np.float32) * centreC[..., None]
hC = .45 + .35 * stam + .45 * tips + .3 * centreC
gbase[A:, :A] = cC
ghgt[A:, :A] = hC
gnrm[A:, :A] = sobel_normal(gblur(hC, .7), 12.0)
gmsk[A:, :A] = np.stack([np.full_like(rc, .1), np.ones_like(rc), np.clip(tips * .8 + centreC * .4, 0, 1), np.full_like(rc, .6)], -1)

# ---- region D: swatches (glossy pink, white satin, deep pink, gold) ---------------------------------------------------------
q = (G - A) // 4
for i, (c, m) in enumerate((((.96, .58, .74), (.12, 1, 0, .86)), ((.98, .95, .96), (.2, 1, 0, .72)), ((.90, .34, .56), (.1, 1, .1, .78)),
                            ((.95, .70, .35), (.6, 1, .2, .75)))):
    gbase[A + q * i:A + q * (i + 1), A:] = c
    gmsk[A + q * i:A + q * (i + 1), A:] = m
# the cord strip of the collar (first swatch): a bright crown across u
u = (np.arange(G - A) + .5) / (G - A)
crown = np.cos((u - .5) * math.pi) ** 2
gbase[A:A + q, A:] = (np.array([.80, .42, .58]) + np.array([.18, .20, .20]) * crown[:, None])[None]
GSWATCH = {'cord_u': ((A + 2) / G, (G - 2) / G), 'cord_v': 1 - (A + q * .5) / G, 'white': ((A + G) / 2 / G, 1 - (A + q * 1.5) / G),
           'deep': ((A + G) / 2 / G, 1 - (A + q * 2.5) / G), 'gold': ((A + G) / 2 / G, 1 - (A + q * 3.5) / G)}

save('grip_base.png', gbase)
save('grip_normal.png', gnrm * .5 + .5)
save('grip_mask.png', gmsk)
np.save(os.path.join(OUT, 'grip_height.npy'), ghgt.astype(np.float16))
if DEBUG:
    save('dbg_grip_height.png', ghgt)

json.dump({'mm_per_px': MMP * 1e3, 'top_px': TOP, 'bottom_px': BOT, 'height_m': HEIGHT_M,
           'head': {'top_px': HEAD_TOP, 'bottom_px': HEAD_BOT, 'half_px': HALF, 'scale': SCALE, 'size': SIZE, 'width_px': W, 'rim_px': RIM_PX},
           'rows': rows.tolist(), 'half': [float(v) for v in half], 'centre': [float(v) for v in centre],
           'collar': COLLAR, 'wrap': WRAP, 'pommel': POMMEL,
           'unrolled': {'size': A, 'pitch_mm': PITCH_MM, 'band': BAND, 'starts': STARTS, 'phase': .35, 'length_mm': wrap_len},
           'petal': {'u0': A / G, 'u1': 1.0, 'v0': 1 - A / G, 'v1': 1.0}, 'heart': {'u0': 0, 'u1': A / G, 'v0': 0, 'v1': 1 - A / G},
           'swatch': SWATCH, 'grip_swatch': GSWATCH},
          open(os.path.join(OUT, 'outline.json'), 'w'), indent=1)
print('grip maps', G, 'wrap', round(wrap_len, 1), 'mm,', round(turns, 2), 'turns, circumference', round(circ, 1), 'mm')
