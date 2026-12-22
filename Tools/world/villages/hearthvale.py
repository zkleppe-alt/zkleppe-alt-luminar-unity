"""Hearthvale for the new world: the browser village (V374 hillside revamp) re-laid in its new plot.

Writes hearthvale.json next to this file. Positions are metres from the village centre (x east, z north);
yaw is the way the front door faces, in degrees clockwise from north. The generator paints the lanes and the
Unity menu 6 builder reads the rest. Folk and their lines come from the browser's hearthvale.js.
Run it again after changing anything here, then run build_world.py.
"""
import json, math, os
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
WORLD = os.path.join(HERE, "..", "..", "..", "Assets", "Luminar", "World", "world.json")
meta = json.load(open(WORLD))
V = [v for v in meta["villages"] if v["name"] == "Hearthvale"][0]
CX, CZ = V["x"], V["z"]
riv = np.array([r for r in meta["rivers"] if r["name"] == "Hearth River"][0]["points"]).reshape(-1, 4)
RIV = np.c_[riv[:, 0] - CX, riv[:, 2] - CZ]
HALF = float(riv[0, 3])

def river_d(x, z):
    """signed distance to the river's centre line: + on the north-east bank"""
    best = (1e9, 0)
    for a, b in zip(RIV[:-1], RIV[1:]):
        ab = b - a; t = np.clip(np.dot([x, z] - a, ab) / ab.dot(ab), 0, 1)
        q = a + ab * t; dist = math.hypot(x - q[0], z - q[1])
        if dist < best[0]:
            side = np.sign(ab[0] * (z - a[1]) - ab[1] * (x - a[0]))   # left of the downstream direction
            best = (dist, side)
    return best[0] * best[1]

# the river frame: s metres downstream from the point nearest the centre, d metres toward the north-east bank
_k = int(np.argmin([np.linalg.norm((a_ + b_) / 2) for a_, b_ in zip(RIV[:-1], RIV[1:])]))
A, B = RIV[_k], RIV[_k + 1]   # the stretch of river nearest the centre
U = (B - A) / np.linalg.norm(B - A)          # downstream (south-east)
N = np.array([U[1], -U[0]])                  # north-east
if N[0] + N[1] < 0: N = -N
O = A + U * np.dot(-A, U)                    # the river point nearest the centre
def on_river(s, d): p = O + U * s + N * d; return round(float(p[0]), 2), round(float(p[1]), 2)
RIVER_YAW = math.degrees(math.atan2(U[0], U[1]))   # facing downstream

def face(x, z, tx, tz): return round(math.degrees(math.atan2(tx - x, tz - z)) % 360, 1)

# The town square: the heart of the village, where the river crossing, the chapel and the gate road meet.
# Fairs, market day and feast days happen here: stalls round the edge, a stage, the well in the middle.
SQUARE = dict(x=-17.0, z=-12.0, w=28.0, d=22.0, yaw=0.0)
GREEN = (SQUARE["x"], SQUARE["z"])
B = []   # buildings
def add(kind, name, x, z, yaw, w, d, **kw): B.append(dict(kind=kind, name=name, x=round(x, 2), z=round(z, 2), yaw=round(yaw, 1), w=w, d=d, **kw))

# --- the green, the chapel and the valley cottages (south-west bank) ---
add("chapel", "Hearthvale Chapel", -39, -12, face(-39, -12, *GREEN), 8.0, 14.0)   # its door opens onto the square
add("well", "The Well", GREEN[0], GREEN[1], 0, 2.4, 2.4)                            # the square's centre
for i, (sx_, sz_) in enumerate([(-11, 8.5), (-5, 8.5), (1, 8.5), (-11, -8.5), (-5, -8.5), (5, -8.5)]):   # market stalls on the long sides
    x_, z_ = GREEN[0] + sx_, GREEN[1] + sz_
    add("stall", f"Market Stall {i + 1}", x_, z_, face(x_, z_, x_, GREEN[1]), 3.4, 2.2)
add("stage", "The Stage", GREEN[0] + 11.5, GREEN[1] - 2, 270, 6.0, 4.0)               # feast days, preaching, music; faces the square
add("tree", "The Square Oak", GREEN[0] - 8, GREEN[1] + 1, 0, 1.0, 1.0)
add("board", "The Notice Board", GREEN[0] + 9.5, GREEN[1] + 8.5, 225, 1.8, 0.3)
cottages = [
    ("Martha's Bakehouse", -4, -32, 7.5, 6.0),
    ("The Weaver's House", -42, -36, 6.0, 4.6),
    ("The Carpenter's House", -16, -38, 6.0, 6.0),
    ("The Farmer's Cottage", -54, -6, 6.0, 6.0),
    ("Widow Ruth's Cottage", -44, 12, 6.0, 4.6),
    ("Amos the Shepherd's Cottage", -42, 30, 6.0, 7.0),
    ("The Beekeeper's Cottage", -24, 14, 6.0, 5.4),
    ("The Down House", -60, 18, 6.6, 7.2),
    ("The Lake House", -54, -22, 6.9, 7.5),
]
for name, x, z, w, d in cottages:
    add("cottage", name, x, z, face(x, z, *GREEN), w, d)

# --- the river: mill, sawmill and two plank bridges ---
mx, mz = on_river(-26, 14.5); add("mill", "The Mill", mx, mz, (RIVER_YAW + 90) % 360, 7.5, 6.0, wheel=on_river(-26, 8.6))
sx, sz = on_river(27, 14.5); add("sawmill", "The Sawmill", sx, sz, (RIVER_YAW + 90) % 360, 9.0, 7.0, wheel=on_river(27, 8.6))
for s_, nm in ((0, "The Village Bridge"), (44, "The Sawmill Bridge")):
    a = on_river(s_, -13.5); b = on_river(s_, 13.5)
    add("bridge", nm, (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, face(*a, *b), 3.0, 27.0)

# --- log houses on the north-east bank (porches; the two-storey ones with balconies and a side stair) ---
logs = [
    ("The Sawyer's House", 50, -8, 1, False, "Martha"),
    ("The Cooper's House", 44, 14, 1, False, "Eli the cooper"),
    ("Hilltop Lodge", 40, 38, 2, True, "Dinah"),
    ("The High House", 30, 54, 2, True, "Mother Ashby"),
    ("The Trapper's House", 52, 24, 1, False, "Leah"),
    ("Hannah's House", 60, 4, 1, False, "Little Tom"),
    ("The Miller's House", -16, 50, 1, False, None),
]
for name, x, z, st, bal, who in logs:
    add("log", name, x, z, face(x, z, *on_river(0, 13.5)), 6.6 if st == 1 else 7.2, 7.2 if st == 1 else 7.8, storeys=st, balcony=bal)
add("barn", "The Barn", -32, -50, face(-32, -50, -20, -40), 9.0, 12.0)
add("pen", "The Goat Pen", -16, -52, face(-16, -52, -20, -40), 10.0, 8.0)

# --- the watch: palisade arc on the south-west bank with the gate on the road, the tower and the watchman's house ---
GATE_ANGLE = math.degrees(math.atan2(-0.82, 0.58))      # the road out to Ironhold, measured from east
add("watchtower", "The Watchtower", 53 * math.cos(math.radians(-66)), 53 * math.sin(math.radians(-66)), face(0, -58, 0, 0), 3.6, 3.6)
add("log", "The Watchman's House", 4, -50, face(4, -50, *GREEN), 7.2, 7.8, storeys=2, balcony=True)
PALISADE = dict(radius=60.0, from_deg=-110.0, to_deg=-45.0, gate_deg=round(GATE_ANGLE, 1), gate_width=5.0)

# --- yards ---
add("garden", "The Farmer's Garden", -54, 6, 0, 8.0, 5.0)
add("garden", "Keturah's Peas", -46, 0, 90, 6.0, 4.0)
add("hives", "The Beehives", -30, 23, 0, 5.0, 3.0)
add("woodpile", "Woodpile", 58, -14, 90, 3.0, 1.2)
add("woodpile", "Woodpile", -4, -46, 0, 3.0, 1.2)
add("washing", "Washing Line", -31, -38, 60, 6.0, 0.2)
add("henhouse", "Hen House", -28, -32, 200, 2.4, 1.8)

# --- lanes (painted as dirt, kept clear of trees) ---
LANES = [
    [(GREEN[0] + 14, GREEN[1] + 4), on_river(0, -14)],                # the square to the village bridge
    [on_river(0, 14), (14, 30), (9, 41)],                             # over the river to the Scholar's Way
    [(GREEN[0] + 8, GREEN[1] - 11), (2, -26), (14, -44), (34.8, -49.2), (52, -74)],   # the square to the gate and the road out
    [on_river(0, 14), (30, 4), on_river(44, 14)],                     # along the north-east bank
    [on_river(44, -14), (26, -38)],                                   # the sawmill bridge to the gate lane
    [(GREEN[0] - 14, GREEN[1] + 6), (-40, 2), (-56, 14)],             # west lane
    [(GREEN[0] - 6, GREEN[1] - 11), (-20, -30), (-30, -42)],           # south lane to the barn
    [(14, 30), (34, 44), (48, 30)],                                   # up to the lodge and the high house
]

# --- folk: porch-sitters and workers (browser hearthvale.js), and who answers each door ---
FOLK = [
    dict(name="Grandmother Lois", look="peasantF", at="The Weaver's House", sit=True, lines=[
        "Sit a while, if your legs are tired. I’ve sat on this porch fifty summers.",
        "I taught my daughter her letters from the Psalms, and she taught hers. “Thy word is a lamp unto my feet.”",
        "The new houses up the hill? Young folk like a view. I like my own front step."]),
    dict(name="Uncle Barnabas", look="peasant", at="The Carpenter's House", sit=True, lines=[
        "Whittling a whistle for the miller’s boy. Hold still and you’ll hear it when it’s done.",
        "Barnabas means “son of encouragement”. I try to live up to it — come by any time you need a kind word.",
        "The sawmill’s brought work to the vale. Good timber off the hill, good planks for the porches."]),
    dict(name="Keturah", look="peasantF", at="The Farmer's Cottage", sit=True, lines=[
        "Shelling peas for supper. The garden’s been good to us this year.",
        "“Consider the lilies of the field, how they grow.” I do, every morning, out here.",
        "If you see Farmer Eli, tell him the peas are ready and so is his pie."]),
    dict(name="Old Jethro", look="elder", at="Martha's Bakehouse", sit=True, lines=[
        "Martha lets me sit on her bench. Best spot in the vale for watching the road.",
        "I’ve seen knights come through before. None so polite as you.",
        "When the bell rings on the Lord’s day, I’m first through the chapel door. Slowest, too."]),
    dict(name="Old Silas", look="elder", at="Hilltop Lodge", sit=True, lines=[
        "Built this lodge with my own hands, log by log, when the hill was all trees.",
        "From my balcony I can see the whole vale. Go on up and look — the stair’s round the side.",
        "“I will lift up mine eyes unto the hills.” I just never had to lift them far."]),
    dict(name="Hannah the goatherd", look="peasantF", at="Hannah's House", sit=True, lines=[
        "My goats are down in the pen by the barn, past the chapel. Mind the billy, he butts.",
        "Goat’s milk, goat’s cheese, and a goat’s opinion about everything.",
        "I named the little white one Abigail. She’s wiser than the rest of them put together."]),
    dict(name="Gideon the sawyer", look="peasant", at="The Sawmill", work=True, lines=[
        "Mind the blade! The stream does the work — the wheel turns, the saw runs, and I feed it oak.",
        "Every porch in this valley is planked from my saw. Good, honest boards.",
        "Gideon in the Book threshed wheat in a winepress, hiding. I saw logs in the open and sing while I do it."]),
    dict(name="Caleb the watchman", look="soldier", at="The Watchtower", work=True, top=True, lines=[
        "All quiet on the road. A merchant’s cart this morning, a shepherd at noon.",
        "My namesake went up into the hills at eighty-five and said “give me this mountain”. I only climb this ladder.",
        "You can see the whole vale from up here."]),
    dict(name="A gate guard", look="soldier", at="gate", work=True, night=True, lines=[
        "The palisade’s new, but the timber’s good — Gideon cut every stake.",
        "We open the gate at dawn and keep a lantern lit all night."]),
    dict(name="Mercy", look="child", at="The Goat Pen", work=True, lines=[
        "I’m helping Hannah with the goats! She lets me feed the little ones.",
        "The barn loft smells like summer. Don’t fall in the hay."]),
    dict(name="Asher the mill-boy", look="child", at="The Mill", work=True, lines=[
        "I grease the gears. Mister Gideon says a squeak is the mill asking for help.",
        "The wheel turns the shaft, the shaft turns the cogs — all from the river! Isn’t it wonderful?"]),
]
DOORS = {   # knock at a door: who answers (the browser's interiors, V379)
    "The Sawyer's House": ("Martha", ["Gideon’s at the saw — you’ll hear him before you see him. Sit, sit. There’s bread.",
                                      "He carves a dove for every child born in the vale. There’s one on the shelf he’s not given away yet."]),
    "The Cooper's House": ("Eli the cooper", ["Staves, hoops and patience — that’s a barrel. Rush any one of the three and it leaks.",
                                              "Every hoop I set, I say a word for the one who’ll fill it. Wine for a wedding, salt pork for the winter, rainwater for a widow."]),
    "Hilltop Lodge": ("Dinah", ["Father Silas built every wall of this lodge himself. He’ll tell you so, more than once.",
                                "Go on up if you like — the view from the balcony is the best in the vale."]),
    "Hannah's House": ("Little Tom", ["Hannah says I’m not to let the kid goats in the house. That one’s not a kid goat, it’s a visitor.",
                                      "There’s cheese in the basket for you! Hannah said if a knight came by."]),
    "The High House": ("Mother Ashby", ["Six of us under this roof and the hens besides. It’s never quiet and I wouldn’t have it any other way.",
                                        "The twins are upstairs, supposed to be napping. They are not napping."]),
    "The Trapper's House": ("Leah", ["Jonas sets his lines in the high wood and walks them every dawn. I mend what he wears out — which is everything."]),
    "The Watchman's House": ("Judith", ["My Caleb keeps the tower, and I keep Caleb fed. Somebody has to watch the watchman.",
                                        "His logbook’s upstairs on the desk. He writes in it every night, even when nothing happens."]),
    "The Down House": ("Phoebe the dairywoman", ["Churning since dawn. Butter won’t come if you hurry it — like most good things."]),
    "The Lake House": ("Master Ferrier", ["Our eldest went to sea, off past Saltmere. His letters come twice a year. My wife reads them till the ink wears off."]),
    "Hearthvale Chapel": ("The chapel", ["The door is barred from inside. Something stirs beneath the floor.",
                                         "(The trial of General Aiden is built in its own scene for now: Luminar menu 3.)"]),
}
for b in B:
    if b["name"] in DOORS:
        who, lines = DOORS[b["name"]]; b["resident"] = who; b["lines"] = lines

# --- checks: everything stays out of the river and inside the plot, nothing overlaps ---
problems = []
def corners(b, pad=0.0):
    yaw = math.radians(b["yaw"]); f = np.array([math.sin(yaw), math.cos(yaw)]); r = np.array([f[1], -f[0]])
    extra_front = 2.6 if b["kind"] == "log" else 1.6 if b["kind"] == "cottage" else 0
    hw, hd = b["w"] / 2 + pad, b["d"] / 2 + pad
    c = np.array([b["x"], b["z"]])
    return [c + r * sx * hw + f * (sz * hd + (extra_front if sz > 0 else 0)) for sx in (-1, 1) for sz in (-1, 1)]
for b in B:
    if b["kind"] in ("bridge", "mill", "sawmill"): continue
    for p in corners(b):
        if abs(river_d(*p)) < HALF + 2.5: problems.append(f"{b['name']} is in the river"); break
    if max(math.hypot(*p) for p in corners(b)) > 68: problems.append(f"{b['name']} reaches past the plot")
solid = [b for b in B if b["kind"] not in ("bridge",)]
for i, a in enumerate(solid):
    for b in solid[i + 1:]:
        if math.hypot(a["x"] - b["x"], a["z"] - b["z"]) < (max(a["w"], a["d"]) + max(b["w"], b["d"])) / 2 + 0.5:
            problems.append(f"{a['name']} overlaps {b['name']}")
for b in B:
    if b["kind"] in ("mill", "sawmill"):
        d0 = river_d(b["x"], b["z"]); print(f"{b['name']}: {d0:.1f} m from the river's middle (bank at {HALF:.1f})")
for b in B:
    if b["kind"] in ("well", "stall", "stage", "tree", "board", "bridge"): continue   # the village bridge lands on the square
    for p in corners(b):
        if abs(p[0] - SQUARE["x"]) < SQUARE["w"] / 2 and abs(p[1] - SQUARE["z"]) < SQUARE["d"] / 2:
            problems.append(f"{b['name']} intrudes on the square"); break
print("problems:", problems or "none")

out = dict(village="Hearthvale", centre=[CX, V["y"], CZ], square=SQUARE, buildings=B, lanes=[dict(points=[round(float(v), 2) for p in L for v in p]) for L in LANES],
           palisade=PALISADE, folk=FOLK)
json.dump(out, open(os.path.join(HERE, "hearthvale.json"), "w"), indent=1, ensure_ascii=False)
print(len(B), "buildings,", len(LANES), "lanes,", len(FOLK), "folk")
