# What dresses Ironhold's rooms, lifted out of the artist's three pictures of them (batch 6), on one sheet, Art/Valley/ironr.png: the hall's rug, banner and shield, the forge's banner, great iron anvil,
# tool block, the house's rug, runner, pan, rope and coat; and the lamp's glass from batch 5, to shine. Listed in things.json; put up by LuminarSceneBuilder.IronRooms.cs.
#   python3 Tools/art/valley/ironrooms.py <folder of room pictures> <folder of batch 5> Assets/Luminar/Art/Valley
import sys, os, json, glob
import numpy as np, cv2
Q, B, V = sys.argv[1] + '/', sys.argv[2], sys.argv[3] + '/'; cv2.setRNGSeed(3); N, PAD = 2048, 10
pic = lambda n: cv2.imread(f'{Q}ironhold-{n}-room.jpg'); hall, forge, house = pic('hall'), pic('forge'), pic('house')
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
glass = cv2.imread(next(f for f in glob.glob(B + '/**/ironhold-miners-lamp-front.png', recursive=True) if '__MACOSX' not in f)); h, w = glass.shape[:2]
def tunnel():   # the drift running away into the dark, his hanging lamp painted out of it
    im = cv2.imread(next(f for f in glob.glob(B + '/**/ironhold-mine-entrance-front.png', recursive=True) if '__MACOSX' not in f), cv2.IMREAD_UNCHANGED); ys, xs = np.where(im[..., 3] > 90); im = im[ys.min():ys.max() + 1, xs.min():xs.max() + 1, :3]; h, w = im.shape[:2]; X, Y = np.meshgrid((np.arange(w) + .5) / w, 1 - (np.arange(h) + .5) / h)
    m = ((np.abs(X - .5) < .062) & (Y > .435) & (Y < .72)).astype(np.uint8) * 255; im = cv2.inpaint(im, m, 5, cv2.INPAINT_TELEA); c = im[int(.36 * h):int(.985 * h), int(.322 * w):int(.672 * w)]; return np.dstack([c, np.full(c.shape[:2], 255, np.uint8)])
out = {
 'ih-tunnel': tunnel(),
 'ih-rug': flat(hall, [(609, 711), (835, 711), (985, 1049), (463, 1049)], 440, 860), 'ih-rug-house': flat(house, [(549, 688), (906, 688), (980, 823), (474, 823)], 640, 420), 'ih-runner': flat(house, [(1223, 742), (1353, 727), (1354, 824), (1221, 829)], 300, 280),
 'ih-banner-anvil': shape(hall, [(652, 99), (794, 99), (794, 110), (652, 110)], [(664, 104), (785, 104), (784, 263), (724, 306), (664, 263)]), 'ih-table-flag': shape(hall, [(205, 756), (353, 751), (352, 838), (278, 898), (207, 842)]), 'ih-shield-iron': shape(hall, [(679, 344), (700, 339), (723, 331), (746, 339), (767, 344), (766, 386), (757, 417), (723, 444), (689, 417), (680, 386)]),
 'ih-banner-hammer': shape(forge, [(262, 176), (370, 176), (370, 188), (262, 188)], [(271, 180), (360, 180), (360, 333), (315, 370), (271, 331)]), 'ih-great-anvil-sign': shape(forge, [(516, 164), (631, 164), (631, 153), (817, 153), (817, 164), (934, 164), (886, 218), (826, 247), (817, 250), (631, 250), (622, 247), (566, 218)]),
 'ih-tool-block': lift(forge, (1146, 812, 1306, 1010), sure=[(1165, 880, 1290, 980)]),  'ih-hammer-block': lift(forge, (836, 680, 908, 830), sure=[(848, 735, 895, 815)]),
 'ih-pan': lift(house, (564, 463, 618, 571), sure=[(575, 520, 607, 560)]), 'ih-rope': lift(house, (1199, 398, 1249, 540), sure=[(1206, 430, 1212, 500), (1236, 430, 1242, 500)]), 'ih-coat': lift(house, (1252, 334, 1319, 576), sure=[(1272, 420, 1305, 550)]),
 'ih-lamp-glass': np.dstack([glass[int(.45 * h):int(.72 * h), int(.17 * w):int(.83 * w), :3], np.full((int(.72 * h) - int(.45 * h), int(.83 * w) - int(.17 * w)), 255, np.uint8)])}
LONG = {'ih-rug': 860, 'ih-rug-house': 640, 'ih-banner-anvil': 520, 'ih-banner-hammer': 480, 'ih-great-anvil-sign': 900, 'ih-tool-block': 380, 'ih-coat': 420, 'ih-lamp-glass': 180, 'ih-tunnel': 520}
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
    new.append(dict(name=n, sheet='ironr', u0=round(X / N, 5), v0=round(1 - (Y + h) / N, 5), u1=round((X + w) / N, 5), v1=round(1 - Y / N, 5), aspect=round(w / h, 4), loops=loops((im[..., 3] > 115).astype(np.uint8) * 255), rows=[.0, 1.0] * 41, ry=[], rr=[], axis=.5, more=[]))
print('filled to', y + row); cv2.imwrite(V + 'ironr.png', sheet); book = json.load(open(V + 'things.json')); book['things'] = [t for t in book['things'] if t['sheet'] != 'ironr'] + new; json.dump(book, open(V + 'things.json', 'w'), separators=(',', ':'))
# the houses' walls within: his grey stone, a little warmer and lighter than outside
g = cv2.imread(V + 'ihgranite.jpg').astype(np.float32); m = g.mean(2, keepdims=True); cv2.imwrite(V + 'ihwithin.jpg', np.clip((m + (g - m) * .55) * np.float32([1.06, 1.12, 1.17]) * .98 + 8, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 90])
c = cv2.imread(V + 'cryptiron.jpg').astype(np.float32); cv2.imwrite(V + 'ihsteel.jpg', np.clip(c * 2.3 + 22, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 90])   # bars of new iron
