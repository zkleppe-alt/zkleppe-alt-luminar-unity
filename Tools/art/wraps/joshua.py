# Sir Joshua's heavy suit made ready for pieces.py: joshua.py <unpacked set> <out folder>
# The artist's cut-outs put on a plain page, turned the way the other sets lie, his tabard laid over his breastplate, and a sheath made for the greatsword.
import cv2,sys,os,numpy as np
SRC,OUT=sys.argv[1]+'/',sys.argv[2]+'/joshua/'; PAGE=np.array((118,112,114),np.uint8); N=1024
def cut(f):   # colour and mask, 1024 square
    a=cv2.imread(SRC+f+'.png',-1); q=N/max(a.shape[:2]); a=cv2.resize(a,None,fx=q,fy=q,interpolation=cv2.INTER_CUBIC)
    if a.shape[2]==3: return a,None
    m=(a[...,3]>140).astype(np.uint8); n,l,st,_=cv2.connectedComponentsWithStats(m); m=np.isin(l,[i for i in range(1,n) if st[i,4]>600]).astype(np.uint8); return a[...,:3],m
def lay(c,m): c=cv2.bilateralFilter(c,9,26,5); o=np.zeros((N,N,3),np.uint8)+PAGE; o[m>0]=c[m>0]; return o
def out(d,v,a): os.makedirs(OUT+d,exist_ok=True); cv2.imwrite(OUT+d+'/'+v+'.png',a)
half=lambda a:a if a is None else np.ascontiguousarray(a[::-1,::-1]); mir=lambda a:np.ascontiguousarray(a[:,::-1])
def do(src,dst,views,turn=()):
    for v,w in views:
        c,m=cut(src+'/'+v)
        if v in turn: c,m=half(c),half(m)
        out(dst,w,lay(c,m) if m is not None else c)
S3=(('front','front'),('outside','outside'),('back','back')); Z3=(('front','front'),('side','side'),('back','back')); T3=(('front','front'),('top','outside'),('back','back'))
do('01-shoulder-left-tree','01-shoulder',S3); do('03-upper-arm-elbow','02-upper-arm',T3); do('04-forearm-gauntlet','03-forearm',T3,('front','top')); do('06-belt','05-belt',Z3);   do('09-shin-guard','08-shin',S3)
do('11-helmet','10-helmet',Z3); do('12-gorget','11-gorget',Z3); do('15-undersuit','13-undersuit',Z3);  do('05-chest-back-plate','04-chest',Z3)
for v,h in (('front',.50),('outside',.50),('top',0)):   # his boots stop at the ankle: the greaves come down over them
    c,m=cut('10-boot/'+v); q=np.where(m.any(1))[0]; m[:int(q[0]+(q[-1]-q[0])*h)]=0; out('09-boot',v,lay(c,m))
for v,w in S3:   # thigh and knee only: the greave has its own piece
    c,m=cut('08-thigh-knee/'+v); m[712:]=0; out('07-thigh',w,lay(c,m))
for v in ('front','back'):   # one clean panel, between its bronze edges
    c,m=cut('13-tabard/'+v); p=np.zeros_like(m); x=506 if v=='front' else 511; cv2.fillPoly(p,[np.array([(x-121,0),(x+121,0),(x+121,794),(x,909),(x-121,794)])],1); out('14-tabard',v,lay(c,m*p))
do('13-tabard','14-tabard',(('side','side'),))
for v,w in S3:   # the plates alone: his belt and the strap that hangs from it are left off
    c,m=cut('07-hip-plate/'+v); m[:int(.150*N)]=0; m[:, :int(.388*N)]=0 if v!='back' else m[:, :int(.388*N)]; M=np.array([[2.05,0,-2.05*np.where(m.any(0))[0][0]+60],[0,1,0]],np.float32); c,m=[cv2.warpAffine(z,M,(N,N),flags=f) for z,f in ((c,cv2.INTER_CUBIC),(m,cv2.INTER_NEAREST))]; out('06-hip',w,lay(c,m))
for v,w in S3:   # his right shoulder, turned over: it's built as a left one and turned back
    c,m=cut('02-shoulder-right-castle/'+v); out('17-shoulder-right',w,lay(mir(c),mir(m)))
for v in ('front','back'):   # his tabard over his breastplate, from the neck to the belt
    c,m=cut('05-chest-back-plate/'+v); t,tm=cut('13-tabard/'+v); y0=np.where(tm.any(1))[0][0]; dk=((t.max(2)<62)&(tm>0)).astype(np.uint8); dk[y0+95:]=0; tm=tm*(1-cv2.dilate(cv2.morphologyEx(dk,cv2.MORPH_OPEN,np.ones((9,9),np.uint8)),np.ones((7,7),np.uint8))); r=np.where(m.any(1))[0]; q=np.where(tm.any(1))[0]; x=np.where(tm.any(0))[0]; H=r[-1]-r[0]; k=(H*.80)/((q[-1]-q[0])*.285); mid=(np.where(m.any(0))[0][[0,-1]].mean()); M=np.array([[k*.56,0,mid-k*.56*x[[0,-1]].mean()],[0,k,r[0]+H*.105-k*q[0]]],np.float32); t2=cv2.warpAffine(t,M,(N,N),flags=cv2.INTER_CUBIC); m2=cv2.warpAffine(tm,M,(N,N),flags=cv2.INTER_NEAREST)*cv2.erode(m,np.ones((3,3),np.uint8)); sh=cv2.GaussianBlur(m2.astype(np.float32),(0,0),9)[...,None]*.55; c=(c*(1-sh*(1-m2[...,None]))).astype(np.uint8); c[m2>0]=t2[m2>0]; out('04-chest',v,lay(c,m))
c,m=cut('14-greatsword/flat'); M=np.array([[.78,0,.22*N/2],[0,1,0]],np.float32); c,m=cv2.warpAffine(c,M,(N,N)),cv2.warpAffine(m,M,(N,N),flags=cv2.INTER_NEAREST); m=(cv2.GaussianBlur(m.astype(np.float32),(0,0),1.5)>.5).astype(np.uint8); out('12-sword-scabbard','sword-flat',lay(c,m))
r=np.where(m.any(1))[0]; H=r[-1]-r[0]; g=(cv2.GaussianBlur(m.astype(np.float32),(0,0),7)>.5).astype(np.uint8); g[:int(r[0]+H*.345)]=0; b=cv2.dilate(g,np.ones((5,5),np.uint8)); b[:int(r[0]+H*.345)]=0; d=cv2.distanceTransform(b,cv2.DIST_L2,5); y,xx=np.mgrid[0:N,0:N]; rng=np.random.RandomState(4); gr=cv2.GaussianBlur(rng.normal(0,1,(N,N)).astype(np.float32),(0,0),1.6)*9; base=np.array([24,34,30],np.float32)*(.62+.5*np.clip(d/16,0,1))[...,None]+gr[...,None]; bronze=np.array([48,88,134],np.float32)*(.80+.3*np.clip(d/12,0,1))[...,None]; t=(y-r[0]-H*.345)/(H*.655); band=((t<.05)|(t>.86)|(np.abs(t-.34)<.018)|(np.abs(t-.62)<.014)|(d<4.5))[...,None]; out('12-sword-scabbard','scabbard-flat',lay(np.where(band,bronze,base).clip(0,255).astype(np.uint8),b))
