using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 28: the Desecrated Cathedral's nave on Hellgate's Citadel, up the long stair from the Brothers' Watch in the
// pilgrims' ossuary (chapter 10's last fight). A great cathedral gone black with old fire, violet light where its glass
// was, the pilgrims' banners burnt to rags, pools of void in its floor. In the middle of it, the Void Champion: it drains
// your hope while you hold back and gives it back while you strike, and its voids offer you rest and mend it instead
// (encounter style 9). General Michael hangs in chains of void over the altar; then his question (the Christian hope of
// resurrection), the blessing (chapel:9), his armour, and the way out onto the Citadel.
public static partial class LuminarSceneBuilder
{
    const float VNW = 12f, VND = 26f, VNH = 18f;   // half-width, depth and height of the nave

    [MenuItem("Luminar/28. Build Hellgate Sanctum (the Void Champion + General Michael)", priority = 28)]
    public static void BuildHellgateSanctum()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.12f, 0.10f, 0.14f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 9f; RenderSettings.fogEndDistance = 42f;
        RenderSettings.fogColor = new Color(0.07f, 0.05f, 0.09f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.035f, 0.04f); }

        cata = new GameObject("Hellgate Sanctum").transform;
        cStone = kStone = Matte("Cathedral Stone (fire-blackened)", new Color(0.20f, 0.18f, 0.18f));
        cFloor = kFloor = Matte("Cathedral Flags (scorched)", new Color(0.26f, 0.24f, 0.23f));
        cDark = kDark = Matte("Chapel Shadow", new Color(0.09f, 0.10f, 0.11f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cWood = Matte("Chapel Oak (dark)", new Color(0.24f, 0.19f, 0.14f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        Material rag = Matte("Burnt Banner", new Color(0.22f, 0.18f, 0.16f)), silver = Mat("Hellgate Gold", new Color(0.80f, 0.64f, 0.30f));
        Material violetGlass = Glow("Violet where the Glass was", new Color(0.50f, 0.25f, 0.75f), 1.2f), voidM = Glow("The Void (a pool)", new Color(0.18f, 0.06f, 0.30f), 0.9f);
        Material voidChain = Glow("Chain of Void", new Color(0.30f, 0.12f, 0.50f), 1.2f), orbM = Glow("Dark Orb", new Color(0.45f, 0.20f, 0.75f), 2.0f);
        Material plate = Mat("The Champion's Plate", new Color(0.07f, 0.06f, 0.08f)), crack = Glow("The Void through its Cracks", new Color(0.55f, 0.28f, 0.90f), 2.4f);

        // ----- the stair up from the barrow, and the sanctum gate -----
        CRoom("The Ossuary Stair Head", -2f, -8f, 2f, 0f, 0f, 4.2f, gaps: new[] { new Gap('N', 0f, 3f, 3.6f) });
        var down = new GameObject("Down to the Ossuary"); down.transform.SetParent(cata, false); down.transform.position = new Vector3(0, 0, -7f);
        var downPoint = down.AddComponent<LuminarUsePoint>();
        downPoint.action = LuminarUsePoint.ActionKind.Enter; downPoint.label = "the long stair down to the pilgrims' ossuary"; downPoint.scene = HellOssuaryScene; downPoint.arriveAt = "Nave Stair Foot"; downPoint.reach = 1.8f;
        cPoints.Add(downPoint);
        var head = new GameObject("Ossuary Stair Head"); head.transform.SetParent(cata, false); head.transform.SetPositionAndRotation(new Vector3(0, 0.05f, -5.5f), Quaternion.identity);
        foreach (int s in new[] { -1, 1 }) { var f = Flame(cata, Vector3.zero, 0.14f, 6f); f.transform.position = new Vector3(s * 1.85f, 2.4f, -4f); }
        var gate = new GameObject("The Sanctum Gate");
        gate.transform.SetParent(cata, false);
        for (int k = 0; k < 9; k++) { var b = Solid("Gate Bar", gate.transform, new Vector3(-1.4f + k * 0.35f, 1.8f, 0f), new Vector3(0.1f, 3.6f, 0.1f), Quaternion.identity, k % 2 == 0 ? silver : cIron); Object.DestroyImmediate(b.GetComponent<Collider>()); }
        { var b = Solid("Gate Rail", gate.transform, new Vector3(0, 3.4f, 0f), new Vector3(3.1f, 0.14f, 0.14f), Quaternion.identity, cIron); Object.DestroyImmediate(b.GetComponent<Collider>()); }
        var gateBlock = Solid("Gate Blocker", gate.transform, new Vector3(0, 1.8f, 0f), new Vector3(3f, 3.6f, 0.3f), Quaternion.identity, cStone, cWall);
        gateBlock.GetComponent<Renderer>().enabled = false;

        // ----- the nave: 24 x 26 m, 18 high; round piers, the glass gone and violet light where it was, the banners burnt to rags -----
        CRoom("The Desecrated Cathedral's Nave", -VNW, 0f, VNW, VND, 0f, VNH, gaps: new[] { new Gap('S', 0f, 3f, 3.6f), new Gap('W', 23.5f, 2.4f, 3.4f) });
        foreach (int sd in new[] { -1, 1 })
        {
            for (float z = 2.5f; z < VND - 3f; z += 3.8f)
            {
                Column(cata, "Pier (fire-blackened)", new Vector3(sd * (VNW - 2.6f), 0f, z), 1.3f, 8.5f, cStone);
                CB("Arcade Spandrel", sd * (VNW - 2.6f) - 0.6f, 8.5f, z - 1.9f, sd * (VNW - 2.6f) + 0.6f, 10.5f, z + 1.9f, cStone, false);
                var w = Solid("Window (the glass gone, violet in it)", cata, new Vector3(sd * (VNW - 0.03f), 13.5f, z + 1.9f), new Vector3(0.05f, 3.6f, 1.4f), Quaternion.identity, violetGlass); Object.DestroyImmediate(w.GetComponent<Collider>());
                var bn = Solid("Pilgrims' Banner (burnt to a rag)", cata, new Vector3(sd * (VNW - 2.6f), 6.4f, z), new Vector3(1.1f, 1.6f, 0.04f), Quaternion.Euler(0, 90, (z * 7) % 10 - 5), rag); Object.DestroyImmediate(bn.GetComponent<Collider>());
            }
        }
        for (float z = 1.5f; z < VND; z += 3f)
        { var bm = Solid("Charred Tie-beam", cata, new Vector3(0, VNH - 0.6f, z), new Vector3(VNW * 2f, 0.45f, 0.45f), Quaternion.Euler(0, 0, (z * 13) % 6 - 3), cDark); Object.DestroyImmediate(bm.GetComponent<Collider>()); }
        // the benches, overturned
        for (int k = 0; k < 8; k++)
        {
            float x = (k % 2 == 0 ? -1 : 1) * (2.5f + (k * 37 % 4) * 0.9f), z = 3f + k * 1.6f;
            var bench = Solid("Burnt Bench", cata, new Vector3(x, 0.25f, z), new Vector3(3.0f, 0.4f, 0.5f), Quaternion.Euler(0, (k * 53) % 60 - 30, k % 3 == 0 ? 75 : 0), cDark);
            Object.DestroyImmediate(bench.GetComponent<Collider>());
        }
        // the altar on its dais; over it, the General in chains of shadow
        CB("Altar Dais", -3.5f, 0f, VND - 3.5f, 3.5f, 0.4f, VND, cDark);
        CB("Altar", -1.3f, 0.4f, VND - 2.4f, 1.3f, 1.4f, VND - 1.4f, cStone);
        CB("Altar Top", -1.45f, 1.4f, VND - 2.5f, 1.45f, 1.55f, VND - 1.3f, Matte("Altar Linen", new Color(0.88f, 0.86f, 0.82f)));
        CB("Altar Frontal (burnt)", -1.3f, 0.5f, VND - 2.44f, 1.3f, 1.35f, VND - 2.4f, rag, false);
        CB("Altar Step", -2.5f, 0f, VND - 4f, 2.5f, 0.2f, VND - 3.5f, cDark);
        { var c = Solid("Altar Lantern (out)", cata, new Vector3(0, 1.8f, VND - 1.9f), new Vector3(0.24f, 0.36f, 0.24f), Quaternion.identity, cIron); Object.DestroyImmediate(c.GetComponent<Collider>()); }
        CB("Apse Cross", -0.2f, 5.5f, VND - 0.25f, 0.2f, 10f, VND - 0.1f, silver, false);
        CB("Apse Cross Arm", -1.4f, 8.4f, VND - 0.25f, 1.4f, 8.8f, VND - 0.1f, silver, false);
        var naveGlow = new GameObject("Nave Light (violet)").AddComponent<Light>();
        naveGlow.transform.SetParent(cata, false); naveGlow.transform.position = new Vector3(0, 11f, 11f);
        naveGlow.type = LightType.Point; naveGlow.range = 34f; naveGlow.intensity = 0.9f; naveGlow.color = new Color(0.66f, 0.52f, 0.90f);
        foreach (int sd in new[] { -1, 1 }) { var f = Flame(cata, Vector3.zero, 0.12f, 7f); f.transform.position = new Vector3(sd * 2.6f, 1.6f, VND - 3.8f); }
        var altarLight = new GameObject("Altar Light").AddComponent<Light>();
        altarLight.transform.SetParent(cata, false); altarLight.transform.position = new Vector3(0, 9f, VND - 3.5f);
        altarLight.type = LightType.Spot; altarLight.range = 16f; altarLight.spotAngle = 50f; altarLight.intensity = 1.8f; altarLight.color = new Color(0.9f, 0.86f, 0.8f);
        altarLight.transform.rotation = Quaternion.Euler(80f, 0, 0);

        // ----- General Michael: hanging in chains of void over the altar, and (later) set down before it -----
        float gz = VND - 1.7f;
        var chained = new GameObject("General Michael (in chains)"); chained.transform.SetParent(cata, false);
        GameObject samHung = Npc("General Michael", new Vector3(0, 4.6f, gz), null, 1f, "soldier");
        samHung.transform.SetParent(chained.transform, true); samHung.transform.rotation = Quaternion.Euler(0, 180f, 0);
        foreach (var (dx, dy, ex) in new[] { (-0.35f, 1.5f, -2.6f), (0.35f, 1.5f, 2.6f), (-0.2f, 0.4f, -1.6f), (0.2f, 0.4f, 1.6f) })
        {
            Vector3 from = new Vector3(dx, 4.6f + dy, gz), to = new Vector3(ex, VNH, gz + 0.5f);
            var link = Solid("Chain of Void", chained.transform, (from + to) / 2, new Vector3(0.12f, Vector3.Distance(from, to), 0.12f), Quaternion.FromToRotation(Vector3.up, to - from), voidChain);
            Object.DestroyImmediate(link.GetComponent<Collider>());
        }
        var freed = new GameObject("General Michael (freed)"); freed.transform.SetParent(cata, false);
        GameObject sam = Npc("General Michael", new Vector3(0, 0.4f, VND - 3.0f), null, 1f, "soldier");
        sam.transform.SetParent(freed.transform, true); sam.transform.rotation = Quaternion.Euler(0, 180f, 0);

        // ----- the Void Champion: a great black knight, the void showing violet through the cracks in its plate -----
        GameObject guardian = Actor("Guardian - The Void Champion", new Vector3(0, 0, 13f), plate);
        var guardianHealth = guardian.AddComponent<LuminarHealth>();
        guardianHealth.maxHP = 900;
        guardian.transform.localScale = Vector3.one * 1.3f;
        guardian.transform.rotation = Quaternion.Euler(0, 180f, 0);
        {
            Transform gv = guardian.transform; float H = LuminarScale.KnightHeight;
            Bit(gv, "Great Helm", new Vector3(0, H * 0.93f, 0), new Vector3(0.38f, 0.4f, 0.4f), plate);
            Bit(gv, "Eye-slit (void)", new Vector3(0, H * 0.94f, 0.2f), new Vector3(0.24f, 0.04f, 0.03f), crack);
            foreach (int sd in new[] { -1, 1 }) Bit(gv, "Pauldron", new Vector3(sd * 0.4f, H * 0.8f, 0), new Vector3(0.28f, 0.2f, 0.34f), plate);
            for (int k = 0; k < 7; k++) Bit(gv, "Crack (the void showing through)", new Vector3(((k * 37) % 5 - 2) * 0.12f, H * (0.3f + (k % 4) * 0.15f), 0.27f), new Vector3(0.03f, 0.22f, 0.02f), crack);
            Bit(gv, "Cloak (torn)", new Vector3(0, H * 0.55f, -0.28f), new Vector3(0.7f, 1.05f, 0.06f), plate);
            Bit(gv, "Great Blade", new Vector3(0.55f, H * 0.55f, 0.6f), new Vector3(0.1f, 0.1f, 1.6f), plate);
            Bit(gv, "Blade's Edge (void)", new Vector3(0.55f, H * 0.55f, 0.65f), new Vector3(0.03f, 0.12f, 1.5f), crack);
            var heat = new GameObject("The Void in It").AddComponent<Light>(); heat.transform.SetParent(gv, false); heat.transform.localPosition = new Vector3(0, H * 0.7f, 0.6f);
            heat.type = LightType.Point; heat.range = 8f; heat.intensity = 1.8f; heat.color = new Color(0.6f, 0.35f, 0.95f);
        }
        var voidPools = new List<Transform>();
        for (int k = 0; k < 4; k++)
        {
            var pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder); pool.name = "A Void in the Floor " + (k + 1);
            Object.DestroyImmediate(pool.GetComponent<Collider>()); pool.GetComponent<Renderer>().sharedMaterial = voidM; pool.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            pool.transform.SetParent(cata, false); pool.transform.localScale = new Vector3(3.4f, 0.01f, 3.4f);
            var pl = new GameObject("Stillness").AddComponent<Light>(); pl.transform.SetParent(pool.transform, false); pl.transform.localPosition = new Vector3(0, 60f, 0);
            pl.type = LightType.Point; pl.range = 4f; pl.intensity = 1.2f; pl.color = new Color(0.5f, 0.3f, 0.85f); pl.shadows = LightShadows.None;
            voidPools.Add(pool.transform);
        }
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name = "The Silence (ring)";
        Object.DestroyImmediate(ring.GetComponent<Collider>()); ring.GetComponent<Renderer>().sharedMaterial = Glow("The Silence", new Color(0.35f, 0.18f, 0.6f), 1.0f);
        ring.transform.SetParent(cata, false);
        var orbs = new List<Transform>();
        for (int k = 0; k < 30; k++)
        {
            var b = new GameObject("Dark Orb " + (k + 1)).transform; b.SetParent(cata, false);
            var sh = GameObject.CreatePrimitive(PrimitiveType.Sphere); sh.name = "Orb"; sh.transform.SetParent(b, false); sh.transform.localScale = Vector3.one * 0.45f;
            Object.DestroyImmediate(sh.GetComponent<Collider>()); sh.GetComponent<Renderer>().sharedMaterial = orbM;
            b.gameObject.SetActive(false); orbs.Add(b);
        }

        // ----- the knight and the encounter -----
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, -5.5f));
        knight.enemy = null;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        knight.interactions = interactor;
        knight.showDebugHud = false;
        ApplyHellgateArrival(knight);

        var encounter = new GameObject("Chapel Encounter").AddComponent<LuminarChapelEncounter>();
        encounter.player = knight;
        encounter.guardianHealth = guardianHealth;
        encounter.tellMesh = guardian.transform.Find("Visual").GetComponent<MeshRenderer>();
        encounter.walls = 1 << cWall;
        encounter.guardianLevel = 30;
        encounter.chapelIndex = 9; encounter.style = 9;
        encounter.bossName = "the Void Champion"; encounter.generalName = "General Michael"; encounter.townName = "Hellgate"; encounter.rewardId = "armor_michael";
        encounter.tune = 0.72f;
        encounter.voids = voidPools.ToArray(); encounter.ring = ring.transform; encounter.bolts = orbs.ToArray();
        encounter.introLines = new[] {
            "The cathedral is black with old fire, and violet light stands in its windows where the glass was. In the middle of the nave waits a great knight in black plate, and the void shows through the cracks in it. Over the altar, General Michael hangs in chains of void.",
            "Michael said it in the tomb: it drains your hope while you hold back, and gives it back while you strike. Strike. And its voids will offer you rest: the pools in the floor. They mend it, not you. Do not stand in them.",
            "Its great blade comes two and three cuts at a time: guard just as each lands. When the air goes dead round it, the silence will roll out along the floor: jump it. And it throws slow dark orbs: step between them." };
        encounter.trialTitle = "General Michael's trial\nWhat is the Christian hope of resurrection?";
        encounter.answers = new[] { "The soul is immortal and escapes the body at death for eternity in heaven; the body is left behind",
                                    "At Christ's return the dead are raised bodily, the living transformed, and a new creation is established in which God dwells with His people forever",
                                    "Resurrection is a spiritual metaphor for moral renewal in this life",
                                    "Only martyrs and great saints will receive resurrection bodies; ordinary believers receive spiritual existence" };
        encounter.rightAnswer = 1;
        encounter.wrongLines = new[] { "No. That is an ending with nothing much on the other side of it, and I nearly took one of those. Look again, knight." };
        encounter.rightLines = new[] {
            "Yes. Not an escape from the world but its making new. He comes again; the dead in Christ are raised in their bodies, the living are changed, and God dwells with His people, face to face, for ever (1 Corinthians 15:51–54; 1 Thessalonians 4:16–17; Revelation 21:1–5). His rising is the firstfruits, and ours follows (1 Corinthians 15:20).",
            "I held the ending up by my own arm until I could not, and then I let the void take it. It was never mine to hold. He will bring it. I only have to keep the gate till He does, and I can sleep at night while I keep it.",
            "Kneel, knight, and receive the blessing. (E / Y)" };
        encounter.gate = gate;
        chained.AddComponent<LuminarGeneralFall>();   // held on the wall; when the guardian falls, the binding breaks and he comes down (LuminarGeneralFall)
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed;
        encounter.arenaMin = new Vector3(-VNW + 1.8f, 0f, 0.8f); encounter.arenaMax = new Vector3(VNW - 1.8f, 0f, VND - 4.5f);
        knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Gate Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, -1.35f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the sanctum"; gatePoint.reach = 1.6f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var samUse = new GameObject("General Michael Use"); samUse.transform.SetParent(freed.transform, false); samUse.transform.position = new Vector3(0, 0, VND - 4.5f);
        var samPoint = samUse.AddComponent<LuminarUsePoint>();
        samPoint.action = LuminarUsePoint.ActionKind.General; samPoint.label = "General Michael"; samPoint.chapel = encounter; samPoint.reach = 2.2f;
        var exitUse = new GameObject("Out to the Citadel"); exitUse.transform.SetParent(cata, false); exitUse.transform.position = new Vector3(-VNW + 0.9f, 0, 23.5f);
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "Hellgate (the west door, onto the Citadel)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "Chapel Arrival 9";
        exitPoint.blessingRequired = true; exitPoint.chapel = encounter; exitPoint.reach = 1.8f;
        CRoom("The West Door", -VNW - 2.5f, 22.3f, -VNW, 24.7f, 0f, 3.4f, skip: "E", onMap: false);
        CB("West Door (shut)", -VNW - 2.6f, 0f, 22.3f, -VNW - 2.4f, 3.4f, 24.7f, cWood);

        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:9";
        rewardHolder.transform.SetParent(cata, false);
        var keep = cata; cata = rewardHolder.transform;
        var reward = MakeChest("michael-armour", LuminarChest.Contents.MichaelArmour, new Vector3(-6.5f, 0f, VND - 3.2f), 90f, 340);
        reward.dungeon = "chapel9";
        cata = keep;

        interactor.points = new[] { gatePoint, samPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, HellNaveScene);
        Debug.Log("[Luminar] Hellgate's nave built: the Void Champion and its voids, General Michael, the long stair down to the ossuary and out onto the Citadel.");
    }

    // what a knight has on reaching the nave after Shadowmere (only used when the scene is played on its own)
    static void ApplyHellgateArrival(LuminarKnight knight)
    {
        knight.level = 27;
        knight.GetComponent<LuminarHealth>().maxHP = 100 + 12 * 26 + 8 + 10 + 12 + 15 + 12 + 10;   // 479, with the breastplate, helm, cloak, ring, buckler and bow
        knight.attack = 12 + 3 * 26 + 12 + 4 + 3 + 5;                                             // 114, with Gideon's sword and Samuel's bow
        knight.defense = (int)(1.5f * 26) + 8 + 4 + 5 + 6 + 4 + 7;                                // 73
        knight.potions = 6;
        knight.potionHeal = 40;
    }
}
