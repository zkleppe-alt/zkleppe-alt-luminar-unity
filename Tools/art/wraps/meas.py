import sys; from base import *; import json
def side_frame(i,sf,Hf):
    a=load(i,'side-nocape'); m=mask(a); rows=np.where(m.sum(1)>8)[0]; fy=rows.max(); top=rows.min(); s=sf*Hf/(fy-top); ft=np.where(m[int(fy-22):int(fy-6)].any(0))[0]; an=np.where(m[int(fy-.27/s)])[0]; ac=(an.min()+an.max())/2; left=(ac-ft.min())>(ft.max()-ac)
    if left: a=a[:,::-1]; m=m[:,::-1]; ft=1023-ft
    heel=ft.min(); return a,m,fy,heel,s      # now he looks to the right: z = (x-heel)*s - .095
def match(small,sm,big,bm,scales):   # where the big picture of his head sits on the small one
    best=(-9,); top=np.where(sm.sum(1)>3)[0].min()
    for k in scales:
        t=cv2.resize(big,None,fx=k,fy=k,interpolation=cv2.INTER_AREA).astype(np.float32); tm=cv2.resize(bm.astype(np.float32),None,fx=k,fy=k,interpolation=cv2.INTER_AREA); ys,xs=np.where(tm>.5); y0,y1,x0,x1=ys.min(),ys.max()+1,xs.min(),xs.max()+1; t=t[y0:y1,x0:x1]; tm=(tm[y0:y1,x0:x1]>.5).astype(np.float32)
        lo=max(0,top-6); sub=small[lo:top+7+t.shape[0]]
        if sub.shape[0]<t.shape[0] or t.shape[0]>=small.shape[0] or t.shape[1]>=small.shape[1]: continue
        r=cv2.matchTemplate(sub.astype(np.float32),t,cv2.TM_CCOEFF_NORMED,mask=cv2.merge([tm]*3)); r[~np.isfinite(r)]=-1; _,v,_,p=cv2.minMaxLoc(r)
        if v>best[0]: best=(v,k,p[0]-x0,p[1]+lo-y0)
    return best
def frames(i):
    a=load(i,'front-nocape'); m=mask(a); fy,ay,cx,x0,x1,s=frame(m); rows=np.where(m.sum(1)>8)[0]; Hf=fy-rows.min(); sa,sm,sfy,heel,ss=side_frame(i,s,Hf); F=dict(front=(a,m,cx,fy,s)); F['side']=(sa,sm,heel+.095/ss,sfy,ss)
    b=load(i,'back-nocape'); bm=mask(b); bfy,bay,bcx,_,_,bs=frame(bm); F['back']=(b[:,::-1],bm[:,::-1],1023-bcx,bfy,bs)     # turned about, so his left is on the right in all of them
    hf=load(i,'helmet-front'); hm=mask(hf,False); H=int(fy-1.45/s); sc=np.arange(.14,.34,.004); v=match(a[:H],m[:H],hf,hm,sc); F['hfront']=(hf,hm,(cx-v[2])/v[1],(fy-v[3])/v[1],s*v[1]); hs=load(i,'helmet-side'); hsm=mask(hs,False); H=int(sfy-1.45/ss); c=[match(sa[:H],sm[:H],q,qm,sc)+(f,) for f,(q,qm) in enumerate([(hs,hsm),(hs[:,::-1].copy(),hsm[:,::-1].copy())])]; w=max(c); 
    if w[4]: hs,hsm=hs[:,::-1].copy(),hsm[:,::-1].copy()
    X0=F['side'][2]; F['hside']=(hs,hsm,(X0-w[2])/w[1],(sfy-w[3])/w[1],ss*w[1]); F['q']=(round(v[0],2),round(v[1],3),round(w[0],2),round(w[1],3),w[4]); return F
def crop(f,x0,x1,y0,y1,px=700,back=(60,20,60)):
    a,m,cx,fy,s=f; a=a.copy(); a[m==0]=back; w=int(px*(x1-x0)/(y1-y0)); M=np.array([[ (x1-x0)/w/s,0,cx+x0/s],[0,(y1-y0)/px/s,fy-y1/s]],np.float32); return cv2.warpAffine(a,M,(w,px),flags=cv2.INTER_LINEAR|cv2.WARP_INVERSE_MAP,borderValue=back)
def grid(im,x0,x1,y0,y1,st):
    h,w=im.shape[:2]; P=lambda x,y:(int((x-x0)/(x1-x0)*w),int((y1-y)/(y1-y0)*h))
    for k in range(int(np.ceil(x0/st)),int(x1/st)+1): x=k*st; c=(0,255,255) if k%2==0 else (0,130,130); cv2.line(im,P(x,y0),P(x,y1),c,1); k%2==0 and cv2.putText(im,f'{x:.2f}'.replace('0.','.'),(P(x,0)[0]+2,h-6),0,.42,(255,255,255),1)
    for k in range(int(np.ceil(y0/st)),int(y1/st)+1): y=k*st; c=(0,255,255) if k%2==0 else (0,130,130); cv2.line(im,P(x0,y),P(x1,y),c,1); k%2==0 and cv2.putText(im,f'{y:.2f}',(2,P(0,y)[1]-2),0,.42,(255,255,255),1)
    return im
