"""Hellgate's ossuary, drawn for Unity (chapter 10's dungeon): in at the pilgrims' ossuary just inside the Great Gate, in
the First Circle, and up at the far end by a long stair through the mountain into the nave of the Desecrated Cathedral
on the Citadel. The browser's puzzles and story are kept (catacomb.js LV[9]): the pilgrims' hall and its bell-loft, the
chasm of the fire crossed on the crook rings, the first pilgrims' ossuary and its plate, the little crypt behind the
roots (the book of names), the walled tomb, the void galleries where the lightning the Thunder Lord sent north came down
and stayed (storm-columns, copper rods), the water in the corner with its bell-post, the Void Warden, the light-shaft and
its mirrors, the sealed vault that opens to a trumpet, and Michael's tomb. "Everything you have been given will be
wanted here": staff, hammer, bell, lantern, mirror, rope, horn, shield and oil all have their place.
  - THE OSSUARY STAIR down from the First Circle into
  - THE PILGRIMS' HALL: shelf over shelf of the pilgrims' bones, their tombs in ranks (Eli of Saltmere among them), the
    bell-loft in the north-west corner under its pulley; demons (clear them and the map alcove in the west wall opens);
    a walled tomb in the east wall (the hammer); a reliquary sealed with the knights' oil (Samuel's horn); the great door
    north to the Long Stair.
  - THE LITTLE CRYPT west, behind the roots (the lantern), in the dark: the book of names.
  - THE CHASM OF THE FIRE west: the floor gone down into the dark, crossed on the crook rings (the staff); beyond it the
    first pilgrims' ossuary, its plate, and the stone that wants setting on it (the key).
  - THE VOID GALLERIES east, down the bone stair behind the locked door: storm-columns throw their lightning across them;
    behind the first bolt, Sergeant Ira (Ruth's shield); three copper rods open a little side room; the Void Warden; the
    sealed vault of the great key (Michael's trumpet).
  - THE CISTERN off the galleries: a sunken basin full of black water; the bell-post on its rim (the Tide Bell); the
    compass on the basin floor.
  - THE CHAMBER OF THE LIGHT-SHAFT through the gate the Warden keeps: noon, a fallen pier, a mirror, an empty bracket
    (Josiah's mirror), the disc; a drift of ash in a side niche (Gideon's horn); the stair down to Michael's tomb.
  - and from the great door, THE LONG STAIR up through the mountain to THE BROTHERS' WATCH and the stair into the nave.
Writes hellossuary_plan.json in the browser's level format for hellossuary.py.
"""
import json, os
HERE = os.path.dirname(os.path.abspath(__file__))
W, H = 104, 92
G = [["#"] * W for _ in range(H)]
def rect(x0, y0, x1, y1, c="."):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1): G[y][x] = c
def put(x, y, c): G[y][x] = c
raised, ramps, TOP, LOW = [], [], [], []

# ---------------- the ossuary stair and the pilgrims' hall ----------------
rect(49, 85, 51, 88); put(50, 89, "S")
rect(38, 56, 62, 84)
for x in (42, 46, 54, 58):
    for y in (61, 66, 71, 76, 81): put(x, y, "T")
for x, y in [(40, 63), (60, 63), (40, 74), (60, 74), (50, 58), (50, 82)]: put(x, y, "O")
TOP.append(dict(r=[38, 56, 41, 60], h=7.0)); put(42, 58, "q"); put(38, 56, "C")       # the bell-loft, under its pulley
rect(37, 80, 37, 82, "2"); rect(34, 79, 36, 83); put(34, 81, "C")                       # the map alcove behind its bars
rect(63, 80, 63, 82, "W"); rect(64, 80, 66, 82); put(66, 81, "C")                       # the walled tomb
rect(37, 64, 37, 66, "8"); rect(34, 64, 36, 66); put(34, 65, "C")                       # the reliquary, sealed with oil
for x, y, c in [(44, 69, "p"), (56, 64, "c"), (52, 74, "b"), (44, 79, "s"), (57, 79, "p")]: put(x, y, c)
put(48, 84, "t"); put(61, 57, "k"); put(39, 70, "t"); put(52, 66, "t")
rect(49, 55, 51, 55, "G")                                                               # the great door, north
# ---------------- the little crypt, behind the roots, in the dark ----------------
rect(33, 60, 37, 62); rect(35, 60, 35, 62, "r")
rect(24, 57, 32, 65)
put(25, 58, "t")
# ---------------- the chasm of the fire, and the first pilgrims' ossuary ----------------
rect(33, 69, 37, 71)
rect(8, 68, 32, 84)
rect(8, 73, 32, 75, "X")                                                                # the floor gone down into the dark
put(20, 72, "R"); put(20, 76, "R")                                                      # the crook rings either side
put(31, 68, "t")
put(14, 80, "P"); put(28, 83, "B")                                                      # the plate, and the stone for it
rect(19, 85, 21, 85, "1"); rect(19, 86, 21, 88); put(20, 88, "C")                       # the key's alcove behind its bars
for x, y, c in [(12, 70, "c"), (24, 81, "s"), (10, 83, "p")]: put(x, y, c)
put(9, 77, "k")
# ---------------- the bone stair and the void galleries ----------------
rect(63, 76, 67, 78); rect(68, 76, 68, 78, "L")
rect(69, 76, 75, 78); ramps.append(dict(r=[69, 76, 75, 78], axis="x", h0=2.5, h1=0.0)); LOW.append([69, 76, 75, 78])
rect(76, 42, 96, 82); LOW.append([76, 42, 97, 87])
put(76, 46, "f")                                                                        # storm 1: east along row 46 (the strip behind it)
put(96, 60, "f"); put(80, 60, "O")                                                      # storm 2: west along row 60, to the pier
put(88, 82, "f"); put(88, 66, "O")                                                      # storm 3: north up column 88, to the pier
for x, y in [(86, 54), (80, 70), (94, 74)]: put(x, y, "z")                              # the copper rods
for x, y in [(82, 52), (92, 52), (82, 78), (93, 66)]: put(x, y, "O")
put(84, 72, "m")
for x, y, c in [(90, 56, "p"), (79, 64, "c"), (92, 78, "b"), (84, 62, "s")]: put(x, y, c)
put(95, 43, "C"); put(78, 43, "t")                                                      # behind the lightning
rect(97, 63, 97, 65, "7"); rect(98, 62, 102, 66); put(102, 64, "C"); LOW.append([98, 62, 102, 66])   # the rods' little room
rect(85, 83, 87, 83, "4"); rect(84, 84, 88, 87); put(86, 87, "Q")                       # the sealed vault (the trumpet)
put(77, 81, "t"); put(96, 81, "k"); put(77, 62, "I")                                    # the bell-post by the cistern's mouth
# ---------------- the cistern: a sunken basin off the galleries ----------------
rect(75, 66, 75, 68); LOW.append([75, 66, 75, 68])
rect(64, 58, 74, 73); TOP.append(dict(r=[64, 58, 74, 73], h=-2.0))
put(74, 67, "H")                                                                        # a ladder up out of the basin
put(66, 60, "C")                                                                        # the compass, on the basin floor
# ---------------- the chamber of the light-shaft ----------------
rect(75, 50, 75, 52, "5")
rect(64, 44, 74, 56); LOW.append([64, 38, 75, 56])
put(73, 55, "U")                                                                        # noon, thrown west along the floor
put(67, 55, "#"); put(67, 54, "#")                                                      # a pier fallen across the way
put(70, 55, "M")                                                                        # the mirror on its stand
put(70, 46, "e")                                                                        # the empty bracket
put(65, 46, "o")                                                                        # the sun-disc
put(74, 45, "t")
rect(64, 43, 66, 43, "6"); rect(64, 38, 66, 42); put(65, 38, "v")                       # the stair down to the tomb
put(70, 43, "a"); rect(68, 40, 72, 42); put(72, 41, "C"); LOW.append([68, 40, 72, 43])  # the ash niche
# ---------------- the long stair, and the brothers' watch ----------------
rect(49, 30, 51, 54); ramps.append(dict(r=[49, 30, 51, 54], axis="y", h0=12.0, h1=2.5))
rect(44, 18, 56, 29); TOP.append(dict(r=[44, 18, 56, 29], h=12.0)); put(50, 17, "N")
for x, y in [(44, 18), (56, 18), (44, 29), (56, 29)]: put(x, y, "T")
put(46, 22, "t"); put(54, 22, "k")

raised = TOP + [dict(r=r, h=0.0) for r in LOW] + raised + [dict(r=[0, 0, W - 1, H - 1], h=2.5)]
tall = [dict(r=[37, 55, 63, 85], h=12.0), dict(r=[23, 56, 33, 66], h=6.0), dict(r=[7, 67, 33, 89], h=7.0), dict(r=[75, 41, 98, 88], h=7.5),
        dict(r=[63, 57, 75, 74], h=5.5), dict(r=[63, 37, 75, 57], h=6.5), dict(r=[48, 29, 52, 55], h=16.0), dict(r=[43, 17, 57, 30], h=17.5),
        dict(r=[97, 61, 103, 67], h=4.5)]
tablets = {
    "48,84": ["Cut over the ossuary stair", "The pilgrims who came to Hellgate to pray against the dark, and died at its gate, are laid here: ten thousand, by the brothers' count, and every one by name.", "“For the trumpet shall sound, and the dead shall be raised incorruptible.” — 1 Corinthians 15:52", "(The cathedral above is bound. The way to it is down.)"],
    "52,66": ["On the lid of a pilgrim's tomb", "“And God shall wipe away all tears from their eyes.”"],
    "39,70": ["High in the bell-loft, cut under it", "The pilgrims' bell hung up there, rung once for every pilgrim who reached the city. It has not rung in fifteen years."],
    "25,58": ["In the little crypt", "The brothers kept the book of names here, where the roots could not get at it. The roots got at it."],
    "31,68": ["A tablet on the near side of the chasm", "The floor here went down into the dark in the year of the fire. The brothers set rings on posts to cross it with a crook.", "On the far side, the ossuary of the first pilgrims, and a plate in the floor that wants its weight."],
    "78,43": ["Behind the lightning, on the wall", "Whoever reads this came through the bolt with a shield over them. The ending is not ours to bring. Keep the gate."],
    "77,81": ["Scratched by the bone stair", "Below: the void galleries. The lightning the Thunder Lord sent north came down here and stayed. Water stands in the cistern. And at the end of it all a shaft of light the General would not look at."],
    "74,45": ["A tablet in the chamber of the light-shaft", "The shaft throws the light along the floor. A pier is down across it. One bracket stands empty, and one mirror turns. The disc wants the light."],
    "46,22": ["Over the stair to the nave", "The brothers' watch. Above it, the desecrated nave, where the shadow hangs the General."],
}
plan = dict(name="The Ossuary of the Pilgrims", fog=[7, 34], noNook=True, rows=["".join(r) for r in G], raised=raised, ramps=ramps, tall=tall,
            dark=[23, 56, 33, 66],
            water=[dict(r=[64, 58, 74, 73], hi=-0.1, lo=-2.2, start="hi")],
            links={"50,89": {"to": "world"}, "50,17": {"to": "nave"}, "65,38": {"to": 1, "at": [22, 5], "face": 0}},
            chests={"20,88": {"key": 1}, "34,81": {"map": True}, "66,60": {"compass": True}, "86,87": {"bosskey": True},
                    "38,56": {"gold": 200, "pot": ["potion", 2]}, "66,81": {"gold": 150, "pot": ["potion", 2]}, "34,65": {"gold": 180, "pot": ["elixir", 1]},
                    "95,43": {"gold": 200, "pot": ["potion", 2]}, "102,64": {"gold": 220, "pot": ["potion", 2]}, "72,41": {"gold": 160, "pot": ["elixir", 1]}},
            gates={"1": {"when": "plates", "cells": ["14,80"]}, "2": {"when": "clear", "rect": [38, 56, 62, 84]}, "4": {"when": "relic"},
                   "5": {"when": "clear", "rect": [76, 42, 96, 82]}, "6": {"when": "sun", "disc": "65,46"}, "7": {"when": "rods"}, "8": {"when": "oil"}},
            rings={"20,72": {"land": [20, 71]}, "20,76": {"land": [20, 77]}}, roots={"35,60": {}},
            storms={"76,46": "e", "96,60": "w", "88,82": "n"}, suns={"73,55": "w"}, mirrors={"70,55": 0}, brackets={"70,46": 1},
            books={"61,57": 0, "9,77": 1, "96,81": 2, "54,22": 0}, tablets=tablets,
            loculi=[[38, 56, 62, 84], [8, 68, 32, 84], [24, 57, 32, 65]], carved=[[0, 0, W - 1, H - 1]],
            named=[("The Ossuary Stair", [48, 84, 52, 89]), ("The Pilgrims' Hall", [37, 55, 63, 84]), ("The Bell-loft", [38, 56, 41, 60]),
                   ("The Map Alcove", [33, 79, 37, 83]), ("The Walled Tomb", [63, 80, 66, 82]), ("The Reliquary", [33, 64, 37, 66]),
                   ("The Little Crypt", [23, 56, 37, 66]), ("The Chasm of the Fire", [7, 67, 37, 89]), ("The Bone Stair", [63, 75, 75, 79]), ("The Void Galleries", [76, 41, 103, 88]),
                   ("Behind the Lightning", [76, 42, 96, 45]), ("The Cistern", [63, 57, 75, 74]), ("The Chamber of the Light-shaft", [63, 43, 75, 57]),
                   ("The Tomb Stair", [63, 37, 67, 43]), ("The Ash Niche", [67, 39, 73, 43]), ("The Long Stair", [48, 30, 52, 55]), ("The Brothers' Watch", [43, 17, 57, 30])],
            clear={"hall": [38, 56, 62, 84, 2.5], "galleries": [76, 42, 96, 82, 0.0]})
json.dump(plan, open(os.path.join(HERE, "hellossuary_plan.json"), "w"), ensure_ascii=False)
print("\n".join(plan["rows"]))
