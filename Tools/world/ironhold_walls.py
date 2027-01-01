# Ironhold's walls and the hill they climb. The mountain's shoulder ran into the back of the town: the keep's bailey was a pit in it and its back wall stood lower than the hill behind. Here the hill is cut back:
# the bailey runs on behind the keep (level, for the knights' training ground), clear flat ground lies outside every wall, and only past that does the mountain rise. The wall climbs evenly over the mine's
# hill, its tops worked out from the ground as it is. Also what stands where: world.json's heights, the ground's paint, the wild trees, and Villages/ironhold.json.
# Run after build_world.py and ironhold_ground.py; running it again changes nothing that matters.     python3 Tools/world/ironhold_walls.py
import gzip, json, os, numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.optimize import linprog
W = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Luminar', 'World') + '/'
w = json.load(open(W + 'world.json')); S = w['size']; N = w['heightRes']; vp = W + 'Villages/ironhold.json'; v = json.load(open(vp)); cx, cy, cz = v['centre']
raw = np.frombuffer(gzip.open(W + 'heights.r16.gz').read(), '<u2').reshape(N, N); h = raw.astype(np.float64) / 65535 * S[1] - cy; was = h.copy()
X, Z = np.meshgrid(np.arange(N) * S[0] / (N - 1) - cx, np.arange(N) * S[2] / (N - 1) - cz)
R = 330; j0, j1 = np.searchsorted(Z[:, 0], [-R, R]); i0, i1 = np.searchsorted(X[0], [-R, R]); sub = np.s_[j0:j1, i0:i1]; x, z, g = X[sub], Z[sub], h[sub].copy()

FLOOR = 6.5; BX0, BX1, BZ0, BZ1 = -30, 22, 54, 126
#        x, z, the most the ground may stand there (None: as it is)
RING = [(22, 126, FLOOR), (46, 112, 10.5), (68, 95, 15.5), (90, 76, 16.5), (108, 54, 14.5), (110, 30, None), (96, 18, None), (94, 4, None), (89, -22, None), (86, -52, None), (46, -62, None), (2, -56, None),
        (-38, -46, None), (-66, -18, None), (-78, 14, None), (-74, 50, 1.8), (-62, 86, 4.5), (-30, 126, FLOOR)]
def along(p, q, cp, cq): n = int(np.hypot(q[0] - p[0], q[1] - p[1]) / 1.5) + 1; t = np.linspace(0, 1, n); return [(p[0] + (q[0] - p[0]) * a, p[1] + (q[1] - p[1]) * a, cp + (cq - cp) * a) for a in t]
caps = []
for a, b in zip(RING[:-1], RING[1:]):
    if a[2] is not None and b[2] is not None: caps += along(a, b, a[2], b[2])
caps += along((108, 54), (110, 30), 14.5, 10.5)
caps += along((BX0, BZ1), (BX1, BZ1), FLOOR, FLOOR); side = along((BX0, 74), (BX0, BZ1), FLOOR, FLOOR) + along((BX1, 74), (BX1, BZ1), FLOOR, FLOOR)
ring = np.array([(p[0], p[1]) for p in RING]); inside = np.zeros(x.shape, bool)
for (ax, az), (bx, bz) in zip(ring, np.roll(ring, -1, 0)):
    t = (az > z) != (bz > z); inside ^= t & (x < (bx - ax) * (z - az) / (bz - az + 1e-12) + ax)
top = np.full(x.shape, 1e9); SHELF, STEEP, GENTLE = 9.0, 0.72, 0.22
for px, pz, c in caps:
    d = np.hypot(x - px, z - pz); top = np.minimum(top, c + np.where(inside, d * GENTLE, np.maximum(0, d - SHELF) * STEEP))
for px, pz, c in side: top = np.where(inside, np.minimum(top, c + np.hypot(x - px, z - pz) * 0.30), top)
top = nd.gaussian_filter(top, 1.2)
# (rough, not ruled: the cut face of the mountain)
rng = np.random.default_rng(5); rough = nd.gaussian_filter(rng.standard_normal(x.shape), 5); rough /= rough.std(); far = np.clip((top - 24) / 14, 0, 1); top = top + rough * 1.6 * far
new = np.minimum(g, top); new = np.where(g - top > 0, new, g)
yard = np.maximum(np.maximum(BX0 - x, x - BX1), np.maximum(BZ0 - z, z - BZ1)); near = np.clip(1 - (yard - 0.6) / 3.2, 0, 1) * (z > 88); near = near * near * (3 - 2 * near); new = new * (1 - near) + FLOOR * near
h[sub] = new; moved = np.abs(h - was); print('ground moved: %.0f m2, deepest cut %.1f m' % ((moved > 0.05).sum() * S[0] * S[2] / (N - 1) ** 2, (was - h).max()))
gzip.GzipFile(W + 'heights.r16.gz', 'wb', mtime=0).write(np.clip(np.round((h + cy) / S[1] * 65535), 0, 65535).astype('<u2').tobytes())

# the paint: bare rock where it's steep now, the town's own ground where it isn't any more
n = w['alphaRes']; L = [l['name'] for l in w['layers']]; pics = [np.array(Image.open(W + f'splat{k}.png').convert('RGBA')) for k in range(w['splats'])]; a = np.concatenate(pics, 2).astype(np.float64)[::-1].copy()
gz_, gx_ = np.gradient(h, S[2] / (N - 1), S[0] / (N - 1)); steep = np.degrees(np.arctan(np.hypot(gx_, gz_))); at = lambda f: nd.map_coordinates(f, np.meshgrid((np.arange(n) + .5) / n * (N - 1), (np.arange(n) + .5) / n * (N - 1), indexing='ij'), order=1)
s, m = at(nd.gaussian_filter(steep, 1)), at(moved); on = np.clip(m / 0.6, 0, 1); rock = np.clip((s - 29) / 8, 0, 1) * 0.85; r_, i_, d_ = L.index('Rock'), L.index('Iron rock'), L.index('Dry scrub')
want = np.zeros_like(a); q = nd.gaussian_filter(rng.standard_normal((n, n)), 2.2); q = np.clip(q / q.std() * .5 + .30, 0, 1) * 0.7; want[..., r_] = rock; want[..., d_] = (1 - rock) * q; want[..., i_] = (1 - rock) * (1 - q); a = a * (1 - on[..., None]) + want * 255 * on[..., None]
# the roads: worn earth right across, so that they show on any ground (they were a thin stain two metres wide)
from_road = np.full((n, n), 1e9); AX, AZ = np.meshgrid((np.arange(n) + .5) * S[0] / n, (np.arange(n) + .5) * S[2] / n)
def curve(p):   # the road as it runs: smooth through its points (LuminarSceneBuilder.Roads.cs lays its earth along the same line)
    q = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); o = []
    for k in range(1, len(q) - 2):
        for t in np.arange(0, 1, 1 / 8): o.append(0.5 * (2 * q[k] + (q[k + 1] - q[k - 1]) * t + (2 * q[k - 1] - 5 * q[k] + 4 * q[k + 1] - q[k + 2]) * t * t + (3 * q[k] - q[k - 1] - 3 * q[k + 1] + q[k + 2]) * t ** 3))
    return np.array(o + [p[-1]])
for r in w['roads']:
    p = curve(np.array(r['points']).reshape(-1, 2))
    for k in range(len(p) - 1):
        lo, hi = np.minimum(p[k], p[k + 1]) - 14, np.maximum(p[k], p[k + 1]) + 14; b = np.s_[max(0, int(lo[1] / S[2] * n)):int(hi[1] / S[2] * n) + 1, max(0, int(lo[0] / S[0] * n)):int(hi[0] / S[0] * n) + 1]
        e = p[k + 1] - p[k]; t = np.clip(((AX[b] - p[k][0]) * e[0] + (AZ[b] - p[k][1]) * e[1]) / (e @ e), 0, 1); from_road[b] = np.minimum(from_road[b], np.hypot(AX[b] - p[k][0] - e[0] * t, AZ[b] - p[k][1] - e[1] * t))
way = np.clip((5.0 - from_road) / 2.4, 0, 1) * (at(h) + cy > w['seaLevel'] + .3); dirt = np.zeros(a.shape[2]); dirt[L.index('Road dirt')] = 255; way = np.maximum(way * .97, 0)[..., None]; a = a * (1 - way) + dirt * way
a = np.clip(a / np.maximum(1, a.sum(2, keepdims=True)) * 255 + .5, 0, 255).astype(np.uint8)[::-1]
for k in range(len(pics)): Image.fromarray(a[..., k * 4:k * 4 + 4]).save(W + f'splat{k}.png')

# the wild trees: none inside the walls or within bowshot's edge of them, nor on the roads
def H(px, pz): return float(nd.map_coordinates(h, [[(pz + cz) / S[2] * (N - 1)], [(px + cx) / S[0] * (N - 1)]], order=1)[0])
clear = nd.distance_transform_edt(~inside, sampling=(S[2] / (N - 1), S[0] / (N - 1))); t = json.load(open(W + 'trees.json')); tx, tz = np.array(t['x']) - cx, np.array(t['z']) - cz; keep = np.ones(len(tx), bool)
q = (abs(tx) < R - 5) & (abs(tz) < R - 5); ii = np.clip(((tx + cx) / S[0] * (N - 1)).astype(int) - i0, 0, x.shape[1] - 1); jj = np.clip(((tz + cz) / S[2] * (N - 1)).astype(int) - j0, 0, x.shape[0] - 1); keep[q & (clear[jj, ii] < 13)] = False
keep &= from_road[np.clip(((tz + cz) / S[2] * n).astype(int), 0, n - 1), np.clip(((tx + cx) / S[0] * n).astype(int), 0, n - 1)] > 5.5; print('trees cleared', (~keep).sum())
for k in 'kxzsr': t[k] = [o for o, y in zip(t[k], keep) if y]
json.dump(t, open(W + 'trees.json', 'w'), separators=(',', ':'))

# the walls: towers at the corners, the tops running straight from one to the next, never nearer than 6.4 m to the ground under them
P = [p[:2] for p in RING]; A, b = [], []
for k in range(len(P) - 1):
    for u in np.linspace(0, 1, 24):
        row = np.zeros(len(P)); row[k] += u - 1; row[k + 1] -= u; A.append(row); px, pz = P[k][0] * (1 - u) + P[k + 1][0] * u, P[k][1] * (1 - u) + P[k + 1][1] * u; b.append(-(max(H(px, pz), -1.0 if px > 80 and pz < 0 else -9) + 6.4))
level = np.zeros((2, len(P))); level[0, 6], level[0, 7], level[1, 8], level[1, 9] = 1, -1, 1, -1   # level over the East Gate and the Water Gate, so the walk meets theirs
tops = linprog(np.ones(len(P)), A_ub=np.array(A), b_ub=b, A_eq=level, b_eq=[0, 0], bounds=[(FLOOR + 7, FLOOR + 7) if k in (0, len(P) - 1) else (-9, 60) for k in range(len(P))]).x
v['walls'] = [dict(points=[c for p in P for c in p], towers=[1, 2, 3, 4, 5, 6, 8, 9, 10, 11, 12, 13, 15, 16], height=7.0, tops=[round(float(q), 2) for q in tops]),
              dict(points=[BX0, BZ1, BX1, BZ1, BX1, BZ0, BX0, BZ0, BX0, BZ1], towers=[0, 1, 2, 3], height=6.0, inner=True, tops=[FLOOR + 7, FLOOR + 7, FLOOR + 6, FLOOR + 6, FLOOR + 7])]
for k, p in enumerate(P): print(k, p, 'ground %.1f top %.1f' % (H(*p), tops[k]))
v['buildings'] = [q for q in v['buildings'] if q['name'] != 'The Training Ground'] + [dict(name='The Training Ground', kind='training', x=-4.0, z=106.0, yaw=180.0, w=44.0, d=34.0)]
wall = np.array([(px, pz) for px, pz in P] + [(BX0, BZ0), (BX1, BZ0)])
def crowded(px, pz): return BX0 - 3 < px < BX1 + 3 and pz > BZ0 - 3 and pz < BZ1 + 9 or any(np.hypot(*(np.array(P[k]) + (np.array(P[k + 1]) - P[k]) * u - (px, pz))) < 4.5 for k in range(len(P) - 1) for u in np.linspace(0, 1, 40))
v['trees'] = [q for q in v['trees'] if not crowded(q[0], q[1])]
for f in v['folk']:
    if f['name'] == 'A sentry on the wall': f['offset'] = [61.0, 26.0]
json.dump(v, open(vp, 'w'), ensure_ascii=False, indent=1)

# Hearthvale's own trees: none standing in the road out of it
hp = W + 'Villages/hearthvale.json'; txt = open(hp).read(); hv = json.loads(txt); hc = hv['centre']; lines = np.vstack([curve(np.array(r['points']).reshape(-1, 2)) for r in w['roads'][:1]]) - [hc[0], hc[2]]
stay = [q for q in hv['trees'] if np.hypot(lines[:, 0] - q[0], lines[:, 1] - q[1]).min() > 3.9]; print('Hearthvale trees in the road:', len(hv['trees']) - len(stay))
if len(stay) < len(hv['trees']): hv['trees'] = stay; json.dump(hv, open(hp, 'w'), ensure_ascii=False, indent=1 if txt.startswith('{\n "') else 2 if txt.startswith('{\n') else None)
