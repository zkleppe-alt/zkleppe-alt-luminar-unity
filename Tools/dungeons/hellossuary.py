"""Hellgate's ossuary (chapter 10's dungeon, under the First Circle) for Unity: the plan redrawn by hellossuary_plan.py, the
tomb the browser's own (engine/catacomb.js LV[9]: Michael's Tomb, in hellgate_browser.json); the books from story.json.
The same converter as royalcrypt.py (which see); the cistern's water may give its own low level ("lo").
New here: the storm-columns ('f': their bolt cells worked out here, as the browser does: straight on until a wall, a pier, a
tomb or a shut door), the copper rods ('z'), the stone plate ('P') and the block to set on it ('B').

The same grid-to-boxes conversion as frostcrypts.py (1 tile = 1.5 m, heights x1.5), plus what is new here: the floors that
breathe fire ('h', a row at a time, each row its own phase), the drifts of ash ('a', blown away by Gideon's horn), the
brothers' wind-vanes ('y', turned by it), the coopers' barrels, and the fall in the floor ('X', a pit, crossed by the
crook rings with the staff).
    python3 ashcellars.py   ->   Assets/Luminar/Editor/Plans/ashcellars.json
"""
import json, math, os
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
LV = json.load(open(os.path.join(HERE, "hellgate_browser.json")))
LV[0] = json.load(open(os.path.join(HERE, "hellossuary_plan.json")))   # the redrawn cellars (ashcellars_plan.py); the tomb stays the browser's
_story = json.load(open(os.path.join(ROOT, "Assets", "Luminar", "Resources", "Story", "story.json"), encoding="utf-8"))
CH = dict(books=_story["chapels"][9]["books"])
T, HS, CW = 1.5, 1.5, 3.8          # metres a tile, metres a browser height unit, the browser's default wall height
BASE, PIT = -4.0, -3.0              # the bottom of every slab; the floor of the pit under the fall in the floor
LEVELS = [dict(ox=-9.0, oy=0.0, zy=5.0), dict(ox=110.0, oy=-16.0, zy=5.0 - 85.0)]   # the cellar door's foot near the origin; the tomb its own place, east and deeper
beam = None

boxes, things, rooms = [], [], []
def box(kind, x0, y0, z0, x1, y1, z1): boxes.append(dict(k=kind, a=[round(min(x0, x1), 3), round(min(y0, y1), 3), round(min(z0, z1), 3), round(max(x0, x1), 3), round(max(y0, y1), 3), round(max(z0, z1), 3)]))
def thing(t, x, y, z, yaw=0.0, **kw): d = dict(t=t, x=round(x, 3), y=round(y, 3), z=round(z, 3), yaw=round(yaw % 360, 1)); d.update(kw); things.append(d); return d

for li, D in enumerate(LV):
    L = LEVELS[li]; rows = D["rows"]; H = len(rows); W = max(len(r) for r in rows)
    at = lambda x, y: rows[y][x] if 0 <= y < H and 0 <= x < len(rows[y]) else "#"
    X0 = lambda x: (x + L["ox"] - 0.5) * T                 # a cell's west edge (x grows east)
    Z0 = lambda y: (L["zy"] - y - 0.5) * T                 # a cell's south edge (rows grow south)
    CX = lambda x: X0(x) + T / 2; CZ = lambda y: Z0(y) + T / 2
    inR = lambda r, x, y: r[0] <= x <= r[2] and r[1] <= y <= r[3]
    ramps = [dict(q, ramp=True) for q in D.get("ramps", [])]; tiers = ramps + D.get("raised", [])
    def tier(x, y): return next((q for q in tiers if inR(q["r"], x, y)), None)
    def h_at(x, y):
        q = tier(x, y)
        if not q or at(x, y) == "#": return 0.0
        if not q.get("ramp"): return q["h"]
        ax = q["axis"] == "x"; n = (q["r"][2] - q["r"][0] + 1) if ax else (q["r"][3] - q["r"][1] + 1); i = (x - q["r"][0]) if ax else (y - q["r"][1])
        return q["h0"] + (q["h1"] - q["h0"]) * ((i + 0.5) / n)
    DM = D.get("dome")
    def in_dome(x, y): return DM and math.hypot(x - DM["c"][0], y - DM["c"][1]) <= DM["r"] + 0.6
    def ceil_at(x, y):   # metres, the underside of the ceiling over an open cell
        if in_dome(x, y):
            d = math.hypot(x - DM["c"][0], y - DM["c"][1]) / (DM["r"] + 0.6)
            hc = DM["h"] + DM["r"] * 0.55 * max(0.0, 1 - d * d)
        else:
            q = next((q for q in D.get("tall", []) if inR(q["r"], x, y)), None); hc = q["h"] if q else CW
        return L["oy"] + max(hc * HS, (h_at(x, y) + 3.2) * HS)
    openc = lambda x, y: at(x, y) not in "#x"
    def floor_m(x, y): return L["oy"] + (PIT if at(x, y) == "X" else 0.0 if at(x, y) == "%" else h_at(x, y) * HS)
    # ---- floors: rectangles of one height (ramps apart: their stairs below) ----
    key = {}
    for y in range(H):
        for x in range(W):
            if not openc(x, y): continue
            q = tier(x, y)
            if q and q.get("ramp"): continue
            key[(x, y)] = round(floor_m(x, y), 3)
    def rects(cells):   # greedy: runs along x, stacked down y while identical
        done, out = set(), []
        for (x, y) in sorted(cells, key=lambda c: (c[1], c[0])):
            if (x, y) in done: continue
            v = cells[(x, y)]; x1 = x
            while (x1 + 1, y) in cells and (x1 + 1, y) not in done and cells[(x1 + 1, y)] == v: x1 += 1
            y1 = y
            while all((xx, y1 + 1) in cells and (xx, y1 + 1) not in done and cells[(xx, y1 + 1)] == v for xx in range(x, x1 + 1)): y1 += 1
            for yy in range(y, y1 + 1):
                for xx in range(x, x1 + 1): done.add((xx, yy))
            out.append((x, y, x1, y1, v))
        return out
    for (x, y, x1, y1, v) in rects(key): box("floor", X0(x), L["oy"] + BASE + (PIT - 1.0 if v < L["oy"] - 0.5 else 0), Z0(y1), X0(x1) + T, v, Z0(y) + T)
    # ---- ramps: a stair of 0.22 m risers, from the low end's floor to the high end's ----
    for q in ramps:
        r = q["r"]; ax = q["axis"] == "x"; lo, hi = L["oy"] + q["h0"] * HS, L["oy"] + q["h1"] * HS
        n = max(1, int(math.ceil(abs(hi - lo) / 0.22)))
        a0, a1 = (X0(r[0]), X0(r[2]) + T) if ax else (Z0(r[1]) + T, Z0(r[3]))   # along the axis, from the h0 end to the h1 end
        for k in range(n):
            u0, u1 = a0 + (a1 - a0) * k / n, a0 + (a1 - a0) * (k + 1) / n
            top = lo + (hi - lo) * (k + 1) / n if hi > lo else lo + (hi - lo) * k / n
            if ax: box("step", u0, L["oy"] + BASE, Z0(r[3]), u1, top, Z0(r[1]) + T)
            else: box("step", X0(r[0]), L["oy"] + BASE, u0, X0(r[2]) + T, top, u1)
    # ---- ceilings over every open cell, and the walls round them, up to the highest ceiling they face ----
    cl = {(x, y): round(ceil_at(x, y), 2) for y in range(H) for x in range(W) if openc(x, y)}
    # each cell's ceiling runs up to the highest ceiling round it, so a step between two ceilings is closed
    ctop = {c: max([cl[(c[0] + dx, c[1] + dy)] for dx in (-1, 0, 1) for dy in (-1, 0, 1) if (c[0] + dx, c[1] + dy) in cl]) + 0.6 for c in cl}
    ck = {c: (cl[c], round(ctop[c], 2)) for c in cl}
    for (x, y, x1, y1, v) in rects(ck): box("roof", X0(x), v[0], Z0(y1), X0(x1) + T, v[1], Z0(y) + T)
    wl = {}
    for y in range(H):
        for x in range(W):
            if openc(x, y): continue
            nb = [cl[(x + dx, y + dy)] for dx in (-1, 0, 1) for dy in (-1, 0, 1) if (x + dx, y + dy) in cl]
            if nb: wl[(x, y)] = round(max(nb) + 0.6, 2)
    for (x, y, x1, y1, v) in rects(wl): box("wall", X0(x), L["oy"] + BASE + PIT - 1.0, Z0(y1), X0(x1) + T, v, Z0(y) + T)
    # ---- the things in it ----
    def wall_side(x, y):   # the first rock neighbour (dx, dy), for things set against a wall
        for dx, dy in ((0, -1), (1, 0), (-1, 0), (0, 1)):
            if not openc(x + dx, y + dy): return dx, dy
        return 0, -1
    def yaw_to(dx, dy): return math.degrees(math.atan2(dx, -dy)) % 360     # grid (dx east, dy south) -> yaw (north is +z)
    def against(x, y, inset=0.45):
        dx, dy = wall_side(x, y); px, pz = CX(x) + dx * (T / 2 - inset), CZ(y) - dy * (T / 2 - inset)
        return px, pz, yaw_to(-dx, -dy)
    tabl, books, chests = D.get("tablets", {}), D.get("books", {}), D.get("chests", {})
    rings = D.get("rings", {}); roots = D.get("roots", {}); links = D.get("links", {})
    seen = set(); ice = {}; embers = {}
    def comp(x, y):   # the run of the same letter (a door two tiles wide, a tangle of roots)
        c = at(x, y); stack, out = [(x, y)], []
        while stack:
            p = stack.pop()
            if p in seen or at(*p) != c: continue
            seen.add(p); out.append(p)
            stack += [(p[0] + 1, p[1]), (p[0] - 1, p[1]), (p[0], p[1] + 1), (p[0], p[1] - 1)]
        return out
    for y in range(H):
        for x in range(W):
            c = at(x, y); k = f"{x},{y}"; fy = floor_m(x, y)
            if c in "LG123456789rW" and (x, y) not in seen:
                cells = comp(x, y); xs = [p[0] for p in cells]; ys = [p[1] for p in cells]
                across_x = (max(xs) - min(xs)) >= (max(ys) - min(ys))
                if len(cells) == 1: across_x = not openc(x - 1, y) and not openc(x + 1, y)
                cx = (X0(min(xs)) + X0(max(xs)) + T) / 2; cz = (Z0(max(ys)) + Z0(min(ys)) + T) / 2
                w = (max(xs) - min(xs) + 1) * T if across_x else (max(ys) - min(ys) + 1) * T
                ceil = min(cl[p] for p in cells)
                kind = {"L": "door", "G": "greatdoor", "r": "root", "W": "cracked"}.get(c, "gate")
                rk = min(cells, key=lambda p: (p[1], p[0])); rkey = f"{rk[0]},{rk[1]}"
                thing(kind, cx, fy, cz, 0, id=(c if kind == "gate" else rkey), w=round(w, 2), h=round(ceil - fy, 2), ax=across_x, lvl=li,
                      s=("wither" if roots.get(rkey, {}).get("wither") else ""))
                continue
            if c in "CQ":
                px, pz, yw = against(x, y, 0.6); q = chests.get(k, {})
                s = "key" if q.get("key") else "map" if q.get("map") else "compass" if q.get("compass") else "bosskey" if q.get("bosskey") else "gold"
                pot = (q.get("pot") or [None, 0])[1]
                thing("chest", px, fy, pz, yw, id=f"{li}-{k}", s=s, n=int(q.get("gold", 0)), m=int(pot or 0), lvl=li)
            elif c == "t" and k in tabl:
                px, pz, yw = against(x, y); thing("tablet", px, fy, pz, yw, title=tabl[k][0], lines=tabl[k][1:], lvl=li)
            elif c == "k":
                px, pz, yw = against(x, y, 0.7); b = CH["books"][books.get(k, 0)]
                thing("book", px, fy, pz, yw, title=b["title"], lines=b["lines"][1:], lvl=li)
            elif c == "C" or c == "Q": pass
            elif c == "!": thing("shaft", CX(x), fy, CZ(y), 0, h=round(cl[(x, y)] - fy, 2), lvl=li)
            elif c == ":": thing("sand", CX(x), fy, CZ(y), (x * 47 + y * 29) % 360, lvl=li)
            elif c == "J": thing("jars", CX(x), fy, CZ(y), (x * 31 + y * 17) % 360, lvl=li)
            elif c in "Me":
                q = (D.get("brackets", {}) if c == "e" else D.get("mirrors", {})).get(k, 0)
                thing("mirror", CX(x), fy, CZ(y), 0, gx=x, gy=y, n=int(q), s=("empty" if c == "e" else ""), lvl=li)
            elif c == "U": thing("sun", CX(x), fy, CZ(y), 0, gx=x, gy=y, s=D["suns"][k], h=round(cl[(x, y)] - fy, 2), lvl=li)
            elif c == "o": thing("disc", CX(x), fy, CZ(y), 0, gx=x, gy=y, lvl=li)
            elif c == "i": thing("idol", CX(x), fy, CZ(y), 270 + (11 if (x + y) % 2 else -11), gx=x, gy=y, lvl=li)
            elif c == "%": thing("crumble", CX(x), L["oy"] + h_at(x, y) * HS, CZ(y), 0, gx=x, gy=y, lvl=li)
            elif c == "T": thing("sarcophagus", CX(x), fy, CZ(y), 0, lvl=li)
            elif c == "O": thing("pillar", CX(x), fy, CZ(y), 0, h=round(cl[(x, y)] - fy, 2), lvl=li)
            elif c in "H|":
                best = max(((dx, dy) for dx, dy in ((0, -1), (1, 0), (-1, 0), (0, 1)) if openc(x + dx, y + dy)), key=lambda d: floor_m(x + d[0], y + d[1]))
                dh = floor_m(x + best[0], y + best[1]) - fy
                thing("ivy" if c == "|" else "ladder", CX(x) + best[0] * (T / 2 - 0.05), fy, CZ(y) - best[1] * (T / 2 - 0.05), yaw_to(*best), h=round(dh + 0.25, 2), lvl=li)
            elif c == "R":
                land = rings.get(k, {}).get("land", [x, y]); dx, dy = land[0] - x, land[1] - y
                thing("ring", CX(x), fy, CZ(y), yaw_to(-dx, -dy) if (dx or dy) else 0, lvl=li)
            elif c == "I": thing("bell", CX(x), fy, CZ(y), 0, lvl=li)
            elif c == "g": thing("fungus", CX(x), fy, CZ(y), (x * 37 + y * 11) % 360, n=(x + y) % 2, lvl=li)
            elif c in "pcbs": thing("demon", CX(x), fy, CZ(y), 0, s=c, lvl=li)
            elif c == "m": thing("warden", CX(x), fy, CZ(y), 270, lvl=li)
            elif c == "Y": px, pz, yw = against(x, y, 0.5); thing("lever", px, fy, pz, yw, lvl=li)
            elif c == "_": ice[(x, y)] = round(fy, 3)
            elif c == "h": embers.setdefault(y, {})[(x, y)] = round(fy, 3)
            elif c == "a": thing("ash", CX(x), fy, CZ(y), 0, gx=x, gy=y, h=round(cl[(x, y)] - fy, 2), ax=not openc(x - 1, y) and not openc(x + 1, y), lvl=li)
            elif c == "f":
                dx, dy = dict(n=(0, -1), e=(1, 0), s=(0, 1), w=(-1, 0))[D["storms"][k]]; xx, yy, n = x, y, 0
                while n < 40:
                    xx += dx; yy += dy
                    if not openc(xx, yy) or at(xx, yy) in "TOCQtkzfLG123456789W": break
                    n += 1
                thing("storm", CX(x), fy, CZ(y), yaw_to(dx, dy), gx=x, gy=y, n=n, h=round(cl[(x, y)] - fy, 2), lvl=li)
            elif c == "z": thing("rod", CX(x), fy, CZ(y), 0, gx=x, gy=y, lvl=li)
            elif c == "P": thing("plate", CX(x), fy, CZ(y), 0, gx=x, gy=y, lvl=li)
            elif c == "B": thing("block", CX(x), fy, CZ(y), 0, gx=x, gy=y, lvl=li)
            elif c == "y": thing("vane", CX(x), fy, CZ(y), 0, gx=x, gy=y, h=round(cl[(x, y)] - fy, 2), lvl=li)
            elif c == "q":
                dx, dy = next(((dx, dy) for dx, dy in ((0, -1), (1, 0), (-1, 0), (0, 1)) if floor_m(x + dx, y + dy) > fy + 1), (0, -1))
                thing("ropering", CX(x) + dx * (T / 2 - 0.1), fy, CZ(y) - dy * (T / 2 - 0.1), yaw_to(dx, dy), h=round(floor_m(x + dx, y + dy) - fy, 2), lvl=li)
            elif c == "j": thing("heart", CX(x), fy, CZ(y), 0, lvl=li)
            elif c == "F": thing("firebowl", CX(x), fy, CZ(y), 0, lvl=li)
            elif c == "l": thing("lamp", CX(x), fy, CZ(y), 0, lvl=li)
            elif c == "A": thing("tomb", CX(x), fy, CZ(y), 0, lvl=li)
            elif c in "SNvu":
                if c == "S": thing("welltop", CX(x), fy, CZ(y), 0, h=round(cl[(x, y)] - fy, 2), lvl=li)
                dx, dy = next(((dx, dy) for dx, dy in ((0, -1), (0, 1), (1, 0), (-1, 0)) if openc(x + dx, y + dy) and at(x + dx, y + dy) not in "SNvu"), (0, -1))
                thing({"S": "exit", "N": "nave", "v": "down", "u": "up"}[c], CX(x), fy, CZ(y), yaw_to(dx, dy), lvl=li,
                      arrive=[round(CX(x + dx), 3), round(floor_m(x + dx, y + dy), 3), round(CZ(y + dy), 3)])
    for x, y in D.get("crystals", []):
        px, pz, yw = against(x, y, 0.3); thing("crystal", px, floor_m(x, y), pz, yw, n=(x * 7 + y) % 9, lvl=li)
    for (x, y, x1, y1, v) in rects(ice): thing("ice", X0(x), v, Z0(y1), 0, x1=round(X0(x1) + T, 3), z1=round(Z0(y) + T, 3), lvl=li)
    EM = D.get("embers", {})
    for yy, cells in embers.items():
        for (x, y, x1, y1, v) in rects(cells): thing("ember", X0(x), v, Z0(y1), 0, x1=round(X0(x1) + T, 3), z1=round(Z0(y) + T, 3), n=0, ph=float(EM.get(str(yy), 0.0)), lvl=li)
    for bx, by in D.get("barrels", []): thing("barrels", CX(bx), floor_m(bx, by), CZ(by), (bx * 31 + by * 17) % 360, n=(bx + by) % 3, lvl=li)
    # a ladder up out of the pit under the fall in the floor, on its north side (the side you came from), in the middle
    pit = [(x, y) for y in range(H) for x in range(W) if at(x, y) == "X" and openc(x, y - 1) and at(x, y - 1) != "X"]
    if pit:
        x, y = sorted(pit)[len(pit) // 2]
        thing("ladder", CX(x), floor_m(x, y), CZ(y) + (T / 2 - 0.05), 0.0, h=round(floor_m(x, y - 1) - floor_m(x, y) + 0.25, 2), lvl=li)
    if any(at(x, y) == "X" for y in range(H) for x in range(W)):
        xs = [x for y in range(H) for x in range(W) if at(x, y) == "X"]; ys = [y for y in range(H) for x in range(W) if at(x, y) == "X"]
        thing("pit", X0(min(xs)), L["oy"] + PIT, Z0(max(ys)), 0, x1=round(X0(max(xs)) + T, 3), z1=round(Z0(min(ys)) + T, 3), lvl=li)
    # the water, the dark
    for wq in D.get("water", []):
        r = wq["r"]; thing("water", X0(r[0]), L["oy"] + wq["hi"] * HS, Z0(r[3]), 0, x1=round(X0(r[2]) + T, 3), z1=round(Z0(r[1]) + T, 3), low=round(L["oy"] + wq["lo"] * HS if "lo" in wq else L["oy"] - 0.3, 3), lvl=li)
    if D.get("dark"):
        r = D["dark"]; thing("dark", X0(r[0]), L["oy"] - 3.0, Z0(r[3]), 0, x1=round(X0(r[2]) + T, 3), y1=round(L["oy"] + 12.0, 3), z1=round(Z0(r[1]) + T, 3), lvl=li)
    if li == 0:
        for kind in ("caves", "carved"):
            for r in D.get(kind, []): thing("zone", X0(r[0]), L["oy"] - 4.0, Z0(r[3]), 0, x1=round(X0(r[2]) + T, 3), z1=round(Z0(r[1]) + T, 3), s=kind[:-1] if kind == "caves" else "carved", lvl=0)
        NAMED = [tuple(n) for n in D["named"]]
        for nm, r in D["clear"].items():
            thing("clearrect", X0(r[0]), L["oy"] + r[4] * HS, Z0(r[3]), 0, id=nm, x1=round(X0(r[2]) + T, 3), z1=round(Z0(r[1]) + T, 3), lvl=0)
        # burial niches: every face of rock ('x' piers anywhere; the walls inside the loculi rooms) that looks onto open floor
        LR = D.get("loculi", []); done_f = set()
        for y in range(H):
            for x in range(W):
                if openc(x, y): continue
                for dx, dy in ((0, -1), (1, 0), (-1, 0), (0, 1)):
                    ox_, oy_ = x + dx, y + dy
                    if not openc(ox_, oy_) or at(ox_, oy_) in "LG12345679SNvuH": continue
                    if not (at(x, y) == "x" or any(inR(r, ox_, oy_) for r in LR)): continue
                    if (x, y, dx, dy) in done_f: continue
                    done_f.add((x, y, dx, dy)); f0 = floor_m(ox_, oy_)
                    thing("loculi", CX(x) + dx * T / 2, f0, CZ(y) - dy * T / 2, yaw_to(dx, dy), h=round(cl[(ox_, oy_)] - f0, 2), n=(x * 7 + y * 3) % 5, lvl=li)
        beam = dict(rows=["".join("#" if at(x, y) == "#" else "." for x in range(W)) for y in range(H)],
                    ox=L["ox"], zy=L["zy"], oy=L["oy"])
    else:
        NAMED = [("Michael's Tomb", [12, 2, 41, 30])]
    for nm, r in NAMED:
        cells = [(x, y) for y in range(r[1], r[3] + 1) for x in range(r[0], r[2] + 1) if openc(x, y)]
        fl = sorted(floor_m(x, y) for x, y in cells)[len(cells) // 2] if cells else L["oy"]
        rooms.append(dict(name=nm, x0=round(X0(r[0]), 2), z0=round(Z0(r[3]), 2), x1=round(X0(r[2]) + T, 2), z1=round(Z0(r[1]) + T, 2), y=round(fl, 2), lvl=li))

out = dict(boxes=boxes, things=things, rooms=rooms, beam=beam)
dst = os.path.join(ROOT, "Assets", "Luminar", "Editor", "Plans"); os.makedirs(dst, exist_ok=True)
json.dump(out, open(os.path.join(dst, "hellossuary.json"), "w"), ensure_ascii=False, separators=(",", ":"))
from collections import Counter
print(len(boxes), "boxes", dict(Counter(b["k"] for b in boxes)), "|", dict(Counter(t["t"] for t in things)))
