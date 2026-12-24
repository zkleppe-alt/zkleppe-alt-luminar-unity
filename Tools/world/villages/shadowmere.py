"""Shadowmere for the new world: the browser's marsh town on the black mere (villages.py SHADOWMERE, engine/shadowmere.js
V390) in its new plot on the south shore of the Shadow Mere.

The plan (chapter 9):
  on the rise of dry ground where the roads meet, the chapel (barred) and the old Knights' Hall with its watch tower;
  down the slope to the water, the landing (a small square) with the Mistmarket and the Lantern Rest; then the houses
  on stilts out over the black water, joined by the boardwalk along the shore, lamps along it in the mist; the jetty
  reaching out toward the knights' isle, where old Asa keeps his punt; and out on the isle in the open water, the tomb
  of the old knights, its bell on a frame beside the door.
Positions by the water are written SP(angle, inland) as in Saltmere, measured to the mere's edge.
Run it, then build_world.py, then draw_plan.py shadowmere.
"""
import math
from vkit import Village, face, jit

v = Village("Shadowmere", look="marsh")
v.sea = 21.2 - v.V["y"]                # the mere's surface (its level in plan.py), below the village
v.sea_check = True
add, local, MERE = v.add, v.local, v.sea
_shore = {}
def SP(angle, inland):
    if angle not in _shore: _shore[angle] = v.shore(angle, 20, 300)
    sx, sz = _shore[angle]; r = math.hypot(sx, sz)
    return round(sx - sx / r * inland, 2), round(sz - sz / r * inland, 2)
def OUT(angle): return (90 - angle) % 360
def BACK(angle): return (270 - angle) % 360

# --- on the rise: the chapel, the Knights' Hall and its watch tower ---
add("chapel", "Shadowmere Chapel", -26.0, 8.0, 20, 8.0, 13.0)
add("keep", "The Knights' Hall", 30.0, 2.0, 340, 8.0, 6.0, storeys=2, resident="Old Sir Bevan",
    lines=["I carried the banner of the knights of Shadowmere for forty years. Now I carry the key to an empty hall.", "Sit, knight. Tell me how the world goes."])
add("keep", "The Watch Tower", 48.0, 16.0, 340, 3.0, 3.0, storeys=4)
v.folk("Old Mordecai", "elder", "The Knights' Hall", near=(22.0, 10.0), face_to=(30, 2), lines=[
    "I rode with the knights before my knees went. Forty years on the marsh road. They’re all on the isle now, but me and Bevan."],
    after=["The road’s kept again. I heard the bell. I sat down on the step and wept like a boy."])

# --- the landing: a small square by the road, the Mistmarket and the Lantern Rest ---
v.square = dict(x=-4.0, z=58.0, w=24.0, d=16.0, yaw=0.0)
add("well", "The Landing Lamp-Well", -4.0, 58.0, 0, 2.4, 2.4)
for i, x_ in enumerate((-15.5, 7.5)):
    add("banner", f"Landing Banner {i + 1}", x_, 66.5, 0, 0.4, 0.4)
add("market", "The Mistmarket", -4.0, 76.0, 180, 10.0, 6.0, resident="A hooded trader", lines=["Wares for those who walk in shadow.", "Lantern oil, eel-skin boots, a charm against the mist that doesn’t work. I sell it anyway. Honesty costs extra."])
add("inn", "The Lantern Rest", -36.0, 56.0, 90, 8.0, 6.0, folk=[
    dict(name="The innkeeper", look="peasant", at="bar", lines=["Lantern stays lit all night here. Rest easy."]),
    dict(name="A patron", look="peasant", at="table", lines=["The lantern never goes out here. Old promise."]),
    dict(name="A guest", look="peasant", at="guest", lines=["The mists took my road. This light gave it back."]),
    dict(name="A hooded stranger", look="elder", at="corner", lines=["…", "Work for a blade like yours, if you have the stomach. Not tonight."]),
])
add("cottage", "The Lamplighter's House", 12.0, 84.0, 200, 5.0, 4.6, style="marsh")

# --- the houses on stilts over the water, the boardwalk along the shore ---
for nm, a_ in [("The Shrouded Hut", 112), ("The Watcher's Cabin", 104), ("The Eel-Fisher's House", 96), ("The Reed-Cutter's House", 88)]:
    add("cottage", nm, *SP(a_, -9.0), BACK(a_), 5.0, 4.0, style="marsh", stilt=True)
walk = [SP(a_, -2.5) for a_ in range(82, 116, 3)]
for k, (p0, p1) in enumerate(zip(walk[:-1], walk[1:])):
    add("boardwalk", f"The Boardwalk {k + 1}", (p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2, face(*p0, *p1), 3.0, math.hypot(p1[0] - p0[0], p1[1] - p0[1]) + 0.4, stilt=True,
        label="The Lamp Walk" if k == 5 else "")

# --- the jetty, Asa's punt, and the knights' isle ---
J0 = SP(83, 0)
ISLE = (22.0, 150.0)
jl = math.hypot(ISLE[0] - J0[0], ISLE[1] - J0[1]) - 14.0
jy = face(*J0, *ISLE)
jx, jz = J0[0] + math.sin(math.radians(jy)) * jl / 2, J0[1] + math.cos(math.radians(jy)) * jl / 2
add("pier", "The Jetty", jx, jz, jy, 2.6, jl)
pe = (J0[0] + math.sin(math.radians(jy)) * (jl + 1.5), J0[1] + math.cos(math.radians(jy)) * (jl + 1.5))
LAND = (ISLE[0] - math.sin(math.radians(jy)) * 6.5, ISLE[1] - math.cos(math.radians(jy)) * 6.5)   # where Asa puts you ashore on the isle
add("boat", "Asa's Punt", pe[0] + 2.4, pe[1], jy, 1.8, 5.5, punt=True,
    ferry=[round(LAND[0], 2), round(LAND[1], 2), round(MERE + 1.5, 2), round(pe[0], 2), round(pe[1], 2), round(MERE + 1.7, 2)])
add("yard", "The Knights' Isle", ISLE[0], ISLE[1], 0, 22.0, 18.0, level=MERE + 1.4)
add("barrow", "The Knights' Tomb", ISLE[0], ISLE[1] + 2.0, (jy + 180) % 360, 8.0, 7.0, label="THE KNIGHTS' TOMB", lines=[
    "The tomb of the old knights of Shadowmere: a long barrow of turf over stone, its door a single slab with a sword cut in it. A little bronze bell hangs on a frame beside it.",
    "Round and round the barrow the grass is trodden flat, as if someone keeps watch here every night."])

# --- lanes ---
DOOR = lambda n, o=None: v.door(n, o)
v.LANES = [
    [(-4, 50), (-12, 30), DOOR("Shadowmere Chapel", 1.0)],
    [(8, 50), (22, 28), DOOR("The Knights' Hall", 1.2)],
    [(-16, 58), DOOR("The Lantern Rest", 1.0)],
    [(8, 62), (12, 70), DOOR("The Lamplighter's House", 1.2)],
    [(-4, 66), (-4, 70)],
    [(4, 66), (2, 84), SP(90, -1)],                      # down to the boardwalk
    [(-16, 66), (-24, 86), SP(104, -1)],
]

# --- folk ---
v.folk("Watchman Gideon", "soldier", "The Watch Tower", near=(44.0, 24.0), face_to=ISLE, lines=[
    "On still nights there’s a bell out on the knights’ isle. One stroke, then nothing, then one stroke. The old knights rang it to call each other to the watch.",
    "There’s nobody out there to ring it, knight. Not for fifteen years."],
    after=["The bell on the isle rang at dawn — three strokes, clear and glad. The brothers say it was the old knights’ watch-bell, rung for the last time."])
v.folk("Widow Esther", "elder", "The Mistmarket", near=(-12.0, 70.0), face_to=ISLE, lines=[
    "My grandfather was a knight of Shadowmere. When he died, Asa’s father poled him out to the isle, and the brothers took him down into the tomb.",
    "Lately there’s a light walking on the isle at night. Round and round the tomb, like someone keeping watch."],
    after=["The light on the isle is gone. The brothers put a lamp in the tomb door, and it burns steady now."])
v.folk("Little Joel", "child", "The Jetty", near=SP(81, 3), face_to=ISLE, lines=[
    "Asa says nobody’s asked him to take them to the knights’ isle in fifteen years. I asked! He said no. He said ask me when you’re a knight."],
    after=["Asa took ME across to the isle! With the brothers! I touched the knights’ door!"])
v.folk("Old Asa the Ferryman", "elder", "The Jetty", near=(pe[0] - 0.8, pe[1] - 0.8), face_to=ISLE, work=True, lines=[
    "The isle? Nobody’s asked in fifteen years. My father poled the old knights out there, every one of them, and I poled the last.",
    "Ask me proper, knight, and I’ll take you. Step into the punt at the jetty’s end."],
    after=["The bell on the isle rang three times at dawn. I poled the brothers out with a lamp for the tomb door. First time in fifteen years I wasn’t the only one in the boat on the way back."])
v.folk("Brother Ansel", "brother", "Shadowmere Chapel", near=(-16.0, 24.0), face_to=(-26, 8), lines=["I keep the chapel steps, though the doors are barred. The mist comes up under them every evening, black as ink."])
v.folk("A watcher", "peasant", "The Landing Lamp-Well", near=(2.0, 54.0), face_to=(-4, 58), lines=["The mist hides much… keep your lantern lit.", "Spirits walk here. Faith keeps them at bay."])
v.folk("A watcher's wife", "peasantF", "The Landing Lamp-Well", near=(-10.0, 52.0), face_to=(-4, 58), lines=["We do not fear the dark. We watch it."])

# --- inside the homes ---
def home(name, id_, trade, bedrooms, folk, find_at=None, kind=None, who=None, lines=None, journal=None, give=""):
    b = v.get(name); b["home"] = dict(id=id_, trade=trade, bedrooms=bedrooms, folk=folk)
    if kind: b["home"]["find"] = dict(kind=kind, who=who, lines=lines, journal=journal, give=give, at=find_at)
home("The Shrouded Hut", "sh_home1", "widow", ["single"], [dict(name="The hermit", look="elder", at="hearth", lines=["Alone, but never truly alone here."])])
home("The Watcher's Cabin", "sh_home2", "watch", ["single"], [dict(name="The old watcher", look="elder", at="hearth", lines=["I keep the night-watch. The dark keeps its distance."])],
     "trade", "lamp", "A watch-lamp", [
     "A shuttered lamp on a hook by the window, trimmed and full, ready for the night-watch.",
     "On its shutter: “Watchman, what of the night? The morning cometh.” — Isaiah 21:11–12"],
     "The old watcher of Shadowmere keeps his watch-lamp ready, Isaiah 21 on its shutter: “Watchman, what of the night? The morning cometh.”")
home("The Eel-Fisher's House", "sh_home3", "sailor", ["double", "single"], [dict(name="Eel-fisher Tobit", look="peasant", at="trade", lines=["Eels in the traps, eels in the pot, eels in my dreams. You get used to it."])])
home("The Reed-Cutter's House", "sh_home4", "weaver", ["double"], [dict(name="Hannah the reed-cutter", look="peasantF", at="trade", lines=["Every roof in Shadowmere is my reeds. Twelve years they last — longer than the fear does, lately."])],
     "trade", "wheat", "A bundle of reeds", [
     "A bundle of cut reeds tied with willow, the best of the year, set aside.",
     "A slip of bark in the tie: “A bruised reed shall he not break.” — Isaiah 42:3"],
     "Hannah the reed-cutter of Shadowmere ties her best bundle with a slip of bark: “A bruised reed shall he not break.” (Isaiah 42:3)")
home("The Lamplighter's House", "sh_home5", "watch", ["double", "single"], [dict(name="Lamplighter Hosea", look="peasant", at="hearth", lines=["I light the boardwalk lamps at dusk and put them out at dawn. In fifteen years I have not missed a night."])],
     "shelf", "lamp", "The lamplighter’s taper", [
     "A long brass taper-pole on its pegs, the wick end black from fifteen years of nights.",
     "On the pole: “Thy word is a lamp unto my feet.” — Psalm 119:105. Below, scratched smaller: “5,479 nights.”"],
     "Lamplighter Hosea of Shadowmere has lit the boardwalk lamps for fifteen years without missing a night. His taper-pole bears Psalm 119:105.")

# --- the chapel and its general (chapter 9: General Samuel) ---
v.extra["chapel"] = dict(index=v.chapel["index"], general=v.chapel["general"], door=[
    "The doors are barred from within. Black water seeps out from under them, though the chapel stands on the dry rise.",
    "Someone in the town may know another way in."],
    lines=["You came under the mere from the knights’ tomb. I heard the bell, knight. I rang it for fifteen years and called it watching.",
           "I bowed to a bright messenger and forgot the Lord. Never again, knight. Never again."])
HINT = {"Brother Ansel": "The chapel’s barred and black water comes under the door. Ask Watchman Gideon at the tower what he hears on the isle."}
for f_ in v.FOLK:
    if f_["name"] in HINT: f_["lines"] = [HINT[f_["name"]]] + f_["lines"]

v.plant("Willow", 14, 40, 120, test=lambda x, z: v.ground(x, z) > MERE + 1.5)
v.plant("Dead tree", 8, 40, 120, test=lambda x, z: v.ground(x, z) > MERE + 1.5)
v.check(plot=125, far={k: 190 for k in ("yard", "barrow", "pier", "boat", "boardwalk", "cottage")})
v.write()
