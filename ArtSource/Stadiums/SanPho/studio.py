import bpy,math,time
from kit import *
OUT='D:/Github/PickleVerse/BlenderWork/san_pho/work/'
def sun_sky():
    s=bpy.context.scene; w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; nt=w.node_tree; nt.nodes.clear(); n=N(nt); bg=n('Background',{'Color':(.42,.58,.95,1),'Strength':.75}); o=n('OutputWorld'); n.link(bg.outputs[0],o.inputs[0])
    su=bpy.data.objects.new('nắng',bpy.data.lights.new('nắng','SUN')); s.collection.objects.link(su); su.data.energy=5; su.data.color=(1,.78,.52); su.data.angle=.02; su.rotation_euler=(V((.82,.42,-.42))).to_track_quat('-Z','Y').to_euler()
def setup(spp=48,w=1600,h=900,look='AgX - Medium High Contrast',bounces=5):
    s=bpy.context.scene; s.render.engine='CYCLES'; pr=bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type='OPTIX'; pr.get_devices(); [setattr(d,'use',d.type=='OPTIX') for d in pr.devices]; s.cycles.device='GPU'; s.cycles.samples=spp; s.cycles.use_adaptive_sampling=True; s.cycles.adaptive_threshold=.03; s.cycles.use_denoising=True; s.cycles.denoiser='OPTIX'; s.cycles.max_bounces=bounces; s.cycles.transparent_max_bounces=8; s.cycles.sample_clamp_indirect=4; s.cycles.caustics_reflective=s.cycles.caustics_refractive=False; s.render.resolution_x=w; s.render.resolution_y=h; s.view_settings.view_transform='AgX'; s.view_settings.look=look; s.view_settings.gamma=1.06; s.render.use_persistent_data=True
    if not s.camera: ca=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); s.collection.objects.link(ca); s.camera=ca
def shot(n,p,q,lens=30,dof=None,fs=2.8):
    s=bpy.context.scene; ca=s.camera; ca.location=p; ca.rotation_euler=(V(q)-V(p)).to_track_quat('-Z','Y').to_euler(); ca.data.lens=lens; ca.data.clip_end=3000; ca.data.dof.use_dof=bool(dof)
    if dof: ca.data.dof.focus_distance=dof; ca.data.dof.aperture_fstop=fs
    s.render.filepath=OUT+n+'.png'; t=time.time(); bpy.ops.render.render(write_still=True); print('ẢNH',n,round(time.time()-t,1),'s',flush=True)
def cool(hi,lo,most=240):
    """máy nóng quá thì nghỉ: chạy lúc nguội nhanh gấp nhiều lần chạy lúc card tự hãm"""
    import subprocess
    f=lambda:int(subprocess.run(['nvidia-smi','--query-gpu=temperature.gpu','--format=csv,noheader'],capture_output=True,text=True).stdout.strip() or 0)
    if f()>=hi:
        t=time.time()
        while f()>lo and time.time()-t<most: time.sleep(4)
