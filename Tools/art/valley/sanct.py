# The sanctums, from the artist's pieces (Jan 2027): each room's far wall with the captive painted out (he's a body in the game, and comes down), its squares that repeat, and its single pieces on
# one sheet a town, traced round as things.py does (sanctums.json). The front door is two things: its arch, and the leaves that move.
#   python3 Tools/art/valley/sanct.py <folder holding hearthvale/, ironhold/, ...> Assets/Luminar/Art      (needs opencv-contrib for the filling in)
import sys, os, json
if os.path.isdir('/tmp/xp/lib'): sys.path.insert(0, '/tmp/xp/lib')
import cv2, numpy as np
Q, OUT = sys.argv[1], sys.argv[2]; V = OUT + '/Valley'; N = 2048; PAD = 10
def rd(t, n, ext='png'):
    if n == 'carpet':   # the red one down Dusthaven's middle: the chapel's own runner, dyed
        d = {q['name']: q for q in json.load(open(V + '/things.json'))['things']}['aisle-runner']; im = cv2.imread(f"{V}/{d['sheet']}.png", cv2.IMREAD_UNCHANGED); k = im.shape[0]; im = im[int((1 - d['v1']) * k):int((1 - d['v0']) * k), int(d['u0'] * k):int(d['u1'] * k)].copy(); h = cv2.cvtColor(im[..., :3], cv2.COLOR_BGR2HSV); m = (h[..., 0] > 80) & (h[..., 0] < 130); h[..., 0][m] = 176; h[..., 1][m] = np.clip(h[..., 1][m].astype(int) * 1.1, 0, 255); im[..., :3] = cv2.cvtColor(h, cv2.COLOR_HSV2BGR); return im
    return cv2.imread(f'{Q}/{t}/{t}-{n}.{ext}', cv2.IMREAD_UNCHANGED)
def bled(im):
    a = im[..., 3]; o = im[..., :3].astype(np.float32); k = (a > 128).astype(np.float32); o *= k[..., None]
    for r in (3, 7, 15, 31, 63):
        b = cv2.blur(o, (r, r)); w = cv2.blur(k, (r, r)); m = (k == 0) & (w > 1e-4); o[m] = b[m] / w[m][:, None]; k[m] = 1
    return np.dstack([np.clip(o, 0, 255).astype(np.uint8), a])
def loops(mask, eps):
    h, w = mask.shape; big = cv2.copyMakeBorder(mask, 2, 2, 2, 2, cv2.BORDER_CONSTANT); c, tree = cv2.findContours(big, cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE); out = []
    for p in c:
        if cv2.contourArea(p) < w * h * .003: continue
        q = cv2.approxPolyDP(p, eps, True)[:, 0].astype(float) - 2
        if len(q) >= 3: out.append([round(float(v), 4) for x, y in q for v in (x / w, 1 - y / h)])
    return out
# ---- the far walls ----
CAPTIVE = {
'hearthvale':[[(755,195),(910,195),(912,400),(890,530),(780,530),(752,400)],[(640,0),(780,0),(812,250),(765,270),(690,262),(650,120)],[(892,0),(1035,0),(1020,120),(985,262),(905,270),(868,250)]],
'ironhold':[[(745,112),(885,112),(900,200),(890,418),(778,418),(740,200)],[(640,0),(725,0),(815,160),(770,200),(735,170)],[(950,0),(1035,0),(940,170),(900,200),(860,160)]],
'saltmere':[[(775,150),(892,150),(892,300),(875,455),(783,455),(772,300)],[(820,0),(855,0),(855,175),(820,175)]],
'thornwood':[[(775,160),(897,160),(897,300),(880,495),(788,495),(772,300)]],
'dusthaven':[[(775,240),(892,240),(892,420),(880,556),(790,556),(775,420)],[(824,0),(850,0),(850,250),(824,250)]],
'crystalpeak':[[(805,130),(870,130),(890,190),(900,390),(885,502),(780,502),(775,390),(788,190)],[(715,178),(975,178),(975,232),(715,232)]]}
CAPTIVE.update({
'ashfield': [[(766, 250), (905, 250), (905, 400), (885, 600), (790, 600), (766, 400)], [(818, 15), (856, 15), (856, 260), (818, 260)]],
'shadowmere': [[(772, 212), (893, 212), (893, 400), (872, 540), (792, 540), (772, 400)], [(826, 0), (842, 0), (842, 220), (826, 220)]],
'stormgate': [[(785, 255), (892, 255), (892, 420), (876, 546), (797, 546), (785, 420)], [(664, 0), (712, 0), (832, 335), (788, 340)], [(968, 0), (1018, 0), (888, 340), (845, 335)]],
'hellgate': [[(728, 140), (934, 140), (934, 206), (888, 230), (882, 420), (780, 420), (778, 230), (728, 206)], [(655, 0), (685, 0), (748, 165), (720, 170)], [(980, 0), (1010, 0), (940, 170), (912, 165)], [(742, 180), (766, 180), (766, 356), (742, 356)], [(890, 180), (912, 180), (912, 356), (890, 356)]],
'abaddon': [[(782, 642), (890, 642), (892, 764), (776, 764)], [(680, 716), (790, 720), (790, 764), (680, 764)], [(880, 720), (1004, 716), (1004, 764), (880, 764)]]})
def filled(t):
    im = rd(t, 'far-wall', 'jpg'); m = np.zeros(im.shape[:2], np.uint8)
    for q in CAPTIVE[t]: cv2.fillPoly(m, [np.array(q, np.int32)], 255)
    x0, x1, y1 = 480, 1200, 860 if t == 'abaddon' else 700; sub = im[:y1, x0:x1]; ms = m[:y1, x0:x1]; lab = cv2.cvtColor(sub, cv2.COLOR_BGR2Lab); d = np.zeros_like(lab); cv2.xphoto.inpaint(lab, 255 - ms, d, cv2.xphoto.INPAINT_SHIFTMAP); d = cv2.cvtColor(d, cv2.COLOR_Lab2BGR)
    a = (cv2.GaussianBlur(cv2.dilate(ms, np.ones((7, 7), np.uint8)), (0, 0), 2) / 255.)[..., None]; o = im.copy(); o[:y1, x0:x1] = sub * (1 - a) + d * a; return o
def mirror(o,cx,w,y0,y1,f=14):
    L=o[y0:y1,cx-w:cx][:,::-1].astype(float); R=o[y0:y1,cx:cx+w].astype(float); a=np.ones((y1-y0,w)); a[:,-f:]*=np.linspace(1,0,f); a[:f]*=np.linspace(0,1,f)[:,None] if y0>0 else 1; a[-f:]*=np.linspace(1,0,f)[:,None]
    o[y0:y1,cx:cx+w]=(L*a[...,None]+R*(1-a[...,None])).astype(np.uint8)
def far(t):
    o = filled(t)
    if t == 'ironhold':
        mirror(o,835,150,0,440)
    if t == 'dusthaven':
        mirror(o,836,112,230,560)
    if t == 'saltmere':
        b=o.copy(); g=cv2.cvtColor(o,cv2.COLOR_BGR2GRAY).astype(int); hp=(g-cv2.medianBlur(g.astype(np.uint8),31).astype(int))>9
        m=np.zeros(g.shape,np.uint8)
        for x0,x1 in ((768,792),(874,898),(815,862)): m[145:465,x0:x1]=1
        m=cv2.dilate((m&hp).astype(np.uint8),np.ones((5,5),np.uint8)); o=cv2.inpaint(o,m,4,cv2.INPAINT_TELEA)
    if t == 'hearthvale':
        y0,y1=268,640; src=o[y0:y1,718:746].copy(); W=955-712; p9=np.hstack([src,src[:,::-1]]*6)[:,:W].astype(float)
        # the bars: a little piece of a clean one, over and over
        bar=rd(t, 'far-wall', 'jpg')[330:450,618:634].astype(float); bar=np.vstack([bar,bar[::-1]]*3)[:y1-y0]; shade=src.mean((1,2)); shade=np.clip(shade/shade[30:120].mean(),.6,1.5)
        for cx in (787,873): x=cx-712-8; p9[:,x:x+16]=bar*shade[:,None,None]**.4
        a=np.ones((y1-y0,W)); a[:16]=np.linspace(0,1,16)[:,None]
        c=o[y0:y1,712:955]; keep=np.zeros((y1-y0,W),bool); yy,xx=np.mgrid[y0:y1,712:955]; keep|=(yy>565)&(np.abs(xx-834)<46+ (yy-565)*.2); keep|=(yy>575)&(xx>945)
        a[keep]=0; a=cv2.GaussianBlur(a,(0,0),1.5)[...,None]; o[y0:y1,712:955]=(p9*a+c*(1-a)).astype(np.uint8)
    if t == 'ashfield':   # the burnt window: open sky from either side, and one mullion
        im = o.copy()
        for x in range(766, 906): o[250:604, x] = im[250:604, 1532 - x if x < 836 else 1810 - x]
        for x in range(812, 862): o[40:262, x] = im[40:262, 1624 - x if x < 837 else 1722 - x]
        for x in range(829, 843): o[30:640, x] = np.clip(np.float32([22, 44, 84]) * (1.25 - abs(x - 834) * .13) * (0.9 + .2 * np.sin(np.arange(610) * .11))[:, None], 0, 255)
    if t == 'shadowmere':   # the rose window: its lower half is its upper half turned round
        im = o.copy(); yy, xx = np.mgrid[205:391, 654:1015]; r = np.hypot(yy - 205, xx - 834.5); k = (r < 178) & (np.abs(xx - 834) < 72) | (r < 178) & (yy > 300) & (np.abs(xx - 834) < 85); q = im[410 - yy, 1669 - xx]; o[205:391, 654:1015][k] = q[k]
    return o
# ---- the front doors: where the leaves are in a picture 620 by 700, from the middle out ----
LEAF = {'hearthvale': (312, [(199, 700), (199, 280), (185, 215), (145, 160), (90, 115), (0, 85)]), 'ironhold': (310, [(172, 700), (172, 245), (160, 200), (120, 150), (60, 123), (0, 118)]), 'saltmere': (312, [(148, 700), (148, 280), (135, 220), (95, 160), (45, 125), (0, 105)]),
        'thornwood': (312, [(188, 700), (188, 290), (180, 250), (140, 180), (75, 115), (0, 70)]), 'dusthaven': (310, [(158, 700), (158, 230), (145, 180), (105, 125), (55, 98), (0, 92)]), 'crystalpeak': (312, [(152, 700), (152, 290), (140, 240), (100, 185), (45, 155), (0, 150)]),
        'ashfield': (312, [(178, 690), (178, 300), (165, 240), (130, 180), (70, 130), (0, 108)]), 'stormgate': (310, [(165, 680), (165, 290), (150, 220), (110, 160), (50, 110), (0, 95)]), 'shadowmere': (310, [(172, 697), (172, 320), (140, 285), (80, 260), (0, 250)]),
        'hellgate': (310, [(125, 690), (125, 300), (112, 240), (80, 195), (35, 165), (0, 155)]), 'abaddon': (310, [(168, 688), (168, 300), (150, 240), (110, 190), (60, 165), (0, 160)])}
def trim(im): ys, xs = np.where(im[..., 3] > 60); return im[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
def door(t):
    im = trim(rd(t, 'front-door')); h, w = im.shape[:2]; c, P = LEAF[t]; m = np.zeros((h, w), np.uint8); q = [((c - x) / 620 * w, y / 700 * h) for x, y in P] + [((c + x) / 620 * w, y / 700 * h) for x, y in P[::-1]]; cv2.fillPoly(m, [np.array(q, np.int32)], 255)
    arch = im.copy(); arch[..., 3] = np.where(m > 0, 0, im[..., 3]); leaf = im.copy(); leaf[..., 3] = np.where(m > 0, 255, 0); print(t, 'leaf', [round(float(v), 3) for v in ((c - P[0][0]) / 620, (c + P[0][0]) / 620, 1 - P[-1][1] / 700)]); return arch, trim(leaf)
# ---- what goes on each sheet, and how long its longer side is there before the sheet is filled up ----
S = dict(
  hearthvale={'arch': 760, 'leaf': 640, 'side-door': 640, 'crimson-banner': 620, 'scroll-shelf': 760, 'library-ladder': 520, 'lectern-front': 380, 'lectern-back': 360, 'lectern-side': 360, 'lectern-top': 300, 'snuffed-lamp': 300},
  ironhold={'arch': 760, 'leaf': 640, 'side-door': 640, 'red-banner': 600, 'weapon-rack': 560, 'armour-stand-front': 520, 'armour-stand-side': 500, 'anvil': 380, 'hanging-chain': 520, 'floor-grate-cold': 760, 'floor-grate-hot': 760},
  saltmere={'arch': 760, 'leaf': 640, 'side-door': 640, 'teal-banner': 620, 'spectral-brazier': 520, 'weed-and-shells': 460, 'ledger-stone-top': 760, 'ledger-stone-side': 620, 'brass-scale': 420},
  thornwood={'arch': 760, 'leaf': 640, 'side-door': 640, 'green-banner': 600, 'log-pillar': 860, 'root-front': 700, 'root-side': 620, 'root-stump': 460, 'root-top': 520, 'thorn-bramble': 460, 'toadstools': 320},
  dusthaven={'arch': 760, 'leaf': 640, 'side-door': 640, 'harvest-relief': 620, 'grain-stack-front': 560, 'grain-stack-side': 480, 'grain-stack-burning': 560, 'grain-stack-ash': 460, 'clay-urns': 400, 'fire-bowl': 460, 'sand-drift': 420, 'carpet': 560},
  crystalpeak={'arch': 760, 'leaf': 640, 'side-door': 640, 'blue-banner': 600, 'hearth-cold': 680, 'hearth-lit-front': 680, 'hearth-lit-side': 560, 'crystal-cluster': 520, 'candelabrum': 480, 'wall-icicles': 460, 'falling-icicle': 420},
  ashfield={'arch': 760, 'leaf': 640, 'side-door': 640, 'torn-banner': 600, 'charred-pew': 480, 'fallen-beam': 620, 'rubble-pile': 480, 'wall-torch': 420, 'pyre': 480, 'scorch-scar': 420, 'lava-crack': 520},
  stormgate={'arch': 760, 'leaf': 640, 'side-door': 640, 'blue-banner': 600, 'cracked-column': 760, 'guardian-statue': 640, 'flower-urn': 420, 'candelabrum': 460, 'copper-drain': 620, 'townsfolk-front': 560, 'townsfolk-side': 420},
  shadowmere={'arch': 760, 'leaf': 640, 'side-door': 640, 'purple-banner': 560, 'black-drape': 640, 'mirror-empty': 700, 'mirror-reflection': 700, 'mirror-back': 560, 'mirror-side': 560, 'kneeling-statue': 560, 'violet-brazier': 420},
  hellgate={'arch': 760, 'leaf': 640, 'side-door': 640, 'purple-banner': 560, 'skull-brazier': 520, 'broken-spire': 640, 'obsidian-shards': 480, 'floating-rock': 420, 'void-open': 480, 'void-opening': 420, 'void-closing': 420},
  abaddon={'arch': 760, 'leaf': 640, 'side-door': 640, 'demon-banner': 620, 'broken-pillar-front': 640, 'broken-pillar-side': 560, 'horned-brazier': 480, 'anchored-chain': 480, 'throne': 620, 'chasm': 480})
PLAIN = {'hearthvale': (160, 220, 520, 620), 'ironhold': (320, 260, 800, 740), 'saltmere': (440, 330, 690, 800), 'thornwood': (440, 340, 700, 560), 'dusthaven': (350, 120, 800, 620), 'crystalpeak': (330, 220, 800, 700), 'ashfield': (170, 120, 500, 900), 'stormgate': (460, 160, 690, 860), 'shadowmere': (190, 330, 500, 800), 'hellgate': (190, 220, 400, 540), 'abaddon': (160, 300, 430, 900)}
things = []
for town, items in S.items():
    sheet = 's_' + town; pics = {n: trim(rd(town, n)) for n in items if n not in ('arch', 'leaf')}; pics['arch'], pics['leaf'] = door(town)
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
        a = (f[..., 3] > 115).astype(np.uint8) * 255; a = cv2.morphologyEx(a, cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8)); t = dict(name=town + '-' + n, sheet=sheet, u0=round(x / N, 5), v0=round(1 - (y + h) / N, 5), u1=round((x + w) / N, 5), v1=round(1 - y / N, 5), aspect=round(im.shape[1] / im.shape[0], 4), loops=[dict(p=l) for l in loops(a, 2.6)])
        rows = []   # how far it reaches left and right, in 41 rows from the foot up
        for i in range(41): r = np.where(a[min(h - 1, int((1 - i / 40) * (h - 1)))] > 0)[0]; rows += [round(float(r.min() / w), 4), round(float((r.max() + 1) / w), 4)] if len(r) else [.5, .5]
        t['rows'] = rows; t['ry'] = []; t['rr'] = []; t['axis'] = .5; t['more'] = []
        things.append(t)
    cv2.imwrite(f'{V}/{sheet}.png', can, [cv2.IMWRITE_PNG_COMPRESSION, 9]); print(sheet, 'scale %.2f' % k, os.path.getsize(f'{V}/{sheet}.png') // 1024, 'KB')
    jpg = lambda n, im, q=88: cv2.imwrite(f'{V}/{sheet}{n}.jpg', im[..., :3], [cv2.IMWRITE_JPEG_QUALITY, q])
    jpg('far', cv2.resize(far(town), (2048, 1024), interpolation=cv2.INTER_CUBIC), 90); wall = rd(town, 'wall-tile', 'jpg'); jpg('wall', wall)
    if town == 'saltmere': jpg('water', rd(town, 'water-tile', 'jpg'))
    else: jpg('floor', rd(town, 'floor-tile', 'jpg'))
    x0, y0, x1, y1 = PLAIN[town]; p = wall[y0:y1, x0:x1]; p = np.vstack([p, p[::-1]]); p = np.hstack([p, p[:, ::-1]]); jpg('plain', cv2.resize(p, (512, 512), interpolation=cv2.INTER_AREA))   # its bare walling, for the vault, the steps and the thickness of things
json.dump(dict(things=things), open(f'{V}/sanctums.json', 'w'), separators=(',', ':'))
