"""Bước 3. Bỏ mặt khuất, chia lớp, trải phẳng, xếp vào ảnh. python trai.py -> ../work/game/luoi.npz"""
import numpy as np,json,sys,collections,math,time
sys.stdout.reconfigure(encoding='utf-8'); OUT='D:/Github/PickleVerse/BlenderWork/san_pho/work/game/'
a=np.load(OUT+'mat.npz'); T=json.load(open(OUT+'ten.json',encoding='utf-8')); mat={int(k):v for k,v in T['mat'].items()}; ten={int(k):v for k,v in T['ten'].items()}; th=a
P,lt,mi,sm,var,uv,sh,on=(a[k] for k in('p','lt','mi','sm','var','uv','sh','on')); nf=len(lt); ls=np.r_[0,np.cumsum(lt)[:-1]]; seen,near=th['seen'],th['near']
# pháp tuyến, diện tích từng mặt
fi=np.repeat(np.arange(nf),lt); cen=np.add.reduceat(P,ls)/lt[:,None]; nx=np.arange(len(P))+1; nx[ls+lt-1]=ls; cr=np.cross(P-cen[fi],P[nx]-cen[fi]); N=np.add.reduceat(cr,ls)/2; ar=np.linalg.norm(N,axis=1); N=N/np.maximum(ar,1e-12)[:,None]
hill=np.array([mat[m].startswith('Núi') for m in range(len(mat))])[mi]&((cen*N).sum(1)<np.abs(cen).sum(1)*.3); keep=(seen>0)|(a['gan']>0)|hill; near=np.where(hill,np.minimum(near,150),near)
# giữ thêm mặt kề cùng mảnh, gần cùng hướng, để không hở khi nhìn từ chỗ khác
key=np.round(N*3).astype(int); kk=np.unique(np.c_[sh,key],axis=0,return_inverse=True)[1].ravel(); g=np.bincount(kk,keep)>0; big=np.bincount(kk,ar); keep=keep|(g[kk]&(big[kk]<3))
nearg=np.full(kk.max()+1,1e9); np.minimum.at(nearg,kk,near); near=np.minimum(near,np.where(keep,nearg[kk],1e9)); keep&=ar>1e-7
base=np.array([mat[m].split('.')[0] for m in range(len(mat))]); bm=base[mi]
isx=(np.abs(cen[:,0])>64)|(cen[:,1]>41)|(cen[:,1]<-47)|(cen[:,0]<-37.5)|(cen[:,0]>48)
GM={'Gạch vỉa hè':0,'Gạch Bát Tràng':1,'Gạch sân đình':2,'Gạch bông':3,'Nhựa đường':4,'Nền cỏ':5}; cls=np.array(['?']*nf,dtype='<U2'); isg=np.isin(bm,list(GM))&(N[:,2]>.9); cls[isg]='G'; cls[bm=='Nước ao']='N'
glass=np.isin(bm,['Kính','Rèm sáng','Trong nhà'])|np.char.startswith(bm,'Kính'); FV=('Dây','Gân lá','Thân tre','Quả','Chai','Mây','Bẹ','Sơn xe','Cao su','Chữ','Cuống','Đài','Lồng','Đèn','Bóng','Đui','cánh','Lá','Hàng','Sứ','Núi','Nền cỏ','Vạch','Cờ','Diều','Tua')
fv=np.zeros(nf,bool)
for q in FV: fv|=np.char.startswith(bm,q)
s2=np.repeat(sh,lt); lo=np.full((sh.max()+1,3),1e9); hi=-lo; np.minimum.at(lo,s2,P); np.maximum.at(hi,s2,P); dm=np.sort(hi-lo,axis=1); ns=np.full(sh.max()+1,1e9); np.minimum.at(ns,sh[keep],near[keep]); u=.00075*ns; tiny=(dm[:,2]/u<6)|((dm[:,1]/u<1.1)&(dm[:,2]/u<60)); print('bỏ vì quá nhỏ',int((lt-2)[keep&tiny[sh]].sum())); keep&=~tiny[sh]|hill
# ---- đảo: mặt có toạ độ sẵn -> cả mảnh một đảo; còn lại gom theo mặt phẳng
has=np.isfinite(np.add.reduceat(uv[:,0],ls)); off=(cen*N).sum(1); isl=np.where(has,0,1+0)
K=np.nonzero(keep&(cls=='?'))[0]; kq=np.c_[sh[K],np.where(has[K],-9999,0),np.where(has[K,None],0,np.round(N[K]*12).astype(int)),np.where(has[K],0,np.round(off[K]/.04).astype(int))]; _,il=np.unique(kq,axis=0,return_inverse=True); il=il.ravel(); nI=il.max()+1
UV=uv.copy().astype(np.float64); order=np.argsort(il,kind='stable'); bd=np.r_[0,np.cumsum(np.bincount(il))]
cu=np.load(OUT+'cu_sang.npz'); from scipy.spatial import cKDTree; d_,ix=cKDTree(np.c_[cu['cen'],cu['N']*.5]).query(np.c_[cen,N*.5]); Lf=np.where(d_<.25,cu['L'][ix],.8)   # độ sáng lượt trước: chỗ tối cần ít điểm ảnh hơn
LI=np.zeros(nI);W=np.zeros(nI);H=np.zeros(nI);nr=np.zeros(nI);S=np.zeros(nI,int);AI=np.zeros(nI); tb=np.zeros(nI,bool)
for i in range(nI):
    F=K[order[bd[i]:bd[i+1]]]; li=np.concatenate([np.arange(ls[f],ls[f]+lt[f]) for f in F])
    if not has[F[0]]:
        n=N[F[np.argmax(ar[F])]]; f=F[np.argmax(ar[F])]; q=P[ls[f]:ls[f]+lt[f]]; e=np.roll(q,-1,0)-q; u=e[np.argmax((e*e).sum(1))].astype(float); u/=np.linalg.norm(u)+1e-12; v=np.cross(n,u); UV[li,0]=P[li]@u; UV[li,1]=P[li]@v
    m=UV[li].min(0); UV[li]-=m; W[i],H[i]=UV[li].max(0); nr[i]=near[F].min(); LI[i]=(Lf[F]*ar[F]).sum()/max(ar[F].sum(),1e-9); S[i]=sh[F[0]]; AI[i]=ar[F].sum(); tb[i]=has[F[0]]
nr*=np.clip((.45/(LI+.03))**.42,1,3.2)
# ---- lớp theo mảnh
bi=np.zeros(S.max()+1); np.maximum.at(bi,S,np.where((np.minimum(W,H)>=np.where(tb,.34,.13))&(AI>=.30),AI,0)); fA=bi[S]>0
mF=np.full(nI,-1); mF[il]=K; f0=mF; gl=glass[f0]; x=isx[f0]; isV=fv[f0]|x|~fA; kl=np.where(isV&~(gl&~x&(AI>.10)),'V',np.where(gl&~x,'K','A')); cls[K]=kl[il]
cls[~keep]='-'
for c in 'GNAKV': q=cls==c; print('LỚP',c,'mặt',q.sum(),'tam giác',int((lt[q]-2).sum()),'m²',round(float(ar[q].sum()),1))
# ---- xếp ảnh
def pack(rects,w):
    """xếp hình chữ nhật (px) theo đường chân trời; trả về vị trí, chiều cao"""
    o=sorted(range(len(rects)),key=lambda i:(-rects[i][1],-rects[i][0])); sky=[[0,0,w]]; pos=[None]*len(rects); hmax=0
    for i in o:
        rw,rh=rects[i]; best=None
        for j in range(len(sky)):
            x=sky[j][0]
            if x+rw>w: break
            y=0; k=j; rem=rw
            while rem>0: y=max(y,sky[k][1]); rem-=sky[k][2]; k+=1
            if best is None or y<best[0]: best=(y,x,j)
        y,x,j=best; pos[i]=(x,y); hmax=max(hmax,y+rh); new=[x,y+rh,rw]; k=j; end=x+rw; tail=[]
        while k<len(sky) and sky[k][0]<end:
            s=sky[k]
            if s[0]+s[2]>end: tail=[[end,s[1],s[0]+s[2]-end]]
            k+=1
        sky[j:k]=[new]+tail
        m=[sky[0]]
        for s in sky[1:]:
            if s[1]==m[-1][1]: m[-1][2]+=s[2]
            else: m.append(s)
        sky=m
    return pos,hmax
def atlas(ids,wpx,hpx,tmin,tmax,pad,tag):
    lo,hi=.2,20
    for it in range(14):
        k=math.sqrt(lo*hi); t=np.maximum(np.clip(nr[ids]*.00075*k,tmin,tmax),np.maximum(W[ids],H[ids])/(wpx-2*pad-8)); pw=np.ceil(np.maximum(W[ids]/t,2))+pad*2; ph=np.ceil(np.maximum(H[ids]/t,2))+pad*2; big_=np.maximum(pw,ph)>wpx
        if (pw*ph).sum()>wpx*hpx*.97: lo=k; continue
        rot=(ph>pw)|False; R=[(int(max(a_,b_)),int(min(a_,b_))) for a_,b_ in zip(pw,ph)]
        if max(r[0] for r in R)>wpx: lo=k; continue
        pos,h=pack(R,wpx)
        if h<=hpx: hi=k; best=(k,t,pw,ph,rot,pos,h)
        else: lo=k
        if hi/lo<1.02: break
    k,t,pw,ph,rot,pos,h=best; print('ẢNH',tag,'đảo',len(ids),'hệ số',round(k,2),'mm/px giữa',round(float(np.median(t))*1000,1),'nhỏ nhất',round(float(t.min())*1000,1),'cao',h,'/',hpx,flush=True); return t,pw,ph,rot,pos
AT=np.zeros((len(P),2),np.float32); page=np.full(nf,-1,np.int8); lof=lambda F:np.concatenate([np.arange(ls[f],ls[f]+lt[f]) for f in F])
def put(ids,wpx,hpx,tmin,tmax,pad,tag,pg):
    t,pw,ph,rot,pos=atlas(ids,wpx,hpx,tmin,tmax,pad,tag)
    for j,i in enumerate(ids):
        F=K[order[bd[i]:bd[i+1]]]; li=lof(F); q=UV[li]/np.array([max(W[i],1e-9),max(H[i],1e-9)])*np.array([pw[j]-2*pad,ph[j]-2*pad])+pad
        if rot[j]: q=np.c_[ph[j]-q[:,1],q[:,0]]
        AT[li]=(q+np.array(pos[j]))/np.array([wpx,hpx]); page[F]=pg
c0=cen[f0]; north=(c0[:,1]>20.6); gan_=~north&(((np.abs(c0[:,0])<19.9)&(c0[:,1]>-21.2))|(c0[:,0]<-19.9)&(c0[:,1]>-27)); A=np.nonzero(kl=='A')[0]; Kk=np.nonzero(kl=='K')[0]
put(A[north[A]],4096,4096,.006,.12,3,'A0 phía bắc',0); put(A[gan_[A]],4096,4096,.006,.12,3,'A1 quanh sân',1); put(A[~north[A]&~gan_[A]],4096,4096,.006,.12,3,'A2 đông nam',3); put(Kk,2048,2048,.006,.08,3,'K kính',2)
np.savez(OUT+'luoi.npz',cls=cls,page=page,at=AT,N=N,ar=ar,cen=cen,near=near,gm=np.array([GM.get(b,-1) for b in bm],np.int8))
