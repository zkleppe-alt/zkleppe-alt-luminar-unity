import struct,pickle,mapbox_earcut as ec
from bake import *; import wraith; from view import shot
OUT=sys.argv[1]; RES=OUT+'/Resources/Demons/'; D=demons(); I=imp(); D['guard0']=I; F=pickle.load(open('/tmp/dm/fit.pkl','rb'))
WING={'claw':(OFF['claw'][1][1],[(632,292),(645,335),(662,392),(570,360),(560,300)],(585,320),433,.10,(0,)),'guard0':(OFF['guard0'][1][1],[(604,362),(625,430),(650,470),(560,455),(545,392)],(560,420),425,.40,(0,))}
def wing(k,pic):   # his left wing: cut out along its own ragged outline, its front and its back
    P9,rootp,(rx,ry),sz,lean,_=WING[k]; s,cx,cy,sx,sy=S[k]; W=pic.W; q=pic.raw['front']; reg=poly(W,[P9]); m=(q[...,3]>110)&reg; n,l,st,_=cv2.connectedComponentsWithStats(m.astype(np.uint8)); m=l==1+st[1:,4].argmax(); root=poly(W,[rootp]); full=(m|root).astype(np.uint8)
    def tex(im,m):
        kp=(cv2.erode(m.astype(np.uint8),np.ones((3,3),np.uint8))>0).astype(np.float32); o=im.astype(np.float32)*kp[...,None]
        for r in (3,5,9,17,33,65): b=cv2.blur(o,(r,r)); g=cv2.blur(kp,(r,r)); z=(kp==0)&(g>1e-4); o[z]=b[z]/g[z][:,None]; kp[z]=1
        return np.clip(o,0,255).astype(np.uint8)
    bk=pic.raw['back'][:,::-1]; bk=np.roll(bk,int(2*(W/2+cx))-W,1); mb=(bk[...,3]>110)&reg; f=tex(q[...,:3],m); b=tex(bk[...,:3],mb&(cv2.dilate(m.astype(np.uint8),np.ones((9,9)))>0))
    ys,xs=np.where(full); x0,x1,y0,y1=xs.min()-2,xs.max()+3,ys.min()-2,ys.max()+3; sc=256/max(x1-x0,y1-y0); T=np.zeros((256,512,3),np.uint8); a=cv2.resize(f[y0:y1,x0:x1],None,fx=sc,fy=sc,interpolation=cv2.INTER_AREA); c=cv2.resize(b[y0:y1,x0:x1],None,fx=sc,fy=sc,interpolation=cv2.INTER_AREA); T[:a.shape[0],:a.shape[1]]=a; T[:c.shape[0],256:256+c.shape[1]]=c
    cs,h=cv2.findContours(full,cv2.RETR_CCOMP,cv2.CHAIN_APPROX_NONE); V=[];TT=[]; o=0
    for i,c in enumerate(cs):
        if h[0][i][3]>=0 or cv2.contourArea(c)<60: continue
        rings=[c]+[cs[j] for j in range(len(cs)) if h[0][j][3]==i and cv2.contourArea(cs[j])>25]; rings=[cv2.approxPolyDP(r,1.1,True)[:,0].astype(float) for r in rings]; rings=[r for r in rings if len(r)>2]; pts=np.vstack(rings); t=ec.triangulate_float64(pts,np.cumsum([len(r) for r in rings]).astype(np.uint32)).reshape(-1,3).astype(int); V.append(pts); TT.append(t+o); o+=len(pts)
    p=np.vstack(V); t=np.vstack(TT); top=y0; H=y1-y0; z=-(lean*((p[:,1]-top)/H)**1.3*np.clip((p[:,0]-rx)/120,0,1))-.0004*(p[:,0]-rx)*0; x=(p[:,0]-rx)/s; v=np.stack([-x,(ry-p[:,1])/s,z],1); uv=np.stack([(p[:,0]-x0)*sc/512,1-(p[:,1]-y0)*sc/256],1)
    A=v[t]; nn=np.cross(A[:,1]-A[:,0],A[:,2]-A[:,0]); t=np.where((nn[:,2]<0)[:,None],t[:,::-1],t); n=np.tile([0,.15,1.],(len(v),1)); n/=np.linalg.norm(n[0])   # facing before him
    V2=np.vstack([v,v-[0,0,.004]]); U2=np.vstack([uv,uv+[.5,0]]); N2=np.vstack([n,-n]); T2=np.vstack([t,t[:,::-1]+len(v)]); W0=1150 if k=='pounce' else 1024
    return dict(at=np.array([-(rx-W0/2-cx)/s,(cy-ry)/s,-(sz-W0/2-sx)/s]),v=V2,n=N2,uv=U2,t=T2,tex=T)
def ring(k,d,v):   # the ogre's nose ring, laid just where he drew it
    if k!='brute': return v
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components; _,inv=np.unique(np.round(d['v'],4),axis=0,return_inverse=True); inv=inv.ravel(); t=inv[d['t']]; e=np.vstack([t[:,:2],t[:,1:]]); _,l=connected_components(coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),(inv.max()+1,)*2)); l=l[inv]; c=d['c'].astype(int); gold=(c[:,0]>c[:,2]+70)&(d['v'][:,2]>.5)
    if not gold.any(): print('no ring'); return v
    j=np.bincount(l[gold]).argmax(); m=l==j; s,cx,cy,_,_=S[k]; to=np.array([-(508.5-512-cx)/s,(cy-362)/s]); d['t']=d['t'][~m[d['t']].all(1)]; return v; a=v[m][:,:2]; mid=(a.max(0)+a.min(0))/2; r=np.ptp(a,axis=0).max()/2; print('ring',m.sum(),mid,'->',to,r); v[m,:2]=(a-mid)*(18/s/r)+to; return v
w9=lambda o,f,*a:o.write(struct.pack('<'+f,*a)); nam=lambda o,n:(w9(o,'B',len(n)),o.write(n.encode()))
def mesh(o,v,n,uv,t,at=0):
    w9(o,'ii',len(v),t.size); [o.write(np.asarray(q,ty).tobytes()) for q,ty in ((v-at,'<f4'),(np.round(n*127),'i1'),(uv,'<f4'),(t,'<u2'))]
def follow(d,v,p): q=cKDTree(d['v']); r,i=q.query(p,k=6); w=np.exp(-(r/ (r[0]+.01))**2); return np.asarray(p)+(w[:,None]*(v[i]-d['v'][i])).sum(0)/w.sum()
prev={}
with open(RES+'painted.bytes','wb') as o:
    o.write(b'LUDP'); w9(o,'i',4)
    for k in ('claw','brute','pounce','spit'):
        d=D[k]; v,Q=F[k]; v=ring(k,d,v); pic=Pic(k); vm,ix,uv,V,N,T=bake(k,pic,v,d['t']); lo=np.array([0,V[:,1].min(),0]); cv2.imwrite(RES+f'painted_{k}.jpg',T,[1,92]); nam(o,k); w9(o,'B',len(Q)); [w9(o,'3f',*(q-lo)) for q in Q]
        mesh(o,V-lo,N,uv,ix); o.write(d['ji'][vm].astype(np.uint8).tobytes()); o.write((d['jw'][vm]*255).round().astype(np.uint8).tobytes())
        w9(o,'B',len(d['glows'])); [w9(o,'3f',*(follow(d,v,np.array(g[0]))-lo)) for g in d['glows']]; w9(o,'B',len(d['drips'])); [w9(o,'3f',*(follow(d,v,np.array(g[0]))-lo)) for g in d['drips']]
        g=wing(k,pic) if k in WING else None; w9(o,'B',int(g is not None)); prev[k]=(V-lo,N,uv,ix,T,g,lo)
        if g: w9(o,'3f',*(g['at']-lo)); mesh(o,g['v'],g['n'],g['uv'],g['t']); cv2.imwrite(RES+f'painted_{k}_wing.png',g['tex'])
        print(k,len(V),len(ix),flush=True)
def solids(name,low,high,L,eyes,wg=None):
    with open(RES+name+'_painted.bytes','wb') as o:
        o.write(b'LUGP'); w9(o,'ffi',low,high,len(L))
        for n,at,v,nn,uv,t in L: nam(o,n); w9(o,'3f',*at); mesh(o,v,nn,uv,t,np.array(at))
        w9(o,'B',len(eyes)); [w9(o,'4fi',*p,r,c) for p,r,c in eyes]; w9(o,'B',int(wg is not None))
        if wg: w9(o,'3f',*wg['at']); mesh(o,wg['v'],wg['n'],wg['uv'],wg['t'])
def face(v,x,y): m=(np.abs(v[:,0]-x)<.045)&(np.abs(v[:,1]-y)<.045); return v[m][:,2].max()
# the Shadow Imp
v,Q=F['guard0']; pic=Pic('guard0'); vm,ix,uv,V,N,T=bake('guard0',pic,v,I['t']); lo=np.array([0,V[:,1].min(),0]); V=V-lo; cv2.imwrite(RES+'guard0_painted.jpg',T,[1,92]); g=wing('guard0',pic); g['at']=g['at']-lo; cv2.imwrite(RES+'guard0_wing.png',g['tex']); prev['guard0']=(V,N,uv,ix,T,g,lo); pt=I['part'][vm]; L=[]; s,cx,cy,_,_=S['guard0']; nmj=[j[0] for j in I['J']]
for i,n in enumerate(I['names']):
    at={'body':np.zeros(3),'hd':Q[nmj.index('hd')]-lo,'aL':Q[nmj.index('sh_R')]-lo,'aR':Q[nmj.index('sh_L')]-lo}[n]; f=ix[pt[ix[:,0]]==i]; u=np.unique(f); m=np.zeros(len(V),int); m[u]=np.arange(len(u)); L.append((n,at,V[u],N[u],uv[u],m[f])); print(n,at.round(2),I['at'][i].round(2))
E9=[]
for x,y in EYES['guard0'][0]: X,Y=-(x-512-cx)/s,(cy-y)/s-lo[1]; E9.append(((X,Y,face(V,X,Y)-.01),.026,0xffd84a))
solids('guard0',0.,float(V[:,1].max()),L,E9,g)
c=cv2.imread('/tmp/ch4/guardians/01-shadow-imp/01-crown-of-fire-glow/front.png',-1)[240:770,200:825]; c=cv2.resize(c,(512,434),interpolation=cv2.INTER_AREA); y=np.arange(434)[:,None]/434*530+240; f=sm((y-585)/40)*np.ones((1,512)); b=c.copy(); b[...,3]=(c[...,3]*(1-f)).astype(np.uint8); fr=c.copy(); fr[...,3]=(c[...,3]*f).astype(np.uint8); cv2.imwrite(RES+'crown_back.png',b); cv2.imwrite(RES+'crown_front.png',fr)
# the Iron Wraith
R,T=wraith.build(); cv2.imwrite(RES+'wraith_painted.jpg',T,[1,92]); by={r[0]:r for r in R}; L=[]; prev['wraith']=[]
for n,ps,at in (('body',['body'],(0,0,0)),('hd',['hd'],(0,2.02,.03)),('aL',['aL','mL'],(.38,1.98,-.04)),('aR',['aR','mR'],(-.38,1.98,-.04))):
    a=[];o=0
    for q in ps: _,i9,u9,v9,n9,_=by[q]; a.append((v9,n9,u9,i9+o)); o+=len(v9)
    L.append((n,at,*map(np.vstack,zip(*a)))); 
E9=[((x,2.197,face(by['hd'][3],x,2.197)+.002),.02,0xb0ffa0) for x in(.053,-.05)]; solids('wraith',0.,2.57,L,E9); print('wraith',[ (l[0],l[2].min(0).round(2),l[2].max(0).round(2)) for l in L],E9)
# the Shield-bearer's shield
wraith.Ws,wraith.WX,wraith.WG,wraith.WZ=766.,511,512,511; raw={w:cv2.imread(f'/tmp/ch3/demons/shield-bearer/01-shield/{w}.png',-1) for w in('front','side','back')}; wraith.raw=raw; Fm,Sm=raw['front'][...,3]>90,raw['side'][...,3]>90; v,t=wraith.carve(Fm,Sm,.012,3600,2.2); p=wraith.WP(Fm,Sm,None); vm,ix,uv,V,N,Tq=bake('shield',p,v,t,N=512,px_=wraith.wpx,scale=766.); cv2.imwrite(RES+'shield_painted.jpg',Tq,[1,92]); solids('shield',0.,1.,[('board',(0,0,0),V,N,uv,ix)],[])
W=[]
for k in ('claw','guard0'):
    V,N,uv,ix,T0,g,lo=prev[k]; T1=np.zeros((1280,1024,3),np.uint8); T1[:1024]=T0; T1[1024:,:512]=g['tex']; u=uv*[1,.8]+[0,.2]; VV=[V];NN=[N];UU=[u];II=[ix]; o=len(V)
    for sd in(-1,1):
        an=np.radians(20)*(1 if sd<0 else -1); r=np.array([[np.cos(an),0,np.sin(an)],[0,1,0],[-np.sin(an),0,np.cos(an)]]); q=g['v'].copy(); q[:,0]*=-sd; q=q@(r.T if k=='guard0' else np.eye(3)); VV.append(q+g['at']*[-sd,1,1]);NN.append(g['n']); UU.append(g['uv']*[.5,.2]); II.append((g['t'] if sd<0 else g['t'][:,::-1])+o); o+=len(q)
    W+=[(np.vstack(VV),np.vstack(NN),np.vstack(UU),np.vstack(II),T1,a,((0,1.1 if k=='guard0' else .8,5.6 if k=='guard0' else 4.2),(0,1. if k=='guard0' else .7,0))) for a in(0,-40,-90,150)]
b=prev['brute']; W.append((*b[:5],-20,((0,1.2,2.6),(0,1.1,0)))); W.append((prev['pounce'][0],*prev['pounce'][1:5],-40,((0,.9,3.4),(0,.6,0)))); W+=[(vv,nn,uu,tt,Tq,a,((0,0,3.),(0,0,0))) for vv,nn,uu,tt in [(V if 0 else v[vm],N if 0 else smooth_normals(v,t)[vm],uv if 0 else uvs,ixs) for uvs,ixs in [bake('shield',p,v,t,N=512,px_=wraith.wpx,scale=766.)[2:0:-1]]] for a in(0,-50)]
shot(W,'/tmp/dm/x.png',size=(620,600),cols=4)
