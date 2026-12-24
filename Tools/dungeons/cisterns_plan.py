"""Dusthaven's cisterns, redrawn for Unity (Zak, Dec 2026: "really draw from the desert theme: underground well meets
catacombs"). The browser's puzzles and story stay (the noon light and the mirrors, the sun-disc, the crumbling ledge, the
gilded images, the Gilded Warden, Josiah's tomb); the rooms around them are new:
  - THE GREAT STEPWELL: the dry town well comes down through the rock into the bottom of a great square stepwell, its
    terraces stepping up on every side, stairs running along the walls from one to the next (the stepwells of the old
    desert cities). It is the hub: each terrace has its own way out.
  - THE QANAT: from the top terrace west, the old water tunnel that brought the mountain water under the sand, low and
    long, lit by its own access shafts; it leads to the hall of bronze stands (the first mirror puzzle).
  - THE AB ANBAR: from the second terrace east, through the locked door, the domed reservoir, dry now, a ledge round the
    inside of the dome (crumbling where it crosses the north side), its floor far below, and the way down to the Hall of
    the Teacher.
  - THE CATACOMBS: from the bottom of the stepwell south, a cut through the terraces into the caravan-folk's catacombs,
    burial niches in every wall (loculi), the dead wrapped in their cloaks; the dark store; the bier-shelf; the perch.
Writes cisterns_plan.json in the browser's own level format (rows, raised, ramps, tall, dome, ...) for cisterns.py.
Extra letters: 'x' rock with burial niches on its faces; '!' a light shaft down from the sky; ':' a drift of sand;
'J' a cluster of water jars.
"""
import json, math, os
HERE = os.path.dirname(os.path.abspath(__file__))
W, H = 90, 82
G = [["#"] * W for _ in range(H)]
def rect(x0, y0, x1, y1, c="."):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): G[y][x] = c
def put(x, y, c): G[y][x] = c
raised, ramps, tall = [], [], []

# ---- the great stepwell (the hub) ----
rect(28, 32, 54, 58)
STEP = dict(bottom=[37, 41, 45, 49], ringA=[34, 38, 48, 52], ringB=[31, 35, 51, 55], rim=[28, 32, 54, 58])
ramps += [dict(r=[36, 41, 36, 46], axis="y", h0=4.0, h1=2.0),     # bottom -> first terrace (west wall)
          dict(r=[49, 42, 49, 47], axis="y", h0=6.0, h1=4.0),     # first -> second (east wall)
          dict(r=[40, 34, 45, 34], axis="x", h0=8.0, h1=6.0)]     # second -> the rim (north wall)
put(41, 45, "S")                                                  # the rope ladder down the well-shaft
for x, y in [(40, 46), (41, 47), (42, 46), (39, 47), (43, 48)]: put(x, y, ":")   # sand that came down the shaft
# the cut through the terraces at the bottom, south, into the catacombs
rect(41, 50, 42, 63)
# the way east at the second terrace, through the rim, to the reservoir door
rect(52, 44, 58, 45); put(55, 44, "L"); put(55, 45, "L")
# the way west off the rim: the qanat
rect(7, 44, 27, 45); rect(7, 40, 8, 43)
for x, y in [(24, 44), (19, 45), (14, 44), (9, 45)]: put(x, y, "!")
# the way north off the rim: the great door, the brothers' rest, the stair to the nave
put(40, 31, "G"); put(41, 31, "G")
rect(35, 20, 46, 30); put(40, 21, "N")

# ---- the hall of bronze stands (the browser's, as it was) and the strongroom behind the cracked pier ----
rect(4, 24, 16, 39)
for x, y, c in [(4, 24, "T"), (16, 24, "T"), (16, 25, "p"), (6, 27, "M"), (12, 27, "M"), (9, 33, "c"), (6, 35, "o"), (12, 37, "U"), (16, 38, "t")]: put(x, y, c)
rect(1, 30, 2, 32); put(1, 31, "C"); put(3, 30, "1"); put(3, 31, "1"); put(3, 32, "1")
rect(8, 20, 12, 22); put(8, 20, "C"); put(12, 21, "t"); put(10, 23, "W")

# ---- the ab anbar: the domed reservoir, a ledge round the inside, the floor far below ----
CX, CY, R, LEDGE = 68, 44, 9.5, 7.6
for y in range(CY - 10, CY + 11):
    for x in range(CX - 10, CX + 11):
        d = math.hypot(x - CX, y - CY)
        if d <= R: G[y][x] = "."
ledge, floor = [], []
for y in range(CY - 10, CY + 11):
    for x in range(CX - 10, CX + 11):
        d = math.hypot(x - CX, y - CY)
        if d > R: continue
        if d > LEDGE and not (abs(x - CX) <= 1 and y >= CY + 7):   # the ring, open on the south where the way goes down
            ledge.append((x, y))
            if abs(x - CX) <= 2 and y < CY: G[y][x] = "%"                 # where it crosses the north side, it is crumbling
        else: floor.append((x, y))
put(77, 44, "C"); put(57, 44, "t"); put(61, 44, "H"); put(75, 46, "H"); put(65, 47, "p")
for x, y in [(64, 41), (70, 49), (72, 42)]: put(x, y, ":")
rect(67, 54, 68, 56)
ramps.append(dict(r=[67, 54, 68, 56], axis="y", h0=2.0, h1=0.0))

# ---- the Hall of the Teacher (the browser's, moved), its vault, the tomb-stair ----
rect(56, 57, 82, 73)
for x, y, c in [(56, 57, "T"), (82, 57, "T"), (59, 58, "k"), (80, 58, "s"), (57, 61, "M"), (64, 65, "c"), (70, 65, "m"), (76, 65, "c"),
                (57, 69, "e"), (82, 72, "t"), (57, 73, "U")]: put(x, y, c)
for x in range(62, 79, 4): put(x, 61, "i"); put(x, 69, "i")
rect(84, 63, 86, 67); put(83, 64, "4"); put(83, 65, "4"); put(83, 66, "4"); put(85, 65, "Q"); put(86, 63, "t")
rect(68, 75, 71, 79); put(69, 74, "5"); put(70, 74, "5"); put(68, 76, "t"); put(70, 79, "v")

# ---- the catacombs ----
rect(26, 64, 52, 72)
rect(22, 67, 24, 69); put(25, 67, "2"); put(25, 68, "2"); put(25, 69, "2"); put(22, 68, "C")       # the map alcove
for y in range(66, 71): put(34, y, "x"); put(46, y, "x")                                             # burial piers
for x, y, c in [(26, 64, "C"), (28, 64, "t"), (29, 65, "q"), (30, 68, "p"), (39, 66, "c"), (44, 69, "b"), (38, 71, "s"), (50, 64, "c"),
                (31, 67, "O"), (31, 70, "O"), (38, 68, "!"), (44, 66, "!"), (26, 71, "k"), (45, 72, "t"), (26, 69, "t"), (52, 66, "t"),
                (49, 70, "H"), (51, 71, "C"), (29, 72, "T"), (40, 64, "J"), (27, 66, ":"), (48, 72, ":")]: put(x, y, c)
put(41, 59, "t")
rect(40, 73, 41, 74); rect(36, 75, 46, 79); put(45, 79, "C"); put(36, 79, "t"); put(44, 75, "J"); put(37, 76, "J")   # the dark store
put(28, 40, "t"); put(20, 44, "t")

raised += [dict(r=[41, 50, 42, 63], h=2.0),                          # the cut, before the terraces it goes through
           dict(r=[52, 44, 54, 45], h=6.0),                          # the way east, through the rim at the second terrace
           dict(r=STEP["bottom"], h=2.0), dict(r=STEP["ringA"], h=4.0), dict(r=STEP["ringB"], h=6.0), dict(r=STEP["rim"], h=8.0),
           dict(r=[7, 40, 27, 45], h=8.0), dict(r=[1, 20, 16, 39], h=8.0), dict(r=[35, 20, 46, 31], h=8.0),
           dict(r=[55, 44, 58, 45], h=6.0),
           dict(r=[26, 64, 28, 65], h=7.0), dict(r=[50, 66, 52, 71], h=5.0), dict(r=[22, 63, 52, 79], h=2.0)]
# the ab anbar's ledge and floor, cell by cell (round)
for (x, y) in ledge: raised.append(dict(r=[x, y, x, y], h=6.0))
for (x, y) in floor: raised.append(dict(r=[x, y, x, y], h=2.0))
tall += [dict(r=[40, 44, 42, 46], h=30.0),                           # the well-shaft, up to the market square
         dict(r=[28, 32, 54, 58], h=15.0),                           # the stepwell, open high
         dict(r=[1, 20, 16, 39], h=15.0), dict(r=[22, 63, 52, 72], h=9.5), dict(r=[56, 57, 82, 73], h=6.4), dict(r=[84, 63, 86, 67], h=5.0),
         dict(r=[68, 74, 71, 79], h=4.5), dict(r=[35, 20, 46, 30], h=12.5)]

tab = json.load(open(os.path.join(HERE, "cisterns_browser.json")))[0]["tablets"]
T = lambda k: tab[k]
tablets = {"12,21": T("12,2"), "16,38": T("15,19"), "45,72": T("26,51"), "39,21": T("18,26"), "52,66": T("40,34"), "28,64": T("13,30"),
           "36,79": T("28,57"), "57,44": T("43,37"), "82,72": T("69,55"), "86,63": T("74,46"), "68,76": T("56,59"), "41,59": T("9,64"),
           "28,40": ["Cut into the top terrace", "The caravan-folk's fathers cut this well when the town was three tents and a spring. Every terrace is a generation: they dug down after the water, and the water kept going down.", "“Ho, every one that thirsteth, come ye to the waters.” (Isaiah 55:1)"],
           "20,44": ["Carved by an access shaft", "The qanat brought the water forty miles from the mountains, under the sand, where the sun could not drink it. Men went down these shafts on ropes to clear it, every spring, for three hundred years."],
           "26,69": ["Over the niches", "Here they sleep in their cloaks, the caravan-folk, each in the niche his sons cut for him, his bell beside him so the Lord can find him in the morning."]}
put(39, 21, "t")
G[21][39] = "t"
plan = dict(name="The Cisterns of the Caravan-folk", rows=["".join(r) for r in G], raised=raised, ramps=ramps, tall=tall,
            dome=dict(c=[CX, CY], r=R, h=12.0), dark=[36, 75, 46, 79],
            links={"41,45": {"to": "world"}, "40,21": {"to": "nave"}, "70,79": {"to": 1, "at": [22, 5], "face": 0}},
            chests={"1,31": {"key": 1}, "22,68": {"map": True}, "77,44": {"compass": True}, "85,65": {"bosskey": True}, "51,71": {"gold": 60, "pot": ["potion", 1]},
                    "26,64": {"gold": 150, "pot": ["potion", 2]}, "45,79": {"gold": 90, "pot": ["elixir", 1]}, "8,20": {"gold": 80, "pot": ["potion", 1]}},
            gates={"1": {"when": "sun", "disc": "6,35"}, "2": {"when": "clear", "rect": [26, 64, 52, 72]}, "4": {"when": "idols", "rect": [56, 57, 82, 73]}, "5": {"when": "clear", "rect": [56, 57, 82, 73]}},
            suns={"12,37": "n", "57,73": "n"}, mirrors={"12,27": 0, "6,27": 1, "57,61": 1}, brackets={"57,69": 0}, rings={},
            books={"26,71": 0, "59,58": 2}, tablets=tablets, loculi=[[22, 63, 52, 72], [36, 75, 46, 79], [41, 59, 42, 63]],
            named=[("The Great Stepwell", STEP["rim"]), ("The Qanat", [7, 40, 27, 45]), ("The Hall of Bronze Stands", [4, 24, 16, 39]),
                   ("The Key Alcove", [1, 30, 3, 32]), ("The Strongroom", [8, 20, 12, 22]), ("The Brothers' Rest", [35, 20, 46, 30]),
                   ("The Ab Anbar (the domed reservoir)", [58, 34, 78, 54]), ("The Hall of the Teacher", [56, 57, 82, 73]), ("The Vault", [84, 63, 86, 67]),
                   ("The Tomb-stair", [68, 74, 71, 79]), ("The Catacombs", [26, 64, 52, 72]), ("The Map Alcove", [22, 67, 24, 69]),
                   ("The Caravan-master's Perch", [26, 64, 28, 65]), ("The Bier-shelf", [50, 66, 52, 71]), ("The Dark Store", [36, 75, 46, 79]),
                   ("The Cut", [41, 50, 42, 63])],
            clear={"cistern": [26, 64, 52, 72, 2.0], "teacher": [56, 57, 82, 73, 0.0]})
json.dump(plan, open(os.path.join(HERE, "cisterns_plan.json"), "w"), ensure_ascii=False)

# ---- check the light: the solved states must reach the disc and every image ----
rows = plan["rows"]
def trace(sun, d, states):
    dx, dy = {"n": (0, -1), "e": (1, 0), "s": (0, 1), "w": (-1, 0)}[d]; x, y = sun; hits = []
    for _ in range(200):
        x += dx; y += dy; c = rows[y][x]
        if c in "#x": return hits
        if c in "Me":
            o = states.get((x, y))
            if o is None: continue
            t0 = dx
            if o == 0: dx, dy = -dy, -t0
            else: dx, dy = dy, t0
            continue
        if c in "io": hits.append((c, x, y)); return hits
    return hits
print("bronze stands, as found:", trace((12, 37), "n", {(12, 27): 0, (6, 27): 1}))
print("bronze stands, solved:  ", trace((12, 37), "n", {(12, 27): 1, (6, 27): 0}))
print("teacher, stand turned:  ", trace((57, 73), "n", {(57, 61): 0}))
print("teacher, bracket set:   ", trace((57, 73), "n", {(57, 61): 1, (57, 69): 0}))
print("\n".join(rows))
