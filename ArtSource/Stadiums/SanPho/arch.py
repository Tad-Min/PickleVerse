"""Chi tiết kiến trúc phố: thân nhà, cửa chớp, hoa sắt, ban công, gạch bông gió, mái tôn, mái ngói, bồn nước, tủ điện, biển hiệu."""
from kit import *
import os
FONT=None; LIGHTS=[]   # (loại, vị trí thế giới): nguồn sáng thật cho bản đêm
def font():
    global FONT
    if FONT is None: FONT=bpy.data.fonts.load('D:/Github/PickleVerse/My project/Assets/Fonts/PKVCourt-Bold.ttf')
    return FONT
# ---- vật liệu hay dùng
def plaster(c,**k): return mat('Tường '+c,c,.86,'plaster',**k)
def paint(c,r=.5,**k): return mat('Sơn '+c,c,r,'metal_paint',**k)
WHITE='#E9E2D0'; IRON='#2A3230'; INOX=lambda:mat('Inox','#B9BDBD',.28,'plain',metal=1,grime=.5,var=.05); CONC=lambda:mat('Bê tông','#A89F90',.9,'plaster',streak=.5,peel=.15,under='#8F8676')
TERRA='#B3522C'; GLASS=lambda g=0:mat('Kính','#24343A' if not g else '#6B4A26',.1,'glass',glow=g); DARK=lambda:mat('Trong nhà','#1B1512',.9,'plain',grime=0,var=.05); LAMP=lambda s=9:mat('Đèn' if s>3 else 'Đèn đường','#FFB765',.5,'plain',emit=s,grime=0,var=0,wear=0)
def LIT(_=0):
    id='rèm sáng'
    from kit import _M
    if id in _M: return _M[id]
    m,n,out=new_mat('Rèm sáng'); pos=n('NewGeometry').outputs['Position']; X,Y,Z=n('SeparateXYZ',{0:pos}).outputs; f=n.math('SINE',n.math('MULTIPLY',n.math('ADD',X,Y),34)); no=n('TexNoise',{'Vector':pos,'Scale':.9,'Detail':2}).outputs['Fac']; va=n('Attribute',attribute_name='var').outputs['Fac']
    c=n.ramp(n.math('ADD',n.math('MULTIPLY',no,.9),n.math('ADD',n.math('MULTIPLY',f,.07),n.math('MULTIPLY',n.math('SUBTRACT',va,.5),.25))),[(.22,hexc('#5A2E14')),(.45,hexc('#B5692C')),(.70,hexc('#F2B768'))]); e=n('Emission',{'Color':c,'Strength':.62}); p=n('BsdfPrincipled',{'Base Color':n.mix(.5,c,hexc('#C9A27A')),'Roughness':.5}); a=n('AddShader'); n.link(e.outputs[0],a.inputs[0]); n.link(p.outputs[0],a.inputs[1]); n.link(a.outputs[0],out.inputs[0]); _M[id]=m; return m
def body(a,w,dep,h,holes,m,reveal=.24,side=None,z0=0,back=True):
    """khối nhà, mặt tiền y=0 có lỗ cửa; holes=[(x0,x1,z0,z1)]"""
    xs=sorted({0,w,*[v for q in holes for v in q[:2]]}); zs=sorted({z0,h,*[v for q in holes for v in q[2:]]}); I={}; P=[]; F=[]
    def p(x,y,z):
        k=(round(x,4),round(y,4),round(z,4))
        if k not in I: I[k]=len(P); P.append((x,y,z))
        return I[k]
    inh=lambda x,z:any(q[0]<x<q[1] and q[2]<z<q[3] for q in holes)
    for i in range(len(xs)-1):
        for j in range(len(zs)-1):
            if not inh((xs[i]+xs[i+1])/2,(zs[j]+zs[j+1])/2): F.append((p(xs[i],0,zs[j]),p(xs[i+1],0,zs[j]),p(xs[i+1],0,zs[j+1]),p(xs[i],0,zs[j+1])))
    for x0,x1,a0,a1 in holes:
        X=[x for x in xs if x0<=x<=x1]; Z=[z for z in zs if a0<=z<=a1]
        for i in range(len(X)-1): F.append((p(X[i],0,a0),p(X[i],reveal,a0),p(X[i+1],reveal,a0),p(X[i+1],0,a0))) if a0>z0 else None; F.append((p(X[i],0,a1),p(X[i+1],0,a1),p(X[i+1],reveal,a1),p(X[i],reveal,a1)))
        for j in range(len(Z)-1): F.append((p(x0,0,Z[j]),p(x0,0,Z[j+1]),p(x0,reveal,Z[j+1]),p(x0,reveal,Z[j]))); F.append((p(x1,0,Z[j]),p(x1,reveal,Z[j]),p(x1,reveal,Z[j+1]),p(x1,0,Z[j+1])))
    for j in range(len(zs)-1): F.append((p(0,0,zs[j]),p(0,0,zs[j+1]),p(0,dep,zs[j+1]),p(0,dep,zs[j]))); F.append((p(w,0,zs[j]),p(w,dep,zs[j]),p(w,dep,zs[j+1]),p(w,0,zs[j+1])))
    F.append([p(x,0,h) for x in xs]+[p(w,dep,h),p(0,dep,h)])
    if back: F.append((p(0,dep,z0),p(0,dep,h),p(w,dep,h),p(w,dep,z0)))
    a.add(P,F,m,var=.5)
    for i,(x0,x1,a0,a1) in enumerate(holes):
        if i==0 and a0==z0 and x1-x0>2.2: continue   # cửa hàng mở, trong nhà dựng riêng
        a.add([(x0,reveal,a0),(x1,reveal,a0),(x1,reveal,a1),(x0,reveal,a1)],[(0,1,2,3)],DARK())
def mould(a,x0,x1,z,y,m,h=.16,d=.12): a.box(((x0+x1)/2,y-d/2,z),(x1-x0+d,d,h),m); a.box(((x0+x1)/2,y-d*.8,z+h*.62),(x1-x0+d*1.8,d*1.6,h*.35),m)
# ---- cửa
def glassin(d,x,z,w,h,y=.17,g=0,curt=None):
    if g: # cửa sáng đèn: rèm mỏng nhăn, sáng ở giữa, tối dần ra mép
        d.grid(lambda u,v:(x+u*w,y+.015*math.sin(u*w*17),z+v*h),max(6,int(w*9)),3,LIT(x+w/2 if 0 else 0)); return
    d.add([(x,y,z),(x+w,y,z),(x+w,y,z+h),(x,y,z+h)],[(0,1,2,3)],GLASS(0),var=d.r.random())
    if curt: c=mat('Rèm '+curt,curt,.9,var=.1); k=w*.34; d.grid(lambda u,v:(x+.04+u*k,y+.02+.02*math.sin(u*26),z+.03+v*(h-.06)),14,1,c)
def frame(a,x,z,w,h,m,y=.10,t=.07,mx=1,mz=1):
    for q in (x+t/2,x+w-t/2): a.box((q,y,z+h/2),(t,.1,h),m)
    for q in (z+t/2,z+h-t/2): a.box((x+w/2,y,q),(w,.1,t),m)
    for i in range(1,mx+1): a.box((x+w*i/(mx+1),y,z+h/2),(t*.7,.08,h),m)
    for j in range(1,mz+1): a.box((x+w/2,y,z+h*j/(mz+1)),(w,.08,t*.7),m)
def shutter(d,x,z,w,h,m,y=-.05,hinge=0,ang=0,n=None):
    """một cánh cửa chớp; hinge=0 bản lề trái, 1 phải; ang mở"""
    d.push(T(x+(w if hinge else 0),y,z)@R(ang)); X=lambda u:(-w+u if hinge else u); t=.06; n=n or max(6,int(h/.115))
    for q in (t/2,w-t/2): d.box((X(q),0,h/2),(t,.05,h),m)
    for q in (t/2,h*.5,h-t/2): d.box((X(w/2),0,q),(w,.05,t),m)
    for i in range(n): zz=t+(h-2*t)*(i+.5)/n; d.box((X(w/2),0,zz),(w-2*t+.01,.012,(h-2*t)/n*1.05),m,rx=.62)
    d.pop()
def grille(d,x,z,w,h,m,kind='thoi',y=-.03,step=.14):
    """hoa sắt cửa sổ"""
    n=max(2,int(w/step)); r=.009
    for i in range(n+1): q=x+w*i/n; d.cyl((q,y,z),(q,y,z+h),r,n=5,m=m,cap=False)
    for q in (z,z+h*.5,z+h): d.cyl((x,y,q),(x+w,y,q),r*1.4,n=5,m=m,cap=False)
    cx,cz=x+w/2,z+h/2
    if kind=='thoi':
        for s_ in (.16,.28,.40): d.tube([(cx-w*s_,y,cz),(cx,y,cz+h*s_*.9),(cx+w*s_,y,cz),(cx,y,cz-h*s_*.9),(cx-w*s_,y,cz)],r*1.2,m,5,cap=False)
    elif kind=='quat':
        for k in range(1,5): d.tube([(x+w/2+math.cos(t)*w*.11*k,y,z+h*.5+math.sin(t)*w*.11*k) for t in [math.pi*i/10 for i in range(11)]],r*1.2,m,5,cap=False)
    elif kind=='may':
        for sx in (-1,1):
            for sz in (-1,1): d.tube([(cx+sx*w*(.06+.30*t*math.cos(t*5.4)),y,cz+sz*h*(.05+.34*t*abs(math.sin(t*5.4)))) for t in [i/16 for i in range(17)]],r*1.2,m,5,cap=False)
# ---- lan can
def rail_iron(d,p0,p1,z,m,h=.95,kind='cong',step=.13):
    p0,p1=V((*p0,z)),V((*p1,z)); L=(p1-p0).length; u=(p1-p0)/L; n=max(2,int(L/step)); r=.011; up=V((0,0,1))
    d.cyl(p0+up*h,p1+up*h,.024,n=7,m=m); d.cyl(p0+up*.10,p1+up*.10,r*1.3,n=5,m=m)
    d.cyl(p0+up*(h-.14),p1+up*(h-.14),r*1.2,n=5,m=m)
    for i in range(n+1): q=p0+u*(L*i/n); d.cyl(q+up*.02,q+up*h,r if i%6 else .018,n=5,m=m,cap=False)
    if kind=='cong':
        for i in range(0,n-2,3): q=p0+u*(L*(i+1.5)/n); d.tube([q+u*(.11*math.cos(t))+up*(h*.47+.17*math.sin(t)) for t in [TAU*k/12 for k in range(13)]],r*1.1,m,5,cap=False)
def rail_baluster(a,d,p0,p1,z,m,h=.92,step=.20):
    p0,p1=V((*p0,z)),V((*p1,z)); L=(p1-p0).length; u=(p1-p0)/L; n=max(2,int(L/step)); c=(p0+p1)/2; rz=math.atan2(u.y,u.x); a.box(c+V((0,0,h-.05)),(L+.14,.2,.11),m,rz=rz); a.box(c+V((0,0,.05)),(L+.1,.17,.10),m,rz=rz); H=h-.2
    pr=[(.05,0),(.05,.05),(.032,.09),(.062,.20),(.072,.28),(.05,.40),(.028,.52),(.040,.60),(.05,.66),(.05,.72)]
    for i in range(n): q=p0+u*(L*(i+.5)/n)+V((0,0,.10)); d.lathe([(x,y*H/.72) for x,y in pr],q,m,9)
def breeze(d,x0,x1,z0,z1,y,m,s=.30,kind=0,th=.10):
    """tường gạch bông gió"""
    nx,nz=max(1,round((x1-x0)/s)),max(1,round((z1-z0)/s)); sx,sz=(x1-x0)/nx,(z1-z0)/nz; t=.035
    for i in range(nx+1): d.box((x0+i*sx,y,(z0+z1)/2),(t,th,z1-z0),m)
    for j in range(nz+1): d.box(((x0+x1)/2,y,z0+j*sz),(x1-x0,th,t),m)
    for i in range(nx):
        for j in range(nz):
            cx,cz=x0+(i+.5)*sx,z0+(j+.5)*sz; k=kind if kind<3 else (i+j)%2
            if k==0: d.lathe([(sx*.30,-th*.45),(sx*.30,th*.45),(sx*.40,th*.45),(sx*.40,-th*.45),(sx*.30,-th*.45)],(cx,y,cz),m,10,axis='y')
            elif k==1: L=math.hypot(sx,sz); d.box((cx,y,cz),(L*.92,th*.9,t*.8),m,ry=math.atan2(sz,sx)); d.box((cx,y,cz),(L*.92,th*.9,t*.8),m,ry=-math.atan2(sz,sx))
            else:
                for q in range(4): an=TAU*q/4+math.pi/4; d.box((cx+math.cos(an)*sx*.22,y,cz+math.sin(an)*sz*.22),(sx*.34,th*.9,t*.9),m,ry=-an); 
def balcony(a,d,x0,x1,z,dep,wall,style='iron',rm=None,und=True):
    a.box(((x0+x1)/2,-dep/2,z-.09),(x1-x0,dep,.18),wall); a.box(((x0+x1)/2,-dep+.02,z-.05),(x1-x0+.08,.10,.10),wall)
    if und:
        for q in (x0+.25,x1-.25): a.prism([(0,0),(-dep*.75,0),(0,-.42)],.12,wall,axis='x') if 0 else a.box((q,-dep*.32,z-.27),(.12,dep*.62,.2),wall,tp=1)
    if style=='iron': rail_iron(d,(x0+.04,-dep+.06),(x1-.04,-dep+.06),z,rm); rail_iron(d,(x0+.04,-dep+.06),(x0+.04,0),z,rm); rail_iron(d,(x1-.04,-dep+.06),(x1-.04,0),z,rm)
    elif style=='bar': [rail_iron(d,p,q,z,rm,kind='thang') for p,q in (((x0+.04,-dep+.06),(x1-.04,-dep+.06)),((x0+.04,-dep+.06),(x0+.04,0)),((x1-.04,-dep+.06),(x1-.04,0)))]
    elif style=='tien': rail_baluster(a,d,(x0+.1,-dep+.1),(x1-.1,-dep+.1),z,rm or wall); [a.box((q,-dep+.1,z+.5),(.2,.22,1.0),wall) for q in (x0+.1,x1-.1)]; rail_baluster(a,d,(x0+.1,-dep+.2),(x0+.1,0),z,rm or wall); rail_baluster(a,d,(x1-.1,-dep+.2),(x1-.1,0),z,rm or wall)
    elif style=='gio': breeze(d,x0+.05,x1-.05,z+.05,z+.80,-dep+.07,rm or wall,.27,1); a.box(((x0+x1)/2,-dep+.07,z+.87),(x1-x0+.04,.18,.10),wall); [a.box((q,-dep/2,z+.45),(.10,dep,.9),wall) for q in (x0+.05,x1-.05)]
    elif style=='kin': a.box(((x0+x1)/2,-dep+.06,z+.46),(x1-x0,.12,.92),wall); [a.box((q,-dep/2,z+.46),(.12,dep,.92),wall) for q in (x0+.06,x1-.06)]; a.box(((x0+x1)/2,-dep+.04,z+.95),(x1-x0+.06,.20,.07),rm or wall)
def cage(d,x0,x1,z,h,dep,m,step=.15):
    """chuồng cọp: lồng sắt cơi nới ngoài cửa sổ"""
    r=.011; nx=int((x1-x0)/step); nz=int(h/.42); ny=max(2,int(dep/step))
    for i in range(nx+1): q=x0+(x1-x0)*i/nx; d.cyl((q,-dep,z),(q,-dep,z+h),r,n=4,m=m,cap=False)
    for j in range(nz+1): zz=z+h*j/nz; d.cyl((x0,-dep,zz),(x1,-dep,zz),r*1.3,n=4,m=m,cap=False); [d.cyl((q,-dep,zz),(q,0,zz),r*1.3,n=4,m=m,cap=False) for q in (x0,x1)]
    for q in (x0,x1): [d.cyl((q,-dep+dep*i/ny,z),(q,-dep+dep*i/ny,z+h),r,n=4,m=m,cap=False) for i in range(ny)]
    d.box(((x0+x1)/2,-dep/2,z),(x1-x0,dep,.03),m)
# ---- mái
def ton(d,x0,x1,y0,y1,z0,z1,m,wave=.10,amp=.022,ny=2,sag=.0):
    """tấm tôn múi từ (y0,z0) tới (y1,z1)"""
    n=max(8,int((x1-x0)/wave*(2 if os.environ.get('NHE') else 4))); d.grid(lambda u,v:(x0+(x1-x0)*u,y0+(y1-y0)*v,z0+(z1-z0)*v+amp*math.sin(u*(x1-x0)/wave*TAU)-sag*math.sin(math.pi*v)),n,ny,m); d.grid(lambda u,v:(x0+(x1-x0)*u,y0+(y1-y0)*v,z0+(z1-z0)*v+amp*math.sin(u*(x1-x0)/wave*TAU)-sag*math.sin(math.pi*v)-.012),n,ny,m,flip=True)
def awning(d,x0,x1,z,dep,cols,drop=.55,y=0):
    """mái bạt sọc, mép lượn"""
    n=max(4,round((x1-x0)/.34)); ms=[mat('Bạt '+c,c,.85,var=.14,grime=.3) for c in cols]
    for i in range(n):
        xa,xb=x0+(x1-x0)*i/n,x0+(x1-x0)*(i+1)/n; m=ms[i%len(ms)]; f=lambda u,v,xa=xa,xb=xb:(xa+(xb-xa)*u,y-dep*v,z-drop*v-.05*math.sin(math.pi*v)); d.grid(f,1,5,m,var=.5); d.grid(lambda u,v:(f(u,v)[0],f(u,v)[1],f(u,v)[2]-.015),1,5,m,flip=True,var=.35)
        g=lambda u,v,xa=xa,xb=xb:(xa+(xb-xa)*u,y-dep-.004,z-drop-v*(.20+.09*math.sin(math.pi*u))); d.grid(g,5,1,m,var=.5); d.grid(lambda u,v:(g(u,v)[0],g(u,v)[1]+.012,g(u,v)[2]),5,1,m,flip=True,var=.35)
    for q in (x0+.05,x1-.05): d.cyl((q,y,z-drop-.12),(q,y-dep+.03,z-drop-.05),.016,n=6,m=paint(IRON))
def tiles(d,fn,cols,rows,m,amp=.055,seg=4):
    """ngói âm dương trên mặt fn(u,v): u dọc mái, v từ nóc xuống diềm"""
    seg=2 if os.environ.get('NHE') else seg; n=cols*seg*2; P=[]; un=mat('Rui mè','#2A1A12',.95,'plain',grime=0); d.grid(lambda u,v:V(fn(u,v))-V((0,0,amp*1.15)),max(4,cols//2),max(3,rows//2),un,flip=V(fn(0,0)).x>V(fn(1,0)).x)
    def f(i,j,k):
        u=i/n; p=V(fn(u,min(1,(j+k)/rows))); ph=(i/(seg*2))%1; c=math.sin(math.pi*(ph*2))if ph<.5 else -.55*math.sin(math.pi*((ph-.5)*2)); e=.01; q=V(fn(min(1,u+e),min(1,(j+k)/rows)))-V(fn(max(0,u-e),min(1,(j+k)/rows))); w=V(fn(u,min(1,(j+k)/rows+.01)))-V(fn(u,max(0,(j+k)/rows-.01))); no=q.cross(w).normalized(); no=no if no.z>0 else -no; return p+no*(c*amp+(.030 if k else .0))
    for j in range(rows):
        s0=[f(i,j,0) for i in range(n+1)]; s1=[f(i,j,1) for i in range(n+1)]; o=len(P); P+=s0+s1
        LA=[0.]; [LA.append(LA[-1]+(s0[i+1]-s0[i]).length) for i in range(n)]; H_=(s1[0]-s0[0]).length; d.add(s0+s1,[(i+1,i,n+1+i,n+2+i) for i in range(n)],m,True,None,[((LA[i+1],0),(LA[i],0),(LA[i],H_),(LA[i+1],H_)) for i in range(n)])
def ridge(a,p,q,m,r=.11): a.cyl(p,q,r,n=8,m=m)
# ---- trên mái và trên tường
def tank_h(a,d,x,y,z,r=.46,L=1.5,rz=0):
    """bồn inox nằm trên chân sắt"""
    a.push(T(x,y,z)@R(rz)); m=INOX(); a.lathe([(0,-L/2-.12),(r*.6,-L/2-.10),(r*.95,-L/2),(r,-L/2+.06),(r,-.18),(r*1.02,-.16),(r*1.02,.16),(r,.18),(r,L/2-.06),(r*.95,L/2),(r*.6,L/2+.10),(0,L/2+.12)],(0,0,1.02+r),m,18,axis='x')
    for q in (-L*.36,L*.36):
        for s_ in (-1,1): a.cyl((q,s_*.42,0),(q,s_*.30,1.10),.025,n=6,m=INOX())
        a.box((q,0,1.06),(.06,.72,.05),m)
    a.cyl((L*.2,0,1.02+2*r),(L*.2,0,1.10+2*r),.13,n=10,m=m); a.tube([(L*.4,r*.6,1.2),(L*.52,r+.1,1.0),(L*.52,r+.1,0)],.022,paint('#8FA3A8')); a.pop()
def tank_v(a,x,y,z,c='#3F7FA8',r=.52,h=1.35): m=mat('Bồn nhựa '+c,c,.45,var=.1,grime=.4); a.lathe([(0,0),(r,0),(r,.1),(r*1.02,.14)]+[q for k in range(4) for q in ((r*1.02,.18+k*h*.21),(r*.97,.22+k*h*.21),(r*1.02,.26+k*h*.21))]+[(r,h*.92),(r*.82,h*1.04),(r*.35,h*1.12),(r*.35,h*1.2),(0,h*1.2)],(x,y,z+.5),m,18); [a.box((x+q*.4,y,z+.25),(.12,1.0,.5),CONC()) for q in (-1,1)]
def ac(a,d,x,y,z): m=mat('Cục nóng','#D9D4C4',.6,var=.12,grime=.6); a.box((x,y-.16,z),(.78,.30,.54),m); d.lathe([(.205,0),(.215,-.012),(.23,0)],(x-.13,y-.315,z),paint('#9A968A'),16,axis='y'); [d.cyl((x-.13-math.cos(t)*.2,y-.325,z-math.sin(t)*.2),(x-.13+math.cos(t)*.2,y-.325,z+math.sin(t)*.2),.006,n=4,m=paint('#77746B'),cap=False) for t in [math.pi*i/7 for i in range(7)]]; [a.box((x+q,y-.14,z-.30),(.04,.30,.05),paint(IRON)) for q in (-.28,.28)]; d.tube([(x+.34,y-.1,z-.1),(x+.42,y-.03,z-.3),(x+.42,y-.03,z-1.3)],.018,mat('Ống bọc','#E5E0D2',.8))
def meter(a,x,y,z): a.box((x,y-.08,z),(.26,.14,.36),mat('Hộp điện','#B8B5A9',.5,var=.1)); a.box((x,y-.155,z+.05),(.17,.01,.15),GLASS())
def pipe(d,x,y,z0,z1,c='#7D8B86',r=.045): m=mat('Ống nước '+c,c,.6,grime=.5); d.cyl((x,y,z0),(x,y,z1),r,n=8,m=m); [d.cyl((x,y,z0+(z1-z0)*k/4),(x,y,z0+(z1-z0)*k/4+.07),r*1.35,n=8,m=m) for k in range(1,4)]
def dish(a,d,x,y,z): m=mat('Chảo','#CFCABB',.55,var=.1); a.lathe([(0,0),(.16,.02),(.30,.08),(.38,.15),(.37,.155),(.29,.095),(.15,.035),(0,.018)],(0,0,0),m,16) if 0 else None; a.push(T(x,y,z+.7)@R(.5)@R(-.95,'X')); a.lathe([(0,0),(.16,.02),(.30,.08),(.38,.15),(.37,.155),(.29,.095),(.15,.035),(0,.018)],(0,0,0),m,16); a.cyl((0,0,0),(0,.04,.34),.01,n=5,m=m); a.pop(); d.cyl((x,y,z),(x,y,z+.7),.025,n=6,m=m)
def text(s,size,m,loc,rz=0,depth=.02,col=None,ax='c',rx=math.pi/2):
    cu=bpy.data.curves.new('chữ '+s,'FONT'); cu.body=s; cu.font=font(); cu.size=size; cu.extrude=depth; cu.resolution_u=2 if os.environ.get('NHE') else 12; cu.align_x={'c':'CENTER','l':'LEFT'}[ax]; cu.align_y='CENTER'; o=bpy.data.objects.new('chữ '+s,cu); cu.materials.append(m); (col or bpy.context.scene.collection).objects.link(o); o.location=loc; o.rotation_euler=(rx,0,rz); return o
def goods(d,x0,x1,y,hh,seed,kind='tạp hóa'):
    """hàng bày ra cửa: dây gói bánh treo, thùng nhựa, bao gạo, can nước"""
    r=random.Random(seed); cs=['#C8452E','#E3B04A','#3C8A5C','#3E6C86','#D97F3A','#E9DCC0','#8E3B6B']
    if kind=='tạp hóa':
        for k in range(7):
            x=x0+(x1-x0)*(.06+.88*k/6); c=cs[(k*2+seed)%7]; m=mat('Gói '+c,c,.35,var=.25,grime=.1)
            for j in range(6): d.box((x+.02*math.sin(j*2+k),y+.05,hh-.30-j*.17),(.13,.045,.15),m,rz=.25*math.sin(j+k),var=.3+.4*r.random())
            d.cyl((x,y+.05,hh),(x,y+.05,hh-1.2),.004,n=3,m=paint('#6E6A5E'),cap=False)
        for k in range(3): c=['#2E6FA0','#B8342A','#3C8A5C'][k]; x=x0+.30+k*.62; d.box((x,y-.25,.17),(.54,.40,.28),mat('Két '+c,c,.5,var=.1)); [d.lathe([(0,0),(.035,0),(.035,.13),(.014,.19),(.014,.24),(0,.24)],(x-.18+.12*i,y-.36+.12*j,.14),mat('Chai',['#5A3A1C','#2F5A3A','#A86A2A'][k],.15),7) for i in range(4) for j in range(3)]
        for k in range(3): x=x1-.35-k*.50; d.lathe([(0,0),(.20,0),(.25,.14),(.24,.34),(.19,.42),(.21,.45),(0,.40)],(x,y-.22,.02),mat('Bao gạo',['#E2D6B8','#D8C9A0','#CFC3B0'][k],.95,var=.15),10)
    else:
        for k in range(5): x=x0+(x1-x0)*(.12+.19*k); c=cs[(k*3+seed)%7]; w_=.34+.12*(k%3); m_=mat('Áo '+c,c,.9,var=.2); z0=hh-.24; Ls=.60+.12*(k%2); B=[(-.07,0),(.07,0),(.15,-.03),(.30,-.20),(.23,-.28),(.16,-.20),(.17,-Ls),(-.17,-Ls),(-.16,-.20),(-.23,-.28),(-.30,-.20),(-.15,-.03)]; q_=[(x+a_*.92,y+.10+.02*math.sin(a_*14+k),z0+b_) for a_,b_ in B]; d.add(q_,[(0,11,8,7,6,5,2,1),(11,10,9,8),(2,5,4,3)],m_); d.add([(a_,b_+.01,c_) for a_,b_,c_ in q_],[(1,2,5,6,7,8,11,0),(8,9,10,11),(3,4,5,2)],m_); d.cyl((x-w_/2,y+.10,hh-.2),(x+w_/2,y+.10,hh-.2),.008,n=4,m=paint(IRON))
def lantern(d,x,y,z,c='#C8452E',r=.17,glow=2.2,h=1.15):
    m=mat('Lồng đèn '+c,c,.6,emit=glow,grime=0,var=.1,wear=0); d.lathe([(r*.35,-r*h),(r*.62,-r*h*.82),(r*.92,-r*h*.4),(r,0),(r*.92,r*h*.4),(r*.62,r*h*.82),(r*.35,r*h)],(x,y,z),m,12); w=mat('Gỗ đèn','#3A2418',.6); d.cyl((x,y,z+r*h),(x,y,z+r*h+.05),r*.38,n=10,m=w); d.cyl((x,y,z-r*h-.04),(x,y,z-r*h),r*.38,n=10,m=w); d.cyl((x,y,z+r*h),(x,y,z+r*h+.28),.005,n=4,m=w,cap=False); d.cyl((x,y,z-r*h-.22),(x,y,z-r*h),.012,n=5,m=mat('Tua','#D9A441',.8),cap=False)
def laundry(d,x0,x1,y,z,cols):
    d.tube([(x0+(x1-x0)*t,y,z-.10*math.sin(math.pi*t)) for t in [i/8 for i in range(9)]],.006,paint('#6E6A5E'),4); n=len(cols)
    for i,c in enumerate(cols):
        t=(i+.5)/n; xx=x0+(x1-x0)*t; w=.26+.08*d.r.random(); h=.5+.22*d.r.random(); zz=z-.10*math.sin(math.pi*t); m=mat('Vải '+c,c,.9,var=.1); g=lambda u,v,xx=xx,w=w,h=h,zz=zz,k=i:(xx-w+2*w*u,y+.035*math.sin(u*9+k)*v,zz-h*v); d.grid(g,8,4,m,var=.6); d.grid(lambda u,v:(g(u,v)[0],g(u,v)[1]+.008,g(u,v)[2]),8,4,m,flip=True,var=.4)
