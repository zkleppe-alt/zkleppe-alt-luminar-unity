# A livery made as separate pieces of armor over an undersuit, from pictures of each piece by itself (front, outside, back).
#   PIECES=<folder of the unpacked sets>  python3 pieces.py ../../../Web/forge/wraps luminar-knight-pieces:azure
# Every piece is a hollow shell: as wide as its front view and as deep as its outside view at every height, painted from whichever view faces that way, and CUT where the
# pictures show an opening or an edge (armholes, eye slits, the open backs of the leg plates), with a rim of real thickness round every cut. Each rides on its own bone.
# He is built standing with his arms down; metres, ground at 0. Left side only is drawn: the right is its mirror.
import sys, os, json, base64; import build as B; from build import *; import shells
SRC=os.environ.get('PIECES','/tmp/pz')+'/'; BG9=None
def straight():   # the pose the pieces are laid out in: standing tall, legs together, arms at his sides
    M={}; up=T_([0,L,0])
    for n in AT: M[n]=up
    for q in 'lr': H=AT['thigh_'+q]; K=np.eye(4); K[1,1]=LEG; G=up@T_(H)@K@T_(-H); M['thigh_'+q]=M['calf_'+q]=G; F=AT['foot_'+q]; M['foot_'+q]=T_((G@np.r_[F,1])[:3])@T_(-F)
    return M
HOLE=0   # near-black cloth on a near-black page: 1, a gap is one only if it runs off the page; 2, nor then, between the two edges of a cloth
def cutout(a,open_=0.,big=700):   # what's piece, what's behind it, and what's the dark inside of it seen through an opening
    a16=a.astype(np.int16); bg=np.median(np.vstack([a[2:14,2:-2].reshape(-1,3),a[-14:-2,2:-2].reshape(-1,3)]),0); d=np.abs(a16-bg).max(2); m=(d>9).astype(np.uint8); m=cv2.morphologyEx(m,cv2.MORPH_CLOSE,np.ones((3,3),np.uint8)); n,l,st,_=cv2.connectedComponentsWithStats(m); m=np.isin(l,[k for k in range(1,n) if st[k,4]>400]).astype(np.uint8)
    inv=1-m; n,l,st,_=cv2.connectedComponentsWithStats(inv); hole=np.isin(l,[k for k in range(1,n) if (st[k,0]==0 or st[k,1]==0 or st[k,0]+st[k,2]==m.shape[1] or st[k,1]+st[k,3]==m.shape[0] if HOLE else st[k,4]>big)]); m=np.where((inv>0)&~hole,1,m).astype(np.uint8)
    if HOLE==2: x=np.arange(m.shape[1]); any_=m.any(1); m=(any_[:,None]&(x>=m.argmax(1)[:,None])&(x<=(m.shape[1]-1-m[:,::-1].argmax(1))[:,None])).astype(np.uint8)
    if bg[1]-bg[2]>120: m=((d>9)&(l*0==0)).astype(np.uint8); m=cv2.morphologyEx(m,cv2.MORPH_OPEN,np.ones((3,3),np.uint8)); n,l,st,_=cv2.connectedComponentsWithStats(m); m=np.isin(l,[k for k in range(1,n) if st[k,4]>400]).astype(np.uint8)   # on a green page every gap is a gap
    ins=np.zeros_like(m)
    if open_:
        f=a.astype(np.float32)/255; lum=f@np.array([.11,.59,.30],np.float32); sat=(f.max(2)-f.min(2)); dk=((lum<open_)&(sat<.10)).astype(np.uint8); dk=cv2.morphologyEx(dk,cv2.MORPH_OPEN,np.ones((7,7),np.uint8)); n,l,st,_=cv2.connectedComponentsWithStats(dk); ins=np.isin(l,[k for k in range(1,n) if st[k,4]>big]).astype(np.uint8); ins=cv2.dilate(ins,np.ones((5,5),np.uint8))*m
    return m,ins
class Pic:   # a picture with a place: (h, t) in metres, across and up, to pixels
    def __init__(s,a,m,ins,A): s.a=np.ascontiguousarray(a); s.m=m; s.solid=(m&(1-ins)).astype(np.uint8); s.f=np.ascontiguousarray(fill(s.a,s.solid).astype(np.float32)); s.A=np.asarray(A,float); s.sd=cv2.distanceTransform(s.solid,cv2.DIST_L2,5)-cv2.distanceTransform(1-s.solid,cv2.DIST_L2,5); s.k=np.hypot(*s.A[:,0])
    def px(s,h,t): h,t=np.broadcast_arrays(np.asarray(h,float),np.asarray(t,float)); return (s.A[0,0]*h+s.A[0,1]*t+s.A[0,2]).astype(np.float32),(s.A[1,0]*h+s.A[1,1]*t+s.A[1,2]).astype(np.float32)
    def grab(s,q,h,t,bv=None): u,v=s.px(h,t); return cv2.remap(q,u.copy(),v.copy(),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE)
    def get(s,h,t): return s.grab(s.f,h,t)
    def dist(s,h,t): return s.grab(s.sd.astype(np.float32),h,t)/s.k
    def span(s,t,near=None,r=.45):   # from where to where it reaches at this height
        h=np.arange(-r,r,.0008); v=s.grab(s.m*255,h[None],np.full((1,len(h)),t))[0]>127
        if not v.any(): return None
        if near is None: i=np.where(v)[0]; return h[i[0]],h[i[-1]]
        i=np.argmin(np.abs(h-near)+(~v)*9); a=b=i
        while a>0 and v[a-1]: a-=1
        while b<len(h)-1 and v[b+1]: b+=1
        return h[a],h[b]
def folder(set_,n): return set_+'/'+next(f for f in sorted(os.listdir(SRC+set_)) if f.startswith(n))
BT=48; BD=1; K9=0.; CACHE={}   # K9: his build, 0 lean to 1 mighty. The second time through, every piece is cut exactly as it was the first
def by(lean,mighty): return lean+(mighty-lean)*K9
def load9(set_,p,turn=0):
    a=cv2.imread(next(f for f in (SRC+set_+'/'+q+'.png' for q in (p,p+'-panel',p+'-flat','back','front-panel')) if os.path.exists(f)))
    if a.shape[:2]!=(1024,1024):   # some sets are painted at other sizes: every one goes on the same page
        q=1024/max(a.shape[:2]); a=cv2.resize(a,None,fx=q,fy=q,interpolation=cv2.INTER_AREA if q<1 else cv2.INTER_CUBIC); h,w=a.shape[:2]
        if h!=1024 or w!=1024: b=np.full((1024,1024,3),np.median(a[2:12].reshape(-1,3),0),np.uint8); y,x=(1024-h)//2,(1024-w)//2; b[y:y+h,x:x+w]=a; a=b
    return np.ascontiguousarray(np.rot90(a,turn)) if turn else a
def place(a,open_,top,bot,flip=1,hc=0,scale=None,crop=None,big=700):   # its topmost pixel at height `top` and its lowest at `bot` (or of a given scale, from the top); its middle at hc
    m,ins=cutout(a,open_,big); 
    if crop: m=crop(m)*m; ins=ins*m
    r=np.where(m.sum(1)>3)[0]; c=np.where(m.sum(0)>3)[0]; k=1/scale if scale else (r[-1]-r[0])/(top-bot); return Pic(a,m,ins,[[flip*k,0,(c[0]+c[-1])/2-flip*k*hc],[0,-k,r[0]+k*top]])

# ── how he's proportioned against the artist's own standing figures (compare.py lays them side by side) ── his helm is a fifth broader than it's cut and sits
# down on his collar, the shoulder plates are smaller and lower, and he narrows to his belt
FIT={}; SHOULDER=('shoulder','shoulder2','sspike','shorn','lion','shell'); TRUNK=('chest','belt','uwaist','torso','harness','hipplate','hipplate0','hipplate1')
def slim(y): return np.interp(y,[.70,.95,1.10,1.22,1.33,1.46],[1.08,1.18,1.20,1.18,1.18,1.14])*FIT['stout'] if 'stout' in FIT else np.interp(y,[.70,.95,1.10,1.22,1.33,1.46],[1,.95,.91,FIT.get('waist',.89),.95,1])
def fit(V,N,W,name):
    V=np.array(V,float); N=np.array(N,float); h=np.array([w.get('Head',0)/sum(w.values()) for w in W])[:,None]; g=np.ones_like(V)
    if h.any(): k=np.array(FIT.get('head',(1.20,1.0,1.17))); c=np.array([0,1.70,.0]); V=V+h*((V-c)*(k-1)+[0,FIT.get('drop',-.050),FIT.get('ahead',0)]); g=1+h*(k-1); an=np.radians(FIT.get('nod',0))*h[:,0]; Y,Z=V[:,1]-1.70,V[:,2]+.02; V=np.c_[V[:,0],1.70+Y*np.cos(an)+Z*np.sin(an),-.02-Y*np.sin(an)+Z*np.cos(an)]; n2,n3=N[:,1].copy(),N[:,2].copy(); N=np.c_[N[:,0],n2*np.cos(an)+n3*np.sin(an),-n2*np.sin(an)+n3*np.cos(an)]
    if name in SHOULDER: k=FIT.get('shoulder',.86); c=np.where(V[:,:1]>0,1,-1)*np.array([[.262,0,0]])+[0,1.560,0]; V=c+(V-c)*k+[0,FIT.get('shy',-.012),0]; V[:,0]-=np.sign(c[:,0])*FIT.get('shx',.010)
    if name in TRUNK: k=slim(V[:,1])[:,None]; V=V*np.c_[k,k*0+1,1-(1-k)*.7]
    if name in FIT.get('parts',{}): k=np.array(FIT['parts'][name]); m=np.sign(np.median(V[:,0])) if abs(np.median(V[:,0]))>.05 else 0; c=FIT.setdefault('_c',{}).setdefault((name,m),np.array([np.abs(V[:,0]).mean()*m,V[:,1].mean(),V[:,2].mean()])); V=c+(V-c)*k[:3]+(k[3:] if len(k)>3 else 0)
    N=N/g; return V,N/(np.linalg.norm(N,axis=1,keepdims=True)+1e-9)
class Set(Out):
    def __init__(s,M): super().__init__(M); s.ch={}
    def add(s,V,N,uv,I,W,chart): V,N=fit(V,N,W,chart); s.seen=getattr(s,'seen',{}); s.seen.setdefault(chart,[]).append(V) if chart in ('chest','helm') else None; super().add(V,N,uv,I,W,chart)
    def put(s,V,N,uv,I,W,name,pair):
        V=np.asarray(V,float); N=np.asarray(N,float); s.add(V,N,uv,I,[W(*v) for v in V],name)
        if pair: V2=V*[-1,1,1]; s.add(V2,N*[-1,1,1],uv,np.asarray(I)[:,::-1],[{(b[:-2]+'_r' if b.endswith('_l') else b):a for b,a in W(*v).items()} for v in V],name)
class Other:   # the same, on his other side
    def __init__(s,O): s.O=O; s.ch=O.ch
    def put(s,V,N,uv,I,W,name,pair): s.O.put(np.asarray(V,float)*[-1,1,1],np.asarray(N,float)*[-1,1,1],uv,np.asarray(I)[:,::-1],RL(W),name,False)
def clip(V,N,uv,S,T,ids):   # cut a mesh along S = 0; gives what's left and the edge of the cut, in order round each triangle
    V=list(V); N=list(N); uv=list(uv); ids=list(ids); new={}; out=[]; 
    def mid(a,b):
        k=(min(ids[a],ids[b]),max(ids[a],ids[b]),uv[a][0]>.5)
        if k not in new: t=S[a]/(S[a]-S[b]); new[k]=len(V); V.append(V[a]+(V[b]-V[a])*t); n=N[a]+(N[b]-N[a])*t; N.append(n/(np.linalg.norm(n)+1e-9)); uv.append(tuple(np.array(uv[a])+(np.array(uv[b])-np.array(uv[a]))*t)); ids.append(('n',)+k[:2])
        return new[k]
    ins=[x>0 for x in S]
    for t in T:
        k=[ins[i] for i in t]; n=sum(k)
        if n==3: out.append(tuple(t))
        elif n:
            i=k.index(True) if n==1 else k.index(False); a,b,c=t[i],t[(i+1)%3],t[(i+2)%3]; p,q=(mid(a,b),mid(a,c)) 
            if n==1: out.append((a,p,q))
            else: out+= [(p,b,c),(p,c,q)]
    ec={}
    for t in out:
        for e in range(3): a,b=t[e],t[(e+1)%3]; k=(ids[a],ids[b]); k=k if str(k[0])<str(k[1]) else (k[1],k[0]); ec.setdefault(k,[]).append((a,b))
    return np.array(V),np.array(N),uv,out,[v[0] for v in ec.values() if len(v)==1]
def finish(O,name,V,N,uv,I,edge,W,pair,th):   # what's left of the shell, and a rim turned inward all round its edges
    V=np.asarray(V); N=np.asarray(N); used=sorted({i for t in I for i in t}); mp={o:i for i,o in enumerate(used)}; O.put(V[used],N[used],[uv[i] for i in used],[[mp[i] for i in t] for t in I],W,name,pair)
    if edge and th:
        P=[];Q=[];U=[];J=[]
        for a,b in edge:
            d=V[b]-V[a]; n=np.cross(d,N[a]+N[b]); n/=np.linalg.norm(n)+1e-9; k=len(P); P+=[V[a],V[b],V[b]-N[b]*th,V[a]-N[a]*th]; Q+=[n]*4; U+=[uv[a],uv[b],uv[b],uv[a]]; J+=[[k,k+2,k+1],[k,k+3,k+2]]
        P=np.array(P); Q=np.array(Q); t=np.array(J); g=np.cross(P[t[:,1]]-P[t[:,0]],P[t[:,2]]-P[t[:,0]]); s=np.sum(g*Q[t[:,0]],1)<0; t[s]=t[s][:,::-1]; O.put(P,Q,U,t.tolist(),W,name,pair)

def plain(a,m,q=110):   # the quietest patch of a plate high on his chest, to make more of the same from
    r=np.where(m.any(1))[0]; c=np.where(m.any(0))[0]; g=a.astype(np.float32); med=np.median(g[r[0]:r[0]+int(.6*(r[-1]-r[0]))][m[r[0]:r[0]+int(.6*(r[-1]-r[0]))]>0],0); best=None
    for y in range(r[0]+int(.14*(r[-1]-r[0])),r[0]+int(.58*(r[-1]-r[0]))-q,16):
        for x in range(c[0],c[-1]-q,16):
            if m[y:y+q,x:x+q].mean()<.999: continue
            p=g[y:y+q,x:x+q]; k=p.reshape(-1,3).std(0).sum()+.35*np.abs(p.reshape(-1,3).mean(0)-med).sum()
            if best is None or k<best[0]: best=(k,p)
    return best[1] if best else np.tile(med,(q,q,1))
def traps(O,p,C):   # the slope from his neck to his shoulder: muscle under overlapping plates, which the collar and the shoulder pieces ride on
    if C.get('traps')==0: return
    a=load9(p,'front'); m,_=cutout(a); t=plain(a,m) if 'trapof' not in C else (lambda x,y,q=110:a[y:y+q,x:x+q].astype(np.float32))(*C['trapof']); nu,nv=17,13; cw,ch=260,300; tile=np.vstack([np.hstack([t,t[:,::-1]]),np.hstack([t[::-1],t[::-1,::-1]])]); tile=np.tile(tile,(3,3,1))[:ch,:cw]
    u9=np.linspace(0,1,cw); L=4; f=(u9*L)%1; edge=np.clip((f-.86)/.08,0,1)*(u9<.99); shade=1-.22*(1-f)-.45*np.exp(-((f-.02)/.045)**2)*(u9>.05); tile=tile*shade[None,:,None]*np.interp(np.linspace(0,1,ch),[0,.25,.5,.75,1],[.62,.86,1.04,.86,.62])[:,None,None]+(26*edge)[None,:,None]; O.ch['traps'],H,B.BUMP['traps']=B.shape(tile.clip(0,255).astype(np.uint8),900,.003,ring=False)
    U,A=np.meshgrid(np.linspace(0,1,nu),np.linspace(-1,1,nv)); x=.048+U*by(.165,.178); top=np.interp(U,[0,.25,.55,1],[1.676,1.664,1.640,1.596])+C.get('trapy',0); th=A*1.95; rz=np.interp(U,[0,.4,.75,1],[.076,.092,.080,.050])*by(.95,1.06); ry=np.interp(U,[0,.5,1],[.110,.085,.045]); fl=(U*L)%1; lift=.0045*fl*(U<.99); z=-.014+(rz+lift)*np.sin(np.clip(th,-1.571,1.571)); y=top-ry+(ry+lift)*np.cos(np.clip(th,-1.571,1.571))-np.maximum(0,np.abs(th)-1.571)*.12
    V=np.dstack([x,y,z]); N=np.cross(np.gradient(V,axis=1),np.gradient(V,axis=0)); N/=np.linalg.norm(N,axis=2,keepdims=True)+1e-9; N=np.where(np.sum(N*np.dstack([0*x,y-(top-ry),z+.014]),2,keepdims=True)<0,-N,N); I=[t for j in range(nv-1) for i in range(nu-1) for t in ((j*nu+i,j*nu+i+1,j*nu+nu+i+1),(j*nu+i,j*nu+nu+i+1,j*nu+nu+i))]; I=np.array(I); Q=V.reshape(-1,3); M=N.reshape(-1,3); g=np.cross(Q[I[:,1]]-Q[I[:,0]],Q[I[:,2]]-Q[I[:,0]]); I=I[:,::-1] if np.sum(g*M[I[:,0]])<0 else I
    O.put(Q,M,[(float(u),float((v+1)/2)) for u,v in zip(U.ravel(),A.ravel())],I.tolist(),lambda x,y,z:(lambda k:{'spine_03':1-k+1e-5,'half_l':k+1e-6})(.62*sm((abs(x)-.09)/.12)),'traps',True)

def tube(O,name,ts,front,side,back,W,na=40,ex=2.2,cx=0.,cz=0.,inner='mirror',pair=False,th=.005,ppm=620,deep=.003,hold=(0,0),spans=None,cap=False,wid=1.,dep=1.,near=False,even=.5,seam=54,sig=1.,gap=0.,inset=.97,warp=None,mid=False,mincut=.0,nosidecut=False,face=0,seamb=None,unroll=0,lowfront=None):   # face: how far back from the front the face goes, all of it painted from the front view alone
    # ts: heights, from the top down. front/side/back: Pics whose h is x, z and x. cx, cz: where its middle goes. hold: how much of the top and bottom keeps the width of what's next to it (where the edge comes to a point)
    n=len(ts); R=[]
    for t in ts:
        a=front.span(t,0 if near else None) or (0,0); b=(side.span(t,0 if near else None) if side else None) or a; R.append([a[0],a[1],b[0],b[1]])
    R=np.array(R,float)
    if spans is not None: R=spans(ts,R)
    k0=int(np.argmin(abs(np.array(ts)-(ts[0]-hold[0])))); k1=int(np.argmin(abs(np.array(ts)-(ts[-1]+hold[1])))); 
    if hold[0]: R[:k0]=R[k0]
    if hold[1]: R[k1:]=R[k1]
    R=gaussian_filter1d(R,sig,axis=0,mode='nearest'); w=(R[:,1]-R[:,0])/2; c=(R[:,1]+R[:,0])/2; d=(R[:,3]-R[:,2])/2; z=(R[:,3]+R[:,2])/2
    A=(np.arange(na+1)/na)*2*np.pi-np.pi; p9=lambda v:np.sign(v)*np.abs(v)**(2/ex); s_,c_=p9(np.sin(A)),p9(np.cos(A)); X=c[:,None]+w[:,None]*s_; Z=z[:,None]+d[:,None]*c_; T=np.repeat(np.array(ts)[:,None],na+1,1)
    per=2*np.pi*np.sqrt((w.max()**2+d.max()**2)/2); hg=max(abs(ts[0]-ts[-1]),float(np.max(np.sum(np.sqrt(np.diff(X,axis=0)**2+np.diff(T,axis=0)**2+np.diff(Z,axis=0)**2),0)))*(1 if name=='shoulder' else 0)); cw,ch=int(np.clip(per*ppm,40,1000)),int(np.clip(hg*ppm,30,800)); old=CACHE.get(name) if K9 else None; cw,ch=old[:2] if old else (cw,ch); mp=lambda q:cv2.remap(q.astype(np.float32),*np.meshgrid(np.linspace(0,na,cw).astype(np.float32),np.linspace(0,n-1,ch).astype(np.float32)),cv2.INTER_LINEAR)
    x,y,zz,th9=mp(X),mp(T),mp(Z),mp(np.tile(A,(n,1))); cc,zc9=mp(np.tile(c[:,None],(1,na+1))),mp(np.tile(z[:,None],(1,na+1))); t9=np.abs(th9); sm9=np.radians(seam); sd=np.clip((t9-sm9)/.05+.5,0,1)*np.clip((np.pi-np.radians(seamb or seam)-t9)/.05+.5,0,1); 
    if inner=='edge': sd=np.where(th9<0,0,sd)
    if side is None: sd=sd*0
    fw=np.clip((np.pi/2-t9)/.05+.5,0,1); xs=cc+(x-cc)*inset; w99=mp(np.tile(w[:,None],(1,na+1))); xs=cc+np.sign(x-cc)*w99*inset*((1-unroll)*np.abs(x-cc)/(w99+1e-9)+unroll*np.minimum(t9,np.pi-t9)*2/np.pi) if unroll else xs; zs=zc9+(zz-zc9)*inset; col=front.get(xs,y)*(fw*(1-sd))[...,None]+back.get(xs,y)*((1-fw)*(1-sd))[...,None]; ds=np.where(fw>.5,front.dist(xs,y),back.dist(xs,y))
    if face: zb9=mp(np.tile((z-d)[:,None],(1,na+1))); zf9=mp(np.tile((z+d)[:,None],(1,na+1))); zs9=zc9+(zf9-zc9)*np.cos(sm9)**(2/ex); zs=np.minimum(zf9-face,zb9*.97+(zz-zb9)/(zs9-zb9)*(zf9-face-zb9*.97))
    if side is not None: col=col+side.get(zs,y)*sd[...,None]; ds=np.where((sd>.5)&((y>lowfront) if lowfront else True),np.full_like(ds,.05) if nosidecut else side.dist(zs,y),ds)   # below lowfront the front and back views alone say where it ends
    ds=cv2.GaussianBlur(np.concatenate([ds[:,-20:],ds,ds[:,:20]],1).astype(np.float32),(0,0),2.0)[:,20:-20]-mincut
    paint,H,B.BUMP[name]=B.shape(np.clip(col,0,255).astype(np.uint8),ppm,deep,even=even); O.ch[name]=paint
    mx,mz=(np.median(c[k0:k1+1]),np.median(z[k0:k1+1])) if mid else (0,0); V=np.dstack([(X-mx)*wid+cx,T,(Z-mz)*dep+cz]); 
    if warp: V=warp(V)
    nrm=lambda V:(lambda q:q/(np.linalg.norm(q,axis=2,keepdims=True)+1e-9))(np.cross(np.gradient(V,axis=0),(lambda g:(g.__setitem__((slice(None),0),V[:,1]-V[:,-2]),g.__setitem__((slice(None),-1),V[:,1]-V[:,-2]),g)[2])(np.gradient(V,axis=1)))); N=nrm(V); s=1 if np.mean(np.sum(N*(V-V.mean(1,keepdims=True)),2))>0 else -1; N*=s
    u9,v9=np.meshgrid(np.linspace(0,cw-1,na+1).astype(np.float32),np.linspace(0,ch-1,n).astype(np.float32)); H=cv2.remap(cv2.GaussianBlur(H.astype(np.float32),(0,0),max(.8,cw/na*.55)),u9,v9,cv2.INTER_LINEAR); H[:,0]=H[:,-1]=(H[:,0]+H[:,-1])/2; S=cv2.remap(ds,u9,v9,cv2.INTER_LINEAR); S[:,0]=S[:,-1]=(S[:,0]+S[:,-1])/2; S,H=old[2:] if old else (S,H); CACHE[name]=(cw,ch,S,H); V=V+N*(H+gap)[...,None]; N2=nrm(V)*s; N=np.where(np.sum(N2*N,2,keepdims=True)>0,N2,N)
    I=[]; q=na+1; ids=[(j,i%na) for j in range(n) for i in range(q)]
    for j in range(n-1):
        for i in range(na): a=j*q+i; I+=[(a,a+1,a+q+1),(a,a+q+1,a+q)]
    P=V.reshape(-1,3); I=np.array(I); g=np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]); 
    if np.sum(g*N.reshape(-1,3)[I[:,0]])<0: I=I[:,::-1]
    uv=[(i/na,j/(n-1)) for j in range(n) for i in range(q)]; r=clip(P,N.reshape(-1,3),uv,S.ravel(),I.tolist(),ids); V2,N2,uv2,I2,edge=r
    if cap:   # shut over the top
        c9=V[0,:-1].mean(0)+[0,.001,0]; k=len(V2); V2=np.vstack([V2,c9]); N2=np.vstack([N2,[0,1,0]]); uv2=uv2+[(.5,0)]; I2=I2+[(k,i,i+1) if np.cross(V[0,i]-c9,V[0,i+1]-c9)[1]>0 else (k,i+1,i) for i in range(na)]; top=set((0,i) for i in range(na)); edge=[e for e in edge if not (ids_of(e[0],ids) in top and ids_of(e[1],ids) in top)]
    finish(O,name,V2,N2,uv2,I2,edge,W,pair,th); return R
def ids_of(i,ids): return ids[i] if i<len(ids) else None

def undersuit(O,set_,rad=1.0,hw=1.,num='13',arm9=1.,leg9=1.,round9=False):   # the man under it all, from his own three pictures in the T-pose
    F={}
    for v,flip in (('front',False),('side',False),('back',True)): a=load9(folder(set_,num),v); a=np.ascontiguousarray(a[:,::-1]) if flip else a; m,_=cutout(a); F[v]=(a,m)
    fy,ay,cx,x0,x1,s=frame(F['front'][1]); k=1/s; f=Pic(*F['front'],0*F['front'][1],[[k,0,cx],[0,-k,fy]]); byy,bay,bcx,_,_,bs=frame(F['back'][1]); b=Pic(*F['back'],0*F['back'][1],[[1/bs,0,bcx],[0,-1/bs,byy]]); m=F['side'][1]; r=np.where(m.sum(1)>8)[0]; rf=np.where(F['front'][1].sum(1)>8)[0]; ss=s*(rf[-1]-rf[0])/(r[-1]-r[0]); an=np.where(m[int(r[-1]-.27/ss)])[0]; ft=np.where(m[int(r[-1]-20):int(r[-1]-6)].any(0))[0]; left=((an[0]+an[-1])/2-ft[0])>(ft[-1]-(an[0]+an[-1])/2); g=-1 if left else 1; heel=ft[-1] if left else ft[0]; sd=Pic(*F['side'],0*m,[[g/ss,0,heel+g*.095/ss],[0,-1/ss,r[-1]]])
    trW=lambda x,y,z:(lambda y:(lambda u,v:{'pelvis':1-u+1e-4,'spine_02':u*(1-v)+1e-4,'spine_03':v+1e-4})(sm((y-.98)/.12),sm((y-1.16)/.14)))(y-L)
    def tr(ts,R): top=np.interp(ts,[1.0,1.40,1.46,1.52,1.58,1.63,1.70],[.5,.5,.19,.17,.12,.075,.070]); R[:,0]=np.maximum(R[:,0],-top); R[:,1]=np.minimum(R[:,1],top); i=int(np.argmin(abs(ts-1.36))); k=np.interp(ts,[1.36,1.50,1.58,1.65,1.74],[1,.94,.80,.62,.60]); hi=ts>1.36; R[hi,2]=R[i,2]*k[hi]; R[hi,3]=R[i,3]*k[hi]; return R
    wq=lambda ts,v:np.interp(ts,[.92,1.0,1.10,1.20,1.235,1.27,1.34],v)*by(.90,1.)   # hips and waist that fill his belt
    tube(O,'uwaist',np.arange(.92,1.345,.024)[::-1],f,sd,b,trW,na=36,ex=2.4,mid=True,spans=lambda ts,R:(lambda w,z,k:np.c_[-w,w,-k,z])(wq(ts,[.150,.192,.203,.190,.178,.140,.115]),wq(ts,[.095,.130,.142,.146,.134,.104,.085]),wq(ts,[.100,.140,.150,.146,.132,.100,.080])),th=0,deep=.002,ppm=330,wid=1,dep=1,nosidecut=True,mincut=-9,inner='mirror',even=.3)
    tube(O,'uneck',np.arange(1.625,1.735,.02)[::-1],f,sd,b,trW,na=36,spans=lambda ts,R:np.array([[-w,w,-w*1.05,w*1.0] for w in np.interp(ts,[1.57,1.64,1.74],by(np.array([.105,.068,.062]),np.array([.115,.082,.074])))]),th=0,deep=.002,ppm=330,wid=1,dep=1,nosidecut=True,mincut=-9,inner='mirror',even=.3)
    ph=np.arctan((np.median([f.span(y,.27)[0]+f.span(y,.27)[1] for y in np.arange(.12,.30,.02)])/2-.105)/(1.1016-.21)); ax=lambda y:.105+(1.1016-y)*np.tan(ph)
    def leg(P): Q=Pic(P.a,P.m,0*P.m,P.A@np.array([[1,-np.tan(ph),.105+1.1016*np.tan(ph)],[0,1,0],[0,0,1]])); return Q
    lf,lb=leg(f),leg(b); lW=lambda x,y,z:(lambda t,q:{'thigh_l':t*(1-q)+1e-5,'calf_l':1-t+1e-5,'pelvis':q*t+1e-6})(sm((y-.60)/.10),sm((y-1.02)/.10)*.5)
    def ls(ts,R): a=np.interp(ts,[.2,.45,.60,.80,1.1],[.030,.034,.040,.060,.086]); R[:,0]=np.maximum(R[:,0],-a); R[:,1]=np.minimum(R[:,1],a); R[:,2]=np.maximum(R[:,2],-a*1.08); R[:,3]=np.minimum(R[:,3],a*1.05); return R
    tube(O,'uleg',np.arange(.17,1.12,.024)[::-1],lf,sd,lb,lW,na=20,near=True,mid=True,spans=lambda ts,R:(lambda a:np.c_[-a,a,-a*1.05,a*1.02])(leg9*np.interp(ts,[.2,.45,.60,.80,1.1],by(np.array([.030,.028,.040,.060,.086]),np.array([.032,.030,.046,.074,.102])))),cx=.105,th=0,deep=.002,ppm=300,nosidecut=True,mincut=-9,pair=True,even=.3)
    # his arm, turned down from straight out: along it is down him, up is outward
    arm=lambda P:Pic(P.a,P.m,0*P.m,P.A@np.array([[0,-1,.2+1.5606],[1,0,1.5606],[0,0,1]])); af,ab=arm(f),arm(b); aW=lambda x,y,z:(lambda d:(lambda u,e:{'half_l':1-u+1e-5,'upperarm_l':u*(1-e)+1e-5,'lowerarm_l':u*e+1e-5})(sm((d-.06)/.08),sm((d-.24)/.10)))(1.5606-y)
    def as_(ts,R): a=np.interp(1.5606-ts,[0,.1,.28,.5,.56],[.050,.040,.036,.036,.034]); R[:,0]=np.maximum(R[:,0],-a); R[:,1]=np.minimum(R[:,1],a); R[:,2]=-a; R[:,3]=a; return R
    tube(O,'uarm',np.r_[1.5945,1.590,1.580,np.arange(1.015,1.570,.022)[::-1]] if round9 else np.arange(1.015,1.60,.022)[::-1],af,None,ab,aW,na=18,near=True,mid=True,spans=lambda ts,R:(lambda a:np.c_[-a,a,-a,a])(arm9*(np.sqrt(np.clip(1.004-np.clip((ts-1.525)/.070,0,1)**2,0,1)) if round9 else 1)*np.interp(1.5606-ts,[0,.1,.28,.5,.56],by(np.array([.050,.040,.036,.036,.034]),np.array([.062,.054,.047,.044,.038])))),cx=.250,th=0,deep=.002,ppm=300,mincut=-9,pair=True,even=.3,cap=round9,sig=.5 if round9 else 1.)
    d=Pic(*F['front'],0*F['front'][1],[[1/s,0,cx],[0,-1/s,fy]]); hs=lambda ts,R:hw*np.array([[-w,w,-w*1.12,w*1.12] for w in [.080*np.sqrt(max(.01,1-((t-1.80)/.115)**2)) if t>1.80 else .080*(1-.12*(1.80-t)/.12) for t in ts]])
    tube(O,'uhead',np.r_[1.912,np.arange(1.64,1.905,.02)[::-1]],d,None,b,lambda x,y,z:{'Head':1.},na=18,spans=hs,th=0,deep=0,ppm=260,mincut=-9,even=0)

def luminar(set_,key):
    FIT.clear(); FIT.update(CFG.get(key,{}).get('fit',{})); O=Set(straight()); O.key=key; undersuit(O,set_,hw=CFG.get(key,{}).get('hw',1.)); S=lambda p:folder(set_,p); C=CFG.get(key,{}); st=C.get('st',.0115); dk=lambda v:C['dk'] if 'dk' in C else v
    # ── chest and back ──
    p=S('04'); top,bot=1.690,C.get('chestbot',1.232); f,s,b=place(load9(p,'front'),dk(.17),top,bot),place(load9(p,'side'),dk(.17),top,bot,flip=-1),place(load9(p,'back'),0,top,bot,flip=-1)
    def flare(V):   # its foot opens out to meet the belt
        V=V.copy(); y=V[:,0,1]; lo=y<1.30; w=np.abs(V[lo,:,0]).max(); d=(V[lo,:,2].max()-V[lo,:,2].min())/2; k=sm((1.44-y)/.17)[:,None]; nk=(1-.36*sm((y-1.565)/.060) if key in shells.H else 1+0*y)[:,None]; nk=nk*(1-C['tuck']*sm(((1.42 if C['tuck']>.065 else 1.315)-y)/(.13 if C['tuck']>.065 else .05)))[:,None] if C.get('tuck') else nk; V[...,0]*=nk; V[...,2]*=nk; V[...,0]*=1+k*max(0,by(.166,.185)/w-1); V[...,2]*=1+k*max(0,by(.130,.146)/d-1); return V
    cW=lambda x,y,z:(lambda y:(lambda u,v:{'spine_02':1-v+1e-4,'spine_03':v*u+1e-4})(1,sm((y-1.12)/.14)))(y-L)
    tube(O,'chest',np.arange(bot,top,st)[::-1],f,s,b,cW,na=56,ex=2.5,hold=(.035,.035),deep=.004,cz=by(-.005,.002),dep=by(1.06,1.26),wid=by(1.02,1.20),th=.006,seam=C.get('cseam',72),nosidecut=bool(C.get('solid')),warp=flare)
    traps(O,S('04'),C)
    # ── belt ──
    p=S('05')
    if C.get('belt9'): hoop9(O,p,*C['belt9'][:2],beltW,z=(C['belt9']+(.80,))[2])
    elif C.get('hoop'): hoop(O,p,2*by(.176,.196),*C['hoop'])
    else:
        sc=2*by(.176,.196)*(1.06 if C.get('chain') else 1)/ (lambda m:(lambda r:r.max()-r.min())(np.where(m.any(0))[0] if C.get('chain') else np.where(m[int(np.where(m.any(1))[0][0]+60)])[0]))(cutout(load9(p,'front'))[0]); f,s,b=[place(load9(p,v),0,1.292,0,flip=g,scale=sc) for v,g in (('front',1),('side',-1),('back',-1))]
        hb=(lambda r:(r[-1]-r[0])*sc)(np.where(f.m.any(1))[0]); hb=min(hb,C['sash'][0]) if C.get('sash') else hb; tube(O,'belt',np.linspace(1.284,1.292-hb,24),f,s,b,beltW,na=60,ex=2.5,deep=.002,gap=.006,th=.005)
    # ── shoulder ──
    p=S('01'); H=by(.285,.318)*C.get('sh',1); top=by(1.690,1.708)+C.get('shy',0); ld=(lambda v:nospikes(load9(p,v),load9(S('18'),'back'))) if C.get('spikes') else (lambda v:(lambda a:(a.__setitem__(slice(0,int(1024*C.get('shblank',0))),a[4,4]),a)[1])(load9(p,v))); f,s,b=place(ld('front'),dk(.20),top,top-H),place(ld('outside'),dk(.20),top,top-H,flip=-1),place(ld('back'),dk(.20),top,top-H,flip=-1)
    for O9,n9,f,s,b in [(O,'shoulder',f,s,b)]+([(Other(O),'shoulder2')+tuple(place(load9(S('17'),v),dk(.20) if 'sh2' in C else 0,top+C.get('sh2',(0,1))[0],top+C.get('sh2',(0,1))[0]-H*C.get('sh2',(0,1))[1],flip=g) for v,g in (('front',1),('outside',-1),('back',-1)))] if C.get('right') else []): tube(O9,n9,(lambda top,H:np.r_[top-.001,top-.004,np.linspace(top-.010,top-H,C.get('shn',32))])(*((top+C['sh2'][0],H*C['sh2'][1]) if n9=='shoulder2' and 'sh2' in C else (top,H))),f,s,b,lambda x,y,z:{'spine_03':.22,'half_l':.78},na=44,ex=2.1,cx=by(.250,.252)+C.get('shx',0),cz=-.004,wid=by(.95,1.00)*C.get('shw',1),dep=by(.90,1.00)*C.get('shd',1),inner='edge',pair=not C.get('right'),hold=(0,H*C.get('shh',.236)),deep=.004,cap=C.get('shcap',True),th=.006,seam=50)
    # ── upper arm and elbow ── drawn lying along; stood on end
    p=S('02'); ax9=.253; el=1.2726; q9=C.get('elbow',.85); Ln=.2482/q9; top=el+q9*Ln
    pick=lambda v,t:load9(p,v,t); f,s,b=place(pick('front',-1),dk(.17),top,top-Ln),place(pick('outside',-1),dk(.17),top,top-Ln,flip=-1),place(pick('back',1),dk(.17),top,top-Ln,flip=-1)
    def sym(lim):   # the flap that hangs from the elbow is left off: as far out as it goes on the good side
        def g(ts,R):
            m=np.median((R[:,0]+R[:,1])[:len(ts)//2])/2; r=np.minimum(R[:,1]-m,lim); q=np.minimum(m-R[:,0],r*1.05); R[:,0]=m-q; R[:,1]=m+r; mz=np.median((R[:,2]+R[:,3])[:len(ts)//2])/2; e=np.minimum(np.minimum(R[:,3]-mz,mz-R[:,2]),lim); R[:,2]=mz-e; R[:,3]=mz+e; return R
        return g
    uW=lambda x,y,z:(lambda e:{'upperarm_l':1-e*.5,'lowerarm_l':e*.5+1e-5})(sm((el+.055-y)/.03))
    tube(O,'upperarm',np.arange(top-Ln,top,st)[::-1],f,s,b,uW,na=36,cx=ax9-.0,wid=by(1.24,1.52)*C.get('armw',1),dep=by(1.24,1.52)*C.get('armw',1),mid=True,spans=sym(.082),pair=True,deep=.004,hold=(.025,.02),th=.005,seam=38)
    # ── forearm, and the plate on the back of his hand ──
    p=S('03'); top=1.222; full=.415; f,s,b=place(pick('front',-1),dk(.17),top,top-full),place(pick('outside',-1),dk(.17),top,top-full,flip=-1),place(pick('back',1),dk(.17),top,top-full,flip=-1); bot=top-C.get('armlen',.222)
    tube(O,'forearm',np.arange(bot,top,st)[::-1],f,s,b,lambda x,y,z:{'lowerarm_l':1.},na=36,cx=.260,cz=.012,wid=by(1.,1.20),dep=by(1.,1.20),mid=True,spans=sym(.074),pair=True,deep=.004,hold=(.03,.0),th=.005)
    if not C.get('nohand'):
        a=load9(p,'outside'); a=np.ascontiguousarray(np.rot90(a,-1)); hm,_=cutout(a); q8=np.where(hm.any(1))[0]; k8=(q8[-1]-q8[0])/full; y8=lambda t:int(q8[0]+(top-t)*k8); f8=a.astype(np.float32)/255; brown=((f8[...,2]-f8[...,0])/(f8.max(2)+1e-3)>.40)&(f8.max(2)<.60); hm=(hm*(~brown)).astype(np.uint8); hm[:y8(top-.500*full)]=0; hm[y8(top-.765*full):]=0; hm=cv2.morphologyEx(hm,cv2.MORPH_OPEN,np.ones((9,9),np.uint8)); n,l,st9,_=cv2.connectedComponentsWithStats(hm); hm=(l==1+np.argmax(st9[1:,4])).astype(np.uint8); hm=cv2.morphologyEx(hm,cv2.MORPH_CLOSE,np.ones((25,25),np.uint8)); c8=np.where(hm.any(0))[0]
        sheet(O,'handplate',Pic(a,hm,0*hm,[[-k8,0,(c8[0]+c8[-1])/2],[0,-k8,q8[0]+k8*top]]),lambda h,t:.309-.10*(1.0-t),span=0,W=lambda x,y,z:{'hand_l':1.},z0=.028,bend=.055,th=.004,grid=(18,16))
    # ── hip plate: a curved sheet over the outside of his hip ──
    p=None if C.get('nohips') else S('06'); top,bot=C.get('hip',(1.175,.765)); f=place(load9(p,'outside'),0,top,bot,flip=-1) if p else None; hW=lambda x,y,z:{'pelvis':.45,'thigh_l':.55}
    if C.get('nohips'): pass
    elif C.get('hips'):
        for n9,(v9,rot,out9,t0,t1) in enumerate(C['hips']): f=place(load9(p,v9),dk(.17),t0,t1,flip=-1 if v9=='outside' else 1); f=f if v9=='outside' else Pic(f.a[:,::-1].copy(),f.m[:,::-1].copy(),0*f.m,[[f.A[0,0],0,1023-f.A[0,2]],f.A[1]]); f=Pic(f.a,f.m,0*f.m,f.A); sheet(O,'hipplate'+str(n9),f,lambda h,t:by(.180,.202)+out9+C.get('hipflare',.16)*(1.20-t),span=0,W=hW,z0=.006,bend=C.get('hipbend',by(.165,.19)),rot=rot,flat=C.get('hipflat',1.))
    else: sheet(O,'hipplate',f,lambda h,t:by(.200,.224)+.10*(top-t),span=.62,W=hW,z0=.006)
    # ── thigh and knee, shin, boot ──
    # The artist paints the kneecap on both his thigh piece and (for some) his shin piece: it's one kneecap. LEGS says how far down each piece its middle is
    # painted, and both are set so that it falls on the joint; the thigh's goes over, the shin's tucks up under it, and round the joint the two bend as one.
    if C.get('robe'): robelegs(O,S)
    elif C.get('leg9'):
        tf,sf=C['leg9'][:2]; J=C.get('joint',.605); Ht=float(np.clip(.165/(1-tf),.50,.58)); top=J+tf*Ht; kW=lambda x,y,z:(lambda k:{'thigh_l':1-k+1e-5,'calf_l':k+1e-5})(sm((.715-y)/.215)); lo9=C.get('shinbot',.150)
        Hs=(J-lo9)/(1-sf) if sf else C.get('shintop',.600)-lo9; top=lo9+Hs; g9=.447/Hs*C.get('shinw',1.0); tk=C.get('tuckin',.84)
        SH9=[]
        def under9(V):
            k=sm((V[...,1]-.47)/.06)*(1-tk); c=np.array([.105,0,.004]); V=V.copy(); V[...,0]=c[0]+(V[...,0]-c[0])*(1-k); V[...,2]=c[2]+(V[...,2]-c[2])*(1-k); 
            x,z=V[...,0]-.105,V[...,2]-.004; th=np.arctan2(x,z); r=np.hypot(x,z); ys=V[:,0,1]; q=np.argsort(ys); ts9=np.linspace(-np.pi,np.pi,73); SH9[:]=[ys[q],ts9,np.array([np.interp(ts9,th[a][o],r[a][o],period=2*np.pi) for a in q for o in [np.argsort(th[a])]])]; return V
        p=S('08'); f,s,b=place(mouth(load9(p,'front')),dk(.20),top,top-Hs),place(load9(p,'outside'),dk(.20),top,top-Hs,flip=-1),place(mouth(load9(p,'back')),dk(.22),top,top-Hs,flip=-1)
        tube(O,'shin',np.arange(top-Hs,top,st*Hs/.447*C.get('legst',1))[::-1],f,s,b,kW,na=36,cx=.105,cz=by(0,-.004),wid=by(1.08,1.30)*g9,dep=by(1.12,1.34)*g9,pair=True,hold=(.045,.035),deep=.004,th=.005,seam=C.get('shinseam',62),mid=True,spans=strapless(.010),warp=under9)
        def over9(V):   # its lower end lies on his shin, all the way round, and never inside it
            V=V.copy(); x,y,z=V[...,0]-.105,V[...,1],V[...,2]-.004; r=np.hypot(x,z)+1e-9; th=np.arctan2(x,z); ys,ts9,R9=SH9; rs=cv2.remap(R9.astype(np.float32),((th+np.pi)/(2*np.pi)*(len(ts9)-1)).astype(np.float32),((y-ys[0])/(ys[-1]-ys[0])*(len(ys)-1)).astype(np.float32),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE)+.010
            k=sm((.585-y)/.10); on=sm((ys[-1]-y)/.03); r2=np.maximum(r+(rs-r)*k*.85,rs); r2=r+(r2-r)*on; V[...,0]=.105+x*r2/r; V[...,2]=.004+z*r2/r; return V
        top=J+tf*Ht; p=S('07'); f,s,b=place(load9(p,'front'),0,top,top-Ht),place(load9(p,'outside'),0,top,top-Ht,flip=-1),place(load9(p,'back'),dk(.22),top,top-Ht,flip=-1); g9=.435/Ht*C.get('thighw',1.06)
        tube(O,'thigh',np.arange(top-Ht,top,st*Ht/.435*C.get('legst',1))[::-1],f,s,b,kW,na=36,cx=.108,cz=.010,wid=by(1.04,1.24)*g9,dep=by(1.,1.20)*g9,pair=True,hold=(.03,.075*Ht/.435),deep=.004,th=.005,seam=C.get('legseam',56),mid=True,spans=strapless(.012),warp=over9,lowfront=J-.045)
    else:
        p=S('07'); top=C.get('thightop',.985); Hh=C.get('thighh',.435); kn=C.get('knee',.735); f,s,b=place(load9(p,'front'),dk(.20),top,top-Hh),place(load9(p,'outside'),dk(.20),top,top-Hh,flip=-1),place(load9(p,'back'),dk(.22),top,top-Hh,flip=-1)
        def noskew(ts,R): return R
        tube(O,'thigh',np.arange(top-Hh,top,st)[::-1],f,s,b,lambda x,y,z:(lambda k:{'thigh_l':1-k*.5,'calf_l':k*.5+1e-5})(sm((kn-y)/.03)),na=36,cx=.108,cz=.010,wid=by(1.04,1.24),dep=by(1.,1.20),pair=True,hold=(.03,.075),deep=.004,th=.005,seam=48,mid=True,spans=strapless(.012))
        p=S('08'); top=.612; Hh=.447; f,s,b=place(load9(p,'front'),dk(.20),top,top-Hh),place(load9(p,'outside'),dk(.20),top,top-Hh,flip=-1),place(load9(p,'back'),dk(.22),top,top-Hh,flip=-1)
        tube(O,'shin',np.arange(top-Hh,top,st)[::-1],f,s,b,lambda x,y,z:{'calf_l':1.},na=36,cx=.105,cz=by(0,-.004),wid=by(1.08,1.30),dep=by(1.12,1.34),pair=True,hold=(.045,.035),deep=.004,th=.005,seam=48,mid=True,spans=strapless(.010))
    if C.get('cowl'): cowl(O,S('15'))
    if C.get('gauntlet'): gauntlet(O,S('03'))
    if C.get('gorget'): gorget(O,S('11'),*C['gorget'])
    global BT,BD,LEG9,SHAFT; SHAFT=C.get('shaft9',9); LEG9=bool(C.get('leg9')); BT=C.get('bt',48); BD=0 if 'bt' in C else 1; topless(O,S('09')); boot(O,S('09')); (C['head'](O,S,C) if C.get('head') else helm(O,S('10'),None if C.get('bare') else S('11'),C)); O.ch['uhead']=(O.ch['uhead']*C.get('dim',.45)).astype(np.uint8); [O.ch.__setitem__(q,(O.ch[q]*C['under']).astype(np.uint8)) for q in ('uleg','uwaist','uarm') if C.get('under')]; gear(O,S('12')); (halo(O,S('16'),C['halo']) if C.get('halo') else None)
    if C.get('spikes'): spikes(O,S('17'),S('18'),C)
    if C.get('wing'): wing(O,S('15'))
    if C.get('more'): C['more'](O,S,C)
    if C.get('sash'): _,poly9,an9,sz9=C['sash']; plate(O,'sash',S('05'),'front',sz9,(.098,1.236,.160),(.86,0,-.51),(-.03,1,-.060),anchor=an9,thick=.020,W=lambda x,y,z:(lambda k:{'pelvis':1-.55*k,'thigh_l':.55*k+1e-5})(sm((1.24-y)/.12)),step=20,poly=poly9)
    return O
beltW=lambda x,y,z:(lambda k:{'pelvis':1-k*.35,'thigh_l':k*.35*sm(.5+x/.2)+1e-5,'thigh_r':k*.35*sm(.5-x/.2)+1e-5})(sm((1.20-y)/.15))
def hoop(O,p,width,top,h,mid=0,by9=None):   # straighten the curve it's drawn with, and leave off the far side of the hoop
    P9={}
    for v,g in (('front',1),('back',-1),('side',-1)):
        a=load9(p,v); m,_=cutout(a); c=np.where(m.sum(0)>20)[0]; bot=np.array([np.where(m[:,x])[0].max() for x in range(c[0],c[-1]+1)],float); xs=np.arange(c[0],c[-1]+1); xc,W=(c[0]+c[-1])/2,(c[-1]-c[0])/2+1; q=np.sqrt(np.maximum(0,1-((xs-xc)/W)**2)); ok=(np.abs(xs-xc)<W*.93); f8=a.astype(int); 
        for _ in range(6): B1,A1=np.polyfit(q[ok],bot[ok],1); e=bot-(A1+B1*q); ok=(np.abs(xs-xc)<W*.95)&(np.abs(e)<max(4,np.median(np.abs(e[ok]))*2.2))
        if v=='side': ok=(xs>xc)&(np.abs(xs-xc)<W*.93); B1,A1=np.polyfit(q[ok],bot[ok],1)
        side=[np.ptp(np.where(m[:,int(xc+W*t)])[0]) for t in ((.955,.965,.975) if v=='side' else (.955,.965,.975,-.955,-.965,-.975))]; hB=np.median(side); A1,B1,hB=(by9[v][0]+by9[v][2],by9[v][1],by9[v][2]) if by9 else (A1,B1,hB); u,w=np.meshgrid(np.arange(1024,dtype=np.float32),np.arange(1024,dtype=np.float32)); sh=(B1*np.sqrt(np.maximum(0,1-((u-xc)/W)**2))).astype(np.float32); a2=cv2.remap(a,u,w+sh,cv2.INTER_LINEAR); m2=cv2.remap(m,u,w+sh,cv2.INTER_NEAREST); f8=a2.astype(int); gold=((f8[...,2]>120)&(f8[...,2]-f8[...,0]>50)); lim=A1-hB
        if mid: gold=np.abs(u-xc)<W*mid if v=='front' else u<c[0]+W*mid*.9
        if v=='back': gold[:]=False
        m2=np.where((w<lim)&~gold,0,m2).astype(np.uint8); m2=cv2.morphologyEx(m2,cv2.MORPH_OPEN,np.ones((5,5),np.uint8)); k=2*W/width if v!='side' else hB/h; kv=hB/h; P9[v]=Pic(a2,m2,0*m2,[[g*k,0,xc],[0,-kv,A1+kv*(top-h)]])
    w0,d0=width/2,width/2*.80
    tube(O,'belt',np.linspace(top+.018,top-h-.075,26),P9['front'],P9['side'],P9['back'],beltW,na=60,ex=2.5,deep=.002,gap=.006,th=.005,spans=lambda ts,R:np.tile([[-w0,w0,-P9['side'].m.any(0).sum()/2/P9['side'].k,P9['side'].m.any(0).sum()/2/P9['side'].k]],(len(ts),1)),dep=d0/(P9['side'].m.any(0).sum()/2/P9['side'].k))
CFG=dict(sable=dict(hips=(('outside',-.22,.010,1.236,.800),('front',.80,.006,1.236,.815)),capetop=1.618,dim=.12,head=lambda O,S,C:hooded(O,S,C),hole=1,clothhole=2,dk=.055,hw=.84,hoop=(1.268,.066,.18),sh=.90,shy=-.082,shx=.024,flaps=False,panels=((1.262,.690),(1.262,.690))),
    robby=dict(hips=(('outside',-.22,.010,1.236,.800),('front',.80,.006,1.236,.815)),clothhole=2,head=lambda O,S,C:skull(O,S,C),spikes=True,wing=True,cape=False,dk=.055,hoop=(1.268,.060,.20,dict(front=(402,35,151),side=(422,30,146),back=(434,38,150))),sh=.90,shy=.004,shx=.012,panel=(.112,.165,.70)),
    azure=dict(cowl=True,nohips=True),glory=dict(hoop=(1.262,.072),sh=.98,shy=-.004,shx=.020,shw=1.06,shd=1.05,shh=.22,shcap=False,face=.105,hips=(('outside',-.25,.012,1.205,.775),('front',.78,.004,1.205,.795)),crest=dict(H=.325,low=1.862,z=.045,full=.034),halo=dict(R=.142,y=1.905,z=-.158),flaps=False,panels=((1.262,.665),(1.262,.80))))
NEW='crimson forest argent guardian winter ranger gilt stormward fallen champion deepwater gideon wyrm'.split()
for k9 in NEW: CFG[k9]=dict(bare=True,hips=(('outside',-.24,.010,1.205,.775),('front',.79,.005,1.205,.795)),flaps=False,panels=((1.262,.665),(1.262,.80)))
# ── what sticks out ──
def sweep(O,name,a,c2,w2,C3,R3,W,pair,na=12,ns=24,flat=1.):   # a horn: the drawing straightened along the line c2 (pixels, half as wide as w2), wrapped round a tapering tube along C3 (metres)
    cu=lambda P,n:np.array([np.interp(np.linspace(0,1,n),np.linspace(0,1,len(P)),np.array(P,float)[:,k]) for k in range(np.array(P).shape[1])]).T; sm9=lambda Q:gaussian_filter1d(Q,len(Q)/len(C3)*.45,axis=0,mode='nearest')
    if name not in O.ch:
        n=300; c=sm9(cu(c2,n)); w=np.interp(np.linspace(0,1,n),np.linspace(0,1,len(w2)),w2); t=np.gradient(c,axis=0); t/=np.linalg.norm(t,axis=1,keepdims=True); m,_=cutout(a); f=fill(a,cv2.erode(m,np.ones((5,5),np.uint8))).astype(np.float32); q=np.linspace(-.94,.94,110); X=(c[:,None,0]-t[:,None,1]*q*w[:,None]).astype(np.float32); Y=(c[:,None,1]+t[:,None,0]*q*w[:,None]).astype(np.float32)
        O.ch[name],_,B.BUMP[name]=B.shape(cv2.remap(f,X,Y,cv2.INTER_LINEAR).clip(0,255).astype(np.uint8),700,.002,ring=False); B.BUMP[name][...,1]*=.25
    C=sm9(cu(C3,ns*4))[np.linspace(0,ns*4-1,ns).astype(int)]; C[0]=C3[0]; C[-1]=C3[-1]; r=np.interp(np.linspace(0,1,ns),np.linspace(0,1,len(R3)),R3); T=np.gradient(C,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True); e=np.cross(T[0],[0,0,1.]); e/=np.linalg.norm(e); E=[]
    for k in range(ns): e=e-T[k]*(e@T[k]); e/=np.linalg.norm(e); E.append(e)
    E=np.array(E); G=np.cross(T,E); th=np.arange(na+1)/na*2*np.pi; N=E[:,None]*np.sin(th)[None,:,None]+G[:,None]*np.cos(th)[None,:,None]*flat; V=C[:,None]+N*r[:,None,None]; uv=[((1+np.sin(x))/2,k/(ns-1)) for k in range(ns) for x in th]; I=[]
    for k in range(ns-1):
        for i in range(na): A=k*(na+1)+i; I+=[(A,A+1,A+na+2),(A,A+na+2,A+na+1)]
    P=V.reshape(-1,3); NN=N.reshape(-1,3); I=np.array(I); g=np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]); I=I[:,::-1] if np.sum(g*NN[I[:,0]])<0 else I; O.put(P,NN,uv,I.tolist(),W,name,pair)
HEAD=lambda x,y,z:{'Head':1.}; SHO=lambda x,y,z:{'spine_03':.22,'half_l':.78}
def unlit(a):   # black cloth without the orange light painted along its edge
    f=a.astype(int); o=((f[...,2]-f[...,0]>26)&(f[...,2]>f[...,1]*1.18)).astype(np.uint8); o=cv2.GaussianBlur(cv2.dilate(o,np.ones((9,9),np.uint8)).astype(np.float32),(0,0),2)[...,None]; return (a*(1-o)+np.array([58,52,62])*o).astype(np.uint8)
def nospikes(a,fur):   # the shoulder without its spikes and their rings: bone and brass painted out
    f=a.astype(int); b=((f[...,2]>105)&(f[...,1]>f[...,2]*.52)&(f[...,2]-f[...,0]>34)).astype(np.uint8); b=cv2.morphologyEx(b,cv2.MORPH_OPEN,np.ones((5,5),np.uint8)); n,l,st,_=cv2.connectedComponentsWithStats(b); b=np.isin(l,[k for k in range(1,n) if st[k,4]>900]).astype(np.uint8); b=cv2.dilate(cv2.morphologyEx(b,cv2.MORPH_CLOSE,np.ones((21,21),np.uint8)),np.ones((13,13),np.uint8))
    m,_=cutout(a); k=(m&(1-b)).astype(np.uint8); k=cv2.morphologyEx(k,cv2.MORPH_OPEN,np.ones((25,25),np.uint8)); n,l,st,_=cv2.connectedComponentsWithStats(k); k=(l==1+np.argmax(st[1:,4])).astype(np.uint8); h,_=cv2.findContours(k,cv2.RETR_EXTERNAL,cv2.CHAIN_APPROX_NONE); hull=np.zeros_like(k); cv2.fillPoly(hull,[cv2.convexHull(h[0])],1); y=np.where(k.any(1))[0]; hull[int(y[0]+(y[-1]-y[0])*.55):]=0; full=((k|hull)&m).astype(np.uint8); full=cv2.morphologyEx(full,cv2.MORPH_OPEN,np.ones((25,25),np.uint8)); g=fill(a,cv2.erode(k,np.ones((29,29),np.uint8))); pt=cv2.resize(fur[330:700,300:724],(1024,900)); pt=np.vstack([pt,pt])[:1024]; mx=cv2.GaussianBlur(k.astype(np.float32),(0,0),4)[...,None]; g=np.where(k[...,None]>0,a*mx+pt*(1-mx),pt); bg=np.median(a[2:14,2:-2].reshape(-1,3),0); return np.where(full[...,None]>0,np.maximum(g,0),bg).astype(np.uint8)
def spikes(O,p,fur,C):
    a=load9(p,'front'); t=lambda P:[((x-506)*2.048,(y-2)*2.048) for x,y in P]; c2=t([(819,316),(821,270),(826,210),(824,150),(811,100),(794,54)]); w2=[v*2.048 for v in (59,50,43,34,20,2)]
    c=np.array([by(.262,.270),by(1.585,1.592),-.004]); r=np.array([by(.098,.116),by(.098,.104),by(.100,.112)])
    n9=[i for i,u in enumerate(O.U) if u[0]=='shoulder']; Vs=np.array(O.P)[n9]; Vs=Vs[Vs[:,0]>0]; Vs=Vs+[0,L,0] if Vs[:,1].max()<1.66 else Vs; q9=Vs-c; l9=np.linalg.norm(q9,axis=1); q9=q9/l9[:,None]; reach=lambda d:(lambda w:float(np.sum(w*l9)/np.sum(w)))(np.exp(-((1-q9@(d/np.linalg.norm(d)))/.006)))
    for an,az,ln,ra in ((4,.10,.205,.0300),(34,.42,.180,.0270),(60,.10,.150,.0235),(84,.45,.120,.0190),(38,-.75,.150,.0225)):   # how far over from straight up, how far to the front, how long, how thick
        A=np.radians(an); d=np.array([np.sin(A)*np.cos(az)+.0,np.cos(A),np.sin(az)*max(.45,np.sin(A))]); d/=np.linalg.norm(d); b=c+d*(reach(d)-.010); e=d*.45+np.array([.10,.95,0]); e/=np.linalg.norm(e); o=np.array([.30*np.cos(az),-.10,.30*np.sin(az)]); P=[b,b+d*ln*.26,b+d*ln*.46+o*ln*.16,b+d*ln*.56+e*ln*.26+o*ln*.16,b+d*ln*.58+e*ln*.52]; sweep(O,'spike',a,c2,w2,P,[ra*1.12,ra*.95,ra*.78,ra*.45,.0008],SHO,True,na=10,ns=14)
    # fur: tufts lying outward and down all over the top of it
    a=load9(fur,'back'); m,_=cutout(a); q=np.where(m.any(0))[0]; w=np.where(m.any(1))[0]; f=fill(a,cv2.erode(m,np.ones((61,61),np.uint8))); O.ch['fur']=cv2.resize(f[w[0]:w[-1],q[0]:q[-1]],(300,240),interpolation=cv2.INTER_AREA); B.BUMP['fur']=np.dstack([np.full((240,300),.5),np.zeros((240,300)),np.ones((240,300))]); rng=np.random.RandomState(5)
    for ring,(el,cnt,ln) in enumerate(((10,8,.054),(26,17,.060),(42,23,.066),(58,27,.068),(74,28,.070),(90,28,.064))):
        for i in range(cnt):
            A=np.radians(el+rng.uniform(-5,5)); az=(i+rng.uniform(-.3,.3)+ring*.5)/cnt*2*np.pi; d=np.array([np.sin(A)*np.cos(az),np.cos(A),np.sin(A)*np.sin(az)]); dn=np.array([np.cos(A)*np.cos(az),-np.sin(A),np.cos(A)*np.sin(az)]); l=ln*rng.uniform(.8,1.2); b=c+d*(reach(d)+.001); tw=np.cross(d,dn)*rng.uniform(-.3,.3); g=dn+tw; ns=4; tt=np.linspace(0,1,ns); K=b+np.outer(tt*l,g)+np.outer(.018*np.sin(tt*2.6)*rng.uniform(.7,1.3)-.010*tt*0,d); X=np.cross(d,g); X/=np.linalg.norm(X); wd=.0098*rng.uniform(.8,1.3)*np.array([.7,1.,.72,.02]); V=[];N=[];uv=[];I=[]; u0,v0=rng.uniform(.18,.82),rng.uniform(.12,.40)
            for k in range(ns):
                for h,(x,y) in enumerate(((-1,0),(-.5,.55),(.5,.55),(1,0))): V.append(K[k]+X*x*wd[k]+d*y*wd[k]*.9); n=X*x*.6+d; N.append(n/np.linalg.norm(n)); uv.append((u0+x*.045,v0+tt[k]*.42))
            for k in range(ns-1):
                for h in range(3): z=k*4+h; I+=[(z,z+1,z+5),(z,z+5,z+4)]
            V=np.array(V);N=np.array(N);J=np.array(I); G=np.cross(V[J[:,1]]-V[J[:,0]],V[J[:,2]]-V[J[:,0]]); J=J[:,::-1] if np.sum(G*N[J[:,0]])<0 else J; O.put(V,N,uv,J.tolist(),SHO,'fur',True)
def wing(O,p):   # one torn wing of hide behind his right shoulder. It trails and stirs (sway)
    a=load9(p,'front'); m,_=cutout(a); r=np.where(m.any(1))[0]; k=(r[-1]-r[0])/1.215; v=type('V',(),{})(); v.f=fill(a,m).astype(np.float32); v.s=1/k; v.cx=(1712-1516)*2.048; v.fy=r[0]+k*2.035; n0=O.n
    def pp(X,Y,t,s): x=X+.03; far=np.clip(x/.35,0,1); dn=np.clip((1.93-Y)/1.1,0,1); return np.c_[-(.235+x*.94),Y,-.205-.10*far-.055*np.sin(np.clip(x/.33,-.3,1)*np.pi)*dn-.035*dn+t],np.tile([0,0,s*1.],(len(X),1))
    relief(O,O.ch,'wing',v,m,pp,lambda x,y,z:{'spine_03':1.},step=13,thick=.0085,maxw=900); V=np.array(O.P[n0:]); q=lambda y:y.max()-y; d=q(V[:,1]); O.sw=getattr(O,'sw',[])+[(n0,np.clip((d-.10)/1.0,0,1)*.85)]
def skull(O,S,C):   # a beast's skull for a helm: the mouth stands open, the eyes lie deep, horns from the sockets and a crest of bone
    p=S('10'); top,bot=1.985,1.632; f,s,b=place(load9(p,'front'),0,top,bot),place(load9(p,'side'),0,top,bot,flip=-1),place(load9(p,'back'),0,top,bot+.012,flip=-1); zc=np.mean(s.span(1.88)); s.A[0]=[s.A[0,0],0,s.A[0,2]+s.A[0,0]*zc]; ts=np.r_[top-.0008,top-.003,top-.008,np.arange(bot+.002,top-.013,.0066)[::-1]]
    w9=np.median([(lambda r:(r[1]-r[0])/2)(f.span(t)) for t in np.arange(1.80,1.90,.01)]); wm=.112; f.A[0,0]*=w9/wm; f.k=np.hypot(*f.A[:,1]); b.A[0,0]*=w9/wm
    def sp(ts,R):
        out=[]; eq=1.895; m=s.span(eq)
        for t in ts: k=np.sqrt(max(0,1-((t-eq)/(top-eq))**2)) if t>eq else 1; a=s.span(max(t,1.66)) or m; w=wm*(k**.8 if t>eq else np.interp(t,[1.63,1.70,1.78,1.85,eq],[.66,.76,.90,1,1])); out.append([-w,w,max(a[0],m[0])*(k if t>eq else 1),min(a[1],m[1]*1.15) if t<=eq else max(m[1]*k,.002)])
        return np.array(out)
    g=f.a.astype(int); y,x=np.mgrid[0:1024,0:1024]; lum=g.max(2); red=((g[...,2]>g[...,1]*1.75)|(lum<60))&(f.m>0)&(y>560)&(np.abs(x-512)<215)&(y<900); eye=((lum<110)|((g[...,2]>g[...,1]*1.9)))&(y>300)&(y<450)&(np.abs(x-512)<190)&(np.abs(x-512)>45); nose=(lum<70)&(y>440)&(y<560)&(np.abs(x-512)<60); D=cv2.GaussianBlur((red*.052+eye*.024+nose*.016).astype(np.float32),(0,0),9)
    def warp(V): h=f.grab(D,V[...,0],V[...,1]); fr=np.clip((V[...,2]-zc*0-.01)/.03,0,1); V=V.copy(); V[...,2]-=h*fr; return V
    tube(O,'helm',ts,f,s,b,HEAD,na=78,ex=2.3,spans=sp,cap=True,deep=.004,th=.006,seam=58,ppm=820,sig=.8,cz=zc,even=.1,inset=.96,face=.10,warp=warp)
    a=load9(S('16'),'front'); t=[((x-1516)*2.048,(y-2)*2.048) for x,y in ((1582,84),(1660,110),(1755,118),(1795,185),(1803,285),(1812,365),(1850,418),(1910,425),(1955,388),(1985,328))]; sweep(O,'horn',a,t,[q*2.048 for q in (62,62,60,58,58,55,50,38,22,2)],[(.088,1.930,zc+.012),(.118,1.944,zc-.008),(.152,1.938,zc-.040),(.174,1.900,zc-.066),(.176,1.848,zc-.080),(.180,1.806,zc-.088),(.204,1.784,zc-.098),(.230,1.796,zc-.114),(.244,1.832,zc-.136)],[.034,.0365,.037,.0355,.034,.031,.026,.016,.0008],HEAD,True,na=14,ns=34)
    a=load9(S('11'),'side'); m,_=cutout(a); r=np.where(m.any(1))[0]; q=np.where(m.any(0))[0]; k=(r[-1]-r[0])/.225; v=type('V',(),{})(); v.f=fill(a,m).astype(np.float32); v.s=1/k; v.cx=float(np.where(m[r[-1]-6])[0].mean()); v.fy=float(r[-1]); an=np.radians(13)
    relief(O,O.ch,'crest',v,m,lambda X,Y,t,s:(np.c_[np.sign(s)*np.abs(t)*1.25,1.893+Y*np.cos(an)+X*np.sin(an)*1.,zc+.088+X*np.cos(an)-Y*np.sin(an)],np.tile([s*1.,0,0],(len(X),1))),HEAD,step=15,thick=.026,maxw=420)
def hooded(O,S,C):   # an empty hood with the mask set back in it, and a short cape over his shoulders
    p=S('10'); top,bot=C.get('hood',(2.052,1.632)); a=load9(p,'front'); f,s,b=place(a,0,top,bot),place(load9(p,'side'),0,top,bot,flip=-1),place(load9(p,'back'),0,top,bot,flip=-1); e=s.span(1.95)[1]; s.A[0,2]+=s.A[0,0]*(e-.140)
    hole=np.zeros((1024,1024),np.uint8); cv2.fillPoly(hole,[np.array(C['holepoly']).round().astype(np.int32) if C.get('holepoly') else (np.array([(336,208),(403,197),(434,216),(454,256),(466,320),(488,380),(506,425),(478,452),(430,476),(337,498),(245,476),(202,452),(169,428),(190,375),(210,310),(218,256),(242,217),(272,197)])-[2,2])*np.array(1.5515)][0].round().astype(np.int32)[None],1); f=Pic(a,f.m,hole,f.A)
    hW=lambda x,y,z:(lambda k:{'Head':k+1e-5,'spine_03':1-k+1e-5})(sm((y-1.655)/.13)); tube(O,'hood',np.r_[top-.001,top-.004,top-.010,np.arange(bot+.002,top-.016,.0125)[::-1]],f,s,b,hW,na=54,ex=2.15,cap=True,deep=.003,th=.009,seam=C.get('hoodseam',60),spans=C.get('hoodlim'),ppm=640,sig=1.3,even=.1,face=.105,inset=.97,nosidecut=True,mincut=-.005)
    p=S('11'); top,bot,out9=C.get('mask',(1.987,1.759,.112)); f,s,b=place(load9(p,'front'),0,top,bot),place(load9(p,'side'),0,top,bot,flip=-1),place(load9(p,'back'),0,top,bot,flip=-1); e=s.span(1.87)[1]; s.A[0,2]+=s.A[0,0]*(e-out9) if 'mask' not in C else s.A[0,0]*(np.where(s.m.any(0))[0][0]*0+(lambda c:(c-s.A[0,2])/s.A[0,0])(np.where(s.m.any(0))[0][0])-out9)
    g=f.a.astype(int); eye=(((g[...,0]-g[...,2]>70)|(g.max(2)<60))&(f.m>0)).astype(np.uint8); eye=cv2.morphologyEx(eye,cv2.MORPH_CLOSE,np.ones((31,31),np.uint8)); n,l,st,_=cv2.connectedComponentsWithStats(eye); eye=np.isin(l,[k for k in range(1,n) if st[k,4]>12000]); D=cv2.GaussianBlur(cv2.distanceTransform(eye.astype(np.uint8),cv2.DIST_L2,5),(0,0),4)
    if C.get('mask'): D=D*0
    def warp(V): V=V.copy(); h=f.grab(D.astype(np.float32),V[...,0],V[...,1])/110; V[...,2]+=np.where(V[...,2]>.03,.014*np.sqrt(np.clip(h,0,1)),0); return V
    tube(O,'mask',np.r_[top-.001,top-.004,np.arange(bot+.001,top-.009,.0072)[::-1]],f,s,b,HEAD,na=58,ex=2.2,cap=True,deep=.003,th=.004,seam=84,ppm=1000,sig=.9,even=.1,face=.075,inset=.97,warp=warp)
    if C.get('nocapelet'): return
    p=S('16'); ch=lambda v,g,t1,t0,w:(lambda a:(lambda m:(lambda r,c:Pic(a,m,0*m,[[g*(c[-1]-c[0])/w,0,(c[0]+c[-1])/2],[0,-(r[-1]-r[0])/(t1-t0),r[0]+(r[-1]-r[0])/(t1-t0)*t1]]))(np.where(m.any(1))[0],np.where(m.any(0))[0]))(cutout(a)[0]))((lambda q:q if C.get('lit') else unlit(q))(load9(p,v))); w=by(.62,.68); mt=C.get('mantle',(1.552,1.480)); f,b=ch('front',1,1.706,mt[0],w),ch('back',-1,1.706,mt[1],w)
    q=lambda ts,A,Z:np.interp(ts,A[::-1],Z[::-1]); H=[1.706,1.690,1.672,1.655,1.635,1.612,1.590,1.560,1.45]
    def sp(ts,R): x=q(ts,H,by(np.array([.100,.112,.152,.215,.272,.306,.318,.322,.322]),np.array([.108,.122,.168,.238,.298,.335,.347,.350,.350]))); zf=q(ts,H,by(np.array([.092,.100,.112,.126,.140,.152,.160,.166,.172]),np.array([.102,.112,.126,.142,.160,.176,.186,.194,.204]))); zb=q(ts,H,by(np.array([.105,.118,.140,.162,.182,.200,.212,.224,.240]),np.array([.115,.130,.156,.182,.206,.226,.240,.252,.268]))); return np.c_[-x,x,-zb,zf]
    cW=lambda x,y,z:(lambda k:{'spine_03':1-k+1e-5,'half_l':k*float(x>0)+1e-6,'half_r':k*float(x<0)+1e-6})(sm((abs(x)-.14)/.14)*.62)
    tube(O,'capelet',np.r_[1.705,np.arange(min(1.456,mt[1]-.02),1.700,.0110)[::-1]],f,None,b,cW,na=56,ex=2.35,spans=sp,deep=.003,th=.007,ppm=950,sig=1.,even=.1,inset=.93)
def mantle(O,p,top,fb,bb,w,name='mantle',legs=0,zk=1.,gap=None):   # leaves or fur lying over his shoulders. legs: what hangs down before him, below his arms (a pelt's forelegs)
    ch=lambda v,g,t0:(lambda a:(lambda m:(lambda r,c:Pic(a,m,0*m,[[g*(c[-1]-c[0])/w,0,(c[0]+c[-1])/2],[0,-(r[-1]-r[0])/(top-t0),r[0]+(r[-1]-r[0])/(top-t0)*top]]))(np.where(m.any(1))[0],np.where(m.any(0))[0]))(cutout(a,.13)[0]*(1-cutout(a,.13)[1])))(load9(p,v)); f,b=ch('front',1,fb),ch('back',-1,bb); f=opening(f,gap) if gap else f; H=[1.72,1.70,1.68,1.655,1.635,1.612,1.590,1.560,1.50,1.42,1.30,1.10]; q=lambda ts,Z:np.interp(ts,H[::-1],Z[::-1])
    def sp(ts,R): x=q(ts,by(np.array([.100,.108,.140,.215,.272,.306,.318,.326,.330,.300,.255,.235]),np.array([.112,.122,.160,.240,.300,.337,.352,.362,.366,.330,.280,.262]))); zf=q(ts,by(np.array([.060,.062,.066,.080,.104,.155,.163,.170,.178,.176,.166,.158]),np.array([.066,.068,.074,.090,.118,.180,.190,.200,.212,.212,.200,.188])))*zk; zb=q(ts,by(np.array([.105,.118,.140,.162,.182,.200,.212,.224,.240,.245,.245,.24]),np.array([.115,.130,.156,.182,.206,.226,.240,.252,.268,.275,.275,.27]))); return np.c_[-x,x,-zb,zf]
    cW=lambda x,y,z:(lambda k:{'spine_03':1-k+1e-5,'half_l':k*float(x>0)+1e-6,'half_r':k*float(x<0)+1e-6})(sm((abs(x)-.16)/.14)*.55*sm((y-1.42)/.10)); tube(O,name,np.r_[top-.001,np.arange(min(fb,bb)-.004,top-.006,.019 if legs else .0115)[::-1]],f,None,b,cW,na=48 if legs else 60,ex=2.3,spans=sp,deep=.004,th=.008,ppm=760,sig=1.,even=.1,inset=.95,unroll=.5); B.BUMP[name][...,1]*=.15
def mouth(a,most=.13,dark=.42):   # a greave is painted with its open lower end showing the dark inside: taken out, so the boot shows there instead
    m,_=cutout(a); bg=np.median(a[2:12].reshape(-1,3),0); r=np.where(m.sum(1)>3)[0]; v=cv2.GaussianBlur(a.max(2).astype(np.float32)/255,(0,0),2.5); a=a.copy(); H=r[-1]-r[0]
    for x in np.where(m.sum(0)>3)[0]:
        q=np.where(m[:,x])[0]; y=q[-1]; y0=y; miss=0
        if y0<r[-1]-most*H*1.6: continue
        # up past its near rim (if any), then as far as it's dark
        up=y
        while up>y0-most*H and v[up,x]<dark: up-=1
        if y0-up>.012*H: a[up+3:y0+2,x]=bg
    return a
def strapless(r):   # buckles standing off behind don't count as the plate's depth
    def g(ts,R): m=np.median(R[:,2]); R[:,2]=np.maximum(R[:,2],gaussian_filter1d(np.minimum.accumulate(R[:,2]*0+np.percentile(R[:,2],70)),1)-r); return R
    return g
def sheet(O,name,f,rad,span,W,z0=0,th=.006,ppm=700,bend=.20,grid=(34,24),rot=0.,flat=1.):   # flat: how much shallower than round, front to back   # a flat picture bent round him: across it is round his side
    r=np.where(f.m.any(1))[0]; c=np.where(f.m.any(0))[0]; a0=(r[0]-f.A[1,2])/f.A[1,1]; a1=(r[-1]-f.A[1,2])/f.A[1,1]; hw=(c[-1]-c[0])/2/f.k; nv,nu=grid; T,Hh=np.meshgrid(np.linspace(a0,a1,nv),np.linspace(-hw,hw,nu),indexing='ij'); cw,ch=int(2*hw*ppm),int((a0-a1)*ppm); t9,h9=np.meshgrid(np.linspace(a0,a1,ch),np.linspace(-hw,hw,cw),indexing='ij'); paint,H,B.BUMP[name]=B.shape(f.get(h9,t9).clip(0,255).astype(np.uint8),ppm,.003,ring=False); O.ch[name]=paint; ds=cv2.GaussianBlur(f.dist(h9,t9).astype(np.float32),(0,0),1.2); u9,v9=np.meshgrid(np.linspace(0,cw-1,nu).astype(np.float32),np.linspace(0,ch-1,nv).astype(np.float32)); S=cv2.remap(ds,u9,v9,cv2.INTER_LINEAR); H=cv2.remap(cv2.GaussianBlur(H.astype(np.float32),(0,0),3),u9,v9,cv2.INTER_LINEAR)
    R9=rad(Hh,T); ang=Hh/bend+rot; V=np.dstack([(R9-bend)*np.cos(rot)+bend*np.cos(ang),T,z0+(R9-bend)*np.sin(rot)+bend*np.sin(ang)]); N=np.dstack([np.cos(ang),0*T+.10,np.sin(ang)]); N/=np.linalg.norm(N,axis=2,keepdims=True); V=V+N*H[...,None]; V[...,2]=z0+(V[...,2]-z0)*flat; N=N/[1,1,flat]; N/=np.linalg.norm(N,axis=2,keepdims=True); I=[]
    for j in range(nv-1):
        for i in range(nu-1): a=j*nu+i; I+=[(a,a+1,a+nu+1),(a,a+nu+1,a+nu)]
    P=V.reshape(-1,3); I=np.array(I); g=np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]); I=I[:,::-1] if np.sum(g*N.reshape(-1,3)[I[:,0]])<0 else I; uv=[(i/(nu-1),j/(nv-1)) for j in range(nv) for i in range(nu)]; r=clip(P,N.reshape(-1,3),uv,S.ravel(),I.tolist(),[(j,i) for j in range(nv) for i in range(nu)]); finish(O,name,*r[:4],r[4],W,True,th)
def cowl(O,p):   # the draped cloth about his neck, with the hood lying down his back: a thick roll, then folds falling to a point on his chest
    a=load9(p,'flat'); m,_=cutout(a); r=np.where(m.any(1))[0]; Hh=r[-1]-r[0]; f=fill(a,cv2.erode(m,np.ones((9,9),np.uint8))); c=np.where(m.any(0))[0]; cx=(c[0]+c[-1])/2; na,nv=56,22
    th=np.arange(na+1)/na*2*np.pi-np.pi; t=np.linspace(0,1,nv); F=np.clip(np.cos(th),0,1); K=np.clip(-np.cos(th),0,1); Sx=np.abs(np.sin(th)); V=np.zeros((nv,na+1,3)); bk=np.exp(-((np.abs(th)-np.pi)/.62)**2)
    roll=1.704-.052*F**1.5+.006*K; hem=1.640-.105*np.exp(-(th/.62)**2)-.045*F*(1-np.exp(-(th/.62)**2))-.150*bk
    for j,v in enumerate(t):
        if v<.30: q=v/.30; an=q*np.pi*1.0; y=roll+.020*np.sin(an)-.012*(1-q)*1.4; k=.030*(1-np.cos(an))/1.; rx=.094+k; rf=.098+k; rb=.098+k
        else:
            q=(v-.30)/.70; y=roll+(hem-roll)*q; rx=np.interp(y,[1.50,1.58,1.62,1.66,1.70],by(np.array([.200,.185,.168,.158,.152]),np.array([.215,.200,.182,.165,.155]))); rf=np.maximum(.156,np.interp(y,[1.50,1.56,1.62,1.68],by(np.array([.166,.158,.150,.146]),np.array([.196,.186,.168,.156])))); rb=np.maximum(.156,np.interp(y,[1.45,1.50,1.58,1.66,1.70],by(np.array([.262,.250,.220,.176,.158]),np.array([.290,.276,.246,.190,.165]))))+.050*bk*np.sin(np.pi*min(1,q*1.02))**.8-.034*bk*np.clip((q-.6)/.4,0,1)
        z=np.where(np.cos(th)>0,np.cos(th)*rf,np.cos(th)*rb); fold=(.0085*np.sin(v*17+2.2*np.cos(th))+.005*np.sin(v*29-3*np.cos(th)+1.7*np.sin(th*2)))*np.clip((v-.2)/.25,0,1); d=np.sqrt((np.sin(th)*rx)**2+z**2)+1e-6; V[j]=np.c_[np.sin(th)*rx*(1+fold/d),y+fold*.35,z*(1+fold/d)+.004]
    U=np.zeros((nv,na+1,2)); tr=np.where(np.abs(th)<np.pi/2,th/(np.pi/2),np.sign(th)*(np.pi-np.abs(th))/(np.pi/2)); cw,ch=640,220; T,X=np.meshgrid(np.linspace(0,1,ch),np.linspace(-1,1,cw),indexing='ij'); row=r[0]+(.012+.155*T)*Hh; hw=np.interp(row[:,0],np.arange(1024),gaussian_filter1d(np.array([(lambda q:(q[-1]-q[0])/2 if len(q) else 40.)(np.where(m[y])[0]) for y in range(1024)]),5))
    O.ch['cowl'],Hm,B.BUMP['cowl']=B.shape(cv2.remap(f.astype(np.float32),(cx+X*hw[:,None]*.86).astype(np.float32),row.astype(np.float32),cv2.INTER_LINEAR).clip(0,255).astype(np.uint8),620,.0,ring=False); B.BUMP['cowl'][...,1]=0
    e=np.clip((t-.955)/.045,0,1)[:,None]; du=np.gradient(V,axis=1); du[:,0]=du[:,-1]=V[:,1]-V[:,-2]; N=np.cross(np.gradient(V,axis=0),du); N/=np.linalg.norm(N,axis=2,keepdims=True)+1e-9; o=V-np.array([0,0,0])*1; N*=np.sign(np.sum(N[nv//2]*(V[nv//2]*[1,0,1]))); I=[]; q=na+1
    for j in range(nv-1):
        for i in range(na): A=j*q+i; I+=[(A,A+1,A+q+1),(A,A+q+1,A+q)]
    P=V.reshape(-1,3); I=np.array(I); g=np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]); I=I[:,::-1] if np.sum(g*N.reshape(-1,3)[I[:,0]])<0 else I; uv=[((tr[i]+1)/2,t[j]) for j in range(nv) for i in range(q)]
    edge=[((nv-1)*q+i,(nv-1)*q+i+1) for i in range(na)]; finish(O,'cowl',P,N.reshape(-1,3),uv,I.tolist(),edge,lambda x,y,z:(lambda k:{'spine_03':1-k,'Head':k+1e-5})(.45*np.clip((.150-np.hypot(x,z))/.05,0,1)),False,.007)
def gorget(O,p,top,wide,deep9=1.,wide9=1.):   # a plate collar: a high neck, and lames spreading over his shoulders and down to a point
    q=[load9(p,v) for v in ('front','side','back')]; c=np.where(cutout(q[0])[0].any(0))[0]; sc=wide/(c[-1]-c[0]); f,s,b=[place(a,0,top,0,flip=g,scale=sc) for a,g in zip(q,(1,-1,-1))]; r=np.where(f.m.any(1))[0]; h=(r[-1]-r[0])*sc
    W=lambda x,y,z:(lambda k:{'spine_03':1-k+1e-5,'half_l':k*float(x>0)+1e-6,'half_r':k*float(x<0)+1e-6})(sm((abs(x)-.14)/.14)*.40); tube(O,'gorget',np.arange(top-h+.003,top-.004,.0100)[::-1],f,s,b,W,na=64,ex=2.2,deep=.005,th=.007,seam=62,ppm=820,sig=1.,even=.1,inset=.95,cz=.008,dep=deep9,wid=wide9)
def gauntlet(O,p):   # plated fingers: every finger and thumb a run of lames painted from the artist's own, bending where his fingers do, and a plate over the back of his hand
    a=load9(p,'front'); a=np.ascontiguousarray(a); m,_=cutout(a); f=fill(a,cv2.erode(m,np.ones((5,5),np.uint8))); Y0=L
    def chart(n,x0,x1,y0,y1): q=np.rot90(f[y0:y1,x0:x1],-1); q=cv2.resize(np.ascontiguousarray(q),None,fx=1.4,fy=1.4,interpolation=cv2.INTER_CUBIC); O.ch[n],H,B.BUMP[n]=B.shape(q.clip(0,255).astype(np.uint8),900,.002,ring=False)
    g9=CFG[O.key].get('gaunt9',((716,978,492,549),(528,722,372,646))); chart('finger',*g9[0]); chart('handback',*g9[1])
    def run(P,Q,wx,wz,W,side,cut=0.,na=12):   # from P to Q; wx how deep, wz how wide; side: which way its back faces
        P,Q,side=[np.array(v,float) for v in (P,Q,side)]; d=Q-P; ln=np.linalg.norm(d); d/=ln; s=side-d*side.dot(d); s/=np.linalg.norm(s); z=np.cross(d,s)
        T=[(0,1.02),(.20,1.13),(.215,.99),(.42,1.05),(.44,1.18),(.50,1.18),(.515,.97),(.70,1.02),(.72,1.14),(.77,1.13),(.785,.98),(.86,.86),(.94,.50),(1.,.05)]; an=np.arange(na+1)/na*2*np.pi-np.pi; V=[];N=[];uv=[]
        for i,(t,k) in enumerate(T):
            for x in an: V.append(P+d*t*ln+s*np.cos(x)*wx*k+z*np.sin(x)*wz*k); n=s*np.cos(x)/wx+z*np.sin(x)/wz; n/=np.linalg.norm(n); n=n+d*(.9 if t>.80 else 0); N.append(n/np.linalg.norm(n)); uv.append((.5+.46*np.sin(x)*(1 if abs(x)<np.pi/2 else .9),.02+.96*t))
        q=na+1; I=[c for j in range(len(T)-1) for i in range(na) for c in ((j*q+i,j*q+i+1,j*q+q+i+1),(j*q+i,j*q+q+i+1,j*q+q+i))]; V=np.array(V);N=np.array(N);I=np.array(I); g=np.cross(V[I[:,1]]-V[I[:,0]],V[I[:,2]]-V[I[:,0]]); I=I[:,::-1] if np.sum(g*N[I[:,0]])<0 else I; O.put(V,N,uv,I.tolist(),W,'finger',True)
    fW=lambda x,y,z:(lambda k:{'fing_l':1-k+1e-5,'tip_l':k+1e-5})(sm((.752+Y0-y)/.012))
    for z0,z1,w,tip in ((-.004,-.006,.0112,.697),(.0190,.0190,.0128,.669),(.0435,.0435,.0126,.662),(.0675,.0675,.0126,.671)): run((.2615,.793+Y0,z0),(.2590,tip+Y0,z1),.0185,w,fW,(1,0,0))
    run((.246,.838+Y0,.064),(.193,.735+Y0,.106),.0165,.0135,lambda x,y,z:{'thumb_l':1.},(.55,.05,.84))
    # the back of his hand, from the wrist to the knuckles, folded over either edge of it
    nv,nu=9,11; tt,hh=np.meshgrid(np.linspace(0,1,nv),np.linspace(-1,1,nu),indexing='ij'); cz=.026+.006*tt; wz=np.interp(tt,[0,.5,1],[.043,.049,.055]); wx=np.interp(tt,[0,.6,1],[.036,.032,.027]); th=hh*1.72; V=np.dstack([.2595+wx*np.cos(th)*1.0,Y0+.925-.140*tt-.012*np.cos(hh*1.5)*tt,cz+wz*np.sin(th)]); N=np.dstack([np.cos(th)/wx,0*th+3,np.sin(th)/wz]); N/=np.linalg.norm(N,axis=2,keepdims=True); I=np.array([c for j in range(nv-1) for i in range(nu-1) for c in ((j*nu+i,j*nu+i+1,j*nu+nu+i+1),(j*nu+i,j*nu+nu+i+1,j*nu+nu+i))]); Q=V.reshape(-1,3); M=N.reshape(-1,3); g=np.cross(Q[I[:,1]]-Q[I[:,0]],Q[I[:,2]]-Q[I[:,0]]); I=I[:,::-1] if np.sum(g*M[I[:,0]])<0 else I
    O.put(Q,M,[(.5-.48*h,.02+.96*t) for t,h in zip(tt.ravel(),hh.ravel())],I.tolist(),lambda x,y,z:{'hand_l':1.},'handback',True)
LEG9=False; SHAFT=9
def boot(O,p):
    o=load9(p,'outside'); m,ins=cutout(o,.16*BD); r=np.where(m.any(1))[0]; c=np.where(m.any(0))[0]; toe,heel=.250,-.100; k=(c[-1]-c[0])/(toe-heel); side=Pic(o,m,ins,[[-k,0,c[0]+k*toe],[0,-k,r[-1]]]); topy=(r[-1]-r[0])/k; f=place(load9(p,'front'),.13*BD,topy*.985,.0); t=load9(p,'top'); tm,ti=cutout(t,.16*BD); r2=np.where(tm.any(1))[0]; c2=np.where(tm.any(0))[0]; k2=(r2[-1]-r2[0])/(toe-heel); tp=Pic(t,tm,ti,[[k2,0,(c2[0]+c2[-1])/2],[0,k2,r2[0]-k2*heel]])   # t here is how far forward
    # the shoe itself: rings from heel to toe
    zs=np.r_[heel+.001,heel+.006,np.linspace(heel+.018,toe-.012,32),toe-.003]; hs=[]; ws=[]
    for z in zs:
        col=side.grab(side.m*255,np.full((1,400),z),np.linspace(0,.30,400)[None])[0]>127; i=np.where(col)[0]; hs.append(i[-1]/399*.30 if len(i) else .02); q=np.linspace(-.1,.1,400); row=tp.grab(tp.m*255,q[None],np.full((1,400),z))[0]>127; i=np.where(row)[0]; ws.append((q[i[-1]]-q[i[0]])/2 if len(i) else .02)
    shaft=.108; hs=np.minimum(np.array(hs),np.interp(zs,[heel,-.03,.05,.09],[shaft,shaft+.01,shaft+.012,.3])); hs=gaussian_filter1d(hs,.8,mode='nearest'); ws=np.maximum(gaussian_filter1d(np.array(ws),1.0,mode='nearest'),.012); na=28; e=2/2.5; A=np.arange(na+1)/na*2*np.pi-np.pi; X=ws[:,None]*np.sign(np.sin(A))*np.abs(np.sin(A))**e; Y=np.where(np.cos(A)>0,.012+(hs[:,None]-.012)*np.abs(np.cos(A))**e,.012-.010*np.abs(np.cos(A))**e); Z=np.repeat(zs[:,None],na+1,1); V=np.dstack([X,Y,Z]); cw,ch=420,330; mp=lambda q:cv2.remap(q.astype(np.float32),*np.meshgrid(np.linspace(0,na,cw).astype(np.float32),np.linspace(0,len(zs)-1,ch).astype(np.float32)),cv2.INTER_LINEAR)
    x,y,z=mp(X),mp(Y),mp(Z); th=mp(np.tile(A,(len(zs),1))); up=np.clip((np.radians(BT)-np.abs(th))/.06+.5,0,1)*(np.clip((z+.080)/.02,0,1) if LEG9 else 1); col=tp.get(x*.96,np.clip(z,heel+.006,toe-.006))*up[...,None]+side.get(np.clip(z,heel+(.022 if LEG9 else .006),toe-.006),np.maximum(y,.006)*.97)*(1-up)[...,None]; paint,H,B.BUMP['boot']=B.shape(col.clip(0,255).astype(np.uint8),620,.003,even=.3); O.ch['boot']=paint
    du=np.gradient(V,axis=1); du[:,0]=du[:,-1]=V[:,1]-V[:,-2]; N=np.cross(np.gradient(V,axis=0),du); N/=np.linalg.norm(N,axis=2,keepdims=True)+1e-9; N*=np.sign(np.mean(np.sum(N*(V-V.mean(1,keepdims=True)),2))); u9,v9=np.meshgrid(np.linspace(0,cw-1,na+1).astype(np.float32),np.linspace(0,ch-1,len(zs)).astype(np.float32)); V=V+N*cv2.remap(cv2.GaussianBlur(H.astype(np.float32),(0,0),4),u9,v9,cv2.INTER_LINEAR)[...,None]; V[...,0]+=.107; I=[]; q=na+1; n=len(zs)
    for j in range(n-1):
        for i in range(na): a=j*q+i; I+=[(a,a+1,a+q+1),(a,a+q+1,a+q)]
    P=V.reshape(-1,3); I=np.array(I); g=np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]); I=I[:,::-1] if np.sum(g*N.reshape(-1,3)[I[:,0]])<0 else I; uv=[(i/na,j/(n-1)) for j in range(n) for i in range(q)]; VV=P.tolist(); NN=N.reshape(-1,3).tolist(); I=I.tolist()
    for end,d in ((0,-1),(n-1,1)):
        c=V[end,:-1].mean(0); kk=len(VV); VV.append(c.tolist()); NN.append([0,0,d]); uv.append((.5,0 if end==0 else 1))
        for i in range(na): a=end*q+i; s=np.cross(V[end,i]-c,V[end,i+1]-c)[2]*d; I.append([kk,a,a+1] if s>0 else [kk,a+1,a])
    O.put(VV,NN,uv,I,lambda x,y,z:{'foot_l':1.},'boot',True)
    # its shaft, open at the top
    zc=np.mean(side.span(topy*.80)); sh=lambda ts,R:R; tube(O,'shaft',np.arange(.090,min(topy-.002,SHAFT),.0095)[::-1],f,Pic(o,m*(np.arange(1024)[:,None]<r[-1]-k*.085),ins,side.A),f,lambda x,y,z:{'foot_l':.6,'calf_l':.4},na=30,cx=.107,cz=0,pair=True,deep=.003,hold=(.03,0),th=.005,seam=68 if LEG9 else 54,spans=lambda ts,R:np.c_[R[:,0],R[:,1],np.maximum(R[:,2],np.interp(ts,[.10,.15,.20],[-.105,-.072,-.066]) if LEG9 else -.12),np.minimum(R[:,3],np.interp(ts,[.09,.13,.26],[.075,.062,.075]))])
def crest(O,pl,c,zc,dome):   # a stiff crest: from the side as drawn, as thick at each height as it is from the front
    a=load9(pl,'side'); m,_=cutout(a); fm,_=cutout(load9(pl,'front')); r=np.where(m.any(1))[0]; q=np.where(m.any(0))[0]; k=(r[-1]-r[0])/c['H']; rf=np.where(fm.any(1))[0]; wf=[(lambda x:(x[-1]-x[0])/2/((rf[-1]-rf[0])/c['H']) if len(x) else 0)(np.where(fm[int(rf[0]+(rf[-1]-rf[0])*min(t,.999))])[0]) for t in np.linspace(0,1,40)]; v=type('V',(),{})(); v.f=fill(a,m).astype(np.float32); v.s=1/k; v.cx=q[0]+k*(c['z']+zc+.10-.10+0); v.fy=r[-1]+k*c['low']
    def pp(X,Y,t,s): w=np.interp((c['low']+c['H']-Y)/c['H'],np.linspace(0,1,40),wf); return np.c_[np.sign(s)*np.minimum(np.abs(t)*1.3,np.minimum(w*.85,c['full'])),Y,-X],np.tile([s*1.,0,0],(len(X),1))
    v.cx=q[0]+k*c['z']*1.; relief(O,O.ch,'plume',v,m,pp,lambda x,y,z:{'Head':1.},step=12,thick=c['full'],maxw=620); fan(O,pl,c['low'],c['H'],lambda Y:-.012+.10*(Y-c['low']))
def fan(O,pl,low,H,z):   # the same crest as it's drawn from the front, set across it
    a=load9(pl,'front'); m,_=cutout(a); q=np.where(m.any(0))[0]; r=np.where(m.any(1))[0]; k=(r[-1]-r[0])/H; v=type('V',(),{})(); v.f=fill(a,m).astype(np.float32); v.s=1/k; v.cx=(q[0]+q[-1])/2; v.fy=r[-1]+k*low
    relief(O,O.ch,'fan',v,m,lambda X,Y,t,s:(np.c_[X,Y,z(Y)+t],np.tile([0,0,s*1.],(len(X),1))),lambda x,y,z:{'Head':1.},step=14,thick=.020,maxw=420)
def halo(O,p,c):
    a=load9(p,'front'); m,_=cutout(a); q=np.where(m.any(0))[0]; r=np.where(m.any(1))[0]; k=((q[-1]-q[0])/2)/(c['R']*1.50); v=type('V',(),{})(); v.f=fill(a,m).astype(np.float32); v.s=1/k; v.cx=(q[0]+q[-1])/2; v.fy=(r[0]+r[-1])/2+k*c['y']
    relief(O,O.ch,'halo',v,m,lambda X,Y,t,s:(np.c_[X,Y,c['z']+t],np.tile([0,0,s*1.],(len(X),1))),lambda x,y,z:{'Head':1.},step=11,thick=.0075,maxw=560)
RL=lambda W:lambda x,y,z:{(b[:-2]+'_r' if b.endswith('_l') else b):a for b,a in W(-x,y,z).items()}
def plate(O,name,p,v,size,at,U=(1,0,0),V9=(0,1,0),anchor=(.5,1.),half=None,thick=.012,W=None,pair=False,step=15,maxw=420,bow=None,box=None,poly=None):   # one picture made solid and set anywhere: `size` its height, `anchor` the place in it (across, down) that goes to `at`; U and V9 the ways its right and its top point
    W=W or HEAD; a=load9(p,v); m,_=cutout(a)
    if half: m[:,:512] =0
    if box: x0,y0,x1,y1=[int(q*1024) for q in box]; k=np.zeros_like(m); k[y0:y1,x0:x1]=1; m=m*k
    if poly: m=m*cv2.fillPoly(np.zeros_like(m),[(np.array(poly)*1024).astype(np.int32)],1)
    r=np.where(m.any(1))[0]; c=np.where(m.any(0))[0]; k=(r[-1]-r[0])/size; w=type('V',(),{})(); w.f=fill(a,cv2.erode(m,np.ones((3,3),np.uint8))).astype(np.float32); w.s=1/k; w.cx=c[0]+anchor[0]*(c[-1]-c[0]); w.fy=r[0]+anchor[1]*(r[-1]-r[0]); U,V9,at=np.array(U,float),np.array(V9,float),np.array(at,float); N=np.cross(U,V9); N/=np.linalg.norm(N)
    for g in ((1,-1) if pair else (1,)):
        def pp(X,Y,t,s): P=at+X[:,None]*U+Y[:,None]*V9+(t+(bow(X,Y) if bow else 0))[:,None]*N; n=np.tile(N*s,(len(X),1)); return P*[g,1,1],n*[g,1,1]
        relief(O,O.ch,name,w,m,pp,W if g>0 else RL(W),step=step,thick=thick,maxw=maxw)
def wreath(O,name,p,y,rx,rz,cut=58,thick=.009):   # a band about his head: the front picture round his brow, the side picture from there to the back
    n=lambda q:q/(np.linalg.norm(q,axis=1,keepdims=True)+1e-9)
    for v,sg in (('front',0),('side',1),('side',-1)):
        a=load9(p,v); m,_=cutout(a); c=np.where(m.any(0))[0]; r=np.where(m.any(1))[0]; w=type('V',(),{})(); w.f=fill(a,m).astype(np.float32); x=np.arange(1024)
        if sg==0: k=(c[-1]-c[0])/2/(rx+.006); w.cx=(c[0]+c[-1])/2; m=m*(np.abs(x-w.cx)/k<rx*np.sin(np.radians(cut)))[None]
        else: k=(c[-1]-c[0])/(2*rz+.012); w.cx=(c[0]+c[-1])/2; m=m*((w.cx-x)/k<rz*np.cos(np.radians(cut-7)))[None]
        w.s=1/k; w.fy=(r[0]+r[-1])/2
        def pp(X,Y,t,s): th=np.arcsin(np.clip(X/rx,-1,1)) if sg==0 else sg*np.arccos(np.clip(-X/rz,-1,1)); N=n(np.c_[np.sin(th)/rx,0*th,np.cos(th)/rz]); return np.c_[np.sin(th)*rx,y+Y,O.zc+np.cos(th)*rz]+N*(t+.004)[:,None],N*s
        relief(O,O.ch,name+v[0],w,m.astype(np.uint8),pp,HEAD,step=15,thick=thick,maxw=420)
def beast(O,p,tops,eyes,sc=.0005,crown=2.085):   # a beast's head worn over the helm: its muzzle over his brow, its hide down round his neck
    a=load9(p,'front'); k=np.zeros((1024,1024),np.uint8); [cv2.ellipse(k,(int(x*1024),int(y*1024)),(58,48),0,0,360,1,-1) for x,y in eyes]; a=cv2.inpaint(a,k,9,cv2.INPAINT_TELEA)   # his eyes come from the side picture, one each side
    f,s,b=place(a,0,tops[0],0,scale=sc),place(load9(p,'side'),0,tops[1],0,flip=-1,scale=sc),place(load9(p,'back'),0,tops[2],0,flip=-1,scale=sc); c=np.where(s.m.any(0))[0]; s.A[0,2]=c[-1]-s.k*.182; ts=np.r_[crown-.0008,crown-.003,crown-.008,np.arange(1.668,crown-.014,.0105)[::-1]]; eq=1.965; hW=lambda x,y,z:(lambda k:{'Head':k+1e-5,'spine_03':1-k+1e-5})(sm((y-1.62)/.12))
    def sp(ts,R):
        out=[]
        for t in ts:
            k=np.sqrt(max(0,1-((t-eq)/(crown-eq))**2)) if t>eq else 1; q=s.span(min(t,crown-.03)) or (-.17,.06); w=.166*k**.75 if t>eq else np.interp(t,[1.66,1.80,eq],[.196,.186,.166]); fr=q[1]; fr=fr if t<eq+.03 else (lambda e:-.02+(e+.02)*np.sqrt(max(0,1-((t-eq-.03)/(crown-eq-.03))**2)))(s.span(eq+.03)[1]); fr=min(fr,(s.span(min(t+.004,crown-.006)) or (0,fr))[1]-.004) if t>eq else fr; out.append([-w,w,min(max(q[0],-.182)*(k if t>eq else 1),-.004),max(fr,.004)])
        return np.array(out)
    def warp(V): V=V.copy(); V[...,0]*=np.interp(V[...,2],[.06,.12,.18,.27],[1,.84,.64,.54]); return V
    tube(O,'beast',ts,f,s,b,hW,na=54,ex=2.2,spans=sp,cap=True,deep=.004,th=.008,seam=30,seamb=62,ppm=700,sig=1.,even=.1,inset=.93,warp=warp)
def tufts(O,p,rows,W,seed=3):   # fur standing off the hide, so its edge is ragged as it's drawn: rows of (height, half width, half depth behind, how many, how long, from what angle round)
    a=load9(p,'back'); m,_=cutout(a); c=a[cv2.erode(m,np.ones((61,61),np.uint8))>0].astype(float); c=c[np.argsort(c.sum(1))]; q=lambda t:c[int(len(c)*(t-.05)):int(len(c)*(t+.05))].mean(0); t9=np.linspace(0,1,150)[:,None]; g=np.stack([np.interp(t9,[0,.30,.75,1],[q(.10)[k],q(.40)[k],q(.72)[k],q(.90)[k]]) for k in range(3)],2); g=np.repeat(g,64,1); g*=1+.10*np.sin(np.linspace(0,5*np.pi,64))[None,:,None]*np.clip(1-t9*.6,0,1)[...,None]; ds=[g*k for k in (.86,.94,1.0,1.06)]; O.ch['tuft']=np.hstack(ds).clip(0,255).astype(np.uint8); B.BUMP['tuft']=np.dstack([np.full((150,256),.5),np.zeros((150,256)),np.ones((150,256))]); rng=np.random.RandomState(seed)
    for y,wx,wz,cnt,ln,a0 in rows:
        for i in range(cnt):
            az=np.radians(a0+(360-2*a0)*(i+.5+rng.uniform(-.35,.35))/cnt); d=np.array([np.sin(az),.10,np.cos(az)]); d/=np.linalg.norm(d); b=np.array([np.sin(az)*wx,y+rng.uniform(-.016,.016),np.cos(az)*wz])*[.985,1,.985]; l=ln*rng.uniform(.8,1.25); g=np.array([0,-1.,0])+d*rng.uniform(.16,.34)+np.cross(d,[0,1,0])*rng.uniform(-.14,.14); g/=np.linalg.norm(g); X=np.cross(d,g); X/=np.linalg.norm(X); K=b+np.outer(np.array([0,.45,1.])*l,g)+np.outer([0,.012,.004],d); wd=ln*.205*rng.uniform(.8,1.2)*np.array([.80,1.,.02]); V=[];N=[];uv=[];I=[]; u0,v0=rng.uniform(.15,.85),rng.uniform(.10,.62)
            for k in range(3):
                for h,x in enumerate((-1,0,1)): V.append(K[k]+X*x*wd[k]+d*(.35*wd[k] if x==0 else 0)); n=X*x*.55+d; N.append(n/np.linalg.norm(n)); uv.append(((int(u0*4)+.5+x*.42)/4,.02+k*.48))
            for k in range(2):
                for h in range(2): z=k*3+h; I+=[(z,z+1,z+4),(z,z+4,z+3)]
            V=np.array(V);N=np.array(N);J=np.array(I); G=np.cross(V[J[:,1]]-V[J[:,0]],V[J[:,2]]-V[J[:,0]]); J=J[:,::-1] if np.sum(G*N[J[:,0]])<0 else J; O.put(V,N,uv,J.tolist(),W,'tuft',False)
HIDE=lambda x,y,z:(lambda k:{'Head':k+1e-5,'spine_03':1-k+1e-5})(sm((y-1.62)/.12))
MANE=((2.040,.095,.150,9,.075,96),(1.990,.122,.185,12,.085,98),(1.935,.146,.205,14,.095,100),(1.880,.158,.215,16,.10,100),(1.820,.162,.215,17,.105,98),(1.755,.160,.210,18,.105,96))
SHX=.30
def ex_crimson(O,S,C): plate(O,'crest',S('11'),'side',.315,(0,1.866,O.zc-.004),(0,.44,1.0),(0,.92,-.40),anchor=(.10,.71),thick=.016); wreath(O,'wreath',S('16'),1.922,.108,.140)
def ex_forest(O,S,C): mantle(O,S('15'),1.700,1.440,1.440,.70); plate(O,'antler',S('11'),'front',.33,(.052,1.945,O.zc-.01),(.94,0,-.10),(0,1,-.12),anchor=(.08,.97),half=1,thick=.0135,pair=True,step=13)
def ex_argent(O,S,C): plate(O,'hwing',S('11'),'side',.33,(.117,1.862,O.zc-.012),(.40,0,-.92),(.10,1,0),anchor=(.16,.79),thick=.010,pair=True)
def ex_storm(O,S,C): plate(O,'hwing',S('11'),'side',.235,(.117,1.868,O.zc-.012),(.45,0,-.90),(.12,1,0),anchor=(.14,.66),thick=.009,pair=True); plate(O,'bolt',S('16'),'front',.225,(0,1.962,O.zc+.055),(1,0,0),(0,1,-.10),anchor=(.5,.99),thick=.013)
def ex_gilt(O,S,C): plate(O,'sunray',S('11'),'front',.345,(0,1.868,O.zc-.015),anchor=(.5,.60),thick=.010,bow=lambda X,Y:-.30*np.maximum(0,np.hypot(X,Y)-.12),maxw=560)
def ex_fallen(O,S,C):
    plate(O,'hspikef',S('11'),'front',.205,(0,1.958,O.zc),anchor=(.5,.70),thick=.016); plate(O,'hspikes',S('11'),'side',.205,(0,1.958,O.zc),(0,0,-1),anchor=(.13,.70),thick=.016)
    plate(O,'sspike',S('16'),'front',.215,(SHX+.035,1.665,-.004),(0,0,-1),(.42,.91,0),anchor=(.5,.80),thick=.017,W=SHO,pair=True,bow=lambda X,Y:-3.2*X*X)
def ex_wyrm(O,S,C):
    plate(O,'hhorn',S('11'),'side',.245,(0,1.986,O.zc),(0,0,-1),anchor=(.36,.68),thick=.019); plate(O,'spine',S('16'),'front',.20,(.098,1.872,O.zc-.025),(.72,0,-.70),anchor=(.03,.5),half=1,thick=.015,pair=True)
    plate(O,'shorn',S('17'),'front',.175,(SHX+.030,1.655,-.004),(0,0,-1),(.42,.91,0),anchor=(.5,.90),thick=.019,W=SHO,pair=True,bow=lambda X,Y:-3.2*X*X)
def ex_champion(O,S,C):
    plate(O,'mane',S('11'),'front',.355,(0,1.842,O.zc+.028),(1,0,0),(0,1.16,0),anchor=(.5,.5),thick=.009,bow=lambda X,Y:-.32*np.maximum(0,np.hypot(X,Y)-.115),maxw=560,step=17)
    for a9,z9 in ((0,1),(.20,.93),(-.20,.93)): plate(O,'plume',S('16'),'side',.50*z9,(0,1.978,O.zc+.050),(np.sin(a9),0,-np.cos(a9)),(0,1,0),anchor=(.06,.43),thick=.030,step=21,maxw=520)
    plate(O,'lion',S('17'),'outside',.165,(SHX+.052,1.610,0),(0,0,-1),(-.36,.93,0),anchor=(.5,.5),thick=.045,W=SHO,pair=True,step=33)
def ex_deep(O,S,C):
    plate(O,'fin',S('11'),'side',.31,(0,1.868,O.zc),(0,0,-1),anchor=(-.05,.98),thick=.012); plate(O,'sidefin',S('16'),'front',.175,(.113,1.862,O.zc-.005),(.66,0,-.75),anchor=(.12,.45),half=1,thick=.008,pair=True)
    plate(O,'shell',S('17'),'outside',.215,(SHX+.072,1.625,0),(0,0,-1),(-.52,.854,0),anchor=(.5,.55),thick=.026,W=SHO,pair=True,bow=lambda X,Y:-2.6*X*X-1.4*Y*Y,step=20)
def ears(O,p,box,at,size): plate(O,'ear',p,'front',size,at,(.96,0,-.28),anchor=(.35,.92),box=box,thick=.011,pair=True,step=18)
def ex_guardian(O,S,C): mantle(O,S('15'),1.715,1.135,1.30,.76,legs=1); shells.fangs(sys.modules[__name__],O,((.039,1.957,.135),),.040,HEAD); shells.shell(sys.modules[__name__],O,'beast','bear',S('11'),HIDE,nA=18,nB=5,nC=7,rows=40); ears(O,S('11'),(.62,.10,.82,.27),(.092,2.054,-.056),.104); tufts(O,S('11'),MANE,HIDE)
def ex_winter(O,S,C): mantle(O,S('15'),1.715,1.150,1.30,.78,legs=1); shells.fangs(sys.modules[__name__],O,((.031,1.968,.140),),.040,HEAD); shells.shell(sys.modules[__name__],O,'beast','wolf',S('11'),HIDE,nA=18,nB=6,nC=9,rows=46); ears(O,S('11'),(.62,.10,.76,.31),(.080,2.076,-.080),.135); tufts(O,S('11'),MANE,HIDE)
for k9,f9 in dict(crimson=ex_crimson,forest=ex_forest,argent=ex_argent,stormward=ex_storm,gilt=ex_gilt,fallen=ex_fallen,wyrm=ex_wyrm,champion=ex_champion,deepwater=ex_deep,guardian=ex_guardian,winter=ex_winter).items(): CFG[k9]['more']=f9
CFG['gideon']['more']=lambda O,S,C:plate(O,'plume',S('11'),'side',.365,(0,1.874,O.zc),(0,0,-1),anchor=(.32,.74),thick=.034,step=14,maxw=560)
CFG['ranger'].update(bare=False,head=lambda O,S,C:hooded(O,S,C),dim=.12,lit=True,mantle=(1.500,1.470),holepoly=[((x-4)/379*1024,(y-1163)/379*1024) for x,y in ((193,1251),(242,1277),(284,1375),(252,1428),(193,1446),(134,1428),(103,1375),(145,1277))])
for k9,v9 in (('forest',.05),('guardian',.05)): CFG[k9]['face']=v9
CFG['forest']['hw9']=1.12
CFG['fallen'].update(chain=True,dk=.07,shblank=.34); CFG['wyrm'].update(chain=True,dk=.07); CFG['winter'].update(sh=.88,shw=.84,shx=-.012)
CFG['forest'].update(cape=False); CFG['guardian'].update(capebot=.86,shn=17); CFG['winter'].update(capebot=.86)
for k9 in shells.H:
    if k9 in CFG and k9!='joshua': CFG[k9].setdefault('fit',{}).setdefault('head',(.94,.94,.94)); CFG[k9]['fit'].setdefault('drop',-.052); CFG[k9]['fit'].setdefault('nod',7); CFG[k9]['dim']=.10; CFG[k9]['fit'].setdefault('parts',{})['uhead']=(.70,.90,.70); CFG[k9]['fit']['parts']['uneck']=(.60,1,.60)
for k9 in ('wyrm','fallen','glory','guardian'): CFG[k9]['st']=.0140
for k9 in ('forest','guardian','winter'): CFG[k9]['fit'].update(shoulder=.78,shy=-.036)
for k9 in ('guardian','winter'): CFG[k9]['fit']['drop']=-.072
for k9 in ('guardian','forest'): CFG[k9]['fit']['ahead']=.010
CFG['winter']['fit'].update(shoulder=.70,shy=-.050)
CFG['robby']['fit']=dict(head=(.96,.96,.98),drop=-.040); CFG['sable']['fit']=CFG['ranger']['fit']=dict(head=(1.09,1.02,1.09),drop=-.062,shoulder=.80)
# how everything about the waist lies on him: the breastplate drawn in to the belt, the hip plates down along his thighs, the tabard close before and behind him
CFG['crimson']['sash']=(.112,((.59,.08),(.74,.08),(.76,.25),(.84,.78),(.70,.92),(.51,.86),(.595,.28)),(.50,.11),.47)   # a sash: how deep the band is, then its knot and hanging ends cut out as one piece, where the knot is in it, how long
CFG['gilt']['sash']=(.112,((.575,.05),(.72,.05),(.73,.22),(.80,.62),(.74,.95),(.47,.88),(.565,.25)),(.56,.095),.47)
CFG['deepwater']['sash']=(.105,((.555,.02),(.70,.02),(.715,.20),(.79,.62),(.72,.72),(.62,.80),(.612,.55),(.59,.22)),(.32,.107),.40)
for k9 in ('crimson','gilt','deepwater'): CFG[k9].setdefault('fit',{}).setdefault('parts',{})['belt']=(1.05,1,1.14)
LIE=dict(tuck=.045,hipflare=.085,hipflat=.79,hang={1:((.44,.56,.68,.80,.95,1.10,1.20,1.262),(.176,.176,.168,.160,.152,.147,.142,.128)),-1:((.44,.68,.90,1.10,1.20,1.262),(.140,.140,.146,.154,.150,.132))})
CFG['crimson']['legseam']=48; CFG['glory']['shinbot']=.115; CFG['glory']['shaft9']=.190
for k9 in ('fallen','robby','champion','forest'): CFG[k9]['legst']=1.22
for k9,v9 in dict(argent=(.71,.25),crimson=(.70,.18),forest=(.71,.19),gilt=(.69,.19),stormward=(.67,.28),fallen=(.76,.20),champion=(.70,.18),sable=(.65,.21),ranger=(.67,0),deepwater=(.58,0),gideon=(.71,0),wyrm=(.69,0),guardian=(.74,0),winter=(.59,0),azure=(.73,0),glory=(.67,0),robby=(.69,0)).items(): CFG[k9]['leg9']=v9
for k9 in ['azure','glory','sable','robby']+NEW:
    for a9,b9 in LIE.items(): CFG[k9].setdefault(a9,b9)
for k9,v9 in (('fallen',.17),('champion',.15),('gilt',.12),('argent',.08)): CFG[k9]['tuck']=v9
for k9 in ['glory','sable','robby']+NEW: CFG[k9].setdefault('fit',{}).setdefault('parts',{}).update(uwaist=(.95,1,.90),uleg=(.88,1,.90))
CFG['glory']['fit']['parts']['shaft']=(.90,1,.88); CFG['sable']['shinseam']=48
CFG['joshua']=dict(under=.5,gauntlet=True,real=1,bare=True,dk=0,traps=0,cape=False,flaps=False,right=True,gorget=(1.712,.375,1.38,1.20),belt9=(1.302,.378,.75),chestbot=1.190,tuck=.06,hips=(('outside',.20,.002,1.222,.850),),hipflare=.185,hipbend=.20,hipflat=.74,hang={1:((.44,.56,.66,.80,1.0,1.17,1.262),(.222,.222,.212,.182,.158,.145,.132)),-1:((.44,.60,.80,1.0,1.17,1.262),(.150,.142,.140,.150,.150,.132))},skirt='14',skirtfrom=.295,pad=.085,panels=((1.262,.575),(1.262,.540)),sh=1.08,shy=.004,shx=.012,shw=1.24,shd=1.20,cseam=60,nohand=True,bt=20,broad=dict(arm=.062,leg=.046),st=.0125,thightop=.985,thighh=.447,knee=.63,
    fit=dict(head=(.96,.96,.96),drop=-.070,nod=5,shoulder=1.,shy=0,shx=.022,stout=.95,parts=dict(upperarm=(1.30,1,1.28),forearm=(1.12,1,1.14),uarm=(1.25,1,1.25),thigh=(1.16,1,1.20),shin=(1.22,1,1.18),uleg=(1.12,1,1.12),boot=(1.26,1.08,1.08),shaft=(1.0,.94,.98),uneck=(.7,1,.7),uhead=(.70,.90,.70),uwaist=(.97,1,.84))))
CFG['joshua']['dim']=.10; CFG['sable']['traps']=CFG['ranger']['traps']=0
# ── the cult ── men, not monsters: their own bodies under rags, from the artist's pieces (made ready by cult.py)
def torso(O,p,W9):   # a bare chest and back, arms left off
    F={}
    for v,flip in (('front',1),('side',-1),('back',-1)):
        a=load9(p,v); m,_=cutout(a); r=np.where(m.sum(1)>8)[0]; k=(r[-1]-r[0])/1.955; c=np.where(m[r[0]+int(k*.62)])[0]; mid=(c[0]+c[-1])/2
        if v!='side': h=np.arange(1024)[:,None]; x=np.abs(np.arange(1024)[None]-mid)/k; m=(m*(x<np.interp((r[-1]-h)/k,[1.2,1.38,1.50,1.60],[.30,.205,.19,.12]))).astype(np.uint8)
        F[v]=Pic(a,m,0*m,[[flip*k,0,mid],[0,-k,r[-1]]])
    tW=lambda x,y,z:(lambda y,k:(lambda u,v,k:{'pelvis':(1-u)*(1-k)+1e-5,'spine_02':u*(1-v)*(1-k)+1e-5,'spine_03':v*(1-k)+1e-5,'half_l':k*(x>0)+1e-6,'half_r':k*(x<=0)+1e-6})(sm((y-.98)/.12),sm((y-1.16)/.14),k))(y-L,sm((abs(x)-.13)/.10)*.6*sm((y-1.42)/.10))
    H=[1.02,1.14,1.24,1.36,1.46,1.53,1.58,1.62,1.66]; g=lambda ts,v:np.interp(ts,H,np.array(v)*W9)
    tube(O,'torso',np.arange(1.03,1.665,.0135)[::-1],F['front'],F['side'],F['back'],tW,na=56,ex=2.35,spans=lambda ts,R:(lambda w,f,b:np.c_[-w,w,-b,f])(g(ts,[.150,.146,.150,.170,.192,.198,.176,.120,.078]),g(ts,[.110,.112,.112,.128,.140,.126,.100,.080,.070]),g(ts,[.105,.105,.110,.128,.136,.130,.115,.095,.080])),th=0,deep=.006,ppm=620,seam=62,mincut=-9,even=.15,inset=.93)
    B.BUMP['torso'][...,1]*=.12
def bare(O,p,crown,chin,hw,z9=0.):   # a man's own head
    F={}
    for v,flip in (('front',1),('side',-1),('back',-1)):
        a=load9(p,v); m,_=cutout(a); r=np.where(m.sum(1)>4)[0]; k=(r[-1]-r[0])/1.955; n=int((1.955-crown)*0); c=np.where(m[r[0]+int(k*.10)])[0]; mid=(c[0]+c[-1])/2; x0=int(mid-.15*k); y0=max(0,r[0]-4); q=int(.30*k); cr=lambda b:b[y0:y0+q,x0:x0+q]; z=1024/q; b=cv2.resize(cr(a),(1024,1024),interpolation=cv2.INTER_CUBIC); g=cv2.GaussianBlur(b,(0,0),z*.6); b=np.clip(b*1.5-g*.5,0,255).astype(np.uint8); mm=(cv2.GaussianBlur(cv2.resize(cr(m).astype(np.float32),(1024,1024)),(0,0),z*.4)>.5).astype(np.uint8); F[v]=Pic(b,mm,0*mm,[[flip*k*z,0,(mid-x0)*z],[0,-k*z,(r[0]-y0)*z+k*z*crown]])
    f,s,b=F['front'],F['side'],F['back']; eq=crown-.085; ts=np.r_[crown-.0008,crown-.004,np.arange(chin,crown-.008,.0078)[::-1]]
    def sp(ts,R):
        m=s.span(eq); out=[]
        for t in ts: k=np.sqrt(max(0,1-((t-eq)/(crown-eq))**2)) if t>eq else 1; q=s.span(t) or m; out.append([-hw*k*np.interp(t,[chin,chin+.05,chin+.10,eq],[.62,.82,.95,1]),hw*k*np.interp(t,[chin,chin+.05,chin+.10,eq],[.62,.82,.95,1]),max(q[0],m[0])*k if t>eq else max(q[0],m[0]),min(q[1],m[1]*1.18)*(k if t>eq else 1)])
        return np.array(out)
    tube(O,'uhead2',ts,f,s,b,HEAD,na=56,ex=2.1,spans=sp,cap=True,deep=.004,th=0,seam=60,ppm=760,sig=.8,even=.05,inset=.94,mincut=-9,cz=z9); B.BUMP['uhead2'][...,1]*=.10
def opening(p,pts): return Pic(p.a,p.m,(lambda h:cv2.fillPoly(h,[(np.array(pts)*1024).astype(np.int32)],1))(np.zeros((1024,1024),np.uint8)),p.A)
def rags(O,name,p,top,bot,W,na=60,st=.0135,wid=1.,dep=1.,hole=None,lim=None,zoff=0.,**kw):   # cloth as it's drawn: as wide and as deep at every height as its pictures
    f,s,b=place(load9(p,'front'),0,top,bot),place(load9(p,'side'),0,top,bot,flip=-1),place(load9(p,'back'),0,top,bot,flip=-1); f=opening(f,hole) if hole else f; q=np.where(s.m.any(0))[0]
    tube(O,name,np.r_[top-.001,np.arange(bot,top-.006,st)[::-1]],f,s,b,W,na=na,ex=kw.pop('ex',2.15),wid=wid,dep=dep,cz=zoff,deep=.004,th=.006,seam=kw.pop('seam',60),ppm=560,sig=1.,even=.1,inset=.95,spans=lim,**kw)
def cuff(O,p,top,full,w):   # wrappings on the forearm; drawn lying along
    f=place(load9(p,'front',-1),0,top,top-full); b=place(load9(p,'back',1),0,top,top-full,flip=-1); tube(O,'forearm',np.arange(top-full+.002,top,.0115)[::-1],f,f,b,lambda x,y,z:{'lowerarm_l':1.},na=32,cx=.255,cz=.008,wid=w,dep=w,mid=True,pair=True,deep=.004,hold=(.02,.02),th=.004,mincut=-.002)
def thing(O,n,p,v,lo,hi,th,up=True):   # what he fights with: grip at 0, its point up +y
    a=load9(p,v); a=np.ascontiguousarray(a[::-1]) if up else a; m,_=cutout(a); r=np.where(m.any(1))[0]; c=np.where(m.any(0))[0]; k=(r[-1]-r[0])/(hi-lo); w=type('V',(),{})(); w.f=fill(a,m).astype(np.float32); w.s=1/k; w.cx=np.median(np.where(m[int(r[0]+(r[-1]-r[0])*.12)])[0]); w.fy=float(r[0]); X9=Out({}); got=[]
    def add(V,N,uv,I,W,ch): b=len(O.P); O.P+=list(np.asarray(V)); O.N+=list(np.asarray(N)); O.U+=[(ch,u,q) for u,q in uv]; O.S+=[[0,0,0,0]]*len(V); O.W+=[[1,0,0,0]]*len(V); got.extend((np.asarray(I)+b).ravel().tolist()); O.n+=len(V)
    X9.add=add; relief(X9,O.ch,n,w,m,lambda X,Y,t,s:(np.c_[t,lo-Y,X],np.tile([s*1.,0,0],(len(X),1))),lambda x,y,z:{},step=11,thick=th,maxw=760); O.G=getattr(O,'G',{}); O.G[n]=got
def topless(O,p):   # a boot with no picture from above: its side, folded over its middle
    d=SRC+p+'/top.png'
    if os.path.exists(d): return
    a=load9(p,'outside'); m,_=cutout(a); r=np.where(m.any(1))[0]; m[:int(r[-1]-(r[-1]-r[0])*.42)]=0; c=np.where(m.any(0))[0]; w=c[-1]-c[0]; T=np.full((1024,1024,3),a[3,3],np.uint8); h=int(w*.19)
    for y in range(w):
        q=np.where(m[:,c[-1]-y])[0]; g=int(h*np.interp(y/w,[0,.08,.3,.62,.88,1],[.55,.78,.80,1.,.80,.3])); row=a[np.linspace(q[0]+2,q[0]+(q[-1]-q[0])*.7,g).astype(int),c[-1]-y] if len(q)>4 else None; Y=int(512-w/2+y)
        if row is not None: T[Y,512:512+g]=row; T[Y,512-g:512]=row[::-1]
    cv2.imwrite(d,T)
def cultist(set_,key):
    FIT.clear(); FIT.update(CFG[key].get('fit',{})); O=Set(straight()); C=CFG[key]; S=lambda p:folder(set_,p); body=S(C['body']); undersuit(O,set_,num=C['body'],arm9=C.get('arm',1),leg9=C.get('leg',1),round9=True); dW=lambda x,y,z:(lambda y,k:(lambda u,v,k:{'pelvis':(1-u)*(1-k)+1e-5,'spine_02':u*(1-v)*(1-k)+1e-5,'spine_03':v*(1-k)+1e-5,'half_l':k*(x>0)+1e-6,'half_r':k*(x<=0)+1e-6})(sm((y-.98)/.12),sm((y-1.16)/.14),k))(y-L,sm((abs(x)-.13)/.12)*.65*sm((y-1.36)/.12)); hW=lambda x,y,z:(lambda h:{**{b:v*(1-h) for b,v in dW(x,y,z).items()},'Head':h+1e-6})(sm((y-1.665)/.10)); bW=lambda x,y,z:{'pelvis':1.}; CF=lambda x:'cloth'
    for n in ('uleg','uarm','uwaist','uneck'): B.BUMP[n][...,1]*=.10
    C['make'](O,S,body,dW,hW,bW); return O
def mk_thrall(O,S,body,dW,hW,bW):
    bare(O,body,1.945,1.700,.082); rags(O,'chest',S('02'),1.668,.985,dW,wid=1.02,dep=1.16,lim=lambda ts,R:(lambda R:np.c_[np.maximum(R[:,0],-.262),np.minimum(R[:,1],.262),np.minimum(R[:,2],-.128),np.maximum(R[:,3],.126)])(R)); hoop9(O,S('03'),1.185,.36,bW); rags(O,'hood',S('01'),2.030,1.170,hW,na=66,wid=1.16,hole=[(.475,.165),(.60,.26),(.632,.39),(.585,.485),(.49,.555),(.395,.475),(.355,.35),(.395,.235)],dep=1.0,zoff=.012,ex=2.1,lim=lambda ts,R:np.c_[np.maximum(R[:,0],-.315),np.minimum(R[:,1],.315),np.maximum(R[:,2],-.215),np.maximum(R[:,3],np.interp(ts,[1.20,1.50,1.62,1.70],[.175,.170,.140,-1.]))])
    cuff(O,S('05'),1.225,.245,1.0); boot(O,S('06')); thing(O,'sword',S('07'),'flat',-.085,.330,.012)
def hoop9(O,p,top,width,bW,name='belt',z=.80):
    pics=[]; m0,_=cutout(load9(p,'front')); c=np.where(m0.any(0))[0]; sc=width/(c[-1]-c[0])
    for v,g in (('front',1),('side',-1),('back',-1)): pics.append(place(load9(p,v),0,top,0,flip=g,scale=sc))
    r=np.where(pics[0].m.any(1))[0]; h=(r[-1]-r[0])*sc; w=width/2; q=np.where(pics[1].m.any(0))[0]; dq=(q[-1]-q[0])*sc/2; tube(O,name,np.arange(top-h+.003,top-.004,.010)[::-1],*pics,bW,na=56,ex=2.4,spans=lambda ts,R:np.tile([[-w,w,-dq,dq]],(len(ts),1)),dep=w*z/dq,deep=.004,gap=.008,th=.006)
def mk_raider(O,S,body,dW,hW,bW):
    mantle(O,S('01'),1.715,1.080,1.250,.70,name='furs',legs=1,zk=.98,gap=[(.41,.0),(.59,.0),(.625,.35),(.65,1.),(.35,1.),(.375,.35)])
    torso(O,body,1.14); bare(O,body,1.955,1.655,.092); hs=load9(S('03'),'front'); rags(O,'harness',S('03'),1.640,1.105,dW,na=72,st=.0105,lim=lambda ts,R:(lambda w,f,b:np.c_[-w,w,-b,f])(1.14*np.interp(ts,[1.10,1.24,1.36,1.46,1.53,1.58,1.64],[.152,.156,.176,.198,.202,.178,.12]),1.14*np.interp(ts,[1.10,1.24,1.36,1.46,1.53,1.60],[.118,.120,.136,.149,.134,.10]),1.14*np.interp(ts,[1.10,1.24,1.36,1.46,1.53,1.60],[.112,.118,.137,.145,.139,.112])),seam=70)
    p=S('08'); f,s,b=place(load9(p,'front'),0,1.160,.520),place(load9(p,'side'),0,1.160,.520,flip=-1),place(load9(p,'back'),0,1.160,.520,flip=-1); lW=lambda x,y,z:(lambda t,q:{'thigh_l':t*(1-q)+1e-5,'calf_l':1-t+1e-5,'pelvis':q*t+1e-6})(sm((y-.60)/.10),sm((y-1.00)/.10)*.75); tube(O,'breech',np.arange(.524,1.150,.0145)[::-1],f,s,b,lW,na=34,ex=2.2,spans=lambda ts,R:(lambda o:np.c_[np.maximum(R[:,0],.008),o,R[:,2],R[:,3]])(R[:,1]),pair=True,wid=.98,dep=1.08,deep=.004,th=.005,seam=52,cx=0)
    hoop9(O,S('04'),1.215,.505,bW); cuff(O,S('09'),1.232,.255,1.22)
    p=S('10'); f,s,b=place(load9(p,'front'),0,.735,.455),place(load9(p,'side'),0,.735,.455,flip=-1),place(load9(p,'back'),0,.735,.455,flip=-1); tube(O,'knee',np.arange(.458,.733,.0115)[::-1],f,s,b,lambda x,y,z:(lambda k:{'thigh_l':1-k,'calf_l':k+1e-5})(sm((.66-y)/.10)),na=30,cx=.112,cz=.012,wid=1.15,dep=1.15,mid=True,pair=True,deep=.004,th=.005,hold=(.03,.05),spans=strapless(.012))
    topless(O,S('11')); boot(O,S('11')); p=S('02'); top,H=1.735,.330; f,s,b=place(load9(p,'front'),0,top,top-H),place(load9(p,'outside'),0,top,top-H,flip=-1),place(load9(p,'back'),0,top,top-H,flip=-1); f=Pic(f.a[:,::-1].copy(),f.m[:,::-1].copy(),0*f.m,[[f.A[0,0],0,1023-f.A[0,2]],f.A[1]]); b=Pic(b.a[:,::-1].copy(),b.m[:,::-1].copy(),0*b.m,[[b.A[0,0],0,1023-b.A[0,2]],b.A[1]]); tube(O,'shoulder',np.r_[top-.001,np.linspace(top-.010,top-H,30)],f,s,b,SHO,na=44,ex=2.1,cx=.262,cz=-.004,wid=.86,dep=.95,inner='edge',deep=.004,cap=True,th=.006,seam=50,hold=(0,H*.30))
    plate(O,'cshield',S('13'),'front',.56,(.372,1.115,.020),(0,0,-1),(0,1,0),anchor=(.5,.5),thick=.013,W=lambda x,y,z:{'lowerarm_l':1.},step=26,maxw=620,bow=lambda X,Y:-.5*(X*X+Y*Y)); thing(O,'sword',S('12'),'flat',-.115,.560,.014)
    for x,z,h,a in ((.030,.070,.044,.1),(-.030,.070,.044,.1),(.066,.030,.036,.5),(-.066,.030,.036,-.5),(.0,.085,.030,0)): sweep(O,'horn',load9(S('02'),'front'),[(250,320),(170,300),(90,285)],[34,24,3],[(x,1.925,z-.012),(x*1.12,1.925+h*.75,z),(x*1.20,1.925+h*1.55,z-.006)],[.0105,.0075,.0008],HEAD,False,na=8,ns=7)
def mk_priest(O,S,body,dW,hW,bW):
    bare(O,body,1.945,1.700,.082); p='20-dressed'; p=S('20'); K=1.60/1.0; f,s,b=[(lambda a,g:Pic(a,(lambda m,mid:(m*(np.abs(np.arange(1024)[None]-mid)<1024*.128)).astype(np.uint8) if v!='side' else m)(cutout(a)[0],509),0*cutout(a)[0],[[g*1024/1.76,0,509 if v!='side' else (lambda c:(c[0]+c[-1])/2)(np.where(cutout(a)[0][300])[0])],[0,-1024/1.76,1024*(.045)+1024/1.76*1.665]]))(load9(p,v),g) for v,g in (('front',1),('side',-1),('back',-1))]
    tube(O,'chest',np.arange(1.030,1.660,.0125)[::-1],f,s,b,dW,na=60,ex=2.3,spans=lambda ts,R:(lambda w,z,k:np.c_[-w,w,-k,z])(np.interp(ts,[1.03,1.12,1.22,1.36,1.48,1.56,1.62,1.66],[.205,.186,.178,.196,.215,.205,.150,.095]),np.interp(ts,[1.03,1.12,1.22,1.40,1.52,1.60,1.66],[.170,.152,.148,.158,.150,.120,.090]),np.interp(ts,[1.03,1.12,1.22,1.40,1.52,1.60,1.66],[.165,.150,.148,.160,.152,.125,.095])),deep=.005,th=.006,seam=62,ppm=640,mincut=-9,even=.1,inset=.86)
    a=load9(S('03'),'back'); m,_=cutout(a); m2=m.copy(); m2[:, :384]=0; m2[:, 640:]=0; m2[:440]=0; V=Pic(a,m2,0*m2,[[256/.27,0,512],[0,-(995-440)/(1.600-.955),440+(995-440)/(1.600-.955)*1.600]])   # his sleeves: the same torn cloth as the skirts of his robe, hung down his arms
    sW=lambda x,y,z:(lambda e:{'upperarm_l':1-e+1e-5,'lowerarm_l':e+1e-5})(sm((1.30-y)/.10)); tube(O,'sleeve',np.r_[1.5985,1.594,np.arange(.960,1.588,.0135)[::-1]],V,None,V,sW,na=40,ex=2.,cx=.254,spans=lambda ts,R:(lambda w:np.c_[-w,w,-w*1.15,w*1.05])(np.interp(ts,[.96,1.16,1.30,1.45,1.53,1.57,1.590,1.60],[.128,.108,.088,.080,.078,.060,.034,.004])),pair=True,deep=.004,th=.005,cap=True,sig=.6,even=.1)
    rags(O,'hood',S('02'),2.050,.930,hW,na=66,st=.0165,hole=[(.495,.135),(.560,.205),(.580,.30),(.560,.375),(.50,.42),(.435,.375),(.415,.30),(.435,.205)],wid=1.26,dep=1.02,zoff=.010,ex=2.1,lim=lambda ts,R:np.c_[np.maximum(R[:,0],-.275),np.minimum(R[:,1],.275),np.maximum(R[:,2],-.225),np.minimum(np.maximum(R[:,3],np.interp(ts,[1.00,1.30,1.50,1.62,1.70],[.215,.195,.180,.145,-1.])),.24)])
    plate(O,'headdress',S('01'),'front',.315,(0,1.992,.200),(1,0,0),(0,.96,-.26),anchor=(.5,.46),thick=.040,step=15,maxw=760,bow=lambda X,Y:-1.1*np.maximum(0,np.abs(X)-.07)-6.*np.minimum(np.abs(X),.07)**2)
    cuff(O,S('09'),1.215,.235,.95); boot(O,S('10')); thing(O,'sword',S('11'),'front',-.95,.86,.014)
CFG['thrall']=dict(real=1,fit=dict(head=(1.0,.97,1.0),drop=-.030,shoulder=1.,shy=0,shx=0,waist=.93,parts=dict(uwaist=(.84,1,.84))),body='09',arm=.92,leg=.95,make=mk_thrall,cult=True,skirt='04',flaps=True,flapbot=.62,cape=False,panels=((1.150,.560),(1.150,.560)),skin=(196,138,118))
CFG['raider']=dict(real=1,fit=dict(head=(1.0,.97,1.0),drop=-.030,shoulder=1.,shy=0,shx=0,waist=.93,parts=dict(uwaist=(.84,1,.84))),body='15',arm=1.12,leg=1.05,make=mk_raider,cult=True,skirt='07',flaps=False,cape=True,capedir='01',capeview='back',capetop=1.735,capebot=.80,panels=((1.150,.600),(1.150,.600)),skin=(196,132,96))
CFG['priest']=dict(real=1,fit=dict(head=(1.0,.97,1.0),drop=-.030,shoulder=1.,shy=0,shx=0,waist=.93,parts=dict(uwaist=(.84,1,.84))),body='13',arm=.90,leg=.92,make=mk_priest,cult=True,skirt='20',skirtfrom=.385,flaps=True,cape=False,panels=((1.215,.050),(1.215,.050)),flapbot=.06,skin=(190,140,128))
# ── the three classes ── Striker (fox), Guardian (bear), Psalmist (dove); made ready by classes.py
class Moved:   # the same, set down somewhere else: turned about its own upright, then moved
    def __init__(s,O,by,an=0.): s.O=O; s.ch=O.ch; s.by=np.array(by,float); a=np.radians(an); s.R=np.array([[np.cos(a),0,-np.sin(a)],[0,1,0],[np.sin(a),0,np.cos(a)]])
    def put(s,V,N,uv,I,W,name,pair): s.O.put(np.asarray(V,float)@s.R+s.by,np.asarray(N,float)@s.R,uv,I,W,name,pair)
    def add(s,V,N,uv,I,W,chart): s.O.add(np.asarray(V,float)@s.R+s.by,np.asarray(N,float)@s.R,uv,I,W,chart)
def patch9(O,n,a,x0,y0,x1,y1,s=160): O.ch[n]=cv2.resize(a[y0:y1,x0:x1],(s,s),interpolation=cv2.INTER_AREA); B.BUMP[n]=np.dstack([np.full((s,s),.5),np.zeros((s,s)),np.ones((s,s))])
def robelegs(O,S):   # baggy trousers gathered under the knee, and cloth wound round his shins
    p=S('07'); t1,t0=1.160,.400; f,s,b=place(load9(p,'front'),0,t1,t0),place(load9(p,'outside'),0,t1,t0,flip=-1),place(load9(p,'back'),0,t1,t0,flip=-1); lW=lambda x,y,z:(lambda t,q:{'thigh_l':t*(1-q)+1e-5,'calf_l':1-t+1e-5,'pelvis':q*t+1e-6})(sm((y-.52)/.16),sm((y-1.00)/.10)*.75)
    tube(O,'breech',np.arange(t0+.004,t1-.01,.0145)[::-1],f,s,b,lW,na=34,ex=2.2,spans=lambda ts,R:np.c_[np.maximum(R[:,0],.006),R[:,1],R[:,2],R[:,3]],pair=True,wid=.86,dep=.80,deep=.004,th=.005,seam=52,cx=0)
    p=S('08'); t1,t0=.500,.110; f,s,b=place(load9(p,'front'),0,t1,t0),place(load9(p,'outside'),0,t1,t0,flip=-1),place(load9(p,'back'),0,t1,t0,flip=-1); tube(O,'shin',np.arange(t0,t1,.0125)[::-1],f,s,b,lambda x,y,z:{'calf_l':1.},na=30,cx=.105,cz=0,wid=1.12,dep=1.12,pair=True,mid=True,deep=.004,th=.004,hold=(.02,.02),seam=52)
def earcone(O,S):   # fox ears of steel, gold inside: as wide and as deep at every height as they're drawn, where they're drawn
    h=shells.Shape('striker'); X=h.px; p=S('10'); P={}
    for v,g,poly in (('front',1,((655,30),(688,30),(715,330),(700,410),(660,335),(575,275))),('side',-1,((560,30),(585,30),(640,300),(630,400),(590,415),(530,385),(530,300),(485,282))),('back',-1,((330,30),(345,30),(425,275),(345,340),(320,415),(295,420)))):
        a=load9(p,v); m,_=cutout(a); m=m*cv2.fillPoly(np.zeros_like(m),[(np.array(poly)*1.024).astype(np.int32)],1); Y0=float(h.Y(0)); P[v]=Pic(a,m,0*m,[[g/X,0,512 if v!='side' else h.zref],[0,-1/X,Y0/X]])
    y1,y0=float(h.Y(52)),float(h.Y(385)); tube(O,'ear',np.r_[y1,np.linspace(y1-.004,y0,20)],P['front'],P['side'],P['back'],HEAD,na=20,ex=1.7,pair=True,deep=.002,th=0,mincut=-9,seam=50,sig=.8)
def tail(O,p):   # a fox's brush for a plume: the drawing straightened and wrapped round a curve, with looser locks of it about the first
    a=load9(p,'side'); c2=[(335,178),(457,142),(570,217),(663,367),(719,536),(757,723),(742,950)]; w2=[40,78,112,128,120,88,4]; zc=O.zc; n0=O.n
    C=np.array([(0,1.955,zc-.045),(0,2.035,zc-.085),(-.01,2.055,zc-.165),(-.02,2.000,zc-.255),(-.035,1.890,zc-.315),(-.045,1.760,zc-.345),(-.045,1.610,zc-.355)]); R=[.014,.036,.052,.062,.058,.042,.001]; sweep(O,'plume',a,c2,w2,C,R,HEAD,False,na=14,ns=30); rng=np.random.RandomState(3)
    for i in range(9): an=i/9*2*np.pi; t=np.linspace(0,1,7); d=np.outer(np.sin(np.pi*np.minimum(1,t*.8+.1)),[np.cos(an)*.034,np.sin(an)*.018,np.sin(an)*.030]); ln=rng.uniform(.80,1.0); K=np.array([np.interp(t*ln,t,C[:,k]) for k in range(3)]).T+d+np.outer(t**3,[rng.uniform(-.03,.03),0,rng.uniform(-.03,.02)]); sweep(O,'plume',a,c2,w2,K,[v*rng.uniform(.42,.58) for v in R],HEAD,False,na=7,ns=16)
    O.sw=getattr(O,'sw',[])+[(n0,np.clip((2.0-np.array(O.P[n0:])[:,1]-0*L)/.45,0,1)*.8)]
def braid(O,p,y,rx,rz,n=13,r=.0265):   # a rope of plaited fur about his neck: fat tufts, orange and white by turns, crossing over one another
    a=load9(p,'front'); f=a.astype(int); m,_=cutout(a); wh=(m>0)&(f.min(2)>150); og=(m>0)&(f[...,2]>140)&(f[...,0]<90)
    for nm,k in (('furo',og),('furw',wh)): c=a[k].astype(float); c=c[np.argsort(c.sum(1))]; g=np.array([c[int((len(c)-1)*t)] for t in np.linspace(.12,.92,96)]); g=np.repeat(g[:,None],96,1); g*=1+.09*np.sin(np.linspace(0,9*np.pi,96))[None,:,None]; O.ch[nm]=g.clip(0,255).astype(np.uint8); B.BUMP[nm]=np.dstack([np.full((96,96),.5),np.zeros((96,96)),np.ones((96,96))])
    W=lambda x,y,z:{'spine_03':1.}; nu,nv=10,7
    for row in (0,1):
        for i in range(n):
            th=(i+.5*row)/n*2*np.pi; sg=1 if row else -1; e=np.array([np.cos(th)*rx,0,-np.sin(th)*rz]); e/=np.linalg.norm(e); o=np.array([np.sin(th)/rx,0,np.cos(th)/rz]); o/=np.linalg.norm(o); up=np.array([0,1.,0]); c=np.array([np.sin(th)*rx,y-.030*np.cos(th)+sg*.013,np.cos(th)*rz])+o*.004; ax=e+up*sg*-.62; ax/=np.linalg.norm(ax); bi=np.cross(ax,o); V=[];N=[];uv=[];I=[]
            for j in range(nv+1):
                t=j/nv; l=(t-.5)*2; w=r*np.sqrt(max(0,1-abs(l)**2.4))*(1.05-.12*l)
                for k in range(nu+1): b=k/nu*2*np.pi; q=np.cos(b)*bi+np.sin(b)*o; V.append(c+ax*l*r*1.9+q*w*(1+.05*np.sin(b*4+i))); g=q+ax*l*.7; N.append(g/np.linalg.norm(g)); uv.append((k/nu,.98-.96*(.5+.5*(np.sin(b)*.75+np.cos(b)*sg*.2)) ) ) 
            for j in range(nv):
                for k in range(nu): A=j*(nu+1)+k; I+=[(A,A+1,A+nu+2),(A,A+nu+2,A+nu+1)]
            V=np.array(V);N=np.array(N);J=np.array(I); G=np.cross(V[J[:,1]]-V[J[:,0]],V[J[:,2]]-V[J[:,0]]); J=J[:,::-1] if np.sum(G*N[J[:,0]])<0 else J; uv=[(u,1-v) for u,v in uv]; O.put(V,N,uv,J.tolist(),W,'furo' if (i+row)%2 else 'furw',False)
CH=lambda x,y,z:{'spine_03':1.}; HP=lambda x,y,z:(lambda k:{'pelvis':1-.55*k,'thigh_l':.55*k+1e-5})(sm((1.24-y)/.12))
def ex_striker(O,S,C):
    earcone(O,S); tail(O,S('11')); braid(O,S('16'),1.672,.108,.114)
    for poly,at,U,sz in ((((.215,.62),(.31,.40),(.40,.04),(.49,.20),(.47,.32),(.36,.50),(.34,.62)),(.185,1.655,.030),(.86,0,-.50),.30),(((.37,.44),(.47,.33),(.54,.16),(.58,.27),(.55,.36),(.42,.46)),(.225,1.675,-.005),(.86,0,-.50),.190),(((.50,.44),(.60,.36),(.65,.27),(.67,.36),(.63,.42),(.53,.455)),(.268,1.665,-.030),(.86,0,-.50),.135)): plate(O,'blade',S('20'),'front',sz,at,U,(.10,1,0),anchor=(.30,.88),thick=.012,W=SHO,poly=poly,step=15); O.ch['blade%.0f'%(sz*1000)]=O.ch.pop('blade'); B.BUMP['blade%.0f'%(sz*1000)]=B.BUMP.pop('blade'); O.U=[('blade%.0f'%(sz*1000),)+tuple(u[1:]) if u[0]=='blade' else u for u in O.U]
    plate(O,'drape',S('15'),'front',.40,(.165,1.705,.095),(1,0,-.10),(0,1,0),anchor=(.50,0.),poly=((.29,.075),(.34,.055),(.45,.075),(.56,.045),(.60,.20),(.62,.33),(.55,.27),(.47,.20),(.40,.175),(.38,.215),(.32,.215),(.30,.12)),thick=.012,W=lambda x,y,z:{'spine_03':.75,'half_l':.25},step=24,bow=lambda X,Y:np.interp(-Y,[0,.10,.22,.40,.60],[0,.075,.095,.085,.055])-1.6*np.maximum(0,X)**2)
    plate(O,'pouch',S('18'),'front',.150,(-.196,1.232,.085),(.42,0,.91),(0,1,0),anchor=(.5,0.),thick=.045,W=lambda x,y,z:{'pelvis':.8,'thigh_r':.2},step=30)
def ex_bulwark(O,S,C):
    plate(O,'fan',S('11'),'front',.268,(0,2.004,O.zc-.006),anchor=(.5,.555),thick=.030,step=14,maxw=620); M=Moved(O,(.268,-.070,.040),-14); shells.shell(sys.modules[__name__],M,'bearhead','bear9',S('16'),SHO,nA=20,nB=6,nC=9,rows=46)
    plate(M,'bearear',S('16'),'front',.092,(.100,1.752,.0),(.96,0,-.28),anchor=(.42,.92),box=(.66,.05,.83,.27),thick=.014,W=SHO,step=22); plate(M,'bearear',S('16'),'front',.092,(-.100,1.752,.0),(.96,0,.28),anchor=(.58,.92),box=(.16,.05,.34,.27),thick=.014,W=SHO,step=22)
    tufts(M,S('16'),((1.785,.055,.050,7,.070,60),(1.745,.105,.090,10,.080,75),(1.690,.142,.105,13,.090,85),(1.625,.158,.108,14,.095,85),(1.560,.158,.105,14,.100,82),(1.505,.140,.095,12,.100,70)),SHO)
    plate(O,'chain',S('19'),'front',.110,(-.010,1.560,.158),(.965,-.26,0),(.26,.965,0),anchor=(.5,.35),thick=.018,W=CH,step=12,maxw=560,bow=lambda X,Y:-1.1*X*X)
    plate(O,'claw',S('18'),'front',.275,(.158,1.222,.120),(.62,0,-.785),(0,1,-.10),anchor=(.45,0.),thick=.034,W=HP,pair=True,step=20)
def ex_psalmist(O,S,C):
    p=S('18'); t1,t0=1.578,1.045; f,s=place(load9(p,'back'),0,t1,t0),place(load9(p,'outside'),0,t1,t0,flip=-1); sW=lambda x,y,z:(lambda e:{'upperarm_l':1-e+1e-5,'lowerarm_l':e+1e-5})(sm((1.32-y)/.12)); tube(O,'sleeve',np.r_[t1-.001,t1-.005,np.arange(t0+.002,t1-.012,.0125)[::-1]],f,s,f,sW,na=40,ex=2.1,cx=.258,cz=0,mid=True,spans=lambda ts,R:(lambda w,g:np.c_[-w,w,-w*1.06-.02*g,w*1.06])(np.minimum((R[:,1]-R[:,0])/2,np.interp(ts,[1.04,1.16,1.30,1.45,1.53,1.56,1.578],[.128,.110,.092,.084,.080,.062,.020])),sm((1.3-ts)/.25)),pair=True,deep=.004,th=.005,cap=True,sig=.6,even=.1,seam=52)
    a=load9(S('19'),'front'); m,_=cutout(a); r=np.where(m.any(1))[0]; k=(r[-1]-r[0])/1.170; F=lambda v,g:(lambda a:(lambda m:Pic(a,m*(np.arange(1024)[:,None]<r[0]+k*.44).astype(np.uint8),0*m,[[g*k*.98,0,512],[0,-k,r[0]+k*1.690]]))(cutout(a)[0]))(load9(S('19'),v)); tube(O,'stole',np.arange(1.255,1.640,.0115)[::-1],F('front',1),None,F('back',-1),CH,na=64,ex=2.4,spans=lambda ts,R:(lambda w,z,q:np.c_[-w,w,-q,z])(np.interp(ts,[1.25,1.36,1.48,1.56,1.62,1.66,1.69],[.205,.215,.232,.225,.175,.130,.100]),np.interp(ts,[1.25,1.36,1.48,1.56,1.62,1.69],[.170,.178,.182,.165,.140,.110]),np.interp(ts,[1.25,1.36,1.48,1.56,1.62,1.69],[.165,.175,.180,.165,.145,.120])),deep=.003,th=.004,ppm=700,sig=1.,even=.1,mincut=0)
    for n in ('boot','shaft','breech','shin'): B.BUMP[n][...,1]*=.12
    O.ch['uneck']=(O.ch['uneck']*.10).astype(np.uint8)
    plate(O,'pendant',S('20'),'front',.330,(0,1.552,.176),anchor=(.5,.0),thick=.022,W=CH,step=13,bow=lambda X,Y:-1.2*X*X)
    plate(O,'tassels',S('22'),'front',.470,(.045,1.290,.178),(.97,0,-.24),(0,1,-.05),anchor=(.4,0.),thick=.026,W=HP,step=15)
    plate(O,'satchel',S('21'),'front',.300,(.238,1.215,.010),(0,0,-1),(-.12,1,0),anchor=(.5,.0),thick=.075,W=lambda x,y,z:{'pelvis':.55,'thigh_l':.45},step=26,maxw=560)
def stolecloth(O,S,cloth):   # below the belt the two long panels hang loose
    a=load9(S('19'),'front'); m,_=cutout(a); r=np.where(m.any(1))[0]; k=(r[-1]-r[0])/1.170; top=1.275; y0=r[0]+k*(1.690-top); bot=1.690-1.170
    for q in (1,-1):
        pm=m.copy(); pm[:int(y0)]=0; pm[:, :512 if q>0 else 0]=0; pm[:, 512:]*=(1 if q>0 else 0); c=lambda y:(lambda x:((x[0]+x[-1])/2,(x[-1]-x[0])/2) if len(x) else None)(np.where(pm[int(np.clip(y,y0+2,r[-1]-k*.10))])[0])
        def at(u,w): y=1.690-(w-r[0])/k; X=(u-512)/k*np.interp(y,[1.0,1.275],[1.10,.98]); z=np.interp(y,[.5,.8,1.05,1.20,1.275],[.365,.325,.258,.204,.180])-np.interp(y,[.5,1.2],[.50,1.2])*X*X; n=np.c_[1.4*X,0*X,np.ones_like(X)]; n/=np.linalg.norm(n,axis=1,keepdims=True); return np.c_[X,y-L,z],n
        g=[]
        for t in np.linspace(0,1,8): y=y0+(r[-1]-y0)*t; x,hw=c(y); g.append(at(x+np.linspace(-1,1,4)*hw,np.full(4,y))[0].round(4).tolist())
        cloth('stole'+'rl'[q>0],a,pm,'skirt',at,dict(kind='skirt',side=1,bone='pelvis',pin=2,nu=3,nv=7,pad=.078,g=g),26,460)
CFG['striker']=dict(real=1,bare=True,dk=.12,right=True,elbow=.73,armw=.80,armlen=.248,hoop=(1.284,.074,.30),panelw=.85,nohand=True,leg9=(.735,.225),hips=(('outside',-.24,.010,1.205,.71),('front',.79,.005,1.205,.73)),flaps=False,panels=((1.262,.69),(1.262,.69)),capedir='15',capeview='back',capeoff=.175,capetop=1.705,capebot=.24,sh=.80,shy=-.02,sh2=(-.01,.92),more=ex_striker,traps=0,fit=dict(head=(1.0,1.0,1.0),drop=-.036,nod=5,shoulder=.90,shy=-.010,parts=dict(uhead=(.70,.90,.70),uneck=(.75,1,.75),uwaist=(.95,1,.90),uleg=(.88,1,.90))),dim=.10,**LIE)
CFG['bulwark']=dict(real=1,legst=1.25,bare=True,dk=.12,right=True,elbow=.74,armw=.82,gauntlet=True,gaunt9=((735,978,490,549),(548,742,394,632)),shinw=.85,hoop=(1.290,.094,.34),panelw=.70,nohand=True,leg9=(.78,0),hips=(('outside',-.24,.010,1.205,.70),('front',.79,.005,1.205,.70)),flaps=False,panels=((1.262,.50),(1.262,.50)),capedir='15',capeview='back',capeoff=.165,capetop=1.690,capebot=.62,capefur=1,sh=1.12,shy=.035,shw=1.06,sh2=(0,1.),more=ex_bulwark,fit=dict(head=(.94,.94,.94),drop=-.050,nod=4,shoulder=.96,shy=-.004,parts=dict(uhead=(.70,.90,.70),uneck=(.75,1,.75),uwaist=(.95,1,.90),uleg=(.88,1,.90))),dim=.10,st=.0140,**LIE)
CFG['psalmist']=dict(real=1,pad=.052,steel9=0,robe=True,dk=.10,right=True,nohand=True,nohips=True,traps=0,belt9=(1.300,.462,.90),chestbot=1.215,head=lambda O,S,C:hooded(O,S,C),hood=(2.075,1.500),mask=(1.955,1.665,.200),nocapelet=True,lit=True,hoodseam=80,hoodlim=lambda ts,R:(lambda R:np.c_[R[:,0],R[:,1],np.minimum(R[:,2],np.interp(ts,[1.50,1.60,1.68,1.74],[-.20,-.19,-.15,1.])),np.maximum(R[:,3],np.interp(ts,[1.50,1.58,1.66,1.70],[.215,.195,.150,-1.]))])(np.array(R)),holepoly=[(x*1.024,y*1.024) for x,y in ((500,240),(585,252),(640,350),(660,450),(692,590),(650,645),(500,652),(350,645),(306,590),(340,450),(360,350),(415,252))],skirt='14',flaps=True,flapbot=.36,panels=((1.262,.34),(1.262,.34)),cloths=stolecloth,capedir='15',capeview='back',capetop=1.640,capebot=.25,sh=1.45,shy=.012,sh2=(-.02,.60),shw=1.10,shd=1.05,more=ex_psalmist,fit=dict(head=(1.0,1.0,1.0),drop=-.045,shoulder=.90,parts=dict(uhead=(.70,.90,.70),uwaist=(.95,1,.90),uleg=(.86,1,.88))),dim=.12)
def gear(O,p):   # his sword and its scabbard: grip at 0, the point up +y, the edges along z, as the game holds them
    O.G={}
    for n,f,lo,hi,th in (('sword','sword-side',-.150,.935,.0125),('scab','scabbard-side',.070,1.030,.021)):
        f=f if os.path.exists(SRC+p+'/'+f+'.png') else f[:-5]; a=load9(p,f); m,_=cutout(a); r=np.where(m.any(1))[0]; c=np.where(m.any(0))[0]; k=(r[-1]-r[0])/(hi-lo); v=type('V',(),{})(); v.f=fill(a,m).astype(np.float32); v.s=1/k; v.cx=(c[0]+c[-1])/2; v.fy=r[0]-k*0+0.; X9=Out({}); got=[]
        def add(V,N,uv,I,W,ch): b=len(O.P); O.P+=list(np.asarray(V)); O.N+=list(np.asarray(N)); O.U+=[(ch,u,w) for u,w in uv]; O.S+=[[0,0,0,0]]*len(V); O.W+=[[1,0,0,0]]*len(V); got.extend((np.asarray(I)+b).ravel().tolist()); O.n+=len(V)
        X9.add=add; relief(X9,O.ch,n,v,m,lambda X,Y,t,s:(np.c_[t,lo-Y,X],np.tile([s*1.,0,0],(len(X),1))),lambda x,y,z:{},step=9,thick=th,maxw=760); O.G[n]=got
def helm(O,p,pl,C={}):
    if O.key in shells.H:   # a shell of its true shape (shells.py)
        z=shells.shell(sys.modules[__name__],O,'helm',O.key,p,lambda x,y,z:{'Head':1.},rows=52 if O.key in ('guardian','wyrm') else 58); O.zc,O.dome=0.,float(z.Y(z.h['crown']))
        if C.get('bare'): return
        return crest(O,pl,C['crest'],0.,O.dome) if C.get('crest') else hair(O,pl,0.,O.dome)
    f0,s0,b0=load9(p,'front'),load9(p,'side'),load9(p,'back'); chin,crown=1.668,2.018; f=place(f0,.085,crown,chin,big=500); 
    # the side view is measured by the socket for the plume and the chin, like the front; the back by its dome
    s=place(s0,.085,crown,chin,flip=-1,big=500); b=place(b0,0,crown,1.735,flip=-1); dome=1.985; sx=lambda P,t:P.span(t,0)
    ts=np.r_[dome-.0008,dome-.003,dome-.007,np.arange(chin,dome-.012,.0082)[::-1]]; zc=np.mean(s.span(1.86)); 
    s.A[0]=[s.A[0,0],0,s.A[0,2]+s.A[0,0]*zc]
    def sp(ts,R):   # a true dome over the top (the plume's socket is put on after), his jaw as wide as his cheeks, the roundels not counted in his width
        w0=np.median([(lambda r:(r[1]-r[0])/2)(f.span(t)) for t in np.arange(1.78,1.81,.005)]); eq=1.875; out=[]
        for t in ts:
            k=np.sqrt(max(0,1-((t-eq)/(dome-eq))**2)) if t>eq else 1; a=s.span(max(t,1.735)) or (-.1,.1); fr=(s.span(t,.09) or a)[1]; w=min(w0,.112)*C.get('hw9',1)*(k if t>eq else np.interp(t,[1.66,1.71,1.76,eq],[C.get('jaw',1.09),1.02,.985,1])); m=s.span(eq); out.append([-w,w,min(m[0]*k,-.002) if t>eq else max(a[0],m[0]*1.12),max(m[1]*k,.002) if t>eq else fr])
        return np.array(out)
    HR=tube(O,'helm',ts,f,s,b,lambda x,y,z:{'Head':1.},na=76,ex=2.25,spans=sp,cap=True,deep=.004,th=.007,seam=62,ppm=820,sig=1.2,cz=zc,even=.2,inset=.95,face=C.get('face',0))
    O.zc,O.dome=zc,dome
    if C.get('bare'): return
    if C.get('crest'): return crest(O,pl,C['crest'],zc,dome)
    hair(O,pl,zc,dome)
def hair(O,pl,zc,dome):   # the plume: locks of horsehair springing from a gold socket, up, over and down his back, each painted from the place in the side picture it hangs at
    a=load9(pl,'side'); m,_=cutout(a); r=np.where(m.any(1))[0]; k=(r[-1]-r[0])/.335; f8=a.astype(int); g8=lambda f8,m:cv2.morphologyEx((((f8[...,2]>150)&(f8[...,1]>105)&(f8[...,0]<120)&(m>0))).astype(np.uint8),cv2.MORPH_OPEN,np.ones((9,9),np.uint8)); G=np.where(g8(f8,m)); gx,g0,g1=(G[1].min()+G[1].max())/2,G[0].min(),G[0].max(); hair_m=m.copy(); hair_m[g0-4:,:int(G[1].max()+8)]=0; e=cv2.erode(hair_m,np.ones((27,27),np.uint8)); e=(e&(a[...,2]>95)).astype(np.uint8); f=fill(a,e); x0,x1=np.where(m.any(0))[0][[0,-1]]; O.ch['plume']=cv2.resize(f[r[0]:r[-1]+1,x0:x1+1],None,fx=.5,fy=.5,interpolation=cv2.INTER_AREA); hsv=O.ch['plume'].shape
    h0=(g1-g0)/k; base=dome+.004+h0; rng=np.random.RandomState(7); B.BUMP['plume']=np.dstack([np.full(hsv[:2],.5),np.zeros(hsv[:2]),np.ones(hsv[:2])]); n0=O.n
    tips=[(-.012,.150),(.030,.190),(.075,.186),(.125,.165),(.175,.138),(.215,.090),(.243,.030),(.258,-.028),(.246,-.092),(.205,-.142),(.150,-.118),(.095,-.070)]
    for row,(cnt,wide,big) in enumerate(((11,0.,1.),(11,.45,.97),(11,-.45,.97),(10,.85,.88),(10,-.85,.88),(8,.6,.70),(8,-.6,.70))):
        for i in range(cnt):
            q=(i+rng.uniform(-.25,.25))/(cnt-1)*(len(tips)-1); q=np.clip(q,0,len(tips)-1); b,h=[np.interp(q,range(len(tips)),[t[c] for t in tips])*big*rng.uniform(.93,1.05) for c in (0,1)]; frac=q/(len(tips)-1); wd=wide+rng.uniform(-.24,.24); h=h-.045*wd*wd*(.4+frac); b=b*(1-.10*abs(wd)); up=.085+.075*(1-abs(frac-.35)); P=np.array([[0,0],[-.045*(1-frac)+.012*frac,up*.75],[b*.62+.01,max(h,0)*.55+up*1.25*(1-.35*frac)+.02],[b,h]])*[1,1]; t=np.linspace(0,1,11)[:,None]; c=(1-t)**3*P[0]+3*(1-t)**2*t*P[1]+3*(1-t)*t*t*P[2]+t**3*P[3]; t=t[:,0]; fl=np.maximum(0,t-.62)**2; dv=(P[3]-P[2])/(np.linalg.norm(P[3]-P[2])+1e-6); c=c+np.outer(fl,[dv[1],-dv[0]])*rng.uniform(-.30,.38); w9=rng.uniform(0,6.28)
            side=wd*(.012+.082*np.sin(np.pi*np.minimum(1,t*.62+.05))**.9)*(1-.15*frac)+.011*np.sin(t*5.5+w9)*t+wd*.035*fl*3; w=(.0315 if row<5 else .026)*np.interp(t,[0,.15,.42,.70,.88,1],[.36,.85,1.05,.86,.44,.02])*rng.uniform(.88,1.12); th=w*.50; C=np.c_[side,base-.006+c[:,1],zc-c[:,0]]; T=np.gradient(C,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True); X=np.cross(np.tile([1.,0,0],(11,1)),T); X/=np.linalg.norm(X,axis=1,keepdims=True)+1e-9; Yv=np.cross(T,X); roll=wd*.55; e1=X*np.cos(roll)+Yv*np.sin(roll); e2=-X*np.sin(roll)+Yv*np.cos(roll); an=np.arange(7)/6*2*np.pi; V=C[:,None]+e1[:,None]*np.cos(an)[None,:,None]*w[:,None,None]+e2[:,None]*np.sin(an)[None,:,None]*th[:,None,None]; N=(V-C[:,None])/np.array([1,1,1]); N=e1[:,None]*np.cos(an)[None,:,None]*.7+e2[:,None]*np.sin(an)[None,:,None]*1.; N/=np.linalg.norm(N,axis=2,keepdims=True)
            u=((gx+(zc-V[...,2])*k)-x0)/(x1-x0); v=((g0-(V[...,1]-base)*k)-r[0])/(r[-1]-r[0]); I=[]
            for y in range(10):
                for x in range(6): A=y*7+x; I+=[(A,A+1,A+8),(A,A+8,A+7)]
            VV=V.reshape(-1,3); I=np.array(I); g=np.cross(VV[I[:,1]]-VV[I[:,0]],VV[I[:,2]]-VV[I[:,0]]); NN=N.reshape(-1,3); I=I[:,::-1] if np.sum(g*NN[I[:,0]])<0 else I; O.put(VV,NN,list(zip(u.ravel().clip(.01,.99),v.ravel().clip(.01,.99))),I.tolist(),lambda x,y,z:{'Head':1.},'plume',False); O.sw=getattr(O,'sw',[])+[(O.n-len(VV),np.repeat(t,7))]
    b9=load9(pl,'front'); fm,_=cutout(b9); s9=g8(b9.astype(int),fm); q=Pic(b9,s9,0*s9,[[0,0,0],[0,0,0]]) if 0 else None; c=np.where(s9.any(0))[0]; rr=np.where(s9.any(1))[0]; kk=(rr[-1]-rr[0])/h0; q=lambda f:Pic(b9,s9,0*s9,[[f*kk,0,(c[0]+c[-1])/2],[0,-kk,rr[0]+kk*base]]); tube(O,'socket',np.linspace(dome-.004,base,7)[::-1],q(1),q(-1),q(-1),lambda x,y,z:{'Head':1.},na=16,ex=2.,cz=zc,spans=lambda ts,R:np.tile([[-.0225,.0225,-.0225,.0225]],(len(ts),1)),th=.004,deep=.002,mincut=-9,hold=(.004,.004))

def cloths(O,set_,C={}):
    global HOLE; h0=HOLE; HOLE=C.get('clothhole',HOLE)
    try: return cloths_(O,set_,C)
    finally: HOLE=h0
def cloths_(O,set_,C={}):   # skirt and cape: on nets that swing (Web/forge/cloth.js)
    soft=dict(P=[],N=[],U=[],I=[],K=[]); nets=[]
    def cloth(name,a,m,kind,at,panel,step,maxw,ok=None):
        if C.get('cult'): n9,l9,s9,_=cv2.connectedComponentsWithStats(m.astype(np.uint8)); m=(l9==1+np.argmax(s9[1:,4])).astype(np.uint8)   # no scraps in the air
        V,D,ne,d=tri(m,step); x0,y0=np.maximum(np.floor(V.min(0))-2,0); x1,y1=np.ceil(V.max(0))+3; k=min(1,maxw/max(x1-x0,y1-y0)); f=fill(a,m); O.ch[name]=cv2.resize(f[int(y0):int(y1),int(x0):int(x1)],None,fx=k,fy=k,interpolation=cv2.INTER_AREA); uv=(V-[x0,y0])/[x1-x0,y1-y0]; S,Nn=at(V[:,0],V[:,1]); b=len(soft['P']); n=len(V)
        for off,s in ((.003,1),(-.003,-1)): soft['P']+=(S+Nn*off).tolist(); soft['N']+=(Nn*s).tolist(); soft['U']+=[(name,x,y) for x,y in uv]; soft['K']+=[kind]*n
        p=S[D]; g=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]); s=np.sum(g*Nn[D[:,0]])>0; A=D if s else D[:,::-1]; soft['I']+=(A+b).ravel().tolist()+(A[:,::-1]+b+n).ravel().tolist(); nets.append(panel)
    p=folder(set_,C.get('skirt','14')); top,bot=1.262,.600
    for i9,(v,f) in enumerate((('front',1),('back',-1))):   # the long middle panel, between its two gold edges
        top,bot=C.get('panels',((1.262,.600),)*2)[i9]
        a=load9(p,v); m,_=cutout(a)
        if C.get('skirtfrom'): m[:int(1024*C['skirtfrom'])]=0; m[:560,:330]=0; m[:560,690:]=0
        r=np.where(m.any(1))[0]; c=np.where(m.any(0))[0]; k=(r[-1]-r[0])/(top-bot); cx=(c[0]+c[-1])/2; Y=lambda y:r[0]+(top-y)*k
        PANEL=C.get('panel',PANEL9); q=PANEL; poly=np.array([[cx-q[0]*k,Y(top)],[cx+q[0]*k,Y(top)],[cx+q[1]*k,Y(q[2])],[cx+q[1]*k,Y(bot-.01)],[cx-q[1]*k,Y(bot-.01)],[cx-q[1]*k,Y(q[2])]]).round().astype(np.int32); pm=np.zeros_like(m); cv2.fillPoly(pm,[poly],1); pm=pm*m if C.get('flaps',True) and not C.get('cult') and not C.get('robe') else m; PB=PANEL if C.get('flaps',True) and not C.get('cult') and not C.get('robe') else ((c[-1]-c[0])/2/k*.80,(c[-1]-c[0])/2/k,bot+.12)
        def at(u,w,f=f): x=(u-cx)/k*C.get('panelw',1); y=top-(w-r[0])/k; sl=slim(y)*1.; z=by(.116,.130)+.030*sm((1.238-y)/.035)+.080*sm((1.24-y)/.40)+.03*np.clip((.80-y)/.2,0,1)-.75*x*x; z=(np.interp(y,*C['hang'][f])-(np.interp(y,[.66,1.15],[.35,.95]) if f>0 else .8)*x*x if C.get('hipbend') else np.interp(y,*C['hang'][f])*np.sqrt(np.clip(1-(x/.232)**2,.10,1))-.012*sm((np.abs(x)-.09)/.05)) if C.get('hang') else z; n=np.c_[1.5*x,0*x,np.ones_like(x)*f]; n/=np.linalg.norm(n,axis=1,keepdims=True); return np.c_[(x*f if f<0 else x)*np.maximum(sl,.93),y-L,f*z*(1-(1-sl)*.7)],n
        g=[]
        for t in np.linspace(0,1,8): y=mix(top,bot,t); hw=np.interp(y,[PB[2],top],[PB[1],PB[0]]); s=np.linspace(-1,1,5)*hw; g.append(at(cx+s*k,np.full(5,Y(y)))[0].round(4).tolist())
        cloth('skirt'+v[0],a,pm,'skirt',at,dict(kind='skirt',side=f,bone='pelvis',pin=2,nu=4,nv=7,pad=C.get('pad',.03),g=g),26,420)
    # the flaps at his sides, from the side view: blue behind, steel-lined
    top=1.262; fb=C.get('flapbot',.655); a=load9(p,'side'); m,_=cutout(a)
    if C.get('skirtfrom'): m[:int(1024*C['skirtfrom'])]=0
    r=np.where(m.any(1))[0]; c=np.where(m.any(0))[0]; k=(r[-1]-r[0])/(top-fb); xm=(c[0]+c[-1])/2
    for q in (1,-1) if C.get('flaps',True) else ():
        pm=m.copy(); pm[:, :int(xm-.02*k)]*=1
        def at(u,w,q=q):   # round his side: ahead on the left of the picture
            y=top-(w-r[0])/k; t=np.clip((top-y)/(top-fb),0,1); mid=xm; hw=np.interp(t,[0,1],by(np.array([.155,.270]),np.array([.165,.275]))); s=np.clip((mid-(u))/k/hw,-1.1,1.1); an=s*1.02+(-.08); R=mix(by(.166,.188),by(.262,.290)-(.030 if C.get('hang') else 0),sm(t*1.3)); return np.c_[q*(R*np.cos(an)+.012)*slim(y),y-L,R*np.sin(an)*.92*(1-(1-slim(y))*.7)],(lambda n:n/np.linalg.norm(n,axis=1,keepdims=True))(np.c_[q*np.cos(an),0*an+.15,np.sin(an)])
        g=[]
        for t in np.linspace(0,1,8): hw=np.interp(t,[0,1],by(np.array([.155,.270]),np.array([.165,.275]))); y=mix(top,fb,t); g.append(at(xm-np.linspace(-1,1,6)*hw*k,np.full(6,r[0]+(top-y)*k))[0].round(4).tolist())
        cloth('flap'+'rl'[q>0],a,pm,'flap'+'rl'[q>0],at,dict(kind='flap'+'rl'[q>0],side=0,bone='pelvis',pin=2,nu=5,nv=7,pad=C.get('pad',.03),g=g),26,460)
    if C.get('cloths'): C['cloths'](O,lambda p:folder(set_,p),cloth)
    if not C.get('cape',True): return soft,nets
    global HOLE; HOLE=min(HOLE,1)
    a=load9(folder(set_,C.get('capedir','15')),C.get('capeview','flat')); m,_=cutout(a); r=np.where(m.any(1))[0]; c=np.where(m.any(0))[0]; top,yb=C.get('capetop',1.690),C.get('capebot',.27); k=(r[-1]-r[0])/(top-yb); cx=(c[0]+c[-1])/2; hwf=lambda y:np.interp((top-y)/(top-yb),np.linspace(0,1,12),[max(.06,(lambda q:(q[-1]-q[0])/2/k if len(q) else .1)(np.where(m[int(np.clip(r[0]+t*(r[-1]-r[0]),r[0]+4,r[-1]-30))])[0])) for t in np.linspace(0,1,12)])
    def at(u,w): X=(u-cx)/k; y=top-(w-r[0])/k; hw=np.maximum(hwf(y),.17); x=np.clip(X/hw,-1.2,1.2); an=x*.95; back=np.interp(y,[.3,1.0,1.25,1.40,1.50,1.58,1.66,1.74],by(np.array([.33,.275,.215,.215,.205,.180,.140,.12]),np.array([.34,.295,.248,.248,.236,.206,.156,.13]))); lim=np.interp(y,[.3,1.2,1.5],by(np.array([.43,.33,.235]),np.array([.46,.365,.275]))); XX=np.sin(an)/np.sin(.95)*np.minimum(hw,lim)*np.where(hwf(y)<.17,1,1); z=-back+mix(.12,.075,sm((top-y)/.45))*x*x*1.15; n=np.c_[np.sin(an)*.8,0*x+.1,-np.cos(an)]; n/=np.linalg.norm(n,axis=1,keepdims=True); return np.c_[XX,y-L,z],n
    if 'capeoff' in C:   # hung from one shoulder: the back view, so his left is the picture's left
        def at(u,w): X=C['capeoff']-(u-cx)/k; y=top-(w-r[0])/k; lm=np.interp(y,[.3,1.2,1.5,1.7],[.46,.40,.33,.28]); X=np.clip(X,-.30,lm+.25*(X-lm)*(X>lm)); back=np.interp(y,[.3,1.0,1.25,1.40,1.50,1.58,1.66,1.74],by(np.array([.35,.290,.235,.225,.205,.170,.125,.10]),np.array([.36,.31,.265,.258,.236,.196,.141,.11]))); c9=np.interp(y,[1.2,1.55,1.7],[.55,.85,.5]); z=-back+c9*X*X; n=np.c_[c9*2*X,0*X+.1,-np.ones_like(X)]; n/=np.linalg.norm(n,axis=1,keepdims=True); return np.c_[X,y-L,z],n
    g=[]
    for t in np.linspace(0,1,16): y=mix(top,yb,t); hw=max(float(hwf(y)),.17); g.append(at(cx+np.linspace(-1,1,9)*hw*k,np.full(9,r[0]+(top-y)*k))[0].round(4).tolist())
    cloth('cape',a,m,'cape',at,dict(kind='cape',side=-1,bone='spine_03',pin=2,nu=8,nv=15,pad=.042,fur=C.get('capefur',0),g=g),26,620)
    return soft,nets
PANEL9=(.105,.155,.70)
PLATE=dict({k:(.70,.51,.24) for k in ('forest','gilt','gideon')},**{k:(.40,.25,.16) for k in ('ranger','winter')},**{k:(.36,.34,.37) for k in ('fallen','wyrm','robby')},joshua=(.17,.15,.14),psalmist=(.86,.82,.77),striker=(.36,.23,.17),sable=(.42,.38,.38),thrall=(.66,.47,.40),raider=(.66,.45,.33),priest=(.64,.47,.43)); BROWN=np.array([92,60,42])
BROAD=dict(arm=.020,leg=.014)
GLOVE=dict(striker=np.array([84,54,40]),bulwark=np.array([120,118,120]),psalmist=np.array([226,216,206]),ranger=np.array([88,56,38]),winter=np.array([88,56,38]),fallen=np.array([64,58,62]),wyrm=np.array([60,56,60]),forest=np.array([126,88,40]),gilt=np.array([126,88,40]),gideon=np.array([126,88,40]),joshua=np.array([44,38,35]),robby=np.array([74,68,76]),sable=np.array([92,74,66]),glory=np.array([176,176,182]))

if __name__=='__main__':
    out=sys.argv[1]; import collections
    for a in sys.argv[2:]:
        set_,key=a.split(':'); CACHE.clear(); C=CFG.get(key,{}); B.REAL=C.get('real',0); HOLE=C.get('hole',0); K9=0.; O=(cultist if C.get('cult') else luminar)(set_,key); soft,nets=cloths(O,set_,C); chart=dict(O.ch); bump=dict(B.BUMP); K9=1.; O2=(cultist if C.get('cult') else luminar)(set_,key); s2,n2=cloths(O2,set_,C); print('  rims turned the other way:',sum(a!=b for a,b in zip(O.I,O2.I))//3); print('  points',O.n,collections.Counter(u[0] for u in O.U)); assert O2.n==O.n and len(O2.I)==len(O.I) and len(s2['P'])==len(soft['P']),(O.n,O2.n); B.BUMP.clear(); B.BUMP.update(bump); O.P2=O2.P; soft['P2']=s2['P']
        J,atlas,bat=pack(O,chart,soft,nets,np.array(C['skin']) if 'skin' in C else GLOVE.get(key,np.array([96,62,44])),key,more=dict(real=C.get('real',0),plate=PLATE.get(key,(.62,.63,.66)),broad=C.get('broad',BROAD),**({'steel9':C['steel9']} if 'steel9' in C else {}),nets2=[n['g'] for n in n2])); write(out,key,J,atlas,bat); import collections; print(collections.Counter(u[0] for u in O.U))
