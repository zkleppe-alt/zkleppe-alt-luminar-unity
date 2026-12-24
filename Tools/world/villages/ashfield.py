"""Ashfield for the new world: the browser's town that burned, rebuilding (villages.py ASHFIELD, engine/ashfield.js V388),
in its new plot where the two roads from the north-west and south-west meet.

The plan (chapter 7):
  the north-west is still the burnt quarter: shells of houses on drifted ash, chimneys standing alone, charred trees, the
  old bell tower a burnt shell with a stone stair round its outside up to its broken top, and the barred chapel scorched
  at its edge; by the old cooper's ruin a cellar door lies half-sunk in the ash (the way down to the cellars).
  The south-east is going up again in fresh timber round a new market square: the Cinder Rest, the Emberforge, a house
  half-framed in scaffolding, the crane, the saw-pit and the timber stacked to build the next. South of the road the ash
  fields are being ploughed and sown.
Run it, then build_world.py, then draw_plan.py ashfield.
"""
import math
from vkit import Village, face, jit

v = Village("Ashfield", look="ash")
add, local = v.add, v.local

# --- the new market square in the rebuilding quarter ---
v.square = dict(x=34.0, z=-6.0, w=26.0, d=22.0, yaw=180.0)
add("well", "The New Well", 34.0, -6.0, 0, 2.4, 2.4)
for i, (x_, z_) in enumerate([(26, -14), (34, -14), (42, -14)]):
    add("stall", f"Market Stall {i + 1}", x_, z_, 0, 3.4, 2.2)
add("board", "The Notice Board", 24.0, 2.0, 135, 1.8, 0.3)
for i, x_ in enumerate((22.5, 45.5)):
    add("banner", f"Square Banner {i + 1}", x_, 4.5, 180, 0.4, 0.4)

add("inn", "The Cinder Rest", 34.0, 24.0, 180, 8.0, 6.0, folk=[
    dict(name="The innkeeper", look="peasant", at="bar", lines=["Warm enough here, with the mountain so close. Rest."]),
    dict(name="A patron", look="peasant", at="table", lines=["Ash outside, warm bread inside. We endure."]),
    dict(name="A guest", look="peasant", at="guest", lines=["They say green is returning to Ashfield. I came to see it myself."]),
    dict(name="A hooded stranger", look="elder", at="corner", lines=["…", "Work for a blade like yours, if you have the stomach. Not tonight."]),
])
add("forge", "The Emberforge", 64.0, -4.0, 270, 7.0, 6.0, resident="The Emberforge master",
    lines=["Fire-forged steel, hot from the mountain.", "The fire took the town and left us the trade. Odd mercy. I’ll take it."])

# --- the new houses in fresh timber, and the building going on ---
for nm, x_, z_, y_ in [("The Glazier's House", 58.0, -36.0, 320), ("The Carpenter's House", 30.0, -40.0, 0), ("The Bellfounder's House", 4.0, -16.0, 90),
                       ("The Survivor's Shelter", 66.0, 24.0, 225)]:
    add("cottage", nm, x_, z_, y_ + jit(nm), 6.0, 4.6, style="timber")
add("frame", "The House Going Up", 88.0, -26.0, 300, 6.0, 4.6)
add("crane", "The Builders' Crane", 92.0, -8.0, 250, 4.0, 4.0)
add("woodpile", "Timber Stack", 80.0, -44.0, 30, 3.0, 1.2)
add("woodpile", "Timber Stack", 98.0, -40.0, 120, 3.0, 1.2)
add("sawpit", "The Saw-Pit", 104.0, -22.0, 20, 6.0, 3.0)

# --- the burnt quarter ---
add("chapel", "Ashfield Chapel", -8.0, 54.0, 205, 8.0, 13.0, style="scorched")
add("belltower", "The Old Bell Tower", 24.0, 80.0, 200, 6.0, 6.0, label="Old Bell Tower")
for i, (x_, z_, y_, w_, d_) in enumerate([(-58, 16, 60, 7, 6), (-82, 62, 120, 8, 6), (-34, 92, 170, 7, 5), (36, 56, 210, 6, 5), (-12, 106, 190, 6, 5)]):
    add("ruin", f"Burnt House {i + 1}", x_, z_, y_, w_ * 1.6, d_ * 1.6)
add("ruin", "The Old Cooper's Ruin", -74.0, 40.0, 80, 9.0, 8.0, label="Cooper's Ruin")
add("cellar", "The Cellar Door", -66.0, 30.0, 110, 2.2, 3.0, label="CELLAR DOOR", lines=[
    "A cellar door half-sunk in the ash by the old cooper’s ruin, its iron ring warm to the touch. The ash round it is still smoking, faintly.",
    "Snow never lies here. Under the ash, a stair goes down into the dark."])
for i, (x_, z_) in enumerate([(-44, 64), (6, 92), (-80, 4)]):
    add("chimney", f"Lone Chimney {i + 1}", x_, z_, i * 40, 1.6, 1.6)
add("cottage", "The Ashen Dwelling", 16.0, 34.0, 225, 5.5, 4.6, style="ash")

# --- the ash fields south of the road, being ploughed and sown ---
add("garden", "The Ash Field", 10.0, -78.0, 315, 40.0, 22.0)
add("garden", "The Barley Field", 52.0, -80.0, 315, 30.0, 20.0)

# --- lanes ---
DOOR = lambda n, o=None: v.door(n, o)
v.LANES = [
    [(34, 6), DOOR("The Cinder Rest", 1.0)],
    [(48, -4), DOOR("The Emberforge", 1.0)],
    [(46, -18), DOOR("The Glazier's House", 1.2)],
    [(32, -18), DOOR("The Carpenter's House", 1.2)],
    [(20, -10), DOOR("The Bellfounder's House", 1.2)],
    [(48, 6), DOOR("The Survivor's Shelter", 1.2)],
    [(48, -12), (70, -16), (80, -18), (100, -14)],                             # out to the building
    [(20, 4), DOOR("The Ashen Dwelling", 1.2)],
    [(18, 4), (4, 20), (-4, 30), DOOR("Ashfield Chapel", 1.0)],              # up into the burnt quarter to the chapel
    [(4, 20), (2, 46), (14, 66)],                                             # to the bell tower
    [(-4, 30), (-30, 34), (-58, 30)],                                         # over the road to the cooper's ruin and the cellar door
    [(-8, -30), (0, -56), (10, -64)],                                          # down to the fields
]

# --- folk ---
v.folk("Widow Hagar", "elder", "Ashfield Chapel", near=(-2.0, 30.0), face_to=(-8, 54), lines=[
    "At night a horn sounds under the ash in the old quarter. Long and low, three times — like the trumpets before Jericho.",
    "The old quarter’s cellars ran under half the town. My husband’s father is buried down there."],
    after=["The horn under the old quarter has stopped. Last night I slept with the window open, first time since the fire."])
v.folk("Builder Jabez", "peasant", "The House Going Up", near=(80.0, -14.0), face_to=(88, -26), work=True, lines=[
    "Snow never lies by the old cooper’s ruin. Falls on the ash and melts the moment it lands.", "Something down there is still burning, knight. After fifteen years."],
    after=["Snow lies on the old quarter now, same as anywhere. We’ll start clearing it come spring and build there too."])
v.folk("Little Abijah", "child", "The Old Cooper's Ruin", near=(-56.0, 26.0), face_to=(-66, 30), lines=[
    "I found a door in the ash by the cooper’s ruin! The handle was WARM!", "Mama says leave it alone. I left it alone. Mostly."],
    after=["The cooper’s door was open and the brothers went down with lamps! Can I go down? Mama says no."])
v.folk("Ploughman Eber", "peasant", "The Ash Field", near=(-6.0, -62.0), face_to=(10, -78), work=True, lines=["Ash makes good soil, they say. Give it fifteen years. Well — it’s been fifteen years. Look at the barley come up."],
    after=["Green coming up through the old quarter now, too. Fireweed first, always. Then the grass. Then us."])
v.folk("Brother Ard", "brother", "Ashfield Chapel", near=(-10.0, 34.0), face_to=(-8, 54), lines=["I sweep the ash off the chapel steps each morning. It blows back. I sweep it again. That is what faith looks like in Ashfield."],
    after=["I swept the steps this morning and the ash stayed swept. I stood there a long while with the broom, knight, not knowing what to do with myself."])
v.folk("Old Naomi", "elder", "The Cinder Rest", near=(27.0, 17.0), face_to=(34, 24), lines=[
    "My grandmother Jael kept the hearth of the old inn for sixty years. The whole valley warmed its hands at it.",
    "The new inn's fire is a good fire. It isn't hers."],
    after=["The fires under the town went out the night the chapel opened. All of them at once. I sat up by the inn fire till morning, and it was a good fire, and I let it be enough."])
v.folk("Joab the bellows-man", "peasant", "The Emberforge", near=(57.0, -1.0), face_to=(64, -4), work=True, lines=[
    "I work the forge bellows. Forty years. My father worked the great bellows under the market, before the fire.",
    "My boy Eli keeps going off on his own. Listening, he says. To what, I ask him."],
    after=["The great bellows under the market — the General says they'll go back in, when the cellars are swept. A wind for the forges again. My father would have liked that."])
v.folk("Brother Hadad", "brother", "Ashfield Chapel", near=(4.0, 44.0), face_to=(-8, 54), lines=[
    "The General had the dove taken down off the chapel wall and his own banner put up. A fire. Just a fire.",
    "The dove's still down in the cellars, I think. Under the ash."],
    after=["The fires in the floors went out the day the chapel was cleansed — all of them at once, like a breath blown out. We have swept the cellars since. There is green coming up in the churchyard.",
           "The General comes down to the galleries sometimes and stands under the vanes and watches them turn. He does not say anything. He says he is learning to listen."])
v.folk("A survivor", "peasant", "The New Well", near=(30.0, -2.0), face_to=(34, -6), lines=["The mountain burns, but we endure.", "Faith is what the fire could not take."],
    after=["No smoke over the old quarter this morning. First morning in fifteen years. I didn't know the sky was that colour."])
v.folk("A rebuilder", "peasantF", "The New Well", near=(40.0, 0.0), face_to=(34, -6), lines=["We rebuild, stone by blackened stone."],
    after=["Tirzah's bell rang this morning, up in the old tower. Half the town cried. The other half pretended not to."])

# --- inside the homes ---
def home(name, id_, trade, bedrooms, folk, find_at=None, kind=None, who=None, lines=None, journal=None, give=""):
    b = v.get(name); b["home"] = dict(id=id_, trade=trade, bedrooms=bedrooms, folk=folk)
    if kind: b["home"]["find"] = dict(kind=kind, who=who, lines=lines, journal=journal, give=give, at=find_at)
home("The Survivor's Shelter", "af_home1", "family", ["double", "twin"], [dict(name="A survivor", look="peasant", at="hearth", lines=["We lost much to the fire. Not our hope."])])
home("The Ashen Dwelling", "af_home2", "widow", ["single"], [dict(name="An elder", look="elder", at="hearth", lines=["Sweep the ash, light the lamp, carry on."])],
     "hearth", "chair", "A lamp on the sill", [
     "A clay lamp on the sill, lit though it is day, the window looking out on the burnt quarter.",
     "Scratched on its base: “The people that walked in darkness have seen a great light.” — Isaiah 9:2"],
     "The elder of the Ashen Dwelling keeps a lamp lit toward the burnt quarter, Isaiah 9:2 on its base: “The people that walked in darkness have seen a great light.”")
home("The Carpenter's House", "af_home3", "carpenter", ["double", "single"], [dict(name="Carpenter Ira", look="peasant", at="trade", lines=["Every beam in the new street came off my bench. Smell that — green oak. Nothing in Ashfield has smelled like that in fifteen years."])],
     "trade", "cradle", "A new beam, marked", [
     "A fresh oak beam on the bench, squared and pegged, ready for the house going up. A line cut along it:",
     "“Except the LORD build the house, they labour in vain that build it.” — Psalm 127:1"],
     "Carpenter Ira cuts Psalm 127:1 into the first beam of every house in new Ashfield: “Except the LORD build the house…”")
home("The Bellfounder's House", "af_home4", "smith", ["double"], [dict(name="Bellfounder Tirzah", look="peasantF", at="trade", lines=["We will cast a new bell when the chapel opens. I have the mould ready. I have had it ready for fifteen years."])],
     "trade", "helm", "The bell mould", [
     "A bell mould of baked clay, its lip lettered in reverse so the bronze will read true.",
     "Reading it backwards: “Blow ye the trumpet in Zion.” — Joel 2:1"],
     "Bellfounder Tirzah of Ashfield has had the mould for the new bell ready fifteen years, lettered with Joel 2:1: “Blow ye the trumpet in Zion.”")
home("The Glazier's House", "af_home5", "builder", ["double", "single"], [dict(name="Glazier Seth", look="peasant", at="trade", lines=["Glass from the ash, if you can believe it. The fire left us that much — sand fused to glass in the cellars. I melt it again."])],
     "shelf", "cloth", "A pane of green glass", [
     "A small pane of green glass, bubbled and uneven, the light coming through it like spring.",
     "Etched in the corner: “Beauty for ashes.” — Isaiah 61:3"],
     "Glazier Seth of Ashfield makes glass from the ash the fire left. His first pane is etched “Beauty for ashes” (Isaiah 61:3).")

# --- the chapel and its general (chapter 7: General Gideon) ---
v.extra["chapel"] = dict(index=v.chapel["index"], general=v.chapel["general"], door=[
    "The doors are barred from within. They are hot to the touch, and the ash at the threshold is still smoking.",
    "Someone in the town may know another way in."],
    lines=["You came up through the cellars and the horn stopped. It was mine, knight. Every night the thing in here blew it, under the ash, to call the town down to the fire.",
           "I shouted for fifteen years and called it the Spirit. He was never in the shouting. “Not by might, nor by power, but by my spirit.”",
           "The dove goes back up over the altar when Brother Hadad finds it. I'll stand under it and keep quiet. I'm learning."])
HINT = {"Brother Ard": "The chapel’s barred and the doors are hot. Ask Widow Hagar — she’s heard the horn under the old quarter."}
for f_ in v.FOLK:
    if f_["name"] in HINT: f_["lines"] = [HINT[f_["name"]]] + f_["lines"]

v.plant("Dead tree", 16, 30, 110, test=lambda x, z: z > 10 and x < 20)
v.plant("Oak", 6, 40, 100, test=lambda x, z: z < -20 and x > 20)
v.check(plot=115, far={"garden": 125, "ruin": 125, "sawpit": 125})
v.write()
