# Anything he has drawn from before, from the side and from behind, made solid: cut from a block along his outlines (or, for a cape or a wing, from a thin sheet hung where his side view
# says it hangs) and his pictures laid on it. One picture's px: s a metre, cx its middle, cy its ground, cz its middle from the side. He faces +z; the picture's left is +x.
import struct
from bake import *; from skimage import measure; import fast_simplification
def edge(m,R):
    d=nd.distance_transform_edt(np.pad(m,1))[1:-1,1:-1]; t=np.ones(m.shape)
    for q in np.arange(1.5,R+1,.5):
        c=d>=q
        if not c.any(): break
        t=np.where(nd.distance_transform_edt(~c)<q,q,t)
    return np.clip(1-(d-.5)/np.clip(np.maximum(t,d)-.5,1,R),0,1)
class View:
    def __init__(p,folder,s,cx,cy,cz):
        p.raw={w:cv2.imread(f'{folder}/{w}.png',-1) for w in('front','side','back')}; p.s,p.cx,p.cy,p.cz=s,cx,cy,cz; p.W=p.raw['front'].shape[0]; p.A={w:q[...,3]>90 for w,q in p.raw.items()}
        b=p.A['back']; f=p.A['front']; xb=np.where(b.any(0))[0]; xf=np.where(f.any(0))[0]; p.bx=xb[0]+xb[-1]-(xf[0]+xf[-1]-2*cx)*-1 if 0 else cx+ (xb[0]+xb[-1]) + (xf[0]+xf[-1]-2*cx) -cx ; p.bx=((xb[0]+xb[-1])+(xf[0]+xf[-1]-2*cx))/2   # his middle from behind
        yb=np.where(b.any(1))[0]; yf=np.where(f.any(1))[0]; ys=np.where(p.A['side'].any(1))[0]; p.dy={'front':0,'side':0,'back':int(yb[-1]-yf[-1])}
    def px(p,w,v): return np.stack([(p.cz-v[:,2]*p.s) if w=='side' else (p.cx-v[:,0]*p.s if w=='front' else p.bx+v[:,0]*p.s),p.cy+p.dy[w]-v[:,1]*p.s],1)
class Pic1:   # what of his pictures is this part's: only inside its own outline, run out past the edge
    def __init__(p,V,F,Sd,offS,offF=None):
        p.W=V.W; fl=np.zeros_like(F); ys,xs=np.where(F); X=np.round(V.bx-(xs-V.cx)).astype(int); Y=ys+V.dy['back']; ok=(X>=0)&(X<p.W)&(Y>=0)&(Y<p.W); fl[Y[ok],X[ok]]=1; fl=cv2.morphologyEx(fl.astype(np.uint8),cv2.MORPH_CLOSE,np.ones((3,3),np.uint8))>0
        p.m={'front':F,'side':Sd,'back':fl}; p.off={w:np.zeros((p.W,p.W),bool) for w in p.m}; p.im={}
        if offS is not None: p.off['side']=offS
        if offF is not None: p.off['front']=offF
        for w in p.m:
            m=p.m[w]&(V.raw[w][...,3]>170)&~p.off[w]; k=(cv2.erode(m.astype(np.uint8),np.ones((3,3),np.uint8))>0).astype(np.float32); o=V.raw[w][...,:3].astype(np.float32)*k[...,None]
            if not k.any(): p.off[w][:]=True; p.im[w]=o; continue
            for r in (3,5,9,17,33,65,129,257,513): b=cv2.blur(o,(r,r)); g=cv2.blur(k,(r,r)); z=(k==0)&(g>1e-4); o[z]=b[z]/g[z][:,None]; k[z]=1
            p.im[w]=o
def borrow(pic,F,Sd):   # where his side view has something else before it: the front of the part, drawn in to its own width there
    o=np.zeros_like(pic.im['side']); im=pic.im['front']; W=pic.W; xs=np.arange(W)
    for y in range(W):
        a=np.where(F[y])[0]; b=np.where(Sd[y])[0]
        if len(b)==0: continue
        if len(a)==0: a=np.array([W//2])
        u=np.clip((xs-b[0])/max(1,b[-1]-b[0]),0,1); x=a[0]+2+u*max(0,a[-1]-a[0]-4); i=np.clip(x.astype(int),0,W-2); fr=(x-i)[:,None]; o[y]=im[y,i]*(1-fr)+im[y,i+1]*fr
    pic.im['side']=o; pic.off['side'][:]=False
def finish(v,t,tris,small=260):
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components; e=np.vstack([t[:,:2],t[:,1:]]); _,l=connected_components(coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),(len(v),)*2)); c=np.bincount(l); t=t[c[l[t[:,0]]]>small]
    for ag in (7,8,9,10,12):   # (a busy shape needs more than one going over)
        if len(t)<=tris*1.06: break
        v,t=fast_simplification.simplify(v.astype(np.float32),t.astype(np.int32),target_count=tris,agg=ag)
    u=np.unique(t); m=np.zeros(len(v),int); m[u]=np.arange(len(u)); v,t=v[u].astype(float),m[t]; vol=np.einsum('ij,ij->i',v[t[:,0]],np.cross(v[t[:,1]],v[t[:,2]])).sum(); return v,(t if vol>0 else t[:,::-1])
def carve(V,F,Sd,R=.1,tris=3000,cell=2.6,mode='solid',th=.02,root=None,sm_=.7,nose=None):
    s=V.s; f=lambda m,x0,x1,y0,y1:cv2.resize(m[y0:y1,x0:x1].astype(np.float32),(max(2,int((x1-x0)/cell)),max(2,int((y1-y0)/cell))),interpolation=cv2.INTER_AREA)
    yf=np.where(F.any(1))[0]; ysd=np.where(Sd.any(1))[0]; y0,y1=(max(yf[0],ysd[0]),min(yf[-1],ysd[-1])+1) if mode=='solid' else (yf[0],yf[-1]+1); a=np.where(F.any(0))[0]; b=np.where(Sd.any(0))[0]; z0,z1=b[0]-6,b[-1]+7; z0=max(z0,0); z1=min(z1,V.W)
    f1=f(F,a[0],a[-1]+1,y0,y1)
    if mode=='solid':
        f1=f1>.42; s1=f(Sd,z0,z1,y0,y1)>.42; r=max(2.,R*s/cell); e1,e2=edge(f1,r),edge(s1,r); I=f1[:,:,None]&s1[:,None,:]; Q=np.where(I,np.maximum(1.10-(e1[:,:,None]**2+e2[:,None,:]**2),-.6),-.6)
    else:   # a sheet: front and back edge of it at each height, from the side
        n=f1.shape[0]; rows=np.linspace(y0,y1-1,n); lo=np.full(V.W,np.nan); hi=lo.copy()
        for y in ysd: q=np.where(Sd[y])[0]; lo[y],hi[y]=q[0],q[-1]
        ok=~np.isnan(lo); Y=np.arange(V.W); lo=np.interp(rows,Y[ok],gf(lo[ok],34,mode='nearest')); hi=np.interp(rows,Y[ok],gf(hi[ok],34,mode='nearest')); X=a[0]+(np.arange(f1.shape[1])+.5)*cell
        xs=[np.where(F[int(y)])[0] for y in rows]; cx=V.cx; half=np.array([max(20,np.abs(q-cx).max()) if len(q) else np.nan for q in xs]); ok=~np.isnan(half); half=gf(np.interp(np.arange(n),np.where(ok)[0],half[ok]),n/22); D=th*s
        if mode=='cape': u=np.clip(np.abs(X-cx)[None]/half[:,None],0,1); zc=(hi-D)[:,None]+((lo+D)-(hi-D))[:,None]*u**2.6
        else: rt=root if root is not None else 0; u=np.clip((np.abs(X-cx)-rt)/max(1,np.abs(a-cx).max()-rt),0,1)[None]; L9,H9=np.percentile(b,4),np.percentile(b,96); zc=np.repeat((L9+D)+(H9-D-L9-D)*u**1.15,n,0)
        zz=z0+(np.arange(int((z1-z0)/cell))+.5)*cell; d=np.abs(zz[None,None]-zc[...,None])/max(D,1.3*cell); Q=np.minimum(1-d,(f1[:,:,None]-.42)*2.4); Q=np.maximum(Q,-.6)
    if mode=='ring':   # a crown: round, its front before and its back behind, each spike only as high as his side view has it there
        low=Sd[int(y1-(y1-y0)*.45):y1]; q=np.where(low.any(0))[0]; l9,h9=np.percentile(q,3),np.percentile(q,97); mid=(l9+h9)/2; rz=(h9-l9)/2-D; u=np.clip((X-cx)/(np.abs(a-cx).max()+1),-1,1); arc=np.sqrt(np.maximum(1-u*u,0)); sl=np.minimum(np.sqrt(1+(rz/np.abs(a-cx).max()*u/np.maximum(arc,.12))**2),7)
        sd=f(cv2.dilate(Sd.astype(np.uint8),np.ones((9,9),np.uint8))>0,z0,z0+int((z1-z0)/cell)*int(1) if 0 else z1,y0,y1); sd=cv2.resize(sd,(len(zz),f1.shape[0])); Q=np.full(f1.shape+(len(zz),),-.6)
        for sgn in (-1,1): d=np.abs(zz[None,:]-(mid+sgn*rz*arc)[:,None])/(max(D,1.3*cell)*sl[:,None]); Q=np.maximum(Q,np.minimum(np.minimum(1-d[None],(f1[:,:,None]-.42)*2.4),(sd[:,None,:]-.4)*2))
    if nose is not None:   # a muzzle or a beak: how far out it goes, by how far along from the side (picture x, half width)
        zz=z0+(np.arange(Q.shape[2])+.5)*cell; X=a[0]+(np.arange(Q.shape[1])+.5)*cell; w9=np.interp(zz,[q[0] for q in nose],[q[1] for q in nose]); Q=np.minimum(Q,(1-(np.abs(X-V.cx)[:,None]/w9[None])**2.4)[None]*1.0)
    Q=gf(np.pad(Q.astype(np.float32),3,constant_values=-.6),sm_); v,t,_,_=measure.marching_cubes(Q,0.); v=v-3+.5; X=a[0]+v[:,1]*cell; Y=y0+v[:,0]*cell; Z=z0+v[:,2]*cell; v=np.stack([(V.cx-X)/s,(V.cy-Y)/s,(V.cz-Z)/s],1); return finish(v,t,tris)
def paint(V,pic,v,t,N): return bake('solid',pic,v,t,N=N,px_=V.px,scale=V.s)   # vm, ix, uv, V, normals, picture
def pack(L):   # L: name, at, v, n, uv, t, picture → one sheet, the largest first
    o=sorted(range(len(L)),key=lambda i:-len(L[i][6])); tot=sum(len(L[i][6])**2 for i in o); W=1024 if tot<=1024*1024 else 2048
    for H in (512,1024,2048,4096):
        if H*W<tot: continue
        free=[(0,0,W,H)]; at={}
        for i in o:
            N=len(L[i][6]); c=[q for q in free if q[2]>=N and q[3]>=N]
            if not c: break
            x,y,w,h=min(c,key=lambda q:(q[2]*q[3],q[1],q[0])); free.remove((x,y,w,h)); at[i]=(x,y)
            if w>N: free.append((x+N,y,w-N,N))
            if h>N: free.append((x,y+N,w,h-N))
        if len(at)==len(L): break
    T=np.zeros((H,W,3),np.uint8); out=[]
    for i,(n,a,v,nn,uv,t,q) in enumerate(L): x,y=at[i]; N=len(q); T[y:y+N,x:x+N]=q; out.append((n,a,v,nn,uv*[N/W,N/H]+[x/W,1-(y+N)/H],t))
    return out,T
w9=lambda o,f,*a:o.write(struct.pack('<'+f,*a)); nam=lambda o,n:(w9(o,'B',len(n)),o.write(n.encode()))
def mesh(o,v,n,uv,t,at=0): w9(o,'ii',len(v),t.size); [o.write(np.asarray(q,ty).tobytes()) for q,ty in ((v-at,'<f4'),(np.round(n*127),'i1'),(uv,'<f4'),(t,'<u2'))]
def save(path,L,T,low,high,eyes=()):   # as LuminarPaintedFoe.Whole reads it
    with open(path+'_painted.bytes','wb') as o:
        o.write(b'LUGP'); w9(o,'ffi',low,high,len(L))
        for n,at,v,nn,uv,t in L: assert len(v)<65535; nam(o,n); w9(o,'3f',*at); mesh(o,v,nn,uv,t,np.array(at))
        w9(o,'B',len(eyes)); [w9(o,'4fi',*p,r,c) for p,r,c in eyes]; w9(o,'B',0)
    cv2.imwrite(path+'_painted.jpg',T,[1,92])
def piece(folder,metres,half=0,R=.02,tris=2000,N=512,cell=2.,mode='solid',at=(.5,.5),**k):   # a thing alone in its picture: metres high; at: where its origin is, across and up
    V=View(folder,1,512,512,512); F,Sd=V.A['front'],V.A['side']; y=np.where(F.any(1))[0]; x=np.where(F.any(0))[0]; z=np.where(Sd.any(0))[0]; H=y[-1]-y[0]; mx=(x[0]+x[-1])/2; F=F if not half else F&((np.arange(len(F))<mx) if half>0 else (np.arange(len(F))>=mx))[None]; V=View(folder,H/metres,(x[0]+x[-1])/2 if at[0]==.5 else x[0]+(x[-1]-x[0])*at[0],y[-1]-H*at[1],(z[0]+z[-1])/2)
    v,t=carve(V,F,Sd,R,tris,cell,mode,**k); return paint(V,Pic1(V,F,Sd,None),v,t,N)
