import cv2, glob, os, numpy as np
R=os.environ.get('LIVERIES','/tmp/lv')+'/'; BG=np.array([39,37,36],np.int16)
KEYS=['azure','crimson','forest','sable','argent','gilt','stormward','fallen','champion','ranger','deepwater','gideon','wyrm','guardian','winter','robby','glory']
DIR=sorted(os.listdir(R))
def path(i,v):
    d=R+DIR[i]; n=DIR[i][3:]
    f=glob.glob(f'{d}/{n}-{v}.jpg') or (glob.glob(f'{d}/{n}-{v[:-7]}-no*.jpg') if v.endswith('-nocape') else [])
    if v=='cape': f=[x for w in ('cape','mantle','pelt','wings') for x in glob.glob(f'{d}/{n}-{w}.jpg')]
    return f[0]
def load(i,v): return cv2.imread(path(i,v))
def mask(a,shadow=True):
    d=np.abs(a.astype(np.int16)-BG).max(2); m=(d>7).astype(np.uint8)
    if shadow:   # the soft shadow by his feet is only the ground gone darker, with no colour of its own
        g=a.astype(np.int16); dark=(g.max(2)<=39)&((g.max(2)-g.min(2))<7); m[(dark)&(np.arange(a.shape[0])[:,None]>930)]=0
    m=cv2.morphologyEx(m,cv2.MORPH_CLOSE,np.ones((5,5),np.uint8)); inv=1-m; h,w=m.shape; ff=np.zeros((h+2,w+2),np.uint8); q=inv.copy(); 
    for p in ((0,0),(w-1,0),(0,h-1),(w-1,h-1),(w//2,h-1)): 
        if q[p[1],p[0]]==1: cv2.floodFill(q,ff,p,2)
    full=(q!=2).astype(np.uint8); n,l,st,_=cv2.connectedComponentsWithStats(full); keep=np.zeros_like(full)
    for k in range(1,n):
        if st[k,4]>150: keep[l==k]=1
    return keep
def frame(m):   # his feet, his arms' line, and so his size: metres to a pixel
    rows=np.where(m.sum(1)>12)[0]; fy=rows.max(); cols=np.where(m.any(0))[0]; x0,x1=cols.min(),cols.max(); w=x1-x0; ys=[]
    for x in list(range(x0+int(w*.10),x0+int(w*.17)))+list(range(x1-int(w*.17),x1-int(w*.10))): r=np.where(m[:,x])[0]; ys.append((r.min()+r.max())/2)
    ay=np.median(ys); legs=[np.where(m[y])[0] for y in range(int(fy-60),int(fy-20))]; cx=np.mean([(r.min()+r.max())/2 for r in legs]); return fy,ay,cx,x0,x1,1.5606/(fy-ay)
