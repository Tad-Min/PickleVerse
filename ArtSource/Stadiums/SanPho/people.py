"""Người trong cảnh: hai nhân vật và khán giả lấy từ mô hình sẵn có của game, tạo dáng tay rồi đông thành lưới."""
import bpy,math,random
from mathutils import Matrix,Vector as V
R='D:/Github/PickleVerse/My project/Assets/LocalMatchContent/'
def load(f):
    a=set(bpy.data.objects); ac=set(bpy.data.actions); bpy.ops.import_scene.gltf(filepath=R+f); new=[o for o in bpy.data.objects if o not in a]
    for i in bpy.data.images:
        if i.size[0]>1024: i.scale(1024,1024)
    return new
def pose(arm,rots):
    """rots: [(xương, trục thế giới, độ)] xoay tuần tự quanh đầu xương"""
    vl=bpy.context.view_layer; vl.update(); M=arm.matrix_world; Mi=M.inverted()
    for b,ax,dg in rots:
        pb=next((p for p in arm.pose.bones if p.name.endswith(b)),None)
        if not pb: continue
        w=M@pb.matrix; h=w.translation.copy(); rr=Matrix.Rotation(math.radians(dg),4,ax); pb.matrix=Mi@(Matrix.Translation(h)@rr@Matrix.Translation(-h)@w); vl.update()
def freeze(objs,name,keep=lambda o:True):
    """gộp lưới đã tạo dáng"""
    dg=bpy.context.evaluated_depsgraph_get(); out=[]
    for o in objs:
        if o.type!='MESH' or o.name.startswith('Icosphere') or not keep(o): continue
        e=o.evaluated_get(dg); me=bpy.data.meshes.new_from_object(e); me.transform(o.matrix_world); n=bpy.data.objects.new(name,me); out.append(n)
    c=bpy.data.collections.new(name); z=min(v.co.z for n in out for v in n.data.vertices); [c.objects.link(n) for n in out]; c['z']=z
    for o in objs: bpy.data.objects.remove(o)
    return c
CR={'Boy':'Audience/Models/PlayBoy_Crowd.glb','T1':'Audience/Models/T1-girl_Crowd.glb','Wibu':'Audience/Models/Wibu_Crowd.glb','Yellow':'Audience/Models/YellowHairGirl_Crowd.glb'}
SIT=[('thigh.L','X',-84),('thigh.R','X',-84),('shin.L','X',86),('shin.R','X',80)]
SITP={'gối':[('spine.002','X',12),('upper_arm.L','X',-38),('upper_arm.R','X',-36),('upper_arm.L','Z',-16),('upper_arm.R','Z',16),('forearm.L','X',-38),('forearm.R','X',-40)],
 'vỗ':[('spine.002','X',6),('upper_arm.L','X',-48),('upper_arm.R','X',-48),('forearm.L','X',-62),('forearm.R','X',-62),('upper_arm.L','Z',-34),('upper_arm.R','Z',34),('forearm.L','Z',-34),('forearm.R','Z',34)],
 'reo':[('upper_arm.L','X',-150),('upper_arm.R','X',-118),('forearm.L','X',-26),('forearm.R','X',-38),('chest','Z',10)]}
def crowd():
    out=[]
    for n,f in CR.items():
        for p,rt in SITP.items():
            o=load(f); arm=next(q for q in o if q.type=='ARMATURE'); pose(arm,SIT+rt); pb=next(b for b in arm.pose.bones if b.name.endswith('pelvis') or b.name=='pelvis'); h=(arm.matrix_world@pb.matrix).translation.copy(); c=freeze(o,f'Khán giả {n} {p}',lambda q:'LOD1' not in q.name)
            for q in c.objects: q.data.transform(Matrix.Translation((-h.x,-h.y,-h.z+.12)))   # gốc = mặt ghế
            out.append(c)
    return out
LEG=[('LeftUpLeg','X',-38),('RightUpLeg','X',-34),('LeftLeg','X',62),('RightLeg','X',58),('LeftFoot','X',-24),('RightFoot','X',-24),('LeftUpLeg','Y',-9),('RightUpLeg','Y',9)]
PL={'chờ':LEG+[('Spine','X',12),('Spine1','X',10),('Head','X',-16),('RightArm','X',-42),('RightForeArm','X',-52),('RightForeArm','Z',24),('LeftArm','X',-44),('LeftForeArm','X',-46),('LeftForeArm','Z',-34)],
 'đánh':LEG+[('Spine','X',10),('Spine1','Z',-34),('Spine','Z',-12),('Head','Z',30),('Head','X',-6),('RightArm','Z',-30),('RightArm','Y',-34),('RightForeArm','X',-28),('RightForeArm','Z',-18),('LeftArm','X',-56),('LeftForeArm','X',-34),('LeftForeArm','Z',-20)]}
def player(f,p,name,paddle=True):
    o=load(f); arm=next(q for q in o if q.type=='ARMATURE')
    if arm.animation_data: arm.animation_data.action=None
    for b in arm.pose.bones: b.matrix_basis.identity()
    pose(arm,PL[p]); pb=arm.pose.bones['PKV_PaddleSocket_R']; hd=next(b for b in arm.pose.bones if b.name.endswith('RightHand')); M=arm.matrix_world@pb.matrix; loc=M.translation.copy(); q=M.to_quaternion(); hp=(arm.matrix_world@hd.matrix); d=(hp@V((0,1,0))-hp@V((0,0,0))).normalized()
    c=freeze(o,name); z=c['z']
    for x in c.objects: x.data.transform(Matrix.Translation((0,0,-z)))
    if paddle:
        n=load('Models/Paddle.glb'); pd=[x for x in n if x.type=='MESH' and not x.name.startswith('Ico')][0]; me=pd.data.copy(); me.transform(pd.matrix_world); ys=[v.co.y for v in me.vertices]; xs=[v.co.x for v in me.vertices]; zs=[v.co.z for v in me.vertices]; print('VỢT',[round(f(v),2) for v in (xs,ys,zs) for f in (min,max)]); ob=bpy.data.objects.new(name+' vợt',me); [bpy.data.objects.remove(x) for x in n]
        L=.40/(max(zs)-min(zs)) if max(zs)-min(zs)>2 else .40/(max(ys)-min(ys)); ax=V((0,0,1)) if max(zs)-min(zs)>2 else V((0,1,0)); up=(d*.35+V((0,0,1))).normalized(); rot=ax.rotation_difference(up).to_matrix().to_4x4(); lo=min((v.co.dot(ax) for v in me.vertices)); me.transform(Matrix.Translation(loc+V((0,0,-z))+d*.02)@rot@Matrix.Scale(L,4)@Matrix.Translation(-ax*(lo+.12/L*.5))); c.objects.link(ob)
    return c
