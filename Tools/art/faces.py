# Heads with something to them: brow, eye sockets, nose, lips, cheekbones, jaw and ears, where folk.py's were smooth tubes with a face painted on. The shape is the villagers' own sculpted head (people.bytes, CC0),
# drawn over each person's painted face by where their own eyes, nose, mouth and chin are (MARKS, read off the artist's front picture, in metres), its middle line brought to the person's own from the side picture;
# and wherever he painted hair it's pushed out to the hair's own outline. His front, side and back pictures are laid on by which way round the head a place is.
import numpy as np, cv2
from scipy.ndimage import gaussian_filter1d as gf
from scipy.interpolate import PchipInterpolator as curve
BASE = {'male': dict(chin=1.576, mouth=1.6235, nose=1.6475, eye=1.6985, brow=1.713, top=1.810, ex=.0345, cheek=.066, jaw=.052), 'female': dict(chin=1.537, mouth=1.5845, nose=1.604, eye=1.6555, brow=1.670, top=1.767, ex=.0345, cheek=.064, jaw=.049)}
MARKS = {   # the height of the underside of the chin, the line of the lips, the foot of the nose, the eyes, the brows; how far out the eyes are; half the width of the face at the nose, and at the mouth
 'matthew': dict(chin=1.584, mouth=1.6345, nose=1.654, eye=1.6985, brow=1.7155, ex=.0365, cheek=.071, jaw=.058), 'elara': dict(chin=1.536, mouth=1.573, nose=1.5955, eye=1.6425, brow=1.663, ex=.0365, cheek=.066, jaw=.055),
 'tobias': dict(chin=1.588, mouth=1.644, nose=1.668, eye=1.7165, brow=1.733, ex=.0355, cheek=.070, jaw=.066)}
SIZE = 512
sm = lambda v: (lambda t: t * t * (3 - 2 * t))(np.clip(v, 0, 1))
def split(v, t):   # every triangle in four
    e = np.sort(np.vstack([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]), 1); q, i = np.unique(e, axis=0, return_inverse=True); i = i.ravel() + len(v); n = len(t); a, b, c = i[:n], i[n:2 * n], i[2 * n:]; return np.vstack([v, (v[q[:, 0]] + v[q[:, 1]]) / 2]), np.vstack([np.stack([t[:, 0], a, c], 1), np.stack([a, t[:, 1], b], 1), np.stack([c, b, t[:, 2]], 1), np.stack([a, b, c], 1)])
def weld(v, t): q, i = np.unique(v.round(5), axis=0, return_inverse=True); i = i.ravel(); t = i[t]; return q, t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 2] != t[:, 0])]
def joins(n, t): import scipy.sparse as sp; e = np.vstack([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]); A = sp.coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (n, n)); A = ((A + A.T) > 0).astype(float).tocsr(); return sp.diags(1 / np.maximum(np.asarray(A.sum(1)).ravel(), 1)) @ A
def normals(v, t): g = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); n = np.zeros_like(v); [np.add.at(n, t[:, i], g) for i in range(3)]; return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)
def head(k, body, mesh, eyes, f, outline):   # outline(y) -> x0, x1, z0, z1: how far his hair and all reaches, and how far forward his side picture has him. Returns v, n, uv, t, and the picture
    M, B = MARKS[k], BASE[body]; v, t = weld(*mesh); v = v.astype(float); v, t = split(v, t); ev, et = weld(*eyes); et = et[(ev[et][:, :, 2].mean(1) > np.median(ev[:, 2]))]; q9, et = np.unique(et, return_inverse=True); t = np.vstack([t, et.reshape(-1, 3) + len(v)]); v = np.vstack([v, ev[q9] - [0, 0, .0006]]); A = joins(len(v), t); top = f.top - M.get('hair', .018); names = ('chin', 'mouth', 'nose', 'eye', 'brow')
    yb = [B['chin'] - .08] + [B[n] for n in names] + [B['top']]; ym = [M['chin'] - .08] + [M[n] for n in names] + [top]; Y = curve(yb, ym, extrapolate=True)(v[:, 1]); s = M['ex'] / B['ex']
    wide = curve([0, B['mouth'], B['nose'], 9], [M['jaw'] / B['jaw']] * 2 + [M['cheek'] / B['cheek']] * 2)(v[:, 1]); ax = np.abs(v[:, 0]); out = sm((ax - B['ex'] * .8) / .035); X = v[:, 0] * (s * (1 - out) + wide * out)
    mid = np.abs(v[:, 0]) < .004; fm = mid & (v[:, 2] > .02); o = np.argsort(Y[fm]); my, mz = Y[fm][o], v[fm, 2][o]; h = np.linspace(M['mouth'], M['brow'], 60); mine = np.array([outline(q)[3] for q in h]); dz = np.median(mine - np.interp(h, my, mz) * s); print('   brought forward %.1f mm' % (dz * 1000)); Z = v[:, 2] * s + dz; P = np.stack([X, Y, Z], 1)
    ny, nz = np.array([M['mouth'] + .008, M['brow'] + .004]), None; ends = np.interp(ny, my, mz) * s + dz; own = np.array([outline(q)[3] for q in ny]); q = np.linspace(M['nose'], M['nose'] + .02, 12); line = lambda y, e: e[0] + (e[1] - e[0]) * (y - ny[0]) / (ny[1] - ny[0]); big = np.max(np.array([outline(u)[3] for u in q]) - line(q, own)) / np.max(np.interp(q, my, mz) * s + dz - line(q, ends)); big = np.clip(big, .62, 1.08); print('   his nose %.2f of the sculpted one' % big)   # how far his own nose stands out
    q = sm((.030 - np.abs(X)) / .016) * sm((Y - ny[0]) / .010) * sm((ny[1] - Y) / .012) * (Z > line(Y, ends)) * (Z > 0); P[:, 2] += (line(Y, ends) - Z) * (1 - big) * q; Z = P[:, 2].copy()
    nk = np.maximum(sm((M['chin'] + .034 - Y) / .034), sm((M['chin'] + .066 - Y) / .045) * sm((.004 - Z) / .022)) * (Z < np.interp(M['chin'] + .004, my, mz) * s + dz - .03); zn = -.030; tp = 1 - .34 * sm((M['chin'] + .012 - Y) / .045); rn = np.hypot(X / M.get('neck', .055 if body == 'male' else .046), (Z - zn) / (.060 if body == 'male' else .050)) / tp; q = np.where((nk > 0) & (rn > 1), 1 - nk * (1 - 1 / np.maximum(rn, 1)), 1); P[:, 0] *= q; P[:, 2] = zn + (Z - zn) * q   # (his neck goes down into the collar, and doesn't spread over it)
    zc = 0.5 * (P[np.argmin(np.abs(P[:, 1] - M['eye']) + 9 * (P[:, 2] > 0)), 2] + .0); lo = M['chin'] - .05
    def paint(P):   # the picture of it, round the head and up it
        ang = np.arctan2(P[:, 0] / .082, (P[:, 2] - zc) / .098); ax = np.abs(P[:, 0]); q = sm((.070 - ax) / .014) * (P[:, 2] > zc + .03); return ang * (1 - q) + np.arcsin(np.clip(P[:, 0] / .082, -1, 1)) * q   # (straight on over the face, so that lids, lips and nostrils don't share a place)
    def laid(P):
        if len(P) > 30000: q = [laid(P[i:i + 30000]) for i in range(0, len(P), 30000)]; return np.vstack([e[0] for e in q]), np.concatenate([e[1] for e in q])
        a = np.abs(paint(P)); x, y, z = P.T; ins = .010; hw = np.array([outline(q)[:2] for q in y]); hz = np.array([outline(q)[2] for q in y]); xf = np.clip(x, hw[:, 0] + ins, hw[:, 1] - ins); zs = np.clip(z, hz + ins, 9); F, S, K = [f.look(n, q[None], y[None])[0] for n, q in (('front', xf), ('side', zs), ('back', xf))]; w = 1 - sm((a - .80) / .30); b = sm((a - 2.05) / .35); return F * w[:, None] + S * (1 - w - b)[:, None] + K * b[:, None], a
    # where the hair is: nearer the colours of the top and back of his head than those of his cheeks and brow
    C, a = laid(P); lab = lambda c: cv2.cvtColor(np.clip(c, 0, 255).astype(np.uint8)[None], cv2.COLOR_BGR2LAB)[0].astype(float); L = lab(C); y = P[:, 1]
    skin = (a < .9) & (y > M['mouth'] + .005) & (y < M['eye'] - .012) & (np.abs(P[:, 0]) > .012); hair = (y > f.top - .07) & (a > .8) | (a > 2.3) & (y > M['mouth'] + .02); gs, gh = [(L[q].mean(0), np.linalg.inv(np.cov(L[q].T) + np.diag([60, 9, 9]))) for q in (skin, hair)]; d = lambda g: np.einsum('ij,jk,ik->i', L - g[0], g[1], L - g[0]); H = sm((d(gs) - d(gh)) / 8 + .5); face = (a < 1.15) & (y < M['brow'] + .014); ear = (np.abs(P[:, 0]) > .070) & (np.abs(y - (M['eye'] + M['nose']) / 2) < .045) & (a > 1.1) & (a < 2.0); H[face | ear | (y < M['mouth'] - .01)] = 0; H = np.maximum(H, (y > M['brow'] + .02) * (a > 2.4))
    for _ in range(3): H = A @ H
    R = P.copy(); o = np.array([outline(q) for q in np.minimum(y, f.top - .004)]); cx, hx, cz, hz = (o[:, 0] + o[:, 1]) / 2, (o[:, 1] - o[:, 0]) / 2, (o[:, 2] + o[:, 3]) / 2, (o[:, 3] - o[:, 2]) / 2; th = np.arctan2((P[:, 0] - cx) / hx, (P[:, 2] - cz) / hz); r = (np.abs(np.sin(th)) ** 2.2 + np.abs(np.cos(th)) ** 2.2) ** (-1 / 2.2); E = np.stack([cx + np.sin(th) * r * hx, y, cz + np.cos(th) * r * hz], 1); crown = sm((y - top + .05) / .05); E[:, 1] += crown * (f.top - top) ; rho = lambda q: np.hypot(q[:, 0] - cx, q[:, 2] - cz); flat = 1 - sm((y - top + .035) / .035); E[:, [0, 2]] = P[:, [0, 2]] + (E - P)[:, [0, 2]] * flat[:, None]
    push = H * ((rho(E) > rho(P)) | (crown > .01)); R = P + (E - P) * push[:, None]; D = R - P
    for _ in range(4): D = A @ D
    hold = sm((H - .05) / .3)[:, None]; R = P + D * np.maximum(hold, .0); n = normals(R, t); keep = (R[t][:, :, 1].max(1) > lo); t = t[keep]; C, a = laid(R)
    # round the back the two edges of the picture meet: those triangles get corners of their own
    u = (lambda a: .5 + np.sign(a) * ((np.abs(a) / np.pi) ** .72) / 2)(paint(R)); T = t.copy(); U = u[t]; far = (U.max(1) - U.min(1)) > .5; V = [R]; NN = [n]; UU = [u]; m = len(R)
    for side in (0,):
        q = t[far]; uu = U[far]; idx = {}; 
        for i, tri in enumerate(q):
            for j in range(3):
                if uu[i, j] < .5: key = tri[j]; idx.setdefault(key, m + len(idx)); T[np.where(far)[0][i], j] = idx[key]
        ks = np.array(list(idx), int); V.append(R[ks]); NN.append(n[ks]); UU.append(u[ks] + 1)
    V, NN, u = np.vstack(V), np.vstack(NN), np.concatenate(UU); hi = R[:, 1].max() + .002; W = SIZE; px = (W - 1) * .94; uv = np.stack([u * px, (hi - V[:, 1]) / (hi - lo) * (W - 1)], 1)   # (the last part of its width is the piece past the seam)
    # the picture, a point at a time
    pos = np.full((W, W, 3), np.nan); dep = np.full((W, W), -9.)
    for tri in T:
        p = uv[tri]; x0, x1, y0, y1 = int(max(0, np.floor(p[:, 0].min()) - 1)), int(min(W - 1, np.ceil(p[:, 0].max()) + 1)), int(max(0, np.floor(p[:, 1].min()) - 1)), int(min(W - 1, np.ceil(p[:, 1].max()) + 1)); d = (p[1, 1] - p[2, 1]) * (p[0, 0] - p[2, 0]) + (p[2, 0] - p[1, 0]) * (p[0, 1] - p[2, 1])
        if abs(d) < 1e-9 or x1 < x0 or y1 < y0: continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1)); l0 = ((p[1, 1] - p[2, 1]) * (gx - p[2, 0]) + (p[2, 0] - p[1, 0]) * (gy - p[2, 1])) / d; l1 = ((p[2, 1] - p[0, 1]) * (gx - p[2, 0]) + (p[0, 0] - p[2, 0]) * (gy - p[2, 1])) / d; l2 = 1 - l0 - l1; q = (l0 >= -.02) & (l1 >= -.02) & (l2 >= -.02); w = l0[..., None] * V[tri[0]] + l1[..., None] * V[tri[1]] + l2[..., None] * V[tri[2]]; rr = np.hypot(w[..., 0], w[..., 2] - zc); q &= rr > dep[y0:y1 + 1, x0:x1 + 1]; dep[y0:y1 + 1, x0:x1 + 1][q] = rr[q]; pos[y0:y1 + 1, x0:x1 + 1][q] = w[q]
    ok = ~np.isnan(pos[..., 0]); I = np.zeros((W, W, 3), np.float32); I[ok] = laid(pos[ok])[0]; gap = (~ok).astype(np.uint8); I = cv2.inpaint(np.clip(I, 0, 255).astype(np.uint8), gap, 3, cv2.INPAINT_TELEA) if gap.sum() < W * W * .5 else I; return V, NN, uv, T, I
