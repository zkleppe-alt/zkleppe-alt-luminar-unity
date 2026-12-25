"""The browser game's knight, as captured (Tools/art/capture/capture_knight.py), made into Assets/Luminar/Art/Knight/hero.bytes.

  python3 Tools/art/knight_browser.py

What the browser game took many versions to get right comes across as it is: the body fitted to his rig, every piece of
the Templar set measured and seated on that body (the helm settled onto his head, the pauldrons onto his shoulders, the
cowl, tabard, belt and skirts conformed round him, the arm and leg plate, gauntlets and sabatons), the faceted great helm
and plume, the cape, and the shield with Zak's crest. The builder (LuminarSceneBuilder.Knight.cs) puts the rig's joints
where the browser's are, poses his skeleton exactly as the browser had it at rest, and hangs each piece where it hung.
All positions here are in the knight's own space (his root at his feet), mirrored for Unity's left-handed space and
scaled so the top of his helm stands at 1.8 m (LuminarScale.KnightHeight).
"""
import base64, json, os, struct
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
D = json.load(open(os.path.join(HERE, "capture", "browser_knight.json")))
OUT = os.path.join(REPO, "Assets", "Luminar", "Art", "Knight")
os.makedirs(OUT, exist_ok=True)
CAPE_HINGE = 0.45   # metres (browser) below the cape's joint where its lower length hinges

def dec(s, dt): return np.frombuffer(base64.b64decode(s), dt)
def qm(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
PV = D["pivots"]
def to_knight(m, V):
    """a rigid piece's points, from its joint's frame into the knight's"""
    if m["piv"] not in PV: return V      # (a piece on a bone was captured in his own space)
    P = PV[m["piv"]]
    return (qm(P["q"]) @ (V * P["s"]).T).T + P["p"]

def bone_of(V):
    """The browser hangs each finished plate from the BONE under it (armor.js onBones), which the capture wrote down only as
    "root". Which bone, from where the piece sits at rest; "half:" is a pauldron, which takes 0.6 of the arm's turn."""
    x, y, z = V.mean(0); s = "l" if x > 0 else "r"; ax = abs(x)
    if y > 1.36 and ax < 0.16: return "bone:Head"
    if ax > 0.19 and y > 1.12: return ("half:" if ax > 0.255 or y > 1.355 else "bone:") + "upperarm_" + s
    if ax > 0.19 and y > 0.87: return "bone:lowerarm_" + s
    return "bone:pelvis"

BI = {b["name"]: i for i, b in enumerate(D["bones"])}
def spine_follow(rec):
    """The browser hangs the tabard 0.9 from the hips, all the way up: fine for a man standing straight, but when he bends (a
    crouch, a slide, a surfboard) his chest comes through it. Above the belt that share goes to the spine, by height; at rest
    nothing moves."""
    y = rec["v"][:, 1]; a = np.clip((y - 0.95) / 0.17, 0, 1); b = np.clip((y - 1.12) / 0.18, 0, 1)
    pel = (rec["bi"] == BI["pelvis"]) & (rec["bw"] > 0); held = (rec["bw"] * pel).sum(1)
    go = (held > 0.6) & (a > 0) & (rec["part"] != "")     # (only the tabard's pieces; the body and plate keep their own)
    if not go.any(): return
    W = np.zeros((len(y), len(D["bones"])))
    for k in range(4): np.add.at(W, (np.arange(len(y)), rec["bi"][:, k]), rec["bw"][:, k])
    W[go, BI["pelvis"]] -= held[go] * a[go]
    W[go, BI["spine_02"]] += held[go] * a[go] * (1 - b[go]); W[go, BI["spine_03"]] += held[go] * a[go] * b[go]
    bi = np.argsort(-W, 1)[:, :4]; bw = np.take_along_axis(W, bi, 1); bw /= np.maximum(bw.sum(1, keepdims=True), 1e-9)
    rec["bi"] = np.where(go[:, None], bi, rec["bi"]).astype(np.int32); rec["bw"] = np.where(go[:, None], bw, rec["bw"]).astype(np.float32)
    rec["followed"] = int(go.sum())

meshes = []
for m in D["meshes"]:
    V = dec(m["v"], np.float32).reshape(-1, 3).astype(float)
    I = dec(m["i"], np.uint32).reshape(-1, 3).astype(np.int64)
    rec = dict(kind=m["kind"], part=m["part"] or "", mtype=m["mtype"], col=m["col"], two=m["side"] == 2, map=m.get("map") or "")
    rec["uv"] = dec(m["uv"], np.float32).reshape(-1, 2) if "uv" in m else None
    rec["c3"] = dec(m["c3"], np.float32).reshape(-1, 3) if ("c3" in m and m.get("vc")) else None
    if m["kind"] == "rigid" and m["piv"] == "root": m["piv"] = bone_of(V)
    if m["kind"] == "rigid":
        P = PV.get(m["piv"]); R = qm(P["q"]) if P else np.eye(3)
        rec["v"] = to_knight(m, V); rec["n"] = (R @ dec(m["n"], np.float32).reshape(-1, 3).T).T
        rec["piv"] = m["piv"]
    else:
        rec["v"] = V; rec["n"] = None; rec["piv"] = ""
        rec["bi"] = dec(m["bi"], np.uint16).reshape(-1, 4).astype(np.int32); rec["bw"] = dec(m["bw"], np.float32).reshape(-1, 4)
        spine_follow(rec)
    rec["t"] = I
    meshes.append(rec)

# the cape's lower length rides its own hinge (the rig flutters the two)
capeP = np.array(PV["cape"]["p"]) if "cape" in PV else None
out = []
for r in meshes:
    if r["kind"] == "rigid" and r["piv"] in ("cape", "capeP") and capeP is not None:
        cy = r["v"][r["t"]].mean(1)[:, 1]
        for piv, keep in (("cape", cy >= capeP[1] - CAPE_HINGE), ("cape2", cy < capeP[1] - CAPE_HINGE)):
            tt = r["t"][keep]
            if not len(tt): continue
            used = np.unique(tt); remap = -np.ones(len(r["v"]), np.int64); remap[used] = np.arange(len(used))
            q = dict(r); q.update(piv=piv, v=r["v"][used], n=r["n"][used], t=remap[tt],
                                  uv=r["uv"][used] if r["uv"] is not None else None, c3=r["c3"][used] if r["c3"] is not None else None)
            out.append(q)
        continue
    out.append(r)
meshes = out

# smooth normals for the skinned pieces (welded across their seams), facing the way their triangles do
for r in meshes:
    if r["n"] is not None: continue
    V, T = r["v"], r["t"]
    _, w = np.unique(np.round(V / 1e-5).astype(np.int64), axis=0, return_inverse=True); w = w.ravel()
    fn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])
    acc = np.zeros((w.max() + 1, 3))
    for k in range(3): np.add.at(acc, w[T[:, k]], fn)
    n = acc[w]; r["n"] = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)

# his height: the top of the helm (not the plume)
top = max(float(r["v"][:, 1].max()) for r in meshes if r["piv"] not in ("plume",) and r["part"] not in ("hair", "plume", "hair2"))
KH = 1.8
S = KH / top
def U(p): p = np.array(p, float) * S; p[..., 0] *= -1; return p        # into Unity: mirrored and scaled
def UQ(q): q = np.array(q, float); return np.array([q[0], -q[1], -q[2], q[3]])
def UN(n): n = np.array(n, float).copy(); n[..., 0] *= -1; return n

def wstr(f, x): b = x.encode(); f.write(struct.pack("<H", len(b))); f.write(b)
def warr(f, a, dt="<f4"): a = np.ascontiguousarray(a, dtype=dt); f.write(struct.pack("<I", a.size)); f.write(a.tobytes())
with open(os.path.join(OUT, "hero.bytes"), "wb") as f:
    f.write(b"LUMH"); f.write(struct.pack("<If", 1, S))
    f.write(struct.pack("<I", len(PV)))
    for name, P in PV.items():
        wstr(f, name); f.write(struct.pack("<3f", *U(P["p"])))
    f.write(struct.pack("<I", len(D["bones"])))
    for b in D["bones"]:
        wstr(f, b["name"]); wstr(f, b["parent"] or "")
        f.write(struct.pack("<7f", *U(b["p"]), *UQ(b["q"])))
    f.write(struct.pack("<I", len(meshes)))
    for r in meshes:
        wstr(f, r["kind"]); wstr(f, r["piv"]); wstr(f, r["part"]); wstr(f, r["mtype"]); wstr(f, r["map"])
        f.write(struct.pack("<IB", r["col"], 1 if r["two"] else 0))
        warr(f, U(r["v"])); warr(f, UN(r["n"])); warr(f, r["t"][:, [0, 2, 1]], "<i4")
        warr(f, r["uv"] if r["uv"] is not None else np.zeros(0))
        warr(f, r["c3"] if r["c3"] is not None else np.zeros(0))
        if r["kind"] == "skin": warr(f, r["bi"], "<i4"); warr(f, r["bw"])
        else: warr(f, np.zeros(0), "<i4"); warr(f, np.zeros(0))
for k, v in D["textures"].items():
    if v: open(os.path.join(OUT, f"hero_{k}.png"), "wb").write(base64.b64decode(v.split(",", 1)[1]))
print(f"hero.bytes: {len(meshes)} meshes ({sum(len(r['v']) for r in meshes)} vertices), {len(D['bones'])} bones, {len(PV)} joints; "
      f"helm top {top:.3f} browser m -> scale {S:.3f}; {os.path.getsize(os.path.join(OUT, 'hero.bytes')) / 1e6:.1f} MB")
