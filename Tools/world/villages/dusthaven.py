"""Dusthaven for the new world: the browser's caravan town at the edge of the sand (villages.py DUSTHAVEN, engine/dusthaven.js
V369) in its new plot, where the two roads meet below a low ridge, the salt pan to the north-east.

The plan (chapter 5):
  the market square where the roads come in, the old town well in the middle of it, dry since the night the chapel was
  barred; the Caravan Bazaar beside it, a domed hall; the bazaar street (the souk) under its awnings running up toward
  the ridge; flat-roofed adobe houses of one and two storeys stepping up the ridge to the chapel at its top; the spring
  pool in its ring of date palms on the west with the Oasis Rest beside it; the caravanserai by the south road, where
  the camels kneel.
Run it, then build_world.py, then draw_plan.py dusthaven.
"""
import math
from vkit import Village, face, jit

v = Village("Dusthaven", look="desert")
add, local = v.add, v.local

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

# --- the Caravan Bazaar, a domed hall on the square's east side ---
add("bazaar", "The Caravan Bazaar", 38.0, 10.0, 270, 14.0, 11.0, resident="The caravan master",
    lines=["Goods from across the dunes!", "Silks, spices, secrets — the bazaar has all. The secrets cost extra."])

# --- the souk: the bazaar street under its awnings, east from the square toward the ridge ---
add("souk", "The Souk", 40.0, -12.0, 90, 5.0, 28.0)

# --- the chapel at the top of the ridge, its door looking down over the town ---
add("chapel", "Dusthaven Chapel", 104.0, -6.0, 270, 7.0, 11.0, style="adobe", level=9.0)

# --- adobe houses stepping up the ridge (one and two storeys), and round the square ---
HOUSES = [("The Spice-Merchant's House", 64.0, 6.0, 200, 6.0, 4.6, 2), ("The Potter's House", 66.0, -32.0, 0, 6.0, 5.0, 1),
          ("The Weaver's House", 84.0, 18.0, 230, 6.0, 4.6, 2), ("The Water-Seller's House", 88.0, -34.0, 300, 5.0, 4.6, 1),
          ("The Adobe Dwelling", -14.0, 26.0, 160, 5.0, 4.6, 2), ("The Date-Grower's House", -52.0, -14.0, 70, 5.5, 4.6, 1),
          ("The Camel-Driver's House", 0.0, -46.0, 20, 6.0, 4.6, 1), ("The Elders' House", 48.0, 32.0, 200, 6.0, 4.6, 2)]
# the browser's V369 houses: storeys stepping back into roof terraces (hi: which part the upper storey stands on; h3: which
# half of that the third), ladders up from the street, wind-catchers (wc), rugs airing, a canvas over a roof
LOOK = {"The Water-Seller's House": dict(storeys=3, hi="back", h3="E", wc=True), "The Potter's House": dict(storeys=2, hi="right", wc=True),
        "The Weaver's House": dict(storeys=1, rugs=True), "The Spice-Merchant's House": dict(storeys=3, hi="back", h3="W"),
        "The Camel-Driver's House": dict(storeys=2, hi="back", wc=True), "The Date-Grower's House": dict(storeys=1, roofTent=True),
        "The Adobe Dwelling": dict(storeys=2, hi="left", rugs=True), "The Elders' House": dict(storeys=2, hi="back", roofTent=True, wc=True)}
for nm, x_, z_, y_, w_, d_, st in HOUSES:
    add("cottage", nm, x_, z_, y_, w_, d_, style="adobe", **LOOK[nm])
# courtyard houses: a walled yard beside the house, a palm and a little well in it
def court(house, side, cw, cd):
    b = v.get(house); x_, z_ = v.local(b, side * (b["w"] / 2 + cw / 2 + 1.6), (cd - b["d"]) / 2 * 0)
    add("court", house.replace("House", "Court"), x_, z_, b["yaw"], cw, cd)
court("The Water-Seller's House", -1, 6.5, 6.0)
court("The Weaver's House", 1, 6.5, 6.0)
court("The Date-Grower's House", -1, 6.0, 5.5)
add("tent", "Nomad's Tent-Home", -12.0, -60.0, 60, 6.0, 4.0, resident="A nomad", lines=["Home is wherever the tent stands.", "We stay till the caravan goes, then we go with it. The tent folds in an hour."])

# --- the spring pool in its ring of date palms, and the Oasis Rest beside it ---
add("pool", "The Spring Pool", -52.0, 20.0, 0, 22.0, 16.0)
for k in range(12):
    a_ = math.radians(k * 30 + 8); r_ = 15.5 + (k % 3) * 1.6
    add("palm", f"Date Palm {k + 1}", -52.0 + math.cos(a_) * r_ * 1.15, 20.0 + math.sin(a_) * r_ * 0.85, k * 37 % 360, 0.8, 0.8)
add("inn", "The Oasis Rest", -24.0, 50.0, 200, 8.0, 6.4, style="adobe", folk=[
    dict(name="The innkeeper", look="peasant", at="bar", lines=["Cool shade and cooler water. Rest, traveller."]),
    dict(name="A patron", look="peasant", at="table", lines=["Shade, water, and a good story — the desert's three treasures."]),
    dict(name="A guest off the caravan", look="peasant", at="guest", lines=["Crossed the dunes with the caravan. Never again. …Until next season."]),
    dict(name="A hooded stranger", look="elder", at="corner", lines=["…", "Work for a blade like yours, if you have the stomach. Not tonight."]),
])

# --- the caravanserai by the south road: a walled yard, troughs, the camels kneeling ---
add("serai", "The Caravanserai", -54.0, -70.0, 20, 26.0, 20.0)
for i, (x_, z_, y_) in enumerate([(-60, -66, 20), (-52, -74, 200), (-46, -64, 110)]):
    add("camel", f"Camel {i + 1}", x_, z_, y_, 1.0, 2.6)

# --- an arch over the souk where it leaves the square and starts up the ridge (the browser's arch over the road) ---
add("arch", "The Souk Arch", 22.0, -12.0, 90, 7.5, 2.0)
# --- water jugs about the square and the bazaar, cactus round the edge of town (the browser has a ring of them) ---
for i, (x_, z_) in enumerate([(-7.0, -4.0), (19.5, 6.0), (24.0, 0.0), (-22.0, 16.0), (-40.0, 8.0)]):
    add("jugs", f"Water Jugs {i + 1}", x_, z_, i * 70, 1.2, 1.2)

# --- lanes ---
DOOR = lambda n, o=None: v.door(n, o)
v.LANES = [
    [(54, -12), DOOR("The Spice-Merchant's House", 1.2)],
    [(54, -12), DOOR("The Potter's House", 1.2)],
    [(70, -8), DOOR("The Weaver's House", 1.2)],
    [(70, -8), DOOR("The Water-Seller's House", 1.2)],
    [(-10, 12), DOOR("The Adobe Dwelling", 1.2)],
    [(-10, 4), (-30, 8), (-40, 12)],                                     # to the pool
    [(-30, 8), (-28, 30), DOOR("The Oasis Rest", 1.0)],
    [(-30, 8), DOOR("The Date-Grower's House", 1.2)],
    [(-4, -16), DOOR("The Camel-Driver's House", 1.2)],
    [(-16, -24), (-34, -46), (-46, -56)],                                # down to the caravanserai
    [(22, 10), (36, 24), DOOR("The Elders' House", 1.2)],
    [(22, -12), (40, -12), (54, -12), (70, -8), (86, -6), DOOR("Dusthaven Chapel", 1.0)],      # the souk, up the ridge to the chapel (graded last)
]

# --- folk ---
v.folk("Miriam the Water-Carrier", "peasantF", "The Old Town Well", near=(9.0, 1.5), face_to=(6, -2), lines=[
    "Drop a pebble down the old well and you don’t hear it land, knight. You hear it come back up — rolled, all the way, up the stones, and out at your feet.",
    "I’ve done it three times. I won’t do it a fourth."], after=["The well’s sweet again! I let my jar down this morning and it came up full and cold."])
v.folk("Hosea the Caravan-Master", "elder", "The Caravanserai", near=(-40.0, -54.0), face_to=(-54, -70), lines=[
    "Thirty years I’ve brought caravans in to Dusthaven. The well went dry the night the chapel was barred — the very night.",
    "Now at noon, with the sun straight down the shaft, there’s a glint at the bottom, like a mirror turning. And under it, singing. Hymns, knight — but the words are wrong."],
    after=["Noon in the market, and the glint’s still down the well — but the singing’s right again. The words are the old words."])
v.folk("Little Nadab", "child", "The Old Town Well", near=(3.0, -5.5), face_to=(6, -2), lines=[
    "I let our bucket down the old well on Papa’s longest rope. Something at the bottom tugged it — twice! — and let go.",
    "Papa says it was the rope catching. Ropes don’t tug."], after=["Papa let me drop the bucket down the well and it came up with WATER. Did you do that?"])
v.folk("Driver Joab", "peasant", "The Caravanserai", near=(-58.0, -62.0), face_to=(-60, -66), work=True, lines=["Kneel, Sheba. Kneel. — There. She kneels for nobody but me and the Lord’s own sunset."])
v.folk("Abigail at the Pool", "peasantF", "The Spring Pool", near=(-38.0, 14.0), face_to=(-52, 20), lines=["The spring has never failed, not in the worst summer. My grandmother said God set it here for the caravans, the way He set the rock for Moses."])
v.folk("Brother Shem", "brother", "Dusthaven Chapel", near=(90.0, -2.0), face_to=(104, -6), lines=["I sweep the chapel steps each morning. The sand comes back each night — from under the door."])
v.folk("A silk-seller", "peasant", "The Souk", near=(44.0, -7.5), face_to=(40, -12), work=True, lines=["Silks, spices, secrets — the bazaar has all.", "Demons fear the deep desert. So should you."])
v.folk("A nomad woman", "peasantF", "The Spring Pool", near=(-62.0, 6.0), face_to=(-52, 20), lines=["The sun is cruel, but the oasis is kind."])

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

# the land: the ridge rising east to the chapel (on its own low crown, the browser's hill), the oasis lying a little low in
# its hollow, and the edge of the sand: low dunes round the outskirts
v.relief = [dict(kind="slope", x=0.0, z=0.0, nx=1.0, nz=0.0, d0=50.0, d1=110.0, rise=6.0),
            dict(kind="hill", x=104.0, z=-6.0, r=24.0, h=2.4), dict(kind="hill", x=-52.0, z=20.0, r=26.0, h=-1.2),
            dict(kind="hill", x=-86.0, z=-30.0, r=16.0, h=2.2), dict(kind="hill", x=24.0, z=-88.0, r=18.0, h=2.0),
            dict(kind="hill", x=-84.0, z=46.0, r=14.0, h=1.8), dict(kind="hill", x=74.0, z=58.0, r=16.0, h=2.4)]
for k in range(22):   # the ring of cactus round the town
    a_ = k / 22 * 2 * math.pi; r_ = 92 + 9 * ((k * 37) % 10) / 10
    x_, z_ = math.cos(a_) * r_, math.sin(a_) * r_ * 0.9
    if math.hypot(x_ - 104, z_ + 6) < 22 or math.hypot(x_ + 54, z_ + 70) < 22 or any(math.hypot(x_ - b["x"], z_ - b["z"]) < 9 for b in v.B if b["kind"] != "cactus"): continue
    add("cactus", f"Cactus {k + 1}", x_, z_, k * 53 % 360, 1.0, 1.0)
v.plant("Shrub", 14, 30, 110)
v.check(plot=110, far={"serai": 125, "camel": 125, "chapel": 130, "cactus": 125})
v.write()
