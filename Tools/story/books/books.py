# The puppet books: one for each general, in the hidden library under each town's chapel. They're made with the opening storybook's own engine (the browser game's intro.js, only read), with their own words and scenes.
#   python3 Tools/story/books/books.py <intro.js> aiden            -> Assets/Luminar/Resources/Books/aiden_*.jpg (cover, page0.., show<page>_<sheet>) and aiden.json (how long each page is)
#   python3 Tools/story/books/books.py <intro.js> aiden try out.jpg [page,page..]   -> a sheet to look at
import sys, io, os, re, json, base64
from playwright.sync_api import sync_playwright
from PIL import Image
here = os.path.dirname(os.path.abspath(__file__)); root = os.path.abspath(here + '/../../..'); src, name = sys.argv[1], sys.argv[2]; TRY = len(sys.argv) > 3 and sys.argv[3] == 'try'; FPS = 6; BOX = (1018, 140, 1680, 845)
s = open(src).read(); book = open(f'{here}/{name}.js').read(); curt = base64.b64encode(open(root + '/Tools/story/books/curtains.png', 'rb').read()).decode()
def sub(a, b, n=1): global s; assert a in s, a[:60]; s = s.replace(a, b, n)
s = re.sub(r'const BEATS=\[.*?\];\n', 'let BEATS=[];\n', s, 1, re.S); sub('const TOT=BEATS.reduce((a,b)=>a+b.d,0), FADE', 'const FADE')
sub('  // ── the six pictures', '  const BOOK=BOOKDEF({sky,glow,ridge,rays,cloud,stars,pine,oak,house,castle,piece,pin,rod,thread,RR,limb,dove,knight,horse,demon,figure,sm,mix,rnd,W,H,TAU}); BEATS=BOOK.pages; const TOT=BEATS.reduce((a,b)=>a+b.d,0);\n  // ── the six pictures')
sub('const SC=[scene0,scene1,scene2,sceneE,scene3,scene4,scene5];', 'const SC=BEATS.map(b=>b.draw);'); s = re.sub(r'const FOCUS=\[.*?\];', 'const FOCUS=BEATS.map(b=>b.at||(()=>640));', s, 1, re.S)
s = s.replace("'The Kingdom’s'", 'BOOK.title[0]').replace("'Last Knight'", 'BOOK.title[1]'); sub("'a tale told in the old way, with puppets,'", 'BOOK.sub[0]'); sub("'for the one who would carry the light'", 'BOOK.sub[1]')
s = s.replace('String(2+i*2)', 'String(2+(BEATS[i].n===undefined?i:BEATS[i].n)*2)').replace('String(3+i*2)', 'String(3+(BEATS[i].n===undefined?i:BEATS[i].n)*2)')
# the little stage: his blue curtains draw back as each page begins, under a gilt board
sub("SC[i](g,t,p); g.restore();", """SC[i](g,t,p); g.restore(); { const o=sm((t-0.35)/1.3), cw=mix(fw*0.52,fw*0.15,o), sw=Math.sin(t*3)*fw*0.004*(1-o); g.save(); g.beginPath(); g.rect(fx,fy,fw,fh); g.clip(); g.shadowColor='rgba(0,0,0,.5)'; g.shadowBlur=fw*0.03; const I=window.CURT, a=I.width, b=I.height; g.drawImage(I,a*0.035,b*0.065,a*0.33,b*0.93,fx-fw*0.02+sw,fy-fh*0.01,cw,fh*1.04); g.drawImage(I,a*0.635,b*0.065,a*0.33,b*0.93,fx+fw*1.02-cw-sw,fy-fh*0.01,cw,fh*1.04);
      const v=fh*0.085; g.fillStyle='#1f3f86'; g.beginPath(); g.moveTo(fx,fy); g.lineTo(fx+fw,fy); g.lineTo(fx+fw,fy+v*0.7); for(let q=6;q>0;q--) g.quadraticCurveTo(fx+fw*(q-0.5)/6,fy+v*1.5,fx+fw*(q-1)/6,fy+v*0.7); g.closePath(); g.fill(); g.shadowColor='transparent'; g.strokeStyle='#e8c25a'; g.lineWidth=fw*0.008; g.stroke(); g.restore(); }""")
s = s.replace('return {play,', 'return {BOOK,set9(t){ offs=t; },play,')
html = f'<!doctype html><meta charset=utf8><body style="margin:0;background:#000"><script>window.CURT=new Image();CURT.src="data:image/png;base64,{curt}";let BOOKDEF;</script><script>{book}</script><script>{s};window.INTRO=INTRO</script>'
tmp = f'/tmp/book_{name}.html'; open(tmp, 'w').write(html)
if not TRY:   # and to read on a phone: the same book played live, both its endings in turn
    os.makedirs(root + '/Web/book', exist_ok=True); open(root + '/Web/book/index.html', 'w').write(html.replace('<meta charset=utf8>', '<meta charset=utf8><meta name=viewport content="width=device-width,initial-scale=1,viewport-fit=cover"><title>How General Aiden Fell</title>') + '''<button id=again style="position:fixed;inset:0;margin:auto;width:230px;height:64px;font:22px Georgia,serif;color:#f2d58a;background:#6e2a22;border:2px solid #c9a24a;border-radius:10px">Open the book</button><script>again.onclick=()=>{again.style.display='none';INTRO.play(()=>{again.style.display=''})}</script>''')
with sync_playwright() as p:
    b = p.chromium.launch(); g = b.new_page(viewport={'width': 1920, 'height': 1080}); g.on('pageerror', lambda e: print('ERR', str(e)[:300])); g.goto('file://' + tmp); g.wait_for_timeout(300); g.evaluate('CURT.decode()')
    D = g.evaluate('INTRO.BEATS.map(b=>b.d)'); COVER = g.evaluate('INTRO.total') - sum(D); g.evaluate("window.at9=0; performance.now=()=>1000+window.at9*1000")
    def shot(t):   # one picture at a moment, each from a fresh opening of the book, held still
        g.evaluate("""t=>new Promise(r=>{ window.at9=t; const e=document.getElementById('intro'); if(!window.on9){ INTRO.play(null,{at:t,freeze:true}); window.on9=1; } INTRO.set9(t); requestAnimationFrame(()=>requestAnimationFrame(()=>r())) })""", t)
        return Image.open(io.BytesIO(base64.b64decode(g.evaluate("document.querySelector('#intro canvas').toDataURL('image/jpeg',.95)").split(',')[1]))).convert('RGB')
    starts = [COVER + sum(D[:i]) for i in range(len(D))]
    if len(sys.argv) > 3 and sys.argv[3] == 'puppets': D = []
    if TRY:
        want = [int(v) for v in sys.argv[5].split(',')] if len(sys.argv) > 5 else list(range(len(D))); C = 5; im = Image.new('RGB', (C * 400, len(want) * 426))
        for r, i in enumerate(want):
            for k in range(C): f = shot(starts[i] + D[i] * [.16, .36, .56, .76, .97][k]); im.paste(f.crop(BOX).resize((398, 424)), (k * 400, r * 426))
        im.save(sys.argv[4], quality=88); shot(starts[0] + 5).save(sys.argv[4].replace('.jpg', '_book.jpg')); shot(.05).save(sys.argv[4].replace('.jpg', '_cover.jpg'))
    else:
        out = root + '/Assets/Luminar/Resources/Books'; os.makedirs(out, exist_ok=True); D and shot(COVER - .05).save(f'{out}/{name}_page0.jpg', quality=86); D and shot(.05).save(f'{out}/{name}_cover.jpg', quality=86); D and json.dump({'seconds': D}, open(f'{out}/{name}.json', 'w'))
        for i, d in enumerate(D):
            n = int(d * FPS); shot(starts[i] + min(d - 1, 3)).save(f'{out}/{name}_page{i + 1}.jpg', quality=86)
            for a in range(0, n, 16):
                at = Image.new('RGB', (2048, 2048))
                for k in range(16): at.paste(shot(starts[i] + min(a + k, n - 1) / FPS + (1.06 if a + k == 0 else 0) * 0).crop(BOX).resize((512, 512), Image.LANCZOS), ((k % 4) * 512, (k // 4) * 512))
                at.save(f'{out}/{name}_show{i + 1}_{a // 16}.jpg', quality=55, optimize=True)
            print(i + 1, n, flush=True)
        # the two puppets, for the pop-up book on the table
        q = g.evaluate("""()=>{ const k=document.createElement('canvas'); k.width=1024; k.height=512; const c=k.getContext('2d'); c.save(); c.translate(230,480); c.scale(1.84,1.84); INTRO.BOOK.puppets.aiden(c); c.restore(); c.save(); c.translate(740,470); c.scale(2.2,2.2); INTRO.BOOK.puppets.imp(c); c.restore(); return k.toDataURL('image/png'); }"""); Image.open(io.BytesIO(base64.b64decode(q.split(',')[1]))).save(f'{root}/Assets/Luminar/Art/Valley/puppets.png')
    b.close()
