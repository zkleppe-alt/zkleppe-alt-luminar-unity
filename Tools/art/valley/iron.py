# Ironhold's batches 1 and 2: what repeats (granite, the keep's stone, slate, the iron rock underfoot), the doors parted from their arches, what's cut out (irona.png, ironb.png, listed in things.json),
# and what's carved solid (carvedi.bytes, carvedc.jpg, carvedd.jpg), as bits.py and carve.py do for Hearthvale. Read by LuminarSceneBuilder.Ironhold.cs.
#   python3 Tools/art/valley/iron.py <folder of batches 1 and 2> Assets/Luminar/Art/Valley [cut|carve]
import sys, os, json, struct
import numpy as np, cv2
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import carve as C
V, ONLY = sys.argv[2], sys.argv[3:]; P = C.P; N, PAD = 2048, 8
raw = lambda n: cv2.imread(P[n], cv2.IMREAD_UNCHANGED)
def rgba(n):
    im = raw(n); im = im if im.shape[2] == 4 else cv2.cvtColor(im, cv2.COLOR_BGR2BGRA); a = im[..., 3]; ys, xs = np.where(a > 90); return im[ys.min():ys.max() + 1, xs.min():xs.max() + 1].copy()
def bled(im):
    a = im[..., 3]; o = im[..., :3].astype(np.float32); k = (a > 150).astype(np.float32); o *= k[..., None]
    for r in (3, 7, 15, 31, 63):
        b = cv2.blur(o, (r, r)); w = cv2.blur(k, (r, r)); m = (k == 0) & (w > 1e-4); o[m] = b[m] / w[m][:, None]; k[m] = 1
    return np.dstack([np.clip(o, 0, 255).astype(np.uint8), a])
def loops(mask, eps):
    h, w = mask.shape; big = cv2.copyMakeBorder(mask, 2, 2, 2, 2, cv2.BORDER_CONSTANT); c, _ = cv2.findContours(big, cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE); out = []
    for p in c:
        if cv2.contourArea(p) < w * h * .002: continue
        q = cv2.approxPolyDP(p, eps, True)[:, 0].astype(float) - 2
        if len(q) >= 3: out.append([round(float(v), 4) for x, y in q for v in (x / w, 1 - y / h)])
    return out
def opening(im, x0, x1, spring, top):   # the way through an arch: straight up to the spring of it, then round (shares of the picture)
    h, w = im.shape[:2]; X, Y = np.meshgrid((np.arange(w) + .5) / w, (np.arange(h) + .5) / h); mid, half = (x0 + x1) / 2, (x1 - x0) / 2
    return (np.abs(X - mid) < half) & ((Y > spring) | (((X - mid) / half) ** 2 + ((spring - Y) / (spring - top)) ** 2 < 1))
DOORS = {'ih-arch': ('ironhold-door-iron-strapped', .203, .804, .32, .156, 'ihdoor'), 'ih-chapel-arch': ('ironhold-chapel-door', .148, .845, .406, .169, 'ihchapeldoor'), 'ih-inn-arch': ('ironhold-anvil-rest-door', .247, .704, .5, .367, 'ihinndoor')}
def door(n):
    f, x0, x1, spring, top, leaf = DOORS[n]; im = rgba(f); h, w = im.shape[:2]; m = opening(im, x0, x1, spring, top); full = im[..., :3].copy(); sp = int(spring * h)
    for y in range(int(top * h), sp): out = ~m[y]; full[y][out] = full[min(h - 1, 2 * sp - y)][out]   # the leaf's corners behind the arch: more of the same boards
    l = full[int(top * h):int(.985 * h), int(x0 * w) + 1:int(x1 * w)]; cv2.imwrite(f'{V}/{leaf}.jpg', cv2.resize(l, (512, 960), interpolation=cv2.INTER_CUBIC), [cv2.IMWRITE_JPEG_QUALITY, 91]); im[..., 3] = np.where(m, 0, im[..., 3]); return im
def gate():   # the ring of the gate's arch and the wall about it, its way through open
    im = rgba('ironhold-keep-gate'); h, w = im.shape[:2]; m = opening(im, 150 / 554, 402 / 554, 348 / 640, 253 / 640); X, Y = np.meshgrid((np.arange(w) + .5) / w, (np.arange(h) + .5) / h); ring = np.where(Y > 348 / 640, np.abs(X - .4982) < .3135, ((X - .4982) / .3135) ** 2 + ((348 / 640 - Y) / .2563) ** 2 < 1); im[..., 3] = np.where(m | ~ring, 0, 255); im = im[int(.283 * h):, int(.184 * w):int(.816 * w)]; return im
def plate(): im = rgba('ironhold-keep-gate'); h, w = im.shape[:2]; c = im[int(43 / 640 * h):int(242 / 640 * h), int(70 / 554 * w):int(133 / 554 * w)].copy(); H, W = c.shape[:2]; cv2.fillPoly(m := np.zeros((H, W), np.uint8), [np.int32([[0, 0], [W, 0], [W, H * .84], [W / 2, H], [0, H * .84]])], 255); c[..., 3] = m; return c
def wheel():   # the wheel off its piers: the clean quarter at its top, four times round
    im = rgba('ironhold-smelter-waterwheel-front'); h, w = im.shape[:2]; cx, cy, r = w * .5, h * .4775, int(h * .4775); X, Y = np.meshgrid(np.arange(2 * r) - r + .5, np.arange(2 * r) - r + .5); out = np.zeros((2 * r, 2 * r, 4), np.uint8); src = cv2.warpAffine(im, np.float32([[1, 0, r - cx], [0, 1, r - cy]]), (2 * r, 2 * r))
    for k in range(4): q = np.rot90(src, k); a = np.rot90(np.abs(X) <= -Y, k); out[a] = q[a]
    d = np.hypot(X, Y); hub = d < r * .24; out[hub] = src[hub]; out[..., 3] = np.where(d < r * 1.02, out[..., 3], 0); return out
S = {n: (lambda n=n: door(n), 660) for n in DOORS}; S.update({'ih-gate-arch': (gate, 560), 'ih-plate': (plate, 210), 'ih-wheel': (wheel, 620)})
S.update({k: (lambda f=f: rgba(f), z) for k, (f, z) in {'ih-inn-sign': ('ironhold-anvil-rest-sign', 620), 'ih-banner': ('ironhold-banner', 560), 'ih-bell': ('ironhold-chapel-bell', 618), 'ih-window-blue': ('ironhold-chapel-window-blue', 640), 'ih-window': ('ironhold-window-small', 520),
     'ih-chimney': ('ironhold-chimney-glow', 640), 'ih-cross-iron': ('ironhold-grave-cross-iron', 440), 'ih-cross-stone': ('ironhold-grave-cross-stone', 440), 'ih-headstone': ('ironhold-grave-headstone', 440), 'ih-railing': ('ironhold-grave-railing', 440), 'ih-chains': ('ironhold-hanging-chains', 560),
     'ih-trough-front': ('ironhold-quench-trough-front', 520), 'ih-trough-side': ('ironhold-quench-trough-side', 344), 'ih-trough-top': ('ironhold-quench-trough-top', 420), 'ih-battlement': ('ironhold-battlement', 420)}.items()})
def tiles():
    for f, t, z in (('ironhold-granite-wall', 'ihgranite', 1024), ('ironhold-keep-wall', 'ihkeep', 1024), ('ironhold-slate-roof', 'ihslate', 1024)):
        im = raw(f)[..., :3]; im = np.clip(im.astype(np.float32) * {'ihgranite': 1.5, 'ihkeep': 1.38, 'ihslate': 1.08}[t], 0, 255).astype(np.uint8); cv2.imwrite(f'{V}/{t}.jpg', cv2.resize(im, (z, z), interpolation=cv2.INTER_AREA), [cv2.IMWRITE_JPEG_QUALITY, 90])   # (a little lighter: painted dark, they'd be black in the shade)
        if t == 'ihslate':   # the chapel's, rusted, as he painted it in his picture of the whole chapel
            g = cv2.cvtColor(im, cv2.COLOR_BGR2GRAY).astype(np.float32)[..., None] / 255; n = cv2.GaussianBlur(np.random.default_rng(4).random((16, 16)).astype(np.float32), (0, 0), .8); n = cv2.resize(np.pad(n, 1, mode='wrap'), (1152, 1152), interpolation=cv2.INTER_CUBIC)[64:1088, 64:1088, None]; r = g * (np.array([58, 92, 168]) * n * 1.25 + np.array([84, 92, 116]) * (1.1 - n)) * 1.55; cv2.imwrite(f'{V}/ihslatered.jpg', np.clip(r, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 90])
    cv2.imwrite(os.path.join(V, '..', 'Ground', 'iron_rock.jpg'), cv2.resize(raw('iron_rock')[..., :3], (1024, 1024), interpolation=cv2.INTER_AREA), [cv2.IMWRITE_JPEG_QUALITY, 90])
def cut():
    tiles(); pics = {}
    for n, (f, long) in S.items(): im = f(); z = min(1.0, long / max(im.shape[:2])); pics[n] = cv2.resize(bled(im), None, fx=z, fy=z, interpolation=cv2.INTER_AREA)
    new, sheets = [], []
    def fresh(): sheets.append(np.zeros((N, N, 4), np.uint8)); return 0, 0, 0
    x, y, row = fresh()
    for n in sorted(pics, key=lambda n: -pics[n].shape[0]):
        im = pics[n]; h, w = im.shape[:2]
        if x + w + 2 * PAD > N: x = 0; y += row; row = 0
        if y + h + 2 * PAD > N: x, y, row = fresh()
        sheets[-1][y:y + h + 2 * PAD, x:x + w + 2 * PAD] = bled(cv2.copyMakeBorder(im, PAD, PAD, PAD, PAD, cv2.BORDER_CONSTANT)); X, Y = x + PAD, y + PAD; x += w + 2 * PAD; row = max(row, h + 2 * PAD)
        a = cv2.morphologyEx((im[..., 3] > 115).astype(np.uint8) * 255, cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8)); rows = []
        for i in range(41): r = np.where(a[min(h - 1, int((1 - i / 40) * (h - 1)))] > 0)[0]; rows += [round(float(r.min() / w), 4), round(float((r.max() + 1) / w), 4)] if len(r) else [.5, .5]
        new.append(dict(name=n, sheet='iron' + 'abc'[len(sheets) - 1], u0=round(X / N, 5), v0=round(1 - (Y + h) / N, 5), u1=round((X + w) / N, 5), v1=round(1 - Y / N, 5), aspect=round(w / h, 4), loops=[dict(p=q) for q in loops(a, 1.6)], rows=rows, ry=[], rr=[], axis=.5, more=[]))
    for k, s in enumerate(sheets): cv2.imwrite(f'{V}/iron{"abc"[k]}.png', s)
    book = json.load(open(V + '/things.json')); names = {t['name'] for t in new}; book['things'] = [t for t in book['things'] if t['name'] not in names] + new; json.dump(book, open(V + '/things.json', 'w'), separators=(',', ':')); print(len(new), 'things on', len(sheets), 'sheets')
# name: which picture is its front, its back, its side, its top; triangles; how round; which way its side looks; sheet
def anvil_side(im): h, w = im.shape[:2]; im = im.copy(); im[:int(.40 * h), int(.525 * w):, 3] = 0; ys, xs = np.where(im[..., 3] > 90); return im[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
HEWN = {'ih-anvil': ('great-anvil', 'fbst', 1800, .02, 'l', 'c'), 'ih-hearth': ('forge-hearth', 'fbst', 2600, .05, 'r', 'c'), 'ih-bellows': ('forge-bellows', 'fbst', 2600, .03, 'r', 'c'), 'ih-cart': ('ore-cart', 'bbst', 2200, .02, 'r', 'c'), 'ih-slag': ('slag-heap', 'fbst', 1500, .25, 'l', 'c'),
        'ih-headframe': ('mine-headframe', 'fbst', 2600, .012, 'l', 'd'), 'ih-weapon-rack': ('weapon-rack', 'fbst', 2600, .012, 'r', 'd'), 'ih-tool-rack': ('tool-rack', 'fbst', 2600, .012, 'r', 'd'), 'ih-high-table': ('keep-high-table', 'fbst', 1400, .015, .56, 'd')}
def hew():
    side = {'f': 'front', 'b': 'back', 's': 'side', 't': 'top'}; own = C.read; made = {}; C.FLAT.update(k for k in HEWN if k not in ('ih-hearth', 'ih-high-table', 'ih-slag'))
    def read(n):
        k, v = n.rsplit('-', 1); f, ways = HEWN[k][:2]; im = own('ironhold-' + f + '-' + side[ways['front back side top'.split().index(v)]])
        if n == 'ih-anvil-side': im = anvil_side(im)
        if n == 'ih-cart-top': im = np.ascontiguousarray(np.rot90(im, -1))
        return im
    C.read = read
    for k in HEWN: C.P.update({f'{k}-{v}': '' for v in side.values()})
    for n, (f, ways, tris, soft, look, sh) in HEWN.items(): made[n] = C.carve(n, tris, soft, look); print(n, len(made[n][1]), 'triangles, wide %.2f deep %.2f' % made[n][3:])
    at = {}
    for sh in 'cd':
        items = []
        for n, m in made.items():
            if HEWN[n][5] == sh:
                for k, im in m[2].items():
                    if im is not None: z = min(1, 392 / max(im.shape[:2])); items.append((n, k, cv2.resize(C.bled(im), None, fx=z, fy=z, interpolation=cv2.INTER_AREA)))
        pic, a = C.pack(items, 2048); at.update(a); cv2.imwrite(f'{V}/carved{sh}.jpg', pic, [cv2.IMWRITE_JPEG_QUALITY, 90])
    with open(f'{V}/carvedi.bytes', 'wb') as o:
        o.write(struct.pack('<i', len(made)))
        for n, (v, tr, views, wide, deep) in made.items():
            X, N_, U, I = C.mesh(v, tr, wide, deep, views, dict({k: at.get((n, k)) for k in 'fbst'}, w=.92)); nm = n.encode(); o.write(struct.pack('<B', len(nm)) + nm + struct.pack('<Bffii', ord(HEWN[n][5]), wide, deep, len(X), len(I))); o.write(X.tobytes() + N_.tobytes() + U.tobytes() + I.tobytes())
if __name__ == '__main__':
    if not ONLY or 'cut' in ONLY: cut()
    if not ONLY or 'carve' in ONLY: hew()
