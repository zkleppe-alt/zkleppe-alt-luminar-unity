# Ironhold's batches 3 to 5: the keep's furniture (armour stand, bench, bunk, fireplace, long table, crates) and the houses' (bed, chair, hearth, table), the mine's mouth, ore bins, a smith's anvil, a miner's lamp and pick. Carved solid (carve.py) into carvedk.bytes, carvede.jpg, carvedf.jpg and carvedg.jpg; put in place by LuminarSceneBuilder.Ironhold.cs.
#   python3 Tools/art/valley/keep.py <folder of batches 3 to 5> Assets/Luminar/Art/Valley
import sys, os, struct
import numpy as np, cv2
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import carve as C
V, own = sys.argv[2], C.read
# name: his picture, triangles, how round, which way its side looks; how much of the front (and back) and of the side is the thing itself (above that he painted its top, seen aslant: the picture from above has that)
KEEP = {'ih-armor-stand': ('armor-stand', 3000, .05, 'l', 1, 1), 'ih-bench': ('bench', 1100, .012, 'l', .82, .85), 'ih-bunk': ('bunk-bed', 3400, .012, 'l', 1, 1), 'ih-fireplace': ('fireplace', 3000, .012, 'l', 1, 1), 'ih-long-table': ('long-table', 1500, .012, 'l', .80, .905), 'ih-crates': ('store-crates', 2400, .02, 'l', 1, 1),
        'ih-bed': ('house-bed', 2000, .02, 'r', 1, 1), 'ih-chair': ('house-chair', 1300, .015, 'l', 1, 1), 'ih-hearth-home': ('house-hearth', 1800, .015, 'l', 1, 1), 'ih-table': ('house-table', 1300, .012, 'l', .845, .91),
        'ih-mine-mouth': ('mine-entrance', 4200, .03, 'l', 1, 1), 'ih-smith-anvil': ('smiths-anvil', 1700, .015, 'l', 1, 1), 'ih-lamp': ('miners-lamp', 1300, .015, 'l', 1, 1), 'ih-pick': ('miners-pick', 900, .012, 'l', 1, 1), 'ih-bin-iron': ('ore-bin-iron', 1200, .015, 'l', 1, 1), 'ih-bin-copper': ('ore-bin-copper', 1200, .015, 'l', 1, 1), 'ih-bin-silver': ('ore-bin-silver', 1200, .015, 'l', 1, 1)}
WORKS = ('mine', 'miners', 'smiths', 'ore')
def tight(im): ys, xs = np.where(im[..., 3] > 90); return im[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
def read(n):
    k, v = n.rsplit('-', 1); f, _, _, _, cf, cs = KEEP[k]; im = own(f'ironhold-{f if f.startswith(("house",) + WORKS) else "keep-" + f}-{v}'); h, w = im.shape[:2]; c = {'front': cf, 'back': cf, 'side': cs}.get(v, 1)
    if c < 1: im = tight(im[int(h * (1 - c)):])
    def rows(im, here, his): h, w = im.shape[:2]; src = np.interp(1 - (np.arange(h) + .5) / h, here, his); return cv2.remap(im, np.repeat(np.arange(w, dtype=np.float32)[None], h, 0), np.repeat(((1 - src) * h - .5).astype(np.float32)[:, None], w, 1), cv2.INTER_LINEAR)
    if n == 'ih-chair-side': im = rows(im, [0, .285, .39, .51, 1], [0, .33, .44, .57, 1])
    if n == 'ih-bed-front': im = rows(im, [0, .13, .37, .71, 1], [0, .125, .33, .525, 1])   # (its foot is nearer him than its head)
    if n == 'ih-hearth-home-front':   # the pot is a thing by itself: what's behind it
        im = im.copy(); X, Y = np.meshgrid((np.arange(w) + .5) / w, 1 - (np.arange(h) + .5) / h); pot = (((X - .5) / .155) ** 2 + ((Y - .42) / .135) ** 2 < 1) | (((X - .5) / .13) ** 2 + ((Y - .53) / .12) ** 2 < 1) & (Y > .5) | (np.abs(X - .5) < .035) & (Y > .58) & (Y < .79); z = 4; small = cv2.resize(im[..., :3], (w // z, h // z), interpolation=cv2.INTER_AREA); m = cv2.resize(pot.astype(np.uint8) * 255, (w // z, h // z), interpolation=cv2.INTER_NEAREST); full = cv2.resize(cv2.inpaint(small, m, 3, cv2.INPAINT_TELEA), (w, h), interpolation=cv2.INTER_CUBIC); a = cv2.GaussianBlur(pot.astype(np.float32), (0, 0), 2)[..., None]; im[..., :3] = np.clip(im[..., :3] * (1 - a) + full * a, 0, 255)
    if n == 'ih-hearth-home-side': full = C.bled(im); x1 = int(.60 * w); a, b = int(.24 * h), int(.80 * h); rock = full[a:b, x1:int(.97 * w)]; k = int(np.ceil(x1 / rock.shape[1])); full[a:b, :x1] = np.hstack([rock[:, ::-1] if i % 2 == 0 else rock for i in range(k)])[:, -x1:]; im[..., :3] = full; im[int(.21 * h):int(.80 * h), :int(.55 * w), 3] = 0
    if n == 'ih-hearth-home-top': r = own('ironhold-house-hearth-back'); H, W = r.shape[:2]; im = cv2.resize(r[int(.28 * H):int(.78 * H), int(.14 * W):int(.86 * W)], (w, h), interpolation=cv2.INTER_CUBIC); im[..., 3] = 255
    if n == 'ih-mine-mouth-side': im = rows(im, [0, .08, .645, .785, 1], [0, .10, .70, .835, 1])
    if n == 'ih-mine-mouth-top': r = own('ironhold-mine-entrance-back'); H, W = r.shape[:2]; im = cv2.resize(r[int(.30 * H):int(.92 * H), int(.20 * W):int(.80 * W)], (w, h), interpolation=cv2.INTER_CUBIC); im[..., 3] = 255
    if n == 'ih-smith-anvil-side': im = im.copy(); im[:int(.36 * h), int(.685 * w):, 3] = 0   # (the horn, which he turned toward us)
    if n == 'ih-crates-top': im = np.ascontiguousarray(im[::-1, ::-1])   # (he drew it with its front away)
    if n == 'ih-fireplace-side':   # drawn a little from above: its courses brought to where the front has them, and the banner's edge hung before it
        y = 1 - (np.arange(h) + .5) / h; src = np.interp(y, [0, .125, .44, .615, .75, 1], [0, .155, .49, .66, .80, 1]); m = np.repeat(((1 - src) * h - .5).astype(np.float32)[:, None], w, 1); im = cv2.remap(im, np.repeat(np.arange(w, dtype=np.float32)[None], h, 0), m, cv2.INTER_LINEAR); a, b = int((1 - .64) * h), int((1 - .45) * h); im[a:b, int(.085 * w):int(.135 * w), 3] = 255
        full = C.bled(im); y0, y1, x1 = int((1 - .445) * h), int((1 - .125) * h), int(.45 * w); rock = full[y0:y1, x1:int(.80 * w)]; reach = x1; k = int(np.ceil(reach / rock.shape[1])); full[y0:y1, :x1] = np.hstack([rock[:, ::-1] if i % 2 == 0 else rock for i in range(k)])[:, -reach:]; full[a:b, int(.08 * w):int(.14 * w)] = (96, 52, 30); im[..., :3] = np.where(im[..., 3:] > 90, full, im[..., :3])   # (no fire on the outside of its piers)
    if n == 'ih-fireplace-top': r = own('ironhold-keep-fireplace-back'); H, W = r.shape[:2]; r = r[int(.30 * H):int(.80 * H), int(.32 * W):int(.68 * W)]; im = cv2.resize(r, (w, h), interpolation=cv2.INTER_CUBIC); im[..., 3] = 255   # its ledges are stone; the oak shelf is laid on it where it stands
    if n == 'ih-bunk-top': im = im.copy(); im[im[..., :3].max(2) < 34, 3] = 0; im = tight(im)
    if n == 'ih-armor-stand-top':   # steel and shoulders where they are on him; below, the oak of the foot
        q = cv2.inRange(cv2.cvtColor(im[..., :3], cv2.COLOR_BGR2HSV), (95, 90, 40), (125, 255, 255)); y, x = np.mgrid[0:h, 0:w]; low = (y > .52 * h) & (np.abs(x - w / 2) < .23 * w) | (cv2.dilate(q, np.ones((9, 9), np.uint8)) > 0); wood = cv2.resize(im[int(.88 * h):int(.99 * h), int(.44 * w):int(.56 * w)], (w, h), interpolation=cv2.INTER_CUBIC); im = im.copy(); im[low] = wood[low]; im[..., 3] = np.where(low, 255, im[..., 3]); im = np.vstack([im[:1].repeat(int(.10 * h), 0), im[:-int(.10 * h)]])
    return im
u = lambda X: (1 - X) / 2; front = lambda Z: (1 - Z) / 2   # across his front picture from the left; from the front (0) to the back (1)
def bunk(X, Y, Z):
    a, d = u(X), front(Z); lad = (a > .615) & (a < .87); rail = (np.abs(a - .647) < .03) | (np.abs(a - .84) < .03); rung = np.zeros(X.shape, bool)
    for c in (.095, .21, .36, .49, .63): rung |= np.abs(Y - c) < .032
    return np.where(d < .105, lad & (Y < .74) & (rail | rung), np.where(lad & ((Y < .13) | (Y > .43) & (Y < .60)), d < .02, True))
def fire(X, Y, Z):
    a, d = u(X), front(Z); mid = np.abs(a - .5); arch = .33 + .115 * np.sqrt(np.clip(1 - (mid / .235) ** 2, 0, 1)); hole = (mid < .235) & (Y > .125) & (Y < arch); flag = (mid < .125) & (Y > .45 + mid * .9) & (Y < .66) & (d > .07) & (d < .15); breast = (Y > .125) & (Y < .615) & (mid < .33)
    return np.where(hole, d > .80, np.where(breast, (d > .42) | flag, np.where((Y > .125) & (Y < .44), d > .34, (Y > .62) | (Y < .13) | (d > .16))))
def stand(X, Y, Z):
    d = front(Z); return np.where(Y > .775, (X / .30) ** 2 + ((d - .50) / .235) ** 2 < 1, np.where(Y < .175, (np.abs(X) < .24) | (np.abs(d - .5) < .14), True))
def crates(X, Y, Z):
    a, d = u(X), front(Z); return np.where(d > .42, a < .76, ((a - .845) / .165) ** 2 + ((d - .215) / .215) ** 2 < 1)
def bed(X, Y, Z):
    d, mid = front(Z), np.abs(X) / 2; foot = d < .135; head = d > .85; return np.where(foot, (mid > .35) | (Y < .38), np.where(head, True, (mid < .455) & ((Y < .59) | (d > .70) & (Y < .69) & (mid < .33))))
def chair(X, Y, Z): d = front(Z); return ((Y < .52) | (d > .80)) & ~((Y < .285) & (np.abs(X) < .66) & (d > .17) & (d < .83))
def table(X, Y, Z): d = front(Z); return ~((Y < .70) & (np.abs(X) < .68) & (d > .17) & (d < .83))
def hearth(X, Y, Z):
    a, d = u(X), front(Z); mid = np.abs(a - .5); hole = (mid < .235) & (Y > .20) & (Y < .50 + .19 * np.sqrt(np.clip(1 - (mid / .235) ** 2, 0, 1))); return np.where(hole, d > .88, np.where((Y > .20) & (Y < .775), d > .50, True))
def mouth(X, Y, Z):   # the way in goes right through it; the timbers stand out before the rock
    a, d = u(X), front(Z); mid = np.abs(a - .4975); brace = (d > .16) & (d < .33) & (Y > .47 + (.178 - mid) * 1.5); way = (mid < .178) & (Y < .635) & ~brace; wood = (mid < .285) & (d < .36) | (Y > .635) & (Y < .80) & (mid < .34)
    return ~way & np.where(d < .145, (Y > .645) & (Y < .80) & (mid < .34), wood | (d > .27) | (Y < .13) & (mid > .20))
def anvil(X, Y, Z):
    a, d = u(X), front(Z); return np.where(Y < .565, ((a - .43) / .41) ** 2 + ((d - .5) / .50) ** 2 < 1, np.where(a > .65, np.abs(d - .47) < .185 * np.clip((1.02 - a) / .37, 0, 1) + .012, True))
def lamp(X, Y, Z): return np.where(Y < .70, X ** 2 + Z ** 2 < 1.12, np.where(np.abs(X) > .72, np.abs(Z) < .30, (X ** 2 + Z ** 2 < .60) | (Y > .84)))
def pick(X, Y, Z): mid = np.abs(X) / 2; return (Y < .70) | (mid < .10) | (np.abs(Z) < .80 * (1 - mid / .5) + .10)
C.MORE.update({'ih-pick': pick, 'ih-mine-mouth': mouth, 'ih-smith-anvil': anvil, 'ih-lamp': lamp, 'ih-bed': bed, 'ih-chair': chair, 'ih-table': table, 'ih-hearth-home': hearth, 'ih-bunk': bunk, 'ih-fireplace': fire, 'ih-armor-stand': stand, 'ih-crates': crates}); C.FLAT.update(KEEP); C.read = read; made = {}
for k in KEEP: C.P.update({f'{k}-{v}': '' for v in ('front', 'back', 'side', 'top')})
for n, (f, tris, soft, look, _, _) in KEEP.items(): made[n] = C.carve(n, tris, soft, look); print(n, len(made[n][1]), 'triangles, wide %.2f deep %.2f' % made[n][3:])
SHEET = lambda n: 'f' if KEEP[n][0].startswith('house') else 'g' if KEEP[n][0].startswith(WORKS) else 'e'
BIG = {'ih-bench': 400, 'ih-mine-mouth': 620, 'ih-lamp': 330, 'ih-pick': 300, 'ih-bin-iron': 330, 'ih-bin-copper': 330, 'ih-bin-silver': 330}
at = {}
for sh in 'efg':
    items = []
    for n, m in made.items():
        for k, im in m[2].items():
            if SHEET(n) == sh: z = min(1, BIG.get(n, 520 if k in 'fb' else 420) * (.82 if sh == 'e' else .92) / max(im.shape[:2])); items.append((n, k, cv2.resize(C.bled(im), None, fx=z, fy=z, interpolation=cv2.INTER_AREA)))
    pic, q = C.pack(items, 2048); at.update(q); cv2.imwrite(f'{V}/carved{sh}.jpg', pic, [cv2.IMWRITE_JPEG_QUALITY, 91])
with open(f'{V}/carvedk.bytes', 'wb') as o:
    o.write(struct.pack('<i', len(made)))
    for n, (v, tr, views, wide, deep) in made.items():
        X, N, U, I = C.mesh(v, tr, wide, deep, views, dict({k: at[n, k] for k in 'fbst'}, w=.92)); nm = n.encode(); o.write(struct.pack('<B', len(nm)) + nm + struct.pack('<Bffii', ord(SHEET(n)), wide, deep, len(X), len(I))); o.write(X.tobytes() + N.tobytes() + U.tobytes() + I.tobytes())
