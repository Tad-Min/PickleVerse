"""Chia nhỏ mặt dài của vật nhỏ để màu theo đỉnh bắt được vệt sáng dọc cột, dọc xà. python chia.py -> game/v_chia.npz"""
import numpy as np,json,sys; sys.stdout.reconfigure(encoding='utf-8'); O='../work/game/'; a=np.load(O+'mat.npz'); l=np.load(O+'luoi.npz'); P,lt,mi,sm,var,sh=(a[k] for k in('p','lt','mi','sm','var','sh')); ls=np.r_[0,np.cumsum(lt)[:-1]]; F=np.nonzero(l['cls']=='V')[0]; cen=l['cen']
far=(np.abs(cen[:,0])>64)|(cen[:,1]>41)|(cen[:,1]<-47)|(cen[:,0]<-37.5)|(cen[:,0]>48)
NP=[];NL=[];SRC=[];L0=1.1
q4=F[(lt[F]==4)&~far[F]]; Q=P[ls[q4][:,None]+np.arange(4)]; e0=np.linalg.norm(Q[:,1]-Q[:,0],axis=1); e1=np.linalg.norm(Q[:,2]-Q[:,1],axis=1); n0=np.clip(np.ceil(np.maximum(e0,np.linalg.norm(Q[:,3]-Q[:,2],axis=1))/L0),1,14).astype(int); n1=np.clip(np.ceil(np.maximum(e1,np.linalg.norm(Q[:,0]-Q[:,3],axis=1))/L0),1,14).astype(int)
for a0,a1 in np.unique(np.c_[n0,n1],axis=0):
    s=(n0==a0)&(n1==a1); q=Q[s]
    for i in range(a0):
        for j in range(a1):
            g=lambda u,v:(q[:,0]*(1-u)*(1-v)+q[:,1]*u*(1-v)+q[:,2]*u*v+q[:,3]*(1-u)*v); NP.append(np.stack([g(i/a0,j/a1),g((i+1)/a0,j/a1),g((i+1)/a0,(j+1)/a1),g(i/a0,(j+1)/a1)],1).reshape(-1,3)); NL.append(np.full(s.sum(),4)); SRC.append(q4[s])
r=F[(lt[F]!=4)|far[F]]; li=np.repeat(ls[r]-np.r_[0,np.cumsum(lt[r])[:-1]],lt[r])+np.arange(lt[r].sum()); NP.append(P[li]); NL.append(lt[r]); SRC.append(r)
p=np.concatenate(NP).astype(np.float32); t=np.concatenate(NL).astype(np.int32); s=np.concatenate(SRC); np.savez(O+'v_chia.npz',p=p,lt=t,mi=mi[s],sm=sm[s],var=var[s],sh=sh[s],N=l['N'][s],cen=cen[s],src=s); print('CHIA: mặt',len(F),'->',len(t),'tam giác',int((t-2).sum()))
