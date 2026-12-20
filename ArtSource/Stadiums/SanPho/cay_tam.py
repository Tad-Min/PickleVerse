"""Bước 5. Tán cây: mỗi chùm lá thành vài tấm ảnh, lá to rời thành hình thoi hai tam giác; màu lấy trung bình từ lá thật đã nướng. python cay_tam.py -> game/la_luoi.npz"""
import numpy as np,json,sys,math,collections; from scipy.spatial import cKDTree
sys.stdout.reconfigure(encoding='utf-8'); OUT='../work/game/'; q=np.load(OUT+'la.npz'); inf=json.load(open(OUT+'la_o.json',encoding='utf-8')); rn=np.random.default_rng(5)
ins,p,lt,mi,mw,src=q['ins'],q['p'],q['lt'],q['mi'],q['mw'].reshape(-1,4,4),q['src']; T=json.load(open(OUT+'ten.json',encoding='utf-8')); mat={int(k):v for k,v in T['mat'].items()}; ls=np.r_[0,np.cumsum(lt)[:-1]]; cen=np.add.reduceat(p,ls)/lt[:,None]; R=[np.load(OUT+f'la_{b}.npy').astype(np.float32) for b in('ngay','dem')]; dep=q['dep']; Lm=[r@np.array([.3,.6,.1],np.float32) for r in R]; base=ls; st=np.r_[0,np.cumsum(np.bincount(ins,minlength=len(src)))]
X=p[ls+1]-p[ls]; Y=p[ls+lt-1]-p[ls]; area=np.linalg.norm(np.cross(X,Y),axis=1)
V=[];U=[];C1=[];C2=[];W=[];TR=[];ZN=[];nv=0
def emit(v,uv,c1,c2,w,t):
    global nv; V.append(v);U.append(uv);C1.append(c1);C2.append(c2);W.append(w);TR.append(np.asarray(t)+nv); nv+=len(v)
pick={'chùm đa 2':'chùm đa 0','chùm đa 3':'chùm đa 1','chùm phượng 2':'chùm phượng 0','hoa phượng 2':'hoa phượng 0','chùm bàng 2':'chùm bàng 0','chùm sấu 2':'chùm sấu 0','chùm tre 1':'chùm tre 0','chùm tre 2':'chùm tre 0'}
# cây của mỗi chùm: dùng cả chùm bên cạnh cùng loại để màu không giật
kind=lambda n:'hoa' if n.startswith('hoa') else n.split(' ')[1] if n.startswith('chùm') else n
G=collections.defaultdict(list)
for i,n in enumerate(src): G[kind(str(n))].append(i)
cnt=collections.Counter(); solid=np.array(inf['đặc'])
SEG={'lá cau1':2,'lá cau2':2,'lá dừa':2,'lá chuối':2,'lá sứ':2,'bụi chậu':3,'lưỡi hổ':3,'khóm cỏ':2}
for k,L in G.items():
    n0=str(src[L[0]]); f=np.concatenate([np.arange(st[i],st[i+1]) for i in L])
    if n0.startswith(('chùm','hoa','giay','dây rủ','rào cây')):
        sub=f[rn.random(len(f))<min(1,400000/len(f))]; tr=cKDTree(cen[sub])
        for i in L:
            n=str(src[i]); d=inf[pick.get(n,n)]; lo,hi=np.array(d['lo']),np.array(d['hi']); c=(lo+hi)/2; M=mw[i].astype(np.float64); Q=[]; yaw0=rn.random()*math.pi; hd=n.startswith('rào cây')
            vs={o['nhin']:o for o in d['o']}
            if 0 in vs: # tấm trên, hơi vồng và nghiêng
                o=vs[0]; hw,hh=o['w']/2,o['h']/2; tl=rn.normal(0,.16,2); z=c[2]+(hi[2]-lo[2])*.16; e=[(-1,-1),(1,-1),(1,1),(-1,1)]; Q.append((np.array([(c[0]+a*hw,c[1]+b*hh,z+a*hw*tl[0]+b*hh*tl[1]-.10*(hi[2]-lo[2])) for a,b in e]),o['uv'],'t'))
            o=vs[1]; hw,hh=o['w']/2,o['h']/2; m=1 if hd else 3 if not n.startswith('dây rủ') else 2
            if hd: 
                Q+= [(np.array([(lo[0],y,lo[2]),(hi[0],y,lo[2]),(hi[0],y,hi[2]),(lo[0],y,hi[2])]),o['uv'],'s') for y in (lo[1]+.03,c[1],hi[1]-.03)]; zt=hi[2]-.09; u=o['uv']; Q.append((np.array([(lo[0],lo[1],zt),(hi[0],lo[1],zt),(hi[0],hi[1],zt),(lo[0],hi[1],zt)]),[u[0],u[1]+(u[3]-u[1])*.25,u[2],u[3]-(u[3]-u[1])*.12],'t'))
            else:
                for j in range(m):
                    a=yaw0+math.pi*j/m; dx,dy=math.cos(a),math.sin(a); ln=rn.normal(0,.10); nrm=(-dy*ln*hh,dx*ln*hh); Q.append((np.array([(c[0]+sx*dx*hw+sz*nrm[0],c[1]+sx*dy*hw+sz*nrm[1],c[2]+sz*hh) for sx,sz in ((-1,-1),(1,-1),(1,1),(-1,1))]),o['uv'],'s'))
            for P_,uv,t in Q:
                v=P_@M[:3,:3].T+M[:3,3]; cc=(c@M[:3,:3].T)+M[:3,3]; s_=(v*.62+cc*.38); di,ix=tr.query(s_,k=48); r0=np.linalg.norm(v-cc,axis=1).mean()*.35+1e-3; w=(np.exp(-(di/r0)**2)+1e-4)*(.12+dep[sub[ix]])**1.5; cc_=[]
                for r,lm in zip(R,Lm): z=w*(lm[sub[ix]]+.01)**(.6 if r is R[0] else .25); z/=z.sum(1,keepdims=True); cc_.append((r[sub[ix]]*z[:,:,None]).sum(1))
                c1,c2=cc_; c2=c2/(1+.75*c2.max(1,keepdims=True))   # cây ngay dưới đèn không cháy sáng
                fl=rn.random()<.5; u0,u1=(uv[2],uv[0]) if fl else (uv[0],uv[2]); emit(v.astype(np.float32),np.array([(u0,uv[1]),(u1,uv[1]),(u1,uv[3]),(u0,uv[3])],np.float32),c1,c2,np.array([.55,.55,1,1],np.float32) if t=='s' else np.full(4,.9,np.float32),[0,1,2,0,2,3]); cnt[k]+=2
    else:
        sg=SEG.get(n0,1 if not n0.startswith('lá sen') else 0)
        for i in L:
            n=str(src[i]); F=np.arange(st[i],st[i+1]); sg=SEG.get(n,0)
            if not sg or len(F)%sg: # lá sen: giữ nguyên
                for a in F: l=np.arange(ls[a],ls[a]+lt[a]); emit(p[l],np.tile(solid,(len(l),1)).astype(np.float32),np.tile(R[0][a],(len(l),1)),np.tile(R[1][a],(len(l),1)),np.full(len(l),.15,np.float32),sum([[0,j,j+1] for j in range(1,len(l)-1)],[])); cnt[k]+=len(l)-2
                continue
            m=len(F)//sg; a=F.reshape(m,sg); grow=1.
            if n=='khóm cỏ': a=a[rn.permutation(m)[:15]]; grow=2.1
            f0,f1,fm=a[:,0],a[:,-1],a[:,sg//2]; v0l,v0r=p[ls[f0]],p[ls[f0]+1]; v1r,v1l=p[ls[f1]+2],p[ls[f1]+3]; ml,mr=p[ls[fm]],p[ls[fm]+1]; mid=(ml+mr)/2; ml,mr=mid+(ml-mid)*grow,mid+(mr-mid)*grow; tip=(v1l+v1r)/2; rt=(v0l+v0r)/2
            if n=='lá chuối': v=np.stack([v0l,v0r,v1r,v1l],1); 
            else: v=np.stack([rt,mr,tip,ml],1)
            c1,c2=[np.repeat(r[a].mean(1),4,0) for r in R]; ww=np.tile(np.array([.2,.5,1,.5],np.float32) if n!='lá chuối' else np.array([.3,.3,.7,.7],np.float32),len(a)); t=(np.arange(len(a))[:,None]*4+np.array([0,1,2,0,2,3])).ravel(); emit(v.reshape(-1,3),np.tile(solid,(len(a)*4,1)).astype(np.float32),c1,c2,ww*(1 if n not in('bụi chậu','lưỡi hổ','khóm cỏ') else .25),t); cnt[k]+=len(a)*2
np.savez(OUT+'la_luoi.npz',v=np.concatenate(V),uv=np.concatenate(U),ngay=np.concatenate(C1).astype(np.float32),dem=np.concatenate(C2).astype(np.float32),w=np.concatenate(W),t=np.concatenate(TR).astype(np.int32)); print('TÁN CÂY XONG: đỉnh',nv,'tam giác',sum(cnt.values()),dict(cnt))
