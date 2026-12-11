"""Sakura paddle - shop reveal "Hoa Anh Dao Lốc Xoáy", design demo v2 (Blender 5.1, script only).

    blender --background --factory-startup --python sakura_reveal.py -- <work> still 0,150,260,330,380,450,520,600,700 [percent]
    blender --background --factory-startup --python sakura_reveal.py -- <work> frames 0 719 [percent]

A cherry tree in full bloom, its roots gripping a rock outcrop, grass bending in the wind, mountains and a low sun behind. From the
first frame the tree sheds petals; the wind rises and those petals gather into a whirlwind that fills the screen; in its eye a pink
light grows and the Sakura paddle appears; the whirlwind bursts and the petals drift down; a last gust sweeps across the lens and
the scene is the white grid room of the shop again. Nine shots, wide and close. One timeline in seconds drives it all.
World: metres, z up, the camera looks along +y, the paddle (front faces -y, turned YAW toward the camera) floats over the
origin with its pommel at Z0.
"""
import math, os, sys
import bpy
import numpy as np
from mathutils import Vector, Euler, Matrix
from mathutils.bvhtree import BVHTree

ARGS = sys.argv[sys.argv.index('--') + 1:]
WORK, MODE = os.path.abspath(ARGS[0]), ARGS[1]
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, '..', '..', '..', '..'))
PADDLE = os.path.join(REPO, 'ArtSource', 'Paddles', 'Sakura', 'SakuraPaddle.blend')
MAPS = os.environ.get('SK_MAPS', os.path.join(REPO, 'BlenderWork', 'sakura', 'maps'))
FPS, LENGTH = 60, 12.0
Z0, YAW = .30, math.radians(15)
T_GATHER, T_STORM, T_EYE, T_BURST, T_CALM, T_SWAP = 3.2, 4.6, 6.9, 8.0, 9.3, 11.0
ROCK = np.array([-3.6, 6.2, 0.0])
CELL, LINE, HALF, WALL = .15, .0065, 2.1, 2.8          # the shop's grid room, as in the other reveals
rng = np.random.default_rng(11)
KEEP = {'mountains': []}                                 # filled while building, read by the Unity export


def sstep(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def env(t, keys):
    """smoothstep between (time, value) keys"""
    if t <= keys[0][0]:
        return keys[0][1]
    for (t0, v0), (t1, v1) in zip(keys, keys[1:]):
        if t <= t1:
            return v0 + (v1 - v0) * float(sstep(t0, t1, t))
    return keys[-1][1]


# ---- helpers ------------------------------------------------------------------------------------------------------------
def link(o):
    bpy.context.scene.collection.objects.link(o)
    return o


def mesh_obj(name, verts, faces, mat=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], [tuple(f) for f in faces])
    if mat:
        me.materials.append(mat)
    return link(bpy.data.objects.new(name, me))


def set_mesh(me, V, F, C=None, smooth=False):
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
    if smooth:
        me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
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

    def math(self, op, a, b=None, c=None):
        node = self.new('ShaderNodeMath', operation=op)
        for i, x in enumerate((a, b, c)):
            if x is None:
                continue
            if isinstance(x, (int, float)):
                node.inputs[i].default_value = x
            else:
                self.l.new(x, node.inputs[i])
        return node.outputs[0]

    def ramp(self, x, stops):
        r = self.new('ShaderNodeValToRGB')
        el = r.color_ramp.elements
        el[0].position, el[0].color = stops[0][0], stops[0][1]
        el[1].position, el[1].color = stops[-1][0], stops[-1][1]
        for pos, col in stops[1:-1]:
            e = el.new(pos)
            e.color = col
        self.l.new(x, r.inputs[0])
        return r.outputs[0]

    def mix(self, fac, a, b):
        m = self.new('ShaderNodeMix', data_type='RGBA')
        for i, x in ((6, a), (7, b)):
            if isinstance(x, tuple):
                m.inputs[i].default_value = x
            else:
                self.l.new(x, m.inputs[i])
        if isinstance(fac, (int, float)):
            m.inputs[0].default_value = fac
        else:
            self.l.new(fac, m.inputs[0])
        return m.outputs[2]

    def smooth(self, x, lo, hi):
        r = self.new('ShaderNodeMapRange', interpolation_type='SMOOTHSTEP')
        self.l.new(x, r.inputs[0])
        r.inputs[1].default_value, r.inputs[2].default_value = lo, hi
        return r.outputs[0]

    def sep(self, v):
        s = self.new('ShaderNodeSeparateXYZ')
        self.l.new(v, s.inputs[0])
        return s.outputs

    def tex(self, kind, vec, **inputs):
        n = self.new(kind)
        if vec is not None:
            self.l.new(vec, n.inputs['Vector'])
        for k, v in inputs.items():
            n.inputs[k.replace('_', ' ')].default_value = v
        return n


def color_material(name, strength=0.0, translucent=False, rough=.5):
    """base colour from the per-vertex 'Col' attribute; alpha scales an emission of the same colour"""
    m = bpy.data.materials.new(name)
    g = Nodes(m)
    p = g.n['Principled BSDF']
    at = g.new('ShaderNodeAttribute', attribute_name='Col')
    g.l.new(at.outputs['Color'], p.inputs['Base Color'])
    g.l.new(at.outputs['Color'], p.inputs['Emission Color'])
    g.l.new(g.math('MULTIPLY', at.outputs['Alpha'], strength), p.inputs['Emission Strength'])
    p.inputs['Roughness'].default_value = rough
    if translucent:
        p.inputs['Subsurface Weight'].default_value = .5
        p.inputs['Subsurface Radius'].default_value = (1, .4, .5)
        p.inputs['Subsurface Scale'].default_value = .01
        p.inputs['Sheen Weight'].default_value = .5
        p.inputs['Sheen Tint'].default_value = (1, .85, .92, 1)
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
    mx = g.new('ShaderNodeMixShader')
    tc = g.new('ShaderNodeTexCoord')
    s = g.sep(tc.outputs['Generated'])
    dx = g.math('SUBTRACT', s[0], .5)
    dy = g.math('SUBTRACT', s[1], .5)
    r = g.math('SQRT', g.math('ADD', g.math('MULTIPLY', dx, dx), g.math('MULTIPLY', dy, dy)))
    fall = g.math('POWER', g.math('MAXIMUM', g.math('SUBTRACT', 1, g.math('MULTIPLY', r, 2)), 0), 2.0)
    val = g.new('ShaderNodeValue')
    val.name = 'A'
    k = g.math('MULTIPLY', fall, val.outputs[0])
    g.l.new(g.math('MULTIPLY', k, strength), em.inputs[1])
    g.l.new(g.math('MINIMUM', k, 1), mx.inputs[0])
    g.l.new(tr.outputs[0], mx.inputs[1])
    g.l.new(em.outputs[0], mx.inputs[2])
    g.l.new(mx.outputs[0], out.inputs[0])
    m.surface_render_method = 'BLENDED'
    return m


def quad(name, mat):
    return mesh_obj(name, [(-.5, -.5, 0), (.5, -.5, 0), (.5, .5, 0), (-.5, .5, 0)], [(0, 1, 2, 3)], mat)


def fbm3(P, scale, octaves=4, seed=0):
    """cheap smooth 3d noise on points (sum of sines with random directions), roughly -1..1"""
    r = np.random.default_rng(seed)
    out = np.zeros(len(P))
    amp, tot = 1.0, 0.0
    for o in range(octaves):
        for k in range(3):
            d = r.normal(size=3)
            d /= np.linalg.norm(d)
            out += amp * np.sin(P @ d * scale * (2 ** o) + r.random() * 6.28)
            tot += amp
        amp *= .5
    return out / tot * 1.7


# ---- the landscape ------------------------------------------------------------------------------------------------------
def sky_world(sc):
    w = bpy.data.worlds.new('Sky')
    g = Nodes(w)
    bg = g.n['Background']
    tc = g.new('ShaderNodeTexCoord')
    s = g.sep(tc.outputs['Generated'])
    h = g.math('MAXIMUM', s[2], 0)
    col = g.ramp(h, [(0, (1.0, .66, .55, 1)), (.06, (1.0, .70, .72, 1)), (.18, (.86, .62, .84, 1)), (.45, (.50, .55, .90, 1)), (1, (.26, .36, .80, 1))])
    g.l.new(col, bg.inputs[0])
    bg.inputs[1].default_value = .9
    return w


def studio_world():
    w = bpy.data.worlds.new('Studio')
    g = Nodes(w)
    g.n['Background'].inputs[0].default_value = (1, 1, 1, 1)
    g.n['Background'].inputs[1].default_value = .30
    return w


def ridge(xs, peaks, base, seed):
    z = np.full_like(xs, base, float)
    for cx_, h, wdt, sharp in peaks:
        z = np.maximum(z, base + h * np.exp(-np.abs((xs - cx_) / wdt) ** sharp))
    r = np.random.default_rng(seed)
    for k in range(5):
        f = .02 * 2 ** k
        z += np.sin(xs * f + r.random() * 6.28) * (1.4 / 2 ** k) * (z - base) / max(1, np.max(z - base)) * 1.2
    return z


def mountain_layer(name, y, peaks, base, col_low, col_high, snow=None, seed=0, rows=8):
    """a range as a vertical strip: several rows per column so the snow stays on the peaks"""
    xs = np.linspace(-260, 260, 520)
    zs = ridge(xs, peaks, base, seed)
    V, C, F = [], [], []
    for x, z in zip(xs, zs):
        for j in range(rows):
            u = j / (rows - 1)
            zz = -2.0 + (z + 2.0) * u ** .7
            c = np.array(col_low) * (1 - u) + np.array(col_high) * u
            if snow is not None:
                k = float(sstep(snow, snow + 3, zz))
                c = c * (1 - k) + np.array([.97, .93, .97]) * k
            V.append((x, y, zz))
            C.append(list(c) + [.45 + .10 * u])
    for i in range(len(xs) - 1):
        for j in range(rows - 1):
            a, b = i * rows + j, (i + 1) * rows + j
            F.append((a, b, b + 1, a + 1))
    o = mesh_obj(name, [], [], None)
    set_mesh(o.data, V, F, C)
    KEEP['mountains'].append((name, np.array(V, float), np.array(C, float), np.array(F, int)))
    return o


def mist_material(color, alpha):
    m = bpy.data.materials.new('Mist')
    g = Nodes(m)
    g.n.remove(g.n['Principled BSDF'])
    out = g.n['Material Output']
    em = g.new('ShaderNodeEmission')
    em.inputs[0].default_value = color
    em.inputs[1].default_value = 1.0
    tr = g.new('ShaderNodeBsdfTransparent')
    mx = g.new('ShaderNodeMixShader')
    tc = g.new('ShaderNodeTexCoord')
    s = g.sep(tc.outputs['Generated'])
    a = g.math('MULTIPLY', g.math('POWER', g.math('SUBTRACT', 1, s[1]), 2.5), alpha)
    g.l.new(a, mx.inputs[0])
    g.l.new(tr.outputs[0], mx.inputs[1])
    g.l.new(em.outputs[0], mx.inputs[2])
    g.l.new(mx.outputs[0], out.inputs[0])
    m.surface_render_method = 'BLENDED'
    return m


# ---- the rock outcrop -------------------------------------------------------------------------------------------------------
def build_rock(mat):
    """a weathered outcrop: a lumpy mass with stepped strata, cracked faces and a flat ledge on top"""
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=6, radius=1.0)
    o = bpy.context.active_object
    o.name = 'Rock'
    me = o.data
    V = np.array([v.co for v in me.vertices])
    n = V / np.linalg.norm(V, axis=1, keepdims=True)
    d = 1 + .20 * fbm3(V, 1.5, 4, 3) + .05 * fbm3(V, 5, 3, 4) + .015 * fbm3(V, 18, 2, 5)
    V = n * d[:, None]
    V *= np.array([1.35, 1.10, 1.30])
    crag = .16 * np.abs(fbm3(V, 2.4, 3, 9))                                         # cracked, blocky faces
    V[:, :2] *= (1 + crag)[:, None]
    z = V[:, 2]
    strata = .035 * np.round((z + .08 * fbm3(V, 1.1, 2, 13)) * 7) / 7 - .035 * (z + .08 * fbm3(V, 1.1, 2, 13))
    V[:, :2] *= (1 + 2.2 * strata)[:, None]                                         # stepped strata on the sides
    V[:, 2] = np.where(V[:, 2] > .95, .95 + (V[:, 2] - .95) * .22, V[:, 2])         # the ledge on top
    V += ROCK + np.array([0, 0, .42])
    me.vertices.foreach_set('co', V.astype(np.float32).ravel())
    me.update()
    for p in me.polygons:
        p.use_smooth = True
    me.materials.append(mat)
    polys = [tuple(p.vertices) for p in me.polygons]
    bvh = BVHTree.FromPolygons([tuple(v) for v in V], polys)
    top = ROCK + np.array([.10, -.08, .42 + .95 + .02])
    return o, top, bvh


def rock_material():
    """weathered stone: grey-beige with darker veins along the strata, cracks, pale lichen, moss on the tops"""
    m = bpy.data.materials.new('Rock')
    g = Nodes(m)
    p = g.n['Principled BSDF']
    tc = g.new('ShaderNodeTexCoord')
    obj = tc.outputs['Object']
    nrm = g.sep(tc.outputs['Normal'])
    big = g.tex('ShaderNodeTexNoise', obj, Scale=1.6, Detail=10.0, Roughness=.6)
    fine = g.tex('ShaderNodeTexNoise', obj, Scale=14.0, Detail=8.0, Roughness=.7)
    bands = g.tex('ShaderNodeTexWave', obj, Scale=3.0, Distortion=6.0, Detail=6.0)
    bands_n = g.n[bands.name]
    bands_n.wave_type, bands_n.bands_direction = 'BANDS', 'Z'
    warp = g.tex('ShaderNodeTexNoise', obj, Scale=2.0, Detail=4.0)
    wvec = g.new('ShaderNodeVectorMath', operation='MULTIPLY_ADD')
    g.l.new(warp.outputs['Color'], wvec.inputs[0])
    wvec.inputs[1].default_value = (.35, .35, .35)
    g.l.new(obj, wvec.inputs[2])
    cracks = g.tex('ShaderNodeTexVoronoi', wvec.outputs[0], Scale=7.5)
    g.n[cracks.name].feature = 'DISTANCE_TO_EDGE'
    sparse = g.smooth(g.tex('ShaderNodeTexNoise', obj, Scale=1.3, Detail=3.0).outputs['Fac'], .50, .60)
    fiss = g.tex('ShaderNodeTexNoise', wvec.outputs[0], Scale=3.5, Detail=3.0, Roughness=.55)
    ridged = g.math('ABSOLUTE', g.math('SUBTRACT', fiss.outputs['Fac'], .5))                 # thin branching cracks
    fis_mask = g.smooth(g.tex('ShaderNodeTexNoise', obj, Scale=2.2, Detail=2.0).outputs['Fac'], .52, .62)
    crack = g.math('MAXIMUM', g.math('MULTIPLY', g.smooth(cracks.outputs['Distance'], .010, .0), sparse), g.math('MULTIPLY', g.smooth(ridged, .012, .0), fis_mask))
    lich = g.tex('ShaderNodeTexVoronoi', obj, Scale=38.0)
    lichen = g.math('MULTIPLY', g.smooth(lich.outputs['Distance'], .26, .18), g.smooth(big.outputs['Fac'], .55, .7))
    moss = g.math('MULTIPLY', g.smooth(nrm[2], .35, .8), g.smooth(fine.outputs['Fac'], .40, .62))
    stone = g.mix(big.outputs['Fac'], (.24, .23, .23, 1), (.50, .47, .43, 1))
    stone = g.mix(g.smooth(g.tex('ShaderNodeTexNoise', obj, Scale=.7, Detail=3.0).outputs['Fac'], .4, .7), stone, (.36, .31, .27, 1))
    stone = g.mix(g.math('MULTIPLY', bands.outputs['Fac'], .35), stone, (.24, .22, .22, 1))
    stone = g.mix(g.math('MULTIPLY', fine.outputs['Fac'], .25), stone, (.62, .60, .56, 1))
    stone = g.mix(g.math('MULTIPLY', crack, .85), stone, (.06, .055, .055, 1))
    stone = g.mix(g.math('MULTIPLY', lichen, .7), stone, (.72, .74, .58, 1))
    stone = g.mix(g.math('MULTIPLY', moss, .9), stone, (.16, .26, .08, 1))
    g.l.new(stone, p.inputs['Base Color'])
    bump = g.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value = .7
    bump.inputs['Distance'].default_value = .02
    height = g.math('SUBTRACT', g.math('ADD', g.math('MULTIPLY', fine.outputs['Fac'], .6), g.math('MULTIPLY', big.outputs['Fac'], .4)), g.math('MULTIPLY', crack, .6))
    g.l.new(height, bump.inputs['Height'])
    g.l.new(bump.outputs[0], p.inputs['Normal'])
    g.l.new(g.math('ADD', .78, g.math('MULTIPLY', moss, .15)), p.inputs['Roughness'])
    return m


def ground_material():
    """meadow under the grass: dark soil and short grass, a bare earthy patch round the rock, fallen petals"""
    m = bpy.data.materials.new('Meadow')
    g = Nodes(m)
    p = g.n['Principled BSDF']
    tc = g.new('ShaderNodeTexCoord')
    obj = tc.outputs['Object']
    big = g.tex('ShaderNodeTexNoise', obj, Scale=.25, Detail=6.0)
    mid = g.tex('ShaderNodeTexNoise', obj, Scale=2.5, Detail=8.0)
    fine = g.tex('ShaderNodeTexNoise', obj, Scale=40.0, Detail=4.0)
    pet = g.tex('ShaderNodeTexVoronoi', obj, Scale=22.0)
    petals = g.math('MULTIPLY', g.smooth(pet.outputs['Distance'], .10, .06), g.smooth(big.outputs['Fac'], .45, .62))
    s = g.sep(obj)
    dx, dy = g.math('SUBTRACT', s[0], float(ROCK[0])), g.math('SUBTRACT', s[1], float(ROCK[1]))
    r = g.math('SQRT', g.math('ADD', g.math('MULTIPLY', dx, dx), g.math('MULTIPLY', dy, dy)))
    soil_k = g.math('MULTIPLY', g.smooth(r, 2.4, 1.6), g.smooth(mid.outputs['Fac'], .35, .6))
    grass = g.mix(big.outputs['Fac'], (.10, .20, .06, 1), (.24, .34, .10, 1))
    grass = g.mix(g.math('MULTIPLY', fine.outputs['Fac'], .5), grass, (.36, .42, .16, 1))
    col = g.mix(soil_k, grass, (.20, .14, .10, 1))
    col = g.mix(g.math('MULTIPLY', petals, .85), col, (.98, .70, .82, 1))
    g.l.new(col, p.inputs['Base Color'])
    bump = g.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value = .4
    g.l.new(fine.outputs['Fac'], bump.inputs['Height'])
    g.l.new(bump.outputs[0], p.inputs['Normal'])
    p.inputs['Roughness'].default_value = .92
    return m


# ---- grass that bends in the wind ---------------------------------------------------------------------------------------------
class Grass:
    """blades as thin curved strips; the tips bend with the wind every frame"""
    SEG = 4

    def __init__(self, n_rock, n_front, bvh_rock):
        pts = []
        # round the outcrop, thinning out with distance
        r = 1.55 + 3.0 * rng.random(n_rock) ** 1.6
        a = rng.random(n_rock) * 6.28
        pts.append(np.stack([ROCK[0] + r * np.cos(a), ROCK[1] + r * np.sin(a)], 1))
        # the meadow in front, where the camera looks, and round the paddle
        pts.append(np.stack([rng.uniform(-3.2, 3.2, n_front), rng.uniform(-3.4, 4.5, n_front)], 1))
        P = np.vstack(pts)
        n = len(P)
        self.root = np.concatenate([P, np.zeros((n, 1))], 1)
        self.h = rng.uniform(.07, .22, n) * (1 + .5 * (rng.random(n) < .15))
        self.w = rng.uniform(.0035, .0065, n)
        self.dir = rng.random(n) * 6.28
        self.lean = rng.uniform(.05, .45, n)
        self.phase = rng.random(n) * 6.28
        base = np.array([.07, .16, .04])
        tip = np.where((rng.random(n) < .12)[:, None], np.array([.62, .58, .28]), np.array([.40, .55, .16]) * rng.uniform(.8, 1.15, (n, 1)))
        S = self.SEG
        u = np.linspace(0, 1, S + 1)
        self.u = u
        C = []
        for k in range(S + 1):
            c = base[None] * (1 - u[k]) + tip * u[k]
            C += [c, c]
        C = np.stack(C, 1)                                        # n, 2(S+1), 3
        self.C = np.concatenate([C, np.zeros(C.shape[:2] + (1,))], -1).reshape(-1, 4)
        F = []
        for k in range(S):
            F.append((2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2))
        F = np.array(F)
        self.F = (F[None] + (np.arange(n) * 2 * (S + 1))[:, None, None]).reshape(-1, 4)
        self.n = n

    def verts(self, t, wind):
        """wind: strength 0..1.5 toward +x with gusts rolling across the meadow"""
        S, u = self.SEG, self.u
        x, y = self.root[:, 0], self.root[:, 1]
        gust = .55 + .45 * np.sin(1.3 * t - .45 * x + .2 * y) * np.sin(.7 * t + .3 * y)
        flutter = .25 * np.sin(6.0 * t + self.phase + 2.0 * x)
        bend = (self.lean + wind * (.55 * gust + .25 * flutter))              # radians at the tip
        d0 = np.stack([np.cos(self.dir), np.sin(self.dir)], 1)
        side = np.stack([-d0[:, 1], d0[:, 0], np.zeros(self.n)], 1)
        V = np.empty((self.n, 2 * (S + 1), 3))
        for k in range(S + 1):
            s = u[k]
            ang = bend * s ** 1.6
            lean_xy = np.stack([d0[:, 0] * self.lean * s ** 1.4, d0[:, 1] * self.lean * s ** 1.4], 1) * self.h[:, None] * .6
            push = (wind * (.55 * gust + .25 * flutter) * self.h * s ** 1.8)
            c = self.root.copy()
            c[:, 0] += lean_xy[:, 0] + push
            c[:, 1] += lean_xy[:, 1]
            c[:, 2] = self.h * s * np.cos(np.clip(ang, 0, 1.2))
            wd = self.w * (1 - s) ** .8 + 1e-4
            V[:, 2 * k] = c - side * wd[:, None]
            V[:, 2 * k + 1] = c + side * wd[:, None]
        return V.reshape(-1, 3)


# ---- the tree ---------------------------------------------------------------------------------------------------------------
def polyline(p0, d0, length, segs, bend, lift=.04):
    pts = [np.array(p0, float)]
    d = np.array(d0, float)
    d /= np.linalg.norm(d)
    for i in range(segs):
        d = d + rng.normal(size=3) * bend + np.array([0, 0, lift])
        d /= np.linalg.norm(d)
        pts.append(pts[-1] + d * length / segs)
    return np.array(pts)


def tube(pts, radii, sides=9):
    """sweep a ring along a polyline (parallel transport); radii per point; returns verts, quad faces"""
    n = len(pts)
    T = np.gradient(pts, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9
    a = np.cross(T[0], [0, 0, 1.0])
    if np.linalg.norm(a) < 1e-3:
        a = np.cross(T[0], [1.0, 0, 0])
    a /= np.linalg.norm(a)
    V = []
    for i in range(n):
        if i:
            a = a - T[i] * np.dot(a, T[i])
            a /= np.linalg.norm(a) + 1e-9
        b = np.cross(T[i], a)
        for k in range(sides):
            th = 2 * math.pi * k / sides
            V.append(pts[i] + (a * math.cos(th) + b * math.sin(th)) * radii[i])
    F = [(i * sides + k, i * sides + (k + 1) % sides, (i + 1) * sides + (k + 1) % sides, (i + 1) * sides + k) for i in range(n - 1) for k in range(sides)]
    return V, F


def taper(n, r0, r1, flare=0.0):
    s = np.linspace(0, 1, n)
    return r0 + (r1 - r0) * s ** .9 + flare * np.exp(-s * 9)


def build_roots(base, bvh, count=9):
    """roots spreading from the foot of the trunk over the ledge and down the faces of the rock, into its cracks"""
    out = []
    for k in range(count):
        a = 2 * math.pi * k / count + rng.uniform(-.25, .25)
        d = np.array([math.cos(a), math.sin(a), 0])
        L = rng.uniform(.9, 1.8)
        pts = []
        for i in range(18):
            s = i / 17
            guess = base + d * (.12 + s * L * .85) - np.array([0, 0, 1]) * (s ** 1.6) * L * .9 + rng.normal(size=3) * .02
            loc, nrm, idx, dist = bvh.find_nearest(Vector(guess))
            if loc is None:
                break
            r = .075 * (1 - s) ** 1.2 + .006
            pts.append(np.array(loc) + np.array(nrm) * r * .55)
        if len(pts) > 4:
            pts = np.array(pts)
            for _ in range(2):
                pts[1:-1] = .25 * pts[:-2] + .5 * pts[1:-1] + .25 * pts[2:]
            out.append((pts, np.array([.075 * (1 - i / (len(pts) - 1)) ** 1.2 + .006 for i in range(len(pts))])))
    return out


def build_tree(base, bvh):
    """a gnarled cherry: a twisting trunk flaring into its roots, spreading limbs, twigs; returns the wood mesh and anchors"""
    branches = []
    trunk = polyline(base, (.45, -.30, 1.0), 2.0, 11, .18, .02)
    trunk[:, 0] += .16 * np.sin(np.linspace(0, 3.4, len(trunk)))
    trunk[:, 1] += .08 * np.cos(np.linspace(0, 2.6, len(trunk)))
    branches.append((trunk, taper(len(trunk), .24, .10, flare=.16), 12))
    for pts, radii in build_roots(base, bvh):
        branches.append((pts, radii, 8))
    anchors = []
    for i, k in enumerate((5, 6, 7, 8, 9, 10, 11, 11)):
        az = 2 * math.pi * i / 8 + rng.uniform(-.35, .35)
        el = rng.uniform(.12, .55)
        d = (math.cos(az) * math.cos(el) + .20, math.sin(az) * math.cos(el) * .75 - .10, math.sin(el))
        L1 = polyline(trunk[min(k, len(trunk) - 1)], d, rng.uniform(1.3, 1.9), 7, .22, .025)
        branches.append((L1, taper(len(L1), .085, .032), 9))
        for j in range(2, len(L1)):
            for _ in range(2):
                d2 = L1[j] - L1[j - 1] + rng.normal(size=3) * .7 + np.array([0, 0, .30])
                L2 = polyline(L1[j], d2, rng.uniform(.45, .8), 4, .35, .05)
                branches.append((L2, taper(len(L2), .030, .011), 8))
                anchors += [L2[-1], L2[2]]
                for q in (2, 3, 4):
                    d3 = L2[q] - L2[q - 1] + rng.normal(size=3) * .9 + np.array([0, 0, .2])
                    L3 = polyline(L2[q], d3, rng.uniform(.18, .34), 3, .5, .05)
                    branches.append((L3, taper(len(L3), .011, .004), 6))
                    anchors.append(L3[-1])
    KEEP['branches'] = branches
    V, F = [], []
    for pts, radii, sides in branches:
        v, f = tube(pts, radii, sides)
        off = len(V)
        V += v
        F += [tuple(x + off for x in fc) for fc in f]
    return np.array(V), np.array(F), np.array(anchors)


def bark_material():
    """cherry bark: glossy red-brown, pale horizontal lenticels, dark vertical fissures, moss at the foot"""
    m = bpy.data.materials.new('Bark')
    g = Nodes(m)
    p = g.n['Principled BSDF']
    tc = g.new('ShaderNodeTexCoord')
    obj = tc.outputs['Object']
    s = g.sep(obj)
    lent = g.tex('ShaderNodeTexWave', obj, Scale=26.0, Distortion=2.5, Detail=3.0)
    g.n[lent.name].wave_type, g.n[lent.name].bands_direction = 'BANDS', 'Z'
    lenticel = g.math('MULTIPLY', g.smooth(lent.outputs['Fac'], .80, .95), g.smooth(g.tex('ShaderNodeTexNoise', obj, Scale=30.0).outputs['Fac'], .45, .6))
    fis = g.tex('ShaderNodeTexWave', obj, Scale=7.0, Distortion=14.0, Detail=6.0)
    g.n[fis.name].wave_type, g.n[fis.name].bands_direction = 'BANDS', 'X'
    fissure = g.smooth(fis.outputs['Fac'], .25, .05)
    noise = g.tex('ShaderNodeTexNoise', obj, Scale=9.0, Detail=10.0)
    col = g.mix(noise.outputs['Fac'], (.20, .075, .065, 1), (.40, .16, .13, 1))
    col = g.mix(g.math('MULTIPLY', lenticel, .8), col, (.62, .46, .40, 1))
    col = g.mix(g.math('MULTIPLY', fissure, .8), col, (.06, .03, .025, 1))
    foot = g.smooth(s[2], float(ROCK[2] + 1.75), float(ROCK[2] + 1.25))
    moss = g.math('MULTIPLY', foot, g.smooth(g.tex('ShaderNodeTexNoise', obj, Scale=6.0, Detail=6.0).outputs['Fac'], .45, .62))
    col = g.mix(g.math('MULTIPLY', moss, .8), col, (.17, .27, .08, 1))
    g.l.new(col, p.inputs['Base Color'])
    bump = g.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value = .8
    bump.inputs['Distance'].default_value = .01
    g.l.new(g.math('SUBTRACT', g.math('ADD', noise.outputs['Fac'], g.math('MULTIPLY', lenticel, .4)), g.math('MULTIPLY', fissure, .8)), bump.inputs['Height'])
    g.l.new(bump.outputs[0], p.inputs['Normal'])
    g.l.new(g.math('ADD', .42, g.math('MULTIPLY', g.math('ADD', fissure, moss), .4)), p.inputs['Roughness'])
    return m


def flower_mesh(C, nrm, size, tint, detail=False):
    """five rounded petals round a heart; detail adds petal curvature and stamens for the close-up"""
    n = len(C)
    t1 = np.cross(nrm, rng.normal(size=(n, 3)))
    t1 /= np.linalg.norm(t1, axis=1, keepdims=True)
    t2 = np.cross(nrm, t1)
    V, F, Col = [], [], []
    for i in range(n):
        base = len(V)
        light_c = np.array([1.0, .82, .89]) * (1 - tint[i]) + np.array([.98, .60, .76]) * tint[i]
        heart_c = np.array([.90, .32, .55])
        V.append(C[i] + nrm[i] * size[i] * .10)
        Col.append(list(heart_c) + [.03])
        spin = rng.random() * 6.28
        if not detail:
            for k in range(5):
                a0 = spin + 2 * math.pi * k / 5
                for da, rr in ((-.40, .55), (-.22, .92), (.0, 1.0), (.22, .92), (.40, .55)):
                    a = a0 + da
                    V.append(C[i] + (t1[i] * math.cos(a) + t2[i] * math.sin(a)) * size[i] * rr + nrm[i] * size[i] * .08 * rr)
                    Col.append(list(light_c * (.85 + .15 * rr)) + [.03])
                b = base + 1 + 5 * k
                F += [(base, b, b + 1, b + 1), (base, b + 1, b + 2, b + 2), (base, b + 2, b + 3, b + 3), (base, b + 3, b + 4, b + 4)]
        else:
            us, vs = np.linspace(-1, 1, 5), np.linspace(0, 1, 6)
            for k in range(5):
                a0 = spin + 2 * math.pi * k / 5
                out = t1[i] * math.cos(a0) + t2[i] * math.sin(a0)
                side = np.cross(nrm[i], out)
                b0 = len(V)
                for v in vs:
                    wid = (.25 + .75 * math.sin(math.pi / 2 * min(v / .7, 1)) ** .8) if v < .7 else max(0., 1 - ((v - .7) / .3) ** 2.4) ** (1 / 2.4)
                    wid = max(wid, .05) * .45
                    for u in us:
                        notch = .10 * math.exp(-(u / .3) ** 2) * float(sstep(.8, 1, v))
                        along = (.12 + .88 * (v - notch)) * size[i]
                        p = C[i] + out * along + side * u * wid * size[i] + nrm[i] * size[i] * (.10 * u * u + .14 * v * v)
                        V.append(p)
                        c = heart_c * (1 - v) ** 2.5 + light_c * (1 - (1 - v) ** 2.5)
                        Col.append(list(c * (.92 + .08 * (1 - abs(u)))) + [.03])
                for j in range(5):
                    for q in range(4):
                        a = b0 + j * 5 + q
                        F.append((a, a + 1, a + 6, a + 5))
            for s in range(14):                                      # stamens: thin filaments with golden tips
                a = rng.random() * 6.28
                d = t1[i] * math.cos(a) + t2[i] * math.sin(a)
                L = size[i] * rng.uniform(.30, .45)
                tip = C[i] + d * L * .8 + nrm[i] * L * .65
                sideb = np.cross(nrm[i], d) * .0006
                b = len(V)
                V += [C[i] + sideb, C[i] - sideb, tip - sideb, tip + sideb]
                Col += [[.98, .80, .78, .02]] * 2 + [[.98, .78, .70, .02]] * 2
                F.append((b, b + 1, b + 2, b + 3))
                b = len(V)
                q = .0018
                V += [tip + np.array([-q, 0, 0]), tip + np.array([0, -q, 0]), tip + np.array([q, 0, 0]), tip + np.array([0, q, q])]
                Col += [[.95, .55, .12, .3]] * 4
                F.append((b, b + 1, b + 2, b + 3))
    return V, F, Col


def build_blossoms(anchors, hero):
    """soft pink masses round the twig ends covered in flowers; the hero cluster near the close-up camera in full detail"""
    centres, masses = [], []
    for a in anchors:
        k = rng.integers(24, 38)
        d = rng.normal(size=(k, 3))
        d /= np.linalg.norm(d, axis=1, keepdims=True)
        r = .30 * rng.random(k) ** .40
        centres.append(a + d * r[:, None] * np.array([1.25, 1.0, .75]))
        for j in range(rng.integers(3, 6)):
            masses.append((a + rng.normal(size=3) * np.array([.12, .10, .07]), rng.uniform(.09, .17)))
    C = np.vstack(centres)
    far = np.linalg.norm(C - hero, axis=1) > .45
    C = C[far]
    n = len(C)
    nrm = rng.normal(size=(n, 3)) + np.array([0, -.7, .6])
    nrm /= np.linalg.norm(nrm, axis=1, keepdims=True)
    sizes, tints = rng.uniform(.038, .056, n), rng.random(n)
    KEEP['cards'] = (C.copy(), nrm.copy(), sizes.copy(), tints.copy())
    V, F, Col = flower_mesh(C, nrm, sizes, tints)
    # the hero cluster: flowers in full detail, opening toward the close-up camera
    k = 70
    d = rng.normal(size=(k, 3))
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    Ch = hero + d * (.38 * rng.random(k) ** .45)[:, None] * np.array([1.2, 1.0, .8])
    nh = rng.normal(size=(k, 3)) * .6 + np.array([.35, -1.0, .25])
    nh /= np.linalg.norm(nh, axis=1, keepdims=True)
    v2, f2, c2 = flower_mesh(Ch, nh, rng.uniform(.040, .052, k), rng.random(k), detail=True)
    off = len(V)
    V += v2
    F += [tuple(x + off for x in f) for f in f2]
    Col += c2
    KEEP['hero_range'] = (off, len(V), len(F) - len(f2), len(F))       # vertices and faces of the hero cluster; the masses follow
    ico_v = np.array([(0, 1, 0), (0, -1, 0), (1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1)], float)
    ico_f = [(0, 2, 4, 4), (0, 4, 3, 3), (0, 3, 5, 5), (0, 5, 2, 2), (1, 4, 2, 2), (1, 3, 4, 4), (1, 5, 3, 3), (1, 2, 5, 5)]
    for c0, r0 in masses:
        if np.linalg.norm(c0 - hero) < .95:
            continue
        base = len(V)
        sq = np.array([1.2, 1.0, .75]) * r0
        for v in ico_v:
            V.append(c0 + (v + rng.normal(size=3) * .25) * sq)
            Col.append([.93, .52, .70, .03])
        F += [tuple(base + i for i in f) for f in ico_f]
    o = mesh_obj('Blossoms', [], [], color_material('Blossom', strength=1.0, translucent=True, rough=.55))
    set_mesh(o.data, V, F, Col, smooth=True)
    KEEP['blossoms'] = (np.array(V, float), [tuple(f) for f in F], np.array(Col, float))
    return o, np.vstack([C, Ch])


# ---- petals (the falling and swirling ones) ---------------------------------------------------------------------------------
def petal_template():
    us = np.linspace(-1, 1, 5)
    vs = np.linspace(0, 1, 7)
    V = []
    for v in vs:
        wid = (.22 + .78 * math.sin(math.pi / 2 * min(v / .7, 1)) ** .8) if v < .7 else max(0., 1 - ((v - .7) / .3) ** 2.4) ** (1 / 2.4)
        wid = max(wid, .05) * .45
        for u in us:
            notch = .10 * math.exp(-(u / .3) ** 2) * float(sstep(.8, 1, v))
            V.append((v - notch - .5, u * wid, .10 * u * u + .06 * v * v))
    F = [(j * 5 + i, j * 5 + i + 1, (j + 1) * 5 + i + 1, (j + 1) * 5 + i) for j in range(6) for i in range(4)]
    return np.array(V, float), np.array(F, int)


PV, PF = petal_template()


def rot_matrices(rv):
    th = np.linalg.norm(rv, axis=1, keepdims=True) + 1e-9
    k = rv / th
    K = np.zeros((len(k), 3, 3))
    K[:, 0, 1], K[:, 0, 2], K[:, 1, 0], K[:, 1, 2], K[:, 2, 0], K[:, 2, 1] = -k[:, 2], k[:, 1], k[:, 2], -k[:, 0], -k[:, 1], k[:, 0]
    s, c = np.sin(th)[:, :, None], np.cos(th)[:, :, None]
    return np.eye(3)[None] + s * K + (1 - c) * K @ K


CUES = {
    'breeze': [(0, .7), (T_GATHER, .9), (T_STORM, 0)],
    'wind': [(0, .35), (T_GATHER, .7), (T_STORM, 1.4), (T_BURST, 1.3), (T_CALM, .45), (LENGTH, .35)],
    'vortex': [(T_GATHER, 0), (T_STORM, 1), (T_BURST - .05, 1), (T_BURST + .15, 0)],
    'spin': [(T_GATHER, 1.2), (T_STORM, 5.0), (T_EYE, 7.0), (T_BURST, 7.5)],
    'radius': [(T_GATHER, 2.4), (T_STORM, .95), (T_EYE - .6, 1.35), (T_BURST, 1.25)],
    'release': [(0, 70), (T_GATHER - .4, 110), (T_GATHER + .5, 900), (T_STORM + .8, 600), (T_EYE - .4, 0)],
    'wall': [(T_STORM - .4, 0), (T_STORM + .3, 600), (T_EYE - .5, 1000), (T_EYE + .2, 500), (T_BURST - .1, 0)],
    'curtain': [(T_EYE - 1.15, 0), (T_EYE - .85, 4200), (T_EYE - .25, 4200), (T_EYE, 0)],
    'rain': [(T_BURST + .4, 0), (T_CALM, 110), (T_SWAP - .3, 80), (T_SWAP + .2, 0)],
    'sweep': [(T_SWAP - .45, 0), (T_SWAP - .25, 3600), (T_SWAP + .25, 3600), (T_SWAP + .45, 0)],
    'ribbons': [(T_GATHER + .4, 0), (T_STORM, .55), (T_EYE, .7), (T_BURST - .05, .6), (T_BURST + .25, 0)],
    'grow': [(T_EYE, 0), (T_EYE + .9, 1.0)],
    'glow': [(T_EYE - .3, 0), (T_EYE + .4, 1.0), (T_BURST + .1, 1.4), (T_BURST + 1.2, .35), (LENGTH, .15)],
    'flash': [(T_BURST - .12, 0), (T_BURST, 1.0), (T_BURST + .5, 0)],
    'sunlight': [(0, 1.0), (T_STORM, .55), (T_BURST, .5), (T_CALM, 1.0)],
}


def cues(t):
    return {k: env(t, keys) for k, keys in CUES.items()}


class Petals:
    def __init__(self):
        self.p = np.zeros((0, 3))
        self.v = np.zeros((0, 3))
        self.r = np.zeros((0, 3))
        self.w = np.zeros((0, 3))
        self.age, self.life, self.size, self.seed, self.tint, self.cap = (np.zeros(0) for _ in range(6))

    def add(self, p, v, life, size, cap=0.0):
        n = len(p)
        if not n:
            return
        self.p = np.vstack([self.p, p])
        self.v = np.vstack([self.v, v])
        self.r = np.vstack([self.r, rng.normal(size=(n, 3)) * 2])
        self.w = np.vstack([self.w, rng.normal(size=(n, 3)) * 4])
        self.age = np.concatenate([self.age, np.zeros(n)])
        self.life = np.concatenate([self.life, np.broadcast_to(life, n)])
        self.size = np.concatenate([self.size, np.broadcast_to(size, n)])
        self.seed = np.concatenate([self.seed, rng.random(n) * 50])
        self.tint = np.concatenate([self.tint, rng.random(n)])
        self.cap = np.concatenate([self.cap, np.broadcast_to(cap, n)])

    def step(self, dt, t, c, burst):
        """cap 0: free (breeze, gravity, flutter); 1: held by the whirlwind; 2: swept straight across (the closing gust)"""
        if not len(self.age):
            return
        self.age += dt
        keep = (self.age < self.life) & (np.abs(self.p) < 40).all(1) & np.isfinite(self.p).all(1)
        for a in ('p', 'v', 'r', 'w', 'age', 'life', 'size', 'seed', 'tint', 'cap'):
            setattr(self, a, getattr(self, a)[keep])
        P, s = self.p, self.seed
        sway = np.stack([np.sin(2.3 * t + s) * .8, np.cos(1.9 * t + 1.7 * s) * .5, np.zeros_like(s)], 1)
        wind = np.array([1.3, -.35, .15]) * c['breeze']
        v_free = self.v + (sway + wind * 2.5 + np.array([0, 0, -1.3]) - 3.0 * self.v) * dt
        p_free = P + v_free * dt
        x, y, z = P[:, 0], P[:, 1], P[:, 2]
        r = np.hypot(x, y) + 1e-6
        th = np.arctan2(y, x)
        R = c['radius'] * (.75 + .28 * np.clip(z, 0, 3)) * (1 + .10 * np.sin(s * 3))
        r_new = r + (R - r) * (1 - math.exp(-dt * 2.0))
        th_new = th + c['spin'] * (1.0 + .25 * np.sin(s)) * dt
        z_new = z + (.45 * np.tanh(1.5 - z) + .35 * np.sin(s + 2.5 * t)) * dt
        p_vort = np.stack([r_new * np.cos(th_new), r_new * np.sin(th_new), z_new], 1)
        held = np.where(self.cap == 1, 1.0, np.where(self.cap == 2, 0.0, c['vortex']))
        W = (c['vortex'] * held)[:, None]
        p_new = p_free * (1 - W) + p_vort * W
        sweep = self.cap == 2                                          # the closing gust: straight across the lens
        p_new[sweep] = P[sweep] + (self.v[sweep] + sway[sweep] * .3) * dt
        v_new = (p_new - P) / dt
        v_new[sweep] = self.v[sweep]
        self.v = v_new
        if burst:
            er = np.stack([np.cos(th), np.sin(th), np.zeros_like(th)], 1)
            k = self.cap != 2
            self.v[k] = self.v[k] * .3 + er[k] * rng.uniform(2.5, 5.0, int(k.sum()))[:, None] + np.array([0, 0, 1.0])
            self.cap[self.cap == 1] = 0
        self.p = p_new
        self.r += self.w * dt * (1 + 2 * c['vortex'])
        low = self.p[:, 2] < .01
        self.p[low, 2] = .01
        self.v[low] *= .1
        self.w[low] *= .1
        self.life[low] = np.minimum(self.life[low], self.age[low] + .8)

    def mesh(self, cam):
        n = len(self.age)
        if not n:
            return np.zeros((0, 3)), np.zeros((0, 4), int), np.zeros((0, 4))
        a = self.age / self.life
        scale = self.size * sstep(0, .08, a) * (1 - sstep(.85, 1, a))
        dcam = np.linalg.norm(self.p - cam, axis=1)
        scale *= sstep(.10, .30, dcam)
        R = rot_matrices(self.r)
        V = (PV[None] @ R.transpose(0, 2, 1)) * scale[:, None, None] + self.p[:, None]
        F = (PF[None] + (np.arange(n) * len(PV))[:, None, None]).reshape(-1, 4)
        base = np.array([1.0, .72, .84]) * (1 - self.tint[:, None]) + np.array([.95, .42, .64]) * self.tint[:, None]
        along = PV[:, 0] + .5
        col = base[:, None] * (1 - .5 * (1 - along[None, :, None]) ** 2) + np.array([.90, .30, .55]) * .5 * (1 - along[None, :, None]) ** 2
        glow = np.full((n, len(PV), 1), .05)
        C = np.concatenate([col, glow], -1).reshape(-1, 4)
        return V.reshape(-1, 3), F, C


# ---- shots ------------------------------------------------------------------------------------------------------------------
END_EYE, END_TGT, END_LENS = (.52, -1.36, .62), (0, 0, .555), 40.0          # the shop view the other reveals end on


def shots(hero, roots_at):
    """(start, end, eye from, eye to, target from, target to, lens, f-stop)"""
    h = np.array(hero)
    cam2 = h + np.array([.55, -1.30, -.10])
    ra = np.array(roots_at)
    return [
        (0.0, 2.0, (.70, -4.6, 1.05), (.35, -3.9, 1.12), (-3.0, 5.8, 2.55), (-3.1, 5.8, 2.45), 24, 11),           # wide: the tree sheds its petals
        (2.0, 3.2, tuple(cam2), tuple(cam2 + np.array([-.06, .10, .02])), tuple(h), tuple(h + np.array([0, 0, -.02])), 50, 2.2),  # close: blossoms let go
        (3.2, 4.4, (ra[0] + 3.00, ra[1] - 3.40, .30), (ra[0] + 2.70, ra[1] - 3.10, .32), tuple(ra + np.array([0, 0, .55])),
         tuple(ra + np.array([0, 0, .80])), 24, 5.6),                                                                    # low: roots, grass, the petal stream
        (4.4, 5.8, (-2.20, -4.0, 1.40), (-1.80, -3.5, 1.25), (-.90, 2.4, 1.30), (-.40, 1.2, 1.05), 22, 11),             # wide: the stream spirals in
        (5.8, 6.9, (.55, -2.1, .76), (.36, -1.6, .66), (0, 0, .58), (0, 0, .55), 26, 8),                          # inside the storm
        (6.9, 8.0, (.26, -.92, .60), (.31, -1.02, .58), (0, 0, .52), (0, 0, .52), 40, 2.8),                        # close: the paddle appears
        (8.0, 9.3, (.80, -2.3, .88), (.66, -2.0, .80), (-.45, .3, .78), (-.40, .3, .74), 28, 8),                   # medium: the burst
        (9.3, 10.6, (.40, -1.42, .62), (.42, -1.38, .62), (0, 0, .53), (0, 0, .54), 34, 4),                       # hero: petals settle
        (10.6, LENGTH, (.42, -1.38, .62), END_EYE, (0, 0, .54), END_TGT, 40, 8),                                 # back to the shop
    ]


def camera(t, SH):
    for t0, t1, e0, e1, g0, g1, lens, fs in SH:
        if t0 <= t < t1 or (t >= t1 and t1 == SH[-1][1]):
            u = float(sstep(t0, t1, min(t, t1))) if t1 - t0 > 0 else 1.0
            u = .25 * (min(t, t1) - t0) / (t1 - t0) + .75 * u                      # keep a little drift from the first frame
            eye = np.array(e0) + (np.array(e1) - np.array(e0)) * u
            tgt = np.array(g0) + (np.array(g1) - np.array(g0)) * u
            if t0 == SH[-1][0]:
                lens = 34 + (END_LENS - 34) * u
            return eye, tgt, lens, fs
    return np.array(END_EYE), np.array(END_TGT), END_LENS, 8


# ---- the shop room the reveal hands back to ---------------------------------------------------------------------------------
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
        ln = g.smooth(d, LINE * .5 + .0009, LINE * .5 - .0009)
        lines.append(g.math('MULTIPLY', ln, g.math('SUBTRACT', 1., g.math('ABSOLUTE', nrm[i]))))
    grid = g.math('MAXIMUM', g.math('MAXIMUM', lines[0], lines[1]), lines[2])
    g.l.new(g.mix(grid, (.80, .80, .80, 1), (.055, .055, .06, 1)), p.inputs['Base Color'])
    p.inputs['Roughness'].default_value = .62
    return m


def build_room():
    rm = room_material()
    h = HALF
    objs = [mesh_obj('RoomFloor', [(-h, -h, 0), (h, -h, 0), (h, h, 0), (-h, h, 0)], [(0, 1, 2, 3)], rm)]
    for name, q in (('WallBack', [(-h, h, 0), (h, h, 0), (h, h, WALL), (-h, h, WALL)]), ('WallLeft', [(-h, -h, 0), (-h, h, 0), (-h, h, WALL), (-h, -h, WALL)]),
                    ('WallRight', [(h, h, 0), (h, -h, 0), (h, -h, WALL), (h, h, WALL)]), ('WallFront', [(h, -h, 0), (-h, -h, 0), (-h, -h, WALL), (h, -h, WALL)])):
        objs.append(mesh_obj(name, q, [(0, 1, 2, 3)], rm))
    sky = light('RoomSky', 'AREA', (1, .98, .95), 4.0)
    sky.data.shape = 'SQUARE'
    sky.location = (0, 0, WALL - .05)
    aim(sky, (0, 0, 0))
    sky.data.energy = 230
    key = light('RoomKey', 'SPOT', (.95, .97, 1), .35)
    key.data.spot_size, key.data.spot_blend = math.radians(30), .7
    key.location = (-1.0, -1.5, 1.5)
    aim(key, (-.1, -.2, .45))
    key.data.energy = 260
    rim = light('RoomRim', 'SPOT', (.9, .9, 1), .25)
    rim.data.spot_size, rim.data.spot_blend = math.radians(24), .7
    rim.location = (.7, 1.2, 1.2)
    aim(rim, (0, 0, .55))
    rim.data.energy = 180
    return objs + [sky, key, rim]


# ---- build --------------------------------------------------------------------------------------------------------------------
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
    S = {'scene': sc, 'land': [], 'room': []}
    S['sky'] = sky_world(sc)
    S['studio'] = studio_world()
    sc.world = S['sky']

    land = S['land']
    mount_mat = color_material('Mountain', strength=1.0, rough=1.0)
    for args in (('Fuji', 210, [(-35, 46, 60, 1.25)], 0, (.62, .58, .80), (.70, .66, .88), 30, 1),
                 ('RangeFar', 170, [(-160, 18, 50, 1.6), (40, 22, 45, 1.5), (120, 16, 40, 1.4), (-90, 12, 30, 1.6)], 0, (.55, .52, .74), (.62, .58, .82), None, 2),
                 ('RangeMid', 110, [(-120, 10, 40, 1.4), (-20, 8, 30, 1.5), (60, 12, 35, 1.4), (150, 9, 30, 1.6)], 0, (.40, .38, .62), (.47, .44, .70), None, 3),
                 ('Hills', 55, [(-70, 5, 25, 1.4), (10, 3.5, 20, 1.5), (50, 4.5, 22, 1.4)], 0, (.22, .26, .36), (.30, .33, .46), None, 4)):
        o = mountain_layer(*args[:6], snow=args[6], seed=args[7])
        o.data.materials.append(mount_mat)
        land.append(o)
    for y, a in ((190, .55), (140, .5), (80, .45)):
        mo = quad('Mist%d' % y, mist_material((1.0, .78, .82, 1), a))
        mo.location = (0, y, 4)
        mo.rotation_euler = (math.pi / 2, 0, 0)
        mo.scale = (600, 12, 1)
        land.append(mo)
    sun_mat = bpy.data.materials.new('Sun')
    sun_mat.use_nodes = True
    sun_mat.node_tree.nodes.remove(sun_mat.node_tree.nodes['Principled BSDF'])
    em = sun_mat.node_tree.nodes.new('ShaderNodeEmission')
    em.inputs[0].default_value = (1.0, .92, .78, 1)
    em.inputs[1].default_value = 18
    sun_mat.node_tree.links.new(em.outputs[0], sun_mat.node_tree.nodes['Material Output'].inputs[0])
    bpy.ops.mesh.primitive_uv_sphere_add(radius=9, location=(62, 232, 27))
    bpy.context.active_object.data.materials.append(sun_mat)
    land.append(bpy.context.active_object)
    S['sun_glow_mat'] = glow_material('SunGlow', (1.0, .78, .62, 1), 2.5)
    sg = quad('SunGlow', S['sun_glow_mat'])
    sg.location = (62, 228, 27)
    sg.rotation_euler = (math.pi / 2, 0, 0)
    sg.scale = (120, 120, 1)
    S['sun_glow_mat'].node_tree.nodes['A'].outputs[0].default_value = .85
    land.append(sg)

    land.append(mesh_obj('Meadow', [(-60, -20, 0), (60, -20, 0), (60, 45, 0), (-60, 45, 0)], [(0, 1, 2, 3)], ground_material()))
    rock, top, bvh = build_rock(rock_material())
    land.append(rock)
    V, F, anchors = build_tree(top, bvh)
    wood = mesh_obj('Tree', [], [], bark_material())
    set_mesh(wood.data, V, F, smooth=True)
    land.append(wood)
    # the hero cluster: the blossoms at the front-right of the crown, nearest the camera, at eye height for the close-up
    score = -anchors[:, 1] + .4 * anchors[:, 0] - 2.0 * np.abs(anchors[:, 2] - (top[2] + 1.6))
    S['hero'] = anchors[int(np.argmax(score))]
    bl, S['flowers'] = build_blossoms(anchors, S['hero'])
    land.append(bl)
    S['roots_at'] = top - np.array([0, 0, .55])
    S['grass'] = Grass(14000, 22000, bvh)
    gm = color_material('Grass', strength=0.0, translucent=True, rough=.6)
    go = mesh_obj('Grass', [], [], gm)
    set_mesh(go.data, S['grass'].verts(0, .3), S['grass'].F, S['grass'].C)
    go.visible_shadow = False
    S['grass_obj'] = go
    land.append(go)
    print('TREE verts', len(V), 'flowers', len(S['flowers']), 'grass blades', S['grass'].n, 'hero', S['hero'])

    with bpy.data.libraries.load(PADDLE, link=False) as (src, dst):
        dst.objects = list(src.objects)
    for img in bpy.data.images:
        for key in ('face_base', 'face_normal', 'face_mask', 'grip_base', 'grip_normal', 'grip_mask'):
            if img.name.startswith(key):
                img.filepath = os.path.join(MAPS, key + '.png')
                img.reload()
    for o in dst.objects:
        if o is None:
            continue
        link(o)
        if o.type == 'EMPTY':
            S['paddle'] = o
    S['ribbons'] = mesh_obj('WindRibbons', [], [], ribbon_material())
    S['ribbons'].visible_shadow = False
    S['petal_mat'] = color_material('Petal', strength=1.0, translucent=True, rough=.5)
    S['petals'] = mesh_obj('Petals', [], [], S['petal_mat'])
    S['petals'].visible_shadow = False
    S['halo_mat'] = glow_material('Halo', (1.0, .52, .74, 1), 3.0)
    S['halo'] = quad('Halo', S['halo_mat'])
    S['halo'].visible_shadow = False
    S['flash_mat'] = glow_material('Flash', (1.0, .80, .90, 1), 6.0)
    S['flash'] = quad('Flash', S['flash_mat'])
    S['flash'].visible_shadow = False

    S['sunl'] = light('SunLight', 'SUN', (1.0, .80, .66))
    S['sunl'].rotation_euler = (Vector((0, 0, 0)) - Vector((62, 232, 27))).to_track_quat('-Z', 'Y').to_euler()
    S['sunl'].data.angle = math.radians(2)
    sky_fill = light('SkyFill', 'AREA', (1.0, .80, .90), 6)
    sky_fill.location = (-3, -6, 5)
    aim(sky_fill, (0, 0, .7))
    sky_fill.data.energy = 900
    land += [S['sunl'], sky_fill]
    S['l_core'] = light('CoreLight', 'POINT', (1.0, .45, .70), .2)
    S['l_core'].location = (0, -.22, .52)

    S['room'] = build_room()
    for o in S['room']:
        o.hide_render = True

    cam = bpy.data.cameras.new('Cam')
    cam.sensor_width = 36
    cam.clip_start = .02
    cam.dof.use_dof = True
    S['cam'] = link(bpy.data.objects.new('Camera', cam))
    sc.camera = S['cam']
    S['shots'] = shots(S['hero'], S['roots_at'])
    comp = bpy.data.node_groups.new('Comp', 'CompositorNodeTree')
    comp.interface.new_socket('Image', in_out='OUTPUT', socket_type='NodeSocketColor')
    rl = comp.nodes.new('CompositorNodeRLayers')
    gl = comp.nodes.new('CompositorNodeGlare')
    gl.inputs['Type'].default_value = 'Bloom'
    gl.inputs['Quality'].default_value = 'High'
    gl.inputs['Threshold'].default_value = 1.2
    gl.inputs['Strength'].default_value = .45
    gl.inputs['Size'].default_value = .75
    out = comp.nodes.new('NodeGroupOutput')
    comp.links.new(rl.outputs['Image'], gl.inputs['Image'])
    comp.links.new(gl.outputs[0], out.inputs[0])
    sc.compositing_node_group = comp
    sc.render.use_compositing = True
    return S


def ribbon_material():
    m = bpy.data.materials.new('WindRibbon')
    g = Nodes(m)
    g.n.remove(g.n['Principled BSDF'])
    out = g.n['Material Output']
    at = g.new('ShaderNodeAttribute', attribute_name='Col')
    em = g.new('ShaderNodeEmission')
    g.l.new(at.outputs['Color'], em.inputs[0])
    g.l.new(g.math('MULTIPLY', at.outputs['Alpha'], 4.0), em.inputs[1])
    tr = g.new('ShaderNodeBsdfTransparent')
    mx = g.new('ShaderNodeMixShader')
    g.l.new(g.math('MINIMUM', at.outputs['Alpha'], 1), mx.inputs[0])
    g.l.new(tr.outputs[0], mx.inputs[1])
    g.l.new(em.outputs[0], mx.inputs[2])
    g.l.new(mx.outputs[0], out.inputs[0])
    m.surface_render_method = 'BLENDED'
    m.use_backface_culling = False
    return m


def ribbons_mesh(t, c):
    a = c['ribbons']
    if a <= .01:
        return np.zeros((0, 3)), np.zeros((0, 4), int), np.zeros((0, 4))
    V, F, C = [], [], []
    n = 60
    for k in range(6):
        th0 = 2 * math.pi * k / 6 + c['spin'] * t * 1.15
        z0 = .05 + .35 * (k % 3)
        base = len(V)
        for i in range(n):
            u = i / (n - 1)
            z = z0 + u * 1.9
            R = c['radius'] * (.75 + .28 * z) * 1.04
            th = th0 + u * 4.2
            p = np.array([R * math.cos(th), R * math.sin(th), z])
            w = .022 + .02 * math.sin(math.pi * u)
            up = np.array([0, 0, 1.0])
            V += [p - up * w, p + up * w]
            fade = math.sin(math.pi * u) ** 1.5 * a
            col = [1.0, .62, .80]
            C += [col + [fade * .65], col + [fade * .65]]
        F += [(base + 2 * i, base + 2 * i + 1, base + 2 * i + 3, base + 2 * i + 2) for i in range(n - 1)]
    return np.array(V), np.array(F), np.array(C)


def paddle_matrix(t, c):
    g = c['grow']
    s = .02 + .98 * g if g > 0 else 0.0
    spin = (1 - g) ** 2 * math.radians(540)
    bob = .012 * math.sin(t * 1.4) * (1 - float(sstep(T_SWAP, LENGTH, t)))
    yaw = YAW + spin + math.radians(2) * math.sin(t * 1.1)
    centre = Vector((0, 0, Z0 + .206 + bob))
    return Matrix.Translation(centre) @ Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Scale(max(s, 1e-4), 4) @ Matrix.Translation(Vector((0, 0, -.206)))


def apply(S, t, c, P):
    sc = S['scene']
    eye, tgt, lens, fstop = camera(t, S['shots'])
    shake = .005 * c['vortex'] * np.array([math.sin(t * 37), math.sin(t * 41 + 1), math.sin(t * 29 + 2)])
    cam = S['cam']
    cam.location = Vector(eye + shake)
    cam.data.lens = lens
    aim(cam, tgt + shake * .5)
    cam.data.dof.focus_distance = float(np.linalg.norm(tgt - eye))
    cam.data.dof.aperture_fstop = fstop
    swapped = t >= T_SWAP
    for o in S['land']:
        o.hide_render = swapped
    for o in S['room']:
        o.hide_render = not swapped
    sc.world = S['studio'] if swapped else S['sky']
    S['paddle'].matrix_world = paddle_matrix(t, c)
    for ch in S['paddle'].children_recursive:
        ch.hide_render = c['grow'] <= 0
    S['halo'].location = Vector((0, .08, Z0 + .206))
    S['halo'].rotation_euler = cam.rotation_euler
    S['halo'].scale = (1.3, 1.3, 1)
    S['halo_mat'].node_tree.nodes['A'].outputs[0].default_value = .55 * c['glow']
    S['flash'].location = Vector((0, -.05, Z0 + .21))
    S['flash'].rotation_euler = cam.rotation_euler
    S['flash'].scale = (1.05 * (.4 + c['flash']), 1.05 * (.4 + c['flash']), 1)
    S['flash_mat'].node_tree.nodes['A'].outputs[0].default_value = c['flash']
    S['l_core'].data.energy = 60 * c['glow'] + 250 * c['flash']
    S['sunl'].data.energy = 3.2 * c['sunlight']
    if not swapped:
        S['grass_obj'].data.vertices.foreach_set('co', S['grass'].verts(t, c['wind']).astype(np.float32).ravel())
        S['grass_obj'].data.update()
    V, F, C = P.mesh(eye)
    set_mesh(S['petals'].data, V, F, C)
    V, F, C = ribbons_mesh(t, c)
    set_mesh(S['ribbons'].data, V, F, C)


def emit(P, S, t, c, dt):
    fl = S['flowers']
    m = rng.poisson(c['release'] * dt)                     # off the tree, from the first frame
    if m:
        src = fl[rng.integers(0, len(fl), m)]
        P.add(src + rng.normal(size=(m, 3)) * .02, rng.normal(size=(m, 3)) * .2, rng.uniform(5, 8, m), rng.uniform(.030, .046, m),
              cap=1.0 if c['vortex'] > .05 else 0.0)
    m = rng.poisson(c['wall'] * dt)                        # thickening the whirlwind round its eye
    if m:
        th = rng.random(m) * 6.28
        z = rng.uniform(-.1, 2.6, m)
        R = c['radius'] * (.75 + .28 * np.clip(z, 0, 3)) * rng.uniform(.8, 1.3, m)
        p = np.stack([R * np.cos(th), R * np.sin(th), z], 1)
        v = np.stack([-np.sin(th), np.cos(th), np.zeros(m)], 1) * (c['spin'] * R)[:, None]
        P.add(p, v, rng.uniform(2.5, 4.5, m), rng.uniform(.028, .046, m), cap=1.0)
    m = rng.poisson(c['curtain'] * dt)                     # the storm sweeps past the lens and covers the screen
    if m:
        eye = camera(t, S['shots'])[0]
        th_c = math.atan2(eye[1], eye[0])
        th = th_c + rng.uniform(-.9, .9, m)
        z = rng.uniform(-.1, 1.5, m)
        R = np.hypot(eye[0], eye[1]) - rng.uniform(.25, .75, m)
        p = np.stack([R * np.cos(th), R * np.sin(th), z], 1)
        v = np.stack([-np.sin(th), np.cos(th), np.zeros(m)], 1) * (c['spin'] * R)[:, None]
        P.add(p, v, rng.uniform(.8, 1.4, m), rng.uniform(.040, .070, m), cap=1.0)
    m = rng.poisson(c['rain'] * dt)                        # afterwards: a gentle rain of petals
    if m:
        p = np.stack([rng.uniform(-2.2, 2.2, m), rng.uniform(-1.2, 2.5, m), rng.uniform(1.6, 2.4, m)], 1)
        P.add(p, rng.normal(size=(m, 3)) * .1, rng.uniform(4, 6, m), rng.uniform(.028, .040, m))
    m = rng.poisson(c['sweep'] * dt)                       # the closing gust: a wall of petals crossing the lens, left to right
    if m:
        eye, tgt, lens, _ = camera(t, S['shots'])
        fwd = (tgt - eye) / np.linalg.norm(tgt - eye)
        right = np.cross(fwd, [0, 0, 1.0])
        right /= np.linalg.norm(right)
        up = np.cross(right, fwd)
        depth = rng.uniform(.18, .65, m)
        half_w = depth * 18 / lens * 1.25
        p = eye + fwd * depth[:, None] - right * (half_w * rng.uniform(1.0, 1.6, m))[:, None] + up * (depth * rng.uniform(-.7, .7, m))[:, None]
        v = right * rng.uniform(4.5, 6.5, (m, 1)) + up * rng.normal(size=(m, 1)) * .3
        P.add(p, v, rng.uniform(.6, .9, m), rng.uniform(.026, .042, m), cap=2.0)


def gpu_temp():
    import subprocess
    try:
        return int(subprocess.run(['nvidia-smi', '--query-gpu=temperature.gpu', '--format=csv,noheader'], capture_output=True, text=True, timeout=10).stdout.strip())
    except Exception:
        return 0


def cool_down():
    import time
    if gpu_temp() < 84:
        return
    t0 = time.time()
    while gpu_temp() > 74 and time.time() - t0 < 120:
        time.sleep(3)
    print('COOLED %.0fs' % (time.time() - t0), flush=True)


def run(frames, outdir, percent):
    S = build(percent)
    for name in os.environ.get('SK_HIDE', '').split(','):           # debugging: hide objects by name
        if name and name in bpy.data.objects:
            bpy.data.objects[name].hide_render = True
    os.makedirs(outdir, exist_ok=True)
    P = Petals()
    dt = 1 / FPS
    want = sorted(set(frames))
    import time
    burst_done = False
    for f in range(want[-1] + 1):
        t = f / FPS
        c = cues(t)
        emit(P, S, t, c, dt)
        burst = not burst_done and t >= T_BURST
        burst_done = burst_done or burst
        P.step(dt, t, c, burst)
        if f in want:
            apply(S, t, c, P)
            S['scene'].render.filepath = os.path.join(outdir, 'f_%04d.png' % f)
            t0 = time.time()
            bpy.ops.render.render(write_still=True)
            print('FRAME %d t=%.2f %.1fs petals %d' % (f, t, time.time() - t0, len(P.age)), flush=True)
            if f % 4 == 0 and os.environ.get('SK_COOL'):
                cool_down()


# ---- export for the game (Unity) ----------------------------------------------------------------------------------------------
def stage(P):
    """Blender (x, y, z) to the reveal stage of the game: x right, y up, z away from the camera"""
    P = np.asarray(P, float)
    return np.stack([P[..., 0], P[..., 2], P[..., 1]], -1)


def triangles(faces):
    """quads (some with a repeated last corner) to triangles, degenerate ones dropped"""
    out = []
    for f in faces:
        f = list(f)
        for tri in ((f[0], f[1], f[2]), (f[0], f[2], f[3])) if len(f) == 4 else ((f[0], f[1], f[2]),):
            if len(set(tri)) == 3:
                out.append(tri)
    return np.array(out, np.int64)


def vertex_normals(V, T):
    n = np.zeros_like(V)
    fn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])
    for k in range(3):
        np.add.at(n, T[:, k], fn)
    return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)


def tube_uv(pts, radii, sides, tile=.30):
    """the tube() sweep with a seam column and bark UVs: u around in whole tiles, v along the length, both in tiles of `tile` m"""
    n = len(pts)
    T = np.gradient(pts, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9
    a = np.cross(T[0], [0, 0, 1.0])
    if np.linalg.norm(a) < 1e-3:
        a = np.cross(T[0], [1.0, 0, 0])
    a /= np.linalg.norm(a)
    around = max(1, round(2 * math.pi * radii[0] / tile))
    V, N, UV = [], [], []
    length = 0.0
    for i in range(n):
        if i:
            a = a - T[i] * np.dot(a, T[i])
            a /= np.linalg.norm(a) + 1e-9
            length += float(np.linalg.norm(pts[i] - pts[i - 1]))
        b = np.cross(T[i], a)
        for k in range(sides + 1):
            th = 2 * math.pi * k / sides
            d = a * math.cos(th) + b * math.sin(th)
            V.append(pts[i] + d * radii[i])
            N.append(d)
            UV.append((k / sides * around, length / tile))
    m = sides + 1
    F = [(i * m + k, i * m + k + 1, (i + 1) * m + k + 1, (i + 1) * m + k) for i in range(n - 1) for k in range(sides)]
    return V, N, UV, F


def bake_rock(rock, outdir, size_color=2048, size_normal=1024, faces=6000):
    """a light copy of the outcrop for the game, its procedural stone baked into colour and normal maps (Cycles)"""
    sc = bpy.context.scene
    bpy.ops.object.select_all(action='DESELECT')
    rock.select_set(True)
    bpy.context.view_layer.objects.active = rock
    bpy.ops.object.duplicate()
    low = bpy.context.active_object
    low.name = 'RockLow'
    low.data = low.data.copy()
    low.data.materials.clear()
    dec = low.modifiers.new('Decimate', 'DECIMATE')
    dec.ratio = faces / len(rock.data.polygons)
    bpy.ops.object.modifier_apply(modifier=dec.name)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(55), island_margin=.006)
    bpy.ops.object.mode_set(mode='OBJECT')
    mat = bpy.data.materials.new('RockBake')
    mat.use_nodes = True
    low.data.materials.append(mat)
    node = mat.node_tree.nodes.new('ShaderNodeTexImage')
    mat.node_tree.nodes.active = node
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = 8
    sc.render.bake.use_selected_to_active = True
    sc.render.bake.cage_extrusion = .06
    sc.render.bake.max_ray_distance = .15
    sc.render.bake.margin = 8
    out = {}
    for kind, size, name in (('DIFFUSE', size_color, 'T_Sakura_Rock_BaseColor'), ('NORMAL', size_normal, 'T_Sakura_Rock_Normal')):
        img = bpy.data.images.new(name, size, size, alpha=False, float_buffer=False, is_data=kind == 'NORMAL')
        node.image = img
        if kind == 'NORMAL':
            img.colorspace_settings.name = 'Non-Color'
        bpy.ops.object.select_all(action='DESELECT')
        rock.select_set(True)
        low.select_set(True)
        bpy.context.view_layer.objects.active = low
        if kind == 'DIFFUSE':
            sc.render.bake.use_pass_direct = sc.render.bake.use_pass_indirect = False
            sc.render.bake.use_pass_color = True
            bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'})
        else:
            sc.render.bake.normal_space = 'TANGENT'
            bpy.ops.object.bake(type='NORMAL')
        img.filepath_raw = os.path.join(outdir, name + '.png')
        img.file_format = 'PNG'
        img.save()
        out[kind] = img.filepath_raw
        print('BAKED', name, flush=True)
    sc.render.engine = 'BLENDER_EEVEE'
    # vertices split where the UVs are cut
    me = low.data
    me.calc_loop_triangles()
    uvl = me.uv_layers.active.data
    key, V, N, UV, T = {}, [], [], [], []
    for tri in me.loop_triangles:
        idx = []
        for li in tri.loops:
            loop = me.loops[li]
            uv = tuple(np.round(uvl[li].uv, 6))
            k = (loop.vertex_index, uv)
            if k not in key:
                key[k] = len(V)
                V.append(tuple(me.vertices[loop.vertex_index].co))
                N.append(tuple(me.vertices[loop.vertex_index].normal))
                UV.append(uv)
            idx.append(key[k])
        T.append(idx)
    return np.array(V), np.array(N), np.array(UV), np.array(T, np.int64)


def export_unity(unity_dir):
    """the reveal for the game: land meshes (sakura_land.bytes) and timeline, camera and staging (sakura_reveal.json) next to this
    script, the baked stone maps into the game's Reveal/Textures folder"""
    import json, struct
    S = build(25)
    tex = os.path.join(unity_dir, 'Textures')
    os.makedirs(tex, exist_ok=True)
    meshes = []

    def add(name, V, T, N=None, UV=None, C=None):
        V = np.asarray(V, float)
        T = np.asarray(T, np.int64)
        if N is None:
            N = vertex_normals(V, T)
        meshes.append((name, stage(V), stage(N), T[:, ::-1].copy(), None if UV is None else np.asarray(UV, float), None if C is None else np.asarray(C, float)))
        print('MESH %-10s %7d verts %7d tris' % (name, len(V), len(T)), flush=True)

    # the outcrop (baked) and the wood with bark UVs; the roots' foot moss in the red channel
    rock = bpy.data.objects['Rock']
    V, N, UV, T = bake_rock(rock, tex)
    add('Rock', V, T, N, UV)
    V, N, UV, F = [], [], [], []
    for pts, radii, sides in KEEP['branches']:
        v, n, uv, f = tube_uv(pts, radii, sides)
        off = len(V)
        V += v
        N += n
        UV += uv
        F += [tuple(x + off for x in fc) for fc in f]
    V = np.array(V)
    foot = sstep(ROCK[2] + 1.75, ROCK[2] + 1.25, V[:, 2])
    C = np.stack([foot, np.zeros(len(V)), np.zeros(len(V)), np.ones(len(V))], 1)
    add('Wood', V, triangles(F), np.array(N), np.array(UV), C)

    # blossoms: each flower of the crown as one card (a painted flower, four variants), the hero cluster and the soft masses as modelled
    cc, cn, cs, ct = KEEP['cards']
    r2 = np.random.default_rng(5)
    V, N, UV, C, F = [], [], [], [], []
    for i in range(len(cc)):
        n = cn[i]
        t1 = np.cross(n, r2.normal(size=3))
        t1 /= np.linalg.norm(t1)
        t2 = np.cross(n, t1)
        h = cs[i] * 1.06
        cell = i % 4
        u0, v0 = (cell % 2) * .5, (cell // 2) * .5
        b = len(V)
        for du, dv in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            V.append(cc[i] + (t1 * du + t2 * dv) * h + n * cs[i] * .04)
            N.append(n)
            UV.append((u0 + (du + 1) * .25, v0 + (dv + 1) * .25))
            C.append((1 - .02 * ct[i], 1 - .27 * ct[i], 1 - .15 * ct[i], 1))
        F.append((b, b + 1, b + 2, b + 3))
    add('Flowers', V, triangles(F), np.array(N), np.array(UV), np.array(C))
    BV, BF, BC = KEEP['blossoms']
    v0, v1, f0, f1 = KEEP['hero_range']
    for name, (va, vb, fa, fb) in (('Hero', (v0, v1, f0, f1)), ('Masses', (v1, len(BV), f1, len(BF)))):
        T = triangles(BF[fa:fb]) - va
        add(name, BV[va:vb], T, None, None, BC[va:vb])

    # mountains: vertex colours, alpha = how much of the colour glows (the haze is added in the game)
    for name, V, C, F in KEEP['mountains']:
        add(name, V, triangles(F), np.tile([0, -1.0, 0], (len(V), 1)), None, C)

    path = os.path.join(HERE, 'sakura_land.bytes')
    with open(path, 'wb') as fh:
        fh.write(b'SKLD')
        fh.write(struct.pack('<ii', 1, len(meshes)))
        for name, V, N, T, UV, C in meshes:
            nb = name.encode('utf-8')
            fh.write(struct.pack('<i', len(nb)) + nb)
            fh.write(struct.pack('<iii', len(V), len(T), (1 if UV is not None else 0) | (2 if C is not None else 0)))
            fh.write(V.astype('<f4').tobytes())
            fh.write(N.astype('<f4').tobytes())
            if UV is not None:
                fh.write(UV.astype('<f4').tobytes())
            if C is not None:
                fh.write(C.astype('<f4').tobytes())
            fh.write(T.astype('<u4').tobytes())
    print('LAND', path, os.path.getsize(path) // 1024, 'KB', flush=True)

    SH = shots(S['hero'], S['roots_at'])
    fl = S['flowers']
    pick = np.random.default_rng(9).choice(len(fl), min(4000, len(fl)), replace=False)
    js = {
        'skinId': 'paddle.sakura', 'length': LENGTH, 'z0': Z0, 'yaw': YAW,
        'tg': T_GATHER, 'ts': T_STORM, 'te': T_EYE, 'tb': T_BURST, 'tc': T_CALM, 'tw': T_SWAP,
        'channels': [{'name': k, 't': [float(a) for a, _ in keys], 'v': [float(b) for _, b in keys]} for k, keys in CUES.items()],
        'shots': [{'t0': t0, 't1': t1, 'e0': stage(e0).tolist(), 'e1': stage(e1).tolist(), 'g0': stage(g0).tolist(), 'g1': stage(g1).tolist(),
                   'lens': float(lens), 'fstop': float(fs)} for t0, t1, e0, e1, g0, g1, lens, fs in SH],
        'endLens': END_LENS,
        'hero': stage(S['hero']).tolist(), 'rootsAt': stage(S['roots_at']).tolist(), 'rock': stage(ROCK).tolist(),
        'sun': stage((62, 232, 27)).tolist(), 'sunRadius': 9.0,
        'flowers': stage(fl[pick]).astype(float).ravel().round(4).tolist(),
    }
    with open(os.path.join(HERE, 'sakura_reveal.json'), 'w') as fh:
        json.dump(js, fh)
    print('JSON written', len(js['shots']), 'shots', len(pick), 'flower sources', flush=True)


if MODE == 'still':
    run([int(x) for x in ARGS[2].split(',')], os.path.join(WORK, ARGS[4] if len(ARGS) > 4 else 'reveal_stills'), int(ARGS[3]) if len(ARGS) > 3 else 50)
elif MODE == 'frames':
    run(list(range(int(ARGS[2]), int(ARGS[3]) + 1)), os.path.join(WORK, ARGS[5] if len(ARGS) > 5 else 'reveal_frames'), int(ARGS[4]) if len(ARGS) > 4 else 100)
elif MODE == 'export':
    export_unity(os.path.abspath(ARGS[2]))
