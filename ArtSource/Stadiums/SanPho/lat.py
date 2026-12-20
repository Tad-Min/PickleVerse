"""Bước 2b. Quay đúng chiều những mặt dựng ngược, nhân đôi những tấm mỏng nhìn được cả hai mặt. python lat.py -> game/mat.npz"""
import numpy as np,sys; sys.stdout.reconfigure(encoding='utf-8'); O='../work/game/'; a=dict(np.load(O+'tat_ca.npz')); t=np.load(O+'thay.npz'); lt=a['lt']; ls=np.r_[0,np.cumsum(lt)[:-1]]; nf=len(lt); s,b,g,near=t['seen'].astype(float),t['back'].astype(float),t['gan'],t['near']
flip=(b>0)&(s<=.05*b)&((g==0)|(b>2)); both=(b>3)&(s>3)&~flip&(b>.05*s)
fi=np.repeat(np.arange(nf),lt); off=np.arange(len(fi))-ls[fi]; rev=ls[fi]+lt[fi]-1-off; idx=np.where(flip[fi],rev,np.arange(len(fi))); P,uv=a['p'][idx],a['uv'][idx]
D=np.nonzero(both)[0]; df=np.repeat(D,lt[D]); do=np.concatenate([np.arange(n)[::-1] for n in lt[D]]) if len(D) else np.zeros(0,int); di=ls[df]+do
out=dict(p=np.concatenate([P,a['p'][di]]),uv=np.concatenate([uv,a['uv'][di]]),sh=np.concatenate([a['sh'],a['sh'][D]+a['sh'].max()+1]),seen=np.concatenate([np.where(flip,b,s),b[D]]),gan=np.concatenate([g,g[D]*0]),near=np.concatenate([near,near[D]]))
for k in('lt','mi','sm','var','on'): out[k]=np.concatenate([a[k],a[k][D]])
np.savez(O+'mat.npz',**out); print('LẬT: quay',int(flip.sum()),'nhân đôi',len(D),'->',len(out['lt']),'mặt')
