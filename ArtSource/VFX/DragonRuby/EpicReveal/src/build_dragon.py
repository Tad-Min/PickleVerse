"""The whole dragon in rig space (system Python).

    python build_dragon.py <head.npz> <dragon.npz>

Every vertex carries s (arc along the body behind the neck joint) and off = (forward, left, up) in metres in the frame of the
spine at s, so one node group (or one vertex shader in Unity) poses everything from a table of spine frames.
Trunk: overlapping modelled scales, golden belly plates, flame fins, four legs, plus the guide hairs and the strands around them.
"""
import sys
import numpy as np
from scipy.spatial import cKDTree
from skimage.measure import marching_cubes
sys.argv, ARGV = [sys.argv[0], '/dev/null'], sys.argv
import importlib.util
import os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import timeline as T

src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'sculpt_head.py'), encoding='utf8').read()
H = {'__name__': 'head'}
exec(compile(src.rsplit('\nbuild()', 1)[0], 'sculpt_head.py', 'exec'), H)       # its primitives, blades and colours
sm, crom, grid_faces, blade, merge, field, Ell, Chain, normals, paint, raise_scales, ao = (H[k] for k in ('sm', 'crom', 'grid_faces', 'blade', 'merge', 'field', 'Ell', 'Chain', 'normals', 'paint', 'raise_scales', 'ao'))
DEEP, RED, HOT, GOLD, PALE, DARK, BONE = (H[k] for k in ('DEEP', 'RED', 'HOT', 'GOLD', 'PALE', 'DARK', 'BONE'))
HS, BODY = T.HS, T.BODY
rng = np.random.default_rng(23)
PARTS = {}
LAT = .95                                                        # the trunk is a little taller than wide
BELLY = np.radians(124)


def put(name, s, off, F, C, R=.4, M=0., J=0., K=0., X=1., E=0., mat='skin', rest=None, lid1=None, lid2=None):
    n = len(s)
    f = lambda a: np.broadcast_to(np.asarray(a, np.float32), (n,)).copy()
    PARTS[name] = dict(s=np.asarray(s, np.float32), off=np.asarray(off, np.float32), F=np.asarray(F, np.int32), C=np.broadcast_to(np.asarray(C, np.float32), (n, 3)).copy(), R=f(R), M=f(M), J=f(J), K=f(K), X=f(X), E=f(E),
                       rest=np.asarray(off if rest is None else rest, np.float32), mat=mat)
    if lid1 is not None:
        PARTS[name]['lid1'], PARTS[name]['lid2'] = np.asarray(lid1, np.float32), np.asarray(lid2, np.float32)


# ---- the head, moved into rig space --------------------------------------------------------------------------------------------------
def head(path):
    z = np.load(path, allow_pickle=True)
    EYE, ER, EU, EV = z['eye_c'], float(z['eye_r']), z['eu'], z['ev']
    for n in z['parts']:
        n = str(n)
        g = lambda k: z['%s.%s' % (n, k)]
        V = g('V').astype(float)
        L = g('L')
        lids = [None, None]
        if np.any(L):
            q = np.stack([V[:, 0], np.abs(V[:, 1]), V[:, 2]], 1) - EYE
            sg = np.sign(V[:, 1] + 1e-9)
            res = []
            for deg in (17, 34):
                a = np.radians(deg) * np.where(L > 0, -L * 1.0, -L * .55)     # the upper lid does most of the way
                # rotate about EU: up (EV) toward the gaze
                c, s_ = np.cos(a), np.sin(a)
                G = np.cross(EV, EU) if np.dot(np.cross(EV, EU), z['gaze']) > 0 else -np.cross(EV, EU)
                u, v, w = q @ EU, q @ EV, q @ G
                v2, w2 = v * c + w * s_, -v * s_ + w * c
                d = np.outer(v2 - v, EV) + np.outer(w2 - w, G)
                d[:, 1] *= sg
                res.append(d * HS)
            # quadratic through rest, half and full blink: p + b * lid1 + b^2 * lid2
            lids = [4 * res[0] - res[1], 2 * res[1] - 4 * res[0]]
        off = np.stack([(V[:, 0] + .15) * HS, V[:, 1] * HS, (V[:, 2] - .05) * HS], 1)
        F = g('F')
        eye = str(g('mat')) in ('eye', 'cornea')                                 # the eye keeps its angle in K: not a flutter weight
        put('head_' + n, np.zeros(len(V)), off, F, g('C'), g('R'), g('M'), g('J'), 0. if eye else g('K'), g('X'), g('E'), str(g('mat')), rest=V, lid1=lids[0], lid2=lids[1])
        if eye:
            m, h = 96, len(V) // 2
            F = np.where((F < m), 0, np.where((F >= h) & (F < h + m), h, F))            # one vertex at the pole
            F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])] if F.shape[1] == 3 else F
            PARTS['head_' + n]['F'] = np.asarray(F, np.int32)
            PARTS['head_' + n]['PC'], PARTS['head_' + n]['PS'] = np.cos(g('K')).astype(np.float32), np.sin(g('K')).astype(np.float32)


def at(s, phi, h=0.):
    """offset of a point on the trunk: phi from the back (0) round the left side (pi/2), h above the hide"""
    r = T.radius(s) + h
    return np.stack([np.zeros_like(r), r * np.sin(phi) * LAT, r * np.cos(phi)], -1)


# ---- the trunk ------------------------------------------------------------------------------------------------------------------------
def trunk():
    m, n = 620, 44
    s = np.linspace(-.03, BODY, m)
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    S, Aa = np.meshgrid(s, a, indexing='ij')
    put('trunk', S.ravel(), at(S.ravel(), Aa.ravel(), -.006 * T.radius(S.ravel()) / .15 - .001), grid_faces(m, n, True)[:, ::-1], DEEP * .55, .45, rest=np.stack([S.ravel(), np.sin(Aa.ravel()) * .15, np.cos(Aa.ravel()) * .15], 1) * 2)


def scales():
    cols = 23
    dphi = 2 * BELLY / cols
    m, n = 7, 7
    v, u = np.meshgrid(np.linspace(0, 1, m), np.linspace(-1, 1, n), indexing='ij')
    # outline: a rounded shield with a blunt point
    w = np.clip(1 - np.clip((v - .30) / .70, 0, 1) ** 2.3, 0, 1) ** .60
    w = np.maximum(w, .02)
    edge = np.maximum(np.abs(u), np.clip((v - .72) / .28, 0, 1))
    rows, rs = [], 0.0
    while rs < BODY - .10:
        rows.append(rs)
        rs += .585 * float(T.radius(rs)) * dphi * 1.0 + .0008
    S, O, C, R, X, rest, tips = [], [], [], [], [], [], []
    f = grid_faces(m, n)[:, ::-1]
    base = []
    k = 0
    for i, s0 in enumerate(rows):
        r = float(T.radius(s0))
        wid = r * dphi
        ph = (np.arange(cols + (i % 2)) - (cols - 1 + (i % 2)) / 2) * dphi
        for p in ph:
            if abs(p) > BELLY + dphi * .2:
                continue
            j1, j2, j3, j4 = rng.normal(0, 1, 4)
            L = wid * 1.42 * (1 + .05 * j1)
            uu = u * w * (.545 + .012 * j2)
            ss = s0 + v * L - .25 * wid
            pp = p + uu * dphi
            keel = np.exp(-(u / .16) ** 2) * .035 * np.sin(np.pi * np.clip(v, 0, 1))
            hgt = (.075 + .235 * v ** 1.3 + .13 * (1 - u ** 2) * np.sin(np.pi * np.clip(v * .8 + .15, 0, 1)) + keel - .20 * np.clip((edge - .80) / .20, 0, 1) ** 1.6 + .012 * j3 * v) * wid
            q = at(ss.ravel(), pp.ravel(), hgt.ravel())
            S.append(ss.ravel())
            O.append(q)
            t = np.clip(1 + .20 * j4, .55, 1.5)
            up = np.cos(p)
            c = RED * t * (.86 + .22 * up)
            vv, ee = v.ravel()[:, None], edge.ravel()[:, None]
            c = c * (.10 + .90 * sm(.10, .52, vv)) + (HOT * .95 + GOLD * .12) * .42 * sm(.62, .95, vv) * sm(1.0, .5, ee)
            c = c * (1 - .72 * sm(.84, 1., ee))
            C.append(c)
            R.append(np.clip(.27 + .05 * j2 + .16 * sm(.8, 1, edge.ravel()), .12, .7))
            X.append(1 - .7 * sm(.82, 1, edge.ravel()))
            rest.append(np.stack([ss.ravel() * 2 + j1, pp.ravel() * .3 + j2, hgt.ravel() * 2 + j3], 1))
            base.append(f + k * m * n)
            k += 1
    print('scales', k)
    put('scales', np.concatenate(S), np.concatenate(O), np.concatenate(base), np.concatenate(C), np.concatenate(R), 0., X=np.concatenate(X), rest=np.concatenate(rest))


def belly():
    m, n = 9, 25
    v, q = np.meshgrid(np.linspace(0, 1, m), np.linspace(-1, 1, n), indexing='ij')
    items, s0, k = [], -.02, 0
    S, O, C, R, X, F, rest = [], [], [], [], [], [], []
    f = grid_faces(m, n)[:, ::-1]
    half = np.pi - BELLY
    while s0 < BODY - .16:
        r = float(T.radius(s0))
        L = .36 * r
        j = rng.normal(0, 1, 3)
        ss = s0 + v * L * 1.55 - .30 * r * (1 - q ** 2) * -.35                 # the middle runs ahead: a shallow chevron
        ph = np.pi + q * half * 1.02
        e = np.clip((v - .80) / .20, 0, 1)
        h = (.015 + .165 * v ** 1.2 + .035 * np.sin(np.pi * v) - .16 * e ** 1.7 + .012 * np.cos(q * 26 + j[0]) * v) * r * .62 - .004 * r
        S.append(ss.ravel())
        O.append(at(ss.ravel(), ph.ravel(), h.ravel()))
        t = 1 + .10 * j[1]
        c = (GOLD * .92 * t) * (.16 + .84 * sm(.12, .55, v.ravel()))[:, None] + PALE * .30 * sm(.55, .92, v.ravel())[:, None] * sm(1.0, .7, np.abs(q.ravel()))[:, None]
        c = c * (1 - .70 * e.ravel()[:, None]) * (.80 + .20 * np.cos(q.ravel() * 26 + j[0]))[:, None]
        c = c * (1 - .55 * sm(.86, 1, np.abs(q.ravel())))[:, None]
        C.append(c)
        R.append(np.full(m * n, .32))
        X.append(1 - .6 * e.ravel())
        rest.append(np.stack([ss.ravel() * 2 + j[0], q.ravel() * .3, h.ravel() * 3 + j[1]], 1))
        F.append(f + k * m * n)
        k += 1
        s0 += L
    put('belly', np.concatenate(S), np.concatenate(O), np.concatenate(F), np.concatenate(C), np.concatenate(R), .35, X=np.concatenate(X), rest=np.concatenate(rest), mat='horn')
    # the thin golden line between the belly and the flanks
    m, n = 900, 8
    s = np.linspace(-.02, BODY - .1, m)
    items = []
    for sg in (1, -1):
        r = .040 * T.radius(s) * (1 + .12 * np.sin(s * 160))
        c = at(s, np.full(m, sg * BELLY), .030 * T.radius(s))
        nrm = np.stack([0 * s, np.full(m, np.sin(sg * BELLY)), np.full(m, np.cos(BELLY))], 1)
        tan = np.stack([0 * s, np.full(m, np.cos(sg * BELLY)), np.full(m, -np.sin(sg * BELLY))], 1)
        a = np.linspace(0, 2 * np.pi, n, endpoint=False)
        P = c[:, None] + (nrm[:, None] * np.cos(a)[None, :, None] + tan[:, None] * np.sin(a)[None, :, None]) * r[:, None, None]
        items.append((np.repeat(s, n), P.reshape(-1, 3)))
    F = grid_faces(m, n, True)
    put('piping', np.concatenate([i[0] for i in items]), np.concatenate([i[1] for i in items]), np.concatenate([F, F + m * n]), GOLD * 1.05, .26, .55, mat='horn')


def fins():
    items, S = [], []
    s0, i = .30, 0
    while s0 < BODY - .05:
        r = float(T.radius(s0))
        g = r / .15
        L = (.215 + .095 * np.sin(i * 1.7) ** 2) * (.45 + .60 * g) * rng.uniform(.88, 1.12)
        for k, (dl, wl, hot, yy) in enumerate(((1., 1., .10, 0.), (.52, .62, .45, .010))):
            b = blade((0, yy * (1 if i % 2 else -1), r * .93), (-.62 - .20 * k, 0, .80), (0, 1, 0), L * dl, .036 * g ** .7 * wl * 1.15, 0., hot=hot, m=20, n=9)
            v, f, c, kk, x = b
            # curl in the plane of the body: rise, then sweep back
            t = x
            v = v.copy()
            v[:, 2] += L * dl * (.10 * np.sin(np.pi * t) - .26 * t ** 2)
            v[:, 0] += L * dl * (.12 * np.sin(np.pi * t) - .30 * t ** 2.4)
            s = s0 - v[:, 0]
            v[:, 0] = 0
            items.append((v, f, c, kk, x))
            S.append(s + .055 * g * k)
        s0 += .108 * (.45 + .60 * g)
        i += 1
    V, F, C, K, X = merge(items)
    print('fins', i)
    put('fins', np.concatenate(S), V, F, C, .36, .08, K=K, X=X, mat='fin', rest=V * 2)


# ---- legs -------------------------------------------------------------------------------------------------------------------------------
LEGS = ((1.62, 1.0), (4.75, .92))


def leg(front=True):
    """the left leg around its joint on the trunk, in metres: x forward, y left, z up"""
    p = []
    a = p.append
    w = 1. if front else 1.08
    a(Ell((.01, .095, -.02), (.115 * w, .070, .095), .05, RED))
    a(Chain([(.01, .10, -.03), (-.065, .165, -.085), (-.125, .205, -.150)], (.074, .062, .046), .05, RED))
    a(Chain([(-.125, .205, -.150), (-.085, .222, -.215), (-.015, .235, -.262), (.045, .243, -.292)], (.046, .050, .037, .029), .030, RED))
    a(Ell((-.135, .210, -.150), (.034, .032, .036), .02, HOT * .5 + RED * .5))
    a(Ell((.070, .246, -.300), (.046, .044, .026), .020, RED * .9))
    tips = []
    for (yy, spread, L) in ((-.030, -.34, 1.), (.0, -.04, 1.12), (.030, .28, 1.)):
        b = np.array([.088, .246 + yy, -.302])
        d = np.array([np.cos(spread), np.sin(spread), 0])
        P = [b, b + d * .042 * L + (0, 0, .014), b + d * .082 * L + (0, 0, -.004), b + d * .102 * L + (0, 0, -.034)]
        a(Chain(P, (.0195, .0165, .0150, .0125), .010, RED * .95))
        for q in P[1:3]:
            a(Ell(q + np.array([0, 0, .004]), (.0165, .0160, .0160), .008, HOT * .35 + RED * .65))
        tips.append((P[3], d * .35 + np.array([0, 0, -1.])))
    b = np.array([.045, .246, -.306])
    P = [b, b + (-.038, .004, -.006), b + (-.060, .006, -.030)]
    a(Chain(P, (.017, .0150, .0115), .010, RED * .95))
    tips.append((P[2], np.array([-.25, 0, -1.])))
    vox = .0032
    lo, hi = np.array([-.20, -.02, -.40]), np.array([.24, .36, .12])
    X, Y, Z = (np.arange(lo[i], hi[i], vox) for i in range(3))
    g = field([q for q in p], X, Y, Z)
    V, F, _, _ = marching_cubes(g, 0, spacing=(vox,) * 3)
    V, F = V + [X[0], Y[0], Z[0]], F[:, ::-1]
    N = normals(V, F)
    C, R, M = paint(p, V)
    occ = np.exp(-np.clip(cKDTree(V[::7]).query_ball_point(V + N * .022, .020, return_length=True, workers=-1) / 40., 0, 3) * 1.1)
    size = .0135 + .012 * sm(-.28, -.05, V[:, 2])
    back = np.tile([-.3, .1, -.9], (len(V), 1))
    back -= (back * N).sum(1, keepdims=True) * N
    back /= np.maximum(np.linalg.norm(back, axis=1, keepdims=True), 1e-6)
    V2, crease, r, dome = raise_scales(V, F, N, size, size * .20, np.ones(len(V)), back, 'leg%d' % front)
    C = C * (1 + (r - .5) * .5)[:, None] * (.16 + .84 * crease)[:, None] * (.35 + .65 * occ)[:, None] + (HOT * .5) * (sm(.8, 1.4, dome) * .4)[:, None]
    claws = [H['tooth'](t, d, .078, .0118, (-d[0] * 0 - .55 * np.sign(d[0] + 1e-6) * -1 * .6, 0, .10), m=16, n=12) for t, d in tips]
    cv, cf, cc, ck, cx = merge(claws)
    cc = (DARK * 2 + GOLD * .10) * (1 - cx)[:, None] + (GOLD * .55 + BONE * .2) * cx[:, None]
    # flames at the elbow and down the forearm
    fl = [blade((-.128, .205, -.142 - .010 * i), (-.88, .22 + .1 * i, .42 - .28 * i), (0, 1, .1), .165 - .022 * i, .020, .10, hot=.25, m=18, n=9, wave=.05) for i in range(4)]
    fl += [blade((-.07 + .030 * i, .232, -.215 - .018 * i), (-.75, .45, -.35), (0, 1, .1), .075, .011, .1, hot=.6, m=12, n=7) for i in range(4)]
    fv, ff, fc, fk, fx = merge(fl)
    return (V2, F, C, R + .08 * (1 - crease), crease), (cv, cf, cc), (fv, ff, fc, fk, fx)


def legs():
    sk, cl, fl = [], [], []
    for li, (s0, scale) in enumerate(LEGS):
        a, b, c = leg(li == 0)
        for sg in (1, -1):
            flip = np.array([1, sg, 1.]) * scale
            for dst, (V, F, *rest) in ((sk, a), (cl, b), (fl, c)):
                dst.append((np.full(len(V), s0), V * flip, F if sg > 0 else F[:, ::-1], rest, li * 2 + (sg < 0)))

    def cat(d, i):
        return np.concatenate([x[3][i] for x in d])

    def faces(d):
        o, out = 0, []
        for x in d:
            out.append(x[2] + o)
            o += len(x[1])
        return np.concatenate(out)
    swing = lambda d: np.concatenate([np.full(len(x[1]), 1. + x[4]) for x in d])        # which leg (1..4)
    P = lambda d: (np.concatenate([x[0] for x in d]), np.concatenate([x[1] for x in d]), faces(d))
    s, o, f = P(sk)
    put('legs', s, o, f, cat(sk, 0), cat(sk, 1), 0., X=cat(sk, 2), rest=o * 2, mat='skin')
    PARTS['legs']['leg'] = swing(sk).astype(np.float32)
    s, o, f = P(cl)
    put('claws', s, o, f, cat(cl, 0), .25, .1, mat='tooth', rest=o * 2)
    PARTS['claws']['leg'] = swing(cl).astype(np.float32)
    s, o, f = P(fl)
    put('leg_fins', s, o, f, cat(fl, 0), .36, .08, K=cat(fl, 1), X=cat(fl, 2), mat='fin', rest=o * 2)
    PARTS['leg_fins']['leg'] = swing(fl).astype(np.float32)


# ---- hair ------------------------------------------------------------------------------------------------------------------------------------
KP = 16                                                          # points per guide
G = dict(s=[], off=[], dir=[], len=[], J=[], kind=[], leg=[])
KIND = {'mane': 0, 'cheek': 1, 'beard': 2, 'spine': 3, 'elbow': 4, 'tail': 5, 'whisker': 6, 'brow': 7}


def guide(kind, s, off, d, L, J=0., leg=0):
    d = np.asarray(d, float)
    G['s'].append(s), G['off'].append(off), G['dir'].append(d / np.linalg.norm(d)), G['len'].append(L), G['J'].append(J), G['kind'].append(KIND[kind]), G['leg'].append(leg)


def hp(x, y, z):
    return np.array([(x + .15) * HS, y * HS, (z - .05) * HS])


def guides():
    r = np.random.default_rng(77)
    # the mane: rows across the back of the skull, from cheek to cheek over the top
    for row, (x, rad, L) in enumerate(((-.02, .245, .52), (-.10, .258, .70), (-.18, .268, .92), (-.26, .268, 1.06), (-.34, .268, 1.00))):
        for a in np.radians(np.linspace(-118, 118, 17 - row)):
            a += r.normal(0, .05)
            y, z = rad * np.sin(a) * 1.0, .175 + rad * np.cos(a) * 1.04
            fl = .30 + .14 * r.normal()
            guide('mane', 0., hp(x, y, z), (-.85, fl * np.sin(a), fl * np.cos(a) + .10), L * r.uniform(.78, 1.22) * (1 - .25 * abs(np.sin(a))))
    # down the neck
    for s in np.arange(.06, 1.30, .060):
        for a in np.radians((-48, -16, 16, 48)):
            a += r.normal(0, .10)
            R = float(T.radius(s))
            guide('mane', s, at(np.array(s), np.array(a), -.01), (-.88, .34 * np.sin(a), .40 * np.cos(a)), (.62 - .30 * s) * r.uniform(.75, 1.2))
    for zc in np.linspace(.26, -.12, 7):                              # behind the frill
        for sg in (1, -1):
            for x, L in ((-.02, .26), (-.12, .34)):
                guide('cheek', 0., hp(x, sg * (.225 - .05 * abs(zc - .1)), zc), (-.86, .46 * sg, (zc - .10) * 1.4), L * r.uniform(.8, 1.2))
    for x, y in ((.80, .02), (.80, -.02), (.77, .055), (.77, -.055), (.73, .03), (.73, -.03), (.68, .06), (.68, -.06), (.62, .03), (.62, -.03), (.54, .055), (.54, -.055), (.45, .03), (.45, -.03)):
        guide('beard', 0., hp(x, y, -.165), (-.50, .30 * np.sign(y), -.82), (.25 + .20 * (x - .45)) * r.uniform(.8, 1.25), J=1.)
    for x, y, z, L in ((.38, .15, .345, .17), (.30, .205, .365, .22), (.20, .235, .395, .27), (.10, .235, .435, .32)):      # the brows
        for sg in (1, -1):
            guide('brow', 0., hp(x, y * sg, z), (-.80, .22 * sg, .55), L * r.uniform(.85, 1.15))
    s = 6.10
    while s < BODY - .35 and True:
        R = float(T.radius(s))
        for sg in (1, -1):
            guide('spine', s, at(np.array(s), np.array(.20 * sg), -.01), (-.85, .14 * sg, .52), (.05 + .55 * R) * r.uniform(.75, 1.25))
        s += .125
    for li, (s0, sc) in enumerate(LEGS):
        for sg in (1, -1):
            for k in range(9):
                o = np.array([-.10 - .03 * r.random(), .205 + .02 * r.normal(), -.150 + .035 * r.normal()]) * [1, sg, 1] * sc
                guide('elbow', s0, o, (-.90, .25 * sg, .16 + .3 * r.normal()), .30 * r.uniform(.7, 1.25), leg=1 + li * 2 + (sg < 0))
    for k in range(34):                                              # the brush at the tail
        a, u = r.uniform(0, 6.28), r.random()
        s = BODY - .55 + .53 * u
        guide('tail', s, at(np.array(s), np.array(a), -.002), (-1, .35 * np.sin(a) * (1.2 - u), .35 * np.cos(a) * (1.2 - u)), r.uniform(.45, .85))
    # whiskers: long gold ones from the nose, shorter ones from the corner of the lip
    for sg in (1, -1):
        guide('whisker', 0., hp(.900, .140 * sg, .085), (.45, .90 * sg, .30), 1.45)
        guide('whisker', 0., hp(.80, .172 * sg, .020), (-.10, .95 * sg, -.10), .85)
        guide('whisker', 0., hp(.912, .078 * sg, .030), (.70, .60 * sg, -.45), .32)


def strands():
    """the strands around each guide: offsets in the root frame, taper, colour"""
    per = {0: 120, 1: 90, 2: 80, 3: 34, 4: 60, 5: 110, 7: 60}
    wid = {0: .046, 1: .032, 2: .017, 3: .020, 4: .022, 5: .030, 7: .012}
    r = np.random.default_rng(5)
    gi, o0, cl, ln, col, rad, fr = [], [], [], [], [], [], []
    for g, k in enumerate(G['kind']):
        if k == 6:
            continue
        n = per[k]
        q = r.normal(0, 1, (n, 3)) * wid[k] * .5
        d = G['dir'][g]
        q -= (q @ d)[:, None] * d * .3
        gi.append(np.full(n, g))
        o0.append(q)
        cl.append(np.clip(np.abs(r.normal(.0, .13, n)) + .03, .02, .6))              # how far the tips stay from the guide
        ln.append(np.clip(1.04 - .42 * np.linalg.norm(q, axis=1) / (wid[k] * .85) - np.abs(r.normal(0, .07, n)), .35, 1))
        hue = r.random(n)
        col.append(hue)
        rad.append(np.clip(r.normal(1, .25, n), .5, 1.6) * (1.25 if k in (0, 5) else 1.))
        fr.append(r.random((n, 3)))
    return [np.concatenate(x) for x in (gi, o0, cl, ln, col, rad, fr)]


def main():
    head(ARGV[1])
    trunk(), scales(), belly(), fins(), legs()
    guides()
    gi, o0, cl, ln, col, rad, fr = strands()
    print('guides', len(G['s']), 'strands', len(gi), 'tris', {n: len(p['F']) for n, p in PARTS.items()}, sum(len(p['F']) for p in PARTS.values()))
    d = {}
    for n, p in PARTS.items():
        for k, v in p.items():
            d['%s.%s' % (n, k)] = v
    for k, v in G.items():
        d['G.' + k] = np.asarray(v, np.float32)
    np.savez(ARGV[2], parts=np.array(list(PARTS)), hair_g=gi.astype(np.int32), hair_o=o0.astype(np.float32), hair_clump=cl.astype(np.float32), hair_len=ln.astype(np.float32), hair_hue=col.astype(np.float32),
             hair_rad=rad.astype(np.float32), hair_rnd=fr.astype(np.float32), **d)


main()
