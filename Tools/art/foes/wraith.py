from bake import *; from skimage import measure; import fast_simplification
Ws,WX,WG,WZ=300.,513,897,430   # pixels a metre, his middle, his ground, his middle from the side
def wpx(w,v): return np.stack([(WZ-v[:,2]*Ws) if w=='side' else (WX-v[:,0]*Ws if w=='front' else 1024-WX+v[:,0]*Ws),WG-v[:,1]*Ws],1)
def edge(m,R):
    d=nd.distance_transform_edt(np.pad(m,1))[1:-1,1:-1]; t=np.ones(m.shape)
    for q in np.arange(1.5,R+1,.5):
        c=d>=q
        if not c.any(): break
        t=np.where(nd.distance_transform_edt(~c)<q,q,t)
    return np.clip(1-(d-.5)/np.clip(np.maximum(t,d)-.5,1,R),0,1)
raw={w:cv2.imread(f'/tmp/ch4/guardians/iron-wraith/00-whole/{w}.png',-1) for w in('front','side','back')}; _c=np.zeros((1024,1024),np.uint8); cv2.circle(_c,(366,242),16,1,-1); raw['side'][...,:3]=cv2.inpaint(raw['side'][...,:3].copy(),_c,5,cv2.INPAINT_TELEA)
A={w:q[...,3]>70 for w,q in raw.items()}
P=lambda *p:poly(1024,p); mir=lambda q:[(2*WX-x,y) for x,y in q]
HF=[(455,120),(570,120),(576,200),(592,250),(575,277),(545,292),(513,299),(480,292),(450,277),(435,250),(450,200)]; HS=[(330,120),(440,120),(482,215),(485,255),(440,268),(400,295),(350,312),(334,250),(330,200)]
AF=[(588,262),(612,250),(665,250),(705,350),(760,395),(835,500),(812,590),(728,565),(690,470),(672,540),(640,490),(624,400),(604,340)]; AS=[(395,300),(410,255),(440,245),(490,270),(518,345),(480,365),(492,420),(485,500),(450,560),(432,480),(405,455),(372,470),(345,575),(245,575),(245,490),(330,440),(380,400),(402,350)]
MF=[(664,478),(708,478),(716,585),(785,625),(775,690),(742,735),(645,690),(660,640),(668,585)]; MS=[(390,470),(428,470),(420,600),(445,690),(395,705),(362,765),(308,705),(308,650),(355,622),(372,590)]
line=np.array([(230,372),(300,345),(400,343),(480,350),(560,362),(640,385),(700,400),(760,398),(1000,398)]); yy,xx=np.mgrid[:1024,:1024]; behind=xx>np.interp(yy,line[:,0],line[:,1])
arms=P(AF,mir(AF),MF,mir(MF)); armS=P(AS,MS)
def fillrows(m): return nd.binary_closing(m,iterations=5)|m
_b=A['side']&behind&(yy>262); _d=cv2.morphologyEx(np.pad(_b.astype(np.uint8),80),cv2.MORPH_CLOSE,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(71,71)))[80:-80,80:-80]>0; SIDE=np.where(yy<730,_d&(yy>262),_b)
PARTS={'hd':(P(HF)&A['front'],P(HS)&A['side'],.10,3200,None),'body':(A['front']&~arms&(yy>258),SIDE,.22,9500,armS),'aR':(P(AF)&A['front'],P(AS)&A['side'],.05,3400,None),'mR':(P(MF)&A['front'],P(MS)&A['side'],.12,1500,None)}
def carve(F,Sd,R,tris,cell=2.6):
    f=lambda m,x0,x1,y0,y1:cv2.resize(m[y0:y1,x0:x1].astype(np.float32),(int((x1-x0)/cell),int((y1-y0)/cell)),interpolation=cv2.INTER_AREA)>.45
    ys=np.where((F|Sd).any(1))[0]; y0,y1=ys[0],ys[-1]+1; a=np.where(F.any(0))[0]; b=np.where(Sd.any(0))[0]; f1=f(F,a[0],a[-1]+1,y0,y1); s1=f(Sd,b[0],b[-1]+1,y0,y1); r=max(2.,R*Ws/cell); e1,e2=edge(f1,r),edge(s1,r)
    I=f1[:,:,None]&s1[:,None,:]; V=np.where(I,np.maximum(1.10-(e1[:,:,None]**2+e2[:,None,:]**2),-.6),-.6); V=gf(np.pad(V,3,constant_values=-.6),.7); v,t,_,_=measure.marching_cubes(V,0.); v=v-3+.5
    X=a[0]+v[:,1]*cell; Y=y0+v[:,0]*cell; Z=b[0]+v[:,2]*cell; v=np.stack([(WX-X)/Ws,(WG-Y)/Ws,(WZ-Z)/Ws],1)
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components; e=np.vstack([t[:,:2],t[:,1:]]); _,l=connected_components(coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),(len(v),)*2)); c=np.bincount(l); t=t[c[l[t[:,0]]]>60]
    v,t=fast_simplification.simplify(v.astype(np.float32),t.astype(np.int32),target_count=tris) if len(t)>tris else (v,t); u=np.unique(t); m=np.zeros(len(v),int); m[u]=np.arange(len(u)); v,t=v[u].astype(float),m[t]
    a,_,n=norms(v,t); vol=np.einsum('ij,ij->i',v[t[:,0]],np.cross(v[t[:,1]],v[t[:,2]])).sum(); return v,(t if vol>0 else t[:,::-1])
class WP:
    def __init__(p,F,Sd,off):
        p.W=1024; p.m={'front':F,'side':Sd,'back':F[:,::-1] if 0 else np.roll(F[:,::-1],1,1)}; p.off={w:np.zeros((1024,1024),bool) for w in p.m}; p.im={}
        if off is not None: p.off['side']=off
        for w in p.m:
            m=p.m[w]&(raw[w][...,3]>170)&~p.off[w]; k=(cv2.erode(m.astype(np.uint8),np.ones((3,3),np.uint8))>0).astype(np.float32); o=raw[w][...,:3].astype(np.float32)*k[...,None]
            for r in (3,5,9,17,33,65,129,257): b=cv2.blur(o,(r,r)); g=cv2.blur(k,(r,r)); z=(k==0)&(g>1e-4); o[z]=b[z]/g[z][:,None]; k[z]=1
            p.im[w]=o
def build():
    out={}; tex=[]
    for n,(F,Sd,R,tr,off) in PARTS.items(): v,t=carve(F,Sd,R,tr); out[n]=(v,t,WP(F,Sd,off)); print(n,len(v),len(t),v.min(0).round(2),v.max(0).round(2),flush=True)
    for n in('aR','mR'):   # his right arm is his left turned over, with the paint of its own side of the picture
        v,t,p=out[n]; q=WP(np.roll(p.m['front'][:,::-1],2*WX-1023,1),p.m['side'],None); out[n.replace('R','L')]=(v*[-1,1,1],t[:,::-1],q)
    R=[]
    for (n,(v,t,p)),(N,x,y) in zip([(k,out[k]) for k in('body','hd','aR','aL','mR','mL')],[(1024,0,0),(512,1024,0),(512,1536,0),(512,1024,512),(256,1536,512),(256,1792,512)]):
        vm,ix,uv,V,NN,T=bake('wraith',p,v,t,N=N,px_=wpx,scale=Ws); R.append((n,ix,uv*[N/2048,N/1024]+[x/2048,1-(y+N)/1024],V,NN,(x,y,T)))
    T=np.zeros((1024,2048,3),np.uint8)
    for r in R: x,y,q=r[5]; T[y:y+len(q),x:x+len(q)]=q
    return R,T
if __name__=='__main__':
    from view import shot; import pickle
    R,T=build(); cv2.imwrite('at_wraith.jpg',T); pickle.dump((R,T),open('wraith.pkl','wb')); o=0; V=[];N=[];U=[];I=[]
    for n,ix,uv,v,nn,_ in R: V.append(v);N.append(nn);U.append(uv);I.append(ix+o);o+=len(v)
    V,N,U,I=map(np.vstack,(V,N,U,I)); shot([(V,N,U,I,T,y,((0,1.6,6.6),(0,1.3,0))) for y in(0,-40,-90,150)]+[(V,N,U,I,T,y,((0,2.2,2.4),(0,2.05,0))) for y in(0,-35)],'w.png',size=(560,680),cols=6)
