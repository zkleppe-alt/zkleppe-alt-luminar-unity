# A livery made as separate pieces of armor over an undersuit, from pictures of each piece by itself (front, outside, back).
#   PIECES=<folder of the unpacked sets>  python3 pieces.py ../../../Web/forge/wraps luminar-knight-pieces:azure
# Every piece is a hollow shell: as wide as its front view and as deep as its outside view at every height, painted from whichever view faces that way, and CUT where the
# pictures show an opening or an edge (armholes, eye slits, the open backs of the leg plates), with a rim of real thickness round every cut. Each rides on its own bone.
# He is built standing with his arms down; metres, ground at 0. Left side only is drawn: the right is its mirror.
import sys, os, json, base64; import build as B; from build import *
SRC=os.environ.get('PIECES','/tmp/pz')+'/'; BG9=None
def straight():   # the pose the pieces are laid out in: standing tall, legs together, arms at his sides
    M={}; up=T_([0,L,0])
    for n in AT: M[n]=up
    for q in 'lr': H=AT['thigh_'+q]; K=np.eye(4); K[1,1]=LEG; G=up@T_(H)@K@T_(-H); M['thigh_'+q]=M['calf_'+q]=G; F=AT['foot_'+q]; M['foot_'+q]=T_((G@np.r_[F,1])[:3])@T_(-F)
    return M
def cutout(a,open_=0.,big=700):   # what's piece, what's behind it, and what's the dark inside of it seen through an opening
    a16=a.astype(np.int16); bg=np.median(np.vstack([a[2:14,2:-2].reshape(-1,3),a[-14:-2,2:-2].reshape(-1,3)]),0); d=np.abs(a16-bg).max(2); m=(d>9).astype(np.uint8); m=cv2.morphologyEx(m,cv2.MORPH_CLOSE,np.ones((3,3),np.uint8)); n,l,st,_=cv2.connectedComponentsWithStats(m); m=np.isin(l,[k for k in range(1,n) if st[k,4]>400]).astype(np.uint8)
    inv=1-m; n,l,st,_=cv2.connectedComponentsWithStats(inv); hole=np.isin(l,[k for k in range(1,n) if st[k,4]>big]); m=np.where((inv>0)&~hole,1,m).astype(np.uint8); ins=np.zeros_like(m)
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
K9=0.; CACHE={}   # K9: his build, 0 lean to 1 mighty. The second time through, every piece is cut exactly as it was the first
def by(lean,mighty): return lean+(mighty-lean)*K9
def load9(set_,p,turn=0): a=cv2.imread(SRC+set_+'/'+p+'.png'); return np.ascontiguousarray(np.rot90(a,turn)) if turn else a
def place(a,open_,top,bot,flip=1,hc=0,scale=None,crop=None,big=700):   # its topmost pixel at height `top` and its lowest at `bot` (or of a given scale, from the top); its middle at hc
    m,ins=cutout(a,open_,big); 
    if crop: m=crop(m)*m; ins=ins*m
    r=np.where(m.sum(1)>3)[0]; c=np.where(m.sum(0)>3)[0]; k=1/scale if scale else (r[-1]-r[0])/(top-bot); return Pic(a,m,ins,[[flip*k,0,(c[0]+c[-1])/2-flip*k*hc],[0,-k,r[0]+k*top]])

class Set(Out):
    def __init__(s,M): super().__init__(M); s.ch={}
    def put(s,V,N,uv,I,W,name,pair):
        V=np.asarray(V,float); N=np.asarray(N,float); s.add(V,N,uv,I,[W(*v) for v in V],name)
        if pair: V2=V*[-1,1,1]; s.add(V2,N*[-1,1,1],uv,np.asarray(I)[:,::-1],[{(b[:-2]+'_r' if b.endswith('_l') else b):a for b,a in W(*v).items()} for v in V],name)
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

def tube(O,name,ts,front,side,back,W,na=40,ex=2.2,cx=0.,cz=0.,inner='mirror',pair=False,th=.005,ppm=620,deep=.003,hold=(0,0),spans=None,cap=False,wid=1.,dep=1.,near=False,even=.5,seam=54,sig=1.,gap=0.,inset=.97,warp=None,mid=False,mincut=.0,nosidecut=False,face=0):   # face: how far back from the front the face goes, all of it painted from the front view alone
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
    x,y,zz,th9=mp(X),mp(T),mp(Z),mp(np.tile(A,(n,1))); cc,zc9=mp(np.tile(c[:,None],(1,na+1))),mp(np.tile(z[:,None],(1,na+1))); t9=np.abs(th9); sm9=np.radians(seam); sd=np.clip((t9-sm9)/.05+.5,0,1)*np.clip((np.pi-sm9-t9)/.05+.5,0,1); 
    if inner=='edge': sd=np.where(th9<0,0,sd)
    if side is None: sd=sd*0
    fw=np.clip((np.pi/2-t9)/.05+.5,0,1); xs=cc+(x-cc)*inset; zs=zc9+(zz-zc9)*inset; col=front.get(xs,y)*(fw*(1-sd))[...,None]+back.get(xs,y)*((1-fw)*(1-sd))[...,None]; ds=np.where(fw>.5,front.dist(xs,y),back.dist(xs,y))
    if face: zb9=mp(np.tile((z-d)[:,None],(1,na+1))); zf9=mp(np.tile((z+d)[:,None],(1,na+1))); zs9=zc9+(zf9-zc9)*np.cos(sm9)**(2/ex); zs=np.minimum(zf9-face,zb9*.97+(zz-zb9)/(zs9-zb9)*(zf9-face-zb9*.97))
    if side is not None: col=col+side.get(zs,y)*sd[...,None]; ds=np.where(sd>.5,np.full_like(ds,.05) if nosidecut else side.dist(zs,y),ds)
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

def undersuit(O,set_,rad=1.0):   # the man under it all, from his own three pictures in the T-pose
    F={}
    for v,flip in (('front',False),('side',False),('back',True)): a=load9(folder(set_,'13'),v); a=np.ascontiguousarray(a[:,::-1]) if flip else a; m,_=cutout(a); F[v]=(a,m)
    fy,ay,cx,x0,x1,s=frame(F['front'][1]); k=1/s; f=Pic(*F['front'],0*F['front'][1],[[k,0,cx],[0,-k,fy]]); byy,bay,bcx,_,_,bs=frame(F['back'][1]); b=Pic(*F['back'],0*F['back'][1],[[1/bs,0,bcx],[0,-1/bs,byy]]); m=F['side'][1]; r=np.where(m.sum(1)>8)[0]; rf=np.where(F['front'][1].sum(1)>8)[0]; ss=s*(rf[-1]-rf[0])/(r[-1]-r[0]); an=np.where(m[int(r[-1]-.27/ss)])[0]; ft=np.where(m[int(r[-1]-20):int(r[-1]-6)].any(0))[0]; left=((an[0]+an[-1])/2-ft[0])>(ft[-1]-(an[0]+an[-1])/2); g=-1 if left else 1; heel=ft[-1] if left else ft[0]; sd=Pic(*F['side'],0*m,[[g/ss,0,heel+g*.095/ss],[0,-1/ss,r[-1]]])
    trW=lambda x,y,z:(lambda y:(lambda u,v:{'pelvis':1-u+1e-4,'spine_02':u*(1-v)+1e-4,'spine_03':v+1e-4})(sm((y-.98)/.12),sm((y-1.16)/.14)))(y-L)
    def tr(ts,R): top=np.interp(ts,[1.0,1.40,1.46,1.52,1.58,1.63,1.70],[.5,.5,.19,.17,.12,.075,.070]); R[:,0]=np.maximum(R[:,0],-top); R[:,1]=np.minimum(R[:,1],top); i=int(np.argmin(abs(ts-1.36))); k=np.interp(ts,[1.36,1.50,1.58,1.65,1.74],[1,.94,.80,.62,.60]); hi=ts>1.36; R[hi,2]=R[i,2]*k[hi]; R[hi,3]=R[i,3]*k[hi]; return R
    tube(O,'uwaist',np.arange(.96,1.285,.024)[::-1],f,sd,b,trW,na=36,spans=tr,th=0,deep=.002,ppm=330,wid=by(.84,.98)*rad,dep=by(.76,.90)*rad,nosidecut=True,mincut=-9,inner='mirror',even=.3)
    tube(O,'uneck',np.arange(1.625,1.735,.02)[::-1],f,sd,b,trW,na=36,spans=lambda ts,R:np.array([[-w,w,-w*1.05,w*1.0] for w in np.interp(ts,[1.57,1.64,1.74],by(np.array([.105,.068,.062]),np.array([.115,.082,.074])))]),th=0,deep=.002,ppm=330,wid=1,dep=1,nosidecut=True,mincut=-9,inner='mirror',even=.3)
    ph=np.arctan((np.median([f.span(y,.27)[0]+f.span(y,.27)[1] for y in np.arange(.12,.30,.02)])/2-.105)/(1.1016-.21)); ax=lambda y:.105+(1.1016-y)*np.tan(ph)
    def leg(P): Q=Pic(P.a,P.m,0*P.m,P.A@np.array([[1,-np.tan(ph),.105+1.1016*np.tan(ph)],[0,1,0],[0,0,1]])); return Q
    lf,lb=leg(f),leg(b); lW=lambda x,y,z:(lambda t,q:{'thigh_l':t*(1-q)+1e-5,'calf_l':1-t+1e-5,'pelvis':q*t+1e-6})(sm((y-.60)/.10),sm((y-1.02)/.10)*.5)
    def ls(ts,R): a=np.interp(ts,[.2,.45,.60,.80,1.1],[.030,.034,.040,.060,.086]); R[:,0]=np.maximum(R[:,0],-a); R[:,1]=np.minimum(R[:,1],a); R[:,2]=np.maximum(R[:,2],-a*1.08); R[:,3]=np.minimum(R[:,3],a*1.05); return R
    tube(O,'uleg',np.arange(.17,1.12,.024)[::-1],lf,sd,lb,lW,na=20,near=True,mid=True,spans=lambda ts,R:(lambda a:np.c_[-a,a,-a*1.05,a*1.02])(np.interp(ts,[.2,.45,.60,.80,1.1],by(np.array([.030,.028,.040,.060,.086]),np.array([.032,.030,.046,.074,.102])))),cx=.105,th=0,deep=.002,ppm=300,nosidecut=True,mincut=-9,pair=True,even=.3)
    # his arm, turned down from straight out: along it is down him, up is outward
    arm=lambda P:Pic(P.a,P.m,0*P.m,P.A@np.array([[0,-1,.2+1.5606],[1,0,1.5606],[0,0,1]])); af,ab=arm(f),arm(b); aW=lambda x,y,z:(lambda d:(lambda u,e:{'half_l':1-u+1e-5,'upperarm_l':u*(1-e)+1e-5,'lowerarm_l':u*e+1e-5})(sm((d-.06)/.08),sm((d-.24)/.10)))(1.5606-y)
    def as_(ts,R): a=np.interp(1.5606-ts,[0,.1,.28,.5,.56],[.050,.040,.036,.036,.034]); R[:,0]=np.maximum(R[:,0],-a); R[:,1]=np.minimum(R[:,1],a); R[:,2]=-a; R[:,3]=a; return R
    tube(O,'uarm',np.arange(1.015,1.60,.022)[::-1],af,None,ab,aW,na=18,near=True,mid=True,spans=lambda ts,R:(lambda a:np.c_[-a,a,-a,a])(np.interp(1.5606-ts,[0,.1,.28,.5,.56],by(np.array([.050,.040,.036,.036,.034]),np.array([.062,.054,.047,.044,.038])))),cx=.250,th=0,deep=.002,ppm=300,mincut=-9,pair=True,even=.3)
    d=Pic(*F['front'],0*F['front'][1],[[1/s,0,cx],[0,-1/s,fy]]); hs=lambda ts,R:np.array([[-w,w,-w*1.12,w*1.12] for w in [.080*np.sqrt(max(.01,1-((t-1.80)/.115)**2)) if t>1.80 else .080*(1-.12*(1.80-t)/.12) for t in ts]])
    tube(O,'uhead',np.r_[1.912,np.arange(1.64,1.905,.02)[::-1]],d,None,b,lambda x,y,z:{'Head':1.},na=18,spans=hs,th=0,deep=0,ppm=260,mincut=-9,even=0)

def luminar(set_,key):
    O=Set(straight()); undersuit(O,set_); S=lambda p:folder(set_,p); st=.0115; C=CFG.get(key,{})
    # ── chest and back ──
    p=S('04'); top,bot=1.690,1.232; f,s,b=place(load9(p,'front'),.17,top,bot),place(load9(p,'side'),.17,top,bot,flip=-1),place(load9(p,'back'),0,top,bot,flip=-1)
    cW=lambda x,y,z:(lambda y:(lambda u,v:{'spine_02':1-v+1e-4,'spine_03':v*u+1e-4})(1,sm((y-1.12)/.14)))(y-L)
    tube(O,'chest',np.arange(bot,top,st)[::-1],f,s,b,cW,na=56,ex=2.5,hold=(.035,.035),deep=.004,cz=by(-.005,.002),dep=by(1.06,1.26),wid=by(1.02,1.22),th=.006,seam=58)
    # ── belt ──
    p=S('05')
    if C.get('hoop'): hoop(O,p,by(.405,.452),*C['hoop'])
    else:
        sc=by(.405,.452)/ (lambda m:(lambda r:r.max()-r.min())(np.where(m[int(np.where(m.any(1))[0][0]+60)])[0]))(cutout(load9(p,'front'))[0]); f,s,b=[place(load9(p,v),0,1.292,0,flip=g,scale=sc) for v,g in (('front',1),('side',-1),('back',-1))]
        hb=(lambda r:(r[-1]-r[0])*sc)(np.where(f.m.any(1))[0]); tube(O,'belt',np.linspace(1.284,1.292-hb,24),f,s,b,beltW,na=60,ex=2.5,deep=.002,gap=.006,th=.005)
    # ── shoulder ──
    p=S('01'); H=by(.285,.318)*C.get('sh',1); top=by(1.690,1.708)+C.get('shy',0); f,s,b=place(load9(p,'front'),.20,top,top-H),place(load9(p,'outside'),.20,top,top-H,flip=-1),place(load9(p,'back'),.20,top,top-H,flip=-1)
    tube(O,'shoulder',np.r_[top-.001,top-.004,np.linspace(top-.010,top-H,32)],f,s,b,lambda x,y,z:{'spine_03':.22,'half_l':.78},na=44,ex=2.1,cx=by(.250,.252)+C.get('shx',0),cz=-.004,wid=by(.95,1.00)*C.get('shw',1),dep=by(.90,1.00)*C.get('shd',1),inner='edge',pair=True,hold=(0,H*C.get('shh',.236)),deep=.004,cap=C.get('shcap',True),th=.006,seam=50)
    # ── upper arm and elbow ── drawn lying along; stood on end
    p=S('02'); ax9=.253; el=1.2726; Ln=.292; top=el+.85*Ln
    pick=lambda v,t:load9(p,v,t); f,s,b=place(pick('front',-1),.17,top,top-Ln),place(pick('outside',-1),.17,top,top-Ln,flip=-1),place(pick('back',1),.17,top,top-Ln,flip=-1)
    def sym(lim):   # the flap that hangs from the elbow is left off: as far out as it goes on the good side
        def g(ts,R):
            m=np.median((R[:,0]+R[:,1])[:len(ts)//2])/2; r=np.minimum(R[:,1]-m,lim); q=np.minimum(m-R[:,0],r*1.05); R[:,0]=m-q; R[:,1]=m+r; mz=np.median((R[:,2]+R[:,3])[:len(ts)//2])/2; e=np.minimum(np.minimum(R[:,3]-mz,mz-R[:,2]),lim); R[:,2]=mz-e; R[:,3]=mz+e; return R
        return g
    uW=lambda x,y,z:(lambda e:{'upperarm_l':1-e*.5,'lowerarm_l':e*.5+1e-5})(sm((el+.055-y)/.03))
    tube(O,'upperarm',np.arange(top-Ln,top,st)[::-1],f,s,b,uW,na=36,cx=ax9-.0,wid=by(1.24,1.52),dep=by(1.24,1.52),mid=True,spans=sym(.082),pair=True,deep=.004,hold=(.025,.02),th=.005)
    # ── forearm, and the plate on the back of his hand ──
    p=S('03'); top=1.222; full=.415; f,s,b=place(pick('front',-1),.17,top,top-full),place(pick('outside',-1),.17,top,top-full,flip=-1),place(pick('back',1),.17,top,top-full,flip=-1); bot=top-.222
    tube(O,'forearm',np.arange(bot,top,st)[::-1],f,s,b,lambda x,y,z:{'lowerarm_l':1.},na=36,cx=.260,cz=.012,wid=by(1.,1.20),dep=by(1.,1.20),mid=True,spans=sym(.074),pair=True,deep=.004,hold=(.03,.0),th=.005)
    a=load9(p,'outside'); a=np.ascontiguousarray(np.rot90(a,-1)); hm,_=cutout(a); q8=np.where(hm.any(1))[0]; k8=(q8[-1]-q8[0])/full; y8=lambda t:int(q8[0]+(top-t)*k8); f8=a.astype(np.float32)/255; brown=((f8[...,2]-f8[...,0])/(f8.max(2)+1e-3)>.40)&(f8.max(2)<.60); hm=(hm*(~brown)).astype(np.uint8); hm[:y8(top-.500*full)]=0; hm[y8(top-.765*full):]=0; hm=cv2.morphologyEx(hm,cv2.MORPH_OPEN,np.ones((9,9),np.uint8)); n,l,st9,_=cv2.connectedComponentsWithStats(hm); hm=(l==1+np.argmax(st9[1:,4])).astype(np.uint8); hm=cv2.morphologyEx(hm,cv2.MORPH_CLOSE,np.ones((25,25),np.uint8)); c8=np.where(hm.any(0))[0]
    sheet(O,'handplate',Pic(a,hm,0*hm,[[-k8,0,(c8[0]+c8[-1])/2],[0,-k8,q8[0]+k8*top]]),lambda h,t:.309-.10*(1.0-t),span=0,W=lambda x,y,z:{'hand_l':1.},z0=.028,bend=.055,th=.004,grid=(18,16))
    # ── hip plate: a curved sheet over the outside of his hip ──
    p=S('06'); top,bot=1.175,.765; f=place(load9(p,'outside'),0,top,bot,flip=-1); hW=lambda x,y,z:{'pelvis':.45,'thigh_l':.55}
    if C.get('hips'):
        for n9,(v9,rot,out9,t0,t1) in enumerate(C['hips']): f=place(load9(p,v9),.17,t0,t1,flip=-1 if v9=='outside' else 1); f=f if v9=='outside' else Pic(f.a[:,::-1].copy(),f.m[:,::-1].copy(),0*f.m,[[f.A[0,0],0,1023-f.A[0,2]],f.A[1]]); f=Pic(f.a,f.m,0*f.m,f.A); sheet(O,'hipplate'+str(n9),f,lambda h,t:by(.192,.218)+out9+.16*(1.20-t),span=0,W=hW,z0=.006,bend=by(.165,.19),rot=rot)
    else: sheet(O,'hipplate',f,lambda h,t:by(.215,.242)+.10*(1.175-t),span=.62,W=hW,z0=.006)
    # ── thigh and knee, shin, boot ──
    p=S('07'); top=.985; Hh=.435; f,s,b=place(load9(p,'front'),.20,top,top-Hh),place(load9(p,'outside'),.20,top,top-Hh,flip=-1),place(load9(p,'back'),.22,top,top-Hh,flip=-1)
    def noskew(ts,R): return R
    tube(O,'thigh',np.arange(top-Hh,top,st)[::-1],f,s,b,lambda x,y,z:(lambda k:{'thigh_l':1-k*.5,'calf_l':k*.5+1e-5})(sm((.735-y)/.03)),na=36,cx=.108,cz=.010,wid=by(1.04,1.24),dep=by(1.,1.20),pair=True,hold=(.03,.075),deep=.004,th=.005,seam=48,mid=True,spans=strapless(.012))
    p=S('08'); top=.612; Hh=.447; f,s,b=place(load9(p,'front'),.20,top,top-Hh),place(load9(p,'outside'),.20,top,top-Hh,flip=-1),place(load9(p,'back'),.22,top,top-Hh,flip=-1)
    tube(O,'shin',np.arange(top-Hh,top,st)[::-1],f,s,b,lambda x,y,z:{'calf_l':1.},na=36,cx=.105,cz=by(0,-.004),wid=by(1.08,1.30),dep=by(1.12,1.34),pair=True,hold=(.045,.035),deep=.004,th=.005,seam=48,mid=True,spans=strapless(.010))
    if C.get('cowl'): cowl(O,S('15'))
    boot(O,S('09')); helm(O,S('10'),S('11'),C); O.ch['uhead']=(O.ch['uhead']*.45).astype(np.uint8); gear(O,S('12')); (halo(O,S('16'),C['halo']) if C.get('halo') else None)
    return O
beltW=lambda x,y,z:(lambda k:{'pelvis':1-k*.35,'thigh_l':k*.35*sm(.5+x/.2)+1e-5,'thigh_r':k*.35*sm(.5-x/.2)+1e-5})(sm((1.20-y)/.15))
def hoop(O,p,width,top,h):   # straighten the curve it's drawn with, and leave off the far side of the hoop
    P9={}
    for v,g in (('front',1),('back',-1),('side',-1)):
        a=load9(p,v); m,_=cutout(a); c=np.where(m.sum(0)>20)[0]; bot=np.array([np.where(m[:,x])[0].max() for x in range(c[0],c[-1]+1)],float); xs=np.arange(c[0],c[-1]+1); xc,W=(c[0]+c[-1])/2,(c[-1]-c[0])/2+1; q=np.sqrt(np.maximum(0,1-((xs-xc)/W)**2)); ok=(np.abs(xs-xc)<W*.93); f8=a.astype(int); 
        for _ in range(6): B1,A1=np.polyfit(q[ok],bot[ok],1); e=bot-(A1+B1*q); ok=(np.abs(xs-xc)<W*.95)&(np.abs(e)<max(4,np.median(np.abs(e[ok]))*2.2))
        if v=='side': ok=(xs>xc)&(np.abs(xs-xc)<W*.93); B1,A1=np.polyfit(q[ok],bot[ok],1)
        side=[np.ptp(np.where(m[:,int(xc+W*t)])[0]) for t in ((.955,.965,.975) if v=='side' else (.955,.965,.975,-.955,-.965,-.975))]; hB=np.median(side); u,w=np.meshgrid(np.arange(1024,dtype=np.float32),np.arange(1024,dtype=np.float32)); sh=(B1*np.sqrt(np.maximum(0,1-((u-xc)/W)**2))).astype(np.float32); a2=cv2.remap(a,u,w+sh,cv2.INTER_LINEAR); m2=cv2.remap(m,u,w+sh,cv2.INTER_NEAREST); f8=a2.astype(int); gold=((f8[...,2]>120)&(f8[...,2]-f8[...,0]>50)); lim=A1-hB
        if v=='back': gold[:]=False
        m2=np.where((w<lim)&~gold,0,m2).astype(np.uint8); m2=cv2.morphologyEx(m2,cv2.MORPH_OPEN,np.ones((5,5),np.uint8)); k=2*W/width if v!='side' else hB/h; kv=hB/h; P9[v]=Pic(a2,m2,0*m2,[[g*k,0,xc],[0,-kv,A1+kv*(top-h)]])
    w0,d0=width/2,width/2*.80
    tube(O,'belt',np.linspace(top+.018,top-h-.075,26),P9['front'],P9['side'],P9['back'],beltW,na=60,ex=2.5,deep=.002,gap=.006,th=.005,spans=lambda ts,R:np.tile([[-w0,w0,-P9['side'].m.any(0).sum()/2/P9['side'].k,P9['side'].m.any(0).sum()/2/P9['side'].k]],(len(ts),1)),dep=d0/(P9['side'].m.any(0).sum()/2/P9['side'].k))
CFG=dict(azure=dict(cowl=True),glory=dict(hoop=(1.262,.072),sh=.98,shy=-.004,shx=.020,shw=1.06,shd=1.05,shh=.22,shcap=False,face=.105,hips=(('outside',-.25,.012,1.205,.775),('front',.78,.004,1.205,.795)),crest=dict(H=.325,low=1.862,z=.045,full=.034),halo=dict(R=.142,y=1.905,z=-.158),flaps=False,panels=((1.262,.665),(1.262,.80))))
def strapless(r):   # buckles standing off behind don't count as the plate's depth
    def g(ts,R): m=np.median(R[:,2]); R[:,2]=np.maximum(R[:,2],gaussian_filter1d(np.minimum.accumulate(R[:,2]*0+np.percentile(R[:,2],70)),1)-r); return R
    return g
def sheet(O,name,f,rad,span,W,z0=0,th=.006,ppm=700,bend=.20,grid=(34,24),rot=0.):   # a flat picture bent round him: across it is round his side
    r=np.where(f.m.any(1))[0]; c=np.where(f.m.any(0))[0]; a0=(r[0]-f.A[1,2])/f.A[1,1]; a1=(r[-1]-f.A[1,2])/f.A[1,1]; hw=(c[-1]-c[0])/2/f.k; nv,nu=grid; T,Hh=np.meshgrid(np.linspace(a0,a1,nv),np.linspace(-hw,hw,nu),indexing='ij'); cw,ch=int(2*hw*ppm),int((a0-a1)*ppm); t9,h9=np.meshgrid(np.linspace(a0,a1,ch),np.linspace(-hw,hw,cw),indexing='ij'); paint,H,B.BUMP[name]=B.shape(f.get(h9,t9).clip(0,255).astype(np.uint8),ppm,.003,ring=False); O.ch[name]=paint; ds=cv2.GaussianBlur(f.dist(h9,t9).astype(np.float32),(0,0),1.2); u9,v9=np.meshgrid(np.linspace(0,cw-1,nu).astype(np.float32),np.linspace(0,ch-1,nv).astype(np.float32)); S=cv2.remap(ds,u9,v9,cv2.INTER_LINEAR); H=cv2.remap(cv2.GaussianBlur(H.astype(np.float32),(0,0),3),u9,v9,cv2.INTER_LINEAR)
    R9=rad(Hh,T); ang=Hh/bend+rot; V=np.dstack([(R9-bend)*np.cos(rot)+bend*np.cos(ang),T,z0+(R9-bend)*np.sin(rot)+bend*np.sin(ang)]); N=np.dstack([np.cos(ang),0*T+.10,np.sin(ang)]); N/=np.linalg.norm(N,axis=2,keepdims=True); V=V+N*H[...,None]; I=[]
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
def boot(O,p):
    o=load9(p,'outside'); m,ins=cutout(o,.16); r=np.where(m.any(1))[0]; c=np.where(m.any(0))[0]; toe,heel=.250,-.100; k=(c[-1]-c[0])/(toe-heel); side=Pic(o,m,ins,[[-k,0,c[0]+k*toe],[0,-k,r[-1]]]); topy=(r[-1]-r[0])/k; f=place(load9(p,'front'),.13,topy*.985,.0); t=load9(p,'top'); tm,ti=cutout(t,.16); r2=np.where(tm.any(1))[0]; c2=np.where(tm.any(0))[0]; k2=(r2[-1]-r2[0])/(toe-heel); tp=Pic(t,tm,ti,[[k2,0,(c2[0]+c2[-1])/2],[0,k2,r2[0]-k2*heel]])   # t here is how far forward
    # the shoe itself: rings from heel to toe
    zs=np.r_[heel+.001,heel+.006,np.linspace(heel+.018,toe-.012,32),toe-.003]; hs=[]; ws=[]
    for z in zs:
        col=side.grab(side.m*255,np.full((1,400),z),np.linspace(0,.30,400)[None])[0]>127; i=np.where(col)[0]; hs.append(i[-1]/399*.30 if len(i) else .02); q=np.linspace(-.1,.1,400); row=tp.grab(tp.m*255,q[None],np.full((1,400),z))[0]>127; i=np.where(row)[0]; ws.append((q[i[-1]]-q[i[0]])/2 if len(i) else .02)
    shaft=.108; hs=np.minimum(np.array(hs),np.interp(zs,[heel,-.03,.05,.09],[shaft,shaft+.01,shaft+.012,.3])); hs=gaussian_filter1d(hs,.8,mode='nearest'); ws=np.maximum(gaussian_filter1d(np.array(ws),1.0,mode='nearest'),.012); na=28; e=2/2.5; A=np.arange(na+1)/na*2*np.pi-np.pi; X=ws[:,None]*np.sign(np.sin(A))*np.abs(np.sin(A))**e; Y=np.where(np.cos(A)>0,.012+(hs[:,None]-.012)*np.abs(np.cos(A))**e,.012-.010*np.abs(np.cos(A))**e); Z=np.repeat(zs[:,None],na+1,1); V=np.dstack([X,Y,Z]); cw,ch=420,330; mp=lambda q:cv2.remap(q.astype(np.float32),*np.meshgrid(np.linspace(0,na,cw).astype(np.float32),np.linspace(0,len(zs)-1,ch).astype(np.float32)),cv2.INTER_LINEAR)
    x,y,z=mp(X),mp(Y),mp(Z); th=mp(np.tile(A,(len(zs),1))); up=np.clip((np.radians(48)-np.abs(th))/.06+.5,0,1); col=tp.get(x*.96,np.clip(z,heel+.006,toe-.006))*up[...,None]+side.get(np.clip(z,heel+.006,toe-.006),np.maximum(y,.006)*.97)*(1-up)[...,None]; paint,H,B.BUMP['boot']=B.shape(col.clip(0,255).astype(np.uint8),620,.003,even=.3); O.ch['boot']=paint
    du=np.gradient(V,axis=1); du[:,0]=du[:,-1]=V[:,1]-V[:,-2]; N=np.cross(np.gradient(V,axis=0),du); N/=np.linalg.norm(N,axis=2,keepdims=True)+1e-9; N*=np.sign(np.mean(np.sum(N*(V-V.mean(1,keepdims=True)),2))); u9,v9=np.meshgrid(np.linspace(0,cw-1,na+1).astype(np.float32),np.linspace(0,ch-1,len(zs)).astype(np.float32)); V=V+N*cv2.remap(cv2.GaussianBlur(H.astype(np.float32),(0,0),4),u9,v9,cv2.INTER_LINEAR)[...,None]; V[...,0]+=.107; I=[]; q=na+1; n=len(zs)
    for j in range(n-1):
        for i in range(na): a=j*q+i; I+=[(a,a+1,a+q+1),(a,a+q+1,a+q)]
    P=V.reshape(-1,3); I=np.array(I); g=np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]); I=I[:,::-1] if np.sum(g*N.reshape(-1,3)[I[:,0]])<0 else I; uv=[(i/na,j/(n-1)) for j in range(n) for i in range(q)]; VV=P.tolist(); NN=N.reshape(-1,3).tolist(); I=I.tolist()
    for end,d in ((0,-1),(n-1,1)):
        c=V[end,:-1].mean(0); kk=len(VV); VV.append(c.tolist()); NN.append([0,0,d]); uv.append((.5,0 if end==0 else 1))
        for i in range(na): a=end*q+i; s=np.cross(V[end,i]-c,V[end,i+1]-c)[2]*d; I.append([kk,a,a+1] if s>0 else [kk,a+1,a])
    O.put(VV,NN,uv,I,lambda x,y,z:{'foot_l':1.},'boot',True)
    # its shaft, open at the top
    zc=np.mean(side.span(topy*.80)); sh=lambda ts,R:R; tube(O,'shaft',np.arange(.090,topy-.002,.0095)[::-1],f,Pic(o,m*(np.arange(1024)[:,None]<r[-1]-k*.085),ins,side.A),f,lambda x,y,z:{'foot_l':.6,'calf_l':.4},na=30,cx=.107,cz=0,pair=True,deep=.003,hold=(.03,0),th=.005,spans=lambda ts,R:np.c_[R[:,0],R[:,1],np.maximum(R[:,2],-.12),np.minimum(R[:,3],np.interp(ts,[.09,.13,.26],[.075,.062,.075]))])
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
def gear(O,p):   # his sword and its scabbard: grip at 0, the point up +y, the edges along z, as the game holds them
    O.G={}
    for n,f,lo,hi,th in (('sword','sword-side',-.150,.935,.0125),('scab','scabbard-side',.070,1.030,.021)):
        f=f if os.path.exists(SRC+p+'/'+f+'.png') else f[:-5]; a=load9(p,f); m,_=cutout(a); r=np.where(m.any(1))[0]; c=np.where(m.any(0))[0]; k=(r[-1]-r[0])/(hi-lo); v=type('V',(),{})(); v.f=fill(a,m).astype(np.float32); v.s=1/k; v.cx=(c[0]+c[-1])/2; v.fy=r[0]-k*0+0.; X9=Out({}); got=[]
        def add(V,N,uv,I,W,ch): b=len(O.P); O.P+=list(np.asarray(V)); O.N+=list(np.asarray(N)); O.U+=[(ch,u,w) for u,w in uv]; O.S+=[[0,0,0,0]]*len(V); O.W+=[[1,0,0,0]]*len(V); got.extend((np.asarray(I)+b).ravel().tolist()); O.n+=len(V)
        X9.add=add; relief(X9,O.ch,n,v,m,lambda X,Y,t,s:(np.c_[t,lo-Y,X],np.tile([s*1.,0,0],(len(X),1))),lambda x,y,z:{},step=9,thick=th,maxw=760); O.G[n]=got
def helm(O,p,pl,C={}):
    f0,s0,b0=load9(p,'front'),load9(p,'side'),load9(p,'back'); chin,crown=1.668,2.018; f=place(f0,.085,crown,chin,big=500); 
    # the side view is measured by the socket for the plume and the chin, like the front; the back by its dome
    s=place(s0,.085,crown,chin,flip=-1,big=500); b=place(b0,0,crown,1.735,flip=-1); dome=1.985; sx=lambda P,t:P.span(t,0)
    ts=np.r_[dome-.0008,dome-.003,dome-.007,np.arange(chin,dome-.012,.0082)[::-1]]; zc=np.mean(s.span(1.86)); 
    s.A[0]=[s.A[0,0],0,s.A[0,2]+s.A[0,0]*zc]
    def sp(ts,R):   # a true dome over the top (the plume's socket is put on after), his jaw as wide as his cheeks, the roundels not counted in his width
        w0=np.median([(lambda r:(r[1]-r[0])/2)(f.span(t)) for t in np.arange(1.78,1.81,.005)]); eq=1.875; out=[]
        for t in ts:
            k=np.sqrt(max(0,1-((t-eq)/(dome-eq))**2)) if t>eq else 1; a=s.span(max(t,1.735)) or (-.1,.1); fr=(s.span(t,.09) or a)[1]; w=min(w0,.112)*(k if t>eq else np.interp(t,[1.66,1.75,eq],[.93,.97,1])); m=s.span(eq); out.append([-w,w,min(m[0]*k,-.002) if t>eq else max(a[0],m[0]*1.12),max(m[1]*k,.002) if t>eq else fr])
        return np.array(out)
    HR=tube(O,'helm',ts,f,s,b,lambda x,y,z:{'Head':1.},na=76,ex=2.25,spans=sp,cap=True,deep=.004,th=.007,seam=62,ppm=820,sig=1.2,cz=zc,even=.2,inset=.95,face=C.get('face',0))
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

def cloths(O,set_,C={}):   # skirt and cape: on nets that swing (Web/forge/cloth.js)
    soft=dict(P=[],N=[],U=[],I=[],K=[]); nets=[]
    def cloth(name,a,m,kind,at,panel,step,maxw,ok=None):
        V,D,ne,d=tri(m,step); x0,y0=np.maximum(np.floor(V.min(0))-2,0); x1,y1=np.ceil(V.max(0))+3; k=min(1,maxw/max(x1-x0,y1-y0)); f=fill(a,m); O.ch[name]=cv2.resize(f[int(y0):int(y1),int(x0):int(x1)],None,fx=k,fy=k,interpolation=cv2.INTER_AREA); uv=(V-[x0,y0])/[x1-x0,y1-y0]; S,Nn=at(V[:,0],V[:,1]); b=len(soft['P']); n=len(V)
        for off,s in ((.003,1),(-.003,-1)): soft['P']+=(S+Nn*off).tolist(); soft['N']+=(Nn*s).tolist(); soft['U']+=[(name,x,y) for x,y in uv]; soft['K']+=[kind]*n
        p=S[D]; g=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]); s=np.sum(g*Nn[D[:,0]])>0; A=D if s else D[:,::-1]; soft['I']+=(A+b).ravel().tolist()+(A[:,::-1]+b+n).ravel().tolist(); nets.append(panel)
    p=folder(set_,'14'); top,bot=1.262,.600
    for i9,(v,f) in enumerate((('front',1),('back',-1))):   # the long middle panel, between its two gold edges
        top,bot=C.get('panels',((1.262,.600),)*2)[i9]
        a=load9(p,v); m,_=cutout(a); r=np.where(m.any(1))[0]; c=np.where(m.any(0))[0]; k=(r[-1]-r[0])/(top-bot); cx=(c[0]+c[-1])/2; Y=lambda y:r[0]+(top-y)*k
        q=PANEL; poly=np.array([[cx-q[0]*k,Y(top)],[cx+q[0]*k,Y(top)],[cx+q[1]*k,Y(q[2])],[cx+q[1]*k,Y(bot-.01)],[cx-q[1]*k,Y(bot-.01)],[cx-q[1]*k,Y(q[2])]]).round().astype(np.int32); pm=np.zeros_like(m); cv2.fillPoly(pm,[poly],1); pm=pm*m if C.get('flaps',True) else m; PB=PANEL if C.get('flaps',True) else ((c[-1]-c[0])/2/k*.80,(c[-1]-c[0])/2/k,bot+.12)
        def at(u,w,f=f): x=(u-cx)/k; y=top-(w-r[0])/k; z=by(.150,.168)+.080*sm((1.24-y)/.40)+.03*np.clip((.80-y)/.2,0,1)-.75*x*x; n=np.c_[1.5*x,0*x,np.ones_like(x)*f]; n/=np.linalg.norm(n,axis=1,keepdims=True); return np.c_[x*f if f<0 else x,y-L,f*z],n
        g=[]
        for t in np.linspace(0,1,8): y=mix(top,bot,t); hw=np.interp(y,[PB[2],top],[PB[1],PB[0]]); s=np.linspace(-1,1,5)*hw; g.append(at(cx+s*k,np.full(5,Y(y)))[0].round(4).tolist())
        cloth('skirt'+v[0],a,pm,'skirt',at,dict(kind='skirt',side=f,bone='pelvis',pin=2,nu=4,nv=7,pad=.03,g=g),26,420)
    # the flaps at his sides, from the side view: blue behind, steel-lined
    top=1.262; a=load9(p,'side'); m,_=cutout(a); r=np.where(m.any(1))[0]; c=np.where(m.any(0))[0]; k=(r[-1]-r[0])/(top-.655); xm=(c[0]+c[-1])/2
    for q in (1,-1) if C.get('flaps',True) else ():
        pm=m.copy(); pm[:, :int(xm-.02*k)]*=1
        def at(u,w,q=q):   # round his side: ahead on the left of the picture
            y=top-(w-r[0])/k; t=np.clip((top-y)/(top-.655),0,1); mid=xm; hw=np.interp(t,[0,1],by(np.array([.155,.270]),np.array([.165,.275]))); s=np.clip((mid-(u))/k/hw,-1.1,1.1); an=s*1.02+(-.08); R=mix(by(.175,.200),by(.262,.290),sm(t*1.3)); return np.c_[q*(R*np.cos(an)+.012),y-L,R*np.sin(an)*.92-.0],(lambda n:n/np.linalg.norm(n,axis=1,keepdims=True))(np.c_[q*np.cos(an),0*an+.15,np.sin(an)])
        g=[]
        for t in np.linspace(0,1,8): hw=np.interp(t,[0,1],by(np.array([.155,.270]),np.array([.165,.275]))); y=mix(top,.655,t); g.append(at(xm-np.linspace(-1,1,6)*hw*k,np.full(6,r[0]+(top-y)*k))[0].round(4).tolist())
        cloth('flap'+'rl'[q>0],a,pm,'flap'+'rl'[q>0],at,dict(kind='flap'+'rl'[q>0],side=0,bone='pelvis',pin=2,nu=5,nv=7,pad=.03,g=g),26,460)
    a=load9(folder(set_,'15'),'flat'); m,_=cutout(a); r=np.where(m.any(1))[0]; c=np.where(m.any(0))[0]; top,yb=1.690,.27; k=(r[-1]-r[0])/(top-yb); cx=(c[0]+c[-1])/2; hwf=lambda y:np.interp((top-y)/(top-yb),np.linspace(0,1,12),[max(.06,(lambda q:(q[-1]-q[0])/2/k if len(q) else .1)(np.where(m[int(np.clip(r[0]+t*(r[-1]-r[0]),r[0]+4,r[-1]-30))])[0])) for t in np.linspace(0,1,12)])
    def at(u,w): X=(u-cx)/k; y=top-(w-r[0])/k; hw=np.maximum(hwf(y),.17); x=np.clip(X/hw,-1.2,1.2); an=x*.95; back=np.interp(y,[.3,1.0,1.25,1.40,1.50,1.58,1.66,1.74],by(np.array([.33,.275,.215,.215,.205,.180,.140,.12]),np.array([.34,.295,.248,.248,.236,.206,.156,.13]))); lim=np.interp(y,[.3,1.2,1.5],by(np.array([.43,.33,.235]),np.array([.46,.365,.275]))); XX=np.sin(an)/np.sin(.95)*np.minimum(hw,lim)*np.where(hwf(y)<.17,1,1); z=-back+mix(.12,.075,sm((top-y)/.45))*x*x*1.15; n=np.c_[np.sin(an)*.8,0*x+.1,-np.cos(an)]; n/=np.linalg.norm(n,axis=1,keepdims=True); return np.c_[XX,y-L,z],n
    g=[]
    for t in np.linspace(0,1,16): y=mix(top,yb,t); hw=max(float(hwf(y)),.17); g.append(at(cx+np.linspace(-1,1,9)*hw*k,np.full(9,r[0]+(top-y)*k))[0].round(4).tolist())
    cloth('cape',a,m,'cape',at,dict(kind='cape',side=-1,bone='spine_03',pin=2,nu=8,nv=15,pad=.042,fur=0,g=g),26,620)
    return soft,nets
PANEL=(.105,.155,.70)
BROAD=dict(arm=.034,leg=.014)
GLOVE=dict(glory=np.array([176,176,182]))

if __name__=='__main__':
    out=sys.argv[1]
    for a in sys.argv[2:]:
        set_,key=a.split(':'); CACHE.clear(); C=CFG.get(key,{}); K9=0.; O=luminar(set_,key); soft,nets=cloths(O,set_,C); chart=dict(O.ch); bump=dict(B.BUMP); K9=1.; O2=luminar(set_,key); s2,n2=cloths(O2,set_,C); print('  rims turned the other way:',sum(a!=b for a,b in zip(O.I,O2.I))//3); assert O2.n==O.n and len(O2.I)==len(O.I) and len(s2['P'])==len(soft['P']),(O.n,O2.n); B.BUMP.clear(); B.BUMP.update(bump); O.P2=O2.P; soft['P2']=s2['P']
        J,atlas,bat=pack(O,chart,soft,nets,GLOVE.get(key,np.array([96,62,44])),key,more=dict(broad=BROAD,nets2=[n['g'] for n in n2])); write(out,key,J,atlas,bat); import collections; print(collections.Counter(u[0] for u in O.U))
