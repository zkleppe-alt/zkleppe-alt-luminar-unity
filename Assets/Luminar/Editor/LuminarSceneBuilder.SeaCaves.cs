using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 12: the sea-caves under the Gull Head, Saltmere's catacombs (chapter 3, General Caleb). You row in under the Gull
// Head and go down the sea-stair from the grotto landing.
//
// Zak, Dec 2026: "a deep sea cave turned into fishermen's catacombs", one great flooded gallery and smaller rooms that also
// answer the Tide Bell (the browser's Sea-caves of the Net-menders, V158).
//
//   the Sea-stair (y 4 -> 0) -> the Drowned Cave (the sea's own cave: tide pools, weed; the barred mouth of the old
//     smugglers' tunnel in its east wall) -> the Net-menders' Hall (where the cave becomes catacombs: tombs with anchors,
//     nets on frames; Dorcas's tomb, Old Peter's errand; four demons: clear them and the alcove bars lift: a small key)
//       west: the Nets-loft (timber lofts under the roof; jump the boys' gap) and the Chasm (vault it with the crook to the
//             nook: a small key, the first name)
//       south-east: the Dark Cave (no lamp since the shadow came: carry a torch in; the map)
//       east (the great door): the Brothers' Stair up to their rest, and the stair to the nave
//       north (small key): the Great Gallery, flooded. High water at first: the roped crates float into a bridge between
//             the ledges. With the Tide Bell: ring at a bell-post and the water goes out: the floor (two names, Brother
//             Andrew's seal), the floor door to the Grotto of Names, the rope up to the high ledge (Jonah, Rhoda's errand).
//         west: the Sluice Crypt (its own tide: low at first, its floor door to the stranger's plaque, a name; with the
//               bell, high water floats its crates up to the niche: the compass) and the Ledger-vault (five names open it:
//               the great key)
//         east (small key): the Drowned Warden; then the lever for the smugglers' tunnel (a short way back to the boat),
//               and the stair down to Caleb's Tomb: the vision, his question, the Tide Bell.
//       the Grotto of Names (dry only at low water): the brothers' reading stone; behind the mortared stone (the hammer),
//               the last name.
// Doors, chests, gates, the tide and the names keep their state in the save (cata2:* flags).
public static partial class LuminarSceneBuilder
{
    static Material sRock, sRockFloor, sRockDark, sCrypt, sCryptFloor, sCryptDark, sWeed, sNet, sSeaGlow, sWater;

    static void UseSea() { cStone = sRock; cFloor = sRockFloor; cDark = sRockDark; }
    static void UseNetCrypt() { cStone = sCrypt; cFloor = sCryptFloor; cDark = sCryptDark; }

    // a carved anchor on a tomb's lid (the net-menders mark their dead with it)
    static void AnchorMark(Vector3 lidTop, float yaw)
    {
        Quaternion r = Quaternion.Euler(0, yaw, 0);
        foreach (var (p, s) in new[] { (new Vector3(0, 0, 0.1f), new Vector3(0.08f, 0.03f, 0.9f)), (new Vector3(0, 0, 0.45f), new Vector3(0.4f, 0.03f, 0.08f)),
                                        (new Vector3(0, 0, -0.35f), new Vector3(0.55f, 0.03f, 0.08f)), (new Vector3(0.27f, 0, -0.27f), new Vector3(0.08f, 0.03f, 0.2f)), (new Vector3(-0.27f, 0, -0.27f), new Vector3(0.08f, 0.03f, 0.2f)) })
        {
            var g = Solid("Carved Anchor", cata, lidTop + r * p, s, r, cIron); Object.DestroyImmediate(g.GetComponent<Collider>());
        }
    }

    // a net hung to dry on two posts
    static void NetFrame(Vector3 at, float yaw, float w = 3f)
    {
        Quaternion r = Quaternion.Euler(0, yaw, 0);
        foreach (int s in new[] { -1, 1 }) Solid("Net Post", cata, at + r * new Vector3(s * w / 2, 1.1f, 0), new Vector3(0.12f, 2.2f, 0.12f), r, cWood);
        var bar = Solid("Net Bar", cata, at + r * new Vector3(0, 2.15f, 0), new Vector3(w + 0.2f, 0.08f, 0.08f), r, cWood); Object.DestroyImmediate(bar.GetComponent<Collider>());
        var net = Solid("Drying Net", cata, at + r * new Vector3(0, 1.4f, 0), new Vector3(w - 0.1f, 1.45f, 0.03f), r, sNet); Object.DestroyImmediate(net.GetComponent<Collider>());
        for (int k = 0; k < 4; k++) { var f = Solid("Net Float", cata, at + r * new Vector3(-w / 2 + 0.5f + k * (w - 1f) / 3f, 0.75f, 0.04f), new Vector3(0.14f, 0.14f, 0.14f), r, cGold); Object.DestroyImmediate(f.GetComponent<Collider>()); }
    }

    // a ladder up a face: the rails and rungs to see, a thin climbable board behind them
    static void SeaLadder(Vector3 foot, float yaw, float h)
    {
        Quaternion r = Quaternion.Euler(0, yaw, 0);   // yaw: the way you face climbing it (into the face)
        foreach (int s in new[] { -1, 1 }) { var rail = Solid("Ladder Rail", cata, foot + r * new Vector3(s * 0.28f, h / 2, 0), new Vector3(0.07f, h, 0.07f), r, cWood); Object.DestroyImmediate(rail.GetComponent<Collider>()); }
        for (float y = 0.3f; y < h; y += 0.35f) { var rung = Solid("Ladder Rung", cata, foot + r * new Vector3(0, y, 0), new Vector3(0.56f, 0.05f, 0.05f), r, cWood); Object.DestroyImmediate(rung.GetComponent<Collider>()); }
        var board = Solid("Ladder (climb)", cata, foot + r * new Vector3(0, h / 2, 0.06f), new Vector3(0.7f, h, 0.06f), r, cWood);
        Object.DestroyImmediate(board.GetComponent<MeshRenderer>()); board.isStatic = false;
        board.AddComponent<LuminarClimbable>().ladder = true;
    }

    // a knotted rope down a wall (climb it like a ladder)
    static void SeaRope(Vector3 foot, float yaw, float h)
    {
        Quaternion r = Quaternion.Euler(0, yaw, 0);
        var rope = Solid("Rope", cata, foot + Vector3.up * h / 2, new Vector3(0.07f, h, 0.07f), r, Matte("Rope", new Color(0.62f, 0.50f, 0.32f))); Object.DestroyImmediate(rope.GetComponent<Collider>());
        for (float y = 0.6f; y < h; y += 0.6f) { var k = Solid("Rope Knot", cata, foot + Vector3.up * y, new Vector3(0.14f, 0.1f, 0.14f), r, Matte("Rope", new Color(0.62f, 0.50f, 0.32f))); Object.DestroyImmediate(k.GetComponent<Collider>()); }
        var board = Solid("Rope (climb)", cata, foot + r * new Vector3(0, h / 2, 0.12f), new Vector3(0.7f, h, 0.06f), r, cWood);
        Object.DestroyImmediate(board.GetComponent<MeshRenderer>()); board.isStatic = false;
        board.AddComponent<LuminarClimbable>().ladder = true;
    }

    // a crate the brothers roped to the others: it rides the tide
    static Transform TideCrate(Vector3 floorAt, float yaw, float w = 2.6f)
    {
        var root = new GameObject("Roped Crate").transform; root.SetParent(cata, false);
        root.SetPositionAndRotation(floorAt + Vector3.up * 0.25f, Quaternion.Euler(0, yaw, 0));
        var c = Solid("Crate", root, root.position, new Vector3(w, 0.5f, w), root.rotation, cWood); c.isStatic = false;
        foreach (float z in new[] { -0.3f, 0.3f })
        {
            var band = Solid("Crate Rope", root, root.position + root.rotation * new Vector3(0, 0, z * w), new Vector3(w + 0.04f, 0.52f, 0.06f), root.rotation, Matte("Rope", new Color(0.62f, 0.50f, 0.32f)));
            band.isStatic = false; Object.DestroyImmediate(band.GetComponent<Collider>());
        }
        return root;
    }

    // a bell-post on a ledge over the water: ring the Tide Bell here and the tide turns
    static void BellPost(Vector3 at, LuminarTide tide)
    {
        Solid("Bell-post", cata, at + Vector3.up * 1.3f, new Vector3(0.22f, 2.6f, 0.22f), Quaternion.identity, cWood);
        var arm = Solid("Bell Bracket", cata, at + new Vector3(0, 2.5f, 0.35f), new Vector3(0.06f, 0.06f, 0.7f), Quaternion.identity, cIron); Object.DestroyImmediate(arm.GetComponent<Collider>());
        var hook = Solid("Bell Hook (empty)", cata, at + new Vector3(0, 2.35f, 0.65f), new Vector3(0.04f, 0.25f, 0.04f), Quaternion.identity, cIron); Object.DestroyImmediate(hook.GetComponent<Collider>());
        var go = new GameObject("Bell-post"); go.transform.SetParent(cata, false); go.transform.position = at;
        var p = go.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Talk; p.label = "the bell-post"; p.speaker = "A bell-post"; p.tide = tide; p.reach = 2f;
        cPoints.Add(p);
    }

    // a name the ledgers lost: read it, and it's counted (five open the ledger-vault)
    static GameObject NameStone(string key, Vector3 at, float yaw, Vector3 size, string title, params string[] lines)
    {
        var stone = Solid("Name Stone (" + key + ")", cata, at + Vector3.up * size.y / 2, size, Quaternion.Euler(0, yaw, 0), sCrypt, cWall);
        var go = new GameObject("Read: " + key); go.transform.SetParent(stone.transform, true);
        go.transform.position = at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, size.z / 2 + 0.7f);
        var p = go.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Talk; p.verb = "Read"; p.label = title; p.speaker = title; p.reach = 1.8f;
        p.lines = lines; p.setFlag = Cata + ":name:" + key;
        cPoints.Add(p);
        return stone;
    }

    // water over a floor: the surface you see, and what the knight swims in (a tide moves both)
    static (Transform surface, LuminarWaterBody body) TideWater(string name, float x0, float z0, float x1, float z1, float level)
    {
        var s = Solid(name + " (surface)", cata, new Vector3((x0 + x1) / 2, level, (z0 + z1) / 2), new Vector3(x1 - x0, 0.04f, z1 - z0), Quaternion.identity, sWater);
        Object.DestroyImmediate(s.GetComponent<Collider>()); s.isStatic = false;
        var w = new GameObject(name + " (water)"); w.transform.SetParent(cata, false); w.transform.position = new Vector3((x0 + x1) / 2, level, (z0 + z1) / 2);
        var body = w.AddComponent<LuminarWaterBody>(); body.kind = LuminarWaterBody.Kind.Box; body.level = level; body.size = new Vector3(x1 - x0, 0f, z1 - z0);
        return (s.transform, body);
    }

    static void SeaGlow(Vector3 at, float range, float intensity = 1f)
    {
        var l = new GameObject("Sea Glimmer").AddComponent<Light>(); l.transform.SetParent(cata, false); l.transform.position = at;
        l.type = LightType.Point; l.range = range; l.intensity = intensity; l.color = new Color(0.45f, 0.85f, 0.85f); l.shadows = LightShadows.None;
    }

    static void Dripstone(Vector3 ceiling, float len)
    {
        var d = Solid("Dripstone", cata, ceiling + Vector3.down * len / 2, new Vector3(0.25f, len, 0.25f), Quaternion.Euler(0, len * 77f, 0), sRockDark); Object.DestroyImmediate(d.GetComponent<Collider>());
    }

    static void TidePool(Vector3 at, float w, float d)
    {
        var p = Solid("Tide Pool", cata, at + Vector3.up * 0.02f, new Vector3(w, 0.03f, d), Quaternion.Euler(0, w * 31f, 0), sWater); Object.DestroyImmediate(p.GetComponent<Collider>());
        for (int k = 0; k < 4; k++) { var wd = Solid("Weed", cata, at + new Vector3((k - 1.5f) * w * 0.3f, 0.05f, (k % 2 - 0.5f) * d * 0.6f), new Vector3(0.4f, 0.06f, 0.3f), Quaternion.Euler(0, k * 50, 0), sWeed); Object.DestroyImmediate(wd.GetComponent<Collider>()); }
    }

    [MenuItem("Luminar/12. Build Saltmere Sea-caves (under the Gull Head)", priority = 12)]
    public static void BuildSeaCaves()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Cata = "cata2";
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.07f, 0.09f, 0.10f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.028f;
        RenderSettings.fogColor = new Color(0.03f, 0.06f, 0.07f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.02f, 0.04f, 0.05f); }

        cata = new GameObject("The Sea-caves").transform;
        sRock = Matte("Sea-cave Rock", new Color(0.30f, 0.34f, 0.33f));
        sRockFloor = Matte("Sea-cave Floor", new Color(0.23f, 0.26f, 0.25f));
        sRockDark = Matte("Sea-cave Roof", new Color(0.12f, 0.14f, 0.14f));
        sCrypt = Matte("Net-menders' Stone", new Color(0.60f, 0.58f, 0.52f));
        sCryptFloor = Matte("Net-menders' Floor", new Color(0.46f, 0.45f, 0.41f));
        sCryptDark = Matte("Net-menders' Dark", new Color(0.24f, 0.24f, 0.23f));
        sWeed = Matte("Sea Weed", new Color(0.20f, 0.32f, 0.20f));
        sNet = Matte("Old Net", new Color(0.42f, 0.38f, 0.29f));
        sWater = Glow("Sea-cave Water", new Color(0.10f, 0.32f, 0.36f), 0.5f);
        kStone = sCrypt; kFloor = sCryptFloor; kDark = sCryptDark;   // the pillars (SmithPillar) in salt-worn stone
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cMoss = Matte("Cata Moss", new Color(0.25f, 0.33f, 0.20f));
        cWood = Matte("Sea-cave Timber", new Color(0.38f, 0.28f, 0.18f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        var hallDemons = new List<LuminarClaw>();
        var other = new List<LuminarClaw>();
        Material clay = Matte("Yard Clay", new Color(0.70f, 0.42f, 0.28f));

        // ================= THE SEA'S OWN CAVE =================
        UseSea();
        // ----- the sea-stair: down from the grotto landing (y 4) to the cave floor -----
        CRoom("The Sea-stair", -2f, -14f, 2f, 0f, 0f, 7f, skip: "N");
        CB("Sea-stair Head", -2f, 0f, -14f, 2f, 4f, -11f, cFloor);
        StairsZ("Sea-stair Steps", -2f, 2f, -11f, -1f, 4f, 0f, 0f);
        var up = new GameObject("Up the Sea-stair"); up.transform.SetParent(cata, false); up.transform.position = new Vector3(0f, 4f, -13.4f);
        var upPoint = up.AddComponent<LuminarUsePoint>();
        upPoint.action = LuminarUsePoint.ActionKind.Enter; upPoint.label = "the grotto landing (up the sea-stair)"; upPoint.scene = "LuminarWorld"; upPoint.arriveAt = "Grotto Landing"; upPoint.reach = 2f;
        cPoints.Add(upPoint);
        var foot = new GameObject("Sea-stair Foot"); foot.transform.SetParent(cata, false); foot.transform.position = new Vector3(0, 4.05f, -12.2f);
        Tablet(new Vector3(1.6f, 4f, -12f), -90f, "a tablet over the sea-stair",
            "Here lie the fisherfolk of Saltmere, who mended the nets and kept the faith.",
            "“Follow me, and I will make you fishers of men.” (Matthew 4:19)",
            "(The chapel above is bound. The way to it is down, through the sea-caves under the Gull Head.)");
        Sconce(new Vector3(-1.7f, 6.4f, -12.5f), 90f);

        // ----- the Drowned Cave: the sea cut it; tide pools and weed; the smugglers' barred tunnel in the east wall -----
        CRoom("The Drowned Cave", -9f, 0f, 9f, 18f, 0f, 7f, gaps: new[] { new Gap('S', 0f, 4f, 6f), new Gap('N', 0f, 3f, 3.6f), new Gap('E', 3f, 3f, 3.2f) });
        foreach (var (x, z, s) in new[] { (-7f, 2f, 2.4f), (7.4f, 15.5f, 2.0f), (-7.6f, 14f, 2.8f), (6.5f, 8f, 1.6f) }) Boulder(cata, new Vector3(x, 0f, z), s, (int)(x * 7 + z), sRock, true);
        foreach (var (x, z, w, d) in new[] { (-4f, 6f, 3.5f, 2.2f), (3.5f, 11.5f, 2.6f, 1.8f), (-2.5f, 14.5f, 2f, 1.4f) }) TidePool(new Vector3(x, 0f, z), w, d);
        for (int k = 0; k < 14; k++) Dripstone(new Vector3(-8f + (k * 37 % 16), 7f, 1f + (k * 53 % 16)), 0.4f + (k % 4) * 0.35f);
        SeaGlow(new Vector3(-4f, 1.2f, 6f), 9f, 0.9f); SeaGlow(new Vector3(3.5f, 1.2f, 11.5f), 8f, 0.8f);
        Sconce(new Vector3(-1.9f, 2.4f, 17.6f), 180f); Sconce(new Vector3(1.9f, 2.4f, 17.6f), 180f);
        Fiend(new Vector3(-3f, 0f, 10f), 45, 6, "Claw (drowned cave)", other);
        // the bar over the smugglers' tunnel: the lever in the Warden's hall lifts it
        var barRoot = new GameObject("The Smugglers' Bar").transform; barRoot.SetParent(cata, false); barRoot.position = new Vector3(9.25f, 0f, 3f);
        for (float bz = -1.3f; bz <= 1.31f; bz += 0.26f) { var bar = Solid("Bar", barRoot, new Vector3(9.25f, 1.6f, 3f + bz), new Vector3(0.08f, 3.2f, 0.08f), Quaternion.identity, cIron); bar.isStatic = false; }
        var barBlock = Solid("Bar (blocks)", barRoot, new Vector3(9.25f, 1.6f, 3f), new Vector3(0.14f, 3.2f, 3f), Quaternion.identity, cStone, cWall); barBlock.isStatic = false; barBlock.GetComponent<Renderer>().enabled = false;
        var lever = new GameObject("Lever (flag)").AddComponent<LuminarFlagSwitch>(); lever.transform.SetParent(cata, false); lever.flag = Cata + ":lever";
        var barLock = new GameObject("The Smugglers' Bar (lock)").AddComponent<LuminarLock>(); barLock.transform.SetParent(cata, false);
        barLock.slide = barRoot; barLock.slideBy = new Vector3(0, 3.3f, 0); barLock.switches = new MonoBehaviour[] { lever }; barLock.message = "";
        Tablet(new Vector3(8.6f, 0f, 6.2f), -90f, "scratched beside the barred tunnel",
            "The smugglers' old way, under the quay and up into the sea-stair. The brothers barred it; the lever in the Warden's hall still lifts the bar.");

        // ================= THE NET-MENDERS' CATACOMBS =================
        UseNetCrypt();
        CRoom("To the Hall", -1.5f, 18.5f, 1.5f, 21.5f, 0f, 3.6f, skip: "NS");
        CRoom("The Net-menders' Hall", -12f, 22f, 12f, 42f, 0f, 6f, gaps: new[] { new Gap('S', 0f, 3f, 3.6f), new Gap('S', 11f, 2f, 3f), new Gap('W', 34f, 3f, 3.5f), new Gap('E', 32f, 3f, 4f), new Gap('N', 0f, 3f, 3.6f), new Gap('N', -8f, 3.2f, 3f) });
        // the tombs of the net-menders: two rows, an anchor on every lid
        foreach (float x in new[] { -8f, -4f, 4f, 8f })
            foreach (float z in new[] { 26.5f, 31.5f, 37.5f })
            {
                if (x == -8f && z == 37.5f) continue;   // Dorcas lies here (below)
                Sarcophagus(new Vector3(x, 0f, z), 0f);
                AnchorMark(new Vector3(x, 0.93f, z), 0f);
            }
        foreach (float z in new[] { 22.4f, 28.4f, 36.2f }) Loculi("Net-menders' Loculi", new Vector3(-11.99f, 0f, z), Vector3.forward, Vector3.right, 2, 0f, 2);   // clear of the west door (32.5..35.5)
        foreach (float z in new[] { 26.4f, 37.6f, 41f }) Loculi("Net-menders' Loculi", new Vector3(11.99f, 0f, z), Vector3.back, Vector3.left, 2, 0f, 2);       // and of the great door (30.5..33.5)
        NetFrame(new Vector3(0f, 0f, 27f), 0f, 3.2f); NetFrame(new Vector3(0f, 0f, 35f), 0f, 3.2f);
        Tablet(new Vector3(-6f, 0f, 41.3f), 180f, "painted on a net-mender's board",
            "Mend the net while the boat is in. A hole you leave is a fish you lose, and a fish you lose is a supper someone goes without.");
        foreach (var (x, z, yaw) in new[] { (-11.7f, 26f, 90f), (-11.7f, 39f, 90f), (11.7f, 26f, -90f), (11.7f, 39f, -90f) }) Sconce(new Vector3(x, 2.4f, z), yaw);
        // Dorcas's tomb: Old Peter's errand
        Sarcophagus(new Vector3(-8f, 0f, 37.5f), 0f);
        AnchorMark(new Vector3(-8f, 0.93f, 37.5f), 0f);
        var needle = new GameObject("Dorcas's Needle and Net").transform; needle.SetParent(cata, false);
        { var n1 = Solid("Net-needle", needle, new Vector3(-7.75f, 0.95f, 37.9f), new Vector3(0.05f, 0.03f, 0.3f), Quaternion.Euler(0, 20, 0), cWood); Object.DestroyImmediate(n1.GetComponent<Collider>());
          var n2 = Solid("Hand-rack with a net", needle, new Vector3(-8.2f, 0.97f, 36.9f), new Vector3(0.4f, 0.05f, 0.5f), Quaternion.Euler(0, -10, 0), sNet); Object.DestroyImmediate(n2.GetComponent<Collider>()); }
        var dorcas = new GameObject("Errand: Dorcas"); dorcas.transform.SetParent(cata, false); dorcas.transform.position = new Vector3(-6.6f, 0f, 37.5f);
        var dp = dorcas.AddComponent<LuminarUsePoint>(); dp.action = LuminarUsePoint.ActionKind.Errand; dp.errand = "q2a"; dp.verb = "Read"; dp.label = "the name on the tomb with the needle on it"; dp.reach = 1.8f;
        cPoints.Add(dp);
        var dspot = dorcas.AddComponent<LuminarErrandSpot>(); dspot.errand = "q2a"; dspot.hideWhenFound = new[] { needle.gameObject };
        // four demons among the tombs: clear them and the alcove bars lift (a small key)
        Fiend(new Vector3(-6f, 0f, 29f), 48, 6, "Claw (hall)", hallDemons);
        Fiend(new Vector3(6f, 0f, 29f), 48, 6, "Claw (hall)", hallDemons);
        Fiend(new Vector3(-6f, 0f, 35f), 48, 6, "Claw (hall)", hallDemons);
        Fiend(new Vector3(6f, 0f, 35f), 52, 6, "Claw (hall)", hallDemons);
        var hallClear = new GameObject("Hall Demons (clear)").AddComponent<LuminarRoomClear>(); hallClear.transform.SetParent(cata, false);
        hallClear.dungeon = Cata; hallClear.id = "hall"; hallClear.claws = hallDemons.ToArray();
        hallClear.message = "The hall falls quiet. The bars over the alcove in the north wall grind up.";
        CRoom("The Alcove", -10f, 42.5f, -6f, 45f, 0f, 3f, skip: "S");
        var alcoveBars = new GameObject("Alcove Bars").transform; alcoveBars.SetParent(cata, false); alcoveBars.position = new Vector3(-8f, 0f, 42.25f);
        for (float bx = -1.5f; bx <= 1.51f; bx += 0.25f) { var b = Solid("Bar", alcoveBars, new Vector3(-8f + bx, 1.5f, 42.25f), new Vector3(0.07f, 3f, 0.07f), Quaternion.identity, cIron); b.isStatic = false; }
        var alcoveBlock = Solid("Bars (block)", alcoveBars, new Vector3(-8f, 1.5f, 42.25f), new Vector3(3.2f, 3f, 0.12f), Quaternion.identity, cStone, cWall); alcoveBlock.isStatic = false; alcoveBlock.GetComponent<Renderer>().enabled = false;
        var alcoveLock = new GameObject("Alcove Bars (lock)").AddComponent<LuminarLock>(); alcoveLock.transform.SetParent(cata, false);
        alcoveLock.slide = alcoveBars; alcoveLock.slideBy = new Vector3(0, 3.1f, 0); alcoveLock.switches = new MonoBehaviour[] { hallClear }; alcoveLock.message = "";
        MakeChest("k1", LuminarChest.Contents.SmallKey, new Vector3(-8f, 0f, 44.1f), 180f);
        MakeCarryable(cata, new Vector3(10.8f, 0f, 40.6f), "pot", false, clay, cPoints, gold: 10);
        MakeCarryable(cata, new Vector3(-10.8f, 0f, 23.4f), "pot", false, clay, cPoints, potion: true);
        // the torches for the Dark Cave, by its door, and a lit brazier to light them at
        MakeBrazier(cata, new Vector3(9.2f, 0f, 23.6f), true, 0f, "a brazier by the dark way", cPoints);
        MakeTorch(cata, new Vector3(7.4f, 0f, 23.2f), false, cPoints);
        MakeTorch(cata, new Vector3(6.6f, 0f, 23.6f), false, cPoints);

        // ----- the Nets-loft: timber lofts under the roof; the boys' gap -----
        UseSea();
        CRoom("To the Nets-loft", -13.5f, 32.5f, -12.5f, 35.5f, 0f, 3.5f, skip: "EW");
        CRoom("The Nets-loft", -32f, 26f, -14f, 44f, 0f, 9f, gaps: new[] { new Gap('E', 34f, 3f, 3.5f), new Gap('W', 35f, 4f, 6f) });
        CB("Loft A", -20f, 2.2f, 37f, -14f, 2.4f, 44f, cWood);
        CB("Loft B", -30f, 2.2f, 37f, -22.2f, 2.4f, 44f, cWood);
        foreach (float x in new[] { -19.6f, -14.4f, -29.6f, -22.6f }) foreach (float z in new[] { 37.4f, 43.6f }) { var post = Solid("Loft Post", cata, new Vector3(x, 1.1f, z), new Vector3(0.24f, 2.2f, 0.24f), Quaternion.identity, cWood); }
        StairsZ("Loft Stair", -19.4f, -17.4f, 30f, 37f, 0f, 2.4f, 0f);   // set back from the door, so you come in on open floor
        foreach (float x in new[] { -18f, -26f }) for (int k = 0; k < 3; k++) { var net = Solid("Hung Net", cata, new Vector3(x + k * 1.2f, 5.2f, 40f), new Vector3(1f, 3.2f, 0.03f), Quaternion.Euler(0, 15 * k, 0), sNet); Object.DestroyImmediate(net.GetComponent<Collider>()); }
        Tablet(new Vector3(-29.6f, 2.4f, 41f), 90f, "carved into a beam in the nets-loft",
            "The boys jumped the gap to sleep up here in the herring season, out of the reach of the cook. (the brothers)");
        MakeChest("loft", LuminarChest.Contents.Potion, new Vector3(-27.5f, 2.4f, 43.2f), 180f);
        foreach (float x in new[] { -30f, -20f }) Sconce(new Vector3(x, 2.4f, 26.3f), 0f);
        SeaGlow(new Vector3(-23f, 6f, 35f), 16f, 0.7f);
        // ----- the Chasm, and the nook across it (vault it with the crook) -----
        CRoom("The Chasm", -46f, 30f, -32.5f, 40f, -4f, 12f, skip: "E");
        CB("Pit Face", -32.5f, -4f, 29.5f, -32f, 0f, 40.5f, cStone);
        CB("The Nook (ledge)", -46f, -4.4f, 30f, -39f, 0f, 40f, cFloor);
        SeaLadder(new Vector3(-32.65f, -4f, 36.5f), 90f, 4.2f);   // in the doorway, beside the run-up line
        CrookMark(new Vector3(-31.4f, 0f, 35f), 270f);
        Column(cata, "Ring Post", new Vector3(-40.2f, 0f, 38.8f), 0.18f, 2.3f, cWood);   // off to the side: the run-up back across is clear
        { var ring = Solid("Iron Ring", cata, new Vector3(-40.2f, 2.1f, 38.8f), new Vector3(0.05f, 0.34f, 0.34f), Quaternion.identity, cIron); Object.DestroyImmediate(ring.GetComponent<Collider>()); }
        Tablet(new Vector3(-45.5f, 0f, 38.5f), 90f, "scratched by the nook, across the chasm",
            "They cut the chasm to keep the thieves out of the lofts. The old men crossed it on a crook and a ring.");
        MakeChest("k2", LuminarChest.Contents.SmallKey, new Vector3(-44.4f, 0f, 36f), 90f);
        NameStone("ezra", new Vector3(-45.4f, 0f, 32f), 90f, new Vector3(0.9f, 1.4f, 0.3f), "a name scratched into the rock of the nook",
            "Ezra, son of Hanan, a net-mender's boy. Twelve years old.",
            "Caleb's ledger had him down as: “one hand, light duty: written off.”",
            "“Fear not: for I have redeemed thee, I have called thee by thy name; thou art mine.” (Isaiah 43:1)");
        Bones(new Vector3(-36f, -4f, 33f));

        // ----- the Dark Cave: no lamp since the shadow came in on the tide; the map -----
        CRoom("To the Dark Cave", 10f, 20.5f, 12f, 21.5f, 0f, 3f, skip: "NS");
        CRoom("The Dark Cave", 10f, 6f, 28f, 20f, 0f, 5f, gaps: new[] { new Gap('N', 11f, 2f, 3f) });
        foreach (var (x, z, s) in new[] { (20f, 12f, 2.2f), (25f, 9f, 1.8f), (14f, 9f, 2.4f), (24f, 17f, 1.6f) }) Boulder(cata, new Vector3(x, 0f, z), s, (int)(x * 5 + z), sRockDark, true);
        for (int k = 0; k < 12; k++) Dripstone(new Vector3(11f + (k * 29 % 16), 5f, 7f + (k * 41 % 12)), 0.4f + (k % 3) * 0.4f);
        Tablet(new Vector3(27.4f, 0f, 14f), -90f, "low on the wall of the dark cave",
            "No lamp has burned here since the shadow came in on the tide. The brothers hid what they could where no thief would carry a light.");
        MakeChest("map", LuminarChest.Contents.Map, new Vector3(26.4f, 0f, 18.6f), 180f);
        MakeChest("dark-gold", LuminarChest.Contents.Gold, new Vector3(26.6f, 0f, 7.4f), 0f, 90);
        Fiend(new Vector3(21f, 0f, 15f), 48, 6, "Claw (dark cave)", other);

        // ----- the great door: the Brothers' Stair up to their rest, and the stair to the nave -----
        UseNetCrypt();
        MakeKeyDoor("great", true, new Vector3(12.25f, 0f, 32f), false, 3f, 4f, new Vector3(-1.4f, 0, 0));
        CRoom("The Brothers' Stair", 12.5f, 30.5f, 22f, 33.5f, 0f, 10f, skip: "W", floor: false, gaps: new[] { new Gap('E', 32f, 3f, 3.5f, 6f) });
        StairsX("Brothers' Steps", 30.5f, 33.5f, 13f, 21f, 0f, 6f, -0.4f);
        CB("Brothers' Stair Head", 21f, -0.4f, 30.5f, 22f, 6f, 33.5f, cFloor);
        CB("Brothers' Stair Foot", 12.5f, -0.4f, 30.5f, 13f, 0f, 33.5f, cFloor);
        CB("Brothers' Stair Wall W (over the hall roof)", 12f, 6f, 30f, 12.5f, 10.4f, 34f, cStone);
        CRoom("The Brothers' Rest", 22.5f, 26f, 32f, 38f, 6f, 4f, gaps: new[] { new Gap('W', 32f, 3f, 3.5f) });
        CB("Rest Threshold", 22f, 5.6f, 30.5f, 22.5f, 6f, 33.5f, cFloor);
        MakeBrazier(cata, new Vector3(30.8f, 6f, 27.2f), true, 0f, "the brothers' fire", cPoints);
        var restGo = new GameObject("Rest Here"); restGo.transform.SetParent(cata, false); restGo.transform.position = new Vector3(29.2f, 6f, 28.6f);
        var rest = restGo.AddComponent<LuminarUsePoint>(); rest.action = LuminarUsePoint.ActionKind.Rest; rest.label = "the brothers' fire"; rest.reach = 2f;
        rest.lines = new[] { "You sit by the brothers' fire a while. Through the rock you can hear the sea, going in and out.", "Above you, something cold drifts across the nave floor and back again." };
        cPoints.Add(rest);
        Book(new Vector3(23f, 6f, 35f), 90f, "a brother's notes: of the guardian of this place",
            "The Tide Specter: it comes and goes like the water. When it draws back, it is gathering itself; when it comes in, it comes all at once.",
            "Do not stand where the floor is wet when it rises. Strike when it has spent itself, not before.");
        Tablet(new Vector3(31.4f, 6f, 36f), -90f, "over the stair to the nave",
            "The brothers' resting-room is here, and above it the nave, where the shadow hangs the General in chains, his ledger at his feet.");
        var nave = new GameObject("Up to the Nave"); nave.transform.SetParent(cata, false); nave.transform.position = new Vector3(27.2f, 6f, 37.4f);
        var navePoint = nave.AddComponent<LuminarUsePoint>(); navePoint.action = LuminarUsePoint.ActionKind.Enter; navePoint.label = "the stair to the nave"; navePoint.reach = 2f;
        navePoint.scene = "SaltmereSanctum";   // menu 13 builds it
        navePoint.lines = new[] { "The stair goes up into the cold. Somewhere above, water drips on stone, slow, like a clock." };
        cPoints.Add(navePoint);
        var naveFoot = new GameObject("Nave Stair Foot"); naveFoot.transform.SetParent(cata, false); naveFoot.transform.SetPositionAndRotation(new Vector3(27.2f, 6.05f, 35.6f), Quaternion.Euler(0, 180f, 0));
        CB("Nave Stair (going up)", 26.2f, 6f, 37.6f, 28.2f, 7.5f, 38f, cFloor, false);

        // ================= THE GREAT GALLERY (flooded) =================
        UseSea();
        CRoom("To the Gallery", -1.5f, 42.5f, 1.5f, 45.5f, 0f, 3.6f, skip: "NS");
        MakeKeyDoor("gallery", false, new Vector3(0f, 0f, 44f), true, 3f, 3.6f, new Vector3(0, 0, -1.4f));
        CRoom("The Great Gallery", -20f, 46f, 20f, 86f, -3f, 12f, gaps: new[] {
            new Gap('S', 0f, 3f, 3.6f, 3f), new Gap('W', 62f, 3f, 3.2f, 3f), new Gap('W', 82.5f, 3f, 3.2f, 3f), new Gap('E', 80.5f, 3f, 3.4f, 3f), new Gap('N', 0f, 3f, 2.8f) });
        CB("Gallery Landing", -20f, -3.4f, 46f, 20f, 0f, 50f, cFloor);
        CB("West Ledge", -20f, -3.4f, 50f, -14f, 0f, 86f, cFloor);
        CB("East Ledge", 14f, -3.4f, 50f, 20f, 0f, 86f, cFloor);
        SeaLadder(new Vector3(6f, -3f, 50.06f), 180f, 3.2f);
        foreach (float z in new[] { 57f, 77f }) { SeaLadder(new Vector3(-13.94f, -3f, z), -90f, 3.2f); SeaLadder(new Vector3(13.94f, -3f, z), 90f, 3.2f); }
        // the roped crates, a bridge between the ledges at high water
        var crates = new List<Transform>();
        for (int k = 0; k < 9; k++) crates.Add(TideCrate(new Vector3(-12.4f + k * 3.1f, -3f, 66f), (k % 3 - 1) * 3f));
        var (gSurface, gBody) = TideWater("The Gallery Water", -20f, 46f, 20f, 100f, -0.3f);
        var gTide = new GameObject("The Gallery Tide").AddComponent<LuminarTide>(); gTide.transform.SetParent(cata, false);
        gTide.dungeon = Cata; gTide.id = "gallery"; gTide.startLow = false; gTide.low = -3.4f; gTide.high = -0.3f; gTide.water = gSurface; gTide.body = gBody; gTide.crates = crates.ToArray();
        BellPost(new Vector3(-17f, 0f, 56f), gTide);
        BellPost(new Vector3(17f, 0f, 74f), gTide);
        Tablet(new Vector3(-19.4f, 0f, 53f), 90f, "scratched on the ledge wall",
            "The tide comes in under the town twice a day, and the crates the brothers roped together ride up on it: a bridge, at high water, between the ledges.",
            "At low water you can walk the floor of the galleries. They say the General hung a bell here once, to call the tide. The bracket is empty now.");
        // the floor, at low water: mooring posts, nets, two of the names, Brother Andrew's seal in the silt
        var lowOnly = new GameObject("On the Floor (low water)").transform; lowOnly.SetParent(cata, false);
        lowOnly.gameObject.AddComponent<LuminarFlagShow>().flag = Cata + ":low:gallery";
        foreach (var (x, z) in new[] { (-9f, 54f), (-3f, 60f), (9f, 56f), (-10f, 76f), (3f, 78f), (11f, 70f) }) Solid("Mooring Post", cata, new Vector3(x, -1.6f, z), new Vector3(0.4f, 2.8f, 0.4f), Quaternion.identity, cWood, cWall);
        for (int k = 0; k < 10; k++) { var wd = Solid("Weed", cata, new Vector3(-12f + k * 2.7f, -2.97f, 52f + (k * 37 % 32)), new Vector3(1.4f, 0.05f, 0.9f), Quaternion.Euler(0, k * 40, 0), sWeed); Object.DestroyImmediate(wd.GetComponent<Collider>()); }
        var abigail = NameStone("abigail", new Vector3(-6f, -3f, 58f), 0f, new Vector3(0.5f, 2.4f, 0.5f), "a name cut into a mooring-post on the drowned floor",
            "Abigail, who gutted fish on the quay and sang while she did it. Everyone knew her voice.",
            "The ledger: “one, female, wharf. Replaceable.”",
            "“But even the very hairs of your head are all numbered.” (Luke 12:7)");
        var twoNames = NameStone("tamsin-pell", new Vector3(8f, -3f, 73f), 200f, new Vector3(1.2f, 0.9f, 0.6f), "two names cut together on one stone",
            "Tamsin and Pell, sister and brother, lost in the autumn gale with their father's boat.",
            "The ledger: “two. Acceptable losses for the season.”",
            "“Are not two sparrows sold for a farthing? and one of them shall not fall on the ground without your Father.” (Matthew 10:29)");
        foreach (var s in new[] { abigail, twoNames }) foreach (var u in s.GetComponentsInChildren<LuminarUsePoint>()) u.transform.SetParent(lowOnly, true);
        var seal = new GameObject("The Founder's Seal (in the silt)"); seal.transform.SetParent(lowOnly, false); seal.transform.position = new Vector3(4f, -3f, 61f);
        { var sv = Solid("Bronze Seal", seal.transform, new Vector3(4f, -2.93f, 61f), new Vector3(0.25f, 0.14f, 0.25f), Quaternion.Euler(20, 30, 0), cGold); Object.DestroyImmediate(sv.GetComponent<Collider>()); }
        var sp = seal.AddComponent<LuminarUsePoint>(); sp.action = LuminarUsePoint.ActionKind.Errand; sp.errand = "q2c"; sp.verb = "Dig out"; sp.label = "something in the silt"; sp.reach = 1.6f;
        cPoints.Add(sp);
        var sealSpot = seal.AddComponent<LuminarErrandSpot>(); sealSpot.errand = "q2c";
        // the rope-ledge: the harbour-watch's lookout, high on the north wall; Jonah, stuck up there
        CB("The Rope-ledge", 3.5f, 4.6f, 82.6f, 13f, 5.2f, 86f, cFloor);
        SeaRope(new Vector3(8.5f, -3f, 82.4f), 0f, 8.3f);
        Tablet(new Vector3(12.4f, 5.2f, 84.5f), -90f, "high on the rope-ledge",
            "From here the harbour-watch could see the tide turn under the whole town. Climb up when you can; it is worth the rope.");
        MakeChest("rope-ledge", LuminarChest.Contents.Gold, new Vector3(5f, 5.2f, 85.2f), 180f, 150);
        GameObject jonah = Npc("Jonah", new Vector3(10.4f, 5.2f, 84.8f), null, 0.72f, "child");
        jonah.transform.SetParent(cata, true); jonah.transform.rotation = Quaternion.Euler(0, 180f, 0);
        jonah.GetComponent<LuminarRig>().pose = LuminarRig.Pose.SitGround;
        var jp = new GameObject("Errand: Jonah"); jp.transform.SetParent(jonah.transform, false);
        var jpp = jp.AddComponent<LuminarUsePoint>(); jpp.action = LuminarUsePoint.ActionKind.Errand; jpp.errand = "q2b"; jpp.verb = "Talk to"; jpp.label = "a boy up on the ledge"; jpp.reach = 2.2f;
        jpp.lines = new[] {
            "(A boy in a wet jersey, hugging his knees, with a crab in his cap.)",
            "“The water came in so fast. I climbed. I'm a good climber. Rhoda'll kill me.”",
            "“Is it out now? Really out? Then I'm going home the way I came, and I'm not stopping for anything. Not even crabs.”",
            "He goes down the rope like a squirrel, and off across the floor toward the sea-stair." };
        cPoints.Add(jpp);
        var jonahSpot = new GameObject("Jonah (errand)").AddComponent<LuminarErrandSpot>(); jonahSpot.transform.SetParent(cata, false); jonahSpot.errand = "q2b"; jonahSpot.hideWhenFound = new[] { jonah };
        foreach (var (x, z, yaw) in new[] { (-19.7f, 60f, 90f), (-19.7f, 78f, 90f), (19.7f, 60f, -90f), (19.7f, 76f, -90f) }) Sconce(new Vector3(x, 2.6f, z), yaw);
        SeaGlow(new Vector3(0f, 1f, 60f), 22f, 0.9f); SeaGlow(new Vector3(0f, 1f, 78f), 22f, 0.9f);
        for (int k = 0; k < 16; k++) Dripstone(new Vector3(-17f + (k * 31 % 34), 9f, 48f + (k * 47 % 36)), 0.6f + (k % 4) * 0.5f);
        Fiend(new Vector3(16.5f, 0f, 62f), 50, 6, "Claw (east ledge)", other);
        Fiend(new Vector3(16.5f, 0f, 70f), 50, 6, "Claw (east ledge)", other);

        // ----- the Grotto of Names: north of the gallery's floor, dry only at low water; the last name behind mortared stone -----
        CRoom("The Grotto of Names", -10f, 86.5f, 10f, 100f, -3f, 5f, skip: "S", gaps: new[] { new Gap('N', 0f, 3f, 2.8f) });
        Tablet(new Vector3(-9.4f, -3f, 93f), 90f, "in the grotto, under the drowned floor",
            "At the lowest tide of the year the brothers come down here and read the names aloud, one by one, with the water at their feet.");
        foreach (float x in new[] { -6f, 4f }) Loculi("Grotto Loculi", new Vector3(x - 1.6f, 0f, 99.99f), Vector3.right, Vector3.back, 2, -3f, 2);
        CRoom("Behind the Mortared Stone", -2f, 100.5f, 2f, 103f, -3f, 3f, skip: "S");
        var mortar = Solid("Mortared Stone", cata, new Vector3(0f, -1.6f, 100.25f), new Vector3(3f, 2.8f, 0.5f), Quaternion.identity, sCryptDark, cWall);
        ToolGate("mortar", "hammer", "A patch of mortared stone", new Vector3(0f, -3f, 98.8f), new[] { mortar }, null,
            new[] { "Fresh mortar, newer than the rock round it: someone walled something up here, and not long ago.", "(A smith's hammer would break it open.)" },
            new[] { "You swing Miriam's hammer and the mortar cracks, and the stones come away. Behind them, a name cut in the rock." });
        UseNetCrypt();
        NameStone("asher", new Vector3(0f, -3f, 102.4f), 180f, new Vector3(1.0f, 1.6f, 0.3f), "a name, behind the stone that was mortared over it",
            "Asher, the General's own clerk, who kept the ledgers for him. He was the first to stop being counted. Caleb did not notice he was gone until the column would not balance.",
            "“I have graven thee upon the palms of my hands.” (Isaiah 49:16)");
        UseSea();
        SeaGlow(new Vector3(0f, -1.5f, 93f), 12f, 0.8f);

        // ----- the Sluice Crypt: its own tide (low at first); its floor door to the stranger's plaque; the niche high up -----
        CRoom("To the Sluice Crypt", -24f, 60.5f, -20.5f, 63.5f, 0f, 3.2f, skip: "EW");
        CRoom("The Sluice Crypt", -40f, 54f, -24.5f, 70f, -3f, 9f, gaps: new[] { new Gap('E', 62f, 3f, 3.2f, 3f), new Gap('S', -32f, 2.6f, 2.8f) });
        CB("Sluice Balcony", -27.5f, -3.4f, 59f, -24.5f, 0f, 65f, cFloor);
        SeaLadder(new Vector3(-27.56f, -3f, 63.6f), 90f, 3.2f);
        CB("The High Niche", -40f, -3.4f, 60f, -37.4f, 2.9f, 64f, cFloor);
        var sCrates = new List<Transform> { TideCrate(new Vector3(-29.8f, -3f, 62f), 0f), TideCrate(new Vector3(-32.6f, -3f, 62f), 4f), TideCrate(new Vector3(-35.3f, -3f, 62f), -3f) };
        var (sSurface, sBody) = TideWater("The Sluice Water", -40f, 47f, -24.5f, 70f, -3.4f);
        var sTide = new GameObject("The Sluice Tide").AddComponent<LuminarTide>(); sTide.transform.SetParent(cata, false);
        sTide.dungeon = Cata; sTide.id = "sluice"; sTide.startLow = true; sTide.low = -3.4f; sTide.high = 2.4f; sTide.water = sSurface; sTide.body = sBody; sTide.crates = sCrates.ToArray();
        BellPost(new Vector3(-25.6f, 0f, 64.2f), sTide);
        BellPost(new Vector3(-21.4f, 0f, 60.9f), sTide);   // and one in the dry passage, so the tide can be turned back from outside the water
        MakeChest("compass", LuminarChest.Contents.Compass, new Vector3(-38.6f, 2.9f, 62f), 90f);
        Tablet(new Vector3(-24.9f, 0f, 60f), -90f, "cut over the sluice",
            "The brothers let the sea into this crypt to wash it, and let it out again. What they kept up high, the tide keeps for them.");
        UseNetCrypt();
        CRoom("The Strangers' Passage", -36f, 47f, -28f, 53.5f, -3f, 3f, skip: "N");
        NameStone("stranger", new Vector3(-34f, -3f, 47.6f), 0f, new Vector3(1.2f, 1.0f, 0.3f), "a name on a weed-grown plaque",
            "A stranger off a foreign ship, washed up on the shingle. No one in Saltmere asked his name.",
            "The brothers buried him anyway, and cut this: “His name is known to God.”",
            "“The Lord knoweth them that are his.” (2 Timothy 2:19)");
        MakeChest("strangers", LuminarChest.Contents.Gold, new Vector3(-29.2f, -3f, 48.6f), 0f, 70);
        Fiend(new Vector3(-33f, -3f, 66f), 48, 6, "Claw (sluice)", other);
        UseSea();
        SeaGlow(new Vector3(-32f, 1f, 62f), 14f, 0.8f);

        // ----- the Ledger-vault: five names read, every one, and its gate goes up; the great key -----
        UseNetCrypt();
        CRoom("To the Ledger-vault", -24f, 81f, -20.5f, 84f, 0f, 3.2f, skip: "EW");
        CRoom("The Ledger-vault", -32f, 78f, -24.5f, 88f, 0f, 4f, gaps: new[] { new Gap('E', 82.5f, 3f, 3.2f) });
        var names = new GameObject("Five Names (count)").AddComponent<LuminarFlagCount>(); names.transform.SetParent(cata, false); names.prefix = Cata + ":name:"; names.need = 5;
        var vaultGate = SlideDoor("The Ledger-vault Gate", new Vector3(-22.25f, 0f, 82.5f), false, 3f, 3.2f, "Five names, every one remembered. The gate of the ledger-vault grinds up into the roof.", names);
        vaultGate.slideBy = new Vector3(0, 3.4f, 0);
        Tablet(new Vector3(-20.9f, 0f, 84.1f), 0f, "over the ledger-vault gate, on the gallery side",
            "Five names the ledgers lost. Read them, every one, and the vault will open.");
        Tablet(new Vector3(-24.9f, 0f, 85.5f), -90f, "cut into the lintel of the ledger-vault",
            "This gate was set by the General to keep the town's accounts. It opens to no key.",
            "The brothers have cut under it: “He calleth his own sheep by name.” (John 10:3)");
        var gk = MakeChest("great-key", LuminarChest.Contents.BossKey, new Vector3(-30.6f, 0f, 83f), 90f);
        gk.lines = new[] { "Heavy, gold, and warm to the touch. A bell and a cross are cut into its bow.", "It opens the great door at the side of the net-menders' hall, and the stair to the nave, where the guardian waits." };
        for (int k = 0; k < 4; k++) CB("Ledger Shelf", -31.6f, 0.3f + k * 0.8f, 78.5f, -25f, 0.36f + k * 0.8f, 79.2f, cWood);
        Sconce(new Vector3(-31.7f, 2.2f, 85f), 90f);

        // ================= THE DROWNED WARDEN, AND CALEB'S TOMB =================
        UseNetCrypt();
        CRoom("To the Warden", 20.5f, 79f, 26f, 82f, 0f, 3.4f, skip: "EW");
        MakeKeyDoor("warden", false, new Vector3(23.5f, 0f, 80.5f), false, 3f, 3.4f, new Vector3(-1.4f, 0, 0));
        CRoom("The Warden's Hall", 26.5f, 72f, 44f, 90f, 0f, 8f, gaps: new[] { new Gap('W', 80.5f, 3f, 3.4f), new Gap('S', 33.5f, 3f, 3.2f), new Gap('E', 81f, 2.6f, 3.5f) });
        foreach (float x in new[] { 31f, 39.5f }) foreach (float z in new[] { 77f, 85f }) SmithPillar(x, z, 0f, 8f);
        var warden = MakeClaw(new Vector3(35f, 0f, 82f), 220, 9, "The Drowned Warden");
        warden.transform.SetParent(cata, true); warden.transform.localScale = Vector3.one * 1.7f;
        other.Add(warden);
        var wGates = new List<GameObject>();
        foreach (var (pos, alongX) in new[] { (new Vector3(26.25f, 0f, 80.5f), false), (new Vector3(33.5f, 0f, 71.75f), true) })
        {
            var g = new GameObject("Warden Gate").transform; g.SetParent(cata, false);
            for (float o = -1.3f; o <= 1.31f; o += 0.26f) Solid("Gate Bar", g, pos + (alongX ? new Vector3(o, 1.7f, 0) : new Vector3(0, 1.7f, o)), new Vector3(0.08f, 3.4f, 0.08f), Quaternion.identity, cIron);
            var gb = Solid("Gate Blocker", g, pos + Vector3.up * 1.7f, alongX ? new Vector3(3f, 3.4f, 0.12f) : new Vector3(0.12f, 3.4f, 3f), Quaternion.identity, cStone, cWall); gb.GetComponent<Renderer>().enabled = false;
            wGates.Add(g.gameObject);
        }
        var arena = new GameObject("Warden Fight").AddComponent<LuminarArena>(); arena.transform.SetParent(cata, false); arena.transform.position = new Vector3(35.25f, 0f, 81f);
        arena.dungeon = Cata; arena.id = "warden"; arena.size = new Vector3(17.5f, 8f, 18f); arena.foes = new[] { warden }; arena.gates = wGates.ToArray();
        arena.startMessage = "The Drowned Warden: a brute, slow and heavy with sea-water. Its blows come after a long heave: roll clear, or guard as they land, and strike while it reels.";
        arena.endMessage = "The Drowned Warden falls. The bars lift, and in the east wall a stone grinds down over a stair going down: to the tomb.";
        SlideDoor("The Tomb Door", new Vector3(44.25f, 0f, 81f), false, 2.6f, 3.5f, "", arena);
        foreach (var (x, z, yaw) in new[] { (26.8f, 75f, 90f), (26.8f, 87f, 90f), (43.7f, 75f, -90f), (43.7f, 87f, -90f) }) Sconce(new Vector3(x, 2.6f, z), yaw);
        // the lever for the smugglers' bar (once the Warden is down)
        var leverShow = new GameObject("The Lever (after the Warden)").transform; leverShow.SetParent(cata, false);
        leverShow.gameObject.AddComponent<LuminarFlagShow>().flag = Cata + ":clear:warden";
        var leverHolder = new GameObject("Lever").transform; leverHolder.SetParent(leverShow, false); leverHolder.position = new Vector3(36.6f, 0f, 72.4f);
        Solid("Lever Box", leverHolder, new Vector3(36.6f, 0.6f, 72.3f), new Vector3(0.5f, 1.2f, 0.3f), Quaternion.identity, cIron);
        var handleUp = Solid("Lever Handle", leverHolder, new Vector3(36.6f, 1.45f, 72.5f), new Vector3(0.08f, 0.8f, 0.08f), Quaternion.Euler(-20, 0, 0), cWood); Object.DestroyImmediate(handleUp.GetComponent<Collider>());
        var lp = leverHolder.gameObject.AddComponent<LuminarUsePoint>(); lp.action = LuminarUsePoint.ActionKind.Talk; lp.verb = "Pull"; lp.label = "the lever"; lp.speaker = "The lever"; lp.reach = 1.8f;
        lp.lines = new[] { "The lever drops. Far off along the sea-tunnel, the bar over the gate into the drowned cave rattles up. A short way back to the boat." };
        lp.setFlag = Cata + ":lever";
        cPoints.Add(lp);
        // the stair down, and Caleb's tomb
        CRoom("The Tomb Stair", 44.5f, 79.7f, 52f, 82.3f, -4f, 8f, skip: "WE", floor: false);
        StairsX("Tomb Steps", 79.7f, 82.3f, 44.5f, 51.5f, 0f, -4f, -4.4f);
        CB("Tomb Stair Foot", 51.5f, -4.4f, 79.7f, 52f, -4f, 82.3f, cFloor);
        CRoom("General Caleb's Tomb", 52.5f, 74f, 66f, 88f, -4f, 9f, gaps: new[] { new Gap('W', 81f, 2.6f, 3.5f) });
        foreach (float z in new[] { 76f, 86f }) foreach (float x in new[] { 55f, 63.5f }) SmithPillar(x, z, -4f, 9f);
        CB("Tomb Dais", 56f, -4f, 78f, 63f, -3.7f, 84f, sCryptDark);
        Sarcophagus(new Vector3(61f, -3.7f, 81f), 90f, open: true);
        AnchorMark(new Vector3(61f, -2.77f, 81f), 90f);
        var bellInWet = new GameObject("The Bell in the Wet").transform; bellInWet.SetParent(cata, false);
        { var bv = Solid("Small Bronze Bell", bellInWet, new Vector3(59.2f, -3.55f, 80.2f), new Vector3(0.28f, 0.3f, 0.28f), Quaternion.Euler(0, 0, 70), cGold); Object.DestroyImmediate(bv.GetComponent<Collider>()); }
        TidePool(new Vector3(58.6f, -3.7f, 80.4f), 1.6f, 1.2f);
        Sconce(new Vector3(52.8f, -1f, 77f), 90f); Sconce(new Vector3(65.7f, -1f, 85f), -90f);
        var ghostRoot = new GameObject("General Caleb (in light)"); ghostRoot.transform.SetParent(cata, false);
        ghostRoot.transform.SetPositionAndRotation(new Vector3(63.4f, -3.7f, 81f), Quaternion.Euler(0, -90f, 0));
        Material glow = Glow("Cata Ghost Light", new Color(0.70f, 0.82f, 1f), 1.6f);
        BuildHuman(ghostRoot.transform, new HumanLook { skin = glow, hair = glow, top = glow, top2 = glow, legs = glow, boots = glow, belt = glow, dark = Glow("Cata Ghost Eyes", new Color(1f, 1f, 1f), 3f) });
        var ghostLight = new GameObject("Ghost Light").AddComponent<Light>(); ghostLight.transform.SetParent(ghostRoot.transform, false); ghostLight.transform.localPosition = new Vector3(0, 1.4f, 0.4f);
        ghostLight.type = LightType.Point; ghostLight.range = 9f; ghostLight.intensity = 2.5f; ghostLight.color = new Color(0.75f, 0.85f, 1f);
        var tombGo = new GameObject("The Tomb"); tombGo.transform.SetParent(cata, false); tombGo.transform.position = new Vector3(58.4f, -3.7f, 81f);
        var tomb = tombGo.AddComponent<LuminarTomb>();
        tomb.dungeon = Cata; tomb.general = "General Caleb"; tomb.tool = "bell"; tomb.place = "the sea-caves under the Gull Head"; tomb.cleanFlag = "chapel:2";
        tomb.ghost = ghostRoot; tomb.relicInDust = bellInWet.gameObject;
        tomb.open = new[] { "The tomb lies open, the lid dragged aside, and it is empty. Only a small bronze bell lies in the wet where he was laid.", "You kneel. And the tomb fills with a light that does not come off the water." };
        tomb.vision = new[] {
            "Do not be afraid. I am not a ghost, knight. I am dead, and my body is not here.",
            "I fell fifteen years ago, when the shadow came in on the tide and took Saltmere. Within the month it took me out of this tomb and hung me in the nave in chains, with my ledger at my feet. But the dead are not lost to God. He lets you see me now, as He sees me.",
            "I kept Saltmere's accounts for twenty years. Souls became hands, hands became numbers, numbers became acceptable losses. The Specter took the ones I had stopped counting first, and I did not notice they were gone until the column would not balance.",
            "Before you go up, answer the lie I came to believe." };
        tomb.question = "The lie was: “Some men bear the image of God. The rest are beasts that have learned to speak.” Which word answers it?";
        tomb.answers = new[] { "“So God created man in his own image, in the image of God created he him.” (Genesis 1:27)", "“Be strong and of a good courage; be not afraid, neither be thou dismayed.” (Joshua 1:9)",
                               "“Thy word is a lamp unto my feet, and a light unto my path.” (Psalm 119:105)", "“They that wait upon the LORD shall renew their strength.” (Isaiah 40:31)" };
        tomb.right = 0;
        tomb.wrong = new[] { "That is a true word, and a good one. But it does not answer the lie. Which of us did God make in His image? Some of us, or every one?" };
        tomb.give = new[] {
            "Every one. Man: all of us, in His image. The boy I wrote off, the woman on the wharf, the stranger off the ship. Not one of them was a number.",
            "Then take my bell. I rang it to call the tide in, to float the boats, to get the catch counted. Ring it now at the bell-posts in the galleries, and the tide will rise or fall for you.",
            "The people I stopped counting are down there: on the floor of the galleries, in the crypts, and behind the stone they mortared over. The hammer will open it. Read their names, every one. The gate of my ledger-vault opens to nothing else.",
            "“He calleth his own sheep by name, and leadeth them out.” (John 10:3)" };
        tomb.again = new[] { "Go up, knight. Ring the bell from the ledges in the flooded gallery and the tide will go out for you.",
            "On the floor of the galleries, in the crypts, and behind the stone they mortared over are the people I stopped counting. Read their names. All of them.",
            "Then the ledger-vault will open, and the great key, and the great door, and the nave, where my body hangs." };
        tomb.clean = new[] { "Still empty, and now it always will be. The fisherfolk have hung a net over it, the way they mark a grave they are glad of.",
            "“He is not here: for he is risen.” (Matthew 28:6) The General walks the quay of Saltmere again, and knows every name on it." };
        tomb.journal = "In the sea-caves under the Gull Head I found General Caleb's tomb empty: the shadow has his body chained in the nave. The Lord gave me a vision of him. He had let souls become numbers; the answer to that lie is Genesis 1:27: God made man, every one, in His image. He gave me his Tide Bell and asked me to find the people he stopped counting, by name.";
        tomb.toast = "The Tide Bell is yours. Ring it at a bell-post and the tide turns.";
        var kneel = tombGo.AddComponent<LuminarUsePoint>(); kneel.action = LuminarUsePoint.ActionKind.Kneel; kneel.label = "the General's tomb"; kneel.tomb = tomb; kneel.reach = 2.2f;
        cPoints.Add(kneel);
        Tablet(new Vector3(53f, -4f, 84.5f), 90f, "the brothers' last entry, salt-stained",
            "Fifteen years ago the shadow came in on the tide, and the General fell with Saltmere, still at his ledgers. We laid him here, his bell beside him.",
            "Within the month his tomb stood open and empty. The bell lay in the wet, where it had been flung. The thing would not touch it.");
        MakeChest("tomb-gold", LuminarChest.Contents.Gold, new Vector3(64.8f, -4f, 75.4f), -90f, 80);

        // ----- the smugglers' sea-tunnel: from the Warden's hall back to the drowned cave (barred at that end) -----
        UseSea();
        CRoom("The Smugglers' Tunnel", 32f, 4.5f, 35f, 71.5f, 0f, 3.2f, skip: "NS");
        CRoom("The Smugglers' Tunnel (west)", 9.5f, 1.5f, 35f, 4.5f, 0f, 3.2f, skip: "W", gaps: new[] { new Gap('N', 33.5f, 3f, 3.2f) });
        for (float z = 12f; z < 70f; z += 14f) MineLamp(new Vector3(34.55f, 2.6f, z));
        MineLamp(new Vector3(20f, 2.6f, 4.05f));
        Tablet(new Vector3(34.6f, 0f, 40f), -90f, "along the sea-tunnel",
            "The smugglers' old way, under the quay and up into the sea-caves. Brandy and lace came in this way, and the General's men never once looked.");
        Fiend(new Vector3(33.5f, 0f, 30f), 48, 6, "Claw (tunnel)", other);

        // ===== the knight, the save, the map =====
        LuminarKnight knight = MakeKnight(new Vector3(0, 4.05f, -12.2f));
        var allClaws = new List<LuminarClaw>(hallDemons); allClaws.AddRange(other);
        Wire(knight, allClaws, cWall);
        knight.enemy = null; knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        AddSeats(cata, cPoints);
        interactor.points = cPoints.ToArray();
        knight.interactions = interactor;
        knight.gameObject.AddComponent<LuminarFallGuard>();
        knight.orbit.distance = 4.2f; knight.orbit.pivotHeight = 1.55f; knight.orbit.shoulder = 0.55f;
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        var map = new GameObject("Dungeon Map (Tab)").AddComponent<LuminarDungeonMap>();
        map.dungeon = Cata; map.title = "The Sea-caves under the Gull Head"; map.rooms = cRooms.ToArray();
        map.intro = new[] {
            "Salt air, cold and wet, and the slap of water somewhere below. The fisherfolk of Saltmere are buried here, in the caves the sea cut under the Gull Head.",
            "The chapel overhead is bound by the dark. The way to it is down, through the sea-caves.",
            "Doors stay open once opened; halls stay cleared. Look for keys, and the map, and mind the tide. (Tab shows what you've found.)" };
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The Bell Under the Gull Head", questStep: "Find the way through the sea-caves to the chapel");
        Save(scene, SeaCavesScene);
        Cata = "cata0";
        Debug.Log($"[Luminar] The sea-caves: {cRooms.Count} rooms on the map, {cPoints.Count} things to use, {allClaws.Count} demons.");
    }
}
