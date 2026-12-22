"""The head of the Dragon Ruby, after the painting on the paddle (system Python: numpy, scipy, scikit-image).

    python sculpt_head.py <out.npz> [voxel]

Head units: x forward (snout tip at .94), y left, z up, the jaw hinge at the origin; landmarks measured on the paddle's art
(eye .26 .19, brow .37 .33, nose .83 .22, wavy upper lip, horns as long as the head). The skin is one distance field per part ->
marching cubes -> scales raised on the vertices; horns, teeth, spikes and fins are swept surfaces.
Every part: V, F (tris), C (linear rgb), R (roughness), M (metal), J (jaw weight), L (lid weight: + upper, - lower), K (flap weight), mat name.
"""
import sys
import numpy as np
from scipy.spatial import cKDTree
from skimage.measure import marching_cubes

OUT = sys.argv[1]
VOX = float(sys.argv[2]) if len(sys.argv) > 2 else .006
rng = np.random.default_rng(11)
A = lambda *v: np.array(v, float)

# linear colours picked on the painting
DEEP, RED, HOT, GOLD, PALE, DARK, BONE = A(.085, .002, .005), A(.44, .008, .013), A(.70, .055, .014), A(.80, .40, .060), A(.90, .66, .26), A(.018, .002, .003), A(.86, .70, .42)


def sm(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def crom(P, n):
    """Catmull-Rom through the rows of P, n points"""
    P = np.asarray(P, float)
    E = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]])
    u = np.linspace(0, len(P) - 1, n)
    i = np.minimum(u.astype(int), len(P) - 2)
    t = (u - i)[:, None]
    p0, p1, p2, p3 = E[i], E[i + 1], E[i + 2], E[i + 3]
    return .5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t ** 2 + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3)


# ---- primitives ------------------------------------------------------------------------------------------------------------------
class Ell:
    def __init__(self, c, r, k=.05, col=RED, op='add', pitch=0., yaw=0., rough=.42, metal=0.):
        self.c, self.r, self.k, self.col, self.op, self.rough, self.metal = A(*c), A(*r), k, col, op, rough, metal
        cp, sp, cy, sy = np.cos(np.radians(pitch)), np.sin(np.radians(pitch)), np.cos(np.radians(yaw)), np.sin(np.radians(yaw))
        self.R = np.array([[cy, sy, 0], [-sy, cy, 0], [0, 0, 1]]) @ np.eye(3)
        self.R = np.array([[cp, 0, sp], [0, 1, 0], [-sp, 0, cp]]) @ self.R
        m = np.max(self.r) + k
        self.lo, self.hi = self.c - m, self.c + m

    def d(self, x, y, z):
        x, y, z = x - self.c[0], y - self.c[1], z - self.c[2]
        R = self.R
        a, b, c = R[0, 0] * x + R[0, 1] * y + R[0, 2] * z, R[1, 0] * x + R[1, 1] * y + R[1, 2] * z, R[2, 0] * x + R[2, 1] * y + R[2, 2] * z
        r = self.r
        k0 = np.sqrt((a / r[0]) ** 2 + (b / r[1]) ** 2 + (c / r[2]) ** 2)
        k1 = np.sqrt((a / r[0] ** 2) ** 2 + (b / r[1] ** 2) ** 2 + (c / r[2] ** 2) ** 2)
        return k0 * (k0 - 1) / np.maximum(k1, 1e-6)


class Chain:
    def __init__(self, P, r, k=.03, col=RED, op='add', n=None, rough=.42, metal=0., flat=None):
        P = np.asarray(P, float)
        n = n or max(len(P) * 5, 8)
        self.P = crom(P, n)
        self.r = np.interp(np.linspace(0, len(P) - 1, n), np.arange(len(P)), r)
        self.k, self.col, self.op, self.rough, self.metal = k, col, op, rough, metal
        m = self.r.max() + k
        self.lo, self.hi = self.P.min(0) - m, self.P.max(0) + m

    def d(self, x, y, z):
        out = None
        for a, b, ra, rb in zip(self.P[:-1], self.P[1:], self.r[:-1], self.r[1:]):
            v = b - a
            px, py, pz = x - a[0], y - a[1], z - a[2]
            t = np.clip((px * v[0] + py * v[1] + pz * v[2]) / max(v @ v, 1e-12), 0, 1)
            e = np.sqrt((px - t * v[0]) ** 2 + (py - t * v[1]) ** 2 + (pz - t * v[2]) ** 2) - (ra + (rb - ra) * t)
            out = e if out is None else np.minimum(out, e)
        return out


class Fn:
    """any function of x, y, z with a box"""

    def __init__(self, f, lo, hi, k=.01, col=RED, op='sub', rough=.42, metal=0.):
        self.f, self.lo, self.hi, self.k, self.col, self.op, self.rough, self.metal = f, A(*lo), A(*hi), k, col, op, rough, metal

    def d(self, x, y, z):
        return self.f(x, y, z)


def smin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * .25


def field(prims, X, Y, Z):
    """signed distance on a grid given by its axes (y >= 0 half)"""
    g = np.full((len(X), len(Y), len(Z)), .5, np.float32)
    for p in prims:
        i0, i1 = np.searchsorted(X, [p.lo[0], p.hi[0]])
        j0, j1 = np.searchsorted(Y, [p.lo[1], p.hi[1]])
        k0, k1 = np.searchsorted(Z, [p.lo[2], p.hi[2]])
        if i1 <= i0 or j1 <= j0 or k1 <= k0:
            continue
        x, y, z = X[i0:i1, None, None], Y[None, j0:j1, None], Z[None, None, k0:k1]
        d = np.broadcast_to(p.d(x, y, z), (i1 - i0, j1 - j0, k1 - k0)).astype(np.float32)
        s = g[i0:i1, j0:j1, k0:k1]
        g[i0:i1, j0:j1, k0:k1] = smin(s, d, p.k) if p.op == 'add' else -smin(-s, d, p.k)
    return g


def paint(prims, V, base=RED):
    """colour, roughness and metal at the vertices: the primitives' own, by closeness"""
    x, y, z = V[:, 0], np.abs(V[:, 1]), V[:, 2]
    W = np.full(len(V), 1e-6)
    C, R, M = np.outer(W, base), W * .42, W * 0.
    for p in prims:
        if p.op == 'sub' and p.col is None:
            continue
        m = np.all((V * [1, 1, 1] * 1. >= -9), 1)
        d = np.full(len(V), 9.)
        q = np.stack([x, y, z], 1)
        m = np.all((q >= p.lo) & (q <= p.hi), 1)
        if not m.any():
            continue
        d[m] = np.abs(p.d(x[m], y[m], z[m]))
        w = np.exp(-(d / .010)) * (1 if p.op == 'add' else 1.6)
        W += w
        C += w[:, None] * p.col
        R += w * p.rough
        M += w * p.metal
    return C / W[:, None], R / W, M / W


# ---- the skull --------------------------------------------------------------------------------------------------------------------
EYE, ER = A(.275, .165, .185), .078
GAZE = A(.50, .855, .02)
GAZE /= np.linalg.norm(GAZE)
EU = np.cross(GAZE, A(0, 0, 1.))                                 # toward the snout
EU /= np.linalg.norm(EU)
EV = np.cross(EU, GAZE)
if EU[0] < 0:
    EU, EV = -EU, EV
SLANT = np.radians(-23)                                          # the inner corner lies lower: the scowl of the painting
EU, EV = EU * np.cos(SLANT) + EV * np.sin(SLANT), -EU * np.sin(SLANT) + EV * np.cos(SLANT)


def lid_curve(upper, n=21, r=1.0, grow=1.0):
    """the edge of a lid on the eyeball: angles u (toward the snout) and v (up), radians"""
    u = np.linspace(-1, 1, n)
    a = u * np.radians(60)
    v = np.radians(30 if upper else -28) * (1 - np.abs(u) ** 2.1) ** .85 * grow
    if upper:
        v = v * (1 - .52 * sm(-.35, 1., u))
    d = GAZE * (np.cos(a) * np.cos(v))[:, None] + EU * (np.sin(a) * np.cos(v))[:, None] + EV * np.sin(v)[:, None]
    return EYE + d * ER * r


def eye_opening(x, y, z):
    """negative inside the almond (roughly in distance units)"""
    px, py, pz = x - EYE[0], y - EYE[1], z - EYE[2]
    r = np.sqrt(px * px + py * py + pz * pz) + 1e-6
    a, b, c = (px * EU[0] + py * EU[1] + pz * EU[2]) / r, (px * EV[0] + py * EV[1] + pz * EV[2]) / r, (px * GAZE[0] + py * GAZE[1] + pz * GAZE[2]) / r
    v = np.arcsin(np.clip(b, -1, 1))
    ua = np.arctan2(a, c) / np.radians(60)
    q = np.clip(1 - np.abs(ua) ** 2.1, 0, 1) ** .85
    top, bot = np.radians(30) * q * (1 - .52 * sm(-.35, 1., ua)), -np.radians(28) * q
    d = np.maximum(v - top, bot - v) * r
    d = np.where((np.abs(ua) > 1) | (c < 0), np.maximum(d, (np.abs(ua) - 1) * r), d)
    return np.maximum(d, -(r - ER * .6))


LIP = [(-.06, .275, .062), (.05, .268, .000), (.18, .240, .064), (.335, .204, .058), (.430, .178, .000), (.545, .162, -.046), (.640, .168, -.056), (.722, .170, -.022), (.800, .156, -.002), (.880, .114, -.010), (.922, .054, .014), (.932, 0, .024)]
LIP_J = [(-.06, .270, .055), (.05, .262, -.008), (.18, .236, .034), (.335, .202, .022), (.430, .178, -.020), (.556, .166, -.046), (.68, .166, -.062), (.79, .152, -.052), (.875, .110, -.024), (.918, .052, .006), (.928, 0, .016)]
LIPC = crom(LIP, 120)


def lip_z(x):
    return np.interp(x, LIPC[:, 0], LIPC[:, 2])


def lip_y(x):
    return np.interp(x, LIPC[:, 0], LIPC[:, 1])


def mouth_cut(x, y, z):
    """the mouth: everything under the lip line, hollowed up into the palate"""
    zl = lip_z(np.clip(x, -.06, .93)) + .012
    inside = lip_y(np.clip(x, -.06, .93)) - .035 - y
    arch = .065 * np.clip(inside / .08, 0, 1) ** .6 * sm(.92, .80, x) * sm(-.02, .10, x)
    return np.maximum(z - zl - arch, -(x + .015))


def upper_prims():
    p = []
    a = p.append
    # masses
    a(Ell((-.03, 0, .220), (.34, .258, .235), .08))
    a(Ell((-.22, 0, .10), (.23, .268, .27), .10))                 # into the neck
    a(Ell((.22, 0, .165), (.24, .205, .155), .10))
    a(Chain([(.28, 0, .12), (.48, 0, .095), (.66, 0, .085), (.80, 0, .085)], (.175, .148, .140, .128), .09))
    a(Chain([(.30, .07, .11), (.50, .062, .085), (.68, .060, .070), (.80, .055, .065)], (.135, .110, .105, .092), .07))
    a(Ell((.06, .200, .060), (.200, .122, .160), .06))
    a(Ell((.02, .215, .245), (.150, .075, .110), .06))             # the temple              # jaw muscle
    a(Chain([(.46, .125, .085), (.34, .175, .080), (.20, .222, .085), (.04, .245, .11), (-.10, .235, .15)], (.036, .054, .064, .062, .042), .035))    # cheekbone
    # the nose: two bulbs, a tip, the wings and the holes
    a(Ell((.836, .076, .156), (.112, .090, .094), .022, RED * 1.15, rough=.22))
    a(Ell((.906, 0, .146), (.058, .062, .070), .022, RED * 1.15, rough=.22))
    a(Ell((.770, 0, .190), (.085, .074, .058), .03, rough=.30))
    a(Chain([(.905, .020, .205), (.860, .062, .238), (.800, .104, .240), (.745, .128, .205)], (.016, .026, .028, .014), .012, RED * 1.15, rough=.24))      # the flare over the nostril
    a(Chain([(.940, .082, .112), (.938, .124, .160), (.882, .168, .200), (.792, .184, .176), (.768, .172, .108), (.838, .154, .064)], (.017, .026, .031, .032, .025, .013), .014, RED * 1.2, rough=.24))
    a(Ell((.872, .150, .140), (.074, .066, .036), .010, DARK, 'sub', pitch=-26, rough=.3))
    a(Ell((.838, .112, .130), (.056, .056, .034), .012, DARK, 'sub', pitch=-22, rough=.3))
    # folds across the bridge
    for i, x in enumerate((.708, .644, .580, .516, .456)):
        w, h = .086 + .009 * i, .208 + .0125 * i
        a(Chain([(x - .034, w + .044, h - .082), (x - .010, w * .86, h - .026), (x + .018, 0, h + .014)], (.014, .030, .035), .006, RED * 1.12, rough=.26))
    # the snarl: folds pulled up beside the nose and over the fangs
    for P, q in (([(.775, .160, .062), (.715, .166, .098), (.630, .152, .134), (.560, .140, .152)], (.012, .022, .021, .010)),
                 ([(.735, .172, .022), (.655, .174, .056), (.565, .164, .092), (.480, .158, .118)], (.012, .024, .024, .012)),
                 ([(.640, .172, -.012), (.560, .176, .022), (.470, .184, .058), (.395, .196, .078)], (.012, .023, .024, .012)),
                 ([(.520, .172, -.012), (.440, .190, .022), (.350, .214, .048)], (.010, .020, .012))):
        a(Chain(P, q, .012, RED * 1.08, rough=.27))
    # brows: a heavy ridge that ends in a bulb over the inner corner of the eye
    a(Chain([(.466, .066, .214), (.438, .128, .246), (.370, .202, .278), (.264, .250, .318), (.140, .262, .388), (.02, .250, .455), (-.13, .226, .520)], (.052, .080, .082, .070, .060, .047, .020), .020, HOT * .6 + RED * .4, rough=.30))
    a(Chain([(.424, .184, .208), (.352, .238, .232), (.262, .272, .272), (.170, .282, .322)], (.020, .031, .030, .015), .010, HOT * .7 + RED * .3, rough=.28))      # its lower lip, right over the eye
    for x0, y0 in ((.488, .018), (.470, .046)):                      # the frown
        a(Chain([(x0, y0, .262), (x0 - .045, y0 + .012, .300), (x0 - .100, y0 + .020, .348)], (.014, .024, .014), .010, RED * 1.05, rough=.28))
    a(Ell((.468, .114, .238), (.064, .066, .064), .016, GOLD * .40 + HOT * .60, rough=.26, metal=.15))
    a(Chain([(.38, .085, .335), (.26, .125, .388), (.11, .145, .440), (-.06, .140, .490)], (.034, .043, .040, .020), .022, RED))
    a(Chain([(.38, 0, .325), (.23, 0, .392), (.05, 0, .440), (-.15, 0, .455)], (.044, .050, .052, .05), .04, RED))
    # under the eye: a bag and the ridge that runs to the nose
    a(Chain([(.420, .150, .118), (.345, .195, .105), (.250, .222, .098), (.165, .228, .120)], (.022, .031, .031, .022), .014, RED * .9))
    a(Chain([(.70, .125, .105), (.58, .128, .118), (.47, .135, .128), (.40, .150, .130)], (.016, .024, .024, .016), .03, RED))
    a(Chain([(.72, .140, .040), (.60, .142, .045), (.48, .150, .050), (.38, .175, .060)], (.022, .028, .028, .022), .03, RED))
    # eyelids: a bulge around the ball, opened as an almond, with a rolled rim
    a(Ell(EYE, (ER * 1.17,) * 3, .022, RED * .55, rough=.35))
    a(Fn(eye_opening, EYE - .14, EYE + .14, .006, DEEP * .4, 'sub', rough=.22))
    a(Ell(EYE, (ER * 1.025,) * 3, .004, DEEP * .6, 'sub', rough=.2))
    a(Chain(lid_curve(True, r=1.10), np.full(21, .0125), .008, DARK * 1.5 + RED * .12, n=40, rough=.24))
    a(Chain(lid_curve(False, r=1.09), np.full(21, .0100), .008, DEEP * .9 + HOT * .12, n=40, rough=.22))
    a(Chain(lid_curve(True, r=1.24, grow=1.42), np.full(21, .0125), .012, RED * .8, n=40, rough=.36))
    a(Chain(lid_curve(True, r=1.38, grow=1.75), np.full(21, .0110), .014, RED * .8, n=40, rough=.36))
    a(Chain(lid_curve(False, r=1.22, grow=1.42), np.full(21, .0100), .012, RED * .7, n=40, rough=.36))
    # the mouth
    a(Fn(mouth_cut, (-.05, 0, -.5), (1.1, .5, .15), .012, DEEP * .8, 'sub', rough=.25))
    a(Chain([(x, y - .017, z + .006) for x, y, z in LIP], np.full(len(LIP), .0165), .006, A(.30, .020, .026), n=90, rough=.14))      # the gum
    a(Chain([(x, y, z + .004) for x, y, z in LIP], np.interp(np.arange(len(LIP)), [0, 1, 6, 8, 11], [.013, .018, .022, .023, .019]), .010, GOLD, n=90, rough=.30, metal=.55))
    a(Chain([(x, y + .006, z + .036) for x, y, z in LIP[2:10]], np.full(8, .020), .018, RED * 1.1, n=50, rough=.33))
    for x in np.linspace(.18, .78, 12):                               # ridges of the palate
        a(Chain([(x, lip_y(x) - .055, lip_z(x) + .055), (x + .02, 0, lip_z(x) + .080)], (.007, .009), .010, DEEP * 2.4, rough=.22))
    return p


def jaw_prims():
    p = []
    a = p.append
    a(Chain([(-.02, .200, -.060), (.14, .190, -.100), (.32, .158, -.118), (.50, .126, -.118), (.66, .118, -.104), (.775, .092, -.090), (.845, .040, -.080), (.855, 0, -.078)],
            (.078, .084, .072, .058, .052, .050, .047, .047), .03))
    a(Ell((.06, .185, -.120), (.150, .080, .100), .04))                     # the angle of the jaw
    a(Chain([(.05, 0, -.145), (.30, 0, -.158), (.55, 0, -.148), (.78, 0, -.124)], (.095, .084, .068, .056), .06, RED * .8))
    a(Chain([(.10, .10, -.135), (.35, .080, -.145), (.60, .060, -.132), (.78, .04, -.11)], (.070, .060, .048, .040), .05, RED * .85))
    a(Ell((.795, 0, -.140), (.082, .090, .056), .03, RED))                 # chin
    lip = [(max(x, -.02), y * .93, z - .034 + (.030 if x > .74 else 0) * sm(.74, .86, x)) for x, y, z in LIP_J[1:]]
    lip[-1] = (.878, 0, -.030)
    lip[-2] = (.866, .050, -.034)
    lip[-3] = (.820, .098, -.046)
    a(Fn(lambda x, y, z: np.maximum(-(z + .055 + .06 * sm(.2, .6, x) * sm(.80, .6, x) * 0 + .045 * sm(.10, .03, y) * 1.0), y - lip_y(np.clip(x, -.06, .93)) * .93 + .030), (-.2, 0, -.2), (.84, .3, .2), .012, DEEP * 1.2, 'sub', rough=.22))
    a(Chain(lip, (.014, .016, .016, .017, .018, .019, .019, .018, .017, .017), .010, GOLD, n=90, rough=.30, metal=.55))
    for i, x in enumerate(np.linspace(.12, .70, 8)):                       # folds under the jaw
        a(Chain([(x, .13 - .05 * x, -.168), (x + .03, .06, -.195), (x + .04, 0, -.200)], (.010, .014, .015), .016, HOT * .5 + RED * .5, rough=.4))
    return p, np.array(lip)


def mesh_field(prims, lo, hi, vox):
    X, Y, Z = np.arange(lo[0], hi[0], vox), np.arange(0, hi[1], vox), np.arange(lo[2], hi[2], vox)
    g = field(prims, X, Y, Z)
    g = np.concatenate([g[:, :0:-1], g], 1)
    V, F, _, _ = marching_cubes(g, 0, spacing=(vox,) * 3)
    V = V + [X[0], -Y[-1], Z[0]]
    return V, F[:, ::-1]


def normals(V, F):
    n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    N = np.zeros_like(V)
    for i in range(3):
        for j in range(3):
            N[:, j] += np.bincount(F[:, i], n[:, j], len(V))
    return N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-12)


def ao(V, N, radius=.09, rays=20):
    """cheap ambient occlusion: how much surface lies in front of each vertex within the radius"""
    idx = rng.choice(len(V), min(len(V), 60000), False)
    t = cKDTree(V[idx])
    acc = np.zeros(len(V))
    d, i = t.query(V + N * radius * .5, k=24, distance_upper_bound=radius * .62, workers=-1)
    ok = np.isfinite(d)
    acc = np.where(ok, 1 - d / (radius * .62), 0).sum(1) / 24
    return np.exp(-acc * 3.2)


# ---- scales raised on the skin ------------------------------------------------------------------------------------------------------
def seeds(V, N, size, mask, relax=2):
    """Poisson-like seeds on the vertices with a varying spacing"""
    idx = np.flatnonzero(mask)
    order = rng.permutation(idx)
    taken = np.zeros(len(V), bool)
    t = cKDTree(V[idx])
    out = []
    for i in order:
        if taken[i]:
            continue
        out.append(i)
        taken[idx[t.query_ball_point(V[i], size[i])]] = True
    return np.array(out)


SEEDS = {}


def raise_scales(V, F, N, size, height, mask, back, key):
    """each cell is a small plate that rises toward `back`; returns new V, the crease (0 = border) and a random per cell"""
    if key not in SEEDS:
        s = seeds(V, N, size, mask > .02)
        SEEDS[key] = V[s], back[s], size[s], rng.random(len(s))
    P, bk, sz, rnd = SEEDS[key]
    t = cKDTree(P)
    d, i = t.query(V, k=3, workers=-1)
    b, w = bk[i[:, 0]], np.maximum(sz[i[:, 0]], 1e-9)
    # border distance between the two nearest seeds
    a, c = P[i[:, 0]], P[i[:, 1]]
    ac = c - a
    L = np.linalg.norm(ac, axis=1)
    e = ((a + c) / 2 - V)
    edge = np.abs((e * ac).sum(1) / np.maximum(L, 1e-9)) / w
    crease = sm(.0, .17, edge)
    along = ((V - a) * b).sum(1) / w
    dome = crease * (.62 + .38 * np.clip(1 - (d[:, 0] / w) ** 2, 0, 1)) * (1 + .55 * np.clip(along, -1, 1))
    h = height * mask * dome
    r = rnd[i[:, 0]]
    return V + N * h[:, None], crease, r, dome


# ---- swept parts --------------------------------------------------------------------------------------------------------------------
PARTS = {}


def put(name, V, F, C, R=.4, M=0., J=0., L=0., K=0., mat='skin', X=0., E=0.):
    n = len(V)
    f = lambda a: np.broadcast_to(np.asarray(a, np.float32), (n,)).copy()
    PARTS[name] = dict(V=np.asarray(V, np.float32), F=np.asarray(F, np.int32), C=np.broadcast_to(np.asarray(C, np.float32), (n, 3)).copy(), R=f(R), M=f(M), J=f(J), L=f(L), K=f(K), X=f(X), E=f(E), mat=mat)


def grid_faces(m, n, wrap=False, off=0):
    i, j = np.meshgrid(np.arange(m - 1), np.arange(n if wrap else n - 1), indexing='ij')
    j2 = (j + 1) % n
    a, b, c, d = i * n + j, i * n + j2, (i + 1) * n + j2, (i + 1) * n + j
    return np.concatenate([np.stack([a, b, c], -1).reshape(-1, 3), np.stack([a, c, d], -1).reshape(-1, 3)]) + off


def frame_along(P, up):
    T = np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True)
    S = np.cross(T, up)
    S /= np.maximum(np.linalg.norm(S, axis=1, keepdims=True), 1e-9)
    return T, S, np.cross(S, T)


def tube(P, r, sides, up=(0, 0, 1), flat=1.):
    T, S, U = frame_along(P, np.asarray(up, float))
    a = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    V = P[:, None] + (S[:, None] * np.cos(a)[None, :, None] + U[:, None] * np.sin(a)[None, :, None] * flat) * np.broadcast_to(r, (len(P), sides))[..., None]
    return V, a


def merge(items):
    V, F, C, K, X, off = [], [], [], [], [], 0
    for v, f, c, k, x in items:
        V.append(v), F.append(f + off), C.append(c), K.append(k), X.append(x)
        off += len(v)
    return np.concatenate(V), np.concatenate(F), np.concatenate(C), np.concatenate(K), np.concatenate(X)


def blade(base, d, up, length, width, bend, hot=0., m=18, n=9, twist=0., wave=0.):
    """a flame-shaped spike: grooved, red at the root, gold at the edge and the tip"""
    base, d, up = A(*base), A(*d), A(*up)
    d /= np.linalg.norm(d)
    s = np.cross(d, up)
    s /= np.linalg.norm(s)
    u_ = np.cross(s, d)
    t = np.linspace(0, 1, m)
    C = base + np.outer(t, d) * length + np.outer(t ** 2 * bend + wave * np.sin(t * 7) * t * .5, u_) * length
    T, S, U = frame_along(C, u_)
    w = width * (np.sin(np.pi * np.clip(t * .80 + .20, 0, 1)) ** .8) * (1 - t ** 3)
    w[-1] = width * .01
    q = np.linspace(-1, 1, n)
    ang = twist * t
    V, F, col = [], [], []
    for side in (1, -1):
        prof = side * (.30 * (1 - q ** 2) + .05 * np.cos(q * 9))
        pts = C[:, None] + (S[:, None] * q[None, :, None] + U[:, None] * prof[None, :, None]) * w[:, None, None]
        f = grid_faces(m, n, off=len(V) * m * n)
        F.append(f if side > 0 else f[:, ::-1])
        V.append(pts.reshape(-1, 3))
        tt, qq = np.meshgrid(t, q, indexing='ij')
        g = np.clip(sm(.38, 1., tt) * .9 + sm(.62, 1., np.abs(qq)) * .75 * sm(.08, .4, tt) + hot * .5, 0, 1)[..., None]
        groove = (.72 + .28 * np.cos(qq * 9))[..., None]
        c = (DEEP * .8 * (1 - sm(0, .35, tt))[..., None] + (RED * 1.15) * sm(0, .35, tt)[..., None]) * groove
        c = c * (1 - g) + (HOT * (1 - g) + GOLD * g) * g * groove
        col.append(c.reshape(-1, 3))
    k = np.tile(np.repeat(t ** 1.6, n), 2)
    return np.concatenate(V), np.concatenate(F), np.concatenate(col), k, np.tile(np.repeat(t, n), 2)


def both(item):
    v, f, c, k, x = item
    return [item, (v * [1, -1, 1], f[:, ::-1], c, k, x)]


def tooth(base, d, length, r, bend, m=12, n=12):
    base, d, bend = A(*base), A(*d), A(*bend)
    d /= np.linalg.norm(d)
    t = np.linspace(0, 1, m)
    P = base + np.outer(t, d) * length + np.outer(t ** 2, bend) * length
    rr = r * (1 - t ** 1.5) ** .75
    rr[-1] = r * .02
    V, a = tube(P, rr[:, None], n, up=(1, .01, .02))
    c = (GOLD * .35 + BONE * .25)[None] * (1 - sm(0, .3, t))[:, None] + (BONE * 1.0)[None] * sm(0, .3, t)[:, None]
    return V.reshape(-1, 3), grid_faces(m, n, True), np.repeat(c, n, 0), np.zeros(m * n), np.repeat(t, n)


def build():
    up = upper_prims()
    V, F = mesh_field(up, (-.48, 0, -.22), (1.0, .42, .60), VOX)
    print('upper', len(V), len(F))
    skin(up, V, F, 'upper', 0.)
    # the lids and the brow at three times the detail: the eye's close-up
    fv = VOX * .32
    X, Y, Z = np.arange(FLO[0], FHI[0], fv), np.arange(FLO[1], FHI[1], fv), np.arange(FLO[2], FHI[2], fv)
    V, F, _, _ = marching_cubes(field(up, X, Y, Z), 0, spacing=(fv,) * 3)
    V, F = V + [X[0], Y[0], Z[0]], F[:, ::-1]
    print('patch', len(V))
    skin(up, V, F, 'upper_fine', 0., True)
    q = PARTS['upper_fine']
    n = len(q['V'])
    q['F'] = np.concatenate([q['F'], q['F'][:, ::-1] + n])
    q['V'] = np.concatenate([q['V'], q['V'] * np.array([1, -1, 1], np.float32)])
    for k in 'CRMJLKXE':
        q[k] = np.concatenate([q[k]] * 2)
    # the coarse skin leaves the patch free
    c = PARTS['upper']
    a = np.stack([c['V'][:, 0], np.abs(c['V'][:, 1]), c['V'][:, 2]], 1)
    ins = np.all((a > FLO + .010) & (a < FHI - .010), 1)
    c['F'] = c['F'][~ins[c['F']].all(1)]
    jp, lip = jaw_prims()
    V, F = mesh_field(jp, (-.12, 0, -.30), (.96, .34, .06), VOX)
    print('jaw', len(V), len(F))
    skin(jp, V, F, 'jaw', 1.)
    rims(lip)
    horns()
    teeth(lip)
    tongue()
    membrane(lip)
    spikes()
    eye()
    np.savez_compressed(OUT, **{'%s.%s' % (n, k): v for n, p in PARTS.items() for k, v in p.items()}, parts=np.array(list(PARTS)), eye_c=EYE, eye_r=ER, gaze=GAZE, eu=EU, ev=EV)
    print('parts', {n: len(p['F']) for n, p in PARTS.items()}, 'total tris', sum(len(p['F']) for p in PARTS.values()))


FLO, FHI = A(.085, .055, .035), A(.475, .345, .335)
COARSE = []


def skin(prims, V, F, name, jaw, fine=False):
    N = normals(V, F)
    C, R, M = paint(prims, V)
    x, y, z = V[:, 0], np.abs(V[:, 1]), V[:, 2]
    if fine:
        d_, i_ = COARSE[1].query(V, k=4, workers=-1)
        w_ = 1 / np.maximum(d_, 1e-5)
        occ = (COARSE[0][i_] * w_).sum(1) / w_.sum(1)
    else:
        occ = ao(V, N)
        if name == 'upper':
            COARSE[:] = [occ, cKDTree(V)]
    inner = (np.clip(-(N * A(0, 0, 1)).sum(1), 0, 1) if jaw == 0 else 0)
    gold = sm(.25, .5, M)
    eye_d = np.linalg.norm(np.stack([x, y, z], 1) - EYE, axis=1)
    # size of the scales: fine on the muzzle and the lids, larger on the cheeks, the forehead and the back of the skull
    size = np.interp(x, [-.45, -.1, .2, .45, .75, .95], [.050, .044, .034, .026, .021, .017]) * .92
    size *= .55 + .45 * sm(ER * 1.25, ER * 2.6, eye_d)
    nose = sm(.165, .125, np.linalg.norm((np.stack([x, y, z], 1) - A(.86, .07, .17)) / A(1.08, 1.08, 1.02), axis=1))
    folds = sm(.40, .46, x) * sm(.74, .69, x) * sm(.14, .185, z) * (jaw == 0)
    folds = folds * sm(.060, .095, np.linalg.norm(np.stack([x, y, z], 1) - A(.468, .114, .238), axis=1))
    mouth = np.zeros(len(V))
    if jaw == 0:
        mouth = sm(.012, .030, lip_y(np.clip(x, -.06, .93)) - y) * sm(.09, .055, z - lip_z(np.clip(x, -.06, .93))) * sm(-.03, .02, x) * (N[:, 2] < .2)
    else:
        mouth = sm(-.02, .3, N[:, 2]) * sm(.02, .04, lip_y(np.clip(x, -.06, .93)) * .93 - y + .01)
    lidrim = sm(ER * 1.20, ER * 1.07, eye_d)
    mask = (1 - gold) * (1 - nose * .92) * (1 - folds * .75) * (1 - mouth) * (1 - lidrim)
    back = np.tile(A(-1, 0, .25), (len(V), 1)) + np.stack([0 * x, .35 * np.sign(V[:, 1]), 0 * x], 1)
    back -= (back * N).sum(1, keepdims=True) * N
    back /= np.maximum(np.linalg.norm(back, axis=1, keepdims=True), 1e-6)
    V2, crease, r, dome = raise_scales(V, F, N, size, size * .25, mask, back, name.split('_')[0])
    if fine:
        # finer plates and creases round the lids, fading out toward the edge of the patch
        inb = np.min(np.minimum((np.stack([x, y, z], 1) - FLO), (FHI - np.stack([x, y, z], 1))), axis=1)
        fm = sm(.02, .06, inb) * (1 - lidrim) * (1 - gold)
        V2b, cr2, r2, dm2 = raise_scales(V, F, N, np.full(len(V), .0098), np.full(len(V), .0019), fm, back, 'lids')
        q = np.stack([x, y, z], 1) - EYE
        el = np.arcsin(np.clip((q @ EV) / np.maximum(eye_d, 1e-6), -1, 1))
        wr = np.sin(np.abs(el) * 62 + 1.5 * np.sin(q @ EU * 60)) * sm(ER * 1.9, ER * 1.2, eye_d) * (1 - lidrim)
        V2 = V2 + (V2b - V) + N * (wr * .0011)[:, None]
        crease = crease * (1 - fm * .55 * (1 - cr2)) * (1 - .25 * np.clip(-wr, 0, 1))
    # a second, finer grain between and on the scales; long striations on the brows
    V3 = V2 + N * (np.sin(x * 260 + 9 * np.sin(z * 60)) * .00035 * (1 - mouth))[:, None]
    cr = 1 - (1 - crease) * mask
    tint = 1 + (r - .5) * .55 * mask
    C = C * tint[:, None] * (.18 + .82 * cr)[:, None] * (.30 + .70 * occ)[:, None]
    tip = sm(.75, 1.35, dome) * mask                                   # worn, paler tips of the plates
    C = C * (1 - .45 * tip)[:, None] + (HOT * .9 + GOLD * .1) * (.45 * tip)[:, None]
    C = C * (1 - mouth)[:, None] + (A(.20, .010, .012) * (.25 + .75 * occ)[:, None]) * mouth[:, None]
    R = R * (1 - mouth) + .18 * mouth + .10 * (1 - cr) + (r - .5) * .10 * mask
    lid = np.zeros(len(V))
    if jaw == 0:
        near = sm(ER * 1.45, ER * 1.10, eye_d)
        q = ((np.stack([x, y, z], 1) - EYE) @ EV)
        lid = near * np.where(q > 0, 1, -1)
    # the cheek stretches with the jaw
    J = jaw * np.ones(len(V))
    if jaw == 1:
        J = sm(-.10, .06, x)
    put(name, V3, F, C, R, M, J=J, L=lid, mat='skin', X=cr, E=mouth)


def rims(lip):
    """the gold edge of both lips, a bead of its own so it stays crisp"""
    for name, L, j, dz in (('rim_up', LIP, 0., -.006), ('rim_down', lip, 1., .006)):
        P = crom(np.asarray(L, float) + A(.004, .010, dz), 170)
        t = np.linspace(0, 1, 170)
        r = .0105 * (.75 + .25 * np.sin(t * 60) ** 2) * sm(-.01, .06, t) + .001
        V, a = tube(P, r[:, None], 14)
        c = (GOLD * .95)[None] * (.62 + .38 * np.sin(t * 60) ** 2)[:, None]
        put(name, *(lambda v, f, c_, k, x: (v, f, c_))(*merge(both((V.reshape(-1, 3), grid_faces(170, 14, True)[:, ::-1], np.repeat(c, 14, 0), np.zeros(170 * 14), np.zeros(170 * 14))))), .28, .55, J=j, mat='horn')


def horns():
    items = []
    main = crom([(-.050, .135, .385), (-.20, .165, .520), (-.41, .225, .640), (-.68, .290, .720), (-.98, .340, .815), (-1.23, .360, .970), (-1.38, .345, 1.16)], 170)
    fork = crom([(-.34, .205, .600), (-.43, .230, .735), (-.55, .250, .880), (-.63, .240, 1.08)], 90)
    for P, r0, sides, rings in ((main, .092, 44, 1.), (fork, .056, 30, .7)):
        t = np.linspace(0, 1, len(P))
        r = r0 * (1 - t) ** .62 * (1 - .12 * t) + .0015
        V, a = tube(P, r[:, None], sides)
        N = V - P[:, None]
        N /= np.linalg.norm(N, axis=2, keepdims=True)
        # growth rings near the base, long grooves, knuckles
        L = t * (1.55 if sides == 44 else .5)
        ring = np.abs(np.sin(L * 46 + .5 * np.sin(L * 9))) ** 3 * np.exp(-t * 2.6) * rings
        groove = np.cos(a[None] * 9 + 5 * t[:, None] + np.sin(L[:, None] * 13)) * .5 + .5
        h = (.17 * ring[:, None] + .075 * groove * (1 - t[:, None]) + .05 * (np.sin(L * 15)[:, None] ** 2)) * r[:, None]
        V = V + N * h[..., None]
        c0, c1, c2 = GOLD * .32 + DARK, GOLD * .95, PALE
        k = np.clip(.25 + .75 * groove, 0, 1) * (1 - .72 * ring[:, None])
        tt = sm(.0, .9, t)[:, None]
        c = (c0 * (1 - k[..., None]) + c1 * k[..., None]) * (1 - tt[..., None] * .55) + c2 * (tt * .55 * (.5 + .5 * k))[..., None]
        items += both((V.reshape(-1, 3), grid_faces(len(P), sides, True)[:, ::-1], c.reshape(-1, 3), np.zeros(V[..., 0].size), np.repeat(t, sides)))
    # thorns on the ridge of the brow, the cheekbone and the angle of the jaw
    for x, y, z, L, r, d in ((.440, .150, .318, .070, .020, (.10, .35, .95)), (.385, .205, .348, .095, .024, (-.15, .45, .90)), (.300, .250, .378, .125, .028, (-.35, .48, .82)), (.195, .272, .420, .150, .030, (-.55, .46, .72)),
                             (.080, .270, .470, .165, .030, (-.70, .42, .60)), (.150, .285, .105, .085, .022, (-.55, .85, .10)), (.040, .305, .085, .115, .026, (-.70, .75, .02)), (-.070, .300, .110, .135, .028, (-.80, .62, .05))):
        v, f, c, k, x_ = tooth((x, y - .012, z - .018), d, L, r, (-.35, 0, .10), m=16, n=16)
        t = x_[:, None]
        items += both((v, f, (GOLD * .30 + DARK) * (1 - sm(0, .5, t)) + (GOLD * (1 - t * .4) + PALE * t * .5) * sm(0, .5, t), k, x_))
    V, F, C, K, X = merge(items)
    put('horns', V, F, C, .34, .45, mat='horn', X=X)


def teeth(lip):
    U, D = [], []
    lu = np.array(LIPC)

    def at(x, inset=.012):
        return A(x, lip_y(x) - inset, lip_z(x) + .008)
    fang = [(.800, .250, .036, (.10, 0, 0)), (.640, .170, .028, (-.12, 0, 0)), (.728, .092, .019, (0, 0, 0)), (.575, .085, .018, (-.1, 0, 0))]
    small = [(x, .058 - .022 * i / 10, .0135) for i, x in enumerate(np.linspace(.525, .12, 11))]
    for x, L, r, b in fang:
        U += both(tooth(at(x), (.10, .04, -1), L, r, (-.28, -.05, 0)))
    for x, L, r in small:
        U += both(tooth(at(x), (-.15, .02, -1), L, r, (-.15, 0, 0)))
    for x, y in ((.858, .108), (.880, .080), (.895, .050), (.903, .018)):
        U += both(tooth((x - .012, y, lip_z(x) + .006), (.18, .02, -1), .066, .0125, (-.15, 0, 0)))
    ly = lambda x: np.interp(x, lip[:, 0], lip[:, 1])
    lz = lambda x: np.interp(x, lip[:, 0], lip[:, 2])
    for x, L, r in ((.722, .215, .032), (.655, .085, .018), (.800, .070, .016)):
        D += both(tooth((x, ly(x) - .014, lz(x) - .006), (.12, .16, 1), L, r, (-.26, -.10, 0)))
    for i, x in enumerate(np.linspace(.56, .14, 10)):
        D += both(tooth((x, ly(x) - .014, lz(x) - .006), (-.1, 0, 1), .056 - .002 * i, .0130, (-.15, 0, 0)))
    for x, y in ((.822, .078), (.842, .050), (.852, .018)):
        D += both(tooth((x - .014, y, lz(x) - .006), (.10, 0, 1), .052, .0120, (-.15, 0, 0)))
    for name, it, j in (('teeth_up', U, 0.), ('teeth_down', D, 1.)):
        V, F, C, K, X = merge(it)
        put(name, V, F, C, .22, 0., J=j, mat='tooth', X=X)


def tongue():
    P = crom([(.06, 0, -.105), (.22, 0, -.075), (.40, 0, -.070), (.56, 0, -.080), (.70, 0, -.066), (.79, 0, -.028), (.83, 0, .012)], 90)
    t = np.linspace(0, 1, 90)
    w = np.interp(t, [0, .3, .7, .92, 1], [.080, .085, .066, .030, .003])
    V, a = tube(P, w[:, None], 28, flat=.36)
    q = np.cos(a)
    V[..., 2] -= (np.exp(-(q / .22) ** 2) * (np.sin(a) > 0))[None] * w[:, None] * .22
    V[..., 2] += .0025 * np.sin(t * 95)[:, None] * (np.sin(a) > 0)[None]
    c = A(.34, .016, .020) * (1 - t)[:, None] + A(.46, .028, .026) * t[:, None]
    c = np.repeat(c, 28, 0) * np.tile(1 - .5 * np.exp(-(q / .2) ** 2) * (np.sin(a) > 0), 90)[:, None]
    put('tongue', V.reshape(-1, 3), grid_faces(90, 28, True)[:, ::-1], c, .20, 0., J=1., mat='wet', K=np.repeat(t ** 2, 28))


def membrane(lip):
    """the skin at the corner of the mouth, from the upper lip to the lower one"""
    n = 40
    x = np.linspace(-.04, .17, n)
    a = np.stack([x, lip_y(x) - .010, lip_z(x) - .002], 1)
    b = np.stack([np.maximum(x, -.02), np.interp(x, lip[:, 0], lip[:, 1]) - .008, np.interp(x, lip[:, 0], lip[:, 2]) + .002], 1)
    m = 14
    items = []
    for v in np.linspace(0, 1, m):
        items.append(a * (1 - v) + b * v - A(0, .030, 0) * np.sin(np.pi * v))
    V = np.stack(items, 0)
    J = np.repeat(np.linspace(0, 1, m), n)
    c = A(.24, .012, .012) * (.6 + .4 * np.cos(np.linspace(0, 5 * np.pi, m)))[:, None, None] * np.ones((m, n, 3))
    F = grid_faces(m, n)
    V2 = V * [1, -1, 1]
    put('membrane', np.concatenate([V.reshape(-1, 3), V2.reshape(-1, 3)]), np.concatenate([F, F[:, ::-1] + m * n]), np.concatenate([c.reshape(-1, 3)] * 2), .22, 0., J=np.concatenate([J, J]), mat='wet')


def spikes():
    head, jaw = [], []

    def add(dst, *a, **k):
        it = blade(*a, **k)
        dst += both(it)
    r = np.random.default_rng(5)
    # brow flames: they start on the ridge and sweep back over the skull
    for i, (x, y, z, L, w, b) in enumerate([(.40, .105, .300, .17, .030, .35), (.345, .150, .325, .24, .036, .30), (.270, .185, .335, .30, .040, .26), (.180, .205, .350, .34, .042, .22), (.080, .212, .380, .36, .042, .20), (-.02, .205, .415, .34, .040, .2),
                                             (.300, .085, .345, .22, .032, .2), (.190, .105, .385, .27, .036, .2), (.060, .110, .425, .30, .040, .2)]):
        add(head, (x, y - .004, z + .012), (-.88, .20 + .05 * r.uniform(-1, 1), .42), (0, .12, 1), L * 1.12, w * 1.6, b, hot=.6 if i < 3 else .25, wave=.07 * (1 if i % 2 else -1), m=26, n=13)
    # the little crown over the bulb of the brow
    for x, y, z, L in ((.478, .072, .292, .13), (.462, .118, .300, .17), (.428, .060, .330, .15), (.436, .150, .312, .15), (.40, .100, .352, .19)):
        add(head, (x, y, z - .015), (-.30, .18, .93), (-1, 0, .3), L, .023, .30, hot=.9)
    # cheek frill: three fans behind the eye and the corner of the mouth
    for row, (x0, y0, L0, w0, out) in enumerate(((.03, .235, .22, .034, .55), (-.06, .245, .32, .042, .50), (-.17, .240, .42, .050, .42))):
        for j, zc in enumerate(np.linspace(.235, -.115, 8)):
            f = j / 7
            L = 1.22 * L0 * (.80 + .35 * np.sin(np.pi * f)) * r.uniform(.80, 1.2)
            add(head, (x0 - .03 * abs(f - .4), y0 + .022 - .055 * abs(f - .35) * 2, zc), (-.86, out, .34 - .95 * f), (0, .55, .8), L, w0 * r.uniform(1.2, 1.7), r.uniform(-.28, .30), hot=.25 + .55 * (j % 3 == 1), wave=r.uniform(.05, .11) * (1 if j % 2 else -1), m=26, n=13)
    # ears
    add(head, (-.10, .250, .325), (-.74, .58, .38), (0, -.4, 1), .42, .078, .12, hot=.1, m=22, n=13)
    # jaw line and chin
    for i, x in enumerate(np.linspace(.02, .62, 8)):
        add(jaw, (x, .198 - .115 * x, -.140 - .012 * np.sin(x * 5)), (-.70, .46, -.56), (0, .5, -.8), (.27 - .09 * i / 7) * r.uniform(.85, 1.15), .036, -.15, hot=.7, wave=.05)
    for x, y, L in ((.83, .055, .17), (.785, .085, .20), (.72, .095, .19), (.83, .014, .20), (.65, .095, .16)):
        add(jaw, (x, y, -.160), (-.34, .16, -.92), (-1, 0, -.2), L, .025, -.25, hot=.9)
    # small gold spikes around the front of the upper lip
    for x, y, z, L in ((.912, .092, .044, .070), (.885, .124, .030, .080), (.850, .152, .024, .080), (.925, .052, .056, .062), (.79, .168, .036, .070)):
        add(head, (x - .01, y, z), (.42, .62, .25 + 2 * z), (0, 0, 1), L, .010, .3, hot=.7, m=10, n=7)
    # crest between the horns
    for i, x in enumerate(np.linspace(.20, -.26, 7)):
        it = blade((x, 0, np.interp(x, [-.3, .05, .22], [.45, .470, .425]) - .01), (-.74, 0, .67), (-.5, 0, -1), .26 + .20 * i / 6, .042, -.22, hot=.2)
        head.append(it)
    for name, it, j in (('spikes', head, 0.), ('spikes_jaw', jaw, 1.)):
        V, F, C, K, X = merge(it)
        put(name, V, F, C, .38, .10, J=j, K=K, mat='fin', X=X)


def eye():
    """the ball with a bulged cornea, the iris disc behind it (local frame: GAZE is the axis)"""
    n, m = 64, 96
    th = np.linspace(0, np.pi * .62, n)
    ph = np.linspace(0, 2 * np.pi, m, endpoint=False)
    d = GAZE[None, None] * np.cos(th)[:, None, None] + (EU[None, None] * np.cos(ph)[None, :, None] + EV[None, None] * np.sin(ph)[None, :, None]) * np.sin(th)[:, None, None]
    for name, r, mat in (('eyeball', ER * (1 - .0 * th), 'eye'), ('cornea', ER * (1.006 + .055 * sm(.86, .15, th)), 'cornea')):
        V = EYE + d * np.broadcast_to(r, (n,))[:, None, None]
        F = grid_faces(n, m, True)
        V = V.reshape(-1, 3)
        k = np.repeat(th, m)
        put(name, np.concatenate([V, V * [1, -1, 1]]), np.concatenate([F, F[:, ::-1] + n * m]), A(1, 1, 1), .1, 0., mat=mat, X=np.concatenate([k, k]), K=np.concatenate([np.tile(ph, n), np.tile(np.pi * 0 + ph, n)]))


build()
