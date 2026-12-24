"""Draw a village's plan over the built ground: python3 draw_plan.py ironhold [half-width m] -> ironhold-layout.png
Run build_world.py first so the ground (heights.r16.gz) has the village's pads and lanes in it.
Contours every metre (black every 5 m), rivers, roads, lanes, rails, town walls, buildings (a yellow tick out of
each front), trees, and the folk (red dots)."""
import json, gzip, math, os, sys
import numpy as np, cv2

HERE = os.path.dirname(os.path.abspath(__file__))
R = os.path.join(HERE, "..", "..", "..")
m = json.load(open(os.path.join(R, "Assets/Luminar/World/world.json")))
S = m["size"]; res = m["heightRes"]
h = np.frombuffer(gzip.open(os.path.join(R, "Assets/Luminar/World/heights.r16.gz")).read(), "<u2").reshape(res, res).astype(np.float32) / 65535 * S[1]
name = sys.argv[1].lower()
lay = json.load(open(os.path.join(HERE, name + ".json"), encoding="utf-8"))
v = next(v for v in m["villages"] if v["name"] == lay["village"])
CX, CZ = v["x"], v["z"]; HALFW = float(sys.argv[2]) if len(sys.argv) > 2 else 150; PX = 4
W = int(HALFW * 2 * PX)
xs = CX + (np.arange(W) / PX - HALFW); zs = CZ + (HALFW - np.arange(W) / PX)
X, Z = np.meshgrid(xs / S[0] * (res - 1), zs / S[2] * (res - 1))
hh = cv2.remap(h, X.astype(np.float32), Z.astype(np.float32), cv2.INTER_LINEAR)
base = v["y"]; t = np.clip((hh - base + 10) / 60, 0, 1)
img = np.zeros((W, W, 3), np.uint8)
gy_, gx_ = np.gradient(hh, 1 / PX); shade = np.clip(0.75 + (-gx_ * 0.6 + gy_ * 0.6) * 0.35, 0.35, 1.2)
img[..., 1] = (120 + 90 * t).astype(np.uint8); img[..., 0] = (60 + 80 * t).astype(np.uint8); img[..., 2] = (60 + 120 * t).astype(np.uint8)
img[:] = np.clip(img * shade[..., None], 0, 255).astype(np.uint8)
for lv in range(int(base) - 80, int(base) + 140):
    c = ((hh >= lv) != (np.roll(hh, 1, 0) >= lv)) | ((hh >= lv) != (np.roll(hh, 1, 1) >= lv))
    img[c] = (40, 80, 40) if (lv - int(base)) % 5 else (0, 0, 0)
def P(x, z): return (int((x + HALFW) * PX), int((HALFW - z) * PX))
for r in m["rivers"]:
    p = np.array(r["points"]).reshape(-1, 4)
    for a, b in zip(p[:-1], p[1:]): cv2.line(img, P(a[0] - CX, a[2] - CZ), P(b[0] - CX, b[2] - CZ), (200, 120, 40), max(1, int(a[3] * 2 * PX)))
sea = hh < m.get("seaLevel", 0); img[sea] = (170, 110, 40)
for r in m["roads"]:
    p = np.array(r["points"]).reshape(-1, 2)
    for a, b in zip(p[:-1], p[1:]): cv2.line(img, P(a[0] - CX, a[1] - CZ), P(b[0] - CX, b[1] - CZ), (90, 140, 190), int(5 * PX))
for L in lay["lanes"]:
    p = np.array(L["points"]).reshape(-1, 2)
    for a, b in zip(p[:-1], p[1:]): cv2.line(img, P(*a), P(*b), (120, 170, 210), int(2.5 * PX))
for L in lay.get("rails", []):
    p = np.array(L["points"]).reshape(-1, 2)
    for a, b in zip(p[:-1], p[1:]): cv2.line(img, P(*a), P(*b), (40, 40, 40), int(1.6 * PX)); cv2.line(img, P(*a), P(*b), (150, 150, 150), 1)
for w in lay.get("walls", []):
    p = np.array(w["points"]).reshape(-1, 2)
    for a, b in zip(p[:-1], p[1:]): cv2.line(img, P(*a), P(*b), (110, 110, 120), int(2.4 * PX))
    for q in w.get("towers", []): cv2.circle(img, P(*p[q]), int(3.4 * PX), (90, 90, 100), -1)
    for g in w.get("gates", []): cv2.circle(img, P(*g["at"]), int(2.5 * PX), (40, 200, 255), -1)
if lay.get("square"):
    sq = lay["square"]; y = math.radians(sq["yaw"]); f = np.array([math.sin(y), math.cos(y)]); r_ = np.array([f[1], -f[0]]); c = np.array([sq["x"], sq["z"]])
    cv2.fillPoly(img, [np.array([P(*(c + r_ * sx * sq["w"] / 2 + f * sz * sq["d"] / 2)) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))])], (150, 175, 190))
for b in lay["buildings"]:   # a city's circle walls (Hellgate): the arc, its towers, the stair up its face
    if b["kind"] != "circlewall": continue
    fx, fz, r = b["fx"], b["fz"], b["r"]
    def A(rr, deg): return P(fx + rr * math.sin(math.radians(deg)), fz + rr * math.cos(math.radians(deg)))
    a0, a1 = b["arc"]; n = int(abs(a1 - a0) * 2) + 2
    pts = np.array([A(r - b["t"] / 2, a0 + (a1 - a0) * i / n) for i in range(n + 1)], np.int32)
    cv2.polylines(img, [pts], False, (120, 120, 135), int(b["t"] * PX))
    for tdeg in b.get("towers", []): cv2.circle(img, A(r + 0.5, tdeg), int(3.2 * PX), (85, 85, 100), -1)
    for foot in b.get("stairs", []):
        m_ = int(abs(foot - b["gate"]) * 4) + 2
        sp = np.array([A(r + 2.1, foot + (b["gate"] - foot) * i / m_) for i in range(m_ + 1)], np.int32)
        cv2.polylines(img, [sp], False, (60, 200, 240), int(3.4 * PX))
    cv2.circle(img, A(r - b["t"] / 2, b["gate"]), int(2.2 * PX), (40, 200, 255), -1)
col = {"log": (40, 70, 120), "cottage": (80, 130, 220), "chapel": (230, 230, 230), "inn": (30, 30, 200), "keep": (170, 170, 180), "forge": (40, 60, 160),
       "smelter": (30, 90, 200), "mine": (10, 10, 10), "slag": (50, 50, 60), "shed": (70, 110, 140), "headframe": (60, 90, 110), "tomb": (200, 200, 200)}
for b in lay["buildings"]:
    y = math.radians(b["yaw"]); f = np.array([math.sin(y), math.cos(y)]); r_ = np.array([f[1], -f[0]])
    c = np.array([b["x"], b["z"]]); pts = [c + r_ * sx * b["w"] / 2 + f * sz * b["d"] / 2 for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    if b["kind"] == "circlewall": continue
    cv2.fillPoly(img, [np.array([P(*q) for q in pts])], col.get(b["kind"], (60, 60, 60)))
    if b["kind"] not in ("bridge", "banner"): cv2.line(img, P(*c), P(*(c + f * (b["d"] / 2 + 2))), (0, 255, 255), 2)
for b in lay["buildings"]:
    if b["kind"] == "bigtree":
        cv2.circle(img, P(b["x"], b["z"]), int(b.get("deckR", 6) * PX), (60, 110, 150), 2); cv2.circle(img, P(b["x"], b["z"]), int(b["w"] / 2 * PX), (30, 60, 90), -1)
for t_ in lay.get("trees", []):
    cv2.circle(img, P(t_[0], t_[1]), int(2.2 * PX), {"Willow": (80, 160, 120), "Oak": (20, 90, 30), "Orchard": (60, 140, 200), "Shrub": (40, 110, 90), "Pine": (30, 70, 30)}.get(t_[2], (30, 100, 60)), -1)
places = {b["name"]: (b["x"], b["z"]) for b in lay["buildings"]}
for f_ in lay.get("folk", []):
    if f_.get("offset") and f_["at"] in places:
        bx, bz = places[f_["at"]]; cv2.circle(img, P(bx + f_["offset"][0], bz + f_["offset"][1]), 5, (0, 0, 255), -1)
for k in range(-int(HALFW) // 50 * 50, int(HALFW), 50):
    cv2.putText(img, str(k), P(k, -HALFW + 6), 0, 0.6, (255, 255, 255), 1); cv2.putText(img, str(k), P(-HALFW + 2, k), 0, 0.6, (255, 255, 255), 1)
SKIP = {"stall", "well", "tree", "board", "stage", "woodpile", "washing", "henhouse", "hives", "bridge", "banner", "brazier", "cart", "rack", "barrels", "anvil", "slag", "palm", "camel", "boat", "ropebridge", "boardwalk"}
for b in lay["buildings"]:
    if b["kind"] in SKIP or b["kind"] in ("statue", "circlewall") or b["name"].startswith(("A ", "An ")) or "Cookfire" in b["name"]: continue
    n = b.get("label") or b["name"].replace("The ", "").replace("'s House", "").replace("'s Cottage", "").replace(" House", "")
    p = P(b["x"], b["z"]); big = b["kind"] in ("mine", "keep", "tomb"); sc = 0.7 if big else 0.5
    (tw, th), _ = cv2.getTextSize(n, 0, sc, 2); q = (p[0] - tw // 2, p[1] + th // 2)
    cv2.putText(img, n, q, 0, sc, (0, 0, 0), 4, cv2.LINE_AA); cv2.putText(img, n, q, 0, sc, (80, 220, 255) if big else (255, 255, 255), 2 if big else 1, cv2.LINE_AA)
cv2.putText(img, f"{lay['village']} - 1 square = 50 m, contours every metre", (12, 28), 0, 0.8, (0, 0, 0), 4, cv2.LINE_AA)
cv2.putText(img, f"{lay['village']} - 1 square = 50 m, contours every metre", (12, 28), 0, 0.8, (255, 255, 255), 1, cv2.LINE_AA)
out = os.path.join(HERE, name + "-layout.png"); cv2.imwrite(out, img); print("wrote", out)
