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
    [MenuItem("Luminar/15. Build Thornwood Sanctum (the Root Fiend + General Deborah)", priority = 15)]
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

        // ----- the stair up from the crypts, and the gate (a lattice of root) -----
        CRoom("The Nave Stair", -2f, -8f, 2f, 0f, 0f, 4.2f, gaps: new[] { new Gap('N', 0f, 3f, 3.6f) });
        var down = new GameObject("Down to the Crypts"); down.transform.SetParent(cata, false); down.transform.position = new Vector3(0, 0, -7f);
        var downPoint = down.AddComponent<LuminarUsePoint>();
        downPoint.action = LuminarUsePoint.ActionKind.Enter; downPoint.label = "the stair down to the root-crypts"; downPoint.scene = RootCryptsScene; downPoint.arriveAt = "Nave Stair Foot"; downPoint.reach = 1.8f;
        cPoints.Add(downPoint);
        ColdTorch(new Vector3(-1.85f, 2.4f, -4f), 90f, lampFire); ColdTorch(new Vector3(1.85f, 2.4f, -4f), -90f, lampFire);
        var gate = new GameObject("The Sanctum Gate (roots)");
        gate.transform.SetParent(cata, false);
        for (int k = 0; k < 9; k++)
        { var r = Solid("Gate Root", gate.transform, new Vector3(-1.4f + k * 0.35f, 1.8f, 0f), new Vector3(0.16f, 3.8f, 0.16f), Quaternion.Euler(0, 0, (k % 3 - 1) * 9f), k % 4 == 0 ? rot : root); Object.DestroyImmediate(r.GetComponent<Collider>()); }
        for (int k = 0; k < 4; k++) { var r = Solid("Gate Root Across", gate.transform, new Vector3(0, 0.5f + k * 0.9f, 0f), new Vector3(3.2f, 0.16f, 0.16f), Quaternion.Euler(0, 0, (k % 2 == 0 ? 6f : -7f)), root); Object.DestroyImmediate(r.GetComponent<Collider>()); }
        var gateBlock = Solid("Gate Blocker", gate.transform, new Vector3(0, 1.8f, 0f), new Vector3(3f, 3.6f, 0.3f), Quaternion.identity, cStone, cWall);
        gateBlock.GetComponent<Renderer>().enabled = false;

        // ----- the nave: 21 x 15 m, 11 high, inside the oak; the altar at the head, the west door out onto the oak's deck -----
        CRoom("Thornwood's Nave", -10.5f, 0f, 10.5f, 15f, 0f, 11f, gaps: new[] { new Gap('S', 0f, 3f, 3.6f), new Gap('W', 13f, 2.4f, 3.4f) });
        // the trunks that hold it up: four pairs, still growing, roots spreading from their feet
        foreach (float x in new[] { -6f, -2.5f, 2.5f, 6f })
            foreach (float z in new[] { 4f, 9.5f })
            {
                Column(cata, "Living Trunk", new Vector3(x, 0, z), 1.2f, 11f, bark);
                for (int k = 0; k < 4; k++)
                { var r = Solid("Trunk Root", cata, new Vector3(x, 0.12f, z) + Quaternion.Euler(0, k * 90f + x * 10f, 0) * Vector3.forward * 1.0f, new Vector3(0.28f, 0.24f, 1.4f), Quaternion.Euler(0, k * 90f + x * 10f, 0), root); Object.DestroyImmediate(r.GetComponent<Collider>()); }
                var cap = Solid("Branching Crown", cata, new Vector3(x, 10.4f, z), new Vector3(2.4f, 0.8f, 2.4f), Quaternion.Euler(0, x * 7f, 0), bark); Object.DestroyImmediate(cap.GetComponent<Collider>());
            }
        CB("Altar Dais", -3.5f, 0f, 12.3f, 3.5f, 0.4f, 15f, cDark);
        CB("Altar", -1.3f, 0.4f, 13.7f, 1.3f, 1.45f, 14.6f, cStone);
        CB("Altar Top", -1.45f, 1.45f, 13.6f, 1.45f, 1.6f, 14.7f, cDark);
        CB("Altar Step", -2.5f, 0f, 11.8f, 2.5f, 0.2f, 12.3f, cDark);
        var lamp = Solid("Unlit Lamp on the Altar", cata, new Vector3(0.8f, 1.78f, 14.1f), new Vector3(0.22f, 0.32f, 0.22f), Quaternion.identity, cIron); Object.DestroyImmediate(lamp.GetComponent<Collider>());
        // roots through the floorboards and up the walls; the rot purple where they split
        var rng = new System.Random(4);
        for (int k = 0; k < 26; k++)
        {
            float x = -10f + (float)rng.NextDouble() * 20f, z = 0.6f + (float)rng.NextDouble() * 11f;
            if (Mathf.Abs(x) < 2f && z < 2f) continue;
            var r = Solid("Floor Root", cata, new Vector3(x, 0.08f, z), new Vector3(0.22f, 0.18f, 1.2f + (float)rng.NextDouble() * 2.4f), Quaternion.Euler(0, (float)rng.NextDouble() * 180f, 0), k % 6 == 0 ? rot : root);
            Object.DestroyImmediate(r.GetComponent<Collider>());
        }
        foreach (int sd in new[] { -1, 1 })
            for (int k = 0; k < 7; k++)
            {
                float z = 1.2f + k * 2f;
                var r = Solid("Wall Root", cata, new Vector3(sd * 10.38f, 3f + (k % 3) * 1.6f, z), new Vector3(0.18f, 5f + (k % 2) * 2f, 0.18f), Quaternion.Euler((k % 2 == 0 ? 15f : -12f), 0, sd * 8f), root);
                Object.DestroyImmediate(r.GetComponent<Collider>());
            }
        // the brambles where the browser has them (its 15 x 11 sanctum), against the walls
        var bramblesAt = new[] { (4, 2), (12, 2), (2, 8), (12, 8), (1, 5), (13, 5) };
        foreach (var (bx, by) in bramblesAt)
        {
            Vector3 at = new Vector3(-10.5f + (bx + 0.5f) * 1.4f, 0, 15f - (by + 0.5f) * 1.36f);
            for (int k = 0; k < 5; k++)
            {
                var b = Solid("Bramble", cata, at + new Vector3(Mathf.Sin(k * 2.1f) * 0.4f, 0.35f + k * 0.12f, Mathf.Cos(k * 1.7f) * 0.4f), new Vector3(0.7f, 0.55f, 0.7f), Quaternion.Euler(0, k * 40, 0), bramble);
                if (k > 0) Object.DestroyImmediate(b.GetComponent<Collider>());
            }
            for (int k = 0; k < 6; k++) { var th = Solid("Thorn", cata, at + new Vector3(Mathf.Sin(k) * 0.45f, 0.5f + k * 0.1f, Mathf.Cos(k * 1.3f) * 0.45f), new Vector3(0.04f, 0.22f, 0.04f), Quaternion.Euler(k * 30, k * 50, 60), thorn); Object.DestroyImmediate(th.GetComponent<Collider>()); }
        }
        // high windows full of leaves, the light coming through them green; lamps on the trunks
        foreach (int sd in new[] { -1, 1 })
            foreach (float z in new[] { 3f, 7.5f, 12f })
            {
                if (sd < 0 && z > 11f) continue;   // the west door is under here
                var w = Solid("Leaf Window", cata, new Vector3(sd * 10.42f, 7.6f, z), new Vector3(0.05f, 2.4f, 1.6f), Quaternion.identity, greenLight); Object.DestroyImmediate(w.GetComponent<Collider>());
                for (int k = 0; k < 3; k++) { var l = Solid("Leaves", cata, new Vector3(sd * 10.35f, 6.6f + k * 0.9f, z + (k - 1) * 0.6f), new Vector3(0.12f, 0.7f, 0.9f), Quaternion.Euler(k * 20f, 0, 0), leaf); Object.DestroyImmediate(l.GetComponent<Collider>()); }
                var gl = new GameObject("Green Light").AddComponent<Light>(); gl.transform.SetParent(cata, false); gl.transform.position = new Vector3(sd * 8.8f, 7.2f, z);
                gl.type = LightType.Point; gl.range = 9f; gl.intensity = 0.9f; gl.color = new Color(0.65f, 0.9f, 0.5f); gl.shadows = LightShadows.None;
            }
        foreach (var (x, z) in new[] { (-6f, 3.3f), (6f, 3.3f), (-6f, 10.2f), (6f, 10.2f) }) ColdTorch(new Vector3(x, 2.6f, z), 180f, lampFire);
        var naveGlow = new GameObject("Nave Glow").AddComponent<Light>();
        naveGlow.transform.SetParent(cata, false); naveGlow.transform.position = new Vector3(0, 8f, 7f);
        naveGlow.type = LightType.Point; naveGlow.range = 22f; naveGlow.intensity = 0.7f; naveGlow.color = new Color(0.85f, 0.9f, 0.7f);
        var altarLight = new GameObject("Altar Light").AddComponent<Light>();
        altarLight.transform.SetParent(cata, false); altarLight.transform.position = new Vector3(0, 6f, 12.5f);
        altarLight.type = LightType.Spot; altarLight.range = 14f; altarLight.spotAngle = 50f; altarLight.intensity = 3f; altarLight.color = new Color(1f, 0.95f, 0.8f);
        altarLight.transform.rotation = Quaternion.Euler(80f, 0, 0);

        // ----- General Deborah: bound in its roots over the altar, and (later) set down before it -----
        var chained = new GameObject("General Deborah (in the roots)"); chained.transform.SetParent(cata, false);
        GameObject debHung = Npc("General Deborah", new Vector3(0, 4.2f, 14.1f), null, 1f, "soldier");
        debHung.transform.SetParent(chained.transform, true); debHung.transform.rotation = Quaternion.Euler(0, 180f, 0);
        foreach (var (dx, dy, ex) in new[] { (-0.35f, 1.5f, -2.6f), (0.35f, 1.5f, 2.6f), (-0.2f, 0.4f, -1.6f), (0.2f, 0.4f, 1.6f), (0f, 0.9f, 0f) })
        {
            Vector3 from = new Vector3(dx, 4.2f + dy, 14.1f), to = new Vector3(ex, 11f, 14.4f);
            var link = Solid("Binding Root", chained.transform, (from + to) / 2, new Vector3(0.14f, Vector3.Distance(from, to), 0.14f), Quaternion.FromToRotation(Vector3.up, to - from), root);
            Object.DestroyImmediate(link.GetComponent<Collider>());
        }
        var freed = new GameObject("General Deborah (freed)"); freed.transform.SetParent(cata, false);
        GameObject deb = Npc("General Deborah", new Vector3(0, 0.4f, 12.9f), null, 1f, "soldier");
        deb.transform.SetParent(freed.transform, true); deb.transform.rotation = Quaternion.Euler(0, 180f, 0);
        foreach (var (x, a) in new[] { (-1.4f, 20f), (1.2f, -35f), (0.3f, 70f) })
        { var bc = Solid("Withered Root", freed.transform, new Vector3(x, 0.45f, 13.6f), new Vector3(1.1f, 0.12f, 0.12f), Quaternion.Euler(0, a, 0), root); Object.DestroyImmediate(bc.GetComponent<Collider>()); }

        // ----- the Root Fiend: a hulk of root and bark, fists like stumps, the rot glowing in the splits -----
        GameObject guardian = Actor("Guardian - Root Fiend", new Vector3(0, 0, 7f), bark);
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
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, -5.5f));
        var shoots = new List<LuminarClaw>();
        for (int k = 0; k < 6; k++)
        {
            var sh = MakeClaw(new Vector3(-8f + k * 3f, 0f, 1f), 60, 8, "A Shoot of the Root");
            sh.transform.SetParent(cata, true); sh.rooted = true;
            var vis = sh.transform.Find("Visual"); if (vis != null) vis.GetComponent<Renderer>().enabled = false;
            for (int c = 0; c < 4; c++)
                Bit(sh.transform, "Shoot", new Vector3((c - 1.5f) * 0.14f, 0.45f + (c % 2) * 0.1f, (c % 2) * 0.1f), new Vector3(0.12f, 0.9f - c * 0.08f, 0.12f), c % 2 == 0 ? leaf : root);
            Bit(sh.transform, "Shoot Bulb", new Vector3(0, 0.12f, 0), new Vector3(0.6f, 0.24f, 0.6f), rot);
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
        encounter.bossName = "Root Fiend"; encounter.generalName = "General Deborah"; encounter.townName = "Thornwood"; encounter.rewardId = "helm_deborah";
        encounter.tune = 0.75f;
        encounter.introLines = new[] {
            "The Root Fiend holds Thornwood's chapel. Over the altar, General Deborah hangs in its roots.",
            "Read the tell, not the blow. Roll from its pound (it can't be blocked), step off the lines of root, and break sideways from the charge. When it sinks into the floor your blade bites only earth: when the floor heaves under you, roll clear.",
            "And it puts up shoots behind you, from under the floor. Every one alive knits it back together. Cut them down." };
        encounter.trialTitle = "General Deborah's trial\nWhat is 'original sin' in Christian theology?";
        encounter.answers = new[] { "The specific sins of Adam and Eve in the Garden only", "The tendency humans have to sin that is learned from bad examples", "The inherited guilt and corrupted nature all humans possess because of Adam's first sin", "The first sin a person commits when they reach the age of accountability" };
        encounter.rightAnswer = 2;
        encounter.wrongLines = new[] { "No. Look further in, knight. It is not learned on the road, and it did not stay in the Garden." };
        encounter.rightLines = new[] {
            "Yes. In Adam all fell: his guilt counted to us, and a nature bent from the start. “By one man sin entered into the world, and death by sin; and so death passed upon all men, for that all have sinned.” (Romans 5:12)",
            "I watched the wall for the rot, and it was under my own floor. It was in me. Only He could search me, and know me, and not throw me away.",
            "Kneel, knight, and receive the blessing. (E / Y)" };
        encounter.gate = gate;
        chained.AddComponent<LuminarGeneralFall>();   // held on the wall; when the guardian falls, the binding breaks and he comes down (LuminarGeneralFall)
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed;
        encounter.ring = ring.transform; encounter.lashLine = lash.transform;
        encounter.spikes = spikes.ToArray(); encounter.mound = mound.transform;
        encounter.shoots = shoots.ToArray();
        var spots = new List<Vector3>();
        foreach (float x in new[] { -8.5f, -4.2f, 0f, 4.2f, 8.5f }) foreach (float z in new[] { 1.5f, 6.8f, 11f }) spots.Add(new Vector3(x, 0f, z));
        encounter.shootSpots = spots.ToArray();
        knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Gate Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, -1.35f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the sanctum"; gatePoint.reach = 1.6f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var debUse = new GameObject("General Deborah Use"); debUse.transform.SetParent(freed.transform, false); debUse.transform.position = new Vector3(0, 0, 11.4f);
        var debPoint = debUse.AddComponent<LuminarUsePoint>();
        debPoint.action = LuminarUsePoint.ActionKind.General; debPoint.label = "General Deborah"; debPoint.chapel = encounter; debPoint.reach = 2.2f;
        var exitUse = new GameObject("Out to Thornwood"); exitUse.transform.SetParent(cata, false); exitUse.transform.position = new Vector3(-9.6f, 0, 13f);
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "Thornwood (the chapel door, out onto the Chapel Oak)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "Chapel Arrival 3";
        exitPoint.blessingRequired = true; exitPoint.chapel = encounter; exitPoint.reach = 1.8f;
        CRoom("The West Door", -13f, 11.8f, -10.5f, 14.2f, 0f, 3.4f, skip: "E", onMap: false);
        CB("West Door (shut)", -13.1f, 0f, 11.8f, -12.9f, 3.4f, 14.2f, Matte("Oak Nave Door", new Color(0.33f, 0.22f, 0.13f)));

        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:3";
        rewardHolder.transform.SetParent(cata, false);
        var keep = cata; cata = rewardHolder.transform;
        var reward = MakeChest("deborah-helm", LuminarChest.Contents.DeborahHelm, new Vector3(-6.2f, 0f, 13.4f), 90f, 200);
        reward.dungeon = "chapel3";
        cata = keep;

        interactor.points = new[] { gatePoint, debPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, "ThornwoodSanctum");
        Debug.Log("[Luminar] Thornwood's nave built: the Root Fiend and its shoots, General Deborah, the way down to the crypts and out onto the Chapel Oak.");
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
