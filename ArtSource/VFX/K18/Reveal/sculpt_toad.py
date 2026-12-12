"""The FPT toad, seated, as signed distance fields -> meshes (system Python: numpy, scipy, scikit-image).

    python sculpt_toad.py <out.npz> [voxel]

Built after the toad painted on the paddle: wide head, scowling brows over big eyes, gritted teeth, red headband with the knot and
two tails, slicked hair, orange polo, dark shorts, orange socks, white-blue shoes. Units: 1 = about the width of the cheeks / 1.6; the seat is
z = 0, the toad faces -y, +x is on the right of the viewer. Parts are separate closed meshes so colours and edges stay crisp.
Output per part: V, F, C (sRGB), G (gloss), W (bone weights), id of the part; plus the ambient occlusion of the whole figure.
"""
import sys
import numpy as np
from scipy import ndimage as ndi
from skimage.measure import marching_cubes

OUT = sys.argv[1]
VOX = float(sys.argv[2]) if len(sys.argv) > 2 else .0125
A = lambda *v: np.array(v, np.float32)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# ---- distance fields on P = (x, y, z) arrays -------------------------------------------------------------------------------
def rot(P, axis, deg):
    c, s = np.cos(np.radians(deg)), np.sin(np.radians(deg))
    x, y, z = P
    if axis == 'x':
        return x, c * y + s * z, -s * y + c * z
    if axis == 'y':
        return c * x - s * z, y, s * x + c * z
    return c * x + s * y, -s * x + c * y, z


def sub(P, c):
    return P[0] - c[0], P[1] - c[1], P[2] - c[2]


def ell(P, c, r):
    x, y, z = sub(P, c)
    k0 = np.sqrt((x / r[0]) ** 2 + (y / r[1]) ** 2 + (z / r[2]) ** 2)
    k1 = np.sqrt((x / r[0] ** 2) ** 2 + (y / r[1] ** 2) ** 2 + (z / r[2] ** 2) ** 2)
    return k0 * (k0 - 1) / np.maximum(k1, 1e-6)


def sph(P, c, r):
    x, y, z = sub(P, c)
    return np.sqrt(x * x + y * y + z * z) - r


def cap(P, a, b, ra, rb=None):
    rb = ra if rb is None else rb
    a, b = np.asarray(a, float), np.asarray(b, float)
    d = b - a
    x, y, z = sub(P, a)
    t = np.clip((x * d[0] + y * d[1] + z * d[2]) / (d @ d), 0, 1)
    return np.sqrt((x - t * d[0]) ** 2 + (y - t * d[1]) ** 2 + (z - t * d[2]) ** 2) - (ra + (rb - ra) * t)


def chain(P, pts, rs, k=.03):
    out = None
    for (a, b), (r, s) in zip(zip(pts, pts[1:]), zip(rs, rs[1:])):
        c = cap(P, a, b, r, s)
        out = c if out is None else smin(out, c, k)
    return out


def box(P, c, h, r=.0):
    x, y, z = sub(P, c)
    qx, qy, qz = np.abs(x) - h[0] + r, np.abs(y) - h[1] + r, np.abs(z) - h[2] + r
    return np.sqrt(np.maximum(qx, 0) ** 2 + np.maximum(qy, 0) ** 2 + np.maximum(qz, 0) ** 2) + np.minimum(np.maximum(np.maximum(qx, qy), qz), 0) - r


def smin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * .25


def smax(a, b, k):
    return -smin(-a, -b, k)


def mir(P):
    return np.abs(P[0]), P[1], P[2]


# ---- the figure -----------------------------------------------------------------------------------------------------------------
def cranium(P):
    return smin(ell(P, (0, .02, 1.36), (.82, .60, .45)), ell(P, (0, .05, 1.72), (.63, .55, .48)), .20)


def head_base(P):
    h = cranium(P)
    h = smin(h, ell(P, (0, -.36, 1.29), (.56, .36, .31)), .16)
    M = mir(P)
    h = smin(h, ell(M, (.36, -.33, 1.66), (.31, .27, .32)), .09)
    return h


def mouth_q(P):
    """2D field of the mouth (xz), negative inside: a slanted, gritted grimace"""
    x, z = P[0], P[2]
    zc = 1.225 - .30 * x * x + .05 * x
    half_h = (.070 - .05 * x) * np.sqrt(np.clip(1 - (np.abs(x) / .31) ** 3, 0, 1))
    return np.maximum(np.abs(z - zc) - half_h, (np.abs(x) - .31)), zc


def head(P):
    h = head_base(P)
    M = mir(P)
    lid = chain(M, [(.62, -.40, 1.52), (.44, -.62, 1.405), (.22, -.685, 1.42)], (.035, .05, .035), .05)
    h = smin(h, lid, .06)
    brow = chain(M, [(.66, -.26, 1.70), (.60, -.49, 1.865), (.43, -.655, 1.905), (.26, -.735, 1.81), (.135, -.765, 1.655)], (.035, .07, .095, .10, .085), .07)
    h = smin(h, brow, .05)
    h = smin(h, ell(P, (0, -.50, 1.53), (.12, .25, .12)), .10)             # the bridge of the nose
    q, _ = mouth_q(P)
    h = np.where(P[1] < -.2, np.maximum(h, -np.maximum(q, -(h + .085))), h)
    lip = np.abs(q - .022) - .016                                            # a rolled lip round the mouth
    h = np.where((P[1] < -.2) & (np.abs(h) < .08), smin(h, np.maximum(lip, h - .016), .03), h)
    nos = np.sqrt(((M[0] - .08) / .034) ** 2 + ((P[2] - 1.475) / .022) ** 2) - 1
    h = np.where(P[1] < -.45, np.maximum(h, -np.maximum(nos * .025, -(h + .03))), h)
    eye = sph(M, (.345, -.47, 1.625), .256)
    return np.maximum(h, -eye)                                              # room for the eyeballs


def teeth(P):
    h = head_base(P)
    q, zc = mouth_q(P)
    groove = np.minimum(np.abs(((P[0] + .06) % .145) - .0725), np.abs(P[2] - zc - .004) + .003)
    return np.where(P[1] < -.2, np.maximum(np.maximum(h + .042, q - .02), -(h + .16)) + .012 * np.exp(-(groove / .011) ** 2), .5)


def eyes(P):
    return sph(mir(P), (.345, -.47, 1.625), .247)


def headband(P):
    c = cranium(P)
    zt = P[2] - (2.015 - .05 * (P[1] + .5) + .015 * np.cos(P[0] * 2))
    wr = .010 * np.sin(zt * 70 + 5 * P[0])
    b = np.maximum(np.abs(c - .018) - .040 + wr, np.abs(zt) - .125)
    knot = smin(sph(P, (-.60, .20, 1.99), .10), ell(P, (-.66, .27, 1.95), (.07, .09, .09)), .04)
    return smin(b, knot, .04)


def tails(P):
    out = None
    for pts, tilt in (([(-.62, .22, 2.02), (-.80, .26, 2.17), (-1.00, .25, 2.17), (-1.20, .24, 2.10), (-1.36, .26, 2.22)], 1), ([(-.62, .24, 1.96), (-.80, .30, 1.90), (-1.00, .30, 1.93), (-1.16, .30, 1.88), (-1.30, .30, 1.96)], -1)):
        Q = (P[0], (P[1] - .26) * 2.6 + .26, P[2])                            # ribbons: thin along y
        pq = [(a, (b - .26) * 2.6 + .26, c) for a, b, c in pts]
        d = chain(Q, pq, (.05, .115, .125, .09, .02), .05) / 1.6
        out = d if out is None else np.minimum(out, d)
    return out


def hair(P):
    h = smin(ell(P, (0, .10, 2.05), (.52, .47, .30)), ell(P, (.02, -.14, 2.25), (.33, .28, .15)), .12)
    u = P[0] * 1.0 + .25 * np.sin(P[1] * 3.0)
    h = h + .020 * np.abs(np.sin(u * 21)) ** .7 - .006
    return np.maximum(h, -(P[2] - 2.03))


SHOULDER, ELBOW, WRIST, FIST = (.50, .03, .74), (.80, -.04, .38), (.73, -.50, .43), (.71, -.64, .45)


def arms(P):
    M = mir(P)
    a = chain(M, [SHOULDER, ELBOW], (.155, .165), .05)
    a = smin(a, chain(M, [ELBOW, (.77, -.28, .40), WRIST], (.165, .185, .15), .06), .07)
    f = ell(M, (.71, -.63, .45), (.185, .17, .165))
    for i, x in enumerate((.585, .668, .752, .832)):
        f = smin(f, chain(M, [(x, -.70, .57 - .01 * i), (x, -.80, .50), (x, -.785, .385)], (.055, .062, .052), .02), .022)
    f = smin(f, chain(M, [(.57, -.60, .58), (.60, -.75, .545), (.68, -.83, .535)], (.055, .058, .05), .03), .02)
    return smin(a, f, .05)


def legs(P):
    M = mir(P)
    return chain(M, [(.415, -.56, .06), (.45, -.69, -.28), (.46, -.70, -.50)], (.17, .150, .135), .04)


def socks(P):
    M = mir(P)
    s = cap(M, (.45, -.70, -.28), (.46, -.70, -.56), .165, .160)
    return np.maximum(smin(s, np.maximum(cap(M, (.45, -.70, -.22), (.45, -.70, -.36), .190), np.abs(M[2] + .292) - .034), .03), np.abs(M[2] + .42) - .16)


def shoe_frame(P):
    M = mir(P)
    x, y, z = M
    return x - .46 - (-.70 - y) * .16, y, z                                   # toes a little outward


def shoes(P):
    Q = shoe_frame(P)
    up = smin(ell(Q, (0, -.72, -.60), (.215, .27, .23)), ell(Q, (0, -1.02, -.66), (.235, .25, .18)), .12)
    up = smin(up, ell(Q, (0, -.60, -.58), (.19, .19, .22)), .06)
    tongue = box(rot(sub(Q, (0, -.86, -.45)), 'x', -32), (0, 0, 0), (.115, .03, .13), .03)
    up = smin(up, tongue, .03)
    up = np.maximum(up, -(Q[2] + .80))
    for i, (y, z) in enumerate(((-.86, -.50), (-.94, -.545), (-1.01, -.575))):
        up = smin(up, cap(Q, (-.15, y + .02, z - .03), (.15, y + .02, z - .03), .034), .012)
        up = np.minimum(up, cap(Q, (-.12, y, z + .012), (.12, y, z + .012), .03))
    return up


def soles(P):
    Q = shoe_frame(P)
    d2 = smin(np.sqrt((Q[0] / .245) ** 2 + ((Q[1] + 1.02) / .275) ** 2) - 1, np.sqrt((Q[0] / .205) ** 2 + ((Q[1] + .66) / .26) ** 2) - 1, .25) * .22
    mid = np.maximum(np.abs(Q[0]) - .20, np.abs(Q[1] + .84) - .22)
    d2 = smin(d2, mid, .06)
    return smax(d2, np.abs(Q[2] + .775) - .062, .03)


def shorts(P):
    M = mir(P)
    s = ell(P, (0, .06, .15), (.52, .42, .28))
    K, E = np.array((.385, -.50, .20)), np.array((.445, -.665, -.075))
    dv = (E - K) / np.linalg.norm(E - K)
    t = chain(M, [(.24, .0, .17), tuple(K), tuple(E + dv * .1)], (.27, .270, .255), .06)
    along = (M[0] - E[0]) * dv[0] + (M[1] - E[1]) * dv[1] + (M[2] - E[2]) * dv[2]
    t = np.maximum(t, along)
    cuff = np.maximum(cap(M, tuple(K), tuple(E + dv * .1), .288, .272), np.abs(along + .055) - .05)
    t = t + .006 * np.sin(M[2] * 30 + 8 * M[1])
    s = smin(s, t, .07)
    s = np.maximum(s, -np.where(M[1] > -.30, P[2] + .105, P[2] + .3))
    return smin(s, cuff, .02)


def torso(P):
    t = smin(ell(P, (0, .03, .42), (.53, .42, .46)), ell(P, (0, .04, .74), (.49, .36, .28)), .12)
    return smin(t, ell(P, (0, -.12, .40), (.43, .35, .34)), .10)


def shirt(P):
    M = mir(P)
    t = torso(P)
    folds = .010 * np.sin(P[2] * 26 + 9 * np.abs(P[0]) + 3 * np.sin(P[0] * 7)) * smooth(.62, .30, P[2]) * smooth(.12, .42, np.abs(P[0]))
    t = t + folds
    t = np.maximum(t, -(P[2] - .105 - .05 * np.cos(P[0] * 4)))
    hem = np.maximum(np.abs(torso(P) - .012) - .022, np.abs(P[2] - .155 - .05 * np.cos(P[0] * 4)) - .035)
    t = np.minimum(t, hem)
    sl = cap(M, (.44, .03, .80), (.70, -.01, .51), .205, .235)
    n = (.64, -.06, -.72)
    along = (M[0] - .44) * .64 + (M[1] - .03) * -.10 + (M[2] - .80) * -.72
    sl = np.maximum(sl, along - .335)
    cuff = np.maximum(cap(M, (.44, .03, .80), (.70, -.01, .51), .22, .25), np.abs(along - .305) - .032)
    t = smin(t, np.minimum(sl, cuff), .05)
    # collar flaps and placket
    flap = box(rot(rot(sub(M, (.185, -.315, .83)), 'y', 33), 'x', -28), (0, 0, 0), (.175, .032, .085), .025)
    t = smin(t, flap, .015)
    plack = np.maximum(np.abs(torso(P) - .012) - .016, np.maximum(np.abs(P[0]) - .055, np.abs(P[2] - .62) - .14))
    t = np.where(P[1] < 0, np.minimum(t, plack), t)
    for z in (.70, .58):
        t = np.minimum(t, np.where(P[1] < 0, np.maximum(torso(P) - .045, np.sqrt(P[0] ** 2 + (P[2] - z) ** 2) - .022), 9))
    return t


def straps(P):
    M = mir(P)
    t = torso(P)
    s = np.maximum(np.abs(t - .030) - .032, np.maximum(np.abs(M[0] - (.335 + .10 * (P[2] - .5))) - .062, -(P[2] - .22)))
    buckle = np.maximum(np.abs(t - .05) - .035, np.maximum(np.abs(M[0] - .325) - .078, np.abs(P[2] - .47) - .042))
    return np.where(P[1] < .25, np.minimum(s, buckle), .5)


# ---- colours (sRGB) ---------------------------------------------------------------------------------------------------------------
GREEN, DGREEN, LGREEN, CREAM, INK = A(.40, .72, .10), A(.22, .50, .07), A(.60, .86, .20), A(.95, .86, .66), A(.05, .04, .04)
RED, HAIR, ORANGE, NAVY, WHITE, BLUE, STRAP = A(.83, .10, .05), A(.055, .055, .075), A(.95, .42, .06), A(.075, .085, .125), A(.93, .92, .89), A(.10, .30, .62), A(.22, .13, .08)


def col_skin(V, f):
    x, y, z = V.T
    n = np.sin(x * 9 + 2 * np.sin(z * 7)) * np.sin(z * 11 + 1.3) * np.sin(y * 8 + x * 3)
    t = smooth(.2, 2.0, z)
    c = DGREEN + (GREEN - DGREEN) * np.clip(.45 + .75 * smooth(.45, -.35, y), 0, 1)[:, None]
    c = c + (LGREEN - c) * (.55 * smooth(1.75, 2.0, z) * smooth(.1, -.5, y))[:, None]
    spots = smooth(.28, .40, n) * smooth(-.35, .0, y) * (z > 1.0)
    return c * (1 - .28 * spots)[:, None]


def col_head(V, f):
    x, y, z = V.T
    c = col_skin(V, f)
    ax = np.abs(x)
    zb = 1.505 - .23 * smooth(.28, .80, ax) - .05 * smooth(.0, .3, ax)
    cm = smooth(.030, -.030, z - zb) * smooth(.06, -.16, y) * smooth(.86, .72, ax)
    cr = CREAM * (1 - .30 * smooth(1.12, .98, z))[:, None]
    c = c * (1 - cm[:, None]) + cr * cm[:, None]
    P = tuple(V.T)
    q, _ = mouth_q(P)
    hb = head_base(P)
    dark = (y < -.25) * np.maximum(smooth(.012, -.004, q) * smooth(-.006, -.02, hb), 0)
    line = (y < -.25) * np.exp(-((q - .004) / .012) ** 2) * .9
    c = c * (1 - np.clip(dark + line, 0, 1)[:, None]) + INK * np.clip(dark + line, 0, 1)[:, None]
    nos = np.sqrt(((ax - .08) / .036) ** 2 + ((z - 1.475) / .024) ** 2)
    d = (y < -.45) * smooth(1.15, .85, nos)
    c = c * (1 - d[:, None]) + INK * d[:, None]
    eye = np.sqrt((ax - .345) ** 2 + (y + .47) ** 2 + (z - 1.625) ** 2)      # the lids go dark where they meet the eyeballs
    d = smooth(.288, .262, eye)
    c = c * (1 - .92 * d[:, None]) + INK * .92 * d[:, None]
    return c


def col_teeth(V, f):
    x, y, z = V.T
    _, zc = mouth_q(tuple(V.T))
    g = np.minimum(np.abs(((x + .06) % .145) - .0725), np.abs(z - zc - .004) + .003)
    k = np.exp(-(g / .011) ** 2)
    return WHITE * .98 * (1 - .75 * k[:, None]) + A(.25, .16, .14) * .75 * k[:, None]


def col_shirt(V, f):
    x, y, z = V.T
    return ORANGE * (.80 + .20 * smooth(.1, .75, z))[:, None]


def col_shorts(V, f):
    ax, y, z = np.abs(V[:, 0]), V[:, 1], V[:, 2]
    c = np.repeat(NAVY[None], len(V), 0)
    side = smooth(.585, .61, ax) * (z > -.1)
    st = side * smooth(.075, .065, np.abs(z - .17))
    st2 = side * smooth(.028, .020, np.abs(z - .17))
    c = c * (1 - st[:, None]) + WHITE * st[:, None]
    return c * (1 - st2[:, None]) + ORANGE * st2[:, None]


def col_shoes(V, f):
    Q = shoe_frame(tuple(V.T))
    qx, y, z = Q
    c = np.repeat(WHITE[None], len(V), 0)
    panel = smooth(-.97, -.95, y) * smooth(-.72, -.74, y) + smooth(-.56, -.54, y)
    laces = smooth(-.80, -.83, y) * smooth(-.60, -.58, z) * (np.abs(qx) < .17)
    b = np.clip(panel + laces * (y > -1.05), 0, 1)[:, None]
    return c * (1 - b) + BLUE * b


flat = lambda k: (lambda V, f: np.repeat(k[None], len(V), 0))
B = ['hips', 'spine', 'head', 'uarmL', 'uarmR', 'farmL', 'farmR', 'thighL', 'thighR', 'shinL', 'shinR']       # L = -x


def weights(V, kind):
    x, y, z = V.T
    w = np.zeros((len(V), len(B)), np.float32)
    ix = {b: i for i, b in enumerate(B)}
    right = x > 0
    if kind == 'head':
        w[:, ix['head']] = 1
    elif kind == 'arms':
        s, e = np.array(SHOULDER), np.array(ELBOW)
        d = e - s
        ax = np.abs(x)
        t = ((ax - s[0]) * d[0] + (y - s[1]) * d[1] + (z - s[2]) * d[2]) / (d @ d)
        f = smooth(.72, 1.08, t + np.clip(-y - .10, 0, 1) * 1.6)
        for side, m in (('L', ~right), ('R', right)):
            w[m, ix['farm' + side]] = f[m]
            w[m, ix['uarm' + side]] = 1 - f[m]
    elif kind == 'shirt':
        ax = np.abs(x)
        sl = smooth(.40, .62, ax + .10 * (z - .7)) * smooth(.34, .50, z)
        h = smooth(.34, .10, z) * (1 - sl)
        for side, m in (('L', ~right), ('R', right)):
            w[m, ix['uarm' + side]] = sl[m]
        w[:, ix['hips']] = h
        w[:, ix['spine']] = np.clip(1 - sl - h, 0, 1)
    elif kind == 'shorts':
        t = smooth(-.02, -.34, y) * smooth(.0, .14, np.abs(x))
        kn = smooth(.0, .16, (-.46 - y) * .9 + (.14 - z) * .45) * t
        for side, m in (('L', ~right), ('R', right)):
            w[m, ix['thigh' + side]] = (t - kn)[m]
            w[m, ix['shin' + side]] = kn[m]
        w[:, ix['hips']] = 1 - t
    elif kind == 'legs':
        f = smooth(.10, -.04, z)
        for side, m in (('L', ~right), ('R', right)):
            w[m, ix['shin' + side]] = f[m]
            w[m, ix['thigh' + side]] = 1 - f[m]
    elif kind == 'shin':
        for side, m in (('L', ~right), ('R', right)):
            w[m, ix['shin' + side]] = 1
    return w


# name: field, bounds, voxel factor, colour, gloss, weights
GROUPS = [
    ('head', head, (-1.0, -1.0, .80, 1.0, .75, 2.30), .85, col_head, .52, 'head'), ('teeth', teeth, (-.48, -1.0, 1.02, .48, -.3, 1.42), .7, col_teeth, .75, 'head'),
    ('eyes', eyes, (-.66, -.80, 1.32, .66, -.15, 1.94), 1.0, flat(WHITE), .92, 'head'), ('band', headband, (-.85, -.75, 1.70, .80, .75, 2.18), .85, flat(RED), .40, 'head'),
    ('tails', tails, (-1.55, -.0, 1.65, -.45, .55, 2.42), 1.0, flat(RED * .92), .38, 'head'), ('hair', hair, (-.62, -.50, 1.92, .62, .68, 2.46), .8, flat(HAIR), .68, 'head'),
    ('arms', arms, (-1.05, -.95, .10, 1.05, .30, 1.0), .95, col_skin, .55, 'arms'), ('legs', legs, (-.70, -.95, -.72, .70, -.35, .40), 1.1, col_skin, .55, 'legs'),
    ('socks', socks, (-.72, -.97, -.66, .72, -.45, -.18), 1.1, flat(ORANGE * .95), .30, 'shin'), ('shoes', shoes, (-.95, -1.40, -.86, .95, -.35, -.25), .95, col_shoes, .60, 'shin'),
    ('soles', soles, (-.95, -1.40, -.88, .95, -.35, -.66), 1.0, flat(WHITE * .96), .50, 'shin'), ('shorts', shorts, (-.80, -1.02, -.36, .80, .56, .54), 1.0, col_shorts, .35, 'shorts'),
    ('shirt', shirt, (-1.05, -.60, .0, 1.05, .56, 1.12), .9, col_shirt, .35, 'shirt'), ('straps', straps, (-.62, -.60, .15, .62, .40, 1.10), .9, flat(STRAP), .45, 'shirt')]

out = {'names': np.array([g[0] for g in GROUPS]), 'bones': np.array(B)}
total = 0
scene = None
gx, gy, gz = np.meshgrid(np.arange(-1.6, 1.1, .03), np.arange(-1.45, .8, .03), np.arange(-.9, 2.5, .03), indexing='ij')
Pc = (gx.astype(np.float32), gy.astype(np.float32), gz.astype(np.float32))
for name, f, b, vf, cf, gl, wk in GROUPS:
    v = VOX * vf
    ax_ = [np.arange(b[i], b[i + 3] + v, v, dtype=np.float32) for i in range(3)]
    P = np.meshgrid(*ax_, indexing='ij')
    D = f(tuple(P)).astype(np.float32)
    D = ndi.gaussian_filter(D, .5)
    V, F, _, _ = marching_cubes(D, 0.0)
    V = V * v + np.array(b[:3])
    if np.einsum('ij,ij->', V[F[:, 0]], np.cross(V[F[:, 1]], V[F[:, 2]])) < 0:
        F = F[:, ::-1]                                                    # faces outwards
    C = np.clip(cf(V.astype(np.float32), f), 0, 1)
    out[name + '_V'], out[name + '_F'], out[name + '_C'] = V.astype(np.float32), F.astype(np.int32), C.astype(np.float32)
    out[name + '_G'] = np.full(len(V), gl, np.float32)
    out[name + '_W'] = weights(V, wk)
    d = f(Pc)
    scene = d if scene is None else np.minimum(scene, d)
    total += len(F)
    print(name, len(V), len(F), flush=True)
# decals: small sheets laid on the cloth (the FPT lettering on the headband, the logo on the chest)
for name, f, cx, cz, w_, h_, tilt, bone in (('decal_band', headband, .0, 2.045, .34, .14, 0, 'head'), ('decal_logo', shirt, .165, .555, .205, .141, 3, 'spine')):
    nu, nv = 33, 17
    u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv))
    dx, dz = (u - .5) * w_, (v - .5) * h_
    c_, s_ = np.cos(np.radians(tilt)), np.sin(np.radians(tilt))
    X, Zz = cx + dx * c_ - dz * s_, cz + dx * s_ + dz * c_
    Y = np.full_like(X, -1.2)
    for _ in range(90):
        Y = Y + np.clip(f((X, Y, Zz)), -.02, .05) * .8
    V = np.stack([X, Y - .008, Zz], -1).reshape(-1, 3).astype(np.float32)
    i, j = np.meshgrid(np.arange(nu - 1), np.arange(nv - 1))
    a = (j * nu + i).ravel()
    F = np.concatenate([np.stack([a, a + 1, a + nu + 1], 1), np.stack([a, a + nu + 1, a + nu], 1)]).astype(np.int32)
    W = np.zeros((len(V), len(B)), np.float32)
    W[:, B.index(bone)] = 1
    out[name + '_V'], out[name + '_F'], out[name + '_W'], out[name + '_UV'] = V, F, W, np.stack([u, v], -1).reshape(-1, 2).astype(np.float32)

# ambient occlusion: how quickly the field opens along the normal
for name, *_ in GROUPS:
    V, F = out[name + '_V'], out[name + '_F']
    n = np.zeros_like(V)
    fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    for i in range(3):
        np.add.at(n, F[:, i], fn)
    n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9
    ao = np.ones(len(V))
    for h in (.06, .14, .28):
        q = (V + n * h - A(-1.6, -1.45, -.9)) / .03
        s = ndi.map_coordinates(scene, q.T, order=1, mode='nearest')
        ao *= np.clip(.35 + .65 * s / h, .2, 1)
    out[name + '_AO'] = ao.astype(np.float32)
    out[name + '_N'] = n.astype(np.float32)
np.savez_compressed(OUT, **out)
print('TOAD', total, 'triangles ->', OUT)
