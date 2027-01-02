"""The story, as data for Unity.

Reads the browser game's built data (3dlumi/src/data/built/head.js, read only) and writes
Assets/Luminar/Resources/Story/story.json, which Unity loads at play (Resources.Load "Story/story"):

  stages     the browser's story stages: c0..c10 (chapels cleansed), won, hunt, pret, taken (engine/dialogue.js)
  chapels    the ten town chapels: general, guardian, doctrine, the false doctrine and its verses, the trial
             question, the Lumin's fall, the books, the reward (CHAPELS)
  sideQuests every town's side quests: giver, ask / wait / found / done lines, journal, verse (SIDEQUEST_DATA)
  quests     the main story as Unity runs it, written here (chapter 1 first): steps of talk / go / chapel

Usage:  python3 export_story.py [path/to/3dlumi]      (default: ../../../zkleppe-alt/3dlumi, then ~/3dlumi)
Run it again whenever the browser data or the quests below change, then commit story.json.
"""
import json, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "Luminar", "Resources", "Story", "story.json")

def find_repo():
    cands = sys.argv[1:] + [os.path.join(HERE, "..", "..", "..", "zkleppe-alt", "3dlumi"), os.path.expanduser("~/3dlumi"), os.path.join(HERE, "..", "..", "..", "3dlumi")]
    for c in cands:
        if os.path.exists(os.path.join(c, "src", "data", "built", "head.js")): return c
    sys.exit("Can't find the browser repo (3dlumi). Pass its path: python3 export_story.py /path/to/3dlumi")

def const(src, name):
    i = src.index(f"const {name}=") + len(f"const {name}=")
    val, _ = json.JSONDecoder().raw_decode(src[i:])
    return val

repo = find_repo()
src = open(os.path.join(repo, "src", "data", "built", "head.js"), encoding="utf-8", errors="ignore").read()
dialogue = const(src, "DIALOGUE_DATA")
chapels_raw = const(src, "CHAPELS")
side_raw = const(src, "SIDEQUEST_DATA")
towns = ["Hearthvale", "Ironhold", "Saltmere", "Thornwood", "Dusthaven", "Crystalpeak", "Ashfield", "Stormgate", "Shadowmere", "Hellgate"]

def strip_tags(s): 
    import re
    return re.sub(r"<[^>]+>", "", s)

chapels = []
for k in sorted(chapels_raw, key=int):
    c = chapels_raw[k]; td = c["td"]; fd = c.get("falseDoctrine") or {}; tr = c.get("trial") or {}
    chapels.append(dict(
        index=int(k), town=td["name"], general=td["general"], guardian=td["boss"], guardianHp=td.get("bossHp", 0), level=td.get("lvl", 1),
        doctrine=td.get("head", ""), division=td.get("div", ""),
        falseClaim=fd.get("claim", ""), verses=[dict(reference=v["ref"], text=v["text"], right=bool(v.get("right"))) for v in fd.get("verses", [])],
        trialQuestion=tr.get("q", ""), trialAnswers=tr.get("o", []), trialRight=tr.get("a", 0), trialExplain=tr.get("ex", ""),
        fall=c.get("fall", ""), reward=c.get("reward") or "",
        books=[dict(title=b["title"], lines=[strip_tags(x) for x in b["lines"]]) for b in c.get("books", [])]))

side = []
for town_key, qs in (side_raw.get("quests") or {}).items():
    for q in qs:
        side.append(dict(town=towns[int(town_key)] if town_key.isdigit() and int(town_key) < len(towns) else town_key,
                         id=q["id"], kind=q.get("kind", ""), level=q.get("level", 0),
                         giver=(q.get("giver") or {}).get("name", ""), ask=q.get("ask", []), wait=q.get("wait", []),
                         found=q.get("found", []), done=q.get("done", []), journal=q.get("journal", ""), verse=q.get("verse", "")))

# ---------- the main story, as Unity runs it ----------
# step kinds:  talk (to who, by their name),  go (reach a place, by its name),  chapel (cleanse chapel N)
# skipIf: a flag that makes the step pass at once (the chapel freed before you were sent to it)
# A step's lines are what that person says while the step is on. Rewards: xp, gold. "next" starts another quest.
QUESTS = [
    dict(id="c0", chapter=0, title="Awake at Last",
         start="You wake at your grandfather Tobias’s house in Hearthvale.",
         steps=[dict(kind="meet", who="Tobias the miller", skipIf="lyre", text="Speak with your grandfather Tobias. He has something of your father’s to give you.")],   # done when he gives the lyre (his own talk, in the village's layout)
         journal="I woke in my grandfather Tobias’s house by the mill, where he has raised me in the sword and the Word since I was three years old. He gave me my father’s lyre. The road is before me.",
         xp=10, gold=0, next="c0t"),
    dict(id="c0t", chapter=0, title="Round the Village",
         start="Your grandfather has sent you round to say your goodbyes. Everyone in Hearthvale has a word for you before the road.",
         steps=[
             dict(kind="talk", who="Asher the mill-boy", skipIf="chapel:0", text="Say goodbye to Asher at the Mill, just down the lane from your grandfather’s house.", lines=[
                 "You’re really going? Tobias said. He’s been pretending to check the millstones all morning so nobody sees his face.",
                 "This is the best place in the vale, you know. The river turns the wheel, the wheel turns the stone, and everybody’s bread starts here.",
                 "If your purse is ever empty, ask about. There’s always sweeping or splitting or weeding to be done, and folk pay fair.",
                 "Go and see Bess at the Hearth & Home, over the bridge. She’ll cry if you leave without eating."]),
             dict(kind="talk", who="Bess the innkeeper", skipIf="chapel:0", text="Cross the bridge to the Hearth & Home Inn, and say goodbye to Bess at the bar.", lines=[
                 "There you are! I held you on this bar when you were three years old and wouldn’t say a word to anyone.",
                 "Now listen. There’s an inn in every town on the road. A bed mends you, a hot supper goes with you, and there’s always someone at a table who wants a game.",
                 "And keep your ears open. Travelers talk, and an inn hears everything first.",
                 "Now, before you go: look at the notice board on the square as you go by. It’s how the village asks for help."]),
             dict(kind="talk", who="The notice board", skipIf="chapel:0", text="Read the notice board on the square.", lines=[
                 "THE SQUARE. Market every Monday, morning till evening: honey cakes, cheese, cloth, fish, and the pedlar’s cart. Fair games by the stage.",
                 "HELP WANTED. Many in the vale have an errand they can’t manage alone. Ask at any door. — The Elders",
                 "FOR WOODWORK see Joel the carpenter, on the lane below the square, or his uncle Barnabas on the porch, who will tell you how he taught him.",
                 "And lower down, in an older hand: NO BELL UNTIL THE CHAPEL IS OPENED. — The Elders. The ink has nearly faded away. It has hung here fifteen years."]),
             dict(kind="help", who="Help wanted", skipIf="clue:0", text="Lend someone in the village a hand. There are six small jobs on the board, and each family remembers something about the old crypts."),
             dict(kind="talk", who="Uncle Barnabas", skipIf="chapel:0", text="Find Uncle Barnabas on the porch of the Carpenter’s House, on the lane below the square.", lines=[
                 "Off at last! I made your first wooden sword on this porch. You broke it on Gideon’s fence the same afternoon.",
                 "Joel’s inside at the bench. If it’s wood, he makes it. Gideon saws it for him, over at the Sawmill by the stream.",
                 "For steel you’ll want the smiths at Ironhold. Carry them what you find on the road and they’ll make something of it.",
                 "You saw the notice about the bell? Talk to Grandmother Lois, on the Weaver’s porch. She sleeps lightly, and she’s heard things."]),
             dict(kind="talk", who="Grandmother Lois", skipIf="chapel:0", text="Ask Grandmother Lois, on the porch of the Weaver’s House, what she has heard in the night.", lines=[
                 "Come here and let me look at you. You have your father’s way of standing. I’d know it anywhere.",
                 "Naomi’s at the loom inside. Every cloak in the vale comes off it, and the blue ones are mine.",
                 "You want to know about the bell. It stopped fifteen years ago, the same spring Tobias carried you home. You were three. You’ll never have heard it ring. And of a night there’s a voice under the ground, asking something. Lately it’s been louder.",
                 "I don’t like to say it out loud. Old Jethro will. He’s on the bench at Martha’s Bakehouse, and in the old days he was first through that chapel door every Lord’s day. Ask him."])],
         journal="I went round Hearthvale to say my goodbyes: Asher at the mill, Bess at the inn, Barnabas and his porch, Grandmother Lois. They all said the same thing when I asked. The chapel bell has been silent for fifteen years, since the spring I came here, and something is speaking under the ground at night. Lately it’s been louder.",
         xp=20, gold=30, next="c1"),
    dict(id="c1", chapter=1, title="Yea, Hath God Said?",
         start="The chapel bell of Hearthvale has been silent for fifteen years.",
         steps=[
             dict(kind="talk", who="Old Jethro", skipIf="chapel:0", text="Ask Old Jethro on the bakehouse bench why the bell is silent.", lines=[
                 "You’re asking about the bell. Nobody your age has ever heard it. It’s not rung in fifteen years.",
                 "Lumin Aiden kept the chapel — kept it nine years. Then the shadow came up out of the floor, and the doors barred themselves from inside, and that was the last any of us saw of him.",
                 "Folk who put their ear to the door say there’s a voice under the floor, asking one thing over and over: “Yea, hath God said?”",
                 "You’re a knight. Will you go and see? Up Chapel Lane from the square — you can’t miss the tower.",
                 "And if the doors won’t give — ask about. Amos the shepherd swears he’s heard things up on the sheep hill, of a night."]),
             dict(kind="go", who="Hearthvale Chapel", skipIf="chapel:0", text="Go up Chapel Lane from the square to the chapel."),
             dict(kind="talk", who="Amos the Shepherd", skipIf="chapel:0", text="The chapel is barred from inside. Ask Amos the shepherd, out with his flock on the sheep hill past the chapel, what he has heard.", lines=[
                 "The chapel? Barred, aye. And I’ll tell you where the sound comes from, knight, because it isn’t the chapel.",
                 "The flock won’t graze up by the old tomb after dusk. They stand in a ring facing the stone door, every one of them, and bleat — like there’s a lamb inside crying back.",
                 "I’ve kept sheep on this hill fifty years. That door has never once been open. Last week I found it ajar.",
                 "My father said when a shepherd died they carried him up here to that tomb, and the brothers took him down a stair, and laid him under the chapel. One house above the ground, and one below.",
                 "If you mean to go in, the track goes on up through the pasture to the tomb. Mind the ewes — and God go with you."]),
             dict(kind="go", who="The Shepherds' Tomb", skipIf="chapel:0", text="Climb through the pasture to the old shepherds’ tomb on the hillside. Its door stands ajar, and a stair goes down."),
             dict(kind="chapel", chapel=0, text="Find the way up through the catacombs into the nave, and free Lumin Aiden from the Shadow Imp."),
             dict(kind="ring", who="the bell rope", skipIf="bell:0", text="Ring the chapel bell. The rope hangs in the porch, just inside the doors. Nobody in Hearthvale has heard it in fifteen years."),
             dict(kind="talk", who="Old Jethro", text="Tell Old Jethro the chapel is free.", lines=[
                 "I heard it! The bell, this morning — the whole vale stopped in the street to listen.",
                 "The Lumin’s himself again? Thank God. Thank God, and thank you.",
                 "“The grass withereth, the flower fadeth: but the word of our God shall stand for ever.” That’s what my mother used to say when the bell rang.",
                 "There are nine other chapels in Luminar, knight, and I hear the same silence on the road from Ironhold."]),
         ],
         journal="Hearthvale’s chapel bell rings again. The Shadow Imp held Lumin Aiden with the oldest question there is — “yea, hath God said?” — and the answer was the Word itself, written down and kept.",
         xp=60, gold=25, next="c2"),
    dict(id="c2", chapter=2, title="The Silence on the Road",
         start="Old Jethro hears the same silence from Ironhold.",
         steps=[
             dict(kind="go", who="Ironhold", skipIf="chapel:1", text="Take the road south to Ironhold, the forge-town under the Iron Hills."),
             dict(kind="go", who="Ironhold Chapel", skipIf="chapel:1", text="Find Ironhold’s chapel, on the west side of the town past the square."),
             dict(kind="talk", who="Old Dov the Collier", skipIf="chapel:1", text="The chapel is barred from within, and hot to the touch. Ask about the town — Old Dov the collier, by the old mine under the cliff, knows more than he says.", lines=[
                 "The chapel? Barred, and warm as a banked forge. I know. I’ve stood at those doors.",
                 "The Deepcut was the first seam Ironhold ever worked. My grandfather’s crew broke through into the old smiths’ galleries — the dead, shelf on shelf, running in under the chapel.",
                 "Since the dark came there’s been knocking down there of a night. Three knocks, then quiet. Like somebody keeping count.",
                 "The grate’s bent outward. If there’s a way into that chapel, knight, it’s down the Deepcut. Follow the old line from the rails — and God go with you."]),
             dict(kind="go", who="The Deepcut", skipIf="chapel:1", text="Follow the old rail line to the Deepcut, the sealed mine at the foot of the cliff."),
             dict(kind="chapel", chapel=1, text="Go down through the Deepcut and its galleries into the chapel, and free Lumin Miriam."),
         ],
         journal="Ironhold’s chapel is barred. Long ago the town’s colliers, digging the Deepcut, broke through into the galleries where the smiths are buried, and the Elders sealed the mine. Since the dark came there has been knocking in it at night — three knocks, then quiet.",
         xp=80, gold=30, next="c3"),
    dict(id="c3", chapter=3, title="The Bell Under the Gull Head",
         start="Saltmere’s chapel weeps salt water, and a bell rings where no bell is.",
         steps=[
             dict(kind="go", who="Saltmere", skipIf="chapel:2", text="Take the coast road to Saltmere, the harbour town between the sea and the lagoon."),
             dict(kind="go", who="Saltmere Chapel", skipIf="chapel:2", text="Find Saltmere’s chapel, on its bluff over the lagoon."),
             dict(kind="talk", who="Fisherman Abner", skipIf="chapel:2", text="The chapel is barred and weeps salt water. Ask on the quay — Fisherman Abner rowed the dead in, in his day.", lines=[
                 "Barred, and weeping brine. Aye, I’ve seen it.",
                 "When a Saltmere man died we rowed him out to the Gull Head at slack water, in under the arch to the landing, and the brothers carried him down the sea-stair. Under the town. Under the chapel.",
                 "There’s a bell in there now, at the turn of the tide. There is no bell in there, knight.",
                 "There’s no path round the Head. Ask Bart the harbourmaster for your boat — slack water’s at noon."]),
             dict(kind="talk", who="Harbourmaster Bart", skipIf="chapel:2", text="Ask Harbourmaster Bart on the quay for your boat."),
             dict(kind="chapel", chapel=2, text="Row in under the Gull Head, climb the sea-stair, and free Lumin Caleb."),
         ],
         journal="Saltmere’s chapel is barred. The fisherfolk used to row their dead in under the Gull Head, the headland west of the harbour, to a landing where the brothers carried them down the sea-stair into the caves under the town. Since the dark came a small bell rings in there at the turn of the tide.",
         xp=90, gold=35, next="c4"),
    dict(id="c4", chapter=4, title="Singing Under the Stones",
         start="Thornwood’s chapel, up in the Chapel Oak, is barred by roots that move.",
         steps=[
             dict(kind="go", who="Thornwood", skipIf="chapel:3", text="Take the road into the deep wood to Thornwood, the village up in the trees."),
             dict(kind="go", who="The Chapel Oak", skipIf="chapel:3", text="Climb the stair round the Chapel Oak to the chapel on its deck."),
             dict(kind="talk", who="Hunter Esau", skipIf="chapel:3", text="Roots have grown over the chapel door. Ask about the village — Hunter Esau at the fire-ring has seen something out west.", lines=[
                 "I followed a hart out past the brook, right to the Old Stones. It stopped at the edge of the ring and wouldn’t go in.",
                 "The woodsmen carried their dead out there, to the stone well in the middle of the ring, and down the stair into the root-crypts. Under the village. Under the Oak.",
                 "There’s singing in the ground there of a night. Cross the brook bridge and keep west, knight."]),
             dict(kind="go", who="The Old Stones", skipIf="chapel:3", text="Cross the brook and go west into the deep wood to the Old Stones."),
             dict(kind="chapel", chapel=3, text="Go down the well into the root-crypts and free Lumin Deborah."),
         ],
         journal="Thornwood’s chapel, up in the Chapel Oak, is barred. The woodsmen used to carry their dead out to the Old Stones — a ring in the deep wood, older than the village — and down the stair in the stone well at its middle, into the crypts under the village.",
         xp=100, gold=40, next="c5"),
    dict(id="c5", chapter=5, title="The Words Are Wrong",
         start="Dusthaven’s well went dry the night its chapel was barred.",
         steps=[
             dict(kind="go", who="Dusthaven", skipIf="chapel:4", text="Take the road over the scrub to Dusthaven, the caravan town at the edge of the sand."),
             dict(kind="go", who="Dusthaven Chapel", skipIf="chapel:4", text="Climb the souk to the chapel at the top of the ridge."),
             dict(kind="talk", who="Miriam the Water-Carrier", skipIf="chapel:4", text="Sand drifts out from under the chapel door. Ask in the market — Miriam the water-carrier knows the old well.", lines=[
                 "The well went dry the night the chapel was barred. Drop a pebble down it and it comes back up — rolled, all the way, out at your feet.",
                 "The town’s fathers cut cisterns under Dusthaven, and the caravan-folk bury their dead in them. The well goes down into them. So does whatever’s singing.",
                 "There’s a rope ladder pegged to the lip. I wouldn’t. But you’re a knight."]),
             dict(kind="go", who="The Old Town Well", skipIf="chapel:4", text="Go to the dry well in the middle of the market square."),
             dict(kind="chapel", chapel=4, text="Climb down the well into the cisterns and free Lumin Josiah."),
         ],
         journal="Dusthaven’s chapel is barred. The town well in the market square ran dry the night it was barred, and the cisterns the town’s fathers cut — where the caravan-folk bury their dead — are under it. Since then, things answer from the bottom of the well.",
         xp=110, gold=45, next="c6"),
    dict(id="c6", chapter=6, title="Singing Behind the Water",
         start="Frost creeps out from under the Mountain Cathedral’s doors, though the sun is on the steps.",
         steps=[
             dict(kind="go", who="Crystalpeak", skipIf="chapel:5", text="Climb the stair-road to Crystalpeak, the mountain hold on its saddle."),
             dict(kind="go", who="The Mountain Cathedral", skipIf="chapel:5", text="Go up the steps of the cathedral’s platform at the head of the plaza."),
             dict(kind="talk", who="Pilgrim Silas", skipIf="chapel:5", text="The cathedral is barred and frost creeps from under its door. Ask in the town — Pilgrim Silas by the fountain has heard something.", lines=[
                 "When the wind drops you can hear it — singing, behind the falls. Through all that roar, clear as a bell.",
                 "The pilgrims and brothers who died on the mountain were carried in behind the waterfall at the west end of the town. There’s a cave there, down into the crypts.",
                 "Walk in under the falling water, knight. You’ll be soaked. You’ll live."]),
             dict(kind="go", who="Behind the Falls", skipIf="chapel:5", text="Go to the falls at the town’s western end and in behind the falling water."),
             dict(kind="chapel", chapel=5, text="Go down through the ice-crypts and free Lumin Lydia."),
         ],
         journal="Crystalpeak’s cathedral is barred. The pilgrims and brothers who died on the mountain were carried in behind the waterfall at the west end of the town, where a cave goes down into the crypts under the cathedral. Since the dark came there has been singing behind the water, and a cold blue light.",
         xp=120, gold=50, next="c7"),
    dict(id="c7", chapter=7, title="A Horn Under the Ash",
         start="Ashfield’s chapel doors are hot to the touch, and the ash at the threshold is still smoking.",
         steps=[
             dict(kind="go", who="Ashfield", skipIf="chapel:6", text="Take the road east to Ashfield, the town that burned and is rebuilding."),
             dict(kind="go", who="Ashfield Chapel", skipIf="chapel:6", text="Go up into the burnt quarter to the chapel, scorched at its edge."),
             dict(kind="talk", who="Widow Hagar", skipIf="chapel:6", text="The chapel’s doors are hot and barred. Ask Widow Hagar by the chapel what she has heard.", lines=[
                 "At night a horn sounds under the ash in the old quarter. Long and low, three times.",
                 "The cellars ran under half the town, and that’s where Ashfield buries its dead. The way down was the old cooper’s cellar, over the road.",
                 "Its door’s half-sunk in the ash now. Snow won’t lie on it. Go and look, knight — and mind the heat."]),
             dict(kind="go", who="The Cellar Door", skipIf="chapel:6", text="Cross the road to the old cooper’s ruin and find the cellar door in the ash."),
             dict(kind="chapel", chapel=6, text="Go down through the cellars under the burnt quarter, and free Lumin Gideon."),
         ],
         journal="Ashfield’s chapel is barred. The cellars under the town — where Ashfield buries its dead — were reached from the old cooper’s cellar in the burnt quarter, its door now half-sunk in the ash. Since the dark came, a horn sounds under the ash at night, and the snow will not lie there.",
         xp=130, gold=55, next="c8"),
    dict(id="c8", chapter=8, title="The Assembly Behind the Doors",
         start="The cathedral of Stormgate is barred, and its seven bells are silent.",
         steps=[{'kind': 'go', 'who': 'Stormgate', 'skipIf': 'chapel:7', 'text': 'Take the road to Stormgate, the capital on its hill where the Great River meets the sea.'}, {'kind': 'go', 'who': 'Stormgate Cathedral', 'skipIf': 'chapel:7', 'text': 'Climb the city: round the Lower City to the Royal Stair, round the Royal Circle to the Temple Stair, and up onto the Temple Mount to the cathedral.'}, {'kind': 'talk', 'who': 'Sergeant Abner', 'skipIf': 'chapel:7', 'text': 'The cathedral is barred. The monk on its steps says to ask Sergeant Abner at the mausoleum on the Royal Circle.', 'lines': ['The kings of Stormgate lie under the Royal Circle, and their guard with them. The stair goes down inside the mausoleum.', 'At night I hear singing down there, knight, and something under it like thunder. And the King goes down to the cathedral doors and stands there with the air crackling round him.', "If there's a way up into the cathedral that isn't through its doors, it's down there. Mind yourself."]}, {'kind': 'go', 'who': 'The Royal Mausoleum', 'skipIf': 'chapel:7', 'text': "Go to the Royal Mausoleum on the Royal Circle, behind it the King's Balcony over the Grand Courtyard."}, {'kind': 'chapel', 'chapel': 7, 'text': 'Go down through the royal crypt and free Lumin Ruth.'}],
         journal="Stormgate's cathedral on its Temple Mount is barred, and its seven bells have been silent since the dark came. The whole capital prays outside its doors. The kings of Stormgate are buried in a crypt under the Royal Circle, reached by a stair inside the Royal Mausoleum.",
         xp=140, gold=60, next="c9"),
    dict(id="c9", chapter=9, title="The Watch-Bell on the Isle",
         start="Black water seeps from under Shadowmere’s chapel door, though the chapel stands on the dry rise.",
         steps=[
             dict(kind="go", who="Shadowmere", skipIf="chapel:8", text="Take the road to Shadowmere, the marsh town on the black mere."),
             dict(kind="go", who="Shadowmere Chapel", skipIf="chapel:8", text="Find the chapel on the dry rise above the town."),
             dict(kind="talk", who="Watchman Gideon", skipIf="chapel:8", text="The chapel is barred and black water seeps from under its door. Ask Watchman Gideon at the watch tower.", lines=[
                 "On still nights there’s a bell out on the knights’ isle. One stroke, then nothing, then one stroke.",
                 "The old knights were poled out to their tomb on the isle, and their barrow goes down under the mere to the chapel.",
                 "Old Asa the ferryman keeps his punt at the jetty. Nobody’s asked him in fifteen years. Ask him."]),
             dict(kind="talk", who="Old Asa the Ferryman", skipIf="chapel:8", text="Go down the Lamp Walk to the jetty and ask old Asa to pole you across.", lines=[
                 "The isle? Nobody’s asked in fifteen years. My father poled the old knights out there, every one of them, and I poled the last.",
                 "They say the tomb door opens to a bell. Not the little one on its frame; that one only rings by itself. A bell that turns water, my father said.",
                 "Step into the punt when you’re ready. I’ll take you, and I’ll wait."]),
             dict(kind="go", who="The Knights' Tomb", skipIf="chapel:8", text="Step aboard Asa’s punt at the end of the jetty and cross to the knights’ isle."),
             dict(kind="chapel", chapel=8, text="Ring the Tide Bell at the knights’ watch-bell beside the barrow door, go down through the barrow and under the mere, and free Lumin Samuel in the chapel."),
         ],
         journal="Shadowmere’s chapel is barred. The old knights were rowed out to their tomb on the islet past the jetty, and their barrow goes down under the mere to the chapel. Since the dark came, a bell rings out there in the mist, and a light walks on the islet.",
         xp=150, gold=65, next="c10"),
    dict(id="c10", chapter=10, title="The Trumpet at the Gate",
         start="Hellgate’s cathedral on the Citadel is barred, and violet light stands in its windows where the glass was.",
         steps=[
             dict(kind="go", who="Hellgate", skipIf="chapel:9", text="Take the Ash Road up the volcano’s south flank to Hellgate, the fallen fortress city."),
             dict(kind="talk", who="Captain Joab", skipIf="chapel:9", text="Find Captain Joab’s watch by the broken Outer Gate.", lines=[
                 "Abaddon sits up there under the crater. The cathedral is his too; the Lumin’s in it, bound.",
                 "You’ll not get in by the front. The brothers always said the way to the cathedral was down first: through the pilgrims’ ossuary, just inside the Great Gate, and up through the mountain.",
                 "It’s sealed with a stone. Ask Brother Jude at the hospice; he keeps the pilgrims’ dead."]),
             dict(kind="talk", who="Brother Jude", skipIf="chapel:9", text="Ask Brother Jude at the pilgrims’ hospice about the ossuary.", lines=[
                 "Ten thousand pilgrims, knight, every one by name. We sealed the ossuary the year of the fire, with a great stone and an iron ring.",
                 "None of us could shift it since. A shepherd’s crook might: the ring was made for one.",
                 "Go carefully below. The lightning came down there, and the void with it."]),
             dict(kind="go", who="The Pilgrims' Ossuary", skipIf="chapel:9", text="Climb the Great Stair to the Great Gate; the pilgrims’ ossuary is just inside it, in the First Circle."),
             dict(kind="chapel", chapel=9, text="Drag the seal-stone clear with the Shepherd’s Staff, go down through the ossuary and up through the mountain, and free Lumin Michael in the cathedral."),
         ],
         journal="Hellgate’s cathedral on the Citadel is barred. The way to it is down first: through the pilgrims’ ossuary just inside the Great Gate, sealed with a stone and an iron ring, and then up through the mountain.",
         xp=170, gold=75, next="c11"),
    dict(id="c11", chapter=11, title="The Throne of the Old Kings",
         start="Every chapel in Luminar stands free, and the bronze doors under Hellgate’s crater stand open.",
         steps=[
             dict(kind="go", who="The Throne Hall", skipIf="chapel:10", text="Climb Hellgate to the Citadel, where the throne hall’s bronze doors are cut into the mountain under the crater."),
             dict(kind="chapel", chapel=10, text="Go down the Hall of the Ten to the throne room, cast down Abaddon, and free Sir Aldric."),
             dict(kind="go", who="The King's Hall", skipIf="homestead:key", text="Go to King Karl in his hall at Stormgate."),
         ],
         journal="All ten Lumins are raised up, and every chapel in Luminar stands free. Only the throne of the old kings is left, under Hellgate’s crater, where Abaddon sits, and where my father has been his prisoner fifteen years.",
         xp=300, gold=200, next=""),
]

out = dict(source="3dlumi src/data/built/head.js", stages=dialogue.get("stages", []), chapels=chapels, sideQuests=side, quests=QUESTS)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
json.dump(out, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(f"story.json: {len(chapels)} chapels, {len(side)} side quests, {len(QUESTS)} main quests, stages {out['stages']}")
