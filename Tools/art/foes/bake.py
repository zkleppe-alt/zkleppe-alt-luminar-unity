from beast import *
import xatlas
def smooth_normals(v,t):
    a,inv,_=norms(v,t); n=a[inv]; return n/(np.linalg.norm(n,axis=1,keepdims=True)+1e-9)
def depthmap(p,z,t,W):   # nearest to the looker; z grows toward him
    Z=np.full((W,W),-1e9,np.float32)
    for q in t:
        a=p[q]; x0,y0=np.floor(a.min(0)).astype(int); x1,y1=np.ceil(a.max(0)).astype(int); x0=max(x0,0);y0=max(y0,0);x1=min(x1,W-1);y1=min(y1,W-1)
        if x1<x0 or y1<y0: continue
        X,Y=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1)); d=(a[1,1]-a[2,1])*(a[0,0]-a[2,0])+(a[2,0]-a[1,0])*(a[0,1]-a[2,1])
        if abs(d)<1e-6: continue
        l0=((a[1,1]-a[2,1])*(X-a[2,0])+(a[2,0]-a[1,0])*(Y-a[2,1]))/d; l1=((a[2,1]-a[0,1])*(X-a[2,0])+(a[0,0]-a[2,0])*(Y-a[2,1]))/d; l2=1-l0-l1; m=(l0>=-.02)&(l1>=-.02)&(l2>=-.02)
        zz=l0*z[q[0]]+l1*z[q[1]]+l2*z[q[2]]; s=Z[y0:y1+1,x0:x1+1]; s[m&(zz>s)]=zz[m&(zz>s)]
    return Z
def bake(k,pic,v,t,N=1024,far=1.0,inset=3,px_=None,scale=None):
    P=px_ or (lambda w,q:px(k,pic.W,w,q)); s=scale or S[k][0]; n=smooth_normals(v,t); at=xatlas.Atlas(); at.add_mesh(v.astype(np.float32),t.astype(np.uint32),n.astype(np.float32)); co=xatlas.ChartOptions(); co.max_iterations=2; po=xatlas.PackOptions(); po.resolution=N; po.padding=3; po.bilinear=True; at.generate(co,po); vm,ix,uv=at[0]
    V,NN=v[vm],n[vm]; ix=ix.astype(int); U=uv*N if uv.max()<=1.01 else uv; pos=np.zeros((N,N,3),np.float32); nor=np.zeros((N,N,3),np.float32); has=np.zeros((N,N),bool)
    for q in ix:
        a=U[q]; x0,y0=np.maximum(np.floor(a.min(0)-1).astype(int),0); x1,y1=np.minimum(np.ceil(a.max(0)+1).astype(int),N-1); X,Y=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1)); d=(a[1,1]-a[2,1])*(a[0,0]-a[2,0])+(a[2,0]-a[1,0])*(a[0,1]-a[2,1])
        if abs(d)<1e-9: continue
        l0=((a[1,1]-a[2,1])*(X+.5-a[2,0])+(a[2,0]-a[1,0])*(Y+.5-a[2,1]))/d; l1=((a[2,1]-a[0,1])*(X+.5-a[2,0])+(a[0,0]-a[2,0])*(Y+.5-a[2,1]))/d; l=np.stack([l0,l1,1-l0-l1],-1); m=l.min(-1)>-.001
        if m.any(): pos[Y[m],X[m]]=l[m]@V[q]; nor[Y[m],X[m]]=l[m]@NN[q]; has[Y[m],X[m]]=True
    p=pos[has]; nn=nor[has]; nn/=np.linalg.norm(nn,axis=1,keepdims=True)+1e-9; C=np.zeros((len(p),3)); T=np.zeros(len(p)); C0=np.zeros((len(p),3)); T0=np.zeros(len(p))
    for w,ax,ch in (('front',(0,0,1),'front'),('back',(0,0,-1),'back'),('side',(-1,0,0),'side'),('side',(1,0,0),'side')):
        ax=np.array(ax,float); face=nn@ax; Z=depthmap(P(w,v),v@ax,t,pic.W); q=P(w,p); zi=map_coordinates(nd.maximum_filter(Z,1),[q[:,1].clip(0,pic.W-1),q[:,0].clip(0,pic.W-1)],order=0); vis=np.clip(1-(zi-p@ax-.018)/.02,0,1)
        off=map_coordinates(cv2.GaussianBlur(pic.off[w].astype(np.float32),(0,0),2),[q[:,1].clip(0,pic.W-1),q[:,0].clip(0,pic.W-1)],order=1); vis=vis*(1-np.clip(off*2,0,1))
        c=np.stack([map_coordinates(pic.im[w][...,i],[q[:,1].clip(0,pic.W-1),q[:,0].clip(0,pic.W-1)],order=1) for i in range(3)],-1); g=np.maximum(face,0)**4*vis; C+=c*g[:,None]; T+=g; g0=np.maximum(face+.15,0)**2*(vis*.9+.1*(off<.3)); C0+=c*g0[:,None]; T0+=g0
    if k in EYES:   # his eyes as he drew them from before, on both sides of the head: one each
        el,_,er=EYES[k]; q=P('front',p); u=np.max([sm(2.1-np.linalg.norm(q-np.array(e),axis=1)/er) for e in el],0)*(nn[:,2]>.02)*(p[:,2]>np.percentile(p[:,2],55)); Z=depthmap(P('front',v),v@np.array([0,0,1.]),t,pic.W); zi=map_coordinates(Z,[q[:,1].clip(0,pic.W-1),q[:,0].clip(0,pic.W-1)],order=0); u=u*np.clip(1-(zi-p[:,2]-.05)/.03,0,1); c=np.stack([map_coordinates(pic.im['front'][...,i],[q[:,1].clip(0,pic.W-1),q[:,0].clip(0,pic.W-1)],order=1) for i in range(3)],-1); C=C*(1-u)[:,None]+c*u[:,None]; T=T*(1-u)+u
    conf=T/(T+.004); col=np.where(T[:,None]>1e-6,C/np.maximum(T,1e-6)[:,None],0)*conf[:,None]+(C0/np.maximum(T0,1e-6)[:,None])*(1-conf)[:,None]
    im=np.zeros((N,N,3),np.float32); im[has]=col; keep=np.zeros((N,N),np.float32); keep[has]=T0>1e-5
    for r in (3,5,9,17,33,65): b=cv2.blur(im*keep[...,None],(r,r)); g=cv2.blur(keep,(r,r)); z=(keep==0)&(g>1e-4); im[z]=b[z]/g[z][:,None]; keep[z]=1
    im[has&((keep==0)|(im.sum(2)<6))]=np.median(col[T0>1e-3],0)
    return vm,ix,np.stack([U[:,0]/N,1-U[:,1]/N],1),V,NN,np.clip(im,0,255).astype(np.uint8)
