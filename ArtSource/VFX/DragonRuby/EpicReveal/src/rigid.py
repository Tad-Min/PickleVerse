"""Broken floor, chips and orbiting stones (system Python): one mesh whose pieces are moved by a table of positions and quaternions.

    python rigid.py          -> cache/rigid.npz
"""
import os
import numpy as np
from scipy.spatial import Voronoi
from scipy.spatial.transform import Rotation as Rot
import timeline as T

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
rng = np.random.default_rng(12)
RB = 1.14                                                        # the floor breaks inside this radius
F0, F1 = 104, 640                                                # table range (film frames)
TH = .10


def clip(poly, n, d):
    """Sutherland-Hodgman against n.x <= d"""
    out = []
    for i in range(len(poly)):
        a, b = poly[i], poly[(i + 1) % len(poly)]
        da, db = a @ n - d, b @ n - d
        if da <= 0:
            out.append(a)
        if da * db < 0:
            out.append(a + (b - a) * da / (da - db))
    return np.array(out)


def cells():
    r = np.concatenate([.10 * np.sqrt(rng.random(4)), .10 + .52 * np.sqrt(rng.random(44)), .62 + .50 * rng.random(52)])
    a = rng.uniform(0, 2 * np.pi, len(r))
    P = np.stack([r * np.cos(a), r * np.sin(a)], 1)
    for _ in range(3):                                           # relax a little so there are no slivers
        far = np.array([[9, 0], [-9, 0], [0, 9], [0, -9.]])
        vo = Voronoi(np.vstack([P, far]))
        for i in range(len(P)):
            c = vo.vertices[vo.regions[vo.point_region[i]]].mean(0)
            if np.hypot(*c) < RB:
                P[i] += (c - P[i]) * .35
    vo = Voronoi(np.vstack([P, far]))
    ring = np.linspace(0, 2 * np.pi, 97)[:-1]
    res = []
    for i in range(len(P)):
        q = vo.vertices[vo.regions[vo.point_region[i]]]
        c = q.mean(0)
        q = q[np.argsort(np.arctan2(q[:, 1] - c[1], q[:, 0] - c[0]))]
        for k in ring:
            n = np.array([np.cos(k), np.sin(k)])
            if (q @ n).max() > RB:
                q = clip(q, n, RB * np.cos(np.pi / 96))
                if len(q) < 3:
                    break
        if len(q) >= 3:
            res.append(q)
    return res


def rough(q, n=3, amp=.012):
    """subdivide the outline and roughen the new points along the edge (same on both neighbours: keyed by the midpoint)"""
    out = []
    for i in range(len(q)):
        a, b = q[i], q[(i + 1) % len(q)]
        L = np.linalg.norm(b - a)
        out.append(a)
        if L < .05 or min(np.hypot(*a), np.hypot(*b)) > RB - .02:
            continue
        k = max(2, int(L / .04))
        nn = np.array([-(b - a)[1], (b - a)[0]]) / L
        if (a[0], a[1]) > (b[0], b[1]):
            nn = -nn
        for j in range(1, k):
            m = a + (b - a) * j / k
            s = np.sin(m[0] * 211.3 + m[1] * 97.1) * .6 + np.sin(m[0] * 83. - m[1] * 171.) * .4
            out.append(m + nn * s * amp)
    return np.array(out)


V, F, ID, KIND, REST, TOP = [], [], [], [], [], []
C0 = []                                                          # rest centre of each piece
nv = 0


def add(v, f, kind, rest, top, centre):
    global nv
    V.append(v)
    F.append(np.asarray(f) + nv)
    ID.append(np.full(len(v), len(C0)))
    KIND.append(np.full(len(v), kind))
    REST.append(rest)
    TOP.append(top)
    C0.append(centre)
    nv += len(v)


def slab(q):
    c = np.append(q.mean(0), -TH / 2)
    n = len(q)
    bot = q * 1.0
    inner = c[:2] + (q - c[:2]) * .86
    dz = rng.uniform(-.03, .015, n)
    rings = [np.c_[q, np.zeros(n)], np.c_[bot, np.full(n, -TH * .55)], np.c_[inner, -TH + dz]]
    v = [r for r in rings]
    # top again for the sides (sharp edge, own attribute)
    allv = np.concatenate([[np.append(c[:2], 0)], rings[0], rings[0], rings[1], rings[2], [np.append(c[:2], -TH * 1.05)]])
    f = []
    for i in range(n):
        j = (i + 1) % n
        f.append((0, 1 + i, 1 + j, 1 + j))
        for r in (1, 2):
            a, b = 1 + r * n, 1 + (r + 1) * n
            f.append((a + i, b + i, b + j, a + j))
        f.append((1 + 3 * n + i, len(allv) - 1, len(allv) - 1, 1 + 3 * n + j))
    top = np.zeros(len(allv))
    top[:n + 1] = 1
    f = np.array(f)
    tri = np.concatenate([f[:, [0, 1, 2]], f[:, [0, 2, 3]]])
    tri = tri[(tri[:, 0] != tri[:, 1]) & (tri[:, 1] != tri[:, 2]) & (tri[:, 0] != tri[:, 2])]
    add(allv - c, tri, 0, allv, top, c)


def stone(size, kind):
    from skimage.measure import marching_cubes                   # noqa: F401  (kept simple: a dented icosahedron)
    p = (1 + 5 ** .5) / 2
    v = np.array([(-1, p, 0), (1, p, 0), (-1, -p, 0), (1, -p, 0), (0, -1, p), (0, 1, p), (0, -1, -p), (0, 1, -p), (p, 0, -1), (p, 0, 1), (-p, 0, -1), (-p, 0, 1)], float) / 1.9
    f = np.array([(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)])
    v = v * rng.uniform(.6, 1.25, (12, 1)) * rng.uniform(.55, 1.2, 3) * size
    v = v[f].reshape(-1, 3)                                      # flat facets
    f = np.arange(len(v)).reshape(-1, 3)
    add(v, f, kind, v * 3 + rng.uniform(-5, 5, 3), np.zeros(len(v)), np.zeros(3))


cl = [rough(q) for q in cells()]
for q in cl:
    slab(q)
NS = len(C0)
for _ in range(230):
    stone(rng.uniform(.010, .045) * (1 + 1.2 * (rng.random() < .15)), 1)
NC = len(C0)
for _ in range(150):
    stone(rng.uniform(.012, .05), 2)
N = len(C0)
C0 = np.array(C0)

nf = F1 - F0
pos = np.zeros((nf, N, 3), np.float32)
quat = np.zeros((nf, N, 4), np.float32)
quat[..., 3] = 1
hid = np.zeros((nf, N), np.float32)                              # scale 0..1
ts = np.array([T.tau((F0 + i) / T.FPS) for i in range(nf)])


def fly(i, p, v, w, q0, g=-7.2, rad=.05, sub=6, start=None):
    """ballistic with bounces on the floor outside the hole"""
    p, v = p.copy(), v.copy()
    R = Rot.from_quat(q0)
    rest = False
    last = T.T_BREAK if start is None else start
    for k in range(nf):
        t = ts[k]
        if t <= last:
            pos[k, i], quat[k, i] = p, R.as_quat()
            continue
        dt = (t - last) / sub
        for _ in range(sub):
            if rest:
                break
            v[2] += g * dt
            v *= 1 - .25 * dt
            p = p + v * dt
            R = Rot.from_rotvec(w * dt) * R
            r = np.hypot(p[0], p[1])
            if p[2] < rad and v[2] < 0 and r > .62 and p[2] > -.4:
                p[2] = rad
                v = v * [.52, .52, -.30]
                w = w * .45
                if abs(v[2]) < .35:
                    rest = True
        last = t
        pos[k, i], quat[k, i] = p, R.as_quat()


for i in range(NS):
    c = C0[i]
    r = np.hypot(c[0], c[1])
    u = np.array([c[0], c[1], 0]) / max(r, 1e-6)
    hid[:, i] = 1
    if r < .60:                                                  # thrown out
        k = 1 - r / .60
        v = u * rng.uniform(1.2, 2.6) * (.55 + r) + np.array([0, 0, rng.uniform(4.4, 6.8) * (.62 + .45 * k)]) + rng.normal(0, .35, 3)
        w = np.cross([0, 0, 1], u) * rng.uniform(2, 8) + rng.normal(0, 2.2, 3)
        fly(i, c.copy(), v, w, np.array([0, 0, 0, 1.]), rad=.055)
        # those that would fall back into the hole vanish in it
    else:                                                        # the lip: pushed up and tilted outward, shaken by the dragon
        a = np.radians(rng.uniform(16, 44)) * (1 - T.sstep(.66, 1.12, r)) + np.radians(rng.uniform(0, 4))
        ax = np.cross([0, 0, 1], u) * -1
        twist = rng.normal(0, .10)
        lift = (.13 * (1 - T.sstep(.6, 1.1, r)) + .012) * rng.uniform(.7, 1.3)
        push = .10 * (1 - T.sstep(.6, 1.1, r))
        for k in range(nf):
            t = ts[k]
            e = 1 - np.exp(-max(0, t - T.T_BREAK) * 16)
            e *= 1 + .35 * np.exp(-max(0, t - T.T_BREAK) * 7) * np.sin(max(0, t - T.T_BREAK) * 30)
            pre = .06 * float(T.sstep(T.T_BREAK - .5, T.T_BREAK, t))
            e = max(e, pre * (1 + .5 * np.sin(t * 60 + i)) if t < T.T_BREAK else e)
            e2 = .10 * float(T.sstep(5.1, 5.35, t)) + .05 * float(T.sstep(16.0, 16.3, t))
            jit = .010 * np.sin(t * 47 + i * 1.7) * float(np.exp(-abs(t - 5.45) * 3))
            pos[k, i] = c + np.array([0, 0, lift]) * (e + e2) + u * push * (e + e2) + [0, 0, jit]
            quat[k, i] = (Rot.from_rotvec(np.array([0, 0, twist * e])) * Rot.from_rotvec(ax * a * (e + e2))).as_quat()
for i in range(NS, NC):                                          # chips
    ang, r = rng.uniform(0, 2 * np.pi), .5 * np.sqrt(rng.random())
    u = np.array([np.cos(ang), np.sin(ang), 0])
    st = T.T_BREAK if rng.random() < .72 else rng.choice([5.32, 5.40, 5.5, 16.05])
    v = u * rng.uniform(.6, 3.6) + np.array([0, 0, rng.uniform(3.0, 8.4)]) * (1. if st < 5 else .62)
    fly(i, u * r + [0, 0, -.06], v, rng.normal(0, 9, 3), Rot.random(random_state=i).as_quat(), rad=.012, start=st)
    hid[:, i] = (ts > st + .01)
SW = T.sstep
for i in range(NC, N):                                           # stones carried by the vortex
    r0, z0, ph = rng.uniform(1.15, 2.6), rng.uniform(.15, 4.4), rng.uniform(0, 6.28)
    om = 2.5 / r0 ** .8 * rng.uniform(.8, 1.2)
    t0 = 5.2 + 1.8 * rng.random() + .5 * z0
    w = rng.normal(0, 2.4, 3)
    q0 = Rot.random(random_state=i)
    for k in range(nf):
        t = ts[k]
        z = z0 * float(SW(0, 2.6, t - t0 + 1.6)) + .12 * np.sin(t * 1.3 + ph)
        r = r0 * (.75 + .25 * float(SW(0, 2, t - t0 + 1.6))) + .10 * np.sin(t * .9 + ph * 2)
        blow = float(SW(0, .5, t - T.T_ROAR - .1)) * np.exp(-max(0, t - T.T_ROAR - .5) * 1.2)
        r *= 1 + .5 * blow
        a = ph + om * (t - 5) * (1 + .15 * np.sin(t))
        if t > T.T_CHARGE:                                       # drawn in before the blast
            r *= 1 - .7 * float(SW(T.T_CHARGE, T.T_BOOM - .05, t))
        pos[k, i] = [r * np.cos(a), r * np.sin(a), z]
        quat[k, i] = (Rot.from_rotvec(w * (t - 5)) * q0).as_quat()
        hid[k, i] = float(SW(t0 - 1.6, t0 - 1.3, t))
# keep the quaternions on one side so they can be interpolated
for k in range(1, nf):
    s = np.sign((quat[k] * quat[k - 1]).sum(1))
    quat[k] *= np.where(s == 0, 1, s)[:, None]
np.savez_compressed(ROOT + '/cache/rigid.npz', V=np.concatenate(V).astype(np.float32), F=np.concatenate(F).astype(np.int32), id=np.concatenate(ID).astype(np.float32), kind=np.concatenate(KIND).astype(np.float32),
                    rest=np.concatenate(REST).astype(np.float32), top=np.concatenate(TOP).astype(np.float32), pos=pos, quat=quat, scale=hid, f0=F0, C0=C0)
print('slabs', NS, 'chips', NC - NS, 'stones', N - NC, 'verts', nv, 'finite', np.isfinite(pos).all())
