"""The family for the phone's Homestead: the same CC0 bodies the Unity villagers wear (Assets/Luminar/Art/People/people.bytes),
dressed by name, their arms brought down to the sides as LuminarBody has them, thinned, coloured by vertex, and skinned to the
knight's joints. Writes Web/homestead/folk.js. Needs numpy, scipy, pillow, fast-simplification."""
import struct, os, json, base64
import numpy as np
from PIL import Image
from scipy.spatial import cKDTree
import fast_simplification
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."); A = os.path.join(R, "Assets/Luminar/Art/People")
b = open(os.path.join(A, "people.bytes"), "rb").read(); o = 8
def u(f):
    global o; r = struct.unpack_from("<" + f, b, o); o += struct.calcsize("<" + f); return r if len(r) > 1 else r[0]
def s():
    global o; n = u("H"); v = b[o:o + n].decode(); o += n; return v
def a(t="<f4"):
    global o; n = u("I"); v = np.frombuffer(b, t, n, o); o += 4 * n; return v
skel, mesh = {}, {}
for _ in range(u("I")):
    n = s(); skel[n] = [(s(), u("i"), u("10f")) for _ in range(u("I"))]
for _ in range(u("I")):
    n, body, kind, mat, att = [s() for _ in range(5)]; u("B"); v, nn, uv, t, j, w, bp = a(), a(), a(), a("<i4"), a("<i4"), a(), a()
    mesh[n] = dict(kind=kind, mat=mat, att=att, v=v.reshape(-1, 3).astype(float), uv=uv.reshape(-1, 2), t=t.reshape(-1, 3), j=j.reshape(-1, 4), w=w.reshape(-1, 4).astype(float), bp=bp.reshape(-1, 4, 4).transpose(0, 2, 1).astype(float))
def rot(q): x, y, z, w = q; return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
def turn(p, q):   # the turn taking direction p to q
    p, q = p / np.linalg.norm(p), q / np.linalg.norm(q); c = np.cross(p, q); d = p @ q; k = np.array([[0, -c[2], c[1]], [c[2], 0, -c[0]], [-c[1], c[0], 0]]); return np.eye(3) + k + k @ k / (1 + d)
def posed(body):  # every bone in the rig's rest: arms and legs straight down (LuminarSceneBuilder.People.cs, WearBody)
    sk = skel[body]; name = [q[0] for q in sk]; loc = []
    for _, _, v in sk: m = np.eye(4); m[:3, :3] = rot(v[3:7]) * np.array(v[7:10]); m[:3, 3] = v[:3]; loc.append(m)
    G = []
    for i, (_, p, _) in enumerate(sk): G.append(loc[i] if p < 0 else G[p] @ loc[i])
    def under(i, r):
        while i >= 0:
            if i == r: return True
            i = sk[i][1]
        return False
    def aim(x, y, d):
        i, k = name.index(x), name.index(y); at = G[i][:3, 3].copy(); T = turn(G[k][:3, 3] - at, np.array(d, float)); 
        for q in range(len(sk)):
            if under(q, i): G[q] = G[q].copy(); G[q][:3, 3] = at + T @ (G[q][:3, 3] - at); G[q][:3, :3] = T @ G[q][:3, :3]
    sd = np.sign(G[name.index("upperarm_l")][0, 3])
    for q, e in (("l", sd), ("r", -sd)):
        aim(f"upperarm_{q}", f"lowerarm_{q}", (0.12 * e, -1, 0)); aim(f"lowerarm_{q}", f"hand_{q}", (0.04 * e, -1, 0)); aim(f"hand_{q}", f"middle_01_{q}", (0, -1, 0)); aim(f"thigh_{q}", f"calf_{q}", (0.03 * e, -1, 0)); aim(f"calf_{q}", f"foot_{q}", (0, -1, 0))
    return name, G
J = ["pelvis", "spine_02", "spine_03", "Head", "upperarm_l", "lowerarm_l", "hand_l", "upperarm_r", "lowerarm_r", "hand_r", "thigh_l", "calf_l", "foot_l", "thigh_r", "calf_r", "foot_r"]
PAR = dict(spine_02="pelvis", spine_03="spine_02", Head="spine_03")
for q in "lr": PAR.update({f"upperarm_{q}": "spine_03", f"lowerarm_{q}": f"upperarm_{q}", f"hand_{q}": f"lowerarm_{q}", f"thigh_{q}": "pelvis", f"calf_{q}": f"thigh_{q}", f"foot_{q}": f"calf_{q}"})
def joint(sk, n):
    if n in ("neck_01", "clavicle_l", "clavicle_r"): return 2
    par = {q[0]: sk[q[1]][0] if q[1] >= 0 else "" for q in sk}
    while n and n not in J: n = par[n]
    return J.index(n) if n else 0
FACE = ["Skin_Head", "Eyes", "Eyebrows"]; PEAS = ["Male_Peasant_Arms", "Male_Peasant_Arms.1", "Male_Peasant_Body", "Male_Peasant_Legs", "Male_Peasant_Feet"]; RANG = ["Male_Ranger_Arms", "Male_Ranger_Arms.1", "Male_Ranger_Body", "Male_Ranger_Legs", "Male_Ranger_Feet_Boots"]; GOWN = ["Skin_Hands", "Shell_LongTop", "Skirt", "Shell_Legs", "Shell_Boots"]
F1, F2, F3 = "#f1c29a", "#e8b48a", "#f4cfae"
WHO = {   # body, parts, skin, hair, top, skirt, dye, scale, head
    "aldric": ("male", FACE + RANG + ["Hair_SimpleParted", "Hair_Beard"], F2, "#8d8780", "", "", "#aebbd6", 1.0, 1.0),
    "elara": ("female", FACE + GOWN + ["Hair_Buns"], F1, "#6b4a30", "#5c7294", "#4a3a2e", "", 0.97, 1.0),
    "tobias": ("male", FACE + PEAS + ["Hair_Buzzed", "Hair_Beard"], F2, "#dcdce0", "", "", "#d6cfc2", 0.97, 1.0),
    "mara": ("female", FACE + GOWN + ["Hair_Long"], F1, "#7a4a28", "#b8503c", "#6a4030", "", 0.62, 1.18),
    "tobiah": ("male", FACE + PEAS + ["Hair_SimpleParted"], F1, "#6b4526", "", "", "#a8c890", 0.60, 1.2),
    "madison": ("female", FACE + GOWN + ["Hair_Long"], F3, "#d0a050", "#f2ead8", "#8a3a5a", "", 0.96, 1.0),
    "matthew": ("male", FACE + RANG + ["Hair_SimpleParted"], F1, "#3a2618", "", "", "#d8b8a0", 0.96, 1.0),
    "joshua": ("male", FACE + RANG + ["Hair_Buzzed", "Hair_Beard"], "#c68e62", "#241c16", "", "", "#c0c4d0", 1.03, 1.0),
    "hal": ("male", FACE + PEAS + ["Hair_SimpleParted"], F2, "#a86a32", "", "", "#e8c890", 1.0, 1.0)}
hexc = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])
TEX = {k: np.asarray(Image.open(os.path.join(A, f)).convert("RGB")) / 255 for k, f in dict(eyes="T_Eye_Brown.png", outfit_peasant="T_Peasant_BaseColor.jpg", outfit_ranger="T_Ranger_BaseColor.jpg").items()}
e64 = lambda q: base64.b64encode(q.tobytes()).decode(); out = {}; POSE = {k: posed(k) for k in skel}
for who, (body, parts, skin, hair, top, skirt, dye, scale, big) in WHO.items():
    name, G = POSE[body]; sk = skel[body]; B2J = np.array([joint(sk, n) for n in name]); hd = G[name.index("Head")][:3, 3]; V, C, W, T = [], [], [], []; base = 0
    for p in parts:
        m = mesh[f"{body}/{p}"]; n = len(m["v"]); h = np.c_[m["v"], np.ones(n)]; w = np.zeros((n, 16))
        if m["kind"] == "skinned":
            M = np.stack([G[i] @ m["bp"][i] for i in range(len(G))]); v = np.einsum("nk,nkij,nj->ni", m["w"], M[m["j"]], h)[:, :3]
            for k in range(4): np.add.at(w, (np.arange(n), B2J[m["j"][:, k]]), m["w"][:, k])
        else: v = (h @ G[name.index(m["att"])].T)[:, :3]; w[:, 3] = 1
        w /= np.maximum(w.sum(1, keepdims=True), 1e-6); v = v + (v - hd) * (big - 1) * w[:, 3:4]
        c = dict(skin=skin, brow=hair, hair=hair, beard=hair, top=top, bottom=skirt, boot="#3a2a20").get(m["mat"]); col = np.tile(hexc(c) if c else np.ones(3) * (hexc(dye) if m["mat"] != "eyes" and dye else 1), (n, 1))
        if m["mat"] in TEX: im = TEX[m["mat"]]; H, L = im.shape[:2]; col = col * im[((1 - m["uv"][:, 1] % 1) * (H - 1)).astype(int), ((m["uv"][:, 0] % 1) * (L - 1)).astype(int)] * (1 if m["mat"] == "eyes" else 1.35)
        if p == "Skin_Head":   # a little colour in the cheeks and lips
            pass
        q, inv = np.unique(np.round(v, 5), axis=0, return_inverse=True); t = inv.reshape(-1)[m["t"]]; t = t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2])]
        keep = {"Skin_Head": .8, "Eyes": 1, "Eyebrows": .35, "Skin_Hands": .22, "Skirt": 1}.get(p, .13 if "Boots" in p and body == "male" else .24 if ".1" in p else .42 if "Hair" in p else .5)
        nv, nt = (q.astype(np.float32), t) if keep >= 1 else fast_simplification.simplify(q.astype(np.float32), t.astype(np.int32), target_reduction=1 - keep)
        use, nt = np.unique(nt, return_inverse=True); nv = nv[use]; nt = nt.reshape(-1, 3); near = cKDTree(v).query(nv)[1]; V.append(nv); C.append(col[near]); W.append(w[near]); T.append(nt + base); base += len(nv)
    if who == "madison":   # a plain gold circlet
        k = 28; r = []; cc = hd + np.array([0, 0.155, 0.012]) * 1; an = np.arange(k) * 2 * np.pi / k
        for dy, rr in ((-0.008, 1.0), (0.008, 1.0)): r.append(np.c_[cc[0] + np.sin(an) * 0.094 * rr, np.full(k, cc[1] + dy) + 0.014 * np.maximum(0, np.cos(an)) ** 6, cc[2] + np.cos(an) * 0.112 * rr])
        f = [];
        for i in range(k): j = (i + 1) % k; f += [[i, j, k + i], [j, k + j, k + i]]
        w = np.zeros((2 * k, 16)); w[:, 3] = 1; V.append(np.concatenate(r)); C.append(np.tile(hexc("#f0c040"), (2 * k, 1))); W.append(w); T.append(np.array(f) + base)
    V, C, W, T = map(np.concatenate, (V, C, W, T)); V = V * [-1, 1, 1]; T = T[:, ::-1]; two = np.argsort(-W, 1)[:, :2]; w0 = np.take_along_axis(W, two, 1); w0 = w0[:, 0] / np.maximum(w0.sum(1), 1e-6); at = {n: G[name.index(n)][:3, 3] for n in J}
    out[who] = dict(scale=scale, joints=[dict(n=n, p=J.index(PAR[n]) if n in PAR else -1, at=[round(float(-at[n][0]), 4), round(float(at[n][1]), 4), round(float(at[n][2]), 4)]) for n in J], pos=e64(np.round(V * 12000).astype("<i2")), col=e64(np.clip(C * 255, 0, 255).astype("u1")), ji=e64(two.astype("u1")), jw=e64((w0 * 255).astype("u1")), idx=e64(T.astype("<u2")))
    print(who, len(V), len(T), V.min(0).round(2), V.max(0).round(2))
open(os.path.join(R, "Web/homestead/folk.js"), "w").write("// the family, slimmed down for the phone (Tools/art/folk_web.py)\nwindow.FOLK = " + json.dumps(out, separators=(",", ":")) + ";\n")
