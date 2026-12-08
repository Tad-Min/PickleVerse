"""Blue Phoenix - shop reveal "Lam Phuong Pha Noan", design demo (Blender 5.1, script only).

    blender --background --factory-startup --python phoenix_demo.py -- <work> still 60,250 [percent]
    blender --background --factory-startup --python phoenix_demo.py -- <work> frames 0 599 [percent]
    blender --background --factory-startup --python phoenix_demo.py -- <work> bake <dir>          timeline + path for the game

A blue-black egg wakes up, cracks along its shards and bursts in blue-black fire; the blue phoenix flies out, screams at the camera,
loops and dives into the paddle face; a ring of blue-black fire flares around the paddle and dies. One timeline in seconds drives it all.
World: metres, z up, the paddle front faces -y (turned YAW toward the camera), the floor is z = 0.
"""
import math, os, sys
import bpy, bmesh
import numpy as np
from mathutils import Vector

ARGS = sys.argv[sys.argv.index('--') + 1:]
WORK, MODE = ARGS[0], ARGS[1]
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, '..', '..', '..', '..'))
PADDLE = os.path.join(REPO, 'ArtSource', 'Paddles', 'BluePhoenix', 'BluePhoenixPaddle.blend')
TEXDIR = os.path.join(REPO, 'My project', 'Assets', 'Models', 'Paddle', 'BluePhoenix')
ATLAS = os.path.join(REPO, 'My project', 'Assets', 'VFX', 'PaddleSkins', 'BluePhoenix', 'Textures', 'T_BluePhoenix_Feathers.png')
PHOENIX_SRC = os.path.join(REPO, 'ArtSource', 'VFX', 'BluePhoenix', 'build_phoenix_vfx.py')
FPS, LENGTH = 60, 10.0
KP = .42                       # phoenix scale (spine metres -> scene metres)
Z0, FACE_C = .30, .278         # pommel bottom above the floor, face centre in paddle space
YAW = math.radians(15)
CELL, LINE, HALF, WALL, STEP = .15, .0065, 2.1, 2.8, .002
EGG = np.array([-.27, -.40, 0.])                  # egg on the floor, in front-left of the paddle
EGG_H, EGG_R = .30, .105
TB, TS, TE = 2.95, 4.85, 6.55                     # burst, scream starts, head enters the face
TF = TE + .07                                     # fire ring flares
BEATS = [(.35, .45), (.85, .5), (1.3, .6), (1.75, .72), (2.15, .85), (2.5, .95), (2.72, 1.0), (2.88, 1.0)]
rng = np.random.default_rng(11)

BLUE_FIRE = [(0, (0, 0, 0)), (.18, (0, .01, .05)), (.38, (.02, .10, .75)), (.62, (.10, .45, 1.0)), (.84, (.45, .80, 1.0)), (1, (.85, .96, 1.0))]


# ---- curves -------------------------------------------------------------------------------------------------------------
def sstep(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def env(t, keys):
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


def spline(P):
    P = np.asarray(P, float)
    E = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]])
    out, starts, count = [], [], 0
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


# ---- flight of the phoenix ----------------------------------------------------------------------------------------------
class Path:
    def __init__(self):
        e = EGG
        pts = [(e[0], e[1], -.12), (e[0], e[1], .12), (e[0], e[1] - .01, .40), (-.20, -.36, .62), (-.04, -.30, .80), (.10, -.38, .95), (.06, -.52, 1.03)]
        k = {'egg': 1}
        k['hover'] = len(pts)
        pts += [(.02, -.70, 1.08)]
        k['hover2'] = len(pts)
        pts += [(.03, -.78, 1.12)]
        loop = [(-.06, -.80, 1.27), (-.05, -.68, 1.38), (-.03, -.50, 1.33), (-.02, -.34, 1.12), (-.01, -.18, .86)]
        pts += [rot_z(p, YAW * .5) for p in loop]
        F0 = np.array(rot_z((0, -.012, Z0 + FACE_C), YAW))
        nrm = np.array(rot_z((0, 1, 0), YAW))
        k['entry'] = len(pts)
        pts += [tuple(F0), tuple(F0 + nrm * .10 - np.array([0, 0, .12])), tuple(F0 + nrm * .14 - np.array([0, 0, .28]))]
        self.P, knotL = spline(pts)
        self.knot = {name: float(knotL[i]) for name, i in k.items()}
        self.marks = {name: pts[i] for name, i in k.items()}
        P = self.P
        T = np.gradient(P, axis=0)
        T /= np.linalg.norm(T, axis=1, keepdims=True)
        T = smooth(T, 9)
        T /= np.linalg.norm(T, axis=1, keepdims=True)
        self.T = T
        Da = rmf(P, T, int(self.knot['egg'] / STEP) + 120, np.array([0, -1., 0]))      # rising: the back faces the camera side
        Db = rmf(P, T, int(self.knot['hover'] / STEP), np.array([0, 0, 1.]))            # hovering: back up, facing the camera
        Dc = rmf(P, T, int(self.knot['entry'] / STEP) - 40, np.array([0, 0, 1.]))       # diving: back up
        Ls = np.arange(len(P)) * STEP

        def blend(A, Bv, w):
            ang = np.unwrap(np.arctan2((np.cross(A, Bv) * T).sum(1), (A * Bv).sum(1)))
            a = (ang * w)[:, None]
            return A * np.cos(a) + np.cross(T, A) * np.sin(a)
        D = blend(Da, Db, sstep(self.knot['egg'] + .3, self.knot['hover'] - .05, Ls))
        D = blend(D, Dc, sstep(self.knot['hover2'] + .45, self.knot['entry'] - .15, Ls))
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


PATH = Path()
LEGG, LE = PATH.L('egg'), PATH.L('entry')
BODY = 1.95 * KP
HEAD = pchip([(0, LEGG - .3), (TB, LEGG), (TB + .35, LEGG + .28), (4.70, PATH.L('hover')), (TS + 1.0, PATH.L('hover2')), (TE, LE), (TE + .30, LE + BODY + .1)])


# ---- timeline -----------------------------------------------------------------------------------------------------------
ENV = {
    'room': [(0, .03), (TF + .9, .03), (TF + 2.0, 1)],
    'crack_r': [(1.25, 0), (1.3, .03), (2.1, .12), (2.88, .50)],
    'crack_w': [(1.25, 0), (1.3, .0018), (2.88, .004)],
    'crack_i': [(1.25, 0), (1.3, 5), (2.85, 12), (TB, 26), (TB + .12, 0)],
    'inside': [(TB - .05, 0), (TB, 1.1), (TB + .5, .35), (TB + 1.2, 0)],
    'col_h': [(TB - .03, 0), (TB + .1, .80), (TB + .6, .55), (TB + 1.4, .14), (TB + 2.0, 0)],
    'col_i': [(TB - .03, 0), (TB, 1), (TB + 1.4, .8), (TB + 2.0, 0)],
    'grow': [(TB, .22), (TB + .9, 1)],
    'open': [(TB + .05, 0), (TB + .7, 1), (TS + 1.15, 1), (TE - .12, .2)],
    'flap': [(0, 30), (TS - .15, 34), (TS + .05, 10), (TS + .95, 10), (TS + 1.15, 32), (TE - .2, 10)],
    'dihedral': [(0, 6), (TS - .1, 6), (TS + .12, 36), (TS + .95, 36), (TS + 1.15, 4)],
    'head_up': [(TS, 0), (TS + .15, .55), (TS + .9, .55), (TS + 1.05, 0)],
    'beak': [(TS, 0), (TS + .12, .5), (TS + .9, .5), (TS + 1.0, 0)],
    'heat': [(0, 3.0), (TS, 3.0), (TS + .12, 4.6), (TS + .9, 4.0), (TE, 5.0)],
    'ring_r': [(0, .18), (TF, .18), (TF + .25, .42), (TF + 1.2, .56)],
    'ring_h': [(TF - .02, 0), (TF + .22, .95), (TF + .65, .72), (TF + 1.3, .14), (TF + 1.8, 0)],
    'ring_i': [(TF - .02, 0), (TF + .05, 1), (TF + 1.4, .9), (TF + 1.9, 0)],
    'wave_r': [(TF - .02, -.6), (TF, .3), (TF + .5, 1.4), (TF + 1.0, 3.0), (TF + 1.6, 5.0)],
    'wave_a': [(TF - .02, 0), (TF + .08, .9), (TF + 1.1, .7), (TF + 1.7, 0)],
    'warm_a': [(TB - .05, 0), (TB + .1, .9), (TB + 1.6, .2), (TF, .3), (TF + .3, 1.1), (TF + 1.6, 0)],
    'form_r': [(TE - .52, -.05), (TE - .50, 0), (TE - .08, .47)],
    'sweep_r': [(TE + .2, -.05), (TE + .22, 0), (TE + .85, .46)],
    'band': [(TE + .2, 0), (TE + .24, 6), (TE + .85, 3), (TE + 1.0, 0)],
    'glow': [(TE, 0), (TE + .15, .8), (TE + .3, 1.8), (TE + 1.4, 1.0), (LENGTH, .6)],
    'flash_a': [(TB - .02, 0), (TB + .02, .45), (TB + .3, 0)],
    'flash_b': [(TE - .03, 0), (TE + .01, 1), (TE + .18, .4), (TE + .5, 0)],
    'l_col': [(TB - .03, 0), (TB + .02, 220), (TB + .4, 70), (TB + 1.4, 25), (TB + 2.0, 0)],
    'l_phx': [(TB, 0), (TB + .3, 20), (TS, 20), (TS + .15, 45), (TS + 1.0, 30), (TE, 25), (TE + .3, 0)],
    'l_flash': [(TE - .03, 0), (TE + .01, 160), (TE + .3, 20), (TE + .7, 0)],
    'l_ring': [(TF - .02, 0), (TF + .2, 260), (TF + .7, 160), (TF + 1.5, 20), (TF + 2.0, 0)],
    'l_face': [(TE, 0), (TE + .3, 6), (TE + 1.4, 3), (LENGTH, 2)],
    'shake_b': [(TB - .01, 0), (TB + .02, 1), (TB + .3, 0)],
    'shake_s': [(TS + .1, 0), (TS + .15, 1), (TS + .6, .3), (TS + .95, 0)],
    'shake_f': [(TF - .01, 0), (TF + .03, 1), (TF + .5, 0)],
}
SHOCKS = (TS + .14, TS + .34, TS + .54)
SPIN_FROM = TF + 1.6


def heart(t):
    return sum(a * math.exp(-((t - b) / .07) ** 2) for b, a in BEATS)


def wobble(t):
    """rocking of the egg after each heartbeat: angle (rad) and the axis it tips about"""
    ang, ax = 0., np.zeros(3)
    for k, (b, a) in enumerate(BEATS):
        if t > b:
            x = t - b
            w = a * math.radians(4 + 8 * a) * math.exp(-x / .16) * math.sin(2 * math.pi * x / .2)
            d = np.array([math.cos(1.9 * k + .4), math.sin(1.9 * k + .4), 0])
            ax += d * w
    n = np.linalg.norm(ax)
    return n, (ax / n if n > 1e-9 else np.array([1., 0, 0]))


def cues(t):
    c = {k: float(env(t, v)) for k, v in ENV.items()}
    hb = heart(t) * (t < TB)
    c['heart'] = hb
    c['vein'] = (.03 + 1.0 * hb + .15 * float(sstep(1.3, 2.9, t))) * (t < TB)
    c['l_egg'] = (6 + 40 * hb + 1.6 * c['crack_i']) * (t < TB + .05)
    c['glow'] *= .82 + .18 * math.sin(t * 5.2)
    c['l_face'] *= .8 + .2 * math.sin(t * 5.2)
    c['flash'] = max(c['flash_a'], c['flash_b'])
    for i, t0 in enumerate(SHOCKS):
        c['shock%d' % i] = float(np.clip((t - t0) / .5, 0, 1)) if t >= t0 else 0.
    t6 = SPIN_FROM
    c['yaw'] = YAW + math.radians(1.6) * math.sin(t * 1.3) + (math.radians(16) * max(0., t - t6) ** 2 / 2 if t < t6 + 1 else math.radians(16) * (.5 + (t - t6 - 1)))
    sh = c['shake_b'] * .008 + c['shake_s'] * .010 + c['shake_f'] * .008 + .004 * hb
    c['shake'] = sh * np.array([math.sin(t * 61), math.sin(t * 73 + 1), math.sin(t * 67 + 2)])
    return c


EGG_MID = EGG + np.array([0, 0, EGG_H * .5])
# camera: eye, target, and how much the target follows the phoenix
CAMK = [(0, (-.08, -1.02, .27, -.27, -.40, .14, 0)), (2.85, (-.14, -.90, .23, -.27, -.40, .15, 0)),
        (3.05, (-.02, -1.32, .42, -.26, -.40, .32, .2)), (3.40, (.0, -1.42, .56, -.22, -.38, .56, .5)), (4.05, (.18, -1.50, .70, -.05, -.40, .85, .85)), (4.75, (.13, -1.52, 1.00, .02, -.72, 1.12, .35)),
        (TS + 1.0, (.06, -1.26, 1.06, .02, -.76, 1.16, .3)), (TS + 1.3, (.42, -1.58, .98, -.02, -.40, 1.05, .45)), (TE + .05, (.50, -1.46, .74, 0, -.05, .64, 0)),
        (TF + .8, (.58, -1.62, .82, 0, 0, .66, 0)), (TF + 2.0, (.52, -1.38, .63, 0, 0, .56, 0)), (LENGTH, (.52, -1.36, .62, 0, 0, .555, 0))]
CAM = pchip(CAMK)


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
        if isinstance(x, (int, float, tuple)):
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


def light(name, typ, color, size=.1):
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
    rxy = g.new('ShaderNodeVectorMath', operation='LENGTH')
    g.l.new(g.comb(pos[0], pos[1], 0.), rxy.inputs[0])
    s = g.math('ADD', rxy.outputs[1], pos[2])
    d = g.math('SUBTRACT', s, g.value('WaveR', -1))
    front = g.math('EXPONENT', g.math('MULTIPLY', g.math('POWER', g.math('DIVIDE', g.math('MAXIMUM', d, 0.), .14), 2.), -1.))
    back = g.math('EXPONENT', g.math('DIVIDE', g.math('MINIMUM', d, 0.), .55))
    wave = g.math('MULTIPLY', g.math('MULTIPLY', front, back), g.value('WaveA', 0))
    # glow of the lines next to the fire: around the egg before the burst, around the paddle after
    fx, fy = g.value('FireX', 0), g.value('FireY', 0)
    dist = g.new('ShaderNodeVectorMath', operation='LENGTH')
    g.l.new(g.comb(g.math('SUBTRACT', pos[0], fx), g.math('SUBTRACT', pos[1], fy), 0.), dist.inputs[0])
    dr = g.math('DIVIDE', g.math('SUBTRACT', dist.outputs[1], g.value('RingR', .3)), .30)
    warm = g.math('MULTIPLY', g.math('EXPONENT', g.math('MULTIPLY', g.math('POWER', dr, 2.), -1.)), g.value('WarmA', 0))
    warm = g.math('MULTIPLY', warm, g.math('ABSOLUTE', nrm[2]))
    heat = g.math('ADD', wave, warm)
    p.inputs['Emission Color'].default_value = (.10, .38, 1, 1)
    g.l.new(g.math('MULTIPLY', heat, g.math('MULTIPLY_ADD', grid, 9., .06)), p.inputs['Emission Strength'])
    return m


def flame_material(name, ramp, black=False):
    """wall of flame on a unit cylinder; black=True draws the dark smoky tongues that edge the blue fire"""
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
    heat = g.math('MULTIPLY', g.math('SUBTRACT', g.math('SUBTRACT', nz.outputs['Fac'], .22), g.math('MULTIPLY', z, .62)), 2.6)
    heat = g.math('MINIMUM', g.math('MAXIMUM', heat, 0.), 1.)
    mix = g.new('ShaderNodeMixShader')
    g.l.new(g.new('ShaderNodeBsdfTransparent').outputs[0], mix.inputs[1])
    if black:
        em = g.new('ShaderNodeEmission')
        em.inputs[0].default_value = (.004, .006, .02, 1)
        em.inputs[1].default_value = 1
        alpha = g.math('MULTIPLY', g.math('MULTIPLY', g.smooth(heat, .02, .30), I), g.smooth(z, .05, .25))
        alpha = g.math('MULTIPLY', alpha, .65)
    else:
        ramp_n = g.new('ShaderNodeValToRGB')
        cr = ramp_n.color_ramp
        cr.elements[0].position, cr.elements[0].color = ramp[0][0], (*ramp[0][1], 1)
        cr.elements[1].position, cr.elements[1].color = ramp[-1][0], (*ramp[-1][1], 1)
        for pos_, col in ramp[1:-1]:
            e = cr.elements.new(pos_)
            e.color = (*col, 1)
        g.l.new(heat, ramp_n.inputs[0])
        em = g.new('ShaderNodeEmission')
        g.l.new(ramp_n.outputs[0], em.inputs[0])
        g.l.new(g.math('MULTIPLY_ADD', heat, 2.8, .5), em.inputs[1])
        alpha = g.math('MULTIPLY', g.math('MULTIPLY', g.smooth(heat, .02, .22), I), g.smooth(z, 0., .06))
    g.l.new(alpha, mix.inputs[0])
    g.l.new(em.outputs[0], mix.inputs[2])
    g.l.new(mix.outputs[0], out.inputs[0])
    return m


def attr_emit_material(name, strength, soft=False):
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


def phoenix_material():
    """blue fire flowing along the feathers: white-cyan core, blue body, darkening to black at the feather edges and tips (ragged, burning)"""
    m = bpy.data.materials.new('PhoenixFire')
    m.surface_render_method = 'DITHERED'
    g = Nodes(m)
    g.n.remove(g.n['Principled BSDF'])
    tex = g.new('ShaderNodeTexImage')
    tex.image = bpy.data.images.load(ATLAS)
    tex.image.colorspace_settings.name = 'Non-Color'
    tex.interpolation = 'Linear'
    uvm = g.new('ShaderNodeUVMap', uv_map='UVMap')
    g.l.new(uvm.outputs[0], tex.inputs[0])
    at = g.new('ShaderNodeUVMap', uv_map='Attr')
    ax, ay, _ = g.sep(at.outputs[0])
    u, v, _ = g.sep(uvm.outputs[0])
    T = g.value('T', 0)
    nz = g.new('ShaderNodeTexNoise', noise_dimensions='3D')
    nz.inputs['Scale'].default_value = 1
    nz.inputs['Detail'].default_value = 3
    nz.inputs['Roughness'].default_value = .6
    g.l.new(g.comb(g.math('MULTIPLY_ADD', u, 16., g.math('MULTIPLY', T, -1.4)), g.math('MULTIPLY', v, 16.), g.math('MULTIPLY', T, .35)), nz.inputs['Vector'])
    n = g.smooth(nz.outputs['Fac'], .30, .72)
    rgb = g.new('ShaderNodeSeparateColor')
    g.l.new(tex.outputs['Color'], rgb.inputs[0])
    # across the feather: atlas v of the wing/body rows is .5..1, of the tail rows 0..5, so frac(2v) is 0..1 edge to edge
    across = g.math('MULTIPLY', g.math('ABSOLUTE', g.math('SUBTRACT', g.math('FRACT', g.math('MULTIPLY', v, 2.)), .5)), 2.)
    feather = g.math('MAXIMUM', g.math('LESS_THAN', u, .5), g.math('LESS_THAN', v, .5))       # wing and tail rows, not the body
    edge = g.math('MULTIPLY', g.smooth(across, .30, .82), feather)
    tip = g.smooth(ay, .5, 1.0)
    heat = g.math('MULTIPLY', rgb.outputs[0], g.math('MULTIPLY_ADD', n, .75, .35))
    heat = g.math('MULTIPLY', heat, g.math('MULTIPLY_ADD', edge, -.92, 1.))
    heat = g.math('MULTIPLY', heat, g.math('MULTIPLY_ADD', tip, -.85, 1.))
    heat = g.math('MINIMUM', heat, 1.)
    ramp = g.new('ShaderNodeValToRGB')
    cr = ramp.color_ramp
    cr.elements[0].position, cr.elements[0].color = 0, (0, 0, 0, 1)
    cr.elements[1].position, cr.elements[1].color = 1, (.80, .93, 1, 1)
    for pos_, col in ((.18, (.003, .008, .04, 1)), (.38, (.01, .08, .55, 1)), (.60, (.04, .30, 1, 1)), (.80, (.25, .65, 1, 1))):
        e = cr.elements.new(pos_)
        e.color = col
    g.l.new(heat, ramp.inputs[0])
    vc = g.new('ShaderNodeVertexColor', layer_name='Col')
    tint = g.new('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY')
    tint.inputs[0].default_value = .2
    g.l.new(ramp.outputs[0], tint.inputs[6])
    g.l.new(vc.outputs[0], tint.inputs[7])
    em = g.new('ShaderNodeEmission')
    g.l.new(tint.outputs[2], em.inputs[0])
    g.l.new(g.math('MULTIPLY', g.value('Heat', 3), g.math('MULTIPLY_ADD', heat, 1.1, .2)), em.inputs[1])
    gate = g.math('GREATER_THAN', tex.outputs['Alpha'], g.math('MULTIPLY_ADD', g.math('MULTIPLY', tip, n), .35, .5))
    mix = g.new('ShaderNodeMixShader')
    g.l.new(gate, mix.inputs[0])
    g.l.new(g.new('ShaderNodeBsdfTransparent').outputs[0], mix.inputs[1])
    g.l.new(em.outputs[0], mix.inputs[2])
    g.l.new(mix.outputs[0], g.n['Material Output'].inputs[0])
    return m


def egg_material():
    """lacquered blue-black shell, faint veins that beat, cracks that glow along the shard borders, a glowing inside"""
    m = bpy.data.materials.new('Egg')
    g = Nodes(m)
    p = g.n['Principled BSDF']
    p.inputs['Base Color'].default_value = (.006, .011, .035, 1)
    p.inputs['Metallic'].default_value = .25
    p.inputs['Roughness'].default_value = .28
    p.inputs['Coat Weight'].default_value = 1.0
    p.inputs['Coat Roughness'].default_value = .06
    tc = g.new('ShaderNodeTexCoord')
    nz = g.new('ShaderNodeTexNoise', noise_dimensions='3D')
    nz.inputs['Scale'].default_value = 30
    nz.inputs['Detail'].default_value = 3
    g.l.new(tc.outputs['Object'], nz.inputs['Vector'])
    vein = g.smooth(g.math('ABSOLUTE', g.math('SUBTRACT', nz.outputs['Fac'], .5)), .0, .010, 1., 0.)
    edge = g.new('ShaderNodeAttribute', attribute_name='edge').outputs['Fac']
    odist = g.new('ShaderNodeAttribute', attribute_name='odist').outputs['Fac']
    W, R = g.value('CrackW', 0), g.value('CrackR', 0)
    crack = g.smooth(edge, g.math('MULTIPLY', W, .45), W, 1., 0.)
    crack = g.math('MULTIPLY', crack, g.smooth(odist, R, g.math('SUBTRACT', R, .03), 0., 1.))
    rim = g.new('ShaderNodeLayerWeight')
    rim.inputs[0].default_value = .3
    glow = g.math('ADD', g.math('MULTIPLY', vein, g.value('Vein', .3)), g.math('MULTIPLY', crack, g.value('CrackI', 0)))
    glow = g.math('ADD', glow, g.math('MULTIPLY', g.math('POWER', rim.outputs['Facing'], 3.), .25))
    p.inputs['Emission Color'].default_value = (.15, .50, 1, 1)
    g.l.new(glow, p.inputs['Emission Strength'])
    # inside of the shell (back faces): lit by the fire
    inside = g.new('ShaderNodeEmission')
    inside.inputs[0].default_value = (.12, .40, 1, 1)
    g.l.new(g.value('Inside', 0), inside.inputs[1])
    geo = g.new('ShaderNodeNewGeometry')
    mix = g.new('ShaderNodeMixShader')
    g.l.new(geo.outputs['Backfacing'], mix.inputs[0])
    g.l.new(p.outputs[0], mix.inputs[1])
    g.l.new(inside.outputs[0], mix.inputs[2])
    g.l.new(mix.outputs[0], g.n['Material Output'].inputs[0])
    return m


def paddle_sweep(mat, root):
    """the reveal on the face: a hot band runs out from the centre, then the painted phoenix's blue fire keeps glowing"""
    g = Nodes(mat)
    p = next(n for n in g.n if n.type == 'BSDF_PRINCIPLED')
    sock = p.inputs['Emission Strength']
    old = sock.links[0].from_socket if sock.links else None
    ec = p.inputs['Emission Color']
    src = None
    if ec.links:
        src = ec.links[0].from_socket
        tint = g.new('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY')
        tint.inputs[0].default_value = 1.
        g.l.new(src, tint.inputs[6])
        tint.inputs[7].default_value = (.35, .65, 1, 1)
        g.l.new(tint.outputs[2], ec)
    tc = g.new('ShaderNodeTexCoord', object=root)
    x, y, z = g.sep(tc.outputs['Object'])
    ln = g.new('ShaderNodeVectorMath', operation='LENGTH')
    g.l.new(g.comb(x, 0., g.math('SUBTRACT', z, FACE_C)), ln.inputs[0])
    r = ln.outputs[1]
    R = g.value('SweepR', -1)
    band = g.math('EXPONENT', g.math('MULTIPLY', g.math('POWER', g.math('DIVIDE', g.math('SUBTRACT', r, R), .03), 2.), -1.))
    band = g.math('MULTIPLY', band, g.value('Band', 0))
    inside = g.math('MULTIPLY', g.smooth(r, R, g.math('ADD', R, -.04), 0., 1.), g.value('Glow', 0))
    total = g.math('ADD', band, inside)
    if src is not None:
        rgb = g.new('ShaderNodeSeparateColor')
        g.l.new(src, rgb.inputs[0])
        total = g.math('MULTIPLY', total, g.smooth(rgb.outputs[2], .04, .35, .15, 1.))
    if old:
        total = g.math('ADD', total, old)
    g.l.new(total, sock)
    # forming out of blue fire: visible inside a ragged radius that grows from the face centre, a burning edge on the front
    mat.surface_render_method = 'DITHERED'
    nz = g.new('ShaderNodeTexNoise', noise_dimensions='3D')
    nz.inputs['Scale'].default_value = 34
    nz.inputs['Detail'].default_value = 3
    g.l.new(tc.outputs['Object'], nz.inputs['Vector'])
    rn = g.math('MULTIPLY_ADD', g.math('SUBTRACT', nz.outputs['Fac'], .5), .09, r)
    F = g.value('FormR', 1)
    g.l.new(g.smooth(rn, F, g.math('SUBTRACT', F, .004), 0., 1.), p.inputs['Alpha'])
    edge = g.math('EXPONENT', g.math('MULTIPLY', g.math('POWER', g.math('DIVIDE', g.math('SUBTRACT', rn, F), .016), 2.), -1.))
    fire = g.new('ShaderNodeEmission')
    fire.inputs[0].default_value = (.35, .70, 1, 1)
    g.l.new(g.math('MULTIPLY', edge, g.value('FormEdge', 0)), fire.inputs[1])
    add = g.new('ShaderNodeAddShader')
    g.l.new(p.outputs[0], add.inputs[0])
    g.l.new(fire.outputs[0], add.inputs[1])
    g.l.new(add.outputs[0], g.n['Material Output'].inputs[0])


# ---- build --------------------------------------------------------------------------------------------------------------
def phoenix_source():
    src = open(PHOENIX_SRC, encoding='utf-8').read()
    src = src[:src.rindex("{'textures'")]
    saved = sys.argv
    sys.argv = ['blender', '--', os.path.join(WORK, 'phoenix_tmp'), 'none']
    ns = {'__name__': 'phoenix_src', '__file__': PHOENIX_SRC}
    exec(compile(src, PHOENIX_SRC, 'exec'), ns)
    sys.argv = saved
    return ns


def load_phoenix(ns):
    B = ns['phoenix']()
    v = np.asarray(B.v, float)
    me = bpy.data.meshes.new('BluePhoenix')
    me.from_pydata(v.tolist(), [], B.f)
    loops = np.array([i for f in B.f for i in f])
    uv0 = me.uv_layers.new(name='UVMap')
    uv0.data.foreach_set('uv', np.asarray(B.uv, np.float32)[loops].reshape(-1))
    uv1 = me.uv_layers.new(name='Attr')
    uv1.data.foreach_set('uv', np.asarray(B.attr, np.float32)[loops].reshape(-1))
    c = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    c.data.foreach_set('color', np.asarray(B.col, np.float32).reshape(-1))
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    me.update()
    m = phoenix_material()
    me.materials.append(m)
    o = link(bpy.data.objects.new('BluePhoenix', me))
    return o, v, np.asarray(B.attr, float), m


def build_egg():
    """egg mesh split into shards (Voronoi cells on the shell); per vertex: shard id, distance to the nearest shard border, distance from
    the first crack"""
    rings, segs = 96, 128
    u = np.linspace(0, 1, rings + 1)
    zz = EGG_H * (1 - np.cos(np.pi * u)) / 2
    zn = 2 * zz / EGG_H - 1
    rr = EGG_R * np.sqrt(np.clip(1 - zn * zn, 0, 1)) * (1 - .14 * zn)
    th = np.linspace(0, 2 * np.pi, segs, endpoint=False)
    V = np.array([(rr[i] * math.cos(a), rr[i] * math.sin(a), zz[i]) for i in range(rings + 1) for a in th])
    F = [(i * segs + j, i * segs + (j + 1) % segs, (i + 1) * segs + (j + 1) % segs, (i + 1) * segs + j) for i in range(rings) for j in range(segs)]
    F = np.array(F)
    # seeds: smaller shards near the top, where the phoenix breaks out
    n_seed = 34
    su = np.concatenate([rng.uniform(.05, .65, 16), rng.uniform(.6, .97, 18)])
    sa = rng.uniform(0, 2 * np.pi, n_seed)
    si = np.clip((su * rings).astype(int), 0, rings)
    seeds = np.array([(rr[i] * math.cos(a), rr[i] * math.sin(a), zz[i]) for i, a in zip(si, sa)])
    d = np.linalg.norm(V[:, None] - seeds[None], axis=2)
    srt = np.sort(d, axis=1)
    edge = srt[:, 1] - srt[:, 0]
    fc = V[F].mean(1)
    shard = np.argmin(np.linalg.norm(fc[:, None] - seeds[None], axis=2), axis=1)
    # the first crack: on the side that faces the camera, two thirds up
    cam_dir = np.array([.6, -1, 0]) / np.linalg.norm([.6, -1, 0])
    i0 = int(.66 * rings)
    origin = np.array([rr[i0] * cam_dir[0], rr[i0] * cam_dir[1], zz[i0]])
    odist = np.linalg.norm(V - origin, axis=1)
    # split: every shard owns its own copy of its vertices
    keys = {}
    NV, NF, S, E, O = [], [], [], [], []
    for f, s in zip(F, shard):
        q = []
        for vi in f:
            k = (vi, s)
            if k not in keys:
                keys[k] = len(NV)
                NV.append(V[vi])
                S.append(s)
                E.append(edge[vi])
                O.append(odist[vi])
            q.append(keys[k])
        NF.append(q)
    NV = np.array(NV)
    me = bpy.data.meshes.new('Egg')
    me.from_pydata(NV.tolist(), [], NF)
    for name, vals in (('edge', E), ('odist', O)):
        a = me.attributes.new(name, 'FLOAT', 'POINT')
        a.data.foreach_set('value', np.asarray(vals, np.float32))
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    me.update()
    me.materials.append(egg_material())
    o = link(bpy.data.objects.new('Egg', me))
    S = np.array(S)
    cent = np.array([NV[S == k].mean(0) for k in range(n_seed)])
    return o, NV, S, cent


def build(percent):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 1920, 1080, percent
    sc.render.fps = FPS
    sc.eevee.taa_render_samples = int(os.environ.get('PHX_SAMPLES', '24'))
    sc.eevee.use_shadows = True
    sc.eevee.shadow_pool_size = '1024'
    sc.eevee.use_raytracing = False
    sc.view_settings.view_transform = 'Khronos PBR Neutral'
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGB'
    w = bpy.data.worlds.new('World')
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1)
    S = {'scene': sc, 'world': w}

    rm = room_material()
    h = HALF
    mesh_obj('Floor', [(-h, -h, 0), (h, -h, 0), (h, h, 0), (-h, h, 0)], [(0, 1, 2, 3)], rm)
    for name, quad in (('WallBack', [(-h, h, 0), (h, h, 0), (h, h, WALL), (-h, h, WALL)]), ('WallLeft', [(-h, -h, 0), (-h, h, 0), (-h, h, WALL), (-h, -h, WALL)]),
                       ('WallRight', [(h, h, 0), (h, -h, 0), (h, -h, WALL), (h, h, WALL)]), ('WallFront', [(h, -h, 0), (-h, -h, 0), (-h, -h, WALL), (h, -h, WALL)])):
        mesh_obj(name, quad, [(0, 1, 2, 3)], rm)
    S['room'] = rm

    with bpy.data.libraries.load(PADDLE, link=False) as (src, dst):
        dst.objects = list(src.objects)
    names = {'face_base': 'T_BluePhoenix_Face_BaseColor', 'face_normal': 'T_BluePhoenix_Face_Normal', 'face_mask': 'T_BluePhoenix_Face_Mask',
             'grip_base': 'T_BluePhoenix_Grip_BaseColor', 'grip_normal': 'T_BluePhoenix_Grip_Normal', 'grip_mask': 'T_BluePhoenix_Grip_Mask'}
    for img in bpy.data.images:
        if img.name in names:
            img.filepath = os.path.join(TEXDIR, names[img.name] + '.png')
            img.reload()
    root = None
    for o in dst.objects:
        link(o)
        o.select_set(False)
        if o.type == 'EMPTY':
            root = o
    root.location = (0, 0, Z0)
    S['root'] = root
    S['paddle_objs'] = [o for o in dst.objects if o.type == 'MESH']
    S['paddle_mats'] = [m for m in bpy.data.materials if m.name.startswith('BluePhoenix_')]
    for m in S['paddle_mats']:
        paddle_sweep(m, root)

    ns = phoenix_source()
    S['phx'], S['pv'], S['pattr'], S['pmat'] = load_phoenix(ns)
    S['wingtail'] = np.where((S['pattr'][:, 0] > .5) | (S['pv'][:, 0] > .6))[0]       # outer wing feathers and the tail
    S['egg'], S['egg_v'], S['egg_s'], S['egg_c'] = build_egg()
    S['egg'].location = tuple(EGG)
    # shards: outward speed, spin
    n = len(S['egg_c'])
    out = S['egg_c'] - np.array([0, 0, EGG_H * .45])
    out /= np.linalg.norm(out, axis=1, keepdims=True)
    S['shard_v'] = out * rng.uniform(.9, 2.0, (n, 1)) + np.array([0, 0, 1.]) * rng.uniform(.6, 1.6, (n, 1))
    S['shard_w'] = rng.normal(size=(n, 3)) * 9
    S['shard_stay'] = S['egg_c'][:, 2] < .075                 # the bottom of the shell stays, then burns away

    seg = 96
    cv = [(math.cos(2 * math.pi * i / seg), math.sin(2 * math.pi * i / seg), z) for z in (0, 1) for i in range(seg)]
    cf = [(i, (i + 1) % seg, seg + (i + 1) % seg, seg + i) for i in range(seg)]
    cone = [(x * (1 - .7 * z), y * (1 - .7 * z), z) for x, y, z in cv]
    S['ring'] = [mesh_obj('FireRing%d' % i, cv, cf, flame_material('Flame%d' % i, BLUE_FIRE)) for i in range(2)]
    S['ring_black'] = mesh_obj('FireRingBlack', cv, cf, flame_material('FlameBlack', None, black=True))
    S['column'] = mesh_obj('FireColumn', cone, cf, flame_material('FlameColumn', BLUE_FIRE))
    S['column_black'] = mesh_obj('FireColumnBlack', cone, cf, flame_material('FlameColumnBlack', None, black=True))
    for o in (S['column'], S['column_black']):
        o.location = (EGG[0], EGG[1], 0)

    S['embers'] = link(bpy.data.objects.new('Embers', bpy.data.meshes.new('Embers')))
    S['embers'].data.materials.append(attr_emit_material('Ember', 4.))
    S['puffs'] = link(bpy.data.objects.new('Puffs', bpy.data.meshes.new('Puffs')))
    S['puffs'].data.materials.append(attr_emit_material('Puff', 1.6, soft=True))
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1)
    S['ico_v'] = np.array([v.co[:] for v in bm.verts])
    S['ico_f'] = np.array([[v.index for v in f.verts] for f in bm.faces])
    bm.free()

    quad = [(-1, -1, 0), (1, -1, 0), (1, 1, 0), (-1, 1, 0)]
    S['shock'] = [mesh_obj('Shock%d' % i, quad, [(0, 1, 2, 3)], glow_material('Shock%d' % i, (.30, .62, 1, 1), ring=True)) for i in range(3)]
    S['flash'] = mesh_obj('Flash', quad, [(0, 1, 2, 3)], glow_material('Flash', (.65, .85, 1, 1)))
    S['streak'] = mesh_obj('Streak', quad, [(0, 1, 2, 3)], glow_material('Streak', (.35, .65, 1, 1)))
    for o in [S['embers'], S['puffs'], S['column'], S['column_black'], S['ring_black'], S['flash'], S['streak']] + S['ring'] + S['shock']:
        o.visible_shadow = False

    S['sky'] = light('Sky', 'AREA', (1, .98, .95), 4.0)
    S['sky'].data.shape = 'SQUARE'
    S['sky'].location = (0, 0, WALL - .05)
    aim(S['sky'], (0, 0, 0))
    S['key'] = light('Key', 'SPOT', (.95, .97, 1), .35)
    S['key'].data.spot_size, S['key'].data.spot_blend = math.radians(30), .7
    S['key'].location = (-1.0, -1.5, 1.5)
    aim(S['key'], (-.1, -.2, .45))
    S['rim'] = light('Rim', 'SPOT', (.8, .9, 1), .25)
    S['rim'].data.spot_size, S['rim'].data.spot_blend = math.radians(24), .7
    S['rim'].location = (.7, 1.2, 1.2)
    aim(S['rim'], (0, 0, .55))
    S['l_egg'] = light('EggLight', 'POINT', (.25, .55, 1), .12)
    S['l_col'] = light('FireLight', 'POINT', (.20, .48, 1), .25)
    S['l_col'].location = (EGG[0] + .05, EGG[1] - .12, .35)
    S['l_phx'] = light('PhoenixLight', 'POINT', (.25, .55, 1), .25)
    S['l_flash'] = light('FlashLight', 'POINT', (.55, .80, 1), .15)
    S['l_ring'] = light('RingLight', 'POINT', (.20, .48, 1), .45)
    S['l_ring'].location = (0, -.25, .45)
    S['l_face'] = light('FaceLight', 'POINT', (.20, .50, 1), .2)
    for k in ('l_flash', 'l_face'):
        S[k].data.use_shadow = False

    cam = bpy.data.cameras.new('Camera')
    cam.lens, cam.sensor_width, cam.clip_start = 40, 36, .02
    cam.dof.use_dof = True
    cam.dof.aperture_fstop = 4.0
    S['cam'] = link(bpy.data.objects.new('Camera', cam))
    sc.camera = S['cam']

    comp = bpy.data.node_groups.new('Comp', 'CompositorNodeTree')
    comp.interface.new_socket('Image', in_out='OUTPUT', socket_type='NodeSocketColor')
    rl = comp.nodes.new('CompositorNodeRLayers')
    gl = comp.nodes.new('CompositorNodeGlare')
    gl.inputs['Type'].default_value = 'Bloom'
    gl.inputs['Quality'].default_value = 'High'
    gl.inputs['Threshold'].default_value = 1.4
    gl.inputs['Strength'].default_value = .4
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
        up = np.where(k == 1, -3.2, np.where(k >= 2, .7, 1.2))
        drag = np.where(k == 1, 1.0, np.where(k >= 2, 2.8, 1.7))[:, None]
        turb = np.stack([np.sin(3.1 * P[:, 2] + 2.3 * t + s), np.cos(2.7 * P[:, 0] + 1.9 * t + 1.3 * s), .3 * np.sin(2.2 * P[:, 1] + 1.7 * t + .7 * s)], 1)
        turb *= np.where(k == 1, 0., 1.5)[:, None]
        acc = turb.copy()
        acc[:, 2] += up
        self.v += (acc - drag * self.v) * dt
        self.p += self.v * dt
        low = self.p[:, 2] < .003
        self.p[low, 2] = .003
        self.v[low, 2] = np.abs(self.v[low, 2]) * .25


def rand_dirs(n):
    d = rng.normal(size=(n, 3))
    return d / np.linalg.norm(d, axis=1, keepdims=True)


def ember_colour(a):
    keys = np.array([0, .22, .55, .85, 1.])
    cols = np.array([[.75, .92, 1], [.25, .62, 1], [.06, .26, 1], [.02, .08, .5], [0, .01, .12]])
    return np.stack([np.interp(a, keys, cols[:, j]) for j in range(3)], 1)


def puff_colour(a):
    keys = np.array([0, .2, .45, .7, 1.])
    cols = np.array([[.6, .85, 1], [.12, .42, 1], [.03, .12, .55], [.008, .012, .04], [.003, .004, .01]])
    return np.stack([np.interp(a, keys, cols[:, j]) for j in range(3)], 1)


def draw_particles(F, S):
    k = F.kind
    a = F.age / F.life
    e = np.where(k < 2)[0]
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
    q = np.where(k >= 2)[0]
    V, Fc, C = [], [], []
    if len(q):
        r = F.size[q] * (.45 + 1.3 * np.sqrt(a[q]))
        iv, ifc = S['ico_v'], S['ico_f']
        V = (F.p[q][:, None] + iv[None] * r[:, None, None]).reshape(-1, 3)
        Fc = (ifc[None] + len(iv) * np.arange(len(q))[:, None, None]).reshape(-1, 3)
        black = (k[q] == 3)[:, None]
        col = np.where(black, np.array([.004, .008, .03]), puff_colour(np.clip(a[q] * 1.1, 0, 1)) * (1.6 - 1.2 * a[q])[:, None])
        alpha = (1 - a[q]) ** 1.3 * np.where(k[q] == 3, .6, .45)
        C = np.repeat(np.concatenate([col, alpha[:, None]], 1), len(iv), 0)
    set_mesh(S['puffs'].data, V, Fc, C)


# ---- per frame ----------------------------------------------------------------------------------------------------------
def egg_pose(S, t, c):
    """egg vertices for time t: rocking and beating before the burst, flying shards after"""
    V, Sd, cent = S['egg_v'], S['egg_s'], S['egg_c']
    if t < TB:
        ang, axis = wobble(t)
        pulse = 1 + .018 * c['heart']
        P = V * np.array([pulse, pulse, 1 + .012 * c['heart']])
        # tip about the bottom edge on the side it rocks to
        pivot = np.cross(np.array([0, 0, 1.]), axis) * EGG_R * .55 * np.sign(ang)
        K = np.array([[0, -axis[2], axis[1]], [axis[2], 0, -axis[0]], [-axis[1], axis[0], 0]])
        R = np.eye(3) + math.sin(ang) * K + (1 - math.cos(ang)) * K @ K
        P = (P - pivot) @ R.T + pivot
        return P, True
    tau = t - TB
    P = np.empty_like(V)
    for k in range(len(cent)):
        m = Sd == k
        if S['shard_stay'][k]:
            shrink = 1 - float(sstep(.7, 1.7, tau))
            P[m] = cent[k] + (V[m] - cent[k]) * shrink
            continue
        w = S['shard_w'][k] * tau
        th = np.linalg.norm(w)
        ax = w / th if th > 1e-9 else np.array([1., 0, 0])
        K = np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]])
        R = np.eye(3) + math.sin(th) * K + (1 - math.cos(th)) * K @ K
        pos = cent[k] + S['shard_v'][k] * tau + np.array([0, 0, -4.9]) * tau * tau
        pos[2] = max(pos[2], .01)
        shrink = 1 - float(sstep(.35, 1.05, tau))
        P[m] = pos + ((V[m] - cent[k]) @ R.T) * shrink
    return P, tau < 1.8


def phoenix_pose(S, t, c):
    v, attr = S['pv'], S['pattr']
    g = float(c['grow'])
    s, y, z = v[:, 0].copy(), v[:, 1].copy(), v[:, 2].copy()
    flap_w = attr[:, 0]
    # head thrown back and beak open for the scream (spine metres)
    hu = c['head_up']
    if hu:
        w = sstep(.17, .05, s) * hu
        ds, dz = s - .17, z - .02
        s, z = .17 + ds * np.cos(w) + dz * np.sin(w), .02 - ds * np.sin(w) + dz * np.cos(w)
    bk = c['beak']
    if bk:
        lower = (v[:, 0] < .02) & (np.abs(v[:, 1]) < .016) & (v[:, 2] < .016)
        w = -bk * lower
        ds, dz = s - .02, z - .02
        s, z = .02 + ds * np.cos(w) + dz * np.sin(w), .02 - ds * np.sin(w) + dz * np.cos(w)
    # wings: open out of the body, then beat; the outer feathers lag behind
    open_ = c['open']
    wing = flap_w > 0
    side = np.where(y < 0, -1., 1.)
    r = (np.abs(y) - .045) * (.22 + .78 * open_)
    beat = np.sin(t * 11.5 - (np.abs(y) - .045) * 2.6 + 1.2)
    ang = math.radians(c['dihedral']) + math.radians(c['flap']) * beat * (.55 + .45 * flap_w) * open_ + math.radians(-55) * (1 - open_)
    ry = r * np.cos(ang) - z * np.sin(ang)
    rz = r * np.sin(ang) + z * np.cos(ang)
    y = np.where(wing, side * (.045 + ry), y)
    z = np.where(wing, rz, z)
    tail = sstep(.34, .84, s)
    z = z + np.sin(t * 7.5 - s * 5.5) * .035 * tail
    y = y + np.sin(t * 4.1 - s * 3.2) * .03 * tail
    k = KP * g
    s, y, z = s * k, y * k, z * k
    lh = HEAD(t)
    anchor, body_end = .2 * k, .34 * k
    oA, fA, uA, sA = PATH.sample(lh - anchor)
    pA = oA + np.outer(anchor - s, fA) + np.outer(z, uA) + np.outer(y, sA)
    arc = lh - s
    oS, fS, uS, sS = PATH.sample(arc)
    pS = oS + uS * z[:, None] + sS * y[:, None]
    blend = sstep(body_end - .06 * k, body_end + .24 * k, s)[:, None]
    P = pA * (1 - blend) + pS * blend
    # the part that has entered the paddle folds into the face
    entry = np.asarray(PATH.marks['entry'])
    col = sstep(LE, LE - .07, arc)[:, None]
    P = entry + (P - entry) * col
    # inside the egg before it bursts
    visible = TB - .02 < t and lh < LE + BODY * g + .05
    return P, visible, lh


def apply(S, t, c, F):
    sc = S['scene']
    room = c['room']
    S['world'].node_tree.nodes['Background'].inputs[1].default_value = .30 * room
    S['sky'].data.energy = 230 * room
    S['key'].data.energy = 260 * (.25 + .75 * room)
    S['rim'].data.energy = 180 * (.35 + .65 * room)
    m = S['room']
    setv(m, 'WaveR', c['wave_r'])
    setv(m, 'WaveA', c['wave_a'])
    before = t < TF - .3
    setv(m, 'FireX', EGG[0] if before else 0)
    setv(m, 'FireY', EGG[1] if before else 0)
    setv(m, 'RingR', .16 + .5 * float(sstep(TB, TB + .8, t)) if before else c['ring_r'])
    setv(m, 'WarmA', c['warm_a'])

    # egg
    P, shown = egg_pose(S, t, c)
    me = S['egg'].data
    me.vertices.foreach_set('co', P.astype(np.float32).ravel())
    me.update()
    S['egg'].hide_render = not shown
    em = S['egg'].data.materials[0]
    setv(em, 'Vein', c['vein'])
    setv(em, 'CrackW', c['crack_w'])
    setv(em, 'CrackR', c['crack_r'])
    setv(em, 'CrackI', c['crack_i'])
    setv(em, 'Inside', c['inside'])
    S['l_egg'].location = tuple(EGG_MID)
    S['l_egg'].data.energy = c['l_egg']

    # fire at the egg and around the paddle (blue flames edged with black)
    for o, black in ((S['column'], False), (S['column_black'], True)):
        hgt = c['col_h'] * (1.12 if black else 1)
        r = .16 * (1.15 if black else 1)
        o.scale = (r, r, max(hgt, 1e-4))
        o.hide_render = hgt < 1e-3
        mm = o.data.materials[0]
        setv(mm, 'T', t * 1.6 + (3 if black else 0))
        setv(mm, 'I', c['col_i'])
        setv(mm, 'Rho', 1.1)
    for i, o in enumerate(S['ring'] + [S['ring_black']]):
        black = i == 2
        rr = c['ring_r'] * (1, .82, 1.1)[i]
        hh = c['ring_h'] * (1, .7, 1.15)[i]
        o.location = (0, -.02, 0)
        o.scale = (rr, rr, max(hh, 1e-4))
        o.hide_render = hh < 1e-3 or c['ring_i'] < .01
        mm = o.data.materials[0]
        setv(mm, 'T', t + 7 * i)
        setv(mm, 'I', c['ring_i'])
        setv(mm, 'Rho', max(1.2, rr * 7.5))

    # phoenix
    Pp, vis, lh = phoenix_pose(S, t, c)
    me = S['phx'].data
    me.vertices.foreach_set('co', Pp.astype(np.float32).ravel())
    me.update()
    S['phx'].hide_render = not vis
    setv(S['pmat'], 'Heat', c['heat'])
    setv(S['pmat'], 'T', t)
    if vis:
        o_, f_, u_, s_ = PATH.sample(lh - .3)
        S['l_phx'].location = tuple(np.asarray(o_) + np.asarray(u_) * .25)
    S['l_phx'].data.energy = c['l_phx'] if vis else 0
    S['l_col'].data.energy = c['l_col']
    S['l_ring'].data.energy = c['l_ring']

    # paddle
    S['root'].rotation_euler = (0, 0, c['yaw'])
    formed = c['form_r']
    for o in S['paddle_objs']:
        o.hide_render = formed <= 0
    for mm in S['paddle_mats']:
        setv(mm, 'FormR', formed if formed < .46 else 2.0)
        setv(mm, 'FormEdge', 30 * (formed < .46))
        setv(mm, 'SweepR', c['sweep_r'])
        setv(mm, 'Band', c['band'])
        setv(mm, 'Glow', c['glow'])
    nrm = Vector((math.sin(c['yaw']), -math.cos(c['yaw']), 0))
    e = Vector(PATH.marks['entry'])
    S['l_flash'].location = e + nrm * .5
    S['l_flash'].data.energy = c['l_flash']
    S['l_face'].location = Vector((0, 0, Z0 + FACE_C)) + nrm * .5
    S['l_face'].data.energy = c['l_face']

    # camera: keyed, the target leans toward the phoenix
    v = CAM(t)
    eye = np.asarray(v[:3]) + c['shake']
    tgt = np.asarray(v[3:6])
    fw = float(np.clip(v[6], 0, 1))
    if vis and fw > 0:
        o_, f_, u_, s_ = PATH.sample(lh - .12)
        tgt = tgt * (1 - fw) + np.asarray(o_) * fw
    tgt = tgt + c['shake'] * .6
    cam = S['cam']
    cam.location = tuple(eye)
    aim(cam, tuple(tgt))
    cam.data.dof.focus_distance = float(np.linalg.norm(tgt - eye))
    rot = cam.rotation_euler.copy()

    # scream: rings from the beak; flashes at the burst and at the face
    beak = Pp[np.argmin(S['pv'][:, 0])] if vis else None
    for i, o in enumerate(S['shock']):
        k = c['shock%d' % i]
        o.hide_render = not (0 < k < 1) or beak is None
        if not o.hide_render:
            neck = np.asarray(PATH.sample(lh - .1)[0])
            d = Vector(beak - neck).normalized()
            o.location = Vector(beak) + d * (.03 + .10 * k)
            o.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
            sz = .04 + (.34, .26, .20)[i] * (1 - (1 - k) ** 2.2)
            o.scale = (sz, sz, sz)
            setv(o.data.materials[0], 'A', (1 - k) ** 1.5 * (1., .75, .55)[i])
    fa, fb = c['flash_a'], c['flash_b']
    for o, size in ((S['flash'], (.30, .30)), (S['streak'], (1.0, .018))):
        f = max(fa, fb)
        o.hide_render = f < .01
        pos = Vector(tuple(EGG_MID)) + Vector((.05, -.12, .05)) if fa > fb else e + nrm * .03
        o.location = pos
        o.rotation_euler = rot
        o.scale = (size[0] * (.6 + .6 * f), size[1] * (.6 + .6 * f), 1)
        setv(o.data.materials[0], 'A', f)
    return Pp if vis else None, beak


def emit(F, t, c, S, Pp, beak):
    n = lambda rate: rng.poisson(rate)
    em = np.asarray(EGG_MID)
    if 2.2 < t < TB:                                           # light leaking from the cracks
        m = n(3 + 5 * c['heart'])
        a = rng.uniform(0, 2 * np.pi, m)
        hgt = rng.uniform(.08, .28, m)
        F.add(np.stack([EGG[0] + EGG_R * .9 * np.cos(a), EGG[1] + EGG_R * .9 * np.sin(a), hgt], 1), rand_dirs(m) * .12 + np.array([0, 0, .25]),
              .4 + .4 * rng.random(m), .0012 + .001 * rng.random(m), 0)
    if TB < t < TB + .16:                                      # the burst
        m = n(60)
        F.add(np.repeat(em[None], m, 0) + rand_dirs(m) * .05, rand_dirs(m) * 1.4 + np.array([0, 0, 1.6]) * rng.random((m, 1)), .5 + .8 * rng.random(m),
              .0018 + .002 * rng.random(m), 0)
        m = n(6)
        F.add(np.repeat(em[None], m, 0) + rand_dirs(m) * .04, rand_dirs(m) * .5 + np.array([0, 0, 1.0]), .6 + .5 * rng.random(m), .025 + .02 * rng.random(m), 2)
    if TB < t < TB + 1.5:                                      # the column of blue-black fire
        m = n(10 * c['col_i'])
        a = rng.uniform(0, 2 * np.pi, m)
        F.add(np.stack([EGG[0] + .1 * np.cos(a), EGG[1] + .1 * np.sin(a), np.full(m, .02)], 1), rand_dirs(m) * .15 + np.array([0, 0, 1.2]),
              .5 + .6 * rng.random(m), .0016 + .0016 * rng.random(m), 0)
        m = n(1.4 * c['col_i'])
        F.add(np.stack([EGG[0] + rng.normal(0, .04, m), EGG[1] + rng.normal(0, .04, m), np.full(m, .15)], 1), rand_dirs(m) * .2 + np.array([0, 0, .9]),
              .7 + .5 * rng.random(m), .022 + .015 * rng.random(m), 2)
    if Pp is not None:                                         # embers, blue fire and black smoke shed by the feathers
        idx = rng.integers(0, len(Pp), n(6))
        F.add(Pp[idx], rand_dirs(len(idx)) * .12 + np.array([0, 0, .15]), .45 + .6 * rng.random(len(idx)), .0014 + .0014 * rng.random(len(idx)), 0)
        wingtail = S['wingtail']
        idx = wingtail[rng.integers(0, len(wingtail), n(2.2))]
        F.add(Pp[idx], rand_dirs(len(idx)) * .08 + np.array([0, 0, .12]), .45 + .4 * rng.random(len(idx)), .012 + .010 * rng.random(len(idx)), 3)
        idx = wingtail[rng.integers(0, len(wingtail), n(.6))]
        F.add(Pp[idx], rand_dirs(len(idx)) * .08 + np.array([0, 0, .15]), .35 + .3 * rng.random(len(idx)), .010 + .008 * rng.random(len(idx)), 2)
        if beak is not None and TS + .12 < t < TS + .8:       # scream: blue fire from the beak
            neck = np.asarray(PATH.sample(HEAD(t) - .1)[0])
            d = beak - neck
            d = d / np.linalg.norm(d) + np.array([0, 0, .9])
            d /= np.linalg.norm(d)
            m = n(.5)
            F.add(np.repeat((beak + d * .02)[None], m, 0), d * (1.2 + .7 * rng.random(m))[:, None] + rand_dirs(m) * .3, .3 + .3 * rng.random(m), .016 + .012 * rng.random(m), 2)
            m = n(3)
            F.add(np.repeat(beak[None], m, 0), d * (1.8 + 1.4 * rng.random(m))[:, None] + rand_dirs(m) * .5, .4 + .5 * rng.random(m), .002 + .0015 * rng.random(m), 0)
    if TE - .02 < t < TE + .09:                                # sparks where the phoenix enters
        e = np.asarray(PATH.marks['entry'])
        nrm = np.array([math.sin(YAW), -math.cos(YAW), 0])
        side = np.array([math.cos(YAW), math.sin(YAW), 0])
        m = n(70)
        a = rng.random(m) * 2 * np.pi
        dirs = side * np.cos(a)[:, None] + np.array([0, 0, 1.]) * np.sin(a)[:, None] + nrm * (.2 + .6 * rng.random(m))[:, None]
        F.add(np.repeat((e + nrm * .015)[None], m, 0), dirs * (1.4 + 2.2 * rng.random(m))[:, None], .3 + .5 * rng.random(m), .0012 + .001 * rng.random(m), 1)
    if TF < t < TF + 1.6:                                      # the big ring of fire around the paddle
        m = n(30 * c['ring_i'])
        a = rng.uniform(0, 2 * np.pi, m)
        r = c['ring_r'] * (.9 + .15 * rng.random(m))
        F.add(np.stack([r * np.cos(a), r * np.sin(a) - .02, np.full(m, .02)], 1), rand_dirs(m) * .15 + np.array([0, 0, 1.0]) * (.6 + .8 * rng.random((m, 1))),
              .6 + .8 * rng.random(m), .002 + .002 * rng.random(m), 0)
        m = n(1.4 * c['ring_i'])
        a = rng.uniform(0, 2 * np.pi, m)
        F.add(np.stack([c['ring_r'] * np.cos(a), c['ring_r'] * np.sin(a) - .02, np.full(m, .25)], 1), rand_dirs(m) * .2 + np.array([0, 0, .8]),
              .8 + .6 * rng.random(m), .022 + .016 * rng.random(m), 2)
    if t > TE + .1:                                            # the paddle smoulders
        m = n(1.6)
        yaw = c['yaw']
        side = np.array([math.cos(yaw), math.sin(yaw), 0])
        nrm = np.array([math.sin(yaw), -math.cos(yaw), 0])
        P = side * rng.uniform(-.08, .08, m)[:, None] + np.array([0, 0, Z0 + FACE_C]) + np.array([0, 0, 1.]) * rng.uniform(-.1, .1, m)[:, None] + nrm * .012
        F.add(P, rand_dirs(m) * .05 + np.array([0, 0, .15]), .9 + .8 * rng.random(m), .0012 + .001 * rng.random(m), 0)


def gpu_temp():
    import subprocess
    try:
        return int(subprocess.run(['nvidia-smi', '--query-gpu=temperature.gpu', '--format=csv,noheader'], capture_output=True, text=True, timeout=10).stdout.strip())
    except Exception:
        return 0


def cool_down():
    """the laptop GPU drops to 255 MHz at 88 C: rest while it is hot instead"""
    import time
    if gpu_temp() < 84:
        return
    t0 = time.time()
    while gpu_temp() > 74 and time.time() - t0 < 120:
        time.sleep(3)
    print('COOLED %.0fs' % (time.time() - t0), flush=True)


def run(frames, outdir, percent):
    S = build(percent)
    os.makedirs(outdir, exist_ok=True)
    F = Particles()
    dt = 1 / FPS
    want = sorted(set(frames))
    import time
    Pp, beak = None, None
    for f in range(want[-1] + 1):
        t = f / FPS
        c = cues(t)
        if f in want:
            draw_particles(F, S)
            Pp, beak = apply(S, t, c, F)
            S['scene'].render.filepath = os.path.join(outdir, 'f_%04d.png' % f)
            t0 = time.time()
            bpy.ops.render.render(write_still=True)
            print('FRAME %d t=%.2f %.1fs particles %d' % (f, t, time.time() - t0, len(F.age)), flush=True)
            if f % 4 == 0 and os.environ.get('PHX_COOL'):
                cool_down()
        else:
            Pp, vis, lh = phoenix_pose(S, t, c)
            Pp = Pp if vis else None
            beak = Pp[np.argmin(S['pv'][:, 0])] if Pp is not None else None
        emit(F, t, c, S, Pp, beak)
        F.step(dt, t)


if MODE == 'still':
    run([int(x) for x in ARGS[2].split(',')], os.path.join(WORK, 'stills'), int(ARGS[3]) if len(ARGS) > 3 else 50)
elif MODE == 'frames':
    run(list(range(int(ARGS[2]), int(ARGS[3]) + 1)), os.path.join(WORK, 'frames'), int(ARGS[4]) if len(ARGS) > 4 else 100)
elif MODE == 'bake':
    # Game data: Unity coordinates of the reveal root = Blender metres with y and z swapped (origin on the floor under the paddle).
    import json
    out = ARGS[2]
    os.makedirs(out, exist_ok=True)
    U = lambda v: [round(float(v[0]), 5), round(float(v[2]), 5), round(float(v[1]), 5)]
    flat = lambda rows: [round(float(x), 5) for r in rows for x in r]
    step = .01
    Ls = np.arange(0, PATH.length, step)
    P, T, D, B = PATH.sample(Ls)
    nz = lambda a: a / np.linalg.norm(a, axis=1, keepdims=True)
    T, D, B = nz(T), nz(D), nz(B)
    hx, hy, hm = HEAD.keys
    cam_t, cam_v = [], []
    for f in range(int(LENGTH * 30) + 1):
        t = f / 30
        v = CAM(t)
        eye, tgt, fw = np.asarray(v[:3]), np.asarray(v[3:6]), float(np.clip(v[6], 0, 1))
        c = cues(t)
        lh = HEAD(t)
        vis = TB - .02 < t and lh < LE + BODY * float(c['grow']) + .05
        if vis and fw > 0:
            tgt = tgt * (1 - fw) + np.asarray(PATH.sample(lh - .12)[0]) * fw
        cam_t.append(t)
        cam_v.append(U(eye) + U(tgt))
    data = {
        'skinId': 'paddle.bluephoenix', 'length': LENGTH, 'k': KP, 'z0': Z0, 'faceC': FACE_C, 'yaw': YAW, 'body': BODY, 'lf': LEGG, 'le': LE,
        'tr': TS, 'te': TE, 'tm': TE, 'tb': TB, 'tf': TF, 'shocks': list(SHOCKS), 'spinFrom': SPIN_FROM, 'step': step,
        'floor': U(EGG), 'entry': U(PATH.marks['entry']), 'eggH': EGG_H, 'eggR': EGG_R, 'beats': [x for b in BEATS for x in b],
        'pathP': flat(U(x) for x in P), 'pathT': flat(U(x) for x in T), 'pathD': flat(U(x) for x in D), 'pathB': flat(U(x) for x in B),
        'headT': hx.tolist(), 'headV': hy[:, 0].tolist(), 'headM': hm[:, 0].tolist(),
        'cameraT': cam_t, 'cameraV': flat(cam_v), 'cameraM': [],
        'channels': [{'name': k, 't': [float(a) for a, _ in v], 'v': [float(b) for _, b in v]} for k, v in ENV.items()],
    }
    json.dump(data, open(os.path.join(out, 'bluephoenix_reveal.json'), 'w'), separators=(',', ':'))
    print('BAKED path', len(P), 'samples, env', len(ENV), 'channels, camera', len(cam_t))
elif MODE == 'path':
    print('PATH length %.2f body %.2f' % (PATH.length, BODY), {k: round(v, 2) for k, v in PATH.knot.items()})
    for t in np.arange(2.5, 7.2, .25):
        print('t %.2f L %.2f' % (t, HEAD(t)))
