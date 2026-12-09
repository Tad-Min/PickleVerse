"""Sakura paddle - painted textures for the in-match ball effect and the shop reveal (numpy + Pillow, no Blender).

    python make_sakura_vfx_textures.py <unity VFX/PaddleSkins/Sakura folder>

Writes, all small and procedural:
    Textures/T_Sakura_Petals.png          2x2 sheet of single cherry petals (notched tip, deeper pink at the root, faint veins), RGBA
    Textures/T_Sakura_Glow.png            soft round glow, white, alpha falloff
    Textures/T_Sakura_Sparkle.png         four-pointed sparkle, white
    Textures/T_Sakura_Ribbon.png          the trail's ribbon: bright core across, faint petal spots along
    Reveal/Textures/T_Sakura_Flower.png   2x2 sheet of open five-petal blossoms with stamens, RGBA (cards of the tree's crown)
    Reveal/Textures/T_Sakura_Bark_BaseColor.png, T_Sakura_Bark_Normal.png   tileable cherry bark, 0.30 m per tile
    Reveal/Textures/T_Sakura_Noise.png    four tileable noises (RGBA: broad, medium, fine, speckle), linear, for the meadow and grain
Colours are chosen in linear light as in the Blender demo and written sRGB-encoded (normal maps linear).
"""
import math, os, sys
import numpy as np
from PIL import Image

OUT = os.path.abspath(sys.argv[1])
rng = np.random.default_rng(17)


def srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= .0031308, c * 12.92, 1.055 * np.power(c, 1 / 2.4) - .055)


def sstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def save_rgba(path, rgb_linear, alpha):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    a = np.dstack([srgb(rgb_linear), np.clip(alpha, 0, 1)[..., None]])
    Image.fromarray((a * 255 + .5).astype(np.uint8)[::-1], 'RGBA').save(path, optimize=True)
    print('wrote', os.path.relpath(path, OUT), os.path.getsize(path) // 1024, 'KB')


def petal_width(v):
    """half width of a petal along its length v (0 root, 1 tip), as in the demo's petal mesh"""
    v = np.asarray(v, float)
    w = np.where(v < .7, .22 + .78 * np.sin(np.pi / 2 * np.minimum(v / .7, 1)) ** .8,
                 np.maximum(0, 1 - np.clip((v - .7) / .3, 0, 1) ** 2.4) ** (1 / 2.4))
    return np.maximum(w, .05) * .45


def petal_field(px, py, notch=.10, lean=0.0):
    """signed coverage of one petal in its own frame: py 0..1 root to tip, px across; returns (alpha, along)"""
    v = py
    u = px - lean * v * v
    half = petal_width(np.clip(v, 0, 1))
    tip = 1 - notch * np.exp(-(u / (.3 * .45)) ** 2 / 1.0) * sstep(.55, 1.0, v)
    inside_len = sstep(-.01, .02, v) * (1 - sstep(tip - .02, tip + .005, v))
    inside_w = 1 - sstep(half - .012, half + .004, np.abs(u))
    return inside_len * inside_w, np.clip(v, 0, 1)


# ---- single petals (reveal petals and the ball's petals) ------------------------------------------------------------------
def petals_sheet(size=512):
    cell = size // 2
    rgb = np.zeros((size, size, 3))
    alpha = np.zeros((size, size))
    yy, xx = np.mgrid[0:cell, 0:cell] + .5
    for k in range(4):
        cx, cy = (k % 2) * cell, (k // 2) * cell
        notch = (.08, .12, .10, .06)[k]
        lean = (0, .06, -.05, .03)[k]
        py = (yy / cell - .06) / .88                       # root at the bottom of the cell, tip at the top
        px = (xx / cell - .5) / .88
        a, along = petal_field(px, py, notch, lean)
        root = np.array([.90, .30, .55])
        light = np.array([1.0, .72, .84])
        k2 = (1 - along) ** 2
        col = light[None, None] * (1 - .5 * k2[..., None]) + root[None, None] * .5 * k2[..., None]
        # faint veins from the root, a lighter rim
        ang = np.arctan2(px, np.maximum(py, 1e-3))
        veins = .5 + .5 * np.cos(ang * 22 + k)
        col *= (1 - .06 * veins[..., None] * sstep(.1, .5, along)[..., None])
        half = petal_width(np.clip(py, 0, 1))
        rim = sstep(.55, 1, np.abs(px) / np.maximum(half, 1e-3))
        col = col * (1 - .25 * rim[..., None]) + np.array([1, .93, .96])[None, None] * .25 * rim[..., None]
        rgb[cy:cy + cell, cx:cx + cell] = col
        alpha[cy:cy + cell, cx:cx + cell] = a
    return rgb, alpha


# ---- open blossoms (cards in the crown) --------------------------------------------------------------------------------
def flower_sheet(size=512):
    cell = size // 2
    rgb = np.zeros((size, size, 3))
    alpha = np.zeros((size, size))
    yy, xx = np.mgrid[0:cell, 0:cell] + .5
    X = (xx / cell - .5) * 2.0 / .96
    Y = (yy / cell - .5) * 2.0 / .96
    R = np.hypot(X, Y)
    A = np.arctan2(Y, X)
    light = np.array([1.0, .82, .89])
    heart = np.array([.90, .32, .55])
    for k in range(4):
        spin = rng.random() * 6.28
        cov = np.zeros_like(R)
        shade = np.zeros_like(R)
        for p in range(5):
            a0 = spin + 2 * math.pi * p / 5 + rng.normal() * .06
            # petal frame: along from the centre, across
            along = X * math.cos(a0) + Y * math.sin(a0)
            across = -X * math.sin(a0) + Y * math.cos(a0)
            v = (along - .10) / .92
            c, _ = petal_field(across * (1.02 + .06 * rng.random()), v, notch=.12, lean=0)
            # overlapping petals: the later one on top, a soft shadow along its edge on the one below
            shade = np.maximum(shade * (1 - c), c * (.92 + .08 * np.cos(across * 9)))
            cov = np.maximum(cov, c)
        k2 = np.clip(1 - R, 0, 1) ** 2.5
        col = light[None, None] * (1 - k2[..., None]) + heart[None, None] * k2[..., None]
        col *= (.86 + .14 * shade)[..., None]
        # stamens: thin filaments with golden anthers round the heart
        st = np.zeros_like(R)
        anth = np.zeros_like(R)
        for s in range(16):
            a = rng.random() * 6.28
            L = rng.uniform(.26, .40)
            d = np.abs(-X * math.sin(a) + Y * math.cos(a))
            along = X * math.cos(a) + Y * math.sin(a)
            st = np.maximum(st, (1 - sstep(.006, .016, d)) * sstep(.02, .06, along) * (1 - sstep(L - .02, L, along)))
            ax, ay = math.cos(a) * L, math.sin(a) * L
            anth = np.maximum(anth, 1 - sstep(.020, .036, np.hypot(X - ax, Y - ay)))
        col = col * (1 - st[..., None] * .7) + np.array([.98, .80, .78])[None, None] * st[..., None] * .7
        col = col * (1 - anth[..., None]) + np.array([.95, .55, .12])[None, None] * anth[..., None]
        a = np.maximum(np.maximum(cov, 1 - sstep(.12, .18, R)), np.maximum(st, anth) * (R < .5))   # the heart is filled
        cx, cy = (k % 2) * cell, (k // 2) * cell
        rgb[cy:cy + cell, cx:cx + cell] = col
        alpha[cy:cy + cell, cx:cx + cell] = a
    return rgb, alpha


# ---- glow and sparkle ----------------------------------------------------------------------------------------------------
def glow(size=128):
    yy, xx = np.mgrid[0:size, 0:size] + .5
    r = np.hypot(xx / size - .5, yy / size - .5) * 2
    a = np.clip(1 - r, 0, 1) ** 2.2
    return np.ones((size, size, 3)), a


def sparkle(size=128):
    yy, xx = np.mgrid[0:size, 0:size] + .5
    x, y = xx / size * 2 - 1, yy / size * 2 - 1
    r = np.hypot(x, y)
    core = np.exp(-(r / .10) ** 2)
    rays = np.exp(-(np.abs(x) / .035) ** 2) * np.clip(1 - np.abs(y), 0, 1) ** 3 + np.exp(-(np.abs(y) / .035) ** 2) * np.clip(1 - np.abs(x), 0, 1) ** 3
    diag = (np.exp(-(np.abs(x - y) / .05) ** 2) + np.exp(-(np.abs(x + y) / .05) ** 2)) * np.clip(1 - r / .6, 0, 1) ** 3 * .35
    return np.ones((size, size, 3)), np.clip(core + rays + diag, 0, 1) * np.clip(1 - r, 0, 1) ** .5


def ribbon(w=256, h=64):
    """the trail: a bright core across (v), faint petal-shaped spots along (u, wrapping); value in RGB, coverage in A"""
    r = np.random.default_rng(4)
    yy, xx = np.mgrid[0:h, 0:w] + .5
    v = (yy / h - .5) * 2
    core = np.exp(-(v / .45) ** 2)
    spots = np.zeros((h, w))
    for i in range(14):
        cx, cy = r.random() * w, (r.random() - .5) * .8
        d = np.hypot(((xx - cx + w / 2) % w - w / 2) / 9, (v - cy) / .22)
        spots = np.maximum(spots, np.exp(-d ** 2) * r.uniform(.4, 1))
    a = np.clip(core * .85 + spots * .5 * core ** .3, 0, 1)
    val = np.clip(.75 + .25 * np.exp(-(v / .2) ** 2) + .2 * spots, 0, 1)
    return np.dstack([val, val, val, a])


# ---- tileable cherry bark ----------------------------------------------------------------------------------------------------
def tile_noise(size, beta, lo=1, hi=None, seed=0):
    """periodic fractal noise in 0..1 from a filtered random spectrum"""
    r = np.random.default_rng(seed)
    f = np.fft.fftfreq(size) * size
    fx, fy = np.meshgrid(f, f)
    k = np.hypot(fx, fy)
    spec = (r.normal(size=(size, size)) + 1j * r.normal(size=(size, size))) / np.maximum(k, 1) ** beta
    spec[k < lo] = 0
    if hi:
        spec[k > hi] = 0
    n = np.real(np.fft.ifft2(spec))
    n = (n - n.mean()) / (n.std() + 1e-9)
    return np.clip(.5 + n * .18, 0, 1)


def bark(size=1024):
    """u (x) runs round the branch, v (y) along it. Glossy red-brown, pale horizontal lenticels, dark wavy fissures along the length"""
    yy, xx = np.mgrid[0:size, 0:size] / size
    base = tile_noise(size, 1.6, 2, seed=1)
    fine = tile_noise(size, 1.0, 24, seed=2)
    # lenticels: short horizontal dashes in patches
    lent = np.zeros((size, size))
    patch = tile_noise(size, 2.0, 1, 6, seed=3)
    for i in range(520):
        cx, cy = rng.random(), rng.random()
        w, h = rng.uniform(.018, .065), rng.uniform(.0022, .0055)
        dx = (xx - cx + .5) % 1 - .5
        dy = (yy - cy + .5) % 1 - .5
        e = (dx / w) ** 2 + (dy / h) ** 2
        lent = np.maximum(lent, (1 - sstep(.55, 1.0, e)) * rng.uniform(.6, 1))
    lent *= sstep(.40, .62, patch)
    # fissures: wavy dark lines along the length, a few per tile
    fis = np.zeros((size, size))
    for i in range(7):
        x0 = rng.random()
        wave = sum(rng.uniform(.004, .016) / (j + 1) * np.sin(2 * np.pi * (j + 1) * (yy + rng.random())) for j in range(4))
        d = np.abs((xx - x0 - wave + .5) % 1 - .5)
        width = .0035 + .006 * tile_noise(size, 2.0, 1, 4, seed=10 + i)
        fis = np.maximum(fis, (1 - sstep(width * .4, width, d)) * sstep(.30, .55, tile_noise(size, 2.2, 1, 5, seed=20 + i)))
    col = np.array([.20, .075, .065]) * (1 - base[..., None]) + np.array([.40, .16, .13]) * base[..., None]
    col = col * (.88 + .24 * fine[..., None])
    col = col * (1 - .8 * lent[..., None]) + np.array([.62, .46, .40]) * .8 * lent[..., None]
    col = col * (1 - .85 * fis[..., None]) + np.array([.06, .03, .025]) * .85 * fis[..., None]
    height = base * .6 + fine * .4 + lent * .35 - fis * .9
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * .5
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * .5
    strength = 9.0
    n = np.dstack([-gx * strength, -gy * strength, np.ones_like(gx)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return col, n


if __name__ == '__main__':
    rgb, a = petals_sheet()
    save_rgba(os.path.join(OUT, 'Textures', 'T_Sakura_Petals.png'), rgb, a)
    rgb, a = glow()
    save_rgba(os.path.join(OUT, 'Textures', 'T_Sakura_Glow.png'), rgb, a)
    rgb, a = sparkle()
    save_rgba(os.path.join(OUT, 'Textures', 'T_Sakura_Sparkle.png'), rgb, a)
    p = os.path.join(OUT, 'Textures', 'T_Sakura_Ribbon.png')
    Image.fromarray((ribbon() * 255 + .5).astype(np.uint8), 'RGBA').save(p, optimize=True)
    rgb, a = flower_sheet()
    save_rgba(os.path.join(OUT, 'Reveal', 'Textures', 'T_Sakura_Flower.png'), rgb, a)
    noise = np.dstack([tile_noise(256, 1.8, 1, 12, seed=31), tile_noise(256, 1.4, 2, 24, seed=32), tile_noise(256, 1.0, 8, 96, seed=33),
                       tile_noise(256, .6, 24, 128, seed=34)])
    noise = (noise - noise.min((0, 1))) / (noise.max((0, 1)) - noise.min((0, 1)))
    p = os.path.join(OUT, 'Reveal', 'Textures', 'T_Sakura_Noise.png')
    Image.fromarray((noise * 255 + .5).astype(np.uint8), 'RGBA').save(p, optimize=True)
    print('wrote noise', os.path.getsize(p) // 1024, 'KB')
    col, n = bark()
    p = os.path.join(OUT, 'Reveal', 'Textures', 'T_Sakura_Bark_BaseColor.png')
    os.makedirs(os.path.dirname(p), exist_ok=True)
    Image.fromarray((srgb(col) * 255 + .5).astype(np.uint8)[::-1], 'RGB').save(p, optimize=True)
    print('wrote bark colour', os.path.getsize(p) // 1024, 'KB')
    p = os.path.join(OUT, 'Reveal', 'Textures', 'T_Sakura_Bark_Normal.png')
    Image.fromarray(((n * .5 + .5) * 255 + .5).astype(np.uint8)[::-1], 'RGB').save(p, optimize=True)
    print('wrote bark normal', os.path.getsize(p) // 1024, 'KB')
