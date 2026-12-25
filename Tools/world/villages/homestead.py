"""The Forest of Disillusionment and the Homestead meadow in it (Zak, Dec 2026).

"Mysterious, open to exploration ... places where you can use the shepherd's crook and the hammer from Ironhold ... river
crossings ... bridges and logs and finding caves ... keeping all the people and secrets previously in there", and "the
homestead can't be accessed except by the path entrance after you've received the key" (King Karl gives it, after you
bring Madison home).

So: the meadow is ringed by old trees with a wall you can't see behind them, Aldric's bluff along its north side, and one
lane in, under two old trees that have grown into an arch at its south-west, with a gate the key opens. Round it, the
wood: two streams (a timber bridge, a ford of stepping stones, a fallen log, a stone bridge, a second log), the
woodcutters' camp, the hermit's pond and his bluff, the lost pilgrims, three caves, and the hidden places, each reached a
different way:
  the hammock grove and the glow-worm cave: across a gorge with the crook (vault it);
  the Mossy Span: walk a fallen log over its gorge;  the Stepping Rocks: jump two rock stacks;
  the Sword Glade: a log over one gorge, then a stack in the next;
  the rockfall cave and the east cleft (the short way south): Miriam's hammer.

Positions here are metres from the Homestead's centre (x east, z north); the plan's map units (y south) are turned into
them by U(). Writes homestead.json; build_world.py shapes the ground from it (the gorges, the bluffs, the lanes) and
Unity's menu 6 builds the rest (LuminarSceneBuilder.Disillusion.cs).
"""
import json, math, os
from vkit import META, HERE

MPU = 2.28
V = next(v for v in META["villages"] if v["name"] == "Homestead")
CX, CZ = V["x"], V["z"]
PX, PY = CX / MPU, 1400 - CZ / MPU          # the Homestead's centre in map units (150, 676)
def U(ux, uy): return [round((ux - PX) * MPU, 2), round((PY - uy) * MPU, 2)]
def Us(pts): return [U(*p) for p in pts]
def flat(pts): return [v for p in pts for v in p]
def yaw_to(a, b): return round(math.degrees(math.atan2(b[0] - a[0], b[1] - a[1])) % 360, 1)

B, LANES, FOLK, TREES, CLEAR = [], [], [], [], []
def put(kind, name, at, **kw):
    b = dict(kind=kind, name=name, x=at[0], z=at[1], yaw=kw.pop("yaw", 0.0), w=kw.pop("w", 4.0), d=kw.pop("d", 4.0)); b.update(kw); B.append(b); return b
def folk(name, look, at_name, off, face, lines, talk=None, **kw):
    f = dict(name=name, look=look, at=at_name, offset=off, face=face, lines=lines); f.update(kw)
    if talk: f["talk"] = talk
    FOLK.append(f); return f
def stage(need, lines, set_=None, gold=0, potions=0, toast=None, journal=None):
    s = dict(need=need, lines=lines)
    if set_: s["set"] = set_
    if gold: s["gold"] = gold
    if potions: s["potions"] = potions
    if toast: s["toast"] = toast
    if journal: s["journal"] = journal
    return s

# ---------------- the meadow's ring and its one gate ----------------
RING_R, BULGE = 74.0, 18.0          # round, but reaching north over Aldric's bluff so his falls and cave are inside
def ring_r(deg): return RING_R + BULGE * max(0.0, math.cos(math.radians(deg))) ** 3
GATE_DEG = 225.0
ring = []
for k in range(96):
    a = k * 3.75
    if abs(((a - GATE_DEG + 180) % 360) - 180) < 2.0: continue      # the gate's gap, built in Unity
    r = ring_r(a); ring.append([round(math.sin(math.radians(a)) * r, 2), round(math.cos(math.radians(a)) * r, 2)])
gate = [round(math.sin(math.radians(GATE_DEG)) * RING_R, 2), round(math.cos(math.radians(GATE_DEG)) * RING_R, 2)]
# the old trees of the ring: three staggered rows of trunks, thick enough to read as a wall of wood
for row, (dr, step) in enumerate([(-3.0, 4.2), (0.5, 4.6), (4.5, 5.0)]):
    for k in range(int(2 * math.pi * 80 / step)):
        a = (k + row * 0.37) * step / (2 * math.pi * 80) * 360
        if abs(((a - GATE_DEG + 180) % 360) - 180) < 9: continue
        r = ring_r(a) + dr
        kind = "Oak" if (k + row) % 3 else "Pine"
        TREES.append([round(math.sin(math.radians(a)) * r, 2), round(math.cos(math.radians(a)) * r, 2), kind])

# ---------------- the trails (graded lanes) ----------------
N_ARCH, S_ARCH = (150, 527), (150, 842)
TRAILS = {
    "north":  [N_ARCH, (150, 545), (149, 562), (148, 579), (148, 591), (143, 603), (132, 614), (118, 626), (106, 639), (100, 646)],
    "west":   [(148, 566), (134, 568), (120, 572), (108, 578), (101, 581.5), (101, 590.5), (98, 603), (97, 616), (98.5, 630), (100, 646)],
    "south":  [(100, 646), (98, 668), (99, 694), (106, 722), (118, 746), (134, 762), (148, 771), (150, 781), (150, 800), (150, 822), S_ARCH],
    "camp":   [(149, 563), (161, 562), (176, 559), (187, 557), (196, 551), (203, 546)],
    "east":   [(176, 559), (194, 568), (210, 577), (220.5, 588.6), (220.5, 597.2), (220, 614), (219, 630), (219, 641), (219, 652), (216, 670), (209, 688), (209, 710), (212, 728), (206, 750), (186, 763), (166, 769), (150, 771)],
    "gate":   [(150, 771), (146, 754), (140, 736), (133, 716), (127, 706), (125.2, 700.8)],
    "inside": [(128.9, 697.1), (134, 691), (141, 684), (147, 678)],
    "grove":  [(113, 575), (107, 565), (103.6, 555.5)],
    "sword":  [(146, 598), (156, 603), (164.8, 608.1)],
    "rocks":  [(150, 792), (142, 791), (135.7, 790)],
    "porch":  [(150, 799), (160, 799), (168, 798.5)],
    "caveC":  [(150, 824), (162, 825), (171, 825)],
    "cards":  [(150, 811), (138, 815), (124, 816), (110, 815), (104.5, 814)],
    "brook":  [(118, 746), (110, 759), (105, 769), (104.6, 773.6)],
    "brookS": [(104.4, 783.6), (103, 796), (101.5, 807)],
    "caveB":  [(212, 724), (203, 727), (194.4, 729.2)],
    "span":   [(165, 561.5), (167.5, 565.5)],
}
for k, pts in TRAILS.items(): LANES.append(dict(points=flat(Us(pts))))

# ---------------- the shaped ground: bluffs, the east ridge, the gorges ----------------
RIDGES = [
    dict(name="Aldric's Bluff", points=flat(Us([(124, 638), (150, 637), (176, 638)])), height=12.0, half=17.0),   # behind the falls
    dict(name="The Long Ridge W", points=flat(Us([(178, 652), (200, 644), (214.4, 641.2)])), height=9.0, half=9.0),   # meadow to river:
    dict(name="The Long Ridge E", points=flat(Us([(223.6, 640.4), (232, 640), (252, 641)])), height=9.0, half=9.0),   # the cleft between
    dict(name="Abiel's Bluff", points=flat(Us([(78, 620), (86, 616)])), height=7.0, half=9.0),                     # beside the pond
]
GORGES = []   # rings: centre (metres), radius of the gorge's middle, half-width, depth
def gorge(name, at_u, r, half, depth, crossing, cross_deg, **kw):
    c = U(*at_u); g = dict(name=name, x=c[0], z=c[1], r=r, half=half, depth=depth, crossing=crossing, deg=cross_deg); g.update(kw); GORGES.append(g)
    CLEAR.append([c[0], c[1], r + half + 2.0]); return g
G_GROVE = gorge("The Hammock Grove", (99, 546), 15.0, 3.4, 5.0, "crook", 154)
G_SPAN  = gorge("The Mossy Span", (170, 575), 12.0, 3.0, 6.0, "log", 330)
G_ROCKS = gorge("The Stepping Rocks", (126, 790), 12.0, 4.0, 7.0, "stacks2", 90)
G_SWORD = gorge("The Sword Glade", (178, 614), 24.0, 3.0, 6.0, "log", 294)
G_SWORD2 = dict(name="The Sword Glade (inner)", x=G_SWORD["x"], z=G_SWORD["z"], r=13.0, half=3.3, depth=6.0, crossing="stack1", deg=294); GORGES.append(G_SWORD2)
G_CAVEB = gorge("The Glow-worm Knoll", (186, 734), 13.0, 3.4, 7.0, "crook", 60)
TRENCHES = []
for g in GORGES:
    pts = [[round(g["x"] + math.sin(math.radians(a)) * g["r"], 2), round(g["z"] + math.cos(math.radians(a)) * g["r"], 2)] for a in range(0, 361, 10)]
    TRENCHES.append(dict(name=g["name"], points=flat(pts), depth=g["depth"], half=g["half"]))

# ---------------- the pieces Unity builds ----------------
def rim(g, deg, out=True, extra=0.0):
    r = g["r"] + (g["half"] + extra) * (1 if out else -1)
    return [round(g["x"] + math.sin(math.radians(deg)) * r, 2), round(g["z"] + math.cos(math.radians(deg)) * r, 2)]
for g in GORGES:
    put("gorge", g["name"], [g["x"], g["z"]], w=g["r"], d=g["half"], h0=g["depth"], style=g["crossing"], yaw=g["deg"])

# the crossings of the streams (Unity finds the water and the banks)
put("timberbridge", "The Woodcutters' Bridge", U(148, 585), yaw=180.0, w=2.6, d=16.0,
    lines=["Good oak, pegged, not nailed. Someone has cut a little axe into the rail post, and the letters B, W and T."])
put("ford", "The Ford", U(101, 586), yaw=180.0, w=1.2, d=13.0)
put("felled", "The Fallen Log (east)", U(220.5, 593), yaw=180.0, w=1.0, d=14.0, style="river",
    lines=["A great trunk that came down across the beck in a storm. The woodcutters trimmed its branches and left it where it fell."])
put("stonebridge", "The Saltwood Bridge", U(150, 776), yaw=180.0, w=3.2, d=16.0)
put("felled", "The Fallen Log (Saltwood)", U(104.5, 778.6), yaw=180.0, w=0.9, d=14.0, style="river")
# the hermit's bluff: a ladder up its east end, a chest on top
put("ladderbluff", "Abiel's Bluff", U(86, 616), yaw=yaw_to(U(78, 620), U(86, 616)), w=6.0, d=7.0, h0=7.0)
put("chest", "The Bluff Chest", U(81, 618.5), yaw=200.0, style="gold", w=70,
    lines=["An old tin box under the moss on top of the bluff: seventy gold, and a fishing fly tied with red thread."])
# the meadow: the gate, Aldric's falls and his cave behind them (inside the ring)
put("homegate", "The Homestead Gate", gate, yaw=(GATE_DEG + 180) % 360, w=4.0, d=2.0, label="homestead:key")
put("aldricfalls", "Aldric's Falls", U(150, 646.4), yaw=180.0, w=5.0, d=4.0)
# the woodcutters' camp, the rockfall and the cave behind it, the east cleft and its log-pile
camp = U(190, 555)
put("camp", "The Woodcutters' Camp", camp, yaw=225.0, w=14.0, d=12.0)
put("cave", "The Rockfall Cave", U(214, 538), yaw=225.0, w=12.0, d=10.0, style="A", label="rockfall",
    lines=["A fall of rock, big as a cart, square across the track. It came down in some storm and no one has had the strength to move it.", "(A smith's hammer, swung hard, would break it.)"])
put("logpile", "The East Cleft", U(219, 640.8), yaw=0.0, w=10.0, d=3.0,
    lines=["Trunks, fallen across the cleft and jammed together, too heavy to lift and too green to burn.", "(A heavy hammer could split them apart.)"])
put("cave", "The Glow-worm Cave", rim(G_CAVEB, 240, False, 7.6), yaw=60.0, w=8.0, d=6.0, style="B")
put("cave", "The Fox Hole", U(176, 824), yaw=270.0, w=10.0, d=9.0, style="C")
# the hidden places
gr = [G_GROVE["x"], G_GROVE["z"]]
put("hammock", "The Hammock", [gr[0] - 2.0, gr[1] + 1.0], yaw=90.0, w=4.6, d=1.4)
for g, verse, seat_line, chest_gold, keepsake in [
        (G_SPAN, ["“He maketh me to lie down in green pastures: he leadeth me beside the still waters. He restoreth my soul.”", "— Psalm 23:2–3, cut deep, the letters soft with moss."],
         "the Mossy Span", 140, "And under the coins, a pressed flower between two squares of bark — someone's keepsake, left for whoever came next."),
        (G_ROCKS, ["“Thy word is a lamp unto my feet, and a light unto my path.”", "— Psalm 119:105, cut by someone who had just crossed the same rocks you did."],
         "the Stepping Rocks", 180, "And under the coins, a child's wooden whistle. It still sounds.")]:
    c = [g["x"], g["z"]]
    put("verse", g["name"] + " Stone", [c[0] - 3.0, c[1] + 3.5], yaw=160.0, lines=verse)
    put("seat", g["name"] + " Seat", [c[0] + 3.5, c[1] + 1.5], yaw=250.0,
        lines=["Light comes down through the leaves and lies on the moss. Nothing is asked of you here.", "(Rested: your strength is full.)"])
    put("chest", g["name"] + " Chest", [c[0] - 1.0, c[1] - 4.0], yaw=10.0, style="gold", w=chest_gold, lines=[f"{chest_gold} gold.", keepsake])
sw = [G_SWORD["x"], G_SWORD["z"]]
put("swordstone", "The Sword in the Stone", [sw[0] + 2.0, sw[1] + 2.5], yaw=225.0)
put("verse", "The Sword Glade Stone", [sw[0] - 4.5, sw[1] + 4.0], yaw=120.0,
    lines=["“For the word of God is quick, and powerful, and sharper than any twoedged sword, piercing even to the dividing asunder of soul and spirit.”", "— Hebrews 4:12, cut deep, the letters soft with moss."])
put("seat", "The Sword Glade Seat", [sw[0] - 3.5, sw[1] - 4.5], yaw=40.0,
    lines=["The water is so still it holds the sky. Across it the blade glows blue in the stone.", "(Rested: your strength is full.)"])
put("stillpool", "The Still Pool", [sw[0] - 5.0, sw[1] - 0.5], w=4.0, d=3.0)
# the pond: Abiel's stone and the sitting stone across the water
put("seat", "A Flat Stone by the Water", U(80.8, 632), yaw=100.0, d=7.0, label="forest:sat",
    lines=["The water is still. A fish rises somewhere and the rings go out and out. For a while you think about nothing at all — and then about everything, quietly.", "“Be still, and know that I am God.” — Psalm 46:10", "(Rested: your strength is full.)"])
put("standing", "A Standing Stone", U(126, 617), yaw=40.0,
    lines=["“Trust in the LORD with all thine heart; and lean not unto thine own understanding. In all thy ways acknowledge him, and he shall direct thy paths.”", "— Proverbs 3:5–6, cut by the trail where the fog is thickest."])
put("seat", "A Resting Stone", U(128.5, 620), yaw=210.0,
    lines=["You sit by the old stone and get your breath back. The fog is thinner here, or you are calmer.", "(Rested: your strength is full.)"])
# the lost axe, between the ford's stones
put("axe", "Wynn's Axe", U(101.6, 585.4), yaw=40.0)
# Mario's hut is a landmark (plan.py); Robby's tree, the card trail, Eldan's glade
robby = U(100, 813)
put("robbytree", "Robby's Tree", robby, yaw=90.0, w=4.4, d=4.4,
    lines=["You knock. Somewhere inside, a chair scrapes and somebody says “Don't touch the poker table.”", "(Robby's place under the tree is built next.)"])
cards = Us([(140, 813.5), (131, 815.5), (124, 816), (117, 815.8), (112, 815.2), (109, 815), (107, 814.6), (105.8, 814.2)])
for i, c in enumerate(cards): put("card", f"A Playing Card {i + 1}", c, yaw=(i * 47) % 360, w=0.5, d=0.7)
put("eldan", "Eldan's Glade", U(180, 798), yaw=270.0, w=15.0, d=15.0)
# the pilgrims' camp (they move: a follower script) and the two demons that wander the wood
pil = U(82, 712)
put("pilgrims", "The Lost Pilgrims", pil, yaw=60.0, w=4.0, d=3.0, wheel=U(*S_ARCH))
put("marker", "Mario's Door", U(216, 695))
put("demon", "A Fog Demon", U(88, 706), w=40, d=2)
put("demon", "A Fog Demon", U(164, 607), w=40, d=2)

# ---------------- the folk ----------------
folk("Foreman Bram", "peasant", "The Woodcutters' Camp", [0.0, -2.7], 0.0,
     ["Fire's always lit. Come and sit when you like."],
     talk=[
         stage(["forest:axe:found", "!forest:axe:paid"],
               ["That's Wynn's axe! He dropped it off the ford in the spring flood and swore he'd never see it again.",
                "Here — sixty gold and a flask for your trouble. And a bed by our fire, any night you want it.",
                "(“Whatsoever thy hand findeth to do, do it with thy might.” — Ecclesiastes 9:10)"],
               set_="forest:axe:paid", gold=60, potions=1, toast="Wynn's axe returned.  +60 gold  +1 flask",
               journal="In the Forest of Disillusionment I found the woodcutters' lost axe at the ford and brought it back to their camp. Foreman Bram gave me a place by their fire."),
         stage(["forest:gate:rockfall", "!forest:rockfall:paid"],
               ["You broke the rockfall? With a hammer? We've been hauling round it for two winters!",
                "The cart track's open again — and the old cave beyond it, the one the rock shut. Take this: a hundred and twenty gold and two flasks. You've saved our backs."],
               set_="forest:rockfall:paid", gold=120, potions=2, toast="The cart track is open.  +120 gold  +2 flasks"),
         stage(["!forest:axe:asked"],
               ["A knight! Out here in the fog? Sit, sit, warm your hands.",
                "We cut timber for the bridges — the big one on the trail is ours, and the log over the river to the east fell on its own and we just trimmed it.",
                "If you're going down by the ford to the west, keep an eye out: Wynn dropped his axe there in the spring flood. He's been sulking since.",
                "And the cart track east is shut by a rockfall. Can't shift it. Not without a hammer worth the name."],
               set_="forest:axe:asked"),
         stage(["!forest:axe:paid"], ["The axe went in off the ford stones, west of here. If the water's low you might see it."]),
         stage(["!forest:gate:rockfall"], ["That rockfall on the cart track, east — if you ever come by a hammer heavy enough, we'd be glad of you."]),
     ])
folk("Wynn the woodcutter", "farmer", "The Woodcutters' Camp", [-2.7, 0.0], 90.0,
     ["Lost my axe off the ford in the flood. Best axe I ever had. Don't laugh."],
     talk=[stage(["forest:axe:paid"], ["My axe! I'd know that nick in the haft anywhere. Bless you."])])
folk("Tam the sawyer", "peasant", "The Woodcutters' Camp", [5.7, -1.0], 90.0,
     ["Fog never lifts in here, you know. Folk get turned round in it and walk in circles for days.",
      "A family came through last week going to Saltmere for a wedding. Went south-west off the trail, I think. Hope they found their way."],
     work=True)
folk("Old Abiel", "elder", "A Flat Stone by the Water", [35.5, 2.5], 270.0,
     ["Shh — you'll frighten the fish. Not that there are any. I've been coming here forty years and I've caught three.",
      "I don't come for the fish. I come because it's quiet. Sit on that stone across the water a while, knight. “Be still, and know that I am God.”",
      "And if you're the sort who goes looking for things: my brother strung a hammock in a grove across the ravine, north-west, years ago. You'd need a shepherd's crook to cross. Best sleep of my life."],
     talk=[stage(["eldan:fish:on", "!has:goldenfish"], ["Eldan sent you after the golden one? Ha! Forty years I've watched for it. Seen it twice. Never had it on the line.",
                 "Fish from the flat stone, there by the water. Sit, cast, and don't look at the float. It comes when you've stopped wanting it."]),
           stage(["has:goldenfish", "!eldan:fish:done"], ["You had it? The golden one? Well, I'll be. Take it to the old man in his glade before it pines for the water."]),
           stage(["forest:sat"], ["You sat. Good. Most people never do.", "My brother's hammock is still in that grove across the north-west ravine, I expect. A shepherd's crook will get you over."])],
     sit=False)
folk("Old Man Mario", "elder", "Mario's Door", [0.0, 0.0], 180.0,
     ["Ah — a reader, or one who will be. Come in out of the fog.",
      "Twenty-four letters, and you know some already: our own alphabet came from these. Say the name, then the sound, then draw it with your finger on the table. Three times each.",
      "(Mario's Greek lessons come with his hut, later.)"])
folk("Eldan the Sage", "elder", "Eldan's Glade", [3.0, 0.0], 270.0,
     ["Ah... a knight walks the old wood. Few find my glade — fewer still by accident. Sit; the trees are patient.",
      "In time I can teach you to raise more than one companion — when a steed has grown to its fullness, send it home to the barn with honor and raise another at your side."])

# ---------------- out ----------------
lay = dict(village="Homestead", centre=[CX, V["y"], CZ], look="valley", sea=0.0, buildings=B, lanes=LANES, rails=[], walls=[], folk=FOLK,
           terrain=dict(relief=[], pads=[], grade=[dict(points=L["points"], inner=2.2, outer=5.5) for L in LANES],
                        clear=CLEAR + [[*U(190, 555), 16.0], [*U(180, 798), 19.0], [*U(100, 813), 9.0], [*U(82, 712), 7.0], [*U(126, 617), 5.0], [*U(80.8, 632), 4.0]],
                        ridges=RIDGES, trenches=TRENCHES),
           trees=TREES, ring=dict(points=flat(ring), gate=gate, flag="homestead:key"),
           forest=dict(poly=flat(Us([(62, 520), (210, 518), (246, 600), (232, 720), (200, 830), (100, 846), (55, 760), (56, 620)])),
                       clear=flat([[0, 0, 95.0]] + [[g["x"], g["z"], g["r"] - g["half"]] for g in GORGES if "inner" not in g["name"]] + [[*U(180, 798), 15.0], [*U(190, 555), 9.0]])))
json.dump(lay, open(os.path.join(HERE, "homestead.json"), "w"), indent=1, ensure_ascii=False)
print(f"Homestead and the forest: {len(B)} pieces, {len(LANES)} lanes, {len(FOLK)} folk, {len(TREES)} ring trees, {len(GORGES)} gorges")
