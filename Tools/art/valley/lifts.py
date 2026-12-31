# What dresses the main rooms (batch 12's fifteen pictures of them), on one sheet, Art/Valley/rooms.png: vases, the hide, the fleece and the striped rug lifted out of those pictures; the ivy, the bucket of
# logs and the fire-irons off his inn's hearth; and his rugs and quilts in the families' own colours. Listed in things.json.
#   python3 Tools/art/valley/lifts.py <folder of main room pictures> Assets/Luminar/Art/Valley
import sys, json
import numpy as np, cv2
Q, V = sys.argv[1] + '/', sys.argv[2] + '/'; book = json.load(open(V + 'things.json')); T = {t['name']: t for t in book['things']}; cv2.setRNGSeed(3)
def pic(n): return cv2.imread(f'{Q}{n}-main-room.jpg')
def crop(n):
    t = T[n]; im = cv2.imread(f"{V}{t['sheet']}.png", cv2.IMREAD_UNCHANGED); N = im.shape[0]; return im[round((1 - t['v1']) * N):round((1 - t['v0']) * N), round(t['u0'] * N):round(t['u1'] * N)].copy()
def lift(im, box, sure=None, big=2.0, not_=None, rounds=7):   # what stands in the box, off its background
    x0, y0, x1, y1 = box; p = 14; X0, Y0 = max(0, x0 - p), max(0, y0 - p); c = im[Y0:y1 + p, X0:x1 + p, :3].copy(); m = np.full(c.shape[:2], cv2.GC_BGD, np.uint8); m[y0 - Y0:y1 - Y0, x0 - X0:x1 - X0] = cv2.GC_PR_FGD
    for s in sure or []: m[s[1] - Y0:s[3] - Y0, s[0] - X0:s[2] - X0] = cv2.GC_FGD
    for s in not_ or []: m[s[1] - Y0:s[3] - Y0, s[0] - X0:s[2] - X0] = cv2.GC_BGD
    cv2.grabCut(c, m, None, np.zeros((1, 65)), np.zeros((1, 65)), rounds, cv2.GC_INIT_WITH_MASK); a = np.where((m == 1) | (m == 3), 255, 0).astype(np.uint8); l, lab, st, _ = cv2.connectedComponentsWithStats(a); keep = 1 + np.argmax(st[1:, 4]); a = np.where((lab == keep) | np.isin(lab, [i for i in range(1, l) if st[i, 4] > st[keep, 4] * .08]), 255, 0).astype(np.uint8)
    c = cv2.resize(c, None, fx=big, fy=big, interpolation=cv2.INTER_LANCZOS4); a = cv2.resize(cv2.GaussianBlur(a, (0, 0), .8), (c.shape[1], c.shape[0]), interpolation=cv2.INTER_CUBIC); return trim(np.dstack([c, a]))
def trim(im): ys, xs = np.where(im[..., 3] > 90); return im[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
def flat(im, pts, w, h): return cv2.warpPerspective(im, cv2.getPerspectiveTransform(np.float32(pts), np.float32([[0, 0], [w, 0], [w, h], [0, h]])), (w, h), flags=cv2.INTER_LANCZOS4)
def dyed(im, frm, to, sat=1.0, val=1.0):   # one of its colours (a span of hues) made another
    g = cv2.cvtColor(im[..., :3], cv2.COLOR_BGR2HSV).astype(np.float32); m = (g[..., 0] >= frm[0]) & (g[..., 0] <= frm[1]) & (g[..., 1] > 55); g[..., 0] = np.where(m, to, g[..., 0]); g[..., 1] = np.where(m, np.clip(g[..., 1] * sat, 0, 255), g[..., 1]); g[..., 2] = np.where(m, np.clip(g[..., 2] * val, 0, 255), g[..., 2]); o = im.copy(); o[..., :3] = cv2.cvtColor(g.astype(np.uint8), cv2.COLOR_HSV2BGR); return o
def whole(im): return np.dstack([im[..., :3], np.full(im.shape[:2], 255, np.uint8)])
def ringed(cols, N=460, turns=11):   # a round rug of braids, laid ring in ring
    y, x = np.mgrid[0:N, 0:N].astype(np.float32); x, y = x - N / 2, y - N / 2; r = np.hypot(x, y) / (N / 2 - 3); a = np.arctan2(y, x); k = np.clip((r * turns).astype(int), 0, turns - 1); f = r * turns - k; n = np.maximum(6, (k + .5) * 2 * np.pi * 1.7).round(); br = np.sin(a * n + (f - .5) * 2.6) * .5 + .5; c = np.array(cols, np.float32)[k % len(cols)]
    shade = (.72 + .34 * np.sin(np.clip(f, 0, 1) * np.pi)) * (.84 + .22 * br); noise = cv2.GaussianBlur(np.random.default_rng(4).normal(0, 1, (N, N)).astype(np.float32), (0, 0), 1.2) * .16; o = np.clip(c * (shade + noise)[..., None], 0, 255).astype(np.uint8); return np.dstack([o, np.where(r < 1, 255, 0).astype(np.uint8)])
def irons(c):   # dark iron and brass off pale stone
    g = cv2.cvtColor(c, cv2.COLOR_BGR2HSV); a = np.where((g[..., 2] < 78) | ((g[..., 1] > 120) & (g[..., 0] < 32) & (g[..., 2] > 60)), 255, 0).astype(np.uint8); a = cv2.morphologyEx(a, cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8)); l, lab, st, _ = cv2.connectedComponentsWithStats(a); a = np.where(np.isin(lab, [i for i in range(1, l) if st[i, 4] > 45]), 255, 0).astype(np.uint8)
    h, w = a.shape; xx = np.arange(w) / w; a[:int(h * .30)] = np.where((abs(xx - .5) < .09) | (abs(xx - .25) < .09) | (abs(xx - .75) < .09), a[:int(h * .30)], 0); a[int(h * .36):int(h * .72)] = np.where((abs(xx - .5) < .055) | (abs(xx - .27) < .055) | (abs(xx - .74) < .055), a[int(h * .36):int(h * .72)], 0); a[:int(h * .62), int(w * .92):] = 0; a[:int(h * .06), :int(w * .3)] = 0; return trim(np.dstack([c, a]))
hearth = crop('inn-hearth-front'); hh, hw = hearth.shape[:2]; bg = np.where(hearth[..., 3:] > 100, hearth[..., :3], np.uint8([130, 128, 132])); H = lambda a, b, c, d: (int(a * hw), int(b * hh), int(c * hw), int(d * hh))
trap, lake, shep = pic('trapper'), pic('lake'), pic('shepherd'); green, wool, check = crop('rug-green'), crop('rug-plain-wool'), crop('quilt-green')
fl = shep[699:886, 487:1151]; low = fl[92:]; 
out = {
 'posy-daisies': lift(pic('watchman'), (4, 658, 134, 848)), 'posy-harebells': lift(pic('lodge'), (80, 548, 222, 702)), 'posy-sunflowers': lift(pic('beekeeper'), (1215, 540, 1360, 702)),
 'ivy-left': lift(bg, H(.004, .325, .175, .64), big=1), 'ivy-right': lift(bg, H(.83, .325, .996, .64), big=1), 'log-bucket': lift(bg, H(.0, .735, .19, .93), big=1), 'fire-irons': irons(bg[slice(*H(0, .665, 0, .935)[1::2]), slice(*H(.80, 0, .945, 0)[::2])]),
 'rug-hide': lift(trap, (428, 688, 1046, 876), sure=[(560, 730, 900, 830)], big=1.6), 'rug-fleece': None,
 'rug-striped': whole(flat(lake, [(398, 925), (1058, 925), (1146, 1085), (289, 1085)], 700, 400)), 'rug-navy': dyed(green, (35, 85), 112, 1.25, .95), 'rug-red': dyed(green, (35, 85), 2, 1.25, 1.35), 'quilt-amber': dyed(check, (35, 85), 20, 1.35, 1.6), 'quilt-blue': dyed(check, (35, 85), 108, 1.0, 1.15), 'rug-brown': dyed(wool, (90, 130), 12, .75, .7),
 'rug-round-straw': ringed([(96, 150, 196), (120, 178, 218), (84, 132, 176)]), 'rug-round-blue': ringed([(120, 66, 40), (150, 92, 58), (176, 196, 206), (120, 66, 40)])}
half = lift(shep, (500, 799, 1140, 886), sure=[(560, 805, 1080, 850)], big=1.6); g = cv2.cvtColor(half[..., :3], cv2.COLOR_BGR2HSV); half[..., 3] = np.where((g[..., 1] > 135) & (g[..., 2] < 215), 0, half[..., 3]); a = half[..., 3]; a[:] = cv2.morphologyEx(cv2.morphologyEx(a, cv2.MORPH_CLOSE, np.ones((15, 15), np.uint8)), cv2.MORPH_OPEN, np.ones((9, 9), np.uint8)); c = np.arange(a.shape[1]); a[:12, int(a.shape[1] * .06):int(a.shape[1] * .94)] = 255; out['rug-fleece'] = trim(np.vstack([half[::-1], half]))
hide = out['rug-hide'][:, :out['rug-hide'].shape[1] // 2]; out['rug-hide'] = trim(np.hstack([hide, hide[:, ::-1]])); out['rug-striped'] = whole(out['rug-striped'][:, 8:670])
N, PAD = 2048, 10; LONG = {'rug-hide': 640, 'rug-fleece': 640, 'rug-striped': 520, 'rug-navy': 480, 'rug-red': 480, 'rug-brown': 480, 'quilt-amber': 380, 'quilt-blue': 380, 'rug-round-straw': 440, 'rug-round-blue': 440, 'ivy-left': 330, 'ivy-right': 330, 'log-bucket': 260, 'fire-irons': 300}
def bled(im):
    a = im[..., 3]; o = im[..., :3].astype(np.float32); k = (a > 200).astype(np.float32); o *= k[..., None]
    for r in (3, 7, 15, 31, 63): b = cv2.blur(o, (r, r)); w = cv2.blur(k, (r, r)); m = (k == 0) & (w > 1e-4); o[m] = b[m] / w[m][:, None]; k[m] = 1
    return np.dstack([np.clip(o, 0, 255).astype(np.uint8), a])
sheet = np.zeros((N, N, 4), np.uint8); x = y = row = 0; new = []
def loops(mask):
    h, w = mask.shape; c, _ = cv2.findContours(cv2.copyMakeBorder(mask, 2, 2, 2, 2, cv2.BORDER_CONSTANT), cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE); o = []
    for p in c:
        if cv2.contourArea(p) < w * h * .006: continue
        q = cv2.approxPolyDP(p, 2.4, True)[:, 0].astype(float) - 2
        if len(q) >= 3: o.append(dict(p=[round(float(v), 4) for a, b in q for v in (a / w, 1 - b / h)]))
    return o
ims = {n: (lambda z: cv2.resize(im, None, fx=z, fy=z, interpolation=cv2.INTER_AREA if z < 1 else cv2.INTER_CUBIC))(min(1.6, LONG.get(n, 300) / max(im.shape[:2]))) for n, im in out.items()}
for n in sorted(ims, key=lambda n: -ims[n].shape[0]):
    im = bled(ims[n]); h, w = im.shape[:2]
    if x + w + 2 * PAD > N: x = 0; y += row; row = 0
    assert y + h + 2 * PAD <= N, n
    sheet[y:y + h + 2 * PAD, x:x + w + 2 * PAD] = bled(cv2.copyMakeBorder(im, PAD, PAD, PAD, PAD, cv2.BORDER_CONSTANT)); X, Y = x + PAD, y + PAD; x += w + 2 * PAD; row = max(row, h + 2 * PAD)
    new.append(dict(name=n, sheet='rooms', u0=round(X / N, 5), v0=round(1 - (Y + h) / N, 5), u1=round((X + w) / N, 5), v1=round(1 - Y / N, 5), aspect=round(w / h, 4), loops=loops((im[..., 3] > 115).astype(np.uint8) * 255), rows=[.0, 1.0] * 41, ry=[], rr=[], axis=.5, more=[]))
print('filled to', y + row); cv2.imwrite(V + 'rooms.png', sheet); book['things'] = [t for t in book['things'] if t['sheet'] != 'rooms'] + new; json.dump(book, open(V + 'things.json', 'w'))
# stuffs to sit on: his blue cushion dyed, the hide and the fleece close to
blue = cv2.imread(V + 'cushion.jpg'); c4 = lambda im: np.dstack([im, np.full(im.shape[:2], 255, np.uint8)])
for n, hue, sat, val in (('cushionred', 2, 1.05, 1.5), ('cushionamber', 20, .95, 2.1)): cv2.imwrite(V + n + '.jpg', dyed(c4(blue), (90, 135), hue, sat, val)[..., :3], [cv2.IMWRITE_JPEG_QUALITY, 90])
for n, im, b in (('fur', out['rug-hide'], (.30, .22, .70, .62)), ('fleece', out['rug-fleece'], (.12, .12, .34, .45))):
    h, w = im.shape[:2]; q = im[int(b[1] * h):int(b[3] * h), int(b[0] * w):int(b[2] * w), :3]; q = cv2.resize(q, (256, 256), interpolation=cv2.INTER_CUBIC); q = np.vstack([np.hstack([q, q[:, ::-1]]), np.hstack([q, q[:, ::-1]])[::-1]]); cv2.imwrite(V + n + '.jpg', q, [cv2.IMWRITE_JPEG_QUALITY, 90])
