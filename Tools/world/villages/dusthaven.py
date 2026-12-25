"""Dusthaven for the new world: the caravan city at the edge of the sand, walled (Zak, Dec 2026: "a walled bazaar market
city, the desert fortress filled with trade and goods", after the browser's V369 town and Jerusalem and Constantinople
under Christian rule).

  - the walls of golden limestone, square towers, a walk all the way round; the Spice Gate where the great road comes in
    from the north, the Caravan Gate where it goes out south to the caravanserai, the little Oasis Gate on the west;
  - the Citadel by the Oasis Gate (the Tower of David's), the captain at its door;
  - the Cardo, a street of columns from the Spice Gate down to the market square, shops behind the porticoes;
  - the market square with the dry town well in it (the way down to the cisterns), the domed Caravan Bazaar beside it;
  - the covered bazaar (the Grand Bazaar's): a vaulted street under little domes, running east up toward the chapel;
  - the Street of the Caravans under its awnings, down to the Caravan Gate;
  - the spring pool in its colonnade (Bethesda's porches) on the west; the Oasis Rest;
  - the chapel on the ridge at the east, domed (the Holy Sepulchre's, Hagia Sophia's);
  - the quarters packed with flat-roofed houses, spice tables, rug racks, jars and carts everywhere.
Run it, then build_world.py, then draw_plan.py dusthaven.
"""
import math
from vkit import Village, face, jit, poly_d

v = Village("Dusthaven", look="desert")
v.house_gap = 0.5   # a medina: the houses shoulder to shoulder
add, local = v.add, v.local
B30 = math.radians(30.0)
def road(r, side=0.0): return round(math.sin(B30) * r + math.cos(B30) * side, 2), round(math.cos(B30) * r - math.sin(B30) * side, 2)
X0, Z0 = road(38.0, -30.0); X1, Z1 = road(38.0, 30.0)
# --- the walls: golden limestone, square towers at every corner and between, the walk all the way round ---
CORNERS = [(-84, 52), (-30, 70), (80, 54), (100, 28), (102, -36), (76, -62), (10, -70), (-50, -52), (-84, -24), (-84, 52)]
WALL = [CORNERS[0]]
for (x0, z0), (x1, z1) in zip(CORNERS[:-1], CORNERS[1:]):
    n = max(1, round(math.hypot(x1 - x0, z1 - z0) / 34))
    for k in range(1, n + 1): WALL.append((round(x0 + (x1 - x0) * k / n, 2), round(z0 + (z1 - z0) * k / n, 2)))
v.WALLS.append(dict(points=[c for p in WALL for c in p], towers=list(range(len(WALL) - 1)), height=9.0))
def on_wall(i, t):   # a point on wall stretch i (between corners i and i+1), t of the way along, and the yaw out of the town
    (x0, z0), (x1, z1) = CORNERS[i], CORNERS[i + 1]
    x, z = x0 + (x1 - x0) * t, z0 + (z1 - z0) * t
    dx, dz = x1 - x0, z1 - z0; L = math.hypot(dx, dz); nx, nz = dz / L, -dx / L   # the right-hand normal; outward if it points away from the middle
    if nx * x + nz * z < 0: nx, nz = -nx, -nz
    return round(x, 2), round(z, 2), round(math.degrees(math.atan2(nx, nz)) % 360, 1)
gx, gz, gy = on_wall(1, (35 + 30) / 110)
add("gate", "The Spice Gate", gx, gz, gy, 6.0, 5.0)
gx, gz, gy = on_wall(6, (10 + 20.5) / 60)
add("gate", "The Caravan Gate", gx, gz, gy, 6.0, 5.0)
gx, gz, gy = on_wall(8, (20 + 24) / 76)
add("gate", "The Oasis Gate", gx, gz, gy, 2.6, 3.0, small=True)

# --- the market square and the dry well (the way down into the cisterns) ---
v.square = dict(x=6.0, z=-2.0, w=30.0, d=26.0, yaw=90.0)
S = v.square
add("well", "The Old Town Well", 6.0, -2.0, 0, 2.6, 2.6, dry=True, lines=[
    "The old town well, dry since the night the chapel was barred. A rope ladder is pegged to its lip and hangs down into the dark.",
    "Cool air breathes up out of it, and the smell of deep stone. Far down, something glints."])
for i, (x_, z_) in enumerate([(-8, 9), (0, 9), (14, 9), (-8, -13), (0, -13), (14, -13)]):
    add("stall", f"Market Stall {i + 1}", x_, z_, 180 if z_ > 0 else 0, 3.4, 2.2)
add("board", "The Notice Board", -6.0, 3.0, 90, 1.8, 0.3)
for i, z_ in enumerate((-13.5, 9.5)):
    add("banner", f"Square Banner {i + 1}", 21.0, z_, 270, 0.4, 0.4)
add("spices", "The Spice Table", 26.0, -4.0, 270, 2.6, 1.0)
add("rugrack", "The Rug Rack", -14.0, 8.0, 90, 3.6, 0.6)

# --- the Caravan Bazaar, a domed hall on the square's east side ---
add("bazaar", "The Caravan Bazaar", 38.0, 8.0, 270, 14.0, 11.0, resident="The caravan master",
    lines=["Goods from across the dunes, and from over the sea beyond them!", "Silks, spices, secrets: the bazaar has all. The secrets cost extra."])

# --- the Cardo: a street of columns from the Spice Gate down to the square, along the great road ---
cx_, cz_ = road(38.0)
add("cardo", "The Cardo", cx_, cz_, 30.0, 16.0, 34.0, cuts=[0.0])
# --- the Street of the Caravans: awnings down the road to the Caravan Gate ---
add("souk", "The Street of the Caravans", -11.5, -38.0, 199.0, 6.0, 30.0)
# --- the covered bazaar: a vaulted street under little domes, east from the square up toward the chapel ---
add("arcade", "The Covered Bazaar", 41.0, -12.0, 90, 9.0, 32.0, cuts=[0.0])

# --- the chapel on the ridge, domed, its door looking down the bazaar street ---
add("chapel", "Dusthaven Chapel", 88.0, -8.0, 270, 8.0, 12.0, style="adobe", level=8.0)

# --- the Citadel by the Oasis Gate ---
add("citadel", "The Citadel", -68.0, 42.0, 120, 14.0, 14.0, resident="The Captain of the Citadel", lines=[
    "The Citadel holds the west gate and the water. Forty men, and the walls were built by better men than us.",
    "Since the chapel was barred the caravans come in fewer and later. Something on the road frightens the camels at night."])

# --- the spring pool in its colonnade, the palms round it, the Oasis Rest beside it ---
add("pool", "The Spring Pool", -48.0, 16.0, 0, 18.0, 12.0, porch=True)
for k in range(10):
    a_ = math.radians(k * 36 + 8); r_ = 19.0 + (k % 3) * 1.4
    add("palm", f"Date Palm {k + 1}", -48.0 + math.cos(a_) * r_ * 1.1, 16.0 + math.sin(a_) * r_ * 0.9, k * 37 % 360, 0.8, 0.8)
add("inn", "The Oasis Rest", -22.0, 44.0, 180, 8.0, 6.4, style="adobe", folk=[
    dict(name="The innkeeper", look="peasant", at="bar", lines=["Cool shade and cooler water. Rest, traveller."]),
    dict(name="A patron", look="peasant", at="table", lines=["Shade, water, and a good story: the desert's three treasures."]),
    dict(name="A guest off the caravan", look="peasant", at="guest", lines=["Crossed the dunes with the caravan. Never again. ...Until next season."]),
    dict(name="A hooded stranger", look="elder", at="corner", lines=["...", "Work for a blade like yours, if you have the stomach. Not tonight."]),
])

# --- the houses with rooms (the browser's eight), each in its quarter ---
LOOK = {"The Water-Seller's House": dict(storeys=3, hi="back", h3="E", wc=True), "The Potter's House": dict(storeys=2, hi="right", wc=True),
        "The Weaver's House": dict(storeys=1, rugs=True), "The Spice-Merchant's House": dict(storeys=3, hi="back", h3="W"),
        "The Camel-Driver's House": dict(storeys=2, hi="back", wc=True), "The Date-Grower's House": dict(storeys=1, roofTent=True),
        "The Adobe Dwelling": dict(storeys=2, hi="left", rugs=True), "The Elders' House": dict(storeys=2, hi="back", roofTent=True, wc=True)}
HOUSES = [("The Spice-Merchant's House", 52.0, 24.0, (X1, Z1), 5.0, 4.0), ("The Elders' House", 60.0, 42.0, (44.0, 30.0), 5.0, 4.0),
          ("The Weaver's House", 38.0, -26.0, (38.0, -12.0), 5.0, 4.0), ("The Potter's House", 58.0, -26.0, (58.0, -12.0), 5.0, 4.0),
          ("The Water-Seller's House", 76.0, -26.0, (74.0, -9.0), 4.4, 4.0), ("The Adobe Dwelling", -2.0, 30.0, (X0, Z0), 4.4, 4.0),
          ("The Date-Grower's House", -28.0, -12.0, (-30.0, 4.0), 4.6, 4.0), ("The Camel-Driver's House", -32.0, -32.0, (-12.0, -30.0), 5.0, 4.0)]
for nm, x_, z_, ft, w_, d_ in HOUSES:
    add("cottage", nm, x_, z_, math.degrees(math.atan2(ft[0] - x_, ft[1] - z_)) % 360, w_, d_, style="adobe", **LOOK[nm])
def court(house, side, cw, cd):
    b = v.get(house); x_, z_ = v.local(b, side * (b["w"] / 2 + cw / 2 + 1.6), 0)
    add("court", house.replace("House", "Court"), x_, z_, b["yaw"], cw, cd)
court("The Water-Seller's House", 1, 6.5, 6.0)
court("The Weaver's House", -1, 6.5, 6.0)
court("The Date-Grower's House", 1, 6.0, 5.5)
# --- lanes ---
DOOR = lambda n, o=None: v.door(n, o)
v.LANES = [
    [(X0, Z0), road(38.0, 0.0), (X1, Z1)],                                                   # the cross-street through the Cardo
    [(X1, Z1), DOOR("The Spice-Merchant's House", 1.2)],
    [(X1, Z1), (44.0, 30.0), DOOR("The Elders' House", 1.2)],
    [(X0, Z0), DOOR("The Adobe Dwelling", 1.2)],
    [(X0, Z0), (-14.0, 37.0), (-22.0, 37.0), DOOR("The Oasis Rest", 1.0)],
    [(-10.0, 4.0), (-30.0, 4.0), (-34.0, 14.0)],                                             # the square to the pool
    [(-30.0, 4.0), DOOR("The Date-Grower's House", 1.2)],
    [(-34.0, 14.0), (-36.0, 30.0), (-50.0, 34.0), DOOR("The Citadel", 1.6)],
    [(-50.0, 34.0), (-66.0, 30.0), (-74.0, 26.0), (-78.0, 21.0)],                           # out to the Oasis Gate
    [(22.0, -12.0), (41.0, -12.0), (60.0, -12.0), (74.0, -9.0), DOOR("Dusthaven Chapel", 1.0)],    # the covered bazaar, up to the chapel
    [(41.0, -12.0), DOOR("The Weaver's House", 1.2)],
    [(60.0, -12.0), DOOR("The Potter's House", 1.2)],
    [(74.0, -9.0), DOOR("The Water-Seller's House", 1.2)],
    [(-12.0, -30.0), DOOR("The Camel-Driver's House", 1.2)],
    [(-24.0, -72.0), (-36.0, -84.0)],                                                        # out of the Caravan Gate to the caravanserai
]

# --- goods everywhere: spice tables and rug racks down the streets, jars, carts at the gates ---
for i, (r_, side_, yw) in enumerate([(26.0, -6.2, 300), (44.0, 6.2, 120), (52.0, -6.2, 300)]):
    x_, z_ = road(r_, side_); add("spices", f"Spices on the Cardo {i + 1}", x_, z_, (yw + 0) % 360, 2.4, 1.0)
for i, (x_, z_, yw) in enumerate([(-17.0, -30.0, 110), (-3.0, -46.0, 290)]):
    add("rugrack", f"Rugs on the Caravan Street {i + 1}", x_, z_, yw, 3.4, 0.6)
for i, (x_, z_) in enumerate([(-7.0, -4.0), (19.5, 4.0), (-62.0, 30.0), (60.0, -12.0 + 6.5), (-34.0, 22.0)]):
    add("jugs", f"Water Jugs {i + 1}", x_, z_, i * 70, 1.2, 1.2)

# --- the quarters: packed with flat-roofed houses of one, two and three storeys, facing the streets ---
STREETS = [L for L in v.LANES]
def free(b, pad=0.5):
    cs = v.corners(b)
    if any(v.overlap(b, o, pad) for o in v.B if o["kind"] not in ("palm", "camel", "banner", "cactus")): return False
    pts = cs + [(b["x"], b["z"])]
    if v.roads and min(poly_d(x, z, R) for x, z in pts for R in v.roads) < 4.0: return False
    if min(poly_d(x, z, L) for x, z in pts for L in STREETS) < 2.6: return False
    if min(poly_d(x, z, WALL) for x, z in pts) < 5.0: return False
    if v.square and any(v.in_square(x, z) for x, z in pts): return False
    inside = sum(1 for (x0, z0), (x1, z1) in zip(WALL[:-1], WALL[1:]) if (z0 > b["z"]) != (z1 > b["z"]) and b["x"] < x0 + (b["z"] - z0) * (x1 - x0) / (z1 - z0)) % 2 == 1
    return inside
import random
rnd = random.Random(5); n_ = 0
SPOTS = []
for gx_ in range(-80, 100, 6):
    for gz_ in range(-66, 68, 6): SPOTS.append((gx_ + rnd.uniform(-1.5, 1.5), gz_ + rnd.uniform(-1.5, 1.5)))
rnd.shuffle(SPOTS)
for x_, z_ in SPOTS:
    # face the nearest street
    best = None
    for L in STREETS + v.roads:
        for (ax, az), (bx, bz) in zip(L[:-1], L[1:]):
            dx, dz = bx - ax, bz - az; LL = dx * dx + dz * dz or 1; t = max(0, min(1, ((x_ - ax) * dx + (z_ - az) * dz) / LL))
            px, pz = ax + dx * t, az + dz * t; d2 = (px - x_) ** 2 + (pz - z_) ** 2
            if best is None or d2 < best[0]: best = (d2, px, pz)
    if best is None or best[0] > 30 ** 2: continue
    yaw = math.degrees(math.atan2(best[1] - x_, best[2] - z_)) % 360
    st = 1 + (n_ % 3 if n_ % 5 else 1)
    w_, d_ = (3.8 + (n_ % 3) * 0.4), 3.5
    b = dict(kind="cottage", name=f"House {n_ + 1}", x=round(x_, 2), z=round(z_, 2), yaw=round(yaw, 1), w=round(w_ * 1.6 * 1.3, 2), d=round(d_ * 1.6 * 1.3, 2))
    if not free(b): continue
    look = dict(storeys=st, hi=["back", "left", "right"][n_ % 3] if st > 1 else "back", h3="EW"[n_ % 2], wc=(n_ % 3 == 0), rugs=(n_ % 4 == 1), roofTent=(n_ % 7 == 3))
    add("cottage", f"A House in the {'Spice' if x_ > 30 else 'Caravan' if z_ < -10 else 'Oasis' if x_ < -20 else 'Weavers'} Quarter {n_ + 1}", x_, z_, yaw, w_, d_, style="adobe", **look)
    n_ += 1
    if n_ >= 60: break
print("houses packed:", n_)


# --- outside the Caravan Gate: the caravanserai, the camels, the nomads' tent ---
add("serai", "The Caravanserai", -50.0, -96.0, 20, 26.0, 20.0)
for i, (x_, z_, y_) in enumerate([(-54, -92, 20), (-46, -100, 200), (-42, -90, 110), (-14, -80, 170), (-12, -86, 160)]):
    add("camel", f"Camel {i + 1}", x_, z_, y_, 1.0, 2.6)
add("tent", "Nomad's Tent-Home", -4.0, -86.0, 300, 6.0, 4.0, resident="A nomad", lines=["Home is wherever the tent stands.", "We stay till the caravan goes, then we go with it. The tent folds in an hour."])

# --- folk ---
v.folk("Miriam the Water-Carrier", "peasantF", "The Old Town Well", near=(9.0, 1.5), face_to=(6, -2), lines=[
    "Drop a pebble down the old well and you don’t hear it land, knight. You hear it come back up — rolled, all the way, up the stones, and out at your feet.",
    "I’ve done it three times. I won’t do it a fourth."], after=["The well’s sweet again! I let my jar down this morning and it came up full and cold."])
v.folk("Zerah the horse-dealer", "peasant", "The Caravan Gate", near=(-18.0, -72.0), face_to=(-30, -82), work=True, lines=["Desert horses, knight: they drink once and run all day. The Sand Mile will show you."])
v.folk("Hosea the Caravan-Master", "elder", "The Caravanserai", near=(-30.0, -82.0), face_to=(-44, -96), lines=[
    "Thirty years I’ve brought caravans in to Dusthaven. The well went dry the night the chapel was barred — the very night.",
    "Now at noon, with the sun straight down the shaft, there’s a glint at the bottom, like a mirror turning. And under it, singing. Hymns, knight — but the words are wrong."],
    after=["Noon in the market, and the glint’s still down the well — but the singing’s right again. The words are the old words."])
v.folk("Little Nadab", "child", "The Old Town Well", near=(3.0, -5.5), face_to=(6, -2), lines=[
    "I let our bucket down the old well on Papa’s longest rope. Something at the bottom tugged it — twice! — and let go.",
    "Papa says it was the rope catching. Ropes don’t tug."], after=["Papa let me drop the bucket down the well and it came up with WATER. Did you do that?"])
v.folk("Driver Joab", "peasant", "The Caravanserai", near=(-48.0, -88.0), face_to=(-50, -92), work=True, lines=["Kneel, Sheba. Kneel. — There. She kneels for nobody but me and the Lord’s own sunset."])
v.folk("Abigail at the Pool", "peasantF", "The Spring Pool", near=(-34.0, 14.0), face_to=(-48, 16), lines=["The spring has never failed, not in the worst summer. My grandmother said God set it here for the caravans, the way He set the rock for Moses."])
v.folk("Brother Shem", "brother", "Dusthaven Chapel", near=(71.0, -3.0), face_to=(88, -8), lines=["I sweep the chapel steps each morning. The sand comes back each night — from under the door."])
v.folk("A silk-seller", "peasant", "The Covered Bazaar", near=(34.0, -14.5), face_to=(34, -18), work=True, lines=["Silks, spices, secrets — the bazaar has all.", "Demons fear the deep desert. So should you."])
v.folk("A nomad woman", "peasantF", "The Spring Pool", near=(-62.0, 4.0), face_to=(-48, 16), lines=["The sun is cruel, but the oasis is kind."])

v.folk("The gate-sergeant", "soldier", "The Caravan Gate", near=(-16.0, -56.0), face_to=(-20, -61), lines=[
    "Every bale through this gate pays its tithe to the chapel. Or did, when the chapel had a priest who'd come out.",
    "Caravans want in before dark, now. Before dark, knight. They never used to care."])
v.folk("A guard on the Spice Gate", "soldier", "The Spice Gate", near=(30.0, 54.0), face_to=(34, 60), lines=["Spice in, silver out. Mind the camels: they bite."])
v.folk("A spice-seller", "peasantF", "The Cardo", near=road(26.0, -4.0), face_to=road(26.0, -6.2), work=True, lines=[
    "Saffron from the east, pepper from the south, cinnamon from God alone knows where. Smell, knight. Smelling is free.",
    "“Thy name is as ointment poured forth.” (Song of Solomon 1:3) My mother sang that over her spices."])
v.folk("A rug-seller", "peasant", "The Street of the Caravans", near=(-18.0, -27.0), face_to=(-20, -26), work=True, lines=["Every knot tied by hand. A thousand to the span. Sit on one and tell me you don't feel it."])
v.folk("A money-changer", "elder", "The Caravan Bazaar", near=(30.0, 2.0), face_to=(38, 8), lines=["Silver from the coast, gold from the mountains, copper from the dunes. I weigh it all honestly. The scale is God's, the Book says."])
v.folk("A pilgrim", "brother", "The Cardo", near=road(32.0, 2.0), face_to=road(60.0, 0.0), lines=[
    "I walked from the sea to pray at Dusthaven's chapel, and found it barred. So I pray at its door.",
    "“I was glad when they said unto me, Let us go into the house of the LORD.” (Psalm 122:1)"])
# the givers of the cisterns' errands (the browser's side quests): Old Hagar by the Caravan Gate, Jethro the trader at the
# mouth of the covered bazaar, Brother Elam at the chapel
v.folk("Old Hagar", "elder", "The Caravan Gate", near=(-17.0, -50.0), face_to=(-20, -60), lines=[
    "My mother read the sand the way the brothers read the Book. She never lost a camel, and she never lost a man."],
    after=["The jar stands by my door, full. I fill it every morning. She'd want it so."])
v.folk("Jethro the trader", "peasant", "The Covered Bazaar", near=(22.5, -16.5), face_to=(26, -12), work=True, lines=[
    "Brass, copper, a little silver. Honest weights, knight. My daughter keeps the tally; she's sharper than I am."],
    after=["Zipporah's at the brothers' door every morning now. She says she's learning to read the Book for herself."])
v.folk("Brother Elam", "brother", "Dusthaven Chapel", near=(74.0, -12.5), face_to=(88, -8), lines=[
    "Before the images, the hall under the chapel was plain. A cross, a lamp, the water. We liked it plain."],
    after=["The old cross stands where the images stood. Plain wood. It's enough."])
# --- inside the homes ---
def home(name, id_, trade, bedrooms, folk, find_at=None, kind=None, who=None, lines=None, journal=None, give=""):
    b = v.get(name); b["home"] = dict(id=id_, trade=trade, bedrooms=bedrooms, folk=folk)
    if kind: b["home"]["find"] = dict(kind=kind, who=who, lines=lines, journal=journal, give=give, at=find_at)
home("The Water-Seller's House", "dh_home3", "dairy", ["single"], [dict(name="Old Zillah", look="elder", at="trade", lines=["Water was a copper a jar when I was a girl. Now it comes free from the spring — praise God — and I sell the jars."])],
     "trade", "crock", "A water jar", [
     "A tall clay water jar, sweating cool, a dipper hung on its lip.",
     "Painted round its shoulder: “Whosoever drinketh of the water that I shall give him shall never thirst.” — John 4:14"],
     "Old Zillah of Dusthaven paints John 4:14 round her water jars: “Whosoever drinketh of the water that I shall give him shall never thirst.”")
home("The Potter's House", "dh_home4", "carver", ["double"], [dict(name="Potter Ezer", look="peasant", at="trade", lines=["Every jar in the bazaar came off my wheel. The cracked ones I keep. They hold flowers well enough."])],
     "shelf", "crock", "A cracked jar of flowers", [
     "A cracked clay jar on the shelf, desert flowers in it, the crack mended with a thread of gold.",
     "Scratched in the clay: “We have this treasure in earthen vessels.” — 2 Corinthians 4:7"],
     "Potter Ezer of Dusthaven keeps his cracked jars for flowers, one marked with 2 Corinthians 4:7: “this treasure in earthen vessels.”")
home("The Weaver's House", "dh_home5", "weaver", ["double", "single"], [dict(name="Weaver Tamar", look="peasantF", at="trade", lines=["Camel-hair for the tent-cloth, goat-hair for the ropes. Feel how the weave keeps the sand out."])])
home("The Spice-Merchant's House", "dh_home6", "beekeeper", ["double", "twin"], [dict(name="Spice-merchant Asa", look="peasant", at="trade", lines=["Cumin, coriander, saffron from over the dunes. Sniff that — no, not too close."])],
     "trade", "honey", "A box of frankincense", [
     "A cedar box of frankincense tears, golden and sticky, the smell of it filling the room.",
     "On the lid: “They presented unto him gifts; gold, and frankincense, and myrrh.” — Matthew 2:11"],
     "Spice-merchant Asa of Dusthaven keeps his frankincense in a cedar box marked with Matthew 2:11.")
home("The Camel-Driver's House", "dh_home7", "family", ["double", "twin"], [dict(name="Driver Joab's wife", look="peasantF", at="hearth", lines=["He’s out in the yard with the beasts. He talks to that grey camel more than to me."])])
home("The Date-Grower's House", "dh_home8", "farmer", ["double"], [dict(name="Date-grower Uzzi", look="elder", at="table", lines=["Twelve palms by the pool, and every one older than me. The sweetest dates in the realm. Have one."])],
     "table", "seed", "A basket of dates", [
     "A basket of dates, glossy and dark, a palm frond over them against the flies.",
     "Burned into the basket’s rim: “The righteous shall flourish like the palm tree.” — Psalm 92:12"],
     "Date-grower Uzzi of Dusthaven burns Psalm 92:12 into his baskets: “The righteous shall flourish like the palm tree.”", give="potion")
home("The Adobe Dwelling", "dh_home1", "family", ["double", "single"], [dict(name="An elder", look="elder", at="hearth", lines=["These walls keep out the noon heat."])])

# --- the chapel and its general (chapter 5: General Josiah) ---
v.extra["chapel"] = dict(index=v.chapel["index"], general=v.chapel["general"], door=[
    "The doors are barred from within. Sand has drifted against them from the inside — fine and pale, the sand from deep down.",
    "Someone in the market may know another way in."],
    lines=["You came up through the cisterns. I heard you on the stair, knight, and I sang louder, and the words were wrong.",
           "I denied the Word made flesh until you cut the lie away. Now I cannot hear enough of Him."])
HINT = {"Brother Shem": "The chapel’s barred and the sand comes from under the door. Ask Miriam the water-carrier about the old well in the square."}
for f_ in v.FOLK:
    if f_["name"] in HINT: f_["lines"] = [HINT[f_["name"]]] + f_["lines"]

# the land: the ridge rising east to the chapel, the pool a little low in its hollow; outside the walls, low dunes
v.relief = [dict(kind="slope", x=0.0, z=0.0, nx=1.0, nz=0.0, d0=40.0, d1=100.0, rise=7.0),
            dict(kind="hill", x=88.0, z=-8.0, r=18.0, h=1.0), dict(kind="hill", x=-48.0, z=16.0, r=20.0, h=-0.8),
            dict(kind="hill", x=-110.0, z=-30.0, r=16.0, h=2.2), dict(kind="hill", x=30.0, z=-110.0, r=18.0, h=2.0),
            dict(kind="hill", x=-104.0, z=70.0, r=14.0, h=1.8)]
v.plant("Shrub", 10, 110, 140)
v.clear += [[float(x), float(z), 6.0] for x, z in WALL]
v.check(plot=110, far={"serai": 125, "camel": 125, "tent": 125, "gate": 125})
v.write()
