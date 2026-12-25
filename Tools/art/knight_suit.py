"""The knight's wetsuit (a contest prize): his own body (hero.bytes) cut into printed panels like his armour, so any suit is
just six colours. Writes Web/surf/suit.js (bones as knight.js) and Assets/Luminar/Art/Knight/suit.bytes (hero.bytes' bones).
  python3 Tools/art/knight_suit.py        zones: 0 suit, 1 tabard, 2 trim, 3 plate, 4 skin, 5 emblem"""
import os, base64, json, struct
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); R = os.path.join(HERE, "..", "..")
src = open(os.path.join(HERE, "knight_web.py")).read().split("tex = {")[0]; exec(src)
m = max((q for q in meshes if q["kind"] == "skin" and q["part"] == ""), key=lambda q: len(q["t"]) if len(q["c"]) else 0)
nb = len(bones); V, T = m["v"].astype(float), m["t"].copy(); N = m["n"].reshape(-1, 3).astype(float)
W = np.zeros((len(V), nb))
for k in range(4): np.add.at(W, (np.arange(len(V)), m["bi"][:, k]), m["bw"][:, k])
A = np.hstack([V, N, W]); arm_b = [i for i, (n, _) in enumerate(bones) if any(q in n for q in ("arm", "hand", "thumb", "index", "middle", "ring", "pinky"))]
T = T[(V[T][:, :, 1].min(1) < 1.55)]                                            # (his head's in the helm)

def fields(a):
    """the layers, later over earlier: (signed distance, zone)"""
    x, y, z = a[:, 0], a[:, 1], a[:, 2]; ax = np.abs(x); arm = a[:, 6 + np.array(arm_b)].sum(1); torso = (arm - 0.5) * 0.25; limb = (0.5 - arm) * 0.25; M = np.maximum
    hw = 0.105 + 0.045 * np.clip((y - 1.0) / 0.3, 0, 1) + 0.03 * np.clip((0.98 - y) / 0.25, 0, 1)
    tab = M(M(ax - hw, (0.64 + ax * 0.55) - y), M(y - 1.47, torso)); L = [(tab, 1), (np.abs(tab) - 0.0085, 2)]
    side = np.where(x > 0, 1, -1); lx = x - side * 0.105
    cap = M(1.255 - y, limb); L += [(cap, 3), (np.abs(cap) - 0.007, 2)]
    fore = M(np.abs(y - 0.985) - 0.075, limb); L += [(fore, 3), (np.abs(fore) - 0.006, 2)]
    shin = M(M(np.abs(y - 0.33) - 0.13, np.abs(lx) - 0.047 + 0.02 * np.abs(y - 0.33) / 0.13), M(-z - 0.01, -limb - 0.12)); L += [(shin, 3), (np.abs(shin) - 0.006, 2)]
    knee = M(np.sqrt((lx / 0.05) ** 2 + ((y - 0.575) / 0.062) ** 2) * 0.05 - 0.05, M(-z, -limb - 0.12)); L += [(knee, 3), (np.abs(knee) - 0.006, 2)]
    belt = M(np.abs(y - 0.985) - 0.019, torso); L += [(belt, 2)]
    bk = M(M(ax - 0.034, np.abs(y - 0.985) - 0.03), M(-z, torso)); L += [(bk, 5)]
    def bar(cx, cy, hx, hy, front): return M(M(np.abs(ax - cx) - hx if cx else ax - hx, np.abs(y - cy) - hy), M(-z if front else z, torso))
    for f in (True, False):
        c = 1.27 if f else 1.29; L += [(bar(0, c, 0.0145, 0.105, f), 5), (bar(0, c, 0.082, 0.0145, f), 5), (bar(0, c + 0.098, 0.034, 0.008, f), 5), (bar(0, c - 0.098, 0.034, 0.008, f), 5), (bar(0.077, c, 0.007, 0.034, f), 5)]
        for s in (-1, 1): L += [(bar(0.047, c + s * 0.05, 0.0055, 0.019, f), 5), (bar(0.047, c + s * 0.05, 0.019, 0.0055, f), 5)]
    L += [(M(y - 0.875, limb), 4), (M(y - 0.15, -limb - 0.12), 4)]
    return L

def halve(A, T, need):
    """split the triangles that need it at their longest edge's middle, neighbours together so nothing opens"""
    for _ in range(12):
        P = A[:, :3][T]; e = np.linalg.norm(P - np.roll(P, -1, 1), axis=2); tgt = need(A, T); big = e.max(1) > tgt
        if not big.any(): break
        ed = np.stack([T, np.roll(T, -1, 1)], 2); key = np.sort(ed, 2); long = e.argmax(1); marks = {tuple(key[t, long[t]]) for t in np.nonzero(big)[0]}
        mid, new, out = {}, [], []
        for k in marks: mid[k] = len(A) + len(new); new.append((A[k[0]] + A[k[1]]) / 2)
        for t in range(len(T)):
            hit = [i for i in range(3) if tuple(key[t, i]) in marks]
            if not hit: out.append(T[t]); continue
            i = max(hit, key=lambda q: e[t, q]); a, b, c = T[t][i], T[t][(i + 1) % 3], T[t][(i + 2) % 3]; q = mid[tuple(key[t, i])]
            for tri in ((a, q, c), (q, b, c)): out.append(np.array(tri))
        A = np.vstack([A, np.array(new)]); T = np.array(out)
    return A, T
def need(A, T):
    d = np.min([np.abs(f)[T].min(1) for f, _ in fields(A)], 0); P = A[:, :3][T]; e = np.linalg.norm(P - np.roll(P, -1, 1), axis=2).max(1)
    c = P.mean(1); fine = (np.abs(c[:, 0]) < 0.11) & (c[:, 1] > 1.14) & (c[:, 1] < 1.42); return np.where(d < e * 0.8, np.where(fine, 0.015, 0.032), 0.2)
A, T = halve(A, T, need)

# cut along every layer's edge
for k in range(len(fields(A[:1]))):
    f = fields(A)[k][0]; s = f > 0; F = s[T]; mixed = F.any(1) & ~F.all(1); out = [T[~mixed]]; new, mid = [], {}
    def cut(i, j):
        q = (min(i, j), max(i, j))
        if q not in mid: t = f[q[0]] / (f[q[0]] - f[q[1]]); mid[q] = len(A) + len(new); new.append(A[q[0]] * (1 - t) + A[q[1]] * t)
        return mid[q]
    ex = []
    for t in T[mixed]:
        sg = s[t]; i = [q for q in range(3) if (sg == sg[q]).sum() == 1][0]; a, b, c = t[i], t[(i + 1) % 3], t[(i + 2) % 3]; p, q = cut(a, b), cut(a, c); ex += [(a, p, q), (p, b, c), (p, c, q)]
    if ex: out.append(np.array(ex)); A = np.vstack([A, np.array(new)])
    T = np.vstack(out); P = A[:, :3][T]; ar = np.linalg.norm(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]), axis=1); T = T[ar > 1e-9]
cen = A[T].mean(1); zone = np.zeros(len(T), int)
for f, z in fields(cen): zone[f < 0] = z
# drop what's lost inside: corners shared only within a zone
key = T * 8 + zone[:, None]; u, inv = np.unique(key, return_inverse=True); vi, vz = u // 8, u % 8; T = inv.reshape(T.shape); A = A[vi]; order = np.argsort(np.sort(zone), kind="stable"); T = T[np.argsort(zone, kind="stable")]; cnt = np.bincount(zone, minlength=6)
P, Nn, Wt = A[:, :3], A[:, 3:6], A[:, 6:]; Nn = Nn / np.maximum(np.linalg.norm(Nn, axis=1, keepdims=True), 1e-9); P = P + Nn * 0.004
print("suit:", len(P), "corners", len(T), "triangles", "by zone", cnt.tolist()); assert len(P) < 65536
e = lambda a: base64.b64encode(a.tobytes()).decode()
JW = np.zeros((len(P), len(J)));
for i in range(nb): JW[:, B2J[i]] += Wt[:, i]
two = np.argsort(-JW, 1)[:, :2]; w0 = np.take_along_axis(JW, two, 1); w0 = w0[:, 0] / np.maximum(w0.sum(1), 1e-6)
js = dict(pos=e(np.round(P * [-1, 1, 1] * 12000).astype("<i2")), nor=e(np.round(Nn * [-1, 1, 1] * 127).astype("i1")), zone=e(vz.astype("u1")), ji=e(two.astype("u1")), jw=e((w0 * 255).astype("u1")), idx=e(T[:, ::-1].astype("<u2")))
open(os.path.join(R, "Web/surf/suit.js"), "w").write("// the knight's wetsuit, in printed panels (Tools/art/knight_suit.py)\nwindow.SUIT = " + json.dumps(js) + ";\n")
bi = np.argsort(-Wt, 1)[:, :4]; bw = np.take_along_axis(Wt, bi, 1); bw /= bw.sum(1, keepdims=True)
with open(os.path.join(R, "Assets/Luminar/Art/Knight/suit.bytes"), "wb") as f:   # one submesh a zone
    f.write(b"LUMS"); f.write(struct.pack("<II", len(P), len(T))); f.write(struct.pack("<6I", *cnt.tolist()))
    for a, d in ((P, "<f4"), (Nn, "<f4"), (bi, "<i4"), (bw, "<f4"), (T, "<i4")): f.write(np.ascontiguousarray(a, d).tobytes())
np.savez("/tmp/kn/suit.npz", P=P, T=T, z=np.sort(zone), N=Nn)
