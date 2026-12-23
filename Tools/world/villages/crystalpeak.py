"""Crystalpeak for the new world: the browser's mountain hold (villages.py CRYSTALPEAK, engine/crystalpeak.js V378) on its
saddle high on the mountain, the Crystal Lake below it to the east, the cliff behind it to the north and west.

The plan (chapter 6):
  the plaza on the saddle where the stair-roads come up; the Mountain Cathedral on its own raised platform against the
  rock to the north; granite houses cut into the cliff on the west, their fronts carved in the rock; the narrow green
  terraces stepping down the mountain to the south-east, and the Terrace-Farmer's house over them; at the town's western
  end the snowmelt falls off the cliff into a pool, and behind the falling water a cave goes down into the crypts.
  Up the lift (world: the Crystalpeak Lift) on the ledge under the summit, the hot spring steams beside the Warm Hearth.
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

# --- the Mountain Cathedral on its platform against the rock ---
add("platform", "The Cathedral Platform", 2.0, 38.0, 180, 22.0, 34.0, level=2.0)
add("chapel", "The Mountain Cathedral", 2.0, 38.0, 180, 9.5, 14.0, style="cathedral")

# --- houses cut into the rock on the west, and the Abbot's beside the cathedral ---
add("cottage", "The Guide's Cave-House", -40.0, 28.0, 100, 5.5, 4.0, style="granite")
add("cottage", "The Herbalist's Cave-House", -42.0, 6.0, 90, 5.5, 4.0, style="granite")
add("cottage", "The Monk's Cell", -32.0, 48.0, 140, 4.0, 3.4, style="granite")
add("cottage", "The Abbot's Quarters", 32.0, 38.0, 220, 5.5, 4.6, style="granite")
add("cottage", "The Pilgrim's Supply", 40.0, 4.0, 270, 5.5, 4.6, style="granite", resident="The quartermaster",
    lines=["Warm cloaks, climbing gear, blessed oil.", "Going up the Crystal Stair? Take the cloak. Don’t argue. Everyone argues and then comes back for the cloak."])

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
    [(26, 10), DOOR("The Abbot's Quarters", 1.2)],
    [(26, -6), DOOR("The Pilgrim's Supply", 1.0)],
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
v.folk("Brother Ezekiel", "brother", "The Mountain Cathedral", near=(6.0, 15.0), face_to=(2, 38), lines=["I keep the cathedral steps clear of snow, though its doors are barred. Somebody must be ready for when they open."])
v.folk("A brother", "brother", "The Plaza Fountain", near=(18.0, 4.0), face_to=(12, 0), lines=["Peace be upon your journey, knight.", "Soak in the spring up the lift — it will mend your wounds."])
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
v.check(plot=100, far={"pool": 130, "inn": 130, "terrace": 120, "falls": 110})
v.write()
