"""Hellgate for the new world: the fallen fortress city, built into the mountain (chapter 10).

Zak, Dec 2026: "read the notes and current build; use it as inspiration, but adjust and make it fit the mountain more
naturally and effectively." Over the browser's Hellgate (engine/hellgate.js V381, engine/hgcity.js V393): seven circles
round a summit, the Great Causeway through the outcasts' Outer Quarter, the Great Stair with the old kings on its
landings, the bastions, the Hall of Records and the Old Barracks, the two undercroft vaults, the cistern, the rag-market,
the Court of the Fallen Kings, the Desecrated Cathedral, and the throne hall's door cut into the mountain.

What changes, to fit the mountain: in the browser the circles are flat rings round a hill set on a plain. Here there is no
round plot. The city climbs the volcano's south-west shoulder, where the ridge from the Crystal Massif meets the cone and
the ground already falls in steps toward the south-west. Each circle is a terrace cut and filled into that slope, and each
wall is a retaining wall, its walk flush with the circle above and its face dropping to the circle below (build_world.py:
plan.TERRACED). The circles open downhill, like a theatre; at their ends they run into the mountain's own rock. The Great
Stair climbs the walls' faces in flights that zig-zag up the middle, each arriving at a gate on the axis; the citadel is cut
back into the cone, and the throne hall's door is carved in the cliff above it, under the crater. The Ash Road comes up
the south flank in switchbacks (plan.TRAILS) to the Outer Gate.

Coordinates: metres from the village centre (on the axis, in the fourth circle); P(r, a) is r metres from the citadel's
centre F, a degrees round from the axis (+ toward the north-west ridge, - toward the cone). Levels are metres above the
fourth circle's floor (230 m).
Run it, then build_world.py, then this again, then draw_plan.py hellgate.
"""
import math
from vkit import Village, face, jit

v = Village("Hellgate", look="citadel")
add = v.add

FX, FZ = 56.57, 56.57          # the citadel's centre (plan.TERRACED["Hellgate"])
AXIS = 225.0                   # the way the circles face: downhill, south-west
RADII = [185, 150, 128, 108, 90, 72, 54, 36]                    # the walls, outermost first
FLOOR = [-50, -38, -25, -12, 0, 12, 25, 42]                     # the Outer Quarter, the six circles, the citadel
NAMES = ["The Outer Wall", "The First Wall", "The Second Wall", "The Third Wall", "The Fourth Wall", "The Fifth Wall", "The Sixth Wall", "The Citadel Wall"]
CIRCLE = ["the Outer Quarter", "the First Circle", "the Second Circle", "the Third Circle", "the Fourth Circle", "the Fifth Circle", "the Sixth Circle", "the Citadel"]
HALF = 62.0                    # the circles' arc either side of the axis (the walls run on a few degrees into the rock)
WALL_T = 3.2                   # a wall's thickness: its walk, flush with the circle above
RISE_PER_RUN = 0.62            # the Great Stair's pitch (about 32 degrees)
STAIR_W = 3.6


def P(r, a):
    b = math.radians(AXIS + a)
    return round(FX + r * math.sin(b), 2), round(FZ + r * math.cos(b), 2)
def out_yaw(a): return (AXIS + a) % 360          # facing downhill, out from the citadel
def in_yaw(a): return (AXIS + a + 180) % 360     # facing up toward the citadel
def band(k):   # the circle inside wall k: its inner and outer radius (the outer face of the next wall in, the inner face of wall k)
    return (RADII[k + 1] if k + 1 < len(RADII) else 0), RADII[k] - WALL_T


# ---------------- the walls and the Great Stair ----------------
# Each wall k holds up circle k (inside it) over circle k-1 (outside). Its stair hugs its outer face, rising along the arc
# from the circle below to a gate on the axis. The First Wall's Great Gate and the Citadel's are reached by two flights, one
# from each side; the walls between take one, on alternate sides, so the climb zig-zags up the middle of the city.
FLIGHTS = {}
side = 1
for k, R in enumerate(RADII):
    lo = FLOOR[k - 1] if k > 0 else FLOOR[0] - 8.0
    hi = FLOOR[k]
    w = dict(fx=FX, fz=FZ, r=R, arc=[AXIS - HALF - 7, AXIS + HALF + 7], h0=lo, h1=hi, gate=AXIS, t=WALL_T)
    if k == 0:
        w.update(level_gate=True, broken=True)            # the Outer Wall: low, broken, its gate at ground level
        w["h0"] = hi - 4.0
    else:
        run = (hi - lo) / RISE_PER_RUN
        d = math.degrees(run / (R + STAIR_W / 2 + 0.3))
        feet = [d, -d] if k in (1, len(RADII) - 1) else [d * side]
        if k not in (1, len(RADII) - 1): side = -side
        w["stairs"] = [round(AXIS + f, 2) for f in feet]
        FLIGHTS[k] = feet
    # towers: at the arc's ends where the wall meets the rock, and every ~32 m between, clear of the stair
    n = max(2, int(round(2 * math.radians(HALF) * R / 32)))
    tw = [-HALF + 2 * HALF * i / n for i in range(n + 1)]
    tw = [a for a in tw if abs(a) > 8 and not any(min(0, f) - 4 < a < max(0, f) + 4 for f in FLIGHTS.get(k, []))]
    w["towers"] = [round(AXIS + a, 2) for a in tw]
    x, z = P(R, 0)
    add("circlewall", NAMES[k], x, z, out_yaw(0), 4.0, WALL_T, **w)

# ---------------- the Outer Quarter: the outcasts' town under the First Wall ----------------
# the Great Causeway from the Outer Gate to the Great Stair, the old kings along it (most fallen), braziers between
for i, r in enumerate((178, 171, 164, 157)):
    for s in (-1, 1):
        x, z = P(r, s * 3.4)
        add("statue", f"A Fallen King ({'west' if s > 0 else 'east'} {i + 1})", x, z, in_yaw(0) + (90 * s if i % 2 else 0), 1.6, 1.6,
            fallen=(i + (s > 0)) % 3 != 0, style="king")
    x, z = P(r + 3.5, 4.2); add("brazier", f"Causeway Brazier {2 * i + 1}", x, z, 0, 0.8, 0.8, style="violet")
    x, z = P(r + 3.5, -4.2); add("brazier", f"Causeway Brazier {2 * i + 2}", x, z, 0, 0.8, 0.8, style="violet")

# the camps: tarps, salvage, cookfires
camps = [("The West Camp", 168, 22), ("The Far West Camp", 170, 40), ("The East Camp", 167, -24), ("The Under-Wall Camp", 157, -34)]
for name, r, a in camps:
    x, z = P(r, a); add("tent", name, x, z, in_yaw(a) + jit(name), 4.6, 4.0, style="tarp")
    x, z = P(r + 6.5, a + 3); add("brazier", f"{name} Cookfire", x, z, 0, 0.8, 0.8, style="cookfire")
# Ash-Mary's rag-market against the First Wall, the cistern by the Great Gate, the pilgrims' hospice, the watch by the gate
for i, a in enumerate((12.5, 16.5, 20.5)):
    x, z = P(158.5, a); add("stall", f"Ash-Mary's Rag-Market {i + 1}", x, z, out_yaw(a), 2.4, 1.8, style="rags")
x, z = P(160, -13.0); add("well", "The Cistern by the Great Gate", x, z, 0, 2.6, 2.6, style="cistern")
x, z = P(170, -50.0); add("cottage", "The Pilgrims' Hospice", x, z, in_yaw(-50) + 10, 6.0, 4.5, style="granite", lines=[
    "A low stone house under the Outer Wall, a scallop shell painted over its door: the pilgrims' hospice. Brother Jude keeps it."])
x, z = P(174, 30.0); add("cottage", "The Ruined Gatehouse Lodge", x, z, in_yaw(30) - 8, 6.0, 4.5, style="granite")
x, z = P(175.5, -14.0); add("tent", "Captain Joab's Watch", x, z, in_yaw(-14), 4.6, 4.0, style="watch")
x, z = P(180.5, 14.0); add("banner", "The Watch's Banner", x, z, 0, 0.4, 0.4, town="Hellgate")
for i, a in enumerate((-30, 30)):
    x, z = P(176, a * 1.0 + (6 if a > 0 else -6)); add("ruin", f"An Old Outer House {i + 1}", x, z, in_yaw(a), 7.0, 5.5)

# ---------------- the circles: ruined houses, halls, vaults, bastions ----------------
def ruins(k, angles, size=(7.0, 5.5), tag="House"):
    lo, hi = band(k)
    r = (lo + 4.5 + hi) / 2 + 0.5   # clear of the stair strip under the wall within
    for j, a in enumerate(angles):
        x, z = P(r, a); add("ruin", f"A {tag} of {CIRCLE[k].title()[4:]} {j + 1}", x, z, out_yaw(a) + jit(f'{k}{j}'), *size)
ruins(1, (-52, -40, -28, -16, 26, 38, 50))
# just inside the Great Gate: the pilgrims' ossuary, sealed with a stone and an iron ring (chapter 10's dungeon, menu 27)
x, z = P(139.0, 9.0); add("vault", "The Pilgrims' Ossuary", x, z, out_yaw(9.0), 5.6, 6.0, style="ossuary", lines=[
    "A low vaulted house of grey stone just inside the Great Gate, a scallop shell cut over its door: the pilgrims' ossuary.",
    "Its door is sealed with a great stone, an iron ring let into it. Ten thousand pilgrims are laid below, the brothers say, every one by name."])
# the Second Circle: the Hall of Records (west) and the Old Barracks (east), roofless
x, z = P(118.5, 34.0); add("ruin", "The Hall of Records", x, z, out_yaw(34), 14.0, 9.0, style="library", lines=[
    "The Hall of Records. The roof fell in long ago; the shelves stand open to the sky, and the rain has had the books."])
x, z = P(118.5, -34.0); add("ruin", "The Old Barracks", x, z, out_yaw(-34), 14.0, 9.0, style="barracks", lines=[
    "The Old Barracks. Racks of rusted spears, cots gone to sticks, and on the wall a roll of the watch, every name scratched out but one."])
ruins(2, (-52, -18, 18, 52))
# the Third Circle: the two vaults under it (their stairs down; the vaults themselves are their own rooms), more houses
x, z = P(100.5, 20.0); add("vault", "The Undercroft of the Kings", x, z, in_yaw(20), 4.0, 3.0, lines=[
    "A stair goes down under the Third Circle into the dark, between two carved crowns: the Undercroft of the Kings."])
x, z = P(100.5, -20.0); add("vault", "The Deep Archive", x, z, in_yaw(-20), 4.0, 3.0, lines=[
    "A narrow stair, a door of black iron at its foot, and over it in old letters: THE DEEP ARCHIVE. WHAT IS WRITTEN REMAINS."])
ruins(3, (-50, -36, 36, 50))
# the Fourth Circle: the two broken bastions (a pair of towers each, a plank walk between their tops), houses
for name, a in (("The West Bastion", 44.0), ("The East Bastion", -44.0)):
    x, z = P(82.0, a); add("bastion", name, x, z, out_yaw(a), 11.0, 5.0)
ruins(4, (-26, -12, 12, 26), (6.5, 5.0))
# the Fifth Circle: the great houses of the old court
ruins(5, (-48, -30, 30, 48), (7.5, 5.0), tag="Great House")
# the Sixth Circle: the old kings' tombs (open to the sky), the last houses
x, z = P(44.0, 30.0); add("kingstombs", "The Kings' Tombs", x, z, out_yaw(30), 9.0, 4.6, style="kings", lines=[
    "Ten tombs of the city's kings, each lid carved with its king lying in his robes, and every one of them has laid his crown down at the feet of a carved cross.",
    "The last tomb is empty. Its lid was never carved. The city fell before the tenth king died."])
ruins(6, (-46, -28), (6.5, 5.0))

# ---------------- the Citadel: cut back into the cone ----------------
x, z = P(31.0, 180.0); add("throne", "The Throne Hall", x, z, out_yaw(0), 16.0, 6.0, lines=[
    "The throne hall's doors are cut into the mountain itself, between two kings forty feet tall. They are shut, and the stone hums.",
    "Somewhere behind them, in the dark under the crater, something is waiting for you to open them."])
x, z = P(17.0, -84.0); add("chapel", "The Desecrated Cathedral", x, z, (face(x, z, FX, FZ) + 0) % 360, 9.5, 13.0, style="cathedral", dark=True)
x, z = P(18.0, 86.0); add("kingscourt", "The Court of the Fallen Kings", x, z, face(x, z, FX, FZ), 16.0, 14.0, style="kings")
for i, a in enumerate((-28, -14, 14, 28)):
    x, z = P(22.0, 180 + a); add("brazier", f"Forecourt Brazier {i + 1}", x, z, 0, 0.8, 0.8, style="violet")
x, z = P(6.0, 0.0); add("banner", "The Torn Banner", x, z, 0, 0.4, 0.4, town="Hellgate")

# ---------------- the way up (the causeway, then across each circle from one flight's head to the next flight's foot) ----------------
v.LANES = [[P(186, 0), P(154, 0)]]   # the Great Causeway, to the foot of the Great Stair

# ---------------- folk ----------------
v.folk("Tam the Toll", "peasant", "The Second Wall", near=P(131.5, FLIGHTS[2][0] + (2.5 if FLIGHTS[2][0] > 0 else -2.5)), face_to=P(140, 0), lines=[
    "Stair's three coin, knight. Toll of the Second Circle.",
    "…It isn't a real toll. But you could pay it anyway."],
    after=["Here, I owe you something. Not the coin. An apology.",
           "“Zacchaeus stood, and said… if I have taken any thing from any man by false accusation, I restore him fourfold.” I can't do fourfold. I can do what's right."],
    talk=[dict(need=["chapel:9", "hg:toll", "!hg:tollback"], set="hg:tollback", gold=12, toast="Thomas, who was Tam, pays back your toll fourfold: 12 gold.",
               lines=["You paid my false toll once. Here's four times it back; I counted.", "“If I have taken any thing from any man by false accusation, I restore him fourfold.” My name's Thomas, by the way. Tam was the toll's name."]),
          dict(need=["!chapel:9", "!hg:toll"], set="hg:toll", cost=3, lines=["Stair's three coin, knight. Toll of the Second Circle.", "…Pleasure doing business.", "(He doesn't meet your eye.)"]),
          dict(need=["!chapel:9", "hg:toll"], lines=["You've paid. Go on up.", "(He still won't look at you.)"])])
v.folk("Ash-Mary", "peasantF", "Ash-Mary's Rag-Market 2", near=P(155.5, 16.5), face_to=P(165, 16.5), work=True, lines=[
    "Rag-market. Everything for sale, nothing for free, no questions.",
    "Where'd it come from? The dead don't ask either."],
    after=["Same stall, honest prices. I give back what I can't prove is mine.",
           "I used to sell the dead's things. Now I sell bread and needles. It's a better trade."],
    talk=[dict(need=["chapel:9"], cost=8, potions=1, toast="A healing draught, 8 gold.", lines=["Fair price, eight coin. God bless it to you."]),
          dict(need=["!chapel:9"], cost=15, potions=1, toast="A healing draught, 15 gold.", lines=["Rag-market. Everything for sale, nothing for free, no questions.", "A healer's draught, fifteen coin. Don't ask where it came from."])])
v.folk("Wren", "child", "The East Camp", near=P(173.5, -27.0), face_to=P(167, -24), lines=[
    "Don't touch anything. That's ours.",
    "My father's sick. The water here's bad, but the cistern by the Great Gate is clean. If you've a skin… please."],
    after=["We've got a real door now! With a latch!", "Father says the light chased the cold out of the stones. I think so too."],
    talk=[dict(need=["hg:water:got", "!hg:water:done"], set="hg:water:done", gold=0, toast="Errand done: water for Old Corvin.",
               lines=["You brought it! …Father. Father, drink.", "(Old Corvin drinks, and for the first time opens his eyes and looks at you.)",
                      "Here. I found it in the rubble. It's the only thing I have that isn't broken.", "(She presses a little tin cross into your hand.)"],
               journal="At Hellgate a girl called Wren asked me for clean water for her sick father, Old Corvin, in the outcasts' camp. She gave me a tin cross from the rubble, the only thing she had that wasn't broken. “Whosoever shall give to drink unto one of these little ones a cup of cold water… shall in no wise lose his reward.” (Matthew 10:42)"),
          dict(need=["hg:water:asked", "!hg:water:got"], lines=["The cistern's by the Great Gate, down on the First Circle. Please hurry."]),
          dict(need=["!hg:water:asked", "!chapel:9"], set="hg:water:asked", toast="Fetch clean water from the cistern by the Great Gate, for Wren's father.",
               lines=["Don't touch anything. That's ours.", "My father's sick. The water here's bad, but the cistern by the Great Gate is clean. If you've a skin… please."]),
          dict(need=["hg:water:done", "!chapel:9"], lines=["Father's sleeping. The fever's lower. Thank you."])])
v.folk("Old Corvin", "elder", "The East Camp", near=P(166.0, -30.5), face_to=P(167, -24), sit=True, lines=[
    "(He's shivering under a pile of rags, burning with fever. He doesn't look up.)"],
    after=["The fever broke the very morning the bell rang in the cathedral. I don't think that's a coincidence."])
v.folk("Rook", "peasant", "The West Camp", near=P(174.0, 20.0), face_to=P(168, 22), lines=[
    "Keep walking, tin-man. Nothing here for the likes of you.",
    "We pick the bones of this city. Dead men don't mind.",
    "…You're still here. Fine. My sister went down into the Undercroft of the Kings for salvage, a month back. Didn't come up."],
    after=["I saw it, knight. The night the light came down off the citadel. Every one of us did.", "We're mending the walls now: not to keep anyone out. So there's somewhere to come home to.",
           "My name's Rook because that's what I was: a crow on a dead city. I think I'll go back to the one my mother gave me. Tobiah. “The Lord is good.”"],
    talk=[dict(need=["hg:locket:found", "!hg:locket:done"], set="hg:locket:done", gold=30, toast="Errand done: Tabitha's locket. +30 gold.",
               lines=["…That's hers. “Tabitha.” And on the back: “Arise.” She had it from our mother.", "(He turns it over a long time.)",
                      "Here. It's all I've got. No: take it. You went down there for a stranger. Nobody does that.", "(30 gold.)"],
               journal="I brought Rook his sister Tabitha's locket up from the Undercroft of the Kings. On the back: “Arise.” (Acts 9:40) He couldn't speak for a while."),
          dict(need=["hg:locket:asked", "!hg:locket:found"], lines=["The Undercroft of the Kings. Under the Third Circle, west. Down the stair between the carved crowns."]),
          dict(need=["!hg:locket:asked", "!chapel:9"], set="hg:locket:asked", toast="Find Rook's sister's locket in the Undercroft of the Kings.",
               lines=["Keep walking, tin-man. Nothing here for the likes of you.", "We pick the bones of this city. Dead men don't mind.",
                      "…You're still here. Fine. My sister went down into the Undercroft of the Kings for salvage, a month back. Didn't come up. If you're fool enough to go down there… her locket. Bring it."]),
          dict(need=["hg:locket:done", "!chapel:9"], lines=["I keep it on me now. Go on: there's other people in this city need a knight more than I do."])])
v.folk("Silent Jael", "peasantF", "The Far West Camp", near=P(165.0, 43.0), face_to=P(170, 40), lines=[
    "…", "(She watches you, hood pulled low, and says nothing.)"],
    after=["I didn't speak for nine years. Not a word. The night the bell rang I sang.",
           "“He hath put a new song in my mouth, even praise unto our God.” That's the one I sang."])
# the free folk at the gate: the watch, the pilgrims (the chapter's errand-givers)
v.folk("Captain Joab", "soldier", "Captain Joab's Watch", near=P(183.0, -8.0), face_to=P(186, 0), lines=[
    "General Michael held this gate for the realm when the city fell, and we've held it since. A hundred men once. Forty now.",
    "Abaddon sits up there under the crater. The cathedral is his too; the General's in it, bound. Go carefully, knight."])
v.folk("A sentry", "soldier", "The Outer Wall", near=P(188.5, 4.5), face_to=P(196, 0), lines=["The Ash Road's quiet tonight. Quiet's worse."])
v.folk("Brother Jude", "brother", "The Pilgrims' Hospice", near=v.door("The Pilgrims' Hospice", 1.6), face_to=P(163, -45), lines=[
    "Ten thousand pilgrims came up the Ash Road to pray at this gate against the dark, before the city fell. We keep their names.",
    "Rest here when you need to. The beds are hard but the walls are thick."])
v.folk("Widow Naomi", "peasantF", "The Pilgrims' Hospice", near=P(163.0, -45.0), face_to=P(170, -50), lines=[
    "I walked here from Saltmere after my husband. I'm still deciding whether to walk home."])
v.folk("General Michael's banner-bearer", "soldier", "The Desecrated Cathedral", near=P(5.0, -62.0), face_to=P(17, -84), lines=[
    "I carried the General's banner up here. Now I stand at his door and can't go in. The doors won't have me.",
    "“For the Lord himself shall descend from heaven with a shout.” He used to say it every morning on the wall."], after=[
    "The General walks the walls again, every morning, saying it. I carry the banner behind him."])

v.check(260, far={"circlewall": 400})

# the city's own check: every building on one circle, clear of the walls above and below, the stair strips and the arc's ends
for b in v.B:
    if b["kind"] in ("circlewall", "throne", "statue", "brazier", "banner"): continue
    if b["name"] in ("The Desecrated Cathedral", "The Court of the Fallen Kings"): continue
    cs = v.corners(b, 0.5)
    rs = [math.hypot(c[0] - FX, c[1] - FZ) for c in cs]
    ks = set()
    for r in rs:
        k = sum(1 for R in RADII if r < R - 0.01) - 1
        ks.add(k)
    if len(ks) != 1: v.problems.append(f"{b['name']} straddles a wall ({min(rs):.1f}..{max(rs):.1f} m)"); continue
    k = ks.pop()
    if k < 0: v.problems.append(f"{b['name']} is outside the Outer Wall"); continue
    inner = RADII[k + 1] if k + 1 < len(RADII) else 0
    if min(rs) < inner + 0.8: v.problems.append(f"{b['name']} is against the wall within ({min(rs) - inner:.1f} m)")
    if max(rs) > RADII[k] - WALL_T - 0.8: v.problems.append(f"{b['name']} is on {NAMES[k]}'s walk")
    for kk, feet in FLIGHTS.items():
        if kk != k + 1: continue
        R = RADII[kk]
        for f in feet:
            lo_, hi_ = min(0.0, f) - 2.5, max(0.0, f) + 2.5
            for c, r in zip(cs, rs):
                a = (math.degrees(math.atan2(c[0] - FX, c[1] - FZ)) - AXIS + 180) % 360 - 180
                if lo_ <= a <= hi_ and r < R + STAIR_W + 1.0: v.problems.append(f"{b['name']} is on the stair up {NAMES[kk]}"); break
    for c in cs:
        a = (math.degrees(math.atan2(c[0] - FX, c[1] - FZ)) - AXIS + 180) % 360 - 180
        if abs(a) > HALF - 2 and k < len(RADII) - 1: v.problems.append(f"{b['name']} is past the circle's end ({a:.0f} deg)"); break
print("Hellgate city problems:", [p for p in v.problems if "Hellgate" not in p] or "none")
# no wild trees in the city: its terraces are paved streets, rubble and the outcasts' camps
for r_ in range(10, 196, 12):
    for a_ in range(-66, 67, max(4, int(700 / max(r_, 20)))):
        x_, z_ = P(r_, a_); v.clear.append([x_, z_, 13.0])
v.extra["circles"] = dict(fx=FX, fz=FZ, axis=AXIS, half=HALF, radii=RADII, floors=FLOOR, names=CIRCLE)
v.write()
