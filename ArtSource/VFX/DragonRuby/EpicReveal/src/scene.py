"""Film plates: the dragon and the paddle (FG) and the room, broken floor and stones (BG), each with depth.

    blender --background --factory-startup --python scene.py -- <out dir> <f0> <f1> <step> [w h samples] [list=f,f,f] [still=1]

Frames that exist are skipped, so a stopped run goes on where it was. FG has alpha and is cut by the floor (holdout), so smoke,
fire and lightning can be laid between the plates by depth (comp.py).
"""
import math, os, sys, time
import bpy
import numpy as np
from mathutils import Matrix, Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bl, rig
import timeline as T
import OpenImageIO as oiio

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REPO = os.path.dirname(os.path.dirname(ROOT))
A = sys.argv[sys.argv.index('--') + 1:]
KW = dict(x.split('=') for x in A if '=' in x)
A = [x for x in A if '=' not in x]
OUT = os.path.join(ROOT, A[0])
os.makedirs(OUT, exist_ok=True)
W, H, SMP = (int(x) for x in A[4:7]) if len(A) > 6 else (960, 540, 16)
FRAMES = [int(x) for x in KW['list'].split(',')] if 'list' in KW else list(range(int(A[1]), int(A[2]), int(A[3])))
FRAMES = [f for f in FRAMES if not os.path.exists('%s/z_%04d.exr' % (OUT, f))]
if not FRAMES:
    print('nothing to do')
    sys.exit()
PS = T.PS
sc = bl.reset(w=W, h=H, samples=SMP)
sc.render.fps = T.FPS
sc.eevee.use_raytracing = KW.get('rt', '1') == '1'
sc.render.film_transparent = True
sc.render.use_motion_blur = KW.get('mb', '1') == '1'
sc.render.motion_blur_shutter = .5
sc.eevee.motion_blur_steps = int(KW.get('mbs', '2'))
sc.eevee.use_shadows = True
sc.world.use_nodes = True
BGN = sc.world.node_tree.nodes['Background']
CF, CB = bpy.data.collections.new('FG'), bpy.data.collections.new('BG')
sc.collection.children.link(CF), sc.collection.children.link(CB)


def move(o, col):
    for c in list(o.users_collection):
        c.objects.unlink(o)
    col.objects.link(o)
    return o


# ---- floor, hole, walls -----------------------------------------------------------------------------------------------------------------
def rock(g, pos, lvl):
    """dark basalt with molten veins; returns colour, roughness, bump height, emission amount"""
    n = g.noise(pos, 4., 6., .62)
    n2 = g.noise(pos, 22., 4., .6)
    c = g.ramp(g.add(g.mul(n, .7), g.mul(n2, .3)), [(.30, (.010, .009, .009)), (.55, (.040, .034, .031)), (.75, (.085, .070, .060))])
    return c, g.add(g.mul(n, .8), g.mul(n2, .35))


def fire_col(g, x):
    return g.ramp(x, [(.0, (.18, .006, .0)), (.35, (.95, .085, .004)), (.70, (1., .34, .03)), (1., (1., .72, .28))])


VAL = {}


def mat_floor(name, walls=False, piece=False):
    m, g, p, out = bl.material(name)
    pos = g.attr('rest', 'Vector')
    x, y, z = g.sep(pos)
    geo = g.new('ShaderNodeNewGeometry')
    if walls:
        nx, ny, nz = g.sep(geo.outputs['True Normal'])
        ds = []
        for c, nn in ((x, nx), (y, ny), (z, nz)):
            q = g.math('ABSOLUTE', g.math('SUBTRACT', c, g.mul(g.math('ROUND', g.mul(c, 1 / T.CELL)), T.CELL)))
            ds.append(g.math('ADD', q, g.mul(g.math('ABSOLUTE', nn), 9.)))
        d = g.math('MINIMUM', g.math('MINIMUM', ds[0], ds[1]), ds[2])
    else:
        ds = [g.math('ABSOLUTE', g.math('SUBTRACT', c, g.mul(g.math('ROUND', g.mul(c, 1 / T.CELL)), T.CELL))) for c in (x, y)]
        d = g.math('MINIMUM', *ds)
    ln = g.smooth(d, T.LINE * .5 - .003, T.LINE * .5 + .003, 1., 0.)
    tile = g.mix(ln, (.80, .80, .80, 1), (.055, .055, .055, 1))
    if walls:
        g.put(p.inputs['Base Color'], tile)
        p.inputs['Roughness'].default_value = .62
        return m
    v = {k: g.value(k) for k in ('char', 'charedge', 'ring', 'ringa', 'crack', 'hot')}
    VAL.setdefault('floor', []).append(m)
    r = g.math('SQRT', g.add(g.mul(x, x), g.mul(y, y)))
    nz = g.noise(pos, 1.7, 5., .62)
    nf = g.noise(pos, 9., 5., .65)
    q = g.sub(g.add(v['char'], g.mul(g.sub(nz, .5), 1.1)), r)                        # > 0 inside the burnt area
    q = g.add(q, g.mul(g.sub(nf, .5), .35))
    cm = g.smooth(q, 0., .38)
    burnt = g.ramp(nf, [(.30, (.008, .0075, .0075)), (.55, (.030, .026, .024)), (.80, (.085, .075, .068))])
    burnt = g.mix(g.mul(ln, .8), burnt, (.004, .004, .004, 1))
    col = g.mix(cm, tile, burnt)
    rc, rh = rock(g, pos, None)
    top = g.attr('top')
    col = g.mix(top, rc, col)
    COL = col
    g.put(p.inputs['Roughness'], g.mixf(g.mul(cm, top), g.mixf(top, .8, .55), g.add(.42, g.mul(nf, .5))))
    # molten cracks
    nd = g.new('ShaderNodeTexNoise')
    g.put(nd.inputs['Vector'], pos)
    nd.inputs['Scale'].default_value, nd.inputs['Detail'].default_value = 1.9, 5.
    nd.inputs['Roughness'].default_value = .66
    wv = g.vmath('ADD', pos, g.vmath('MULTIPLY', g.vmath('SUBTRACT', nd.outputs[1], (.5, .5, .5)), (.75, .75, .0)))
    vd = g.voronoi(wv, 1.55, 'DISTANCE_TO_EDGE')
    vd2 = g.voronoi(wv, 4.6, 'DISTANCE_TO_EDGE')
    thin = g.add(g.smooth(vd, g.mul(g.smooth(r, 3.4, .9), .034), 0.), g.mul(g.smooth(vd2, g.mul(g.smooth(r, 2.0, .9), .020), 0.), .7))
    ck = g.mul(g.mul(thin, g.smooth(r, 3.3, .7)), g.mul(v['crack'], g.smooth(nz, .38, .60)))
    soot = g.mul(g.mul(g.smooth(vd, g.mul(g.smooth(r, 3.4, .9), .11), .0), g.smooth(nz, .34, .52)), g.math('MINIMUM', g.mul(v['crack'], 1.6), 1.))
    g.put(p.inputs['Base Color'], g.mix(g.mul(g.mul(soot, top), .9), COL, (.012, .010, .010, 1)))
    # the ring: a molten groove, a thin one outside and ticks between them; it draws itself from the back to the front
    an = g.math('DIVIDE', g.math('ABSOLUTE', g.math('ARCTAN2', x, y)), math.pi)
    seen = g.smooth(g.sub(v['ringa'], an), -.02, .06)
    dr = g.math('ABSOLUTE', g.sub(g.add(r, g.mul(g.sub(nf, .5), .02)), 1.30))
    dr2 = g.math('ABSOLUTE', g.sub(r, 1.44))
    tk = g.math('ABSOLUTE', g.sub(g.math('FRACT', g.mul(an, 24.)), .5))
    tick = g.mul(g.smooth(tk, .10, .05), g.mul(g.smooth(r, 1.34, 1.35), g.smooth(r, 1.42, 1.41)))
    rg = g.add(g.add(g.smooth(dr, .040, .008), g.mul(g.smooth(dr2, .012, .004), .8)), g.mul(tick, .7))
    rg = g.mul(g.mul(rg, v['ring']), g.mul(seen, g.smooth(nf, .15, .60)))
    fr = g.mul(g.mul(g.smooth(q, -.03, .05), g.smooth(q, .22, .06)), g.mul(v['charedge'], g.smooth(nf, .38, .66)))
    e = g.mul(g.add(g.add(g.mul(ck, .62), g.mul(rg, 1.6)), g.mul(fr, .9)), top)
    # broken faces glow while they are fresh
    side = g.mul(g.mul(g.sub(1., top), v['hot']), g.math('POWER', g.smooth(nf, .42, .78), 1.6))
    e = g.add(e, side)
    ec = g.vmath('SCALE', fire_col(g, g.math('MINIMUM', g.mul(e, .55), 1.)), s=g.mul(e, 7.))
    if piece:                                                    # flying stones: fire from below, sky from behind, by their facing (cheaper than lamps for 480 pieces)
        nx_, ny_, nz_ = g.sep(geo.outputs['Normal'])
        px_, py_, pz_ = g.sep(geo.outputs['Position'])
        lowl = g.mul(g.math('POWER', g.math('MAXIMUM', g.add(g.mul(nz_, -.62), .38), 0.), 1.5), g.mul(v['ring'], g.math('EXPONENT', g.mul(g.math('MAXIMUM', pz_, 0.), -.38))))
        inl = g.math('DIVIDE', g.add(g.mul(nx_, px_), g.mul(ny_, py_)), g.math('SQRT', g.add(g.add(g.mul(px_, px_), g.mul(py_, py_)), .05)))
        lowl = g.mul(lowl, g.sub(1.1, g.mul(inl, .5)))
        sky = g.math('POWER', g.math('MAXIMUM', g.add(g.add(g.mul(nx_, -.36), g.mul(ny_, .62)), g.mul(nz_, .66)), 0.), 1.6)
        tex = g.vmath('SCALE', g.vmath('ADD', g.mix(top, rc, COL), (.035, .032, .030)), s=1.)
        tex = g.vmath('SCALE', tex, s=g.smooth(pz_, .06, .40))       # only once it flies
        ec = g.vmath('ADD', ec, g.vmath('MULTIPLY', tex, g.vmath('ADD', g.vmath('SCALE', (1., .30, .055), s=g.mul(lowl, 11.)), g.vmath('SCALE', (.30, .48, 1.), s=g.mul(sky, 1.5)))))
    g.put(p.inputs['Emission Color'], ec)
    p.inputs['Emission Strength'].default_value = 1.
    h = g.sub(g.mul(rh, g.mixf(top, 1., g.mul(cm, .5))), g.mul(thin, g.mul(top, g.smooth(v['crack'], .3, 1.))))
    g.put(p.inputs['Normal'], g.bump(h, .55, .03))
    return m


def mat_shaft():
    m, g, p, out = bl.material('Shaft')
    pos = g.attr('rest', 'Vector')
    x, y, z = g.sep(pos)
    c, h = rock(g, pos, None)
    g.put(p.inputs['Base Color'], c)
    p.inputs['Roughness'].default_value = .75
    v = g.value('hole')
    VAL.setdefault('floor', []).append(m)
    vd = g.voronoi(g.vmath('MULTIPLY', pos, (1., 1., .55)), 3.6, 'DISTANCE_TO_EDGE')
    deep = g.smooth(z, -.3, -3.4)
    e = g.mul(v, g.add(g.mul(g.smooth(vd, .085, .0), g.add(.30, g.mul(deep, 1.6))), g.mul(g.math('POWER', deep, 2.), 1.4)))
    g.put(p.inputs['Emission Color'], fire_col(g, g.math('MINIMUM', g.mul(e, .5), 1.)))
    g.put(p.inputs['Emission Strength'], g.mul(e, 5.))
    g.put(p.inputs['Normal'], g.bump(h, .8, .05))
    return m


def clear_view(R):
    """stones that would pass between the lens and the hero are left out for the whole of that shot"""
    sc_, f0 = R['scale'].copy(), int(R['f0'])
    for i, (a, b, box) in enumerate([(5.0, 7.0, (.36, .5)), (7.0, 8.8, (.6, .5)), (8.8, 10.4, (.24, .5)), (10.4, 13.2, (.42, .5)), (13.2, 15.8, (.62, .5)), (15.8, 18.0, (.17, .5)), (18.0, 20.6, (.30, .5)), (25.0, 27.0, (.13, .5))]):
        off = OFF if a >= 25 else 0
        hit = np.zeros(sc_.shape[1], bool)
        ff = np.arange(int(round(a * T.FPS)), int(round(b * T.FPS)))
        ks = np.clip(ff + off - f0, 0, len(sc_) - 1)
        for f, k in zip(ff[::2], ks[::2]):
            pos, look, lens, roll, focus, fs = T.camera(f / T.FPS)
            fw = T.unit(look - pos)
            rt = T.unit(np.cross(fw, [0, 0, 1.]))
            up = np.cross(rt, fw)
            d = R['pos'][k] - pos
            z = d @ fw
            q = lens / 36 / np.maximum(z, .05)
            hit |= (z > 0) & (z < (focus if a < 25 else 4.6) + .15) & (np.abs(d @ rt * q) < box[0]) & (np.abs(d @ up * q) < box[1])
        n0 = (sc_[ks] > 0).any(0).sum()
        sc_[np.ix_(ks, np.flatnonzero(hit))] = 0
        print('CLEAR', a, 'hidden', int(hit.sum()), 'of', int(n0))
    return sc_


OFF = -210                                                       # the last wide shot plays an earlier stretch of the orbit


def build_floor():
    R = dict(np.load(ROOT + '/cache/rigid.npz'))
    R['scale'] = clear_view(R)
    fm = mat_floor('Floor')
    # static floor: rings from the broken disc to beyond the walls
    rad = np.concatenate([[1.125], np.linspace(1.3, 9.2, 26)])
    n = 192
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    V = np.stack([np.outer(rad, np.cos(a)), np.outer(rad, np.sin(a)), np.zeros((len(rad), n)) - .0015], -1).reshape(-1, 3)
    i, k = np.meshgrid(np.arange(len(rad) - 1), np.arange(n), indexing='ij')
    F = np.stack([i * n + k, (i + 1) * n + k, (i + 1) * n + (k + 1) % n, i * n + (k + 1) % n], -1).reshape(-1, 4)
    fl = move(bl.mesh('FloorBroken', V, F, dict(rest=V, top=np.ones(len(V))), fm), CB)
    V = np.vstack([[0, 0, .001], np.stack([1.2 * np.cos(a), 1.2 * np.sin(a), 0 * a + .001], 1)])
    cap = move(bl.mesh('Cap', V, [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)], dict(rest=V, top=np.ones(len(V))), fm), CB)
    # the ground under the slabs
    rad = np.linspace(.57, 1.35, 10)
    V = np.stack([np.outer(rad, np.cos(a)), np.outer(rad, np.sin(a)), np.zeros((len(rad), n)) - .115], -1).reshape(-1, 3)
    V[:, 2] += .012 * np.sin(V[:, 0] * 31) * np.cos(V[:, 1] * 27)
    i, k = np.meshgrid(np.arange(len(rad) - 1), np.arange(n), indexing='ij')
    F = np.stack([i * n + k, (i + 1) * n + k, (i + 1) * n + (k + 1) % n, i * n + (k + 1) % n], -1).reshape(-1, 4)
    gr = move(bl.mesh('Ground', V, F, dict(rest=V, top=np.zeros(len(V))), fm), CB)
    # the shaft
    zz = -np.linspace(.10, 5.2, 70)
    r = .60 + .05 * np.sin(zz[:, None] * 5 + 3 * np.cos(a * 3)) + .045 * np.sin(a * 7 + zz[:, None] * 9) + .02 * np.sin(a * 17 - zz[:, None] * 21) - .03 * (zz[:, None] > -.3)
    V = np.stack([r * np.cos(a), r * np.sin(a), np.repeat(zz[:, None], n, 1)], -1).reshape(-1, 3)
    i, k = np.meshgrid(np.arange(len(zz) - 1), np.arange(n), indexing='ij')
    F = np.stack([i * n + k, (i + 1) * n + k, (i + 1) * n + (k + 1) % n, i * n + (k + 1) % n], -1).reshape(-1, 4)
    sm = mat_shaft()
    sh = move(bl.mesh('Shaft', V, F, dict(rest=V), sm), CB)
    a2 = np.linspace(0, 2 * np.pi, 48, endpoint=False)
    V = np.vstack([[0, 0, -5.1], np.stack([.8 * np.cos(a2), .8 * np.sin(a2), 0 * a2 - 5.1], 1)])
    F = np.array([(0, 1 + i, 1 + (i + 1) % 48) for i in range(48)])
    lv = move(bl.mesh('Lava', V, F, dict(rest=V), sm), CB)
    # pieces: placed by a table of positions and quaternions
    nf, n = R['pos'].shape[:2]
    pid = R['id'].astype(int)
    tb = move(rig.table_object('RigidTable', R['pos'].reshape(-1, 3), dict(qv=R['quat'][..., :3].reshape(-1, 3), qw=R['quat'][..., 3].ravel(), sc=R['scale'].ravel())), CB)
    o = move(bl.mesh('Pieces', R['V'], R['F'], dict(rest=R['rest'], top=R['top'], id=R['id'], loc=R['V']), mat_floor('Stone', piece=True), smooth=False), CB)
    g = rig.GN('RigidPose')
    geo = g.table(tb)
    f = g.sub(g.new('GeometryNodeInputSceneTime').outputs['Frame'], float(R['f0']))
    fo = g.new('ShaderNodeValue')
    f = g.math('MINIMUM', g.math('MAXIMUM', g.add(f, fo.outputs[0]), 0.), nf - 1.001)
    fi = g.math('FLOOR', f)
    fu = g.sub(f, fi)
    b0 = g.add(g.mul(fi, float(n)), g.named('id'))
    b1 = g.add(b0, float(n))
    pos = g.new('GeometryNodeInputPosition').outputs[0]
    P = g.vlerp(g.sample(geo, pos, b0), g.sample(geo, pos, b1), fu)
    qv = g.vlerp(g.sample(geo, g.named('qv', 'FLOAT_VECTOR'), b0), g.sample(geo, g.named('qv', 'FLOAT_VECTOR'), b1), fu)
    qw = g.mixf(fu, g.sample(geo, g.named('qw'), b0, 'FLOAT'), g.sample(geo, g.named('qw'), b1, 'FLOAT'))
    ln = g.math('SQRT', g.add(g.mul(qw, qw), g.vmath('DOT_PRODUCT', qv, qv)))
    qv, qw = g.vscale(qv, g.math('DIVIDE', 1., ln)), g.math('DIVIDE', qw, ln)
    loc = g.vscale(g.named('loc', 'FLOAT_VECTOR'), g.sample(geo, g.named('sc'), b0, 'FLOAT'))
    c1 = g.vadd(g.vmath('CROSS_PRODUCT', qv, loc), g.vscale(loc, qw))
    rot = g.vadd(loc, g.vscale(g.vmath('CROSS_PRODUCT', qv, c1), 2.))
    sp = g.new('GeometryNodeSetPosition')
    g.l.new(g.inp.outputs[0], sp.inputs[0])
    g.put(sp.inputs['Position'], g.vadd(P, rot))
    g.l.new(sp.outputs[0], g.out.inputs[0])
    o.modifiers.new('Pose', 'NODES').node_group = g.tree
    # the room
    h, t = T.ROOM_HALF, T.ROOM_H
    wm = mat_floor('Walls', True)
    V = np.array([(-h, -h, 0), (h, -h, 0), (h, h, 0), (-h, h, 0), (-h, -h, t), (h, -h, t), (h, h, t), (-h, h, t)], float)
    wl = move(bl.mesh('Walls', V, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)], dict(rest=V), wm, smooth=False), CB)
    whole = move(bl.mesh('FloorWhole', V[:4], [(0, 1, 2, 3)], dict(rest=V[:4]), wm, smooth=False), CB)
    return dict(cap=cap, broken=[fl, gr, sh, lv, o], whole=[whole], walls=wl, off=fo)


# ---- the paddle -----------------------------------------------------------------------------------------------------------------------------
EYE_P = (.041, .350)                                             # the dragon's eye in the painting (paddle metres)


def arrival():
    """when the pattern reaches each point of the paddle (x, z): one stretch for every close-up"""
    w, h = 384, 768
    x, z = np.meshgrid(np.linspace(-.12, .12, w), np.linspace(-.01, .43, h))
    t = np.full(x.shape, 24.6)

    def burst(cx, cz, t0, t1, R):
        return t0 + (t1 - t0) * np.hypot(x - cx, z - cz) / R

    d = np.hypot(x - EYE_P[0], z - EYE_P[1])
    t = np.minimum(t, 20.70 + .85 * np.minimum(d, .062) / .062 + np.maximum(d - .062, 0) * 60)
    P = np.array([(-.030, .372), (-.052, .335), (-.045, .300), (-.010, .272), (.022, .245), (.034, .205)])
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    for u in np.linspace(0, 1, 60):
        cx, cz = np.interp(u * L[-1], L, P[:, 0]), np.interp(u * L[-1], L, P[:, 1])
        t = np.minimum(t, 21.55 + .85 * u + .33 * (np.hypot(x - cx, z - cz) / .04) ** 2)
    t = np.minimum(t, burst(.070, .271, 22.58, 23.20, .058))
    grip = np.interp(z, [0, .034, .036, .170, .20], [24.80, 24.22, 24.00, 23.42, 23.15])
    k = T.sstep(.172, .215, z)
    t = np.where(z < .215, np.minimum(np.where(k > 0, t, 99), 99) * k + grip * (1 - k), t)
    rng = np.random.default_rng(2)
    nz = np.zeros_like(t)
    for o in range(4):
        s = 2 ** o
        for _ in range(6):
            a, ph = rng.uniform(0, 6.28), rng.uniform(0, 6.28)
            nz += np.sin((x * np.cos(a) + z * np.sin(a)) * 90 * s + ph) / s / 6
    return (t + nz * .045).astype(np.float32), w, h


def reveal_mask(g, time, lead):
    """0..1 pattern and heat at this pixel; lead: how early the bright lines come"""
    tc = g.new('ShaderNodeTexCoord')
    x, y, z = g.sep(tc.outputs['Object'])
    im = bpy.data.images.get('Arrival')
    if im is None:
        t, w, h = arrival()
        im = bpy.data.images.new('Arrival', w, h, alpha=False, float_buffer=True)
        im.colorspace_settings.name = 'Non-Color'
        px = np.ones((h, w, 4), np.float32)
        px[..., :3] = (t[..., None] - 20) / 5
        im.pixels.foreach_set(px.ravel())
    ti = g.new('ShaderNodeTexImage')
    ti.image, ti.extension = im, 'EXTEND'
    g.put(ti.inputs[0], g.comb(g.math('DIVIDE', g.add(x, .12), .24), g.math('DIVIDE', g.add(z, .01), .44), 0.))
    arr = g.add(g.mul(g.sep(ti.outputs[0])[0], 5.), 20.)
    age = g.add(g.sub(time, arr), lead)
    return age


def build_paddle():
    path = REPO + '/ArtSource/Paddles/DragonRuby/DragonRubyPaddle.blend'
    with bpy.data.libraries.load(path) as (a, b):
        b.objects = list(a.objects)
    obs = {o.name: o for o in b.objects}
    root = obs['DragonRubyPaddle']
    for o in obs.values():
        CF.objects.link(o)
    root.scale = (PS,) * 3
    res = dict(root=root, mats=[])
    for nm in ('DragonRuby_Head', 'DragonRuby_Grip'):
        m = obs[nm].data.materials[0]
        g = bl.N(m.node_tree)
        p = next(x for x in g.n if x.type == 'BSDF_PRINCIPLED')
        out = next(x for x in g.n if x.type == 'OUTPUT_MATERIAL')
        grip = nm.endswith('Grip')
        time = g.value('time', 0.)
        src = {k: p.inputs[k].links[0].from_socket if p.inputs[k].is_linked else None for k in ('Base Color', 'Roughness', 'Metallic', 'Normal')}
        base = src['Base Color']
        r, gg, b = g.new('ShaderNodeSeparateColor'), None, None
        g.put(r.inputs[0], base)
        lum = g.math('MAXIMUM', g.mul(r.outputs[1], 1.5), g.mul(r.outputs[0], .5))
        gold = g.smooth(r.outputs[1], .10, .45)
        age = reveal_mask(g, time, g.mul(g.add(g.mul(gold, .20), g.mul(g.smooth(lum, .05, .5), .06)), 1.))
        R = g.smooth(age, .06, .34)
        heat = g.mul(g.smooth(age, -.02, .05), g.math('EXPONENT', g.mul(g.math('MAXIMUM', age, 0.), -4.2)))
        coal = g.mul(g.smooth(age, .0, .2), g.math('EXPONENT', g.mul(g.math('MAXIMUM', age, 0.), -1.1)))
        g.put(p.inputs['Base Color'], g.mix(R, (.0065, .0065, .0075, 1), base))
        g.put(p.inputs['Roughness'], g.mixf(R, .46, src['Roughness'] if src['Roughness'] else p.inputs['Roughness'].default_value))
        if src['Metallic']:
            g.put(p.inputs['Metallic'], g.mul(R, src['Metallic']))
        if not grip:                                             # the bare ground stays as black as the sheet that burns away over it, its shine comes with the colour
            sR = g.smooth(age, .12, .95)
            for k_ in ('Specular IOR Level', 'Coat Weight'):
                if not p.inputs[k_].is_linked:
                    print('SPEC', nm, k_, p.inputs[k_].default_value)
                    g.put(p.inputs[k_], g.mul(sR, p.inputs[k_].default_value))
        if src['Normal'] and not grip:
            nd = src['Normal'].node
            st = nd.inputs['Strength'].default_value
            g.put(nd.inputs['Strength'], g.mul(R, st))
        if not grip:
            geo, w2o, o2w = g.new('ShaderNodeNewGeometry'), g.new('ShaderNodeVectorTransform', vector_type='NORMAL', convert_from='WORLD', convert_to='OBJECT'), g.new('ShaderNodeVectorTransform', vector_type='NORMAL', convert_from='OBJECT', convert_to='WORLD')
            g.l.new(geo.outputs['Normal'], w2o.inputs[0])
            ny = g.sep(w2o.outputs[0])[1]
            flat = g.comb(0., g.math('SIGN', ny), 0.)
            k = g.mul(g.smooth(g.math('ABSOLUTE', g.sep(g.new('ShaderNodeTexCoord').outputs['Object'])[1]), .0025, .0040), g.smooth(g.math('ABSOLUTE', ny), .12, .35))
            g.put(o2w.inputs[0], g.vmath('NORMALIZE', g.mix(k, w2o.outputs[0], flat)))
            g.put(p.inputs['Normal'], g.vmath('NORMALIZE', g.mix(R, o2w.outputs[0], src['Normal'])))
        # impact ripples on the black face
        tc = g.new('ShaderNodeTexCoord')
        x, y, z = g.sep(tc.outputs['Object'])
        hit = g.value('hit', 0.)
        d = g.math('SQRT', g.add(g.mul(x, x), g.math('POWER', g.sub(z, .285), 2.)))
        rp = g.math('SINE', g.sub(g.mul(d, 420.), g.mul(time, 46.)))
        rip = g.mul(g.mul(hit, hit), g.mul(g.smooth(rp, .30, 1.), g.math('EXPONENT', g.mul(d, -20.))))
        core = g.mul(hit, g.math('EXPONENT', g.mul(d, -52.)))
        # colour of the heat: white gold at first, then orange, then deep red
        lines = g.mul(g.add(.10, g.mul(g.math('MINIMUM', lum, 1.), 1.5)), .42 if grip else 1.)
        e = g.add(g.add(g.mul(g.mul(heat, lines), 1.5), g.mul(g.mul(coal, gold), .16)), g.add(g.mul(rip, .55), g.mul(core, 2.2)))
        g.put(p.inputs['Emission Color'], fire_col(g, g.math('MINIMUM', g.mul(e, .85), 1.)))
        g.put(p.inputs['Emission Strength'], g.mul(e, 7.))
        if grip:                                                 # burnt through: the ornate grip appears where the plain one goes
            tr, mx = g.new('ShaderNodeBsdfTransparent'), g.new('ShaderNodeMixShader')
            g.put(mx.inputs[0], g.math('GREATER_THAN', age, .0))
            g.l.new(tr.outputs[0], mx.inputs[1])
            g.l.new(p.outputs[0], mx.inputs[2])
            g.l.new(mx.outputs[0], out.inputs[0])
        res['mats'].append(m)
    # the plain grip: a smooth handle with a flared butt
    n, zz = 64, np.concatenate([[0, .0008, .003], np.linspace(.006, .166, 40)])
    prof = np.interp(zz, [0, .0008, .003, .008, .022, .034, .15, .166], [.0, .0125, .0160, .0178, .0178, .0158, .0152, .0165])
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    ca, sa = np.cos(a), np.sin(a)
    q = (np.abs(ca) ** 3.2 + np.abs(sa) ** 3.2) ** (-1 / 3.2)
    V = np.stack([np.outer(prof, ca * q), np.outer(prof * .84, sa * q), np.repeat(zz[:, None], n, 1)], -1).reshape(-1, 3)
    i, k = np.meshgrid(np.arange(len(zz) - 1), np.arange(n), indexing='ij')
    F = np.stack([i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k], -1).reshape(-1, 4)
    m, g, p, out = bl.material('PlainGrip')
    time = g.value('time', 0.)
    age = reveal_mask(g, time, .0)
    p.inputs['Base Color'].default_value = (.0065, .0065, .0075, 1)
    p.inputs['Roughness'].default_value = .36
    e = g.smooth(age, -.10, .02)
    g.put(p.inputs['Emission Color'], fire_col(g, e))
    g.put(p.inputs['Emission Strength'], g.mul(e, 7.))
    tr, mx = g.new('ShaderNodeBsdfTransparent'), g.new('ShaderNodeMixShader')
    g.put(mx.inputs[0], g.math('LESS_THAN', age, .02))
    g.l.new(tr.outputs[0], mx.inputs[1])
    g.l.new(p.outputs[0], mx.inputs[2])
    g.l.new(mx.outputs[0], out.inputs[0])
    o = move(bl.mesh('PlainGrip', V, F, None, m), CF)
    o.parent = root
    res['mats'].append(m)
    # the plain face: a flat black sheet over the relief, burnt away where the pattern comes
    hv = obs['DragonRuby_Head'].data
    v = np.empty(len(hv.vertices) * 3)
    hv.vertices.foreach_get('co', v)
    v = v.reshape(-1, 3)
    q = v[:, [0, 2]][np.lexsort((v[:, 0], v[:, 2]))]             # the outline: the right half of the convex hull, from the throat to the top
    R = []
    for a in q[q[:, 0] >= -1e-6]:
        while len(R) > 1 and (R[-1][0] - R[-2][0]) * (a[1] - R[-2][1]) - (R[-1][1] - R[-2][1]) * (a[0] - R[-2][0]) <= 1e-12:
            R.pop()
        R.append(a)
    R = np.array(R)
    d_ = np.gradient(R, axis=0)
    d_ /= np.linalg.norm(d_, axis=1)[:, None]
    R = R + np.stack([-d_[:, 1], d_[:, 0]], 1) * .0031            # onto the flat of the edge guard, clear of its rounding
    L_ = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(R, axis=0), axis=1))])
    k_ = np.linspace(0, L_[-1], 220)
    xm, zz = np.interp(k_, L_, R[:, 0]), np.interp(k_, L_, R[:, 1])
    ok = (zz > .163) & np.concatenate([[True], np.diff(zz) > 1e-7])
    xm, zz = np.maximum(xm[ok], 0.), zz[ok]
    print('FACE', len(zz), 'rows, x', xm[[0, len(xm) // 2, -1]].round(4), 'z', zz[[0, -1]].round(4))
    nx = 24
    u = np.linspace(-1, 1, nx)
    F = [(i * nx + k, i * nx + k + 1, (i + 1) * nx + k + 1, (i + 1) * nx + k) for i in range(len(zz) - 1) for k in range(nx - 1)]
    V1 = np.stack([np.outer(xm, u), np.full((len(zz), nx), -.0087), np.repeat(zz[:, None], nx, 1)], -1).reshape(-1, 3)
    V2 = V1 * [1, -1, 1]
    m, g, p, out = bl.material('PlainFace')
    time = g.value('time', 0.)
    age = reveal_mask(g, time, .27)
    p.inputs['Base Color'].default_value = (.0065, .0065, .0075, 1)
    p.inputs['Roughness'].default_value = .44
    p.inputs['Specular IOR Level'].default_value = .0            # black from every side: no Fresnel, only a faint even sheen
    sheen = g.new('ShaderNodeBsdfAnisotropic')
    sheen.inputs['Color'].default_value = (.0028, .0028, .0031, 1)
    sheen.inputs['Roughness'].default_value = .46
    both = g.new('ShaderNodeAddShader')
    g.l.new(p.outputs[0], both.inputs[0])
    g.l.new(sheen.outputs[0], both.inputs[1])
    x, y, z = g.sep(g.new('ShaderNodeTexCoord').outputs['Object'])
    hit = g.value('hit', 0.)
    d = g.math('SQRT', g.add(g.mul(x, x), g.math('POWER', g.sub(z, .285), 2.)))
    rp = g.math('SINE', g.sub(g.mul(d, 420.), g.mul(time, 46.)))
    rip = g.mul(g.mul(hit, hit), g.mul(g.smooth(rp, .30, 1.), g.math('EXPONENT', g.mul(d, -20.))))
    e = g.add(g.mul(rip, .55), g.mul(g.mul(hit, g.math('EXPONENT', g.mul(d, -52.))), 2.2))
    g.put(p.inputs['Emission Color'], fire_col(g, g.math('MINIMUM', g.mul(e, .85), 1.)))
    g.put(p.inputs['Emission Strength'], g.mul(e, 7.))
    tr, mx = g.new('ShaderNodeBsdfTransparent'), g.new('ShaderNodeMixShader')
    g.put(mx.inputs[0], g.math('LESS_THAN', age, .0))
    g.l.new(tr.outputs[0], mx.inputs[1])
    g.l.new(both.outputs[0], mx.inputs[2])
    g.l.new(mx.outputs[0], out.inputs[0])
    face = move(bl.mesh('PlainFace', np.vstack([V1, V2]), np.vstack([F, np.array(F)[:, ::-1] + len(V1)]), None, m), CF)
    face.parent = root
    res['mats'].append(m)
    res['face'] = face
    res['objs'] = [obs['DragonRuby_Head'], obs['DragonRuby_Grip'], o, face]
    res['grip'], res['plain'] = obs['DragonRuby_Grip'], o
    return res


# ---- the dragon --------------------------------------------------------------------------------------------------------------------------------
def burn(m):
    """glowing just before it enters the paddle's face"""
    g = bl.N(m.node_tree)
    out = next(x for x in g.n if x.type == 'OUTPUT_MATERIAL')
    src = out.inputs[0].links[0].from_socket
    d = g.attr('togo')
    n = g.noise(g.new('ShaderNodeTexCoord').outputs['Generated'], 30., 3.)
    d = g.add(d, g.mul(g.sub(n, .5), .10))
    e = g.add(g.mul(g.math('EXPONENT', g.mul(g.math('MAXIMUM', d, 0.), -5.5)), .55), g.mul(g.smooth(d, .16, .0), 1.0))
    em = g.new('ShaderNodeEmission')
    g.put(em.inputs[0], fire_col(g, g.math('MINIMUM', e, 1.)))
    g.put(em.inputs[1], g.mul(e, 5.))
    ad = g.new('ShaderNodeAddShader')
    g.l.new(src, ad.inputs[0])
    g.l.new(em.outputs[0], ad.inputs[1])
    g.l.new(ad.outputs[0], out.inputs[0])


# ---- lights ------------------------------------------------------------------------------------------------------------------------------------------
WARM, HOTC, COOL, FLASH, WHITE = (1, .36, .085), (1, .50, .17), (.34, .55, 1.), (.62, .76, 1.), (1, .97, .93)
LT = {}


def build_lights():
    for i in range(6):
        a = i / 6 * 2 * math.pi + .3
        o = bl.light('ring%d' % i, 'POINT', (1.35 * math.cos(a), 1.35 * math.sin(a), .42), WARM, 0, .35)
        o.data.use_shadow = False
        LT['ring%d' % i] = o
    LT['up'] = bl.light('up', 'AREA', (0, 0, .15), WARM, 0, 2.6)
    LT['up'].data.shape = 'DISK'
    LT['up'].rotation_euler = (math.pi, 0, 0)
    LT['hole'] = bl.light('hole', 'POINT', (0, 0, -.6), HOTC, 0, .3)
    for n, c, s in (('key', WHITE, 1.4), ('rim', COOL, 1.6), ('rim2', COOL, 1.6), ('sweep', WHITE, .25), ('flash', FLASH, 1.2), ('room', WHITE, 10.), ('front', WHITE, 6.)):
        LT[n] = bl.light(n, 'AREA', (0, 0, 5), c, 0, s)
    LT['mouth'] = bl.light('mouth', 'POINT', (0, 0, 0), (1, .42, .12), 0, .05)
    LT['mouth'].data.use_shadow = False
    LT['boom'] = bl.light('boom', 'POINT', (0, -1.2, 1.5), HOTC, 0, .5)
    LT['boom'].data.use_shadow = False
    LT['bolt'] = bl.light('bolt', 'POINT', (0, 0, 1.2), FLASH, 0, .2)


def aim(n, loc, tgt, watts, color=None, size=None):
    o = LT[n]
    o.location = loc
    o.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    o.data.energy = watts
    if color:
        o.data.color = color
    if size:
        o.data.size = size


def set_lights(t, cam):
    name = T.shot_at(t)[1]
    for o in LT.values():
        o.data.energy = 0
    ring, hole, st, room = T.level('ring', t), T.level('hole', t), T.strike_level(t), T.level('room', t)
    fk = lambda k, f=1.: .82 + .18 * math.sin(t * 17 * f + k * 2.1) * math.sin(t * 11.3 * f + k * 4.7) + .10 * math.sin(t * 31 + k)
    white = t >= T.T_ROOM
    BGN.inputs[0].default_value = (.045, .07, .14, 1)
    BGN.inputs[1].default_value = .35 + .8 * st
    if white:
        aim('room', (0, 0, T.ROOM_H - .1), (0, 0, 0), 760, WHITE, 11.)
        aim('front', (-2.6, -5.4, 3.8), (0, 0, 1.6), 500, WHITE, 3.0)
        aim('rim', (2.4, 3.6, 3.8), (0, 0, 1.6), 60, (1, .92, .84), 1.2)
        BGN.inputs[0].default_value, BGN.inputs[1].default_value = (1, 1, 1, 1), .42
        k = math.exp(-(t - T.T_ROOM) * 2.6)                      # the last of the fire on the paddle
        aim('boom', (.6, -2.4, 1.6), (0, 0, 1.5), 260 * k)
        return
    if room > 0:
        aim('room', (0, 0, T.ROOM_H - .1), (0, 0, 0), 620 * room, WHITE, 11.)
        BGN.inputs[1].default_value += .5 * room
    for i in range(6):
        LT['ring%d' % i].data.energy = 13 * ring * fk(i)
    LT['up'].data.energy = 95 * ring * fk(9)
    LT['hole'].data.energy = 60 * hole * fk(7, .7)
    # strikes: from the floor's centre and from one side of the room
    if st > 0:
        LT['bolt'].data.energy = 95 * st
        k = int(sum(1 for a, _ in T.STRIKES if a <= t))
        s = 1 if k % 2 else -1
        aim('flash', (4.2 * s, 2.2, 5.6), (0, 0, 1.5), 330 * st, FLASH, 1.2)
    boom = 0.
    if t > T.T_BOOM:
        boom = 1.6 * math.exp(-(t - T.T_BOOM) * 1.4)
    ch = T.lin(T.T_CHARGE, T.T_BOOM - .1, t) * (t < T.T_BOOM)
    aim('boom', (0, -1.0, 1.55), (0, 0, 1.5), 700 * boom + 60 * ch ** 2)
    # the character's own rig, shot by shot
    if name[:3] in ('S03', 'S05'):
        c = np.array([0, 0, 1.7])
        aim('key', (2.6, -4.6, 4.6), c, 300, (1, .82, .66), 1.6)
        aim('rim', (-3.0, 3.0, 4.4), c, 330, COOL, 2.4)
        aim('rim2', (3.4, 2.4, 2.6), c, 150, COOL, 2.6)
    elif name.startswith('S04'):
        P, L = np.array(T.camera(t)[0]), np.array(T.camera(t)[1])
        d = T.unit(L - P)
        side = np.cross(d, [0, 0, 1])
        aim('key', L - d * .8 + side * 1.5 + [0, 0, 1.5], L, 46, (1, .86, .70), .5)
        aim('rim', L + d * 1.5 - side * 1.3 + [0, 0, 1.4], L, 120, COOL, .8)
    elif name.startswith('S06'):
        hp = T.head_point(t, .2, 0, .1)
        aim('key', hp + [-1.6, -3.0, 2.0], hp, 190, (1, .84, .66), .9)
        aim('rim', hp + [-1.3, 2.6, 1.9], hp + [-.3, 0, 0], 300, COOL, 1.6)
        aim('rim2', hp + [2.4, 1.4, .6], hp, 150, (1, .42, .14), 1.0)
        aim('sweep', hp + [-.5, -2.2, -1.8], hp, 60, WARM, .8)
    elif name.startswith('S07'):
        e = T.eye_world(t)
        P, Tn, D, B, _ = T.head_frame(t)
        aim('key', e + (-B * .55 + Tn * .75 + D * .75), e, 9.5, (1, .86, .72), .30)
        aim('rim', e + (-B * .25 - Tn * .95 + D * .55), e, 13., COOL, .35)
        aim('sweep', e + (-B * .60 + Tn * .25 - D * .85), e, 9.0 * fk(3), WARM, .5)
        LT['up'].data.energy *= .3
    elif name.startswith('S08'):
        z = T.paddle(t)[0] + .28 * PS
        aim('rim', (-1.9, 1.7, 2.6), (0, 0, max(z, .4)), 230, COOL, .8)
        aim('rim2', (2.0, 1.5, 1.4), (0, 0, max(z, .4)), 170 * float(T.sstep(16.5, 17.0, t)), (1, .46, .16), .8)       # late: at first a facet of the rim caught it
        aim('key', (-2.6, -2.4, 3.2), (0, 0, max(z, .4)), 34, (.80, .88, 1.), 2.4)
    elif name.startswith('S09'):
        c = np.array([0, -.3, 2.0])
        aim('key', (-2.4, -5.0, 4.6), c, 520, (1, .84, .68), 1.6)
        aim('rim', (2.6, 3.0, 4.6), c, 360, COOL, 2.6)
        aim('rim2', (-3.6, 1.8, 2.6), c, 260, COOL, 1.2)
        if t > T.T_ENTRY:
            aim('sweep', (0, -.55, 1.80), (0, .4, 1.75), 46 * math.exp(-(t - T.T_ENTRY) * .7), HOTC, .3)
    elif name.startswith('S10'):
        P, L = np.array(T.camera(t)[0]), np.array(T.camera(t)[1])
        _, _, a, b = T.shot_at(t)
        u = (t - a) / (b - a)
        s = -1 if name[3] in 'ace' else 1
        aim('sweep', L + [s * (.9 - 1.0 * u), -.55, .55 - .3 * u], L, 5.5, (1, .93, .85), .16)      # grazing, so the relief reads
        aim('key', L + [-s * .7, -.9, .5], L, 2.6, (1, .80, .62), .5)
        aim('rim', L + [s * .8, -.35, .9], L, 5., COOL, .35)
        for i in range(6):
            LT['ring%d' % i].data.energy *= .25
    elif name.startswith('S11'):
        aim('key', (-2.6, -4.4, 4.0), (0, 0, 1.6), 640 * (1 - .8 * ch), (1, .88, .76), 1.4)
        aim('rim', (2.2, 2.6, 4.2), (0, 0, 1.6), 420, COOL, 1.2)
        aim('rim2', (-2.6, 2.2, 2.0), (0, 0, 1.6), 260, (1, .42, .14), 1.0)
    if T.SEGS['A'][0] <= t * T.FPS < T.SEGS['A'][1] and name[:3] not in ('S07',):
        j = float(T.env(T.tau(t), T.HEAD_ACT['jaw']))
        LT['mouth'].location = T.head_point(t, .18, 0, -.02)
        LT['mouth'].data.energy = 3.2 * j ** 2


# ---- assemble ----------------------------------------------------------------------------------------------------------------------------------------
t0 = time.time()
FL = build_floor()
PD = build_paddle()
build_lights()
CL = bpy.data.collections.new('LFG')                             # the character's lights stay off the room
sc.collection.children.link(CL)
for n in ('key', 'rim', 'rim2', 'sweep', 'mouth', 'up'):
    move(LT[n], CL)
DR = {}
need = lambda s: any(T.SEGS[s][0] <= f / T.SUB < T.SEGS[s][1] and shown(f / T.SUB / T.FPS) == s for f in FRAMES)


def shown(t):
    """which flight is on screen"""
    n = T.shot_at(t)[1][:3]
    return {'S03': 'A', 'S04': 'A', 'S05': 'A', 'S06': 'A', 'S07': 'A', 'S09': 'B'}.get(n)


for s in 'AB':
    if need(s):
        before = set(bpy.data.objects)
        DR[s] = rig.Dragon(ROOT + '/cache/dragon.npz', ROOT + '/cache/rig_%s.npz' % s)
        for o in set(bpy.data.objects) - before:
            move(o, CF)
        for m in [] if s == 'A' else list(DR[s].mats.values()) + [DR[s].objects['hair'].data.materials[0]]:
            burn(m)
cam = bl.camera(sc)
cam.data.dof.use_dof = True
cam.data.clip_end = 60
vl = sc.view_layers[0]
vl.name = 'FG'
vb = sc.view_layers.new('BG')
for l in (vl, vb):
    l.use_pass_z = True
vl.layer_collection.children['BG'].holdout = True
vb.layer_collection.children['FG'].exclude = True
vb.layer_collection.children['LFG'].exclude = True
if hasattr(sc.render.image_settings, 'media_type'):
    sc.render.image_settings.media_type = 'MULTI_LAYER_IMAGE'
sc.render.image_settings.file_format = 'OPEN_EXR_MULTILAYER'
sc.render.image_settings.color_depth = '16'
sc.render.image_settings.exr_codec = 'NONE'
print('BUILT', round(time.time() - t0, 1), 'frames', len(FRAMES))


def put(m, k, v):
    nd = m.node_tree.nodes.get(k)
    if nd:
        nd.outputs[0].default_value = v


def put_camera(f):
    pos, look, lens, roll, focus, fs = T.camera(f / T.FPS)
    bl.look_at(cam, pos, look, roll)
    cam.keyframe_insert('location', frame=f)
    cam.rotation_mode = 'QUATERNION'
    q = cam.matrix_world.to_quaternion()
    cam.rotation_quaternion = q
    cam.keyframe_insert('rotation_quaternion', frame=f)
    return lens, focus, fs


def put_paddle(f):
    z, yaw, tilt = T.paddle(f / T.FPS)
    PD['root'].location = (0, 0, z)
    PD['root'].rotation_euler = (tilt, 0, yaw)
    PD['root'].keyframe_insert('location', frame=f)
    PD['root'].keyframe_insert('rotation_euler', frame=f)


def same_shot(f, k):
    n = T.shot_at(f / T.FPS)[0]
    g = min(max(k, 0), T.FRAMES - 1)
    return g if T.shot_at(g / T.FPS)[0] == n else f


def split(path, f):
    im = oiio.ImageInput.open(path)
    ch, k = {}, 0
    while im.seek_subimage(k, 0):
        sp = im.spec()
        px = im.read_image(k, 0, 0, sp.nchannels, 'half').reshape(sp.height, sp.width, -1)
        for i, n in enumerate(sp.channelnames):
            ch[n] = px[..., i]
        k += 1
    im.close()

    def pick(layer, p, chs):
        k = ['%s.%s.%s' % (layer, p, c) for c in chs]
        return np.stack([ch[n] for n in k], -1) if all(n in ch for n in k) else None
    z = np.full((sp.height, sp.width, 3), 1e4, np.float16)
    for li, l in enumerate(('FG', 'BG')):
        c = pick(l, 'Combined', 'RGBA')
        if c is None:
            continue
        d = pick(l, 'Depth', 'Z')
        z[..., li] = np.minimum(np.nan_to_num(d[..., 0].astype(np.float32), nan=1e4, posinf=1e4), 1e4)
        o = oiio.ImageOutput.create('x.exr')
        s2 = oiio.ImageSpec(sp.width, sp.height, 4, 'half')
        s2.attribute('compression', 'dwaa:40')
        o.open('%s/%s_%04d.exr' % (OUT, l.lower(), f), s2)
        o.write_image(np.ascontiguousarray(c))
        o.close()
    o = oiio.ImageOutput.create('x.exr')
    s2 = oiio.ImageSpec(sp.width, sp.height, 3, 'half')
    s2.attribute('compression', 'zip')
    o.open('%s/z_%04d.exr' % (OUT, f), s2)
    o.write_image(np.ascontiguousarray(z))
    o.close()
    os.remove(path)


for NUM in FRAMES:
    f = NUM / T.SUB
    t = f / T.FPS
    tm = time.time()
    # neighbours of the same shot are keyed for the motion blur; across a cut the camera stands still
    for a in (cam, PD['root']):
        a.animation_data_clear()
    for k in (f - 1, f + 1, f):
        g = same_shot(f, k)
        if g != k:
            continue
        put_paddle(k)
        opt = put_camera(k)
    cam.data.lens = opt[0]
    cam.data.dof.focus_distance = max(opt[1], .02)
    cam.data.dof.aperture_fstop = opt[2] / 1.6
    seg = shown(t)
    if t < T.T_HEAD_OUT - .25:                                   # still down in the shaft
        seg = None
    for s, d in DR.items():
        far_ = T.shot_at(t)[1].startswith('S07') and t > 13.95 and not T.STILL       # only the head fills the frame
        flank = T.shot_at(t)[1].startswith('S04') and not T.STILL                      # only the body does
        for k_, o in d.objects.items():
            o.hide_render = s != seg or (far_ and not k_.startswith('head') and k_ not in ('hair', 'whiskers')) or (flank and k_.startswith('head'))
        d.blink.outputs[0].default_value = T.level('blink', t)
        put(d.mats['eye'], 'EyeGlow', T.level('glow', t))
        put(d.mats['eye'], 'Pupil', T.level('pupil', t))
        put(d.mats['cornea'], 'ReflT', t * 1.9)
        put(d.mats['cornea'], 'ReflT2', t * 1.9)
        put(d.mats['cornea'], 'ReflPad', T.level('pad', t))
        if T.shot_at(t)[1].startswith('S07'):
            q = np.array(T.camera(t)[0]) - T.eye_world(t)
            put(d.mats['cornea'], 'ReflAz', math.atan2(q[0], -q[1]) + .04)
        put(d.mats['cornea'], 'Refl', 3.4 if T.shot_at(t)[1].startswith('S07') else .8)
    FL['off'].outputs[0].default_value = OFF if t >= 25 else 0
    pad = t >= T.T_PADDLE
    for o in PD['objs']:
        o.hide_render = not pad
    if t < 23.2:
        PD['grip'].hide_render = True
    if t > 25:
        PD['plain'].hide_render = PD['face'].hide_render = True
    for m in PD['mats']:
        put(m, 'time', t if t < 25 else 99.)
        put(m, 'hit', float(T.sstep(T.T_ENTRY - .25, T.T_ENTRY + .05, t)) * math.exp(-max(0, t - T.T_IN) * 7) if t < 20.6 else 0.)
    white = t >= T.T_ROOM
    for o in FL['broken']:
        o.hide_render = white
    for o in FL['whole']:
        o.hide_render = not white
    FL['cap'].hide_render = white or t >= T.T_BREAK - .02
    for m in VAL['floor']:
        for k in ('char', 'charedge', 'ring', 'ringa', 'crack', 'hot', 'hole'):
            put(m, k, T.level(k, t))
    set_lights(t, cam)
    for o in LT.values():
        o.hide_render = o.data.energy < 1e-3
    vl.use = bool(seg) or pad
    sc.render.motion_blur_shutter = {'S03': .4, 'S04': .28, 'S05': .4, 'S06': .4, 'S09': .34, 'S08': .34, 'S10': .14}.get(T.shot_at(t)[1][:3], .5)
    if T.SUB > 1 and shown(t):                                       # half of a picture's time, as a film camera: the dragon stays crisp at 60 a second
        sc.render.motion_blur_shutter *= .62
    if 'mbs' not in KW:                                          # enough steps that a fast edge smears instead of doubling
        sc.eevee.motion_blur_steps = {'S01': 3, 'S02': 8, 'S08': 8, 'S10': 3, 'S11': 6}.get(T.shot_at(t)[1][:3], 2)     # the dragon's mesh fits the 4 GB card only twice
    sc.render.use_motion_blur = KW.get('mb', '1') == '1' and not (white or T.shot_at(t)[1].startswith('S07'))
    if 'prof' in KW:                                             # timing of the options, one per frame
        k = FRAMES.index(NUM)
        o = [(2, 1, 1, 16), (2, 1, 1, 16), (1, 1, 1, 16), (1, 0, 1, 16), (1, 1, 0, 16), (1, 0, 0, 16), (1, 1, 1, 8)][k]
        sc.eevee.motion_blur_steps, sc.eevee.use_raytracing, sc.render.use_motion_blur, sc.eevee.taa_render_samples = o[0], bool(o[1]), bool(o[2]), o[3]
        print('OPT', f, 'mbs %d rt %d mb %d spp %d' % o)
    sc.frame_set(int(f), subframe=f - int(f))
    raw = '%s/raw_%04d.exr' % (OUT, NUM)
    sc.render.filepath = raw
    t1 = time.time()
    bpy.ops.render.render(write_still=True)
    t2 = time.time()
    split(raw, NUM)
    print('TIME', NUM, round(time.time() - tm, 1), 'set', round(t1 - tm, 1), 'render', round(t2 - t1, 1), flush=True)
