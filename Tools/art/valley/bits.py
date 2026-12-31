# Batch 12's flat things (what's cut out or turned, not carved) on one sheet, Art/Valley/bits.png, traced round as things.py does it and listed in things.json. A name already there is taken over.
#   python3 Tools/art/valley/bits.py <folder of batch 12> Assets/Luminar/Art/Valley
import sys, os, json
import numpy as np, cv2
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import carve
from carve import read, P
V = sys.argv[2]; N, PAD = 2048, 10
S = {'antlers': ('antlers-front', 600), 'farm-gate': ('farm-gate-front', 560), 'porch-spear': ('porch-spear', 700), 'guard-spear': ('guard-spear-front', 580), 'saw-disc': ('saw-blade-front', 480), 'hearth-fire': ('hearth-fire', 620),
     'wash-sheet': ('washing-sheet', 330), 'wash-shirt': ('washing-shirt', 330), 'wash-dress': ('washing-dress', 330), 'wash-trousers': ('washing-trousers', 330), 'wash-tunic': ('washing-tunic', 300), 'washing-post': ('washing-post', 390), 'laundry-basket': ('laundry-basket', 360),
     'shelf-jars': ('shelf-jars-front', 560), 'cider-jug': ('cider-jug-front', 300), 'milk-jug': ('milk-jug-front', 300), 'clay-cup': ('clay-cup-front', 210), 'well-dipper': ('well-dipper-front', 460), 'pennants': ('bunting-strip', 1400)}
ROUND = {'cider-jug': (0, .80), 'milk-jug': (.0, .84), 'clay-cup': (0, 1), 'laundry-basket': (.06, .94)}
def bled(im):
    a = im[..., 3]; o = im[..., :3].astype(np.float32); k = (a > 150).astype(np.float32); o *= k[..., None]
    for r in (3, 7, 15, 31, 63):
        b = cv2.blur(o, (r, r)); w = cv2.blur(k, (r, r)); m = (k == 0) & (w > 1e-4); o[m] = b[m] / w[m][:, None]; k[m] = 1
    return np.dstack([np.clip(o, 0, 255).astype(np.uint8), a])
def loops(mask, eps):
    h, w = mask.shape; big = cv2.copyMakeBorder(mask, 2, 2, 2, 2, cv2.BORDER_CONSTANT); c, _ = cv2.findContours(big, cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE); out = []
    for p in c:
        if cv2.contourArea(p) < w * h * .003: continue
        q = cv2.approxPolyDP(p, eps, True)[:, 0].astype(float) - 2
        if len(q) >= 3: out.append([round(float(v), 4) for x, y in q for v in (x / w, 1 - y / h)])
    return out
pics = {}
for n, (f, long) in S.items():
    im = read(f); z = min(1.0, long / max(im.shape[:2])); pics[n] = cv2.resize(bled(im), None, fx=z, fy=z, interpolation=cv2.INTER_AREA)
sheet = np.zeros((N, N, 4), np.uint8); x = y = row = 0; new = []
for n in sorted(pics, key=lambda n: -pics[n].shape[0]):
    im = pics[n]; h, w = im.shape[:2]
    if x + w + 2 * PAD > N: x = 0; y += row; row = 0
    assert y + h + 2 * PAD <= N, n
    sheet[y:y + h + 2 * PAD, x:x + w + 2 * PAD] = bled(cv2.copyMakeBorder(im, PAD, PAD, PAD, PAD, cv2.BORDER_CONSTANT)); X, Y = x + PAD, y + PAD; x += w + 2 * PAD; row = max(row, h + 2 * PAD)
    a = cv2.morphologyEx((im[..., 3] > 115).astype(np.uint8) * 255, cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8)); t = dict(name=n, sheet='bits', u0=round(X / N, 5), v0=round(1 - (Y + h) / N, 5), u1=round((X + w) / N, 5), v1=round(1 - Y / N, 5), aspect=round(w / h, 4), loops=[dict(p=l) for l in loops(a, 2.0)]); rows = []
    for i in range(41): r = np.where(a[min(h - 1, int((1 - i / 40) * (h - 1)))] > 0)[0]; rows += [round(float(r.min() / w), 4), round(float((r.max() + 1) / w), 4)] if len(r) else [.5, .5]
    t.update(rows=rows, ry=[], rr=[], axis=.5, more=[])
    if n in ROUND:
        l, r = ROUND[n]; b = a.copy(); b[:, :int(l * w)] = 0; b[:, int(np.ceil(r * w)):] = 0; ex = [((q.min(), q.max() + 1) if len(q) else None) for q in (np.where(v > 0)[0] for v in b)]; wide = max((e for e in ex if e), key=lambda e: e[1] - e[0]); ax = (wide[0] + wide[1]) / 2
        prof = cv2.GaussianBlur(np.array([max(0, min(e[1] - ax, ax - e[0])) if e else 0 for e in ex], np.float32)[None], (0, 0), 1.2)[0]; s9 = cv2.approxPolyDP(np.stack([np.arange(h), prof], 1).astype(np.float32).reshape(-1, 1, 2), max(1.2, h * .006), False)[:, 0]
        t['ry'] = [round(float(1 - q[0] / (h - 1)), 4) for q in s9[::-1]]; t['rr'] = [round(float(q[1] / w), 4) for q in s9[::-1]]; t['axis'] = round(float(ax / w), 4); m = a.copy()
        for i in range(h): m[i, int(max(0, ax - prof[i] - 2)):int(min(w, ax + prof[i] + 2))] = 0
        t['more'] = [dict(p=q) for q in loops(cv2.morphologyEx(m, cv2.MORPH_OPEN, np.ones((5, 5), np.uint8)), 2.0)] if (l, r) != (0, 1) else []
    new.append(t); print(n, (w, h), len(t['loops']), 'loops')
print('filled to', y + row); cv2.imwrite(V + '/bits.png', sheet); book = json.load(open(V + '/things.json')); names = {t['name'] for t in new}; book['things'] = [t for t in book['things'] if t['name'] not in names] + new; json.dump(book, open(V + '/things.json', 'w'))
# the pennants one by one: where each lies along the string
im = pics['pennants'][..., 3] > 115; low = im[int(im.shape[0] * .55)]; edge = np.flatnonzero(np.diff(np.r_[0, low.astype(int), 0])); print('pennants', [(round((a + b) / 2 / im.shape[1], 3), round((b - a) / im.shape[1], 3)) for a, b in zip(edge[::2], edge[1::2])])
