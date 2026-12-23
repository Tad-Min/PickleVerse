"""Gas simulations -> flipbooks (Mantaflow + Cycles volumes).

    blender --background --factory-startup --python fx_sim.py -- <kind> bake   [res]
    blender --background --factory-startup --python fx_sim.py -- <kind> render [px] [samples] [first last]

kinds: dust  a burst of dust that rolls outward (lit from six sides, two RGB renders: right/top/back and left/bottom/front)
       ball  a fireball with black smoke (emission + alpha)
       wall  a line of flames, for the ring of fire (emission + alpha)
Frames go to cache/fx/<kind>/r_*.exr; pack_fx.py makes the sheets.
"""
import math, os, sys, time
import bpy
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bl

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
A = sys.argv[sys.argv.index('--') + 1:]
KIND, MODE = A[0], A[1]
DIR = os.path.join(ROOT, 'cache', 'fx', KIND)
os.makedirs(DIR, exist_ok=True)
CFG = {
    'dust': dict(size=(4, 4, 4), end=66, res=96, start=2),
    'ball': dict(size=(4, 4, 4.4), end=42, res=104, start=1),
    'blast': dict(size=(4, 4, 4.4), end=34, res=128, start=1),
    'wall': dict(size=(3.0, 1.2, 2.6), end=110, res=128, start=40),
}[KIND]

sc = bl.reset(w=256, h=256)
sc.frame_start, sc.frame_end = 1, CFG['end']
sc.render.fps = 30


def cube(name, size, loc):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return o


def fluid(o, typ):
    bpy.context.view_layer.objects.active = o
    m = o.modifiers.new('Fluid', 'FLUID')
    m.fluid_type = typ
    return m


def bake():
    sx, sy, sz = CFG['size']
    dom = cube('Domain', (sx, sy, sz), (0, 0, sz / 2))
    md = fluid(dom, 'DOMAIN')
    s = md.domain_settings
    s.domain_type = 'GAS'
    s.resolution_max = int(A[2]) if MODE == 'bake' and len(A) > 2 else CFG['res']
    s.cache_directory = os.path.join(DIR, 'sim')
    s.cache_type = 'ALL'
    s.cache_data_format = 'OPENVDB'
    s.cache_frame_start, s.cache_frame_end = 1, CFG['end']
    s.use_adaptive_domain = False
    s.use_noise = KIND != 'wall'
    s.noise_scale = 2
    s.noise_strength = 1.6
    s.openvdb_cache_compress_type = 'ZIP'
    for side in ('front', 'back', 'right', 'left', 'top', 'bottom'):
        setattr(s, 'use_collision_border_' + side, side == 'bottom')


    def key(st, name, keys):
        for f, v in keys:
            setattr(st, name, v)
            st.keyframe_insert(name, frame=f)


    def lumpy(name, loc, scale, seed, amount=.35):
        """an emitter with lumps, so the plume breaks up instead of rising as a mushroom"""
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, radius=1, location=(0, 0, 0))
        o = bpy.context.object
        o.name = name
        rng = np.random.default_rng(seed)
        d = rng.normal(size=(26, 3))
        d /= np.linalg.norm(d, axis=1, keepdims=True)
        h = rng.uniform(-1, 1, 26)
        for v in o.data.vertices:
            n = np.array(v.co) / np.linalg.norm(v.co)
            k = np.exp((d @ n - 1) * 9)
            v.co = v.co * float(1 + amount * (k * h).sum() / k.max())
        o.scale = scale
        o.location = loc
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        return o


    if KIND == 'dust':
        s.alpha, s.beta, s.vorticity = .04, .30, .55
        s.use_dissolve_smoke, s.dissolve_speed = True, 90
        for i, (x, y, z, r) in enumerate(((0, 0, 1.70, .40), (.36, .05, 1.95, .26), (-.36, -.1, 1.55, .28), (.05, .35, 1.50, .26), (-.2, .05, 2.05, .22), (.28, -.2, 1.38, .22))):
            o = lumpy('e%d' % i, (x, y, z), (r, r, r), i)
            f = fluid(o, 'FLOW').flow_settings
            f.flow_type, f.flow_behavior = 'SMOKE', 'INFLOW'
            f.density, f.temperature = 1.4, .6
            f.use_initial_velocity = True
            f.velocity_normal = 3.6
            f.velocity_coord = (x * 5.5, y * 5.5, (z - 1.7) * 5.5)
            key(f, 'use_inflow', [(1, True), (4, True), (5, False)])
    elif KIND in ('ball', 'blast'):
        s.alpha, s.beta, s.vorticity = .25, .9, .50
        s.burning_rate, s.flame_smoke, s.flame_vorticity, s.flame_max_temp, s.flame_ignition = (.26, 1.3, .70, 2.6, 1.3) if KIND == 'ball' else (.30, 2.4, .95, 2.8, 1.3)
        s.flame_smoke_color = (.05, .04, .035)
        for i, (x, y, z, r) in enumerate(((0, 0, 1.8, .36), (.40, .10, 1.95, .25), (-.40, -.12, 1.78, .27), (.10, .35, 1.50, .24), (-.12, -.25, 2.20, .24), (.24, -.2, 1.42, .22), (-.25, .1, 1.40, .20))):
            o = lumpy('e%d' % i, (x, y, z), (r, r, r), 10 + i + (40 if KIND == 'blast' else 0), .45 if KIND == 'ball' else .75)
            f = fluid(o, 'FLOW').flow_settings
            f.flow_type, f.flow_behavior = 'BOTH', 'INFLOW'
            f.fuel_amount, f.density, f.temperature = 1.5, .6, 2.0
            f.use_initial_velocity = True
            f.velocity_normal = 4.2
            f.velocity_coord = (x * 7, y * 7, (z - 1.8) * 7 + .4)
            key(f, 'use_inflow', [(1, True), (6, True), (7, False)])
    else:
        s.alpha, s.beta, s.vorticity = .6, 2.6, .12
        s.burning_rate, s.flame_smoke, s.flame_vorticity, s.flame_max_temp, s.flame_ignition = 1.05, .15, .70, 3.2, 1.4
        s.use_dissolve_smoke, s.dissolve_speed = True, 12
        rng = np.random.default_rng(3)
        for i, x in enumerate(np.linspace(-1.15, 1.15, 9)):
            r = rng.uniform(.10, .17)
            o = lumpy('e%d' % i, (x, rng.uniform(-.06, .06), .10), (r * 1.25, r, r * .7), 20 + i, .4)
            f = fluid(o, 'FLOW').flow_settings
            f.flow_type, f.flow_behavior = 'FIRE', 'INFLOW'
            f.use_initial_velocity = True
            f.velocity_coord = (0, 0, .9)
            ph = rng.uniform(0, 6)
            for fr in range(1, CFG['end'] + 1, 6):                    # each jet breathes
                f.fuel_amount = 1.0 + .55 * math.sin(fr * .33 + ph)
                f.keyframe_insert('fuel_amount', frame=fr)

    if True:
        t0 = time.time()
        with bpy.context.temp_override(object=dom, active_object=dom, selected_objects=[dom]):
            bpy.ops.fluid.bake_all()
        print('BAKED', KIND, s.resolution_max, round(time.time() - t0, 1), 's')



if MODE == 'bake':
    bake()
    sys.exit()

# ---- render --------------------------------------------------------------------------------------------------------------------------
px, smp = int(A[2]), int(A[3])
sc.render.engine = 'CYCLES'
bpy.context.preferences.addons['cycles'].preferences.compute_device_type = 'OPTIX'
bpy.context.preferences.addons['cycles'].preferences.get_devices()
for dv in bpy.context.preferences.addons['cycles'].preferences.devices:
    dv.use = dv.type == 'OPTIX'
sc.cycles.device = 'GPU'
sc.cycles.samples = smp
sc.cycles.use_denoising = True
sc.cycles.denoiser = 'OPTIX'
sc.cycles.volume_bounces = 3 if KIND == 'dust' else 1
sc.cycles.max_bounces = 4
if hasattr(sc.cycles, 'volume_step_rate'):
    sc.cycles.volume_step_rate = 1.5
sc.render.film_transparent = True
sc.render.use_persistent_data = False
sc.world.use_nodes = True
sc.world.node_tree.nodes['Background'].inputs[1].default_value = 0
sc.render.image_settings.file_format = 'OPEN_EXR'
sc.render.image_settings.color_mode = 'RGBA'
sc.render.image_settings.color_depth = '16'
cam = bl.camera(sc)
cam.data.type = 'ORTHO'
if KIND == 'wall':
    cam.data.ortho_scale = 3.0
    sc.render.resolution_x, sc.render.resolution_y = px * 2, int(px * 2 * 2.4 / 3.0)
    bl.look_at(cam, (0, -8, 1.2), (0, 0, 1.2))
else:
    cam.data.ortho_scale = 4.0
    sc.render.resolution_x = sc.render.resolution_y = px
    cz = 2.0 if KIND == 'dust' else 2.2
    bl.look_at(cam, (0, -8, cz), (0, 0, cz))
m = bpy.data.materials.new('Vol')
m.use_nodes = True
g = bl.N(m.node_tree, True)
out = g.new('ShaderNodeOutputMaterial')
v = g.new('ShaderNodeVolumePrincipled')
v.inputs['Density Attribute'].default_value = 'density_noise' if KIND != 'wall' else 'density'
g.l.new(v.outputs[0], out.inputs['Volume'])
sx, sy, sz = CFG['size']
vd = bpy.data.volumes.new('Gas')
vo = bl.link(bpy.data.objects.new('Gas', vd))
vd.materials.append(m)
vo.location = (-sx / 2, -sy / 2, 0)


def gas(f):
    """the frame's grids as a plain volume object: a fluid domain in the render file would wipe the cache"""
    for sub, nm in (('noise', 'fluid_noise_%04d.vdb'), ('data', 'fluid_data_%04d.vdb')):
        p = os.path.join(DIR, 'sim', sub, nm % f)
        if os.path.exists(p):
            break
    vd.filepath = p
    vd.grids.load()
    bpy.context.view_layer.update()
    return p


if KIND == 'dust':
    v.inputs['Color'].default_value = (.92, .92, .92, 1)
    v.inputs['Density'].default_value = 9.
    v.inputs['Anisotropy'].default_value = .1
else:
    v.inputs['Color'].default_value = (.08, .06, .05, 1)
    v.inputs['Density'].default_value = 7. if KIND == 'ball' else 13. if KIND == 'blast' else 1.5
    fl = g.attr('flame_noise' if KIND != 'wall' else 'flame')
    # flame -> colour: deep red skirts, orange body, yellow-white heart
    c = g.ramp(fl, [(0., (0, 0, 0)), (.12, (.22, .010, .0)), (.32, (.95, .10, .006)), (.58, (1., .34, .035)), (.85, (1., .66, .20)), (1., (1., .86, .52))])
    g.put(v.inputs['Emission Color'], c)
    g.put(v.inputs['Emission Strength'], g.mul(g.math('POWER', fl, 1.5 if KIND == 'wall' else 1.9 if KIND == 'ball' else 2.6), 26. if KIND == 'wall' else 34. if KIND == 'ball' else 60.))
    v.inputs['Blackbody Intensity'].default_value = 0.
L = []
if KIND == 'dust':                                                # three lamps at once, one per channel: scattering is linear
    P = [[(1, 0, 0, 90, 'right'), (0, 1, 0, 0, 'top'), (0, 0, 1, 0, 'back')], [(1, 0, 0, 0, 'left'), (0, 1, 0, 0, 'bottom'), (0, 0, 1, 0, 'front')]]
    dirs = {'right': (6, 0, 2), 'left': (-6, 0, 2), 'top': (0, 0, 8), 'bottom': (0, 0, -4), 'back': (0, 6, 2), 'front': (0, -6, 2)}
first, last = (int(A[4]), int(A[5])) if len(A) > 5 else (CFG['start'], CFG['end'])
t0 = time.time()
for ps in (range(2) if KIND == 'dust' else (0,)):
    if KIND == 'dust':
        for o in L:
            bpy.data.objects.remove(o)
        L = [bl.light(n, 'SUN', dirs[n], (r, gg, b), 5., .35, (0, 0, 2)) for r, gg, b, _, n in P[ps]]
    for f in range(first, last + 1, int(A[6]) if len(A) > 6 else 1):
        gas(f)
        sc.render.filepath = os.path.join(DIR, 'r%d_%03d.exr' % (ps, f))
        bpy.ops.render.render(write_still=True)
print('RENDERED', KIND, last - first + 1, round(time.time() - t0, 1), 's')
