"""The people of Luminar, for Unity: the browser game's newest bodies (BODY3), exported to one data file.

  python3 Tools/art/people.py [path to the 3dlumi repo]   (default: ../zkleppe-alt/3dlumi beside this repo)

Reads (all CC0; licences copied beside the output):
  models/look3/body/      Quaternius, Universal Base Characters (male and female bodies, hair, eyebrows)
  models/look3/outfits/   Quaternius, Modular Character Outfits - Fantasy (the peasant and the ranger, men's)
  models/anim_ual.js      Quaternius, Universal Animation Library 1+2, already baked onto these bodies' bones by the
                          browser game (tools/anim/bake_ual.html): walk, jog, sprint, sneak, sword, guard, hits,
                          roll, jump, fall, land, death, talk, nod, head shake, sowing
Writes Assets/Luminar/Art/People/people.bytes (read by the menu builders, LuminarSceneBuilder.People.cs) and the
textures. Everything is converted to Unity's left-handed space here (x mirrored), so the C# side only copies numbers.

Women's clothes are made the browser's way (BODY3 "shells"): the body's own surface over a region, pushed out and
smoothed, skinned to the same bones; and a skirt, a flared tube from the waist to the ankles that follows both legs.
"""
import json, os, shutil, struct, sys, math
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
SRC = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else os.path.join(REPO, "..", "zkleppe-alt", "3dlumi"))
LOOK3 = os.path.join(SRC, "models", "look3")
OUT = os.path.join(REPO, "Assets", "Luminar", "Art", "People")
os.makedirs(OUT, exist_ok=True)

# ---------- glTF reading ----------
CT = {5126: np.float32, 5123: np.uint16, 5121: np.uint8, 5125: np.uint32, 5122: np.int16, 5120: np.int8}
NC = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}
class Gltf:
    def __init__(self, path):
        self.path = path; self.g = json.load(open(path)); self.dir = os.path.dirname(path)
        self.bufs = [open(os.path.join(self.dir, b["uri"]), "rb").read() for b in self.g["buffers"]]
        self.nodes = self.g["nodes"]; self.parent = {}
        for i, n in enumerate(self.nodes):
            for c in n.get("children", []): self.parent[c] = i
        self.byname = {n.get("name"): i for i, n in enumerate(self.nodes)}
    def acc(self, i):
        a = self.g["accessors"][i]; bv = self.g["bufferViews"][a["bufferView"]]
        dt = CT[a["componentType"]]; n = NC[a["type"]]; off = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
        stride = bv.get("byteStride", 0); item = np.dtype(dt).itemsize * n
        raw = self.bufs[bv["buffer"]]
        if stride and stride != item:
            arr = np.stack([np.frombuffer(raw, dt, n, off + k * stride) for k in range(a["count"])])
        else:
            arr = np.frombuffer(raw, dt, a["count"] * n, off).reshape(a["count"], n)
        arr = arr.astype(np.float64) if dt == np.float32 else arr.astype(np.int64)
        if a.get("normalized"):
            arr = arr / float(np.iinfo(dt).max)
        return arr
    def local(self, i):
        n = self.nodes[i]
        if "matrix" in n: return np.array(n["matrix"]).reshape(4, 4).T
        return trs(n.get("translation", [0, 0, 0]), n.get("rotation", [0, 0, 0, 1]), n.get("scale", [1, 1, 1]))
    def world(self, i):
        m = self.local(i)
        while i in self.parent:
            i = self.parent[i]; m = self.local(i) @ m
        return m

def qmat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
def trs(t, q, s):
    m = np.eye(4); m[:3, :3] = qmat(q) * np.array(s)[None, :]; m[:3, 3] = t; return m
def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return np.array([aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx,
                     aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz])
def qinv(q): return np.array([-q[0], -q[1], -q[2], q[3]])

# glTF is right-handed, Unity left-handed: mirror x. Points (-x, y, z); rotations (x, -y, -z, w); matrices S M S.
S = np.diag([-1.0, 1, 1, 1])
def up(p): p = np.array(p, float).copy(); p[..., 0] *= -1; return p
def uq(q): q = np.array(q, float).copy(); q[..., 1] *= -1; q[..., 2] *= -1; return q
def um(m): return S @ m @ S

# ---------- the bodies ----------
BODY = {"male": Gltf(os.path.join(LOOK3, "body", "Superhero_Male_FullBody.gltf")),
        "female": Gltf(os.path.join(LOOK3, "body", "Superhero_Female_FullBody.gltf"))}

def skeleton(G):
    """Armature and every joint, parents before children, with local TRS (Unity space)"""
    order = []
    def walk(i):
        order.append(i)
        for c in G.nodes[i].get("children", []):
            if "mesh" not in G.nodes[c]: walk(c)
    walk(G.byname["Armature"])
    bones = []
    for i in order:
        n = G.nodes[i]
        bones.append(dict(name=n["name"], parent=order.index(G.parent[i]) if i in G.parent and G.parent[i] in order else -1,
                          t=up(n.get("translation", [0, 0, 0])), r=uq(n.get("rotation", [0, 0, 0, 1])), s=np.array(n.get("scale", [1, 1, 1]), float),
                          node=i))
    return bones

SKEL = {k: skeleton(G) for k, G in BODY.items()}
assert [b["name"] for b in SKEL["male"]] == [b["name"] for b in SKEL["female"]], "the two bodies' skeletons differ"
BONE_NAMES = [b["name"] for b in SKEL["male"]]
BI = {n: i for i, n in enumerate(BONE_NAMES)}

MESHES = []   # dict(name, body, kind, mat, verts, normals, uvs, joints(Nx4 skeleton idx), weights, bindposes(Bx16), tris, attach)
def bind_world(body, name):
    G = BODY[body]; return G.world(G.byname[name])

def skinned_part(G, mesh_node, body, name, mat, keep=None):
    """a skinned primitive (or all of a mesh's primitives) of a glTF onto the shared skeleton, by joint names"""
    n = G.nodes[mesh_node]; skin = G.g["skins"][n["skin"]]
    jn = [G.nodes[j]["name"] for j in skin["joints"]]
    ibm = G.acc(skin["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1)
    # a bind pose for every skeleton bone: the part's own where it has the joint, else the body's
    bp = np.stack([np.linalg.inv(bind_world(body, b)) for b in BONE_NAMES])
    for k, j in enumerate(jn): bp[BI[j]] = ibm[k]
    out = []
    for pi, prim in enumerate(G.g["meshes"][n["mesh"]]["primitives"]):
        if keep is not None and pi not in keep: continue
        A = prim["attributes"]
        v = G.acc(A["POSITION"]); nr = G.acc(A["NORMAL"]); uv = G.acc(A["TEXCOORD_0"]) if "TEXCOORD_0" in A else np.zeros((len(v), 2))
        J = G.acc(A["JOINTS_0"]); W = G.acc(A["WEIGHTS_0"])
        J = np.vectorize(lambda k: BI[jn[k]])(J)
        W = W / np.maximum(W.sum(1, keepdims=True), 1e-9)
        tri = G.acc(prim["indices"]).reshape(-1, 3)
        pm = G.g["materials"][prim.get("material", 0)].get("name", "") if G.g.get("materials") else ""
        out.append(dict(name=name if len(out) == 0 else f"{name}.{pi}", body=body, kind="skinned", mat="skin" if "Regular" in pm else mat, verts=v, normals=nr, uvs=uv,
                        joints=J, weights=W, bindposes=bp, tris=tri, attach=""))
    return out

def rigid_part(path, body, name, mat, owner, attach="Head"):
    """an unskinned piece (hair, brows) set in the bind pose: carried by one bone"""
    G = Gltf(path); mn = next(i for i, n in enumerate(G.nodes) if "mesh" in n)
    M = G.world(mn); Hb = np.linalg.inv(bind_world(owner, attach)) @ M   # set in place on the head it was made for: the same seat on either
    out = []
    for prim in G.g["meshes"][G.nodes[mn]["mesh"]]["primitives"]:
        A = prim["attributes"]
        v = G.acc(A["POSITION"]); nr = G.acc(A["NORMAL"]); uv = G.acc(A["TEXCOORD_0"]) if "TEXCOORD_0" in A else np.zeros((len(v), 2))
        v = (Hb[:3, :3] @ v.T).T + Hb[:3, 3]; nr = (Hb[:3, :3] @ nr.T).T
        nr /= np.maximum(np.linalg.norm(nr, axis=1, keepdims=True), 1e-9)
        out.append(dict(name=name, body=body, kind="rigid", mat=mat, verts=v, normals=nr, uvs=uv, joints=None, weights=None,
                        bindposes=None, tris=G.acc(prim["indices"]).reshape(-1, 3), attach=attach))
    return out

REGION = {"Head": "Head", "neck_01": "Head", "spine_01": "Torso", "spine_02": "Torso", "spine_03": "Torso", "pelvis": "Hips", "root": "Hips",
          "clavicle_l": "Torso", "clavicle_r": "Torso", "upperarm_l": "UpperArms", "upperarm_r": "UpperArms", "lowerarm_l": "Forearms", "lowerarm_r": "Forearms",
          "thigh_l": "Thighs", "thigh_r": "Thighs", "calf_l": "Calves", "calf_r": "Calves", "foot_l": "Feet", "foot_r": "Feet", "ball_l": "Feet", "ball_r": "Feet",
          "ball_leaf_l": "Feet", "ball_leaf_r": "Feet"}
def region_of(bone): return REGION.get(bone, "Hands")   # (every finger bone, and the hands)
def split_skin(m):
    """the skin cut into regions by the bone each triangle mostly follows (head, torso, hips, upper arms, forearms,
    hands, thighs, calves, feet), so a look hides what its clothes cover, the way the browser's BODY3 does"""
    dom = np.array([BONE_NAMES[j] for j in m["joints"][np.arange(len(m["joints"])), m["weights"].argmax(1)]])
    reg = np.array([region_of(b) for b in dom])
    treg = []
    for t in m["tris"]:
        r = list(reg[t]); treg.append(max(set(r), key=r.count))
    treg = np.array(treg); out = []
    for r in sorted(set(treg)):
        tri = m["tris"][treg == r]; used = np.unique(tri); remap = -np.ones(len(m["verts"]), int); remap[used] = np.arange(len(used))
        q = dict(m); q.update(name=m["name"].split("/")[0] + "/Skin_" + r, verts=m["verts"][used], normals=m["normals"][used], uvs=m["uvs"][used],
                             joints=m["joints"][used], weights=m["weights"][used], tris=remap[tri])
        out.append(q)
    return out
SKIN_WHOLE = {}
for body, G in BODY.items():
    mats = [m.get("name", "") for m in G.g["materials"]]
    for i, n in enumerate(G.nodes):
        if "mesh" in n and "skin" in n:
            prim_mat = mats[G.g["meshes"][n["mesh"]]["primitives"][0].get("material", 0)]
            mat = "eyes" if "Eye" in prim_mat else "brow" if "Hair" in prim_mat else "skin"
            for part in skinned_part(G, i, body, f"{body}/{n['name']}", mat):
                if mat == "skin": SKIN_WHOLE[body] = part; MESHES.extend(split_skin(part))
                else: MESHES.append(part)
HAIR = {"Hair_Beard": ("beard", "male"), "Hair_Buns": ("hair", "female"), "Hair_Buzzed": ("hair", "male"), "Hair_BuzzedFemale": ("hair", "female"),
        "Hair_Long": ("hair", "female"), "Hair_SimpleParted": ("hair", "male")}   # (which head each was modelled on)
for body in BODY:
    for f, (mat, owner) in HAIR.items():
        MESHES.extend(rigid_part(os.path.join(LOOK3, "body", f + ".gltf"), body, f"{body}/{f}", mat, owner))
for f in sorted(os.listdir(os.path.join(LOOK3, "outfits"))):
    if f.endswith(".gltf"):
        G = Gltf(os.path.join(LOOK3, "outfits", f))
        mn = next(i for i, n in enumerate(G.nodes) if "mesh" in n)
        kit = "peasant" if "Peasant" in f else "ranger"
        MESHES.extend(skinned_part(G, mn, "male", "male/" + f[:-5], "outfit_" + kit))

# ---------- women's clothes: shells and a skirt (the browser's BODY3 way) ----------
def dominant(m): return np.array([BONE_NAMES[j] for j in m["joints"][np.arange(len(m["joints"])), m["weights"].argmax(1)]])
def shell(base, name, mat, bones, push, smooth=3, drop_y=None):
    dom = dominant(base)
    keep_v = np.isin(dom, bones)
    if drop_y is not None: keep_v &= base["verts"][:, 1] > drop_y
    tri = base["tris"][keep_v[base["tris"]].any(1)]   # any corner in: the seams overlap instead of gaping
    used = np.unique(tri); remap = -np.ones(len(base["verts"]), int); remap[used] = np.arange(len(used))
    v = base["verts"][used].copy(); nr = base["normals"][used].copy()
    t2 = remap[tri]
    # smooth the shape (cloth, not muscle): average with neighbours a few times
    nb = [set() for _ in range(len(v))]
    for a, b, c in t2: nb[a].update((b, c)); nb[b].update((a, c)); nb[c].update((a, b))
    for _ in range(smooth):
        v = np.array([v[list(s)].mean(0) * 0.5 + v[k] * 0.5 if s else v[k] for k, s in enumerate(nb)])
    v = v + nr * push
    return dict(name=name, body=base["body"], kind="skinned", mat=mat, verts=v, normals=nr, uvs=base["uvs"][used],
                joints=base["joints"][used], weights=base["weights"][used], bindposes=base["bindposes"], tris=t2, attach="")

def skirt(base, name, mat, top=None, bottom=0.14, rings=11, seg=28, flare=1.55):
    """a flared tube from the waist to the ankles: its upper rings ride the pelvis, the lower ones share both legs"""
    v_ = base["verts"]; dom = dominant(base)
    hips = v_[np.isin(dom, ["pelvis", "thigh_l", "thigh_r"])]
    top = top if top is not None else float(np.percentile(hips[:, 1], 92))
    cx, cz = float(hips[:, 0].mean()), float(hips[:, 2].mean())
    V, N, UV, J, W = [], [], [], [], []
    for r in range(rings):
        t = r / (rings - 1); y = top + (bottom - top) * t
        band = v_[(np.abs(v_[:, 1] - y) < 0.04) & np.isin(dom, ["pelvis", "thigh_l", "thigh_r", "calf_l", "calf_r", "spine_01"])]
        rx = (np.abs(band[:, 0] - cx).max() if len(band) else 0.16) + 0.02
        rz = (np.abs(band[:, 2] - cz).max() if len(band) else 0.12) + 0.02
        rx = max(rx, 0.17 * (1 + (flare - 1) * t)); rz = max(rz, 0.14 * (1 + (flare - 1) * t))
        for k in range(seg + 1):
            a = 2 * math.pi * k / seg; x, z = cx + rx * math.sin(a), cz + rz * math.cos(a)
            V.append([x, y, z]); N.append([math.sin(a), 0.1, math.cos(a)]); UV.append([k / seg, 1 - t])
            side = 0.5 + 0.5 * math.sin(a)                       # +x side: glTF's left (l); the legs share the rest
            hip = max(0.0, 1 - t * 2.2)                          # the waist rides the pelvis
            leg = "thigh" if t < 0.55 else "calf"
            wl, wr = (1 - hip) * (0.15 + 0.7 * side), (1 - hip) * (0.15 + 0.7 * (1 - side))
            J.append([BI["pelvis"], BI[f"{leg}_l"], BI[f"{leg}_r"], BI["pelvis"]]); W.append([hip, wl, wr, 0.0])
    T = []
    for r in range(rings - 1):
        for k in range(seg):
            a, b = r * (seg + 1) + k, r * (seg + 1) + k + 1; c, d = a + seg + 1, b + seg + 1
            T += [[a, c, b], [b, c, d]]
    W = np.array(W); W /= W.sum(1, keepdims=True)
    N = np.array(N); N /= np.linalg.norm(N, axis=1, keepdims=True)
    return dict(name=name, body=base["body"], kind="skinned", mat=mat, verts=np.array(V), normals=N, uvs=np.array(UV),
                joints=np.array(J), weights=W, bindposes=base["bindposes"], tris=np.array(T), attach="", twoSided=True)

for body in BODY:
    base = SKIN_WHOLE[body]
    MESHES.append(shell(base, f"{body}/Shell_Top", "top", ["spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "upperarm_l", "upperarm_r", "pelvis"], 0.014))
    MESHES.append(shell(base, f"{body}/Shell_LongTop", "top", ["spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r", "pelvis"], 0.014))
    MESHES.append(shell(base, f"{body}/Shell_Legs", "bottom", ["thigh_l", "thigh_r", "calf_l", "calf_r"], 0.012))
    MESHES.append(shell(base, f"{body}/Shell_Boots", "boot", ["foot_l", "foot_r", "ball_l", "ball_r"], 0.014))
    MESHES.append(skirt(base, f"{body}/Skirt", "bottom"))

# ---------- the knight's plate on his own body (the browser's BODY3.hero) ----------
# Steel shells over the thighs, the shins, the upper arms, the forearms and the feet, each edged in two rings of gold; and
# the knee and elbow cops (a steel dome with a gold rim) riding the shin and forearm bones. The sculpted helm, pauldrons,
# gauntlets, breastplate, surcoat, cowl, belt, cape and shield go on over them (Art/Knight).
def rings(m, width=0.016, lift=0.004):
    """the gold trim: a thin band laid along each open edge of a plate, a little proud of it"""
    from collections import Counter
    _, weld = np.unique(np.round(m["verts"] / 1e-4).astype(np.int64), axis=0, return_inverse=True)
    weld = weld.ravel(); e = Counter(); third = {}
    for a, b, c in m["tris"]:
        for x, y, z in ((a, b, c), (b, c, a), (c, a, b)):
            k = (min(weld[x], weld[y]), max(weld[x], weld[y])); e[k] += 1; third[k] = (x, y, z)
    V, N, J, W, T = [], [], [], [], []
    for k, cnt in e.items():
        if cnt != 1: continue
        x, y, z = third[k]
        mid = (m["verts"][x] + m["verts"][y]) / 2; inward = m["verts"][z] - mid
        nrm = (m["normals"][x] + m["normals"][y]) / 2; nrm /= max(np.linalg.norm(nrm), 1e-9)
        inward -= nrm * (inward @ nrm); L = np.linalg.norm(inward)
        if L < 1e-6: continue
        inward /= L
        o = len(V)
        for src in (x, y):
            for w_ in (0.0, width):
                V.append(m["verts"][src] + inward * w_ + m["normals"][src] * lift); N.append(m["normals"][src])
                J.append(m["joints"][src]); W.append(m["weights"][src])
        # the quad faces the way the plate's own triangle (x, y, z) does
        T += [[o, o + 2, o + 1], [o + 1, o + 2, o + 3]]
    return dict(m, verts=np.array(V), normals=np.array(N), uvs=np.zeros((len(V), 2)), joints=np.array(J), weights=np.array(W),
                tris=np.array(T), twoSided=True)
base = SKIN_WHOLE["male"]
for nm, bones, push, smooth in (("Thigh", ["thigh_l", "thigh_r"], 0.026, 10), ("Shin", ["calf_l", "calf_r"], 0.024, 10),
                                ("UpperArm", ["upperarm_l", "upperarm_r"], 0.022, 10), ("Forearm", ["lowerarm_l", "lowerarm_r"], 0.024, 10),
                                ("Foot", ["foot_l", "foot_r", "ball_l", "ball_r"], 0.018, 4)):
    plate = shell(base, f"male/Plate_{nm}", "plate", bones, push, smooth)
    MESHES.append(plate)
    trim = rings(plate); trim.update(name=f"male/Trim_{nm}", mat="plate_gold"); MESHES.append(trim)

def dome(r, fwd, up_, bone, name):
    """a cop: a squashed steel dome on the joint, a gold ring round it (rigid, on the bone below the joint)"""
    G = BODY["male"]; J = G.world(G.byname[bone])[:3, 3]
    out = []
    for part, mat in (("dome", "plate"), ("ring", "plate_gold")):
        V, N, T = [], [], []
        if part == "dome":
            for i in range(9):
                th = math.pi / 2 * i / 8
                for k in range(17):
                    ph = 2 * math.pi * k / 16; d = np.array([math.cos(th) * math.cos(ph), math.cos(th) * math.sin(ph), math.sin(th)])
                    V.append(d * [r, r * 1.1, r * 0.75]); N.append(d / [1, 1.1, 0.75])
            for i in range(8):
                for k in range(16):
                    a = i * 17 + k; T += [[a, a + 17, a + 1], [a + 1, a + 17, a + 18]]
        else:
            R, rr = r * 1.02, r * 0.13
            for i in range(21):
                ph = 2 * math.pi * i / 20
                for k in range(7):
                    th = 2 * math.pi * k / 6; d = np.array([math.cos(ph), math.sin(ph), 0.0]); c = d * R
                    nrm = d * math.cos(th) + np.array([0, 0, math.sin(th)])
                    V.append(c + nrm * rr); N.append(nrm)
            for i in range(20):
                for k in range(6):
                    a = i * 7 + k; T += [[a, a + 7, a + 1], [a + 1, a + 7, a + 8]]
        V = np.array(V); N = np.array(N); N /= np.linalg.norm(N, axis=1, keepdims=True)
        sgn = 1 if fwd > 0 else -1                       # the dome bulges out along +z (front, the knee) or -z (back, the elbow)
        V[:, 2] *= sgn; N[:, 2] *= sgn
        V = V + J + [0, up_, fwd]                         # in the bind pose (glTF space), then into the bone's own frame
        Hb = np.linalg.inv(G.world(G.byname[bone]))
        V = (Hb[:3, :3] @ V.T).T + Hb[:3, 3]; N = (Hb[:3, :3] @ N.T).T
        T = np.array(T) if sgn > 0 else np.array(T)[:, [0, 2, 1]]
        out.append(dict(name=f"male/{name}_{part}", body="male", kind="rigid", mat=mat, verts=V, normals=N, uvs=np.zeros((len(V), 2)),
                        joints=None, weights=None, bindposes=None, tris=T, attach=bone))
    return out
for sd in ("l", "r"):
    MESHES.extend(dome(0.05, 0.062, 0.012, f"calf_{sd}", f"Poleyn_{sd}"))
    MESHES.extend(dome(0.04, -0.05, 0.008, f"lowerarm_{sd}", f"Couter_{sd}"))

# ---------- the clips: baked onto these bones by the browser (anim_ual.js) ----------
js = open(os.path.join(SRC, "models", "anim_ual.js")).read()
UAL = json.loads(js[js.index("{"):js.rindex("}") + 1])
MAPB = {"Hips": "pelvis", "Spine": "spine_01", "Spine1": "spine_02", "Spine2": "spine_03", "Neck": "neck_01", "Head": "Head",
        "LeftShoulder": "clavicle_l", "LeftArm": "upperarm_l", "LeftForeArm": "lowerarm_l", "LeftHand": "hand_l",
        "RightShoulder": "clavicle_r", "RightArm": "upperarm_r", "RightForeArm": "lowerarm_r", "RightHand": "hand_r",
        "LeftUpLeg": "thigh_l", "LeftLeg": "calf_l", "LeftFoot": "foot_l", "LeftToeBase": "ball_l",
        "RightUpLeg": "thigh_r", "RightLeg": "calf_r", "RightFoot": "foot_r", "RightToeBase": "ball_r"}
LOOP = {"idle", "idleCalm", "walk", "sneak", "sneakIdle", "run", "runCalm", "sprint", "block", "jump", "fall", "plant", "talk"}
GM = BODY["male"]; root_w = GM.world(GM.byname["root"]); root_inv = np.linalg.inv(root_w)
rq = np.array(GM.nodes[GM.byname["root"]].get("rotation", [0, 0, 0, 1])); rq_inv = qinv(rq)
CLIPS = []
for cname, c in UAL["clips"].items():
    T = np.array(c["T"]); n = len(T); bones = []
    for bi, (bname, *_r) in enumerate(UAL["bones"]):
        q = np.array(c["q"][bi]).reshape(n, 4)
        tgt = MAPB[bname]
        if tgt == "pelvis":   # baked in the scene's space: into the root bone's
            q = np.array([qmul(rq_inv, x) for x in q])
            p = np.array(c["p"]).reshape(n, 3); p = (root_inv[:3, :3] @ p.T).T + root_inv[:3, 3]
            bones.append(dict(bone=tgt, q=uq(q), p=up(p)))
        else:
            bones.append(dict(bone=tgt, q=uq(q), p=None))
    for b in bones:   # one hemisphere, frame to frame (no flips when Unity interpolates)
        for k in range(1, n):
            if np.dot(b["q"][k], b["q"][k - 1]) < 0: b["q"][k] = -b["q"][k]
    CLIPS.append(dict(name=cname, length=float(c["dur"]), times=T, loop=cname in LOOP, bones=bones))

# ---------- write ----------
def wstr(f, s): b = s.encode("utf-8"); f.write(struct.pack("<H", len(b))); f.write(b)
def warr(f, a, dt="<f4"): a = np.ascontiguousarray(a, dtype=dt); f.write(struct.pack("<I", a.size)); f.write(a.tobytes())
with open(os.path.join(OUT, "people.bytes"), "wb") as f:
    f.write(b"LUMP"); f.write(struct.pack("<I", 1))
    f.write(struct.pack("<I", len(SKEL)))
    for body, bones in SKEL.items():
        wstr(f, body); f.write(struct.pack("<I", len(bones)))
        for b in bones:
            wstr(f, b["name"]); f.write(struct.pack("<i", b["parent"]))
            f.write(struct.pack("<10f", *b["t"], *b["r"], *b["s"]))
    f.write(struct.pack("<I", len(MESHES)))
    for m in MESHES:
        wstr(f, m["name"]); wstr(f, m["body"]); wstr(f, m["kind"]); wstr(f, m["mat"]); wstr(f, m["attach"])
        f.write(struct.pack("<B", 1 if m.get("twoSided") else 0))
        warr(f, up(m["verts"])); warr(f, up(m["normals"]))
        warr(f, np.c_[m["uvs"][:, 0], 1 - m["uvs"][:, 1]])            # glTF's v runs down the image, Unity's up
        warr(f, m["tris"][:, [0, 2, 1]], "<i4")                         # mirrored: the winding turns over
        if m["kind"] == "skinned":
            warr(f, m["joints"], "<i4"); warr(f, m["weights"])
            warr(f, np.stack([um(b) for b in m["bindposes"]]).transpose(0, 2, 1).reshape(-1))   # column-major, as Unity's Matrix4x4
        else:
            warr(f, np.zeros(0), "<i4"); warr(f, np.zeros(0)); warr(f, np.zeros(0))
    f.write(struct.pack("<I", len(CLIPS)))
    for c in CLIPS:
        wstr(f, c["name"]); f.write(struct.pack("<fB", c["length"], 1 if c["loop"] else 0)); warr(f, c["times"])
        f.write(struct.pack("<I", len(c["bones"])))
        for b in c["bones"]:
            wstr(f, b["bone"]); warr(f, b["q"]); warr(f, b["p"] if b["p"] is not None else np.zeros(0))

for t in ["T_Eye_Brown.png"]: shutil.copy(os.path.join(LOOK3, "body", t), os.path.join(OUT, t))
for t in ["T_Peasant_BaseColor.jpg", "T_Ranger_BaseColor.jpg"]: shutil.copy(os.path.join(LOOK3, "outfits", t), os.path.join(OUT, t))
for t in ["LICENSE-universal-base-characters.txt", "LICENSE-modular-character-outfits-fantasy.txt", "LICENSE-universal-animation-library.txt"]:
    shutil.copy(os.path.join(LOOK3, t), os.path.join(OUT, t))
size = os.path.getsize(os.path.join(OUT, "people.bytes"))
print(f"people.bytes: {len(SKEL)} skeletons of {len(BONE_NAMES)} bones, {len(MESHES)} meshes "
      f"({sum(len(m['verts']) for m in MESHES)} vertices), {len(CLIPS)} clips; {size / 1e6:.1f} MB")
print("meshes:", ", ".join(f"{m['name']}[{m['mat']}]" for m in MESHES))
