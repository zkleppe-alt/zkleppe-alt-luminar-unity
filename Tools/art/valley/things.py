# The artist's single pieces (batches 7 to 9: what stands and hangs in Hearthvale's rooms, the chapel, the inn, the mill and the square) gathered onto a few sheets, each traced round
# so that it can be given its thickness (LuminarSceneBuilder.Things.cs). Also the squares that repeat from the same batches. Batch 10 (the yards, the keepsakes, the village) is in the same folder; crops10.py lifts what's wanted out of its whole pictures.
#   python3 Tools/art/valley/things.py <folder of the batches> Assets/Luminar/Art
import sys, glob, os, json
import numpy as np, cv2
Q, OUT = sys.argv[1], sys.argv[2]; V = OUT + '/Valley'; P = {os.path.basename(f)[:-4]: f for f in [os.path.join(d, x) for d, _, fs in os.walk(Q, followlinks=True) for x in fs if x.endswith('.png')] if '__MACOSX' not in f}

def rd(n):
    if n in LIFTED: return LIFTED[n]
    if n[:-1] != 'room-door-': return cv2.imread(P[n], cv2.IMREAD_UNCHANGED)
    im = cv2.imread(P['room-door-number'], cv2.IMREAD_UNCHANGED); ys, xs = np.where(im[..., 3] > 60); x0, y0, w, h = xs.min(), ys.min(), np.ptp(xs), np.ptp(ys)   # rooms two and three: his door, the number painted over in his plate's own blue
    a, b, c, d = int(x0 + .44 * w), int(y0 + .315 * h), int(x0 + .56 * w), int(y0 + .425 * h); f = im[b:d, a:c, :3]; m = (f.max(2) > 120).astype(np.uint8); m = cv2.dilate(m, np.ones((9, 9), np.uint8)); im[b:d, a:c, :3] = cv2.inpaint(f, m, 9, cv2.INPAINT_TELEA)
    from PIL import Image, ImageDraw, ImageFont
    import subprocess; font = subprocess.run(['fc-match', '-f', '%{file}', 'serif:bold'], capture_output=True, text=True).stdout; q = Image.fromarray(im); g = ImageDraw.Draw(q); g.text(((a + c) / 2, (b + d) / 2), n[-1], font=ImageFont.truetype(font, int(.085 * h)), fill=(186, 220, 236, 255), anchor='mm', stroke_width=max(1, int(.002 * h)), stroke_fill=(60, 40, 30, 255)); return np.array(q)
N = 2048; PAD = 10
import crops10; crops10.P = P; LIFTED = crops10.all()
def clean(im, n):   # what was left of the magenta these were painted on, at their edges
    if n not in WEEDED: return im
    im = im.copy(); a = im[..., 3]; near = cv2.erode((a > 100).astype(np.uint8), np.ones((13, 13), np.uint8), borderValue=0) == 0; b, g, r = [im[..., k].astype(int) for k in range(3)]; im[..., 3] = np.where(near & (r > g + 14) & (b > g + 6), 0, a); return im
WEEDED = {'hay-bale', 'reeds', 'tall-grass', 'row-peas', 'row-carrots', 'row-pumpkins', 'row-cabbages', 'hedge', 'scarecrow', 'river-rocks', 'lily-pads', 'cart', 'pitchfork', 'leather-pouch', 'boat-and-letter', 'cheese-basket', 'samuels-chair', 'saddle', 'wheelbarrow', 'trough', 'watering-can', 'gravestone-a', 'gravestone-b', 'brazier'}
# what goes on each sheet, and how long its longer side is there (pixels, before the sheet is filled up)
S = dict(
  homea={'framed-verse': 330, 'small-mirror': 330, 'plate-rail': 420, 'peg-rail-cloak': 420, 'wall-cross': 240, 'wall-lamp': 330, 'table-candle': 240, 'hanging-lamp': 400, 'herbs-hanging': 340, 'lavender-hanging': 340, 'onions-hanging': 340, 'jug': 230, 'kettle': 270, 'copper-pots': 420, 'bowls': 250,
         'bread-and-cups': 380, 'bread-board': 340, 'broom': 420, 'curtains': 560, 'barrel-front': 420, 'barrel-top': 220, 'bedside-table': 420, 'doorway-frame': 560, 'toy-chest-ball': 340, 'toy-horse': 340, 'twins-slate': 220, 'open-book': 260, 'quilt-green': 460, 'quilt-red': 460},
  homeb={'hearth-grand-front': 1000, 'hearth-plain-front': 940, 'rug-green': 560, 'rug-plain-wool': 560, 'door-carved': 640, 'balcony-railing': 520, 'log-house-chimney': 760, 'outside-stair-step': 300, 'stair-rail': 420, 'ladder-stair': 460},
  tradea={'bakehouse-loaf-rack': 560, 'bakehouse-oven-front': 700, 'beekeeper-honey-bench': 560, 'carpenter-cradle': 420, 'carpenter-planks': 420, 'carpenter-workbench': 580, 'farmer-vegetable-basket': 340, 'ruth-yarn-basket': 300, 'weaver-folded-cloth': 300, 'weaver-loom-front': 640, 'weaver-loom-side': 560,
          'farmer-grain-sacks': 420, 'farmer-hoe-rake': 460, 'shepherd-crooks': 480, 'shepherd-fleeces': 420, 'shepherd-milk-pail': 280, 'butter-churn': 420, 'cooper-barrel-hoops': 320, 'cooper-shaving-horse': 480},
  tradeb={'dairy-table': 560, 'hannah-basket-cloth': 300, 'lake-oars': 520, 'lake-rope-coil': 280, 'miller-scales-bench': 560, 'miller-wheat-sheaf': 320, 'sawyer-carving-bench': 560, 'trapper-bench': 620, 'trapper-pelts': 480, 'trapper-snowshoes': 420, 'lake-fishing-net': 520, 'lake-model-boat': 340,
          'lodge-tool-board': 500, 'watch-desk-book': 600, 'watch-spear-rack': 520, 'watch-weapon-rack': 600},
  inna={'bar-front': 900, 'bar-back': 620, 'bar-side': 480, 'barrel-rack': 620, 'inn-hearth-front': 960, 'long-bench-front': 520, 'long-bench-side': 260, 'long-table-front': 640, 'long-table-side': 380, 'settle': 520, 'washstand': 440, 'cauldron': 320, 'pewter-jug': 240, 'tankard': 220, 'room-door-number': 620, 'room-door-2': 620, 'room-door-3': 620, 'runner-rug': 620, 'stair-side-board': 420, 'inn-bed-quilt-blue': 380, 'inn-bed-quilt-green': 380, 'inn-bed-quilt-red': 380},
  chapela={'altar-front': 900, 'altar-side': 560, 'candlestick': 460, 'lectern-bible': 640, 'pew-front': 720, 'pew-side': 520, 'stone-font': 560, 'bell-rope': 620, 'hanging-lamp-chapel': 560, 'aisle-runner': 900},
  yarda={'notice-board-papers': 760, 'crate-of-fish': 440, 'waterwheel-front': 900, 'waterwheel-side': 700, 'cogwheel': 420, 'flour-bin': 420, 'millstones-case-front': 560, 'sack-hoist': 520, 'mill-stool-tools': 460, 'bush-flowering': 420, 'bush-green': 420},
  yardb={'skep': 300, 'cart': 560, 'chopping-block': 360, 'hay-bale': 400, 'hedge': 440, 'lily-pads': 330, 'pen-fence': 440, 'pitchfork': 420, 'reeds': 340, 'river-rocks': 380, 'row-cabbages': 440, 'row-carrots': 400, 'row-peas': 420, 'row-pumpkins': 440, 'saddle': 360, 'scarecrow': 460, 'tall-grass': 340,
         'trough': 460, 'watering-can': 340, 'wheelbarrow': 500, 'wildflowers': 420, 'stake': 640, 'gravestone-a': 330, 'gravestone-b': 330, 'brazier': 260, 'pelt': 340, 'antlers': 440},
  keeps={'barrel-stave': 330, 'birch-dove': 340, 'boat-and-letter': 330, 'butter-crock': 330, 'cheese-basket': 330, 'crook-and-flask': 360, 'dove-cloth': 330, 'heather-honey': 300, 'leather-pouch': 300, 'loaf': 340, 'samuels-chair': 380, 'seed-bag': 300, 'gate-sign': 680, 'gate-banner': 460, 'toys': 330, 'shield-spear': 520,
         'loaf-sign': 320, 'village-flag': 520, 'tomb-crooks': 520, 'barn-loft': 480, 'barn-door': 700, 'oak-carving': 420, 'saw-blade': 230, 'wash-white': 230, 'wash-blue': 230, 'wash-check': 230})
# the round ones: where the body lies across the picture (what's outside it is a handle or a spout)
ROUND = {'jug': (0, .86), 'kettle': (.20, .98), 'cauldron': (.06, .94), 'candlestick': (0, 1), 'table-candle': (0, .84), 'hanging-lamp': (0, 1), 'wall-lamp': (0, 1), 'hanging-lamp-chapel': (0, 1), 'stone-font': (0, 1), 'barrel-front': (0, 1), 'butter-churn': (0, 1), 'shepherd-milk-pail': (.07, .93), 'tankard': (0, .74),
         'pewter-jug': (.0, .82), 'bowls': (0, 1), 'ruth-yarn-basket': (.0, .97), 'farmer-vegetable-basket': (0, 1), 'hannah-basket-cloth': (0, 1), 'lake-rope-coil': (0, 1), 'cooper-barrel-hoops': (0, 1), 'miller-wheat-sheaf': (0, 1), 'bell-rope': (0, 1),
         'skep': (0, 1), 'stake': (0, 1), 'butter-crock': (.10, .90), 'seed-bag': (0, 1), 'leather-pouch': (0, .88)}
def bled(im):   # the colour carried out past the edge, so the far-off, smaller pictures have no dark rim
    a = im[..., 3]; o = im[..., :3].astype(np.float32); k = (a > 128).astype(np.float32); o *= k[..., None]
    for r in (3, 7, 15, 31, 63):
        b = cv2.blur(o, (r, r)); w = cv2.blur(k, (r, r)); m = (k == 0) & (w > 1e-4); o[m] = b[m] / w[m][:, None]; k[m] = 1
    return np.dstack([np.clip(o, 0, 255).astype(np.uint8), a])
def loops(mask, eps):   # the outline, and the holes, as few points as will do: 0..1 across and up
    h, w = mask.shape; big = cv2.copyMakeBorder(mask, 2, 2, 2, 2, cv2.BORDER_CONSTANT); c, tree = cv2.findContours(big, cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE); out = []
    for i, p in enumerate(c):
        if cv2.contourArea(p) < w * h * .003: continue
        q = cv2.approxPolyDP(p, eps, True)[:, 0].astype(float) - 2
        if len(q) >= 3: out.append([round(float(v), 4) for x, y in q for v in (x / w, 1 - y / h)])   # (outer rings run one way and holes the other: what's solid is always on the same hand)
    return out
things = []
for sheet, items in S.items():
    pics = {}
    for n in items:
        im = rd(n); assert im is not None, n
        im = clean(im, n)
        if im.shape[2] == 3: im = np.dstack([im, np.full(im.shape[:2], 255, np.uint8)])
        ys, xs = np.where(im[..., 3] > 60); pics[n] = im[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    def lay(k):
        spots = {}; x = y = PAD; row = 0; order = sorted(items, key=lambda n: -pics[n].shape[0] * items[n] * k / max(pics[n].shape[:2]))
        free = [(0, 0, N, N)]
        for n in order:
            h, w = pics[n].shape[:2]; f = items[n] * k / max(h, w); W, H = int(w * f) + 2 * PAD, int(h * f) + 2 * PAD; best = None
            for r in free:
                if r[2] >= W and r[3] >= H:
                    s = (r[1] + H, r[0])
                    if best is None or s < best[0]: best = (s, r)
            if best is None: return None
            r = best[1]; X, Y = r[0], r[1]; spots[n] = (X + PAD, Y + PAD, W - 2 * PAD, H - 2 * PAD); new = []
            for a in free:   # the free spaces left round it
                if X >= a[0] + a[2] or X + W <= a[0] or Y >= a[1] + a[3] or Y + H <= a[1]: new.append(a); continue
                if X > a[0]: new.append((a[0], a[1], X - a[0], a[3]))
                if X + W < a[0] + a[2]: new.append((X + W, a[1], a[0] + a[2] - X - W, a[3]))
                if Y > a[1]: new.append((a[0], a[1], a[2], Y - a[1]))
                if Y + H < a[1] + a[3]: new.append((a[0], Y + H, a[2], a[1] + a[3] - Y - H))
            free = [a for a in new if not any(b != a and b[0] <= a[0] and b[1] <= a[1] and b[0] + b[2] >= a[0] + a[2] and b[1] + b[3] >= a[1] + a[3] for b in new)]; free = list(dict.fromkeys(free))
        return spots
    k = 1.7; spots = None
    while spots is None: k *= .97; spots = lay(k)
    can = np.zeros((N, N, 4), np.uint8)
    for n, (x, y, w, h) in spots.items():
        im = pics[n]; f = cv2.resize(bled(im), (w, h), interpolation=cv2.INTER_AREA); e = bled(cv2.copyMakeBorder(f, PAD, PAD, PAD, PAD, cv2.BORDER_CONSTANT)); can[y - PAD:y + h + PAD, x - PAD:x + w + PAD] = e
        a = (f[..., 3] > 115).astype(np.uint8) * 255; a = cv2.morphologyEx(a, cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8)); t = dict(name=n, sheet=sheet, u0=round(x / N, 5), v0=round(1 - (y + h) / N, 5), u1=round((x + w) / N, 5), v1=round(1 - y / N, 5), aspect=round(im.shape[1] / im.shape[0], 4), loops=[dict(p=l) for l in loops(a, 2.6)])
        rows = []   # how far it reaches left and right, in 41 rows from the foot up
        for i in range(41): r = np.where(a[min(h - 1, int((1 - i / 40) * (h - 1)))] > 0)[0]; rows += [round(float(r.min() / w), 4), round(float((r.max() + 1) / w), 4)] if len(r) else [.5, .5]
        t['rows'] = rows; t['ry'] = []; t['rr'] = []; t['axis'] = .5; t['more'] = []
        if n in ROUND:
            l, r = ROUND[n]; b = a.copy(); b[:, :int(l * w)] = 0; b[:, int(np.ceil(r * w)):] = 0; ex = []
            for i in range(h):
                q = np.where(b[i] > 0)[0]; ex.append((q.min(), q.max() + 1) if len(q) else None)
            wide = max((e for e in ex if e), key=lambda e: e[1] - e[0]); ax = (l + r) / 2 * w if (l, r) != (0, 1) else (wide[0] + wide[1]) / 2; ys = sorted(set(np.linspace(0, h - 1, 25).astype(int).tolist())); ry, rr = [], []
            prof = np.array([max(0, min(e[1] - ax, ax - e[0]) if (l, r) == (0, 1) else (e[1] - e[0]) / 2) if e else 0 for e in ex]); prof = cv2.GaussianBlur(prof.astype(np.float32)[None], (0, 0), 1.2)[0]
            pts = np.stack([np.arange(h), prof], 1).astype(np.float32).reshape(-1, 1, 2); s9 = cv2.approxPolyDP(pts, max(1.2, h * .006), False)[:, 0]
            for y9, r9 in s9[::-1]: ry.append(round(float(1 - y9 / (h - 1)), 4)); rr.append(round(float(r9 / w), 4))
            t['ry'], t['rr'], t['axis'] = ry, rr, round(float(ax / w), 4)
            m = a.copy()
            for i in range(h): c0, c1 = int(max(0, ax - prof[i] - 2)), int(min(w, ax + prof[i] + 2)); m[i, c0:c1] = 0
            m = cv2.morphologyEx(m, cv2.MORPH_OPEN, np.ones((5, 5), np.uint8)); t['more'] = [dict(p=q) for q in loops(m, 2.6)] if (l, r) != (0, 1) else []
        things.append(t)
    cv2.imwrite(f'{V}/{sheet}.png', can, [cv2.IMWRITE_PNG_COMPRESSION, 9]); print(sheet, len(items), 'scale %.2f' % k, os.path.getsize(f'{V}/{sheet}.png') // 1024, 'KB', sum(len(l['p']) // 2 for t in things if t['sheet'] == sheet for l in t['loops']), 'points round them')
json.dump(dict(things=things), open(f'{V}/things.json', 'w'), separators=(',', ':'))
# ---- the squares that repeat ----
jpg = lambda n, im, q=88: cv2.imwrite(f'{V}/{n}.jpg', im[..., :3], [cv2.IMWRITE_JPEG_QUALITY, q]); sm = lambda im, w: cv2.resize(im, (w, round(im.shape[0] * w / im.shape[1])), interpolation=cv2.INTER_AREA)
jpg('ceilboards', sm(rd('ceiling-boards'), 768)); jpg('chapelfloor', sm(rd('chapel-floor'), 1024))
b = rd('ceiling-beam'); h, w = b.shape[:2]; b = b[int(h * .10):int(h * .90), int(w * .06):int(w * .94), :3]; f = 60; m = np.linspace(0, 1, f)[None, :, None]; b = b.astype(np.float32); e = b[:, -f:] * (1 - m) + b[:, :f] * m; jpg('ceilbeam', sm(np.hstack([e, b[:, f:-f]]).astype(np.uint8), 1024))
for n, o in (('bush-flowering', 'bush2'), ('bush-green', 'bush3')): cv2.imwrite(f'{V}/{o}.png', cv2.resize(bled(rd(n)), None, fx=.42, fy=.42, interpolation=cv2.INTER_AREA))
g = OUT + '/Ground/'; cv2.imwrite(g + 'meadow.jpg', rd('grass')[..., :3], [cv2.IMWRITE_JPEG_QUALITY, 90]); cv2.imwrite(g + 'road_dirt.jpg', rd('dirt-lane')[..., :3], [cv2.IMWRITE_JPEG_QUALITY, 90])
# batch 10's: board walls, the bridge's planks, mossy stone, the stage's backcloth; turned earth from his lane; a heap of sawdust; and the Lake House's silvered logs, made from his own logs
for n, o, w in (('board-wall', 'boardwall', 768), ('bridge-planks', 'bridgeplank', 768), ('mossy-stone', 'mossy', 768)): jpg(o, sm(rd(n), w))
b = rd('backcloth'); jpg('cloth9', sm(b[420:1350], 1024)); jpg('turf', sm(rd('grass'), 512))
e = sm(rd('dirt-lane'), 512)[..., :3].astype(np.float32); jpg('soil', np.clip(e * np.float32([.52, .58, .66]), 0, 255).astype(np.uint8))
h = cv2.warpPerspective(rd('sawmill'), cv2.getPerspectiveTransform(np.float32([(430, 1040), (590, 1040), (590, 1088), (430, 1088)]), np.float32([(0, 0), (256, 0), (256, 128), (0, 128)])), (256, 128))[..., :3]; h = np.vstack([h, h[::-1]]); jpg('sawdust', np.hstack([h, h[:, ::-1]]))
h = rd('river-rocks')[38:120, 170:282, :3]; h = cv2.resize(h, (256, 188), interpolation=cv2.INTER_CUBIC); h = np.vstack([h, h[::-1]]); jpg('rockface', np.hstack([h, h[:, ::-1]]))
for n in ('log', 'logend', 'planks', 'board'):
    q = cv2.imread(f'{V}/{n}.jpg').astype(np.float32); l = q @ np.float32([.114, .587, .299]); l = l[..., None] * np.float32([.98, 1.06, 1.12]) * 1.04 * .80 + q * .20; cv2.imwrite(f'{V}/grey{n}.jpg', np.clip(l, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 88])
