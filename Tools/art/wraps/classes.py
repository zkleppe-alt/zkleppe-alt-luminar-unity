# The three classes' suits (Striker, Guardian, Psalmist) made ready for pieces.py: classes.py <folder with striker/ guardian/ psalmist/> <out folder>
# The artist's cut-outs put on a plain page under the numbers the other sets go by; arms laid along as theirs are; bent limbs drawn straight.
import cv2,sys,os,numpy as np
from scipy.ndimage import gaussian_filter1d
SRC,DST=sys.argv[1]+'/',sys.argv[2]+'/'; PAGE=np.array((60,215,40),np.uint8); N=1024; IN=OUT=''
def cut(f,fit=960):   # colour and mask, in the middle of a 1024 page
    a=cv2.imread(IN+f+'.png',-1); q=fit/max(a.shape[:2]); a=cv2.resize(a,None,fx=q,fy=q,interpolation=cv2.INTER_AREA if q<1 else cv2.INTER_CUBIC); h,w=a.shape[:2]; o=np.zeros((N,N,4),np.uint8); y,x=(N-h)//2,(N-w)//2; o[y:y+h,x:x+w]=a
    m=(o[...,3]>140).astype(np.uint8); f=o.astype(int); pk=((np.minimum(f[...,2],f[...,0])-f[...,1]>70)|((f[...,1]-np.maximum(f[...,2],f[...,0])>70)&(f[...,1]>150))).astype(np.uint8)*m   # specks of the page they were cut from
    if pk.any(): o[...,:3]=cv2.inpaint(o[...,:3],cv2.dilate(pk,np.ones((7,7),np.uint8)),5,cv2.INPAINT_TELEA)
    n,l,st,_=cv2.connectedComponentsWithStats(m); m=np.isin(l,[i for i in range(1,n) if st[i,4]>500]).astype(np.uint8); return o[...,:3].copy(),m
def lay(c,m): o=np.zeros((N,N,3),np.uint8)+PAGE; o[m>0]=c[m>0]; return o
def out(d,v,c,m): os.makedirs(OUT+d,exist_ok=True); cv2.imwrite(OUT+d+'/'+v+'.png',lay(c,m))
def rows(m,a,b): m=m.copy(); r=np.where(m.any(1))[0]; H=r[-1]-r[0]; m[:int(r[0]+a*H)]=0; m[int(r[0]+b*H)+1:]=0; return m
def straight(c,m,s=14):   # each row slid so that the middles stand over one another
    r=np.where(m.any(1))[0]; q=np.array([(lambda x:(x[0]+x[-1])/2)(np.where(m[y])[0]) if m[y].any() else 512. for y in range(r[0],r[-1]+1)]); q=gaussian_filter1d(q,s,mode='nearest'); d=np.zeros(N); d[r[0]:r[-1]+1]=q-512; d[:r[0]]=d[r[0]]; d[r[-1]:]=d[r[-1]]
    u,v=np.meshgrid(np.arange(N,dtype=np.float32),np.arange(N,dtype=np.float32)); u=(u+d[:,None]).astype(np.float32); return cv2.remap(c,u,v,cv2.INTER_CUBIC),cv2.remap(m,u,v,cv2.INTER_NEAREST)
turn=lambda a,k:np.ascontiguousarray(np.rot90(a,k)); mir=lambda a:np.ascontiguousarray(a[:,::-1])
VW=(('front','front'),('side','side'),('back','back')); VO=(('front','front'),('side','outside'),('back','back'))
def do(s,d,vw=VW,span=None,st=False,arm=False,flip=False,edit=None):
    for v,w in vw:
        c,m=cut(s+'/'+v)
        if edit: c,m=edit(v,c,m)
        if span: m=rows(m,*span)
        if st: c,m=straight(c,m)
        if flip: c,m=mir(c),mir(m)
        if arm: k=-1 if v=='back' else 1; c,m=turn(c,k),turn(m,k)
        out(d,w,c,m)
def sword(s):
    for v in ('sword-flat','sword-edge','scabbard-flat','scabbard-edge'): out('12-sword-scabbard',v,*cut(s+'/'+v))
def set_(n,o): global IN,OUT; IN,OUT=SRC+n+'/',DST+o+'/'
def keep(P):   # P: by view, the outline (in 320ths of the page) of what's kept
    def g(v,c,m): return (c,m*cv2.fillPoly(np.zeros_like(m),[(np.array(P[v],float)*3.2).astype(np.int32)],1)) if v in P else (c,m)
    return g
def box(P): return keep({v:((x0,y0),(x1,y0),(x1,y1),(x0,y1)) for v,(x0,y0,x1,y1) in P.items()})
set_('striker','class-striker')
do('01-helmet','10-helmet'); do('02-plume','11-plume'); do('03-collar','16-collar'); do('04-shoulder-left','20-blades',VO)
do('04-shoulder-left','01-shoulder',VO,edit=keep(dict(front=((84,320),(84,178),(112,172),(126,142),(170,128),(212,132),(260,165),(260,320)),side=((60,320),(76,118),(100,112),(125,128),(165,120),(200,125),(245,160),(245,320)),back=((60,320),(76,165),(108,142),(140,114),(190,108),(225,114),(250,180),(250,320)))))
do('05-shoulder-right','17-shoulder-right',VO,flip=True); do('06-upper-arm-elbow','02-upper-arm',VO,span=(0,.66),st=True,arm=True); do('07-forearm-glove','03-forearm',VO,st=True,arm=True); do('08-chest-back','04-chest'); do('09-belt','05-belt'); do('10-pouch','18-pouch')
do('11-hip-plate','06-hip',VO,edit=keep(dict(front=((190,46),(215,70),(208,232),(312,300),(312,150),(246,40)),side=((78,28),(196,28),(262,268),(262,310),(180,310),(78,225)))))
do('12-tabard','14-tabard'); do('13-thigh-knee','07-thigh',VO,st=True); do('14-shin','08-shin',VO); do('15-boot','09-boot',VO); do('16-cape','15-cape'); do('18-undersuit','13-undersuit'); sword('17-sword')
set_('guardian','class-guardian')
do('01-helmet','10-helmet'); do('02-crest','11-crest'); do('03-bear-head','16-bear-head'); do('04-pelt','15-pelt'); do('05-chain-clasps','19-chain'); do('06-shoulder-left','01-shoulder',VO); do('07-shoulder-right','17-shoulder-right',VO,flip=True); do('08-upper-arm-elbow','02-upper-arm',VO,span=(0,.68),st=True,arm=True); do('09-forearm-glove','03-forearm',VO,st=True,arm=True); do('10-chest-back','04-chest'); do('11-belt','05-belt'); do('12-claw','18-claw')
do('13-skirt-plates','06-hip',VO,edit=keep(dict(front=((206,20),(226,60),(262,238),(300,230),(300,180),(240,20)),side=((116,25),(200,25),(252,236),(128,190)))))
do('14-tabard','14-tabard'); do('15-thigh-knee','07-thigh',VO,st=True); do('16-shin','08-shin',VO); do('17-boot','09-boot',VO); do('19-undersuit','13-undersuit'); sword('18-sword')
set_('psalmist','class-psalmist')
do('01-dove-mask','11-mask',edit=box(dict(side=(0,0,250,320)))); do('02-hood','10-hood'); do('03-shoulder-left','01-shoulder',VO); do('04-shoulder-right','17-shoulder-right',VO,flip=True); do('05-upper-arm-elbow','02-upper-arm',VO,st=True,arm=True); do('06-forearm-glove','03-forearm',VO,st=True,arm=True); do('07-wide-sleeve','18-sleeve',VO,st=True); do('08-chest-back','04-chest'); do('09-front-panels','19-stole'); do('10-shroud','15-shroud'); do('11-pendant','20-pendant')
do('12-rope-belt','05-belt',span=(0,.165)); do('12-rope-belt','22-tassels',edit=box(dict(front=(124,14,204,320))))
do('13-satchel','21-satchel',edit=box(dict(front=(0,112,320,320)))); do('14-robe-skirt','14-robe-skirt'); do('15-thigh-knee','07-trousers',VO); do('16-shin','08-shin',VO,st=True); do('17-boot','09-boot',VO); do('19-undersuit','13-undersuit'); sword('18-sword')
