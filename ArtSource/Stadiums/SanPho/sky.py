"""Bầu trời chiều muộn: ba lớp mây trôi khác tốc độ (mây tích ven trời, mây vảy, mây tơ). Toàn công thức, chuyển được sang shader bầu trời của game."""
from kit import *
SUN=V((-.824,-.438,.358)).normalized()
def build(strength=1.0,sun_e=6.4,light=2.8):
    s=bpy.context.scene; w=bpy.data.worlds.new('Trời chiều'); s.world=w; w.use_nodes=True; nt=w.node_tree; nt.nodes.clear(); n=N(nt); M=n.math
    d=n('TexCoord').outputs['Generated']; X,Y,Z=n('SeparateXYZ',{0:d}).outputs; t=nt.nodes.new('ShaderNodeValue'); t.name=t.label='giờ'; t=t.outputs[0]
    el=n('MapRange',{0:Z,1:-.02,2:1,3:0,4:1}).outputs[0]; sd=n('VectorMath',{0:d,1:tuple(SUN)},operation='DOT_PRODUCT').outputs['Value']; sw=M('POWER',n('MapRange',{0:sd,1:-.6,2:1,3:0,4:1}).outputs[0],1.6)
    h=hexc; away=n.ramp(el,[(0,h('#E8C3B0')),(.045,h('#EDBDAE')),(.12,h('#C7B4CB')),(.26,h('#8FACD2')),(.52,h('#5B8EC6')),(1,h('#3A6CAB'))]); near=n.ramp(el,[(0,h('#FFCF8E')),(.06,h('#FFCB92')),(.16,h('#F3C5A2')),(.32,h('#B9BCC9')),(.58,h('#7CA4CC')),(1,h('#4677B2'))]); sky=n.mix(sw,away,near)
    # quầng nắng
    glow=M('POWER',n('MapRange',{0:sd,1:.0,2:1,3:0,4:1}).outputs[0],15); sky=n.mix(glow,sky,(1.7,1.15,.60,1),'MIX'); core=M('POWER',n('MapRange',{0:sd,1:.9,2:1,3:0,4:1}).outputs[0],22)
    def vec(x,y,z): return n('CombineXYZ',{0:x,1:y,2:z}).outputs[0]
    # ---- lớp tơ: kéo dài theo gió, cao nhất, trôi chậm
    iz=M('DIVIDE',1,M('ADD',M('MAXIMUM',Z,0),.16)); px,py=M('MULTIPLY',X,iz),M('MULTIPLY',Y,iz)
    ci=n('TexNoise',{'Vector':vec(M('ADD',M('MULTIPLY',M('ADD',px,M('MULTIPLY',py,.45)),.34),M('MULTIPLY',t,.006)),M('SUBTRACT',M('MULTIPLY',py,1.7),M('MULTIPLY',px,.7)),M('MULTIPLY',t,.004)),'Scale':1.15,'Detail':8,'Roughness':.60,'Distortion':.55}).outputs['Fac']; cov=n('TexNoise',{'Vector':vec(M('ADD',M('MULTIPLY',px,.30),M('MULTIPLY',t,.005)),M('MULTIPLY',py,.30),3.1),'Scale':1,'Detail':2}).outputs['Fac']
    cia=M('MULTIPLY',M('MULTIPLY',n('MapRange',{0:ci,1:.44,2:.74,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0],n('MapRange',{0:cov,1:.38,2:.62,3:.1,4:1},interpolation_type='SMOOTHSTEP').outputs[0]),n('MapRange',{0:Z,1:.10,2:.34,3:0,4:.72}).outputs[0]); cic=n.mix(sw,h('#F7DCD2'),h('#FFE6B8')); sky=n.mix(cia,sky,cic)
    # ---- lớp vảy: từng đám nhỏ nối nhau
    vx,vy=M('ADD',M('MULTIPLY',px,1),M('MULTIPLY',t,.014)),M('ADD',py,M('MULTIPLY',t,.004)); wob=n('TexNoise',{'Vector':vec(vx,vy,7.7),'Scale':2.2,'Detail':3}).outputs['Color']; vv=n('VectorMath',{0:vec(vx,M('MULTIPLY',vy,1.5),M('MULTIPLY',t,.01)),1:n('VectorMath',{0:wob,1:(.34,.34,.0)},operation='MULTIPLY').outputs[0]},operation='ADD').outputs[0]
    vo=n('TexVoronoi',{'Vector':vv,'Scale':3.3,'Smoothness':.9},feature='SMOOTH_F1').outputs['Distance']; vm=n('TexNoise',{'Vector':vec(M('MULTIPLY',vx,.33),M('MULTIPLY',vy,.55),1.3),'Scale':1.25,'Detail':4,'Roughness':.55}).outputs['Fac']
    va=M('MULTIPLY',M('MULTIPLY',n('MapRange',{0:M('SUBTRACT',M('MULTIPLY',vm,1.3),vo),1:.24,2:.56,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0],n('MapRange',{0:vm,1:.44,2:.58,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0]),n('MapRange',{0:Z,1:.20,2:.40,3:0,4:.85}).outputs[0]); sky=n.mix(va,sky,n.mix(n('MapRange',{0:vo,1:.10,2:.42,3:0,4:1}).outputs[0],n.mix(sw,h('#FFE9D6'),h('#FFEBC0')),h('#C9B4CF')))
    # ---- mây tích ven trời: khối bông, đáy phẳng, sáng về phía mặt trời
    ang=M('MULTIPLY',t,.0035); cr,sr=M('COSINE',ang),M('SINE',ang); rx,ry=M('SUBTRACT',M('MULTIPLY',X,cr),M('MULTIPLY',Y,sr)),M('ADD',M('MULTIPLY',X,sr),M('MULTIPLY',Y,cr))
    def dens(ox,oz,seed,sc,lo,hi,base,evo):
        """mật độ tại hướng nhìn lệch (ox ngang theo phía nắng, oz lên)"""
        qx,qy,qz=M('ADD',rx,SUN.x*ox),M('ADD',ry,SUN.y*ox),M('ADD',Z,oz); p=vec(qx,qy,M('ADD',M('MULTIPLY',qz,1.75),M('MULTIPLY',t,evo)))
        big=n('TexNoise',{'Vector':vec(qx,qy,M('ADD',M('MULTIPLY',qz,.55),seed)),'Scale':sc*.62,'Detail':2,'Roughness':.5}).outputs['Fac']; bil=n('TexVoronoi',{'Vector':n('VectorMath',{0:p,1:(seed,seed*.7,0)},operation='ADD').outputs[0],'Scale':sc*1.9,'Detail':3.2,'Roughness':.52,'Lacunarity':2.15},feature='F1',normalize=True).outputs['Distance']; fi=n('TexNoise',{'Vector':p,'Scale':sc*5,'Detail':5,'Roughness':.6}).outputs['Fac']
        prof=n('MapRange',{0:qz,1:base,2:hi,3:0,4:1}).outputs[0]; body=M('SUBTRACT',M('ADD',M('MULTIPLY',big,1.75),M('ADD',M('MULTIPLY',M('SUBTRACT',.5,bil),1.15),M('MULTIPLY',M('SUBTRACT',fi,.5),.22))),M('ADD',lo,M('MULTIPLY',M('POWER',prof,.75),.62))); und=n('TexNoise',{'Vector':vec(qx,qy,seed+5),'Scale':sc*2.6,'Detail':3,'Roughness':.55}).outputs['Fac']; qb=M('ADD',qz,M('MULTIPLY',M('SUBTRACT',und,.5),base*1.25)); return M('MULTIPLY',body,n('MapRange',{0:qb,1:base-.30*base,2:base+.34*base,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0])
    def cumulus(sky,seed,sc,lo,hi,base,evo,a,cols,e=.035):
        d0=dens(0,0,seed,sc,lo,hi,base,evo); d1=dens(e*1.2,e*1.1,seed,sc,lo,hi,base,evo); al=M('MULTIPLY',n('MapRange',{0:d0,1:.02,2:.15,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0],a); lit=n('MapRange',{0:M('SUBTRACT',d0,d1),1:-.13,2:.17,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0]; up=n('MapRange',{0:Z,1:base,2:base+(hi-base)*.45,3:0,4:1},interpolation_type='SMOOTHSTEP').outputs[0]; lit=M('ADD',M('MULTIPLY',lit,M('ADD',.35,M('MULTIPLY',up,.65))),M('MULTIPLY',up,.12),clamp=True)
        c=n.ramp(lit,[(0,h(cols[0])),(.34,h(cols[1])),(.62,h(cols[2])),(1,h(cols[3]))]); c=n.mix(sw,c,n.ramp(lit,[(0,h('#B08A92')),(.4,h('#E0A98E')),(.7,h('#FFD7A0')),(1,h('#FFF1CF'))])); rim=M('MULTIPLY',M('SUBTRACT',1,n('MapRange',{0:d0,1:.02,2:.22,3:0,4:1}).outputs[0]),M('POWER',sw,3)); c=n.mix(M('MULTIPLY',rim,.7),c,(1.6,1.25,.8,1)); hz=n('MapRange',{0:Z,1:0,2:.16,3:.55,4:0}).outputs[0]; return n.mix(al,sky,n.mix(hz,c,sky))
    sky=cumulus(sky,11.3,1.35,.76,.74,.10,.006,.98,('#8C8FB8','#B7A6C6','#F0C9B6','#FFEFD8')); sky=cumulus(sky,4.2,3.0,.80,.26,.035,.003,.88,('#A7A3C2','#C4AEC6','#EEC4B4','#FFE6CC'),.02)
    # sương ven chân trời, đất
    hz=n('MapRange',{0:Z,1:-.01,2:.09,3:.75,4:0},interpolation_type='SMOOTHSTEP').outputs[0]; sky=n.mix(hz,sky,n.mix(sw,h('#E7C2B4'),h('#FFD49A'))); sky=n.mix(core,sky,(14,10,6,1))
    bg=n('Background',{'Color':sky,'Strength':strength}); amb=n.mix(sw,n.ramp(el,[(0,h('#B9A9BE')),(.15,h('#9FAEDD')),(1,h('#5B8CD6'))]),h('#E3C3A8')); b2=n('Background',{'Color':amb,'Strength':light}); lp=n('LightPath').outputs['Is Camera Ray']; mx=n('MixShader',{0:lp}); n.link(b2.outputs[0],mx.inputs[1]); n.link(bg.outputs[0],mx.inputs[2]); o=n('OutputWorld'); n.link(mx.outputs[0],o.inputs[0]); w.cycles.sampling_method='NONE' if 0 else 'AUTOMATIC'
    if sun_e: su=bpy.data.objects.new('nắng',bpy.data.lights.new('nắng','SUN')); s.collection.objects.link(su); su.data.energy=sun_e; su.data.color=(1,.74,.46); su.data.angle=.018; su.rotation_euler=(-SUN).to_track_quat('-Z','Y').to_euler()
    return w
def time(v): bpy.context.scene.world.node_tree.nodes['giờ'].outputs[0].default_value=v
