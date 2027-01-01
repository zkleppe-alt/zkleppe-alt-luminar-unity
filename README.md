# Luminar — Unity port

A separate Unity 6 (URP) project for moving Luminar off the browser engine.
**The browser game (`zkleppe-alt/3dlumi`) is never touched by this project** — players' games and saves stay exactly as they are.

Starts from the guide *"Luminar: Your First Fight in Unity"*: rebuild one chapel fight first, then move the rest.

## Set up (once, on your PC)

1. **Unity Hub → New project → Universal 3D (URP)**, Unity 6. Name it `LuminarUnity`. Let it open, then close Unity.
2. Copy this folder's `Assets/Luminar`, `Tools`, `.gitignore` and `README.md` into that new project folder.
3. Reopen the project. In **Window → Package Manager**, make sure **Input System** is installed (the URP template usually has it). If Unity asks to switch the input backend and restart, say yes. *(Edit → Project Settings → Player → Active Input Handling should be "Input System Package (New)" or "Both".)*
4. Optional, for the knight model later: Package Manager → **+ → Install package by name** → `com.unity.cloud.gltfast`. That lets Unity import `Assets/Luminar/Art/Knight/Knight.glb`.

## Build a scene (no hand wiring)

The **Luminar** menu at the top of the editor does the guide's steps 3–6 for you:

- **Luminar → 1. Build Gray-Box Slice (one claw)** — the guide's room: floor, a wall, a pillar, Knight, one Claw (35 HP), camera wired, `ChapelWall` layer created.
- **Luminar → 2. Build Chapel Floor…** — pick any of the 40 real floors (10 chapels × maze / library / doctrine / sanctum) exported from 3dlumi's `CHAPELS` data. Walls, columns, chests, lecterns and the plaza are placed at 1 tile = 1 unit; every demon spawns as a claw with its real HP and level. Hearthvale's first maze is `0: Hearthvale / floor 0 - maze`.

- **Luminar → 3. Build Hearthvale Sanctum (Shadow Imp + trial)** — *Part 2.* The real Hearthvale sanctum with a short entry hall and a gate. Open the gate (E / Y), fight the Shadow Imp (276 HP, three phases; phases 2–3 can't be blocked, so roll), then talk to General Aiden at the altar for the Scripture trial and blessing. Comes with the Canvas HUD (HP bars, boss bar, prompts, dialogue). The knight starts with the stats he'd really have on arriving there: level 3, 124 HP, 24 attack, 3 defense and 2 potions.
- **Luminar → 4. Build Village Day-Night Test** — *Part 2.* Houses, a barracks, an adult, a child, and day and night guards on the original 72-minute clock. The clock starts paused at midday and is selected for you: in Play Mode, drag **Day Fraction** to 0.75 / 0.81 / 0.87 / 0.32 and watch people head home and the lantern guard come out. Talk to anyone with E / Y.

Menus 3 and 4 need TextMeshPro's essential resources. If Unity says they're missing, use **Window → TextMeshPro → Import TMP Essential Resources** and run the menu again.

- **Luminar → 5. Build Hearthvale Look Test (art bible scale)** — the "one scene before we set the rules" from *The look of Hearthvale*: two two-storey houses you can walk into (6 m ridge, 60 cm eaves, 1.25 × 2.4 m doors), a 4 m lane, boulders, trees, a river bend with a 2 m footbridge, the hilltop castle, windmill and waterfall as silhouettes, warm afternoon light and fog. Behind-the-shoulder camera and the mockup's HUD layout (quest top left, crest and health bottom left, controller hints bottom right). A villager by the west house door to talk to.

- **Luminar → 10. Build the Deepcut** — Ironhold's old mine and the smiths' catacombs under the chapel (chapter 2). See *The Deepcut* below.
- **Luminar → 11. Build Ironhold Sanctum** — the nave at the top of the Deepcut: the Iron Wraith, General Miriam in its chains, her trial and blessing.

- **Luminar → 6. Build World Terrain (2x plan)** — the whole realm from the world plan: real mountains (Crystal Massif to about 450 m), the walled Dust Basin, the Hellgate volcano, rivers that run downhill in their own valleys, lakes, the sea, painted biomes and a levelled plot with a banner for each of the eleven villages. About 2.3 × 2.5 km. The knight starts at Hearthvale; press **T** to jump to the next village plot (Shift+T goes back). Press **F** to fly: WASD and mouse to steer, Space/Ctrl up and down, hold Shift for 5× speed, mouse wheel to change speed; **F** again lands the knight on the ground under you. On a controller, View toggles flying, sticks steer, RT/LT go up and down. About 23,500 low-poly trees grow where the land suits them: dense Thornwood with a few 16 m giants (room for treehouses), pines on the mountain slopes up to the tree line, willows along every river and round the Dusthaven oasis, orchard rows by Hearthvale and Homestead, copses in open country, shrubs on the dry hills, dead trees on the ash plain and in the marsh. Also in the world: the **Northern Reach** through the Scholar's Way arch north of Hearthvale (a switchback trail up Scholar's Mount to Mario's Tower School, Highmeadow, the Tarn, the waterfall glade, the ruined chapel, the hermit's cell), the **Forest of Disillusionment** in the west with the Homestead in a hidden meadow (two forest arches, Mario's hut, Sir Aldric's waterfall cave), and the **three southern isles** (Mistral, Mount Tabor, Sunfall Atoll). T visits every village and landmark in turn. Building it takes a little while.

Scenes save to `Assets/Luminar/Scenes/` and are added to Build Settings, so **File → Build Profiles → Windows → Build** makes a test copy (guide day 7).

Press **Play**, click the Game view to capture the mouse, and fight.

| Action | Keyboard / mouse | Xbox controller |
|---|---|---|
| Move / look | WASD / mouse | Left stick / right stick |
| Jump | Space | A |
| Dodge | C or Left Alt | B |
| Light swing | Left click or J | X or RT |
| Guard (tap just before a rake = parry) | Right mouse or K | LB |
| Sprint / crouch toggle | V / Left Ctrl | L3 / R3 |
| Talk / open / next line | E | Y |
| Drink a potion | Q or P | RB |
| Trial answer | 1–4 | D-pad Up / Right / Down / Left |
| Free mouse | Esc | — |

## Scale: 1 unit = 1 metre, 1 browser tile = 1.5 m

The project follows the art bible: the knight is 1.8 m tall. Every number taken from the browser game is still written in tiles in the code and multiplied by `LuminarScale.Tile` (in `Scripts/LuminarScale.cs`), so the browser's timings and proportions are kept. At 1.5 m per tile the knight walks 3.6 m/s and sprints 5.4 m/s, chapel corridors are 1.5 m wide, a roll covers 3.6 m and the sword reaches 3.6 m. Change that one number to try a different scale; then rebuild the scenes.

**Rebuild scenes after pulling.** Scenes store the values they were built with, so run the Luminar menu items again to pick up changes.

## What's in here

```
Assets/Luminar/
  Scripts/   Part 1: LuminarHealth, LuminarOrbit, LuminarKnight, LuminarClaw
             Part 2: LuminarUsePoint, LuminarInteractor, LuminarChapelEncounter, LuminarHud,
                     LuminarVillageClock, LuminarNpcRoutine  (Knight and Health replaced by Part 2's)
             Ours:   LuminarScale (tile -> metres), LuminarFx (hit feedback), LuminarSpin
  Editor/    LuminarSceneBuilder.cs  (the Luminar menu)
  Data/      chapel_floors.json  (exported)   systems.json  (copied as-is from 3dlumi)
  Art/Knight Knight.glb (KayKit, CC0) + LICENSES.md
Tools/export_chapels.py   re-export after chapel changes in 3dlumi (read-only on 3dlumi)
```

Changes from the guide's scripts, both marked `Unity port` in the code: the knight auto-targets the **nearest living claw** (so a full maze floor works), and the HUD says how many are left. Every source-derived number is unchanged.

## Known gaps (gray box on purpose)

- **Not yet run in the Unity Editor.** The C# compiles at Unity's C# 9 level against API stubs, but the first real test is yours. If the Console shows errors, paste them to Claude.
- On the menu-2 chapel floors, bosses are still **claw stand-ins**. Only Hearthvale's Shadow Imp has a real fight (menu 3), and it leaves out multi-hit combos, flight, clones and the shockwave.
- No animation, lock-on, combos, heavy/ranged attacks, gear, saves or puzzles yet. The blessing records +2 skill points and the staff reward ID in memory only.
- Narrow maze corridors (1 tile) will push the camera in a lot; that matches the browser's 3-tile chapel camera, but it's the first thing to feel out.

## The world plan → terrain

`Tools/world/plan.py` holds the realm: coastline, ranges, rivers, lakes, regions, villages and roads, on the same 1000 × 1100 map as the plan page. `Tools/world/build_world.py` turns it into `Assets/Luminar/World/` (heights, ground paint, water and plots, plus `preview.png` to look at). Change the plan, then:

```
pip install numpy opencv-python pillow     # once
python3 Tools/world/build_world.py
```

and run menu 6 again. Nothing is sculpted by hand, so the plan stays the single source of truth.

## Moves (parkour) and the parkour yard

Menu **7. Build Parkour Yard** makes a test scene with one station per move and a sign at each (E to read).

- Walk into a ledge up to 1.3 m: climb onto it. Sprint (V) at a rail or low wall: vault it.
- Jump at a ledge up to 2.9 m (or across a gap at one): catch it and hang. Hanging: W / Space pull up, A / D shimmy, S / Ctrl let go.
- Crouch (Ctrl) at an edge: you stop there; keep walking and you lower yourself to hang.
- Ivy and ladders (`LuminarClimbable`): walk into them to climb; over the top by yourself; Space jumps off.
- Crouch (Ctrl) makes you 1.15 m tall for crawl spaces; you only stand where there's room. Ctrl while sprinting: slide.
- Water over 1.25 m deep: you swim (sea, lakes, the middle of rivers). Space or Ctrl dives under: Space up, Ctrl down, about 20 s of breath, E picks things up off the bottom (a Find point with `underwater` ticked only shows while diving). Sprint into deep water for a head-first glide. Swim into a bank to climb out.
- Z sits down anywhere (Z again lies down); E on a bench, chair, pew or bed sits or lies on it. Z, Space or walking gets up.
- E by a horse mounts it (Bramble waits near the Hearthvale start). W A S D, V gallop, Space jumps a fence; Z or Ctrl gets down. Horses stop at deep water.
- Carrying (`LuminarCarryable`): E picks up a pot or crate, E sets it down, strike (J / click) throws. Pots break on a hard
  hit and give up what's inside (gold, a draught, or a hidden object such as a key: `reveal`); thrown things hurt what they hit.
  Crates are heavy: slow to carry, can't be thrown, and hold down a `LuminarPressurePlate` (which opens bars, gates...).
- Puzzle pieces: `LuminarBrazier` (light from a torch; timed ones gutter out), `LuminarBurnable` (cobwebs burn near a lit
  torch), `LuminarSocket` (a niche, pen or axle: E puts the held thing in, E takes it out; on when the right kind is in it),
  `LuminarSheep` (a lamb that wanders and can't be thrown), and `LuminarLock` (a door that slides open when all its switches
  are on: plates, braziers, sockets). Yard stations 11 to 13 show them.
- Focus (R, middle mouse, or the left trigger): fix on the foe most in front of you; the camera keeps it in view, you
  face it, and W A S D close in, back off and circle. Press again to let go; when it falls the next one near is taken up.
- Jumps forgive a little: just after running off an edge, or pressed just before landing.

`Assets/Luminar/Scripts/LuminarMoves.cs` lists the measures, and the catacombs are built to its "build" numbers.

## Bodies and animation

The knight, the villagers and the horse are jointed low-poly bodies built by the scene builders
(`Editor/LuminarSceneBuilder.Rig.cs`, `.Steed.cs`) and moved in code each frame, with no animation clips:

- `LuminarRig` (people): idle, walk and run, crouch, slide, roll, jump and fall, sword swing and shield guard, hang and
  shimmy, climb, pull up, swim and dive, sit, lie down, ride. Villagers walk when they move and otherwise hold their
  `pose` (Stand, Sit, SitGround, Lie, Work).
- `LuminarSteedRig` (horses): four-beat walk, trot, gallop, legs tucked over a jump, grazing when left standing.
- Villagers are dressed from their name and look: tunic or dress, hair, beard, headscarf or bun, straw hat; elders stoop
  and go grey; children are smaller with bigger heads; soldiers wear mail, a kettle helm and carry a spear.

Rebuild a scene (its menu) to get the new bodies.

## The Ossuary of the Shepherds (Hearthvale's catacombs, menu 8)

The chapel is barred, and the villagers send you to Amos the shepherd: the way in is the old shepherds' tomb up on the
sheep hill, above the pasture past the chapel. Its stair goes down into the catacombs, and the catacombs lead up into the
nave (the sanctum, menu 3). Build order: menu 3, menu 8, then menu 6.

- **Ground:** the great hall (four demons; clearing them opens the main doorway under the landing), the west wing
  (any weight on the plate lifts the cell bars, only while it stays: stand on it to see, set the crate on it to keep them up; a small key; a passage too dark to enter: the lantern), the east wing (burn the cobweb with a torch;
  dive in the flooded crypt for the map).
- **Upper (the gallery, up the grand stair):** Shepherds' Rest (skull and crosses in the niches: a small key), the
  Brothers' Lamp (locked: both timed braziers at once: the compass; a cracked wall: the hammer), the Chasm of the Crook
  (locked: stepping stones to gold; the great key on a dais only the staff's vault reaches), the balcony over the
  entrance (a vault from the gallery; a ring for the rope), and the great doors: the brothers' rest, then the nave.
- **Deep:** the winding way (a crawl, a gap), the Warden's chamber (it shuts you in), General Aiden's tomb (kneel: his
  ghost, his question, the Shepherd's Staff).
- Tab shows the map: rooms you've been in, or all of them with the brothers' map; the compass marks unopened chests and
  the great doors. Keys, chests, doors, cleared rooms and secrets are all kept in the save (`cata0:*` flags).
- Hearthvale's three errands are planned in (`LuminarErrands`, from story.json's side quests): Widow Hannah's, by
  her family's graves in the churchyard (Old Ezra's tomb under the west gallery, with his olive-wood lamb), Martha the
  baker's, of the Sawyer's House (her boy Asa hiding in the dark corner of the plate crypt), and Brother Silas's, at the
  chapel steps (the old psalter behind a loose stone on the vault-only dais). Talk to the giver,
  find it, go back. Active errands show on the map (Tab).
- The pieces: `LuminarChest`, `LuminarKeyDoor`, `LuminarRoomClear`, `LuminarArena`, `LuminarToolGate`, `LuminarTomb`,
  `LuminarDungeonMap` (and the puzzle pieces above). The yard's last station hands out the tools for testing.

## The Deepcut (Ironhold's mine and the smiths' catacombs, menu 10)

Chapter 2. Ironhold's chapel is barred; Old Dov the collier sends you to the Deepcut, the first seam the town ever
worked, grated and blessed and avoided. Squeeze past the bent grate (E) and you're in. A long mineshaft runs down from
the grate and branches, some headings deeper than others, and the Long Drift, chasing a bright vein, broke clean through
into the smiths' catacombs under the chapel. The mine is rough rock, timber sets and rails. The catacombs are Ironhold's
own: plain squared ironstone, square pillars with iron straps, flat lintels, graves cut flat in the floor, nothing
ornamental. Build order: menus 10 and 11 (either order), then menu 6 (the world adds both scenes to the build).

- **The mine (0 to −16 m):** the Adit Mouth, the Deepcut Drift down to the Lamp Station (the shift-master's tally; the
  map). West: the Stope (a ladder up the scaffold; a crook vault to the high deck). East: the Ore Chute (carry the crate
  of ore onto the tipple plate: the tool store's bars lift, a small key; a corner too dark to enter: the lantern, later).
  Down to the Pump Station. West again: the Sump (dive for the compass). North, deepest: the Deep Drift, across the
  Old Shaft on a rotten plank bridge, to the Bottom Heading (a collapse, three demons, a small key).
- **The Old Shaft (the crumbling bridge):** each plank holds half a second after you step on it, shakes, and drops into
  the dark; the middle 6 m is already gone. Keep running and vault the gap with the staff. Fall in and you lose 15 HP
  (never the last one) and you're back on the ledge you jumped from; the planks grow back after a few seconds, and never
  under your feet. `LuminarCrumbleBridge`. East, locked: the Long Drift to the Cart Shed and the Great Workings.
- **The Great Workings (the cart ride):** a cavern 40 m across and 18 deep, with tracks on timber trestles. Four ore carts
  wait on the loading platform, each painted with a miner's mark, and each is set to its own line through three sets of
  points. The PICK line drops to the spoil pit and tips you on the heap (a ladder back up). The BELL line is the
  inspection round and brings you home. The HAMMER line climbs to the strongbox ledge (a chest; a ladder down). The LAMP
  line swoops round and climbs to the far landing: the only way on to the Breakthrough. A return cart waits there.
  Hints: chalk notes in the Ore Chute (pick), on the pump-house door (bell) and in the Stope (hammer), the cart-master's
  board and the verse over the shed door (Psalm 119:105), and painted boards at each set of points showing which marks
  go which way. `LuminarMineCart` does the ride (faster downhill, hauled up the rises).
- **The smiths' catacombs (−10 m):** the First Gallery (burial slots, the miners' rails running in, Tubalcain's grave
  beside them), the Hall of the Smiths (two colonnades, four demons: clearing them opens the Smelting Gallery), the
  Forge Hall (cold furnaces, two winches fourteen metres apart, the portcullis over the key vault), the Cart Siding
  (Enoch), the Smelting Gallery and the cracked wall at its end (the hammer), the cage room (Brother Tubal).
- **Deep (−14 m), locked:** the Iron Stair down to the Warden's Deep (the Iron Warden shuts you in), and General Miriam's
  tomb: kneel, her vision, her question (God's aseity), the Smith's Hammer.
- **Then:** break the cracked wall, free Brother Tubal (he goes to the far winch), turn the winches together, take the
  great key from the vault, open the great door and climb the Brothers' Stair to their rest room and the stair to the
  nave. The nave (the Iron Wraith, Miriam in chains) is the next piece; until it's built the stair says so.
- **Errands:** Old Jabal at the Great Forge (Tubalcain's grave by the rails, the little anvil), Zillah the ore-wife by
  her door (Enoch, stuck with the carts in the Cart Siding), and Brother Tubal, who stands by the chapel once he's free
  (the wick-cutter behind the loose stone in his cage room). New: `LuminarWinch` (two winches, one gate, a helper),
  `LuminarFlagShow.invert`, and the village folk's `flag` (someone who's only there once the story says so).
- Kept in the save under `cata1:*`. The Smith's Hammer also opens the cracked wall in Hearthvale's Ossuary.

## The errands (the browser's side quests), all five chapel towns

Each chapel town has three errands, given by someone in the town and finished in its dungeon: a tomb to visit, someone
lost below, and a relic to bring up (`LuminarErrands`, `LuminarErrandSpot`; the giver is the villager with the quest's
giver name).
- Hearthvale: Widow Hannah (Old Ezra's tomb), Martha (her boy Asa), Brother Silas (the psalter across the chasm).
- Ironhold: Old Jabal (Tubalcain's grave), Zillah (Enoch at the cart siding), Brother Tubal (the wick-cutter).
- Saltmere: Old Peter on the Strand (Dorcas's tomb), Rhoda by her house (Jonah, up on the high ground in the flooded
  galleries), Brother Andrew at the chapel door (the founder's seal, on the gallery floor at low water).
- Thornwood: Old Gideon the woodsman by the saw-pit (Elah's tomb in the woodsmen's hall, his axe-head in the roots), Tirzah
  the forager under the Trapper's Ash (her husband Abel, sitting in the dark galleries by the fungus), Brother Ash at the
  foot of the Chapel Oak (the communion cup, in the heart-chamber once the heart has burned).
- Dusthaven: Old Hagar by the Caravan Gate (Keturah's tomb in the catacombs, a rayed sun on it, her water-jar still
  sealed), Jethro the trader at the mouth of the covered bazaar (his daughter Zipporah, on the reservoir floor by the way
  down to the Hall of the Teacher), Brother Elam at the chapel (the plain wooden cross at the back of the vault behind the
  images).

## Dusthaven's nave (menu 17)

Up the stair from the brothers' rest in the cisterns, through the sanctum gate, into the chapel at the top of the souk:
the browser's chapel-4 sanctum as a desert church (ochre plaster over sandstone, a dado of blue tile, cedar beams across
the roof, pointed windows high up with the sun slanting through their lattices, brass lamps on chains), and the twelve
stacks of grain-sacks the town stored there in the dry years, where the browser has them. Run menu 17 once (scene
`DusthavenSanctum`), then menu 6.

- **The Ember Hollow** (660 HP, level 13; `LuminarChapelEncounter` style 4), from bossfight.js, bossmove.js and
  guardians.js: its burning claws (two rakes and a slam you can't block; then three and a breath; then a breath and a
  spin); **the breath**, a cone of fire you can't block: get behind it, or put a stack of grain between you (the grain
  takes the fire for you, and burns away). **It takes wing** and circles high over the hall, out of reach; a burning line
  is drawn across the floor through you and it swoops down it, leaving the floor burning behind it and setting any grain it
  passes alight. One run, then two, then three; after the last its furnace is spent and it comes down at the end of the run,
  steaming and open (strike: it takes half again). From phase 2 **the embers** fall round you (get out from under the
  glow). The fire it leaves burns you while you stand in it. As the grain burns there is less to hide behind.
- Then General Josiah comes down out of his gilt chains: his question (the hypostatic union: truly God and truly man in one
  Person; John 1:14), the blessing (`chapel:4`), and **his cloak** by the altar (+6 defence, +12 health; a Cloak row on the
  Gear page). The west door goes out to the churchyard (`Chapel Arrival 4`).

## Dusthaven's cisterns (menu 16)

**The way in** is the dry town well in Dusthaven's market square: a rope ladder is pegged to its lip, and "Enter the rope
ladder" climbs you down (you come back up beside the well, at `Dry Well Lip`). Run menu 16 once (scene `DusthavenCisterns`),
then menu 6.

**The cisterns** are redrawn for Unity (Zak: "underground well meets catacombs"; `Tools/dungeons/cisterns_plan.py` draws
the plan, `cisterns.py` turns it into boxes in `Assets/Luminar/Editor/Plans/cisterns.json`). The browser's puzzles and story
are kept; the rooms round them are new. Josiah's tomb is still the browser's.
- **The great stepwell** is the hub: the rope ladder comes down the well-shaft into the bottom of a deep square stepwell,
  its terraces stepping up on every side with stairs running along the walls (west, east, north) from one to the next.
  Each level has its own way out.
- From the rim west, **the qanat**: the old water tunnel, low and long, lit by its access shafts, to **the hall of bronze
  stands**. Noon light comes down a shaft into a bronze bowl and is thrown along the floor; turn the two mirrors
  (`LuminarSunMirror`) until it finds the sun-disc and the key alcove opens. A cracked pier (the hammer) hides the strongroom.
- From the second terrace east, through the locked door, **the ab anbar**: the domed reservoir, dry. A ledge runs round
  the inside of the dome, crumbling where it crosses the north side (keep moving; `LuminarCrumbleBridge`), the compass on
  the far side; the floor is six metres down (ladders climb back). South from the floor, down into **the Hall of the
  Teacher**: ten gilded images and the Gilded Warden. Beat him and the tomb-stair opens: **General Josiah's tomb**, his
  question (John 1:14), and **the Sun Mirror** (`tool:mirror`). Set it in the hall's empty bracket and turn the light on
  the images (`LuminarSunBeam`); all ten down and the vault gives the great key.
- From the bottom of the stepwell south, a cut through the terraces into **the catacombs**: burial niches cut in tiers in
  every wall and in two free-standing piers, the dead wrapped in their cloaks, a camel-bell by some; light shafts; its
  demons (clear them and the map alcove opens); the bier-shelf (up a ladder); the caravan-master's perch (a pulley: a
  later chapel's rope); and the dark store behind (`LuminarDarkZone`).
- The great door is off the rim north: the brothers' rest and the stair to the nave (the next piece to build).

## Thornwood's nave (menu 15)

Up the stair from the brothers' rest in the root-crypts, through a gate of roots, into the chapel in the Chapel Oak: the
browser's chapel-3 sanctum in living wood (oak plank walls, trunks still growing for pillars, roots through the
floorboards, brambles where the browser has them, green light through the leaves in the high windows). Run menu 15 once
(scene `ThornwoodSanctum`), then menu 6.

- **The Root Fiend** (570 HP, level 11; `LuminarChapelEncounter` style 3), from bossfight.js and guardians.js: its fists
  (two swipes and a pound you can't block; a thrust of root in phase 2, a second pound in phase 3); **the burrow** (it sinks,
  your blade bites only earth, the earth heaves toward you and it bursts up where you stand: roll clear; twice in phase 3);
  **lines of root** running out from it along the floor (three, then five); **the charge** (break sideways; into a wall it's
  stunned). And **its shoots**: every few seconds something puts one up behind you, as far from you as it can, up to three;
  every one alive knits the Fiend back together. Cut them down (they're `LuminarClaw`s that stay rooted).
- Then General Deborah comes down out of the roots: her question (original sin: the inherited guilt and corrupted nature
  all humans possess because of Adam's first sin; Romans 5:12), the blessing (`chapel:3`), and her helm by the altar (+5
  defence, +10 health; a Head row on the Gear page). The west door goes out onto the Chapel Oak's deck (`Chapel Arrival 3`).

## Thornwood's root-crypts (menu 14)

**The way in** is the Old Stones, in the deep wood west of Thornwood (Zak's Skyrim reference, Morthal's barrow): a drum
of old stone sunk in the forest floor, a carved band round its face, a round court three metres down inside it, open to
the sky, a stair curving down its inner wall, dark niches round the court, and in the west wall the woodsmen's door. The
standing stones of the ring stand round it; the blue light Benji sees at night glows up out of the court. (The court is
dug out of the terrain by a `pits` entry in the layout; `build_world.py` digs it.) Run menu 14 once (scene
`ThornwoodRootCrypts`), then menu 6.

**The crypts** are the browser's own plan (catacomb.js, the Root-crypts of the Woodsmen and Deborah's Tomb), turned into
boxes by `Tools/dungeons/rootcrypts.py` (writes `Assets/Luminar/Editor/Plans/rootcrypts.json`; the builder reads it):
- The root-stair down into **the woodsmen's hall**, three storeys high, pillars wound with roots, its demons (clear them and
  the alcove bars lift: a small key). West: **the root-chasm** (vault it with the crook; a ladder out of the pit) to the far
  wing (a small key, and a walled-up tomb: the hammer), and **the cistern**, flooded since the roots broke the spring (ring
  the Tide Bell at its post to let it out; a chest glints on its floor; you can dive for it too).
- **The ivy-wall** up to the woodsmen's loft; **the root-cellar** (the compass) behind a locked door, and its ledge far
  overhead (an iron pulley: a later chapel's rope).
- Down the locked stair into **the dark galleries**, where no torch will burn (`LuminarDarkZone`: a lit torch gutters out
  and the dark closes to a few metres) and only the glowing fungus shows the old paths. **The Rootbound Warden** in his hall
  (roots burst up across the ways in while you fight); after him a lever opens the grate up to the cellar, and a stair goes
  down to **General Deborah's tomb**, a dome of its own: the vision, her question (Jeremiah 17:9 answers the lie that sin
  comes from outside), and **Deborah's Lantern** (`tool:lantern`).
- With the lantern the galleries light up round you and a root-tangle burns (a tool gate). In the middle of the dark, behind
  one, is **the heart of the roots**: burn it and every root that grew from it withers, the one sealing the vault in the hall
  too. Then the great key, the great door, the brothers' rest, and the stair up to the nave (menu 15).

## Saltmere, the town (menu 6)

- **The ground fits the town now.** Saltmere used to sit on the round flat plot every village gets, with the harbour cut
  in 10 m below it. Its layout now asks for a *coast*: the ground's height is set by how far a place is from the sea's
  edge, from the quay's level along the water (and the beach's along the Strand), up through the terraces of Harbour
  Street to the square on the height, and on to the downs behind. Over the lagoon the land ends in a steep bank: the chapel
  stands on a real bluff. (`terrain.coast` in the layout; `build_world.py` applies it after the plots.)
- **The harbour basin is dredged** (it was a hand's depth everywhere, so the ships sat on the bottom), and the quay and
  breakwaters no longer spread a sloping bank out into the water.
- **Harbour Street** is a street: seven houses close either side, stepping down the slope to the quay, the lighthouse at
  the end of the view. **Rope Walk** runs across the slope from it, past the rope-maker's, the fishwife's and the
  crabber's, to the boatwright's door. **Chapel Lane** climbs from the square's top corner to the chapel green (a
  fountain, the candle stall) and the chapel door; the sexton's cottage is across the Ironhold road. New townsfolk at
  their doors: Pilot Jethro, Crabber Shem, Salter Huldah, Ropemaker Elkanah, Leah's mother, the old sexton.
- **The lighthouse** is a hollow tower you go into: a stair winds two and a half turns up the inside wall to the lamp
  floor, the lamp in its glass lantern, a railed gallery round the top (look out from it). It has been dark since the
  autumn storms: **the keeper's errand** (browser V373) wants lamp oil (the fishwife at the market, 10 gold), a wick
  (Chandler Silas, 5 gold) and a flint (the boatwright's lad at the slip). Light it and the harbour pays you, and two
  more ships come in from the far lands: **the Junk of Sinim** (battened sails) and **the Longship of the North Isles**
  (dragon prow, shields, striped sail), with their traders aboard. Flags `sm:lh:asked/oil/wick/flint/lit`.
- **The ships** are walkable: a gangplank from each down to its berth on the quay or a breakwater, the merchants of
  Tarshish and Sheba on their decks. **The net lofts** have their outside stair and balcony. **Pier-fisher Jude** fishes
  off the T-head at the end of the long pier.

## Saltmere's sea-caves (menu 12)

Down the sea-stair from the grotto landing under the Gull Head: a deep sea cave the fisherfolk turned into their
catacombs (Zak: "deep sea cave turned into fisherman's catacombs"; one great flooded gallery, and smaller rooms that also
answer the Tide Bell). Run menu 12 once (scene `SaltmereSeaCaves`), then menu 6, so the sea-stair has caves to open.

- **The Drowned Cave**: the sea's own cave, tide pools and weed; in its east wall the barred mouth of the smugglers' tunnel.
- **The Net-menders' Hall**: tombs with anchors carved on the lids, nets drying on frames. Dorcas's tomb (Old Peter's
  errand). Four demons: clear them and the alcove bars lift (a small key). A lit brazier and torches by the way to
  **the Dark Cave**, where no lamp has burned since the shadow: carry a torch in for the map.
- **The Nets-loft**: timber lofts under the roof (jump the boys' gap to the far loft's chest), and **the Chasm**: vault it
  with the crook to the nook (a small key, the first lost name). Fall in and a ladder brings you back up.
- **The Great Gallery**, flooded. At high water the roped crates float into a bridge between the ledges. Once you have the
  Tide Bell, ring it at a bell-post and the water goes out: the floor is yours (two names; Brother Andrew's seal in the
  silt), the rope up to the harbour-watch's ledge (Rhoda's brother Jonah, and a chest), and the floor door to **the Grotto
  of Names** (dry only at low water; the last name behind mortared stone: the hammer).
- **The Sluice Crypt** has its own tide, low at first: its floor door leads to the stranger's plaque (a name). With the
  bell, high water floats its crates up to the niche (the compass).
- **The Ledger-vault** opens to five names read, every one, and nothing else: the great key, for the great door off the
  hall, the Brothers' Stair and rest, and the stair to the nave (menu 13).
- **The Drowned Warden** (behind the second small key): beat it and a lever lifts the smugglers' bar (a short way back to
  the boat), and a stair goes down to **General Caleb's tomb**: the vision, his question (Genesis 1:27 answers the lie
  that only some men bear God's image), and the Tide Bell.
- New pieces: `LuminarTide` (a room's water and crates; the state keeps as `cata2:low:<room>` / `cata2:high:<room>`),
  `LuminarFlagSwitch` and `LuminarFlagCount` (a lock that opens on a flag, or on enough of them).

## Saltmere's nave (menu 13)

Up the stair from the brothers' rest in the sea-caves, through the gate, into the nave: the browser's chapel-2 sanctum.
The sea is over the whole floor, ankle-deep, and nine counting-stones stand out of it in three rows of three (each
4.5 x 3 m, a step up). Nets hang from the vault, sea-fire lamps, Saltmere's gull banners, the bell-rope cut short over
the altar, and General Caleb wrapped in the old bell-nets above it. Run menu 13 once (scene `SaltmereSanctum`), then menu 6.

- **The Tide Specter** (480 HP, level 8; `LuminarChapelEncounter` style 2). Trident thrusts down a line (step out of
  it) ending in a spin you can't block (roll). It **sinks into the flood**: your blade cuts only water, a fin circles you,
  the water bulges where you stand, and it lunges up there. **Be up on a stone** and it strikes the rock and is stunned
  (strike!). It swims to the far wall and raises **the tidal wall**, which runs the length of the nave: only a stone
  breaks it. From phase 2, **the whirlpool** drags you toward its eye. As it loses (or as the fight drags on past 45
  seconds), the water takes the stones one by one, outside in, until only the middle one is left.
- Then General Caleb comes down: his question (the Imago Dei: rational, moral, relational beings who reflect God's
  character and represent Him), the blessing (`chapel:2`), and his gauntlets by the altar (+4 attack, +4 defence, a new
  Hands row on the Gear page). The west door goes out to Saltmere's churchyard (`Chapel Arrival 2`).

## Ironhold's people, all of them

- **Ironhold Keep** is three storeys you can go into: the great hall (the Warden at the high table on its dais, Sir
  Joshua by the hearth, the Armorer behind his counter among the racks), stone stairs up the back wall to the barracks
  (bunks, Sir Brannoc on the lumpy third one), stairs up the left wall to the armoury store (spear racks, crates, the
  valley map), and a ladder through a hatch to the roof, where the watch captain stands behind a solid parapet.
- **The Master Smith** stands at his anvil in the Great Forge (he used to be only a voice at the door).
- **A sentry** walks the north wall-walk (village folk with `wall: true` stand on the nearest point of a wall-walk).
- Already there: the Anvil Rest Inn's innkeeper, patron, travelling smith and hooded stranger; the eight homes and
  their people; Old Dov, Keziah, Micah, Gate-warden Ezer, Sir Alden, Sparks and the smith at the Great Anvil; Old
  Jabal, Zillah and (once freed) Brother Tubal. General Miriam is drawn as a woman now (and Zillah, Keziah, Shua,
  Sparks), and the inn's rest line no longer mentions Hearthvale's river.

## Ironhold's nave (menu 11)

Up the stair from the brothers' rest in the Deepcut, through the gate, into the nave: the browser's chapel-1 sanctum
(four pairs of square pillars, the altar at the head) in its iron theme: dark granite, cold blue torches, chains hung
from the vault, Ironhold's blue banners, anvils, spear racks, chain piles and a cold forge along the walls.

- **The Iron Wraith** (398 HP, level 8): a hooded thing in an iron crown, wound in chains, green fire for a face. It's
  only solid while it acts: drifting, your blade passes through it ("passes through"). Strike while it swings, while it
  hangs on the end of a move, or when you parry it. Its moves (bossfight.js chapel 1, and the brothers' notes):
  flail arcs ending in an iron slam you can't block; the chain lash, a long straight line (a red line shows it: step
  out); the charge, committed and straight (break sideways; it sticks at the end, or in the wall); from phase 2 the slam
  that throws a green ring outward (get clear or jump it) and the phase-step, out of the dark behind you. Phase 3 is
  quicker. Red flash on every wind-up.
- **General Miriam** hangs in its chains above the altar. When it falls the chains break and she stands at the altar:
  her trial (God's aseity), her blessing (chapter 2's chapel step, `chapel:1`), and her breastplate at the altar's foot
  (+8 defence, +8 health). Then the west door out to Ironhold's churchyard (`Chapel Arrival 1`).
- Coming back later, the chapel stays free: no gate, no Wraith, Miriam at the altar.
- `LuminarChapelEncounter` now takes its chapel, names, trial and style from the scene (Hearthvale's are the defaults,
  so menu 3 is unchanged); style 1 is the Iron Wraith. General Miriam's tomb in the Deepcut now asks the verse that
  answers the shadow's lie (Acts 17:25), so the trial in the nave is the only aseity question.

## The Forest of Disillusionment and the Homestead meadow (menu 6)

Laid out by `Tools/world/villages/homestead.py` (run it, then `build_world.py`); built by
`LuminarSceneBuilder.Disillusion.cs`. North arch from the Ironhold road, south arch onto the Saltmere road, fog that
closes in under the trees and lifts in the meadow and the hidden places (`LuminarFogZone`).

- **The Homestead meadow** is ringed by old trees with a wall behind them you can't see, and Aldric's bluff along its
  north side. The only way in is one lane off the south trail, under two old oaks grown into an arch, through a gate
  of silvered oak. It stays locked (nothing gets over it, not a climb, not a vault) until the story sets
  `homestead:key`: King Karl gives it when you bring Madison home (in Stormgate, after the finale). Inside: Aldric's pool and
  falls, and his cave behind them (desk, straw man, sword rack, scrolls, his cedar chest with the wooden practice sword,
  the scripture stone, the little shrine and the flat stone by the still pool: both rest you). The meadow pond.
- **Streams:** the Ford Beck in the north (the woodcutters' timber bridge on the trail, the ford of stepping stones to
  the west, a fallen log in the east), the Saltwood Brook in the south (a stone bridge, a fallen log to the west).
- **Miriam's hammer:** the rockfall over the cart track (behind it, the Rockfall Cave), and the log-pile in the east
  cleft, the short way south through the Long Ridge past Old Man Mario's hut.
- **The shepherd's crook (vault):** the gorges round the hammock grove and the Glow-worm knoll. A crook cut in the lip
  marks where to run from; iron rings on posts mark the other side.
- **The hidden places:** the Mossy Span (walk the fallen log over its gorge), the Stepping Rocks (jump two rock
  stacks), the Sword Glade (a log over the first gorge, one stack in the second; the sword in the stone won't move
  until Stormgate is cleansed). Each has a verse on a standing stone, a mossy seat that rests you, and a chest. Miss a
  jump and you drop into the gorge, lose a little health (never all of it) and scramble back up where you last stood
  (`LuminarFallZone`).
- **People:** Foreman Bram, Wynn and Tam at the camp (Wynn's axe is between the ford's stones: bring it back for 60
  gold and a flask; break the rockfall for 120 gold and two flasks), Old Abiel fishing at his pond (sit on the flat stone
  across the water and he notices), the lost pilgrims Joel, Hannah and Little Pip (ask, and they follow you; bring them
  to the south arch for 80 gold), Eldan the Sage in his glade behind the old temple porch, Old Man Mario at his hut.
  What they say follows the story (`LuminarFlagTalk`: stages of flags, first match speaks, rewards as the talk ends).
- **Caves:** the Rockfall Cave, the Glow-worm Cave and the Fox Hole are built from the browser's own cave plans,
  under the ground below their mouths (walk in: you step through). Five demons and six chests between them, crystals in
  the walls, a pool in the Glow-worm Cave. Two more demons wander the fog.
- **Robby's tree:** follow the playing cards to the tree with the ace of spades nailed to it, and knock (his place
  under it, the card table and the armour, come next). The Hermit's bluff by the pond: a ladder up, a chest on top.
- Generator changes: lakes inside a levelled plot are dug again after the levelling (`in_plot`), a layout's `ridges` and
  `trenches` shape the ground after its lanes are graded, and a layout's or landmark's clear places now really keep wild
  trees off (they were worked out too late before).

## Chores: a knight serves

Hearthvale has daily chores (`LuminarChore`), done for the people who live there; the notice board on the square lists
them. E at each part and the knight works at it (a broom, an axe, down on one knee, reaching up to the line):

- Bess: sweep the inn's floor (5 patches). Martha: split four logs by the bakehouse for her ovens.
- Keturah: pull the weeds in her peas. Grandmother Lois: hang out the washing.
- Farmer Eli: gather the eggs round the hen house. Hannah the goatherd: carry a bucket from the well to the goats' trough.

Done, the owner thanks you (a little gold, some XP, a line in the journal); each new day they want doing again.

## The menu (I / Start)

The browser game's ☰ menu, in Unity (`LuminarMenu`): the game waits while it's open. Tabs with 1–7, ← →, LB / RB, or a click.

- **Character:** level, experience, health, attack, defence, crit, damage turned aside, gold, skill points, chapels, errands, chores, days.
- **Gear:** sword (General Aiden's blade once given), shield, armour, and the tools (staff, hammer, lantern, rope).
- **Items:** healing draughts (drink one), keepsakes from the folk, the Ossuary's keys, map and compass.
- **Skills:** the browser's three ways (`Tools/story/export_skills.py` → `Resources/Story/skills.json`): Striker, Guardian,
  Psalmist, ten skills each, learned in order with a point a level; respec (the first free). Their effects are in the
  fights: attack, defence, health, crits, the parry window, counters, longer staggers, damage reduction, cheaper blocks,
  Unbroken, stronger draughts, more gold, mending and the Holy Burst on a parry or a perfect dodge (roll just as a blow
  comes), Still Waters, Living Water. The companion's and the charged blows' skills wait for those.
- **Quests:** the story, the errands, today's chores, and the journal. **Map:** the dungeon's (in a dungeon) or the
  villages and landmarks. **System:** save, load, mouse sensitivity, invert Y, the controls.

## If `git pull` fails or you unzipped files by hand

This puts your copy exactly in step with GitHub. It only touches the project's own files, never your Unity settings, packages or the graphics files you copied in:

```
cd ~/luminar-unity && git fetch && git reset --hard origin/main
```

## Re-export after changing chapels in the browser game

```
python3 Tools/export_chapels.py /path/to/your/3dlumi/checkout
```

### Latest world changes
- The southern isles now sit out at sea: 460–600 m of open water from the mainland, so reaching them is a real sail.
- Mount Tabor is lower (about 135 m) and broader, built from natural terraces with short rises; a trail climbs it at an easy grade.
- Villages and landmarks have dry stand-spots, so T (and the start of menu 6) never drops the knight into a river. The brown plot disc is replaced by small edge stakes.

### The Crystal Stair and the Crystalpeak lift
- A sketchy mountain trail from Crystalpeak up to the Crystal Lookout (about 400 m): switchbacks, two cliff ledges with timber walkways and a rope rail with posts missing, two tunnels cut through rock spurs (lamps and crystal veins inside), and long stone stairs.
- The basket lift rides 52 m up the cliff from the town's north edge to the first ledge. Walk into the basket and press E (gamepad Y) to ride up or down; it fetches itself if it's waiting at the other end.
- Tunnels open the terrain with Terrain Holes. If the mouths look closed, check that "Terrain Holes" is ticked on the URP asset (Project Settings > Graphics > the URP asset > Rendering).

### The knight (as the browser game makes him now)
- He is captured from the browser game itself, so everything it took many versions to get right comes across exactly: the Superhero body fitted to his rig (BODY3) in mail where the plates part; the Templar set from the armour kit with every piece measured and seated on that body (the faceted great helm settled onto his head with its T visor and gold bands, the plume, the pauldrons onto his shoulders, the cowl, the surcoat with the Jerusalem cross and its dagged hem, belt, arm and leg plate, gauntlets, sabatons); the cape; and the shield with Zak's crest.
- `Tools/art/capture/capture_knight.py` runs the browser game headless (Chrome + Playwright), freezes him at rest and writes `browser_knight.json`; `Tools/art/knight_browser.py` makes `Art/Knight/hero.bytes` (+ its textures). Run both again whenever the browser knight changes.
- Menu builders (`DressBrowserHero`): the rig's joints go where the browser's are, his skeleton is posed as the browser had it at rest and the skinned pieces are bound there, the rigid pieces hang from their joints, and `LuminarBody` turns the bones with the rig, so every move works as before. The surcoat's skirts swing with his stride (`LuminarSurcoat`); the cape keeps its two hinged lengths.
- Fallbacks: without hero.bytes, the concept sculpt (`Art/Knight/knight.bytes`) over the Superhero body; without that, the boxes. The baked-shadow shader (`Shaders/LuminarBakedLit.shader`) lights the pieces the browser painted; if anything shows pink, send the Console error.

### People (menu 9: the look test)
- The new villagers are the browser game's newest bodies (BODY3): Quaternius's Universal Base Characters (CC0), a real 65-bone skeleton with faces, dressed in Quaternius's peasant and ranger outfits (the men) or in clothes made from the body itself (the women: a top, a skirt that follows both legs, stockings and boots), with six hair styles and beards.
- They move with Quaternius's Universal Animation Library (CC0), baked onto these bones by the browser: idle, walk, jog, sprint, sneak, sword idle and four blows, guard, hits, roll, jump, fall, land, death, talk, nod, head shake, sowing.
- `Tools/art/people.py` reads them from the browser repo (beside this one) and writes `Art/People/people.bytes`; the menu builders make the meshes and clips from it (`Art/People/Generated`, rebuilt whenever people.bytes changes). No packages needed.
- Kinds: villager (man, woman), elder, child, soldier (the watch), brother (a habit), each varied in skin, hair and the dye of their clothes. A `LuminarFolk` on each plays idle, walk, run and talk by how they move, and nods or shakes its head now and then.
- Every villager in the game wears it now (`Npc` → `WearBody`): the rig (`LuminarRig`) still works out the poses in code and its boxes are hidden; `LuminarBody` turns the skeleton's bones with the rig's joints for sitting, lying and working, and lets the clips play for standing, walking, running and talking, blending between them. They talk with their hands while they answer you. Without people.bytes they stay boxes.

### Hearthvale (the first village)
- Laid out in `Tools/world/villages/hearthvale.py` (run it, then `build_world.py`); menu 6 builds it from `World/Villages/hearthvale.json`. A map of it is in `Tools/world/villages/hearthvale-layout.png`.
- Laid out the way a real village grows, along its river (Dec 2026): the Ironhold road comes up the south-west bank as the High Street (the bakehouse on the corner, the carpenter's, the watchman's), to the market square by the bridge; Chapel Lane climbs to the chapel on its rise; Back Lane runs behind the High Street to the farm out past the palisade; over the bridge the log houses step up the north-east bank along a winding lane to Hilltop Lodge. Every house faces its lane, a few degrees off true, with fruit trees in the back gardens, willows on the banks and oaks between.
- The ground rises from the river on both banks. Every building stands on its own level pad (cut into the slope or banked up), and the lanes are graded so they can always be walked (`terrain` in the layout; `build_world.py` shapes the ground from it).
- The sheep hill: past the chapel the track climbs through Amos's pasture (open gates top and bottom, the flock grazing) to the old shepherds' tomb on the hillside, 22 m above the square, its door ajar: the way down into the Ossuary.
- The market square by the bridge, its long sides along the river: the well in the middle, six market stalls, a stage, the oak, benches and lamp posts, the notice board. Fairs and market days happen here.
- The browser village's buildings: hill log houses with porches (balconies and side stairs on the two-storey ones), valley cottages, the chapel with its bell tower, the mill and the sawmill with turning water wheels, two plank bridges, the barn and goat pen, the watchtower, and the palisade with its gate on the road.
- Villagers from the browser game with their own lines. Porch-sitters walk home at dusk and come out at dawn. Knock at doors (E) to meet who lives there.
- N jumps to dusk or dawn: lanterns light at night.

### The other villages (mock-ups, simple art)
Each village after Hearthvale has its own generator in `Tools/world/villages/<name>.py`, built on the shared kit `vkit.py`.
The kit checks for buildings in the river, on the road, past the plot, overlapping, or on the town wall, and for lanes through buildings.
To change one: edit its .py, then run `python3 <name>.py`, `python3 ../build_world.py`, and `python3 draw_plan.py <name>` to get the plan image `<name>-layout.png`.
`heights.py <name>` lists each building's ground height and the steepest stretch of every lane.
Menu 6 builds them all. The art is simple on purpose: every piece is the right size, in the right place, and walkable, and the detail comes later.
- **Ironhold (chapter 2):** the forge-town where the two east roads meet under the Iron Hills and Iron Beck rises from its spring.
  - The cobbled square has the Great Anvil in the middle. The keep stands three storeys high in its walled bailey on the rise, up the Keep Road.
  - The chapel and the smiths' graves are on the west. The Great Forge stands between the roads, and the smelter's wheel turns in the beck.
  - Rails run from the forge yard up to the North Adit, past the headframe and the sorting shed. The old line runs on to **the Deepcut**: grated, the grate bent outward, a light far inside.
  - A curtain wall with round towers circles the whole town, the mine and the Deepcut included. It has one gate on the road, the East Gate (the Saltmere road now leaves the Hearthvale road outside it), plus the water gate where the beck runs out and a postern.
  - The keep's bailey backs onto the hill. Its back wall is a great level wall at the crest's height, and the town wall runs along the crest. Walls take their tops from the layout (`tops`, metres above the village at each corner), so they run level instead of dropping into hollows.
  - The stone homes have their folk and one find each, from the browser's interiors.
  - Chapter 2 runs: go to Ironhold, find the chapel barred, ask Old Dov the collier, then reach the Deepcut. Its galleries come next.
- **Saltmere (chapter 3):** the harbour town on its headland between the sea and the lagoon.
  - The square is on the height where the roads meet, and Harbour Street runs down to the quay.
  - The harbour has its basin, two stone breakwaters (the generator raises their ground, so you can walk them), the lighthouse, the fish market, the chandlery, and the treadwheel crane on the traders' quay.
  - Two ships are in from other lands: the Carrack of Tarshish and the Dhow of Sheba, their merchants on the breakwater. The fishing fleet and your boat (the blue thwart) lie by the water steps.
  - South-east along the shore are the smokehouse and racks, the net lofts and the boatyard slip, then the beach, the long pier and the Strand of beach houses.
  - The chapel stands on its bluff over the lagoon. Out west, the Gull Head and its grotto can only be reached by boat.
  - `shores.json` keeps the sea's edge as the land lay before the harbour was built, so the layout doesn't drift when the quays change the shore.
  - Chapter 3 runs: go to Saltmere, find the chapel, ask Fisherman Abner, then ask Bart for your boat. The sea-caves come next.
  - **Your boat rows** (the blue thwart, by the water steps): E to get in, W A S D to row (camera-relative, like the horse), V
    to pull hard, Z or Ctrl to step out, but only onto dry land within a step of her (a quay, the steps, a beach, the
    grotto landing). She goes anywhere in the bay with water under her and grounds on the shallows; past about 700 m the
    swell turns her back. Left her somewhere you can't walk to? Call the harbour lads at the steps and they row her round.
    (`LuminarSteed` with `boat`; the knight's mount and dismount know the difference.)
  - **The Gull Head grotto:** in under the arch, a channel opens into a sea-pool chamber with a stone landing, a mooring
    post, the brothers' lamp and the sea-stair going down into the rock (it opens the sea-caves scene once that's built).
    The water round the Head is dug deep and too rough to swim (`LuminarNoSwimZone`): you go by boat, or you don't go.
- **Thornwood (chapter 4):** the village up in the trees, on the east bank of the Thorn River.
  - Five giant trees each have a deck of planks round the trunk and a stair winding up to it. The houses stand on the decks (layout `deck`), and rope bridges sag from deck to deck.
  - The Chapel Oak carries the chapel. Brother Hollis sweeps its deck.
  - On the ground are the fire-ring, the Hollow Log Inn, the Woodcutter's Trade, the Hunter's Lodge, the Forester's Hut and the saw-pit.
  - Over the brook bridge and west into the deep wood stand the Old Stones, a ring round a sunken well with a stair going down.
  - Chapter 4 runs: go to Thornwood, climb to the Chapel Oak, ask Hunter Esau, then reach the Old Stones. The root-crypts come next.
- **Dusthaven (chapter 5):** the caravan city at the edge of the sand, walled (Zak: "a walled bazaar market city, the desert
  fortress filled with trade and goods", after the browser's V369 town and Jerusalem and Constantinople under Christian rule).
  - The walls are golden limestone with square towers (a little domed cupola on the corner ones), crenellated, a walk all the
    way round with stairs up from the streets. The great road comes in at the Spice Gate on the north and goes out at the
    Caravan Gate on the south (the caravanserai, the camels and a nomad's tent outside it); the little Oasis Gate is on the west.
  - The Citadel by the Oasis Gate (the Tower of David's): a square keep, a belfry tower with a dome and the cross on it, the
    Captain of the Citadel at its door.
  - The Cardo: a street of marble columns from the Spice Gate down to the market square, a portico roof each side and the
    shops behind it, spice tables under the columns. The Street of the Caravans runs from the square down to the Caravan
    Gate under its awnings, the rug-sellers on it.
  - The market square with the dry town well (the rope ladder down to the cisterns), its stalls, a spice table, a rug rack;
    the domed Caravan Bazaar on its east side; and from its east corner the Covered Bazaar (the Grand Bazaar's): a vaulted
    street under a row of little domes, shops in niches down both sides, light through each dome, lamps on chains, running
    up to the chapel.
  - The chapel on the ridge at the east: mud plaster, a flat roof and crenels, a great lead-grey dome on a drum of little
    windows over the nave, its tower domed.
  - The spring pool in its colonnade (Bethesda's five porches) on the west, palms round it; the Oasis Rest by it.
  - The quarters (the Spice, Weavers', Oasis and Caravan Quarters) packed with desert houses (`AdobeHouse`): mud plaster in
    three shades, one to three storeys each stepped back so the roof below is a terrace you can walk, a ladder up the side
    wall and another to the next roof, wind-catchers, rugs airing, canvas shades, cloth awnings over turquoise doors. Three
    of the eight homes have a walled courtyard beside them with a palm and a little well. `dusthaven.py` packs the quarters
    house by house, each facing its street, shoulder to shoulder.
  - The folk: the browser's (Miriam the water-carrier at the well, Hosea the caravan-master and Driver Joab at the
    caravanserai, Little Nadab, Abigail at the pool, Brother Shem at the chapel), and the city's: the gate-sergeant, a guard
    on the Spice Gate, a spice-seller, a rug-seller, a money-changer, a pilgrim praying at the barred chapel door.
  - Chapter 5 runs: go to Dusthaven, climb to the chapel, ask Miriam the water-carrier, then reach the dry well. The cisterns come next.
- **Crystalpeak (chapter 6):** the mountain hold on its saddle.
  - The plaza has a fountain. The Mountain Cathedral (taller tower) stands on a raised platform against the rock, with steps up from the plaza.
  - Granite houses are set into the west cliff. The terraces step down the mountain to the south-east behind their walls.
  - At the western end the falls come off the cliff, with a cave behind the falling water.
  - Up the lift, on the ledge under the summit, are the hot spring and its arcade, and the Warm Hearth inn.
  - Chapter 6 runs: go to Crystalpeak, climb to the cathedral, ask Pilgrim Silas, then go behind the falls. The crypts come next.
- **Ashfield (chapter 7):** the town that burned, now rebuilding.
  - The burnt quarter lies to the north-west: ruins on drifted ash, chimneys standing alone, charred trees, and the old bell tower with its stone stair round the outside to the broken top.
  - The scorched chapel stands at the edge of the burnt quarter. Over the road by the cooper's ruin, a cellar door lies half-sunk in the ash.
  - The new quarter rises in fresh oak (style `timber`) round a new square: the Cinder Rest, the Emberforge, a house going up in its scaffolding, the crane and the saw-pit.
  - South of the road, the ash fields are being sown.
  - Chapter 7 runs: go to Ashfield, find the chapel, ask Widow Hagar, then reach the cellar door. The cellars come next.
- **Stormgate (chapter 8):** the King's city, restructured in Dec 2026 as "the Pinnacle of Luminar". See the section "Stormgate, the King's city" below.
- **Shadowmere (chapter 9):** the marsh town on the south shore of the black mere.
  - On the dry rise stand the chapel, the old Knights' Hall and its watch tower. The landing below them has the Mistmarket and the Lantern Rest.
  - Houses stand on stilts out over the water (layout `stilt`), joined by the Lamp Walk boardwalk with a lamp on every length.
  - The jetty has old Asa's punt. Out on the knights' isle (raised ground in the mere), the barrow has its watch-bell.
  - The mere's surface is this village's `sea` level.
  - Chapter 9 runs: go to Shadowmere, find the chapel, ask Watchman Gideon, then ask Asa at the jetty. The crossing and the barrow come next.

### The flag of Luminar
- Zak's shield patch as the browser game flies it (ARMS, V215): the crown and its cross over the cart-wheel, the wreath of thorns, the three drops, ΧΡΙCΤΟC ΒΑCΙΛΕΥC arched over all, in each town's own colours. `Tools/art/capture/capture_arms.py` takes every town's flag from the browser game into `Art/Arms/`.
- Hearthvale flies it from the watchtower, on banner poles either side of the stage on the square, and either side of the Ironhold gate (layout kind `banner`). The knight's shield carries the crest itself.

### Inside the Hearthvale homes
- Every home in the village opens now (17): the seven valley cottages and the Miller's House joined the first nine (the Sawyer's, Cooper's, Hilltop Lodge, Hannah's, the High House, the Trapper's, the Watchman's, the Down House and the Lake House), laid out as real houses with bedrooms (`Tools/world/villages/hearthvale.py`, ROOMS; plans in `hearthvale-homes-plans.png`).
- One storey: a hall at the front (table and chairs, the family's trade in a corner, shelf, cupboard, chest) with the hearth on the middle wall, its chimney up through the ridge; two bedrooms behind, through doorways.
- Two storeys: the hall and a stair up the right-hand wall below; a sitting room (onto the balcony) and two bedrooms above.
- Bedrooms: a double bed, a single, two small beds for children, or a study with a desk (the watchman's logbook). Bedside candles, chests, rugs, cloaks on peg rails.
- The doors swing open as you walk up. The folk at home and one find each, from the browser's V379 (`hearthvale_homes_browser.json`): the first look writes a journal entry and gives 25 XP (Hannah's and the Down House a healing draught, the Trapper's 20 gold).

### The Hearth & Home Inn
- On the south-west bank, off the square's north side, its back terrace on posts over the riverbank (plan: `Tools/world/villages/hearthvale-inn-plan.png`).
- Half-timbered over a fieldstone ground floor, the upper storey jettied, dormers, the inglenook's chimney up the left gable, the hanging sign, benches and lanterns out front.
- The common room: inglenook with cauldron and pewter, settles, trestle tables, the bar with its casks, herbs from the beams. Bess the innkeeper, a patron, Ellie with the ale, a hooded stranger in the corner.
- Upstairs (the stair along the front wall): a passage and three guest rooms over the river. "Rest at the inn" by the middle room's bed restores your health, and at night sleeps you to morning.

- The cottages: a deep one gets the hall and two bedrooms behind; a shallow one (the Weaver's, Widow Ruth's, the Beekeeper's) one bedroom beside the hall, the hearth on the back wall. Beds in small rooms lie along the room so the doorway stays clear.
- New folk and finds: Pip at Martha's Bakehouse (the first loaf), Naomi the weaver, Joel the carpenter, Farmer Eli, Widow Ruth (Samuel's chair), Amos the shepherd (his crook), Hester the beekeeper (honey), Tobias the miller.

### Market day
- Mondays on the square, morning till evening (browser V309). The village clock now counts days: the HUD's top right shows the day. The game starts on a Monday morning; M jumps to the next market morning, N to dusk or dawn.
- Six stalls open: Dorcas's honey cakes (Hearthvale's own; buy one for 10 gold, it heals), Simeon's cheese, Lydia's cloth, Old Zebedee's fish, Jem's vegetables, and Tamsin the pedlar's cart. Bunting across the square, folk come to look. The rest of the week the stalls are shuttered.
- Fair games by the stage (no wagers): the Test of Strength (strike past 92% to ring the bell) and Ring Toss (three ringers from six). A win gives a honey cake, once a market day.
- Read the notice board on the square for when.

### The story and saving
- **Story data:** `Tools/story/export_story.py` reads the browser game's built data (read only) and writes `Assets/Luminar/Resources/Story/story.json`: the story stages (c0–c10 chapels cleansed, won, hunt, pret, taken), all ten chapels (general, guardian, doctrine, false doctrine and verses, the trial, the general's fall, the books), the 30 side quests, and the main quests as Unity runs them (chapter 1 first, written in the script).
- **Chapter 1, "Yea, Hath God Said?":** ask Old Jethro (on Martha's bench) why the bell is silent; go to the chapel; go in (the door opens the Hearthvale sanctum scene, menu 3); free General Aiden; come back by the gate and tell Jethro. The quest panel (top left) follows it. Once the chapel is free, Jethro, Lois, Barnabas, Caleb and Bess say new things, and the chapel door shows the chapel at peace.
- **Levels:** the browser's rules (XP to next level = 20 + 7 × level²; +3 attack, +1.5 defence, +12 health a level, full heal). Finds give 25 XP, the chapel 40, the quest 60 and 25 gold.
- **Saving:** one file per slot in Unity's persistent data folder (`luminar-slot1.json`). It saves on its own (the story moving on, a find, a rest, a purchase, every minute, going through a door, quitting). F5 saves now, F9 loads the last save. Everything is kept: level, XP, gold, potions, health, where you stood, the day and hour, chapels, flags, quests and the journal.
- **Luminar > Saves:** New game (delete slot 1), Show the save folder, and Import a browser save: copy the export code from the browser game (☰ → System → Saves → Export) and run it; level, XP, gold, potions, chapels and the journal come across. The browser game is untouched.
- Run **menu 3 once** (so the sanctum scene exists and is in the build list), then menu 6.

**Walkable walls.** Every town wall in a village is now a wall-walk:
- A 3.4 m stone walk along the top (2.8 m on the bailey), wide enough for two soldiers to pass. Slopes become ramps, so nothing is higher than a 0.3 m step.
- A parapet on the outer edge with merlons and crenels for archers, all with colliders.
- Stone stairs up the inner face from the streets, about every 70 m, never beside a gate (0.28 m rise, 0.34 m run).
- Towers are open platforms at the walk's height that the walk runs across. Corner towers have a conical roof on posts, and the others have a brazier.
- Gatehouses have flat tops at the walk's height with a crenellated outer parapet, so the walk carries on over every gate.


## Crystalpeak (chapter 6): the monastery on the mountain

Crystalpeak is now a quiet monastic village, not a mining town. It is lightly walled, unlike Hellgate's fortress across the valley.

- **Gates:** the Pilgrims' Gate and the Lake Gate (kind `pgate`). Each is a single arch in a low granite wall, with a bell-cote and a bell-rope. Talking at the gate rings the bell for Brother Porter.
- **The cloister** (`cloister`) wraps around the cathedral. Three two-storey ranges of cells with a striped arcade, a timber gallery you can walk on (stair in the west range), slate roofs under snow, and a low front wall with the gate arch.
- **The Refuge Tower** (`refugetower`): plain and square, about 21 m. The door is a storey up a ladder, with the belfry at the top.
- **Hermitages** (`hermitage`): cells cut into the cliff on the slopes above. Each has a hung balcony, and a ladder down where there's a drop.
- **The Crystal Mine** (`adit`): the brothers' small mine in the cliff side. It has a timber portal, rails, a cart of crystal and blue light inside. Entering loads scene `CrystalpeakMine` at "Mine Adit Foot"; you come back out at "Crystal Mine Mouth".
- **Way of the cross:** seven wayside stations (`wayside`, `row` 1–7, each with its verse) along the path to the Lookout over the Lake (`lookout`).
- **The rest:** herb garden, orchard, the brothers' hives (`hives`), and the Brothers' Crystal Stall.

Builders are in `LuminarSceneBuilder.Mountain.cs`. Layout is in `Tools/world/villages/crystalpeak.py`, with plan `crystalpeak-layout.png`.

## The Crystal Mine (menu 18, scene `CrystalpeakMine`)

This is the Crystalpeak brothers' small mine: granite, blue crystal in the walls, larch timber and rails. Since they broke into the geode at the bottom, something has come up out of it, and Brother Cyprian no longer goes past the Cutting. The builder is `LuminarSceneBuilder.CrystalMine.cs`; the plan is `Tools/dungeons/crystal-mine-plan.png`.

- **The Adit Foot:** daylight. This is the way back out to Crystalpeak.
- **The Brothers' Drift** leads down to **the Cutting**, where the brothers work. It has the crystal face, sacks waiting for the Stair, the tally slate, a Job 28 prayer niche, and the brothers' fire (rest). There are two demons.
  - **The Collapsed Seam:** behind a black crack (needs the lantern) is the brothers' savings tin.
  - **West, the Old Stope:** a ladder leads to the scaffold (potion). From there a crook vault reaches the high ledge under the crystal roof (gold).
  - **East, the Flooded Gallery:** a spring broke in. The brothers' tithe-box lies on the bottom; swim down for it.
  - **North, the Deep Vein:** this leads down to **the Geode**, a cave of great crystals with two demons and a Crystal-eater. Clearing them lowers the slab into **the Heart of the Vein**: the one crystal the brothers won't cut (Matthew 6:19–20), with a potion.

Flags use the dungeon id `mine6`. Brother Cyprian (in Crystalpeak) now warns about the geode.

## Hellgate (chapter 10): the fallen fortress city, built into the mountain

Hellgate no longer sits in a flat disc in the volcano's crater. The city now climbs the volcano's **south-west shoulder**, where the ridge from the Crystal Massif meets the cone. Crystalpeak looks straight across at it.

**The terraces.** Each circle is a terrace cut and filled into the slope. The world builder does this through `plan.TERRACED`: circle radii and floor levels around the citadel's centre, over an arc facing downhill. The arc's ends fade into the mountain's own rock.

**The walls.** Each wall (`circlewall`) is a retaining wall. Its walk is flush with the circle above, and its face drops to the circle below. It has towers, a battered foot and a parapet.

**The climb.**
- Floors run from the Outer Quarter at 180 m up to the citadel at 272 m.
- **The Great Stair** climbs each wall's face in a flight along the arc, to a gate on the axis. The flights zig-zag up the middle. The Great Gate and the Citadel each have a double flight.
- **The Ash Road** is a new trail: switchbacks up the volcano's south flank from the Shadowmere road to the Outer Gate. Its end is pinned level with the Outer Quarter (`plan.TRAIL_END`).

**What's in each part, from the browser's Hellgate (hellgate.js, hgcity.js):**
- **The Outer Quarter:** the outcasts' camps and cookfires, Ash-Mary's rag-market and the cistern by the Great Gate. The Great Causeway is lined with fallen kings and violet braziers. Captain Joab's watch and Brother Jude's pilgrims' hospice are by the broken Outer Gate.
- **The circles:** ruined houses, the Hall of Records and the Old Barracks (roofless), and the stairs down to the Undercroft of the Kings and the Deep Archive. Also the two broken bastions (ladders, a plank walk) and the kings' tombs.
- **The Citadel:** cut back into the cone. The Throne Hall's bronze doors are carved in the cliff under the crater, between two colossal kings. The Desecrated Cathedral (the chapter's chapel, blackened, violet in its windows) and the Court of the Fallen Kings are here too.

**Folk:** Tam the Toll, Ash-Mary, Wren, Old Corvin, Rook, Silent Jael, Captain Joab, Brother Jude, Widow Naomi and the General's banner-bearer.

**Files:**
- Layout: `Tools/world/villages/hellgate.py`, with its plan `hellgate-layout.png`.
- Builders: `LuminarSceneBuilder.Hellgate.cs`.

**The two vaults (menu 29, `HellgateUndercroft` and `HellgateArchive`):** each is its own little scene, down the stairs under the Third Circle (`LuminarSceneBuilder.HellVaults.cs`).
- **The Undercroft of the Kings:** ten tombs, every crown laid at the foot of a carved cross; the tenth lid was never carved. Tabitha's locket lies in the dust (Rook's errand), and a king's coffer sits under a fallen slab: "For the poor of the city".
- **The Deep Archive:** stone shelves and the chronicle's last tablet ("I will exalt my throne above the stars", Isaiah 14:12; it writes a journal entry), plus a scribe's chests.

**The city's own errands** (talk stages in `hellgate.py`, as in the browser):
- Wren's water from the cistern by the Great Gate (`CisternPoint`).
- Rook's locket.
- Tam's false toll, which he pays back fourfold once the cathedral is free.
- Ash-Mary's healing draughts: 15 gold, 8 after.

**The throne hall:** this is the finale; see "The finale" below.

The chapter's dungeon and nave are built; see "Hellgate's ossuary" below.

## Crystalpeak's frost-crypts (menu 19) and the Mountain Cathedral's nave (menu 20)

These are chapter 6's dungeon and its last fight. They come before Hellgate's ossuary, which needs Lydia's Rope (and later chapters' tools).

### The crypts (redrawn: the caves, then the brothers' carved ossuary)

Zak: "a long cave with caverns behind the waterfall, then a beautifully carved underground ossuary. The monks took great pride in their work and craftsmanship." The plan is drawn by `Tools/dungeons/frostcrypts_plan.py`, keeping the browser's puzzles and story. `frostcrypts.py` turns it into boxes; `draw_grid_plan.py` draws `frost-crypts-plan.png`.

**The caves** are natural rock: rock bulging from the walls, stalactites, icicles, frost (`DressCrypts`).
- **Behind the Falls:** you come in through the cave behind Crystalpeak's falls, with the falling water lit from behind.
- **The long cave** winds east into the mountain, opening into **the Glittering Cavern**, with blue crystal growing out of its walls.
- **The sun-grotto** is off to the south. Noon comes down a crack into the brothers' bronze bowl; Josiah's mirror goes in the empty bracket, and the disc opens the cleft.
- **The frozen lake** is ice wall to wall, with stalagmites standing in it. The small key is in a cleft on the far shore.

**The brothers' work** is dressed granite cut true (`CarvedFace`, `CarvedColumn`).
- **The carved portal** is a colonnetted arch with a cross on the keystone. A broad stair goes down from it into the hall.
- **The Hall of the Brothers:**
  - **Walls:** every wall is in courses, with pilasters, three tiers of arched niches holding the brothers in their shrouds, and name plaques. Above them run a frieze of rosettes over dentils, relief panels (cross, Chi-Rho, frost-star) and a cornice. Votive candles burn in a few niches.
  - **Columns and vault:** two ranks of fluted octagonal columns with carved capitals, and ribbed transverse arches with gilt bosses.
  - **Floor:** inlaid serpentine and marble, a great cross with a star at the crossing.
  - **Around it:** the gallery is up a ladder; the bell-ringers' perch has the pulley and the pardon-book; the map alcove is behind bars.
- **The rest:** the charnel chapel (in the dark: skulls and crossed bones laid in rows and crosses), the walled tomb (hammer), and the great door to the brothers' rest and the nave.

**The frozen falls** are natural again, through the locked door and down: the river frozen as it fell, an ice rink among ice pillars, the Warden, the ledge and the high ledge with its pulley, and the tomb-stair. **Lydia's tomb** (the browser's) gives the rope.

**Ice** (`LuminarIce`, `LuminarKnight.Ice.cs`): step onto it and you slide straight along the tile grid until a pillar or a wall stops you, or you run off onto stone. Then you settle on the tile's middle and choose again.

**Lydia's Rope:** at an iron pulley, use the rope (a tool gate). After that, "Let it lift you up" / "Go down" warp you between the foot and the top of the ledge.

**Errands:**
- Old Silas the guide (q5a): Zacchaeus's tomb in the Hall of the Brothers.
- Sister Phoebe (q5b): Brother Matthias, by the frozen falls.
- Brother Simeon (q5c): the pardon-book on the perch.

**The village too** (`MonasteryDress` in Mountain.cs, and the monastery builders): the brothers' carving on everything they built.
- **The cathedral:** plinth, sill and string courses, hood-moulds with label stops over every lancet, an eave corbel table, a pinnacle and gilt cross on every buttress, a rose window with tracery in the east end, and a gable cross.
- **The granite houses:** quoins, dressed door jambs, a carved lintel with a cross in a roundel, a door step, eave corbels.
- **The cloister:** column bases and carved capitals, an inlaid border along the walk, a string course, eave corbels.
- **The refuge tower:** quoins and a corbelled band under the belfry.
- **The gates:** jamb colonnettes, and an icon niche over the arch.
- **The crosses:** a ringed cross and a relief panel at every station; a great ringed cross at the lookout.
- **The hermitages:** an arched door surround.

### The nave (`CrystalpeakSanctum`)

A tall granite nave, frosted, with snow-light in the clerestory and icicles on the beams.

**The Frost Revenant** (encounter style 5, 600 HP, level 15):
- **The spread:** a ring of ice bolts thrown every way at once. Close in; inside the ring you're safe.
- **The volley:** bolts loosed straight down its facing. Step aside.
- **The slam:** a ring rolled out along the floor. Get distance, or jump it.
- **Its claw.**

General Lydia hangs in chains of ice over the altar. Her trial is on justification. **Lydia's Ring** is the reward (+3 attack, +4 defence, +15 health). The west door goes out to the cloister ("Chapel Arrival 5").

## Ashfield's cellars (menu 21) and the chapel's nave (menu 22)

These are chapter 7's dungeon and its last fight, and they give Gideon's Horn. In Ashfield, the Cellar Door by the cooper's ruin now takes you down (it used to be only a talk point).

### The cellars (redrawn for a town that burned)

`Tools/dungeons/ashcellars_plan.py` draws the plan, keeping the browser's puzzles and story; Gideon's tomb is the browser's own (`ash_browser.json`). `ashcellars.py` turns the plan into boxes (`Editor/Plans/ashcellars.json`), and `draw_grid_plan.py` draws `ash-cellars-plan.png`.

- **The cooper's cellar:** down the cellar door, among his barrels.
- **Cellar Row:** the soot-black brick vault that ran under the old high street, joining the town's cellars:
  - the vintner's cellar and its racks;
  - the ash-choked vault (Brother Hadad's banner; the horn clears it);
  - the baker's cellar, where the old ovens breathe fire up through the floor, row by row;
  - the coal-store, in the dark (the lantern);
  - the chandlery.
- **The Hearth-hall:**
  - brick piers, and the hearth-folk's dead in brick niches, a flame cut at every tomb's head (Jael's is one);
  - demons (clear them and the map alcove opens);
  - the bellows-loft high in the east wall under an iron pulley (Lydia's Rope);
  - the great door north to the brothers' rest and the nave; the locked door south and down.
- **The burnt galleries:**
  - the fall in the floor, crossed by the crook rings with the staff (fall in and climb the ladder on the near side);
  - the listening gallery, where the boy Eli is;
  - the Smoke Hall, with the Charred Warden, breathing floors, the brothers' three still wind-vanes in the smoke (ash chokes the third), a crumbling ledge out to the compass, and the great-key vault. Beat the Warden and the tomb stair opens.
- **Gideon's tomb:** his vision and question. The lie: "the louder the fire, the surer the Spirit". The answer is Zechariah 4:6, "Not by might, nor by power, but by my spirit." He gives you the horn.

**The breathing floors** (`LuminarEmbers`): each row flares and dies down in turn, as in the browser (heat = sin(t × 1.6 + phase), burning above 0.3). Standing on a flaring row costs 4% of your health every 0.45 s, but never kills. Once the chapel is free, they go out.

**Gideon's Horn** (tool `horn`):
- At a drift of ash (a tool gate), it blows the drift away.
- At a wind-vane (a tool gate plus `LuminarVane`, a switch), it sets the vane turning.
- When all three vanes turn, the smoke clears and the vault gate (a `LuminarLock`) opens.

**Errands** (their givers are now in the village):
- Old Naomi, by the Cinder Rest (q6a): Jael's tomb and her hearthstone.
- Joab the bellows-man, at the Emberforge (q6b): his boy Eli.
- Brother Hadad, at the chapel (q6c): the dove banner.

### The nave (`AshfieldSanctum`)

The chapel burned and did not fall. Its beams are charred and still smouldering, the windows glow red, and the General's fire banner hangs where the dove was.

**The Char Demon** (encounter style 6, 670 HP, level 19):
- **The charge:** a very short tell, then a straight run it can't turn out of. Break sideways; if it hits a wall it is stuck a moment.
- **The summon:** cinder-things come up out of the floor near you. Kill them quickly.
- **The spread:** a ring of fire bolts. Close in.
- **The volley:** bolts straight down its facing. Step aside.

General Gideon hangs in red-hot chains over the altar. His trial is on regeneration (the browser's answer, index 2). **Gideon's Sword** is the reward: +12 attack, in place of Aiden's +6. The west door goes out to the churchyard ("Chapel Arrival 6").

### Ashfield itself, finished (menu 6)

`AshDress` in Ash.cs is called for any village with the "ash" look, as MonasteryDress is for Crystalpeak's.

**Always there:**
- The scorch above every chapel window.
- In the burnt quarter: rubble heaps, fallen charred beams, burnt stumps, ash drifts and scorched ground. They are kept clear of the buildings and lanes.
- In the ruins: charred door frames and burnt joists jutting from the wall heads.
- At the lone chimneys: fallen brick, and a pot still on its crane.
- The new timber houses stand on the old fire-blackened footings, with shavings by the door.
- At the house going up: sawhorses, stacked shingles and salvaged stone.

**Before the chapel is free** (shown until `chapel:6`):
- Smoke rising out of the ruins, the chimneys and the cellar door.
- Embers glowing in some of the ruins.
- Ash smoking at the chapel's threshold.
- The old cracked bell lying at the foot of the tower.

**After** (shown once `chapel:6` is set):
- Green coming up through the ash: grass, fireweed and daisies round the churchyard and through the quarter.
- Bellfounder Tirzah's new bell, hung on a fresh oak frame at the top of the old tower.
- The dove banner over the altar, once Brother Hadad has it back (errand q6c done). It hangs above the wall cross.

**What people say:** Gideon's lines in the chapel now match his story. Hadad, Naomi, Joab, Ard, Eber and the folk at the well have after-lines.

**Still to come:** Gideon's spar at his tomb. Every general is meant to spar, so it waits for a pass over all of them.

A note on rebuilding the world: each run of `build_world.py` lowers a few of Crystalpeak's hillside cells by 0.8 m (their level feeds back into the terrain). Until that's fixed, keep the committed terrain and `crystalpeak.json` unless Crystalpeak itself changed.

## Stormgate, the King's city (chapter 8)

Zak: "the Pinnacle of Luminar, the grandest feature of the kingdom in beauty and elegance and prosperity, but also humility and grace." He asked for:
- the chapel and its courtyard at the highest point (Temple Mount, mixed with Viking and Roman architecture);
- royal and noble housing and the throne room on the tier below;
- a circular fortress city tiered up in a twirl, with a big courtyard on the first floor for parades, meetings and markets;
- the mausoleum, with a balcony behind it over the courtyard for the king to address his people;
- a grand harbour with the navy, walkable boats, and foreign dignitaries sailing in and out.

**The ground:**
- The hill is three full circles on one centre, set up in `plan.TERRACED["Stormgate"]` (`half` 180 makes them full rings). It now has `keep_sea`, which keeps the sea's own ground, and `dig`, which cuts the harbour basin below the Great Gate.
- The Great River now bends west round the hill to the sea.
- The Ashfield road ends at the North Gate; the Shadowmere road leaves from the East Gate.
- Floors: the Lower City at 30 m, the Royal Circle at +14 m, the Temple Mount at +30 m.

**The road twirls up anticlockwise:**
1. In at the Great Gate (south), onto the Grand Courtyard.
2. Round the Lower City by the east to the Royal Stair, under the Royal Arch (Micah 6:8).
3. Round the Royal Circle past the King's Hall (north) to the Temple Stair (west).
4. Up into the Temple court.

**The walls:** they are Hellgate's `CircleWall` in the `royal` style:
- pale limestone, blue tower caps and banners, the Great Gate whole and standing open, the royal arms over it;
- the Temple Wall in honey-gold ashlar;
- `gaps`: at a level gate, room for the other gates' gatehouses; on a retaining wall, an opening in the parapet for the King's Balcony.

**Each tier** (Stormgate.cs, `CapitalPiece`):

| Tier | What's there |
|---|---|
| Temple Mount | The summit paved edge to edge, with a great cross inlaid in the forecourt. The cathedral. The Royal Stoa (two rows of Roman columns under a steep oak-shingled Norse roof) round the south rim, over the city and the sea. The Laver on its twelve oxen (1 Kings 7). Olive trees. The Pinnacle of the Temple (Matthew 4:9). |
| Royal Circle | The King's Hall. Six lords' houses (style `noble`) and the royal guardhouse. The Royal Gardens and the Queen's Garden. On the south arc, the Royal Mausoleum between two gardens of graves, and the King's Balcony behind it. |
| Lower City | The Grand Courtyard, with the Fountain of the Ten, colonnades either side, the market stalls, a herald, and King Ethelred's statue. The Market Hall, the Gilded Gate Inn, the Guildhall, the barracks and training yard, the Royal Stables, and the 25 townhouses along the Ring Street. |
| Harbour | The Harbour Stair down to the Royal Quay. The moles and the Harbour Light. The fleet, with walkable decks. The Envoys' Pier, the shipwrights' slip, the Customs House, warehouses, and Harbourmaster Joanna's house. |

**The pieces in detail:**
- **King's Hall:** the palace and throne room. A timber great hall of tarred oak staves on a stone podium, behind a Roman portico of eight columns with a pediment and the royal arms. It has a steep shingle roof with crossed bargeboards and gilt beasts' heads at the gables. Inside:
  - two ranks of oak pillars carrying the ten village shields;
  - iron wheels of candles, and a crimson runner to the dais;
  - the throne under a blue canopy, with tapestries either side.

  Before the cathedral is free, the Lord Chancellor keeps the hall and the throne is empty; afterwards, King Karl sits on it.
- **Royal Mausoleum:** the browser's temple-tomb. A stepped plinth, a colonnade all round, a pediment, a drum and a dome with a gilt cross. Its bronze doors stand open on the stair down to the royal crypt (the crypt is built next).
- **King's Balcony:** thrown out over the Royal Wall above the courtyard, on corbels. A marble balustrade, a blue canopy on four columns, a cross over it, and royal banners hanging down the wall beneath.
- **Fountain of the Ten:** the ten villages' shields, all the same size (Galatians 3:28).
- **King Ethelred:** the present king's father, in bronze on foot, bareheaded, holding his crown out (Psalm 115:1).
- **The fleet:**
  - the carracks Seraph and Gull at the quay, with gangplanks;
  - the longships Constance and Shield of Hearthvale on the moorings.

**The ship from over the sea** (`LuminarVoyage`):
- She sails in through the harbour mouth to the Envoys' Pier, lies there about five minutes with her envoys on the pier, sails out, and comes back about four minutes later as another realm's ship.
- The four embassies: the Sun of Sheba (1 Kings 10:7), the Wind of Tarshish, the Ophir Queen, and the Dove of Mistral. Each has its own sails, flag and envoy.
- She is already in when you first arrive, and won't leave while you're aboard.

**Chapter 8 runs:**
1. Go to Stormgate.
2. Climb to the cathedral.
3. Ask Sergeant Abner at the mausoleum.
4. Go down the mausoleum's stair into the royal crypt (menu 23).
5. Go up to the nave (menu 24).

### The dressing pass (`StormgateDress.cs`, `CapitalDress`)

This runs after the walls and gates, for a village with the "capital" look.

**One palette:** every Stormgate renderer on a village, town or monastery material is moved onto Stormgate's own. That means pale limestone, lime-white plaster, royal-blue roofs and shutters, and oak. The shared materials are left alone, so the other towns keep their own looks.

**The buildings:**
- **Cathedral:** Crystalpeak's courses, hood-moulds, buttress pinnacles and rose window (MonasteryDress) in Stormgate stone, plus gilt crosses and a blue frieze.
- **Gatehouses:** as tall as the curtain's walk (9 m). Blue caps, banners on their towers, and the royal arms over the arch.
- **Townhouses and the city's own buildings:**
  - quoins and a cornice;
  - a door-case with a little pediment;
  - window boxes in bloom;
  - trade signs on the craftsmen's houses;
  - banners on the Guildhall, the barracks, the stables, the Harbourmaster's house and the lords' houses.
- **Gilded Gate Inn:** a gilt gate on a bracket, lanterns by the door, window boxes.
- **Market Hall:** now a Roman market basilica. Columns all round, a blue roof, and six stalls of the realm's wares (Hearthvale wool, Ironhold iron, Saltmere herring, Dusthaven dates and spice, Crystalpeak glass, flowers), with the merchant inside.
- **Warehouses and the Customs House:** stone, blue doors, crane beams with crates; the Customs House has the royal arms over its door, a customs table and the Collector at it.

**The streets:**
- Iron lamp-posts along the Ring Street and the Royal Way.
- Blue-and-gold banner poles down the Processional Way.
- Four tall flagpoles at the corners of the Grand Courtyard, for the parades.
- A ring of bronze lamps round the Temple court.
- Bollards, lamps, crates and coiled rope along the Royal Quay.

### The royal crypt (menu 23, `StormgateCrypt`)

The Crypt of the Kings, under the Royal Circle. `Tools/dungeons/royalcrypt_plan.py` draws the plan, keeping the browser's puzzles and story (catacomb.js LV[7]); Ruth's tomb is the browser's own (`royal_browser.json`). `royalcrypt.py` turns it into boxes, and `draw_grid_plan.py` draws `royal-crypt-plan.png`.

**The rooms:**
- **The Rotunda of the Founder:** under the mausoleum's dome, where the stair comes down.
- **The Kings' Gallery:** the kings on marble tombs with gilt effigies, their crowns at their feet; blue banners. Its locked door leads down to the storm galleries.
- **The Crypt Hall:** clear its demons and the map alcove opens. The bell-loft is up Lydia's Rope; the great door leads to the Guards' Rest and the stair to the nave.
- **The Guard's Ossuary (west):** shields over the dead. Carry the fallen grave-marker onto the stone plate and the bars over the key lift. Ira's tomb is here, and a walled tomb for the hammer.
- **The People's Catacombs (east):** name plaques on the niches, in the dark (the lantern). The compass is here.
- **The Storm Galleries:** the storm-columns, the Stormbound Warden, the great-key vault, and the stair to Ruth's tomb.

**The storm** (`LuminarStorm`, `LuminarStormRod`):
- Each column's bolt runs straight until a wall, a pier or a tomb stops it.
- Without Ruth's Shield a bolt throws you back, hurt (never killed).
- With the shield raised (hold Guard) it breaks on you, and it goes the way you face, squared to the hall's lines. Face a copper rod in line and it charges.
- Three charged rods open the vault.
- The bolts cut off two pockets of the hall: Uriah is in one, and the guard roll is behind the lightning in the other.

**Ruth's tomb:** the lie is "keep the stones and you have kept the people"; the answer is 1 Peter 2:5. She gives you the shield (tool `shield`).

**Errands:**
- Old Benaiah, at the barracks (q7a): Ira's tomb and his shield.
- Leah the seamstress, at the fountain (q7b): her husband Uriah.
- Sergeant Abner, at the mausoleum (q7c): the guard roll.

### The nave (menu 24, `StormgateSanctum`)

King Karl stands in the nave with the Thunder Lord in him (encounter style 7).

- **A sword won't land:** you will not strike your king. Every parry drives the storm out of him; eight parries free him.
- **His moves:**
  - his sword, two or three cuts (parry each);
  - a volley down his facing, and a ring of bolts every way;
  - the thunderclap, a ring along the floor that no guard turns.
- **Afterwards:** he kneels by the altar (`showOnDefeat`). General Ruth's trial is the two marks of a true church. The Captain's Buckler is the reward (+7 defence, +12 health).

## Shadowmere, the marsh town (chapter 9)

**Getting to the dungeon:**
- Watchman Gideon at the tower sends you to Old Asa at the jetty.
- Asa's punt poles you across to the knights' isle and waits there to bring you back (`PuntFerry` in `Harbour.cs`; the village gives it `ferry=[...]`).
- The barrow door "opens to a bell". Ring the Tide Bell at the knights' watch-bell beside it; the slab rolls aside on the barrow stair (`Barrow` in `Forest.cs`, tool gate `cata8:gate:barrow-door`).

**Errand givers:** these villagers now carry the browser's names, so their errands (q8a to q8c) find them: Old Mordecai at the Knights' Hall, Hannah the reed-cutter (renamed from Dinah) and Brother Ansel on the chapel steps (renamed from Brother Mordecai).

### The barrow (menu 25, `ShadowmereBarrow`)

The Barrow of the Fallen Knights, from the isle down under the black mere to the chapel on the dry rise.
- **Files:** `Tools/dungeons/shadowbarrow_plan.py` draws the plan, keeping the browser's puzzles and story (catacomb.js LV[8]). Samuel's tomb is the browser's own (`shadow_browser.json`). `shadowbarrow.py` turns it into boxes, and `draw_grid_plan.py` draws `shadow-barrow-plan.png` (it now shades water too).
- **Every earlier general's tool has a job:**
  - **Barrow Hall:** the knights on their biers. The sunken barrow holds Sir Gareth (q8a). The banner-loft is under a pulley (rope). Clearing the hall opens the map alcove.
  - **Dark Sepulchre:** behind roots (lantern) and in the dark. The horses' ossuary is bricked up (hammer). Its marker-stone goes on the plate, and the key alcove opens.
  - **Sunken Grave:** crossed on the crook rings (staff). A drift of earth and ash hides a side-grave (horn). The locked door leads down.
  - **Drowned Galleries:** black water, and the General's bell-post turns it (bell; `LuminarTide` "galleries", it starts high).
    - At high water, swim to the far pier and let the rope lift you to the High Ledge: the compass, and the knights' roll (q8c). Tobiah sits on the far shore (q8b).
    - At low water, the Drowned Warden and its demons come up off the floor. Their room-clear lives under the low-water `LuminarFlagShow`, so `LuminarRoomClear.On` now also reads the saved flag.
    - The vault of the great key sits behind the knights' seal (Samuel's horn of oil, tool `oil`).
  - **Chamber of the Light-shaft:** the noon light, a fallen pier, a mirror on its stand, the empty bracket (Josiah's mirror) and the sun-disc. Lighting the disc opens the stair down to Samuel's tomb.
  - **The way out:** the great door, then the Brothers' Way past a storm-column turned on it (Ruth's shield), then the Brothers' Rest and the stair to the nave.
- **Samuel's tomb:** the lie is "There are no devils"; Ephesians 6:12 answers it. He gives Samuel's Horn of Oil.

Checked here (not in Unity):
- With every door open, the walk check reaches all 20 points; with doors shut, only the hall and the sunken grave.
- Without the staff vault, the far side of the sunken grave is out of reach.
- The leak check found no leaks.

### The nave (menu 26, `ShadowmereSanctum`)

The Dark Paladin is a knight in black plate in your shape (encounter style 8, `LuminarChapelEncounter.Paladin.cs`).
- **Its reflections:** one, then two, then three stand round you, placed as if the nave were turned about you.
  - A reflection's blow is cold air, but striking one shatters it, and the real one hits you; the reflection forms again 4 s later.
  - The knight's swing checks the reflections first (`LuminarKnight.ResolveSwing`).
- **Telling the real one:** only it casts a shadow, and every 9 s (7 s in phase 3) a light falls on it from the roof. You can't lock on to it (`NoFocus`).
- **Its moves:** sword combos of 2 or 3 cuts (parry them), a lunge from range (roll), and now and then it flickers into a reflection's place.
- **Afterwards:** General Samuel's trial asks what Scripture teaches about demons. Samuel's Bow is the reward, a new Bow row on the gear page (+5 attack, +10 health).

## Hellgate's ossuary (chapter 10)

**Getting there:**
- Captain Joab at the Outer Gate sends you to Brother Jude at the hospice.
- The pilgrims' ossuary stands just inside the Great Gate, in the First Circle. In `hellgate.py` it is a `vault` with `style="ossuary"`, and `PilgrimOssuary` builds it.
- Its door is sealed with a great stone and an iron ring. Hook the Shepherd's Staff through the ring and the stone drags clear (tool gate `cata9:gate:ossuary-door`).

### The ossuary (menu 27, `HellgateOssuary`)

The Ossuary of the Pilgrims: ten thousand pilgrims, shelf over shelf.
- **Files:** `Tools/dungeons/hellossuary_plan.py` draws the plan, keeping the browser's puzzles and story (catacomb.js LV[9], `hellgate_browser.json`). `hellossuary.py` turns it into boxes; the cistern's water may give its own low level (`lo`). `draw_grid_plan.py` draws `hell-ossuary-plan.png`.
- **Every tool has a job:**
  - **Pilgrims' Hall:** tombs with a shell and a staff on each. Eli of Saltmere is here (q9a). The bell-loft is under a pulley (rope). Clearing the hall opens the map alcove.
    - A walled tomb (hammer).
    - A reliquary sealed with a stone that wants anointing (Samuel's oil, gate 8).
  - **Little Crypt:** behind roots (lantern), in the dark. The book of names is here (q9c).
  - **Chasm of the Fire:** crossed on the crook rings (staff). Set the ossuary-stone on the plate to open the key's alcove.
  - **Void Galleries:** three storm-columns (Ruth's shield).
    - Sergeant Ira waits behind the first bolt (q9b).
    - Three copper rods open the side room (gate 7).
    - The Void Warden: clearing the galleries opens the light-shaft (gate 5).
    - The sealed vault opens to Michael's trumpet (gate 4, tool `trumpet`).
  - **Cistern:** a sunken basin. Ring the Tide Bell at the bell-post (`LuminarTide` "cistern"); at low water the compass on the floor can be reached, and a ladder climbs out.
  - **Chamber of the Light-shaft:** a mirror, the empty bracket (Josiah's mirror) and the disc (gate 6). A drift of ash hides a niche (horn).
  - **The way out:** the great door, then the Long Stair up through the mountain to the Brothers' Watch.
- **Michael's tomb:** the lie is "There is nothing after"; 1 Thessalonians 4:16 answers it. He gives Michael's Trumpet.

Checked here (not in Unity):
- With every door open, the walk check reaches all 20 points.
- The leak check found no leaks.

### The nave (menu 28, `HellgateSanctum`)

The Void Champion (encounter style 9, `LuminarChapelEncounter.Void.cs`).
- **Hope:** while you haven't struck it for 3 s, your health drains slowly (never below 1). Every blow that lands gives 2.5% back.
- **The voids:** pools in the floor. Standing in one stops the drain, but the Champion mends 1.5% a second.
- **Its moves:** blade combos (parry them); the silence, a ring that rolls along the floor (jump it); a fan of slow dark orbs.
- **Afterwards:** General Michael's trial asks what the Christian hope of resurrection is. Michael's Armour is the reward: the armour slot becomes +14 defence, +20 health in all.

## The finale: Abaddon in Hellgate's throne hall (menu 30, `HellgateThroneHall`)

The bronze doors between the colossal kings open only once all ten chapels are free. `LuminarAllChapels` sets `chapels:all`, and the world's `ThroneHall` swaps the shut doors for open ones with the way in. The plan image is `Tools/dungeons/throne-hall-plan.png`.

- **The Hall of the Ten:** a lamp burns for every general you freed, each with a plaque of their doctrine, their verse, and the tool they gave you. Two colossal kings stand at its head.
- **The throne room:** the browser's finale arena (`pastimes.json` finale: 27 × 21 tiles at 1.5 m), with the dais and throne, eight broken pillars and veins of old fire. The chasm lies under the floor.
  - The floor gives way at each phase: the browser's break tiles, each widened to a small cross of tiles.
  - A fall costs health and puts you back on solid ground.
- **Abaddon** (encounter style 10, `LuminarChapelEncounter.Abaddon.cs`) fights in three phases, each with its own look: the Deceiver (crowned), the Destroyer (horns), and the Desperate (wings torn wide).
  - **His moves:** volley, spread, charge, slam (jump its ring), and SHIELD (three shades; nothing touches him until they are destroyed).
  - **The browser's rules, kept:**
    - Crowding him through a wind-up costs you a piercing nova.
    - No blow takes more than 8% of him, and only a third of that while he winds up; landed blows are at least 0.3 s apart.
    - From phase 2 the shadow creeps in from the walls, and it hurts to stand in.
    - He rages under 15%.
- **Afterwards:** he dissolves in a shaft of light. Sir Aldric, chained at the throne's foot, is free. His question ("Whose doing is this?" Psalm 118:23) gives the blessing (`chapel:10`).
- **King Karl's grant:** back in Stormgate's King's Hall, King Karl gives the royal grant: the Homestead's key (`homestead:key`) and 500 gold. Story chapter 11 walks you through it.

## The generals held on the walls (`LuminarGeneralFall`)

From the 2D game (Dec 24): "the bodies of the generals on display, whether hanging up by chains or vines, frozen to the wall. When you beat the boss chains break, ice melts, vines wither and snap, dropping the lifeless body to the floor, which then illuminates and becomes alive again."

- **Every nave:** the general hangs grey and still over the altar. Hearthvale's sanctum now does this too: Aiden is bound by the scroll-straps of his own books.
- **When the guardian falls:** the binding strains and comes apart in two goes, then the body drops in front of the altar and lies still. The light comes down, the colour comes back, he kneels and stands, and the freed general takes his place. The timings are the 2D game's: 5.6 s in all.
- **How each binding breaks, by its name:** ice and frost melt (Lydia is now frozen to the wall in a block of ice); roots, vines, nets and straps wither and drop; chains snap and fall.

## Gear, shops, smiths and inns (`LuminarGear`, `LuminarShop`)

The browser game's shop, smith and inn rules and prices (`systems.json`: EQUIP, SHOP_ITEMS, POTIONS), exported by `Tools/story/export_gear.py` to `Resources/Story/gear.json`.

- **Gear in slots:** weapon, shield, helm, armour, legs, hands, cloak, ring and bow. One piece is worn in each.
  - Owned and worn pieces are kept in the story's flags (`own:<id>`, `wear:<slot>=<id>`). What the knight carries (bread, greater draughts, elixirs) is a new `items` list in the save.
  - Attack, defence, health and crit come from the level, the worn gear and the skills.
  - A new piece goes on at once if it is better than what is worn.
  - On the menu's Gear page, click a piece you own to put it on.
- **The generals' gifts are gear now,** with the same numbers as before: Aiden's blade, Gideon's sword, Ruth's buckler, Miriam's and Michael's armour, Deborah's helm, Caleb's gauntlets, Josiah's cloak, Lydia's ring and Samuel's bow.
  - An earlier save's `gear:` flags become them (`LuminarGear.Migrate`), so nothing is lost.
  - One piece per slot means Gideon's sword replaces Aiden's blade, and Michael's armour replaces Miriam's, which matches what the totals already did.
- **The keepers:** speak to one and the shop opens over the game. `Keepers` in `Village.cs` lists who keeps what.
  - **Every inn's keeper:** a bed until dawn, morning or evening (full health, and the game saves), plus draughts and bread.
  - **The general stores** (Stormgate's Market Hall, the Mistmarket, Thornwood's Woodcutter's Trade): draughts, greater draughts, elixirs, bread, leather and the short sword.
  - **The forges** (Ironhold's Great Forge, Ashfield's Emberforge): swords, the war hammer, leather, mail, and the kite shield.
    - Plate, the tower shield and the greatsword come in once Crystalpeak is free. The browser game finds those in chests, so their prices are new.
  - Ash-Mary in Hellgate still sells her draughts through her talk.
- **Not yet:** the gear doesn't change how the knight looks. KLK's light and heavy weapons and their specials (Holy Slash, Earthshaker…) are kept in the data for the combat revamp. The 3D game's town armour sets and skill-tree sets, the tonics, the stylist and Reuben are still to come.

## The surf: four breaks to paddle out at (`LuminarSurf`, `LuminarSurfRules`, `LuminarSurfShores`, menu 33)

(Two more, Elim Point and the Outer Bank, are out at sea and reached by ship: see the southern sea. With them the Surfer's Road has 36 stars; 30 earn the Rolling Swell sail.)

A surf sim, after TransWorld Surf and the Kelly Slater games, built in stages. **Stage 1:** real sets rolling in,
free paddling, catching waves, four breaks. **Stage 2:** the board (rails, pumping, floaters, sections). **Stage 3:** the trick list
and the special meter. **Stage 4:** the contests.

Rebuild **menu 33** (the scene `SurfBreaks`) and **menu 6** (the world: the surfers and their beaches; the world files were
regenerated for the three new beach landmarks).

| Break | Where | Surfer | The wave |
|---|---|---|---|
| Thornwood Rivermouth | the south coast where Thornwood's river meets the sea | Ezra the river-boy | sandbar peaks, lefts and rights, small and forgiving; the purse is 0.6× |
| Saltmere Point | off the Gull Head | Surfer Zeb, on the Long Pier | a long left, hollow on the bigger sets; 1× |
| Sunfall Reef | the atoll's south pass | Kai of Sunfall | a fast, hollow right over coral; 1.5× |
| Mistral Bluffs | under Mistral Isle's south cliffs | Old Bran of the Bluffs | the big-wave point: huge drops, long walls, long paddles; 1.8× |

(The isles have no boat yet: T reaches them for now.)

- **Sets** roll in from the open sea: three to five waves ten or so seconds apart, the third the biggest, then a lull.
  Each swell rises as it nears the break, stands up at its peak and peels along the line while it rolls toward the beach.
- **Just surf, or a scored session:** the surfer offers both. Just surf has no score, no clock and no end (hold STALL to
  come in; no gold either). A scored session is five waves, with the tiers and purses below.
- **Either way:** a wave breaks at its peak and runs off both ways (`Wave.Flip` swaps the two shoulders). The screen says which
  side's best: longer, steeper, the barrels. The other is quicker to close, about half as long and seldom hollow. Push the
  stick left or right while taking off to choose (a thumb still held over from paddling doesn't count: let go, then push).
- **Jump and speed:** once he's up, RIDE is JUMP. Hold it and he crouches, picking up speed (most of it going down the face, for
  about a second and a half); let go and he jumps: high on the face an air, low down a hop. In the air it spins. Speed also
  comes from dropping down the face and staying near the curl; climbing, hard turns and STALL use it up.
- **Turning round:** he goes one way about a turn and sticks to it, and a cutback rebounds off the foam by itself. At the lip
  he turns back down; hold up by the curl to float it. In the line-up the camera always looks out to sea.
- **Sections** go over in about half a second and carry the curl along, never a jump.
- **The wave's shape:** `SteepAt` blends a soft slope into a hollow quarter-round wall, by break (`steep`), by wave (`st`) and
  by how near the curl you are; it breathes as the wave runs. Every face is sized against the knight (1.8 m, `LuminarSurfRules.Knight`):
  about 1-2.5 of him at Thornwood (7-14 ft), 2-4 at Saltmere (11-23), 2.5-4.5 at Sunfall (13-26) and 4-7 at Mistral (22-43). Bigger and steeper means faster, and a longer climb. Hollow waves throw their lip in stretches of about
  nine seconds.
- **The barrel (Dec 25, from reading up on real ones and on how the pro-surfer games steer them):** pull the stick back by an open
  lip (or hold STALL) and it comes over you. Inside: back sits you deeper (more points a second), down the line or JUMP drives
  you out, up and down shift you on the face, hands off you drift slowly toward the light. The foam ball chases behind. She
  pinches shut in about a second ("SHE'S CLOSING"), then the barrel spits: mist out of the mouth and you with it, clear of the
  lip onto the open face (`exitT`). Full points, or half if you were still digging in when she shut. The lip hangs open and no
  section throws until you're out, and the camera follows you through the mouth before it swings away.
- **The surfer is the hero:** the same knight as everywhere (`SurfHero`: `hero.bytes`, no sword, staff or shield). The web test wears
  him too, slimmed to 21,000 triangles by `Tools/art/knight_web.py` (`Web/surf/knight.js`); run it again if the knight changes.
- **Long ones:** a quarter of Thornwood's waves, a third of Sunfall's and nearly half of Saltmere's and Mistral's run about 60%
  longer, along a longer wall, and stay further out while they do. The screen says "a long one" when it's offered. (Saltmere's
  pier moved to the left, clear of the rights.)
- **Too far ahead, and the foam:** out ahead the shoulder goes flat and holds him to the wave's pace (about 28 m on at most); the
  tip says to turn back, and on a hollow wave the lip waits open for him. Pulling back with STALL held slots him in. He's never
  left sitting in the whitewater: half a second and it carries him out in front.
- **Dropping back to the curl:** the broken wave rolls down gradually behind the curl (`Slump`, longer the taller it is) and stays
  nearly half its height, and the camera swings round in front of the wave, so you see him, the curl and the white water.
- **Boards (Dec 25):** talk to any surfer and "Choose a board" (`LuminarBoardShack`; the web test has "Your board" on its menu,
  with the knight standing by it on the sand). Five shapes, ten colours for the board and ten for the design, ten designs drawn by
  formula (`LuminarSurfBoards`, the same numbers as `Web/surf/boards.js`). Kept in the save as `surf:board:...`. Two designs are
  earned: Dragon Scales (slay the Barrel Dragon, `surf:dragon`) and the Champion's Shield (win any Final).

  | Board | Small / big waves | Turns | Airs | Nose rides | Take-off |
  |---|---|---|---|---|---|
  | The Pilgrim, 7'6" all-rounder | 1 / 1 | 1 | 1 | 1 | 1 |
  | The Squire, 6'2" shortboard | 0.96 / 1 | 1.2 | 1.15 | 0.7 | 0.9 |
  | Loaves & Fish, 5'8" fish | 1.18 / 0.88 | 1.1 | 1.05 | 0.8 | 1 |
  | The Jonah, 9'4" longboard | 1.08 / 0.92 | 0.78 | 0.82 | 1.8 | 1.6 |
  | The Goliath, 9'8" gun | 0.84 / 1.2 | 0.86 | 0.95 | 1 | 1.2 |
- **Camera and take-off (Dec 25):** the camera is on a critically damped spring that rides along at his speed (`Spring`, `Camera` in
  `LuminarSurf`; `spring`, `cameraTick` on the web), and holds nearly square on until he's picked a side (`R.chose`). The wave opens
  gently (`Run`), so there are about 1.6 s after it breaks to go the other way. Waiting for a rider, the lip heaves (`LipClock`); it
  used to freeze. Lefts and rights are named as surfers do, facing the beach: `dir` +1 (right on screen) is a left (`GoingName`).
- **The Surfer's Road (Dec 25), the career:** five goals at each break and its contest, a star each (24), in any kind of session;
  ranks from Page of the Beach to Legend of the Four Breaks; 4, 9 and 15 stars open the board designs Ichthys, Tongues of Fire and
  The Crown, and all 24 the King's Guard wetsuit. `LuminarSurfRoad` (`Web/surf/road.js`): flags `surf:goal:<break>:<key>`,
  `surf:road:<stars>`. Shown while he waits for a wave, and in the surfer's "Your prizes".
- **Giants (Dec 25):** a big wave is a bigger place to surf (`Giant`, 0..1): its face is as far to cross as it looks, he goes up to
  50 mph down it, there's more room out on the shoulder, and the camera stands further back.
- **Sky and water (Dec 25):** each break has its hour (`LuminarSurfSky`, `Web/surf/sky.js`: morning, bright day, sunset, storm). The
  water's own shader is `Luminar/Surf Water` (sky, sun-glitter, lacy foam); if it can't run, the plain materials stay. His shadow
  lies on the wave (`Shadow`), and the water blows up where the lip lands (`LipSplash`).
- **A live wave (Dec 25):** while he rides, the water runs up the face and over the lip (`flow`), his wake with it; hands off he draws
  easy lines. More than 17 m ahead of the curl for 2.6 s loses the wave, STALL on an open face for 2.8 s stalls out, and digging in
  as the barrel shuts wipes him out; each is warned first (`farT`, `slowT`, SHE'S CLOSING).
- **Sound (Dec 25):** all our own, made from scratch by `python3 Tools/audio/songs.py` (`band.c` is the instruments, `songs.py` the
  tunes as notes and the sea): six tunes for lute, recorder, shawm, hurdy-gurdy and drums (surf, punk, reggae, rock, ska, and a
  quiet one), the sea's loops and the splashes. `LuminarSurfSound` mixes them from what the game's doing (`Web/surf/sound.js` is the
  same mix); the music goes far off while he waits, and under with him when he falls. N: next tune, M: music on or off.
- **The feel (Dec 25), learned from watching the classic surf games:** he stays near the middle of a nearly square-on shot (the camera
  is told his climbing and dropping speed too); the board draws a wake on the face and throws a lacy fan off a hard turn (`Wake`);
  streaks run round the barrel (`Water`). Zak's aim: every mini-game good enough to stand as a game of its own.
- **Signature moves (Dec 25):** every board has its own, for the whole special bar (a full one comes about once in two or three waves), on one button (web: the gold button or F; Unity:
  F or pad RB): the Pilgrim's Prayer, the Accolade (Squire), the Miraculous Catch (Loaves & Fish), the Great Fish (Jonah) and the
  Giant Falls (Goliath). Rules: `Sigs`/`SigGo`/`SigTick` in `LuminarSurfRules.cs` (`SIGS` in `rules.js`); the poses are `surfMove` in
  `LuminarRig`; the whale, the shoal and the splash are `Creatures` in `LuminarSurf`. He can't fall during one, and no section throws.
- **Prizes (Dec 25):** win a break's Final and its wetsuit and trophy are yours; all four win the Dragon Slayer suit and the Golden
  Barrel; ten Barrel Dragons win the Dragon's Fang. In Unity talk to any surfer, "Your prizes" (`LuminarSurfPrizes`: the suit is
  kept as `surf:suit:<key>`, dragons as `surf:slain:<n>`). The suits are his own body cut into printed panels
  (`Tools/art/knight_suit.py`: `Art/Knight/suit.bytes` and `Web/surf/suit.js`), so a new suit is six colours. The web test also has
  **his house**: suits to try on, a rack for three boards, the mantel of trophies, and his colours for the rug and banner. In
  Unity they stand on the trophy shelf in the Homestead's house (`LuminarPrizeShelf`).
- **⚔ Slaying the Barrel Dragon** (Zak's): enter a barrel with the special at least half full and he turns to face the wall,
  draws his sword and drags the blade through it, water and gold sparks flying (the web test also leaves a bright cut in the
  wave). It costs nothing from the meter; making it out is worth 130 plus 60 a second.
- **Smooth (Dec 25):** while you're on a wave the others lie down (`hush`), so nothing rolls through your ride. Whatever the
  rules move him all at once (a section, an air, foam carrying him out) glides over about a third of a second (`Glide`).
  The open face runs further ahead (about 28 m), and waves break further out from the beach.
- **How it's drawn:** a plain grid for the sea; the three nearest swells wear a finer skin plus a two-sided lip, all coloured
  through one small palette texture (U foam, V deep water to sunlit lip). From inside the barrel the camera looks out of the mouth.
- **The stick:** how far you push is how hard he leans, eased in; a nudge draws a long line. `LuminarSurf.stick` (0.7 mellow,
  1 smooth, 1.4 sharp) sets how quickly the board answers; the web test has it on the menu.
- **Catching a wave (made easy and calm, Dec 24):** left alone you drift to the right spot. When a swell's yours the screen
  says "This one's yours — tap RIDE" (Space, left mouse, pad Ⓐ): one tap, and he turns, paddles, slides to the peak and
  stands up. A second tap in the green is a bonus for a cleaner drop, never a fail. Miss it and it rolls under you; another
  is about seven seconds away. The stick still paddles you about, whitewater only rocks you, STALL lets a wave go, and
  holding STALL ends the session. After a ride a soft fade brings you back out to the line-up.
- **Cruising:** hands off the stick, he trims along the face just ahead of the curl. Steering, the wave gives a push when the
  curl's about to catch you. Landings finish the last of a spin, floaters come down by themselves, a caught rail is only a
  wobble, and a section that catches you carries you through (in a contest it costs the combo). You can still fall: turn
  back into the whitewater, land a flip unfinished, or stay on the nose too long.
- **The board (stage 2):** the stick asks for a heading and your weight leans the board onto its rail; the rail carves the
  turn, tighter the faster you go, and a hard carve scrubs speed (with spray off the tail). Lean it right over at a crawl and
  the rail catches: a wobble. Holding JUMP on the way down picks up speed. Up at the lip near the curl, holding up, you **float** along the breaking lip:
  steer down to land the FLOATER (hang on and he comes down by himself).
- **Tricks (stage 3):** two more buttons, **GRAB** (E, pad Ⓧ) and **TRICK** (Q, pad Ⓨ), with the stick (up = toward the wave,
  right = down the line):

  | Where | Button | Neutral | Up | Down | Down the line | Back |
  |---|---|---|---|---|---|---|
  | In the air | GRAB (hold for more) | Tail grab | Indy | Stalefish | Mute | Lien |
  | In the air (press early) | TRICK | Kick flip | Alley-oop | Rodeo flip | Superman | Frontside flip |
  | At the lip, by the curl | TRICK | Off the lip | Fins-free snap | Reentry | Lip slash | Tail slide |

  RIDE still spins 180° in the air. A flip must finish before you land or you bail. On the face, **hold TRICK** to walk to
  the nose (Hang five, Hang ten; too long and you nose-dive); **GRAB** in a hard carve is a Rail grab; GRAB in the barrel
  grabs the rail (the barrel scores 1.3×).
- **The special meter** (gold, on the right) fills with every trick and empties when you wipe out. Full, press **GRAB and
  TRICK together** for a signature move: in the air **✝ ON WINGS OF EAGLES** (he soars, a 720, always lands), in or by the
  barrel **✝ THE RED SEA PARTS** (the lip holds open, the barrel scores double, it can't close on you), anywhere else on
  the face **✝ WALKING ON WATER** (three seconds walking the face, fast, out of the whitewater's reach).
- **Repeats** are counted by name now: an Indy then a Mute is two tricks at full points; two Indies is not.
- **Bigger waves score more:** every banked combo is scaled by the break (Thornwood ×0.65, Saltmere ×1, Sunfall ×1.15,
  Mistral ×1.35), and the tiers went up for the bigger trick list: Bronze 1000, Silver 3500, Golden Barrel 11000, the Narrow Way 25000.
- **The contests (stage 4):** each break's surfer offers a free surf or the contest: **Round 1, the Semifinal, the Final**.
  A heat is four surfers and five minutes; ride as many waves as you like. Five judges mark each of your waves 0–10 from its
  points (the top and bottom marks are dropped; the call shows all five), and your **best two** count. The top two go through
  to the next round; win the Final to become **champion of the break** (a journal entry, and the break's own surfer waits for
  you in the Final). The rivals paddle out, sit in the lineup, take waves from the same sets and ride them; their marks
  depend on the break (Thornwood's around 3.5–4, Mistral's 5–5.6) and rise half a point a round. If you and a rival both go
  for a wave he pulls back; drop in on a rival already riding and it's **interference**: your second-best wave counts half.
  Purse: 150 / 80 / 40 / 15 gold for 1st to 4th, times the break's purse and the round. Flags: `surf:round:<break>:1|2`
  (reached the Semifinal / Final), `surf:champ:<break>`.
- **Sections:** now and then a stretch of wave ahead throws all at once ("SECTION AHEAD!", a moment's warning). Be past its
  end (OUTRAN THE SECTION), or up on the lip (FLOAT THE SECTION); anywhere else you ride through the whitewater. Thornwood's sandbars
  and Mistral's walls throw the most; Sunfall's reef the fewest.
- **Riding** is otherwise as before: the stick points the board (down the line is toward the shoulder on screen, so to the left on a
  left), drop, climb, snap, cutback, air (RIDE spins, hold STALL grabs), hold STALL to slow into the barrel. Mix your moves:
  the same move again in one combo scores a third as much each time, and the multiplier counts different moves (4 kinds ×2, 7 ×3, 8 or more ×5, of drop, bottom turn, snap, cutback, floater, air, landing, barrel, section).
- **A session** is five waves ridden, or eight minutes. Tiers: Driftwood, Bronze Conch 1000, Silver Curl 3500, Golden Barrel 11000
  (+1 skill point, once), The Narrow Way 25000 (+1 skill point, once); gold is the tier's purse times the break's.
- Flags: `surf:best:<break>:<score>`, `surf:tier:<break>:<n>`, `sp:surf:golden`, `sp:surf:narrow` (any `sp:` flag adds a skill point).
- `Tools/story/surf_odds_check.cs` plays every break and heat with five simple players. They catch every wave they go for; hands off they never fall but score little;
  jumping and tricks are what reach Gold and the Narrow Way. Untested in Unity.

## The steeplechase: the King's Tourney, four courses (`LuminarRace`, `LuminarRaceRules`, menu 32)

The browser's race.js, remade to be winnable. In the browser, the rivals on the Royal Park ran at or above your top speed, so only a near-perfect rider ever won. There are four courses in one scene: each town's horse-master sends you out, and the grounds are laid for that course when the scene wakes. See `Tools/dungeons/racecourses.png`.

| Course | Horse-master | Laps | Fences | Race |
|---|---|---|---|---|
| **The Hearthvale Steeplechase**: meadows and apple orchards | Seth the horse-breeder, by the barn | 2 × 510 m | 7 (hedges, rails, a ditch, the water twice) | A friendly field. |
| **The Ironhold Moor Chase**: the high moor | Horsemaster Joab, outside the East Gate | 3 × 371 m | 5 (old stone walls, a ditch, rails) | |
| **The Dusthaven Sand Mile**: the dunes | Zerah the horse-dealer, outside the Caravan Gate | 2 × 498 m | 6 (brush fences, the oasis water twice, a ditch) | |
| **The Royal Park**: under Stormgate's walls | the Stablemaster, in front of the Royal Stables | 3 × 387 m | 5 | The Novice Plate, then the King's Cup. |

**What's laid for each course** (all from the rules' own line, so what you ride is what is scored):

- The turf (wound per segment so the tight bends don't tear), its white rails, the fences and wings, the take-off lines and the finish.
- The ponds, and the trees of that country: oak, apple and birch; fir and gorse; palm, cactus and scrub; or topiary and banners.
- The town on the skyline: Hearthvale's cottages and mill, Ironhold's keep and smelter, Dusthaven's domes, or Stormgate's walls and cathedral.
- The grandstand at the finish (the King's box at the Royal Park), with the Clerk of the Course, the gate home and the arrival beside it.

**Riding:**

- **Lane:** A / D or the stick picks your lane; the horse follows the turf itself.
- **Urge:** Space, left click or A, once a stride, on the beat. Urging costs breath. Ease off and it comes back, faster when drafting.
- **Jump:** Shift, right click or B, as you cross the white line before each fence.
- **Mounts:** Tempest, Ember, Psalm and Raven, or your companion at its final form. Best times are kept per course.

**Prizes:**

- Purses: Hearthvale 50/25/12 gold, Ironhold 90/45/22, Dusthaven 140/70/35, the Novice Plate 80/40/20 and the King's Cup 250/140/75, plus XP.
- **Seraph's Pet Barding:** break the Royal Park's course record (1:06.00) in either race and the King gives it to you (`barding:seraph`). It is a caparison of white edged in gold for your companion's final form, with two little wings at the saddle (the Great Dove keeps her own). Put it on or take it off on the Companion page (`barding:wear`).

**Checked by riding it out with model riders** (`Tools/story/race_odds_check.cs`). Each cell is how often that rider wins; the range depends on the horse:

| Course | First-timer | Getting the hang of it | Good |
|---|---|---|---|
| Hearthvale | 86–96% | — | — |
| Ironhold | 19–45% | 82–97% | — |
| Dusthaven | about 5–30% | 73–93% | nearly always |
| The King's Cup | — | 9–33% | 40–81% |

**Rebuild:** menu 32 builds the racecourse scene; menu 6 puts the four horse-masters in their towns.

## The joust: Stormgate's lists (`LuminarJoust`, `LuminarJoustRules`, menu 31)

Zak: in the browser game the joust was near impossible to win. This one is built to be winnable, fairly. The browser's version had three problems:

- The aim drifted on its own.
- A blow that wasn't both perfectly timed and dead centre did little.
- The foe hit for a fixed amount every pass whatever you did.

**Getting there:** Dame Elspeth, the Marshal of the Lists, at the Training Yard in Stormgate's Lower City, sends you out to the tiltyard. The tiltyard is its own scene:

- A sanded run with the striped tilt down the middle.
- Stands three tiers high either side, full of the city in its colours, who cheer the good blows.
- The royal box under its blue and gold canopy, the four pavilions, banners, and the quintain on its post.

The herald by the near pavilion takes your challenge. The gate behind him goes back to Elspeth.

**A pass** (the same rules play on a phone in `Web/joust`):

- **Spur:** while the horses gather, a ring closes on the beat. Space (A) on it, and your horse runs faster: a harder blow.
- **Guard:** as he comes on, a red mark by his lance shows where it's aimed: high, level or low. W and S (left stick) put your shield there and it glances off. Cordelia and the Champion change their minds.
- **Lance:** hold the left mouse button (RT) to lower it, bring the ring onto his shield (mouse, or right stick), and let go as you meet, when the ring turns gold. Hold on and it still lands, only weaker.
- The world slows as they close, and the camera goes out to the side to see the blow.

**Scoring** (`LuminarJoustRules`, pure C#, and `Web/joust/rules.js`; they agree to six decimals):

- A blow's strength is where it struck × when you drove it × how fast you rode. It earns 1, 2 or 3 points (3: the lance shatters).
- It also shakes him in the saddle (the bars). Shake him right out and he's in the sand: the bout is yours at once. There's no hidden luck in it.
- Three passes; the most points wins, with more passes if level (up to six).
- From Percival on, the helm can be struck too: a smaller mark, a harder blow.

**Opponents:** the quintain (practice), Squire Bartholomew, Ser Percival, Dame Cordelia and the Grand Champion, each opened by beating the one before. Rewards: 20/40/70/150 gold and 30/50/70/120 XP the first time, a third of that after. Beating the Champion makes you **Champion of the Lists** (`joust:champion`).

**The career:** three stars each (win; put them in the sand; win breaking two lances), twelve in all, with ranks, four lances (ash, pine, oak, the Champion's) and six sets of colours for you and your horse. Flags: `joust:beat:<n>`, `joust:star:<n>:<0..2>`, `joust:lance=<i>`, `joust:cloth=<i>`.

**What it's made of:** the horses are Quaternius's (CC0) in a caparison made by `Tools/art/horse.py` (`LuminarCharger`). The march "Lances at Noon", the crowd, hooves and lances are made by `Tools/audio/joust.py` (`LuminarJoustSound`). Rebuild menu 31: the run is longer now.

**Checked by playing it out** 2,500 times per opponent with model players (percentage won):

| Player | Bartholomew | Percival | Cordelia | Champion |
|---|---|---|---|---|
| A first-timer | 83% | 32% | 21% | 7% |
| Getting the hang of it | 99% | 91% | 80% | 59% |
| Good | 100% | 100% | 99% | 97% |

An expert puts the Champion in the sand two times in three.

**Rebuild:** menu 31 builds the lists; menu 6 puts Dame Elspeth in the Training Yard.

## The sword duel: the ring at Stormgate's lists (`LuminarDuel`, `LuminarDuelRules`, menu 31)

One against one, on foot, blunted swords, best of three falls. The ring is west of the pavilions in the lists scene; Godric, the Master-at-Arms, stands at its gate. The same rules play on a phone in `Web/duel` (the two agree to six decimals over 200 bouts).

**Everything goes by three lines:** high, level and low.

- **Cut:** press the left mouse button and flick up, across or down (or the arrow keys, or the right stick). If his shield is on that line it's turned, and he may answer quickly; if not, it lands, and up to three flow together, the third the hardest.
- **Guard:** hold W (high), A or D (level) or S (low), or the left stick that way.
- **Parry:** press the guard (or move it) in the last 0.26 s, when the mark over his head turns gold. He's thrown wide open. A shield already held there only blocks.
- **Step back:** Space (A). The only answer to a crushing blow (the red mark), which leaves him off balance.
- **Breath:** the blue bar. Cuts, blocks and steps spend it; without it your cuts are slow and soft. His runs out too.

**Opponents:** Godric (practice, one lesson at a time), Squire Aldous (cautious), Brannoc the Red (wild, soon out of breath), Lady Isolde (feints: her line changes part way) and Ser Lionel, the King's Champion. Rewards: 20/40/70/150 gold and 30/50/70/120 XP the first time, a third after. Beating Ser Lionel sets `duel:champion`.

**The career:** three stars each (win; win without losing a fall; win with five parries), ranks, four swords, and six crests for your shield, in the colours you fly at the joust. Flags: `duel:beat:<n>`, `duel:star:<n>:<0..2>`, `duel:sword=<i>`, `duel:crest=<i>`.

**What it's made of:** `LuminarDuelist` poses each fighter from the rules: planted feet that step when he moves on from them, a shield held on its line, a sword arm carried through each cut (`LuminarRig.Pose.Duel`). "Steel and Courtesy" and the blades are made by `Tools/audio/duel.py` (`LuminarDuelSound`).

**Checked by playing it out** 500 times per opponent with model players (percentage won):

| Player | Aldous | Brannoc | Isolde | Lionel |
|---|---|---|---|---|
| Swinging at anything | 2% | 0% | 0% | 0% |
| A first-timer | 98% | 65% | 6% | 0% |
| Getting the hang of it | 100% | 100% | 87% | 57% |
| Good | 100% | 100% | 100% | 100% |

**Rebuild:** menu 31.

## The melee: the same ring (`LuminarMelee`, `LuminarMeleeRules`, menu 31)

You and two friends against a whole company, all at once, until one side is down. Wynn waits by the ring's gate for a third. The same rules play on a phone in `Web/melee` (identical over 100 battles).

The swordplay is the duel's (`LuminarDuelist` poses everyone). What's new:

- **Your mark:** you face one foe at a time (the yellow bar). E or the right mouse button (X) turns you to another.
- **From behind:** a foe busy with your friend can't see you coming: no block, and half as much damage again.
- **Guarding** turns you to meet whoever is about to strike you, from any side. Two blows never land on you at the same instant, and foes circle round to where you can see them.
- **Rally:** R (Y), once parries, hits and downed foes have filled it. Friends heal, the fallen get up, and foes within 3.4 m reel.
- **Falling:** a friend who's still standing pulls you up, once.

**Companies:** the Barracks Yard (practice), the Apprentices (3), the Red Company (4, with Brannoc), the Violet Order (4, with Isolde), the King's Guard (5, with Ser Lionel). Rewards: 30/60/100/200 gold and 40/70/100/160 XP the first time, a third after. Beating the King's Guard sets `melee:champion`.

**The career:** three stars each (win; without being knocked down; without calling a rally), ranks, four friends to choose two from (Tobin, Wynn, Osric, Brother Anselm) and five banners. You carry the duel's sword and crest. Flags: `melee:beat:<n>`, `melee:star:<n>:<0..2>`, `melee:friendA/friendB=<i>`, `melee:banner=<i>`.

**Checked by playing it out** 150 times per company with model players (percentage won):

| Player | Apprentices | Red Company | Violet Order | King's Guard |
|---|---|---|---|---|
| Swinging at anything | 100% | 0% | 0% | 0% |
| A first-timer | 100% | 54% | 14% | 1% |
| Getting the hang of it | 100% | 93% | 83% | 47% |
| Good | 100% | 100% | 100% | 100% |

"Shoulder to Shoulder" and the rally horn are made by `Tools/audio/melee.py`. **Rebuild:** menu 31.

## The Grand Tournament (`LuminarTourney`, `LuminarTourneyRules`, menu 31)

Eight knights, four days: the joust, the sword, the melee, then the final between the top two before the King, on horse or on foot as you choose. The Lord Steward keeps the table, on the path between the lists and the ring. The same thing plays on a phone in `Web/tourney` (the two agree over 400 tournaments).

- **The field:** Squires Bartholomew and Aldous, Brannoc, Ser Percival, Lady Isolde, Dame Cordelia and Ser Lionel, each riding for a town. Each has a skill on horse and on foot; the cup raises or lowers it, and the opponent is blended from the joust's and the duel's own.
- **Points:** 3 for a win, 1 more for style (unhorsed him, lost no fall, never knocked down); 1 for a good showing in defeat (broke a lance, took a fall, put two down). The others' matches are played out by skill each day.
- **Three cups:** the Townsman's (bronze), the Knights' (silver), the King's (gold), each opened by the one before. 100/250/600 gold and 100/200/400 XP the first time, a third after. The cup itself is given in the ring (`LuminarTourneyCup`) and stands on `LuminarPrizeShelf` at home. Three stars each, nine in all.
- You bring the lance, sword, crest, colours and friends chosen in the other three. `LuminarJoust`, `LuminarDuel` and `LuminarMelee` each have `Enter(knight, opponent, done)` for this.
- A tournament half-ridden stays in the save. Flags: `tourney:now=<...>`, `tourney:cup:<id>`, `tourney:star:<c>:<0..2>`, `tourney:champion`.

**Checked by playing it out** 4,000 times per cup with model players (percentage who win the cup): a first-timer 45/7/0, getting the hang of it 97/84/39, good 100/100/97.

**Rebuild:** menu 31.

`Web/nozoom.js` keeps the phone games from zooming on an iPhone (Safari reads two thumbs as a pinch). Every page in `Web` loads it.

## The Homestead: his to build and farm (`LuminarHomestead`, `LuminarHomesteadRules`, menu 6)

The hidden meadow, once King Karl has given the key (`homestead:key`). A phone version of the same thing, with the same
rules, is `Web/homestead`.

- **Work:** walk up to anything and press E: sow, water, gather, pick, collect, sell at a stand, sit, or go to the house
  (rest till morning, Father's list, a bigger house: cottage, farmhouse, manor).
- **Build:** O anywhere in the meadow (on a pad, from the house). Seen from above: choose from the tray, move, click to set
  down; click a standing thing to pick it up; R turns, X puts it away and gives back what it cost. 57 pieces in six pages.
  Nothing blocks the lane, the water or the old trees.
- **Neighbours matter:** a well waters fields within 14 m; a scarecrow saves the crows' share; bees near blossom make twice
  the honey; a mill makes grain within 30 m worth half as much again; a glasshouse hurries what's near it.
- **A home:** every different thing placed counts, from "A clearing in the woods" to "A little Eden", and opens more to build.
- **Time:** the world's day is eight minutes long while he's home, and its usual length elsewhere; the farm goes on either way.
- **Ties to the rest:** his purse is the farm's; growing wheat gives the wheat Eldan asks for; the stand can put grain by for
  the campfire; the wooden sword from Aldric's cave and the tournament cups can be set out as keepsakes; the pond has fish.
- **Files:** `LuminarHomestead.cs` (the work), `.Build.cs` (building), `.World.cs` (animals, lamps, smoke, the rill),
  `LuminarHomesteadArt.cs` (the models, from `Resources/Homestead/pieces.bytes`, which `Tools/art/homestead.js` writes out of
  the phone version's own `look.js`; `tray.png` is its tray pictures). The rules were checked against `Web/homestead/rules.js`:
  40 farms, 28,000 steps, the same to the coin; and the household's hours. Saved as one flag, `homestead:farm=...`.
- **The household** (`LuminarHomestead.Family.cs`; the people are made by menu 6): Sir Aldric, Lady Elara and Tobias in the
  cottage; Mara, Tobiah and Princess Madison once there's a farmhouse; Squire Matthew or Sir Joshua at the manor one night in
  three; Hal with a barn. By day they're beside what you've built (Father at the field or the smithy, Mother at the hens, the
  twins at the swing), in for supper, by the fire, and to bed. Madison lives here once the story sets `wedding`; until it does she
  comes for the day and goes back before dark. **There is no wedding scene yet**, so nothing sets that flag.
- **The rooms:** six floors (one, two and three), 150 m over the meadow and only there while he's on them. Sleep, sit by the fire,
  read, the trophy shelf (`LuminarPrizeShelf`: surf trophies and tournament cups), supper with the family, a balcony over the fields.
- **The smithy:** open-fronted, to walk into. The anvil opens the forge (next section), a pattern of each kind of weapon hangs on
  the wall, and there's a straw man to strike.
- **One set of plans:** rooms, places, hours and words are `Web/homestead/home.js`, furniture `rooms.js`, the phone's family
  `folk.js` (`Tools/art/folk_web.py`, from people.bytes). After changing any of them run `Tools/art/homestead.js`, which writes
  `home.json` and `pieces.bytes` for Unity.
- **Still to come:** the wedding, and folk about the meadow.

## The skill trees (`LuminarSkills`, the menu's Skills page)

86 skills where there were 30, and every one does something in the fight. Two points come with each level (one before): 58 by level 30,
against 339 to learn it all, so no two knights need be alike. `Web/skills` is the same trees on the phone, with what each would do to his numbers.

- **Three ways**, their ten skills as they were, each now with four side lines of three: Striker (Duelist, Vanguard, Zealous, Giant-Slayer),
  Guardian (Wall, Watchman, Enduring, Strong Tower), Psalmist (Healer, Pilgrim, Lamp, Singer).
- **Master-at-Arms:** a line of five for each weapon he can fight with (sword, longsword, hammer, bow). A line counts only while that weapon
  is in his hand. The other weapons' lines come with their moves.
- **The numbers and words** are `Tools/story/skills_more.json`; `export_skills.py` joins them to the browser's thirty and writes `skills.json`
  for Unity and `Web/skills/tree.js` for the phone. Draft balance. Old saves keep what they'd learned, and have the extra points to spend.
- **What does the most** is level and skills: metal is a small part of a blow (see the Forge).

## The Forge (`Assets/Luminar/Forge`, menus 6 and 34)

Zak's plan and starter code, merged into the working game. Weapons are made from a kind, a material and a style, at the anvil in the
Homestead's smithy, or in a test scene of its own (menu 34: an anvil, a straw man and three demons). A phone version with the same rules
is `Web/homestead`; adding `?forge` to its address starts beside a finished smithy, with its own save.

- **Kinds** (hit / units): Sword 13/2, Longsword 16/3, Spear 14/3, Axe 17/3, Bow 12/2 are the plan's; Hammer 18/4, Mace 15/3 and Bo staff
  12/2 were added after it. All draft numbers, in one table (`LuminarForgeRules.Kinds`, the same as `Web/forge/rules.js`).
- **Materials:** wood x0.60, rusty 0.92, iron 1.00, steel 1.08, light stone 1.16, on the weapon's own hit only; then +3 a level and learned attack.
- **Shapes:** three for each kind (falchion, flamberge, trident, morning star, shepherd's crook...). Shape, guard, wrap and pommel are
  looks alone and free to change.
- **One purse, one bag:** his gold, and materials carried like anything else (`timber`, `scrap_iron`, `iron`, `steel`, `forge_peak`; see
  `gear.json`). He starts with two each of the first three. The stall in the same panel fills again each morning. Light stone is never sold.
- **Saved** as four flags, by id: `forge:own=`, `forge:held=`, `forge:stall=`, `forge:day=`.
- **In a fight** everything but a forged bow can be equipped; that can be made and kept (the bow he hunts with is separate). Choosing another weapon in
  the menu puts the forged one by.
- **Longsword:** both hands, the shield put by. Three cuts in a row (sweep, return, cleave); hold the strike button to raise the blade and let
  go for a great cut, and held to its full, what it strikes reels. The skill Whirlwind (+25% to charged blows) now does something. Guarding
  with it lets more through than a shield (22%, not 10%), and gives a little longer to parry. Roll or guard to let the blade down.
- **Hammer:** both hands. Haymaker (right to left), backswing (up from the left), hammerfall (straight down: what it strikes always reels). The
  first two hit x1.7, the third x3.0, and the three take 2.6 s. Hold the strike button and he raises it; let go for the **earthbreaker**, which
  goes into the ground and strikes everything within reach all round him, x2.2 to x4.9 when held 1.3 s, and at its full they reel. The ground
  cracks, dirt flies, dust runs out as far as the blow is felt, and the view shakes (`LuminarFx.Quake`, `LuminarOrbit.Jolt`). Damage over time
  is level with the longsword's; what the hammer has instead is reeling and room. Whirlwind counts for the earthbreaker too.
- **Axe** (light, one hand, with the shield): chop, backhand, hew (x1, x1, x1.4 in 1.3 s). Held and let go, the **splitter**: he springs up to
  2.2 m, stopping short of the first foe in his way, and brings it down (x1.5 to x3.2, full at 0.8 s, and then they reel).
- **Mace** (heavy, one hand, with the shield): crush, backhand, knell (x1.35, x1.35, x2.2 in 1.9 s). Held, the **doorbreaker** (x1.9 to x4,
  full at 1.05 s, and then they reel). The knell and the doorbreaker go through a guard: a chapel guardian that would brace against a second
  blow too soon after the last takes these all the same. No common demon carries a shield yet.
- **Tap or hold:** a press let go within 0.34 s is a tap, and the next ordinary blow falls; longer, and it is the held one.
- **Sword:** cut, back cut, thrust, all three with the numbers the one cut had. Held, the **whirling cut**: right round him, x1.4 to x2.8.
- **Spear** (both hands): thrust, low thrust, haft sweep (x1.15, x1.15, x1.7 in 1.6 s; the longest reach). Held, the **skewer**: up to 1.6 m
  forward behind the point, x1.5 to x3.4, and everyone in line is struck.
- **Bo staff** (both hands): strike, back strike, lift, crack (x1.05, x1.05, x1, x1.6 in 1.8 s). Held, the **leg sweep**: low and right round
  him, x1.2 to x2.4, and whatever it strikes reels however short the hold.
- **His feet** (`LuminarSwing.Legs`): in every blow the left foot steps out and the right goes back on its toes, both on the ground, and his hips
  come down by as much as that takes.
- **His hands** (`LuminarGrip`): his fists close on the grip and the weapon lies through them, worked out on the hands you see. (Before, it hung
  from the rig's own hand joint, 11 cm below them, and an older model's small gloves were hidden in the gauntlets and showed through: both gone.)
  Where an arm can't reach, the weapon comes to him, so no hand leaves the grip. The bow as well, and the lance,
  sword and shield in the joust, duel and melee (`LuminarGrip.Hold`). On the phone every game shares `Web/forge/hands.js`.
- **Weight** (`LuminarSwing`, from `Web/forge/moves.js`): each kind has a *heft*. A light weapon starts at once, led by the arm, and is back
  soon. A heavy one takes a long pull back and hangs there; hips and shoulders lead and its head trails the hands; it checks on what it
  strikes, carries on past, takes his knees with it, and is slow to return. Each is carried its own way too: sword low and forward, axe at the
  hip, mace up by the shoulder, longsword out before him, hammer across his body.
- **Speeds** sit about where Skyrim's do (sword 1, axe 0.9, mace 0.8, greatsword 0.7, warhammer 0.6). Zak: the axe is the light one-handed
  weapon and the mace the heavy one, so their hits have changed places from the plan: axe 15, mace 17.
- **Power:** each blow multiplies the whole hit, level and skills too, so slow weapons keep pace as he grows. Metal matters less and less:
  light stone is 16% better than iron at level 1 and 2% at level 20. Sword and longsword stay within a few percent from level 6 on.
- **Bought and given weapons** go by the same rule (`ARMS` in `Tools/story/export_gear.py`): Short Sword 0.96, Iron Sword 1.00, War Hammer a
  steel hammer, Greatsword a steel longsword. The generals' swords are as good as light stone with something of their own: Aiden's gives back
  8 health for each demon felled, Gideon's hits 25% harder on a foe that reels. They're seen in his hand as well.
- **Light stone** (`LuminarLightStone`; its id is still `forge_peak`): two pieces at each of eight fallen stars about the world, each a little
  way off a road with a faint light standing over it, and a vein in the Deepcut's Bottom Heading and the Crystal Mine's Old Stope. Another
  star comes down at a place twelve days later. They make themselves when a scene starts, so nothing needs rebuilding for them.
- **The arena** (`Web/arena`, phone only so far): any of the seven weapons, with his shield where there's a hand free for it, against the browser
  game's own rigged demons (`demons.js` and `hides.js` are copies out of 3dlumi, `demons2.js` and `demon_models2.js`). Guard and parry are Unity's
  (0.20 s, or 0.24 with both hands; 10% or 22% gets through a block). Its demons' numbers, the roll, his step into a blow, reach counted in
  metres (Unity's is in tiles of 1.5 m) and the shield-bearer are drafts to be settled there before Unity gets them. `Web/arena/rules.js` has it all.
  Three levels (`HARD`: Squire, Knight, Champion): health, damage, warning, how many come at once, blows that wait a beat, blows that follow on.
  A blow drives a demon back by its weight and power (sword 0.3 m, hammerfall over 2 m); past 1.75 m it is thrown, lands on its back and gets up, and
  into the wall it is hurt again. The Ogre hardly moves.
  **Lock-on** (after the browser game's: a toggle, a flick to change, the camera swinging behind): also by tapping a demon; it goes on to the next when one
  falls and waits for the next wave; the stick is taken about the one he's fixed on, so sideways goes round it; his hips turn to where he walks and his
  shoulders stay on the fight; the camera frames both of them; arrows at the edge for a blow coming from out of sight. Unity's own (R) is the simpler one.
- **Shields, the bow, four skill lines and a guardian** (phone only: Zak wants the Unity build tested before any of it goes in).
  `Web/forge/shields.js` has three shields and what each trades (kite; round: easier to parry with, lets more through; tower: a wall, slow); they're forged
  at the smithy's Shields page and chosen in the arena. The bow fights there now (`rules.js`, "the bow"): hold to draw, let go as it comes full and it flies
  true, tap to shove; twelve arrows, picked up again. Axe, mace, spear and staff have skill lines in `Tools/story/skills_next.json`, which
  `export_skills.py` writes to the phone's tree alone; `export_skills.py --unity` puts them in Unity's too, when it's time. The arena can count what's
  been learned on the skills page. The guardian is Ironhold's Iron Wraith (`Web/arena/boss.js`; its sculpt from 3dlumi by `Tools/art/guardian.js`): armour that
  turns most of a blow, blows painted on the ground, a guard that can be cracked, three phases. Its numbers are drafts, tuned by a bot.
- **Shields on his back, aiming the bow, Harriers, levels** (phone only, waiting with the rest). `SHIELDS.back` (`Web/forge/shields.js`) says where a shield
  lies between his shoulders; it's there with any two-handed weapon or the bow, and with a one-handed one until something comes within 6.6 m or he guards.
  Sliding the drawing thumb aims by hand (`sightline`, `Web/arena/game.js`), up to 66 degrees; a shot to the head is x1.5. The Harrier flies (`fly` in
  `rules.js`): blades can't reach it till it dives, and an arrow brings it down. The arena's level adds 12 health and 3 a blow; the practice bot
  beats the Wraith as a Knight about 1 time in 6 at level 4, 7 in 10 at 8, nearly always at 12.
- **His arms, his sheath and the birds** (phone only, waiting with the rest). His shields carry Zak's arms of Luminar (`Tools/art/arms.js` copies the masks
  from 3dlumi's heraldry.js to `Web/forge/arms_art.js`; `forge/shields.js` paints them on all three shapes, the border in the shield's metal), in the arena,
  the smithy, the joust, and as the first crest in the duel, melee and tournament. `forge/carry.js` says where a weapon hangs when it's put by: sword in a
  scabbard on the left hip, axe and mace in a ring on the right, anything two-handed or the bow across his back under the shield. The hunt has a pond with
  ducks (38, 22) and flights of geese, ducks and wood pigeons (`flight`, `aloft` in `hunt/rules.js`), two more of Esau's marks, and he can aim 69 degrees up.
  `LuminarHuntRules.cs` has none of this yet.
- **Drawing and sheathing** (phone only, waiting with the rest). The sword's two moves are Zak's browser-game clips ("drawBack" and "sheath" in 3dlumi's
  anim_base.js, which are really the full draw and put-away at the left hip), read by `Tools/art/sheath.js` into `Web/forge/sheath.js` and bent by
  `CARRY.Stow` (`Web/forge/carry.js`) so his hand meets the scabbard he's wearing. Two-handed weapons, the bow, axe and mace have their own there, over the
  shoulder or up out of the ring. A blow, the guard or a drawn bow hurries it five times over, so a fight never waits for it.
- **The eight great looks** (`Web/forge/masters.js`; phone only, waiting with the rest). The last skill of a weapon's line ("Master of the ...") opens a fourth
  shape for it at the forge, and it's looks alone: Daystar, Lionsong, Stormreach, The Unconsumed, Seraph's Wing, Mountainmover, Starfall, The Budding Rod,
  each out of a verse. A weapon's look keeps it as shape 3 (`l >> 3 & 3`), so saves need nothing new. The test smithy (`?forge`) and the arena show them early.
- **The demons in Unity** (from the arena; nothing here has been run in Unity yet). Every demon in every scene is one of the five kinds when the game
  starts: no scene needs rebuilding for it. `LuminarClaw` is what it does, `LuminarDemon` what it looks like and how it moves (the browser game's own
  hides and joints, `Resources/Demons/demons.bytes` from `Tools/art/demons.js`, and `demons2.js`'s own movement: 800 poses checked against it, every joint
  within 0.012), `LuminarDemonRules` the numbers.
  - **Which is which:** Wardens and the Crystal-eater are Ogres; the rest go by where they stand, so each is the same every time. Rakers and Hounds up to
    level 3, Gorgers and a few Shield-bearers from 4, more of both from 6. Name the kind in `kind` to choose.
  - **How hard** (I menu, System): Squire, Knight (at first), Champion. Health is the scene's own times the kind's and the level's; damage is
    (8 + 0.7 a level) times both, less half his defence. That is a good deal more than before: drafts, to be played.
  - **Blows** drive them back by weight and power, throw them past 1.75 m, and hurt them again on a wall. Never off an edge: a key could go with them.
  - **The knight** reaches a demon in metres now, not tiles, and steps into his blows; he turns to the one he means. Guardians keep the old, wider reach.
  - **Still the phone's alone:** the better lock-on (flick to change, circling, his footwork, the arrows).
- **Armor, made at the smithy** (phone only, waiting with the rest). His body stays as it is; plate, cloth, fur and light are built over it as skinned sheets tied
  to his joints (`Web/forge/armour.js`: `ARMOUR.wear(rider, suit)`, `ARMOUR.tick`). It comes in three pieces, each forged whole: a **helm** with its crest, a
  **breastplate** with its pauldrons, belt and badge (arms and legs match), and a **cloak**: a cowl (its hood up or down) with one of seven capes, or a beast's
  skin to the middle of his back, as the browser game's bearskin (its head on his shoulder, or worn). `ARMOUR.OPT` has every part; `ARMOUR.LIST` sixteen patterns
  made from them, the browser game's liveries among them. `Web/forge/suits.js` keeps what he's had made, what he has on and his named outfits (`luminar.suits` on
  the phone), what each costs (metal; hides from the hunt's save; gold for cloth) and the order sheet, which the homestead's anvil and `Web/armory` (everything
  free) share. The arena's menu lists only his outfits. The metal gives a little defense; the rest is looks. Draft numbers.
  Thirteen helms (three of them masks, for going hooded, so his face is always hidden), ten kinds of pauldron, nine breastplates, six belts and eight clasps.
  Cloth and skins are laid over whatever pauldrons he has on (`under`, `drape`) and pinned at the breast (`clasp`); a hood's brow hangs forward over the face (`hoodAt`).
- **The new look, on trial** (`Web/look`): `Web/forge/sheets.js` builds the Luminar Knight, the Armor of God and Robby's Demise from Zak's own three-view model sheets, on the joints everything else uses; `Web/forge/soft.js` draws them in quiet painted tones with a thin line round them (and is 17% longer in the leg). Only the trial page uses it so far.
- **Armor in pieces** (`Tools/art/wraps/pieces.py`): the Luminar Knight was the first made from pictures of each piece by itself: 14 kinds of hollow shell with real openings and rims, each on its own bone, over an undersuit; skirt panels and cape on nets; his own sword and scabbard (`WRAPS.gear`). About 77,000 triangles. His build is set in `luminar()` (how wide and deep each piece is worn) and `BROAD` (arms and legs set out on the same skeleton). The other sets use the same tool (`<folder>:<key>`); the placing numbers in `luminar()` were set for him. The Armor of God is the second (settings for each set in `CFG`). Every set is cut at two builds, lean and mighty, and `WRAPS.BY[key].build` wears it anywhere between (0 lean, 1 mighty, 1.9 huge); `Web/look` ties that to the four paths of the skill tree, looks only, as Zak wants body type to follow the path chosen. Not yet: pieces mixed between liveries at the smithy.
- **Robby's Demise and the owl in pieces** (sets `two/robbys-demise:robby`, `two/sable-owl:sable`; settings in `CFG`): `skull` (open mouth, sunk eyes, crest), `sweep` (horns and spikes, the drawing straightened along its middle and wrapped round a tapering tube), `spikes` (with tufts of fur), `wing` (one, on his right; it sways), `hooded` (an empty hood with its opening cut, the mask set back in it, the short cape). `HOLE` is for near-black cloth drawn on a near-black page. In the games they are worn when all three pieces were forged to that pattern (`dress.js`).
- **Wetsuits of the liveries** (`Web/surf`, `prizes.js` entries with `wrap`): the suit in each knight's colours with his own helm (`WRAPS.head` draws only the head and what grows from him, by the `parts` list now in every livery file); Robby keeps his horns and one wing, the Armor of God its halo and wings of light. Free for now; not in the Unity prize list.
- **How he surfs** (`Web/surf/body.js`): feet planted on the deck (legs solved to them), hips on springs, chest leading the turn and arms following through; a pose for every grab, flip, lip trick, barrel, floater, hang ten, the pop-up in three beats, a paddling stroke and a tumble. Looks only, the rules are untouched. `His armour` is the painted Luminar Knight, cape and all; the contest suits wear his helm.
- **The signature moves as scenes** (`sig`, `blade`, `track` in `Web/surf/body.js`): each board's move has a windup, a moment and a finish (`HOLD`), the sword carried from beat to beat by both hands where it wants two; a soft light follows a drawn blade (`bladeLight`), time slows at the top of a leap and catches at the giant's landing (`tempo`), and Loaves & Fish ends with the catch held up. Slaying the Barrel Dragon ends with the sword raised.
- **Sound on the test links** (`Web/audio_files.js`, `Tools/audio/as_scripts.py`): the host hands .mp3 files over as downloads, so each also comes as a script; run the tool again after adding a sound.
- **Hips**: the four suits in pieces have a pelvis that fills the belt, the belt sits close, and the breastplate's foot opens out to meet it (`flare`).
- **The knight loosened up**: the head keeps its eyes ahead while the shoulders turn, nods with each step and looks about when standing; the left arm swings free when no shield is carried; the plume is about 70 locks of horsehair on a spring (`hair` in `pieces.py`, `plume` in `wraps.js`); steel on the backs of the fingers; the cape hangs outside the scabbard; the Luminar Knight's draped cowl, its hood lying down his back (`cowl` in `pieces.py`).
- **The painted suits in the games** (`Web/forge/dress.js`): the Luminar Knight and the Armor of God, made in pieces, are worn in the arena, armory, homestead, duel, melee, joust and hunt. He keeps today's armor on until the new one has loaded; other forged suits and other tournament colours stay as they were. Surfing keeps its wetsuits.
- **He grows with his skills** (SHELVED, `GROW.ON` false in `Web/forge/grow.js`; everyone wears the strong build): slim on leaving Tobias's house, then a little more like his path with every point spent (`GROW.build`, full-grown at 50 points, a mix of paths gives a mix of builds). Looks only. `WRAPS.grow` reshapes the armor he has on and `Net.recut` the cloth, about 1.5 ms a step. The look page plays or scrubs it; the skills page's *See your knight* shows his own. Only suits made in pieces can grow.
- **The three classes' own armor** (`Tools/art/wraps/classes.py`, `pieces.py`: `striker`, `bulwark`, `psalmist`): the Striker (fox), the Guardian (bear; the Bearskin Guardian is another suit) and the Psalmist (dove), from the artist's pieces of Dec 29. How they are earned along the skill trees in Unity is not wired yet.
- **Put by when he isn't fighting** (`Assets/Luminar/Forge/LuminarCarry.cs`, `LuminarShields.cs`; `Tools/unity/shields.py`): a sword in its scabbard at his left hip, an axe or a mace through a ring at his right, anything for two hands across his back; the shield on his back over the cape. Out when a foe is within 9 m, at once for a blow or a raised shield, away 4 s after the last. The shields bear the arms of Luminar: kite, round (the Wooden Buckler and Ruth's) and tower, each a trade (parry, what gets through, how fast he goes behind it); the Shield of Faith with the Armor of God. Checked in the stand-in only. In menu 34, H goes through the shields.
- **His own paintings, worn** (`Web/forge/wraps.js`, `Web/forge/wraps/`): seventeen liveries (the Armor of God with them) wrapped from Zak's nine views of each (front, side and back in a T-pose, helmet close-ups, the cape alone) by `Tools/art/wraps`. Each is three scripts, shape, paint and form (about 55,000 triangles, about 2 MB, fetched when first worn; scripts because githack only passes ordinary web files). Capes, pelts and tabards ride on `cloth.js`. `Web/look` shows them all. Each spot is painted from one picture only: body and arms from the front and back views, shoes from the side view, helmets from the front view past the eyes and the side view behind; legs, hips and waist take their sides from the side view. The paint also says what is raised or sunk (black gaps in, trim and rivets out), so the plates are real and metal is lit as metal. The pictures themselves are not in the repository. Not yet: Deepwater's long side drape, painted hands (the game's own hands, tinted), the games themselves.
- **Cloth that moves** (`Web/forge/cloth.js`): capes, the skirts of a tabard and the pelts on his back are small nets of weighted points, pinned at the seam, with drag, his own body, the shield on his back and the ground to push on them; what's drawn rides on the net. About a millisecond a frame on a desktop. In Unity its own Cloth component should do this job.
- **The Armor of God** (`ARMOUR.GOD`) isn't forged; its helm is the browser game's own shape (aog.js `corinth`, redrawn as `spartan`): white and gold, each piece with its Greek name, gold wings wrought on the pauldrons, wings of light on a full
  heavy blow. It brings the Sword of the Spirit (`masters.js`) and the Shield of Faith (`shields.js`, `faith`), which quenches what's spat at a raised guard. Stand
  Firm is the browser game's: +6 defense, +10 health, a tenth off every blow. Earning it is still to do. The joust, duel, melee and surf still use the old armor.
- **The great weapons' gifts** (`gift` in `masters.js`; worked out in `Web/arena/rules.js`, `P.gift` and `P.great9`; drawn by `arena/gifts.js`): Daybreak, Roar,
  Aftershock, Six Wings, Kindled, Falling Star, Chain Lightning, New Life, and the Living Word for the Sword of the Spirit. Draft numbers, in `GIFT`.
- **Relics:** the six pieces of the Armor of God are in `LuminarForgeRelics` as given. The Sword of the Spirit has the light stone sword's hit and
  +12% critical, and can't be refitted. Nothing in the game awards it yet, and no test grant is shipped.
- **Checks:** *Luminar > Run forge checks* (the supplied ones). Run outside Unity they pass, and 200 random runs of the stall and anvil
  (12,000 steps) come out the same as the phone's.
- **Models:** `Web/forge/arms.js`, written for Unity by `Tools/art/homestead.js` to `Resources/Forge/arms.bytes`. Placeholders, not final art.
- **Not wired yet:** ways of fighting for the spear, axe, bow, mace and staff, and the hammer's own; the standing that moves the stall's prices (set by hand on the station);
  the armour's buffs and livery. Scenes built before this keep the shield on his arm with a longsword until they're built again.

## Ironhold Keep's war table: Lumenfyre (in place of Vanquish)

Zak's call: the browser's war table (Vanquish, a friend's game) becomes a Lumenfyre table, on a plainer board than Stormgate's will be.

- **The board:** on the keep's store floor, the old map table now carries an oak board. Its five rings and twelve spokes are cut in with a knife, there are two little grey stone castles at its gates, and the dark and pale pieces are whittled from spear-shafts, standing where a game begins.
- **Playing:** "Play at the war table" opens Lumenfyre straight away, on an oak-coloured board, against the keep's captains:
  - **Sir Brannoc** plays like the inns' Knight.
  - **The Warden of Ironhold** plays like the Master.
- **Winning:** there's no gold here. Beating each one goes in the journal (`war:beat:0..1`), and beating the Warden is worth 80 XP.
- **Rebuild:** menu 6.

## Music: the bard's hymns and your father's lyre (`LuminarSynth`, `LuminarMusic`, `LuminarBard`, `LuminarLyre`, `LuminarSongbook`)

The first sound in the Unity game. It's all made in code with nothing recorded, the browser's minstrels.js and lyre.js voices rendered ahead into clips.

- **The band (`LuminarSynth`, pure C#):**
  - A recorder plays the tune.
  - A lute strikes and breaks the chords; a harp ripples the second time through.
  - A hurdy-gurdy drones with its buzzing trompette, and a frame drum plays.
  - All of it goes through a stone-hall reverb.
  - Each hymn renders in about three seconds on a worker thread and is kept after.
- **The hymns:** Old Hundredth, Amazing Grace and What Child Is This, with two verses of words each. All are public domain. `Tools/music/export_hymns.js` writes `Resources/Music/hymns.json` from the browser's minstrels.js and innlife.js.
- **The bard:** every inn has a bard on the hearthstone ("Ask The bard"). Ask for a hymn and he plays it twice through, heard from his corner. The words come up at the bottom of the screen as the verse goes, verse 1 then verse 2, while you're in the room.
- **Your father's lyre:** Tobias gives it to you the first time you speak with him (the flag `lyre`).
  - **Take it out:** **L** (d-pad right).
  - **Chords:** **1 2 3 4** (Y X B A) play I, IV, V and vi; Space (RT) strums again.
  - **Strings:** **Z X C V B N M ,** (d-pad 1 3 5 8) are the eight strings.
  - **Key:** **Q / E** (LB / RB) move the key down or up.
  - **Put it away:** L, Esc or Start.
  - It's only for rest; nothing it does wins a fight.
  - **In his arms:** he holds it in his left arm with his weapon put by, and his right hand sweeps the strings or goes to the one that's plucked (`LuminarLyre.Hold`, `LuminarHuntArt.LyreMesh`).
- **Your songs** (`LuminarSongs`, `LuminarSongPlayer`, `LuminarSongbook`; the browser's lyrebook.js):
  - **Open it:** Tab (Select) with the lyre out. Write, change, play, copy, star, share or delete.
  - **Writing:** sixteen steps, one of four chords to a step and any of the eight strings; key, speed and mood. A sets a square and sounds it, X (Space) plays and stops, B (Esc) steps back. Every page works from the pad alone, the naming page too.
  - **Kept** in `lyre-songs.json` beside the saves, not in them. Sharing copies the song and writes `Songs/<title>.lyre.json`, which is the browser's own form; "Bring in a song" reads what's been copied and that folder.
  - **Timing** is on the sound's own clock (`PlayScheduled`), and matches the browser's note for note.
- **Teaching the bard:** ask an inn's bard. He learns what you teach him (each bard his own songs), plays them with a rest between while you're in the room, and can be told to forget one.
- **Not yet:**
  - The room swaying to your song (the bard does); visitors drawn to the campfire by the lyre.
  - The throne hall's minstrels.
- **Rebuild:** menu 6 puts the bards in the inns and Tobias's gift in place.

## Eldan's trials and the other companions (`LuminarEldan`, `LuminarFishing`)

Eldan the Sage, in his glade in the Forest of Disillusionment, is the hooded stranger from Tobias's door, and both now wear his look: a green hood and robe, a long white beard, and a staff with a lit head. He lets on that you've met, and smiles about it.

- **Trial 1, the Golden Fish:**
  - Fish from the flat stone at Old Abiel's pond. Talk to "Fish in Old Abiel's pond" to sit and cast. After a while the float dips: press **E** (Y) in time to land the fish, or it gets away. Esc stops.
  - While the trial is on, about one bite in four is the Golden Fish (`has:goldenfish`). Abiel has a word for you about it.
  - Bring it to Eldan: he lets it go in his pool and gives you a companion you didn't choose, **fully grown**.
- **Trial 2, Kindness:**
  - Eldan gives you a sacred scroll and sends you for three measures of wheat. Farmer Eli in Hearthvale sells them for 6 gold (`has:wheat`); growing your own comes with the Homestead farm.
  - Carry both to Brother Anselm, the forgotten monk who keeps a fire at the Hermit's Cell up past the Scholar's Way. In the browser game he lived north of Hellgate.
  - Go back to Eldan for the third companion.
- **Changing companions:** Eldan keeps the companions not at your side in his glade (`pet:own:<line>`). Talk to him to choose who walks with you. Each keeps its own form; his gifts stay fully grown (`petgrown:<line>`). Skill points spent on a companion's tree stay spent while it waits.
- **Flags:** `eldan:met`, `eldan:fish:on` and `:done`, `eldan:kind:on`, `:done` and `:thanked`.
- **Rebuild:** menu 6 builds Eldan, the fishing spot, the monk and Farmer Eli's wheat.

## The companion (`LuminarCompanion`, `LuminarCompanionBody`)

The browser's pets.js, petfight.js and riding.js, with KLK's data (`Tools/story/export_pets.py` → `Resources/Story/pets.json`).

- **Choosing (Zak's opening):**
  - **Waking:** a new game wakes at Tobias the miller's house in Hearthvale (the marker `New Game Start (Tobias's)`, sets `start:mill`).
  - **The stranger:** step out of his door and a hooded stranger in a forest-green cloak comes running up the lane and takes you aside (`LuminarCompanionMeet`, built at the door by menu 6). The road can be a lonely one, he says, and it helps to have a companion.
  - **The choice:** he offers the three starters:
    - **Faithful** (offence): Cub → Young Lion → Lion.
    - **Grace** (support): Dove → Falcon → Great Dove.
    - **Steadfast** (defence): Turtle → Tortoise → Sea Dragon.
  - **His farewell:** once you pick, he says "Good luck, hero", hints that "the others will find their way to you, in time", and vanishes. There's a journal page, and the flags `pet:<line>` and `pet:met`.
  - **Later:** the other two lines come from Eldan's trials (below: he was the stranger).
  - **Older saves:** a knight already on the road with no companion is offered the choice wherever he is.
- **Growing:** it grows at levels 6 and 12, with a toast and a journal page (`petform:<n>`). Each form lends its bonuses to the knight (the Lion gives +16 attack and 6% crit; the Great Dove gives +50 health and +50% healing; the Sea Dragon gives +20 defence, +35 health and 8% damage turned aside).
- **At your heels:** it follows you; the small birds fly at your shoulder. It's built in code from rounded parts and moves its own legs, wings, tail and the dragon's segments. Each scene builds a fresh one beside you, and if you get too far away it finds you again.
- **In a fight:**
  - The lion darts in and strikes the nearest demon every few seconds.
  - The dove mends you a little.
  - The turtle takes about one blow in eight ("Shell!").
  - **G** (d-pad down) is its command:
    - **Pounce:** three times the damage, and the foe reels.
    - **Mend:** a quarter of your health.
    - **Shell Wall:** four seconds in which blows land at 30%.
  - It hurts a guardian too: no more than 2% of the guardian's health a blow, never while the guardian can't be struck, and never the king in Stormgate.
- **Its skill tree:** eight skills on the Skills page (a fourth column), bought with the same points as the knight's. These include Roar, Guardbreaker, Dive, Cleansing, Long Wall, Deep Shell and Bastion. The knight's own companion skills (Pack Leader and the rest) work now too.
- **Riding the final form** (**H**, d-pad up, in the open world; Z or Ctrl to get down):
  - **The Lion:** gallops faster than any horse.
  - **The Great Dove:** flies. Space climbs and Shift dives, and it comes down to land before you get off.
  - **The Sea Dragon:** swims across lakes, rivers and the sea, and won't let you off in deep water.
- **The Companion page** in the menu (tab 5) shows its forms, bonuses, command and keys.
- **Not yet:**
  - The Unicorn (the after-game's gift).
  - Naming it, its ribbons and the pet tournament.
  - The mount and dismount animations.

## The inn games: dice, draughts and Lumenfyre (`LuminarInnGames`, `Lumenfyre`)

The patron at each inn's table ("Sit with A patron") plays three games, no coin on the table (the browser's innlife.js):

- **Dice**: three dice, best of three hands. Click dice to keep them, roll the rest once, then stand. Three of a kind beats a run beats a pair beats nothing; higher pips break ties.
- **Draughts**: English draughts on 8×8. You are light and move first. Captures are forced and carry on, and the far row crowns. He looks one move ahead and expects your worst reply.
- **Lumenfyre**: Zak's board game. The 2D game's rules and its three opponents are ported as they are in `Scripts/LuminarLumenfyre.cs`:
  - **Board and hosts:** five rings by twelve spokes, and seven men a side.
  - **Turns:** move one man or strike with one. A Valor Knight may move and then strike, and you must stop beside a foe (the Templar needn't).
  - **Combat:** strikes and guards are dice, and a 5 or 6 counts. Flanks add up to two dice, a Guard Knight gives friends +1 guard, and a Faith Knight lets you re-roll one die.
  - **The Torchbearer:** he can't be struck until he's pinned.
  - **Winning:** carry your flame to his gate, wait a turn, and light his castle.
  - **Opponents:** the Squire, the Knight or the Master (who plays his best moves out in his head). The first win against each pays 50, 150 or 400 gold (`lumenfyre:beat:0..2`).
  - **Rules pages:** "How it's played".

Three wins at one inn (any game; flags `inn:<village>:won1..3`) earn the regulars' respect: a toast, a journal entry and 60 XP, and after that the patron greets you as one of their own. Rebuild the world (menu 6) so the patrons get their tables.

## The bow, the hunt, the campfire and the pan (`LuminarHunt`, `LuminarHuntRules`, `LuminarCampfire`)

A phone-playable test of the same rules is in `Web/hunt`.

- **The bow:** a Hunting Bow (40 gold, inns and stores), one lent by Hunter Esau at Thornwood, or Samuel's Bow. **B** (D-pad left) takes it out. Hold the left mouse button (RT) to draw, let go to loose; the right button (LB) eases it off. The shaft goes where the crosshair is: the drop is worked out for you, but a running animal wants leading. Arrows strike demons too. Walk over a shaft to have it back; a sheaf of twelve is 6 gold.
- **The hunt:** in thick woods, 95 m or more from a town, there are deer, rabbits and grouse. They see, hear and smell. Creep (Ctrl), keep trunks and shrubs between you, and mind the wind. The eye at the top opens as they grow wary: hold still and they settle. A shot behind the shoulder is clean and gives one more share; further back, it runs a little way and lies down, and leaves tracks.
- **Esau's marks:** six (flags `hunt:<id>`). Three earn the yew longbow (its shafts fly 15% faster), all six 300 gold. The last is the White Hart, which can't be shot, only watched. Esau buys hides.
- **The campfire:** gather dead wood under the trees; with three sticks press **U** (or the menu's Items page) on open ground. It burns eight minutes, then a minute of embers. Sit by it to cook, eat, read a verse, or sleep till morning or evening (rested, and saved).
- **Cooking:** up to three things in the pan, the browser's eighteen dishes. Turn it when it's golden and take it off when it's golden again: golden on both sides heals a quarter more and lasts half as long again; burnt is half as good. Meals heal and lend a blessing (`LuminarMeals`): faster feet, +25% attack, +25% defence, or a steadier aim and +15% critical. Fish you catch now go in your bag.
- **No scene work:** the knight carries it himself. Only Esau's part needs the world rebuilt (menu 6).

## Still to bring over from the 2D and 3D games

Checked against both on Dec 24, 2026. The world, the ten towns, every dungeon, nave and general, the errands and the finale are in. Still to come:
- **Gear and the economy:** the town armour sets and skill-tree sets, the tonics, the stylist, and Reuben the wandering merchant. (Shops, forges, inns and gear slots are in; see above.)
- **Companions:** the Unicorn, naming it, its ribbons, and the pet tournament. (The companion, its fights, command, tree and riding are in; see above.)
- **Pastimes and mini-games:**
  - snares (the campfire, the hunt and cooking are in);
  - Stormgate's Lumenfyre pavilion and the Lumenfyre Cup (the game is at every inn and Ironhold's war table now);
- **The Tower School:** Mario's lessons (Greek, Church History) and the Spear of Phineas; the full Bible reader, the library and codex.
- **The after-game:**
  - Sir Aldric at home; the Demon Hunt, the bounties and the Pretender King;
  - the three portal worlds (Mistral, Mount Tabor, Sunfall); the Deep;
  - the Armour of God quest (the Helmet of Salvation's hall of mirrors and the rest);
  - the trade wagons and the King's Bridge.
- **Places:**
  - Stormgate's Garden of Ten Lamps, Rose Cloister, Lumenfyre Pavilion, Harbour Market and pets' green;
  - the Guard Barracks and the stables;
  - Thornwood's treetop walks;
  - the roadside rogues (Dylan, Ethan, Ranger Cody), the demon camps and the Pilgrim's Pass.
- **Small things:** the minimap, the Wayfinder's compass, weather, the minstrels, the title screen and the storybook intro, and lost sheep that stay in their pens.
- **The generals' spar at their tombs** (deferred).

## Ideas for later

- **Combat and weapons:** Zak wants to revamp the kinds of weapons. One way to do it in Unity: start with basic weapons, and let the player build and customise their own through a smithing skill on the skill tree.
  - Bows are in (see the hunt above). Arrows don't touch the generals' or guardians' fights yet: the bow stays put away there.

## The legendary weapons and the whole weapons tree (Dec 29, 2026)

- **The Master-at-Arms tree** has all eight lines now (axe, mace, spear and staff joined sword, longsword, hammer and bow): `export_skills.py --unity`. New bonuses: `shoveK`, `sunder`, `crushAll`.
- **The great looks** (`LuminarGreat`, `Resources/Forge/great.bytes` and `greatarms.json`, written by `Tools/art/great.js`): learn a line's last skill and that kind of weapon takes its great look. The Skills page can carry it plain again (flag `great:plain:<kind>`). The Sword of the Spirit has its own.
- **Their gifts** (`LuminarGifts`): the phone's numbers. They work on demons, the cult and the Iron Wraith. On the chapel guardians only Daybreak's half-again blow and the Budding Rod's healing count so far.
- **To try them:** menu 34, then **N** for the next one (`LuminarForgeTrial`, that scene alone).
- **Not yet:** nothing here has been run in Unity itself, only in the stand-in.

## Hearthvale painted (menu 6)

- **The paint** is the artist's own: `Tools/art/valley/cut.py <cottage-and-oak folder> <Hearthvale-step1 folder> Assets/Luminar/Art/Valley` cuts his pictures into squares that repeat, flat fronts, and leaves and flowers. (The batches folder, holding batch 1 parts, batch 2 furniture and batch 3 cloth, goes before the last one.)
- **Putting it on** (`LuminarSceneBuilder.Paint.cs`): once Hearthvale is built, every building is gone over. Places, sizes and colliders stay; what's seen is made anew (round logs, thatch and shingle in courses, stone feet, timber frames, shutters, arched doors, floors, hearths). The square's oak is his too. Other towns aren't touched.
- **Put right on the way:** cottage floors no longer have the stone foot showing through; the lean-tos, porch roofs and stall awnings slope away from the wall instead of towards it.
- **Furniture** (`LuminarSceneBuilder.Furnish.cs`): tables, chairs, beds, chests, cupboards, shelves, the armchair, spinning wheel, sacks and millstone are solid pieces made from his front, side, back and top pictures. Each stands on the old block's place and keeps its collider.
- **The chapel and the inn** (`LuminarSceneBuilder.Steeple.cs`): his stone, stained glass, door, bell stage, spire, buttresses and gravestones; his fieldstone, timbered walls, windows, dormers, brackets, sign, chimney and terrace railing. In every town the chapel's buttresses now stand between the windows, not across them. Painted on beyond the plans: three more windows on the chapel's front, and four on the inn (one by the door, three in the right-hand end).
- **To see it without Unity:** `Web/valley`. It shows what this same builder makes, on level ground (`Tools/art/valley/Show.cs.txt`, `run.sh.txt`).
- **Not yet:** never run in Unity itself. The insides of the chapel and inn beyond the glass, floor and walls, the trade corners other than the widow's, stall goods and the world's other trees keep their old shapes.

**The market, the square and the trees** (batch 5; `LuminarSceneBuilder.Market.cs`, `LuminarSceneBuilder.Grove.cs`). Six stalls with solid wares in the artist's paint, laid out on market day (the fish are still plain blocks: no painting yet); lamp posts, wooden and stone benches, and a signpost whose arms point at the inn, the chapel and the mill. Within 240 m of Hearthvale the terrain's oaks, willows, pines and orchard trees become his (one oak in four a birch), with his picture of the whole tree standing in far off; the rest of the world keeps the plain ones. `Tools/art/valley/spots.py` writes where they stand for `Web/valley`.

## Testing on a computer the realm is too much for

- **Quick test (menu 6b):** builds one village by itself, on the real land with the trees within 480 m of it, into its own scene (`LuminarQuick`). The big world isn't touched. Doors to the dungeons and back work; the same save is used (a save made far from that village leaves the knight at its start).
- **How much is drawn (`LuminarSmoothness`, F8 while playing, or the menu's System page):** Auto, Lightest, Light, Middling, High, Full. Auto starts at Light, steps down below 29 frames a second and up above 54, and never past High. It sets the view and haze, the trees, the land's coarseness, shadows, soft corner shading (SSAO), and how finely the picture is drawn. It makes itself in every scene, and puts the project's settings back when play stops. Frames a second are shown at the lower left in the editor (Shift+F8 in a build).
- **The Scene window** is kept to 350 m in the world's scenes (`LuminarLightView`); "Luminar > Scene window: see the whole realm" turns that off.
- **When the game is nearer done:** raise `Start0` and `Ceiling` in `LuminarSmoothness`, or make Full the default choice.
- **F7 while playing writes a speed report** to the Console (`LuminarSpeedReport`): the graphics card, what each part of a frame costs, how much is drawn, and the game's slowest scripts. It writes one by itself if the game is under 20 frames a second at Lightest.
- **Play always starts afresh:** `LuminarLightView` turns off Unity's "Enter Play Mode Options" (skipping the scene reload brought private lists back as empty instead of null, which broke the knight's legs and the talk panel).

## Doors, floors and the knight's walk (Dec 29)

- **Walking** (`LuminarGait.cs`, `Resources/Body/gait.json`, phone: `Web/forge/gait.js`): the knight stands, walks, jogs, runs and creeps with an animator's movements, from the CC0 Universal Animation Library by Quaternius, taken out by `Tools/art/gait.py`. They are blended by speed, and the lower foot is always on the ground. Swings, climbing, swimming and riding are still worked out in `LuminarRig.cs`.
- **Doors** (`LuminarSceneBuilder.WaysIn.cs`): steps are laid from every door that stands above the ground outside it; gates, barns, boardwalks and piers get ramps. Also mended at the source: the keeps' stone base ran across their doors, the smaller inns' stair stood in the doorway, Thornwood's trunks stood in its houses' doors and its decks had no opening for their stairs, the stairs in the keeps couldn't be stepped onto, the circle walls' stairs ended in a ledge.
- **People**: once a town is built, everyone standing is set on the floor under them, clear of the furniture.
- **The check** (`Tools/art/valley/Audit.cs.txt`): builds every town on the real hills without Unity and sends a knight-sized walker everywhere he can go without jumping, then lists each door, person and thing he can't get to. It needs the Unity stand-in to run. Not covered: Homestead's forest beyond its houses, and the dungeons.
- Still out of reach on foot: three merchants aboard ships at Saltmere, and watchmen up towers and on the walls. Shadowmere's isle is reached by punt.
- Worlds built before this need building again (`LuminarNear.Newest` is 6).

## The southern sea: sailing, fishing and the shipwright (`LuminarShip`, `LuminarSail`, `LuminarSea`)

The phone's sailing game (`Web/sail`) in the realm itself. The ship lies at the end of Saltmere's Long Pier.
- **Sailing** (`LuminarShip.cs`, `LuminarSail.cs`): W / S make and take in sail, A / D steer, E ties up or rows ashore, Q walks the deck, M (d-pad up) is the chart.
- **Fishing** (`LuminarShip.Fishing.cs`, `LuminarAngler.cs`): F (X) at the wheel, once she's slow and has water under her. Space or A casts, strikes, and is held to reel; let go when it runs. Nine fish, by the water and the hour; gulls wheel over a shoal. The catch is in the hold and is sold when she ties up. `LuminarAngler` is `Web/sail/angler.js` line for line: change one, change the other.
- **The shipwright** (`LuminarShip.Yard.cs`): call him over at his board on the pier, at Saltmere or Zebulun's Haven. Four bodies, four rigs, five hulls, six sails, four carvings, three keels, and her name on her stern. The great bodies want a word learned first, from Zebulun and the keeper of Lantern Rock. Parts in the isles' chests are his as soon as the chest is open, old saves too. Her first naming, and the body with it, is free.
- **The numbers** (`LuminarShipParts.cs`) are `Web/sail/rules.js`'s. What he has is kept in the story's flags (`ship:eq=`, `ship:own:`, `ship:name=`, `ship:hold=`, `ship:log=`).
- **Her shapes:** `Tools/sail/bake.py` makes the isles and the ship the scene is built with; `Tools/sail/ships.py` makes every other (`Resources/Sail/ships.bytes`), and she's dressed from those while the game runs, so the world needn't be rebuilt.
- **The two sea breaks** (`LuminarShip.Surf.cs`): Elim Point and the Outer Bank, orange on the chart. Slow down in the channel, then R (A) to paddle out: free surf, a scored session or the contest, in the scene `SurfBreaks`. His ship lies at anchor behind the waves, and he comes back to her wheel. The waves you see from the ship (`Resources/Shaders/LuminarBreaker`) are the same shape that lifts her (`LuminarSail.Rise`); change one, change the other.
- **The weather** (`LuminarWeather.cs`, `LuminarSail.Sky`): light airs, fair, fresh, and only while he's aboard, sea mist (mostly at dawn) and storms with rain. It thins away when he goes ashore. The day passes while he sails. In the test world, B at the wheel brings the next weather.
- **Diving at the Coral Gardens** (`LuminarShip.Dive.cs`, `LuminarDive.cs`, `LuminarDeep.cs`; the phone's `Web/sail/deep.js` and `deep_rules.js`): the blue mark on the chart. Slow over the reef and press R (A). He swims where the camera looks; Space/RT up, Ctrl/LT down, Shift/X kicks, E/A takes things and climbs aboard. The gear is the shipwright's sixth page (the mask is needed). Air comes back at the top and in the streams of bubbles; out of air, he's at the wheel again. Twelve creatures for the reef book (the Ichthus Sail and 600 gold when it's full), eleven clams that grow their pearls again in twenty minutes, the Ray Fins under the arch, and the pearl of great price in the grotto, which brightens the ship's lantern.
  The shapes are in `Resources/Sail/reef.bytes` (`Tools/sail/reef.py`), in the phone's own numbers, under a parent turned over in z; it stands 700 m beneath its mark and is only put up when he first dives. Its light and water are `LuminarDeep.shader` and `LuminarDeepWater.shader`, which use none of the world's lights or haze.
- Things turned on a page use `LuminarUi.Turn`, never `GUIUtility.RotateAroundPivot`: Unity's own turns about the wrong place when the page is drawn to another size.
- **Not yet:** the Broken Ship and the Drowned Courts (and the parts they give: the Deepwater Pearl, Jonah's Whale).

## Drinks, seats, ledges, ground and water (Dec 30)

Build again (menu 6 or 6b) to get these. None of it has been run in Unity yet; it compiles against stand-ins and the towns were checked with the walking audit.

- **Drinks** (`LuminarMug.cs`, `LuminarWellDrink.cs`): every innkeeper's window has "A drink at the bar". The knight holds the mug, sips with J / click, and the last sip heals a little. Guarding, climbing, swimming or riding puts it down. Wells have a dipper.
- **Seats** (`Steed.cs AddSeats`): chairs, stools and pews face their table, bar or altar; long benches and pews seat several. E sits or lies down; Z sits or lies on the ground.
- **Ledges** (`LuminarKnight.Moves.cs FindLip`): balconies, decks, docks and wall-walks can be caught from below as well as wall tops.
- **Watchtowers** have a ladder you can climb and a gap in the parapet for it.
- **Harbour walls** stand 1.8 m above the sea and join the quays, with openings at the gangplanks.
- **Hellgate ossuary:** the "Up to the Nave" point is now at the stair head; it was 14 m below, out of reach.
- **Ground and water** (`Art/Ground/*.jpg`, `Shaders/LuminarPaintedWater.shader`): painted stand-ins made by `Tools/art/ground.py`. The artist's tiles with the same names (.png or .jpg) replace them.
- **Audit options** are listed at the top of `Tools/art/valley/Audit.cs.txt`. `Tools/world/artist_maps.py` draws the labelled town maps.

## Chapters, the quest compass and the opening (Dec 30)

No rebuild of the worlds is needed for these. They were compiled and drawn against stand-ins here, never run in Unity.

- **The opening** (`LuminarIntro.cs`, `Resources/Intro`): the browser's storybook, its own pictures with the puppets moving (`Tools/story/intro_frames.py` takes them from `intro.js`). It plays for a new knight, who then wakes at Tobias's. The first quest is now `c0`, "Awake at Last": speak with Tobias, who gives the lyre; then chapter 1.
- **Menu, 8 Chapters** (`LuminarChapters.cs`): start from any chapter with a knight made for it (level, tools, gifts, gold, chapels freed). It is kept in save slot 9; the player's own game (slot 1) is never written over, and "Back to my own game" returns to it. Starting places: `Resources/Story/starts.json`, from `Tools/story/chapter_starts.py`. Chapters 2 to 11 need the whole world (menu 6).
- **Menu, 6 Quests**: the story and errands on the left, the chosen one step by step on the right, "Follow this one" to put the compass on it; the journal is behind its button.
- **The compass** (`LuminarQuestGuide.cs`): a gold mark on a thin compass at the top, one short line and the distance, an arrow at the end when it's behind you, and a small diamond over the place when near. The full words show at the left when a quest moves on, or on Tab. It hides in fights and windows. In a dungeon the mark waits for that dungeon's compass. Menu, System, "Quest compass": all of it, compass only, or nothing.

## The Ossuary of the Shepherds painted, and its puzzle and doors (Dec 30)

Build menu 8 again to get these. Run step by step on stand-ins here (every chest, niche and key door), never in Unity itself.

- **The paint** (`LuminarSceneBuilder.Ossuary.cs`): the same way as Hearthvale (blocks and colliders stay, what's seen is made anew), in the artist's stone, oak, iron, chests, candles and glass, and the crypt's own pictures `Art/Valley/crypt*.jpg|png` (made by `Tools/art/crypt.py`; the artist's files with the same names replace them). Laid in 5 m patches so each has its own few lamps.
- **To see it without Unity:** `Web/ossuary`, from `Tools/art/valley/Crypt.cs.txt`, lit by the dungeon's own lamps, every door open.
- **The niches** (Shepherds' Rest): a cloth of the right colour hangs under each. A wrong thing says so; a right one counts ("2 of 3") and says where the next is. The blue cross is on the burial shelves in the west wing; the gold one belongs nowhere. Once open, the alcove stays open (`LuminarLock.saveAs`).
- **Key doors** (`LuminarKeyDoor.leaves`): two leaves that swing in. The great doors used to sink into the doorway below and block it. The prompt says which key a door wants, and E unlocks a door or opens a chest with something in his hands.
- **Put right on the way:** the Brothers' Lamp's burial shelves had been built 5 m above the room.
- **The sanctums** are left for the artist, who will build them from the 2D game's.

## A door that opens is watched, the Shadow Imp's own shape, and the Brothers' Rest (Dec 30)

Build menus 8 and 3 again (the other dungeons get the door camera without it). Run on stand-ins here, never in Unity itself.

- **The door camera** (`LuminarWatch`): any `LuminarLock` or `LuminarKeyDoor` that opens calls `Begin`; the view flies to the door (or cuts, if it's out of sight), the door waits for it, opens, and the view comes back. He and every demon stand still and nothing can hurt him. E, Space, Escape or a click cuts it short. Doors already open in a save don't play it, nor locks that don't latch.
- **The Shadow Imp** (`LuminarGuardianBody`, `Resources/Demons/guard0.bytes` from `node Tools/art/guard.js 0`): the browser game's sculpt in place of the capsule, put on when the game starts. The ground its blow will take is painted first: gold can be guarded, red can't. After its first third it mixes its strokes instead of keeping to one. `guard.js 1` to `9` writes the other guardians, which still have their built shapes.
- **The Brothers' Rest** (`LuminarSceneBuilder.BrothersRest.cs`): hearth, wing chair (`LuminarFireside`: sit, mend, and the game is kept), three draughts (`LuminarFind.many`, `taken`, `after`), a bed, and the false book (`LuminarSecretBook`) that rolls a bookcase aside from the library: the guardian's moves, the doctrine, the General's fall, the keeper's notebook. Pictures `cryptbooks`, `cryptpage` from `Tools/art/crypt.py`.
- **Holes in the painted walls:** a stone only half behind another block was left out altogether. Now only what's wholly hidden is (`Hidden`).


## Hearthvale's rooms (batches 7 to 9) and the puppet book

- `Tools/art/valley/things.py <batches> Assets/Luminar/Art` gathers the artist's single pieces onto seven sheets (`Art/Valley/homea … yarda.png`) and traces them (`things.json`). `LuminarSceneBuilder.Things.cs` gives each its thickness (cut like a board, turned, set out as a bench); `LuminarSceneBuilder.Rooms.cs` sets out the chapel, the inn, the mill and its wheel. Every piece keeps the plain block's collider.
- The mill now opens: a door, the millstones, pit wheel, flour bin, hoist and ladder.
- What stands inside a house is joined by itself ("inside") and only drawn when he's close by (`Smooth.cs`, `LuminarNear`).
- `Art/Ground/meadow.jpg` and `road_dirt.jpg` are the artist's own. Not used yet: the carved door, the flowered grass and the lane edge.
- The puppet book: `Tools/story/books/<name>.js` holds a general's pages (words, seconds, scene); `books.py` draws them with the opening storybook's engine into `Resources/Books` and a page to read on a phone (`Web/book`). `LuminarPuppetBook` opens it in the hidden library and swaps the ending once `chapel:0` is set.

## Hearthvale's yards, gate, river and keepsakes (batch 10)

- `Tools/art/valley/crops10.py` lifts single pieces out of the artist's whole pictures; `things.py` packs them on the sheets `yardb` and `keeps`.
- `LuminarSceneBuilder.Yards.cs` builds the barn, sawmill, watchtower, tomb hill, bridges, garden, pens, hives, well, stage, market games, the palisade and its gate, what tells one house from another (`PaintOwn`), and the river's edge, hedges and flowers (`PaintWilds`).
- House sizes follow the plan, not the pictures. Each palisade stake is its own piece, so there is no repeat to join.
- Growing things are cards lit from the sky (`Plant`); river stones are solid (`Rocks`).
- Checked with the stand-in: compiles, every Hearthvale door can still be entered. Not run in Unity.

## Chapter 1 played through, the land put right, falling and the map (Dec 30)

- **The browser's Hearthvale (Web/valley) stands on the realm's real land now**: `Show.cs.txt` builds on the real heights and writes them out (`land.bin`, `far.bin`); `Tools/art/valley/land.py` writes the ground paint and rivers. What it shows is what Unity's terrain has.
- `Tools/world/hearthvale_ground.py` (run once, after `build_world.py`): the Tarn Beck ran into the Miller's House, and now bends behind it to the river; the bare rock about the sheep hill is grass.
- Falling (`LuminarFallen.cs`): nothing brought a fallen knight back. He goes down, a verse, and E: the nearest village out in the realm; where he last rested, or the way in, down in a dungeon or a nave. Nothing found is lost.
- Seats and beds (`AddSeats`) are found by the piece, not its renderer: once a house was painted none could be used.
- The menu's Map (`LuminarMenu.Map`, `Resources/Map`): pictures drawn from the land by `Tools/world/map_pictures.py`; run it again when the land or a town's plan changes.
- `Audit.cs.txt -story` plays chapter 1 above ground: every person and place the story asks for, on foot, and everything that answers E. The Ossuary's errands and the nave (gate, fight, trial, sword, way out) were played with stand-ins too. None of it has been run in Unity.

## The named people, and what they carry (Jan 1 2027)
- The artist's own General Aldric (and as he hangs in chains), Lady Elara, Princess Madison, King Karl, Squire Matthew, Tobias, Dame Elspeth, Eldan, Tirzah the forager, the bard, heralds, royal guards, captains, the marshal, librarians and tutors, the abbot and chaplains, Reuben and the peddlers: `NamedLook` in `LuminarSceneBuilder.Painted.cs` says who wears which, by name. Made by `Tools/art/folk.py` (names on the command line make only those again).
- **Carried** (`LuminarCarried`, `Resources/Demons/staff|halberd|lute_painted.*`, from `Tools/art/foes/props.py`): Eldan's staff and the royal guards' halberd stand in the hand (`LuminarPike`); the bard holds his lute and strums it while he plays.
- `Tools/art/foes/solid.py` makes a solid of anything drawn from before, the side and behind: cut from a block along the outlines, or for a wing or a cape hung as a thin sheet, and the pictures laid on.
- Worlds need building again to show them (`LuminarNear.Newest` 24).

## The guardians in the artist's own shapes (Jan 1 2027)
- The Tide Specter, Root Fiend, Ember Hollow, Frost Revenant, Char Demon, Thunder Lord, Dark Paladin (and his reflections) and Void Champion: `LuminarGuardianForm`, put on when the chapel starts, over whatever the scene was built with, so nothing needs building again. Heights are his size sheet's (3.9 to 4.3 m). It only draws: reach, damage, timing and health are as they were.
- Each is cut into the parts that move (`Tools/art/foes/guardians.py`, outlines over his pictures) and carved by `solid.py`; `Resources/Demons/g_<name>_painted.*`. The Tide Specter's tentacles are made, not carved.
- It draws back for as long as the wind-up lasts (`Winding`), and how is by the sort of blow (`Wave`): overhead, both arms, a hand levelled, a rush, sinking.
- The Shadow Imp has the wings from their own picture (`impwings.py`).
- **The Iron Wraith** in his own chapel (Ironhold) wears his painted shape too (he had it only out in the catacombs).
- **Abaddon**: the Deceiver, the Destroyer and the last of him, one for each phase (`LuminarGuardianForm.Abaddon`), 5.6 to 6.7 m. His human guise is made (`abaddon-guise` among the painted people) and waits for its place in the story.

## The companions as the artist drew them (Jan 1 2027)
- Faithful (cub, young lion, lion), Grace (dove, falcon, Great Dove), Steadfast (turtle, tortoise, Sea Dragon) and the unicorn: `LuminarCompanionBody.Painted`, on the same gait, commands and riding as before. Made by `Tools/art/foes/pets.py` into `Resources/Demons/p_<name>_painted.*`; where a file is missing the older built body is worn.
- Legs bend at the knee, heads and tails move; Grace's wings are folded as painted on the ground and opened flat to beat in the air. The ones you ride wear his saddle.
