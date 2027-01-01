# What dresses the Anvil Rest, lifted out of the artist's picture of its common room, on one sheet, Art/Valley/anvilr.png: the great hearth with the anvil shield hung on it, the long rug, the flag for the tables,
# the stair's runner, pots of ivy and flowers and a row of mugs. Listed in things.json; put up by LuminarSceneBuilder.AnvilRest.cs. (The same tools as ironrooms.py.)
#   python3 Tools/art/valley/anvilrest.py <the picture> Assets/Luminar/Art/Valley
import sys, os, json, glob
import numpy as np, cv2
V = sys.argv[2] + '/'; cv2.setRNGSeed(3); N, PAD = 2048, 10; room = cv2.imread(sys.argv[1])
def trim(im): ys, xs = np.where(im[..., 3] > 90); return im[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
def lift(im, box, sure=(), not_=(), big=2.0, rounds=7):   # what stands in the box, off its background
    x0, y0, x1, y1 = box; p = 14; X0, Y0 = max(0, x0 - p), max(0, y0 - p); c = im[Y0:y1 + p, X0:x1 + p].copy(); m = np.full(c.shape[:2], cv2.GC_BGD, np.uint8); m[y0 - Y0:y1 - Y0, x0 - X0:x1 - X0] = cv2.GC_PR_FGD
    for s in sure: m[s[1] - Y0:s[3] - Y0, s[0] - X0:s[2] - X0] = cv2.GC_FGD
    for s in not_: m[s[1] - Y0:s[3] - Y0, s[0] - X0:s[2] - X0] = cv2.GC_BGD
    cv2.grabCut(c, m, None, np.zeros((1, 65)), np.zeros((1, 65)), rounds, cv2.GC_INIT_WITH_MASK); a = np.where((m == 1) | (m == 3), 255, 0).astype(np.uint8); l, lab, st, _ = cv2.connectedComponentsWithStats(a); keep = 1 + np.argmax(st[1:, 4]); a = np.where((lab == keep) | np.isin(lab, [i for i in range(1, l) if st[i, 4] > st[keep, 4] * .08]), 255, 0).astype(np.uint8)
    c = cv2.resize(c, None, fx=big, fy=big, interpolation=cv2.INTER_LANCZOS4); a = cv2.resize(cv2.GaussianBlur(a, (0, 0), .8), (c.shape[1], c.shape[0]), interpolation=cv2.INTER_CUBIC); return trim(np.dstack([c, a]))
def shape(im, *polys, big=2.5):   # cut along its own straight edges
    P = np.vstack(polys).astype(int); x0, y0, x1, y1 = P[:, 0].min(), P[:, 1].min(), P[:, 0].max(), P[:, 1].max(); c = cv2.resize(im[y0:y1, x0:x1], None, fx=big, fy=big, interpolation=cv2.INTER_LANCZOS4); a = np.zeros(c.shape[:2], np.uint8)
    for p in polys: cv2.fillPoly(a, [((np.float32(p) - (x0, y0)) * big).astype(np.int32)], 255, cv2.LINE_AA)
    return trim(np.dstack([c, a]))
def flat(im, pts, w, h): q = cv2.warpPerspective(im, cv2.getPerspectiveTransform(np.float32(pts), np.float32([[0, 0], [w, 0], [w, h], [0, h]])), (w, h), flags=cv2.INTER_LANCZOS4); return np.dstack([q, np.full((h, w), 255, np.uint8)])
out = {
 'ar-hearth': shape(room, [(630, 185), (818, 185), (843, 408), (601, 408)], [(557, 407), (897, 407), (897, 441), (557, 441)], [(567, 440), (877, 440), (877, 627), (567, 627)], big=3),
 'ar-rug': flat(room, [(612, 663), (838, 663), (1019, 1050), (431, 1050)], 560, 1250), 'ar-tread': flat(room, [(508, 885), (941, 885), (962, 930), (487, 930)], 420, 130),
 'ar-flag': shape(room, [(10, 751), (187, 749), (187, 868), (93, 946), (10, 868)]),
 'ar-ivy-left': lift(room, (530, 330, 598, 480), sure=[(566, 380, 590, 402), (545, 345, 590, 365)], not_=[(530, 330, 540, 345), (574, 412, 598, 480)]), 'ar-ivy-right': lift(room, (850, 330, 918, 480), sure=[(860, 380, 884, 402), (858, 345, 900, 365)], not_=[(850, 412, 880, 480)]),
 'ar-posy': lift(room, (1214, 496, 1298, 600), sure=[(1238, 560, 1272, 592), (1230, 515, 1282, 545)], not_=[(1214, 558, 1233, 600), (1277, 558, 1298, 600)]), 'ar-mugs': lift(room, (1280, 402, 1386, 466), sure=[(1288, 438, 1298, 455), (1310, 430, 1322, 450), (1334, 428, 1344, 448), (1360, 424, 1374, 445)])}
LONG = {'ar-hearth': 1300, 'ar-rug': 1250, 'ar-tread': 420, 'ar-flag': 520, 'ar-ivy-left': 400, 'ar-ivy-right': 400}
def bled(im):
    a = im[..., 3]; o = im[..., :3].astype(np.float32); k = (a > 200).astype(np.float32); o *= k[..., None]
    for r in (3, 7, 15, 31, 63): b = cv2.blur(o, (r, r)); w = cv2.blur(k, (r, r)); m = (k == 0) & (w > 1e-4); o[m] = b[m] / w[m][:, None]; k[m] = 1
    return np.dstack([np.clip(o, 0, 255).astype(np.uint8), a])
def loops(mask):
    h, w = mask.shape; c, _ = cv2.findContours(cv2.copyMakeBorder(mask, 2, 2, 2, 2, cv2.BORDER_CONSTANT), cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE); o = []
    for p in c:
        if cv2.contourArea(p) < w * h * .006: continue
        q = cv2.approxPolyDP(p, 2.0, True)[:, 0].astype(float) - 2
        if len(q) >= 3: o.append(dict(p=[round(float(v), 4) for a, b in q for v in (a / w, 1 - b / h)]))
    return o
ims = {}
for n, im in out.items(): z = min(1.6, LONG.get(n, 320) / max(im.shape[:2])); ims[n] = cv2.resize(im, None, fx=z, fy=z, interpolation=cv2.INTER_AREA if z < 1 else cv2.INTER_CUBIC)
sheet = np.zeros((N, N, 4), np.uint8); x = y = row = 0; new = []
for n in sorted(ims, key=lambda n: -ims[n].shape[0]):
    im = bled(ims[n]); h, w = im.shape[:2]
    if x + w + 2 * PAD > N: x = 0; y += row; row = 0
    assert y + h + 2 * PAD <= N, n
    sheet[y:y + h + 2 * PAD, x:x + w + 2 * PAD] = bled(cv2.copyMakeBorder(im, PAD, PAD, PAD, PAD, cv2.BORDER_CONSTANT)); X, Y = x + PAD, y + PAD; x += w + 2 * PAD; row = max(row, h + 2 * PAD)
    new.append(dict(name=n, sheet='anvilr', u0=round(X / N, 5), v0=round(1 - (Y + h) / N, 5), u1=round((X + w) / N, 5), v1=round(1 - Y / N, 5), aspect=round(w / h, 4), loops=loops((im[..., 3] > 115).astype(np.uint8) * 255), rows=[.0, 1.0] * 41, ry=[], rr=[], axis=.5, more=[]))
print('filled to', y + row); cv2.imwrite(V + 'anvilr.png', sheet); book = json.load(open(V + 'things.json')); book['things'] = [t for t in book['things'] if t['sheet'] != 'anvilr'] + new; json.dump(book, open(V + 'things.json', 'w'), separators=(',', ':'))
