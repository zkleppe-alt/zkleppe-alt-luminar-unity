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

    [MenuItem("Luminar/13. Build Saltmere Sanctum (the Tide Specter + Lumin Caleb)", priority = 13)]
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

        // ----- the room, as the artist drew it (Sanctuary.cs), and the porch at the head of the stair -----
        Hall9 h = HallOf("saltmere").At9(0f, 0f); GameObject gate = RaiseHall(h); var stones = SaltHall(h); HallDone();
        var downPoint = Use9("Down to the Sea-caves", new Vector3(0, 0, h.z0 - 7f), LuminarUsePoint.ActionKind.Enter, "the stair down to the sea-caves", 1.8f, null); downPoint.scene = SeaCavesScene; downPoint.arriveAt = "Nave Stair Foot"; cPoints.Add(downPoint);
        
        // ----- the Lumin: hung over the altar, and (later) set down before it -----
        var (chained, freed) = Captive(h, "Lumin Caleb", "in chains", Mat("Chain Iron", new Color(0.42f, 0.42f, 0.46f)), net);

        // ----- the Tide Specter: a drowned thing in weed, sea-green fire for a face, a trident -----
        Material cloak = Mat("Tide Specter Body", new Color(0.16f, 0.36f, 0.38f));
        GameObject guardian = Actor("Guardian - Tide Specter", new Vector3(0, 0, h.z0 + 11f), cloak);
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
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, h.z0 - 5.5f));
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
        encounter.bossName = "Tide Specter"; encounter.generalName = "Lumin Caleb"; encounter.townName = "Saltmere"; encounter.rewardId = "gauntlets_caleb";
        encounter.tune = 0.75f;
        encounter.introLines = new[] {
            "The Tide Specter holds Saltmere's chapel. Over the altar, Lumin Caleb hangs in the old bell-nets.",
            "It comes and goes like the water. When it sinks, your blade cuts only water: watch the fin, and when the water bulges under you, be up on a counting-stone. It will strike the rock.",
            "Its tidal wall breaks only on a stone. As it loses, the water takes the stones, one by one. Strike when it has spent itself." };
        encounter.trialTitle = "Lumin Caleb's trial\nWhat does the Imago Dei (the Image of God) in man primarily refer to?";
        encounter.answers = new[] { "That humans physically resemble God in their bodies", "That humans are rational, moral, relational beings who reflect God's character and represent Him", "That only Adam and Eve bore God's image, before the fall", "That only the immortal soul is made in God's image" };
        encounter.rightAnswer = 1;
        encounter.wrongLines = new[] { "No. Think on the names on the stones below, knight. What is it in a man that God made like Himself?" };
        encounter.rightLines = new[] {
            "Yes. “So God created man in his own image, in the image of God created he him; male and female created he them.” (Genesis 1:27)",
            "We reason, we choose the right, we love, and we stand for Him in the world He made. Every one of those names in the caves bore that image. I counted them as numbers.",
            "Kneel, knight, and receive the blessing. (E / Y)" };
        encounter.gate = gate;
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed;
        encounter.ring = ring.transform; encounter.lashLine = lash.transform;
        encounter.stones = stones.ToArray();
        encounter.fin = fin.transform; encounter.wave = wave.transform; encounter.pool = pool.transform;
        encounter.arenaMin = new Vector3(h.x0 + 0.6f, 0f, h.z0 + 0.6f); encounter.arenaMax = new Vector3(h.x1 - 0.6f, 0f, h.Front - 0.4f);
        knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Gate Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, h.z0 - 1.5f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the sanctum"; gatePoint.reach = 1.6f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var calebUse = new GameObject("Lumin Caleb Use"); calebUse.transform.SetParent(freed.transform, false); calebUse.transform.position = h.Stand + Vector3.back * 0.9f;
        var calebPoint = calebUse.AddComponent<LuminarUsePoint>();
        calebPoint.action = LuminarUsePoint.ActionKind.General; calebPoint.label = "Lumin Caleb"; calebPoint.chapel = encounter; calebPoint.reach = 2.2f;
        var exitUse = new GameObject("Out to Saltmere"); exitUse.transform.SetParent(cata, false); exitUse.transform.position = new Vector3(h.x0 + 1.1f, 0, h.z1 - h.side);
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "Saltmere (the west door, to the churchyard)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "Chapel Arrival 2";
        exitPoint.blessingRequired = true; exitPoint.chapel = encounter; exitPoint.reach = 1.8f;

        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:2";
        rewardHolder.transform.SetParent(cata, false);
        var keep = cata; cata = rewardHolder.transform;
        var reward = MakeChest("caleb-gauntlets", LuminarChest.Contents.CalebGauntlets, ChestBy(h), 180f, 180);
        reward.dungeon = "chapel2";
        cata = keep;

        interactor.points = new[] { gatePoint, calebPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, "SaltmereSanctum");
        Debug.Log("[Luminar] Saltmere's nave built: the Tide Specter, the counting-stones, Lumin Caleb, the way down to the sea-caves and out to the churchyard.");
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
