# Heads with something to them: brow, eye sockets, nose, lips, cheekbones, jaw and ears, where folk.py's were smooth tubes with a face painted on. The shape is the villagers' own sculpted head (people.bytes, CC0),
# drawn over each person's painted face by where their own eyes, nose, mouth and chin are (MARKS, read off the artist's front picture, in metres), its middle line brought to the person's own from the side picture;
# and wherever he painted hair it's pushed out to the hair's own outline. His front, side and back pictures are laid on by which way round the head a place is.
import os, numpy as np, cv2
from scipy.ndimage import gaussian_filter1d as gf
from scipy.interpolate import PchipInterpolator as curve
BASE = {'male': dict(chin=1.576, mouth=1.6235, nose=1.6475, eye=1.6985, brow=1.713, top=1.810, ex=.0345, cheek=.066, jaw=.060), 'female': dict(chin=1.537, mouth=1.5845, nose=1.604, eye=1.6555, brow=1.670, top=1.767, ex=.0345, cheek=.064, jaw=.056)}
MARKS = {   # the height of the underside of the chin, the line of the lips, the foot of the nose, the eyes, the brows; how far out the eyes are; half the width of the face at the nose, and at the mouth
 'matthew': dict(chin=1.584, mouth=1.6345, nose=1.654, eye=1.6985, brow=1.7155, ex=.0365, cheek=.071, jaw=.062), 'elara': dict(chin=1.536, mouth=1.573, nose=1.5955, eye=1.6425, brow=1.663, ex=.0365, cheek=.066, jaw=.058),
 'tobias': dict(chin=1.588, mouth=1.644, nose=1.668, eye=1.7165, brow=1.733, ex=.0355, cheek=.070, jaw=.070)}
# The heads he painted large on their own (front, the diagonal, side; the last two turned to the viewer's left): <folder>/<name>-front.png and so on. In the pictures' own points: the chin, lips, foot of the nose, eyes and brows from
# the top, the middle of the face and the eyes either side of it; k: points to a metre; ear: across to the ear's hole in the side view; de, dear: his two eyes and the middle of his ear across the diagonal (from them, how far he was really turned). tail: hair tied behind, rows from and to, and left of it it's head
ARTS = {
 'matthew': dict(chin=1043, mouth=870, nose=790, eye=620, brow=552, cx=533, ex=135, cheek=251, jaw=222, k=3650., ear=600, bare=1, de=(250, 465), dear=760), 'elara': dict(chin=1052, mouth=893, nose=805, eye=622, brow=550, cx=535, ex=140, cheek=242, jaw=209, k=3750., ear=580, bare=1, de=(232, 465), dear=783),
 'tobias': dict(chin=1108, mouth=885, nose=800, eye=612, brow=555, cx=543, ex=132, cheek=266, jaw=258, k=3750., ear=650, burn=(655, 510), de=(232, 440), dear=763),
 'eldan': dict(chin=905, at=1.5719, mouth=725, nose=625, eye=468, brow=402, cx=543, ex=119, cheek=245, jaw=215, k=3290., ear=590, de=(278, 462), dear=735, low=950, burn=(648, 480), tail=dict(hang=0, top=690, end=1020, left=[(690, 812), (760, 795), (800, 785), (900, 800), (1010, 835)])),
 'eldan-beard': dict(chin=875, at=1.581, mouth=725, nose=625, eye=468, brow=402, cx=543, ex=119, cheek=245, jaw=215, k=3290., ear=590, de=(278, 462), dear=735, low=950, burn=(648, 480), tail=dict(hang=0, top=690, end=1020, left=[(690, 812), (760, 795), (800, 785), (900, 800), (1010, 835)])),
 'madison': dict(chin=1012, at=1.530, mouth=853, nose=778, eye=592, brow=525, cx=534, ex=133, cheek=240, jaw=205, k=3650., ear=560, de=(225, 455), dear=755, bare=1, tail=dict(hang=0, top=765, end=1265, left=[(765, 790), (800, 780), (870, 700), (1000, 700), (1150, 760), (1260, 810)])),
 'lumin-lydia': dict(chin=1070, mouth=908, nose=800, eye=622, brow=548, cx=538, ex=145, cheek=262, jaw=220, k=3980., ear=640, de=(205, 435), dear=795, bare=1, tail=dict(top=800, end=1236, left=[(800, 885), (850, 825), (880, 800), (1000, 805), (1100, 840), (1240, 875)], wide=.0235)),
 'lumin-michael': dict(chin=1135, mouth=892, nose=790, eye=595, brow=545, cx=535, ex=133, cheek=270, jaw=275, k=3640., ear=655, de=(235, 463), dear=800, burn=(672, 497), neck=.053),
 'lumin-miriam': dict(chin=1045, mouth=890, nose=795, eye=625, brow=558, cx=540, ex=139, cheek=262, jaw=222, k=3800., ear=545, de=(203, 400), dear=745, bare=1, tail=dict(top=308, end=757, left=[(308, 885), (400, 880), (600, 870), (757, 850)], wide=.043, r=2.6, deep=.014)),
 'lumin-ruth': dict(chin=1090, mouth=932, nose=835, eye=658, brow=598, cx=540, ex=141, cheek=258, jaw=216, k=3860., ear=635, de=(238, 460), dear=795, bare=1),
 'lumin-samuel': dict(chin=1085, mouth=870, nose=782, eye=587, brow=540, cx=533, ex=131, cheek=262, jaw=255, k=3600., ear=600, de=(228, 425), dear=767, burn=(648, 432), neck=.053, tail=dict(top=632, end=1225, left=[(630, 910), (700, 880), (760, 870), (860, 830), (900, 820), (1000, 820), (1100, 850), (1240, 900)], wide=.039, r=2.)),
 'lumin-aiden': dict(chin=1083, mouth=900, nose=800, eye=612, brow=555, cx=540, ex=132, cheek=262, jaw=243, k=3630., ear=665, de=(270, 477), dear=810, bare=1, burn=(678, 488), neck=.053),
 'lumin-caleb': dict(chin=1055, mouth=862, nose=770, eye=588, brow=540, cx=543, ex=130, cheek=268, jaw=262, k=3570., ear=645, de=(235, 440), dear=780, burn=(655, 478), neck=.053, nape=-.012),
 'lumin-deborah': dict(chin=1078, mouth=910, nose=805, eye=618, brow=550, cx=538, ex=145, cheek=265, jaw=225, k=3970., ear=640, de=(230, 420), dear=782, bare=1, tail=dict(top=800, end=1236, left=[(800, 900), (860, 830), (900, 790), (950, 772), (1050, 790), (1150, 830), (1240, 870)], wide=.027)),
 'lumin-gideon': dict(chin=1083, mouth=888, nose=795, eye=617, brow=560, cx=540, ex=128, cheek=262, jaw=250, k=3520., ear=655, de=(255, 455), dear=785, burn=(655, 497), neck=.053),
 'lumin-josiah': dict(chin=1075, mouth=870, nose=765, eye=573, brow=515, cx=540, ex=136, cheek=282, jaw=272, k=3730., ear=680, de=(243, 478), dear=830, burn=(710, 505), neck=.053, hair=.004),
 'aldric': dict(chin=1120, mouth=905, nose=805, eye=622, brow=560, cx=539, ex=145, cheek=282, jaw=278, k=3968., ear=603, de=(206, 418), dear=796, tail=dict(top=752, end=1118, left=[(752, 888), (800, 872), (860, 852), (940, 835), (1118, 840)], wide=.038, r=2.))}
SIZE = 512
class Art:   # those three pictures, asked the same questions as the whole-body ones
    def __init__(a, folder, k, chin):
        w = a.w = ARTS[k]; a.k = w['k']; a.chin = chin = w.get('at', chin); a.im = {}; a.m = {}
        for v in ('front', 'diagonal', 'side', 'back'):
            if v == 'back' and not any(os.path.exists(f'{folder}/{k}-{v}.{e}') for e in ('png', 'jpg')): continue
            im = cv2.imread(f'{folder}/{k}-{v}.png' if os.path.exists(f'{folder}/{k}-{v}.png') else f'{folder}/{k}-{v}.jpg'); bg = np.median(np.vstack([im[:20].reshape(-1, 3), im[:, :8].reshape(-1, 3)]), 0); far = (np.abs(im.astype(int) - bg).max(2) > 14).astype(np.uint8); n, l, st, _ = cv2.connectedComponentsWithStats(far); m = (l == 1 + np.argmax(st[1:, 4])).astype(np.uint8); hole = np.zeros((m.shape[0] + 2, m.shape[1] + 2), np.uint8); f = m.copy(); cv2.floodFill(f, hole, (0, 0), 1); m = m | (f == 0)
            if v == 'side' and 'tail' in w: t = w['tail']; ys, xs = np.mgrid[:m.shape[0], :m.shape[1]]; cut = (ys > t['top']) & (ys < t['end'] + 30) & (xs > np.interp(ys, *np.array(t['left']).T)); a.tail = a.bled(im, cv2.erode(m * cut.astype(np.uint8), np.ones((13, 13), np.uint8))); a.tm = (m * cut) > 0; m = m * (1 - cut.astype(np.uint8))
            a.m[v] = m > 0; a.im[v] = a.bled(im, cv2.erode(m.astype(np.uint8), np.ones((9, 9), np.uint8)))
        if 'bare' in w:   # no dark line drawn under a bare jaw: the sculpted one has its own edge
            for v, x1 in (('front', 9999), ('diagonal', 715), ('side', 560)):
                I = a.im[v]; c = cv2.GaussianBlur(cv2.morphologyEx(I, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (31, 31))), (0, 0), 3); ys, xs = np.mgrid[:I.shape[0], :I.shape[1]]; q = sm((ys - w['mouth'] - 45) / 30) * sm((x1 - xs) / 30); a.im[v] = (I * (1 - q[..., None]) + c * q[..., None]).astype(np.float32)
        a.top = a.up(np.where(a.m['front'].any(1))[0][0]); a.cs = 0.; c = a.c = min(.97, (w['de'][1] - w['de'][0]) / (2. * w['ex'])); h = a.h = np.sqrt(1 - c * c); a.d = sum(w['de']) / 2 + .086 * h * a.k; a.dd = a.d + (.076 * c + .022 * h) * a.k - w['dear']
        R9 = np.arange(im.shape[0]); O = np.full((len(R9), 4), np.nan)   # his outline, without the odd stray lock
        for q, v in ((0, 'front'), (2, 'side')):
            M9 = cv2.morphologyEx(a.m[v].astype(np.uint8), cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (61, 61))) > 0; on = M9.any(1); O[on, q] = M9[on].argmax(1); O[on, q + 1] = M9.shape[1] - 1 - M9[on][:, ::-1].argmax(1)
            for j in (q, q + 1): O[:, j] = gf(np.interp(R9, R9[on], O[on, j]), 5, mode='nearest')
        a.o = O
        if 'back' in a.m: on = a.m['back'].any(1); hb = np.array([min(w['cx'] - np.where(q)[0][0], np.where(q)[0][-1] - w['cx']) if q.any() else 0 for q in a.m['back']], float); a.hb = gf(np.interp(R9, R9[on], hb[on]), 4, mode='nearest')
        a.low = np.where(a.m['front'][:, w['cx']])[0][-1] - 50 if 'low' not in w else w['low']   # (not the cut edge of his neck)
    @staticmethod
    def bled(im, m):   # his colours carried out past the dark line round him
        o = im.astype(np.float32) * (m[..., None] > 0); k = (m > 0).astype(np.float32)
        for r in (3, 7, 15, 31, 63, 127): b = cv2.blur(o, (r, r)); w = cv2.blur(k, (r, r)); q = (k == 0) & (w > 1e-4); o[q] = b[q] / w[q][:, None]; k[q] = 1
        return o
    def up(a, row): return a.chin + (a.w['chin'] - row) / a.k
    def row(a, y): return a.w['chin'] - (np.asarray(y) - a.chin) * a.k
    def marks(a): w = a.w; g = lambda n: w[n] / a.k; return dict(chin=a.chin, mouth=a.up(w['mouth']), nose=a.up(w['nose']), eye=a.up(w['eye']), brow=a.up(w['brow']), ex=g('ex'), cheek=g('cheek'), jaw=g('jaw'), hair=w.get('hair', .020), **({'neck': w['neck']} if 'neck' in w else {}))
    def side(a, y): r = np.clip(a.row(y), 0, len(a.o) - 1); g = np.arange(len(a.o)); return np.interp(r, g, a.o[:, 2]), np.interp(r, g, a.o[:, 3])   # from where to where he reaches across, seen from the side, in its points
    def outline(a, y): r = np.clip(a.row(y), 0, len(a.o) - 1); g = np.arange(len(a.o)); f = [np.interp(r, g, a.o[:, q]) for q in range(4)]; cx = a.w['cx']; h = max(f[1] - cx, cx - f[0]); return np.array([(cx - f[1]) / a.k, (cx - f[0]) / a.k, (a.cs - f[3]) / a.k, (a.cs - f[2]) / a.k])
    def get(a, im, px, py): return cv2.remap(im, px.astype(np.float32)[None], py.astype(np.float32)[None], cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)[0]
    def off(a, ang, x, z):
        q = a.dd * sm((ang - .6) / .9)
        if 'burn' in a.w: d, e = a.w['burn']; zb = (a.cs - e) / a.k; xb = a.w['cheek'] / a.k; ab = a.ab = np.arctan2(xb / .082, (zb - .0) / .098); q = np.interp(ang, [.6, ab, 1.5], [0, a.d + (xb * a.c - zb * a.h) * a.k - d, a.dd])
        return q
    def behind(a, x, y, z): r = np.clip(a.row(y), 0, len(a.hb) - 1); h = np.interp(r, np.arange(len(a.hb)), a.hb); ins = 14 + 34 * sm((r - a.w['mouth'] - 40) / 60); i0, i1 = int(a.w['mouth']) + 30, int(a.w['chin']) + 90; slim = a.hb[i0:i1].min() - 48; h = np.where(r > a.w['mouth'] - 30, np.minimum(h, slim + ins + 60 * sm((a.w['mouth'] + 30 - r) / 60)), h); m = np.maximum(h - ins, 20) / a.k; return a.look('back', np.clip(x, -m, m), y, z)
    def look(a, v, x, y, z, ang=0.): py = np.minimum(a.row(y), a.low); return a.get(a.im[v], {'front': a.w['cx'] - x * a.k, 'back': a.w['cx'] + x * a.k, 'side': a.cs - z * a.k, 'diagonal': a.d - (-np.abs(x) * a.c + z * a.h) * a.k - a.off(ang, x, z)}[v], py)   # (dd: his diagonal's turned by eye, and its ear comes nearer than it would)
sm = lambda v: (lambda t: t * t * (3 - 2 * t))(np.clip(v, 0, 1))
def split(v, t):   # every triangle in four
    e = np.sort(np.vstack([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]), 1); q, i = np.unique(e, axis=0, return_inverse=True); i = i.ravel() + len(v); n = len(t); a, b, c = i[:n], i[n:2 * n], i[2 * n:]; return np.vstack([v, (v[q[:, 0]] + v[q[:, 1]]) / 2]), np.vstack([np.stack([t[:, 0], a, c], 1), np.stack([a, t[:, 1], b], 1), np.stack([c, b, t[:, 2]], 1), np.stack([a, b, c], 1)])
def tail(art):   # hair tied behind: a round of it, as deep as he drew it from the side
    t = art.w['tail']; rows = np.linspace(t['top'] + 4, t['end'] - 6, 22); nu = 18; th = np.linspace(0, 2 * np.pi, nu + 1); P = []; ends = []; ws = []
    for i, r in enumerate(rows):
        d = np.where(art.tm[int(r)])[0]; l, h = (d[0], d[-1]) if len(d) else (l, h); ends.append((l, h)); c, q = (art.cs - (l + h) / 2) / art.k, max(.003, (h - l) / 2 / art.k); w = min(t['wide'], q * t.get('r', 1.15)); q += t.get('deep', 0); c += t.get('deep', 0) * .9; e = np.sqrt(np.clip(1 - ((r - t['end'] + 46) / 46) ** 2, .02, 1)) if r > t['end'] - 46 else 1.; w *= e; q *= e; ws.append(w); P.append(np.stack([np.sin(th) * w, np.full_like(th, art.up(r)), c + np.cos(th) * q], 1))
    P = np.array(P); P[..., 2] = gf(P[..., 2], 1.2, axis=0, mode='nearest'); P[..., 0] = gf(P[..., 0], 1.2, axis=0, mode='nearest'); n = np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1)); n /= np.linalg.norm(n, axis=2, keepdims=True) + 1e-9; n *= np.sign((n * (P - P.mean(1, keepdims=True))).sum()); g, r = np.meshgrid((np.arange(256) + .5) / 256 * nu, (np.arange(256) + .5) / 256 * 21); E9 = gf(np.array(ends, float), 1, axis=0, mode='nearest'); rw, l9, h9 = [np.interp(r, np.arange(22), q) for q in (rows, E9[:, 0], E9[:, 1])]; u9 = 1 - np.abs(g / nu * 2 - 1); I = cv2.remap(art.tail, (l9 + (h9 - l9) * (.08 + .82 * u9)).astype(np.float32), rw.astype(np.float32), cv2.INTER_LINEAR)
    if 'back' in art.im: t9 = g / nu * 2 * np.pi; w9 = np.interp(r, np.arange(22), ws); qb = sm((-np.cos(t9) + .05) / .5)[..., None]; I = I * (1 - qb) + cv2.remap(art.im['back'], (art.w['cx'] + np.sin(t9) * w9 * art.k * .92).astype(np.float32), rw.astype(np.float32), cv2.INTER_LINEAR) * qb
    return P, n, I   # (round it the picture is followed evenly, not seen edge on)
def weld(v, t): q, i = np.unique(v.round(5), axis=0, return_inverse=True); i = i.ravel(); t = i[t]; return q, t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 2] != t[:, 0])]
def joins(n, t): import scipy.sparse as sp; e = np.vstack([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]); A = sp.coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (n, n)); A = ((A + A.T) > 0).astype(float).tocsr(); return sp.diags(1 / np.maximum(np.asarray(A.sum(1)).ravel(), 1)) @ A
def normals(v, t): g = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); n = np.zeros_like(v); [np.add.at(n, t[:, i], g) for i in range(3)]; return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)
def head(k, body, mesh, eyes, f, outline, art=None):   # outline(y) -> x0, x1, z0, z1: how far his hair and all reaches, and how far forward his side picture has him. Returns v, n, uv, t, and the picture
    M, B = art.marks() if art else MARKS[k], BASE[body]; W9 = 1024 if art else SIZE; f = art or f; outline = art.outline if art else outline; v, t = weld(*mesh); v = v.astype(float); v, t = split(v, t); ev, et = weld(*eyes); et = et[(ev[et][:, :, 2].mean(1) > np.median(ev[:, 2]))]; q9, et = np.unique(et, return_inverse=True); t = np.vstack([t, et.reshape(-1, 3) + len(v)]); v = np.vstack([v, ev[q9] - [0, 0, .0006]]); A = joins(len(v), t); top = f.top - M.get('hair', .018); names = ('chin', 'mouth', 'nose', 'eye', 'brow')
    yb = [B['chin'] - .08] + [B[n] for n in names] + [B['top']]; ym = [M['chin'] - .08] + [M[n] for n in names] + [top]; Y = curve(yb, ym, extrapolate=True)(v[:, 1]); s = M['ex'] / B['ex']
    wide = curve([0, B['mouth'], B['nose'], 9], [M['jaw'] / B['jaw']] * 2 + [M['cheek'] / B['cheek']] * 2)(v[:, 1]); ax = np.abs(v[:, 0]); out = sm((ax - B['ex'] * .8) / .035); X = v[:, 0] * (s * (1 - out) + wide * out)
    if art:   # which way is forward in his side picture: its profile laid on the sculpted one's
        m9 = (np.abs(v[:, 0]) < .004) & (v[:, 2] > .02); o = np.argsort(Y[m9]); h = np.linspace(M['mouth'], M['brow'], 60); art.cs = np.median(np.interp(h, Y[m9][o], v[m9, 2][o]) * s * art.k + np.array([art.side(q)[0] for q in h])); e0 = -.0200 if body == 'male' else -.0260; e1 = (art.cs - art.w['ear']) / art.k; fz = B['ex'] * 2.2; v = v.copy(); q = v[:, 2]; v[:, 2] = np.where(q < fz, fz + (q - fz) * (fz - e1 / s) / (fz - e0), q); print('   ear at %.3f, sculpted %.3f' % (e1, e0 * s))
    mid = np.abs(v[:, 0]) < .004; fm = mid & (v[:, 2] > .02); o = np.argsort(Y[fm]); my, mz = Y[fm][o], v[fm, 2][o]; h = np.linspace(M['mouth'], M['brow'], 60); mine = np.array([outline(q)[3] for q in h]); dz = np.median(mine - np.interp(h, my, mz) * s); print('   brought forward %.1f mm' % (dz * 1000)); Z = v[:, 2] * s + dz; P = np.stack([X, Y, Z], 1)
    ny, nz = np.array([M['mouth'] + .008, M['brow'] + .004]), None; ends = np.interp(ny, my, mz) * s + dz; own = np.array([outline(q)[3] for q in ny]); q = np.linspace(M['nose'], M['nose'] + .02, 12); line = lambda y, e: e[0] + (e[1] - e[0]) * (y - ny[0]) / (ny[1] - ny[0]); big = np.max(np.array([outline(u)[3] for u in q]) - line(q, own)) / np.max(np.interp(q, my, mz) * s + dz - line(q, ends)); big = np.clip(big, .62, 1.08); print('   his nose %.2f of the sculpted one' % big)   # how far his own nose stands out
    q = sm((.030 - np.abs(X)) / .016) * sm((Y - ny[0]) / .010) * sm((ny[1] - Y) / .012) * (Z > line(Y, ends)) * (Z > 0); P[:, 2] += (line(Y, ends) - Z) * (1 - big) * q; Z = P[:, 2].copy()
    nk = np.maximum(sm((M['chin'] + .034 - Y) / .034), sm((M['chin'] + .070 - Y) / (.075 if art else .045)) * sm((.004 - Z) / (.035 if art else .022))) * (Z < np.interp(M['chin'] + .004, my, mz) * s + dz - .03); zn = -.026 if art else -.030; tp = 1 - (.0 if art else .16) * sm((M['chin'] + .012 - Y) / .045); rn = np.hypot(X / M.get('neck', .061 if art else .055 if body == 'male' else .046), (Z - zn) / (.060 if body == 'male' else .050)) / tp; q = np.where((nk > 0) & (rn > 1), 1 - nk * (1 - 1 / np.maximum(rn, 1)), 1); P[:, 0] *= q; P[:, 2] = zn + (Z - zn) * q   # (his neck goes down into the collar, and doesn't spread over it)
    if art:   # and no farther back than he drew it
        o = np.array([outline(q) for q in Y]); low = sm((M['nose'] + .01 - Y) / .03); o[:, 2] = np.where(Y < M['mouth'], np.maximum(o[:, 2], outline(M['mouth'])[2] + art.w.get('nape', .002)), o[:, 2]); bk = P[:, 2] < o[:, 2] + .003; P[bk, 2] += ((o[:, 2] + .003 - P[:, 2]) * low)[bk]; q = 1 - .30 * sm((M['chin'] - .012 - Y) / .034); P[:, 0] *= q; P[:, 2] = zn + (P[:, 2] - zn) * q
    zc = 0.5 * (P[np.argmin(np.abs(P[:, 1] - M['eye']) + 9 * (P[:, 2] > 0)), 2] + .0); lo = M['chin'] - .05
    def paint(P):   # the picture of it, round the head and up it
        ang = np.arctan2(P[:, 0] / .082, (P[:, 2] - zc) / .098); ax = np.abs(P[:, 0]); q = sm((.070 - ax) / .014) * (P[:, 2] > zc + .03); return ang * (1 - q) + np.arcsin(np.clip(P[:, 0] / .082, -1, 1)) * q   # (straight on over the face, so that lids, lips and nostrils don't share a place)
    def laid(P):
        if len(P) > 30000: q = [laid(P[i:i + 30000]) for i in range(0, len(P), 30000)]; return np.vstack([e[0] for e in q]), np.concatenate([e[1] for e in q])
        a = np.abs(paint(P)); x, y, z = P.T
        if art:
            o = np.array([outline(q) for q in np.linspace(y.min() - .001, y.max() + .001, 400)]); g = np.linspace(y.min() - .001, y.max() + .001, 400); hw = [np.interp(y, g, o[:, i]) for i in range(4)]; i9 = .0035; xf = np.clip(x, hw[0] + i9, hw[1] - i9); be = np.pi - a; R9 = .098; bk = R9 * np.where(be < 1.15, be * (1 - np.cos(1.15)) / 1.15, 9); zs = np.clip(z, hw[2] + i9, hw[3] - i9); zs = np.where(be < 1.15, np.maximum(zs, hw[2] + .009 + bk), zs)   # (round the back his side picture is followed round, not seen edge on)
            F, D, S = f.look('front', xf, y, z), f.look('diagonal', x, y, z, a), f.look('side', x, y, zs); w = 1 - sm((a - art.w.get('a1', .46)) / .16); b = sm((a - art.w.get('a2', 1.02)) / .16); C9 = F * w[:, None] + S * b[:, None] + D * (1 - w - b)[:, None]; kb = sm((a - 1.98) / .36)[:, None] * ('back' in f.im); return C9 * (1 - kb) + (f.behind(x, y, z) if 'back' in f.im else 0) * kb, a
        ins = .010; hw = np.array([outline(q)[:2] for q in y]); hz = np.array([outline(q)[2] for q in y]); xf = np.clip(x, hw[:, 0] + ins, hw[:, 1] - ins); zs = np.clip(z, hz + ins, 9); F, S, K = [f.look(n, q[None], y[None])[0] for n, q in (('front', xf), ('side', zs), ('back', xf))]; w = 1 - sm((a - .80) / .30); b = sm((a - 2.05) / .35); return F * w[:, None] + S * (1 - w - b)[:, None] + K * b[:, None], a
    # where the hair is: nearer the colours of the top and back of his head than those of his cheeks and brow
    C, a = laid(P); lab = lambda c: cv2.cvtColor(np.clip(c, 0, 255).astype(np.uint8)[None], cv2.COLOR_BGR2LAB)[0].astype(float); L = lab(C); y = P[:, 1]
    skin = (a < .9) & (y > M['mouth'] + .005) & (y < M['eye'] - .012) & (np.abs(P[:, 0]) > .012); hair = (y > f.top - .07) & (a > .8) | (a > 2.3) & (y > M['mouth'] + .02); gs, gh = [(L[q].mean(0), np.linalg.inv(np.cov(L[q].T) + np.diag([60, 9, 9]))) for q in (skin, hair)]; d = lambda g: np.einsum('ij,jk,ik->i', L - g[0], g[1], L - g[0]); H = sm((d(gs) - d(gh)) / 8 + .5); face = (a < 1.15) & (y < M['brow'] + .014); ear = (np.abs(P[:, 0]) > .070) & (np.abs(y - (M['eye'] + M['nose']) / 2) < .045) & (a > 1.1) & (a < 2.0); H[face | ear | ((y < M['nose'] + .016) & (a < 1.75)) * bool(art) | (y < M['mouth'] - .01)] = 0; H = np.maximum(H, (y > M['brow'] + .02) * (a > 2.4))
    for _ in range(3): H = A @ H
    R = P.copy(); o = np.array([outline(q) for q in np.minimum(y, f.top - .004)]); cx, hx, cz, hz = (o[:, 0] + o[:, 1]) / 2, (o[:, 1] - o[:, 0]) / 2, (o[:, 2] + o[:, 3]) / 2, (o[:, 3] - o[:, 2]) / 2; th = np.arctan2((P[:, 0] - cx) / hx, (P[:, 2] - cz) / hz); r = (np.abs(np.sin(th)) ** 2.2 + np.abs(np.cos(th)) ** 2.2) ** (-1 / 2.2); E = np.stack([cx + np.sin(th) * r * hx, y, cz + np.cos(th) * r * hz], 1); crown = sm((y - top + .05) / .05); E[:, 1] += crown * (f.top - top) ; rho = lambda q: np.hypot(q[:, 0] - cx, q[:, 2] - cz); flat = 1 - sm((y - top + .035) / .035); E[:, [0, 2]] = P[:, [0, 2]] + (E - P)[:, [0, 2]] * flat[:, None]
    push = H * ((rho(E) > rho(P)) | (crown > .01)); R = P + (E - P) * push[:, None]; D = R - P
    for _ in range(4): D = A @ D
    hold = sm((H - .05) / .3)[:, None]; R = P + D * np.maximum(hold, .0); n = normals(R, t); keep = (R[t][:, :, 1].max(1) > lo); t = t[keep]; lo = R[t][:, :, 1].min() - .001; C, a = laid(R)
    # round the back the two edges of the picture meet: those triangles get corners of their own
    u = (lambda a: .5 + np.sign(a) * ((np.abs(a) / np.pi) ** .72) / 2)(paint(R)); T = t.copy(); U = u[t]; far = (U.max(1) - U.min(1)) > .5; V = [R]; NN = [n]; UU = [u]; m = len(R)
    for side in (0,):
        q = t[far]; uu = U[far]; idx = {}; 
        for i, tri in enumerate(q):
            for j in range(3):
                if uu[i, j] < .5: key = tri[j]; idx.setdefault(key, m + len(idx)); T[np.where(far)[0][i], j] = idx[key]
        ks = np.array(list(idx), int); V.append(R[ks]); NN.append(n[ks]); UU.append(u[ks] + 1)
    V, NN, u = np.vstack(V), np.vstack(NN), np.concatenate(UU); hi = R[:, 1].max() + .002; W = W9; px = (W - 1) * (.85 if art and art.w.get('tail', {}).get('hang', 1) and 'tail' in art.w else .94); uv = np.stack([u * px, (hi - V[:, 1]) / (hi - lo) * (W - 1)], 1)   # (the last part of its width is the piece past the seam)
    # the picture, a point at a time
    pos = np.full((W, W, 3), np.nan); dep = np.full((W, W), -9.)
    for tri in T:
        p = uv[tri]; x0, x1, y0, y1 = int(max(0, np.floor(p[:, 0].min()) - 1)), int(min(W - 1, np.ceil(p[:, 0].max()) + 1)), int(max(0, np.floor(p[:, 1].min()) - 1)), int(min(W - 1, np.ceil(p[:, 1].max()) + 1)); d = (p[1, 1] - p[2, 1]) * (p[0, 0] - p[2, 0]) + (p[2, 0] - p[1, 0]) * (p[0, 1] - p[2, 1])
        if abs(d) < 1e-9 or x1 < x0 or y1 < y0: continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1)); l0 = ((p[1, 1] - p[2, 1]) * (gx - p[2, 0]) + (p[2, 0] - p[1, 0]) * (gy - p[2, 1])) / d; l1 = ((p[2, 1] - p[0, 1]) * (gx - p[2, 0]) + (p[0, 0] - p[2, 0]) * (gy - p[2, 1])) / d; l2 = 1 - l0 - l1; q = (l0 >= -.02) & (l1 >= -.02) & (l2 >= -.02); w = l0[..., None] * V[tri[0]] + l1[..., None] * V[tri[1]] + l2[..., None] * V[tri[2]]; rr = np.hypot(w[..., 0], w[..., 2] - zc); q &= rr > dep[y0:y1 + 1, x0:x1 + 1]; dep[y0:y1 + 1, x0:x1 + 1][q] = rr[q]; pos[y0:y1 + 1, x0:x1 + 1][q] = w[q]
    ok = ~np.isnan(pos[..., 0]); I = np.zeros((W, W, 3), np.float32); I[ok] = laid(pos[ok])[0]; gap = (~ok).astype(np.uint8); I = cv2.inpaint(np.clip(I, 0, 255).astype(np.uint8), gap, 3, cv2.INPAINT_TELEA) if gap.sum() < W * W * .5 else I; return V, NN, uv, T, I
