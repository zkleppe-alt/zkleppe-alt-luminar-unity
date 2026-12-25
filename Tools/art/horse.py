"""The tournament horse (Quaternius, CC0) in a caparison made here: Web/joust/horse.js and Assets/Luminar/Resources/Hunt/horse.bytes.
Every point keeps a zone, so its coat and its cloth can take any colours: 0 as it is, 1 coat, 2 coat dark, 3 coat light, 4 mane and tail,
5 cloth, 6 cloth's second colour.   python3 Tools/art/horse.py <folder with Horse.gltf>"""
import json, base64, sys, os, struct
import numpy as np
from scipy.spatial import cKDTree
SRC = sys.argv[1]; R = os.path.join(os.path.dirname(__file__), '..', '..'); FPS = 20; HIGH = 2.32
CLIPS = dict(idle='Idle', look='Idle_2', walk='Walk', run='Gallop', leap='Gallop_Jump')
CT = {5120: 'i1', 5121: 'u1', 5122: '<i2', 5123: '<u2', 5125: '<u4', 5126: '<f4'}; NC = dict(SCALAR=1, VEC2=2, VEC3=3, VEC4=4, MAT4=16)
def quat(q): x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
def b64(a): return base64.b64encode(a.tobytes()).decode()
g = json.load(open(f'{SRC}/Horse.gltf')); buf = base64.b64decode(g['buffers'][0]['uri'].split(',', 1)[1])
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

rest = pose(); names = [nodes[j]['name'] for j in J]; P, JI, JW, I, Z, C = [], [], [], [], [], []; base = 0; ZN = {'Main': 1, 'Main_Dark': 2, 'Main_Light': 3, 'Hair': 4}
for n in nodes:
    if 'mesh' not in n: continue
    for p in g['meshes'][n['mesh']]['primitives']:
        v = acc(p['attributes']['POSITION']).astype(float); m = g['materials'][p['material']]; P.append(v); JI.append(acc(p['attributes']['JOINTS_0']).astype(int)); w = acc(p['attributes']['WEIGHTS_0']).astype(float); JW.append(w / w.sum(1, keepdims=True)); I.append(acc(p['indices'])[:, 0].astype(int) + base); Z.append(np.full(len(v), ZN.get(m['name'], 0))); C.append(np.tile(np.clip(np.array(m['pbrMetallicRoughness']['baseColorFactor'][:3]), 0, 1) ** (1 / 2.2), (len(v), 1))); base += len(v)
P, JI, JW, I, Z, C = map(np.concatenate, (P, JI, JW, I, Z, C)); mats = lambda W: np.stack([W[j] @ IB[k] for k, j in enumerate(J)]); skin = lambda M, P, JI, JW: np.einsum('nk,nkij,nj->ni', JW, M[JI], np.c_[P, np.ones(len(P))])[:, :3]
M0 = mats(rest); v0 = skin(M0, P, JI, JW); lo, hi = v0.min(0), v0.max(0); S = HIGH / (hi[1] - lo[1]); mid = (lo + hi) / 2; F = np.eye(4); F[:3, :3] *= S; F[:3, 3] = [-mid[0] * S, -lo[1] * S, -mid[2] * S]; w0 = v0 * S + F[:3, 3]
# the trunk: points the body's own joints carry
trunk = np.array([any(k in names[j] for k in ('Body', 'Back', 'Torso')) and not any(k in names[j] for k in ('Leg', 'Shoulder')) for j in range(len(J))]); main = JI[np.arange(len(P)), JW.argmax(1)]; T = trunk[main] | np.array([('Shoulder' in names[j]) for j in main]); b = w0[T]; tree = cKDTree(b); ti = np.where(T)[0]
z0, z1 = np.percentile(b[:, 2], 3), np.percentile(b[:, 2], 97); NZ, NU = 22, 15; hem = 0.52; cloth, czone = [], []
for i in range(NZ + 1):
    f = i / NZ; z = z0 - 0.10 + f * (z1 - z0 + 0.16); near = b[np.abs(b[:, 2] - np.clip(z, z0 + .05, z1 - .05)) < 0.14]; top = near[:, 1].max() + 0.05; wide = np.abs(near[:, 0]).max() + 0.075; end = min(f, 1 - f); pinch = 0.86 + 0.14 * min(1, end * 9)
    for k in range(NU + 1):
        u = k / NU * 2 - 1; a_ = abs(u); s = np.sign(u)
        if a_ < 0.45: an = a_ / 0.45 * np.pi / 2; x, y = np.sin(an) ** 0.8 * wide * pinch, top - (1 - np.cos(an)) * 0.42
        else: d = (a_ - 0.45) / 0.55; x, y = (wide * pinch + 0.05 * d + 0.035 * d * np.sin(i * 1.9)), top - 0.42 - d * (top - 0.42 - hem)
        cloth.append([s * x, y, z]); edge = a_ > 0.94 or i in (0, NZ); czone.append(6 if edge or ((f > 0.5) != (u > 0) and a_ > 0.3 and False) else 5)
cloth = np.array(cloth); czone = np.array(czone); _, q = tree.query(cloth); q = ti[q]; ci, cw = JI[q].copy(), JW[q].copy()
for r in range(len(q)):   # the hanging cloth follows the trunk, not the legs under it
    bad = ~trunk[ci[r]]; 
    if bad.any(): cw[r][bad] = 0
    if cw[r].sum() < 1e-3: 
        tt = np.where(trunk[main])[0]; n_ = tt[np.argmin(((w0[tt] - cloth[r]) ** 2).sum(1))]; ci[r], cw[r] = JI[n_], JW[n_]
    cw[r] /= cw[r].sum()
Minv = np.linalg.inv(np.einsum('nk,nkij->nij', cw, M0[ci])); cp = np.einsum('nij,nj->ni', Minv, np.c_[(cloth - F[:3, 3]) / S, np.ones(len(cloth))])[:, :3]; ct = []
for i in range(NZ):
    for k in range(NU): a0 = i * (NU + 1) + k; b0 = a0 + NU + 1; ct += [a0, b0, a0 + 1, a0 + 1, b0, b0 + 1]
under = (w0[:, 2] > z0 - .06) & (w0[:, 2] < z1 + .02) & (w0[:, 1] > 0.98) & (Z > 0) & (Z < 4) & ~np.array([any(k in names[j] for k in ('Neck', 'Head', 'Ear', 'Tail')) for j in main]); Z[under] = 5   # what's beneath the cloth is the cloth's colour, so nothing shows through as he gallops
nH = len(P); I = np.concatenate([I, np.array(ct) + nH]); P = np.concatenate([P, cp]); JI = np.concatenate([JI, ci]); JW = np.concatenate([JW, cw]); Z = np.concatenate([Z, czone]); C = np.concatenate([C, np.ones((len(cp), 3)) * .5])
used = sorted(set(JI[JW > 0.01].tolist())); re = {k: i for i, k in enumerate(used)}; order = np.argsort(-JW, 1); JI, JW = np.take_along_axis(JI, order, 1), np.take_along_axis(JW, order, 1); JI = np.vectorize(lambda k: re.get(k, 0))(JI)
key = np.c_[np.round(P, 4), Z, JI]; _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); I = inv.reshape(-1)[I]; P, C, JI, JW, Z = P[first], C[first], JI[first], JW[first], Z[first]; clips = {}; sad = [k for k in used if names[k] in ('Torso', 'Back', 'Torso2')]; seat = {}
for k, a in CLIPS.items():
    A = next(x for x in g['animations'] if x['name'].split('|')[-1] == a); D = min(6., max(g['accessors'][s['input']]['max'][0] for s in A['samplers'])); N = max(2, int(round(D * FPS)) + 1); fr = np.stack([(F @ mats(pose(A, D * i / (N - 1))))[used][:, :3, :] for i in range(N)]); clips[k] = dict(d=round(D, 3), n=N, m=b64(np.round(fr * 1000).clip(-32767, 32767).astype('<i2')))
v = np.einsum('nk,nkij,nj->ni', JW, np.stack([(F @ M0[k]) for k in used])[JI], np.c_[P, np.ones(len(P))])[:, :3]; h = v[(Z > 0) & (Z < 6)]; back = h[(np.abs(h[:, 0]) < .1) & (np.abs(h[:, 2] + 0.05) < .12)]; zs = float(-0.05); ys = float(back[:, 1].max()); near = int(np.argmin(((v - [0, ys, zs]) ** 2).sum(1)))
lim = float(np.abs(P).max()); out = dict(joints=len(used), lim=round(lim, 5), seat=[round(ys, 3), zs, near], pos=b64(np.round(P / lim * 32767).astype('<i2')), col=b64(np.round(C * 255).astype('u1')), zone=b64(Z.astype('u1')), ji=b64(JI.astype('u1')), jw=b64(np.round(JW * 255).astype('u1')), idx=b64(I.astype('<u2')), clips=clips)
open(f'{R}/Web/joust/horse.js', 'w').write('// the tournament horse, by Quaternius (CC0), dressed by Tools/art/horse.py\nwindow.HORSE = ' + json.dumps(out) + ';\n'); un = base64.b64decode; nm = lambda s: struct.pack('<H', len(s)) + s.encode()
B = b'LUMZ' + struct.pack('<IIIffII', len(P), len(I), len(used), lim, ys, near, len(clips)) + un(out['pos']) + un(out['col']) + un(out['zone']) + un(out['ji']) + un(out['jw']) + un(out['idx'])
for c, q in clips.items(): B += nm(c) + struct.pack('<fI', q['d'], q['n']) + un(q['m'])
open(f'{R}/Assets/Luminar/Resources/Hunt/horse.bytes', 'wb').write(B); print('points', len(P), 'tris', len(I) // 3, 'joints', len(used), 'size', v.min(0).round(2), v.max(0).round(2), 'seat', ys, {k: c['n'] for k, c in clips.items()}, len(B) // 1024, 'KB')
