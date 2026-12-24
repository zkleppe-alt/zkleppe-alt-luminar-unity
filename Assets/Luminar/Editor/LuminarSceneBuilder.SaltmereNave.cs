using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 13: Saltmere's nave, the sanctum at the top of the sea-caves (chapter 3's last fight).
// The browser's sanctum for chapel 2 (15 x 11 tiles): a flooded nave, the sea over the whole floor, and nine
// counting-stones standing out of it in three rows of three (each 3 x 2 tiles), the altar at the head. The Tide Specter
// keeps it (480 HP, level 8). It sinks into the flood (your blade cuts only water), circles you as a fin, and lunges up
// where you stand: be up on a stone and it strikes the rock and is stunned. Its tidal wall breaks only on a stone.
// As it loses, the water takes the stones one by one, outside in, until only the middle one is left.
// General Caleb hangs in the old bell-nets over the altar until it falls; then he comes down, asks his question
// (the Image of God), blesses you (chapel:2) and his gauntlets appear by the altar. The way in is the stair up from
// the brothers' rest in the sea-caves; the way out, once blessed, is the west door into Saltmere's churchyard.
public static partial class LuminarSceneBuilder
{
    const float NaveWater = 0.18f;   // the flood over the nave floor (ankle-deep; the stones stand 0.28 high)

    [MenuItem("Luminar/13. Build Saltmere Sanctum (the Tide Specter + General Caleb)", priority = 13)]
    public static void BuildSaltmereSanctum()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.10f, 0.13f, 0.14f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 12f; RenderSettings.fogEndDistance = 40f;
        RenderSettings.fogColor = new Color(0.03f, 0.07f, 0.08f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.07f, 0.08f); }

        cata = new GameObject("Saltmere Sanctum").transform;
        cStone = kStone = Matte("Salt Nave Stone", new Color(0.56f, 0.56f, 0.52f));
        cFloor = kFloor = Matte("Salt Nave Floor", new Color(0.36f, 0.38f, 0.36f));
        cDark = kDark = Matte("Salt Nave Dark", new Color(0.22f, 0.24f, 0.24f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cWood = Matte("Sea-cave Timber", new Color(0.38f, 0.28f, 0.18f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        Material net = Matte("Old Net", new Color(0.42f, 0.38f, 0.29f));
        Material weed = Matte("Sea Weed", new Color(0.20f, 0.32f, 0.20f));
        Material water = Glow("Salt Nave Flood", new Color(0.12f, 0.36f, 0.40f), 0.5f);
        Material ledger = Matte("Counting-stone", new Color(0.62f, 0.60f, 0.54f));
        Material tally = Matte("Counting-stone Tally", new Color(0.26f, 0.25f, 0.23f));
        Material banner = Matte("Salt Nave Banner", new Color(0.13f, 0.30f, 0.34f));
        Material seaFire = Glow("Salt Nave Lamp", new Color(0.50f, 0.95f, 0.90f), 2.2f);
        Material specterFire = Glow("Tide Specter Fire", new Color(0.40f, 1f, 0.85f), 3f);
        Material foam = Glow("Tide Specter Foam", new Color(0.85f, 0.97f, 1f), 0.8f);

        // ----- the stair up from the sea-caves, and the gate -----
        CRoom("The Nave Stair", -2f, -8f, 2f, 0f, 0f, 4.2f, gaps: new[] { new Gap('N', 0f, 3f, 3.6f) });
        for (int i = 0; i < 6; i++)   // the last steps up out of the caves, at the south end
            CB("Stair Step", -1.6f, -0.25f * (6 - i) - 0.2f, -8f + i * 0.35f, 1.6f, -0.25f * (6 - i), -7.65f + i * 0.35f, cFloor, false);
        var down = new GameObject("Down to the Sea-caves"); down.transform.SetParent(cata, false); down.transform.position = new Vector3(0, 0, -7f);
        var downPoint = down.AddComponent<LuminarUsePoint>();
        downPoint.action = LuminarUsePoint.ActionKind.Enter; downPoint.label = "the stair down to the sea-caves"; downPoint.scene = SeaCavesScene; downPoint.arriveAt = "Nave Stair Foot"; downPoint.reach = 1.8f;
        cPoints.Add(downPoint);
        ColdTorch(new Vector3(-1.85f, 2.4f, -4f), 90f, seaFire); ColdTorch(new Vector3(1.85f, 2.4f, -4f), -90f, seaFire);
        var gate = new GameObject("The Sanctum Gate (portcullis)");
        gate.transform.SetParent(cata, false);
        for (float x = -1.35f; x <= 1.36f; x += 0.3f) { var b = Solid("Gate Bar", gate.transform, new Vector3(x, 1.8f, 0f), new Vector3(0.1f, 3.6f, 0.1f), Quaternion.identity, cIron); Object.DestroyImmediate(b.GetComponent<Collider>()); }
        for (float y = 0.5f; y < 3.5f; y += 0.9f) { var r = Solid("Gate Rail", gate.transform, new Vector3(0, y, 0f), new Vector3(3f, 0.1f, 0.12f), Quaternion.identity, cIron); Object.DestroyImmediate(r.GetComponent<Collider>()); }
        var gateBlock = Solid("Gate Blocker", gate.transform, new Vector3(0, 1.8f, 0f), new Vector3(3f, 3.6f, 0.3f), Quaternion.identity, cStone, cWall);
        gateBlock.GetComponent<Renderer>().enabled = false;

        // ----- the nave: 19.5 x 16.5 m, 10 high; the flooded floor (13 x 9 tiles) and the apse with the altar -----
        CRoom("Saltmere's Nave", -9.75f, 0f, 9.75f, 16.5f, 0f, 10f, gaps: new[] { new Gap('S', 0f, 3f, 3.6f), new Gap('W', 15f, 2.4f, 3.4f) });
        var flood = Solid("The Flood", cata, new Vector3(0, NaveWater, 8.25f), new Vector3(19.5f, 0.03f, 16.5f), Quaternion.identity, water);
        Object.DestroyImmediate(flood.GetComponent<Collider>());
        // the nine counting-stones: tile (c, r) of the browser's grid is x -9.75 + (c-1)*1.5, z 13.5 - r*1.5 (rows 1..9).
        // Listed in the browser's order: the water takes them first to last; the middle one (last) is never taken.
        var stoneCells = new (int c, int r)[] { (2, 2), (10, 2), (2, 8), (10, 8), (2, 5), (10, 5), (6, 2), (6, 8), (6, 5) };
        var stones = new List<Transform>();
        foreach (var (c, r) in stoneCells)
        {
            float x0 = -9.75f + (c - 1) * 1.5f, z1 = 13.5f - (r - 1) * 1.5f;   // west edge; north edge of the 2-row stone
            var centre = new Vector3(x0 + 2.25f, 0.04f, z1 - 1.5f);           // 4.5 x 3 m, top 0.28 (a step up out of the water)
            var s = Solid("Counting-stone", cata, centre, new Vector3(4.5f, 0.48f, 3f), Quaternion.identity, ledger);
            s.isStatic = false;
            for (int k = 0; k < 6; k++)   // the tallies cut in its top, the way the ledgers counted (they sink with it)
            {
                var t = Solid("Tally", cata, centre + new Vector3(-1.4f + k * 0.4f + (k == 5 ? 0.4f : 0f), 0.241f, 0f), new Vector3(0.08f, 0.01f, 1.4f), Quaternion.identity, tally);
                Object.DestroyImmediate(t.GetComponent<Collider>());
                t.isStatic = false; t.transform.SetParent(s.transform, true);
            }
            stones.Add(s.transform);
        }
        // the apse: the dais, the altar, the ledger on it
        CB("Altar Dais", -3.5f, 0f, 13.8f, 3.5f, 0.4f, 16.5f, cDark);
        CB("Altar", -1.3f, 0.4f, 15.2f, 1.3f, 1.45f, 16.1f, cStone);
        CB("Altar Top", -1.45f, 1.45f, 15.1f, 1.45f, 1.6f, 16.2f, cDark);
        CB("Altar Step", -2.5f, 0f, 13.3f, 2.5f, 0.2f, 13.8f, cDark);
        var book = Solid("The Ledger (open)", cata, new Vector3(0, 1.64f, 15.6f), new Vector3(0.7f, 0.06f, 0.5f), Quaternion.Euler(0, 4f, 0), Matte("Ledger Pages", new Color(0.86f, 0.82f, 0.70f)));
        Object.DestroyImmediate(book.GetComponent<Collider>());
        // the bell-rope from the vault, cut short: Caleb rang the tides from here
        var rope = Solid("Bell Rope (cut)", cata, new Vector3(4.2f, 7.5f, 15.4f), new Vector3(0.06f, 5f, 0.06f), Quaternion.identity, net); Object.DestroyImmediate(rope.GetComponent<Collider>());
        var sally = Solid("Bell Sally", cata, new Vector3(4.2f, 5.4f, 15.4f), new Vector3(0.14f, 0.5f, 0.14f), Quaternion.identity, Matte("Bell Sally Red", new Color(0.55f, 0.16f, 0.14f))); Object.DestroyImmediate(sally.GetComponent<Collider>());
        // nets hung from the vault, weed drifting on the flood, lamps of sea-fire, banners of Saltmere (the gull)
        foreach (var (x, z, len) in new[] { (-8.6f, 3f, 4f), (-8.6f, 9f, 5.5f), (8.6f, 4.5f, 5f), (8.6f, 10.5f, 3.5f), (-4.5f, 8.2f, 3f), (4.5f, 8.2f, 3f) })
        {
            var n = Solid("Hanging Net", cata, new Vector3(x, 10f - len / 2, z), new Vector3(0.04f, len, 1.6f), Quaternion.Euler(0, x < 0 ? 8f : -8f, 0), net); Object.DestroyImmediate(n.GetComponent<Collider>());
            var cork = Solid("Net Cork", cata, new Vector3(x, 10f - len, z), new Vector3(0.12f, 0.12f, 1.7f), Quaternion.identity, cWood); Object.DestroyImmediate(cork.GetComponent<Collider>());
        }
        foreach (var (x, z, a) in new[] { (-5.2f, 4f, 20f), (5.4f, 1.2f, 70f), (-0.2f, 9.2f, 110f), (8.9f, 7.6f, 30f), (-8.9f, 6.4f, 150f) })
        { var w = Solid("Drifting Weed", cata, new Vector3(x, NaveWater + 0.02f, z), new Vector3(1.1f, 0.02f, 0.35f), Quaternion.Euler(0, a, 0), weed); Object.DestroyImmediate(w.GetComponent<Collider>()); }
        foreach (int sd in new[] { -1, 1 })
            foreach (float z in new[] { 3f, 8.25f, 13.5f })
            {
                if (sd < 0 && z > 12f) { ColdTorch(new Vector3(-9.55f, 3.2f, 12.6f), 90f, seaFire); continue; }   // the west door is here
                var bn = Solid("Banner", cata, new Vector3(sd * 9.67f, 5.2f, z), new Vector3(0.05f, 3.4f, 1.4f), Quaternion.identity, banner); Object.DestroyImmediate(bn.GetComponent<Collider>());
                var gull = Solid("Banner Gull", cata, new Vector3(sd * 9.64f, 5.8f, z), new Vector3(0.03f, 0.18f, 0.9f), Quaternion.Euler(14f, 0, 0), cBone); Object.DestroyImmediate(gull.GetComponent<Collider>());
                ColdTorch(new Vector3(sd * 9.55f, 3.2f, z + 2.6f), sd < 0 ? 90f : -90f, seaFire);
            }
        // along the walls, out of the fight: barrels and coiled rope at the head, a ledger-chest
        foreach (var (x, z) in new[] { (-8.9f, 0.7f), (8.9f, 0.7f), (8.9f, 15.6f), (8.0f, 15.8f) }) CB("Salt Barrel", x - 0.4f, 0f, z - 0.4f, x + 0.4f, 0.95f, z + 0.4f, cWood);
        for (int i = 0; i < 4; i++) { var co = Solid("Coiled Rope", cata, new Vector3(6.6f, 0.06f + i * 0.07f, 15.4f), new Vector3(0.9f - i * 0.12f, 0.07f, 0.9f - i * 0.12f), Quaternion.Euler(0, i * 23f, 0), net); Object.DestroyImmediate(co.GetComponent<Collider>()); }
        var naveGlow = new GameObject("Nave Glow").AddComponent<Light>();
        naveGlow.transform.SetParent(cata, false); naveGlow.transform.position = new Vector3(0, 7.5f, 7f);
        naveGlow.type = LightType.Point; naveGlow.range = 22f; naveGlow.intensity = 0.8f; naveGlow.color = new Color(0.7f, 0.92f, 0.95f);
        var altarLight = new GameObject("Altar Light").AddComponent<Light>();
        altarLight.transform.SetParent(cata, false); altarLight.transform.position = new Vector3(0, 6f, 14f);
        altarLight.type = LightType.Spot; altarLight.range = 14f; altarLight.spotAngle = 50f; altarLight.intensity = 3f; altarLight.color = new Color(0.85f, 0.95f, 1f);
        altarLight.transform.rotation = Quaternion.Euler(80f, 0, 0);

        // ----- General Caleb: hung in the old bell-nets over the altar, and (later) set down before it -----
        var chained = new GameObject("General Caleb (in the nets)"); chained.transform.SetParent(cata, false);
        GameObject calebHung = Npc("General Caleb", new Vector3(0, 4.2f, 15.6f), null, 1f, "soldier");
        calebHung.transform.SetParent(chained.transform, true); calebHung.transform.rotation = Quaternion.Euler(0, 180f, 0);
        var wrap = Solid("Net Wrapped Round Him", chained.transform, new Vector3(0, 5.0f, 15.6f), new Vector3(0.9f, 1.9f, 0.7f), Quaternion.identity, net);
        Object.DestroyImmediate(wrap.GetComponent<Collider>());
        foreach (var (dx, ex) in new[] { (-0.3f, -2.4f), (0.3f, 2.4f), (0f, 0f) })
        {
            Vector3 from = new Vector3(dx, 5.9f, 15.6f), to = new Vector3(ex, 10f, 15.6f);
            var line = Solid("Net Line", chained.transform, (from + to) / 2, new Vector3(0.05f, Vector3.Distance(from, to), 0.05f), Quaternion.FromToRotation(Vector3.up, to - from), net);
            Object.DestroyImmediate(line.GetComponent<Collider>());
        }
        var freed = new GameObject("General Caleb (freed)"); freed.transform.SetParent(cata, false);
        GameObject caleb = Npc("General Caleb", new Vector3(0, 0.4f, 14.4f), null, 1f, "soldier");
        caleb.transform.SetParent(freed.transform, true); caleb.transform.rotation = Quaternion.Euler(0, 180f, 0);
        var cut = Solid("Cut Net", freed.transform, new Vector3(1.3f, 0.43f, 15.0f), new Vector3(1.2f, 0.05f, 0.8f), Quaternion.Euler(0, 25f, 0), net); Object.DestroyImmediate(cut.GetComponent<Collider>());

        // ----- the Tide Specter: a drowned thing in weed, sea-green fire for a face, a trident -----
        Material cloak = Mat("Tide Specter Body", new Color(0.16f, 0.36f, 0.38f));
        GameObject guardian = Actor("Guardian - Tide Specter", new Vector3(0, 0, 8.25f), cloak);
        var guardianHealth = guardian.AddComponent<LuminarHealth>();
        guardianHealth.maxHP = 480;
        guardian.transform.localScale = Vector3.one * 1.5f;
        guardian.transform.rotation = Quaternion.Euler(0, 180f, 0);
        Transform gv = guardian.transform;
        float H = LuminarScale.KnightHeight;
        Bit(gv, "Hood", new Vector3(0, H * 0.93f, 0.02f), new Vector3(0.6f, 0.5f, 0.6f), cloak);
        Bit(gv, "Face Fire", new Vector3(0, H * 0.92f, 0.3f), new Vector3(0.32f, 0.2f, 0.04f), specterFire);
        for (int i = 0; i < 8; i++)   // weed hanging off it, all round
        {
            float a = i * 45f * Mathf.Deg2Rad;
            Bit(gv, "Weed Strand", new Vector3(Mathf.Sin(a) * 0.3f, H * (0.3f + 0.08f * (i % 3)), Mathf.Cos(a) * 0.3f), new Vector3(0.08f, 0.55f, 0.05f), weed);
        }
        Bit(gv, "Shell Crown", new Vector3(0, H * 1.14f, 0), new Vector3(0.5f, 0.1f, 0.5f), cBone);
        Bit(gv, "Trident Shaft", new Vector3(0.45f, H * 0.6f, 0.2f), new Vector3(0.06f, 1.9f, 0.06f), cIron);
        Bit(gv, "Trident Head", new Vector3(0.45f, H * 1.17f, 0.2f), new Vector3(0.36f, 0.05f, 0.05f), cIron);
        foreach (float dx in new[] { -0.16f, 0f, 0.16f }) Bit(gv, "Trident Prong", new Vector3(0.45f + dx, H * 1.27f, 0.2f), new Vector3(0.04f, 0.26f, 0.04f), cIron);
        var specterLight = new GameObject("Specter Fire Light").AddComponent<Light>();
        specterLight.transform.SetParent(gv, false); specterLight.transform.localPosition = new Vector3(0, H * 0.95f, 0.5f);
        specterLight.type = LightType.Point; specterLight.range = 5f; specterLight.intensity = 1.6f; specterLight.color = new Color(0.4f, 1f, 0.85f);
        // what it shows: the ring (the spin, and where it will lunge up), the trident's line, its fin, the tidal wall, the whirlpool
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name = "Strike Ring";
        Object.DestroyImmediate(ring.GetComponent<Collider>()); ring.GetComponent<Renderer>().sharedMaterial = Glow("Tide Specter Ring", new Color(0.4f, 1f, 0.85f), 1.2f);
        ring.transform.SetParent(cata, false);
        var lash = GameObject.CreatePrimitive(PrimitiveType.Cube); lash.name = "Trident Line";
        Object.DestroyImmediate(lash.GetComponent<Collider>()); lash.GetComponent<Renderer>().sharedMaterial = Glow("Tide Specter Line", new Color(1f, 0.35f, 0.3f), 1.0f);
        lash.transform.SetParent(cata, false);
        var fin = new GameObject("Specter Fin"); fin.transform.SetParent(cata, false); fin.transform.position = new Vector3(0, NaveWater, 8.25f);
        var finBlade = Solid("Fin", fin.transform, new Vector3(0, NaveWater + 0.3f, 8.25f), new Vector3(0.08f, 0.6f, 0.5f), Quaternion.Euler(-20f, 0, 0), cloak); Object.DestroyImmediate(finBlade.GetComponent<Collider>());
        var wake = Solid("Wake", fin.transform, new Vector3(0, NaveWater + 0.02f, 8.25f), new Vector3(1.1f, 0.02f, 1.1f), Quaternion.identity, foam); Object.DestroyImmediate(wake.GetComponent<Collider>());
        var wave = GameObject.CreatePrimitive(PrimitiveType.Cube); wave.name = "Tidal Wall";
        Object.DestroyImmediate(wave.GetComponent<Collider>()); wave.GetComponent<Renderer>().sharedMaterial = Glow("Tidal Wall Water", new Color(0.25f, 0.66f, 0.72f), 0.9f);
        wave.transform.SetParent(cata, false);
        var pool = new GameObject("Whirlpool"); pool.transform.SetParent(cata, false); pool.transform.position = new Vector3(0, NaveWater + 0.02f, 8.25f);
        for (int i = 0; i < 3; i++)
        {
            var pr = GameObject.CreatePrimitive(PrimitiveType.Cylinder); pr.name = "Whirl Ring"; Object.DestroyImmediate(pr.GetComponent<Collider>());
            pr.GetComponent<Renderer>().sharedMaterial = i == 1 ? foam : water; pr.transform.SetParent(pool.transform, false);
            pr.transform.localPosition = Vector3.up * (0.01f * i); pr.transform.localScale = new Vector3(5f - i * 1.6f, 0.01f, 5f - i * 1.6f);
        }
        foreach (var o in new[] { fin, wave, pool }) o.SetActive(false);

        // ----- the knight, the encounter -----
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, -5.5f));
        Wire(knight, new LuminarClaw[0], cWall);
        knight.enemy = null;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        knight.interactions = interactor;
        knight.showDebugHud = false;
        ApplySaltmereArrival(knight);

        var encounter = new GameObject("Chapel Encounter").AddComponent<LuminarChapelEncounter>();
        encounter.player = knight;
        encounter.guardianHealth = guardianHealth;
        encounter.tellMesh = guardian.transform.Find("Visual").GetComponent<MeshRenderer>();
        encounter.walls = 1 << cWall;
        encounter.guardianLevel = 8;
        encounter.chapelIndex = 2; encounter.style = 2;
        encounter.bossName = "Tide Specter"; encounter.generalName = "General Caleb"; encounter.townName = "Saltmere"; encounter.rewardId = "gauntlets_caleb";
        encounter.tune = 0.75f;
        encounter.introLines = new[] {
            "The Tide Specter holds Saltmere's chapel. Over the altar, General Caleb hangs in the old bell-nets.",
            "It comes and goes like the water. When it sinks, your blade cuts only water: watch the fin, and when the water bulges under you, be up on a counting-stone. It will strike the rock.",
            "Its tidal wall breaks only on a stone. As it loses, the water takes the stones, one by one. Strike when it has spent itself." };
        encounter.trialTitle = "General Caleb's trial\nWhat does the Imago Dei (the Image of God) in man primarily refer to?";
        encounter.answers = new[] { "That humans physically resemble God in their bodies", "That humans are rational, moral, relational beings who reflect God's character and represent Him", "That only Adam and Eve bore God's image, before the fall", "That only the immortal soul is made in God's image" };
        encounter.rightAnswer = 1;
        encounter.wrongLines = new[] { "No. Think on the names on the stones below, knight. What is it in a man that God made like Himself?" };
        encounter.rightLines = new[] {
            "Yes. “So God created man in his own image, in the image of God created he him; male and female created he them.” (Genesis 1:27)",
            "We reason, we choose the right, we love, and we stand for Him in the world He made. Every one of those names in the caves bore that image. I counted them as numbers.",
            "Kneel, knight, and receive the blessing. (E / Y)" };
        encounter.gate = gate;
        chained.AddComponent<LuminarGeneralFall>();   // held on the wall; when the guardian falls, the binding breaks and he comes down (LuminarGeneralFall)
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed;
        encounter.ring = ring.transform; encounter.lashLine = lash.transform;
        encounter.stones = stones.ToArray();
        encounter.fin = fin.transform; encounter.wave = wave.transform; encounter.pool = pool.transform;
        knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Gate Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, -1.35f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the sanctum"; gatePoint.reach = 1.6f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var calebUse = new GameObject("General Caleb Use"); calebUse.transform.SetParent(freed.transform, false); calebUse.transform.position = new Vector3(0, 0, 13f);
        var calebPoint = calebUse.AddComponent<LuminarUsePoint>();
        calebPoint.action = LuminarUsePoint.ActionKind.General; calebPoint.label = "General Caleb"; calebPoint.chapel = encounter; calebPoint.reach = 2.2f;
        var exitUse = new GameObject("Out to Saltmere"); exitUse.transform.SetParent(cata, false); exitUse.transform.position = new Vector3(-8.9f, 0, 15f);
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "Saltmere (the west door, to the churchyard)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "Chapel Arrival 2";
        exitPoint.blessingRequired = true; exitPoint.chapel = encounter; exitPoint.reach = 1.8f;
        CRoom("The West Door", -12.25f, 13.8f, -9.75f, 16.2f, 0f, 3.4f, skip: "E", onMap: false);
        CB("West Door (shut)", -12.35f, 0f, 13.8f, -12.15f, 3.4f, 16.2f, Matte("Salt Nave Door", new Color(0.33f, 0.22f, 0.13f)));

        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:2";
        rewardHolder.transform.SetParent(cata, false);
        var keep = cata; cata = rewardHolder.transform;
        var reward = MakeChest("caleb-gauntlets", LuminarChest.Contents.CalebGauntlets, new Vector3(-5.6f, 0f, 15.4f), 90f, 180);
        reward.dungeon = "chapel2";
        cata = keep;

        interactor.points = new[] { gatePoint, calebPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, "SaltmereSanctum");
        Debug.Log("[Luminar] Saltmere's nave built: the Tide Specter, the counting-stones, General Caleb, the way down to the sea-caves and out to the churchyard.");
    }

    // what a knight has on reaching the nave after Hearthvale, Ironhold and the sea-caves (only used when the scene is
    // played on its own; coming up the stair, the save's knight is loaded instead)
    static void ApplySaltmereArrival(LuminarKnight knight)
    {
        knight.level = 8;
        knight.GetComponent<LuminarHealth>().maxHP = 100 + 7 * 12 + 8;   // 192, with Miriam's breastplate
        knight.attack = 12 + 7 * 3 + 6;                                  // 39, with General Aiden's blade
        knight.defense = (int)(1.5f * 7) + 8;                            // 18
        knight.potions = 4;
        knight.potionHeal = 40;
    }
}
