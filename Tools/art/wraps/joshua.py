# Sir Joshua came as one sheet (front, side and back with his arms out), not as pieces. This cuts the pieces out of it, onto pages like the
# artist's others, for pieces.py.   python3 joshua.py <his sheet.png> <folder of the sets>
import sys,os,cv2,numpy as np
A=cv2.imread(sys.argv[1]); OUT=sys.argv[2]+'/joshua/'; PAGE=(118,112,114); H,W=A.shape[:2]
bg=cv2.GaussianBlur(cv2.medianBlur(A,3),(0,0),1).astype(int); M=(np.abs(bg-np.array([29,29,31])).max(2)>15).astype(np.uint8); M=cv2.morphologyEx(M,cv2.MORPH_CLOSE,np.ones((7,7),np.uint8)); n,l,st,_=cv2.connectedComponentsWithStats(1-M); M=np.where(np.isin(l,[k for k in range(1,n) if st[k,4]<1500]),1,M).astype(np.uint8)
def cut(poly,rot=0,fill=False,k=None,holes=()):   # what's inside these corners, upright, as large as the page takes
    p=np.array(poly,np.int32); m=np.zeros((H,W),np.uint8); cv2.fillPoly(m,[p],1); m=m if fill else m*M; [cv2.ellipse(m,tuple(c),tuple(r),0,0,360,0,-1) for c,r in holes]
    x0,y0=p.min(0)-6; x1,y1=p.max(0)+6; x0,y0=max(x0,0),max(y0,0); a,b=A[y0:y1,x0:x1],m[y0:y1,x0:x1]; k=k or min(940/(x1-x0),940/(y1-y0)); a=cv2.resize(a,None,fx=k,fy=k,interpolation=cv2.INTER_CUBIC); s=cv2.GaussianBlur(a,(0,0),k*.55); a=np.clip(a.astype(float)*1.55-s.astype(float)*.55,0,255).astype(np.uint8); b=(cv2.GaussianBlur(cv2.resize(b.astype(np.float32),None,fx=k,fy=k,interpolation=cv2.INTER_LINEAR),(0,0),k*.35)>.5).astype(np.uint8)
    if rot: h,w=b.shape; R=cv2.getRotationMatrix2D((w/2,h/2),rot,1); c,s_=abs(R[0,0]),abs(R[0,1]); nw,nh=int(h*s_+w*c),int(h*c+w*s_); R[0,2]+=nw/2-w/2; R[1,2]+=nh/2-h/2; a=cv2.warpAffine(a,R,(nw,nh),flags=cv2.INTER_CUBIC,borderMode=cv2.BORDER_REPLICATE); b=cv2.warpAffine(b,R,(nw,nh))
    r=np.where(b.any(1))[0]; c=np.where(b.any(0))[0]; return a[r[0]:r[-1]+1,c[0]:c[-1]+1],b[r[0]:r[-1]+1,c[0]:c[-1]+1]
def save(folder,name,ab,flip=False,green=False):
    a,b=ab
    if green: f=a.astype(float); y=f.max(2); o=np.clip((f[...,2]-f[...,1]+6)/14,0,1)[...,None]; a=(f*(1-o)+(y*.62)[...,None]*np.array([.46,1.,.80])*o).clip(0,255).astype(np.uint8)   # the glow painted round its edge
    k=min(1,960/max(a.shape[:2])); 
    if k<1: a=cv2.resize(a,None,fx=k,fy=k,interpolation=cv2.INTER_AREA); b=cv2.resize(b,None,fx=k,fy=k,interpolation=cv2.INTER_NEAREST)
    if flip: a,b=a[:,::-1],b[:,::-1]
    P=np.full((1024,1024,3),PAGE,np.uint8); h,w=b.shape; y,x=(1024-h)//2,(1024-w)//2; q=P[y:y+h,x:x+w]; q[b>0]=a[b>0]; os.makedirs(OUT+folder,exist_ok=True); cv2.imwrite(OUT+folder+'/'+name+'.png',P)
def stack(*L):   # one above another, middles in line, each a little over the last
    w=max(b.shape[1] for _,b in L); ys=[]; y=0
    for i,(a,b) in enumerate(L): ys.append(y); y+=int(b.shape[0]*(.90 if i<len(L)-1 else 1))
    P=np.zeros((y+4,w,3),np.uint8); m=np.zeros((y+4,w),np.uint8)
    for (a,b),y0 in zip(L,ys): x=(w-b.shape[1])//2; q=P[y0:y0+b.shape[0],x:x+b.shape[1]]; z=m[y0:y0+b.shape[0],x:x+b.shape[1]]; q[b>0]=a[b>0]; z[b>0]=1
    return P,m
def wide(ab,w): a,b=ab; k=w/a.shape[1]; return cv2.resize(a,None,fx=k,fy=k,interpolation=cv2.INTER_AREA if k<1 else cv2.INTER_CUBIC),cv2.resize(b,None,fx=k,fy=k,interpolation=cv2.INTER_NEAREST)
# his left arm: to the right of the front picture, to the left of the back one
sf=cut([(476,156),(500,160),(590,190),(566,246),(524,240),(478,214)],-64); sb=cut([(1440,156),(1418,160),(1326,190),(1350,246),(1392,240),(1438,214)],64)
save('01-shoulder','front',sf); save('01-shoulder','outside',sf); save('01-shoulder','back',sb)
u=[(520,190),(576,188),(596,180),(612,196),(614,250),(600,268),(578,246),(520,246)]; uf=cut(u); ub=cut([(1916-x,y) for x,y in u]); [save('02-upper-arm',n,q) for n,q in (('front',uf),('outside',uf),('back',ub))]
g=[(612,186),(694,190),(784,222),(784,246),(700,250),(616,262)]; gf=cut(g); gb=cut([(1916-x,y) for x,y in g]); [save('03-forearm',n,q) for n,q in (('front',gf),('outside',gf),('back',gb))]
save('04-chest','front',cut([(370,176),(440,176),(456,182),(488,206),(486,232),(478,262),(484,300),(480,330),(328,330),(326,300),(332,262),(324,232),(322,206),(354,178)],fill=True)); save('04-chest','back',cut([(1470,150),(1562,150),(1580,190),(1596,216),(1590,262),(1592,300),(1586,326),(1444,326),(1440,300),(1442,262),(1436,216),(1452,190)],fill=True))
save('04-chest','side',cut([(906,176),(982,156),(1010,200),(1008,326),(876,326),(878,240)],fill=True,holes=[((950,240),(50,46))]))
save('05-belt','front',cut([(326,326),(482,326),(484,354),(428,358),(424,364),(382,364),(378,358),(324,354)],fill=True)); save('05-belt','side',cut([(873,324),(1008,322),(1008,350),(888,360),(873,360)],fill=True)); save('05-belt','back',cut([(1438,325),(1590,325),(1590,348),(1438,348)],fill=True))
hip=cut([(908,350),(988,350),(1000,464),(984,478),(918,446)]); save('06-hip','outside',hip); save('06-hip','front',hip)
kn=cut([(452,484),(500,480),(516,524),(504,572),(486,578),(452,530)],4); kb=cut([(1916-x,y) for x,y in ((1392,488),(1454,488),(1462,548),(1392,548))]) ; ks=cut([(906,484),(942,482),(968,540),(944,574),(918,576),(904,530)])
save('07-thigh','front',stack(wide(hip,560),wide(kn,560))); save('07-thigh','outside',stack(wide(hip,560),wide(ks,520))); save('07-thigh','back',stack(wide(hip,560),wide(kb,520)))
save('08-shin','front',cut([(450,560),(514,556),(522,612),(526,684),(480,694),(462,640)],-13)); save('08-shin','outside',cut([(920,560),(1002,556),(998,630),(990,690),(936,690),(926,640)])); save('08-shin','back',cut([(1390,552),(1466,560),(1460,640),(1444,690),(1384,690),(1396,640)],13))
side=cut([(846,742),(846,722),(902,692),(934,676),(938,660),(992,660),(1000,742)]); save('09-boot','outside',side); save('09-boot','front',cut([(474,660),(530,656),(552,726),(550,744),(478,744)]))
a,b=side; h,w=b.shape; T=np.zeros((w,int(w*.40),3),np.uint8); m=np.zeros(T.shape[:2],np.uint8); half=T.shape[1]//2   # seen from above: the same plates, both sides of the middle
for y in range(w):
    c=w-1-y; q=np.where(b[:,c])[0]; t=y/w; hw=int(half*np.interp(t,[0,.08,.3,.62,.85,1],[.45,.66,.72,1.,.72,.10]))
    if len(q)<4 or hw<2: continue
    row=a[np.linspace(q[0],q[0]+(q[-1]-q[0])*.8,hw).astype(int),c]; T[y,half:half+hw]=row; T[y,half-hw:half]=row[::-1]; m[y,half-hw:half+hw]=1
save('09-boot','top',(T,m))
save('10-helmet','front',cut([(364,62),(404,60),(444,62),(450,160),(440,164),(434,150),(432,166),(420,176),(388,176),(376,166),(374,150),(368,164),(360,160)],fill=False)); save('10-helmet','side',cut([(896,108),(914,84),(938,78),(958,80),(976,96),(988,130),(986,158),(970,160),(942,166),(914,182),(898,176),(890,130)])); save('10-helmet','back',cut([(1474,82),(1512,76),(1550,82),(1556,158),(1468,158)]))
save('11-plume','side',cut([(954,86),(958,66),(990,58),(1030,110),(1056,226),(1030,214),(1004,150),(990,110),(968,94)]),green=True)
save('14-tabard','front',cut([(354,356),(452,356),(454,566),(405,600),(352,566)],fill=True)); save('14-tabard','side',cut([(876,360),(906,360),(906,590),(874,590)])); save('14-tabard','back',cut([(1470,348),(1562,348),(1566,572),(1514,602),(1468,572)],fill=True))
g=cut([(378,470),(430,470),(430,560),(378,560)],fill=True); save('15-cowl','flat',(cv2.resize(g[0],(900,900)),np.ones((900,900),np.uint8)))
# his sword: the artist's, its red made green
src=next(sys.argv[2]+'/gideons-three-hundred/'+f for f in os.listdir(sys.argv[2]+'/gideons-three-hundred') if f.startswith('12')); os.makedirs(OUT+'12-sword-scabbard',exist_ok=True)
for f in os.listdir(src):
    a=cv2.imread(src+'/'+f); h=cv2.cvtColor(a,cv2.COLOR_BGR2HSV); q=((h[...,0]<7)|(h[...,0]>168))&(h[...,1]>120); h[...,0]=np.where(q,48,h[...,0]); h[...,1]=np.where(q,(h[...,1]*.55).astype(np.uint8),h[...,1]); h[...,2]=np.where(q,(h[...,2]*.36).astype(np.uint8),h[...,2]); cv2.imwrite(OUT+'12-sword-scabbard/'+f,cv2.cvtColor(h,cv2.COLOR_HSV2BGR))
