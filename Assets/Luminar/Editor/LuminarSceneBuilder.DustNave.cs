using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 17: Dusthaven's nave, up the stair from the brothers' rest in the cisterns (chapter 5's last fight). The browser's
// chapel-4 sanctum (15 x 11 tiles: the altar at the head, twelve stacks of grain-sacks the town stored there in the dry
// years) as a desert church: ochre plaster over sandstone, cedar beams across the roof, pointed windows high up with the
// sun coming through their lattices, brass lamps on chains. The Ember Hollow keeps it (660 HP, level 13): burning claws,
// a breath of fire (behind the grain you're spared, and the grain burns), the strafing runs from high over the hall that
// leave the floor burning, the embers from the roof; after its last run it overheats and comes down, open. General Josiah
// hangs in gilt chains over the altar until it falls; then his question (the hypostatic union), the blessing (chapel:4),
// and his cloak.
public static partial class LuminarSceneBuilder
{
    const float DNW = 11.25f, DND = 16.5f, DNH = 12f;   // half-width, depth and height of the nave (the browser's 15 x 11 tiles)
    static Vector3 DnCell(int bx, int by) => new Vector3(-DNW + (bx + 0.5f) * 1.5f, 0f, DND - (by + 0.5f) * 1.5f);

    [MenuItem("Luminar/17. Build Dusthaven Sanctum (the Ember Hollow + General Josiah)", priority = 17)]
    public static void BuildDusthavenSanctum()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.17f, 0.12f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 16f; RenderSettings.fogEndDistance = 50f;
        RenderSettings.fogColor = new Color(0.12f, 0.08f, 0.05f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.1f, 0.07f, 0.04f); }

        cata = new GameObject("Dusthaven Sanctum").transform;
        cStone = kStone = Matte("Ochre Plaster", new Color(0.78f, 0.60f, 0.40f));
        cFloor = kFloor = Matte("Sandstone Flags", new Color(0.70f, 0.56f, 0.40f));
        cDark = kDark = Matte("Sandstone Dark", new Color(0.42f, 0.31f, 0.21f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cWood = Matte("Cedar Beam", new Color(0.42f, 0.26f, 0.15f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        Material sand = Matte("Drifted Sand", new Color(0.80f, 0.68f, 0.47f)), sack = Matte("Grain Sack", new Color(0.85f, 0.77f, 0.54f)), sackB = Matte("Grain Sack (dark)", new Color(0.76f, 0.67f, 0.45f));
        Material ash = Matte("Ash", new Color(0.16f, 0.14f, 0.13f)), brass = Mat("Lamp Brass", new Color(0.78f, 0.58f, 0.26f));
        Material sunLight = Glow("Window Sun", new Color(1f, 0.86f, 0.55f), 1.4f), fireA = Glow("Ember Fire", new Color(1f, 0.48f, 0.13f), 2.6f), fireB = Glow("Ember Fire Core", new Color(1f, 0.82f, 0.38f), 3f);
        Material obsidian = Matte("Obsidian Shell", new Color(0.10f, 0.08f, 0.09f)), molten = Glow("Molten Seam", new Color(1f, 0.42f, 0.10f), 2.4f), furnace = Glow("Furnace Heart", new Color(1f, 0.70f, 0.25f), 3.5f);
        Material lampFire = Glow("Brass Lamp Flame", new Color(1f, 0.78f, 0.42f), 2.2f), tile = Matte("Blue Tile", new Color(0.18f, 0.40f, 0.52f));

        // ----- the stair up from the cisterns, and the sanctum gate (bars of black iron, gone gold with heat) -----
        CRoom("The Nave Stair", -2f, -8f, 2f, 0f, 0f, 4.2f, gaps: new[] { new Gap('N', 0f, 3f, 3.6f) });
        var down = new GameObject("Down to the Cisterns"); down.transform.SetParent(cata, false); down.transform.position = new Vector3(0, 0, -7f);
        var downPoint = down.AddComponent<LuminarUsePoint>();
        downPoint.action = LuminarUsePoint.ActionKind.Enter; downPoint.label = "the stair down to the cisterns"; downPoint.scene = CisternsScene; downPoint.arriveAt = "Nave Stair Foot"; downPoint.reach = 1.8f;
        cPoints.Add(downPoint);
        ColdTorch(new Vector3(-1.85f, 2.4f, -4f), 90f, lampFire); ColdTorch(new Vector3(1.85f, 2.4f, -4f), -90f, lampFire);
        var gate = new GameObject("The Sanctum Gate");
        gate.transform.SetParent(cata, false);
        for (int k = 0; k < 9; k++) { var b = Solid("Gate Bar", gate.transform, new Vector3(-1.4f + k * 0.35f, 1.8f, 0f), new Vector3(0.1f, 3.6f, 0.1f), Quaternion.identity, k % 3 == 1 ? molten : cIron); Object.DestroyImmediate(b.GetComponent<Collider>()); }
        { var b = Solid("Gate Rail", gate.transform, new Vector3(0, 3.4f, 0f), new Vector3(3.1f, 0.14f, 0.14f), Quaternion.identity, cIron); Object.DestroyImmediate(b.GetComponent<Collider>()); }
        var gateBlock = Solid("Gate Blocker", gate.transform, new Vector3(0, 1.8f, 0f), new Vector3(3f, 3.6f, 0.3f), Quaternion.identity, cStone, cWall);
        gateBlock.GetComponent<Renderer>().enabled = false;

        // ----- the nave: 22.5 x 16.5 m, 12 high; the altar at the head, the west door out to the churchyard -----
        CRoom("Dusthaven's Nave", -DNW, 0f, DNW, DND, 0f, DNH, gaps: new[] { new Gap('S', 0f, 3f, 3.6f), new Gap('W', 14.2f, 2.4f, 3.4f) });
        // a dado of blue tile round the walls; engaged pillars; cedar beams across the roof
        foreach (int sd in new[] { -1, 1 })
        {
            var dado = Solid("Tile Dado", cata, new Vector3(sd * (DNW - 0.04f), 0.7f, DND / 2), new Vector3(0.06f, 1.4f, DND - 0.2f), Quaternion.identity, tile); Object.DestroyImmediate(dado.GetComponent<Collider>());
            foreach (float z in new[] { 1.2f, 5.7f, 10.2f, 15.9f })
            {
                CB("Engaged Pillar", sd * DNW - (sd > 0 ? 0.7f : -0.7f) - 0.35f, 0f, z - 0.4f, sd * DNW - (sd > 0 ? 0.7f : -0.7f) + 0.35f, DNH, z + 0.4f, cDark);
            }
        }
        for (float z = 1.5f; z < DND; z += 2.5f) { var bm = Solid("Cedar Beam", cata, new Vector3(0, DNH - 0.35f, z), new Vector3(DNW * 2f, 0.4f, 0.35f), Quaternion.identity, cWood); Object.DestroyImmediate(bm.GetComponent<Collider>()); }
        // the altar at the head, on its dais, a lamp burning on it (the browser's altar has a flame)
        CB("Altar Dais", -3.5f, 0f, 13.4f, 3.5f, 0.4f, DND, cDark);
        CB("Altar", -1.3f, 0.4f, 14.4f, 1.3f, 1.4f, 15.4f, cStone);
        CB("Altar Top", -1.45f, 1.4f, 14.3f, 1.45f, 1.55f, 15.5f, Matte("Altar Linen", new Color(0.88f, 0.84f, 0.76f)));
        CB("Altar Step", -2.5f, 0f, 12.9f, 2.5f, 0.2f, 13.4f, cDark);
        { var f = Flame(cata, Vector3.zero, 0.16f, 6f); f.transform.position = new Vector3(0, 1.75f, 14.9f); }
        // the high windows: pointed, latticed, the sun coming through them in slanting shafts
        foreach (int sd in new[] { -1, 1 })
            foreach (float z in new[] { 3.5f, 8f, 12.5f })
            {
                var w = Solid("Latticed Window", cata, new Vector3(sd * (DNW - 0.03f), 8.6f, z), new Vector3(0.05f, 2.6f, 1.4f), Quaternion.identity, sunLight); Object.DestroyImmediate(w.GetComponent<Collider>());
                for (int k = 0; k < 3; k++) { var l = Solid("Lattice", cata, new Vector3(sd * (DNW - 0.08f), 7.8f + k * 0.8f, z), new Vector3(0.05f, 0.06f, 1.4f), Quaternion.identity, cWood); Object.DestroyImmediate(l.GetComponent<Collider>()); }
                var shaft = Solid("Sun Shaft", cata, new Vector3(sd * (DNW - 3.2f), 5.2f, z), new Vector3(1.2f, 8f, 1.2f), Quaternion.Euler(0, 0, sd * 35f), SunHaloMat("Sunlight Halo", new Color(1f, 0.82f, 0.48f), 1.2f));
                Object.DestroyImmediate(shaft.GetComponent<Collider>()); shaft.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                var sl = new GameObject("Window Sun").AddComponent<Light>(); sl.transform.SetParent(cata, false); sl.transform.position = new Vector3(sd * (DNW - 4f), 3.5f, z);
                sl.type = LightType.Point; sl.range = 7f; sl.intensity = 0.9f; sl.color = new Color(1f, 0.85f, 0.6f); sl.shadows = LightShadows.None;
            }
        // brass lamps hanging on chains
        foreach (var (x, z) in new[] { (-5f, 4f), (5f, 4f), (-5f, 10f), (5f, 10f) })
        {
            var ch = Solid("Lamp Chain", cata, new Vector3(x, 9.5f, z), new Vector3(0.04f, 4.6f, 0.04f), Quaternion.identity, cIron); Object.DestroyImmediate(ch.GetComponent<Collider>());
            var lp = Solid("Brass Lamp", cata, new Vector3(x, 7f, z), new Vector3(0.5f, 0.35f, 0.5f), Quaternion.Euler(0, 45, 0), brass); Object.DestroyImmediate(lp.GetComponent<Collider>());
            var f = Flame(cata, Vector3.zero, 0.12f, 9f); f.transform.position = new Vector3(x, 7.3f, z);
        }
        // sand drifted in at the doors and the corners
        foreach (var (x, z, a) in new[] { (-1.2f, 0.6f, 10f), (1.6f, 0.9f, -20f), (-10.2f, 0.8f, 30f), (10.2f, 15.7f, -40f), (-10.2f, 14.6f, 60f) })
        { var sd = Solid("Drifted Sand", cata, new Vector3(x, 0.08f, z), new Vector3(1.8f, 0.16f, 1.1f), Quaternion.Euler(0, a, 2), sand); Object.DestroyImmediate(sd.GetComponent<Collider>()); }
        var naveGlow = new GameObject("Nave Glow").AddComponent<Light>();
        naveGlow.transform.SetParent(cata, false); naveGlow.transform.position = new Vector3(0, 9f, 8f);
        naveGlow.type = LightType.Point; naveGlow.range = 26f; naveGlow.intensity = 0.8f; naveGlow.color = new Color(1f, 0.86f, 0.66f);
        var altarLight = new GameObject("Altar Light").AddComponent<Light>();
        altarLight.transform.SetParent(cata, false); altarLight.transform.position = new Vector3(0, 7f, 13.4f);
        altarLight.type = LightType.Spot; altarLight.range = 14f; altarLight.spotAngle = 50f; altarLight.intensity = 3f; altarLight.color = new Color(1f, 0.92f, 0.75f);
        altarLight.transform.rotation = Quaternion.Euler(80f, 0, 0);

        // ----- the grain: twelve stacks of sacks where the browser has them, each ready to burn -----
        var grain = new List<Transform>();
        foreach (var (bx, by) in new[] { (3, 3), (5, 3), (9, 3), (11, 3), (2, 5), (4, 5), (10, 5), (12, 5), (3, 7), (5, 7), (9, 7), (11, 7) })
        {
            Vector3 at = DnCell(bx, by);
            var holder = new GameObject("Grain Stack").transform; holder.SetParent(cata, false); holder.position = at;
            var sacks = new GameObject("Sacks").transform; sacks.SetParent(holder, false); sacks.localPosition = Vector3.zero;
            var block = Solid("Sacks (cover)", sacks, at + Vector3.up * 0.55f, new Vector3(1.1f, 1.1f, 1.1f), Quaternion.Euler(0, bx * 17, 0), sack); block.isStatic = false; block.GetComponent<Renderer>().enabled = false;
            foreach (var (ox, oy, oz, m) in new[] { (-0.28f, 0.25f, -0.2f, sack), (0.28f, 0.25f, -0.15f, sackB), (0f, 0.25f, 0.3f, sack), (0f, 0.72f, 0f, sackB) })
            { var sk = Solid("Grain Sack", sacks, at + new Vector3(ox, oy, oz), new Vector3(0.55f, 0.48f, 0.42f), Quaternion.Euler(0, bx * 23 + oz * 90, (ox * 20)), m); Object.DestroyImmediate(sk.GetComponent<Collider>()); sk.isStatic = false; }
            var fire = new GameObject("Fire").transform; fire.SetParent(holder, false); fire.localPosition = Vector3.zero;
            foreach (var (ox, oz, h) in new[] { (0f, 0f, 1.5f), (0.3f, 0.2f, 1.0f), (-0.3f, -0.15f, 1.1f) })
            { var fl = Solid("Flame", fire, at + new Vector3(ox, h / 2, oz), new Vector3(0.35f, h, 0.35f), Quaternion.Euler(0, 45, 0), ox == 0f ? fireB : fireA); Object.DestroyImmediate(fl.GetComponent<Collider>()); fl.isStatic = false; }
            var fll = new GameObject("Fire Light").AddComponent<Light>(); fll.transform.SetParent(fire, false); fll.transform.position = at + Vector3.up * 1.2f;
            fll.type = LightType.Point; fll.range = 5f; fll.intensity = 2f; fll.color = new Color(1f, 0.6f, 0.25f); fll.shadows = LightShadows.None;
            fire.gameObject.SetActive(false);
            var ashT = new GameObject("Ash").transform; ashT.SetParent(holder, false); ashT.localPosition = Vector3.zero;
            { var ad = Solid("Ash Heap", ashT, at + Vector3.up * 0.04f, new Vector3(1.0f, 0.08f, 0.9f), Quaternion.Euler(0, bx * 31, 0), ash); Object.DestroyImmediate(ad.GetComponent<Collider>()); ad.isStatic = false; }
            ashT.gameObject.SetActive(false);
            grain.Add(holder);
        }

        // ----- General Josiah: in gilt chains over the altar, and (later) set down before it -----
        var chained = new GameObject("General Josiah (in chains)"); chained.transform.SetParent(cata, false);
        GameObject josHung = Npc("General Josiah", new Vector3(0, 4.4f, 15.1f), null, 1f, "soldier");
        josHung.transform.SetParent(chained.transform, true); josHung.transform.rotation = Quaternion.Euler(0, 180f, 0);
        foreach (var (dx, dy, ex) in new[] { (-0.35f, 1.5f, -2.6f), (0.35f, 1.5f, 2.6f), (-0.2f, 0.4f, -1.6f), (0.2f, 0.4f, 1.6f) })
        {
            Vector3 from = new Vector3(dx, 4.4f + dy, 15.1f), to = new Vector3(ex, DNH, 15.6f);
            var link = Solid("Gilt Chain", chained.transform, (from + to) / 2, new Vector3(0.1f, Vector3.Distance(from, to), 0.1f), Quaternion.FromToRotation(Vector3.up, to - from), cGold);
            Object.DestroyImmediate(link.GetComponent<Collider>());
        }
        var freed = new GameObject("General Josiah (freed)"); freed.transform.SetParent(cata, false);
        GameObject jos = Npc("General Josiah", new Vector3(0, 0.4f, 13.9f), null, 1f, "soldier");
        jos.transform.SetParent(freed.transform, true); jos.transform.rotation = Quaternion.Euler(0, 180f, 0);
        foreach (var (x, a) in new[] { (-1.4f, 20f), (1.2f, -35f) })
        { var bc = Solid("Broken Gilt Chain", freed.transform, new Vector3(x, 0.45f, 14.6f), new Vector3(1.1f, 0.08f, 0.08f), Quaternion.Euler(0, a, 0), cGold); Object.DestroyImmediate(bc.GetComponent<Collider>()); }

        // ----- the Ember Hollow: an obsidian shell, a furnace where the heart should be, molten seams, horns of flame, wings -----
        GameObject guardian = Actor("Guardian - Ember Hollow", new Vector3(0, 0, 9.5f), obsidian);
        var guardianHealth = guardian.AddComponent<LuminarHealth>();
        guardianHealth.maxHP = 660;
        guardian.transform.localScale = Vector3.one * 1.5f;
        guardian.transform.rotation = Quaternion.Euler(0, 180f, 0);
        Transform gv = guardian.transform;
        float H = LuminarScale.KnightHeight;
        Bit(gv, "Obsidian Shoulders", new Vector3(0, H * 0.8f, 0), new Vector3(0.95f, 0.42f, 0.55f), obsidian);
        Bit(gv, "Furnace Heart", new Vector3(0, H * 0.62f, 0.26f), new Vector3(0.34f, 0.34f, 0.06f), furnace);
        Bit(gv, "Head", new Vector3(0, H * 1.02f, 0.05f), new Vector3(0.36f, 0.36f, 0.4f), obsidian);
        Bit(gv, "Eyes of Fire", new Vector3(0, H * 1.04f, 0.26f), new Vector3(0.26f, 0.06f, 0.04f), furnace);
        foreach (int s in new[] { -1, 1 })
        {
            Bit(gv, "Horn of Flame", new Vector3(s * 0.16f, H * 1.18f, 0f), new Vector3(0.08f, 0.32f, 0.08f), molten);
            Bit(gv, "Molten Seam", new Vector3(s * 0.25f, H * 0.5f, 0.28f), new Vector3(0.05f, 0.6f, 0.03f), molten);
            Bit(gv, "Burning Claw", new Vector3(s * 0.6f, H * 0.3f, 0.15f), new Vector3(0.3f, 0.36f, 0.3f), obsidian);
            Bit(gv, "Arm", new Vector3(s * 0.58f, H * 0.56f, 0.05f), new Vector3(0.22f, 0.7f, 0.22f), obsidian);
            Bit(gv, "Leg", new Vector3(s * 0.22f, H * 0.14f, 0), new Vector3(0.28f, 0.42f, 0.28f), obsidian);
            var wing = new GameObject("Wing").transform; wing.SetParent(gv, false); wing.localPosition = new Vector3(s * 0.4f, H * 0.85f, -0.25f); wing.localRotation = Quaternion.Euler(0, s * -25f, s * -20f);
            Bit(wing, "Wing Bone", new Vector3(s * 0.75f, 0.2f, 0), new Vector3(1.5f, 0.1f, 0.1f), obsidian);
            Bit(wing, "Wing of Fire", new Vector3(s * 0.75f, -0.25f, 0), new Vector3(1.4f, 0.8f, 0.03f), molten);
        }
        var furnaceLight = new GameObject("Furnace Light").AddComponent<Light>();
        furnaceLight.transform.SetParent(gv, false); furnaceLight.transform.localPosition = new Vector3(0, H * 0.7f, 0.6f);
        furnaceLight.type = LightType.Point; furnaceLight.range = 7f; furnaceLight.intensity = 2f; furnaceLight.color = new Color(1f, 0.55f, 0.2f);
        // what it shows: the ring (the slam and the spin), the line (its breath and its burning runs), the fire left on the floor, where the embers will fall
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name = "Slam Ring";
        Object.DestroyImmediate(ring.GetComponent<Collider>()); ring.GetComponent<Renderer>().sharedMaterial = Glow("Ember Ring", new Color(1f, 0.35f, 0.2f), 1.2f);
        ring.transform.SetParent(cata, false);
        var lash = GameObject.CreatePrimitive(PrimitiveType.Cube); lash.name = "Burning Line";
        Object.DestroyImmediate(lash.GetComponent<Collider>()); lash.GetComponent<Renderer>().sharedMaterial = Glow("Ember Line", new Color(1f, 0.45f, 0.15f), 1.0f);
        lash.transform.SetParent(cata, false);
        var flames = new List<Transform>();
        for (int k = 0; k < 60; k++)
        {
            var f = new GameObject("Floor Fire " + (k + 1)).transform; f.SetParent(cata, false);
            var a = Solid("Fire", f, Vector3.up * 0.35f, new Vector3(0.4f, 0.7f, 0.4f), Quaternion.Euler(0, 45, 0), fireA); Object.DestroyImmediate(a.GetComponent<Collider>()); a.isStatic = false;
            var b = Solid("Fire Core", f, Vector3.up * 0.2f, new Vector3(0.22f, 0.4f, 0.22f), Quaternion.Euler(0, 20, 0), fireB); Object.DestroyImmediate(b.GetComponent<Collider>()); b.isStatic = false;
            if (k % 6 == 0) { var fl = new GameObject("Fire Light").AddComponent<Light>(); fl.transform.SetParent(f, false); fl.transform.localPosition = Vector3.up * 0.6f; fl.type = LightType.Point; fl.range = 3.5f; fl.intensity = 1.2f; fl.color = new Color(1f, 0.55f, 0.2f); fl.shadows = LightShadows.None; }
            f.gameObject.SetActive(false); flames.Add(f);
        }
        var embers = new List<Transform>();
        for (int k = 0; k < 5; k++)
        {
            var e = GameObject.CreatePrimitive(PrimitiveType.Cylinder); e.name = "Where Embers Fall " + (k + 1);
            Object.DestroyImmediate(e.GetComponent<Collider>()); e.GetComponent<Renderer>().sharedMaterial = Glow("Ember Mark", new Color(1f, 0.6f, 0.2f), 1.4f);
            e.transform.SetParent(cata, false); e.SetActive(false); embers.Add(e.transform);
        }

        // ----- the knight and the encounter -----
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, -5.5f));
        knight.enemy = null;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        knight.interactions = interactor;
        knight.showDebugHud = false;
        ApplyDusthavenArrival(knight);

        var encounter = new GameObject("Chapel Encounter").AddComponent<LuminarChapelEncounter>();
        encounter.player = knight;
        encounter.guardianHealth = guardianHealth;
        encounter.tellMesh = guardian.transform.Find("Visual").GetComponent<MeshRenderer>();
        encounter.walls = 1 << cWall;
        encounter.guardianLevel = 13;
        encounter.chapelIndex = 4; encounter.style = 4;
        encounter.bossName = "Ember Hollow"; encounter.generalName = "General Josiah"; encounter.townName = "Dusthaven"; encounter.rewardId = "cloak_josiah";
        encounter.tune = 0.75f;
        encounter.introLines = new[] {
            "The Ember Hollow holds Dusthaven's chapel: a husk of black glass with a furnace where its heart should be. Over the altar, General Josiah hangs in gilt chains.",
            "Its claws and its slam you know. Its breath you can't block: get behind it, or put a stack of grain between you (the grain takes the fire, and burns).",
            "And when it takes wing, it is out of reach. Watch the floor: it draws a burning line through you and swoops down it. Get out of the line. After its last run its furnace is spent and it comes down, open." };
        encounter.trialTitle = "General Josiah's trial\nThe Hypostatic Union (defined at Chalcedon, 451 AD) teaches that Jesus Christ is:";
        encounter.answers = new[] { "Fully divine but only appeared to be human (Docetism)", "A great human elevated to divine status at His baptism (Adoptionism)",
                                    "Truly and fully God AND truly and fully human in one person, without confusion or separation", "Half divine and half human, a blended mixture of the two natures" };
        encounter.rightAnswer = 2;
        encounter.wrongLines = new[] { "No. Every one of those makes Him smaller than He is, knight, the way I did. Look again." };
        encounter.rightLines = new[] {
            "Yes. One Person, two whole natures: truly God, so He can save; truly man, so He can stand in our place. Not mixed, not split. “The Word was made flesh, and dwelt among us.” (John 1:14)",
            "I preached half of Him, the half my people could carry home, and when the fire came, half a Christ could not save them. The whole of Him can. I will preach the whole of Him now.",
            "Kneel, knight, and receive the blessing. (E / Y)" };
        encounter.gate = gate;
        chained.AddComponent<LuminarGeneralFall>();   // held on the wall; when the guardian falls, the binding breaks and he comes down (LuminarGeneralFall)
        encounter.chainedGeneral = chained; encounter.freedGeneral = freed;
        encounter.ring = ring.transform; encounter.lashLine = lash.transform;
        encounter.flames = flames.ToArray(); encounter.embers = embers.ToArray(); encounter.grain = grain.ToArray();
        encounter.arenaMin = new Vector3(-DNW + 0.6f, 0f, 0.6f); encounter.arenaMax = new Vector3(DNW - 0.6f, 0f, 13f);
        knight.chapel = encounter;
        interactor.chapel = encounter;

        var gateUse = new GameObject("Gate Use"); gateUse.transform.SetParent(cata, false); gateUse.transform.position = new Vector3(0, 0, -1.35f);
        var gatePoint = gateUse.AddComponent<LuminarUsePoint>();
        gatePoint.action = LuminarUsePoint.ActionKind.GuardianDoor; gatePoint.label = "the sanctum"; gatePoint.reach = 1.6f;
        gatePoint.barrier = gate; gatePoint.chapel = encounter;
        var josUse = new GameObject("General Josiah Use"); josUse.transform.SetParent(freed.transform, false); josUse.transform.position = new Vector3(0, 0, 12.4f);
        var josPoint = josUse.AddComponent<LuminarUsePoint>();
        josPoint.action = LuminarUsePoint.ActionKind.General; josPoint.label = "General Josiah"; josPoint.chapel = encounter; josPoint.reach = 2.2f;
        var exitUse = new GameObject("Out to Dusthaven"); exitUse.transform.SetParent(cata, false); exitUse.transform.position = new Vector3(-DNW + 0.9f, 0, 14.2f);
        var exitPoint = exitUse.AddComponent<LuminarUsePoint>();
        exitPoint.action = LuminarUsePoint.ActionKind.Enter; exitPoint.label = "Dusthaven (the west door, to the churchyard)"; exitPoint.scene = "LuminarWorld"; exitPoint.arriveAt = "Chapel Arrival 4";
        exitPoint.blessingRequired = true; exitPoint.chapel = encounter; exitPoint.reach = 1.8f;
        CRoom("The West Door", -DNW - 2.5f, 13f, -DNW, 15.4f, 0f, 3.4f, skip: "E", onMap: false);
        CB("West Door (shut)", -DNW - 2.6f, 0f, 13f, -DNW - 2.4f, 3.4f, 15.4f, Matte("Turquoise Door", new Color(0.20f, 0.52f, 0.55f)));

        var rewardHolder = new GameObject("Reward (shown when the chapel is free)").AddComponent<LuminarFlagShow>();
        rewardHolder.flag = "chapel:4";
        rewardHolder.transform.SetParent(cata, false);
        var keep = cata; cata = rewardHolder.transform;
        var reward = MakeChest("josiah-cloak", LuminarChest.Contents.JosiahCloak, DnCell(2, 2) + new Vector3(0, 0, 0.3f), 90f, 220);
        reward.dungeon = "chapel4";
        cata = keep;

        interactor.points = new[] { gatePoint, josPoint, exitPoint }.Concat(cPoints).ToArray();
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        BuildHud(knight, interactor, encounter);
        Save(scene, "DusthavenSanctum");
        Debug.Log("[Luminar] Dusthaven's nave built: the Ember Hollow and the grain, General Josiah, the way down to the cisterns and out to the churchyard.");
    }

    // what a knight has on reaching the nave after Thornwood (only used when the scene is played on its own)
    static void ApplyDusthavenArrival(LuminarKnight knight)
    {
        knight.level = 12;
        knight.GetComponent<LuminarHealth>().maxHP = 100 + 11 * 12 + 8 + 10;   // 250, with the breastplate and the helm
        knight.attack = 12 + 11 * 3 + 6 + 4;                                    // 55
        knight.defense = (int)(1.5f * 11) + 8 + 4 + 5;                          // 33
        knight.potions = 5;
        knight.potionHeal = 40;
    }
}
