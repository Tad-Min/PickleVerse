"""Khử nhiễu và lưu EXR nén. blender --background --factory-startup --python exr.py -- <npy> <exr> <nhieu|khong> [...lặp lại]"""
import bpy,numpy as np,sys; ag=sys.argv[sys.argv.index('--')+1:]
s=bpy.context.scene; s.render.engine='BLENDER_WORKBENCH'; s.render.use_compositing=True; s.view_settings.view_transform='Raw'; s.render.resolution_percentage=100; s.render.image_settings.file_format='OPEN_EXR'; s.render.image_settings.color_mode='RGB'; s.render.image_settings.color_depth='16'; s.render.image_settings.exr_codec='DWAA'; s.render.image_settings.quality=90 if hasattr(s.render.image_settings,'quality') else 90
for k in range(0,len(ag),3):
    x=np.load(ag[k]).astype(np.float32); h,w=x.shape[:2]; im=bpy.data.images.new('x',w,h,alpha=False,float_buffer=True); im.colorspace_settings.name='Non-Color'; im.pixels.foreach_set(np.dstack([x,np.ones((h,w),np.float32)]).ravel()); im.update(); s.render.resolution_x,s.render.resolution_y=w,h
    ng=bpy.data.node_groups.new('c','CompositorNodeTree'); ng.interface.new_socket(name='Image',in_out='OUTPUT',socket_type='NodeSocketColor'); i=ng.nodes.new('CompositorNodeImage'); i.image=im; o=ng.nodes.new('NodeGroupOutput'); q=i.outputs['Image']
    if ag[k+2]=='nhieu': d=ng.nodes.new('CompositorNodeDenoise'); ng.links.new(q,d.inputs['Image']); q=d.outputs['Image']
    ng.links.new(q,o.inputs[0]); s.compositing_node_group=ng; s.render.filepath=ag[k+1]; bpy.ops.render.render(write_still=True); print('EXR',ag[k+1],w,h,flush=True); bpy.data.images.remove(im)
