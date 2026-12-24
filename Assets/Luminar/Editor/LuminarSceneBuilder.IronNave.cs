using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 11: Ironhold's nave, the sanctum at the top of the Deepcut (chapter 2's last fight).
// The browser's sanctum for chapel 1 (15 x 11 tiles: four pairs of pillars, the altar at the head, a chest at the
// north-west), in its "iron" theme: dark granite and iron, cold blue torches, chains hung from the vault, anvils, racks
// and chain piles along the walls, a cold forge. The Iron Wraith keeps it (398 HP, level 8): only solid while it acts.
// General Miriam hangs in its chains over the altar until it falls; then she comes down, asks her question (aseity),
// blesses you (chapel:1) and her breastplate appears at the altar's foot. The way in is the stair up from the
// brothers' rest in the Deepcut; the way out, once blessed, is the west door into Ironhold's churchyard.
public static partial class LuminarSceneBuilder
{
    [MenuItem("Luminar/11. Build Ironhold Sanctum (the Iron Wraith + General Miriam)", priority = 11)]
    public static void BuildIronholdSanctum()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.11f, 0.12f, 0.15f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 14f; RenderSettings.fogEndDistance = 42f;
        RenderSettings.fogColor = new Color(0.04f, 0.05f, 0.07f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.04f, 0.05f, 0.07f); }

        cata = new GameObject("Ironhold Sanctum").transform;
        cStone = kStone = Matte("Iron Nave Granite", new Color(0.30f, 0.31f, 0.35f));
        cFloor = kFloor = Matte("Iron Nave Floor", new Color(0.21f, 0.22f, 0.25f));
        cDark = kDark = Matte("Iron Nave Dark", new Color(0.15f, 0.16f, 0.19f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cWood = Matte("Deepcut Timber", new Color(0.36f, 0.25f, 0.16f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        Material chainMat = Mat("Iron Nave Chain", new Color(0.22f, 0.22f, 0.24f));
        Material banner = Matte("Iron Nave Banner", new Color(0.13f, 0.23f, 0.38f));
        Material coldFire = Glow("Iron Nave Cold Fire", new Color(0.48f, 0.78f, 1f), 2.4f);
        Material wraithFire = Glow("Iron Wraith Fire", new Color(0.45f, 1f, 0.70f), 3f);

        // ----- the stair up from the Deepcut, and the gate -----
        CRoom("The Nave Stair", -2f, -8f, 2f, -0.75f, 0f, 4.2f, gaps: new[] { new Gap('N', 0f, 3f, 3.6f) });
        for (int i = 0; i < 6; i++)   // the last steps up out of the dark, at the south end
            CB("Stair Step", -1.6f, -0.25f * (6 - i) - 0.2f, -8f + i * 0.35f, 1.6f, -0.25f * (6 - i), -7.65f + i * 0.35f, cFloor, false);
        var down = new GameObject("Down to the Deepcut"); down.transform.SetParent(cata, false); down.transform.position = new Vector3(0, 0, -7f);
        var downPoint = down.AddComponent<LuminarUsePoint>();
        downPoint.action = LuminarUsePoint.ActionKind.Enter; downPoint.label = "the stair down to the Deepcut"; downPoint.scene = "IronholdDeepcut"; downPoint.arriveAt = "Nave Stair Foot"; downPoint.reach = 1.8f;
        cPoints.Add(downPoint);
        ColdTorch(new Vector3(-1.85f, 2.4f, -4f), 90f, coldFire); ColdTorch(new Vector3(1.85f, 2.4f, -4f), -90f, coldFire);
        var gate = new GameObject("The Sanctum Gate (portcullis)");
        gate.transform.SetParent(cata, false);
        for (float x = -1.35f; x <= 1.36f; x += 0.3f) { var b = Solid("Gate Bar", gate.transform, new Vector3(x, 1.8f, -0.75f), new Vector3(0.1f, 3.6f, 0.1f), Quaternion.identity, cIron); Object.DestroyImmediate(b.GetComponent<Collider>()); }
        for (float y = 0.5f; y < 3.5f; y += 0.9f) { var r = Solid("Gate Rail", gate.transform, new Vector3(0, y, -0.75f), new Vector3(3f, 0.1f, 0.12f), Quaternion.identity, cIron); Object.DestroyImmediate(r.GetComponent<Collider>()); }
        var gateBlock = Solid("Gate Blocker", gate.transform, new Vector3(0, 1.8f, -0.75f), new Vector3(3f, 3.6f, 0.3f), Quaternion.identity, cStone, cWall);
        gateBlock.GetComponent<Renderer>().enabled = false;

        // ----- the nave: 21 x 14 m, 11 high, four pairs of square pillars; the altar at the head -----
        CRoom("Ironhold's Nave", -10.5f, -0.75f, 10.5f, 13.5f, 0f, 11f, gaps: new[] { new Gap('S', 0f, 3f, 3.6f), new Gap('W', 1.5f, 2.4f, 3.4f) });
        foreach (float x in new[] { -6f, -3f, 3f, 6f }) foreach (float z in new[] { 3f, 9f }) SmithPillar(x, z, 0f, 11f);
        CB("Altar Dais", -3.5f, 0f, 10.8f, 3.5f, 0.4f, 13.5f, cDark);
        CB("Altar", -1.3f, 0.4f, 12.2f, 1.3f, 1.45f, 13.1f, cStone);
        CB("Altar Top", -1.45f, 1.45f, 12.1f, 1.45f, 1.6f, 13.2f, cDark);
        CB("Altar Step", -2.5f, 0f, 10.3f, 2.5f, 0.2f, 10.8f, cDark);
        // chains hung from the vault, all down the nave
        foreach (var (x, z, len) in new[] { (-8.5f, 2f, 5f), (-8.5f, 7f, 6.5f), (-8.5f, 11.5f, 4f), (8.5f, 2f, 6f), (8.5f, 7f, 4.5f), (8.5f, 11.5f, 7f), (-4.5f, 6f, 3.5f), (4.5f, 6f, 3.5f) })
        {
            var c = Solid("Hanging Chain", cata, new Vector3(x, 11f - len / 2, z), new Vector3(0.07f, len, 0.07f), Quaternion.identity, chainMat); Object.DestroyImmediate(c.GetComponent<Collider>());
            var hook = Solid("Chain Hook", cata, new Vector3(x, 11f - len, z), new Vector3(0.22f, 0.22f, 0.06f), Quaternion.Euler(0, 0, 45f), chainMat); Object.DestroyImmediate(hook.GetComponent<Collider>());
        }
        // banners of Ironhold on the side walls, cold torches between
        foreach (int sd in new[] { -1, 1 })
            foreach (float z in new[] { 1.5f, 6f, 10.5f })
            {
                if (sd < 0 && z < 2.5f) { ColdTorch(new Vector3(-10.3f, 3.2f, 4f), 90f, coldFire); continue; }   // the west door is here
                var bn = Solid("Banner", cata, new Vector3(sd * 10.42f, 5.2f, z), new Vector3(0.05f, 3.6f, 1.4f), Quaternion.identity, banner); Object.DestroyImmediate(bn.GetComponent<Collider>());
                var anvilMark = Solid("Banner Anvil", cata, new Vector3(sd * 10.39f, 5.6f, z), new Vector3(0.03f, 0.5f, 0.8f), Quaternion.identity, cGold); Object.DestroyImmediate(anvilMark.GetComponent<Collider>());
                ColdTorch(new Vector3(sd * 10.3f, 3.2f, z + 2.25f), sd < 0 ? 90f : -90f, coldFire);
            }
        // along the walls, out of the fight: anvils, weapon racks, iron crates, chain piles; a cold forge in the north-east
        SmithAnvil(new Vector3(-9.2f, 0f, 5f), 90f); SmithAnvil(new Vector3(9.2f, 0f, 9.5f), -90f);
        foreach (var (x, z) in new[] { (-9.6f, 8.5f), (9.6f, 3.5f) })
        {
            CB("Weapon Rack", x - 0.15f, 0f, z - 1f, x + 0.15f, 1.8f, z + 1f, cWood);
            for (int i = 0; i < 4; i++) { var sp = Solid("Rack Spear", cata, new Vector3(x + 0.2f * Mathf.Sign(-x), 1.1f, z - 0.75f + i * 0.5f), new Vector3(0.05f, 2.2f, 0.05f), Quaternion.Euler(0, 0, 8f * Mathf.Sign(x)), cIron); Object.DestroyImmediate(sp.GetComponent<Collider>()); }
        }
        foreach (var (x, z) in new[] { (-9.5f, 0.2f), (-8.7f, 0.2f), (9.5f, 0.2f), (9.5f, 1.0f) }) CB("Iron Crate", x - 0.4f, 0f, z - 0.4f + 0.3f, x + 0.4f, 0.8f, z + 0.4f + 0.3f, cIron);
        foreach (var (x, z) in new[] { (-6f, 12.8f), (6.8f, 0.4f) }) for (int i = 0; i < 5; i++)
            { var cp = Solid("Chain Pile", cata, new Vector3(x + Mathf.Sin(i * 2f) * 0.4f, 0.08f + i * 0.05f, z + Mathf.Cos(i * 1.7f) * 0.3f), new Vector3(0.7f, 0.12f, 0.2f), Quaternion.Euler(0, i * 37f, 0), chainMat); Object.DestroyImmediate(cp.GetComponent<Collider>()); }
        CB("Cold Forge", 7.2f, 0f, 11f, 10.4f, 1.4f, 13.4f, cDark);
        CB("Forge Hood", 7.6f, 2.6f, 11.6f, 10.4f, 3.4f, 13.4f, cStone);
        CB("Forge Flue", 8.4f, 3.4f, 12.4f, 9.6f, 11f, 13.4f, cStone);
        var ash = Solid("Cold Ash", cata, new Vector3(8.8f, 1.42f, 12.2f), new Vector3(2.4f, 0.04f, 1.6f), Quaternion.identity, Matte("Iron Nave Ash", new Color(0.32f, 0.32f, 0.34f))); Object.DestroyImmediate(ash.GetComponent<Collider>());
        var naveGlow = new GameObject("Nave Glow").AddComponent<Light>();
        naveGlow.transform.SetParent(cata, false); naveGlow.transform.position = new Vector3(0, 8f, 6f);
        naveGlow.type = LightType.Point; naveGlow.range = 22f; naveGlow.intensity = 0.8f; naveGlow.color = new Color(0.75f, 0.85f, 1f);
        var altarLight = new GameObject("Altar Light").AddComponent<Light>();
        altarLight.transform.SetParent(cata, false); altarLight.transform.position = new Vector3(0, 6f, 11f);
        altarLight.type = LightType.Spot; altarLight.range = 14f; altarLight.spotAngle = 50f; altarLight.intensity = 3f; altarLight.color = new Color(0.85f, 0.9f, 1f);
        altarLight.transform.rotation = Quaternion.Euler(80f, 0, 0);

        // ----- General Miriam: hung in the Wraith's chains over the altar, and (later) set down before it -----
        var chained = new GameObject("General Miriam (in chains)"); chained.transform.SetParent(cata, false);
        GameObject miriamHung = Npc("General Miriam", new Vector3(0, 4.2f, 12.6f), null, 1f, "soldier");
        miriamHung.transform.SetParent(chained.transform, true); miriamHung.transform.rotation = Quaternion.Euler(0, 180f, 0);
        foreach (var (dx, dy, ex) in new[] { (-0.35f, 1.5f, -2.2f), (0.35f, 1.5f, 2.2f), (-0.15f, 0.1f, -1.2f), (0.15f, 0.1f, 1.2f) })
        {
            Vector3 from = new Vector3(dx, 4.2f + dy, 12.6f), to = new Vector3(ex, 11f, 12.6f + (dy > 1f ? 0.4f : -0.4f));
            var link = Solid("Binding Chain", chained.transform, (from + to) / 2, new Vector3(0.07f, Vector3.Distance(from, to), 0.07f), Quaternion.FromToRotation(Vector3.up, to - from), chainMat);
            Object.DestroyImmediate(link.GetComponent<Collider>());
        }
        var freed = new GameObject("General Miriam (freed)"); freed.transform.SetParent(cata, false);
        GameObject miriam = Npc("General Miriam", new Vector3(0, 0.4f, 11.4f), null, 1f, "soldier");
        miriam.transform.SetParent(freed.transform, true); miriam.transform.rotation = Quaternion.Euler(0, 180f, 0);
        foreach (var (x, a) in new[] { (-1.2f, 20f), (1.4f, -35f), (0.4f, 70f) })   // her chains, broken on the dais
        { var bc = Solid("Broken Chain", freed.transform, new Vector3(x, 0.45f, 12f), new Vector3(0.9f, 0.07f, 0.07f), Quaternion.Euler(0, a, 0), chainMat); Object.DestroyImmediate(bc.GetComponent<Collider>()); }

        // ----- the Iron Wraith: a hooded thing in an iron crown, wound in chains, green fire for a face -----
        GameObject guardian = Actor("Guardian - Iron Wraith", new Vector3(0, 0, 6f), Mat("Iron Wraith Cloak", new Color(0.16f, 0.17f, 0.2f)));
        var guardianHealth = guardian.AddComponent<LuminarHealth>();
        guardianHealth.maxHP = 398;
        guardian.transform.localScale = Vector3.one * 1.45f;
        guardian.transform.rotation = Quaternion.Euler(0, 180f, 0);
        Transform gv = guardian.transform;
        float H = LuminarScale.KnightHeight;
        Bit(gv, "Hood", new Vector3(0, H * 0.93f, 0.02f), new Vector3(0.62f, 0.5f, 0.62f), Mat("Iron Wraith Cloak", new Color(0.16f, 0.17f, 0.2f)));
        Bit(gv, "Face Fire", new Vector3(0, H * 0.92f, 0.3f), new Vector3(0.34f, 0.22f, 0.04f), wraithFire);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            Bit(gv, "Crown Spike", new Vector3(Mathf.Sin(a) * 0.27f, H * 1.2f, Mathf.Cos(a) * 0.27f), new Vector3(0.07f, 0.22f, 0.07f), cIron);
        }
        Bit(gv, "Crown Band", new Vector3(0, H * 1.12f, 0), new Vector3(0.6f, 0.08f, 0.6f), cIron);
        foreach (float y in new[] { 0.35f, 0.55f, 0.72f }) Bit(gv, "Wound Chain", new Vector3(0, H * y, 0), new Vector3(0.66f, 0.07f, 0.66f), chainMat);
        Bit(gv, "Flail Chain", new Vector3(0.42f, H * 0.45f, 0.25f), new Vector3(0.06f, 0.9f, 0.06f), chainMat);
        Bit(gv, "Flail Head", new Vector3(0.42f, H * 0.18f, 0.3f), new Vector3(0.3f, 0.3f, 0.3f), cIron);
        var wraithLight = new GameObject("Wraith Fire Light").AddComponent<Light>();
        wraithLight.transform.SetParent(gv, false); wraithLight.transform.localPosition = new Vector3(0, H * 0.95f, 0.5f);
        wraithLight.type = LightType.Point; wraithLight.range = 5f; wraithLight.intensity = 1.6f; wraithLight.color = new Color(0.45f, 1f, 0.7f);
        // the ring and the chain's line, shown when it rears or lashes
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name = "Slam Ring";
        Object.DestroyImmediate(ring.GetComponent<Collider>()); ring.GetComponent<Renderer>().sharedMaterial = Glow("Iron Wraith Ring", new Color(0.45f, 1f, 0.7f), 1.2f);
        ring.transform.SetParent(cata, false);
        var lash = GameObject.CreatePrimitive(PrimitiveType.Cube); lash.name = "Chain Lash Line";
        Object.DestroyImmediate(lash.GetComponent<Collider>()); lash.GetComponent<Renderer>().sharedMaterial = Glow("Iron Wraith Lash", new Color(1f, 0.35f, 0.3f), 1.0f);
        lash.transform.SetParent(cata, false);

        // ----- the knight, the encounter -----
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, -5.5f));
        Wire(knight, new LuminarClaw[0], cWall);
        knight.enemy = null;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        knight.interactions = interactor;
        knight.showDebugHud = false;
        ApplyIronholdArrival(knight);

        var encounter = new GameObject("Chapel Encounter").AddComponent<LuminarChapelEncounter>();
        encounter.player = knight;
        encounter.guardianHealth = guardianHealth;
        encounter.tellMesh = guardian.transform.Find("Visual").GetComponent<MeshRenderer>();
        encounter.walls = 1 << cWall;
        encounter.guardianLevel = 8;
        encounter.chapelIndex = 1; encounter.style = 1;
        encounter.bossName = "Iron Wraith"; encounter.generalName = "General Miriam"; encounter.townName = "Ironhold"; encounter.rewardId = "armor_miriam";
        encounter.tune = 0.75f;
        encounter.introLines = new[] {
            "The Iron Wraith holds Ironhold's chapel. Above the altar, General Miriam hangs in its chains.",
            "It is only solid while it acts: drifting, the blade passes through it. Strike as it swings, or in the moment after.",
            "Read the red flash. Roll from the iron slam (it can't be blocked), step out of the chain's line, and break sideways from the charge." };
        encounter.trialTitle = "General Miriam's trial\nThe attribute of God's aseity (self-existence) means:";
        encounter.answers = new[] { "God is all-powerful and can do anything He wills", "God exists completely from Himself, needing nothing outside Himself", "God is present everywhere at all times", "God has always existed and had no beginning" };
        encounter.rightAnswer = 1;
        encounter.wrongLines = new[] { "No. That is true of Him, knight, but it is not His aseity. Ask yourself what He needs." };
        encounter.rightLines = new[] {
            "Yes. Of Himself: a se. He is the uncaused cause, and depends on nothing for His being or His goodness. I AM THAT I AM (Exodus 3:14).",
            "Everything else exists because He wills it. I forged my armour as if I were the one holding myself up. I never was.",
            "Kneel, knight, and receive the blessing. (E / Y)" };
        encounter.gate = gate;
        chained.AddComponent<LuminarGeneralFall>();   // held on the wall; when the guardian falls, the binding breaks and he comes down (LuminarGeneralFall)
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed;
        encounter.ring = ring.transform; encounter.lashLine = lash.transform;
        knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Gate Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, -2.1f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the sanctum"; gatePoint.reach = 1.6f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var miriamUse = new GameObject("General Miriam Use"); miriamUse.transform.SetParent(freed.transform, false); miriamUse.transform.position = new Vector3(0, 0, 10f);
        var miriamPoint = miriamUse.AddComponent<LuminarUsePoint>();
        miriamPoint.action = LuminarUsePoint.ActionKind.General; miriamPoint.label = "General Miriam"; miriamPoint.chapel = encounter; miriamPoint.reach = 2.2f;
        var exitUse = new GameObject("Out to Ironhold"); exitUse.transform.SetParent(cata, false); exitUse.transform.position = new Vector3(-9.6f, 0, 1.5f);
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "Ironhold (the west door, to the churchyard)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "Chapel Arrival 1";
        exitPoint.blessingRequired = true; exitPoint.chapel = encounter; exitPoint.reach = 1.8f;
        CRoom("The West Door", -13f, 0.3f, -10.5f, 2.7f, 0f, 3.4f, skip: "E", onMap: false);
        CB("West Door (shut)", -13.1f, 0f, 0.3f, -12.9f, 3.4f, 2.7f, Matte("Iron Nave Door", new Color(0.33f, 0.22f, 0.13f)));

        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:1";
        rewardHolder.transform.SetParent(cata, false);
        var keep = cata; cata = rewardHolder.transform;
        var reward = MakeChest("miriam-armour", LuminarChest.Contents.MiriamArmour, new Vector3(-7.5f, 0f, 10.5f), 90f, 150);
        reward.dungeon = "chapel1";
        cata = keep;

        interactor.points = new[] { gatePoint, miriamPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, "IronholdSanctum");
        Debug.Log("[Luminar] Ironhold's nave built: the Iron Wraith, General Miriam, the way down to the Deepcut and out to the churchyard.");
    }

    static void ColdTorch(Vector3 at, float yaw, Material fire)
    {
        var bracket = Solid("Cold Torch", cata, at, new Vector3(0.14f, 0.4f, 0.14f), Quaternion.Euler(0, yaw, 0), cIron);
        Object.DestroyImmediate(bracket.GetComponent<Collider>());
        var flame = Solid("Cold Flame", cata, at + Vector3.up * 0.32f, new Vector3(0.16f, 0.26f, 0.16f), Quaternion.identity, fire);
        Object.DestroyImmediate(flame.GetComponent<Collider>());
        var l = new GameObject("Cold Torch Light").AddComponent<Light>();
        l.transform.SetParent(cata, false); l.transform.position = at + Vector3.up * 0.4f;
        l.type = LightType.Point; l.range = 7f; l.intensity = 1.3f; l.color = new Color(0.7f, 0.85f, 1f); l.shadows = LightShadows.None;
    }

    // what a knight has on reaching the nave after Hearthvale and the Deepcut (only used when the scene is played on its
    // own; coming up the stair, the save's knight is loaded instead)
    static void ApplyIronholdArrival(LuminarKnight knight)
    {
        knight.level = 6;
        knight.GetComponent<LuminarHealth>().maxHP = 100 + 5 * 12;   // 160
        knight.attack = 12 + 5 * 3 + 6;                              // 33, with General Aiden's blade
        knight.defense = (int)(1.5f * 5);                            // 7
        knight.potions = 3;
        knight.potionHeal = 40;
    }
}
