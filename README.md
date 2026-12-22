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

## What's in here

```
Assets/Luminar/
  Scripts/   Part 1: LuminarHealth, LuminarOrbit, LuminarKnight, LuminarClaw
             Part 2: LuminarUsePoint, LuminarInteractor, LuminarChapelEncounter, LuminarHud,
                     LuminarVillageClock, LuminarNpcRoutine  (Knight and Health replaced by Part 2's)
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

## Re-export after changing chapels in the browser game

```
python3 Tools/export_chapels.py /path/to/your/3dlumi/checkout
```
