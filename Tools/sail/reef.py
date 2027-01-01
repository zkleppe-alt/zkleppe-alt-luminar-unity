# The Coral Gardens and the diver, out of the phone's sailing game (Web/sail/deep.js) for Unity: everything that grows and lives there, each in its own place, and the man with every piece of gear he can wear.
# What's drawn there is kept as a tree of things, just as the phone has it (x east, z south, y up from the water at 0): Unity stands it under something turned over in z (LuminarDeepBook), so no number here is changed.
#   python3 Tools/sail/reef.py      (wants what bake.py wants).   Writes Resources/Sail/reef.bytes (gzip: a JSON head, then the shapes)
import base64, gzip, hashlib, io, json, os, struct, threading, functools, http.server
import numpy as np
from playwright.sync_api import sync_playwright
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..') + '/'; THREE = os.environ.get('THREE', '/tmp/l3/w/three.min.js'); OUT = R + 'Assets/Luminar/Resources/Sail/'
class Quiet(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *a): pass
srv = http.server.ThreadingHTTPServer(('127.0.0.1', 0), functools.partial(Quiet, directory=R + 'Web')); threading.Thread(target=srv.serve_forever, daemon=True).start()
JS = r'''() => {
  const b64 = a => { const u = new Uint8Array(a.buffer, a.byteOffset, a.byteLength); let s = ''; for (let i = 0; i < u.length; i += 8192) s += String.fromCharCode.apply(null, u.subarray(i, i + 8192)); return btoa(s); };
  const SV = { gold: 0, own: [], deep: { own: [], eq: { mask: 'mask_glass', air: 'air_lungs', fins: 'fins_none', lamp: 'lamp_none' }, seen: {}, clam: {} } }, no = () => { };
  DIVE.enter({ SV, say: no, big: no, save: no, purse: no, snd: no, boat: () => [0, 0], out: no, empty: no }, SAIL.MARKS[0], SAIL.MARKS[0].x, SAIL.MARKS[0].z);
  const w = DIVE.wild, man = DIVE.man, name = (o, n) => { o.name = n; };
  name(w.turtle, 'turtle'); w.turtle.fl.forEach((f, i) => name(f, 'turtle fin ' + i)); name(w.manta, 'manta'); name(w.manta.children[0], 'manta top'); name(w.manta.children[1], 'manta under'); name(w.shark, 'shark'); name(w.octo, 'octo'); w.octo.arms.forEach(q => name(q[0], 'octo arm ' + q[1] + ' ' + q[2])); name(w.eel, 'eel'); name(w.eel.b, 'eel body'); name(w.eel.j, 'eel jaw');
  w.horse.forEach((h, i) => name(h, 'horse ' + i)); w.jelly.forEach((j, i) => { name(j, 'jelly ' + i); name(j.b, 'jelly bell ' + i); name(j.l, 'jelly legs ' + i); }); DIVE.clams.forEach((c, i) => { name(c, 'clam ' + i); name(c.up, 'clam lid ' + i); name(c.p, 'clam pearl ' + i); }); name(DIVE.great, 'great'); name(DIVE.great.up, 'great lid'); name(DIVE.great.p, 'great pearl');
  const box = DIVE.clams[0].parent.children.find(o => o.lid); name(box, 'chest'); name(box.lid, 'chest lid'); DIVE.schools.forEach((s, i) => name(s.m, 'school ' + i));
  const at = new Map(); w.horse.forEach((h, i) => at.set(h, h.at)); w.jelly.forEach(j => at.set(j, j.at));
  function shape(g, M, uv) { const a = g.attributes, n = a.position.count, P = new Float32Array(n * 3), N = new Float32Array(n * 3), C = new Float32Array(n * 3).fill(1), v = new THREE.Vector3(), K = M && new THREE.Matrix3().getNormalMatrix(M);
    for (let i = 0; i < n; i++) { v.fromBufferAttribute(a.position, i); if (M) v.applyMatrix4(M); P.set([v.x, v.y, v.z], i * 3); v.fromBufferAttribute(a.normal, i); if (M) v.applyMatrix3(K); v.normalize(); N.set([v.x, v.y, v.z], i * 3); if (a.color) C.set([a.color.getX(i), a.color.getY(i), a.color.getZ(i)], i * 3); }
    let ix; if (g.index) ix = Uint32Array.from(g.index.array); else { ix = new Uint32Array(n); for (let i = 0; i < n; i++) ix[i] = i; } const o = { n, P: b64(P), N: b64(N), C: b64(C), I: b64(ix) }; if (a.sway && a.sway.itemSize === 2) o.S = b64(Float32Array.from(a.sway.array)); if (uv) { const u = new Float32Array(n * 2), k9 = a.uv.normalized ? 65535 : 1; for (let i = 0; i < n; i++) u.set([a.uv.getX(i) / k9, a.uv.getY(i) / k9], i * 2); o.U = b64(u); } return o; }
  function stuff(m) { const d = m.defines || {}, e = m.emissive || new THREE.Color(0), c = m.color || new THREE.Color(1, 1, 1); return { kind: d.SAND ? 'ground' : d.SWAY ? 'sway' : d.WAG ? 'wag' : m.transparent ? 'glass' : 'still', two: m.side === THREE.DoubleSide ? 1 : 0, col: [c.r, c.g, c.b, m.transparent ? m.opacity : 1], glow: [e.r, e.g, e.b], shine: m.isMeshPhongMaterial ? m.shininess : 0, bare: m.defines && ('SAND' in d || Object.keys(d).length >= 0) && m.onBeforeCompile.toString().indexOf('sh') >= 0 ? 0 : 1, spec: m.specular ? [m.specular.r, m.specular.g, m.specular.b] : [0, 0, 0] }; }
  const nodes = []; (function go(o, up) { const k = nodes.length, q = { up, name: o.name || '', p: at.get(o) || o.position.toArray(), q: o.quaternion.toArray(), s: o.scale.toArray() }; if (o.isMesh) { q.mesh = shape(o.geometry); q.stuff = stuff(o.material); } if (o.isLight) return; nodes.push(q); o.children.forEach(c => go(c, k)); })(DIVE.clams[0].parent, -1);
  // the man: every shape of him in the space he was bound in, each point hung on his joints
  const names = KNIGHT.joints.map(j => j.n), AT = KNIGHT.joints.map(j => j.at), pieces = [], seen = new Set();
  Object.keys(man.J).forEach(n => man.J[n].rotation.set(0, 0, 0)); man.root.position.set(0, 0, 0); man.root.rotation.set(0, 0, 0); man.root.updateMatrixWorld(true);
  function take(tag) { man.root.updateMatrixWorld(true); const inv = new THREE.Matrix4().copy(man.body.matrixWorld).invert(); man.root.traverse(o => { if (!o.isMesh || seen.has(o) || !o.visible) return; if (o.material.side === THREE.BackSide) { seen.add(o); return; } seen.add(o); const g = o.geometry, a = g.attributes, n = a.position.count, J = new Uint8Array(n * 2), W = new Float32Array(n), skin = !!(o.isSkinnedMesh && a.skinIndex);
      if (skin) for (let i = 0; i < n; i++) { const l = [0, 1, 2, 3].map(c => [a.skinIndex.array[i * 4 + c], a.skinWeight.array[i * 4 + c]]).sort((p, q) => q[1] - p[1]); J[i * 2] = l[0][0]; J[i * 2 + 1] = l[1][0]; W[i] = l[0][1] / ((l[0][1] + l[1][1]) || 1); }
      else { let b = o.parent; while (b && !b.isBone) b = b.parent; const k = b ? names.indexOf(b.name || Object.keys(man.J).find(n => man.J[n] === b)) : 0; J.fill(Math.max(0, k)); W.fill(1); }
      const tex = o.material.uniforms && o.material.uniforms.map ? 1 : 0, s = shape(g, skin ? null : inv.clone().multiply(o.matrixWorld), tex); s.J = b64(J); s.W = b64(W); pieces.push({ tag, tex, mesh: s, stuff: tex ? null : stuff(o.material) }); }); }
  take('man'); const Z = Array.from(Uint8Array.from(atob(SUIT.zone), c => c.charCodeAt(0)));
  const wear = (tag, o) => { SV.deep.eq = Object.assign({ mask: 'mask_none', air: 'air_lungs', fins: 'fins_none', lamp: 'lamp_none' }, o); DIVE.refit(); man.gear.slice(1).forEach(q => seen.delete(q)); seen.add(man.gear[0]); take(tag); };   // (the glass is always the first of them, and he has that in 'man')
  wear('air_skin', { air: 'air_skin' }); wear('air_flask', { air: 'air_flask' }); wear('lamp_jar', { lamp: 'lamp_jar' }); wear('fins_palm', { fins: 'fins_palm' }); wear('fins_ray', { fins: 'fins_ray' });
  // and what the rules say, to check Unity's own against
  const D = DEEP, chk = []; for (let i = 0; i < 400; i++) { const x = (SAIL.hash(i, 5) - .5) * 180, z = (SAIL.hash(i, 6) - .5) * 180; chk.push([x, z, D.ground(x, z)]); }
  return { nodes, pieces, zone: Z, joints: KNIGHT.joints.map(j => ({ n: j.n, p: j.p, at: j.at })), chk, schools: DIVE.schools.map(s => [s.k, s.f.length]) };
}'''
with sync_playwright() as p:
    b = p.chromium.launch(executable_path='/usr/bin/google-chrome', args=['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--no-sandbox', '--js-flags=--max-old-space-size=6000']); g = b.new_page(); g.on('pageerror', lambda e: print('page:', e))
    g.route('**/three.min.js', lambda r: r.fulfill(path=THREE, content_type='text/javascript')); g.goto('http://127.0.0.1:%d/sail/index.html' % srv.server_port); g.wait_for_function('window.SAILOOK&&window.SAIL&&SAIL.height(1012,-219)>20', timeout=120000)
    g.evaluate("()=>{SAILG.stop(); const s=document.createElement('script'); s.src='../surf/suit.js'; document.head.appendChild(s); WRAPS.load('azure',()=>{});}"); g.wait_for_function('window.DIVE&&DIVE.ready()', timeout=120000); g.evaluate('()=>{window.R9=(' + JS + ')()}'); d = json.loads(g.evaluate('()=>JSON.stringify(window.R9)')); b.close()
f = lambda s, t: np.frombuffer(base64.b64decode(s), t); blob, where, heads = io.BytesIO(), {}, []
def keep(m):   # places in 65535ths of the shape's own box; then which way each point faces, its colour, and whatever else it has
    P, N, C, I = f(m['P'], 'f4').reshape(-1, 3), f(m['N'], 'f4').reshape(-1, 3), f(m['C'], 'f4').reshape(-1, 3), f(m['I'], 'u4'); u, I = np.unique(I, return_inverse=True); I = I.reshape(-1); P, N, C = P[u], N[u], C[u]   # (only the points some face uses)
    lo, hi = P.min(0), P.max(0); size = np.maximum(hi - lo, 1e-4); b = io.BytesIO()
    b.write(np.round((P - lo) / size * 65535).astype('<u2').tobytes()); b.write(np.clip(np.round(np.nan_to_num(N) * 127), -127, 127).astype('i1').tobytes()); b.write(np.clip(np.round(C * 200), 0, 255).astype('u1').tobytes()); has = 0
    if 'S' in m: has |= 1; b.write(f(m['S'], 'f4').reshape(-1, 2)[u].astype('<f2').tobytes())
    if 'U' in m: has |= 2; b.write(np.clip(np.round(f(m['U'], 'f4').reshape(-1, 2)[u] * 65535), 0, 65535).astype('<u2').tobytes())
    if 'J' in m: has |= 4; b.write(f(m['J'], 'u1').reshape(-1, 2)[u].tobytes()); b.write(np.clip(np.round(f(m['W'], 'f4')[u] * 255), 0, 255).astype('u1').tobytes())
    if 'Z' in m: has |= 8; b.write(np.array(m['Z'], 'u1')[u].tobytes())
    big = len(P) > 65535; b.write(I.astype('<u4' if big else '<u2').tobytes()); b = b.getvalue(); k = hashlib.sha1(b + lo.tobytes() + size.tobytes()).hexdigest()
    if k not in where: where[k] = len(heads); heads.append(dict(n=len(P), k=int(I.size), has=has, at=blob.tell(), lo=[round(float(v), 5) for v in lo], size=[round(float(v), 5) for v in size])); blob.write(b)
    return where[k]
stuffs, which = [], {}
def mat(s):
    for k in ('col', 'glow', 'spec'): s[k] = [round(v, 4) for v in s[k]]
    k = json.dumps(s, sort_keys=True)
    if k not in which: which[k] = len(stuffs); stuffs.append(s)
    return which[k]
out = dict(nodes=[], man=[], joints=[dict(n=j['n'], up=j['p'], at=[round(v, 5) for v in j['at']]) for j in d['joints']]); r5 = lambda v: [round(x, 5) + 0.0 for x in v]
for q in d['nodes']: out['nodes'].append(dict(up=q['up'], name=q['name'], p=r5(q['p']), q=r5(q['q']), s=r5(q['s']), mesh=keep(q['mesh']) if 'mesh' in q else -1, stuff=mat(q['stuff']) if 'mesh' in q else -1))
for q in d['pieces']:
    if q['mesh']['n'] == len(d['zone']): q['mesh']['Z'] = d['zone']
    out['man'].append(dict(tag=q['tag'], tex=q['tex'], mesh=keep(q['mesh']), stuff=mat(q['stuff']) if q['stuff'] else -1))
out['shapes'] = heads; out['stuffs'] = stuffs; raw = blob.getvalue(); js = json.dumps(out, separators=(',', ':')).encode(); z = gzip.compress(struct.pack('<i', len(js)) + js + raw, 9, mtime=0); open(OUT + 'reef.bytes', 'wb').write(z)
json.dump(d['chk'], open('/tmp/reef_chk.json', 'w')); print(d['schools']); print(len(out['nodes']), 'things', len(heads), 'shapes', sum(h['n'] for h in heads), 'points', sum(h['k'] for h in heads) // 3, 'faces; head', len(js), 'raw', round(len(raw) / 1e6, 2), 'MB, packed', round(len(z) / 1e6, 2))
for s in stuffs: print(s)
for m in out['man']: print(m, heads[m['mesh']]['n'], heads[m['mesh']]['has'])
