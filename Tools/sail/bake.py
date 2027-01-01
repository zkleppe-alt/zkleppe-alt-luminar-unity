# The ship, the southern isles and the sea's floor, out of the phone's sailing game (Web/sail: rules.js, look.js) for Unity: the very same shapes, in the very same places (the phone's x is Unity's x, its z is
# minus Unity's). Writes Art/Sail/sail.json + sail.bytes (meshes), Art/Sail/cloth.png, Resources/Sail/floor.bytes (how deep it is, every 4 m) and Resources/Sail/chart.png.
#   python3 Tools/sail/bake.py      (wants playwright, Chrome, and three.min.js r128 at the path in THREE)
import base64, gzip, io, json, os, sys, threading, functools, http.server
import numpy as np
from PIL import Image, ImageFilter
from playwright.sync_api import sync_playwright
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..') + '/'; THREE = os.environ.get('THREE', '/tmp/l3/w/three.min.js'); A = R + 'Assets/Luminar/'
class Quiet(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *a): pass
srv = http.server.ThreadingHTTPServer(('127.0.0.1', 0), functools.partial(Quiet, directory=R + 'Web')); threading.Thread(target=srv.serve_forever, daemon=True).start()
JS = r'''() => {
  const S = SAIL, L = SAILOOK, out = [], b64 = a => { const u = new Uint8Array(a.buffer, a.byteOffset, a.byteLength); let s = ''; for (let i = 0; i < u.length; i += 8192) s += String.fromCharCode.apply(null, u.subarray(i, i + 8192)); return btoa(s); };
  function put(name, m, extra) { const g = m.geometry, a = g.attributes, n = a.position.count, one = new Float32Array(n * 3).fill(1); if (!g.index) { const ix = new Uint32Array(n); for (let i = 0; i < n; i++) ix[i] = i; g.setIndex(new THREE.BufferAttribute(ix, 1)); }
    const mt = m.material, map = mt.map && mt.map.image, src = map && map.src ? map.src.split('/').pop() : ''; out.push(Object.assign({ name, n, k: g.index.count, pos: [m.position.x, m.position.y, m.position.z], tex: src, gain: [mt.color.r, mt.color.g, mt.color.b], P: b64(new Float32Array(a.position.array)), N: b64(new Float32Array(a.normal.array)), C: b64(new Float32Array(a.color ? a.color.array : one)), U: b64(new Float32Array(a.uv ? a.uv.array : n * 2)), I: b64(new Uint32Array(g.index.array)) }, extra || {})); }
  // ---- the ship: what moves by itself has a piece of its own
  const eq = { body: 'ploiarion', hull: 'hull_oak', sail: 'sail_cross', figure: 'fig_none', engine: 'eng_lateen', keel: 'keel_flat' }, ship = new L.Ship(Object.assign({ name: '' }, eq)), info = { stats: S.stats(eq), masts: ship.masts, sails: [], props: ship.props.map(p => ({ k: p.k, x: p.x, z: p.z, r: p.r || 0, hx: p.hx || 0, hz: p.hz || 0, y: p.y || 0 })), deck: L.DECK, step: L.STEP, half: [], sheer: [] };
  for (let i = 0; i <= 24; i++) { info.half.push(L.half(i / 24)); info.sheer.push(L.sheer(i / 24)); } ship.coil(1); let cloth = null; const sm = new Set(ship.sails.map(q => q.s.m)), booms = ship.sails.map(q => q.boom), ors = ship.oars.map(o => o.m);
  let h = 0; ship.g.children.slice().forEach(c => { if (!c.visible) return; if (booms.includes(c)) { const i = booms.indexOf(c), q = ship.sails[i]; info.sails.push({ at: [c.position.x, c.position.y, c.position.z], c: q.s.p.c, b: q.s.p.b, gaff: q.gaff ? 1 : 0 }); if (q.gaff) cloth = q.s.m.material.map.image.toDataURL('image/png'); c.children.forEach(m => { if (!sm.has(m)) put('ship boom ' + i, m); }); return; }
    if (c === ship.flag) { info.flag = [c.position.x, c.position.y, c.position.z]; return; } if (c === ship.lamp) { info.lamp = [c.position.x, c.position.y, c.position.z]; put('ship lamp', c); return; } if (ors.includes(c)) return; if (c === ship.wheel) { put('ship wheel', c); return; }
    if (c.isMesh) put('ship part ' + h++, c); else if (c.isGroup) c.children.forEach(m => { if (m.isMesh) { const p = m.position.clone().add(c.position); m.position.copy(p); put('ship part ' + h++, m); } }); });
  // ---- the isles
  const got = [], O = L.isles({ add: function () { for (const m of arguments) got.push(m); } }), people = {}, chests = {}; for (const id in O) { const o = O[id]; if (o.man) people[id] = [o.man.x, S.height(o.man.x, o.man.z), o.man.z]; if (o.chest) chests[id] = [o.chest.x, o.chest.y, o.chest.z]; if (o.pier) info['pier_' + id] = [o.pier.x, o.pier.z]; }
  const skip = new Set(); for (const id in O) { if (O[id].man) skip.add(O[id].man.g); if (O[id].chest) skip.add(O[id].chest.g); } const near = m => { m.geometry.computeBoundingBox(); const c = m.geometry.boundingBox.getCenter(new THREE.Vector3()).add(m.position); let b = null, d = 1e9; S.ISLES.forEach(q => { const e = Math.hypot(q.x - c.x, q.z - c.z); if (e < d) { d = e; b = q; } }); return b; };
  got.forEach((m, i) => { if (!m.isMesh || skip.has(m)) return; const q = near(m); if (q.real) return; const ground = !m.geometry.attributes.uv && m.material !== L.plain && m.material !== L.both; put('isle ' + q.id + ' ' + (ground ? 'ground' : m.material === L.both ? 'leaves' : 'things') + ' ' + i, m, { isle: q.id }); });
  const F = new Float32Array(1001 * 1001); for (let j = 0; j < 1001; j++) for (let i = 0; i < 1001; i++) F[j * 1001 + i] = S.height(-900 + i * 4, -(-2750 + j * 4));
  return { out, info, cloth, people, chests, floor: b64(F), isles: S.ISLES, marks: S.MARKS, waves: S.WAVES, skipped: got.filter(m => !m.isMesh).length };
}'''
with sync_playwright() as p:
    b = p.chromium.launch(executable_path='/usr/bin/google-chrome', args=['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--no-sandbox']); g = b.new_page()
    g.route('**/three.min.js', lambda r: r.fulfill(path=THREE, content_type='text/javascript')); g.goto('http://127.0.0.1:%d/sail/index.html' % srv.server_port); g.wait_for_function('window.SAILOOK&&window.SAIL&&SAIL.height(1012,-219)>20', timeout=120000); g.wait_for_timeout(1500); d = g.evaluate(JS); b.close()
f = lambda s, t: np.frombuffer(base64.b64decode(s), t); parts, blob = [], io.BytesIO()
for m in d['out']:
    P, N, C, U, I = f(m['P'], 'f4').reshape(-1, 3).copy(), f(m['N'], 'f4').reshape(-1, 3).copy(), f(m['C'], 'f4').reshape(-1, 3), f(m['U'], 'f4'), f(m['I'], 'u4').reshape(-1, 3)[:, ::-1]   # mirrored, and so wound the other way
    ax = 0 if m['name'].startswith('ship') else 2; P[:, ax] *= -1; N[:, ax] *= -1; at = m['pos'][:]; at[ax] *= -1
    if m.get('isle'): q = next(q for q in d['isles'] if q['id'] == m['isle']); P += np.array(at) - [q['x'], 0, -q['z']]; at = [q['x'], 0, -q['z']]
    used = np.unique(I); new = np.zeros(len(P), 'u4'); new[used] = np.arange(len(used)); P, N, C, U, I = P[used], N[used], C[used], U.reshape(-1, 2)[used], new[I]   # the sea floor's points that no face uses, left out
    parts.append(dict(name=m['name'], isle=m.get('isle', ''), n=len(P), k=int(I.size), at=blob.tell(), pos=[round(float(v), 4) for v in at], tex=m['tex'], gain=[round(float(v), 4) for v in m['gain']]))
    blob.write(P.astype('<f4').tobytes()); blob.write(np.clip(np.round(N * 127), -127, 127).astype('i1').tobytes()); blob.write(np.clip(np.round(C * 255), 0, 255).astype('u1').tobytes()); blob.write(U.astype('<f4').tobytes()); blob.write(I.astype('<u4').tobytes())
turn = lambda q: [round(q[0], 2), round(q[1], 2), round(-q[2], 2)]; info = d['info']; info['sails'] = [dict(at=[-s['at'][0], s['at'][1], s['at'][2]], c=[v for c in s['c'] for v in (-c[0], c[1], c[2])], b=s['b'], gaff=s['gaff']) for s in info['sails']]; info['flag'][0] *= -1; info['lamp'][0] *= -1
for q in info['props']: q['x'] *= -1
info['masts'] = [v for m in info['masts'] for v in m]; isles = [dict(id=q['id'], name=q['name'], x=q['x'], z=-q['z'], r=q['r'], real=bool(q.get('real')), line=q['line'], verse=(q.get('verse') or [''])[0], where=(q.get('verse') or ['', ''])[1], gold=q.get('gold', 0), part=q.get('part', ''), chest=turn(d['chests'][q['id']]) if q['id'] in d['chests'] else [], who=q.get('who', ''), man=turn(d['people'][q['id']]) if q['id'] in d['people'] else []) for q in d['isles']]
marks = [dict(id=q['id'], name=q['name'], x=q['x'], z=-q['z'], r=q['r'], kind=q['kind']) for q in d['marks']]
json.dump(dict(parts=parts, ship=info, isles=isles, marks=marks), open(A + 'Art/Sail/sail.json', 'w'), ensure_ascii=False, indent=0); open(A + 'Art/Sail/sail.bytes', 'wb').write(blob.getvalue())
Image.open(io.BytesIO(base64.b64decode(d['cloth'].split(',')[1]))).save(A + 'Art/Sail/cloth.png')
# ---- the floor: the phone's out at sea, the realm's own land (as it is now) along the coast
W = A + 'World/'; w = json.load(open(W + 'world.json')); n = w['heightRes']; H = np.frombuffer(gzip.open(W + 'heights.r16.gz').read(), '<u2').reshape(n, n).astype(float) / 65535 * w['size'][1] - w['seaLevel']
F = f(d['floor'], 'f4').reshape(1001, 1001).astype(float); X, Z = np.meshgrid(-900 + np.arange(1001) * 4., -2750 + np.arange(1001) * 4.); u, v = np.clip(X / w['size'][0], 0, 1) * (n - 1), np.clip(Z / w['size'][2], 0, 1) * (n - 1); i, j = np.minimum(u.astype(int), n - 2), np.minimum(v.astype(int), n - 2); u, v = u - i, v - j
T = (H[j, i] * (1 - u) + H[j, i + 1] * u) * (1 - v) + (H[j + 1, i] * (1 - u) + H[j + 1, i + 1] * u) * v; ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1)); over = ss(0, 40, Z) * ss(-60, 0, X) * ss(2340, 2280, X); F = F * (1 - over) + T * over
print('at the edge of the land the two floors differ by up to %.1f m' % np.abs(F - T)[(Z > 40) & (Z < 46) & (X > 0) & (X < 2280)].max()); open(A + 'Resources/Sail/floor.bytes', 'wb').write(gzip.compress(np.clip(np.round(F * 40), -32767, 32767).astype('<i2').tobytes(), 9, mtime=0))
# ---- the chart
G = F[::-1]; c = np.zeros(G.shape + (3,)); c[:] = (150, 188, 194); c[G > -12] = (160, 200, 200); c[G > -3] = (178, 212, 202); land = G > 0.3; gy, gx = np.gradient(G, 4.0); sh = np.clip((-gx - gy) * 1.4, -.28, .28)[..., None]; c[land] = (np.array([214, 190, 128]) * (1 + sh))[land]; g1 = np.random.default_rng(4); c *= 1 + np.array(Image.fromarray((g1.random((126, 126)) * 255).astype('uint8')).resize((1001, 1001), Image.BICUBIC)).astype(float)[..., None] / 255 * .07 - .035
im = Image.fromarray(np.clip(c, 0, 255).astype('uint8')); e = np.array(Image.fromarray((land * 255).astype('uint8')).filter(ImageFilter.FIND_EDGES)) > 100; a = np.array(im); a[1:-1, 1:-1][e[1:-1, 1:-1]] = (112, 84, 48); Image.fromarray(a).resize((1024, 1024), Image.LANCZOS).save(A + 'Resources/Sail/chart.png')
print(len(parts), 'pieces', round(len(blob.getvalue()) / 1e6, 1), 'MB'); [print(q['name'], q['n'], q['k'] // 3, q['tex'], q['gain']) for q in parts]; print(info['stats'], info['sails'], info['masts'], info['flag'], info['lamp']); print({q['id']: (q['chest'], q['man'], q['gold'], q['part']) for q in isles}); print({k: v for k, v in info.items() if k.startswith('pier')})
