# The Lumins' helmet (the artist's shared piece 02, from before, beside and behind), a piece of its own worn over the painted head. Points are the side picture's, its crop brought to 700 high: X from the face back, Y down.
import numpy as np, cv2
K = .00063   # metres to a point
tab = lambda p: (lambda y, q=np.array(p, float): np.interp(y, q[:, 0], q[:, 1]))
FACE = tab([(190, 236), (194, 205), (203, 176), (225, 125), (250, 88), (300, 58), (350, 42), (400, 24), (440, 6), (480, 16), (520, 22), (560, 30), (600, 38), (650, 46), (695, 52)])
BACK = tab([(190, 264), (194, 300), (203, 340), (230, 395), (270, 436), (310, 458), (350, 468), (400, 470), (440, 465), (480, 456), (510, 456), (550, 470), (590, 492), (700, 492)])
HALF = tab([(190, 14), (194, 48), (203, 78), (215, 96), (250, 142), (290, 168), (350, 181), (400, 183), (500, 181), (530, 180), (560, 186), (590, 200), (700, 200)])
FOOT = tab([(0, 699), (52, 695), (225, 606), (268, 600), (492, 582), (700, 582)])
CREST = [((165, 2), (166, 4), 1), ((168, 60), (182, 198), 26), ((230, 60), (226, 202), 50), ((290, 86), (266, 160), 48), ((380, 111), (340, 166), 45), ((445, 156), (398, 206), 42), ((490, 221), (434, 256), 38), ((515, 276), (456, 300), 34), ((530, 340), (469, 342), 30), ((545, 386), (472, 396), 20), ((580, 438), (578, 437), 1)]
def crop(p):
    im = cv2.imread(p, -1); a = im[..., 3] > 40; y, x = np.where(a); im = im[y.min():y.max() + 1, x.min():x.max() + 1]; s = 700 / im.shape[0]; im = cv2.resize(im, None, fx=s, fy=s, interpolation=cv2.INTER_CUBIC); m = (im[..., 3] > 225).astype(np.uint8); m = cv2.erode(m, np.ones((5, 5), np.uint8))
    return cv2.copyMakeBorder(cv2.inpaint(im[..., :3], 1 - m, 5, cv2.INPAINT_TELEA), 0, 60, 0, 100, cv2.BORDER_REPLICATE)
def make(folder, top, mid):   # top: the crown of his head; mid: how far forward the middle of it is. Gives (picture, points, normals, uv, triangles)
    F, S, B = (crop(f'{folder}/{k}.png').astype(np.float32) for k in ('front', 'side', 'back')); nu, nr = 73, 34
    def at(th, v):   # th 0 before, going round by his left; v 0 the crown to 1 the edge
        c, s = np.cos(th), np.sin(th); y = 190 + (600 - 190) * v ** 1.5
        for _ in range(6): x = (FACE(y) + BACK(y)) / 2 - (BACK(y) - FACE(y)) / 2 * c; y = 190 + (FOOT(x) - 190) * v ** 1.5
        x = (FACE(y) + BACK(y)) / 2 - (BACK(y) - FACE(y)) / 2 * c; return s * HALF(y) * (1 - .05 * np.maximum(c, 0) ** 2), y, x
    put = lambda a, y, x: np.stack([a * K, top + .013 - (y - 190) * K, mid + (248 - x) * K], -1)
    V, U = np.meshgrid(np.linspace(0, 1, nr), np.linspace(-np.pi, np.pi, nu), indexing='ij'); P = put(*at(U, V)); W, H = 1024, 640; T = np.zeros((1024, 1024, 3), np.float32)
    r, c = np.meshgrid((np.arange(H) + .5) / H, ((np.arange(W) + .5) / W * 2 - 1) * np.pi, indexing='ij'); a, y, x = at(c, r); take = lambda im, px: cv2.remap(im, px.astype(np.float32), y.astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    sm = lambda q: (lambda t: t * t * (3 - 2 * t))(np.clip(q, 0, 1)); wf, wb = sm((np.cos(c) - .42) / .25), sm((-np.cos(c) - .62) / .2); wf *= sm((y - 232) / 30); wb *= sm((y - 260) / 40); wf, wb = wf[..., None], wb[..., None]
    sd = take(S, np.maximum(x, 40)); T[:H] = take(F, 208 + a * 1.0) * wf + take(B, 224 - a * 1.0) * wb + sd * (1 - wf - wb); T[H:, :] = (14, 12, 12)
    s7 = S[:470, 150:600]; T[H + 4:H + 4 + 360, 4:4 + 345] = cv2.resize(s7, (345, 360), interpolation=cv2.INTER_AREA); cu = lambda q: np.array([(4 + (q[0] - 150) * 345 / 450) / 1024, 1 - (H + 4 + q[1] * 360 / 470) / 1024])
    n = np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1)); n /= np.linalg.norm(n, axis=2, keepdims=True) + 1e-9; n *= np.sign((n * (P - [0, top - .14, mid])).sum()); uv = np.stack([(U / np.pi + 1) / 2 * (1022 / 1024) + 1 / 1024, 1 - (V * (H - 2) + 1) / 1024], -1)
    q = np.arange(nr * nu).reshape(nr, nu); g = np.stack([q[:-1, :-1], q[1:, :-1], q[1:, 1:], q[:-1, 1:]], 2).reshape(-1, 4); t = np.vstack([g[:, [0, 1, 2]], g[:, [0, 2, 3]]]); P, n, uv = P.reshape(-1, 3), n.reshape(-1, 3), uv.reshape(-1, 2)
    Vs, Ns, Us, Ts = [P, P * 1 - n * .004], [n, -n], [uv, np.full_like(uv, .9) * [1, .1]], [t, t + len(P)]; base = 2 * len(P)
    for i in range(len(CREST) - 1):   # the crest: a ridge along its outer edge, full in the middle
        (o0, i0, w0), (o1, i1, w1) = CREST[i], CREST[i + 1]
        for sd in (-1, 1):
            m0, m1 = [(np.array(a) * .45 + np.array(b) * .55) for a, b in ((o0, i0), (o1, i1))]
            for A, B2, wa, wb2 in (((o0, 0), (o1, 0), (m0, w0), (m1, w1)), ((m0, w0), (m1, w1), (i0, w0 * .55), (i1, w1 * .55))):
                pts = [A, B2, wb2, wa]; p = np.array([put(sd * q[1], q[0][1], q[0][0]) for q in pts]); nn = np.cross(p[1] - p[0], p[3] - p[0]); nn /= np.linalg.norm(nn) + 1e-12; nn *= np.sign(nn[0] * sd) or 1; Vs.append(p); Ns.append(np.tile(nn, (4, 1))); Us.append(np.array([cu(q[0]) for q in pts])); Ts.append(np.array([[0, 1, 2], [0, 2, 3]]) + base); base += 4
        p = np.array([put(-w0 * .55, i0[1], i0[0]), put(-w1 * .55, i1[1], i1[0]), put(w1 * .55, i1[1], i1[0]), put(w0 * .55, i0[1], i0[0])]); nn = np.cross(p[1] - p[0], p[3] - p[0]); nn /= np.linalg.norm(nn) + 1e-12; mid9 = put(0, (o0[1] + o1[1]) / 2, (o0[0] + o1[0]) / 2); nn *= np.sign((nn * (p.mean(0) - mid9)).sum()) or 1; Vs.append(p); Ns.append(np.tile(nn, (4, 1))); Us.append(np.array([cu(i0), cu(i1), cu(i1), cu(i0)])); Ts.append(np.array([[0, 1, 2], [0, 2, 3]]) + base); base += 4
    o1, i1, w1 = CREST[1]; m1 = np.array(o1) * .45 + np.array(i1) * .55; R = np.array((170, 192))   # its face, from before: two sides to a ridge
    for sd in (-1, 1):
        for tri in (((o1, 0), (R, 0), (m1, w1)), ((m1, w1), (R, 0), (i1, w1 * .55))): p = np.array([put(sd * q[1], q[0][1], q[0][0]) for q in tri]); nn = np.cross(p[1] - p[0], p[2] - p[0]); nn /= np.linalg.norm(nn) + 1e-12; nn *= np.sign(nn[2]) or 1; Vs.append(p); Ns.append(np.tile(nn, (3, 1))); Us.append(np.array([cu((200, 150 + 20 * sd)), cu((200, 185)), cu((215, 130))])); Ts.append(np.array([[0, 1, 2]]) + base); base += 3
    Vs, Ns, Us, Ts = (np.vstack(q) for q in (Vs, Ns, Us, Ts)); e = np.cross(Vs[Ts[:, 1]] - Vs[Ts[:, 0]], Vs[Ts[:, 2]] - Vs[Ts[:, 0]]); flip = (e * Ns[Ts[:, 0]]).sum(1) < 0; Ts[flip] = Ts[flip][:, ::-1]
    return np.clip(T, 0, 255).astype(np.uint8), Vs, Ns, Us, Ts
