# Every ship the shipwright can build, out of the phone's sailing game (Web/sail: look.js's Ship) for Unity: four bodies, four rigs, a bare bow or a carved one, and the carvings. Each piece is kept once.
# A point's colour is a fixed one, or so much of her paint (main) or her trim, so that five hulls need only one shape. Also the gull, the fish, the shipwright's staging and the sails' pictures.
#   python3 Tools/sail/ships.py      (wants what bake.py wants).   Writes Resources/Sail/ships.bytes (gzip: a JSON head, then the pieces) and Resources/Sail/sail_*.png.   Read by LuminarShipyard.cs
import base64, gzip, hashlib, io, json, os, struct, threading, functools, http.server
import numpy as np
from PIL import Image
from playwright.sync_api import sync_playwright
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..') + '/'; THREE = os.environ.get('THREE', '/tmp/l3/w/three.min.js'); OUT = R + 'Assets/Luminar/Resources/Sail/'
class Quiet(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *a): pass
srv = http.server.ThreadingHTTPServer(('127.0.0.1', 0), functools.partial(Quiet, directory=R + 'Web')); threading.Thread(target=srv.serve_forever, daemon=True).start()
JS = r'''() => {
  const S = SAIL, L = SAILOOK, b64 = a => { const u = new Uint8Array(a.buffer, a.byteOffset, a.byteLength); let s = ''; for (let i = 0; i < u.length; i += 8192) s += String.fromCharCode.apply(null, u.subarray(i, i + 8192)); return btoa(s); };
  const H = S.BY.hull_oak, was = [H.color, H.trim], paint = (a, b) => { H.color = a; H.trim = b; };
  // one mesh's numbers, where it stands within `top`
  function read(m, top) { m.updateMatrixWorld(true); top.updateMatrixWorld(true); const g = m.geometry, n = g.attributes.position.count, M = top.matrixWorld.clone().invert().multiply(m.matrixWorld), N = new THREE.Matrix3().getNormalMatrix(M), P = new Float32Array(n * 3), Q = new Float32Array(n * 3), C = new Float32Array(n * 3), v = new THREE.Vector3(), a = g.attributes, mt = m.material, map = mt.map && mt.map.image, src = map && map.src ? map.src.split('/').pop() : '';
    for (let i = 0; i < n; i++) { v.fromBufferAttribute(a.position, i).applyMatrix4(M); P.set([v.x, v.y, v.z], i * 3); v.fromBufferAttribute(a.normal, i).applyMatrix3(N).normalize(); Q.set([v.x, v.y, v.z], i * 3); const k = src ? [1, 1, 1] : [mt.color.r, mt.color.g, mt.color.b]; for (let c = 0; c < 3; c++) C[i * 3 + c] = (a.color ? a.color.array[i * 3 + c] : 1) * k[c]; }
    let ix; if (g.index) ix = Uint32Array.from(g.index.array); else { ix = new Uint32Array(n); for (let i = 0; i < n; i++) ix[i] = i; } return { n, mat: src.startsWith('planks') ? 0 : src.startsWith('bridge') ? 1 : 2, P: b64(P), N: b64(Q), C: b64(C), U: b64(new Float32Array(a.uv ? a.uv.array : n * 2)), I: b64(ix) }; }
  const meshes = (o, skip) => { const l = []; (function go(q) { if (!q.visible || skip.has(q)) return; if (q.isMesh) l.push(q); q.children.forEach(go); })(o); return l; };
  function build(eq) { const s = new L.Ship(Object.assign({ name: '' }, eq)); s.coil(1); return s; }
  const ships = {}, figs = {}, bodies = {};
  for (const b of S.BODIES) {
    for (const r of ['eng_oar', 'eng_lateen', 'eng_double', 'eng_galley']) { if (b.rigs && b.rigs.indexOf(r) < 0) continue;
      for (const f of [0, 1]) {
        const eq = { body: b.id, hull: 'hull_oak', sail: 'sail_plain', figure: f ? 'fig_dove' : 'fig_none', engine: r, keel: 'keel_flat' }, got = [[0, 0], [0xffffff, 0], [0, 0xffffff]].map(c => { paint(c[0], c[1]); const s = build(eq), skip = new Set([s.flag, s.lamp, s.wheel, s.loose, s.inside, s.figureOn].concat(s.sails.map(q => q.boom), s.oars.map(o => o.m))); return [s, meshes(s.g, skip).map(m => read(m, s.g))]; }), s = got[0][0];
        const o = { pieces: got.map(q => q[1]), masts: s.masts, flag: s.flag.position.toArray(), lamp: s.lamp.position.toArray(), props: s.props.map(p => ({ k: p.k, x: p.x, z: p.z, r: p.r || 0, hx: p.hx || 0, hz: p.hz || 0, y: p.y || 0 })) };
        const ms = new Set(s.sails.map(q => q.s.m)); o.sails = s.sails.map(q => ({ at: q.boom.position.toArray(), c: q.s.p.c, b: q.s.p.b, gaff: q.gaff ? 1 : 0, boom: q.boom.children.filter(m => !ms.has(m)).map(m => read(m, q.boom)) })); o.oars = s.oars.map(q => { const at = q.m.position.toArray(); return { at, s: q.s, ph: q.ph, piece: read(q.m, q.m) }; }); ships[b.id + ' ' + r + ' ' + f] = o; } }
    bodies[b.id] = { ln: L.LN, half: Array.from({ length: 25 }, (_, i) => L.half(i / 24)), sheer: Array.from({ length: 25 }, (_, i) => L.sheer(i / 24)) };
    for (const id of ['fig_lamb', 'fig_dove', 'fig_lion', 'fig_whale']) figs[b.id + ' ' + id] = [[0, 0], [0xffffff, 0], [0, 0xffffff]].map(c => { paint(c[0], c[1]); const s = build({ body: b.id, hull: 'hull_oak', sail: 'sail_plain', figure: id, engine: 'eng_lateen', keel: 'keel_flat' }); return meshes(s.figureOn, new Set()).map(m => read(m, s.g)); });
    // the shipwright's staging (yard.js)
    { const l = [], n = L.LN; [-1, 1].forEach(s => { l.push([L.box(1.5, 0.35, n * 1.9), '#8a6a44', [s * 3.6, 0.1, 0]]); for (let i = 0; i < 5; i++) { const z = -n * 0.85 + i * n * 0.42; l.push(L.rod([s * 3.1, -1, z], [s * 2.7, 5.4, z], 0.08, '#a8844e'), L.rod([s * 3.1, 0.3, z], [s * 2.75, 3.6, z + n * 0.4 * (i < 4 ? 1 : -1)], 0.05, '#a8844e')); } [2.0, 3.9].forEach(y => l.push([L.box(0.7, 0.09, n * 1.8), '#b8925a', [s * 2.95, y, 0]])); for (let i = 0; i < 4; i++) l.push([L.box(0.25, 0.1, 2.4), '#c8a06a', [s * 3.6 + (i - 1.5) * 0.28, 0.34 + (i % 2) * 0.1, -n * 0.3]]); }); const m = new THREE.Mesh(L.glue(l), L.plain); bodies[b.id].staging = read(m, m); }
  }
  paint(was[0], was[1]); const real = build({ body: 'ploion', hull: 'hull_crimson', sail: 'sail_cross', figure: 'fig_lion', engine: 'eng_double', keel: 'keel_flat' }), skip = new Set([real.flag, real.lamp, real.wheel, real.loose, real.inside].concat(real.sails.map(q => q.boom), real.oars.map(o => o.m))), check = meshes(real.g, skip).map(m => read(m, real.g).C);
  const fish = {}; S.FISH.forEach(f => { const m = L.fish(f, 1); fish[f.id] = read(m, m); }); const gl = L.gull(), g9 = L.gull(); gl.w.forEach(w => w.visible = false); const gull = meshes(gl, new Set()).map(m => read(m, gl)).concat(g9.w.map(w => read(w.children[0], w)));
  const pics = {}; S.PARTS.filter(p => p.slot === 'sail').forEach(p => { const s = build({ body: 'ploiarion', hull: 'hull_oak', sail: p.id, figure: 'fig_none', engine: 'eng_lateen', keel: 'keel_flat' }); pics[p.id] = [s.sails[0].s.m.material.map.image.toDataURL('image/png'), p.color]; });
  return { ships, figs, bodies, fish, gull, pics, check, hulls: S.PARTS.filter(p => p.slot === 'hull').map(p => [p.id, p.color, p.trim]) };
}'''
with sync_playwright() as p:
    b = p.chromium.launch(executable_path='/usr/bin/google-chrome', args=['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--no-sandbox', '--js-flags=--max-old-space-size=6000']); g = b.new_page()
    g.route('**/three.min.js', lambda r: r.fulfill(path=THREE, content_type='text/javascript')); g.goto('http://127.0.0.1:%d/sail/index.html' % srv.server_port); g.wait_for_function('window.SAILOOK&&window.SAIL&&SAIL.height(1012,-219)>20', timeout=120000); g.wait_for_timeout(1500); g.evaluate('()=>{window.R9=(' + JS + ')()}'); d = json.loads(g.evaluate('()=>JSON.stringify(window.R9)')); b.close()
f = lambda s, t: np.frombuffer(base64.b64decode(s), t); blob, where, heads = io.BytesIO(), {}, []
def keep(m, m2=None, m3=None):   # m: black paint and black trim; m2: white paint; m3: white trim
    P, N, C, U, I = f(m['P'], 'f4').reshape(-1, 3) * [-1, 1, 1], f(m['N'], 'f4').reshape(-1, 3) * [-1, 1, 1], f(m['C'], 'f4').reshape(-1, 3).astype(float), f(m['U'], 'f4').reshape(-1, 2), f(m['I'], 'u4').reshape(-1, 3)[:, ::-1]; W = np.zeros((len(P), 2))
    if m2: W[:, 0] = (f(m2['C'], 'f4').reshape(-1, 3) - C).mean(1); W[:, 1] = (f(m3['C'], 'f4').reshape(-1, 3) - C).mean(1)
    b = io.BytesIO(); b.write(np.clip(np.round(P * 2500), -32767, 32767).astype('<i2').tobytes()); b.write(np.clip(np.round(N * 127), -127, 127).astype('i1').tobytes()); b.write(np.clip(np.round(C * 200), 0, 255).astype('u1').tobytes()); b.write(np.clip(np.round(W * 200), 0, 255).astype('u1').tobytes())
    if m['mat'] < 2: b.write(U.astype('<f4').tobytes())
    assert len(P) < 65536 and np.abs(P).max() < 13.1, (len(P), np.abs(P).max()); b.write(I.astype('<u2').tobytes()); b = b.getvalue(); k = hashlib.sha1(b).hexdigest()
    if k not in where: where[k] = len(heads); heads.append(dict(n=len(P), k=int(I.size), mat=m['mat'], at=blob.tell())); blob.write(b)
    return where[k]
turn = lambda v: [round(-v[0], 4) + 0.0, round(v[1], 4), round(v[2], 4)]; three = lambda t: [keep(a, b, c) for a, b, c in zip(*t)]; out = dict(ships=[], carvings=[], bodies=[])
for k, s in d['ships'].items():
    b, r, fg = k.split(); [q.__setitem__('x', round(-q['x'], 4)) for q in s['props']]
    out['ships'].append(dict(body=b, rig=r, carved=int(fg), pieces=three(s['pieces']), masts=[round(v, 4) for m in s['masts'] for v in m], flag=turn(s['flag']), lamp=turn(s['lamp']), props=s['props'], sails=[dict(at=turn(q['at']), c=[v for c in q['c'] for v in turn(c)], b=q['b'], gaff=q['gaff'], boom=[keep(m) for m in q['boom']]) for q in s['sails']], oars=[dict(at=turn(q['at']), s=-q['s'], ph=q['ph'], piece=keep(q['piece'])) for q in s['oars']]))
for k, t in d['figs'].items(): out['carvings'].append(dict(body=k.split()[0], figure=k.split()[1], pieces=three(t)))
for k, q in d['bodies'].items(): out['bodies'].append(dict(id=k, ln=q['ln'], half=[round(v, 4) for v in q['half']], sheer=[round(v, 4) for v in q['sheer']], staging=keep(q['staging'])))
out['fish'] = [dict(id=k, piece=keep(m)) for k, m in d['fish'].items()]; out['gull'] = [keep(m) for m in d['gull']]; out['pieces'] = heads
# is a colour really so much paint and so much trim? against a ship built with the real ones
s = next(q for q in out['ships'] if q['body'] == 'ploion' and q['rig'] == 'eng_double' and q['carved']); hp = {h[0]: h[1:] for h in d['hulls']}['hull_crimson']; col = lambda h: np.array([h >> 16 & 255, h >> 8 & 255, h & 255]) / 255; raw = blob.getvalue(); pred = []
for i in s['pieces'] + next(q for q in out['carvings'] if q['body'] == 'ploion' and q['figure'] == 'fig_lion')['pieces']:
    h = heads[i]; n = h['n']; a = h['at'] + n * 9; C = np.frombuffer(raw, 'u1', n * 3, a).reshape(-1, 3) / 200; W = np.frombuffer(raw, 'u1', n * 2, a + n * 3).reshape(-1, 2) / 200; pred.append(C + W[:, :1] * col(hp[0]) + W[:, 1:] * col(hp[1]))
real = [f(c, 'f4').reshape(-1, 3) for c in d['check']]; pool = list(pred); bad = 0
for c in real:
    e = [(np.abs(q - c).max(), i) for i, q in enumerate(pool) if q is not None and len(q) == len(c)]; w, i = min(e) if e else (9, 0); bad = max(bad, w); pool[i] = None
print('the colours are out by at most %.3f' % bad)
js = json.dumps(out, separators=(',', ':')).encode(); z = gzip.compress(struct.pack('<i', len(js)) + js + raw, 9, mtime=0); open(OUT + 'ships.bytes', 'wb').write(z); print(len(out['ships']), 'ships', len(heads), 'pieces', round(len(raw) / 1e6, 1), 'MB, packed', round(len(z) / 1e6, 2))
for k, (u, c) in d['pics'].items(): im = Image.open(io.BytesIO(base64.b64decode(u.split(',')[1]))).convert('RGB'); im.save(OUT + k + '.png', optimize=True); print(k, im.size, os.path.getsize(OUT + k + '.png'))
