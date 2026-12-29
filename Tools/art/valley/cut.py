"""The valley's paint, cut from the artist's pictures (the test cottage and oak; Hearthvale step 1) for Web/valley: squares that repeat, flat fronts, and leaves and
flowers with nothing behind them.    python3 cut.py <cottage-oak folder> <Hearthvale-step1 folder> <out folder>"""
import cv2, sys, os, glob, numpy as np
A, S, O = sys.argv[1:4]; os.makedirs(O, exist_ok=True); F = 2048 / 1500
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
# the log house
lg = flat(LOG[..., :3], [((1420 + X * .578) / F, (1150 + Y * .578) / F) for X, Y in ((338, 722), (780, 700), (780, 850), (338, 893))], 1024, 160); jpg('log', tile(lg, .16, (1,)))
le = flat(LOG[..., :3], [(1090, 985), (1149, 985), (1149, 1078), (1090, 1078)], 128, 128); jpg('logend', le)
sh = flat(LOG[..., :3], [(572, 112), (1100, 302), (1490, 855), (975, 655)], 1200, 1200); sk = lambda k, i=cv2.INTER_LINEAR: cv2.warpAffine(sh, np.float32([[1, 0, 0], [k, 1, -k * 600]]), (1200, 1200), flags=i, borderMode=cv2.BORDER_REPLICATE)
k9 = max(np.arange(-.2, .2, .004), key=lambda k: np.diff(cv2.cvtColor(sk(k), cv2.COLOR_BGR2GRAY)[300:1000, 150:1050].mean(1)).std()); print('rows levelled by %.3f' % k9); sh = sk(k9, cv2.INTER_CUBIC); sh = even(sh[250:1090, 90:1130]); jpg('shingle', sm(tile(sh, .1, (0, 1)), 1024))
jpg('door2', flat(LOG[..., :3], [(508, 884), (652, 879), (652, 1197), (508, 1187)], 360, 720))
jpg('post', flat(LOG[..., :3], [(981, 797), (1040, 798), (1042, 1240), (962, 1240)], 128, 720)); jpg('board', cv2.rotate(flat(LOG[..., :3], [(478, 150), (512, 172), (190, 705), (146, 705)], 96, 1024), cv2.ROTATE_90_COUNTERCLOCKWISE)); jpg('crossd', flat(LOG[..., :3], [(509, 80), (537, 118), (509, 168), (481, 122)], 160, 160))
# inside
jpg('planks', tile(even(flat(MIL, [(332, 176), (612, 176), (612, 297), (332, 297)], 1024, 440), .4), .1, (1,)))
D9 = rd(P + 'door.png'); jpg('boards', tile(D9[600:820, 175:480, :3], .1, (0, 1)))   # the blue boards of his door, for the lower walls
r9 = flat(MIL, [(747, 428), (858, 428), (858, 652), (747, 652)], 384, 775); jpg('fire', np.hstack([r9[:, ::-1], r9])); jpg('banner', flat(MIL, [(711, 226), (788, 226), (788, 342), (711, 342)], 256, 384));  jpg('press1', flat(MIL, [(1145, 362), (1207, 351), (1207, 566), (1145, 562)], 300, 620))
jpg('barrel', flat(RUTH, [(1412, 800), (1500, 800), (1500, 1050), (1412, 1050)], 256, 512))
# the floor laid flat: the boards run to one far point
def floor(im, y0, y1, l0, r0, l1, r1, w, h): return flat(im, [(l0, y0), (r0, y0), (r1, y1), (l1, y1)], w, h)
jpg('floor', tile(even(floor(RUTH, 812, 1118, 520, 985, 365, 1235, 1024, 860), .16), .08, (0, 1))); jpg('floor2', tile(even(floor(MIL, 800, 1118, 560, 1000, 455, 1265, 1024, 900), .16), .08, (0, 1)))
# the square
jpg('paving', tile(even(flat(SQ, [(900, 478), (1010, 478), (1044, 630), (904, 630)], 900, 840), .3), .12, (0, 1))); jpg('slate', tile(even(flat(SQ, [(1462, 56), (1498, 53), (1498, 146), (1460, 149)], 420, 640), .3), .1, (0, 1))); jpg('cloth9', flat(SQ, [(112, 545), (258, 525), (258, 608), (130, 632)], 512, 340))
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
# drawn to go with his: cloth, quilt and rugs (he has painted each of these, but never flat on)
def weave(w, h, cols): im = np.zeros((h, w, 3), np.float32); im[:] = cols; return im
BL, GO, CR, RE, GR = (150, 76, 34), (66, 168, 222), (196, 222, 238), (38, 40, 172), (72, 120, 52); g9 = cv2.GaussianBlur(np.random.RandomState(1).randn(512, 512).astype(np.float32), (0, 0), 1.4) * 22
def cloth(n, a, b, k=6, trim=None):
    im = np.zeros((512, 512, 3), np.float32)
    for i in range(k): im[:, i * 512 // k:(i + 1) * 512 // k] = a if i % 2 == 0 else b
    fold = 1 + .05 * np.sin(np.arange(512) / 512 * 2 * np.pi * k * 2)[None, :, None]; im = im * fold + g9[..., None]
    jpg(n, im.clip(0, 255).astype(np.uint8))
cloth('stripeA', BL, GO); cloth('stripeB', RE, CR); cloth('stripeC', GR, CR)
def rug(n, a, b, w=768, h=448):
    im = np.zeros((h, w, 3), np.float32); im[:] = a; cv2.rectangle(im, (44, 44), (w - 45, h - 45), b, 20); cv2.rectangle(im, (76, 76), (w - 77, h - 77), b, 5); k = 1 + .09 * np.sign(np.sin(np.arange(h) * 2 * np.pi / 8))[:, None, None] * np.sign(np.sin(np.arange(w) * 2 * np.pi / 12))[None, :, None]; jpg(n, (im * k + cv2.resize(g9, (w, h))[..., None] * .6).clip(0, 255).astype(np.uint8))
rug('rugA', (34, 34, 150), (170, 206, 230)); rug('rugB', BL, CR)
im = np.zeros((512, 512, 3), np.float32)
for i in range(4):
    for j in range(4): im[i * 128:i * 128 + 128, j * 128:j * 128 + 128] = [BL, (186, 118, 66), CR][(i * 2 + j) % 3]; cv2.rectangle(im, (j * 128 + 4, i * 128 + 4), (j * 128 + 123, i * 128 + 123), (120, 90, 60), 1)
jpg('quilt', (im + g9[..., None] * .7).clip(0, 255).astype(np.uint8))
