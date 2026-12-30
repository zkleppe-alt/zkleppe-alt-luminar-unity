import base64
from playwright.sync_api import sync_playwright
from PIL import Image; import io,os
OUT='/home/claude/zkleppe-alt-luminar-unity/Assets/Luminar/Resources/Intro'; os.makedirs(OUT,exist_ok=True)
D=[8.5,11,8.5,9.5,10,9.5,7]; FPS=6; BOX=(1018,140,1680,845); COVER=None
with sync_playwright() as p:
    b=p.chromium.launch(); g=b.new_page(viewport={'width':1920,'height':1080}); g.goto('file:///tmp/in/p.html')
    g.evaluate('INTRO.play(null,{at:3.6,freeze:true})'); g.add_style_tag(content='#intro .skip,#intro .hint{display:none!important}#intro{opacity:1!important;transition:none!important}'); g.wait_for_timeout(1500)
    tot=g.evaluate('INTRO.total'); COVER=tot-sum(D); print('cover',COVER)
    def shot(t):
        g.evaluate("t=>new Promise(r=>{INTRO.set(t);requestAnimationFrame(()=>requestAnimationFrame(()=>r()))})",t)
        return Image.open(io.BytesIO(base64.b64decode(g.evaluate("document.querySelector('#intro canvas').toDataURL('image/jpeg',.95)").split(',')[1]))).convert('RGB')
    shot(COVER-0.05).save(OUT+'/page0.jpg',quality=88); (None or shot(0.05)).save(OUT+'/cover.jpg',quality=88)
    s=COVER
    for i,d in enumerate(D):
        n=int(d*FPS); shot(s+min(d-1.0,3)).save(f'{OUT}/page{i+1}.jpg',quality=88)
        for a in range(0,n,16):
            at=Image.new('RGB',(2048,2048))
            for k in range(16):
                f=min(a+k,n-1); im=shot(s+max(f/FPS, 0.0) if True else 0)
                at.paste(im.crop(BOX).resize((512,512),Image.LANCZOS),((k%4)*512,(k//4)*512))
            at.save(f'{OUT}/show{i+1}_{a//16}.jpg',quality=80)
        s+=d; print(i,n,flush=True)
