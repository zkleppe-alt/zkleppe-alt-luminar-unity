using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 15: Thornwood's nave, the chapel up in the Chapel Oak, reached from below by the stair out of the brothers' rest in
// the root-crypts (chapter 4's last fight). The browser's chapel-3 sanctum (15 x 11 tiles, bramble clumps at the walls) in
// its living wood: oak plank walls, pillars that are trunks still growing, roots through the floorboards and over the walls,
// green light through the leaves in the high windows. The Root Fiend keeps it (570 HP, level 11): fists, the burrow, lines of
// root from the floor, a charge, and the shoots it puts up behind you that feed it while they live. General Deborah hangs in
// its roots over the altar until it falls; then her question (original sin), the blessing (chapel:3), and her helm.
public static partial class LuminarSceneBuilder
{
    [MenuItem("Luminar/15. Build Thornwood Sanctum (the Root Fiend + Lumin Deborah)", priority = 15)]
    public static void BuildThornwoodSanctum()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.12f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 14f; RenderSettings.fogEndDistance = 44f;
        RenderSettings.fogColor = new Color(0.06f, 0.07f, 0.04f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.06f, 0.07f, 0.04f); }

        cata = new GameObject("Thornwood Sanctum").transform;
        cStone = kStone = Matte("Oak Nave Planks", new Color(0.45f, 0.33f, 0.21f));
        cFloor = kFloor = Matte("Oak Nave Floor", new Color(0.36f, 0.26f, 0.16f));
        cDark = kDark = Matte("Oak Nave Dark", new Color(0.20f, 0.14f, 0.09f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cWood = Matte("Oak Nave Beam", new Color(0.30f, 0.21f, 0.13f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        Material bark = Matte("Living Bark", new Color(0.33f, 0.25f, 0.17f)), root = Matte("Root", new Color(0.29f, 0.21f, 0.13f));
        Material rot = Glow("Root Rot", new Color(0.42f, 0.23f, 0.55f), 0.5f), leaf = Matte("Oak Leaves", new Color(0.24f, 0.40f, 0.18f));
        Material bramble = Matte("Bramble", new Color(0.24f, 0.34f, 0.17f)), thorn = Matte("Thorn", new Color(0.45f, 0.36f, 0.24f));
        Material greenLight = Glow("Leaf Light", new Color(0.62f, 0.86f, 0.46f), 1.1f), lampFire = Glow("Oak Nave Lamp", new Color(1f, 0.78f, 0.42f), 2.2f);

        // ----- the room, as the artist drew it (Sanctuary.cs), and the porch at the head of the stair -----
        Hall9 h = HallOf("thornwood").At9(0f, 0f); GameObject gate = RaiseHall(h); var sockets = ThornHall(h); HallDone();
        var downPoint = Use9("Down to the Crypts", new Vector3(0, 0, h.z0 - 7f), LuminarUsePoint.ActionKind.Enter, "the stair down to the root-crypts", 1.8f, null); downPoint.scene = RootCryptsScene; downPoint.arriveAt = "Nave Stair Foot"; cPoints.Add(downPoint);
        
        // ----- the Lumin: hung over the altar, and (later) set down before it -----
        var (chained, freed) = Captive(h, "Lumin Deborah", "in the roots", root, root);

        // ----- the Root Fiend: a hulk of root and bark, fists like stumps, the rot glowing in the splits -----
        GameObject guardian = Actor("Guardian - Root Fiend", new Vector3(0, 0, h.z0 + 11f), bark);
        var guardianHealth = guardian.AddComponent<LuminarHealth>();
        guardianHealth.maxHP = 570;
        guardian.transform.localScale = Vector3.one * 1.6f;
        guardian.transform.rotation = Quaternion.Euler(0, 180f, 0);
        Transform gv = guardian.transform;
        float H = LuminarScale.KnightHeight;
        Bit(gv, "Bark Shoulders", new Vector3(0, H * 0.78f, 0), new Vector3(0.95f, 0.45f, 0.6f), bark);
        Bit(gv, "Head Knot", new Vector3(0, H * 1.02f, 0.05f), new Vector3(0.42f, 0.38f, 0.42f), bark);
        Bit(gv, "Rot Eyes", new Vector3(0, H * 1.03f, 0.26f), new Vector3(0.28f, 0.08f, 0.04f), rot);
        Bit(gv, "Rot Split", new Vector3(0.1f, H * 0.6f, 0.3f), new Vector3(0.12f, 0.5f, 0.05f), rot);
        foreach (int s in new[] { -1, 1 })
        {
            Bit(gv, "Root Arm", new Vector3(s * 0.62f, H * 0.5f, 0.05f), new Vector3(0.24f, 0.9f, 0.24f), root);
            Bit(gv, "Stump Fist", new Vector3(s * 0.66f, H * 0.18f, 0.1f), new Vector3(0.42f, 0.42f, 0.42f), bark);
            Bit(gv, "Root Leg", new Vector3(s * 0.22f, H * 0.12f, 0), new Vector3(0.3f, 0.4f, 0.3f), root);
        }
        for (int k = 0; k < 6; k++) Bit(gv, "Shoot on its Back", new Vector3(Mathf.Sin(k) * 0.3f, H * (0.95f + k * 0.05f), -0.2f - k * 0.03f), new Vector3(0.06f, 0.5f, 0.06f), k % 2 == 0 ? leaf : root);
        var fiendLight = new GameObject("Rot Light").AddComponent<Light>();
        fiendLight.transform.SetParent(gv, false); fiendLight.transform.localPosition = new Vector3(0, H * 0.9f, 0.5f);
        fiendLight.type = LightType.Point; fiendLight.range = 5f; fiendLight.intensity = 1.4f; fiendLight.color = new Color(0.62f, 0.3f, 0.9f);
        // what it shows: the ring (a pound, and where it will burst up), the thrust's line, the lines of root, the heaving earth
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name = "Pound Ring";
        Object.DestroyImmediate(ring.GetComponent<Collider>()); ring.GetComponent<Renderer>().sharedMaterial = Glow("Root Fiend Ring", new Color(1f, 0.35f, 0.3f), 1.2f);
        ring.transform.SetParent(cata, false);
        var lash = GameObject.CreatePrimitive(PrimitiveType.Cube); lash.name = "Thrust Line";
        Object.DestroyImmediate(lash.GetComponent<Collider>()); lash.GetComponent<Renderer>().sharedMaterial = Glow("Root Fiend Line", new Color(1f, 0.35f, 0.3f), 1.0f);
        lash.transform.SetParent(cata, false);
        var spikes = new List<Transform>();
        for (int k = 0; k < 5; k++)
        {
            var sp = GameObject.CreatePrimitive(PrimitiveType.Cube); sp.name = "Line of Root " + (k + 1);
            Object.DestroyImmediate(sp.GetComponent<Collider>()); sp.GetComponent<Renderer>().sharedMaterial = Glow("Root Fiend Spikes", new Color(0.75f, 0.3f, 0.9f), 1.0f);
            sp.transform.SetParent(cata, false); sp.SetActive(false); spikes.Add(sp.transform);
        }
        var mound = new GameObject("Heaving Earth"); mound.transform.SetParent(cata, false);
        { var m1 = Solid("Earth Mound", mound.transform, Vector3.up * 0.15f, new Vector3(1.8f, 0.3f, 1.8f), Quaternion.Euler(0, 45, 0), Matte("Root-crypt Earth", new Color(0.26f, 0.21f, 0.15f))); Object.DestroyImmediate(m1.GetComponent<Collider>()); m1.isStatic = false;
          for (int k = 0; k < 4; k++) { var r = Solid("Mound Root", mound.transform, new Vector3(Mathf.Sin(k * 1.6f) * 0.6f, 0.35f, Mathf.Cos(k * 1.6f) * 0.6f), new Vector3(0.12f, 0.5f, 0.12f), Quaternion.Euler(k * 20, 0, 25), root); Object.DestroyImmediate(r.GetComponent<Collider>()); r.isStatic = false; } }
        mound.SetActive(false);

        // ----- the knight, the shoots, the encounter -----
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, h.z0 - 5.5f));
        var shoots = new List<LuminarClaw>();
        for (int k = 0; k < 6; k++)
        {
            var sh = MakeClaw(new Vector3(-8f + k * 3f, 0f, 1f), 60, 8, "A Shoot of the Root");
            sh.transform.SetParent(cata, true); sh.rooted = true;
            var vis = sh.transform.Find("Visual"); if (vis != null) vis.GetComponent<Renderer>().enabled = false;
            RootBody(h, sh.transform);
            sh.tellMesh = null;
            shoots.Add(sh);
        }
        Wire(knight, shoots, cWall);
        foreach (var sh in shoots) sh.gameObject.SetActive(false);
        knight.enemy = null;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        knight.interactions = interactor;
        knight.showDebugHud = false;
        ApplyThornwoodArrival(knight);

        var encounter = new GameObject("Chapel Encounter").AddComponent<LuminarChapelEncounter>();
        encounter.player = knight;
        encounter.guardianHealth = guardianHealth;
        encounter.tellMesh = guardian.transform.Find("Visual").GetComponent<MeshRenderer>();
        encounter.walls = 1 << cWall;
        encounter.guardianLevel = 11;
        encounter.chapelIndex = 3; encounter.style = 3;
        encounter.bossName = "Root Fiend"; encounter.generalName = "Lumin Deborah"; encounter.townName = "Thornwood"; encounter.rewardId = "helm_deborah";
        encounter.tune = 0.75f;
        encounter.introLines = new[] {
            "The Root Fiend holds Thornwood's chapel. Over the altar, Lumin Deborah hangs in its roots.",
            "Read the tell, not the blow. Roll from its pound (it can't be blocked), step off the lines of root, and break sideways from the charge. When it sinks into the floor your blade bites only earth: when the floor heaves under you, roll clear.",
            "And it puts up shoots behind you, from under the floor. Every one alive knits it back together. Cut them down." };
        encounter.trialTitle = "Lumin Deborah's trial\nWhat is 'original sin' in Christian theology?";
        encounter.answers = new[] { "The specific sins of Adam and Eve in the Garden only", "The tendency humans have to sin that is learned from bad examples", "The inherited guilt and corrupted nature all humans possess because of Adam's first sin", "The first sin a person commits when they reach the age of accountability" };
        encounter.rightAnswer = 2;
        encounter.wrongLines = new[] { "No. Look further in, knight. It is not learned on the road, and it did not stay in the Garden." };
        encounter.rightLines = new[] {
            "Yes. In Adam all fell: his guilt counted to us, and a nature bent from the start. “By one man sin entered into the world, and death by sin; and so death passed upon all men, for that all have sinned.” (Romans 5:12)",
            "I watched the wall for the rot, and it was under my own floor. It was in me. Only He could search me, and know me, and not throw me away.",
            "Kneel, knight, and receive the blessing. (E / Y)" };
        encounter.gate = gate;
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed;
        encounter.ring = ring.transform; encounter.lashLine = lash.transform;
        encounter.spikes = spikes.ToArray(); encounter.mound = mound.transform;
        encounter.shoots = shoots.ToArray();
        encounter.shootSpots = sockets.ToArray();
        encounter.arenaMin = new Vector3(h.x0 + 0.6f, 0f, h.z0 + 0.6f); encounter.arenaMax = new Vector3(h.x1 - 0.6f, 0f, h.Front - 0.4f);
        knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Gate Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, h.z0 - 1.5f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the sanctum"; gatePoint.reach = 1.6f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var debUse = new GameObject("Lumin Deborah Use"); debUse.transform.SetParent(freed.transform, false); debUse.transform.position = h.Stand + Vector3.back * 0.9f;
        var debPoint = debUse.AddComponent<LuminarUsePoint>();
        debPoint.action = LuminarUsePoint.ActionKind.General; debPoint.label = "Lumin Deborah"; debPoint.chapel = encounter; debPoint.reach = 2.2f;
        var exitUse = new GameObject("Out to Thornwood"); exitUse.transform.SetParent(cata, false); exitUse.transform.position = new Vector3(h.x0 + 1.1f, 0, h.z1 - h.side);
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "Thornwood (the chapel door, out onto the Chapel Oak)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "Chapel Arrival 3";
        exitPoint.blessingRequired = true; exitPoint.chapel = encounter; exitPoint.reach = 1.8f;

        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:3";
        rewardHolder.transform.SetParent(cata, false);
        var keep = cata; cata = rewardHolder.transform;
        var reward = MakeChest("deborah-helm", LuminarChest.Contents.DeborahHelm, ChestBy(h), 180f, 200);
        reward.dungeon = "chapel3";
        cata = keep;

        interactor.points = new[] { gatePoint, debPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, "ThornwoodSanctum");
        Debug.Log("[Luminar] Thornwood's nave built: the Root Fiend and its shoots, Lumin Deborah, the way down to the crypts and out onto the Chapel Oak.");
    }

    // what a knight has on reaching the nave after Hearthvale, Ironhold, Saltmere and the root-crypts (only used when the scene
    // is played on its own; coming up the stair, the save's knight is loaded instead)
    static void ApplyThornwoodArrival(LuminarKnight knight)
    {
        knight.level = 10;
        knight.GetComponent<LuminarHealth>().maxHP = 100 + 9 * 12 + 8;   // 216, with Miriam's breastplate
        knight.attack = 12 + 9 * 3 + 6 + 4;                              // 49, with Aiden's blade and Caleb's gauntlets
        knight.defense = (int)(1.5f * 9) + 8 + 4;                        // 25
        knight.potions = 4;
        knight.potionHeal = 40;
    }
}
