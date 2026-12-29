# Zak's painted liveries, wrapped round the knight's bones. For each one: his front, side and back (T-pose, no cape), helmet front and side, and the cape on its own.
#   LIVERIES=<the unpacked zip>  python3 measure.py ; python3 build.py ../../../Web/forge/wraps [key,key]
# Each part of him (head, trunk, hip plates, legs, shoes, arms) is a tube as wide and deep as his silhouettes; the paint is laid on it from whichever picture faces
# it best; plumes, antlers, horns and wings are cut out and given some thickness; the tabard and cape go on nets that swing (Web/forge/cloth.js). All of it is then
# brought from the pose in the pictures to the pose his bones were made in. P: what was read off each picture by eye.
import base64, sys, json, pickle; from meas import *; from scipy.spatial import Delaunay; from scipy.ndimage import gaussian_filter1d
KJ=json.loads(open(''+os.path.dirname(os.path.abspath(__file__))+'/../../../Web/surf/knight.js').read().split('=',1)[1].rstrip().rstrip(';'))['joints']; AT={j['n']:np.array(j['at'],float) for j in KJ}; JN={j['n']:k for k,j in enumerate(KJ)}
LEG=1.17; L=.792*(LEG-1); PPM=440
#        front apron: left/right at the top, left/right at the corners, corner y, tip y, top y;  back the same (or None);  bottom of the hip plates; head: half width, top, bottom, back, front, cap?, what stands off it (F from the front view, S from the side)
P=dict(
 azure=([-.11,.11,-.145,.135,.655,.585,1.13],[-.11,.11,-.155,.14,.66,.585,1.13],.66,[.106,1.99,1.70,-.045,.215,1,'S']),
 crimson=([-.115,.085,-.14,.155,.67,.585,1.21],None,.84,[.125,1.99,1.69,-.06,.195,1,'S']),
 forest=([-.11,.12,-.16,.17,.66,.60,1.20],[-.12,.12,-.17,.155,.655,.60,1.20],.80,[.150,1.99,1.53,-.11,.175,1,'F']),
 sable=([-.135,.105,-.155,.125,.72,.64,1.19],[-.115,.10,-.13,.115,.815,.745,1.21],.83,[.175,2.025,1.59,-.16,.18,0,'']),
 argent=([-.115,.115,-.145,.14,.66,.59,1.20],[-.12,.12,-.14,.145,.70,.59,1.20],.82,[.106,1.965,1.645,-.055,.22,1,'F']),
 gilt=([-.105,.12,-.155,.155,.64,.555,1.20],[-.13,.125,-.18,.175,.64,.53,1.20],.85,[.108,1.94,1.63,-.025,.23,1,'F']),
 stormward=([-.095,.095,-.115,.125,.67,.605,1.20],[-.11,.10,-.13,.125,.66,.58,1.20],.85,[.106,1.94,1.65,-.09,.18,1,'F']),
 fallen=([-.115,.115,-.15,.145,.67,.60,1.21],[-.115,.11,-.14,.135,.67,.60,1.21],.80,[.110,1.985,1.66,-.01,.25,1,'F']),
 champion=([-.105,.10,-.12,.13,.90,.81,1.17],[-.085,.08,-.10,.095,.90,.83,1.17],.81,[.105,1.97,1.63,-.065,.25,1,'FS']),
 ranger=([-.11,.10,-.115,.11,.86,.80,1.17],[-.11,.10,-.115,.105,.88,.83,1.17],.845,[.165,1.97,1.53,-.13,.215,0,'']),
 deepwater=([-.11,.11,-.14,.145,.59,.49,1.20],[-.115,.115,-.15,.145,.55,.44,1.20],.87,[.103,1.98,1.70,None,None,1,'FS']),
 gideon=([-.105,.10,-.155,.135,.64,.535,1.195],[-.105,.10,-.14,.14,.64,.525,1.195],.86,[.106,1.955,1.675,None,None,1,'S']),
 wyrm=([-.105,.11,-.145,.14,.62,.505,1.20],[-.11,.12,-.14,.145,.64,.52,1.20],.80,[.105,1.96,1.59,-.02,.28,1,'FS']),
 guardian=([-.125,.145,-.18,.175,.615,.535,1.17],[-.145,.15,-.175,.165,.615,.535,1.17],.78,[.145,1.975,1.59,None,None,0,'F']),
 winter=([-.10,.10,-.15,.155,.66,.56,1.225],[-.12,.11,-.16,.155,.66,.55,1.225],.84,[.180,2.00,1.645,None,None,0,'F']),
 robby=([-.11,.11,-.185,.17,.61,.525,1.21],[-.135,.135,-.185,.19,.60,.505,1.21],.80,[.110,1.985,1.70,-.075,.175,1,'FS']),
 glory=([-.094,.096,-.117,.12,.745,.66,1.19],[-.093,.098,-.108,.105,.88,.83,1.21],.83,[.100,1.935,1.645,-.05,.175,1,'FS']))
# how far back from the front of his helmet the eye slit reaches in the side view: ahead of there he's painted from the front view alone, behind it from the side view
EYE=dict(azure=.09,crimson=.10,forest=.085,sable=.105,argent=.11,gilt=.11,stormward=.10,fallen=.14,champion=.13,ranger=.115,deepwater=.085,gideon=.13,wyrm=.14,guardian=.115,winter=.165,robby=.09,glory=.115)
# his belt or sash: its top and bottom
BELT=dict(azure=(1.275,1.205),crimson=(1.28,1.20),forest=(1.25,1.205),sable=(1.265,1.195),argent=(1.26,1.20),gilt=(1.285,1.205),stormward=(1.26,1.205),fallen=(1.26,1.205),champion=(1.255,1.195),ranger=(1.225,1.165),deepwater=(1.285,1.205),gideon=(1.265,1.195),wyrm=(1.235,1.175),guardian=(1.23,1.165),winter=(1.28,1.225),robby=(1.255,1.20),glory=(1.25,1.19))
SPIKY={'fallen','wyrm','robby','glory'}   # these have horns on their shoulders
CAPED={'forest','gilt','deepwater'}   # these are drawn with their mantle or shoulder cloth on: it's painted on him
sm=lambda v:(lambda t:t*t*(3-2*t))(np.clip(v,0,1)); mix=lambda a,b,t:a+(b-a)*t

def fill(a,m):   # carry his colours out past his edge, so nothing of the background is ever picked up
    e=cv2.erode(m,np.ones((3,3),np.uint8)); _,lab=cv2.distanceTransformWithLabels(1-e,cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL); ys,xs=np.where(e>0); t=np.zeros((lab.max()+1,2),int); t[lab[ys,xs]]=np.c_[ys,xs]; q=t[lab]; return a[q[...,0],q[...,1]]
class View:
    def __init__(s,f): s.a,s.m,s.cx,s.fy,s.s=f; s.a=np.ascontiguousarray(s.a); s.m=np.ascontiguousarray(s.m); s.f=fill(s.a,s.m).astype(np.float32); s.f=np.ascontiguousarray(s.f)
    def px(s,x,y): return (s.cx+np.asarray(x)/s.s).astype(np.float32),(s.fy-np.asarray(y)/s.s).astype(np.float32)
    def get(s,x,y): u,v=s.px(x,y); x9,y9=np.broadcast_arrays(u,v); return cv2.remap(s.f,x9.copy(),y9.copy(),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE)
    def run(s,y,x=None):   # the stretch of him at this height (that holds x)
        r=np.where(s.m[int(np.clip(s.fy-y/s.s,0,1023))])[0]
        if not len(r): return None
        if x is None: return (r[0]-s.cx)*s.s,(r[-1]+1-s.cx)*s.s
        k=int(np.clip(s.cx+x/s.s,0,1023)); row=s.m[int(np.clip(s.fy-y/s.s,0,1023))]
        if not row[k]: d=np.argmin(abs(r-k)); k=r[d]
        a=b=k
        while a>0 and row[a-1]: a-=1
        while b<1023 and row[b+1]: b+=1
        return (a-s.cx)*s.s,(b+1-s.cx)*s.s
    def col(s,x,y):
        c=s.m[:,int(np.clip(s.cx+x/s.s,0,1023))]; k=int(s.fy-y/s.s)
        if not c[k]: r=np.where(c)[0]; 
        if not c[k]: 
            if not len(r): return None
            k=r[np.argmin(abs(r-k))]
        a=b=k
        while a>0 and c[a-1]: a-=1
        while b<1023 and c[b+1]: b+=1
        return (s.fy-(b+1))*s.s,(s.fy-a)*s.s

# ── his pose in the pictures: arms straight out, legs apart; each bone's way there from the pose he was made in ──
def T_(v): M=np.eye(4); M[:3,3]=v; return M
def Rz(a): c,s=np.cos(a),np.sin(a); M=np.eye(4); M[:2,:2]=[[c,-s],[s,c]]; return M
def pose(ph):
    M={}; up=T_([0,L,0]); 
    for n in AT: M[n]=up
    for q,s in (('l',1),('r',-1)):
        S=AT['upperarm_'+q]; f=lambda a:up@T_(S)@Rz(a*s)@T_(-S)
        M['half_'+q]=f(np.pi/4)
        for n in ('upperarm_','lowerarm_','hand_'): M[n+q]=f(np.pi/2)
        H=AT['thigh_'+q]; K=np.eye(4); K[1,1]=LEG; G=up@T_(H)@Rz(ph*s)@K@T_(-H); M['thigh_'+q]=M['calf_'+q]=G; F=AT['foot_'+q]; M['foot_'+q]=T_((G@np.r_[F,1])[:3])@T_(-F)
    return M

class Out:
    def __init__(s,M): s.M=M; s.P=[];s.N=[];s.U=[];s.I=[];s.S=[];s.W=[];s.n=0; s.charts=[]
    def add(s,V,N,uv,I,W,chart):   # V, N in the picture's pose; W: list of {bone: share}
        K=[]
        for w in W: k=sorted(w.items(),key=lambda t:-t[1])[:4]; t=sum(a for _,a in k); K.append([(b,a/t) for b,a in k]+[(k[0][0],0.)]*(4-len(k)))
        S=np.array([[JN[b] for b,_ in k] for k in K]); G=np.array([[a for _,a in k] for k in K]); names={v:k for k,v in JN.items()}; MM=np.zeros((max(JN.values())+1,4,4)); 
        for j in np.unique(S): MM[j]=s.M[names[j]]
        A=np.einsum('nk,nkij->nij',G,MM[S]); B=np.linalg.inv(A); s.P+=list(np.einsum('nij,nj->ni',B,np.c_[V,np.ones(len(V))])[:,:3]); q=np.einsum('nji,nj->ni',A[:,:3,:3],np.asarray(N,float)); s.N+=list(q/(np.linalg.norm(q,axis=1,keepdims=True)+1e-9)); s.S+=S.tolist(); s.W+=G.tolist()
        s.U+= [(chart,u,v) for u,v in uv]; s.I+= (np.asarray(I)+s.n).ravel().tolist(); s.n+=len(V)

def tri(m,step,poly=None):   # a cut-out as triangles: its edge, and points inside
    cs,_=cv2.findContours(m,cv2.RETR_CCOMP,cv2.CHAIN_APPROX_NONE); pts=[]; 
    for c in cs:
        c=c[:,0,:].astype(float)
        if len(c)<14: continue
        k=max(6,int(len(c)/step)); g=c[(np.arange(k)*len(c)/k).astype(int)]; pts.append(g)
    if not pts: return None
    edge=np.vstack(pts); d=cv2.distanceTransform(m,cv2.DIST_L2,5); ys,xs=np.mgrid[0:m.shape[0]:step*1.15,0:m.shape[1]:step*1.15]; xs[1::2]+=step*.57; g=np.c_[xs.ravel(),ys.ravel()]; g=g[(g[:,0]<m.shape[1]-1)]; g=g[d[g[:,1].astype(int),g[:,0].astype(int)]>step*.55]; V=np.vstack([edge,g]); D=Delaunay(V).simplices; c=V[D].mean(1).astype(int); big=np.max([np.linalg.norm(V[D[:,i]]-V[D[:,(i+1)%3]],axis=1) for i in range(3)],0); ok=(m[c[:,1],c[:,0]]>0)&(big<step*4.5)
    D=D[ok]; a=V[D]; e1=a[:,1]-a[:,0]; e2=a[:,2]-a[:,0]; w=e1[:,0]*e2[:,1]-e1[:,1]*e2[:,0]; D[w>0]=D[w>0][:,[0,2,1]]; return V,D,len(edge),d[np.clip(V[:,1].astype(int),0,None),np.clip(V[:,0].astype(int),0,None)]

SWEEP=dict(argent=1.15,stormward=1.15,deepwater=.9,wyrm=.8,robby=.6,forest=.45,gilt=0,glory=0,champion=.35)
BUMP={}   # by chart: fine height, and how much of it is metal
REAL=0   # 1: painted from life (Sir Joshua, the cult): its own light and shade is left alone
def shape(c,ppm,deep,ring=True,even=.6):
    if REAL: even=min(even,.15)
    # c: the paint of a part. Gives it back with the drawn-in shading of its rounding taken off (it gets real shading now), with how far each spot is raised or sunk:
    # the black gaps between plates are sunk, the bright trim round them stands proud, and rivets, scales and edges have their own small relief
    f=c.astype(np.float32)/255; h,w=f.shape[:2]; pad=w//3; W_=lambda a:np.concatenate([a[:,-pad:],a,a[:,:pad]],1) if ring else a; B=lambda a,sx,sy=None:cv2.GaussianBlur(W_(a),(0,0),sx,sigmaY=sy or sx)[:,pad:pad+w] if ring else cv2.GaussianBlur(a,(0,0),sx,sigmaY=sy or sx)
    f=np.ascontiguousarray(f); lum=f@np.array([.11,.59,.30],np.float32); mx,mn=f.max(2),f.min(2); sat=(mx-mn)/(mx+1e-4); px=ppm/440.
    if ring and even: low=B(lum,w*.045,max(2.,7*px)); row=B(lum,w*.6,max(2.,7*px)); g=np.clip((row+.05)/(low+.05),.72,1.75)**even; g=1+(g-1)*sm((lum-.08)/.22); f=np.clip(f*g[...,None],0,1); lum=lum*g
    black=sm((.17-lum)/.09)*sm((.62-sat)/.2+sm((.10-lum)/.05)); black=B(black,1.3*px); warm=(f[...,2]-f[...,0])/(mx+1e-4); gold=sm((warm-.38)/.18)*sm((mx-.42)/.18); around=B(gold,26*px); trim=B(gold*sm((.62-around)/.25),1.1*px)
    d1=B(lum,.9*px); d2=B(lum,7*px); fine=np.clip((d1-d2)*2.2,-1,1); H=-deep*black+.0034*trim+.0013*fine
    cloth=sm((sat-.42)/.18)*(1-sm((warm-.30)/.12)*sm((f[...,1]-f[...,0]-.10*mx)/.06)); metal=np.clip((1-cloth)*sm((mx-.20)/.18)*(1-.75*sm((.52-mx)/.16)*sm((warm-.42)/.15)),0,1); metal=B(metal,1.5*px)
    ao=np.clip(1+(H-B(H,6*px))*(15 if REAL else 60),.70,1.05); f=np.clip(f*ao[...,None],0,1); return (f*255).astype(np.uint8),H,np.dstack([np.clip(.5+(H-B(H,9*px))/.010,0,1),metal,np.ones_like(metal)])
def lathe(O,charts,name,rows,na,W,bake,ppm=PPM,ex=2.3,close=(0,0),axis='y',warp=None,deep=.006,even=.6,flat=False):
    # rows: list of (centre 3, half a, half front, half back) with 'a' along x (or up, for an arm); the ring runs from the back, round
    nr=len(rows); A=(np.arange(na+1)/na)*2*np.pi+np.pi; R=np.array([list(r[0])+list(r[1:]) for r in rows]); V=np.zeros((nr,na+1,3))
    sg=lambda t,p:np.sign(t)*np.abs(t)**p
    e=2/ex; 
    for j in range(nr):
        c=R[j,:3]; w,f,b=R[j,3:6]; x=sg(np.sin(A),e)*w; z=sg(np.cos(A),e); z=np.where(z>0,z*f,z*b)
        V[j]=c+(np.c_[x,0*x,z] if axis=='y' else np.c_[0*x,x,z] if axis=='x' else np.c_[x,z,0*x])
    if warp is not None: V=warp(V)
    du=np.gradient(V,axis=1); du[:,0]=du[:,-1]=V[:,1]-V[:,-2]; dv=np.gradient(V,axis=0); N=np.cross(dv,du); N/=np.linalg.norm(N,axis=2,keepdims=True)+1e-9
    mid=V.mean(1,keepdims=True); 
    if np.mean(np.sum(N*(V-mid),2))<0: N=-N; turn=True
    else: turn=False
    # bake
    per=np.linalg.norm(np.diff(V,axis=1),axis=2).sum(1).max(); hgt=np.linalg.norm(np.diff(V[:,::max(1,na//8)],axis=0),axis=2).sum(0).max(); cw,ch=int(np.clip(per*ppm,24,900)),int(np.clip(hgt*ppm,24,700)); mapv=lambda q:cv2.remap(q.astype(np.float32),*np.meshgrid(np.linspace(0,na,cw).astype(np.float32),np.linspace(0,nr-1,ch).astype(np.float32)),cv2.INTER_LINEAR)
    PV=mapv(V); PN=mapv(N); PN/=np.linalg.norm(PN,axis=2,keepdims=True)+1e-9; th=A-2*np.pi; xh=sg(np.sin(th),e); q=np.abs(th)/(np.pi/2); ln=np.sign(th)*np.where(q<1,q,2-q); u1=xh+(ln-xh)*.55*sm((np.abs(xh)-.45)/.5); W3=mapv(np.dstack([np.tile(u1,(nr,1)),np.tile(th,(nr,1)),np.tile(np.arange(nr)[:,None],(1,na+1))])); charts[name]=np.clip(bake(PV,W3[...,0],np.clip((np.pi/2-np.abs(W3[...,1]))/.10+.5,0,1),W3[...,1],W3[...,2]),0,255).astype(np.uint8)
    if not flat:
        charts[name],H,BUMP[name]=shape(charts[name],ppm*min(1,charts[name].shape[1]/(per*ppm)),deep,even=even); H=cv2.GaussianBlur(H.astype(np.float32),(0,0),max(.6,cw/na*.32)); u9,v9=np.meshgrid(np.linspace(0,cw-1,na+1).astype(np.float32),np.linspace(0,ch-1,nr).astype(np.float32)); H=cv2.remap(H,u9,v9,cv2.INTER_LINEAR); H[:,0]=H[:,-1]=(H[:,0]+H[:,-1])/2; V=V+N*H[...,None]
        du=np.gradient(V,axis=1); du[:,0]=du[:,-1]=V[:,1]-V[:,-2]; dv=np.gradient(V,axis=0); N2=np.cross(dv,du); N2/=np.linalg.norm(N2,axis=2,keepdims=True)+1e-9; N=N2*np.where(np.sum(N2*N,2,keepdims=True)<0,-1,1)
    else: BUMP[name]=np.dstack([np.full(charts[name].shape[:2],.5),np.zeros(charts[name].shape[:2]),np.ones(charts[name].shape[:2])])
    I=[]; w=na+1
    for j in range(nr-1):
        for i in range(na): a=j*w+i; q=[(a,a+1,a+w+1),(a,a+w+1,a+w)]; I+= [t[::-1] for t in q] if turn else q
    # which way round the triangles really go
    p=V.reshape(-1,3); t=np.array(I); g=np.cross(p[t[:,1]]-p[t[:,0]],p[t[:,2]]-p[t[:,0]]); 
    if np.sum(g*N.reshape(-1,3)[t[:,0]])<0: t=t[:,::-1]
    uv=[(i/na,j/(nr-1)) for j in range(nr) for i in range(na+1)]; VV=p.tolist(); NN=N.reshape(-1,3).tolist(); t=t.tolist()
    for end,on in ((0,close[0]),(nr-1,close[1])):
        if on:
            c=V[end,:-1].mean(0); k=len(VV); d=c-V[1 if end==0 else nr-2].mean(0); d/=np.linalg.norm(d)+1e-9; VV+= [c.tolist()]; NN+= [d.tolist()]; uv.append((.5,0 if end==0 else 1))
            for i in range(na): a=end*w+i; q=[k,a,a+1]; n=np.cross(np.array(VV[a])-c,np.array(VV[a+1])-c); t.append(q if n@d>0 else q[::-1])
    O.add(np.array(VV),np.array(NN),uv,t,[W(*v) for v in VV],name)

def relief(O,charts,name,view,m,place,W,step=9,thick=.018,maxw=520):   # a cut-out made solid: plumes, antlers, wings, spikes
    r=tri(m,step)
    if r is None: return
    V,D,ne,d=r; x0,y0=np.floor(V.min(0))-2; x1,y1=np.ceil(V.max(0))+3; x0,y0=max(0,x0),max(0,y0); k=min(1,maxw/max(x1-x0,y1-y0)); crop=view.f[int(y0):int(y1),int(x0):int(x1)]; charts[name]=cv2.resize(crop,None,fx=k,fy=k,interpolation=cv2.INTER_AREA).clip(0,255).astype(np.uint8); _,h8,BUMP[name]=shape(charts[name],440,0,ring=False); t=np.minimum(thick,np.sqrt(np.maximum(0,d*view.s)*thick*1.25)); t[:ne]=.0012; X=(V[:,0]-view.cx)*view.s; Y=(view.fy-V[:,1])*view.s; uv=((V-[x0,y0])/[x1-x0,y1-y0]).tolist(); n=len(V)
    for q in (1,-1):
        VV,NN=place(X,Y,t*q,q); g=np.cross(VV[D[:,1]]-VV[D[:,0]],VV[D[:,2]]-VV[D[:,0]]); g*=np.where(np.sum(g*NN[D[:,0]],1)<0,-1,1)[:,None]; n9=np.zeros((n,3)); [np.add.at(n9,D[:,e],g) for e in range(3)]; NN=n9/(np.linalg.norm(n9,axis=1,keepdims=True)+1e-12); g=np.cross(VV[D[:,1]]-VV[D[:,0]],VV[D[:,2]]-VV[D[:,0]]); O.add(VV,NN,uv,D if np.sum(g*NN[D[:,0]])>0 else D[:,::-1],[W(*v) for v in VV],name)

def make(i,F):
    key=KEYS[i]; ap,bp,yT,hp=P[key]; vf,vs,vb=View(F['front']),View(F['side']),View(F['back']); charts={}
    fx=np.median([(lambda r:(r[1]+max(0,r[0]))/2)(vf.run(y,.27)) for y in np.arange(.10,.30,.02)]); ph=np.arctan((fx-.105)/(1.1016-.21)); M=pose(ph); O=Out(M); dark=np.array([44,38,42],np.float32)
    ink=lambda q,v:(lambda X,Y:np.median(v.get(X,Y).reshape(-1,3),0))(*np.meshgrid(np.linspace(q[0]*.7,q[1]*.7,20),np.linspace(q[6]-.06,q[4]+.03,30)))*.40 if q else dark
    def edges(v,y,x,like,lim=.30):   # his left and right edge in this picture at these heights, if they're near what they ought to be
        o=[]
        for yy,xx,(lo,hi) in zip(y,x,like):
            r=v.run(yy,xx) or (lo,hi); w=(hi-lo)/2; o.append((r[0] if abs(r[0]-lo)<w*lim else lo,r[1] if abs(r[1]-hi)<w*lim else hi))
        return gaussian_filter1d(np.array(o),.7,axis=0,mode='nearest')
    def two(ef,eb,y0,fix=None):   # painted from the front picture on his front half and the back picture on his back half, each stretched to its own edges: they meet where both show the same edge of him
        n=np.arange(len(ef)); g=lambda e,k,J:np.interp(J,n,e[:,k]).astype(np.float32)
        def bake(PV,U,FW,TH,J):
            y=PV[...,1]; o=0
            for v,e,w,q,f in ((vf,ef,FW,ap,1),(vb,eb,1-FW,bp,-1)):
                lo,hi=g(e,0,J),g(e,1,J); x=(lo+hi)/2+U*(hi-lo)/2*.945; o=o+(fix(v,x,y,lo,hi,q,f) if fix else v.get(x,y))*w[...,None]
            return o
        return bake
    def three(ef,eb,rows,ex,fix=None,ysplit=9,zfix=None):   # front, his own side, and back, each for the third of him that faces it; above ysplit (where the pictures' arms are in the way) front and back only
        n=np.arange(len(ef)); g=lambda e,k,J:np.interp(J,n,e[:,k]).astype(np.float32); fb=np.array([[r[2],r[3]] for r in rows]); T9=np.radians(54)
        def bake(PV,U,FW,TH,J):
            y=PV[...,1]; t=np.abs(TH); X9=np.sign(np.sin(TH))*np.abs(np.sin(TH))**(2/ex); c=np.cos(TH); Z9=np.sign(c)*np.abs(c)**(2/ex); up=np.clip((y-ysplit)/.03,0,1); X9=X9*(1-up)+U*up; sd=np.clip((t-T9)/.07+.5,0,1)*np.clip((np.pi-T9-t)/.07+.5,0,1)*(1-up); o=0
            for v,e,w,q,f in ((vf,ef,FW,ap,1),(vb,eb,1-FW,bp,-1)):
                lo,hi=g(e,0,J),g(e,1,J); x=(lo+hi)/2+X9*(hi-lo)/2*.945; o=o+(fix(v,x,y,lo,hi,q,f) if fix else v.get(x,y))*(w*(1-sd))[...,None]
            z=np.where(Z9>0,Z9*g(fb,0,J),Z9*g(fb,1,J))*.96; ys9=zfix(y) if zfix else y; return o+vs.get(z,ys9)*sd[...,None]
        return bake
    def step9(R,cols,sig,k):   # where one plate ends over the next his outline steps: make a little more of it
        for c in cols: R[:,c]+=k*(R[:,c]-gaussian_filter1d(R[:,c],sig,mode='nearest'))
        return R
    def inapron(q,x,y,pad): 
        if q is None: return np.zeros_like(x)
        t=np.clip((q[6]-y)/(q[6]-q[4]),0,1); l=mix(q[0],q[2],t); r=mix(q[1],q[3],t); return ((x>l-pad)&(x<r+pad)&(y<q[6]+.01)&(y>q[5]-.02)).astype(np.float32)
    # ── trunk ──
    sz=lambda y:vs.run(y,.02); ys=np.arange(1.165,1.735,.0105)[::-1]; r38=sz(1.38); rows=[]; 
    for y in ys:
        a=vf.run(y,0); w=(a[1]-a[0])/2; c=(a[1]+a[0])/2; top=np.interp(y,[1.40,1.46,1.52,1.58,1.63,1.68,1.74],[9,.215,.205,.180,.125,.092,.086]); 
        if y>1.40: w=min(w,top); c=0
        q=sz(min(y,1.38)); f,b=q[1],-q[0]; k=np.interp(y,[1.38,1.50,1.58,1.65,1.74],[1,.97,.86,.62,.55]) if y>1.38 else 1; rows.append(([c,y,0],w,min(f,.23)*k,min(b,.22)*k))
    R=np.array([[r[0][0],r[0][1],r[1],r[2],r[3]] for r in rows]); R[:,[0,2,3,4]]=gaussian_filter1d(R[:,[0,2,3,4]],1.3,axis=0,mode='nearest'); R=step9(R,[2,3,4],4,.5); rows=[([r[0],r[1],0],r[2],r[3],r[4]) for r in R]
    def trunkW(x,y,z): y=y-L; u=sm((y-.98)/.12); v=sm((y-1.16)/.14); h=.35*sm((abs(x)-.13)/.08)*sm((y-1.36)/.08); return {'pelvis':1-u+1e-4,'spine_02':u*(1-v)+1e-4,'spine_03':v*(1-h)+1e-4,('half_l' if x>0 else 'half_r'):v*h+1e-5}
    ef=np.array([[r[0][0]-r[1],r[0][0]+r[1]] for r in rows]); eb=edges(vb,[r[0][1] for r in rows],[0]*len(rows),ef); TR=R.copy(); lathe(O,charts,'trunk',rows,68,trunkW,three(ef,eb,rows,2.5,ysplit=1.36),ex=2.5,close=(1,0))
    # ── the plates about his hips ──
    rows=[]; hy=np.linspace(1.225,yT,30)
    for y in hy: a=vf.run(y,0); w=max(abs(a[0]),abs(a[1])); a2=(abs(a[0])+abs(a[1]))/2; q=sz(y); rows.append(([0,y,0],min(a2,.34),np.clip(q[1],.12,.27)-.012,np.clip(-q[0],.12,.27)-.012))
    H=np.array([[r[1],r[2],r[3]] for r in rows]); H=np.maximum.accumulate(gaussian_filter1d(H,1.1,axis=0,mode='nearest'),axis=0); hy2=hy[::-1].copy(); H0=H.copy(); H=step9(H.copy(),[0,1,2],3.5,.9); rows=[([0,y,0],*h) for y,h in zip(hy,H)]
    def hipW(x,y,z): d=sm((1.18-y)/.40)*.62; s=sm(.5+x/.18); return {'pelvis':1-d+1e-4,'thigh_l':d*s+1e-4,'thigh_r':d*(1-s)+1e-4}
    ef=np.array([vf.run(y,0) for y in hy]); ef=np.where(np.abs(ef)>.36,np.sign(ef)*.36,ef); eb=edges(vb,hy,[0]*len(hy),ef); shade={1:ink(ap,vf),-1:ink(bp,vb)}
    def hipfix(v,x,y,lo,hi,q,f): e=cv2.GaussianBlur(inapron(q,x,y,.0).astype(np.float32),(0,0),1.5)[...,None]; return v.get(x,y)*(1-e)+shade[f]*e
    # their lower edge is cut to a slant, high at the front and lowest at his sides
    HW=H[-1][0]; slant=.035 if key=='azure' else .095; rimy=lambda x:yT+(0 if key=='azure' else .018)+slant*(1-sm((np.abs(x)/HW-.40)/.55)); lip=[([0,yT,0],*(H[-1]*[.955,.94,.94])),([0,yT+.012,0],*(H[-1]*[.93,.90,.90]))]; nl=len(rows); rows=rows+lip; ef=np.vstack([ef,ef[-1:],ef[-1:]]); eb=np.vstack([eb,eb[-1:],eb[-1:]])
    hipbake=three(ef,eb,rows,2.6,hipfix)
    n0=O.n; 
    def dent(V):
        V=V.copy()
        for q,f in ((ap,1),(bp,-1)):
            if q is None: continue
            x,y,z=V[...,0],V[...,1],V[...,2]; t=np.clip((q[6]-y)/(q[6]-q[4]),0,1); l=mix(q[0],q[2],t); r=mix(q[1],q[3],t); k=sm((np.minimum(x-l,r-x)+.02)/.03)*sm((q[6]+.01-y)/.05)*(z*f>0); V[...,2]=z-f*k*np.minimum(.060,np.abs(z)*.42)
        y=V[...,1].copy(); V[...,1]=np.where(y<1.13,1.13-(1.13-y)*(1.13-rimy(V[...,0]))/(1.13-yT),y)
        return V
    lathe(O,charts,'hips',rows,76,hipW,hipbake,ex=2.6,warp=dent)
    # ── his belt, round the outside of both ──
    bt,bb=BELT[key]; by=np.linspace(bt,bb,8); at=lambda y,c,k:max(np.interp(y,TR[::-1,1],TR[::-1,c]),np.interp(y,hy[::-1],H0[::-1,k]) if y<1.225 else 0); br=np.array([[at(y,2+k,k) for k in range(3)] for y in by]); br=np.maximum(gaussian_filter1d(br,2,axis=0,mode='nearest'),br.mean(0))+.011; rows=[([0,by[0]-.001,0],*(br[0]-.016))]+[([0,y,0],*r) for y,r in zip(by,br)]+[([0,by[-1]+.001,0],*(br[-1]-.020))]; yy9=[r[0][1] for r in rows]; ef=np.array([vf.run(y,0) for y in yy9]); eb=edges(vb,yy9,[0]*len(rows),ef)
    lathe(O,charts,'belt',rows,64,lambda x,y,z:hipW(x,y,z) if y<1.10 else {'pelvis':.75,'spine_02':.25},three(ef,eb,rows,2.5),ex=2.5,deep=.003)
    # ── his legs ──
    ax=lambda y:.105+(1.1016-y)*np.tan(ph); ly=np.r_[np.linspace(1.13,yT+.12,4),np.linspace(yT+.09,.17,int((yT-.08)/.0105))]
    for q,Q in ((1,'l'),(-1,'r')):
        rows=[]
        for y in ly:
            x=ax(y); a=vf.run(y,q*x); lo,hi=sorted((q*a[0],q*a[1])); out=hi-x; inn=x-lo; 
            if y>yT+.02: out=inn=np.interp(y,[.60,.80,1.13],[.085,.094,.100])
            if y>.70: out=min(out,np.interp(y,[.70,.76],[.135,.104]))   # the tips of the hip plates aren't his thigh
            out=np.clip(out,.04,.135); inn=np.clip(inn,.04,min(.12,out*1.2)); w=(out+inn)/2; c=x+(out-inn)/2; b=sz(y); cap=1.35 if y<.55 else 1.12; rows.append(([q*c,y,0],w,np.clip(b[1],.045,w*cap),np.clip(-b[0],.045,w*cap)))
        R=np.array([[r[0][0],r[1],r[2],r[3]] for r in rows]); R[:,2:]=gaussian_filter1d(R[:,2:],2.2,axis=0,mode='nearest'); R=gaussian_filter1d(R,1.5,axis=0,mode='nearest'); R=step9(R,[1,2,3],4,.15); rows=[([r[0],y,0],r[1],r[2],r[3]) for r,y in zip(R,ly)]
        def legW(x,y,z,Q=Q): t=sm((y-.60)/.10); f=sm((.215-y)/.03); p=sm((y-1.02)/.10)*.5; return {'thigh_'+Q:t*(1-p)+1e-5,'calf_'+Q:(1-t)*(1-f)+1e-5,'foot_'+Q:f+1e-5,'pelvis':p*t+1e-6}
        ef=np.array([[r[0][0]-r[1],r[0][0]+r[1]] for r in rows]); eb=edges(vb,ly,[r[0][0] for r in rows],ef)
        def legfix(v,x,y,lo,hi,a,f,q=q):   # where the tabard hangs over his thigh in the picture, the other half of the same leg instead
            y=np.minimum(y,rimy(x)-.012); e=cv2.GaussianBlur(np.maximum(inapron(a,x,y,.014),0).astype(np.float32),(0,0),1.2)[...,None]; x2=(lo+hi)/2+q*np.abs(x-(lo+hi)/2); e2=inapron(a,x2,y,.014)[...,None]; return v.get(x,y)*(1-e)+(v.get(x2,y)*(1-e2)+shade[f]*e2)*e
        legbake=three(ef,eb,rows,2.15,legfix,zfix=lambda y:np.minimum(y,yT-.012))
        lathe(O,charts,'leg'+Q,rows,40,legW,legbake,ex=2.15,close=(0,0))
        # the shoe
        sh=[]; zz=np.r_[-.094,-.088,np.linspace(-.075,.235,13)]; side=vs.m; toe=max(k for k in np.arange(.15,.32,.004) if vs.col(k,.03) and vs.col(k,.03)[1]>.012 and vs.col(k,.03)[0]<.03); zz=np.r_[-.092,-.084,np.linspace(-.070,toe-.02,26),toe-.006]; fr=[vf.run(y,q*.27) for y in (.03,.05,.07)]; fr=np.median([[min(q*a[0],q*a[1]),max(q*a[0],q*a[1])] for a in fr],0); fc=(fr[0]+fr[1])/2; fw=np.clip((fr[1]-fr[0])/2,.05,.085)
        for z in zz: c=vs.col(z,.03); h=min(c[1] if c else .03,.215 if z<.06 else .15); t=(z+.092)/(toe+.092); w=fw*np.interp(t,[0,.06,.2,.55,.8,.95,1],[.45,.66,.74,.98,.90,.55,.25]); sh.append(([q*(ax(.2)+(fc-ax(.2))*np.clip(t*1.2,0,1)),.004,z],w,max(.012,h),.003))
        hz=np.array([r[2] for r in sh]); zs=np.array([r[0][2] for r in sh])
        def shoebake(PV,U,FW,TH,J):   # the side view's shoe on both sides of the foot, meeting along the top
            z=np.interp(J,np.arange(len(zs)),zs); h=np.interp(J,np.arange(len(hz)),hz); c=np.maximum(0,np.cos(TH)); l=np.maximum(0,1-np.abs(TH)/(np.pi/2)); return vs.get(np.clip(z,-.086,toe-.008),.010+(h*.86-.010)*(c*.45+l*.55))
        sh=[(c,w,h,d) for (c,w,_,d),h in zip(sh,gaussian_filter1d(np.array([r[2] for r in sh]),1.0,mode='nearest'))]; lathe(O,charts,'foot'+Q,sh,28,lambda x,y,z,Q=Q:{'foot_'+Q:1.},shoebake,ex=2.6,close=(1,1),axis='z',deep=.004,even=0)
        # ── his arm ── the drawn elbow is a little nearer his body than the joint
        toT=lambda x:np.interp(x,[0,.20,.50,.80,1.2],[0,.20,.533,.80,1.2]); sx=np.r_[.135,.150,np.linspace(.165,.825,64)]; rows=[]; cen=[]
        for x in sx:
            c=vf.col(q*x,1.5606); lo,hi=c; lim=np.interp(x,[.13,.24,.36,.45,.80],[.120,.112,.105,.085,.085]); hi=min((hi-1.5606)*np.interp(x,[.33,.45],[.88,1]),lim); lo=min(1.5606-lo,lim if x>.33 else .092); wr=np.interp(x,[.70,.76,.83],[.03,.046,.052]); hi=max(hi,wr); lo=max(lo,wr); rows.append([x,(hi-lo)/2,(hi+lo)/2])
        R=np.array(rows); R[:,1:]=gaussian_filter1d(R[:,1:],1.0,axis=0,mode='nearest'); R=step9(R,[2],4,.9); rr=[([q*toT(r[0]),1.5606+r[1],0],r[2],min(r[2]*1.06,.118),min(r[2]*1.06,.118)) for r in R]; inv=lambda x:np.interp(np.abs(x),[0,.20,.533,.80,1.2],[0,.20,.50,.80,1.2])
        def armW(x,y,z,Q=Q): x=abs(x); a=1-sm((x-.13)/.09); u=sm((x-.30)/.07); e=sm((x-.485)/.095); return {'spine_03':a*.55+1e-5,'half_'+Q:(1-u)*(1-a*.55)+1e-5,'upperarm_'+Q:u*(1-e)+1e-5,'lowerarm_'+Q:u*e+1e-5}
        full=[]
        for x,r in zip(sx,R):   # where the paint of his arm really ends in each picture, a little beyond what it's shaped to
            e=[]
            for v in (vf,vb): lo,hi=v.col(q*x,1.5606) or (1.5606-r[1],1.5606+r[1]); up,dn=r[2]+r[1],r[2]-r[1]; e+= [1.5606-np.clip(1.5606-lo,dn*.8,dn*1.12 if x<.33 else dn*1.3),1.5606+np.clip(hi-1.5606,up*.8,up*1.28)]
            full.append(e)
        full=gaussian_filter1d(np.array(full),1.0,axis=0,mode='nearest')
        def armbake(PV,U,FW,TH,J,q=q):
            x=q*inv(PV[...,0]); n=np.arange(len(full)); o=0; t=np.abs(TH)/(np.pi/2); l=np.sign(TH)*np.where(t<1,t,2-t); U=(np.sin(TH)*.35+l*.65)*.90   # his arms were never drawn from outside: the front and back share the turn evenly between them
            for v,k,w in ((vf,0,FW),(vb,2,1-FW)): lo,hi=[np.interp(J,n,full[:,k+t]) for t in (0,1)]; o=o+v.get(x,(lo+hi)/2+U*(hi-lo)/2*.955)*w[...,None]
            return o
        lathe(O,charts,'arm'+Q,rr,36,armW,armbake,ex=2.2,axis='x',close=(0,1),even=.9)
        # what stands up off his shoulder
        m=vf.m.copy(); yy,xx=np.mgrid[0:1024,0:1024]; X=(xx-vf.cx)*vf.s*q; Y=(vf.fy-yy)*vf.s; topline=np.interp(X,sx,1.5606+R[:,1]+R[:,2]); keep=(X>.205)&(X<.52)&(Y>topline-.006)&(Y<1.95); m=(m*keep).astype(np.uint8); m=cv2.morphologyEx(m,cv2.MORPH_OPEN,np.ones((3,3),np.uint8)); nn,l,st,_=cv2.connectedComponentsWithStats(m); m=np.isin(l,[k for k in range(1,nn) if st[k,4]*vf.s**2>.0009 and (Y-topline)[l==k].min()<.004]).astype(np.uint8)
        if m.any() and key in SPIKY: relief(O,charts,'spike'+Q,vf,m,lambda X,Y,t,s,q=q:(np.c_[q*toT(np.abs(X)),Y,t-.01],np.tile([0,.2,s*.98],(len(X),1))),lambda x,y,z,Q=Q:{'spine_03':.25,'half_'+Q:.75},step=6,thick=.026)
    # ── his head, from the close pictures ──
    vh,vk,vr=View(F['hfront']),View(F['hside']),View(F['hback']) if 'hback' in F else vb; hw,ht,hb,zb,zf,cap,off=hp
    if key in ('deepwater','gideon','guardian','winter'):   # sized by his height, from the front one
        H1=np.where(vh.m.any(1))[0]; H2=np.where(vk.m.any(1))[0]; s=vh.s*(H1[-1]-H1[0])/(H2[-1]-H2[0])*{'gideon':1.0}.get(key,1); vk.s=s; vk.fy=H2[0]+(vh.fy-H1[0])*vh.s/s
        if F['q'][4]==0: vk.a=vk.a[:,::-1].copy(); vk.m=vk.m[:,::-1].copy(); vk.f=vk.f[:,::-1].copy()
        r=[vk.run(y) for y in np.arange(hb+.03,ht-.09,.01)]; r=[v for v in r if v]; zf=np.percentile([v[1] for v in r],85); zb=zf-(.245 if cap else .30)
    mid=(zf+zb)/2-.012; vk.cx=vk.cx+mid/vk.s; zf-=mid; zb-=mid; rows=[]; hy=np.r_[ht-.002,ht-.008,np.linspace(ht-.012,ht-.03,4),np.linspace(ht-.037,hb+.004,62)]; eq=ht-.105
    bot=lambda v,x,y:(lambda c:c[0] if c else y)(v.col(x,y)); yV=np.clip(np.median([bot(vh,t*hw,ht-.14) for t in (-.8,-.72,.72,.8)]),hb,ht-.15); yB=np.clip(np.median([bot(vk,t*zb,ht-.14) for t in (.55,.65,.75)]),hb,ht-.13); ze=zf-EYE[key]
    for y in hy:
        a=vh.run(max(y,yV+.012),0) or (-.02,.02); b=vk.run(max(y,yB+.012),(zf+zb)/2) or (zb,zf); d=vk.run(y,zf-.035) or b; wl,wr=min(-a[0],hw),min(a[1],hw); f,bk=min(d[1] if y<eq else b[1],zf),min(-b[0],-zb); w=(wl+wr)/2; c=(wr-wl)/2
        if y<eq: f=max(f,zf*.72)
        if y>eq: k=np.sqrt(max(.0009,1-((y-eq)/(ht-eq+.002))**2)); 
        if y>eq and cap: w=hw*.93*k if w>hw*.93*k else w; c*=k; f=min(f,zf*.92*k+.01*k); bk=min(bk,-zb*k)
        elif y>eq: w=min(w,hw*1.03*k); g9=min(k**.9,(w/hw)**.7); f=min(f,zf*g9); bk=min(bk,-zb*g9)
        rows.append(([c,y,0],max(w,.004),max(f,.004),max(bk,.004)))
    R=np.array([[r[0][0],*r[1:]] for r in rows]); f9=gaussian_filter1d(R[:,2],3.6,mode='nearest'); R=gaussian_filter1d(R,1.2,axis=0,mode='nearest'); R[:,2]=np.where(hy<eq-.02,f9,R[:,2]); rows=[([r[0],y,0],*r[1:]) for r,y in zip(R,hy)]
    headW=lambda x,y,z:{'Head':1.}
    hex9=2.35; TS,TB=1.10,2.62; pw=lambda t:np.sign(t)*np.abs(t)**(2/hex9); hA=(np.arange(89)/88)*2*np.pi-np.pi; yM=max(yV,yB)+.055
    # the rim: as low as the pictures have it, all the way round (it dips to a point at his chin, and rises at his neck)
    rim=[]
    for t in hA:
        t0=abs(t); w,f,bk=R[-16][1:]; q=np.sign(t) or 1
        if t0<TS: rim.append(bot(vh,q*pw(np.sin(t0))/pw(np.sin(TS))*.93*w,yM))
        else: z=pw(np.cos(t0)); z=z*f if z>0 else z*bk; rim.append(bot(vk,np.interp(z,[-bk,pw(np.cos(TS))*f],[-bk*.78,ze]),yM))
    rim=np.clip(np.array(rim),hb,max(yV,yB)+.012); rim=(rim+rim[::-1])/2; rim=gaussian_filter1d(rim,1.6,mode='wrap')
    def cutrim(V): V=V.copy(); y=V[...,1]; V[...,1]=np.where(y<yM,yM-(yM-y)*(yM-rim[None])/(yM-hy[-1]),y); return V
    RY,RW=np.array(hy)[::-1],R[::-1]
    def headbake(PV,U,FW,TH,J):   # his face from the front view alone, right round to past the eyes; the rest of the side from the side view behind them; the nape from the back
        y,z=PV[...,1],PV[...,2]; t=np.abs(TH); c,w,f,bk=[np.interp(y,RY,RW[:,k]) for k in range(4)]; a=np.clip((TS-t)/.05+.5,0,1); n=np.clip((t-TB)/.10+.5,0,1)*(key not in('azure','champion','gideon','glory')); b=1-a-n; x=np.clip(pw(np.sin(np.minimum(t,np.pi/2)))/pw(np.sin(TS)),0,1.03)*np.sign(TH)
        zs=pw(np.cos(TS))*f; zi=-bk*.93+(z+bk)/(zs+bk)*(ze+bk*.93); return vh.get(c+x*w*.89,y)*a[...,None]+vk.get(np.minimum(zi,ze),y)*b[...,None]+vr.get(PV[...,0]*.95,y)*n[...,None]
    lathe(O,charts,'head',rows,88,headW,headbake,ppm=880,ex=hex9,close=(1,0),warp=cutrim,deep=.011 if cap else .005,even=.25)
    r=R[np.argmin(abs(hy-yM))]; lathe(O,charts,'inside',[([r[0],yM-.012,0],r[1]*.97,r[2]*.97,r[3]*.97),([r[0],yM-.006,0],.002,.002,.002)],24,headW,lambda PV,U,FW,TH,J:np.ones(PV.shape)*np.array([22,18,20]),ex=hex9,flat=True)
    ry=np.array(hy)[::-1]; rw=R[::-1]; yy,xx=np.mgrid[0:1024,0:1024]
    def rest(v,lo,hi,f0):   # what of the picture the bowl doesn't cover
        X=(xx-v.cx)*v.s; Y=(v.fy-yy)*v.s; a=np.interp(Y,ry,lo,left=-9,right=0); b=np.interp(Y,ry,hi,left=9,right=0); inside=(X>a+.004)&(X<b-.004)&(Y<ht); m=(v.m*(~inside)).astype(np.uint8); m=cv2.morphologyEx(m,cv2.MORPH_OPEN,np.ones((9,9),np.uint8)); nn,l,st,_=cv2.connectedComponentsWithStats(m); return np.isin(l,[k for k in range(1,nn) if st[k,4]*v.s**2>.0007]).astype(np.uint8)
    if 'F' in off:
        m=rest(vh,rw[:,0]-rw[:,1],rw[:,0]+rw[:,1],0); X=(xx-vh.cx)*vh.s; Y=(vh.fy-yy)*vh.s
        if key in('gilt','glory'): m=m*(np.abs(vh.a.astype(int)-BG).max(2)>12).astype(np.uint8)
        if key=='glory':   # the plume is in the way of the top of his halo: that part from further round it
            hx,hy9=.0075,1.888; X-=hx; Y-=hy9; r=np.hypot(X,Y); t=np.arctan2(Y,X); gap=(np.abs(X)<.082)&(Y>0); t2=t-np.radians(76); u,v=vh.px(hx+r*np.cos(t2),hy9+r*np.sin(t2)); on=lambda q:cv2.remap(q,u,v,cv2.INTER_LINEAR); ring=(on((np.abs(vh.a.astype(int)-BG).max(2)>12).astype(np.uint8)*255)>127)&(r>.115)&(r<.215); m=np.where(gap,ring,m*(r>.112)).astype(np.uint8); vh.f=np.where(gap[...,None],on(vh.f),vh.f).astype(np.float32); m=cv2.morphologyEx(m,cv2.MORPH_OPEN,np.ones((3,3),np.uint8))
        z0={'gilt':-.02,'champion':-.01,'forest':-.01,'glory':-.125}.get(key,-.015); relief(O,charts,'crestF',vh,m,lambda X,Y,t,s:(np.c_[X,Y,z0+t-np.maximum(0,np.abs(X)-hw*.8)*SWEEP.get(key,.25)],np.tile([0,0,s*1.],(len(X),1))),headW,step=11,thick=.020)
    if 'S' in off:
        m=rest(vk,-rw[:,3],rw[:,2],0)
        if key=='glory': n9,l9,s9,_=cv2.connectedComponentsWithStats(m); m=(l9==1+np.argmax(s9[1:,4])).astype(np.uint8)
        relief(O,charts,'crestS',vk,m,lambda X,Y,t,s:(np.c_[t,Y,X],np.tile([s*1.,0,0],(len(X),1))),headW,step=16,thick={'azure':.060,'champion':.058,'gideon':.028,'glory':.036}.get(key,.018))
    # ── cloth: hangs on nets (cloth.js) ── in the pose he was made in, so everything here is let down by L
    soft=dict(P=[],N=[],U=[],I=[],K=[]); nets=[]; hipz=lambda y,k:np.interp(y,hy2,H[::-1,k]); H=H0
    def cloth(name,view,m,kind,surf,panel,step,maxw):
        V,D,ne,d=tri(m,step); x0,y0=np.floor(V.min(0))-2; x1,y1=np.ceil(V.max(0))+3; x0,y0=max(0,x0),max(0,y0); k=min(1,maxw/max(x1-x0,y1-y0)); charts[name]=cv2.resize(view.f[int(y0):int(y1),int(x0):int(x1)],None,fx=k,fy=k,interpolation=cv2.INTER_AREA).clip(0,255).astype(np.uint8); uv=((V-[x0,y0])/[x1-x0,y1-y0]); X=(V[:,0]-view.cx)*view.s; Y=(view.fy-V[:,1])*view.s; S,Nn=surf(X,Y); b=len(soft['P']); n=len(V)
        for off,s in ((.002,1),(-.002,-1)): soft['P']+= (S+Nn*off).tolist(); soft['N']+= (Nn*s).tolist(); soft['U']+= [(name,a,c) for a,c in uv]; soft['K']+= [kind]*n
        p=S[D]; g=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]); s=np.sum(g*Nn[D[:,0]])>0; A=D if s else D[:,::-1]; soft['I']+= (A+b).ravel().tolist()+(A[:,::-1]+b+n).ravel().tolist(); nets.append(panel)
    for q,v,f in ((ap,vf,1),(bp,vb,-1)):
        if q is None: continue
        poly=np.array([v.px(x,y) for x,y in [(q[0],q[6]),(q[1],q[6]),(q[3],q[4]),((q[2]+q[3])/2,q[5]),(q[2],q[4])]]).reshape(-1,2).round().astype(np.int32); m=np.zeros((1024,1024),np.uint8); cv2.fillPoly(m,[poly],1); k=1 if f>0 else 2
        def surf(X,Y,f=f,k=k): z=np.interp(Y,hy2,H[::-1,k])+.022; z=z+.020*np.clip((yT-Y)/.3,0,1); z=z-.8*X*X; n=np.c_[1.6*X,0*X,np.ones_like(X)*f]; n[:,0]*=1; n/=np.linalg.norm(n,axis=1,keepdims=True); return np.c_[X,Y-L,f*z],n
        g=[]; 
        for v9 in np.linspace(0,1,8): y=mix(q[6],q[5],v9); t=np.clip((q[6]-y)/(q[6]-q[4]),0,1); xs=mix(mix(q[0],q[2],t),mix(q[1],q[3],t),np.linspace(0,1,5)); g.append(surf(xs,np.full(5,y))[0].round(4).tolist())
        cloth('apron'+('F' if f>0 else 'B'),v,m,'skirt',surf,dict(kind='skirt',side=f,bone='pelvis',pin=2,nu=4,nv=7,pad=.03,g=g),9,300)
    if key not in CAPED and key!='robby':
        c=load(i,'cape'); cm=mask(c,False); bk=load(i,'back')[:,::-1]; bkm=mask(bk); nk=load(i,'back-nocape')[:,::-1]; d=((np.abs(bk.astype(int)-nk.astype(int)).max(2)>28)&(bkm>0)).astype(np.uint8); d=cv2.morphologyEx(d,cv2.MORPH_OPEN,np.ones((7,7),np.uint8)); d[:,:int(1023*.18)]=0; d[:,int(1023*.82):]=0; nn,l,st,_=cv2.connectedComponentsWithStats(d); j=1+np.argmax(st[1:,4]); yb=(vb.fy-(st[j,1]+st[j,3]))*vb.s; yt=(vb.fy-st[j,1])*vb.s; cy=np.where(cm.any(1))[0]; cx=np.where(cm.any(0))[0]; top={'azure':1.68,'guardian':1.80,'winter':1.80}.get(key,1.655); yb=np.clip(yb,.25,1.2); s=(top-yb)/(cy[-1]-cy[0]); vc=View((c,cm,(cx[0]+cx[-1])/2,cy[0]+top/s,s)); wid=np.array([ (lambda r:(r[1]-r[0])/2 if r else .1)(vc.run(y,0)) for y in np.linspace(top-.03,yb+.12,9)]); W0,W1=max(.17,np.median(wid[:2])),max(wid[-1],.25); W0=min(W0,.30); print('  cape',round(yb,2),round(yt,2),'half widths',round(float(W0),2),round(W1,2)); bd=-min(r[3] for r in [rows[0]]) 
        zt=np.interp(1.45,[1.165,1.735],[.17,.17]); wv=lambda v:np.interp(v,np.linspace(0,1,9),np.maximum(wid,.12))
        def surf(X,Y):
            v=np.clip((top-Y)/(top-yb),0,1); w=np.maximum(mix(W0,W1,v),.05); x=np.clip(X/w,-1.35,1.35); a=x*.95; shrink=mix(np.minimum(1,.235/W0),min(1,.43/W1),v); XX=np.sin(np.clip(a,-1.5,1.5))/np.sin(.95)*w*shrink; back=np.interp(Y,[.3,1.0,1.25,1.40,1.50,1.58,1.66,1.74],[.30,.245,.215,.215,.205,.175,.125,.11]); z=-back+mix(.12,.075,sm(v*3))*x*x*1.15; n=np.c_[np.sin(a)*.8,.10*np.ones_like(X),-np.cos(a)]; n/=np.linalg.norm(n,axis=1,keepdims=True); return np.c_[XX,Y-L,z],n
        nv=max(6,int(round((top-yb)/.092))); g=[]
        for v9 in np.linspace(0,1,nv+1): y=mix(top,yb,v9); g.append(surf(np.linspace(-1,1,9)*mix(W0,W1,v9),np.full(9,y))[0].round(4).tolist())
        cloth('cape',vc,cm,'cape',surf,dict(kind='cape',side=-1,bone='spine_03',pin=2 if key not in('guardian','winter') else 3,nu=8,nv=nv,pad=.042,fur=1 if key in('guardian','winter') else 0,g=g),22,560)
    if key=='robby':
        c=load(i,'cape'); cm=mask(c,False)
        for q,Q in ((1,'l'),(-1,'r')):
            m=cm.copy(); half=np.zeros_like(m); (half.__setitem__((slice(None),slice(512,None)),1) if q>0 else half.__setitem__((slice(None),slice(0,512)),1)); m=m*half; xs=np.where(m.any(0))[0]; ys=np.where(m.any(1))[0]; s=1.05/(ys[-1]-ys[0]); vw=View((c,cm,xs[0] if q>0 else xs[-1],ys[0]+2.02/s,s)); relief(O,charts,'wing'+Q,vw,m,lambda X,Y,t,k,q=q:(np.c_[X+q*.055,Y,-.165-np.abs(X)*.22+t],np.tile([q*.3,0,k*.95],(len(X),1))),lambda x,y,z:{'spine_03':1.},step=18,thick=.012,maxw=430)
    # the shape's own true normals, for everything that isn't a bowl (those are already smooth)
    q=[]
    for sg in (1,-1):
        X,Y=np.meshgrid(np.linspace(.82,.90,30)*sg,np.linspace(1.52,1.60,30)); u,v=vf.px(X,Y); u=u.astype(int).clip(0,1023); v=v.astype(int).clip(0,1023); q.append(vf.a[v,u][vf.m[v,u]>0])
    q=np.vstack(q); l=q.sum(1); glove=np.median(q[l>=np.percentile(l,45)],0)[::-1]*1.08; glove=np.clip(glove,0,255) if key!='glory' else np.array([206,207,214.])
    return pack(O,charts,soft,nets,glove,key,ph)
def pack(O,charts,soft,nets,glove,key,ph=0,more={}):
    # ── pack the charts ──
    names=sorted(charts,key=lambda n:-charts[n].shape[0]); AW=2048; pad=4; x=y=h=0; pos={}
    for n in names:
        a=charts[n]; hh,ww=a.shape[:2]
        if x+ww+2*pad>AW: x=0; y+=h; h=0
        pos[n]=(x+pad,y+pad); x+=ww+2*pad; h=max(h,hh+2*pad)
    AH=int(np.ceil((y+h)/64)*64); atlas=np.zeros((AH,AW,3),np.uint8)
    for n in names: a=charts[n]; X,Y=pos[n]; b=cv2.copyMakeBorder(a,pad,pad,pad,pad,cv2.BORDER_REPLICATE); atlas[Y-pad:Y-pad+b.shape[0],X-pad:X-pad+b.shape[1]]=b
    bat=np.zeros((AH//2,AW//2,3),np.uint8); bat[...,0]=128
    for n in names:
        if n in BUMP:
            a=(np.clip(BUMP[n],0,1)*255).astype(np.uint8); X,Y=pos[n]; b=cv2.copyMakeBorder(a,pad,pad,pad,pad,cv2.BORDER_REPLICATE); q=np.zeros((AH,AW,3),np.uint8); q[Y-pad:Y-pad+b.shape[0],X-pad:X-pad+b.shape[1]]=b; q=cv2.resize(q,(AW//2,AH//2),interpolation=cv2.INTER_AREA); ys9=slice(max(0,(Y-pad)//2),(Y-pad+b.shape[0]+1)//2); xs9=slice(max(0,(X-pad)//2),(X-pad+b.shape[1]+1)//2); bat[ys9,xs9]=q[ys9,xs9]
    BUMP.clear()
    def uv(L_): o=[]; [o.extend(((pos[n][0]+.5+u*(charts[n].shape[1]-1))/AW,1-(pos[n][1]+.5+v*(charts[n].shape[0]-1))/AH)) for n,u,v in L_]; return np.round(o,5).tolist()
    q16=lambda a,k,t:np.round(np.asarray(a,float).ravel()*k).astype(t); U=np.array(uv(O.U)); SU=np.array(uv(soft['U'])); A=[('P',q16(O.P,8000,'<i2')),('U',q16(U,65535,'<u2')),('I',np.array(O.I).astype('<u2')),('SP',q16(soft['P'],8000,'<i2')),('SU',q16(SU,65535,'<u2')),('SI',np.array(soft['I']).astype('<u2')),('N',q16(O.N,127,'i1')),('S',np.array(O.S).ravel().astype('u1')),('W',q16(O.W,255,'u1')),('SN',q16(soft['N'],127,'i1')),('SK',np.array([dict(skirt=0,cape=1,flapl=2,flapr=3)[k] for k in soft['K']]).astype('u1'))]; sw=np.zeros(O.n); [sw.__setitem__(slice(i,i+len(t)),t) for i,t in getattr(O,'sw',[])]; A+=[('Y',q16(sw,255,'u1'))] if sw.any() else []
    A[3:3]=([('Q',q16(O.P2,8000,'<i2')),('SQ',q16(soft['P2'],8000,'<i2'))] if hasattr(O,'P2') else [])+[('G'+n,np.array(i).astype('<u2')) for n,i in getattr(O,'G',{}).items()]; assert O.n<65535
    m9=glove[::-1]/255; steel=more.pop('steel9') if 'steel9' in more else float(1-sm(((np.max(m9)-np.min(m9))/(np.max(m9)+1e-4)-.35)/.12)) if np.max(m9)<.55 else 1.; nm=[O.U[i][0] for i in O.I[::3]]; cut=[0]+[i for i in range(1,len(nm)) if nm[i]!=nm[i-1]]+[len(nm)]; parts={}
    for a9,b9 in zip(cut,cut[1:]): parts.setdefault(nm[a9],[]).extend([a9*3,(b9-a9)*3])
    H9=dict(**more,parts=parts,steel=round(steel,2),at=[[n,len(a)] for n,a in A],nets=nets,glove='#%02x%02x%02x'%tuple(int(v) for v in glove)); h=json.dumps(H9,separators=(',',':')).encode(); h+=b' '*((-len(h)-4)%4); J=len(h).to_bytes(4,'little')+h+b''.join(a.tobytes() for _,a in A); print(key,'tris',len(O.I)//3,'+',len(soft['I'])//3,'atlas',atlas.shape[:2],'splay',round(float(ph),3)); return J,atlas,bat
def write(out,k,J,atlas,bat):   # as scripts: the page he tries things on won't hand over other kinds of file
    jpg=cv2.imencode('.jpg',atlas,[1,90])[1].tobytes(); form=cv2.imencode('.jpg',bat[...,::-1],[1,88])[1].tobytes()
    for n,b in (('shape',J),('paint',jpg),('form',form)): open(f'{out}/{k}_{n}.js','w').write(f'(window.WRAP9=window.WRAP9||{{}})["{k}_{n}"]="{base64.b64encode(b).decode()}";\n')
if __name__=='__main__':
    FR=pickle.load(open('fr.pkl','rb')); out=sys.argv[1]; os.makedirs(out,exist_ok=True)
    # the Luminar Knight is made from separate pieces now: see pieces.py
    for k in (sys.argv[2].split(',') if len(sys.argv)>2 else [k for k in KEYS if k not in('azure','glory')]):
        i=KEYS.index(k); F=dict(FR[i])
        def as9(v,like,flip):   # another picture of him, laid over the one that was measured: same fingertips, same soles
            a=load(i,v); a=np.ascontiguousarray(a[:,::-1] if flip else a); m=mask(a); sp=lambda m:(lambda c:(c[0],c[-1]))(np.where(m.sum(0)>5)[0]); x0,x1=sp(m); y0,y1=sp(like[1]); arm=lambda m,x0,x1:np.median([np.median(np.where(m[:,int(x0+(x1-x0)*t)])[0]) for t in (.12,.15,.18,.82,.85,.88)]); f=lambda m:np.where(m.sum(1)>8)[0].max()
            kx=(y1-y0)/(x1-x0); p,q=arm(m,x0,x1),arm(like[1],y0,y1); ky=(f(like[1])-q)/(f(m)-p); T=np.float32([[kx,0,y0-kx*x0],[0,ky,q-ky*p]]); a=cv2.warpAffine(a,T,(1024,1024),flags=cv2.INTER_LINEAR,borderValue=tuple(int(c) for c in a[4,4])); m=cv2.warpAffine(m,T,(1024,1024),flags=cv2.INTER_NEAREST); return (a,m,*like[2:])
        if k in CAPED|{'guardian','winter'}: b=as9('back',F['back'],True); o=F['front']; F['front']=as9('front',o,False); r=int(o[3]-1.215/o[4])
        if k in('guardian','winter'): a,m=F['front'][0].copy(),F['front'][1].copy(); a[r:]=o[0][r:]; m[r:]=o[1][r:]; F['front']=(a,m,*o[2:])   # below his belt, the picture without the pelt
        if k in CAPED|{'guardian','winter'}: F['back' if k in CAPED else 'hback']=b
        J,atlas,bat=make(i,F); write(out,k,J,atlas,bat)
