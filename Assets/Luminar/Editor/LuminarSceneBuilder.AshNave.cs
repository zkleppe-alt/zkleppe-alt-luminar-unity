using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 22: Ashfield's chapel, its nave, up the stair from the brothers' rest in the cellars (chapter 7's last fight). The
// chapel burned and did not fall: soot-black stone, the roof-beams charred through and still smouldering, the windows
// glowing red, the General's fire banner hung where the dove was, ash in drifts on the floor. The Char Demon keeps it
// (the browser's 95 at this scale: 670 HP, level 19): a hulk of clinker and coal, split with fire. Its charge (break
// sideways at the last moment), its summon (things up out of the floor: kill them quickly), its spread (a ring of bolts:
// close in), its volley (bolts down its facing: sidestep). General Gideon hangs in chains over the altar until it falls;
// then his question (regeneration, the doctrine of the Spirit), the blessing (chapel:6), and his sword.
public static partial class LuminarSceneBuilder
{
    const float ANW = 10.5f, AND = 21f, ANH = 14f;   // half-width, depth and height of the nave

    [MenuItem("Luminar/22. Build Ashfield Sanctum (the Char Demon + Lumin Gideon)", priority = 22)]
    public static void BuildAshfieldSanctum()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.13f, 0.10f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 12f; RenderSettings.fogEndDistance = 48f;
        RenderSettings.fogColor = new Color(0.14f, 0.08f, 0.06f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f, 0.05f, 0.04f); }

        cata = new GameObject("Ashfield Sanctum").transform;
        cStone = kStone = Matte("Sooted Chapel Stone", new Color(0.34f, 0.29f, 0.27f));
        cFloor = kFloor = Matte("Chapel Flags (ash)", new Color(0.36f, 0.33f, 0.31f));
        cDark = kDark = Matte("Soot", new Color(0.10f, 0.08f, 0.07f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cWood = Matte("Charred Oak", new Color(0.12f, 0.09f, 0.07f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        Material ash = Matte("Grey Ash", new Color(0.58f, 0.56f, 0.54f)), fire = Glow("Fire in the Beams", new Color(1f, 0.42f, 0.12f), 2.2f);
        Material redLight = Glow("Window (fire-light)", new Color(1f, 0.45f, 0.20f), 1.3f), banner = Matte("The Fire Banner", new Color(0.62f, 0.16f, 0.08f));
        Material clinker = Matte("Clinker", new Color(0.16f, 0.13f, 0.12f)), seam = Glow("Fire in its Seams", new Color(1f, 0.5f, 0.15f), 2.6f), boltM = Glow("Fire Bolt", new Color(1f, 0.6f, 0.2f), 2.4f);
        Material candle = Glow("Altar Candle", new Color(1f, 0.82f, 0.5f), 2.0f);

        // ----- the room, as the artist drew it (Sanctuary.cs), and the porch at the head of the stair -----
        Hall9 h = HallOf("ashfield").At9(0f, 0f); GameObject gate = RaiseHall(h); var rule = cata.gameObject.AddComponent<LuminarSanctum>(); AshHall(h, rule); HallDone();
        var downPoint = Use9("Down to the Cellars", new Vector3(0, 0, h.z0 - 7f), LuminarUsePoint.ActionKind.Enter, "the stair down to the cellars", 1.8f, null); downPoint.scene = AshCellarsScene; downPoint.arriveAt = "Nave Stair Foot"; cPoints.Add(downPoint);
        var head = new GameObject("Cellar Stair Head"); head.transform.SetParent(cata, false); head.transform.SetPositionAndRotation(new Vector3(0, 0.05f, -5.5f), Quaternion.identity);

        // ----- the Lumin: hung over the altar, and (later) set down before it -----
        var (chained, freed) = Captive(h, "Lumin Gideon", "in chains", seam, Mat("Chain Iron", new Color(0.42f, 0.42f, 0.46f)));

        // ----- the Char Demon: a hulk of clinker and coal, split with fire, horns like bellows-nozzles -----
        GameObject guardian = Actor("Guardian - Char Demon", new Vector3(0, 0, h.z0 + 12f), clinker);
        var guardianHealth = guardian.AddComponent<LuminarHealth>();
        guardianHealth.maxHP = 670;
        guardian.transform.localScale = Vector3.one * 1.55f;
        guardian.transform.rotation = Quaternion.Euler(0, 180f, 0);
        Transform gv = guardian.transform;
        float H = LuminarScale.KnightHeight;
        Bit(gv, "Hulk", new Vector3(0, H * 0.55f, 0), new Vector3(0.95f, 0.9f, 0.7f), clinker);
        Bit(gv, "Head", new Vector3(0, H * 1.0f, 0.12f), new Vector3(0.44f, 0.36f, 0.4f), clinker);
        Bit(gv, "Maw of Fire", new Vector3(0, H * 0.94f, 0.32f), new Vector3(0.28f, 0.08f, 0.03f), seam);
        Bit(gv, "Eyes", new Vector3(0, H * 1.04f, 0.32f), new Vector3(0.26f, 0.05f, 0.03f), seam);
        for (int k = 0; k < 4; k++) Bit(gv, "Seam of Fire", new Vector3((k - 1.5f) * 0.2f, H * (0.35f + (k % 2) * 0.3f), 0.36f), new Vector3(0.05f, 0.3f, 0.02f), seam);
        foreach (int s in new[] { -1, 1 })
        {
            Bit(gv, "Horn (bellows-nozzle)", new Vector3(s * 0.26f, H * 1.22f, 0.05f), new Vector3(0.1f, 0.3f, 0.1f), clinker);
            Bit(gv, "Arm of Clinker", new Vector3(s * 0.62f, H * 0.55f, 0.1f), new Vector3(0.3f, 0.75f, 0.32f), clinker);
            Bit(gv, "Fist", new Vector3(s * 0.66f, H * 0.18f, 0.2f), new Vector3(0.34f, 0.3f, 0.34f), clinker);
            Bit(gv, "Knuckle Fire", new Vector3(s * 0.66f, H * 0.18f, 0.38f), new Vector3(0.2f, 0.12f, 0.02f), seam);
        }
        var heat = new GameObject("Its Heat").AddComponent<Light>();
        heat.transform.SetParent(gv, false); heat.transform.localPosition = new Vector3(0, H * 0.7f, 0.6f);
        heat.type = LightType.Point; heat.range = 8f; heat.intensity = 2.2f; heat.color = new Color(1f, 0.5f, 0.2f);
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name = "Fire Ring";
        Object.DestroyImmediate(ring.GetComponent<Collider>()); ring.GetComponent<Renderer>().sharedMaterial = Glow("Fire Ring", new Color(1f, 0.5f, 0.15f), 1.3f);
        ring.transform.SetParent(cata, false);
        var lash = GameObject.CreatePrimitive(PrimitiveType.Cube); lash.name = "Charge / Volley Line";
        Object.DestroyImmediate(lash.GetComponent<Collider>()); lash.GetComponent<Renderer>().sharedMaterial = Glow("Charge Line", new Color(1f, 0.45f, 0.12f), 1.0f);
        lash.transform.SetParent(cata, false);
        var bolts = new List<Transform>();
        for (int k = 0; k < 40; k++)
        {
            var b = new GameObject("Fire Bolt " + (k + 1)).transform; b.SetParent(cata, false);
            var sh = Solid("Bolt", b, Vector3.zero, new Vector3(0.18f, 0.18f, 0.6f), Quaternion.Euler(0, 0, 45), boltM); Object.DestroyImmediate(sh.GetComponent<Collider>()); sh.isStatic = false;
            b.gameObject.SetActive(false); bolts.Add(b);
        }

        // ----- the knight, the things it calls up out of the floor, the encounter -----
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, -5.5f));
        var spawn = new List<LuminarClaw>();
        for (int k = 0; k < 4; k++)
        {
            var c = MakeClaw(new Vector3(-6f + k * 4f, 0f, 6f), 55, 15, "A Cinder-thing");
            c.transform.SetParent(cata, true);
            for (int q = 0; q < 3; q++) Bit(c.transform, "Seam", new Vector3((q - 1) * 0.16f, 0.5f + q * 0.12f, 0.24f), new Vector3(0.05f, 0.2f, 0.02f), seam);
            spawn.Add(c);
        }
        Wire(knight, spawn, cWall);
        foreach (var c in spawn) c.gameObject.SetActive(false);
        knight.enemy = null;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        knight.interactions = interactor;
        knight.showDebugHud = false;
        ApplyAshfieldArrival(knight);

        var encounter = new GameObject("Chapel Encounter").AddComponent<LuminarChapelEncounter>();
        encounter.player = knight;
        encounter.guardianHealth = guardianHealth;
        encounter.tellMesh = guardian.transform.Find("Visual").GetComponent<MeshRenderer>();
        encounter.walls = 1 << cWall;
        encounter.guardianLevel = 19;
        encounter.chapelIndex = 6; encounter.style = 6;
        encounter.bossName = "Char Demon"; encounter.generalName = "Lumin Gideon"; encounter.townName = "Ashfield"; encounter.rewardId = "sword_gideon";
        encounter.tune = 0.75f;
        encounter.introLines = new[] {
            "The Char Demon holds Ashfield's chapel: a hulk of clinker and coal, split with fire. Over the altar, Lumin Gideon hangs in red-hot chains, under the fire banner he hung where the dove was.",
            "The brothers' notes: it lowers itself and charges, and cannot turn once committed (break sideways at the last moment). It calls lesser things up out of the floor (kill them quickly).",
            "It throws a ring of bolts every way at once (close in: inside the ring you're safe), and a volley straight down its facing (step aside). Read the tell, not the blow. Strike after it has committed." };
        encounter.trialTitle = "Lumin Gideon's trial\nWhat is regeneration (the 'new birth') in pneumatology?";
        encounter.answers = new[] { "The process of spiritual growth that happens over a lifetime of obedience", "Baptism, which washes away original sin and begins the Christian life",
                                    "The Spirit's sovereign work of giving spiritual life to the dead sinner, enabling repentance and faith", "The point when a Christian reaches full spiritual maturity and stops sinning" };
        encounter.rightAnswer = 2;
        encounter.wrongLines = new[] { "No. Something a man does, or works up, or reaches. That was my whole mistake, knight. Who makes the dead alive? Look again." };
        encounter.rightLines = new[] {
            "Yes. The Spirit's own work: the dead made alive, and then they repent and believe, and not the other way round. We no more chose to be born again than we chose to be born. The wind blows where it wills. (John 3:8)",
            "I shouted for fifteen years and called it the Spirit. He was never in the shouting. “Not by might, nor by power, but by my spirit.” I am going to learn to be quiet, and listen.",
            "Kneel, knight, and receive the blessing. (E / Y)" };
        encounter.gate = gate;
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed;
        encounter.ring = ring.transform; encounter.lashLine = lash.transform; encounter.bolts = bolts.ToArray();
        encounter.shoots = spawn.ToArray();
        var spots = new List<Vector3>();
        for (float x = -8f; x <= 8f; x += 4f) for (float z = 4f; z <= 19f; z += 5f) spots.Add(new Vector3(x, 0f, z));
        encounter.shootSpots = spots.ToArray();
        encounter.arenaMin = new Vector3(h.x0 + 1f, 0f, h.z0 + 0.8f); encounter.arenaMax = new Vector3(h.x1 - 1f, 0f, h.Front - 0.4f);
        rule.encounter = encounter; knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Gate Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, h.z0 - 1.5f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the sanctum"; gatePoint.reach = 1.6f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var gidUse = new GameObject("Lumin Gideon Use"); gidUse.transform.SetParent(freed.transform, false); gidUse.transform.position = h.Stand + Vector3.back * 0.9f;
        var gidPoint = gidUse.AddComponent<LuminarUsePoint>();
        gidPoint.action = LuminarUsePoint.ActionKind.General; gidPoint.label = "Lumin Gideon"; gidPoint.chapel = encounter; gidPoint.reach = 2.2f;
        var exitUse = new GameObject("Out to Ashfield"); exitUse.transform.SetParent(cata, false); exitUse.transform.position = new Vector3(h.x0 + 1.1f, 0, h.z1 - h.side);
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "Ashfield (the west door, to the churchyard)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "Chapel Arrival 6";
        exitPoint.blessingRequired = true; exitPoint.chapel = encounter; exitPoint.reach = 1.8f;

        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:6";
        rewardHolder.transform.SetParent(cata, false);
        var keep = cata; cata = rewardHolder.transform;
        var reward = MakeChest("gideon-sword", LuminarChest.Contents.GideonSword, ChestBy(h), 180f, 260);
        reward.dungeon = "chapel6";
        cata = keep;

        interactor.points = new[] { gatePoint, gidPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, AshNaveScene);
        Debug.Log("[Luminar] Ashfield's nave built: the Char Demon and what it calls up, Lumin Gideon, the way down to the cellars and out to the churchyard.");
    }

    // what a knight has on reaching the nave after Crystalpeak (only used when the scene is played on its own)
    static void ApplyAshfieldArrival(LuminarKnight knight)
    {
        knight.level = 17;
        knight.GetComponent<LuminarHealth>().maxHP = 100 + 16 * 12 + 8 + 10 + 12 + 15;   // 337, with the breastplate, the helm, the cloak and the ring
        knight.attack = 12 + 16 * 3 + 6 + 4 + 3;                                          // 73
        knight.defense = (int)(1.5f * 16) + 8 + 4 + 5 + 6 + 4;                            // 51
        knight.potions = 5;
        knight.potionHeal = 40;
    }
}
