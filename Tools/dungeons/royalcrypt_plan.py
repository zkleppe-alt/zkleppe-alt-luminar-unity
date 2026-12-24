"""Stormgate's royal crypt, drawn for Unity (chapter 8's dungeon), under the Royal Circle; in at the Royal Mausoleum's
stair, up at the far end to the cathedral's nave on the Temple Mount. The browser's puzzles and story stay (the storm-
columns' lightning, Ruth's shield raised in it and turned to the copper rods, the plate under the guard's ossuary, the
Stormbound Warden, Ruth's tomb); the places are new, fitted to a king's city that buries its kings, its guard and its
people together:
  - THE ROTUNDA under the mausoleum's dome: the stair down, the Founder's tomb in the middle, his effigy on it.
  - THE KINGS' GALLERY: a long vaulted gallery north from the rotunda, the kings of Stormgate on their tombs either side,
    effigies with their crowns at their feet; the locked door in its west wall, down to the storm galleries.
  - THE CRYPT HALL at its head, under the Royal Circle's heart: piers in two ranks, demons (clear them and the map
    alcove opens), the bell-loft high in the west wall under a pulley (Lydia's rope); the great door north to the
    Guards' Rest and the stair up to the nave.
  - THE GUARD'S OSSUARY to the west: the king's guard laid with their shields over them; a stone plate in the floor and a
    stone block to set on it (the bars over the key's alcove); a walled-up tomb (the hammer).
  - THE PEOPLE'S CATACOMBS to the east: lanes of niches, every citizen of Stormgate by name, in the dark (the lantern);
    the compass.
  - THE STORM GALLERIES, deeper, south-west: the storm-columns throw their lightning across the hall; raise Ruth's
    shield in it and turn it to the copper rods; the Stormbound Warden; the little room behind the lightning; the vault
    of the great key; the stair down to Ruth's tomb.
Writes royalcrypt_plan.json in the browser's level format for royalcrypt.py.
"""
import json, math, os
HERE = os.path.dirname(os.path.abspath(__file__))
W, H = 100, 82
G = [["#"] * W for _ in range(H)]
def rect(x0, y0, x1, y1, c="."):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): G[y][x] = c
def put(x, y, c): G[y][x] = c
def disc(cx, cy, r, c="."):
    for y in range(int(cy - r) - 1, int(cy + r) + 2):
        for x in range(int(cx - r) - 1, int(cx + r) + 2):
            if (x - cx) ** 2 + (y - cy) ** 2 <= r * r + 0.5: G[y][x] = c
raised, ramps = [], []

# ---------------- the rotunda under the mausoleum, and the Kings' Gallery ----------------
disc(50, 70, 6.5); rect(49, 77, 51, 78); put(50, 78, "S")
put(50, 70, "T")                                             # the Founder's tomb
for a in range(0, 360, 60):
    put(50 + round(5 * math.cos(math.radians(a))), 70 + round(5 * math.sin(math.radians(a))), "O")
rect(45, 40, 55, 63)                                         # the gallery
for y in range(43, 62, 4):
    put(46, y, "T"); put(54, y, "T")                         # the kings on their tombs, either side
for y in range(41, 63, 4):
    put(48, y, "O"); put(52, y, "O")
rect(44, 55, 44, 57, "L")                                    # the locked door, down to the storm galleries
put(47, 41, "t"); put(53, 62, "t")
# ---------------- the crypt hall at its head ----------------
rect(34, 18, 65, 38)
for x in (40, 47, 53, 60):
    for y in (23, 33): put(x, y, "O")
rect(45, 39, 55, 39)
raised.insert(0, dict(r=[34, 18, 39, 22], h=7.0)); put(40, 20, "q"); put(35, 18, "C")   # the bell-loft under its pulley
rect(67, 19, 70, 22); rect(66, 20, 66, 21, "2"); rect(66, 27, 66, 29); put(70, 19, "C")                      # the map alcove behind its bars
for x, y, c in [(42, 28, "p"), (58, 28, "c"), (50, 24, "b"), (37, 34, "s"), (63, 34, "p")]: put(x, y, c)
put(36, 37, "k"); put(64, 37, "t")
rect(49, 17, 51, 17, "G")                                     # the great door
rect(44, 9, 56, 16); put(50, 9, "N")                          # the Guards' Rest, the stair up to the nave
for x, y in [(44, 16), (56, 16), (44, 9), (56, 9)]: put(x, y, "T")
put(45, 12, "t")
# ---------------- the guard's ossuary, west ----------------
rect(8, 24, 30, 36); rect(31, 29, 33, 31)                    # its hall and the passage from the crypt hall
for x in (14, 20, 26):
    for y in (27, 33): put(x, y, "O")
put(17, 30, "P"); put(27, 30, "B")                            # the plate, and the stone block to set on it
rect(4, 29, 6, 31); rect(7, 29, 7, 31, "1"); put(4, 30, "C")  # the key's alcove behind its bars
put(19, 23, "W"); rect(17, 20, 21, 22); put(19, 20, "C")      # the walled-up tomb (the hammer)
put(9, 25, "t"); put(29, 35, "k")
for x, y, c in [(12, 34, "c"), (24, 26, "s")]: put(x, y, c)
# ---------------- the people's catacombs, east, in the dark ----------------
rect(67, 27, 69, 29)                                          # the passage from the crypt hall
for y in (24, 28, 32, 36, 40): rect(70, y, 94, y + 1)        # the lanes of niches, east-west
for x in (70, 78, 86, 94): rect(x, 24, x + 1, 41)              # and north-south
put(94, 24, "C")                                               # the compass, deep in
put(85, 33, "C")
put(71, 41, "t")
# ---------------- the storm galleries ----------------
rect(40, 55, 43, 57); ramps.append(dict(r=[40, 55, 43, 57], axis="x", h0=0.0, h1=2.5))
rect(4, 48, 39, 74)                                           # the great storm hall
put(4, 52, "f")                                                # storm-column 1: east along row 52 (the strip behind it)
put(30, 48, "f")                                               # 2: south down column 30, as far as the pier at row 58
put(30, 58, "O")
put(39, 70, "f")                                               # 3: west along row 70, as far as the pier at x 24
put(24, 70, "O")
for x, y in [(18, 60), (22, 54), (34, 62)]: put(x, y, "z")    # the copper rods
for x, y in [(12, 64), (8, 58), (28, 66)]: put(x, y, "O")
put(22, 62, "m")
for x, y in [(10, 56), (14, 68), (35, 60), (26, 72)]: put(x, y, "pcbs"[(x + y) % 4])
put(6, 49, "C"); put(16, 49, "t")                              # the little room behind the lightning: the strip behind bolt 1
put(8, 73, "k"); put(38, 73, "t")
rect(20, 75, 21, 75, "3"); rect(17, 76, 24, 80); put(20, 80, "v")   # the gate, the tomb-stair
rect(32, 75, 33, 75, "4"); rect(30, 76, 36, 79); put(34, 79, "Q")   # the vault of the great key

for x, y in [(36, 19), (66, 37)]:
    if G[y][x] == ".": put(x, y, "t")
raised.append(dict(r=[0, 0, 99, 47], h=2.5)); raised.append(dict(r=[40, 48, 99, 81], h=2.5))
tall = [dict(r=[43, 62, 58, 79], h=8.0), dict(r=[44, 39, 56, 64], h=8.6), dict(r=[33, 17, 67, 39], h=11.0), dict(r=[43, 8, 57, 17], h=5.6),
        dict(r=[3, 19, 34, 37], h=6.4), dict(r=[66, 18, 96, 42], h=4.6), dict(r=[3, 47, 44, 81], h=7.0)]
tablets = {
    "47,41": ["Over the gallery's north arch", "Here lie the kings of Stormgate, and the guard that kept them, and the people they kept.", "“Ye also, as lively stones, are built up a spiritual house.” — 1 Peter 2:5"],
    "53,62": ["By the Founder's rotunda", "Aldred the Founder, first king of Stormgate. He laid the Temple Mount's first stone before he laid his own hall's. His sons have done the same, or tried."],
    "64,37": ["On a pier of the crypt hall", "The kings lie south of the hall, the guard west, the people east. Under one roof. That was the Founder's rule."],
    "45,12": ["In the Guards' Rest", "The guard stood their watch here over the stair to the nave, a hundred years. The last watch went up the stair and did not come down."],
    "36,19": ["At the foot of the bell-loft", "The bell-ringers rang the dead to their rest from up there, a bell for every king, a bell for every citizen. The loft has been empty since the dark."],
    "66,37": ["Scratched on the hall's east pier", "Someone keeps the people's lamps lit in the east. Or did."],
    "9,25": ["Over the guard's ossuary", "The king's guard, with their shields laid over them. They kept the king's door. Some of them kept it too well and nothing else."],
    "71,41": ["At the mouth of the people's catacombs", "Every citizen of Stormgate by name: the weavers and the bakers and the coopers, the sailors and the widows. The kings lie no deeper than they do."],
    "16,49": ["Behind the lightning, on the wall", "Whoever reads this came through the storm with a shield over them. Good. Now hold it over someone else."],
    "38,73": ["In the storm galleries", "The storm-columns were built to keep the crypt. The dark turned them on whoever comes. Nothing crosses their bolts without a shield made for it."],
}
plan = dict(name="The Crypt of the Kings", fog=[7, 34], noNook=True, rows=["".join(r) for r in G], raised=raised, ramps=ramps, tall=tall,
            dark=[67, 23, 95, 42],
            links={"50,78": {"to": "world"}, "50,9": {"to": "nave"}, "20,80": {"to": 1, "at": [22, 5], "face": 0}},
            chests={"4,30": {"key": 1}, "70,19": {"map": True}, "94,24": {"compass": True}, "34,79": {"bosskey": True},
                    "35,18": {"gold": 150, "pot": ["potion", 2]}, "19,20": {"gold": 120, "pot": ["potion", 2]}, "85,33": {"gold": 100, "pot": ["elixir", 1]}, "6,49": {"gold": 160, "pot": ["potion", 2]}},
            gates={"1": {"when": "plates", "cells": ["17,30"]}, "2": {"when": "clear", "rect": [34, 18, 66, 38]}, "3": {"when": "clear", "rect": [4, 48, 39, 74]}, "4": {"when": "rods"}},
            storms={"4,52": "e", "30,48": "s", "39,70": "w"}, books={"36,37": 0, "29,35": 1, "8,73": 2}, tablets=tablets,
            loculi=[[8, 24, 30, 36], [67, 23, 95, 42], [44, 39, 56, 64]], carved=[[0, 0, 99, 81]],
            named=[("The Rotunda of the Founder", [43, 63, 57, 78]), ("The Kings' Gallery", [44, 39, 56, 62]), ("The Crypt Hall", [33, 17, 67, 38]),
                   ("The Bell-loft", [34, 18, 39, 22]), ("The Map Alcove", [66, 19, 70, 22]), ("The Guards' Rest", [43, 8, 57, 16]),
                   ("The Guard's Ossuary", [3, 19, 33, 37]), ("The People's Catacombs", [66, 23, 95, 42]), ("The Storm Galleries", [3, 47, 44, 74]),
                   ("Behind the Lightning", [4, 48, 29, 51]), ("The Vault of the Great Key", [30, 75, 36, 79]), ("The Tomb Stair", [17, 75, 24, 80])],
            clear={"hall": [34, 18, 66, 38, 2.5], "storm": [4, 48, 39, 74, 0.0]})
json.dump(plan, open(os.path.join(HERE, "royalcrypt_plan.json"), "w"), ensure_ascii=False)
print("\n".join(plan["rows"]))
