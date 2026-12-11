"""Sakura paddle - in-match ball effect, design demo (Blender 5.1, script only).

    blender --background --factory-startup --python ball_demo.py -- <work> still 40,70,110 [percent]
    blender --background --factory-startup --python ball_demo.py -- <work> frames 0 179 [percent]

A hit with the Sakura paddle: a soft pink flash and a puff of petals at the contact; the ball flies trailing a ribbon of pink
light and sheds cherry petals that flutter, spin and drift down behind it. The ball carries a pink light that warms the court.
World: metres, z up, the court floor at z = 0.
"""
import math, os, sys
import bpy
import numpy as np
from mathutils import Vector, Euler, Matrix

ARGS = sys.argv[sys.argv.index('--') + 1:]
WORK, MODE = os.path.abspath(ARGS[0]), ARGS[1]
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, '..', '..', '..'))
PADDLE = os.path.join(REPO, 'ArtSource', 'Paddles', 'Sakura', 'SakuraPaddle.blend')
MAPS = os.environ.get('SK_MAPS', os.path.join(REPO, 'BlenderWork', 'sakura', 'maps'))
FPS = 60
LENGTH = 3.0
T_HIT = .62
G = np.array([0, 0, -9.81 * .62])                    # a little floaty, as the game's ball reads on screen
P_HIT = np.array([-1.45, .15, .95])
V_HIT = np.array([5.2, 1.0, 3.5])
BALL_R = .037
rng = np.random.default_rng(3)


def sstep(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def ball_pos(t):
    if t < T_HIT:                                       # tossed in from the right, slowly
        u = t - T_HIT
        return P_HIT + np.array([-1.4, .3, .4]) * u + .5 * np.array([0, 0, -3.0]) * u * u
    u = t - T_HIT
    return P_HIT + V_HIT * u + .5 * G * u * u


def ball_vel(t):
    if t < T_HIT:
        return np.array([-1.4, .3, .4]) + np.array([0, 0, -3.0]) * (t - T_HIT)
    return V_HIT + G * (t - T_HIT)


# ---- scene helpers -------------------------------------------------------------------------------------------------------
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


class Nodes:
    def __init__(self, m):
        m.use_nodes = True
        self.t = m.node_tree
        self.n = self.t.nodes
        self.l = self.t.links

    def new(self, kind, **kw):
        node = self.n.new(kind)
        for k, v in kw.items():
            setattr(node, k, v)
        return node

    def math(self, op, a, b=None):
        node = self.new('ShaderNodeMath', operation=op)
        for i, x in enumerate((a, b)):
            if x is None:
                continue
            if isinstance(x, (int, float)):
                node.inputs[i].default_value = x
            else:
                self.l.new(x, node.inputs[i])
        return node.outputs[0]


def court_material():
    """night court: blue playing surface, white lines, a soft sheen for the pink light to glance off"""
    m = bpy.data.materials.new('Court')
    g = Nodes(m)
    p = g.n['Principled BSDF']
    tc = g.new('ShaderNodeTexCoord')
    sep = g.new('ShaderNodeSeparateXYZ')
    g.l.new(tc.outputs['Object'], sep.inputs[0])
    x, y = sep.outputs[0], sep.outputs[1]
    # lines: kitchen line at x = 0 (net side), side line at y = -1.2, centre line
    def band(coord, at, w):
        return g.math('LESS_THAN', g.math('ABSOLUTE', g.math('SUBTRACT', coord, at)), w)
    lines = g.math('MAXIMUM', band(y, -1.25, .025), band(x, 1.17, .025))
    lines = g.math('MAXIMUM', lines, band(y, 3.2, .025))
    mix = g.new('ShaderNodeMix', data_type='RGBA')
    mix.inputs[6].default_value = (.035, .085, .22, 1)
    mix.inputs[7].default_value = (.75, .78, .82, 1)
    g.l.new(lines, mix.inputs[0])
    g.l.new(mix.outputs[2], p.inputs['Base Color'])
    p.inputs['Roughness'].default_value = .55
    return m


def emit_material(name, alpha_scale=1.0, strength=1.0, translucent=False):
    """colour from the per-vertex 'Col' attribute (RGB colour, A strength); emission plus a little surface so lights read"""
    m = bpy.data.materials.new(name)
    g = Nodes(m)
    p = g.n['Principled BSDF']
    at = g.new('ShaderNodeAttribute', attribute_name='Col')
    g.l.new(at.outputs['Color'], p.inputs['Base Color'])
    g.l.new(at.outputs['Color'], p.inputs['Emission Color'])
    g.l.new(g.math('MULTIPLY', at.outputs['Alpha'], strength), p.inputs['Emission Strength'])
    p.inputs['Roughness'].default_value = .45
    if translucent:
        p.inputs['Subsurface Weight'].default_value = .4
        p.inputs['Sheen Weight'].default_value = .4
    m.use_backface_culling = False
    return m


def glow_material(name, color, strength):
    m = bpy.data.materials.new(name)
    g = Nodes(m)
    g.n.remove(g.n['Principled BSDF'])
    out = g.n['Material Output']
    em = g.new('ShaderNodeEmission')
    em.inputs[0].default_value = color
    tr = g.new('ShaderNodeBsdfTransparent')
    mix = g.new('ShaderNodeMixShader')
    # radial falloff on a camera-facing disc: uv distance from the centre
    tc = g.new('ShaderNodeTexCoord')
    sep = g.new('ShaderNodeSeparateXYZ')
    g.l.new(tc.outputs['Generated'], sep.inputs[0])
    dx = g.math('SUBTRACT', sep.outputs[0], .5)
    dy = g.math('SUBTRACT', sep.outputs[1], .5)
    r = g.math('SQRT', g.math('ADD', g.math('MULTIPLY', dx, dx), g.math('MULTIPLY', dy, dy)))
    fall = g.math('POWER', g.math('MAXIMUM', g.math('SUBTRACT', 1, g.math('MULTIPLY', r, 2)), 0), 2.2)
    val = g.new('ShaderNodeValue', label='A')
    val.name = 'A'
    val.outputs[0].default_value = 0
    k = g.math('MULTIPLY', fall, val.outputs[0])
    g.l.new(g.math('MULTIPLY', k, strength), em.inputs[1])
    g.l.new(g.math('MINIMUM', k, 1), mix.inputs[0])
    g.l.new(tr.outputs[0], mix.inputs[1])
    g.l.new(em.outputs[0], mix.inputs[2])
    g.l.new(mix.outputs[0], out.inputs[0])
    m.surface_render_method = 'BLENDED'
    return m


def ball_material():
    m = bpy.data.materials.new('Ball')
    g = Nodes(m)
    p = g.n['Principled BSDF']
    vor = g.new('ShaderNodeTexVoronoi')
    vor.inputs['Scale'].default_value = 7.0
    holes = g.math('LESS_THAN', vor.outputs['Distance'], .16)
    mix = g.new('ShaderNodeMix', data_type='RGBA')
    mix.inputs[6].default_value = (.85, .95, .10, 1)
    mix.inputs[7].default_value = (.25, .30, .02, 1)
    g.l.new(holes, mix.inputs[0])
    g.l.new(mix.outputs[2], p.inputs['Base Color'])
    p.inputs['Roughness'].default_value = .5
    return m


# ---- petal shape --------------------------------------------------------------------------------------------------------
def petal_template():
    """a single cherry petal, 1 unit long: claw at the origin, the notched round tip at +x, cupped a little"""
    us = np.linspace(-1, 1, 5)
    vs = np.linspace(0, 1, 6)
    V = []
    for v in vs:
        wid = (.22 + .78 * math.sin(math.pi / 2 * min(v / .7, 1)) ** .8) if v < .7 else max(0., 1 - ((v - .7) / .3) ** 2.4) ** (1 / 2.4)
        wid = max(wid, .04) * .42
        for u in us:
            notch = .10 * math.exp(-(u / .3) ** 2) * sstep(.8, 1, v)
            V.append((v - notch, u * wid, .08 * u * u + .06 * v * v))
    F = [(j * 5 + i, j * 5 + i + 1, (j + 1) * 5 + i + 1, (j + 1) * 5 + i) for j in range(5) for i in range(4)]
    return np.array(V, float), np.array(F, int)


PV, PF = petal_template()
SV = np.array([(-1, 0, 0), (0, -.18, 0), (1, 0, 0), (0, .18, 0), (0, 0, -1), (0, -.18, 0), (0, 0, 1), (0, .18, 0)], float)
SF = np.array([(0, 1, 2, 3), (4, 5, 6, 7)], int)


def rot_matrices(axis_angle):
    """rotation matrices from (n, 3) rotation vectors"""
    th = np.linalg.norm(axis_angle, axis=1, keepdims=True) + 1e-9
    k = axis_angle / th
    K = np.zeros((len(k), 3, 3))
    K[:, 0, 1], K[:, 0, 2], K[:, 1, 0], K[:, 1, 2], K[:, 2, 0], K[:, 2, 1] = -k[:, 2], k[:, 1], k[:, 2], -k[:, 0], -k[:, 1], k[:, 0]
    s, c = np.sin(th)[:, :, None], np.cos(th)[:, :, None]
    return np.eye(3)[None] + s * K + (1 - c) * K @ K


# ---- petals ------------------------------------------------------------------------------------------------------------
class Petals:
    def __init__(self, V=None, F=None, sparkle=False):
        self.V, self.F, self.sparkle = (PV if V is None else V), (PF if F is None else F), sparkle
        self.p = np.zeros((0, 3))
        self.v = np.zeros((0, 3))
        self.r = np.zeros((0, 3))          # orientation (rotation vector)
        self.w = np.zeros((0, 3))          # spin
        self.age, self.life, self.size, self.seed, self.tint = (np.zeros(0) for _ in range(5))

    def add(self, p, v, life, size):
        n = len(p)
        if not n:
            return
        self.p = np.vstack([self.p, p])
        self.v = np.vstack([self.v, v])
        self.r = np.vstack([self.r, rng.normal(size=(n, 3)) * 2])
        self.w = np.vstack([self.w, rng.normal(size=(n, 3)) * 5])
        self.age = np.concatenate([self.age, np.zeros(n)])
        self.life = np.concatenate([self.life, np.broadcast_to(life, n)])
        self.size = np.concatenate([self.size, np.broadcast_to(size, n)])
        self.seed = np.concatenate([self.seed, rng.random(n) * 50])
        self.tint = np.concatenate([self.tint, rng.random(n)])

    def step(self, dt, t):
        if not len(self.age):
            return
        self.age += dt
        keep = self.age < self.life
        for a in ('p', 'v', 'r', 'w', 'age', 'life', 'size', 'seed', 'tint'):
            setattr(self, a, getattr(self, a)[keep])
        s = self.seed
        # flutter: a petal falls slowly and sways from side to side as it tumbles
        sway = np.stack([np.sin(2.6 * t + s) * .9, np.cos(2.1 * t + 1.7 * s) * .6, np.zeros_like(s)], 1)
        acc = sway + np.array([0, 0, -1.8])
        self.v += (acc - 3.2 * self.v) * dt
        self.p += self.v * dt
        self.r += self.w * dt
        self.w *= np.exp(-.4 * dt)
        low = self.p[:, 2] < .004
        self.p[low, 2] = .004
        self.v[low] *= .2
        self.w[low] *= .1

    def mesh(self):
        n = len(self.age)
        if not n:
            return np.zeros((0, 3)), np.zeros((0, 4), int), np.zeros((0, 4))
        a = self.age / self.life
        scale = self.size * sstep(0, .06, a) * (1 - sstep(.75, 1, a))
        R = rot_matrices(self.r)
        PV_, PF_ = self.V, self.F
        V = (PV_[None] @ R.transpose(0, 2, 1)) * scale[:, None, None] + self.p[:, None]
        F = (PF_[None] + (np.arange(n) * len(PV_))[:, None, None]).reshape(-1, 4)
        if self.sparkle:
            tw = .5 + .5 * np.sin(self.seed * 7 + self.age * 30)
            C = np.concatenate([np.tile(np.array([1.0, .72, .86]), (n, len(PV_), 1)), (6 * tw * (1 - a))[:, None, None] * np.ones((n, len(PV_), 1))], -1)
            return V.reshape(-1, 3), F, C.reshape(-1, 4)
        light_pink, deep_pink = np.array([1.0, .66, .80]), np.array([.95, .36, .60])
        base = light_pink * (1 - self.tint[:, None]) + deep_pink * self.tint[:, None]
        heart = np.array([.92, .30, .55])
        along = PV_[:, 0]
        col = base[:, None] * (1 - .55 * (1 - along[None, :, None]) ** 2) + heart * .55 * (1 - along[None, :, None]) ** 2
        glow = (.12 + .55 * (1 - sstep(0, .45, a)))[:, None] * np.ones(len(PV_))[None]       # a faint glow when shed, cooling as they fall
        C = np.concatenate([col, glow[..., None]], -1).reshape(-1, 4)
        return V.reshape(-1, 3), F, C


def trail_mesh(t, cam_pos):
    """a camera-facing ribbon over the last 0.24 s of flight, white-pink at the ball, fading to pink"""
    if t <= T_HIT + .01:
        return np.zeros((0, 3)), np.zeros((0, 4), int), np.zeros((0, 4))
    span = min(.24, t - T_HIT)
    n = 24
    ts = np.linspace(t, t - span, n)
    P = np.array([ball_pos(x) for x in ts])
    V, C = [], []
    for i in range(n):
        k = i / (n - 1)
        tan = P[min(i + 1, n - 1)] - P[max(i - 1, 0)]
        tan /= np.linalg.norm(tan) + 1e-9
        to_cam = cam_pos - P[i]
        side = np.cross(tan, to_cam)
        side /= np.linalg.norm(side) + 1e-9
        w = BALL_R * 1.15 * (1 - k) ** .7 + .002
        wobble = np.cross(tan, side) * .01 * math.sin(30 * ts[i])
        V += [P[i] - side * w + wobble, P[i] + side * w + wobble]
        c = np.array([1.0, .90, .95]) * (1 - k) ** 2 + np.array([1.0, .45, .70]) * (1 - (1 - k) ** 2)
        a = 6.0 * (1 - k) ** 1.6
        C += [list(c) + [a], list(c) + [a]]
    F = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(n - 1)]
    return np.array(V), np.array(F), np.array(C)


# ---- build ------------------------------------------------------------------------------------------------------------------
def build(percent):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 1920, 1080, percent
    sc.render.fps = FPS
    sc.eevee.taa_render_samples = int(os.environ.get('SK_SAMPLES', '24'))
    sc.eevee.use_shadows = True
    sc.eevee.shadow_pool_size = '1024'
    sc.view_settings.view_transform = 'Khronos PBR Neutral'
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGB'
    w = bpy.data.worlds.new('World')
    sc.world = w
    w.use_nodes = True
    bg = w.node_tree.nodes['Background']
    grad = w.node_tree.nodes.new('ShaderNodeTexGradient')
    tc = w.node_tree.nodes.new('ShaderNodeTexCoord')
    mp = w.node_tree.nodes.new('ShaderNodeMapping')
    mp.inputs['Rotation'].default_value = (0, -math.pi / 2, 0)
    w.node_tree.links.new(tc.outputs['Generated'], mp.inputs[0])
    w.node_tree.links.new(mp.outputs[0], grad.inputs[0])
    ramp = w.node_tree.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements[0].color = (.05, .03, .09, 1)
    ramp.color_ramp.elements[1].color = (.012, .014, .04, 1)
    w.node_tree.links.new(grad.outputs[0], ramp.inputs[0])
    w.node_tree.links.new(ramp.outputs[0], bg.inputs[0])
    bg.inputs[1].default_value = 1.0
    S = {'scene': sc}

    mesh_obj('Court', [(-6, -4, 0), (9, -4, 0), (9, 8, 0), (-6, 8, 0)], [(0, 1, 2, 3)], court_material())
    # the net: posts, a dark see-through mesh and its white tape
    net = bpy.data.materials.new('Net')
    g = Nodes(net)
    g.n['Principled BSDF'].inputs['Base Color'].default_value = (.01, .01, .012, 1)
    g.n['Principled BSDF'].inputs['Alpha'].default_value = .55
    net.surface_render_method = 'BLENDED'
    mesh_obj('Net', [(3.3, -4, .02), (3.3, 8, .02), (3.3, 8, .86), (3.3, -4, .86)], [(0, 1, 2, 3)], net)
    tape = bpy.data.materials.new('Tape')
    tape.use_nodes = True
    tape.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.85, .86, .88, 1)
    mesh_obj('Tape', [(3.3, -4, .86), (3.3, 8, .86), (3.3, 8, .91), (3.3, -4, .91)], [(0, 1, 2, 3)], tape)

    # the paddle
    with bpy.data.libraries.load(PADDLE, link=False) as (src, dst):
        dst.objects = list(src.objects)
    for img in bpy.data.images:
        for key in ('face_base', 'face_normal', 'face_mask', 'grip_base', 'grip_normal', 'grip_mask'):
            if img.name.startswith(key):
                img.filepath = os.path.join(MAPS, key + '.png')
                img.reload()
    root = None
    for o in dst.objects:
        if o is None:
            continue
        link(o)
        if o.type == 'EMPTY':
            root = o
    S['paddle'] = root

    ball = bpy.data.meshes.new('Ball')
    bpy.ops.mesh.primitive_uv_sphere_add(radius=BALL_R, segments=32, ring_count=16)
    S['ball'] = bpy.context.active_object
    S['ball'].data.materials.append(ball_material())
    for p in S['ball'].data.polygons:
        p.use_smooth = True

    S['petal_mat'] = emit_material('Petal', strength=1.0, translucent=True)
    S['petals'] = mesh_obj('Petals', [], [], S['petal_mat'])
    S['spark_mat'] = emit_material('Spark', strength=1.0)
    S['sparks'] = mesh_obj('Sparks', [], [], S['spark_mat'])
    S['sparks'].visible_shadow = False
    S['trail_mat'] = emit_material('Trail', strength=1.0)
    S['trail'] = mesh_obj('Trail', [], [], S['trail_mat'])
    S['trail'].visible_shadow = False
    S['petals'].visible_shadow = False
    S['halo_mat'] = glow_material('Halo', (1.0, .55, .75, 1), 3.0)
    S['halo'] = mesh_obj('Halo', [(-.5, -.5, 0), (.5, -.5, 0), (.5, .5, 0), (-.5, .5, 0)], [(0, 1, 2, 3)], S['halo_mat'])
    S['halo'].visible_shadow = False
    S['flash_mat'] = glow_material('Flash', (1.0, .62, .80, 1), 4.0)
    S['flash'] = mesh_obj('Flash', [(-.5, -.5, 0), (.5, -.5, 0), (.5, .5, 0), (-.5, .5, 0)], [(0, 1, 2, 3)], S['flash_mat'])
    S['flash'].visible_shadow = False
    for o in (S['halo'], S['flash']):
        uv = o.data.uv_layers.new()

    key = light('Moon', 'SUN', (.75, .80, 1.0))
    key.data.energy = 1.2
    key.rotation_euler = Euler((math.radians(50), 0, math.radians(-35)))
    fill = light('Fill', 'AREA', (.8, .7, 1.0), 4)
    fill.location = (-2, -5, 4)
    aim(fill, (0, 0, 0))
    fill.data.energy = 300
    S['l_ball'] = light('BallLight', 'POINT', (1.0, .45, .70), .05)
    S['l_flash'] = light('FlashLight', 'POINT', (1.0, .50, .72), .2)

    cam = bpy.data.cameras.new('Cam')
    cam.lens = 30
    S['cam'] = link(bpy.data.objects.new('Camera', cam))
    sc.camera = S['cam']

    comp = bpy.data.node_groups.new('Comp', 'CompositorNodeTree')
    comp.interface.new_socket('Image', in_out='OUTPUT', socket_type='NodeSocketColor')
    rl = comp.nodes.new('CompositorNodeRLayers')
    gl = comp.nodes.new('CompositorNodeGlare')
    gl.inputs['Type'].default_value = 'Bloom'
    gl.inputs['Quality'].default_value = 'High'
    gl.inputs['Threshold'].default_value = 1.1
    gl.inputs['Strength'].default_value = .55
    gl.inputs['Size'].default_value = .7
    out = comp.nodes.new('NodeGroupOutput')
    comp.links.new(rl.outputs['Image'], gl.inputs['Image'])
    comp.links.new(gl.outputs[0], out.inputs[0])
    sc.compositing_node_group = comp
    sc.render.use_compositing = True
    return S


def _swing(t):
    k = float(sstep(T_HIT - .30, T_HIT + .28, t))
    yaw = math.radians(165 - 150 * k)                     # the face turns from behind to across the court
    tilt = math.radians(-12 + 10 * math.sin(math.pi * k))
    return k, Euler((tilt, 0, yaw)).to_matrix().to_4x4()


def paddle_pose(t):
    """forehand swing: back, through the ball at T_HIT (the face centre just behind the ball), follow-through;
    returns the location of the pommel end and the rotation"""
    k_hit, R_hit = _swing(T_HIT)
    n_hit = np.array(R_hit.to_3x3() @ Vector((0, -1, 0)))
    head_hit = P_HIT - n_hit * (BALL_R + .008)
    piv_hit = head_hit - np.array(R_hit.to_3x3() @ Vector((0, 0, .29)))
    k, R = _swing(t)
    piv = piv_hit + np.array([.20, .30, .14]) * (k - k_hit) + np.array([.10, .20, .06]) * (math.sin(math.pi * k) - math.sin(math.pi * k_hit))
    return piv, R


def apply(S, t, P, Sp):
    sc = S['scene']
    piv, R = paddle_pose(t)
    S['paddle'].matrix_world = Matrix.Translation(Vector(piv)) @ R
    b = ball_pos(t)
    S['ball'].location = Vector(b)
    S['ball'].rotation_euler = Euler((t * 25, t * 9, 0))
    track = float(np.interp(t, [0, T_HIT, T_HIT + .25, T_HIT + 1.1, LENGTH], [-1.25, -1.15, -.55, 1.55, 2.2]))
    cam_pos = np.array([track - .35, -2.45, 1.05])
    S['cam'].location = Vector(cam_pos)
    aim(S['cam'], (track + .15, .35, 1.05))
    camR = S['cam'].matrix_world.to_3x3()
    after = t > T_HIT
    # ball glow and light: switched on by the hit
    on = sstep(T_HIT, T_HIT + .05, t) * (1 - sstep(T_HIT + 1.55, T_HIT + 1.9, t))
    S['halo'].location = Vector(b)
    S['halo'].rotation_euler = S['cam'].rotation_euler
    S['halo'].scale = (.42, .42, 1)
    S['halo_mat'].node_tree.nodes['A'].outputs[0].default_value = .8 * on
    S['l_ball'].location = Vector(b)
    S['l_ball'].data.energy = 70 * on
    # the flash of the hit
    f = math.exp(-((t - T_HIT - .02) / .06) ** 2) if after else math.exp(-((t - T_HIT) / .02) ** 2)
    S['flash'].location = Vector(P_HIT + np.array([.06, -.05, 0]))
    S['flash'].rotation_euler = S['cam'].rotation_euler
    S['flash'].scale = (.38 * (.4 + f), .38 * (.4 + f), 1)
    S['flash_mat'].node_tree.nodes['A'].outputs[0].default_value = f
    S['l_flash'].location = Vector(P_HIT + np.array([.2, -.3, .1]))
    S['l_flash'].data.energy = 70 * f
    V, F, C = trail_mesh(t, cam_pos)
    set_mesh(S['trail'].data, V, F, C)
    V, F, C = P.mesh()
    set_mesh(S['petals'].data, V, F, C)
    V, F, C = Sp.mesh()
    set_mesh(S['sparks'].data, V, F, C)


def emit(P, Sp, t, dt):
    if abs(t - T_HIT) < dt / 2 + 1e-6:                  # the puff at the hit
        m = 34
        d = rng.normal(size=(m, 3))
        d /= np.linalg.norm(d, axis=1, keepdims=True)
        P.add(np.repeat(P_HIT[None], m, 0) + d * .04, d * rng.uniform(.8, 2.2, (m, 1)) + np.array([.6, 0, .6]), rng.uniform(1.8, 2.8, m), rng.uniform(.045, .065, m))
        Sp.add(np.repeat(P_HIT[None], 24, 0) + rng.normal(size=(24, 3)) * .03, rng.normal(size=(24, 3)) * 1.6, rng.uniform(.25, .5, 24), rng.uniform(.012, .02, 24))
    if T_HIT < t < T_HIT + 1.55:                        # shed along the flight
        m = rng.poisson(85 * dt)
        b, v = ball_pos(t), ball_vel(t)
        off = rng.normal(size=(m, 3)) * .035
        P.add(b + off - v * dt * rng.random((m, 1)), v * .10 + rng.normal(size=(m, 3)) * .30, rng.uniform(2.0, 3.0, m), rng.uniform(.040, .060, m))
        k = rng.poisson(70 * dt)
        Sp.add(b + rng.normal(size=(k, 3)) * .05 - v * dt * rng.random((k, 1)), rng.normal(size=(k, 3)) * .25, rng.uniform(.25, .6, k), rng.uniform(.008, .016, k))


def run(frames, outdir, percent):
    S = build(percent)
    os.makedirs(outdir, exist_ok=True)
    P = Petals()
    Sp = Petals(SV, SF, sparkle=True)
    dt = 1 / FPS
    want = sorted(set(frames))
    import time
    for f in range(want[-1] + 1):
        t = f / FPS
        emit(P, Sp, t, dt)
        P.step(dt, t)
        Sp.step(dt, t)
        if f in want:
            apply(S, t, P, Sp)
            S['scene'].render.filepath = os.path.join(outdir, 'f_%04d.png' % f)
            t0 = time.time()
            bpy.ops.render.render(write_still=True)
            print('FRAME %d t=%.2f %.1fs petals %d' % (f, t, time.time() - t0, len(P.age)), flush=True)


if MODE == 'still':
    run([int(x) for x in ARGS[2].split(',')], os.path.join(WORK, 'ball_stills'), int(ARGS[3]) if len(ARGS) > 3 else 50)
elif MODE == 'frames':
    run(list(range(int(ARGS[2]), int(ARGS[3]) + 1)), os.path.join(WORK, 'ball_frames'), int(ARGS[4]) if len(ARGS) > 4 else 100)
