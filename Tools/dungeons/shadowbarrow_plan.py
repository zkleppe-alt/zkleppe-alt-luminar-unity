"""Shadowmere's barrow, drawn for Unity (chapter 9's dungeon): in at the barrow door on the knights' isle out in the black
mere, down under the water, and up at the far end into the nave of the chapel on the dry rise. The browser's puzzles
and story are kept (catacomb.js LV[8]): the knights in their ranks, the horses' ossuary behind its bricked niche and the
plate that wants its weight, the roots and the dark, the sunken grave crossed on the crook rings, the drowned galleries
and the General's bell, the high ledge where the compass was kept, the Drowned Warden, the light-shaft and its two
mirrors, the knights' seal that wants anointing, and Samuel's tomb. "Everything you have been given will be wanted
here": the staff, the hammer, the bell, the lantern, the mirror, the rope, the horn and the shield all have their place.
  - THE BARROW STAIR down from the isle, into
  - THE BARROW HALL: the knights of Shadowmere on their biers in ranks, the sunken barrow in the middle where the knights
    who fell at the ford lie under the floor (Sir Gareth among them), the banner-loft high in the north-west corner
    under its pulley; demons (clear them and the map alcove in the east wall opens); the great door in the south wall.
  - THE DARK SEPULCHRE to the west, behind a tangle of roots (the lantern): black, the horses' ossuary bricked up in its
    north wall (the hammer), the stone that was its marker, the plate in the floor that wants its weight; the key.
  - THE SUNKEN GRAVE to the east: the floor gone over a knight's grave, crossed on the crook rings (the staff); a drift
    of earth and ash in the north-east (the horn); the locked door, and the stair down under the mere.
  - THE DROWNED GALLERIES: a long pillared hall full of black water to the roof of a man's head. The General's bell
    on its post at the stair-head turns it. At high water swim to the far pier and cast the rope over the pulley to the
    ledge the water never reaches (the compass; the knights' roll); at low water the floor is yours, and the Drowned
    Warden with it. The vault of the great key in the west wall behind the knights' seal (Samuel's oil). Tobiah on the
    far shore in the south-west.
  - THE CHAMBER OF THE LIGHT-SHAFT through the south gate: noon down a shaft into a bronze bowl, a pier fallen across
    the way, a mirror on its stand, an empty bracket (Josiah's mirror), the sun-disc; the stair down to Samuel's tomb.
  - and from the great door, THE BROTHERS' WAY south under the mere, past the storm-column the dark turned on it (Ruth's
    shield), to THE BROTHERS' REST and the stair up into the nave.
Writes shadowbarrow_plan.json in the browser's level format for shadowbarrow.py.
"""
import json, os
HERE = os.path.dirname(os.path.abspath(__file__))
W, H = 100, 92
G = [["#"] * W for _ in range(H)]
def rect(x0, y0, x1, y1, c="."):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): G[y][x] = c
def put(x, y, c): G[y][x] = c
raised, ramps, TOP = [], [], []   # TOP: the high places inside the low rooms (they win over LOW)
LOW = []                                                        # the rooms at the galleries' depth (floor 0); everything else is the barrow's (2.5)

# ---------------- the barrow stair and the barrow hall ----------------
rect(49, 2, 51, 7); put(50, 1, "S")
rect(36, 8, 64, 32)
for x in (40, 44, 56, 60):                                      # the knights in their ranks, on their biers either side of the aisle
    for y in (12, 17, 22, 27): put(x, y, "T")
for x, y in [(38, 10), (62, 10), (38, 30), (62, 30), (46, 10), (54, 10), (46, 30), (54, 30)]: put(x, y, "O")
ramps.append(dict(r=[48, 13, 52, 14], axis="y", h0=2.5, h1=1.5)); ramps.append(dict(r=[48, 26, 52, 27], axis="y", h0=1.5, h1=2.5))
raised.append(dict(r=[46, 15, 54, 25], h=1.5))                  # the sunken barrow, the knights who fell at the ford under its floor
for x, y in [(47, 17), (53, 17), (47, 23), (53, 23)]: put(x, y, "T")
raised.insert(0, dict(r=[36, 8, 39, 13], h=7.0)); put(40, 11, "q"); put(36, 8, "C")   # the banner-loft, under its pulley
rect(65, 19, 65, 21, "2"); rect(66, 18, 69, 21); put(69, 20, "C")                     # the map alcove behind its bars
for x, y in [(43, 19), (57, 14), (58, 25), (42, 29), (51, 30)]: put(x, y, "pcbsp"[(x + y) % 5])
put(37, 31, "k"); put(63, 31, "t"); put(48, 8, "t"); put(50, 19, "t")
rect(49, 33, 51, 33, "G")                                       # the great door, south
# ---------------- the dark sepulchre, west, behind the roots ----------------
rect(31, 20, 35, 22); rect(33, 20, 33, 22, "r")
rect(6, 12, 30, 32)
for x, y in [(12, 16), (24, 16), (12, 28), (24, 28)]: put(x, y, "O")
rect(16, 8, 20, 10); rect(17, 11, 19, 11, "W"); put(18, 9, "B")   # the horses' ossuary, bricked up; the marker-stone in it
put(18, 24, "P")                                                # the plate that wants its weight
rect(10, 33, 12, 33, "1"); rect(9, 34, 13, 36); put(11, 36, "C") # the key's alcove behind its bars
for x, y, c in [(9, 20, "s"), (27, 30, "c"), (22, 13, "p")]: put(x, y, c)
put(7, 13, "t"); put(29, 31, "k"); put(16, 10, "C")
# ---------------- the sunken grave, east ----------------
rect(65, 24, 69, 25)
rect(70, 22, 92, 36)
rect(70, 28, 92, 30, "X")                                       # the floor gone over a knight's grave
put(81, 27, "R"); put(81, 31, "R")                              # the crook rings either side
put(72, 23, "t"); put(91, 35, "t")
rect(93, 24, 93, 24, "a"); rect(94, 22, 97, 26); put(97, 24, "C")   # a drift of earth and ash, and what it hides
rect(80, 37, 82, 37, "L")                                       # the locked door, and the way down
rect(80, 38, 82, 43)
for x, y, c in [(75, 34, "b"), (88, 24, "s")]: put(x, y, c)
# ---------------- the drowned galleries ----------------
rect(50, 47, 94, 68); LOW.append([50, 47, 94, 68])
rect(78, 44, 84, 46)                                            # the landing at the stair foot, over the water
put(81, 45, "I")                                                # the General's bell-post
put(81, 47, "H")                                                # a ladder down off the landing to the floor
for x in (58, 66, 74):
    for y in (52, 58, 64): put(x, y, "O")
TOP.append(dict(r=[85, 48, 87, 52], h=2.5))               # the far pier (just above high water)
TOP.append(dict(r=[88, 47, 94, 53], h=4.5)); put(87, 50, "q"); put(94, 48, "C")   # the ledge the water never reaches: the compass
TOP.append(dict(r=[50, 64, 55, 68], h=2.5))               # the far shore, south-west (Tobiah)
put(62, 60, "m")
for x, y, c in [(70, 54, "p"), (78, 62, "b"), (86, 60, "c"), (60, 50, "s")]: put(x, y, c)
put(84, 44, "t"); put(93, 66, "t"); put(52, 66, "t")
rect(49, 55, 49, 57, "4"); rect(44, 54, 48, 58); put(44, 56, "Q"); LOW.append([44, 54, 49, 58])   # the vault, behind the knights' seal
rect(66, 69, 68, 69, "5")                                       # the gate to the light-shaft
# ---------------- the chamber of the light-shaft ----------------
rect(56, 70, 80, 80); LOW.append([56, 69, 80, 85])
put(58, 78, "U")                                                # noon down the shaft, into the bowl: thrown east
put(66, 78, "#"); put(66, 77, "#")                              # a pier fallen across the way
put(62, 78, "M")                                                # the mirror on its stand
put(62, 72, "e")                                                # the empty bracket
put(78, 72, "o")                                                # the sun-disc
put(57, 71, "t")
rect(70, 81, 72, 81, "6"); rect(69, 82, 73, 85); put(71, 85, "v") # the stair down to the tomb
# ---------------- the brothers' way, and the brothers' rest ----------------
rect(48, 34, 52, 36); rect(28, 35, 47, 37)
rect(28, 38, 30, 78)
put(27, 55, "f")                                                # the storm-column the dark turned on the brothers' way
put(31, 55, "#")
rect(22, 79, 36, 88); put(29, 89, "N")
for x, y in [(22, 79), (36, 79), (22, 88), (36, 88)]: put(x, y, "T")
put(24, 84, "t"); put(34, 84, "k"); put(29, 40, "t")

raised = TOP + [dict(r=r, h=0.0) for r in LOW] + raised
raised.append(dict(r=[0, 0, 99, 91], h=2.5))
tall = [dict(r=[35, 7, 65, 33], h=12.0), dict(r=[5, 11, 31, 33], h=7.0), dict(r=[69, 21, 98, 37], h=7.5), dict(r=[49, 43, 95, 69], h=7.5),
        dict(r=[55, 69, 81, 86], h=6.5), dict(r=[21, 78, 37, 89], h=6.0)]
tablets = {
    "48,8": ["Cut over the barrow stair", "Here lie the knights of Shadowmere, who kept the marsh road, and who kept on keeping it after they were dead, until the brothers laid them down.", "“Are they not all ministering spirits, sent forth to minister for them who shall be heirs of salvation?” — Hebrews 1:14", "(The chapel above is bound. The way to it is down.)"],
    "50,19": ["In the sunken barrow", "The knights who fell at the ford lie here together, under the floor of the hall, so that the living walk over them every day and do not forget."],
    "63,31": ["On a bier at the end of the rank", "He studied them. That is all it says."],
    "7,13": ["A tablet in the dark sepulchre", "The knights' horses are buried in the niche in the north wall, in a stone ossuary. When the roof came down they bricked the niche shut and left it.", "The plate in the floor was for the ossuary's marker. It wants a weight."],
    "72,23": ["Past the sunken grave", "The floor gave way over a knight's grave. The brothers crossed on a ring and a crook, and left his sword where it lay."],
    "91,35": ["Scratched in the plaster by the stair", "Below are the drowned galleries. The marsh came in. General Samuel had a bell for the water, and a rope for the ledges, and a mirror for the dark, and he used none of them. He used to say the enemy left him nothing to do but watch."],
    "84,44": ["A tablet by the bell-post", "The General's bell hung here. Rung once, the water went down; rung again, it came back up. The brothers used it to wash the floors.", "The knights on the far shore will not let you rest once you are among them."],
    "93,66": ["Scratched along the far wall", "There is a ledge in the east where the water never reaches. The General kept the compass up there. Nobody ever saw him climb."],
    "52,66": ["On the far shore", "The brothers waited here for the water to go down, when the bell was rung. Some of them waited a long time."],
    "57,71": ["A tablet in the chamber of the light-shaft", "A shaft of noon comes down here into a bronze bowl. A pier fell in the way. Two mirrors: one stand, one bracket emptied. The disc wants the light."],
    "29,40": ["Over the brothers' way", "The brothers' road under the mere, from the barrow to the chapel on the rise. They carried the knights down it, one by one."],
    "24,84": ["Over the stair to the nave", "The brothers' resting-room. Above it, the nave: where the shadow hangs the General among the knights he lost."],
}
plan = dict(name="The Barrow of the Fallen Knights", fog=[7, 34], noNook=True, rows=["".join(r) for r in G], raised=raised, ramps=ramps, tall=tall,
            dark=[5, 8, 27, 36],
            water=[dict(r=[50, 47, 94, 68], hi=2.15, start="hi")],
            links={"50,1": {"to": "world"}, "29,89": {"to": "nave"}, "71,85": {"to": 1, "at": [22, 5], "face": 0}},
            chests={"11,36": {"key": 1}, "69,20": {"map": True}, "94,48": {"compass": True}, "44,56": {"bosskey": True},
                    "36,8": {"gold": 150, "pot": ["potion", 2]}, "16,10": {"gold": 120, "pot": ["potion", 2]}, "97,24": {"gold": 160, "pot": ["elixir", 1]}},
            gates={"1": {"when": "plates", "cells": ["18,24"]}, "2": {"when": "clear", "rect": [36, 8, 64, 32]}, "4": {"when": "relic"},
                   "5": {"when": "clear", "rect": [50, 47, 94, 68]}, "6": {"when": "sun", "disc": "78,72"}},
            rings={"81,27": {"land": [81, 26]}, "81,31": {"land": [81, 32]}}, roots={"33,20": {}},
            storms={"27,55": "e"}, suns={"58,78": "e"}, mirrors={"62,78": 0}, brackets={"62,72": 1},
            books={"37,31": 0, "29,31": 1, "34,84": 2}, tablets=tablets,
            loculi=[[6, 12, 30, 32], [22, 79, 36, 88]], carved=[[0, 0, 99, 91]],
            named=[("The Barrow Stair", [48, 1, 52, 7]), ("The Barrow Hall", [35, 8, 65, 32]), ("The Banner-loft", [36, 8, 39, 13]), ("The Map Alcove", [65, 18, 69, 22]),
                   ("The Dark Sepulchre", [5, 8, 35, 36]), ("The Sunken Grave", [64, 22, 98, 37]), ("The Drowned Galleries", [44, 43, 95, 69]),
                   ("The High Ledge", [85, 47, 94, 53]), ("The Vault of the Great Key", [44, 54, 49, 58]), ("The Chamber of the Light-shaft", [56, 69, 80, 80]),
                   ("The Tomb Stair", [69, 81, 73, 85]), ("The Brothers' Way", [27, 33, 52, 78]), ("The Brothers' Rest", [21, 78, 37, 89])],
            clear={"hall": [36, 8, 64, 32, 2.5], "galleries": [50, 47, 94, 68, 0.0]})
json.dump(plan, open(os.path.join(HERE, "shadowbarrow_plan.json"), "w"), ensure_ascii=False)
print("\n".join(plan["rows"]))
