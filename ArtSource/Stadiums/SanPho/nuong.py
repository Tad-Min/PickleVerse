"""Bước 4. Nướng màu và ánh sáng. blender --background ../work/nhe[_dem].blend --python nuong.py -- <ngay|dem> <việc,việc> [spp]
việc: mau (màu bề mặt A0 A1), sang (ánh sáng A0 A1), kinh, dinh (màu theo đỉnh), dat (ánh sáng mặt đất gần, xa), san (bóng nắng và đèn trên sân), la (màu tán lá)"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy,numpy as np,json,time,math,studio; from kit import *
sys.stdout.reconfigure(encoding='utf-8'); ag=sys.argv[sys.argv.index('--')+1:]; BUOI=ag[0]; VIEC=ag[1].split(','); SPP=int(ag[2]) if len(ag)>2 else 0
OUT='D:/Github/PickleVerse/BlenderWork/san_pho/work/game/'; s=bpy.context.scene; studio.setup(32,64,64); s.cycles.use_denoising=False; s.cycles.use_adaptive_sampling=False; s.cycles.sample_clamp_indirect=6; s.cycles.max_bounces=6; s.render.use_compositing=False; s.render.use_persistent_data=False
LEAF=('chùm','hoa phượng','lá ','giay','bụi chậu','lưỡi hổ','dây rủ','khóm cỏ','rào cây'); isleaf=lambda n:n.startswith(LEAF) and not n.startswith('lá rụng')
court={o.name for o in bpy.data.collections['Sân đấu (giữ nguyên)'].objects}
for o in bpy.data.objects:
    if o.type in('MESH','FONT') and o.name not in court and not isleaf(o.name): o.hide_render=True
# bỏ lớp sương, kim loại coi như mờ để bắt được ánh sáng
for m in bpy.data.materials:
    nt=m.node_tree
    if not nt: continue
    out=next((q for q in nt.nodes if q.type=='OUTPUT_MATERIAL'),None)
    if out and out.inputs[0].links:
        mx=out.inputs[0].links[0].from_node
        if mx.type=='MIX_SHADER' and mx.inputs[0].links and any(q.type=='CAMERA' for q in nt.nodes): nt.links.new(mx.inputs[1].links[0].from_socket,out.inputs[0])
    for q in nt.nodes:
        if q.type=='BSDF_PRINCIPLED':
            for l in list(q.inputs['Metallic'].links): nt.links.remove(l)
            q.inputs['Metallic'].default_value=0
a=np.load(OUT+'mat.npz'); l=np.load(OUT+'luoi.npz'); T=json.load(open(OUT+'ten.json',encoding='utf-8')); mat={int(k):v for k,v in T['mat'].items()}
P,lt,mi,sm,var,sh=(a[k] for k in('p','lt','mi','sm','var','sh')); cls,page,AT=l['cls'],l['page'],l['at']; ls=np.r_[0,np.cumsum(lt)[:-1]]
def build(name,F,uv=None,inset=0):
    """lưới từ danh sách mặt; gộp đỉnh trùng trong cùng mảnh để bóng mượt đúng"""
    li=np.concatenate([np.arange(ls[f],ls[f]+lt[f]) for f in F]) if len(F)<2000 else (np.repeat(ls[F]-np.r_[0,np.cumsum(lt[F])[:-1]],lt[F])+np.arange(lt[F].sum())); f_=np.repeat(np.arange(len(F)),lt[F]); p=P[li].astype(np.float64)
    if inset: c=np.add.reduceat(p,np.r_[0,np.cumsum(lt[F])[:-1]])/lt[F][:,None]; p=p+(c[f_]-p)*inset+l['N'][F][f_]*.0015; lv=np.arange(len(p)); v=p
    else: q=np.c_[sh[F][f_],np.round(p*5000).astype(np.int64)]; _,ix,lv=np.unique(q,axis=0,return_index=True,return_inverse=True); v=p[ix]; lv=lv.ravel()
    me=bpy.data.meshes.new(name); me.vertices.add(len(v)); me.vertices.foreach_set('co',v.astype(np.float32).ravel()); me.loops.add(len(lv)); me.loops.foreach_set('vertex_index',lv.astype(np.int32)); me.polygons.add(len(F)); me.polygons.foreach_set('loop_start',np.r_[0,np.cumsum(lt[F])[:-1]].astype(np.int32)); um,ui=np.unique(mi[F],return_inverse=True); [me.materials.append(bpy.data.materials[mat[m]]) for m in um]; me.polygons.foreach_set('material_index',ui.astype(np.int32)); me.polygons.foreach_set('use_smooth',sm[F]); at=me.attributes.new('var','FLOAT','FACE'); at.data.foreach_set('value',var[F])
    if uv is not None: ul=me.uv_layers.new(name='nuong'); ul.data.foreach_set('uv',uv[li].astype(np.float32).ravel())
    me.update(); o=bpy.data.objects.new(name,me); s.collection.objects.link(o); return o,li
KF=cls!='-'; w2=np.c_[(P[:,0]-1)/51.2+.5,P[:,1]/51.2+.5]; w3=np.c_[(P[:,0]-1)/204.8+.5,P[:,1]/204.8+.5]
VA=np.load(OUT+'va.npy') if 'va' in VIEC else np.zeros(0,int); page=np.where(np.isin(np.arange(len(page)),VA),9,page); O={}; O['A0'],_=build('A0',np.nonzero(page==0)[0],AT); O['A1'],_=build('A1',np.nonzero(page==1)[0],AT); O['A2'],_=build('A2',np.nonzero(page==3)[0],AT); O['K'],_=build('K',np.nonzero(page==2)[0],AT)
G_,gl=build('G',np.nonzero(cls=='G')[0],w2); ul=G_.data.uv_layers.new(name='xa'); ul.data.foreach_set('uv',w3[gl].astype(np.float32).ravel()); O['G']=G_; O['V'],_=build('V',np.nonzero(cls=='V')[0]); O['N'],_=build('N',np.nonzero(cls=='N')[0])
bpy.context.view_layer.update(); print('CẢNH GAME',{k:len(o.data.polygons) for k,o in O.items()},flush=True)
b=s.render.bake; b.margin_type='EXTEND'; b.use_clear=True
LUOT=24   # số mẫu mỗi lượt; giữa các lượt card được nghỉ, cộng dồn rồi lấy trung bình
def bake(o,kind,flt,spp,img=None,attr=None,margin=4,uv=None):
    t=time.time(); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; b.margin=margin; k=max(1,round(spp/LUOT)); s.cycles.samples=max(1,round(spp/k)); acc=None; busy=0
    if img:
        if uv: o.data.uv_layers.active=o.data.uv_layers[uv]; o.data.uv_layers[uv].active_render=True
        for m in o.data.materials: nt=m.node_tree; nd=nt.nodes.get('ẢNH NƯỚNG') or nt.nodes.new('ShaderNodeTexImage'); nd.name='ẢNH NƯỚNG'; nd.image=img; [setattr(q,'select',False) for q in nt.nodes]; nd.select=True; nt.nodes.active=nd
    for i in range(k):
        s.cycles.seed=17+i*31; u=time.time()
        if img: bpy.ops.object.bake(type=kind,pass_filter=flt,target='IMAGE_TEXTURES',margin=margin,use_clear=True); src=img.pixels; n_=len(src)
        else: bpy.ops.object.bake(type=kind,pass_filter=flt,target='VERTEX_COLORS'); ca_=o.data.color_attributes.active_color.data; n_=len(ca_)*4
        busy+=time.time()-u; x=np.empty(n_,np.float32); (src.foreach_get(x) if img else ca_.foreach_get('color',x))
        acc=x if acc is None else acc+x; studio.cool(87,80,30)
    if k>1: acc/=k; (img.pixels.foreach_set(acc) if img else ca_.foreach_set('color',acc))
    print('NƯỚNG',BUOI,o.name,kind,k,'lượt',s.cycles.samples,'spp',round(busy,1),'s chạy',round(time.time()-t,1),'s cả nghỉ',flush=True)
def image(n,w,h): im=bpy.data.images.new(n,w,h,alpha=False,float_buffer=True); im.colorspace_settings.name='Non-Color'; return im
def save(im,n): x=np.empty(im.size[0]*im.size[1]*4,np.float32); im.pixels.foreach_get(x); np.save(OUT+n+'.npy',x.reshape(im.size[1],im.size[0],4)[:,:,:3].astype(np.float16)); bpy.data.images.remove(im)
def view(o,on): o.visible_diffuse=o.visible_glossy=o.visible_shadow=o.visible_transmission=o.visible_volume_scatter=on
D={'DIRECT','INDIRECT','DIFFUSE'}; ALL={'DIRECT','INDIRECT','DIFFUSE','EMIT','COLOR','TRANSMISSION'}
if 'mau' in VIEC:
    for k in('A0','A1','A2'): im=image('mau '+k,4096,4096); bake(O[k],'DIFFUSE',{'COLOR'},SPP or 24,im); save(im,'mau_'+k)
if 'sang' in VIEC:
    for k in('A0','A1','A2'): im=image('sang '+k,2048,2048); bake(O[k],'DIFFUSE',{'DIRECT','INDIRECT'},SPP or 96,im,margin=3); save(im,f'sang_{k}_{BUOI}')
if 'kinh' in VIEC: im=image('kinh',2048,2048); bake(O['K'],'COMBINED',ALL,SPP or 72,im); save(im,'kinh_'+BUOI)
if 'dat' in VIEC:
    for u,n in (('nuong','gan'),('xa','xa')): im=image('dat '+n,2048 if u=='nuong' else 1024,2048 if u=='nuong' else 1024); bake(O['G'],'DIFFUSE',{'DIRECT','INDIRECT'},SPP or 96,im,margin=6,uv=u); save(im,f'dat_{n}_{BUOI}')
if 'dinh' in VIEC:
    q=np.load(OUT+'v_chia.npz'); P0=(P,lt,mi,sm,var,sh,ls); P,lt,mi,sm,var,sh=(q[k] for k in('p','lt','mi','sm','var','sh')); ls=np.r_[0,np.cumsum(lt)[:-1]]; l={'N':q['N']}; r,li=build('V thu',np.arange(len(lt)),None,.16); P,lt,mi,sm,var,sh,ls=P0; view(r,False); at=r.data.color_attributes.new(name='mau',type='FLOAT_COLOR',domain='CORNER'); r.data.color_attributes.active_color=at; r.data.color_attributes.render_color_index=0
    bake(r,'COMBINED',ALL,SPP or 144); x=np.empty(len(li)*4,np.float32); at.data.foreach_get('color',x); np.save(OUT+f'dinh_{BUOI}.npy',x.reshape(-1,4)[:,:3].astype(np.float16)); np.save(OUT+'dinh_li.npy',li)
if 'san' in VIEC:
    bpy.ops.mesh.primitive_plane_add(size=30,location=(0,0,.4515)); r=bpy.context.object; r.name='san thu'; view(r,False); m,n,out=new_mat('trắng'); p=n('BsdfDiffuse',{'Color':(1,1,1,1)}); n.link(p.outputs[0],out.inputs[0]); r.data.materials.append(m)
    im=image('san',2048,2048)
    if BUOI=='ngay': # chỉ nắng trực tiếp -> tỉ lệ nắng
        for q in s.world.node_tree.nodes:
            if q.type=='BACKGROUND': [s.world.node_tree.links.remove(z) for z in list(q.inputs[0].links)]; q.inputs[0].default_value=(0,0,0,1)
        bake(r,'DIFFUSE',{'DIRECT'},SPP or 64,im)
    else:
        for o in bpy.data.objects:
            if o.type=='LIGHT' and (o.name.startswith(('đèn pha','trăng'))): o.hide_render=True
        bake(r,'DIFFUSE',{'DIRECT','INDIRECT'},SPP or 120,im)
    save(im,'san_'+BUOI)
if 'maudat' in VIEC: im=image('mau G',2048,2048); bake(O['G'],'DIFFUSE',{'COLOR'},16,im,uv='nuong'); save(im,'mau_G')
if 'va' in VIEC:
    # nướng lại riêng vài mặt rồi dán vào ảnh cũ
    r,_=build('vá',VA,AT); k='A2'
    for n_,w_,flt,sp in ([('mau_'+k,4096,{'COLOR'},24)] if BUOI=='ngay' else [])+[(f'sang_{k}_{BUOI}',2048,{'DIRECT','INDIRECT'},96)]: im=image('vá',w_,w_); bake(r,'DIFFUSE',flt,sp,im); x=np.empty(w_*w_*4,np.float32); im.pixels.foreach_get(x); x=x.reshape(w_,w_,4)[:,:,:3]; old=np.load(OUT+n_+'.npy'); q=x.sum(2)>0; old[q]=x[q]; np.save(OUT+n_+'.npy',old); print('VÁ',n_,int(q.sum()))
if 'vung' in VIEC: im=image('mau G dem',2048,2048); bake(O['G'],'DIFFUSE',{'COLOR'},16,im,uv='nuong'); save(im,'mau_G_dem')
if 'gach' in VIEC:
    # viên gạch lặp được: tấm phẳng đặt xa mọi vật, đúng bội số chu kỳ
    for nm,S_ in (('Gạch vỉa hè',3.2),('Gạch Bát Tràng',4.0),('Gạch sân đình',4.0),('Gạch bông',3.0),('Nhựa đường',4.0),('Nền cỏ',4.0)):
        bpy.ops.mesh.primitive_plane_add(size=1,location=(0,0,0)); r=bpy.context.object; r.name='gach'; me=r.data; k=round(1200/S_)*S_; co=[(k+x*S_,k+y*S_,50.) for x,y in ((0,0),(1,0),(0,1),(1,1))]; me.vertices.foreach_set('co',np.array(co,np.float32).ravel()); me.update()
        for lp in me.loops: me.uv_layers.active.data[lp.index].uv=((co[lp.vertex_index][0]-k)/S_,(co[lp.vertex_index][1]-k)/S_)
        m=next(x for x in bpy.data.materials if x.name.split('.')[0]==nm).copy(); me.materials.clear(); me.materials.append(m); im=image('g',1024,1024); bake(r,'DIFFUSE',{'COLOR'},64,im,margin=0); save(im,'gach_%d_mau'%['Gạch vỉa hè','Gạch Bát Tràng','Gạch sân đình','Gạch bông','Nhựa đường','Nền cỏ'].index(nm))
        nt=m.node_tree; bp=next((q for q in nt.nodes if q.type=='BUMP'),None)
        if bp: e=nt.nodes.new('ShaderNodeEmission'); nt.links.new(bp.inputs['Height'].links[0].from_socket,e.inputs[0]); nt.links.new(e.outputs[0],next(q for q in nt.nodes if q.type=='OUTPUT_MATERIAL').inputs[0]); im=image('g',1024,1024); bake(r,'EMIT',set(),32,im,margin=0); save(im,'gach_%d_cao'%['Gạch vỉa hè','Gạch Bát Tràng','Gạch sân đình','Gạch bông','Nhựa đường','Nền cỏ'].index(nm))
        bpy.data.objects.remove(r)
if 'la' in VIEC:
    # từng cụm cây: thay bản sao bằng lưới thật, nướng màu từng lá, trả lại
    q=np.load(OUT+'la.npz'); ins=q['ins']; lp,llt,lmi,lvar,mw,src=q['p'],q['lt'],q['mi'],q['var'],q['mw'].reshape(-1,4,4),q['src']; lls=np.r_[0,np.cumsum(llt)[:-1]]; n=len(src); R=np.zeros((len(llt),3),np.float32)
    for o in bpy.data.objects:
        if o.type=='MESH' and isleaf(o.name): o.hide_render=True
    # tất cả lá thành từng khối ~350 nghìn mặt, khối nào nướng thì các khối khác vẫn đứng yên che nắng
    cnt=np.bincount(ins,minlength=n); cen=np.stack([mw[:,0,3],mw[:,1,3]],1); od=np.argsort(np.round((np.arctan2(cen[:,1],cen[:,0])+math.pi)*2)*1000+np.hypot(*cen.T),kind='stable'); grp=np.zeros(n,int); g=c=0
    for i in od:
        if c+cnt[i]>380000 and c: g+=1; c=0
        grp[i]=g; c+=cnt[i]
    data={}; obs=[]
    for m_ in bpy.data.meshes: data[m_.name]=m_
    for k in range(g+1):
        F=np.nonzero(grp[ins]==k)[0]; li=np.repeat(lls[F]-np.r_[0,np.cumsum(llt[F])[:-1]],llt[F])+np.arange(llt[F].sum()); p=lp[li]; me=bpy.data.meshes.new('lá thật %d'%k); me.vertices.add(len(li)); me.vertices.foreach_set('co',p.ravel()); me.loops.add(len(li)); me.loops.foreach_set('vertex_index',np.arange(len(li),dtype=np.int32)); me.polygons.add(len(F)); me.polygons.foreach_set('loop_start',np.r_[0,np.cumsum(llt[F])[:-1]].astype(np.int32)); um,ui=np.unique(lmi[F],return_inverse=True); [me.materials.append(bpy.data.materials[mat[m]]) for m in um]; me.polygons.foreach_set('material_index',ui.astype(np.int32)); at=me.attributes.new('var','FLOAT','FACE'); at.data.foreach_set('value',lvar[F])
        if 'dep' in q: at=me.attributes.new('dep','FLOAT','FACE'); at.data.foreach_set('value',q['dep'][F])
        me.polygons.foreach_set('use_smooth',np.ones(len(F),bool)); me.update(); me.normals_split_custom_set(q['cn'][li]) if 'cn' in q else None; o=bpy.data.objects.new(me.name,me); s.collection.objects.link(o); obs.append((o,F,li))
    print('LÁ khối',len(obs),flush=True)
    for o,F,li in obs:
        at=o.data.color_attributes.new(name='mau',type='BYTE_COLOR' if 0 else 'FLOAT_COLOR',domain='CORNER'); o.data.color_attributes.active_color=at; bake(o,'COMBINED',ALL,SPP or 24); x=np.empty(len(li)*4,np.float32); at.data.foreach_get('color',x); x=x.reshape(-1,4)[:,:3]; st=np.r_[0,np.cumsum(llt[F])[:-1]]; R[F]=np.add.reduceat(x,st)/llt[F][:,None]; o.data.color_attributes.remove(o.data.color_attributes['mau'])
    np.save(OUT+f'la_{BUOI}.npy',R.astype(np.float16))
print('NƯỚNG XONG',BUOI,VIEC)
