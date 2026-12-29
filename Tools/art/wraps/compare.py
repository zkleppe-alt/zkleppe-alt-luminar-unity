# his T-pose beside the artist's: tp.py out key,key..   rows: art front, ours front, art side, ours side, art helm front, ours, art helm side, ours
import asyncio,sys,cv2,numpy as np
from playwright.async_api import async_playwright
D=dict(azure='01-luminar-knight',crimson='02-harvest-crimson',forest='03-fold-green',sable='04-vigil-sable',argent='05-argent-plate',gilt='06-sunfall-gilt',stormward='07-stormward-plate',fallen='08-fallen-plate',champion='09-champions-plate',ranger='10-rangers-watch',deepwater='11-deepwater-pearl',gideon='12-gideons-three-hundred',wyrm='13-wyrmslayer',guardian='14-bearskin-guardian',winter='15-winter-wolf',robby='16-robbys-demise',glory='17-armor-of-god')
KEYS=sys.argv[2].split(',')
def ref(k,v):
    import glob
    if k=='joshua':
        a=cv2.imread('/mnt/user-data/uploads/c26bbfa2-image.png'); s=a.shape; box={'front':(960/1916-.5+.5,0,0,0)}
        x={'front':(0,790),'side':(790,1130),'back':(1130,1916)}.get(v)
        if v=='helmet-front': return a[40:290,270:560]
        if v=='helmet-side': return a[40:290,820:1080]
        return a[40:745,x[0]:x[1]]
    d='/tmp/ref/'+D[k]; n=D[k][3:]; f=glob.glob(f'{d}/{n}-{v}.jpg') or glob.glob(f'{d}/{v}.png'); return cv2.imread(f[0]) if f else np.full((300,300,3),200,np.uint8)
def crop(a,H,W):
    bg=np.median(np.vstack([a[:6].reshape(-1,3),a[:, :4].reshape(-1,3)]),0); m=(np.abs(a.astype(int)-bg).max(2)>28).astype(np.uint8); m=cv2.morphologyEx(m,cv2.MORPH_OPEN,np.ones((5,5),np.uint8)); r=np.where(m.sum(1)>5)[0]; c=np.where(m.sum(0)>5)[0]
    if len(r) and len(c): a=a[r[0]:r[-1]+1,c[0]:c[-1]+1]
    k=min(H/a.shape[0],W/a.shape[1]); a=cv2.resize(a,None,fx=k,fy=k,interpolation=cv2.INTER_AREA); o=np.full((H,W,3),205,np.uint8); y=H-a.shape[0]; x=(W-a.shape[1])//2; o[y:,x:x+a.shape[1]]=a; return o
async def main():
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path='/usr/bin/google-chrome',args=["--use-gl=swiftshader","--enable-unsafe-swiftshader","--ignore-gpu-blocklist"])
        pg=await b.new_page(viewport=dict(width=900,height=900)); er=[]; pg.on("pageerror",lambda e:er.append(e.stack[:300]))
        await pg.route("https://cdnjs.cloudflare.com/**",lambda r:r.fulfill(path="/tmp/websurf/node_modules/three/build/three.min.js",content_type="application/javascript"))
        await pg.add_init_script("window.LOOK_STOP=true"); await pg.goto("http://localhost:8773/look/index.html"); await pg.wait_for_timeout(1200)
        await pg.evaluate("""['top','ui','front'].forEach(i=>document.getElementById(i).style.display='none');window.go=s=>{const r=LOOK.R.render;LOOK.R.render=()=>{};for(let t=0;t<s;t+=1/60)LOOK.draw(1/60);LOOK.R.render=(s,c)=>{const J=LOOK.K.man.J;if(TP){for(const n in J)if(!/fing|tip|thumb/.test(n))J[n].rotation.set(0,0,0);J.upperarm_l.rotation.z=1.5;J.upperarm_r.rotation.z=-1.5;J.half_l.rotation.z=.9;J.half_r.rotation.z=-.9}
          s.traverse(o=>{if(o.isMesh||o.isSprite||o.isPoints){let q=o,m=false;while(q){if(q===LOOK.K.man.root)m=true;q=q.parent}if(!m)o.visible=false}});c.clearViewOffset();const f=c.fov;c.fov=8;c.position.set(Math.sin(YA)*DD,YY,Math.cos(YA)*DD);c.lookAt(0,YY,0);c.near=.5;c.far=60;c.updateProjectionMatrix();s.fog=null;s.background=new THREE.Color('#c4c6c8');s.updateMatrixWorld(true);r.call(LOOK.R,s,c);c.fov=f};LOOK.draw(1/60);LOOK.R.render=r};
        window.put=k=>new Promise(r=>WRAPS.load(k,ok=>{SOFT.off(LOOK.K.scene);SOFT.tall(LOOK.K.man,1.17);LOOK.K.clothe(WRAPS.BY[k]);SOFT.on(LOOK.K.scene);r(ok)}));0""")
        rows=[]
        for k in KEYS:
            await pg.evaluate("k=>put(k)",k); row=[]
            for v,ya,yy,dd,tp,w in (('front',0,1.05,17,1,430),('side',1.5708,1.05,17,1,230),('back',3.1416,1.05,17,1,430),('helmet-front',0,1.80,4.4,0,300),('helmet-side',1.5708,1.80,4.4,0,300)):
                await pg.evaluate("([ya,yy,dd,tp])=>{YA=ya;YY=yy;DD=dd;TP=tp;LOOK.S.act='stand';LOOK.yaw=ya;go(.35)}",[ya,yy,dd,tp]); s=await pg.screenshot(); a=cv2.imdecode(np.frombuffer(s,np.uint8),1)
                if v.startswith('helm'): ours=cv2.resize(a[:, :],(300,300)); r=crop(ref(k,v),300,300)
                else: ours=crop(a,300 if 0 else 430,w); r=crop(ref(k,v),430,w)
                P=np.full((430,w,3),205,np.uint8); Q=P.copy(); P[430-r.shape[0]:]=r; Q[430-ours.shape[0]:]=ours; row+=[P,Q]
            row=np.hstack(row); cv2.putText(row,k,(6,24),0,.8,(0,0,200),2); rows.append(row)
        cv2.imwrite(sys.argv[1],np.vstack(rows)); print(er[:3]); await b.close()
asyncio.run(main())
