"""strip.py <dir> <out.jpg> <cols> <w> <frames...>  (missing frames are skipped)"""
import cv2,os,sys,numpy as np
d,o,c,w=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]); r=[]
fs=[]
for a in sys.argv[5:]:
    if '-' in a:
        q=[int(x) for x in a.split('-')]; fs+=list(range(q[0],q[1]+1,q[2]))
    else: fs.append(int(a))
for f in fs:
    p='%s/f_%04d.png'%(d,f)
    if os.path.exists(p):
        i=cv2.resize(cv2.imread(p),(w,w*9//16),interpolation=cv2.INTER_AREA); cv2.putText(i,'%d %.2fs'%(f,f/(30.0*int(os.environ.get('PKV_SUB','1')))),(6,18),0,.5,(255,255,255),1,cv2.LINE_AA); r.append(i)
while len(r)%c: r.append(r[0]*0)
cv2.imwrite(o,np.vstack([np.hstack(r[i:i+c]) for i in range(0,len(r),c)]),[1,88])
