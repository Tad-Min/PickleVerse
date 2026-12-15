"""K18 paddle - in-match ball effect, design demo (Blender 5.1, script only).

    blender --background --factory-startup --python ball_demo.py -- <work> still 1.0,1.4 [percent]
    blender --background --factory-startup --python ball_demo.py -- <work> frames 0 239 [percent]      60 fps, 4 s

A hit with the K18 paddle: a flash, a small circuit star and three ribbons of light in the FPT colours (#FF7518, #43D62C, #168BFF)
that weave round the ball's path like a braid, calm behind the ball, opening into wide artistic waves, then breaking up at the tail into sparks
that drift and go out. Two hits are shown: one towards the far court, then the same shot from behind the player (the game's camera).
Closed functions of time: any frame can be rendered alone. World: metres, z up, the court at z = 0, the net at y = 0 ahead of the player.
"""
import importlib.util, math, os, sys, time
import bpy
import numpy as np
from mathutils import Vector, Euler, Matrix

ARGS = sys.argv[sys.argv.index('--') + 1:]
WORK, MODE = os.path.abspath(ARGS[0]), ARGS[1]
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, '..', '..', '..'))
MAPS, TEX = os.path.join(WORK, 'maps'), os.path.join(WORK, 'tex')
_s = importlib.util.spec_from_file_location('build_k18', os.path.join(REPO, 'ArtSource', 'Paddles', 'K18', 'build_k18.py'))
K18 = importlib.util.module_from_spec(_s)
_s.loader.exec_module(K18)
K18.setup(MAPS)
FPS = 60
rgb = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
s2l = lambda a: np.where(np.asarray(a) <= .04045, np.asarray(a) / 12.92, ((np.asarray(a) + .055) / 1.055) ** 2.4)
TRIO = [s2l(rgb(h)) for h in ('FF7518', '43D62C', '168BFF')]
BALL_R = .037
G = np.array([0, 0, -9.81 * .62])
# two shots: (start, hit, position of the hit, velocity)
SHOTS = [dict(t0=0.0, hit=.55, p=np.array([-1.55, -4.6, .95]), v=np.array([3.6, 8.6, 2.75]), end=1.95),
         dict(t0=2.0, hit=.50, p=np.array([.42, -5.1, .92]), v=np.array([-1.5, 9.2, 2.7]), end=1.95),
         dict(t0=3.9, hit=.0, p=np.array([.9, -5.0, .95]), v=np.array([-.6, 8.4, 2.9]), end=3.0)]
T_CUT, T_CUT2, SLOW, LENGTH = 1.95, 3.9, .33, 6.9
TRAIL = .72                                                               # seconds of flight the ribbons keep


def sstep(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def ball_pos(sh, u):
    """u seconds after the hit (array)"""
    u = np.asarray(u, float)[..., None]
    fly = sh['p'] + sh['v'] * u + .5 * G * u * u
    ub = (-sh['v'][2] - math.sqrt(sh['v'][2] ** 2 - 2 * G[2] * (sh['p'][2] - BALL_R))) / G[2]       # the bounce
    vb = sh['v'] + G * ub
    w = u - ub
    bounce = sh['p'] + sh['v'] * ub + .5 * G * ub * ub + vb * [.75, .75, -.72] * w + .5 * G * w * w
    come = sh['p'] + np.array([.4, 1.4, .5]) * -u * 1.6 + .5 * np.array([0, 0, -2.2]) * u * u
    return np.where(u < 0, come, np.where(u < ub, fly, bounce))


# ---- scene helpers --------------------------------------------------------------------------------------------------------------------
def link(o):
    bpy.context.scene.collection.objects.link(o)
    return o


def mesh_obj(name, verts, faces, mat=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], [tuple(f) for f in faces])
    if mat:
        me.materials.append(mat)
    return link(bpy.data.objects.new(name, me))


def set_mesh(me, V, F, C, UV):
    me.clear_geometry()
    for a in list(me.color_attributes):
        me.color_attributes.remove(a)
    if not len(V):
        return
    F = np.asarray(F, np.int32)
    me.vertices.add(len(V))
    me.vertices.foreach_set('co', np.asarray(V, np.float32).ravel())
    me.loops.add(F.size)
    me.loops.foreach_set('vertex_index', F.ravel())
    me.polygons.add(len(F))
    me.polygons.foreach_set('loop_start', np.arange(0, F.size, 4, dtype=np.int32))
    me.update(calc_edges=True)
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    a.data.foreach_set('color', np.asarray(C, np.float32).ravel())
    l = me.uv_layers.new(name='UVMap')
    l.data.foreach_set('uv', np.asarray(UV, np.float32)[F.ravel()].ravel())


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


def add_mat(name, image, boost=1.0):
    m = bpy.data.materials.new(name)
    g = K18.N(m)
    out, at, t, em = g.new('ShaderNodeOutputMaterial'), g.new('ShaderNodeAttribute', attribute_name='Col'), g.new('ShaderNodeTexImage'), g.new('ShaderNodeEmission')
    t.image = bpy.data.images.load(os.path.join(TEX, image), check_existing=True)
    t.image.colorspace_settings.name = 'Non-Color'
    g.l.new(g.mix(1.0, at.outputs['Color'], t.outputs[0], 'MULTIPLY'), em.inputs[0])
    g.l.new(g.math('MULTIPLY', at.outputs['Alpha'], boost), em.inputs[1])
    tr, ad = g.new('ShaderNodeBsdfTransparent'), g.new('ShaderNodeAddShader')
    g.l.new(em.outputs[0], ad.inputs[0])
    g.l.new(tr.outputs[0], ad.inputs[1])
    g.l.new(ad.outputs[0], out.inputs[0])
    m.surface_render_method = 'BLENDED'
    return m


def ribbon_mat():
    """a ribbon: a crisp band whose edges glow and thin out, light filaments running inside it (u along, v across)"""
    m = bpy.data.materials.new('K18Ribbon')
    g = K18.N(m)
    out, at, t, em = g.new('ShaderNodeOutputMaterial'), g.new('ShaderNodeAttribute', attribute_name='Col'), g.new('ShaderNodeTexImage'), g.new('ShaderNodeEmission')
    uv = g.new('ShaderNodeTexCoord')
    t.image = bpy.data.images.load(os.path.join(TEX, 'streak.png'), check_existing=True)
    t.image.colorspace_settings.name = 'Non-Color'
    g.l.new(uv.outputs['UV'], t.inputs[0])
    sp = g.new('ShaderNodeSeparateXYZ')
    g.l.new(uv.outputs['UV'], sp.inputs[0])
    d = g.math('ABSOLUTE', g.math('SUBTRACT', g.math('MULTIPLY', sp.outputs[1], 2.0), 1.0))         # 0 in the middle, 1 at the edges
    body = g.smooth(d, 1.0, .72)
    edge = g.math('MULTIPLY', g.smooth(d, .62, .84), body)
    k = g.math('ADD', g.math('MULTIPLY', body, .42), g.math('ADD', g.math('MULTIPLY', edge, .65), g.math('MULTIPLY', g.math('MULTIPLY', t.outputs[0], body), 1.0)))
    core = g.math('MULTIPLY', g.math('MULTIPLY', t.outputs[0], body), .18)
    g.l.new(g.mix(core, at.outputs['Color'], (1, 1, 1, 1)), em.inputs[0])
    g.l.new(g.math('MULTIPLY', g.math('MULTIPLY', k, at.outputs['Alpha']), .95), em.inputs[1])
    tr, ad, mx = g.new('ShaderNodeBsdfTransparent'), g.new('ShaderNodeAddShader'), g.new('ShaderNodeMixShader')
    # half opaque so the colours stay true over the blue court (pure additive orange over blue turns pink)
    g.l.new(g.math('MINIMUM', g.math('MULTIPLY', g.math('MULTIPLY', body, .9), at.outputs['Alpha']), .9), mx.inputs[0])
    tr2 = g.new('ShaderNodeBsdfTransparent')
    g.l.new(tr.outputs[0], mx.inputs[1])
    hold = g.new('ShaderNodeEmission')
    hold.inputs[1].default_value = 0.0
    g.l.new(hold.outputs[0], mx.inputs[2])
    g.l.new(mx.outputs[0], ad.inputs[0])
    g.l.new(em.outputs[0], ad.inputs[1])
    g.l.new(ad.outputs[0], out.inputs[0])
    m.surface_render_method = 'BLENDED'
    return m


def court():
    m = bpy.data.materials.new('Court')
    g = K18.N(m)
    out, p = g.new('ShaderNodeOutputMaterial'), g.new('ShaderNodeBsdfPrincipled')
    g.l.new(p.outputs[0], out.inputs[0])
    geo, sep = g.new('ShaderNodeNewGeometry'), g.new('ShaderNodeSeparateXYZ')
    g.l.new(geo.outputs['Position'], sep.inputs[0])
    x, y = g.math('ABSOLUTE', sep.outputs[0]), g.math('ABSOLUTE', sep.outputs[1])
    band = lambda c, at, w=.025: g.math('LESS_THAN', g.math('ABSOLUTE', g.math('SUBTRACT', c, at)), w)
    inside = g.math('MULTIPLY', g.math('LESS_THAN', x, 3.07), g.math('LESS_THAN', y, 6.73))
    lines = g.math('MAXIMUM', band(x, 3.05), g.math('MAXIMUM', band(y, 2.13), band(y, 6.71)))
    lines = g.math('MAXIMUM', lines, g.math('MULTIPLY', band(sep.outputs[0], 0.0), g.math('GREATER_THAN', y, 2.13)))
    lines = g.math('MULTIPLY', lines, inside)
    kitchen = g.math('LESS_THAN', y, 2.13)
    base = g.mix(inside, (.010, .028, .030, 1), g.mix(kitchen, (.020, .075, .20, 1), (.030, .11, .30, 1)))
    g.l.new(g.mix(lines, base, (.78, .80, .84, 1)), p.inputs['Base Color'])
    p.inputs['Roughness'].default_value = .48
    mesh_obj('Court', [(-300, -300, 0), (300, -300, 0), (300, 300, 0), (-300, 300, 0)], [(0, 1, 2, 3)], m)
    # net
    net = bpy.data.materials.new('Net')
    net.use_nodes = True
    q = net.node_tree.nodes['Principled BSDF']
    q.inputs['Base Color'].default_value, q.inputs['Alpha'].default_value = (.01, .01, .012, 1), .5
    net.surface_render_method = 'BLENDED'
    mesh_obj('Net', [(-3.35, 0, .02), (3.35, 0, .02), (3.35, 0, .84), (-3.35, 0, .84)], [(0, 1, 2, 3)], net)
    white = bpy.data.materials.new('Tape')
    white.use_nodes = True
    white.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.85, .86, .88, 1)
    mesh_obj('Tape', [(-3.35, -.004, .84), (3.35, -.004, .84), (3.35, -.004, .90), (-3.35, -.004, .90)], [(0, 1, 2, 3)], white)
    dark = bpy.data.materials.new('Fence')
    dark.use_nodes = True
    dark.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.010, .016, .022, 1)
    for s in (-1, 1):
        mesh_obj('Post', [(s * 3.35 + a, b, c) for a in (-.03, .03) for b in (-.03, .03) for c in (0, .95)], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (1, 5, 7, 3)], dark)


class Cards:
    CELL = {'glow': (0, 0), 'star': (1, 0), 'ring': (0, 1), 'puff': (1, 1)}

    def __init__(self, cam):
        self.R, self.eye = np.array(cam.matrix_world.to_3x3()), np.array(cam.matrix_world.translation)
        self.s, self.r = [], []

    def add(self, pos, size, col, inten, cell='glow', ang=0.0):
        pos = np.atleast_2d(np.asarray(pos, float))
        n = len(pos)
        size, inten, ang = (np.broadcast_to(np.asarray(v, float), n) for v in (size, inten, ang))
        col = np.broadcast_to(np.asarray(col, float), (n, 3))
        ok = (inten > 2e-3) & (size > 1e-4)
        if ok.any():
            self.s.append((pos[ok], size[ok], col[ok], inten[ok], ang[ok], self.CELL[cell]))

    def sprites(self):
        V, C, U = [], [], []
        X, Y = self.R[:, 0], self.R[:, 1]
        for p, s, c, i, a, (cx, cy) in self.s:
            vs, cs, us = [], [], []
            for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                x, y = s * (u * np.cos(a) - v * np.sin(a)), s * (u * np.sin(a) + v * np.cos(a))
                vs.append(p + X * x[:, None] + Y * y[:, None])
                cs.append(np.concatenate([c, i[:, None]], 1))
                us.append(np.repeat([[(cx + .5 + .498 * u) / 2, 1 - (cy + .5 - .498 * v) / 2]], len(p), 0))
            V.append(np.stack(vs, 1).reshape(-1, 3))
            C.append(np.stack(cs, 1).reshape(-1, 4))
            U.append(np.stack(us, 1).reshape(-1, 2))
        if not V:
            return (np.zeros((0, 3)),) * 4
        V = np.concatenate(V)
        return V, np.arange(len(V)).reshape(-1, 4), np.concatenate(C), np.concatenate(U)

    def ribbon(self, P, side, w, col, inten, u):
        self.r.append((P - side * w[:, None], P + side * w[:, None], np.broadcast_to(col, (len(P), 3)), inten, u))

    def ribbons(self):
        V, F, C, U, o = [], [], [], [], 0
        for a, b, c, i, u in self.r:
            n = len(a)
            V.append(np.stack([a, b], 1).reshape(-1, 3))
            C.append(np.repeat(np.concatenate([c, i[:, None]], 1), 2, 0))
            U.append(np.stack([np.repeat(u, 2), np.tile([.01, .99], n)], 1))
            j = np.arange(n - 1) * 2 + o
            F.append(np.stack([j, j + 1, j + 3, j + 2], 1))
            o += 2 * n
        if not V:
            return (np.zeros((0, 3)),) * 4
        return np.concatenate(V), np.concatenate(F), np.concatenate(C), np.concatenate(U)


def weave(i, u, age):
    """offset of ribbon i from the ball's path, in the frame (across, up): tight at the ball, opening into waves with age;
    the crossings are fixed in the air, so the braid hangs where the ball drew it"""
    open_ = sstep(0, .34, age)
    amp = .016 + .150 * open_
    ph = 2 * math.pi * i / 3
    w = 2 * math.pi * 2.15
    ax = np.sin(w * u + ph) + .34 * np.sin(2.3 * w * u + 1.7 * ph + 1.1 * age * 3)
    up = .62 * np.sin(w * u * .5 + ph * 1.3 + .6) + .30 * np.cos(1.6 * w * u + ph)
    drift = .10 * np.sin(age * 5 + ph + u * 3) * age                         # the wave keeps breathing after the ball has gone
    return amp * ax + drift, amp * up * .75 + .05 * age


def effect(C, sh, t):
    """everything the hit draws at time t (seconds of the shot)"""
    u1 = t - sh['hit']
    if u1 < 0:
        return
    fade = 1 - float(sstep(1.12, 1.42, u1))                                   # the ball lands and the trail dies away
    head = u1
    # ribbons
    n = 120
    lo = max(head - TRAIL, 0.0)
    if head - lo > .01 and fade > 0:
        u = np.linspace(lo, head, n)
        P0 = ball_pos(sh, u)
        T = np.gradient(P0, axis=0)
        T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9
        across = np.cross(T, [0, 0, 1.0])
        across /= np.linalg.norm(across, axis=1, keepdims=True) + 1e-9
        up = np.cross(across, T)
        age = head - u
        a = age / TRAIL                                                       # 0 at the ball, 1 at the tail
        for i, c in enumerate(TRIO):
            x, z = weave(i, u, age)
            P = P0 + across * x[:, None] + up * z[:, None]
            Tr = np.gradient(P, axis=0)
            Tr /= np.linalg.norm(Tr, axis=1, keepdims=True) + 1e-9
            E = C.eye[None] - P
            E /= np.linalg.norm(E, axis=1, keepdims=True)
            side = np.cross(Tr, E)
            side /= np.linalg.norm(side, axis=1, keepdims=True) + 1e-9
            # a silk ribbon: it twists as it flies, so its width breathes
            twist = .55 + .45 * np.cos(u * 11 + i * 2.1 + age * 4)
            w = (.010 + .038 * np.sin(math.pi * np.clip(a, 0, 1) ** .62) ** .9) * (.45 + .55 * twist)
            w = w * (1 - sstep(.72, 1.0, a)) * (.1 + .9 * sstep(0, .13, u - lo)) + .001
            inten = 1.7 * fade * (1 - .55 * a) * (1 - sstep(.80, 1.0, a))
            # the tail frays: gaps open in it
            fray = .5 + .5 * np.sin(u * 95 + i * 4) * np.sin(u * 41 + i)
            inten = inten * (1 - sstep(.55, 1.0, a) * (fray > .45) * .75)
            C.ribbon(P, side, w, c, inten, u * 2.1 - t * 1.1 + i * .31)
            # a hair of white light inside
            C.ribbon(P, side, w * .10, c * .35 + .65, inten * .5 * (1 - a), u * 2.1)
    # sparks: born at the tail, drifting, twinkling out
    r = np.random.default_rng(77)
    m = 540
    ub = r.uniform(0, 1.12, m)                                                # where on the path
    ci = r.integers(0, 3, m)
    birth = ub + TRAIL * r.uniform(.62, 1.0, m)                              # when the tail gets there
    life = r.uniform(.28, .75, m)
    d = u1 - birth
    on = (d > 0) & (d < life) & (ub < head)
    if on.any():
        q = ub[on]
        P = ball_pos(sh, q)
        T = ball_pos(sh, q + .01) - ball_pos(sh, q - .01)
        T /= np.linalg.norm(T, axis=1, keepdims=True)
        across = np.cross(T, [0, 0, 1.0])
        across /= np.linalg.norm(across, axis=1, keepdims=True)
        up = np.cross(across, T)
        x, z = np.zeros(on.sum()), np.zeros(on.sum())
        for i in range(3):
            k = ci[on] == i
            xx, zz = weave(i, q[k], np.full(k.sum(), TRAIL))
            x[k], z[k] = xx, zz
        v = r.normal(size=(m, 3))[on] * .28 + T * .55
        dd = d[on][:, None]
        P = P + across * x[:, None] + up * z[:, None] + v * (1 - np.exp(-2.2 * dd)) / 2.2 + .5 * np.array([0, 0, -.55]) * dd ** 2
        k = 1 - d[on] / life[on]
        tw = .45 + .55 * np.sin(d[on] * r.uniform(18, 42, m)[on] + r.random(m)[on] * 6) ** 2
        col = np.array(TRIO)[ci[on]]
        sz = r.uniform(.016, .050, m)[on]
        C.add(P, sz * (.4 + .6 * k), col * .55 + .45, 3.4 * k * tw, 'star', r.random(m)[on] * .6)
        C.add(P, sz * .9, col, .9 * k * tw, 'glow')
    # fine dust shed by the ribbons all along
    m = 260
    ub = r.uniform(0, 1.1, m)
    ci = r.integers(0, 3, m)
    d = u1 - ub - r.uniform(.05, .30, m)
    on = (d > 0) & (d < .5) & (ub < head)
    if on.any():
        q = ub[on]
        P = ball_pos(sh, q) + r.normal(size=(m, 3))[on] * .07
        P[:, 2] -= .2 * d[on] ** 2
        C.add(P, .010, np.array(TRIO)[ci[on]] * .6 + .4, 2.2 * (1 - d[on] / .5) * fade, 'glow')
    # the ball's glow
    b = ball_pos(sh, np.array([head]))[0]
    C.add(b, .17, (1, .93, .80), .40 * fade, 'glow')
    for i, c in enumerate(TRIO):
        th = t * 16 + i * 2.094
        C.add(b + .045 * np.array([math.cos(th), 0, math.sin(th)]), .10, c, .75 * fade, 'glow')
    # the hit: flash, ring, a burst of sparks and three little arcs opening like the FPT tiles
    h = u1
    if h < .6:
        p = sh['p']
        C.add(p, .42 * (.5 + h), (1, .95, .85), 2.2 * math.exp(-h * 16), 'glow')
        C.add(p, .06 + 1.3 * h ** .75, (.95, .95, 1), 1.6 * math.exp(-h * 17), 'ring')
        C.add(p, .34, (1, 1, 1), 2.6 * math.exp(-h * 20), 'star', .4)
        rr = np.random.default_rng(5)
        v = rr.normal(size=(60, 3))
        v /= np.linalg.norm(v, axis=1, keepdims=True)
        v = v * rr.uniform(.8, 3.4, (60, 1)) + sh['v'] * .10
        P = p + v * (1 - math.exp(-5 * h)) / 5
        P[:, 2] -= 1.4 * h * h
        C.add(P, rr.uniform(.016, .036, 60), np.array([TRIO[j % 3] for j in range(60)]) * .6 + .4, 4.5 * max(1 - h / .55, 0) ** 1.5, 'star')


# ---- the swing -------------------------------------------------------------------------------------------------------------------------
def swing(sh, t):
    k = float(sstep(sh['hit'] - .26, sh['hit'] + .30, t))
    yaw = math.radians(105 - 150 * k) * (1 if sh['p'][0] < 0 else -1) * -1
    tilt = math.radians(-16 + 26 * k)
    roll = math.radians(38 * (1 if sh['p'][0] > 0 else -1) * (1 - 1.5 * k))
    return k, Euler((tilt, roll, yaw + math.pi)).to_matrix().to_4x4()


def paddle_pose(sh, t):
    kh, Rh = swing(sh, sh['hit'])
    head = sh['p'] - np.array(Rh.to_3x3() @ Vector((0, -1, 0))) * (BALL_R + .01)
    piv = head - np.array(Rh.to_3x3() @ Vector((0, 0, .28)))
    k, R = swing(sh, t)
    piv = piv + np.array([-.35 * np.sign(sh['v'][0]), .42, .34]) * (k - kh) + np.array([0, -.18, -.10]) * (math.sin(math.pi * k) - math.sin(math.pi * kh))
    return Matrix.Translation(Vector(piv)) @ R


def build(percent):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 1920, 1080, percent
    sc.render.fps = FPS
    sc.eevee.taa_render_samples = int(os.environ.get('K18_SAMPLES', '24'))
    sc.view_settings.view_transform = 'Standard'
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGB'
    w = bpy.data.worlds.new('Night')
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (.009, .013, .030, 1)
    S = {'scene': sc}
    court()
    with bpy.data.libraries.load(K18.BLEND, link=False) as (src, dst):
        dst.objects = list(src.objects)
    for o in dst.objects:
        link(o)
        if o.type == 'EMPTY':
            S['paddle'] = o
    for im in bpy.data.images:
        if im.name.startswith('k18_'):
            im.filepath = os.path.join(MAPS, im.name[4:].split('.')[0] + '.png')
            im.reload()
    ball = bpy.data.materials.new('Ball')
    g = K18.N(ball)
    out, p = g.new('ShaderNodeOutputMaterial'), g.new('ShaderNodeBsdfPrincipled')
    g.l.new(p.outputs[0], out.inputs[0])
    vor = g.new('ShaderNodeTexVoronoi')
    vor.inputs['Scale'].default_value = 7
    g.l.new(g.mix(g.math('LESS_THAN', vor.outputs['Distance'], .16), (.85, .95, .10, 1), (.25, .30, .02, 1)), p.inputs['Base Color'])
    p.inputs['Emission Color'].default_value, p.inputs['Emission Strength'].default_value = (.8, 1, .3, 1), .15
    bpy.ops.mesh.primitive_uv_sphere_add(radius=BALL_R, segments=32, ring_count=16)
    S['ball'] = bpy.context.active_object
    S['ball'].data.materials.append(ball)
    for q in S['ball'].data.polygons:
        q.use_smooth = True
    S['fx'] = mesh_obj('Sprites', [], [], add_mat('AddSprite', 'fx.png'))
    S['rb'] = mesh_obj('Ribbons', [], [], ribbon_mat())
    for o in (S['fx'], S['rb']):
        o.visible_shadow = False
    sun = light('Moon', 'SUN', (.78, .85, 1.0))
    sun.data.energy = .9
    sun.rotation_euler = Euler((math.radians(48), 0, math.radians(-30)))
    for x in (-5, 5):
        f = light('Flood', 'AREA', (1, .97, .92), 3)
        f.location = (x, -6, 7)
        aim(f, (0, 0, 0))
        f.data.energy = 620
    S['bl'] = [light('BallLight', 'POINT', tuple(c), .05) for c in TRIO]
    for l in S['bl']:
        l.data.use_shadow = False
    S['fl'] = light('Flash', 'POINT', (1, .95, .85), .1)
    cam = bpy.data.cameras.new('Cam')
    cam.clip_start = .02
    S['cam'] = link(bpy.data.objects.new('Camera', cam))
    sc.camera = S['cam']
    comp = bpy.data.node_groups.new('Comp', 'CompositorNodeTree')
    comp.interface.new_socket('Image', in_out='OUTPUT', socket_type='NodeSocketColor')
    rl, gl, out = comp.nodes.new('CompositorNodeRLayers'), comp.nodes.new('CompositorNodeGlare'), comp.nodes.new('NodeGroupOutput')
    gl.inputs['Type'].default_value = 'Bloom'
    gl.inputs['Quality'].default_value = 'High'
    gl.inputs['Threshold'].default_value = .95
    gl.inputs['Strength'].default_value = .35
    gl.inputs['Size'].default_value = .6
    comp.links.new(rl.outputs['Image'], gl.inputs['Image'])
    comp.links.new(gl.outputs[0], out.inputs[0])
    sc.compositing_node_group = comp
    return S


def apply(S, t):
    i = 0 if t < T_CUT else 1 if t < T_CUT2 else 2
    sh = SHOTS[i]
    ts = t - (0, T_CUT, T_CUT2)[i]
    if i == 2:                                                            # the third shot: slow motion, close to the ribbons
        ts = .22 + ts * SLOW
    u = ts - sh['hit']
    b = ball_pos(sh, np.array([u]))[0]
    cam = S['cam']
    if i == 0:                                                           # from the side, low, following the ball
        k = float(sstep(sh['hit'] - .1, sh['hit'] + 1.15, ts))
        f = np.array([-.9, -3.6, 1.0]) + (np.array([1.2, 1.2, 1.35]) - np.array([-.9, -3.6, 1.0])) * k
        eye = np.array([-4.35, -5.5, 1.15]) + np.array([.6, 3.0, .35]) * k
        cam.data.lens = 34
    elif i == 2:                                                         # gliding beside the ball, looking back along the ribbons
        k = (t - T_CUT2) / (LENGTH - T_CUT2)
        near, b_ = ball_pos(sh, np.array([u - .60]))[0], ball_pos(sh, np.array([u]))[0]
        near = sh['p'] + (near - sh['p']) * float(u > .60) + (sh['v'] * (u - .60)) * float(u <= .60) * np.array([1, 1, 0])
        eye = np.array([near[0] - 1.75, near[1] - 1.5, 1.35])
        f = b_ * .62 + np.array([near[0], near[1], 1.2]) * .38 + np.array([0, 0, .08])
        cam.data.lens = 30
    else:                                                                # behind the player, as in the game
        eye = np.array([.10, -8.1, 2.15])
        f = np.array([0, -1.2, .85])
        cam.data.lens = 30
    cam.location = Vector(eye)
    aim(cam, f)
    bpy.context.view_layer.update()
    S['ball'].location = Vector(b)
    S['ball'].rotation_euler = Euler((t * 25, t * 9, 0))
    S['paddle'].matrix_world = paddle_pose(sh, ts)
    C = Cards(cam)
    for x in (-16, -8, 0, 8, 16):                                        # the floodlights of the neighbouring courts
        C.add((x, 15, 4.6), 1.5, (.75, .85, 1.0), .30, 'glow')
        C.add((x, 15, 4.6), .22, (1, 1, 1), 1.6, 'glow')
    effect(C, sh, ts)
    on = (u > 0) * (1 - float(sstep(1.12, 1.42, u)))
    for k, l in enumerate(S['bl']):
        pos = ball_pos(sh, np.array([max(u - .10 * k, 0)]))[0]
        l.location = Vector(pos + np.array([0, 0, .06]))
        l.data.energy = 7 * on
    S['fl'].location = Vector(sh['p'] + np.array([0, -.1, .15]))
    S['fl'].data.energy = 60 * math.exp(-max(u, 0) * 14) * (u >= 0)
    for o, q in ((S['fx'], C.sprites()), (S['rb'], C.ribbons())):
        set_mesh(o.data, *q)
        o.hide_render = len(q[0]) == 0


def run(times, names, outdir, percent):
    S = build(percent)
    os.makedirs(outdir, exist_ok=True)
    for t, nm in zip(times, names):
        apply(S, t)
        S['scene'].render.filepath = os.path.join(outdir, nm)
        t0 = time.time()
        bpy.ops.render.render(write_still=True)
        print('FRAME %s t=%.2f %.1fs' % (nm, t, time.time() - t0), flush=True)


if MODE == 'still':
    ts = [float(x) for x in ARGS[2].split(',')]
    run(ts, ['b_%05.2f.png' % x for x in ts], os.path.join(WORK, 'ball_stills'), int(ARGS[3]) if len(ARGS) > 3 else 50)
else:
    fr = list(range(int(ARGS[2]), int(ARGS[3]) + 1))
    run([f / FPS for f in fr], ['f_%04d.png' % f for f in fr], os.path.join(WORK, 'ball_frames'), int(ARGS[4]) if len(ARGS) > 4 else 100)
