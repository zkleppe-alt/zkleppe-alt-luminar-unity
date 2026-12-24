"""Thornwood's root-crypts (the woodsmen's ossuary) for Unity, from the browser's own plan (engine/catacomb.js, LV[3]: the
Root-crypts of the Woodsmen and Deborah's Tomb, exported to rootcrypts_browser.json).

The browser draws its dungeons from a tile grid: '#' rock, '.' floor, letters for what stands there, tiers of raised floor,
stepped ramps between them, a ceiling height per region. This turns the same grid into boxes in metres (1 tile = 1.5 m, heights
x1.5): floor slabs, walls up to the highest ceiling they face, ceilings, the stairs of every ramp, a pit under the root-chasm,
and a list of the things that stand in it (chests, tablets, doors, roots, demons, ladders, the heart, the tomb) for the Unity
builder (LuminarSceneBuilder.RootCrypts.cs) to make. Run it after changing the plan:
    python3 rootcrypts.py   ->   Assets/Luminar/Editor/Plans/rootcrypts.json
"""
import json, math, os
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
LV = json.load(open(os.path.join(HERE, "rootcrypts_browser.json")))
CH = json.load(open(os.path.join(HERE, "chapel3_browser.json")))
T, HS, CW = 1.5, 1.5, 3.8          # metres a tile, metres a browser height unit, the browser's default wall height
BASE, PIT = -2.5, -1.5              # the bottom of every slab; the floor of the root-chasm's pit
LEVELS = [dict(ox=-36.0, oy=0.0, zy=63.5), dict(ox=-22.0 + 100.0, oy=-14.0, zy=63.5 - 40.0)]   # the tomb is its own place, east and deeper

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
    openc = lambda x, y: at(x, y) != "#"
    def floor_m(x, y): return L["oy"] + (PIT if at(x, y) == "X" else h_at(x, y) * HS)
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
    seen = set()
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
            if c in "LG12345679rW" and (x, y) not in seen:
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
            if c == "C":
                px, pz, yw = against(x, y, 0.6); q = chests.get(k, {})
                s = "key" if q.get("key") else "map" if q.get("map") else "compass" if q.get("compass") else "bosskey" if q.get("bosskey") else "gold"
                pot = (q.get("pot") or [None, 0])[1]
                thing("chest", px, fy, pz, yw, id=f"{li}-{k}", s=s, n=int(q.get("gold", 0)), m=int(pot or 0), lvl=li)
            elif c == "t" and k in tabl:
                px, pz, yw = against(x, y); thing("tablet", px, fy, pz, yw, title=tabl[k][0], lines=tabl[k][1:], lvl=li)
            elif c == "k":
                px, pz, yw = against(x, y, 0.7); b = CH["books"][books.get(k, 0)]
                thing("book", px, fy, pz, yw, title=b["title"], lines=b["lines"][1:], lvl=li)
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
            elif c == "q":
                dx, dy = next(((dx, dy) for dx, dy in ((0, -1), (1, 0), (-1, 0), (0, 1)) if floor_m(x + dx, y + dy) > fy + 1), (0, -1))
                thing("pulley", CX(x) + dx * (T / 2 - 0.1), fy, CZ(y) - dy * (T / 2 - 0.1), yaw_to(dx, dy), h=round(floor_m(x + dx, y + dy) - fy, 2), lvl=li)
            elif c == "j": thing("heart", CX(x), fy, CZ(y), 0, lvl=li)
            elif c == "F": thing("firebowl", CX(x), fy, CZ(y), 0, lvl=li)
            elif c == "l": thing("lamp", CX(x), fy, CZ(y), 0, lvl=li)
            elif c == "A": thing("tomb", CX(x), fy, CZ(y), 0, lvl=li)
            elif c in "SNvu":
                dx, dy = next(((dx, dy) for dx, dy in ((0, -1), (0, 1), (1, 0), (-1, 0)) if openc(x + dx, y + dy) and at(x + dx, y + dy) not in "SNvu"), (0, -1))
                thing({"S": "exit", "N": "nave", "v": "down", "u": "up"}[c], CX(x), fy, CZ(y), yaw_to(dx, dy), lvl=li,
                      arrive=[round(CX(x + dx), 3), round(floor_m(x + dx, y + dy), 3), round(CZ(y + dy), 3)])
    # a ladder up out of the root-chasm's pit, on its south side, in the middle
    pit = [(x, y) for y in range(H) for x in range(W) if at(x, y) == "X" and openc(x, y + 1) and at(x, y + 1) != "X"]
    if pit:
        x, y = sorted(pit)[len(pit) // 2]
        thing("ladder", CX(x), floor_m(x, y), CZ(y) - (T / 2 - 0.05), 180.0, h=round(floor_m(x, y + 1) - floor_m(x, y) + 0.25, 2), lvl=li)
    # the water, the dark
    for wq in D.get("water", []):
        r = wq["r"]; thing("water", X0(r[0]), L["oy"] + wq["hi"] * HS, Z0(r[3]), 0, x1=round(X0(r[2]) + T, 3), z1=round(Z0(r[1]) + T, 3), low=round(L["oy"] - 0.3, 3), lvl=li)
    if D.get("dark"):
        r = D["dark"]; thing("dark", X0(r[0]), L["oy"] - 3.0, Z0(r[3]), 0, x1=round(X0(r[2]) + T, 3), y1=round(L["oy"] + 12.0, 3), z1=round(Z0(r[1]) + T, 3), lvl=li)
    if li == 0:   # where the browser's spawn and links put you; the plan's own names for the map
        NAMED = [("The Root-stair", [32, 55, 40, 63]), ("The Woodsmen's Hall", [20, 24, 52, 48]), ("The Alcove", [17, 38, 19, 40]),
                 ("The Cistern", [3, 28, 16, 36]), ("By the Cistern", [3, 23, 19, 27]), ("The Root-chasm", [3, 20, 16, 22]),
                 ("Over the Chasm", [3, 11, 16, 19]), ("The Walled Tomb", [6, 7, 10, 10]), ("The Vault", [40, 14, 46, 22]),
                 ("The Brothers' Rest", [26, 14, 35, 22]), ("The Ivy-wall", [49, 26, 52, 36]), ("The Woodsmen's Loft", [53, 25, 62, 31]),
                 ("The Root-cellar", [54, 40, 62, 48]), ("The Cellar Ledge", [56, 35, 62, 39]), ("The Stair Down", [23, 49, 26, 65]),
                 ("The Grate Stair", [59, 49, 62, 65]), ("The Dark Galleries", [2, 66, 57, 81]), ("The Heart of the Roots", [35, 69, 43, 77]),
                 ("The Warden's Hall", [58, 66, 76, 81])]
    else:
        NAMED = [("Deborah's Tomb", [12, 2, 41, 30])]
    for nm, r in NAMED:
        cells = [(x, y) for y in range(r[1], r[3] + 1) for x in range(r[0], r[2] + 1) if openc(x, y)]
        fl = sorted(floor_m(x, y) for x, y in cells)[len(cells) // 2] if cells else L["oy"]
        rooms.append(dict(name=nm, x0=round(X0(r[0]), 2), z0=round(Z0(r[3]), 2), x1=round(X0(r[2]) + T, 2), z1=round(Z0(r[1]) + T, 2), y=round(fl, 2), lvl=li))
    if li == 0:
        hr = [20, 24, 52, 48]; thing("hallclear", X0(hr[0]), 0, Z0(hr[3]), 0, x1=round(X0(hr[2]) + T, 3), z1=round(Z0(hr[1]) + T, 3), lvl=0)
        wr = [58, 66, 74, 81]; thing("arena", X0(wr[0]), 0, Z0(wr[3]), 0, x1=round(X0(wr[2]) + T, 3), z1=round(Z0(wr[1]) + T, 3), lvl=0)
        # the warden's hall's ways in from the galleries (the arena's gates): openings in the column at its west edge
        gx = wr[0] - 1; run = []
        for y in range(wr[1], wr[3] + 2):
            if openc(gx, y) and openc(gx + 1, y) and y <= wr[3]: run.append(y); continue
            if run:
                thing("arenagate", X0(gx + 1), floor_m(gx, run[0]), (Z0(max(run)) + Z0(min(run)) + T) / 2, 0, w=round(len(run) * T, 2), h=4.0, ax=False, lvl=0)
                run = []
        for x in range(wr[0], wr[2] + 1):   # and from the grate stair, on its north side
            if openc(x, wr[1] - 1) and openc(x, wr[1]): thing("arenagate", CX(x), floor_m(x, wr[1]), Z0(wr[1]) + T, 0, w=T, h=4.0, ax=True, lvl=0)

out = dict(boxes=boxes, things=things, rooms=rooms)
dst = os.path.join(ROOT, "Assets", "Luminar", "Editor", "Plans"); os.makedirs(dst, exist_ok=True)
json.dump(out, open(os.path.join(dst, "rootcrypts.json"), "w"), ensure_ascii=False, separators=(",", ":"))
from collections import Counter
print(len(boxes), "boxes", dict(Counter(b["k"] for b in boxes)), "|", dict(Counter(t["t"] for t in things)))
