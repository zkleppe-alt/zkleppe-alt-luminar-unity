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

    [MenuItem("Luminar/20. Build Crystalpeak Sanctum (the Frost Revenant + Lumin Lydia)", priority = 20)]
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

        // ----- the room, as the artist drew it (Sanctuary.cs), and the porch at the head of the stair -----
        Hall9 h = HallOf("crystalpeak").At9(0f, 0f); GameObject gate = RaiseHall(h); var rule = cata.gameObject.AddComponent<LuminarSanctum>(); CrystalHall(h, rule); HallDone();
        var downPoint = Use9("Down to the Crypts", new Vector3(0, 0, h.z0 - 7f), LuminarUsePoint.ActionKind.Enter, "the stair down to the crypts", 1.8f, null); downPoint.scene = FrostCryptsScene; downPoint.arriveAt = "Nave Stair Foot"; cPoints.Add(downPoint);
        var head = new GameObject("Crypt Stair Head"); head.transform.SetParent(cata, false); head.transform.SetPositionAndRotation(new Vector3(0, 0.05f, -5.5f), Quaternion.identity);
        // ----- the Lumin: hung over the altar, and (later) set down before it -----
        var (chained, freed) = Captive(h, "Lumin Lydia", "in chains of ice", ice, ice);

        // ----- the Frost Revenant: old ice in a monk's cowl, a crown of icicles, a lantern of cold fire in its chest -----
        GameObject guardian = Actor("Guardian - Frost Revenant", new Vector3(0, 0, h.z0 + 11f), shell);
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
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, h.z0 - 5.5f));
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
        encounter.bossName = "Frost Revenant"; encounter.generalName = "Lumin Lydia"; encounter.townName = "Crystalpeak"; encounter.rewardId = "ring_lydia";
        encounter.tune = 0.75f;
        encounter.introLines = new[] {
            "The Frost Revenant holds the Mountain Cathedral: old ice in a monk's cowl, a lantern of cold fire where its heart should be. Over the altar, Lumin Lydia hangs in chains of ice.",
            "The brothers' notes: its spread throws bolts every way at once (close in: inside the ring you're safe); its volley goes straight down its facing (step aside, don't back away along it).",
            "Its slam throws a ring along the floor (get distance, or jump it). Read the tell, not the blow. Strike after it has committed." };
        encounter.trialTitle = "Lumin Lydia's trial\nJustification, as the Reformers taught it, means:";
        encounter.answers = new[] { "God makes the sinner inwardly righteous through a process of moral improvement", "God declares the sinner righteous on account of Christ's righteousness, counted to them through faith alone",
                                    "Faith and baptism together bring about our right standing before God", "God forgives our sins but leaves us to earn our standing through obedience" };
        encounter.rightAnswer = 1;
        encounter.wrongLines = new[] { "No. That is the road I walked every night down to the falls, knight. It goes nowhere warm. Look again." };
        encounter.rightLines = new[] {
            "Yes. Declared righteous: a verdict, not a wage. Christ's obedience counted to me, my debt torn up, and nothing owing. Being made holy comes after, and slowly, and it is His work too. But the verdict is in.",
            "I was pardoned, and I would not take it. I worked to pay what was paid, until the cold had all of me. “There is therefore now no condemnation to them which are in Christ Jesus.” (Romans 8:1) I am going to learn to rest.",
            "Kneel, knight, and receive the blessing. (E / Y)" };
        encounter.gate = gate;
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed;
        encounter.ring = ring.transform; encounter.lashLine = lash.transform; encounter.bolts = bolts.ToArray();
        encounter.arenaMin = new Vector3(h.x0 + 0.6f, 0f, h.z0 + 0.6f); encounter.arenaMax = new Vector3(h.x1 - 0.6f, 0f, h.Front - 0.4f);
        rule.encounter = encounter; knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Gate Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, h.z0 - 1.5f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the sanctum"; gatePoint.reach = 1.6f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var lydUse = new GameObject("Lumin Lydia Use"); lydUse.transform.SetParent(freed.transform, false); lydUse.transform.position = h.Stand + Vector3.back * 0.9f;
        var lydPoint = lydUse.AddComponent<LuminarUsePoint>();
        lydPoint.action = LuminarUsePoint.ActionKind.General; lydPoint.label = "Lumin Lydia"; lydPoint.chapel = encounter; lydPoint.reach = 2.2f;
        var exitUse = new GameObject("Out to Crystalpeak"); exitUse.transform.SetParent(cata, false); exitUse.transform.position = new Vector3(h.x0 + 1.1f, 0, h.z1 - h.side);
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "Crystalpeak (the west door, to the cloister)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "Chapel Arrival 5";
        exitPoint.blessingRequired = true; exitPoint.chapel = encounter; exitPoint.reach = 1.8f;

        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:5";
        rewardHolder.transform.SetParent(cata, false);
        var keep = cata; cata = rewardHolder.transform;
        var reward = MakeChest("lydia-ring", LuminarChest.Contents.LydiaRing, ChestBy(h), 180f, 240);
        reward.dungeon = "chapel5";
        cata = keep;

        interactor.points = new[] { gatePoint, lydPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, CrystalNaveScene);
        Debug.Log("[Luminar] Crystalpeak's nave built: the Frost Revenant, Lumin Lydia, the way down to the crypts and out to the cloister.");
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
