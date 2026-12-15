"""K18 paddle - shop reveal "Lang Coc Thuc Giac" (the toad's tomb awakens), design demo (Blender 5.1, script only).

    blender --background --factory-startup --python k18_reveal.py -- <work> still 1.0,4.2,6.4 [percent]      stills at these seconds
    blender --background --factory-startup --python k18_reveal.py -- <work> frames 0 749 [percent]             30 fps frames
    blender --background --factory-startup --python k18_reveal.py -- <work> save <file.blend> [second]        the scene as a .blend

<work> holds maps/ (make_k18_maps.py), tex/ (make_reveal_textures.py) and toad/k18toad.npz (sculpt_toad.py + build_toad.py).

Dark tomb; nine pairs of torches light up one after the other towards a mossy stone toad on its throne; the camera flies to its eyes,
they glow, it flies back; circuit lines run over the stone, three energies spiral into a core and into the statue; it shatters, the living
toad gathers its power and forges a pure black paddle; the energies enter it: slow close-up from the crown to the pommel while circuits,
toad, K18, grip and the letters F-P-T appear; the three energies cover the screen and the paddle stands in the shop's white room.

Everything is a closed function of the time, so any frame can be rendered on its own. World: metres, z up, the tomb runs along +y.
"""
import importlib.util, math, os, sys, time
import bpy
import numpy as np
from mathutils import Vector, Euler, Matrix

ARGS = sys.argv[sys.argv.index('--') + 1:]
WORK, MODE = os.path.abspath(ARGS[0]), ARGS[1]
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, '..', '..', '..', '..'))
PADDLE_DIR = os.path.join(REPO, 'ArtSource', 'Paddles', 'K18')
MAPS, TEX = os.path.join(WORK, 'maps'), os.path.join(WORK, 'tex')
_spec = importlib.util.spec_from_file_location('build_k18', os.path.join(PADDLE_DIR, 'build_k18.py'))
K18 = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(K18)
K18.setup(MAPS)

FPS, LENGTH = 30, 25.0
rgb = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
s2l = lambda a: np.where(np.asarray(a) <= .04045, np.asarray(a) / 12.92, ((np.asarray(a) + .055) / 1.055) ** 2.4)
ORANGE, GREEN, BLUE = s2l(rgb('FF7518')), s2l(rgb('43D62C')), s2l(rgb('168BFF'))
TRIO = (ORANGE, GREEN, BLUE)

# ---- the timeline (seconds) ----------------------------------------------------------------------------------------------------
TORCH_T = [.45, 1.25, 1.62, 1.95, 2.24, 2.50, 2.73, 2.94, 3.13]          # the nine pairs, quicker and quicker
T_FLY, T_EYES, T_BACK, T_CIRC, T_STREAM, T_CORE_IN = 4.3, 5.55, 6.95, 7.9, 9.0, 10.75
T_MED, T_BREAK, T_FORGE, T_FEED, T_CLOSE = 11.2, 12.0, 14.45, 15.4, 16.3
T_GRIP, T_F, T_P, T_T, T_COVER, T_SWAP = 20.35, 21.75, 22.10, 22.45, 22.95, 23.80

# ---- layout ----------------------------------------------------------------------------------------------------------------------
TORCH_Y = [2.1 * k for k in range(9)]
TORCH_X, TORCH_Z = 4.35, 3.1
S_TOAD, SEAT = 1.9, np.array([0, 24.0, 2.88])
DAIS = 1.28
PK, PB = 8.0, np.array([0, 19.6, 3.2])                                      # the hero paddle: 8 x, its pommel here
PC = PB + np.array([0, 0, .206 * PK])
EYE_W = [SEAT + S_TOAD * np.array([s * .345, -.47, 1.625]) for s in (-1, 1)]
CHEST = SEAT + S_TOAD * np.array([0, -.30, .62])
CORE = np.array([0, 20.4, 5.2])
END_EYE, END_TGT, END_LENS = np.array([.52, -1.36, .62]), np.array([0, 0, .555]), 40.0       # the shop view every reveal ends on
Z0, YAW = .30, math.radians(15)
CELL, LINE, HALF, WALL = .15, .0065, 2.1, 2.8


def sstep(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def ease_io(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * t * (t * (t * 6 - 15) + 10)


def env(t, keys):
    if t <= keys[0][0]:
        return keys[0][1]
    for (t0, v0), (t1, v1) in zip(keys, keys[1:]):
        if t <= t1:
            return v0 + (v1 - v0) * float(sstep(t0, t1, t))
    return keys[-1][1]


def rnd(n, seed, d=None):
    r = np.random.default_rng(seed)
    return r.random(n) if d is None else r.random((n, d))


# ---- helpers ------------------------------------------------------------------------------------------------------------------------
def link(o):
    bpy.context.scene.collection.objects.link(o)
    return o


def mesh_obj(name, verts, faces, mat=None, smooth=False):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], [tuple(f) for f in faces])
    if mat:
        me.materials.append(mat)
    if smooth:
        me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    return link(bpy.data.objects.new(name, me))


def set_mesh(me, V, F, C=None, UV=None, smooth=False):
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
    me.polygons.foreach_set('loop_start', np.arange(0, F.size, F.shape[1], dtype=np.int32))
    if smooth:
        me.polygons.foreach_set('use_smooth', np.ones(len(F), bool))
    me.update(calc_edges=True)
    if C is not None:
        a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
        a.data.foreach_set('color', np.asarray(C, np.float32).ravel())
    if UV is not None:
        l = me.uv_layers.new(name='UVMap')
        l.data.foreach_set('uv', np.asarray(UV, np.float32)[F.ravel()].ravel())


def attr(me, name, kind, data):
    a = me.attributes.new(name, kind, 'POINT')
    a.data.foreach_set('vector' if kind == 'FLOAT_VECTOR' else 'value', np.asarray(data, np.float32).ravel())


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


def img(name, cs='sRGB'):
    i = bpy.data.images.load(os.path.join(TEX, name), check_existing=True)
    i.colorspace_settings.name = cs
    return i


class N(K18.N):
    def sep(self, v):
        n = self.new('ShaderNodeSeparateXYZ')
        self.l.new(v, n.inputs[0])
        return n.outputs

    def box(self, image, vec, scale, blend=.3):
        m = self.new('ShaderNodeMapping')
        m.inputs['Scale'].default_value = (scale,) * 3
        self.l.new(vec, m.inputs[0])
        t = self.new('ShaderNodeTexImage', projection='BOX', projection_blend=blend)
        t.image = image
        self.l.new(m.outputs[0], t.inputs[0])
        return t

    def attr(self, name):
        return self.new('ShaderNodeAttribute', attribute_name=name)


VALUES = {}                                                               # animated shader values by name -> nodes


def reg(m, *names):
    for n in names:
        VALUES.setdefault(n, []).append(m.node_tree.nodes[n].outputs[0])


def setv(name, v):
    for s in VALUES.get(name, ()):
        s.default_value = float(v)


# ---- materials ------------------------------------------------------------------------------------------------------------------------
def stone_mat(name, tex='stone', scale=.3, moss=.5, shell=False, wet=0.0, tint=(1, 1, 1)):
    """rock: box-projected colour + bump, moss on what faces up and in the hollows, the tomb's haze with distance"""
    m = bpy.data.materials.new(name)
    g = N(m)
    out = g.new('ShaderNodeOutputMaterial')
    p = g.new('ShaderNodeBsdfPrincipled')
    geo = g.new('ShaderNodeNewGeometry')
    if shell:
        vec, nz, ao = g.attr('Rest').outputs['Vector'], g.sep(g.attr('RestN').outputs['Vector'])[2], g.attr('AO').outputs['Fac']
    else:
        vec, nz, ao = geo.outputs['Position'], g.sep(geo.outputs['Normal'])[2], None
    col, hgt = g.box(img(tex + '_color.png'), vec, scale), g.box(img(tex + '_height.png', 'Non-Color'), vec, scale)
    big = g.box(img('stone_height.png', 'Non-Color'), vec, scale * .23)
    mos = g.box(img('moss_color.png'), vec, scale * 2.6)
    c = g.mix(1.0, col.outputs[0], g.mix(g.smooth(big.outputs[0], .25, .80), (.62, .64, .70, 1), (1.15, 1.10, 1.0, 1)), 'MULTIPLY')
    c = g.mix(1.0, c, (*tint, 1), 'MULTIPLY')
    if ao is not None:
        c = g.mix(1.0, c, g.mix(g.smooth(ao, .1, .9), (.22, .24, .24, 1), (1, 1, 1, 1)), 'MULTIPLY')
    want = g.math('ADD', g.math('MULTIPLY', nz, .34), g.math('MULTIPLY', big.outputs[0], .85))
    want = g.math('ADD', want, g.math('MULTIPLY', g.math('SUBTRACT', .6, hgt.outputs[0]), .45))
    if ao is not None:
        want = g.math('ADD', want, g.math('MULTIPLY', g.math('SUBTRACT', 1.0, ao), .30))
    mask = g.smooth(g.math('ADD', want, moss - .5), .56, .80)
    c = g.mix(mask, c, g.mix(1.0, mos.outputs[0], (1.25, 1.25, 1.0, 1), 'MULTIPLY'))
    rough = g.math('ADD', g.math('MULTIPLY', mask, .15), .80 - .42 * wet)
    if shell:
        fresh = g.attr('Inside').outputs['Fac']
        c = g.mix(fresh, c, (.10, .095, .085, 1))
    g.l.new(c, p.inputs['Base Color'])
    g.l.new(rough, p.inputs['Roughness'])
    h = g.math('ADD', g.math('MULTIPLY', hgt.outputs[0], g.math('SUBTRACT', 1.0, mask)), g.math('MULTIPLY', mask, g.math('ADD', .55, g.math('MULTIPLY', mos.outputs[1], .6))))
    b = g.new('ShaderNodeBump')
    b.inputs['Strength'].default_value = .85
    b.inputs['Distance'].default_value = (.13 if tex == 'block' else .07) * (.55 if shell else 1)
    g.l.new(h, b.inputs['Height'])
    g.l.new(b.outputs[0], p.inputs['Normal'])
    em, es = None, 0.0
    if shell:                                                             # the eyes burn, the cracks shine in the three colours
        rest = g.sep(vec)
        eye = [g.math('SUBTRACT', a, v) for a, v in ((g.math('ABSOLUTE', rest[0]), .315), (rest[2], 1.605))]
        er = g.math('SQRT', g.math('ADD', g.math('MULTIPLY', eye[0], eye[0]), g.math('MULTIPLY', eye[1], eye[1])))
        ball = [g.math('SUBTRACT', a, v) for a, v in ((g.math('ABSOLUTE', rest[0]), .345), (rest[1], -.47), (rest[2], 1.625))]
        br = g.math('SQRT', g.math('ADD', g.math('ADD', g.math('MULTIPLY', ball[0], ball[0]), g.math('MULTIPLY', ball[1], ball[1])), g.math('MULTIPLY', ball[2], ball[2])))
        on_ball = g.math('MULTIPLY', g.smooth(br, .276, .268), g.smooth(rest[1], -.45, -.52))
        ring = g.math('MULTIPLY', g.smooth(er, .170, .140), g.math('ADD', .16, g.math('MULTIPLY', g.smooth(er, .050, .085), .84)))
        eg = g.value('eyeglow', 0.0)
        eye_e = g.math('MULTIPLY', g.math('MULTIPLY', on_ball, ring), eg)
        soft = g.math('MULTIPLY', g.math('MULTIPLY', on_ball, g.smooth(er, .30, .10)), g.math('MULTIPLY', eg, .12))
        k = g.value('crack', 0.0)
        wide = g.math('MULTIPLY', k, g.math('ADD', .012, g.math('MULTIPLY', big.outputs[0], .050)))
        ck = g.math('MULTIPLY', g.smooth(g.attr('Crack').outputs['Fac'], wide, 0.0), g.smooth(k, .02, .2))
        tri = g.mix(g.smooth(rest[0], -.45, -.05), (*ORANGE, 1), g.mix(g.smooth(rest[0], .05, .45), (*BLUE, 1), (*GREEN, 1)))
        em = g.mix(g.math('MINIMUM', g.math('MULTIPLY', g.math('ADD', eye_e, soft), 20.0), 1.0), tri, (*(s2l((.45, 1, .35))), 1))
        es = g.math('ADD', g.math('MULTIPLY', g.math('ADD', eye_e, soft), 4.2), g.math('MULTIPLY', ck, 4.5))
        # the pupil carved into the stone eyeball
        c2 = g.mix(g.math('MULTIPLY', on_ball, g.smooth(er, .150, .130)), c, (.035, .035, .033, 1))
        g.l.new(c2, p.inputs['Base Color'])
        g.l.new(em, p.inputs['Emission Color'])
        g.l.new(es, p.inputs['Emission Strength'])
    cd = g.new('ShaderNodeCameraData')
    f = g.math('SUBTRACT', 1.0, g.math('EXPONENT', g.math('MULTIPLY', cd.outputs['View Distance'], -.021)))
    fog = g.new('ShaderNodeEmission')
    g.l.new(g.mix(g.smooth(g.sep(geo.outputs['Position'])[2], 1.0, 9.0), (.115, .062, .030, 1), (.030, .045, .060, 1)), fog.inputs[0])
    g.l.new(g.value('fog', 0.0), fog.inputs[1])
    mx = g.new('ShaderNodeMixShader')
    g.l.new(f, mx.inputs[0])
    g.l.new(p.outputs[0], mx.inputs[1])
    g.l.new(fog.outputs[0], mx.inputs[2])
    g.l.new(mx.outputs[0], out.inputs[0])
    reg(m, 'fog', *(('eyeglow', 'crack') if shell else ()))
    return m


def add_mat(name, image):
    """additive sprites: texture x vertex colour, the vertex alpha is the strength"""
    m = bpy.data.materials.new(name)
    g = N(m)
    out = g.new('ShaderNodeOutputMaterial')
    at = g.attr('Col')
    t = g.new('ShaderNodeTexImage')
    t.image = image
    em = g.new('ShaderNodeEmission')
    g.l.new(g.mix(1.0, at.outputs['Color'], t.outputs[0], 'MULTIPLY'), em.inputs[0])
    g.l.new(at.outputs['Alpha'], em.inputs[1])
    tr, ad = g.new('ShaderNodeBsdfTransparent'), g.new('ShaderNodeAddShader')
    g.l.new(em.outputs[0], ad.inputs[0])
    g.l.new(tr.outputs[0], ad.inputs[1])
    g.l.new(ad.outputs[0], out.inputs[0])
    m.surface_render_method = 'BLENDED'
    m.use_transparent_shadow = True
    return m


def circuit_mat():
    """light running along the traces: 'Ord' is when it arrives, 'prog' how far it has come"""
    m = bpy.data.materials.new('Circuit')
    g = N(m)
    out = g.new('ShaderNodeOutputMaterial')
    o, prog, boost, tm = g.attr('Ord').outputs['Fac'], g.value('prog', 0.0), g.value('circ', 1.0), g.value('ctime', 0.0)
    d = g.math('SUBTRACT', prog, o)
    on = g.smooth(d, 0.0, .012)
    head = g.math('EXPONENT', g.math('MULTIPLY', g.math('MAXIMUM', d, 0.0), -26.0))
    ph = g.math('FRACT', g.math('SUBTRACT', g.math('MULTIPLY', o, 2.2), g.math('MULTIPLY', tm, .75)))
    pulse = g.math('POWER', ph, 9.0)
    st = g.math('MULTIPLY', on, g.math('ADD', 1.5, g.math('ADD', g.math('MULTIPLY', head, 14.0), g.math('MULTIPLY', pulse, 5.0))))
    em = g.new('ShaderNodeEmission')
    col = g.attr('Col').outputs['Color']
    g.l.new(g.mix(g.math('MULTIPLY', head, .6), col, (1, 1, 1, 1)), em.inputs[0])
    g.l.new(g.math('MULTIPLY', st, boost), em.inputs[1])
    tr, ad = g.new('ShaderNodeBsdfTransparent'), g.new('ShaderNodeMixShader')
    g.l.new(on, ad.inputs[0])
    g.l.new(tr.outputs[0], ad.inputs[1])
    g.l.new(em.outputs[0], ad.inputs[2])
    g.l.new(ad.outputs[0], out.inputs[0])
    m.surface_render_method = 'BLENDED'
    reg(m, 'prog', 'circ', 'ctime')
    return m


def toad_mats():
    out_ = []
    for kind in ('body', 'eyes', 'band', 'logo'):
        m = bpy.data.materials.new('Toad_' + kind)
        g = N(m)
        out = g.new('ShaderNodeOutputMaterial')
        p = g.new('ShaderNodeBsdfPrincipled')
        col = g.attr('Col').outputs['Color']
        alpha = None
        if kind == 'eyes':
            rest = g.sep(g.attr('Rest').outputs['Vector'])
            dx, dz = g.math('SUBTRACT', g.math('ABSOLUTE', rest[0]), .305), g.math('SUBTRACT', rest[2], 1.60)
            r = g.math('SQRT', g.math('ADD', g.math('MULTIPLY', dx, dx), g.math('MULTIPLY', dz, dz)))
            c = g.mix(g.smooth(r, .128, .122), (.86, .85, .82, 1), g.mix(g.smooth(dz, -.02, -.13), (.004, .005, .010, 1), (.02, .10, .20, 1)))
            c = g.mix(g.smooth(r, .085, .078), c, (.002, .002, .003, 1))
            for hx, hz, hr in ((.04, .055, .030), (-.045, .03, .015)):        # painted glints, as on the paddle
                qx, qz = g.math('SUBTRACT', g.math('SUBTRACT', rest[0], hx), g.math('MULTIPLY', g.math('SIGN', rest[0]), .305)), g.math('SUBTRACT', dz, hz)
                q = g.math('SQRT', g.math('ADD', g.math('MULTIPLY', qx, qx), g.math('MULTIPLY', qz, qz)))
                c = g.mix(g.smooth(q, hr, hr - .006), c, (1, 1, 1, 1))
            col = c
            p.inputs['Roughness'].default_value = .12
        elif kind in ('band', 'logo'):
            t = g.new('ShaderNodeTexImage')
            t.image = img('fpt_%s.png' % kind)
            col, alpha = t.outputs[0], t.outputs[1]
            p.inputs['Roughness'].default_value = .5
        else:
            ao = g.attr('AO').outputs['Fac']
            col = g.mix(1.0, col, g.mix(ao, (.35, .33, .36, 1), (1, 1, 1, 1)), 'MULTIPLY')
            g.l.new(g.math('SUBTRACT', 1.0, g.attr('Gloss').outputs['Fac']), p.inputs['Roughness'])
            p.inputs['Subsurface Weight'].default_value = .06
            p.inputs['Subsurface Radius'].default_value = (.3, .5, .1)
        g.l.new(col, p.inputs['Base Color'])
        lw = g.new('ShaderNodeLayerWeight')
        lw.inputs[0].default_value = .35
        aura = g.value('aura', 0.0)
        g.l.new(g.mix(.10, (*s2l((.45, 1, .22)), 1), (1, 1, .8, 1)), p.inputs['Emission Color'])
        g.l.new(g.math('MULTIPLY', aura, g.math('ADD', g.math('MULTIPLY', lw.outputs['Facing'], 1.6), .12)), p.inputs['Emission Strength'])
        # dissolving into light: noise threshold
        dis = g.value('dissolve', 0.0)
        nz = g.box(img('stone_height.png', 'Non-Color'), g.attr('Rest').outputs['Vector'], .9)
        keep = g.smooth(g.math('SUBTRACT', nz.outputs[0], g.math('MULTIPLY', dis, 1.3)), -.06, -.02)
        a = keep if alpha is None else g.math('MULTIPLY', keep, alpha)
        g.l.new(a, p.inputs['Alpha'])
        g.l.new(p.outputs[0], out.inputs[0])
        m.surface_render_method = 'DITHERED'
        reg(m, 'aura', 'dissolve')
        out_.append(m)
    return out_


def wood_mat(name, col, rough=.8, metal=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value = (*col, 1)
    p.inputs['Roughness'].default_value, p.inputs['Metallic'].default_value = rough, metal
    return m


# ---- stone building blocks ---------------------------------------------------------------------------------------------------------------
class Build:
    """collects many little meshes into one"""
    def __init__(self):
        self.V, self.F = [], []

    def add(self, V, F):
        o = len(self.V)
        self.V += [tuple(v) for v in V]
        self.F += [tuple(i + o for i in f) for f in F]

    def box(self, c, h, bev=.05, shear=0.0, rotz=0.0, taper=1.0):
        """chamfered box: centre, half sizes; shear along x with height, taper of the top"""
        V, idx = [], {}
        for i, sx in enumerate((-1, 1)):
            for j, sy in enumerate((-1, 1)):
                for k, sz in enumerate((-1, 1)):
                    for a in range(3):                                    # the corner pulled back along two axes
                        d = [h[0] * sx, h[1] * sy, h[2] * sz]
                        for b in range(3):
                            if b != a:
                                d[b] -= bev * (sx, sy, sz)[b]
                        idx[(i, j, k, a)] = len(V)
                        V.append(d)
        F = []
        for a in range(3):
            b, e = [x for x in range(3) if x != a]
            for s in (0, 1):
                q = []
                for u, w in ((0, 0), (1, 0), (1, 1), (0, 1)):
                    key = [0, 0, 0]
                    key[a], key[b], key[e] = s, u, w
                    q.append(idx[(*key, a)])
                F.append(q)
            for u in (0, 1):                                              # the edges along axis a
                for w in (0, 1):
                    k0, k1 = [0, 0, 0], [0, 0, 0]
                    k0[b], k0[e], k1[b], k1[e] = u, w, u, w
                    k1[a] = 1
                    F.append([idx[(*k0, b)], idx[(*k1, b)], idx[(*k1, e)], idx[(*k0, e)]])
        for i in (0, 1):
            for j in (0, 1):
                for k in (0, 1):
                    F.append([idx[(i, j, k, a)] for a in range(3)])
        cz, sz = math.cos(rotz), math.sin(rotz)
        out = []
        for x, y, z in V:
            t = 1 + (taper - 1) * (z / h[2] * .5 + .5)
            x, y = x * t + shear * z, y * t
            out.append((c[0] + x * cz - y * sz, c[1] + x * sz + y * cz, c[2] + z))
        # windings: make every face look away from the centre
        ctr = np.mean(out, 0)
        G = []
        for f in F:
            p = np.array([out[i] for i in f])
            n = np.cross(p[1] - p[0], p[2] - p[0])
            G.append(f if n @ (p.mean(0) - ctr) > 0 else f[::-1])
        self.add(out, G)

    def revolve(self, c, prof, seg=16, axis='z'):
        V, F = [], []
        for r, z in prof:
            for i in range(seg):
                a = 2 * math.pi * i / seg
                v = (r * math.cos(a), r * math.sin(a), z)
                if axis == 'y':
                    v = (v[0], -v[2], v[1])
                V.append((c[0] + v[0], c[1] + v[1], c[2] + v[2]))
        for j in range(len(prof) - 1):
            for i in range(seg):
                a, b = j * seg + i, j * seg + (i + 1) % seg
                F.append((a, b, b + seg, a + seg))
        self.add(V, F)

    def obj(self, name, mat, smooth=False):
        return mesh_obj(name, self.V, self.F, mat, smooth)


def build_tomb(S):
    r = np.random.default_rng(7)
    rock, block, floor = stone_mat('Rock', 'stone', .34, .47), stone_mat('Masonry', 'block', .22, .52), stone_mat('Floor', 'block', .30, .46, wet=.55, tint=(.75, .76, .78))
    mossy = stone_mat('MossRock', 'stone', .5, .86)
    objs = []
    # shell: floor, walls, vault, back wall
    n = 24
    V = [(-6.8, -14, 0), (6.8, -14, 0), (6.8, 28, 0), (-6.8, 28, 0)]
    objs.append(mesh_obj('Floor', V, [(0, 1, 2, 3)], floor))
    Vv, Fv = [], []
    for j, y in enumerate((-14, 28)):
        Vv += [(6.6, y, 0)] + [(6.6 * math.cos(a), y, 7.2 + 5.4 * math.sin(a)) for a in np.linspace(0, math.pi, n)] + [(-6.6, y, 0)]
    m_ = n + 2
    for i in range(m_ - 1):
        Fv.append((i, i + 1, m_ + i + 1, m_ + i))
    objs.append(mesh_obj('Vault', Vv, Fv, block))
    objs.append(mesh_obj('BackWall', [(-7, 27.6, 0), (7, 27.6, 0), (7, 27.6, 13), (-7, 27.6, 13)], [(0, 1, 2, 3)], block))
    b = Build()
    # the path: worn slabs down the middle, kerbs
    y = -9.0
    while y < 17.3:
        L = r.uniform(1.0, 1.7)
        for x0 in (-1.02, 1.02):
            b.box((x0 + r.normal() * .015, y + L / 2, .03 + r.normal() * .012), (.98, L / 2 - .03, .07), .035, rotz=r.normal() * .006)
        for x0 in (-2.25, 2.25):
            b.box((x0, y + L / 2 + .1, .09 + r.normal() * .015), (.16, L / 2 - .02, .13), .04)
        y += L
    # pillars, capitals, arches
    for k, py in enumerate([-4.2, -2.1] + TORCH_Y + [18.9, 21.0]):
        for sx in (-1, 1):
            px = 5.25 * sx
            b.box((px, py, .28), (.66, .66, .28), .06)
            b.box((px, py, .66), (.54, .54, .12), .05)
            b.box((px, py, 6.62), (.56, .56, .14), .05)
            b.box((px, py, 6.95), (.70, .70, .22), .07)
        n_ = 15
        for i in range(n_):                                              # voussoirs
            a0, a1 = math.pi * i / n_, math.pi * (i + 1) / n_
            q = []
            for yy in (py - .42, py + .42):
                for (rx, rz), a in (((5.95, 5.35), a0), ((5.95, 5.35), a1), ((4.95, 4.45), a1), ((4.95, 4.45), a0)):
                    aa = a0 + .012 if a == a0 else a1 - .012
                    q.append((rx * math.cos(aa), yy, 7.15 + rz * math.sin(aa)))
            b.add(q, [(0, 1, 2, 3), (7, 6, 5, 4), (3, 2, 6, 7), (0, 3, 7, 4), (1, 0, 4, 5), (2, 1, 5, 6)])
    for sx in (-1, 1):
        b.box((5.25 * sx, 8, 7.24), (.50, 14, .10), .04)
    shafts = Build()
    for py in [-4.2, -2.1] + TORCH_Y + [18.9, 21.0]:
        for sx in (-1, 1):
            shafts.revolve((5.25 * sx, py, 0), [(.52, .76), (.50, .9), (.44, 1.0), (.42, 3.4), (.50, 3.5), (.50, 3.75), (.42, 3.85), (.40, 6.2), (.48, 6.35), (.52, 6.5)], 12)
    objs.append(shafts.obj('Shafts', rock, True))
    # dais, throne
    for i in range(4):
        w, y0 = 4.5 - .42 * i, 17.9 + .55 * i
        x = -w
        while x < w - .05:                                                # steps in separate blocks
            L = min(r.uniform(1.0, 1.7), w - x)
            b.box((x + L / 2, (y0 + 27) / 2, .32 * i + .16 + r.normal() * .006), (L / 2 - .008, (27 - y0) / 2, .16), .045)
            x += L
    Y = 24.0
    b.box((0, Y + .40, 2.04), (1.22, 1.06, .76), .07)                        # seat
    for sx in (-1, 1):
        b.box((1.62 * sx, Y + .12, 2.28), (.40, 1.28, 1.00), .07)
        b.box((1.62 * sx, Y + .02, 3.35), (.47, 1.40, .09), .05)              # arm rests
        b.revolve((1.62 * sx, Y - 1.36, 3.10), [(0, .04), (.30, .04), (.36, 0), (.36, -.14)], 18, 'y')
        b.box((2.45 * sx, Y + 1.35, 5.3), (.36, .46, 4.0), .07)               # posts of the back
        b.box((2.45 * sx, Y + 1.35, 9.45), (.46, .56, .16), .06)
        b.box((2.45 * sx, Y + 1.35, 10.0), (.30, .36, .42), .05, taper=.25)
    b.box((0, Y + 1.40, 5.1), (2.15, .38, 3.9), .08)                           # back
    b.box((0, Y + 1.30, 9.25), (2.15, .44, .30), .08)
    b.box((0, Y + 1.34, 9.85), (1.55, .42, .32), .07)
    b.box((0, Y + 1.36, 10.42), (.95, .40, .28), .07)
    for z in (3.9, 4.0):
        b.box((0, Y + 1.0, 8.75), (1.75, .04, .06), .02)
    # the mark carved on the crown of the throne: three slanted tiles
    for x, hz in ((-.78, .38), (0, .56), (.78, .38)):
        b.box((x, Y + .86, 8.40 + .75), (.34, .10, hz), .05, shear=.20)
    # a great ring on the wall behind
    b2 = Build()
    for R0, R1, d in ((4.9, 5.35, .22), (4.1, 4.25, .14)):
        b2.revolve((0, 27.6, 7.0), [(R0, 0), (R0, d), (R1, d), (R1, 0)], 56, 'y')
    b2.obj('WallRing', rock)
    # rubble along the walls
    for i in range(110):
        s = r.uniform(.06, .24) * (1 if r.random() < .8 else 1.8)
        sx = r.choice([-1, 1])
        x = sx * r.uniform(2.7, 6.2)
        yy = r.uniform(-6, 17.4)
        if abs(abs(x) - 5.25) < .75 and r.random() < .7:
            x = sx * r.uniform(2.6, 4.3)
        b.box((x, yy, s * .5), (s * r.uniform(.7, 1.3), s * r.uniform(.7, 1.3), s * .6), s * .28, rotz=r.uniform(0, 3), taper=r.uniform(.6, .95))
    objs.append(b.obj('Stones', rock))
    # moss: soft cushions on ledges, step edges and at the foot of things
    mb = Build()

    def cushion(c, rad, hgt, seed):
        rr = np.random.default_rng(seed)
        ph = rr.uniform(0, 6.28, 6)
        prof = [(1.0, 0.0), (.93, .45), (.70, .80), (.38, .97), (.02, 1.0)]
        seg = 11
        V, F = [], []
        for q, z in prof:
            for i in range(seg):
                a = 2 * math.pi * i / seg
                w = 1 + .18 * math.sin(2 * a + ph[0]) + .14 * math.sin(3 * a + ph[1]) + .08 * math.sin(5 * a + ph[2])
                V.append((c[0] + rad * q * w * math.cos(a), c[1] + rad * q * w * math.sin(a), c[2] + hgt * z * (1 + .12 * math.sin(4 * a + ph[3]))))
        for j in range(len(prof) - 1):
            for i in range(seg):
                a, d = j * seg + i, j * seg + (i + 1) % seg
                F.append((a, d, d + seg, a + seg))
        mb.add(V, F)

    for i in range(230):
        k = r.random()
        if k < .30:
            py, sx = r.choice(TORCH_Y + [18.9, -2.1]), r.choice([-1, 1])
            a = r.uniform(0, 6.28)
            c = (5.25 * sx + .85 * math.cos(a), py + .85 * math.sin(a), 0)
            cushion(c, r.uniform(.10, .34), r.uniform(.04, .13), i)
        elif k < .52:
            cushion((r.choice([-1, 1]) * r.uniform(2.3, 6.2), r.uniform(-5, 17.5), 0), r.uniform(.10, .38), r.uniform(.03, .09), i)
        elif k < .82:
            s = r.integers(0, 4)
            w = 4.4 - .42 * s
            cushion((r.choice([-1, 1]) * r.uniform(.8, w), 17.95 + .55 * s + r.uniform(0, .30), .32 * (s + 1)), r.uniform(.08, .26), r.uniform(.03, .09), i)
        elif k < .93:
            sx = r.choice([-1, 1])
            cushion((sx * r.uniform(1.25, 2.0), Y + r.uniform(-1.2, 1.0), 3.44), r.uniform(.07, .18), r.uniform(.03, .07), i)
        else:
            cushion((r.uniform(-2.0, 2.0), Y + r.uniform(.95, 1.5), 9.56 if r.random() < .5 else 10.16), r.uniform(.10, .26), r.uniform(.05, .10), i)
    objs.append(mb.obj('Moss', mossy, True))
    # vines hanging from the arches and down the throne
    vb = Build()
    for i in range(26):
        if i < 19:
            py = r.choice(TORCH_Y + [18.9]) + r.uniform(-.4, .4)
            a = r.uniform(.12, .34) * math.pi
            a = a if r.random() < .5 else math.pi - a
            x, z, L = 4.95 * math.cos(a), 7.15 + 4.45 * math.sin(a), r.uniform(1.2, 3.8)
        else:
            x, py, z, L = r.uniform(-2.6, 2.6), Y + .88, r.uniform(8.2, 9.6), r.uniform(1.2, 3.4)
        m1, ph = int(L / .13), r.uniform(0, 6)
        for j in range(m1):
            zz = z - j * .13
            xx, yy = x + .10 * math.sin(j * .35 + ph), py + .07 * math.cos(j * .28 + ph) - (.04 if i >= 19 else 0)
            s = r.uniform(.07, .13) * (1 - .4 * j / m1)
            a = r.uniform(0, 6.28)
            dx, dy = math.cos(a) * s, math.sin(a) * s
            vb.add([(xx, yy, zz), (xx + dx - dy * .45, yy + dy + dx * .45, zz - s * .5), (xx + 1.7 * dx, yy + 1.7 * dy, zz - s * 1.2), (xx + dx + dy * .45, yy + dy - dx * .45, zz - s * .5)], [(0, 1, 2, 3)])
            vb.add([(xx - .012, yy, zz + .07), (xx + .012, yy, zz + .07), (xx + .012, yy, zz - .07), (xx - .012, yy, zz - .07)], [(0, 1, 2, 3)])
    leaf = stone_mat('Leaf', 'stone', .8, 1.3)
    objs.append(vb.obj('Vines', leaf))
    # torches: one mesh, eighteen instances
    tb = Build()
    tb.box((.30, 0, -.55), (.34, .05, .05), .015)
    tb.box((.58, 0, -.55), (.06, .16, .26), .02)
    tb.revolve((0, 0, 0), [(.05, -1.05), (.065, -1.0), (.085, -.18), (.10, -.12)], 10)
    tb.revolve((0, 0, 0), [(.10, -.20), (.19, -.06), (.22, .06), (.20, .07), (.15, -.02), (.0, -.02)], 14)
    tb.revolve((0, 0, 0), [(.075, -.62), (.115, -.60), (.115, -.50), (.075, -.48)], 12)
    iron = wood_mat('Iron', (.035, .028, .022), .55, .6)
    to = tb.obj('Torch', iron, False)
    S['torch_pos'] = []
    for k, y in enumerate(TORCH_Y):
        for s in (-1, 1):
            o = to if (k, s) == (0, -1) else link(bpy.data.objects.new('Torch', to.data))
            o.location = (TORCH_X * s, y, TORCH_Z)
            o.rotation_euler = (0, math.radians(-9) * s, 0 if s > 0 else math.pi)
            S['torch_pos'].append((k, s, np.array([TORCH_X * s - .02 * s, y, TORCH_Z + .10])))
    return objs


# ---- circuit traces -----------------------------------------------------------------------------------------------------------------------
def build_circuits():
    r = np.random.default_rng(4)
    V, F, C, O = [], [], [], []

    def strip(P, nrm, col, o0, o1, w=.035):
        """a flat ribbon along the 3D polyline P lying on a surface of normal nrm"""
        P = np.array(P, float)
        seg = np.linalg.norm(np.diff(P, axis=0), axis=1)
        s = np.concatenate([[0], np.cumsum(seg)]) / max(seg.sum(), 1e-6)
        for i in range(len(P) - 1):
            d = (P[i + 1] - P[i]) / max(seg[i], 1e-6)
            side = np.cross(d, nrm)
            q = len(V)
            a, b = P[i] - d * w * .4, P[i + 1] + d * w * .4
            V.extend([a - side * w, a + side * w, b + side * w, b - side * w])
            F.append((q, q + 1, q + 2, q + 3))
            C.extend([(*col, 1)] * 4)
            oo = [o0 + (o1 - o0) * s[i], o0 + (o1 - o0) * s[i + 1]]
            O.extend([oo[0], oo[0], oo[1], oo[1]])

    def via(c, u, v, col, o, rad=.10):
        n = 14
        q = len(V)
        for i in range(n):
            a = 2 * math.pi * i / n
            for rr in (rad, rad * .55):
                V.append(np.array(c) + np.array(u) * rr * math.cos(a) + np.array(v) * rr * math.sin(a))
                C.append((*col, 1))
                O.append(o)
        for i in range(n):
            a, b = q + 2 * i, q + 2 * ((i + 1) % n)
            F.append((a, b, b + 1, a + 1))

    # the floor, the steps and the dais, unrolled: path length s -> (y, z, normal)
    prof = [(-2, .130), (17.9, .130)]
    for i in range(4):
        y0 = 17.9 + .55 * i
        prof += [(y0 - .016, .32 * (i + 1) + .018), (y0 + .55 if i < 3 else 23.2, .32 * (i + 1) + .018)]
    prof[1] = (17.884, .130)
    prof = np.array(prof)
    pl = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(prof, axis=0), axis=1))])

    def lift(xs, ss):
        """2D points (x, s) -> 3D pieces split at the corners of the profile"""
        out = []
        for (x0, s0), (x1, s1) in zip(zip(xs, ss), zip(xs[1:], ss[1:])):
            cuts = [s0] + [c for c in pl if s0 < c < s1] + [s1]
            for a, b in zip(cuts, cuts[1:]):
                f = lambda q: x0 + (x1 - x0) * (q - s0) / max(s1 - s0, 1e-6)
                pa = (f(a), np.interp(a, pl, prof[:, 0]), np.interp(a, pl, prof[:, 1]))
                pb = (f(b), np.interp(b, pl, prof[:, 0]), np.interp(b, pl, prof[:, 1]))
                mid = (a + b) / 2
                j = np.searchsorted(pl, mid) - 1
                dy, dz = prof[j + 1] - prof[j]
                out.append((pa, pb, np.array([0, -dz, dy]) / math.hypot(dy, dz), a, b))
        return out

    S1 = pl[-1]
    lanes = [(-3.7, ORANGE, -1.7), (-3.1, ORANGE, -1.35), (-2.6, ORANGE, -.95), (-1.75, ORANGE, -.75), (3.7, GREEN, 1.7), (3.1, GREEN, 1.35), (2.6, GREEN, .95), (1.75, GREEN, .75),
             (-.95, BLUE, -.5), (-.3, BLUE, -.22), (.35, BLUE, .2), (1.0, BLUE, .5)]
    for i, (x0, col, x1) in enumerate(lanes):
        s = r.uniform(2.5, 9.0)
        xs, ss = [x0], [s]
        x = x0
        while s < S1 - 2.4:
            s += r.uniform(.8, 2.4)
            xs.append(x); ss.append(s)
            if s < 18.5 and r.random() < .75:
                dx = r.choice([-1, 1]) * r.uniform(.25, .55)
                if abs(x + dx - x0) > .62 or (abs(x0) > 2 and abs(x + dx) < 1.4):
                    dx = -dx
                x += dx
                s += abs(dx)
                xs.append(x); ss.append(s)
        s = max(s, 22.6)
        xs.append(x); ss.append(s)
        dx = x1 - x
        xs.append(x1); ss.append(min(s + abs(dx), S1 - .4))
        xs.append(x1); ss.append(S1)
        smin = ss[0]
        for pa, pb, n, a, b in lift(xs, ss):
            o0, o1 = (a - smin) / (S1 - smin), (b - smin) / (S1 - smin)
            strip([pa, pb], n, col, o0 * .85, o1 * .85, .034)
        y, z = np.interp(ss[0], pl, prof[:, 0]), np.interp(ss[0], pl, prof[:, 1])
        via((x0, y - .12, z), (1, 0, 0), (0, 1, 0), col, 0, .13)
        for _ in range(2):                                                # side branches with a via
            j = r.integers(0, len(xs) - 1)
            sm = .5 * (ss[j] + ss[j + 1])
            if sm > 18:
                continue
            xm = .5 * (xs[j] + xs[j + 1])
            sd = r.choice([-1, 1])
            L = r.uniform(.3, .7)
            o = (sm - smin) / (S1 - smin) * .85
            for pa, pb, n, a, b in lift([xm + sd * (L + .4), xm + sd * .4, xm], [sm - .4, sm - .4, sm]):
                strip([pa, pb], n, col, max(o - .12, 0), o, .024)
            y, z = np.interp(sm - .4, pl, prof[:, 0]), np.interp(sm - .4, pl, prof[:, 1])
            via((xm + sd * (L + .48), y, z), (1, 0, 0), (0, 1, 0), col, max(o - .13, 0), .085)

    # the wall behind and the back of the throne: traces running in from the edges (x, z)
    def wall(y, starts, w):
        for (x0, z0), col, (x1, z1) in starts:
            pts = [(x0, z0)]
            x, z = x0, z0
            horiz = abs(x1 - x0) > abs(z1 - z0)
            for k in range(2):
                if horiz:
                    L = (x1 - x) * r.uniform(.25, .45)
                    x += L
                    pts.append((x, z))
                    dz = (z1 - z) * (.6 if k == 0 else 1)
                    x += math.copysign(min(abs(dz), abs(x1 - x)), x1 - x)
                    z += dz
                else:
                    z += (z1 - z) * r.uniform(.25, .45)
                    pts.append((x, z))
                    dx = (x1 - x) * (.6 if k == 0 else 1)
                    z += math.copysign(min(abs(dx), abs(z1 - z)), z1 - z)
                    x += dx
                pts.append((x, z))
            pts.append((x1, z1))
            P = [(a, y, c) for a, c in pts]
            strip(P, np.array([0, -1., 0]), col, .05 + .2 * r.random(), .95, w)
            via(P[0], (1, 0, 0), (0, 0, 1), col, .04, w * 3)

    st = []
    for z in (2.6, 4.0, 5.4, 6.8, 8.2):
        st += [((-6.3, z + r.uniform(-.4, .4)), ORANGE, (-2.85, 4.0 + (z - 5.4) * .6)), ((6.3, z + r.uniform(-.4, .4)), GREEN, (2.85, 4.0 + (z - 5.4) * .6))]
    for x in (-3.4, -2.0, -.6, .6, 2.0, 3.4):
        st.append(((x, 12.3 - abs(x) * .3), BLUE, (x * .55, 10.2 - abs(x) * .3)))
    wall(27.52, st, .045)
    st = []
    for z in (4.2, 5.1, 6.0, 6.9):
        st += [((-2.05, z), ORANGE, (-1.0, 5.2 + (z - 5.4) * .5)), ((2.05, z), GREEN, (1.0, 5.2 + (z - 5.4) * .5))]
    for x in (-1.5, -.5, .5, 1.5):
        st.append(((x, 8.55), BLUE, (x * .7, 7.2)))
    wall(24.0 + 1.40 - .38 - .012, st, .026)
    o = mesh_obj('Circuits', V, F, circuit_mat())
    ca = o.data.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    ca.data.foreach_set('color', np.array(C, np.float32).ravel())
    attr(o.data, 'Ord', 'FLOAT', O)
    return o


# ---- camera-facing sprites and ribbons, rebuilt every frame ------------------------------------------------------------------------------------
class Cards:
    def __init__(self, cam):
        self.R = np.array(cam.matrix_world.to_3x3())
        self.eye = np.array(cam.matrix_world.translation)
        self.q, self.f, self.r = [], [], []

    CELL = {'glow': (0, 0), 'star': (1, 0), 'ring': (0, 1), 'puff': (1, 1)}

    def add(self, pos, size, col, inten, cell='glow', ang=None, aspect=1.0):
        """pos (n, 3), size, colour (3 or n, 3), strength"""
        pos = np.atleast_2d(np.asarray(pos, float))
        n = len(pos)
        size, inten = np.broadcast_to(np.asarray(size, float), n), np.broadcast_to(np.asarray(inten, float), n)
        ok = (inten > 1e-3) & (size > 1e-4)
        if not ok.any():
            return
        col = np.broadcast_to(np.asarray(col, float), (n, 3))
        ang = np.zeros(n) if ang is None else np.broadcast_to(np.asarray(ang, float), n)
        aspect = np.broadcast_to(np.asarray(aspect, float), n)
        self.q.append((pos[ok], size[ok], col[ok], inten[ok], ang[ok], aspect[ok], self.CELL[cell]))

    def mesh(self):
        if not self.q:
            return np.zeros((0, 3)), np.zeros((0, 4), int), np.zeros((0, 4)), np.zeros((0, 2))
        V, C, UV = [], [], []
        X, Y = self.R[:, 0], self.R[:, 1]
        for p, s, c, i, a, asp, (cx, cy) in self.q:
            ca, sa = np.cos(a), np.sin(a)
            for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                du, dv = u * s * asp, v * s
                x, y = du * ca - dv * sa, du * sa + dv * ca
                V.append(p + X[None] * x[:, None] + Y[None] * y[:, None])
                C.append(np.concatenate([c, i[:, None]], 1))
                UV.append(np.repeat([[(cx + .5 + .498 * u) / 2, 1 - (cy + .5 - .498 * v) / 2]], len(p), 0))
        V2, C2, U2 = [], [], []
        k = 0
        for p, *_ in self.q:                                              # reorder to quads
            V2.append(np.stack(V[k:k + 4], 1).reshape(-1, 3))
            C2.append(np.stack(C[k:k + 4], 1).reshape(-1, 4))
            U2.append(np.stack(UV[k:k + 4], 1).reshape(-1, 2))
            k += 4
        V = np.concatenate(V2)
        return V, np.arange(len(V)).reshape(-1, 4), np.concatenate(C2), np.concatenate(U2)

    def flame(self, pos, w, h, inten, frame, lean=0.0):
        """a flame standing on pos: billboard round the vertical"""
        d = np.array([self.eye[0] - pos[0], self.eye[1] - pos[1], 0])
        d /= np.linalg.norm(d) + 1e-6
        side = np.array([-d[1], d[0], 0])
        fx, fy = int(frame) % 8, (int(frame) // 8) % 4
        for u, v in ((-1, 0), (1, 0), (1, 1), (-1, 1)):
            self.f.append((np.array(pos) + side * u * w + np.array([0, 0, 1]) * h * v + side * lean * v, (fx + .5 + .49 * u) / 8, 1 - (fy + 1 - v * .985 - .005) / 4, inten))

    def flame_mesh(self):
        if not self.f:
            return np.zeros((0, 3)), np.zeros((0, 4), int), np.zeros((0, 4)), np.zeros((0, 2))
        V = np.array([q[0] for q in self.f])
        return V, np.arange(len(V)).reshape(-1, 4), np.array([(1, 1, 1, q[3]) for q in self.f]), np.array([q[1:3] for q in self.f])

    def ribbon(self, P, w, col, inten, u0=0.0, du=1.0):
        """a band of energy along P (n, 3), half width w (n), strength (n)"""
        P = np.asarray(P, float)
        n = len(P)
        if n < 2:
            return
        w, inten = np.broadcast_to(w, n), np.broadcast_to(inten, n)
        T = np.gradient(P, axis=0)
        T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9
        E = self.eye[None] - P
        side = np.cross(T, E)
        side /= np.linalg.norm(side, axis=1, keepdims=True) + 1e-9
        s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
        self.r.append((P - side * w[:, None], P + side * w[:, None], np.broadcast_to(np.asarray(col, float), (n, 3)), inten, u0 + s * du))

    def ribbon_mesh(self):
        V, F, C, UV = [], [], [], []
        o = 0
        for a, b, c, i, u in self.r:
            n = len(a)
            V.append(np.stack([a, b], 1).reshape(-1, 3))
            cc = np.concatenate([c, i[:, None]], 1)
            C.append(np.repeat(cc, 2, 0))
            UV.append(np.stack([np.repeat(u, 2), np.tile([0.02, .98], n)], 1))
            j = np.arange(n - 1) * 2 + o
            F.append(np.stack([j, j + 1, j + 3, j + 2], 1))
            o += 2 * n
        if not V:
            return np.zeros((0, 3)), np.zeros((0, 4), int), np.zeros((0, 4)), np.zeros((0, 2))
        return np.concatenate(V), np.concatenate(F), np.concatenate(C), np.concatenate(UV)


# ---- the toad ------------------------------------------------------------------------------------------------------------------------------------
BONES = ['hips', 'spine', 'head', 'uarmL', 'uarmR', 'farmL', 'farmR', 'thighL', 'thighR', 'shinL', 'shinR']
PARENT = {'spine': 'hips', 'head': 'spine', 'uarmL': 'spine', 'uarmR': 'spine', 'farmL': 'uarmL', 'farmR': 'uarmR', 'thighL': 'hips', 'thighR': 'hips', 'shinL': 'thighL', 'shinR': 'thighR'}
PIVOT = {'hips': (0, .05, .12), 'spine': (0, .05, .30), 'head': (0, .06, .98), 'uarmL': (-.47, .03, .76), 'uarmR': (.47, .03, .76), 'farmL': (-.79, -.04, .40),
         'farmR': (.79, -.04, .40), 'thighL': (-.23, .02, .17), 'thighR': (.23, .02, .17), 'shinL': (-.41, -.56, .12), 'shinR': (.41, -.56, .12)}


def pose(spine=0, head=0, ua=(0, 0, 0), fa=(0, 0, 0), th=0, sh=0, twist=0, headz=0):
    """angles in degrees for the right side, mirrored on the left"""
    return np.array([spine, head, *ua, *fa, th, sh, twist, headz], float)


POSES = [(T_BREAK, pose()), (T_BREAK + .30, pose(12, 12, (14, 0, 0), (6, 0, 0))), (T_BREAK + .92, pose(-5, -7, (6, -62, 0), (0, 0, 78), 77, -73)),
         (T_BREAK + 1.25, pose(-4, -5, (6, -58, 0), (0, 0, 74), 75, -72)), (T_BREAK + 1.72, pose(22, -6, (30, -16, 0), (-14, 0, -8), 46, -62)),
         (T_BREAK + 2.10, pose(20, -4, (32, -16, 0), (-16, 0, -10), 45, -62)), (T_BREAK + 2.32, pose(4, -10, (-34, 0, -8), (-18, 0, -42), 66, -68)),
         (T_FORGE + .06, pose(-5, -4, (2, -74, 0), (0, 0, 74), 78, -74)), (T_FORGE + .5, pose(-3, -1, (2, -66, 0), (0, 0, 76), 75, -72)),
         (T_FEED, pose(-3, -1, (2, -67, 0), (0, 0, 76), 75, -72)), (T_FEED + .45, pose(-6, -6, (2, -80, 0), (0, 0, 70), 78, -74)), (99, pose(-6, -6, (2, -80, 0), (0, 0, 70), 78, -74))]


def pose_at(t):
    if t <= POSES[0][0]:
        return POSES[0][1]
    for (t0, a), (t1, b) in zip(POSES, POSES[1:]):
        if t <= t1:
            return a + (b - a) * float(ease_io(t0, t1, t))
    return POSES[-1][1]


def rot3(rx, ry, rz):
    return np.array((Matrix.Rotation(math.radians(rz), 3, 'Z') @ Matrix.Rotation(math.radians(ry), 3, 'Y') @ Matrix.Rotation(math.radians(rx), 3, 'X')))


def skin(t, D):
    """linear blend skinning of the living toad, feet planted on the dais"""
    p = pose_at(t)
    br = 1.2 * math.sin(t * 5.0)
    strain = float(sstep(T_BREAK + 1.5, T_BREAK + 1.8, t) * sstep(T_BREAK + 2.3, T_BREAK + 2.15, t))
    sk = strain * 1.2
    R = {'hips': np.eye(3), 'spine': rot3(p[0] + br * .6 + sk * math.sin(t * 61), 0, p[10] + sk * .7 * math.sin(t * 53)), 'head': rot3(p[1] - br * .5, 0, p[11] + sk * math.sin(t * 47 + 1))}
    for s, sg in (('R', 1), ('L', -1)):
        R['uarm' + s] = rot3(p[2], p[3] * sg, p[4] * sg)
        R['farm' + s] = rot3(p[5], p[6] * sg, p[7] * sg)
        R['thigh' + s] = rot3(p[8], 0, 0)
        R['shin' + s] = rot3(p[9], 0, 0)
    M = {}
    for b in BONES:
        pv = np.array(PIVOT[b])
        L = np.eye(4)
        L[:3, :3] = R[b]
        L[:3, 3] = pv - R[b] @ pv
        M[b] = (M[PARENT[b]] @ L) if b in PARENT else L
    foot = np.array([.46, -.78, -.83, 1.])
    moved = .5 * ((M['shinR'] @ foot)[:3] + (M['shinL'] @ (foot * [-1, 1, 1, 1]))[:3])
    shift = np.array([0, foot[1], foot[2]]) - moved
    shift[0] = 0
    for b in BONES:
        M[b] = M[b].copy()
        M[b][:3, 3] += shift
    Vh = np.concatenate([D['toad_V'], np.ones((len(D['toad_V']), 1), np.float32)], 1)
    out = np.zeros((len(Vh), 3))
    for i, b in enumerate(BONES):
        w = D['toad_W'][:, i]
        k = w > 1e-4
        out[k] += (Vh[k] @ M[b][:3].T) * w[k, None]
    # the tails of the headband stream in the energy
    tl = np.clip((-.62 - D['toad_V'][:, 0]) / .7, 0, 1) * (D['toad_V'][:, 2] > 1.6)
    out[:, 2] += tl * (.10 * np.sin(t * 9 - tl * 4))
    out[:, 1] += tl * (.08 * np.sin(t * 7 - tl * 3))
    return out, M


_slow_x = np.linspace(0, 6, 1201)
_slow_v = np.where(_slow_x < .10, 1.0, 1.0)
_slow_v = np.interp(_slow_x, [0, .16, .24, .62, .95, 6], [1.35, 1.35, .22, .22, 1.0, 1.0])
_slow_s = np.concatenate([[0], np.cumsum((_slow_v[1:] + _slow_v[:-1]) / 2 * np.diff(_slow_x))])
slow = lambda x: np.interp(x, _slow_x, _slow_s)                             # seconds since the break -> seconds of flight (slow motion)


class Shell:
    """the statue: stone shards that hold together, tremble, then burst"""
    def __init__(self, D):
        self.V, self.S = D['shell_V'].astype(float), D['shell_S']
        n = int(D['shards'])
        self.n = n
        self.c = np.array([self.V[self.S == s].mean(0) if (self.S == s).any() else (0, 0, 0) for s in range(n)])
        r = np.random.default_rng(3)
        d = self.c - np.array([0, .10, .75])
        d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-6
        d[:, 1] -= .25
        self.v = d * r.uniform(1.6, 3.6, (n, 1)) + np.array([0, -.15, 1.1]) * r.uniform(.4, 1.5, (n, 1))
        self.v[:, 0] += np.sign(self.c[:, 0] + r.normal(size=n) * .05) * r.uniform(.5, 1.6, n)      # they part to show the toad
        ax = r.normal(size=(n, 3))
        self.ax = ax / np.linalg.norm(ax, axis=1, keepdims=True)
        self.w = r.uniform(1.5, 6.5, n)
        self.seed = r.random(n) * 6.28
        self.delay = r.uniform(0, .05, n)
        fr = (self.c[:, 1] < -.15) & (np.abs(self.c[:, 0]) < .75)
        self.v[fr, 0] += np.sign(self.c[fr, 0] + r.normal(size=fr.sum()) * .03) * r.uniform(.6, 1.6, fr.sum())
        face = (np.abs(self.c[:, 0]) < .55) & (self.c[:, 1] < -.25) & (self.c[:, 2] > .85)         # nothing may hide the face
        self.v[face, 0] = np.where(self.c[face, 0] + r.normal(size=face.sum()) * .05 > 0, 1, -1) * r.uniform(2.6, 3.6, face.sum())
        self.v[face, 2] = r.uniform(1.2, 2.4, face.sum())
        self.eye = np.minimum(*[np.linalg.norm(self.c - np.array([s * .345, -.50, 1.625]), axis=1) for s in (-1, 1)]) < .17    # the eyeballs turn to light

    def at(self, t):
        if t < T_BREAK:
            k = float(sstep(11.3, 11.95, t))
            if k <= 0:
                return None
            off = .006 * k * np.stack([np.sin(t * 71 + self.seed), np.sin(t * 83 + self.seed * 2), np.sin(t * 67 + self.seed * 3)], 1)
            d = self.c - np.array([0, .1, .75])
            off = off + d / (np.linalg.norm(d, axis=1, keepdims=True) + 1e-6) * .012 * k
            return self.V + off[self.S]
        tau = np.maximum(slow(t - T_BREAK) - self.delay, 0)
        pos = self.c + self.v * tau[:, None] + .5 * np.array([0, 0, -5.2]) * (tau ** 2)[:, None]
        yw = pos[:, 1] * S_TOAD + SEAT[1]
        floor = (np.interp(yw, [17.9, 17.91, 19.5, 19.51], [0, .3, .96, DAIS]) - SEAT[2]) / S_TOAD + .05
        pos[self.eye, 2] -= 50 * (t > T_BREAK + .03)
        floor = np.where(self.eye, -99, floor)
        hit = pos[:, 2] < floor
        pos[:, 2] = np.maximum(pos[:, 2], floor)
        ang = self.w * np.where(hit, np.minimum(tau, .9), tau)
        K = np.zeros((self.n, 3, 3))
        a = self.ax
        K[:, 0, 1], K[:, 0, 2], K[:, 1, 0], K[:, 1, 2], K[:, 2, 0], K[:, 2, 1] = -a[:, 2], a[:, 1], a[:, 2], -a[:, 0], -a[:, 1], a[:, 0]
        R = np.eye(3)[None] + np.sin(ang)[:, None, None] * K + (1 - np.cos(ang))[:, None, None] * (K @ K)
        L = self.V - self.c[self.S]
        return np.einsum('nij,nj->ni', R[self.S], L) + pos[self.S]


# ---- camera --------------------------------------------------------------------------------------------------------------------------------------
def lerp(a, b, k):
    return np.asarray(a, float) + (np.asarray(b, float) - np.asarray(a, float)) * k


# close-up on the paddle, in paddle space (metres): (second, eye, target)
CLOSE = [(T_CLOSE, (-.105, -.30, .432), (-.045, 0, .385)), (17.25, (-.02, -.350, .350), (-.012, 0, .335)), (18.1, (.018, -.366, .288), (.002, 0, .284)), (19.3, (.040, -.366, .262), (.006, 0, .266)),
         (20.15, (.060, -.345, .165), (.004, 0, .160)), (20.9, (.075, -.300, .098), (0, 0, .088)), (21.55, (.030, -.175, .032), (0, -.015, .0185)), (23.8, (.014, -.140, .024), (0, -.020, .0145))]


def catmull(keys, t):
    ts = [k[0] for k in keys]
    t = min(max(t, ts[0]), ts[-1])
    i = min(max(int(np.searchsorted(ts, t)) - 1, 0), len(ts) - 2)
    u = (t - ts[i]) / (ts[i + 1] - ts[i])
    out = []
    for j in (1, 2):
        p = [np.array(keys[min(max(q, 0), len(keys) - 1)][j], float) for q in (i - 1, i, i + 1, i + 2)]
        tt = [ts[min(max(q, 0), len(keys) - 1)] for q in (i - 1, i, i + 1, i + 2)]
        h = ts[i + 1] - ts[i]
        m1 = (p[2] - p[0]) / max(tt[2] - tt[0], 1e-6) * h if i > 0 else (p[2] - p[1]) * .6
        m2 = (p[3] - p[1]) / max(tt[3] - tt[1], 1e-6) * h if i < len(ts) - 2 else np.zeros(3)
        out.append((2 * u ** 3 - 3 * u ** 2 + 1) * p[1] + (u ** 3 - 2 * u ** 2 + u) * m1 + (-2 * u ** 3 + 3 * u ** 2) * p[2] + (u ** 3 - u ** 2) * m2)
    return out


def camera(t):
    """eye, target, lens, f-stop, focus point"""
    wide0, wide1, wt = np.array([0, -10.6, 2.0]), np.array([0, -8.2, 2.35]), np.array([0, 24, 4.9])
    eye_c, eye_t = np.array([.62, 18.5, 6.15]), np.array([.10, 23.1, 5.90])
    if t < T_MED:
        base = lerp(wide0, wide1, ease_io(-.6, T_FLY + .5, t))
        fly = float(ease_io(T_FLY, T_FLY + 1.15, t) * (1 - ease_io(T_BACK, T_BACK + 1.05, t)))
        push = lerp(eye_c, eye_c + np.array([-.16, .75, -.10]), sstep(T_FLY + 1.0, T_BACK, t))
        eye = lerp(base, push, fly)
        eye[2] += 1.0 * math.sin(math.pi * fly) * .6                          # a slight arc over the path
        tgt = lerp(wt, eye_t, min(1, fly * 1.15))
        if t > T_BACK + .6:
            eye = eye + np.array([0, 13.0, 1.1]) * float(ease_io(T_BACK + .9, T_MED + .3, t))
        lens = 30 + 20 * fly
        return eye, tgt, lens, 4 + 3 * (1 - fly), tgt
    if t < T_CLOSE:
        k = float(ease_io(T_MED, T_BREAK + 2.2, t))
        eye = lerp((-3.0, 11.2, 2.9), (.0, 9.4, 3.9), k)
        tgt = lerp((.0, 23, 5.0), (0, 22, 5.35), k)
        j = float(ease_io(T_FORGE + .3, T_CLOSE + .2, t))
        eye, tgt = lerp(eye, (.15, 13.3, 4.75), j), lerp(tgt, PC + np.array([0, 0, .05]), j)
        kick = math.exp(-max(t - T_BREAK, 0) * 5) * (t >= T_BREAK)
        eye = eye + np.array([0, -.5, .05]) * kick
        return eye, tgt, 27 + 2 * j, 5.6, lerp((0, 22.5, 5), PC, j)
    if t < T_SWAP:
        e, g = catmull(CLOSE, t)
        fy = env(t, [(0, -.0075), (20.4, -.010), (21.0, -.022), (21.5, -.0243)])
        return PB + np.array(e) * PK, PB + np.array(g) * PK, 50, 1.0 + 1.2 * float(sstep(20.9, 21.5, t)), PB + np.array([g[0], fy, g[2]]) * PK
    k = float(1 - (1 - sstep(T_SWAP - .4, LENGTH - .15, t)) ** 1.0)
    return lerp((.60, -1.72, .70), END_EYE, k), END_TGT, END_LENS, 400, END_TGT


def shake_at(t):
    a = 0.0
    for t0, amp, dec in ((T_CORE_IN + .45, .05, 5), (T_BREAK, .16, 3.2), (T_FORGE, .09, 4)):
        if t >= t0:
            a += amp * math.exp(-(t - t0) * dec)
    a += .022 * float(sstep(11.2, 11.95, t)) * (t < T_BREAK) + .015 * float(sstep(T_BREAK + 1.6, T_BREAK + 2.0, t)) * (t < T_FORGE)
    for t0 in (T_F, T_P, T_T):
        if t >= t0:
            a += .050 * math.exp(-(t - t0) * 12)
    return a * np.array([math.sin(t * 61), math.sin(t * 73 + 1), math.sin(t * 67 + 2)])


# ---- the paddle -----------------------------------------------------------------------------------------------------------------------------------------
def paddle_matrix(t):
    if t >= T_SWAP:
        k = 1 - float(sstep(T_SWAP, LENGTH, t))
        return Matrix.Translation((0, 0, Z0)) @ Matrix.Rotation(YAW + math.radians(-26) * k * k, 4, 'Z')
    g = float(1 - (1 - sstep(T_FORGE, T_FORGE + .75, t)) ** 2)
    s = PK * max(g, 1e-4)
    spin = (1 - g) ** 2 * math.radians(620)
    drop = (1 - float(ease_io(T_FORGE, T_FORGE + .8, t)))
    c = PC + np.array([0, 1.2 * drop, .5 * drop]) + np.array([0, 0, .035 * math.sin(t * 1.7)]) * (t < T_CLOSE - .1)
    yaw = math.radians(5) * math.sin((t - T_FORGE) * .9) * float(1 - sstep(T_CLOSE - .5, T_CLOSE, t)) + spin
    return Matrix.Translation(Vector(c)) @ Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Scale(s, 4) @ Matrix.Translation((0, 0, -.206))


def reveal_values(t):
    if t >= T_SWAP:
        return {'rim': 1.5, 'circuit': 1.5, 'toad': 1.5, 'k18': 1.5, 'wrap': 1.5, 'F': 1.5, 'P': 1.5, 'T': 1.5, 'black': 0.0, 'hot': 0.0, 'pulse': 1.0}
    lin = lambda a, b: -.06 + 1.36 * float(np.clip((t - a) / (b - a), 0, 1))
    v = {'rim': lin(16.45, 20.6), 'circuit': lin(16.5, 20.4), 'toad': lin(17.35, 18.75), 'k18': lin(18.15, 19.85), 'wrap': lin(T_GRIP, T_GRIP + 1.35), 'hot': 1.0,
         'black': 1 - float(sstep(18.9, 20.3, t)), 'pulse': 1.0 + .25 * math.sin(t * 6)}
    for k, t0 in (('F', T_F), ('P', T_P), ('T', T_T)):
        v[k] = 1.5 if t >= t0 else -1
    return v


# ---- the white room of the shop (same as the other reveals) -----------------------------------------------------------------------------------------------
def studio_world():
    w = bpy.data.worlds.new('Studio')
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (.55, .56, .58, 1)
    w.node_tree.nodes['Background'].inputs[1].default_value = .55
    return w


def build_room():
    m = bpy.data.materials.new('GridRoom')
    g = N(m)
    out = g.new('ShaderNodeOutputMaterial')
    p = g.new('ShaderNodeBsdfPrincipled')
    g.l.new(p.outputs[0], out.inputs[0])
    geo = g.new('ShaderNodeNewGeometry')
    pos, nrm = g.sep(geo.outputs['Position']), g.sep(geo.outputs['Normal'])
    lines = []
    for i in range(3):
        f = g.math('FRACT', g.math('MULTIPLY_ADD', pos[i], 1 / CELL, .5))
        d = g.math('MULTIPLY', g.math('ABSOLUTE', g.math('SUBTRACT', f, .5)), CELL)
        lines.append(g.math('MULTIPLY', g.smooth(d, LINE * .5 + .0009, LINE * .5 - .0009), g.math('SUBTRACT', 1., g.math('ABSOLUTE', nrm[i]))))
    grid = g.math('MAXIMUM', g.math('MAXIMUM', lines[0], lines[1]), lines[2])
    g.l.new(g.mix(grid, (.80, .80, .80, 1), (.055, .055, .06, 1)), p.inputs['Base Color'])
    p.inputs['Roughness'].default_value = .62
    h = HALF
    objs = []
    for name, q in (('RoomFloor', [(-h, -h, 0), (h, -h, 0), (h, h, 0), (-h, h, 0)]), ('WallBack', [(-h, h, 0), (h, h, 0), (h, h, WALL), (-h, h, WALL)]), ('WallLeft', [(-h, -h, 0), (-h, h, 0), (-h, h, WALL), (-h, -h, WALL)]),
                    ('WallRight', [(h, h, 0), (h, -h, 0), (h, -h, WALL), (h, h, WALL)]), ('WallFront', [(h, -h, 0), (-h, -h, 0), (-h, -h, WALL), (h, -h, WALL)])):
        objs.append(mesh_obj(name, q, [(0, 1, 2, 3)], m))
    sky = light('RoomSky', 'AREA', (1, .98, .95), 4.0)
    sky.location = (0, 0, WALL - .05)
    aim(sky, (0, 0, 0))
    sky.data.energy = 230
    key = light('RoomKey', 'SPOT', (.95, .97, 1), .35)
    key.data.spot_size, key.data.spot_blend = math.radians(30), .7
    key.location = (-1.0, -1.5, 1.5)
    aim(key, (-.1, -.2, .45))
    key.data.energy = 170
    rim = light('RoomRim', 'SPOT', (.9, .9, 1), .25)
    rim.data.spot_size, rim.data.spot_blend = math.radians(24), .7
    rim.location = (.7, 1.2, 1.2)
    aim(rim, (0, 0, .55))
    rim.data.energy = 140
    return objs + [sky, key, rim]


# ---- build --------------------------------------------------------------------------------------------------------------------------------------------------
def build(percent):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 1920, 1080, percent
    sc.render.fps = FPS
    sc.frame_end = int(FPS * LENGTH) - 1
    sc.eevee.taa_render_samples = int(os.environ.get('K18_SAMPLES', '24'))
    sc.eevee.use_shadows = True
    sc.eevee.shadow_pool_size = '1024'
    sc.view_settings.view_transform = os.environ.get('K18_VIEW', 'Standard')
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGB'
    sc.render.image_settings.compression = 20
    w = bpy.data.worlds.new('Dark')
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (.010, .014, .020, 1)
    w.node_tree.nodes['Background'].inputs[1].default_value = 0
    sc.world = w
    S = {'scene': sc, 'dark': w, 'studio': studio_world()}
    D = np.load(os.path.join(WORK, 'toad', 'k18toad.npz'))
    D = {k: D[k] for k in D.files}
    S['D'] = D
    S['tomb'] = build_tomb(S)
    S['circuits'] = build_circuits()
    S['circuits'].visible_shadow = False

    # statue shell and living toad share one transform
    root = link(bpy.data.objects.new('ToadRoot', None))
    root.location, root.scale = Vector(SEAT), (S_TOAD,) * 3
    S['shell_anim'] = Shell(D)
    sh = link(bpy.data.objects.new('Statue', bpy.data.meshes.new('Statue')))
    set_mesh(sh.data, D['shell_V'], D['shell_F'], smooth=True)
    for n_, k, d_ in (('Rest', 'FLOAT_VECTOR', D['shell_V']), ('RestN', 'FLOAT_VECTOR', D['shell_N']), ('Crack', 'FLOAT', D['shell_K']), ('AO', 'FLOAT', D['shell_AO']), ('Inside', 'FLOAT', D['shell_T'])):
        attr(sh.data, n_, k, d_)
    sh.data.materials.append(stone_mat('StatueStone', 'stone', .62, .50, shell=True, tint=(1.45, 1.42, 1.34)))
    sh.parent = root
    S['shell'] = sh
    td = link(bpy.data.objects.new('Toad', bpy.data.meshes.new('Toad')))
    set_mesh(td.data, D['toad_V'], D['toad_F'], np.concatenate([s2l(D['toad_C']), np.ones((len(D['toad_C']), 1))], 1), D['toad_UV'], smooth=True)
    for n_, k, d_ in (('Rest', 'FLOAT_VECTOR', D['toad_V']), ('AO', 'FLOAT', D['toad_AO']), ('Gloss', 'FLOAT', D['toad_G'])):
        attr(td.data, n_, k, d_)
    for m in toad_mats():
        td.data.materials.append(m)
    td.data.polygons.foreach_set('material_index', D['toad_M'])
    td.parent = root
    td.visible_shadow = True
    S['toad'] = td

    # paddle
    with bpy.data.libraries.load(K18.BLEND, link=False) as (src, dst):
        dst.objects = list(src.objects)
    for o in dst.objects:
        link(o)
        if o.type == 'EMPTY':
            S['paddle'] = o
        elif 'Head' in o.name:
            S['head'] = o
    for im in bpy.data.images:
        if im.name.startswith('k18_'):
            im.filepath = os.path.join(MAPS, im.name[4:].split('.')[0] + '.png')
            im.reload()
    for m in bpy.data.materials:
        if m.name.startswith('K18_'):
            for nd in m.node_tree.nodes:
                if nd.type == 'VALUE':
                    VALUES.setdefault('P_' + nd.name, []).append(nd.outputs[0])
    # per-vertex relief of the head, flattened while the paddle is blank
    me = S['head'].data
    co = np.empty(len(me.vertices) * 3, np.float32)
    me.vertices.foreach_get('co', co)
    S['head_co'] = co.reshape(-1, 3).copy()
    import OpenImageIO as oiio
    rv = oiio.ImageBuf(os.path.join(MAPS, 'face_reveal.png')).get_pixels(oiio.FLOAT)
    c0 = S['head_co']
    fx = np.where(c0[:, 1] < 0, c0[:, 0], -c0[:, 0])
    u, v = K18.face_uv(fx, c0[:, 2])
    iy, ix = np.clip(((1 - v) * rv.shape[0]).astype(int), 0, rv.shape[0] - 1), np.clip((u * rv.shape[1]).astype(int), 0, rv.shape[1] - 1)
    S['head_id'], S['head_ord'] = np.round(rv[iy, ix, 0] * 8), rv[iy, ix, 1]
    ay = np.abs(c0[:, 1])
    S['head_face'] = (ay > K18.FACE_Y - .0008) & (S['head_id'] != 4) & (np.abs(fx) < .0985)

    # effects
    S['fx'] = link(bpy.data.objects.new('Sprites', bpy.data.meshes.new('Sprites')))
    S['fx'].data.materials.append(add_mat('AddSprite', img('fx.png', 'Non-Color')))
    S['fl'] = link(bpy.data.objects.new('Flames', bpy.data.meshes.new('Flames')))
    S['fl'].data.materials.append(add_mat('AddFlame', img('flame.png')))
    S['rb'] = link(bpy.data.objects.new('Ribbons', bpy.data.meshes.new('Ribbons')))
    S['rb'].data.materials.append(add_mat('AddRibbon', img('streak.png', 'Non-Color')))
    S['cover'] = link(bpy.data.objects.new('Cover', bpy.data.meshes.new('Cover')))
    S['cover'].data.materials.append(cover_mat())
    S['tiles'] = link(bpy.data.objects.new('StampTiles', bpy.data.meshes.new('StampTiles')))
    for o in (S['fx'], S['fl'], S['rb'], S['cover']):
        o.visible_shadow = False

    # lights
    S['torch_l'] = []
    for k, s, p in S['torch_pos']:
        l = light('TorchLight', 'POINT', (1.0, .52, .22), .16)
        l.location = Vector(p + np.array([-.30 * s, 0, .55]))
        l.data.use_shadow = k in (1, 4, 8)
        l.data.energy = 0
        S['torch_l'].append(l)
    S['key'] = light('StatueKey', 'SPOT', (.70, .85, 1.0), 1.2)                    # moonlight falling through the vault
    S['key'].location = (-1.6, 19.95, 11.6)
    S['key'].data.spot_size, S['key'].data.spot_blend = math.radians(38), .8
    aim(S['key'], SEAT + np.array([0, -.6, 2.0]))
    S['warm'] = light('StatueWarm', 'AREA', (1.0, .55, .25), 5.0)                    # what eighteen torches throw on the statue
    S['warm'].location = (0, 13.5, 3.0)
    aim(S['warm'], SEAT + np.array([0, 0, 2.2]))
    S['eye_l'] = [light('EyeLight', 'POINT', (.35, 1.0, .22), .1) for _ in range(2)]
    for l, p in zip(S['eye_l'], EYE_W):
        l.location = Vector(p + np.array([0, -1.15, -.1]))
        l.data.use_shadow = False
    S['core_l'] = light('CoreLight', 'POINT', (1, 1, 1), .4)
    S['core_l'].data.use_shadow = False
    S['tri_l'] = []
    for c, p in zip(TRIO, ((-3.0, 20.2, 4.6), (3.0, 20.2, 4.6), (0, 26.4, 8.8))):
        l = light('EnergyLight', 'POINT', tuple(np.clip(c / c.max(), .05, 1)), .6)
        l.location = p
        l.data.use_shadow = False
        S['tri_l'].append(l)
    # the paddle's own lights
    S['pad_l'] = []
    for name, off, col, size, e in (('PadKey', (-.30, -.42, .62), (1, .97, .94), .30, 9.0), ('PadRimO', (-.36, .16, .28), (1, .46, .14), .28, 14.0), ('PadRimG', (.36, .16, .30), (.30, 1.0, .22), .28, 10.0),
                                     ('PadRimB', (.05, .22, .58), (.15, .50, 1.0), .30, 12.0), ('PadFill', (.34, -.40, .10), (.75, .85, 1), .30, 3.2)):
        l = light(name, 'AREA', col, size * PK)
        l.location = Vector(PB + np.array(off) * PK)
        aim(l, PB + np.array([0, 0, off[2] * .5 + .10]) * PK)
        l.data.use_shadow = False
        l.data.specular_factor = .30
        S['pad_l'].append((l, e * PK * PK * .44))
    S['toad_key'] = light('ToadKey', 'AREA', (1, .93, .85), 4.0)
    S['toad_key'].location = (-4.5, 14.5, 8.0)
    aim(S['toad_key'], (0, 22.5, 5))
    S['room'] = build_room()
    for o in S['room']:
        o.hide_render = True

    for l in bpy.data.lights:                                              # coarser shadow maps: the hall is large
        l.shadow_maximum_resolution = .012
    cam = bpy.data.cameras.new('Cam')
    cam.sensor_width, cam.clip_start, cam.clip_end = 36, .02, 120
    cam.dof.use_dof = True
    S['cam'] = link(bpy.data.objects.new('Camera', cam))
    sc.camera = S['cam']
    comp = bpy.data.node_groups.new('Comp', 'CompositorNodeTree')
    comp.interface.new_socket('Image', in_out='OUTPUT', socket_type='NodeSocketColor')
    rl, gl, out = comp.nodes.new('CompositorNodeRLayers'), comp.nodes.new('CompositorNodeGlare'), comp.nodes.new('NodeGroupOutput')
    gl.inputs['Type'].default_value = 'Bloom'
    gl.inputs['Quality'].default_value = 'High'
    gl.inputs['Threshold'].default_value = 1.1
    gl.inputs['Strength'].default_value = .40
    gl.inputs['Size'].default_value = .7
    comp.links.new(rl.outputs['Image'], gl.inputs['Image'])
    comp.links.new(gl.outputs[0], out.inputs[0])
    sc.compositing_node_group = comp
    sc.render.use_compositing = True
    S['tomb_all'] = [o for o in sc.objects if o.name.split('.')[0] in ('Floor', 'Vault', 'BackWall', 'Shafts', 'WallRing', 'Stones', 'Moss', 'Vines', 'Torch', 'Circuits')]
    return S


def cover_mat():
    """the curtain of energy: opaque colour, hot edges, filaments of light inside"""
    m = bpy.data.materials.new('CoverMat')
    g = N(m)
    out = g.new('ShaderNodeOutputMaterial')
    at = g.attr('Col')
    uv = g.new('ShaderNodeTexCoord')
    t = g.new('ShaderNodeTexImage')
    t.image = img('streak.png', 'Non-Color')
    g.l.new(uv.outputs['UV'], t.inputs[0])
    em = g.new('ShaderNodeEmission')
    hot = g.math('SUBTRACT', 1.0, at.outputs['Alpha'])
    lite = g.mix(.55, at.outputs['Color'], (1, 1, 1, 1))
    g.l.new(g.mix(g.math('MULTIPLY', hot, .75), g.mix(g.math('MULTIPLY', t.outputs[0], .55), at.outputs['Color'], lite), lite), em.inputs[0])
    g.l.new(g.math('ADD', g.math('ADD', .95, g.math('MULTIPLY', t.outputs[0], .35)), g.math('MULTIPLY', hot, .8)), em.inputs[1])
    g.l.new(em.outputs[0], out.inputs[0])
    return m


# ---- per frame --------------------------------------------------------------------------------------------------------------------------------------------------
def torch_level(t, k, s):
    t0 = TORCH_T[k] + (.16 if k == 0 else .05) * (s > 0)
    if t < t0:
        return 0.0
    d = t - t0
    ph = k * 1.7 + s
    return float(sstep(0, .10, d)) * (1 + 1.1 * math.exp(-d / .16)) * (1 + .09 * math.sin(13 * t + ph) + .06 * math.sin(29 * t + 2 * ph))


def spiral(start, end, s, turns, seed, axis_y=True, bulge=.0):
    """a path from start to end that winds in; s (n) 0..1"""
    s = np.asarray(s, float)
    d = np.asarray(start, float) - np.asarray(end, float)
    r0, a0 = math.hypot(d[0], d[2]), math.atan2(d[2], d[0])
    r = r0 * (1 - s) ** 1.25 + bulge * np.sin(math.pi * s)
    a = a0 + turns * 2 * math.pi * s ** 1.15 + .12 * np.sin(s * 9 + seed)
    return np.stack([end[0] + r * np.cos(a), end[1] + d[1] * (1 - s) ** 1.1, end[2] + r * np.sin(a)], 1)


def stream(C, t, t0, dur, start, end, col, turns, strands=4, width=.16, power=5.0, seed=0, tail=.5, bulge=0.0):
    """an energy pouring from start to end: strands of light, the head first; sparks along it"""
    h = (t - t0) / dur
    if h <= 0 or h >= 1 + tail + .02:
        return
    for j in range(strands):
        lo, hi = max(h - tail, 0), min(h, 1)
        if hi - lo < .01:
            continue
        s = np.linspace(lo, hi, 48)
        P = spiral(start, end, s, turns + .06 * j, seed + j, bulge=bulge)
        off = np.array([math.sin(j * 2.4 + seed), math.cos(j * 1.7) * .5, math.cos(j * 2.4 + seed)])
        P = P + off[None] * (.28 * (1 - s)[:, None] + .02) * np.sin(s * 14 + j + t * 3)[:, None]
        f = (s - lo) / max(h - lo, 1e-3)
        tip = np.sqrt(np.clip((hi - s) / .07, 0, 1)) if h < 1 else 1.0                 # the head is pointed
        C.ribbon(P, width * (.35 + .65 * f) * (.6 + .4 * ((j * 37) % 10) / 10) * tip + .002, col, power * f ** 1.5 * np.clip((1 - s) * 12 + .4, 0, 1), u0=-t * 1.4 + j * .3, du=.22)
    n = 34
    s = np.clip(h - tail * rnd(n, seed + 50) * 1.1, 0, 1)
    P = spiral(start, end, s, turns, seed, bulge=bulge) + (rnd(n, seed + 51, 3) - .5) * .7 * (1 - s)[:, None]
    on = (s > .0) & (s < .985)
    C.add(P[on], .05 + .05 * rnd(n, seed + 52)[on], col * .6 + .4, 4.0, 'star')


def burst(C, t, t0, pos, n, cols, speed, life, size, seed, grav=-2.0, power=6.0, cell='star', spread=None, drag=1.6):
    d = t - t0
    if d < 0 or d > life:
        return
    r = np.random.default_rng(seed)
    v = r.normal(size=(n, 3))
    v /= np.linalg.norm(v, axis=1, keepdims=True)
    if spread is not None:
        v = v * np.asarray(spread)
    sp = speed * r.uniform(.25, 1.0, (n, 1))
    x = (1 - math.exp(-drag * d)) / drag
    P = np.asarray(pos)[None] + v * sp * x
    P[:, 2] += .5 * grav * d * d
    lf = r.uniform(.45, 1.0, n) * life
    k = np.clip(1 - d / lf, 0, 1)
    col = np.array([cols[i % len(cols)] for i in range(n)]) * .75 + .25
    C.add(P, size * r.uniform(.5, 1.2, n) * (.3 + .7 * k), col, power * k ** 1.2 * (.6 + .4 * np.sin(d * 40 + r.random(n) * 6)), cell)


def apply(S, t):
    sc, cam = S['scene'], S['cam']
    room = t >= T_SWAP
    eye, tgt, lens, fs, foc = camera(t)
    shk = shake_at(t) * (.35 if T_CLOSE <= t < T_SWAP else 1.0)
    cam.location = Vector(eye + shk)
    cam.data.lens = lens
    aim(cam, np.asarray(tgt) + shk * .6)
    cam.data.dof.focus_distance = float(np.linalg.norm(np.asarray(foc) - eye))
    cam.data.dof.aperture_fstop = fs * (1.0 if t >= T_SWAP else .22 if t < T_CLOSE else .26)
    bpy.context.view_layer.update()
    C = Cards(cam)

    sc.world = S['studio'] if room else S['dark']
    for o in S['tomb_all']:
        o.hide_render = room
    for o in S['room']:
        o.hide_render = not room
    for l in S['torch_l'] + S['eye_l'] + S['tri_l'] + [S['key'], S['warm'], S['core_l'], S['toad_key']] + [q[0] for q in S['pad_l']]:
        l.hide_render = room

    # torches
    lv = [torch_level(t, k, s) for k, s, _ in S['torch_pos']]
    dim = env(t, [(0, 1), (T_EYES - .35, 1), (T_EYES + .35, .34), (T_BACK, .34), (T_BACK + .7, 1), (T_CIRC, 1), (T_CIRC + 1.2, .55), (T_MED, .50), (T_BREAK + .5, .40), (T_FEED, .38), (T_CLOSE, .20)])
    lit = float(np.mean(lv))
    for (k, s, p), l, v in zip(S['torch_pos'], S['torch_l'], lv):
        l.data.energy = 215 * v * dim
        if v > 0 and not room:
            b = min(v, 1.25)
            fr = int(t * 24 + k * 7 + (s > 0) * 13) % 32
            C.flame(p - np.array([0, 0, .10]), .40 * (.5 + .5 * b), 1.25 * (.45 + .55 * b), 1.25 * min(v, 1.6), fr)
            C.add(p + [0, 0, .42], .95 * (.6 + .4 * b), (1.0, .42, .12), .60 * v, 'glow')
            C.add(p + [0, 0, .40], 2.6, (1.0, .35, .08), .075 * v, 'glow')
            n = 7                                                        # embers
            ph = (t * .42 + rnd(n, 100 + k * 2 + (s > 0))) % 1
            e = p + np.stack([.18 * np.sin(ph * 7 + k) + (rnd(n, 7 + k) - .5) * .2, .15 * np.cos(ph * 5 + k), .3 + ph * 2.4], 1)
            C.add(e, .022, (1, .45, .12), 5 * v * np.sin(math.pi * ph) ** 2, 'glow')
    fl = float(np.clip(lit, 0, 1.15))
    setv('fog', .9 * fl * (.25 + .75 * dim))
    S['dark'].node_tree.nodes['Background'].inputs[1].default_value = .55 * float(sstep(1.0, 3.6, t))
    statue = float(sstep(2.2, 4.0, t))
    S['key'].data.energy = 7000 * statue * env(t, [(0, 1), (T_EYES - .35, 1), (T_EYES + .35, .35), (T_BACK, .35), (T_BACK + .7, 1), (T_CIRC, 1), (T_BREAK, .8), (T_CLOSE, .25)])
    S['warm'].data.energy = 2300 * statue * dim * float(1 - sstep(T_FORGE, T_CLOSE - .3, t))
    if not room:
        ray = statue * .16 * env(t, [(0, 1), (T_FLY + .6, 1), (T_FLY + 1.0, .15), (T_BACK + .3, .15), (T_BACK + 1, 1), (T_FEED, .6)])
        for i, (x, w_) in enumerate(((-.9, 1.1), (.2, 1.6), (1.2, .9))):
            C.add((x - .5, 23.2, 7.2), 7.0, (.55, .78, 1.0), ray * (.8 + .2 * math.sin(t * .7 + i * 2)), 'glow', ang=-.10, aspect=w_ / 7.0)
        n = 70                                                             # dust in the light
        r3 = rnd(n, 41, 3)
        ph = (r3[:, 2] + t * .018 * (1 + r3[:, 0])) % 1
        P = np.stack([(r3[:, 0] - .5) * 9 + .4 * np.sin(t * .5 + r3[:, 1] * 9), 4 + r3[:, 1] * 19, ph * 8], 1)
        C.add(P, .018, (1, .8, .55), 1.2 * lit * np.sin(math.pi * ph) * (.5 + .5 * np.sin(t * 2 + r3[:, 0] * 40)), 'glow')

    # the eyes
    eg = env(t, [(T_EYES, 0), (T_EYES + .20, .35), (T_EYES + .32, .12), (T_EYES + .75, 1.35), (T_EYES + 1.05, 1.0), (T_CORE_IN + .4, 1.0), (T_CORE_IN + .6, 1.8), (T_BREAK, 2.2)]) * (t < T_BREAK)
    setv('eyeglow', eg)
    for l, p in zip(S['eye_l'], EYE_W):
        l.data.energy = 26 * eg
    if eg > 0 and not room:
        for p in EYE_W:
            q = p + np.array([-.06 * np.sign(p[0]), -.62, -.06])
            C.add(q, .52 * (1 + .1 * math.sin(t * 9)), (.30, 1.0, .16), .20 * eg, 'glow')
            C.add(q, 1.5, (.30, 1.0, .25), .05 * eg, 'glow')
            fl_ = math.exp(-((t - T_EYES - .72) / .20) ** 2)
            C.add(q, 1.1, (.8, 1.0, .6), 1.5 * fl_, 'star', ang=.0)
            C.add(q, .30 * (.4 + fl_), (.4, 1.0, .3), .55 * fl_, 'glow', aspect=7.0)

    # circuits
    prog = float(np.clip((t - T_CIRC) / 1.75, 0, 1.2))
    setv('prog', prog)
    setv('ctime', t)
    setv('circ', env(t, [(T_CIRC, 1.0), (T_STREAM, 1.0), (T_CORE_IN, .8), (T_BREAK, 1.1), (T_BREAK + .5, .55), (T_CLOSE, .8)]))
    S['circuits'].hide_render = prog <= 0 or room
    tri = float(sstep(T_CIRC + .4, T_CIRC + 1.8, t)) * env(t, [(T_MED, 1), (T_BREAK + .6, 1.3), (T_FORGE, 1.6), (T_CLOSE, .5)])
    for l in S['tri_l']:
        l.data.energy = 190 * tri

    # three energies -> core -> statue
    if t < T_BREAK + .1 and not room:
        src_ = ((-5.6, 15.5, 4.2), (5.6, 15.5, 4.2), (0, 25.5, 11.6))
        for i, (c, p) in enumerate(zip(TRIO, src_)):
            stream(C, t, T_STREAM + .10 * i, 1.35, p, CORE, c, (-.9, .9, 1.1)[i], 5, .20, 5.0, seed=10 * i, tail=.65)
            k = float(sstep(T_STREAM - .6, T_STREAM, t)) * float(1 - sstep(T_STREAM + .9, T_STREAM + 1.6, t))
            C.add(p, 1.1 * (1 + .15 * math.sin(t * 11 + i)), c, 1.6 * k, 'glow')
            C.add(p, .35, c * .4 + .6, 3.0 * k, 'glow')
        g = float(sstep(T_STREAM + .75, T_STREAM + 1.65, t))
        inn = float(ease_io(T_CORE_IN, T_CORE_IN + .45, t))
        cp = lerp(CORE, CHEST, inn)
        g *= 1 - float(sstep(T_CORE_IN + .42, T_CORE_IN + .55, t))
        core_fx(C, cp, g * (1 - .45 * inn), t, 1.45)
        S['core_l'].location = Vector(cp + np.array([0, -.3, 0]))
        hit = math.exp(-max(t - T_CORE_IN - .45, 0) * 4) * (t >= T_CORE_IN + .45)
        S['core_l'].data.energy = 500 * g + 600 * hit
        C.add(CHEST + [0, -1.0, 0], 3.6 * (.4 + hit), (.9, 1, .85), .75 * hit, 'glow')
        C.add(CHEST + [0, -1.0, 0], 1.0 + 5 * (1 - hit), (.6, 1, .6), 1.2 * hit * (hit > .18), 'ring')
        burst(C, t, T_CORE_IN + .45, CHEST + [0, -.8, 0], 60, TRIO, 9, .9, .10, 5, power=6)
    else:
        S['core_l'].data.energy = 0

    # the statue cracks and shatters
    setv('crack', env(t, [(T_CORE_IN + .4, 0), (11.35, .25), (11.75, .8), (T_BREAK, 1.7), (T_BREAK + .16, 1.1), (T_BREAK + .62, 0)]))
    S['shell'].hide_render = room or t > T_FEED + .6
    V = S['shell_anim'].at(t)
    S['shell'].data.vertices.foreach_set('co', (D_rest(S) if V is None else V).astype(np.float32).ravel())
    S['shell'].data.update()
    if T_BREAK <= t < T_FEED and not room:
        d = t - T_BREAK
        C.add(CHEST + [0, -1.5, .6], 9 * (1 + d), (.85, 1, .8), 2.6 * math.exp(-d * 9), 'glow')
        C.add(CHEST + [0, -1.2, .4], .6 + 9 * d ** .6, (.7, 1, .75), 2.4 * math.exp(-d * 5), 'ring')
        burst(C, t, T_BREAK, CHEST + [0, -.6, .4], 170, TRIO, 15, 1.7, .10, 6, grav=-4, power=7)
        n = 46                                                             # dust
        r4 = np.random.default_rng(12)
        v = r4.normal(size=(n, 3))
        v[:, 2] = np.abs(v[:, 2]) * .5
        ds = slow(d) * 1.2
        P = CHEST + [0, -.4, -1.2] + v * np.array([2.6, 1.7, 2.0]) * (1 - math.exp(-1.5 * ds))
        C.add(P, (.8 + 1.6 * ds) * r4.uniform(.6, 1.2, n), (.46, .40, .32), .16 * math.exp(-ds * .9) * float(sstep(0, .12, d)), 'puff', ang=r4.random(n) * 6 + d * .2)
    S['core2'] = 0

    # the living toad
    alive = T_BREAK - .02 <= t < T_CLOSE + .02
    S['toad'].hide_render = not alive
    if alive:
        v, M = skin(t, S['D'])
        S['toad'].data.vertices.foreach_set('co', v.astype(np.float32).ravel())
        S['toad'].data.update()
    S['toad_key'].data.energy = 900 * float(sstep(T_BREAK, T_BREAK + .3, t)) * float(1 - sstep(T_CLOSE, T_CLOSE + .2, t))
    setv('aura', 2.4 * math.exp(-max(t - T_BREAK, 0) * 4.5) * (t >= T_BREAK - .02) + .10 * float(sstep(T_BREAK + 1.5, T_BREAK + 2.1, t)) * float(1 - sstep(T_FORGE + .4, T_FORGE + .9, t))
         + 1.6 * float(sstep(T_FEED + .05, T_FEED + .6, t)))
    setv('dissolve', 1.15 * float(sstep(T_FEED + .18, T_FEED + .85, t)))

    # it gathers its power; the paddle is forged
    if T_BREAK + .8 < t < T_CLOSE and not room:
        H = np.array([0, 21.2, 5.5])
        k = float(sstep(T_BREAK + 1.2, T_BREAK + 1.9, t)) * float(1 - sstep(T_FORGE + .25, T_FORGE + .7, t))
        waist = SEAT + np.array([0, -1.1, .5])
        for i in range(6):                                                  # bands winding round the toad
            c = TRIO[i % 3]
            s = np.linspace(0, 1, 60)
            a = 2 * math.pi * (s * 1.5 + t * .75 + i / 6)
            rr = 2.4 - .9 * s + .25 * np.sin(s * 9 + t * 4 + i)
            P = np.stack([waist[0] + rr * np.cos(a), waist[1] + rr * np.sin(a) * .9, 1.5 + 6.4 * s], 1)
            C.ribbon(P, .13 * np.sin(math.pi * s) + .01, c, 3.6 * k * np.sin(math.pi * s) ** .7 * (.75 + .25 * np.sin(t * 9 + i)), u0=-t * 1.8, du=.2)
        n = 60
        ph = (rnd(n, 70) + t * .9) % 1
        a = rnd(n, 71) * 6.28
        rr = 3.2 * (1 - ph) + .5
        P = np.stack([rr * np.cos(a + ph * 2), waist[1] + rr * np.sin(a + ph * 2) * .6, 1.6 + rnd(n, 72) * 4 + ph * 2.0], 1)
        C.add(P, .06, np.array([TRIO[i % 3] for i in range(n)]) * .6 + .4, 3.5 * k * np.sin(math.pi * ph), 'star')
        g = float(sstep(T_BREAK + 1.75, T_BREAK + 2.35, t)) * float(1 - sstep(T_FORGE + .10, T_FORGE + .45, t))
        mv = float(ease_io(T_BREAK + 2.2, T_FORGE + .05, t))
        hp = lerp(SEAT + np.array([0, -1.9, 1.5]), lerp(H, PC, float(ease_io(T_FORGE - .05, T_FORGE + .35, t))), mv)
        core_fx(C, hp, g, t, .85)
        S['core_l'].location = Vector(hp + np.array([0, -.4, 0]))
        fl_ = math.exp(-max(t - T_FORGE, 0) * 5) * (t >= T_FORGE)
        S['core_l'].data.energy = 190 * g + 600 * fl_
        C.add(PC + [0, -.6, 0], 5.0, (.9, .95, 1), 1.2 * fl_, 'glow')
        C.add(PC + [0, -.6, 0], .5 + 7 * max(t - T_FORGE, 0) ** .7, (.8, .9, 1), 1.1 * fl_ * (fl_ > .12), 'ring')
        burst(C, t, T_FORGE, PC, 110, TRIO, 12, 1.3, .09, 8, power=6)
        # bands round the black paddle
        k = float(sstep(T_FORGE + .15, T_FORGE + .5, t)) * (1 - .4 * float(sstep(T_CLOSE - .4, T_CLOSE, t)))
        for i in range(3):
            s = np.linspace(0, 1, 70)
            a = 2 * math.pi * (s * 1.4 + t * .9 + i / 3)
            rr = (1.55 + .25 * np.sin(s * 8 + t * 3 + i)) * (1 - .25 * s)
            P = np.stack([rr * np.cos(a), PC[1] + rr * np.sin(a), PB[2] - .4 + 4.1 * s], 1)
            C.ribbon(P, .11 * np.sin(math.pi * s) + .01, TRIO[i], 3.0 * k * np.sin(math.pi * s), u0=-t * 1.5, du=.22)
        src_ = ((-6.0, 17.5, 6.5), (6.0, 17.5, 6.5), (0, 24.0, 11.0))            # the energies of the hall pour into the paddle
        for i, (c, p) in enumerate(zip(TRIO, src_)):
            stream(C, t, T_FEED - .12 + .08 * i, .75, p, PC + np.array([0, -.2, 0]), c, (-.7, .7, .9)[i], 5, .18, 5.0, seed=40 + 10 * i, tail=.7)
        # the toad turns to light and flows into the paddle
        q = (t - T_FEED - .15) / .8
        if q > 0:
            n = 320
            idx = (rnd(n, 90) * len(S['D']['toad_V'])).astype(int)
            p0 = v[idx] * S_TOAD + SEAT if alive else np.zeros((n, 3))
            dl = rnd(n, 91) * .45
            u = np.clip((q - dl) / .55, 0, 1)
            e = u ** 2.2
            mid = p0 + (rnd(n, 92, 3) - .5) * np.array([3, 1, 3])
            end = PC + (rnd(n, 93, 3) - .5) * np.array([1.4, .1, 2.0])
            P = ((1 - e)[:, None] ** 2) * p0 + (2 * e * (1 - e))[:, None] * mid + (e[:, None] ** 2) * end
            C.add(P, .07 * (1 - .4 * e), s2l((.50, 1.0, .35)), 4.0 * (u > 0) * (u < 1), 'glow')

    # the paddle
    vis = t >= T_FORGE
    for ch in S['paddle'].children_recursive:
        ch.hide_render = not vis
    S['paddle'].matrix_world = paddle_matrix(t)
    rv = reveal_values(t)
    for k, x in rv.items():
        setv(('P_' + k) if k in ('black', 'hot', 'pulse') else ('P_rev_' + k), x)
    for k, t0 in (('F', T_F), ('P', T_P), ('T', T_T)):
        setv('P_flash_' + k, math.exp(-max(t - t0, 0) * 5.5) * (t >= t0) * (t < T_SWAP))
    if vis:
        flatten(S, rv)
    for l, e in S['pad_l']:
        l.data.energy = e * float(sstep(T_FORGE + .3, T_FORGE + .9, t)) * (1.0 if t < T_CLOSE else 1.25)
    if T_CLOSE - .05 <= t < T_SWAP:
        closeup_fx(S, C, t)
    cover(S, t)
    for o, (V, F, Co, U) in ((S['fx'], C.mesh()), (S['fl'], C.flame_mesh()), (S['rb'], C.ribbon_mesh())):
        set_mesh(o.data, V, F, Co, U)
        o.hide_render = len(V) == 0


def D_rest(S):
    return S['D']['shell_V']


def flatten(S, rv):
    """the relief rises out of the flat black face as each part is revealed"""
    k = np.ones(len(S['head_co']))
    for i, r in {1: rv['circuit'], 2: rv['toad'], 3: rv['k18']}.items():
        m = S['head_id'] == i
        k[m] = sstep(0.0, .16, r - S['head_ord'][m])
    k[S['head_id'] == 0] = float(sstep(.1, .9, rv['toad']))
    co = S['head_co'].copy()
    f = S['head_face']
    co[f, 1] = np.sign(co[f, 1]) * (K18.FACE_Y + (np.abs(co[f, 1]) - K18.FACE_Y) * k[f])
    S['head'].data.vertices.foreach_set('co', co.astype(np.float32).ravel())
    S['head'].data.update()


def core_fx(C, p, g, t, scale):
    """a ball of energy: white heart, the three colours turning round it"""
    if g <= .01:
        return
    q = scale * g
    C.add(p, 1.15 * q * (1 + .06 * math.sin(t * 17)), (.92, .97, 1), 1.9 * g, 'glow')
    C.add(p, .42 * q, (1, 1, 1), 5.0 * g, 'glow')
    for i, c in enumerate(TRIO):
        a = t * 5.2 + i * 2.094
        C.add(p + np.array([math.cos(a), -.1, math.sin(a)]) * .42 * q, .95 * q, c, 1.7 * g, 'glow')
        s = np.linspace(0, 1, 40)
        th = a + s * 4.2
        el = i * 1.05 + t * .6
        rr = (.95 - .35 * s) * q
        P = np.stack([rr * np.cos(th), rr * np.sin(th) * math.sin(el), rr * np.sin(th) * math.cos(el)], 1) + p
        C.ribbon(P, .10 * q * (1 - s) + .004, c, 4.5 * g * (1 - s), u0=t * 2, du=.8)
    C.add(p, 3.4 * q, (.6, .8, 1), .22 * g, 'glow')


def W(p):
    """paddle space -> world"""
    return PB + np.asarray(p, float) * PK


def pen_tip(order):
    """where the brush of K18 is (paddle space), from the strokes traced on the painting"""
    Q = lambda s: np.array([[float(v) for v in q.split(',')] for q in s.split()], float) / 3 + (560, 310)
    pen = [(Q('262,430 180,720 95,1030'), .00, .15), (Q('540,325 400,470 235,680'), .15, .28), (Q('235,660 330,760 440,860'), .28, .38), (Q('475,520 530,460 640,310'), .40, .46),
           (Q('640,310 570,560 490,820'), .46, .60), (Q('900,195 800,250 715,320 690,400 715,470 790,520 840,580 835,650 780,710 700,725 645,690 640,610 690,530 760,480 810,420 850,310'), .62, .86),
           (Q('35,1170 240,1010 480,880 890,735'), .86, .97)]
    for p, a, b in pen:
        if a <= order <= b:
            seg = np.linalg.norm(np.diff(p, axis=0), axis=1)
            s = np.concatenate([[0], np.cumsum(seg)]) / seg.sum()
            f = (order - a) / (b - a)
            x, y = np.interp(f, s, p[:, 0]), np.interp(f, s, p[:, 1])
            return np.array([(x - K18.O['cx']) * K18.MM, -.0160, K18.z_of(y)])
    return None


def closeup_fx(S, C, t):
    rv = reveal_values(t)
    # wisps of the three energies slipping past the paddle
    k = float(sstep(T_CLOSE, T_CLOSE + .4, t)) * float(1 - .5 * sstep(T_GRIP, T_GRIP + .6, t))
    for i in range(6):
        c = TRIO[i % 3]
        s = np.linspace(0, 1, 60)
        side = -1 if i % 2 else 1
        x = side * (.135 + .020 * np.sin(s * 7 + t * 1.7 + i)) * (1 - .10 * s)
        y = .06 * np.sin(s * 5 + t * 1.3 + i * 2) + .035
        z = .45 - .42 * s
        P = W(np.stack([x, y, z], 1))
        flow = np.clip(np.sin(math.pi * np.clip(s * 1.6 - ((t * .42 + i * .37) % 1.6) + .5, 0, 1)), 0, 1)
        C.ribbon(P, (.010 * np.sin(math.pi * s) + .001) * PK, c, 3.4 * k * flow, u0=-t * 1.2 + i, du=.35)
    # specks drifting into the face
    n = 60
    ph = (rnd(n, 300) + t * .55) % 1
    a = rnd(n, 301) * 6.28
    rr = .19 * (1 - ph) + .03
    zc = np.interp(t, [T_CLOSE, 18.5, T_GRIP, 22], [.36, .28, .14, .03])
    P = W(np.stack([rr * np.cos(a), -.020 - .05 * (1 - ph), zc + rr * np.sin(a) * .8], 1))
    C.add(P, .0016 * PK, np.array([TRIO[i % 3] for i in range(n)]) * .7 + .3, 3.0 * k * np.sin(math.pi * ph), 'glow')
    # the toad enters the face: green light rushing in, a ring when it takes shape
    g = float(sstep(17.05, 17.35, t)) * float(1 - sstep(18.35, 18.75, t))
    if g > 0:
        m = 140
        u = (rnd(m, 310) + t * 1.15) % 1
        e = u ** 1.8
        b = rnd(m, 311) * 6.28
        x1, z1 = -.040 + (rnd(m, 312) - .5) * .085, .268 + (rnd(m, 313) - .5) * .15
        p0 = np.stack([-.04 + .26 * np.cos(b), -.030 - .05 * rnd(m, 314), .27 + .22 * np.sin(b)], 1)
        p1 = np.stack([x1, np.full(m, -.0125), z1], 1)
        P = p0 * (1 - e)[:, None] + p1 * e[:, None]
        C.add(W(P), .0024 * PK * (1.2 - .7 * e), s2l((.50, 1.0, .30)), 3.2 * g * np.sin(math.pi * u), 'glow')
        C.add(W((-.04, -.012, .27)), .13 * PK, s2l((.45, 1.0, .25)), .09 * g, 'glow')
    d = t - 18.62
    if 0 < d < .7:
        C.add(W((-.04, -.020, .27)), (.03 + .16 * d) * PK, s2l((.6, 1, .4)), 1.5 * math.exp(-d * 10), 'ring')
        burst(C, t, 18.62, W((-.04, -.012, .27)), 46, [s2l((.5, 1, .3))], 4.5, .7, .035, 21, grav=0, power=5, spread=(1, .25, 1))
    # the brush of K18: a white-hot tip, sparks flying off
    o = (rv['k18'])
    tip = pen_tip(o) if 0 <= o <= 1 else None
    if tip is not None:
        C.add(W(tip), .020 * PK, (1, .75, .45), 1.5, 'glow')
        C.add(W(tip), .0075 * PK, (1, .95, .85), 5.0, 'glow')
        C.add(W(tip), .024 * PK, (1, .85, .6), 2.2, 'star', ang=t * 3)
    for j in range(26):                                                    # sparks shed along the stroke
        tj = 18.23 + j * .062
        oj = reveal_values(tj)['k18']
        pj = pen_tip(oj) if 0 <= oj <= 1 else None
        if pj is not None:
            burst(C, t, tj, W(pj), 7, [np.array([1, .55, .2])], 2.6, .42, .020, 400 + j, grav=-5, power=5, spread=(1, .6, 1), drag=2.5)
    for tt, c, x in ((19.75, np.array([1, .95, .85]), (.0763, -.016, .3178)),):
        dd = t - tt
        if dd > 0:
            C.add(W(x), .030 * PK * math.exp(-dd * 2.5), c, 3.0 * math.exp(-dd * 3), 'star')
    # the grip: three bands winding down round it
    h = (t - T_GRIP + .15) / 1.45
    if 0 < h < 1.75:
        for i in range(3):
            lo, hi = max(h - .75, 0), min(h, 1.06)
            if hi <= lo:
                continue
            s = np.linspace(lo, hi, 90)
            th = 2 * math.pi * (s * 2.6 + i / 3)
            z = .128 - .096 * s
            r_ = .0315 + .0035 * np.sin(s * 11 + t * 5)
            P = W(np.stack([r_ * np.sin(th), -r_ * np.cos(th) * .92, z], 1))
            f = (s - lo) / max(h - lo, 1e-3)
            C.ribbon(P, (.0052 * f + .0008) * PK, TRIO[i], 4.5 * f ** 1.3 * float(1 - sstep(.98, 1.25, h)), u0=-t * 2.2, du=.7)
            if h < 1.05:
                C.add(P[-1], .010 * PK, TRIO[i] * .5 + .5, 2.5, 'glow')
    # F, P, T stamped into the pommel
    for k_, (t0, c, x) in enumerate(((T_F, BLUE, -.0086), (T_P, ORANGE, 0.0), (T_T, GREEN, .0087))):
        z = K18.z_of(1466)
        d = t - t0
        pos = W((x, -.0330, z))
        if -.22 < d < 0:                                                    # the letter's light falls in from the lens
            u = 1 + d / .22
            e = np.array(S['cam'].matrix_world.translation)
            q = lerp(e + (pos - e) * .55, pos, u ** 2)
            C.add(q, (.010 + .010 * (1 - u)) * PK, c, 2.0 * u, 'glow')
            C.ribbon(np.array([lerp(e + (pos - e) * .55, pos, max(u - .35 * w_, 0) ** 2) for w_ in np.linspace(1, 0, 12)]), .0022 * PK, c, 4.0 * np.linspace(0, 1, 12), u0=t)
        if 0 <= d < .8:
            C.add(pos, .022 * PK * (.6 + math.exp(-d * 12)), c * .6 + .4, 2.4 * math.exp(-d * 9), 'glow')
            C.add(pos, (.006 + .075 * d ** .7) * PK, c * .7 + .3, 2.4 * math.exp(-d * 7), 'ring')
            burst(C, t, t0, pos, 34, [c], 3.2, .6, .026, 500 + k_, grav=-3, power=6, spread=(1, .7, 1), drag=3)


def cover(S, t):
    """the three energies sweep over the lens as the three slanted blades of the FPT mark, then part on the white room"""
    o = S['cover']
    t0, t1, t2 = T_COVER, T_SWAP - .06, T_SWAP + .72
    if t < t0 or t > t2:
        o.hide_render = True
        return
    o.hide_render = False
    cam = S['cam']
    M = np.array(cam.matrix_world)
    z = .06 if t >= T_SWAP else cam.data.dof.focus_distance * .94
    hw = z * 18 / cam.data.lens
    hh = hw * 9 / 16
    nx, ny = 28, 60
    V, F, C, U = [], [], [], []
    for i, (c, x0, x1, up) in enumerate(((BLUE, -1.75, -.22, 1), (GREEN, .22, 1.75, 1), (ORANGE, -.40, .40, -1))):
        dl = (.0, .16, .08)[i]
        lead = -1.5 + 3.2 * float(ease_io(t0 + dl, t1 - .16 + dl, t))
        trail = -1.75 + 3.6 * float(ease_io(T_SWAP + dl * .7, t2 - .14 + dl * .7, t))
        sx, sy = np.meshgrid(np.linspace(0, 1, nx), np.linspace(0, 1, ny))
        wob = .10 * np.sin(sx * 9 + t * 9 + i * 2) + .06 * np.sin(sx * 21 - t * 13 + i) + .16 * np.cos((sx - .5) * math.pi)
        y0, y1 = trail + wob * .8, np.maximum(lead + wob, trail + wob * .8 + .001)
        y = (y0 + (y1 - y0) * sy)
        edge = .035 * np.sin(y * 7 + t * 8 + i * 2.1) + .018 * np.sin(y * 17 - t * 11 + i)
        x = x0 + (x1 - x0) * sx + edge * (1 - np.abs(2 * sx - 1) * 0) + .24 * y * up
        rim = np.minimum.reduce([sx / .05 if x0 > -1 else np.ones_like(sx), (1 - sx) / .05 if x1 < 1 else np.ones_like(sx), (y - y0) / .05, (y1 - y) / .05])
        hot = np.clip(rim, 0, 1)
        px, py = x * hw, y * up * hh
        base = len(V) * nx * ny if False else sum(len(q) for q in V)
        P = np.stack([px, py, np.full_like(px, -z * (1 - .006 * i)), np.ones_like(px)], -1).reshape(-1, 4) @ M.T
        V.append(P[:, :3])
        C.append(np.concatenate([np.broadcast_to(c, (nx * ny, 3)), hot.reshape(-1, 1)], 1))
        U.append(np.stack([y * .55 - t * 1.6, sx * 1.6 + i * .3], -1).reshape(-1, 2))
        a, b = np.meshgrid(np.arange(nx - 1), np.arange(ny - 1))
        q = (b * nx + a).ravel() + base
        F.append(np.stack([q, q + 1, q + nx + 1, q + nx], 1))
    set_mesh(o.data, np.concatenate(V), np.concatenate(F), np.concatenate(C), np.concatenate(U))


# ---- run ------------------------------------------------------------------------------------------------------------------------------------------------------
def gpu_temp():
    import subprocess
    try:
        return int(subprocess.run(['nvidia-smi', '--query-gpu=temperature.gpu', '--format=csv,noheader'], capture_output=True, text=True, timeout=10).stdout.strip())
    except Exception:
        return 0


def cool_down():
    if gpu_temp() < 84:
        return
    t0 = time.time()
    while gpu_temp() > 74 and time.time() - t0 < 120:
        time.sleep(3)
    print('COOLED %.0fs' % (time.time() - t0), flush=True)


def run(times, names, outdir, percent):
    S = build(percent)
    for nm in os.environ.get('K18_HIDE', '').split(','):
        if nm and nm in bpy.data.objects:
            bpy.data.objects[nm].hide_render = True
    os.makedirs(outdir, exist_ok=True)
    for i, (t, nm) in enumerate(zip(times, names)):
        path = os.path.join(outdir, nm)
        if os.environ.get('K18_RESUME') and os.path.exists(path):
            continue
        apply(S, t)
        S['scene'].render.filepath = path
        t0 = time.time()
        bpy.ops.render.render(write_still=True)
        print('FRAME %s t=%.2f %.1fs' % (nm, t, time.time() - t0), flush=True)
        if i % 5 == 4 and os.environ.get('K18_COOL'):
            cool_down()
    return S


# ---- export for the game (Unity) ------------------------------------------------------------------------------------------------
PADC = .506                                                                 # height of the paddle centre on the shop stage (m)
P3 = np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0.]])                           # Blender (x, y, z) -> stage (x, z, y)


def ST(p):
    """Blender world -> shop stage: metres of the real paddle, x right, y up, z away from the camera, the paddle centre at PADC"""
    p = np.asarray(p, float)
    return np.stack([(p[..., 0] - PC[0]) / PK, (p[..., 2] - PC[2]) / PK + PADC, (p[..., 1] - PC[1]) / PK], -1)


def SN(n):
    n = np.asarray(n, float)
    return np.stack([n[..., 0], n[..., 2], n[..., 1]], -1)


def channels_at(t):
    """every eased value of the timeline at t (what apply() uses), for the game"""
    c = {}
    c['dim'] = env(t, [(0, 1), (T_EYES - .35, 1), (T_EYES + .35, .34), (T_BACK, .34), (T_BACK + .7, 1), (T_CIRC, 1), (T_CIRC + 1.2, .55), (T_MED, .50), (T_BREAK + .5, .40), (T_FEED, .38), (T_CLOSE, .20)])
    statue = float(sstep(2.2, 4.0, t))
    c['ambient'] = .55 * float(sstep(1.0, 3.6, t))
    c['key'] = 7000 * statue * env(t, [(0, 1), (T_EYES - .35, 1), (T_EYES + .35, .35), (T_BACK, .35), (T_BACK + .7, 1), (T_CIRC, 1), (T_BREAK, .8), (T_CLOSE, .25)])
    c['warm'] = 2300 * statue * c['dim'] * float(1 - sstep(T_FORGE, T_CLOSE - .3, t))
    c['ray'] = statue * .16 * env(t, [(0, 1), (T_FLY + .6, 1), (T_FLY + 1.0, .15), (T_BACK + .3, .15), (T_BACK + 1, 1), (T_FEED, .6)])
    c['eyeglow'] = env(t, [(T_EYES, 0), (T_EYES + .20, .35), (T_EYES + .32, .12), (T_EYES + .75, 1.35), (T_EYES + 1.05, 1.0), (T_CORE_IN + .4, 1.0), (T_CORE_IN + .6, 1.8), (T_BREAK, 2.2)]) * (t < T_BREAK)
    c['prog'] = float(np.clip((t - T_CIRC) / 1.75, 0, 1.2))
    c['circ'] = env(t, [(T_CIRC, 1.0), (T_STREAM, 1.0), (T_CORE_IN, .8), (T_BREAK, 1.1), (T_BREAK + .5, .55), (T_CLOSE, .8)])
    c['tri'] = float(sstep(T_CIRC + .4, T_CIRC + 1.8, t)) * env(t, [(T_MED, 1), (T_BREAK + .6, 1.3), (T_FORGE, 1.6), (T_CLOSE, .5)])
    c['crack'] = env(t, [(T_CORE_IN + .4, 0), (11.35, .25), (11.75, .8), (T_BREAK, 1.7), (T_BREAK + .16, 1.1), (T_BREAK + .62, 0)])
    c['tremble'] = float(sstep(11.3, 11.95, t)) * (t < T_BREAK)
    c['tau'] = float(slow(t - T_BREAK)) if t >= T_BREAK else 0.0
    c['aura'] = (2.4 * math.exp(-max(t - T_BREAK, 0) * 4.5) * (t >= T_BREAK - .02) + .10 * float(sstep(T_BREAK + 1.5, T_BREAK + 2.1, t)) * float(1 - sstep(T_FORGE + .4, T_FORGE + .9, t))
                 + 1.6 * float(sstep(T_FEED + .05, T_FEED + .6, t)))
    c['dissolve'] = 1.15 * float(sstep(T_FEED + .18, T_FEED + .85, t))
    c['toadkey'] = 900 * float(sstep(T_BREAK, T_BREAK + .3, t)) * float(1 - sstep(T_CLOSE, T_CLOSE + .2, t))
    c['pad'] = float(sstep(T_FORGE + .3, T_FORGE + .9, t)) * (1.0 if t < T_CLOSE else 1.25)
    c['shake'] = float(np.linalg.norm(shake_at(t))) if t < T_SWAP else 0.0
    rv = reveal_values(t)
    for k in ('rim', 'circuit', 'toad', 'k18', 'wrap', 'F', 'P', 'T', 'black', 'hot', 'pulse'):
        c['rev_' + k] = rv[k]
    for k, t0 in (('F', T_F), ('P', T_P), ('T', T_T)):
        c['flash_' + k] = math.exp(-max(t - t0, 0) * 5.5) * (t >= t0) * (t < T_SWAP)
    # the paddle: grows from the core spinning, falls into place, then sways
    if t >= T_SWAP:
        k = 1 - float(sstep(T_SWAP, LENGTH, t))
        c['p_scale'], c['p_yaw'], c['p_lift'] = 1.0, YAW + math.radians(-26) * k * k, 0.0
    else:
        g = float(1 - (1 - sstep(T_FORGE, T_FORGE + .75, t)) ** 2)
        drop = 1 - float(ease_io(T_FORGE, T_FORGE + .8, t))
        c['p_scale'] = g
        c['p_yaw'] = (1 - g) ** 2 * math.radians(620) + math.radians(5) * math.sin((t - T_FORGE) * .9) * float(1 - sstep(T_CLOSE - .5, T_CLOSE, t))
        c['p_lift'] = (.5 * drop + .035 * math.sin(t * 1.7) * (t < T_CLOSE - .1)) / PK
        c['p_back'] = 1.2 * drop / PK
    c.setdefault('p_back', 0.0)
    # the energy core: into the statue, then between the toad's hands and into the paddle
    cp, cg, cs, cl = CORE, 0.0, 1.0, 0.0
    if t < T_BREAK + .1:
        g = float(sstep(T_STREAM + .75, T_STREAM + 1.65, t))
        inn = float(ease_io(T_CORE_IN, T_CORE_IN + .45, t))
        cp = lerp(CORE, CHEST, inn)
        g *= 1 - float(sstep(T_CORE_IN + .42, T_CORE_IN + .55, t))
        hit = math.exp(-max(t - T_CORE_IN - .45, 0) * 4) * (t >= T_CORE_IN + .45)
        cg, cs, cl = g * (1 - .45 * inn), 1.45, 500 * g + 600 * hit
    elif T_BREAK + .8 < t < T_CLOSE:
        H = np.array([0, 21.2, 5.5])
        g = float(sstep(T_BREAK + 1.75, T_BREAK + 2.35, t)) * float(1 - sstep(T_FORGE + .10, T_FORGE + .45, t))
        mv = float(ease_io(T_BREAK + 2.2, T_FORGE + .05, t))
        cp = lerp(SEAT + np.array([0, -1.9, 1.5]), lerp(H, PC, float(ease_io(T_FORGE - .05, T_FORGE + .35, t))), mv)
        fl_ = math.exp(-max(t - T_FORGE, 0) * 5) * (t >= T_FORGE)
        cg, cs, cl = g, .85, 190 * g + 600 * fl_
    q = ST(cp)
    c['core_x'], c['core_y'], c['core_z'], c['core_g'], c['core_scale'], c['core_light'] = float(q[0]), float(q[1]), float(q[2]), cg, cs, cl
    eye, tgt, lens, fs, foc = camera(t)
    if t >= T_SWAP:
        # the grid room is modelled at the paddle's own size, its pommel at Z0: its z is already the stage height
        e, g = np.array([eye[0], eye[2], eye[1]], float), np.array([tgt[0], tgt[2], tgt[1]], float)
    else:
        e, g = ST(eye), ST(tgt)
    for i, a in enumerate('xyz'):
        c['eye_' + a] = float(e[i])
        c['look_' + a] = float(g[i])
    c['lens'] = float(lens)
    c['focus'] = float(np.linalg.norm(np.asarray(foc) - eye) / (1 if t >= T_SWAP else PK))
    c['fstop'] = float(fs * (1.0 if t >= T_SWAP else .22 if t < T_CLOSE else .26))
    return c


def write_mesh_table(path, meshes):
    """SKLD v1, the land format of the Sakura export: name, sizes, flags (1 uv, 2 colour), positions, normals, uv, colours, triangles"""
    import struct
    with open(path, 'wb') as fh:
        fh.write(b'SKLD')
        fh.write(struct.pack('<ii', 1, len(meshes)))
        for name, V, N, T, UV, C in meshes:
            nb = name.encode('utf-8')
            fh.write(struct.pack('<i', len(nb)) + nb)
            fh.write(struct.pack('<iii', len(V), len(T), (1 if UV is not None else 0) | (2 if C is not None else 0)))
            fh.write(np.asarray(V, '<f4').tobytes())
            fh.write(np.asarray(N, '<f4').tobytes())
            if UV is not None:
                fh.write(np.asarray(UV, '<f4').tobytes())
            if C is not None:
                fh.write(np.asarray(C, '<f4').tobytes())
            fh.write(np.asarray(T, '<u4').tobytes())


def object_corners(o):
    """triangles of an evaluated object with its corner normals, welded where position and normal agree (world)"""
    dg = bpy.context.evaluated_depsgraph_get()
    oe = o.evaluated_get(dg)
    me = oe.to_mesh()
    me.calc_loop_triangles()
    nl = len(me.loops)
    co = np.empty(len(me.vertices) * 3, np.float32)
    me.vertices.foreach_get('co', co)
    co = co.reshape(-1, 3)
    vi = np.empty(nl, np.int32)
    me.loops.foreach_get('vertex_index', vi)
    cn = np.empty(nl * 3, np.float32)
    me.corner_normals.foreach_get('vector', cn)
    cn = cn.reshape(-1, 3)
    lt = np.empty(len(me.loop_triangles) * 3, np.int32)
    me.loop_triangles.foreach_get('loops', lt)
    attrs = {}
    for name in ('Ord',):
        if name in me.attributes:
            a = np.empty(len(me.vertices), np.float32)
            me.attributes[name].data.foreach_get('value', a)
            attrs[name] = a[vi]
    if 'Col' in me.color_attributes:
        a = np.empty(len(me.vertices) * 4, np.float32)
        me.color_attributes['Col'].data.foreach_get('color', a)
        attrs['Col'] = a.reshape(-1, 4)[vi]
    oe.to_mesh_clear()
    M = np.array(o.matrix_world)
    P = co[vi] @ M[:3, :3].T + M[:3, 3]
    Nm = np.linalg.inv(M[:3, :3]).T
    N = cn @ Nm.T
    N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12
    key = np.round(np.concatenate([P * 2000, N * 50] + [attrs[k].reshape(len(P), -1) * 100 for k in attrs], 1)).astype(np.int64)
    _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
    T = inv.reshape(-1)[lt].reshape(-1, 3)
    return P[first], N[first], T, {k: v[first] for k, v in attrs.items()}


def export_game(outdir):
    """the reveal for the game, next to this script: k18_reveal.json (timeline, camera, staging, shards), k18_tomb.bytes (the hall, the
    statue), k18_toad.bytes (the living toad: skinned mesh, bones and its animation)"""
    import json, struct
    S = build(25)
    os.makedirs(outdir, exist_ok=True)
    groups = {'Floor': ('Floor',), 'Masonry': ('Vault', 'BackWall'), 'Rock': ('Stones', 'Shafts', 'WallRing'), 'Moss': ('Moss',), 'Leaf': ('Vines',), 'Iron': ('Torch',),
              'Circuits': ('Circuits',)}
    meshes = []
    for gname, names in groups.items():
        V, N, T, UV, C = [], [], [], [], []
        for o in bpy.context.scene.objects:
            if o.type != 'MESH' or o.name.split('.')[0] not in names:
                continue
            p, n, t, a = object_corners(o)
            off = sum(len(v) for v in V)
            V.append(ST(p)); N.append(SN(n)); T.append(t[:, ::-1] + off)
            if gname == 'Circuits':
                UV.append(np.stack([a['Ord'], np.zeros(len(p))], 1))
                C.append(a['Col'])
        V, N, T = np.concatenate(V), np.concatenate(N), np.concatenate(T)
        meshes.append((gname, V, N, T, np.concatenate(UV) if UV else None, np.concatenate(C) if C else None))
        print('MESH %-9s %7d verts %7d tris' % (gname, len(V), len(T)), flush=True)

    # the statue, from the light game build of the toad: uv = (crack distance, freshly broken), colour = (ao, shard / 255, 0, 1)
    G = np.load(os.path.join(WORK, 'toad', 'k18toad_game.npz'))
    A = S_TOAD / PK * P3
    to_stage = lambda q: q @ A.T + ST(SEAT)
    sv = to_stage(G['shell_V'])
    sh = Shell({k: G[k] for k in G.files})
    meshes.append(('Statue', sv, SN(G['shell_N']), G['shell_F'][:, ::-1], np.stack([G['shell_K'], G['shell_T']], 1),
                   np.stack([G['shell_AO'], G['shell_S'] / 255., np.zeros(len(sv)), np.ones(len(sv))], 1)))
    print('MESH Statue    %7d verts %7d tris' % (len(sv), len(G['shell_F'])), flush=True)
    write_mesh_table(os.path.join(outdir, 'k18_tomb.bytes'), meshes)

    # the living toad: K18T v1
    V = to_stage(G['toad_V'])
    Nn = SN(G['toad_N'])
    W = G['toad_W']
    top = np.argsort(-W, 1)[:, :4]
    tw = np.take_along_axis(W, top, 1)
    tw /= tw.sum(1, keepdims=True) + 1e-9
    col = np.concatenate([s2l(G['toad_C']), np.ones((len(V), 1))], 1)
    uv0 = np.stack([G['toad_AO'], G['toad_G']], 1)
    uv1 = G['toad_UV']
    subs = [G['toad_F'][G['toad_M'] == m][:, ::-1] for m in range(4)]
    bones = list(BONES)
    frames = np.arange(T_BREAK - .1, T_CLOSE + .1 + 1e-6, 1 / FPS)
    Dg = {k: G[k] for k in G.files}
    with open(os.path.join(outdir, 'k18_toad.bytes'), 'wb') as fh:
        fh.write(b'K18T')
        fh.write(struct.pack('<iiiiiff', 1, len(V), len(bones), len(subs), len(frames), FPS, float(frames[0])))
        for arr in (V, Nn, col, uv0, uv1, tw):
            fh.write(np.asarray(arr, '<f4').tobytes())
        fh.write(np.asarray(top, '<u1').tobytes())
        for sub in subs:
            fh.write(struct.pack('<i', len(sub)))
            fh.write(np.asarray(sub, '<u4').tobytes())
        for b in bones:
            nb = b.encode('utf-8')
            fh.write(struct.pack('<i', len(nb)) + nb)
            fh.write(struct.pack('<i', bones.index(PARENT[b]) if b in PARENT else -1))
            fh.write(np.asarray(to_stage(np.array(PIVOT[b], float)), '<f4').tobytes())
        for t in frames:
            _, M = skin(float(t), Dg)
            for b in bones:
                pv = np.array(PIVOT[b], float)
                pos = to_stage(M[b][:3, :3] @ pv + M[b][:3, 3])
                rot = P3 @ M[b][:3, :3] @ P3
                fh.write(np.asarray(pos, '<f4').tobytes())
                fh.write(np.asarray(rot, '<f4').reshape(-1).tobytes())
    print('TOAD', len(V), 'verts', sum(len(s) for s in subs), 'tris', len(frames), 'frames', flush=True)

    # timeline, camera and staging
    ts = np.round(np.arange(0, LENGTH + 1e-6, 1 / FPS), 5)
    rows = [channels_at(float(t)) for t in ts]
    names = list(rows[0])
    ch = []
    for nm in names:
        v = np.array([r[nm] for r in rows], float)
        keep = [0] + [i for i in range(1, len(v) - 1) if abs(v[i] - v[i - 1]) > 1e-6 or abs(v[i + 1] - v[i]) > 1e-6] + [len(v) - 1]
        ch.append({'name': nm, 't': [float(ts[i]) for i in keep], 'v': [float(v[i]) for i in keep]})
    flat = lambda a: np.asarray(a, float).ravel().tolist()
    torches = {'k': [k for k, s, p in S['torch_pos']], 's': [s for k, s, p in S['torch_pos']], 'p': flat([ST(p) for k, s, p in S['torch_pos']]),
               'light': flat([ST(p + np.array([-.30 * s, 0, .55])) for k, s, p in S['torch_pos']])}
    shards = {'centre': flat(to_stage(sh.c)), 'velocity': flat(sh.v @ A.T), 'axis': flat(SN(sh.ax)), 'spin': (-sh.w).tolist(), 'delay': sh.delay.tolist(),
              'seed': sh.seed.tolist(), 'eye': sh.eye.astype(int).tolist()}
    flo = [(17.9, 0), (17.91, .3), (19.5, .96), (19.51, DAIS)]
    data = {
        'skinId': 'paddle.k18', 'length': LENGTH, 'fps': FPS, 'pk': PK, 'paddleCentre': PADC, 'yaw': YAW, 'toadScale': S_TOAD / PK,
        'times': {'torch': TORCH_T, 'fly': T_FLY, 'eyes': T_EYES, 'back': T_BACK, 'circuits': T_CIRC, 'stream': T_STREAM, 'coreIn': T_CORE_IN,
                  'medium': T_MED, 'break': T_BREAK, 'forge': T_FORGE, 'feed': T_FEED, 'close': T_CLOSE, 'grip': T_GRIP, 'f': T_F, 'p': T_P, 't': T_T,
                  'cover': T_COVER, 'swap': T_SWAP},
        'pc': ST(PC).tolist(), 'pb': ST(PB).tolist(), 'seat': ST(SEAT).tolist(), 'chest': ST(CHEST).tolist(), 'core': ST(CORE).tolist(),
        'eyes': flat([ST(e) for e in EYE_W]), 'eyeRadius': .256 * S_TOAD / PK, 'torches': torches,
        'key': flat([ST(S['key'].location), ST(SEAT + np.array([0, -.6, 2.0]))]),
        'warm': ST(S['warm'].location).tolist(), 'toadKey': ST(S['toad_key'].location).tolist(),
        'tri': flat([ST(l.location) for l in S['tri_l']]), 'eyeLights': flat([ST(l.location) for l in S['eye_l']]),
        'pad': {'p': flat([ST(l.location) for l, e in S['pad_l']]), 'c': flat([list(l.data.color) for l, e in S['pad_l']]), 'e': [e for l, e in S['pad_l']]},
        'floor': flat([[float((y - PC[1]) / PK), float((z - PC[2]) / PK + PADC + .05 * S_TOAD / PK)] for y, z in flo]),
        'gravity': 5.2 * S_TOAD / PK, 'shards': shards,
        'channels': ch,
    }
    with open(os.path.join(HERE, 'k18_reveal.json'), 'w') as fh:
        json.dump(data, fh, separators=(',', ':'))
    for f in ('k18_tomb.bytes', 'k18_toad.bytes'):
        import shutil
        shutil.copyfile(os.path.join(outdir, f), os.path.join(HERE, f))
    print('JSON', len(ch), 'channels', os.path.getsize(os.path.join(HERE, 'k18_reveal.json')) // 1024, 'KB', flush=True)


if MODE == 'still':
    ts = [float(x) for x in ARGS[2].split(',')]
    run(ts, ['s_%05.2f.png' % x for x in ts], os.path.join(WORK, os.environ.get('K18_OUT', 'stills')), int(ARGS[3]) if len(ARGS) > 3 else 50)
elif MODE == 'frames':
    fr = list(range(int(ARGS[2]), int(ARGS[3]) + 1, int(os.environ.get('K18_STEP', '1'))))
    run([f / FPS for f in fr], ['f_%04d.png' % f for f in fr], os.path.join(WORK, os.environ.get('K18_OUT', 'frames')), int(ARGS[4]) if len(ARGS) > 4 else 100)
elif MODE == 'export':
    export_game(os.path.abspath(ARGS[2]))
elif MODE == 'save':
    S = build(100)
    apply(S, float(ARGS[3]) if len(ARGS) > 3 else 10.0)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(ARGS[2]), compress=True)
    print('SAVED', ARGS[2])
