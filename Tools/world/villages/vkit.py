"""The village kit: what every village generator after Hearthvale shares.

A village script makes a Village, adds its buildings, lanes, rails, walls and folk, then calls v.write().
Positions are metres from the village centre (x east, z north); yaw is the way the front faces, in degrees
clockwise from north. The checks (out of the river, off the road, inside the plot, nothing overlapping, lanes
round buildings not through them) print as "problems"; the plan image is drawn by draw_plan.py.
Scale as Hearthvale (Zak, Dec 2026): footprints given in the browser's tiles x 1.5 m are drawn FOOT bigger,
and homes HOME_GROW bigger again so their rooms have floor.
"""
import json, math, os, random
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..", "..", "..")
META = json.load(open(os.path.join(ROOT, "Assets", "Luminar", "World", "world.json")))
STORY = json.load(open(os.path.join(ROOT, "Assets", "Luminar", "Resources", "Story", "story.json"), encoding="utf-8"))

FOOT = 1.6
HOME_GROW = 1.3
GROW = {"log", "cottage", "chapel", "mill", "sawmill", "barn", "watchtower", "stall", "stage", "inn", "keep", "forge", "smelter", "shed", "hall"}
HOMES = {"log", "cottage"}
# how far in front of a building its porch, steps or door yard reach (kept clear of everything else)
FRONT = {"log": 3.4, "cottage": 2.0, "chapel": 4.0, "inn": 1.6, "keep": 2.5, "forge": 3.0, "hall": 2.0, "mine": 4.0, "tomb": 2.0}
# what may stand on the square, cross a lane, or go without a level pad of its own
SMALL = {"statue", "well", "stall", "stage", "tree", "board", "bridge", "banner", "anvil", "brazier", "cart", "rack", "barrels", "cactus", "jugs", "spices", "rugrack", "wayside", "hives"}
NO_PAD = SMALL | {"balcony", "templecourt", "stoa", "pasture", "mill", "sawmill", "slag", "mine", "headframe", "smelter", "ship", "boat", "pier", "slip", "grotto", "boardwalk", "racks", "crane", "ropebridge", "stones", "firering", "stairs", "circlewall", "throne", "vault"}


def face(x, z, tx, tz): return round(math.degrees(math.atan2(tx - x, tz - z)) % 360, 1)
def jit(name): return ((sum(map(ord, name)) * 37) % 11 - 5) * 0.8   # a few degrees off square, the same every run
def seg_d(x, z, a, b):
    ax, az = a; bx, bz = b; vx, vz = bx - ax, bz - az
    t = max(0, min(1, ((x - ax) * vx + (z - az) * vz) / (vx * vx + vz * vz or 1)))
    return math.hypot(x - ax - vx * t, z - az - vz * t)
def poly_d(x, z, pts): return min(seg_d(x, z, a, b) for a, b in zip(pts[:-1], pts[1:]))


import gzip
_HGT = {}
def ground_field(path=None):
    """the built ground (heights.r16.gz) as metres, and a sampler: run build_world.py first"""
    path = path or os.path.join(ROOT, "Assets", "Luminar", "World", "heights.r16.gz")
    if path not in _HGT:
        import cv2
        S = META["size"]; res = META["heightRes"]
        h = np.frombuffer(gzip.open(path).read(), "<u2").reshape(res, res).astype(np.float32) / 65535 * S[1]
        def H(x, z):
            gx, gz = x / S[0] * (res - 1), z / S[2] * (res - 1)
            return float(cv2.remap(h, np.float32([[gx]]), np.float32([[gz]]), cv2.INTER_LINEAR)[0, 0])
        _HGT[path] = H
    return _HGT[path]
SHORES = os.path.join(HERE, "shores.json")   # the sea's edge as the land lay before any village was built on it (fixed once)


class Village:
    def __init__(self, name, look="valley"):
        self.name = name
        self.V = next(v for v in META["villages"] if v["name"] == name)
        self.CX, self.CZ = self.V["x"], self.V["z"]
        self.look = look
        self.B, self.LANES, self.RAILS, self.WALLS, self.FOLK, self.TREES = [], [], [], [], [], []
        self.RAMPS = []   # lanes graded as one steady climb, end to end (after all the others)
        self.problems = []
        self.rivers = []   # (name, local points, half width)
        for r in META["rivers"]:
            p = np.array(r["points"]).reshape(-1, 4)
            q = np.c_[p[:, 0] - self.CX, p[:, 2] - self.CZ]
            if np.hypot(*q.T).min() < 400: self.rivers.append((r["name"], q, float(p[0, 3])))
        self.lakes = [l for l in META.get("lakes", []) if math.hypot(l.get("x", 0) - self.CX, l.get("z", 0) - self.CZ) < 600]
        self.roads = []
        for r in META["roads"]:
            q = np.array(r["points"]).reshape(-1, 2) - [self.CX, self.CZ]
            if np.hypot(*q.T).min() < 300: self.roads.append([tuple(map(float, p)) for p in q])
        cs = [c for c in STORY["chapels"] if c["town"] == name]
        self.chapel = cs[0] if cs else None
        self.sea = META["seaLevel"] - self.V["y"]   # the sea's surface, in metres below the village
        self.square = None
        self.palisade = None
        self.relief = []
        self.clear = []
        self.market = None
        self.extra = {}
        self.sea_check = False

    # ---- water ----
    def river_d(self, x, z, name=None):
        """distance to the nearest river's middle line, less its half-width: < 0 in the water"""
        best = 1e9
        for n, q, half in self.rivers:
            if name and n != name: continue
            best = min(best, poly_d(x, z, q) - half)
        return best
    def river_frame(self, name):
        """(O, U, N): the river point nearest the centre, downstream, and across to its left-hand (+) bank"""
        q = next(q for n, q, _ in self.rivers if n == name)
        k = int(np.argmin([np.linalg.norm((a + b) / 2) for a, b in zip(q[:-1], q[1:])]))
        A, B = q[k], q[k + 1]; U = (B - A) / np.linalg.norm(B - A); N = np.array([-U[1], U[0]])
        return A + U * np.dot(-A, U), U, N

    def ground(self, x, z):
        """the ground's height above the village's level, as last built (the sea and lakes keep their natural ground)"""
        return ground_field()(self.CX + x, self.CZ + z) - self.V["y"]
    def shore(self, angle, r0=0, r1=400):
        """walking out from the centre at angle (degrees from east), the first point at the sea's edge, on the land as it lay
        before the village was built (the quays and breakwaters move the real edge): kept in shores.json"""
        cache = json.load(open(SHORES)) if os.path.exists(SHORES) else {}
        key = f"{angle:g}"
        if key in cache.get(self.name, {}): return tuple(cache[self.name][key])
        nat = ground_field(os.environ.get("NATURAL_HEIGHTS"))
        a = math.radians(angle); got = None
        for r in np.arange(r0, r1, 0.5):
            x, z = r * math.cos(a), r * math.sin(a)
            if nat(self.CX + x, self.CZ + z) - self.V["y"] < self.sea: got = (round(x, 1), round(z, 1)); break
        cache.setdefault(self.name, {})[key] = got
        json.dump(cache, open(SHORES, "w"), indent=0)
        return got

    # ---- building ----
    def add(self, kind, name, x, z, yaw, w, d, **kw):
        if kind in GROW: w, d = round(w * FOOT, 2), round(d * FOOT, 2)
        if kind in HOMES: w, d = round(w * HOME_GROW, 2), round(d * HOME_GROW, 2)
        b = dict(kind=kind, name=name, x=round(float(x), 2), z=round(float(z), 2), yaw=round(float(yaw) % 360, 1), w=w, d=d, **kw)
        self.B.append(b); return b
    def get(self, name): return next(b for b in self.B if b["name"] == name)
    @staticmethod
    def local(b, lx, lz):
        """a point in a building's own frame (x to its right, z out of its front)"""
        a_ = math.radians(b["yaw"]); f_ = (math.sin(a_), math.cos(a_)); r_ = (f_[1], -f_[0])
        return round(b["x"] + r_[0] * lx + f_[0] * lz, 2), round(b["z"] + r_[1] * lx + f_[1] * lz, 2)
    def door(self, name, out=None):
        b = self.get(name); return self.local(b, 0, b["d"] / 2 + (FRONT.get(b["kind"], 1.0) if out is None else out))

    # ---- folk: at a building, offset in the village's frame, facing (deg) ----
    def folk(self, name, look, at, lines, near=None, face_to=None, **kw):
        f = dict(name=name, look=look, at=at, lines=lines, **kw)
        if near is not None:
            b = self.get(at)
            f["offset"] = [round(near[0] - b["x"], 2), round(near[1] - b["z"], 2)]
            if face_to is not None: f["face"] = face(near[0], near[1], *face_to)
        self.FOLK.append(f); return f

    # ---- checks ----
    @staticmethod
    def corners(b, pad=0.0):
        yaw = math.radians(b["yaw"]); f = np.array([math.sin(yaw), math.cos(yaw)]); r = np.array([f[1], -f[0]])
        front = FRONT.get(b["kind"], 0.0); back = 4.2 if b["kind"] == "inn" else 0.0
        hw, hd = b["w"] / 2 + pad, b["d"] / 2 + pad
        c = np.array([b["x"], b["z"]])
        return [c + r * sx * hw + f * (sz * hd + (front if sz > 0 else -back)) for sx in (-1, 1) for sz in (-1, 1)]
    @classmethod
    def overlap(cls, a, b, gap=1.0):
        pa, pb = np.array(cls.corners(a, gap / 2))[[0, 1, 3, 2]], np.array(cls.corners(b, gap / 2))[[0, 1, 3, 2]]
        for poly in (pa, pb):
            for i in range(4):
                e = poly[(i + 1) % 4] - poly[i]; ax_ = np.array([-e[1], e[0]])
                if pa.dot(ax_).max() < pb.dot(ax_).min() or pb.dot(ax_).max() < pa.dot(ax_).min(): return False
        return True
    @staticmethod
    def in_core(b, x, z, pad):
        a_ = math.radians(b["yaw"]); f_ = (math.sin(a_), math.cos(a_)); r_ = (f_[1], -f_[0])
        dx, dz = x - b["x"], z - b["z"]; lx = dx * r_[0] + dz * r_[1]; lz = dx * f_[0] + dz * f_[1]
        return abs(lx) < b["w"] / 2 + pad and abs(lz) < b["d"] / 2 + pad
    def in_square(self, x, z, pad=0.0):
        s = self.square
        if not s: return False
        a_ = math.radians(s["yaw"]); f_ = (math.sin(a_), math.cos(a_)); r_ = (f_[1], -f_[0])
        dx, dz = x - s["x"], z - s["z"]
        return abs(dx * r_[0] + dz * r_[1]) < s["w"] / 2 + pad and abs(dx * f_[0] + dz * f_[1]) < s["d"] / 2 + pad

    def check(self, plot, far=(), wet_ok=("bridge", "mill", "sawmill", "smelter", "quay", "boat", "gate", "pier", "ship", "lighthouse", "breakwater", "slip", "grotto", "boardwalk", "crane", "barrels", "racks", "barrow"), road_ok=SMALL | {"bridge", "gate", "arch", "souk", "cardo", "arcade", "camel", "pgate"}):
        P = self.problems
        for b in self.B:
            cs = self.corners(b)
            if b["kind"] not in wet_ok and min(self.river_d(*p) for p in cs + [np.array([b["x"], b["z"]])]) < 2.5: P.append(f"{b['name']} is in the river")
            if b["kind"] not in wet_ok and self.sea_check:
                low = min(self.ground(*p) for p in cs)
                if low < self.sea + 0.8 and b.get("level", -99) < self.sea + 0.8 and not b.get("stilt"): P.append(f"{b['name']} is in the sea ({low - self.sea:.1f} m above it)")
            if b["kind"] not in road_ok and self.roads and not b.get("deck"):
                pts = cs + [np.array([b["x"], b["z"]])] + [(cs[i] + cs[j]) / 2 for i, j in ((0, 1), (2, 3), (0, 2), (1, 3))]
                rd = min(poly_d(*p, R) for p in pts for R in self.roads)
                if rd < 3.6: P.append(f"{b['name']} is on the road ({rd:.1f} m)")
            lim = far.get(b["kind"], far.get(b["name"], plot)) if isinstance(far, dict) else plot
            if max(math.hypot(*p) for p in cs) > lim: P.append(f"{b['name']} reaches past the plot")
            if self.square and b["kind"] not in SMALL | {"yard", "apron", "platform", "templecourt"}:
                if any(self.in_square(*p) for p in cs): P.append(f"{b['name']} intrudes on the square")
        solid = [b for b in self.B if b["kind"] not in ("bridge", "banner", "yard", "apron", "camel", "palm", "platform", "templecourt", "arch", "cloister")]
        WATER = {"quay", "breakwater", "lighthouse", "boat", "ship", "pier", "boardwalk", "slip", "crane", "barrels", "racks", "stairs", "gate"}
        for i, a in enumerate(solid):
            for b in solid[i + 1:]:
                if a["kind"] in WATER and b["kind"] in WATER: continue   # moored alongside, built onto each other
                if a.get("deck", 0) != b.get("deck", 0) or "ropebridge" in (a["kind"], b["kind"]): continue   # up in the trees, over the ground
                if (a["kind"] == "boardwalk") != (b["kind"] == "boardwalk") and {a["kind"], b["kind"]} & HOMES: continue   # the Strand runs past their porches
                if {a["kind"], b["kind"]} & {"cardo", "arcade", "souk"} and {a["kind"], b["kind"]} & SMALL: continue   # goods under the porticoes
                if self.overlap(a, b, getattr(self, "house_gap", 1.0)): P.append(f"{a['name']} overlaps {b['name']}")
        for li, L in enumerate(self.LANES + self.RAILS + self.RAMPS):
            hit = set()
            for (ax, az), (bx, bz) in zip(L[:-1], L[1:]):
                for t in np.linspace(0, 1, 30):
                    x, z = ax + (bx - ax) * t, az + (bz - az) * t
                    for b in self.B:
                        if b.get("deck", 0) > 0: continue
                        if b["kind"] not in SMALL | {"pasture", "garden", "yard", "shed", "mine", "headframe", "gate", "yard", "apron", "platform", "templecourt", "quay", "boardwalk", "breakwater", "pier", "market", "souk", "palm", "camel", "terrace", "stairs", "arch", "cardo", "arcade", "pgate", "cloister", "circlewall", "statue"} and self.in_core(b, x, z, 0.6): hit.add(b["name"])
            if hit: P.append(f"lane {li} runs through {sorted(hit)}")
        for w in self.WALLS:
            pts = [tuple(p) for p in np.array(w["points"]).reshape(-1, 2)]
            for b in self.B:
                if b["kind"] in ("bridge", "gate", "banner", "yard", "apron", "platform", "templecourt", "stairs") or b.get("wall_ok"): continue
                if min(poly_d(*p, pts) for p in self.corners(b) + [np.array([b["x"], b["z"]])]) < 3.2: P.append(f"{b['name']} is on the town wall")
        print(f"{self.name} problems:", P or "none")

    # ---- the land ----
    def terrain(self):
        sq = []
        if self.square:
            s = self.square; sq = [dict(name="The Town Square", corners=self.fp(dict(kind="square", x=s["x"], z=s["z"], yaw=s["yaw"], w=s["w"] + 1, d=s["d"] + 1), 0.5), blend=6.0)]
        pads = sq + [dict(name=b["name"], corners=self.fp(b, 1.0), blend=b.pop("blend", 5.0), **({"level": b.pop("level")} if "level" in b else {}))
                     for b in self.B if b["kind"] not in NO_PAD and not b.get("no_pad") and not b.get("deck") and not b.get("stilt")]
        grade = [dict(points=[round(float(v), 2) for p_ in L for v in p_], inner=2.2, outer=5.5) for L in self.LANES + self.RAILS]
        grade += [dict(points=[round(float(v), 2) for p_ in L for v in p_], inner=2.4, outer=6.0, linear=True) for L in self.RAMPS]   # last: steady climbs
        clear = [[round(b["x"], 1), round(b["z"], 1), round(math.hypot(b["w"], b["d"]) / 2 + 6, 1)] for b in self.B if b["kind"] not in ("bridge",)] + self.clear
        for w in self.WALLS:
            for p in np.array(w["points"]).reshape(-1, 2): clear.append([round(float(p[0]), 1), round(float(p[1]), 1), 8.0])
        return dict(relief=self.relief, pads=pads, grade=grade, clear=clear, ridges=getattr(self, "ridges", []), trenches=getattr(self, "trenches", []),
                    pits=getattr(self, "pits", []), **({"coast": self.coast} if getattr(self, "coast", None) else {}))
    @classmethod
    def fp(cls, b, pad): return [[round(float(v), 2) for v in q] for q in cls.corners(b, pad)]

    # ---- trees among the houses ----
    def free(self, x, z, pad=3.2, lane=3.0):
        for b in self.B:
            if b["kind"] in ("bridge", "banner", "yard", "apron", "ropebridge", "platform", "templecourt") or b.get("deck", 0) > 0: continue
            if self.in_core(b, x, z, pad + (FRONT.get(b["kind"], 0) / 2)): return False
        if any(seg_d(x, z, a, b) < lane for L in self.LANES + self.RAILS + self.RAMPS for a, b in zip(L[:-1], L[1:])): return False
        if any(poly_d(x, z, R) < 6 for R in self.roads): return False
        for w in self.WALLS:
            if poly_d(x, z, [tuple(p) for p in np.array(w["points"]).reshape(-1, 2)]) < 5: return False
        if self.in_square(x, z, 3.0): return False
        if self.river_d(x, z) < 1.5: return False
        if any(math.hypot(x - t[0], z - t[1]) < 6 for t in self.TREES): return False
        return True
    def plant(self, kind, n, r0, r1, seed=11, pad=4.0, test=None, spot=None):
        rnd = random.Random(seed + len(self.TREES)); got = 0; tries = 0
        while got < n and tries < n * 400:
            tries += 1
            if spot: x, z = spot(rnd)
            else:
                a_, r_ = rnd.uniform(0, 2 * math.pi), math.sqrt(rnd.uniform(r0 * r0, r1 * r1))
                x, z = r_ * math.cos(a_), r_ * math.sin(a_)
            if (test is None or test(x, z)) and self.free(x, z, pad, 3.0):
                self.TREES.append([round(x, 2), round(z, 2), kind]); got += 1
        return got
    def orchards(self, seed=5, kinds=("cottage", "log")):
        rnd = random.Random(seed)
        for b in self.B:
            if b["kind"] in kinds:
                for lx in (-0.3, 0.3):
                    if rnd.random() < 0.7:
                        x, z = self.local(b, lx * b["w"] + rnd.uniform(-1.5, 1.5), -b["d"] / 2 - rnd.uniform(4.5, 7.5))
                        if self.free(x, z, 2.5, 2.5): self.TREES.append([x, z, "Orchard"])

    # ---- out ----
    def write(self):
        out = dict(village=self.name, centre=[self.CX, self.V["y"], self.CZ], look=self.look, sea=round(float(self.sea), 2), square=self.square, market=self.market,
                   buildings=self.B, lanes=[dict(points=[round(float(v), 2) for p in L for v in p]) for L in self.LANES + self.RAMPS],
                   rails=[dict(points=[round(float(v), 2) for p in L for v in p]) for L in self.RAILS],
                   walls=self.WALLS, palisade=self.palisade, folk=self.FOLK, terrain=self.terrain(),
                   trees=[[round(float(t[0]), 2), round(float(t[1]), 2), t[2]] for t in self.TREES], **self.extra)
        if self.chapel: out["chapel"] = self.extra.get("chapel") or dict(index=self.chapel["index"], general=self.chapel["general"])
        if out["palisade"] is None: del out["palisade"]
        if out["square"] is None: del out["square"]
        if out["market"] is None: del out["market"]
        fn = os.path.join(HERE, self.name.lower() + ".json")
        json.dump(out, open(fn, "w"), indent=1, ensure_ascii=False)
        print(f"{self.name}: {len(self.B)} buildings, {len(self.LANES)} lanes, {len(self.RAILS)} rails, {len(self.WALLS)} walls, {len(self.FOLK)} folk, {len(self.TREES)} trees")
