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
add("quay", "The Quay", *C(0, 3.0), ALONG, 7.0, 64.0, level=QUAY, side=float(np.sign(np.dot(_qr, -_N))))   # side: which of its own sides (+x or -x) faces the water
span("breakwater", "The West Breakwater", C(-36, 1), C(-40, -46), 6.0, level=QUAY)
span("breakwater", "The West Breakwater Head", C(-40, -43), C(-8, -58), 6.0, level=QUAY)
add("lighthouse", "The Lighthouse", *C(-5, -60), 0, 6.0, 6.0, level=QUAY)
span("breakwater", "The East Breakwater", C(36, 1), C(32, -38), 6.0, level=QUAY)
add("ship", "The Carrack of Tarshish", *C(-29, -24), OUT, 8.0, 26.0, rig="carrack")
add("ship", "The Dhow of Sheba", *C(-18, -45), (ALONG + 16) % 360, 6.0, 18.0, rig="dhow")
for i, (s_, d_, y_) in enumerate([(4, -14, 30), (14, -24, 80), (-3, -28, 140), (22, -10, 200)]):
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
    add("cottage", f"Net Loft {i + 1}", *C(s_, 17), OUT, 4.0, 4.6, style="tar", storeys=3, label="Net Loft", level=QUAY + 1.0)
add("slip", "The Boatyard Slip", *C(101, -4), OUT, 5.0, 16.0)
add("cottage", "The Boatwright's House", *SP(258, 30), SEAWARD(258), 5.5, 4.6, style="harbour")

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
for nm, t, side in [("Fisher's Cottage", 0.24, 1), ("Netmender's Hut", 0.26, -1), ("The Sailmaker's Cottage", 0.50, 1), ("The Cooper's House", 0.56, -1), ("The Widow's House", 0.0, 0)]:
    x_, z_, y_ = STREET(t, side, 11.5) if side else (-52.0, 8.0, 120.0)
    add("cottage", nm, x_, z_, y_, 5.5, 4.6, style="harbour")

# --- the Gull Head: the headland of rock west of the harbour, the grotto in it (by boat only) ---
gh = SP(172, -26)
add("grotto", "The Gull Head", gh[0], gh[1], SEAWARD(172) + 200, 26.0, 30.0, label="THE GULL HEAD",
    lines=["The Gull Head: a fist of black rock in the sea, white with birds. Under it an arch goes in, and the swell runs in after it.",
           "There is no path round the Head. You go by boat, or you don’t go."])

# --- lanes ---
DOOR = lambda n, o=None: v.door(n, o)
v.LANES = [
    [SQ(14, 0), (20, 8), DOOR("Saltmere Chapel", 1.0)],                                  # up to the chapel on its bluff
    [C(-24, 8), C(-10, 8.5), C(20, 8.5), C(45, 9), C(70, 8.5), C(95, 9), C(104, 10), SP(268, 14)],     # the shore lane, along the quay to the beach
    [v.door("The Boatwright's House", 1.2), SP(258, 12)],
    [SQ(-14, 0), (-40, 6), v.door("The Widow's House", 1.2)],                           # out west past the widow's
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
v.folk("An old sailor", "elder", "The Salty Anchor", near=C(-14, 22), face_to=C(-14, 0), lines=["Sailed these waters thirty years, I have.", "Lighthouse keeper lights her at dusk. Forty steps up and round. My knees did it once."])
v.folk("A boy with a board", "child", "The Surf Shack", near=SP(274, 8), face_to=SP(274, -20), lines=["One day I’ll surf the big swells out there!"])
v.folk("The lighthouse keeper", "peasant", "The Lighthouse", near=C(-9, -56), face_to=C(-5, -80), work=True, lines=["Forty-one steps to the lamp. I count them every night.", "“Let your light so shine before men.” My father carved it on the lamp-house door. It's the only sermon a lighthouse knows."])

v.folk("Merchant Elishah of Tarshish", "peasant", "The West Breakwater", near=C(-37.5, -22), face_to=C(-29, -24), work=True, lines=[
    "Silver, iron, tin and lead — Tarshish trades in all of it. And we carry back your herring, God help us.",
    "Your Jonah tried to sail with us once, the old stories say. We had a bad crossing."])
v.folk("Merchant Sabtah of Sheba", "elder", "The West Breakwater Head", near=C(-20, -51), face_to=C(-18, -45), work=True, lines=[
    "Frankincense, gold, and spices you have no names for. Smell that.", "A queen of ours came north once to test a wise king with hard questions. She went home amazed."])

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
v.relief = [dict(kind="hill", x=50.0, z=22.0, r=20.0, h=1.5)]
v.plant("Pine", 10, 40, 100, test=lambda x, z: x < -40 and z > 10)
v.plant("Shrub", 12, 30, 100, test=lambda x, z: v.ground(x, z) > SEA + 2)
v.check(plot=125, far={k: 260 for k in ("grotto", "lighthouse", "breakwater", "ship", "boat", "pier", "slip", "boardwalk", "quay", "racks", "watchtower", "crane", "barrels", "cottage", "market", "inn")})
# deep water round the Gull Head, so it is a boat's place, not a wade (the generator digs it after the lanes)
v.trenches = [dict(name="Deep water round the Gull Head", points=[gh[0], gh[1], gh[0] + 1.0, gh[1]], depth=4.0, half=30.0)]
v.write()
