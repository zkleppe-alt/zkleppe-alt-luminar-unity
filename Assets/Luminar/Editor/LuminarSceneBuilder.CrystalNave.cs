using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 20: the Mountain Cathedral's nave at Crystalpeak, up the stair from the brothers' rest in the frost-crypts
// (chapter 6's last fight). A tall granite nave, frost on everything, the windows white with snow-light, the brothers'
// lamps gone out; icicles off the roof-beams. The Frost Revenant keeps it (85 x the browser's scale: 600 HP, level 15): a
// thing of old ice in a monk's cowl, a lantern of cold fire in its chest. Its spread (a ring of bolts every way: close in),
// its volley (bolts straight down its facing: sidestep), its slam (a ring along the floor: distance, or jump it), its claw.
// General Lydia hangs in chains of ice over the altar until it falls; then her question (justification), the blessing
// (chapel:5), and her ring.
public static partial class LuminarSceneBuilder
{
    const float CNW = 10.5f, CND = 21f, CNH = 15f;   // half-width, depth and height of the nave

    [MenuItem("Luminar/20. Build Crystalpeak Sanctum (the Frost Revenant + General Lydia)", priority = 20)]
    public static void BuildCrystalpeakSanctum()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.19f, 0.24f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 16f; RenderSettings.fogEndDistance = 55f;
        RenderSettings.fogColor = new Color(0.10f, 0.12f, 0.16f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.07f, 0.08f, 0.11f); }

        cata = new GameObject("Crystalpeak Sanctum").transform;
        cStone = kStone = Matte("Cathedral Granite", new Color(0.58f, 0.60f, 0.64f));
        cFloor = kFloor = Matte("Cathedral Flags", new Color(0.46f, 0.48f, 0.52f));
        cDark = kDark = Matte("Cathedral Granite Dark", new Color(0.30f, 0.32f, 0.36f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cWood = Matte("Larch Beam", new Color(0.36f, 0.27f, 0.19f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        Material frost = Matte("Hoarfrost", new Color(0.88f, 0.92f, 0.96f)), ice = Glow("Crypt Ice", new Color(0.62f, 0.80f, 0.92f), 0.18f);
        Material snowLight = Glow("Snow-light Window", new Color(0.86f, 0.92f, 1f), 1.4f), cold = Glow("Cold Fire", new Color(0.45f, 0.75f, 1f), 2.6f);
        Material shell = Matte("Old Ice", new Color(0.70f, 0.82f, 0.90f)), cowl = Matte("Frozen Cowl", new Color(0.30f, 0.34f, 0.42f)), boltM = Glow("Ice Bolt", new Color(0.70f, 0.90f, 1f), 1.8f);
        Material candle = Glow("Altar Candle", new Color(1f, 0.82f, 0.5f), 2.0f);

        // ----- the stair up from the crypts, and the sanctum gate (iron, furred with frost) -----
        CRoom("The Crypt Stair Head", -2f, -8f, 2f, 0f, 0f, 4.2f, gaps: new[] { new Gap('N', 0f, 3f, 3.6f) });
        var down = new GameObject("Down to the Crypts"); down.transform.SetParent(cata, false); down.transform.position = new Vector3(0, 0, -7f);
        var downPoint = down.AddComponent<LuminarUsePoint>();
        downPoint.action = LuminarUsePoint.ActionKind.Enter; downPoint.label = "the stair down to the crypts"; downPoint.scene = FrostCryptsScene; downPoint.arriveAt = "Nave Stair Foot"; downPoint.reach = 1.8f;
        cPoints.Add(downPoint);
        var head = new GameObject("Crypt Stair Head"); head.transform.SetParent(cata, false); head.transform.SetPositionAndRotation(new Vector3(0, 0.05f, -5.5f), Quaternion.identity);
        ColdTorch(new Vector3(-1.85f, 2.4f, -4f), 90f, cold); ColdTorch(new Vector3(1.85f, 2.4f, -4f), -90f, cold);
        var gate = new GameObject("The Sanctum Gate");
        gate.transform.SetParent(cata, false);
        for (int k = 0; k < 9; k++) { var b = Solid("Gate Bar", gate.transform, new Vector3(-1.4f + k * 0.35f, 1.8f, 0f), new Vector3(0.1f, 3.6f, 0.1f), Quaternion.identity, k % 3 == 1 ? frost : cIron); Object.DestroyImmediate(b.GetComponent<Collider>()); }
        { var b = Solid("Gate Rail", gate.transform, new Vector3(0, 3.4f, 0f), new Vector3(3.1f, 0.14f, 0.14f), Quaternion.identity, cIron); Object.DestroyImmediate(b.GetComponent<Collider>()); }
        var gateBlock = Solid("Gate Blocker", gate.transform, new Vector3(0, 1.8f, 0f), new Vector3(3f, 3.6f, 0.3f), Quaternion.identity, cStone, cWall);
        gateBlock.GetComponent<Renderer>().enabled = false;

        // ----- the nave: 21 x 21 m, 15 high; the altar at the head, the north door out to the cloister -----
        CRoom("The Mountain Cathedral's Nave", -CNW, 0f, CNW, CND, 0f, CNH, gaps: new[] { new Gap('S', 0f, 3f, 3.6f), new Gap('W', 18.5f, 2.4f, 3.4f) });
        // the arcades: round columns down both sides, frost on their capitals; the clerestory windows white with snow-light
        foreach (int sd in new[] { -1, 1 })
        {
            for (float z = 2.5f; z < CND - 3f; z += 3.5f)
            {
                Column(cata, "Nave Column", new Vector3(sd * (CNW - 2.6f), 0f, z), 0.9f, CNH - 4f, cStone);
                CB("Column Capital", sd * (CNW - 2.6f) - 0.65f, CNH - 4f, z - 0.65f, sd * (CNW - 2.6f) + 0.65f, CNH - 3.6f, z + 0.65f, frost, false);
                for (int k = 0; k < 2; k++) { var ic = Solid("Icicle", cata, new Vector3(sd * (CNW - 2.6f) + (k - 0.5f) * 0.6f, CNH - 4.5f, z + 0.66f), new Vector3(0.1f, 0.9f, 0.1f), Quaternion.Euler(0, 45, 0), ice); Object.DestroyImmediate(ic.GetComponent<Collider>()); }
                var w = Solid("Clerestory Window", cata, new Vector3(sd * (CNW - 0.03f), CNH - 3.5f, z + 1.75f), new Vector3(0.05f, 3.2f, 1.2f), Quaternion.identity, snowLight); Object.DestroyImmediate(w.GetComponent<Collider>());
            }
            CB("Side Aisle Wall Frost", sd * CNW - (sd > 0 ? 0.06f : -0.06f) - 0.03f, 0f, 0.5f, sd * CNW - (sd > 0 ? 0.06f : -0.06f) + 0.03f, 0.6f, CND - 0.5f, frost, false);
        }
        for (float z = 1.5f; z < CND; z += 3f) { var bm = Solid("Larch Beam", cata, new Vector3(0, CNH - 0.4f, z), new Vector3(CNW * 2f, 0.45f, 0.4f), Quaternion.identity, cWood); Object.DestroyImmediate(bm.GetComponent<Collider>()); for (int k = -2; k <= 2; k++) { var ic = Solid("Icicle", cata, new Vector3(k * 3.1f, CNH - 1.1f, z), new Vector3(0.09f, 1.0f - Mathf.Abs(k) * 0.12f, 0.09f), Quaternion.Euler(0, 45, 0), ice); Object.DestroyImmediate(ic.GetComponent<Collider>()); } }
        // the altar at the head, on its dais, a candle burning on it still
        CB("Altar Dais", -3.5f, 0f, 17.5f, 3.5f, 0.4f, CND, cDark);
        CB("Altar", -1.3f, 0.4f, 18.6f, 1.3f, 1.4f, 19.6f, cStone);
        CB("Altar Top", -1.45f, 1.4f, 18.5f, 1.45f, 1.55f, 19.7f, Matte("Altar Linen", new Color(0.88f, 0.86f, 0.82f)));
        CB("Altar Frost", -1.45f, 1.55f, 18.5f, 1.45f, 1.6f, 19.7f, frost, false);
        CB("Altar Step", -2.5f, 0f, 17f, 2.5f, 0.2f, 17.5f, cDark);
        { var c = Solid("Altar Candle", cata, new Vector3(0, 1.85f, 19.1f), new Vector3(0.08f, 0.5f, 0.08f), Quaternion.identity, candle); Object.DestroyImmediate(c.GetComponent<Collider>()); var f = Flame(cata, Vector3.zero, 0.1f, 5f); f.transform.position = new Vector3(0, 2.15f, 19.1f); }
        var naveGlow = new GameObject("Nave Snow-light").AddComponent<Light>();
        naveGlow.transform.SetParent(cata, false); naveGlow.transform.position = new Vector3(0, 11f, 10f);
        naveGlow.type = LightType.Point; naveGlow.range = 30f; naveGlow.intensity = 0.9f; naveGlow.color = new Color(0.82f, 0.90f, 1f);
        var altarLight = new GameObject("Altar Light").AddComponent<Light>();
        altarLight.transform.SetParent(cata, false); altarLight.transform.position = new Vector3(0, 9f, 17.5f);
        altarLight.type = LightType.Spot; altarLight.range = 16f; altarLight.spotAngle = 50f; altarLight.intensity = 2.6f; altarLight.color = new Color(0.9f, 0.94f, 1f);
        altarLight.transform.rotation = Quaternion.Euler(80f, 0, 0);
        // frost drifted on the floor
        foreach (var (x, z, a) in new[] { (-1.2f, 0.6f, 10f), (1.6f, 0.9f, -20f), (-9.6f, 1.0f, 30f), (9.6f, 19.7f, -40f), (-9.6f, 18.6f, 60f), (9.2f, 6f, 15f) })
        { var sd = Solid("Drifted Frost", cata, new Vector3(x, 0.06f, z), new Vector3(1.9f, 0.12f, 1.2f), Quaternion.Euler(0, a, 2), frost); Object.DestroyImmediate(sd.GetComponent<Collider>()); }

        // ----- General Lydia: in chains of ice over the altar, and (later) set down before it -----
        var chained = new GameObject("General Lydia (in chains)"); chained.transform.SetParent(cata, false);
        GameObject lydHung = Npc("General Lydia", new Vector3(0, 4.8f, 19.3f), null, 1f, "soldier");
        lydHung.transform.SetParent(chained.transform, true); lydHung.transform.rotation = Quaternion.Euler(0, 180f, 0);
        { var casing = Solid("Ice (frozen to the wall)", chained.transform, new Vector3(0, 5.6f, 19.45f), new Vector3(1.0f, 2.1f, 0.55f), Quaternion.identity, ice); Object.DestroyImmediate(casing.GetComponent<Collider>()); }
        foreach (var (dx, dy, ex) in new[] { (-0.35f, 1.5f, -2.6f), (0.35f, 1.5f, 2.6f), (-0.2f, 0.4f, -1.6f), (0.2f, 0.4f, 1.6f) })
        {
            Vector3 from = new Vector3(dx, 4.8f + dy, 19.3f), to = new Vector3(ex, CNH, 19.8f);
            var link = Solid("Chain of Ice", chained.transform, (from + to) / 2, new Vector3(0.12f, Vector3.Distance(from, to), 0.12f), Quaternion.FromToRotation(Vector3.up, to - from), ice);
            Object.DestroyImmediate(link.GetComponent<Collider>());
        }
        var freed = new GameObject("General Lydia (freed)"); freed.transform.SetParent(cata, false);
        GameObject lyd = Npc("General Lydia", new Vector3(0, 0.4f, 18.0f), null, 1f, "soldier");
        lyd.transform.SetParent(freed.transform, true); lyd.transform.rotation = Quaternion.Euler(0, 180f, 0);
        foreach (var (x, a) in new[] { (-1.4f, 20f), (1.2f, -35f) })
        { var bc = Solid("Broken Chain of Ice", freed.transform, new Vector3(x, 0.45f, 18.7f), new Vector3(1.1f, 0.1f, 0.1f), Quaternion.Euler(0, a, 0), ice); Object.DestroyImmediate(bc.GetComponent<Collider>()); }

        // ----- the Frost Revenant: old ice in a monk's cowl, a crown of icicles, a lantern of cold fire in its chest -----
        GameObject guardian = Actor("Guardian - Frost Revenant", new Vector3(0, 0, 12f), shell);
        var guardianHealth = guardian.AddComponent<LuminarHealth>();
        guardianHealth.maxHP = 600;
        guardian.transform.localScale = Vector3.one * 1.45f;
        guardian.transform.rotation = Quaternion.Euler(0, 180f, 0);
        Transform gv = guardian.transform;
        float H = LuminarScale.KnightHeight;
        Bit(gv, "Cowl", new Vector3(0, H * 0.95f, -0.04f), new Vector3(0.5f, 0.52f, 0.5f), cowl);
        Bit(gv, "Robe", new Vector3(0, H * 0.45f, 0), new Vector3(0.8f, 0.9f, 0.55f), cowl, 0.7f);
        Bit(gv, "Face of Ice", new Vector3(0, H * 0.95f, 0.18f), new Vector3(0.3f, 0.34f, 0.12f), shell);
        Bit(gv, "Eyes of Cold Fire", new Vector3(0, H * 0.98f, 0.25f), new Vector3(0.22f, 0.05f, 0.03f), cold);
        Bit(gv, "Lantern in its Chest", new Vector3(0, H * 0.66f, 0.27f), new Vector3(0.24f, 0.3f, 0.06f), cold);
        for (int k = 0; k < 5; k++) Bit(gv, "Icicle Crown", new Vector3((k - 2) * 0.1f, H * 1.22f, 0f), new Vector3(0.05f, 0.24f - Mathf.Abs(k - 2) * 0.04f, 0.05f), shell);
        foreach (int s in new[] { -1, 1 })
        {
            Bit(gv, "Sleeve", new Vector3(s * 0.5f, H * 0.6f, 0.05f), new Vector3(0.24f, 0.6f, 0.26f), cowl);
            Bit(gv, "Claw of Ice", new Vector3(s * 0.55f, H * 0.3f, 0.15f), new Vector3(0.22f, 0.36f, 0.12f), shell);
        }
        var coldLight = new GameObject("Cold Light").AddComponent<Light>();
        coldLight.transform.SetParent(gv, false); coldLight.transform.localPosition = new Vector3(0, H * 0.7f, 0.6f);
        coldLight.type = LightType.Point; coldLight.range = 7f; coldLight.intensity = 2f; coldLight.color = new Color(0.55f, 0.8f, 1f);
        // what it shows: the ring (the spread's gathering, the slam's rolling ring), the line (the volley), the bolts (a pool)
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name = "Frost Ring";
        Object.DestroyImmediate(ring.GetComponent<Collider>()); ring.GetComponent<Renderer>().sharedMaterial = Glow("Frost Ring", new Color(0.55f, 0.85f, 1f), 1.2f);
        ring.transform.SetParent(cata, false);
        var lash = GameObject.CreatePrimitive(PrimitiveType.Cube); lash.name = "Volley Line";
        Object.DestroyImmediate(lash.GetComponent<Collider>()); lash.GetComponent<Renderer>().sharedMaterial = Glow("Volley Line", new Color(0.55f, 0.85f, 1f), 1.0f);
        lash.transform.SetParent(cata, false);
        var bolts = new List<Transform>();
        for (int k = 0; k < 40; k++)
        {
            var b = new GameObject("Ice Bolt " + (k + 1)).transform; b.SetParent(cata, false);
            var sh = Solid("Shard", b, Vector3.zero, new Vector3(0.14f, 0.14f, 0.7f), Quaternion.Euler(0, 0, 45), boltM); Object.DestroyImmediate(sh.GetComponent<Collider>()); sh.isStatic = false;
            b.gameObject.SetActive(false); bolts.Add(b);
        }

        // ----- the knight and the encounter -----
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, -5.5f));
        knight.enemy = null;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        knight.interactions = interactor;
        knight.showDebugHud = false;
        ApplyCrystalpeakArrival(knight);

        var encounter = new GameObject("Chapel Encounter").AddComponent<LuminarChapelEncounter>();
        encounter.player = knight;
        encounter.guardianHealth = guardianHealth;
        encounter.tellMesh = guardian.transform.Find("Visual").GetComponent<MeshRenderer>();
        encounter.walls = 1 << cWall;
        encounter.guardianLevel = 15;
        encounter.chapelIndex = 5; encounter.style = 5;
        encounter.bossName = "Frost Revenant"; encounter.generalName = "General Lydia"; encounter.townName = "Crystalpeak"; encounter.rewardId = "ring_lydia";
        encounter.tune = 0.75f;
        encounter.introLines = new[] {
            "The Frost Revenant holds the Mountain Cathedral: old ice in a monk's cowl, a lantern of cold fire where its heart should be. Over the altar, General Lydia hangs in chains of ice.",
            "The brothers' notes: its spread throws bolts every way at once (close in: inside the ring you're safe); its volley goes straight down its facing (step aside, don't back away along it).",
            "Its slam throws a ring along the floor (get distance, or jump it). Read the tell, not the blow. Strike after it has committed." };
        encounter.trialTitle = "General Lydia's trial\nJustification, as the Reformers taught it, means:";
        encounter.answers = new[] { "God makes the sinner inwardly righteous through a process of moral improvement", "God declares the sinner righteous on account of Christ's righteousness, counted to them through faith alone",
                                    "Faith and baptism together bring about our right standing before God", "God forgives our sins but leaves us to earn our standing through obedience" };
        encounter.rightAnswer = 1;
        encounter.wrongLines = new[] { "No. That is the road I walked every night down to the falls, knight. It goes nowhere warm. Look again." };
        encounter.rightLines = new[] {
            "Yes. Declared righteous: a verdict, not a wage. Christ's obedience counted to me, my debt torn up, and nothing owing. Being made holy comes after, and slowly, and it is His work too. But the verdict is in.",
            "I was pardoned, and I would not take it. I worked to pay what was paid, until the cold had all of me. “There is therefore now no condemnation to them which are in Christ Jesus.” (Romans 8:1) I am going to learn to rest.",
            "Kneel, knight, and receive the blessing. (E / Y)" };
        encounter.gate = gate;
        chained.AddComponent<LuminarGeneralFall>();   // held on the wall; when the guardian falls, the binding breaks and he comes down (LuminarGeneralFall)
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed;
        encounter.ring = ring.transform; encounter.lashLine = lash.transform; encounter.bolts = bolts.ToArray();
        encounter.arenaMin = new Vector3(-CNW + 0.6f, 0f, 0.6f); encounter.arenaMax = new Vector3(CNW - 0.6f, 0f, 17f);
        knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Gate Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, -1.35f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the sanctum"; gatePoint.reach = 1.6f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var lydUse = new GameObject("General Lydia Use"); lydUse.transform.SetParent(freed.transform, false); lydUse.transform.position = new Vector3(0, 0, 16.5f);
        var lydPoint = lydUse.AddComponent<LuminarUsePoint>();
        lydPoint.action = LuminarUsePoint.ActionKind.General; lydPoint.label = "General Lydia"; lydPoint.chapel = encounter; lydPoint.reach = 2.2f;
        var exitUse = new GameObject("Out to Crystalpeak"); exitUse.transform.SetParent(cata, false); exitUse.transform.position = new Vector3(-CNW + 0.9f, 0, 18.5f);
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "Crystalpeak (the west door, to the cloister)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "Chapel Arrival 5";
        exitPoint.blessingRequired = true; exitPoint.chapel = encounter; exitPoint.reach = 1.8f;
        CRoom("The West Door", -CNW - 2.5f, 17.3f, -CNW, 19.7f, 0f, 3.4f, skip: "E", onMap: false);
        CB("West Door (shut)", -CNW - 2.6f, 0f, 17.3f, -CNW - 2.4f, 3.4f, 19.7f, cWood);

        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:5";
        rewardHolder.transform.SetParent(cata, false);
        var keep = cata; cata = rewardHolder.transform;
        var reward = MakeChest("lydia-ring", LuminarChest.Contents.LydiaRing, new Vector3(-6.5f, 0f, 17.8f), 90f, 240);
        reward.dungeon = "chapel5";
        cata = keep;

        interactor.points = new[] { gatePoint, lydPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, CrystalNaveScene);
        Debug.Log("[Luminar] Crystalpeak's nave built: the Frost Revenant, General Lydia, the way down to the crypts and out to the cloister.");
    }

    // what a knight has on reaching the nave after Dusthaven (only used when the scene is played on its own)
    static void ApplyCrystalpeakArrival(LuminarKnight knight)
    {
        knight.level = 14;
        knight.GetComponent<LuminarHealth>().maxHP = 100 + 13 * 12 + 8 + 10 + 12;   // 286, with the breastplate, the helm and the cloak
        knight.attack = 12 + 13 * 3 + 6 + 4;                                         // 61
        knight.defense = (int)(1.5f * 13) + 8 + 4 + 5 + 6;                           // 42
        knight.potions = 5;
        knight.potionHeal = 40;
    }
}
