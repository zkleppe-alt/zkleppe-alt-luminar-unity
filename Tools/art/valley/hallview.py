# python3 hview.py <dir> <out.jpg> "x,y,z,tx,ty,tz" ...   (Unity coordinates)
import asyncio,sys,json,base64
from playwright.async_api import async_playwright
A='/home/claude/zkleppe-alt-luminar-unity/Assets/Luminar/Art/Valley/'
PAGE='''<body style="margin:0"><script src="/three.js"></script><script>
(async()=>{const J=await(await fetch('/h.json')).json(),B=await(await fetch('/h.bin')).arrayBuffer();const R=new THREE.WebGLRenderer({antialias:true,preserveDrawingBuffer:true});R.setSize(960,540);document.body.appendChild(R.domElement);
const S=new THREE.Scene();S.background=new THREE.Color(...J.fog);const C=new THREE.PerspectiveCamera(62,960/540,.05,200);let o=0;const wait=[];const L=J.lamps;const am=J.amb;
for(const p of J.parts){const v=new Float32Array(B.slice(o,o+p.n*32));o+=p.n*32;const t=new Uint32Array(B.slice(o,o+p.i*4));o+=p.i*4;const P=new Float32Array(p.n*3),U=new Float32Array(p.n*2),K=new Float32Array(p.n*3);
const glow=p.k.endsWith('+'),own=['flame','candle','gold'].includes(p.k);
for(let i=0;i<p.n;i++){const a=i*8,x=v[a],y=v[a+1],z=v[a+2],nx=v[a+3],ny=v[a+4],nz=v[a+5];P[i*3]=x;P[i*3+1]=y;P[i*3+2]=-z;U[i*2]=v[a+6];U[i*2+1]=v[a+7];let c=[...am];
for(const l of L){const dx=l[0]-x,dy=l[1]-y,dz=l[2]-z,d2=dx*dx+dy*dy+dz*dz,r=l[3];if(d2>r*r)continue;const d=Math.sqrt(d2)||1e-3;let k=Math.max(0,(nx*dx+ny*dy+nz*dz)/d);let f=1-(d2*d2)/(r*r*r*r);k*=f*f/Math.max(.01,d2);for(let q=0;q<3;q++)c[q]+=k*l[4+q];}
for(let q=0;q<3;q++){let w=c[q]; if(glow)w+=.75; if(own)w=1.3; K[i*3+q]=Math.min(2,w);}}
const g=new THREE.BufferGeometry();g.setAttribute('position',new THREE.BufferAttribute(P,3));g.setAttribute('uv',new THREE.BufferAttribute(U,2));g.setAttribute('color',new THREE.BufferAttribute(K,3));g.setIndex(new THREE.BufferAttribute(t,1));
let m;if(p.k[0]=='#')m=new THREE.MeshBasicMaterial({vertexColors:true,color:new THREE.Color(p.k),side:2});else{const n=p.k.replace('+','');const u=await(await fetch('/has/'+n)).text();const T=await new THREE.TextureLoader().loadAsync('/art/'+u);T.wrapS=T.wrapT=1000;T.anisotropy=8;m=new THREE.MeshBasicMaterial({vertexColors:true,map:T,side:u.endsWith('png')?2:0===1?0:2,alphaTest:u.endsWith('png')?.45:0});}
m.onBeforeCompile=s=>{s.fragmentShader=s.fragmentShader.replace('#include <map_fragment>','vec4 t9=texture2D(map,vUv);t9.rgb=pow(t9.rgb,vec3(2.2));diffuseColor*=t9;').replace('#include <encodings_fragment>','gl_FragColor.rgb=pow(gl_FragColor.rgb,vec3(1./2.2));')};
if(p.k[0]=='#')m.onBeforeCompile=s=>{s.fragmentShader=s.fragmentShader.replace('#include <encodings_fragment>','gl_FragColor.rgb=pow(gl_FragColor.rgb*gl_FragColor.rgb,vec3(1./2.2));')};
S.add(new THREE.Mesh(g,m));}
window.shoot=(a)=>{C.position.set(a[0],a[1],-a[2]);C.lookAt(a[3],a[4],-a[5]);R.render(S,C);return R.domElement.toDataURL('image/jpeg',.9)};window.ok=1})().catch(e=>{document.title='ERR '+e;window.ok=2})</script>'''
async def main():
    import os
    d=sys.argv[1]
    async with async_playwright() as p:
        b=await p.chromium.launch(args=["--use-gl=swiftshader","--enable-webgl","--ignore-gpu-blocklist"]); g=await b.new_page(viewport={"width":960,"height":540})
        async def h(r):
            u=r.request.url.split('hall.test')[1]
            if u=='/': await r.fulfill(body=PAGE,content_type='text/html')
            elif u=='/three.js': await r.fulfill(path='/tmp/websurf/node_modules/three/build/three.min.js')
            elif u.startswith('/h.'): await r.fulfill(path=d+u)
            elif u.startswith('/has/'): await r.fulfill(body=next((u[5:]+e for e in('.jpg','.png') if os.path.exists(A+u[5:]+e)),'stone.jpg'))
            elif u.startswith('/art/'): await r.fulfill(path=A+u[5:])
            else: await r.fulfill(body='')
        await g.route('**/*',h); g.on('console',lambda m:print(m.text[:200]) if m.type=='error' else None); await g.goto('http://hall.test/')
        for _ in range(100):
            await g.wait_for_timeout(500)
            if await g.evaluate('window.ok||0'): break
        print(await g.title())
        import cv2,numpy as np; I=[]
        for a in sys.argv[3:]: u=await g.evaluate('a=>shoot(a)',[float(v) for v in a.split(',')]); I.append(cv2.imdecode(np.frombuffer(base64.b64decode(u.split(',')[1]),np.uint8),1))
        if len(I)%2 and len(I)>1: I.append(np.zeros_like(I[0]))
        cv2.imwrite(sys.argv[2],np.vstack([np.hstack(I[i:i+2]) for i in range(0,len(I),2)]) if len(I)>1 else I[0],[1,90])
asyncio.run(main())
