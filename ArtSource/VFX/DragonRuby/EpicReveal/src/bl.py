"""Blender helpers shared by the look tests and the film: meshes from arrays, node shorthand, the dragon's materials."""
import bpy
import numpy as np
from mathutils import Matrix, Vector


def reset(engine='BLENDER_EEVEE', w=1920, h=1080, samples=32):
    for c in (bpy.data.objects, bpy.data.meshes, bpy.data.lights, bpy.data.cameras):
        for o in list(c):
            c.remove(o)
    sc = bpy.context.scene
    sc.render.engine = engine
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.render.resolution_percentage = 100
    sc.eevee.taa_render_samples = samples
    sc.view_settings.view_transform = 'Standard'
    sc.world = bpy.data.worlds.new('W')
    return sc


def link(o):
    bpy.context.scene.collection.objects.link(o)
    return o


def mesh(name, V, F, attrs=None, mat=None, smooth=True):
    """attrs: name -> (n,) float, (n,3) colour or vector"""
    me = bpy.data.meshes.new(name)
    V = np.asarray(V, np.float32)
    F = np.asarray(F, np.int32)
    me.vertices.add(len(V))
    me.vertices.foreach_set('co', V.ravel())
    if len(F):
        me.loops.add(F.size)
        me.loops.foreach_set('vertex_index', F.ravel())
        me.polygons.add(len(F))
        me.polygons.foreach_set('loop_start', np.arange(0, F.size, F.shape[1], dtype=np.int32))
        if smooth:
            me.polygons.foreach_set('use_smooth', np.ones(len(F), bool))
        me.update(calc_edges=True)
    for k, a in (attrs or {}).items():
        a = np.asarray(a, np.float32)
        if a.ndim == 1:
            me.attributes.new(k, 'FLOAT', 'POINT').data.foreach_set('value', a)
        elif k.startswith('C'):
            q = np.ones((len(a), 4), np.float32)
            q[:, :3] = a
            me.attributes.new(k, 'FLOAT_COLOR', 'POINT').data.foreach_set('color', q.ravel())
        else:
            me.attributes.new(k, 'FLOAT_VECTOR', 'POINT').data.foreach_set('vector', a.ravel())
    if mat:
        me.materials.append(mat)
    return link(bpy.data.objects.new(name, me))


class N:
    """node shorthand on a material (or any node tree)"""

    def __init__(self, tree, clear=False):
        self.t = tree
        self.n, self.l = tree.nodes, tree.links
        if clear:
            self.n.clear()

    def new(self, typ, **kw):
        nd = self.n.new(typ)
        for k, v in kw.items():
            setattr(nd, k, v)
        return nd

    def put(self, sock, x):
        if x is None:
            return
        if isinstance(x, bpy.types.NodeSocket):
            self.l.new(x, sock)
        elif isinstance(x, bpy.types.Node):
            self.l.new(x.outputs[0], sock)
        else:
            sock.default_value = x

    def math(self, op, a, b=None, c=None, clamp=False):
        nd = self.new('ShaderNodeMath', operation=op, use_clamp=clamp)
        for i, x in enumerate((a, b, c)):
            self.put(nd.inputs[i], x)
        return nd.outputs[0]

    def add(self, a, b): return self.math('ADD', a, b)
    def mul(self, a, b): return self.math('MULTIPLY', a, b)
    def sub(self, a, b): return self.math('SUBTRACT', a, b)

    def vmath(self, op, a, b=None, c=None, s=None):
        nd = self.new('ShaderNodeVectorMath', operation=op)
        self.put(nd.inputs[0], a)
        self.put(nd.inputs[1], b)
        if c is not None:
            self.put(nd.inputs[2], c)
        if s is not None:
            self.put(nd.inputs['Scale'], s)
        return nd.outputs[1] if op in ('LENGTH', 'DOT_PRODUCT', 'DISTANCE') else nd.outputs[0]

    def attr(self, name, out='Fac'):
        return self.new('ShaderNodeAttribute', attribute_name=name).outputs[out]

    def value(self, name, v=0.):
        nd = self.new('ShaderNodeValue')
        nd.name = nd.label = name
        nd.outputs[0].default_value = v
        return nd.outputs[0]

    def smooth(self, x, lo, hi, a=0., b=1.):
        nd = self.new('ShaderNodeMapRange', interpolation_type='SMOOTHSTEP')
        for i, v in enumerate((x, lo, hi, a, b)):
            self.put(nd.inputs[i], v)
        return nd.outputs[0]

    def mix(self, f, a, b, blend='MIX'):
        nd = self.new('ShaderNodeMix', data_type='RGBA', blend_type=blend)
        self.put(nd.inputs[0], f)
        self.put(nd.inputs[6], a)
        self.put(nd.inputs[7], b)
        return nd.outputs[2]

    def mixf(self, f, a, b):
        nd = self.new('ShaderNodeMix', data_type='FLOAT')
        self.put(nd.inputs[0], f)
        self.put(nd.inputs[2], a)
        self.put(nd.inputs[3], b)
        return nd.outputs[0]

    def noise(self, vec, scale, detail=3., rough=.55, out=0, dim='3D'):
        nd = self.new('ShaderNodeTexNoise', noise_dimensions=dim)
        self.put(nd.inputs['Vector'], vec)
        self.put(nd.inputs['Scale'], scale)
        self.put(nd.inputs['Detail'], detail)
        self.put(nd.inputs['Roughness'], rough)
        return nd.outputs[out]

    def voronoi(self, vec, scale, feature='F1', rand=1., out='Distance'):
        nd = self.new('ShaderNodeTexVoronoi', feature=feature)
        self.put(nd.inputs['Vector'], vec)
        self.put(nd.inputs['Scale'], scale)
        self.put(nd.inputs['Randomness'], rand)
        return nd.outputs[out]

    def sep(self, v):
        nd = self.new('ShaderNodeSeparateXYZ')
        self.put(nd.inputs[0], v)
        return nd.outputs

    def comb(self, x, y, z):
        nd = self.new('ShaderNodeCombineXYZ')
        for i, v in enumerate((x, y, z)):
            self.put(nd.inputs[i], v)
        return nd.outputs[0]

    def ramp(self, f, stops, interp='LINEAR'):
        nd = self.new('ShaderNodeValToRGB')
        cr = nd.color_ramp
        cr.interpolation = interp
        while len(cr.elements) < len(stops):
            cr.elements.new(.5)
        for e, (p, c) in zip(cr.elements, stops):
            e.position = p
            e.color = (*c, 1) if len(c) == 3 else c
        self.put(nd.inputs[0], f)
        return nd.outputs[0]

    def bump(self, h, strength, dist=.002, normal=None):
        nd = self.new('ShaderNodeBump')
        self.put(nd.inputs['Strength'], strength)
        self.put(nd.inputs['Distance'], dist)
        self.put(nd.inputs['Height'], h)
        if normal is not None:
            self.put(nd.inputs['Normal'], normal)
        return nd.outputs[0]


def material(name):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    g = N(m.node_tree)
    p = next(x for x in g.n if x.type == 'BSDF_PRINCIPLED')
    out = next(x for x in g.n if x.type == 'OUTPUT_MATERIAL')
    return m, g, p, out


# ---- the dragon's materials --------------------------------------------------------------------------------------------------------
def mat_skin(rest='rest', micro=1.):
    """scaled hide: colour, roughness and metal from the sculpt; pores, a wet coat, warm light through the thin parts"""
    m, g, p, out = material('Dragon Hide')
    pos = g.attr(rest, 'Vector')
    n1 = g.noise(pos, 34., 5., .6)
    n2 = g.noise(pos, 9., 3., .55)
    c = g.mix(1., g.attr('C', 'Color'), g.ramp(n1, [(.25, (.62, .55, .55)), (.75, (1.25, 1.18, 1.1))]), 'MULTIPLY')
    c = g.mix(1., c, g.ramp(n2, [(.3, (.80, .72, .70)), (.7, (1.12, 1.1, 1.1))]), 'MULTIPLY')
    g.put(p.inputs['Base Color'], c)
    r = g.math('ADD', g.attr('R'), g.mul(g.sub(n1, .5), .34), clamp=True)
    g.put(p.inputs['Roughness'], g.math('MAXIMUM', r, .08))
    g.put(p.inputs['Metallic'], g.attr('M'))
    p.inputs['Specular IOR Level'].default_value = .62
    g.put(p.inputs['Coat Weight'], g.mul(g.attr('X'), .32))
    p.inputs['Coat Roughness'].default_value = .16
    p.inputs['Subsurface Weight'].default_value = .0
    v = g.voronoi(pos, 210., 'DISTANCE_TO_EDGE')
    h = g.add(g.mul(g.smooth(v, 0., .10), .16), g.mul(n1, .8))
    g.put(p.inputs['Normal'], g.bump(h, .17 * micro, .0026))
    g.put(p.inputs['Coat Normal'], g.bump(n1, .05 * micro, .0026))
    return m


def mat_horn():
    m, g, p, out = material('Dragon Horn')
    pos = g.attr('rest', 'Vector')
    st = g.noise(g.vmath('MULTIPLY', pos, (6., 40., 40.)), 3., 5., .65)
    c = g.mix(1., g.attr('C', 'Color'), g.ramp(st, [(.28, (.42, .34, .28)), (.72, (1.18, 1.12, 1.05))]), 'MULTIPLY')
    g.put(p.inputs['Base Color'], c)
    g.put(p.inputs['Roughness'], g.math('ADD', g.attr('R'), g.mul(g.sub(st, .5), .5), clamp=True))
    g.put(p.inputs['Metallic'], g.attr('M'))
    p.inputs['Coat Weight'].default_value = .22
    p.inputs['Coat Roughness'].default_value = .2
    g.put(p.inputs['Normal'], g.bump(st, .30, .006))
    return m


def mat_fin():
    m, g, p, out = material('Dragon Fin')
    c = g.attr('C', 'Color')
    g.put(p.inputs['Base Color'], c)
    g.put(p.inputs['Roughness'], g.attr('R'))
    g.put(p.inputs['Metallic'], g.attr('M'))
    p.inputs['Coat Weight'].default_value = .25
    p.inputs['Coat Roughness'].default_value = .22
    p.inputs['Transmission Weight'].default_value = 0.
    tr = g.new('ShaderNodeBsdfTranslucent')
    g.put(tr.inputs[0], g.mix(1., c, (1., .42, .20, 1), 'MULTIPLY'))
    mx = g.new('ShaderNodeMixShader')
    mx.inputs[0].default_value = .22
    g.l.new(p.outputs[0], mx.inputs[1])
    g.l.new(tr.outputs[0], mx.inputs[2])
    g.l.new(mx.outputs[0], out.inputs[0])
    return m


def mat_tooth():
    m, g, p, out = material('Dragon Tooth')
    n = g.noise(g.attr('rest', 'Vector'), 60., 3.)
    g.put(p.inputs['Base Color'], g.mix(1., g.attr('C', 'Color'), g.ramp(n, [(.3, (.75, .68, .58)), (.7, (1.1, 1.08, 1.0))]), 'MULTIPLY'))
    p.inputs['Roughness'].default_value = .20
    p.inputs['Coat Weight'].default_value = .6
    p.inputs['Coat Roughness'].default_value = .06
    return m


def mat_wet():
    m, g, p, out = material('Dragon Mouth')
    pos = g.attr('rest', 'Vector')
    n = g.noise(pos, 45., 4., .6)
    g.put(p.inputs['Base Color'], g.mix(1., g.attr('C', 'Color'), g.ramp(n, [(.3, (.6, .5, .5)), (.7, (1.2, 1.1, 1.1))]), 'MULTIPLY'))
    p.inputs['Roughness'].default_value = .30
    p.inputs['Coat Weight'].default_value = .8
    p.inputs['Coat Roughness'].default_value = .08
    g.put(p.inputs['Normal'], g.bump(n, .35, .006))
    return m


def mat_eye():
    """amber iris with radial fibres, a slit pupil, a dark ring and a veined, wet white; X = angle from the gaze axis, PC, PS = cosine and sine of the angle round it"""
    m, g, p, out = material('Dragon Eye')
    th, c, s = g.attr('X'), g.attr('PC'), g.attr('PS')
    glow, pupil = g.value('EyeGlow', .25), g.value('Pupil', .30)
    x, y = g.mul(th, c), g.mul(th, s)
    R = .80                                                       # the iris fills most of the opening
    fib = g.noise(g.comb(g.mul(c, 9.), g.mul(s, 9.), g.mul(th, 1.5)), 2.2, 5., .68)
    fib2 = g.noise(g.comb(g.mul(c, 26.), g.mul(s, 26.), g.mul(th, 2.6)), 2.0, 3., .6)
    f = g.add(g.mul(fib, .65), g.mul(fib2, .45))
    rr = g.add(g.math('DIVIDE', th, R), g.mul(g.sub(fib, .5), .16))
    iris = g.ramp(rr, [(.0, (.95, .55, .06)), (.30, (1., .50, .035)), (.55, (.86, .26, .012)), (.80, (.50, .075, .006)), (.96, (.05, .006, .002)), (1.0, (.01, .002, .001))])
    iris = g.mix(1., iris, g.ramp(f, [(.34, (.12, .08, .05)), (.52, (.75, .7, .6)), (.70, (1.7, 1.55, 1.25))]), 'MULTIPLY')
    # slit: two arcs that meet in points above and below
    yy = g.math('DIVIDE', y, .56)
    half = g.mul(g.mul(pupil, .60), g.math('MAXIMUM', g.sub(1., g.mul(yy, yy)), .0))
    slit = g.math('DIVIDE', g.add(g.math('ABSOLUTE', x), .004), g.add(half, .006))
    pin = g.smooth(slit, .86, 1.04)
    ring = g.mul(g.smooth(slit, 1.0, 1.08), g.smooth(slit, 1.9, 1.05))
    iris = g.mix(ring, iris, (1.0, .72, .20, 1))
    iris = g.mix(pin, (.0015, .001, .001, 1), iris)
    vein = g.noise(g.comb(g.mul(c, 5.), g.mul(s, 5.), g.mul(th, 6.)), 3., 6., .75)
    white = g.ramp(vein, [(.35, (.36, .07, .02)), (.55, (.52, .30, .10)), (.75, (.60, .42, .20))])
    k = g.smooth(th, R - .035, R + .06)
    col = g.mix(k, iris, white)
    col = g.mix(1., col, g.ramp(th, [(.0, (1, 1, 1)), (.95 / 1.8, (1, 1, 1)), (1.25 / 1.8, (.30, .16, .12))]) if False else (1, 1, 1, 1), 'MULTIPLY')
    g.put(p.inputs['Base Color'], col)
    p.inputs['Roughness'].default_value = .35
    p.inputs['Specular IOR Level'].default_value = .2
    g.put(p.inputs['Emission Color'], col)
    inner = g.mul(g.smooth(th, R * 1.0, R * .35), pin)
    g.put(p.inputs['Emission Strength'], g.mul(glow, g.add(g.mul(inner, 1.), .05)))
    g.put(p.inputs['Normal'], g.bump(f, .55, .004))
    return m


def mat_cornea():
    """clear and wet: only its reflections show; a painted fire ring + lamp in the reflection (cheap, works in a game too)"""
    m, g, p, out = material('Dragon Cornea')
    m.surface_render_method = 'BLENDED'
    g.n.remove(p)
    gl = g.new('ShaderNodeBsdfAnisotropic')
    gl.inputs['Roughness'].default_value = .03
    gl.inputs['Color'].default_value = (1, 1, 1, 1)
    fr = g.new('ShaderNodeFresnel')
    fr.inputs[0].default_value = 1.38
    em = g.new('ShaderNodeEmission')
    tc = g.new('ShaderNodeTexCoord')
    x, y, z = g.sep(tc.outputs['Reflection'])
    refl = g.value('Refl', 1.)
    # the ring of fire on the floor, seen as a flame line under the horizon; a cool window of light above
    az = g.math('ARCTAN2', x, g.mul(y, -1.))
    fl = g.noise(g.comb(g.mul(az, 6.), g.sub(g.mul(z, 1.5), g.value('ReflT', 0.)), g.mul(g.value('ReflT2', 0.), .4)), 2.0, 4., .6)
    top = g.add(-.34, g.mul(g.sub(fl, .45), 1.1))
    fire = g.mul(g.math('POWER', g.smooth(z, top, g.sub(top, .42)), 1.5), g.smooth(z, -.95, -.55))
    col = g.mix(g.smooth(z, -.25, -.65), (1., .16, .012, 1), (1., .50, .10, 1))
    lamp = g.mul(g.mul(g.smooth(z, .52, .60), g.smooth(z, .90, .82)), g.mul(g.smooth(az, -.75, -.60), g.smooth(az, .30, .12)))
    pad = g.value('ReflPad', 0.)
    px = g.math('ABSOLUTE', g.sub(az, g.value('ReflAz', .16)))
    rise = g.mul(g.sub(pad, 1.), .75)
    zp = g.sub(z, rise)
    blade = g.mul(g.smooth(g.add(px, g.mul(g.smooth(zp, -.02, .16), .06)), .17, .15), g.mul(g.smooth(zp, -.52, -.46), g.smooth(zp, .16, .12)))
    grip = g.mul(g.smooth(px, .045, .035), g.smooth(zp, -.44, -.50))
    shape = g.mul(g.math('MAXIMUM', blade, grip), g.smooth(pad, 0., .05))
    c2 = g.mix(1., g.mix(1., (0, 0, 0, 1), g.mix(1., col, g.comb(fire, fire, fire), 'MULTIPLY'), 'ADD'), g.mix(1., (.10, .14, .19, 1), g.comb(lamp, lamp, lamp), 'MULTIPLY'), 'ADD')
    c2 = g.mix(shape, c2, (0, 0, 0, 1))
    g.put(em.inputs[0], c2)
    g.put(em.inputs[1], g.mul(refl, g.add(g.mul(fr.outputs[0], 2.6), .22)))
    tr = g.new('ShaderNodeBsdfTransparent')
    mx = g.new('ShaderNodeMixShader')
    g.put(mx.inputs[0], g.math('MINIMUM', g.add(fr.outputs[0], .03), 1.))
    g.l.new(tr.outputs[0], mx.inputs[1])
    g.l.new(gl.outputs[0], mx.inputs[2])
    ad = g.new('ShaderNodeAddShader')
    g.l.new(mx.outputs[0], ad.inputs[0])
    g.l.new(em.outputs[0], ad.inputs[1])
    g.l.new(ad.outputs[0], out.inputs[0])
    return m


MATS = {'skin': mat_skin, 'horn': mat_horn, 'fin': mat_fin, 'tooth': mat_tooth, 'wet': mat_wet, 'eye': mat_eye, 'cornea': mat_cornea}


def light(name, typ, loc, color, watts, size=.1, target=None):
    d = bpy.data.lights.new(name, typ)
    d.color, d.energy = color, watts
    if typ == 'AREA':
        d.size = size
    elif typ == 'SUN':
        d.angle = size
    else:
        d.shadow_soft_size = size
    o = link(bpy.data.objects.new(name, d))
    o.location = loc
    if target is not None:
        o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    return o


def look_at(cam, pos, look, roll=0.):
    q = (Vector(look) - Vector(pos)).to_track_quat('-Z', 'Y').to_matrix() @ Matrix.Rotation(roll, 3, 'Z')
    cam.matrix_world = Matrix.Translation(Vector(pos)) @ q.to_4x4()


def camera(sc, lens=50):
    c = link(bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')))
    c.data.sensor_width = 36
    c.data.lens = lens
    c.data.clip_start = .01
    sc.camera = c
    return c


def load_parts(path):
    z = np.load(path, allow_pickle=True)
    keys = ('V', 'F', 'C', 'R', 'M', 'J', 'L', 'K', 'X', 'E')
    return {str(n): dict({k: z['%s.%s' % (n, k)] for k in keys}, mat=str(z['%s.mat' % n])) for n in z['parts']}, z
