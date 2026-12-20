"""Bước 6. Ghi lưới và ảnh cho Unity. python xuat.py [luoi] [anh] -> ../work/xuat/"""
import os; os.environ['OPENCV_IO_ENABLE_OPENEXR']='1'
import numpy as np,json,sys,cv2,math; from PIL import Image; from scipy import ndimage as ni
sys.stdout.reconfigure(encoding='utf-8'); O='../work/game/'; X='../work/xuat/'; os.makedirs(X,exist_ok=True); do=sys.argv[1:] or ['luoi','anh']; L=lambda n:np.load(O+n+'.npy').astype(np.float32)
if 'luoi' in do:
    a=np.load(O+'mat.npz'); l=np.load(O+'luoi.npz'); P,lt,sm,sh=(a[k] for k in('p','lt','sm','sh')); ls=np.r_[0,np.cumsum(lt)[:-1]]; cls,page,AT,N,cen,gm,ar=(l[k] for k in('cls','page','at','N','cen','gm','ar'))
    man=[]; f=open(X+'luoi.bin','wb')
    def zone(c):
        x,y=c[:,0],c[:,1]; z=np.full(len(c),'bac',dtype='<U4'); z[y<-21]='nam'; z[(x>19.5)&(y<26)]='dong'; z[(x<-22)&(y<20.5)&(y>-27)]='tay'; z[(np.abs(x)<19.9)&(y>-21.2)&(y<20.75)]='san'; z[(np.abs(x)>64)|(y>41)|(y<-47)|(x<-37.5)|(x>48)]='xa'; z[(np.abs(x)<9.2)&(np.abs(y)<13.3)&(c[:,2]>.44)&(c[:,2]<2.2)]='ghe'; return z
    uni=lambda p:np.c_[p[:,0],p[:,2]-.45,p[:,1]].astype(np.float32); un=lambda n:np.c_[n[:,0],n[:,2],n[:,1]].astype(np.float32)
    def tri(t):
        """quạt tam giác của từng mặt, đảo chiều vì đổi trục"""
        s=np.r_[0,np.cumsum(t)[:-1]]; n=t-2; fi=np.repeat(np.arange(len(t)),n); o=np.arange(n.sum())-np.repeat(np.r_[0,np.cumsum(n)[:-1]],n); return np.c_[s[fi],s[fi]+o+2,s[fi]+o+1].astype(np.int64)
    def write(name,kind,v,t,**at):
        """gộp đỉnh trùng hoàn toàn, xếp tam giác theo thứ tự gần nhau, ghi ra"""
        keys=[np.round(v*5000).astype(np.int64)]+[np.round(x*(16000 if k=='uv' else 60 if k=='n' else 2000)).astype(np.int64) for k,x in at.items()]; _,ix,inv=np.unique(np.concatenate(keys,1),axis=0,return_index=True,return_inverse=True); inv=inv.ravel(); t=inv[t]; ok=(t[:,0]!=t[:,1])&(t[:,1]!=t[:,2])&(t[:,0]!=t[:,2]); t=t[ok]; v=v[ix]; at={k:x[ix] for k,x in at.items()}
        u,first=np.unique(t.ravel(),return_index=True); order=np.argsort(first); rm=np.empty(len(v),np.int64); rm[u[order]]=np.arange(len(u)); sel=u[order]; v=v[sel]; at={k:x[sel] for k,x in at.items()}; t=rm[t]
        e=dict(ten=name,loai=kind,dinh=len(v),tam=len(t),o=f.tell(),cot=[]); f.write(v.astype(np.float32).tobytes())
        for k,x in at.items(): e['cot'].append([k,x.shape[1]]); f.write(x.astype(np.float32).tobytes())
        f.write(t.astype(np.int32).tobytes()); man.append(e); print(f"{name:14s} đỉnh {len(v):7d} tam giác {len(t):7d}")
    def corners(F,P,lt,ls): return np.repeat(ls[F]-np.r_[0,np.cumsum(lt[F])[:-1]],lt[F])+np.arange(lt[F].sum())
    def norms(li,fi,P,sh,sm,N,ar):
        """pháp tuyến góc: mặt phẳng giữ nguyên, mặt mượt lấy trung bình trong mảnh"""
        n=N[fi].copy(); k=np.unique(np.c_[sh[fi],np.round(P[li]*5000).astype(np.int64)],axis=0,return_inverse=True)[1].ravel(); w=ar[fi][:,None]; s=np.zeros((k.max()+1,3)); np.add.at(s,k,N[fi]*w); s/=np.maximum(np.linalg.norm(s,axis=1),1e-9)[:,None]; q=sm[fi]; n[q]=s[k[q]]; return n
    z=zone(cen)
    def put(F,name,kind,uv=True):
        if not len(F): return
        li=corners(F,P,lt,ls); fi=np.repeat(F,lt[F]); n=norms(li,fi,P,sh,sm,N,ar); at=dict(n=un(n)); 
        if uv: at['uv']=AT[li]
        write(name,kind,uni(P[li]),tri(lt[F]),**at)
    for q in ('bac','xa'): put(np.nonzero((page==0)&((z=='xa') if q=='xa' else (z!='xa')))[0],'A0_'+q,'A0')
    for g_,n_ in ((1,'A1'),(3,'A2')):
        for q in ('san','dong','nam','tay','bac','xa','ghe'): put(np.nonzero((page==g_)&(z==q))[0],n_+'_'+q,n_)
    put(np.nonzero((page==2)&(cen[:,1]>20))[0],'K_bac','K'); put(np.nonzero((page==2)&(cen[:,1]<=20))[0],'K_khac','K')
    for g in range(6): put(np.nonzero((cls=='G')&(gm==g))[0],f'G_{g}',f'G{g}',False)
    put(np.nonzero(cls=='N')[0],'N','N',False)
    # vật nhỏ: màu theo đỉnh
    v=np.load(O+'v_chia.npz'); vP,vl,vs,vm,vN,vc=(v[k] for k in('p','lt','sh','sm','N','cen')); li0=np.load(O+'dinh_li.npy'); C=[]
    for b in('ngay','dem'): x=np.zeros((len(vP),3),np.float32); x[li0]=L('dinh_'+b); x=np.clip(x,0,2.2 if b=='ngay' else 48); pk=x.max(1,keepdims=True); x=x+(pk-x)*np.clip((pk-.9)*(.22 if b=='ngay' else .05),0,.34 if b=='ngay' else .16); C.append(x/np.maximum(pk/1.35,1) if b=='ngay' else x)
    fi=np.repeat(np.arange(len(vl)),vl); k=np.unique(np.c_[vs[fi],np.round(vP*2000).astype(np.int64),np.where(vm[fi][:,None],0,np.round(vN[fi]*4).astype(np.int64)+9)],axis=0,return_inverse=True)[1].ravel(); cnt=np.bincount(k)[:,None]
    for i in(0,1): s=np.zeros((k.max()+1,3)); np.add.at(s,k,C[i]); C[i]=(s/cnt)[k].astype(np.float32)
    vls=np.r_[0,np.cumsum(vl)[:-1]]; va=np.ones(len(vl)); vz=zone(vc); T=json.load(open(O+'ten.json',encoding='utf-8')); hills=np.array([T['mat'][str(i)].startswith('Núi') for i in range(len(T['mat']))])[v['mi']]; vz[np.array([T['mat'][str(i)].startswith('Chữ bảng') for i in range(len(T['mat']))])[v['mi']]&(np.abs(vc[:,1])>13)]='chu'
    for q in ('bac','san','dong','nam','tay','xa','ghe','chu'):
        F=np.nonzero(vz==q)[0]
        if not len(F): continue
        li=corners(F,vP,vl,vls); n=norms(li,fi[li],vP,vs,vm,vN,va); e=hills[fi[li]][:,None].astype(np.float32); vv=uni(vP[li]); d1,d2=np.c_[C[0][li],e],np.c_[C[1][li],e]; t=tri(vl[F]); nn=un(n)
        if q=='xa': d=np.load(O+'dem_them.npz'); m=len(vv); fv=d['fv']; vv=np.r_[vv,uni(fv)]; t=np.r_[t,d['ft'][:,::-1]+m]; nn=np.r_[nn,np.tile([[0,1,0]],(len(fv),1))]; d1=np.r_[d1,np.tile([[.35,.30,.26,0]],(len(fv),1))]; d2=np.r_[d2,np.tile([[14.,6.9,1.94,0]],(len(fv),1))]
        write('V_'+q,'V',vv,t,n=nn,ngay=d1,dem=d2)
    # tán cây
    q=np.load(O+'la_luoi.npz'); t=q['t'].reshape(-1,3); c=q['v'][t].mean(1); tz=zone(c); d1=np.c_[q['ngay'],q['w']]; d2=np.c_[q['dem'],q['w']]
    for s in ('bac','san','dong','nam','tay','xa'):
        T=t[tz==s][:,::-1]
        if len(T): u,i=np.unique(T.ravel(),return_inverse=True); write('L_'+s,'L',uni(q['v'][u]),i.reshape(-1,3),uv=q['uv'][u],ngay=d1[u],dem=d2[u])
    d=np.load(O+'dem_them.npz'); write('Non','Non',uni(d['v']),d['t'][:,::-1],n=un(d['n']),ngay=d['c'].astype(np.float32))
    f.close(); json.dump(man,open(X+'luoi.json','w',encoding='utf-8'),ensure_ascii=False,indent=0); print('TỔNG tam giác',sum(m['tam'] for m in man),'đỉnh',sum(m['dinh'] for m in man),os.path.getsize(X+'luoi.bin')/1e6,'MB')
if 'anh' in do:
    import subprocess,random; A_=X+'anh/'; os.makedirs(A_,exist_ok=True); W='../work/game/tam/'; os.makedirs(W,exist_ok=True)
    def s8(x): x=np.clip(x,0,1); return (np.where(x<=.0031308,x*12.92,1.055*x**(1/2.4)-.055)*255+.5).astype(np.uint8)
    def fill(x,ok):
        """lấp chỗ trống bằng điểm gần nhất để ảnh thu nhỏ không lẫn màu đen"""
        i=ni.distance_transform_edt(~ok,return_distances=False,return_indices=True); return x[tuple(i)]
    jobs=[]
    def exr(x,n,d=True): np.save(W+n+'.npy',x.astype(np.float32)); jobs.extend([W+n+'.npy',A_+n+'.exr','nhieu' if d else 'khong'])
    okc={}
    for k,n in (('A0','A'),('A1','B'),('A2','C')):
        c=L('mau_'+k); ok=c.sum(2)>0; c=fill(c,ok); Image.fromarray(s8(c)[::-1]).save(A_+f'SP_Colour{n}.jpg',quality=93,subsampling=0)
        for b,t in (('ngay','Day'),('dem','Night')): x=L(f'sang_{k}_{b}'); ok2=ok.reshape(2048,2,2048,2).any((1,3)); exr(np.clip(fill(x,ok2),0,24),f'SP_Light{n}_{t}')
    # kính: màu hoàn chỉnh + mặt nạ phản chiếu
    a=np.load(O+'mat.npz'); l=np.load(O+'luoi.npz'); T=json.load(open(O+'ten.json',encoding='utf-8')); mat={int(k):v for k,v in T['mat'].items()}; lt=a['lt']; ls=np.r_[0,np.cumsum(lt)[:-1]]; m=np.zeros((2048,2048),np.float32); ok=L('kinh_ngay').sum(2)>0
    for f in np.nonzero(l['page']==2)[0]:
        n=mat[a['mi'][f]]; v=1. if n.startswith('Kính') else .22 if n.startswith('Rèm') else .0; p=l['at'][ls[f]:ls[f]+lt[f]]*2048; cv2.fillPoly(m,[np.round(p*16).astype(np.int32)],v,shift=4)
    Image.fromarray((m*255).astype(np.uint8)[::-1]).save(A_+'SP_GlassMask.png')
    for b,t in (('ngay','Day'),('dem','Night')): exr(np.clip(fill(L('kinh_'+b),ok),0,30),'SP_Glass_'+t)
    # gạch: bỏ loang lớn (đã có trong ánh sáng), giữ viên và mạch
    mean=[]
    for g in range(6):
        c=L(f'gach_{g}_mau'); h=L(f'gach_{g}_cao')[:,:,0] if os.path.exists(O+f'gach_{g}_cao.npy') else c.mean(2); lo=np.stack([ni.gaussian_filter(c[:,:,i],90 if g!=4 else 60,mode='wrap') for i in range(3)],-1); M=c.mean((0,1))
        if g==0: # viên đỏ và viên xám loang riêng, không để viên này kéo màu viên kia
            rd=(ni.gaussian_filter(c[:,:,0]/np.maximum(c[:,:,2],1e-3),2)>3.1); q=np.zeros_like(c)
            for m_ in (rd,~rd): w=np.maximum(ni.gaussian_filter(m_.astype(np.float32),90,mode='wrap'),1e-3); t_=np.stack([ni.gaussian_filter(c[:,:,i]*m_,90,mode='wrap')/w for i in range(3)],-1); q[m_]=(c/np.maximum(t_,1e-4)*c[m_].mean(0))[m_]
            c=q
        else: c=c/np.maximum(lo,1e-4)*M
        if g>=4: # nhựa đường không lặp: trộn hai bản lệch nửa tấm
            r=np.roll(np.roll(c,512,0),512,1); rh=np.roll(np.roll(h,512,0),512,1); u=np.abs(np.linspace(-1,1,1024)); w=np.clip((np.maximum.outer(u,u)-.62)/.34,0,1); w=(w*w*(3-2*w)); c=c*(1-w[...,None])+r*w[...,None]; h=h*(1-w)+rh*w
        mean.append(M); Image.fromarray(s8(c)[::-1]).save(A_+f'SP_Tile{g}.png')
        h=ni.gaussian_filter(h,1.0,mode='wrap'); gy,gx=np.gradient(np.pad(h,1,mode='wrap')); gx,gy=gx[1:-1,1:-1],gy[1:-1,1:-1]; k=2.2 if g<4 else 3.; n=np.dstack([-gx*k,-gy*k,np.ones_like(h)]); n/=np.linalg.norm(n,axis=2,keepdims=True); Image.fromarray(((n*.5+.5)*255+.5).astype(np.uint8)[::-1]).save(A_+f'SP_Tile{g}_N.png')
    # mặt đất nhìn từ trên: ánh sáng x loang x ướt
    P=a['p']; gi=np.zeros((2048,2048),np.uint8)+255
    for f in np.nonzero(l['cls']=='G')[0]: p=P[ls[f]:ls[f]+lt[f]]; q=(np.c_[(p[:,0]-1)/51.2+.5,p[:,1]/51.2+.5]*2048); cv2.fillPoly(gi,[np.round(q*16).astype(np.int64).clip(-10**8,10**8).astype(np.int32)],int(l['gm'][f]),shift=4)
    c=L('mau_G'); cd=L('mau_G_dem'); has=(gi<6)&(c.sum(2)>0); Mi=np.stack(mean); st=np.ones((2048,2048,3),np.float32); st[has]=c[has]/Mi[gi[has]]; w=ni.gaussian_filter(has.astype(np.float32),9); st=np.stack([ni.gaussian_filter(np.where(has,st[:,:,i],0),9)/np.maximum(w,1e-3) for i in range(3)],-1).clip(.2,2.2); st[w<.02]=1
    wet=np.ones((2048,2048),np.float32); wet[has]=(cd[has].sum(1)/np.maximum(c[has].sum(1),1e-4)).clip(.2,1.1); wet=ni.gaussian_filter(wet,1.2); pd=np.where(gi==4,(.64-wet)/(.64-.35),(.74-wet)/(.74-.53)).clip(0,1); pd[~has|(gi==5)]=0; Image.fromarray((ni.gaussian_filter(pd,1.5)*255).astype(np.uint8)[::-1]).resize((1024,1024),Image.LANCZOS).save(A_+'SP_Wet.png')
    for b,t in (('ngay','Day'),('dem','Night')):
        x=L('dat_gan_'+b); ok=x.sum(2)>0; y=fill(x,ok)*st*(wet[...,None] if b=='dem' else 1); exr(np.clip(y,0,16),'SP_GroundNear_'+t); x=L('dat_xa_'+b); ok=x.sum(2)>0; y=fill(x,ok)*(.66 if b=='dem' else .95); exr(np.clip(y,0,16),'SP_GroundFar_'+t)
    # bóng nắng và đèn trên sân
    s=L('san_ngay').mean(2); s=np.clip(s/np.percentile(s,97),0,1); n=L('san_dem'); g=np.sqrt(np.clip(n.max(2)/1.2,0,1)); s,g=[cv2.fastNlMeansDenoising((ni.gaussian_filter(q,.7)*255).astype(np.uint8),None,6,5,11) for q in(s,g)]; M_=np.dstack([s,g,np.zeros_like(s)]); Image.fromarray(M_[::-1]).save(A_+'SP_CourtMask.png'); X0,X1,Y0,Y1=[int((v_+15)/30*2048) for v_ in(5.3,9.38,-4.8,2.4)]; M_[Y0:Y1,X0:X1,0]=np.percentile(s[Y0:Y1,X0:X1],92); Image.fromarray(M_[::-1]).save(A_+'SP_CourtMaskOutdoor.png'); print('SÂN đèn',n.reshape(-1,3).mean(0),'nắng',s.mean()/255)
    # tán lá
    q=np.load(O+'la_anh.npy').astype(np.float32); al=q[:,:,3]; rgb=fill(q[:,:,:3],al>.35); Image.fromarray(np.dstack([s8(rgb*.25),(np.clip(al,0,1)*255+.5).astype(np.uint8)])[::-1]).save(A_+'SP_Leaves.png')
    # mây, trời, trăng, phản chiếu, hạt
    m0,m1=[cv2.imread(O+f'may_{i}.exr',cv2.IMREAD_UNCHANGED)[:,:,2::-1] for i in(0,1)]; y=np.dstack([m0[:,:,0],m0[:,:,1],m0[:,:,2],m1[:,:,2]]); y=cv2.resize(y,(8192,1024),interpolation=cv2.INTER_AREA); Image.fromarray((np.clip(y,0,1)*255+.5).astype(np.uint8)).save(A_+'SP_Clouds.png'); print('MÂY',y.mean((0,1)))
    v=cv2.imread(O+'may_vom.exr',cv2.IMREAD_UNCHANGED)[:,:,2::-1]; Image.fromarray((np.clip(v,0,1)*255+.5).astype(np.uint8)).save(A_+'SP_HighClouds.png')
    t=np.load(O+'troi.npz'); exr(t['ngay'],'SP_Sky_Day',False); exr(t['dem'],'SP_Sky_Night',False)
    for b,n in (('ngay','Day'),('dem','Night')): x=cv2.imread(O+f'pano_{b}.exr',cv2.IMREAD_UNCHANGED)[::-1,:,2::-1]; exr(np.clip(x,0,24),'SP_Pano_'+n,False)
    rg=np.random.default_rng(3); no=lambda n,o:sum(ni.gaussian_filter(rg.standard_normal((n,n)),s_,mode='wrap')*s_*w_ for s_,w_ in o)
    z=no(512,((.7,.5),(2,1.),(7,.9),(22,.6))); z=(z-z.mean())/z.std(); Image.fromarray(np.clip(128+z*34,0,255).astype(np.uint8)).save(A_+'SP_Grain.png')
    z=no(256,((5,1.),(14,1.4),(30,1.))); z=(z-z.min())/(z.max()-z.min()); Image.fromarray((np.clip((z-.25)*2,0,1)*255).astype(np.uint8)).save(A_+'SP_Moon.png')
    z=no(512,((5,1.),(11,1.),(24,.8))); z/=z.std(); gy,gx=np.gradient(np.pad(z,1,mode='wrap')); n=np.dstack([-gx[1:-1,1:-1]*4,-gy[1:-1,1:-1]*4,np.ones((512,512))]); n/=np.linalg.norm(n,axis=2,keepdims=True); Image.fromarray(((n*.5+.5)*255).astype(np.uint8)).save(A_+'SP_Ripple_N.png')
    for f in os.listdir(A_): f.endswith('.exr') and os.remove(A_+f)
    print(subprocess.run(['D:/Blender/blender.exe','--background','--factory-startup','--python','exr.py','--']+[os.path.abspath(j).replace('\\','/') if i%3<2 else j for i,j in enumerate(jobs)],capture_output=True,text=True,encoding='utf-8',errors='ignore').stdout.count('EXR '),'EXR')
    print('ẢNH',round(sum(os.path.getsize(A_+f) for f in os.listdir(A_))/1e6,1),'MB')
if 'them' in do or 'luoi' in do:
    e=json.load(open(O+'dem_them.json',encoding='utf-8')); h={}
    for n,p,d in e['pha']: h.setdefault((p[0]>0,p[1]>0),[]).append(p)
    json.dump(dict(den=[[float(np.mean([q[0] for q in v])),float(np.mean([q[2] for q in v]))-.45-.1,float(np.mean([q[1] for q in v]))] for v in h.values()],ghe=[[x,z-.45+.415,y,math.degrees(math.atan2(math.sin(r),-math.cos(r)))] for x,y,z,r in e['ghe']]),open(X+'them.json','w')); print('THÊM: đèn pha',len(h),'ghế',len(e['ghe']))
