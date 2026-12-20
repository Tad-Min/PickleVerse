"""Bảng màu bầu trời (không mây) theo độ cao và góc với mặt trời, cùng công thức sky.py và night.py. python troi.py -> work/xuat/"""
import numpy as np,math,json,sys; sys.stdout.reconfigure(encoding='utf-8')
def hx(h): h=h.lstrip('#'); c=np.array([int(h[i:i+2],16)/255 for i in(0,2,4)]); return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def ramp(f,st): x=np.array([s[0] for s in st]); c=np.array([hx(s[1]) if isinstance(s[1],str) else s[1] for s in st]); return np.stack([np.interp(f,x,c[:,i]) for i in range(3)],-1)
mr=lambda v,a,b,c=0,d=1:c+(d-c)*np.clip((v-a)/(b-a),0,1)
def sm(v,a,b,c=0,d=1): t=np.clip((v-a)/(b-a),0,1); return c+(d-c)*t*t*(3-2*t)
mix=lambda f,a,b:a*(1-f[...,None])+b*f[...,None]
W,H=256,256; u=np.linspace(-1,1,W); v=(np.arange(H)+.5)/H; SD,V=np.meshgrid(u,v); Z=np.sign(V-.08)*np.abs((V-.08)/.92)**2*np.where(V<.08,(.92/.08)**2*.06,1)   # 8% dưới là dưới chân trời (tới -0.06)
el=mr(Z,-.02,1); sw=mr(SD,-.6,1)**1.6
away=ramp(el,[(0,'#E8C3B0'),(.045,'#EDBDAE'),(.12,'#C7B4CB'),(.26,'#8FACD2'),(.52,'#5B8EC6'),(1,'#3A6CAB')]); near=ramp(el,[(0,'#FFCF8E'),(.06,'#FFCB92'),(.16,'#F3C5A2'),(.32,'#B9BCC9'),(.58,'#7CA4CC'),(1,'#4677B2')]); day=mix(sw,away,near); glow=mr(SD,0,1)**15; day=mix(glow,day,np.array([1.7,1.15,.60]))
n=ramp(el,[(0,'#34406E'),(.10,'#26346A'),(.28,'#16255A'),(.55,'#0D1944'),(1,'#081030')]); du=mr(SD,-.1,1)**2.2; n=mix(du*sm(Z,0,.42,1,0),n,ramp(el,[(0,'#C0604A'),(.07,'#8E4A66'),(.22,'#453A78'),(.5,'#16255A')])); n=mix(sm(Z,-.01,.16,1,0)*.55,n,hx('#6A4C5C'))
import os; os.makedirs('../work/xuat',exist_ok=True); np.savez('../work/game/troi.npz',ngay=day.astype(np.float32),dem=n.astype(np.float32)); print('TRỜI',day.max(),n.max())
