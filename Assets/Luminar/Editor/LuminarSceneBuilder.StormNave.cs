using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 24: Stormgate Cathedral's nave on the Temple Mount, up the stair from the Guards' Rest in the royal crypt
// (chapter 8's last fight). A tall Romanesque nave in pale limestone, royal blue and gold, its seven bells silent in the
// tower, storm-light flickering in the clerestory, the assembly's benches thrown down. In the middle of it, King Karl,
// the Thunder Lord in him: a blade only wounds the man, so the knight's will not land. Turn his blows (a parry, guard just
// as they land) and every one drives the storm out of him (encounter style 7). General Ruth hangs in chains of lightning
// over the altar; then her question (the two marks of a true church), the blessing (chapel:7), the captain's buckler,
// and the King himself, set free, on his knees before the altar.
public static partial class LuminarSceneBuilder
{
    const float SNW = 11.5f, SND = 24f, SNH = 17f;   // half-width, depth and height of the nave

    [MenuItem("Luminar/24. Build Stormgate Sanctum (the Thunder Lord in King Karl + General Ruth)", priority = 24)]
    public static void BuildStormgateSanctum()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.22f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 12f; RenderSettings.fogEndDistance = 48f;
        RenderSettings.fogColor = new Color(0.08f, 0.09f, 0.13f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.04f, 0.05f, 0.08f); }

        StormgateMaterials();
        cata = new GameObject("Stormgate Sanctum").transform;
        cStone = kStone = sgStone;
        cFloor = kFloor = sgPave;
        cDark = kDark = sgStoneDark;
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cWood = sgOak;
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        Material ash = sgPaveDark, fire = Glow("Storm-light in the Beams", new Color(0.62f, 0.80f, 1f), 2.2f);
        Material redLight = Glow("Clerestory (storm-light)", new Color(0.62f, 0.76f, 1f), 1.3f), banner = sgBlue;
        Material clinker = Matte("King's Steel", new Color(0.52f, 0.54f, 0.58f)), seam = Glow("Lightning on him", new Color(0.70f, 0.88f, 1f), 2.8f), boltM = Glow("Storm Bolt", new Color(0.80f, 0.92f, 1f), 2.6f);
        Material candle = Glow("Altar Candle", new Color(1f, 0.82f, 0.5f), 2.0f);

        // ----- the stair up from the crypt, and the sanctum gate -----
        CRoom("The Crypt Stair Head", -2f, -8f, 2f, 0f, 0f, 4.2f, gaps: new[] { new Gap('N', 0f, 3f, 3.6f) });
        var down = new GameObject("Down to the Crypt"); down.transform.SetParent(cata, false); down.transform.position = new Vector3(0, 0, -7f);
        var downPoint = down.AddComponent<LuminarUsePoint>();
        downPoint.action = LuminarUsePoint.ActionKind.Enter; downPoint.label = "the stair down to the royal crypt"; downPoint.scene = RoyalCryptScene; downPoint.arriveAt = "Nave Stair Foot"; downPoint.reach = 1.8f;
        cPoints.Add(downPoint);
        var head = new GameObject("Crypt Stair Head"); head.transform.SetParent(cata, false); head.transform.SetPositionAndRotation(new Vector3(0, 0.05f, -5.5f), Quaternion.identity);
        foreach (int s in new[] { -1, 1 }) { var f = Flame(cata, Vector3.zero, 0.16f, 6f); f.transform.position = new Vector3(s * 1.85f, 2.4f, -4f); }
        var gate = new GameObject("The Sanctum Gate");
        gate.transform.SetParent(cata, false);
        for (int k = 0; k < 9; k++) { var b = Solid("Gate Bar", gate.transform, new Vector3(-1.4f + k * 0.35f, 1.8f, 0f), new Vector3(0.1f, 3.6f, 0.1f), Quaternion.identity, k % 2 == 0 ? sgGold : cIron); Object.DestroyImmediate(b.GetComponent<Collider>()); }
        { var b = Solid("Gate Rail", gate.transform, new Vector3(0, 3.4f, 0f), new Vector3(3.1f, 0.14f, 0.14f), Quaternion.identity, cIron); Object.DestroyImmediate(b.GetComponent<Collider>()); }
        var gateBlock = Solid("Gate Blocker", gate.transform, new Vector3(0, 1.8f, 0f), new Vector3(3f, 3.6f, 0.3f), Quaternion.identity, cStone, cWall);
        gateBlock.GetComponent<Renderer>().enabled = false;

        // ----- the nave: 23 x 24 m, 17 high; round arcades, a clerestory flickering with storm-light, the altar at the head -----
        CRoom("Stormgate Cathedral's Nave", -SNW, 0f, SNW, SND, 0f, SNH, gaps: new[] { new Gap('S', 0f, 3f, 3.6f), new Gap('W', 21.5f, 2.4f, 3.4f) });
        foreach (int sd in new[] { -1, 1 })
        {
            for (float z = 2.5f; z < SND - 3f; z += 3.6f)
            {
                RomanColumn(cata, new Vector3(sd * (SNW - 2.8f), 0f, z), 7.2f, 1.0f, sgMarble, sgStone);
                CB("Arcade Spandrel", sd * (SNW - 2.8f) - 0.5f, 7.2f, z - 1.8f, sd * (SNW - 2.8f) + 0.5f, 9.0f, z + 1.8f, cStone, false);
                var w = Solid("Clerestory Window (storm-light)", cata, new Vector3(sd * (SNW - 0.03f), 12.5f, z + 1.8f), new Vector3(0.05f, 3.2f, 1.2f), Quaternion.identity, redLight); Object.DestroyImmediate(w.GetComponent<Collider>());
                var bn = Solid("Hanging Banner", cata, new Vector3(sd * (SNW - 2.8f), 5.6f, z), new Vector3(1.1f, 2.6f, 0.04f), Quaternion.Euler(0, 90, 0), sgBlue); Object.DestroyImmediate(bn.GetComponent<Collider>());
            }
            CB("Blue Dado", sd * SNW - sd * 0.04f - 0.02f, 0f, 0.5f, sd * SNW - sd * 0.04f + 0.02f, 1.2f, SND - 0.5f, sgBlue, false);
        }
        for (float z = 1.5f; z < SND; z += 3f)   // the oak roof, a Norse frame under the stone: tie-beams, the storm crawling along them
        {
            var bm = Solid("Tie-beam", cata, new Vector3(0, SNH - 0.6f, z), new Vector3(SNW * 2f, 0.45f, 0.45f), Quaternion.identity, cWood); Object.DestroyImmediate(bm.GetComponent<Collider>());
            if (((int)z) % 2 == 1) { var cr = Solid("Storm-light on the Beam", cata, new Vector3(0, SNH - 0.84f, z), new Vector3(SNW * 1.3f, 0.03f, 0.06f), Quaternion.identity, fire); Object.DestroyImmediate(cr.GetComponent<Collider>()); }
        }
        // the assembly's benches thrown down across the floor
        for (int k = 0; k < 10; k++)
        {
            float x = (k % 2 == 0 ? -1 : 1) * (2.5f + (k * 37 % 5) * 0.9f), z = 3f + k * 1.3f;
            var bench = Solid("Thrown-down Bench", cata, new Vector3(x, 0.25f, z), new Vector3(3.2f, 0.4f, 0.5f), Quaternion.Euler(0, (k * 53) % 70 - 35, k % 3 == 0 ? 70 : 0), sgOak);
            Object.DestroyImmediate(bench.GetComponent<Collider>());
        }
        // the altar at the head, on its dais; over it, the seven bells' ropes hanging still
        CB("Altar Dais", -3.5f, 0f, SND - 3.5f, 3.5f, 0.4f, SND, cDark);
        CB("Altar", -1.3f, 0.4f, SND - 2.4f, 1.3f, 1.4f, SND - 1.4f, sgMarble);
        CB("Altar Top", -1.45f, 1.4f, SND - 2.5f, 1.45f, 1.55f, SND - 1.3f, Matte("Altar Linen", new Color(0.92f, 0.90f, 0.86f)));
        CB("Altar Frontal", -1.3f, 0.5f, SND - 2.44f, 1.3f, 1.35f, SND - 2.4f, sgBlue, false);
        CB("Altar Step", -2.5f, 0f, SND - 4f, 2.5f, 0.2f, SND - 3.5f, cDark);
        { var c = Solid("Altar Candle", cata, new Vector3(0, 1.85f, SND - 1.9f), new Vector3(0.08f, 0.5f, 0.08f), Quaternion.identity, candle); Object.DestroyImmediate(c.GetComponent<Collider>()); var f = Flame(cata, Vector3.zero, 0.1f, 5f); f.transform.position = new Vector3(0, 2.15f, SND - 1.9f); }
        CB("Apse Cross", -0.2f, 6f, SND - 0.25f, 0.2f, 11f, SND - 0.1f, sgGold, false);
        CB("Apse Cross Arm", -1.6f, 9.2f, SND - 0.25f, 1.6f, 9.6f, SND - 0.1f, sgGold, false);
        for (int k = 0; k < 7; k++) { var rope = Solid("Bell Rope (still)", cata, new Vector3(-6f + k * 2f, SNH - 4f, SND - 5f), new Vector3(0.05f, 8f, 0.05f), Quaternion.identity, Matte("Bell Rope", new Color(0.66f, 0.55f, 0.36f))); Object.DestroyImmediate(rope.GetComponent<Collider>()); }
        var naveGlow = new GameObject("Nave Light").AddComponent<Light>();
        naveGlow.transform.SetParent(cata, false); naveGlow.transform.position = new Vector3(0, 12f, 11f);
        naveGlow.type = LightType.Point; naveGlow.range = 32f; naveGlow.intensity = 1.0f; naveGlow.color = new Color(0.78f, 0.86f, 1f);
        var altarLight = new GameObject("Altar Light").AddComponent<Light>();
        altarLight.transform.SetParent(cata, false); altarLight.transform.position = new Vector3(0, 10f, SND - 3.5f);
        altarLight.type = LightType.Spot; altarLight.range = 18f; altarLight.spotAngle = 50f; altarLight.intensity = 2.4f; altarLight.color = new Color(1f, 0.92f, 0.78f);
        altarLight.transform.rotation = Quaternion.Euler(80f, 0, 0);

        // ----- General Ruth: in chains of lightning over the altar, and (later) set down before it -----
        float gz = SND - 1.7f;
        var chained = new GameObject("General Ruth (in chains)"); chained.transform.SetParent(cata, false);
        GameObject ruthHung = Npc("General Ruth", new Vector3(0, 4.8f, gz), null, 1f, "soldier");
        ruthHung.transform.SetParent(chained.transform, true); ruthHung.transform.rotation = Quaternion.Euler(0, 180f, 0);
        foreach (var (dx, dy, ex) in new[] { (-0.35f, 1.5f, -2.6f), (0.35f, 1.5f, 2.6f), (-0.2f, 0.4f, -1.6f), (0.2f, 0.4f, 1.6f) })
        {
            Vector3 from = new Vector3(dx, 4.8f + dy, gz), to = new Vector3(ex, SNH, gz + 0.5f);
            var link = Solid("Chain of Lightning", chained.transform, (from + to) / 2, new Vector3(0.1f, Vector3.Distance(from, to), 0.1f), Quaternion.FromToRotation(Vector3.up, to - from), seam);
            Object.DestroyImmediate(link.GetComponent<Collider>());
        }
        var freed = new GameObject("General Ruth (freed)"); freed.transform.SetParent(cata, false);
        GameObject ruth = Npc("General Ruth", new Vector3(0, 0.4f, SND - 3.0f), null, 1f, "soldier");
        ruth.transform.SetParent(freed.transform, true); ruth.transform.rotation = Quaternion.Euler(0, 180f, 0);
        // King Karl himself, the storm gone out of him, on his knees before the altar (shown when the Thunder Lord falls)
        var kingFree = new GameObject("King Karl (the storm gone out of him)"); kingFree.transform.SetParent(cata, false);
        var karl = Person(kingFree.transform, new VFolk { name = "King Karl", look = "soldier", lines = new[] {
            "(The king kneels on the step, his crown on the floor beside him. His hands are shaking.)",
            "I let the cathedral go quiet, knight. I kept the walls and the treasury and the fleet, and I never once asked who was preaching to my people. The storm came in by the door I left open.",
            "And you did not strike me. You turned every blow, and let me go. Ruth's teaching, I think. Go and hear her; I will stay here a while, on my knees, where a king should be." } },
            new Vector3(2.4f, 0.4f, SND - 4.4f), 200f, true);
        cPoints.Add(karl);
        kingFree.SetActive(false);

        // ----- the Thunder Lord, in King Karl: the king in his armour and crown, storm-light crawling over him -----
        GameObject guardian = Actor("Guardian - The Thunder Lord (in King Karl)", new Vector3(0, 0, 12f), clinker);
        var guardianHealth = guardian.AddComponent<LuminarHealth>();
        guardianHealth.maxHP = 770;
        guardian.transform.localScale = Vector3.one * 1.12f;
        guardian.transform.rotation = Quaternion.Euler(0, 180f, 0);
        Transform gv = guardian.transform;
        float H = LuminarScale.KnightHeight;
        Bit(gv, "Mantle (royal blue)", new Vector3(0, H * 0.62f, -0.1f), new Vector3(0.75f, 0.9f, 0.3f), sgBlue);
        Bit(gv, "Crown", new Vector3(0, H * 1.08f, 0), new Vector3(0.36f, 0.14f, 0.36f), sgGold);
        Bit(gv, "Eyes (white with storm)", new Vector3(0, H * 0.98f, 0.2f), new Vector3(0.24f, 0.05f, 0.03f), seam);
        for (int k = 0; k < 6; k++) Bit(gv, "Lightning crawling on him", new Vector3(((k * 37) % 5 - 2) * 0.14f, H * (0.3f + (k % 3) * 0.22f), 0.26f), new Vector3(0.04f, 0.28f, 0.02f), seam);
        foreach (int s in new[] { -1, 1 }) Bit(gv, "Gauntlet", new Vector3(s * 0.5f, H * 0.42f, 0.15f), new Vector3(0.2f, 0.24f, 0.2f), clinker);
        Bit(gv, "The King's Sword", new Vector3(0.5f, H * 0.5f, 0.45f), new Vector3(0.08f, 0.08f, 1.1f), clinker);
        var heat = new GameObject("The Storm in Him").AddComponent<Light>();
        heat.transform.SetParent(gv, false); heat.transform.localPosition = new Vector3(0, H * 0.7f, 0.6f);
        heat.type = LightType.Point; heat.range = 8f; heat.intensity = 2.2f; heat.color = new Color(0.65f, 0.82f, 1f);
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name = "Thunder Ring";
        Object.DestroyImmediate(ring.GetComponent<Collider>()); ring.GetComponent<Renderer>().sharedMaterial = Glow("Thunder Ring", new Color(0.6f, 0.8f, 1f), 1.3f);
        ring.transform.SetParent(cata, false);
        var lash = GameObject.CreatePrimitive(PrimitiveType.Cube); lash.name = "Volley Line";
        Object.DestroyImmediate(lash.GetComponent<Collider>()); lash.GetComponent<Renderer>().sharedMaterial = Glow("Volley Line", new Color(0.6f, 0.8f, 1f), 1.0f);
        lash.transform.SetParent(cata, false);
        var bolts = new List<Transform>();
        for (int k = 0; k < 40; k++)
        {
            var b = new GameObject("Storm Bolt " + (k + 1)).transform; b.SetParent(cata, false);
            var sh = Solid("Bolt", b, Vector3.zero, new Vector3(0.14f, 0.14f, 0.7f), Quaternion.Euler(0, 0, 45), boltM); Object.DestroyImmediate(sh.GetComponent<Collider>()); sh.isStatic = false;
            b.gameObject.SetActive(false); bolts.Add(b);
        }

        // ----- the knight and the encounter -----
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, -5.5f));
        knight.enemy = null;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        knight.interactions = interactor;
        knight.showDebugHud = false;
        ApplyStormgateArrival(knight);

        var encounter = new GameObject("Chapel Encounter").AddComponent<LuminarChapelEncounter>();
        encounter.player = knight;
        encounter.guardianHealth = guardianHealth;
        encounter.tellMesh = guardian.transform.Find("Visual").GetComponent<MeshRenderer>();
        encounter.walls = 1 << cWall;
        encounter.guardianLevel = 24;
        encounter.chapelIndex = 7; encounter.style = 7; encounter.parriesToFree = 8;
        encounter.bossName = "the Thunder Lord"; encounter.generalName = "General Ruth"; encounter.townName = "Stormgate"; encounter.rewardId = "shield_ruth";
        encounter.tune = 0.75f;
        encounter.introLines = new[] {
            "King Karl stands in the middle of his cathedral's nave in his armour and his crown, and the storm crawls over him: the Thunder Lord is in him. Over the altar, General Ruth hangs in chains of lightning.",
            "Ruth said it in the crypt: do not strike him. A blade only wounds the man. Turn his blows: guard just as each one lands, and every blow turned drives the storm out of him.",
            "His sword comes two and three cuts at a time; his bolts go down his facing, or out in a ring (close in); and when he lifts both hands, the thunder rolls along the floor, and no guard turns it: get distance, or jump it." };
        encounter.trialTitle = "General Ruth's trial\nWhat are the two marks of a true church (according to the Reformation tradition)?";
        encounter.answers = new[] { "Apostolic succession and valid sacraments administered by ordained clergy", "Large membership and a visible impact on the surrounding community",
                                    "The right preaching of the Word and the right administration of the sacraments", "Spiritual gifts including tongues and prophecy being practiced regularly" };
        encounter.rightAnswer = 2;
        encounter.wrongLines = new[] { "No. I could count those, knight, the way I counted the stones. Where is the Word in it? Look again." };
        encounter.rightLines = new[] {
            "Yes. The Word rightly preached, and the sacraments rightly given: that is where the church is, wherever the people are gathered round them. Not the walls. Not the size of the crowd.",
            "I kept the king's door ten years and let the Word go silent in his hall. The church is the body of Christ, and members in particular (1 Corinthians 12:27). I am going to learn their names.",
            "Kneel, knight, and receive the blessing. (E / Y)" };
        encounter.gate = gate;
        chained.AddComponent<LuminarGeneralFall>();   // held on the wall; when the guardian falls, the binding breaks and he comes down (LuminarGeneralFall)
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed; encounter.showOnDefeat = new[] { kingFree };
        encounter.ring = ring.transform; encounter.lashLine = lash.transform; encounter.bolts = bolts.ToArray();
        encounter.arenaMin = new Vector3(-SNW + 0.6f, 0f, 0.6f); encounter.arenaMax = new Vector3(SNW - 0.6f, 0f, SND - 4.5f);
        knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Gate Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, -1.35f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the sanctum"; gatePoint.reach = 1.6f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var ruthUse = new GameObject("General Ruth Use"); ruthUse.transform.SetParent(freed.transform, false); ruthUse.transform.position = new Vector3(0, 0, SND - 4.5f);
        var ruthPoint = ruthUse.AddComponent<LuminarUsePoint>();
        ruthPoint.action = LuminarUsePoint.ActionKind.General; ruthPoint.label = "General Ruth"; ruthPoint.chapel = encounter; ruthPoint.reach = 2.2f;
        var exitUse = new GameObject("Out to Stormgate"); exitUse.transform.SetParent(cata, false); exitUse.transform.position = new Vector3(-SNW + 0.9f, 0, 21.5f);
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "Stormgate (the west door, to the Temple court)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "Chapel Arrival 7";
        exitPoint.blessingRequired = true; exitPoint.chapel = encounter; exitPoint.reach = 1.8f;
        CRoom("The West Door", -SNW - 2.5f, 20.3f, -SNW, 22.7f, 0f, 3.4f, skip: "E", onMap: false);
        CB("West Door (shut)", -SNW - 2.6f, 0f, 20.3f, -SNW - 2.4f, 3.4f, 22.7f, cWood);

        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:7";
        rewardHolder.transform.SetParent(cata, false);
        var keep = cata; cata = rewardHolder.transform;
        var reward = MakeChest("ruth-buckler", LuminarChest.Contents.RuthShield, new Vector3(-6.5f, 0f, SND - 3.2f), 90f, 280);
        reward.dungeon = "chapel7";
        cata = keep;

        interactor.points = new[] { gatePoint, ruthPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, StormNaveScene);
        Debug.Log("[Luminar] Stormgate's nave built: the Thunder Lord in King Karl, General Ruth, the way down to the crypt and out to the Temple court.");
    }

    // what a knight has on reaching the nave after Ashfield (only used when the scene is played on its own)
    static void ApplyStormgateArrival(LuminarKnight knight)
    {
        knight.level = 21;
        knight.GetComponent<LuminarHealth>().maxHP = 100 + 20 * 12 + 8 + 10 + 12 + 15;   // 385, with the breastplate, the helm, the cloak and the ring
        knight.attack = 12 + 20 * 3 + 12 + 4 + 3;                                         // 91, with Gideon's sword
        knight.defense = (int)(1.5f * 20) + 8 + 4 + 5 + 6 + 4;                            // 57
        knight.potions = 5;
        knight.potionHeal = 40;
    }
}
