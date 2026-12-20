"""Đồ vật đời thường và thiết bị sân."""
from arch import *
SRC=None
def src():
    global SRC
    if SRC is None: SRC=bpy.data.collections.new('Kho đồ')
    return SRC
def group(name,*obs): c=bpy.data.collections.new(name); [c.objects.link(o) for o in obs if o]; [src().objects.unlink(o) for o in obs if o and o.name in src().objects]; return c
P={}
def lib():
    if P: return P
    S=src()
    # ---- ghế nhựa, bàn nhựa
    for nm,c in (('ghế đỏ','#C33A2B'),('ghế xanh','#2F6FA3'),('ghế lục','#3C8A5C'),('ghế vàng','#DDA63A')):
        m=mat('Nhựa '+c,c,.42,var=.10,grime=.35); a=MB(3); s_=.155; a.box((0,0,.27),(.30,.30,.025),m); a.box((0,0,.245),(.27,.27,.05),m)
        for x in (-1,1):
            for y in (-1,1): a.push(T(x*.125,y*.125,.135)@R(-x*.10,'Y')@R(y*.10,'X')); a.box((0,0,0),(.05,.05,.27),m,tp=.8); a.pop()
        for x in (-1,1): a.box((x*.145,0,.10),(.016,.24,.03),m); a.box((0,x*.145,.10),(.24,.016,.03),m)
        P[nm]=a.build(nm,S,.006)
    a=MB(4); m=mat('Nhựa bàn','#3A79AE',.45,var=.08); a.box((0,0,.46),(.62,.62,.03),m); a.box((0,0,.43),(.56,.56,.04),m)
    for x in (-1,1):
        for y in (-1,1): a.push(T(x*.24,y*.24,.22)@R(-x*.08,'Y')@R(y*.08,'X')); a.box((0,0,0),(.05,.05,.45),m,tp=.8); a.pop()
    a.lathe([(0,0),(.035,0),(.04,.10),(.036,.10),(.032,.015),(0,.012)],(.12,.08,.475),mat('Ly thủy tinh','#C9D8D2',.1,'glass'),10); a.lathe([(0,.004),(.032,.004),(.035,.06),(0,.06)],(.12,.08,.48),mat('Cà phê','#3A1C0E',.2),10); a.lathe([(0,0),(.055,0),(.05,.16),(.03,.2),(0,.2)],(-.12,-.05,.475),mat('Ấm trà','#7A4A32',.4),12); P['bàn']=a.build('bàn nhựa',S,.006)
    # ---- nón lá
    d=MB(5); m=mat('Nón lá','#E2CFA0',.75,var=.15,grime=.25); d.lathe([(0,.235),(.06,.18),(.13,.11),(.205,.0),(.200,-.006),(0,.21)],(0,0,0),m,28); [d.lathe([(.205*k/7+.002,.235-.235*(k/7)**1.0+.004),(.205*k/7+.006,.235-.235*(k/7)-.002)],(0,0,0),mat('Vành nón','#B79A5E',.7),28) for k in range(1,8)]; P['nón']=d.build('nón lá',S)
    # ---- xe cub
    for nm,c,c2 in (('cub xanh','#5E9AA0','#E9E2D0'),('cub đỏ','#A8362A','#E9E2D0'),('cub kem','#D9C79A','#6B4A32')):
        a=MB(6); d=MB(7); m=mat('Sơn xe '+c,c,.30,var=.06,grime=.3,wear=.2); m2=mat('Yếm '+c2,c2,.42,var=.06); bk=mat('Cao su','#1C1B1A',.85,grime=.2); cr=INOX(); st=mat('Yên xe','#3B241B',.6)
        for x in (-.60,.60):
            d.lathe([(.205,-.035),(.275,-.035),(.295,0),(.275,.035),(.205,.035),(.205,-.035)],(x,0,.295),bk,26,axis='y'); d.lathe([(.19,-.02),(.215,-.02),(.215,.02),(.19,.02),(.19,-.02)],(x,0,.295),cr,26,axis='y'); d.cyl((x,-.05,.295),(x,.05,.295),.05,n=12,m=cr); [d.cyl((x+math.cos(t)*.05,(-1)**i*.02,.295+math.sin(t)*.05),(x+math.cos(t+.5)*.2,0,.295+math.sin(t+.5)*.2),.003,n=4,m=cr,cap=False) for i,t in enumerate([TAU*k/18 for k in range(18)])]
        # chắn bùn, khung liền yếm
        arc=lambda cx,r,a0,a1,w,mm:a.grid(lambda u,v:(cx+math.cos(a0+(a1-a0)*u)*r,(v-.5)*w,.295+math.sin(a0+(a1-a0)*u)*r+.025*math.sin(math.pi*v)),12,4,mm)
        arc(.60,.335,.35,2.75,.15,m); arc(-.60,.345,.25,2.9,.18,m)
        a.tube([(.42,0,.80),(.30,0,.50),(.10,0,.37),(-.15,0,.42),(-.36,0,.62),(-.62,0,.66),(-.86,0,.60)],[.055,.075,.085,.085,.10,.09,.05],m,10); a.lathe([(0,-.05),(.11,-.04),(.13,0),(.11,.04),(0,.05)],(-.02,0,.30),cr,14,axis='y'); a.box((-.14,0,.31),(.30,.16,.15),cr); d.cyl((-.20,.12,.25),(-.82,.13,.28),.032,n=10,m=cr)
        for sy in (-1,1): a.grid(lambda u,v:(.46-.20*u-.06*v+.03*math.sin(math.pi*v),sy*(.06+.16*math.sin(math.pi*(.15+.7*v))),.80-.52*u),6,5,m2); a.grid(lambda u,v:(.455-.20*u-.06*v+.03*math.sin(math.pi*v),sy*(.06+.16*math.sin(math.pi*(.15+.7*v))),.80-.52*u),6,5,m2,flip=True)
        a.tube([(.60,.07,.30),(.50,.06,.62),(.42,.03,.86)],.022,cr,8); a.tube([(.60,-.07,.30),(.50,-.06,.62),(.42,-.03,.86)],.022,cr,8); a.tube([(.40,0,.80),(.38,0,.98)],.04,m,8); d.tube([(.24,-.33,1.0),(.34,-.22,1.04),(.38,0,1.0),(.34,.22,1.04),(.24,.33,1.0)],.014,cr,7); [d.cyl((.24,sy*.33,1.0),(.20,sy*.42,.985),.02,n=8,m=bk) for sy in (-1,1)]; a.lathe([(0,.07),(.05,.06),(.085,.02),(.085,-.03),(.06,-.08),(0,-.09)],(.46,0,.93),cr,14,axis='x'); a.lathe([(0,.072),(.07,.055),(.08,.03)],(.46,0,.93),mat('Đèn xe','#F2E7C6',.15),14,axis='x')
        a.grid(lambda u,v:(-.10-.62*u,(v-.5)*(.26-.04*u),.70+.06*math.sin(math.pi*v)+.03*u-.03*math.sin(math.pi*u)),10,6,st); a.box((-.41,0,.685),(.60,.22,.05),st); d.tube([(-.62,-.12,.70),(-.95,-.11,.70),(-.95,.11,.70),(-.62,.12,.70)],.012,cr,6); [d.cyl((-.95+.0+q,-.11,.70),(-.95+q,.11,.70),.008,n=5,m=cr) for q in (.08,.16,.24)]; a.box((-.93,0,.56),(.04,.10,.06),mat('Đèn hậu','#B8281E',.3)); [d.cyl((sx,-.02,1.0),(sx+.02,sy*.28,1.22),.006,n=5,m=cr) if 0 else d.tube([(.28,sy*.27,1.02),(.27,sy*.30,1.16)],.006,cr,5) for sx in (.28,) for sy in (-1,1)]; [a.lathe([(0,-.008),(.05,-.006),(.05,.006),(0,.008)],(.27,sy*.30,1.20),cr,12,axis='x') for sy in (-1,1)]; d.cyl((-.10,.06,.30),(-.18,.24,.01),.012,n=5,m=cr)
        P[nm]=group(nm,a.build(nm+' thân',S,.006),d.build(nm+' chi tiết',S))
    # ---- xe đạp chở hoa
    d=MB(8); a=MB(9); cr=INOX(); m=paint('#2E5B4E',.4); bk=mat('Cao su','#1C1B1A',.85)
    for x in (-.52,.52): d.lathe([(.315,-.016),(.335,0),(.315,.016),(.305,0),(.315,-.016)],(x,0,.335),bk,28,axis='y'); [d.cyl((x,(-1)**i*.02,.335),(x+math.cos(TAU*i/20)*.31,0,.335+math.sin(TAU*i/20)*.31),.0025,n=4,m=cr,cap=False) for i in range(20)]
    for q in ([(-.52,0,.335),(-.02,0,.30),(.40,0,.78)],[(-.02,0,.30),(-.16,0,.80)],[(-.52,0,.335),(-.14,0,.72),(.40,0,.80)],[(.52,0,.335),(.40,0,.78),(.36,0,.98)],[(.30,-.27,1.0),(.36,-.10,1.02),(.36,.10,1.02),(.30,.27,1.0)]): d.tube(q,.014,m,7)
    a.box((-.20,0,.85),(.24,.14,.05),mat('Yên xe','#3B241B',.6)); d.lathe([(.055,-.004),(.07,-.004),(.07,.004),(.055,.004)],(-.02,0,.30),cr,16,axis='y')
    bb=mat('Mây tre','#B98F56',.75,'wood',gz=12); [d.lathe([(0,0),(.20,0),(.27,.30),(.26,.31),(.19,.02),(0,.02)],(-.60,sy*.28,.58),bb,16) for sy in (-1,1)]; P['xe đạp']=group('xe đạp',a.build('xe đạp yên',S,.008),d.build('xe đạp khung',S))
    # ---- xe bánh mì
    a=MB(10); d=MB(11); c=mat('Sơn quầy','#C8452E',.45,'metal_paint'); w=mat('Sơn kem','#EFE3C4',.5,'metal_paint'); a.box((0,0,.62),(1.5,.72,.78),c); a.box((0,-.365,.66),(1.3,.02,.50),w); a.box((0,0,1.03),(1.62,.84,.05),INOX()); d.box((0,.05,1.30),(1.40,.60,.46),mat('Kính quầy','#DCE8E2',.08,'glass')) if 0 else None
    for x in (-.74,.74):
        for y in (-.36,.36): a.box((x,y,1.62),(.04,.04,1.20),w)
    awning(d,-.95,.95,2.35,.62,['#C8452E','#EFE3C4'],.20,y=0); d.push(R(math.pi)); awning(d,-.95,.95,2.35,.62,['#C8452E','#EFE3C4'],.20,y=0); d.pop(); [a.box((0,.18,1.25+.0),(1.4,.04,.42),w)]; br=mat('Bánh mì','#C98638',.7,var=.35,wearc='#E9C27A')
    for i in range(13): x=-.6+i*.10; d.lathe([(0,-.14),(.022,-.12),(.034,-.05),(.036,.0),(.034,.05),(.022,.12),(0,.14)],(x,-.05+.05*(i%2),1.10+.05*(i%3)),br,8,axis='y')
    for x in (-.5,.5): d.lathe([(.20,-.03),(.26,-.03),(.28,0),(.26,.03),(.20,.03),(.20,-.03)],(x,-.40,.28),bk,20,axis='y'); d.lathe([(.20,-.03),(.26,-.03),(.28,0),(.26,.03),(.20,.03),(.20,-.03)],(x,.40,.28),bk,20,axis='y'); [d.cyl((x-.2*math.cos(t),-.40,.28-.2*math.sin(t)),(x+.2*math.cos(t),-.40,.28+.2*math.sin(t)),.008,n=5,m=INOX()) for t in (0,1.05,2.1)]
    d.lathe([(0,.10),(.10,.04),(.12,0)],(0,-.1,2.02),LAMP(10),12); tx=text('BÁNH MÌ',.26,mat('Chữ đỏ đậm','#9E2B1C',.5,grime=0),(0,-.385,.66),0,.008,S); P['xe bánh mì']=group('xe bánh mì',a.build('quầy',S,.012),d.build('quầy chi tiết',S),tx)
    # ---- dù quán
    for nm,cs in (('dù đỏ',['#B8402C','#E9DCC0']),('dù lục',['#2F6A57','#E9DCC0'])):
        d=MB(12); n=8
        for i in range(n): t0,t1=TAU*i/n,TAU*(i+1)/n; m=mat('Bạt '+cs[i%2],cs[i%2],.85,var=.14,grime=.3); f=lambda u,v,t0=t0,t1=t1:((V((math.cos(t0),math.sin(t0),0)).lerp(V((math.cos(t1),math.sin(t1),0)),u))*(1.45*v)+V((0,0,2.62-.50*v**1.15-.05*math.sin(math.pi*u)*v))); d.grid(f,4,5,m,var=.5); d.grid(lambda u,v:f(u,v)-V((0,0,.012)),4,5,m,flip=True,var=.3); g=lambda u,v:f(u,1)-V((0,0,v*(.15+.06*math.sin(math.pi*u)))); d.grid(g,4,1,m,flip=True,var=.5); d.grid(lambda u,v:g(u,v)*.997,4,1,m,var=.4)
        d.cyl((0,0,0),(0,0,2.75),.025,n=8,m=mat('Cán gỗ','#8A6238',.6)); d.lathe([(0,0),(.26,0),(.24,.09),(.05,.11),(0,.11)],(0,0,0),CONC(),14); P[nm]=d.build(nm,S)
    # ---- cột điện: thân bê tông vuông thuôn, sứ, hộp, loa phường
    a=MB(13); d=MB(14); c=CONC(); a.box((0,0,4.4),(.34,.30,8.8),c,tp=.56); [a.box((0,0,z),(.20,.36,.10),mat('Sơn cột','#D9D2C0' if i%2 else '#2E2E2C',.8)) if 0 else None for i,z in enumerate((.6,.9))]
    for z,w in ((8.2,1.9),(7.5,1.6)): a.box((0,-.14,z),(w,.10,.10),mat('Xà sắt','#6E736E',.6,'metal_paint',rust=.6)); [d.lathe([(0,0),(.035,0),(.05,.03),(.03,.05),(.05,.08),(.03,.10),(.02,.14),(0,.14)],(w*(q-.5)*.92,-.14,z+.05),mat('Sứ cách điện','#8A4A2A',.25),10) for q in (0,.33,.67,1)]
    a.box((0,-.24,3.2),(.42,.22,.62),mat('Tủ điện','#8C9A94',.5,'metal_paint',rust=.4)); a.box((0,-.24,5.9),(.55,.30,.42),mat('Tủ cáp','#2C302F',.6)); lo=mat('Loa','#A9ACA4',.5,'metal_paint',rust=.3)
    for an,z in ((.5,6.6),(-2.2,6.75)): a.push(T(0,0,z)@R(an)@R(.12,'Y')); a.lathe([(.03,.10),(.05,.14),(.07,.22),(.11,.34),(.19,.46),(.20,.47),(.185,.465),(.10,.34),(.05,.22),(0,.2)],(0,0,0),lo,18,axis='x'); a.cyl((0,0,0),(.14,0,0),.05,n=10,m=lo); a.pop()
    rr=random.Random(2)
    for k in range(5): R_=.20+.05*k; d.tube([(math.cos(t)*R_*.8+.05*math.sin(3*t+k),-.30-.02*k,5.1+math.sin(t)*R_*(1+.1*math.sin(2*t+k))) for t in [TAU*j/22 for j in range(23)]],.011,mat('Dây điện','#1E1E1D',.7,grime=0),5,cap=False)
    a.tube([(0,-.12,6.95),(0,-.5,7.35),(0,-1.5,7.62),(0,-2.05,7.60)],.032,paint('#6E736E'),8); a.box((0,-2.28,7.57),(.24,.62,.12),paint('#7A807A'),tp=.8); a.box((0,-2.30,7.50),(.18,.46,.03),LAMP(1.2))
    P['cột điện']=group('cột điện',a.build('cột',S,.015),d.build('cột chi tiết',S))
    # ---- đèn đường đốt tre, đèn pha sân
    a=MB(15); g=paint('#24413A',.45); [a.cyl((0,0,z),(0,0,z+.62),.052,.050,10,g) or a.lathe([(.05,-.02),(.066,0),(.05,.02)],(0,0,z+.62),g,10) for z in [.25+i*.64 for i in range(6)]]; a.lathe([(0,0),(.17,0),(.17,.08),(.10,.16),(.075,.28),(0,.28)],(0,0,0),g,12); a.tube([(0,0,4.05),(0,0,4.3),(.12,0,4.55),(.38,0,4.62),(.58,0,4.5)],.026,g,8); a.lathe([(0,.16),(.05,.15),(.11,.08),(.26,0),(.25,-.01),(0,.05)],(.58,0,4.32),g,18); a.lathe([(0,.02),(.09,0),(.075,-.08),(0,-.12)],(.58,0,4.34),LAMP(9),12); P['đèn phố']=a.build('đèn phố',S,0)
    a=MB(16); d=MB(17); g=paint('#22302F',.45); a.lathe([(0,0),(.24,0),(.24,.12),(.16,.2),(.13,.5),(0,.5)],(0,0,0),g,14); a.cyl((0,0,.3),(0,0,7.2),.085,.055,12,g); a.box((0,-.02,7.22),(1.35,.10,.12),g); [(a.push(T(q,-.16,7.28)@R(-.62,'X')),a.box((0,0,0),(.52,.12,.36),g),a.box((0,-.065,0),(.46,.015,.30),LAMP(7)),a.pop()) for q in (-.40,.40)]; P['đèn pha']=a.build('đèn pha',S,.012)
    # ---- ghế cầu thủ, thùng đá, khăn, bình nước
    a=MB(18); d=MB(19); wo=mat('Gỗ ghế','#B07A45',.5,'wood',gx=1.2,gy=12,gz=12); fe=paint('#24413A',.4); [a.box((0,-.20+.135*i,.46),(1.9,.115,.045),wo) for i in range(4)]; [(a.push(T(0,.28+.03*i,.66+.15*i)@R(-.16,'X')),a.box((0,0,0),(1.9,.035,.115),wo),a.pop()) for i in range(3)]
    for x in (-.75,.75): d.tube([(x,-.26,0),(x,-.24,.42),(x,.20,.43),(x,.30,.70),(x,.36,1.06)],.026,fe,8); d.tube([(x,.20,.43),(x,.34,.0)],.026,fe,8)
    tw=mat('Khăn','#E9E2D0',.95,var=.1); d.grid(lambda u,v:(.45+.34*u,-.30+.62*v,.49+.012*math.sin(u*14)+(.0 if v>.1 else -.6*(.1-v))),8,10,tw); tl=mat('Thùng đá','#C4573A',.45,var=.06,wear=.3); wh=mat('Nắp thùng','#E4E0D2',.5,var=.06); a.box((-1.55,0,.22),(.62,.42,.42),tl,tp=1.06); a.box((-1.55,0,.46),(.68,.48,.08),wh); d.tube([(-1.87,-.12,.34),(-1.92,-.12,.46),(-1.92,.12,.46),(-1.87,.12,.34)],.014,wh,6); bt=mat('Bình nước','#3E8E9A',.3); [d.lathe([(0,0),(.04,0),(.042,.14),(.03,.18),(.018,.2),(.018,.23),(0,.23)],(x,-.05,.485),bt,12) for x in (-.5,-.38)]
    P['ghế sân']=group('ghế sân',a.build('ghế gỗ',S,.010),d.build('ghế chi tiết',S))
    # ---- ghế khán đài: khung sắt, đan nhựa giả mây
    for nm,c in (('ghế mây xanh','#2E6E8E'),('ghế mây kem','#D9C79A'),('ghế mây đỏ','#A8402F')):
        d=MB(20); a=MB(21); m=mat('Mây nhựa '+c,c,.5,var=.25,grime=.45); fe=paint('#1F2A2A',.45)
        seat=lambda u,v:(-.22+.44*u,-.20+.42*v,.42-.035*math.sin(math.pi*u)*math.sin(math.pi*v)); back=lambda u,v:(-.22+.44*u,.23+.05*v+.05*math.sin(math.pi*u),.46+.42*v+.04*math.sin(math.pi*u)*v)
        if NHE:
            for f,dz in ((seat,(0,0,-.012)),(back,(0,.014,0))):
                for i in range(5): u0,u1=(i+.05)/5,(i+.95)/5; d.grid(lambda u,v:V(f(u0+(u1-u0)*u,v)),1,2,m)
                d.grid(lambda u,v:V(f(u,v))+V(dz),2,2,m,flip=True)
            d.tube([back(0,0),back(0,1),back(.5,1.03),back(1,1),back(1,0)],.016,fe,3); d.tube([seat(0,1),seat(0,0),seat(1,0),seat(1,1)],.016,fe,3); [d.cyl(seat(x,y),(-.20+.40*x,-.19+.40*y,0),.014,n=3,m=fe) for x in (0,1) for y in (0,1)]; P[nm]=d.build(nm,S); continue
        for f,nn in ((seat,9),(back,9)):
            for i in range(nn): u0,u1=(i+.06)/nn,(i+.94)/nn; d.grid(lambda u,v:V(f(u0+(u1-u0)*u,v))+V((0,0,0)),1,8,m); d.grid(lambda u,v:V(f(u0+(u1-u0)*u,v))-V((0,.004,.006)),1,8,m,flip=True)
            for j in range(0,nn,2): v0,v1=(j+.1)/nn,(j+.9)/nn; d.grid(lambda u,v:V(f(u,v0+(v1-v0)*v))+V((0,-.004 if f is back else 0,.005)),8,1,m)
        d.tube([back(0,0),back(0,.5),back(0,1),back(.25,1.02),back(.5,1.03),back(.75,1.02),back(1,1),back(1,.5),back(1,0),seat(1,1),seat(1,0),seat(0,0),seat(0,1),back(0,0)],.014,fe,6); [d.cyl(seat(x,y),(-.20+.40*x,-.19+.40*y,0),.013,n=6,m=fe) for x in (0,1) for y in (0,1)]; P[nm]=d.build(nm,S)
    # ---- chum nước, thúng hoa quả, gánh hàng, lồng chim, diều
    d=MB(22); m=mat('Sành','#6B4630',.45,var=.2,grime=.6); d.lathe([(0,0),(.20,0),(.34,.22),(.40,.48),(.36,.70),(.27,.80),(.30,.84),(.27,.85),(.24,.78),(0,.70)],(0,0,0),m,22); P['chum']=d.build('chum nước',S)
    d=MB(23); bb=mat('Mây tre','#B98F56',.75,'wood',gz=12); d.lathe([(0,0),(.24,0),(.34,.17),(.33,.18),(.22,.03),(0,.03)],(0,0,0),bb,18); fr=[('#D9602F',.05),('#E3A93C',.055),('#7DA05A',.05),('#B8342A',.045)]
    for i in range(0,46,2 if NHE else 1): a_=i*2.4; q=.27*math.sqrt(i%23/23); c,r_=fr[(i//6)%4]; r_*=1.35 if NHE else 1; d.lathe([(0,-r_),(r_,0),(0,r_)] if NHE else [(0,-r_),(r_*.75,-r_*.66),(r_,0),(r_*.75,r_*.66),(0,r_)],(math.cos(a_)*q,math.sin(a_)*q,.14+.07*(1-(q/.27)**2)+(.06 if i>23 else 0)),mat('Quả '+c,c,.45,var=.2,grime=.2),8)
    P['thúng quả']=d.build('thúng quả',S)
    d=MB(24); wo=mat('Lồng tre','#A87C45',.6); [d.tube([(math.cos(t)*.15,math.sin(t)*.15,0),(math.cos(t)*.17,math.sin(t)*.17,.2),(math.cos(t)*.12,math.sin(t)*.12,.34),(0,0,.40)],.0045,wo,4,cap=False) for t in [TAU*i/16 for i in range(16)]]; [d.lathe([(r_-.006,z),(r_+.006,z),(r_+.006,z+.01),(r_-.006,z+.01)],(0,0,0),wo,18) for r_,z in ((.15,0),(.17,.2))]; d.lathe([(0,0),(.15,0),(.15,.02),(0,.02)],(0,0,-.01),wo,18); d.cyl((0,0,.40),(0,0,.52),.005,n=4,m=wo); P['lồng chim']=d.build('lồng chim',S)
    d=MB(25); r1,r2=mat('Diều đỏ','#C33A2B',.8,emit=.12,grime=0),mat('Diều vàng','#E9B83E',.8,emit=.12,grime=0); d.add([(-1.3,0,0),(0,0,.42),(1.3,0,0),(.45,0,-.12),(0,0,-.5),(-.45,0,-.12)],[(0,5,1),(1,3,2)],r1); d.add([(-.45,0,-.12),(0,0,-.5),(.45,0,-.12),(0,0,.42)],[(0,1,2,3)],r2); d.add([(-1.3,0.01,0),(0,0.01,.42),(1.3,0.01,0),(.45,0.01,-.12),(0,0.01,-.5),(-.45,0.01,-.12)],[(1,5,0),(2,3,1),(1,3,4,5)],r1); [d.grid(lambda u,v,sx=sx:(sx*(.1+.5*v)+.06*u,.02*math.sin(v*8),-.5-1.5*v+.12*math.sin(v*9+sx)),1,10,r2) for sx in (-1,1)]; P['diều']=d.build('diều',S)
    return P
def wires(col,pts,n=5,seed=1,name='dây điện',sag=.9):
    """bó dây giữa các cột, võng không đều"""
    d=MB(seed); m=mat('Dây điện','#1E1E1D',.7,grime=0); r=random.Random(seed)
    for p,q in zip(pts[:-1],pts[1:]):
        p,q=V(p),V(q)
        for k in range(n): z=8.28-.0 if k<3 else 7.58-.62*(k-3)*r.random(); ox=(k-1)*.55 if k<3 else (k-4)*.3; a=p+V((ox,-.14,z)); b=q+V((ox,-.14,z)); s_=sag*(.45+.8*r.random()); d.tube([a.lerp(b,t)-V((0,0,s_*4*t*(1-t))) for t in [i/14 for i in range(15)]],.012 if k<3 else .018,m,4,cap=False)
    return d.build(name,col)
