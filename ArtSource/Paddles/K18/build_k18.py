"""K18 paddle - model, bake, materials, renders (Blender 5.1, script only).

    blender --background --factory-startup --python build_k18.py -- <maps_dir> build            model + normal bake, saves K18Paddle.blend
    blender --background --factory-startup --python build_k18.py -- <maps_dir> render <dir> [shots] [blank]
    blender --background --factory-startup --python build_k18.py -- <maps_dir> export <unity Models/Paddle/K18 dir>
    blender --background --factory-startup --python build_k18.py -- <maps_dir> thumbnail <png>

<maps_dir> holds the output of make_k18_maps.py. Paddle space: metres, x right, z up, the painted front faces -y, pommel bottom at
z = 0, height 0.4118 (same as every other paddle of the game).

Head: black guard and a neon tube swept along the outline; both faces carry the relief (toad, letters, strokes raised, circuits
engraved). A dense sculpt of the face is baked into the normal map of the light game mesh. Grip: rubber collar, the three-colour
cord wrap modelled cord by cord, a rounded pommel with green cords and the raised FPT badge on both sides.
"""
import json, math, os, sys
import bpy, bmesh
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
BLEND = os.path.join(HERE, 'K18Paddle.blend')
WORK = O = None
FACE_Y, OVAL = .0064, .84


def setup(work):
    global WORK, O, MM, ROWS, HALFW
    WORK = os.path.abspath(work)
    O = json.load(open(os.path.join(WORK, 'outline.json')))
    MM = O['mm_per_px'] * 1e-3
    ROWS, HALFW = np.array(O['rows'], float), np.array(O['hw'], float)


def hw(y):
    return np.interp(y, ROWS, HALFW)


def z_of(y):
    return (O['bottom'] - y) * MM


def y_of(z):
    return O['bottom'] - z / MM


def face_uv(x, z):
    return (x / MM + O['half']) * O['scale'] / O['size'], 1 - (y_of(z) - O['head_top']) * O['scale'] / O['size']


# ---- helpers --------------------------------------------------------------------------------------------------------------
def mesh_object(name, verts, faces, mats=None, uv=None, smooth=True):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], [tuple(f) for f in faces])
    if uv is not None:
        layer = me.uv_layers.new(name='UVMap')
        layer.data.foreach_set('uv', np.asarray(uv, np.float32).reshape(-1))
    for m in mats or []:
        me.materials.append(m)
    me.polygons.foreach_set('use_smooth', [smooth] * len(me.polygons))
    me.validate()
    me.update()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    return o


def grid_faces(nu, nv):
    return [(j * nu + i, j * nu + i + 1, (j + 1) * nu + i + 1, (j + 1) * nu + i) for j in range(nv - 1) for i in range(nu - 1)]


def activate(o, others=()):
    bpy.ops.object.select_all(action='DESELECT')
    for x in (*others, o):
        x.select_set(True)
    bpy.context.view_layer.objects.active = o


def join(objs, name):
    activate(objs[0], objs[1:])
    bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = o.data.name = name
    return o


def weld(o, dist=1e-6):
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=dist)
    bmesh.ops.dissolve_degenerate(bm, dist=1e-7, edges=bm.edges)
    bm.to_mesh(o.data)
    bm.free()


def facing_out(o, centre=None):
    me = o.data
    score = 0.0
    for p in me.polygons:
        c = p.center if centre is None else p.center - Vector(centre)
        score += p.area * p.normal.dot(Vector((c.x, c.y, 0)) if centre is None else c)
    if score < 0:
        me.flip_normals()


def tris(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


def bilinear(a, u, v):
    """sample a map (row 0 at the top) at uv arrays"""
    h, w = a.shape[:2]
    fx, fy = np.clip(u * w - .5, 0, w - 1.001), np.clip((1 - v) * h - .5, 0, h - 1.001)
    ix, iy = fx.astype(int), fy.astype(int)
    p, q = fx - ix, fy - iy
    if a.ndim == 3:
        p, q = p[..., None], q[..., None]
    return (a[iy, ix] * (1 - p) + a[iy, ix + 1] * p) * (1 - q) + (a[iy + 1, ix] * (1 - p) + a[iy + 1, ix + 1] * p) * q


# ---- head ---------------------------------------------------------------------------------------------------------------------
def head_outline(n):
    """open polyline (x, z) from the left neck over the crown to the right neck, evenly spaced, symmetric"""
    top, end = O['top'], O['collar'][0] + 6
    ys = np.arange(top + 2, end + .1, 1.0)
    xr = hw(ys)
    xt = np.linspace(0, xr[0], 40)[:-1]
    yt = top - .6 + (ys[0] - top + .6) * (xt / xr[0]) ** 2.4
    right = np.concatenate([np.stack([xt, yt], 1), np.stack([xr, ys], 1)])
    path = np.vstack([right[::-1] * [-1, 1], right[1:]])
    path = np.stack([path[:, 0] * MM, z_of(path[:, 1])], 1)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))])
    q = np.linspace(0, s[-1], n)
    p = np.stack([np.interp(q, s, path[:, 0]), np.interp(q, s, path[:, 1])], 1)
    for _ in range(max(2, n // 30)):
        p[1:-1] = .25 * p[:-2] + .5 * p[1:-1] + .25 * p[2:]
    p[:, 0] = (p[:, 0] - p[::-1, 0]) / 2
    p[:, 1] = (p[:, 1] + p[::-1, 1]) / 2
    return p


def inward(p):
    t = np.gradient(p, axis=0)
    t /= np.linalg.norm(t, axis=1, keepdims=True)
    n = np.stack([t[:, 1], -t[:, 0]], 1)
    return -n if np.mean(n[len(n) // 2:, 0]) > 0 else n


# section of the frame, inset from the edge and depth (mm): black guard, groove, neon tube, bevel down to the face
RIM = [(0.0, 0.0), (0.0, 5.0), (.22, 6.6), (.75, 7.5), (1.25, 7.8), (1.50, 7.35), (1.85, 8.35), (2.45, 8.95), (3.05, 9.15), (3.65, 8.95), (4.25, 8.3),
       (4.60, 7.3), (4.95, 7.35), (5.60, 7.0), (6.27, 6.35)]


def build_head(mat, seg):
    p = head_outline(seg)
    n = inward(p)
    prof = [(d, -y) for d, y in RIM[::-1]] + [(d, y) for d, y in RIM[1:]]
    nu = len(prof)
    verts = []
    for i in range(seg):
        for d, y in prof:
            q = p[i] + n[i] * d * 1e-3
            tuck = np.clip((z_of(1000) - p[i][1]) / (8 * MM), 0, 1)           # the open ends of the frame tuck into the collar
            verts.append((q[0] * (1 - .10 * tuck), y * 1e-3 * (1 - .30 * tuck), q[1]))
    faces = grid_faces(nu, seg)
    su, sv = O['side_uv']
    uv = []
    for f in faces:
        depth = min(abs(verts[v][1]) for v in f)
        for v in f:
            x, y, z = verts[v]
            uv.append(face_uv(x if y < 0 else -x, z) if depth > .0045 else (su + .02 * math.sin(v), sv + z * .5))
    rim = mesh_object('Frame', verts, faces, [mat], uv)
    facing_out(rim)
    return rim, p, n


def face_grid(p, n, nx, nz):
    hm = np.load(os.path.join(WORK, 'face_height.npy')).astype(np.float32)
    inner = p + n * 6.20e-3
    r = inner[len(inner) // 2:]
    order = np.argsort(r[:, 1])
    zs = np.linspace(z_of(O['collar'][0] + 5), r[:, 1].max() - 1e-5, nz)             # down into the collar: no gap above it
    half = np.interp(zs, r[order, 1], r[order, 0])
    X = half[:, None] * np.linspace(-1, 1, nx)[None]
    Z = np.repeat(zs[:, None], nx, 1)
    u, v = face_uv(X, Z)
    H = bilinear(hm, u, v)
    edge = np.clip(np.minimum((half[:, None] - np.abs(X)) / 1.5e-3, (zs[-1] - Z) / 1.5e-3), 0, 1)
    Y = -(FACE_Y + H * 1e-3 * edge)
    return np.stack([X, Y, Z], -1).reshape(-1, 3), np.stack([u, v], -1).reshape(-1, 2)


def np_grid(name, V, UV, nx, nz, mat):
    """a fast grid mesh from numpy"""
    me = bpy.data.meshes.new(name)
    i, j = np.meshgrid(np.arange(nx - 1), np.arange(nz - 1))
    a = (j * nx + i).ravel()
    F = np.stack([a, a + 1, a + nx + 1, a + nx], 1).astype(np.int32)
    me.vertices.add(len(V))
    me.vertices.foreach_set('co', V.astype(np.float32).ravel())
    me.loops.add(F.size)
    me.loops.foreach_set('vertex_index', F.ravel())
    me.polygons.add(len(F))
    me.polygons.foreach_set('loop_start', np.arange(0, F.size, 4, dtype=np.int32))
    me.update(calc_edges=True)
    layer = me.uv_layers.new(name='UVMap')
    layer.data.foreach_set('uv', UV[F.ravel()].astype(np.float32).ravel())
    me.polygons.foreach_set('use_smooth', np.ones(len(F), bool))
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    return o


def decimate(o, target):
    activate(o)
    m = o.modifiers.new('d', 'DECIMATE')
    m.ratio = target / max(tris(o), 1)
    bpy.ops.object.modifier_apply(modifier='d')


def reproject(o):
    me = o.data
    co = np.empty(len(me.vertices) * 3, np.float32)
    me.vertices.foreach_get('co', co)
    co = co.reshape(-1, 3)
    li = np.empty(len(me.loops), np.int32)
    me.loops.foreach_get('vertex_index', li)
    u, v = face_uv(co[li, 0], co[li, 2])
    me.uv_layers[0].data.foreach_set('uv', np.stack([u, v], 1).astype(np.float32).ravel())
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))


# ---- grip ---------------------------------------------------------------------------------------------------------------------
def region(name):
    return O['uv'][name]                                                  # u0, v0, u1, v1


def revolve(name, profile, seg, mat, uvf):
    """profile of (half width px, reference row); uvf(i fraction round, k fraction along) -> uv"""
    verts = []
    for r, y in profile:
        for i in range(seg + 1):
            th = -math.pi + 2 * math.pi * i / seg
            verts.append((r * MM * math.sin(th), -r * MM * OVAL * math.cos(th), z_of(y)))
    nu = seg + 1
    faces = grid_faces(nu, len(profile))
    uv = []
    for f in faces:
        i0 = f[0] % nu
        for v in f:
            uv.append(uvf(v % nu, i0, v // nu, seg, len(profile)))
    o = mesh_object(name, verts, faces, [mat], uv)
    weld(o)
    facing_out(o, (0, 0, float(np.mean([z_of(y) for _, y in profile]))))
    return o


def rubber_uv(i, i0, k, seg, n):
    u0, v0, u1, v1 = region('rubber')
    return u0 + (u1 - u0) * i / seg, v0 + (v1 - v0) * k / (n - 1)


def cap_uv(i, i0, k, seg, n):
    u0, v0, u1, v1 = region('cap')
    return u0 + (u1 - u0) * i / seg, v0 + (v1 - v0) * k / (n - 1)


def green_uv(i, i0, k, seg, n):
    u0, v0, u1, v1 = region('green')
    sect = seg // 4
    base = (i0 // sect) * sect
    return u0 + (u1 - u0) * (i - base) / sect, v1 - (v1 - v0) * k / (n - 1)


def build_wrap(mat, seg, per_cord):
    """the rows of the grid follow the cords, so every cord is a real round ridge"""
    z0, z1 = z_of(O['wrap'][1]), z_of(O['wrap'][0])
    L = z1 - z0
    lead, st, ph, cords = O['lead'] * 1e-3, O['starts'], O['phase'], O['cords']
    per = 3 * cords
    w0, w1 = -st + ph, L / lead + ph
    nrow = int(math.ceil((w1 - w0) * per * per_cord)) + 1
    u0, v0, u1, v1 = region('wrap')
    verts, uvp = [], []
    for j in range(nrow):
        w = w0 + j / (per * per_cord)
        cf = (j % per_cord) / per_cord
        bf = ((w * per) % cords) / cords
        round_ = math.sqrt(max(1 - (2 * cf - 1) ** 2, 0))
        gap = min(1, min(bf, 1 - bf) / .10)
        lift = (1.05 * round_ * (.45 + .55 * gap) - .55 * (1 - gap)) * 1e-3
        for i in range(seg + 1):
            a = i / seg
            th = (a - .5) * 2 * math.pi
            z = np.clip((w - ph + st * a) * lead, 0, L) + z0
            rx = hw(y_of(z)) * MM * .965 + lift
            verts.append((rx * math.sin(th), -rx * OVAL * math.cos(th), z))
            uvp.append((u0 + (u1 - u0) * a, v0 + (v1 - v0) * (z - z0) / L))
    faces = [f for f in grid_faces(seg + 1, nrow) if not (all(verts[v][2] <= z0 + 1e-7 for v in f) or all(verts[v][2] >= z1 - 1e-7 for v in f))]
    o = mesh_object('Wrap', verts, faces, [mat], [uvp[v] for f in faces for v in f])
    weld(o)
    facing_out(o, (0, 0, (z0 + z1) / 2))
    return o


BADGE = dict(hx=.0200, hz=.0112, y=1466)


def build_badge(mat, nx, nz, target):
    hm = np.load(os.path.join(WORK, 'grip_tiles.npy')).astype(np.float32)        # the tiles only: the letters live in the normal map
    u0, v0, u1, v1 = region('badge')
    bw, bh = O['badge_mm']
    zc = z_of(BADGE['y'])
    V, UV = [], []
    ts = np.linspace(-1, 1, nz)
    for t in ts:
        half = BADGE['hx'] * max(1 - abs(t) ** 3.2, 0) ** (1 / 3.2)
        half = max(half, BADGE['hx'] * .12)
        for s in np.linspace(-1, 1, nx):
            x, z = half * s, BADGE['hz'] * t
            u = u0 + (u1 - u0) * (x * 1e3 / bw + .5)
            v = v0 + (v1 - v0) * (z * 1e3 / bh + .5)
            edge = max(abs(s) ** 6, abs(t) ** 6)
            h = float(bilinear(hm, np.array([u]), np.array([v]))[0]) * 1e-3
            y = -(.0238 - .0042 * (x / BADGE['hx']) ** 2 - .0016 * t * t - .0014 * edge + h * .85)
            V.append((x, y, zc + z))
            UV.append((u, v))
    o = np_grid('Badge', np.array(V), np.array(UV), nx, nz, mat)
    if np.mean([p.normal.y for p in o.data.polygons]) > 0:
        o.data.flip_normals()
    decimate(o, target)
    # skirt: the border runs back into the pommel
    bm = bmesh.new()
    bm.from_mesh(o.data)
    border = [e for e in bm.edges if e.is_boundary]
    ret = bmesh.ops.extrude_edge_only(bm, edges=border)
    for v in [g for g in ret['geom'] if isinstance(g, bmesh.types.BMVert)]:
        v.co.y = -.010
        v.co.x *= .97
    bm.to_mesh(o.data)
    bm.free()
    for p in o.data.polygons:
        p.use_smooth = True
    uv = o.data.uv_layers[0]
    cu0, cv0, cu1, cv1 = region('cap')
    for p in o.data.polygons:
        ys = [o.data.vertices[v].co.y for v in p.vertices]
        if max(ys) > -.0101 and max(ys) - min(ys) > .002:
            for li in p.loop_indices:
                uv.data[li].uv = ((cu0 + cu1) / 2, (cv0 + cv1) / 2 + o.data.vertices[o.data.loops[li].vertex_index].co.x)
    return o


# ---- material: shared by the stills, the ball demo and the cinematic -----------------------------------------------------------
IDS = ['carbon', 'circuit', 'toad', 'k18', 'rim', 'wrap', 'F', 'P', 'T']


def image(name, path, colorspace='sRGB'):
    img = bpy.data.images.load(path, check_existing=True)
    img.name = name
    img.colorspace_settings.name = colorspace
    return img


class N:
    """a little node-tree writer"""
    def __init__(self, m):
        m.use_nodes = True
        self.t = m.node_tree
        self.t.nodes.clear()
        self.l = self.t.links

    def new(self, kind, **kw):
        n = self.t.nodes.new(kind)
        for k, v in kw.items():
            setattr(n, k, v)
        return n

    def put(self, sock, x):
        if isinstance(x, (int, float, tuple)):
            sock.default_value = x
        else:
            self.l.new(x, sock)

    def math(self, op, a, b=None, c=None, clamp=False):
        n = self.new('ShaderNodeMath', operation=op, use_clamp=clamp)
        for i, x in enumerate((a, b, c)):
            if x is not None:
                self.put(n.inputs[i], x)
        return n.outputs[0]

    def smooth(self, x, lo, hi):
        n = self.new('ShaderNodeMapRange', interpolation_type='SMOOTHSTEP')
        for i, v in enumerate((x, lo, hi, 0.0, 1.0)):
            self.put(n.inputs[i], v)
        return n.outputs[0]

    def mix(self, f, a, b, mode='MIX'):
        n = self.new('ShaderNodeMix', data_type='RGBA', blend_type=mode)
        self.put(n.inputs[0], f)
        self.put(n.inputs[6], a)
        self.put(n.inputs[7], b)
        return n.outputs[2]

    def value(self, name, v):
        n = self.new('ShaderNodeValue')
        n.name = n.label = name
        n.outputs[0].default_value = v
        return n.outputs[0]


def k18_material(m, prefix, maps):
    """textures + the reveal: every element has its own value node 'rev_<id>' (0 hidden, 1 shown), 'hot' scales the glowing edge"""
    g = N(m)
    out = g.new('ShaderNodeOutputMaterial')
    p = g.new('ShaderNodeBsdfPrincipled')
    g.l.new(p.outputs[0], out.inputs[0])

    def tex(suffix, cs='Non-Color', interp='Linear'):
        t = g.new('ShaderNodeTexImage', interpolation=interp)
        t.image = image('k18_' + prefix + '_' + suffix, os.path.join(maps, prefix + '_' + suffix + '.png'), cs)
        t.image.alpha_mode = 'CHANNEL_PACKED'
        return t

    base, mask, nor, rev = tex('color', 'sRGB'), tex('mask'), tex('normal'), tex('reveal', interp='Closest')
    sm, sr = g.new('ShaderNodeSeparateColor'), g.new('ShaderNodeSeparateColor')
    g.l.new(mask.outputs[0], sm.inputs[0])
    g.l.new(rev.outputs[0], sr.inputs[0])
    ident = g.math('ROUND', g.math('MULTIPLY', sr.outputs[0], 8.0))
    rv, isid = None, {}
    for i, nm in enumerate(IDS):
        is_ = g.math('COMPARE', ident, float(i), .25)
        isid[nm] = is_
        t = g.math('MULTIPLY', is_, g.value('rev_' + nm, 1.5))
        rv = t if rv is None else g.math('ADD', rv, t)
    order = sr.outputs[1]
    d = g.math('SUBTRACT', rv, order)                                    # > 0 once the sweep has passed
    shown = g.smooth(d, 0.0, .05)
    front = g.math('MULTIPLY', g.smooth(d, -.01, .02), g.smooth(d, .22, .03))   # the glowing edge of the sweep
    black = g.value('black', 0.0)                                           # 1 = the pure black paddle, pattern of the carbon hidden too
    carbon_shown = g.math('SUBTRACT', 1.0, g.math('MULTIPLY', isid['carbon'], black))
    show = g.math('MULTIPLY', shown, carbon_shown)
    col = g.mix(show, (.0040, .0042, .0050, 1), base.outputs[0])
    aocol = g.mix(g.math('MULTIPLY', .55, show), col, g.mix(sm.outputs[1], (0, 0, 0, 1), col))
    g.l.new(aocol, p.inputs['Base Color'])
    g.l.new(g.math('ADD', g.math('MULTIPLY', sm.outputs[0], show), g.math('MULTIPLY', g.math('SUBTRACT', 1.0, show), .0)), p.inputs['Metallic'])
    rough = g.math('SUBTRACT', 1.0, mask.outputs[1])
    g.l.new(g.math('ADD', g.math('MULTIPLY', rough, show), g.math('MULTIPLY', g.math('SUBTRACT', 1.0, show), .55)), p.inputs['Roughness'])
    nm = g.new('ShaderNodeNormalMap')
    g.l.new(nor.outputs[0], nm.inputs['Color'])
    # hidden parts are shaded as the flat black face: the relief itself is not seen until it is revealed
    tc, geo, sp = g.new('ShaderNodeTexCoord'), g.new('ShaderNodeNewGeometry'), g.new('ShaderNodeSeparateXYZ')
    g.l.new(tc.outputs['Object'], sp.inputs[0])
    front_ = g.math('MULTIPLY', g.math('SIGN', sp.outputs[1]), 1.0)
    fv = g.new('ShaderNodeCombineXYZ')
    g.l.new(front_, fv.inputs[1])
    vt = g.new('ShaderNodeVectorTransform', vector_type='NORMAL', convert_from='OBJECT', convert_to='WORLD')
    g.l.new(fv.outputs[0], vt.inputs[0])
    on_face = g.math('MULTIPLY', g.math('SUBTRACT', 1.0, isid['rim']), 1.0 if prefix == 'face' else 0.0)
    on_face = g.math('MULTIPLY', on_face, g.math('GREATER_THAN', g.math('ABSOLUTE', sp.outputs[1]), .0058))
    plain = g.new('ShaderNodeMix', data_type='VECTOR')
    g.put(plain.inputs[0], on_face)
    g.l.new(geo.outputs['Normal'], plain.inputs[4])
    g.l.new(vt.outputs[0], plain.inputs[5])
    nmix = g.new('ShaderNodeMix', data_type='VECTOR')
    g.l.new(show, nmix.inputs[0])
    g.l.new(plain.outputs[1], nmix.inputs[4])
    g.l.new(nm.outputs[0], nmix.inputs[5])
    g.l.new(nmix.outputs[1], p.inputs['Normal'])
    coat = g.smooth(mask.outputs[1], .60, .85)
    g.l.new(g.math('ADD', g.math('MULTIPLY', g.math('MULTIPLY', coat, .6), show), g.math('MULTIPLY', g.math('SUBTRACT', 1.0, show), .04)), p.inputs['Coat Weight'])
    g.l.new(g.math('ADD', .10, g.math('MULTIPLY', show, .35)), p.inputs['Specular IOR Level'])
    p.inputs['Coat Roughness'].default_value = .08
    # glow: lines, tube, letters; the sweep edge burns brighter on the lines and the letters
    pulse = g.value('pulse', 1.0)
    glow = g.math('MULTIPLY', g.math('MULTIPLY', sm.outputs[2], show), g.math('MULTIPLY', pulse, .55))
    hot = g.value('hot', 0.0)
    hotmask = g.math('ADD', g.math('MULTIPLY', sm.outputs[2], 1.0), g.math('MULTIPLY', g.math('ADD', isid['toad'], g.math('ADD', isid['k18'], isid['wrap'])), .20))
    edge = g.math('MULTIPLY', g.math('MULTIPLY', front, hotmask), g.math('MULTIPLY', hot, 6.0))
    # whole-element flash (the stamp of each FPT letter)
    fl = None
    for nm_ in ('F', 'P', 'T'):
        t = g.math('MULTIPLY', isid[nm_], g.value('flash_' + nm_, 0.0))
        fl = t if fl is None else g.math('ADD', fl, t)
    strength = g.math('ADD', g.math('ADD', glow, edge), g.math('MULTIPLY', fl, 6.0))
    tint = g.mix(isid['toad'], (1, 1, 1, 1), (.35, 1.0, .12, 1))                # the toad takes shape out of green energy
    g.l.new(g.mix(g.math('MULTIPLY', front, g.math('ADD', .25, g.math('MULTIPLY', isid['toad'], .30))), base.outputs[0], tint), p.inputs['Emission Color'])
    g.l.new(strength, p.inputs['Emission Strength'])
    return m


# ---- build -----------------------------------------------------------------------------------------------------------------------
def gpu():
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    prefs = bpy.context.preferences.addons['cycles'].preferences
    for kind in ('OPTIX', 'CUDA'):
        try:
            prefs.compute_device_type = kind
            prefs.get_devices()
            for d in prefs.devices:
                d.use = d.type == kind
            sc.cycles.device = 'GPU'
            return kind
        except Exception:
            continue
    return 'CPU'


def save_png(name, a):
    """a (h, w, 3 or 4) 0..1, row 0 at the top"""
    h, w = a.shape[:2]
    if a.shape[2] == 3:
        a = np.dstack([a, np.ones((h, w), np.float32)])
    img = bpy.data.images.new(name, w, h, alpha=True)
    img.colorspace_settings.name = 'Non-Color'
    img.alpha_mode = 'CHANNEL_PACKED'
    img.pixels.foreach_set(a[::-1].astype(np.float32).ravel())
    img.filepath_raw = os.path.join(WORK, name)
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)


def sobel(h, mm_per_px):
    """tangent normal (OpenGL) of a height map in millimetres"""
    hp = np.pad(h, 1, mode='edge')
    gx = (hp[:-2, 2:] + 2 * hp[1:-1, 2:] + hp[2:, 2:] - hp[:-2, :-2] - 2 * hp[1:-1, :-2] - hp[2:, :-2]) / 8 / mm_per_px
    gy = (hp[2:, :-2] + 2 * hp[2:, 1:-1] + hp[2:, 2:] - hp[:-2, :-2] - 2 * hp[:-2, 1:-1] - hp[:-2, 2:]) / 8 / mm_per_px
    n = np.stack([-gx, gy, np.ones_like(gx)], -1)
    return n / np.linalg.norm(n, axis=-1, keepdims=True)


def bake_face(low, high):
    """the dense sculpt baked into the tangent normals of the game mesh"""
    sc = bpy.context.scene
    print('BAKE', gpu(), flush=True)
    sc.cycles.samples = 1
    img = bpy.data.images.new('bake', O['size'], O['size'], float_buffer=True, alpha=False)
    img.colorspace_settings.name = 'Non-Color'
    m = low.data.materials[0]
    m.use_nodes = True
    n = m.node_tree.nodes.new('ShaderNodeTexImage')
    n.image = img
    m.node_tree.nodes.active = n
    activate(low, (high,))
    sc.render.bake.use_selected_to_active = True
    sc.render.bake.cage_extrusion = .0012
    sc.render.bake.max_ray_distance = .004
    sc.render.bake.margin = 8
    sc.render.bake.normal_space = 'TANGENT'
    bpy.ops.object.bake(type='NORMAL')
    a = np.empty(O['size'] ** 2 * 4, np.float32)
    img.pixels.foreach_get(a)
    a = a.reshape(O['size'], O['size'], 4)[::-1, :, :3] * 2 - 1
    a[np.abs(a).sum(-1) < .05] = (0, 0, 1)
    a[a[..., 2] < .02] = (0, 0, 1)
    return a


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = 'METRIC'
    face_mat, grip_mat = bpy.data.materials.new('K18_Face'), bpy.data.materials.new('K18_Grip')
    rim, p, n = build_head(face_mat, 104)
    V, UV = face_grid(p, n, 420, 560)
    front = np_grid('Face_Front', V, UV, 420, 560, face_mat)
    if np.mean([q.normal.y for q in list(front.data.polygons)[::97]]) > 0:
        front.data.flip_normals()
    decimate(front, 4600)
    reproject(front)
    V, UV = face_grid(p, n, 1150, 1450)
    high = np_grid('High', V, UV, 1150, 1450, face_mat)
    if np.mean([q.normal.y for q in list(high.data.polygons)[::997]]) > 0:
        high.data.flip_normals()
    nb = bake_face(front, high)
    bpy.data.objects.remove(high)
    mic = sobel(np.load(os.path.join(WORK, 'face_micro.npy')).astype(np.float32), O['mm_per_px'] / O['scale'])
    nb[..., :2] += mic[..., :2]
    nb /= np.linalg.norm(nb, axis=-1, keepdims=True)
    save_png('face_normal.png', nb * .5 + .5)
    gh = np.load(os.path.join(WORK, 'grip_height.npy')).astype(np.float32)
    gn = sobel(gh, .10)
    gn[..., :2] *= .75
    gn /= np.linalg.norm(gn, axis=-1, keepdims=True)
    save_png('grip_normal.png', gn * .5 + .5)

    back = front.copy()
    back.data = front.data.copy()
    bpy.context.collection.objects.link(back)
    for v in back.data.vertices:
        v.co.x, v.co.y = -v.co.x, -v.co.y
    head = join([rim, front, back], 'K18_Head')

    parts = []
    c = O['collar']
    collar = [(4, 989), (30, 990), (58, 993.5), (82, 998.5), (97, 1002.5), (104, 1005.5), (106.5, 1010), (106, 1017), (102, 1022), (96, 1025), (92.5, 1027), (92, 1036), (91, 1043), (93, 1045), (95.5, 1048),
              (96, 1053), (95, 1059), (92, 1063), (84, 1066)]
    parts.append(revolve('Collar', collar, 48, grip_mat, rubber_uv))
    parts.append(build_wrap(grip_mat, 40, 3))
    y0 = O['wrap'][1]
    pom = [(78, y0 - 8), (88, y0 - 7.5), (90.5, y0 - 4)] + [(float(hw(y)) + 3, y) for y in np.linspace(y0, 1506, 9)]
    parts.append(revolve('Pommel', pom, 48, grip_mat, green_uv))
    r0 = float(hw(1506)) + 3
    cap = [(r0, 1506), (r0 + .6, 1508), (r0 - 1, 1512)] + [((r0 - 1) * max(math.cos(a), .02) ** .55, 1512 + 12 * math.sin(a)) for a in np.linspace(.2, math.pi / 2, 7)]
    parts.append(revolve('Cap', cap, 48, grip_mat, cap_uv))
    badge = build_badge(grip_mat, 150, 90, 1900)
    b2 = badge.copy()
    b2.data = badge.data.copy()
    bpy.context.collection.objects.link(b2)
    for v in b2.data.vertices:
        v.co.x, v.co.y = -v.co.x, -v.co.y
    parts += [badge, b2]
    for o in parts:
        print('PART', o.name, tris(o))
    grip = join(parts, 'K18_Grip')
    print('TRIS head', tris(head), 'grip', tris(grip), 'total', tris(head) + tris(grip))

    k18_material(face_mat, 'face', WORK)
    k18_material(grip_mat, 'grip', WORK)
    bpy.context.scene.render.engine = 'BLENDER_EEVEE'
    root = bpy.data.objects.new('K18Paddle', None)
    bpy.context.collection.objects.link(root)
    for o in (head, grip):
        o.parent = root
    bpy.data.orphans_purge(do_recursive=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    print('SAVED', BLEND, flush=True)


# ---- studio ------------------------------------------------------------------------------------------------------------------------
def studio(sc):
    w = bpy.data.worlds.new('Studio')
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (.0045, .005, .0065, 1)

    def area(name, loc, energy, size, color, size_y=None, target=(0, 0, .22)):
        l = bpy.data.lights.new(name, 'AREA')
        l.energy, l.size, l.color = energy, size, color
        if size_y:
            l.shape, l.size_y = 'RECTANGLE', size_y
        o = bpy.data.objects.new(name, l)
        o.location = loc
        o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
        bpy.context.collection.objects.link(o)

    area('Key', (-.60, -.62, 1.05), 10.5, .30, (1, .98, .96))
    area('Fill', (.95, -.55, .10), 3.5, .5, (.88, .94, 1))
    area('RimL', (-.65, .50, .35), 11, .12, (1, .80, .62), .9)
    area('RimR', (.65, .50, .35), 11, .12, (.70, .86, 1), .9)
    area('BackFill', (.10, .95, .95), 6.5, .35, (1, .98, .96))
    area('Low', (-.30, -.75, -.30), 1.6, .4, (1, 1, 1))
    cam = bpy.data.objects.new('Camera', bpy.data.cameras.new('Camera'))
    bpy.context.collection.objects.link(cam)
    sc.camera = cam
    return cam


SHOTS = {'front': ((0, -1.25, .206), (0, 0, .206), 85, (900, 1400)), 'back': ((.40, 1.18, .26), (0, 0, .206), 85, (900, 1400)),
         'threequarter': ((.66, -1.05, .34), (0, 0, .206), 85, (900, 1400)), 'side': ((1.22, -.16, .24), (0, 0, .206), 85, (900, 1400)),
         'toad': ((-.16, -.46, .34), (-.035, 0, .275), 85, (1200, 1200)), 'k18': ((.20, -.36, .24), (.048, 0, .262), 85, (1200, 1000)),
         'grip': ((.10, -.48, .13), (0, 0, .078), 85, (900, 1400)), 'badge': ((.05, -.24, .04), (0, 0, .020), 85, (1200, 1000)),
         'circuit': ((.20, -.30, .40), (.05, 0, .365), 85, (1200, 1000)), 'edge': ((.42, -.20, .46), (.06, 0, .36), 85, (1200, 1000))}


def render(outdir, only, blank):
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    sc = bpy.context.scene
    cam = studio(sc)
    print('GPU', gpu())
    sc.cycles.samples = int(os.environ.get('K18_SAMPLES', '72'))
    sc.cycles.use_denoising = True
    sc.view_settings.view_transform = os.environ.get('K18_VIEW', 'Khronos PBR Neutral')
    sc.render.image_settings.file_format = 'PNG'
    if blank:
        me = bpy.data.objects['K18_Head'].data
        for v in me.vertices:                                                # the relief lies flat while it is hidden
            x, y, z = v.co
            if FACE_Y - .0008 < abs(y) < FACE_Y + .0028 and abs(x) < hw(y_of(z)) * MM - 8e-3 and z < z_of(O['top'] + 30):
                v.co.y = math.copysign(FACE_Y, y)
        for m in bpy.data.materials:
            if m.node_tree:
                for nd in m.node_tree.nodes:
                    if nd.name.startswith('rev_') and nd.name != 'rev_carbon':
                        nd.outputs[0].default_value = -1
                    if nd.name == 'black':
                        nd.outputs[0].default_value = 1
    os.makedirs(outdir, exist_ok=True)
    for name in only or list(SHOTS):
        loc, target, lens, res = SHOTS[name]
        cam.location, cam.data.lens = loc, lens
        cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
        sc.render.resolution_x, sc.render.resolution_y = res
        sc.render.filepath = os.path.join(outdir, ('blank_' if blank else 'r_') + name + '.png')
        bpy.ops.render.render(write_still=True)
        print('RENDERED', name, flush=True)


# ---- the game: FBX, textures, thumbnail -------------------------------------------------------------------------------------------
def flatten_layer(head):
    """second UV set of the head: x = 1 where the relief may lie flat (the face, not the frame), y = height above the face plane (m)"""
    import OpenImageIO as oiio
    rv = oiio.ImageBuf(os.path.join(WORK, 'face_reveal.png')).get_pixels(oiio.FLOAT)
    me = head.data
    layer = me.uv_layers.new(name='Flatten')
    for loop in me.loops:
        x, y, z = me.vertices[loop.vertex_index].co
        fx = x if y < 0 else -x
        u, v = face_uv(fx, z)
        iy, ix = int(np.clip((1 - v) * rv.shape[0], 0, rv.shape[0] - 1)), int(np.clip(u * rv.shape[1], 0, rv.shape[1] - 1))
        ident = round(rv[iy, ix, 0] * 8)
        face = FACE_Y - .0008 < abs(y) < FACE_Y + .0028 and ident != 4 and abs(x) < hw(y_of(z)) * MM - 6e-3
        layer.data[loop.index].uv = (1.0 if face else 0.0, (abs(y) - FACE_Y) if face else 0.0)


def export(unity_dir):
    """K18Paddle.fbx (head with its flatten layer, grip) and the maps under the game's names"""
    import shutil
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    os.makedirs(unity_dir, exist_ok=True)
    head = bpy.data.objects['K18_Head']
    flatten_layer(head)
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.data.objects:
        if o.type in ('MESH', 'EMPTY'):
            o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(unity_dir, 'K18Paddle.fbx'), use_selection=True, object_types={'MESH', 'EMPTY'},
                             apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             use_mesh_modifiers=True, mesh_smooth_type='FACE', use_tspace=True, add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    for s, d in (('face_color', 'T_K18_Face_BaseColor'), ('face_normal', 'T_K18_Face_Normal'), ('face_mask', 'T_K18_Face_Mask'),
                 ('grip_color', 'T_K18_Grip_BaseColor'), ('grip_normal', 'T_K18_Grip_Normal'), ('grip_mask', 'T_K18_Grip_Mask')):
        shutil.copyfile(os.path.join(WORK, s + '.png'), os.path.join(unity_dir, d + '.png'))
    # the reveal maps: R part id / 8, G order inside the part; 8 bit, read without filtering
    import OpenImageIO as oiio
    for s, d, size in (('face_reveal', 'T_K18_Face_Reveal', 1024), ('grip_reveal', 'T_K18_Grip_Reveal', 1024)):
        a = oiio.ImageBuf(os.path.join(WORK, s + '.png')).get_pixels(oiio.FLOAT)[..., :3]
        h = a.shape[0] // size
        a = a[::h, ::h]
        out = oiio.ImageBuf(oiio.ImageSpec(a.shape[1], a.shape[0], 3, oiio.UINT8))
        out.set_pixels(oiio.ROI(), np.ascontiguousarray(np.dstack([a[..., 0], a[..., 1], np.zeros_like(a[..., 0])])).astype(np.float32))
        out.write(os.path.join(unity_dir, d + '.png'))
    print('EXPORTED', sorted(os.listdir(unity_dir)), flush=True)


def thumbnail(path):
    """1024 px transparent shop thumbnail framed like the other paddles"""
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    sc = bpy.context.scene
    cam = studio(sc)
    print('GPU', gpu())
    sc.cycles.samples = 160
    sc.cycles.use_denoising = True
    sc.render.film_transparent = True
    sc.view_settings.view_transform = 'Standard'
    sc.view_settings.exposure = .1
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA'
    sc.render.resolution_x = sc.render.resolution_y = 1024
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = .4118 * 1024 / 792
    loc, target = Vector((.32, -1.3, .30)), Vector((0, 0, .2059))
    cam.location = loc
    cam.rotation_euler = (target - loc).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print('THUMBNAIL', path, flush=True)


if __name__ == '__main__' and '--' in sys.argv and os.path.basename(__file__) == 'build_k18.py':
    ARGS = sys.argv[sys.argv.index('--') + 1:]
    setup(ARGS[0])
    if ARGS[1] == 'build':
        build()
    elif ARGS[1] == 'render':
        render(os.path.abspath(ARGS[2]), ARGS[3].split(',') if len(ARGS) > 3 and ARGS[3] != 'all' else None, 'blank' in ARGS)
    elif ARGS[1] == 'export':
        export(os.path.abspath(ARGS[2]))
    elif ARGS[1] == 'thumbnail':
        thumbnail(os.path.abspath(ARGS[2]))
