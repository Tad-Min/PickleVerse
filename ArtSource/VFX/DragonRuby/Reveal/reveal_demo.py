"""Dragon Ruby - shop reveal v2 (figure-eight coil and roar before the plunge), design demo (Blender 5.1, script only).

    blender --background --factory-startup --python reveal_demo.py -- <work> still 60,250 [percent]     test frames
    blender --background --factory-startup --python reveal_demo.py -- <work> frames 0 599 [percent]     the demo video's frames
    blender --background --factory-startup --python reveal_demo.py -- <work> bake <dir>                 timeline + path for the game
    blender --background --factory-startup --python reveal_demo.py -- <work> mesh <dir> 15000 240 14   game mesh (FBX)

<work> holds dragon_long.npz (sculpt_long.py). Frames go to <work>/frames/f_####.png.
One timeline in seconds drives everything (camera, dragon, fire, room light), so the same curves can drive Unity later.
World: metres, z up, the paddle front faces -y (turned YAW toward the camera), the floor is z = 0.
"""
import math, os, sys
import bpy
import numpy as np
from mathutils import Vector, Euler

ARGS = sys.argv[sys.argv.index('--') + 1:]
WORK, MODE = ARGS[0], ARGS[1]
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, '..', '..', '..', '..'))
PADDLE = os.path.join(REPO, 'ArtSource', 'Paddles', 'DragonRuby', 'DragonRubyPaddle.blend')
TEXDIR = os.path.join(REPO, 'My project', 'Assets', 'Models', 'Paddle', 'DragonRuby')
FPS, LENGTH = 60, 10.0
K = .55                       # dragon scale (sculpt metres -> scene metres)
Z0 = .30                      # pommel bottom above the floor
FACE_C = .285                 # face centre height in paddle space
YAW = math.radians(15)
CELL, LINE = .15, .0065
HALF, WALL = 2.1, 2.8
STEP = .002                   # path sampling
rng = np.random.default_rng(7)


# ---- curves -------------------------------------------------------------------------------------------------------------
def sstep(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def env(t, keys):
    """eased curve through (time, value) keys, holds the end values"""
    ts = [k[0] for k in keys]
    if t <= ts[0]:
        return np.asarray(keys[0][1], float)
    for i in range(len(ts) - 1):
        if t <= ts[i + 1]:
            u = float(sstep(ts[i], ts[i + 1], t))
            a, b = np.asarray(keys[i][1], float), np.asarray(keys[i + 1][1], float)
            return a + (b - a) * u
    return np.asarray(keys[-1][1], float)


def pchip(keys):
    """monotone cubic through (time, value) keys: continuous speed, no overshoot"""
    xs = np.array([k[0] for k in keys], float)
    ys = np.array([k[1] for k in keys], float)
    if ys.ndim == 1:
        ys = ys[:, None]
    h = np.diff(xs)
    d = np.diff(ys, axis=0) / h[:, None]
    m = np.zeros_like(ys)
    for i in range(1, len(xs) - 1):
        for j in range(ys.shape[1]):
            if d[i - 1, j] * d[i, j] > 0:
                w1, w2 = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]
                m[i, j] = (w1 + w2) / (w1 / d[i - 1, j] + w2 / d[i, j])
    m[0], m[-1] = d[0] * .5, d[-1] * .5

    def f(x):
        i = int(np.clip(np.searchsorted(xs, x) - 1, 0, len(h) - 1))
        t = float(np.clip((x - xs[i]) / h[i], 0, 1))
        h00, h10, h01, h11 = 2 * t ** 3 - 3 * t ** 2 + 1, t ** 3 - 2 * t ** 2 + t, -2 * t ** 3 + 3 * t ** 2, t ** 3 - t ** 2
        r = h00 * ys[i] + h10 * h[i] * m[i] + h01 * ys[i + 1] + h11 * h[i] * m[i + 1]
        return r if len(r) > 1 else float(r[0])
    f.keys = (xs, ys, m)
    return f


def rot_z(p, a):
    c, s = math.cos(a), math.sin(a)
    return (p[0] * c - p[1] * s, p[0] * s + p[1] * c, p[2])


# ---- flight path --------------------------------------------------------------------------------------------------------
# v2: emerge from the floor, one loop around the paddle, coil into a figure eight facing the camera, roar, plunge into the face.
def spline(P):
    """centripetal Catmull-Rom through P, resampled every STEP metres; also returns the arc length at each control point"""
    P = np.asarray(P, float)
    E = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]])
    out, starts = [], []
    count = 0
    for i in range(1, len(E) - 2):
        p0, p1, p2, p3 = E[i - 1:i + 3]
        t0 = 0.
        t1 = t0 + max(np.linalg.norm(p1 - p0), 1e-6) ** .5
        t2 = t1 + max(np.linalg.norm(p2 - p1), 1e-6) ** .5
        t3 = t2 + max(np.linalg.norm(p3 - p2), 1e-6) ** .5
        n = max(int(np.linalg.norm(p2 - p1) / STEP * 2), 4)
        t = np.linspace(t1, t2, n, endpoint=False)[:, None]
        A1 = (t1 - t) / (t1 - t0) * p0 + (t - t0) / (t1 - t0) * p1
        A2 = (t2 - t) / (t2 - t1) * p1 + (t - t1) / (t2 - t1) * p2
        A3 = (t3 - t) / (t3 - t2) * p2 + (t - t2) / (t3 - t2) * p3
        B1 = (t2 - t) / (t2 - t0) * A1 + (t - t0) / (t2 - t0) * A2
        B2 = (t3 - t) / (t3 - t1) * A2 + (t - t1) / (t3 - t1) * A3
        starts.append(count)
        out.append((t2 - t) / (t2 - t1) * B1 + (t - t1) / (t2 - t1) * B2)
        count += n
    starts.append(count)
    out.append(P[-1][None])
    out = np.vstack(out)
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(out, axis=0), axis=1))])
    Lu = np.arange(0, L[-1], STEP)
    return np.stack([np.interp(Lu, L, out[:, j]) for j in range(3)], 1), L[starts]


def smooth(a, w):
    k = np.ones(w) / w
    return np.stack([np.convolve(np.pad(a[:, j], (w // 2, w - 1 - w // 2), mode='edge'), k, 'valid') for j in range(a.shape[1])], 1)


def rmf(P, T, i0, d0):
    D = np.zeros_like(P)
    d0 = d0 - (d0 @ T[i0]) * T[i0]
    D[i0] = d0 / np.linalg.norm(d0)

    def step(i, j):
        v1 = P[j] - P[i]
        c1 = v1 @ v1
        rL = D[i] - (2 / c1) * (v1 @ D[i]) * v1
        tL = T[i] - (2 / c1) * (v1 @ T[i]) * v1
        v2 = T[j] - tL
        c2 = v2 @ v2
        r = rL - (2 / c2) * (v2 @ rL) * v2 if c2 > 1e-14 else rL
        D[j] = r / np.linalg.norm(r)
    for i in range(i0, len(P) - 1):
        step(i, i + 1)
    for i in range(i0, 0, -1):
        step(i, i - 1)
    return D


# the coil: a figure eight in a plane facing the camera, above and in front of the paddle
COIL_C = np.array([.05, -.40, .98])
_n = np.array([.40, -.92, 0.])
COIL_N = _n / np.linalg.norm(_n)                         # toward the camera
COIL_U = np.array([-COIL_N[1], COIL_N[0], 0.])           # screen right
COIL_UP = np.array([0, 0, 1.])
COIL_D = .05                                              # depth offset so the two crossings pass in front of / behind each other
COIL_RATIO = .42


def coil_point(th, A):
    return COIL_C + COIL_U * A * math.sin(th) + COIL_UP * A * COIL_RATIO * math.sin(2 * th) + COIL_N * COIL_D * math.cos(th)


def coil_size(target):
    th = np.linspace(0, 2 * np.pi, 4001)
    p = np.array([coil_point(x, 1.) for x in th])
    return target / np.linalg.norm(np.diff(p, axis=0), axis=1).sum()


class Path:
    def __init__(self):
        A = coil_size(BODY - .30)
        self.coil_a = A
        pts = [(-.68, .70, -.80), (-.58, .54, -.36), (-.47, .41, .02)]
        for deg in np.arange(150, 586, 15):
            a, u = math.radians(deg), (deg - 150) / (585 - 150)
            pts.append((.41 * math.cos(a), .41 * math.sin(a), .32 + .48 * u))
        k = {'floor': 2, 'helix_end': len(pts) - 1}
        pts.append((-.13, -.47, .87))
        k['coil_start'] = len(pts)
        for th in np.linspace(0, 2 * np.pi, 25):
            pts.append(tuple(coil_point(th, A)))
        k['coil_end'] = len(pts) - 1
        C, N, U = COIL_C, COIL_N, COIL_U
        pts.append(tuple(C + U * .05 + COIL_UP * .07 + N * (COIL_D + .07)))
        k['face'] = len(pts) - 1
        k['hero'] = len(pts)
        pts.append(tuple(C + U * .03 + COIL_UP * .05 + N * (COIL_D + .15)))
        k['hero2'] = len(pts)
        pts.append(tuple(C + U * .03 + COIL_UP * .04 + N * (COIL_D + .19)))
        # plunge: hook down, then head first into the face centre along a line from above the camera
        F0 = np.array(rot_z((0, -.012, Z0 + FACE_C), YAW))
        v = np.array([.55, -1.42, .66]) - F0
        v = v / np.linalg.norm(v) + np.array([0, 0, .55])
        v /= np.linalg.norm(v)
        pts.append(tuple(C + U * .03 - COIL_UP * .05 + N * (COIL_D + .26)))
        pts += [tuple(F0 + v * .42), tuple(F0 + v * .20)]
        k['entry'] = len(pts)
        pts += [tuple(F0), tuple(F0 - v * .12), tuple(F0 - v * .26)]
        self.P, knotL = spline(pts)
        self.knot = {name: float(knotL[i]) for name, i in k.items()}
        self.marks = {name: pts[i] for name, i in k.items()}
        P = self.P
        T = np.gradient(P, axis=0)
        T /= np.linalg.norm(T, axis=1, keepdims=True)
        T = smooth(T, 9)
        T /= np.linalg.norm(T, axis=1, keepdims=True)
        self.T = T
        # back up through the flight; through the coil the back turns to face up when the head looks at the camera
        Da = rmf(P, T, int(self.knot['floor'] / STEP) + 60, np.array([0, 0, 1.]))
        Db = rmf(P, T, int(self.knot['hero'] / STEP), np.array([0, 0, 1.]))
        ang = np.unwrap(np.arctan2((np.cross(Da, Db) * T).sum(1), (Da * Db).sum(1)))
        Ls = np.arange(len(P)) * STEP
        w = sstep(self.knot['coil_start'], self.knot['coil_end'] + .10, Ls)
        a = (ang * w)[:, None]
        D = Da * np.cos(a) + np.cross(T, Da) * np.sin(a)
        # bank into the turn around the paddle only
        kN = smooth(np.gradient(T, axis=0) / STEP, 61)
        kN -= (kN * T).sum(1, keepdims=True) * T
        kp = kN - (kN * D).sum(1, keepdims=True) * D
        bank = .18 * kp * (1 - sstep(self.knot['helix_end'], self.knot['coil_start'] + .2, Ls))[:, None]
        bank *= np.minimum(1, .55 / np.maximum(np.linalg.norm(bank, axis=1, keepdims=True), 1e-9))
        D = D + bank
        D -= (D * T).sum(1, keepdims=True) * T
        D = smooth(D, 15)
        D -= (D * T).sum(1, keepdims=True) * T
        D /= np.linalg.norm(D, axis=1, keepdims=True)
        self.D = D
        self.B = -np.cross(T, D)
        self.length = len(P) * STEP

    def L(self, mark):
        return self.knot[mark]

    def sample(self, L):
        f = np.asarray(L, float) / STEP
        i = np.clip(np.floor(f).astype(int), 0, len(self.P) - 2)
        u = np.clip(f - i, 0, 1)[..., None]
        P = self.P[i] * (1 - u) + self.P[i + 1] * u
        P = P + self.T[0] * np.minimum(f, 0)[..., None] * STEP
        return P, self.T[i] * (1 - u) + self.T[i + 1] * u, self.D[i] * (1 - u) + self.D[i + 1] * u, self.B[i] * (1 - u) + self.B[i + 1] * u


BODY = 3.60 * K
PATH = Path()
LF, LE = PATH.L('floor'), PATH.L('entry')
TR, TE, TM = 5.15, 6.55, 7.10      # roar starts, head enters the face, tail is in (the dragon appears on the paddle)
HEAD = pchip([(0, LF - 1.05), (.62, LF), (1.0, LF + .58), (3.0, PATH.L('helix_end')), (3.35, PATH.L('coil_start')), (4.75, PATH.L('coil_end')),
              (TR, PATH.L('hero')), (TR + 1.0, PATH.L('hero2')), (TE, LE), (TM, LE + BODY + .12)])


# ---- timeline -----------------------------------------------------------------------------------------------------------
# Every eased channel is a list of (time, value) keys; smoothstep between keys = a Hermite curve with flat tangents (Unity AnimationCurve).
ENV = {
    'room': [(0, 1), (.42, 1), (1.05, .02), (TM + .06, .02), (TM + 1.5, 1)],
    'ring_r': [(0, .16), (1, .30), (TR, .32), (TR + .25, .46), (TR + .8, .36), (TM, .38), (TM + .2, .95), (TM + .65, 1.9), (TM + 1.15, 2.75)],
    'ring_h': [(0, .0), (.15, .03), (.9, .08), (TR, .08), (TR + .25, .30), (TR + .75, .10), (TE, .10), (TE + .1, .16), (TM, .12), (TM + .18, .26),
               (TM + .7, .12), (TM + 1.2, .04), (TM + 1.6, .0)],
    'ring_i': [(0, 0), (.15, .7), (1, 1), (TM + 1.0, .9), (TM + 1.6, 0)],
    'col_h': [(0, 0), (.48, 0), (.62, .55), (.85, .40), (1.2, .07), (1.6, 0)],
    'col_i': [(0, 0), (.47, 0), (.55, 1), (1.2, .8), (1.6, 0)],
    'wave_r': [(TM - .02, -.6), (TM, .35), (TM + .2, .95), (TM + .65, 1.9), (TM + 1.15, 3.4), (TM + 1.6, 5.2)],
    'wave_a': [(TM - .02, 0), (TM + .05, 1), (TM + 1.1, .9), (TM + 1.7, 0)],
    'warm_a': [(0, 0), (.6, .6), (TR, .6), (TR + .25, 1.2), (TR + .8, .6), (TM, .7), (TM + .4, 0)],
    'sweep_r': [(TM - .02, -.05), (TM, 0), (TM + .65, .46)],
    'band': [(TM - .02, 0), (TM + .02, 10), (TM + .65, 5), (TM + .8, 0)],
    'glow': [(TE, 0), (TE + .12, .8), (TM, 1.2), (TM + .15, 3.0), (TM + 1.2, 1.5), (LENGTH, .8)],
    'head_up': [(TR - .05, 0), (TR + .15, .24), (TR + .85, .24), (TR + 1.0, 0)],
    'jaw': [(TR, 0), (TR + .15, .42), (TR + .85, .42), (TR + 1.0, 0)],
    'wiggle': [(0, .016), (TR, .016), (TR + .2, .028), (TR + .9, .02), (TE, .012)],
    'heat': [(0, 1), (TR, 1), (TR + .15, 1.15), (TR + .9, 1.1), (TE, 1.3)],
    'flash_a': [(TE - .03, 0), (TE + .01, 1), (TE + .16, .45), (TE + .5, 0)],
    'flash_b': [(TM - .02, 0), (TM + .03, .7), (TM + .4, 0)],
    'l_ring': [(0, 0), (.2, 8), (1, 20), (TR, 20), (TR + .25, 60), (TR + .8, 26), (TE, 30), (TM, 35), (TM + .2, 80), (TM + 1.0, 30), (TM + 1.7, 3), (LENGTH, 2)],
    'l_col': [(0, 0), (.5, 0), (.6, 50), (1.2, 12), (1.6, 0)],
    'l_dragon': [(0, 0), (.6, 0), (.8, 14), (TR, 14), (TR + .2, 28), (TE, 22), (TM, 0)],
    'l_mouth': [(TR, 0), (TR + .12, 9), (TR + .85, 5), (TR + 1.0, 0)],
    'l_flash_a': [(TE - .03, 0), (TE + .01, 160), (TE + .3, 20), (TE + .7, 0)],
    'l_flash_b': [(TM - .02, 0), (TM + .03, 100), (TM + .5, 0)],
    'l_face': [(TE, 0), (TM, 4), (TM + .2, 8), (TM + 1.4, 3), (LENGTH, 2)],
    'shake_a': [(TR + .1, 0), (TR + .14, 1), (TR + .55, 0)],
    'shake_b': [(TE - .01, 0), (TE + .02, 1), (TE + .25, 0)],
    'shake_c': [(TM - .01, 0), (TM + .02, 1), (TM + .2, 0)],
}
SHOCKS = (TR + .12, TR + .30, TR + .48)
SPIN_FROM = TM + 1.2


def room_light(t):
    return float(env(t, ENV['room']))


def cues(t):
    c = {k: float(env(t, v)) for k, v in ENV.items()}
    c['glow'] *= .82 + .18 * math.sin(t * 5.2)
    c['l_face'] *= .8 + .2 * math.sin(t * 5.2)
    c['flash'] = max(c['flash_a'], c['flash_b'])
    c['l_flash'] = max(c['l_flash_a'], c['l_flash_b'])
    for i, t0 in enumerate(SHOCKS):
        c['shock%d' % i] = float(np.clip((t - t0) / .5, 0, 1)) if t >= t0 else 0.
    t6 = SPIN_FROM
    c['yaw'] = YAW + math.radians(1.6) * math.sin(t * 1.3) + (math.radians(16) * max(0., t - t6) ** 2 / 2 if t < t6 + 1 else math.radians(16) * (.5 + (t - t6 - 1)))
    sh = c['shake_a'] * .010 + c['shake_b'] * .007 + c['shake_c'] * .004
    c['shake'] = sh * np.array([math.sin(t * 61), math.sin(t * 73 + 1), math.sin(t * 67 + 2)])
    return c


_hero = COIL_C + COIL_N * 1.30 + COIL_UP * .05
CAM = pchip([(0, (.76, -1.82, .66, 0, 0, .50)), (1.0, (.74, -1.78, .66, 0, 0, .51)), (2.9, (.70, -1.76, .72, 0, -.04, .60)),
             (3.7, (.80, -1.98, .86, .03, -.25, .82)), (4.6, (.76, -1.94, .92, .05, -.35, .90)),
             (TR, tuple(_hero) + tuple(COIL_C)), (TR + 1.0, tuple(COIL_C + COIL_N * 1.18 + COIL_UP * .05) + tuple(COIL_C)),
             (TE - .12, (.62, -1.62, .80, .03, -.15, .70)), (TE + .2, (.55, -1.42, .66, .01, 0, .59)), (TM + 1.3, (.50, -1.32, .62, 0, 0, .565)),
             (LENGTH, (.52, -1.36, .62, 0, 0, .555))])


# ---- scene helpers ------------------------------------------------------------------------------------------------------
class Nodes:
    def __init__(self, mat):
        mat.use_nodes = True
        self.t = mat.node_tree
        self.n, self.l = self.t.nodes, self.t.links

    def new(self, typ, **kw):
        nd = self.n.new(typ)
        for k, v in kw.items():
            setattr(nd, k, v)
        return nd

    def put(self, sock, x):
        if isinstance(x, (int, float)):
            sock.default_value = x
        elif isinstance(x, tuple):
            sock.default_value = x
        else:
            self.l.new(x, sock)

    def math(self, op, a, b=None, c=None):
        nd = self.n.new('ShaderNodeMath')
        nd.operation = op
        for i, x in enumerate((a, b, c)):
            if x is not None:
                self.put(nd.inputs[i], x)
        return nd.outputs[0]

    def value(self, name, v=0.):
        nd = self.n.new('ShaderNodeValue')
        nd.name = nd.label = name
        nd.outputs[0].default_value = v
        return nd.outputs[0]

    def smooth(self, x, lo, hi, a=0., b=1.):
        nd = self.n.new('ShaderNodeMapRange')
        nd.interpolation_type = 'SMOOTHSTEP'
        self.put(nd.inputs[0], x)
        for i, v in ((1, lo), (2, hi), (3, a), (4, b)):
            self.put(nd.inputs[i], v)
        return nd.outputs[0]

    def sep(self, v):
        nd = self.n.new('ShaderNodeSeparateXYZ')
        self.l.new(v, nd.inputs[0])
        return nd.outputs

    def comb(self, x, y, z):
        nd = self.n.new('ShaderNodeCombineXYZ')
        for i, v in enumerate((x, y, z)):
            self.put(nd.inputs[i], v)
        return nd.outputs[0]


def setv(mat, name, v):
    mat.node_tree.nodes[name].outputs[0].default_value = v


def link(o):
    bpy.context.scene.collection.objects.link(o)
    return o


def mesh_obj(name, verts, faces, mat=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], [tuple(f) for f in faces])
    if mat:
        me.materials.append(mat)
    return link(bpy.data.objects.new(name, me))


def set_mesh(me, V, F, C=None):
    me.clear_geometry()
    if not len(V):
        return
    F = np.asarray(F, np.int32)
    me.vertices.add(len(V))
    me.vertices.foreach_set('co', np.asarray(V, np.float32).ravel())
    me.loops.add(F.size)
    me.loops.foreach_set('vertex_index', F.ravel())
    me.polygons.add(len(F))
    me.polygons.foreach_set('loop_start', np.arange(0, F.size, F.shape[1], dtype=np.int32))
    me.update(calc_edges=True)
    if C is not None:
        a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
        a.data.foreach_set('color', np.asarray(C, np.float32).ravel())


def light(name, typ, loc, color, size=.1):
    d = bpy.data.lights.new(name, typ)
    d.color = color
    if typ == 'AREA':
        d.size = size
    else:
        d.shadow_soft_size = size
    return link(bpy.data.objects.new(name, d))


def aim(o, target):
    o.rotation_euler = (Vector(target) - o.location).to_track_quat('-Z', 'Y').to_euler()


# ---- materials ----------------------------------------------------------------------------------------------------------
def room_material():
    m = bpy.data.materials.new('GridRoom')
    g = Nodes(m)
    p = g.n['Principled BSDF']
    geo = g.new('ShaderNodeNewGeometry')
    pos, nrm = g.sep(geo.outputs['Position']), g.sep(geo.outputs['Normal'])
    lines = []
    for i in range(3):
        f = g.math('FRACT', g.math('MULTIPLY_ADD', pos[i], 1 / CELL, .5))
        d = g.math('MULTIPLY', g.math('ABSOLUTE', g.math('SUBTRACT', f, .5)), CELL)
        ln = g.smooth(d, LINE * .5 - .0009, LINE * .5 + .0009, 1., 0.)
        lines.append(g.math('MULTIPLY', ln, g.math('SUBTRACT', 1., g.math('ABSOLUTE', nrm[i]))))
    grid = g.math('MAXIMUM', g.math('MAXIMUM', lines[0], lines[1]), lines[2])
    mix = g.new('ShaderNodeMix', data_type='RGBA')
    mix.inputs[6].default_value = (.80, .80, .80, 1)
    mix.inputs[7].default_value = (.055, .055, .06, 1)
    g.l.new(grid, mix.inputs[0])
    g.l.new(mix.outputs[2], p.inputs['Base Color'])
    p.inputs['Roughness'].default_value = .62
    # fire wave: s = distance along floor then up the walls
    rxy = g.new('ShaderNodeVectorMath', operation='LENGTH')
    g.l.new(g.comb(pos[0], pos[1], 0.), rxy.inputs[0])
    s = g.math('ADD', rxy.outputs[1], pos[2])
    d = g.math('SUBTRACT', s, g.value('WaveR', -1))
    front = g.math('EXPONENT', g.math('MULTIPLY', g.math('POWER', g.math('DIVIDE', g.math('MAXIMUM', d, 0.), .14), 2.), -1.))
    back = g.math('EXPONENT', g.math('DIVIDE', g.math('MINIMUM', d, 0.), .55))
    wave = g.math('MULTIPLY', g.math('MULTIPLY', front, back), g.value('WaveA', 0))
    # warm glow of the lines next to the fire ring on the floor
    dr = g.math('DIVIDE', g.math('SUBTRACT', rxy.outputs[1], g.value('RingR', .3)), .30)
    warm = g.math('MULTIPLY', g.math('EXPONENT', g.math('MULTIPLY', g.math('POWER', dr, 2.), -1.)), g.value('WarmA', 0))
    warm = g.math('MULTIPLY', warm, g.math('ABSOLUTE', nrm[2]))
    heat = g.math('ADD', wave, warm)
    strength = g.math('MULTIPLY', heat, g.math('MULTIPLY_ADD', grid, 9., .06))
    p.inputs['Emission Color'].default_value = (1, .30, .05, 1)
    g.l.new(strength, p.inputs['Emission Strength'])
    return m


def flame_material(name):
    m = bpy.data.materials.new(name)
    m.surface_render_method = 'BLENDED'
    m.use_transparency_overlap = True
    g = Nodes(m)
    g.n.remove(g.n['Principled BSDF'])
    out = g.n['Material Output']
    tc = g.new('ShaderNodeTexCoord')
    x, y, z = g.sep(tc.outputs['Object'])
    T, I, rho = g.value('T'), g.value('I', 1), g.value('Rho', 1.5)
    vec = g.comb(g.math('MULTIPLY', x, rho), g.math('MULTIPLY_ADD', T, .35, g.math('MULTIPLY', y, rho)), g.math('MULTIPLY_ADD', T, -1.9, g.math('MULTIPLY', z, 1.5)))
    nz = g.new('ShaderNodeTexNoise', noise_dimensions='3D')
    nz.inputs['Scale'].default_value = 2.3
    nz.inputs['Detail'].default_value = 3.0
    nz.inputs['Roughness'].default_value = .55
    g.l.new(vec, nz.inputs['Vector'])
    heat = g.math('MULTIPLY', g.math('SUBTRACT', g.math('SUBTRACT', nz.outputs['Fac'], .22), g.math('MULTIPLY', z, .62)), 2.6, None)
    heat = g.math('MINIMUM', g.math('MAXIMUM', heat, 0.), 1.)
    ramp = g.new('ShaderNodeValToRGB')
    cr = ramp.color_ramp
    cr.elements[0].position, cr.elements[0].color = 0, (.05, 0, 0, 1)
    cr.elements[1].position, cr.elements[1].color = 1, (1, .90, .60, 1)
    for pos_, col in ((.18, (.30, .02, .0, 1)), (.38, (.9, .16, .01, 1)), (.62, (1, .45, .05, 1)), (.84, (1, .72, .22, 1))):
        e = cr.elements.new(pos_)
        e.color = col
    g.l.new(heat, ramp.inputs[0])
    em = g.new('ShaderNodeEmission')
    g.l.new(ramp.outputs[0], em.inputs[0])
    g.l.new(g.math('MULTIPLY_ADD', heat, 2.6, .5), em.inputs[1])
    alpha = g.math('MULTIPLY', g.math('MULTIPLY', g.smooth(heat, .02, .22), I), g.smooth(z, 0., .06))
    mix = g.new('ShaderNodeMixShader')
    g.l.new(alpha, mix.inputs[0])
    g.l.new(g.new('ShaderNodeBsdfTransparent').outputs[0], mix.inputs[1])
    g.l.new(em.outputs[0], mix.inputs[2])
    g.l.new(mix.outputs[0], out.inputs[0])
    return m


def attr_emit_material(name, strength, soft=False):
    """emission coloured by the point attribute Col (rgb = colour, a = opacity)"""
    m = bpy.data.materials.new(name)
    m.surface_render_method = 'BLENDED'
    m.use_transparency_overlap = True
    g = Nodes(m)
    g.n.remove(g.n['Principled BSDF'])
    at = g.new('ShaderNodeAttribute', attribute_name='Col')
    em = g.new('ShaderNodeEmission')
    g.l.new(at.outputs['Color'], em.inputs[0])
    em.inputs[1].default_value = strength
    a = at.outputs['Alpha']
    if soft:
        lw = g.new('ShaderNodeLayerWeight')
        lw.inputs[0].default_value = .5
        a = g.math('MULTIPLY', a, g.math('POWER', g.math('SUBTRACT', 1., lw.outputs['Facing']), 1.6))
    mix = g.new('ShaderNodeMixShader')
    g.l.new(a, mix.inputs[0])
    g.l.new(g.new('ShaderNodeBsdfTransparent').outputs[0], mix.inputs[1])
    g.l.new(em.outputs[0], mix.inputs[2])
    g.l.new(mix.outputs[0], g.n['Material Output'].inputs[0])
    return m


def glow_material(name, color, ring=False):
    """camera-facing glow: radial falloff in object space (a ring for the roar shock wave)"""
    m = bpy.data.materials.new(name)
    m.surface_render_method = 'BLENDED'
    g = Nodes(m)
    g.n.remove(g.n['Principled BSDF'])
    tc = g.new('ShaderNodeTexCoord')
    ln = g.new('ShaderNodeVectorMath', operation='LENGTH')
    g.l.new(tc.outputs['Object'], ln.inputs[0])
    r = ln.outputs[1]
    if ring:
        f = g.math('EXPONENT', g.math('MULTIPLY', g.math('POWER', g.math('DIVIDE', g.math('SUBTRACT', r, .86), .07), 2.), -1.))
    else:
        f = g.math('EXPONENT', g.math('MULTIPLY', g.math('POWER', g.math('DIVIDE', r, .30), 2.), -1.))
        f = g.math('ADD', f, g.math('MULTIPLY', g.math('EXPONENT', g.math('MULTIPLY', g.math('POWER', g.math('DIVIDE', r, .07), 2.), -1.)), 2.))
    A = g.value('A', 0)
    em = g.new('ShaderNodeEmission')
    em.inputs[0].default_value = color
    g.l.new(g.math('MULTIPLY', f, g.math('MULTIPLY', A, 6.)), em.inputs[1])
    alpha = g.math('MINIMUM', g.math('MULTIPLY', f, A), 1.)
    mix = g.new('ShaderNodeMixShader')
    g.l.new(alpha, mix.inputs[0])
    g.l.new(g.new('ShaderNodeBsdfTransparent').outputs[0], mix.inputs[1])
    g.l.new(em.outputs[0], mix.inputs[2])
    g.l.new(mix.outputs[0], g.n['Material Output'].inputs[0])
    return m


def dragon_material():
    m = bpy.data.materials.new('DragonSpirit')
    g = Nodes(m)
    p = g.n['Principled BSDF']
    c = g.new('ShaderNodeVertexColor', layer_name='Col')
    g.l.new(c.outputs[0], p.inputs['Base Color'])
    g.l.new(c.outputs[0], p.inputs['Emission Color'])
    heat = g.value('Heat', 1)
    g.l.new(g.math('MULTIPLY', g.math('MULTIPLY_ADD', c.outputs[1], 1.1, .05), heat), p.inputs['Emission Strength'])
    p.inputs['Roughness'].default_value = .42
    p.inputs['Metallic'].default_value = .10
    p.inputs['Coat Weight'].default_value = 0.
    p.inputs['Specular IOR Level'].default_value = .25
    lw = g.new('ShaderNodeLayerWeight')
    lw.inputs[0].default_value = .35
    rim = g.new('ShaderNodeEmission')
    rim.inputs[0].default_value = (1, .25, .03, 1)
    g.l.new(g.math('MULTIPLY', g.math('POWER', lw.outputs['Facing'], 3.0), g.math('MULTIPLY', heat, .55)), rim.inputs[1])
    add = g.new('ShaderNodeAddShader')
    g.l.new(p.outputs[0], add.inputs[0])
    g.l.new(rim.outputs[0], add.inputs[1])
    g.l.new(add.outputs[0], g.n['Material Output'].inputs[0])
    return m


def paddle_sweep(mat, root):
    """adds the reveal: a hot band running out from the face centre, then a lasting ember glow of the painted dragon"""
    g = Nodes(mat)
    p = next(n for n in g.n if n.type == 'BSDF_PRINCIPLED')
    ec = p.inputs['Emission Color']
    if ec.links:
        src = ec.links[0].from_socket
        tint = g.new('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY')
        tint.inputs[0].default_value = 1.
        g.l.new(src, tint.inputs[6])
        tint.inputs[7].default_value = (1, .30, .07, 1)
        g.l.new(tint.outputs[2], ec)
    sock = p.inputs['Emission Strength']
    old = sock.links[0].from_socket if sock.links else None
    tc = g.new('ShaderNodeTexCoord', object=root)
    x, y, z = g.sep(tc.outputs['Object'])
    ln = g.new('ShaderNodeVectorMath', operation='LENGTH')
    g.l.new(g.comb(x, 0., g.math('SUBTRACT', z, FACE_C)), ln.inputs[0])
    r = ln.outputs[1]
    R = g.value('SweepR', -1)
    band = g.math('EXPONENT', g.math('MULTIPLY', g.math('POWER', g.math('DIVIDE', g.math('SUBTRACT', r, R), .03), 2.), -1.))
    band = g.math('MULTIPLY', band, g.value('Band', 0))
    inside = g.smooth(r, R, g.math('ADD', R, -.04), 0., 1.)
    inside = g.math('MULTIPLY', inside, g.value('Glow', 0))
    total = g.math('ADD', band, inside)
    if ec.links:
        rgb = g.new('ShaderNodeSeparateColor')
        g.l.new(src, rgb.inputs[0])
        total = g.math('MULTIPLY', total, g.smooth(rgb.outputs[1], .04, .35, .18, 1.))
    if old:
        total = g.math('ADD', total, old)
    g.l.new(total, sock)


# ---- build --------------------------------------------------------------------------------------------------------------
def load_dragon():
    d = np.load(os.path.join(WORK, 'dragon_long.npz'))
    v = d['verts']
    co = np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1)
    me = bpy.data.meshes.new('DragonRubySpirit')
    me.from_pydata(co.tolist(), [], d['faces'].tolist())
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    a.data.foreach_set('color', d['col'].reshape(-1))
    o = link(bpy.data.objects.new('DragonRubySpirit', me))
    for x in bpy.context.scene.objects:
        x.select_set(False)
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    md = o.modifiers.new('d', 'DECIMATE')
    md.ratio = 60000 / len(me.polygons)
    bpy.ops.object.modifier_apply(modifier='d')
    # trunk: ring mesh, ruby back and golden ribbed belly (as build_dragon_vfx.py, denser)
    SM = lambda x: np.where(np.asarray(x) > .30, .30 + (np.asarray(x) - .30) * 1.7, x)     # sculpt_long.py STRETCH
    SS = SM(np.array([.14, .24, .34, .55, .85, 1.20, 1.55, 1.85, 2.08, 2.25]))
    RR = np.array([.040, .040, .046, .058, .060, .053, .041, .028, .015, .004])
    rings, sides = 330, 18
    s = np.linspace(.15, float(SM(2.25)), rings)
    rr = np.interp(s, SS, RR)
    verts, cols = [], []
    for i in range(rings):
        rib = 1 + .045 * np.sin(2 * np.pi * s[i] / .05)
        for k in range(sides):
            ang = 2 * np.pi * k / sides
            belly = np.cos(ang) > .55
            q = rr[i] * (rib if belly else 1)
            verts.append((-s[i], -q * np.sin(ang) * .94, -q * np.cos(ang)))
            scale = .5 + .5 * (.5 + .5 * np.sin(s[i] * 120 + k * 2.1)) if not belly else 1     # faint scale pattern
            cols.append((.72, .26, .06, .10) if belly else (.50 * (.85 + .15 * scale), .010, .012, .10))
    faces = [(i * sides + k, (i + 1) * sides + k, (i + 1) * sides + (k + 1) % sides, i * sides + (k + 1) % sides)
             for i in range(rings - 1) for k in range(sides)]
    faces.append(tuple(range((rings - 1) * sides, rings * sides))[::-1])
    tm = bpy.data.meshes.new('trunk')
    tm.from_pydata(verts, [], faces)
    ta = tm.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    ta.data.foreach_set('color', np.asarray(cols, np.float32).reshape(-1))
    t = link(bpy.data.objects.new('trunk', tm))
    t.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.join()
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons))
    o.data.materials.append(dragon_material())
    rest = np.empty(len(o.data.vertices) * 3, np.float32)
    o.data.vertices.foreach_get('co', rest)
    rest = rest.reshape(-1, 3).astype(float)
    o.data.update()
    return o, -rest[:, 0], -rest[:, 1], rest[:, 2]       # s, lateral, dorsal (sculpt metres)


def build(percent):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 1920, 1080, percent
    sc.render.fps = FPS
    sc.eevee.taa_render_samples = 24
    sc.eevee.use_shadows = True
    sc.eevee.shadow_pool_size = '1024'
    sc.eevee.use_raytracing = False
    sc.view_settings.view_transform = 'Khronos PBR Neutral'      # the game's Showroom look uses Neutral tonemapping
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGB'
    w = bpy.data.worlds.new('World')
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1)
    S = {'scene': sc, 'world': w}

    # grid room: floor and four walls, open top
    rm = room_material()
    h = HALF
    mesh_obj('Floor', [(-h, -h, 0), (h, -h, 0), (h, h, 0), (-h, h, 0)], [(0, 1, 2, 3)], rm)
    for name, quad in (('WallBack', [(-h, h, 0), (h, h, 0), (h, h, WALL), (-h, h, WALL)]), ('WallLeft', [(-h, -h, 0), (-h, h, 0), (-h, h, WALL), (-h, -h, WALL)]),
                       ('WallRight', [(h, h, 0), (h, -h, 0), (h, -h, WALL), (h, h, WALL)]), ('WallFront', [(h, -h, 0), (-h, -h, 0), (-h, -h, WALL), (h, -h, WALL)])):
        mesh_obj(name, quad, [(0, 1, 2, 3)], rm)
    S['room'] = rm

    # paddle
    with bpy.data.libraries.load(PADDLE, link=False) as (src, dst):
        dst.objects = list(src.objects)
    names = {'face_base': 'T_DragonRuby_Face_BaseColor', 'face_normal': 'T_DragonRuby_Face_Normal', 'face_mask': 'T_DragonRuby_Face_Mask',
             'grip_base': 'T_DragonRuby_Grip_BaseColor', 'grip_normal': 'T_DragonRuby_Grip_Normal', 'grip_mask': 'T_DragonRuby_Grip_Mask'}
    for img in bpy.data.images:
        if img.name in names:
            img.filepath = os.path.join(TEXDIR, names[img.name] + '.png')
            img.reload()
    root = None
    for o in dst.objects:
        link(o)
        if o.type == 'EMPTY':
            root = o
    root.location = (0, 0, Z0)
    S['root'] = root
    S['paddle_mats'] = [m for m in bpy.data.materials if m.name.startswith('DragonRuby_')]
    for m in S['paddle_mats']:
        paddle_sweep(m, root)

    # dragon
    S['dragon'], s0, lat0, up0 = load_dragon()
    S['s0'], S['lat0'], S['up0'] = s0 * K, lat0 * K, up0 * K
    S['mouth'] = int(np.argmin((s0 - .035) ** 2 + (up0 + .045) ** 2 + lat0 ** 2))
    S['neck'] = int(np.argmin((s0 - .22) ** 2 + up0 ** 2 + lat0 ** 2))
    S['trunk'] = np.where((s0 > .3) & (s0 < 3.45))[0]

    # fire: ring around the paddle, column where the dragon breaks through the floor
    seg = 96
    cv = [(math.cos(2 * math.pi * i / seg), math.sin(2 * math.pi * i / seg), z) for z in (0, 1) for i in range(seg)]
    cf = [(i, (i + 1) % seg, seg + (i + 1) % seg, seg + i) for i in range(seg)]
    S['ring'] = [mesh_obj('FireRing%d' % i, cv, cf, flame_material('Flame%d' % i)) for i in range(2)]
    cone = [(x * (1 - .7 * z), y * (1 - .7 * z), z) for x, y, z in cv]          # tapers to a tip
    S['column'] = mesh_obj('FireColumn', cone, cf, flame_material('FlameColumn'))
    S['column'].location = (PATH.marks['floor'][0], PATH.marks['floor'][1], 0)

    # particles
    S['embers'] = link(bpy.data.objects.new('Embers', bpy.data.meshes.new('Embers')))
    S['embers'].data.materials.append(attr_emit_material('Ember', 3.5))
    S['puffs'] = link(bpy.data.objects.new('Puffs', bpy.data.meshes.new('Puffs')))
    S['puffs'].data.materials.append(attr_emit_material('Puff', 1.6, soft=True))
    import bmesh
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1)
    S['ico_v'] = np.array([v.co[:] for v in bm.verts])
    S['ico_f'] = np.array([[v.index for v in f.verts] for f in bm.faces])
    bm.free()

    # glows: roar shock waves, impact flash and streak
    quad = [(-1, -1, 0), (1, -1, 0), (1, 1, 0), (-1, 1, 0)]
    S['shock'] = [mesh_obj('Shock%d' % i, quad, [(0, 1, 2, 3)], glow_material('Shock%d' % i, (1, .45, .10, 1), ring=True)) for i in range(3)]
    S['flash'] = mesh_obj('Flash', quad, [(0, 1, 2, 3)], glow_material('Flash', (1, .80, .55, 1)))
    S['streak'] = mesh_obj('Streak', quad, [(0, 1, 2, 3)], glow_material('Streak', (1, .55, .25, 1)))

    for o in [S['embers'], S['puffs'], S['column'], S['flash'], S['streak']] + S['ring'] + S['shock']:
        o.visible_shadow = False
    # lights
    S['sky'] = light('Sky', 'AREA', (0, 0, 0), (1, .98, .95), 4.0)
    S['sky'].data.shape = 'SQUARE'
    S['sky'].location = (0, 0, WALL - .05)
    aim(S['sky'], (0, 0, 0))
    S['key'] = light('Key', 'SPOT', (0, 0, 0), (1, .95, .88), .35)
    S['key'].data.spot_size, S['key'].data.spot_blend = math.radians(26), .7
    S['key'].location = (-1.0, -1.5, 1.5)
    aim(S['key'], (0, 0, .55))
    S['rim'] = light('Rim', 'SPOT', (0, 0, 0), (1, .85, .7), .25)
    S['rim'].data.spot_size, S['rim'].data.spot_blend = math.radians(24), .7
    S['rim'].location = (.7, 1.2, 1.2)
    aim(S['rim'], (0, 0, .55))
    S['l_ring'] = light('RingLight', 'POINT', (0, 0, 0), (1, .40, .10), .35)
    S['l_ring'].location = (0, 0, .14)
    S['l_col'] = light('ColumnLight', 'POINT', (0, 0, 0), (1, .45, .12), .2)
    S['l_col'].location = (PATH.marks['floor'][0], PATH.marks['floor'][1], .25)
    S['l_dragon'] = light('DragonLight', 'POINT', (0, 0, 0), (1, .30, .08), .25)
    S['l_mouth'] = light('MouthLight', 'POINT', (0, 0, 0), (1, .60, .25), .1)
    S['l_flash'] = light('FlashLight', 'POINT', (0, 0, 0), (1, .75, .50), .15)
    S['l_face'] = light('FaceLight', 'POINT', (0, 0, 0), (1, .28, .06), .2)

    for k in ('l_col', 'l_mouth', 'l_flash', 'l_face'):
        S[k].data.use_shadow = False
    cam = bpy.data.cameras.new('Camera')
    cam.lens, cam.sensor_width, cam.clip_start = 40, 36, .02
    cam.dof.use_dof = True
    cam.dof.aperture_fstop = 5.6
    S['cam'] = link(bpy.data.objects.new('Camera', cam))
    sc.camera = S['cam']

    # bloom
    comp = bpy.data.node_groups.new('Comp', 'CompositorNodeTree')
    comp.interface.new_socket('Image', in_out='OUTPUT', socket_type='NodeSocketColor')
    rl = comp.nodes.new('CompositorNodeRLayers')
    gl = comp.nodes.new('CompositorNodeGlare')
    gl.inputs['Type'].default_value = 'Bloom'
    gl.inputs['Quality'].default_value = 'High'
    gl.inputs['Threshold'].default_value = 1.4
    gl.inputs['Strength'].default_value = .35
    gl.inputs['Size'].default_value = .6
    out = comp.nodes.new('NodeGroupOutput')
    comp.links.new(rl.outputs['Image'], gl.inputs['Image'])
    comp.links.new(gl.outputs[0], out.inputs[0])
    sc.compositing_node_group = comp
    sc.render.use_compositing = True
    return S


# ---- particles ----------------------------------------------------------------------------------------------------------
class Particles:
    def __init__(self):
        self.p = np.zeros((0, 3))
        self.v = np.zeros((0, 3))
        self.age, self.life, self.size, self.seed = (np.zeros(0) for _ in range(4))
        self.kind = np.zeros(0, int)

    def add(self, p, v, life, size, kind):
        n = len(p)
        if not n:
            return
        self.p = np.vstack([self.p, p])
        self.v = np.vstack([self.v, v])
        self.age = np.concatenate([self.age, np.zeros(n)])
        self.life = np.concatenate([self.life, np.broadcast_to(life, n)])
        self.size = np.concatenate([self.size, np.broadcast_to(size, n)])
        self.seed = np.concatenate([self.seed, rng.random(n) * 50])
        self.kind = np.concatenate([self.kind, np.full(n, kind)])

    def step(self, dt, t):
        if not len(self.age):
            return
        self.age += dt
        keep = self.age < self.life
        for a in ('p', 'v', 'age', 'life', 'size', 'seed', 'kind'):
            setattr(self, a, getattr(self, a)[keep])
        k, P, s = self.kind, self.p, self.seed
        up = np.where(k == 1, -3.2, np.where(k == 2, .7, 1.2))
        drag = np.where(k == 1, 1.0, np.where(k == 2, 2.8, 1.7))[:, None]
        turb = np.stack([np.sin(3.1 * P[:, 2] + 2.3 * t + s), np.cos(2.7 * P[:, 0] + 1.9 * t + 1.3 * s), .3 * np.sin(2.2 * P[:, 1] + 1.7 * t + .7 * s)], 1)
        turb *= np.where(k == 1, 0., 1.5)[:, None]
        acc = turb.copy()
        acc[:, 2] += up
        self.v += (acc - drag * self.v) * dt
        self.p += self.v * dt
        low = self.p[:, 2] < .003
        self.p[low, 2] = .003
        self.v[low, 2] = np.abs(self.v[low, 2]) * .25
        self.p[:, :2] = np.clip(self.p[:, :2], -HALF + .01, HALF - .01)


def rand_dirs(n):
    d = rng.normal(size=(n, 3))
    return d / np.linalg.norm(d, axis=1, keepdims=True)


def emit(F, t, c, S, pos):
    """spawn particles for this frame; pos = deformed dragon vertices (or None)"""
    n = lambda rate: rng.poisson(rate)
    if c['ring_i'] > .05:
        m = n(2 * c['ring_i'] + 6 * c['ring_h'])
        a = rng.random(m) * 2 * np.pi
        r = c['ring_r'] * (.85 + .2 * rng.random(m))
        F.add(np.stack([r * np.cos(a), r * np.sin(a), np.full(m, .01)], 1), np.stack([np.cos(a) * .1, np.sin(a) * .1, .4 + .6 * rng.random(m)], 1) + rand_dirs(m) * .08,
              .7 + .7 * rng.random(m), .0016 + .0016 * rng.random(m), 0)
    if .50 < t < .95:                                         # the dragon breaks through the floor
        fx, fy = PATH.marks['floor'][:2]
        m = n(20)
        F.add(np.stack([fx + rng.normal(0, .06, m), fy + rng.normal(0, .06, m), np.full(m, .02)], 1),
              rand_dirs(m) * .7 + np.array([0, 0, 1.6]) * (.6 + .8 * rng.random(m))[:, None], .5 + .7 * rng.random(m), .002 + .002 * rng.random(m), 0)
        m = n(1.2)
        F.add(np.stack([fx + rng.normal(0, .05, m), fy + rng.normal(0, .05, m), np.full(m, .03)], 1),
              rand_dirs(m) * .25 + np.array([0, 0, 1.1]), .4 + .3 * rng.random(m), .03 + .02 * rng.random(m), 2)
    if pos is not None:
        idx = S['trunk'][rng.integers(0, len(S['trunk']), n(4 * c['heat']))]
        P = pos[idx]
        P = P[P[:, 2] > .02]
        F.add(P, rand_dirs(len(P)) * .12 + np.array([0, 0, .15]), .45 + .6 * rng.random(len(P)), .0014 + .0014 * rng.random(len(P)), 0)
        if TR + .1 < t < TR + .55:                             # roar: fire breath, mostly upward and past the camera
            mouth, neck = pos[S['mouth']], pos[S['neck']]
            d = mouth - neck
            d /= np.linalg.norm(d)
            d = d + np.array([0, 0, .8])
            d /= np.linalg.norm(d)
            m = n(.35)
            F.add(np.repeat((mouth + d * .03)[None], m, 0), d * (1.3 + .8 * rng.random(m))[:, None] + rand_dirs(m) * .3, .3 + .3 * rng.random(m), .016 + .012 * rng.random(m), 2)
            m = n(2)
            F.add(np.repeat(mouth[None], m, 0), d * (1.8 + 1.4 * rng.random(m))[:, None] + rand_dirs(m) * .5, .4 + .5 * rng.random(m), .002 + .0015 * rng.random(m), 0)
    if TE - .02 < t < TE + .09:                               # impact sparks across the face and toward the camera
        e = np.asarray(PATH.marks['entry'])
        nrm = np.array([math.sin(YAW), -math.cos(YAW), 0])
        side = np.array([math.cos(YAW), math.sin(YAW), 0])
        m = n(70)
        a = rng.random(m) * 2 * np.pi
        dirs = side * np.cos(a)[:, None] + np.array([0, 0, 1.]) * np.sin(a)[:, None] + nrm * (.2 + .6 * rng.random(m))[:, None]
        F.add(np.repeat((e + nrm * .015)[None], m, 0), dirs * (1.4 + 2.2 * rng.random(m))[:, None], .3 + .5 * rng.random(m), .0012 + .001 * rng.random(m), 1)
    if TM < t < TM + 1.3:                                     # fire spreading over the floor
        m = n(26)
        a = rng.random(m) * 2 * np.pi
        r = c['ring_r'] * (.9 + .15 * rng.random(m))
        P = np.stack([r * np.cos(a), r * np.sin(a), np.full(m, .01)], 1)
        inside = (np.abs(P[:, 0]) < HALF - .05) & (np.abs(P[:, 1]) < HALF - .05) & (P[:, 1] > -1.0)
        P = P[inside]
        F.add(P, rand_dirs(len(P)) * .1 + np.array([0, 0, .7]), .6 + .7 * rng.random(len(P)), .0018 + .0018 * rng.random(len(P)), 0)
    if t > TE + .1:                                           # the paddle smoulders
        m = n(1.6)
        side = np.array([math.cos(c['yaw']), math.sin(c['yaw']), 0])
        nrm = np.array([math.sin(c['yaw']), -math.cos(c['yaw']), 0])
        P = side * rng.uniform(-.08, .08, m)[:, None] + np.array([0, 0, Z0 + FACE_C]) + np.array([0, 0, 1.]) * rng.uniform(-.1, .1, m)[:, None] + nrm * .012
        F.add(P, rand_dirs(m) * .05 + np.array([0, 0, .15]), .9 + .8 * rng.random(m), .0012 + .001 * rng.random(m), 0)


def ember_colour(a):
    keys = np.array([0, .22, .55, .85, 1.])
    cols = np.array([[1, .85, .45], [1, .48, .07], [.95, .18, .02], [.5, .04, .01], [.15, .01, 0]])
    return np.stack([np.interp(a, keys, cols[:, j]) for j in range(3)], 1)


def draw_particles(F, S):
    k = F.kind
    a = F.age / F.life
    # embers and sparks: stretched octahedra along the velocity (fake motion blur)
    e = np.where(k != 2)[0]
    V, Fc, C = [], [], []
    if len(e):
        p, v = F.p[e], F.v[e]
        sp = np.linalg.norm(v, axis=1)
        u = v / np.maximum(sp, 1e-6)[:, None]
        u[sp < 1e-4] = (0, 0, 1)
        w = F.size[e] * (1 - a[e] ** 3) * .6
        ln = np.maximum(w * 5.0, sp / FPS * 2.2)
        a1 = np.cross(u, [.3, .5, .81])
        a1 /= np.linalg.norm(a1, axis=1, keepdims=True)
        a2 = np.cross(u, a1)
        V = np.stack([p + u * ln[:, None] * .5, p - u * ln[:, None] * .5, p + a1 * w[:, None], p - a1 * w[:, None], p + a2 * w[:, None], p - a2 * w[:, None]], 1).reshape(-1, 3)
        base = np.array([[0, 2, 4], [0, 4, 3], [0, 3, 5], [0, 5, 2], [1, 4, 2], [1, 3, 4], [1, 5, 3], [1, 2, 5]])
        Fc = (base[None] + 6 * np.arange(len(e))[:, None, None]).reshape(-1, 3)
        col = ember_colour(a[e]) * (1.4 - a[e])[:, None]
        C = np.repeat(np.concatenate([col, np.ones((len(e), 1))], 1), 6, 0)
    set_mesh(S['embers'].data, V, Fc, C)
    q = np.where(k == 2)[0]
    V, Fc, C = [], [], []
    if len(q):
        r = F.size[q] * (.45 + 1.3 * np.sqrt(a[q]))
        iv, ifc = S['ico_v'], S['ico_f']
        V = (F.p[q][:, None] + iv[None] * r[:, None, None]).reshape(-1, 3)
        Fc = (ifc[None] + len(iv) * np.arange(len(q))[:, None, None]).reshape(-1, 3)
        col = ember_colour(np.clip(a[q] * 1.15, 0, 1)) * (1.6 - 1.2 * a[q])[:, None]
        alpha = (1 - a[q]) ** 1.3 * .6
        C = np.repeat(np.concatenate([col, alpha[:, None]], 1), len(iv), 0)
    set_mesh(S['puffs'].data, V, Fc, C)


# ---- per frame ----------------------------------------------------------------------------------------------------------
def deform(S, t, c):
    Lh = HEAD(t)
    s, lat, up = S['s0'].copy(), S['lat0'], S['up0'].copy()
    # head thrown back for the roar, jaw open
    th = c['head_up']
    if th:
        w = sstep(.30 * K, .16 * K, s) * th
        ds, du = s - .24 * K, up.copy()
        s = .24 * K + ds * np.cos(w) + du * np.sin(w)
        up = -ds * np.sin(w) + du * np.cos(w)
    jw = c['jaw']
    if jw:
        w = sstep(-.040 * K, -.060 * K, S['up0']) * sstep(.17 * K, .12 * K, S['s0']) * -jw
        ds, du = s - .17 * K, up + .035 * K
        s = .17 * K + ds * np.cos(w) + du * np.sin(w)
        up = -.035 * K - ds * np.sin(w) + du * np.cos(w)
    Lv = Lh - s
    col = sstep(LE, LE - .07, Lv)                              # swallowed by the face
    Lv = np.minimum(Lv, LE)
    P, T, D, B = PATH.sample(Lv)
    ph = 2 * np.pi * (S['s0'] / .55 - 1.15 * t)
    amp = c['wiggle'] * sstep(.12, .55, S['s0'] / BODY)
    off = D * (up + amp * .5 * np.cos(ph))[:, None] + B * (lat + amp * np.sin(ph))[:, None]
    pos = P + off * col[:, None]
    me = S['dragon'].data
    me.vertices.foreach_set('co', pos.astype(np.float32).ravel())
    me.update()
    visible = Lh > LF - .05 and Lh < LE + BODY + .05
    S['dragon'].hide_render = not visible
    return pos if visible else None, Lh


def apply(S, t, c, pos, Lh):
    sc = S['scene']
    S['world'].node_tree.nodes['Background'].inputs[1].default_value = .30 * c['room']
    S['sky'].data.energy = 230 * c['room']
    S['key'].data.energy = 260 * (.25 + .75 * c['room'])
    S['rim'].data.energy = 180 * (.35 + .65 * c['room'])
    for m, k in ((S['room'], None),):
        setv(m, 'WaveR', c['wave_r'])
        setv(m, 'WaveA', c['wave_a'])
        setv(m, 'RingR', c['ring_r'])
        setv(m, 'WarmA', c['warm_a'])
    # fire ring (two layers) and the floor column
    for i, o in enumerate(S['ring']):
        r = c['ring_r'] * (1, .82)[i]
        o.scale = (r, r, max(c['ring_h'] * (1, .7)[i], 1e-4))
        o.hide_render = c['ring_h'] < 1e-3 or c['ring_i'] < .01
        m = o.data.materials[0]
        setv(m, 'T', t + 7 * i)
        setv(m, 'I', c['ring_i'])
        setv(m, 'Rho', max(1.2, r * 7.5))
    o = S['column']
    o.scale = (.13, .13, max(c['col_h'], 1e-4))
    o.hide_render = c['col_h'] < 1e-3
    m = o.data.materials[0]
    setv(m, 'T', t * 1.6)
    setv(m, 'I', c['col_i'])
    setv(m, 'Rho', 1.1)
    # paddle
    S['root'].rotation_euler = (0, 0, c['yaw'])
    for m in S['paddle_mats']:
        setv(m, 'SweepR', c['sweep_r'])
        setv(m, 'Band', c['band'])
        setv(m, 'Glow', c['glow'])
    setv(S['dragon'].data.materials[0], 'Heat', c['heat'])
    # lights
    S['l_ring'].data.energy = c['l_ring']
    S['l_col'].data.energy = c['l_col']
    S['l_dragon'].data.energy = c['l_dragon'] if pos is not None else 0
    if pos is not None:
        P, T, D, B = PATH.sample(min(Lh - .45, LE))
        P = np.asarray(P) + np.asarray(D) * .08
        S['l_dragon'].location = (P[0], P[1], max(P[2], .06))
        S['l_mouth'].location = tuple(pos[S['mouth']])
    S['l_mouth'].data.energy = c['l_mouth']
    nrm = Vector((math.sin(c['yaw']), -math.cos(c['yaw']), 0))
    e = Vector(PATH.marks['entry'])
    S['l_flash'].location = e + nrm * .50
    S['l_flash'].data.energy = c['l_flash']
    S['l_face'].location = Vector((0, 0, Z0 + FACE_C)) + nrm * .50
    S['l_face'].data.energy = c['l_face']
    # camera (+ shake)
    v = CAM(t)
    cam = S['cam']
    cam.location = Vector(v[:3]) + Vector(c['shake'])
    target = Vector(v[3:]) + Vector(c['shake'] * .6)
    aim(cam, target)
    cam.data.dof.focus_distance = (target - cam.location).length
    rot = cam.rotation_euler.copy()
    # glows face the camera
    for i, o in enumerate(S['shock']):
        k = c['shock%d' % i]
        o.hide_render = not (0 < k < 1) or pos is None
        if not o.hide_render:
            mouth, neck = Vector(pos[S['mouth']]), Vector(pos[S['neck']])
            d = (mouth - neck).normalized()
            o.location = mouth + d * (.03 + .10 * k)
            o.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
            sz = .04 + (.36, .28, .21)[i] * (1 - (1 - k) ** 2.2)
            o.scale = (sz, sz, sz)
            setv(o.data.materials[0], 'A', (1 - k) ** 1.5 * (1., .75, .55)[i])
    f = c['flash']
    for o, sc_ in ((S['flash'], (.30, .30)), (S['streak'], (1.0, .018))):
        o.hide_render = f < .01
        o.location = e + nrm * .03
        o.rotation_euler = rot
        o.scale = (sc_[0] * (.6 + .6 * f), sc_[1] * (.6 + .6 * f), 1)
        setv(o.data.materials[0], 'A', f)


def run(frames, outdir, percent):
    S = build(percent)
    os.makedirs(outdir, exist_ok=True)
    F = Particles()
    dt = 1 / FPS
    want = sorted(set(frames))
    last = want[-1]
    import time
    for f in range(last + 1):
        t = f / FPS
        c = cues(t)
        pos, Lh = deform(S, t, c)
        emit(F, t, c, S, pos)
        F.step(dt, t)
        if f in want:
            draw_particles(F, S)
            apply(S, t, c, pos, Lh)
            S['scene'].render.filepath = os.path.join(outdir, 'f_%04d.png' % f)
            t0 = time.time()
            bpy.ops.render.render(write_still=True)
            print('FRAME %d t=%.2f %.1fs particles %d' % (f, t, time.time() - t0, len(F.age)), flush=True)


if MODE == 'still':
    run([int(x) for x in ARGS[2].split(',')], os.path.join(WORK, 'stills'), int(ARGS[3]) if len(ARGS) > 3 else 50)
elif MODE == 'frames':
    run(list(range(int(ARGS[2]), int(ARGS[3]) + 1)), os.path.join(WORK, 'frames2'), int(ARGS[4]) if len(ARGS) > 4 else 100)
elif MODE == 'bake':
    # Game data: Unity coordinates of the reveal root = Blender metres with y and z swapped (the root sits at the paddle centre - (Z0 + .206) m).
    import json
    out = ARGS[2]
    os.makedirs(out, exist_ok=True)
    U = lambda v: [round(float(v[0]), 5), round(float(v[2]), 5), round(float(v[1]), 5)]
    step = .01
    Ls = np.arange(0, PATH.length, step)
    P, T, D, B = PATH.sample(Ls)
    nz = lambda a: a / np.linalg.norm(a, axis=1, keepdims=True)
    T, D, B = nz(T), nz(D), nz(B)
    hx, hy, hm = HEAD.keys
    cx, cy, cm = CAM.keys
    swap = [0, 2, 1, 3, 5, 4]
    flat = lambda rows: [round(float(x), 5) for r in rows for x in r]
    data = {
        'skinId': 'paddle.dragonruby', 'fps': FPS, 'length': LENGTH, 'k': K, 'z0': Z0, 'faceC': FACE_C, 'yaw': YAW, 'body': BODY, 'lf': LF, 'le': LE,
        'tr': TR, 'te': TE, 'tm': TM, 'shocks': list(SHOCKS), 'spinFrom': SPIN_FROM, 'step': step,
        'floor': U(PATH.marks['floor'][:2] + (0,)), 'entry': U(PATH.marks['entry']),
        'pathP': flat(U(x) for x in P), 'pathT': flat(U(x) for x in T), 'pathD': flat(U(x) for x in D), 'pathB': flat(U(x) for x in B),
        'headT': hx.tolist(), 'headV': hy[:, 0].tolist(), 'headM': hm[:, 0].tolist(),
        'cameraT': cx.tolist(), 'cameraV': flat(cy[:, swap]), 'cameraM': flat(cm[:, swap]),
        'channels': [{'name': k, 't': [float(a) for a, _ in v], 'v': [float(b) for _, b in v]} for k, v in ENV.items()],
    }
    json.dump(data, open(os.path.join(out, 'dragonruby_reveal.json'), 'w'), separators=(',', ':'))
    print('BAKED path', len(P), 'samples, env', len(ENV), 'channels')
elif MODE == 'mesh':
    # The long dragon for the game, straight: Unity x = s (behind the nose), y = dorsal, z = lateral, sculpt metres.
    out = ARGS[2]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    d = np.load(os.path.join(WORK, 'dragon_long.npz'))
    v = d['verts']
    me = bpy.data.meshes.new('DragonRubyRevealSpirit')
    me.from_pydata(np.stack([-v[:, 0], -v[:, 2], v[:, 1]], 1).tolist(), [], d['faces'].tolist())
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    a.data.foreach_set('color', d['col'].reshape(-1))
    o = link(bpy.data.objects.new('DragonRubyRevealSpirit', me))
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    md = o.modifiers.new('d', 'DECIMATE')
    md.ratio = int(ARGS[3]) / len(me.polygons)
    bpy.ops.object.modifier_apply(modifier='d')
    SM = lambda x: np.where(np.asarray(x) > .30, .30 + (np.asarray(x) - .30) * 1.7, x)
    SS = SM(np.array([.14, .24, .34, .55, .85, 1.20, 1.55, 1.85, 2.08, 2.25]))
    RR = np.array([.040, .040, .046, .058, .060, .053, .041, .028, .015, .004])
    rings, sides = int(ARGS[4]), int(ARGS[5])
    s_ = np.linspace(.15, float(SM(2.25)), rings)
    rr = np.interp(s_, SS, RR)
    verts, cols = [], []
    for i in range(rings):
        rib = 1 + .045 * np.sin(2 * np.pi * s_[i] / .05)
        for k_ in range(sides):
            ang = 2 * np.pi * k_ / sides
            belly = np.cos(ang) > .55
            q = rr[i] * (rib if belly else 1)
            verts.append((-s_[i], -q * np.sin(ang) * .94, -q * np.cos(ang)))
            sc_ = .5 + .5 * (.5 + .5 * np.sin(s_[i] * 120 + k_ * 2.1)) if not belly else 1
            cols.append((.72, .26, .06, .10) if belly else (.50 * (.85 + .15 * sc_), .010, .012, .10))
    faces = [(i * sides + k_, (i + 1) * sides + k_, (i + 1) * sides + (k_ + 1) % sides, i * sides + (k_ + 1) % sides) for i in range(rings - 1) for k_ in range(sides)]
    faces.append(tuple(range((rings - 1) * sides, rings * sides))[::-1])
    tm = bpy.data.meshes.new('trunk')
    tm.from_pydata(verts, [], faces)
    ta = tm.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    ta.data.foreach_set('color', np.asarray(cols, np.float32).reshape(-1))
    t_ = link(bpy.data.objects.new('trunk', tm))
    t_.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.join()
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.quads_convert_to_tris()
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons))
    os.makedirs(out, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, 'DragonRubyRevealSpirit.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', colors_type='LINEAR', bake_anim=False, path_mode='STRIP')
    print('MESH tris', len(o.data.polygons), 'verts', len(o.data.vertices))
elif MODE == 'path':
    print('PATH length %.2f body %.2f coil A %.3f' % (PATH.length, BODY, PATH.coil_a), {k: round(v, 2) for k, v in PATH.knot.items()})
    for t in np.arange(0, 7.3, .25):
        print('t %.2f L %.2f' % (t, HEAD(t)))
