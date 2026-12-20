"""Những nơi lớn quanh sân: biệt thự góc phố, đình làng, khu tập thể, phố cũ phía tây, nhà nền xa, núi."""
from houses import *
def hip(d,x0,x1,y0,y1,z0,zr,rl,m,cols,rows,lift=0,ov=0,curve=.0):
    """mái bốn mặt; rl = nửa chiều dài nóc; lift = góc mái cong vút"""
    cx,cy=(x0+x1)/2,(y0+y1)/2; W,D=(x1-x0)/2,(y1-y0)/2
    def side(ax,ay,bx,by,ra,rb):
        def f(u,v):
            e=V((ax+(bx-ax)*u,ay+(by-ay)*u,z0)); r_=V((ra+(rb-ra)*u,cy,zr)); p=r_.lerp(e,v); p.z-=curve*math.sin(math.pi*v)
            k=abs(2*u-1)**5*v**3; p.z+=lift*k; o=(e-V((cx,cy,z0))); p.x+=o.x/W*ov*k if W else 0; p.y+=o.y/D*ov*k; return p
        return f
    tiles(d,side(x0,y0,x1,y0,cx-rl,cx+rl),cols,rows,m); tiles(d,side(x1,y1,x0,y1,cx+rl,cx-rl),cols,rows,m); n2=max(6,int(cols*D/W)); tiles(d,side(x0,y1,x0,y0,cx-rl,cx-rl),n2,rows,m); tiles(d,side(x1,y0,x1,y1,cx+rl,cx+rl),n2,rows,m)
    return side
def hip_ridges(a,x0,x1,y0,y1,z0,zr,rl,m,lift=0,ov=0,curve=0,r=.10,end=None):
    cx,cy=(x0+x1)/2,(y0+y1)/2; a.box((cx,cy,zr+.08),(2*rl+.3,.30,.34),m)
    for sx in (-1,1):
        for sy in (-1,1):
            P=[]
            for i in range(13): v=i/12; p=V((cx+sx*rl,cy,zr)).lerp(V((x1 if sx>0 else x0,y1 if sy>0 else y0,z0)),v); p.z+=-curve*math.sin(math.pi*v)+lift*v**3+.06; p.x+=sx*ov*v**3; p.y+=sy*ov*v**3; P.append(p)
            if end: q=P[-1]; P+=[q+V((sx*.16,sy*.16,.10)),q+V((sx*.27,sy*.27,.28)),q+V((sx*.27,sy*.27,.46))]
            a.tube(P,[r]*13+([r*.8,r*.5,r*.2] if end else []),m,8)
def villa(col,loc,rz=0):
    """biệt thự kiểu Pháp ở góc phố: vôi vàng, cửa chớp xanh, mái ngói"""
    w=12.6; dep=10; h=House('Biệt thự',w,dep,loc,rz,31); a,d=h.a,h.d; c=plaster('#E3AC45',streak=.36,peel=.26); cr=plaster('#F0E6CE',streak=.2,peel=.08); G=paint('#2C6352'); te=mat('Ngói vảy','#A9482A',.8,'tile')
    up=[(1.2,2.4),(3.2,4.4),(8.2,9.4),(10.2,11.4)]; body(a,w,dep,9.0,[(5.1,7.5,.9,4.0)]+[(x,y,1.5,3.9) for x,y in up]+[(x,y,5.5,7.9) for x,y in up]+[(5.3,7.3,5.1,8.0)],c,.3); a.box((w/2,dep/2,.45),(w+.3,dep+.3,.9),plaster('#B9AB92',streak=.5,peel=.1))
    for x0,x1 in up:
        for z in (1.5,5.5): glassin(d,x0,z,1.2,2.4,.2,1.3 if (x0,z) in ((3.2,1.5),(10.2,5.5)) else 0,'#EDE2C8'); frame(a,x0,z,1.2,2.4,paint('#EFE8D6'),.14,.07,1,2); o=(x0>6)*.15; shutter(d,x0-.60,z,.58,2.4,G,ang=o); shutter(d,x0+1.22,z,.58,2.4,G,hinge=1,ang=-.2 if x0<2 else 0); a.box((x0+.6,-.06,z+2.56),(1.7,.2,.16),cr); a.box((x0+.6,-.05,z-.10),(1.5,.18,.12),cr); a.box((x0+.6,-.05,z+2.76),(.26,.12,.26),cr)
    for q in (.22,4.75,7.85,w-.22): a.box((q,-.06,4.95),(.44,.12,8.1),cr); [a.box((q,-.09,1.2+k*.62),(.50,.16,.50),cr) for k in range(13)] if q in (.22,w-.22) else None
    mould(a,0,w,4.6,0,cr,.2,.16); mould(a,0,w,8.8,0,cr,.3,.3); 
    # hiên đón khách hai cột, ban công con tiện ở trên
    for q in (4.95,7.65): a.lathe([(.24,0),(.24,.18),(.17,.26),(.16,1.4),(.14,2.75),(.20,2.85),(.22,3.0)],(q,-1.9,.9),cr,16); a.box((q,-1.9,.45),(.6,.6,.9),cr)
    a.box((w/2,-1.0,4.25),(3.5,2.3,.40),cr); rail_baluster(a,d,(4.75,-2.0),(7.85,-2.0),4.45,cr,.95); rail_baluster(a,d,(4.75,-2.0),(4.75,-.1),4.45,cr,.95); rail_baluster(a,d,(7.85,-2.0),(7.85,-.1),4.45,cr,.95); [a.box((q,-2.0,4.98),(.28,.28,1.1),cr) for q in (4.75,7.85)]; [a.box((w/2,-2.0-.30*k,.78-.20*k),(3.0,.36+.02,.20),cr) for k in range(4)]; a.box((w/2,-1.0,.45),(3.3,2.2,.9),cr)
    d.box((w/2,.6,2.4),(2.4,.05,3.1),LIT()); frame(a,5.1,.9,2.4,3.1,G,.2,.1,1,1); shutter(d,5.1,.9,.6,3.0,G,y=-.02,ang=1.25); shutter(d,6.9,.9,.6,3.0,G,y=-.02,hinge=1,ang=-1.25); glassin(d,5.3,5.1,2.0,2.9,.22,0,'#EDE2C8'); frame(a,5.3,5.1,2.0,2.9,G,.16,.08,1,2); d.lathe([(0,.14),(.10,.10),(.12,-.06),(.06,-.14),(0,-.14)],(w/2,-1.0,3.6),LAMP(10),10)
    den(h,'hiên',w/2,-1.0,3.35); den(h,'phòng',w/2,.3,2.6)
    hip(d,-.7,w+.7,-.7,dep+.7,9.0,12.6,2.8,te,34,13,curve=.18); hip_ridges(a,-.7,w+.7,-.7,dep+.7,9.0,12.6,2.8,mat('Nóc ngói','#8E3B22',.8,'tile'),curve=.18)
    # cửa mái
    a.box((w/2,1.6,10.6),(1.9,2.4,1.5),c); d.box((w/2,.38,10.7),(1.0,.03,.8),GLASS()); shutter(d,w/2-.5,10.3,.48,.8,G,y=.36); shutter(d,w/2+.02,10.3,.48,.8,G,y=.36); a.prism([(w/2-1.25,11.35),(w/2+1.25,11.35),(w/2,12.15)],2.6,te); a.box((2.4,7.4,12.6),(.7,.7,1.9),c); a.box((2.4,7.4,13.6),(.9,.9,.14),cr)
    pots(h,5.0,7.6,-1.75,4.46,'g c g'); pots(h,1.0,4.4,-.9,0,'c s c'); pots(h,8.4,11.4,-.9,0,'s c c'); pipe(d,w-.1,-.10,0,8.6,'#C9A14E'); return h.done(col)
def wall(col,p0,p1,m,cap,hgt=1.5,step=3.0,iron=None,seed=1,name='tường rào',pillar=None):
    """tường rào có trụ, trên là hoa sắt hoặc ngói"""
    a,d=MB(seed),MB(seed+1); p0,p1=V((*p0,0)),V((*p1,0)); L=(p1-p0).length; rz=math.atan2((p1-p0).y,(p1-p0).x); n=max(1,round(L/step)); a.push(T(*p0)@R(rz)); d.push(T(*p0)@R(rz)); lo=hgt*.42 if iron else hgt
    a.box((L/2,0,lo/2),(L,.20,lo),m); a.box((L/2,0,lo+.04),(L+.04,.30,.09),cap)
    for i in range(n+1): q=L*i/n; a.box((q,0,(hgt+.12)/2),(.36,.36,hgt+.12),pillar or m); a.box((q,0,hgt+.16),(.46,.46,.10),cap); a.box((q,0,hgt+.30),(.30,.30,.20),cap,tp=.25)
    if iron: [rail_iron(d,(L*i/n+.18,0),(L*(i+1)/n-.18,0),lo+.06,iron,hgt-lo-.04) for i in range(n)]
    else:
        te=mat('Ngói tường','#9A4527',.8,'tile'); [tiles(d,lambda u,v,s=s:(L*u,s*(.02+.26*v),hgt+.26-.16*v),int(L/.24),2,te,.035,2) for s in (-1,1)]
    a.pop(); d.pop(); return [a.build(name,col,.02),d.build(name+' chi tiết',col)]
def dinh(col,loc,rz):
    """đình làng: nền đá ba bậc, hàng cột gỗ, mái lớn bốn góc cong"""
    w,dep=17.5,10.0; h=House('Đình',w,dep,loc,rz,41); a,d=h.a,h.d; st=mat('Đá xanh','#8E9188',.85,'plaster',streak=.4,peel=.2,under='#6F7468'); wd=mat('Gỗ lim','#4E2A1A',.5,'wood'); rd=mat('Gỗ sơn son','#7C2A1C',.5,'wood'); te=mat('Ngói đình','#8A4029',.88,'tile'); vo=plaster('#D9CBA8',streak=.55,peel=.2); go=mat('Vàng son','#C99A3F',.4,metal=.3)
    for k in range(3): a.box((w/2,dep/2,.60-.15-.20*k+.05),(w-1.0+.75*k,dep-1.0+.75*k,.20),st)
    a.box((w/2,dep/2,.35),(w-1.2,dep-1.2,.6),st); cols=[1.5,3.6,6.3,11.2,13.9,16.0]
    for x in cols:
        for y in (1.2,3.4,6.6,8.8): a.lathe([(.30,0),(.30,.10),(.22,.20)],(x,y,.65),st,14); a.lathe([(.17,0),(.21,.9),(.20,2.2),(.17,3.6)],(x,y,.82),wd,14)
    # vách, cửa bức bàn mở gian giữa, nội thất ấm
    d.box((w/2,6.7,2.4),(13.5,.06,3.4),mat('Vách sau','#5E2A18',.8,'wood',emit=.0)); 
    for i in range(5):
        x0,x1=cols[i]+.2,cols[i+1]-.2; 
        if i==2: d.box(((x0+x1)/2,6.6,2.3),(4.0,.05,2.8),LIT()); d.box(((x0+x1)/2,5.6,1.3),(2.4,.8,.9),rd); d.box(((x0+x1)/2,5.6,1.79),(2.6,.95,.06),go); [d.lathe([(0,0),(.10,0),(.05,.1),(.06,.3),(.12,.42),(0,.42)],((x0+x1)/2+q,5.5,1.82),go,10) for q in (-.8,0,.8)]; d.box(((x0+x1)/2,3.36,3.75),(3.6,.10,.75),rd); d.box(((x0+x1)/2,3.30,3.75),(3.2,.04,.52),go); continue
        n=max(2,round((x1-x0)/.62)); s_=(x1-x0)/n
        for k in range(n): x=x0+s_*(k+.5); a.box((x,3.4,1.45),(s_*.94,.07,1.1),wd); d.box((x,3.36,1.5),(s_*.6,.03,.5),rd); [d.cyl((x-s_*.38+j*s_*.19,3.4,2.05),(x-s_*.38+j*s_*.19,3.4,3.25),.018,n=6,m=wd) for j in range(5)]; a.box((x,3.4,3.35),(s_*.94,.07,.2),wd); d.box((x,3.75,2.2),(s_,.02,2.6),DARK())
    for y in (1.2,3.4): a.box((w/2,y,4.05),(15.2,.22,.30),wd)
    for x in cols: a.box((x,2.2,3.8),(.16,3.6,.26),wd); a.prism([(0,0),(-1.1,.40),(-1.1,.55),(0,.45)],.14,wd,axis='y') if 0 else a.box((x,.45,4.10),(.14,1.5,.16),wd,rx=-.22)
    # mái: cao bằng hai phần ba ngôi đình, diềm võng, góc vút
    kw=dict(lift=.80,ov=.40,curve=.34); hip(d,-1.0,w+1.0,-1.3,dep+1.3,3.95,9.1,5.2,te,46,20,**kw); rm=mat('Vữa nóc','#B9AB8C',.85,'plaster',streak=.6,peel=.25,under='#7E7862'); hip_ridges(a,-1.0,w+1.0,-1.3,dep+1.3,3.95,9.1,5.2,rm,r=.12,end=True,**kw); d.box((w/2,dep/2,3.9),(w+.2,dep+1.0,.06),DARK())
    a.box((w/2,dep/2,9.32),(10.9,.34,.46),rm)
    for sx in (-1,1): P=[V((w/2+sx*(5.2+.62*t),dep/2,9.40+.62*t*t)) for t in [i/6 for i in range(7)]]+[V((w/2+sx*5.74,dep/2,10.22)),V((w/2+sx*5.50,dep/2,10.20))]; a.tube(P,[.22,.20,.18,.16,.14,.12,.10,.07,.03],rm,8); [a.tube([V((w/2+sx*(.9+3.6*t),dep/2,9.60+.13*math.sin(t*9.5)+.22*(1-t)**2)) for t in [i/18 for i in range(19)]],[.07+.11*math.sin(math.pi*min(1,i/18+.12)) for i in range(19)],rm,7)]
    a.lathe([(0,-.07),(.34,-.07),(.40,0),(.34,.07),(0,.07)],(w/2,dep/2,9.95),rm,20,axis='y'); [a.box((w/2+math.cos(t)*.48,dep/2,9.95+math.sin(t)*.48),(.22,.08,.10),rm,ry=-t,tp=.3) for t in [math.pi*i/6 for i in range(7)]]
    den(h,'đình',w/2,5.0,3.1); den(h,'đình',5.0,2.4,3.3); den(h,'đình',12.5,2.4,3.3); [den(h,'hắt mái',x,-.4,.75) for x in (2.6,6.2,11.3,14.9)]; [a.box((x,-.4,.70),(.22,.22,.12),paint('#2A3230')) for x in (2.6,6.2,11.3,14.9)]
    for i,x in enumerate((7.2,8.75,10.3)): lantern(d,x,.4,3.35,['#C8452E','#D9922E','#C8452E'][i],.24,2.0)
    d.lathe([(0,0),(.42,0),(.5,.18),(.46,.5),(.30,.62),(.34,.70),(0,.66)],(w/2,-3.2,.35),mat('Đồng cũ','#5F6A52',.45,metal=.6),18); a.box((w/2,-3.2,.18),(1.1,1.1,.36),st); return h.done(col)
def tru(a,x,y,m,h=4.4,big=True):
    """trụ biểu cổng đình: bệ thắt, thân vuông có ô gờ, ô lồng đèn, búp sen trên đỉnh"""
    w=.60 if big else .46; a.box((x,y,.22),(w*1.75,w*1.75,.44),m); a.box((x,y,.52),(w*1.5,w*1.5,.18),m,tp=.86); a.box((x,y,.70),(w*1.2,w*1.2,.20),m); B=h*.66; a.box((x,y,(.78+B)/2),(w,w,B-.78),m)
    for sx,sy in ((-1,0),(1,0),(0,-1),(0,1)):
        for q in (-.36,.36): a.box((x+sx*w*.5+(q*w if sx==0 else 0),y+sy*w*.5+(q*w if sy==0 else 0),(.95+B)/2),(.05 if sx else .07,.05 if sy else .07,B-1.15),m)
        for z in (.98,B-.14): a.box((x+sx*w*.5,y+sy*w*.5,z),(.05 if sx else w*.8,.05 if sy else w*.8,.07),m)
    a.box((x,y,B+.05),(w*1.28,w*1.28,.10),m); a.box((x,y,B+.14),(w*1.5,w*1.5,.08),m); a.box((x,y,B+.50),(w*.98,w*.98,.66),m); [a.box((x+sx*w*.5,y+sy*w*.5,B+.50),(.02 if sx else w*.52,.02 if sy else w*.52,.40),mat('Ô sứ','#5E7F86',.35,var=.2)) for sx,sy in ((-1,0),(1,0),(0,-1),(0,1))]
    a.box((x,y,B+.87),(w*1.55,w*1.55,.09),m); a.box((x,y,B+.97),(w*1.2,w*1.2,.12),m,tp=.7); a.lathe([(w*.34,0),(w*.46,.10),(w*.50,.22),(w*.40,.40),(w*.20,.56),(w*.04,.66),(0,.67)],(x,y,B+1.02),m,12)
def tapthe(col,loc,rz):
    """khu tập thể năm tầng: mỗi nhà cơi nới một kiểu"""
    n=9; b=3.5; w=n*b+3.4; fl=3.15; h=House('Tập thể',w,9,loc,rz,51); a,d=h.a,h.d; c=plaster('#D9B25C',streak=.62,peel=.36,under='#B7A27C'); cr=plaster('#CFC3A6',streak=.6); G=paint('#3F6F60'); Bx=[i*b+(3.4 if i>=4 else 0) for i in range(n)]
    holes=[]; [holes.append((x+.5,x+b-.5,.7+k*fl,2.75+k*fl)) for k in range(5) for x in Bx]; [holes.append((4*b+.7,4*b+2.7,1.6+k*fl,3.4+k*fl)) for k in range(4)]; holes.append((4*b+.9,4*b+2.5,0,2.4)); body(a,w,9,16.2,holes,c,.35)
    # chữ cái = kiểu ô: x lồng sắt, t tôn che, k xây kín cửa kính, c ban công cây, o để trống cửa chớp, g gạch thoáng
    plan=['ktcxktocx','xcotgxktc','cxkxcotxg','ogxctkxco','xtcokxgct']; cols=['#7E9FA6','#C98468','#9DBF9A','#E9E2D0','#5C7F8A','#B9604A']
    for k in range(5):
        for i,x in enumerate(Bx):
            z=.7+k*fl; q=plan[k][i]; H=2.05; gl=1.2 if (i*3+k*5)%7==2 else 0; a.box((x+b/2,-.06,z-.2),(b,.3,.14),cr)
            if q=='x': glassin(d,x+.5,z,b-1,H,.25,gl,'#C9C2A8'); frame(a,x+.5,z,b-1,H,G,.18,.06,2,0); cage(d,x+.35,x+b-.35,z-.1,2.25,.95,paint(['#6B7F78','#8A6A50','#5E7387'][(i+k)%3]),.17); pots(h,x+.6,x+b-.6,-.5,z-.06,'cg c' if i%2 else 'g cs'); (i+k)%2 and ton(d,x+.2,x+b-.2,-1.15,0,z+2.22,z+2.45,mat('Tôn cũ','#8C8A7C',.5,'metal_paint',rust=.8),.11); (i+k)%3==0 and laundry(d,x+.6,x+b-.6,-.55,z+1.9,['#E9E2D0','#C86A4A','#6F93A8','#E4C36A'])
            elif q=='t': a.box((x+b/2,-.50,z+.45),(b-.4,1.0,1.1),mat('Ván '+cols[(i+k)%6],cols[(i+k)%6],.6,'metal_paint',rust=.5)); d.box((x+b/2,-.99,z+1.5),(b-.5,.04,1.0),GLASS()); frame(a,x+.2,z+1.0,b-.4,1.05,paint('#D9D2C0'),-1.0,.05,3,0); ton(d,x+.05,x+b-.05,-1.35,.05,z+2.1,z+2.45,mat('Tôn cam','#A8583A',.5,'metal_paint',rust=.7),.11)
            elif q=='k': p=plaster(cols[(i*2+k)%6],streak=.5); a.box((x+b/2,-.45,z+.95),(b-.15,.95,2.5),p); d.box((x+b/2,-.94,z+1.15),(b-1.1,.03,1.2),LIT() if gl else GLASS()); frame(a,x+.55,z+.55,b-1.1,1.2,paint('#E9E4D6'),-.95,.06,2,0); ac(a,d,x+b-.75,-.92,z-.1) if k%2 else None
            elif q=='c': glassin(d,x+.5,z,b-1,H,.25,gl,'#D9CDA8'); frame(a,x+.5,z,b-1,H,G,.18,.06,2,0); balcony(a,d,x+.2,x+b-.2,z-.12,1.0,c,['iron','kin','bar'][k%3],G if k%3!=1 else cr); pots(h,x+.4,x+b-.4,-.75,z-.10+(.95 if k%3==1 else 0),'gcgsc' if i%2 else 'c grg')
            elif q=='o': glassin(d,x+.5,z,b-1,H,.25,gl,'#C9C2A8'); frame(a,x+.5,z,b-1,H,G,.18,.06,1,1); shutter(d,x-.05,z,.54,H,G,ang=.15); shutter(d,x+b-.49,z,.54,H,G,hinge=1,ang=-.3)
            else: breeze(d,x+.5,x+b-.5,z,z+H,.05,cr,.34,2); d.box((x+b/2,.30,z+1),(b-1,.02,2),DARK())
    for k in range(4): breeze(d,4*b+.7,4*b+2.7,1.6+k*fl,3.4+k*fl,.1,cr,.33,0); den(h,'cầu thang',4*b+1.7,.28,2.6+k*fl)
    mould(a,0,w,16.0,0,cr,.3,.3); h.text('C4',1.15,mat('Sơn số nhà','#8E2F22',.8,grime=.4),4*b+1.7,-.03,14.7,.01); a.box((w/2,4.5,16.5),(w,9,.6),c)
    for i,x in enumerate((2,5.5,9.2,20.5,24,29.5)): (tank_h if i%3!=1 else tank_v)(*((a,d,x,3+(i%2)*2.5,16.8) if i%3!=1 else (a,x,4,16.8,'#4E86A8')))
    for i,x in enumerate((7.5,18,27)): ton(d,x-2.2,x+2.2,2.0,7,19.4,18.9,mat(['Tôn xanh','Tôn đỏ','Tôn xám'][i],['#5C7F8A','#9C4A36','#9BA39E'][i],.5,'metal_paint',rust=.6),.12); [a.cyl((x+sx*2,y,16.8),(x+sx*2,y,19.1),.05,n=6,m=paint(IRON)) for sx in (-1,1) for y in (2.2,6.8)]; pots(h,x-2,x+2,2.6,16.8,'gc gcg')
    laundry(d,10.5,14.5,1.6,18.6,['#E9E2D0','#C86A4A','#E9E2D0','#4E86A8','#E4C36A','#E9E2D0']); [a.cyl((q,1.6,16.8),(q,1.6,18.65),.03,n=6,m=paint(IRON)) for q in (10.5,14.5)]; [dish(a,d,x,1.2,16.8) for x in (16.4,32)]; pipe(d,4*b+.2,-.06,0,16); pipe(d,4*b+3.2,-.06,0,16,'#A8A08E'); return h.done(col)
def lowhouse(col,name,loc,rz,w,dep,hh,wallc,doorc,seed,two=False,roof='#A9482A',door='gỗ',sign=None,porch=True):
    """nhà cổ thấp mái ngói: phố cũ phía tây"""
    h=House(name,w,dep,loc,rz,seed); a,d=h.a,h.d; c=plaster(wallc,streak=.45,peel=.34,under='#B78A58'); wd=mat('Gỗ '+doorc,doorc,.6,'wood') if door=='gỗ' else paint(doorc); te=mat('Ngói '+roof,roof,.8,'tile'); H=hh+(2.5 if two else 0); holes=[(.35,w-.35,0,2.6)]; ups=[]
    if two: n=2 if w<5 else 3; ups=[(w*(i+.5)/n-.5,w*(i+.5)/n+.5) for i in range(n)]; holes+=[(p,q,hh+.55,hh+2.0) for p,q in ups]
    body(a,w,dep,H,holes,c,.35); n=round((w-.7)/.62); s_=(w-.7)/n; d.box((w/2,.9,1.3),(w-.7,.02,2.6),DARK()); opn={n//2,n//2-1}
    for i in range(n):
        x=.35+s_*(i+.5)
        if i in opn: continue
        a.box((x,.22,.55),(s_*.95,.06,1.1),wd); [d.box((x,.20,1.15+.14*j),(s_*.85,.015,.11),wd,rx=.6) for j in range(9)]; a.box((x,.22,2.45),(s_*.95,.06,.2),wd); [a.box((x+q*s_*.45,.22,1.3),(.05,.07,2.6),wd) for q in (-1,1)]
    den(h,'nhà cổ',w/2,.62,2.15); porch and den(h,'hiên nhỏ',w*.5,-.8,2.45)
    for p,q in ups: glassin(d,p,hh+.55,1.0,1.45,.2,1.2 if p<1 else 0); frame(a,p,hh+.55,1.0,1.45,wd,.12,.06,1,0); shutter(d,p-.5,hh+.55,.48,1.45,wd,ang=.1); shutter(d,q+.02,hh+.55,.48,1.45,wd,hinge=1,ang=-.1)
    cols=int(w/.24); tiles(d,lambda u,v:(-.15+(w+.3)*u,dep*.45-(dep*.45+.55)*v,H+dep*.45*.52+.15-(dep*.45+.55)*.52*v-.06*math.sin(math.pi*v)),cols,10,te); tiles(d,lambda u,v:(-.15+(w+.3)*u,dep*.45+(dep*.55+.4)*v,H+dep*.45*.52+.15-(dep*.55+.4)*.44*v),cols,8,te); a.add([(0.01,0,H),(0.01,dep,H),(0.01,dep*.45,H+dep*.45*.52)],[(2,1,0)],c); a.add([(w-.01,0,H),(w-.01,dep,H),(w-.01,dep*.45,H+dep*.45*.52)],[(0,1,2)],c); nc=plaster('#C2B08E',streak=.6); a.box((w/2,dep*.45,H+dep*.45*.52+.24),(w+.35,.30,.24),nc); [a.box((q,dep*.45,H+dep*.45*.52+.44),(.5,.32,.34),nc,tp=.55) for q in (-.05,w+.05)]; [a.box((q,dep*.24,H+dep*.25*.52+.12),(.16,dep*.52,.18),nc,rx=.48) for q in (-.02,w+.02)]
    if porch: tiles(d,lambda u,v:(-.1+(w+.2)*u,.02-1.5*v,3.35-.66*v),cols,5,te); a.box((w/2,-1.46,2.66),(w+.2,.09,.12),wd); [a.cyl((q,-1.35,0),(q,-1.35,2.66),.07,n=9,m=wd) for q in (.2,w/2,w-.2)]
    if sign: a.box((w/2,-1.55 if porch else -.08,2.95),(len(sign)*.26+.4,.06,.46),mat('Bảng gỗ','#3A2418',.6,'wood')); h.text(sign,.32,mat('Chữ kem','#F2E6C6',.5,emit=.2,grime=0),w/2,-1.59 if porch else -.12,2.95,.015)
    return h
def back_row(col,x0,x1,y,seed,rz=0,mx=5,ox=0,oy=0,name='phố xa'):
    """dãy nhà nền phía xa: khối đơn giản nhưng cao thấp, màu và đồ trên mái khác nhau"""
    XA[0]=1; a=MB(seed); d=MB(seed+1); r=a.r; pal=['#E0B050','#D9C9A4','#B9CDB0','#C98468','#E6D6A8','#8FB0BA','#E8E0D0','#D59A5A','#BFA58A','#A9BF9A']; M_=R(rz); a.push(T(ox,oy,0)@M_); d.push(T(ox,oy,0)@M_); x=x0; last=None; dk=mat('Cửa xa','#2E3B42',.3,var=.3,grime=0); lt=LIT()
    while x<x1:
        w=3.4+2.6*r.random(); fl=2+int(r.random()**1.4*(mx-1)); hh=3.3+fl*3.15; i=int(r.random()*len(pal)); i=(i+1)%len(pal) if i==last else i; last=i; c=mat('Tường xa '+pal[i],pal[i],.9,'plaster',streak=.22,peel=0,flat=1); yy=y+r.random()*1.6; a.box((x+w/2,yy+5,hh/2-.2),(w,10,hh+.4),c,var=.3+.4*r.random())
        st=int(r.random()*4)
        for k in range(fl):
            z=3.6+k*3.15
            if st==0: a.box((x+w/2,yy-.35,z-.2),(w,.75,.16),c); a.box((x+w/2,yy-.68,z+.2),(w*.95,.08,.75),c); d.box((x+w/2,yy-.01,z+1.0),(w*.72,.05,2.0),dk if r.random()>.14 else lt)
            elif st==1: [d.box((x+w*q,yy-.01,z+.95),(w*.24,.05,1.5),dk if r.random()>.16 else lt) for q in (.28,.72)]; a.box((x+w/2,yy-.1,z-.15),(w,.22,.12),c)
            elif st==2: d.box((x+w/2,yy-.01,z+.95),(w*.8,.05,1.5),dk if r.random()>.12 else lt); [a.box((x+w*(.1+.1*j),yy-.16,z+.95),(.07,.32,2.2),c) for j in range(9)]
            else: d.box((x+w*.36,yy-.01,z+1.0),(w*.36,.05,2.0),dk); a.box((x+w*.36,yy-.4,z-.1),(w*.55,.8,.14),c); a.box((x+w*.36,yy-.78,z+.32),(w*.55,.05,.8),mat('Lan can xa','#4E6660',.6)); d.box((x+w*.80,yy-.01,z+1.1),(w*.16,.05,.9),dk)
        q=r.random()
        if q<.34: cc=['#5C7F8A','#9C4A36','#9BA39E','#4F7A5E'][int(r.random()*4)]; a.box((x+w/2,yy+6,hh+1.1),(w*.8,5,2.2),c); a.box((x+w/2,yy+5.6,hh+2.5),(w*.98,7,.09),mat('Tôn xa '+cc,cc,.5,'metal_paint',rust=.5),rx=.07)
        elif q<.55: te=mat('Ngói xa','#9E4A2C',.85,'tile'); a.prism([(x-.15,hh),(x+w+.15,hh),(x+w/2,hh+1.7)],10.2,te) if 0 else (a.push(T(0,yy-.2,hh)),a.prism([(x-.15,0),(x+w+.15,0),(x+w/2,1.6)],10.4,te),a.pop())
        else: a.box((x+w/2,yy+.1,hh+.4),(w,.2,.8),c)
        if q>.30: tank_h(a,d,x+w*.5,yy+3.2,hh,.5) if r.random()<.6 else tank_v(a,x+w*.4,yy+3,hh,['#4E86A8','#B9B7AA'][int(r.random()*2)])
        x+=w+.03 if r.random()<.9 else w+1.6
    XA[0]=0; a.pop(); d.pop(); return [a.build(name,col,0),d.build(name+' cửa',col)]
def karst(col):
    """núi đá vôi xa: nhiều lớp bóng núi dựng đứng, nhòa dần theo khoảng cách (trong game là vài tấm phẳng, rất nhẹ)"""
    out=[]
    def layer(R_,a0,a1,h,seed,lo,hi,warm,n_pk,w0=.045,w1=.075,rough=1.0,z0=0):
        r=random.Random(seed); pk=[(a0+(a1-a0)*(i+.15+.7*r.random())/n_pk,h*(.36+.64*r.random()**1.5),w0+w1*r.random(),2.0+1.5*r.random(),r.random()*9) for i in range(n_pk)]; pk+=[(c+w*(.9+.5*r.random())*(1 if r.random()<.5 else -1),hh*(.35+.3*r.random()),w*.6,2.2,s_+3) for c,hh,w,p,s_ in pk[:]]; sh=r.random()*90
        def H(a):
            v=h*.10*(1+noise.noise((a*14+sh,0,0)))
            for c,hh,w,p,s_ in pk:
                q=(a-c)/(w*(1+.35*(a>c)*math.sin(s_))); e=hh*math.exp(-abs(q)**p)*(1+rough*(.16*noise.noise((a*38+s_,1,0))+.08*noise.noise((a*120+s_,2,0))+.04*noise.noise((a*330+s_,5,0)))); v=max(v,e) if v>e*.9 or e>v else v
            return v+h*.016*noise.noise((a*420+sh,3,0))
        m,n,o_=new_mat(f'Núi {seed}'); z=n('SeparateXYZ',{0:n('NewGeometry').outputs['Position']}).outputs[2]; va=n('Attribute',attribute_name='var').outputs['Fac']; no=n('TexNoise',{'Vector':n('VectorMath',{0:n('NewGeometry').outputs['Position'],1:(.05,.05,.016)},operation='MULTIPLY').outputs[0],'Scale':1.0,'Detail':6,'Roughness':.65}).outputs['Fac']; t_=n('MapRange',{0:z,1:0,2:h*.62,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0]; c=n.mix(t_,hexc(lo),hexc(hi)); lit=n.math('MULTIPLY',n.math('MULTIPLY',n.math('ADD',va,n.math('MULTIPLY',n.math('SUBTRACT',no,.5),1.5),clamp=True),t_),.55); c=n.mix(lit,c,hexc(warm)); c=n.mix(n.math('MULTIPLY',n.math('MULTIPLY',n.ramp(no,[(.50,(0,0,0)),(.62,(1,1,1))]),t_),.22),c,shade(hi,.72)); e=n('Emission',{'Color':c,'Strength':1.0}); n.link(e.outputs[0],o_.inputs[0])
        d=MB(seed); N_=int((a1-a0)*520); hs=[H(a0+(a1-a0)*i/N_) for i in range(N_+1)]; hs=[sum(hs[max(0,i-1):i+2])/len(hs[max(0,i-1):i+2]) for i in range(N_+1)]
        for i in range(N_):
            A_,B_=a0+(a1-a0)*i/N_,a0+(a1-a0)*(i+1)/N_; p=lambda a,z:(R_*math.sin(a),R_*math.cos(a),z); sl=(hs[min(N_,i+3)]-hs[max(0,i-3)])/(R_*(B_-A_)*6); d.add([p(A_,-6),p(B_,-6),p(B_,hs[i+1]),p(A_,hs[i])],[(0,1,2,3)],m,var=max(0,min(1,.35+sl*.35)))
        out.append(d.build(f'núi đá vôi {seed}',col))
    layer(1500,-1.25,1.75,190,3,'#E9C6BC','#CDBBD0','#F0D3C6',15); layer(1000,-1.15,1.70,112,8,'#E6C1B7','#B9A9C6','#EFCBB8',12); layer(700,-1.1,-.22,60,14,'#E3BDB2','#A597B8','#EBC0AA',4); layer(720,.34,1.6,66,19,'#E3BDB2','#A597B8','#EBC0AA',5)
    for R_,h,s_,lo,hi,wm,np_ in ((430,15,31,'#DDB9A8','#A79D96','#DDB08C',60),(300,12,32,'#CDAE97','#8C9078','#C9A878',70),(205,10,33,'#A99A7C','#73804F','#B7A05C',80)): layer(R_,-1.5,1.9,h,s_,lo,hi,wm,np_,.010,.020,2.2)
    return out
