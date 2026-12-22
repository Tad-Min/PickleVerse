"""Guide hairs: a position based simulation over the whole film (system Python).

    python sim_hair.py <dragon.npz> <out prefix>        writes <prefix>_A.npz and <prefix>_B.npz: spine frames, guides, channels per film frame

Each strand follows its root, keeps its lengths, leans toward its groomed shape and is dragged by the air: the vortex, gusts and
the blast of the roar. The air stands still while the action holds (hit-stop), so the hair does too.
"""
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import timeline as T

D = np.load(sys.argv[1], allow_pickle=True)
OUT = sys.argv[2]
KP, SUB = 16, 5
s0, off, dr, LEN, J, kind, leg = (D['G.' + k].astype(float) for k in ('s', 'off', 'dir', 'len', 'J', 'kind', 'leg'))
NG = len(s0)
u = np.linspace(0, 1, KP)
HINGE = np.array([.15 * T.HS, 0, -.05 * T.HS])
JAW = np.radians(33.)
whisk = kind == 6


def jaw_rot(o, a):
    p = o - HINGE
    c, s = np.cos(a), np.sin(a)
    return np.stack([p[:, 0] * c + p[:, 2] * s, p[:, 1], -p[:, 0] * s + p[:, 2] * c], 1) + HINGE


# groomed shape in the root frame: along the root direction, then swept back, with a lazy S
back = np.array([-1., 0, .10])
rest = np.zeros((NG, KP, 3))
rest[:, 0] = off
side = np.sign(off[:, 1] + 1e-9)
for k in range(1, KP):
    w = u[k]
    d = dr * (1 - w)[None] if False else dr * (1 - w) + back * w * .9
    d = d + np.stack([0 * s0, side * .30 * np.sin(w * 6 + s0 * 5), .28 * np.sin(w * 5 + s0 * 9 + 1)], 1) * w
    q = whisk
    d[q] = (dr * max(0, 1 - 2.4 * w) + np.stack([-1.05 * np.ones(NG) * T.sstep(.1, .5, w), side * (.55 * np.cos(w * 5.5)), np.full(NG, .55 * np.sin(w * 7 + 1.2))], 1))[q]
    rest[:, k] = rest[:, k - 1] + d / np.linalg.norm(d, axis=1, keepdims=True) * (LEN / (KP - 1))[:, None]
SEG = LEN / (KP - 1)
soft = np.where(whisk, .55, 1.)[:, None] * (26 * (1 - u) ** 2.2 + 1.6)[None]
soft = np.where((kind == 2)[:, None], soft * 1.5, soft)
soft = np.where((kind == 7)[:, None], soft * 2.0, soft)
drag = np.where(whisk, 5., 8.)[:, None] * (.35 + .65 * u)[None]


def wind(p, ts, t, headp, headt):
    x, y, z = p[..., 0], p[..., 1], p[..., 2]
    r = np.sqrt(x * x + y * y) + 1e-6
    v = 2.6 * np.exp(-((r - 1.0) / 1.1) ** 2) * T.level('vortex', t)
    w = np.stack([-y / r * v, x / r * v, .9 * np.exp(-(r / 1.6) ** 2) + 0 * r], -1)
    g = np.stack([np.sin(3.1 * z + 2.3 * ts * 2.2 + 1.7 * x) + .6 * np.sin(7.3 * x - 5.1 * ts + 2 * y), np.sin(2.7 * x + 2.9 * ts * 1.7 + 2.1 * y) + .6 * np.sin(6.1 * y + 6.3 * ts + z), .8 * np.sin(3.7 * y - 3.3 * ts * 1.4 + 1.3 * z) + .5 * np.sin(8 * z + 7.7 * ts)], -1)
    w += g * .75
    b = T.env(ts, [(T.T_ROAR + .02, 0), (T.T_ROAR + .10, 1), (12.1, .75), (12.6, 0)])
    if b > 0:                                                     # the blast runs back over the head
        w += -headt * (9.5 + 2.5 * np.sin(ts * 41 + 9 * z)[..., None]) * b
    e = T.env(ts, [(13.2, 0), (13.6, 1), (15.8, 1), (15.9, 0)])       # the close-up: a steady wind across the lens
    if e > 0:
        w += (-headt * 2.4 + np.array([.9, 0, .5])) * e
    return w


def roots(P, Tn, Dn, B, ch, ts):
    """rest positions of every guide point in the world"""
    f = np.clip(s0 / T.BODY * (T.SPINE_N - 1), 0, T.SPINE_N - 1.001)
    i = f.astype(int)
    a = (f - i)[:, None]
    lerp = lambda X: X[i] * (1 - a) + X[i + 1] * a
    p, tt, dd, bb = lerp(P), T.unit(lerp(Tn)), T.unit(lerp(Dn)), T.unit(lerp(B))
    R = rest.copy()
    jm = J > .5
    q = R[jm].reshape(-1, 3)
    R[jm] = jaw_rot(q, ch['jaw'] * JAW).reshape(-1, KP, 3)
    R0 = p[:, None] + tt[:, None] * R[..., :1] + bb[:, None] * R[..., 1:2] + dd[:, None] * R[..., 2:3]
    return R0


def run(seg):
    f0, f1 = T.SEGS[seg]
    pre = 24 if seg == 'B' else 0
    fr = np.arange(f0 - pre, f1 + 1)
    tab = [T.spine(f / T.FPS, seg) for f in fr]
    X = roots(*tab[0], 0)
    Xp = X.copy()
    out = np.zeros((len(fr), NG, KP, 3), np.float32)
    out[0] = X
    rad = T.radius(T.SPINE_S)
    near = np.stack([np.clip(np.searchsorted(T.SPINE_S, s0 + o), 0, T.SPINE_N - 1) for o in np.linspace(-.05, 1.3, 26)], 1)
    for n in range(1, len(fr)):
        t0, t1 = fr[n - 1] / T.FPS, fr[n] / T.FPS
        ts0, ts1 = T.tau(t0), T.tau(t1)
        dt = max(ts1 - ts0, 1e-4) / SUB
        A, Bb = tab[n - 1], tab[n]
        V = (X - Xp) / (getattr(run, 'dt', dt) if n > 1 else dt)
        for k in range(SUB):
            a = (k + 1) / SUB
            P, Tn, Dn, Bn = (A[i] * (1 - a) + Bb[i] * a for i in range(4))
            ch = {'jaw': A[4]['jaw'] * (1 - a) + Bb[4]['jaw'] * a}
            R0 = roots(P, Tn, Dn, Bn, ch, 0)
            ts = ts0 + (ts1 - ts0) * a
            W = wind(X, ts, t1, P[0], Tn[0])
            V += (W - V) * (1 - np.exp(-drag * dt))[..., None]
            V[..., 2] -= 1.6 * dt
            N = X + V * dt
            N += (R0 - N) * (1 - np.exp(-soft * dt))[..., None]
            # stay outside the trunk
            c = P[near]
            r = rad[near] * 1.04
            dv = N[:, 2:, None] - c[:, None]
            ds = np.linalg.norm(dv, axis=-1)
            j = ds.argmin(-1)
            g = np.arange(NG)[:, None]
            m = ds[g, np.arange(KP - 2)[None], j]
            rr = r[g, j]
            push = np.clip(rr - m, 0, None) / np.maximum(m, 1e-6)
            inside = (kind != 6)[:, None]
            N[:, 2:] += dv[g, np.arange(KP - 2)[None], j] * (push * inside)[..., None]
            N[:, 0] = R0[:, 0]
            for q in range(1, KP):
                d = N[:, q] - N[:, q - 1]
                N[:, q] = N[:, q - 1] + d * (SEG / np.maximum(np.linalg.norm(d, axis=1), 1e-9))[:, None]
            for _ in range(3):                                    # the whiskers bend like springs, not like chains
                mid = (N[whisk, :-2] + N[whisk, 2:]) / 2
                N[whisk, 1:-1] += (mid - N[whisk, 1:-1]) * .42
                w_ = N[whisk]
                sg = SEG[whisk][:, None]
                for q in range(1, KP):
                    d = w_[:, q] - w_[:, q - 1]
                    w_[:, q] = w_[:, q - 1] + d * (sg / np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-9))
                N[whisk] = w_
            V = np.clip((N - X) / dt, -30, 30)
            Xp, X = X, N
        run.dt = dt
        out[n] = X
    sp = np.stack([np.stack([a[0], a[1], a[2]], 1) for a in tab[pre:]]).astype(np.float32)           # frames, samples, (P, T, D), xyz
    keys = ('jaw', 'Lh', 'Le')
    np.savez('%s_%s.npz' % (OUT, seg), f0=f0, spine=sp, guides=out[pre:], ch=np.array([[a[4][k] for k in keys] for a in tab[pre:]], np.float32))
    st = np.linalg.norm(np.diff(out[pre:], axis=0), axis=-1)
    print(seg, out.shape, 'finite', np.isfinite(out).all(), 'max step', st.max().round(3), 'median', np.median(st).round(4))


if len(sys.argv) > 3:
    run(sys.argv[3])
else:
    run('A'), run('B')
