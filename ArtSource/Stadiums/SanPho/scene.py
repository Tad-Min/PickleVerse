"""Ghép cả khu phố. Chạy: blender --background --python scene.py"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy,math,random,time,json
t0=time.time()
bpy.ops.wm.read_factory_settings(use_empty=True)
from kit import *; import arch,houses,places,ground,flora,props,sky,studio
from places import *
ROOT='D:/Github/PickleVerse/'
L=flora.lib(); P=props.lib(); C=lambda n:coll(n); ALL={}
def keep(n,o): ALL.setdefault(n,[]).extend(o); return o
# ---------------- sân đấu giữ nguyên từ file gốc của game
c=C('Sân đấu (giữ nguyên)')
with bpy.data.libraries.load(ROOT+'ArtSource/ArtDirection/ProfessionalStadium_ArtDirection.blend') as (a,b): b.objects=[n for n in a.objects if n.startswith('Court_Regulation') or n.startswith('PortableNet')]
for o in b.objects: c.objects.link(o)
bpy.context.view_layer.update()
for o in b.objects: mw=o.matrix_world.copy(); o.parent=None; o.matrix_world=mw; o.location.z=.45; print('SÂN',o.name,[round(v,2) for v in o.location],[round(v,2) for v in o.scale])
TX=ROOT+'My project/Assets/EnvironmentContent/SunsetDistrict/Textures/'
for i in bpy.data.images:
    if i.name.startswith('SD_'): i.filepath=TX+i.name.split('.png')[0]+'.png'; i.reload()
for o in b.objects: # màu sân như trong game: viền xanh cổ vịt, lòng sân xanh lam
    if o.name.startswith('Court'):
        me=o.data; at=me.color_attributes['Col']
        for p in me.polygons:
            for li in p.loop_indices:
                q=at.data[li].color
                if q[0]<.2 and q[2]<.4: at.data[li].color=hexc('#4F9096') if p.normal.z>.5 else hexc('#33605C')
                elif q[0]<.2: at.data[li].color=hexc('#4592BE')
# ---------------- phố
keep('dãy phố bắc',houses.build_north(C('Dãy phố bắc'))[0]); keep('biệt thự',places.villa(C('Biệt thự'),(12.4,31.0,0)))
W=C('Phố cũ tây'); H=[]
H.append(lowhouse(W,'Phố cũ 1',(-26.4,-17.5,0),math.pi/2,5.6,9,3.5,'#E0AE52','#4A2C1C',61,False,'#A9482A',sign='PHỞ')); H.append(lowhouse(W,'Phố cũ 2',(-26.7,-11.8,0),math.pi/2,4.4,9,3.4,'#8FB4B0','#3F6B5C',62,True,'#9A4226','sơn')); H.append(lowhouse(W,'Phố cũ 3',(-26.3,-7.3,0),math.pi/2,6.2,9,3.6,'#D8C9A6','#5A3320',63,False,'#B0532F',sign='TRÀ ĐÁ')); H.append(lowhouse(W,'Phố cũ 4',(-26.6,-1.0,0),math.pi/2,4.8,9,3.4,'#CC8264','#2F6A57',64,True,'#8E3F26','sơn')); H.append(lowhouse(W,'Phố cũ 5',(-26.3,3.9,0),math.pi/2,5.2,9,3.5,'#E6C879','#4A2C1C',65,False,'#A44A2C')); H.append(lowhouse(W,'Phố cũ 6',(-26.6,9.2,0),math.pi/2,5.0,9,3.6,'#B9CDB0','#6B3A24',66,True,'#9E4529'))
for i,h in enumerate(H): pots(h,.5,h.w-.5,-1.75,0.06,['c g  sc','gc  g','s c  cg','c  gs','cg  c c','g  cs'][i]); keep('phố cũ tây',h.done(W))
keep('đình',places.dinh(C('Đình làng'),(30.6,8.2,0),-math.pi/2)); S=C('Tập thể'); keep('tập thể',places.tapthe(S,(15.5,-35.5,0),math.pi))
# chợ nhỏ phía nam: mái tôn thấp, sạp hàng
K=C('Chợ'); a,d=MB(81),MB(82)
for i,(x,cc) in enumerate(((-22,'#A8583A'),(-16.4,'#5C7F8A'),(-11.6,'#9BA39E'))):
    w=5.2-.5*i; [a.cyl((x+q*w/2*.94,y,0),(x+q*w/2*.94,y,3.0+.5*(y<-31)),.06,n=7,m=paint(IRON)) for q in (-1,1) for y in (-29.2,-34)]; ton(d,x-w/2,x+w/2,-28.4,-34.6,2.95,3.7,mat('Tôn chợ '+cc,cc,.5,'metal_paint',rust=.6),.12); a.box((x,-30.4,.42),(w*.86,1.5,.84),mat('Sạp gỗ','#7A5233',.7,'wood')); a.box((x,-34.2,1.5),(w,.1,3),plaster('#C9B68E',streak=.5))
    for k in range(5): inst(P['thúng quả'],(x-w*.36+k*w*.18,-30.2+.2*(k%2),.86),k*1.3,.95,K)
keep('chợ',[a.build('chợ khung',K,.015),d.build('chợ mái',K)])
# ---------------- mặt đất, quanh sân
G=C('Mặt đất'); keep('mặt đất',ground.ground(G,L,P)); keep('ao sen',ground.pond(C('Ao sen'),22.6,27.2,-8.6,7.2,L)); V_=C('Quanh sân'); keep('rào sân',ground.barrier(V_)); keep('khán đài',ground.stands(V_,P))
B=C('Nền xa'); keep('phố xa',places.back_row(B,-74,-34,30,91)+places.back_row(B,33,78,31,92,mx=4)+places.back_row(B,-80,26,47,93,mx=3,name='phố xa 2')+places.back_row(B,34,90,50,94,mx=4)+places.back_row(B,-90,90,70,95,mx=4,name='phố xa 3')+places.back_row(B,-45,60,0,96,math.pi/2,mx=2,ox=-42)+places.back_row(B,-70,70,0,97,math.pi/2,mx=3,ox=-60)+places.back_row(B,-60,60,0,98,-math.pi/2,mx=4,ox=58)+places.back_row(B,-80,80,0,99,math.pi,mx=4,oy=-56)+places.back_row(B,22,72,0,90,math.pi,mx=3,oy=-36)+places.back_row(B,-80,-24,0,89,math.pi,mx=4,oy=-34)); keep('núi',places.karst(B))
# ---------------- cây
Tc=C('Cây'); tr=lambda k,x,y,s=1,rz=0,z=0:inst(L[k],(x,y,z),rz,s,Tc)
BX,BY=-15.2,14.5; tr('đa',BX,BY,.86,.4,.22); keep('bồn gốc đa',[ground.tree_pit(Tc,BX,BY,2.55)]); tr('phượng1',10.9,28.0,.92,1.0); tr('phượng2',-35.8,27.8,.95,2.2); tr('bàng2',-14.9,27.9,.72,.5); tr('bàng1',33.4,28.4,.95,1.4); tr('sấu1',41,28.4,1.0,.3); tr('phượng2',15.6,-19.6,.95,.8); tr('phượng1',-14.5,-19.4,.85,2.6); tr('bàng3',4.5,-28.6,.8,.2); tr('sấu2',24,-29,1.0,2); tr('bàng2',-6.5,-28.8,.75,2.1)
tr('sứ',21.0,9.6,1.15,.6); tr('sứ',20.9,-11.4,1.0,2.4); [tr(k,x,y,s,r_) for k,x,y,s,r_ in (('cau1',29.4,11.2,1.0,.3),('cau2',30.6,12.6,1.0,1.5),('cau1',28.9,13.4,.92,2.6),('cau2',29.3,-12.2,1.05,.8),('cau1',30.8,-13.0,.95,2.2),('dừa',43.5,12.5,1.15,2.4),('dừa',44.5,-11,1.05,.5),('cau1',24.2,29.9,1.0,.2),('cau2',12.0,29.5,.9,1.2))]
tr('tre',31.5,17.4,1.0,.6); tr('tre',33.6,18.6,.9,2.1); tr('tre',44,-3,1.1,1); tr('chuối',10.2,33.2,1.15,.4); tr('chuối',28.6,-16.4,1.1,1.7); tr('chuối',9.9,36,1.0,2.2); tr('đa',52,19,1.0,2); [tr('sấu%d'%(1+i%2),x,y,s,i*1.7) for i,(x,y,s) in enumerate(((-36,18,1.0),(-37,-29.5,1.05),(40,24,1.1),(38,-19,1.0),(48,-18,1.1),(-12,43.6,1.1),(3,43.8,1.0),(21,44.6,1.05),(-28,43.4,1.0),(45,44,1.1),(-46,27.5,.95),(-56,27.8,1.0),(48,28.6,1.0),(60,28.8,1.1),(-38.2,-2,.9),(33.6,62,1.1),(24.2,78,1.2)))]
# giàn hoa giấy phủ khán đài tây, hoa giấy trùm cổng và tường
r=random.Random(12); gx=lambda k,x,y,z,s,rz=0,rx=0:inst(L[k],(x,y,z),rz,s,Tc,rx=rx)
for i in range(46): x=-13.9+3.3*r.random()**1.7; y=-8.4+16.8*r.random(); k='giay1' if (y<3.2) else 'giay3' if y<5.2 else 'giay2'; (math.sin(y*1.15+.6)>-.55) and gx(k if r.random()<.74 else 'ru' if r.random()<.35 else 'giay3',x,y,3.92+.14*r.random(),1.05+.65*r.random(),r.random()*6)
for i in range(9): y=-8.3+16.6*(i+.5*r.random())/9; gx('giay1' if y<3.2 else 'giay2',-13.8,y,3.5-.5*r.random(),.95+.4*r.random(),r.random()*6)
for x,y,z,s,k in ((25.6,28.9,2.1,2.0,'giay1'),(24.6,28.8,2.2,1.7,'giay1'),(26.1,29.6,1.5,1.5,'giay1'),(13.2,28.9,2.0,1.6,'giay2'),(21.2,18.6,1.9,1.9,'giay2'),(22.3,18.7,2.0,1.6,'giay2'),(21.0,-18.4,1.9,1.8,'giay1'),(8.95,30.1,4.2,1.7,'giay1'),(9.2,30.0,3.1,1.5,'giay1'),(8.9,29.9,5.3,1.3,'giay1')): gx(k,x,y,z,s,x)
# bồn cây và rào cây quanh quảng trường
a=MB(83); st=mat('Đá bồn','#A99B82',.85,'plaster',streak=.4,peel=.15)
def planter(x0,x1,y,rz=0,ox=0,oy=0):
    Ln=x1-x0; a.box(((x0+x1)/2,y,.20),(Ln,.75,.40),st) if not rz else a.box((ox,(x0+x1)/2,.20),(.75,Ln,.40),st); n=int(Ln/.92)
    for i in range(n): q=x0+Ln*(i+.5)/n; inst(L['rào cây'],(q,y,.36) if not rz else (ox,q,.36),rz+(math.pi if i%2 else 0),(1.02,1.0,.85+.12*math.sin(i*1.9)),Tc)
planter(-17.6,-11.2,19.6); planter(-9.4,-3.4,19.6); planter(3.4,9.4,19.6); planter(11.2,17.0,19.6); planter(-17.6,-9,-19.9); planter(9,17.6,-19.9); planter(-18,-11.5,0,math.pi/2,-17.2); keep('bồn cây',[a.build('bồn cây',Tc,.03)])
for i in range(230): # cỏ mọc khe, quanh gốc
    k=r.random(); x,y=((BX+3.6*(r.random()-.5),BY+3.6*(r.random()-.5)) if k<.35 else (21.9+6*r.random(),(-8.9 if r.random()<.5 else 7.5)+.3*r.random()) if k<.6 else (-18.25+.1*r.random(),-20+40*r.random()) if k<.8 else (-18+38*r.random(),20.80)); inst(L['cỏ'],(x,y,.31 if k<.35 else 0 if k<.6 else -.08),r.random()*6,.7+.7*r.random(),Tc)
for k,m_,s in houses.PLANTS:
    nm={'giay':['giay1','giay2','giay1','giay3'][int(r.random()*4)]}.get(k,k); p=m_.translation; o=inst(L[nm],p,r.random()*6,s*(.95 if nm!='luoiho' else 1.0),Tc)
# cánh phượng và lá rụng: dày dưới gốc, thưa dần ra đường
lv=flora.Leaves(301); rr=lv.r; pf=flora.leaf_mat('cánh rụng','#A82A10','#EA5A34','#F7883A',.6,.2,.03); lf_=flora.leaf_mat('lá rụng','#7A4A22','#C08A3A','#6F7A34',.7,.2,.05)
for cx,cy,n_,q_ in ((10.9,27.6,360,0),(15.6,-19.6,380,0),(-14.5,-19.4,320,0),(-35,27.6,160,0),(-14.9,27.6,90,1),(BX,BY,280,1),(21,9,60,1),(27.6,27.8,90,1),(4.5,-28,60,1)):
    for i in range(n_): a_=rr.random()*TAU; R_=(rr.random()**.8)*6.2; x,y=cx+math.cos(a_)*R_,cy+math.sin(a_)*R_*.9; z=.075 if abs(y)>26.5 or x<-24 else (-.086 if (abs(y)>20.9 or x<-18.6) else .004); (abs(x)<9.6 and abs(y)<13.8) or lv.leaf((x,y,z+.006),(math.cos(a_*7),math.sin(a_*7),.04),(0,0,1),.07 if not q_ else .15,.05 if not q_ else .08,pf if not q_ else lf_,(0,0,1),.3+.7*rr.random(),.1,2,'round')
keep('lá rụng',[lv.build('lá rụng',Tc)])
# ---------------- đồ vật: đặt tay
D=C('Đồ vật'); pr=lambda k,x,y,rz=0,z=0,s=1,rx=0:inst(P[k],(x,y,z),rz,s,D,rx=rx)
poles=[(-33.5,27.1),(-12.2,27.0),(9.6,27.1),(31.9,27.3),(52,27.3)]; [pr('cột điện',x,y,[0,.04,-.05,0,0][i]) for i,(x,y) in enumerate(poles)]; [pr('cột điện',x,-27.9,math.pi) for x in (-11.5,7.0,24.5)]; keep('dây điện',[props.wires(D,[(-24.6,-28.0,0),(-11.5,-27.6,0),(7.0,-27.6,0),(24.5,-27.6,0),(44,-27.6,0)],6,8),props.wires(D,[(x,y,0) for x,y in poles],7,4),props.wires(D,[(-12.2,27.0,0),(-24.6,13,0),(-24.4,-8,0),(-24.6,-30,0)],5,5)]); [pr('cột điện',-24.6,y,math.pi/2) for y in (13,-8,-30)]
d=MB(84); [d.tube([V(p).lerp(V(q),t)-V((0,0,s*4*t*(1-t))) for t in [i/12 for i in range(13)]],.011,mat('Dây điện','#1E1E1D',.7,grime=0),4,cap=False) for p,q,s in (((-12.2,26.9,7.3),(-12.6,29.4,4.2),.3),((-12.2,26.9,7.3),(-19.5,29.4,6.6),.5),((-12.2,26.9,7.4),(-5.5,29.2,3.9),.5),((9.6,27,7.4),(6.4,29.4,6.9),.3),((9.6,27,7.3),(1.0,29.4,7.1),.6),((9.6,27,7.3),(13.2,31,8.4),.3),((-33.5,27,7.3),(-30.5,29.4,3.8),.3))]; keep('dây điện',[d.build('dây vào nhà',D)])
[pr('đèn phố',x,y,rz) for x,y,rz in ((-9.9,18.4,-.9),(17.0,18.6,math.pi+.6),(-17.3,-18.8,.6),(17.2,-18.8,math.pi-.6),(21.3,4.6,math.pi),(21.3,-6.4,math.pi))]; [pr('đèn pha',x,y,0 if y>0 else math.pi) for x,y in ((-10.4,14.9),(10.4,14.9),(-10.4,-14.9),(10.4,-14.9))]
# cà phê vỉa hè trước nhà vàng
for x,y,n,cs in ((-31.4,28.1,3,('ghế đỏ','ghế đỏ','ghế xanh')),(-29.4,27.6,4,('ghế đỏ','ghế đỏ','ghế lục','ghế đỏ')),(-22.0,27.9,3,('ghế xanh','ghế xanh','ghế vàng'))):
    pr('bàn',x,y,.1*n,.06); [pr(cs[k],x+math.cos(TAU*k/n+.5+x)*.62,y+math.sin(TAU*k/n+.5+x)*.62,k*1.1,.06) for k in range(n)]
pr('dù đỏ',-30.3,27.5,.2,.06,1.0); pr('dù lục',-21.9,28.2,.5,.06,.92)
for k,x,y,rz in (('cub xanh',-27.0,27.5,1.35),('cub kem',-26.1,27.6,1.42),('cub đỏ',-25.2,27.45,1.28),('cub xanh',-15.4,27.5,1.75),('cub đỏ',-9.9,27.6,1.5),('cub kem',-1.6,27.5,1.62),('cub xanh',-.7,27.6,1.5),('cub đỏ',3.4,27.5,1.4),('cub kem',6.6,27.5,1.72),('xe đạp',-7.4,27.3,.10),('xe đạp',5.2,27.2,3.0),('cub đỏ',-8.6,27.5,1.62),('xe đạp',10.3,19.6,1.5),('cub kem',-24.75,-13.2,.15),('cub xanh',-24.8,-12.1,.05),('cub đỏ',-24.8,2.2,-.1),('xe đạp',-24.6,-3.4,1.5),('cub xanh',6.2,-28.6,-1.5),('cub đỏ',7.1,-28.5,-1.6),('cub kem',8.0,-28.6,-1.45),('cub xanh',12.6,-28.6,-1.6),('cub đỏ',-2.6,-28.5,-1.5),('cub kem',-1.7,-28.6,-1.62)): pr(k,x,y,rz,.06 if abs(y)>26.4 or x<-23 else -.1)
pr('xe bánh mì',18.9,18.9,math.pi-.5,0); pr('xe bánh mì',-3.6,-19.2,math.pi+.06,0); LIGHTS.append(('xe đẩy',(18.9,18.9,1.95))); LIGHTS.append(('xe đẩy',(-3.6,-19.2,1.95))); pr('dù lục',-17.0,28.0,0,.06,.0001) if 0 else None
# trà đá gốc đa, miếu nhỏ, chum nước
pr('bàn',-16.4,9.2,.3); [pr(k,x,y,x) for k,x,y in (('ghế đỏ',-15.8,9.6),('ghế xanh',-16.9,8.7),('ghế vàng',-16.1,8.6),('ghế đỏ',-11.7,17.2),('ghế lục',-12.5,17.9))]; pr('bàn',-11.9,17.8,-.2); pr('dù lục',-15.2,8.5,.3,0,.95); pr('chum',-25.1,8.7); pr('chum',-25.3,9.6,1,0,.82); pr('nón',-16.4,9.2,0,.49); LIGHTS.append(('quán',(-15.5,8.8,2.15)))
a,d=MB(85),MB(86); MX=T(-17.5,17.6,0)@R(.85)@T(22.4,-13.6,0); a.push(MX); d.push(MX); LIGHTS.append(('miếu',tuple(MX@V((-22.4,13.25,1.45))))); pl=plaster('#D9A23E',streak=.5); rd=mat('Son miếu','#93301F',.6); a.box((-22.4,13.6,.45),(.9,.8,.9),mat('Đá bồn','#A99B82',.85,'plaster',streak=.4,peel=.15)); a.box((-22.4,13.75,1.35),(.80,.50,.9),pl); d.box((-22.4,13.49,1.35),(.52,.02,.62),LIT()); hip(d,-22.98,-21.82,13.2,14.3,1.80,2.35,.30,mat('Ngói miếu','#A44A2C',.8,'tile'),10,4,lift=.14,ov=.10); a.box((-22.4,13.75,2.40),(.7,.10,.14),pl); [d.cyl((-22.4+q,13.35,.9),(-22.4+q*1.3,13.35,1.22),.005,n=4,m=rd) for q in (-.06,0,.07)]; d.lathe([(0,0),(.06,0),(.08,.10),(0,.10)],(-22.4,13.35,.9),mat('Bát hương','#C9B9A0',.4),10); keep('miếu',[a.build('miếu gốc đa',D,.012),d.build('miếu chi tiết',D)])
# cổng đình: bốn trụ, tường thấp, chuông gió
a=MB(87); vo=plaster('#B9AC8C',streak=.95,peel=.30,under='#85806A'); [places.tru(a,21.2,y,vo,h) for y,h in ((1.7,4.6),(-3.5,4.6))]; [places.tru(a,21.2,y,vo,3.0,False) for y in (4.5,-6.3)]; keep('cổng đình',[a.build('trụ cổng đình',C('Đình làng'),.025)])
cp=mat('Gờ tường','#A89A7A',.85,'plaster',streak=.5); keep('tường',places.wall(D,(21.2,4.8),(21.2,20.2),vo,cp,1.15,3.2,seed=5)+places.wall(D,(21.2,-20.6),(21.2,-6.6),vo,cp,1.15,3.2,seed=7)+places.wall(D,(11.4,28.9),(16.2,28.9),plaster('#E3AC45',streak=.4),plaster('#F0E6CE'),1.9,2.4,paint('#24413A'),seed=9)+places.wall(D,(20.9,28.9),(26.0,28.9),plaster('#E3AC45',streak=.4),plaster('#F0E6CE'),1.9,2.5,paint('#24413A'),seed=11)+places.wall(D,(26.0,28.9),(26.0,42),plaster('#E3AC45',streak=.4),plaster('#F0E6CE'),1.9,2.6,paint('#24413A'),seed=13))
# đồ quanh sân
pr('ghế sân',-6.6,3.0,math.pi/2,.45); pr('ghế sân',6.6,-2.6,-math.pi/2,.45); [pr('ghế sân',x,18.6,0) for x in (-13.6,13.8)]; pr('ghế sân',19.6,6.4,math.pi/2); [pr('lồng chim',x,y,0,z) for x,y,z in ((-25.2,-5.0,2.1),(-25.2,-3.9,2.05),(-12.7,13.0,2.75),(-30.4,28.2,3.0))]; pr('nón',-12.4,-3.0,0,1.82); pr('nón',-11.3,4.1,0,1.02)
pr('chum',29.2,5.2); pr('chum',29.2,-7.6); [pr('thúng quả',x,y,x,z) for x,y,z in ((-22.2,26.9,.06),(-21.5,27.0,.06),(-4.2,27.9,.06))]; pr('diều',-16,66,.2,27,2.0); pr('diều',20,84,-.3,36,2.2); pr('diều',34,60,.4,30,1.6)
keep('dây cờ',[ground.bunting(D,(-12.2,27.0,6.2),(-10.4,14.9,6.6),1,.6),ground.bunting(D,(-10.4,14.9,6.9),(10.4,14.9,6.9),2,.75) if 0 else ground.bunting(D,(9.6,27.1,6.2),(10.4,14.9,6.6),3,.6),ground.bunting(D,(-33,29.3,7.4),(-33.5,27.1,7.0),4,.1)])
d=MB(89); 
for x,y,z,c_,r_ in ((-12.4,12.2,4.0,'#C8452E',.22),(-17.8,12.6,4.3,'#E3B04A',.19),(-13.2,16.9,4.5,'#D9602F',.20),(-16.6,16.6,3.9,'#E3B04A',.17),(-11.6,14.6,4.9,'#3C7C86',.17),(-18.6,15.2,4.8,'#C8452E',.20),(-15.0,11.0,4.6,'#D9922E',.18)): lantern(d,x,y,z,c_,r_,1.6); d.cyl((x,y,z+r_*1.15+.28),(x,y,6.6),.005,n=4,m=mat('Dây đèn','#1C1C1B',.7,grime=0),cap=False); LIGHTS.append(('lồng cây',(x,y,z-.35)))
keep('đèn dây',[d.build('lồng đèn cây đa',D)]); d=MB(88); d.cyl((-12.7,13.0,3.2),(-12.7,13.0,5.3),.006,n=4,m=mat('Dây đèn','#1C1C1B',.7,grime=0)); keep('dây cờ',[d.build('dây treo lồng',D)])
keep('đèn dây',[ground.bulbs(D,(x,-8.2,3.36),(x,8.2,3.36),40+i,.10,1.1) for i,x in enumerate((-13.0,-11.2))]+[ground.bulbs(D,(-12.2,27.0,5.5),(-10.4,14.9,5.9),44,.75,.8),ground.bulbs(D,(9.6,27.1,5.5),(10.4,14.9,5.9),45,.75,.8),ground.bulbs(D,(21.3,4.6,4.25),(21.3,-6.4,4.25),46,.55,.8),ground.bulbs(D,(17.0,18.6,4.3),(21.3,4.6,4.3),47,.6,.85),ground.lantern_line(D,(-12.2,26.9,5.5),(9.6,27.0,5.5),9,3,.55)])
# ---------------- khán giả và hai người chơi: mô hình sẵn có trong game
NH=os.environ.get('NHE'); V_GHE=[(round(o.location.x,3),round(o.location.y,3),round(o.location.z,3),round(o.rotation_euler.z,4)) for o in V_.objects if o.name.startswith('ghế mây')]; bpy.context.scene['GHE']=json.dumps(V_GHE)
if not NH:
    import people
    KG=C('Khán giả'); cw=people.crowd(); r=random.Random(21); seats=[o for o in V_.objects if o.name.startswith('ghế mây')]
    for o in seats:
        if r.random()<(.62 if abs(o.location.y)<5.5 else .40): q=r.random(); p=0 if q<.55 else 1 if q<.85 else 2; m_=cw[int(r.random()*4)*3+p]; inst(m_,(o.location.x,o.location.y,o.location.z+.43),o.rotation_euler.z+(r.random()-.5)*.35,.97,KG)
    inst(people.player('Models/Female.glb','chờ','Nữ'),(-.9,-6.3,.45),math.pi-.15,1,KG); inst(people.player('Models/Male.glb','đánh','Nam'),(1.3,6.4,.45),.12,1,KG)
SIT_=.43; ix={'Boy':0,'T1':3,'Wibu':6,'Yellow':9}
for n_,p,x,y,rz,z in (('Wibu',0,-30.55,27.72,.6,.06),('T1',0,-28.95,27.15,-2.2,.06),('Boy',0,-30.0,27.25,2.0,.06),('Yellow',1,-21.45,27.55,-2.5,.06),('Wibu',0,-15.8,9.6,-1.2,0),('T1',1,-16.9,8.7,1.9,0),('Boy',0,-11.7,17.2,math.pi-.2,0),('Yellow',0,6.50,-2.75,-math.pi/2,.63)): inst(P['ghế đỏ'],(x,y,z),rz,1,D) if z<.5 else None; NH or inst(cw[ix[n_]+p],(x,y,z+(.29 if z<.5 else .28)),rz,.97,KG)
sky.build(); 
# ---------------- sương theo khoảng cách (trong game là Fog của URP)
for m in bpy.data.materials:
    if not m.node_tree or m.name.startswith('Núi'): continue
    nt=m.node_tree; out=next((q for q in nt.nodes if q.type=='OUTPUT_MATERIAL'),None)
    if not out or not out.inputs[0].links: continue
    n=N(nt); src=out.inputs[0].links[0].from_socket; dist=n('CameraData').outputs['View Distance']; f=n.math('MULTIPLY',n.math('SUBTRACT',1,n.math('EXPONENT',n.math('MULTIPLY',n.math('MAXIMUM',n.math('SUBTRACT',dist,36),0),-1/420))),.92); f=n.math('MULTIPLY',f,n('LightPath').outputs['Is Camera Ray']); em=n('Emission',{'Color':hexc('#E8C2B0'),'Strength':1.0}); mx=n('MixShader',{0:f}); n.link(src,mx.inputs[1]); n.link(em.outputs[0],mx.inputs[2]); n.link(mx.outputs[0],out.inputs[0])
# ---------------- đếm tam giác theo nhóm
import json; dg=bpy.context.evaluated_depsgraph_get(); tc={}
def tri_col(c): return sum(tri_obj(o) for o in c.objects)
_tc={}
def tri_obj(o):
    if o.type=='EMPTY' and o.instance_collection: k=o.instance_collection.name; _tc[k]=_tc[k] if k in _tc else tri_col(o.instance_collection); return _tc[k]
    if o.type not in ('MESH','FONT'): return 0
    k=o.data.name+str(len(o.modifiers))
    if k not in _tc: _tc[k]=tris([o])
    return _tc[k]
for k,v in ALL.items(): tc[k]=sum(tri_obj(o) for o in v)
for n_ in ('Cây','Đồ vật','Khán giả','Sân đấu (giữ nguyên)','Quanh sân'): tc['tổng '+n_]=tri_col(bpy.data.collections[n_]) if n_ in bpy.data.collections else 0
tc['từng loại cây']={k:(tri_col(v) if isinstance(v,bpy.types.Collection) else tri_obj(v)) for k,v in L.items()}; tc['từng đồ vật']={k:(tri_col(v) if isinstance(v,bpy.types.Collection) else tri_obj(v)) for k,v in P.items()}
json.dump(tc,open(studio.OUT+('tris_nhe.json' if NH else 'tris.json'),'w',encoding='utf8'),ensure_ascii=False,indent=1); print(json.dumps(tc,ensure_ascii=False))
bpy.context.scene['DEN']=json.dumps(arch.LIGHTS,ensure_ascii=False); print('ĐÈN',len(arch.LIGHTS))
studio.setup(48,1600,900); s=bpy.context.scene; s.view_settings.view_transform='Khronos PBR Neutral'; s.view_settings.look='None'
bpy.ops.wm.save_as_mainfile(filepath=studio.OUT+os.environ.get('TEN','san_pho')+'.blend',compress=True); print('DỰNG XONG',round(time.time()-t0,1),'s, vật thể',len(bpy.data.objects))
