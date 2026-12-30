# Hearthvale's ground put right, on the finished land (run once after build_world.py; run again it finds nothing to do):
#  - the Tarn Beck came down into the Miller's House, where the story begins. Its last stretch now bends round behind the house to the river, and the old channel is filled;
#  - the sheep hill and the slopes about the village were bare rock: grass now, wherever a sheep could stand.
import gzip, json, os, sys
import numpy as np
from PIL import Image
W = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Luminar', 'World') + '/'
w = json.load(open(W + 'world.json')); n = w['heightRes']; SX, SY, SZ = w['size']; CX, _, CZ = json.load(open(W + 'Villages/hearthvale.json'))['centre']
beck = next(r for r in w['rivers'] if r['name'] == 'Tarn Beck'); river = next(r for r in w['rivers'] if r['name'] == 'Hearth River'); P = np.array(beck['points']).reshape(-1, 4)
if abs(P[-1][0] - CX + 41) < 1: sys.exit('already done')
H = np.frombuffer(gzip.open(W + 'heights.r16.gz').read(), '<u2').reshape(n, n).astype(float) / 65535 * SY
keep = next(i for i, p in enumerate(P) if p[0] - CX < 6 and p[2] - CZ < 76) + 1; old = P[keep - 1:]; way = np.array([(0, 76.5), (-7, 78.5), (-14, 79), (-21, 77.5), (-28, 74.8), (-35, 71), (-41, 66.5)], float); ctl = np.vstack([P[keep - 2:keep, [0, 2]] - [CX, CZ], way])
line = [ctl[1]]   # a smooth bend through them, a point every couple of metres
for i in range(1, len(ctl) - 1):
    p0, p1, p2 = ctl[i - 1], ctl[i], ctl[i + 1]; p3 = ctl[min(i + 2, len(ctl) - 1)]
    for t in (1 / 3, 2 / 3, 1): line.append(0.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
line = np.array(line); d = np.r_[0, np.cumsum(np.hypot(*np.diff(line, axis=0).T))]; y0, y1 = P[keep - 1][1], 50.70; water = y1 + (y0 - y1) * (1 - d / d[-1]) ** 1.5; new = np.c_[line[:, 0] + CX, water, line[:, 1] + CZ, np.full(len(line), 4.0)]
xs, zs = np.arange(n) * SX / (n - 1), np.arange(n) * SZ / (n - 1); i0, i1 = np.searchsorted(xs, [CX - 75, CX + 40]); j0, j1 = np.searchsorted(zs, [CZ + 25, CZ + 115]); X, Z = np.meshgrid(xs[i0:i1], zs[j0:j1])
def off(Q):
    best = np.full(X.shape, 1e9); lvl = np.zeros(X.shape)
    for a, b in zip(Q[:-1], Q[1:]):
        dx, dz = b[0] - a[0], b[2] - a[2]; t = np.clip(((X - a[0]) * dx + (Z - a[2]) * dz) / (dx * dx + dz * dz + 1e-9), 0, 1); q = np.hypot(X - a[0] - t * dx, Z - a[2] - t * dz); m = q < best; best[m] = q[m]; lvl[m] = (a[1] + t * (b[1] - a[1]))[m]
    return best, lvl
dr, _ = off(np.array(river['points']).reshape(-1, 4)); do, _ = off(old); dk, _ = off(P[:keep]); dn, wn = off(new); h = H[j0:j1, i0:i1].copy()
fill = (do < 10.5) & (dr > 8.6) & (dk > 5.5); g = h.copy(); g[fill] = 52.0
for _ in range(4000): m = (np.roll(g, 1, 0) + np.roll(g, -1, 0) + np.roll(g, 1, 1) + np.roll(g, -1, 1)) / 4; g[fill] = m[fill]
far = np.maximum(0, dn - 4.0); bed = wn - 1.6 + np.clip((dn - 2.2) / 2.3, 0, 1) * 1.75; bank = wn + 0.15 + far * 0.42 + far ** 2 * 0.02
c = np.where(dn < 4.5, np.minimum(bed, bank), np.minimum(g, bank)); c = np.where((dn >= 4.5) & (dn < 7.5) & (dr > 9), np.maximum(c, wn + 0.2), c); c = np.where(dr < 7.6, h, c); near = dk < 4.2; c[near] = np.minimum(c, h)[near]
H[j0:j1, i0:i1] = c; raw = np.clip(np.round(H / SY * 65535), 0, 65535).astype('<u2').tobytes()
with gzip.GzipFile(W + 'heights.r16.gz', 'wb', mtime=0) as f: f.write(raw)
beck['points'] = [round(float(v), 2) for p in np.vstack([P[:keep], new[1:]]) for v in p]; json.dump(w, open(W + 'world.json', 'w'), indent=1)
# trees standing in the new water go
T = json.load(open(W + 'trees.json')); full = len(T['x']); gone = {i for i, (x, z) in enumerate(zip(T['x'], T['z'])) if min(np.hypot(new[:, 0] - x, new[:, 2] - z)) < 5.8}
for k, v in T.items():
    if isinstance(v, list) and len(v) == full: T[k] = [q for i, q in enumerate(v) if i not in gone]
json.dump(T, open(W + 'trees.json', 'w'), separators=(',', ':')); print(len(gone), 'trees out of the water')
# the ground's paint
res = w['alphaRes']; S = [np.array(Image.open(W + f'splat{k}.png').convert('RGBA'))[::-1].copy() for k in range(w['splats'])]; L = [l['name'] for l in w['layers']]; ax, az = (np.arange(res) + 0.5) * SX / res, (np.arange(res) + 0.5) * SZ / res; AX, AZ = np.meshgrid(ax, az)
gz_, gx_ = np.gradient(H, SZ / (n - 1), SX / (n - 1)); sl = np.degrees(np.arctan(np.hypot(gx_, gz_))); ii, jj = np.clip((ax / SX * (n - 1)).round().astype(int), 0, n - 1), np.clip((az / SZ * (n - 1)).round().astype(int), 0, n - 1); sl = sl[np.ix_(jj, ii)]
r = np.hypot(AX - CX, AZ - CZ); u = np.clip((190 - r) / 50, 0, 1) * np.clip((50 - sl) / 12, 0, 1); green = L.index('Fell grass'); ch = lambda l: S[l // 4][..., l % 4]
for name in ('Rock', 'Iron rock', 'Dry scrub'):
    l = L.index(name); a = ch(l).astype(float); move = a * u * 0.92; S[l // 4][..., l % 4] = np.round(a - move); S[green // 4][..., green % 4] = np.clip(np.round(ch(green) + move), 0, 255)
for k in range(w['splats']): Image.fromarray(S[k][::-1]).save(W + f'splat{k}.png')
print('done')
