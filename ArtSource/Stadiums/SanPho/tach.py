"""Bước 1. Gom cả khu phố bản nhẹ thành mảng số. blender --background ../work/nhe.blend --python tach.py -> ../work/game/tat_ca.npz (nhà, đồ vật, đất), la.npz (lá thật, để lấy màu cho tán cây)"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy,numpy as np,json,collections
sys.stdout.reconfigure(encoding='utf-8')
OUT='D:/Github/PickleVerse/BlenderWork/san_pho/work/game/'; os.makedirs(OUT,exist_ok=True)
dg=bpy.context.evaluated_depsgraph_get(); court={o.name for o in bpy.data.collections['Sân đấu (giữ nguyên)'].objects}
mid={}; M=lambda m:mid.setdefault(m.name if m else '-',len(mid)); cache={}
def mesh(o):
    k=o.data.name_full if o.type=='MESH' else o.name_full
    if k in cache: return cache[k]
    me=bpy.data.meshes.new_from_object(o,depsgraph=dg) if o.type!='MESH' else o.data
    g=lambda c,a,n,t:(lambda x:(c.foreach_get(a,x),x)[1])(np.empty(n,t)); nv,nf,nl=len(me.vertices),len(me.polygons),len(me.loops)
    co=g(me.vertices,'co',nv*3,np.float32).reshape(-1,3); ls=g(me.polygons,'loop_start',nf,np.int32); lt=g(me.polygons,'loop_total',nf,np.int32); mi=g(me.polygons,'material_index',nf,np.int32); sm=g(me.polygons,'use_smooth',nf,bool); lv=g(me.loops,'vertex_index',nl,np.int32)
    var=np.full(nf,.5,np.float32); at=me.attributes.get('var'); at and at.domain=='FACE' and at.data.foreach_get('value',var)
    uv=np.full(nl*2,-1e6,np.float32); ul=me.uv_layers.get('met'); ul and ul.data.foreach_get('uv',uv)
    sh=np.zeros(nf,np.int32); at=me.attributes.get('manh')
    if at: at.data.foreach_get('value',sh)
    mats=np.array([M(m) for m in me.materials] or [M(None)]); cache[k]=(co,ls,lt,mats[np.clip(mi,0,len(mats)-1)],sm,lv,var,uv.reshape(-1,2),sh); return cache[k]
A=collections.defaultdict(list); Lf=collections.defaultdict(list); nsh=0; on={}; nl=0; nll=0
for inst in dg.object_instances:
    o=inst.object
    if o.type not in('MESH','FONT') or o.name in court or (not inst.is_instance and o.hide_render): continue
    co,ls,lt,mi,sm,lv,var,uv,sh=mesh(o); mw=np.array(inst.matrix_world,np.float64); p=(co@mw[:3,:3].T.astype(np.float32))+mw[:3,3].astype(np.float32); sc=abs(np.linalg.det(mw[:3,:3]))**(1/3); par=(inst.parent.name if inst.is_instance and inst.parent else o.name).split('.')[0]
    leaf=o.name.startswith(('chùm','hoa phượng','lá ','giay','bụi chậu','lưỡi hổ','dây rủ','khóm cỏ','rào cây')) and not o.name.startswith('lá rụng'); D=Lf if leaf else A
    D['p'].append(p[lv]); D['lt'].append(lt); D['mi'].append(mi); D['on'].append(np.full(len(lt),on.setdefault(o.name.split('.')[0]+'|'+par,len(on))))
    if leaf:
        g=lambda n:(lambda a:(a.data.foreach_get('value',x),x)[1] if a else x)(o.data.attributes.get(n)) ; x=np.zeros(len(lt),np.float32); D['var'].append(g('var').copy()); D['dep'].append(g('dep').copy()); cn=np.empty(len(lv)*3,np.float32); o.data.corner_normals.foreach_get('vector',cn); iv=np.linalg.inv(mw[:3,:3]).T.astype(np.float32); cn=cn.reshape(-1,3)@iv.T; D['cn'].append((cn/np.maximum(np.linalg.norm(cn,axis=1),1e-9)[:,None]).astype(np.float32)); D['ins'].append(np.full(len(lt),len(D['lt'])-1)); D['mw'].append(mw.astype(np.float32).reshape(1,16)); D['src'].append([o.data.name]); continue
    D['sm'].append(sm); D['var'].append(var); D['uv'].append(np.where(uv<-1e5,np.nan,uv*sc)); D['sh'].append(sh+nsh); nsh+=int(sh.max())+1 if len(sh) else 0
src=np.array([q[0] for q in Lf.pop('src')]); R=lambda D:{k:np.concatenate(v) for k,v in D.items()}
a=R(A); np.savez(OUT+'tat_ca.npz',**a); l=R(Lf); np.savez(OUT+'la.npz',src=src,**l)
json.dump(dict(mat={v:k for k,v in mid.items()},ten={v:k for k,v in on.items()}),open(OUT+'ten.json','w',encoding='utf-8'),ensure_ascii=False)
print('TÁCH XONG: mặt',len(a['lt']),'tam giác',int((a['lt']-2).sum()),'mảnh',nsh,'| lá: mặt',len(l['lt']),'chùm',len(src))
