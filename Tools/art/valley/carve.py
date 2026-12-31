# Carves solid bodies out of the artist's pictures of a thing from the front, the back, the side and above (batch 12): what lies inside all of its outlines, its edges rounded, his pictures laid on it from
# whichever way each part faces. Writes Art/Valley/carved<sheet>.jpg and carved.bytes (read by LuminarSceneBuilder.Carved.cs). Feet at 0, the front toward +z, one metre high (scaled where it's put).
#   python3 Tools/art/valley/carve.py <folder of batch 12> Assets/Luminar/Art/Valley [name ...]
import sys, os, struct
import numpy as np, cv2
from scipy import ndimage as nd
from skimage import measure
import fast_simplification
Q, OUT = sys.argv[1], sys.argv[2]; P = {f[:-4]: os.path.join(d, f) for d, _, fs in os.walk(Q) for f in fs if f.endswith('.png') and '__MACOSX' not in d}
# name: triangles, how round (share of its height), which way its side picture looks (its front to the 'l'eft or the 'r'ight; None: no side view that can be used, so as deep as given), sheet
W = dict(sheep=(1500, .26, 'l', 'a'), goat=(1800, .14, 'l', 'a'), abigail=(1800, .14, 'l', 'a'), hen=(1200, .18, 'r', 'a'))
W.update({'guard-helmet': (1500, .30, 'r', 'a'), 'milking-stool': (700, .03, 'l', 'b'), 'bar-stool': (1100, .02, 'l', 'b'), 'strikers-bell': (2200, .015, 'l', 'b'), 'swing': (1500, .02, 'l', 'b'), 'saw-frame': (1700, .012, 'l', 'b'),
          'porch-shield': (700, .03, 'r', 'b'), 'tomb-door': (500, .03, 'r', 'b'), 'log-carriage': (1500, .02, .68, 'b'), 'log-pile': (1300, .03, 'r', 'b'), 'sawdust-pile': (700, .35, 'l', 'b'), 'sawn-planks': (700, .015, 'l', 'b')})
# what outlines alone can't tell: X across and Z toward the front from -1 to 1, Y up from 0 to 1
def three(X, Y, Z): a = np.degrees(np.arctan2(X, Z)); return np.where(Y > .66, X ** 2 / .66 ** 2 + Z ** 2 / .72 ** 2 < 1, (np.abs(np.abs(a) - 180) < 24) | (np.abs(np.abs(a) - 57) < 24))
MORE = {'sheep': lambda X, Y, Z: (Y < .60) | (np.abs(X) < .62) | (Z > .40), 'abigail': lambda X, Y, Z: (Y < .58) | (np.abs(X) < .60) | (Z > .30), 'goat': lambda X, Y, Z: (Y < .58) | (np.abs(X) < .60) | (Z > .30), 'tomb-door': lambda X, Y, Z: Z < .50, 'milking-stool': three, 'bar-stool': lambda X, Y, Z: (Y < .80) | (X ** 2 + Z ** 2 < .92), 'sawdust-pile': lambda X, Y, Z: X ** 2 + Z ** 2 < 1, 'guard-helmet': lambda X, Y, Z: X ** 2 + Z ** 2 < 1.02,
        'swing': lambda X, Y, Z: np.where((np.abs(X) > .56) | (Y > .87), Z > .02, Z < .35), 'strikers-bell': lambda X, Y, Z: (Y > .60) | (Y < .13) | np.where(np.abs(X) > .80, (np.abs(Z) < .22) & (X < 0), np.where(np.abs(X) > .42, np.abs(Z) < .32, True)),
        'log-carriage': lambda X, Y, Z: np.where(Y > .56, (np.abs(Z) > .50) & (np.abs(Z) < .80), np.where((Y > .16) & (Y < .40), (np.abs(Z) > .62) & (np.abs(Z) < .84) | (np.abs(Z) < .5), np.where(Y < .16, (np.abs(Z) > .6) | (Y < .075), True)))}
FLAT = {'strikers-bell', 'swing', 'saw-frame', 'antlers', 'farm-gate', 'guard-helmet', 'sawdust-pile', 'sawn-planks', 'log-pile', 'milking-stool', 'tomb-door'}   # not cut to their outline from above
LEGS = {'abigail': (.36, .16), 'sheep': (.42, .16), 'goat': (.36, .16), 'hen': (.34, .11)}   # up to where, and where they're clear of the body
TOPS = {'guard-helmet': .5, 'sheep': .8}   # how readily the picture from above is taken
SHEET = {'a': 2048, 'b': 2048}; WIDE = {'a': 330, 'b': 250}
def read(n):
    if n.startswith('abigail'):   # Hannah's little one: the goat, her brown coat white
        im = read('goat' + n[7:]).copy(); g = cv2.cvtColor(im[..., :3], cv2.COLOR_BGR2HSV).astype(np.float32); brown = np.clip((g[..., 1] - 70) / 60, 0, 1) * np.clip((g[..., 2] - 95) / 50, 0, 1) * ((g[..., 0] > 6) & (g[..., 0] < 24)); lum = g[..., 2:3] / 255; to = np.array([205, 226, 236], np.float32) * (0.55 + .55 * lum); im[..., :3] = np.clip(im[..., :3] * (1 - brown[..., None]) + to * brown[..., None], 0, 255); return im
    im = cv2.imread(P[n], cv2.IMREAD_UNCHANGED); a = im[..., 3]; b, g, r = [im[..., k].astype(int) for k in range(3)]; near = cv2.erode((a > 100).astype(np.uint8), np.ones((9, 9), np.uint8), borderValue=0) == 0
    im[..., 3] = np.where(near & (r > g + 22) & (b > g + 12), 0, a)   # (what's left at the edges of the magenta these were painted on)
    l, m, st, _ = cv2.connectedComponentsWithStats((im[..., 3] > 90).astype(np.uint8)); keep = np.isin(m, [i for i in range(1, l) if st[i, 4] > 60]); im[..., 3] = np.where(keep, im[..., 3], 0); ys, xs = np.where(keep); return im[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
def bled(im):
    a = im[..., 3]; o = im[..., :3].astype(np.float32); k = (cv2.erode(a, np.ones((3, 3), np.uint8)) > 200).astype(np.float32); o *= k[..., None]
    for r in (3, 5, 9, 17, 33, 65, 129, 257):
        b = cv2.blur(o, (r, r)); w = cv2.blur(k, (r, r)); m = (k == 0) & (w > 1e-4); o[m] = b[m] / w[m][:, None]; k[m] = 1
    return np.clip(o, 0, 255).astype(np.uint8)
def fit(mask, w, h): return cv2.resize((mask > 110).astype(np.float32), (w, h), interpolation=cv2.INTER_AREA) > .5
def edge(m, R):   # 1 at the outline, 0 a little way in: how far in goes by how thick it is just there
    d = nd.distance_transform_edt(np.pad(m, 1))[1:-1, 1:-1]; t = np.ones(m.shape)
    for q in np.arange(1.5, R + 1, .5):   # the widest round that covers each point and still lies inside
        c = d >= q
        if not c.any(): break
        t = np.where(nd.distance_transform_edt(~c) < q, q, t)
    return np.clip(1 - (d - .5) / np.clip(np.maximum(t, d) - .5, 1, R), 0, 1)
def carve(n, tris, soft, look):
    f, b, t = read(n + '-front'), read(n + '-back'), read(n + '-top') if n + '-top' in P or n == 'abigail' else None; s = read(n + '-side') if isinstance(look, str) else None; H = 1.0; wide = f.shape[1] / f.shape[0]; deep = s.shape[1] / s.shape[0] if s is not None else look
    if s is not None and look == 'r': s = s[:, ::-1]   # now its front is to the left
    G = 120 / max(wide, deep, 1); nx, ny, nz = [max(8, int(round(v * G))) for v in (wide, H, deep)]; R = max(1.5, soft * G)
    F = fit(f[..., 3], nx, ny) & (fit(b[..., 3][:, ::-1], nx, ny) if n in ('sheep', 'goat', 'abigail', 'hen') else True); F = F[::-1, ::-1]   # [y, x], x to the right as you look along it from behind
    S = fit(s[..., 3], nz, ny)[::-1, ::-1] if s is not None else np.ones((ny, nz), bool); T = fit(t[..., 3], nx, nz)[::-1, ::-1] if t is not None and n not in FLAT else np.ones((nz, nx), bool)
    if T.shape == (nz, nx) and not T.all(): T = T[::-1]; T = nd.binary_dilation(T, iterations=2)
    T = T[::-1] if not T.all() else T
    e1, e2, e3 = edge(F, R), edge(S, R), (edge(T, R) if not T.all() else np.zeros((nz, nx))); V = np.zeros((ny, nz, nx), np.float32)
    inside = F[:, None, :] & S[:, :, None] & T[None]; V = 1.12 - (e1[:, None, :] ** 2 + e2[:, :, None] ** 2 + .6 * e3[None] ** 2); V = np.where(inside, np.maximum(V, -.6), -.6)
    if n in LEGS:   # the legs, whole, right up into the body: what stands over where the feet are
        top, at = LEGS[n]; k = int(at * ny); lf, ls = nd.binary_dilation(F[k], iterations=1), nd.binary_dilation(S[k], iterations=1); r = 3.2; g1, g2 = edge(F & lf[None], r), edge(S & ls[None], r)
        V2 = 1.0 - (g1[:, None, :] ** 2 + g2[:, :, None] ** 2); V2 = np.where((F & lf[None])[:, None, :] & (S & ls[None])[:, :, None], V2, -.6); V2[int(top * ny):] = -.6; V = np.maximum(V, V2)
    if n in MORE: Y_, Z_, X_ = np.meshgrid((np.arange(ny) + .5) / ny, (np.arange(nz) + .5) / nz * 2 - 1, (np.arange(nx) + .5) / nx * 2 - 1, indexing='ij'); V = np.where(MORE[n](X_, Y_, Z_), V, -.6)
    V = nd.gaussian_filter(np.pad(V, 3, constant_values=-.6), .9 if soft > .1 else .55); v, tr, _, _ = measure.marching_cubes(V, 0.0); v = (v - 3 + .5) / G   # y, z, x
    v = np.stack([v[:, 2] - wide / 2, v[:, 0], v[:, 1] - deep / 2], 1).astype(np.float32); tr = tr.astype(np.int32)
    l, lab = 0, None; from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components; e = np.vstack([tr[:, :2], tr[:, 1:]]); l, lab = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (len(v), len(v)))); c = np.bincount(lab); tr = tr[c[lab[tr[:, 0]]] > 60]
    v0, t0 = v, tr
    for agg in (3, 4, 5, 6, 7, 8):   # as gently as gets it down to its number
        v, tr = fast_simplification.simplify(v0, t0, target_count=tris, agg=agg)
        if len(tr) <= tris * 1.25: break
    p1, p2, p3 = v[tr[:, 0]], v[tr[:, 1]], v[tr[:, 2]]; N = np.cross(p2 - p1, p3 - p1); g = np.stack(np.gradient(V), -1); m = (p1 + p2 + p3) / 3; at = np.stack([m[:, 1] * G + 2.5, (m[:, 2] + deep / 2) * G + 2.5, (m[:, 0] + wide / 2) * G + 2.5]); out = -np.stack([nd.map_coordinates(g[..., k], at, order=1) for k in (2, 0, 1)], 1)
    d = (N * out).sum(1); most = np.sign(d.sum()); bad = d * most < 0; tr[bad] = tr[bad][:, ::-1]   # any that were turned over are turned back
    return v, tr, dict(f=f, b=b, s=s, t=t), wide, deep
def mesh(v, tr, wide, deep, views, box):
    a, b, c = v[tr[:, 0]], v[tr[:, 1]], v[tr[:, 2]]; N = np.cross(b - a, c - a); out = (N * ((a + b + c) / 3 - v.mean(0))).sum(); sign = 1 if out > 0 else -1; N *= sign; n = np.zeros_like(v)
    for k in range(3): np.add.at(n, tr[:, k], N)
    n /= np.linalg.norm(n, axis=1)[:, None] + 1e-9; F = N / (np.linalg.norm(N, axis=1)[:, None] + 1e-9); F = F * .5 + (n[tr[:, 0]] + n[tr[:, 1]] + n[tr[:, 2]]) / 6
    score = np.stack([F[:, 2], -F[:, 2], np.abs(F[:, 0]) * (1 if views['s'] is not None else 0), F[:, 1] * (box['w'] if views['t'] is not None else 0)], 1); way = score.argmax(1); keys = {}; V, NN, U, I = [], [], [], []
    for q, t in enumerate(tr):
        for k in (t if sign > 0 else t[::-1]):
            w = way[q]; side = int(w == 2 and F[q, 0] > 0); key = (k, w, side)
            if key not in keys:
                x, y, z = v[k]; u, h = {0: (.5 - x / wide, y), 1: (.5 + x / wide, y), 2: (.5 - z / deep, y), 3: (.5 - x / wide, .5 - z / deep)}[w]; X0, Y0, X1, Y1 = box['fbst'[w]]; u, h = np.clip([u, h], .012, .988); keys[key] = len(V); V.append(v[k]); NN.append(n[k]); U.append((X0 + (X1 - X0) * u, Y0 + (Y1 - Y0) * h))
            I.append(keys[key])
    return np.array(V, np.float32), np.array(NN, np.float32), np.array(U, np.float32), np.array(I, np.int32)
def pack(items, N):   # the pictures onto their sheet, row by row
    items = sorted(items, key=lambda q: -q[2].shape[0]); sheet = np.zeros((N, N, 3), np.uint8); x = y = 0; row = 0; at = {}
    for n, k, im in items:
        h, w = im.shape[:2]; p = 6
        if x + w + 2 * p > N: x = 0; y += row; row = 0
        assert y + h + 2 * p <= N, ('no room', n, k)
        sheet[y:y + h + 2 * p, x:x + w + 2 * p] = cv2.copyMakeBorder(im, p, p, p, p, cv2.BORDER_REPLICATE); at[n, k] = ((x + p) / N, 1 - (y + p + h) / N, (x + p + w) / N, 1 - (y + p) / N); x += w + 2 * p; row = max(row, h + 2 * p)
    print('sheet filled to', y + row, 'of', N); return sheet, at
if __name__ == '__main__':
    only = sys.argv[3:]; made = {}
    for n, (tris, soft, look, sh) in W.items():
        if only and n not in only: continue
        made[n] = carve(n, tris, soft, look); print(n, len(made[n][0]), 'points', len(made[n][1]), 'triangles, wide %.2f deep %.2f' % made[n][3:])
    at = {}
    for sh in SHEET:
        items = []
        for n, m in made.items():
            if W[n][3] != sh: continue
            for k, im in m[2].items():
                if im is None: continue
                z = min(1, WIDE[sh] * (1.15 if sh == 'a' else 1) / max(im.shape[:2])); o = bled(im); items.append((n, k, cv2.resize(o, None, fx=z, fy=z, interpolation=cv2.INTER_AREA)))
        if items: pic, a = pack(items, SHEET[sh]); at.update(a); cv2.imwrite(f'{OUT}/carved{sh}.jpg', pic, [cv2.IMWRITE_JPEG_QUALITY, 90])
    with open(f'{OUT}/carved.bytes', 'wb') as o:
        o.write(struct.pack('<i', len(made)))
        for n, (v, tr, views, wide, deep) in made.items():
            V, N_, U, I = mesh(v, tr, wide, deep, views, dict({k: at.get((n, k)) for k in 'fbst'}, w=TOPS.get(n, .92))); nm = n.encode(); o.write(struct.pack('<B', len(nm)) + nm + struct.pack('<Bffii', ord(W[n][3]), wide, deep, len(V), len(I))); o.write(V.tobytes() + N_.tobytes() + U.tobytes() + I.tobytes())
