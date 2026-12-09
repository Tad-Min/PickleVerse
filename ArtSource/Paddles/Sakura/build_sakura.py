"""Sakura paddle - model, materials, renders and export (Blender 5.1, script only).

    blender --background --factory-startup --python build_sakura.py -- <work_dir> build              build + save the blend
    blender --background --factory-startup --python build_sakura.py -- <work_dir> render [shots]     studio renders r_<shot>.png
    blender --background --factory-startup --python build_sakura.py -- <work_dir> thumbnail <png>    1024 px shop thumbnail
    blender --background --factory-startup --python build_sakura.py -- <work_dir> export <unity_dir>  FBX + textures

<work_dir> must hold the output of make_sakura_maps.py (face_*, grip_*, outline.json).
Paddle space: metres, x right, z up, painted front faces -y, pommel bottom at z = 0, height 0.4118.

Head: a glossy pink tube frame swept along the painted outline, the painting as a real relief on both faces (displaced from
the height map, the back is the front turned round). Grip set: a collar of pink cords wound under the head, the satin wrap
(pink and white ribbons, small blossoms), and the pommel: a rounded cap crowned with a ring of large cherry blossoms, each
with five cupped, notched petals and a heart of stamens.
"""
import json, math, os, sys
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
ARGS = sys.argv[sys.argv.index('--') + 1:]
WORK, MODE = os.path.abspath(ARGS[0]), ARGS[1]
BLEND = os.path.join(HERE, 'SakuraPaddle.blend')
O = json.load(open(os.path.join(WORK, 'outline.json')))
MM = O['mm_per_px'] * 1e-3                 # metres per reference pixel
BOT, TOP = O['bottom_px'], O['top_px']
HD = O['head']
ROWS, HALF = np.array(O['rows'], float), np.array(O['half'], float)
RELIEF = .0026                             # height of the relief over the face plane
FACE_Y = .0064                             # face plane, from the centre
OVAL = .84                                 # grip section: depth / width
GS, SW, PET, HRT = O['grip_swatch'], O['swatch'], O['petal'], O['heart']


def hw(y):
    return float(np.interp(y, ROWS, HALF))


def z_of(y):
    return (BOT - y) * MM


def y_of(z):
    return BOT - z / MM


def face_uv(x, z):
    """planar front projection into the head sheet"""
    y = y_of(z)
    return (x / MM + HD['half_px']) * HD['scale'] / HD['size'], 1 - (y - HD['top_px']) * HD['scale'] / HD['size']


U = O['unrolled']
WRAP_Z = (z_of(O['wrap'][1]), z_of(O['wrap'][0]))


def wrap_uv(theta, z):
    """unrolled satin wrap: a = 0.5 at the front, increasing towards +x"""
    a = theta / (2 * math.pi) + .5
    t = (z - WRAP_Z[0]) / (WRAP_Z[1] - WRAP_Z[0])
    k = U['size'] / HD['size']
    return a * k, 1 - (1 - t) * k


# ---- generic helpers -------------------------------------------------------------------------------------------------------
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
    bm.to_mesh(o.data)
    bm.free()


def facing_out(o, centre=None):
    """turn the faces of a part outwards (the game culls back faces)"""
    me = o.data
    score = 0.0
    for p in me.polygons:
        c = p.center if centre is None else p.center - Vector(centre)
        score += p.normal.dot(Vector((c.x, c.y, 0)) if centre is None else c)
    if score < 0:
        me.flip_normals()


def tris(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


def image(name, path, colorspace='sRGB'):
    img = bpy.data.images.load(path, check_existing=True)
    img.name = name
    img.colorspace_settings.name = colorspace
    return img


# ---- head ---------------------------------------------------------------------------------------------------------------------
HEAD_END = O['collar'][0] + 9.0                 # the frame runs into the collar, which hides the joint


def head_outline(n):
    """open polyline (x, z) from the left neck over the crown to the right neck, evenly spaced, symmetric"""
    ys = np.arange(TOP + 2, HEAD_END + .1, 1.0)
    xr = np.array([hw(y) for y in ys])
    xt = np.linspace(0, xr[0], 24)[:-1]
    yt = TOP - .6 + (ys[0] - TOP + .6) * (xt / xr[0]) ** 2.2
    right = np.concatenate([np.stack([xt, yt], 1), np.stack([xr, ys], 1)])
    path = np.vstack([right[::-1] * [-1, 1], right[1:]])
    path = np.stack([path[:, 0] * MM, z_of(path[:, 1])], 1)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))])
    q = np.linspace(0, s[-1], n)
    p = np.stack([np.interp(q, s, path[:, 0]), np.interp(q, s, path[:, 1])], 1)
    for _ in range(4):
        p[1:-1] = .25 * p[:-2] + .5 * p[1:-1] + .25 * p[2:]
    p[:, 0] = (p[:, 0] - p[::-1, 0]) / 2
    p[:, 1] = (p[:, 1] + p[::-1, 1]) / 2
    return p


def inward(p):
    t = np.gradient(p, axis=0)
    t /= np.linalg.norm(t, axis=1, keepdims=True)
    return np.stack([t[:, 1], -t[:, 0]], 1)


# front half of the frame: inset from the outer edge (mm), depth towards the front (mm) - a round, glossy tube
RIM = [(0.0, 0.0), (0.05, 3.4), (0.30, 6.0), (0.90, 7.8), (1.80, 8.8), (3.00, 9.2), (4.20, 8.9), (5.10, 8.1), (5.70, 7.1), (6.00, 6.4)]


def build_head(mat, seg, face_res):
    p = head_outline(seg)
    n = inward(p)
    if np.mean(n[len(n) // 2:, 0]) > 0:            # right flank must point inwards (-x)
        n = -n
    prof = [(d, -y) for d, y in RIM[::-1]] + [(d, y) for d, y in RIM[1:]]
    nu = len(prof)
    verts = []
    for i in range(seg):
        for d, y in prof:
            q = p[i] + n[i] * d * 1e-3
            verts.append((q[0], y * 1e-3, q[1]))
    faces = [(j * nu + i, j * nu + i + 1, (j + 1) * nu + i + 1, (j + 1) * nu + i) for j in range(seg - 1) for i in range(nu - 1)]
    g0, g1, gv0, gv1 = SW['guard']
    uv = []
    for f in faces:
        depth = np.mean([abs(verts[v][1]) for v in f])
        for v in f:
            x, y, z = verts[v]
            if depth > .0062:
                uv.append(face_uv(x if y < 0 else -x, z))
            else:
                k = v % nu
                d = prof[k][1]
                uv.append((g0 + (g1 - g0) * np.clip((d + 7.4) / 14.8, 0, 1), (gv0 + gv1) / 2 + .02 * math.sin(v * .37)))
    rim = mesh_object('Frame', verts, faces, [mat], uv)
    facing_out(rim)

    # painted relief on the front; the back is the same surface turned round
    hm = np.load(os.path.join(WORK, 'face_height.npy')).astype(np.float32)
    h, w = hm.shape
    inner = p + n * 5.95e-3
    zs = np.linspace(inner[:, 1].min() + 1e-4, inner[:, 1].max() - 1e-5, face_res[1])
    r = inner[len(inner) // 2:]
    order = np.argsort(r[:, 1])
    half = np.interp(zs, r[order, 1], r[order, 0])
    nx = face_res[0]
    verts = []
    for j, z in enumerate(zs):
        xs = half[j] * np.linspace(-1, 1, nx)
        for x in xs:
            u, v = face_uv(x, z)
            fx, fy = np.clip(u * w - .5, 0, w - 1.001), np.clip((1 - v) * h - .5, 0, h - 1.001)
            ix, iy = int(fx), int(fy)
            a, b = fx - ix, fy - iy
            hh = (hm[iy, ix] * (1 - a) + hm[iy, ix + 1] * a) * (1 - b) + (hm[iy + 1, ix] * (1 - a) + hm[iy + 1, ix + 1] * a) * b
            edge = min(1, (half[j] - abs(x)) / 3e-3, (zs[-1] - z) / 3e-3, (z - zs[0]) / 3e-3)
            verts.append((x, -(FACE_Y + RELIEF * float(hh) * max(edge, 0) ** .5), z))
    front = mesh_object('Face_Front', verts, grid_faces(nx, len(zs)), [mat])
    if np.mean([poly.normal.y for poly in front.data.polygons]) > 0:
        front.data.flip_normals()
    return rim, front


def finish_face(front, ratio):
    activate(front)
    m = front.modifiers.new('d', 'DECIMATE')
    m.ratio = ratio
    bpy.ops.object.modifier_apply(modifier='d')
    me = front.data
    layer = me.uv_layers.new(name='UVMap') if not me.uv_layers else me.uv_layers[0]
    for loop in me.loops:
        x, y, z = me.vertices[loop.vertex_index].co
        layer.data[loop.index].uv = face_uv(x, z)
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    back = front.copy()
    back.data = me.copy()
    back.name = 'Face_Back'
    bpy.context.collection.objects.link(back)
    for v in back.data.vertices:
        v.co.x, v.co.y = -v.co.x, -v.co.y
    return back


# ---- grip set -------------------------------------------------------------------------------------------------------------------
def radius(y):
    return hw(y) * MM


def revolve(name, profile, seg, mat, uvs):
    """profile: list of (half width in metres, z); uvs: one (u, v) per profile point; elliptic section (depth = OVAL x width)"""
    verts = []
    for rx, z in profile:
        for i in range(seg + 1):
            th = -math.pi + 2 * math.pi * i / seg
            verts.append((rx * math.sin(th), -rx * OVAL * math.cos(th), z))
    nu = seg + 1
    faces = grid_faces(nu, len(profile))
    uv = [uvs[v // nu] for f in faces for v in f]
    o = mesh_object(name, verts, faces, [mat], uv)
    weld(o)
    facing_out(o, (0, 0, float(np.mean([z for _, z in profile]))))
    return o


def cords(y0, y1, count, swell, steps=6):
    """stacked round cords between two reference rows; uv runs across each cord on the cord swatch"""
    prof, uvs = [], []
    cu0, cu1 = GS['cord_u']
    for k in range(count):
        a, b = y0 + (y1 - y0) * k / count, y0 + (y1 - y0) * (k + 1) / count
        for i in range(steps + 1):
            t = i / steps
            y = a + (b - a) * t
            prof.append((radius(y) * .985 + swell * math.sin(math.pi * t) ** .7, z_of(y)))
            uvs.append((cu0 + (cu1 - cu0) * t, GS['cord_v']))
    return prof, uvs


def disc(name, rx, z, down, mat, uv, seg=48):
    verts = [(0, 0, z)] + [(rx * math.sin(-math.pi + 2 * math.pi * i / seg), -rx * OVAL * math.cos(-math.pi + 2 * math.pi * i / seg), z) for i in range(seg)]
    faces = [(0, 1 + i, 1 + (i + 1) % seg) if not down else (0, 1 + (i + 1) % seg, 1 + i) for i in range(seg)]
    return mesh_object(name, verts, faces, [mat], [uv] * (3 * seg), smooth=False)


def surf(theta, z, lift=0.0):
    rx = radius(y_of(z)) * .97
    ry = rx * OVAL
    s, co = math.sin(theta), math.cos(theta)
    nrm = Vector((s / rx, -co / ry, 0)).normalized()
    return Vector((rx * s, -ry * co, z)) + nrm * lift, nrm


def build_wrap(mat, seg, rows):
    verts, uv_of = [], []
    for j in range(rows):
        z = WRAP_Z[0] + (WRAP_Z[1] - WRAP_Z[0]) * j / (rows - 1)
        for i in range(seg + 1):
            th = -math.pi + 2 * math.pi * i / seg
            verts.append(surf(th, z)[0])
            uv_of.append(wrap_uv(th, z))
    faces = grid_faces(seg + 1, rows)
    o = mesh_object('Wrap', verts, faces, [mat], [uv_of[v] for f in faces for v in f])
    weld(o)
    facing_out(o, (0, 0, (WRAP_Z[0] + WRAP_Z[1]) / 2))
    return o


def build_cap(mat, seg):
    """the end of the grip under the flowers: the wrap rounds off into a small pink dome, hidden by the blossoms"""
    y0 = O['pommel'][0]
    r_top = radius(O['wrap'][1] - 6) * .97
    z0 = z_of(y0)
    prof, uvs = [], []
    for k in range(10):
        a = math.pi / 2 * k / 9
        prof.append((max(r_top * math.cos(a) ** .7, 1e-4), .004 + (z0 - .004) * (1 - math.sin(a) ** 1.6)))
        uvs.append(GS['deep'])
    cap = revolve('Cap', prof, seg, mat, uvs)
    return [cap]


def petal_mesh(base, side, out, nrm, length, width, cup, curl, nu=6, nv=8):
    """one cherry petal: a narrow claw at the heart (v = 0), broadest at 70 %, a round tip with its small notch (v = 1);
    returns verts, faces, uvs (front and back)"""
    verts, uvs = [], []
    for j in range(nv):
        v = j / (nv - 1)
        if v < .7:
            wid = width * (.22 + .78 * math.sin(math.pi / 2 * v / .7) ** .8)
        else:
            wid = width * max(0.0, 1 - ((v - .7) / .3) ** 2.4) ** (1 / 2.4)
        wid = max(wid, width * .04)
        for i in range(nu):
            u = -1 + 2 * i / (nu - 1)
            notch = .10 * math.exp(-(u / .30) ** 2) * smooth01((v - .8) / .2)   # the small notch at the tip
            along = length * (v - notch)
            lift = cup * (u * u) * (.3 + .7 * v) + curl * v * v                    # cupped across, tips lifting a little
            p = base + out * along + side * (u * wid) + nrm * lift
            verts.append(p)
            uvs.append((PET['u0'] + (PET['u1'] - PET['u0']) * (u * .5 + .5), PET['v0'] + (PET['v1'] - PET['v0']) * v))
    faces = grid_faces(nu, nv)
    n = len(verts)
    back = [p - nrm * .00045 for p in verts]                                           # the underside, a hair below
    verts = verts + back
    faces = faces + [(a + n, d + n, c + n, b + n) for a, b, c, d in faces]
    uvs = uvs + uvs
    return verts, faces, uvs


def smooth01(x):
    x = min(max(x, 0.0), 1.0)
    return x * x * (3 - 2 * x)


def flower(name, centre, normal, up, size, mat, spin=0.0, petals=5):
    """a five-petal cherry blossom facing 'normal', petals tilted forward, a domed heart of stamens"""
    nrm = Vector(normal).normalized()
    t1 = Vector(up).cross(nrm).normalized()
    t2 = nrm.cross(t1).normalized()
    verts, faces, uvs = [], [], []
    for k in range(petals):
        a = spin + 2 * math.pi * k / petals
        out = (t1 * math.cos(a) + t2 * math.sin(a)).normalized()
        side = nrm.cross(out).normalized()
        tilt = .12                                                      # petals open a little from the heart
        out_t = (out * math.cos(tilt) + nrm * math.sin(tilt)).normalized()
        nrm_t = side.cross(out_t).normalized()
        base = Vector(centre) + out * size * .10 + nrm * size * .02
        v, f, uv = petal_mesh(base, side, out_t, nrm_t, size * .90, size * .52, size * .07, size * .04)
        off = len(verts)
        verts += v
        faces += [tuple(i + off for i in fc) for fc in f]
        uvs += uv
    # the heart: a low dome with the stamen texture
    seg, rings = 16, 3
    off = len(verts)
    rh = size * .30
    verts.append(Vector(centre) + nrm * size * .12)
    uvs.append(((HRT['u0'] + HRT['u1']) / 2, (HRT['v0'] + HRT['v1']) / 2))
    for r in range(1, rings + 1):
        rr = rh * r / rings
        for i in range(seg):
            a = 2 * math.pi * i / seg
            d = t1 * math.cos(a) + t2 * math.sin(a)
            verts.append(Vector(centre) + d * rr + nrm * size * (.12 - .07 * (r / rings) ** 2))
            uvs.append((HRT['u0'] + (HRT['u1'] - HRT['u0']) * (.5 + .5 * math.cos(a) * r / rings * .55),
                        HRT['v0'] + (HRT['v1'] - HRT['v0']) * (.5 + .5 * math.sin(a) * r / rings * .55)))
    for i in range(seg):
        faces.append((off, off + 1 + i, off + 1 + (i + 1) % seg))
    for r in range(rings - 1):
        b0, b1 = off + 1 + r * seg, off + 1 + (r + 1) * seg
        for i in range(seg):
            faces.append((b0 + i, b1 + i, b1 + (i + 1) % seg, b0 + (i + 1) % seg))
    uv = [uvs[i] for fc in faces for i in fc]
    o = mesh_object(name, verts, faces, [mat], uv)
    return o


def build_pommel_flowers(mat):
    """a ball of large blossoms crowning the pommel, as in the painting: an upper ring of five (the front one biggest), a lower
    ring of five turned between them, and one underneath"""
    objs = []
    for tier, (zc, rr, down, size0, size1, turn) in enumerate(((.0245, .0215, -.10, .0175, .0140, 0.0), (.0105, .0165, -.75, .0130, .0125, math.pi / 5))):
        for k in range(5):
            ang = -math.pi / 2 + 2 * math.pi * k / 5 + turn                # tier 0, k = 0 faces the front (-y)
            d = Vector((math.cos(ang), math.sin(ang), 0))
            size = size0 if k == 0 else size1
            centre = Vector((0, 0, zc)) + d * rr
            normal = (d + Vector((0, 0, down))).normalized()
            objs.append(flower('Blossom%d%d' % (tier, k), centre, normal, (0, 0, 1), size, mat, spin=.4 * k + .2 + tier))
    objs.append(flower('BlossomBottom', (0, 0, .0015), (0, 0, -1), (0, 1, 0), .0120, mat, spin=.3))
    return objs


# ---- materials (Blender previews; the game uses its own shader) ---------------------------------------------------------------
def final_materials(face_mat, grip_mat):
    for m, prefix in ((face_mat, 'face'), (grip_mat, 'grip')):
        m.use_nodes = True
        t = m.node_tree
        t.nodes.clear()
        out = t.nodes.new('ShaderNodeOutputMaterial')
        p = t.nodes.new('ShaderNodeBsdfPrincipled')
        t.links.new(p.outputs[0], out.inputs[0])
        b = t.nodes.new('ShaderNodeTexImage')
        b.image = image(prefix + '_base', os.path.join(WORK, prefix + '_base.png'))
        n = t.nodes.new('ShaderNodeTexImage')
        n.image = image(prefix + '_normal', os.path.join(WORK, prefix + '_normal.png'), 'Non-Color')
        k = t.nodes.new('ShaderNodeTexImage')
        k.image = image(prefix + '_mask', os.path.join(WORK, prefix + '_mask.png'), 'Non-Color')
        k.image.alpha_mode = 'CHANNEL_PACKED'
        sep = t.nodes.new('ShaderNodeSeparateColor')
        t.links.new(k.outputs[0], sep.inputs[0])
        mul = t.nodes.new('ShaderNodeMix')
        mul.data_type = 'RGBA'
        mul.blend_type = 'MULTIPLY'
        mul.inputs[0].default_value = .35
        t.links.new(b.outputs[0], mul.inputs[6])
        t.links.new(sep.outputs[1], mul.inputs[7])
        t.links.new(mul.outputs[2], p.inputs['Base Color'])
        t.links.new(sep.outputs[0], p.inputs['Metallic'])
        inv = t.nodes.new('ShaderNodeMath')
        inv.operation = 'SUBTRACT'
        inv.inputs[0].default_value = 1
        t.links.new(k.outputs[1], inv.inputs[1])
        t.links.new(inv.outputs[0], p.inputs['Roughness'])
        nm = t.nodes.new('ShaderNodeNormalMap')
        t.links.new(n.outputs[0], nm.inputs['Color'])
        t.links.new(nm.outputs[0], p.inputs['Normal'])
        t.links.new(b.outputs[0], p.inputs['Emission Color'])
        es = t.nodes.new('ShaderNodeMath')
        es.operation = 'MULTIPLY'
        es.inputs[1].default_value = 1.2
        t.links.new(sep.outputs[2], es.inputs[0])
        t.links.new(es.outputs[0], p.inputs['Emission Strength'])
        # a soft sheen on the satin and petals, a clear coat on the glossy enamel
        p.inputs['Sheen Weight'].default_value = .35
        p.inputs['Sheen Tint'].default_value = (1, .85, .92, 1)
        rng = t.nodes.new('ShaderNodeMapRange')
        rng.interpolation_type = 'SMOOTHSTEP'
        rng.inputs[1].default_value, rng.inputs[2].default_value, rng.inputs[4].default_value = .62, .82, .55
        t.links.new(k.outputs[1], rng.inputs[0])
        t.links.new(rng.outputs[0], p.inputs['Coat Weight'])
        p.inputs['Coat Roughness'].default_value = .06
        if prefix == 'grip':
            p.inputs['Subsurface Weight'].default_value = .15     # petals let a little light through
            p.inputs['Subsurface Radius'].default_value = (1.0, .35, .45)
            p.inputs['Subsurface Scale'].default_value = .002


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = 'METRIC'
    face_mat = bpy.data.materials.new('Sakura_Face')
    grip_mat = bpy.data.materials.new('Sakura_Grip')

    rim, front = build_head(face_mat, 112, (300, 400))
    back = finish_face(front, 4600 / (2 * 299 * 399))
    head = join([rim, front, back], 'Sakura_Head')

    parts = []
    c0, c1 = O['collar']
    prof, uvs = cords(c0, c1, 6, .0010, steps=4)
    parts.append(revolve('Collar', prof, 48, grip_mat, uvs))
    parts.append(disc('CollarTop', radius(c0) * .99, z_of(c0), False, grip_mat, (GS['cord_u'][0], GS['cord_v'])))
    parts.append(build_wrap(grip_mat, 48, 46))
    parts += build_cap(grip_mat, 48)
    parts += build_pommel_flowers(grip_mat)
    for o in parts:
        print('PART', o.name, tris(o))
    grip = join(parts, 'Sakura_Grip')
    print('TRIS head', tris(head), 'grip', tris(grip), 'total', tris(head) + tris(grip))

    final_materials(face_mat, grip_mat)
    root = bpy.data.objects.new('SakuraPaddle', None)
    bpy.context.collection.objects.link(root)
    for o in (head, grip):
        o.parent = root
    bpy.data.orphans_purge(do_recursive=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    print('SAVED', BLEND)


# ---- studio --------------------------------------------------------------------------------------------------------------------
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


def studio():
    sc = bpy.context.scene
    w = bpy.data.worlds.new('Studio')
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (.020, .010, .016, 1)

    def area(name, loc, energy, size, color, target=(0, 0, .22)):
        l = bpy.data.lights.new(name, 'AREA')
        l.energy, l.size, l.color = energy, size, color
        o = bpy.data.objects.new(name, l)
        o.location = loc
        o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
        bpy.context.collection.objects.link(o)

    area('Key', (-.45, -.75, .75), 20, .45, (1, .96, .97))
    area('Fill', (.75, -.55, .25), 8, .5, (1, .86, .92))
    area('Rim', (.25, .75, .55), 18, .35, (1, .55, .75))
    area('Low', (-.1, -.5, -.25), 3.0, .4, (1, .8, .9))
    cam = bpy.data.cameras.new('Camera')
    o = bpy.data.objects.new('Camera', cam)
    bpy.context.collection.objects.link(o)
    sc.camera = o
    return o


def grade(sc, exposure):
    try:
        sc.view_settings.view_transform = 'Khronos PBR Neutral'      # pinks stay pink (AgX turns them salmon)
    except TypeError:
        sc.view_settings.view_transform = 'Standard'
    sc.view_settings.look = 'None'
    sc.view_settings.exposure = exposure


def render():
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    sc = bpy.context.scene
    cam = studio()
    print('GPU', gpu())
    sc.cycles.samples = int(os.environ.get('SK_SAMPLES', '64'))
    sc.cycles.use_denoising = True
    grade(sc, 0.0)
    sc.render.image_settings.file_format = 'PNG'
    shots = {'front': ((0, -1.25, .206), (0, 0, .206), 85, (760, 1400)), 'threequarter': ((.62, -1.05, .34), (0, 0, .206), 85, (900, 1400)),
             'back': ((-.35, 1.2, .28), (0, 0, .206), 85, (900, 1400)), 'grip': ((.07, -.50, .12), (0, 0, .082), 85, (900, 1300)),
             'grip_side': ((.46, -.22, .12), (0, 0, .082), 85, (900, 1300)), 'face': ((.22, -.48, .36), (.0, 0, .29), 85, (1200, 1100)),
             'edge': ((.55, -.05, .30), (0, 0, .25), 85, (900, 1100)), 'pommel': ((.10, -.28, .06), (0, 0, .018), 85, (1100, 1000)), 'pommel_close': ((.03, -.15, .03), (0, 0, .018), 85, (1100, 1000)),
             'pommel_low': ((.12, -.22, -.08), (0, 0, .012), 85, (1100, 1000))}
    only = ARGS[2].split(',') if len(ARGS) > 2 else list(shots)
    for name in only:
        loc, target, lens, res = shots[name]
        cam.location = loc
        cam.data.lens = lens
        cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
        sc.render.resolution_x, sc.render.resolution_y = res
        sc.render.filepath = os.path.join(WORK, 'r_%s.png' % name)
        bpy.ops.render.render(write_still=True)
        print('RENDERED', name, flush=True)


def thumbnail(path):
    """1024 px transparent shop thumbnail framed like the other paddles"""
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    sc = bpy.context.scene
    cam = studio()
    print('GPU', gpu())
    sc.cycles.samples = 160
    sc.cycles.use_denoising = True
    sc.render.film_transparent = True
    grade(sc, .15)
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
    print('THUMBNAIL', path)


def export(unity_dir):
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    os.makedirs(unity_dir, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.data.objects:
        if o.type in ('MESH', 'EMPTY'):
            o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(unity_dir, 'SakuraPaddle.fbx'), use_selection=True, object_types={'MESH', 'EMPTY'},
                             apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             use_mesh_modifiers=True, mesh_smooth_type='FACE', use_tspace=True, add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    import shutil
    for s, d in (('face_base', 'T_Sakura_Face_BaseColor'), ('face_normal', 'T_Sakura_Face_Normal'), ('face_mask', 'T_Sakura_Face_Mask'),
                 ('grip_base', 'T_Sakura_Grip_BaseColor'), ('grip_normal', 'T_Sakura_Grip_Normal'), ('grip_mask', 'T_Sakura_Grip_Mask')):
        shutil.copyfile(os.path.join(WORK, s + '.png'), os.path.join(unity_dir, d + '.png'))
        img = bpy.data.images.get(s)
        if img:
            img.filepath = bpy.path.relpath(os.path.join(unity_dir, d + '.png'), start=os.path.dirname(BLEND))
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    print('EXPORTED', os.listdir(unity_dir))


{'build': build, 'render': render, 'export': lambda: export(ARGS[2]), 'thumbnail': lambda: thumbnail(ARGS[2])}[MODE]()
