"""Stormgate for the new world: the King's city, the capital (chapter 8). Zak, Dec 2026: "the Pinnacle of Luminar, the
grandest feature of the kingdom in beauty and elegance and prosperity, but also humility and grace."

Over the browser's capital (tools/capital_city.py V391, engine/capcity.js, engine/sgdock.js V392, engine/throne.js) and the
old plan here, the city is restructured as Zak asked: a round fortress city on its hill by the sea, three circles tiered
up one centre, the road twirling up through them.
  - THE TEMPLE MOUNT on the summit, the highest place in the realm's south: a great walled platform (Herod's Temple Mount),
    the cathedral on it and its court before it, a colonnade round the rim (Roman), the court looking out over the city,
    the harbour and the sea. The Pinnacle of the Temple at its south-east corner.
  - THE ROYAL CIRCLE below it: the King's Hall (the palace and its throne room: a great timber hall on a stone podium,
    Viking roofs over a Roman portico), the lords' houses, the Royal Gardens, the Royal Mausoleum in its garden of graves
    (its stair goes down to the royal crypt: chapter 8's way in), the royal guard.
  - THE LOWER CITY round the foot: the GRAND COURTYARD inside the Great Gate (parades, assemblies, markets), the Market
    Hall, the Gilded Gate Inn, the guilds, the barracks, the townhouses, the North Gate (the Ashfield road) and the East
    Gate (the Shadowmere road).
  - THE HARBOUR below the Great Gate: the Royal Quay, the King's fleet moored (decks you can walk), the moles and the
    lighthouse, the shipwrights' slip, the customs house and the warehouses, and the Envoys' Pier, where ships from over the
    sea come in now and then with their lords on board.
The road twirls: in at the Great Gate (south), round the Lower City anticlockwise to the Royal Stair (east), round the Royal
Circle past the King's Hall (north) to the Temple Stair (west), and up into the Temple court (south-west).

Coordinates: metres from the centre of the circles (the summit), x east, z north; P(r, a) is r metres out at bearing a
(degrees from north, 90 east). Levels: metres above the Lower City's floor (30 m), plan.TERRACED["Stormgate"].
Run it, then build_world.py, then this again, then draw_plan.py stormgate.
"""
import math
from vkit import Village, face, jit

v = Village("Stormgate", look="capital")
v.sea_check = True
add, SEA = v.add, v.sea

RADII = [140, 86, 46]            # the curtain, the Royal Wall, the Temple Wall
FLOOR = [0.0, 14.0, 30.0]         # the Lower City, the Royal Circle, the Temple Mount
WALL_T = 3.2
def P(r, a):
    b = math.radians(a)
    return round(r * math.sin(b), 2), round(r * math.cos(b), 2)
def out_yaw(a): return a % 360
def in_yaw(a): return (a + 180) % 360
def tan_yaw(a): return (a + 90) % 360      # along the circle (anticlockwise as seen from above, the way the road turns)

# ---------------- the walls, and the stairs that twirl up them ----------------
GREAT_GATE, ROYAL_GATE, TEMPLE_GATE = 180.0, 60.0, 240.0
add("circlewall", "The Curtain Wall", *P(RADII[0], GREAT_GATE), out_yaw(GREAT_GATE), 4.0, WALL_T, fx=0.0, fz=0.0, r=RADII[0],
    arc=[0, 360], h0=-3.0, h1=9.0, gate=GREAT_GATE, t=WALL_T, level_gate=True, gaps=[0.0, 45.0], style="royal",
    towers=[a for a in range(0, 360, 20) if abs((a - GREAT_GATE + 180) % 360 - 180) > 12 and abs((a - 0 + 180) % 360 - 180) > 8 and abs((a - 45 + 180) % 360 - 180) > 8])
ROYAL_FOOT = ROYAL_GATE + math.degrees((FLOOR[1] - FLOOR[0]) / 0.62 / (RADII[1] + 2.1))
add("circlewall", "The Royal Wall", *P(RADII[1], ROYAL_GATE), out_yaw(ROYAL_GATE), 4.0, WALL_T, fx=0.0, fz=0.0, r=RADII[1],
    arc=[0, 360], h0=FLOOR[0], h1=FLOOR[1], gate=ROYAL_GATE, t=WALL_T, stairs=[round(ROYAL_FOOT, 2)], style="royal", gaps=[180.0],
    towers=[a for a in range(15, 360, 45) if abs((a - ROYAL_GATE + 180) % 360 - 180) > 26])
TEMPLE_FOOT = TEMPLE_GATE + math.degrees((FLOOR[2] - FLOOR[1]) / 0.62 / (RADII[2] + 2.1))
add("circlewall", "The Temple Wall", *P(RADII[2], TEMPLE_GATE), out_yaw(TEMPLE_GATE), 4.0, WALL_T, fx=0.0, fz=0.0, r=RADII[2],
    arc=[0, 360], h0=FLOOR[1], h1=FLOOR[2], gate=TEMPLE_GATE, t=WALL_T, stairs=[round(TEMPLE_FOOT, 2)], ashlar=True, style="royal",
    towers=[135.0])

# ---------------- the Temple Mount ----------------
add("templecourt", "The Temple Court", 0.0, -6.0, 180, 70.0, 56.0, level=FLOOR[2], paving="temple", no_pad=True)
add("chapel", "Stormgate Cathedral", 0.0, 14.0, 180, 14.0, 24.0, style="cathedral", level=FLOOR[2])
add("stoa", "The Royal Stoa", *P(41.0, 180), 0, 4.0, 5.0, fx=0.0, fz=0.0, r=41.0, arc=[118, 232], level=FLOOR[2])
add("well", "The Laver", 0.0, -26.0, 0, 4.0, 4.0, level=FLOOR[2], style="laver")
add("lookout", "The Pinnacle of the Temple", *P(41.0, 135.0), out_yaw(135), 6.0, 6.0, level=FLOOR[2], no_pad=True, lines=[
    "The south-east corner of the Temple Mount, the highest point of the city walls: the whole realm's south below you. The harbour, the fleet, the sea to the isles, the Heights to the east, the river to the west.",
    "“All these things will I give thee, if thou wilt fall down and worship me.” — Matthew 4:9. The tempter brought the Lord to a pinnacle like this one. He would not have it on those terms."])
for i, a in enumerate((205, 155)):
    add("tree", f"Olive Tree {i + 1}", *P(30.0, a), 0, 1.0, 1.0, level=FLOOR[2], kind2="olive")

# ---------------- the Royal Circle ----------------
RR = (RADII[2] + WALL_T + RADII[1] - WALL_T) / 2   # the middle of the circle's ring (66 m)
add("greathall", "The King's Hall", *P(62.0, 0.0), out_yaw(0), 28.0, 15.0, level=FLOOR[1], resident="King Karl", lines=[
    "The King's Hall: a great timber hall on a stone podium, its roof-ridges carved at the ends, a portico of stone columns before its doors.",
    "“Open to every subject who would be heard,” is cut over the door. King Ethelred's rule, and his son's."])
for i, a in enumerate((22, 330, 300, 100, 125, 270)):
    nm = ["Lord Edmund's House", "Lady Abigail's House", "The Chancellor's House", "Lord Hal's House", "The Admiral's House", "The Steward's House"][i]
    add("manor", nm, *P(58.0, a), out_yaw(a), 10.0, 8.0, level=FLOOR[1], storeys=3)
add("mausoleum", "The Royal Mausoleum", *P(64.0, 180.0), in_yaw(180), 13.0, 11.0, level=FLOOR[1], lines=[
    "A marble temple-tomb on a stepped plinth, a colonnade all round, a drum and a dome with a gilt cross.",
    "Over the door: THE KINGS OF STORMGATE. “I am the resurrection, and the life.”"])
# behind the mausoleum, out over the Royal Wall: the King's Balcony, where the king can speak to his people in the Grand Courtyard below
add("balcony", "The King's Balcony", *P(RADII[1] + 1.0, 180.0), out_yaw(180), 12.0, 5.0, level=FLOOR[1], lines=[
    "A balcony thrown out from the Royal Wall over the Grand Courtyard, its balustrade of white stone, a canopy over it on four columns, the royal banners hanging down the wall beneath.",
    "From here the king speaks to his people. The whole courtyard can hear a man who does not shout. King Karl says that is the point."])
add("garden", "The Garden of Graves", *P(66.0, 205.0), tan_yaw(205), 18.0, 12.0, level=FLOOR[1], style="graves")
add("garden", "The Garden of the Kings' Dead", *P(66.0, 155.0), tan_yaw(155), 18.0, 12.0, level=FLOOR[1], style="graves")
add("garden", "The Royal Gardens", *P(66.0, 225.0 - 0.0), tan_yaw(228), 14.0, 10.0, level=FLOOR[1], style="royal")
add("garden", "The Queen's Garden", *P(66.0, 82.0), tan_yaw(82), 12.0, 10.0, level=FLOOR[1], style="royal")
add("cottage", "The Royal Guardhouse", *P(58.0, 47.0), out_yaw(47), 7.0, 5.0, level=FLOOR[1], style="stone", storeys=2, resident="The Captain of the Guard",
    lines=["The royal guard keeps the King's door, knight, and the mausoleum's. Mind your manners on the Royal Way."])

# ---------------- the Lower City ----------------
LR_IN, LR_OUT = RADII[1] + 2.0, RADII[0] - WALL_T - 1.0      # 88 .. 136
v.square = dict(x=0.0, z=-113.0, w=58.0, d=30.0, yaw=0.0)     # the Grand Courtyard, inside the Great Gate
add("well", "The Fountain of the Ten", 0.0, -112.0, 0, 6.0, 6.0, style="ten")
for side, a in ((-1, 205.0), (1, 155.0)):                       # its colonnades either side, like a forum's
    add("stoa", f"The {'West' if side < 0 else 'East'} Colonnade", *P(118.0, a), 0, 4.0, 5.0, fx=0.0, fz=0.0, r=118.0, arc=sorted([a, a + side * -16.0]))
for i, (x_, z_) in enumerate([(-18, -104), (-9, -100), (9, -100), (18, -104), (-18, -122), (18, -122)]):
    add("stall", f"Market Stall {i + 1}", x_, z_, 0 if z_ > -112 else 180, 3.4, 2.2)
for i, x_ in enumerate((-27.0, 27.0)):
    add("banner", f"Courtyard Banner {i + 1}", x_, -100.0, 180, 0.4, 0.4)
add("statue", "King Karl's Father", *P(96.0, 180.0), out_yaw(180), 2.0, 2.0, lines=[
    "A bronze of old King Ethelred, the present king's father, not on a horse but on foot, bareheaded, his crown in his hand held out before him.",
    "On the plinth: “Not unto us, O LORD, not unto us, but unto thy name give glory.” — Psalm 115:1"])
add("market", "The Market Hall", *P(126.0, 140.0), in_yaw(140), 16.0, 9.0, resident="A merchant", lines=[
    "Wares from every corner of the realm!",
    "Wool from Hearthvale, iron from Ironhold, herring from Saltmere, dates from Dusthaven. The capital eats the whole realm, and feeds it back."])
add("inn", "The Gilded Gate Inn", *P(125.0, 222.0), in_yaw(222), 10.0, 7.0, folk=[
    dict(name="The innkeeper", look="peasant", at="bar", lines=["Finest beds in the capital. Rest, hero."]),
    dict(name="A patron", look="peasant", at="table", lines=["The capital! Everything a body could want, at twice the price."]),
    dict(name="A guest", look="peasant", at="guest", lines=["Here for the parade. And the gilded gate. Mostly the parade."]),
    dict(name="A hooded stranger", look="elder", at="corner", lines=["…", "Work for a blade like yours, if you have the stomach. Not tonight."]),
])
add("cottage", "The Guard Barracks", *P(125.0, 102.0), in_yaw(102), 11.0, 6.0, style="stone", storeys=2, resident="The Captain",
    lines=["Keep your blade sharp, knight.", "Barracks rule one: never wake the Captain. Rule two: see rule one. — That's Sir Gareth's joke. I've heard it four thousand times."])
add("yard", "The Training Yard", *P(100.0, 110.0), in_yaw(120), 14.0, 10.0)
add("cottage", "The Guildhall", *P(125.0, 250.0), in_yaw(250), 12.0, 8.0, style="stone", storeys=3, resident="The Guildmaster",
    lines=["A city is its walls, its wells and its guilds, knight. In that order. And its prayers before all three, the Bishop says. He's right, curse him."])
add("arch", "The Royal Arch", *P(93.0, ROYAL_FOOT + 4.0), tan_yaw(ROYAL_FOOT + 4.0), 6.0, 2.0, lines=[
    "A triumphal arch at the foot of the Royal Stair, carved with the realm's ten shields.",
    "Over it, where another king might have cut his victories: “He hath shewed thee, O man, what is good… to do justly, and to love mercy, and to walk humbly with thy God.” — Micah 6:8"])
add("cottage", "The Royal Stables", *P(126.0, 20.0), in_yaw(20), 12.0, 6.0, style="stone")
add("gate", "The North Gate", *P(RADII[0], 0.0), out_yaw(0), 7.0, 6.0)
add("gate", "The East Gate", *P(RADII[0], 45.0), out_yaw(45), 7.0, 6.0)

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

# the townhouses round the Lower City: two rows either side of the Ring Street (r 112), clear of the gates and the great buildings
TAKEN = [180, 140, 222, 102, 110, 250, 20, 0, 45, 72]
SPOTS = []
for a in range(0, 360, 12):
    if any(abs((a - t + 180) % 360 - 180) < 11 for t in TAKEN) or 150 < a < 210: continue
    for r in (100.0, 125.0):
        if len(SPOTS) < len(FOLK_AT_HOME): SPOTS.append((r, float(a)))
for i, ((r, a), (who, look, line)) in enumerate(zip(SPOTS, FOLK_AT_HOME)):
    nm = f"{who}'s House"
    b = add("cottage", nm, *P(r, a), (in_yaw(a) if r > 112 else out_yaw(a)) + jit(nm), 5.5, 4.6, style="town", storeys=2)
    b["home"] = dict(id=f"sg_home{i + 1}", trade={"The Baker": "baker", "The Weaver": "weaver", "The Cooper": "cooper", "The Herbalist": "beekeeper",
                     "The Shipwright": "carpenter", "The Apprentice": "smith", "The Old Sailor": "sailor", "The Retired Guard": "watch", "The Fishwife": "sailor"}.get(who, "family"),
                     bedrooms=["double", "single"], folk=[dict(name=who, look=look, at="hearth", lines=[line])])

# ---------------- the harbour below the Great Gate ----------------
SHORE = -189.0                                               # the top of the harbour basin cut below the Great Gate (plan.TERRACED dig)
QL = SHORE + 6.0                                             # the quay's face
add("stairs", "The Harbour Stair", 0.0, -153.0, 180, 6.0, 16.0, h0=-3.0, h1=SEA + 1.8)
add("quay", "The Royal Quay", 0.0, QL + 4.0, 90, 8.0, 110.0, level=SEA + 1.8, side=-1.0)
add("breakwater", "The West Mole", -56.0, QL - 36.0, 180, 6.0, 66.0)
add("breakwater", "The East Mole", 66.0, QL - 36.0, 180, 6.0, 66.0)
add("lighthouse", "The Harbour Light", 66.0, QL - 72.0, 0, 6.0, 6.0)
add("pier", "The Envoys' Pier", -28.0, QL - 18.0, 180, 4.0, 30.0)
add("ship", "The Seraph", 14.0, QL - 10.0, 90, 7.0, 26.0, rig="carrack", gang=[1.0, 3.0, SEA + 1.8])
add("ship", "The Gull", 40.0, QL - 10.0, 90, 6.0, 22.0, rig="carrack", gang=[1.0, 3.0, SEA + 1.8])
add("ship", "The Constance", 12.0, QL - 26.0, 270, 7.0, 24.0, rig="longship")
add("ship", "The Shield of Hearthvale", 42.0, QL - 28.0, 270, 6.0, 20.0, rig="longship")
add("ship", "A Ship from Over the Sea", -36.0, QL - 30.0, 180, 7.0, 24.0, rig="carrack", envoy=True)
add("slip", "The Shipwrights' Slip", 52.0, QL + 2.0, 180, 8.0, 22.0)
add("shed", "The Customs House", -26.0, -164.0, 0, 10.0, 6.0, resident="The Collector of Customs",
    lines=["Harbour dues, market dues, gate dues. Somebody has to count it all — and the King says to count it fairly."])
add("shed", "Warehouse 1", 22.0, -165.0, 0, 12.0, 7.0)
add("shed", "Warehouse 2", -50.0, -160.0, 20, 12.0, 7.0)
add("cottage", "The Harbourmaster's House", 40.0, -160.0, 340, 6.0, 5.0, style="stone", storeys=2, resident="Harbourmaster Joanna",
    lines=["Every ship in and out of Stormgate passes under my window. The fleet, the fishing boats, and now and then a sail from over the sea — envoys, merchants, once a queen."])

# ---------------- lanes ----------------
def arc_pts(r, a0, a1, step=8.0):
    n = max(2, int(abs(a1 - a0) / step) + 1)
    return [P(r, a0 + (a1 - a0) * k / (n - 1)) for k in range(n)]
DOOR = lambda n, o=None: v.door(n, o)
v.LANES = [
    arc_pts(112.0, 200.0, 160.0 - 360.0 + 360.0 - 360.0) if False else arc_pts(112.0, 160.0, -150.0),   # the Ring Street, from the courtyard's east side round by the north to its west side
    arc_pts(112.0, 160.0, ROYAL_FOOT),                                    # the Processional Way, from the courtyard to the Royal Stair
    [P(RADII[0] - 4, 0.0), P(112.0, 0.0)],                               # in at the North Gate
    [P(RADII[0] - 4, 45.0), P(112.0, 45.0)],                             # in at the East Gate
    [P(RADII[0] - 4, 180.0), P(98.0, 180.0)],                            # in at the Great Gate to the courtyard
    arc_pts(RR + 8.0, ROYAL_GATE, TEMPLE_FOOT - 360.0),                    # the Royal Way, round past the King's Hall to the Temple Stair
    arc_pts(RR + 8.0, TEMPLE_FOOT, 180.0, 10.0),                          # and on round to the mausoleum and the balcony behind it
    [P(RR + 8.0, 180.0), P(RADII[1] - 5.0, 180.0)],
    [P(30.0, 240.0), (0.0, -20.0), (0.0, -6.0)],                          # in the Temple court, to the cathedral door
]
v.RAMPS = [[(0.0, -146.0), (0.0, -160.0), (0.0, QL + 6.0)]]

# ---------------- folk ----------------
v.folk("Sir Wallace", "soldier", "The North Gate", near=P(132.0, 4.0), face_to=(0, 200), work=True, lines=["I guard the gate at dawn. The sunrise makes it a fair trade."])
v.folk("Sir Gareth", "soldier", "The East Gate", near=P(132.0, 49.0), face_to=(200, 200), work=True, lines=["Barracks rule one: never wake the Captain. Rule two: see rule one."])
# the Stablemaster out in front of the Royal Stables: he sends you out to the Royal Park (the steeplechase: menu 32)
v.folk("The Stablemaster", "peasant", "The Royal Stables", near=P(119.0, 20.0), face_to=P(100.0, 20.0), work=True, lines=[
    "The King's own horses, and they bite no less than any other."])
# the Marshal of the Lists at the Training Yard: she sends you out to the tiltyard (the joust: menu 31, LuminarListsMarshal)
v.folk("Dame Elspeth, Marshal of the Lists", "soldier", "The Training Yard", near=P(97.0, 112.0), face_to=P(100.0, 110.0), work=True, lines=[
    "The lists are open, knight, and the crowd is restless. Fancy a lance?"])
v.folk("Squire Matthew", "child", "The Guard Barracks", near=P(116.0, 98.0), face_to=P(125.0, 102.0), lines=["Sir! I polished your… wait. You're not Sir Aldric. I polished SOMEONE'S boots.", "One day I'll carry a sword THIS big! …Today it is mostly for pointing at things."])
v.folk("A citizen", "peasant", "The Fountain of the Ten", near=(-6.0, -108.0), face_to=(0, -112), lines=["We sleep safe behind the capital's walls."])
v.folk("A townswoman", "peasantF", "The Fountain of the Ten", near=(6.0, -116.0), face_to=(0, -112), lines=["The cathedral bells haven't rung since the dark came. Seven bells, silent. The city doesn't sound like itself."])
v.folk("A herald", "soldier", "The Fountain of the Ten", near=(0.0, -102.0), face_to=(0, -120), lines=["Hear ye! The King holds open court in his hall on the Royal Circle, and any subject may come and be heard. Any subject at all."])
v.folk("A monk on the steps", "brother", "Stormgate Cathedral", near=(0.0, -16.0), face_to=(0, 14), lines=["The cathedral's doors are barred from within, knight, and the whole capital prays outside them."])
v.folk("Sergeant Abner", "soldier", "The Royal Mausoleum", near=P(74.0, 176.0), face_to=P(64.0, 180.0), work=True, lines=[
    "The kings of Stormgate lie under here, and their guard. I don't like what I hear down there at night, knight. Singing, and something under it like thunder.",
    "There's a side place down there behind a storm-column's lightning. The old guard roll is in it: every name that ever kept the king's door, and the names of the people they kept. Nobody can get past that lightning. Not without the right shield."],
    after=["The storm-columns went quiet the day the cathedral was cleansed. The king came down here himself the next morning, to the tombs of his fathers, and then to hers. He stood a long time.",
           "The General walks the crypt with the king now, of an evening. They do not count the stones. They talk about the people."])
v.folk("Old Benaiah", "elder", "The Guard Barracks", near=P(118.0, 96.0), face_to=P(125.0, 102.0), lines=[
    "I served under the General's father in the guard. My brother Ira's buried in the royal crypt, with the guard. His shield's hung on his tomb.",
    "\"Who kept the gate and the people in it,\" they cut on it. He made them."])
v.folk("Leah the seamstress", "peasantF", "The Fountain of the Ten", near=(-10.0, -116.0), face_to=(0, -112), lines=[
    "My husband Uriah's in the guard. He went down into the crypt on his own to see what the noise was. He wouldn't wait for the others.",
    "The banners on the walls, knight? Every stitch mine. Royal blue is a hard dye to hold."])
v.folk("Harbourmaster Joanna", "peasantF", "The Royal Quay", near=(-6.0, QL + 2.0), face_to=(0, QL - 20), work=True, lines=["The Seraph and the Gull at the quay, the longships out on the moorings. Walk up a gangplank if you like, knight — the captains don't bite."])

# ---------------- the chapel and its general (chapter 8: General Ruth) ----------------
v.extra["chapel"] = dict(index=v.chapel["index"], general=v.chapel["general"], door=[
    "The great doors are barred from within. Behind them, very faintly, a congregation is singing — every voice a little apart from the rest.",
    "Someone in the capital may know another way in."],
    lines=["You came to me through the city's own people, knight. I kept the king's door ten years and never once asked after his soul.",
           "Ye also, as lively stones, are built up a spiritual house. Not the walls, knight. The people."])
HINT = {"A monk on the steps": "The cathedral's barred. Ask Sergeant Abner at the mausoleum on the Royal Circle: he hears things under there at night."}
for f_ in v.FOLK:
    if f_["name"] in HINT: f_["lines"] = [HINT[f_["name"]]] + f_["lines"]

v.plant("Oak", 8, 150, 175, test=lambda x, z: z > -140 and v.river_d(x, z) > 10)
v.check(plot=145, far={k: 230 for k in ("quay", "boat", "gate", "pier", "slip", "shed", "stairs")} | {"The Harbourmaster's House": 230, "breakwater": 290, "lighthouse": 290, "ship": 290})
v.write()
