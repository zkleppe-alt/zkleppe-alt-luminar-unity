"""Turn plan.py into Unity terrain data.

usage:  python3 Tools/world/build_world.py            (needs numpy, opencv-python, pillow)

Writes Assets/Luminar/World/:
  heights.r16.gz   2049 x 2049 heights, uint16 little-endian, row 0 = south edge, 0..MAX_HEIGHT metres
  splat0..2.png    ground paint weights, 4 layers per RGBA image (north at the top of the image)
  world.json       sizes, layers, villages, rivers, lakes for the Unity builder
  preview.png      a shaded map to look at
Nothing is hand-sculpted: change plan.py and run this again.
"""
import gzip, json, math, os, sys, zlib
import numpy as np, cv2
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
import plan as P

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Luminar", "World")
os.makedirs(OUT, exist_ok=True)

MPU = P.METRES_PER_UNIT
WORLD_X, WORLD_Z = P.MAP_W * MPU, P.MAP_H * MPU
CELL = 1.2                                   # metres per working pixel (square, so distances are true)
GW, GH = int(round(WORLD_X / CELL)), int(round(WORLD_Z / CELL))
HRES, ARES = 2049, 1024                      # Unity heightmap and paint resolution
rng = np.random.default_rng(7)

def px(p):  # map units -> working pixel (col, row from the north)
    return (p[0] * MPU / CELL, p[1] * MPU / CELL)

def catmull(pts, closed=False, step=2.0):
    """Smooth the plan's points the same way the plan page draws them."""
    n = len(pts); out = []
    g = (lambda i: pts[i % n]) if closed else (lambda i: pts[max(0, min(n - 1, i))])
    for i in range(n if closed else n - 1):
        p0, p1, p2, p3 = (np.array(g(i + k), float) for k in (-1, 0, 1, 2))
        seg = max(2, int(np.linalg.norm(p2 - p1) / step))
        for s in range(seg):
            t = s / seg; t2, t3 = t * t, t * t * t
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3))
    if not closed: out.append(np.array(pts[-1], float))
    return np.array(out)

def poly_mask(pts, blur_m=0.0):
    m = np.zeros((GH, GW), np.float32)
    c = np.array([px(p) for p in catmull(pts, closed=True)], np.int32)
    cv2.fillPoly(m, [c], 1.0)
    if blur_m > 0: m = cv2.GaussianBlur(m, (0, 0), blur_m / CELL)
    return m

def line_field(pts):
    """Distance (metres) to a smoothed polyline, plus 0..1 position along it for the nearest point."""
    curve = catmull(pts, step=1.0)
    img = np.full((GH, GW), 255, np.uint8)
    cum = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(curve, axis=0), axis=1))])
    tcanvas = np.zeros((GH, GW), np.float32)
    for (a, b, ta, tb) in zip(curve[:-1], curve[1:], cum[:-1], cum[1:]):
        pa, pb = tuple(int(round(v)) for v in px(a)), tuple(int(round(v)) for v in px(b))
        cv2.line(img, pa, pb, 0, 1)
        cv2.line(tcanvas, pa, pb, float((ta + tb) / 2 / max(cum[-1], 1e-6)), 1)
    _, labels = cv2.distanceTransformWithLabels(img, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    dist = cv2.distanceTransform(img, cv2.DIST_L2, cv2.DIST_MASK_PRECISE)
    zero = img == 0
    lut = np.zeros(labels.max() + 1, np.float32)
    lut[labels[zero]] = tcanvas[zero]
    return dist * CELL, cv2.GaussianBlur(lut[labels], (0, 0), 6)

def fbm(scale_m, octaves=4, seed=0):
    r = np.random.default_rng(seed); out = np.zeros((GH, GW), np.float32); amp = 1.0; tot = 0
    for o in range(octaves):
        s = scale_m / (2 ** o)
        gw, gh = max(2, int(WORLD_X / s) + 2), max(2, int(WORLD_Z / s) + 2)
        out += amp * cv2.resize(r.random((gh, gw), np.float32), (GW, GH), interpolation=cv2.INTER_CUBIC)
        tot += amp; amp *= 0.5
    return out / tot  # about 0..1

smooth = lambda e0, e1, x: np.clip((x - e0) / (e1 - e0), 0, 1) ** 2 * (3 - 2 * np.clip((x - e0) / (e1 - e0), 0, 1))

print(f"world {WORLD_X:.0f} x {WORLD_Z:.0f} m, working grid {GW} x {GH}")

# ---------- land and sea ----------
land = poly_mask(P.COAST)
yy, xx = np.mgrid[0:GH, 0:GW].astype(np.float32)
for I in P.ISLANDS:
    land = np.maximum(land, poly_mask(P.REGIONS[I["region"]]))
    if I["kind"] == "atoll":
        lx, ly = px((I["x"], I["y"])); rx_, ry_ = (v * MPU / CELL for v in I["lagoon"])
        land[((xx - lx) / rx_) ** 2 + ((yy - ly) / ry_) ** 2 < 1] = 0
inland = cv2.distanceTransform((land > 0.5).astype(np.uint8), cv2.DIST_L2, cv2.DIST_MASK_PRECISE) * CELL
offshore = cv2.distanceTransform((land < 0.5).astype(np.uint8), cv2.DIST_L2, cv2.DIST_MASK_PRECISE) * CELL
n_low, n_mid = fbm(900, 4, 1), fbm(220, 4, 2)
h = P.SEA_LEVEL + 2 + 26 * smooth(0, 320, inland) + 14 * n_low + 4 * n_mid  # rolling lowland, beaches at the coast

# Dust Basin: a closed bowl, dry because the hills around it take the rain
basin = poly_mask(P.REGIONS["basin"], 120)
dunes = 2.5 * np.sin((xx_d := np.mgrid[0:GH, 0:GW][1].astype(np.float32)) * CELL / 38 + np.mgrid[0:GH, 0:GW][0] * CELL / 61 + 9 * fbm(500, 2, 4)) * fbm(260, 2, 3)
h = h * (1 - basin) + (34 + dunes + 4 * n_mid) * basin

# ---------- ranges ----------
for name, pts, peak, half_w, ridged in P.RIDGES:
    d, t = line_field(pts)
    along = 0.65 + 0.35 * np.sin(math.pi * np.clip(t, 0, 1))            # higher in the middle of a range
    fall = 0.5 + 0.5 * np.cos(np.pi * np.clip(d / half_w, 0, 1))   # rounded crest, gentle foot
    var = fbm(half_w * 1.5, 4, zlib.crc32(name.encode()) % 1000)
    if ridged:
        rid = 1 - np.abs(2 * fbm(half_w * 0.8, 3, zlib.crc32(name.encode()) % 977) - 1)
        var = 0.55 * var + 0.45 * rid
    h += peak * fall * along * (0.55 + 0.6 * var)

# Hellgate volcano: a cone with a crater
vx, vy = px((P.VOLCANO["x"], P.VOLCANO["y"]))
dv = np.hypot(xx - vx, yy - vy) * CELL
cone = P.VOLCANO["height"] * np.clip(1 - dv / P.VOLCANO["radius_m"], 0, 1) ** 1.35
crater = np.clip(1 - dv / P.VOLCANO["crater_m"], 0, 1)
h = np.maximum(h, h * 0.4 + cone) - 70 * smooth(0, 1, crater)

# The isles: Mistral's rolling downs, Mount Tabor's peak, Sunfall's low sandy ring
for I in P.ISLANDS:
    im = poly_mask(P.REGIONS[I["region"]], 40)
    if I["kind"] == "downs":
        h += im * I["peak"] * (0.4 + 0.6 * fbm(160, 3, 21))
    elif I["kind"] == "tiered":
        # A broad, low mountain in natural steps: plateaus joined by slopes still gentle enough to climb.
        tx_, ty_ = px((I["x"], I["y"]))
        rx_m, ry_m = I["radius_m"]                                                      # an oval to fit the island
        dt_ = np.hypot((xx - tx_) * CELL / rx_m, (yy - ty_) * CELL / ry_m) * (0.88 + 0.24 * fbm(160, 2, 23))   # wobbly edges
        rise = I["peak"] * (0.5 + 0.5 * np.cos(np.pi * np.clip(dt_, 0, 1)))
        t = (rise + 5 * fbm(60, 3, 24)) / I["tier_m"]
        r0 = I.get("riser", 0.5)
        step_ = np.floor(t) + smooth(1 - r0, 1.0, t - np.floor(t))                    # a level shelf, then a rise
        h += im * ((1 - I["tiers"]) * rise + I["tiers"] * step_ * I["tier_m"])
    elif I["kind"] == "atoll":
        h = np.where(im > 0.05, np.minimum(h, P.SEA_LEVEL + 1.5 + 2.5 * n_mid), h)

# Low wet ground: the marsh and Thornwood lowland
marsh = poly_mask(P.REGIONS["marsh"], 90)
h = h * (1 - marsh) + (P.SEA_LEVEL + 1.5 + 1.5 * n_mid) * marsh
thorn = poly_mask(P.REGIONS["thorn"], 140)
h = h * (1 - 0.6 * thorn) + (30 + 8 * n_low) * 0.6 * thorn

# Sea floor
h = np.where(land > 0.5, h, P.SEA_LEVEL - np.minimum(offshore * 0.08, 18))
coast_blend = smooth(0, 60, inland)
h = np.where(land > 0.5, P.SEA_LEVEL - 0.5 + (h - P.SEA_LEVEL + 0.5) * coast_blend, h)

# ---------- lakes ----------
lake_info = []
wet = np.zeros((GH, GW), bool)            # lake water, for planting
river_edge = np.full((GH, GW), np.inf, np.float32)   # metres from the nearest river's water edge
def carve_lake(L):
    global h, wet
    cx, cy = px((L["x"], L["y"])); rx, ry = L["rx"] * MPU / CELL, L["ry"] * MPU / CELL
    e = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2
    rim = (e > 1.0) & (e < 1.6)
    level = L["level"] if L["level"] is not None else float(np.percentile(h[rim], 10)) - (0.9 if L.get("in_plot") else 1.5)
    inside = smooth(1.35, 0.85, e)                      # 1 inside, 0 outside
    bed = level - 3 - 2 * smooth(1, 0, e)
    h = h * (1 - inside) + np.minimum(h, bed) * inside
    shore = (e >= 0.85) & (e < 1.6)
    h = np.where(shore, np.maximum(h, level + 0.4 + (e - 0.85) * 4), h)   # a clean shore just above the water
    wet |= e < 1.05
    return level
for L in P.LAKES:
    level = carve_lake(L)
    lake_info.append(dict(name=L["name"], x=L["x"] * MPU, z=(P.MAP_H - L["y"]) * MPU, rx=L["rx"] * MPU, rz=L["ry"] * MPU, level=round(level, 2)))
print("lakes", [(l["name"], l["level"]) for l in lake_info])

# ---------- rivers: always downhill ----------
river_info = []
for R in P.RIVERS:
    curve = catmull(R["pts"], step=1.0)
    samples = []
    for p in curve:
        c, r = px(p); c, r = int(np.clip(c, 0, GW - 1)), int(np.clip(r, 0, GH - 1))
        samples.append(float(h[max(0, r - 6):r + 7, max(0, c - 6):c + 7].min()))  # lowest ground near the line
    bed = np.minimum.accumulate(np.array(samples) - 2.0)            # never climbs
    if R.get("from_lake"):
        lv = next(l["level"] for l in lake_info if l["name"] == R["from_lake"])
        bed = np.minimum.accumulate(np.minimum(bed, lv - 2.0))
    for tn_, TC_ in P.TERRACED.items():   # a terraced hill city beside the river (Stormgate) will cut the bank down to its own floor: the
        v_ = next(q_ for q_ in P.VILLAGES if q_[0] == tn_)   # river comes down to meet it, gently, over the land before (or it hangs over the town)
        if TC_["half"] < 180: continue
        off_ = np.array([np.hypot((p[0] - v_[1]) * MPU, (p[1] - v_[2]) * MPU) for p in curve]) - (TC_["outer"] + TC_["blend"])
        bed = np.minimum.accumulate(np.minimum(bed, TC_["level"] + TC_["levels"][0] - 4.0 + np.maximum(off_, 0) * 0.11))
    bed = np.maximum(bed, P.SEA_LEVEL - 1.5)
    # paint bed heights into a grid by nearest centre-line point
    img = np.full((GH, GW), 255, np.uint8); bedc = np.zeros((GH, GW), np.float32)
    for (a, b, ba, bb) in zip(curve[:-1], curve[1:], bed[:-1], bed[1:]):
        pa, pb = tuple(int(round(v)) for v in px(a)), tuple(int(round(v)) for v in px(b))
        cv2.line(img, pa, pb, 0, 1); cv2.line(bedc, pa, pb, float((ba + bb) / 2), 1)
    _, labels = cv2.distanceTransformWithLabels(img, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    dist = cv2.distanceTransform(img, cv2.DIST_L2, cv2.DIST_MASK_PRECISE)
    zero = img == 0; lut = np.zeros(labels.max() + 1, np.float32); lut[labels[zero]] = bedc[zero]
    bedf, d = cv2.GaussianBlur(lut[labels], (0, 0), 5), dist * CELL   # blur hides seams between centre-line points
    hw = R["width"] / 2
    river_edge = np.minimum(river_edge, d - hw)
    # A valley, not a trench: the deeper the river sits below the land, the wider the valley it has carved.
    depth = np.maximum(h - bedf, 0)
    vw = cv2.GaussianBlur(np.clip(depth * 4.0, 40, 320), (0, 0), 25)   # valley half-width beyond the banks, metres
    keep = smooth(0, 1, np.clip((d - hw) / vw, 0, 1))        # 0 at the water's edge, 1 at the valley rim
    bank = bedf + 1.2 * np.clip(d / hw, 0, 1) ** 2
    h = np.where(d < hw + vw, np.minimum(h, bank + (h - bank) * keep), h)
    water = bed + 1.6
    step = max(1, len(curve) // 60)
    pts3 = [[round(float(p[0] * MPU), 2), round(float(w), 2), round(float((P.MAP_H - p[1]) * MPU), 2), round(hw + 1.0, 2)]
            for p, w in list(zip(curve, water))[::step] + [(curve[-1], water[-1])]]
    river_info.append(dict(name=R["name"], points=[v for p in pts3 for v in p]))   # flat: x, water y, z, half-width, ...
    print(f"river {R['name']}: water {water[0]:.1f} m -> {water[-1]:.1f} m")

# ---------- village plots: flat ground, safely above water ----------
# A village laid out by its own generator (Tools/world/villages/*.py) can ask for more: "terrain" in its layout gives the
# ground's rise and fall across the plot (relief), a level pad under each building, lanes held to a walkable slope, and
# places no wild tree may grow. The relief goes on here; the pads and lanes after the trails (below).
import glob as _glob
LAYOUTS = {}
for vf in sorted(_glob.glob(os.path.join(os.path.dirname(os.path.abspath(__file__)), "villages", "*.json"))):
    _lay = json.load(open(vf))
    if "village" in _lay: LAYOUTS[_lay["village"]] = _lay
def village_xy(vname):
    """working-grid position of every cell, in metres from the village centre (x east, z north)"""
    v_ = next(p_ for p_ in P.VILLAGES if p_[0] == vname)
    return xx * CELL - v_[1] * MPU, (WORLD_Z - yy * CELL) - (P.MAP_H - v_[2]) * MPU
village_info = []
for name, x, y, ch, rad in P.VILLAGES:
    cx, cy = px((x, y)); d = np.hypot(xx - cx, yy - cy) * CELL
    core = d < rad
    level = max(float(np.median(h[core])), P.SEA_LEVEL + 2.5)
    T_ = LAYOUTS.get(name, {}).get("terrain")
    TR_ = (T_ or {}).get("terraces") or P.TERRACED.get(name)
    if TR_:
        # A city built in circles up a mountainside (Hellgate): no round plot. Its ground is cut and filled into terraces,
        # one flat floor to each circle, stepping up toward the focus; each step lies under the circle's wall. Over its arc
        # (a sector of the circles, facing downhill) the terraces are set; past the arc's ends and outside the outermost
        # circle they fade into the mountain, so the mountain's own rock rises round the city's flanks.
        level = float(TR_["level"])
        vx_, vz_ = village_xy(name)
        rx_, rz_ = vx_ - TR_["fx"], vz_ - TR_["fz"]
        rr_ = np.hypot(rx_, rz_)
        bear_ = np.degrees(np.arctan2(rx_, rz_))
        da_ = np.abs((bear_ - TR_["bear"] + 180) % 360 - 180)
        R_, L_ = TR_["radii"], TR_["levels"]   # radii outermost first; levels: one more than radii (the floor inside the last)
        tgt_ = np.full_like(h, level + L_[0])
        for k_, r_ in enumerate(R_):
            tgt_ = np.where(rr_ < r_ - TR_.get("step_in", 1.5), level + L_[k_ + 1], tgt_)
        # the floors meet in a sharp step (the wall covers it); soften by a cell or so
        tgt_ = cv2.GaussianBlur(tgt_.astype(np.float32), (0, 0), 0.6).astype(h.dtype)
        w = smooth(TR_["half"] + TR_["fade"], TR_["half"], da_) * smooth(TR_["outer"] + TR_["blend"], TR_["outer"], rr_)
        if TR_.get("core", 0) + TR_.get("core_blend", 0) > 0: w = np.maximum(w, smooth(TR_["core"] + TR_["core_blend"], TR_["core"], rr_))   # (no core, nothing to add: smooth() of a zero width is 1 everywhere, and once flattened the whole realm)
        w = w * smooth(2, 8, river_edge)
        if TR_.get("keep_sea"): w = w * smooth(P.SEA_LEVEL - 0.5, P.SEA_LEVEL + 1.5, h)   # a city on the coast: the sea keeps its own ground
        h = h * (1 - w) + tgt_ * w
        for dg_ in TR_.get("dig", []):   # a harbour basin cut down into the shore (Stormgate's, below its Great Gate): the sea comes in
            x0_, z0_, x1_, z1_, depth_, bl_ = dg_
            ddx_ = np.maximum(np.maximum(x0_ - vx_, vx_ - x1_), 0); ddz_ = np.maximum(np.maximum(z0_ - vz_, vz_ - z1_), 0)
            wd_ = smooth(bl_, 0, np.hypot(ddx_, ddz_))
            h = np.minimum(h, h * (1 - wd_) + (P.SEA_LEVEL - depth_) * wd_)
        village_info.append(dict(name=name, chapter=ch, x=round(x * MPU, 1), z=round((P.MAP_H - y) * MPU, 1), y=round(level, 2), radius=rad))
        print(f"{name}: {len(R_)} circles terraced up the mountain, floors {level + min(L_):.0f}..{level + max(L_):.0f} m")
        continue
    w = smooth(rad + 45, rad, d) * smooth(2, 8, river_edge)     # keep any river channel that runs through
    target = np.full_like(h, level)
    if T_:
        vx_, vz_ = village_xy(name)
        for r_ in T_.get("relief", []):
            if r_["kind"] == "slope":
                along = (vx_ - r_["x"]) * r_["nx"] + (vz_ - r_["z"]) * r_["nz"]
                target += r_["rise"] * smooth(r_["d0"], r_["d1"], along)
            elif r_["kind"] == "hill":
                target += r_["h"] * smooth(r_["r"], 0, np.hypot(vx_ - r_["x"], vz_ - r_["z"]))
    h = h * (1 - w) + target * w
    village_info.append(dict(name=name, chapter=ch, x=round(x * MPU, 1), z=round((P.MAP_H - y) * MPU, 1), y=round(level, 2), radius=rad))
# A harbour town can ask for its ground as a coast: the height set by how far a place is from the sea's edge (the quay's
# level along the water, climbing inland to the town on its slope), over a wider plot than the round village one. The sea
# and every lake keep their own ground, so the shore doesn't move; by other water (a lagoon) the land drops in a steep bank.
for name, x, y, ch, rad in P.VILLAGES:
    C_ = LAYOUTS.get(name, {}).get("terrain", {}).get("coast")
    if not C_: continue
    vx_, vz_ = village_xy(name); dc_ = np.hypot(vx_, vz_)
    lvl_ = next(v["y"] for v in village_info if v["name"] == name)
    water_ = (h < P.SEA_LEVEL).astype(np.uint8)   # the water as the plots left it
    _, lab_ = cv2.connectedComponents(water_, connectivity=4)
    sx_, sz_ = C_["sea_point"]; v_ = next(p_ for p_ in P.VILLAGES if p_[0] == name)
    sp_ = px(((v_[1] * MPU + sx_) / MPU, P.MAP_H - ((P.MAP_H - v_[2]) * MPU + sz_) / MPU))
    sea_ = lab_ == lab_[int(sp_[1]), int(sp_[0])]
    other_ = (water_ > 0) & ~sea_
    d_sea = cv2.distanceTransform((~sea_).astype(np.uint8), cv2.DIST_L2, cv2.DIST_MASK_PRECISE) * CELL
    d_oth = cv2.distanceTransform((~other_).astype(np.uint8), cv2.DIST_L2, cv2.DIST_MASK_PRECISE) * CELL
    prof_ = np.array(C_["profile"], np.float64)
    target_ = lvl_ + np.interp(d_sea, prof_[:, 0], prof_[:, 1])
    target_ = np.minimum(target_, P.SEA_LEVEL + C_.get("bank_foot", 1.0) + d_oth * C_.get("bank", 1.6))
    w_ = smooth(C_["radius"] + C_["blend"], C_["radius"], dc_) * smooth(2, 8, river_edge) * (water_ == 0)
    w_ = cv2.GaussianBlur(w_.astype(np.float32), (0, 0), 1.5) * (water_ == 0)
    h = h * (1 - w_) + target_ * w_
    print(f"{name}: coast profile over {C_['radius']:.0f} m (+{C_['blend']:.0f} m blend)")
for L in P.LAKES:   # a pond inside a village's levelled plot (the Homestead's) is dug again, after the levelling
    if L.get("in_plot"):
        next(l_ for l_ in lake_info if l_["name"] == L["name"])["level"] = round(carve_lake(L), 2)
print("villages", [(v["name"], round(v["y"])) for v in village_info])
landmark_info = []
for name, kind, x, y, rad, face in P.LANDMARKS:
    cx, cy = px((x, y)); d = np.hypot(xx - cx, yy - cy) * CELL
    level = max(float(np.median(h[d < rad])), P.SEA_LEVEL + 2.0)
    w = smooth(rad + 18, rad, d) * smooth(2, 8, river_edge)
    h = h * (1 - w) + level * w
    landmark_info.append(dict(name=name.strip(), kind=kind, x=round(x * MPU, 1), z=round((P.MAP_H - y) * MPU, 1), y=round(level, 2), radius=rad, facing=face))
print("landmarks", [(l["name"], round(l["y"])) for l in landmark_info])

stairs = []    # stone steps on hairpin turns: Unity lays a step every ~0.7 m along these points
bridges = []   # where a trail crosses a river: Unity builds a footbridge between the two banks
# ---------- trails: smooth the ground along each so it can always be walked ----------
for ti, tr in enumerate(P.TRAILS):
    curve = catmull(tr, step=1.0)
    samp = np.array([h[int(np.clip(px(p)[1], 0, GH - 1)), int(np.clip(px(p)[0], 0, GW - 1))] for p in curve])
    seglen = np.linalg.norm(np.diff(curve, axis=0), axis=1).mean() * MPU
    prof = cv2.GaussianBlur(samp.reshape(1, -1).astype(np.float32), (0, 0), max(1.0, 12 / seglen)).ravel().astype(np.float64)
    # Hold the trail to a real grade: wherever it is steeper, share the difference out (cut above, fill below)
    dmax = math.tan(math.radians(P.TRAIL_MAX_GRADE)) * seglen
    pin_ = getattr(P, "TRAIL_END", {}).get(ti)   # a trail that must arrive at a set height (a gate on a terrace)
    if pin_ is not None:   # ramp the profile up to it from the far end, so the limit below spreads the climb back along the trail
        prof = prof + (pin_ - prof[-1]) * np.linspace(0, 1, len(prof)) ** 0.5
    for _ in range(20000):
        dd = np.diff(prof); ex = np.sign(dd) * np.clip(np.abs(dd) - dmax, 0, None)
        if np.abs(ex).max() < 1e-3: break
        prof[:-1] += ex / 2; prof[1:] -= ex / 2
        if pin_ is not None: prof[-1] = pin_
    img = np.full((GH, GW), 255, np.uint8); pc = np.zeros((GH, GW), np.float32)
    for (a_, b_, ha, hb) in zip(curve[:-1], curve[1:], prof[:-1], prof[1:]):
        pa, pb = tuple(int(round(v)) for v in px(a_)), tuple(int(round(v)) for v in px(b_))
        cv2.line(img, pa, pb, 0, 1); cv2.line(pc, pa, pb, float((ha + hb) / 2), 1)
    _, labels = cv2.distanceTransformWithLabels(img, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    d = cv2.distanceTransform(img, cv2.DIST_L2, cv2.DIST_MASK_PRECISE) * CELL
    zero = img == 0; lut = np.zeros(labels.max() + 1, np.float32); lut[labels[zero]] = pc[zero]
    w = smooth(9, 3, d) * smooth(2, 8, river_edge)   # leave river channels alone; the trail fords or bridges them
    h = h * (1 - w) + cv2.GaussianBlur(lut[labels], (0, 0), 3) * w
    after = np.array([h[int(np.clip(px(p)[1], 0, GH - 1)), int(np.clip(px(p)[0], 0, GW - 1))] for p in curve])
    re_ = np.array([river_edge[int(np.clip(px(p)[1], 0, GH - 1)), int(np.clip(px(p)[0], 0, GW - 1))] for p in curve])
    wetrun = re_ < 4
    k = 0
    while k < len(curve):
        if wetrun[k]:
            e = k
            while e + 1 < len(curve) and wetrun[e + 1]: e += 1
            a_, b_ = max(0, k - 2), min(len(curve) - 1, e + 2)
            ends = []
            for j in (a_, b_):
                gx, gy = px(curve[j]); ends += [round(float(gx * CELL), 2), round(float(after[j]), 2), round(float(WORLD_Z - gy * CELL), 2)]
            bridges.append(ends); k = e + 1
        k += 1
    step5 = max(1, int(round(5 / seglen)))   # measure over ~5 m, as a walker feels it
    grade = np.degrees(np.arctan(np.abs(after[step5:] - after[:-step5]) / (seglen * step5)))
    near_water = np.convolve(wetrun.astype(float), np.ones(2 * step5 + 5), 'same')[:len(grade)] > 0
    grade = np.where(near_water, 0, grade)   # bridged
    if P.TRAIL_STEPS[ti]:
        dist_ = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(curve, axis=0), axis=1) * MPU)])
        want = np.zeros(len(curve), bool)
        cp = np.array(tr, float)
        for j in range(1, len(cp) - 1):
            u_, v_ = cp[j] - cp[j - 1], cp[j + 1] - cp[j]
            turn = math.degrees(math.acos(np.clip(np.dot(u_, v_) / (np.linalg.norm(u_) * np.linalg.norm(v_)), -1, 1)))
            if turn < 100: continue   # only the hairpins
            apex = np.argmin(np.linalg.norm(curve - cp[j], axis=1))
            want |= np.abs(dist_ - dist_[apex]) < 11
        want[:len(grade)] |= grade > 14
        want &= ~(np.convolve(wetrun.astype(float), np.ones(9), 'same') > 0)
        k = 0
        while k < len(curve):
            if want[k]:
                e = k
                while e + 1 < len(curve) and want[e + 1]: e += 1
                if dist_[e] - dist_[k] > 4:
                    sel = np.arange(k, e + 1)
                    ts = np.arange(dist_[k], dist_[e], 0.7)
                    pts3 = []
                    for t_ in ts:
                        j = np.searchsorted(dist_, t_)
                        j = min(max(j, 1), len(curve) - 1); f = (t_ - dist_[j - 1]) / max(1e-6, dist_[j] - dist_[j - 1])
                        q = curve[j - 1] * (1 - f) + curve[j] * f
                        gx, gy = px(q)
                        pts3 += [round(float(gx * CELL), 2), round(float(after[j - 1] * (1 - f) + after[j] * f), 2), round(float(WORLD_Z - gy * CELL), 2)]
                    stairs.append(pts3)
                k = e + 1
            k += 1
    print(f"trail from {tr[0]}: {len(curve) * seglen:.0f} m long, climbs {after.max() - after.min():.0f} m; "
          f"steepest {grade.max():.0f} deg, average {grade.mean():.0f} deg, cut/fill up to {np.abs(prof - samp).max():.0f} m")
    for k in np.argsort(-grade)[:3]: print("   steepest at", np.round(curve[k], 1), f"{grade[k]:.0f} deg")

# ---------- the Crystal Stair and the Crystalpeak lift ----------
def curve_with_index(pts, step=0.5):
    """catmull, but also says which control segment each sample belongs to"""
    n = len(pts); out = []; idx = []
    g = lambda i: pts[max(0, min(n - 1, i))]
    for i in range(n - 1):
        p0, p1, p2, p3 = (np.array(g(i + k), float) for k in (-1, 0, 1, 2))
        seg = max(2, int(np.linalg.norm(p2 - p1) / step))
        for s_ in range(seg):
            t = s_ / seg; t2, t3 = t * t, t * t * t
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3)); idx.append(i)
    out.append(np.array(pts[-1], float)); idx.append(n - 2)
    return np.array(out), np.array(idx)

def to_world(q, y):
    gx, gy = px(q); return [round(float(gx * CELL), 2), round(float(y), 2), round(float(WORLD_Z - gy * CELL), 2)]

def h_at(q):
    gx, gy = px(q); return float(h[int(np.clip(gy, 0, GH - 1)), int(np.clip(gx, 0, GW - 1))])

def polyline_labels(curve_pts, values, mask):
    """distance (m) to the masked runs of a polyline and the value carried by its nearest point"""
    img = np.full((GH, GW), 255, np.uint8); pc = np.zeros((GH, GW), np.float32)
    for j in range(len(curve_pts) - 1):
        if not (mask[j] and mask[j + 1]): continue
        a_, b_, va, vb = curve_pts[j], curve_pts[j + 1], values[j], values[j + 1]
        pa, pb = tuple(int(round(v)) for v in px(a_)), tuple(int(round(v)) for v in px(b_))
        cv2.line(img, pa, pb, 0, 1); cv2.line(pc, pa, pb, float((va + vb) / 2), 1)
    _, labels = cv2.distanceTransformWithLabels(img, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    d = cv2.distanceTransform(img, cv2.DIST_L2, cv2.DIST_MASK_PRECISE) * CELL
    zero = img == 0; lut = np.zeros(labels.max() + 1, np.float32); lut[labels[zero]] = pc[zero]
    return d, lut[labels]

# The lift: a sheer cliff from the town up to a ledge, the basket hanging from a jib over the edge
L = P.LIFT
hx, hy = px(L["head"]); tx_, ty_ = px(L["toward"])
dirv = np.array([tx_ - hx, ty_ - hy], float); dirv /= np.linalg.norm(dirv)
s_m = ((xx - hx) * dirv[0] + (yy - hy) * dirv[1]) * CELL          # metres out from the head toward the town
lat = np.abs((xx - hx) * -dirv[1] + (yy - hy) * dirv[0]) * CELL
foot_xy = np.array([hx, hy]) + dirv * L["jib_m"] / CELL
foot_level = float(np.median(h[np.hypot(xx - foot_xy[0], yy - foot_xy[1]) * CELL < 4]))
cliff = np.clip((s_m - 2.4) / 1.2, 0, 1)                            # 1.2 m: as sheer as the ground can be
target = L["head_height"] * (1 - cliff) + foot_level * cliff
w = smooth(16, 9, lat) * smooth(-16, -7, s_m) * smooth(16, 10, s_m)
lift_w = smooth(16, 9, lat) * smooth(-16, -7, s_m) * smooth(16, 10, s_m)
h = h * (1 - lift_w) + target * lift_w
lift_target = target
lift_info = dict(name=L["name"], head=to_world(L["head"], L["head_height"]),
                 foot=[round(float(foot_xy[0] * CELL), 2), round(foot_level, 2), round(float(WORLD_Z - foot_xy[1] * CELL), 2)],
                 toward=[round(float(dirv[0]), 3), 0, round(float(-dirv[1]), 3)], jib=L["jib_m"])
print(f"lift: {foot_level:.0f} m -> {L['head_height']} m, a {L['head_height'] - foot_level:.0f} m ride")

T = P.PEAK_TRAIL
cp_pts = [(x, y) for x, y, k in T["pts"]]; kinds_cp = [k for x, y, k in T["pts"]]
curve, segi = curve_with_index(cp_pts)
kinds = np.array([kinds_cp[i] for i in segi])
seglen = np.linalg.norm(np.diff(curve, axis=0), axis=1).mean() * MPU
samp = np.array([h_at(q) for q in curve], float)
# Through a tunnel the floor runs straight from portal to portal, whatever the rock above does
tun = kinds == "tunnel"
k = 0
while k < len(curve):
    if tun[k]:
        e = k
        while e + 1 < len(curve) and tun[e + 1]: e += 1
        a_, b_ = max(0, k - 1), min(len(curve) - 1, e + 1)
        samp[a_:b_ + 1] = np.linspace(samp[a_], samp[b_], b_ - a_ + 1); k = e + 1
    k += 1
prof = cv2.GaussianBlur(samp.reshape(1, -1).astype(np.float32), (0, 0), max(1.0, 6 / seglen)).ravel().astype(np.float64)
prof[0], prof[-1] = samp[0], samp[-1]
# the lift head and the lookout stay where they are
fixed = np.zeros(len(curve), bool); fixed[0] = fixed[-1] = True
head_i = int(np.argmin(np.linalg.norm(curve - np.array(L["head"], float), axis=1))); prof[head_i] = L["head_height"]; fixed[head_i] = True
dmax = np.array([math.tan(math.radians(T["max_grade"][kinds[i] if kinds[i] in T["max_grade"] else "path"])) * seglen for i in range(len(curve) - 1)])
for _ in range(40000):
    dd = np.diff(prof); ex = np.sign(dd) * np.clip(np.abs(dd) - dmax, 0, None)
    if np.abs(ex).max() < 1e-3: break
    lo = np.where(fixed[:-1], 0, 0.5); hi = np.where(fixed[1:], 0, 0.5)
    both = lo + hi; both[both == 0] = 1
    prof[:-1] += ex * lo / both * (lo + hi); prof[1:] -= ex * hi / both * (lo + hi)
over = np.abs(np.diff(prof)) - dmax
print(f"Crystal Stair: worst grade overshoot {over.max():.2f} m per sample (0 = every kind within its limit)")

# Rock over the tunnels: from 5 m over the mouth to at least 11 m inside, falling away like a spur
if tun.any():
    along = np.zeros(len(curve))
    k = 0
    while k < len(curve):
        if tun[k]:
            e = k
            while e + 1 < len(curve) and tun[e + 1]: e += 1
            idx_ = np.arange(k, e + 1); along[idx_] = np.minimum(idx_ - k, e - idx_) * seglen; k = e + 1
        k += 1
    d_t, roof_t = polyline_labels(curve, prof + 5 + np.minimum(along, 10) * 0.6, tun)
    rib = roof_t + 4 * fbm(30, 3, 31) - 0.9 * np.maximum(d_t - 7, 0)
    h = np.where(d_t < 45, np.maximum(h, rib), h)

# Grade the open-air trail into the mountain: wide for paths, a shelf for stairs, thin for ledges
for kind, core, edge in (("path", 2.2, 7.0), ("stairs", 1.7, 5.0), ("ledge", 1.6, 4.4)):   # ledges: wide enough to walk, still a drop
    sel = kinds == kind
    if not sel.any(): continue
    m_ = np.convolve(sel.astype(float), np.ones(3), "same") > 0   # overlap a little at the joins
    d_k, val = polyline_labels(curve, prof, m_)
    w = smooth(edge, core, d_k) * smooth(2, 8, river_edge)
    h = h * (1 - w) + cv2.GaussianBlur(val, (0, 0), 1.5) * w

# the trail's grading spills round the lift head: cut the cliff sheer again so the basket hangs clear
h = h * (1 - lift_w) + lift_target * lift_w
peak_open_d = polyline_labels(curve, prof, ~tun)[0]   # painted as trail and kept clear of trees
after = np.array([h_at(q) for q in curve])
peak_trail = dict(name=T["name"], tunnels=[], ledges=[], stairs=[])
k = 0
while k < len(curve):
    e = k
    while e + 1 < len(curve) and kinds[e + 1] == kinds[k]: e += 1
    pts_ = []
    for j in range(max(0, k - 1), min(len(curve), e + 2)):
        pts_ += to_world(curve[j], prof[j] if kinds[k] == "tunnel" else after[j])
    if kinds[k] == "tunnel": peak_trail["tunnels"].append(dict(points=pts_))
    elif kinds[k] == "ledge": peak_trail["ledges"].append(dict(points=pts_))
    elif kinds[k] == "stairs": stairs.append(pts_)
    k = e + 1
open_air = ~tun
walk = np.where(tun, prof, after)
gr = np.degrees(np.arctan(np.abs(walk[3:] - walk[:-3]) / (3 * seglen)))
length = len(curve) * seglen
print(f"Crystal Stair: {length:.0f} m from {after[0]:.0f} m to {after[-1]:.0f} m; "
      f"{(tun.sum() * seglen):.0f} m of tunnel in {len(peak_trail['tunnels'])}, {len(peak_trail['ledges'])} ledges; "
      + ", ".join(f"{kd} steepest {gr[(kinds[:-3] == kd)].max():.0f} deg" for kd in ("path", "ledge", "stairs", "tunnel") if (kinds[:-3] == kd).any()))
print(f"   ground vs planned trail level: off by up to {np.abs(after - prof)[~tun].max():.1f} m")
for j in np.argsort(-gr)[:8]: print("     steep", np.round(curve[j], 1), kinds[j], f"{gr[j]:.0f} deg", "off", round(float(after[j] - prof[j]), 1))
cover = [h_at(q) - prof[j] for j, q in enumerate(curve) if tun[j]]
print(f"   rock over the tunnels: least {min(cover):.0f} m")

# ---------- a level pad under every building, then the village lanes held to a walkable slope ----------
def grade_lane(pts_m, inner, outer, vname, linear=False):
    v_ = next(p_ for p_ in P.VILLAGES if p_[0] == vname)
    pts_ = [((v_[1] * MPU + x_) / MPU, ((P.MAP_H - v_[2]) * MPU + z_) / MPU) for x_, z_ in pts_m]   # plan units, y south
    pts_ = [(a_, P.MAP_H - b_) for a_, b_ in pts_]
    curve = catmull(pts_, step=0.5)
    samp = np.array([h[int(np.clip(px(p)[1], 0, GH - 1)), int(np.clip(px(p)[0], 0, GW - 1))] for p in curve])
    seglen = max(np.linalg.norm(np.diff(curve, axis=0), axis=1).mean() * MPU, 0.2)
    prof = cv2.GaussianBlur(samp.reshape(1, -1).astype(np.float32), (0, 0), max(1.0, 6 / seglen)).ravel().astype(np.float64)
    if linear:   # a ramp: a steady climb from the ground at its foot to the ground at its head (the castle gate, say)
        prof = np.linspace(samp[0], samp[-1], len(samp))
    dmax = math.tan(math.radians(P.TRAIL_MAX_GRADE)) * seglen
    for _ in range(20000):
        dd = np.diff(prof); ex = np.sign(dd) * np.clip(np.abs(dd) - dmax, 0, None)
        if np.abs(ex).max() < 1e-3: break
        prof[:-1] += ex / 2; prof[1:] -= ex / 2
    cols = [px(p) for p in curve]
    xs_ = [c[0] for c in cols]; ys_ = [c[1] for c in cols]; m_ = int(outer / CELL) + 4
    x0, x1 = max(0, int(min(xs_)) - m_), min(GW, int(max(xs_)) + m_ + 1); y0, y1 = max(0, int(min(ys_)) - m_), min(GH, int(max(ys_)) + m_ + 1)
    img = np.full((y1 - y0, x1 - x0), 255, np.uint8); pc = np.zeros(img.shape, np.float32)
    for (a_, b_), ha, hb in zip(zip(cols[:-1], cols[1:]), prof[:-1], prof[1:]):
        pa = (int(round(a_[0])) - x0, int(round(a_[1])) - y0); pb = (int(round(b_[0])) - x0, int(round(b_[1])) - y0)
        cv2.line(img, pa, pb, 0, 1); cv2.line(pc, pa, pb, float((ha + hb) / 2), 1)
    _, labels = cv2.distanceTransformWithLabels(img, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    dd_ = cv2.distanceTransform(img, cv2.DIST_L2, cv2.DIST_MASK_PRECISE) * CELL
    zero = img == 0; lut = np.zeros(labels.max() + 1, np.float32); lut[labels[zero]] = pc[zero]
    w_ = smooth(outer, inner, dd_) * smooth(2, 8, river_edge[y0:y1, x0:x1])
    sub = h[y0:y1, x0:x1]
    h[y0:y1, x0:x1] = sub * (1 - w_) + cv2.GaussianBlur(lut[labels], (0, 0), 1.2) * w_
    after = np.array([h[int(np.clip(px(p)[1], 0, GH - 1)), int(np.clip(px(p)[0], 0, GW - 1))] for p in curve])
    st = max(1, int(round(4 / seglen)))
    return float(np.degrees(np.arctan(np.abs(after[st:] - after[:-st]) / (seglen * st))).max()) if len(after) > st else 0.0
def shape_line(r_, vname):
    """raise a ridge (r_["height"]) or cut a trench (r_["depth"]) along a line in a village's metres; r_["half"] its half-width"""
    v_ = next(p_ for p_ in P.VILLAGES if p_[0] == vname)
    pts_ = [px(((v_[1] * MPU + x_) / MPU, P.MAP_H - ((P.MAP_H - v_[2]) * MPU + z_) / MPU)) for x_, z_ in np.array(r_["points"]).reshape(-1, 2)]
    half = r_["half"]; m_ = int(half / CELL) + 4
    xs_ = [q[0] for q in pts_]; ys_ = [q[1] for q in pts_]
    x0, x1 = max(0, int(min(xs_)) - m_), min(GW, int(max(xs_)) + m_ + 1); y0, y1 = max(0, int(min(ys_)) - m_), min(GH, int(max(ys_)) + m_ + 1)
    img = np.full((y1 - y0, x1 - x0), 255, np.uint8)
    for a_, b_ in zip(pts_[:-1], pts_[1:]):
        cv2.line(img, (int(round(a_[0])) - x0, int(round(a_[1])) - y0), (int(round(b_[0])) - x0, int(round(b_[1])) - y0), 0, 1)
    d_ = cv2.distanceTransform(img, cv2.DIST_L2, cv2.DIST_MASK_PRECISE) * CELL
    if "height" in r_:
        h[y0:y1, x0:x1] += r_["height"] * smooth(half, half * 0.35, d_)
    else:
        h[y0:y1, x0:x1] -= r_["depth"] * smooth(half, half * 0.55, d_)
def level_pad(corners_m, blend, vname, level=None):
    v_ = next(p_ for p_ in P.VILLAGES if p_[0] == vname)
    poly = np.array([px(((v_[1] * MPU + x_) / MPU, P.MAP_H - ((P.MAP_H - v_[2]) * MPU + z_) / MPU)) for x_, z_ in corners_m])
    m_ = int(blend / CELL) + 3
    x0, x1 = max(0, int(poly[:, 0].min()) - m_), min(GW, int(poly[:, 0].max()) + m_ + 1); y0, y1 = max(0, int(poly[:, 1].min()) - m_), min(GH, int(poly[:, 1].max()) + m_ + 1)
    mask = np.zeros((y1 - y0, x1 - x0), np.uint8)
    cv2.fillPoly(mask, [np.round(poly - [x0, y0]).astype(np.int32)[[0, 1, 3, 2]]], 1)   # corners come as (-,-), (-,+), (+,-), (+,+)
    if not mask.any(): return 0.0
    sub = h[y0:y1, x0:x1]; target = float(np.median(sub[mask > 0]))
    if level is not None: target = next(v["y"] for v in village_info if v["name"] == vname) + level   # a set height above the village
    dist = cv2.distanceTransform((1 - mask).astype(np.uint8), cv2.DIST_L2, cv2.DIST_MASK_PRECISE) * CELL
    w_ = smooth(blend, 0, dist) * smooth(2, 8, river_edge[y0:y1, x0:x1])
    rise = float(np.abs(sub[mask > 0] - target).max())
    h[y0:y1, x0:x1] = sub * (1 - w_) + target * w_
    return rise
for vname, lay_ in LAYOUTS.items():
    T_ = lay_.get("terrain")
    if not T_: continue
    cut = [(p_["name"], level_pad(p_["corners"], p_["blend"], vname, p_.get("level"))) for p_ in T_.get("pads", [])]
    steep = [grade_lane(np.array(g_["points"]).reshape(-1, 2).tolist(), g_["inner"], g_["outer"], vname, g_.get("linear", False)) for g_ in T_.get("grade", [])]   # lanes last: they ramp into the pads
    for r_ in T_.get("ridges", []) + T_.get("trenches", []):   # last, so no lane's grading softens them: a bluff, a gorge
        shape_line(r_, vname)
    for p_ in T_.get("pits", []):   # a sunken court (the Old Stones): a round floor dug level, its edge steep under the stones that ring it
        v_ = next(q_ for q_ in P.VILLAGES if q_[0] == vname)
        cx_, cy_ = px(((v_[1] * MPU + p_["x"]) / MPU, P.MAP_H - ((P.MAP_H - v_[2]) * MPU + p_["z"]) / MPU))
        m_ = int(p_["r1"] / CELL) + 3; x0, x1, y0, y1 = int(cx_) - m_, int(cx_) + m_ + 1, int(cy_) - m_, int(cy_) + m_ + 1
        d_ = np.hypot(xx[y0:y1, x0:x1] - cx_, yy[y0:y1, x0:x1] - cy_) * CELL
        floor_ = float(h[int(cy_), int(cx_)]) - p_["depth"]
        w_ = smooth(p_["r1"], p_["r0"], d_)
        h[y0:y1, x0:x1] = h[y0:y1, x0:x1] * (1 - w_) + np.minimum(h[y0:y1, x0:x1], floor_) * w_
    print(f"{vname}: lanes graded (steepest {max(steep):.0f} deg), {len(cut)} pads levelled"
          + ((" (most cut or filled: " + ", ".join(f"{n_} {r_:.1f} m" for n_, r_ in sorted(cut, key=lambda c: -c[1])[:3]) + ")") if cut else "")
          + (f", {len(T_.get('ridges', []))} ridges and {len(T_.get('trenches', []))} gorges shaped" if T_.get("ridges") or T_.get("trenches") else ""))

# Where to stand in each place: the nearest dry, level spot to its centre (a river may run through a village)
for p_ in village_info + landmark_info:
    cx, cy = p_["x"] / CELL, (WORLD_Z - p_["z"]) / CELL
    r = int(p_["radius"] / CELL) + 2
    y0, y1, x0, x1 = max(0, int(cy) - r), min(GH, int(cy) + r + 1), max(0, int(cx) - r), min(GW, int(cx) + r + 1)
    sub_y, sub_x = np.mgrid[y0:y1, x0:x1]
    dist = np.hypot(sub_x - cx, sub_y - cy) * CELL
    ok_ = (river_edge[y0:y1, x0:x1] > 8) & ~wet[y0:y1, x0:x1] & (dist <= p_["radius"]) & (np.abs(h[y0:y1, x0:x1] - p_["y"]) < 0.6)
    if ok_.any():
        k = np.argmin(np.where(ok_, dist, np.inf))
        sy_, sx_ = np.unravel_index(k, ok_.shape)
        p_["spawn"] = [round(float((x0 + sx_) * CELL), 1), round(float(h[y0 + sy_, x0 + sx_]), 2), round(float(WORLD_Z - (y0 + sy_) * CELL), 1)]
    else:
        p_["spawn"] = [p_["x"], p_["y"], p_["z"]]
moved = [(p_["name"], round(math.hypot(p_["spawn"][0] - p_["x"], p_["spawn"][2] - p_["z"]))) for p_ in village_info + landmark_info if p_["spawn"][0] != p_["x"] or p_["spawn"][2] != p_["z"]]
print("footbridges:", len(bridges), "| stone stairs:", len(stairs), "with", sum(len(s_) // 3 for s_ in stairs), "steps")
print("stand-spots moved off water (m):", [m_ for m_ in moved if m_[1] > 2])

h = np.clip(h, 0, P.MAX_HEIGHT - 1)

# ---------- ground paint ----------
gy, gx = np.gradient(h, CELL)
slope = np.degrees(np.arctan(np.hypot(gx, gy)))
W = {}
W["Meadow"] = np.ones_like(h)
W["Fell grass"] = poly_mask(P.REGIONS["fells"], 60) * 1.5
W["Iron rock"] = poly_mask(P.REGIONS["iron"], 60) * 1.6
W["Dry scrub"] = poly_mask(P.REGIONS["scrub"], 90) * 1.4
W["Desert sand"] = poly_mask(P.REGIONS["basin"], 70) * 2.2
W["Forest floor"] = np.maximum.reduce([poly_mask(P.REGIONS[k], 60) for k in ("thorn", "conifer", "disillusion")]) * 1.6
W["Fell grass"] = np.maximum(W["Fell grass"], poly_mask(P.REGIONS["mistral"], 30) * 1.6)
W["Ash"] = np.maximum(poly_mask(P.REGIONS["ash"], 80) * 1.6, poly_mask(P.REGIONS["hellgate"], 50) * 2.4)
W["Marsh"] = np.maximum(poly_mask(P.REGIONS["marsh"], 70), poly_mask(P.REGIONS["saltmarsh"], 70)) * 1.7
sp = P.SALT_PAN; spx, spy = px((sp["x"], sp["y"]))
pan = smooth(1.25, 0.8, ((xx - spx) / (sp["rx"] * MPU / CELL)) ** 2 + ((yy - spy) / (sp["ry"] * MPU / CELL)) ** 2)
W["Sand and salt"] = np.maximum.reduce([pan * 4, smooth(P.SEA_LEVEL + 3.5, P.SEA_LEVEL + 1.0, h) * (land > 0.3) * 3,
                                     poly_mask(P.REGIONS["sunfall"], 20) * 5])
road = np.full((GH, GW), np.inf, np.float32)
for r in P.ROADS: road = np.minimum(road, line_field(r)[0])
paths = np.full((GH, GW), np.inf, np.float32)
for r in P.PATHS: paths = np.minimum(paths, line_field(r)[0])
paths = np.minimum(paths, peak_open_d)
# village lanes, from each village's layout (Tools/world/villages/*.json, written by its .py)
for lay in LAYOUTS.values():
    vc = next(v for v in village_info if v["name"] == lay["village"])
    for L in lay["lanes"]:
        q = np.array(L["points"]).reshape(-1, 2)
        pts_ = [((vc["x"] + x) / MPU, P.MAP_H - (vc["z"] + z) / MPU) for x, z in q]
        paths = np.minimum(paths, line_field(pts_)[0] + 0.3)
    print("lanes painted for", lay["village"])
W["Road dirt"] = np.maximum(smooth(3.8, 2.2, road), smooth(2.2, 1.2, paths)) * 6
road = np.minimum(road, paths + 1.5)          # paths keep trees off them too
W["Rock"] = smooth(32, 42, slope) * 4 + smooth(240, 300, h) * 2 + poly_mask(P.REGIONS["tabor"], 30) * smooth(90, 160, h) * 3
W["Snow"] = smooth(330, 370, h + 25 * n_mid) * 8 * (1 - poly_mask(P.REGIONS["hellgate"], 60))   # a hot volcano keeps no snow
names = [n for n, _ in P.LAYERS]
stack = np.stack([W.get(n, np.zeros_like(h)) for n in names]).astype(np.float32)
stack /= stack.sum(0, keepdims=True)

# ---------- planting: each kind grows where the land suits it ----------
def at(field, X, Y):
    return field[np.clip(Y, 0, GH - 1), np.clip(X, 0, GW - 1)]
step = P.TREE_CELL / CELL
gy_, gx_ = np.mgrid[0:GH:step, 0:GW:step]
cx_ = (gx_ + rng.random(gx_.shape) * step).astype(int).ravel()
cy_ = (gy_ + rng.random(gy_.shape) * step).astype(int).ravel()
hh, sl, rd, re_ = at(h, cx_, cy_), at(slope, cx_, cy_), at(road, cx_, cy_), at(river_edge, cx_, cy_)
plot_clear = np.zeros(cx_.shape, bool)
for v in village_info:
    vx_, vy_ = v["x"] / CELL, (WORLD_Z - v["z"]) / CELL
    plot_clear |= np.hypot(cx_ - vx_, cy_ - vy_) * CELL < v["radius"] + 14
ok = (at(land, cx_, cy_) > 0.5) & (hh > P.SEA_LEVEL + 3) & ~at(wet, cx_, cy_) & (re_ > 3) & (sl < 40) & (rd > 6) & ~plot_clear
ok &= at(W["Snow"], cx_, cy_) < 0.5
m = lambda name, blur=40: at(poly_mask(P.REGIONS[name], blur), cx_, cy_)
fells, iron, scrub, basin, thornm, conif, ash, marshm, saltm, hell, dis, mis, tab, sun = (m(k) for k in
    ["fells", "iron", "scrub", "basin", "thorn", "conifer", "ash", "marsh", "saltmarsh", "hellgate", "disillusion", "mistral", "tabor", "sunfall"])
for l in landmark_info:
    plot_clear |= np.hypot(cx_ - l["x"] / CELL, cy_ - (WORLD_Z - l["z"]) / CELL) * CELL < l["radius"] + 8
for lay in LAYOUTS.values():   # a village's own places no wild tree may grow (its sheep hill, its farm past the plot)
    vc = next(v for v in village_info if v["name"] == lay["village"])
    for x_, z_, r_ in lay.get("terrain", {}).get("clear", []):
        plot_clear |= np.hypot(cx_ - (vc["x"] + x_) / CELL, cy_ - (WORLD_Z - vc["z"] - z_) / CELL) * CELL < r_
ok &= ~plot_clear   # (the landmarks' and the layouts' clear places too: these came after ok was first worked out)
copse = at(smooth(0.58, 0.68, fbm(420, 3, 11)), cx_, cy_)        # clumps of woodland in open country
lowland = smooth(160, 110, hh)
dry = np.maximum(basin, 0.6 * scrub)
pine_band = smooth(95, 140, hh) * smooth(330, 290, hh)
open_land = np.clip(1 - np.maximum.reduce([fells, iron, scrub, thornm, conif, ash, marshm, saltm, hell, dis, mis, tab, sun]), 0, 1)
dens = np.zeros((len(P.TREE_KINDS), cx_.size), np.float32)      # chance per 5 m cell
dens[0] = open_land * lowland * (0.025 + 0.38 * copse) + fells * 0.06 + thornm * 0.50 + dis * 0.55 + mis * 0.02 * (1 + 8 * copse)
dens[1] = thornm * 0.025 + dis * 0.012
dens[2] = np.maximum(conif * 0.55, pine_band * 0.45) * (1 - dry) * (1 - ash) * (1 - hell) + iron * 0.04 + dis * 0.2 + tab * 0.3
dens[4] = (re_ < 22) * lowland * 0.30 * (1 - dry) + marshm * 0.06
dens[5] = ash * 0.03 + hell * smooth(260, 200, hh) * 0.03 + marshm * 0.04
dens[6] = scrub * (1 - basin) * 0.07 + iron * 0.08 + saltm * 0.03 + fells * 0.02 + mis * 0.05 + sun * 0.06 + tab * 0.04
dens[4] += sun * 0.03
dens *= ok[None, :]
dens[[0, 1, 3, 4, 5, 6]] *= (sl < 33)[None, :]          # only pines cling to the steepest slopes
total = dens.sum(0)
keep = rng.random(total.size) < np.clip(total, 0, 0.95)
pick = np.array([rng.choice(len(P.TREE_KINDS), p=dens[:, i] / dens[:, i].sum()) for i in np.flatnonzero(keep)], int)
tx, ty, tk = cx_[keep], cy_[keep], pick
extra = []
# orchards in rows, and the Dusthaven oasis ring
for (x0, y0, x1, y1) in P.ORCHARDS:
    for yy_m in np.arange(y0 * MPU, y1 * MPU, 6.0):
        for xx_m in np.arange(x0 * MPU, x1 * MPU, 7.0):
            extra.append((xx_m / CELL + rng.normal(0, 0.3), yy_m / CELL + rng.normal(0, 0.3), 3))
ov = next(v for v in village_info if v["name"] == P.OASIS[0])
for a in np.linspace(0, 2 * np.pi, 70, endpoint=False):
    r_ = rng.uniform(P.OASIS[1], P.OASIS[2]) * MPU / CELL
    extra.append((ov["x"] / CELL + np.cos(a) * r_, (WORLD_Z - ov["z"]) / CELL + np.sin(a) * r_, 4))
ex = np.array(extra)
exi, eyi = ex[:, 0].astype(int), ex[:, 1].astype(int)
eok = (at(h, exi, eyi) > P.SEA_LEVEL + 2) & (at(slope, exi, eyi) < 30) & (at(road, exi, eyi) > 5) & (at(river_edge, exi, eyi) > 4) & ~at(wet, exi, eyi)
for v in village_info:
    eok &= np.hypot(exi - v["x"] / CELL, eyi - (WORLD_Z - v["z"]) / CELL) * CELL > v["radius"] + 8
for lay in LAYOUTS.values():
    vc = next(v for v in village_info if v["name"] == lay["village"])
    for x_, z_, r_ in lay.get("terrain", {}).get("clear", []):
        eok &= np.hypot(exi - (vc["x"] + x_) / CELL, eyi - (WORLD_Z - vc["z"] - z_) / CELL) * CELL > r_
tx = np.concatenate([tx, ex[eok, 0]]); ty = np.concatenate([ty, ex[eok, 1]]); tk = np.concatenate([tk, ex[eok, 2].astype(int)])
for lay in LAYOUTS.values():   # the trees a village plants itself, among its houses
    vc = next(v for v in village_info if v["name"] == lay["village"])
    own = [((vc["x"] + x_) / CELL, (WORLD_Z - vc["z"] - z_) / CELL, P.TREE_KINDS.index(k_)) for x_, z_, k_ in lay.get("trees", [])]
    if own:
        own = np.array(own)
        tx = np.concatenate([tx, own[:, 0]]); ty = np.concatenate([ty, own[:, 1]]); tk = np.concatenate([tk, own[:, 2].astype(int)])
        print("trees planted in", lay["village"], len(own))
scale = np.clip(rng.normal(1.0, 0.16, tk.size), 0.7, 1.4)
trees = dict(kinds=P.TREE_KINDS, k=tk.tolist(),
             x=np.round(tx * CELL, 1).tolist(), z=np.round(WORLD_Z - ty * CELL, 1).tolist(),
             s=np.round(scale, 2).tolist(), r=np.round(rng.uniform(0, 360, tk.size), 0).tolist())
json.dump(trees, open(os.path.join(OUT, "trees.json"), "w"), separators=(",", ":"))
print("trees", tk.size, {n: int((tk == i).sum()) for i, n in enumerate(P.TREE_KINDS)})

# ---------- write for Unity ----------
hU = cv2.resize(h, (HRES, HRES), interpolation=cv2.INTER_AREA)[::-1]        # row 0 = south for TerrainData
with gzip.open(os.path.join(OUT, "heights.r16.gz"), "wb", 9) as f:
    f.write(np.round(hU / P.MAX_HEIGHT * 65535).astype("<u2").tobytes())
for k in range(math.ceil(len(names) / 4)):
    ch = [cv2.resize(stack[i], (ARES, ARES), interpolation=cv2.INTER_AREA) if i < len(names) else np.zeros((ARES, ARES)) for i in range(4 * k, 4 * k + 4)]
    Image.fromarray((np.clip(np.stack(ch, -1), 0, 1) * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, f"splat{k}.png"))
roads3 = [[[round(px_[0] * MPU, 1), round((P.MAP_H - px_[1]) * MPU, 1)] for px_ in catmull(r, step=20)] for r in P.ROADS]
meta = dict(size=[round(WORLD_X, 2), P.MAX_HEIGHT, round(WORLD_Z, 2)], heightRes=HRES, alphaRes=ARES, seaLevel=P.SEA_LEVEL,
            layers=[dict(name=n, color=list(c)) for n, c in P.LAYERS], splats=math.ceil(len(names) / 4),
            villages=village_info, landmarks=landmark_info, rivers=river_info, lakes=lake_info, roads=[dict(points=[v for p in r for v in p]) for r in roads3],
            bridges=[dict(ends=b) for b in bridges], stairs=[dict(points=s_) for s_ in stairs],
            peakTrail=peak_trail, lift=lift_info)
json.dump(meta, open(os.path.join(OUT, "world.json"), "w"), indent=1)
# each village's layout goes to Unity as it is (menu 6 builds the village from it)
import shutil as _shutil
os.makedirs(os.path.join(OUT, "Villages"), exist_ok=True)
for vf in sorted(_glob.glob(os.path.join(os.path.dirname(os.path.abspath(__file__)), "villages", "*.json"))):
    if "village" in json.load(open(vf)): _shutil.copy(vf, os.path.join(OUT, "Villages", os.path.basename(vf)))

# ---------- preview: painted map with hill shading ----------
cols = np.array([c for _, c in P.LAYERS], np.float32)
rgb = np.einsum("lhw,lc->hwc", stack, cols)
light = np.clip(0.75 + (-gx * 0.7 + gy * 0.7) * 0.9, 0.35, 1.25)[..., None]   # sun from the north-west
rgb = rgb * light
waterm = (h < P.SEA_LEVEL - 0.2)[..., None]
rgb = np.where(waterm, np.array([0.17, 0.43, 0.54]) * (0.85 + 0.15 * smooth(-18, 0, h - P.SEA_LEVEL))[..., None], rgb)
for L in lake_info:
    cx, cy = px((L["x"] / MPU, P.MAP_H - L["z"] / MPU))
    e = ((xx - cx) / (L["rx"] / CELL)) ** 2 + ((yy - cy) / (L["rz"] / CELL)) ** 2
    rgb[(e < 1) & (h < L["level"])] = (0.25, 0.56, 0.71)
for R in river_info:
    q = np.array(R["points"]).reshape(-1, 4)
    pts = np.array([[p[0] / CELL, (WORLD_Z - p[2]) / CELL] for p in q], np.int32)
    cv2.polylines(rgb, [pts], False, (0.25, 0.56, 0.71), max(2, int(q[0][3] / CELL)))
tree_col = [(0.20, 0.36, 0.16), (0.12, 0.28, 0.12), (0.14, 0.30, 0.20), (0.42, 0.55, 0.22), (0.38, 0.52, 0.28), (0.30, 0.25, 0.22), (0.40, 0.42, 0.24)]
for X_, Y_, K_ in zip(tx.astype(int), ty.astype(int), tk):
    cv2.circle(rgb, (X_, Y_), 3 if K_ != 1 else 5, tree_col[K_], -1)
img = (np.clip(rgb, 0, 1) * 255).astype(np.uint8)
img = cv2.resize(img, (1000, int(1000 * GH / GW)), interpolation=cv2.INTER_AREA)
for v in village_info:
    c = (int(v["x"] / WORLD_X * 1000), int((WORLD_Z - v["z"]) / WORLD_Z * img.shape[0]))
    cv2.circle(img, c, 9, (242, 193, 78) if v["chapter"] else (255, 255, 255), -1, cv2.LINE_AA)
    cv2.circle(img, c, 9, (20, 20, 20), 2, cv2.LINE_AA)
    cv2.putText(img, v["name"], (c[0] + 12, c[1] - 8), cv2.FONT_HERSHEY_DUPLEX, 0.6, (20, 20, 20), 4, cv2.LINE_AA)
    cv2.putText(img, v["name"], (c[0] + 12, c[1] - 8), cv2.FONT_HERSHEY_DUPLEX, 0.6, (255, 255, 255), 1, cv2.LINE_AA)
for l in landmark_info:
    c = (int(l["x"] / WORLD_X * 1000), int((WORLD_Z - l["z"]) / WORLD_Z * img.shape[0]))
    cv2.drawMarker(img, c, (255, 255, 255), cv2.MARKER_DIAMOND, 12, 3, cv2.LINE_AA)
    cv2.drawMarker(img, c, (30, 30, 30), cv2.MARKER_DIAMOND, 12, 1, cv2.LINE_AA)
Image.fromarray(img).save(os.path.join(OUT, "preview.png"))

# ---------- checks ----------
land_px = land > 0.5
walk = (slope < 45) & land_px & (h > P.SEA_LEVEL)
print(f"highest point {h.max():.0f} m; land walkable (< 45 deg) {walk.sum() / max(1, (land_px & (h > P.SEA_LEVEL)).sum()) * 100:.1f}%")
print("wrote", OUT)
