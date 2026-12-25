"""Ironhold for the new world: the browser's forge-town (villages.py IRONHOLD, engine/ironhold.js V371) laid out in its
new plot, where the two roads from the east meet under the Iron Hills and Iron Beck rises from its spring.

The plan (chapter 2):
  the cobbled square about the great anvil, where the roads come in; the keep in its walled bailey on the rise to the north,
  up the Keep Road; the chapel and the smiths' graves on the west; the Great Forge between the two roads;
  the smelter over the beck, its wheel driving the bellows; rails from the forge yard up to the mine under the cliff,
  the headframe over the shaft and the sorting shed; the old line runs on to the Deepcut, grated and blessed and avoided;
  a curtain wall round it all with round towers, the East Gate (the one road in; the Saltmere road leaves it outside),
  and a postern on the west; the cliff closes the circuit on the north-east.
Run it, then build_world.py, then draw_plan.py ironhold.
"""
import math
from vkit import Village, face, jit

v = Village("Ironhold", look="stone")
add, local = v.add, v.local

# --- the square: the anvil in the middle (the town's monument), braziers, the weapon rack, barrels ---
v.square = dict(x=-6.0, z=14.0, w=32.0, d=24.0, yaw=180.0)
S = v.square
add("anvil", "The Great Anvil", S["x"], S["z"], 180, 3.0, 2.0)
for i, (x_, z_) in enumerate([(-19, 3), (7, 3), (-19, 25), (7, 25)]):
    add("brazier", f"Brazier {i + 1}", x_, z_, 0, 0.8, 0.8)
add("rack", "The Weapon Rack", 3.5, 23.5, 180, 2.4, 0.6)
add("barrels", "Barrels", -18.0, 22.0, 30, 1.6, 1.6)
add("well", "The Square Well", -14.0, 8.0, 0, 2.4, 2.4)
add("board", "The Notice Board", -2.0, 1.5, 200, 1.8, 0.3)

# --- the keep in its bailey on the rise (three storeys, battlements, the banner); the Soldiers' Quarters inside ---
KEEP = add("keep", "Ironhold Keep", -6.0, 80.0, 180, 11.0, 8.0, storeys=3, level=6.5, folk=[   # three storeys you can go into
    dict(name="The Warden of Ironhold", look="knight", at="high table", lines=["This keep has never fallen.", "Prove your steel, knight."],
         after=["This keep has never fallen. The chapel did, and we let it, and called ourselves strong.", "Never again. Ironhold keeps both now: the gate, and the altar."]),
    dict(name="Sir Joshua", look="knight", at="hearth", lines=["Scripture is like an onion, friend. LAYERS. You weep a bit; that is how you know it is working.",
         "Some knights hide in a swamp of doubt. Better out here, I say. Dragons and all.", "Even a big fellow needs a noble steed. And perhaps… a talkative companion. Heh."]),
    dict(name="The Armorer", look="peasant", at="armoury", lines=["Every blade in these racks has a name and a debt. Treat them kindly.",
         "The Master Smith forges; I fit. Come back when you've something worth fitting."]),
    dict(name="Sir Brannoc", look="soldier", at="bunk", lines=["Third bunk's mine. The lumpy one. Builds character."]),
    dict(name="The watch captain", look="soldier", at="roof", lines=["From the keep you can see the whole valley: the forest road, the highway, the smoke of the smelter.",
         "The miners dig the iron; we keep the gate. Each to his calling."]),
])
BAILEY = [(-30, 54), (-30, 98), (22, 98), (22, 54)]
add("yard", "The Bailey", -4.0, 76.0, 180, 50.0, 42.0, level=6.5)   # one level terrace inside the bailey walls
add("gate", "The Bailey Gate", -6.0, 54.0, 180, 5.0, 4.0, small=True, level=6.5)
add("cottage", "The Soldiers' Quarters", 10.0, 64.0, 270, 5.0, 4.0, style="stone", level=6.5)
for i, x_ in enumerate((-10.0, -2.0)):
    add("banner", f"Keep Banner {i + 1}", x_, 68.0, 180, 0.4, 0.4)

# --- the chapel on the west, its door toward the square; the smiths' graves about it (the Chapel builds the churchyard) ---
add("chapel", "Ironhold Chapel", -56.0, 30.0, 115, 8.0, 13.0)

# --- the Great Forge between the two roads, its open front to the square; the Smith's Home behind it ---
add("forge", "The Great Forge", 52.0, -4.0, 270, 7.0, 6.0, resident="The Master Smith",
    lines=["I can forge anything but courage.", "Every blade in Ironhold has been through this fire. Most of the horseshoes too."])
add("cottage", "The Smith's Home", 74.0, -6.0, 285, 6.0, 4.6, style="stone")

# --- the smelter over the beck, its wheel turning in the water to drive the bellows; the slag below it ---
SM = add("smelter", "The Smelter", 31.0, -38.0, 0, 6.0, 6.0, wheel=[31.0, -27.0])
add("slag", "Slag Heap", 47.0, -42.0, 20, 7.0, 6.0)
add("slag", "Slag Heap", 55.0, -50.0, 70, 6.0, 5.0)
add("bridge", "The Smelter Bridge", 13.0, -18.5, 175, 2.6, 14.0)

# --- the mine under the cliff: the working adit, the headframe over the shaft, the sorting shed; the Deepcut ---
add("mine", "The North Adit", 64.0, 60.0, 196, 5.0, 4.0, label="North Adit")
add("mine", "The Deepcut", 92.0, 42.0, 252, 5.0, 4.0, sealed=True, label="THE DEEPCUT",
    lines=["The Deepcut. A grate of black iron across the mouth, bent outward — from the inside. Heat comes off it, like a forge banked for the night.",
           "A board nailed to the timbers: “Sealed by order of the Elders. God rest them that lie within.”",
           "Somewhere far in, a light. Nobody lights it. Nobody goes in."],
    signs=["THE DEEPCUT", "Sealed by order of the Elders.", "God rest them that lie within."])
add("headframe", "The Headframe", 40.0, 46.0, 200, 6.0, 6.0)
add("shed", "The Sorting Shed", 26.0, 38.0, 180, 7.0, 4.0)
add("slag", "Spoil Heap", 80.0, 26.0, 30, 7.0, 6.0)
for i, (x_, z_) in enumerate([(62.0, 46.0), (84.0, 38.0)]):
    add("cart", f"Ore Cart {i + 1}", x_, z_, 0, 1.2, 1.8)

# --- the Anvil Rest Inn on the Hearthvale road, its front to the road ---
add("inn", "The Anvil Rest Inn", 26.0, 22.0, 188, 9.0, 6.6, folk=[
    dict(name="The innkeeper", look="peasant", at="bar", lines=["Hard beds, harder ale. Rest well.", "The forge never cools, so neither does my kitchen. Stew’s on."]),
    dict(name="A patron", look="peasant", at="table", lines=["To the forge-fires, and the men who mind them!"]),
    dict(name="A travelling smith", look="peasant", at="guest", lines=["The Great Forge is worth every mountain mile. I came for a week. That was a year ago."]),
    dict(name="A hooded stranger", look="elder", at="corner", lines=["…", "Work for a blade like yours, if you have the stomach. Not tonight."]),
])

# --- the homes: grey stone, slate, chimneys (V371: "the miners' houses") ---
add("cottage", "The Bellows-man's House", -38.0, 6.0, 90 + jit("joab"), 6.0, 4.6, style="stone")
add("cottage", "The Armourer's House", -24.0, 43.0, 90, 7.0, 4.6, style="stone")
add("cottage", "Widow Shua's House", -46.0, -16.0, 40, 6.0, 4.6, style="stone")
add("cottage", "The Miners' Row", 48.0, 24.0, 180, 11.0, 4.6, style="stone", row=3)
add("cottage", "Collier Dov's Cottage", 74.0, 46.0, 228, 5.5, 4.6, style="stone")
add("cottage", "Zillah and Enoch's House", 8.0, 44.0, 180 + jit("zillah"), 6.0, 4.6, style="stone")
add("cottage", "The Charcoal-Burner's House", -20.0, -30.0, 20, 6.0, 4.6, style="stone")
add("cottage", "The Ore-Carter's House", -38.0, -32.0, 30, 5.5, 4.6, style="stone")

# --- yards ---
add("woodpile", "Charcoal Stack", -6.0, -40.0, 20, 3.0, 1.2)
add("washing", "Washing Line", 48.0, 34.0, 90, 6.0, 0.2)
add("garden", "Shua's Garden", -58.0, -6.0, 40, 6.0, 4.0)
add("woodpile", "Woodpile", -48.0, 10.0, 90, 3.0, 1.2)

# --- the curtain wall: round towers at the corners, the gates on the roads; the cliff closes it on the north-east ---
# the circuit runs from the bailey's north-east corner round the mine and the Deepcut, down the east side through the
# East Gate (the one road in: the Saltmere road leaves it outside the gate), along the beck and round to the bailey again
WALL = [(22, 98), (44, 97), (66, 90), (88, 74), (108, 54), (110, 30), (96, 18), (94, 4), (89, -22), (86, -52), (46, -62), (2, -56), (-38, -46),
        (-66, -18), (-78, 14), (-74, 50), (-50, 76), (-30, 98)]
v.WALLS.append(dict(points=[c for p in WALL for c in p], towers=[1, 2, 3, 4, 5, 6, 8, 9, 10, 11, 12, 13, 15, 16], height=7.0))
v.WALLS.append(dict(points=[c for p in BAILEY[1:] + [BAILEY[0], BAILEY[1]] for c in p], towers=[0, 1, 2, 3], height=6.0, inner=True))
add("gate", "The East Gate", 95.0, 12.0, 85, 6.0, 5.0)
add("gate", "The Water Gate", 87.0, -43.0, 103, 6.0, 4.0, water=True)
add("gate", "The Postern", -72.0, -2.0, 250, 2.4, 3.0, small=True)
for i, (x_, z_) in enumerate([(91.0, 5.5), (91.5, 18.5)]):
    add("banner", f"Gate Banner {i + 1}", x_, z_, 265, 0.4, 0.4)

# --- lanes and rails ---
DOOR = lambda n, o=None: v.door(n, o)
KEEP_ROAD = [(-6, 26.5), (-14, 34), (-12, 42), (-2, 47), (-6, 53), (-6, 62)]   # graded last, so the lanes off it meet it at its level
v.LANES = [                                  # the Keep Road, up from the square to the bailey gate
    [(-21, 18), (-34, 20), DOOR("Ironhold Chapel", 1.0)],                                           # to the chapel
    [(-22, 6), (-30, 4)],                                                        # the Bellows-man's
    [(-22, 4), (-34, -4), (-50, -4), (-62, -8), (-70, -4)],                        # the west lane to the postern
    [(-44, -6), DOOR("Widow Shua's House", 1.2)],
    [(-34, -4), (-30, -14), DOOR("The Charcoal-Burner's House", 1.2)],     # round the spring, down to the charcoal-burner
    [(-34, -4), DOOR("The Ore-Carter's House", 1.2)],             # down to the charcoal-burner
    [(5, -7), (13, -10), (13, -26), (20, -33)],                                   # over the smelter bridge
    [(-12, 42), (-16, 43)],                                                        # the Armourer's
    [(-10, 39), (2, 36), DOOR("Zillah and Enoch's House", 1.2)],
    [(36, 9), (34, 20), (36, 30), (40, 40)],                                      # up past the sorting shed to the headframe
    [(42, 9), (46, 18)],                                                          # the Miners' Row
]
for nm in ("The North Adit", "The Deepcut"):   # the level ground before each mouth, where the rails end
    m_ = v.get(nm); ax, az = local(m_, 0, 7.0); add("apron", nm + " Yard", ax, az, m_["yaw"], 9.0, 8.0, level=6.0 if "North" in nm else 7.0)
v.LANES.append(KEEP_ROAD)
v.RAILS = [
    [(64, 20), (64, 27), (70, 32), (82, 36), (89, 40)],                                    # the old line, on to the Deepcut
    [(58, -2), (62, 6), (64, 22), (63, 36), (62, 52), (64, 56)],                 # the forge yard to the North Adit
]

# --- folk ---
v.folk("Old Dov the Collier", "elder", "The Deepcut", near=(84.0, 33.5), face_to=(92, 42), lines=[
    "The Deepcut was the first seam Ironhold ever worked. My grandfather’s crew drove a gallery east after a good vein — and broke clean through into a hall full of the dead.",
    "The old smiths’ galleries, shelf on shelf of them, running in under the chapel. The Elders had the Deepcut grated and blessed, and no collier has set foot in it since.",
    "Since the dark came there’s been knocking in it, of a night. Three knocks, then quiet. Three knocks, then quiet. Like somebody keeping count.",
    "If you mean to go in, knight, the grate’s bent. Something has been pushing on it — from the inside."],
    after=["The knocking’s stopped. It was Brother Tubal all along — fifteen years in a cage, knocking so he’d not lose count of the days.",
           "God forgive us. We thought he was a ghost, and we let him knock."])
v.folk("Keziah", "peasantF", "The Great Anvil", near=(-12.0, 20.0), face_to=(-6, 14), lines=[
    "Don’t you go near the Deepcut. The grate’s bent — outward, mind. From the inside.",
    "My husband says it’s the old smiths at their anvils down there. I say the dead don’t keep time."],
    after=["We had Brother Tubal to supper. He still taps three times on the table before he eats. Nobody minds."])
v.folk("Micah", "child", "The Deepcut", near=(74.0, 31.0), face_to=(84, 38), lines=[
    "I dared Asa to touch the grate on the Deepcut. He said it was warm!", "And there’s a light in there, way back. Nobody lights it. Nobody goes in."],
    after=["Brother Tubal showed me how he counted in the cage. Three knocks for a morning. I can do it too."])
v.folk("Horsemaster Joab", "soldier", "The East Gate", near=(100.0, 17.0), face_to=(120, 14), work=True, lines=["The Moor Chase is three laps of the high moor, over the old walls. Not for the faint of heart."])
v.folk("Gate-warden Ezer", "soldier", "The East Gate", near=(88.5, 9.0), face_to=(120, 14), lines=["Ironhold. Mind the carts, and keep out of the Deepcut.", "Halt — ah, just you, knight. The roads grow thick with demons of late."], work=True)
v.folk("A smith at the anvil", "peasant", "The Great Anvil", near=(-3.0, 12.0), face_to=(-6, 14), lines=["The forge never cools in Ironhold.", "Need your blade reforged? See the Master Smith at the Great Forge."], work=True)
v.folk("A guard of the keep", "soldier", "The Bailey Gate", near=(-2.5, 53.5), face_to=(-6, 40), lines=["We hold the heart of the realm here.", "The Warden sees no one before the bell. After the bell — still no one, mostly."], work=True)
v.folk("Sparks the smith's girl", "peasantF", "The Great Forge", near=(44.0, 3.5), face_to=(52, -3), lines=["Mind the sparks, traveller!", "I pump the bellows when Joab’s arms give out. Which is never. So I mostly sweep."], work=True)
v.folk("Sir Alden", "soldier", "Ironhold Keep", near=(2.5, 64.0), face_to=(-6, 79), lines=["Ironhold steel never sleeps. We just lie down while holding it."], work=True)
v.folk("A sentry on the wall", "soldier", "Ironhold Keep", near=(55.0, 93.5), face_to=(62.0, 130.0), wall=True, lines=[   # up on the north wall-walk
    "All quiet on the north wall. The cliff's a better wall than any we could build.",
    "“Except the LORD keep the city, the watchman waketh but in vain.” (Psalm 127:1)"])
# the errand-givers (the browser's side quests for Ironhold): Old Jabal at the forge, Zillah by her door; and Brother
# Tubal, out by the chapel once you've broken him out of the cage in the Deepcut (shown only after: flag cata1:helper)
v.folk("Old Jabal", "elder", "The Great Forge", near=(45.5, -7.5), face_to=(52, -4), lines=[
    "My father was the best smith in Ironhold. I was the second best, and I'm not anymore. Too old."], work=True)
v.folk("Zillah the ore-wife", "peasantF", "Zillah and Enoch's House", near=(12.5, 38.5), face_to=(8, 44), lines=[
    "Enoch'll be home by dark. He always is."])
v.folk("Brother Tubal", "elder", "Ironhold Chapel", near=(-45.5, 23.5), face_to=(-50, 27), flag="cata1:helper", lines=[
    "Fifteen years in that cage, knight. I knocked three times every morning so I'd not lose count of the days.",
    "And every morning I said the same verse, so I'd not lose count of Him."],
    after=["We lit the forge-lamps again the day the chapel was cleansed. Fifteen years cold. I had forgotten the sound of a bellows.",
           "She comes down sometimes, the General, and works the bellows for us. She asks for help with the heavy pieces now. You would not believe what that costs her, or how glad she is to pay it."])

# --- inside the homes: who's at home (the browser's interiors), and one thing worth a look ---
def home(name, id_, trade, bedrooms, folk, find_at, kind, who, lines, journal, give=""):
    b = v.get(name)
    b["home"] = dict(id=id_, trade=trade, bedrooms=bedrooms, folk=folk,
                     find=dict(kind=kind, who=who, lines=lines, journal=journal, give=give, at=find_at))
home("The Smith's Home", "ih_home1", "smith", ["double", "twin"], [dict(name="The smith's wife", look="peasantF", at="hearth", lines=[
    "He’s always at the forge. Always.", "I married a smith. I knew what I was getting: a man who comes home black to the elbows and whistling."])],
    "shelf", "hammer", "A small hammer on the mantel", [
    "A light hammer, its handle worn pale, hung on two nails over the hearth. A child’s first hammer — every smith in Ironhold keeps his.",
    "Cut into the head: “Is not my word like as a fire? saith the LORD; and like a hammer that breaketh the rock in pieces?” — Jeremiah 23:29"],
    "Every smith in Ironhold keeps his first hammer. The one over the Smith’s hearth bears Jeremiah 23:29: “Is not my word like as a fire… and like a hammer that breaketh the rock in pieces?”")
home("Collier Dov's Cottage", "ih_home3", "miner", ["double", "single"], [dict(name="Dov's daughter", look="peasantF", at="hearth", lines=[
    "Father won’t say the name of that mine indoors. Not even to curse it.", "He still keeps his lamp trimmed. He says a collier who lets his lamp go out has given up on getting home."])],
    "table", "lamp", "A collier’s lamp", [
    "A brass lamp with a hook for a hat-brim, the wick trimmed, oil in it — kept ready, though Dov hasn’t been down a mine in years.",
    "Scratched round the brass: “Thy word is a lamp unto my feet, and a light unto my path.” — Psalm 119:105"],
    "Collier Dov keeps his old mining lamp trimmed and filled, Psalm 119:105 scratched round its brass: “Thy word is a lamp unto my feet.”")
home("Zillah and Enoch's House", "ih_home4", "miner", ["double", "single"], [dict(name="Their lodger", look="peasant", at="table", lines=[
    "Enoch goes down after the old ore carts when Zillah isn’t looking. Stubborn as pig-iron.", "Zillah’s at the market. Enoch’s… not at the Deepcut. Definitely not."])],
    "chest", "ingot", "A bar of iron in the chest", [
    "A bar of good bright iron wrapped in oiled cloth — Zillah’s dowry, saved a bar a year, for the day they buy their own forge.",
    "A note in the fold: “Iron sharpeneth iron; so a man sharpeneth the countenance of his friend.” — Proverbs 27:17"],
    "Zillah and Enoch of Ironhold are saving a bar of iron a year for a forge of their own. Wrapped with it: Proverbs 27:17, “Iron sharpeneth iron.”")
home("The Bellows-man's House", "ih_home5", "smith", ["single"], [dict(name="Bellows-man Joab", look="peasant", at="hearth", lines=[
    "Pump, pump, pump. Forty years. My arms are the strongest thing in Ironhold, and the dullest.",
    "Day off. I’m sitting. Don’t ask me to lift anything."])],
    "trade", "bellows", "A little hand-bellows", [
    "A small leather hand-bellows for the hearth, the leather patched a dozen times, the nozzle bright from use.",
    "Burned into the board: “The Spirit of God hath made me, and the breath of the Almighty hath given me life.” — Job 33:4"],
    "Joab the bellows-man of Ironhold blows his own fire with a little hand-bellows marked with Job 33:4: “the breath of the Almighty hath given me life.”")
home("The Armourer's House", "ih_home6", "armourer", ["double", "study"], [dict(name="Armourer Ira", look="peasant", at="trade", lines=[
    "Every rivet by hand. A machine would be quicker. A machine would not love it.",
    "Mail for the keep, plate for the Warden, and a helmet for every boy in Ironhold who asks. They all ask."])],
    "trade", "helm", "A half-finished breastplate", [
    "A breastplate on the bench, the rivets in, the straps not yet on, the steel polished till it shows your face.",
    "Stamped inside, over the heart: “Put on the whole armour of God.” — Ephesians 6:11"],
    "Armourer Ira of Ironhold stamps Ephesians 6:11 inside every breastplate, over the heart: “Put on the whole armour of God.”")
home("The Miners' Row", "ih_home7", "miner", ["twin", "single"], [dict(name="Miner Hosah", look="peasant", at="table", lines=[
    "We work the new seams north of town now. Good iron. Nobody misses the Deepcut.",
    "Three families in the Row and one kettle between us. You learn to share or you learn to drink cold tea."])],
    "table", "pick", "A pick by the door", [
    "A miner’s pick, the haft new, the head old — passed down, and re-hafted every time a son takes it up.",
    "Cut along the haft: “Surely there is a vein for the silver… iron is taken out of the earth.” — Job 28:1–2"],
    "The Miners’ Row in Ironhold: an old pick re-hafted for every son who takes it up, with Job 28 cut along the haft — “Surely there is a vein for the silver.”")
home("Widow Shua's House", "ih_home8", "widow", ["single"], [dict(name="Widow Shua", look="elder", at="trade", lines=[
    "My husband was a collier. He went down the Deepcut the day they broke through, and came up white as flour. He never went down a mine again.",
    "He said there was a cage down there. Empty, then. I’ve thought about that cage every night since the knocking started."])],
    "hearth", "chair", "Her husband’s chair", [
    "An old chair by the fire, a collier’s cap still hung on its post.",
    "Carved on the back: “Yea, though I walk through the valley of the shadow of death, I will fear no evil.” — Psalm 23:4"],
    "Widow Shua of Ironhold keeps her husband’s chair by the fire, Psalm 23:4 carved on its back — he came up from the Deepcut and never went down again.")
home("The Soldiers' Quarters", "ih_home2", "watch", ["twin", "twin"], [dict(name="Sir Brannoc", look="soldier", at="hearth", lines=[
    "Third bunk’s mine. The lumpy one. Builds character.", "A knight’s work is never done, eh?"])],
    "right", "book", "A soldier’s psalter", [
    "A small psalter, its cover worn through at the corners, a ribbon in it.",
    "Marked: “Blessed be the LORD my strength, which teacheth my hands to war, and my fingers to fight.” — Psalm 144:1"],
    "The soldiers of Ironhold keep a worn psalter in their quarters, marked at Psalm 144: “which teacheth my hands to war.”")
for name, who, lines in [("Collier Dov's Cottage", None, None), ("The Ore-Carter's House", "Asa's mother", ["Asa’s out with the carts. If he went near that grate again I’ll have him on the end of a rope like the ore buckets."]),
                         ("The Charcoal-Burner's House", "Tamar the charcoal-burner", ["Charcoal’s burning in the stack by the beck. Three days and three nights, and you never let it flare. Patience is a fire you can’t see."])]:
    if who: b = v.get(name); b["resident"] = who; b["lines"] = lines

# --- the chapel and its general (chapter 2: General Miriam; the browser's "Fallen General" of Ironhold) ---
G = v.chapel
v.extra["chapel"] = dict(index=G["index"], general=G["general"], door=[
    "The doors are barred from within. Heat comes off the iron of them, like a forge banked for the night.",
    "Someone in Ironhold may know another way down."],
    lines=["You came down through the Deepcut. Through the cage, past Brother Tubal’s count. I heard every knock, knight, and I did nothing.",
           "I trusted iron more than the Smith who made it. Now I sit, and listen, and am mended."],
    hints={"Keziah": "The chapel’s been barred since the dark came. Old Dov the collier knows more than he says — ask him about the Deepcut."})
for f_ in v.FOLK:
    h_ = v.extra["chapel"]["hints"].get(f_["name"])
    if h_: f_["lines"] = [h_] + f_["lines"]

# --- the walls' tops: the bailey's level all round, high over its terrace; the town wall never dips into a hollow ---
import numpy as np
def tops(pts, H, level=False):
    P = [(pts[i], pts[i + 1]) for i in range(0, len(pts), 2)]
    if level:
        g = max(v.ground(x + (x2 - x) * t, z + (z2 - z) * t) for (x, z), (x2, z2) in zip(P[:-1], P[1:]) for t in np.linspace(0, 1, 12))
        return [round(g + H, 2)] * len(P)
    S = []   # the ground every 2 m along the wall, with how far along it is
    run = 0.0; vd = [0.0]
    for (x, z), (x2, z2) in zip(P[:-1], P[1:]):
        L_ = math.hypot(x2 - x, z2 - z)
        for t in np.arange(0, L_, 2.0): S.append((run + t, v.ground(x + (x2 - x) * t / L_, z + (z2 - z) * t / L_)))
        run += L_; vd.append(run)
    S.append((run, v.ground(*P[-1])))
    # each corner: the highest ground along the wall within 15 m of it, and over the whole of the stretches either side
    return [round(max(g for d, g in S if (vd[max(0, i - 1)] - 1) <= d <= (vd[min(len(P) - 1, i + 1)] + 1) and abs(d - vd[i]) <= max(15, 0)) + H, 2)
            for i in range(len(P))]
v.WALLS[0]["tops"] = tops(v.WALLS[0]["points"], 7.0)
# the bailey: its back wall is the mountain's — a great level wall from the hill-crest's height, the same as the town wall
# it meets there, stepping down along its sides to the gate front at the bailey's own height
crest = max(v.WALLS[0]["tops"][0], v.WALLS[0]["tops"][-1])
front = 6.5 + 6.0
v.WALLS[1]["tops"] = [crest, crest, front, front, crest]

# --- the land: the rise to the keep and the cliff over the mine; every building on its own level ground ---
v.relief = [dict(kind="slope", x=0.0, z=0.0, nx=0.0, nz=1.0, d0=30.0, d1=70.0, rise=6.0),
            dict(kind="slope", x=0.0, z=0.0, nx=0.62, nz=0.78, d0=74.0, d1=96.0, rise=10.0),
            dict(kind="hill", x=-56.0, z=30.0, r=22.0, h=1.2)]
v.clear += [[float(x), float(z), 7.0] for L in v.RAILS for x, z in L]

# --- trees: a few oaks inside the wall, pines and shrubs on the hill, none on the rails or lanes ---
v.plant("Oak", 14, 20, 75, test=lambda x, z: z < 50 and abs(x) < 80)
v.plant("Shrub", 10, 60, 110, test=lambda x, z: z > 40)
v.plant("Pine", 18, 98, 140, test=lambda x, z: z > 20 or x < -60)
v.orchards(kinds=("cottage",))
v.check(plot=100, far={"yard": 110, "apron": 120, "mine": 120, "gate": 120, "banner": 120, "headframe": 110})
v.write()
