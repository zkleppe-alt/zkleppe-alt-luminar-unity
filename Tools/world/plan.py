"""Luminar world plan, draft 1 (agreed size: 2x).

Everything is drawn on a 1000 x 1100 map, north up, x to the east, y to the SOUTH (like the plan page).
build_world.py turns it into Unity terrain. Edit this file and rerun to reshape the world.
"""
MAP_W, MAP_H = 1000, 1400   # 1400 tall: the southern isles lie out across open water
WORLD_SCALE = 2.0                          # agreed: 2x the browser game's distances
METRES_PER_UNIT = 760 * 1.5 / 1000 * WORLD_SCALE   # browser 760 tiles x 1.5 m, spread over 1000 units -> 2.28 m
SEA_LEVEL = 20.0                           # metres; terrain spans 0..MAX_HEIGHT
MAX_HEIGHT = 700.0

COAST = [(70,110),(105,60),(150,18),(205,6),(262,16),(300,48),(360,52),(470,66),(560,45),(680,60),(780,40),(880,70),(950,130),(968,230),(932,300),
         (952,400),(925,500),(960,580),(985,660),(952,742),(932,820),(902,880),(882,960),(800,1010),(704,1002),(662,1032),
         (620,1002),(540,1022),(450,1042),(360,1012),(262,1040),(180,1002),(110,962),(80,900),(50,820),(70,730),(40,650),
         (76,560),(45,470),(70,380),(40,290),(60,200)]

# Ranges: (name, centre line, peak metres above the land, half-width metres, ridged?)
RIDGES = [
    ("Scholar's Mount",[(158,54),(199,32),(246,54)],                300, 330, True),   # the Northern Reach; Mario's tower on top
    ("Ironback Hills", [(132,322),(200,362),(234,410),(252,508)],   130, 240, True),
    ("Crystal Massif", [(524,124),(640,102),(760,92),(822,142)],    430, 420, True),
    ("The Divide",     [(602,282),(616,402),(582,562),(562,628)],   170, 230, True),
    ("Dust Rim N",     [(318,214),(420,200),(505,198)],              70, 170, False),
    ("Dust Rim SW",    [(318,520),(352,566),(408,588)],              55, 140, False),   # gap at x 410-480: the Thorn Gap
    ("Dust Rim SE",    [(486,588),(536,566),(560,520)],              60, 140, False),
    ("Stormgate Heights",[(700,902),(780,912),(852,912)],            75, 140, False),
    ("Aldric's Bluff",  [(122,640),(150,634),(178,640)],               32,  50, False),   # the waterfall cave: the Homestead's north wall
]
# Hellgate (Zak, Dec 2026: the fallen fortress city "fit to the mountain more naturally"): no round plot. Its seven circles
# climb the volcano's south-west shoulder, where the ridge from the Crystal Massif meets the cone: each circle a terrace cut
# and filled into the slope, stepping up toward the citadel cut into the cone. Metres from the village centre (x east,
# z north); "bear" the way the circles face downhill (degrees from north); levels relative to "level" (the 4th circle's floor).
TERRACED = {
    # Stormgate (Zak, Dec 2026: "the Pinnacle of Luminar"): a round hill city on the coast, three circles on one centre,
    # full round (half 180): the Lower City (its Grand Courtyard, the markets, the guilds), the Royal Circle (the King's Hall,
    # the lords' houses, the Royal Mausoleum), and the Temple Mount on the summit (the cathedral and its court). Levels are
    # metres above the Lower City's floor; outside the curtain the ground falls back to the land (and the sea keeps its own).
    "Stormgate": dict(level=30.0, fx=0.0, fz=0.0, bear=180.0, half=180.0, fade=1.0, outer=144.0, blend=34.0, core=0.0, core_blend=0.0, step_in=1.5,
                      radii=[140, 86, 46], levels=[-3, 0, 14, 30], keep_sea=True,
                      dig=[[-52.0, -246.0, 62.0, -183.0, 4.0, 3.0]]),   # the Royal Harbour's basin, below the Great Gate
    "Hellgate": dict(level=230.0, fx=56.57, fz=56.57, bear=225.0, half=62.0, fade=14.0, outer=185.0, blend=30.0, core=30.0, core_blend=14.0, step_in=1.5,
                     radii=[185, 150, 128, 108, 90, 72, 54, 36], levels=[-50, -50, -38, -25, -12, 0, 12, 25, 42]),
}
VOLCANO = dict(x=875, y=168, height=390, radius_m=260, crater_m=42)

# Regions (soft-edged) that shape the ground and its paint
REGIONS = {
    "fells":   [(100,60),(300,52),(330,150),(268,200),(120,196)],          # the Reach's green slopes
    "disillusion": [(62,520),(210,518),(246,600),(232,720),(200,830),(100,846),(55,760),(56,620)],  # Forest of Disillusionment
    "mistral": [(98,1272),(130,1252),(185,1252),(214,1278),(194,1310),(140,1316),(104,1300)],    # ~230 units (520 m) off Saltmere
    "tabor":   [(352,1300),(380,1256),(440,1240),(506,1252),(536,1296),(516,1346),(452,1368),(386,1358)],  # wide and low
    "sunfall": [(662,1284),(690,1250),(748,1248),(778,1282),(754,1320),(694,1322)],
    "iron":    [(92,300),(252,288),(302,360),(292,520),(200,562),(110,502),(80,402)],
    "scrub":   [(300,232),(520,212),(585,300),(585,480),(520,568),(392,590),(300,520),(282,380)],
    "basin":   [(330,260),(500,242),(552,305),(552,462),(498,532),(402,552),(330,494),(312,380)],
    "thorn":   [(300,642),(520,640),(600,702),(580,862),(480,942),(330,932),(262,822),(272,702)],
    "conifer": [(470,182),(560,250),(630,296),(730,300),(810,250),(836,300),(762,344),(640,344),(540,304),(466,240)],
    "ash":     [(660,382),(802,302),(902,322),(912,462),(822,562),(702,582),(660,482)],
    "marsh":   [(760,602),(902,582),(962,662),(942,762),(842,792),(760,722)],
    "saltmarsh":[(86,852),(250,846),(286,940),(204,1002),(100,962)],
    "hellgate":[(812,82),(948,132),(962,262),(882,302),(830,282),(768,262),(750,222),(780,182),(798,142)],   # the volcano, and the city on its south-west shoulder
}
SALT_PAN = dict(x=420, y=420, rx=58, ry=30)

# Lakes: level None = settle on the ground where it lies
LAKES = [
    dict(name="Crystal Lake", x=650, y=226, rx=46, ry=22, level=None),
    dict(name="The Tarn", x=232, y=89, rx=9, ry=6.5, level=None),          # Northern Reach mountain lake (fishing)
    dict(name="Glade Pool", x=238, y=128, rx=4, ry=3.5, level=None),        # below the waterfall
    dict(name="Aldric's Pool", x=150, y=650, rx=5, ry=3, level=None, in_plot=True),       # under the falls by Sir Aldric's cave, inside the meadow
    dict(name="Homestead Pond", x=166, y=688, rx=6, ry=4, level=None, in_plot=True),      # the meadow's pond, where the rill ends
    dict(name="Hermit's Pond", x=88, y=630, rx=7, ry=5, level=None),        # Old Abiel's pond in the west of the forest
    dict(name="Shadow Mere",  x=862, y=692, rx=52, ry=30, level=21.2),
    dict(name="Saltmere Lagoon", x=212, y=936, rx=62, ry=28, level=SEA_LEVEL),
]
# Rivers flow from the first point to the last; widths in metres
RIVERS = [
    dict(name="Hearth River",  width=13, pts=[(128,150),(160,182),(192,222),(250,282),(306,342),(300,452),(286,532),(266,622),(240,722),(214,822),(196,900),(205,930)]),
    dict(name="Tarn Beck",     width=6,  pts=[(236,96),(240,126),(232,160),(212,186),(186,204)], from_lake="The Tarn"),
    # (Aldric's Run, the rill from his pool to the meadow pond, is built with the meadow: a river here would cut a ditch through the levelled plot)
    dict(name="Ford Beck",     width=6,  pts=[(244,596),(200,590),(148,585),(100,586),(58,580)]),   # the forest's northern stream, west to the sea
    dict(name="Saltwood Brook",width=6,  pts=[(232,768),(200,770),(150,776),(110,778),(58,782)]),   # and its southern one
    dict(name="Iron Beck",     width=8,  pts=[(150,432),(212,452),(298,462)]),
    dict(name="Great River",   width=20, pts=[(650,248),(660,340),(690,420),(680,520),(670,600),(660,700),(650,800),(630,868),(596,922),(584,975),(582,1015)], from_lake="Crystal Lake"),   # bends west round Stormgate's hill to the sea (Dec 2026)
    dict(name="Shadow Branch", width=11, pts=[(670,622),(742,652),(812,682),(840,690)]),
    dict(name="Mere Outflow",  width=11, pts=[(912,700),(990,700)]),
    dict(name="Thorn River",   width=13, pts=[(562,640),(522,702),(452,762),(412,842),(384,932),(372,1020)]),
]
DRY_WASHES = [[(360,282),(392,352),(414,404)], [(522,332),(462,400),(444,414)]]

# Villages in chapter order (0 = not a chapter). Plot radius in metres.
VILLAGES = [
    ("Hearthvale",195,230,1,98),("Ironhold",160,430,2,60),("Homestead",150,676,0,74),("Saltmere",150,925,3,65),
    ("Thornwood",440,790,4,65),("Dusthaven",470,470,5,60),("Crystalpeak",594,236,6,55),("Ashfield",760,470,7,65),
    ("Stormgate",672,926,8,140),("Shadowmere",842,762,9,60),("Hellgate",808.52,210.16,10,60),
    ("Highmeadow",164,135,0,45),     # the Reach's hamlet: shepherds, beekeeper, the school's farm
]
# Places that are not villages: (name, kind, x, y, flat radius m, facing degrees: 0 = arch spans east-west)
LANDMARKS = [
    ("The Scholar's Way", "arch", 199, 182, 14, 0),                   # the seminary gate north of Hearthvale
    ("Mario's Tower School", "tower", 199, 34, 30, 0),               # the seminary on the summit
    ("Ruined Chapel", "ruin", 243, 146, 12, 0),
    ("Hermit's Cell", "cell", 161, 68, 8, 0),
    ("Forest of Disillusionment", "arch", 150, 528, 12, 0),          # north hollow, from the Ironhold road
    ("Forest of Disillusionment ", "arch", 150, 840, 12, 0),         # south hollow, from the Saltmere road
    ("Old Man Mario's Hut", "hut", 216, 692, 10, 0),                 # on the forest's east loop, outside the Homestead's ring
    ("Crystal Lookout", "lookout", 620, 94, 7, 0),                   # the summit dais at the top of the Crystal Stair
    ("Mistral Isle", "isle", 156, 1284, 10, 0),
    ("Mount Tabor", "isle", 444, 1304, 12, 0),
    ("Sunfall Atoll", "isle", 720, 1256, 8, 0),
    # the surf breaks (Zak, Dec 2026: "a few surf spots around the land you can get to"); Saltmere Point's surfer is Zeb on the pier.
    # A surfer on each beach sends you out (the SurfBreaks scene); facing 180 = looking south, out to sea.
    ("Thornwood Rivermouth", "surf", 396, 1013, 6, 180),
    ("Sunfall Reef", "surf", 720, 1314, 5, 180),
    ("Mistral Bluffs", "surf", 160, 1300, 6, 180),
]
# The three southern isles (Mistral's downs, Mount Tabor's peak, Sunfall's low atoll), shaped by these regions
ISLANDS = [
    dict(name="Mistral Isle", region="mistral", kind="downs", peak=45),
    dict(name="Mount Tabor", region="tabor", kind="tiered", peak=95, x=444, y=1304, radius_m=(225, 160), tier_m=16, tiers=0.65, riser=0.5),   # natural shelves and short cliffs; the trail climbs them
    dict(name="Sunfall Atoll", region="sunfall", kind="atoll", x=720, y=1285, lagoon=(26, 18)),
]
ROADS = [  # chapter path, then the Homestead link
    [(195,230),(245,300),(292,360),(250,412),(160,430)],
    [(215,422),(255,470),(290,540),(282,640),(254,760),(206,870),(150,925)],   # leaves the Hearthvale road outside Ironhold's East Gate
    [(150,925),(255,965),(350,935),(410,860),(440,790)],
    [(440,790),(452,700),(430,610),(470,470)],
    [(470,470),(518,385),(560,300),(594,236)],
    [(594,236),(640,262),(668,310),(705,398),(760,470)],
    [(760,470),(692,560),(672,700),(664,810),(671,860)],          # to Stormgate's North Gate
    [(718,888),(752,870),(812,812),(842,762)],                     # from its East Gate to Shadowmere
    [(842,762),(900,600),(912,462),(892,300)],   # then the Ash Road (a trail) up the volcano to Hellgate's outer gate
]
# Paths: narrower trails (the Scholar's Way switchbacks, the forest tracks)
# Trails are paths whose ground is smoothed along their length so they are always walkable
TRAIL_MAX_GRADE = 10   # degrees (~18%): steeper than this, the ground is cut or filled
TRAIL_STEPS = [True, False, True]
TRAIL_END = {2: 180.0}   # the Ash Road arrives level with Hellgate's Outer Quarter (plan.TERRACED)   # stone steps on the hairpin turns (Scholar's Way, the Ash Road)
TRAILS = [
    [(199,212),(199,182),(186,158),(204,134),(226,122),(162,110),(226,98),(162,86),(214,74),(176,62),(220,52),(182,44),(199,40)],   # the Scholar's Way: easy through the foothills, long switchbacks up the steep upper mount
    [(444,1244),(498,1262),(518,1302),(486,1342),(420,1346),(384,1310),(406,1272),(462,1270),(488,1300),(464,1326),(426,1318),(430,1296),(444,1304)],  # up Mount Tabor
    [(892,300),(757.9,293.1),(790.2,306.0),(823.9,309.6),(856.4,304.2),(830.2,303.7),(805.3,297.7),(782.8,286.6),(763.8,271.2),(790.4,283.4),(818.3,287.8),(845.5,284.6),(820.4,281.3),(797.8,271.9),(779.0,257.5),(774.7,244.0)],   # the Ash Road: switchbacks up the volcano's south flank to Hellgate's outer gate
]
PATHS = TRAILS + [
    [(176,150),(164,135)],                                   # to Highmeadow
    [(255,470),(204,502),(150,528)],                         # the Ironhold road to the forest's north arch (its trails: villages/homestead.py)
    [(206,870),(150,840)],                                   # the Saltmere road to its south arch
]

# Ground paint, in Unity layer order. Colours are the art bible's starting palette.
LAYERS = [
    ("Meadow",      (0.47,0.60,0.28)), ("Fell grass",  (0.40,0.55,0.27)), ("Iron rock",   (0.63,0.33,0.22)),
    ("Desert sand", (0.86,0.74,0.50)), ("Dry scrub",   (0.70,0.62,0.40)), ("Forest floor",(0.24,0.36,0.18)),
    ("Rock",        (0.52,0.48,0.45)), ("Snow",        (0.95,0.96,0.98)), ("Ash",         (0.66,0.64,0.62)),
    ("Marsh",       (0.38,0.42,0.30)), ("Road dirt",   (0.62,0.47,0.32)), ("Sand and salt",(0.90,0.86,0.74)),
]

# ---------- planting ----------
# Tree kinds, in the order Unity builds them (sizes are rough metres; the builder makes the shapes)
TREE_KINDS = ["Oak", "Thornwood giant", "Pine", "Orchard", "Willow", "Dead tree", "Shrub"]
TREE_CELL = 5.0            # metres between candidate spots; lower = denser everywhere
# Orchard blocks in map units: (x0, y0, x1, y1) laid out in rows near the farming villages
ORCHARDS = [(150, 245, 176, 268)]   # Hearthvale (the Homestead's orchard comes with its own layout, later)
OASIS = ("Dusthaven", 30, 60)   # trees in a ring this many map units from the village: an oasis


# ---------- the Crystal Stair: Crystalpeak's mountain trail to the summit lookout ----------
# Each point names the kind of trail that LEAVES it, up to the next point:
#   path   - a dug-in trail, switchbacking
#   ledge  - a narrow, sketchy shelf on the cliff, with timber walkways where it is thinnest
#   stairs - stone steps cut straight up a steep gully
#   tunnel - a walkway cut through the rock (the mountain is built up over it)
PEAK_TRAIL = dict(name="The Crystal Stair", max_grade=dict(path=14, ledge=12, stairs=33, tunnel=10), pts=[
    (582,232,"path"), (558,226,"path"), (578,220,"path"), (552,212,"stairs"), (566,204,"path"),
    (588,207,"ledge"),                      # the lift head: ride up from town, or walk
    (618,196,"tunnel"), (640,178,"path"),
    (606,166,"path"), (638,156,"stairs"), (614,148,"stairs"), (590,140,"stairs"),   # the long gully stair
    (602,130,"ledge"), (640,124,"tunnel"), (655,112,"path"), (662,107,"stairs"),   # out of the tunnel into the open, then the hairpin
     (640,98,"path"), (620,94,"end"),
])
# The basket lift: from the town's north edge straight up the cliff to the ledge where the trail turns
LIFT = dict(name="Crystalpeak Lift", head=(588,207), head_height=196, toward=(588,216), jib_m=7.5)   # the basket hangs well clear of the cliff foot
