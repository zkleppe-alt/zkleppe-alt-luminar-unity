using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Menu 8: the Ossuary of the Shepherds, Hearthvale's catacombs, under the chapel. Down from the old shepherds' tomb on the sheep hill.
//
//   GROUND (y 0)    the great hall (24 x 24 m, two storeys), four demons; west wing (burial shelves, the crate and the
//                   plate, a small key behind bars; a passage too dark to enter: the lantern); east wing (a cobweb to burn,
//                   the flooded crypt with the map on its bottom). Under the grand stair's landing, the main doorway: it
//                   opens when the hall's demons are down.
//   UPPER (y 5)     the gallery round the hall; Shepherds' Rest (sarcophagi, the skull-and-crosses niches: a small key);
//                   the Brothers' Lamp (locked: timed braziers, the compass; a cracked wall: the hammer); the Chasm of the
//                   Crook (locked: stepping stones to gold; the great key on a dais only the staff's vault reaches). At the
//                   head of the grand stair, the great doors: the rest room, then the stair to the nave (the sanctum).
//                   A balcony over the entrance, reached by a vault from the gallery; a ring above it: the rope.
//   DEEP (y -2..-6) the winding way down (stairs, a crawl, a gap), the Warden's chamber (it shuts you in), and General
//                   Aiden's tomb: kneel, his ghost, his question, the Shepherd's Staff.
// Sizes follow LuminarMoves (gaps, climbs, vaults). Everything the player changes is kept in the save (cata0:* flags).
public static partial class LuminarSceneBuilder
{
    static string Cata = "cata0";   // the dungeon being built: cata0 the Ossuary, cata1 the Deepcut (its doors, chests and gates keep their state under it)
    static Transform cata;
    static int cWall;
    static Material cStone, cFloor, cDark, cBone, cMoss, cWood, cIron, cGold;
    static List<LuminarUsePoint> cPoints;
    static List<LuminarDungeonMap.Room> cRooms;

    struct Gap { public char side; public float at, w, h, sill; public Gap(char s, float a, float width, float height, float sillY = 0f) { side = s; at = a; w = width; h = height; sill = sillY; } }

    // a box from corner to corner
    static GameObject CB(string name, float x0, float y0, float z0, float x1, float y1, float z1, Material m, bool wall = true)
        => Solid(name, cata, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity, m, wall ? cWall : -1);

    // a run of wall along x (at z0..z1) or along z (at x0..x1), with gaps (doorways; an upper door has a sill). Gaps may
    // stack (a doorway with a higher opening over it): the wall is cut into columns at every gap edge and each column is
    // filled except where a gap covers it.
    static void WallRun(string name, bool alongX, float a0, float a1, float b0, float b1, float y, float h, IEnumerable<Gap> gaps)
    {
        var gs = gaps.ToList();
        var edges = new List<float> { a0, a1 };
        foreach (var g in gs) { edges.Add(Mathf.Clamp(g.at - g.w / 2f, a0, a1)); edges.Add(Mathf.Clamp(g.at + g.w / 2f, a0, a1)); }
        edges = edges.Distinct().OrderBy(e => e).ToList();
        for (int i = 0; i + 1 < edges.Count; i++)
        {
            float s0 = edges[i], s1 = edges[i + 1], mid = (s0 + s1) / 2f;
            if (s1 - s0 < 0.01f) continue;
            var holes = gs.Where(g => mid > g.at - g.w / 2f && mid < g.at + g.w / 2f).Select(g => (lo: y + g.sill, hi: y + g.sill + g.h)).OrderBy(hl => hl.lo).ToList();
            float cur = y;
            foreach (var (lo, hi) in holes) { if (lo > cur + 0.01f) Seg(s0, s1, cur, lo); cur = Mathf.Max(cur, hi); }
            if (y + h > cur + 0.01f) Seg(s0, s1, cur, y + h);
        }
        // a threshold under each doorway at floor level, so there's no slot in the floor where the wall would be
        foreach (var g in gs.Where(g => g.sill < 0.01f))
        {
            float g0 = Mathf.Clamp(g.at - g.w / 2f, a0, a1), g1 = Mathf.Clamp(g.at + g.w / 2f, a0, a1);
            if (alongX) CB(name + " Threshold", g0, y - 0.4f, b0, g1, y, b1, cFloor); else CB(name + " Threshold", b0, y - 0.4f, g0, b1, y, g1, cFloor);
        }
        void Seg(float p0, float p1, float yb, float yt)
        {
            if (alongX) CB(name, p0, yb, b0, p1, yt, b1, cStone); else CB(name, b0, yb, p0, b1, yt, p1, cStone);
        }
    }

    // a room: the interior is x0..x1, z0..z1, floor at y, walls h high outside the interior (0.5 thick); skip sides it shares
    static void CRoom(string name, float x0, float z0, float x1, float z1, float y, float h, string skip = "", bool floor = true, bool ceiling = true, bool onMap = true, params Gap[] gaps)
    {
        const float t = 0.5f;
        if (floor) CB(name + " Floor", x0, y - 0.4f, z0, x1, y, z1, cFloor);
        if (ceiling) CB(name + " Ceiling", x0 - t, y + h, z0 - t, x1 + t, y + h + 0.4f, z1 + t, cDark);
        if (!skip.Contains('S')) WallRun(name + " Wall S", true, x0 - t, x1 + t, z0 - t, z0, y, h, gaps.Where(g => g.side == 'S'));
        if (!skip.Contains('N')) WallRun(name + " Wall N", true, x0 - t, x1 + t, z1, z1 + t, y, h, gaps.Where(g => g.side == 'N'));
        if (!skip.Contains('W')) WallRun(name + " Wall W", false, z0, z1, x0 - t, x0, y, h, gaps.Where(g => g.side == 'W'));
        if (!skip.Contains('E')) WallRun(name + " Wall E", false, z0, z1, x1, x1 + t, y, h, gaps.Where(g => g.side == 'E'));
        cShells.Add(new Shell { name = name, x0 = x0, z0 = z0, x1 = x1, z1 = z1, y = y, h = h, skip = skip, gaps = gaps ?? new Gap[0], ceiling = ceiling });
        if (onMap) cRooms.Add(new LuminarDungeonMap.Room { name = name, min = new Vector2(x0, z0), max = new Vector2(x1, z1), floorY = y });
    }

    // steps along z from (zA, yA) to (zB, yB), each 0.25 m, filled down to base
    static void StairsZ(string name, float x0, float x1, float zA, float zB, float yA, float yB, float baseY)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(yB - yA) / 0.25f));
        float dz = (zB - zA) / n, dy = (yB - yA) / n;
        for (int i = 0; i < n; i++)
        {
            float za = zA + dz * i, zb = zA + dz * (i + 1), top = yA + dy * (i + 1);
            CB(name, x0, baseY, Mathf.Min(za, zb), x1, top, Mathf.Max(za, zb), cFloor);
        }
    }

    static void StairsX(string name, float z0, float z1, float xA, float xB, float yA, float yB, float baseY)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(yB - yA) / 0.25f));
        float dx = (xB - xA) / n, dy = (yB - yA) / n;
        for (int i = 0; i < n; i++)
        {
            float xa = xA + dx * i, xb = xA + dx * (i + 1), top = yA + dy * (i + 1);
            CB(name, Mathf.Min(xa, xb), baseY, z0, Mathf.Max(xa, xb), top, z1, cFloor);
        }
    }

    // ---------- furnishings ----------

    static void Sconce(Vector3 at, float yaw)
    {
        var bracket = Solid("Sconce", cata, at, new Vector3(0.14f, 0.3f, 0.14f), Quaternion.Euler(0, yaw, 0), cIron);
        Object.DestroyImmediate(bracket.GetComponent<Collider>());
        var f = Flame(cata, Vector3.zero, 0.12f, 9f);
        f.transform.position = at + Vector3.up * 0.25f;
    }

    static void Sarcophagus(Vector3 at, float yaw, bool open = false)
    {
        Quaternion r = Quaternion.Euler(0, yaw, 0);
        Solid("Sarcophagus", cata, at + Vector3.up * 0.38f, new Vector3(0.95f, 0.76f, 2.2f), r, cStone, cWall);
        if (!open) Solid("Sarcophagus Lid", cata, at + Vector3.up * 0.84f, new Vector3(1.05f, 0.16f, 2.3f), r, cDark, cWall);
        else Solid("Sarcophagus Lid (pushed aside)", cata, at + r * new Vector3(0.9f, 0.45f, 0.2f), new Vector3(1.05f, 0.16f, 2.3f), r * Quaternion.Euler(0, 0, 70f), cDark, cWall);
    }

    // burial shelves cut into a wall: rows of dark recesses, some with a shrouded shape or bones
    static void Loculi(string name, Vector3 start, Vector3 along, Vector3 outward, int count, float y0, int rows = 3)
    {
        Quaternion r = Quaternion.LookRotation(outward);
        for (int i = 0; i < count; i++)
            for (int row = 0; row < rows; row++)
            {
                Vector3 c = start + along * (i * 1.6f + 0.8f) + Vector3.up * (y0 + 0.55f + row * 0.95f) + outward * 0.02f;
                var hole = Solid(name, cata, c, new Vector3(1.3f, 0.7f, 0.04f), r, cDark);
                Object.DestroyImmediate(hole.GetComponent<Collider>());
                if (Cata == "cata0") { Object.DestroyImmediate(hole); cGraves.Add((c - outward * 0.02f, outward)); continue; }   // (painted: cut into the wall, LuminarSceneBuilder.Ossuary.cs)
                if ((i * 3 + row) % 4 != 1)
                {
                    var shroud = Solid(name + " Shroud", cata, c + outward * 0.05f + Vector3.down * 0.18f, new Vector3(1.1f, 0.26f, 0.06f), r, (i + row) % 3 == 0 ? cBone : Matte("Cata Shroud", new Color(0.62f, 0.58f, 0.50f)));
                    Object.DestroyImmediate(shroud.GetComponent<Collider>());
                }
            }
    }

    static void Bones(Vector3 at)
    {
        for (int i = 0; i < 5; i++)
        {
            var b = Solid("Bone", cata, at + new Vector3(Mathf.Sin(i * 2.4f) * 0.35f, 0.05f + i * 0.02f, Mathf.Cos(i * 1.7f) * 0.3f), new Vector3(0.06f, 0.06f, 0.42f), Quaternion.Euler(0, i * 47f, 0), cBone);
            Object.DestroyImmediate(b.GetComponent<Collider>());
        }
        var skull = Solid("Bone Skull", cata, at + new Vector3(0.1f, 0.11f, 0.05f), new Vector3(0.2f, 0.2f, 0.23f), Quaternion.Euler(0, 30, 0), cBone);
        Object.DestroyImmediate(skull.GetComponent<Collider>());
    }

    static void Tablet(Vector3 at, float yaw, string title, params string[] lines)
    {
        Solid("Tablet", cata, at + Vector3.up * 0.6f, new Vector3(0.9f, 1.2f, 0.25f), Quaternion.Euler(0, yaw, 0), cStone, cWall);
        var go = new GameObject("Tablet: " + title);
        go.transform.SetParent(cata, false);
        go.transform.position = at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, 0.7f);
        var p = go.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Talk; p.verb = "Read"; p.label = title; p.lines = lines; p.reach = 1.8f;
        cPoints.Add(p);
    }

    // a crook cut into the stone at a vault's take-off; before the staff, E reads the hint
    static void CrookMark(Vector3 at, float yaw)
    {
        Quaternion r = Quaternion.Euler(0, yaw, 0);
        var a = Solid("Crook Mark", cata, at + Vector3.up * 0.01f, new Vector3(0.08f, 0.02f, 0.9f), r, cGold); Object.DestroyImmediate(a.GetComponent<Collider>());
        var b = Solid("Crook Mark", cata, at + r * new Vector3(0.15f, 0.01f, 0.45f), new Vector3(0.3f, 0.02f, 0.08f), r, cGold); Object.DestroyImmediate(b.GetComponent<Collider>());
        var c = Solid("Crook Mark", cata, at + r * new Vector3(0.3f, 0.01f, 0.35f), new Vector3(0.08f, 0.02f, 0.25f), r, cGold); Object.DestroyImmediate(c.GetComponent<Collider>());
        var go = new GameObject("Crook Mark (read)");
        go.transform.SetParent(cata, false); go.transform.position = at;
        var p = go.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Talk; p.verb = "Look at"; p.label = "the crook cut in the stone"; p.reach = 1.6f;
        p.lines = new[] { "A shepherd's crook, cut into the edge and worn bright.", "The far side is a long way off. A shepherd with a staff might vault it: sprint, jump, and plant it." };
        cPoints.Add(p);
    }

    static LuminarChest MakeChest(string id, LuminarChest.Contents what, Vector3 at, float yaw, int gold = 20, bool underwater = false)
    {
        var root = new GameObject("Chest (" + id + ")");
        root.transform.SetParent(cata, false);
        root.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        Material wood = Matte("Cata Chest Wood", new Color(0.42f, 0.27f, 0.15f));
        bool great = what == LuminarChest.Contents.BossKey;
        Bit(root.transform, "Chest Body", new Vector3(0, 0.27f, 0), new Vector3(0.9f, 0.54f, 0.6f), great ? Matte("Cata Chest Dark", new Color(0.25f, 0.18f, 0.12f)) : wood);
        foreach (float x in new[] { -0.3f, 0.3f }) Bit(root.transform, "Chest Band", new Vector3(x, 0.28f, 0), new Vector3(0.06f, 0.56f, 0.62f), great ? cGold : cIron);
        var col = root.AddComponent<BoxCollider>(); col.center = new Vector3(0, 0.27f, 0); col.size = new Vector3(0.9f, 0.54f, 0.6f);
        Transform lid = Bone("Chest Lid", root.transform, new Vector3(0, 0.54f, -0.3f));
        Bit(lid, "Lid", new Vector3(0, 0.08f, 0.3f), new Vector3(0.92f, 0.16f, 0.62f), great ? Matte("Cata Chest Dark", new Color(0.25f, 0.18f, 0.12f)) : wood);
        Bit(lid, "Lid Band", new Vector3(0, 0.08f, 0.3f), new Vector3(0.95f, 0.04f, 0.1f), great ? cGold : cIron);
        Bit(lid, "Hasp", new Vector3(0, 0.0f, 0.62f), new Vector3(0.1f, 0.14f, 0.03f), cGold);
        var chest = root.AddComponent<LuminarChest>();
        chest.dungeon = Cata; chest.id = id; chest.contents = what; chest.gold = gold; chest.lid = lid;
        var pt = new GameObject("Open"); pt.transform.SetParent(root.transform, false); pt.transform.localPosition = new Vector3(0, 0, 0.6f);
        var p = pt.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Open; p.label = great ? "the great chest" : "the chest"; p.chest = chest; p.reach = 1.8f; p.underwater = underwater;
        cPoints.Add(p);
        return chest;
    }

    // a door in a doorway (centre at the floor), across x or across z; small-key or great
    static LuminarKeyDoor MakeKeyDoor(string id, bool great, Vector3 floorCentre, bool acrossX, float w, float h, Vector3 approach)
    {
        var root = new GameObject("Key Door (" + id + ")");
        root.transform.SetParent(cata, false); root.transform.position = floorCentre;
        Vector3 size = acrossX ? new Vector3(w, h, 0.3f) : new Vector3(0.3f, h, w);
        var slab = Solid(great ? "Great Doors" : "Locked Door", root.transform, floorCentre + Vector3.up * h / 2f, size, Quaternion.identity, great ? Matte("Cata Great Door", new Color(0.30f, 0.22f, 0.15f)) : Matte("Cata Door", new Color(0.36f, 0.26f, 0.17f)), cWall);
        slab.isStatic = false;
        Vector3 bandSize = acrossX ? new Vector3(w + 0.02f, 0.12f, 0.34f) : new Vector3(0.34f, 0.12f, w + 0.02f);
        foreach (float y in new[] { 0.25f, 0.75f })
        {
            var band = Solid("Door Band", slab.transform, floorCentre + Vector3.up * h * y, bandSize, Quaternion.identity, great ? cGold : cIron);
            band.isStatic = false; Object.DestroyImmediate(band.GetComponent<Collider>());
        }
        var lockPlate = Solid("Lock", slab.transform, floorCentre + Vector3.up * 1.2f + approach.normalized * 0.17f, new Vector3(0.22f, 0.3f, 0.22f), Quaternion.identity, great ? cGold : cIron);
        lockPlate.isStatic = false; Object.DestroyImmediate(lockPlate.GetComponent<Collider>());
        var door = root.AddComponent<LuminarKeyDoor>();
        door.dungeon = Cata; door.id = id; door.boss = great; door.slide = slab.transform; door.slideBy = new Vector3(0, -h - 0.1f, 0);
        var pt = new GameObject("Unlock"); pt.transform.SetParent(root.transform, false); pt.transform.position = floorCentre + approach;
        var p = pt.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Unlock; p.label = great ? "the great doors" : "the door"; p.keyDoor = door; p.reach = 2.2f;
        cPoints.Add(p);
        return door;
    }

    // a stone door that slides down when its lock's switches are all on
    static LuminarLock SlideDoor(string name, Vector3 floorCentre, bool acrossX, float w, float h, string message, params MonoBehaviour[] switches)
    {
        Vector3 size = acrossX ? new Vector3(w, h, 0.4f) : new Vector3(0.4f, h, w);
        var slab = Solid(name, cata, floorCentre + Vector3.up * h / 2f, size, Quaternion.identity, cDark, cWall);
        slab.isStatic = false;
        var lk = new GameObject(name + " (lock)").AddComponent<LuminarLock>();
        lk.transform.SetParent(cata, false);
        lk.slide = slab.transform; lk.slideBy = new Vector3(0, -h - 0.1f, 0); lk.switches = switches; lk.message = message;
        return lk;
    }

    static LuminarToolGate ToolGate(string id, string tool, string title, Vector3 pointAt, GameObject[] blockers, GameObject[] reveal, string[] hint, string[] opened)
    {
        var go = new GameObject("Tool Gate (" + id + ")");
        go.transform.SetParent(cata, false); go.transform.position = pointAt;
        var g = go.AddComponent<LuminarToolGate>();
        g.dungeon = Cata; g.id = id; g.tool = tool; g.title = title; g.blockers = blockers; g.reveal = reveal; g.hint = hint; g.opened = opened;
        var p = go.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Gate; p.label = title.StartsWith("A ") ? "the " + title.Substring(2) : title; p.gate = g; p.reach = 2.2f;
        cPoints.Add(p);
        return g;
    }

    static LuminarClaw Fiend(Vector3 at, int hp, int level, string name, List<LuminarClaw> all)
    {
        var c = MakeClaw(at, hp, level, name);
        c.transform.SetParent(cata, true);
        all.Add(c);
        return c;
    }

    // ---------- the ossuary ----------

    [MenuItem("Luminar/8. Build Hearthvale Catacombs (the Ossuary)", priority = 8)]
    public static void BuildCatacombs()
    {
        if (!TmpReady()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Cata = "cata0";
        cWall = EnsureLayer(WallLayerName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        // underground: no sun, a little cold ambient, dark fog; the fires do the lighting
        var sun = GameObject.Find("Directional Light"); if (sun != null) Object.DestroyImmediate(sun);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.10f, 0.10f, 0.12f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.025f;
        RenderSettings.fogColor = new Color(0.04f, 0.035f, 0.03f);
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.025f, 0.02f); }

        cata = new GameObject("The Ossuary of the Shepherds").transform;
        cStone = Matte("Cata Stone", new Color(0.44f, 0.41f, 0.37f));
        cFloor = Matte("Cata Floor", new Color(0.34f, 0.32f, 0.30f));
        cDark = Matte("Cata Dark", new Color(0.20f, 0.19f, 0.18f));
        cBone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f));
        cMoss = Matte("Cata Moss", new Color(0.25f, 0.33f, 0.20f));
        cWood = Matte("Look Timber", WarmTimber);
        cIron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        cGold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        cPoints = new List<LuminarUsePoint>();
        cRooms = new List<LuminarDungeonMap.Room>(); cShells.Clear(); cGraves.Clear();
        var hallDemons = new List<LuminarClaw>();
        var other = new List<LuminarClaw>();
        Material clay = Matte("Yard Clay", new Color(0.70f, 0.42f, 0.28f));

        // ===== the entrance stair, down from the shepherds' tomb =====
        CRoom("The Stair Down", -1.5f, -10f, 1.5f, -0.5f, 0f, 7f, skip: "N");
        StairsZ("Entrance Steps", -1.5f, 1.5f, -1.5f, -9.5f, 0f, 4f, -0.4f);
        CB("Entrance Top Landing", -1.5f, -0.4f, -10f, 1.5f, 4f, -9.5f, cFloor);
        var daylight = new GameObject("Daylight from the tomb door").AddComponent<Light>();
        daylight.transform.SetParent(cata, false); daylight.transform.position = new Vector3(0, 6.5f, -9.6f); daylight.transform.rotation = Quaternion.Euler(70, 0, 0);
        daylight.type = LightType.Spot; daylight.range = 14f; daylight.spotAngle = 70f; daylight.intensity = 3f; daylight.color = new Color(1f, 0.95f, 0.85f);
        var up = new GameObject("Up to the Sheep Hill"); up.transform.SetParent(cata, false); up.transform.position = new Vector3(0, 4f, -9.6f);
        var upPoint = up.AddComponent<LuminarUsePoint>();
        upPoint.action = LuminarUsePoint.ActionKind.Enter; upPoint.label = "the sheep hill"; upPoint.scene = "LuminarWorld"; upPoint.arriveAt = "Tomb Arrival"; upPoint.reach = 2f;
        cPoints.Add(upPoint);
        var arrive = new GameObject("Catacomb Arrival"); arrive.transform.SetParent(cata, false);
        arrive.transform.position = new Vector3(0, 0.1f, 1.5f);
        Sconce(new Vector3(-1.3f, 2.4f, -3f), 90f); Sconce(new Vector3(1.3f, 4.8f, -7.5f), -90f);

        // ===== the great hall: 24 x 24, 12 m to the vault, galleries at 5 m =====
        CRoom("The Great Hall", -12f, 0f, 12f, 24f, 0f, 12f, gaps: new[] {
            new Gap('S', 0f, 3f, 3.5f), new Gap('S', 0f, 2f, 2f, 9.4f),            // the entrance; the loft above the balcony
            new Gap('W', 12f, 2.6f, 3.2f), new Gap('E', 12f, 2.6f, 3.2f),           // the wings
            new Gap('W', 6f, 2f, 3f, 5f), new Gap('W', 19f, 2.4f, 3f, 5f),          // the Brothers' Lamp; Shepherds' Rest
            new Gap('E', 20f, 2f, 3f, 5f),                                          // the Chasm of the Crook
            new Gap('N', 0f, 3f, 4f), new Gap('N', 0f, 4f, 4f, 5f) });               // the main doorway; the great doors
        // galleries and the landing
        CB("West Gallery", -12f, 4.6f, 0f, -9f, 5f, 20f, cFloor);
        CB("East Gallery", 9f, 4.6f, 0f, 12f, 5f, 20f, cFloor);
        CB("The Landing", -12f, 4.6f, 20f, 12f, 5f, 24f, cFloor);
        cRooms.Add(new LuminarDungeonMap.Room { name = "The Gallery", min = new Vector2(-12f, 0f), max = new Vector2(12f, 24f), floorY = 5f });
        CB("West Gallery Rail", -9f, 5f, 3f, -8.8f, 6f, 20f, cStone);
        CB("East Gallery Rail", 8.8f, 5f, 0f, 9f, 6f, 20f, cStone);
        CB("Landing Rail W", -9f, 5f, 19.8f, -3f, 6f, 20f, cStone);
        CB("Landing Rail E", 3f, 5f, 19.8f, 9f, 6f, 20f, cStone);
        foreach (float x in new[] { -9.4f, 9.4f }) foreach (float z in new[] { 4f, 10f, 16f }) CB("Gallery Pillar", x - 0.35f, 0f, z - 0.35f, x + 0.35f, 4.6f, z + 0.35f, cStone);
        foreach (float x in new[] { -3.4f, 3.4f }) CB("Landing Pillar", x - 0.35f, 0f, 21.6f, x + 0.35f, 4.6f, 22.3f, cStone);
        // the grand stair, up to the landing and the great doors
        StairsZ("The Grand Stair", -3f, 3f, 10f, 20f, 0f, 5f, 0f);
        foreach (float x in new[] { -3.2f, 3.2f }) for (int i = 0; i < 4; i++) CB("Stair Balustrade", x - 0.15f, i * 1.25f, 10f + i * 2.5f, x + 0.15f, i * 1.25f + 2.2f, 12.5f + i * 2.5f, cStone);
        // the balcony over the entrance (a vault from the gallery), and the ring above it (the rope)
        CB("The Shepherds' Balcony", -3f, 6.6f, 0f, 3f, 7f, 2.5f, cFloor);
        CB("Balcony Rail", -3f, 7f, 2.3f, 3f, 7.9f, 2.5f, cStone);
        cRooms.Add(new LuminarDungeonMap.Room { name = "Balcony", min = new Vector2(-3f, 0f), max = new Vector2(3f, 2.5f), floorY = 7f });
        CrookMark(new Vector3(-9.4f, 5f, 1.4f), 90f);
        MakeChest("balcony-gold", LuminarChest.Contents.Gold, new Vector3(-2f, 7f, 1.1f), 90f, 40);
        var ring = Solid("Iron Ring (high)", cata, new Vector3(0, 9.0f, 0.1f), new Vector3(0.4f, 0.4f, 0.08f), Quaternion.identity, cIron);
        Object.DestroyImmediate(ring.GetComponent<Collider>());
        var rope = CB("Rope (let down)", -0.1f, 7f, 0.02f, 0.1f, 9.4f, 0.18f, Matte("Cata Rope", new Color(0.66f, 0.55f, 0.36f)));
        rope.AddComponent<LuminarClimbable>().ladder = true; rope.isStatic = false;
        ToolGate("balcony-ring", "rope", "An iron ring, high in the wall", new Vector3(0, 7f, 1.2f), new GameObject[0], new[] { rope },
            new[] { "An iron ring is set in the wall far above, beside a dark opening.", "With a rope through that ring you could climb up there." },
            new[] { "You throw Lydia's rope through the ring and make it fast. It holds." });
        CRoom("The Brothers' Loft", -2f, -3.5f, 2f, -0.5f, 9.4f, 2.2f, skip: "N");
        MakeChest("loft-gold", LuminarChest.Contents.Gold, new Vector3(0, 9.4f, -2.6f), 0f, 80);
        // demons on the hall floor; when they're down, the main doorway opens
        Fiend(new Vector3(-6f, 0f, 6f), 40, 3, "Claw (hall)", hallDemons);
        Fiend(new Vector3(6f, 0f, 6f), 40, 3, "Claw (hall)", hallDemons);
        Fiend(new Vector3(-6.5f, 0f, 17f), 45, 4, "Claw (hall)", hallDemons);
        Fiend(new Vector3(6.5f, 0f, 17f), 45, 4, "Claw (hall)", hallDemons);
        var hallClear = new GameObject("Hall Demons (clear)").AddComponent<LuminarRoomClear>();
        hallClear.transform.SetParent(cata, false);
        hallClear.dungeon = Cata; hallClear.id = "hall"; hallClear.claws = hallDemons.ToArray();
        hallClear.message = "The hall falls quiet. Under the landing, the main doorway grinds open.";
        SlideDoor("The Main Doorway", new Vector3(0, 0, 24.2f), true, 3f, 4f, "", hallClear);
        Tablet(new Vector3(-4.5f, 0f, 2f), 180f, "a stone, cut deep and worn soft by hands",
            "Here sleep the shepherds of Hearthvale, who kept the flock and kept the faith.", "“I am the good shepherd: the good shepherd giveth his life for the sheep.” (John 10:11)");
        Tablet(new Vector3(5.5f, 0f, 21f), 180f, "the floor of the bone-court",
            "Here the brothers laid the bones when the shelves were full, and sang over them, and went up again into the light.", "“Can these bones live? O Lord God, thou knowest.” (Ezekiel 37:3)");
        Bones(new Vector3(-8f, 0f, 22f)); Bones(new Vector3(8.2f, 0f, 2.5f)); Bones(new Vector3(-1.5f, 5f, 22.5f));
        MakeCarryable(cata, new Vector3(-10.8f, 0f, 1f), "pot", false, clay, cPoints, gold: 5);
        MakeCarryable(cata, new Vector3(10.8f, 0f, 22.8f), "pot", false, clay, cPoints, potion: true);
        MakeCarryable(cata, new Vector3(11f, 5f, 1f), "pot", false, clay, cPoints, gold: 10);
        foreach (var (x, z, yaw) in new[] { (-11.7f, 6f, 90f), (-11.7f, 18f, 90f), (11.7f, 6f, -90f), (11.7f, 18f, -90f) }) Sconce(new Vector3(x, 2.6f, z), yaw);
        foreach (var (x, z, yaw) in new[] { (-11.7f, 12f, 90f), (11.7f, 12f, -90f), (-6f, 23.7f, 180f), (6f, 23.7f, 180f), (-6f, 0.3f, 0f), (6f, 0.3f, 0f) }) Sconce(new Vector3(x, 7.6f, z), yaw);
        var hallLight = new GameObject("Hall Glow").AddComponent<Light>();
        hallLight.transform.SetParent(cata, false); hallLight.transform.position = new Vector3(0, 10.5f, 12f);
        hallLight.type = LightType.Point; hallLight.range = 26f; hallLight.intensity = 0.9f; hallLight.color = new Color(0.75f, 0.78f, 0.95f);

        // ===== the west wing (ground): burial shelves, the crate and the plate, the dark passage =====
        CRoom("The West Shelves", -30f, 9f, -12.5f, 15f, 0f, 4f, skip: "EW");
        Loculi("Loculus", new Vector3(-29.5f, 0, 9.02f), Vector3.right, Vector3.forward, 10, 0f);
        Loculi("Loculus", new Vector3(-29.5f, 0, 14.98f), Vector3.right, Vector3.back, 10, 0f);
        Fiend(new Vector3(-20f, 0f, 12f), 40, 3, "Claw (west)", other);
        Fiend(new Vector3(-26f, 0f, 11f), 40, 3, "Claw (west)", other);
        MakeCarryable(cata, new Vector3(-28f, 0f, 10.2f), "crate", true, Matte("Yard Crate", new Color(0.55f, 0.40f, 0.24f)), cPoints);
        Sconce(new Vector3(-16f, 2.4f, 9.3f), 0f); Sconce(new Vector3(-24f, 2.4f, 14.7f), 180f);
        var blueShelf = CB("Shelf", -20.6f, 1.1f, 14.4f, -19.4f, 1.18f, 15f, cDark);
        MakeCross(cata, new Vector3(-20f, 1.18f, 14.7f), "blue", new Color(0.20f, 0.30f, 0.70f), cPoints);
        CRoom("The Plate Crypt", -40.5f, 4f, -30.5f, 20f, 0f, 4f, gaps: new[] { new Gap('E', 12f, 2.6f, 3.2f), new Gap('N', -35f, 2.4f, 2.6f), new Gap('S', -35f, 1.6f, 2.2f) });
        var plateGo = new GameObject("Pressure Plate"); plateGo.transform.SetParent(cata, false); plateGo.transform.position = new Vector3(-35f, 0, 17f);
        // a plate you can see: pale stone in a gold rim, a lamp over it
        var plateLook = Solid("Plate Stone", plateGo.transform, new Vector3(-35f, 0.04f, 17f), new Vector3(1.4f, 0.08f, 1.4f), Quaternion.identity, Matte("Cata Plate", new Color(0.70f, 0.64f, 0.52f)));
        plateLook.isStatic = false; Object.DestroyImmediate(plateLook.GetComponent<Collider>());
        foreach (var (dx, dz, sx, sz) in new[] { (0f, 0.76f, 1.6f, 0.12f), (0f, -0.76f, 1.6f, 0.12f), (0.76f, 0f, 0.12f, 1.6f), (-0.76f, 0f, 0.12f, 1.6f) })
        { var rim = Solid("Plate Rim", plateGo.transform, new Vector3(-35f + dx, 0.02f, 17f + dz), new Vector3(sx, 0.04f, sz), Quaternion.identity, cGold); Object.DestroyImmediate(rim.GetComponent<Collider>()); }
        var plateLamp = new GameObject("Plate Lamp").AddComponent<Light>();
        plateLamp.transform.SetParent(plateGo.transform, false); plateLamp.transform.position = new Vector3(-35f, 2.6f, 17f);
        plateLamp.type = LightType.Point; plateLamp.range = 4.5f; plateLamp.intensity = 1.6f; plateLamp.color = new Color(1f, 0.85f, 0.6f); plateLamp.shadows = LightShadows.None;
        var plate = plateGo.AddComponent<LuminarPressurePlate>(); plate.requireHeavy = false; plate.latch = false; plate.plateVisual = plateLook.transform;   // any weight; open only while it stays
        var bars = new GameObject("Cell Bars").transform; bars.SetParent(cata, false);
        for (float bx = -1.05f; bx <= 1.06f; bx += 0.25f) { var bar = Solid("Bar", bars, new Vector3(-35f + bx, 1.3f, 20.25f), new Vector3(0.06f, 2.6f, 0.06f), Quaternion.identity, cIron); bar.isStatic = false; }
        var barBlock = Solid("Bars Blocker", bars, new Vector3(-35f, 1.3f, 20.25f), new Vector3(2.4f, 2.6f, 0.1f), Quaternion.identity, cStone, cWall);
        barBlock.isStatic = false; barBlock.GetComponent<Renderer>().enabled = false;
        plate.hideWhenPressed = new[] { bars.gameObject };
        CRoom("The Cell", -37f, 20.5f, -33f, 23.5f, 0f, 3f, skip: "S");
        MakeChest("west-key", LuminarChest.Contents.SmallKey, new Vector3(-35f, 0f, 22.6f), 180f);
        Sarcophagus(new Vector3(-38.5f, 0f, 8f), 0f); Sarcophagus(new Vector3(-38.5f, 0f, 16f), 0f);
        Sconce(new Vector3(-30.8f, 2.4f, 6f), -90f);   // the far corner stays dark: Asa is hiding there
        // the passage too dark to enter (the lantern), and what's past it
        var dark = CB("Darkness", -35.8f, 0f, 3.5f, -34.2f, 2.2f, 4f, Matte("Cata Pitch Dark", new Color(0.005f, 0.005f, 0.005f)));
        dark.isStatic = false;
        CRoom("The Dark Passage", -36f, -2f, -34f, 3.5f, 0f, 2.4f, skip: "NS", onMap: false);
        CRoom("The Forgotten Crypt", -38f, -8f, -32f, -2.5f, 0f, 3f, gaps: new[] { new Gap('N', -35f, 2f, 2.4f) });
        MakeChest("lantern-gold", LuminarChest.Contents.Gold, new Vector3(-35f, 0f, -6.8f), 0f, 60);
        Sarcophagus(new Vector3(-36.8f, 0f, -5.5f), 0f);
        ToolGate("west-dark", "lantern", "A passage black as pitch", new Vector3(-35f, 0f, 5.2f), new[] { dark }, new GameObject[0],
            new[] { "Beyond the gap the dark is total, thick as wool. A torch only shows you your own hand.", "A better light might push into it." },
            new[] { "Deborah's lantern burns clean and white, and the dark gives way before it." });

        // ===== the east wing (ground): the cobweb, the torch, the flooded crypt =====
        CRoom("The East Passage", 12.5f, 10f, 28f, 14f, 0f, 4f, skip: "WE");
        MakeBrazier(cata, new Vector3(14f, 0f, 13.3f), true, 0f, "the brothers' fire", cPoints);
        MakeTorch(cata, new Vector3(15.5f, 0f, 10.7f), false, cPoints);
        var web = CB("Cobweb", 20f, 0f, 10f, 20.06f, 4f, 14f, Matte("Yard Cobweb", new Color(0.85f, 0.85f, 0.82f)));
        web.isStatic = false; web.AddComponent<LuminarBurnable>().burnMessage = "The webs go up in a rush of flame, and the way east is clear.";
        Fiend(new Vector3(25f, 0f, 12f), 40, 3, "Claw (east)", other);
        Sconce(new Vector3(17f, 2.4f, 10.3f), 0f);
        // the crypt: a walkway at floor level, the rest flooded 2.6 m deep
        CRoom("The Flooded Crypt", 28.5f, 2f, 42f, 22f, -3f, 7f, gaps: new[] { new Gap('W', 12f, 2.6f, 3.2f, 3f) });
        CB("Crypt Walkway", 28.5f, -3f, 2f, 31.5f, 0f, 22f, cFloor);
        var water = GameObject.CreatePrimitive(PrimitiveType.Cube);
        water.name = "Crypt Water"; water.transform.SetParent(cata, false);
        water.transform.position = new Vector3(36.75f, -0.42f, 12f); water.transform.localScale = new Vector3(10.5f, 0.04f, 20f);
        Object.DestroyImmediate(water.GetComponent<BoxCollider>());
        water.GetComponent<Renderer>().sharedMaterial = WaterMat("Cata Water", new Color(0.10f, 0.22f, 0.24f));
        var pool = water.AddComponent<LuminarWaterBody>(); pool.kind = LuminarWaterBody.Kind.Box; pool.level = -0.4f; pool.size = new Vector3(10.5f, 0f, 20f);
        for (int i = 0; i < 3; i++) Sarcophagus(new Vector3(36f + i * 2.2f, -3f, 6f), 0f);
        Sarcophagus(new Vector3(40f, -3f, 14f), 90f, open: true);
        MakeChest("crypt-map", LuminarChest.Contents.Map, new Vector3(38.5f, -3f, 19f), 180f, underwater: true);
        var glint = new GameObject("Glint").AddComponent<Light>();
        glint.transform.SetParent(cata, false); glint.transform.position = new Vector3(38.5f, -1.8f, 18.4f);
        glint.type = LightType.Point; glint.range = 3f; glint.intensity = 1.5f; glint.color = new Color(1f, 0.85f, 0.45f);
        Tablet(new Vector3(29.5f, 0f, 3f), 0f, "the crypt-keeper's stone", "The river came up under the crypts the spring the shadow came, and never went down again.", "What the brothers dropped there, they left there.");
        Sconce(new Vector3(28.8f, 2.4f, 6f), 90f); Sconce(new Vector3(28.8f, 2.4f, 18f), 90f); Sconce(new Vector3(41.7f, 2.4f, 12f), -90f);

        // ===== upper floor (5 m): Shepherds' Rest — the niches =====
        CRoom("The Shepherds' Rest", -26f, 14f, -12.5f, 24f, 5f, 4f, skip: "E", gaps: new[] { new Gap('N', -16f, 2f, 2.6f) });
        Sarcophagus(new Vector3(-23f, 5f, 21.6f), 90f); Sarcophagus(new Vector3(-19f, 5f, 21.6f), 90f);
        Sarcophagus(new Vector3(-21f, 5f, 16.4f), 90f);
        string[] wants = { "skull", "cross-red", "cross-blue" };
        Color[] marks = { new Color(0.86f, 0.82f, 0.70f), new Color(0.75f, 0.16f, 0.14f), new Color(0.20f, 0.30f, 0.70f) };
        var niches = new List<MonoBehaviour>();
        for (int i = 0; i < 3; i++)
        {
            float nz = 16.5f + i * 2.5f;
            CB("Niche Shelf", -26f, 6.0f, nz - 0.35f, -25.65f, 6.06f, nz + 0.35f, cDark);
            var mark = CB("Niche Mark", -26f, 6.7f, nz - 0.08f, -25.98f, 6.86f, nz + 0.08f, Matte("Yard Mark " + i, marks[i]));
            Object.DestroyImmediate(mark.GetComponent<Collider>());
            niches.Add(MakeSocket(cata, new Vector3(-25.8f, 6.25f, nz), Quaternion.Euler(0, 90f, 0), wants[i], "in the niche", cPoints, 1.7f));
        }
        SlideDoor("Shepherds' Rest Alcove Door", new Vector3(-16f, 5f, 24.25f), true, 2f, 2.6f, "Skull, red cross, blue cross: all in their places. The alcove opens.", niches.ToArray()).saveAs = Cata + ":lock:rest";
        for (int i = 0; i < 3; i++) { var so = (LuminarSocket)niches[i]; so.set = niches.Cast<LuminarSocket>().ToArray(); so.wrongMessage = new[] { "This cloth is bone-white, with a skull on it. The {0} doesn't belong here.", "This cloth is red. The {0} doesn't belong here.", "This cloth is blue. The {0} doesn't belong here." }[i]; so.missing = new[] { "The skull still wants its place: there's one on a tomb in this room.", "The red cross still wants its place: it stands on a tomb in this room.", "The blue cross is still missing, and it isn't in this room. The brothers left it on the burial shelves, down in the west wing off the great hall." }[i]; }
        CRoom("The Shepherds' Alcove", -17.5f, 24.5f, -14.5f, 27f, 5f, 3f, skip: "S", onMap: false);
        MakeChest("rest-key", LuminarChest.Contents.SmallKey, new Vector3(-16f, 5f, 26.1f), 180f);
        MakeSkull(cata, new Vector3(-19f, 5.92f, 21.6f), cPoints);
        MakeCross(cata, new Vector3(-21f, 5.92f, 16.4f), "red", marks[1], cPoints);
        MakeCross(cata, new Vector3(-13.5f, 5f, 15f), "gold", new Color(0.85f, 0.68f, 0.30f), cPoints);
        Fiend(new Vector3(-18f, 5f, 19f), 45, 4, "Claw (Shepherds' Rest)", other);
        Tablet(new Vector3(-24.5f, 5f, 14.6f), 0f, "a stone on the shepherds' dais, worn by knees",
            "Here the shepherds knelt at lambing-time, and asked for one more year.",
            "Three niches, three cloths: on the white, the bones of the first shepherd; on the red, the red cross; on the blue, the blue. The gold is no part of it.",
            "Someone has scratched below: “the blue cross is down on the shelves in the west wing, where I was cleaning it.”",
            "“He shall feed his flock like a shepherd: he shall gather the lambs with his arm.” (Isaiah 40:11)");
        Sconce(new Vector3(-12.8f, 7.2f, 22f), -90f); Sconce(new Vector3(-25.7f, 7.4f, 23.5f), 90f);

        // ===== upper floor: the Brothers' Lamp (locked) — the timed braziers, the compass, the cracked wall =====
        MakeKeyDoor("lamp", false, new Vector3(-12.25f, 5f, 6f), false, 2f, 3f, new Vector3(1.3f, 0, 0));
        CRoom("The Brothers' Lamp", -26f, 2f, -12.5f, 12f, 5f, 4f, skip: "E", gaps: new[] { new Gap('W', 7f, 2f, 2.6f), new Gap('S', -19f, 2f, 2.4f) });
        MakeBrazier(cata, new Vector3(-14f, 5f, 10.5f), true, 0f, "the brothers' lamp", cPoints);
        MakeTorch(cata, new Vector3(-15f, 5f, 3.2f), false, cPoints);
        var bA = MakeBrazier(cata, new Vector3(-24.6f, 5f, 4.8f), false, 25f, "the north brazier", cPoints);
        var bB = MakeBrazier(cata, new Vector3(-24.6f, 5f, 9.2f), false, 25f, "the south brazier", cPoints);
        SlideDoor("Lamp Alcove Door", new Vector3(-26.25f, 5f, 7f), false, 2f, 2.6f, "Both braziers burning. The stone between them sinks away.", bA, bB);
        CRoom("The Lamp Alcove", -30f, 5f, -26.5f, 9f, 5f, 3f, skip: "E", onMap: false);
        MakeChest("lamp-compass", LuminarChest.Contents.Compass, new Vector3(-29f, 5f, 7f), 90f);
        Loculi("Loculus", new Vector3(-25.5f, 0f, 11.98f), Vector3.right, Vector3.back, 7, 5f, 3);
        var cracked = CB("Cracked Wall", -20f, 5f, 1.5f, -18f, 7.4f, 2f, Matte("Cata Cracked", new Color(0.50f, 0.46f, 0.40f)));
        cracked.isStatic = false;
        foreach (var (x, y) in new[] { (-19.6f, 6.6f), (-18.9f, 5.9f), (-19.2f, 7.0f) })
        {
            var crack = Solid("Crack", cracked.transform, new Vector3(x, y, 1.47f), new Vector3(0.5f, 0.04f, 0.02f), Quaternion.Euler(0, 0, x * 40f), cDark);
            Object.DestroyImmediate(crack.GetComponent<Collider>());
        }
        ToolGate("lamp-crack", "hammer", "A cracked wall", new Vector3(-19f, 5f, 3f), new[] { cracked }, new GameObject[0],
            new[] { "The plaster here is cracked right through, and cold air breathes out of the cracks.", "Something heavy might break it." },
            new[] { "One blow of the Smith's Hammer and the false wall comes down in a heap." });
        CRoom("The Hidden Ossuary", -22f, -2f, -16f, 1.5f, 5f, 3f, skip: "N", onMap: false);
        MakeChest("crack-gold", LuminarChest.Contents.Gold, new Vector3(-19f, 5f, -1.1f), 0f, 50);
        Bones(new Vector3(-21f, 5f, 0f)); Bones(new Vector3(-17f, 5f, -1f));
        Sconce(new Vector3(-12.8f, 7.2f, 3f), -90f);

        // ===== upper floor: the Chasm of the Crook (locked) — stepping stones, and the great key across the chasm =====
        MakeKeyDoor("chasm", false, new Vector3(12.25f, 5f, 20f), false, 2f, 3f, new Vector3(-1.3f, 0, 0));
        CRoom("The Chasm of the Crook", 12.5f, 14f, 28f, 30f, 5f, 6f, skip: "W", floor: false);
        CB("Chasm Landing", 12.5f, 2f, 14f, 17f, 5f, 30f, cFloor);
        CB("Chasm Wall W (past the hall)", 12f, 2f, 24.5f, 12.5f, 11.4f, 30.5f, cStone);
        CB("Chasm Pit Floor", 17f, 1.6f, 14f, 23f, 2f, 30f, cFloor);
        CB("Chasm East Floor", 23f, 2f, 14f, 28f, 5f, 22f, cFloor);
        CB("The Dais", 23f, 2f, 23f, 28f, 7f, 30f, cFloor);
        CB("Dais Wall", 23f, 2f, 22f, 28f, 11f, 23f, cStone);
        CB("Pit Wall N", 17f, 2f, 30f, 23f, 5f, 30.5f, cStone);
        cRooms.Add(new LuminarDungeonMap.Room { name = "The Dais", min = new Vector2(23f, 23f), max = new Vector2(28f, 30f), floorY = 7f });
        // stepping stones across (walking jumps of 1.5 m), then gold
        CB("Stepping Stone", 18.5f, 2f, 14.6f, 19.7f, 5f, 16.4f, cStone);
        CB("Stepping Stone", 21.2f, 2f, 14.6f, 22.4f, 5f, 16.4f, cStone);
        MakeChest("chasm-gold", LuminarChest.Contents.Gold, new Vector3(26.5f, 5f, 18f), -90f, 25);
        MakeCarryable(cata, new Vector3(27.2f, 5f, 15f), "pot", false, clay, cPoints, potion: true);
        // a ladder out of the pit, and the vault to the dais
        var ladder = CB("Pit Ladder", 17f, 2f, 17.5f, 17.12f, 5f, 18.3f, cWood);
        ladder.AddComponent<LuminarClimbable>().ladder = true;
        CrookMark(new Vector3(16.4f, 5f, 26.5f), 90f);
        MakeChest("crook-greatkey", LuminarChest.Contents.BossKey, new Vector3(26.5f, 7f, 26.5f), -90f);
        Fiend(new Vector3(14.5f, 5f, 24f), 45, 4, "Claw (chasm)", other);
        Tablet(new Vector3(13.2f, 5f, 15f), 90f, "words cut beside the chasm",
            "The brothers cut this chasm to keep the great key from thieves.", "Only one who carries the shepherd's crook may cross.");
        Sconce(new Vector3(12.8f, 7.4f, 27f), -90f); Sconce(new Vector3(27.7f, 9f, 26.5f), -90f); Sconce(new Vector3(27.7f, 7.2f, 18f), -90f);

        // ===== the great doors, the rest room, the stair to the nave =====
        MakeKeyDoor("great", true, new Vector3(0, 5f, 24.25f), true, 4f, 4f, new Vector3(0, 0, -1.4f));
        CRoom("The Brothers' Rest", -4f, 24.5f, 4f, 32f, 5f, 4f, skip: "S", gaps: new[] { new Gap('N', 0f, 2f, 3f) });
        MakeBrazier(cata, new Vector3(-2.8f, 5f, 30.8f), true, 0f, "the brothers' fire", cPoints);
        CB("Bench Seat", 1.2f, 5.42f, 30.9f, 3.4f, 5.5f, 31.4f, cWood);
        foreach (float x in new[] { 1.4f, 3.2f }) CB("Bench Leg", x - 0.05f, 5f, 31f, x + 0.05f, 5.42f, 31.3f, cWood);
        var restGo = new GameObject("Rest Here"); restGo.transform.SetParent(cata, false); restGo.transform.position = new Vector3(-2f, 5f, 29.5f);
        var rest = restGo.AddComponent<LuminarUsePoint>();
        rest.action = LuminarUsePoint.ActionKind.Rest; rest.label = "the brothers' fire"; rest.reach = 2f;
        rest.lines = new[] { "You sit by the brothers' fire a while. The warmth gets into your bones.", "Above you, through the stone, something waits in the nave." };
        cPoints.Add(rest);
        Tablet(new Vector3(2.6f, 5f, 25.4f), 180f, "the brothers' last entry, cut in haste",
            "Fifteen years ago the shadow came, and the General fell with Hearthvale. We laid him here. Not a month later we heard the lid of his tomb grind open below us.",
            "In the morning the tomb was empty. Only his crook lay in the dust: the thing would not touch it.", "We do not know where they have laid him. (John 20:13)");
        var nave = new GameObject("Up to the Nave"); nave.transform.SetParent(cata, false); nave.transform.position = new Vector3(0, 5f, 31.4f);
        var navePoint = nave.AddComponent<LuminarUsePoint>();
        navePoint.action = LuminarUsePoint.ActionKind.Enter; navePoint.label = "the stair to the nave"; navePoint.scene = "HearthvaleSanctum"; navePoint.reach = 2f;
        cPoints.Add(navePoint);
        CB("Nave Stair (going up)", -1f, 5f, 32f, 1f, 6.5f, 32.5f, cFloor, false);

        // ===== the winding way down =====
        CRoom("The Winding Way", -1.5f, 24.5f, 1.5f, 37.5f, -2f, 6f, skip: "S", gaps: new[] { new Gap('E', 36f, 3f, 3.6f) });
        StairsZ("Winding Steps", -1.5f, 1.5f, 24.5f, 30.5f, 0f, -2f, -2.4f);
        Sconce(new Vector3(-1.3f, 1.2f, 30f), 90f);
        CRoom("The Low Way", 1.5f, 34.5f, 14f, 37.5f, -2f, 4f, skip: "W", gaps: new[] { new Gap('N', 12.5f, 3f, 3.6f) });
        CB("Low Ceiling (crawl)", 6f, -0.7f, 34.5f, 8.5f, 2f, 37.5f, cDark);
        Tablet(new Vector3(4.5f, -2f, 34.9f), 0f, "a warning scratched low on the wall", "Stoop, pilgrim. (Ctrl to crouch.)");
        CRoom("The Broken Way", 11f, 38f, 14f, 55f, -4f, 6f, skip: "S", floor: false, gaps: new[] { new Gap('W', 53.5f, 3f, 3.5f) });
        CB("Broken Way Floor A", 11f, -4.4f, 38f, 14f, -2f, 40f, cFloor);
        CB("Broken Way Pit", 11f, -4.4f, 40f, 14f, -3.5f, 41.8f, cDark);
        CB("Broken Way Floor B", 11f, -4.4f, 41.8f, 14f, -2f, 44f, cFloor);
        StairsZ("Broken Way Steps", 11f, 14f, 44f, 48f, -2f, -4f, -4.4f);
        CB("Broken Way Floor C", 11f, -4.4f, 48f, 14f, -4f, 55f, cFloor);
        Sconce(new Vector3(13.7f, -0.5f, 41f), -90f); Sconce(new Vector3(11.3f, -2.5f, 52f), 90f);
        CRoom("The Last Way", -4f, 52f, 10.5f, 55f, -6f, 6f, skip: "EW", floor: false);
        CB("Last Way Floor", 4f, -6.4f, 52f, 11f, -4f, 55f, cFloor);
        StairsX("Last Way Steps", 52f, 55f, 4f, 0f, -4f, -6f, -6.4f);
        CB("Last Way Floor Low", -4f, -6.4f, 52f, 0f, -6f, 55f, cFloor);

        // ===== the Warden's chamber =====
        CRoom("The Warden's Chamber", -16f, 44f, -4.5f, 60f, -6f, 8f, gaps: new[] { new Gap('E', 53.5f, 3f, 3.5f), new Gap('N', -10f, 2.6f, 3.5f) });
        var warden = MakeClaw(new Vector3(-10f, -6f, 50f), 160, 7, "The Warden of the Tombs");
        warden.transform.SetParent(cata, true);
        warden.transform.localScale = Vector3.one * 1.6f;
        other.Add(warden);
        var gate = new GameObject("Warden Gate").transform; gate.SetParent(cata, false);
        for (float gz = -1.3f; gz <= 1.31f; gz += 0.26f) Solid("Gate Bar", gate, new Vector3(-4.25f, -4.25f, 53.5f + gz), new Vector3(0.08f, 3.5f, 0.08f), Quaternion.identity, cIron);
        var gateBlock = Solid("Gate Blocker", gate, new Vector3(-4.25f, -4.25f, 53.5f), new Vector3(0.12f, 3.5f, 3f), Quaternion.identity, cStone, cWall);
        gateBlock.GetComponent<Renderer>().enabled = false;
        var arena = new GameObject("Warden Fight").AddComponent<LuminarArena>();
        arena.transform.SetParent(cata, false); arena.transform.position = new Vector3(-10.25f, -6f, 52f);
        arena.dungeon = Cata; arena.id = "warden"; arena.size = new Vector3(10.5f, 7f, 14f); arena.foes = new[] { warden }; arena.gates = new[] { gate.gameObject };
        arena.startMessage = "The Warden of the Tombs. Its blows come down after a long heave: roll clear, or guard as they land, and strike while it reels.";
        arena.endMessage = "The Warden falls. The bars lift, and the way north grinds open.";
        SlideDoor("The Tomb Door", new Vector3(-10f, -6f, 60.25f), true, 2.6f, 3.5f, "", arena);
        foreach (var (x, z, yaw) in new[] { (-15.7f, 48f, 90f), (-15.7f, 56f, 90f), (-4.8f, 47f, -90f), (-4.8f, 58f, -90f) }) Sconce(new Vector3(x, -3.4f, z), yaw);
        Bones(new Vector3(-14f, -6f, 45.5f)); Bones(new Vector3(-6f, -6f, 58.5f));

        // ===== General Aiden's tomb =====
        CRoom("General Aiden's Tomb", -14f, 60.5f, -6f, 70f, -6f, 9f, skip: "S");
        Sarcophagus(new Vector3(-10f, -6f, 66f), 0f, open: true);
        var crook = new GameObject("The Crook in the Dust").transform; crook.SetParent(cata, false);
        var c1 = Solid("Crook", crook, new Vector3(-10.6f, -5.95f, 64.2f), new Vector3(0.05f, 0.05f, 1.6f), Quaternion.Euler(0, 20, 0), Matte("Staff Wood", new Color(0.45f, 0.32f, 0.19f)));
        Object.DestroyImmediate(c1.GetComponent<Collider>());
        var oculus = new GameObject("Light through the Oculus").AddComponent<Light>();
        oculus.transform.SetParent(cata, false); oculus.transform.position = new Vector3(-10f, 2.5f, 65.5f); oculus.transform.rotation = Quaternion.Euler(90, 0, 0);
        oculus.type = LightType.Spot; oculus.range = 12f; oculus.spotAngle = 40f; oculus.intensity = 3f; oculus.color = new Color(0.85f, 0.9f, 1f);
        Sconce(new Vector3(-13.7f, -3.5f, 63f), 90f); Sconce(new Vector3(-6.3f, -3.5f, 63f), -90f);
        // his ghost: the general, in light
        var ghostRoot = new GameObject("General Aiden (in light)");
        ghostRoot.transform.SetParent(cata, false);
        ghostRoot.transform.SetPositionAndRotation(new Vector3(-10f, -6f, 68.2f), Quaternion.Euler(0, 180f, 0));
        Material glow = Glow("Cata Ghost Light", new Color(0.70f, 0.82f, 1f), 1.6f);
        BuildHuman(ghostRoot.transform, new HumanLook { skin = glow, hair = glow, top = glow, top2 = glow, legs = glow, boots = glow, belt = glow, dark = Glow("Cata Ghost Eyes", new Color(1f, 1f, 1f), 3f), beard = true });
        var ghostLight = new GameObject("Ghost Light").AddComponent<Light>();
        ghostLight.transform.SetParent(ghostRoot.transform, false); ghostLight.transform.localPosition = new Vector3(0, 1.4f, 0.4f);
        ghostLight.type = LightType.Point; ghostLight.range = 8f; ghostLight.intensity = 2.5f; ghostLight.color = new Color(0.75f, 0.85f, 1f);
        var tombGo = new GameObject("The Tomb"); tombGo.transform.SetParent(cata, false); tombGo.transform.position = new Vector3(-10f, -6f, 64f);
        var tomb = tombGo.AddComponent<LuminarTomb>();
        tomb.dungeon = Cata; tomb.ghost = ghostRoot; tomb.relicInDust = crook.gameObject;
        tomb.open = new[] { "The tomb lies open, the lid dragged aside, and it is empty. Only his crook lies in the dust where he was laid.", "You kneel. And the dome fills with a light that does not come from the oculus." };
        tomb.vision = new[] {
            "Do not be afraid. I am not a ghost, knight. I am dead, and my body is not here.",
            "I fell fifteen years ago, when the shadow took Hearthvale. Within the month it took my body from this tomb and carried it up into the nave, and hung it there in chains, to mock the One I served. But the dead are not lost to God. He lets you see me now, as He sees me.",
            "I knew every word of His book by heart, and never once trusted the One who spoke it. That is how the shadow took me.",
            "It asked me only what it asked in the garden: yea, hath God said? And I reached for the page, and found I had only ever had the memory of it.",
            "So before you go up to break those chains, I will ask you what I could not answer." };
        tomb.question = "When the shadow asks, “Yea, hath God said?”, what should a knight do?";
        tomb.answers = new[] { "Trust my memory of it: I know it by heart", "Open the Word itself, and trust the One who spoke it", "Answer with the wisdom of wise men", "Say nothing, and hold the wall with my sword" };
        tomb.right = 1;
        tomb.wrong = new[] { "No… that is what I did, or near enough. And it was not enough. Think again, knight." };
        tomb.give = new[] {
            "Yes. The Word, and not the memory of it; and the One who spoke it, not only the words.",
            "Then take my crook. The shadow would not touch it. It kept my sheep; let it keep you.",
            "Sprint, leap, and plant it, and it will carry you over the chasms the brothers cut. Look for the crook cut into the stone at the edge.",
            "The great key lies across the chasm in the crypt off the east gallery. Then the great doors at the head of the stair, the brothers' fire, and the nave, where my body hangs in its chains.",
            "“Thy rod and thy staff they comfort me.” (Psalm 23:4)" };
        tomb.again = new[] { "Go up, knight. The crook will carry you over the chasms the brothers cut.", "The great key is across the chasm off the east gallery. Then the great doors, the brothers' fire, and the nave, where my body hangs.", "Break the chains. And trust the One who raises the dead." };
        tomb.clean = new[] { "Still empty, and now it always will be. The brothers have laid flowers in it anyway, and left the lid where it lies.", "“He is not here: for he is risen.” (Matthew 28:6) The General walks the wall of Hearthvale again." };
        tomb.journal = "Down in the catacombs under Hearthvale's chapel I found General Aiden's tomb empty: the shadow has his body chained in the nave. The Lord gave me a vision of him, and he asked me what a knight should do when the shadow asks, “Yea, hath God said?” Open the Word itself, and trust the One who spoke it. He gave me his crook: the Shepherd's Staff.";
        var kneel = tombGo.AddComponent<LuminarUsePoint>();
        kneel.action = LuminarUsePoint.ActionKind.Kneel; kneel.label = "the General's tomb"; kneel.tomb = tomb; kneel.reach = 2.2f;
        cPoints.Add(kneel);
        Tablet(new Vector3(-13f, -6f, 61.5f), 90f, "a name cut over the door", "AIDEN, GENERAL OF HEARTHVALE. HE KEPT THE WALL.", "“Thy word is a lamp unto my feet, and a light unto my path.” (Psalm 119:105)");

        // ===== Hearthvale's errands, down here =====
        // Hannah's (q0a): Old Ezra's tomb in the great hall, a lamb carved at its head like all the shepherds', and on the
        // lid the little olive-wood lamb he carved. Two other shepherds' tombs beside it, to read.
        var shepherds = new[] { (-11f, 7f, "Ezra", "EZRA, KEEPER OF THE NINETY AND NINE."), (-11f, 14.6f, "Abiel", "ABIEL, WHO WENT AFTER THE LOST EWE IN THE SNOW."),
                                (11f, 7f, "Jonah", "JONAH, WHO KEPT THE LAMBING-FOLD FORTY YEARS.") };
        foreach (var (x, z, who, words) in shepherds)
        {
            Sarcophagus(new Vector3(x, 0f, z), 0f);
            var lambCarving = Solid("Carved Lamb", cata, new Vector3(x, 1.05f, z - 0.85f), new Vector3(0.34f, 0.22f, 0.4f), Quaternion.identity, cBone);
            Object.DestroyImmediate(lambCarving.GetComponent<Collider>());
            var nameGo = new GameObject("Shepherd's Name: " + who); nameGo.transform.SetParent(cata, false);
            nameGo.transform.position = new Vector3(x + (x < 0 ? 1.2f : -1.2f), 0f, z + 0.6f);
            var np = nameGo.AddComponent<LuminarUsePoint>();
            np.action = LuminarUsePoint.ActionKind.Talk; np.verb = "Read"; np.label = "the name on the tomb"; np.lines = new[] { words, "A lamb is carved at the head, like all the shepherds'." }; np.reach = 1.6f;
            cPoints.Add(np);
        }
        var oliveLamb = Solid("Olive-wood Lamb", cata, new Vector3(-11f, 0.98f, 7.4f), new Vector3(0.12f, 0.1f, 0.16f), Quaternion.Euler(0, 20, 0), Matte("Olive Wood", new Color(0.62f, 0.50f, 0.30f)));
        Object.DestroyImmediate(oliveLamb.GetComponent<Collider>());
        var ezra = new GameObject("Errand: Old Ezra's tomb"); ezra.transform.SetParent(cata, false); ezra.transform.position = new Vector3(-9.9f, 0f, 6.2f);
        var ep = ezra.AddComponent<LuminarUsePoint>();
        ep.action = LuminarUsePoint.ActionKind.Errand; ep.errand = "q0a"; ep.verb = "Say the name at"; ep.label = "Old Ezra's tomb"; ep.reach = 1.8f;
        cPoints.Add(ep);
        ezra.AddComponent<LuminarErrandSpot>().errand = "q0a";
        ezra.GetComponent<LuminarErrandSpot>().hideWhenFound = new[] { oliveLamb };

        // Martha's (q0b): her boy Asa, hiding in the dark corner of the plate crypt, behind the sarcophagus
        GameObject asa = Npc("Asa", new Vector3(-39.8f, 0f, 18.9f), null, 0.72f, "child");
        asa.transform.SetParent(cata, true);
        asa.transform.rotation = Quaternion.Euler(0, 135f, 0);
        asa.GetComponent<LuminarRig>().pose = LuminarRig.Pose.SitGround;
        var asaPoint = new GameObject("Errand: Asa"); asaPoint.transform.SetParent(asa.transform, false);
        var ap = asaPoint.AddComponent<LuminarUsePoint>();
        ap.action = LuminarUsePoint.ActionKind.Errand; ap.errand = "q0b"; ap.verb = "Talk to"; ap.label = "a boy hiding in the dark"; ap.reach = 2.2f;
        ap.lines = new[] {
            "A boy is curled up behind the sarcophagus, knees to his chin, eyes very wide in the dark.",
            "“Are you a real knight? …Did my mum send you? I'm not crying. It's dusty.”",
            "“I only came down for a dare. Then the claw things came, and I couldn't get back past them.”",
            "You walk him back as far as the great hall and watch him run for the stair, and up into the daylight. He doesn't look back once." };
        cPoints.Add(ap);
        var asaSpot = new GameObject("Asa (errand)").AddComponent<LuminarErrandSpot>();
        asaSpot.transform.SetParent(cata, false); asaSpot.errand = "q0b"; asaSpot.hideWhenFound = new[] { asa };

        // Old Silas's (q0c): the old psalter, behind a loose stone at the foot of the wall on the dais across the chasm
        // (only the staff's vault reaches it)
        Solid("Loose Stone", cata, new Vector3(25.5f, 7.2f, 23.18f), new Vector3(0.55f, 0.4f, 0.32f), Quaternion.identity, Matte("Cata Loose Stone", new Color(0.55f, 0.50f, 0.44f)));
        var bundle = Solid("Psalter in Oilcloth", cata, new Vector3(25.5f, 7.08f, 23.45f), new Vector3(0.3f, 0.12f, 0.24f), Quaternion.Euler(0, 10, 0), Matte("Oilcloth", new Color(0.30f, 0.28f, 0.20f)));
        Object.DestroyImmediate(bundle.GetComponent<Collider>());
        var psalter = new GameObject("Errand: the old psalter"); psalter.transform.SetParent(cata, false); psalter.transform.position = new Vector3(25.5f, 7f, 24.2f);
        var pp = psalter.AddComponent<LuminarUsePoint>();
        pp.action = LuminarUsePoint.ActionKind.Errand; pp.errand = "q0c"; pp.verb = "Look behind"; pp.label = "a loose stone"; pp.reach = 1.6f;
        cPoints.Add(pp);
        psalter.AddComponent<LuminarErrandSpot>().errand = "q0c";
        psalter.GetComponent<LuminarErrandSpot>().hideWhenFound = new[] { bundle };

        PaintOssuary();

        // ===== the knight, the save, the map =====
        LuminarKnight knight = MakeKnight(new Vector3(0, 0.05f, -1f));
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
        map.dungeon = Cata; map.title = "The Ossuary of the Shepherds"; map.rooms = cRooms.ToArray();
        map.intro = new[] {
            "Cool air, and the smell of old stone and candle-wax. The shepherds of Hearthvale are buried here, shelf above shelf.",
            "The chapel overhead is bound by the dark. The way to it is through the tombs below.",
            "Doors here stay open once opened, and halls stay cleared. Look for small keys, and the map. (Tab shows what you've found.)" };
        BuildHud(knight, interactor, null, mockupLayout: true, questTitle: "Yea, Hath God Said?", questStep: "Find a way up into the chapel");
        // the world's door here, and the sanctum's, so the scenes reach each other
        Save(scene, "HearthvaleCatacombs");
        Debug.Log($"[Luminar] The Ossuary: {cRooms.Count} rooms on the map, {cPoints.Count} things to use, {allClaws.Count} demons.");
    }
}
