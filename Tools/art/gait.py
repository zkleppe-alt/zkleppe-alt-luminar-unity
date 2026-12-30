# How the knight stands, walks, jogs, sprints and creeps: taken off the Universal Animation Library's own clips (Quaternius, CC0), joint by joint, so his body, longer in the leg and
# heavier in the shoulder than theirs, can wear them.   python3 Tools/art/gait.py <AnimationLibrary_Godot_Standard.gltf>
# Writes Assets/Luminar/Resources/Body/gait.json (read by LuminarGait.cs) and Web/forge/gait_data.js. For each clip: the seconds it lasts, the metres one cycle covers for a leg one metre long, and for
# each joint its turn from standing straight with the arms down (in its parent's frame; x to his LEFT, y up, z ahead), and how his hips ride, for a leg one metre long.
import json, sys, os
import numpy as np
src = sys.argv[1]; g = json.load(open(src)); buf = open(os.path.join(os.path.dirname(src), g['buffers'][0]['uri']), 'rb').read(); N = g['nodes']
def acc(i):
    a = g['accessors'][i]; v = g['bufferViews'][a['bufferView']]; n = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a['type']]; assert a['componentType'] == 5126
    return np.frombuffer(buf, '<f4', a['count'] * n, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, n).astype(float)
par = {c: i for i, n in enumerate(N) for c in n.get('children', [])}; ID = {n.get('name'): i for i, n in enumerate(N)}
def mul(a, b): x, y, z, w = a; X, Y, Z, W = b; return np.array([w * X + x * W + y * Z - z * Y, w * Y - x * Z + y * W + z * X, w * Z + x * Y - y * X + z * W, w * W - x * X - y * Y - z * Z])
inv = lambda q: np.array([-q[0], -q[1], -q[2], q[3]]); rot = lambda q, v: mul(mul(q, np.array([*v, 0.])), inv(q))[:3]
def between(a, b): a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); q = np.array([*np.cross(a, b), 1 + a @ b]); return q / np.linalg.norm(q)
def slerp(a, b, u):
    d = a @ b; b = b if d >= 0 else -b; d = abs(d)
    if d > .9995: q = a + (b - a) * u; return q / np.linalg.norm(q)
    t = np.arccos(d); return (np.sin((1 - u) * t) * a + np.sin(u * t) * b) / np.sin(t)
class Clip:
    def __init__(s, name):
        a = next(a for a in g['animations'] if a['name'] == name); s.ch = {(c['target']['node'], c['target']['path']): (acc(a['samplers'][c['sampler']]['input'])[:, 0], acc(a['samplers'][c['sampler']]['output'])) for c in a['channels']}; s.dur = max(t[-1] for t, _ in s.ch.values())
    def at(s, i, p, t):
        d = {'translation': [0, 0, 0], 'rotation': [0, 0, 0, 1], 'scale': [1, 1, 1]}[p]
        if (i, p) not in s.ch: return np.array(N[i].get(p, d), float)
        T, V = s.ch[i, p]; k = int(np.clip(np.searchsorted(T, t) - 1, 0, max(0, len(T) - 2)))
        if len(T) == 1: return V[0]
        u = np.clip((t - T[k]) / (T[k + 1] - T[k]), 0, 1); return slerp(V[k], V[k + 1], u) if p == 'rotation' else V[k] + (V[k + 1] - V[k]) * u
    def pose(s, t):
        W = {}
        def w(i):
            if i in W: return W[i]
            q, p, c = s.at(i, 'rotation', t), s.at(i, 'translation', t), s.at(i, 'scale', t)
            if i in par: Q, P, C = w(par[i]); W[i] = (mul(Q, q), P + rot(Q, p * C), C * c)
            else: W[i] = (q, p, c)
            return W[i]
        return {n: w(i)[:2] for n, i in ID.items()}
J = {'hips': ('DEF-hips', None), 'spine': ('DEF-spine.001', 'hips'), 'chest': ('DEF-spine.003', 'spine'), 'head': ('DEF-head', 'chest')}
for s, S in (('l', 'L'), ('r', 'R')): J.update({'arm_' + s: ('DEF-upper_arm.' + S, 'chest'), 'fore_' + s: ('DEF-forearm.' + S, 'arm_' + s), 'thigh_' + s: ('DEF-thigh.' + S, 'hips'), 'shin_' + s: ('DEF-shin.' + S, 'thigh_' + s), 'foot_' + s: ('DEF-foot.' + S, 'shin_' + s)})
T0 = Clip('A_TPose').pose(0); L0 = lambda n: T0[n][1]; ahead = L0('DEF-toe.L') - L0('DEF-foot.L'); print('faces', np.round(ahead, 2), 'left', np.round(L0('DEF-thigh.L') - L0('DEF-thigh.R'), 2)); LEG = np.linalg.norm(L0('DEF-thigh.L') - L0('DEF-shin.L')) + np.linalg.norm(L0('DEF-shin.L') - L0('DEF-foot.L')); print('leg', LEG)
rest = {}
for k, (b, p) in J.items():
    q = T0[b][0]; e = {'arm': 'DEF-forearm.', 'fore': 'DEF-hand.', 'thigh': 'DEF-shin.', 'shin': 'DEF-foot.'}.get(k.split('_')[0])
    if e: S = k[-1].upper(); q = mul(between(L0(e + S) - L0(b), np.array([(.12 if k[0] == 'a' else .04 if k[:2] == 'fo' else 0) * (1 if S == 'L' else -1), -1., 0])), q)
    rest[k] = q
hip0 = L0("DEF-hips")[1]
out = {}
for name, src_, n in (('idle', 'Idle_Loop', 24), ('walk', 'Walk_Loop', 24), ('stroll', 'Walk_Formal_Loop', 24), ('jog', 'Jog_Fwd_Loop', 24), ('sprint', 'Sprint_Loop', 24), ('creep', 'Crouch_Fwd_Loop', 24), ('crouch', 'Crouch_Idle_Loop', 16)):
    c = Clip(src_); P = [c.pose(c.dur * i / 240) for i in range(240)]; foot = {S: np.array([p['DEF-foot.' + S][1] for p in P]) for S in 'LR'}; toe = {S: np.array([p['DEF-toe.' + S][1] for p in P]) for S in 'LR'}; sp = 0.; start = 0
    if name not in ('idle', 'crouch'):
        v = []
        for S in 'LR':
            low = np.minimum(foot[S][:, 1] - foot[S][:, 1].min(), toe[S][:, 1] - toe[S][:, 1].min()); m = low < .012; d = (np.roll(toe[S][:, 2], -1) - np.roll(toe[S][:, 2], 1)) / (2 * c.dur / 240); v += list(-d[m][-d[m] > .1])
        sp = float(np.median(v)); start = int(np.argmax(foot['L'][:, 2] - foot['R'][:, 2]))
    R = {k: [] for k in J}; H = []; fl = np.minimum.reduce([np.minimum(foot[S][:, 1] - foot[S][:, 1].min(), toe[S][:, 1] - toe[S][:, 1].min()) for S in 'LR']); fl = np.convolve(np.r_[fl[-6:], fl, fl[:6]], np.ones(13) / 13, 'valid'); F = []   # F: how far both feet are off the ground
    for i in range(n):
        p = P[(start + round(i * 240 / n)) % 240]; W = {k: mul(p[b][0], inv(rest[k])) for k, (b, _) in J.items()}
        for k, (b, q) in J.items():
            r = W[k] if q is None else mul(inv(W[q]), W[k]); r = r / np.linalg.norm(r); r = -r if (R[k] and r @ R[k][-1] < 0) or (not R[k] and r[3] < 0) else r; R[k].append(r)
        F.append(round(float(fl[(start + round(i * 240 / n)) % 240] / LEG), 4)); H.append(((p['DEF-hips'][1] - np.array([0, hip0, 0])) / LEG))
    H = np.array(H); H[:, 2] -= H[:, 2].mean(); print(name, 'lasts %.2f' % c.dur, 'goes %.2f m/s' % sp, 'hips', np.round(H.min(0), 3), np.round(H.max(0), 3))
    out[name] = dict(n=n, dur=round(c.dur, 4), cycle=round(sp * c.dur / LEG, 4), hips=[round(float(x), 4) for h in H for x in h], fly=F, turn={k: [round(float(x), 4) for q in v for x in q] for k, v in R.items()})
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'); os.makedirs(root + '/Assets/Luminar/Resources/Body', exist_ok=True)
flat = {'clips': [dict(name=k, n=v['n'], dur=v['dur'], cycle=v['cycle'], hips=v['hips'], fly=v['fly'], turns=[dict(joint=j, q=q) for j, q in v['turn'].items()]) for k, v in out.items()]}
json.dump(flat, open(root + '/Assets/Luminar/Resources/Body/gait.json', 'w'), separators=(',', ':')); open(root + '/Web/forge/gait_data.js', 'w').write('window.GAITS=' + json.dumps(out, separators=(',', ':')) + ';\n')
