"""Hellgate for the new world: the ruins of the old kingdom's great city on the summit (villages.py HELLGATE, engine/hellgate.js,
engine/hgcity.js V393), on its flat-topped mountain with the drop on every side.

The plan (chapter 10, simple art):
  the Great Causeway climbs from the south between the fallen kings' statues and the violet braziers to the Great Gate;
  under the first wall, either side of the causeway, the outcasts' tents and the rag-market; inside the Great Gate the
  pilgrims' camp and their ossuary, its door stopped with a round stone (the way down); the city in its circles, each
  behind its own wall, the gates going up alternately west and east; the Last Hostel, the Old Armoury and the
  Gatewarden's House in the lower circles; the citadel on its raised platform at the top with Abaddon's Throne and the
  Desecrated Cathedral.
Run it, then build_world.py, then draw_plan.py hellgate.
"""
import math
from vkit import Village, face, jit

v = Village("Hellgate", look="hell")
add, local = v.add, v.local
C = (0.0, 12.0)                       # the circles' middle
RINGS = [(48.0, 270, "The Great Gate", 8.0), (22.0, 270, "The Citadel Gate", 5.0)]

def ring_pts(r, n=28):
    return [(round(C[0] + r * math.cos(2 * math.pi * k / n), 2), round(C[1] + r * math.sin(2 * math.pi * k / n), 2)) for k in range(n + 1)]
for r, gate_a, gate_nm, gw in RINGS:
    pts = ring_pts(r)
    v.WALLS.append(dict(points=[c for p in pts for c in p], towers=list(range(0, 28, 4)), height=8.0 if r > 40 else 7.0, inner=r < 40))
    a_ = math.radians(gate_a)
    add("gate", gate_nm, C[0] + r * math.cos(a_), C[1] + r * math.sin(a_), (90 - gate_a) % 360, gw, 6.0, small=gw < 6)

# --- the citadel on its platform: Abaddon's Throne and the Desecrated Cathedral ---
add("platform", "The Citadel", 0.0, 18.0, 180, 30.0, 26.0, level=5.0)
add("keep", "Abaddon's Throne", -8.0, 18.0, 180, 7.0, 8.0, storeys=4, level=5.0, resident="A voice behind the door",
    lines=["So. The last knight of Luminar stands at my door.", "Not yet, knight. Free the last chapel first, if you can. (The throne hall comes at the end.)"])
add("chapel", "The Desecrated Cathedral", 9.0, 16.0, 180, 6.0, 9.0, style="scorched", level=5.0)

# --- inside the Great Gate: the pilgrims' camp and their ossuary ---
add("ossuary", "The Pilgrims' Ossuary", 18.0, -20.0, 300, 6.0, 7.0, label="PILGRIMS' OSSUARY", lines=[
    "The pilgrims’ ossuary: a stone house of the dead, ten thousand laid inside. Its door is stopped with a great round stone, an iron ring in its face.",
    "Lay your hand on the stone. It is warm — and it moves, in and out, slow, like something asleep behind it breathing.",
    "(A shepherd’s crook could catch the ring and drag the stone clear. The way down is built next.)"])
for i, (x_, z_, y_) in enumerate([(-14, -24, 30), (-24, -16, 80), (-32, -6, 140)]):
    add("tent", f"Pilgrims' Tent {i + 1}", x_, z_, y_, 4.0, 3.0, resident="A pilgrim", lines=["We came to pray at the Great Gate. We stay because the gate will not let us go further, and we will not go back."])
add("cottage", "The Last Hostel", -34.0, 10.0, 90, 6.0, 4.6, style="ash")
add("cottage", "The Gatewarden's House", 32.0, 0.0, 250, 5.0, 4.6, style="ash")
add("cottage", "The Old Armoury", -24.0, 40.0, 140, 6.0, 4.6, style="ash", resident="Armourer Uriah",
    lines=["The kingdom’s armour was forged here, in the second circle. The forges are cold. I keep them clean, in case."])

# --- the causeway: the fallen kings, the braziers, the outcasts' quarter ---
ROADX = lambda z: 4.0 + (z + 31.0) * (-6.0 / 43.0)
for i, z_ in enumerate((-50.0, -60.0, -70.0)):
    for s in (-1, 1):
        add("statue", f"Fallen King {i * 2 + (s > 0) + 1}", ROADX(z_) + s * 9.0, z_, (90 if s < 0 else 270), 2.2, 2.2)
        add("brazier", f"Violet Brazier {i * 2 + (s > 0) + 1}", ROADX(z_ + 5) + s * 6.0, z_ + 5, 0, 0.8, 0.8, violet=True)
add("tent", "An Outcast's Shanty", -16.0, -50.0, 70, 5.0, 4.0, resident="An outcast", lines=["Salvage, knight. The old city gives it up a piece at a time. Copper, glass, a king’s spoon."])
add("tent", "The Rag-Market", 24.0, -52.0, 290, 6.0, 4.0, resident="A rag-seller", lines=["Rags, rope, a lamp that mostly works. Nobody comes this far up to buy. You did."])

# --- lanes ---
DOOR = lambda n, o=None: v.door(n, o)
v.LANES = [
    [(1, -42), (0, -26), (0, -12)],                        # in through the Great Gate and up to the Citadel Gate
    [(0, -24), DOOR("The Pilgrims' Ossuary", 1.0)],
    [(0, -20), (-16, -8), DOOR("The Last Hostel", 1.2)],
    [(2, -18), (20, -6), DOOR("The Gatewarden's House", 1.2)],
    [(-28, 18), (-30, 28), DOOR("The Old Armoury", 1.2)],
]

# --- folk ---
v.folk("Pilgrim Ephraim", "elder", "The Pilgrims' Ossuary", near=(6.0, -27.0), face_to=(18, -20), lines=[
    "The ossuary by the gate sings at night, knight. Not the way the brothers sang — slow, and under the ground, and every one of the voices tired.",
    "Ten thousand pilgrims are laid in there. I came to pray for them. I did not come to hear them."],
    after=["The ossuary is quiet now. The good quiet — like a church after the last prayer."])
v.folk("Pilgrim Huldah", "peasantF", "The Pilgrims' Ossuary", near=(10.0, -14.0), face_to=(18, -20), lines=[
    "Put your hand on the ossuary door. Go on. It is warm. And it moves — in, and out, slow, like something asleep behind it breathing."],
    after=["The ossuary door is cold now, as stone should be. Thank God."])
v.folk("Little Micah", "child", "Pilgrims' Tent 3", near=(-6.0, -18.0), face_to=(18, -20), lines=[
    "My father says the round stone on the ossuary door can’t be moved by hand — you’d need a hook, like a shepherd’s. I said why would a shepherd want in there. He didn’t answer."],
    after=["You dragged the stone! With a SHEPHERD’S crook! Father owes me a copper."])

def home(name, id_, trade, bedrooms, folk):
    v.get(name)["home"] = dict(id=id_, trade=trade, bedrooms=bedrooms, folk=folk)
home("The Last Hostel", "hg_home1", "family", ["twin", "twin"], [dict(name="Hostel-keeper Miriam", look="peasantF", at="hearth", lines=["Pilgrims still come, knight — fewer every year. I give them a bed and a lamp and a prayer, and send them up no further than the second gate."])])
home("The Gatewarden's House", "hg_home3", "watch", ["single"], [dict(name="Old Gatewarden Simeon", look="elder", at="hearth", lines=["My father kept the Great Gate, and his father. I keep the house. There is nothing left to keep the gate against — or everything."])])

# --- the cathedral and its general (chapter 10: General Michael) ---
v.extra["chapel"] = dict(index=v.chapel["index"], general=v.chapel["general"], door=[
    "The doors are barred from within. The stone of them is warm, and from behind them comes a sound like a great slow breath.",
    "The pilgrims camped by the Great Gate may know another way in."],
    lines=["You came up from under the whole city, knight, through the pilgrims’ dead.", "I feared the last chapter and served the darkness to delay it. You taught me to long for it."])
HINT = {"Pilgrim Huldah": "The cathedral at the top is barred, and breathing. Ask Pilgrim Ephraim about the ossuary — he hears it sing."}
for f_ in v.FOLK:
    if f_["name"] in HINT: f_["lines"] = [HINT[f_["name"]]] + f_["lines"]

v.plant("Dead tree", 6, 20, 50)
v.check(plot=60, far={"statue": 90, "brazier": 90, "tent": 90, "gate": 70})
v.write()
