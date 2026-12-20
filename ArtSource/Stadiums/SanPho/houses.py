"""Từng ngôi nhà được đặt tay: bề ngang, số tầng, màu vôi, kiểu cửa, đồ cơi nới. Mặt tiền ở y=0, nhìn về -y."""
from arch import *
PLANTS=[]   # (loại, ma trận thế giới, cỡ)
class House:
    def __init__(s,name,w,dep,loc,rz=0,seed=1): s.name=name; s.w=w; s.dep=dep; s.a=MB(seed); s.d=MB(seed+50); s.M=Matrix.Translation(V(loc))@Matrix.Rotation(rz,4,'Z'); s.loc=loc; s.rz=rz; s.txt=[]
    def plant(s,k,x,y,z,size=1,rz=0): PLANTS.append((k,s.M@Matrix.Translation(V((x,y,z)))@Matrix.Rotation(rz,4,'Z'),size))
    def text(s,t,size,m,x,y,z,depth=.02,rx=math.pi/2): s.txt.append((t,size,m,(x,y,z),depth,rx))
    def done(s,col,bevel=.022):
        o=[s.a.build(s.name,col,bevel,2,loc=s.loc,rz=s.rz),s.d.build(s.name+' chi tiết',col,0,loc=s.loc,rz=s.rz)]
        for t,size,m,p,de,rx in s.txt: q=s.M@V(p); e=text(t,size,m,q,s.rz,de,col,rx=rx); o.append(e)
        return o
def pots(h,x0,x1,y,z,seq):
    """chậu cây trên ban công; seq ví dụ 'gcg h': g giấy, c cây lá, h treo"""
    seq=''.join(('c' if (ch=='g' and h.a.r.random()<.42) else ch) for ch in seq); n=len(seq); cs=('#B4643C','#8A8D84','#C9B79A','#6F4A35')
    for i,ch in enumerate(seq):
        if ch==' ': continue
        x=x0+(x1-x0)*(i+.5)/n; r=.13+.03*h.a.r.random(); c=mat('Chậu '+cs[i%4],cs[i%4],.8,var=.2,grime=.5); h.a.lathe([(0,0),(r*.72,0),(r,r*1.7),(r*1.12,r*1.72),(r*1.12,r*1.95),(r*.92,r*1.95),(r*.9,r*1.75),(0,r*1.7)],(x,y,z),c,12); h.plant({'g':'giay','c':'bui','s':'luoiho','r':'ru'}[ch],x,y,z+r*1.75,.8+.4*h.a.r.random(),h.a.r.random()*6)
def shop(h,x0,x1,hh,goods,glow=1.0,door='xep'):
    """cửa hàng mở: bên trong ấm đèn, kệ hàng, cửa xếp dồn hai bên"""
    d,a=h.d,h.a; w=x1-x0; inner=mat('Tường trong','#A9794A',.9,emit=.10*glow,grime=.5,var=.3); D=2.6
    for p,f in (([(x0,.25,.05),(x1,.25,.05),(x1,D,.05),(x0,D,.05)],(0,1,2,3)),([(x0,D,0),(x1,D,0),(x1,D,hh),(x0,D,hh)],(0,1,2,3)),([(x0,.25,0),(x0,D,0),(x0,D,hh),(x0,.25,hh)],(0,1,2,3)),([(x1,.25,0),(x1,.25,hh),(x1,D,hh),(x1,D,0)],(0,1,2,3)),([(x0,.25,hh),(x0,D,hh),(x1,D,hh),(x1,.25,hh)],(0,1,2,3))): d.add(p,[f],inner if f else None,var=.5)
    cs=goods
    for k in range(5):
        z=.42+k*.46; d.box(((x0+x1)/2,D-.2,z),(w*.9,.34,.04),mat('Kệ','#6B4630',.7)); x=x0+w*.07; kd=(k+int(x0*10))%3
        while x<x1-w*.1:
            q=cs[int(d.r.random()*len(cs))]; m_=mat('Hàng '+q,q,.5,var=.3); ww=.12+.14*d.r.random(); hhh=.16+.17*d.r.random(); n_=1+int(d.r.random()*4)
            for _ in range(n_):
                if x>x1-w*.1: break
                if kd==0: d.box((x+ww/2,D-.2,z+.02+hhh/2),(ww*.92,.24,hhh),m_)
                elif kd==1: ww=.11; d.lathe([(0,0),(.048,0),(.050,.15),(.034,.19),(.034,.215),(.040,.22),(.040,.25),(0,.25)],(x+.055,D-.26,z+.02),m_,8)
                else: [d.box((x+ww/2+.012*math.sin(j*3+x*9),D-.2,z+.05+.065*j),(ww*.95,.24,.055),m_) for j in range(2+int(hhh*8))]
                x+=ww
            x+=.03 if d.r.random()<.8 else .16
    d.box(((x0+x1)/2-w*.15,1.2,.5),(w*.42,.5,1.0),mat('Quầy','#7A4A2C',.55)); d.lathe([(.02,.16),(.05,.14),(.17,.02),(.17,0),(.04,.10)],((x0+x1)/2,1.3,hh-.75),paint('#2F6A57'),14); d.lathe([(0,.05),(.05,.02),(.05,-.02),(0,-.06)],((x0+x1)/2,1.3,hh-.72),LAMP(16),8); [d.box((x0+.06,.55+.42*j,1.05+.5*i),(.10,.34,.36),mat('Hàng '+cs[(i+j)%len(cs)],cs[(i+j)%len(cs)],.6,var=.3)) for i in range(3) for j in range(4)]; [(d.box((x1-.05,.62+.62*j,1.55+.08*(j%2)),(.03,.42-.08*(j%2),.56),mat('Khung tranh','#4A2E1C',.6)),d.box((x1-.07,.62+.62*j,1.55+.08*(j%2)),(.02,.36-.08*(j%2),.50),mat('Nền tranh','#E4D8B8',.7,var=.1)),d.box((x1-.085,.62+.62*j,1.64+.08*(j%2)),(.012,.28-.08*(j%2),.24),mat('Tranh '+cs[j%len(cs)],cs[j%len(cs)],.7,var=.2)),[d.box((x1-.085,.62+.62*j,1.44+.08*(j%2)-.05*q),(.012,.26-.08*(j%2)-.06*q,.014),mat('Dòng kẻ','#8A7A5A',.8)) for q in range(3)]) for j in range(3)]; d.cyl(((x0+x1)/2,1.3,hh-.65),((x0+x1)/2,1.3,hh),.008,n=4,m=paint(IRON))
    LIGHTS.append(('tiệm',tuple(h.M@V(((x0+x1)/2,1.15,hh-.80)))))
    if door=='xep':
        m=paint('#4E6F63',.5)
        for s_,n in ((0,6),(1,4)):
            for i in range(n): q=(x0+.04+i*.065) if not s_ else (x1-.04-i*.065); d.box((q,.12+.05*(i%2),hh/2),(.02,.09,hh-.05),m)
def den(h,k,x,y,z): LIGHTS.append((k,tuple(h.M@V((x,y,z)))))
def build_north(col,y0=29.5):
    """dãy phố phía bắc, từ trái sang phải"""
    X=-33.0; out=[]
    def nxt(w): nonlocal X; x=X; X+=w+.04; return x
    GREEN,TEAL,BROWN=paint('#2F6A57'),paint('#3C7C86'),mat('Gỗ cửa','#5A3724',.6,'wood')
    # 1 nhà vàng cửa chớp xanh, quán cà phê
    w=4.8; h=House('Nhà 1 vàng cà phê',w,11,(nxt(w),y0,0),0,11); a,d=h.a,h.d; y_=plaster('#E0A63C'); cr=plaster('#EFE3C4',streak=.2)
    body(a,w,11,11.6,[(.35,4.45,.0,2.9),(.55,1.75,4.0,6.4),(3.05,4.25,4.0,6.4),(.55,1.75,7.8,10.0),(3.05,4.25,7.8,10.0)],y_)
    shop(h,.35,4.45,2.9,['#C8452E','#E9D9A8','#6F8F5A','#3E6C86','#D9A441'],1.6); awning(d,.15,4.65,3.35,1.5,['#2F6A57','#EFE3C4']); mould(a,0,w,3.62,0,cr); mould(a,0,w,7.30,0,cr); mould(a,0,w,11.2,0,cr,.22,.2)
    for z in (4.0,7.8):
        for x in (.55,3.05): glassin(d,x,z,1.2,2.2+.2*(z<5),.17,0,'#E9DCC0'); frame(a,x,z,1.2,2.4 if z<5 else 2.2,GREEN,mx=1,mz=2); H=2.4 if z<5 else 2.2; shutter(d,x-.60,z,.58,H,GREEN,ang=.0 if x<1 else .25); shutter(d,x+1.22,z,.58,H,GREEN,hinge=1,ang=-.35 if x<1 else 0); a.box((x+.6,-.05,z+H+.14),(1.6,.14,.12),cr)
        balcony(a,d,.3,4.5,z-.12,1.0,y_,'iron',paint('#24413A')); pots(h,.5,4.3,-.80,z-.12,'gcs g' if z<5 else 'cg  gs')
    rail_baluster(a,d,(.1,.1),(w-.1,.1),11.6,cr,.85); [a.box((q,.1,12.1),(.28,.28,1.0),cr) for q in (.14,w/2,w-.14)]; tank_h(a,d,1.5,6,11.6); pots(h,.4,4.4,.6,11.6,'g cg g'); laundry(d,.5,4.2,3.2,13.3,['#D7D2C3','#C86A4A','#6F93A8','#E4C36A','#D7D2C3']); [a.cyl((q,3.2,11.6),(q,3.2,13.35),.03,n=6,m=paint(IRON)) for q in (.5,4.2)]
    [d.box((.75+.55*i,2.2,1.9),(.42,.03,.56),mat('Tranh '+q_,q_,.7,var=.2)) for i,q_ in enumerate(('#B8652E','#3C6E64','#D9B25C'))]; a.box((w/2,-1.10,3.52),(2.5,.07,.62),mat('Bảng xanh','#1F3F36',.6)); h.text('CÀ PHÊ',.44,mat('Chữ vàng','#F3E1A6',.5,emit=.35,grime=0),w/2,-1.15,3.52,.02); [d.cyl((w/2+q,-1.10,3.82),(w/2+q,-.95,4.0),.012,n=5,m=paint(IRON)) for q in (-.9,.9)]
    for i in range(3): lantern(d,.9+i*1.5,-.75,2.45,['#D9602F','#E3B04A','#D9602F'][i])
    pipe(d,.10,-.06,0,11.4); meter(a,4.62,0,2.2); out+=h.done(col)
    # 2 nhà tân thời: lam bê tông đứng, gạch bông gió
    w=4.2; h=House('Nhà 2 lam đứng',w,12,(nxt(w),y0+.25,0),0,12); a,d=h.a,h.d; c=plaster('#DDD2BC',streak=.5); c2=plaster('#B9604A',peel=.15)
    body(a,w,12,16.2,[(.3,3.9,0,2.9)]+[(.35,3.85,3.5+k*3.1,5.9+k*3.1) for k in range(4)],c,.5); shop(h,.3,3.9,2.9,['#E6E0CF','#7FA6B5','#D9A441','#B9604A'],1.0)
    for k in range(4):
        z=3.5+k*3.1
        glassin(d,.35,z+.9,3.5,1.5,.42,.0 if k!=1 else 1.2,'#D8C7A0' if k%2 else '#9DB4AE'); a.box((2.1,.40,z+.45),(3.5,.10,.9),c2 if k%2==0 else c); frame(a,.35,z+.9,3.5,1.5,paint('#E9E4D6'),.36,.05,3,0); a.box((2.1,-.18,z-.12),(4.2,.55,.16),c)
        if k in (0,1,2): [a.box((.35+i*.50,-.22,z+1.24),(.07,.42,2.5),c) for i in range(8)]
        else: breeze(d,.35,3.85,z,z+2.4,-.05,c,.35,2); pots(h,.5,3.6,-.2,z+.02,'')
    a.box((2.1,-.2,16.1),(4.4,.8,.26),c); a.box((.0,-.2,9.5),(.16,.6,13.2),c2); breeze(d,.1,4.1,16.2,17.1,.1,c,.30,0); ton(d,.2,4.0,3.5,8.2,19.1,18.7,mat('Tôn xanh','#5C7F8A',.45,'metal_paint',rust=.6),.12); a.box((2.1,5.8,17.4),(3.4,4.2,2.5),c); tank_v(a,1.1,2.1,16.2,'#4E86A8'); tank_h(a,d,2.9,9.6,16.2); dish(a,d,3.5,1.3,16.2); ac(a,d,3.3,-.5,9.2); ac(a,d,3.3,-.5,6.1); pots(h,.4,3.8,.5,16.3,'gcg')
    awning(d,.2,4.0,3.2,1.3,['#B9604A','#E9DCC0']) ; pipe(d,4.1,-.05,0,16,'#A8A08E'); out+=h.done(col)
    # 3 nhà xanh cốm, lô gia tròn góc
    w=5.4; h=House('Nhà 3 xanh cốm',w,11,(nxt(w),y0-.1,0),0,13); a,d=h.a,h.d; c=plaster('#9DBF9A',streak=.42); cr=plaster('#EDE6D2')
    body(a,w,11,10.9,[(.3,3.6,0,2.8),(4.0,5.0,0,2.5),(.5,4.9,3.9,6.4),(.5,4.9,7.3,9.8)],c,1.3); shop(h,.3,3.6,2.8,['#C8452E','#E3B04A','#4E86A8','#7DA05A','#E9D9A8'],1.2); frame(a,4.0,0,1.0,2.5,BROWN,.15,.08,1,2); shutter(d,4.04,.05,.46,2.4,BROWN,y=.18); shutter(d,4.5,.05,.46,2.4,BROWN,y=.18)
    for z in (3.9,7.3):
        g=1.0 if z<5 else 0; glassin(d,.8,z,1.5,2.2,1.22,g,'#E3CFA0'); glassin(d,3.0,z,1.5,2.2,1.22,0,'#B9604A'); frame(a,.8,z,1.5,2.2,paint('#E9E4D6'),1.18,.06,1,1); frame(a,3.0,z,1.5,2.2,paint('#E9E4D6'),1.18,.06,1,1)
        # ban công bo tròn hai đầu
        Rr=.55; pts=[(0+Rr-Rr*math.cos(t),-.95-Rr*math.sin(t)+Rr*0) for t in [i*math.pi/2/6 for i in range(7)]]; pts=[(0,0)]+[(Rr-Rr*math.cos(t),-.6-Rr*math.sin(t)) for t in [i*math.pi/2/6 for i in range(7)]]+[(w-Rr+Rr*math.sin(t),-.6-Rr*math.cos(t)) for t in [i*math.pi/2/6 for i in range(7)]]+[(w,0)]
        a.push(T(0,0,z-.22)); a.prism(pts,.2,c,axis='z'); a.pop(); inn=[(x if 0<x<w else x,y) for x,y in pts]
        for i in range(len(pts)-1):
            p,q=V((*pts[i],0)),V((*pts[i+1],0)); L=(q-p).length; a.box(((p.x+q.x)/2,(p.y+q.y)/2,z+.36),(L+.05,.10,.76),c,rz=math.atan2(q.y-p.y,q.x-p.x)); a.box(((p.x+q.x)/2,(p.y+q.y)/2,z+.78),(L+.08,.18,.07),cr,rz=math.atan2(q.y-p.y,q.x-p.x))
        pots(h,.6,4.8,-.72,z+.42,'cg gsc' if z<5 else 'g c gg')
    mould(a,0,w,10.7,0,cr,.2,.18); a.box((w/2,.08,11.3),(w,.16,.8),c); a.box((w/2,.08,11.74),(w+.1,.26,.08),cr); ton(d,-.1,5.5,-1.9,.05,2.75,3.35,mat('Tôn cam','#A8583A',.5,'metal_paint',rust=.7),.11); [a.tube([(q,-1.8,2.78),(q,0,2.35)],.022,paint(IRON)) for q in (.2,2.7,5.2)]; tank_v(a,4.4,4,10.9,'#5E93A8'); tank_v(a,3.1,4.2,10.9,'#B9B7AA'); dish(a,d,1.0,1.2,10.9); laundry(d,.6,4.6,2.0,13.0,['#4E86A8','#E9E2D0','#E9E2D0','#C8452E','#D9A441','#6F93A8']); [a.cyl((q,2.0,10.9),(q,2.0,13.05),.03,n=6,m=paint(IRON)) for q in (.6,4.6)]
    goods(d,.35,3.55,-.05,2.75,3); a.box((2.0,-1.62,3.20),(2.9,.07,.54),mat('Bảng đỏ','#8E2F22',.55)); h.text('TẠP HÓA',.38,mat('Chữ kem','#F2E6C6',.5,emit=.25,grime=0),2.0,-1.67,3.20,.02); pipe(d,5.32,-.06,0,10.6,'#8A9A86'); ac(a,d,2.65,1.35,5.6) if 0 else None; out+=h.done(col)
    # 4 nhà hồng đất hẹp, chuồng cọp
    w=3.4; h=House('Nhà 4 hồng hẹp',w,12,(nxt(w),y0+.15,0),0,14); a,d=h.a,h.d; c=plaster('#C98468',streak=.45,peel=.38); cr=plaster('#E9DCC0')
    body(a,w,12,14.0,[(.3,3.1,0,2.7)]+[(.5,2.9,3.6+k*3.3,5.8+k*3.3) for k in range(3)],c); frame(a,.3,0,2.8,2.7,paint('#3C5F6B'),.12,.08,3,1); glassin(d,.3,0,2.8,2.7,.2,1.6)
    for k in range(3):
        z=3.6+k*3.3; glassin(d,.5,z,2.4,2.2,.17,1.3 if k==2 else 0,'#C9D2C0'); frame(a,.5,z,2.4,2.2,paint('#E9E4D6'),.1,.06,2,0); a.box((1.7,-.1,z-.12),(3.4,.4,.14),cr)
        if k<2: cage(d,.35,3.05,z-.05,2.3,.85,paint('#6B7F78')); pots(h,.5,2.9,-.5,z+.0,'gcsg' if k else 'cg g')
        else: balcony(a,d,.2,3.2,z-.1,.9,c,'gio',cr); pots(h,.5,2.9,-.62,z-.1,'g g')
    ton(d,-.05,3.45,-1.3,.02,2.95,3.3,mat('Tôn cũ','#8C8A7C',.5,'metal_paint',rust=.8),.11); mould(a,0,w,13.7,0,cr); a.box((w/2,.1,14.4),(w,.18,.9),c); ton(d,.1,3.3,2.5,7,16.9,16.5,mat('Tôn đỏ','#9C4A36',.5,'metal_paint',rust=.6),.12); a.box((1.7,4.8,15.3),(2.9,3.8,2.4),c); tank_h(a,d,1.7,9.4,14.0); ac(a,d,2.85,-.02,6.6); ac(a,d,.65,-.02,13.0); pipe(d,.08,-.06,0,14,'#B7AE9A')
    a.box((3.18,-.62,8.2),(.12,.8,2.6),mat('Bảng đứng','#2E5B73',.5)); a.box((1.7,-1.12,3.22),(1.9,.06,.40),mat('Bảng đứng','#2E5B73',.5)); h.text('HỚT TÓC',.28,mat('Chữ kem','#F2E6C6',.5,emit=.25,grime=0),1.7,-1.16,3.22,.02); out+=h.done(col)
    # 5 nhà cổ hai tầng mái ngói, cửa gỗ bức bàn
    w=6.2; h=House('Nhà 5 ngói cổ',w,9,(nxt(w),y0-.3,0),0,15); a,d=h.a,h.d; c=plaster('#E2B45A',streak=.38,peel=.34,under='#B78A58'); wd=mat('Gỗ cổ','#4A2C1C',.6,'wood'); te=mat('Ngói âm dương',TERRA,.8,'tile')
    body(a,w,9,6.9,[(.4,5.8,0,2.8),(.7,1.9,4.1,6.0),(2.5,3.7,4.1,6.0),(4.3,5.5,4.1,6.0)],c,.35)
    d.box((3.1,.30,1.4),(5.4,.02,2.8),DARK()); [a.box((.46+i*.60,.16,1.4),(.09,.12,2.8),wd) for i in range(10)]
    for i in range(9):
        if i in (3,4,5): continue
        x=.51+i*.60; [d.box((x+.25,.2,q),(.5,.04,.9),wd) for q in (.5,)]; [d.cyl((x+.06+k*.095,.2,.98),(x+.06+k*.095,.2,2.7),.016,n=6,m=wd) for k in range(5)]
    a.box((3.1,1.4,.5),(1.6,.5,1.0),wd); d.lathe([(0,.1),(.15,.05),(.16,0)],(3.1,.9,2.2),LAMP(16),12)
    for x in (.7,2.5,4.3): glassin(d,x,4.1,1.2,1.9,.25,1.3 if x==2.5 else 0); frame(a,x,4.1,1.2,1.9,wd,.15,.06,1,0); shutter(d,x-.58,4.1,.56,1.9,wd,ang=.12); shutter(d,x+1.22,4.1,.56,1.9,wd,hinge=1,ang=-.12)
    # mái hiên ngói tầng trệt và mái chính
    tiles(d,lambda u,v:(-.15+(w+.3)*u,.02-1.75*v,3.72-.78*v+.10*v*v),26,5,te); a.box((w/2,-1.70,3.0),(w+.3,.10,.14),wd); [a.cyl((q,-1.55,0),(q,-1.55,2.95),.085,n=10,m=wd) for q in (.25,2.1,4.1,5.95)]; [a.lathe([(0,0),(.17,0),(.18,.1),(.13,.2),(0,.2)],(q,-1.55,0),CONC(),12) for q in (.25,2.1,4.1,5.95)]
    tiles(d,lambda u,v:(-.25+(w+.5)*u,4.5-5.2*v,9.35-2.55*v-.10*math.sin(math.pi*v)),28,12,te); tiles(d,lambda u,v:(-.25+(w+.5)*u,4.5+5.1*v,9.35-2.55*v-.10*math.sin(math.pi*v)),28,12,te); a.box((w/2,4.5,9.44),(w+.6,.34,.26),plaster('#CDBB95')); [a.prism([(0,0),(.55,.0),(.35,.45),(.0,.30)],.26,plaster('#CDBB95'),axis='y') if 0 else a.box((q,4.5,9.66),(.45,.30,.30),plaster('#CDBB95'),tp=.6) for q in (-.15,w+.15)]
    [a.prism([(-.0,6.9),(9.0,6.9),(4.5,9.28)],.16,c,axis='x') if 0 else a.add([(q,0,6.9),(q,9,6.9),(q,4.5,9.25)],[(0,1,2) if q>0 else (2,1,0)],c) for q in (0.02,w-.02)]
    den(h,'nhà cổ',3.1,.9,2.2); den(h,'hiên',3.1,-.9,2.6)
    for i in range(4): lantern(d,.9+i*1.46,-1.62,2.35,['#C8452E','#E3B04A','#3C7C86','#C8452E'][i],.19)
    pots(h,.6,5.6,-1.95,0,'c  gs c'); out+=h.done(col)
    # 6 nhà ống mới: lam gỗ, vườn đứng
    w=4.0; h=House('Nhà 6 ống mới',w,14,(nxt(w),y0+.3,0),0,16); a,d=h.a,h.d; c=plaster('#E8E4DA',streak=.18,peel=.05); wo=mat('Lam gỗ','#9A6238',.55,'wood'); bk=paint('#23282A',.4)
    body(a,w,14,17.6,[(.25,3.75,0,2.9)]+[(.3,3.7,3.6+k*3.3,6.4+k*3.3) for k in range(4)],c,.7)
    frame(a,.25,0,3.5,2.9,bk,.2,.07,3,0); glassin(d,.25,0,3.5,2.9,.28,1.4)
    for k in range(4):
        z=3.6+k*3.3; glassin(d,.3,z,3.4,2.8,.62,1.1 if k in(1,) else 0,'#E6DFCE'); frame(a,.3,z,3.4,2.8,bk,.58,.05,2,0); a.box((2.0,-.35,z-.12),(4.0,1.0,.2),c)
        if k in (0,2): [a.box((.36+i*.155,-.72,z+1.4),(.045,.12,2.7),wo) for i in range(12 if k==0 else 22)]
        else: rail_iron(d,(.1,-.80),(3.9,-.80),z-.02,bk,.98,'thang'); pots(h,.4,3.6,-.5,z-.02,'cgcgc')
        if k in (0,2): pots(h,.4,3.6,-.35,z-.02,'c cc' if k==0 else 'r r r')
    a.box((2.0,.0,17.9),(4.1,.3,.8),c); pots(h,.4,3.6,.6,17.6,'cgccg'); tank_h(a,d,2.2,10,17.6,.5); a.box((2.0,6,18.7),(3.2,4,2.2),c); [a.box((2.0,2.3+i*.5,19.4),(3.8,.08,.14),wo) for i in range(6)]; [a.box((q,3.6,19.2),(.12,3.2,.14),bk) for q in (.2,3.8)]; [a.cyl((q,2.2,17.6),(q,2.2,19.2),.05,n=6,m=bk) for q in (.2,3.8)]; out+=h.done(col,.016)
    # 7 nhà vàng nhạt bốn tầng, hoa sắt và cơi nới
    w=5.0; h=House('Nhà 7 vàng nhạt',w,11,(nxt(w),y0-.05,0),0,17); a,d=h.a,h.d; c=plaster('#EBCF8C',streak=.5,peel=.28); c2=plaster('#7E9FA6'); br=paint('#6F4A35')
    body(a,w,11,13.6,[(.35,3.0,0,2.7),(3.5,4.6,0,2.5)]+[q for k in range(3) for q in ((.5,2.2,3.9+k*3.3,5.6+k*3.3),(2.9,4.5,3.4+k*3.3,5.7+k*3.3))],c); shop(h,.35,3.0,2.7,['#7DA05A','#C8452E','#E9D9A8','#D97F3A'],1.3); goods(d,.4,2.95,-.05,2.65,8); frame(a,3.5,0,1.1,2.5,br,.12,.07,1,2); d.box((4.05,.2,1.25),(1.0,.02,2.4),br)
    for k in range(3):
        z=3.9+k*3.3; glassin(d,.5,z,1.7,1.7,.17,0 if k else 1.4,'#E3D4B0'); frame(a,.5,z,1.7,1.7,br,.1,.06,2,0); grille(d,.5,z,1.7,1.7,paint('#E9E4D6'),['quat','thoi','may'][k]); a.box((1.35,-.22,z+1.92),(2.1,.5,.10),c2); glassin(d,2.9,z-.5,1.6,2.3,.17,0); frame(a,2.9,z-.5,1.6,2.3,br,.1,.07,1,1); balcony(a,d,2.65,4.85,z-.62,.95,c,['iron','tien','iron'][k],[paint('#2E4D57'),plaster('#EDE6D2'),paint('#2E4D57')][k]); pots(h,2.9,4.7,-.72,z-.62,['gc','g g','cgs'][k])
    awning(d,.2,3.2,3.1,1.6,['#D97F3A','#F0E4C4','#D97F3A','#F0E4C4']); mould(a,0,w,13.3,0,c2,.2,.2); breeze(d,.1,4.9,13.6,14.5,.12,c,.36,1); tank_v(a,1.2,3,13.6,'#4E86A8'); ton(d,1.6,4.9,4.6,9.4,16.2,15.8,mat('Tôn xám','#9BA39E',.45,'metal_paint',rust=.4),.12); a.box((3.2,7,14.8),(3.0,4,2.4),c); dish(a,d,.8,1.1,13.6); ac(a,d,2.35,-.02,8.4); ac(a,d,2.35,-.02,11.9); pipe(d,4.92,-.06,0,13.4,'#C9BFA6'); laundry(d,1.8,4.6,1.5,15.4,['#E9E2D0','#7DA05A','#C86A4A','#E9E2D0']); [a.cyl((q,1.5,13.6),(q,1.5,15.45),.03,n=6,m=paint(IRON)) for q in (1.8,4.6)]; out+=h.done(col)
    # 8 nhà lam vòm cuốn
    w=3.9; h=House('Nhà 8 lam vòm',w,10,(nxt(w),y0+.1,0),0,18); a,d=h.a,h.d; c=plaster('#7FA3B0',streak=.4,peel=.36,under='#C7B79A'); cr=plaster('#EFE6D0')
    body(a,w,10,9.4,[(.4,3.5,0,2.9),(.6,1.6,4.0,6.0),(2.3,3.3,4.0,6.0),(1.35,2.55,7.2,8.6)],c); shop(h,.4,3.5,2.9,['#E9D9A8','#B9604A','#6F8F5A'],1.0); goods(d,.5,3.4,.3,2.8,6)
    for x in (.6,2.3):
        glassin(d,x,4.0,1.0,2.0,.17,1.3 if x>1 else 0); frame(a,x,4.0,1.0,2.0,paint('#F0E8D6'),.1,.06,1,1); shutter(d,x-.50,4.0,.48,2.0,paint('#F0E8D6'),ang=.1); shutter(d,x+1.02,4.0,.48,2.0,paint('#F0E8D6'),hinge=1,ang=-.1); a.push(T(x+.5,-.05,6.0)); a.lathe([(.50,-.08),(.62,-.08),(.62,.06),(.50,.06)],(0,0,0),cr,20,axis='y') if 0 else a.tube([(math.cos(t)*.62,0,math.sin(t)*.34+.05) for t in [math.pi*i/10 for i in range(11)]],.06,cr,6); a.pop()
    a.lathe([(0,-.12),(.62,-.12),(.70,-.05),(.70,.06),(.60,.06)],(1.95,-.03,7.9),cr,22,axis='y') if 0 else None; glassin(d,1.35,7.2,1.2,1.4,.17); frame(a,1.35,7.2,1.2,1.4,paint('#F0E8D6'),.1,.06,1,1); balcony(a,d,.3,3.6,3.9,.9,c,'tien',cr); pots(h,.5,3.4,-.62,3.9,'g cg'); mould(a,0,w,6.7,0,cr); mould(a,0,w,9.1,0,cr,.2,.2)
    a.prism([(0,9.4),(w,9.4),(w,9.9),(w*.72,10.0),(w*.5,10.7),(w*.28,10.0),(0,9.9)],.25,c); a.lathe([(0,-.05),(.22,-.05),(.26,0),(.22,.05),(0,.05)],(w/2,-.02,10.15),cr,16,axis='y'); awning(d,.25,3.65,3.3,1.2,['#2E5B73','#EFE6D0']); tank_h(a,d,1.9,5.5,9.4); pipe(d,.07,-.05,0,9,'#9FB0B0'); out+=h.done(col)
    # 9 nhà cam gạch, sáu tầng, thang sắt
    w=4.6; h=House('Nhà 9 cam',w,12,(nxt(w),y0-.2,0),0,19); a,d=h.a,h.d; c=plaster('#D58A4A',streak=.42); cr=plaster('#F0E6CE'); tl=paint('#3C7C86')
    body(a,w,12,15.0,[(.3,4.3,0,2.8)]+[(.5,4.1,3.5+k*3.0,5.7+k*3.0) for k in range(4)],c,.9); shop(h,.3,4.3,2.8,['#3E6C86','#E9D9A8','#C8452E'],1.1); goods(d,.4,4.2,.1,2.7,5,'áo')
    for k in range(4):
        z=3.5+k*3.0; glassin(d,.9,z,2.8,2.1,.82,1.2 if k==3 else 0,'#A8BDB0'); frame(a,.9,z,2.8,2.1,tl,.78,.06,3,1); balcony(a,d,.05,4.55,z-.1,.75,c,['kin','bar','kin','bar'][k],[cr,paint('#2E4D57')][k%2]); pots(h,.4,4.2,-.52,z-.1+(.92 if k%2==0 else 0),['g g c','cgs g',' gg','c gcg'][k])
    mould(a,0,w,14.8,0,cr,.2,.2); a.box((w/2,.1,15.4),(w,.18,.8),c); tank_h(a,d,1.4,4,15.0); tank_h(a,d,3.3,4,15.0); ton(d,-.05,4.65,-1.6,.0,2.9,3.4,mat('Tôn xanh lá','#4F7A5E',.5,'metal_paint',rust=.55),.11); ac(a,d,4.1,-.70,9.3); ac(a,d,.6,-.02,12.3); pipe(d,4.5,-.05,0,14.6,'#B7A588'); a.box((2.3,8,16.1),(3.6,4,2.2),c); ton(d,.3,4.3,5.6,10.4,17.6,17.2,mat('Tôn cam','#A8583A',.5,'metal_paint',rust=.7),.12); out+=h.done(col)
    return out,X
