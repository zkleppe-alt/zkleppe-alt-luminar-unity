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

# Scale (Zak, Dec 2026: "the houses seem really small"): the browser footprints in tiles x 1.5 m read small
# beside a 1.8 m knight. Fable-style, buildings are drawn bigger than life: footprints x FOOT, and the whole
# village spread out by SPREAD so the lanes between them stay generous. The kit's storeys are 3.6 m and doors 2.7 m.
FOOT = 1.6
SPREAD = 1.34
def K(x, z): return (x * SPREAD, z * SPREAD)
GROW = {"log", "cottage", "chapel", "mill", "sawmill", "barn", "watchtower", "stall", "stage", "inn"}   # yards stay their size

def face(x, z, tx, tz): return round(math.degrees(math.atan2(tx - x, tz - z)) % 360, 1)

# --- The plan (Zak, Dec 2026: "can we make the town layout more natural?") ---
# Hearthvale grows along its river the way a real village does, not in rings round a green:
#   the quay road comes up the south-west bank from the Ironhold gate (the High Street), to the market square by the bridge;
#   Chapel Lane climbs from the square to the chapel on its rise; Back Lane runs behind the High Street to the farm;
#   beyond the chapel the track climbs the sheep hill to the old shepherds' tomb, the way down into the Ossuary;
#   over the bridge the log houses step up the north-east bank along a winding lane to the lodge at the top.
# Every house faces its lane. The ground rises from the river on both sides; each building stands on its own level pad.
# Positions are written R(s, d): s metres along the river (downstream, south-east), d metres out from its middle line
# (+ north-east bank, - south-west bank).
def R(s, d): return on_river(s, d)
UP_YAW = round(math.degrees(math.atan2(N[0], N[1])) % 360, 1)      # facing the river from the south-west bank (and up the north-east bank)
DOWN_YAW = (UP_YAW + 180) % 360                                      # facing the river from the north-east bank
ALONG = round(RIVER_YAW % 360, 1)                                    # facing downstream
BACK = (ALONG + 180) % 360                                           # facing upstream

# The market square, its long sides along the river, by the bridge (the road comes in along the quay between them).
SQ_C = R(-2, -37)
SQUARE = dict(x=SQ_C[0], z=SQ_C[1], w=34.0, d=27.0, yaw=UP_YAW)
GREEN = (SQUARE["x"], SQUARE["z"])
def SQ(lx, lz):
    """a point on the square: lx along the river (downstream), lz toward the river"""
    return round(GREEN[0] + U[0] * lx + N[0] * lz, 2), round(GREEN[1] + U[1] * lx + N[1] * lz, 2)
B = []   # buildings
# Homes a size bigger again (Zak, Dec 2026: "the interiors in the small houses are really crowded"): the rooms the
# browser furnishes need the floor. Cottages and log houses get HOME_GROW on top of FOOT.
HOME_GROW = 1.3
def add(kind, name, x, z, yaw, w, d, **kw):
    if kind in GROW: w, d = round(w * FOOT, 2), round(d * FOOT, 2)
    if kind in ("cottage", "log"): w, d = round(w * HOME_GROW, 2), round(d * HOME_GROW, 2)
    B.append(dict(kind=kind, name=name, x=round(x, 2), z=round(z, 2), yaw=round(yaw % 360, 1), w=w, d=d, **kw))
def jit(name):   # a few degrees off square, the same every run: nothing in a real village is set out with a rule
    return ((sum(map(ord, name)) * 37) % 11 - 5) * 0.8

# --- the square: the well in the middle, stalls along the long sides, the stage at the downstream end ---
add("well", "The Well", GREEN[0], GREEN[1], 0, 2.4, 2.4)
for i, (sx_, sz_) in enumerate([(-12, 10.5), (-5, 10.5), (2, 10.5), (-12, -10.5), (-5, -10.5), (2, -10.5)]):
    x_, z_ = SQ(sx_, sz_)
    add("stall", f"Market Stall {i + 1}", x_, z_, UP_YAW + (180 if sz_ > 0 else 0), 3.4, 2.2)
add("stage", "The Stage", *SQ(13.5, -2), BACK, 6.0, 4.0)
add("tree", "The Square Oak", *SQ(-9, 1), 0, 1.0, 1.0)
add("board", "The Notice Board", *SQ(12, 10.5), UP_YAW + 225, 1.8, 0.3)

# --- the chapel on its rise at the head of Chapel Lane, its door looking down the lane to the square ---
add("chapel", "Hearthvale Chapel", *R(-2, -80), UP_YAW, 8.0, 14.0)

# --- the cottages: two on Chapel Lane, three on the High Street, two on Back Lane, Amos at the foot of the sheep hill ---
add("cottage", "Widow Ruth's Cottage", *R(-19, -61), ALONG + jit("ruth"), 6.0, 4.6)
add("cottage", "The Beekeeper's Cottage", *R(16, -62), BACK + jit("bees"), 6.0, 5.4)
add("cottage", "Martha's Bakehouse", *R(27, -32), UP_YAW + jit("martha"), 7.5, 6.0)     # on the High Street corner, Jethro's bench on its porch
add("cottage", "The Carpenter's House", *R(44, -33), UP_YAW + jit("carp"), 6.0, 6.0)
add("cottage", "The Weaver's House", *R(35, -66), UP_YAW + jit("weave"), 6.0, 4.6)        # on Back Lane
add("cottage", "The Farmer's Cottage", *R(57, -68), UP_YAW + jit("farm"), 6.0, 6.0)
add("cottage", "Amos the Shepherd's Cottage", *R(19, -99), ALONG + 6, 6.0, 7.0)         # where the hill track leaves the village

# --- the river: mill, sawmill and two plank bridges ---
mx, mz = on_river(-30, 17.5); add("mill", "The Mill", mx, mz, (RIVER_YAW + 90) % 360, 7.5, 6.0, wheel=on_river(-30, 9.0))
sx, sz = on_river(32, 17.5); add("sawmill", "The Sawmill", sx, sz, (RIVER_YAW + 90) % 360, 9.0, 7.0, wheel=on_river(32, 9.0))
for s_, nm in ((0, "The Village Bridge"), (52, "The Sawmill Bridge")):
    a = on_river(s_, -13.5); b = on_river(s_, 13.5)
    add("bridge", nm, (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, face(*a, *b), 3.0, 27.0)

# --- the Hearth & Home Inn (browser V293): on the south-west bank, off the square's north side, its back terrace over the river.
# Front door toward the square; w runs along the river. (x FOOT: about 15 x 11 m, two storeys, the upper one jettied.)
ix, iz = on_river(-30, -19.8)   # the terrace reaches the top of the bank
add("inn", "Hearth & Home Inn", ix, iz, (RIVER_YAW + 90) % 360, 9.4, 6.9, folk=[
    dict(name="Bess the innkeeper", look="peasantF", at="bar", lines=[
        "Rest a while, traveller. There’s a room made up upstairs — the middle one, with the river under the window.",
        "Stew’s on the fire and the bread’s from Martha’s. Sit anywhere the cat isn’t.",
        "“I was a stranger, and ye took me in.” My mother hung that over the door, and I keep to it."],
        after=["The whole common room went quiet when the bell rang — then everybody wanted ale at once.", "Your room’s yours whenever you’re through, knight. No charge for the one who brought the bell back."]),
    dict(name="A patron", look="peasant", at="table", lines=[
        "Warmest hearth in Hearthvale, this.", "The innkeeper's stew could raise the dead. Almost."]),
    dict(name="Ellie", look="child", at="floor", lines=[
        "Mind your elbows! Ale coming through!", "Mother says if I don’t spill a drop all week I can have the ribbon from the pedlar on market day."]),
    dict(name="A hooded stranger", look="elder", at="corner", lines=[
        "…", "Not tonight, knight. When you are ready to listen, you will find me here."]),
    dict(name="A guest", look="peasant", at="guest", lines=[
        "A room of my own and a bolted door. Bliss.", "The roads felt safer since a certain knight took to them."]),
])

# --- log houses: up the north-east bank along Hill Lane and Bank Lane, and two on the south-west bank upstream of the inn ---
# (porches; the two-storey ones with balconies and a side stair)
HILL = [R(0, 13.5), R(5, 26), R(16, 34), R(12, 50), R(-2, 58), R(-4, 68), R(4, 72)]   # Hill Lane, from the bridge up to the lodge
logs = [
    # name, where, faces (a point it looks at), storeys, balcony
    ("The Sawyer's House", R(40, 46), R(40, 22), 1, False),            # behind the sawmill, on Bank Lane
    ("The Cooper's House", R(-14, 38), R(-14, 22), 1, False),          # on Bank Lane, between the mill and the bridge
    ("The Trapper's House", R(62, 54), R(40, 52), 1, False),
    ("Hannah's House", R(30, 62), R(14, 52), 1, False),
    ("The High House", R(-24, 64), R(-6, 60), 2, True),
    ("Hilltop Lodge", R(2, 82), R(4, 70), 2, True),                  # at the top, its balcony over the whole vale
    ("The Miller's House", K(-9.84, 41.0), on_river(0, 13.5), 1, False),   # beside the mill, clear of Tarn Beck
    ("The Down House", R(-52, -35), R(-52, -22), 1, False),            # the dairywoman's (browser down1), upstream of the inn
    ("The Lake House", R(-72, -40), R(-72, -24), 2, False),            # the Ferriers' (browser down2)
]
for name, (x, z), (tx, tz), st, bal in logs:
    add("log", name, x, z, face(x, z, tx, tz) + (0 if "Miller" in name else jit(name)), 6.6 if st == 1 else 7.2, 7.2 if st == 1 else 7.8, storeys=st, balcony=bal)

# --- the farm: barn and goat pen out past the palisade, at the end of Back Lane ---
add("barn", "The Barn", *R(100, -44), ALONG + 90 + jit("barn"), 9.0, 12.0)
add("pen", "The Goat Pen", *R(98, -66), UP_YAW + jit("pen"), 10.0, 8.0)

# --- the watch: a short palisade either side of the Ironhold gate, where the High Street leaves the village ---
GATE_ANGLE = math.degrees(math.atan2(-0.82, 0.58))      # the road out to Ironhold, measured from east
PALISADE = dict(radius=60.0 * SPREAD, from_deg=-78.0, to_deg=-48.5, gate_deg=round(GATE_ANGLE, 1), gate_width=5.0)
add("watchtower", "The Watchtower", *R(77, -31), UP_YAW, 3.6, 3.6)
add("log", "The Watchman's House", *R(61, -37), UP_YAW + jit("watch"), 7.2, 7.8, storeys=2, balcony=True)

# --- the sheep hill: the pasture up the hillside beyond the chapel, and the old shepherds' tomb on its shoulder ---
# (browser V199: "the shepherds were carried up there to be buried"; its stair goes down into the Ossuary)
TOMB = R(40, -130)
add("tomb", "The Shepherds' Tomb", *TOMB, UP_YAW + 8, 5.0, 6.0)
add("pasture", "The Sheep Pasture", *R(50, -112), UP_YAW + 8, 28.0, 17.0, gate=-1, sheep=9)

# --- yards ---
add("garden", "The Farmer's Garden", *R(72, -78), UP_YAW + jit("farm"), 8.0, 5.0)
add("garden", "Keturah's Peas", *R(46, -84), UP_YAW, 6.0, 4.0)
add("hives", "The Beehives", *R(25, -62), BACK, 5.0, 3.0)
add("woodpile", "Woodpile", *R(28, 31), ALONG, 3.0, 1.2)
add("woodpile", "Woodpile", *R(19, -42), UP_YAW, 3.0, 1.2)
add("washing", "Washing Line", *R(36, -82), ALONG + 10, 6.0, 0.2)
add("henhouse", "Hen House", *R(68, -64), UP_YAW + 20, 2.4, 1.8)

# --- the flag of Luminar in Hearthvale's colours (the browser's ARMS): either side of the stage, and either side of the gate ---
for i, lz in enumerate((8.5, -12.0)):
    add("banner", f"Square Banner {i + 1}", *SQ(16.2, lz), BACK, 0.4, 0.4)
for i, da in enumerate((-4.6, 4.6)):
    a_ = math.radians(PALISADE["gate_deg"] + da); r_ = PALISADE["radius"] - 2.2
    add("banner", f"Gate Banner {i + 1}", r_ * math.cos(a_), r_ * math.sin(a_), (PALISADE["gate_deg"] * -1 + 90 + 180) % 360, 0.4, 0.4)

# --- lanes (painted as dirt, graded, kept clear of trees) ---
def local(b, lx, lz):
    """a point in a building's own frame (x to its right, z out of its front)"""
    a_ = math.radians(b["yaw"]); f_ = (math.sin(a_), math.cos(a_)); r_ = (f_[1], -f_[0])
    return round(b["x"] + r_[0] * lx + f_[0] * lz, 2), round(b["z"] + r_[1] * lx + f_[1] * lz, 2)
_PAST = next(b for b in B if b["kind"] == "pasture"); _TOMB = next(b for b in B if b["kind"] == "tomb")
# the sheep track: off Back Lane, out past Amos's, in at the pasture's bottom gate, zig-zag up through the flock,
# out at the top gate and along to the tomb's door
TRACK = [R(-2, -54), R(8, -72), R(24, -84), R(36, -94), local(_PAST, 0, 13), local(_PAST, 0, 8.5), local(_PAST, 9, 3), local(_PAST, -8, -3),
         local(_PAST, 0, -8.5), local(_PAST, 0, -12), local(_TOMB, 0, 6.5), local(_TOMB, 0, 4.4)]
LANES = [
    [R(-2, -14), R(-4, -24)],                                         # the bridge onto the square
    [R(15, -24), R(28, -15)],                                         # the square onto the High Street (the Ironhold road, down the quay to the gate)
    [R(-2, -50), R(-2, -64)],                                         # Chapel Lane
    [R(-2, -54), R(20, -53), R(48, -53), R(72, -52), R(86, -58), R(98, -58)],     # Back Lane, behind the High Street to the farm
    TRACK,                                                            # up the sheep hill to the tomb
    [R(-19, -29), R(-38, -30), R(-52, -21), R(-72, -23)],             # the upstream path past the inn
    HILL,                                                             # Hill Lane, up the north-east bank
    [R(-38, 27), R(-14, 26), R(0, 14), R(18, 25), R(32, 26.5), R(46, 24), R(52, 14)],   # Bank Lane, mill to sawmill bridge
    [R(5, 26), (9.1, 41.0)],                                          # to the Scholar's Way (the trail starts here, plan TRAILS)
    [R(52, 14), R(56, -14)],                                          # (the sawmill bridge)
]

# --- folk: porch-sitters and workers (browser hearthvale.js), and who answers each door ---
FOLK = [
    dict(name="Grandmother Lois", look="peasantF", at="The Weaver's House", sit=True, lines=[
        "Sit a while, if your legs are tired. I’ve sat on this porch fifty summers.",
        "I taught my daughter her letters from the Psalms, and she taught hers. “Thy word is a lamp unto my feet.”",
        "The new houses up the hill? Young folk like a view. I like my own front step."], after=["Did you hear the bell this morning? Fifty summers on this porch and I’ve never been so glad of a noise.", "“The word of our God shall stand for ever.” I taught my daughter that one too."]),
    dict(name="Uncle Barnabas", look="peasant", at="The Carpenter's House", sit=True, lines=[
        "Whittling a whistle for the miller’s boy. Hold still and you’ll hear it when it’s done.",
        "Barnabas means “son of encouragement”. I try to live up to it — come by any time you need a kind word.",
        "The sawmill’s brought work to the vale. Good timber off the hill, good planks for the porches."], after=["The chapel’s open! I whittled a little bell for the miller’s boy to celebrate. He rings it constantly.", "Son of encouragement, that’s me — and I’ve never had an easier day of it."]),
    dict(name="Keturah", look="peasantF", at="The Farmer's Cottage", sit=True, lines=[
        "Shelling peas for supper. The garden’s been good to us this year.",
        "“Consider the lilies of the field, how they grow.” I do, every morning, out here.",
        "If you see Farmer Eli, tell him the peas are ready and so is his pie."]),
    dict(name="Old Jethro", look="elder", at="Martha's Bakehouse", sit=True, lines=[
        "Martha lets me sit on her bench. Best spot in the vale for watching the road.",
        "I’ve seen knights come through before. None so polite as you.",
        "When the bell rings on the Lord’s day, I’m first through the chapel door. Slowest, too."], after=["The bell! You did that, didn’t you. Sit a minute — it sounds better from Martha’s bench.", "I’ve seen knights come through before. None that brought the bell back."]),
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
        "You can see the whole vale from up here."], after=["I log it every night: “Clear.” Tonight I wrote “The bell rang.” First new thing in the book in a month.", "All quiet on the road — the good kind of quiet, now."]),
    dict(name="A gate guard", look="soldier", at="gate", work=True, night=True, lines=[
        "The palisade’s new, but the timber’s good — Gideon cut every stake.",
        "We open the gate at dawn and keep a lantern lit all night."]),
    # the givers of Hearthvale's three catacomb errands (the browser's side quests): Widow Hannah by her family's graves,
    # Brother Silas at the chapel steps; Martha the baker is Martha of the Sawyer's House (she answers that door)
    dict(name="Widow Hannah", look="elder", at="Hearthvale Chapel", local=[14.5, -0.5], face=-84.3, lines=[
        "I come up to the churchyard most days. I can’t go down to him, but I can stand over him.",
        "The lamb’s in good hands now. I sleep easier for it."]),
    dict(name="Brother Silas", look="brother", at="Hearthvale Chapel", local=[4.4, 17.6], face=0.0, lines=[
        "The brothers kept the lamps below for four hundred years. Then the shadow came, and we came up, and the lamps went out.",
        "Brother Hollis says we’ll go back down when the chapel’s clean. I’ll believe it when I hear the bell."], after=[
        "The bell! We take the lamps down tomorrow. Four hundred years, and we nearly let them go out.",
        "Matins from the old psalter every morning now, if it’s come home."]),
    dict(name="Mercy", look="child", at="The Goat Pen", work=True, lines=[
        "I’m helping Hannah with the goats! She lets me feed the little ones.",
        "The barn loft smells like summer. Don’t fall in the hay."]),
    dict(name="Asher the mill-boy", look="child", at="The Mill", work=True, lines=[
        "I grease the gears. Mister Gideon says a squeak is the mill asking for help.",
        "The wheel turns the shaft, the shaft turns the cogs — all from the river! Isn’t it wonderful?"]),
]
# spots by the chapel are written in its own frame (x to its right, z out of its door); turn them into the village's
_CH = next(b for b in B if b["kind"] == "chapel")
for f_ in FOLK:
    if "local" in f_:
        a_ = math.radians(_CH["yaw"]); lx, lz = f_.pop("local")
        f_["offset"] = [round(lx * math.cos(a_) + lz * math.sin(a_), 2), round(-lx * math.sin(a_) + lz * math.cos(a_), 2)]
        f_["face"] = round((f_["face"] + _CH["yaw"]) % 360, 1)

# Amos the shepherd, out at the pasture's bottom gate with his flock (browser V199): the one who has heard the tomb.
# Chapter 1 sends you to him (Tools/story/export_story.py gives his lines while that step is on).
_gx, _gz = local(_PAST, 3.4, _PAST["d"] / 2 + 1.8)
# Seth the horse-breeder by the barn: he sends you out to the Hearthvale Steeplechase (the King's Tourney: menu 32)
_BARN = next(b for b in B if b["name"] == "The Barn")
FOLK.append(dict(name="Seth the horse-breeder", look="peasant", at="The Barn", work=True, offset=[8.5, 0.0], face=round((_BARN["yaw"] + 90) % 360, 1), lines=[
    "Finest horses in the vale, and the vale's own steeplechase out past the orchards."]))
FOLK.append(dict(name="Amos the Shepherd", look="elder", at="The Sheep Pasture", work=True,
    offset=[round(_gx - _PAST["x"], 2), round(_gz - _PAST["z"], 2)], face=round((_PAST["yaw"] + 200) % 360, 1), lines=[
        "Up here with the flock since I could walk. Fifty years on this hill.",
        "The flock won’t graze up by the old tomb after dusk. They stand in a ring facing the stone door and bleat, every one of them.",
        "“The Lord is my shepherd; I shall not want.” My father carved it on my first crook. It’s on this one too."],
    after=["The flock grazes up by the tomb again, bold as you like. Whatever was down there, it’s quiet now.",
           "You went down, didn’t you. God keep you, knight. I heard the bell from up here."]))
# and the villagers who send you to him, while the chapel is barred (their "after" lines take over once it's free)
HINTS = {"Grandmother Lois": "Have you heard it? Something under Hearthvale, of a night. Ask Amos the shepherd — he hears more than the rest of us, up on that hill.",
         "Uncle Barnabas": "The chapel’s been barred from the inside since the new moon. Nobody’s found another way in. Mind you, nobody’s asked Amos.",
         "Brother Silas": "When a shepherd died, the brothers carried him up the sheep hill to the old tomb, and down. Down to us. Ask Amos where the door is."}
for f_ in FOLK:
    if f_["name"] in HINTS: f_["lines"] = [HINTS[f_["name"]]] + f_["lines"]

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
# Inside: the homes are laid out as real houses (Zak: "bedrooms in the homes"), keeping the browser's V379 idea:
# the folk at home and one find each (their words from hearthvale_homes_browser.json, copied from hearthvale.js PLANS).
#   One storey: a hall at the front (hearth on the middle wall, table, the trade's corner) and two bedrooms behind.
#   Two storeys: the hall and the stair below; a sitting room (onto the balcony) and two bedrooms above.
# Bedrooms: "double", "twin" (two small beds), "single", "study" (a desk). Folk and finds go to named spots:
#   hearth, table, trade, shelf, chest, left, right (the bedrooms), sitting.
HOMES = json.load(open(os.path.join(HERE, "hearthvale_homes_browser.json"), encoding="utf-8"))
ROOMS = {
    "The Sawyer's House":   dict(id="saw",    trade="carver",  bedrooms=["double", "single"], find="shelf",  folk={"Martha": "hearth"}),
    "The Cooper's House":   dict(id="cooper", trade="cooper",  bedrooms=["double", "single"], find="trade",  folk={"Eli the cooper": "trade"}),
    "Hilltop Lodge":        dict(id="lodge",  trade="builder", bedrooms=["single", "single"], find="left",   folk={"Dinah": "hearth"}),
    "Hannah's House":       dict(id="goat",   trade="dairy",   bedrooms=["single", "single"], find="hearth", folk={"Little Tom": "table"}),
    "The High House":       dict(id="high",   trade="family",  bedrooms=["double", "twin"],   find="right",  folk={"Mother Ashby": "hearth", "The Ashby twins": "right"}),
    "The Trapper's House":  dict(id="trap",   trade="trapper", bedrooms=["double", "single"], find="chest",  folk={"Leah": "table"}),
    "The Watchman's House": dict(id="watch",  trade="watch",   bedrooms=["double", "study"],  find="right",  folk={"Judith": "hearth"}),
    "The Down House":       dict(id="down1",  trade="dairy",   bedrooms=["double", "twin"],   find="table",  folk={"Phoebe the dairywoman": "trade"}),
    "The Lake House":       dict(id="down2",  trade="sailor",  bedrooms=["double", "single"], find="right",  folk={"Master Ferrier": "hearth"}),
}
# The rest of the village's homes (new for Unity, in the browser's manner: who's at home, and one find each)
NEW_HOMES = {
    "Martha's Bakehouse": dict(id="bake", trade="baker", bedrooms=["single", "single"], find="trade",
        folk=[dict(name="Pip the baker's boy", look="child", at="trade", lines=[
            "Mistress Martha bakes at dawn and goes home up the hill by noon. I mind the oven after. Don’t touch — it bites.",
            "She says the first loaf of every batch goes to whoever needs it most. Some days that’s the miller. Some days it’s me."])],
        findx=dict(kind="loaf", who="A loaf with a cross cut in it", give="potion", lines=[
            "A round loaf still warm, a cross cut in its crust, wrapped in a cloth with a note: “The first loaf. For the knight. — M.”",
            "“I am the bread of life: he that cometh to me shall never hunger.” — John 6:35", "(You take the loaf: it heals like a draught.)"],
            journal="Martha’s Bakehouse in Hearthvale: the first loaf of every batch goes to whoever needs it most, a cross cut in its crust. “I am the bread of life.” (John 6:35)")),
    "The Weaver's House": dict(id="weave", trade="weaver", bedrooms=["double"], find="trade",
        folk=[dict(name="Naomi the weaver", look="peasantF", at="trade", lines=[
            "Warp first, then weft, over and under, a thousand times a day. My mother wove like this, and hers.",
            "Ruth down the lane spins my wool. We were both widowed the same winter. We keep each other going."])],
        findx=dict(kind="cloth", who="The cloth on the loom", lines=[
            "A length of blue cloth half-woven on the loom, the shuttle resting in it, a pattern of little doves along its edge.",
            "Cut into the loom’s beam: “My days are swifter than a weaver’s shuttle.” — Job 7:6"],
            journal="Naomi the weaver of Hearthvale has Job 7:6 cut into her loom: “My days are swifter than a weaver’s shuttle.” She weaves doves along the edge of every cloth.")),
    "The Carpenter's House": dict(id="carp", trade="carpenter", bedrooms=["double", "single"], find="trade",
        folk=[dict(name="Joel the carpenter", look="peasant", at="trade", lines=[
            "Gideon saws the planks, I make them into something. A door, a table, a cradle. Mostly cradles, this year.",
            "Uncle Barnabas on the porch says he taught me everything. He taught me to whistle. The rest I learned."])],
        findx=dict(kind="cradle", who="A half-made cradle", lines=[
            "A cradle of pale oak, the rockers shaped but not yet fixed. A word carved inside the headboard where only a baby would see it:",
            "“Is not this the carpenter’s son?” — Matthew 13:55"],
            journal="Joel the carpenter of Hearthvale carves the same words inside every cradle he makes: “Is not this the carpenter’s son?” (Matthew 13:55)")),
    "The Farmer's Cottage": dict(id="farm", trade="farmer", bedrooms=["double", "twin"], find="table",
        folk=[dict(name="Farmer Eli", look="peasant", at="table", lines=[
            "Keturah’s on the porch with the peas, so I’m in here with the pie. Don’t tell her I started without her.",
            "Rain at the right time, sun at the right time. I plant and water, but the growing isn’t mine to do."],
            # Eldan's second trial: three measures of wheat for the forgotten monk (growing your own comes with the Homestead farm)
            talk=[dict(need=["eldan:kind:on", "!has:wheat"], cost=6, set="has:wheat", toast="Three measures of wheat (for the hermit).", lines=[
                "Wheat? Three measures, for an old hermit up past the Scholar’s Way? Eldan sends you, I’d wager. He sent my father once.",
                "Here: three good measures off this year’s threshing. Six gold covers the sacks; the grain’s a gift.",
                "“Cast thy bread upon the waters: for thou shalt find it after many days.” — Ecclesiastes 11:1"]),
                  dict(need=["has:wheat", "!eldan:kind:done"], lines=["Get that grain up the hill before the mice find it. And give the old man my regards."])])],
        findx=dict(kind="seed", who="A seed bag on the table", lines=[
            "A linen bag of seed corn, tied with string, ready for the spring. Stitched on it in Keturah’s hand:",
            "“But other fell into good ground, and brought forth fruit, some an hundredfold.” — Matthew 13:8"],
            journal="Farmer Eli keeps his seed corn in a bag Keturah stitched with the parable of the sower: “other fell into good ground.” (Matthew 13:8)")),
    "Widow Ruth's Cottage": dict(id="ruth", trade="widow", bedrooms=["single"], find="hearth",
        folk=[dict(name="Widow Ruth", look="elder", at="trade", lines=[
            "Come in, come in. I don’t get many knights. I don’t get many anyone, but Naomi comes for the yarn.",
            "That chair by the fire was my Samuel’s. I still set his cup out some mornings. Then I laugh at myself and drink it."])],
        findx=dict(kind="chair", who="Samuel’s chair", lines=[
            "An old armchair worn smooth on the arms, a carved cup on the hearth beside it. Burned into the back of the chair:",
            "“Whither thou goest, I will go; and where thou lodgest, I will lodge.” — Ruth 1:16"],
            journal="Widow Ruth of Hearthvale keeps her husband Samuel’s chair by the fire, Ruth 1:16 burned into its back: “Whither thou goest, I will go.”")),
    "Amos the Shepherd's Cottage": dict(id="amos", trade="shepherd", bedrooms=["double", "single"], find="trade",
        folk=[dict(name="Ada, Amos's wife", look="peasantF", at="hearth", lines=[
            "Amos is up the hill with the flock. He comes home later every night, and quieter.",
            "He lost one last spring, in the rocks above the Scholar’s Way. Left the ninety-nine and went looking. Found her, too."])],
        findx=dict(kind="crook", who="A shepherd’s crook", give="potion", lines=[
            "A crook of polished ash, its hook worn bright, a flask of lamb’s-wool oil hung from it with a tag: “for cuts and bruises, take it.”",
            "Carved down its length: “The Lord is my shepherd; I shall not want.” — Psalm 23:1", "(You take the flask: a healing draught.)"],
            journal="Amos the shepherd of Hearthvale has Psalm 23 carved down his crook: “The Lord is my shepherd; I shall not want.” He left the ninety-nine for the one.")),
    "The Beekeeper's Cottage": dict(id="bees", trade="beekeeper", bedrooms=["single"], find="shelf",
        folk=[dict(name="Hester the beekeeper", look="peasantF", at="trade", lines=[
            "Mind the smoker, it’s still warm. The bees don’t mind it; they think the meadow’s on fire and fill up on honey.",
            "Honey never spoils, did you know? They found a jar in an old king’s tomb, still sweet. Like a good word."])],
        findx=dict(kind="honey", who="A jar of honey", give="potion", lines=[
            "A jar of dark heather honey, the comb still in it, a label in neat letters:",
            "“Pleasant words are as an honeycomb, sweet to the soul, and health to the bones.” — Proverbs 16:24", "(You take the jar: it heals like a draught.)"],
            journal="Hester the beekeeper of Hearthvale labels her honey with Proverbs 16:24: “Pleasant words are as an honeycomb, sweet to the soul.”")),
    "The Miller's House": dict(id="mill", trade="miller", bedrooms=["double", "single"], find="trade",
        folk=[dict(name="Tobias the miller", look="peasant", at="trade", lines=[
            "Asher’s at the mill greasing the gears, I hope. If you hear squeaking, he isn’t.",
            "The wheel never stops while there’s water. I like that. The stone turns whether I’m watching or not."],
            # the browser's gift: your father's lyre, kept in his chest all these years (LuminarLyre: press L to play)
            talk=[dict(need=["!lyre"], set="lyre", toast="Your father's lyre is yours. Press L (d-pad right) to play.",
                       journal="Tobias gave me my father's lyre, kept in his chest all these years. \"Play when you are weary.\"", lines=[
                "Awake at last! Sit a moment before the road takes you. Wait here.",
                "…There. This was your father’s lyre. He played it in this very room the night before he rode out, and I have kept it in the chest ever since.",
                "It will win you no fights, and it is not meant to. When the darkness lay heavy on Saul, David took his lyre and played, and Saul was refreshed, and was well.",
                "Play when you are weary. And when you meet a bard at an inn, ask him for the old hymns. The whole room will sing."])])],
        findx=dict(kind="wheat", who="A sheaf of wheat", lines=[
            "A small sheaf of wheat tied with red thread, hung over the miller’s bench, the first cut of the harvest. On the thread’s tag:",
            "“Except a corn of wheat fall into the ground and die, it abideth alone: but if it die, it bringeth forth much fruit.” — John 12:24"],
            journal="Tobias the miller of Hearthvale hangs the first sheaf of the harvest over his bench with John 12:24: “Except a corn of wheat fall into the ground and die…”")),
}

for b in B:
    if b["name"] in NEW_HOMES:
        R = NEW_HOMES[b["name"]]; fx = dict(R["findx"]); fx.setdefault("give", "")
        b["home"] = dict(id=R["id"], trade=R["trade"], bedrooms=R["bedrooms"], folk=R["folk"],
                         find=dict(kind=fx["kind"], who=fx["who"], lines=fx["lines"], journal=fx["journal"], give=fx["give"], at=R["find"]))
for b in B:
    if b["name"] in ROOMS:
        R = ROOMS[b["name"]]; h = HOMES[R["id"]]
        find = dict(h["find"]); find.setdefault("give", "")
        b["home"] = dict(id=R["id"], trade=R["trade"], bedrooms=R["bedrooms"],
                         folk=[dict(name=n["name"], look=n["look"], at=R["folk"].get(n["name"], "hearth"), lines=n["lines"]) for n in h["npcs"]],
                         find=dict(kind=find["kind"], who=find["who"], lines=find["lines"], journal=find["journal"], give=find["give"], at=R["find"]))
    elif b["name"] in DOORS:
        who, lines = DOORS[b["name"]]; b["resident"] = who; b["lines"] = lines

# --- checks: everything stays out of the river and inside the plot, nothing overlaps ---
problems = []
def corners(b, pad=0.0):
    yaw = math.radians(b["yaw"]); f = np.array([math.sin(yaw), math.cos(yaw)]); r = np.array([f[1], -f[0]])
    extra_front = 3.4 if b["kind"] == "log" else 2.0 if b["kind"] == "cottage" else 4.0 if b["kind"] == "chapel" else 1.6 if b["kind"] == "inn" else 0
    extra_back = 4.2 if b["kind"] == "inn" else 0   # the inn's river terrace
    hw, hd = b["w"] / 2 + pad, b["d"] / 2 + pad
    c = np.array([b["x"], b["z"]])
    return [c + r * sx * hw + f * (sz * hd + (extra_front if sz > 0 else -extra_back)) for sx in (-1, 1) for sz in (-1, 1)]
for b in B:
    if b["kind"] in ("bridge", "mill", "sawmill"): continue
    for p in corners(b):
        if abs(river_d(*p)) < HALF + 2.5: problems.append(f"{b['name']} is in the river"); break
    if b["kind"] in ("tomb", "pasture"): continue   # out on the sheep hill, on purpose
    if max(math.hypot(*p) for p in corners(b)) > (124 if b["kind"] in ("barn", "pen", "garden", "henhouse") or "Amos" in b["name"] else 100): problems.append(f"{b['name']} reaches past the plot")
solid = [b for b in B if b["kind"] not in ("bridge",)]
def overlap(a, b, gap=1.0):
    """separating-axis test on the two footprints (porches included), with a walking gap between them"""
    pa, pb = np.array(corners(a, gap / 2))[[0, 1, 3, 2]], np.array(corners(b, gap / 2))[[0, 1, 3, 2]]   # (corners come as -- -+ +- ++: walk them round)
    for poly in (pa, pb):
        for i in range(4):
            e = poly[(i + 1) % 4] - poly[i]; ax_ = np.array([-e[1], e[0]])
            if pa.dot(ax_).max() < pb.dot(ax_).min() or pb.dot(ax_).max() < pa.dot(ax_).min(): return False
    return True
for i, a in enumerate(solid):
    for b in solid[i + 1:]:
        if overlap(a, b): problems.append(f"{a['name']} overlaps {b['name']}")
for b in B:
    if b["kind"] in ("mill", "sawmill"):
        d0 = river_d(b["x"], b["z"]); print(f"{b['name']}: {d0:.1f} m from the river's middle (bank at {HALF:.1f})")
for b in B:
    if b["kind"] in ("well", "stall", "stage", "tree", "board", "bridge", "banner"): continue   # the village bridge lands on the square
    for p in corners(b):
        q_ = np.array(p) - GREEN   # in the square's own frame: along the river, and toward it
        if abs(q_.dot(U)) < SQUARE["w"] / 2 and abs(q_.dot(N)) < SQUARE["d"] / 2:
            problems.append(f"{b['name']} intrudes on the square"); break
print("problems:", problems or "none")

# --- market day (browser V309): Mondays on the square, morning till evening. One seller to a stall (by stall number),
# Hearthvale's own speciality (honey cakes, they heal), the pedlar, two fair games, and folk come to look.
MARKET = dict(weekday=1, stalls=[
    dict(goods="cakes", seller=dict(name="Dorcas", look="peasantF", lines=[
        "Honey cakes! Martha’s recipe, Hester’s honey — Hearthvale’s own, you’ll not find them anywhere else."]),
        buy=dict(label="a honey cake", price=10, lines=["There you are, still warm. It’ll put the strength back in you."])),
    dict(goods="cheese", seller=dict(name="Simeon the cheesemonger", look="elder", lines=[
        "Goat’s cheese from Hannah’s herd, cow’s from the downs. Try a crumb. Go on.", "Forty years at markets and I still can’t resist a sample myself."])),
    dict(goods="cloth", seller=dict(name="Lydia the cloth seller", look="peasantF", lines=[
        "Purple from the south and Naomi’s blue from the lane. Feel that weave.", "My namesake sold purple in Thyatira and opened her house to the apostles. I open my stall to anybody."])),
    dict(goods="fish", seller=dict(name="Old Zebedee", look="elder", lines=[
        "Fresh from the lake this morning. My sons wanted to be fishers of men. I stuck with fish.", "Eels, perch, a pike the size of your arm. Ask the Ferriers — they ferried me over."])),
    dict(goods="veg", seller=dict(name="Jem, Farmer Eli’s boy", look="child", lines=[
        "Peas, beans, onions, the first apples! Pa says shout louder. PEAS! BEANS!", "Ma’s on the porch shelling more. We never run out of peas."])),
    dict(goods="pedlar", seller=dict(name="Tamsin the pedlar", look="peasantF", lines=[
        "Ribbons, bells, a little brass compass that always points home — or so the man said who sold it me.",
        "I’m only here on market days. Monday Hearthvale, Tuesday Ironhold, and on round the roads. Look for my cart."])),
], games=[dict(kind="strength", name="the Test of Strength", x=SQ(9.5, -4.0)[0], z=SQ(9.5, -4.0)[1]),
          dict(kind="rings", name="Ring Toss", x=SQ(3.5, 4.5)[0], z=SQ(3.5, 4.5)[1])],
   folk=[dict(name="A villager at the stalls", look="peasant", x=SQ(-6.0, 6.5)[0], z=SQ(-6.0, 6.5)[1], lines=["Monday’s the best day of the week. Don’t tell the pastor."]),
         dict(name="A woman with a basket", look="peasantF", x=SQ(0.5, -6.5)[0], z=SQ(0.5, -6.5)[1], lines=["Cheese, then cloth, then a honey cake for walking home. That’s the order. Always."])],
   notice=["MARKET DAY — every Monday on the square, morning till evening.", "Honey cakes, cheese, cloth, fish, the season’s vegetables, and the pedlar’s cart.", "Fair games by the stage: the Test of Strength and Ring Toss. No wagers. — The Elders of Hearthvale"])

# --- the land (build_world.py shapes the ground from this) ---
# relief: the ground rises from the river on both banks, more steeply up the north-east side, and the chapel has its rise;
# pads: every building and the square stand on their own level ground (a terrace cut into a slope, or a bank built up);
# grade: every lane is held to a walkable slope; clear: no wild trees grow here.
NO_PAD = {"bridge", "stall", "well", "tree", "board", "stage", "pasture", "mill", "sawmill", "banner"}
def footprint(b, pad):
    return [[round(float(v), 2) for v in q] for q in corners(b, pad)]
_sq = dict(kind="square", x=SQUARE["x"], z=SQUARE["z"], yaw=SQUARE["yaw"], w=SQUARE["w"] + 1, d=SQUARE["d"] + 1)
TERRAIN = dict(
    relief=[dict(kind="slope", x=float(O[0]), z=float(O[1]), nx=float(N[0]), nz=float(N[1]), d0=24.0, d1=96.0, rise=7.0),
            dict(kind="slope", x=float(O[0]), z=float(O[1]), nx=float(-N[0]), nz=float(-N[1]), d0=46.0, d1=100.0, rise=3.0),
            dict(kind="hill", x=_CH["x"], z=_CH["z"], r=24.0, h=1.4)],
    pads=[dict(name="The Town Square", corners=footprint(_sq, 0.5), blend=6.0)] +
         [dict(name=b["name"], corners=footprint(b, 1.0), blend=5.0) for b in B if b["kind"] not in NO_PAD],
    grade=[dict(points=[round(float(v), 2) for p_ in L for v in p_], inner=2.2, outer=5.5) for L in LANES],
    clear=[[round(b["x"], 1), round(b["z"], 1), round(math.hypot(b["w"], b["d"]) / 2 + 6, 1)] for b in B if b["kind"] not in ("bridge",)] +
          [[round(float(v), 1) for v in p_] + [7.0] for p_ in TRACK])

# lanes must go round buildings, not through them (the square, yards and the pasture they cross on purpose)
def in_core(b, x, z, pad):
    a_ = math.radians(b["yaw"]); f_ = (math.sin(a_), math.cos(a_)); r_ = (f_[1], -f_[0])
    dx, dz = x - b["x"], z - b["z"]; lx = dx * r_[0] + dz * r_[1]; lz = dx * f_[0] + dz * f_[1]
    return abs(lx) < b["w"] / 2 + pad and abs(lz) < b["d"] / 2 + pad
for li, L in enumerate(LANES):
    hit = set()
    for (ax, az), (bx, bz) in zip(L[:-1], L[1:]):
        for t in np.linspace(0, 1, 30):
            x, z = ax + (bx - ax) * t, az + (bz - az) * t
            for b in B:
                if b["kind"] not in ("bridge", "pasture", "stall", "well", "tree", "board", "stage") and in_core(b, x, z, 0.6): hit.add(b["name"])
    if hit: problems.append(f"lane {li} runs through {sorted(hit)}")
print("lane problems:", [p_ for p_ in problems if p_.startswith("lane")] or "none")

# --- trees among the houses: willows down the banks, an oak here and there, fruit trees in the back gardens ---
import random
rnd = random.Random(11)
def inside(b, x, z, pad):
    a_ = math.radians(b["yaw"]); f_ = (math.sin(a_), math.cos(a_)); r_ = (f_[1], -f_[0])
    dx, dz = x - b["x"], z - b["z"]; lx = dx * r_[0] + dz * r_[1]; lz = dx * f_[0] + dz * f_[1]
    front = 3.4 if b["kind"] == "log" else 2.0 if b["kind"] in ("cottage", "tomb") else 4.0 if b["kind"] == "chapel" else 0
    return abs(lx) < b["w"] / 2 + pad and -b["d"] / 2 - pad < lz < b["d"] / 2 + pad + front
def seg_d(x, z, a, b):
    ax, az = a; bx, bz = b; vx, vz = bx - ax, bz - az; t = max(0, min(1, ((x - ax) * vx + (z - az) * vz) / (vx * vx + vz * vz or 1)))
    return math.hypot(x - ax - vx * t, z - az - vz * t)
def free(x, z, pad=3.2, lane=3.0):
    if any(inside(b, x, z, pad) for b in B if b["kind"] != "pasture"): return False
    if any(inside(b, x, z, 1.0) for b in B if b["kind"] == "pasture"): return False
    if any(seg_d(x, z, a, b) < lane for L in LANES for a, b in zip(L[:-1], L[1:])): return False
    if inside(_sq, x, z, 3.0): return False
    if any(math.hypot(x - t[0], z - t[1]) < 6 for t in TREES): return False
    return True
TREES = []
for s_ in range(-96, 100, 7):                      # willows along both banks
    for side in (-1, 1):
        d_ = side * rnd.uniform(11.5, 15.5); x, z = on_river(s_ + rnd.uniform(-2.5, 2.5), d_)
        if math.hypot(x, z) < 98 and abs(s_) > 6 and abs(s_ - 52) > 6 and rnd.random() < 0.55 and free(x, z, 3.5, 2.5): TREES.append([x, z, "Willow"])
for b in B:                                        # a fruit tree or two in each back garden
    if b["kind"] in ("cottage", "log"):
        for lx in (-0.3, 0.3):
            if rnd.random() < 0.7:
                x, z = local(b, lx * b["w"] + rnd.uniform(-1.5, 1.5), -b["d"] / 2 - rnd.uniform(4.5, 7.5))
                if math.hypot(x, z) < 104 and free(x, z, 2.5, 2.5): TREES.append([x, z, "Orchard"])
n_oak = 0
while n_oak < 34:                                  # oaks, more of them toward the edges
    a_, r_ = rnd.uniform(0, 2 * math.pi), 98 * math.sqrt(rnd.uniform(0.15, 1.0))
    x, z = r_ * math.cos(a_), r_ * math.sin(a_)
    if abs(river_d(x, z)) > 15 and free(x, z, 4.0, 3.5): TREES.append([round(x, 2), round(z, 2), "Oak"]); n_oak += 1
    elif rnd.random() < 0.002: break
for _ in range(10):                                # a few shrubs and thorns on the sheep hill, outside the fence
    x, z = local(_PAST, rnd.uniform(-26, 26), rnd.uniform(-20, 10))
    if not inside(_PAST, x, z, 2.0) and free(x, z, 3.0, 2.5): TREES.append([x, z, "Shrub"])
TREES = [[round(float(t[0]), 2), round(float(t[1]), 2), t[2]] for t in TREES]
print(len(TREES), "trees:", {k_: sum(1 for t in TREES if t[2] == k_) for k_ in ("Willow", "Orchard", "Oak", "Shrub")})

out = dict(village="Hearthvale", centre=[CX, V["y"], CZ], square=SQUARE, market=MARKET, buildings=B, lanes=[dict(points=[round(float(v), 2) for p in L for v in p]) for L in LANES],
           palisade=PALISADE, folk=FOLK, terrain=TERRAIN, trees=TREES)
json.dump(out, open(os.path.join(HERE, "hearthvale.json"), "w"), indent=1, ensure_ascii=False)
print(len(B), "buildings,", len(LANES), "lanes,", len(FOLK), "folk")
