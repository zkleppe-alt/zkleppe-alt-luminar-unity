"""Crystalpeak's crypts, redrawn for Unity (Zak, Dec 2026: "a long cave with caverns behind the waterfall, then a beautifully
carved underground ossuary/crypt. The monks took great pride in their work and craftsmanship"). The browser's puzzles and
story stay (the ice, the noon light and the empty bracket, the dark, the walled tomb, the Frostbound Warden, the pulleys and
Lydia's rope, Lydia's tomb); the places around them are new:
  - THE CAVES (natural rock, rough and glittering with frost): in behind the falling water, a grotto with the light coming
    green-white through the curtain; the long cave winding east into the mountain; off it the sun-grotto, where noon comes
    down a crack in the mountain into the brothers' bronze bowl; and the frozen lake, a cavern floored wall to wall with ice,
    stalagmites standing in it, the small key in a cleft on its far shore.
  - THE BROTHERS' WORK (dressed granite, cut true): at the end of the long cave a carved portal, and a broad carved stair
    going down into the Hall of the Brothers, columns in two ranks, the brothers' dead in carved niches row on row, the
    abbots' tombs; the bell-ringers' perch high on the north wall under its pulley; the gallery up its ladder; the charnel
    chapel in the dark, where the bones are laid in patterns; the walled tomb; the great door north to the brothers' rest
    and the stair to the nave.
  - THE FROZEN FALLS (natural again, deep): through the locked door and down, a great cavern where an underground river
    froze as it fell; the ice rink among the pillars of ice; the Warden; the high ledge with its pulley; the tomb-stair.
Writes frostcrypts_plan.json in the browser's own level format for frostcrypts.py. Extra keys: "caves" and "carved" (rects
the builder dresses as natural rock or as the brothers' carving), "curtain" (where the falls hang across the way in).
"""
import json, math, os
HERE = os.path.dirname(os.path.abspath(__file__))
W, H = 104, 76
G = [["#"] * W for _ in range(H)]
def rect(x0, y0, x1, y1, c="."):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): G[y][x] = c
def put(x, y, c): G[y][x] = c
def blob(cx, cy, rx, ry, c="."):   # an oval of floor, ragged at the edge
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            j = (math.sin(x * 1.7 + y * 0.9) + math.sin(x * 0.6 - y * 1.3)) * 0.07
            if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0 + j: G[y][x] = c
def tunnel(pts, r0, r1):            # a winding cave passage, wider and narrower by turns
    for (ax, ay), (bx, by) in zip(pts[:-1], pts[1:]):
        n = int(math.hypot(bx - ax, by - ay) * 3) + 1
        for i in range(n + 1):
            t = i / n; x, y = ax + (bx - ax) * t, ay + (by - ay) * t
            r = r0 + (r1 - r0) * (0.5 + 0.5 * math.sin(x * 0.7 + y * 0.4))
            blob(x, y, r, r)
raised, ramps, tall = [], [], []

# ---------------- the caves ----------------
blob(9, 8, 4.2, 3.3)                                    # the grotto behind the falls
put(9, 4, "S"); rect(8, 3, 10, 3, "#")                  # the way out, up through the curtain
tunnel([(12, 9), (18, 11), (24, 9), (30, 11), (36, 10), (42, 12), (48, 10), (54, 11), (59, 11)], 1.4, 2.2)   # the long cave
blob(34, 8, 6.5, 4.2)                                   # the glittering cavern, halfway: crystal growing out of its walls
CRYSTALS = [(29, 6), (31, 5), (36, 4), (39, 6), (40, 9), (38, 11), (30, 11), (28, 9), (33, 4), (35, 12)]
blob(24, 19, 4.6, 3.6); tunnel([(24, 11), (24, 15)], 1.2, 1.5)                                       # the sun-grotto, off it to the south
rect(31, 18, 33, 20); put(32, 19, "C")                  # the cleft behind the gate of light
rect(30, 18, 30, 20, "3"); rect(29, 18, 29, 20)
tunnel([(40, 13), (40, 19), (42, 20)], 1.2, 1.4)        # down to the frozen lake
rect(43, 14, 57, 26, "#"); rect(44, 15, 56, 25, "_")    # the lake, ice wall to wall
put(43, 20, "."); put(57, 15, "."); put(58, 15, "C"); put(58, 14, "#"); put(58, 16, "#")              # the shore you come in by, the cleft with the key
for x, y in [(53, 20), (44, 21), (47, 17), (49, 23), (55, 22), (46, 24), (51, 18)]: put(x, y, "O")      # stalagmites standing in the ice
# the sun: a crack in the mountain over the brothers' bronze bowl, the light thrown east to the bracket, south to the disc
put(21, 19, "U"); put(27, 19, "e"); put(27, 22, "o")
for x, y in [(23, 21), (26, 16)]: put(x, y, "t")

# ---------------- the brothers' work ----------------
rect(60, 9, 66, 13)                                     # the carved portal, and the broad stair down into the hall
ramps.append(dict(r=[60, 9, 66, 13], axis="x", h0=4.0, h1=2.5))
rect(67, 6, 95, 28)                                     # the Hall of the Brothers
for x in (72, 77, 85, 90):
    for y in (12, 22): put(x, y, "O")                   # the two ranks of columns
for x, y in [(68, 27), (94, 27), (68, 7)]: put(x, y, "T")                      # the abbots' tombs (and the first brother's, on the gallery)
raised += [dict(r=[88, 6, 95, 9], h=7.0), dict(r=[67, 6, 71, 11], h=5.0)]       # the bell-ringers' perch; the gallery
put(87, 8, "q"); put(94, 7, "C")                        # the pulley over the perch, the chest on it
put(72, 9, "H"); put(70, 7, "C")                        # the ladder up to the gallery, its chest
rect(96, 16, 98, 18); put(98, 17, "C"); rect(96, 16, 96, 18, "2")              # the map alcove behind its bars
rect(80, 5, 81, 5, "G"); rect(76, 1, 85, 4); put(80, 1, "N")                   # the great door north, the brothers' rest, the stair to the nave
rect(80, 29, 81, 29, "L")                                                     # the locked door south
rect(67, 29, 68, 29); rect(64, 30, 72, 37)                                     # the charnel chapel, in the dark
put(64, 37, "C")
rect(90, 29, 90, 29, "W"); rect(88, 30, 92, 33); put(92, 33, "C")              # the walled tomb
for x, y, c in [(74, 18, "p"), (82, 15, "c"), (88, 24, "b"), (79, 26, "s"), (70, 20, "p"), (92, 14, "c")]: put(x, y, c)
put(69, 27, "k"); put(76, 3, "t")
for x, y in [(66, 13), (95, 27), (67, 34), (93, 6)]: put(x, y, "t")

# ---------------- the frozen falls ----------------
rect(80, 30, 81, 39); ramps.append(dict(r=[80, 30, 81, 39], axis="y", h0=2.5, h1=0.0))   # down from the locked door
blob(80, 50, 17, 11.5)
rect(73, 46, 86, 55, "_")                               # the rink of ice where the river froze
for x, y in [(76, 48), (83, 50), (78, 53), (85, 47)]: put(x, y, "O")
raised += [dict(r=[95, 39, 99, 45], h=4.4), dict(r=[93, 43, 97, 52], h=2.4)]  # the ledge, and the high ledge above it
rect(93, 43, 97, 52); rect(95, 39, 99, 45)
put(92, 48, "H"); put(96, 50, "C")                      # the ladder up onto the ledge, the compass on it
put(97, 46, "q"); put(98, 40, "Q")                      # the pulley over the high ledge, the great chest on it
put(80, 45, "m")                                        # the Warden
for x, y, c in [(70, 44, "p"), (88, 56, "s"), (72, 56, "c")]: put(x, y, c)
put(88, 58, "k"); put(68, 49, "t")
rect(80, 61, 81, 61, "1"); rect(77, 62, 84, 69); put(80, 69, "v"); put(79, 63, "t")   # the gate, the tomb-stair

# heights (first match wins): the perch, the gallery, the ledges, then the caves (4), the brothers' work (2.5), the falls (0)
raised = raised + [dict(r=[0, 0, 59, 30], h=4.0), dict(r=[60, 0, 103, 37], h=2.5)]
tall = [dict(r=[0, 0, 18, 14], h=6.4), dict(r=[26, 2, 42, 14], h=8.0), dict(r=[11, 5, 60, 15], h=5.6), dict(r=[18, 14, 34, 24], h=7.0), dict(r=[38, 13, 59, 27], h=6.0),
        dict(r=[60, 8, 66, 14], h=6.0), dict(r=[67, 5, 99, 28], h=11.0), dict(r=[75, 0, 86, 4], h=5.6), dict(r=[63, 29, 73, 38], h=6.0),
        dict(r=[87, 29, 93, 34], h=4.6), dict(r=[79, 29, 82, 38], h=6.0), dict(r=[60, 38, 100, 62], h=9.0), dict(r=[76, 61, 85, 70], h=5.4)]

tablets = {
    "23,21": ["Scratched beside the bowl", "Brother Anselm found the crack the noon comes down, and set the bowl under it, and hung a mirror to carry the light into the caves.", "The mirror went to pay for the bell. The bracket is still there."],
    "26,16": ["Cut neatly over the grotto mouth", "“The light shineth in darkness; and the darkness comprehended it not.” (John 1:5)"],
    "66,13": ["Carved over the portal, in letters a hand high", "HERE THE BROTHERS OF CRYSTALPEAK WAIT FOR THE MORNING.", "“Except the LORD build the house, they labour in vain that build it.” (Psalm 127:1)"],
    "95,27": ["On an abbot's tomb, under a frost-star", "Every niche in this hall was cut by the brother who lies in the next. Each man finished his neighbour's, and left his own for the one after him."],
    "67,34": ["Low in the charnel chapel", "When the niches were full the brothers laid the bones here, and made of them a praise: crosses, stars, the Chi-Rho, every pattern a brother could think of in forty winters.", "“Can these bones live? O Lord GOD, thou knowest.” (Ezekiel 37:3)"],
    "93,6": ["High on the bell-ringers' perch", "The pardon-book was kept up here, where the bell-ringers could read it on feast-days. The General carried it up herself."],
    "76,3": ["Over the stair to the nave", "The brothers' resting-room is above, and above that the cathedral, where the cold hangs the General."],
    "68,49": ["Scratched deep in the ice by the falls", "THE RIVER FROZE AS IT FELL, THE NIGHT THE COLD CAME DOWN THE MOUNTAIN. IT HAS NOT MOVED SINCE."],
    "79,63": ["A tablet over the tomb-stair", "General Lydia lies below, with her rope coiled at her feet: the one thing in the cathedral she would never touch."],
}
plan = dict(name="The Frost-crypts of the Mountain", fog=[7, 34], noNook=True, rows=["".join(r) for r in G],
            raised=raised, ramps=ramps, tall=tall, dark=[64, 30, 72, 37],
            links={"9,4": {"to": "world"}, "80,1": {"to": "nave"}, "80,69": {"to": 1, "at": [22, 5], "face": 0}},
            chests={"58,15": {"key": 1}, "98,17": {"map": True}, "96,50": {"compass": True}, "98,40": {"bosskey": True},
                    "70,7": {"gold": 60, "pot": ["potion", 1]}, "94,7": {"gold": 120, "pot": ["potion", 2]}, "32,19": {"gold": 130, "pot": ["elixir", 1]},
                    "64,37": {"gold": 90, "pot": ["elixir", 1]}, "92,33": {"gold": 80, "pot": ["potion", 1]}},
            gates={"1": {"when": "clear", "rect": [62, 38, 99, 62]}, "2": {"when": "clear", "rect": [67, 6, 95, 28]}, "3": {"when": "sun", "disc": "27,22"}},
            suns={"21,19": "e"}, brackets={"27,19": 0}, mirrors={}, rings={}, books={"69,27": 0, "88,58": 2}, tablets=tablets,
            loculi=[[67, 6, 95, 28], [64, 30, 72, 37], [76, 1, 85, 4], [77, 62, 84, 69]],
            crystals=[[x, y] for x, y in CRYSTALS if G[y][x] == "." and any(G[y + dy][x + dx] == "#" for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))],
            caves=[[0, 0, 59, 30], [62, 38, 100, 60]], carved=[[60, 0, 103, 37], [76, 61, 85, 70]], curtain=[6, 4, 12, 5],
            named=[("Behind the Falls", [4, 4, 14, 12]), ("The Long Cave", [12, 6, 59, 14]), ("The Glittering Cavern", [27, 3, 41, 13]), ("The Sun-grotto", [19, 14, 33, 23]),
                   ("The Frozen Lake", [38, 13, 59, 27]), ("The Carved Stair", [60, 9, 66, 13]), ("The Hall of the Brothers", [67, 6, 95, 28]),
                   ("The Bell-ringers' Perch", [88, 6, 95, 9]), ("The Map Alcove", [96, 16, 98, 18]), ("The Brothers' Rest", [76, 1, 85, 4]),
                   ("The Charnel Chapel", [64, 29, 72, 37]), ("The Walled Tomb", [88, 30, 92, 33]), ("The Frozen Falls", [63, 38, 99, 62]),
                   ("The Tomb Stair", [77, 62, 84, 69])],
            clear={"hall": [67, 6, 95, 28, 2.5], "falls": [62, 38, 99, 62, 0.0]})
json.dump(plan, open(os.path.join(HERE, "frostcrypts_plan.json"), "w"), ensure_ascii=False)
print("\n".join(plan["rows"]))
