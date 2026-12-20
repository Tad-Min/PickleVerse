"""Mặt đất, đường phố, ao sen và phần quanh sân đấu (giữ nguyên mặt sân, vạch, lưới và vị trí hàng rào của game)."""
from places import *
import props
def _base(name,build,rough=.8,bump=.25):
    from kit import _M
    if name in _M: return _M[name]
    m,n,out=new_mat(name); geo=n('NewGeometry'); pos=geo.outputs['Position']; X,Y,Z=n('SeparateXYZ',{0:pos}).outputs; col,h,rg=build(n,X,Y,pos); no=n('TexNoise',{'Vector':pos,'Scale':.5,'Detail':5,'Roughness':.6}).outputs['Fac']; fi=n('TexNoise',{'Vector':pos,'Scale':7,'Detail':4}).outputs['Fac']
    col=n.mix(n.math('MULTIPLY',n.ramp(no,[(.45,(0,0,0)),(.70,(1,1,1))]),.42),col,n.mix(.6,col,hexc('#4E4636'),'MULTIPLY')); col=n.mix(n.math('MULTIPLY',n.ramp(fi,[(.5,(0,0,0)),(.75,(1,1,1))]),.25),col,hexc('#C9B79A')); ao=n('AmbientOcclusion',{'Distance':.8},samples=6).outputs['AO']; col=n.mix(n.math('MULTIPLY',n.ramp(ao,[(.2,(1,1,1)),(.85,(0,0,0))]),.6),col,hexc('#3A3226'))
    p=n('BsdfPrincipled',{'Base Color':col,'Roughness':n.math('ADD',rg if rg else rough,n.math('MULTIPLY',n.math('SUBTRACT',no,.5),-.5))}); b=n('Bump',{'Height':h,'Strength':bump,'Distance':.02}); n.link(b.outputs[0],p.inputs['Normal']); n.link(p.outputs[0],out.inputs[0]); _M[name]=m; return m
def cell(n,X,Y,s,ox=0,oy=0):
    f=lambda A,o:n.math('SUBTRACT',n.math('FRACT',n.math('DIVIDE',n.math('ADD',A,o+1000*s),s)),.5); return f(X,ox),f(Y,oy)
def rnd(n,X,Y,s): q=n('CombineXYZ',{0:n.math('FLOOR',n.math('DIVIDE',X,s)),1:n.math('FLOOR',n.math('DIVIDE',Y,s))}).outputs[0]; return n('TexWhiteNoise',{'Vector':q},noise_dimensions='2D').outputs['Value']
def smooth(n,v,a,b): return n('MapRange',{0:v,1:a,2:b,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0]
def gach_bong(a='#CDBB96',b='#7E9484',c='#B0704F',s=.75,name='Gạch bông'):
    """hoa văn tự vẽ: bốn viên ghép thành vòng tròn, giữa viên là cánh sen bốn múi"""
    def f(n,X,Y,pos):
        M=n.math; u,v=cell(n,X,Y,s); au,av=M('ABSOLUTE',u),M('ABSOLUTE',v); du,dv=M('SUBTRACT',.5,au),M('SUBTRACT',.5,av); r=M('SQRT',M('ADD',M('MULTIPLY',du,du),M('MULTIPLY',dv,dv))); ring=M('MULTIPLY',smooth(n,r,.285,.30),smooth(n,r,.375,.36)); dot=smooth(n,r,.13,.115); rr=M('SQRT',M('ADD',M('MULTIPLY',u,u),M('MULTIPLY',v,v))); an=M('ARCTAN2',v,u); pet=M('ADD',.10,M('MULTIPLY',M('ABSOLUTE',M('COSINE',M('MULTIPLY',an,2))),.16)); p_=smooth(n,M('SUBTRACT',rr,pet),.012,-.004); p2=smooth(n,M('SUBTRACT',rr,M('MULTIPLY',pet,.55)),.012,-.004); g=smooth(n,M('MAXIMUM',au,av),.484,.494); va=rnd(n,X,Y,s); col=n.mix(ring,hexc(a),hexc(b)); col=n.mix(dot,col,hexc(c)); col=n.mix(p_,col,hexc(c)); col=n.mix(p2,col,hexc(a)); col=n('HueSaturation',{'Color':col,'Value':M('ADD',.86,M('MULTIPLY',va,.22))}).outputs[0]; return n.mix(g,col,hexc('#8A7C66')),M('SUBTRACT',1,g),M('ADD',.42,M('MULTIPLY',va,.2))
    return _base(name,f)
def gach_do(name='Gạch Bát Tràng',c='#A85B3C',s=.50):
    def f(n,X,Y,pos): u,v=cell(n,X,Y,s); va=rnd(n,X,Y,s); g=smooth(n,n.math('MAXIMUM',n.math('ABSOLUTE',u),n.math('ABSOLUTE',v)),.472,.487); col=n('HueSaturation',{'Color':hexc(c),'Hue':n.math('ADD',.49,n.math('MULTIPLY',va,.025)),'Value':n.math('ADD',.72,n.math('MULTIPLY',va,.55))}).outputs[0]; return n.mix(g,col,hexc('#7D6E55')),n.math('SUBTRACT',1,g),.72
    return _base(name,f)
def via_he(name='Gạch vỉa hè',c='#B9AA90',c2='#A5654A'):
    """gạch vỉa hè xếp chữ công, lẫn viên thay màu"""
    def f(n,X,Y,pos): M=n.math; row=M('FLOOR',M('DIVIDE',Y,.2)); X2=M('ADD',X,M('MULTIPLY',M('MODULO',row,2),.2)); u,v=cell(n,X2,Y,.4)[0],cell(n,X2,Y,.2)[1]; q=n('CombineXYZ',{0:M('FLOOR',M('DIVIDE',X2,.4)),1:row}).outputs[0]; va=n('TexWhiteNoise',{'Vector':q},noise_dimensions='2D').outputs['Value']; g=M('MAXIMUM',smooth(n,M('ABSOLUTE',u),.478,.49),smooth(n,M('ABSOLUTE',v),.455,.48)); band=smooth(n,M('ABSOLUTE',cell(n,X,Y,3.2)[0]),.437,.438); col=n.mix(M('MAXIMUM',band,smooth(n,va,.955,.956)),hexc(c),hexc(c2)); col=n('HueSaturation',{'Color':col,'Value':M('ADD',.80,M('MULTIPLY',M('FRACT',M('MULTIPLY',va,7.3)),.36))}).outputs[0]; return n.mix(g,col,hexc('#6E6350')),M('SUBTRACT',1,g),.82
    return _base(name,f)
def trong_dong(cx,cy,R_,name='Hoa văn vòng đồng'):
    """các vành đồng tâm, sao mười bốn cánh: gợi mặt trống đồng, khắc chìm cùng màu đá"""
    def f(n,X,Y,pos):
        M=n.math; x,y=M('SUBTRACT',X,cx),M('SUBTRACT',Y,cy); r=M('DIVIDE',M('SQRT',M('ADD',M('MULTIPLY',x,x),M('MULTIPLY',y,y))),R_); an=M('DIVIDE',M('ADD',M('ARCTAN2',y,x),math.pi),TAU); saw=lambda k:M('MULTIPLY',M('ABSOLUTE',M('SUBTRACT',M('FRACT',M('MULTIPLY',an,k)),.5)),2)
        star=smooth(n,M('SUBTRACT',r,M('ADD',.055,M('MULTIPLY',M('POWER',saw(14),1.5),.14))),.006,-.004); acc=star
        for r0 in (.225,.245,.345,.365,.50,.52,.685,.705,.80,.82,.965): acc=M('MAXIMUM',acc,M('MULTIPLY',smooth(n,r,r0-.005,r0),smooth(n,r,r0+.012,r0+.007)))
        def band(a,b,val): return M('MULTIPLY',M('MULTIPLY',smooth(n,r,a,a+.004),smooth(n,r,b,b-.004)),val)
        t=n('MapRange',{0:r,1:.26,2:.335,3:0,4:1}).outputs[0]; acc=M('MAXIMUM',acc,band(.26,.335,smooth(n,M('SUBTRACT',saw(42),t),-.06,.06)))
        ux=M('MULTIPLY',M('SUBTRACT',M('FRACT',M('MULTIPLY',an,36)),.5),TAU*.432/36*1.0); uy=M('SUBTRACT',r,.432); q=M('SQRT',M('ADD',M('MULTIPLY',ux,ux),M('MULTIPLY',uy,uy))); acc=M('MAXIMUM',acc,M('MAXIMUM',M('MULTIPLY',smooth(n,q,.020,.023),smooth(n,q,.032,.029)),smooth(n,q,.010,.008)))
        # vành sóng uốn chữ S, chấm tròn nằm trong lòng mỗi nhịp sóng
        wv=M('MULTIPLY',M('SINE',M('MULTIPLY',an,TAU*16)),.034); wd=M('ABSOLUTE',M('SUBTRACT',M('SUBTRACT',r,.602),wv)); acc=M('MAXIMUM',acc,smooth(n,wd,.0125,.0095)); ph=M('SUBTRACT',M('FRACT',M('MULTIPLY',an,32)),.5); sg=M('SUBTRACT',M('MULTIPLY',M('FLOOR',M('MULTIPLY',M('FRACT',M('MULTIPLY',an,16)),2)),2),1); dx=M('MULTIPLY',ph,TAU*.602/32); dy=M('SUBTRACT',M('SUBTRACT',r,.602),M('MULTIPLY',sg,.020)); acc=M('MAXIMUM',acc,smooth(n,M('SQRT',M('ADD',M('MULTIPLY',dx,dx),M('MULTIPLY',dy,dy))),.0125,.0105))
        t2=n('MapRange',{0:r,1:.72,2:.79,3:1,4:0}).outputs[0]; acc=M('MAXIMUM',acc,band(.72,.79,smooth(n,M('SUBTRACT',saw(90),t2),-.06,.06))); acc=M('MAXIMUM',acc,band(.84,.95,smooth(n,M('ABSOLUTE',M('SUBTRACT',n('MapRange',{0:r,1:.84,2:.95,3:0,4:1}).outputs[0],M('ADD',.2,M('MULTIPLY',saw(60),.6)))),.14,.09))); return n.mix(acc,hexc('#B79A72'),hexc('#7A5A3E')),M('SUBTRACT',1,acc),.6
    return _base(name,f,bump=.5)
def water(name='Nước ao'):
    from kit import _M
    if name in _M: return _M[name]
    m,n,out=new_mat(name); pos=n('NewGeometry').outputs['Position']; t=n('Value'); t.name='giờ'; w=n('TexNoise',{'Vector':n('VectorMath',{0:pos,1:n('CombineXYZ',{0:n.math('MULTIPLY',t.outputs[0],.05),1:n.math('MULTIPLY',t.outputs[0],.03),2:n.math('MULTIPLY',t.outputs[0],.10)}).outputs[0]},operation='ADD').outputs[0],'Scale':2.2,'Detail':3}).outputs['Fac']; b=n('Bump',{'Height':w,'Strength':.12,'Distance':.05}); p=n('BsdfPrincipled',{'Base Color':hexc('#2E4436'),'Roughness':.06,'Specular IOR Level':.8,'Normal':b.outputs[0]}); n.link(p.outputs[0],out.inputs[0]); _M[name]=m; return m
def ground(col,L,P):
    g=MB(1); asp=mat('Nhựa đường','#6A645C',.92,'asphalt'); curb=mat('Bó vỉa','#B8AD98',.85,'plaster',streak=.3,peel=.1); vh=via_he(); gb=gach_bong(); gd=gach_do(); soil=mat('Đất','#6E5238',.95,'plaster',peel=.1); grass=mat('Nền cỏ','#6F7C3E',.95,'plaster',peel=.35,under='#8C7A4C')
    f=lambda x0,x1,y0,y1,z,m:g.add([(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)],[(0,1,2,3)],m)
    f(-400,400,-400,900,-.30,grass); f(-90,90,20.6,26.4,-.10,asp); f(-24.0,-18.4,-140,20.6,-.10,asp); f(-90,90,-27.4,-21.4,-.10,asp); f(25.8,31.6,26.4,160,-.10,asp); f(-90,-24,20.6,26.4,-.10,asp)
    [g.box(((x0+x1)/2,30.2,-.06),(x1-x0,7.6,.24),vh) for x0,x1 in ((-90,26.1),(31.4,90))]; [g.box(((x0+x1)/2,26.42,-.04),(x1-x0,.16,.26),curb) for x0,x1 in ((-90,26.1),(31.4,90))]; g.box((-4.2,20.2,-.08),(28.0 if 0 else 60,.9,.22),vh) if 0 else None
    g.box((1.2,-.2,-.10),(39.2,41.6,.18),gd); g.box((1.2,20.65,-.08),(39.4,.16,.24),curb); g.box((-18.45,-.2,-.08),(.16,41.6,.24),curb); g.box((1.2,-21.05,-.08),(39.4,.16,.24),curb); g.box((-26.4,-.4,-.06),(4.8,41.8,.22),vh); g.box((-26.4,-29.5,-.06),(4.8,4.2,.22),vh); g.box((0,-32.0,-.06),(180,9.2,.24),vh); g.box((0,-27.38,-.04),(130,.16,.26),curb)
    # thảm gạch bông viền quanh sân, hai sân tròn khắc vành đồng
    for x0,x1,y0,y1 in ((-10.6,10.6,13.9,17.2),(-10.6,10.6,-17.0,-13.4)): g.box(((x0+x1)/2,(y0+y1)/2,-.005),(x1-x0,y1-y0,.02),gb); g.box(((x0+x1)/2,(y0+y1)/2,-.010),(x1-x0+.3,y1-y0+.3,.02),curb)
    g.lathe([(0,.012),(2.9,.012),(2.9,-.02)],(18.9,-.9,0),trong_dong(18.9,-.9,2.9),72,smooth=False); g.lathe([(2.9,.02),(3.12,.02),(3.12,-.02)],(18.9,-.9,0),curb,72,smooth=False)
    # sân đình lát gạch đỏ
    sd=gach_do('Gạch sân đình','#B0684A',.40); PX0,PX1,PY0,PY1=22.6,27.2,-8.6,7.2
    for x0,x1,y0,y1 in ((20,PX0,-15.8,14.2),(PX1,46,-15.8,14.2),(PX0,PX1,-15.8,PY0),(PX0,PX1,PY1,14.2)): g.box(((x0+x1)/2,(y0+y1)/2,-.10),(x1-x0,y1-y0,.20),sd)
    # vạch qua đường, nắp cống, miếng vá
    wh=mat('Vạch đường','#DCD3BE',.8,'plaster',peel=.6,under='#6A645C'); [g.box((-6.4+i*.95,23.5,-.094),(.48,3.6,.01),wh) for i in range(8)]; [g.box((-60+i*4.2,23.5,-.094),(1.9,.11,.01),wh) for i in range(30) if not 11<i<16]; [g.lathe([(0,.004),(.34,.004),(.36,0)],(x,y,-.095),mat('Nắp cống','#4A4744',.6,metal=.5),18) for x,y in ((-11,24.6),(9,22.3),(-20.6,-4),(2,-24))]
    o=[g.build('mặt đất',col,0)]
    # ao sen kè đá
    a=MB(3); st=mat('Đá kè','#8D8672',.9,'plaster',streak=.5,peel=.3,under='#6F6A58'); px0,px1=22.4,28.0; import mathutils
    return o
def pond(col,x0,x1,y0,y1,L,seed=3):
    a=MB(seed); st=mat('Đá kè','#97907E',.9,'plaster',streak=.5,peel=.3,under='#6F6A58'); a.add([(x0,y0,-.16),(x1,y0,-.16),(x1,y1,-.16),(x0,y1,-.16)],[(0,1,2,3)],water())
    for p,q in (((x0,y0),(x1,y0)),((x1,y0),(x1,y1)),((x1,y1),(x0,y1)),((x0,y1),(x0,y0))):
        p,q=V((*p,0)),V((*q,0)); Ln=(q-p).length; n=max(2,round(Ln/.95)); u=(q-p)/Ln; rz=math.atan2(u.y,u.x); [a.box(p+u*(Ln*(i+.5)/n)+V((0,0,.12+.015*a.r.random())),(Ln/n*.97,.42,.34),st,rz=rz+.02*(a.r.random()-.5)) for i in range(n)]
    o=[a.build('ao sen',col,.03)]; r=random.Random(seed); sp=[(.22,.25),(.30,.62),(.62,.18),(.70,.74),(.48,.86),(.80,.45),(.14,.88),(.55,.50)]
    for i,(u,v) in enumerate(sp): o.append(inst(L[f'sen{i%3+1}'],(x0+(x1-x0)*u,y0+(y1-y0)*v,-.16),r.random()*6,1.0+.25*r.random(),col))
    return o
def dan(c1,c2,s=.11):
    """bản nhẹ: nan đan vẽ bằng công thức trên tấm phẳng, có bóng chỗ nan luồn xuống"""
    from kit import _M
    id='đan '+c1.name
    if id in _M: return _M[id]
    m,n,out=new_mat('Tấm đan '+c1.name); M=n.math; pos=n('NewGeometry').outputs['Position']; X,Y,Z=n('SeparateXYZ',{0:pos}).outputs; u=M('DIVIDE',M('ADD',M('ADD',X,Y),100),s); v=M('DIVIDE',Z,s); fu,fv=M('SUBTRACT',M('FRACT',u),.5),M('SUBTRACT',M('FRACT',v),.5); par=M('MODULO',M('ADD',M('FLOOR',u),M('FLOOR',v)),2); a_,l_=n.mix(par,(1,0,0,1),(0,1,0,1)),None
    au,av=M('ABSOLUTE',fu),M('ABSOLUTE',fv); wd=M('ADD',M('MULTIPLY',au,M('SUBTRACT',1,par)),M('MULTIPLY',av,par)); ln=M('ADD',M('MULTIPLY',av,M('SUBTRACT',1,par)),M('MULTIPLY',au,par)); sh=M('MULTIPLY',M('ADD',.42,M('MULTIPLY',M('COSINE',M('MULTIPLY',ln,math.pi)),.62)),smooth(n,wd,.47,.42)); rn=n('TexWhiteNoise',{'Vector':n('CombineXYZ',{0:M('MULTIPLY',M('FLOOR',u),M('SUBTRACT',1,par)),1:M('MULTIPLY',M('FLOOR',v),par)}).outputs[0]},noise_dimensions='2D').outputs['Value']
    c=lambda q:tuple(next(x for x in q.node_tree.nodes if x.type=='HUE_SAT').inputs['Color'].default_value); col=n.mix(par,c(c1),c(c2)); col=n('HueSaturation',{'Color':col,'Value':M('MULTIPLY',M('ADD',.80,M('MULTIPLY',rn,.5)),M('ADD',.22,M('MULTIPLY',sh,.86)))}).outputs[0]; p=n('BsdfPrincipled',{'Base Color':col,'Roughness':.55}); n.link(p.outputs[0],out.inputs[0]); _M[id]=m; return m
def weave(d,x0,x1,z0,z1,y,c1,c2,s=.11):
    """tấm đan nan tre: nan ngang luồn nan dọc"""
    if NHE: m=dan(c1,c2); d.add([(x0,y-.012,z0),(x1,y-.012,z0),(x1,y-.012,z1),(x0,y-.012,z1)],[(0,1,2,3)],m,var=.5); d.add([(x0,y+.012,z0),(x1,y+.012,z0),(x1,y+.012,z1),(x0,y+.012,z1)],[(3,2,1,0)],m,var=.5); return
    nx=max(3,round((x1-x0)/s)); nz=max(3,round((z1-z0)/s)); dx,dz=(x1-x0)/nx,(z1-z0)/nz
    for i in range(nx): d.grid(lambda u,v,i=i:(x0+dx*(i+.06+.88*u),y-.012*math.cos(math.pi*(v*nz+i)),z0+(z1-z0)*v),1,nz*2,c1)
    for j in range(nz): d.grid(lambda u,v,j=j:(x0+(x1-x0)*u,y+.012*math.cos(math.pi*(u*nx+j)),z0+dz*(j+.06+.88*v)),nx*2,1,c2)
def barrier(col):
    """hàng rào sân: khung thép, tấm đan nan; đúng vị trí rào cũ (|x|=9.44, |y|=13.56)"""
    a,d=MB(61),MB(62); fe=paint('#1F3B39',.42); cap=mat('Gỗ tay vịn','#A9713F',.5,'wood',gx=2,gy=2,gz=9); n1,n2=mat('Nan lục sẫm','#2A5850',.55,var=.30,grime=.4),mat('Nan lục tối','#214640',.55,var=.25,grime=.4); t1,t2=mat('Nan rêu','#4C6747',.6,var=.30,grime=.4),mat('Nan rêu tối','#3A5239',.6,var=.25,grime=.4); H=1.46; Z0=.45; bd=mat('Bảng sân','#123A38',.5,var=.06); ivory=mat('Chữ bảng','#F2E4BE',.5,emit=.12,grime=0); out=[]
    def run(p0,p1,n,skip=(),boards={}):
        p0,p1=V((*p0,0)),V((*p1,0)); Ln=(p1-p0).length; rz=math.atan2((p1-p0).y,(p1-p0).x)
        for m_ in (a,d): m_.push(T(*p0)@R(rz))
        w=Ln/n
        for i in range(n+1): a.box((i*w,0,H/2),(.07,.07,H),fe); a.box((i*w,0,.03),(.22,.30,.06),fe)
        for i in range(n):
            if i in skip: continue
            x0,x1=i*w+.05,(i+1)*w-.05; a.box(((x0+x1)/2,0,Z0+.02),(x1-x0,.05,.06),fe); a.box(((x0+x1)/2,0,.30),(x1-x0,.06,.58),bd); a.box(((x0+x1)/2,0,H-.10),(x1-x0,.05,.05),fe); q=(t1,t2) if i%3==1 else (n1,n2); i in boards or i-1 in boards or weave(d,x0,x1,Z0+.06,H-.13,0,*q)
        a.box((Ln/2,0,H),(Ln+.10,.13,.05),cap); a.pop(); d.pop()
    N8=9; S13=12; wx=18.88/9; wy=27.12/12
    run((-9.44,13.56),(9.44,13.56),9,(),{3:1,4:1}); run((9.44,-13.56),(-9.44,-13.56),9,(),{3:1,4:1}); run((-9.44,-13.56),(-9.44,13.56),12,(),{2:1,8:1}); run((9.44,13.56),(9.44,-13.56),12,(),{2:1,8:1})
    def board(x,y,rz,w,s,sz):
        a.push(T(x,y,0)@R(rz)); a.box((0,-.035,.97),(w,.05,.80),bd); [a.box((0,-.065,.97+q),(w-.16,.012,.018),ivory) for q in (-.33,.33)]; a.pop(); q=T(x,y,0)@R(rz)@V((0,-.075,.96)); out.append(text(s,sz,ivory,q,rz,.006,col))
    board(0,13.56,0,3*wx-.1,'PICKLEVERSE',.60); board(0,-13.56,math.pi,3*wx-.1,'PICKLEVERSE',.60)
    for sx,rz,A,B in ((-1,math.pi/2,'HẾT MÌNH TỪNG PHA BÓNG','VÀO SÂN. TỎA SÁNG.'),(1,-math.pi/2,'CHƠI ĐẸP • CHƠI HẾT MÌNH','PICKLEVERSE')): board(sx*9.44,sx*-(13.56-3*wy) if 0 else -(13.56-3*wy),rz,2*wy-.1,A,.30); board(sx*9.44,13.56-3*wy,rz,2*wy-.1,B,.36 if sx<0 else .46)
    return [a.build('rào sân',col,.008),d.build('rào sân nan',col)]+out
def stands(col,P):
    """khán đài gỗ hai bên: ba bậc phía tây dưới giàn hoa giấy, hai bậc phía đông"""
    o=[]; a,d=MB(71),MB(72); wo=mat('Gỗ bậc','#A8703F',.6,'wood',gx=9,gy=1.1,gz=9); fe=paint('#1F3B39',.45); tz=mat('Đá mài','#B9AB92',.55,'plaster',streak=.2,peel=.05); r=random.Random(9)
    def tier(sx,n,y0,y1,x0=10.35,dep=.98,rise=.42,B=.55):
        for k in range(n):
            h=B+k*rise; xc=sx*(x0+dep*(k+.5)); a.box((xc,(y0+y1)/2,h/2),(dep,y1-y0,h),tz); [a.box((xc+sx*(-dep/2+.10+.195*j),(y0+y1)/2,h+.025),(.18,y1-y0+.04,.05),wo) for j in range(5)]
            m=int((y1-y0)/.62)
            for i in range(m):
                if (i in (m//2,m//2-1)) : continue   # lối đi giữa
                y=y0+.31+i*(y1-y0)/m; c='ghế mây kem' if (i+2*k)%9 not in (3,4) else 'ghế mây xanh' if sx<0 else 'ghế mây đỏ'; o.append(inst(P[c],(xc+sx*.12,y,h+.05),-sx*math.pi/2+(r.random()-.5)*.10,1,col))
        hx=sx*(x0+dep*n); d.tube([(hx,y0,0),(hx,y0,B+n*rise-.42+.95),(hx,y1,B+n*rise-.42+.95),(hx,y1,0)],.03,fe,8); [d.cyl((hx,y0+(y1-y0)*i/16,.1),(hx,y0+(y1-y0)*i/16,B+n*rise-.42+.95),.014,n=6,m=fe) for i in range(17)]; d.cyl((hx,y0,B+n*rise-.42+.45),(hx,y1,B+n*rise-.42+.45),.016,n=6,m=fe)
    tier(-1,3,-8.4,8.4); tier(1,2,-8.4,8.4)
    # giàn hoa giấy
    pg=mat('Gỗ giàn','#6E4628',.6,'wood',gx=8,gy=8,gz=1); X0,X1=-10.5,-13.7
    for y in (-8.2,-4.1,0,4.1,8.2): a.box((X1,y,1.75),(.15,.15,3.5),pg); a.box(((X0+X1)/2-.1,y,3.52),(3.9,.10,.20),pg)
    for x in (X1,-12.3,-10.9): a.box((x,0,3.68),(.09,17.6,.14),pg)
    [a.box(((X0+X1)/2-.1,-8.6+.54*i,3.79),(3.7,.05,.08),pg) for i in range(33)]
    o+=[a.build('khán đài',col,.012),d.build('khán đài sắt',col)]
    return o
def bunting(col,p,q,seed,sag=.7,cs=('#C8452E','#E3B04A','#2F7F78','#E9DCC0'),s=.26):
    """dây cờ đuôi nheo"""
    d=MB(seed); p,q=V(p),V(q); L=(q-p).length; n=int(L/(s*1.45)); f=lambda t:p.lerp(q,t)-V((0,0,sag*4*t*(1-t))); u=(q-p).normalized(); d.tube([f(i/20) for i in range(21)],.008,mat('Dây cờ','#D9CDB4',.8,grime=0),4,cap=False)
    for i in range(n): c=cs[i%len(cs)]; m=mat('Cờ '+c,c,.85,var=.15,grime=.1,emit=.06); a=f((i+.5)/n); w=u.cross(V((0,0,1))).normalized()*(.05*math.sin(i*1.7)); d.add([a-u*s*.5,a+u*s*.5,a+V((0,0,-s*1.25))+w],[(0,1,2)],m); d.add([a-u*s*.5,a+u*s*.5,a+V((0,0,-s*1.25))+w],[(2,1,0)],m)
    return d.build('dây cờ',col)
def bulbs(col,p,q,seed,sag=.5,step=.75):
    """dây bóng đèn tròn"""
    d=MB(seed); p,q=V(p),V(q); L=(q-p).length; n=max(2,round(L/step)); f=lambda t:p.lerp(q,t)-V((0,0,sag*4*t*(1-t))); d.tube([f(i/24) for i in range(25)],.009,mat('Dây đèn','#1C1C1B',.7,grime=0),4,cap=False); bm=mat('Bóng dây','#FFC46B',.4,emit=2.2,grime=0,var=0,wear=0)
    for i in range(n):
        a=f((i+.5)/n); d.cyl(a,a-V((0,0,.07)),.016,n=6,m=mat('Đui đèn','#262624',.6)); d.lathe([(0,0),(.022,-.006),(.042,-.045),(.036,-.085),(0,-.105)],a-V((0,0,.065)),bm,8)
        if i%2==0: LIGHTS.append(('bóng dây',tuple(a-V((0,0,.22)))))
    return d.build('đèn dây',col)
def lantern_line(col,p,q,n,seed,sag=.45):
    """dây lồng đèn vải, màu và cỡ khác nhau"""
    d=MB(seed); p,q=V(p),V(q); f=lambda t:p.lerp(q,t)-V((0,0,sag*4*t*(1-t))); d.tube([f(i/20) for i in range(21)],.010,mat('Dây đèn','#1C1C1B',.7,grime=0),4,cap=False); cs=['#C8452E','#E3B04A','#D9602F','#3C7C86','#C8452E','#D9922E','#8E5B9A','#E3B04A']
    for i in range(n): a=f((i+.5)/n); r_=[.20,.17,.22,.18][i%4]; hh=[1.15,1.45,.95,1.25][(i*3)%4]; lantern(d,a.x,a.y,a.z-r_*hh-.28,cs[(i*3+seed)%8],r_,1.6,hh)
    return d.build('dây lồng đèn',col)
def tree_pit(col,cx,cy,R_,seed=5):
    """bồn xây quanh gốc đa, gờ đủ rộng để ngồi"""
    a=MB(seed); st=mat('Đá bồn','#A99B82',.85,'plaster',streak=.4,peel=.15); n=30
    for i in range(n):
        t=TAU*(i+.5)/n; a.box((cx+math.cos(t)*R_,cy+math.sin(t)*R_,.21),(TAU*R_/n*.985,.40,.42),st,rz=t+math.pi/2); a.box((cx+math.cos(t)*R_,cy+math.sin(t)*R_,.45),(TAU*R_/n*1.0,.50,.07),mat('Mặt bồn','#8F4A33',.6,'plaster',streak=.2,peel=.05),rz=t+math.pi/2)
    a.lathe([(0,.34),(R_*.6,.33),(R_-.1,.28)],(cx,cy,0),mat('Đất','#6E5238',.95,'plaster',peel=.1),30); return a.build('bồn gốc đa',col,.02)
