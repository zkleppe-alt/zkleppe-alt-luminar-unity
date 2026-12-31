import sys; sys.path[:0]=['/tmp/dm','/tmp/pf']
from load import *; import cv2
from scipy.spatial import cKDTree
from scipy.ndimage import gaussian_filter as gf, map_coordinates
import scipy.ndimage as nd
S={'pounce':(567,0,886,-62,883),'claw':(545,-4,873,-48,873),'brute':(456,-4,850,36,850),'spit':(574,-8,728,-84,730),'guard0':(330,-4,847,-64,847)}   # the sculpt drawn over his picture: pixels a metre, middle and ground from before and from the side
ART={'pounce':'ch3/demons/hound','claw':'ch3/demons/raker','brute':'ch3/demons/ogre','spit':'ch3/demons/gorger','guard0':'ch4/guardians/shadow-imp'}
# each joint in his picture: how far out (his left), how far down, how far along from the side
AT={'claw':dict(hips=(0,565,490),spine=(0,450,462),chest=(0,365,425),neck=(0,285,395),head=(0,250,350),jaw=(0,285,310),tail1=(0,600,548),tail2=(0,660,640),sh=(100,338,425),el=(172,475,392),wr=(209,612,318),th=(68,590,478),kn=(92,700,425),an=(95,822,500)),
 'brute':dict(hips=(0,615,535),spine=(0,490,545),chest=(0,385,565),head=(0,325,400),jaw=(0,365,345),sh=(205,390,535),el=(253,540,505),wr=(266,708,468),th=(85,640,575),kn=(105,735,590),an=(119,815,575)),
 'pounce':dict(hips=(0,560,640),spine=(0,545,510),chest=(0,530,385),neck=(0,465,300),head=(0,400,215),jaw=(0,460,175),tail1=(0,530,735),tail2=(0,505,860),tail3=(0,500,975),fu=(95,565,335),fl=(97,705,310),fp=(97,840,285),hu=(91,570,660),hl=(102,700,585),hp=(100,840,685)),
 'spit':dict(tail3=(0,680,800),kn=(195,612,378))}
END={'claw':dict(tail2=((735,722),(782,785)),),'brute':{},'pounce':dict(tail3=((1022,530),(1120,555))),'spit':dict(tail3=((880,690),(872,712)))}   # where a last bone ends, from the side
OFF={'claw':[('f',[(200,220),(385,290),(372,330),(352,400),(300,440),(200,430)]),('f',[(820,220),(632,290),(645,330),(668,400),(720,440),(820,430)])],
     'guard0':[('f',[(180,160),(345,160),(352,285),(420,365),(445,385),(395,420),(372,462),(345,480),(330,520),(240,600),(180,600)]),('f',[(840,160),(680,160),(672,285),(600,365),(575,385),(625,420),(648,462),(675,480),(690,520),(780,600),(840,600)]),
               ('s',[(335,220),(370,175),(450,200),(610,390),(620,640),(570,600),(520,570),(503,540),(478,470),(425,420),(400,370),(385,320)])]}   # wings: built by themselves
SMEAR={'claw':[('f',[(476,302),(496,302),(500,392),(472,392)]),('f',[(524,302),(548,302),(550,392),(524,392)]),('s',[(262,305),(290,305),(290,365),(262,365)])],'brute':[('f',[(470,372),(494,372),(494,432),(470,432)]),('f',[(526,372),(548,372),(548,432),(526,432)]),('s',[(300,385),(330,385),(330,425),(300,425)])]}   # things that hang free, taken off what's behind them
EYES={'claw':([(478,238),(540,238)],(297,238),13),'brute':([(479,310),(540,310)],(349,307),14),'pounce':([(535,398),(614,398)],(130,400),13),'spit':([(426,330),(580,330)],(219,330),21),'guard0':([(487,379),(530,379)],(277,380),9)}   # his eyes: before, from the side, how wide
BIG={'guard0':{'hd':.76}}
AT['guard0']=dict(pelvis=(0,605,470),chest=(0,450,415),tail1=(0,610,506),tail2=(0,670,596),tail3=(0,690,676),tail4=(0,610,751),tail5=(0,520,756),hip=(60,625,465),knee=(92,685,425),hock=(84,745,500),foot=(95,825,440),sh=(110,445,385),el=(167,565,360),wr=(182,715,305),hd=(0,418,332))
END['guard0']=dict(tail5=((666,425),(656,475)),foot_L=((350,835),(372,840)),foot_R=((350,835),(372,840)),wr_L=((290,830),(290,835)),wr_R=((290,830),(290,835)))
IMP=[('pelvis',-1,(0,600,440)),('chest',0,(0,440,425)),('tail1',0,(0,580,500)),('tail2',2,(0,635,586)),('tail3',3,(0,650,676)),('tail4',4,(0,590,736)),('tail5',5,(0,505,741)),('hip_L',0,(60,610,430)),('knee_L',7,(80,665,405)),('hock_L',8,(77,740,450)),('foot_L',9,(75,815,405)),('hip_R',0,(-60,610,430)),('knee_R',11,(-80,665,405)),('hock_R',12,(-77,740,450)),('foot_R',13,(-75,815,405)),('sh_L',1,(99,418,410)),('el_L',15,(167,550,366)),('wr_L',16,(165,740,340)),('sh_R',1,(-99,418,410)),('el_R',18,(-167,550,366)),('wr_R',19,(-165,740,340)),('hd',1,(0,385,375))]
sm=lambda v:(lambda t:t*t*(3-2*t))(np.clip(v,0,1))
def poly(W,P): m=np.zeros((W,W),np.uint8); [cv2.fillPoly(m,[np.array(p,np.int32)],1) for p in P]; return m>0
class Pic:
    def __init__(p,k):
        p.k=k; p.raw={w:cv2.imread(f'/tmp/{ART[k]}/00-whole/{w}.png',-1) for w in ('front','side','back')}; p.W=p.raw['front'].shape[0]; p.m={}; p.im={}; p.off={}
        for w,q in p.raw.items():
            P=[a for v,a in OFF.get(k,[]) if v==w[0]]
            if w=='back': P=[[(p.W-x-8*0,y) for x,y in a] for v,a in OFF.get(k,[]) if v=='f']
            off=poly(p.W,P); q=q.copy(); q[...,:3]=q[...,:3]; sme=poly(p.W,[a for v,a in SMEAR.get(k,[]) if v==w[0]])
            if sme.any(): in_=(q[...,3]>200)&sme; q[...,:3]=cv2.inpaint(q[...,:3],(sme&(q[...,3]>40)).astype(np.uint8),7,cv2.INPAINT_TELEA); q[...,3]=np.where(sme&(cv2.erode((q[...,3]>90).astype(np.uint8),np.ones((13,13)))==0),0,q[...,3])
            m=(q[...,3]>110)&~off; n,l,st,_=cv2.connectedComponentsWithStats(m.astype(np.uint8)); m=np.isin(l,[i for i in range(1,n) if st[i,4]>150]); p.m[w]=m; p.off[w]=off
            if w=='side' and k in EYES: _,(ex,ey),er=EYES[k]; c=np.zeros((p.W,p.W),np.uint8); cv2.ellipse(c,(ex,ey),(int(er*1.7),int(er*1.5)),0,0,360,1,-1); q[...,:3]=cv2.inpaint(np.where((q[...,3:]>90),q[...,:3],0).astype(np.uint8),c,5,cv2.INPAINT_TELEA)
            keep=(cv2.erode(m.astype(np.uint8),np.ones((5,5),np.uint8))>0).astype(np.float32); o=q[...,:3].astype(np.float32)*keep[...,None]
            for r in (3,5,9,17,33,65,129,257):
                b=cv2.blur(o,(r,r)); g=cv2.blur(keep,(r,r)); z=(keep==0)&(g>1e-4); o[z]=b[z]/g[z][:,None]; keep[z]=1
            p.im[w]=o
def bones(k,d):   # the sculpt's joints and his, in the sculpt's own metres
    s,cx,cy,sx,sy=S[k]; W=1150 if k=='pounce' else 1024; J=d['J']; P=np.array([j[2] for j in J]); Q=P.copy()
    for i,(n,_,p) in enumerate(J):
        b,sd=(n[:-2],n[-1]) if n[-2:] in('_L','_R') else (n,'')
        if b in AT[k]: x,y,z=AT[k][b]; Q[i]=((-x if sd=='L' else x)/s,(cy-y)/s,-(z-W/2-sx)/s)
    return P,Q
def rotto(a,b):
    a=a/np.linalg.norm(a); b=b/np.linalg.norm(b); v=np.cross(a,b); c=a@b; K=np.array([[0,-v[2],v[1]],[v[2],0,-v[0]],[-v[1],v[0],0]]); return np.eye(3)+K+K@K/(1+c)
def pose(k,d):
    s,cx,cy,sx,sy=S[k]; W=1150 if k=='pounce' else 1024; J=d['J']; P,Q=bones(k,d); V=d['v']; nm=[j[0] for j in J]; ch=lambda i:[q for q in range(len(J)) if J[q][1]==i]
    main={'hips':'spine','spine':'chest','chest':'neck','neck':'head','body':'chest'}; X=np.zeros((len(J),len(V),3))
    for i in range(len(J)):
        c=[q for q in ch(i) if nm[q]==main.get(nm[i],nm[q])]; a=b=None
        if len(c)>=1: a,b=P[c[0]]-P[i],Q[c[0]]-Q[i]
        elif nm[i] in END[k]: (x0,y0),(x1,y1)=END[k][nm[i]]; f=lambda x,y:np.array([0,(cy-y)/s,-(x-W/2-sx)/s]); a,b=f(x0,y0)-P[i],f(x1,y1)-Q[i]
        A=np.eye(3)
        if a is not None and np.linalg.norm(a)>.03: u=a/np.linalg.norm(a); st=np.linalg.norm(b)/np.linalg.norm(a); A=rotto(a,b)@(np.eye(3)+(np.clip(st,.6,1.6)-1)*np.outer(u,u))
        A=A*BIG.get(k,{}).get(nm[i],1.); X[i]=(V-P[i])@A.T+Q[i]
    W4=np.zeros((len(V),len(J))); np.put_along_axis(W4,d['ji'],0,1); [np.add.at(W4,(np.arange(len(V)),d['ji'][:,q]),d['jw'][:,q]) for q in range(4)]
    return np.einsum('vj,jvc->vc',W4,X),P,Q
def norms(v,t):
    f=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]); n=np.zeros_like(v); [np.add.at(n,t[:,i],f) for i in range(3)]; _,inv=np.unique(np.round(v,4),axis=0,return_inverse=True); inv=inv.ravel(); a=np.zeros((inv.max()+1,3)); np.add.at(a,inv,n); return a,inv,n/(np.linalg.norm(n,axis=1,keepdims=True)+1e-9)
def px(k,W,view,v):
    s,cx,cy,sx,sy=S[k]
    if view=='side': return np.stack([W/2+sx-v[:,2]*s,sy-v[:,1]*s],1)
    return np.stack([W/2+(cx if view=='front' else -cx)+(-v[:,0] if view=='front' else v[:,0])*s,cy-v[:,1]*s],1)
def sil(p,t,W): im=np.zeros((W,W),np.uint8); [cv2.fillConvexPoly(im,q,1) for q in np.round(p[t]).astype(np.int32)]; return im
def snap(k,pic,v,t,grp,pts,rounds=16):   # drawn out, or in, to his outlines; what's near a place that moves goes with it. pts: joints and such, carried along
    W=pic.W; s=S[k][0]
    def edge(m):
        g=gf(m.astype(np.float32),2.0); gy,gx=np.gradient(g); b=(m>0)&(cv2.erode(m.astype(np.uint8),np.ones((3,3),np.uint8))==0); y,x=np.where(b); n=-np.stack([gx[y,x],gy[y,x]],1); return np.stack([x,y],1).astype(float),n/(np.linalg.norm(n,axis=1,keepdims=True)+1e-9)
    E={w:edge(pic.m[w]) for w in ('front','side')}; T={w:cKDTree(np.hstack([e,n*14])) for w,(e,n) in E.items()}; all_=np.vstack([v,pts]); nv=len(v)
    for r in range(rounds):
        sig=np.interp(r,[0,rounds-1],[.16,.035]); reach=np.interp(r,[0,rounds-1],[55,26])
        for w in ('front','side'):
            p=px(k,W,w,all_[:nv]); m=sil(p,t,W); e,n=edge(m); tr=cKDTree(e); d,i=tr.query(p); on=np.where(d<2.0)[0]
            if len(on)<9: continue
            dd,j=T[w].query(np.hstack([p[on],n[i[on]]*14])); tg=E[w][0][j]; ok=(dd<reach)&((E[w][1][j]*n[i[on]]).sum(1)>.45); on=on[ok]; mv=(tg[ok]-p[on])/s
            offm=pic.off[w][np.clip(p[on][:,1].astype(int),0,W-1),np.clip(p[on][:,0].astype(int),0,W-1)]; on=on[~offm]; mv=mv[~offm]
            D=np.zeros((len(on),3)); D[:,1]=-mv[:,1]; D[:,2 if w=='side' else 0]=-mv[:,0]
            kt=cKDTree(all_[on]); K=min(48,len(on)); q,ii=kt.query(all_,k=K); wt=np.exp(-(q/sig)**2/2)
            if grp is not None: g=np.r_[grp,np.full(len(pts),-1)]; wt*=np.where((g[on][ii]==g[:,None])|(g[:,None]<0),1,.04)
            mvv=(wt[...,None]*D[ii]).sum(1)/(wt.sum(1)+.6)[:,None]; all_=all_+mvv*.7
    return all_[:nv],all_[nv:]
def iou(k,pic,v,t): return {w:round(float((lambda a,b:(a&b).sum()/(a|b).sum())(sil(px(k,pic.W,w,v),t,pic.W)>0,pic.m[w])),3) for w in ('front','side')}

def imp():   # the Shadow Imp's four solid parts, given a skeleton to be bent by
    g=parts('guard0'); s,cx,cy,sx,sy=S['guard0']; f=lambda x,y,z:np.array([-x/s,(cy-y)/s,-(z-512-sx)/s]); J=[(n,p,f(*q)) for n,p,q in IMP]; nm=[j[0] for j in J]; V=[];C=[];T=[];G=[];o=0
    for i,p in enumerate(g['P']): V.append(p['v']);T.append(p['t']+o);C.append(p['c']);G+=[i]*len(p['v']);o+=len(p['v'])
    V=np.vstack(V);T=np.vstack(T);G=np.array(G); own={'body':[q for q in range(15)],'hd':[21],'aL':[18,19,20],'aR':[15,16,17]}; W=np.zeros((len(V),len(J)))
    for i,p in enumerate(g['P']):
        m=G==i
        for q in own[p['name']]:
            c=[r for r in range(len(J)) if J[r][1]==q and r in own[p['name']]]; a=J[q][2]
            if c and nm[q]!='pelvis': b=J[c[0]][2]
            elif nm[q]=='pelvis': b=J[1][2]
            elif nm[q] in END['guard0']: (x0,y0),_=END['guard0'][nm[q]]; b=f(IMP[q][2][0],y0,x0)
            else: b=a+[0,.01,0]
            u=np.clip(((V[m]-a)@(b-a))/((b-a)@(b-a)),0,1); d=np.linalg.norm(V[m]-a-u[:,None]*(b-a),axis=1); W[m,q]=np.exp(-(d/.045)**1.5)*(1.6 if nm[q] in('pelvis','chest') else 1)+1e-9
    i=np.argsort(-W,1)[:,:4]; w=np.take_along_axis(W,i,1); return dict(J=J,v=V,t=T,ji=i,jw=w/w.sum(1,keepdims=True),part=G,names=[p['name'] for p in g['P']],at=[p['at'] for p in g['P']],c=np.vstack(C))
