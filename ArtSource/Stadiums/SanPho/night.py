"""Bản đêm: cùng khu phố, đổi ánh sáng. blender --background san_pho.blend --python night.py → san_pho_dem.blend
Nguyên tắc: trăng mờ và lạnh chỉ làm nền và viền sáng; mọi nguồn sáng khác đều có vật phát ra nó; sân là chỗ sáng nhất;
bóng tối nghiêng xanh, không đen tuyệt đối; một màu ấm chính (đèn vàng) trên nền xanh, hiệu ứng lóa chỉnh sau cùng."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy,math,random,json; from kit import *; import studio
MOON=V((.04,.875,.475)).normalized(); DUSK=V((-.882,-.470,.0)).normalized()
def sky():
    s=bpy.context.scene; w=bpy.data.worlds.new('Trời đêm'); s.world=w; w.use_nodes=True; nt=w.node_tree; nt.nodes.clear(); n=N(nt); M=n.math; h=hexc
    d=n('TexCoord').outputs['Generated']; X,Y,Z=n('SeparateXYZ',{0:d}).outputs; t=nt.nodes.new('ShaderNodeValue'); t.name=t.label='giờ'; t=t.outputs[0]; vec=lambda x,y,z:n('CombineXYZ',{0:x,1:y,2:z}).outputs[0]; mr=lambda v,a,b,c=0,e=1,sm=True:n('MapRange',{0:v,1:a,2:b,3:c,4:e},**({'interpolation_type':'SMOOTHSTEP'} if sm else {})).outputs[0]
    el=mr(Z,-.02,1,sm=False); sky=n.ramp(el,[(0,h('#34406E')),(.10,h('#26346A')),(.28,h('#16255A')),(.55,h('#0D1944')),(1,h('#081030'))])
    du=M('POWER',mr(n('VectorMath',{0:d,1:tuple(DUSK)},operation='DOT_PRODUCT').outputs['Value'],-.1,1,sm=False),2.2); sky=n.mix(M('MULTIPLY',du,mr(Z,.0,.42,1,0)),sky,n.ramp(el,[(0,h('#C0604A')),(.07,h('#8E4A66')),(.22,h('#453A78')),(.5,h('#16255A'))]))   # vệt chiều còn sót ở hướng mặt trời lặn
    sky=n.mix(M('MULTIPLY',mr(Z,-.01,.16,1,0),.55),sky,h('#6A4C5C'))   # ánh đèn thành phố hắt lên chân trời
    # sao: điểm nhỏ, sáng tối khác nhau, thưa dần gần chân trời
    for sc,th,br in ((95,.055,2.6),(210,.060,1.1)):
        vo=n('TexVoronoi',{'Vector':d,'Scale':sc}); r=n('SeparateColor',{0:vo.outputs['Color']}).outputs[0]; st=M('MULTIPLY',M('MULTIPLY',mr(vo.outputs['Distance'],th,th*.25),mr(r,.62,1,sm=False)),mr(Z,.10,.45)); sky=n.mix(M('MULTIPLY',st,1),sky,(br*.9,br*.95,br,1),'ADD')
    # trăng và quầng
    md=n('VectorMath',{0:d,1:tuple(MOON)},operation='DOT_PRODUCT').outputs['Value']; ha=M('POWER',mr(md,.80,1,sm=False),5); ha2=M('POWER',mr(md,.975,1,sm=False),3)
    sky=n.mix(M('MULTIPLY',ha,.30),sky,h('#6F8FD0'),'ADD'); sky=n.mix(M('MULTIPLY',ha2,.42),sky,h('#C9D8F5'),'ADD'); spot=n('TexNoise',{'Vector':d,'Scale':62,'Detail':3}).outputs['Fac']; disc=mr(md,math.cos(math.radians(1.36)),math.cos(math.radians(1.26))); moonc=n.mix(mr(spot,.44,.62),(2.6,2.55,2.3,1),(1.75,1.78,1.75,1))
    # mây
    iz=M('DIVIDE',1,M('ADD',M('MAXIMUM',Z,0),.16)); px,py=M('MULTIPLY',X,iz),M('MULTIPLY',Y,iz)
    ci=n('TexNoise',{'Vector':vec(M('ADD',M('MULTIPLY',M('ADD',px,M('MULTIPLY',py,.45)),.34),M('MULTIPLY',t,.006)),M('SUBTRACT',M('MULTIPLY',py,1.7),M('MULTIPLY',px,.7)),M('MULTIPLY',t,.004)),'Scale':1.15,'Detail':8,'Roughness':.60,'Distortion':.55}).outputs['Fac']; cov=n('TexNoise',{'Vector':vec(M('ADD',M('MULTIPLY',px,.30),M('MULTIPLY',t,.005)),M('MULTIPLY',py,.30),3.1),'Scale':1,'Detail':2}).outputs['Fac']; cia=M('MULTIPLY',M('MULTIPLY',mr(ci,.44,.74),mr(cov,.38,.62,.1,1)),mr(Z,.10,.34,0,.5)); sky=n.mix(cia,sky,n.mix(M('ADD',.12,M('MULTIPLY',ha,.9),clamp=True),h('#2B3B74'),h('#B4C4EA')))
    sky=n.mix(disc,sky,moonc)
    ang=M('MULTIPLY',t,.0035); cr,sr=M('COSINE',ang),M('SINE',ang); rx,ry=M('SUBTRACT',M('MULTIPLY',X,cr),M('MULTIPLY',Y,sr)),M('ADD',M('MULTIPLY',X,sr),M('MULTIPLY',Y,cr))
    def dens(ox,oz,seed,sc,lo,hi,base,evo):
        qx,qy,qz=M('ADD',rx,MOON.x*ox),M('ADD',ry,MOON.y*ox),M('ADD',Z,oz); p=vec(qx,qy,M('ADD',M('MULTIPLY',qz,1.75),M('MULTIPLY',t,evo))); big=n('TexNoise',{'Vector':vec(qx,qy,M('ADD',M('MULTIPLY',qz,.55),seed)),'Scale':sc*.62,'Detail':2,'Roughness':.5}).outputs['Fac']; bil=n('TexVoronoi',{'Vector':n('VectorMath',{0:p,1:(seed,seed*.7,0)},operation='ADD').outputs[0],'Scale':sc*1.9,'Detail':3.2,'Roughness':.52,'Lacunarity':2.15},feature='F1',normalize=True).outputs['Distance']; fi=n('TexNoise',{'Vector':p,'Scale':sc*5,'Detail':5,'Roughness':.6}).outputs['Fac']
        prof=mr(qz,base,hi,sm=False); body=M('SUBTRACT',M('ADD',M('MULTIPLY',big,1.75),M('ADD',M('MULTIPLY',M('SUBTRACT',.5,bil),1.15),M('MULTIPLY',M('SUBTRACT',fi,.5),.22))),M('ADD',lo,M('MULTIPLY',M('POWER',prof,.75),.62))); und=n('TexNoise',{'Vector':vec(qx,qy,seed+5),'Scale':sc*2.6,'Detail':3,'Roughness':.55}).outputs['Fac']; qb=M('ADD',qz,M('MULTIPLY',M('SUBTRACT',und,.5),base*1.25)); return M('MULTIPLY',body,mr(qb,base-.30*base,base+.34*base))
    def cumulus(sky,seed,sc,lo,hi,base,evo,a,e):
        d0=dens(0,0,seed,sc,lo,hi,base,evo); d1=dens(e*.6,e*1.3,seed,sc,lo,hi,base,evo); al=M('MULTIPLY',mr(d0,.02,.16),a); lit=mr(M('SUBTRACT',d0,d1),-.12,.18); up=mr(Z,base,base+(hi-base)*.45); lit=M('MULTIPLY',lit,M('ADD',.30,M('MULTIPLY',up,.70)),clamp=True); near=M('ADD',.45,M('MULTIPLY',ha,1.6),clamp=True); c=n.ramp(M('MULTIPLY',lit,near),[(0,h('#111B40')),(.30,h('#1F2E62')),(.62,h('#455C9C')),(1,h('#A9BCE6'))]); low=mr(Z,base,base+.16,1,0); c=n.mix(M('MULTIPLY',low,.38),c,h('#7A5560')); rim=M('MULTIPLY',mr(d0,.02,.20,1,0),M('POWER',mr(md,.72,1,sm=False),2.5)); c=n.mix(M('MULTIPLY',rim,.8),c,(.75,.86,1.15,1)); hz=mr(Z,0,.14,.55,0,sm=False); return n.mix(al,sky,n.mix(hz,c,sky))
    sky=cumulus(sky,11.3,1.35,.86,.70,.10,.006,.96,.035); sky=cumulus(sky,4.2,3.0,.84,.26,.035,.003,.85,.02)
    bg=n('Background',{'Color':sky,'Strength':1.0}); amb=n.ramp(el,[(0,h('#5A4F73')),(.12,h('#3F558F')),(.45,h('#34559F')),(1,h('#2A4A9A'))]); b2=n('Background',{'Color':amb,'Strength':1.55}); lp=n('LightPath').outputs['Is Camera Ray']; mx=n('MixShader',{0:lp}); n.link(b2.outputs[0],mx.inputs[1]); n.link(bg.outputs[0],mx.inputs[2]); o=n('OutputWorld'); n.link(mx.outputs[0],o.inputs[0])
def _core(m):
    """(N, MixShader sương, ổ cắm bề mặt thật)"""
    nt=m.node_tree; out=next(q for q in nt.nodes if q.type=='OUTPUT_MATERIAL'); mx=out.inputs[0].links[0].from_node; return N(nt),mx
def add_glow(m,col,strength):
    """cộng ánh sáng phát ra vào bề mặt"""
    n,mx=_core(m); src=mx.inputs[1].links[0].from_socket; e=n('Emission',{'Color':col,'Strength':strength}); a=n('AddShader'); n.link(src,a.inputs[0]); n.link(e.outputs[0],a.inputs[1]); n.link(a.outputs[0],mx.inputs[1])
def princ(m): return next((q for q in m.node_tree.nodes if q.type=='BSDF_PRINCIPLED'),None)
def windows(m,thr,k,dim=1):
    """một phần cửa sổ sáng đèn, mỗi nhà một sắc: vàng tóc, trắng ấm, xanh ti vi"""
    n,mx=_core(m); M=n.math; va=n('Attribute',attribute_name='var').outputs['Fac']; pos=n('NewGeometry').outputs['Position']; X,Y,Z=n('SeparateXYZ',{0:pos}).outputs; r=M('FRACT',M('MULTIPLY',va,17.3)); r2=M('FRACT',M('MULTIPLY',va,53.9)); on=n('MapRange',{0:M('FRACT',M('MULTIPLY',va,7.1)),1:thr,2:thr+.001,3:0,4:1}).outputs[0]
    c=n.ramp(r,[(0,hexc('#FF9A3C')),(.44,hexc('#FFB45E')),(.66,hexc('#FFD9A0')),(.84,hexc('#FFE9C8')),(.95,hexc('#86A8F0'))],'CONSTANT'); no=n('TexNoise',{'Vector':pos,'Scale':.8,'Detail':1}).outputs['Fac']; fo=n.math('SINE',M('MULTIPLY',M('ADD',X,Y),34)); g=M('ADD',M('MULTIPLY',n('MapRange',{0:no,1:.30,2:.70,3:.45,4:1.10}).outputs[0],M('ADD',.9,M('MULTIPLY',fo,.12))),0); e=n('Emission',{'Color':c,'Strength':M('MULTIPLY',M('MULTIPLY',on,g),M('MULTIPLY',M('ADD',.35,r2),k*dim))}); src=mx.inputs[1].links[0].from_socket; a=n('AddShader'); n.link(src,a.inputs[0]); n.link(e.outputs[0],a.inputs[1]); n.link(a.outputs[0],mx.inputs[1])
def wet(m,dark=.62,lo=.10,hi=.42,cover=.54,bump=.06):
    """mặt đường vừa phun nước: chỗ trũng đọng nước soi đèn, chỗ cao chỉ ẩm"""
    n,_=_core(m); p=princ(m); pos=n('NewGeometry').outputs['Position']; a=n('TexNoise',{'Vector':n('VectorMath',{0:pos,1:(1,.45,1)},operation='MULTIPLY').outputs[0],'Scale':.42,'Detail':4,'Roughness':.5}).outputs['Fac']; pd=n('MapRange',{0:a,1:cover,2:cover+.10,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0]; fi=n('TexNoise',{'Vector':pos,'Scale':5,'Detail':3}).outputs['Fac']; r=n.math('ADD',n('MapRange',{0:pd,1:0,2:1,3:hi,4:lo}).outputs[0],n.math('MULTIPLY',n.math('MULTIPLY',fi,.16),n.math('SUBTRACT',1,pd))); n.link(r,p.inputs['Roughness']); src=p.inputs['Base Color'].links[0].from_socket; n.link(n.mix(n.math('ADD',.55,n.math('MULTIPLY',pd,.45)),src,(dark*.55,)*3,'MULTIPLY'),p.inputs['Base Color']); p.inputs['Specular IOR Level'].default_value=.6
    for q in m.node_tree.nodes:
        if q.type=='BUMP': q.inputs['Strength'].default_value=bump
def light(name,kind,loc,power,col,size=.06,aim=None,angle=1.2,blend=.7,far=None):
    L=bpy.data.lights.new(name,kind); L.energy=power; L.color=col; L.shadow_soft_size=size; o=bpy.data.objects.new(name,L); bpy.data.collections['Đèn đêm'].objects.link(o); o.location=loc
    if kind=='SPOT': L.spot_size=angle; L.spot_blend=blend; o.rotation_euler=(V(aim)-V(loc)).to_track_quat('-Z','Y').to_euler()
    return o
def even(o,r):
    """đèn sân có chóa lệch: xa gần sáng gần đều nhau"""
    L=o.data; L.use_nodes=True; nt=L.node_tree; nt.nodes.clear(); n=N(nt); f=n('LightFalloff',{'Strength':1/r}); e=n('Emission',{'Strength':f.outputs['Linear']}); q=n('OutputLight'); n.link(e.outputs[0],q.inputs[0]); return o
def cone(loc,aim,Ln,r0,r1,k,col):
    """quầng sáng trong không khí: nón trong suốt, đậm ở đèn, tan dần (trong game cũng làm bằng tấm như vậy)"""
    m,n,out=new_mat('Quầng sáng'); z=n('SeparateXYZ',{0:n('TexCoord').outputs['Generated']}).outputs[2]; fc=n('LayerWeight',{'Blend':.5}).outputs['Facing']; no=n('TexNoise',{'Vector':n('NewGeometry').outputs['Position'],'Scale':.7,'Detail':2}).outputs['Fac']; s_=n.math('MULTIPLY',n.math('MULTIPLY',n.math('POWER',z,2.4),n.math('POWER',n.math('SUBTRACT',1,fc),2.2)),n.math('MULTIPLY',n.math('ADD',.5,no),k)); e=n('Emission',{'Color':col,'Strength':s_}); tr=n('BsdfTransparent'); a=n('AddShader'); n.link(tr.outputs[0],a.inputs[0]); n.link(e.outputs[0],a.inputs[1]); n.link(a.outputs[0],out.inputs[0])
    d=MB(1); d.grid(lambda u,v:(math.cos(TAU*u)*(r0+(r1-r0)*(1-v)),math.sin(TAU*u)*(r0+(r1-r0)*(1-v)),-Ln*(1-v)),*((14,5) if NHE else (28,10)),m); o=d.build('quầng',bpy.data.collections['Đèn đêm']); o.location=loc; o.rotation_euler=(V(aim)-V(loc)).to_track_quat('-Z','Y').to_euler(); o.visible_shadow=o.visible_diffuse=o.visible_glossy=False; return o
def post(strength=.40,thr=1.5,size=.62):
    s=bpy.context.scene; ng=bpy.data.node_groups.new('Hậu kỳ đêm','CompositorNodeTree'); ng.interface.new_socket(name='Image',in_out='OUTPUT',socket_type='NodeSocketColor'); rl=ng.nodes.new('CompositorNodeRLayers'); g=ng.nodes.new('CompositorNodeGlare'); g.inputs['Type'].default_value='Bloom'; g.inputs['Threshold'].default_value=thr; g.inputs['Smoothness'].default_value=.6; g.inputs['Strength'].default_value=strength; g.inputs['Size'].default_value=size; g.inputs['Maximum'].default_value=14; g.inputs['Clamp'].default_value=True; o=ng.nodes.new('NodeGroupOutput'); ng.links.new(rl.outputs['Image'],g.inputs['Image']); ng.links.new(g.outputs['Image'],o.inputs[0]); s.compositing_node_group=ng; s.render.use_compositing=True
def apply():
    s=bpy.context.scene; c=bpy.data.collections.new('Đèn đêm'); s.collection.children.link(c); sky()
    su=next(o for o in bpy.data.objects if o.type=='LIGHT' and o.data.type=='SUN'); su.name='trăng'; su.data.energy=.85; su.data.color=(.52,.68,1.0); su.data.angle=.03; su.rotation_euler=(-MOON).to_track_quat('-Z','Y').to_euler()
    AM=(1,.66,.35); WA=(1,.74,.46); WH=(1,.90,.78); CO=(.80,.92,1.0)
    for m in list(bpy.data.materials):
        if not m.node_tree: continue
        nm=m.name; nt=m.node_tree
        for q in nt.nodes: # sương: từ hồng đào sang xanh đêm
            if q.type=='EMISSION' and not q.inputs[0].links and abs(q.inputs[0].default_value[0]-hexc('#E8C2B0')[0])<.001: q.inputs[0].default_value=hexc('#232C56')
        if nm.startswith('Núi'): e=next(q for q in nt.nodes if q.type=='EMISSION'); n=N(nt); src=e.inputs[0].links[0].from_socket; n.link(n.mix(1.0,src,hexc('#2C3C74'),'MULTIPLY'),e.inputs[0]); e.inputs[1].default_value=.95; continue
        p=princ(m)
        if nm.split('.')[0] in ('Đèn','Đèn đường') and p: p.inputs['Emission Strength'].default_value=26; p.inputs['Emission Color'].default_value=hexc('#FFC98A'); m.cycles.emission_sampling='NONE'
        elif nm.startswith('SD_Acrylic') and p: [nt.links.remove(l) for l in list(p.inputs['Roughness'].links)]; p.inputs['Roughness'].default_value=.72; p.inputs['Specular IOR Level'].default_value=0.0
        elif nm.startswith('Bóng dây'): p.inputs['Emission Strength'].default_value=16; p.inputs['Emission Color'].default_value=hexc('#FFB052'); m.cycles.emission_sampling='NONE'
        elif nm.startswith('Lồng đèn'): n=N(nt); fc=n('LayerWeight',{'Blend':.5}).outputs['Facing']; n.link(n('MapRange',{0:fc,1:0,2:.95,3:2.6,4:.35}).outputs[0],p.inputs['Emission Strength']); m.cycles.emission_sampling='NONE'
        elif nm.startswith('Chữ') and p and p.inputs['Emission Strength'].default_value>0: p.inputs['Emission Strength'].default_value=.25 if 'bảng' in nm else 1.6
        elif nm.startswith('Rèm sáng'): next(q for q in nt.nodes if q.type=='EMISSION' and q.inputs[0].links).inputs[1].default_value=1.9; m.cycles.emission_sampling='NONE'
        elif nm.startswith('Kính') and p and 'quầy' not in nm: (windows(m,.55,2.2),setattr(m.cycles,'emission_sampling','NONE'))
        elif nm.startswith('Cửa xa'): (windows(m,.56,1.9),setattr(m.cycles,'emission_sampling','NONE'))
        elif nm.startswith('Trong nhà'): add_glow(m,hexc('#7A3E18'),.05)
        elif nm.startswith('Nhựa đường'): wet(m)
        elif nm.startswith('Vạch đường'): wet(m,.95,.12,.4,.52,.05)
        elif nm.startswith(('Gạch vỉa hè','Gạch Bát Tràng','Gạch sân đình','Hoa văn','Gạch bông')): wet(m,.95,.30,.52,.60,.14)
    D=json.loads(s['DEN']); r=random.Random(4)
    for k,(kd,p) in enumerate(D):
        p=tuple(p)
        if kd=='tiệm': light('tiệm','POINT',p,170,[WA,WH,AM,WA][k%4],.10)
        elif kd=='bóng dây': light('bóng dây','POINT',p,30,AM,.06)
        elif kd=='nhà cổ': (k%3!=1) and light('nhà cổ','POINT',p,60,AM,.10)
        elif kd=='hiên': light('hiên','POINT',p,110,WA,.10)
        elif kd=='hiên nhỏ': (k%2==0) and light('hiên nhỏ','POINT',p,55,AM,.08)
        elif kd=='phòng': light('phòng','POINT',p,90,AM,.15)
        elif kd=='đình': light('đình','POINT',p,170,AM,.18)
        elif kd=='hắt mái': light('hắt mái','SPOT',p,480,AM,.06,(p[0]+.55,p[1],p[2]+4),1.5,.9)
        elif kd=='cầu thang': light('cầu thang','POINT',p,20,(.82,1.0,.90),.08)
        elif kd=='xe đẩy': light('xe đẩy','POINT',p,70,WH,.07)
        elif kd=='quán': light('quán','POINT',p,95,WA,.07)
        elif kd=='lồng cây': light('lồng cây','POINT',p,46,AM,.12)
        elif kd=='miếu': light('miếu','POINT',p,10,(1,.35,.14),.05)
    for o in bpy.data.collections['Đồ vật'].objects:
        b=o.name.split('.')[0]; Mw=o.matrix_world
        if b=='đèn phố': h=Mw@V((.58,0,4.22)); light('đèn phố','SPOT',h,900,AM,.10,h-V((0,0,3)),2.5,.75); cone(h+V((0,0,.02)),h-V((0,0,3)),4.1,.10,1.75,.10,(1,.62,.30,1))
        elif b=='cột điện': h=Mw@V((0,-2.30,7.44)); light('đèn đường','SPOT',h,4200,AM,.12,h+(Mw.to_3x3()@V((0,1.1,0)))-V((0,0,3)),2.6,.7); cone(h,h-V((0,0,3)),7.2,.12,2.9,.07,(1,.62,.30,1))
        elif b=='đèn pha':
            for sx in (-.40,.40): h=Mw@V((sx,-.30,7.20)); aim=V((h.x*.02+(2.2 if sx>0 else -2.2)*(1 if h.y<0 else -1),h.y*.12,.45)); light('đèn pha','SPOT',h,11000,WH,.16,aim,.98,.85); cone(h,aim,8.5,.18,3.0,.05,(1,.93,.82,1))
    # đèn đường trong các phố phía sau: chấm sáng xa tạo chiều sâu
    xm,xn,xo=new_mat('Đèn xa'); xe=xn('Emission',{'Color':hexc('#FFB868'),'Strength':14}); xn.link(xe.outputs[0],xo.inputs[0]); xm.cycles.emission_sampling='NONE'; dd=MB(9)
    for x,y in [(-66+i*13.5+3*math.sin(i*2.3),44.4) for i in range(11)]+[(-70+i*15+4*math.sin(i*1.7),63.5) for i in range(11)]+[(-37.5,-30+i*13) for i in range(7)]+[(54,-36+i*13) for i in range(7)]+[(30.2,36+i*11) for i in range(5)]+[(-60+i*16,-51) for i in range(9)]: dd.lathe([(0,.16),(.16,0),(0,-.16)],(x,y,6.2),xm,8); light('đèn xa','POINT',(x,y,5.8),420,AM,.2)
    dd.build('đèn xa',c)
    # đèn đỏ nhỏ trên cột loa, đèn hắt thân đa, đèn hắt mặt tiền biệt thự
    for a in (0,2.1,4.2): q=V((-15.2+math.cos(a)*1.95,14.5+math.sin(a)*1.95,.42)); light('hắt gốc đa','SPOT',q,420,WA,.05,(-15.2+math.cos(a)*.6,14.5+math.sin(a)*.6,4.5),1.3,.9)
    for x in (13.6,16.6,20.8,23.8): light('hắt biệt thự','SPOT',(x,29.25,.5),1000,AM,.08,(x,31.0,6.0),1.45,.95)
    for y in (-6.4,4.6): light('hắt đình','SPOT',(21.5,y,4.5),5200,AM,.12,(33.2,-.9+(y+.9)*.35,6.9),.95,.9)
    for x in (-30.6,-21.2): light('hắt nhà','SPOT',(x,26.9,.4),700,WA,.08,(x,29.6,7.5),1.2,.95)
    s.view_settings.exposure=0; post(); s['ĐÊM']=1
if __name__=='__main__':
    apply(); bpy.ops.wm.save_as_mainfile(filepath=studio.OUT+os.environ.get('TEN','san_pho_dem')+'.blend',compress=True); print('ĐÊM XONG, đèn',sum(o.type=='LIGHT' for o in bpy.data.objects))
