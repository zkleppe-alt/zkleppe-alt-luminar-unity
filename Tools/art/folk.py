# The townsfolk the artist painted whole (front, side and back, arms out: characters batch 2; the Lumins, batch 5; the people with names, batches 6 and 10) made into bodies on the villagers' own skeleton. Each part of one is a tube as wide as he is from the front and as
# deep as he is from the side, his pictures laid on it from whichever way it faces and blended between; the hands are the villagers' own, in his colour. Writes Art/People/painted.bytes and painted_<name>.jpg,
# read by LuminarSceneBuilder.Painted.cs.
#   HEADS=<folder of heads painted large> python3 Tools/art/folk.py <folder of the set> Assets/Luminar/Art/People [name ...]      (the heads: faces.py)
import sys, os, struct
import numpy as np, cv2
from scipy.ndimage import gaussian_filter1d as gf, grey_opening, map_coordinates
R, A = sys.argv[1] + '/', sys.argv[2] + '/'; ONLY = sys.argv[3:]; N = 1024
# ---- the villagers' skeleton and hands (people.bytes)
_b = open(A + 'people.bytes', 'rb').read(); _o = 8
def u(f):
    global _o; r = struct.unpack_from('<' + f, _b, _o); _o += struct.calcsize('<' + f); return r if len(r) > 1 else r[0]
def s():
    global _o; n = u('H'); v = _b[_o:_o + n].decode(); _o += n; return v
def a_(t='<f4'):
    global _o; n = u('I'); v = np.frombuffer(_b, t, n, _o); _o += 4 * n; return v
SK, HANDS, HEADS, EYES = {}, {}, {}, {}
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import faces, headwear
for _ in range(u('I')): n = s(); SK[n] = [(s(), u('i'), u('10f')) for _ in range(u('I'))]
for _ in range(u('I')):
    n, body, kind, mat, att = [s() for _ in range(5)]; u('B'); v, nn, uv, t, j, w, bp = a_(), a_(), a_(), a_('<i4'), a_('<i4'), a_(), a_()
    if n == body + '/Eyes': EYES[body] = (v.reshape(-1, 3), t.reshape(-1, 3))
    if n == body + '/Skin_Head': HEADS[body] = (v.reshape(-1, 3), t.reshape(-1, 3))
    if n.endswith('/Skin_Hands'): HANDS[body] = (v.reshape(-1, 3), nn.reshape(-1, 3), t.reshape(-1, 3), j.reshape(-1, 4), w.reshape(-1, 4))
CLIPS_AT = _o
def rot(q): x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
def world(L, turn=None):
    M = []
    for n, p, v in L:
        q, t = v[3:7], v[:3]
        if turn and n in turn: q = turn[n][0]; t = turn[n][1] if turn[n][1] is not None else t
        m = np.eye(4); m[:3, :3] = rot(q) * np.array(v[7:10]); m[:3, 3] = t; M.append(m if p < 0 else M[p] @ m)
    return M
IX = {b: {n: i for i, (n, _, _) in enumerate(L)} for b, L in SK.items()}; WM = {b: world(L) for b, L in SK.items()}; AT = {b: {n: WM[b][i][:3, 3] for n, i in IX[b].items()} for b in SK}
# ---- who's who. chin: where his head begins; hem: where coat, tunic or skirt ends; skirt: it hides his legs; bun: hair that stands off the head behind (y, how round); cap: how wide the head is without what stands off its sides;
# hood: his face lies back in it; lop: things hung on his left that aren't on his right (from, to)
WHO = {
 'working-man': dict(chin=1.575, hem=.945), 'craftsman': dict(chin=1.56, hem=.645, lop=(.72, 1.12)), 'innkeeper-man': dict(chin=1.59, hem=.845, lop=(.84, 1.12)), 'merchant': dict(chin=1.585, hem=.655, bare=.075, lop=(.95, 1.15)), 'old-man': dict(chin=1.555, hem=.645, bare=.075),
 'town-guard-man': dict(chin=1.575, hem=.915, hood=1), 'town-guard-woman': dict(chin=1.575, hem=.915, hood=1), 'brother': dict(chin=1.59, hem=.165, skirt=1), 'boy': dict(chin=1.575, hem=.845),
 'working-woman': dict(body='female', chin=1.53, hem=.19, skirt=1, cap=(.105, 1.64, 1.80), buns=[(.145, 1.712, -.055, .056), (-.145, 1.712, -.055, .056)], back=(1.60, 1.79)), 'innkeeper-woman': dict(body='female', chin=1.545, hem=.19, skirt=1, lop=(.88, 1.14), back=(1.58, 1.80), knot=1), 'old-woman': dict(body='female', chin=1.535, hem=.19, skirt=1, back=(1.515, 1.67), knot=1), 'girl': dict(body='female', chin=1.535, hem=.36, skirt=1)}
# the ten Lumins (batch 5): one order, one armour, each his own colour. tab: the long cloth before and behind him, hung as a piece of its own
TAB = dict(front=[(452, 436), (570, 436), (566, 560), (567, 676), (511, 716), (455, 676), (455, 560)], side=[[(410, 436), (448, 436), (459, 560), (466, 640), (462, 700), (455, 722), (410, 722)], [(551, 436), (553, 600), (557, 650), (568, 705), (590, 722), (620, 722), (620, 436)]])
LUMINS = ('aiden', 'miriam', 'caleb', 'deborah', 'josiah', 'lydia', 'gideon', 'ruth', 'samuel', 'michael')
for q9 in LUMINS: WHO['lumin-' + q9] = dict(dir='generals/' + q9, chin=1.545 if q9 in ('deborah', 'lydia', 'miriam', 'ruth') else 1.572, hem=.652 if q9 in ('deborah', 'lydia', 'miriam', 'ruth') else .665, tab=1, bare=.03, **(dict(body='female') if q9 in ('deborah', 'lydia', 'miriam', 'ruth') else {}))
WHO['lumin-miriam'].update(back=(1.60, 1.74), knot=1)
# the people with names of their own (batches 6 and 10). wipe: what stands off him and isn't body (a feather, a plume, a plait), by view; fin: that same thing as a thin leaf of its own (view, which wipe, how thick, how far to his right or ahead);
# crown: where its band ends below, in the picture's rows, by view; lopr: hung on his left in the side view, on his right from before
def NAMED(k, **w): WHO[k] = dict(dir='named-people/' + k, **w)
NAMED('aldric', chin=1.585, hem=.685, bare=.0, tab=dict(front=[(470, 428), (544, 428), (552, 560), (560, 662), (507, 694), (454, 662), (462, 560)], side=[[(405, 436), (440, 436), (452, 520), (462, 600), (466, 690), (405, 690)], [(560, 436), (566, 560), (580, 640), (625, 690), (625, 436)]], low=690, wide=660, hw=(.142, .108)))
NAMED('aldric-worn', chin=1.585, hem=.90, bare=.07); NAMED('captain', chin=1.60, hem=.535, lop=(1.24, 1.52)); NAMED('matthew', chin=1.577, hem=.895); NAMED('tobias', chin=1.585, hem=.665, lop=(.78, 1.12)); NAMED('priest', chin=1.57, hem=.085, skirt=1); NAMED('librarian', chin=1.56, hem=.035, skirt=1); NAMED('reuben', chin=1.60, hem=.235, skirt=1, lop=(.95, 1.14)); NAMED('eldan', chin=1.60, hem=.045, skirt=1, hood=1, veil=.02)
NAMED('bard', chin=1.565, hem=.855, hat=1.685, wipe=dict(front=[[(470, 110), (500, 110), (496, 150), (488, 178), (474, 178)]], side=[[(519, 178), (540, 145), (560, 110), (620, 110), (620, 150), (560, 158), (530, 178)]], back=[[(528, 110), (560, 110), (560, 178), (536, 178)]]), fin=[('side', 0, .006, .085)])
NAMED('herald', chin=1.58, hem=.705, hat=1.70, wipe=dict(front=[[(545, 110), (580, 110), (560, 166), (545, 166)], [(549, 180), (580, 180), (580, 256), (549, 256)]], side=[[(497, 168), (515, 140), (535, 115), (560, 115), (525, 155), (507, 172)], [(554, 174), (620, 174), (620, 460), (566, 460), (572, 260), (560, 200)]], back=[[(460, 110), (484, 110), (478, 166), (465, 166)], [(464, 196), (482, 170), (492, 180), (480, 260), (462, 260)]]), fin=[('side', 0, .004, -.06), ('side', 1, .018, -.075)])
NAMED('karl', chin=1.585, hem=.675, lop=(.97, 1.13), crown=dict(front=169, side=167, back=173)); NAMED('marshal', chin=1.535, hem=.585, wipe=dict(front=[[(465, 110), (560, 110), (560, 160), (522, 168), (500, 168), (465, 160)]], side=[[(500, 110), (535, 110), (528, 168), (512, 168)]], back=[[(465, 110), (560, 110), (560, 160), (522, 168), (500, 168), (465, 160)]]))
NAMED('royal-guard', chin=1.575, hem=.645, wipe=dict(front=[[(494, 110), (526, 110), (526, 150), (516, 138), (504, 138), (494, 152)]], side=[[(512, 145), (530, 142), (548, 165), (556, 215), (575, 300), (610, 300), (600, 110), (512, 110)]], back=[[(494, 120), (530, 120), (530, 244), (494, 244)], [(506, 244), (522, 244), (517, 268), (507, 268)], [(508, 262), (517, 262), (515, 302), (510, 302)]]))
for q9, w9 in dict(elara=dict(chin=1.53, hem=.095, skirt=1, back=(1.515, 1.70), knot=1), elspeth=dict(chin=1.548, hem=.612, wipe=dict(side=[[(551, 205), (565, 205), (640, 300), (640, 480), (568, 480), (572, 300)]])), madison=dict(chin=1.53, hem=.035, skirt=1, mane=(1.13, 1.66)), tirzah=dict(chin=1.535, hem=.045, skirt=1, back=(1.545, 1.72), knot=1, lopr=(.80, 1.14))).items(): NAMED(q9, body='female', **w9)
WHO['abaddon-guise'] = dict(dir='abaddon-human-guise', chin=1.58, hem=.23, skirt=1, crown=dict(front=204, side=204, back=204))
sm = lambda v: (lambda t: t * t * (3 - 2 * t))(np.clip(v, 0, 1))
def mended(im, v):   # the priest's bands came out blotched with bright purple, and loose crosses lie at their feet: one colour again, and the robe drawn across
    q = cv2.cvtColor(im[..., :3], cv2.COLOR_BGR2HSV).astype(np.float32); m = cv2.GaussianBlur((((q[..., 0] > 134) & (q[..., 0] < 168) & (q[..., 1] > 70)) * 1.).astype(np.float32), (0, 0), .8)[..., None]; to = q.copy(); to[..., 0] = 128; to[..., 1] = np.minimum(q[..., 1] * .62, 130); to[..., 2] = np.minimum(q[..., 2] * .62, 105); c = cv2.cvtColor(to.astype(np.uint8), cv2.COLOR_HSV2BGR).astype(np.float32); im[..., :3] = np.clip(im[..., :3] + (c - im[..., :3]) * m, 0, 255)
    if v == 'front': im[718:742, 440:585] = im[744:768, 440:585]
    if v == 'side': im[700:740, 395:440, 3] = 0; im[716:742, 440:480] = im[744:770, 440:480]
    return im
def bleed(im, r=9):   # his colours carried out past his edge (and in from it a little: the edge is painted with a bright rim)
    a = im[..., 3]; m = cv2.erode((a > 200).astype(np.uint8), np.ones((r, r), np.uint8)); _, lab = cv2.distanceTransformWithLabels(1 - m, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL); ys, xs = np.where(m > 0); t = np.zeros((lab.max() + 1, 2), int); t[lab[ys, xs]] = np.c_[ys, xs]; q = t[lab]; return cv2.GaussianBlur(im[q[..., 0], q[..., 1], :3], (0, 0), .4).astype(np.float32)
class Fig:
    def __init__(f, k):
        f.k, f.w = k, WHO[k]; f.body = f.w.get('body', 'male'); f.J = AT[f.body]; f.ix = IX[f.body]; f.im = {}; f.m = {}; f.foot = {}; f.lid = {}
        for v in ('front', 'side', 'back'):
            im = cv2.imread(f"{R}{f.w.get('dir', k)}/00-whole/{v}.png", -1)
            if k == 'lumin-josiah': q = cv2.cvtColor(im[:236, :, :3], cv2.COLOR_BGR2HSV); r = ((q[..., 0] > 160) | (q[..., 0] < 9)) & (q[..., 1] > 40); q[..., 0][r] = 9; q[..., 1][r] = q[..., 1][r] * .88; im[:236, :, :3] = cv2.cvtColor(q, cv2.COLOR_HSV2BGR)   # (his skin came out magenta in the picture)
            if k == 'priest': im = mended(im, v)
            for i, q in enumerate(f.w.get('wipe', {}).get(v, [])): cut = np.zeros((1024, 1024), np.uint8); cv2.fillPoly(cut, [np.array(q, np.int32)], 1); own = im.copy(); own[..., 3] = np.where(cut > 0, im[..., 3], 0); f.m[f'fin{i} {v}'] = own[..., 3] > 110; f.im[f'fin{i} {v}'] = bleed(own, 3); im[..., 3] = np.where(cut > 0, 0, im[..., 3])
            if 'crown' in f.w: own = im.copy(); own[f.w['crown'][v]:, :, 3] = 0; f.m['crown ' + v] = own[..., 3] > 110; f.im['crown ' + v] = bleed(own, 3); im[:f.w['crown'][v] - 3, :, 3] = 0
            m = (im[..., 3] > 90).astype(np.uint8); n, l, st, _ = cv2.connectedComponentsWithStats(m); m = (l == 1 + np.argmax(st[1:, 4])).astype(np.uint8); im[..., 3] = np.where(m > 0, im[..., 3], 0); f.im[v] = bleed(im); f.m[v] = m > 0; f.foot[v] = np.where(m.any(1))[0][-1] + 1; f.lid[v] = np.where(m.any(1))[0][0] + 1
            if f.w.get('tab'):   # what's his without the long cloth, and the cloth
                cut = np.zeros((1024, 1024), np.uint8); T9 = f.w['tab'] if isinstance(f.w['tab'], dict) else TAB; [cv2.fillPoly(cut, [np.array([(1023 - x if v == 'back' else x, y) for x, y in q], np.int32)], 1) for q in (T9['side'] if v == 'side' else [T9['front']])]; bare = im.copy(); bare[..., 3] = np.where(cut > 0, 0, im[..., 3]); f.im['bare ' + v] = bleed(bare); f.m['bare ' + v] = (m > 0) & (cut == 0)
                if v == 'side': f.m['cloth'] = f.m[v]; f.m[v] = f.m['bare side']; f.im[v] = f.im['bare side']
                else: only = im.copy(); only[..., 3] = np.where(cut > 0, im[..., 3], 0); f.im['tab ' + v] = bleed(only)
        m = f.m['front']; xs = np.where(m.any(0))[0]; cols = [np.where(m[:, x])[0].mean() for x in list(range(xs[0] + 60, xs[0] + 110)) + list(range(xs[-1] - 110, xs[-1] - 60))]; f.s = (f.foot['front'] - np.median(cols)) / f.J['upperarm_l'][1]
        mid = lambda v, y0, y1: np.mean([(q[0] + q[-1]) / 2 for q in (np.where(f.m[v][f.row(v, y)])[0] for y in np.linspace(y0, y1, 9))]); f.c = {'front': mid('front', 1.15, 1.25), 'back': mid('back', 1.15, 1.25), 'side': mid('side', 1.16, 1.24) + 0.005 * f.s}; f.top = (f.foot['front'] - np.where(m.any(1))[0][0]) / f.s
    def row(f, v, y): return int(np.clip(round(f.foot[v] - y * f.s), f.lid[v], f.foot[v] - 1))
    def px(f, v, h, y): return f.c[v] + {'front': -1, 'back': 1, 'side': -1}[v] * np.asarray(h) * f.s, f.foot[v] - np.asarray(y) * f.s   # h: x (his left is -x) from before and behind, z from his side
    def run(f, y, at=0., v='front'):   # from where to where he reaches at this height, about this place (in x)
        r = f.m[v][f.row(v, y)]; c = int(round(f.px(v, at, y)[0])); d = np.where(r)[0]
        if len(d) == 0: return at, at
        if not r[c]: c = d[np.argmin(abs(d - c))]
        l = c; h = c
        while l > 0 and r[l - 1]: l -= 1
        while h < N - 1 and r[h + 1]: h += 1
        g = -1 if v != 'back' else 1; e = sorted((g * (l - f.c[v]) / f.s, g * (h + 1 - f.c[v]) / f.s)); return e[0], e[1]
    def wide(f, y): d = np.where(f.m['front'][f.row('front', y)])[0]; return -(d[-1] + 1 - f.c['front']) / f.s, -(d[0] - f.c['front']) / f.s
    def deep(f, y): d = np.where(f.m['side'][f.row('side', y)])[0]; return -(d[-1] + 1 - f.c['side']) / f.s, -(d[0] - f.c['side']) / f.s   # back, front
    def look(f, v, h, y): x, r = f.px(v.split()[-1], h, y); return cv2.remap(f.im[v], x.astype(np.float32), r.astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
def ring(th, x0, x1, z0, z1, n):   # an oval, squared off a little. th: 0 at the back, half way round at the front, his left side first
    c, s_ = -np.cos(th), -np.sin(th); r = (np.abs(c) ** n + np.abs(s_) ** n) ** (-1 / n); return (x0 + x1) / 2 + s_ * r * (x1 - x0) / 2, (z0 + z1) / 2 + c * r * (z1 - z0) / 2
class Part:
    def __init__(p, P, box, kind, close=(None, None), shade=1.): p.P, p.box, p.kind, p.close, p.shade = P, box, kind, close, shade   # P[row, round, 3], the last round the same as the first
def tube(rows, prof, nu, n=2.35):   # prof(y) -> x0, x1, z0, z1
    th = np.linspace(0, 2 * np.pi, nu + 1); out = []
    for y in rows: x0, x1, z0, z1 = prof(y)[:4]; x, z = ring(th, x0, x1, z0, z1, n); out.append(np.stack([x, np.full_like(x, y), z], 1))
    return np.array(out)
def make(k):
    f = Fig(k); w, J = f.w, f.J; chin, hem, skirt = w['chin'], w['hem'], w.get('skirt'); parts = []; arm = J['upperarm_l'][1]; za = J['upperarm_l'][2]; ys = np.arange(0, f.top, .004)
    # the head, his hair and all: nose and brow stand out of a smooth face
    hy = np.arange(chin, f.top - .002, .004); W = np.array([f.run(y) for y in hy]); D = np.array([f.deep(y) for y in hy]); cap = w.get('cap')
    if cap: m = (hy > cap[1]) & (hy < cap[2]); lim = cap[0] * np.sqrt(np.clip(1 - np.clip((hy - 1.70) / (f.top - 1.70), 0, 1) ** 2.2, 0.02, 1)); W[m, 0] = np.maximum(W[m, 0], -lim[m]); W[m, 1] = np.minimum(W[m, 1], lim[m])
    buns = list(w.get('buns', []))
    if 'back' in w:
        i0, i1 = [int(np.argmin(abs(hy - q))) for q in w['back']]; line = np.interp(hy, [hy[i0], (hy[i0] + hy[i1]) / 2, hy[i1]], [max(D[i0, 0], -.085), min(D[i0, 0], D[i1, 0], -.10) - .004, D[i1, 0]]); m = (hy >= hy[i0]) & (hy <= hy[i1]); out = np.where(m, line - D[:, 0], 0)
        if w.get('knot'): j = int(np.argmax(out)); hi = np.where(out > out.max() * .35)[0]; r = max(.045, (hy[hi[-1]] - hy[hi[0]]) / 2); buns.append((0., (hy[hi[0]] + hy[hi[-1]]) / 2, D[hi, 0].min() + r * .95, r))
        D[m, 0] = np.maximum(D[m, 0], line[m])
    W = gf(W, 1.0 if 'hat' in w else 2.2, axis=0, mode='nearest'); back = gf(D[:, 0], 2.5, mode='nearest'); fr = gf(D[:, 1], .8, mode='nearest'); smooth = np.minimum(fr, gf(grey_opening(np.pad(fr, 30, mode='edge'), 19)[30:-30], 3, mode='nearest')); smooth = gf(smooth + (fr - smooth) * sm((hy - chin - .12) / .08), 1.5, mode='nearest'); bump = np.maximum(0, fr - smooth)
    if 'hat' in w: m = hy > w['hat'] - .004; smooth[m] = fr[m]; bump[m] = 0
    if not w.get('hood'):   # his jaw, not the collar or the shoulders it stands before
        wj = np.interp(chin + .095, hy, (W[:, 1] - W[:, 0]) / 2); t = np.clip((hy - chin) / .095, 0, 1); lim = wj * (.52 + .48 * np.sqrt(1 - (1 - t) ** 2)); c = np.interp(chin + .11, hy, W.mean(1)); m = t < 1; W[m, 0] = np.maximum(W[m, 0], c - lim[m]); W[m, 1] = np.minimum(W[m, 1], c + lim[m]); bk = np.interp(chin + .10, hy, back); back = np.where(m, np.maximum(back, bk + (1 - t) * .012), back)
    if not w.get('hood'):   # ears are painted on him: they don't stand out like a brim
        m = (hy > chin + .04) & (hy < min(chin + .25, w.get('hat', 9)))
        for e in (0, 1): q = np.abs(W[:, e]); o = gf(grey_opening(np.pad(q, 40, mode='edge'), 23)[40:-40], 2.5, mode='nearest'); W[m, e] = np.sign(W[m, e]) * (o[m] + np.minimum(q[m] - o[m], .004))
    def headp(y): g = lambda q: np.interp(y, hy, q); return g(W[:, 0]), g(W[:, 1]), g(back), g(smooth)
    rows = np.r_[np.linspace(chin + .002, chin + .19, 26), np.linspace(chin + .2, f.top - .004, 16)] if not w.get('hood') else np.linspace(chin - .035, f.top - .004, 40)
    if w.get('hood'):
        hy = np.arange(chin - .04, f.top - .002, .004); W = gf(np.array([f.run(y) for y in hy]), 2.2, axis=0); D = np.array([f.deep(y) for y in hy]); lim = np.interp(hy, [chin - .04, chin + .0], [.125, .19]); W = np.clip(W, -lim[:, None], lim[:, None]); back = gf(D[:, 0], 2.5); fr = gf(D[:, 1], .8); smooth = np.minimum(fr, gf(grey_opening(np.pad(fr, 30, mode='edge'), 19)[30:-30], 3)); smooth = smooth + (fr - smooth) * sm((hy - chin - .12) / .08); bump = np.maximum(0, fr - smooth) * (hy > chin)
    y0 = f.top - .045; t = np.clip((rows - y0) / (f.top - y0), 0, 1); rows = np.r_[rows[rows < y0], y0 + (f.top - .001 - y0) * np.sin(np.linspace(0, .96, 7) * np.pi / 2)]; at0 = np.array(headp(y0)); base9 = headp
    def headp(y):
        q = np.array(base9(min(y, f.top - .012)))
        if y > y0: e = np.sqrt(max(0, 1 - ((y - y0) / (f.top - y0)) ** 2)); c = np.array([(q[0] + q[1]) / 2] * 2 + [(q[2] + q[3]) / 2] * 2); m = np.array([(at0[0] + at0[1]) / 2] * 2 + [(at0[2] + at0[3]) / 2] * 2); a = m + (at0 - m) * e; q = np.array([max(q[0], a[0]), min(q[1], a[1]), max(q[2], a[2]), min(q[3], a[3])]); q = np.array([min(q[0], q[1] - .004), max(q[1], q[0] + .004), min(q[2], q[3] - .004), max(q[3], q[2] + .004)])
        return q
    P = tube(rows, headp, 36, 2.15); cx = (P[..., 0].min(1) + P[..., 0].max(1)) / 2
    for i, y in enumerate(rows):
        b = np.interp(y, hy, bump); front = P[i, :, 2] > np.median(P[i, :, 2]); x = P[i, :, 0] - cx[i]; P[i, :, 2] += front * b * np.exp(-(x / (.0135 + .008 * (y < chin + .055))) ** 2)
        if w.get('hood'): e = sm((y - chin + .01) / .03) * sm((chin + .19 - y) / .05); P[i, :, 2] -= front * e * .030 * sm((.075 - np.abs(x)) / .02) * (1 - .0 * b)
    if not w.get('hood'):
        zc = (P[0, :, 2].min() + P[0, :, 2].max()) / 2; hz = (P[0, :, 2].max() - P[0, :, 2].min()) / 2; f0 = (P[0, :, 2] - zc) / hz; up = .050 * sm((.80 - f0) / 1.1)
        for i, y in enumerate(rows): e = np.clip(1 - (y - chin) / .11, 0, 1); P[i, :, 1] += up * e
    f.outline = lambda y: np.array([np.interp(y, hy, W[:, 0]), np.interp(y, hy, W[:, 1]), np.interp(y, hy, back), np.interp(y, hy, fr)])
    parts.append(Part(P, (0, 0, 512, 512), 'head', ((0, chin + .045, -.02), (P[-1, :, 0].mean(), P[-1, 0, 1] + .001, (P[-1, :, 2].max() + P[-1, :, 2].min()) / 2))))
    for i, (x, y, z, r) in enumerate(buns): th = np.linspace(0, 2 * np.pi, 17); ph = np.linspace(.12, np.pi - .12, 9); parts.append(Part(np.stack([np.stack([x - np.sin(th) * np.sin(q) * r, np.full_like(th, y - np.cos(q) * r), z - np.cos(th) * np.sin(q) * r], 1) for q in ph]), (896 - 0 * i, (960 if w.get('tab') else 896) + 64 * i, 64, 64) if i < 2 else (832, 896, 64, 64), 'bun', ((x, y - r, z), (x, y + r, z))))
    if 'mane' in w:   # long loose hair, down behind her and over her shoulders
        a9, b9 = w['mane']; th = np.linspace(-.76, .76, 17) * np.pi; P = []
        tied = k in faces.ARTS and bool(os.environ.get('HEADS')); b9 = b9 if not tied else faces.ARTS[k]['at'] + .062   # (or tied at the nape, as in her large picture)
        for y in np.linspace(a9, b9, 18):
            bk = f.deep(y)[0] - .004; hw = np.interp(y, [a9, a9 + .05, 1.30, 1.42, 1.56, b9], [.05, .105, .130, .126, .112, .096]); zf = np.interp(y, [a9, 1.34, 1.42, 1.52, b9], [-.03, .0, .085, .075, .055]); hw, bk, zf = (np.interp(y, [a9, a9 + .05, 1.30, 1.42, 1.52, b9 - .012, b9], [.03, .062, .078, .070, .050, .022, .018]), min(bk - .020, np.interp(y, [1.42, 1.52, b9 - .02, b9], [-.15, -.14, -.118, -.105])), np.interp(y, [1.46, 1.52, b9], [min(bk, -.14) + .040, -.075, -.075])) if tied else (hw, bk, zf); o = []
            for sc in (1., .88): x, z = -np.sin(th) * hw * sc, (zf + bk) / 2 - np.cos(th) * (zf - bk) / 2 * sc; o.append((x, z)) if sc == 1. else o.append((x[::-1], z[::-1]))
            x, z = np.r_[o[0][0], o[1][0], o[0][0][0]], np.r_[o[0][1], o[1][1], o[0][1][0]]; P.append(np.stack([x, np.full_like(x, y), z], 1))
        parts.append(Part(np.array(P), (896, 640, 128, 256), 'mane'))
    for i, (v, j, thick, off) in enumerate(w.get('fin', [])):   # a leaf: as it's drawn from one side, a little thick in the middle
        M = f.m[f'fin{j} {v}']; r9 = np.where(M.any(1))[0]; P = []; g = -1 if v != 'back' else 1
        ends = np.array([[np.where(M[r])[0][0], np.where(M[r])[0][-1] + 1] for r in r9], float); ends = gf(ends, 1.2, axis=0, mode='nearest')
        for r in np.linspace(len(r9) - 1, 0, 18):
            a9, b9 = [np.interp(r, np.arange(len(r9)), ends[:, q]) for q in (0, 1)]; h0, h1 = [g * (q - f.c[v]) / f.s for q in (a9, b9)]; u9 = np.r_[np.linspace(0, 1, 7), np.linspace(1, 0, 7)[1:]]; t9 = thick * np.sqrt(np.clip(1 - (2 * u9 - 1) ** 2, 0, 1)) * np.r_[np.ones(7), -np.ones(6)]; h = h0 + (h1 - h0) * u9; y = np.full_like(h, (f.foot[v] - (r9[0] + r)) / f.s); P.append(np.stack([off + t9, y, h], 1) if v == 'side' else np.stack([h, y, off + t9], 1))
        parts.append(Part(np.array(P), (896, 800 + 112 * i, 128, 112), f'fin {j} {v}'))
    if 'crown' in w:   # a ring of it, its points as high as they're drawn from before, beside and behind
        th = np.linspace(0, 2 * np.pi, 97); low = (f.foot['front'] - w['crown']['front']) / f.s - .010; lim = {}
        for v in ('front', 'side', 'back'): d = np.where(f.m['crown ' + v][w['crown'][v] - 12:w['crown'][v] - 4].any(0))[0]; g = {'front': -1, 'back': 1, 'side': -1}[v]; lim[v] = sorted((g * (d[0] + 1 - f.c[v]) / f.s, g * (d[-1] - f.c[v]) / f.s))
        def high(v, h): x = np.clip(np.round(f.c[v] + {'front': -1, 'back': 1, 'side': -1}[v] * h * f.s).astype(int), 0, 1023); M = f.m['crown ' + v]; t = np.array([np.where(M[:, c])[0][0] if M[:, c].any() else w['crown'][v] - 8 for c in x]); return (f.foot[v] - t) / f.s
        x, z = ring(th, *lim['front'], *lim['side'], 2.1); nx, nz = -np.sin(th), -np.cos(th); top = np.where(np.abs(nz) > .72, np.where(nz > 0, high('front', x * .985), high('back', x * .985)), high('side', z * .985)); top = np.maximum(top, low + .03)
        for i, sc in enumerate((.97, .92)):
            P = np.stack([np.stack([(x - x.mean()) * sc * (1 + .05 * q) + x.mean(), low + (top - low) * q, (z - (z.max() + z.min()) / 2) * sc * (1 + .05 * q) + (z.max() + z.min()) / 2], 1) for q in np.linspace(0, 1, 7)]); parts.append(Part(P if i == 0 else P, (896, 640 + 80 * i, 128, 80), 'crown' if i == 0 else 'crown in'))
    # trunk, and coat or skirt under it
    low = next(q for q in np.arange(1.10, arm, .004) if f.run(q)[1] > f.run(1.2)[1] + .10 or f.run(q)[0] < f.run(1.2)[0] - .10) - .008; side = np.array(f.run(low - .015)); cap9 = abs(J['upperarm_l'][0]) - (.026 if f.body == 'male' else .010); ups = {}
    for e in (0, 1):   # the line of his shoulder, from his neck out
        g = -1 if e == 0 else 1; xs = np.arange(.04, cap9 + .05, .004); tops = []
        for x in xs: c = int(round(f.px('front', g * x, 0)[0])); r = np.where(f.m['front'][f.row('front', chin - .005):f.row('front', arm), c])[0]; tops.append(chin - .005 - (r[0] / f.s) if len(r) else arm)
        ups[e] = (xs, np.minimum.accumulate(gf(np.array(tops), 1.5)))
    def trunk(y):
        z0, z1 = f.deep(min(y, chin - .012)); x0, x1 = f.run(max(y, hem + .03)) if y > 1.05 else f.wide(max(y, hem + .03))
        if y > low:
            g = []
            for e in (0, 1): xs, t = ups[e]; reach = xs[np.where(t >= y)[0][-1]] if (t >= y).any() else .045; lim = np.interp(y, [low, low + .06], [abs(side[e]), max(abs(side[e]) * .9, min(cap9, abs(side[e]) + .02))]); g.append(min(reach, lim))
            x0, x1 = -g[0], g[1]
        return x0, x1, z0, z1
    yy = np.arange(hem, chin + .07, .004); T = np.array([trunk(y) for y in yy]); T = gf(T, 2.0, axis=0, mode='nearest'); nk = yy > chin - .03
    T[nk, 3] = np.minimum(T[nk, 3], np.interp(yy[nk], [chin - .03, chin + .01, chin + .06], [T[nk][0, 3], T[nk][0, 3] - .015, T[nk][0, 3] - .03])); nw = min(-f.run(chin - .012)[0], f.run(chin - .012)[1], .075); q9 = yy > chin - .015; T[q9, 0] = np.maximum(T[q9, 0], -nw * .93); T[q9, 1] = np.minimum(T[q9, 1], nw * .93); T[q9, 2] = np.maximum(T[q9, 2], -.085)
    if (k in faces.MARKS or k in faces.ARTS and os.environ.get('HEADS')) and not w.get('hood') and not w.get('tab'):   # the muscle from neck to shoulder: a slope that fills the corner between them, before and behind, not a post stood on a shelf
        g9 = sm((yy - arm - .005) / .03) * (1 - sm((yy - chin - .015) / .035)); S9 = gf(T, 8.0, axis=0, mode='nearest'); bulk = .010 * np.exp(-((yy - chin + .035) / .026) ** 2); T[:, 0] += (np.minimum(T[:, 0], S9[:, 0]) - bulk - T[:, 0]) * g9; T[:, 1] += (np.maximum(T[:, 1], S9[:, 1]) + bulk - T[:, 1]) * g9; T[:, 2] += (np.minimum(T[:, 2], S9[:, 2]) - bulk * .6 - T[:, 2]) * g9
    if w.get('hood'): T[yy > chin - .03, :] *= [.7, .7, .7, .7]
    waist = 1.13; rows = np.r_[np.linspace(hem, waist, 14 if skirt else 9)[:-1], np.linspace(waist, 1.34, 8)[:-1], np.linspace(1.34, chin + .062, 15)]; prof = lambda y: [np.interp(y, yy, T[:, q]) for q in range(4)]
    parts.append(Part(tube(rows, prof, 30, 2.4), (512, 0, 512, 512), 'trunk', ((0, hem + .05, (prof(hem)[2] + prof(hem)[3]) / 2), None)))
    # legs
    for e, g in ((0, -1), (1, 1)):
        jt = J['thigh_l'][0] * -g * -1; jx = g * abs(J['thigh_l'][0]); hide = hem if skirt else None
        if w.get('tab'): whole9 = f.m['front']; f.m['front'] = f.m['bare front']
        def leg(y):
            q = y if not hide else min(y, hide - .015); a, b = f.run(q, jx); q2 = q
            if a < 0 < b:   # both at once: his own half
                if g < 0: b = min(b, .012)
                else: a = max(a, -.012)
            z0, z1 = f.deep(q); return a, b, z0, z1
        topy = max(.90, min(hem + .06, 1.0)) if not hide else min(.93, hem + .35); lo = np.arange(.004, topy, .004); L = np.array([leg(y) for y in lo]); f.m['front'] = whole9 if w.get('tab') else f.m['front']; cut = hem - .01 if not skirt else hem - .02; under = lo > cut
        if under.any() and (~under).any(): base = L[~under][-1]; mid = np.array([(base[0] + base[1]) / 2, (base[0] + base[1]) / 2, (base[2] + base[3]) / 2, (base[2] + base[3]) / 2]); t = sm((lo[under] - cut + .03) / .10)[:, None]; L[under] = base + (mid + (base - mid) * .70 - base) * t
        L = gf(L, 1.6, axis=0, mode='nearest'); an = J['foot_l'][1] + .055; rows = np.r_[[.003, .016, .034, .055, .08, .105], np.linspace(.135, topy, 15)]; P = tube(rows, lambda y: [np.interp(y, lo, L[:, q]) for q in range(4)], 16, 2.3)
        if f.w.get('skirt') and f.w['hem'] < .30:   # a long robe: the boot shows under it, and nothing of the leg can come through it
            q9 = 1 - .55 * sm((P[..., 1] - f.w['hem'] - .03) / .12); m9 = (P.max(1, keepdims=True) + P.min(1, keepdims=True)) / 2; P[..., 0] = m9[..., 0] + (P[..., 0] - m9[..., 0]) * q9; P[..., 2] = m9[..., 2] + (P[..., 2] - m9[..., 2]) * q9
        parts.append(Part(P, (256 * e, 512, 256, 512), 'leg' + 'lr'[e], ((*[(P[0, :, q].min() + P[0, :, q].max()) / 2 for q in (0,)], .0, (P[0, :, 2].min() + P[0, :, 2].max()) / 2), None)))
    if w.get('tab'):   # the long cloth, before him and behind
        for kind, box in (('tabf', (896, 640, 128, 192)), ('tabb', (896, 832, 128, 128))):
            P = []; t9 = w['tab'] if isinstance(w['tab'], dict) else dict(low=716, wide=676, hw=(.128, .118)); low9, wide9 = (f.foot['front'] - t9['low']) / f.s, (f.foot['front'] - t9['wide']) / f.s
            for y in np.r_[np.linspace(low9, wide9, 4)[:-1], np.linspace(wide9, 1.02, 11)]:
                r9 = f.m['cloth'][int(np.clip(round(f.foot['side'] - max(y, wide9) * f.s), 0, 1023))]; d9 = np.where(r9)[0]; z = -((d9[0] if kind == 'tabf' else d9[-1]) - f.c['side']) / f.s; g = 1 if kind == 'tabf' else -1; hw = np.interp(y, [low9, wide9, 1.02], [.006, *t9['hw']]); xs = np.linspace(-hw, hw, 13) * -g; x9 = np.r_[xs, xs[-1], xs[6], xs[0], xs[0]]; z9 = np.r_[z - .30 * xs ** 2 * g, z - g * .012 - .30 * xs[-1] ** 2 * g, z - g * .012, z - g * .012 - .30 * xs[0] ** 2 * g, z - .30 * xs[0] ** 2 * g]; P.append(np.stack([x9, np.full_like(x9, y), z9], 1))
            parts.append(Part(np.array(P), box, kind))
    # arms, along x
    wr = abs(J['hand_l'][0])
    for e, g in ((0, -1), (1, 1)):
        xs = np.arange(cap9 - .06, wr + .03, .004); Y = []; clear = max(abs(side[e]) + .03, cap9)
        for x in xs: c = int(round(f.px('front', g * max(x, clear), 0)[0])); col = f.m['front'][:, c]; r = f.row('front', arm); u0 = r; d0 = r
        Y = []
        for x in xs:
            c = int(round(f.px('front', g * max(x, clear), 0)[0])); col = f.m['front'][:, c]; r = f.row('front', arm); d = np.where(col)[0]
            if not col[r]: r = d[np.argmin(abs(d - r))]
            u0 = d0 = r
            while col[u0 - 1]: u0 -= 1
            while col[d0 + 1]: d0 += 1
            Y.append(((f.foot['front'] - d0 - 1) / f.s, (f.foot['front'] - u0) / f.s))
        Y = gf(np.array(Y), 1.5, axis=0, mode='nearest'); nx = 17; X = np.linspace(xs[0], wr + .022, nx); th = np.linspace(0, 2 * np.pi, 15); P = []
        for i, x in enumerate(X):
            y0, y1 = [np.interp(x, xs, Y[:, q]) for q in (0, 1)]; ry = (y1 - y0) / 2; rz = min(ry * 1.02, .078); cz = np.interp(x, [abs(J[n][0]) for n in ('upperarm_l', 'lowerarm_l', 'hand_l')], [J[n][2] for n in ('upperarm_l', 'lowerarm_l', 'hand_l')]); t = np.clip((clear + .015 - x) / .11, 0, 1); e9 = np.sqrt(1 - (.80 * t) ** 2); ry *= e9; rz *= e9
            P.append(np.stack([np.full_like(th, g * x), (y0 + y1) / 2 - np.cos(th) * ry, cz + np.sin(th) * rz], 1))   # th 0 below, forward first
        parts.append(Part(np.array(P), (512 + 192 * e, 512, 192, 512), 'arm' + 'lr'[e], (None, None)))
    return f, parts
def cape(k):   # the shared cape, from his shoulders to his calves, in his own colour: (his figure, picture, mesh)
    f = Fig(k); J, ix = f.J, f.ix; im = cv2.imread(f'{R}generals/shared-pieces/01-cape/back.png', -1); m = im[..., 3] > 110; m = cv2.morphologyEx(m.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8)) > 0; xs = np.where(m.any(0))[0]; x0, x1 = xs[0] + 3, xs[-1] - 3; ys = np.where(m.any(1))[0]; h = ys[-1] - ys[0]; top9, long9 = f.w['chin'] - .075, 1.02; s9 = h / long9; mid = (x0 + x1) / 2
    hsv = cv2.cvtColor(im[..., :3], cv2.COLOR_BGR2HSV).astype(np.float32); own = cv2.cvtColor(f.im['tab front'][470:620, 480:545].astype(np.uint8), cv2.COLOR_BGR2HSV).reshape(-1, 3).astype(np.float32); own = np.median(own, 0); blue = sm((hsv[..., 1] - 70) / 40) * ((hsv[..., 0] > 95) & (hsv[..., 0] < 130)); ref = np.median(hsv[(blue > .9) & m], 0)
    to = np.stack([np.full(m.shape, own[0]), np.clip(hsv[..., 1] * own[1] / ref[1], 0, 255), np.clip(hsv[..., 2] * (own[2] / ref[2]) ** .85, 0, 255)], 2).astype(np.uint8); c = im[..., :3].astype(np.float32); c += (cv2.cvtColor(to, cv2.COLOR_HSV2BGR) - c) * cv2.GaussianBlur(blue.astype(np.float32), (0, 0), .8)[..., None]; c = bleed(np.dstack([c.astype(np.uint8), np.where(m, 255, 0).astype(np.uint8)])); T = np.zeros((512, 512, 3), np.uint8); w9 = x1 - x0 + 24; q = cv2.resize(c[ys[0] - 12:ys[-1] + 13, x0 - 12:x1 + 13], (256, 512), interpolation=cv2.INTER_AREA); T[:, :256] = q.clip(0, 255); T[:, 256:] = (q * .55).clip(0, 255)
    nu, nr = 19, 17; P = []; U = []
    back = lambda y: f.deep(np.clip(y, .95, f.w['chin'] - .03))[0]; by = np.arange(.4, 1.7, .01); bz = gf(np.minimum.accumulate(np.array([back(y) for y in by])[::-1])[::-1], 4)
    for r in np.linspace(0, 1, nr):
        for x in np.linspace(x0, x1, nu):
            col = np.where(m[:, int(round(x))])[0]; y = col[0] + (col[-1] - col[0]) * r; X = (x - mid) / s9 * (1.0 if f.body == 'male' else .92); Y = top9 - (y - ys[0]) / s9; z = np.interp(Y, by, bz) - .022 - np.interp(Y, [.4, 1.05, 1.35], [.10, .03, 0]) + .055 * sm((Y - top9 + .09) / .09) + min(.42 * X * X, .05); z += .012 * np.sin(X * 34 + Y * 2) * sm((1.3 - Y) / .3); P.append((X, Y, z)); U.append(((x - x0 + 12) / w9 * 256, (y - ys[0] + 12) / (h + 25) * 512))
    P = np.array(P); U = np.array(U); a = np.arange(nr * nu).reshape(nr, nu); g = np.stack([a[:-1, :-1], a[1:, :-1], a[1:, 1:], a[:-1, 1:]], 2).reshape(-1, 4); t = np.vstack([g[:, [0, 1, 2]], g[:, [0, 2, 3]]]); G = P.reshape(nr, nu, 3); n = np.cross(np.gradient(G, axis=0), np.gradient(G, axis=1)).reshape(-1, 3); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9; n *= -np.sign(n[:, 2].mean())
    e = np.cross(P[t[:, 1]] - P[t[:, 0]], P[t[:, 2]] - P[t[:, 0]])[:, 2].sum(); t = t if e < 0 else t[:, ::-1]; uv = lambda dx: np.stack([(U[:, 0] + dx) / 512, 1 - U[:, 1] / 512], 1); V = np.vstack([P, P + [0, 0, .006]]); NN = np.vstack([n, -n]); UV = np.vstack([uv(0), uv(256)]); I = np.vstack([t, t[:, ::-1] + len(P)]); W = np.zeros((len(V), 65)); Y = V[:, 1]; X = V[:, 0]; hip = J['thigh_l'][1]; a1 = sm((Y - 1.16) / .16); dn = sm((hip - .02 - Y) / .45) * .45; rt = sm(X / .3 + .5); W[:, ix['spine_03']] = a1; W[:, ix['pelvis']] = (1 - a1) * (1 - dn); W[:, ix['thigh_l']] = dn * (1 - rt); W[:, ix['thigh_r']] = dn * rt; return f, T, (V, NN, UV, I, *four(W))
def helm(k, v):   # the Lumins' helmet, over his own head (v: his points), moving with it alone
    import helmet
    f = Fig(k); c = f.w['chin']; h = v[(v[:, 1] > c + .06) & (np.abs(v[:, 0]) < .14)]; T, V, NN, UV, I = helmet.make(f'{R}generals/shared-pieces/02-helmet', h[:, 1].max(), (h[:, 2].min() + h[:, 2].max()) / 2 - .8 * max(0, np.ptp(h[:, 2]) - .258)); e = np.cross(V[I[:, 1]] - V[I[:, 0]], V[I[:, 2]] - V[I[:, 0]]); W = np.zeros((len(V), 65)); W[:, f.ix['Head']] = 1
    return f, T, (V, NN, UV, I, *four(W))
def normals(P):
    a = np.gradient(P, axis=0); b = np.empty_like(P); b[:, 1:-1] = P[:, 2:] - P[:, :-2]; b[:, 0] = b[:, -1] = P[:, 1] - P[:, -2]; n = np.cross(a, b); n /= np.linalg.norm(n, axis=2, keepdims=True) + 1e-9; c = P.mean((0, 1)); s_ = np.sign((n * (P - P.mean(1, keepdims=True))).sum()); return n * s_
def paint(f, p):   # the part's own picture: every point of it seen in his pictures, the nearest-facing most
    x0, y0, w, h = p.box; P = p.P; nr, nu = P.shape[:2]; r, c = np.meshgrid((h - .5 - np.arange(h)) / (h - 1.) * (nr - 1), (np.arange(w) + .5) / w * (nu - 1), indexing='ij'); r = np.clip(r, 0, nr - 1); Q = np.stack([map_coordinates(P[..., q], [r, c], order=1) for q in range(3)], 2); G = normals(P); G = np.stack([map_coordinates(cv2.GaussianBlur(G, (3, 3), 0)[..., q] if p.kind == 'head' else G[..., q], [r, c], order=1) for q in range(3)], 2)
    if p.kind.startswith('tab'): return f.look('tab front' if p.kind == 'tabf' else 'tab back', np.clip(Q[..., 0], -.121 if f.w['tab'] == 1 else -.135, .121 if f.w['tab'] == 1 else .135), Q[..., 1]) * (.62 + .38 * (np.sign(G[..., 2]) == (1 if p.kind == 'tabf' else -1)))[..., None]
    if p.kind == 'mane':   # all of it from behind and the side, where there's nothing but hair
        X, Y, Z = Q[..., 0], Q[..., 1], Q[..., 2]; a = sm(np.abs(G[..., 0]) * 2.2 - .7)[..., None]; out = (G[..., 2] * (Z + .03) + G[..., 0] * X > -.002)[..., None]; hb = np.interp(Y, [1.13, 1.25, 1.5, 1.66], [.02, .07, .07, .075]); return (f.look('back', np.clip(X * .62, -hb, hb), np.clip(Y, 1.17, 1.60)) * (1 - a) + f.look('side', np.clip(Z, -.16, -.075) if True else Z, np.clip(Y, 1.20, 1.62)) * a) * np.where(out, 1., .7)
    if p.kind.startswith('fin'): v = p.kind[4:]; return f.look(f'fin{v}', Q[..., 2] if v.endswith('side') else Q[..., 0], Q[..., 1])
    if p.kind.startswith('crown'): a9 = np.abs(G[..., 2]) > .62; c9 = np.where(a9[..., None], np.where((G[..., 2] > 0)[..., None], f.look('crown front', Q[..., 0] * .97, Q[..., 1]), f.look('crown back', Q[..., 0] * .97, Q[..., 1])), f.look('crown side', Q[..., 2] * .97, Q[..., 1])); return c9 * (1. if p.kind == 'crown' else .55)
    X, Y, Z = Q[..., 0], Q[..., 1], Q[..., 2]; k = 5.0; ff = sm(G[..., 2] * 3 + .5) * .004; wf = np.maximum(G[..., 2], 0) ** k + ff; wb = np.maximum(-G[..., 2], 0) ** k + .004 - ff; ws = np.abs(G[..., 0]) ** k * 1.1
    if p.kind.startswith('arm'):
        ws[:] = 0; wf = sm(G[..., 2] * 1.6 + .5); wb = 1 - wf; mid = P[..., 1].mean(1); mid = np.interp(r[:, 0], np.arange(nr), (P[..., 1].min(1) + P[..., 1].max(1)) / 2)[:, None]; hf = np.interp(r[:, 0], np.arange(nr), (P[..., 1].max(1) - P[..., 1].min(1)) / 2)[:, None]; Y = mid + np.clip((Y - mid) * .93, -hf + .020, hf - .020)
    elif p.kind == 'trunk': J = f.J; ws *= 1 - np.exp(-((Y - J['upperarm_l'][1]) / .075) ** 4) * (np.abs(X) > .06); lop = f.w.get('lop'); ws *= 1 - .97 * (sm((Y - lop[0]) / .02) * sm((lop[1] - Y) / .02) * (X > 0) if lop else 0); lop = f.w.get('lopr'); ws *= 1 - .97 * (sm((Y - lop[0]) / .02) * sm((lop[1] - Y) / .02) if lop else 0)
    elif p.kind == 'bun':
        ws *= .4
        if f.w.get('tab'): wf = wf * 0; wb = wb + .05; ws = ws * 2
    if p.kind == 'trunk': z9 = np.interp(r[:, 0], np.arange(nr), (P[..., 2].max(1) + P[..., 2].min(1)) / 2)[:, None]; h9 = np.interp(r[:, 0], np.arange(nr), (P[..., 2].max(1) - P[..., 2].min(1)) / 2)[:, None]; ws *= 1 - sm((Z - z9 - .12 * h9) / (.22 * h9)) * sm((1.20 - Y) / .05)   # (an apron's edge comes from the front)
    if p.kind.startswith('leg'): Y = np.minimum(Y, f.w['hem'] - (.012 if f.w.get('skirt') else f.w.get('bare', .05)))   # (nothing of the coat over them)
    if p.kind == 'head': zf = np.interp(r[:, 0], np.arange(nr), P[..., 2].max(1))[:, None]; eye = sm((Y - f.w['chin'] - .08) / .02) * sm((f.w['chin'] + (.24 if f.k in ('boy', 'girl') else .165) - Y) / .02); ws *= 3.5 * sm((zf - .024 - .021 * eye - Z) / .024)   # (his side view has an eye of its own: it's kept to behind the temples)
    cx = (P[..., 0].min(1) + P[..., 0].max(1)) / 2; half = (P[..., 0].max(1) - P[..., 0].min(1)) / 2; cz = (P[..., 2].min(1) + P[..., 2].max(1)) / 2; hz = (P[..., 2].max(1) - P[..., 2].min(1)) / 2; g = lambda q: np.interp(r[:, 0], np.arange(nr), q)[:, None]
    ins = 0 if p.kind.startswith('arm') else .016 + .006 * sm((Y - f.w['chin'] - .07) / .03) * sm((f.w['chin'] + .19 - Y) / .03) * (f.k not in ('boy', 'girl')) if p.kind == 'head' and not f.w.get('hood') else .010 + (.022 * sm((1.20 - Y) / .06) if p.kind == 'trunk' else 0); Xf = np.clip(X, g(cx) - g(half) + ins, g(cx) + g(half) - ins); Zs = np.clip(Z, g(cz) - g(hz) + ins, g(cz) + g(hz) - ins); b9 = 'bare ' if p.kind.startswith('leg') and f.w.get('tab') else ''; Zs = np.where((Y > 1.06) & (p.kind in ('head', 'trunk')), np.minimum(Zs, f.w['veil']), Zs) if 'veil' in f.w else Zs   # (nothing of his beard or face on the side of his hood)
    if 'mane' in f.w and p.kind == 'trunk': Xf = np.where((Y > 1.41) & (np.abs(Xf) < .125), np.clip(Xf, *((-.036, .036) if f.k in faces.ARTS and os.environ.get('HEADS') else (-.060, .060))), Xf)   # (her skin, where her own hair was drawn over it)
    F, S, B = f.look(b9 + 'front', Xf, Y), f.look('side', Zs, Y), f.look(b9 + 'back', Xf, Y); t = wf + wb + ws + 1e-6
    if p.kind.startswith('leg'): inner = (np.sign(X - g(cx)) != (-1 if p.kind[-1] == 'l' else 1))[..., None]; S = np.where(inner, S * .78, S)
    C = (F * wf[..., None] + S * ws[..., None] + B * wb[..., None]) / t[..., None]
    if f.k in ('elara', 'matthew', 'tobias', 'madison') and p.kind == 'trunk' and os.environ.get('HEADS'):   # her neck and shoulders the same skin as her large picture
        w9 = faces.ARTS[f.k]; ch = w9.get('at', f.w['chin']); pic = lambda v: cv2.GaussianBlur(headwear.read(os.environ['HEADS'], f'{f.k}-{v}'), (0, 0), 3).astype(np.float32); low = 1230 if f.k == 'madison' else 1330; row = np.clip(w9['chin'] + (ch - Y) * w9['k'], w9['chin'] + 70 + 95 * sm((np.abs(X) - .035) / .02), low); m9 = headwear.figure(headwear.read(os.environ['HEADS'], f'{f.k}-front')); h9 = np.array([min(w9['cx'] - np.where(z)[0][0], np.where(z)[0][-1] - w9['cx']) if z.any() else 200 for z in m9], float); hw9 = np.minimum(np.interp(row, np.arange(len(h9)), gf(h9, 5)) - 62, 165 if f.k == 'madison' else 400); fr = headwear.at(pic('front'), w9['cx'] - np.clip(X * w9['k'], -hw9, hw9), row)
        if f.k == 'madison' and np.any(Y > 1.2): hb = (C[..., 1] > C[..., 2] * .5) & (C[..., 0] < C[..., 2] * .62) & (G[..., 2] < .35); pk = np.median(C[(C[..., 1] < C[..., 2] * .5) & (Y > 1.0)], 0); hb = cv2.GaussianBlur(cv2.dilate(hb.astype(np.uint8), np.ones((7, 7), np.uint8)).astype(np.float32), (0, 0), 1.5)[..., None]; up = sm((Y - 1.425) / .012)[..., None]; C = C * (1 - hb) + up * hb * np.array([165, 190, 238.]) + (1 - up) * pk * (.80 + .10 * np.sin(X * 90)[..., None]) * hb   # (the back of her dress, where her old hair was painted down it)
        red = C[..., 2] + 1e-3; q = sm((C[..., 1] / red - .60) / .07) * sm((.95 - C[..., 1] / red) / .05) * sm((C[..., 0] / red - .42) / .10) * sm((red - 150) / 35) * sm((Y - ch + .19) / .03); b9 = lambda a: cv2.GaussianBlur(a.astype(np.float32), (0, 0), 14); soft = b9(C * q[..., None]) / (b9(q)[..., None] + 1e-3); C = C * (1 - q[..., None]) + np.clip(C / np.maximum(soft, 1) * fr, 0, 255) * q[..., None]
    if p.kind == 'trunk' and f.k in faces.ARTS and not f.w.get('tab') and os.environ.get('HEADS'):   # no hand painted on his side, where his own hung before it in the picture
        red = C[..., 2] + 1e-3; q = (C[..., 1] / red > .58) & (C[..., 1] / red < 1.0) & (C[..., 0] / red > .42) & (red > 140) & (Y > 1.02) & (Y < (1.43 if f.body == 'male' else 1.385)) & (np.abs(X) > .09) & (np.abs(G[..., 0]) > (.35 if f.body == 'male' else .5 if f.k == 'madison' else .9)); q = cv2.dilate(q.astype(np.uint8), np.ones((11, 11) if f.k == 'elara' else (19, 19), np.uint8)); C = cv2.inpaint(np.clip(C, 0, 255).astype(np.uint8), q, 5, cv2.INPAINT_TELEA).astype(np.float32)
    if f.k == 'eldan' and p.kind == 'trunk' and os.environ.get('HEADS'):   # his beard's a piece of its own: what was painted of it on his cloak is cloak again
        q = ((C[..., 2] > C[..., 1] * .88) & (C.max(2) > 55) & (Y > .90)).astype(np.uint8); q = cv2.dilate(q, np.ones((9, 9), np.uint8)); C = cv2.inpaint(np.clip(C, 0, 255).astype(np.uint8), q, 5, cv2.INPAINT_TELEA).astype(np.float32)
    if 'veil' in f.w and p.kind == 'head':   # the flaps of his hood are hood, though his ears and beard are drawn just there
        q = sm((np.abs(X) - .082) / .012) * sm((C[..., 2] - C[..., 1] * .98) / 14); gr = C[(C[..., 1] > C[..., 2] * 1.25) & (C[..., 1] > 50)]; G = np.median(gr, 0) * (.72 + .28 * sm((np.abs(X) - .08) / .06))[..., None]; C = C * (1 - q)[..., None] + G * q[..., None]
    return C
def weights(f, p, V):
    ix, J = f.ix, f.J; n = len(V); W = np.zeros((n, 65)); X, Y, Z = V.T; add = lambda b, w: W.__setitem__((slice(None), ix[b]), W[:, ix[b]] + w)
    def ladder(v, stops):   # (bone, from where) going up, eased across each joint
        for i, (b, at, e) in enumerate(stops): lo = 1 if i == 0 else sm((v - at) / (2 * e) + .5); hi = 0 if i == len(stops) - 1 else sm((v - stops[i + 1][1]) / (2 * stops[i + 1][2]) + .5); add(b, lo * (1 - hi) if i else 1 - hi)
    if p.kind in ('head', 'bun') or p.kind.startswith(('fin', 'crown')): add('Head', 1.); return W
    if p.kind == 'mane': q = sm((Y - 1.36) / .20); add('Head', q); add('spine_03', 1 - q); return W
    if p.kind.startswith('tab'):
        dn = sm((J['thigh_l'][1] + .02 - Y) / .42) * .92; right = sm(X / .22 + .5); add('pelvis', 1 - dn); add('thigh_l', dn * (1 - right)); add('thigh_r', dn * right); return W
    if p.kind == 'trunk':
        top = f.w['chin']; ladder(Y, [('pelvis', 0, .05), ('spine_01', J['spine_01'][1], .05), ('spine_02', J['spine_02'][1], .05), ('spine_03', J['spine_03'][1], .05), ('neck_01', J['neck_01'][1] + .005, .035), ('Head', top - .005, .03)])
        q = sm((np.abs(X) - (abs(J['upperarm_l'][0]) - .075)) / .10) * sm((Y - J['upperarm_l'][1] + .13) / .10) * .72; W *= (1 - q)[:, None]
        for e, g in (('l', -1), ('r', 1)): add('upperarm_' + e, q * (X * g > 0) * .6); add('clavicle_' + e, q * (X * g > 0) * .4)
        hip, knee = J['thigh_l'][1], J['calf_l'][1]; dn = sm((hip + (.03 if f.w.get('skirt') else .08) - Y) / (.62 if f.w.get('skirt') else .20)) * (.86 if f.w.get('skirt') else .88); wide = .13 if f.w.get('skirt') else .06; right = sm(X / (2 * wide) + .5); kn = sm((knee - .02 - Y) / .30) * .55; W *= (1 - dn)[:, None]
        for e, r in (('l', 1 - right), ('r', right)): add('thigh_' + e, dn * r * (1 - kn)); add('calf_' + e, dn * r * kn)
    elif p.kind.startswith('leg'):
        e = p.kind[-1]; ladder(Y, [('foot_' + e, 0, .02), ('calf_' + e, J['foot_l'][1] + .03, .035), ('thigh_' + e, J['calf_l'][1], .055), ('pelvis', J['thigh_l'][1] + .02, .06)]); b = W[:, ix['foot_' + e]] * sm((Z - J['ball_l'][2]) / .05 + .5); W[:, ix['foot_' + e]] -= b; add('ball_' + e, b)
    else:
        e = p.kind[-1]; ladder(np.abs(X), [('clavicle_' + e, 0, .03), ('upperarm_' + e, abs(J['upperarm_l'][0]) - .01, .035), ('lowerarm_' + e, abs(J['lowerarm_l'][0]), .045), ('hand_' + e, abs(J['hand_l'][0]), .025)])
    return W
def four(W): i = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, i, 1); w[w < .01] = 0; return i.astype(np.int32), (w / w.sum(1, keepdims=True)).astype(np.float32)
def wear(k, art, folder, head, extra, put, f):   # what goes on a large painted head, or hangs from it; its pictures go in the corner of the big one that's spare
    def add(g, x, y, w, h, im=None, ease=None, pad=1.):
        v, n, uv, t = g; W = np.zeros((len(v), 65)); q = ease(v) if ease else np.ones(len(v)); W[:, f.ix['Head']] = q; W[:, f.ix['spine_03']] = 1 - q; put(v, n, np.stack([(x + pad + uv[:, 0] * (w - 2 * pad)) / (2 * N), 1 - (y + pad + uv[:, 1] * (h - 2 * pad)) / (2 * N)], 1), t, *four(W)); im is None or extra.append((x, y, im))
    if k == 'eldan':
        bd = faces.Art(folder, 'eldan-beard', 0); bd.cs = art.cs; *g, im = headwear.beard(bd, 256, 420, [(600, 560), (760, 570), (900, 558), (1000, 512), (1090, 490), (1190, 440), (1320, 350), (1400, 250)], lambda x: np.interp(x, [90, 170, 260], [775, 785, 800]), (930, 3.4), lambda y: np.array([f.deep(q)[1] for q in np.atleast_1d(y)])); add(g, 1792, 1280, 256, 420, im, lambda v: 1 - sm((art.chin - .02 - v[:, 1]) / .14))
        o, ins, a, b, c = headwear.hood(art, folder, k, 256, 284, 30, [(55, 560), (80, 400), (102, 308), (140, 360), (200, 420), (300, 490), (400, 540), (500, 570), (600, 585), (700, 588), (800, 580), (900, 550), (1008, 505)], [(105, 0), (130, 100), (200, 165), (300, 235), (400, 295), (500, 340), (600, 385), (700, 420), (780, 425), (860, 405), (920, 370), (985, 340)]); add(o, 1792, 1700, 256, 284, a); add(ins[0], 1792, 1984, 256, 30, b, pad=2)
        for g, *_ in ins[1:]: add(g, 1792, 2014, 256, 30, c, pad=2)
    if k in headwear.HATS: g, im = headwear.hat(art, folder, k, head, 256, 300); add(g, 1792, 1280, 256, 300, im)
    if k == 'karl': (o, i9), im = headwear.crown(art, folder, k, head, 256, 110, ((270, 350), (891, 440))); add(o, 1792, 1280, 256, 110, im); add(i9, 1792, 1400, 256, 110, im * .5)
    if k == 'madison':
        r, c = headwear.rc(256, 512); m = art.tm; row = np.interp(r, [0, .05, .08, 1], [738, 772, 800, 1440]); px = art.w['cx'] + np.interp(row, [738, 760, 800, 1150, 1440], [40, 46, 60, 150, 168]) * .93 * np.where(c < .5, 1 - 4 * c, 4 * c - 3); extra.append((1792, 1280, headwear.at(art.im['back'], px, row) * np.where(c < .5, 1., .7)[..., None]))
        (o, i9), im = headwear.crown(art, folder, k, head, 256, 110, ((215, 226), (885, 386))); add(o, 1792, 1800, 256, 110, im); add(i9, 1792, 1920, 256, 110, im * .5)
def build(k):
    f, parts = make(k); big = None; extra = []; T = np.zeros((N, N, 3), np.float32); V, NN, U, I, JI, JW = [], [], [], [], [], []; at = 0
    def put(v, n, uv, t, ji, jw): nonlocal at; V.append(v); NN.append(n); U.append(uv); I.append(t + at); JI.append(ji); JW.append(jw); at += len(v)
    for p in parts:
        if p.kind.startswith('crown') and k == 'karl' and os.environ.get('HEADS'): continue   # (so's the crown)
        if p.kind == 'bun' and k in faces.ARTS and os.environ.get('HEADS'): continue   # (it's in the large picture)
        large = os.environ.get('HEADS') if k in faces.ARTS else None
        if p.kind == 'head' and large:   # he has a head painted large: the whole picture is made twice the size for it
            art = faces.Art(large, k, f.w['chin']); v, n, uv, t, im = faces.head(k, f.body, HEADS[f.body], EYES[f.body], f, f.outline, art); big = im; put(v, n, np.stack([(uv[:, 0] + .5) / (2 * N), 1 - (uv[:, 1] + .5) / (2 * N)], 1), t, *four(weights(f, p, v)))
            hv9 = v; wear(k, art, large, v, extra, put, f)
            if art.w.get('tail', {}).get('hang', 1) and 'tail' in art.w:
                P, n, ti = faces.tail(art); nr, nu = P.shape[:2]; c, r = np.meshgrid(np.arange(nu) / (nu - 1), np.arange(nr) / (nr - 1)); uv = np.stack([(924 + c * 97) / (2 * N), 1 - (2 + r * 400) / (2 * N)], 2); round_ = 'deep' in art.w.get('tail', {}); uv = np.stack([(1793 + c * 253) / (2 * N), 1 - (1921 + r * 125) / (2 * N)], 2) if round_ else uv
                big[:404, 922:1024] = cv2.resize(ti, (102, 404), interpolation=cv2.INTER_CUBIC); round_ and extra.append((1792, 1920, cv2.resize(ti, (256, 128), interpolation=cv2.INTER_AREA)))
                a = np.arange(nr * nu).reshape(nr, nu); q = np.stack([a[:-1, :-1], a[1:, :-1], a[1:, 1:], a[:-1, 1:]], 2).reshape(-1, 4); t = np.vstack([q[:, [0, 1, 2]], q[:, [0, 2, 3]]]); V9 = P.reshape(-1, 3); n9 = n.reshape(-1, 3); g = np.cross(V9[t[:, 1]] - V9[t[:, 0]], V9[t[:, 2]] - V9[t[:, 0]]); t = t if (g * n9[t[:, 0]]).sum() > 0 else t[:, ::-1]; put(V9, n9, uv.reshape(-1, 2), t, *four(weights(f, p, V9)))
            continue
        if p.kind == 'head' and k in faces.MARKS: v, n, uv, t, im = faces.head(k, f.body, HEADS[f.body], EYES[f.body], f, f.outline); T[:512, :512] = im; put(v, n, np.stack([(uv[:, 0] + .5) / N, 1 - (uv[:, 1] + .5) / N], 1), t, *four(weights(f, p, v))); continue
        x0, y0, w, h = p.box; T[y0:y0 + h, x0:x0 + w] = paint(f, p); P = p.P; nr, nu = P.shape[:2]; n = normals(P); c, r = np.meshgrid(np.arange(nu) / (nu - 1), np.arange(nr) / (nr - 1)); pad = .6; uv = np.stack([(x0 + pad + c * (w - 2 * pad)) / N, 1 - (y0 + h - pad - r * (h - 2 * pad)) / N], 2); a = np.arange(nr * nu).reshape(nr, nu); q = np.stack([a[:-1, :-1], a[1:, :-1], a[1:, 1:], a[:-1, 1:]], 2).reshape(-1, 4); t = np.vstack([q[:, [0, 1, 2]], q[:, [0, 2, 3]]]); v = P.reshape(-1, 3); nv = n.reshape(-1, 3); g = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]])
        if (g * nv[t[:, 0]]).sum() < 0: t = t[:, ::-1]
        if p.kind == 'crown in': t = t[:, ::-1]; nv = -nv
        put(v, nv, uv.reshape(-1, 2), t, *four(weights(f, p, v)))
        for end, i in ((p.close[0], 0), (p.close[1], nr - 1)):   # closed over at its end
            if end is None: continue
            ringv = P[i]; vv = np.vstack([ringv, [end]]); up = -1. if i == 0 else 1.; nn = np.tile([[0, up, 0]], (len(vv), 1)).astype(float); uu = np.vstack([uv[i] + [0, (.002 if i == 0 else -.002)], [[uv[i][nu // 4, 0], uv[i][0, 1]]]]); tt = np.array([[j, j + 1, len(vv) - 1] for j in range(nu - 1)]); g = np.cross(vv[tt[:, 1]] - vv[tt[:, 0]], vv[tt[:, 2]] - vv[tt[:, 0]])
            if g[:, 1].sum() * up < 0: tt = tt[:, ::-1]
            ww = weights(f, p, vv)
            if p.kind == 'trunk': ww[-1] = 0; ww[-1, f.ix['pelvis']] = .4; ww[-1, f.ix['thigh_l']] = ww[-1, f.ix['thigh_r']] = .3
            put(vv, nn, uu, tt, *four(ww))
    # hands: the villagers' own; lit from above, darker beneath
    hv, hn, ht, hj, hw = HANDS[f.body]; wx = abs(f.J['hand_l'][0]); m = f.m['front']; col = []
    for g in (-1, 1): 
        for x in (np.linspace(wx + .035, wx + .11, 14) if f.w.get('hood') or f.w.get('tab') or k in ('merchant', 'old-man', 'brother') else np.linspace(wx - .10, wx - .02, 14)): c = int(round(f.px('front', g * x, 0)[0])); r = np.where(m[:, c])[0]; r = r[(r > r.min() + 5) & (r < r.max() - 5)]; col += [f.im['front'][q, c] for q in r]
    skin = np.median(np.array(col), 0) if col else np.array([140, 170, 225.]); x0, y0, w, h = 896, 512, 128, 128; g = np.linspace(1.04, .66, h)[:, None, None]; T[y0:y0 + h, x0:x0 + w] = np.clip(skin * g, 0, 255); uv = np.stack([np.full(len(hv), (x0 + w / 2) / N), 1 - (y0 + h / 2 - hn[:, 1] * (h / 2 - 4)) / N], 1)
    lower = np.abs(hv[:, 0]) < wx + .012; g9 = np.cross(hv[ht[:, 1]] - hv[ht[:, 0]], hv[ht[:, 2]] - hv[ht[:, 0]]); put(hv, hn, uv, ht if (g9 * hn[ht[:, 0]]).sum() > 0 else ht[:, ::-1], hj.astype(np.int32), hw.astype(np.float32))
    if big is not None:
        T = cv2.resize(T, (2 * N, 2 * N), interpolation=cv2.INTER_CUBIC); T[:N, :N] = big
        for x, y, im in extra: T[y:y + im.shape[0], x:x + im.shape[1]] = np.clip(im, 0, 255)
    out = tuple(np.vstack(q) for q in (V, NN, U, I, JI, JW)); print(k, f.body, 'px/m %.0f' % f.s, 'high %.2f' % f.top, len(out[3]), 'triangles'); return f, np.clip(T, 0, 255).astype(np.uint8), out
# ---- the same person dyed another way, so a village isn't all brothers and sisters: hair and skin tones, and the cloth's hue
TAN, BROWN, DEEP = (.74, .82, .90), (.55, .64, .74), (.40, .48, .58)   # b, g, r
DYE = {   # hair: (hue or None, saturation x, value x); cloth: [(hue from, to, least saturation, new hue or None, saturation x, value x)]
 'working-man': [dict(hair=(None, .6, .45), skin=TAN, cloth=[(10, 28, 0, 104, 1.1, .72)]), dict(hair=(17, .9, 1.55), cloth=[(10, 28, 0, 45, 1.0, .70)]), dict(hair=(None, .4, .32), skin=BROWN, cloth=[(10, 28, 0, 12, 2.0, .74)])],
 'craftsman': [dict(hair=(None, .5, .5), skin=BROWN, cloth=[(0, 9, 165, 100, .55, .75)]), dict(hair=(13, .8, 1.3), cloth=[(0, 9, 165, 40, .55, .72)])],
 'innkeeper-man': [dict(hair=(None, .15, 1.4), cloth=[(170, 180, 90, 105, .8, .9), (0, 4, 150, 105, .8, .9)])],
 'merchant': [dict(hair=(None, .5, .5), skin=BROWN, cloth=[(82, 105, 70, 175, 1., 1.1)]), dict(hair=(12, .9, 1.35), cloth=[(82, 105, 70, 135, .7, .95)]), dict(skin=TAN, cloth=[(82, 105, 70, 15, 1., 1.35)])],
 'old-man': [dict(cut=.42, skin=BROWN, cloth=[(13, 42, 12, 105, 1.5, .85)]), dict(cut=.42, skin=TAN, cloth=[(13, 42, 12, 8, 1.7, .85)])],
 'brother': [dict(hair=(None, .14, 1.9)), dict(hair=(None, .5, .5), skin=BROWN), dict(hair=(17, .9, 2.2))],
 'boy': [dict(cut=.42, hair=(None, .5, .42), skin=BROWN, cloth=[(13, 30, 80, 98, .6, .8)]), dict(cut=.42, hair=(18, .9, 1.45), cloth=[(13, 30, 80, 48, .7, .75)])],
 'working-woman': [dict(hair=(10, .62, .42), skin=TAN, cloth=[(98, 118, 50, 52, .75, .85)]), dict(hair=(17, .62, 1.1), cloth=[(98, 118, 50, 172, .8, .95)]), dict(hair=(10, .4, .24), skin=BROWN, cloth=[(98, 118, 50, 14, 1.1, 1.05)])],
 'innkeeper-woman': [dict(skin=TAN, cloth=[(170, 180, 120, 110, .8, 1.), (0, 3, 150, 110, .8, 1.)])],
 'old-woman': [dict(skin=BROWN, cloth=[(140, 172, 60, 105, .8, 1.1)]), dict(cloth=[(140, 172, 60, 50, .8, 1.)])],
 'girl': [dict(braids=1, hair=(10, .6, .40), skin=TAN, cloth=[(98, 122, 45, 170, .8, 1.05)]), dict(braids=1, hair=(17, .62, 1.12), cloth=[(98, 122, 45, 48, .8, .95)]), dict(braids=1, hair=(10, .4, .24), skin=BROWN, cloth=[(98, 122, 45, 22, 1.2, 1.15)])],
 'town-guard-man': [dict(skin=BROWN), dict(skin=TAN)], 'town-guard-woman': [dict(skin=TAN)]}
def dyed(T, d):
    I = T.astype(np.float32); H, S, V = [q.astype(float) for q in cv2.split(cv2.cvtColor(T, cv2.COLOR_BGR2HSV))]; band = lambda q, a, b, e: sm((q - a) / e + 1) * sm((b - q) / e + 1); yy, xx = np.mgrid[:N, :N]; head = (yy < 512) & (xx < 512); buns = (xx >= 896) & (yy >= 640); arms = (yy >= 512) & (xx >= 512) & (xx < 896); neck = (yy < 72) & (xx >= 512); hands = (xx >= 896) & (yy >= 512) & (yy < 640)
    flesh = np.maximum(band(H, 2, 19, 2), band(H, 176, 180, 2)) * band(S, 45, 150, 14) * sm((V - 105) / 60); bare = flesh * (head | neck | arms * (d.get('sleeve', 1))); bare = np.where(hands, 1., bare)
    cl = np.zeros((N, N)); out = I.copy()
    for a, b, s0, h1, sx, vx in d.get('cloth', []):
        m = band(H, a, b, 2) * (sm((S - s0) / 25 + .5) if s0 else band(S, 10, 128, 10) * sm((V - 70) / 40)) * ~head * ~hands * ~buns * ~((yy >= 512) & (xx < 512))
        if s0 == 0: m = m * (1 - sm((yy - 512 + 1) / 1.) * (xx < 512)) * (1 - neck) * np.where(arms, sm((yy - 512 - (512 * .52)) / 20), 1)   # undyed cloth is nearly his skin's colour: his sleeves only, and not his legs
        if 'cut' in d: m = m * np.where(arms, sm((yy - 512 - 512 * d['cut']) / 20), 1) * (1 - neck * flesh)   # (his forearms are nearly the cloth's hue)
        m = cv2.GaussianBlur(m, (0, 0), 1.); q = cv2.cvtColor(np.stack([np.full_like(H, h1 if h1 is not None else 0) if h1 is not None else H, np.clip(S * sx, 0, 255), np.clip(V * vx, 0, 255)], -1).astype(np.uint8), cv2.COLOR_HSV2BGR).astype(np.float32); out += (q - out) * m[..., None]
    if 'hair' in d: h1, sx, vx = d['hair']; m = cv2.GaussianBlur(((head | buns) * (1 - sm(flesh * 2.5)) * band(H, 0, 26, 3) * sm((S - 40) / 40)).astype(float), (0, 0), 1.); m = m * (1 - (np.abs(xx - 256) < 60) * (yy > 232) * (yy < 330) * head * (d.get('braids') is None)); m = np.maximum(m, cv2.GaussianBlur((band(H, 2, 13, 2) * sm((S - 150) / 25) * ((yy > 40) & (yy < 235) & (xx >= 512) & ~arms & ~buns)).astype(float), (0, 0), 1.) if d.get('braids') else 0); q = cv2.cvtColor(np.stack([H if h1 is None else np.full_like(H, h1), np.clip(S * sx, 0, 255), 255 * (1 - np.exp(-V * vx / 255 * 1.25)) / (1 - np.exp(-1.25)) if vx > 1 else V * vx], -1).clip(0, 255).astype(np.uint8), cv2.COLOR_HSV2BGR).astype(np.float32); out += (q - out) * m[..., None]
    if 'skin' in d: m = cv2.GaussianBlur(bare.astype(float), (0, 0), 1.5)[..., None]; out *= 1 + (np.array(d['skin']) - 1) * m
    return np.clip(out, 0, 255).astype(np.uint8)
if __name__ == '__main__':
    was = []   # what the file has already is kept, but for those made again now
    if ONLY and os.path.exists(A + 'painted.bytes'):
        b = open(A + 'painted.bytes', 'rb').read(); o = 8
        for _ in range(struct.unpack_from('<i', b, 4)[0]): a = o; n = b[o]; nm = b[o + 1:o + 1 + n].decode(); o += 1 + n; o += 1 + b[o]; nv, nt, nb = struct.unpack_from('<iii', b, o); o += 12 + nv * (12 + 12 + 8 + 4 + 16) + nt * 12 + nb * 64; was.append((nm, b[a:o]))
    made = {k: build(k) for k in WHO if not ONLY or k in ONLY}
    for k in [q for q in made if q.startswith('lumin-')]: made['cape-' + k[6:]] = cape(k); made['helm-' + k[6:]] = helm(k, made[k][2][0])
    was = [q for q in was if q[0] not in made]
    with open(A + 'painted.bytes', 'wb') as o:
        o.write(b'LUPF' + struct.pack('<i', len(was) + len(made))); [o.write(q[1]) for q in was]
        for k, (f, T, (v, n, uv, t, ji, jw)) in made.items():
            cv2.imwrite(f'{A}painted_{k}.jpg', T, [cv2.IMWRITE_JPEG_QUALITY, 90]); [cv2.imwrite(f'{A}painted_{k}_{i + 2}.jpg', dyed(T, d), [cv2.IMWRITE_JPEG_QUALITY, 88]) for i, d in enumerate(DYE.get(k, []))]; nm, b = k.encode(), f.body.encode(); bind = np.array([np.linalg.inv(M).T.ravel() for M in WM[f.body]], np.float32); o.write(struct.pack('<B', len(nm)) + nm + struct.pack('<B', len(b)) + b + struct.pack('<iii', len(v), len(t), len(bind)))
            for q, ty in ((v, np.float32), (n, np.float32), (uv, np.float32), (t, np.int32), (ji, np.uint8), (jw, np.float32), (bind, np.float32)): o.write(np.asarray(q, ty).tobytes())
