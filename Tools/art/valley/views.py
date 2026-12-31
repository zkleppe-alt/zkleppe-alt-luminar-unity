# Takes the pictures of Hearthvale's trees from eight sides (Art/Valley/views*.png) from the built trees in Web/valley/valley.bin (Show.cs writes it).
# Prints the sizes that go in LuminarSceneBuilder.Grove (Views). Needs playwright, Chrome and three.min.js r128 at /tmp/l3/w. The page it opens is at the foot.
import http.server,threading,functools,os,base64,io,json
from playwright.sync_api import sync_playwright
from PIL import Image
import numpy as np
R='/home/claude/zkleppe-alt-luminar-unity'
class H(http.server.SimpleHTTPRequestHandler):
    def translate_path(s,p):
        p=p.split('?')[0]
        if p.startswith('/art/'): return R+'/Assets/Luminar/Art/Valley/'+p[5:]
        if p.startswith('/valley.'): return R+'/Web/valley'+p
        if p=='/three.min.js': return '/tmp/l3/w/three.min.js'
        os.makedirs('/tmp/tb',exist_ok=True); open('/tmp/tb/bake.html','w').write(PAGE); return '/tmp/tb/bake.html'
    def log_message(*a): pass
srv=http.server.ThreadingHTTPServer(('127.0.0.1',8791),H); threading.Thread(target=srv.serve_forever,daemon=True).start()
PAGE=r'''<canvas id=c></canvas><script src="/three.min.js"></script><script>
const S=4, CELL=256, N=8;
window.run=async function(kind){
 const j=await (await fetch('/valley.json')).json(), bin=await (await fetch('/valley.bin')).arrayBuffer(); let at=0; const scene=new THREE.Scene(); let maxR=0,top=0; const tl=new THREE.TextureLoader();
 for(const p of j.parts){ const pos=new Int16Array(bin,at,p.n*4); at+=p.n*8; at+=p.n*4; const uv=new Float32Array(bin,at,p.n*2); at+=p.n*8; const ix=new Uint32Array(bin,at,p.i); at+=p.i*4; const k=p.k.split(':'); if(k[0]!=='tree'||k[1]!==kind) continue;
  const P=new Float32Array(p.n*3); for(let i=0;i<p.n;i++){ for(let q=0;q<3;q++)P[i*3+q]=pos[i*4+q]/200; maxR=Math.max(maxR,Math.hypot(P[i*3],P[i*3+2])); top=Math.max(top,P[i*3+1]); }
  const g=new THREE.BufferGeometry(); g.setAttribute('position',new THREE.BufferAttribute(P,3)); g.setAttribute('uv',new THREE.BufferAttribute(uv.slice(),2)); g.setIndex(new THREE.BufferAttribute(ix.slice(),1));
  const cut=/leaf/.test(k[2]); const t=await new Promise(r=>tl.load('/art/'+k[2]+(cut?'.png':'.jpg'),r)); t.wrapS=t.wrapT=cut?THREE.ClampToEdgeWrapping:THREE.RepeatWrapping; t.anisotropy=8; scene.add(new THREE.Mesh(g,new THREE.MeshBasicMaterial({map:t,alphaTest:cut?0.45:0,side:THREE.DoubleSide}))); }
 const half=Math.max(maxR,(top+0.4)/2)*1.03, r=new THREE.WebGLRenderer({canvas:c,alpha:true,antialias:false,preserveDrawingBuffer:true}); r.setSize(CELL*S*4,CELL*S*2,false); r.setClearColor(0,0); r.autoClear=false; r.clear(); r.setScissorTest(true);
 const mid=top-half+0.05*half; const cam=new THREE.OrthographicCamera(-half,half,half,-half,0.1,60);
 for(let v=0;v<N;v++){ const a=v/N*Math.PI*2; cam.position.set(Math.sin(a)*30,mid,-Math.cos(a)*30); cam.lookAt(0,mid,0); const x=(v%4)*CELL*S,y=(v<4?1:0)*CELL*S; r.setViewport(x,y,CELL*S,CELL*S); r.setScissor(x,y,CELL*S,CELL*S); r.render(scene,cam); }
 return {half,mid,top,maxR,url:c.toDataURL('image/png')}; }
</script>
'''
if __name__=='__main__':
  with sync_playwright() as p:
    b=p.chromium.launch(executable_path='/usr/bin/google-chrome',args=['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--no-sandbox']); pg=b.new_page(); pg.on('console',lambda m:print(m.text) if m.type=='error' else None); out={}
    for k in 'oak birch pine apple willow'.split():
        pg.goto('http://127.0.0.1:8791/bake.html'); d=pg.evaluate('k=>run(k)',k); im=Image.open(io.BytesIO(base64.b64decode(d.pop('url').split(',')[1]))).convert('RGBA'); out[k]=d
        a=np.asarray(im).astype(float); al=(a[...,3:]>127)*1.0; h,w=a.shape[0]//4,a.shape[1]//4
        lin=(a[...,:3]/255)**2.2; f=lambda x:x.reshape(h,4,w,4,-1).mean((1,3)); A=f(al); C=f(lin*al)/np.maximum(A,1e-6); m=A[...,0]>0
        for _ in range(24):   # spread the leaves' colour out past the edge, so no dark rim creeps in as it shrinks
            if m.all(): break
            s=np.zeros_like(C); n=np.zeros(m.shape)
            for dy,dx in((0,1),(0,-1),(1,0),(-1,0)): mm=np.roll(m,(dy,dx),(0,1)); s+=np.roll(C*m[...,None],(dy,dx),(0,1)); n+=mm
            new=(~m)&(n>0); C[new]=s[new]/n[new][:,None]; m|=new
        C[~m]=C[A[...,0]>0.5].mean(0); o=np.concatenate([np.clip(C,0,1)**(1/2.2)*255,A*255],-1).round().astype('uint8'); Image.fromarray(o).save(f'{R}/Assets/Luminar/Art/Valley/views{k}.png',optimize=True)
    print(json.dumps(out)); b.close()
