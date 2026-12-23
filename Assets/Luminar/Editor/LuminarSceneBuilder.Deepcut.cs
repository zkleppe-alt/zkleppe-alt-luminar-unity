using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 10: the Deepcut, Ironhold's first mine, and the smiths' catacombs it broke into (chapter 2, General Miriam).
//
// Zak, Dec 2026: "a long mineshaft that branches out where they mined, some going deeper than others; then they
// accidentally mined into the catacombs, and that's where you go from mineshaft to catacombs. These catacombs are not
// as ornate as Hearthvale's: it's a mining town, they're efficient. Simple structures, pillars: the hard-as-iron will
// of the people."
//
//   THE MINE (rock, timber sets, rails), sloping down from the grate:
//     the Adit Mouth (y 0) -> the Deepcut Drift down to the Lamp Station (y -4: the shift-master's board, the map)
//       west: the Old West Heading to the Stope (scaffolds; a crook vault to a high deck)
//       east: the East Heading to the Ore Chute (a crate of ore on the tipple plate opens the tool store: a small key;
//             a corner too dark to enter: the lantern, later)
//     -> the second drift down to the Pump Station (y -10)
//       west: down to the Sump (flooded: the compass on the bottom)
//       north: the Deep Drift, deepest of all, across the Old Shaft on a crumbling bridge (keep running, vault the
//             gap; fall and you're back on the ledge, hurt), to the Bottom Heading (y -16: a collapse, demons, a small key)
//       east (locked): the Long Drift to the Cart Shed and the Great Workings: four marked carts, four lines (the
//             cart ride: pick the right cart from the hints), and the lamp line to the far landing and the Breakthrough,
//             where the miners broke through a dressed wall.
//   THE SMITHS' CATACOMBS (plain squared ironstone, square pillars with iron straps, flat lintels, no ornament), y -10:
//     the First Gallery (burial slots; the miners' rails run in: Tubalcain's grave beside them, Jabal's errand)
//     -> the Hall of the Smiths (colonnades; four demons: clearing them opens the Smelting Gallery)
//       north: the Forge Hall (cold furnaces; two winches too far apart for one pair of hands; the portcullis over the
//              key vault: the great key). Off it, the Cart Siding: Enoch, stuck with the carts (Zillah's errand).
//       east: the Smelting Gallery, and at its end a cracked wall (the hammer): the cage room, Brother Tubal (free him:
//             he takes the far winch), and behind a loose stone the wick-cutter (his errand).
//       south (locked): the Iron Stair down to the Warden's Deep (y -14, the Iron Warden) and General Miriam's tomb:
//             kneel, her question, the Smith's Hammer.
//       north-west (the great door): the Brothers' Stair up to their resting room (y -6), and the stair to the nave.
// Sizes follow LuminarMoves. Doors, chests, gates and the winches keep their state in the save (cata1:* flags).
public static partial class LuminarSceneBuilder
{
    static Material mRock, mRockFloor, mRockDark, kStone, kFloor, kDark;

    static void UseMine() { cStone = mRock; cFloor = mRockFloor; cDark = mRockDark; }
    static void UseCrypt() { cStone = kStone; cFloor = kFloor; cDark = kDark; }

    // a straight drift from floor point a to floor point b (level or sloping), w wide and h high: rock walls and roof,
    // timber sets every 3 m, rails down the middle. It opens at both ends into the rooms' doorways.
    static void Drift(string name, Vector3 a, Vector3 b, float w, float h, bool rails = true)
    {
        Vector3 d = b - a; float L = d.magnitude;
        Quaternion q = Quaternion.LookRotation(d / L, Vector3.up);
        Vector3 P(float x, float y, float z) => a + q * new Vector3(x, y, z);
        // On a slope the walls and roof lean with the drift, so their tops sit forward (going down) or back (going up) of
        // the ends by up to (h + 0.4) x tan(slope). Trim them so nothing pokes into the rooms, and close each end with an
        // upright collar (a header over the doorway and a cheek each side) so no slit of void shows above the mouth.
        float tanS = Mathf.Abs(d.y) / Mathf.Max(0.01f, Mathf.Sqrt(d.x * d.x + d.z * d.z));
        float shift = (h + 0.4f) * tanS * (d.y < 0 ? 1f : -1f);   // + : tops lean forward
        float trimStart = shift < 0 ? -shift : 0f, trimEnd = shift > 0 ? shift : 0f, Lw = L - trimStart - trimEnd, zc = trimStart + Lw / 2;
        Solid(name + " Floor", cata, P(0, -0.2f, L / 2), new Vector3(w + 1.2f, 0.4f, L), q, cFloor, cWall);
        foreach (int s in new[] { -1, 1 }) Solid(name + " Wall", cata, P(s * (w / 2 + 0.3f), h / 2, zc), new Vector3(0.6f, h + 0.8f, Lw), q, cStone, cWall);
        Solid(name + " Roof", cata, P(0, h + 0.2f, zc), new Vector3(w + 1.2f, 0.4f, Lw), q, cDark, cWall);
        if (tanS > 0.01f)
        {
            Vector3 flat = new Vector3(d.x, 0, d.z).normalized;
            Quaternion qf = Quaternion.LookRotation(flat, Vector3.up);
            float D = Mathf.Abs(shift) + 0.4f;
            foreach (var (end, inward) in new[] { (a, flat), (b, -flat) })
            {
                Vector3 c = end + inward * (D / 2);
                Solid(name + " Collar (header)", cata, new Vector3(c.x, end.y + h + 1.3f, c.z), new Vector3(w + 1.2f, 2.6f, D), qf, cStone, cWall);
                foreach (int s in new[] { -1, 1 })
                    Solid(name + " Collar (cheek)", cata, new Vector3(c.x, end.y + (h + 2.6f - 0.6f) / 2, c.z) + qf * new Vector3(s * (w / 2 + 0.3f), 0, 0), new Vector3(0.6f, h + 3.2f, D), qf, cStone, cWall);
            }
        }
        for (float z = 1.5f; z < L - 0.8f; z += 3f)
        {
            foreach (int s in new[] { -1, 1 }) Solid("Set Post", cata, P(s * (w / 2 - 0.14f), h / 2, z), new Vector3(0.24f, h, 0.24f), q, cWood);
            var cap = Solid("Set Cap", cata, P(0, h - 0.14f, z), new Vector3(w, 0.28f, 0.28f), q, cWood);
            Object.DestroyImmediate(cap.GetComponent<Collider>());
        }
        if (rails) Rails(a, b);
        if (L > 14f) for (float z = 7f; z < L - 3f; z += 14f) MineLamp(P(w / 2 - 0.45f, h - 0.6f, z));
        cRooms.Add(new LuminarDungeonMap.Room { name = name, min = new Vector2(Mathf.Min(a.x, b.x) - w / 2, Mathf.Min(a.z, b.z) - (a.x == b.x ? 0 : w / 2)),
            max = new Vector2(Mathf.Max(a.x, b.x) + w / 2, Mathf.Max(a.z, b.z) + (a.x == b.x ? 0 : w / 2)), floorY = Mathf.Min(a.y, b.y) });
    }

    static void Rails(Vector3 a, Vector3 b)
    {
        Vector3 d = b - a; float L = d.magnitude; Quaternion q = Quaternion.LookRotation(d / L, Vector3.up);
        for (float z = 0.4f; z < L; z += 0.8f)
        {
            var sl = Solid("Sleeper", cata, a + q * new Vector3(0, 0.05f, z), new Vector3(1.5f, 0.1f, 0.22f), q, cWood); Object.DestroyImmediate(sl.GetComponent<Collider>());
        }
        foreach (int s in new[] { -1, 1 })
        {
            var r = Solid("Rail", cata, a + q * new Vector3(s * 0.5f, 0.14f, L / 2), new Vector3(0.07f, 0.08f, L), q, cIron); Object.DestroyImmediate(r.GetComponent<Collider>());
        }
    }

    // a miner's lamp on a hook: the mine's only light
    static void MineLamp(Vector3 at)
    {
        var hook = Solid("Lamp Hook", cata, at + Vector3.up * 0.25f, new Vector3(0.05f, 0.3f, 0.05f), Quaternion.identity, cIron); Object.DestroyImmediate(hook.GetComponent<Collider>());
        var lamp = Solid("Miner's Lamp", cata, at, new Vector3(0.18f, 0.24f, 0.18f), Quaternion.identity, Glow("Deepcut Lamp", new Color(1f, 0.72f, 0.38f), 2.2f)); Object.DestroyImmediate(lamp.GetComponent<Collider>());
        var l = new GameObject("Lamp Light").AddComponent<Light>();
        l.transform.SetParent(cata, false); l.transform.position = at + Vector3.down * 0.2f;
        l.type = LightType.Point; l.range = 8f; l.intensity = 1.5f; l.color = new Color(1f, 0.72f, 0.42f); l.shadows = LightShadows.None;
    }

    // an ore cart: an iron tub on four wheels (tipped: on its side, off the rails)
    static Transform OreCart(Vector3 at, float yaw, bool tipped = false, bool full = true)
    {
        var g = new GameObject("Ore Cart").transform; g.SetParent(cata, false);
        g.SetPositionAndRotation(at, Quaternion.Euler(tipped ? 0 : 0, yaw, tipped ? 80f : 0));
        Material rust = Matte("Deepcut Rust", new Color(0.42f, 0.25f, 0.16f));
        var body = Solid("Cart Tub", g, Vector3.zero, new Vector3(1.1f, 0.7f, 1.5f), Quaternion.identity, rust, cWall);
        body.transform.localPosition = new Vector3(0, 0.62f, 0); body.transform.localRotation = Quaternion.identity;
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
        {
            var wh = Solid("Wheel", g, Vector3.zero, new Vector3(0.1f, 0.42f, 0.42f), Quaternion.identity, cIron);
            wh.transform.localPosition = new Vector3(sx * 0.5f, 0.21f, sz * 0.5f); wh.transform.localRotation = Quaternion.identity;
            Object.DestroyImmediate(wh.GetComponent<Collider>());
        }
        if (full)
        {
            var ore = Solid("Ore", g, Vector3.zero, new Vector3(0.95f, 0.2f, 1.35f), Quaternion.identity, Matte("Deepcut Ore", new Color(0.30f, 0.24f, 0.22f)));
            ore.transform.localPosition = new Vector3(0, 0.98f, 0); ore.transform.localRotation = Quaternion.identity;
            Object.DestroyImmediate(ore.GetComponent<Collider>());
        }
        return g;
    }

    // ---------- the Great Workings: the cart lines ----------
    // a smooth line through control points (Catmull-Rom), sampled about every metre: the rails and the cart's path
    static List<Vector3> CartLine(params Vector3[] c)
    {
        var pts = new List<Vector3>();
        for (int i = 0; i + 1 < c.Length; i++)
        {
            Vector3 p0 = c[Mathf.Max(0, i - 1)], p1 = c[i], p2 = c[i + 1], p3 = c[Mathf.Min(c.Length - 1, i + 2)];
            int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(p1, p2)));
            for (int k = 0; k < n; k++)
            {
                float t = k / (float)n, t2 = t * t, t3 = t2 * t;
                pts.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
        }
        pts.Add(c[c.Length - 1]);
        return pts;
    }

    // lay rails along a line (skipping stretches another line already laid), with timber trestles down to the cavern
    // floor wherever the line runs above it
    static void LayLine(List<Vector3> pts, HashSet<Vector3Int> laid, float floorY, Rect[] solidUnder)
    {
        for (int i = 0; i + 1 < pts.Count; i++)
        {
            Vector3 a = pts[i], b = pts[i + 1], m = (a + b) / 2;
            var key = new Vector3Int(Mathf.RoundToInt(m.x * 2), Mathf.RoundToInt(m.y * 2), Mathf.RoundToInt(m.z * 2));
            if (laid.Contains(key)) continue;
            laid.Add(key);
            if ((b - a).sqrMagnitude < 0.01f) continue;
            Rails(a, b);
            bool overSolid = false;
            foreach (Rect r in solidUnder) if (r.Contains(new Vector2(m.x, m.z))) overSolid = true;
            if (i % 4 != 0 || overSolid || m.y - floorY < 1.2f) continue;
            Vector3 dir = (b - a); dir.y = 0; dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            Quaternion q = Quaternion.LookRotation(dir, Vector3.up);
            float h = m.y - 0.12f - floorY;
            foreach (int sd in new[] { -1, 1 })
                Solid("Trestle Post", cata, new Vector3(m.x, floorY + h / 2, m.z) + side * (sd * 0.8f), new Vector3(0.22f, h, 0.22f), q, cWood);
            var beam = Solid("Trestle Cap", cata, new Vector3(m.x, m.y - 0.2f, m.z), new Vector3(1.9f, 0.18f, 0.3f), q, cWood); Object.DestroyImmediate(beam.GetComponent<Collider>());
            if (h > 5f) { var brace = Solid("Trestle Brace", cata, new Vector3(m.x, floorY + h * 0.45f, m.z), new Vector3(1.7f, 0.14f, 0.2f), q * Quaternion.Euler(0, 0, 35f), cWood); Object.DestroyImmediate(brace.GetComponent<Collider>()); }
        }
    }

    static readonly Dictionary<string, Color> MarkColour = new Dictionary<string, Color> {
        { "pick", new Color(0.72f, 0.18f, 0.12f) }, { "bell", new Color(0.20f, 0.36f, 0.72f) },
        { "hammer", new Color(0.22f, 0.52f, 0.26f) }, { "lamp", new Color(0.92f, 0.72f, 0.22f) } };

    // a signboard on a tall post beside a branch, just past a points (switch): painted squares for the marks that go this way
    static void PointsSign(List<Vector3> route, Vector3 junction, float floorY, params string[] marks)
    {
        int j = 0; float best = 1e9f;
        for (int i = 0; i < route.Count; i++) { float d = (route[i] - junction).sqrMagnitude; if (d < best) { best = d; j = i; } }
        int k = Mathf.Min(route.Count - 2, j + 4);
        Vector3 p = route[k], dir = route[k + 1] - route[k]; dir.y = 0; dir.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, dir), at = p + side * 1.7f;
        float top = p.y + 2.6f;
        Solid("Points Post", cata, new Vector3(at.x, (floorY + top) / 2, at.z), new Vector3(0.24f, top - floorY, 0.24f), Quaternion.identity, cWood);
        Quaternion face = Quaternion.LookRotation(-dir, Vector3.up);
        float w = 0.2f + 0.55f * marks.Length;
        var board = Solid("Points Board", cata, new Vector3(at.x, top, at.z), new Vector3(w, 0.7f, 0.08f), face, cWood); Object.DestroyImmediate(board.GetComponent<Collider>());
        for (int i = 0; i < marks.Length; i++)
        {
            Vector3 c = new Vector3(at.x, top, at.z) + face * new Vector3(-w / 2 + 0.375f + i * 0.55f, 0, 0.06f);
            var sq = Solid("Mark: " + marks[i], cata, c, new Vector3(0.42f, 0.42f, 0.03f), face, Glow("Deepcut Mark " + marks[i], MarkColour[marks[i]], 0.6f));
            Object.DestroyImmediate(sq.GetComponent<Collider>());
        }
        MineLamp(new Vector3(at.x, top + 0.9f, at.z));
    }

    static void Rubble(Vector3 at, float spread, int n, int seed)
    {
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Sin(seed * 12.9f + i * 3.1f), b = Mathf.Cos(seed * 7.7f + i * 1.9f), s = 0.35f + 0.3f * Mathf.Abs(Mathf.Sin(i * 2.3f + seed));
            Solid("Rubble", cata, at + new Vector3(a * spread, s * 0.4f, b * spread), new Vector3(s, s * 0.8f, s * 1.1f), Quaternion.Euler(i * 23f, i * 61f, i * 17f), cStone, cWall);
        }
    }

    // the smiths' pillar: square, plain, a plinth and a flat capital, two iron straps; nothing else
    static void SmithPillar(float x, float z, float y, float h)
    {
        CB("Pillar Plinth", x - 0.7f, y, z - 0.7f, x + 0.7f, y + 0.3f, z + 0.7f, kDark);
        CB("Pillar", x - 0.5f, y + 0.3f, z - 0.5f, x + 0.5f, y + h - 0.35f, z + 0.5f, kStone);
        CB("Pillar Capital", x - 0.7f, y + h - 0.35f, z - 0.7f, x + 0.7f, y + h, z + 0.7f, kDark);
        foreach (float t in new[] { 0.3f, 0.62f })
        {
            var strap = CB("Iron Strap", x - 0.53f, y + h * t, z - 0.53f, x + 0.53f, y + h * t + 0.12f, z + 0.53f, cIron);
            Object.DestroyImmediate(strap.GetComponent<Collider>());
        }
    }

    // a pilaster against a wall (side: the way the room is)
    static void Pilaster(float x, float z, float y, float h, Vector3 into)
    {
        Vector3 c = new Vector3(x, y + h / 2, z) + into * 0.2f;
        Solid("Pilaster", cata, c, new Vector3(into.x != 0 ? 0.4f : 0.9f, h, into.z != 0 ? 0.4f : 0.9f), Quaternion.identity, kStone, cWall);
    }

    // a grave cut flat in the floor: a dark border, the lid, the name in plain letters
    static void FloorGrave(Vector3 at, float yaw, string who, string words)
    {
        Quaternion r = Quaternion.Euler(0, yaw, 0);
        var border = Solid("Floor Grave", cata, at + Vector3.up * 0.01f, new Vector3(1.2f, 0.02f, 2.3f), r, kDark); Object.DestroyImmediate(border.GetComponent<Collider>());
        var lid = Solid("Grave Lid", cata, at + Vector3.up * 0.02f, new Vector3(1.0f, 0.02f, 2.1f), r, Matte("Deepcut Grave Lid", new Color(0.50f, 0.50f, 0.52f))); Object.DestroyImmediate(lid.GetComponent<Collider>());
        var mark = Solid("Hammer Cut", cata, at + r * new Vector3(0, 0.03f, 0.7f), new Vector3(0.36f, 0.01f, 0.1f), r, kDark); Object.DestroyImmediate(mark.GetComponent<Collider>());
        var go = new GameObject("Grave: " + who); go.transform.SetParent(cata, false); go.transform.position = at + r * new Vector3(0, 0, -1.6f);
        var p = go.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Talk; p.verb = "Read"; p.label = "the name cut in the floor"; p.reach = 1.6f;
        p.lines = new[] { words, "No carving but a hammer cut over the name. The smiths of Ironhold marked their dead the way they marked their work." };
        cPoints.Add(p);
    }

    static void Furnace(float x0, float z0, float x1, float z1, float y, float roof, Vector3 mouth)
    {
        CB("Cold Furnace", x0, y, z0, x1, y + 3.2f, z1, kDark);
        float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
        CB("Furnace Stack", cx - 0.6f, y + 3.2f, cz - 0.6f, cx + 0.6f, roof, cz + 0.6f, kStone);
        Vector3 m = new Vector3(cx, y + 0.9f, cz) + new Vector3(mouth.x * ((x1 - x0) / 2 + 0.01f), 0, mouth.z * ((z1 - z0) / 2 + 0.01f));
        var hole = Solid("Furnace Mouth (cold)", cata, m, new Vector3(mouth.x != 0 ? 0.04f : 1.2f, 1.1f, mouth.z != 0 ? 0.04f : 1.2f), Quaternion.identity, Matte("Deepcut Soot", new Color(0.03f, 0.03f, 0.03f)));
        Object.DestroyImmediate(hole.GetComponent<Collider>());
    }

    static void SmithAnvil(Vector3 at, float yaw)
    {
        Quaternion r = Quaternion.Euler(0, yaw, 0);
        Solid("Anvil Block", cata, at + Vector3.up * 0.35f, new Vector3(0.6f, 0.7f, 0.6f), r, cWood, cWall);
        Solid("Anvil", cata, at + Vector3.up * 0.85f, new Vector3(0.36f, 0.3f, 0.9f), r, cIron, cWall);
        var horn = Solid("Anvil Horn", cata, at + r * new Vector3(0, 0.9f, 0.55f), new Vector3(0.18f, 0.16f, 0.3f), r, cIron); Object.DestroyImmediate(horn.GetComponent<Collider>());
    }

    static void Book(Vector3 at, float yaw, string title, params string[] lines) => Tablet(at, yaw, title, lines);

    [MenuItem("Luminar/10. Build the Deepcut (Ironhold's mine and catacombs)", priority = 10)]
    public static void BuildDeepcut()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Cata = "cata1";
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.08f, 0.075f, 0.07f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.03f;
        RenderSettings.fogColor = new Color(0.05f, 0.035f, 0.025f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.02f, 0.015f); }

        cata = new GameObject("The Deepcut").transform;
        mRock = Matte("Deepcut Rock", new Color(0.33f, 0.29f, 0.25f));
        mRockFloor = Matte("Deepcut Floor", new Color(0.25f, 0.22f, 0.19f));
        mRockDark = Matte("Deepcut Roof", new Color(0.14f, 0.12f, 0.11f));
        kStone = Matte("Smiths' Stone", new Color(0.42f, 0.42f, 0.44f));
        kFloor = Matte("Smiths' Floor", new Color(0.31f, 0.31f, 0.33f));
        kDark = Matte("Smiths' Dark", new Color(0.17f, 0.17f, 0.19f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cMoss = Matte("Cata Moss", new Color(0.25f, 0.33f, 0.20f));
        cWood = Matte("Deepcut Timber", new Color(0.36f, 0.25f, 0.16f));
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>();
        var hallDemons = new List<LuminarClaw>();
        var other = new List<LuminarClaw>();
        Material clay = Matte("Yard Clay", new Color(0.70f, 0.42f, 0.28f));

        // ================= THE MINE =================
        UseMine();

        // ----- the adit mouth: the grate, bent outward; daylight behind it -----
        CRoom("The Adit Mouth", -3f, -8f, 3f, 0f, 0f, 4.5f, gaps: new[] { new Gap('N', 0f, 3.6f, 3.6f) });
        for (float x = -1.6f; x <= 1.61f; x += 0.32f)
        {
            float bow = Mathf.Max(0, 1f - Mathf.Abs(x) / 1.7f) * 0.5f;
            var bar = Solid("Grate Bar (bent outward)", cata, new Vector3(x, 1.8f, -7.6f - bow * 0.5f), new Vector3(0.07f, 3.6f, 0.07f), Quaternion.Euler(bow * 10f, 0, 0), cIron);
            Object.DestroyImmediate(bar.GetComponent<Collider>());
        }
        var daylight = new GameObject("Daylight through the grate").AddComponent<Light>();
        daylight.transform.SetParent(cata, false); daylight.transform.position = new Vector3(0, 3.5f, -8.5f); daylight.transform.rotation = Quaternion.Euler(25, 0, 0);
        daylight.type = LightType.Spot; daylight.range = 16f; daylight.spotAngle = 60f; daylight.intensity = 2.4f; daylight.color = new Color(1f, 0.95f, 0.85f);
        var up = new GameObject("Up to Ironhold"); up.transform.SetParent(cata, false); up.transform.position = new Vector3(1.2f, 0f, -7f);
        var upPoint = up.AddComponent<LuminarUsePoint>();
        upPoint.action = LuminarUsePoint.ActionKind.Enter; upPoint.label = "Ironhold (back past the grate)"; upPoint.scene = "LuminarWorld"; upPoint.arriveAt = "Deepcut Arrival"; upPoint.reach = 2f;
        cPoints.Add(upPoint);
        var arrive = new GameObject("Deepcut Way In"); arrive.transform.SetParent(cata, false); arrive.transform.position = new Vector3(0, 0.1f, -5f);
        Tablet(new Vector3(-2.2f, 0f, -2.5f), 90f, "a board nailed to a prop, the paint nearly gone",
            "THE DEEPCUT. THE FIRST SEAM OF IRONHOLD. CLOSED BY ORDER OF THE ELDERS.",
            "Under it, cut with a knife: “Except the LORD build the house, they labour in vain that build it.” (Psalm 127:1)");
        Rails(new Vector3(0, 0, -6.5f), new Vector3(0, 0, 0));
        MineLamp(new Vector3(2.4f, 3.4f, -1f));

        // ----- the Deepcut Drift: down, north, 40 m -----
        Drift("The Deepcut Drift", new Vector3(0, 0, 0), new Vector3(0, -4f, 40f), 3.6f, 3.6f);
        Fiend(new Vector3(0, -2.6f, 26f), 40, 4, "Claw (drift)", other);

        // ----- the Lamp Station: where the shifts were counted; the map -----
        CRoom("The Lamp Station", -6f, 40f, 6f, 50f, -4f, 4.5f, gaps: new[] {
            new Gap('S', 0f, 3.6f, 3.6f), new Gap('N', 0f, 3.6f, 3.6f), new Gap('W', 45f, 3f, 3.4f), new Gap('E', 45f, 3f, 3.4f) });
        CB("Shift-master's Desk", -5.6f, -4f, 47.4f, -3.4f, -3.1f, 49.6f, cWood);
        MakeChest("station-map", LuminarChest.Contents.Map, new Vector3(-4.5f, -4f, 46.7f), 180f).lines = new[] { "The shift-master's plan of the workings, inked on oilcloth, every drift and heading, and the old galleries beyond the Long Drift marked in a frightened hand.", "Every room is on it now. Tab to look." };
        Tablet(new Vector3(-2.5f, -4f, 49.4f), 180f, "the shift-master's tally board",
            "Chalk marks in two columns, MEN DOWN and MEN UP, for every shift. The columns always match.",
            "The last shift has a mark under MEN DOWN, and nothing under MEN UP.",
            "From here the shift-master counted the men going down and the men coming up, and the numbers always matched, until the dark.");
        OreCart(new Vector3(4.2f, -4f, 42.5f), 0f);
        CB("Bench", 3.4f, -3.55f, 48.6f, 5.6f, -3.45f, 49.4f, cWood);
        foreach (float x in new[] { 3.6f, 5.4f }) CB("Bench Leg", x - 0.05f, -4f, 48.7f, x + 0.05f, -3.55f, 49.3f, cWood);
        MakeCarryable(cata, new Vector3(5.5f, -4f, 40.5f), "pot", false, clay, cPoints, gold: 5);
        MineLamp(new Vector3(-5.4f, -0.4f, 41f)); MineLamp(new Vector3(5.4f, -0.4f, 49f));
        Fiend(new Vector3(-3f, -4f, 44f), 42, 4, "Claw (lamp station)", other);
        Fiend(new Vector3(3f, -4f, 46f), 42, 4, "Claw (lamp station)", other);

        // ----- west: the Old West Heading, worked out, to the Stope (scaffolds; a crook vault to the high deck) -----
        Drift("The Old West Heading", new Vector3(-6f, -4f, 45f), new Vector3(-30f, -4f, 45f), 3f, 3.4f, rails: false);
        CRoom("The Stope", -42f, 39f, -30f, 51f, -4f, 12f, gaps: new[] { new Gap('E', 45f, 3f, 3.4f) });
        CB("Scaffold Deck", -42f, -0.9f, 39f, -38f, -0.5f, 51f, cWood);
        for (float z = 40f; z < 51f; z += 3.5f) foreach (float x in new[] { -41.5f, -38.4f }) CB("Scaffold Post", x - 0.12f, -4f, z - 0.12f, x + 0.12f, -0.9f, z + 0.12f, cWood);
        var stopeLadder = CB("Scaffold Ladder", -38f, -4f, 41.5f, -37.88f, -0.5f, 42.3f, cWood);
        stopeLadder.AddComponent<LuminarClimbable>().ladder = true;
        CB("High Deck", -33f, 0.6f, 39f, -30f, 1.0f, 45f, cWood);
        for (float z = 39.5f; z < 45f; z += 2.5f) CB("High Deck Post", -31.6f, -4f, z - 0.12f, -31.36f, 0.6f, z + 0.12f, cWood);
        CrookMark(new Vector3(-38.4f, -0.5f, 42.8f), 90f);
        MakeChest("stope-gold", LuminarChest.Contents.Gold, new Vector3(-31.4f, 1.0f, 41f), -90f, 70);
        MakeCarryable(cata, new Vector3(-41f, -0.5f, 50f), "pot", false, clay, cPoints, potion: true);
        Tablet(new Vector3(-36f, -4f, 50.5f), 180f, "scratched into a pit-prop",
            "They followed the iron up, not down, here: the stope climbs into the hill until the seam ran out.",
            "The high deck we reached with a pole and a leap. Old Shem could do it with a pick in his other hand.",
            "And lower down, in chalk: wages up the HAMMER line to the strongbox ledge. It doesn't come back down; take the ladder.");
        Rubble(new Vector3(-34f, -4f, 49.4f), 1.0f, 6, 3);
        MineLamp(new Vector3(-39f, 2.4f, 45f)); MineLamp(new Vector3(-31f, 4.2f, 42f));

        // ----- east: the East Heading to the Ore Chute (the tipple plate, the tool store; a corner too dark to enter) -----
        Drift("The East Heading", new Vector3(6f, -4f, 45f), new Vector3(28f, -4f, 45f), 3f, 3.4f);
        CRoom("The Ore Chute", 28f, 38f, 40f, 52f, -4f, 6f, gaps: new[] { new Gap('W', 45f, 3f, 3.4f), new Gap('S', 34f, 2.4f, 2.6f), new Gap('E', 48f, 1.6f, 2.2f) });
        Solid("The Chute", cata, new Vector3(37.5f, -0.2f, 50f), new Vector3(1.4f, 0.3f, 5f), Quaternion.Euler(-40f, 0, 0), cWood);
        Rubble(new Vector3(38.8f, -4f, 51f), 0.6f, 5, 7);
        MakeCarryable(cata, new Vector3(36f, -4f, 49.5f), "crate of ore", true, Matte("Yard Crate", new Color(0.55f, 0.40f, 0.24f)), cPoints);
        var plateGo = new GameObject("The Tipple Plate"); plateGo.transform.SetParent(cata, false); plateGo.transform.position = new Vector3(31f, -4f, 41f);
        var plateLook = Solid("Plate Iron", plateGo.transform, new Vector3(31f, -3.96f, 41f), new Vector3(1.4f, 0.08f, 1.4f), Quaternion.identity, cIron);
        plateLook.isStatic = false; Object.DestroyImmediate(plateLook.GetComponent<Collider>());
        var plate = plateGo.AddComponent<LuminarPressurePlate>(); plate.requireHeavy = true; plate.latch = true; plate.plateVisual = plateLook.transform;
        var bars = new GameObject("Tool Store Bars").transform; bars.SetParent(cata, false);
        for (float bx = -1.05f; bx <= 1.06f; bx += 0.25f) { var bar = Solid("Bar", bars, new Vector3(34f + bx, -2.7f, 37.75f), new Vector3(0.06f, 2.6f, 0.06f), Quaternion.identity, cIron); bar.isStatic = false; }
        var barBlock = Solid("Bars Blocker", bars, new Vector3(34f, -2.7f, 37.75f), new Vector3(2.4f, 2.6f, 0.1f), Quaternion.identity, cStone, cWall);
        barBlock.isStatic = false; barBlock.GetComponent<Renderer>().enabled = false;
        plate.hideWhenPressed = new[] { bars.gameObject };
        CRoom("The Tool Store", 32f, 34.5f, 36f, 37.5f, -4f, 2.8f, skip: "N", onMap: false);
        MakeChest("toolstore-key", LuminarChest.Contents.SmallKey, new Vector3(34f, -4f, 35.4f), 0f);
        Tablet(new Vector3(29f, -4f, 39f), 45f, "the tipple-man's notice",
            "A FULL TUB ON THE PLATE AND THE STORE OPENS. AN EMPTY HAND DOES NOT.", "(The plate wants weight: the ore, not you.)");
        Tablet(new Vector3(39.4f, -4f, 42f), -90f, "chalked by the chute, in a hurry",
            "Spoil goes down the PICK line in the Great Workings. Don't ride it, unless you fancy a heap of slag for a bed.");
        // the dark corner: no lamp has burned here since the seam ran out (the lantern, from a later chapter)
        var dark = CB("Darkness", 40.05f, -4f, 47.2f, 40.45f, -1.8f, 48.8f, Matte("Cata Pitch Dark", new Color(0.005f, 0.005f, 0.005f)));
        dark.isStatic = false;
        CRoom("The Dark Corner", 40.5f, 46f, 44f, 50f, -4f, 2.6f, skip: "W", onMap: false);
        MakeChest("dark-gold", LuminarChest.Contents.Gold, new Vector3(43f, -4f, 48f), -90f, 90);
        Tablet(new Vector3(41.4f, -4f, 49.6f), 180f, "low on the wall of the dark corner",
            "No lamp has burned in this corner since the seam ran out. The brothers left their spare oil and their savings where no thief would look.");
        ToolGate("dark-corner", "lantern", "A corner black as pitch", new Vector3(39f, -4f, 48f), new[] { dark }, new GameObject[0],
            new[] { "Past the gap the dark is total. Your torch shows you your own hand and nothing else.", "A better light might push into it." },
            new[] { "The lantern burns clean and white, and the dark gives way before it." });
        MineLamp(new Vector3(29f, 1.2f, 50.5f)); MineLamp(new Vector3(39.3f, 1.2f, 39f));
        Fiend(new Vector3(33f, -4f, 46f), 45, 4, "Claw (ore chute)", other);

        // ----- the second drift, down to the Pump Station -----
        Drift("The Lower Drift", new Vector3(0, -4f, 50f), new Vector3(0, -10f, 90f), 3.6f, 3.6f);
        CRoom("The Pump Station", -6f, 90f, 6f, 100f, -10f, 5f, gaps: new[] {
            new Gap('S', 0f, 3.6f, 3.6f), new Gap('N', 0f, 3.6f, 3.6f), new Gap('W', 95f, 3f, 3.4f), new Gap('E', 95f, 3.6f, 3.6f) });
        CB("Pump Frame", -5.8f, -10f, 98.2f, -5.4f, -5f, 98.6f, cWood); CB("Pump Frame", -2.6f, -10f, 98.2f, -2.2f, -5f, 98.6f, cWood);
        CB("Pump Beam", -5.8f, -6.2f, 98.1f, -2.2f, -5.8f, 98.7f, cWood);
        CB("Pump Barrel", -4.5f, -10f, 98.6f, -3.5f, -7.4f, 99.6f, Matte("Deepcut Rust", new Color(0.42f, 0.25f, 0.16f)));
        var sumpHole = Solid("Pump Shaft (dark)", cata, new Vector3(-4f, -9.99f, 97.2f), new Vector3(1.2f, 0.02f, 1.2f), Quaternion.identity, Matte("Deepcut Soot", new Color(0.03f, 0.03f, 0.03f)));
        Object.DestroyImmediate(sumpHole.GetComponent<Collider>());
        Tablet(new Vector3(4.6f, -10f, 99.4f), 180f, "chalked on the pump-house board",
            "PUMP BROKE. WATER IN THE WEST SUMP. DEEP DRIFT STILL DRY: GO DOWN AND GET IT BEFORE IT FLOODS.",
            "And under it, in another hand: “Long Drift east after the bright vein. Elders say leave it. We will not leave it.”");
        Tablet(new Vector3(-5.4f, -10f, 91.5f), 90f, "on the pump-house door",
            "INSPECTION: ride the BELL cart. It rings its way round the whole of the workings and brings you home again.");
        MineLamp(new Vector3(5.4f, -5.6f, 91f)); MineLamp(new Vector3(-5.4f, -5.6f, 92f));
        Fiend(new Vector3(-2.5f, -10f, 93f), 45, 4, "Claw (pump station)", other);
        Fiend(new Vector3(2.5f, -10f, 97f), 45, 4, "Claw (pump station)", other);

        // ----- west, down: the Sump (flooded; the compass on the bottom) -----
        Drift("The Sump Drift", new Vector3(-6f, -10f, 95f), new Vector3(-20f, -12f, 95f), 3f, 3.4f, rails: false);
        CRoom("The Sump", -32f, 89f, -20f, 101f, -15f, 7f, gaps: new[] { new Gap('E', 95f, 3f, 3.4f, 3f) });
        CB("Sump Ledge", -23f, -15f, 89f, -20f, -12f, 101f, cFloor);
        var water = GameObject.CreatePrimitive(PrimitiveType.Cube);
        water.name = "Sump Water"; water.transform.SetParent(cata, false);
        water.transform.position = new Vector3(-27.5f, -12.42f, 95f); water.transform.localScale = new Vector3(9f, 0.04f, 12f);
        Object.DestroyImmediate(water.GetComponent<BoxCollider>());
        water.GetComponent<Renderer>().sharedMaterial = WaterMat("Deepcut Water", new Color(0.12f, 0.16f, 0.15f));
        var pool = water.AddComponent<LuminarWaterBody>(); pool.kind = LuminarWaterBody.Kind.Box; pool.level = -12.4f; pool.size = new Vector3(9f, 0f, 12f);
        OreCart(new Vector3(-28f, -15f, 92f), 30f, tipped: true);
        MakeChest("sump-compass", LuminarChest.Contents.Compass, new Vector3(-30f, -15f, 98.5f), 90f, underwater: true).lines = new[] { "A surveyor's compass in a brass case, dry inside against all reason. Its needle shivers toward things hidden.", "On the map (Tab) it marks every chest not yet opened, and the great door." };
        var glint = new GameObject("Glint").AddComponent<Light>();
        glint.transform.SetParent(cata, false); glint.transform.position = new Vector3(-29.4f, -13.8f, 98.5f);
        glint.type = LightType.Point; glint.range = 3f; glint.intensity = 1.5f; glint.color = new Color(1f, 0.85f, 0.45f);
        MineLamp(new Vector3(-20.6f, -9.4f, 92f));

        // ----- north, deepest: the Deep Drift, over the Old Shaft on a rotten bridge, to the Bottom Heading -----
        Drift("The Deep Drift", new Vector3(0, -10f, 100f), new Vector3(0, -12f, 108f), 3.6f, 3.6f);

        // the Old Shaft: an older, abandoned shaft the drift was driven straight across. A plank bridge, rotten through,
        // that drops away a moment after you step on each plank, and a 6 m hole in the middle where it's already gone:
        // keep running and vault it with the staff (8.5 m at the same height). Fall in and you're back on the ledge you
        // left from, hurt (15), and the planks grow back.
        CRoom("The Old Shaft", -6f, 108f, 6f, 128f, -12f, 7f, floor: false, gaps: new[] { new Gap('S', 0f, 3.6f, 3.6f), new Gap('N', 0f, 3.6f, 3.6f) });
        const float shaftFloor = -26f;
        CB("Near Ledge", -6f, shaftFloor, 108f, 6f, -12f, 112f, cStone);
        CB("Far Ledge", -6f, shaftFloor, 124f, 6f, -12f, 128f, cStone);
        CB("Shaft Wall W", -6.5f, shaftFloor, 112f, -6f, -12f, 124f, cStone);
        CB("Shaft Wall E", 6f, shaftFloor, 112f, 6.5f, -12f, 124f, cStone);
        CB("Shaft Bottom", -6f, shaftFloor - 0.4f, 112f, 6f, shaftFloor, 124f, cDark);
        Rubble(new Vector3(0, shaftFloor, 118f), 3.5f, 14, 29);
        Bones(new Vector3(-2.5f, shaftFloor, 115f));
        var planks = new List<Transform>();
        void Plank(float z)
        {
            var pl = Solid("Rotten Plank", cata, new Vector3(0, -12.06f, z), new Vector3(1.7f, 0.12f, 0.36f), Quaternion.identity, cWood, cWall);
            pl.isStatic = false; planks.Add(pl.transform);
        }
        for (float z = 112.25f; z < 115.6f; z += 0.45f) Plank(z);      // the near half
        for (float z = 121.85f; z < 124f; z += 0.45f) Plank(z);       // the far half
        foreach (float z in new[] { 111.4f, 124.6f })                  // bridge posts at each end, ropes between
            foreach (int sd in new[] { -1, 1 }) Solid("Bridge Post", cata, new Vector3(sd * 1.0f, -11.3f, z), new Vector3(0.18f, 1.4f, 0.18f), Quaternion.identity, cWood);
        foreach (int sd in new[] { -1, 1 })
        {
            foreach (var (z0, z1) in new[] { (111.4f, 115.6f), (121.8f, 124.6f) })
            {
                var rope = Solid("Rope", cata, new Vector3(sd * 1.0f, -11.0f, (z0 + z1) / 2), new Vector3(0.04f, 0.04f, z1 - z0), Quaternion.identity, Matte("Deepcut Rope", new Color(0.55f, 0.45f, 0.30f)));
                Object.DestroyImmediate(rope.GetComponent<Collider>());
            }
            var dangle = Solid("Dangling Rope", cata, new Vector3(sd * 1.0f, -12.6f, 115.9f), new Vector3(0.04f, 3.2f, 0.04f), Quaternion.identity, Matte("Deepcut Rope", new Color(0.55f, 0.45f, 0.30f)));
            Object.DestroyImmediate(dangle.GetComponent<Collider>());
            var hanging = Solid("Hanging Plank", cata, new Vector3(sd * 0.55f, -13.9f, 116f), new Vector3(0.9f, 0.36f, 0.1f), Quaternion.Euler(0, 0, sd * 12f), cWood);
            Object.DestroyImmediate(hanging.GetComponent<Collider>());
        }
        var bridgeGo = new GameObject("The Rotten Bridge"); bridgeGo.transform.SetParent(cata, false);
        var bridge = bridgeGo.AddComponent<LuminarCrumbleBridge>();
        bridge.planks = planks.ToArray();
        bridge.chasm = new Bounds(new Vector3(0, -19f, 118f), new Vector3(12f, 14f, 12f));
        bridge.fallY = -15f;
        bridge.ledges = new[] { new Bounds(new Vector3(0, -11.5f, 110f), new Vector3(12f, 2f, 4f)), new Bounds(new Vector3(0, -11.5f, 126f), new Vector3(12f, 2f, 4f)) };
        bridge.ledgeSpots = new[] { new Vector3(0, -11.95f, 110.2f), new Vector3(0, -11.95f, 125.8f) };
        bridge.ledgeYaw = new[] { 0f, 180f };
        Tablet(new Vector3(-4.6f, -12f, 111.2f), 90f, "carved on the bridge-head post, the cuts gone soft with age",
            "THE OLD SHAFT. BRIDGE CONDEMNED.",
            "And under it, cut by a younger hand: “Don't stop on it. Don't look down. Where it's gone in the middle, a man with a long pole and a running start might clear it.”");
        CrookMark(new Vector3(0, -12f, 111.6f), 0f);
        MineLamp(new Vector3(-5.4f, -8.6f, 109f)); MineLamp(new Vector3(5.4f, -8.6f, 127f));
        var shaftGlow = new GameObject("Shaft Glow").AddComponent<Light>();
        shaftGlow.transform.SetParent(cata, false); shaftGlow.transform.position = new Vector3(0, -22f, 118f);
        shaftGlow.type = LightType.Point; shaftGlow.range = 9f; shaftGlow.intensity = 0.6f; shaftGlow.color = new Color(0.6f, 0.35f, 0.2f);

        Drift("The Deep Drift (beyond the shaft)", new Vector3(0, -12f, 128f), new Vector3(0, -16f, 136f), 3.6f, 3.6f);
        CRoom("The Bottom Heading", -5f, 136f, 5f, 146f, -16f, 4f, gaps: new[] { new Gap('S', 0f, 3.6f, 3.6f) });
        Rubble(new Vector3(0, -16f, 144.4f), 2.2f, 12, 11);
        CB("Fallen Roof", -5f, -16f, 144.5f, 5f, -13.8f, 146f, cStone);
        OreCart(new Vector3(-3f, -16f, 139f), 0f, full: true);
        MakeChest("bottom-key", LuminarChest.Contents.SmallKey, new Vector3(3.6f, -16f, 140.5f), -90f);
        Tablet(new Vector3(-4.4f, -16f, 141.2f), 90f, "scratched into a pit-prop",
            "Deeper than any heading in Ironhold. The old men said the iron got better the further down you went.",
            "Then the roof came in. “The heart of the sons of men is full of evil… while they live, and after that they go to the dead.” (Ecclesiastes 9:3)",
            "We dug the bodies out. We did not dig any further.");
        Bones(new Vector3(-2f, -16f, 144f));
        MineLamp(new Vector3(4.4f, -12.6f, 137f));
        Fiend(new Vector3(-2f, -16f, 140f), 48, 5, "Claw (bottom heading)", other);
        Fiend(new Vector3(2f, -16f, 139f), 48, 5, "Claw (bottom heading)", other);
        Fiend(new Vector3(0f, -16f, 143f), 48, 5, "Claw (bottom heading)", other);

        // ----- east (locked): the Long Drift, after the bright vein, to the Cart Shed and the Great Workings -----
        MakeKeyDoor("long-drift", false, new Vector3(6.25f, -10f, 95f), false, 3.6f, 3.6f, new Vector3(-1.3f, 0, 0));
        Drift("The Long Drift", new Vector3(6f, -10f, 95f), new Vector3(16f, -10f, 95f), 3.6f, 3.6f);
        Fiend(new Vector3(11f, -10f, 95f), 45, 5, "Claw (long drift)", other);
        CRoom("The Cart Shed", 16f, 90f, 26f, 100f, -10f, 4.5f, gaps: new[] { new Gap('W', 95f, 3.6f, 3.6f), new Gap('N', 20f, 3f, 3.6f) });
        Tablet(new Vector3(25.4f, -10f, 95f), -90f, "the cart-master's board, nailed up by the door",
            "FOUR CARTS, FOUR MARKS: THE PICK, THE BELL, THE HAMMER AND THE LAMP. ONE RUNS TO THE FAR LANDING AND THE LONG DRIFT. RIDE THE WRONG ONE AND YOU'LL KNOW IT SOON ENOUGH.",
            "The shifts chalked notes about the lines wherever they happened to be standing. Read what they left.");
        Tablet(new Vector3(18.5f, -10f, 99.4f), 180f, "painted over the door to the workings, very old",
            "“Thy word is a lamp unto my feet, and a light unto my path.” (Psalm 119:105)");
        CB("Shed Rack", 16.1f, -10f, 91f, 16.6f, -8f, 94f, cWood);
        OreCart(new Vector3(23.5f, -10f, 92f), 0f, full: false);
        MakeCarryable(cata, new Vector3(25.2f, -10f, 90.8f), "pot", false, clay, cPoints, potion: true);
        MineLamp(new Vector3(21f, -6.2f, 91f));

        // ----- the Great Workings: a cavern they hollowed out chasing the vein, 40 m across and 18 deep, its floor a
        // spoil-strewn pit; four ore carts on the loading platform, each painted with a miner's mark, each set to its
        // own line through the points. The pick line goes down to the spoil (it tips you on the heap; a ladder back up),
        // the bell line is the inspection round and comes home, the hammer line climbs to the strongbox ledge (a chest;
        // a ladder down), and the lamp line runs round and up to the far landing, the only way on. A return cart
        // waits on the far landing. Hints: the shift notes in the Ore Chute, the Pump Station and the Stope, the shed's
        // board and its verse, and the painted boards at the points, which show which marks go which way.
        const float pit = -22f;
        CRoom("The Great Workings", 8f, 100.5f, 48f, 140f, pit, 18f, gaps: new[] { new Gap('S', 20f, 3f, 3.6f, 12f), new Gap('S', 44f, 3f, 3.6f, 12f) });
        CB("Loading Platform", 8f, pit, 100.5f, 26f, -10f, 107f, cStone);
        CB("Far Landing", 37f, pit, 100.5f, 48f, -10f, 106f, cStone);
        CB("Strongbox Ledge", 20f, pit, 136f, 29.6f, -14f, 140f, cStone);
        var upLadder = CB("Ladder (pit to the loading platform)", 20.6f, pit, 107f, 21.4f, -10f, 107.12f, cWood);
        upLadder.AddComponent<LuminarClimbable>().ladder = true;
        var ledgeLadder = CB("Ladder (strongbox ledge to the pit)", 21.6f, pit, 135.88f, 22.4f, -14f, 136f, cWood);
        ledgeLadder.AddComponent<LuminarClimbable>().ladder = true;
        Rubble(new Vector3(23.5f, pit, 120f), 1.6f, 12, 17);
        Rubble(new Vector3(34f, pit, 128f), 2.5f, 8, 19);
        Rubble(new Vector3(15f, pit, 134f), 2.0f, 8, 23);
        var rocks = new[] { new Rect(8f, 100.5f, 18f, 6.5f), new Rect(37f, 100.5f, 11f, 5.5f), new Rect(20f, 136f, 9.6f, 4f) };
        Vector3 J1 = new Vector3(32f, -15f, 105.2f), J2 = new Vector3(40f, -18f, 119f), J3 = new Vector3(40f, -17f, 134.5f);
        Vector3[] E0 = { new Vector3(21f, -10f, 103.6f), new Vector3(24f, -10f, 103.6f), new Vector3(26f, -10f, 103.6f), new Vector3(29.5f, -12.5f, 104f), J1 };
        Vector3[] E1 = { new Vector3(36f, -16.5f, 109f), new Vector3(39f, -17.5f, 114f), J2 };
        Vector3[] E2 = { new Vector3(43f, -18f, 124f), new Vector3(43f, -17.5f, 130f), J3 };
        Vector3[] Siding(float z) => new[] { new Vector3(12.5f, -10f, z), new Vector3(16.5f, -10f, z) };
        Vector3[] Cat(params Vector3[][] parts) { var l = new List<Vector3>(); foreach (var p in parts) l.AddRange(p); return l.ToArray(); }
        var routes = new Dictionary<string, List<Vector3>> {
            { "pick", CartLine(Cat(Siding(101.3f), E0, new[] { new Vector3(31f, -17f, 110f), new Vector3(28f, -19.5f, 115f), new Vector3(24f, -21.4f, 118f) })) },
            { "bell", CartLine(Cat(Siding(102.9f), E0, E1, new[] { new Vector3(37f, -18f, 125f), new Vector3(30f, -17f, 129f), new Vector3(22f, -15.5f, 129.5f), new Vector3(15f, -13.5f, 126f),
                                                                   new Vector3(11f, -12f, 119f), new Vector3(9.6f, -10.6f, 112f), new Vector3(9.6f, -10f, 108.5f), new Vector3(9.6f, -10f, 105.8f) })) },
            { "hammer", CartLine(Cat(Siding(104.5f), E0, E1, E2, new[] { new Vector3(35f, -16f, 137f), new Vector3(31f, -14.6f, 137.6f), new Vector3(29.4f, -14f, 137.6f), new Vector3(25f, -14f, 137.6f) })) },
            { "lamp", CartLine(Cat(Siding(106.1f), E0, E1, E2, new[] { new Vector3(44f, -16f, 136.5f), new Vector3(45.5f, -14.5f, 130f), new Vector3(45.5f, -12.5f, 122f),
                                                                       new Vector3(44.5f, -10.6f, 113f), new Vector3(42f, -10f, 108f), new Vector3(41.5f, -10f, 104.5f) })) },
            { "return", CartLine(new Vector3(39.5f, -10f, 101.8f), new Vector3(37f, -10f, 101.6f), new Vector3(31.5f, -10.8f, 101.5f), new Vector3(26f, -10f, 101.5f), new Vector3(23f, -10f, 101.5f)) },
        };
        var laid = new HashSet<Vector3Int>();
        foreach (var r in routes.Values) LayLine(r, laid, pit, rocks);
        var exits = new Dictionary<string, (Vector3 at, float yaw, bool tip, string[] lines)> {
            { "pick", (new Vector3(22f, pit, 116.2f), 200f, true, new[] { "Down and down the pick line, faster and faster, until the cart hits the stop and tips you onto the spoil heap.", "(A ladder goes back up to the loading platform.)" }) },
            { "bell", (new Vector3(11f, -10f, 104.8f), 90f, false, new[] { "The bell cart rattles all the way round the workings, ringing at every bend… and brings you home to the loading platform." }) },
            { "hammer", (new Vector3(23.6f, -14f, 138.6f), 270f, false, new[] { "The hammer line climbs to a ledge high on the north wall and stops at the buffer. The strongbox ledge.", "(The line doesn't come back. There's a ladder down.)" }) },
            { "lamp", (new Vector3(44f, -10f, 102.4f), 180f, false, new[] { "The lamp cart runs out of the dark and up onto the far landing.", "“Thy word is a lamp unto my feet, and a light unto my path.” (Psalm 119:105)" }) },
            { "return", (new Vector3(22f, -10f, 102.8f), 270f, false, new[] { "The return cart trundles you back across the workings to the loading platform." }) },
        };
        foreach (var kv in routes)
        {
            List<Vector3> r = kv.Value; string mk = kv.Key;
            Transform cartT = OreCart(r[0], Quaternion.LookRotation(r[1] - r[0]).eulerAngles.y, full: false);
            cartT.name = mk == "return" ? "The Return Cart" : $"The {mk} cart";
            foreach (Transform t in cartT) t.gameObject.isStatic = false;
            cartT.gameObject.isStatic = false;
            if (mk != "return")
                foreach (int sd in new[] { -1, 1 })
                {
                    var markPlate = Solid("Painted Mark", cartT, Vector3.zero, new Vector3(0.03f, 0.42f, 0.42f), Quaternion.identity, Glow("Deepcut Mark " + mk, MarkColour[mk], 0.6f));
                    markPlate.transform.localPosition = new Vector3(sd * 0.57f, 0.65f, 0); markPlate.transform.localRotation = Quaternion.identity;
                    markPlate.isStatic = false; Object.DestroyImmediate(markPlate.GetComponent<Collider>());
                }
            var ride = cartT.gameObject.AddComponent<LuminarMineCart>();
            ride.mark = mk == "return" ? "return" : mk; ride.cart = cartT; ride.path = r.ToArray();
            var ex = exits[mk]; ride.exit = ex.at; ride.exitYaw = ex.yaw; ride.tip = ex.tip; ride.arriveLines = ex.lines;
            var useGo = new GameObject("Ride: " + cartT.name); useGo.transform.SetParent(cata, false);
            Vector3 back = (r[0] - r[1]).normalized;
            useGo.transform.position = r[0] + back * 1.1f;
            var up3 = useGo.AddComponent<LuminarUsePoint>();
            up3.action = LuminarUsePoint.ActionKind.Cart; up3.cart = ride; up3.label = mk == "return" ? "the return cart" : $"the cart marked with the {mk}"; up3.reach = 1.3f;
            cPoints.Add(up3);
            if (mk != "return")   // a small board at the head of each siding: the mark, painted big
            {
                Vector3 bp = r[0] + back * 1.9f + Vector3.Cross(Vector3.up, -back) * 0.0f;
                Solid("Siding Post", cata, bp + Vector3.up * 0.6f, new Vector3(0.12f, 1.2f, 0.12f), Quaternion.identity, cWood);
                var sb = Solid("Siding Mark", cata, bp + Vector3.up * 1.3f, new Vector3(0.05f, 0.5f, 0.5f), Quaternion.identity, Glow("Deepcut Mark " + mk, MarkColour[mk], 0.6f));
                Object.DestroyImmediate(sb.GetComponent<Collider>());
            }
        }
        PointsSign(routes["pick"], J1, pit, "pick");
        PointsSign(routes["bell"], J1, pit, "bell", "hammer", "lamp");
        PointsSign(routes["bell"], J2, pit, "bell");
        PointsSign(routes["hammer"], J2, pit, "hammer", "lamp");
        PointsSign(routes["hammer"], J3, pit, "hammer");
        PointsSign(routes["lamp"], J3, pit, "lamp");
        MakeChest("strongbox", LuminarChest.Contents.Gold, new Vector3(21.2f, -14f, 139f), 90f, 100);
        MakeCarryable(cata, new Vector3(28.6f, -14f, 139.4f), "pot", false, clay, cPoints, potion: true);
        Tablet(new Vector3(20.6f, -14f, 137f), 90f, "scratched on the strongbox ledge",
            "Wages went up the hammer line every Sabbath eve and came down by the ladder in a sack. Nobody ever robbed it: you'd have to choose the right cart first.");
        foreach (var lp in new[] { new Vector3(10f, -7.6f, 101.2f), new Vector3(24.5f, -7.6f, 106.4f), new Vector3(46.6f, -7.6f, 101.4f), new Vector3(21f, -11.6f, 139.4f),
                                   new Vector3(9f, -16f, 125f), new Vector3(47.3f, -15f, 120f), new Vector3(28f, -17f, 139.4f) }) MineLamp(lp);
        Fiend(new Vector3(18f, pit, 124f), 45, 5, "Claw (the pit)", other);
        Fiend(new Vector3(30f, pit, 132f), 45, 5, "Claw (the pit)", other);

        CRoom("The Breakthrough", 40f, 90f, 48f, 100f, -10f, 4.5f, skip: "E", gaps: new[] { new Gap('N', 44f, 3f, 3.6f) });
        Rails(new Vector3(44f, -10f, 100.5f), new Vector3(44f, -10f, 95f));
        Rails(new Vector3(44f, -10f, 95f), new Vector3(48.5f, -10f, 95f));
        CB("Breakthrough Wall E", 48f, -10f, 89.5f, 48.5f, -5.5f, 91.5f, cStone); CB("Breakthrough Wall E", 48f, -10f, 98.5f, 48.5f, -5.5f, 100.5f, cStone);
        Rubble(new Vector3(46.5f, -10f, 92f), 1.2f, 7, 5);
        Rubble(new Vector3(46.5f, -10f, 98.4f), 1.0f, 5, 9);
        Tablet(new Vector3(41f, -10f, 99f), 180f, "chalked on a prop, in big shaking letters",
            "BROKE THROUGH. DRESSED STONE. SHELVES. THE DEAD.", "God forgive us, we were only after the iron.");
        MineLamp(new Vector3(41f, -6.2f, 91f));

        // ================= THE SMITHS' CATACOMBS =================
        UseCrypt();

        // ----- the First Gallery: the smiths' burial slots, plain and square; the miners' rails run in -----
        CRoom("The First Gallery", 48.5f, 92f, 76f, 98f, -10f, 4.5f, skip: "E", gaps: new[] { new Gap('W', 95f, 3.6f, 3.6f) });
        // the breach: the dressed wall broken through, raw rock round its edges
        for (int i = 0; i < 18; i++)   // the edges of the hole: broken ashlar and raw rock, ragged, jutting into the opening
        {
            float u = i / 17f, j = Mathf.Sin(i * 2.7f) * 0.18f, sz = 0.45f + 0.25f * Mathf.Abs(Mathf.Sin(i * 1.3f));
            Vector3 at = i < 6 ? new Vector3(48.25f, -9.7f + i * 0.62f, 93.15f + j)                    // up the south side
                       : i < 12 ? new Vector3(48.25f, -6.35f + j, 93.3f + (i - 6) * 0.68f)           // across the top
                       : new Vector3(48.25f, -6.6f - (i - 12) * 0.62f, 96.85f + j);                   // down the north side
            Solid("Broken Edge", cata, at, new Vector3(0.7f, sz, sz), Quaternion.Euler(i * 31f, i * 47f, i * 13f), i % 3 == 0 ? kStone : mRock, cWall);
        }
        for (int m = 0; m < 4; m++)
        {
            float x0 = 49.5f + m * 6.6f;
            Loculi("Burial Slot", new Vector3(x0, 0, 92.02f), Vector3.right, Vector3.forward, 3, -10f, 2);
            Loculi("Burial Slot", new Vector3(x0, 0, 97.98f), Vector3.right, Vector3.back, 3, -10f, 2);
            Pilaster(x0 + 5.4f, 92f, -10f, 4.5f, Vector3.forward); Pilaster(x0 + 5.4f, 98f, -10f, 4.5f, Vector3.back);
        }
        Rails(new Vector3(48.5f, -10f, 95f), new Vector3(66f, -10f, 95f));
        CB("Rail Stop", 66f, -10f, 94.2f, 66.3f, -9.4f, 95.8f, cWood);
        OreCart(new Vector3(64f, -10f, 95f), 90f, full: false);
        // the smiths' graves in the floor, beside the rails: Tubalcain's (Old Jabal's errand), and two to read
        FloorGrave(new Vector3(58f, -10f, 93.4f), 90f, "Tubalcain", "TUBALCAIN, WHO STRUCK TRUE.");
        FloorGrave(new Vector3(52f, -10f, 96.6f), 90f, "Mehujael", "MEHUJAEL, WHO KEPT THE BELLOWS. HE WAS NEVER LATE.");
        FloorGrave(new Vector3(70f, -10f, 93.4f), 90f, "Hadoram", "HADORAM, WHO MADE NAILS. TEN THOUSAND OF THEM, AND NOT ONE CROOKED.");
        var little = new GameObject("The Little Anvil").transform; little.SetParent(cata, false);
        var la = Solid("Little Anvil", little, new Vector3(58.9f, -9.86f, 93.4f), new Vector3(0.16f, 0.14f, 0.32f), Quaternion.Euler(0, 10, 0), cIron); Object.DestroyImmediate(la.GetComponent<Collider>());
        var lb = Solid("Little Anvil Base", little, new Vector3(58.9f, -9.95f, 93.4f), new Vector3(0.12f, 0.1f, 0.14f), Quaternion.Euler(0, 10, 0), cIron); Object.DestroyImmediate(lb.GetComponent<Collider>());
        var jabal = new GameObject("Errand: Tubalcain's grave"); jabal.transform.SetParent(cata, false); jabal.transform.position = new Vector3(58f, -10f, 94.9f);
        var jp = jabal.AddComponent<LuminarUsePoint>();
        jp.action = LuminarUsePoint.ActionKind.Errand; jp.errand = "q1a"; jp.verb = "Kneel at"; jp.label = "the smith's grave by the rails"; jp.reach = 1.8f;
        cPoints.Add(jp);
        var jspot = jabal.AddComponent<LuminarErrandSpot>(); jspot.errand = "q1a"; jspot.hideWhenFound = new[] { little.gameObject };
        Tablet(new Vector3(50f, -10f, 97.4f), 180f, "a plain stone over the breach",
            "Here lie the smiths of Ironhold, who kept the fires and kept the faith.", "“Iron sharpeneth iron; so a man sharpeneth the countenance of his friend.” (Proverbs 27:17)");
        foreach (float x in new[] { 51.9f, 65.1f }) { Sconce(new Vector3(x, -7.4f, 92.3f), 0f); Sconce(new Vector3(x + 6.6f, -7.4f, 97.7f), 180f); }
        Fiend(new Vector3(72f, -10f, 96f), 45, 5, "Claw (first gallery)", other);

        // ----- the Hall of the Smiths: 24 x 24, square pillars in two plain colonnades -----
        CRoom("The Hall of the Smiths", 76.5f, 83f, 100.5f, 107f, -10f, 9f, gaps: new[] {
            new Gap('W', 95f, 3.6f, 3.6f), new Gap('E', 95f, 3f, 3.6f),
            new Gap('N', 82f, 3f, 4f), new Gap('N', 95f, 3f, 3.6f), new Gap('S', 88f, 2.6f, 3.4f) });
        foreach (float x in new[] { 80.5f, 84.5f, 91.5f, 96.5f }) SmithPillar(x, 89f, -10f, 9f);
        foreach (float x in new[] { 79.5f, 86.5f, 91f, 98f }) SmithPillar(x, 101f, -10f, 9f);
        CB("Plain Dais", 85f, -10f, 103.5f, 91f, -9.7f, 106.6f, kDark);
        Tablet(new Vector3(88f, -9.7f, 105.6f), 180f, "the smiths' rule, cut square and deep",
            "WORK. WORSHIP. WASTE NOTHING.", "“Whatsoever thy hand findeth to do, do it with thy might.” (Ecclesiastes 9:10)");
        Book(new Vector3(77.4f, -10f, 98.6f), 90f, "a brother's notes: the doctrine General Miriam kept",
            "General Miriam will ask you what you know. She will not ask it kindly, and she will not ask it twice. Read, then.",
            "God's aseity (from the Latin a se, “of Himself”) means He is entirely self-sufficient: the uncaused cause, who depends on nothing for His existence or His perfection.",
            "He is I AM THAT I AM (Exodus 3:14). Everything else exists because He wills it. He exists because He is.",
            "Learn it; do not merely memorise it.");
        foreach (var (x, z) in new[] { (78f, 84.5f), (99f, 84.5f), (78f, 105.5f), (99f, 105.5f) })
            MakeBrazier(cata, new Vector3(x, -10f, z), true, 0f, "a smith's brazier", cPoints);
        Fiend(new Vector3(82f, -10f, 92f), 50, 5, "Claw (hall)", hallDemons);
        Fiend(new Vector3(94f, -10f, 92f), 50, 5, "Claw (hall)", hallDemons);
        Fiend(new Vector3(83f, -10f, 98f), 50, 5, "Claw (hall)", hallDemons);
        Fiend(new Vector3(95f, -10f, 98f), 55, 5, "Claw (hall)", hallDemons);
        var hallClear = new GameObject("Hall Demons (clear)").AddComponent<LuminarRoomClear>();
        hallClear.transform.SetParent(cata, false);
        hallClear.dungeon = Cata; hallClear.id = "hall"; hallClear.claws = hallDemons.ToArray();
        hallClear.message = "The hall falls quiet. In the east wall, the stone over the smelting gallery grinds down.";
        SlideDoor("The Smelting Gallery Door", new Vector3(100.75f, -10f, 95f), false, 3f, 3.6f, "", hallClear);
        MakeCarryable(cata, new Vector3(77.2f, -10f, 83.8f), "pot", false, clay, cPoints, gold: 10);
        MakeCarryable(cata, new Vector3(99.8f, -10f, 106.2f), "pot", false, clay, cPoints, potion: true);
        var hallLight = new GameObject("Hall Glow").AddComponent<Light>();
        hallLight.transform.SetParent(cata, false); hallLight.transform.position = new Vector3(88.5f, -2.5f, 95f);
        hallLight.type = LightType.Point; hallLight.range = 24f; hallLight.intensity = 0.7f; hallLight.color = new Color(1f, 0.7f, 0.45f);

        // ----- the Forge Hall: cold furnaces; two winches; the portcullis over the key vault -----
        CRoom("The Forge Hall", 86f, 107.5f, 104f, 123.5f, -10f, 8f, skip: "S", gaps: new[] { new Gap('N', 95f, 3f, 3.6f), new Gap('E', 113f, 2.6f, 3f) });
        CB("Forge Hall Wall S (past the hall)", 100.5f, -10f, 107f, 104.5f, -2f, 107.5f, kStone);
        Furnace(86f, 107.6f, 89.6f, 111f, -10f, -2f, Vector3.right);
        Furnace(100.4f, 107.6f, 104f, 111f, -10f, -2f, Vector3.left);
        SmithAnvil(new Vector3(92f, -10f, 115f), 0f); SmithAnvil(new Vector3(98f, -10f, 115f), 0f);
        // the winches, fourteen metres apart; Tubal at the far one once he's free
        var winchGo = new GameObject("The Two Winches"); winchGo.transform.SetParent(cata, false); winchGo.transform.position = new Vector3(95f, -10f, 121f);
        var winch = winchGo.AddComponent<LuminarWinch>();
        winch.dungeon = Cata; winch.id = "winch"; winch.helperFlag = Cata + ":helper";
        winch.alone = new[] { "You set your shoulder to the crank. The drum turns a quarter, and the chain to the portcullis goes taut… and the other drum, fourteen metres off, doesn't move. The gate won't come up on one chain.",
                              "The winches stand too far apart for one pair of hands." };
        winch.together = new[] { "“Ready, knight? On three. Three knocks, like in the cage.”", "One. Two. Three.", "Two cranks, two chains, two pairs of hands, and the portcullis groans up into the vault.", "“Bear ye one another's burdens.” (Galatians 6:2)" };
        var drums = new List<Transform>();
        foreach (var (x, side) in new[] { (88.5f, "west"), (101.5f, "east") })
        {
            CB("Winch Post", x - 1.1f, -10f, 120.6f, x - 0.8f, -8.4f, 121.4f, cWood); CB("Winch Post", x + 0.8f, -10f, 120.6f, x + 1.1f, -8.4f, 121.4f, cWood);
            var drum = new GameObject("Winch Drum").transform; drum.SetParent(cata, false); drum.position = new Vector3(x, -8.9f, 121f);
            var dr = Solid("Drum", drum, drum.position, new Vector3(1.6f, 0.6f, 0.6f), Quaternion.identity, cWood); dr.isStatic = false; Object.DestroyImmediate(dr.GetComponent<Collider>());
            var crank = Solid("Crank", drum, drum.position + new Vector3(1.2f, 0, -0.2f), new Vector3(0.08f, 0.6f, 0.08f), Quaternion.identity, cIron); crank.isStatic = false; Object.DestroyImmediate(crank.GetComponent<Collider>());
            drums.Add(drum);
            var chain = Solid("Chain", cata, new Vector3(x, -5.55f, 121.3f), new Vector3(0.08f, 6.7f, 0.08f), Quaternion.identity, cIron); Object.DestroyImmediate(chain.GetComponent<Collider>());
            var run = Solid("Chain (along the roof)", cata, new Vector3((x + 95f) / 2f, -2.3f, 122.4f), new Vector3(Mathf.Abs(95f - x), 0.08f, 0.08f), Quaternion.Euler(0, 0, 0), cIron); Object.DestroyImmediate(run.GetComponent<Collider>());
            var wp = new GameObject("Winch (" + side + ")"); wp.transform.SetParent(cata, false); wp.transform.position = new Vector3(x, -10f, 119.6f);
            var up2 = wp.AddComponent<LuminarUsePoint>(); up2.action = LuminarUsePoint.ActionKind.Winch; up2.winch = winch; up2.label = "the " + side + " winch"; up2.reach = 1.9f;
            cPoints.Add(up2);
        }
        winch.drums = drums.ToArray();
        var helperAtWinch = new GameObject("Brother Tubal (at the east winch, once free)").transform; helperAtWinch.SetParent(cata, false);
        helperAtWinch.gameObject.AddComponent<LuminarFlagShow>().flag = Cata + ":helper";
        GameObject tubalW = Npc("Brother Tubal", new Vector3(103.3f, -10f, 119.9f), null, 0.95f, "elder");
        tubalW.transform.SetParent(helperAtWinch, true); tubalW.transform.rotation = Quaternion.Euler(0, -60f, 0);
        var tw = new GameObject("Talk"); tw.transform.SetParent(tubalW.transform, false);
        var twp = tw.AddComponent<LuminarUsePoint>(); twp.action = LuminarUsePoint.ActionKind.Talk; twp.label = "Brother Tubal"; twp.reach = 2.2f;
        twp.lines = new[] { "I've the east drum, knight. Take the west one and we'll turn together." };
        twp.errand = "q1c";   // his errand, asked right here: the wick-cutter he hid in the cage room, fifty paces back
        cPoints.Add(twp);
        // the portcullis, and the vault behind it
        var port = new GameObject("The Portcullis").transform; port.SetParent(cata, false);
        for (float px = -1.35f; px <= 1.36f; px += 0.3f) { var pb = Solid("Portcullis Bar", port, new Vector3(95f + px, -8.2f, 123.75f), new Vector3(0.1f, 3.6f, 0.1f), Quaternion.identity, cIron); pb.isStatic = false; Object.DestroyImmediate(pb.GetComponent<Collider>()); }
        for (float py = -9.6f; py < -6.5f; py += 0.9f) { var pr = Solid("Portcullis Rail", port, new Vector3(95f, py, 123.75f), new Vector3(3f, 0.1f, 0.12f), Quaternion.identity, cIron); pr.isStatic = false; Object.DestroyImmediate(pr.GetComponent<Collider>()); }
        var portBlock = Solid("Portcullis Blocker", port, new Vector3(95f, -8.2f, 123.75f), new Vector3(3f, 3.6f, 0.2f), Quaternion.identity, cStone, cWall);
        portBlock.isStatic = false; portBlock.GetComponent<Renderer>().enabled = false;
        var portLock = new GameObject("The Portcullis (lock)").AddComponent<LuminarLock>();
        portLock.transform.SetParent(cata, false);
        portLock.slide = port; portLock.slideBy = new Vector3(0, 3.7f, 0); portLock.slideSeconds = 2.4f; portLock.switches = new MonoBehaviour[] { winch }; portLock.message = "";
        CRoom("The Key Vault", 92.5f, 124f, 97.5f, 128.5f, -10f, 3.6f, skip: "S");
        MakeChest("vault-greatkey", LuminarChest.Contents.BossKey, new Vector3(95f, -10f, 127.4f), 180f).lines = new[] { "Heavy, black iron, with an anvil cut into its bow.", "It opens the great door at the head of the Hall of the Smiths." };
        Tablet(new Vector3(93.5f, -10f, 125f), 90f, "in the vault behind the portcullis",
            "The General kept the great key here, behind a gate she could never raise alone. The brothers think she meant it as a sermon.");
        Tablet(new Vector3(91.2f, -10f, 122.6f), 180f, "cut between the two winches",
            "“Two are better than one… For if they fall, the one will lift up his fellow: but woe to him that is alone when he falleth; for he hath not another to help him up.” (Ecclesiastes 4:9–10)",
            "(The winches stand too far apart for one pair of hands.)");
        foreach (var (x, z, yaw) in new[] { (86.3f, 116f, 90f), (103.7f, 118f, -90f), (90f, 123.2f, 180f), (100f, 123.2f, 180f) }) Sconce(new Vector3(x, -7.4f, z), yaw);
        Fiend(new Vector3(91f, -10f, 112f), 50, 5, "Claw (forge hall)", other);
        Fiend(new Vector3(99f, -10f, 118f), 50, 5, "Claw (forge hall)", other);

        // ----- the Cart Siding, off the forge hall: the old ore carts, and Enoch (Zillah's errand) -----
        CRoom("The Cart Siding", 104.5f, 110f, 114f, 116f, -10f, 3.6f, skip: "W");
        Rails(new Vector3(104.5f, -10f, 113f), new Vector3(114f, -10f, 113f));
        OreCart(new Vector3(108f, -10f, 113f), 90f); OreCart(new Vector3(110.4f, -10f, 113.3f), 95f, tipped: true); OreCart(new Vector3(112.6f, -10f, 113f), 90f);
        Rubble(new Vector3(110.4f, -10f, 114.6f), 0.8f, 5, 13);
        GameObject enoch = Npc("Enoch the carter", new Vector3(106.2f, -10f, 110.9f), null, 1f, "peasant");
        enoch.transform.SetParent(cata, true); enoch.transform.rotation = Quaternion.Euler(0, 30f, 0);
        enoch.GetComponent<LuminarRig>().pose = LuminarRig.Pose.SitGround;
        var enPoint = new GameObject("Errand: Enoch"); enPoint.transform.SetParent(enoch.transform, false);
        var enp = enPoint.AddComponent<LuminarUsePoint>();
        enp.action = LuminarUsePoint.ActionKind.Errand; enp.errand = "q1b"; enp.verb = "Talk to"; enp.label = "a man sitting by the carts"; enp.reach = 2.2f;
        enp.lines = new[] {
            "(A broad man with a split lip is sitting against the wall, his hands raw.)",
            "“I tried to move it by myself. Three days. I wouldn't come up without it: I'd told everyone I'd bring the iron home.”",
            "“…You're right. It's not worth it. Nothing is, that you do alone. I'll go up. Tell Zillah I'm sorry.”",
            "He goes off down the hall toward the old drift, slowly, one hand on the wall." };
        cPoints.Add(enp);
        var enSpot = new GameObject("Enoch (errand)").AddComponent<LuminarErrandSpot>();
        enSpot.transform.SetParent(cata, false); enSpot.errand = "q1b"; enSpot.hideWhenFound = new[] { enoch };
        Sconce(new Vector3(113.7f, -7.6f, 111f), -90f);

        // ----- the Smelting Gallery: hearths in a row, plain and square; at its end, the cracked wall -----
        CRoom("The Smelting Gallery", 101f, 92f, 135f, 98f, -10f, 6f, skip: "W", gaps: new[] { new Gap('E', 95f, 2.4f, 2.8f) });
        foreach (float x in new[] { 106f, 114f, 122f, 130f })
        {
            CB("Smelting Hearth", x - 1.2f, -10f, 96.2f, x + 1.2f, -8.8f, 98f, kDark);
            CB("Hearth Hood", x - 1.4f, -7.2f, 96.6f, x + 1.4f, -6.6f, 98f, kStone);
            CB("Hearth Flue", x - 0.5f, -6.6f, 97.2f, x + 0.5f, -4f, 98f, kStone);
            var slag = Solid("Slag", cata, new Vector3(x, -8.75f, 97.1f), new Vector3(1.6f, 0.1f, 1.2f), Quaternion.identity, Matte("Deepcut Slag", new Color(0.15f, 0.13f, 0.14f))); Object.DestroyImmediate(slag.GetComponent<Collider>());
            if (x < 130f) Pilaster(x + 4f, 92f, -10f, 6f, Vector3.forward);
        }
        Tablet(new Vector3(122f, -10f, 92.6f), 0f, "a smith's epitaph, in the smelting gallery",
            "He worked the bellows sixty years and never once worked alone. (the brothers of the forge)");
        foreach (float x in new[] { 114f, 130f }) Sconce(new Vector3(x, -7f, 92.3f), 0f);
        Fiend(new Vector3(112f, -10f, 94f), 50, 5, "Claw (smelting gallery)", other);
        Fiend(new Vector3(127f, -10f, 94.5f), 50, 5, "Claw (smelting gallery)", other);
        var cracked = CB("Cracked Wall", 134.95f, -10f, 93.8f, 135.55f, -7.2f, 96.2f, Matte("Deepcut Cracked", new Color(0.46f, 0.44f, 0.42f)));
        cracked.isStatic = false;
        foreach (var (y, z) in new[] { (-8.6f, 94.4f), (-9.2f, 95.6f), (-7.9f, 95.1f) })
        {
            var crack = Solid("Crack", cracked.transform, new Vector3(134.93f, y, z), new Vector3(0.02f, 0.04f, 0.6f), Quaternion.Euler(z * 40f, 0, 0), cDark);
            Object.DestroyImmediate(crack.GetComponent<Collider>());
        }
        ToolGate("smelt-crack", "hammer", "A cracked wall", new Vector3(133.6f, -10f, 95f), new[] { cracked }, new GameObject[0],
            new[] { "Fresh mortar, slapped on thick and cracked right through. Behind it, very faint: three knocks. Then quiet. Then three knocks.", "Something heavy might break it." },
            new[] { "One blow of the Smith's Hammer and the false wall comes down in a heap." });

        // ----- the cage room: Brother Tubal, fifteen years; and the wick-cutter behind the stones (his errand) -----
        CRoom("The Cage Room", 135.5f, 92f, 143f, 98f, -10f, 4f, skip: "W");
        var cageBits = new GameObject("The Cage").transform; cageBits.SetParent(cata, false);
        for (int i = 0; i < 9; i++)
        {
            float t = i * 0.3f;
            foreach (var p in new[] { new Vector3(138.2f + t, -8.7f, 93.2f), new Vector3(138.2f + t, -8.7f, 95.6f), new Vector3(138.2f, -8.7f, 93.2f + t), new Vector3(140.6f, -8.7f, 93.2f + t) })
                Solid("Cage Bar", cageBits, p, new Vector3(0.06f, 2.6f, 0.06f), Quaternion.identity, cIron);
        }
        CB("Cage Roof", 138.1f, -7.4f, 93.1f, 140.7f, -7.3f, 95.7f, cIron);
        var inCage = new GameObject("Brother Tubal (in the cage, until free)").transform; inCage.SetParent(cata, false);
        var show = inCage.gameObject.AddComponent<LuminarFlagShow>(); show.flag = Cata + ":helper"; show.invert = true;
        GameObject tubal = Npc("Brother Tubal", new Vector3(139.4f, -10f, 94.4f), null, 0.95f, "elder");
        tubal.transform.SetParent(inCage, true); tubal.transform.rotation = Quaternion.Euler(0, -90f, 0);
        tubal.GetComponent<LuminarRig>().pose = LuminarRig.Pose.SitGround;
        var free = new GameObject("Free Brother Tubal"); free.transform.SetParent(inCage, false); free.transform.position = new Vector3(137.4f, -10f, 94.4f);
        var fp = free.AddComponent<LuminarUsePoint>();
        fp.action = LuminarUsePoint.ActionKind.Talk; fp.label = "the man in the cage"; fp.speaker = "Brother Tubal"; fp.verb = "Break the lock for"; fp.reach = 2.2f; fp.setFlag = Cata + ":helper";
        fp.lines = new[] {
            "(A man in a smith's leather apron sits in an iron cage, his knuckles raw. He knocks three times on the bars, then looks up.)",
            "“A knight. A real one. Fifteen years I've counted, and you're the first thing through that wall that wasn't the dark.”",
            "(You strike the lock with the Smith's Hammer, and it falls in two.)",
            "“I'm Tubal. I kept the forge-lamps in the chapel. I came down for oil the night it came, and it walled me in here to hear me knock.”",
            "“The portcullis in the forge hall? I know it. Two winches, and the General would never let anyone take the other. I'll take it. Go on ahead: I'll be at the far drum.”",
            "“Two are better than one.” (Ecclesiastes 4:9) I've had fifteen years to learn that one by heart." };
        cPoints.Add(fp);
        var tally = Solid("Tally Marks", cata, new Vector3(142.95f, -8.6f, 95.6f), new Vector3(0.02f, 1.2f, 2.6f), Quaternion.identity, Matte("Deepcut Scratches", new Color(0.55f, 0.53f, 0.5f)));
        Object.DestroyImmediate(tally.GetComponent<Collider>());
        Tablet(new Vector3(142.6f, -10f, 97.2f), -90f, "the back wall, scratched all over",
            "Marks in threes, thousands of them, wall to wall. Fifteen years of mornings.", "Over them, once, bigger: “Thy word is a lamp unto my feet.”");
        Solid("Loose Stone", cata, new Vector3(142.78f, -9.8f, 92.7f), new Vector3(0.32f, 0.4f, 0.55f), Quaternion.identity, Matte("Cata Loose Stone", new Color(0.55f, 0.53f, 0.50f)));
        var cutter = Solid("Wick-cutter", cata, new Vector3(142.5f, -9.95f, 93.2f), new Vector3(0.06f, 0.03f, 0.22f), Quaternion.Euler(0, 30, 0), cIron);
        Object.DestroyImmediate(cutter.GetComponent<Collider>());
        var wick = new GameObject("Errand: the wick-cutter"); wick.transform.SetParent(cata, false); wick.transform.position = new Vector3(141.6f, -10f, 93.2f);
        var wkp = wick.AddComponent<LuminarUsePoint>();
        wkp.action = LuminarUsePoint.ActionKind.Errand; wkp.errand = "q1c"; wkp.verb = "Look behind"; wkp.label = "a loose stone"; wkp.reach = 1.6f;
        cPoints.Add(wkp);
        var wspot = wick.AddComponent<LuminarErrandSpot>(); wspot.errand = "q1c"; wspot.hideWhenFound = new[] { cutter };
        Sconce(new Vector3(135.9f, -7.6f, 97.5f), 90f);

        // ----- south (locked): the Iron Stair, down to the Warden's Deep -----
        MakeKeyDoor("iron-stair", false, new Vector3(88f, -10f, 82.75f), true, 2.6f, 3.4f, new Vector3(0, 0, 1.3f));
        CRoom("The Iron Stair", 86.5f, 70f, 89.5f, 82.5f, -14f, 8f, skip: "N", floor: false, gaps: new[] { new Gap('S', 88f, 3f, 3.6f) });
        StairsZ("Iron Steps", 86.5f, 89.5f, 82.5f, 74f, -10f, -14f, -14.4f);
        CB("Iron Stair Foot", 86.5f, -14.4f, 70f, 89.5f, -14f, 74f, cFloor);
        Book(new Vector3(87f, -14f, 72.4f), 90f, "a brother's notes: how General Miriam fell",
            "General Miriam of Ironhold forged her own armour and would take no gift she had not earned. She prayed as a soldier reports: stating her position, requesting nothing.",
            "The Iron Wraith did not break her guard. It simply stood, and let her swing, and waited for the end of a strength that had never come from anywhere but herself.");
        Sconce(new Vector3(89.2f, -11.2f, 78f), -90f);

        CRoom("The Warden's Deep", 80f, 56f, 96f, 69.5f, -14f, 8f, skip: "N", gaps: new[] { new Gap('S', 88f, 2.6f, 3.5f) });
        CB("Warden's Deep Wall N (W)", 79.5f, -14f, 69.5f, 86.5f, -6f, 70f, cStone);
        CB("Warden's Deep Wall N (E)", 89.5f, -14f, 69.5f, 96.5f, -6f, 70f, cStone);
        foreach (float x in new[] { 84f, 92f }) foreach (float z in new[] { 60.5f, 65.5f }) SmithPillar(x, z, -14f, 8f);
        var warden = MakeClaw(new Vector3(88f, -14f, 62f), 190, 8, "The Iron Warden");
        warden.transform.SetParent(cata, true);
        warden.transform.localScale = Vector3.one * 1.7f;
        other.Add(warden);
        var gate = new GameObject("Warden Gate").transform; gate.SetParent(cata, false);
        for (float gx = -1.3f; gx <= 1.31f; gx += 0.26f) Solid("Gate Bar", gate, new Vector3(88f + gx, -12.2f, 69.75f), new Vector3(0.08f, 3.6f, 0.08f), Quaternion.identity, cIron);
        var gateBlock = Solid("Gate Blocker", gate, new Vector3(88f, -12.2f, 69.75f), new Vector3(3f, 3.6f, 0.12f), Quaternion.identity, cStone, cWall);
        gateBlock.GetComponent<Renderer>().enabled = false;
        var arena = new GameObject("Warden Fight").AddComponent<LuminarArena>();
        arena.transform.SetParent(cata, false); arena.transform.position = new Vector3(88f, -14f, 62.75f);
        arena.dungeon = Cata; arena.id = "warden"; arena.size = new Vector3(16f, 8f, 13.5f); arena.foes = new[] { warden }; arena.gates = new[] { gate.gameObject };
        arena.startMessage = "The Iron Warden: a brute in slag and iron. Its blows come down after a long heave: roll clear, or guard as they land, and strike while it reels.";
        arena.endMessage = "The Iron Warden falls. The bars lift, and in the south wall a stone grinds down over the way to the tomb.";
        SlideDoor("The Tomb Door", new Vector3(88f, -14f, 55.75f), true, 2.6f, 3.5f, "", arena);
        foreach (var (x, z, yaw) in new[] { (80.3f, 59f, 90f), (80.3f, 66f, 90f), (95.7f, 59f, -90f), (95.7f, 66f, -90f) }) Sconce(new Vector3(x, -11.2f, z), yaw);

        // ----- General Miriam's tomb: square, plain, deep; her hammer in the dust -----
        CRoom("General Miriam's Tomb", 82f, 45f, 94f, 55.5f, -14f, 9f, skip: "N");
        CB("Tomb Wall N (above the Deep's roof)", 81.5f, -6f, 55.5f, 94.5f, -4.6f, 56f, cStone);
        foreach (float x in new[] { 84f, 92f }) SmithPillar(x, 47f, -14f, 9f);
        CB("Tomb Dais", 85f, -14f, 46f, 91f, -13.7f, 52f, kDark);
        Sarcophagus(new Vector3(88f, -13.7f, 49f), 0f, open: true);
        var hammerInDust = new GameObject("The Hammer in the Dust").transform; hammerInDust.SetParent(cata, false);
        var hh = Solid("Hammer Haft", hammerInDust, new Vector3(87.2f, -13.64f, 51.2f), new Vector3(0.06f, 0.06f, 0.7f), Quaternion.Euler(0, 25, 0), cWood); Object.DestroyImmediate(hh.GetComponent<Collider>());
        var hd = Solid("Hammer Head", hammerInDust, new Vector3(87.05f, -13.62f, 50.88f), new Vector3(0.36f, 0.16f, 0.16f), Quaternion.Euler(0, 25, 0), cIron); Object.DestroyImmediate(hd.GetComponent<Collider>());
        Sconce(new Vector3(82.3f, -11f, 51f), 90f); Sconce(new Vector3(93.7f, -11f, 51f), -90f);
        var ghostRoot = new GameObject("General Miriam (in light)");
        ghostRoot.transform.SetParent(cata, false);
        ghostRoot.transform.SetPositionAndRotation(new Vector3(88f, -13.7f, 46.8f), Quaternion.identity);
        Material glow = Glow("Cata Ghost Light", new Color(0.70f, 0.82f, 1f), 1.6f);
        BuildHuman(ghostRoot.transform, new HumanLook { skin = glow, hair = glow, top = glow, top2 = glow, legs = glow, boots = glow, belt = glow, dark = Glow("Cata Ghost Eyes", new Color(1f, 1f, 1f), 3f), bun = true });
        var ghostLight = new GameObject("Ghost Light").AddComponent<Light>();
        ghostLight.transform.SetParent(ghostRoot.transform, false); ghostLight.transform.localPosition = new Vector3(0, 1.4f, 0.4f);
        ghostLight.type = LightType.Point; ghostLight.range = 9f; ghostLight.intensity = 2.5f; ghostLight.color = new Color(0.75f, 0.85f, 1f);
        var tombGo = new GameObject("The Tomb"); tombGo.transform.SetParent(cata, false); tombGo.transform.position = new Vector3(88f, -14f, 52.6f);
        var tomb = tombGo.AddComponent<LuminarTomb>();
        tomb.dungeon = Cata; tomb.general = "General Miriam"; tomb.tool = "hammer"; tomb.place = "the Deepcut under Ironhold"; tomb.cleanFlag = "chapel:1";
        tomb.ghost = ghostRoot; tomb.relicInDust = hammerInDust.gameObject;
        tomb.open = new[] { "The tomb lies open, the lid shoved aside, and it is empty. Only a smith's hammer lies in the dust where she was laid.", "You kneel. And the tomb fills with a light that does not come from the forges." };
        tomb.vision = new[] {
            "Do not be afraid. I am not a ghost, knight. I am dead, and my body is not here.",
            "I fell fifteen years ago, when the shadow took Ironhold. Within the month it dragged me out of this tomb and up into the nave, and hung me there in chains: the woman who never needed anyone, hung up for the town to see. But the dead are not lost to God. He lets you see me now, as He sees me.",
            "I forged my own armour. I would take no gift I had not earned. I prayed the way a soldier reports: my position, my strength, nothing asked. And when the Wraith came it did not break my guard. It only waited for the end of a strength that had never come from anywhere but me.",
            "My strength was never the question. The question is where strength comes from. Before you go up, answer the lie I believed." };
        tomb.question = "The lie the shadow told me was: “God has need of us. Withhold your service and you diminish Him.” Which word answers it?";
        tomb.answers = new[] { "“Neither is worshipped with men's hands, as though he needed any thing.” (Acts 17:25)", "“Seek ye first the kingdom of God, and his righteousness.” (Matthew 6:33)",
                               "“Trust in the LORD with all thine heart; and lean not unto thine own understanding.” (Proverbs 3:5)", "“I can do all things through Christ which strengtheneth me.” (Philippians 4:13)" };
        tomb.right = 0;
        tomb.wrong = new[] { "That is a true word, and a good one. But it does not answer the lie. Think again, knight: does He need anything from us?" };
        tomb.give = new[] {
            "Yes. He is not served by our hands as though He needed anything; He gives to all life, and breath, and all things. Everything I had, I had from Him.",
            "Then take my hammer, as a gift this time, not a wage. I forged it, and thought I had made myself strong. Let it break what you cannot move, and do not mistake it for the strength.",
            "At the far end of the smelting gallery the shadow walled a man in, behind cracked stone. He came down to keep the forge-lamp lit and never went home. Break the wall. Free him.",
            "The portcullis in the forge hall has two winches, too far apart for one pair of hands. You will need him. “Bear ye one another's burdens.” (Galatians 6:2)" };
        tomb.again = new[] { "Go up, knight. Break the cracked stone at the end of the smelting gallery: the man the shadow caged is behind it.",
            "Free him. Then the two winches in the forge hall, the great key, the great door, and the nave, where my body hangs.",
            "You cannot raise that gate alone. Neither could I. That was the whole of my trouble." };
        tomb.clean = new[] { "Still empty, and now it always will be. The smiths have laid a new-forged nail in it, the way they mark a grave they are glad of.",
            "“He is not here: for he is risen.” (Matthew 28:6) The General keeps the gate of Ironhold again, and lets others help her hold it." };
        tomb.journal = "Deep in the Deepcut under Ironhold I found General Miriam's tomb empty: the shadow has her body chained in the nave. The Lord gave me a vision of her. The lie that undid her was that God has need of us; the answer is Acts 17:25: He is not served by men's hands as though He needed anything. She gave me her hammer, the Smith's Hammer, and told me I would not raise the gate alone.";
        tomb.toast = "The Smith's Hammer is yours. Cracked stone gives way to it.";
        var kneel = tombGo.AddComponent<LuminarUsePoint>();
        kneel.action = LuminarUsePoint.ActionKind.Kneel; kneel.label = "the General's tomb"; kneel.tomb = tomb; kneel.reach = 2.2f;
        cPoints.Add(kneel);
        Tablet(new Vector3(83f, -14f, 54.4f), 90f, "the brothers' last entry, cut deep",
            "Fifteen years ago the shadow came, and the General fell with Ironhold. She would not let us help her hold the gate. We laid her here, in the armour she forged.",
            "Within the month her tomb stood open and empty. Her hammer lay where they had thrown it down. The thing would not touch it.");
        MakeChest("tomb-gold", LuminarChest.Contents.Gold, new Vector3(93f, -14f, 50.5f), -90f, 80);

        // ----- the great door: the Brothers' Stair up to their resting room, and the stair to the nave -----
        MakeKeyDoor("great", true, new Vector3(82f, -10f, 107.25f), true, 3f, 4f, new Vector3(0, 0, -1.4f));
        CRoom("The Brothers' Stair", 80.5f, 107.5f, 83.5f, 117f, -10f, 8f, skip: "S", floor: false, gaps: new[] { new Gap('N', 82f, 2.4f, 3f, 4f) });
        StairsZ("Brothers' Steps", 80.5f, 83.5f, 107.5f, 115f, -10f, -6f, -10.4f);
        CB("Brothers' Stair Head", 80.5f, -10.4f, 115f, 83.5f, -6f, 117f, cFloor);
        CRoom("The Brothers' Rest", 78f, 117.5f, 86f, 124f, -6f, 4f, skip: "S");
        CB("Rest Wall S (W)", 77.5f, -6f, 117f, 80.5f, -2f, 117.5f, cStone);
        CB("Rest Wall S (E)", 83.5f, -6f, 117f, 86.5f, -2f, 117.5f, cStone);
        MakeBrazier(cata, new Vector3(79.2f, -6f, 122.8f), true, 0f, "the brothers' fire", cPoints);
        CB("Bench Seat", 83f, -5.58f, 122.9f, 85.4f, -5.5f, 123.4f, cWood);
        foreach (float x in new[] { 83.2f, 85.2f }) CB("Bench Leg", x - 0.05f, -6f, 123f, x + 0.05f, -5.58f, 123.3f, cWood);
        var restGo = new GameObject("Rest Here"); restGo.transform.SetParent(cata, false); restGo.transform.position = new Vector3(80f, -6f, 121.5f);
        var rest = restGo.AddComponent<LuminarUsePoint>();
        rest.action = LuminarUsePoint.ActionKind.Rest; rest.label = "the brothers' fire"; rest.reach = 2f;
        rest.lines = new[] { "You sit by the brothers' fire a while. The warmth gets into your bones.", "Above you, through the stone, something heavy shifts its weight and waits." };
        cPoints.Add(rest);
        Book(new Vector3(84.9f, -6f, 119.4f), -90f, "a brother's notes: of the guardian of this place",
            "They set down here what was learned of the Iron Wraith, at the cost you would expect.",
            "The charge: it lowers itself and charges, and cannot turn once committed. Break sideways at the last moment.",
            "The slam: it rears up and slams the ground, throwing a ring outward. Put distance between you before it lands.",
            "The volley: it looses bolts straight down its facing. Step out of the line; do not back away along it.",
            "In all of it: read the tell, not the blow. Strike after it has committed, never before.");
        var nave = new GameObject("Up to the Nave"); nave.transform.SetParent(cata, false); nave.transform.position = new Vector3(82f, -6f, 123.4f);
        var navePoint = nave.AddComponent<LuminarUsePoint>();
        navePoint.action = LuminarUsePoint.ActionKind.Enter; navePoint.label = "the stair to the nave"; navePoint.reach = 2f;
        navePoint.scene = "IronholdSanctum";   // menu 11 builds it
        var naveFoot = new GameObject("Nave Stair Foot"); naveFoot.transform.SetParent(cata, false);   // where you come back down to
        naveFoot.transform.position = new Vector3(82f, -5.95f, 121.6f); naveFoot.transform.rotation = Quaternion.Euler(0, 180f, 0);
        cPoints.Add(navePoint);
        CB("Nave Stair (going up)", 81f, -6f, 124f, 83f, -4.5f, 124.5f, cFloor, false);

        // ===== the knight, the save, the map =====
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, -5f));
        var allClaws = new List<LuminarClaw>(hallDemons); allClaws.AddRange(other);
        Wire(knight, allClaws, cWall);
        knight.enemy = null;
        knight.showDebugHud = false;
        var interactor = knight.gameObject.AddComponent<LuminarInteractor>();
        interactor.walls = 1 << cWall;
        AddSeats(cata, cPoints);
        interactor.points = cPoints.ToArray();
        knight.interactions = interactor;
        knight.gameObject.AddComponent<LuminarFallGuard>();
        knight.orbit.distance = 4.2f; knight.orbit.pivotHeight = 1.55f; knight.orbit.shoulder = 0.55f;
        new GameObject("Luminar Game (save)").AddComponent<LuminarGame>();
        var map = new GameObject("Dungeon Map (Tab)").AddComponent<LuminarDungeonMap>();
        map.dungeon = Cata; map.title = "The Deepcut"; map.rooms = cRooms.ToArray();
        map.intro = new[] {
            "Warm, still air, and the smell of iron and old coal-smoke. The rails run on ahead of you into the dark.",
            "Ironhold's chapel is bound by the dark. The colliers say the Deepcut broke through into the smiths' old galleries, under the chapel.",
            "Doors here stay open once opened, and halls stay cleared. Look for small keys, and the map. (Tab shows what you've found.)" };
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "The Silence on the Road", questStep: "Find a way through the old workings to the chapel");
        Save(scene, "IronholdDeepcut");
        Cata = "cata0";
        Debug.Log($"[Luminar] The Deepcut: {cRooms.Count} rooms on the map, {cPoints.Count} things to use, {allClaws.Count} demons.");
    }
}
