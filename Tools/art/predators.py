"""The wolf (Quaternius, CC0; the browser game's models/look3), and a bear and a fox reshaped from it point by point: Web/hunt/predators.js.
All three go on the wolf's own joints and clips (the page draws each at its own size).   python3 Tools/art/predators.py <folder with Wolf.gltf>"""
import os, re, sys, json
import numpy as np
here = os.path.dirname(os.path.abspath(__file__)); src = open(os.path.join(here, 'animals.py')).read().split('\nout = dict(')[0]
src = src.replace('P, C, JI, JW, I = map(np.concatenate, (P, C, JI, JW, I))', "P, C, JI, JW, I = map(np.concatenate, (P, C, JI, JW, I)); P, C, JI, JW, I = SHAPE(P, C, JI, JW, I, [nodes[j]['name'] for j in J], np.linalg.inv(IB)[:, :3, 3])")
src = re.sub(r'CLIPS = dict\(.*?\)', "CLIPS = dict(idle='Idle', look='Idle_2', low='Idle_2_HeadLow', eat='Eating', walk='Walk', run='Gallop', die='Death', hit='Idle_HitReact1', bite='Attack')", src)
exec(compile(src, 'animals.py', 'exec'))
def lum(C): return C.mean(1, keepdims=True)
def group(names, JI, JW, test): k = np.array([bool(re.match(test, n)) for n in names]); return (JW * k[JI]).sum(1)
def smooth(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)
def fur(P, C, dark, light, back):   # his own two colours, darker along the back, and never quite even
    pale = smooth(.42, .60, lum(C)[:, 0]); black = lum(C)[:, 0] < .22; n = P[:, 1] / 2.0; k = np.array(dark) * (1 - pale[:, None]) + np.array(light) * pale[:, None]
    b = smooth(.86, 1.12, n) * (1 - pale); k = k * (1 - b[:, None]) + np.array(back) * b[:, None]; s = 1 + .09 * np.sin(P[:, 2] * 19 + P[:, 1] * 11) * np.sin(P[:, 0] * 23 + P[:, 1] * 17); k = k * s[:, None]; k[black] = [.07, .06, .06]; return k
def wolf(P, C, JI, JW, I, names, at):
    P = P.copy(); neck = group(names, JI, JW, r'Neck|Torso3'); P[:, 0] *= 1 + .16 * neck; return P, fur(P, C, (.47, .47, .48), (.80, .78, .73), (.27, .27, .30)), JI, JW, I
def limb(P, JI, JW, names, at, k):   # thicken each leg about its own bones
    out = P.copy()
    for S in 'LR':
        for chain in (['FrontUpperLeg', 'FrontLowerLeg', 'FF'], ['BackLeg', 'BackUpperLeg', 'BackLowerLeg', 'FFB']):
            pts = [at[names.index(f'{n}.{S}')] for n in chain]; ys = np.array([p[1] for p in pts]); w = group(names, JI, JW, '|'.join(re.escape(f'{n}.{S}') + '$' for n in chain)); o = np.argsort(ys); cx = np.interp(P[:, 1], ys[o], np.array([p[0] for p in pts])[o]); cz = np.interp(P[:, 1], ys[o], np.array([p[2] for p in pts])[o])
            out[:, 0] += (P[:, 0] - cx) * (k - 1) * w; out[:, 2] += (P[:, 2] - cz) * (k - 1) * w
    return out
def bear(P, C, JI, JW, I, names, at):
    N = {n: i for i, n in enumerate(names)}; Q = limb(P, JI, JW, names, at, 1.75); trunk = group(names, JI, JW, r'Body|Back$|Torso|FrontShoulder|BackShoulder|BackLeg|FrontUpperLeg'); neck = group(names, JI, JW, r'Neck'); head = group(names, JI, JW, r'Head|Ear'); tail = group(names, JI, JW, 'Tail'); ear = group(names, JI, JW, 'Ear')
    z0, z1 = at[N['BackShoulder.L']][2], at[N['FrontShoulder.L']][2]; t = (P[:, 2] - z0) / (z1 - z0); mid = 1.52
    up = np.maximum(0, P[:, 1] - mid); dn = np.maximum(0, mid - P[:, 1])
    hump = .24 * np.exp(-((t - .86) / .34) ** 2) + .06 * np.exp(-((t - .1) / .4) ** 2) + .20
    Q[:, 1] += trunk * (hump * smooth(0, .35, up) - .40 * smooth(.02, .5, dn) * np.exp(-((t - .5) / .55) ** 4) * (np.abs(P[:, 0]) < .60))
    Q[:, 0] += P[:, 0] * trunk * (.72 + .10 * np.sin(np.clip(t, 0, 1) * np.pi)) * smooth(.55, 1.15, P[:, 1])
    c = at[N['Neck2']]; Q[:, 0] += P[:, 0] * neck * .85; Q[:, 1] += neck * (P[:, 1] - np.interp(P[:, 2], [at[N['Neck1']][2], at[N['Neck3']][2]], [at[N['Neck1']][1], at[N['Neck3']][1]])) * .45
    # a broad head, a short square muzzle, small round ears, hardly a tail
    h = at[N['Head']]; d = P - h; m = smooth(.20, .75, d[:, 2]); Q += head[:, None] * np.c_[d[:, 0] * (.62 - .12 * m), d[:, 1] * (.26 - .06 * m), d[:, 2] * -.20 + 0]
    ears = []
    for S in 'LR':
        e = at[N['Ear1.' + S]]; w = group(names, JI, JW, r'Ear\d\.' + S); v = P - e; base = h + (e - h) * [1.62, 1.22, .80]; T = base + v * [.30, .04, .20] + [0, -.10, 0]; Q += (T - Q) * np.clip(w * 1.6, 0, 1)[:, None]; ears.append((base, N['Ear1.' + S]))
    b = at[N['Tail1']]; Q += tail[:, None] * ((b + (P - b) * [.75, .30, .13]) - Q)
    k = fur(P, C, (.36, .235, .145), (.44, .30, .19), (.27, .17, .105)); mz = (head * smooth(.30, .55, d[:, 2]))[:, None]; dark = lum(C)[:, 0] < .22; k = np.where(dark[:, None], k, k * (1 - mz) + np.array([.60, .46, .31]) * mz)
    for base, j in ears:   # round ears, each a small dished ball of its own
        m, n = 12, 7; a, b = np.meshgrid(np.arange(m + 1) / m * 2 * np.pi, np.arange(n + 1) / n * np.pi); a, b = a.ravel(), b.ravel(); q = np.c_[np.sin(b) * np.cos(a), np.sin(b) * np.sin(a), np.cos(b)]; dish = np.clip(q[:, 2], 0, 1) ** 3; o = len(Q); sx = np.sign(base[0])
        Q = np.r_[Q, base + np.c_[q[:, 0] * .150, q[:, 1] * .155 + .03, q[:, 2] * .065 - dish * .075] + [sx * .03, .0, 0]]; k = np.r_[k, np.array([.32, .21, .13]) * (1 - .45 * dish[:, None])]; JI = np.r_[JI, np.tile([j, 0, 0, 0], (len(q), 1))]; JW = np.r_[JW, np.tile([1., 0, 0, 0], (len(q), 1))]
        f = [[r * (m + 1) + c, r * (m + 1) + c + m + 1, r * (m + 1) + c + 1, r * (m + 1) + c + 1, r * (m + 1) + c + m + 1, r * (m + 1) + c + m + 2] for r in range(n) for c in range(m)]; I = np.r_[I, np.array(f).ravel() + o]
    return Q, k, JI, JW, I
def fox(P, C, JI, JW, I, names, at):
    N = {n: i for i, n in enumerate(names)}; Q = limb(P, JI, JW, names, at, .80); tail = group(names, JI, JW, r'Tail[2-8]'); head = group(names, JI, JW, 'Head'); T = np.array([at[N[f'Tail{i}']] for i in range(1, 9)]); o = np.argsort(T[:, 2]); cy = np.interp(P[:, 2], T[o, 2], T[o, 1]); Q[:, 0] += P[:, 0] * 1.0 * tail; Q[:, 1] += (P[:, 1] - cy) * .85 * tail
    for S in 'LR': e = at[N['Ear1.' + S]]; w = group(names, JI, JW, r'Ear\d\.' + S); Q += (P - e) * [.45, .55, .2] * w[:, None]
    trunk = group(names, JI, JW, r'Body|Back$|Torso|Neck'); Q[:, 0] -= P[:, 0] * .14 * trunk; h = at[N['Head']]; m = smooth(.35, .8, (P - h)[:, 2]) * head; Q[:, 0] -= P[:, 0] * .22 * m; k = fur(P, C, (.80, .40, .15), (.95, .90, .83), (.70, .32, .11)); sock = ((1 - smooth(.35, .75, P[:, 1])) * (1 - tail))[:, None]; k = k * (1 - sock) + np.array([.13, .10, .09]) * sock; tip = (tail * (1 - smooth(-2.75, -2.35, P[:, 2])))[:, None]; k = k * (1 - tip) + np.array([.95, .92, .86]) * tip; return Q, k, JI, JW, I
out = {}
for n, f in (('wolf', wolf), ('bear', bear), ('fox', fox)): SHAPE = f; out[n] = go('Wolf', 1.05, np.array([1., 1., 1.]))
for n in ('bear', 'fox'): del out[n]['clips']
OUT = os.path.join(here, '..', '..', 'Web/hunt/predators.js'); open(OUT, 'w').write('// the wolf, by Quaternius (CC0), and the bear and fox made from it, by Tools/art/predators.py\nObject.assign(window.ANIMALS, ' + json.dumps(out) + ');\nwindow.ANIMALS.bear.clips = window.ANIMALS.fox.clips = window.ANIMALS.wolf.clips;\n'); print(round(os.path.getsize(OUT) / 1024), 'KB')
