"""The deer and the stag (Quaternius, CC0; the browser game's models/look3) made small for the hunt: Web/hunt/animals.js.
Each is one mesh with its colours, up to four joints a point, and its clips as joint matrices (a 3x4 for each joint, fifteen a
second), so a player only has to blend matrices.   python3 Tools/art/animals.py <folder with Deer.gltf and Stag.gltf>"""
import json, base64, sys, os
import numpy as np
SRC = sys.argv[1]; OUT = os.path.join(os.path.dirname(__file__), '..', '..', 'Web/hunt/animals.js'); FPS = 15
CLIPS = dict(idle='Idle', look='Idle_2', low='Idle_Headlow', eat='Eating', walk='Walk', run='Gallop', leap='Gallop_Jump', die='Death', start='Idle_HitReact1')
CT = {5120: 'i1', 5121: 'u1', 5122: '<i2', 5123: '<u2', 5125: '<u4', 5126: '<f4'}; NC = dict(SCALAR=1, VEC2=2, VEC3=3, VEC4=4, MAT4=16)
def quat(q): x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
def b64(a): return base64.b64encode(a.tobytes()).decode()
def go(name, high, tint):
    g = json.load(open(f'{SRC}/{name}.gltf')); buf = base64.b64decode(g['buffers'][0]['uri'].split(',', 1)[1])
    def acc(i):
        a = g['accessors'][i]; v = g['bufferViews'][a['bufferView']]; return np.frombuffer(buf, CT[a['componentType']], a['count'] * NC[a['type']], v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(a['count'], -1)
    nodes = g['nodes']; par = {c: i for i, n in enumerate(nodes) for c in n.get('children', [])}; skin = g['skins'][0]; J = skin['joints']; IB = acc(skin['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1)
    def pose(anim=None, t=0.):
        L = {}
        for i, n in enumerate(nodes): L[i] = [np.array(n.get('translation', [0, 0, 0]), float), np.array(n.get('rotation', [0, 0, 0, 1]), float), np.array(n.get('scale', [1, 1, 1]), float)]
        if anim:
            for c in anim['channels']:
                s = anim['samplers'][c['sampler']]; T = acc(s['input'])[:, 0]; V = acc(s['output']).astype(float); k = int(np.clip(np.searchsorted(T, t) - 1, 0, max(0, len(T) - 2))); u = 0 if len(T) < 2 else np.clip((t - T[k]) / max(1e-6, T[k + 1] - T[k]), 0, 1); a, b = V[k], V[min(k + 1, len(V) - 1)]
                p = c['target']['path']
                if p == 'rotation':
                    if a @ b < 0: b = -b
                    q = a + (b - a) * u; L[c['target']['node']][1] = q / np.linalg.norm(q)
                else: L[c['target']['node']][0 if p == 'translation' else 2] = a + (b - a) * u
        W = {}
        def world(i):
            if i in W: return W[i]
            m = np.eye(4); t_, r, s = L[i]; m[:3, :3] = quat(r) * s; m[:3, 3] = t_; W[i] = world(par[i]) @ m if i in par else m; return W[i]
        for i in range(len(nodes)): world(i)
        return W
    rest = pose(); P, C, JI, JW, I = [], [], [], [], []; base = 0
    for ni, n in enumerate(nodes):
        if 'mesh' not in n: continue
        for p in g['meshes'][n['mesh']]['primitives']:
            v = acc(p['attributes']['POSITION']).astype(float); col = np.array(g['materials'][p['material']]['pbrMetallicRoughness']['baseColorFactor'][:3]); col = np.clip(col, 0, 1) ** (1 / 2.2)
            if 'JOINTS_0' in p['attributes']: ji = acc(p['attributes']['JOINTS_0']).astype(int); jw = acc(p['attributes']['WEIGHTS_0']).astype(float)
            else:   # the antlers hang from a joint: bring them into the skin's space and give them wholly to it
                q = ni
                while q not in J: q = par[q]
                k = J.index(q); v = (np.linalg.inv(rest[q] @ IB[k]) @ rest[ni] @ np.c_[v, np.ones(len(v))].T).T[:, :3]; ji = np.tile([k, 0, 0, 0], (len(v), 1)); jw = np.tile([1., 0, 0, 0], (len(v), 1))
            c = np.tile(col, (len(v), 1)); P.append(v); C.append(c); JI.append(ji); JW.append(jw / jw.sum(1, keepdims=True)); I.append(acc(p['indices'])[:, 0].astype(int) + base); base += len(v)
    P, C, JI, JW, I = map(np.concatenate, (P, C, JI, JW, I))
    def mats(W): return np.stack([W[j] @ IB[k] for k, j in enumerate(J)])
    def skinned(M): return np.einsum('nk,nkij,nj->ni', JW, M[JI], np.c_[P, np.ones(len(P))])[:, :3]
    v0 = skinned(mats(rest)); lo, hi = v0.min(0), v0.max(0); body = v0[JI[:, 0] != -1]; S = high / (hi[1] - lo[1]); mid = (lo + hi) / 2
    # stand it on the ground, nose toward +z, at its true size
    F = np.eye(4); F[:3, :3] *= S; F[:3, 3] = [-mid[0] * S, -lo[1] * S, -mid[2] * S]
    used = sorted(set(JI[JW > 0.01].tolist())); re = {k: i for i, k in enumerate(used)}
    order = np.argsort(-JW, 1); JI, JW = np.take_along_axis(JI, order, 1), np.take_along_axis(JW, order, 1); JI = np.vectorize(lambda k: re.get(k, 0))(JI)
    # pale below and on the rump, darker along the back, so it isn't one flat brown
    n01 = (v0 - lo) / (hi - lo); C = C * (1.12 - 0.3 * np.clip((n01[:, 1:2] - .45) / .3, 0, 1)) * tint; clips = {}
    q, inv = np.unique(np.c_[np.round(P, 4), np.round(C, 3), JI, np.round(JW, 2)], axis=0, return_index=True)[1], None
    key = np.c_[np.round(P, 4), np.round(C, 3), JI]; _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.reshape(-1); P, C, JI, JW, I = P[first], C[first], JI[first], JW[first], inv[I]
    for k, a in CLIPS.items():
        A = next(x for x in g['animations'] if x['name'].split('|')[-1] == a); D = max(g['accessors'][s['input']]['max'][0] for s in A['samplers']); D = min(D, 6.0); N = max(2, int(round(D * FPS)) + 1)
        fr = np.stack([(F @ mats(pose(A, D * i / (N - 1))))[used][:, :3, :] for i in range(N)]); clips[k] = dict(d=round(D, 3), n=N, m=b64(fr.astype('<f4').astype('<f2') if False else np.round(fr * 1000).clip(-32767, 32767).astype('<i2')))
    M0 = np.stack([(F @ mats(rest))[k] for k in used]); vs = np.einsum('nk,nkij,nj->ni', JW, M0[JI], np.c_[P, np.ones(len(P))])[:, :3]
    print(name, 'points', len(P), 'triangles', len(I) // 3, 'joints', len(used), 'size', vs.min(0).round(2), vs.max(0).round(2), {k: c['n'] for k, c in clips.items()})
    assert np.abs(fr).max() < 32
    lim = np.abs(P).max(); return dict(joints=len(used), lim=round(float(lim), 5), pos=b64(np.round(P / lim * 32767).astype('<i2')), col=b64(np.round(np.clip(C, 0, 1) * 255).astype('u1')), ji=b64(JI.astype('u1')), jw=b64(np.round(JW * 255).astype('u1')), idx=b64(I.astype('<u2')), clips=clips)
def binary(o):   # the same for Unity: Assets/Luminar/Resources/Hunt/animals.bytes (LuminarHuntArt reads it)
    import struct; b = b'LUMA' + struct.pack('<I', len(o)); un = base64.b64decode; name = lambda s: struct.pack('<H', len(s)) + s.encode()
    for k, a in o.items():
        P = un(a['pos']); I = un(a['idx']); b += name(k) + struct.pack('<IIIf', len(P) // 6, len(I) // 2, a['joints'], a['lim']) + P + un(a['col']) + un(a['ji']) + un(a['jw']) + I + struct.pack('<I', len(a['clips']))
        for c, q in a['clips'].items(): b += name(c) + struct.pack('<fI', q['d'], q['n']) + un(q['m'])
    return b
out = dict(doe=go('Deer', 1.32, np.array([1.25, 1.12, 1.0])), stag=go('Stag', 2.05, np.array([1.2, 1.08, 1.0])))
open(OUT, 'w').write('// the deer and the stag, by Quaternius (CC0), made small by Tools/art/animals.py\nwindow.ANIMALS = ' + json.dumps(out) + ';\n'); print(round(os.path.getsize(OUT) / 1024), 'KB')
U = os.path.join(os.path.dirname(__file__), '..', '..', 'Assets/Luminar/Resources/Hunt'); os.makedirs(U, exist_ok=True); open(os.path.join(U, 'animals.bytes'), 'wb').write(binary(out))
for k, a in out.items():   # Unity's bones need a turn and one even scale: check every joint is that
    w = 0
    for c in a['clips'].values(): m = np.frombuffer(base64.b64decode(c['m']), '<i2').reshape(-1, 3, 4)[:, :, :3] / 1000; n = np.linalg.norm(m, axis=1); d = np.abs(np.einsum('nij,nik->njk', m, m) / np.einsum('ni,nj->nij', n, n) - np.eye(3)).max(); w = max(w, d, (n.max(1) / n.min(1) - 1).max())
    print(k, 'worst skew or uneven scale', round(float(w), 4))
