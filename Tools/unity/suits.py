"""The suits of armor (Web/forge/wraps), made ready for Unity: Assets/Luminar/Resources/Suits/<key>.bytes (the shape, the cloth nets, his hands),
<key>_paint.bytes and <key>_form.bytes (the two pictures, as jpg). The figures are turned to Unity's hand here (his left is -x), so the C# reads them as they are.
    python3 Tools/unity/suits.py [key ...]        needs the Web folder served on localhost:8773 and Chrome (for his hands, which the page itself rounds off)"""
import asyncio, base64, gzip, json, os, re, struct, sys
import numpy as np
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')); SRC = ROOT + '/Web/forge/wraps'; OUT = ROOT + '/Assets/Luminar/Resources/Suits'
KIND = dict(P='<i2', Q='<i2', SQ='<i2', U='<u2', I='<u2', SP='<i2', SU='<u2', SI='<u2', N='i1', S='u1', W='u1', SN='i1', SK='u1', Y='u1', Gsword='<u2', Gscab='<u2')
KEYS = sys.argv[1:] or sorted(f[:-9] for f in os.listdir(SRC) if f.endswith('_shape.js'))
def b64(n): return base64.b64decode(re.search(r'=\s*"([^"]+)"', open(f'{SRC}/{n}.js').read())[1])
async def hands(keys):
    from playwright.async_api import async_playwright
    async with async_playwright() as p:
        b = await p.chromium.launch(executable_path='/usr/bin/google-chrome', args=["--use-gl=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"]); pg = await b.new_page()
        await pg.route("https://cdnjs.cloudflare.com/**", lambda r: r.fulfill(path="/tmp/websurf/node_modules/three/build/three.min.js", content_type="application/javascript"))
        await pg.add_init_script("window.LOOK_STOP=true"); await pg.goto("http://localhost:8773/look/index.html"); await pg.wait_for_timeout(1500); out = {}
        for k in keys:
            out[k] = await pg.evaluate("""k=>new Promise((r,x)=>WRAPS.load(k,ok=>{ if(!ok) return x(k); LOOK.K.clothe(WRAPS.BY[k]); let s=null; LOOK.K.man.root.traverse(o=>{ if(o.isSkinnedMesh&&o.userData.noink) s=o; }); const a=s.geometry.attributes, f=q=>Array.from(q.array); r({p:f(a.position),n:f(a.normal),c:f(a.color),s:f(a.skinIndex),w:f(a.skinWeight),i:Array.from(s.geometry.index.array)}); }))""", k)
        await b.close(); return out
def flip(t): t = np.array(t).reshape(-1, 3); return t[:, [0, 2, 1]]
def pack(k, H):
    b = b64(k + '_shape'); n = struct.unpack('<I', b[:4])[0]; h = json.loads(b[4:4 + n]); at = 4 + n; o = {}
    for name, c in h['at']: t = np.dtype(KIND[name]); o[name] = np.frombuffer(b, t, c, at); at += c * t.itemsize
    def v3(a, t): a = np.array(a).reshape(-1, 3).copy(); a[:, 0] = -a[:, 0]; return a.astype(t).tobytes()
    w = [b'LSUT', struct.pack('<i', 2 if h.get('real') else 1)]; add = w.append; br = h.get('broad') or {}
    add(struct.pack('<3f', float(h['steel']), br.get('arm', 0), br.get('leg', 0))); nv = len(o['P']) // 3; add(struct.pack('<iBB', nv, 'Q' in o, 'Y' in o)); add(v3(o['P'], '<i2'))
    if 'Q' in o: add(v3(o['Q'], '<i2'))
    add(v3(np.clip(o['N'].astype(int), -127, 127), 'i1')); add(o['U'].astype('<u2').tobytes()); add(o['S'].tobytes()); add(o['W'].tobytes())
    if 'Y' in o: add(o['Y'].tobytes())
    def tri(a): a = flip(a).astype('<u2'); add(struct.pack('<i', a.size)); add(a.tobytes())
    tri(o['I'])
    ns = len(o['SP']) // 3 if 'SP' in o else 0; add(struct.pack('<iB', ns, 'SQ' in o and ns > 0))
    if ns:
        add(v3(o['SP'], '<i2'))
        if 'SQ' in o: add(v3(o['SQ'], '<i2'))
        add(v3(np.clip(o['SN'].astype(int), -127, 127), 'i1')); add(o['SU'].astype('<u2').tobytes()); add(o['SK'].tobytes()); tri(o['SI'])
    N = h['nets'] if ns else []; add(struct.pack('<i', len(N)))
    for i, q in enumerate(N):
        g = [np.array(q['g'], float)]; g += [np.array(h['nets2'][i], float)] if h.get('nets2') else [g[0]]
        add(struct.pack('<BbBBBBBf', ['skirt', 'cape', 'flapl', 'flapr'].index(q['kind']), q['side'], ['pelvis', 'spine_03'].index(q['bone']), q['pin'], q['nu'], q['nv'], 1 if q.get('fur') else 0, q['pad']))
        for a in g: assert a.shape == (q['nv'] + 1, q['nu'] + 1, 3), a.shape; add(v3(a, '<f4'))
    for name in ('Gsword', 'Gscab'): tri(o.get(name, []) if name in o else np.zeros(0, int))
    P = h.get('parts') or {}; add(struct.pack('<i', len(P)))
    for name, r in P.items(): e = name.encode(); add(struct.pack('<B', len(e)) + e + struct.pack('<i', len(r)) + np.array(r, '<i4').tobytes())
    # his hands: only the points his hands use
    ix = np.array(H['i']); use, inv = np.unique(ix, return_inverse=True); g = lambda a, m: np.array(a, float).reshape(-1, m)[use]
    add(struct.pack('<i', len(use))); add(v3(g(H['p'], 3), '<f4')); add(v3(np.round(g(H['n'], 3) * 127), 'i1')); add(np.clip(np.round(g(H['c'], 3) * 255), 0, 255).astype('u1').tobytes()); add(g(H['s'], 4).astype('u1').tobytes()); add(np.round(g(H['w'], 4) * 255).astype('u1').tobytes()); tri(inv)
    raw = b''.join(w); z = gzip.compress(raw, 9, mtime=0); open(f'{OUT}/{k}.bytes', 'wb').write(z)
    for p in ('paint', 'form'): open(f'{OUT}/{k}_{p}.bytes', 'wb').write(b64(f'{k}_{p}'))
    print(k, nv, ns, len(N), len(use), len(raw) // 1024, '->', len(z) // 1024, 'KB', [(q['kind'], q['nu'], q['nv']) for q in N], 'sword' if 'Gsword' in o else '')
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); got = asyncio.run(hands(KEYS))
    for k in KEYS: pack(k, got[k])
