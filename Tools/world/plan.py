"""Luminar world plan, draft 1 (agreed size: 2x).

Everything is drawn on a 1000 x 1100 map, north up, x to the east, y to the SOUTH (like the plan page).
build_world.py turns it into Unity terrain. Edit this file and rerun to reshape the world.
"""
MAP_W, MAP_H = 1000, 1100
WORLD_SCALE = 2.0                          # agreed: 2x the browser game's distances
METRES_PER_UNIT = 760 * 1.5 / 1000 * WORLD_SCALE   # browser 760 tiles x 1.5 m, spread over 1000 units -> 2.28 m
SEA_LEVEL = 20.0                           # metres; terrain spans 0..MAX_HEIGHT
MAX_HEIGHT = 700.0

COAST = [(70,95),(150,60),(260,72),(360,50),(470,66),(560,45),(680,60),(780,40),(880,70),(950,130),(968,230),(932,300),
         (952,400),(925,500),(960,580),(985,660),(952,742),(932,820),(902,880),(882,960),(800,1010),(704,1002),(662,1032),
         (620,1002),(540,1022),(450,1042),(360,1012),(262,1040),(180,1002),(110,962),(80,900),(50,820),(70,730),(40,650),
         (76,560),(45,470),(70,380),(40,290),(60,200)]

# Ranges: (name, centre line, peak metres above the land, half-width metres, ridged?)
RIDGES = [
    ("Hearth Fells",   [(112,132),(200,118),(292,124)],             90, 230, False),
    ("Ironback Hills", [(132,322),(200,362),(234,410),(252,508)],   130, 240, True),
    ("Crystal Massif", [(524,124),(640,102),(760,92),(822,142)],    430, 420, True),
    ("The Divide",     [(602,282),(616,402),(582,562),(562,628)],   170, 230, True),
    ("Dust Rim N",     [(318,214),(420,200),(505,198)],              70, 170, False),
    ("Dust Rim SW",    [(318,520),(352,566),(408,588)],              55, 140, False),   # gap at x 410-480: the Thorn Gap
    ("Dust Rim SE",    [(486,588),(536,566),(560,520)],              60, 140, False),
    ("Stormgate Heights",[(700,902),(780,912),(852,912)],            75, 140, False),
]
VOLCANO = dict(x=875, y=168, height=390, radius_m=260, crater_m=42)

# Regions (soft-edged) that shape the ground and its paint
REGIONS = {
    "fells":   [(90,112),(300,92),(332,160),(252,212),(122,200)],
    "iron":    [(92,300),(252,288),(302,360),(292,520),(200,562),(110,502),(80,402)],
    "scrub":   [(300,232),(520,212),(585,300),(585,480),(520,568),(392,590),(300,520),(282,380)],
    "basin":   [(330,260),(500,242),(552,305),(552,462),(498,532),(402,552),(330,494),(312,380)],
    "thorn":   [(300,642),(520,640),(600,702),(580,862),(480,942),(330,932),(262,822),(272,702)],
    "conifer": [(470,182),(560,250),(630,296),(730,300),(810,250),(836,300),(762,344),(640,344),(540,304),(466,240)],
    "ash":     [(660,382),(802,302),(902,322),(912,462),(822,562),(702,582),(660,482)],
    "marsh":   [(760,602),(902,582),(962,662),(942,762),(842,792),(760,722)],
    "saltmarsh":[(86,852),(250,846),(286,940),(204,1002),(100,962)],
    "hellgate":[(812,82),(948,132),(962,262),(882,302),(802,232),(798,142)],
}
SALT_PAN = dict(x=420, y=420, rx=58, ry=30)

# Lakes: level None = settle on the ground where it lies
LAKES = [
    dict(name="Crystal Lake", x=650, y=226, rx=46, ry=22, level=None),
    dict(name="Shadow Mere",  x=862, y=692, rx=52, ry=30, level=21.2),
    dict(name="Saltmere Lagoon", x=212, y=936, rx=62, ry=28, level=SEA_LEVEL),
]
# Rivers flow from the first point to the last; widths in metres
RIVERS = [
    dict(name="Hearth River",  width=13, pts=[(150,110),(172,162),(192,222),(250,282),(306,342),(300,452),(286,532),(266,622),(232,722),(202,822),(190,900),(205,930)]),
    dict(name="Iron Beck",     width=8,  pts=[(150,432),(212,452),(298,462)]),
    dict(name="Great River",   width=20, pts=[(650,248),(660,340),(690,420),(680,520),(670,600),(660,700),(650,800),(645,900),(640,1015)], from_lake="Crystal Lake"),
    dict(name="Shadow Branch", width=11, pts=[(670,622),(742,652),(812,682),(840,690)]),
    dict(name="Mere Outflow",  width=11, pts=[(912,700),(990,700)]),
    dict(name="Thorn River",   width=13, pts=[(562,640),(522,702),(452,762),(412,842),(384,932),(372,1020)]),
]
DRY_WASHES = [[(360,282),(392,352),(414,404)], [(522,332),(462,400),(444,414)]]

# Villages in chapter order (0 = not a chapter). Plot radius in metres.
VILLAGES = [
    ("Hearthvale",195,230,1,70),("Ironhold",160,430,2,60),("Homestead",265,640,0,70),("Saltmere",150,925,3,65),
    ("Thornwood",440,790,4,65),("Dusthaven",470,470,5,60),("Crystalpeak",594,236,6,55),("Ashfield",760,470,7,65),
    ("Stormgate",650,955,8,95),("Shadowmere",842,762,9,60),("Hellgate",875,170,10,50),
]
ROADS = [  # chapter path, then the Homestead link
    [(195,230),(245,300),(292,360),(250,412),(160,430)],
    [(160,430),(255,470),(290,540),(265,640),(232,760),(190,870),(150,925)],
    [(150,925),(255,965),(350,935),(410,860),(440,790)],
    [(440,790),(452,700),(430,610),(470,470)],
    [(470,470),(518,385),(560,300),(594,236)],
    [(594,236),(640,262),(668,310),(705,398),(760,470)],
    [(760,470),(692,560),(672,700),(656,850),(650,955)],
    [(650,955),(748,882),(812,812),(842,762)],
    [(842,762),(900,600),(912,462),(892,300),(875,170)],
    [(195,230),(262,300),(300,380),(296,500),(265,640)],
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
ORCHARDS = [(150, 245, 176, 268), (288, 598, 322, 630), (232, 664, 262, 690)]
OASIS = ("Dusthaven", 30, 60)   # trees in a ring this many map units from the village: an oasis
