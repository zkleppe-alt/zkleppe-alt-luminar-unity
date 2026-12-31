# The realm's ground paint and rivers round Hearthvale, for the browser's Web/valley: land0.png and land1.png (how much of each painting), rivers.json, and the grounds' paintings.
#   python3 Tools/art/valley/land.py [ironhold ironhold]   (land.bin and far.bin, the hills themselves, come from Show.cs.txt)
import json, os, sys
import numpy as np
from PIL import Image
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'); W = R + '/Assets/Luminar/World/'; TOWN, FOLDER = (sys.argv + ['hearthvale', 'valley'])[1:3] if len(sys.argv) > 2 else ('hearthvale', 'valley'); O = R + f'/Web/{FOLDER}/'; REACH = 1150
w = json.load(open(W + 'world.json')); cx, cy, cz = json.load(open(W + f'Villages/{TOWN}.json'))['centre']; n = w['alphaRes']; sx, sz = w['size'][0] / n, w['size'][2] / n
a = np.concatenate([np.array(Image.open(W + f'splat{k}.png').convert('RGBA')) for k in range(w['splats'])], 2).astype(float)[::-1]; a /= a.sum(2, keepdims=True) + 1e-9
i0, i1 = max(0, int((cx - REACH) / sx)), min(n, int((cx + REACH) / sx)); j0, j1 = max(0, int((cz - REACH) / sz)), min(n, int((cz + REACH) / sz)); a = a[j0:j1, i0:i1]
L = [l['name'] for l in w['layers']]; g = lambda *k: sum(a[..., L.index(x)] for x in k)
for f, ch in (('land0', (g('Road dirt'), g('Fell grass', 'Marsh'), g('Iron rock'))), ('land1', (g('Rock', 'Ash'), g('Desert sand', 'Sand and salt', 'Snow'), g('Dry scrub')))):
    Image.fromarray((np.stack(ch, 2)[::-1] * 255 + 0.5).astype(np.uint8)).save(O + f'art/{f}.png' if FOLDER == 'valley' else O + f'{f}.png')
for t in ('road_dirt', 'fell_grass', 'iron_rock', 'rock', 'desert_sand', 'dry_scrub', 'forest_floor'):
    im = Image.open(R + f'/Assets/Luminar/Art/Ground/{t}.jpg').convert('RGB'); im.resize((512, 512), Image.LANCZOS).save(R + f'/Web/valley/art/{t}.jpg', quality=88)
import gzip
H = np.frombuffer(gzip.open(W + 'heights.r16.gz').read(), '<u2').reshape(w['heightRes'], -1) / 65535 * w['size'][1]
def ground(x, z):
    m = w['heightRes'] - 1; u, v = min(max(x / w['size'][0] * m, 0), m - 1e-6), min(max(z / w['size'][2] * m, 0), m - 1e-6); i, j = int(u), int(v); u -= i; v -= j
    return (H[j, i] * (1 - u) + H[j, i + 1] * u) * (1 - v) + (H[j + 1, i] * (1 - u) + H[j + 1, i + 1] * u) * v
def reach(p):   # each side of the water reaches out to where the bank comes up out of it (LuminarSceneBuilder.World.cs: RiverMesh)
    q = [a + (b - a) * k / n for a, b in zip(p[:-1], p[1:]) for n in [max(1, int(np.ceil(np.hypot(b[0] - a[0], b[2] - a[2]) / 2.5)))] for k in range(n)] + [p[-1]]; out = []
    for i, c in enumerate(q):
        d = q[min(i + 1, len(q) - 1)] - q[max(i - 1, 0)]; d = d[[0, 2]] / (np.hypot(d[0], d[2]) + 1e-9); e = []
        for s in (-1, 1): o = next((o for o in np.arange(c[3] / 2, c[3] + 5, .1) if ground(c[0] + s * d[1] * o, c[2] - s * d[0] * o) > c[1] + .01), None); e.append(0 if o is None else max(0, o + .35 - c[3]))
        out.append(e)
    for r in (range(1, len(q)), range(len(q) - 2, -1, -1)):
        for i in r:
            j = i - 1 if r.step > 0 else i + 1
            for s in (0, 1): out[i][s] = min(out[i][s], out[j][s] + .9)
    return [[round(float(c[0] - cx), 2), round(float(c[1] - cy), 2), round(float(c[2] - cz), 2), round(float(c[3] + e[0]), 2), round(float(c[3] + e[1]), 2)] for c, e in zip(q, out)]
riv = []
for r in w['rivers']:
    p = np.array(r['points']).reshape(-1, 4); near = (abs(p[:, 0] - cx) < REACH) & (abs(p[:, 2] - cz) < REACH)
    if near.sum() > 1: riv.append({'name': r['name'], 'p': reach(p[near])})
json.dump({'box': [i0 * sx - cx, j0 * sz - cz, i1 * sx - cx, j1 * sz - cz], 'sea': w['seaLevel'] - cy, 'rivers': riv}, open(O + 'rivers.json', 'w'))
