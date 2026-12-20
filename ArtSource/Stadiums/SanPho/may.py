"""Bản đồ mây cho shader bầu trời của game (cùng công thức với sky.py). blender --background --factory-startup --python may.py"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *; import studio
SUN=V((-.824,-.438,.358)).normalized(); OUT=studio.OUT+'game/'
bpy.ops.wm.read_factory_settings(use_empty=True); sc_=bpy.context.scene
def world(fn):
    w=bpy.data.worlds.new('m'); sc_.world=w; w.use_nodes=True; nt=w.node_tree; nt.nodes.clear(); n=N(nt); col=fn(n); bg=n('Background',{'Color':col,'Strength':1}); o=n('OutputWorld'); n.link(bg.outputs[0],o.inputs[0])
def tich(n):
    """R,G: lớp lớn (mật độ, sáng); B: mật độ lớp nhỏ. Ảnh thứ hai giữ sáng lớp nhỏ"""
    M=n.math; d=n('TexCoord').outputs['Generated']; X,Y,Z=n('SeparateXYZ',{0:d}).outputs; t=0.; rx,ry=X,Y; vec=lambda x,y,z:n('CombineXYZ',{0:x,1:y,2:z}).outputs[0]
    def dens(ox,oz,seed,sc,lo,hi,base,evo):
        """mật độ tại hướng nhìn lệch (ox ngang theo phía nắng, oz lên)"""
        qx,qy,qz=M('ADD',rx,SUN.x*ox),M('ADD',ry,SUN.y*ox),M('ADD',Z,oz); p=vec(qx,qy,M('ADD',M('MULTIPLY',qz,1.75),M('MULTIPLY',t,evo)))
        big=n('TexNoise',{'Vector':vec(qx,qy,M('ADD',M('MULTIPLY',qz,.55),seed)),'Scale':sc*.62,'Detail':2,'Roughness':.5}).outputs['Fac']; bil=n('TexVoronoi',{'Vector':n('VectorMath',{0:p,1:(seed,seed*.7,0)},operation='ADD').outputs[0],'Scale':sc*1.9,'Detail':3.2,'Roughness':.52,'Lacunarity':2.15},feature='F1',normalize=True).outputs['Distance']; fi=n('TexNoise',{'Vector':p,'Scale':sc*5,'Detail':5,'Roughness':.6}).outputs['Fac']
        prof=n('MapRange',{0:qz,1:base,2:hi,3:0,4:1}).outputs[0]; body=M('SUBTRACT',M('ADD',M('MULTIPLY',big,1.75),M('ADD',M('MULTIPLY',M('SUBTRACT',.5,bil),1.15),M('MULTIPLY',M('SUBTRACT',fi,.5),.22))),M('ADD',lo,M('MULTIPLY',M('POWER',prof,.75),.62))); und=n('TexNoise',{'Vector':vec(qx,qy,seed+5),'Scale':sc*2.6,'Detail':3,'Roughness':.55}).outputs['Fac']; qb=M('ADD',qz,M('MULTIPLY',M('SUBTRACT',und,.5),base*1.25)); return M('MULTIPLY',body,n('MapRange',{0:qb,1:base-.30*base,2:base+.34*base,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0])
    def one(seed,sc,lo,hi,base,evo,e):
        d0=dens(0,0,seed,sc,lo,hi,base,evo); d1=dens(e*1.2,e*1.1,seed,sc,lo,hi,base,evo); al=n('MapRange',{0:d0,1:.02,2:.15,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0]; lit=n('MapRange',{0:M('SUBTRACT',d0,d1),1:-.13,2:.17,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0]; up=n('MapRange',{0:Z,1:base,2:base+(hi-base)*.45,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0]; return al,M('ADD',M('MULTIPLY',lit,M('ADD',.35,M('MULTIPLY',up,.65))),M('MULTIPLY',up,.12),clamp=True)
    a1,l1=one(11.3,1.35,.76,.74,.10,.006,.035); a2,l2=one(4.2,3.0,.80,.26,.035,.003,.02); return n('CombineColor',{0:a1,1:l1,2:a2 if LOP==0 else l2}).outputs[0]
studio.setup(48,8192,4096); sc_.cycles.use_denoising=False; sc_.view_settings.view_transform='Raw'; sc_.view_settings.gamma=1; c=sc_.camera; c.data.type='PANO'; c.data.panorama_type='EQUIRECTANGULAR'; c.rotation_euler=(math.pi/2,0,0); c.location=(0,0,0); sc_.render.image_settings.file_format='OPEN_EXR'; sc_.render.image_settings.color_depth='16'; sc_.cycles.use_adaptive_sampling=False
# chỉ dựng dải từ chân trời tới 50 độ
sc_.render.use_border=sc_.render.use_crop_to_border=True; sc_.render.border_min_x=0; sc_.render.border_max_x=1; sc_.render.border_min_y=.5; sc_.render.border_max_y=.5+50/180
for LOP in (0,1): world(tich); sc_.render.filepath=OUT+f'may_{LOP}.exr'; bpy.ops.render.render(write_still=True)
print('MÂY XONG')
# ---- mây tơ và mây vảy trên mặt phẳng p = hướng ngang/(cao+0.16), phủ [-5,5]
bpy.ops.mesh.primitive_plane_add(size=10); pl=bpy.context.object; m,n,out=new_mat('phẳng'); M=n.math; px,py,_=n('SeparateXYZ',{0:n('NewGeometry').outputs['Position']}).outputs; vec=lambda x,y,z:n('CombineXYZ',{0:x,1:y,2:z}).outputs[0]
ci=n('TexNoise',{'Vector':vec(M('MULTIPLY',M('ADD',px,M('MULTIPLY',py,.45)),.34),M('SUBTRACT',M('MULTIPLY',py,1.7),M('MULTIPLY',px,.7)),0.),'Scale':1.15,'Detail':8,'Roughness':.60,'Distortion':.55}).outputs['Fac']; cov=n('TexNoise',{'Vector':vec(M('MULTIPLY',px,.30),M('MULTIPLY',py,.30),3.1),'Scale':1,'Detail':2}).outputs['Fac']
cia=M('MULTIPLY',n('MapRange',{0:ci,1:.44,2:.74,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0],n('MapRange',{0:cov,1:.38,2:.62,3:.1,4:1},interpolation_type='SMOOTHSTEP').outputs[0])
wob=n('TexNoise',{'Vector':vec(px,py,7.7),'Scale':2.2,'Detail':3}).outputs['Color']; vv=n('VectorMath',{0:vec(px,M('MULTIPLY',py,1.5),0.),1:n('VectorMath',{0:wob,1:(.34,.34,.0)},operation='MULTIPLY').outputs[0]},operation='ADD').outputs[0]
vo=n('TexVoronoi',{'Vector':vv,'Scale':3.3,'Smoothness':.9},feature='SMOOTH_F1').outputs['Distance']; vm=n('TexNoise',{'Vector':vec(M('MULTIPLY',px,.33),M('MULTIPLY',py,.55),1.3),'Scale':1.25,'Detail':4,'Roughness':.55}).outputs['Fac']
va=M('MULTIPLY',n('MapRange',{0:M('SUBTRACT',M('MULTIPLY',vm,1.3),vo),1:.24,2:.56,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0],n('MapRange',{0:vm,1:.44,2:.58,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0])
e=n('Emission',{'Color':n('CombineColor',{0:cia,1:va,2:n('MapRange',{0:vo,1:.10,2:.42,3:0,4:1}).outputs[0]}).outputs[0],'Strength':1}); n.link(e.outputs[0],out.inputs[0]); pl.data.materials.append(m)
sc_.render.use_border=False; sc_.render.resolution_x=sc_.render.resolution_y=2048; c.data.type='ORTHO'; c.data.ortho_scale=10; c.location=(0,0,5); c.rotation_euler=(0,0,0); sc_.cycles.samples=16; sc_.render.filepath=OUT+'may_vom.exr'; bpy.ops.render.render(write_still=True); print('VÒM XONG')
