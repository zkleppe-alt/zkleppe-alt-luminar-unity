using System.Collections.Generic;
using UnityEngine;

// Every door can be walked in at, and everybody stands on the floor. A building's floor lies level with the highest ground under it, so on a hill its doorstep hangs over the lower ground: here
// steps (or a ramp, where carts and horses go) are laid from each door down to wherever the ground is. And once a town stands, everyone in it is set on the floor that's really under them, clear of the
// furniture. Tools/art/valley/Audit.cs.txt walks every town, door by door, and lists what's wrong.
public static partial class LuminarSceneBuilder
{
    sealed class Slab { public Transform t; public Matrix4x4 inv; public Vector3 c, s; public float x0, x1, z0, z1; public bool solid; }
    static readonly Dictionary<(int, int), List<Slab>> slabs = new Dictionary<(int, int), List<Slab>>();
    struct WayIn { public Transform root; public Vector3 at, way; public float width; public bool ramp; }
    static readonly List<WayIn> waysIn = new List<WayIn>();   // openings without a door that swings: gates, barns, the sawmill's deck
    static void Way(Frame f, Vector3 at, Vector3 way, float width, bool ramp) => waysIn.Add(new WayIn { root = f.root, at = f.World(at), way = f.root.rotation * way, width = width, ramp = ramp });

    static bool Underfoot(string n) => n.Contains("Rug") || n.Contains("Runner") || n.Contains("Hearthstone") || n.Contains("Paving") || n.Contains("Floor") || n.Contains("Deck") || n.Contains("Inlaid") || n.Contains("Threshold");
    static readonly string[] footings = { "Step", "Footing", "Plinth", "Dais", "Podium", "Boardwalk", "Platform", "Walk", "Porch", "Kerb", "Ramp", "Stage", "Terrace", "Body", "Sill", "T-Head", "Balcony", "Landing", "Roof Deck", "Breakwater", "Quay", "Tower Top", "Bridge", "Hull" };   // what people stand on, besides floors: never a table, a chest or a loom
    static bool Standing(string n) { if (Underfoot(n)) return true; foreach (var w in footings) if (n.Contains(w)) return true; return false; }

    static void AddSlab(Transform t, Vector3 c, Vector3 s, bool solid)
    {
        var o = new Slab { t = t, inv = t.worldToLocalMatrix, c = c, s = s, solid = solid, x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f };
        for (int k = 0; k < 8; k++) { Vector3 p = t.TransformPoint(c + new Vector3(((k & 1) - 0.5f) * s.x, ((k >> 1 & 1) - 0.5f) * s.y, ((k >> 2) - 0.5f) * s.z)); o.x0 = Mathf.Min(o.x0, p.x); o.x1 = Mathf.Max(o.x1, p.x); o.z0 = Mathf.Min(o.z0, p.z); o.z1 = Mathf.Max(o.z1, p.z); }
        if (o.x1 - o.x0 > 300f || o.z1 - o.z0 > 300f) return;
        for (int i = Mathf.FloorToInt(o.x0 / 3f); i <= Mathf.FloorToInt(o.x1 / 3f); i++)
            for (int j = Mathf.FloorToInt(o.z0 / 3f); j <= Mathf.FloorToInt(o.z1 / 3f); j++)
            { var key = (i, j); if (!slabs.TryGetValue(key, out var l)) slabs[key] = l = new List<Slab>(); l.Add(o); }
    }

    static void Survey(Transform root)
    {
        slabs.Clear();
        foreach (var bc in root.GetComponentsInChildren<BoxCollider>(true))
        {
            if (bc.isTrigger || bc.GetComponentInParent<LuminarRig>() != null) continue;
            if (bc.transform.parent != null && bc.transform.parent.name == "Door Hinge") continue;   // it swings out of the way
            AddSlab(bc.transform, bc.size.x > 0f ? bc.center : Vector3.zero, bc.size.x > 0f ? bc.size : Vector3.one, true);
        }
        foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))   // a rug or a paving laid on the floor: nothing to bump into, but feet belong on it
        {
            if (!Underfoot(mr.gameObject.name) || mr.GetComponent<Collider>() != null) continue; var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh != null && mf.sharedMesh.name != "Cube") continue;
            AddSlab(mr.transform, Vector3.zero, Vector3.one, false);
        }
    }

    // where a plumb line through (x, z) goes in and out of it
    static bool Through(Slab o, float x, float z, out float lo, out float hi)
    {
        lo = -1e9f; hi = 1e9f; if (x < o.x0 || x > o.x1 || z < o.z0 || z > o.z1) return false;
        Vector3 e = o.inv.MultiplyPoint3x4(new Vector3(x, 0, z)) - o.c, d = o.inv.MultiplyVector(Vector3.up);
        for (int k = 0; k < 3; k++)
        {
            float p = k == 0 ? e.x : k == 1 ? e.y : e.z, v = k == 0 ? d.x : k == 1 ? d.y : d.z, half = (k == 0 ? o.s.x : k == 1 ? o.s.y : o.s.z) / 2f;
            if (Mathf.Abs(v) < 1e-7f) { if (Mathf.Abs(p) > half) return false; continue; }
            float a = (-half - p) / v, b = (half - p) / v; if (a > b) { float w = a; a = b; b = w; } lo = Mathf.Max(lo, a); hi = Mathf.Min(hi, b);
        }
        return hi > lo;
    }
    static readonly List<Slab> none = new List<Slab>();
    static List<Slab> Near(float x, float z) => slabs.TryGetValue((Mathf.FloorToInt(x / 3f), Mathf.FloorToInt(z / 3f)), out var l) ? l : none;

    // the highest thing to stand on there, no higher than 'most'
    static float TopAt(Terrain terrain, Vector3 p, float most) { float top = GroundAt(terrain, p); foreach (var o in Near(p.x, p.z)) if (o.solid && Through(o, p.x, p.z, out _, out float hi) && hi <= most && hi > top) top = hi; return top; }

    // ---------- the doors ----------

    static void MakeWaysIn(Transform root, Terrain terrain)
    {
        Survey(root);
        foreach (var d in root.GetComponentsInChildren<LuminarSwingDoor>(true)) if (d.transform.parent != null) waysIn.Add(new WayIn { root = d.transform.parent, at = d.transform.position, way = d.transform.rotation * Vector3.forward, width = 0f });
        foreach (var w in waysIn) if (w.root != null) Steps(w, terrain);
        waysIn.Clear();
    }

    static void Steps(WayIn w, Terrain terrain)
    {
        float y = w.at.y, edge = -1f, turf = 0f, most = w.ramp ? 0.12f : 0.26f; Vector3 side = Vector3.Cross(Vector3.up, w.way); float last = y;
        for (float s = 0.5f; s < 9f; s += 0.05f)   // out along the porch or the doorstep to where it ends
        {
            float top = TopAt(terrain, w.at + w.way * s, last + 0.45f);
            turf = top - GroundAt(terrain, w.at + w.way * s) < 0.02f ? turf + 0.05f : 0f; if (turf > 1.5f) return;   // out on the grass a good way: what falls away beyond is only the hill (steps used to be laid there, up to a fence)
            if (top > last + 0.27f && top < last + 0.45f)   // onto something a little higher (a boardwalk): one step up to it
            { Vector3 p = w.at + w.way * (s - 0.17f); Solid("Door Step", w.root, new Vector3(p.x, (last + top) / 2f - 0.3f, p.z), new Vector3(1.8f, 0.6f, 0.34f), Quaternion.LookRotation(w.way), vDarkStone); last = top; continue; }
            if (last - top > most)
            {
                float over = 0f; for (float u = 0.05f; u <= 0.5f && over == 0f; u += 0.05f) if (Mathf.Abs(TopAt(terrain, w.at + w.way * (s + u), last + 0.27f) - last) <= 0.27f) over = u;   // only a crack before the next stone: filled
                if (over == 0f) { edge = s; break; }
                Vector3 g = w.at + w.way * (s + over / 2f - 0.03f); Solid("Door Step", w.root, new Vector3(g.x, last - 0.15f, g.z), new Vector3(1.8f, 0.3f, over + 0.04f), Quaternion.LookRotation(w.way), vDarkStone); s += over; continue;
            }
            last = top;
        }
        if (edge < 0f) return; y = last;
        float half = w.width / 2f; if (half <= 0f) { half = 0.6f; while (half < 2.1f && Mathf.Abs(TopAt(terrain, w.at + w.way * (edge - 0.12f) + side * (half + 0.1f), y + 0.1f) - y) < 0.06f && Mathf.Abs(TopAt(terrain, w.at + w.way * (edge - 0.12f) - side * (half + 0.1f), y + 0.1f) - y) < 0.06f) half += 0.1f; }
        float Low(float s) { float g = float.MaxValue; for (int k = -1; k <= 1; k++) g = Mathf.Min(g, TopAt(terrain, w.at + w.way * s + side * (k * half * 0.9f), y)); return g; }
        Quaternion turn = Quaternion.LookRotation(w.way);
        if (w.ramp)
        {
            float run = 0.6f; while (run < 16f && y - run * 0.28f > Low(edge + run) + 0.02f) run += 0.1f; float drop = y - Low(edge + run) + 0.05f, len = Mathf.Sqrt(run * run + drop * drop), tilt = Mathf.Atan2(drop, run) * Mathf.Rad2Deg;
            Vector3 mid = w.at + w.way * (edge - 0.05f + run / 2f); mid.y = y - drop / 2f; Quaternion q = turn * Quaternion.Euler(tilt, 0, 0);
            Solid("Way In Ramp", w.root, mid - q * Vector3.up * 0.6f, new Vector3(half * 2f, 1.2f, len + 0.1f), q, vPaving); return;
        }
        int Flight(Vector3 from, Vector3 to, float wide, float begin, bool lay)   // down from there to the ground: how many steps
        {
            Vector3 across = Vector3.Cross(Vector3.up, to); float Under(float s) { float g = float.MaxValue; for (int k = -1; k <= 1; k++) g = Mathf.Min(g, TopAt(terrain, from + to * s + across * (k * wide * 0.9f), y)); return g; }
            float down = 0f, at = begin; for (int k = 1; k <= 60; k++)
            {
                float rise = k < 6 ? 0.19f : 0.25f, tread = k < 6 ? 0.34f : 0.31f;   // a long flight is steeper, or it would never catch up with the hill
                down += rise; float s = at + tread / 2f, top = y - down, g = Under(s); at += tread; if (top - g < 0.02f) return k;
                if (lay) { Vector3 p = from + to * s; Solid("Door Step", w.root, new Vector3(p.x, (top + g - 0.5f) / 2f, p.z), new Vector3(wide * 2f, top - g + 0.5f, tread + 0.02f), Quaternion.LookRotation(to), vDarkStone); }
                if (top - Under(at + 0.12f) <= 0.24f) return k;
            }
            return 99;
        }
        int ahead = Flight(w.at, w.way, half, edge, false); if (ahead > 24)   // straight on it's a long way down the hill: to one side of the doorstep instead, if that's shorter
        {
            Vector3 stand = w.at + w.way * (edge - 0.75f); int best = ahead - 4, which = 0; float from = 0f; foreach (int s in new[] { -1, 1 })
            { float e = 0.3f; while (e < 6f && Mathf.Abs(TopAt(terrain, stand + side * (s * e), y + 0.1f) - y) < 0.27f) e += 0.05f; if (e >= 6f) continue; int n = Flight(stand, side * s, 0.7f, e, false); if (n < best) { best = n; which = s; from = e; } }
            if (which != 0) { Flight(stand, side * which, 0.7f, from, true); return; }
        }
        Flight(w.at, w.way, half, edge, true);
    }

    // ---------- the people ----------

    static void SetOnFloors(Transform root, Terrain terrain)
    {
        Survey(root);
        foreach (var rig in root.GetComponentsInChildren<LuminarRig>(true))
        {
            if (rig.pose != LuminarRig.Pose.Stand && rig.pose != LuminarRig.Pose.Work || rig.GetComponent<CapsuleCollider>() == null) continue;
            Vector3 was = rig.transform.position; if (!StandSpot(terrain, was, out Vector3 at)) { Debug.LogWarning($"[Luminar] {rig.name}: nowhere to stand near where they are."); continue; }
            if ((at - was).magnitude < 0.01f) continue; rig.transform.position = at;
            foreach (var r in root.GetComponentsInChildren<LuminarNpcRoutine>(true)) if (r.actor == rig.transform && r.post != null) r.post.position = at;
        }
        slabs.Clear();
    }

    static bool StandSpot(Terrain terrain, Vector3 from, out Vector3 at)
    {
        at = from; for (float r = 0f; r <= 3.0f; r += 0.15f)
        {
            int n = r == 0f ? 1 : 16; float best = float.MaxValue; for (int k = 0; k < n; k++)
            {
                float a = k * Mathf.PI * 2f / n; Vector3 p = from + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r); if (!FloorAt(terrain, p, out float y)) continue;
                bool wall = false; for (float u = 0.1f; u < r && !wall; u += 0.1f) { Vector3 q = Vector3.Lerp(from, p, u / r); foreach (var o in Near(q.x, q.z)) if (o.solid && Through(o, q.x, q.z, out float lo, out float hi) && lo < y + 1.2f && hi > y + 1.75f) { wall = true; break; } }
                if (wall || Mathf.Abs(y - from.y) >= best) continue; best = Mathf.Abs(y - from.y); at = new Vector3(p.x, y, p.z);
            }
            if (best < float.MaxValue) return true;
        }
        return false;
    }

    // the floor there to stand on, near the height he has, with room for him
    static bool FloorAt(Terrain terrain, Vector3 p, out float y)
    {
        y = GroundAt(terrain, p); if (y < p.y - 0.75f || y > p.y + 1.0f) y = float.MinValue;
        foreach (var o in Near(p.x, p.z))
            if (o.solid && Through(o, p.x, p.z, out _, out float hi) && hi > y && hi <= p.y + 1.0f && hi >= p.y - 0.75f && o.x1 - o.x0 > 1.1f && o.z1 - o.z0 > 1.1f && Standing(o.t.name)) y = hi;
        if (y == float.MinValue) return false;
        for (int k = 0; k <= 8; k++)
        {
            float a = k * Mathf.PI / 4f, r = k == 8 ? 0f : 0.28f, x = p.x + Mathf.Sin(a) * r, z = p.z + Mathf.Cos(a) * r;
            if (GroundAt(terrain, new Vector3(x, 0, z)) > y + 0.3f) return false;
            foreach (var o in Near(x, z)) if (o.solid && Through(o, x, z, out float lo, out float hi) && lo < y + 1.6f && hi > y + 0.12f) return false;
        }
        float on = y; foreach (var o in Near(p.x, p.z)) if (!o.solid && Through(o, p.x, p.z, out _, out float hi) && hi > on && hi <= y + 0.12f) on = hi; y = on; return true;
    }

    // ---------- up in the trees ----------

    static VBuilding TreeNear(Vector3 at, float within)
    {
        VBuilding best = null; if (layNow?.buildings != null) foreach (var t in layNow.buildings) if (t.kind == "bigtree") { float d = new Vector2(villageCentre.x + t.x - at.x, villageCentre.z + t.z - at.z).magnitude; if (d < within) { within = d; best = t; } }
        return best;
    }
    static float DeckTop(VBuilding tree, Terrain terrain) => GroundAt(terrain, Centre(tree.x, tree.z)) + (tree.deckH > 0 ? tree.deckH : 10f) + 0.1f;

    // a cottage up a tree stands clear of the trunk, its door toward it with room to walk between, on a piece of deck of its own
    static void ClearOfTrunk(VBuilding b)
    {
        var tree = b.deck > 0f && b.kind == "cottage" ? TreeNear(Centre(b.x, b.z), 12f) : null; if (tree == null) return;
        Vector3 away = new Vector3(b.x - tree.x, 0f, b.z - tree.z); if (away.magnitude < 0.1f) away = Vector3.forward; away.Normalize(); float far = Mathf.Max(2f, tree.w) / 2f + 2.2f + b.d / 2f;
        b.x = tree.x + away.x * far; b.z = tree.z + away.z * far; b.yaw = Mathf.Atan2(-away.x, -away.z) * Mathf.Rad2Deg;
    }
    static bool HouseOver(VBuilding tree, Vector3 p, float brim)
    {
        if (layNow?.buildings != null) foreach (var b in layNow.buildings) if (b.deck > 0f && b.kind != "ropebridge" && TreeNear(Centre(b.x, b.z), 14f) == tree) { Vector3 l = Quaternion.Euler(0, -b.yaw, 0) * (p - Centre(b.x, b.z)); if (Mathf.Abs(l.x) < b.w / 2f + brim && Mathf.Abs(l.z) < b.d / 2f + brim) return true; }
        return false;
    }
    static float HouseBearing(VBuilding tree)
    {
        if (layNow?.buildings != null) foreach (var b in layNow.buildings) if (b.deck > 0f && b.kind != "ropebridge" && TreeNear(Centre(b.x, b.z), 14f) == tree) return Mathf.Atan2(b.x - tree.x, b.z - tree.z) * Mathf.Rad2Deg;
        return 180f;
    }
}
