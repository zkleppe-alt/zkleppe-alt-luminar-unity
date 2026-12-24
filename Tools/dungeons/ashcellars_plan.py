"""Ashfield's cellars, drawn for Unity (chapter 7's dungeon). The browser's puzzles and story stay (the breathing floors of
the old ovens, the crook rings over the fall in the floor, the coal-store in the dark, the bellows-loft, the crumbling ledge,
the brothers' wind-vanes and the ash that chokes them, the Charred Warden, Gideon's tomb); the places are new, and fitted to
a town that burned:
  - THE COOPER'S CELLAR: down the cellar door half-sunk in the ash by the cooper's ruin, among his barrels.
  - CELLAR ROW: under the old high street the town's cellars ran one into the next, and the brick vault that joined them
    still stands, soot-black: the vintner's cellar and its racks; the side vault the ash choked to the roof (a good wind
    would clear it); the baker's cellar, where the old ovens still breathe fire up through the floor, row by row; the
    coal-store, in the dark.
  - THE HEARTH-HALL: the hearth-folk's undercroft under the old market, brick piers in two ranks, their dead in brick niches,
    the bellows-loft high in the east wall under a pulley (Lydia's rope), Jael's tomb with the flame at its head, the map
    alcove; the great door north to the brothers' rest and the nave; the locked door south and down.
  - THE BURNT GALLERIES: down below the town the fire came up out of the mountain through old fissures and burned the
    galleries black and red: the fall in the floor, crossed by the crook rings; a gallery where a boy listens; and the Smoke
    Hall, the Charred Warden's, its floor breathing fire, the brothers' three wind-vanes standing still in the smoke, a
    crumbling ledge, the vault with the great key; the stair down to the tomb.
Writes ashcellars_plan.json in the browser's own level format for ashcellars.py.
"""
import json, math, os
HERE = os.path.dirname(os.path.abspath(__file__))
W, H = 98, 80
G = [["#"] * W for _ in range(H)]
def rect(x0, y0, x1, y1, c="."):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): G[y][x] = c
def put(x, y, c): G[y][x] = c
def blob(cx, cy, rx, ry, c="."):
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            j = (math.sin(x * 1.7 + y * 0.9) + math.sin(x * 0.6 - y * 1.3)) * 0.07
            if 0 < x < W - 1 and 0 < y < H - 1 and ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0 + j: G[y][x] = c
def tunnel(pts, r0, r1):
    for (ax, ay), (bx, by) in zip(pts[:-1], pts[1:]):
        n = int(math.hypot(bx - ax, by - ay) * 3) + 1
        for i in range(n + 1):
            t = i / n; x, y = ax + (bx - ax) * t, ay + (by - ay) * t
            r = r0 + (r1 - r0) * (0.5 + 0.5 * math.sin(x * 0.7 + y * 0.4))
            blob(x, y, r, r)
raised, ramps = [], []

# ---------------- the cooper's cellar, and the stair down to Cellar Row ----------------
rect(4, 8, 13, 15); put(8, 7, "S")
rect(14, 10, 19, 12); ramps.append(dict(r=[14, 10, 19, 12], axis="x", h0=5.0, h1=2.5))
raised.append(dict(r=[4, 7, 13, 15], h=5.0))
# ---------------- Cellar Row: the brick vault under the old high street ----------------
rect(20, 10, 75, 12)
rect(24, 3, 32, 8); rect(28, 9, 28, 9)                  # the vintner's cellar
rect(38, 3, 44, 8); put(41, 9, "a")                     # the side vault the ash choked (Brother Hadad's banner)
rect(22, 14, 36, 22); rect(26, 13, 27, 13)              # the baker's cellar: the old ovens breathing up through the floor
for y in (16, 18, 20):
    for x in range(22, 37): put(x, y, "h")
put(35, 22, "C")                                         # the small key, across the floor
rect(46, 14, 54, 20); put(50, 13, ".")                   # the coal-store, in the dark
put(54, 20, "C")
rect(60, 3, 68, 8); rect(64, 9, 64, 9)                  # the hearth-folk's chandlery (a chest, the chandler's tablet)
put(67, 4, "C")
# ---------------- the Hearth-hall ----------------
rect(76, 8, 93, 32)
for x in (80, 89):
    for y in (13, 20, 27): put(x, y, "O")
rect(76, 2, 85, 6); put(80, 2, "N"); rect(80, 7, 81, 7, "G")      # the brothers' rest, the stair to the nave; the great door
rect(88, 3, 92, 6); rect(89, 7, 91, 7, "2"); put(90, 3, "C")       # the map alcove behind its bars
raised.insert(0, dict(r=[88, 14, 93, 18], h=7.0)); put(87, 16, "q"); put(93, 16, "C")   # the bellows-loft under its pulley
for x, y in [(77, 31), (92, 31), (77, 9)]: put(x, y, "T")          # the hearth-folk's tombs (Jael's is the first)
rect(84, 33, 85, 33, "L")                                          # the locked door south
for x, y, c in [(84, 16, "p"), (78, 24, "c"), (90, 24, "b"), (85, 29, "s"), (82, 11, "p")]: put(x, y, c)
put(79, 31, "k")
# ---------------- the burnt galleries ----------------
rect(84, 34, 85, 42); ramps.append(dict(r=[84, 34, 85, 42], axis="y", h0=2.5, h1=0.0))
tunnel([(84, 43), (77, 46), (69, 44), (62, 45)], 1.4, 2.0)          # the first burnt gallery, west
blob(53, 47, 8, 4.4)                                                 # the fall in the floor
rect(46, 47, 60, 48, "X")                                            # the chasm (2 tiles: 3 m), crook rings either side
put(52, 46, "R"); put(55, 49, "R")
tunnel([(50, 51), (45, 55), (40, 57)], 1.2, 1.6)                     # the listening gallery, where Eli is
tunnel([(56, 51), (58, 56), (60, 59)], 1.5, 2.0)                     # down to the Smoke Hall
blob(68, 64, 13, 8.2)                                                # the Smoke Hall
for y in (60, 63, 66):
    for x in range(58, 79):
        if G[y][x] == ".": put(x, y, "h")
raised.insert(0, dict(r=[70, 54, 80, 56], h=2.6)); rect(70, 54, 80, 56)
for x in range(74, 77):
    for y in (54, 55, 56): put(x, y, "%")
put(80, 54, "C"); put(70, 57, "H")                                   # the compass at the ledge's end; the ladder up
put(56, 64, "y"); put(68, 70, "y")                                   # two vanes in the hall
rect(80, 64, 87, 71, "#"); rect(83, 65, 85, 69); put(85, 68, "y"); put(80, 66, "."); put(81, 66, "."); put(82, 66, "a")   # the third, in its nook, choked with ash
rect(82, 59, 84, 62); rect(81, 59, 81, 62, "4"); put(84, 60, "Q")    # the vault with the great key
put(66, 63, "m")
for x, y, c in [(62, 59, "p"), (74, 68, "c"), (60, 68, "s")]: put(x, y, c)
put(62, 70, "k")
rect(55, 72, 85, 72, "#"); rect(66, 71, 67, 71); rect(66, 72, 67, 72, "1"); rect(63, 73, 70, 78); put(66, 78, "v")    # the gate, the tomb-stair

for x, y in [(5, 9), (12, 14), (31, 4), (43, 4), (23, 21), (53, 15), (65, 4), (92, 30), (60, 62), (64, 74), (41, 58), (47, 45)]:
    if G[y][x] == ".": put(x, y, "t")
raised.append(dict(r=[14, 0, 97, 33], h=2.5))
tall = [dict(r=[3, 6, 14, 16], h=5.0), dict(r=[14, 9, 76, 13], h=5.2), dict(r=[21, 2, 69, 23], h=4.8), dict(r=[75, 1, 94, 33], h=9.0),
        dict(r=[83, 33, 86, 43], h=6.0), dict(r=[30, 40, 95, 79], h=6.4), dict(r=[54, 55, 83, 73], h=9.0), dict(r=[62, 72, 71, 79], h=5.4)]
tablets = {
    "5,9": ["Chalked on a barrel-head", "Abner the cooper: forty barrels a year, and the best oak from the north woods. He went back in for his tools."],
    "12,14": ["Cut over the cellar stair", "Under Ashfield the cellars ran one into the next, and in the hard winters the whole town went down and lived under the street."],
    "31,4": ["On the vintner's rack, in a neat hand", "Laid down the year of the General's wedding. To be opened at the christening of his first child. It was never opened."],
    "43,4": ["Scratched in the soot of the side vault", "The ash came down the stair like snow and filled the vault to the roof in an hour. The banner is under it still."],
    "23,21": ["On a hearthstone by the ovens, blackened", "The baker's ovens were under the floor, and the fire is still in them. It breathes, row by row. Watch it breathe; cross when it sleeps."],
    "53,15": ["Low in the coal-store", "No lamp will burn in here. The soot drinks it."],
    "65,4": ["The chandler's tablet", "Candles for the chapel, two hundred a month. The General wanted it brighter. Always brighter."],
    "92,30": ["On a hearth-folk tomb", "Here they laid those who kept the town's fires: the bakers, the smiths, the chandlers, the hearth-keepers. A flame is cut at every head."],
    "60,62": ["Scratched in the soot of the Smoke Hall", "The brothers set three vanes here to draw the smoke up out of the galleries. They have not turned since the fire."],
    "64,74": ["A tablet over the tomb-stair", "General Gideon lies below, with his ram's horn: the one he blew to call the town to him."],
    "41,58": ["Deep in the listening gallery", "Some say a voice is heard down here, calling a name. The brothers say: if it is your name, answer."],
    "47,45": ["By the fall in the floor", "The floor went down in the fire. The brothers set rings on posts to cross it with a crook."],
}
plan = dict(name="The Cellars of the Hearth-folk", fog=[7, 34], noNook=True, rows=["".join(r) for r in G],
            raised=raised, ramps=ramps, tall=tall, dark=[46, 13, 54, 20],
            links={"8,7": {"to": "world"}, "80,2": {"to": "nave"}, "66,78": {"to": 1, "at": [22, 5], "face": 0}},
            chests={"35,22": {"key": 1}, "90,3": {"map": True}, "80,54": {"compass": True}, "84,60": {"bosskey": True},
                    "93,16": {"gold": 120, "pot": ["potion", 2]}, "54,20": {"gold": 90, "pot": ["elixir", 1]}, "67,4": {"gold": 80, "pot": ["potion", 1]}},
            gates={"1": {"when": "clear", "rect": [52, 55, 84, 73]}, "2": {"when": "clear", "rect": [76, 8, 93, 32]}, "4": {"when": "vanes"}},
            embers={"16": 0, "18": 2.1, "20": 4.2, "60": 0, "63": 2.1, "66": 4.2},
            rings={"52,46": {"land": [52, 45]}, "55,49": {"land": [55, 50]}}, books={"79,31": 0, "62,70": 2}, tablets=tablets,
            loculi=[[76, 8, 93, 32], [76, 2, 85, 6], [63, 73, 70, 78]],
            barrels=[[5, 13], [6, 14], [11, 9], [12, 10], [25, 4], [26, 4], [29, 4], [30, 4]],
            caves=[[30, 43, 97, 79]], carved=[[0, 0, 97, 33]],
            named=[("The Cooper's Cellar", [4, 7, 13, 15]), ("Cellar Row", [14, 9, 75, 13]), ("The Vintner's Cellar", [24, 3, 32, 8]),
                   ("The Ash-choked Vault", [38, 3, 44, 8]), ("The Baker's Cellar", [22, 13, 36, 22]), ("The Coal-store", [46, 13, 54, 20]),
                   ("The Chandlery", [60, 3, 68, 8]), ("The Hearth-hall", [76, 8, 93, 32]), ("The Bellows-loft", [88, 14, 93, 18]),
                   ("The Map Alcove", [88, 3, 92, 6]), ("The Brothers' Rest", [76, 2, 85, 6]), ("The Burnt Gallery", [60, 42, 86, 48]),
                   ("The Fall in the Floor", [44, 42, 61, 52]), ("The Listening Gallery", [37, 50, 51, 60]), ("The Smoke Hall", [54, 53, 84, 72]),
                   ("The Tomb Stair", [63, 73, 70, 78])],
            clear={"hall": [76, 8, 93, 32, 2.5], "smoke": [54, 53, 84, 72, 0.0]})
json.dump(plan, open(os.path.join(HERE, "ashcellars_plan.json"), "w"), ensure_ascii=False)
print("\n".join(plan["rows"]))
