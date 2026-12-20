"""Ảnh phản chiếu quanh sân (cho kính, vũng nước). blender --background ../work/san_pho[_dem].blend --python pano.py -- ngay|dem"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy,math,studio; b=sys.argv[-1]; s=bpy.context.scene; studio.setup(96,1024,512); s.render.use_compositing=False; s.cycles.denoiser='OPENIMAGEDENOISE'; s.view_settings.view_transform='Raw'; s.view_settings.gamma=1
if 'Khán giả' in bpy.data.collections:
    for o in bpy.data.collections['Khán giả'].objects: o.hide_render=True
for o in bpy.data.objects:
    if o.name.startswith('quầng'): o.hide_render=True
c=s.camera; c.data.type='PANO'; c.data.panorama_type='EQUIRECTANGULAR'; c.location=(0,3,3.2); c.rotation_euler=(math.pi/2,0,0); c.data.dof.use_dof=False
s.render.image_settings.file_format='OPEN_EXR'; s.render.image_settings.color_depth='16'; s.render.image_settings.exr_codec='ZIP'; s.render.filepath=studio.OUT+'game/pano_'+b+'.exr'; bpy.ops.render.render(write_still=True); print('PANO XONG',b)
