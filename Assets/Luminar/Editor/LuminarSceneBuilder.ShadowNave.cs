using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 26: Shadowmere Chapel's nave on the dry rise, up the stair from the Brothers' Rest in the knights' barrow (chapter
// 9's last fight). A narrow, high marsh chapel of black stone, the knights' helms hung along its walls (the knights the
// General lost), tall black mirrors standing in the bays, a skin of black water across the floor where the mere seeps in
// under the door. In the middle of it, the Dark Paladin: a knight in black plate, in your shape. Its reflections step out
// of the mirrors and stand round you; only the real one casts a shadow (encounter style 8). General Samuel hangs in
// chains of shadow over the altar; then his question (what Scripture teaches about demons), the blessing (chapel:8),
// his bow, and the way out to Shadowmere.
public static partial class LuminarSceneBuilder
{
    const float HNW = 10f, HND = 24f, HNH = 15f;   // half-width, depth and height of the nave

    [MenuItem("Luminar/26. Build Shadowmere Sanctum (the Dark Paladin + Lumin Samuel)", priority = 26)]
    public static void BuildShadowmereSanctum()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.10f, 0.11f, 0.13f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 9f; RenderSettings.fogEndDistance = 42f;
        RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.07f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.035f, 0.04f); }

        cata = new GameObject("Shadowmere Sanctum").transform;
        cStone = kStone = Matte("Chapel Black Stone", new Color(0.22f, 0.23f, 0.26f));
        cFloor = kFloor = Matte("Chapel Flags", new Color(0.30f, 0.30f, 0.31f));
        cDark = kDark = Matte("Chapel Shadow", new Color(0.09f, 0.10f, 0.11f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cWood = Matte("Chapel Oak (dark)", new Color(0.24f, 0.19f, 0.14f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        Material helmIron = Mat("Knights' Helms", new Color(0.40f, 0.41f, 0.44f)), green = Matte("Shadowmere Green", new Color(0.12f, 0.24f, 0.18f)), silver = Mat("Shadowmere Silver", new Color(0.75f, 0.77f, 0.80f));
        Material mirrorBlack = Mat("Black Mirror", new Color(0.03f, 0.03f, 0.04f)); if (mirrorBlack.HasProperty("_Smoothness")) mirrorBlack.SetFloat("_Smoothness", 0.95f);
        Material blackWater = Glow("Black Water (a skin over the floor)", new Color(0.03f, 0.05f, 0.05f), 0.15f);
        Material shadowChain = Glow("Chain of Shadow", new Color(0.10f, 0.05f, 0.14f), 0.8f), candle = Glow("Altar Candle", new Color(1f, 0.82f, 0.5f), 2.0f);
        Material plate = Mat("Dark Paladin's Plate", new Color(0.09f, 0.09f, 0.11f)), dullCross = Matte("Dull Bronze Cross", new Color(0.42f, 0.30f, 0.16f)), eyes = Glow("Its Eyes", new Color(0.75f, 0.70f, 1f), 2.2f);
        if (plate.HasProperty("_Smoothness")) plate.SetFloat("_Smoothness", 0.8f);

        // ----- the room, as the artist drew it (Sanctuary.cs), and the porch at the head of the stair -----
        Hall9 hall = HallOf("shadowmere").At9(0f, 0f); GameObject gate = RaiseHall(hall); var rule = cata.gameObject.AddComponent<LuminarSanctum>(); ShadowHall(hall, rule); HallDone();
        var downPoint = Use9("Down to the Barrow", new Vector3(0, 0, hall.z0 - 7f), LuminarUsePoint.ActionKind.Enter, "the stair down to the knights' barrow", 1.8f, null); downPoint.scene = ShadowBarrowScene; downPoint.arriveAt = "Nave Stair Foot"; cPoints.Add(downPoint);
        var head = new GameObject("Barrow Stair Head"); head.transform.SetParent(cata, false); head.transform.SetPositionAndRotation(new Vector3(0, 0.05f, -5.5f), Quaternion.identity);

        // ----- the Lumin: hung over the altar, and (later) set down before it -----
        var (chained, freed) = Captive(hall, "Lumin Samuel", "in chains of shadow", shadowChain, shadowChain);

        // ----- the Dark Paladin: a knight in black plate, in your shape -----
        GameObject guardian = Actor("Guardian - The Dark Paladin", new Vector3(0, 0, hall.z0 + 12f), plate);
        var guardianHealth = guardian.AddComponent<LuminarHealth>();
        guardianHealth.maxHP = 820;
        guardian.transform.rotation = Quaternion.Euler(0, 180f, 0);
        PaladinLook(guardian.transform, plate, dullCross, eyes);
        var reflections = new List<Transform>(); var tells = new List<Renderer>();
        for (int k = 0; k < 3; k++)   // its reflections: the same look, no body to strike
        {
            var r = new GameObject("A Reflection of the Dark Paladin " + (k + 1)); r.transform.SetParent(cata, false); r.transform.position = new Vector3(0, 0, 12f);
            float h = LuminarScale.KnightHeight, rr = LuminarScale.ActorRadius;
            var vis = GameObject.CreatePrimitive(PrimitiveType.Capsule); vis.name = "Visual"; vis.transform.SetParent(r.transform, false);
            vis.transform.localPosition = new Vector3(0, h / 2f, 0); vis.transform.localScale = new Vector3(2f * rr, h / 2f, 2f * rr);
            Object.DestroyImmediate(vis.GetComponent<CapsuleCollider>()); vis.GetComponent<Renderer>().sharedMaterial = plate;
            PaladinLook(r.transform, plate, dullCross, eyes);
            reflections.Add(r.transform); tells.Add(vis.GetComponent<Renderer>());
        }
        var shadowDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); shadowDisc.name = "Its Shadow (the real one only)";
        Object.DestroyImmediate(shadowDisc.GetComponent<Collider>()); shadowDisc.GetComponent<Renderer>().sharedMaterial = Matte("Shadow on the Water", new Color(0f, 0f, 0f));
        shadowDisc.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        shadowDisc.transform.SetParent(cata, false); shadowDisc.transform.localScale = new Vector3(1.5f, 0.01f, 1.5f);
        var angel = new GameObject("The Light from the Roof (the angels that kept the faith)").AddComponent<Light>(); angel.transform.SetParent(cata, false);
        angel.type = LightType.Spot; angel.spotAngle = 22f; angel.range = 14f; angel.intensity = 4f; angel.color = new Color(1f, 0.97f, 0.86f); angel.transform.rotation = Quaternion.Euler(90, 0, 0); angel.shadows = LightShadows.None;
        var beam = Solid("Shaft of Light", cata, Vector3.zero, new Vector3(1.4f, 9f, 1.4f), Quaternion.identity, SunHaloMat("Angel Light", new Color(1f, 0.95f, 0.80f), 1.0f));
        Object.DestroyImmediate(beam.GetComponent<Collider>()); beam.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; beam.isStatic = false;

        // ----- the knight and the encounter -----
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, -5.5f));
        knight.enemy = null;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        knight.interactions = interactor;
        knight.showDebugHud = false;
        ApplyShadowmereArrival(knight);

        var encounter = new GameObject("Chapel Encounter").AddComponent<LuminarChapelEncounter>();
        encounter.player = knight;
        encounter.guardianHealth = guardianHealth;
        encounter.tellMesh = guardian.transform.Find("Visual").GetComponent<MeshRenderer>();
        encounter.walls = 1 << cWall;
        encounter.guardianLevel = 26;
        encounter.chapelIndex = 8; encounter.style = 8;
        encounter.bossName = "the Dark Paladin"; encounter.generalName = "Lumin Samuel"; encounter.townName = "Shadowmere"; encounter.rewardId = "bow_samuel";
        encounter.tune = 0.72f;
        encounter.reflections = reflections.ToArray(); encounter.reflectionTells = tells.ToArray();
        encounter.shadowMark = shadowDisc.transform; encounter.angelLight = angel; encounter.angelBeam = beam.transform;
        encounter.introLines = new[] {
            "In the middle of the nave stands a knight in black plate, the cross on its surcoat gone the colour of old bronze. It lifts its head when you lift yours. It has your shape. Over the altar, Lumin Samuel hangs in chains of shadow, among the helms of the knights he lost.",
            "Samuel said it in the tomb: it will copy you. Its reflections will step out of the mirrors and stand round you, every one the same. Strike the one that is not a reflection. Only the real one casts a shadow on the water; and now and then a light will fall on it from the roof.",
            "You cannot fix your eyes on it (no lock-on): look only as long as it takes to strike. Its sword comes two and three cuts at a time: guard just as the real one's lands. From further off it lunges: roll aside." };
        encounter.trialTitle = "Lumin Samuel's trial\nWhat does Scripture teach about demons?";
        encounter.answers = new[] { "Demons are symbolic representations of evil impulses within the human heart",
                                    "Demons are fallen angels who rebelled with Satan and actively work to oppose God's purposes and deceive humanity",
                                    "Demons can possess Christians and permanently steal their salvation",
                                    "Demons are equal in power to God's holy angels, creating a cosmic balance of good and evil" };
        encounter.rightAnswer = 1;
        encounter.wrongLines = new[] { "No. That is the kind of thing I told myself, the longer I looked at them. Look again, knight, and look at the Word, not at them." };
        encounter.rightLines = new[] {
            "Yes. Real, and fallen: angels who followed the Dragon in his rebellion and were cast down (Jude 6; Revelation 12:9). They tempt, and afflict, and deceive. But they cannot have a soul the Spirit has sealed, and they are not God's equals: created things, on a chain, working only as far as He allows (Job 1; Luke 10:18).",
            "I studied them until I admired them, and I forgot to look at the One who holds their chain. I will keep my eyes on Him now, and know the enemy only as well as I need to beat it.",
            "Kneel, knight, and receive the blessing. (E / Y)" };
        encounter.gate = gate;
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed;
        encounter.arenaMin = new Vector3(hall.x0 + 1f, 0f, hall.z0 + 0.8f); encounter.arenaMax = new Vector3(hall.x1 - 1f, 0f, hall.Front - 0.4f);
        rule.encounter = encounter; knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Gate Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, hall.z0 - 1.5f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the sanctum"; gatePoint.reach = 1.6f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var samUse = new GameObject("Lumin Samuel Use"); samUse.transform.SetParent(freed.transform, false); samUse.transform.position = hall.Stand + Vector3.back * 0.9f;
        var samPoint = samUse.AddComponent<LuminarUsePoint>();
        samPoint.action = LuminarUsePoint.ActionKind.General; samPoint.label = "Lumin Samuel"; samPoint.chapel = encounter; samPoint.reach = 2.2f;
        var exitUse = new GameObject("Out to Shadowmere"); exitUse.transform.SetParent(cata, false); exitUse.transform.position = new Vector3(hall.x0 + 1.1f, 0, hall.z1 - hall.side);
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "Shadowmere (the west door, onto the dry rise)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "Chapel Arrival 8";
        exitPoint.blessingRequired = true; exitPoint.chapel = encounter; exitPoint.reach = 1.8f;

        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:8";
        rewardHolder.transform.SetParent(cata, false);
        var keep = cata; cata = rewardHolder.transform;
        var reward = MakeChest("samuel-bow", LuminarChest.Contents.SamuelBow, ChestBy(hall), 180f, 300);
        reward.dungeon = "chapel8";
        cata = keep;

        interactor.points = new[] { gatePoint, samPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, ShadowNaveScene);
        Debug.Log("[Luminar] Shadowmere's nave built: the Dark Paladin and its reflections, Lumin Samuel, the way down to the barrow and out onto the dry rise.");
    }

    // the Dark Paladin's look, on the guardian and on each of its reflections: your shape, in black
    static void PaladinLook(Transform root, Material plate, Material cross, Material eyes)
    {
        float H = LuminarScale.KnightHeight;
        Bit(root, "Helm (black, plumed)", new Vector3(0, H * 0.93f, 0), new Vector3(0.34f, 0.36f, 0.36f), plate);
        Bit(root, "Plume (black)", new Vector3(0, H * 1.06f, -0.05f), new Vector3(0.06f, 0.18f, 0.34f), plate);
        Bit(root, "Eye-slit", new Vector3(0, H * 0.94f, 0.18f), new Vector3(0.22f, 0.04f, 0.03f), eyes);
        Bit(root, "Surcoat Cross (upright)", new Vector3(0, H * 0.62f, 0.26f), new Vector3(0.08f, 0.42f, 0.02f), cross);
        Bit(root, "Surcoat Cross (arm)", new Vector3(0, H * 0.68f, 0.26f), new Vector3(0.3f, 0.08f, 0.02f), cross);
        Bit(root, "Cape (black)", new Vector3(0, H * 0.55f, -0.27f), new Vector3(0.62f, 1.0f, 0.06f), plate);
        foreach (int s in new[] { -1, 1 }) Bit(root, "Pauldron", new Vector3(s * 0.36f, H * 0.8f, 0), new Vector3(0.24f, 0.16f, 0.3f), plate);
        Bit(root, "Shield (black, the cross dulled)", new Vector3(-0.45f, H * 0.5f, 0.2f), new Vector3(0.08f, 0.7f, 0.55f), plate);
        Bit(root, "Shield Cross", new Vector3(-0.5f, H * 0.52f, 0.2f), new Vector3(0.02f, 0.4f, 0.08f), cross);
        Bit(root, "Its Sword", new Vector3(0.5f, H * 0.5f, 0.45f), new Vector3(0.07f, 0.07f, 1.1f), plate);
    }

    // what a knight has on reaching the nave after Stormgate (only used when the scene is played on its own)
    static void ApplyShadowmereArrival(LuminarKnight knight)
    {
        knight.level = 24;
        knight.GetComponent<LuminarHealth>().maxHP = 100 + 12 * 23 + 8 + 10 + 12 + 15 + 12;   // 433, with the breastplate, helm, cloak, ring and buckler
        knight.attack = 12 + 3 * 23 + 12 + 4 + 3;                                             // 100, with Gideon's sword
        knight.defense = (int)(1.5f * 23) + 8 + 4 + 5 + 6 + 4 + 7;                            // 68
        knight.potions = 5;
        knight.potionHeal = 40;
    }
}
