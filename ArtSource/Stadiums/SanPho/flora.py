"""Cây cối: mỗi loài có dáng riêng. Lá là mảnh cong nhỏ gom thành chùm, pháp tuyến hướng ra ngoài tán để khối cây mềm như vẽ."""
from kit import *
import numpy as np
def leaf_mat(name,c0,c1,tip=None,rough=.55,trans=.45,hue=.05):
    id=('lá',name)
    from kit import _M
    if id in _M: return _M[id]
    m,n,out=new_mat('Lá '+name); dep=n('Attribute',attribute_name='dep').outputs['Fac']; var=n('Attribute',attribute_name='var').outputs['Fac']; oi=n('ObjectInfo'); rnd=oi.outputs['Random']; pos=n('NewGeometry').outputs['Position']
    big=n('TexNoise',{'Vector':pos,'Scale':.35,'Detail':2}).outputs['Fac']; col=n.mix(n.ramp(n.math('ADD',n.math('MULTIPLY',dep,.75),n.math('MULTIPLY',var,.35)),[(.18,(0,0,0)),(.92,(1,1,1))]),hexc(c0),hexc(c1))
    if tip: col=n.mix(n.math('MULTIPLY',n.ramp(var,[(.88,(0,0,0)),(.94,(1,1,1))]),.8),col,hexc(tip))
    col=n('HueSaturation',{'Color':col,'Hue':n.math('ADD',.5,n.math('MULTIPLY',n.math('SUBTRACT',n.math('ADD',n.math('MULTIPLY',rnd,.5),n.math('MULTIPLY',big,.5)),.5),hue)),'Saturation':1.0,'Value':n.math('ADD',.80,n.math('MULTIPLY',big,.42))}).outputs[0]
    p=n('BsdfPrincipled',{'Base Color':col,'Roughness':rough,'Specular IOR Level':.35}); t=n('BsdfTranslucent',{'Color':n.mix(.55,col,hexc('#D8E06A') if trans>.2 else col)}); x=n('MixShader',{0:trans}); n.link(p.outputs[0],x.inputs[1]); n.link(t.outputs[0],x.inputs[2]); n.link(x.outputs[0],out.inputs[0]); _M[id]=m; return m
BARK=lambda c='#6B5A48':mat('Vỏ cây '+c,c,.92,'wood',gx=5,gy=5,gz=1.3,grime=.5,var=.3)
class Leaves:
    """gom lá thành một lưới có pháp tuyến chùm"""
    def __init__(s,seed=1): s.v=[];s.f=[];s.n=[];s.mi=[];s.var=[];s.dep=[];s.mats=[];s.r=random.Random(seed)
    def leaf(s,p,d,up,L,W,m,no=None,dep=1,bend=.25,seg=2,shape='oval',fold=.0,var=None):
        """lá từ gốc p theo hướng d; up là mặt trên; no pháp tuyến ép"""
        seg=max(2,seg); d=V(d).normalized(); x=d.cross(V(up)); x=x.normalized() if x.length>1e-4 else d.orthogonal().normalized(); u=x.cross(d).normalized(); o=len(s.v); pr={'oval':(.15,1,.0),'round':(.42,1,.30),'long':(.5,.8,.05),'strap':(.8,1,.25),'strip':(.97,1,.72)}[shape]; K=seg+1
        for i in range(K):
            t=i/seg; w=W*.5*((pr[0]+(pr[1]-pr[0])*math.sin(math.pi*min(1,t*1.25))) if t<.75 else pr[1]*(1-(t-.75)/.25)+pr[2]*(t-.75)/.25); q=V(p)+d*(L*t)-u*(bend*L*t*t)
            s.v+= [q-x*w+u*(fold*w),q+x*w+u*(fold*w)]; nn=(no or u); s.n+=[nn,nn]
        if s.mats.count(m)==0: s.mats.append(m)
        k=s.mats.index(m); r=s.r.random() if var is None else var
        for i in range(seg): s.f.append((o+2*i,o+2*i+1,o+2*i+3,o+2*i+2)); s.mi.append(k); s.var.append(r); s.dep.append(dep)
    def build(s,name,col=None):
        me=bpy.data.meshes.new(name); me.from_pydata(s.v,[],s.f); [me.materials.append(m) for m in s.mats]; me.polygons.foreach_set('material_index',s.mi); me.polygons.foreach_set('use_smooth',[True]*len(s.f)); a=me.attributes.new('var','FLOAT','FACE'); a.data.foreach_set('value',s.var); a=me.attributes.new('dep','FLOAT','FACE'); a.data.foreach_set('value',s.dep); me.normals_split_custom_set_from_vertices([tuple(V(n).normalized()) for n in s.n]); o=bpy.data.objects.new(name,me); (col or bpy.context.scene.collection).objects.link(o); return o
def rs(r): a=r.random()*TAU; z=r.random()*2-1; q=math.sqrt(1-z*z); return V((q*math.cos(a),q*math.sin(a),z))
def clump(name,m,n,Rr,L,W,seed,flat=.75,shape='oval',m2=None,f2=0,droop=.25,col=None,top=False,seg=2):
    """một chùm lá bán kính Rr"""
    l=Leaves(seed); r=l.r
    for i in range(n):
        d=rs(r); d.z=d.z*flat+(.25 if top else 0); rad=Rr*(.45+.55*r.random()**.5); p=V((d.x*rad,d.y*rad,d.z*rad)); out_=(p.normalized()*.8+V((0,0,.55))).normalized(); dr=(p.normalized()*.8+rs(r)*.7+V((0,0,-droop))).normalized(); dep=min(1,max(0,(rad/Rr-.45)/.55)*.7+max(0,d.z)*.45); k=.7+.6*r.random()
        l.leaf(p,dr,(out_+rs(r)*.35),L*k,W*k,m2 if m2 and r.random()<f2 else m,(out_+rs(r)*.28).normalized(),dep,.3,seg,shape,.15)
    return l.build(name,col)
def limb(mb,p,d,L,r0,r1,m,rr,wob=.22,seg=7,up=.1,n=8):
    """cành cong; trả về danh sách điểm"""
    P=[V(p)]; d=V(d).normalized(); st=L/seg
    for i in range(seg): d=(d+rs(rr)*wob*.5+V((0,0,up))*.25).normalized(); P.append(P[-1]+d*st)
    mb.tube(P,[r0+(r1-r0)*(i/seg)**.8 for i in range(seg+1)],m,n); return P,d
class Tree:
    def __init__(s,name): s.c=bpy.data.collections.new(name); s.name=name
    def add(s,src,p,rz=0,sc=1,rx=0,ry=0): return inst(src,p,rz,sc,s.c,rx=rx,ry=ry)
LIB={}
def lib():
    """dựng mọi loài một lần, trả về dict tên -> collection/đối tượng nguồn"""
    if LIB: return LIB
    H=bpy.data.collections.new('Kho lá'); r=random.Random(7)
    # ---- đa: thân bện, rễ phụ buông, tán rộng
    g=leaf_mat('đa','#16301A','#5C8A35','#9AA63E',.35,.30); cl=[clump(f'chùm đa {i}',g,230,1.25,.27,.14,20+i,.62,'round',col=H,seg=5) for i in range(4)]
    t=Tree('Cây đa'); b=MB(3); bk=BARK('#7A6A58'); rr=random.Random(5)
    for i in range(13):
        a=TAU*i/13+rr.random()*.3; R0=1.5+.8*rr.random(); P=[V((math.cos(a)*R0*(1+.3*rr.random()),math.sin(a)*R0,-.15)),V((math.cos(a)*R0*.62,math.sin(a)*R0*.62,.45)),V((math.cos(a+.35)*.72,math.sin(a+.35)*.72,1.6)),V((math.cos(a+.8)*.62,math.sin(a+.8)*.62,2.9)),V((math.cos(a+1.1)*.78,math.sin(a+1.1)*.78,4.1)),V((math.cos(a+1.2)*1.2,math.sin(a+1.2)*1.2,5.0))]
        Q=[]; [Q.append(P[k].lerp(P[k+1],j/4)) for k in range(5) for j in range(4)]; Q.append(P[-1]); b.tube(Q,[.16+.16*(1-i2/20)**2+.12*rr.random()*0 for i2 in range(21)],bk,8)
    tips=[]
    for i in range(9):
        a=TAU*i/9+.2*rr.random(); P,d=limb(b,(math.cos(a)*.30,math.sin(a)*.30,3.9),(math.cos(a),math.sin(a),.42+.35*rr.random()),5.7+2.4*rr.random(),.40,.12,bk,rr,.35,8,.02,9); tips.append(P)
        for j in range(3): q=P[3+j*2]; P2,_=limb(b,q,(math.cos(a+(j-1)*.9),math.sin(a+(j-1)*.9),.5),2.2+rr.random(),.12,.05,bk,rr,.5,5,.08,6); tips.append(P2)
        for j in range(5):
            q=P[int(1+rr.random()*1.6)] if j<2 else P[2+int(rr.random()*6)]; L=q.z if j<2 else max(.5,q.z-(3.2+1.6*rr.random())); b.tube([q+V((.06*math.sin(k*1.7+i),.06*math.cos(k*1.3+j),-L*k/6)) for k in range(7)],[.045 if j<2 else .016]*6+[.07 if j<2 else .008],bk,5)
    b.lathe([(0,2.4),(.55,2.7),(.82,3.4),(.95,4.1),(.86,4.8),(.52,5.35),(0,5.6)],(0,0,0),bk,16)
    t.c.objects.link(b.build('thân đa',H)); 
    for P in tips:
        for k in range(len(P)//2,len(P)): 
            for _ in range(2 if len(P)>6 else 1): q=P[k]+rs(rr)*.9+V((0,0,.5)); t.add(cl[int(rr.random()*4)],q,rr.random()*6,.85+.6*rr.random())
    for i in range(58): a=rr.random()*TAU; q=math.sqrt(rr.random())*5.6; t.add(cl[i%4],(math.cos(a)*q,math.sin(a)*q,8.25-q*q*.045+rr.random()*.35),rr.random()*6,1.0+.6*rr.random())
    LIB['đa']=t.c
    # ---- phượng: tán dù thoáng, hoa đỏ trên lưng tán
    g=leaf_mat('phượng','#3A5A22','#8DB24A',None,.6,.55); fl=leaf_mat('hoa phượng','#A82A10','#F0512A','#F7883A',.5,.35,.03); lf=[clump(f'chùm phượng {i}',g,210,1.15,.20,.055,40+i,.34,'long',col=H) for i in range(3)]; ff=[clump(f'hoa phượng {i}',fl,120,.85,.17,.13,60+i,.32,'round',col=H,top=True,seg=3) for i in range(3)]
    for v in range(2):
        t=Tree(f'Cây phượng {v+1}'); b=MB(8+v); bk=BARK('#8B7B67'); rr=random.Random(31+v); P,_=limb(b,(0,0,-.1),(.18,.08*(1-2*v),1),2.5,.34,.24,bk,rr,.22,6,.2,9); tp=[]
        for i in range(7): a=TAU*i/7+.4*rr.random(); Q,_=limb(b,P[-1]-V((0,0,.25*(i%2))),(math.cos(a),math.sin(a),.95),3.3+rr.random(),.17,.07,bk,rr,.30,7,-.10,7); tp.append(Q); [tp.append(limb(b,Q[3+j],(math.cos(a+(.8-1.6*j)),math.sin(a+(.8-1.6*j)),.55),2.0,.07,.03,bk,rr,.4,5,-.06,5)[0]) for j in range(2)]
        for j in range(5): a=TAU*j/5; b.tube([V((math.cos(a)*q,math.sin(a)*q,h)) for q,h in ((1.0,-.1),(.6,.1),(.36,.5),(.28,1.0))],[.05,.10,.13,.10],bk,6)
        t.c.objects.link(b.build('thân phượng',H)); top=P[-1].z+3.1
        for i in range(62): a=rr.random()*TAU; q=math.sqrt(rr.random())*5.0; z=top-q*q*.075+.35*rr.random(); p=(P[-1].x+math.cos(a)*q,P[-1].y+math.sin(a)*q,z); t.add(lf[i%3],p,rr.random()*6,.9+.45*rr.random()); (rr.random()<.72) and t.add(ff[i%3],(p[0],p[1],z+.34),rr.random()*6,.8+.5*rr.random())
        LIB[f'phượng{v+1}']=t.c
    # ---- bàng: tán xếp tầng ngang, vài lá đỏ
    g=leaf_mat('bàng','#2B5226','#86AE3F','#C5512A',.45,.42); cl=[clump(f'chùm bàng {i}',g,105,.95,.37,.20,80+i,.26,'round',col=H,seg=4) for i in range(3)]
    for v in range(3):
        t=Tree(f'Cây bàng {v+1}'); b=MB(18+v); bk=BARK('#6A5848'); rr=random.Random(51+v*3); H_=6.4+v*.8; P,_=limb(b,(0,0,-.1),(.05*(v-1),.04,1),H_,.24,.07,bk,rr,.10,9,.5,9)
        for k,(z,R_) in enumerate(((2.9,3.1),(4.4,2.6),(5.7,1.9),(6.8,1.1))[:3+(v>0)]):
            q=min(P,key=lambda w:abs(w.z-z)); n=7-k
            for i in range(n):
                a=TAU*i/n+k*.5+.3*rr.random(); Q,_=limb(b,q,(math.cos(a),math.sin(a),.16),R_*(.85+.3*rr.random()),.07,.025,bk,rr,.22,5,.0,5)
                for j in (2,3,5): t.add(cl[(i+j)%3],Q[j]+V((0,0,.16+.1*rr.random())),rr.random()*6,.75+.4*rr.random())
        t.c.objects.link(b.build('thân bàng',H)); LIB[f'bàng{v+1}']=t.c
    # ---- tán tròn dày (sấu/long não) cho hàng cây xa
    g=leaf_mat('sấu','#1E3D1C','#6F9A3A','#A7B24A',.5,.38); cl=[clump(f'chùm sấu {i}',g,170,1.05,.22,.10,95+i,.8,'oval',col=H) for i in range(3)]
    for v in range(2):
        t=Tree(f'Cây sấu {v+1}'); b=MB(28+v); bk=BARK('#5E5144'); rr=random.Random(71+v*5); P,_=limb(b,(0,0,-.1),(.06,.03,1),3.4,.30,.22,bk,rr,.12,6,.4,9)
        for i in range(7):
            a=TAU*i/7+.3*rr.random(); Q,_=limb(b,P[-1],(math.cos(a),math.sin(a),1.3+rr.random()),3.4+rr.random(),.14,.05,bk,rr,.3,6,.06,6)
            for j in (2,3,4,5,6): t.add(cl[(i+j)%3],Q[j]+rs(rr)*.6,rr.random()*6,.95+.5*rr.random())
        for i in range(12): t.add(cl[i%3],V((0,0,6.9))+V((rs(rr).x*1.8,rs(rr).y*1.8,rr.random()*1.1)),rr.random()*6,1+.4*rr.random())
        t.c.objects.link(b.build('thân sấu',H)); LIB[f'sấu{v+1}']=t.c
    # ---- cau và dừa
    g=leaf_mat('cau','#24481F','#8FB146','#C9B84C',.4,.40)
    def frond(l,p,a,el,L,n,w,m,arch=1.1):
        d=V((math.cos(a),math.sin(a),0)); pts=[]
        for i in range(n+1): t=i/n; pts.append(V(p)+d*(L*(t*.92))+V((0,0,el*L*t-arch*L*t*t*.72)))
        for i in range(1,n+1):
            q=pts[i]; tg=(pts[i]-pts[i-1]).normalized(); s_=tg.cross(V((0,0,1))).normalized(); t=i/n; ll=w*math.sin(math.pi*min(1,.18+t*.86))
            for sg in (-1,1): l.leaf(q,(s_*sg+tg*.75+V((0,0,-.12))),V((0,0,1)),ll,.075+.02*l.r.random(),m,(V((0,0,1))+s_*sg*.4).normalized(),.45+.5*t,.45,2,'long')
        return pts
    for v,(Ht,lean,nf,LL,nm) in enumerate(((8.2,.02,10,2.3,'cau1'),(6.6,.05,9,2.1,'cau2'),(9.4,.22,16,3.6,'dừa'))):
        t=Tree('Cây '+nm); b=MB(40+v); l=Leaves(44+v); rr=l.r; P=[V((lean*Ht*(i/12)**1.6*1.0,0,Ht*i/12)) for i in range(13)]; bk=BARK('#9A8D78' if v<2 else '#8A7760'); R0=.11 if v<2 else .19
        for i in range(12): b.cyl(P[i],P[i+1],R0*(1.25 if i==0 else 1.0)*(1-.02*i)*1.05,R0*(1-.02*i)*.94,9,bk)
        if v<2: b.cyl(P[-1],P[-1]+V((0,0,.95)),.115,.07,9,mat('Bẹ cau','#7E9E4A',.5,var=.2)); tp=P[-1]+V((0,0,.9)); [b.lathe([(0,.06),(.035,.03),(.04,0),(.03,-.05),(0,-.06)],P[-1]+V((math.cos(i*1.3)*.2,math.sin(i*1.3)*.2,-.06-.05*(i%4))),mat('Quả cau','#D98A2E',.5),6) for i in range(16)]
        else: tp=P[-1]; [b.lathe([(0,.14),(.11,.09),(.14,0),(.10,-.11),(0,-.15)],tp+V((math.cos(i*1.05)*.26,math.sin(i*1.05)*.26,-.22)),mat('Quả dừa','#7F8F3E',.6,var=.3),8) for i in range(6)]
        for i in range(nf): a=TAU*i/nf+.2*rr.random(); pts=frond(l,tp,a,.95-.75*((i*7)%nf)/nf,LL*(.85+.3*rr.random()),26 if v<2 else 36,.70 if v<2 else .95,g,1.25); b.tube(pts,[.022*(1-k/len(pts))+.006 for k in range(len(pts))],mat('Gân lá','#8A9A48',.6),4)
        t.c.objects.link(b.build('thân '+nm,H)); t.c.objects.link(l.build('lá '+nm,H)); LIB[nm]=t.c
    # ---- chuối
    g=leaf_mat('chuối','#3F6E25','#A9C44E','#C9A94A',.35,.50); t=Tree('Bụi chuối'); b=MB(55); l=Leaves(56); rr=l.r; st=mat('Bẹ chuối','#8E9A58',.6,var=.3)
    for k,(x,y,h) in enumerate(((0,0,2.5),(.8,.5,1.8),(-.7,.45,2.1),(.2,-.75,1.3))):
        b.tube([(x,y,0),(x+.04,y,h*.5),(x+.02,y+.03,h)],[.16,.13,.08],st,9); n=7 if h>1.5 else 5
        for i in range(n):
            a=TAU*i/n+k+.3*rr.random(); L=1.6+.5*rr.random()*(h>1.5)+(.2 if h>2 else 0); el=.95-.18*(i%4); d=V((math.cos(a),math.sin(a),0)); pts=[V((x,y,h))+d*L*q*.9+V((0,0,el*L*q-1.15*L*q*q*.6)) for q in [j/12 for j in range(13)]]; b.tube(pts,[.03*(1-j/13)+.006 for j in range(13)],st,5)
            for j in range(12):
                tg=(pts[j+1]-pts[j]).normalized(); s_=tg.cross(V((0,0,1))).normalized(); w=.46*math.sin(math.pi*min(1,.16+.84*(j+.5)/12)**.8)+.06; tear=1 if rr.random()<.90 else .62
                for sg in (-1,1): l.leaf(pts[j]+tg*.02,(s_*sg+tg*.35+V((0,0,.10))),V((0,0,1)),w*tear,L/12*1.34,g,(V((0,0,1))+s_*sg*.5).normalized(),.5+.4*rr.random(),.35,2,'strip')
    t.c.objects.link(b.build('thân chuối',H)); t.c.objects.link(l.build('lá chuối',H)); LIB['chuối']=t.c
    # ---- tre
    g=leaf_mat('tre','#4A6E2C','#B4C95C','#D8C860',.5,.50); t=Tree('Bụi tre'); b=MB(65); rr=random.Random(66); cm=[mat('Thân tre '+c,c,.45,var=.25,grime=.3) for c in ('#8FA24A','#A9A552','#6F8B3E')]; sp=[clump(f'chùm tre {i}',g,70,.62,.24,.04,100+i,.55,'long',col=H,droop=.8) for i in range(3)]
    for i in range(26):
        a=rr.random()*TAU; q=.9*math.sqrt(rr.random()); x,y=math.cos(a)*q,math.sin(a)*q; Ht=6+3*rr.random(); cur=.9+1.5*rr.random(); P=[V((x+math.cos(a)*cur*(k/14)**2.2*1.5,y+math.sin(a)*cur*(k/14)**2.2*1.5,Ht*k/14*(1-.06*(k/14)**3*2))) for k in range(15)]; m=cm[i%3]
        for k in range(14): b.cyl(P[k],P[k+1],.048*(1-k/17),.044*(1-k/17),6,m,cap=False); b.cyl(P[k]-V((0,0,.012)),P[k]+V((0,0,.012)),.056*(1-k/17),n=6,m=m,cap=False) if k and not NHE else None
        for k in range(6,15): (rr.random()<.85) and t.add(sp[k%3],P[k]+rs(rr)*.35,rr.random()*6,.9+.7*rr.random())
    t.c.objects.link(b.build('thân tre',H)); LIB['tre']=t.c
    # ---- sứ (đại)
    g=leaf_mat('sứ','#2F5A2B','#83AB49',None,.35,.35); fw=leaf_mat('hoa sứ','#EAD9A0','#FFF8E6','#F6D35A',.5,.3,.02); t=Tree('Cây sứ'); b=MB(75); l=Leaves(76); rr=l.r; bk=BARK('#A39A8A')
    def fork(p,d,L,r_,k):
        q=V(p)+V(d)*L; b.tube([p,V(p).lerp(q,.5)+rs(rr)*.05,q],[r_,r_*.85,r_*.8],bk,7)
        if k==0:
            for i in range(9): a=TAU*i/9; l.leaf(q,(math.cos(a),math.sin(a),.45+.3*rr.random()),(0,0,1),.36,.12,g,(V((math.cos(a)*.4,math.sin(a)*.4,1))).normalized(),.6+.4*rr.random(),.5,2,'oval')
            if rr.random()<.7: [l.leaf(q+V((math.cos(j*2.4)*.09,math.sin(j*2.4)*.09,.10+.02*j)),(math.cos(j*1.26),math.sin(j*1.26),.5),(0,0,1),.10,.085,fw,(0,0,1),1,.2,2,'round') for j in range(12)]
            return
        for i in range(2+(rr.random()<.45)): a=rr.random()*TAU; nd=(V(d)*.75+V((math.cos(a),math.sin(a),.25))*.75).normalized(); fork(q,nd,L*.82,r_*.74,k-1)
    fork(V((0,0,-.05)),V((.1,0,1)).normalized(),1.05,.15,4); t.c.objects.link(b.build('thân sứ',H)); t.c.objects.link(l.build('lá sứ',H)); LIB['sứ']=t.c
    # ---- hoa giấy, cây chậu, dây rủ
    for nm,c0,c1 in (('giay1','#8E1F5C','#E2569B'),('giay2','#B0361C','#F08A4A'),('giay3','#C9B7A0','#FFF3E4')):
        g=leaf_mat('lá giấy','#2E5526','#7FA345',None,.5,.4); f=leaf_mat('hoa '+nm,c0,c1,None,.6,.5,.03); l=Leaves(hash(nm)%97); rr=l.r
        for i in range(780):
            a=rr.random()*TAU; t_=rr.random(); R_=.14+.40*math.sin(math.pi*min(1,t_*.9+.1)); z=.50-1.15*t_**1.2; q_=.30+.80*rr.random()**.6; p=V((math.cos(a)*R_*q_*1.35,math.sin(a)*R_*q_,z+.05*math.sin(a*3))); o_=(V((p.x,p.y,.25))).normalized(); fl_=rr.random()<(.35+.45*(1-abs(t_-.45))); l.leaf(p,(o_+rs(rr)*.8),(o_+rs(rr)*.3),.095 if fl_ else .12,.085 if fl_ else .06,f if fl_ else g,(o_+rs(rr)*.3+V((0,0,.3))).normalized(),.35+.65*rr.random(),.2,2,'round' if fl_ else 'oval')
        LIB[nm]=l.build(nm,H)
    g=leaf_mat('bụi','#2C5528','#8DB24C','#C9CF6A',.45,.4); l=Leaves(131); [l.leaf((rs(l.r)*.05)+V((0,0,.02)),(math.cos(i*2.4),math.sin(i*2.4),.7+.9*l.r.random()),(0,0,1),.34+.2*l.r.random(),.13,g,(V((math.cos(i*2.4)*.5,math.sin(i*2.4)*.5,1))).normalized(),.3+.7*l.r.random(),.55,3,'oval') for i in range(34)]; LIB['bui']=l.build('bụi chậu',H)
    g=leaf_mat('lưỡi hổ','#3B5A35','#A9B45C','#D9D08A',.4,.15); l=Leaves(141); [l.leaf((math.cos(i*2.4)*.07,math.sin(i*2.4)*.07,0),(math.cos(i*2.4)*.16,math.sin(i*2.4)*.16,1),(math.cos(i*2.4),math.sin(i*2.4),.1),.45+.35*l.r.random(),.075,g,(math.cos(i*2.4)*.7,math.sin(i*2.4)*.7,.7),.4+.6*l.r.random(),.05,3,'strap') for i in range(16)]; LIB['luoiho']=l.build('lưỡi hổ',H)
    g=leaf_mat('rủ','#2F5A2C','#7FA64C',None,.5,.40); l=Leaves(151)
    for i in range(30):
        a=TAU*i/30; p=V((math.cos(a)*.12,math.sin(a)*.10,.08)); L=.5+.9*l.r.random()
        for j in range(int(L/.07)): p=p+V((math.cos(a)*.035*max(0,1-j*.2),math.sin(a)*.03*max(0,1-j*.2),-.065 if j>1 else .02)); [l.leaf(p,(math.cos(a+sg),math.sin(a+sg),-.3),(math.cos(a),math.sin(a),.6),.085,.05,g,(math.cos(a)*.6,math.sin(a)*.6,.7),.4+.6*l.r.random(),.2,1,'oval') for sg in (-1,1)]
    LIB['ru']=l.build('dây rủ',H)
    # ---- cỏ, sen
    g=leaf_mat('cỏ','#4F6E2A','#A8BE55','#CDBB62',.7,.45); l=Leaves(161); [l.leaf((l.r.random()*.5-.25,l.r.random()*.5-.25,0),(rs(l.r)*.45+V((0,0,1))),(1,0,.2),.12+.13*l.r.random(),.016,g,(0,0,1),.2+.8*l.r.random(),.4,2,'long') for i in range(90)]; LIB['cỏ']=l.build('khóm cỏ',H)
    pad=leaf_mat('lá sen','#2F5E3A','#7FB06A','#A8BE6A',.35,.25); ps=leaf_mat('hoa sen','#D9688E','#FBC9D6','#FFF0EE',.5,.45,.02); st=mat('Cuống sen','#6C8A4A',.6)
    for v in range(3):
        l=Leaves(171+v); b=MB(171+v); rr=l.r
        for i in range(16):
            x,y=rs(rr).x*1.5,rs(rr).y*1.5; h=.04 if i<8 else .25+.6*rr.random(); R_=.26+.16*rr.random(); tl=rs(rr)*.16; k=14; c_=V((x,y,h))
            for j in range(k): a=TAU*j/k; l.leaf(c_,(math.cos(a),math.sin(a),.10 if h>.1 else .0),(0,0,1),R_,R_*.50,pad,(V((0,0,1))+tl).normalized(),.45+.5*rr.random() if j==0 else l.dep[-1],-.12 if h>.1 else -.02,2,'strap',var=.3+.2*(j%2))
            if h>.1: b.cyl((x,y,-.3),(x,y,h),.012,n=5,m=st)
        for i in range(3):
            x,y,h=rs(rr).x*1.2,rs(rr).y*1.2,.75+.3*rr.random(); b.cyl((x,y,-.3),(x,y,h),.012,n=5,m=st); op=[.25,.7,1.0][i]
            for ring,(n,L,el) in enumerate(((7,.24,.55),(6,.20,1.1),(4,.15,2.2))):
                for j in range(n): a=TAU*j/n+ring*.4; l.leaf((x,y,h),(math.cos(a)*op,math.sin(a)*op,el),(-math.cos(a),-math.sin(a),.6),L,.13,ps,None,.5+.5*rr.random(),-.28,3,'oval',.25)
            b.cyl((x,y,h),(x,y,h+.07),.03,.045,8,mat('Đài sen','#D9C04A',.6))
        c=bpy.data.collections.new(f'Sen {v+1}'); c.objects.link(b.build(f'cuống sen {v}',H)); c.objects.link(l.build(f'lá sen {v}',H)); LIB[f'sen{v+1}']=c
    # hàng rào cây cắt tỉa
    g=leaf_mat('hàng rào','#23451F','#76A03E','#B4BE5A',.5,.35); l=Leaves(181); rr=l.r
    for i in range(620):
        f=int(rr.random()*5); x,y,z=rr.random()*1.0-.5,rr.random()*.6-.3,rr.random()*.65; no=V([(0,0,1),(0,-1,.3),(0,1,.3),(0,0,1),(0,-1,.3)][f]); 
        if no.z==1: z=.65+.05*math.sin(x*9)+.04*rr.random()
        else: y=.3*no.y*(1+.06*math.sin(x*11+z*7))
        l.leaf((x,y,z),(no+rs(rr)*.8),(no+rs(rr)*.3),.075,.042,g,(no+rs(rr)*.35).normalized(),.35+.65*rr.random(),.2,1,'oval')
    LIB['rào cây']=l.build('rào cây',H); return LIB
