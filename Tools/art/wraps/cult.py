# The cult's pictures made ready for pieces.py: Zak's mark (the crowned, broken wheel over the goat's head, painted in blood) in place of the
# red eye on everything that carried it, and the High Priest's robe, tabard, necklaces and belt laid together as he wears them.
#   python3 cult.py <the mark, painted.png> <the mark, embroidered.png> <folder of the sets>
import sys,os,shutil,cv2,numpy as np
P=sys.argv[3]+'/'; I=cv2.imread(sys.argv[1]); f=I.astype(int); s=I.shape[0]/700
poly=np.array([(345,2),(400,60),(480,55),(482,170),(500,195),(505,108),(560,108),(600,150),(642,190),(648,265),(610,335),(645,455),(600,470),(560,560),(470,560),(440,640),(380,650),(360,698),(338,698),(320,620),(235,560),(150,545),(92,465),(88,385),(118,345),(55,265),(60,195),(98,180),(128,120),(160,92),(205,180),(212,58),(290,60)])*s
m=np.zeros(I.shape[:2],np.uint8); cv2.fillPoly(m,[poly.astype(np.int32)],1); red=np.clip((f[...,2]-f[...,1]*1.25-18)/40,0,1)*np.clip((175-f[...,1])/40,0,1); MARK=(cv2.GaussianBlur(red.astype(np.float32),(0,0),1.2)*m); r=np.where((MARK>.4).any(1))[0]; c=np.where((MARK>.4).any(0))[0]; MARK=MARK[r[0]:r[-1],c[0]:c[-1]]; INK=I[r[0]:r[-1],c[0]:c[-1]]
def stamp(a,cx,cy,w,wipe=None,k=.92):   # wipe: the box the old mark is in
    a=a.copy()
    if wipe:
        x0,y0,x1,y1=[int(q*a.shape[1]) for q in wipe]; q=a[y0:y1,x0:x1].astype(int); o=((q[...,2]-q[...,1]>55)&(q[...,2]>q[...,1]*1.75)).astype(np.uint8); o=cv2.dilate(cv2.morphologyEx(o,cv2.MORPH_CLOSE,np.ones((5,5),np.uint8)),np.ones((9,9),np.uint8)); full=np.zeros(a.shape[:2],np.uint8); full[y0:y1,x0:x1]=o; a=cv2.inpaint(a,full,7,cv2.INPAINT_TELEA)
    W=a.shape[1]; w=int(w*W); h=int(w*MARK.shape[0]/MARK.shape[1]); M=cv2.resize(MARK,(w,h),interpolation=cv2.INTER_AREA)[...,None]*k; ink=cv2.resize(INK,(w,h),interpolation=cv2.INTER_AREA).astype(float); x,y=int(cx*W-w/2),int(cy*W-h/2); q=a[y:y+h,x:x+w].astype(float); sh=(q.mean(2,keepdims=True)/max(1,q.mean())).clip(.55,1.35); a[y:y+h,x:x+w]=(q*(1-M)+(ink*.55+np.array([16,14,122])*.45)*sh*M).clip(0,255); return a
rd=lambda *p:cv2.resize(cv2.imread(P+'/'.join(p)),(1024,1024),interpolation=cv2.INTER_CUBIC)
def put(a,*p): os.makedirs(os.path.dirname(P+'/'.join(p)),exist_ok=True); cv2.imwrite(P+'/'.join(p),a)
for k in ('thrall','raider','high-priest'):
    d=P+'cult-'+k; shutil.rmtree(d,ignore_errors=True); shutil.copytree(os.path.realpath(P+k),d)
sub=lambda k,n:next(f for f in sorted(os.listdir(P+k)) if f.startswith(n)); R='cult-raider'
q=sub(R,'13'); put(stamp(rd(R,q,'front.png'),.5,.52,.50,(.2,.2,.8,.85)),R,q,'front.png'); q=sub(R,'15'); put(stamp(rd(R,q,'front.png'),.503,.312,.120,(.44,.26,.56,.38)),R,q,'front.png')
H='cult-high-priest'; q=sub(H,'01'); put(stamp(rd(H,q,'front.png'),.505,.44,.118,(.44,.36,.57,.54)),H,q,'front.png'); t=sub(H,'04'); tab=stamp(rd(H,t,'front.png'),.505,.405,.168,(.41,.22,.60,.62)); put(tab,H,t,'front.png'); tab=stamp(rd(H,t,'front.png'),.5,.3,.004,(.40,.20,.61,.64))
# ── the High Priest dressed ── robe, then the dark tunic in its opening, the tabard, the necklaces, the belt
def mask(a):
    b=np.median(np.vstack([a[2:12].reshape(-1,3),a[-12:-2].reshape(-1,3)]),0); m=(np.abs(a.astype(int)-b).max(2)>14).astype(np.uint8); return cv2.morphologyEx(m,cv2.MORPH_CLOSE,np.ones((3,3),np.uint8))
def lay(a,p,cx,top,h):   # a piece over the rest, its middle at cx, its top at `top`, `h` tall (parts of the page)
    b=p if not isinstance(p,tuple) else rd(*p); m=mask(b); r=np.where(m.sum(1)>3)[0]; c=np.where(m.sum(0)>3)[0]; b,m=b[r[0]:r[-1],c[0]:c[-1]],m[r[0]:r[-1],c[0]:c[-1]]; k=h*1024/b.shape[0]; b=cv2.resize(b,None,fx=k,fy=k,interpolation=cv2.INTER_AREA); m=cv2.GaussianBlur(cv2.resize(m.astype(np.float32),(b.shape[1],b.shape[0])),(0,0),.8)[...,None]; x,y=int(cx*1024-b.shape[1]/2),int(top*1024); y1=min(1020,y+b.shape[0]); b,m=b[:y1-y],m[:y1-y]; sh=cv2.GaussianBlur(m[...,0],(0,0),7)[...,None]*.35; q=a[y:y1,x:x+b.shape[1]].astype(float); a[y:y1,x:x+b.shape[1]]=(q*(1-sh)*(1-m)+b*m).clip(0,255)
ro=sub(H,'03'); F=rd(H,ro,'front.png'); B=rd(H,ro,'back.png'); lay(F,(H,sub(H,'05'),'front.png'),.497,.05,.60); b0=rd(H,ro,'front.png'); mm=mask(b0); g=b0.astype(int); keep=((g.max(2)>62)&(mm>0)); keep[:, 430:590]=False; keep=cv2.GaussianBlur(cv2.morphologyEx(keep.astype(np.uint8),cv2.MORPH_CLOSE,np.ones((9,9),np.uint8)).astype(np.float32),(0,0),1.5)[...,None]; F=(F*(1-keep)+b0*keep).astype(np.uint8)
lay(F,tab,.497,.085,.80); lay(F,(H,sub(H,'06'),'front.png'),.497,.045,.34); lay(F,(H,sub(H,'07'),'front.png'),.497,.375,.17); F=stamp(F,.497,.615,.135); lay(B,(H,sub(H,'07'),'back.png'),.497,.375,.16)
S=rd(H,ro,'side.png'); [put(a,H,'20-dressed',n+'.png') for a,n in ((F,'front'),(B,'back'),(S,'side'))]
cv2.imwrite('/tmp/hd/mk.jpg',np.hstack([rd(R,sub(R,'13'),'front.png'),rd(R,sub(R,'15'),'front.png'),F,rd(H,sub(H,'01'),'front.png')])[:, ::1])
