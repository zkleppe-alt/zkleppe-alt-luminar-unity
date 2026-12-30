# The menu's maps, drawn from the land itself: Resources/Map/realm.jpg, one for each town, and map.json (where each lies). Run again whenever the land or a town's plan changes.
import gzip, json, math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Luminar') + '/'; W = R + 'World/'; O = R + 'Resources/Map/'
w = json.load(open(W + 'world.json')); n = w['heightRes']; SX, SY, SZ = w['size']; H = np.frombuffer(gzip.open(W + 'heights.r16.gz').read(), '<u2').reshape(n, n) / 65535 * SY
a = np.concatenate([np.array(Image.open(W + f'splat{k}.png').convert('RGBA')) for k in range(w['splats'])], 2).astype(float)[::-1]; a /= a.sum(2, keepdims=True) + 1e-9
C = {'Meadow': (150, 178, 92), 'Fell grass': (134, 160, 88), 'Iron rock': (170, 116, 88), 'Desert sand': (226, 200, 142), 'Dry scrub': (196, 180, 122), 'Forest floor': (96, 124, 74), 'Rock': (158, 150, 140), 'Snow': (240, 242, 244), 'Ash': (150, 144, 142), 'Marsh': (124, 138, 98), 'Road dirt': (206, 172, 118), 'Sand and salt': (232, 220, 184)}; col = a @ np.array([C[l['name']] for l in w['layers']], float)
def pick(A, X, Z):
    fx = np.clip(X / SX * (A.shape[1] - 1), 0, A.shape[1] - 1.01); fz = np.clip(Z / SZ * (A.shape[0] - 1), 0, A.shape[0] - 1.01); i, j = fx.astype(int), fz.astype(int); u, v = fx - i, fz - j
    if A.ndim == 3: u, v = u[..., None], v[..., None]
    return (A[j, i] * (1 - u) + A[j, i + 1] * u) * (1 - v) + (A[j + 1, i] * (1 - u) + A[j + 1, i + 1] * u) * v
def draw(x0, x1, z0, z1, pw, ph, town, name):
    S = 2; W2, H2 = pw * S, ph * S; X, Z = np.meshgrid(x0 + (np.arange(W2) + .5) / W2 * (x1 - x0), z1 - (np.arange(H2) + .5) / H2 * (z1 - z0)); c = pick(col, X, Z); h = pick(H, X, Z); mx, mz = (x1 - x0) / W2, (z1 - z0) / H2
    gz, gx = np.gradient(h, mz, mx); c = c * np.clip(1 + (gx * -.6 + gz * .6) * (.55 if town else .8), .55, 1.35)[..., None]; step = 4 if town else 40; band = np.floor(h / step); line = (band != np.roll(band, 1, 0)) | (band != np.roll(band, 1, 1)); c[line] *= .93
    sea = h < w['seaLevel']; c[sea] = np.array((104, 158, 176)) - np.clip(w['seaLevel'] - h[sea], 0, 30)[:, None] * np.array((1.4, 1.2, .8)); c = c * .86 + np.array((236, 218, 178)) * .14; im = Image.fromarray(np.clip(c, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    P = lambda x, z: ((x - x0) / mx, (z1 - z) / mz)
    for l in w['lakes']:
        if abs(l['level'] - w['seaLevel']) > .05:
            p, q = P(l['x'] - l['rx'], l['z'] + l['rz']), P(l['x'] + l['rx'], l['z'] - l['rz']); d.ellipse([*p, *q], fill=(104, 164, 186))
    for r in w['rivers']:
        p = np.array(r['points']).reshape(-1, 4)
        for q, s in zip(p[:-1], p[1:]):
            t = max(3, int(2 * q[3] / mx * (1 if town else 1.5))); u, v = P(q[0], q[2]), P(s[0], s[2]); d.line([u, v], fill=(104, 164, 186), width=t); d.ellipse([v[0] - t / 2, v[1] - t / 2, v[0] + t / 2, v[1] + t / 2], fill=(104, 164, 186))
    if not town:
        for r in w['roads']: q = r['points']; d.line([P(q[i], q[i + 1]) for i in range(0, len(q), 2)], fill=(214, 184, 130), width=7, joint='curve')
    f = f"{W}Villages/{name.lower()}.json"
    if town and os.path.exists(f):
        V = json.load(open(f)); cx, _, cz = V['centre']
        def box(b, fill, edge=(74, 56, 40)):
            y = math.radians(b.get('yaw', 0)); k, s = math.cos(y), math.sin(y); hw, hd = b['w'] / 2, b['d'] / 2; q = [P(cx + b['x'] + x * k + z * s, cz + b['z'] - x * s + z * k) for x, z in ((-hw, -hd), (hw, -hd), (hw, hd), (-hw, hd))]; d.polygon(q, fill=fill); d.line(q + [q[0]], fill=edge, width=4)
            if max(b['w'], b['d']) > 7 and fill[0] > 120 and edge[0] < 100: L = (q[0], q[1], q[2], q[3]) if b['w'] >= b['d'] else (q[1], q[2], q[3], q[0]); m1 = [(L[0][i] + L[3][i]) / 2 for i in (0, 1)]; m2 = [(L[1][i] + L[2][i]) / 2 for i in (0, 1)]; d.line([*m1, *m2], fill=(96, 66, 44), width=3)
        for l in V.get('lanes') or []: q = l['points']; d.line([P(cx + q[i], cz + q[i + 1]) for i in range(0, len(q), 2)], fill=(214, 184, 130), width=int(3 / mx), joint='curve')
        sq = V.get('square')
        if sq and sq.get('w'): box(dict(sq), (216, 206, 188), (150, 138, 120))
        for b in V['buildings']:
            if not b.get('w') or not b.get('d') or b['w'] * b['d'] < 5: continue
            k = b.get('kind', ''); nm = b['name']; bed = k in ('pen', 'pasture', 'garden', 'field') or 'Garden' in nm or 'Peas' in nm
            if bed: box(b, (168, 186, 104), (110, 92, 60))
            elif 'Bridge' in nm or k == 'bridge': box(b, (150, 112, 72))
            elif 'hapel' in nm: box(b, (92, 116, 168))
            else: box(b, (186, 128, 78) if k != 'cottage' else (222, 184, 104))
    im = im.resize((pw, ph), Image.LANCZOS); im.save(f'{O}{name.lower()}.jpg', quality=88)
SKIP = ('Market Stall', 'Banner', 'Woodpile', 'Washing', 'Hen House', 'Notice', 'Lamp', 'Bench', 'Cart', 'Well', 'Crate', 'Barrel', 'Fence', 'Tree', 'Wall', 'Stair', 'Oak')
def spots(name):   # what the town's map names: the great places first, so the houses give way to them where there isn't room
    f = f"{W}Villages/{name.lower()}.json"
    if not os.path.exists(f): return []
    V = json.load(open(f)); cx, _, cz = V['centre']; seen, l = set(), []
    for b in V['buildings']:
        nm = b['name']
        if nm in seen or any(k in nm for k in SKIP) or not b.get('w'): continue
        seen.add(nm); great = any(k in nm for k in ('hapel', 'Inn', 'Tomb', 'Mill', 'Smith', 'Forge', 'Hall', 'Temple', 'Citadel', 'Harbour', 'Watchtower', 'Bakehouse', 'Cathedral', 'Palace', 'Gate')) and "Miller" not in nm; l.append((0 if great else 1, {'name': nm, 'x': round(cx + b['x'], 1), 'z': round(cz + b['z'], 1)}))
    return [q for _, q in sorted(l, key=lambda t: t[0])]
out = {'x0': 0, 'x1': SX, 'z0': 0, 'z1': SZ, 'towns': []}; draw(0, SX, 0, SZ, 1024, 1434, False, 'realm')
for v in w['villages']:
    r = max(140, v['radius'] * 1.45); draw(v['x'] - r, v['x'] + r, v['z'] - r, v['z'] + r, 1024, 1024, True, v['name']); out['towns'].append({'name': v['name'], 'x': v['x'], 'z': v['z'], 'r': round(r, 1), 'spots': spots(v['name'])})
json.dump(out, open(O + 'map.json', 'w'), indent=1); print(len(out['towns']), 'towns', os.popen(f'du -sh {O}').read())
