"""The valley's paint, cut from the artist's pictures (the test cottage and oak; Hearthvale step 1) for Web/valley: squares that repeat, flat fronts, and leaves and
flowers with nothing behind them.    python3 cut.py <cottage-oak folder> <Hearthvale-step1 folder> <batches folder: batch 1 parts, 2 furniture, 3 cloth> <out folder>"""
import cv2, sys, os, glob, numpy as np
A, S, Q, O = sys.argv[1:5]; os.makedirs(O, exist_ok=True); F = 2048 / 1500
rd = lambda p: cv2.imread(p, cv2.IMREAD_UNCHANGED); g = lambda n: glob.glob(f'{S}/**/{n}.png', recursive=True)[0]
LOG, MIL, RUTH, SQ = rd(g('millers-house-outside-log')), rd(g('millers-main-room-log'))[..., :3], rd(g('ruths-main-room'))[..., :3], rd(g('square-market-day'))[..., :3]
def flat(im, q, w, h, f=F): return cv2.warpPerspective(im, cv2.getPerspectiveTransform((np.array(q) * f).astype(np.float32), np.array([(0, 0), (w, 0), (w, h), (0, h)], np.float32)), (w, h), flags=cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
def jpg(n, im, q=88): cv2.imwrite(f'{O}/{n}.jpg', im[..., :3], [cv2.IMWRITE_JPEG_QUALITY, q])
def png(n, im, size=None):   # colour carried out past the edge, so no rim shows
    a = im[..., 3]; c = im[..., :3].astype(np.float32); m = (a > 200).astype(np.float32); k = c * m[..., None]; w = m.copy(); out = c.copy(); need = m < .5
    for s in (3, 9, 31, 101): b, v = cv2.blur(k, (s, s)), cv2.blur(w, (s, s)); ok = need & (v > 1e-4); out[ok] = (b / np.maximum(v, 1e-6)[..., None])[ok]; need &= ~ok
    o = np.dstack([out.clip(0, 255).astype(np.uint8), a]);
    if size: q = size / max(o.shape[:2]); o = cv2.resize(o, None, fx=q, fy=q, interpolation=cv2.INTER_AREA)
    cv2.imwrite(f'{O}/{n}.png', o, [cv2.IMWRITE_PNG_COMPRESSION, 9]); return o
def tile(im, e=.12, ax=(0, 1)):   # its far edge faded into its near one
    for x in ax:
        im = np.moveaxis(im, x, 0).astype(np.float32); n = len(im); k = int(n * e); t = np.linspace(0, 1, k)[(...,) + (None,) * (im.ndim - 1)]; b = im[:n - k].copy(); b[:k] = im[n - k:] * (1 - t) + im[:k] * t; im = np.moveaxis(b, 0, x)
    return im.clip(0, 255).astype(np.uint8)
def even(im, s=.35):   # the light in the picture taken out: every part as bright as the rest
    f = im.astype(np.float32); l = cv2.GaussianBlur(f, (0, 0), im.shape[1] * s); return (f * (f.mean((0, 1)) / np.maximum(l, 1))).clip(0, 255).astype(np.uint8)
P = A + '/cottage/parts/'; sm = lambda im, w: cv2.resize(im, (w, round(im.shape[0] * w / im.shape[1])), interpolation=cv2.INTER_AREA)
for n, f in (('plaster', 'wall-plaster-tile'), ('stone', 'stone-base-tile'), ('thatch', 'roof-thatch-tile')): jpg(n, sm(rd(P + f + '.png'), 768))
jpg('beam', sm(rd(P + 'timber-beam.png')[14:-14, 10:-10], 1024)); jpg('bark', sm(tile(rd(A + '/oak/oak-bark-tile.png')[..., :3], .1, (1,)), 512)); jpg('chimney', sm(rd(P + 'chimney.png')[215:1330, 35:-35], 256)); jpg('pot', cv2.resize(rd(P + 'chimney.png')[70:170, 95:225], (256, 192), interpolation=cv2.INTER_CUBIC)); png('flowers', rd(P + 'flower-box.png'), 512); png('lantern', rd(P + 'lantern.png'), 420)
for i in (1, 2, 3): png(f'leaf{i}', rd(f'{A}/oak/oak-leaf-clump-{i}.png'), 360)
w = rd(P + 'wall-window.png'); m = np.zeros(w.shape[:2], np.uint8)
for x0, y0, x1, y1 in ((250, 220, 783, 322), (158, 320, 868, 700), (262, 692, 764, 776)): m[y0:y1, x0:x1] = 255
png('window', np.dstack([w[..., :3], m])[214:782, 150:876], 512)
# inside
D9 = rd(P + 'door.png'); jpg('boards', tile(D9[600:820, 175:480, :3], .1, (0, 1)))   # the blue boards of his door, for the lower walls
r9 = flat(MIL, [(747, 428), (858, 428), (858, 652), (747, 652)], 384, 775); jpg('fire', np.hstack([r9[:, ::-1], r9])); jpg('banner', flat(MIL, [(711, 226), (788, 226), (788, 342), (711, 342)], 256, 384)); jpg('barrel', flat(RUTH, [(1412, 800), (1500, 800), (1500, 1050), (1412, 1050)], 256, 512))
# the square
jpg('cloth9', flat(SQ, [(112, 545), (258, 525), (258, 608), (130, 632)], 512, 340))
def leafy(im, box, n, size):   # green, red, white and yellow kept, stone and paving not
    x0, y0, x1, y1 = [int(v * F) for v in box]; c = im[y0:y1, x0:x1, :3].copy(); h = cv2.cvtColor(c, cv2.COLOR_BGR2HSV).astype(int); H, Sa, V = h[..., 0], h[..., 1], h[..., 2]; k = ((H > 27) & (H < 80) & (Sa > 95)) | (((H < 9) | (H > 170)) & (Sa > 150) & (V > 110)) | ((Sa < 45) & (V > 205))
    if im.shape[2] == 4: k &= im[y0:y1, x0:x1, 3] > 200
    k = cv2.morphologyEx(k.astype(np.uint8), cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (13, 13))); k = cv2.morphologyEx(k, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8)); q, l, st, _ = cv2.connectedComponentsWithStats(k); k = (l == 1 + np.argmax(st[1:, 4])).astype(np.uint8); png(n, np.dstack([c, k * 255]), size)
leafy(LOG, (1050, 1160, 1232, 1425), 'bush1', 400); leafy(LOG, (636, 1258, 768, 1412), 'bush2', 300)

# the arch without its door, and the door without its arch
h = cv2.cvtColor(D9[..., :3], cv2.COLOR_BGR2HSV); H, W = h.shape[:2]; blue = ((h[..., 0] > 100) & (h[..., 0] < 130) & (h[..., 1] > 90) & (h[..., 2] > 40) & (D9[..., 3] > 200)).astype(np.uint8); blue = cv2.morphologyEx(blue, cv2.MORPH_OPEN, np.ones((9, 9), np.uint8)); hole = cv2.convexHull(np.vstack([c for c in cv2.findContours(blue, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0] if cv2.contourArea(c) > 900])); x, y, w, q = cv2.boundingRect(hole)
x, w, y = round(.187 * W), round(.626 * W), round(.168 * H); m = np.zeros((H, W), np.uint8); cv2.circle(m, (x + w // 2, y + w // 2), w // 2, 255, -1); m[y + w // 2:, x:x + w] = 255; a = D9.copy(); a[..., 3][m > 0] = 0; png('arch', a, 700)
lf = D9[y:, x:x + w, :3].copy(); mm = m[y:, x:x + w]; row = lf[90:100, w // 2 - 60:w // 2 + 60].mean((0, 1)).astype(np.uint8)
for i in range(300): k = mm[i] == 0; lf[i][k] = row
jpg('door1', sm(lf, 420))
# thatch that hangs: the ragged foot of one course, with nothing under it
t = rd(P + 'roof-thatch-tile.png')[..., :3]; r = np.random.RandomState(4); w = 1024; b = cv2.resize(t[330:510], (w, 256), interpolation=cv2.INTER_CUBIC); n = np.zeros(w)
for f, k in ((9, 26), (31, 20), (90, 26), (260, 16)): z = r.rand(f + 1); z[-1] = z[0]; n += np.interp(np.arange(w) / w * f, np.arange(f + 1), z) * k
al = ((np.arange(256)[:, None] < 256 - 6 - n[None]) * 255).astype(np.uint8); png('fringe', np.dstack([b, cv2.GaussianBlur(al, (3, 3), 0)]))
# ---- the batches: squares that repeat, as he sent them; single pieces, cut to the parts each thing is built from ----
b9 = lambda n: rd(glob.glob(f'{Q}/**/{n}.png', recursive=True)[0]); at = lambda im, x0, y0, x1, y1: im[y0:y1, x0:x1]
for n, f in dict(log='log-wall', shingle='wood-shingles', slate='blue-slate', paving='square-paving', floor='floor-cottage', floor2='floor-log-house', planks='inside-plank-wall').items(): jpg(n, sm(b9(f), 1024 if n in ('log', 'shingle') else 768), 86)
for n, f in dict(stripeA='awning-blue-gold', stripeB='awning-red-cream', stripeC='awning-green-cream').items(): jpg(n, sm(b9(f), 512))
def bbox(im): ys, xs = np.where(im[..., 3] > 200); return im[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
def solid(im):   # no see-through left: each edge carried out
    png('_', im); o = cv2.imread(f'{O}/_.png', 1); os.remove(f'{O}/_.png'); return o
# the log house
e = b9('log-end'); jpg('logend', sm(solid(at(e, 38, 238, 190, 390)), 160)); d = b9('log-house-door'); jpg('door2', sm(at(d, 172, 156, 717, 1150), 420)); f = d.copy()[:1150]; f[156:, 172:717, 3] = 0; png('doorframe', f, 700); jpg('post', cv2.resize(solid(b9('porch-post')), (224, 1024), interpolation=cv2.INTER_AREA))
c = b9('crossed-roof-boards'); V = np.array; a0, b0, ax = V((320., 110)), V((430., 15)), V((650., 925)) / np.hypot(650, 925)
jpg('tip', flat(c[..., :3], [a0 + ax * 8, b0 + ax * 8, b0 + ax * 204, a0 + ax * 204], 256, 346, 1)); jpg('board', tile(flat(c[..., :3], [b0 + ax * 340, b0 + ax * 1010, a0 + ax * 1010, a0 + ax * 340], 1200, 256, 1), .1, (1,)))
# cloth
jpg('rugA', sm(bbox(b9('rug-red'))[6:-6, 6:-6], 900)); png('rugB', bbox(b9('rug-blue')), 900); jpg('quilt', sm(solid(bbox(b9('quilt'))[8:-8, 8:-8]), 700))
# furniture
t = b9('table-top'); jpg('tabletop', sm(solid(bbox(t)), 768)); jpg('oak', tile(sm(t[212:372, 40:1280, :3], 1024), .1, (1,)))
k = b9('chair-front'); png('chairback', at(k, 74, 10, 642, 446), 420); jpg('cushion', sm(at(k, 142, 580, 576, 700), 420)); png('wheel', bbox(b9('spinning-wheel')), 800); png('millstone', bbox(b9('millstone')), 512)
b = b9('bed-foot'); b = at(b, 8, 455, 728, 1046).copy(); X = np.arange(b.shape[1]) + 8; arc = 532 + 396 - np.sqrt(np.maximum(396. ** 2 - (X - 367.) ** 2, 0)) - 455; yy = np.arange(b.shape[0])[:, None]; b[..., 3][(X[None] > 110) & (X[None] < 624) & (yy < arc[None])] = 0; b[..., 3][np.broadcast_to(yy < 88, b.shape[:2])] = 0; png('bedboard', b, 640)
bf = b9('bed-foot'); jpg('oakbed', tile(sm(at(bf, 114, 812, 616, 902), 700), .1, (1,))); jpg('pillow', sm(at(b9('bed-top'), 112, 126, 440, 284), 360)); jpg('linen', sm(at(bf, 250, 200, 480, 310), 256))
h = b9('chest-front'); jpg('chestfront', sm(solid(at(h, 24, 252, 1226, 716)), 640)); jpg('chestlid', sm(solid(at(h, 24, 14, 1226, 262)), 640)); png('chestside', bbox(b9('chest-side')), 512)
png('cupfront', bbox(b9('cupboard-front')), 800); png('cupside', bbox(b9('cupboard-side')), 800); png('shelf', bbox(b9('shelf-front')), 800)
r = b9('armchair'); jpg('armcloth', tile(at(r, 372, 62, 700, 398), .115, (0, 1)))
u = b9('flour-sack'); z = sm(at(u, 330, 262, 650, 925), 256); jpg('sack', np.hstack([z, z[:, ::-1]])); jpg('flour', at(u, 420, 60, 570, 210))
# ---- batch 4: the chapel and the inn ----
for n, f in dict(cstone='chapel-stone', fieldstone='inn-fieldstone', innwall='inn-upper-wall').items(): jpg(n, sm(b9(f), 1024 if n == 'innwall' else 768), 86)
for n, f in dict(cwindow='chapel-window', glass1='glass-shepherd', glass2='glass-lamb', glass3='glass-sower', east='glass-east').items(): png(n, bbox(b9(f)), 900)
for n, f in dict(innwin='inn-window', dormer='inn-dormer', innsign='inn-sign', bracket='inn-bracket', innrail='inn-railing').items(): png(n, bbox(b9(f)), 800)
def doorway(f, x0, x1, top, bot, spring, arch, leaf, pointed):   # the stone round a door, and the door by itself (its corners made up, since the arch hides them)
    d = bbox(b9(f)); H, W = d.shape[:2]; x0, x1, top, bot, spring = round(x0 * W), round(x1 * W), round(top * H), round(bot * H), round(spring * H); X = np.arange(W)[None]; Y = np.arange(H)[:, None]; half = (x1 - x0) / 2; mid = (x0 + x1) / 2; r = spring - top
    if pointed: R = (half * half + r * r) / (2 * half); hole = np.hypot(np.abs(X - mid) + (R - half), Y - spring) < R
    else: hole = ((X - mid) / half) ** 2 + ((Y - spring) / r) ** 2 < 1
    hole = (hole & (Y <= spring)) | ((Y > spring) & (X >= x0) & (X < x1) & (Y < bot)); a = d.copy(); a[..., 3][hole] = 0; a[bot:, x0:x1, 3] = 0; png(arch, a, 900); lf = d[top:bot, x0:x1, :3].copy(); hh = hole[top:bot, x0:x1]; m = np.zeros_like(hh); e9 = cv2.erode(hh.astype(np.uint8), np.ones((15, 15), np.uint8)) > 0
    for x in range(lf.shape[1]):
        ys = np.where(e9[:, x])[0]; y = ys[0] if len(ys) else 0
        if y: src = lf[y:y + 60, x]; src = np.vstack([src, src[::-1]]); lf[:y, x] = src[np.arange(y)[::-1] % len(src)]
    jpg(leaf, sm(lf, 480))
doorway('chapel-door', .183, .819, .178, .985, .485, 'chapelarch', 'chapeldoor', True); doorway('inn-door', .181, .817, .152, .972, .37, 'innarch', 'inndoor', False)
b = bbox(b9('bell-arch')); H, W = b.shape[:2]; k = W / 215.; Y = np.arange(H)[:, None]; X = np.arange(W)[None]; tri = np.abs(X - W / 2) < (Y - 157 * k) * .93; b = b.copy(); b[..., 3][(Y < 228 * k) & ~tri] = 0; b = b[round(152 * k):]; body = np.arange(b.shape[0])[:, None] > 80 * k; ins = (b[..., 3] < 200) & body & (np.abs(X - W / 2) < 60 * k); b[ins] = (44, 30, 26, 255); png('belfry', b, 900)
t8 = bbox(b9('buttress')); f8 = solid(t8); f8[f8.sum(2) < 60] = (170, 196, 212); jpg('buttress', sm(f8, 360)); g8 = b9('spire-cross'); gy, gx = np.where(g8[..., 3] > 200); jpg('gold', cv2.resize(g8[430:700, 285:395, :3], (128, 256), interpolation=cv2.INTER_AREA))
v = b9('gravestones'); n8, l8, st8, _ = cv2.connectedComponentsWithStats((v[..., 3] > 60).astype(np.uint8)); big = sorted([i for i in range(1, n8) if st8[i, 4] > 20000], key=lambda i: st8[i, 0]); print('gravestones', [tuple(st8[i, :4]) for i in big])
for i, j in enumerate(big[:3]): x, y, w8, h8 = st8[j, :4]; q8 = v[y:y + h8, x:x + w8].copy(); png(f'grave{i + 1}', q8, 480)
c8 = b9('inn-chimney'); ch, cw = c8.shape[:2]; cx, cy, cX, cY = 0, 0, cw, ch; jpg('chimstone', sm(tile(at(c8, round(cw * .14), round(ch * .14), round(cw * .86), round(ch * .82)), .06, (0,)), 384)); jpg('brick', sm(solid(at(c8, round(cw * .10), round(ch * .008), round(cw * .90), round(ch * .118))), 384))
u8 = bbox(b9('inn-window')).copy(); H, W = u8.shape[:2]; Y, X = np.arange(H)[:, None] / H, np.arange(W)[None] / W; hv = cv2.cvtColor(u8[..., :3], cv2.COLOR_BGR2HSV); far = (X < .236) | (X > .764); u8[..., 3][far & (Y > .125) & (Y < .60)] = 0; u8[..., 3][far & (Y >= .60) & (hv[..., 0] > 95) & (hv[..., 0] < 130) & (hv[..., 1] > 90)] = 0; u8[..., 3][np.broadcast_to((X < .16) | (X > .84), (H, W))] = 0; png('innwin2', u8, 800)   # the same window without its shutters
c7 = cv2.imread(f'{O}/cstone.jpg').astype(np.float32) * np.array([1.0, 1.07, 1.12], np.float32); jpg('cstone', c7.clip(0, 255).astype(np.uint8), 86)   # a touch warmer, to match the stone in his chapel picture
# ---- batch 5: the market, the square and four more trees ----
def cell(im, s=256): im = cv2.resize(im[..., :3], (s, s), interpolation=cv2.INTER_AREA); return cv2.copyMakeBorder(im[4:-4, 4:-4], 4, 4, 4, 4, cv2.BORDER_REPLICATE)
def turned(im, cx, y0, y1, rows, side=-1, limit=None, bow=0):   # a round thing's paint taken off it: across the cell from its middle to its edge
    ys = np.linspace(y0, y1 - 1, 256); R = np.interp(ys, [r[0] for r in rows], [r[1] for r in rows]); u = np.sin(np.linspace(0, 1, 256) * np.pi / 2 * .86); X = cx + side * R[:, None] * u[None]; X = X if limit is None else np.minimum(X, limit)
    return cv2.remap(im[..., :3], X.astype(np.float32), (ys[:, None] - bow * (1 - np.sqrt(1 - u[None] ** 2))).astype(np.float32), cv2.INTER_AREA)   # bow: how far a level band sags in the picture
ap, br9, ch9, po, cl, hc, ca, ve = (b9(n) for n in ('apples', 'bread', 'cheeses', 'pots', 'cloth-bolts', 'honey-cakes', 'candles', 'vegetables'))
M9 = cv2.getRotationMatrix2D((705., 185.), -42, 1); lo = cv2.warpAffine(br9[..., :3], M9, (br9.shape[1], br9.shape[0]))
cells = [turned(ap, 505, 62, 262, [(62, 70), (110, 135), (180, 160), (262, 140)]), at(lo, 520, 130, 880, 250), at(br9, 330, 345, 660, 490), turned(ch9, 400, 350, 625, [(350, 330), (420, 362), (520, 362), (625, 330)], -1, None, 48), at(ch9, 190, 40, 420, 110), at(ch9, 590, 640, 765, 830), at(hc, 440, 215, 690, 375), turned(br9, 530, 600, 890, [(600, 425), (890, 370)], -1, None, 40), turned(ap, 495, 500, 905, [(500, 405), (905, 335)], -1, None, 60),
         turned(po, 285, 25, 700, [(25, 105), (75, 100), (130, 88), (240, 190), (370, 243), (500, 215), (700, 138)], -1, None, 26), turned(po, 557, 378, 745, [(378, 100), (440, 85), (560, 172), (640, 160), (745, 100)], -1, None, 24), turned(po, 750, 20, 685, [(20, 88), (110, 62), (230, 140), (340, 175), (500, 160), (685, 95)], 1, 812, 14), turned(po, 985, 275, 735, [(275, 92), (340, 72), (520, 155), (735, 92)], -1, None, 18),
         at(cl, 270, 40, 830, 270), at(cl, 190, 300, 560, 520), at(cl, 625, 300, 985, 520)]
jpg('goods', np.vstack([np.hstack([cell(c) for c in cells[i:i + 4]]) for i in range(0, 16, 4)]), 90)
jpg('candle', cv2.resize(at(ca, 232, 215, 482, 650)[..., :3], (192, 320))); png('flame', at(ca, 290, 5, 430, 190), 160); png('vegtop', at(ve, 60, 0, 1050, 428), 640); png('cart', bbox(b9('hand-cart')), 900); png('scale', bbox(b9('scale')), 512)
jpg('crate', sm(solid(at(b9('crate'), 14, 134, 908, 902)), 512)); jpg('cakebox', sm(solid(at(hc, 14, 398, 1108, 650)), 512)); jpg('vegbox', sm(solid(at(ve, 14, 398, 1084, 832)), 512)); jpg('counter', sm(solid(at(b9('stall-front'), 14, 512, 1008, 870)), 768))
sp = b9('signpost'); bw = b9('bench-wood'); png('benchback', at(bw, 70, 12, 1192, 342), 640); bs = b9('bench-stone'); png('benchleg', at(bs, 30, 200, 356, 534), 320); jpg('benchslab', sm(at(bs, 24, 92, 1328, 196), 768))
lp = b9('lamp-post'); la = lp[..., 3] > 128; ys = np.arange(110, lp.shape[0] - 6); wd = np.array([np.ptp(np.where(la[y])[0]) / 2 if la[y].any() else 1 for y in ys]); mid9 = np.array([np.where(la[y])[0].mean() if la[y].any() else 0 for y in ys]); cx9 = np.median(mid9)
row = np.linspace(ys[0], ys[-1], 1024); rr = np.interp(row, ys, np.convolve(np.pad(wd, 2, 'edge'), np.ones(5) / 5, 'valid')) * .96; u9 = np.linspace(-1, 1, 160); jpg('lamp', cv2.remap(lp[..., :3], (cx9 + rr[:, None] * np.sin(u9 * np.pi / 2 * .9)[None]).astype(np.float32), np.repeat(row[:, None], 160, 1).astype(np.float32), cv2.INTER_AREA))
kn = [0]; W9 = np.interp(np.linspace(ys[0], ys[-1], 400), ys, wd)
def simple(a, b):   # the fewest heights that keep its outline
    t = np.arange(a, b + 1); l = W9[a] + (W9[b] - W9[a]) * (t - a) / max(1, b - a); e = np.abs(W9[a:b + 1] - l); m = int(e.argmax())
    return [a, b] if e[m] < 5 or b - a < 3 else simple(a, a + m)[:-1] + simple(a + m, b)
k9 = simple(0, 399)[::-1]; H9 = ys[-1] - ys[0]; print('lamp heights', ', '.join('%.3ff' % (1 - k / 399) for k in k9)); print('lamp radii', ', '.join('%.3ff' % (W9[k] / H9) for k in k9))
def clean(im, on):   # the pink his cutting-out left along the leaves' edges
    if not on: return im
    im = im.copy(); f = im[..., :3].astype(np.float32); m = f[..., 0] > f[..., 1] * 1.03; f[..., 2] = np.where(m, np.minimum(f[..., 2], f[..., 1]), f[..., 2]); f[..., 0] = np.where(m, f[..., 1] * .55, f[..., 0]); im[..., :3] = f; return im
for n in ('birch', 'pine', 'apple', 'willow'):
    jpg(n + 'bark', sm(b9(n + '-bark-tile'), 512)); tr = bbox(clean(b9(n), n != 'apple')); png('tree' + n, tr, 640); print(n, 'wide for its height %.2f' % (tr.shape[1] / tr.shape[0])); l = clean(b9(n + '-leaves'), n != 'apple'); l[..., :3] = np.clip(l[..., :3] * np.array({'pine': (1.0, .86, .66), 'apple': (1.2, 1.2, 1.2)}.get(n, (1, 1, 1))), 0, 255); m = cv2.dilate((l[..., 3] > 60).astype(np.uint8), np.ones((13, 13))); q, lb, st5, _ = cv2.connectedComponentsWithStats(m); big = sorted(sorted(range(1, q), key=lambda i: -st5[i, 4])[:3], key=lambda i: st5[i, 0] + st5[i, 2] / 2); sheet = np.zeros((400, 1240, 4), np.uint8)
    for i, j in enumerate(big):
        p9 = l.copy(); p9[..., 3][lb != j] = 0; p9 = bbox(p9); k = 384 / max(p9.shape[:2]); p9 = cv2.resize(p9, None, fx=k, fy=k, interpolation=cv2.INTER_AREA); y, x = (400 - p9.shape[0]) // 2, 40 + i * 400 + (400 - p9.shape[1]) // 2; sheet[y:y + p9.shape[0], x:x + p9.shape[1]] = p9
    g9 = l[l[..., 3] > 200][:, :3].astype(int); g9 = g9[(g9[:, 1] > g9[:, 2]) & (g9[:, 1] > g9[:, 0])]; dk = np.percentile(g9, 22, axis=0); sheet[:, :28] = [*dk, 255]   # a patch of shade, for the heart of a mass of leaves
    png(n + 'leaf', sheet)
k9o = bbox(b9('oak-finished')); png('treeoak', k9o, 640); print('oak wide %.2f' % (k9o.shape[1] / k9o.shape[0]))
from PIL import Image, ImageDraw, ImageFont   # the three arms of the signpost, lettered, to be read from either side
arm = bbox(at(sp, 416, 135, 990, 375)); arm = cv2.resize(arm, (512, 208), interpolation=cv2.INTER_AREA); rows9 = []
for t in ('THE INN', 'THE CHAPEL', 'THE MILL'):
    r9 = []
    for f in (0, 1):
        a9 = Image.fromarray(cv2.cvtColor(arm[:, ::-1].copy() if f else arm, cv2.COLOR_BGRA2RGBA)); d9 = ImageDraw.Draw(a9); F = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf', 60 if len(t) < 9 else 44); x9 = 230 if f else 282
        for o, c in ((3, (255, 214, 140, 255)), (0, (62, 30, 12, 255))): d9.text((x9 + (10 if len(t) > 8 and not f else 0), 104 + o), t, font=F, fill=c, anchor='mm')
        r9.append(cv2.cvtColor(np.array(a9), cv2.COLOR_RGBA2BGRA))
    rows9.append(np.hstack(r9))
png('arms3', np.vstack(rows9))
