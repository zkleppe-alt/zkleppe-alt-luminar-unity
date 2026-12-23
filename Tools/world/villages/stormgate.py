"""Stormgate for the new world: the browser's castle city, the capital (villages.py, tools/capital.py V358, engine/capital.js),
in its new plot where the Great River runs down through the town to the sea.

The plan (chapter 8):
  a curtain wall round the whole city with round towers, the North Gate (the river road), the East Gate (the Thornwood
  road) and the Harbour Stair down to the quay; the keep as a real castle on the hill in the north-east corner, its own
  bailey wall round it, up the Royal Way from the great square; the great square where the roads meet, the Capital Market
  Hall on it; the cathedral facing the square from the south-east; the Gilded Gate Inn by the North Gate; the Guard
  Barracks by the East Gate; denser streets of townhouses (Guild Row, Harbour Street, and Weavers' Lane over the river on
  the west bank); two bridges over the river; the harbour on the river mouth below the walls, ships at the quay.
Run it, then build_world.py, then draw_plan.py stormgate.
"""
import math
from vkit import Village, face, jit

v = Village("Stormgate", look="capital")
v.sea_check = True
add, local, SEA = v.add, v.local, v.sea

# --- the great square where the roads meet, the market hall, the cathedral ---
v.square = dict(x=22.0, z=4.0, w=36.0, d=28.0, yaw=0.0)
add("well", "The Great Fountain", 22.0, 4.0, 0, 3.0, 3.0)
for i, (x_, z_) in enumerate([(10, -6), (18, -6), (26, -6), (34, -6), (10, 14), (34, 14)]):
    add("stall", f"Market Stall {i + 1}", x_, z_, 180 if z_ > 4 else 0, 3.4, 2.2)
for i, x_ in enumerate((5.0, 39.0)):
    add("banner", f"Square Banner {i + 1}", x_, 17.5, 0, 0.4, 0.4)
add("market", "The Capital Market Hall", 17.0, 36.0, 180, 14.0, 8.0, resident="A merchant", lines=["Wares from every corner of the realm!", "Wool from Hearthvale, iron from Ironhold, herring from Saltmere, dates from Dusthaven. The capital eats the whole realm."])
add("chapel", "Stormgate Cathedral", 60.0, -30.0, 315, 10.0, 15.0, style="cathedral")

# --- the keep on the hill, its bailey, the Royal Way up from the square ---
add("platform", "The Castle Hill", 86.0, 100.0, 200, 34.0, 28.0, level=14.0)
add("keep", "Stormgate Keep", 86.0, 102.0, 200, 13.0, 10.0, storeys=4, level=14.0, resident="A royal guard",
    lines=["His Majesty King Karl keeps watch over the realm.", "Stand tall before the throne, knight. (The throne room is built later.)"])
add("gate", "The Castle Gate", 80.0, 84.0, 200, 5.0, 4.0, small=True, level=14.0)

# --- the inn, the barracks ---
add("inn", "The Gilded Gate Inn", 24.0, 64.0, 270, 10.0, 7.0, folk=[
    dict(name="The innkeeper", look="peasant", at="bar", lines=["Finest beds in the capital. Rest, hero."]),
    dict(name="A patron", look="peasant", at="table", lines=["The capital! Everything a body could want, at twice the price."]),
    dict(name="A guest", look="peasant", at="guest", lines=["Here for the tourneys. And the gilded gate. Mostly the tourneys."]),
    dict(name="A hooded stranger", look="elder", at="corner", lines=["…", "Work for a blade like yours, if you have the stomach. Not tonight."]),
])
add("cottage", "The Guard Barracks", 76.0, 14.0, 250, 9.0, 5.0, style="stone", storeys=2, resident="The Captain",
    lines=["Keep your blade sharp, knight.", "Barracks rule one: never wake the Captain. Rule two: see rule one. — That’s Sir Gareth’s joke. I’ve heard it four thousand times."])

# --- the townhouses: Guild Row, Harbour Street, the Avenue, Weavers' Lane over the river ---
FOLK_AT_HOME = [("The Scribe", "peasant", "I copy the King's letters. He writes plainly, and he always asks after the villages."),
    ("The Baker", "peasantF", "Up before the bells, every day. The garrison eats two hundred loaves."),
    ("The Guildmaster", "elder", "A city is its walls, its wells and its guilds, knight. In that order."),
    ("The Fishwife", "peasantF", "Mind the step. And mind the cat, she thinks she owns the street."),
    ("The Mason", "peasant", "I cut stone for the bailey wall as a boy. It will stand long after me."),
    ("The Pilgrim", "elder", "I walked from Dusthaven to pray in the cathedral. The city let me a room for nothing."),
    ("The Retired Guard", "elder", "Thirty years on the wall. I still wake at the change of the watch."),
    ("The Weaver", "peasantF", "Wool from Hearthvale, the best there is. Tell them the capital says thank you."),
    ("The Cooper", "peasant", "Barrels for the fleet. A ship is only as good as its water casks."),
    ("The Young Mother", "peasantF", "Hush — he's only just asleep. The tourney horns set him off every time."),
    ("The Clerk", "peasant", "Harbour dues, market dues, gate dues. Somebody has to count it all."),
    ("The Grandfather", "elder", "I farmed outside the walls before the dark came. One day I'll go back out."),
    ("The Lamplighter", "peasant", "Every lantern from the sea gate to the Keep, dusk and dawn. Good for the legs."),
    ("The Herbalist", "peasantF", "Rosemary from the terrace gardens. Take some — it keeps the road-weariness off."),
    ("The Fletcher", "peasant", "Arrows for the wall. Pray they stay in their barrels."),
    ("The Tutor", "elder", "I teach the guild children their letters. They would rather watch the jousting."),
    ("The Shipwright", "peasant", "There's a new hull on the slip. First one laid down since the barrier fell."),
    ("The Widow", "elder", "My husband kept the east gate. The Captain still sends bread at midwinter."),
    ("The Apprentice", "child", "Master says I may forge a nail tomorrow. A whole nail!"),
    ("The Spice Merchant", "peasant", "Pepper, saffron, cinnamon — the harbour smells like the whole world."),
    ("The Bell-ringer", "peasant", "Seven bells in the cathedral tower. I know each by name."),
    ("The Stablehand", "peasant", "The King's own horses, and they bite no less than any other."),
    ("The Chandler", "peasant", "Candles for the cathedral, candles for the Keep. The capital burns a thousand a night."),
    ("The Seamstress", "peasantF", "The banners on the wall? Every stitch mine. Royal blue is a hard dye to hold."),
    ("The Old Sailor", "elder", "Forty years at sea, and I end my days a hundred steps from the harbour gate. Suits me.")]
SPOTS = []
_ru = (0.82, 0.57); _rn = (-0.57, 0.82)          # Guild Row: both sides of the Royal Way (the Thornwood road) up from the square
for s_ in (24.0, 40.0):
    for side in (1, -1):
        x_, z_ = 25 + _ru[0] * s_ + _rn[0] * side * 12.5, 18 + _ru[1] * s_ + _rn[1] * side * 12.5
        SPOTS.append((round(x_, 1), round(z_, 1), face(x_, z_, 25 + _ru[0] * s_, 18 + _ru[1] * s_)))
for z_ in (-30, -46, -62):                      # Harbour Street, its west side, down from the square to the harbour stair
    SPOTS.append((12.0, float(z_), 90))
for z_ in (40, 26):                              # the Avenue's east side, by the inn
    pass
for z_ in (54, 36, 18, -2, -22, -42):            # Weavers' Lane, both sides, on the west bank
    SPOTS += [(-62.0, float(z_), 90), (-40.0, float(z_), 270)]
SPOTS += [(88.0, -10.0, 270), (88.0, -30.0, 270), (40.0, -62.0, 0)]
for i, ((x_, z_, y_), (who, look, line)) in enumerate(zip(SPOTS, FOLK_AT_HOME)):
    nm = f"{who.replace('The ', 'The ')}'s House"
    b = add("cottage", nm, x_, z_, y_ + jit(nm), 5.5, 4.6, style="town", storeys=2)
    b["home"] = dict(id=f"sg_home{i + 1}", trade={"The Baker": "baker", "The Weaver": "weaver", "The Cooper": "cooper", "The Herbalist": "beekeeper",
                     "The Shipwright": "carpenter", "The Apprentice": "smith", "The Old Sailor": "sailor", "The Retired Guard": "watch", "The Fishwife": "sailor"}.get(who, "family"),
                     bedrooms=["double", "single"], folk=[dict(name=who, look=look, at="hearth", lines=[line])])

# --- the river: two bridges in the town; the harbour on its mouth below the walls ---
add("bridge", "The Kings' Bridge", -16.0, 26.0, 270, 3.4, 36.0)
add("bridge", "The Weavers' Bridge", -19.0, -31.0, 270, 3.0, 34.0)
QZ = -104.0
add("quay", "The Harbour Quay", 16.0, QZ, 90, 7.0, 46.0, level=SEA + 1.8, side=-1.0)
add("ship", "The Royal Galley", 20.0, QZ - 16.0, 90, 7.0, 24.0, rig="carrack")
add("boat", "Harbour Boat 1", 2.0, QZ - 9.0, 120, 2.4, 6.5)
add("boat", "Harbour Boat 2", 32.0, QZ - 10.0, 60, 2.4, 6.5)
add("gate", "The Harbour Stair", 24.0, -82.0, 180, 4.0, 5.0)
add("stairs", "The Harbour Steps", 24.0, -93.5, 180, 3.0, 18.0, h0=0.0, h1=SEA + 1.8)

# --- the walls: round the city, gates on the roads; the castle's own on its hill ---
WALL = [(66, 88), (40, 92), (10, 92), (-30, 92), (-86, 90), (-90, 40), (-92, -20), (-86, -78), (-40, -82), (-20, -84), (24, -82), (60, -80), (98, -76), (100, -20), (98, 30), (90, 58), (74, 70)]
v.WALLS.append(dict(points=[c for p in WALL for c in p], towers=[1, 3, 4, 5, 6, 7, 9, 11, 12, 13, 14, 15], height=9.0))
BAILEY = [(68, 84), (66, 116), (106, 120), (108, 86)]
v.WALLS.append(dict(points=[c for p in BAILEY + [BAILEY[0]] for c in p], towers=[0, 1, 2, 3], height=7.0, inner=True))
add("gate", "The North Gate", 5.0, 92.0, 0, 7.0, 6.0)
add("gate", "The East Gate", 92.0, 50.0, 60, 7.0, 6.0)
add("gate", "The River Gate", -20.0, 92.0, 0, 9.0, 5.0, water=True)
add("gate", "The Sea Gate", -21.0, -83.0, 180, 9.0, 5.0, water=True)

# --- lanes ---
DOOR = lambda n, o=None: v.door(n, o)
v.LANES = [
    [(22, -10), (24, -28), (24, -66), (24, -78)],                           # Harbour Street, down to the harbour stair
    [(40, -6), (50, -16), DOOR("Stormgate Cathedral", 1.0)],
    [(40, 4), (62, 6), DOOR("The Guard Barracks", 1.2)],
    [(4, 26), (-34, 26), (-50, 28), (-51, 60), (-51, -50)],                 # over the Kings' Bridge into Weavers' Lane
    [(-51, -31), (-2, -31), (4, -20), (6, -12)],                            # back over the Weavers' Bridge
    [(4, 64), DOOR("The Gilded Gate Inn", 1.0)],
    [(40, -10), (88, -20)],
]

v.RAMPS = [[(61, 43), (76, 50), (60, 60), (76, 68), (62, 74), (80, 82), (80, 88)]]   # the Royal Way, in switchbacks up to the castle gate

# --- folk ---
v.folk("Sir Wallace", "soldier", "The North Gate", near=(10.0, 86.0), face_to=(5, 120), work=True, lines=["I guard the gate at dawn. The sunrise makes it a fair trade."])
v.folk("Squire Matthew", "child", "The Guard Barracks", near=(64.0, 10.0), face_to=(76, 14), lines=["Sir! I polished your… wait. You're not Sir Aldric. I polished SOMEONE'S boots.", "One day I'll carry a sword THIS big! …Today it is mostly for pointing at things."])
v.folk("Sir Gareth", "soldier", "The East Gate", near=(86.0, 44.0), face_to=(120, 66), work=True, lines=["Barracks rule one: never wake the Captain. Rule two: see rule one."])
v.folk("A citizen", "peasant", "The Great Fountain", near=(16.0, 0.0), face_to=(22, 4), lines=["We sleep safe behind the capital's walls."])
v.folk("A townswoman", "peasantF", "The Great Fountain", near=(28.0, 8.0), face_to=(22, 4), lines=["The cathedral bells haven’t rung since the dark came. Seven bells, silent. The city doesn’t sound like itself."])
v.folk("A monk on the steps", "brother", "Stormgate Cathedral", near=(46.0, -14.0), face_to=(60, -30), lines=["The cathedral’s doors are barred from within, knight, and the whole capital prays outside them."])

# --- the chapel and its general (chapter 8: General Ruth) ---
v.extra["chapel"] = dict(index=v.chapel["index"], general=v.chapel["general"], door=[
    "The great doors are barred from within. Behind them, very faintly, a congregation is singing — every voice a little apart from the rest.",
    "Someone in the capital may know another way in."],
    lines=["You came to me through the city’s own people, knight. I broke the assembly I was sworn to shield.",
           "See — the Church rebuilt me among them."])

v.plant("Oak", 10, 40, 120, test=lambda x, z: v.river_d(x, z) > 8)
v.check(plot=145, far={k: 200 for k in ("quay", "ship", "boat", "gate", "platform", "keep")})
v.write()
