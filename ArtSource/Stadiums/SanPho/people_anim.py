"""Nướng các nhịp động tác thành lưới: người chơi nhún chờ bóng 24 hình, khán giả vỗ tay 12 hình."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy,math; bpy.ops.wm.read_factory_settings(use_empty=True)
import people; from people import *
from kit import *
def bake(f,rots,name,n,player=False):
    """nạp một lần, tạo dáng n lần"""
    o=load(f); arm=next(q for q in o if q.type=='ARMATURE')
    if arm.animation_data: arm.animation_data.action=None
    pdl=None
    if player:
        q=load('Models/Paddle.glb'); pd=[x for x in q if x.type=='MESH' and not x.name.startswith('Ico')][0]; pme=pd.data.copy(); pme.transform(pd.matrix_world); [bpy.data.objects.remove(x) for x in q]; lo=min(v.co.z for v in pme.vertices); pme.transform(Matrix.Scale(.165,4)@Matrix.Translation((0,0,-lo-.36)))
    base=None
    for k in range(n):
        for b in arm.pose.bones: b.matrix_basis.identity()
        t=TAU*k/n; pose(arm,rots(t)); dg=bpy.context.evaluated_depsgraph_get(); c=bpy.data.collections.new(f'{name}_{k:02d}'); ms=[]
        for x in o:
            if x.type!='MESH' or x.name.startswith('Icosphere') or 'LOD1' in x.name: continue
            me=bpy.data.meshes.new_from_object(x.evaluated_get(dg)); me.transform(x.matrix_world); ms.append(me)
        if player:
            z=min(v.co.z for me in ms for v in me.vertices); off=V((0,0,-z)); pb=arm.pose.bones['PKV_PaddleSocket_R']; hd=next(b for b in arm.pose.bones if b.name.endswith('RightHand')); M=arm.matrix_world@pb.matrix; hp=arm.matrix_world@hd.matrix; d=(hp@V((0,1,0))-hp@V((0,0,0))).normalized(); up=(d*.35+V((0,0,1))).normalized(); m2=pme.copy(); m2.transform(Matrix.Translation(M.translation+d*.02)@V((0,0,1)).rotation_difference(up).to_matrix().to_4x4()); ms.append(m2)
        else: h=(arm.matrix_world@next(b for b in arm.pose.bones if b.name=='pelvis').matrix).translation; off=V((-h.x,-h.y,-h.z+.12))
        for me in ms: me.transform(Matrix.Translation(off)); c.objects.link(bpy.data.objects.new(f'{name}_{k:02d}',me))
        c.use_fake_user=True
    for x in o: bpy.data.objects.remove(x)
def rd(amp,ph):
    def f(t): s=math.sin(t+ph); u=(1+math.cos(2*(t+ph)))/2; return [('LeftUpLeg','X',-34-9*u*amp),('RightUpLeg','X',-31-9*u*amp),('LeftLeg','X',56+14*u*amp),('RightLeg','X',53+14*u*amp),('LeftFoot','X',-22-5*u*amp),('RightFoot','X',-22-5*u*amp),('LeftUpLeg','Y',-9-2*s),('RightUpLeg','Y',9-2*s),('Spine','X',12+3*u),('Spine','Y',3*s),('Spine1','X',10),('Head','X',-16-2*u),('RightArm','X',-42-4*u),('RightForeArm','X',-52+4*s),('RightForeArm','Z',24),('LeftArm','X',-44-4*u),('LeftForeArm','X',-46-5*s),('LeftForeArm','Z',-34)]
    return f
bake('Models/Female.glb',rd(1,0),'Nữ',24,True); bake('Models/Male.glb',rd(1,1.1),'Nam',24,True)
def clap(t): a=(1+math.cos(t))/2; return SIT+[('spine.002','X',6+2*math.sin(t)),('upper_arm.L','X',-50),('upper_arm.R','X',-50),('forearm.L','X',-60),('forearm.R','X',-60),('upper_arm.L','Z',-14-13*(1-a)),('upper_arm.R','Z',14+13*(1-a)),('forearm.L','Z',-14-22*(1-a)),('forearm.R','Z',14+22*(1-a))]
def cheer(t): return SIT+[('upper_arm.L','X',-138+16*math.sin(t)),('upper_arm.R','X',-128+16*math.sin(t+.8)),('forearm.L','X',-26+14*math.sin(t)),('forearm.R','X',-32+14*math.sin(t+.8)),('chest','Z',8*math.sin(t))]
for n,f in CR.items(): bake(f,clap,f'{n} vỗ',12); bake(f,cheer,f'{n} reo',24)
bpy.ops.wm.save_as_mainfile(filepath='D:/Github/PickleVerse/BlenderWork/san_pho/work/nguoi.blend',compress=True); print('NƯỚNG XONG',len(bpy.data.collections))
