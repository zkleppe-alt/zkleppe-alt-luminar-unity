using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Part 2 scenes: the Hearthvale sanctum (gate, Shadow Imp, General Aiden, Canvas HUD)
// and a village day/night test (clock, villagers, day and night guards).
public static partial class LuminarSceneBuilder
{
    // ---------- 3. Hearthvale sanctum ----------

    [MenuItem("Luminar/3. Build Hearthvale Sanctum (Shadow Imp + trial)", priority = 3)]
    public static void BuildHearthvaleSanctum()
    {
        if (!TmpReady()) return;
        Floor source = LoadFloors().floors.FirstOrDefault(f => f.chapel == 0 && f.type == "sanctum");
        if (source == null) { EditorUtility.DisplayDialog("Luminar", "Hearthvale sanctum data is missing from chapel_floors.json.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        int wallLayer = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // The real 15 x 11 sanctum from head.js, plus a short entry hall below it so there is a gate to open.
        Floor f = WithEntryHall(source, out int gateX, out int gateY);
        Transform level = PlaceTiles(f, wallLayer);

        Material wallMat = Mat("Gate", new Color(0.35f, 0.25f, 0.18f));
        GameObject gate = Wall(new Vector3(gateX, 0, -gateY) * T, new Vector3(T, WallHeight, T), wallMat, wallLayer, "Gate");
        var pageLamps = StandInSanctum(level, gate, wallLayer);   // the hall round it, until the artist's own

        // Knight + interactor
        LuminarKnight knight = MakeKnight(new Vector3(gateX, 0, -(gateY + 2)) * T);
        Wire(knight, new LuminarClaw[0], wallLayer);
        knight.enemy = null;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << wallLayer;
        knight.interactions = interactor;
        knight.showDebugHud = false;
        ApplyHearthvaleArrival(knight);

        // Guardian (Shadow Imp) at its real spawn tile.
        Demon imp = source.demons.First(d => d.boss);
        GameObject guardian = Actor($"Guardian - {imp.name}", new Vector3(imp.x, 0, -imp.y) * T, Mat("Guardian", new Color(0.65f, 0.55f, 0.98f)));
        var guardianHealth = guardian.AddComponent<LuminarHealth>();
        guardianHealth.maxHP = imp.hp;   // 276
        guardian.transform.localScale = Vector3.one * 1.25f;

        // Encounter
        var encounterGo = new GameObject("Chapel Encounter");
        var encounter = encounterGo.AddComponent<LuminarChapelEncounter>();
        encounter.player = knight;
        encounter.guardianHealth = guardianHealth;
        encounter.tellMesh = guardian.GetComponentInChildren<MeshRenderer>();
        encounter.walls = 1 << wallLayer;
        encounter.guardianLevel = Mathf.Max(1, imp.level); // 6
        encounter.lamps = pageLamps; encounter.arenaMin = new Vector3(0.75f, 0f, -14.25f); encounter.arenaMax = new Vector3(20.25f, 0f, -0.75f);
        knight.chapel = encounter;
        interactor.chapel = encounter;

        // Gate use marker, on the approach side, not parented to the gate.
        var gateUse = new GameObject("Gate Use");
        gateUse.transform.position = new Vector3(gateX, 0, -(gateY + 1)) * T;
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor;
        gatePoint.label = "Sanctum";
        gatePoint.reach = 1f * T;
        gatePoint.barrier = gate;
        gatePoint.chapel = encounter;

        // General Aiden at the altar, with his own floor-level use point.
        Vector3 altar = AltarPosition(source) * T;
        var freedAiden = new GameObject("Lumin Aiden (freed)");
        GameObject aiden = Npc("Lumin Aiden", altar, null, 1f, "soldier");
        aiden.transform.SetParent(freedAiden.transform, true);
        // held: over the altar, against the back of the sanctum, bound by the scroll-straps of his own books (the 2D game, Dec 2026)
        var heldAiden = new GameObject("Lumin Aiden (held by the scroll-straps)");
        {
            Vector3 gateAt = new Vector3(gateX, 0, -(gateY + 1)) * T, back = altar - gateAt; back.y = 0; back = back.sqrMagnitude > 0.01f ? back.normalized : Vector3.back;
            Vector3 at = altar + back * 0.25f + Vector3.up * 1.9f, side = Vector3.Cross(Vector3.up, back);   // (his feet; he's hung by the wrists from two rings in the window's frame, LuminarGeneralFall)
            GameObject held = Npc("Lumin Aiden", at, null, 1f, "soldier");
            held.transform.SetParent(heldAiden.transform, true); held.transform.rotation = Quaternion.LookRotation(-back); var fall = heldAiden.AddComponent<LuminarGeneralFall>(); fall.floorY = 0.012f; fall.iron = Mat("Chain Iron", new Color(0.42f, 0.42f, 0.46f)); fall.vellum = Matte("Scroll-strap Vellum", new Color(0.82f, 0.74f, 0.56f)); var pane = GameObject.Find("Violet Panes"); if (pane != null) fall.window = pane.GetComponent<Renderer>(); fall.anchors = new Transform[2];
            foreach (int e in new[] { 0, 1 })
            {
                var ring = new GameObject("Ring in the wall"); ring.transform.SetParent(freedAiden.transform.parent, false); ring.transform.position = altar + side * (e == 0 ? -1.42f : 1.42f) + Vector3.up * 5.1f + back * 0.42f; fall.anchors[e] = ring.transform;
                var plate = GameObject.CreatePrimitive(PrimitiveType.Cube); plate.name = "Plate"; Object.DestroyImmediate(plate.GetComponent<Collider>()); plate.transform.SetParent(ring.transform, false); plate.transform.localPosition = back * 0.05f; plate.transform.localScale = new Vector3(0.3f, 0.3f, 0.08f); plate.GetComponent<Renderer>().sharedMaterial = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
            }
        }
        encounter.chainedGeneral = heldAiden; encounter.freedGeneral = freedAiden;
        var aidenUse = new GameObject("Lumin Aiden Use");
        aidenUse.transform.SetParent(freedAiden.transform, true);
        aidenUse.transform.position = altar + Vector3.back * (0.6f * T);
        var aidenPoint = aidenUse.AddComponent<LuminarUsePoint>();
        aidenPoint.action = LuminarUsePoint.ActionKind.General;
        aidenPoint.label = "Lumin Aiden";
        aidenPoint.chapel = encounter;

        // the way back to Hearthvale (the world scene), once the general has blessed you
        var exitUse = new GameObject("Return to Hearthvale");
        exitUse.transform.position = new Vector3(gateX, 0, -(gateY + 2)) * T;
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter;
        exitPoint.label = "Hearthvale";
        exitPoint.scene = "LuminarWorld";
        exitPoint.arriveAt = "Chapel Arrival";
        exitPoint.blessingRequired = true;
        exitPoint.chapel = encounter;
        exitPoint.reach = 1.4f * T;

        // the chapel's reward: a chest at the altar's foot that appears once the Imp is down and the general has blessed you
        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:0";
        cata = rewardHolder.transform; cPoints = new System.Collections.Generic.List<LuminarUsePoint>();
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f)); cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        var reward = MakeChest("aiden-blade", LuminarChest.Contents.AidenBlade, altar + new Vector3(1.6f, 0f, 1.2f), 180f, 100);
        reward.dungeon = "chapel0";
        interactor.points = new[] { gatePoint, aidenPoint, exitPoint }.Concat(cPoints).ToArray();

        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, "HearthvaleSanctum");   // Save also puts it in the build list, so the world's chapel door can open it
    }

    // What a knight has on reaching the Shadow Imp after clearing the Hearthvale maze (V415 data):
    // 11 maze demons x 9 XP = 99 XP -> level 3 (xpNext 20, then 7*lv*lv + 20 = 48).
    // state.js recalc: +3 attack, +1.5 defense (floored) and +12 max HP per level after 1.
    // Maze chests: Short Sword (+6 attack) and 2 Healing Potions (+40 HP each).
    static void ApplyHearthvaleArrival(LuminarKnight knight)
    {
        knight.level = 3;
        knight.GetComponent<LuminarHealth>().maxHP = 100 + 2 * 12; // 124
        knight.attack = 12 + 2 * 3 + 6;                            // 24
        knight.defense = (int)(2 * 3 / 2f);                        // 3
        knight.potions = 2;
        knight.potionHeal = 40;
    }

    static Floor WithEntryHall(Floor src, out int gateX, out int gateY)
    {
        var rows = src.rows.Select(r => r.Split(',').Select(int.Parse).ToArray()).ToList();
        int w = src.width;
        gateX = src.arrive.x;          // 7: the column the browser enters on
        gateY = src.height - 1;        // bottom wall row
        rows[gateY][gateX] = 0;        // gap for the gate cube
        for (int i = 0; i < 3; i++)
        {
            var row = Enumerable.Repeat(1, w).ToArray();
            if (i < 2) for (int x = gateX - 1; x <= gateX + 1; x++) row[x] = 0;
            rows.Add(row);
        }
        return new Floor
        {
            chapel = src.chapel, town = src.town, floor = src.floor, type = src.type,
            width = w, height = rows.Count,
            rows = rows.Select(r => string.Join(",", r)).ToArray(),
            arrive = new Point { x = gateX, y = gateY + 2 },
            demons = new Demon[0], chests = src.chests,
        };
    }

    static Vector3 AltarPosition(Floor f)
    {
        for (int y = 0; y < f.height; y++)
        {
            int[] row = f.rows[y].Split(',').Select(int.Parse).ToArray();
            for (int x = 0; x < row.Length; x++) if (row[x] == 7) return new Vector3(x, 0, -y);
        }
        return new Vector3(f.width / 2, 0, -1);
    }

    // ---------- 4. Village day and night ----------

    [MenuItem("Luminar/4. Build Village Day-Night Test", priority = 4)]
    public static void BuildVillage()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        int wallLayer = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(3, 1, 3) * T; // 45 x 45 m
        ground.GetComponent<Renderer>().sharedMaterial = Mat("Grass", new Color(0.36f, 0.48f, 0.30f));

        Material houseMat = Mat("House", new Color(0.70f, 0.58f, 0.42f));
        // Houses face south; each door marker sits just outside the front wall.
        Transform houseA = House("House A", new Vector3(-6, 0, 8) * T, houseMat, wallLayer);
        Transform houseB = House("House B", new Vector3(6, 0, 8) * T, houseMat, wallLayer);
        Transform barracks = House("Barracks", new Vector3(0, 0, 11) * T, Mat("Barracks", new Color(0.50f, 0.50f, 0.55f)), wallLayer);
        Wall(new Vector3(0, 0, -9) * T, new Vector3(6, 3f, 1) * T, houseMat, wallLayer, "Village Gate Wall");

        LuminarKnight knight = MakeKnight(new Vector3(0, 0, -4) * T);
        Wire(knight, new LuminarClaw[0], wallLayer);
        knight.enemy = null;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << wallLayer;
        knight.interactions = interactor;
        knight.showDebugHud = false;

        var clockGo = new GameObject("Village Clock");
        var clock = clockGo.AddComponent<LuminarVillageClock>();
        clock.interactions = interactor;
        clock.advance = false;     // Scrub Day Fraction in Play Mode (0.75, 0.81, 0.87, 0.32).
        clock.dayFraction = 0.5f;

        var points = new List<LuminarUsePoint>();
        // An adult with a bend in the path, a child on a straight lane, and the two guards.
        points.Add(Villager("Martha (adult)", LuminarNpcRoutine.Role.Adult, "v:hearthvale:martha", clock,
            Marker("Post Martha", new Vector3(-3, 0, 1) * T), Marker("Door House A", houseA.position + new Vector3(0, 0, -2.1f) * T),
            new[] { Marker("Bend Martha", new Vector3(-6, 0, 2) * T) },
            new[] { "Good day, knight.", "The children run home first when the bells ring at dusk." }, new Color(0.80f, 0.45f, 0.35f)));
        points.Add(Villager("Benji (child)", LuminarNpcRoutine.Role.Child, "v:hearthvale:benji", clock,
            Marker("Post Benji", new Vector3(4, 0, 0) * T), Marker("Door House B", houseB.position + new Vector3(0, 0, -2.1f) * T),
            new Transform[0],
            new[] { "Are you going to the chapel? Mother says not to go near it." }, new Color(0.45f, 0.70f, 0.85f), 0.75f));

        Transform watchPost = Marker("Post Watch", new Vector3(0, 0, -7.5f) * T);
        Transform barracksDoor = Marker("Door Barracks", barracks.position + new Vector3(0, 0, -2.1f) * T);
        points.Add(Villager("Day Guard", LuminarNpcRoutine.Role.DayGuard, "g:hearthvale:day", clock,
            watchPost, barracksDoor, new[] { Marker("Path Day Guard", new Vector3(-0.4f, 0, 2) * T) },
            new[] { "All quiet. The night watch takes over at dusk." }, new Color(0.55f, 0.60f, 0.70f)));
        points.Add(Villager("Night Guard", LuminarNpcRoutine.Role.NightGuard, "g:hearthvale:night", clock,
            watchPost, barracksDoor, new[] { Marker("Path Night Guard", new Vector3(0.4f, 0, 2) * T) },
            new[] { "Stay near the lanterns after dark." }, new Color(0.30f, 0.32f, 0.45f), 1f, lantern: true));

        interactor.points = points.ToArray();
        BuildHud(knight, interactor, null);
        Selection.activeGameObject = clockGo;
        Save(scene, "VillageDayNight");
    }

    static Transform House(string name, Vector3 at, Material m, int wallLayer)
    {
        GameObject go = Wall(at, new Vector3(4, 3f, 4) * T, m, wallLayer, name);
        return go.transform;
    }

    static Transform Marker(string name, Vector3 at)
    {
        var markers = GameObject.Find("Markers") ?? new GameObject("Markers");
        var go = new GameObject(name);
        go.transform.SetParent(markers.transform, false);
        go.transform.position = at;
        return go.transform;
    }

    // A villager's body: jointed (LuminarRig), dressed by name and look, with a capsule collider so the knight bumps into them.
    static GameObject Npc(string name, Vector3 at, Material m, float scale = 1f, string look = null)
    {
        var root = new GameObject(name);
        root.transform.position = at;
        LuminarRig rig = BuildFolk(root.transform, name, look ?? "peasant", scale, look == null && m != null ? m.color : (Color?)null);
        if (WearBody(root, rig, look ?? "peasant", name, scale) && !LuminOf(Spoken(name), out _)) { if (NamedLook(Spoken(name), out string known)) { Unarm(rig); Equip(root, rig, known); } else if (look == "soldier") ArmGuard(root, rig); } else if (LuminOf(Spoken(name), out _)) Unarm(rig);   // the new body over the rig (stays boxes without Art/People/people.bytes)
        if (name == "Sir Joshua") { var suit = root.AddComponent<LuminarSuit>(); suit.key = "joshua"; suit.own = true; }   // the artist's own painting of him (Zak: his friend; six foot three, brown hair, a full beard)
        float h = LuminarScale.KnightHeight * scale, r = LuminarScale.ActorRadius * scale;
        var col = root.AddComponent<CapsuleCollider>();
        col.height = h; col.radius = r; col.center = new Vector3(0, h / 2f, 0);
        if (name != "Sir Joshua" && !kinNow) root.transform.localScale = Vector3.one * Stature(name, look);
        if (name == "Sir Joshua") root.transform.localScale = Vector3.one * 1.14f;   // taller than the knight and broader than any of the suits; all of him together, or his armor would stay a size too small
        return root;
    }

    // no two the same height: the same person always the same. Men from a head-top below the knight's to a little above it, women somewhat shorter, none near Sir Joshua
    static float Stature(string name, string look)
    {
        int h = 17; foreach (char c in name ?? "") h = (h * 31 + c) & 0x7fffff; float u = (h % 1000) / 999f; if (look == "child") return Mathf.Lerp(0.94f, 1.06f, u); string n = (name ?? "").ToLowerInvariant(); bool woman = look == "peasantF" || n.StartsWith("dame ") || n.Contains("grandmother") || n.Contains("widow") || n.Contains("wife") || WomanName(name);
        return woman ? Mathf.Lerp(0.91f, 1.0f, u) : look == "elder" ? Mathf.Lerp(0.93f, 1.01f, u) : look == "soldier" ? Mathf.Lerp(0.98f, 1.07f, u) : Mathf.Lerp(0.93f, 1.07f, u);
    }

    static LuminarUsePoint Villager(string name, LuminarNpcRoutine.Role role, string key, LuminarVillageClock clock,
        Transform post, Transform door, Transform[] path, string[] lines, Color color, float scale = 1f, bool lantern = false)
    {
        GameObject actor = Npc(name, post.position, Mat("NPC " + name.Split(' ')[0], color), scale);

        var talk = new GameObject("Talk");
        talk.transform.SetParent(actor.transform, false); // floor level, child of the actor
        var point = talk.AddComponent<LuminarUsePoint>();
        point.action = LuminarUsePoint.ActionKind.Talk;
        point.label = name.Split(' ')[0];
        point.lines = lines;

        var routineGo = new GameObject($"Routine - {name}"); // separate, always active
        var routine = routineGo.AddComponent<LuminarNpcRoutine>();
        routine.role = role;
        routine.scheduleKey = key;
        routine.clock = clock;
        routine.actor = actor.transform;
        routine.post = post;
        routine.door = door;
        routine.pathToDoor = path;

        if (lantern)
        {
            var lightGo = new GameObject("Lantern");
            lightGo.transform.SetParent(actor.transform, false);
            lightGo.transform.localPosition = new Vector3(0.35f, 1.6f, 0.35f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 9f;
            light.intensity = 2f;
            light.color = new Color(1f, 0.78f, 0.45f);
            routine.lantern = light;
        }
        return point;
    }

    // ---------- Canvas HUD (TextMeshPro + filled Images) ----------

    static bool TmpReady()
    {
        if (Resources.Load<TMP_Settings>("TMP Settings") != null) return true;
        EditorUtility.DisplayDialog("Luminar",
            "TextMeshPro's essential resources aren't imported yet.\n\nUse Window > TextMeshPro > Import TMP Essential Resources, then run this menu item again.",
            "OK");
        return false;
    }

    static void BuildHud(LuminarKnight knight, LuminarInteractor interactor, LuminarChapelEncounter chapel,
        bool mockupLayout = false, string questTitle = null, string questStep = null)
    {
        var canvasGo = new GameObject("HUD Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasGo.transform;
        Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        var hud = canvasGo.AddComponent<LuminarHud>();
        hud.player = knight;
        hud.interactions = interactor;
        hud.chapel = chapel;

        if (!mockupLayout)
        {
            // Top left: player bar + text
            Bar(root, "Player HP", new Vector2(0, 1), new Vector2(40, -40), new Vector2(420, 26), new Color(0.30f, 0.70f, 0.45f), sprite, out hud.playerFill);
            hud.playerText = Text(root, "Player Text", new Vector2(0, 1), new Vector2(40, -72), new Vector2(600, 40), 28, TextAlignmentOptions.TopLeft);
        }
        else
        {
            // Art bible layout: quest top left, crest + meters bottom left, controller hints bottom right.
            RectTransform questPanel = Rect(root, "Quest Panel", new Vector2(0, 1), new Vector2(36, -36), new Vector2(560, 92));
            var panelBg = questPanel.gameObject.AddComponent<Image>();
            panelBg.sprite = sprite; panelBg.type = Image.Type.Sliced; panelBg.color = new Color(0.05f, 0.05f, 0.08f, 0.55f);
            TMP_Text title = Text(questPanel, "Quest Title", new Vector2(0, 1), new Vector2(18, -10), new Vector2(530, 40), 30, TextAlignmentOptions.TopLeft);
            title.text = questTitle ?? "";
            hud.questTitle = title;
            title.color = new Color(1f, 0.86f, 0.55f);
            TMP_Text step = Text(questPanel, "Quest Step", new Vector2(0, 1), new Vector2(18, -50), new Vector2(530, 34), 24, TextAlignmentOptions.TopLeft);
            step.text = questStep ?? "";
            hud.questStep = step;

            RectTransform crest = Rect(root, "Crest", new Vector2(0, 0), new Vector2(36, 36), new Vector2(86, 100));
            var crestImg = crest.gameObject.AddComponent<Image>();
            crestImg.sprite = sprite; crestImg.type = Image.Type.Sliced; crestImg.color = new Color(0.19f, 0.24f, 0.42f);
            TMP_Text cross = Text(crest, "Crest Cross", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86, 100), 56, TextAlignmentOptions.Center);
            cross.text = "<b>+</b>"; // placeholder emblem until the real crest art
            cross.color = new Color(0.83f, 0.66f, 0.29f);
            Bar(root, "Player HP", new Vector2(0, 0), new Vector2(136, 92), new Vector2(380, 22), new Color(0.80f, 0.22f, 0.20f), sprite, out hud.playerFill);
            hud.playerText = Text(root, "Player Text", new Vector2(0, 0), new Vector2(136, 40), new Vector2(1100, 44), 24, TextAlignmentOptions.BottomLeft);

            TMP_Text hints = Text(root, "Controller Hints", new Vector2(1, 0), new Vector2(-36, 36), new Vector2(360, 230), 22, TextAlignmentOptions.BottomRight);
            hints.text = "Strike  X / J\nGuard  LB / K\nRoll  B / C\nFocus  LT / R\nUse  Y / E\nSprint  L3 / V\nMenu  Start / I";
        }

        // Top center: boss group (hidden until the fight)
        var bossGroup = new GameObject("Boss Group", typeof(RectTransform));
        bossGroup.transform.SetParent(root, false);
        Stretch(bossGroup.GetComponent<RectTransform>());
        hud.bossGroup = bossGroup;
        Bar(bossGroup.transform, "Boss HP", new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(800, 24), new Color(0.65f, 0.55f, 0.98f), sprite, out hud.bossFill);
        hud.bossText = Text(bossGroup.transform, "Boss Text", new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(800, 40), 28, TextAlignmentOptions.Top);

        // Status (outside the boss group), panel, prompt
        hud.statusText = Text(root, "Status Text", new Vector2(0.5f, 1), new Vector2(0, -125), new Vector2(1000, 40), 26, TextAlignmentOptions.Top);
        hud.panelText = Text(root, "Panel Text", new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(1300, 260), 30, TextAlignmentOptions.BottomLeft);
        hud.promptText = Text(root, "Prompt Text", new Vector2(0.5f, 0), new Vector2(0, 96), new Vector2(900, 50), 28, TextAlignmentOptions.Bottom);
    }

    static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static TMP_Text Text(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
    {
        RectTransform rt = Rect(parent, name, anchor, pos, size);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = fontSize;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.outlineWidth = 0.2f;
        t.text = "";
        return t;
    }

    static void Bar(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color fill, Sprite sprite, out Image fillImage)
    {
        RectTransform back = Rect(parent, name + " Background", anchor, pos, size);
        var bg = back.gameObject.AddComponent<Image>();
        bg.sprite = sprite;
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0, 0, 0, 0.55f);

        RectTransform front = Rect(back, name + " Fill", new Vector2(0.5f, 0.5f), Vector2.zero, size);
        Stretch(front);
        fillImage = front.gameObject.AddComponent<Image>();
        fillImage.sprite = sprite;
        fillImage.color = fill;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 1f;
    }
}
