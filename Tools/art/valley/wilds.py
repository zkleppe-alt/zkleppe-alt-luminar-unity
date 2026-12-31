# Batch 11, the artist's water and ground: his four grounds (Art/Ground), what grows and lies about on one sheet (Art/Valley/wilds.png, listed in things.json) and the strips that repeat along
# a length: a lane, its grass edge, the river's bank, the foam along it.
#   python3 Tools/art/valley/wilds.py <folder of batch 11> Assets/Luminar/Art
import sys, json
import numpy as np, cv2
Q, OUT = sys.argv[1] + '/', sys.argv[2]; V = OUT + '/Valley/'
def bled(im):   # the colour carried out past the edge, so the smaller pictures far off have no dark rim
    a = im[..., 3]; o = im[..., :3].astype(np.float32); k = (a > 128).astype(np.float32); o *= k[..., None]
    for r in (3, 7, 15, 31, 63):
        b = cv2.blur(o, (r, r)); w = cv2.blur(k, (r, r)); m = (k == 0) & (w > 1e-4); o[m] = b[m] / w[m][:, None]; k[m] = 1
    return np.dstack([np.clip(o, 0, 255).astype(np.uint8), a])
for n in ('meadow', 'forest_floor', 'road_dirt', 'water'): cv2.imwrite(f'{OUT}/Ground/{n}.jpg', cv2.imread(Q + n + '.png'), [cv2.IMWRITE_JPEG_QUALITY, 92])
# ---- the sheet
N, PAD = 1024, 12; names = {'cattails': 'reeds', 'grass-tuft-2': 'grass-tuft-2', 'flower-patch': 'flower-patch', 'lily-pad': 'lily-pad', 'grass-tuft-1': 'grass-tuft-1', 'river-stone-3': 'river-stone-3', 'river-stone-1': 'river-stone-1', 'river-stone-2': 'river-stone-2'}
sheet = np.zeros((N, N, 4), np.uint8); x = y = PAD; row = 0; new = []
for n, f in names.items():
    im = cv2.imread(Q + f + '.png', cv2.IMREAD_UNCHANGED); ys, xs = np.where(im[..., 3] > 60); im = im[ys.min():ys.max() + 1, xs.min():xs.max() + 1]; h, w = im.shape[:2]
    if x + w + PAD > N: x = PAD; y += row + 2 * PAD; row = 0
    assert y + h + PAD <= N, n
    sheet[y:y + h, x:x + w] = im; new.append(dict(name=n, sheet='wilds', u0=round(x / N, 5), v0=round(1 - (y + h) / N, 5), u1=round((x + w) / N, 5), v1=round(1 - y / N, 5), aspect=round(w / h, 4), loops=[], rows=[], ry=[], rr=[], axis=0.5, more=[])); x += w + 2 * PAD; row = max(row, h)
cv2.imwrite(V + 'wilds.png', bled(sheet)); book = json.load(open(V + 'things.json')); book['things'] = [t for t in book['things'] if t['sheet'] != 'wilds'] + new; json.dump(book, open(V + 'things.json', 'w'))
# ---- the strips: only the rows with something on them, 2048 along
def rough(w, h, cells, seed):   # soft patches that meet round the ends
    r = np.random.default_rng(seed).random((max(2, h * cells // w), cells)).astype(np.float32); r = np.hstack([r, r, r]); return cv2.resize(r, (w * 3, h), interpolation=cv2.INTER_CUBIC)[:, w:2 * w]
def strip(f, a, b, high): im = bled(cv2.imread(Q + f + '.png', cv2.IMREAD_UNCHANGED))[a:b]; return cv2.resize(im, (2048, high), interpolation=cv2.INTER_AREA)
def rowsof(f): a = cv2.imread(Q + f + '.png', cv2.IMREAD_UNCHANGED)[..., 3]; r = np.where((a > 40).any(1))[0]; return r[0], r[-1] + 1
a, b = rowsof('river-bank'); print('bank', a, b); cv2.imwrite(V + 'riverbank.png', strip('river-bank', a - 6, b + 6, 256))
a, b = rowsof('foam-edge'); print('foam', a, b); cv2.imwrite(V + 'foamedge.png', strip('foam-edge', a - 8, b + 8, 128))
a, b = rowsof('path-edge'); print('path', a, b); e = strip('path-edge', 0, b + 6, 256); t = np.linspace(0, 1, 256)[:, None]   # (its upper side is a straight cut: worn away in tufts, so that it goes over into the meadow)
e[..., 3] = (e[..., 3] * np.clip((t * 2.4 - rough(2048, 256, 90, 3) * 0.75) * 5, 0, 1)).astype(np.uint8); cv2.imwrite(V + 'pathedge.png', e)
d = cv2.imread(Q + 'road_dirt.png')[:640]; t = np.abs(np.linspace(-1, 1, 640))[:, None]; al = np.clip((1.12 - t - rough(1024, 640, 26, 5) * 0.28) * 6, 0, 1); cv2.imwrite(V + 'lane.png', np.dstack([d, (al * 255).astype(np.uint8)]))
