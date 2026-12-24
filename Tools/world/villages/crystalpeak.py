"""Crystalpeak for the new world: the monastery on the mountain (Zak, Dec 2026: "lightly fortified, but more monastic and
quiet, a serene mountaintop village", against Hellgate's fortress across the valley; after Sinai, Athos, Rila, Meteora).
Over the browser's mountain hold (villages.py CRYSTALPEAK, engine/crystalpeak.js V378) on its
saddle high on the mountain, the Crystal Lake below it to the east, the cliff behind it to the north and west.

The plan (chapter 6):
  the plaza on the saddle where the stair-roads come up; the Mountain Cathedral on its own raised platform against the
  rock to the north; granite houses cut into the cliff on the west, their fronts carved in the rock; the narrow green
  terraces stepping down the mountain to the south-east, and the Terrace-Farmer's house over them; at the town's western
  end the snowmelt falls off the cliff into a pool, and behind the falling water a cave goes down into the crypts.
  Up the lift (world: the Crystalpeak Lift) on the ledge under the summit, the hot spring steams beside the Warm Hearth.
Monastic, not fortified: the Pilgrims' Gate where the Crystal Stair comes up (one arch, a bell-rope, a porter; the
cliffs are the walls), the Lake Gate on the east road; the cloister round the cathedral (Rila's: two storeys of cells
behind arcades and a wooden gallery), the refuge tower in its corner with the bell; cells cut into the cliff with
timber balconies over the drop (Athos), hermits' caves high on the rock up their ladders (Meteora); herb gardens,
beehives and the orchard on the terraces; the stations of the cross along the path out to the lookout over the lake;
and in the west cliff the brothers' little crystal mine, whose crystal they carry down to sell in the markets.
Run it, then build_world.py, then draw_plan.py crystalpeak.
"""
import math
from vkit import Village, face, jit

v = Village("Crystalpeak", look="mountain")
add, local = v.add, v.local
LIFT = [m - c for m, c in zip((1340.64, 2712.54), (v.CX, v.CZ))]   # the lift's foot, kept clear

# --- the plaza on the saddle ---
v.square = dict(x=12.0, z=0.0, w=28.0, d=20.0, yaw=180.0)
add("well", "The Plaza Fountain", 12.0, 0.0, 0, 2.6, 2.6)
add("board", "The Notice Board", 24.0, -8.0, 0, 1.8, 0.3)
for i, x_ in enumerate((-1.0, 25.0)):
    add("banner", f"Plaza Banner {i + 1}", x_, 9.5, 180, 0.4, 0.4)

# --- the Mountain Cathedral on its platform, in the cloister (Rila's): cells round three sides, the refuge tower ---
add("cloister", "The Cloister", 0.0, 34.0, 180, 48.0, 46.0, level=1.0)
add("platform", "The Cathedral Platform", 2.0, 36.0, 180, 22.0, 26.0, level=2.0)
add("chapel", "The Mountain Cathedral", 2.0, 36.0, 180, 9.5, 14.0, style="cathedral")
add("refugetower", "The Refuge Tower", -13.0, 47.0, 180, 6.5, 6.5, level=1.0, resident="The bell-ringer", lines=[
    "Seven storeys and one door, and that one up a ladder. The brothers built it for the raids, long ago. Now it holds the bell.",
    "I ring the hours. Lauds at first light, vespers when the sun goes behind the peak. You'll hear it all the way down the Stair."])

# --- the gates: the Pilgrims' Gate at the head of the Crystal Stair, the Lake Gate on the east road (one arch each; the
# cliffs and the drop are the walls) ---
add("pgate", "The Pilgrims' Gate", -15.0, -28.5, 208.0, 5.0, 3.0, lines=["The Pilgrims' Gate. A bell-rope hangs by the arch: ring, and a brother comes."])
add("pgate", "The Lake Gate", 38.0, -18.2, 115.6, 5.0, 3.0)

# --- houses cut into the rock on the west, and the Abbot's beside the cathedral ---
add("cottage", "The Guide's Cave-House", -40.0, 28.0, 100, 5.5, 4.0, style="granite")
add("cottage", "The Herbalist's Cave-House", -42.0, 6.0, 90, 5.5, 4.0, style="granite")
add("cottage", "The Monk's Cell", -32.0, 48.0, 140, 4.0, 3.4, style="granite")
add("cottage", "The Abbot's Quarters", 35.0, 42.0, 270, 5.5, 4.6, style="granite")
add("cottage", "The Pilgrim's Supply", 42.0, 22.0, 220, 5.5, 4.6, style="granite", resident="The quartermaster",
    lines=["Warm cloaks, climbing gear, blessed oil.", "Going up the Crystal Stair? Take the cloak. Don’t argue. Everyone argues and then comes back for the cloak."])

# --- the brothers' cells cut into the west cliff, timber balconies hanging over the drop (Athos), and the hermits' caves
# high on the rock up their ladders (Meteora) ---
for i, (x_, z_, y_, nm) in enumerate([(-56.0, 54.0, 115, "Brother Anselm's Cell"), (-66.0, 38.0, 100, "Brother Mark's Cell"),
                                      (-78.0, 62.0, 110, "The Hermit's Cave"), (-74.0, 80.0, 130, "The High Hermitage")]):
    add("hermitage", nm, x_, z_, y_, 4.0, 3.6, level=round(v.ground(x_, z_) - 0.8, 1), small=(i >= 2))
# --- the brothers' crystal mine: a timbered adit into the west cliff (the crystal goes down the Stair to the markets) ---
add("adit", "The Crystal Mine", -72.0, -6.0, 90, 5.0, 4.0, lines=[
    "A timbered adit into the cliff, a lantern on a nail, a rail running in. Blue light far down it.",
    "The brothers' crystal mine. They carry the crystal down the Stair to sell in the markets of the plain."])
# --- the stations of the cross along the path out to the lookout over the lake ---
for i in range(7):
    t = i / 6.0; x_, z_ = 30.0 + 42.0 * t, -2.0 + 15.0 * t + math.sin(t * 3.1) * 5.0
    add("wayside", f"Station {i + 1}", x_ + 2.2, z_ + 1.5, 0, 1.0, 1.0, row=i + 1)
add("lookout", "The Lookout over the Lake", 78.0, 15.0, 90, 6.0, 4.0, lines=[
    "A stone bench and a great plain cross at the edge, where the mountain falls away to the lake. Across the valley, black on the far peak: Hellgate.",
    "“I will lift up mine eyes unto the hills, from whence cometh my help.” (Psalm 121:1)"])
# --- the herb garden by the herbalist's, and beehives on the terraces ---
add("garden", "The Herb Garden", -26.0, -6.0, 90, 9.0, 7.0)
for i, (x_, z_) in enumerate([(2.0, -46.0), (6.0, -49.0), (10.0, -52.0)]):
    add("hives", f"Beehives {i + 1}", x_, z_, 135, 2.4, 1.2)
add("stall", "The Brothers' Crystal Stall", 22.0, 8.0, 180, 3.4, 2.2)

# --- the terraces stepping down to the south-east, the farmer's house over them ---
add("cottage", "The Terrace-Farmer's House", 8.0, -34.0, 330, 5.0, 4.6, style="granite")
for i in range(4):
    add("terrace", f"Terrace {i + 1}", 26.0 + i * 9.0, -50.0 - i * 11.0, 135, 34.0, 8.0, level=-3.0 - i * 5.5)

# --- the falls at the town's western end, and the cave behind the falling water ---
add("falls", "Behind the Falls", -70.0, 22.0, 95, 8.0, 6.0, label="THE FALLS", lines=[
    "The spring’s overflow falls off the cliff into a pool, white and loud. Behind the falling water, a darkness in the rock — a cave mouth.",
    "Cold breathes out of it, colder than the snow, and far in, a blue light."])

# --- up on the ledge under the summit (by the lift): the hot spring and the Warm Hearth ---
add("pool", "The Hot Spring", -30.0, 104.0, 0, 14.0, 10.0, hot=True, level=50.0)
add("inn", "The Warm Hearth", 0.0, 104.0, 180, 8.0, 6.0, style="granite", level=50.0, folk=[
    dict(name="Hannah of the Warm Hearth", look="peasantF", at="bar", lines=[
        "The spring’s overflow runs off the edge and falls past the town. All winter it ran warm, and in the summer it froze. Backwards, knight.",
        "And at night there’s a light behind the falling water — blue as ice."],),
    dict(name="A patron", look="peasant", at="table", lines=["Hot spring first, warm bed after. Mountain wisdom."]),
    dict(name="A pilgrim", look="peasant", at="guest", lines=["A pilgrim, bound for the cross at the summit."]),
    dict(name="A hooded stranger", look="elder", at="corner", lines=["…", "Work for a blade like yours, if you have the stomach. Not tonight."]),
])

# --- lanes ---
DOOR = lambda n, o=None: v.door(n, o)
v.LANES = [
    [(-2, 8), (-20, 14), DOOR("The Herbalist's Cave-House", 1.2)],
    [(-20, 14), (-28, 28), DOOR("The Guide's Cave-House", 1.2)],
    [(-28, 28), (-22, 44), DOOR("The Monk's Cell", 1.2)],
    [(26, 10), (28, 30), DOOR("The Abbot's Quarters", 1.2)],
    [(12, -10), (2, 6), (2, 16)],                                                                     # through the cloister gate to the cathedral steps
    [(28, -2), (44, 4), (58, 12), (72, 13)],                                                          # the stations, out to the lookout
    [(-2, -6), (-30, -15), (-62, -6)],                                                                 # out to the mine
    [(-6, -12), (-15, -28)],                                                                          # down to the Pilgrims' Gate
    [(26, 10), DOOR("The Pilgrim's Supply", 1.0)],
    [(6, -10), DOOR("The Terrace-Farmer's House", 1.2)],
    [(22, -10), (26, -34), (38, -56), (48, -66), (58, -78)],                                          # down to the terraces
    [(-20, 14), (-40, 18), (-56, 22), (-62, 22)],                                                     # to the falls
]

# --- folk ---
v.folk("Pilgrim Silas", "elder", "The Plaza Fountain", near=(-4.0, 4.0), face_to=(12, 0), lines=[
    "When the wind drops you can hear it — singing, behind the falls. Through all that roar, clear as a bell.",
    "It isn’t the brothers. The brothers are all barred out of the cathedral like the rest of us."],
    after=["The singing behind the falls is the brothers now. They go in under the water every morning to say the hours with the dead."])
v.folk("Little Jesse", "child", "Behind the Falls", near=(-54.0, 18.0), face_to=(-70, 22), lines=[
    "I threw a snowball through the waterfall and it didn’t splash — it went THUNK! Like it hit a door! There’s a cave back there, I know it."],
    after=["I went behind the waterfall with Brother Ammon! There’s a cave, and steps, and it’s FREEZING."])
v.folk("Brother Ezekiel", "brother", "The Mountain Cathedral", near=(7.0, 15.0), face_to=(2, 36), lines=["I keep the cathedral steps clear of snow, though its doors are barred. Somebody must be ready for when they open."])
v.folk("A brother", "brother", "The Plaza Fountain", near=(18.0, 4.0), face_to=(12, 0), lines=["Peace be upon your journey, knight.", "Soak in the spring up the lift — it will mend your wounds."])
v.folk("Brother Porter", "brother", "The Pilgrims' Gate", near=(-11.0, -24.0), face_to=(-15, -29), lines=[
    "Peace, knight. You came up the Stair? Then you've earned the gate. Ring as you leave, and I'll know to pray you down.",
    "We have no soldiers. We have the cliff, and the door, and the Lord. It has been enough for three hundred years."])
v.folk("Brother Cyprian", "brother", "The Crystal Mine", near=(-64.0, -2.0), face_to=(-72, -6), work=True, lines=[
    "We cut a little crystal, enough for bread and lamp-oil. I carry it down the Stair myself; the traders in Dusthaven pay well for it.",
    "“Surely there is a vein for the silver… But where shall wisdom be found?” (Job 28:1, 12) Not in the vein, knight. I look up from it now and then.",
    "But we broke into a geode at the bottom, and something came up out of it. I've stopped going past the Cutting. If you go down, rest at our fire first."])
v.folk("Old Silas the guide", "elder", "The Guide's Cave-House", near=v.door("The Guide's Cave-House", 1.8), face_to=(-20, 14), lines=[
    "Forty years my father brought pilgrims up the Stair. I bring them up now. Fewer every year.",
    "Mind the ice on the turns, knight. And look back now and then. It's a long way you've come."])
v.folk("Sister Phoebe", "peasantF", "The Cloister", near=(-14.0, 8.0), face_to=(0, 20), lines=[
    "I keep the soup on in the cloister kitchen. Someone always comes in from the cold wanting it.",
    "The brothers work too hard. They think the cold is good for the soul. It is good for chilblains."])
v.folk("Sister Agnes", "peasantF", "Beehives 2", near=(3.0, -53.0), face_to=(6, -49), work=True, lines=["The bees don't mind the cold if you don't. Thyme honey, from the high meadows. Taste."])
v.folk("Brother Simeon", "brother", "The Brothers' Crystal Stall", near=(22.0, 5.0), face_to=(22, 8), lines=["Lamp-crystal for your lantern, knight; it takes the light and gives it back threefold. The proceeds keep the pilgrims' beds."])
v.folk("The hermit", "elder", "The Hermit's Cave", near=v.local(v.get("The Hermit's Cave"), 0.0, 2.6), face_to=v.local(v.get("The Hermit's Cave"), 0.0, 8.0), lines=[
    "Forty years on this rock. People think I came up here to get away from them. I came up to pray for them without being interrupted.",
    "Go down, knight. Your work is down there."])
v.folk("A sister", "peasantF", "The Plaza Fountain", near=(16.0, -5.0), face_to=(12, 0), lines=["The cold teaches patience. The spring teaches mercy."])

# --- inside the homes ---
def home(name, id_, trade, bedrooms, folk, find_at=None, kind=None, who=None, lines=None, journal=None, give=""):
    b = v.get(name); b["home"] = dict(id=id_, trade=trade, bedrooms=bedrooms, folk=folk)
    if kind: b["home"]["find"] = dict(kind=kind, who=who, lines=lines, journal=journal, give=give, at=find_at)
home("The Monk's Cell", "cp_home1", "widow", ["single"], [dict(name="Brother Benedict", look="brother", at="hearth", lines=["A simple cell. A quiet mind."])],
     "right", "book", "A psalter by the bed", [
     "A psalter on the bedside shelf, the candle beside it burned to a stub.",
     "Open at: “I will lift up mine eyes unto the hills, from whence cometh my help.” — Psalm 121:1. The next line is underlined: “My help cometh from the LORD.”"],
     "Brother Benedict of Crystalpeak keeps his psalter open at Psalm 121 — and underlines the second line: “My help cometh from the LORD.”")
home("The Abbot's Quarters", "cp_home2", "watch", ["single", "study"], [dict(name="The Abbot", look="elder", at="hearth", lines=["The spring is a gift. Use it, then go in strength."])])
home("The Guide's Cave-House", "cp_home3", "trapper", ["double", "single"], [dict(name="Guide Ruth", look="peasantF", at="hearth", lines=["I take pilgrims up to the spring and the cross. Mind the ice past the spring."])],
     "trade", "rope", "A guide’s rope", [
     "A climbing rope coiled on its peg, knotted every arm’s length, the end whipped neat.",
     "On the peg: “He will not suffer thy foot to be moved.” — Psalm 121:3"],
     "Guide Ruth of Crystalpeak hangs her rope on a peg carved with Psalm 121:3: “He will not suffer thy foot to be moved.”")
home("The Herbalist's Cave-House", "cp_home4", "beekeeper", ["single"], [dict(name="Herbalist Mara", look="peasantF", at="trade", lines=["Snow-gentian for fevers, pine-resin for cuts. The mountain has a remedy for most things."])],
     "trade", "honey", "A jar of pine salve", [
     "A jar of pine-resin salve, golden, smelling of the high woods, a label in a careful hand.",
     "“Is there no balm in Gilead; is there no physician there?” — Jeremiah 8:22", "(You take the jar: it heals like a draught.)"],
     "Herbalist Mara of Crystalpeak labels her pine salve with Jeremiah 8:22: “Is there no balm in Gilead?”", give="potion")
home("The Terrace-Farmer's House", "cp_home5", "farmer", ["double", "twin"], [dict(name="Farmer Obed", look="peasant", at="table", lines=["Potatoes on the high terraces, barley on the low. Every wall you see, my fathers built."])])

# --- the chapel and its general (chapter 6: General Lydia) ---
v.extra["chapel"] = dict(index=v.chapel["index"], general=v.chapel["general"], door=[
    "The doors are barred from within. Frost has crept out from under them, though the sun is on the steps.",
    "Someone in the town may know another way in."],
    lines=["You came in behind the falls and up through the ice. I heard the brothers sing with you, knight, and I had forgotten the tune.",
           "I climbed for my own salvation and froze. It was given me instead — as snow is given."])
HINT = {"Brother Ezekiel": "The cathedral’s barred and frost creeps out from under the door. Ask Pilgrim Silas at the fountain — he’s heard singing where no one sings."}
for f_ in v.FOLK:
    if f_["name"] in HINT: f_["lines"] = [HINT[f_["name"]]] + f_["lines"]

v.clear += [[round(LIFT[0], 1), round(LIFT[1], 1), 8.0]]
v.plant("Pine", 14, 50, 110, test=lambda x, z: z > -10 and math.hypot(x - LIFT[0], z - LIFT[1]) > 10)
v.plant("Orchard", 10, 0, 100, spot=lambda r: (r.uniform(-30, 0), r.uniform(-62, -44)))
v.check(plot=100, far={"pool": 130, "inn": 130, "terrace": 120, "falls": 110, "hermitage": 125})
v.write()
