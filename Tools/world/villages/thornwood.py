"""Thornwood for the new world: the browser's village up in the trees (villages.py THORNWOOD, engine/treetops.js) in its
new plot in the deep wood, where the Thorn River runs through on its way south-west.

The plan (chapter 4):
  five giant trees on the east bank, each with its deck of planks and a stair winding up its trunk, the houses built on
  the decks, and rope bridges between them that sway as you cross; the greatest is the Chapel Oak, the chapel on its deck.
  On the ground: the road, the fire-ring where the hunters sit of an evening, the Hollow Log Inn, the Woodcutter's Trade,
  the Hunter's Lodge and the Forester's Hut, and the lumber yard with its saw-pit and stacks.
  West over the river, out in the deep wood, the Old Stones: a ring older than the village round a sunken stone court (a drum of old stone, like a Skyrim barrow) with
  a stair going down into the root-crypts.
Run it, then build_world.py, then draw_plan.py thornwood.
"""
import math
from vkit import Village, face, jit

v = Village("Thornwood", look="forest")
add, local = v.add, v.local

# --- the giant trees: (name, x, z, deck height, deck radius) ---
TREES = [("The Chapel Oak", 42.0, -6.0, 14.0, 17.0), ("The Stair Pine", 12.0, -42.0, 10.0, 8.0), ("The Burner's Beech", 58.0, -56.0, 11.0, 9.0),
         ("The Lookout Fir", 84.0, 10.0, 16.0, 7.5), ("The Trapper's Ash", 38.0, 44.0, 12.0, 9.0),
         ("The Lodge Tree", 70.0, -26.0, 12.0, 9.0), ("The Forester's Tree", 88.0, -42.0, 13.0, 9.0)]   # the browser's: the hunters and the forester live up the trees too
for nm, x, z, h, r in TREES:
    add("bigtree", nm, x, z, 0, 5.0 if "Oak" in nm else 3.8, 3.8, deck=0, deckH=h, deckR=r, label=nm.replace("The ", ""))
T = {nm: (x, z, h, r) for nm, x, z, h, r in TREES}
def ON(tree, ang, dist):
    """a point on a tree's deck: ang degrees from north (clockwise), dist from the trunk"""
    x, z, h, r = T[tree]; a = math.radians(ang)
    return round(x + math.sin(a) * dist, 2), round(z + math.cos(a) * dist, 2)

# --- the houses on the decks (their floor is the deck), facing the trunk's stair-head ---
co = T["The Chapel Oak"]
add("chapel", "Thornwood Chapel", *ON("The Chapel Oak", 250, 8.5), 160, 5.5, 8.0, deck=co[2])
add("cottage", "The Trapper's Treehouse", *ON("The Trapper's Ash", 90, 3.5), 270, 4.0, 3.4, style="tree", deck=T["The Trapper's Ash"][2])
add("cottage", "The Charcoal-Burner's Treehouse", *ON("The Burner's Beech", 300, 3.6), 120, 4.0, 3.4, style="tree", deck=T["The Burner's Beech"][2])
add("cottage", "The Lookout", *ON("The Lookout Fir", 0, 2.6), 180, 3.0, 2.6, style="tree", deck=T["The Lookout Fir"][2])
add("cottage", "The Hunter's Lodge", *ON("The Lodge Tree", 60, 3.6), 240, 4.0, 3.4, style="tree", deck=T["The Lodge Tree"][2])
add("cottage", "The Forester's Hut", *ON("The Forester's Tree", 200, 3.6), 20, 4.0, 3.4, style="tree", deck=T["The Forester's Tree"][2])

# --- the rope bridges, deck to deck ---
def rope(a, b):
    xa, za, ha, ra = T[a]; xb, zb, hb, rb = T[b]
    d = math.hypot(xb - xa, zb - za); ux, uz = (xb - xa) / d, (zb - za) / d
    p0 = (xa + ux * (ra - 0.6), za + uz * (ra - 0.6)); p1 = (xb - ux * (rb - 0.6), zb - uz * (rb - 0.6))
    add("ropebridge", f"Rope Bridge ({a.replace('The ', '')} – {b.replace('The ', '')})", (p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2, face(*p0, *p1),
        1.6, math.hypot(p1[0] - p0[0], p1[1] - p0[1]), deck=(ha + hb) / 2, h0=ha, h1=hb)
for a, b in [("The Stair Pine", "The Chapel Oak"), ("The Chapel Oak", "The Burner's Beech"), ("The Chapel Oak", "The Lookout Fir"), ("The Chapel Oak", "The Trapper's Ash"),
             ("The Chapel Oak", "The Lodge Tree"), ("The Lodge Tree", "The Forester's Tree")]:
    rope(a, b)

# --- on the ground ---
add("firering", "The Fire-Ring", 18.0, 12.0, 0, 7.0, 7.0)
add("inn", "The Hollow Log Inn", 30.0, 24.0, 200, 8.0, 6.0, style="log", folk=[
    dict(name="The innkeeper", look="peasant", at="bar", lines=["Carved this inn from one great log. Rest well."]),
    dict(name="A patron", look="peasant", at="table", lines=["They carved this whole inn from one log, you know. ONE."]),
    dict(name="A guest", look="peasant", at="guest", lines=["The forest paths twist, but this hearth un-twists a body."]),
    dict(name="A hooded stranger", look="elder", at="corner", lines=["…", "Work for a blade like yours, if you have the stomach. Not tonight."]),
])
add("log", "The Woodcutter's Trade", 64.0, 40.0, 240, 6.0, 5.0, storeys=1, balcony=False, resident="The trader",
    lines=["Bows, axes, arrows — all forest-forged.", "Need arrows? Best in the realm, fletched with goose from the brook."])
add("well", "The Well", 24.0, 2.0, 0, 2.4, 2.4)
add("tent", "A Hunter's Tent", 48.0, 20.0, 200, 3.0, 3.0)
add("sawpit", "The Saw-Pit", 30.0, -78.0, 30, 6.0, 3.0)
add("woodpile", "Timber Stack", 44.0, -84.0, 30, 3.0, 1.2)
add("woodpile", "Timber Stack", 20.0, -90.0, 120, 3.0, 1.2)
add("woodpile", "Woodpile", 80.0, -4.0, 0, 3.0, 1.2)
add("bridge", "The Brook Bridge", -12.0, 5.0, 290, 2.6, 24.0)

# --- the Old Stones, out in the deep wood west of the river ---
add("stones", "The Old Stones", -98.0, 34.0, 90, 16.0, 16.0, label="THE OLD STONES",
    lines=["A ring of grey stones older than the village, leaning in toward each other. Inside it a drum of old stone is sunk in the forest floor, carved round its face, and in it a round court three metres down, open to the sky.",
           "A stair curves down the inside of its wall. In the west wall of the court is a door: the woodsmen's way down to their dead.",
           "The deer won’t cross the ring. The ground hums underfoot, low, like singing a long way down."])
v.pits = [dict(x=-98.0, z=34.0, r0=7.0, r1=7.9, depth=3.1)]   # the sunken court (its drum of stone stands over the steep edge)

# --- lanes ---
DOOR = lambda n, o=None: v.door(n, o)
STAIR = lambda t, ang=180, out=2.0: ON(t, ang, 2.4 + out)       # the foot of each tree's stair
v.LANES = [
    [(4, 4), (18, 4), (32, -4), STAIR("The Chapel Oak", 250)],
    [(18, 4), STAIR("The Stair Pine", 0)],
    [(-1, -20), (8, -30), STAIR("The Stair Pine", 270)],
    [(32, -4), (52, -24), STAIR("The Lodge Tree", 250)],
    [(52, -24), STAIR("The Burner's Beech", 330), (40, -66), (30, -72)],
    [(52, -24), (74, -44), STAIR("The Forester's Tree", 250)],
    [(28, 0), DOOR("The Hollow Log Inn", 1.0)],
    [(6, 16), (16, 34), STAIR("The Trapper's Ash", 250), (36, 52), (48, 52), DOOR("The Woodcutter's Trade", 1.2)],
    [(32, -4), (64, 2), STAIR("The Lookout Fir", 240)],
    [(-4, 2), (-26, 10), (-48, 18), (-70, 28), (-86.5, 34)],               # over the brook bridge, out to the Old Stones (to the steps up onto the drum)
]

# --- folk ---
v.folk("Ladder-keeper Mags", "peasantF", "The Chapel Oak", near=STAIR("The Chapel Oak", 250, 3.5), face_to=(18, 4), work=True, lines=[
    "Round and round the Stair Pine, knight, and across to the Chapel Oak. Mind your feet on the turn.",
    "The high decks have stairs round the trunks. Mind the bridges. They sway. That’s how you know they’re good rope."])
v.folk("Hunter Esau", "peasant", "The Fire-Ring", near=(22.0, 15.0), face_to=(18, 12), lines=[
    "I followed a hart out past the brook last week, right to the Old Stones. It stopped dead at the edge of the ring and would not go in — stood there trembling, and then it ran.",
    "The deer won’t cross the ring. Never would. But they used to graze up to it.",
    "And there’s singing in the ground there, of a night. Low. Like it comes up out of the sunken court."],
    after=["The deer graze in the ring again. I saw a doe drink from the brook by the Stones this morning."])
v.folk("Sawyer Hannah", "peasantF", "The Saw-Pit", near=(36.0, -74.0), face_to=(30, -78), work=True, lines=[
    "When we fell timber out west by the Old Stones, every stroke of the axe comes back up out of the ground — a beat late.",
    "Like something down there is knocking back.", "The lads won’t cut west of the brook now. I don’t blame them."],
    after=["We’re cutting west of the brook again. The axe-strokes only come back off the trees now, the way they should."])
v.folk("Woodcutter Gideon", "peasant", "The Saw-Pit", near=(24.0, -82.0), face_to=(30, -78), work=True, lines=["Fell one, plant two. That’s the Thornwood law, and the wood’s still here, isn’t it."])
v.folk("A hunter", "peasant", "The Fire-Ring", near=(22.0, 9.0), face_to=(18, 12), lines=["The old trees remember everything, they say.", "Keep to the trail — the deep woods aren't safe."])
v.folk("A huntress", "peasantF", "The Fire-Ring", near=(14.0, 16.0), face_to=(18, 12), lines=["Saw a demon prowling the treeline. Be careful."])

# --- inside the homes ---
def home(name, id_, trade, bedrooms, folk, find_at=None, kind=None, who=None, lines=None, journal=None, give=""):
    b = v.get(name); b["home"] = dict(id=id_, trade=trade, bedrooms=bedrooms, folk=folk)
    if kind: b["home"]["find"] = dict(kind=kind, who=who, lines=lines, journal=journal, give=give, at=find_at)
home("The Hunter's Lodge", "tw_home1", "trapper", ["double", "single"], [dict(name="The huntmaster", look="peasant", at="hearth", lines=["A true hunter walks silent. Learn it."])],
     "shelf", "horn", "A hunting horn", [
     "A ram’s-horn hunting horn on the mantel, its mouthpiece worn smooth.",
     "Scratched round its bell: “As the hart panteth after the water brooks, so panteth my soul after thee, O God.” — Psalm 42:1"],
     "The huntmaster of Thornwood blows a ram’s horn scratched with Psalm 42:1: “As the hart panteth after the water brooks.”")
home("The Forester's Hut", "tw_home2", "builder", ["single"], [dict(name="The forester", look="peasant", at="hearth", lines=["The woods provide for those who respect them.", "Fell one, plant two. I’ve planted four thousand. I keep a tally on the doorpost."])],
     "trade", "seed", "A bag of acorns", [
     "A bag of acorns gathered for planting, a tally-stick beside it notched to the end.",
     "Burned into the stick: “He shall be like a tree planted by the rivers of water.” — Psalm 1:3"],
     "Thornwood’s forester keeps his planting tally on a stick burned with Psalm 1:3: “like a tree planted by the rivers of water.”")
home("The Trapper's Treehouse", "tw_home3", "trapper", ["single", "twin"], [dict(name="Trapper Ruth", look="peasantF", at="hearth", lines=[
     "Mind your head on the snares. Rabbit, mostly — and once a fox who stole the lot.",
     "Benji sleeps up in the crook of the tree when it’s warm. Says he can see the Old Stones from there."])])
home("The Charcoal-Burner's Treehouse", "tw_home4", "family", ["double", "single"], [dict(name="Burner Amos", look="peasant", at="hearth", lines=[
     "Smoke in my beard, soot in my bread. The best charcoal in the realm comes off my mound.",
     "I sleep up here to be clear of the smoke. And of whatever walks the wood at night."]),
     dict(name="Burner’s boy Caleb", look="child", at="right", lines=["Up here we sleep above the smoke and the wolves both. My grandfather built this deck, and his father the one below it."])],
     "chest", "book", "A sooty prayer book", [
     "A little prayer book black with soot at the edges, the ribbon at the same place it has always been.",
     "“The burning bush… and the bush was not consumed.” — Exodus 3:2. Amos has underlined “not consumed” twice."],
     "Burner Amos of Thornwood keeps a sooty prayer book marked at Exodus 3: the bush that burned and “was not consumed.”")
v.get("The Lookout").update(resident="Benji", lines=[
    "From up here you can see over the trees to the Old Stones! At night there’s a light down in the middle of the ring — low and blue, like a candle down in the sunken court.",
    "Ma says it’s marsh-fire. There isn’t any marsh."])
v.folk("Brother Hollis", "brother", "The Chapel Oak", near=ON("The Chapel Oak", 140, 9.0), face_to=ON("The Chapel Oak", 250, 8.5), lines=[
    "I sweep the deck before the chapel every morning, though no one can go in. Roots have grown over the door, knight — up here, fifty feet from the ground."], deck=co[2])

# --- the chapel and its general (chapter 4: General Deborah) ---
v.extra["chapel"] = dict(index=v.chapel["index"], general=v.chapel["general"], door=[
    "The doors are barred from within. Roots have grown over the threshold — and they are moving, very slowly.",
    "Perhaps someone down in the village knows another way in."],
    lines=["You came up through the root-crypts. I heard every root you cut, knight, and every one of them was mine.",
           "The thorns grew from my own heart. Pruned now — and blooming, slowly."])
HINT = {"Ladder-keeper Mags": "The chapel up in the Oak’s been barred since the roots came. Ask Hunter Esau at the fire-ring what he saw at the Old Stones."}
for f_ in v.FOLK:
    if f_["name"] in HINT: f_["lines"] = [HINT[f_["name"]]] + f_["lines"]

v.folk("A woodcutter", "peasant", "The Forester's Tree", ["Timber's the lifeblood of Thornwood."], near=ON("The Forester's Tree", 110, 6.5), face_to=ON("The Forester's Tree", 110, 12), deck=T["The Forester's Tree"][2])
v.folk("A woodcutter", "peasant", "The Woodcutter's Trade", ["Need arrows? The trade post has the finest."], near=(58.0, 33.0), face_to=(64, 40))
# the givers of the root-crypts' errands (the browser's side quests): old Gideon by the saw-pit, Tirzah the forager under
# the Trapper's Ash, Brother Ash at the foot of the Chapel Oak's stair
v.folk("Old Gideon the woodsman", "elder", "The Saw-Pit", near=(29.0, -70.0), face_to=(35, -80), lines=[
    "My grandfather planted half the trees you can see from here. I've only felled them. That's how it goes, he'd say: one plants, another reaps."],
    after=["New haft on the old head. It swings like it remembers him."])
v.folk("Tirzah the forager", "peasantF", "The Trapper's Ash", near=(30.0, 38.0), face_to=(38, 44), lines=[
    "Mushrooms, roots, honey from the hollow oaks. The wood feeds you if you know where to look."],
    after=["Abel's grubbing turnips now. Up here. In the daylight. Where I can see him."])
v.folk("Brother Ash", "brother", "The Chapel Oak", near=STAIR("The Chapel Oak", 215, 3.2), face_to=(18, 4), lines=[
    "The roots came in under the chapel and we went up into the branches. The brothers are good at going up. It's going down we never learned."],
    after=["We use the old cup on the Lord's day. Plain wood. It holds just as much."])
v.clear += [[-98.0, 34.0, 16.0]]
# the land: no longer the flat plot every village gets. It rises gently east from the river; the Chapel Oak stands on a
# low knoll at the heart of the village, the Lookout Fir on the rise to the east; the lumber yard lies in a hollow south.
v.relief = [dict(kind="slope", x=0.0, z=0.0, nx=0.88, nz=-0.48, d0=-5.0, d1=120.0, rise=5.0),
            dict(kind="hill", x=42.0, z=-6.0, r=30.0, h=2.2), dict(kind="hill", x=86.0, z=10.0, r=26.0, h=2.8),
            dict(kind="hill", x=38.0, z=44.0, r=18.0, h=1.0), dict(kind="hill", x=34.0, z=-80.0, r=24.0, h=-1.4)]
v.plant("Oak", 16, 30, 110, test=lambda x, z: v.river_d(x, z) > 6)
v.plant("Pine", 20, 40, 120, test=lambda x, z: v.river_d(x, z) > 6)
v.plant("Thornwood giant", 6, 80, 130, test=lambda x, z: v.river_d(x, z) > 10)
v.check(plot=110, far={"stones": 140, "bridge": 140})
v.write()
