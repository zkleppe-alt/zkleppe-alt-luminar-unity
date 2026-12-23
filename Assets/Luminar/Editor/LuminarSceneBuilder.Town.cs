using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Menu 6, the villages after Hearthvale (Tools/world/villages/vkit.py and each village's own .py): the pieces a town
// needs that a farming village doesn't. Simple art for now (Zak, Dec 2026: "mock up the others, keep the art simple and
// when done, do the art"): every piece is the right size, in the right place, and walkable; the detail comes later.
//   keep      a square stone keep of `storeys`, battlements and corner turrets, the town's flag on top
//   gate      a gatehouse: twin towers and the arch between, standing in the town wall (small: an arch only; water: over a beck)
//   forge     the smithy: stone walls, an open front on posts, the hearth and its glow, the anvil, a tall chimney
//   smelter   a tapering stone furnace with its glowing mouth and the bellows-house, the wheel in the water beside it
//   mine      an adit cut into the hill: timbered mouth, dark inside, rails running in (sealed: a bent iron grate)
//   headframe two legs and two stays, the sheave wheel turning, the cage over the shaft, the winch-house
//   shed      an open roof on posts over the picking tables, ore bins
//   slag      a heap of slag or spoil; cart, anvil, brazier, rack, barrels: the small things
//   walls     (layout "walls") a stone curtain wall stepping with the ground, crenellated, round towers at its corners
//   rails     (layout "rails") sleepers and two iron rails following the ground
public static partial class LuminarSceneBuilder
{
    [Serializable] class VWall { public float[] points; public int[] towers; public float height; public bool inner; public float[] tops; }
    [Serializable] class VChapel { public int index; public string general; public string[] door, lines; }

    static VillageLayout layNow;
    static string ChapelFlag => layNow != null && layNow.chapel != null && !string.IsNullOrEmpty(layNow.chapel.general) ? $"chapel:{layNow.chapel.index}" : "chapel:0";

    static Material tStone, tStoneDark, tSlate, tSlag, tGlow, tRust, tDark, tOre;
    static void TownMaterials()
    {
        tStone = Matte("Town Stone", new Color(0.56f, 0.56f, 0.58f));
        tStoneDark = Matte("Town Stone Dark", new Color(0.40f, 0.40f, 0.43f));
        tSlate = Matte("Town Slate", new Color(0.27f, 0.29f, 0.33f));
        tSlag = Matte("Town Slag", new Color(0.17f, 0.16f, 0.17f));
        tRust = Matte("Town Rust", new Color(0.48f, 0.29f, 0.18f));
        tDark = Matte("Town Darkness", new Color(0.02f, 0.02f, 0.025f));
        tOre = Matte("Town Ore", new Color(0.42f, 0.33f, 0.28f));
        tGlow = Glow("Town Forge Glow", new Color(1f, 0.55f, 0.2f), 5f);
    }

    static void Cone(Transform parent, string name, Vector3 at, float diameter, float height, Material m, int sides = 8)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = at;
        go.transform.localScale = new Vector3(diameter, height, diameter);
        go.AddComponent<MeshFilter>().sharedMesh = ConeMesh(sides);
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        go.isStatic = true;
    }

    // A round tower: a solid drum (box collider), its crenels, a conical roof or a brazier
    static void RoundTower(Transform parent, string name, Vector3 at, float d, float h, bool roof)
    {
        Column(parent, name, at, d, h, tStone);
        var col = Solid(name + " Body", parent, at + Vector3.up * h / 2, new Vector3(d * 0.86f, h, d * 0.86f), Quaternion.identity, tStone);
        Object.DestroyImmediate(col.GetComponent<Renderer>()); Object.DestroyImmediate(col.GetComponent<MeshFilter>());
        Column(parent, name + " Batter", at + Vector3.down * 0.5f, d * 1.15f, 2.0f, tStoneDark);
        for (int k = 0; k < 10; k++)
        {
            Quaternion q = Quaternion.Euler(0, k * 36, 0);
            GameObject m = Solid("Merlon", parent, at + Vector3.up * (h + 0.45f) + q * new Vector3(0, 0, d / 2 - 0.25f), new Vector3(0.7f, 0.9f, 0.45f), q, tStone);
            Object.DestroyImmediate(m.GetComponent<Collider>());
        }
        if (roof) Cone(parent, name + " Roof", at + Vector3.up * (h + 0.2f), d * 1.15f, d * 1.1f, tSlate, 10);
    }

    // ---------- the keep ----------
    static void Keep(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.2f);
        int storeys = Mathf.Max(2, b.storeys);
        float W = b.w, D = b.d, H = storeys * 5.0f;
        f.Put("Keep Body", new Vector3(0, H / 2, 0), new Vector3(W, H, D), tStone, default, true, true);
        f.Put("Plinth", new Vector3(0, 0.6f, 0), new Vector3(W + 1.0f, 1.6f, D + 1.0f), tStoneDark);
        foreach (int sx in new[] { -1, 1 })   // pilaster buttresses at the corners
            foreach (int sz in new[] { -1, 1 })
                f.Put("Buttress", new Vector3(sx * (W / 2 + 0.2f), H / 2, sz * (D / 2 + 0.2f)), new Vector3(1.4f, H, 1.4f), tStone);
        for (int s = 1; s < storeys; s++)   // string courses between the storeys
            f.Put("String Course", new Vector3(0, s * 5.0f, 0), new Vector3(W + 0.3f, 0.3f, D + 0.3f), tStoneDark, default, false);
        // battlements, corner turrets, the flag
        for (float x = -W / 2 + 0.5f; x <= W / 2 - 0.4f; x += 1.4f)
            foreach (int sz in new[] { -1, 1 }) f.Put("Merlon", new Vector3(x, H + 0.5f, sz * (D / 2 - 0.3f)), new Vector3(0.8f, 1.0f, 0.6f), tStone, default, false);
        for (float z = -D / 2 + 1.2f; z <= D / 2 - 1.1f; z += 1.4f)
            foreach (int sx in new[] { -1, 1 }) f.Put("Merlon", new Vector3(sx * (W / 2 - 0.3f), H + 0.5f, z), new Vector3(0.6f, 1.0f, 0.8f), tStone, default, false);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                RoundTower(f.root, "Turret", f.World(new Vector3(sx * W / 2, H - 2.5f, sz * D / 2)), 2.6f, 4.0f, true);
        f.Put("Flag Staff", new Vector3(0, H + 3.0f, 0), new Vector3(0.14f, 6.0f, 0.14f), vTimber);
        f.Put("Flag Arm", new Vector3(0.8f, H + 5.8f, 0), new Vector3(1.6f, 0.08f, 0.08f), vTimber, default, false);
        ArmsCloth(f.root, new Vector3(0.8f, H + 5.78f, 0), Quaternion.Euler(0, 90f, 0), 1.5f, 2.0f, villageNow, 12f);
        // the door: a round arch in a deep surround, studded, the arms over it; arrow slits low, lit windows high
        f.Put("Door Surround", new Vector3(0, 2.2f, D / 2 + 0.35f), new Vector3(3.6f, 4.4f, 0.7f), tStoneDark);
        f.Put("Keep Door", new Vector3(0, 1.7f, D / 2 + 0.72f), new Vector3(2.2f, 3.4f, 0.1f), vDoor, default, false);
        for (int k = 0; k < 6; k++) f.Put("Stud", new Vector3(-0.8f + (k % 3) * 0.8f, 1.0f + (k / 3) * 1.6f, D / 2 + 0.79f), new Vector3(0.1f, 0.1f, 0.05f), vIron, default, false);
        ArmsCloth(f.root, new Vector3(0, 6.3f, D / 2 + 0.05f), Quaternion.identity, 1.4f, 1.8f, villageNow, 0f);
        for (int s = 0; s < storeys; s++)
            for (int k = -1; k <= 1; k++)
            {
                if (s == 0 && k == 0) continue;
                f.Put(s == 0 ? "Arrow Slit" : "Window", new Vector3(k * W * 0.3f, 2.6f + s * 5.0f, D / 2 + 0.02f), s == 0 ? new Vector3(0.25f, 1.5f, 0.05f) : new Vector3(0.9f, 1.6f, 0.05f), s == 0 ? vGlass : vLampLit, default, false);
                foreach (int sx in new[] { -1, 1 })
                    f.Put(s == 0 ? "Arrow Slit" : "Window", new Vector3(sx * (W / 2 + 0.02f), 2.6f + s * 5.0f, k * D * 0.3f), s == 0 ? new Vector3(0.05f, 1.5f, 0.25f) : new Vector3(0.05f, 1.6f, 0.9f), s == 0 ? vGlass : vLampLit, default, false);
            }
        f.Put("Steps", new Vector3(0, -0.05f, D / 2 + 1.6f), new Vector3(4.4f, 0.3f, 2.0f), tStoneDark);
        Lantern(f, new Vector3(-2.2f, 3.2f, D / 2 + 0.9f)); Lantern(f, new Vector3(2.2f, 3.2f, D / 2 + 0.9f));
        var dp = DoorPoint(f, new Vector3(0, 0, D / 2 + 1.8f), b.resident, b.lines);
        if (dp != null) points.Add(dp);
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 18f;
    }

    // ---------- the gatehouse ----------
    static void Gatehouse(Transform parent, VBuilding b, Vector3 c, Terrain terrain, float wallH)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w + 6f, b.d, terrain, -1, 0.0f);
        float G = b.w, D = b.d, H = b.small ? wallH : wallH + 2.5f, T = b.small ? 1.6f : 3.4f;
        if (b.water) H = wallH;
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Gate Tower", new Vector3(s * (G / 2 + T / 2), H / 2 - 0.5f, 0), new Vector3(T, H + 1f, D + (b.small ? 0 : 1.2f)), tStone, default, true, true);
            if (!b.small)
                for (int k = 0; k < 3; k++)
                    f.Put("Merlon", new Vector3(s * (G / 2 + T / 2) + (k - 1) * 1.1f, H + 0.45f, D / 2 + 0.3f), new Vector3(0.7f, 0.9f, 0.5f), tStone, default, false);
        }
        float archY = b.water ? 2.2f : (b.small ? 3.0f : 4.6f);
        f.Put("Over the Arch", new Vector3(0, (archY + H) / 2, 0), new Vector3(G + 0.2f, H - archY, D), tStone, default, true, true);
        f.Put("Arch Ring", new Vector3(0, archY - 0.15f, D / 2 + 0.05f), new Vector3(G + 0.4f, 0.4f, 0.2f), tStoneDark, default, false);
        if (b.water)
        {
            for (float x = -G / 2 + 0.3f; x < G / 2; x += 0.45f)   // a grille down into the water
                f.Put("Water Grille", new Vector3(x, archY / 2 - 1.2f, 0), new Vector3(0.08f, archY + 2.4f, 0.08f), vIron, default, false);
            return;
        }
        if (!b.small)
        {
            for (float x = -G / 2 + 0.3f; x < G / 2; x += 0.5f)   // the portcullis, raised: its teeth just showing
                f.Put("Portcullis", new Vector3(x, archY + 0.2f, 0), new Vector3(0.1f, 0.6f, 0.1f), vIron, default, false);
            foreach (int s in new[] { -1, 1 })   // the gates, swung open against the passage walls
                f.Put("Gate Leaf", new Vector3(s * (G / 2 - 0.1f), archY / 2 - 0.2f, -D / 2 + G / 4 + 0.2f), new Vector3(0.18f, archY - 0.4f, G / 2), vDoor, default, true);
            ArmsCloth(f.root, new Vector3(0, H - 0.6f, D / 2 + 0.1f), Quaternion.identity, 1.4f, 1.9f, villageNow, 4f);
            Lantern(f, new Vector3(-G / 2 - 0.4f, archY - 0.6f, D / 2 + 0.4f)); Lantern(f, new Vector3(G / 2 + 0.4f, archY - 0.6f, D / 2 + 0.4f));
        }
        f.Put("Gate Floor", new Vector3(0, -0.05f, 0), new Vector3(G, 0.12f, D), vPaving, default, false);
    }

    // ---------- the curtain wall: pieces that step with the ground, crenellated, towers at the corners ----------
    static void TownWall(Transform parent, VWall w, List<VBuilding> gates, Terrain terrain)
    {
        var root = new GameObject(w.inner ? "Bailey Wall" : "Town Wall").transform;
        root.SetParent(parent, false);
        float H = w.height > 0 ? w.height : 7f, T = 2.2f;
        var pts = new List<Vector3>();
        for (int i = 0; i + 1 < w.points.Length; i += 2) pts.Add(Centre(w.points[i], w.points[i + 1]));
        bool InGate(Vector3 p)
        {
            foreach (VBuilding g in gates)
            {
                Vector3 gc = Centre(g.x, g.z), d = p - gc; d.y = 0;
                Quaternion q = Quaternion.Euler(0, g.yaw, 0);
                Vector3 l = Quaternion.Inverse(q) * d;
                if (Mathf.Abs(l.x) < g.w / 2 + (g.small ? 1.6f : 3.4f) + 0.4f && Mathf.Abs(l.z) < g.d / 2 + 2.0f) return true;
            }
            return false;
        }
        // the wall's top: from the layout's tops (heights above the village at each corner, so it runs level instead of
        // dropping into every hollow), else the ground plus the height
        bool hasTops = w.tops != null && w.tops.Length == pts.Count;
        float TopAt(int seg, float u, float ground) => hasTops
            ? Mathf.Max(villageCentre.y + Mathf.Lerp(w.tops[seg], w.tops[Mathf.Min(seg + 1, pts.Count - 1)], u), ground + H * 0.6f)
            : ground + H;
        const float piece = 2.0f;
        for (int i = 0; i + 1 < pts.Count; i++)
        {
            Vector3 a = pts[i], bb = pts[i + 1], dir = bb - a; dir.y = 0;
            float len = dir.magnitude; dir /= len;
            Quaternion q = Quaternion.LookRotation(dir, Vector3.up);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / piece));
            for (int k = 0; k < n; k++)
            {
                Vector3 p = a + dir * ((k + 0.5f) * len / n);
                if (InGate(p)) continue;
                float g = GroundAt(terrain, p);
                // the river runs under the wall at the water gate: no wall in the water
                if (g < villageCentre.y - 2.2f && InGate(p + dir * 4f)) continue;
                float lo = Mathf.Min(g, GroundAt(terrain, p - dir * len / n / 2), GroundAt(terrain, p + dir * len / n / 2));
                float top = TopAt(i, (k + 0.5f) / n, g), h = top - lo + 1.0f;
                Solid("Wall", root, new Vector3(p.x, lo - 1.0f + h / 2, p.z), new Vector3(T, h, len / n + 0.05f), q, tStone);
                GameObject walk = Solid("Wall-walk", root, new Vector3(p.x, top + 0.05f, p.z), new Vector3(T + 0.2f, 0.12f, len / n + 0.05f), q, tStoneDark);
                Object.DestroyImmediate(walk.GetComponent<Collider>());
                if (k % 2 == 0)
                {
                    GameObject m = Solid("Merlon", root, new Vector3(p.x, top + 0.55f, p.z) + q * new Vector3(T / 2 - 0.25f, 0, 0) * (w.inner ? -1 : 1), new Vector3(0.45f, 1.0f, 0.9f), q, tStone);
                    Object.DestroyImmediate(m.GetComponent<Collider>());
                }
            }
        }
        if (w.towers != null)
            foreach (int ti in w.towers)
            {
                if (ti < 0 || ti >= pts.Count || InGate(pts[ti])) continue;
                Vector3 p = pts[ti]; float g = GroundAt(terrain, p);
                bool corner = ti == 0 || ti == pts.Count - 1 || ti % 3 == 0;
                float tTop = TopAt(Mathf.Min(ti, pts.Count - 2), ti == pts.Count - 1 ? 1f : 0f, g) + 3.0f;   // three metres over the wall-walk
                RoundTower(root, "Wall Tower", new Vector3(p.x, g - 1.0f, p.z), w.inner ? 4.2f : 5.6f, tTop - g + 1.0f, corner);
                if (!corner)
                {
                    Vector3 top = new Vector3(p.x, tTop + 0.1f, p.z);
                    Solid("Brazier", root, top, new Vector3(0.8f, 0.5f, 0.8f), Quaternion.identity, vIron);
                    var fire = Solid("Brazier Fire", root, top + Vector3.up * 0.35f, new Vector3(0.55f, 0.3f, 0.55f), Quaternion.identity, tGlow);
                    Object.DestroyImmediate(fire.GetComponent<Collider>());
                }
            }
    }

    // ---------- rails ----------
    static void Rails(Transform parent, VLane r, Terrain terrain)
    {
        var root = new GameObject("Rails").transform;
        root.SetParent(parent, false);
        var pts = new List<Vector3>();
        for (int i = 0; i + 1 < r.points.Length; i += 2) pts.Add(Centre(r.points[i], r.points[i + 1]));
        for (int i = 0; i + 1 < pts.Count; i++)
        {
            Vector3 a = pts[i], b = pts[i + 1], dir = b - a; dir.y = 0;
            float len = dir.magnitude; dir /= len;
            for (float s = 0.3f; s < len; s += 0.8f)   // sleepers, each on its own ground
            {
                Vector3 p = a + dir * s; p.y = GroundAt(terrain, p);
                GameObject sl = Solid("Sleeper", root, p + Vector3.up * 0.06f, new Vector3(1.6f, 0.12f, 0.24f), Quaternion.LookRotation(dir), vLogDark);
                Object.DestroyImmediate(sl.GetComponent<Collider>());
            }
            const float step = 1.6f;
            for (float s = 0; s < len; s += step)   // the two rails, in short lengths that follow the ground
            {
                float e = Mathf.Min(len, s + step);
                Vector3 p0 = a + dir * s, p1 = a + dir * e; p0.y = GroundAt(terrain, p0) + 0.2f; p1.y = GroundAt(terrain, p1) + 0.2f;
                Quaternion q = Quaternion.LookRotation(p1 - p0, Vector3.up);
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 off = Quaternion.LookRotation(dir) * new Vector3(side * 0.55f, 0, 0);
                    GameObject rail = Solid("Rail", root, (p0 + p1) / 2 + off, new Vector3(0.08f, 0.1f, (p1 - p0).magnitude + 0.02f), q, vIron);
                    Object.DestroyImmediate(rail.GetComponent<Collider>());
                }
            }
        }
    }

    // ---------- the forge ----------
    static void Forge(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.15f);
        float W = b.w, D = b.d, H = 5.2f, t = 0.6f;
        f.Put("Floor", new Vector3(0, -0.05f, 0), new Vector3(W, 0.12f, D), vHearthStone);
        f.Put("Wall Back", new Vector3(0, H / 2, -D / 2 + t / 2), new Vector3(W, H, t), tStone, default, true, true);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Wall Side", new Vector3(s * (W / 2 - t / 2), H / 2, -D * 0.15f), new Vector3(t, H, D * 0.7f), tStone, default, true, true);
            f.Put("Front Post", new Vector3(s * (W / 2 - 0.3f), H / 2, D / 2 - 0.3f), new Vector3(0.5f, H, 0.5f), vLogDark);
        }
        f.Put("Front Post", new Vector3(0, H / 2, D / 2 - 0.3f), new Vector3(0.5f, H, 0.5f), vLogDark);
        f.Put("Lintel", new Vector3(0, H - 0.25f, D / 2 - 0.3f), new Vector3(W, 0.5f, 0.5f), vLogDark, default, false);
        float rise = D * 0.4f;
        Gable(f, "Gables", H, W, rise, D, tStone, true);
        Roof(f, H, rise, W, D, 0.6f, tSlate, true);
        // the great hearth on the back wall, its chimney up through the roof, the glow
        f.Put("Hearth", new Vector3(0, 0.6f, -D / 2 + 1.6f), new Vector3(3.2f, 1.2f, 2.2f), vHearthStone);
        f.Put("Coals", new Vector3(0, 1.25f, -D / 2 + 1.6f), new Vector3(2.4f, 0.12f, 1.4f), tGlow, default, false);
        f.Put("Hood", new Vector3(0, 3.4f, -D / 2 + 1.3f), new Vector3(3.0f, 1.6f, 1.6f), tStoneDark, default, false);
        f.Put("Chimney", new Vector3(0, (H + rise + 3f) / 2 + 1.5f, -D / 2 + 0.9f), new Vector3(2.0f, H + rise, 1.6f), tStone);
        var glow = new GameObject("Forge Light").AddComponent<Light>();
        glow.transform.SetParent(f.root, false); glow.transform.localPosition = new Vector3(0, 2.0f, -D / 2 + 2.6f);
        glow.type = LightType.Point; glow.range = 11f; glow.intensity = 2.4f; glow.color = new Color(1f, 0.55f, 0.25f); glow.shadows = LightShadows.None;
        // the anvil, the quench trough, the bellows, tools and stock
        Anvil(f, new Vector3(-1.0f, 0, 0.6f), 1f);
        f.Put("Quench Trough", new Vector3(W / 2 - 1.4f, 0.45f, 0.2f), new Vector3(0.9f, 0.9f, 2.0f), vTimber);
        f.Put("Quench Water", new Vector3(W / 2 - 1.4f, 0.88f, 0.2f), new Vector3(0.7f, 0.04f, 1.8f), vWater, default, false);
        f.Put("Bellows", new Vector3(-2.4f, 1.0f, -D / 2 + 1.6f), new Vector3(1.4f, 0.6f, 1.0f), vDoor, new Vector3(0, 0, 12));
        f.Put("Tool Rack", new Vector3(-W / 2 + 0.4f, 2.0f, -0.6f), new Vector3(0.1f, 1.4f, 2.4f), vPlank, default, false);
        for (int k = 0; k < 5; k++) f.Put("Tongs", new Vector3(-W / 2 + 0.5f, 2.0f, -1.4f + k * 0.4f), new Vector3(0.06f, 1.0f, 0.06f), vIron, default, false);
        for (int k = 0; k < 4; k++) f.Put("Bar Stock", new Vector3(W / 2 - 1.0f, 0.15f + k * 0.12f, -D / 2 + 1.5f), new Vector3(1.4f, 0.1f, 0.1f), tRust, new Vector3(0, k * 8, 0), false);
        Barrel(f, new Vector3(W / 2 - 0.8f, 0, D / 2 + 0.6f)); Barrel(f, new Vector3(-W / 2 + 0.8f, 0, D / 2 + 0.8f));
        var dp = DoorPoint(f, new Vector3(0, 0, D / 2 + 0.8f), b.resident, b.lines);
        if (dp != null) { dp.verb = "Talk to"; points.Add(dp); }
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 12f;
    }

    static void Anvil(Frame f, Vector3 at, float s)
    {
        f.Put("Anvil Block", at + Vector3.up * 0.35f * s, new Vector3(0.6f, 0.7f, 0.6f) * s, vLogDark);
        f.Put("Anvil", at + Vector3.up * 0.82f * s, new Vector3(0.9f, 0.26f, 0.4f) * s, vIron);
        f.Put("Anvil Horn", at + new Vector3(0.6f, 0.85f, 0) * s, new Vector3(0.36f, 0.16f, 0.2f) * s, vIron, new Vector3(0, 0, -8), false);
    }

    // ---------- the smelter ----------
    static void Smelter(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.15f);
        float W = b.w * 0.6f;
        for (int k = 0; k < 6; k++)   // a tapering stack
        {
            float s = W * (1f - k * 0.1f);
            f.Put("Furnace", new Vector3(-b.w * 0.15f, 0.9f + k * 1.6f, 0), new Vector3(s, 1.7f, s), k % 2 == 0 ? tStone : tStoneDark);
        }
        f.Put("Furnace Mouth", new Vector3(-b.w * 0.15f, 0.9f, W / 2 + 0.03f), new Vector3(1.2f, 1.0f, 0.06f), tGlow, default, false);
        f.Put("Tap Channel", new Vector3(-b.w * 0.15f, 0.08f, W / 2 + 1.2f), new Vector3(0.5f, 0.1f, 2.0f), tGlow, default, false);
        var glow = new GameObject("Furnace Light").AddComponent<Light>();
        glow.transform.SetParent(f.root, false); glow.transform.localPosition = new Vector3(-b.w * 0.15f, 1.2f, W / 2 + 1.4f);
        glow.type = LightType.Point; glow.range = 9f; glow.intensity = 2f; glow.color = new Color(1f, 0.5f, 0.2f); glow.shadows = LightShadows.None;
        // the bellows-house on the water side, its roof sloping off the furnace
        f.Put("Bellows House", new Vector3(b.w * 0.28f, 1.6f, 0), new Vector3(b.w * 0.4f, 3.2f, b.d * 0.7f), vPlank, default, true, true);
        f.Put("Bellows Roof", new Vector3(b.w * 0.28f, 3.4f, 0), new Vector3(b.w * 0.46f, 0.18f, b.d * 0.8f), tSlate, new Vector3(0, 0, 14));
        f.Put("Ore Heap", new Vector3(-b.w * 0.4f, 0.4f, b.d * 0.4f), new Vector3(1.8f, 0.8f, 1.4f), tOre, new Vector3(0, 25, 0));
        f.Put("Charcoal Heap", new Vector3(b.w * 0.05f, 0.35f, b.d * 0.45f), new Vector3(1.4f, 0.7f, 1.2f), tSlag, new Vector3(0, -15, 0));
        if (b.wheel != null && b.wheel.Length == 2) WaterWheel(f.root, Centre(b.wheel[0], b.wheel[1]), f.World(new Vector3(b.w * 0.28f, 0, 0)), terrain);
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 10f;
    }

    // ---------- the mine: an adit into the hill ----------
    static void Mine(Transform parent, VBuilding b, Vector3 c, Terrain terrain, List<LuminarUsePoint> points)
    {
        // stands on the ground in front of the mouth; the hill rises behind it
        Vector3 front = c + Quaternion.Euler(0, b.yaw, 0) * new Vector3(0, 0, b.d / 2);
        front.y = GroundAt(terrain, front);
        var t = new GameObject(b.name).transform;
        t.SetParent(parent, false); t.SetPositionAndRotation(front, Quaternion.Euler(0, b.yaw, 0));
        var f = new Frame { root = t, floor = front.y };
        float G = 3.4f, Hh = 3.6f, L = 9f;
        // the passage running into the hill: dark walls, a floor, a roof (the hill covers it)
        f.Put("Adit Floor", new Vector3(0, -0.05f, -L / 2), new Vector3(G + 1.0f, 0.2f, L), tStoneDark);
        foreach (int s in new[] { -1, 1 }) f.Put("Adit Wall", new Vector3(s * (G / 2 + 0.6f), Hh / 2, -L / 2), new Vector3(1.2f, Hh + 0.4f, L), tStoneDark, default, true, true);
        f.Put("Adit Roof", new Vector3(0, Hh + 0.6f, -L / 2), new Vector3(G + 2.4f, 1.2f, L), tStoneDark, default, true, true);
        f.Put("Darkness", new Vector3(0, Hh / 2, -L + 0.2f), new Vector3(G, Hh, 0.2f), tDark, default, true, true);
        f.Put("Rock Face", new Vector3(0, Hh + 2.0f, -0.6f), new Vector3(G + 6f, 4.5f, 2.0f), tStoneDark, new Vector3(-12, 0, 0));
        // the timbered mouth
        foreach (int s in new[] { -1, 1 }) f.Put("Adit Post", new Vector3(s * (G / 2 + 0.15f), Hh / 2, 0.1f), new Vector3(0.4f, Hh, 0.4f), vLogDark);
        f.Put("Adit Cap", new Vector3(0, Hh + 0.2f, 0.1f), new Vector3(G + 1.2f, 0.45f, 0.5f), vLogDark);
        for (float z = -1.5f; z > -L + 1; z -= 2.2f)
        {
            foreach (int s in new[] { -1, 1 }) f.Put("Set Post", new Vector3(s * (G / 2 - 0.15f), Hh / 2, z), new Vector3(0.25f, Hh, 0.25f), vLogDark, default, false);
            f.Put("Set Cap", new Vector3(0, Hh - 0.15f, z), new Vector3(G, 0.3f, 0.3f), vLogDark, default, false);
        }
        for (float z = 0.5f; z > -L + 0.6f; z -= 0.8f)   // the rails run in
        {
            f.Put("Sleeper", new Vector3(0, 0.07f, z), new Vector3(1.6f, 0.12f, 0.24f), vLogDark, default, false);
            foreach (int s in new[] { -1, 1 }) f.Put("Rail", new Vector3(s * 0.55f, 0.18f, z), new Vector3(0.08f, 0.1f, 0.82f), vIron, default, false);
        }
        var lamp = new GameObject("Lamp Light").AddComponent<Light>();
        lamp.transform.SetParent(t, false); lamp.transform.localPosition = new Vector3(0, 2.6f, -L + 1.4f);
        lamp.type = LightType.Point; lamp.range = 5f; lamp.intensity = 1.2f; lamp.color = new Color(1f, 0.7f, 0.4f); lamp.shadows = LightShadows.None;
        f.Put("Far Lamp", new Vector3(0, 2.6f, -L + 1.2f), new Vector3(0.2f, 0.25f, 0.2f), vLampLit, default, false);
        if (b.@sealed)
        {
            // the grate across the mouth, bent outward at the middle; the board and its words
            for (float x = -G / 2 + 0.2f; x < G / 2; x += 0.32f)
            {
                float bow = Mathf.Max(0, 1f - Mathf.Abs(x) / (G / 2)) * 0.5f;
                f.Put("Grate Bar", new Vector3(x, Hh / 2, 0.15f + bow * 0.5f), new Vector3(0.07f, Hh, 0.07f), vIron, new Vector3(-bow * 10f, 0, 0));
            }
            for (int k = 0; k < 3; k++) f.Put("Grate Rail", new Vector3(0, 0.6f + k * 1.2f, 0.25f + (k == 1 ? 0.25f : 0.1f)), new Vector3(G, 0.08f, 0.08f), vIron, default, false);
            f.Put("Sign Post", new Vector3(G / 2 + 1.4f, 0.9f, 1.4f), new Vector3(0.14f, 1.8f, 0.14f), vTimber);
            f.Put("Sign Board", new Vector3(G / 2 + 1.4f, 1.6f, 1.47f), new Vector3(1.4f, 0.7f, 0.06f), vPlank, default, false);
            var u = new GameObject("The Grate").AddComponent<LuminarUsePoint>();
            u.transform.SetParent(t, false); u.transform.localPosition = new Vector3(0, 0, 1.4f);
            u.action = LuminarUsePoint.ActionKind.Talk; u.label = b.name; u.verb = "Look at"; u.speaker = b.name; u.reach = 2.6f;
            u.lines = b.lines;
            points.Add(u);
        }
        else
        {
            Lantern(f, new Vector3(G / 2 + 0.3f, Hh - 0.4f, 0.4f));
            f.Put("Ore Cart", new Vector3(0, 0.75f, 1.6f), new Vector3(1.2f, 0.8f, 1.6f), tRust);
            f.Put("Ore", new Vector3(0, 1.2f, 1.6f), new Vector3(1.0f, 0.3f, 1.4f), tOre, default, false);
        }
        var place = t.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 12f;
    }

    // ---------- the headframe over the shaft, and its winch-house ----------
    static void Headframe(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.1f);
        float H = 12f;
        f.Put("Shaft Collar", new Vector3(0, 0.3f, 0), new Vector3(3.6f, 0.6f, 3.6f), vLogDark);
        f.Put("Shaft", new Vector3(0, 0.62f, 0), new Vector3(2.6f, 0.04f, 2.6f), tDark, default, false);
        foreach (int s in new[] { -1, 1 })
        {
            f.Put("Leg", new Vector3(s * 1.6f, H / 2, 0), new Vector3(0.4f, H, 0.4f), vLog, new Vector3(0, 0, -s * 4));
            f.Put("Stay", new Vector3(s * 1.4f, H * 0.45f, -3.2f), new Vector3(0.34f, H * 0.95f, 0.34f), vLog, new Vector3(-30, 0, 0), false);
        }
        for (float y = 3f; y < H; y += 3f) f.Put("Brace", new Vector3(0, y, 0), new Vector3(3.4f - y * 0.04f, 0.24f, 0.24f), vLogDark, default, false);
        var wheel = new GameObject("Sheave Wheel").transform;
        wheel.SetParent(f.root, false); wheel.localPosition = new Vector3(0, H + 0.4f, 0); wheel.localRotation = Quaternion.Euler(0, 90, 90);
        var sheave = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(sheave.GetComponent<Collider>());
        sheave.name = "Sheave"; sheave.transform.SetParent(wheel, false); sheave.transform.localScale = new Vector3(2.2f, 0.1f, 2.2f);
        sheave.GetComponent<Renderer>().sharedMaterial = vIron;
        wheel.gameObject.isStatic = false;
        wheel.gameObject.AddComponent<LuminarSpin>().degreesPerSecond = new Vector3(0, 40f, 0);
        f.Put("Rope", new Vector3(0, H / 2 + 0.6f, 0.9f), new Vector3(0.05f, H - 1.2f, 0.05f), vStraw, default, false);
        f.Put("Cage", new Vector3(0, 1.8f, 0), new Vector3(1.6f, 2.2f, 1.6f), vIron, default, false);
        // the winch-house behind
        f.Put("Winch House", new Vector3(0, 1.6f, -b.d / 2 - 1.0f), new Vector3(3.6f, 3.2f, 3.0f), tStone, default, true, true);
        f.Put("Winch Roof", new Vector3(0, 3.35f, -b.d / 2 - 1.0f), new Vector3(4.0f, 0.2f, 3.4f), tSlate, new Vector3(10, 0, 0));
        f.Put("Rope to Wheel", new Vector3(0, H * 0.55f, -b.d / 4 - 0.5f), new Vector3(0.05f, 0.05f, Mathf.Sqrt(H * H + 25f)), vStraw, new Vector3(-62, 0, 0), false);
    }

    // ---------- the sorting shed, slag heaps, and the small things ----------
    static void SortingShed(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.1f);
        float W = b.w, D = b.d;
        for (int i = -1; i <= 1; i++)
            foreach (int s in new[] { -1, 1 })
                f.Put("Shed Post", new Vector3(i * (W / 2 - 0.2f), 1.8f, s * (D / 2 - 0.2f)), new Vector3(0.3f, 3.6f, 0.3f), vLogDark);
        Roof(f, 3.6f, 1.4f, W, D, 0.5f, tSlate, false);
        for (int k = 0; k < 2; k++)
        {
            f.Put("Picking Table", new Vector3((k - 0.5f) * W * 0.45f, 0.45f, 0), new Vector3(W * 0.38f, 0.9f, 1.2f), vPlank);
            f.Put("Ore", new Vector3((k - 0.5f) * W * 0.45f, 0.95f, 0), new Vector3(W * 0.3f, 0.1f, 0.9f), tOre, default, false);
        }
        Material[] bins = { Matte("Ore Copper", new Color(0.30f, 0.52f, 0.42f)), Matte("Ore Iron", new Color(0.56f, 0.26f, 0.18f)), Matte("Ore Galena", new Color(0.46f, 0.47f, 0.50f)) };
        for (int k = 0; k < 3; k++)
        {
            f.Put("Ore Bin", new Vector3(-W / 2 + 1.2f + k * 1.8f, 0.5f, D / 2 + 1.2f), new Vector3(1.5f, 1.0f, 1.2f), vPlank);
            f.Put("Sorted Ore", new Vector3(-W / 2 + 1.2f + k * 1.8f, 1.02f, D / 2 + 1.2f), new Vector3(1.3f, 0.12f, 1.0f), bins[k], default, false);
        }
    }

    static void SlagHeap(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        float g = GroundAt(terrain, c);
        var t = new GameObject(b.name).transform; t.SetParent(parent, false); t.position = new Vector3(c.x, g, c.z);
        Cone(t, "Heap", new Vector3(c.x, g - 0.4f, c.z), Mathf.Max(b.w, b.d), Mathf.Min(b.w, b.d) * 0.45f, b.name.Contains("Spoil") ? tOre : tSlag, 9);
        var col = Solid("Heap Body", t, new Vector3(c.x, g + 0.6f, c.z), new Vector3(b.w * 0.55f, 1.6f, b.d * 0.55f), Quaternion.Euler(0, b.yaw, 0), tSlag);
        Object.DestroyImmediate(col.GetComponent<Renderer>()); Object.DestroyImmediate(col.GetComponent<MeshFilter>());
    }

    static void TownSmall(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.02f);
        switch (b.kind)
        {
            case "anvil":   // the town's monument: the great anvil on its plinth, hammers crossed on the steps
                f.Put("Plinth", new Vector3(0, 0.4f, 0), new Vector3(b.w + 1.2f, 0.8f, b.d + 1.2f), tStone);
                f.Put("Plinth Top", new Vector3(0, 1.0f, 0), new Vector3(b.w, 0.4f, b.d), tStoneDark);
                f.Put("Great Anvil", new Vector3(0, 1.7f, 0), new Vector3(b.w * 0.8f, 1.0f, b.d * 0.5f), vIron);
                f.Put("Great Anvil Horn", new Vector3(b.w * 0.55f, 1.85f, 0), new Vector3(b.w * 0.35f, 0.45f, b.d * 0.3f), vIron, new Vector3(0, 0, -10), false);
                f.Put("Great Anvil Waist", new Vector3(0, 1.3f, 0), new Vector3(b.w * 0.45f, 0.4f, b.d * 0.35f), vIron, default, false);
                foreach (int s in new[] { -1, 1 }) f.Put("Hammer", new Vector3(s * 0.4f, 0.86f, b.d / 2 + 0.4f), new Vector3(0.12f, 0.06f, 1.4f), vTimber, new Vector3(0, s * 35, 0), false);
                break;
            case "brazier":
                f.Put("Brazier Stand", new Vector3(0, 0.6f, 0), new Vector3(0.18f, 1.2f, 0.18f), vIron);
                f.Put("Brazier Bowl", new Vector3(0, 1.3f, 0), new Vector3(0.8f, 0.3f, 0.8f), vIron, default, false);
                f.Put("Brazier Fire", new Vector3(0, 1.5f, 0), new Vector3(0.55f, 0.3f, 0.55f), tGlow, default, false);
                Lantern(f, new Vector3(0, 1.7f, 0), 8f);
                break;
            case "rack":
                foreach (int s in new[] { -1, 1 }) f.Put("Rack Post", new Vector3(s * b.w / 2, 0.9f, 0), new Vector3(0.12f, 1.8f, 0.12f), vLogDark);
                f.Put("Rack Bar", new Vector3(0, 1.5f, 0), new Vector3(b.w, 0.1f, 0.1f), vLogDark, default, false);
                for (int k = 0; k < 5; k++) f.Put("Spear", new Vector3(-b.w / 2 + 0.3f + k * (b.w - 0.6f) / 4, 1.1f, 0.08f), new Vector3(0.05f, 2.2f, 0.05f), vTimber, new Vector3(-6, 0, 0), false);
                break;
            case "barrels":
                Barrel(f, new Vector3(-0.4f, 0, 0)); Barrel(f, new Vector3(0.4f, 0, 0.2f)); Barrel(f, new Vector3(0, 0, -0.5f));
                break;
            case "cart":
                f.Put("Cart Body", new Vector3(0, 0.75f, 0), new Vector3(1.2f, 0.8f, 1.6f), tRust);
                f.Put("Cart Ore", new Vector3(0, 1.2f, 0), new Vector3(1.0f, 0.3f, 1.4f), tOre, default, false);
                foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 })
                        f.Put("Cart Wheel", new Vector3(s * 0.62f, 0.25f, e * 0.55f), new Vector3(0.08f, 0.5f, 0.5f), vIron, default, false);
                break;
        }
    }
}
