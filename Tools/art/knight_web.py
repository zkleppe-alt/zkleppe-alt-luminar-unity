"""The game's knight (Assets/Luminar/Art/Knight/hero.bytes) slimmed down for the browser surf test: Web/surf/knight.js.
One mesh, vertex colours, skinned to the rig's joints; the shield stays on the beach. Needs numpy, scipy, pillow,
fast-simplification.   python3 Tools/art/knight_web.py [triangles]"""
import struct, sys, os, base64, json
import numpy as np
from PIL import Image
from scipy.spatial import cKDTree
import fast_simplification
R = os.path.join(os.path.dirname(__file__), "..", ".."); K = os.path.join(R, "Assets/Luminar/Art/Knight")
TARGET = int(sys.argv[1]) if len(sys.argv) > 1 else 15000
b = open(os.path.join(K, "hero.bytes"), "rb").read(); o = 4
def u(f):
    global o; r = struct.unpack_from("<" + f, b, o); o += struct.calcsize("<" + f); return r if len(r) > 1 else r[0]
def st():
    global o; n = u("H"); s = b[o:o + n].decode(); o += n; return s
def ar(t):
    global o; n = u("I"); a = np.frombuffer(b, t, n, o); o += 4 * n; return a
assert b[:4] == b"LUMH"; u("I"); S = u("f")
piv = {}
for _ in range(u("I")): n = st(); piv[n] = np.array(u("3f"))
bones, bpos = [], {}
for _ in range(u("I")): n, par = st(), st(); bones.append((n, par)); bpos[n] = np.array(u("3f")); u("4f")
meshes = []
for _ in range(u("I")):
    m = dict(kind=st(), piv=st(), part=st(), mtype=st(), map=st()); m["col"] = u("I"); m["two"] = u("B")
    m["v"], m["n"], m["t"], m["uv"], m["c"], m["bi"], m["bw"] = ar("<f4").reshape(-1, 3), ar("<f4"), ar("<i4").reshape(-1, 3), ar("<f4").reshape(-1, 2), ar("<f4").reshape(-1, 3), ar("<i4").reshape(-1, 4), ar("<f4").reshape(-1, 4)
    meshes.append(m)
J = ["pelvis", "spine_02", "spine_03", "Head", "upperarm_l", "lowerarm_l", "hand_l", "upperarm_r", "lowerarm_r", "hand_r", "thigh_l", "calf_l", "foot_l", "thigh_r", "calf_r", "foot_r", "half_l", "half_r", "cape", "cape2",
     "fing_l", "tip_l", "thumb_l", "fing_r", "tip_r", "thumb_r"]   # the fingers, so his hands can close: all four at the knuckle, then at the middle joint; and the thumb (on the end: the rest keep their places)
up_of = dict(bones); at = dict(bpos)
at.update(half_l=at["upperarm_l"], half_r=at["upperarm_r"], cape=piv["cape"], cape2=piv["cape"] - np.array([0, 0.45 * S, 0]))
par = dict(spine_02="pelvis", spine_03="spine_02", Head="spine_03", cape="spine_03", cape2="cape", half_l="spine_03", half_r="spine_03")
for q in "lr": par.update({f"upperarm_{q}": "spine_03", f"lowerarm_{q}": f"upperarm_{q}", f"hand_{q}": f"lowerarm_{q}", f"thigh_{q}": "pelvis", f"calf_{q}": f"thigh_{q}", f"foot_{q}": f"calf_{q}"})
for q in "lr":
    par.update({f"fing_{q}": f"hand_{q}", f"tip_{q}": f"fing_{q}", f"thumb_{q}": f"hand_{q}"})
    at[f"fing_{q}"] = np.mean([at[f"{f}_01_{q}"] for f in ("index", "middle", "ring")], 0); at[f"tip_{q}"] = np.mean([at[f"{f}_02_{q}"] for f in ("index", "middle", "ring")], 0); at[f"thumb_{q}"] = at[f"thumb_01_{q}"]
def joint(n):
    if n[-2:] in ("_l", "_r") and n.split("_")[0] in ("index", "middle", "ring", "pinky"): return J.index(("fing" if "_01_" in n else "tip") + n[-2:])
    if n.startswith("thumb_"): return J.index("thumb" + n[-2:])
    if n == "neck_01": return J.index("spine_03")
    if n == "spine_01": return 0
    while n and n not in J: n = up_of.get(n, "")
    return J.index(n) if n else 0
B2J = np.array([joint(n) for n, _ in bones])
def rigid(p):
    if p.startswith("bone:"): return joint(p[5:])
    if p.startswith("half:"): return J.index("half_" + p[-1])
    return J.index({"handL": "hand_l", "handR": "hand_r", "capeP": "cape"}.get(p, p))
tex = {f"tex{i}": np.asarray(Image.open(os.path.join(K, f"hero_tex{i}.png")).convert("RGB")) / 255.0 for i in range(3)}
meshes = [m for m in meshes if not (m["kind"] != "skin" and m["piv"] in ("handL", "handR"))]   # an older model's small gloves, hidden inside the gauntlets: they showed whenever he held anything
meshes.sort(key=lambda q: q["piv"] != "bone:Head")      # the helm and plume first: with a wetsuit on, that's all he keeps
total = sum(len(m["t"]) for m in meshes if not m["piv"].startswith("shield")); V, C, W, T = [], [], [], []; base = 0
for m in meshes:
    if m["piv"].startswith("shield") or not len(m["t"]): continue
    v, t = m["v"], m["t"]
    col = np.tile([((m["col"] >> s) & 255) / 255 for s in (16, 8, 0)], (len(v), 1))
    if m["map"] in tex and len(m["uv"]) == len(v):
        im = tex[m["map"]]; h, w = im.shape[:2]; uu, vv = m["uv"][:, 0] % 1, m["uv"][:, 1] % 1; col = col * im[((1 - vv) * (h - 1)).astype(int), (uu * (w - 1)).astype(int)]
    if len(m["c"]) == len(v): col = col * m["c"]
    w = np.zeros((len(v), len(J)))
    if m["kind"] == "skin" and len(m["bi"]) == len(v):
        for k in range(4): np.add.at(w, (np.arange(len(v)), B2J[m["bi"][:, k]]), m["bw"][:, k])
    elif m["piv"] in ("cape", "capeP", "cape2"):   # the collar stays on his shoulders; the cloth bends smoothly below it
        d = (piv["cape"][1] - v[:, 1]) / S; a = np.clip((d - 0.0) / 0.16, 0, 1); c = np.clip((d - 0.33) / 0.24, 0, 1)
        w[:, J.index("spine_03")] = 1 - a; w[:, J.index("cape")] = a * (1 - c); w[:, J.index("cape2")] = a * c
    else: w[:, rigid(m["piv"])] = 1
    w /= np.maximum(w.sum(1, keepdims=True), 1e-6)
    # weld, then thin out in proportion (small trims keep a little more)
    q, inv = np.unique(np.round(v, 4), axis=0, return_inverse=True); tw = inv.reshape(-1)[t]; tw = tw[(tw[:, 0] != tw[:, 1]) & (tw[:, 1] != tw[:, 2]) & (tw[:, 0] != tw[:, 2])]
    cloth = m["piv"].startswith("cape") or m["part"] in ("scarf", "tunic", "cloth", "cape") or m["map"] == "tex1"   # thin cloth tears when it's thinned hard; the body under the plate hardly shows
    keep = min(1.0, max(TARGET / total * (2.6 if cloth else 1.0 if len(tw) < 9000 else 0.55), 60 / max(1, len(tw))))
    nv, nt = (q.astype(np.float32), tw) if keep >= 1 or len(tw) < 40 else fast_simplification.simplify(q.astype(np.float32), tw.astype(np.int32), target_reduction=1 - keep)
    used, nt = np.unique(nt, return_inverse=True); nv = nv[used]; nt = nt.reshape(-1, 3)
    _, near = cKDTree(v).query(nv, k=1)
    V.append(nv); C.append(col[near]); W.append(w[near]); T.append(nt + base); base += len(nv)
    print(m["kind"], m["piv"], m["part"], m["map"], "centre", v.mean(0).round(2), len(t), "->", len(nt), col.mean(0).round(2))
head = sum(len(T[i]) for i, q in enumerate([q for q in meshes if not q["piv"].startswith("shield") and len(q["t"])]) if q["piv"] == "bone:Head")
V, C, W, T = map(np.concatenate, (V, C, W, T))
V = V * [-1, 1, 1]; T = T[:, ::-1]                       # Unity's left hand to three's right
two = np.argsort(-W, 1)[:, :2]; w0 = np.take_along_axis(W, two, 1); w0 = w0[:, 0] / np.maximum(w0.sum(1), 1e-6)
assert len(V) < 65536
e = lambda a: base64.b64encode(a.tobytes()).decode()
js = dict(head=int(head), joints=[dict(n=n, p=J.index(par[n]) if n in par else -1, at=[round(float(-at[n][0]), 4), round(float(at[n][1]), 4), round(float(at[n][2]), 4)]) for n in J],
          pos=e(np.round(V * 12000).astype("<i2")), col=e(np.clip(C * 255, 0, 255).astype("u1")), ji=e(two.astype("u1")), jw=e((w0 * 255).astype("u1")), idx=e(T.astype("<u2")))
open(os.path.join(R, "Web/surf/knight.js"), "w").write("// the game's knight, slimmed down (Tools/art/knight_web.py)\nwindow.KNIGHT = " + json.dumps(js) + ";\n")
print("helm", head, "verts", len(V), "tris", len(T), "height", V[:, 1].min().round(3), V[:, 1].max().round(3))
