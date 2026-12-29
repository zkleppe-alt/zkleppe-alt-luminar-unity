"""His shields (Web/forge/shields.js: the arms of Luminar on a kite, a round and a tower shield, and the Shield of Faith) for Unity: their shapes, with the ring he
hangs an axe or a mace from, to Assets/Luminar/Resources/Forge/shields.bytes (laid out as Tools/art/homestead.js has it, turned to Unity's hand by x), and their
painted faces to shield_<name>.bytes (png).      python3 Tools/unity/shields.py     needs the Web folder served on localhost:8773 and Chrome"""
import asyncio, base64, json, os, struct
import numpy as np
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')); OUT = ROOT + '/Assets/Luminar/Resources/Forge'
LIST = [('knight', 'kite', 3), ('kite', 'kite', 2), ('round', 'round', 0), ('captain', 'round', 2), ('tower', 'tower', 3), ('faith', 'faith', 3)]
JS = """async L => { const out = { m: [], f: {} };
  const put = (n, gs) => { const o = { n, p: [], q: [], c: [], t: [] }; for (const [m, col] of gs) { const g = m.geometry; m.updateMatrix(); const N = new THREE.Matrix3().getNormalMatrix(m.matrix), v = new THREE.Vector3(), a = g.attributes, b = o.p.length / 3; for (let i = 0; i < a.position.count; i++) { v.fromBufferAttribute(a.position, i).applyMatrix4(m.matrix); o.p.push(v.x, v.y, v.z); v.fromBufferAttribute(a.normal, i).applyMatrix3(N).normalize(); o.q.push(v.x, v.y, v.z); if (col) o.c.push(col.r, col.g, col.b); else o.c.push(a.color.array[i * 3], a.color.array[i * 3 + 1], a.color.array[i * 3 + 2]); } const ix = g.index ? g.index.array : a.position.array.map((_, i) => i).slice(0, a.position.count); for (const i of ix) o.t.push(i + b); } out.m.push(o); };
  for (const [name, id, t] of L) { SHIELDS.make(id, null, null, t); }
  await new Promise(r => setTimeout(r, 1500));
  for (const [name, id, t] of L) { const G = SHIELDS.make(id, null, null, t), face = G.children[0], body = []; await new Promise(r => setTimeout(r, 200));
    out.f[name] = face.material.map.image.toDataURL('image/png').split(',')[1]; put(name + ':face', [[face, new THREE.Color(1, 1, 1)]]);
    G.children.slice(1).forEach(c => { if (!c.isMesh || c.material.map || Math.abs(c.position.y + 0) > 0.05 && c.position.y < 0) return; body.push([c, c.geometry.attributes.color ? null : c.material.color]); }); put(name, body); }
  put('ring', [[CARRY.hanger('axe', false), null]]); return out; }"""
async def main():
    from playwright.async_api import async_playwright
    async with async_playwright() as p:
        b = await p.chromium.launch(executable_path='/usr/bin/google-chrome', args=["--use-gl=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"]); pg = await b.new_page()
        await pg.route("https://cdnjs.cloudflare.com/**", lambda r: r.fulfill(path="/tmp/websurf/node_modules/three/build/three.min.js", content_type="application/javascript"))
        await pg.add_init_script("window.LOOK_STOP=true"); await pg.goto("http://localhost:8773/look/index.html"); await pg.wait_for_timeout(2500); o = await pg.evaluate(JS, LIST); await b.close()
    w = [b'HOM1', struct.pack('<I', len(o['m']))]
    for m in o['m']:
        P, N, C = [np.array(m[k], float).reshape(-1, 3) for k in 'pqc']; P[:, 0] *= -1; N[:, 0] *= -1; T = np.array(m['t']).reshape(-1, 3)[:, [0, 2, 1]]; lim = max(.01, np.abs(P).max())
        q = np.c_[np.round(P / lim * 32767), np.round(N * 127).clip(-127, 127), np.round(C * 255).clip(0, 255)].astype(int); u, inv = np.unique(q, axis=0, return_inverse=True); T = inv.reshape(-1)[T]; assert len(u) < 65536; n = m['n'].encode()
        w += [struct.pack('<H', len(n)), n, struct.pack('<IIf', len(u), T.size, lim), u[:, :3].astype('<i2').tobytes(), u[:, 3:6].astype('i1').tobytes(), u[:, 6:].astype('u1').tobytes(), T.astype('<u2').tobytes()]; print(m['n'], len(u), T.size // 3, 'reach', P.min(0).round(2), P.max(0).round(2))
    j = json.dumps(dict(pieces=[], beasts=[])).encode(); w += [struct.pack('<I', len(j)), j]; open(OUT + '/shields.bytes', 'wb').write(b''.join(w))
    for k, v in o['f'].items(): d = base64.b64decode(v); open(f'{OUT}/shield_{k}.bytes', 'wb').write(d); print(k, len(d) // 1024, 'KB')
asyncio.run(main())
