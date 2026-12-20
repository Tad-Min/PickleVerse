"""Ảnh chùm lá nhìn từ trên và nhìn ngang, gom một tấm 2048. blender --background ../work/nhe.blend --python anh_la.py -> game/la_anh.npy + la_o.json"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy,numpy as np,json,math,studio; from kit import *
sys.stdout.reconfigure(encoding='utf-8'); OUT=studio.OUT+'game/'
KIND=['chùm đa 0','chùm đa 1','chùm phượng 0','chùm phượng 1','hoa phượng 0','hoa phượng 1','chùm bàng 0','chùm bàng 1','chùm sấu 0','chùm sấu 1','chùm tre 0','giay1','giay2','giay3','dây rủ','rào cây']
for m in bpy.data.materials: # bỏ sương
    nt=m.node_tree; out=next((q for q in nt.nodes if q.type=='OUTPUT_MATERIAL'),None) if nt else None
    if out and out.inputs[0].links and out.inputs[0].links[0].from_node.type=='MIX_SHADER' and any(q.type=='CAMERA' for q in nt.nodes): nt.links.new(out.inputs[0].links[0].from_node.inputs[1].links[0].from_socket,out.inputs[0])
src={n:bpy.data.objects[n].data if n in bpy.data.objects else next(o.data for o in bpy.data.objects if o.data and o.data.name==n) for n in KIND}
s=bpy.data.scenes.new('lá'); bpy.context.window.scene=s; studio.setup(96,384,384); s.render.film_transparent=True; s.view_settings.view_transform='Raw'; s.view_settings.gamma=1; s.render.image_settings.file_format='OPEN_EXR'; s.render.image_settings.color_mode='RGBA'; s.render.image_settings.color_depth='32'; s.cycles.use_denoising=False; s.cycles.pixel_filter_type='BOX'; s.cycles.filter_width=1.0
w=bpy.data.worlds.new('trắng'); w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(1,1,1,1); w.node_tree.nodes['Background'].inputs[1].default_value=.30; s.world=w
su=bpy.data.objects.new('su',bpy.data.lights.new('su','SUN')); s.collection.objects.link(su); su.data.energy=3.4; su.data.angle=.25; su.rotation_euler=(.75,.45,0)
ca=s.camera; ca.data.type='ORTHO'; C=6; T=2048//C; S=T-16; A=np.zeros((2048,2048,4),np.float32); info={}; k=0
s.render.resolution_x=s.render.resolution_y=S
for n in KIND:
    me=src[n]; co=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',co); co=co.reshape(-1,3); lo,hi=co.min(0),co.max(0); c=(lo+hi)/2; o=bpy.data.objects.new('x',me); s.collection.objects.link(o); info[n]={'lo':lo.tolist(),'hi':hi.tolist(),'o':[]}
    for v in ((0,1) if n not in('dây rủ','rào cây') else (1,)):
        ex=(hi-lo)[[0,1]] if v==0 else np.array([max((hi-lo)[0],(hi-lo)[1]),(hi-lo)[2]]); ex=ex*1.04; ca.data.ortho_scale=float(ex.max()); ca.location=(c[0],c[1],hi[2]+3) if v==0 else (c[0],lo[1]-3,c[2]); ca.rotation_euler=(0,0,0) if v==0 else (math.pi/2,0,0); s.render.filepath=OUT+'la.exr'; bpy.ops.render.render(write_still=True); im=bpy.data.images.load(OUT+'la.exr',check_existing=False); x=np.empty(S*S*4,np.float32); im.pixels.foreach_get(x); bpy.data.images.remove(im); x=x.reshape(S,S,4)
        a=x[:,:,3]; rgb=x[:,:,:3]/np.maximum(a,1e-4)[:,:,None]; mean=rgb[a>.5].mean(0); x[:,:,:3]=np.where(a[:,:,None]>.02,rgb/mean,0); X,Y=k%C*T+8,k//C*T+8; A[Y:Y+S,X:X+S]=x; fx,fy=ex/ex.max(); info[n]['o'].append(dict(nhin=v,uv=[(X+S*(.5-fx/2))/2048,(Y+S*(.5-fy/2))/2048,(X+S*(.5+fx/2))/2048,(Y+S*(.5+fy/2))/2048],w=float(ex[0]),h=float(ex[1]),phu=float((a>.4).mean()))); k+=1
    bpy.data.objects.remove(o)
# ô đặc cho lá rời
X,Y=2048-60,2048-60; A[Y:Y+52,X:X+52]=1; info['đặc']=[(X+26)/2048,(Y+26)/2048]
np.save(OUT+'la_anh.npy',A.astype(np.float16)); json.dump(info,open(OUT+'la_o.json','w',encoding='utf-8'),ensure_ascii=False,default=float); print('ẢNH LÁ XONG',k,'ô')
