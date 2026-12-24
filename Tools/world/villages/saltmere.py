"""Saltmere for the new world: the browser's harbour town (villages.py SALTMERE, engine/saltmere.js V372) on its headland
between the sea and the lagoon, where the Hearth River comes down to the coast.

The plan (chapter 3):
  the market square on the height where the roads meet; Harbour Street runs down to the harbour on the south-west shore:
  the basin behind its two stone breakwaters, the lighthouse at the end of the west one, the quay with the fish market,
  the chandlery, the traders' quay and its treadwheel crane, two ships come in from other lands, the fishing fleet;
  south-east along the shore the smokehouse and its racks, three tall net lofts, the boatyard and its slip; then the beach,
  the long pier out over the surf, and the Strand, a boardwalk of beach houses facing the sea; the chapel on its bluff over
  the lagoon. West of the harbour, the Gull Head: a headland of rock with the grotto in it that only a boat can reach.
Positions by the shore are written SP(angle, inland): the sea's edge walking out from the centre at that angle
(degrees from east, anticlockwise), then `inland` metres back toward the centre (negative: out over the water).
Run it, then build_world.py, then draw_plan.py saltmere.
"""
import math
from vkit import Village, face, jit

v = Village("Saltmere", look="harbour")
v.sea_check = True
add, local, SEA = v.add, v.local, v.sea
_shore = {}
def SP(angle, inland):
    if angle not in _shore: _shore[angle] = v.shore(angle, 20)
    sx, sz = _shore[angle]; r = math.hypot(sx, sz)
    return round(sx - sx / r * inland, 2), round(sz - sz / r * inland, 2)
def SEAWARD(angle): return (90 - angle) % 360          # the yaw that faces straight out to sea at this angle
def LANDWARD(angle): return (270 - angle) % 360

# --- the square on the height, where the roads from Ironhold and Thornwood meet ---
v.square = dict(x=-16.0, z=-8.0, w=30.0, d=24.0, yaw=225.0)
S = v.square
def SQ(lx, lz):   # a point on the square: lx across it, lz toward the harbour
    a_ = math.radians(S["yaw"]); f_ = (math.sin(a_), math.cos(a_)); r_ = (f_[1], -f_[0])
    return round(S["x"] + r_[0] * lx + f_[0] * lz, 2), round(S["z"] + r_[1] * lx + f_[1] * lz, 2)
add("well", "The Square Well", *SQ(-6, 0), 0, 2.4, 2.4)
for i, (lx, lz) in enumerate([(-11, 7.5), (-4, 7.5), (3, 7.5), (-11, -7.5), (-4, -7.5), (3, -7.5)]):
    add("stall", f"Market Stall {i + 1}", *SQ(lx, lz), S["yaw"] + (180 if lz > 0 else 0), 3.4, 2.2)
add("board", "The Notice Board", *SQ(11, 9), S["yaw"] + 180, 1.8, 0.3)
for i, lx in enumerate((-13.5, 13.5)):
    add("banner", f"Square Banner {i + 1}", *SQ(lx, 10.5), S["yaw"], 0.4, 0.4)

# --- the chapel on its bluff over the lagoon, its door toward the square ---
add("chapel", "Saltmere Chapel", 50.0, 22.0, 245, 8.0, 13.0)

# --- the harbour, laid out in the shore's own frame: C(s, d), s metres along the shore (south-east), d inland ---
import numpy as np
_A, _B = np.array(SP(200, 0)), np.array(SP(232, 0))
_U = (_B - _A) / np.linalg.norm(_B - _A); _N = np.array([-_U[1], _U[0]])
if np.dot(_N, -(_A + _B) / 2) < 0: _N = -_N
_M = (_A + _B) / 2
def C(s, d): p = _M + _U * s + _N * d; return round(float(p[0]), 2), round(float(p[1]), 2)
ALONG = round(math.degrees(math.atan2(_U[0], _U[1])) % 360, 1)      # facing along the shore, south-east
OUT = round(math.degrees(math.atan2(-_N[0], -_N[1])) % 360, 1)      # facing out to sea
QUAY = SEA + 1.8                                                     # the quay's top, and the ground by the water
def span(kind, name, a, b, w, **kw):
    return add(kind, name, (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, face(*a, *b), w, math.hypot(b[0] - a[0], b[1] - a[1]), **kw)
_qy = math.radians(ALONG); _qr = np.array([math.cos(_qy), -math.sin(_qy)])
add("quay", "The Quay", *C(0, 3.0), ALONG, 7.0, 64.0, level=QUAY, blend=1.2, side=float(np.sign(np.dot(_qr, -_N))))   # side: which of its own sides (+x or -x) faces the water
span("breakwater", "The West Breakwater", C(-36, 1), C(-40, -46), 6.0, level=QUAY, blend=1.2)
span("breakwater", "The West Breakwater Head", C(-40, -43), C(-8, -58), 6.0, level=QUAY, blend=1.2)
add("lighthouse", "The Lighthouse", *C(-5, -60), face(*C(-5, -60), *C(-40, -43)), 6.0, 6.0, level=QUAY, blend=1.2)   # its door looks back along the breakwater
span("breakwater", "The East Breakwater", C(36, 1), C(32, -38), 6.0, level=QUAY, blend=1.2)
add("ship", "The Carrack of Tarshish", *C(-29, -24), OUT, 8.0, 26.0, rig="carrack")
add("ship", "The Dhow of Sheba", *C(-18, -45), (ALONG + 16) % 360, 6.0, 18.0, rig="dhow")
add("ship", "The Longship of the North Isles", *C(-17, -5.2), ALONG, 5.0, 20.0, rig="longship", flag="sm:lh:lit")
add("ship", "The Junk of Sinim", *C(25.5, -22), OUT, 7.0, 22.0, rig="junk", flag="sm:lh:lit")
for i, (s_, d_, y_) in enumerate([(4, -14, 30), (12, -26, 80), (-3, -28, 140), (12, -12, 200)]):
    add("boat", f"Fishing Boat {i + 1}", *C(s_, d_), (OUT + y_) % 360, 2.4, 6.5)
add("boat", "Your Boat", *C(10, -4.5), ALONG, 2.2, 5.5, yours=True)
add("crane", "The Treadwheel Crane", *C(-26, 4.5), OUT, 4.0, 4.0)
add("barrels", "Cargo", *C(-19, 4.5), 30, 1.6, 1.6)
add("barrels", "Cargo", *C(-31, 5.0), 70, 1.6, 1.6)
add("market", "The Fish Market", *C(-4, 15), OUT, 13.0, 7.0, level=QUAY, resident="The fishmonger",
    lines=["Caught fresh this morning!", "Herring, mackerel, a crab the size of your shield. The sea gives, knight."])
add("cottage", "The Chandlery", *C(16, 17), OUT, 6.0, 4.6, style="harbour", level=QUAY + 0.6, resident="Chandler Silas",
    lines=["Rope, pitch, hooks and lamp-oil. Everything a boat needs but courage.", "Your boat’s the little one with the blue thwart, moored by the steps. Harbourmaster Bart had her brought round."])
add("cottage", "The Harbourmaster's House", *C(32, 18), OUT, 6.0, 4.6, style="harbour", level=QUAY + 0.8)

# --- the Salty Anchor at the head of Harbour Street ---
add("inn", "The Salty Anchor", *C(-26, 30), OUT, 9.0, 6.6, level=QUAY + 2.5, folk=[
    dict(name="The innkeeper", look="peasant", at="bar", lines=["Best chowder on the coast. Rest easy.", "Ships’ crews off the Tarshish boat in the corner. Don’t play dice with them."]),
    dict(name="A patron", look="peasant", at="table", lines=["Chowder first. Questions later."]),
    dict(name="A guest off the ships", look="peasant", at="guest", lines=["Sailed in at dawn. This coast sings, doesn't it?"]),
    dict(name="A hooded stranger", look="elder", at="corner", lines=["…", "Work for a blade like yours, if you have the stomach. Not tonight."]),
])

# --- along the shore to the south-east: the smokehouse and racks, the net lofts, the boatyard and its slip ---
add("cottage", "The Smokehouse", *C(52, 17), OUT, 5.0, 4.6, style="tar", smoke=True, level=QUAY + 0.8)
add("racks", "Drying Racks", *C(60, 3), OUT, 8.0, 2.0)
for i, s_ in enumerate((66, 77, 88)):
    add("cottage", f"Net Loft {i + 1}", *C(s_, 17), OUT, 4.0, 4.6, style="tar", storeys=3, balcony=True, label="Net Loft", level=QUAY + 1.0)
add("slip", "The Boatyard Slip", *C(101, -4), OUT, 5.0, 16.0)
add("cottage", "The Boatwright's House", *SP(258, 30), face(*SP(258, 30), -31.6, -60.8), 5.5, 4.6, style="harbour")   # its door up to Rope Walk

# --- the beach, the long pier and the Strand: a boardwalk of beach houses facing the sea ---
add("pier", "The Long Pier", *SP(270, -40), SEAWARD(270), 3.4, 80.0, head=True)
add("watchtower", "The Lifeguard's Tower", *SP(276, 5), SEAWARD(276), 2.4, 2.4, level=QUAY + 0.4)
STRAND = [(273, "The Surf Shack"), (280, "The Lifeguard's House"), (287, "Old Peter's Cottage"), (294, "The Shell-seller's House"), (301, "Rhoda and Jonah's House")]
for a_, nm in STRAND:
    add("cottage", nm, *SP(a_, 26), SEAWARD(a_), 5.5, 4.6, style="beach", level=QUAY + 1.6)
bw = [SP(a_, 15) for a_ in range(268, 306, 3)]
for k, (p0, p1) in enumerate(zip(bw[:-1], bw[1:])):
    add("boardwalk", f"The Strand {k + 1}", (p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2, face(*p0, *p1), 3.0, math.hypot(p1[0] - p0[0], p1[1] - p0[1]) + 0.4, label="The Strand" if k == 5 else "")

# --- Harbour Street: down the slope from the square to the quay, homes either side facing it ---
HS0, HS1 = np.array(SQ(-2, 12.5)), np.array(C(-8, 8))
_hu = (HS1 - HS0) / np.linalg.norm(HS1 - HS0); _hr = np.array([_hu[1], -_hu[0]]); _HL = float(np.linalg.norm(HS1 - HS0))
def STREET(t, side, off):
    """a point t of the way down Harbour Street, off metres to its right (side 1) or left (-1), and the yaw facing back to it"""
    p = HS0 + _hu * _HL * t + _hr * side * off
    return round(float(p[0]), 2), round(float(p[1]), 2), face(float(p[0]), float(p[1]), *(HS0 + _hu * _HL * t))
HOUSES = [("The Pilot's House", 0.17, 1), ("Fisher's Cottage", 0.34, 1), ("The Sailmaker's Cottage", 0.51, 1),
          ("Netmender's Hut", 0.14, -1), ("The Salter's House", 0.31, -1), ("The Cooper's House", 0.60, -1)]
for nm, t, side in HOUSES:
    x_, z_, y_ = STREET(t, side, 10.5)   # porches 3.6 m deep: a 4 m lane between them
    add("cottage", nm, x_, z_, y_, 5.5, 4.6, style="harbour")
add("cottage", "The Widow's House", -52.0, 8.0, 120.0, 5.5, 4.6, style="harbour")
# Rope Walk: off Harbour Street across the slope, past the rope-maker's and the fishwife's, down to the boatwright and the beach
_U2, _N2 = np.array(_U), np.array(_N)
RW0 = HS0 + _hu * _HL * 0.435
def ROPE(a, off): p = RW0 + _U2 * a + _N2 * off; return round(float(p[0]), 2), round(float(p[1]), 2)
add("cottage", "The Rope-maker's House", *ROPE(23, -10.2), (OUT + 180) % 360, 5.5, 4.6, style="harbour")
add("cottage", "The Fishwife's House", *ROPE(37, -10.2), (OUT + 180) % 360, 5.5, 4.6, style="harbour")
add("cottage", "The Crabber's Cottage", *ROPE(30, 10.2), OUT, 5.5, 4.6, style="harbour")
# Chapel Lane: from the square's top corner up to the chapel green and the chapel door; the sexton's cottage by the green
add("well", "The Chapel Fountain", 24.0, 3.0, 245, 2.6, 2.6)
add("stall", "The Candle Stall", 16.0, -1.0, 20, 3.0, 2.0)
add("cottage", "The Sexton's Cottage", 20.0, 36.0, 150, 5.5, 4.6, style="harbour")   # across the Ironhold road from the green

# --- the Gull Head: the headland of rock west of the harbour, the grotto in it (by boat only) ---
gh = SP(172, -26)
add("grotto", "The Gull Head", gh[0], gh[1], SEAWARD(172) + 200, 26.0, 30.0, label="THE GULL HEAD",
    lines=["The Gull Head: a fist of black rock in the sea, white with birds. Under it an arch goes in, and the swell runs in after it.",
           "There is no path round the Head. You go by boat, or you don’t go."])

# --- lanes ---
DOOR = lambda n, o=None: v.door(n, o)
v.LANES = [
    [SQ(0, -12.5), (6, 4), (16, 7.5), DOOR("Saltmere Chapel", 1.0)],                     # Chapel Lane, up to the green and the chapel door
    [(16, 7.5), (24, 22), v.door("The Sexton's Cottage", 1.2)],
    [C(-24, 8), C(-10, 8.5), C(20, 8.5), C(45, 9), C(70, 8.5), C(95, 9), C(104, 10), SP(268, 14)],     # the shore lane, along the quay to the beach
    [[float(c) for c in RW0], ROPE(18, 0), ROPE(34, 0), v.door("The Boatwright's House", 1.4)],   # Rope Walk
    [SQ(14, 0), (-40, 6), v.door("The Widow's House", 1.2)],                            # out west past the widow's
    [[float(c) for c in HS0], [float(c) for c in HS1]],                                   # Harbour Street
]
# --- folk ---
v.folk("Fishwife Leah", "peasantF", "The Fish Market", near=C(-4, 8), face_to=C(-4, -10), lines=[
    "At the turn of the tide there’s a bell from under the Gull Head. Small, like a ship’s bell. Clear as you like across the harbour.",
    "There is no bell in there, knight. There never was."],
    after=["The bell under the Gull Head still rings at the turn of the tide. But it’s the brothers ringing it now, and it sounds glad."])
v.folk("Fisherman Abner", "peasant", "The Quay", near=C(-10, 3.5), face_to=SP(172, -26), lines=[
    "When a Saltmere man died, we rowed him out to the Gull Head at slack water and in under the arch to the landing. The brothers met us there and carried him down the sea-stair.",
    "There’s no path round the Head. Never was. You go by boat, or you don’t go.",
    "Nobody has rowed in since the dark came. Nobody will."],
    after=["They rowed old Mattan in under the Gull Head last week, the way it was done. The brothers met us on the landing. First time since the dark."])
v.folk("Tobit", "child", "The Quay", near=C(6, 2.5), face_to=C(6, -20), lines=[
    "Jonah rowed his uncle’s skiff in under the Gull Head after crabs! He says there’s a landing in there with steps going down into the rock.",
    "Rhoda boxed his ears. I’d have gone with him."],
    after=["Jonah says you came down the steps with a lamp and brought him home. Is it true you rang the tide out?"])
v.folk("Harbourmaster Bart", "soldier", "The Quay", near=C(12, 3.5), face_to=C(10, -4.5), work=True, lines=[
    "Your boat, knight? The little one with the blue thwart, by the steps. If you’ve left her somewhere you can’t walk to, say the word and the harbour lads will row her round.",
    "Tide-book says slack water at noon. That’s when you’d row for the Gull Head — if you were fool enough."])
v.folk("Surfer Zeb", "peasant", "The Long Pier", near=SP(272, 6), face_to=SP(272, -30), lines=["Paddle out past the shallows by the pier and wait for the set. The third wave’s always the best."])
v.folk("Old Peter", "elder", "Old Peter's Cottage", near=SP(284, 10), face_to=SP(284, -20), lines=[
    "The Lord walked on water, son. I just try to stand on it a little longer each day.",
    "Forty years I wore the armour. Now the tide does my sparring.", "Every wave ends on the shore, lad. Ride it anyway — that is faith."])
# the givers of the sea-caves' other two errands (the browser's side quests): Rhoda on the Strand by her house, Brother
# Andrew at the chapel door
v.folk("Rhoda", "peasantF", "Rhoda and Jonah's House", near=SP(299, 9), face_to=SP(299, -20), lines=[
    "Jonah will climb anything. I tell him the sea doesn't care how good a climber you are."],
    after=["Jonah's grounded till spring. He's carving you something. It's meant to be a boat."])
v.folk("Brother Andrew", "brother", "Saltmere Chapel", near=(37.0, 13.0), face_to=(50, 22), lines=[
    "I keep the founder's ledgers now, what's left of them. Every page has a gap where his seal should be."],
    after=["The seal's back on the ledger-desk. I stamp nothing with it. I only like to see it there."])
v.folk("An old sailor", "elder", "The Salty Anchor", near=C(-14, 22), face_to=C(-14, 0), lines=["Sailed these waters thirty years, I have.", "Lighthouse keeper lights her at dusk. Forty steps up and round. My knees did it once."])
v.folk("A boy with a board", "child", "The Surf Shack", near=SP(274, 8), face_to=SP(274, -20), lines=["One day I’ll surf the big swells out there!"])
# --- the lighthouse: dark since the autumn storms; the keeper's errand (oil, a wick, a flint) lights it, and then the ships
#     from the far lands come in (browser V373) ---
LH = v.get("The Lighthouse")
v.folk("The lighthouse keeper", "elder", "The Lighthouse", near=v.local(LH, -0.9, -0.6), face_to=v.local(LH, 0, 3), work=True,
       lines=["Forty-one steps to the lamp. I count them every night.", "“Let your light so shine before men.” My father carved it on the lamp-house door."],
       talk=[dict(need=["sm:lh:lit"], lines=["Look at her shine. Ships will find us again: from Tarshish, from Sinim, from Sheba and the North.",
                                              "“Let your light so shine before men, that they may see your good works, and glorify your Father which is in heaven.” (Matthew 5:16)",
                                              "Go up any time you like. The view from the gallery is the best in Saltmere."]),
             dict(need=["!sm:lh:asked"], set="sm:lh:asked", toast="For the lighthouse: lamp oil from the fishwife at the market, a wick from the Chandlery, a flint from the boatwright's yard.",
                  journal="Saltmere's lighthouse has been dark since the autumn storms. The keeper needs lamp oil (the fishwife at the market), a wick (the Chandlery) and a flint (the boatwright's yard) to light it again.",
                  lines=["She's been dark since the autumn storms. The oil ran out, the wick burnt through, and my flint went over the rail into the sea.",
                         "Without the light no ship from abroad will risk our harbour, and the fishing boats come home blind.",
                         "Bring me lamp oil, a new wick and a flint, and we'll light her together. Would you do that for us?"]),
             dict(need=["sm:lh:oil", "sm:lh:wick", "sm:lh:flint"], lines=["You have it all! Up the stair with you: fill the lamp, trim the wick, strike the flint.", "Two and a half turns. Mind your head on the hatch."]),
             dict(need=[], lines=["Lamp oil from the fishwife at the market, a wick from the Chandlery, a flint from the boatwright's yard by the slip.",
                                   "“Thy word is a lamp unto my feet, and a light unto my path.” (Psalm 119:105)"])])
v.folk("A fishwife", "peasantF", "The Fish Market", near=C(4, 9.5), face_to=C(4, -10),
       lines=["Fresh this morning: herring, mackerel, a fine cod. Eat it today, it won't keep.", "Simon, Andrew, James and John: fishermen all, before they were called. Our trade's in good company."],
       talk=[dict(need=["sm:lh:asked", "!sm:lh:oil", "!sm:lh:lit"], set="sm:lh:oil", cost=10, toast="Lamp oil for the lighthouse.  -10 gold",
                  lines=["For the lighthouse? Then it's the good oil, clear as honey, from this morning's cod. Ten gold, and God bless the keeper."])])
v.get("The Chandlery").pop("resident"); v.get("The Chandlery").pop("lines")
v.folk("Chandler Silas", "peasant", "The Chandlery", near=v.local(v.get("The Chandlery"), 3.2, 6.6), face_to=v.local(v.get("The Chandlery"), 3.2, 12),
       lines=["Rope, pitch, hooks and lamp-oil. Everything a boat needs but courage.", "Your boat's the little one with the blue thwart, moored by the steps. Harbourmaster Bart had her brought round."],
       talk=[dict(need=["sm:lh:asked", "!sm:lh:wick", "!sm:lh:lit"], set="sm:lh:wick", cost=5, toast="A lamp wick for the lighthouse.  -5 gold",
                  lines=["A lighthouse wick: the broad flat kind, woven cotton. I've kept one by for when the keeper came asking. Five gold."])])
v.folk("The boatwright's lad", "child", "The Boatyard Slip", near=v.local(v.get("The Boatyard Slip"), 3.2, 9.5), face_to=v.local(v.get("The Boatyard Slip"), 0, 0), work=True,
       lines=["She'll be the finest smack in Saltmere when she's planked. Oak keel, larch strakes.", "Master Ebed says Noah had the plans given him. We work from his father's."],
       talk=[dict(need=["sm:lh:asked", "!sm:lh:flint", "!sm:lh:lit"], set="sm:lh:flint", toast="A flint and steel for the lighthouse.",
                  lines=["A flint and a steel, for the light? Master Ebed keeps a spare in the tool chest. Take them and welcome. He won't take a coin for that, and nor will I."])])

# --- the ships' merchants, aboard (on deck: 1.6 m over the sea), and the gangplanks down to their berths ---
DECK = SEA + 1.6
def aboard(ship, lz=0.0, lx=0.0): b = v.get(ship); p = v.local(b, lx, lz); return p, round(DECK - v.ground(*p), 2)
for nm, look, ship, lines, flag in [
    ("Merchant Elishah of Tarshish", "peasant", "The Carrack of Tarshish", ["Silver, iron, tin and lead: Tarshish trades in all of it. And we carry back your herring, God help us.",
        "“They that go down to the sea in ships, that do business in great waters; these see the works of the LORD.” (Psalm 107:23-24)"], None),
    ("Merchant Sabtah of Sheba", "elder", "The Dhow of Sheba", ["Frankincense, gold, and spices you have no names for. Smell that.",
        "“The kings of Sheba and Seba shall offer gifts.” (Psalm 72:10) We still carry the same cargo the old queens did."], None),
    ("A trader of Sinim", "peasant", "The Junk of Sinim", ["From the far east: tea, silk and fine porcelain, a year's sailing.",
        "“Behold, these shall come from far… and these from the land of Sinim.” (Isaiah 49:12) I like to think it was written of us.", "We saw your light from far out. A lighthouse is a kindness to strangers."], "sm:lh:lit"),
    ("A seafarer of the North Isles", "soldier", "The Longship of the North Isles", ["We row when the wind fails. My arms are thicker than your mast.",
        "We trade walrus ivory and furs for your salt and grain. Cold seas make good friends of warm harbours."], "sm:lh:lit")]:
    p, dk = aboard(ship, lz=-2.0)
    f_ = v.folk(nm, look, ship, lines, near=p, face_to=v.local(v.get(ship), 0, 8), work=True, deck=dk)
    if flag: f_["flag"] = flag
# Jude fishes off the T-head at the end of the long pier (its deck 2.09 m over the sea)
_pier = v.get("The Long Pier"); _jp = v.local(_pier, 3.0, _pier["d"] / 2 + 3.4)
v.folk("Pier-fisher Jude", "elder", "The Long Pier", ["Fish bite best off the end of the pier at the turn of the tide. I've been out here forty years, give or take a storm."],
       near=_jp, face_to=v.local(_pier, 3.0, _pier["d"] / 2 + 20), work=True, deck=round(SEA + 2.09 - v.ground(*_jp), 2))
BERTHS = [b for b in v.B if b["kind"] in ("quay", "breakwater")]
def on_berth(x, z):
    for b in BERTHS:
        a_ = math.radians(b["yaw"]); dx, dz = x - b["x"], z - b["z"]
        lx = dx * math.cos(a_) - dz * math.sin(a_); lz = dx * math.sin(a_) + dz * math.cos(a_)
        if abs(lx) <= b["w"] / 2 and abs(lz) <= b["d"] / 2: return b
    return None
for b in [b for b in v.B if b["kind"] == "ship"]:
    best = None
    for side in (1, -1):
        for k in range(0, 33):
            L = k * 0.25; p = v.local(b, side * (b["w"] / 2 + L + 0.2), 0)
            if on_berth(*p):
                if best is None or L < best[1]: best = (side, L)
                break
    if best: b["gang"] = [best[0], round(max(best[1] + 0.6, 1.2), 2), round(QUAY, 2)]
    else: v.problems.append(f"{b['name']} has no berth within 8 m for a gangplank")

# --- inside the homes (the browser's interiors), and one thing worth a look ---
def home(name, id_, trade, bedrooms, folk, find_at=None, kind=None, who=None, lines=None, journal=None, give=""):
    b = v.get(name)
    b["home"] = dict(id=id_, trade=trade, bedrooms=bedrooms, folk=folk)
    if kind: b["home"]["find"] = dict(kind=kind, who=who, lines=lines, journal=journal, give=give, at=find_at)
home("Fisher's Cottage", "sm_home1", "sailor", ["double", "twin"], [dict(name="Old Fisher", look="elder", at="hearth", lines=["The sea gives, the sea takes.", "My boys are out on the boats. I mend the pots and watch the weather."])],
     "table", "net", "A folded net with a float tied to it", [
     "A fishing net, folded neat, one cork float tied off on its own with red thread.",
     "Burned into the float: “Cast the net on the right side of the ship, and ye shall find.” — John 21:6"],
     "The Old Fisher of Saltmere keeps a float tied off on his net with John 21:6: “Cast the net on the right side of the ship, and ye shall find.”")
home("Netmender's Hut", "sm_home2", "weaver", ["single"], [dict(name="The netmender", look="peasantF", at="trade", lines=["A torn net catches nothing. Patience.", "Every knot I tie, I say a name. The whole harbour’s in these nets."])],
     "trade", "net", "A net needle and twine", [
     "A wooden netting needle wound with tarred twine, and a half-mended net across the frame.",
     "Cut on the needle: “Follow me, and I will make you fishers of men.” — Matthew 4:19"],
     "Saltmere’s netmender cuts Matthew 4:19 on her netting needle: “Follow me, and I will make you fishers of men.”")
home("The Harbourmaster's House", "sm_harbour", "watch", ["double", "study"], [dict(name="The harbourmaster's wife", look="peasantF", at="hearth", lines=["He keeps the tide-book on the kitchen table. I keep the kettle on it."])],
     "table", "book", "The tide-book", [
     "A thick book of tides in Bart’s square hand, slack water marked for every day of the year. On the first page:",
     "“He gathereth the waters of the sea together as an heap.” — Psalm 33:7"],
     "Harbourmaster Bart of Saltmere keeps the tide-book, Psalm 33:7 on its first page: “He gathereth the waters of the sea together.”")
home("The Sailmaker's Cottage", "sm_home9", "weaver", ["double"], [dict(name="Sailmaker Tabitha", look="peasantF", at="trade", lines=["A good sail is a prayer you can see. Well. That’s what my mother said."])],
     "trade", "cloth", "A sail on the floor", [
     "A new sail spread across the floor, half its seams sewn, a palm-thimble left on it.",
     "Stitched into the corner patch: “The wind bloweth where it listeth.” — John 3:8"],
     "Sailmaker Tabitha of Saltmere stitches John 3:8 into every sail’s corner patch: “The wind bloweth where it listeth.”")
home("The Cooper's House", "sm_home10", "cooper", ["double", "single"], [dict(name="Cooper Hiram", look="peasant", at="trade", lines=["Herring barrels. Ten thousand of them, give or take. I stopped counting. The General never did."])])
home("The Boatwright's House", "sm_home8", "carpenter", ["double", "single"], [dict(name="Boatwright Ebed", look="peasant", at="trade", lines=["Oak for the keel, larch for the planks, and patience for the rest."])],
     "trade", "boat", "A model of a boat", [
     "A model boat on the bench, every rib in place, the planking half on so you can see inside her.",
     "Painted along her keel: “Make thee an ark of gopher wood.” — Genesis 6:14"],
     "Boatwright Ebed of Saltmere models every boat before he builds it, and paints Genesis 6:14 along the model’s keel: “Make thee an ark.”")
home("The Surf Shack", "sm_home3", "sailor", ["twin"], [dict(name="Surfer Asa", look="peasant", at="hearth", lines=["The swell comes in off the deep water and stands up on the bar by the pier. Best wave in the realm. Ask anyone."])])
home("The Lifeguard's House", "sm_home4", "watch", ["single", "single"], [dict(name="Lifeguard Mara", look="peasantF", at="table", lines=["I watch the water from the tower all day. Kids, crabbers, fools on boards. I have not lost one yet."])],
     "right", "rope", "A coiled rescue line", [
     "A rescue line coiled on its peg, a cork ring on the end, ready.",
     "On the ring: “He drew me out of many waters.” — Psalm 18:16"],
     "Lifeguard Mara keeps a rescue line ready with Psalm 18:16 on its ring: “He drew me out of many waters.”")
home("Old Peter's Cottage", "sm_home5", "sailor", ["double"], [dict(name="Old Peter's grandson", look="child", at="hearth", lines=["Grandpa talks to Grandma Dorcas every night. She’s been gone fifteen years."])],
     "chest", "book", "Old Peter’s sword, and a letter", [
     "An old soldier’s sword wrapped in sailcloth in the chest, and on it a letter in a woman’s hand, read soft.",
     "“Lord, if it be thou, bid me come unto thee on the water.” — Matthew 14:28. Underneath: “You always did jump in first. — D.”"],
     "Old Peter of Saltmere keeps his sword in the chest with his wife Dorcas’s letter: Matthew 14:28, “bid me come unto thee on the water.”")
home("The Shell-seller's House", "sm_home6", "family", ["double", "twin"], [dict(name="Shell-seller Joanna", look="peasantF", at="table", lines=["Every shell on this beach was a house once. Something lived in it. I think about that."])])
home("Rhoda and Jonah's House", "sm_home7", "family", ["double", "twin"], [dict(name="Their aunt", look="peasantF", at="hearth", lines=["Jonah will climb anything. Rhoda worries enough for both of them."])])
for nm, who, said in [
    ("The Pilot's House", "Pilot Jethro", ["I take the big ships in over the bar. Their captains trust nobody else, and they're right not to.", "Keep the light in your eye and the bar under your keel. That's all piloting is. That, and forty years."]),
    ("The Crabber's Cottage", "Crabber Shem", ["Pots out at dawn, in at dusk. A crab walks sideways and still gets where it's going. So do I."]),
    ("The Salter's House", "Salter Huldah", ["Salt from the pans out on the lagoon flats. A herring without salt is a herring for a day.", "“Ye are the salt of the earth.” My mother said it was the finest thing ever said about a trade."]),
    ("The Rope-maker's House", "Ropemaker Elkanah", ["Three strands, laid up tight. “A threefold cord is not quickly broken.” It's carved over my door.", "This lane was a rope walk once, the whole length of it. You can still see the posts."]),
    ("The Fishwife's House", "Leah's mother", ["Leah's down at the market. She'll talk your ear off about that bell. She's not wrong, mind."]),
    ("The Sexton's Cottage", "The old sexton", ["I sweep the chapel steps every morning and keep the churchyard. Most of Saltmere lies in the sea-caves, but a few of us like to lie where we can see the harbour."])]:
    v.get(nm).update(resident=who, lines=said)
v.get("The Smokehouse").update(resident="The smoker", lines=["Oak chips and patience. Three days, and a herring becomes a kipper. Don’t ask me how. Don’t open the door."])
v.get("The Widow's House").update(resident="Widow Naamah", lines=["My man went out under the Gull Head with old Mattan’s father, forty years since, and came home. That’s the right way round."])
for i in (1, 2, 3): v.get(f"Net Loft {i}").update(resident="A net-hand", lines=["Nets up here to dry, out of the rats’ reach. Mind the hatch."])

# --- the chapel and its general (chapter 3: General Caleb) ---
v.extra["chapel"] = dict(index=v.chapel["index"], general=v.chapel["general"], door=[
    "The doors are barred from within. Salt water seeps out from under them, though the chapel stands high and dry.",
    "Someone on the quay may know another way down."],
    lines=["You came in under the Gull Head and up the sea-stair. I heard the bell — it was mine, knight. I rang it every tide and called it duty.",
           "The tide took my faith out and your blade brought it home. I owe you my mornings."])
HINT = {"Fishwife Leah": "The chapel’s barred and it weeps salt water. Ask Fisherman Abner on the quay about the Gull Head — he rowed the dead in, in his day."}
for f_ in v.FOLK:
    if f_["name"] in HINT: f_["lines"] = [HINT[f_["name"]]] + f_["lines"]

# --- the land: the town steps down from the height to the shore; every building on its own level ground ---
# Saltmere is a harbour town on a slope, not a field: the ground rises with the distance from the sea's edge, from the
# quay's level along the water (and the beach's along the Strand) up through the terraces of Harbour Street to the square on
# the height, and on to the downs behind. Over the lagoon the land ends in a steep bank: the chapel stands on its bluff.
v.coast = dict(sea_point=[-160.0, -160.0], radius=175.0, blend=45.0, bank=1.7, bank_foot=0.8,
               profile=[[0, SEA + 1.6], [16, SEA + 2.0], [28, SEA + 3.0], [45, SEA + 5.8], [65, SEA + 8.6], [85, SEA + 11.0],
                        [100, SEA + 12.0], [125, SEA + 13.4], [165, SEA + 16.0], [230, SEA + 20.0], [320, SEA + 25.0]])
v.relief = []
v.plant("Pine", 10, 40, 100, test=lambda x, z: x < -40 and z > 10)
v.plant("Shrub", 12, 30, 100, test=lambda x, z: v.ground(x, z) > SEA + 2)
v.check(plot=125, far={k: 260 for k in ("grotto", "lighthouse", "breakwater", "ship", "boat", "pier", "slip", "boardwalk", "quay", "racks", "watchtower", "crane", "barrels", "cottage", "market", "inn")})
# deep water round the Gull Head, so it is a boat's place, not a wade (the generator digs it after the lanes)
v.trenches = [dict(name="Deep water round the Gull Head", points=[gh[0], gh[1], gh[0] + 1.0, gh[1]], depth=4.0, half=30.0)]
# the harbour basin, dredged: the beach shelved in at a hand's depth; the ships draw more than that (and the boats float off)
v.trenches += [dict(name="The basin by the quay", points=[*C(-30, -8.5), *C(28, -8.5)], depth=3.6, half=9.0),
               dict(name="The basin", points=[*C(-28, -26), *C(26, -26)], depth=3.6, half=15.0),
               dict(name="The harbour mouth", points=[*C(4, -30), *C(10, -60)], depth=3.6, half=14.0)]
v.write()
