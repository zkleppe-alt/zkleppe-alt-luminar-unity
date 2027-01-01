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
    [MenuItem("Luminar/11. Build Ironhold Sanctum (the Iron Wraith + Lumin Miriam)", priority = 11)]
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

        // ----- the room, as the artist drew it (Sanctuary.cs), and the porch at the head of the stair -----
        Hall9 h = HallOf("ironhold").At9(0f, -0.75f); GameObject gate = RaiseHall(h); var rule = cata.gameObject.AddComponent<LuminarSanctum>(); IronHall(h, rule); HallDone();
        var downPoint = Use9("Down to the Deepcut", new Vector3(0, 0, h.z0 - 7f), LuminarUsePoint.ActionKind.Enter, "the stair down to the Deepcut", 1.8f, null); downPoint.scene = "IronholdDeepcut"; downPoint.arriveAt = "Nave Stair Foot"; cPoints.Add(downPoint);
        
        // ----- the Lumin: hung over the altar, and (later) set down before it -----
        var (chained, freed) = Captive(h, "Lumin Miriam", "in chains", Mat("Chain Iron", new Color(0.42f, 0.42f, 0.46f)), chainMat);

        // ----- the Iron Wraith: a hooded thing in an iron crown, wound in chains, green fire for a face -----
        GameObject guardian = Actor("Guardian - Iron Wraith", new Vector3(0, 0, h.z0 + 11f), Mat("Iron Wraith Cloak", new Color(0.16f, 0.17f, 0.2f)));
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
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, h.z0 - 5.5f));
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
        encounter.bossName = "Iron Wraith"; encounter.generalName = "Lumin Miriam"; encounter.townName = "Ironhold"; encounter.rewardId = "armor_miriam";
        encounter.tune = 0.75f;
        encounter.introLines = new[] {
            "The Iron Wraith holds Ironhold's chapel. Above the altar, Lumin Miriam hangs in its chains.",
            "It is only solid while it acts: drifting, the blade passes through it. Strike as it swings, or in the moment after.",
            "Read the red flash. Roll from the iron slam (it can't be blocked), step out of the chain's line, and break sideways from the charge." };
        encounter.trialTitle = "Lumin Miriam's trial\nThe attribute of God's aseity (self-existence) means:";
        encounter.answers = new[] { "God is all-powerful and can do anything He wills", "God exists completely from Himself, needing nothing outside Himself", "God is present everywhere at all times", "God has always existed and had no beginning" };
        encounter.rightAnswer = 1;
        encounter.wrongLines = new[] { "No. That is true of Him, knight, but it is not His aseity. Ask yourself what He needs." };
        encounter.rightLines = new[] {
            "Yes. Of Himself: a se. He is the uncaused cause, and depends on nothing for His being or His goodness. I AM THAT I AM (Exodus 3:14).",
            "Everything else exists because He wills it. I forged my armour as if I were the one holding myself up. I never was.",
            "Kneel, knight, and receive the blessing. (E / Y)" };
        encounter.gate = gate;
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed;
        encounter.ring = ring.transform; encounter.lashLine = lash.transform;
        encounter.arenaMin = new Vector3(h.x0 + 0.6f, 0f, h.z0 + 0.6f); encounter.arenaMax = new Vector3(h.x1 - 0.6f, 0f, h.Front - 0.4f);
        rule.encounter = encounter; knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Gate Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, h.z0 - 1.5f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the sanctum"; gatePoint.reach = 1.6f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var miriamUse = new GameObject("Lumin Miriam Use"); miriamUse.transform.SetParent(freed.transform, false); miriamUse.transform.position = h.Stand + Vector3.back * 0.9f;
        var miriamPoint = miriamUse.AddComponent<LuminarUsePoint>();
        miriamPoint.action = LuminarUsePoint.ActionKind.General; miriamPoint.label = "Lumin Miriam"; miriamPoint.chapel = encounter; miriamPoint.reach = 2.2f;
        var exitUse = new GameObject("Out to Ironhold"); exitUse.transform.SetParent(cata, false); exitUse.transform.position = new Vector3(h.x0 + 1.1f, 0, h.z1 - h.side);
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "Ironhold (the west door, to the churchyard)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "Chapel Arrival 1";
        exitPoint.blessingRequired = true; exitPoint.chapel = encounter; exitPoint.reach = 1.8f;

        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:1";
        rewardHolder.transform.SetParent(cata, false);
        var keep = cata; cata = rewardHolder.transform;
        var reward = MakeChest("miriam-armour", LuminarChest.Contents.MiriamArmour, ChestBy(h), 180f, 150);
        reward.dungeon = "chapel1";
        cata = keep;

        interactor.points = new[] { gatePoint, miriamPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, "IronholdSanctum");
        Debug.Log("[Luminar] Ironhold's nave built: the Iron Wraith, Lumin Miriam, the way down to the Deepcut and out to the churchyard.");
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
