"""Bộ dựng hình cho bối cảnh "Sân phố, chiều muộn". Trục: x phải, y lên phía bắc (Unity z), z cao. Đơn vị mét."""
import bpy,bmesh,math,random
from mathutils import Vector,Matrix,noise
V=Vector; TAU=math.tau
import os; NHE=bool(os.environ.get('NHE')); XA=[0]   # NHE: bản nhẹ cho game; XA: đang dựng dãy nhà xa
def hexc(h,a=1): h=h.lstrip('#'); c=[int(h[i:i+2],16)/255 for i in (0,2,4)]; return tuple((x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4) for x in c)+(a,)
# ================= vật liệu
_M={}
class N:
    """viết node gọn: n('ShaderNodeX',in=...,prop=...)"""
    def __init__(s,nt): s.nt=nt; s.x=0
    def __call__(s,t,_i=None,**p):
        n=s.nt.nodes.new('ShaderNode'+t); s.x+=180; n.location=(s.x,0)
        for k,v in p.items(): setattr(n,k,v)
        for k,v in (_i or {}).items():
            sk=n.inputs[k]
            if isinstance(v,bpy.types.NodeSocket): s.nt.links.new(v,sk)
            else: sk.default_value=v
        return n
    def link(s,a,b): s.nt.links.new(a,b)
    def math(s,op,a,b=0,c=0,clamp=False): return s('Math',{0:a,1:b,2:c},operation=op,use_clamp=clamp).outputs[0]
    def ramp(s,f,stops,interp='LINEAR'):
        n=s('ValToRGB',{'Fac':f}); r=n.color_ramp; r.interpolation=interp
        while len(r.elements)<len(stops): r.elements.new(.5)
        for e,(p,c) in zip(r.elements,stops): e.position=p; e.color=c if len(c)==4 else (*c,1)
        return n.outputs[0]
    def mix(s,f,a,b,mode='MIX'):
        n=s.nt.nodes.new('ShaderNodeMix'); n.data_type='RGBA'; n.blend_type=mode; n.clamp_factor=True
        for k,v in ((0,f),(6,a),(7,b)):
            if isinstance(v,bpy.types.NodeSocket): s.nt.links.new(v,n.inputs[k])
            else: n.inputs[k].default_value=v if k==0 or len(v)==4 else (*v,1)
        return n.outputs[2]
def new_mat(name):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); n=N(nt); out=n('OutputMaterial'); return m,n,out
def shade(h,f):
    """sáng/tối một màu hex"""
    c=hexc(h); return tuple(min(1,x*f) for x in c[:3])+(1,)
def mat(key,color='#FFFFFF',rough=.75,kind='plain',metal=0,var=.12,grime=.35,emit=0,scale=1,**k):
    """vật liệu có lớp: sắc độ loang như cọ vẽ, bẩn ở khe, sờn ở cạnh; kind thêm hoa văn riêng"""
    id=(key,color,rough,kind,metal,emit,scale,tuple(sorted(k.items())))
    if id in _M: return _M[id]
    m,n,out=new_mat(key); base=hexc(color); geo=n('NewGeometry'); pos=geo.outputs['Position']; at=n('Attribute',attribute_name='var').outputs['Fac']
    big=n('TexNoise',{'Vector':pos,'Scale':.55*scale,'Detail':3,'Roughness':.55}).outputs['Fac']; small=n('TexNoise',{'Vector':pos,'Scale':5*scale,'Detail':4,'Roughness':.6}).outputs['Fac']
    hsv=n('HueSaturation',{'Color':base,'Hue':n.math('ADD',.5,n.math('MULTIPLY',n.math('SUBTRACT',big,.5),.06)),'Saturation':n.math('ADD',1,n.math('MULTIPLY',n.math('SUBTRACT',small,.5),.35)),'Value':n.math('ADD',1-var*.1,n.math('ADD',n.math('MULTIPLY',n.math('SUBTRACT',big,.5),var*2.2),n.math('MULTIPLY',n.math('SUBTRACT',at,.5),var*1.6)))}).outputs[0]; col=hsv; bump=None; rg=n.math('ADD',rough,n.math('MULTIPLY',n.math('SUBTRACT',small,.5),.25))
    sep=n('SeparateXYZ',{0:pos}); X,Y,Z=sep.outputs
    if kind=='plaster':
        # tường vôi: mảng loang lớn, vệt mưa chảy dọc, rêu chân tường
        st=n('TexNoise',{'Vector':n('CombineXYZ',{0:n.math('MULTIPLY',X,2.6),1:n.math('MULTIPLY',Y,2.6),2:n.math('MULTIPLY',Z,.16)}).outputs[0],'Scale':1,'Detail':5,'Roughness':.62}).outputs['Fac']
        col=n.mix(n.math('MULTIPLY',n.ramp(st,[(.50,(0,0,0)),(.74,(1,1,1))]),k.get('streak',.34)),col,shade(color,.46)); pa=n('TexNoise',{'Vector':pos,'Scale':1.15,'Detail':6,'Roughness':.58}).outputs['Fac']
        col=n.mix(n.math('MULTIPLY',n.ramp(pa,[(.58,(0,0,0)),(.62,(1,1,1))]),k.get('peel',.30)),col,hexc(k.get('under','#CDB99A'))); foot=n.math('MULTIPLY',n.ramp(n.math('ADD',n.math('MULTIPLY',Z,.55),n.math('MULTIPLY',n.math('SUBTRACT',small,.5),1.5)),[(.0,(1,1,1)),(.85,(0,0,0))]),.5); col=n.mix(foot,col,hexc('#5B5A3C')); bump=None if k.get('flat') else (n.math('ADD',n.math('MULTIPLY',small,.6),n.math('MULTIPLY',pa,.8)),.10)
    elif kind=='wood':
        g=n('TexNoise',{'Vector':n('CombineXYZ',{0:n.math('MULTIPLY',X,k.get('gx',9)),1:n.math('MULTIPLY',Y,k.get('gy',9)),2:n.math('MULTIPLY',Z,k.get('gz',.9))}).outputs[0],'Scale':1.5,'Detail':5,'Roughness':.6,'Distortion':.8}).outputs['Fac']; col=n.mix(n.ramp(g,[(.35,(0,0,0)),(.65,(1,1,1))]),n.mix(.5,col,shade(color,.35)),col); bump=(g,.22)
    elif kind=='metal_paint':
        r=n('TexNoise',{'Vector':pos,'Scale':7,'Detail':6,'Roughness':.7}).outputs['Fac']; col=n.mix(n.math('MULTIPLY',n.ramp(r,[(.60,(0,0,0)),(.67,(1,1,1))]),k.get('rust',.45)),col,hexc('#7A4426'))
    elif kind=='tile':
        col=n.mix(n.math('MULTIPLY',n.ramp(n('TexNoise',{'Vector':pos,'Scale':1.7,'Detail':6,'Roughness':.65}).outputs['Fac'],[(.50,(0,0,0)),(.68,(1,1,1))]),.55),col,hexc('#4B4A33')); bump=(small,.25)
    elif kind=='asphalt':
        v=n('TexVoronoi',{'Vector':pos,'Scale':46}).outputs['Distance']; col=n.mix(n.ramp(v,[(.1,(0,0,0)),(.5,(1,1,1))]),n.mix(.4,col,shade(color,1.5)),col); pa=n('TexNoise',{'Vector':pos,'Scale':.33,'Detail':5}).outputs['Fac']; col=n.mix(n.math('MULTIPLY',n.ramp(pa,[(.52,(0,0,0)),(.57,(1,1,1))]),.4),col,shade(color,.62)); bump=(v,.3)
    elif kind=='glass':
        p=n('BsdfPrincipled',{'Base Color':base,'Roughness':.08,'Metallic':.0,'Specular IOR Level':.9}); w=n('TexNoise',{'Vector':pos,'Scale':1.1}).outputs['Fac']; e=n('Emission',{'Color':hexc('#FFC27A'),'Strength':k.get('glow',0)}); a=n('AddShader'); n.link(p.outputs[0],a.inputs[0]); n.link(e.outputs[0],a.inputs[1]); n.link(a.outputs[0] if k.get('glow',0) else p.outputs[0],out.inputs[0]); _M[id]=m; return m
    elif kind=='leafy':
        pass
    if kind!='leafy':
        # bẩn trong khe và sờn trên cạnh (Cycles)
        pt=geo.outputs['Pointiness']; edge=n.ramp(pt,[(.515,(0,0,0)),(.60,(1,1,1))]); crev=n.ramp(pt,[(.40,(1,1,1)),(.49,(0,0,0))])
        if NHE: bv=n('Bevel',{'Radius':.028},samples=4); edge=n.ramp(n.math('SUBTRACT',1,n('VectorMath',{0:bv.outputs[0],1:geo.outputs['Normal']},operation='DOT_PRODUCT').outputs['Value']),[(.01,(0,0,0)),(.16,(1,1,1))]); crev=n.ramp(n('AmbientOcclusion',{'Distance':.07},samples=4,only_local=False).outputs['AO'],[(.35,(1,1,1)),(.8,(0,0,0))])
        col=n.mix(n.math('MULTIPLY',crev,grime),col,shade(color,.35)); col=n.mix(n.math('MULTIPLY',n.math('MULTIPLY',edge,n.ramp(small,[(.4,(0,0,0)),(.62,(1,1,1))])),k.get('wear',.5)),col,shade(color,1.75) if not k.get('wearc') else hexc(k['wearc']))
        ao=n('AmbientOcclusion',{'Distance':k.get('aod',.9)},samples=6,only_local=False).outputs['AO']; col=n.mix(n.math('MULTIPLY',n.ramp(ao,[(.15,(1,1,1)),(.75,(0,0,0))]),grime*1.25),col,shade(color,.30))
    p=n('BsdfPrincipled',{'Base Color':col,'Roughness':rg,'Metallic':metal})
    if bump:
        b=n('Bump',{'Height':bump[0],'Strength':bump[1],'Distance':.04}); n.link(b.outputs[0],p.inputs['Normal'])
    if emit: p.inputs['Emission Color'].default_value=base; p.inputs['Emission Strength'].default_value=emit
    n.link(p.outputs[0],out.inputs[0]); _M[id]=m; return m
# ================= lưới
class MB:
    def __init__(s,seed=1): s.v=[]; s.f=[]; s.m=[]; s.var=[]; s.sm=[]; s.uv=[]; s.shl=[]; s.nsh=0; s.mats=[]; s.r=random.Random(seed); s.T=Matrix.Identity(4); s.stack=[]
    def push(s,m): s.stack.append(s.T.copy()); s.T=s.T@m; return s
    def pop(s): s.T=s.stack.pop()
    def mi(s,m):
        if m not in s.mats: s.mats.append(m)
        return s.mats.index(m)
    def add(s,vs,fs,m,smooth=False,var=None,uv=None):
        s.uv+=uv if uv else [None]*len(fs); o=len(s.v); s.v+=[s.T@V(p) for p in vs]; i=s.mi(m); r=s.r.random() if var is None else var; s.f+=[[o+j for j in f] for f in fs]; s.m+=[i]*len(fs); s.var+=[r]*len(fs); s.nsh+=1; s.shl+=[s.nsh]*len(fs); s.sm+=[smooth]*len(fs)
    def box(s,c,d,m,rz=0,tp=1,var=None,ry=0,rx=0):
        """hộp tâm c, kích thước d; tp thu nhỏ mặt trên"""
        x,y,z=[q/2 for q in d]; P=[(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),(-x*tp,-y*tp,z),(x*tp,-y*tp,z),(x*tp,y*tp,z),(-x*tp,y*tp,z)]
        if rz or ry or rx: R=Matrix.Rotation(rz,3,'Z')@Matrix.Rotation(ry,3,'Y')@Matrix.Rotation(rx,3,'X'); P=[R@V(p) for p in P]
        s.add([V(p)+V(c) for p in P],[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],m,var=var)
    def prism(s,pts,d,m,axis='y',var=None,smooth=False):
        """đa giác 2D (x,z) kéo theo y từ 0 tới d; hoặc (x,y) kéo theo z"""
        n=len(pts); A=[(p[0],0,p[1]) if axis=='y' else (p[0],p[1],0) if axis=='z' else (0,p[0],p[1]) for p in pts]; B=[(p[0],d,p[1]) if axis=='y' else (p[0],p[1],d) if axis=='z' else (d,p[0],p[1]) for p in pts]
        ar=sum(pts[i][0]*pts[(i+1)%n][1]-pts[(i+1)%n][0]*pts[i][1] for i in range(n)); rev=(ar>0)==(axis=='y'); F=[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]; F=[f[::-1] for f in F] if rev else F; cap=[list(range(n))[::-1],list(range(n,2*n))]; cap=[c[::-1] for c in cap] if rev else cap
        s.add(A+B,F,m,smooth,var); s.add(A+B,cap,m,False,s.var[-1])
    def cyl(s,a,b,r0,r1=None,n=10,m=None,cap=True,var=None,smooth=True):
        a,b=V(a),V(b); r1=r0 if r1 is None else r1; d=(b-a).normalized(); u=d.orthogonal().normalized(); w=d.cross(u); R=[u*math.cos(TAU*i/n)+w*math.sin(TAU*i/n) for i in range(n)]; P=[a+q*r0 for q in R]+[b+q*r1 for q in R]
        L=(b-a).length; c=TAU*max(r0,r1)/n; s.add(P,[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],m,smooth,var,[((i*c,0),((i+1)*c,0),((i+1)*c,L),(i*c,L)) for i in range(n)]); vv=s.var[-1]
        if cap: s.add(P,[list(range(n))[::-1],list(range(n,2*n))],m,False,vv)
    def lathe(s,prof,c,m,n=14,smooth=True,var=None,axis='z'):
        """biên dạng [(r,z)] xoay quanh trục đứng qua c"""
        P=[];F=[]
        for r,z in prof:
            for i in range(n): a=TAU*i/n; q=(r*math.cos(a),r*math.sin(a),z); P.append(V(c)+V(q if axis=='z' else (q[2],q[0],q[1]) if axis=='x' else (q[0],q[2],q[1])))
        for j in range(len(prof)-1):
            for i in range(n): k=(i+1)%n; F.append((j*n+i,j*n+k,(j+1)*n+k,(j+1)*n+i) if axis!='y' else ((j+1)*n+i,(j+1)*n+k,j*n+k,j*n+i))
        c=TAU*max(abs(r) for r,z in prof)/n; Z=[0.]
        for j in range(len(prof)-1): Z.append(Z[-1]+math.hypot(prof[j+1][0]-prof[j][0],prof[j+1][1]-prof[j][1]))
        UV=[]
        for j in range(len(prof)-1):
            for i in range(n): q=((i*c,Z[j]),((i+1)*c,Z[j]),((i+1)*c,Z[j+1]),(i*c,Z[j+1])); UV.append(q if axis!='y' else (q[3],q[2],q[1],q[0]))
        s.add(P,F,m,smooth,var,UV)
    def tube(s,path,r,m,n=6,var=None,cap=True):
        """ống theo đường; r số hoặc danh sách"""
        path=[V(p) for p in path]; N_=len(path); P=[];F=[]; up=None
        for i,p in enumerate(path):
            d=(path[min(i+1,N_-1)]-path[max(i-1,0)]); d=d.normalized() if d.length>1e-6 else V((0,0,1)); u=(up-d*up.dot(d)) if up else d.orthogonal(); u=u.normalized() if u.length>1e-5 else d.orthogonal().normalized(); up=u; w=d.cross(u); rr=r[i] if isinstance(r,(list,tuple)) else r
            P+=[p+(u*math.cos(TAU*k/n)+w*math.sin(TAU*k/n))*rr for k in range(n)]
        for i in range(N_-1):
            for k in range(n): q=(k+1)%n; F.append((i*n+k,i*n+q,(i+1)*n+q,(i+1)*n+k))
        c=TAU*(max(r) if isinstance(r,(list,tuple)) else r)/n; Z=[0.]
        for i in range(N_-1): Z.append(Z[-1]+(path[i+1]-path[i]).length)
        s.add(P,F,m,True,var,[((k*c,Z[i]),((k+1)*c,Z[i]),((k+1)*c,Z[i+1]),(k*c,Z[i+1])) for i in range(N_-1) for k in range(n)]); vv=s.var[-1]
        if cap: s.add(P,[list(range(n))[::-1],[(N_-1)*n+k for k in range(n)]],m,False,vv)
    def grid(s,fn,nu,nv,m,smooth=True,var=None,flip=False):
        """mặt tham số fn(u,v)->điểm"""
        P=[fn(i/nu,j/nv) for j in range(nv+1) for i in range(nu+1)]; w=nu+1; F=[(j*w+i,j*w+i+1,(j+1)*w+i+1,(j+1)*w+i) for j in range(nv) for i in range(nu)]; Lu=[0.]; Lv=[0.]; A=[V(p) for p in P]; jm=nv//2; im=nu//2
        for i in range(nu): Lu.append(Lu[-1]+(A[jm*w+i+1]-A[jm*w+i]).length)
        for j in range(nv): Lv.append(Lv[-1]+(A[(j+1)*w+im]-A[j*w+im]).length)
        UV=[((Lu[i],Lv[j]),(Lu[i+1],Lv[j]),(Lu[i+1],Lv[j+1]),(Lu[i],Lv[j+1])) for j in range(nv) for i in range(nu)]; s.add(P,[f[::-1] for f in F] if flip else F,m,smooth,var,[q[::-1] for q in UV] if flip else UV)
    def build(s,name,col=None,bevel=0,seg=2,angle=35,loc=(0,0,0),rz=0,scale=1,weighted=True):
        me=bpy.data.meshes.new(name); me.from_pydata(s.v,[],s.f); me.validate(clean_customdata=False)
        for m in s.mats: me.materials.append(m)
        if len(me.polygons)==len(s.m): me.polygons.foreach_set('material_index',s.m); me.polygons.foreach_set('use_smooth',s.sm); at=me.attributes.new('var','FLOAT','FACE'); at.data.foreach_set('value',s.var)
        if len(me.polygons)==len(s.uv) and NHE: ul=me.uv_layers.new(name='met'); ul.data.foreach_set('uv',[x for f,q in zip(s.f,s.uv) for p in (q or ((-1e6,-1e6),)*len(f)) for x in p]); sh=me.attributes.new('manh','INT','FACE'); sh.data.foreach_set('value',s.shl)
        o=bpy.data.objects.new(name,me); (col or bpy.context.scene.collection).objects.link(o); o.location=loc; o.rotation_euler=(0,0,rz); o.scale=(scale,)*3
        if bevel:
            b=o.modifiers.new('b','BEVEL'); b.width=bevel; b.segments=seg; b.limit_method='ANGLE'; b.angle_limit=math.radians(angle); b.harden_normals=False; b.use_clamp_overlap=True
            if weighted: w=o.modifiers.new('w','WEIGHTED_NORMAL'); w.keep_sharp=True; w.weight=60; me.polygons.foreach_set('use_smooth',[True]*len(me.polygons))
        return o
def R(a,ax='Z'): return Matrix.Rotation(a,4,ax)
def T(*p): return Matrix.Translation(V(p))
def coll(name,parent=None,hide=False):
    c=bpy.data.collections.get(name) or bpy.data.collections.new(name); p=parent or bpy.context.scene.collection
    if c.name not in [x.name for x in p.children] and not hide and not c.users: p.children.link(c)
    return c
def inst(src,loc,rz=0,s=1,col=None,name=None,rx=0,ry=0):
    """bản sao dùng chung lưới"""
    if isinstance(src,bpy.types.Collection): o=bpy.data.objects.new(name or src.name,None); o.instance_type='COLLECTION'; o.instance_collection=src; o.empty_display_size=.2
    else: o=src.copy(); o.name=name or src.name
    o.location=loc; o.rotation_euler=(rx,ry,rz); o.scale=(s,)*3 if isinstance(s,(int,float)) else s; (col or bpy.context.scene.collection).objects.link(o); return o
def tris(objs):
    dg=bpy.context.evaluated_depsgraph_get(); n=0
    for o in objs:
        if o.type=='MESH': e=o.evaluated_get(dg); me=e.to_mesh(); n+=sum(len(p.vertices)-2 for p in me.polygons); e.to_mesh_clear()
    return n

# ================= NHẸ CHO GAME: biến môi trường NHE=1 dựng cùng khu phố với ít tam giác hơn (không đổi hình dáng, vị trí, vật liệu)
import os
if os.environ.get('NHE'):
    def _dp(P,tol):
        """bỏ điểm thẳng hàng trên một đường gãy, giữ hai đầu"""
        if len(P)<3: return list(range(len(P)))
        keep={0,len(P)-1}; st=[(0,len(P)-1)]
        while st:
            a,b=st.pop()
            if b-a<2: continue
            A,B=V(P[a]),V(P[b]); d=B-A; L=d.length; best,k=-1,a
            for i in range(a+1,b):
                q=V(P[i])-A; h=q.length if L<1e-9 else (q-d*max(0,min(1,q.dot(d)/(L*L)))).length
                if h>best: best,k=h,i
            if best>tol: keep.add(k); st+=[(a,k),(k,b)]
        return sorted(keep)
    _cyl,_lathe,_tube,_build=MB.cyl,MB.lathe,MB.tube,MB.build
    def _n(n,r): return max(3,int(min(n,12)*.6)) if XA[0] else 3 if r<.016 else min(n,4) if r<.035 else min(n,5) if r<.07 else min(n,7) if r<.16 else min(n,9) if r<.4 else min(n,12) if r<1 else min(n,40)
    def cyl(s,a,b,r0,r1=None,n=10,m=None,cap=True,var=None,smooth=True):
        r=max(r0,r0 if r1 is None else r1)
        if XA[0] and r<.05: s.r.random() if var is None else 0; return
        _cyl(s,a,b,r0,r1,_n(n,r),m,cap and r>.02,var,smooth)
    def lathe(s,prof,c,m,n=14,smooth=True,var=None,axis='z'):
        R_=max(abs(r) for r,z in prof); q=[(r,z,0) for r,z in prof]; k=_dp(q,min(max(.004,R_*.05),.012)); rg=min(abs(r) for r,z in prof)>.5*R_ and R_>.15 and not XA[0]; _lathe(s,[prof[i] for i in k],c,m,min(n,18 if R_<.5 else 48) if rg else max(5,_n(n,R_)),smooth,var,axis)
    def tube(s,path,r,m,n=6,var=None,cap=True):
        path=[V(p) for p in path]; R_=max(r) if isinstance(r,(list,tuple)) else r; k=_dp(path,max(.004,R_*.35) if (path[0]-path[-1]).length>.01 else max(.003,R_*.12))
        if XA[0] and R_<.05: s.r.random() if var is None else 0; return
        _tube(s,[path[i] for i in k],[r[i] for i in k] if isinstance(r,(list,tuple)) else r,m,_n(n,R_),var,cap and R_>.03)
    def build(s,name,col=None,bevel=0,seg=2,angle=35,loc=(0,0,0),rz=0,scale=1,weighted=True): o=_build(s,name,col,0,1,angle,loc,rz,scale,weighted); o['vat']=bevel; return o
    MB.cyl,MB.lathe,MB.tube,MB.build=cyl,lathe,tube,build
