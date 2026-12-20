"""Nón sáng, đèn xa, vị trí đèn pha của bản đêm. blender --background ../work/nhe_dem.blend --python dem_them.py -> game/dem_them.npz"""
import bpy,numpy as np,json,sys; sys.stdout.reconfigure(encoding='utf-8'); O='D:/Github/PickleVerse/BlenderWork/san_pho/work/game/'
V=[];N=[];C=[];T=[];nv=0; far=None
for o in bpy.data.objects:
    if o.name.startswith('quầng'):
        me=o.data; mw=np.array(o.matrix_world); co=np.array([v.co for v in me.vertices]); z=co[:,2]; h=(z-z.min())/(z.max()-z.min()); m=me.materials[0]; e=next(q for q in m.node_tree.nodes if q.type=='EMISSION'); col=np.array(e.inputs[0].default_value[:3]); ks=[q for q in m.node_tree.nodes if q.type=='MATH' and q.operation=='MULTIPLY' and not q.inputs[1].links and not q.inputs[1].is_linked]
        k=next(q.inputs[1].default_value for q in m.node_tree.nodes if q.type=='MATH' and q.operation=='MULTIPLY' and q.inputs[0].links and q.inputs[0].links[0].from_node.type=='MATH' and q.inputs[0].links[0].from_node.operation=='ADD' and not q.inputs[1].links)
        nn=np.array([v.normal for v in me.vertices]); p=co@mw[:3,:3].T+mw[:3,3]; V.append(p); N.append(nn@mw[:3,:3].T); C.append(np.c_[np.tile(col*k,(len(p),1)),h]); me.calc_loop_triangles(); T.append(np.array([t.vertices for t in me.loop_triangles])+nv); nv+=len(p)
    if o.name.startswith('đèn xa') and o.type=='MESH': me=o.data; me.calc_loop_triangles(); far=(np.array([o.matrix_world@v.co for v in me.vertices]),np.array([t.vertices for t in me.loop_triangles]))
P=[(o.name,list(o.location),list((o.matrix_world.to_3x3()@__import__('mathutils').Vector((0,0,-1))))) for o in bpy.data.objects if o.type=='LIGHT' and o.name.startswith('đèn pha')]
np.savez(O+'dem_them.npz',v=np.concatenate(V),n=np.concatenate(N),c=np.concatenate(C),t=np.concatenate(T),fv=far[0],ft=far[1]); json.dump(dict(pha=P,ghe=json.loads(bpy.context.scene['GHE'])),open(O+'dem_them.json','w',encoding='utf-8'),ensure_ascii=False); print('THÊM: nón',len(V),'tam giác',sum(len(t) for t in T),'đèn pha',P)
