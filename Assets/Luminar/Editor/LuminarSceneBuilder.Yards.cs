using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Hearthvale out of doors, from the artist's batch 10: the gate and its palisade, the watchtower, the barn, the sawmill, the shepherds' tomb, the stage, the bridges, the hives, the hen house,
// the pens, gardens and woodpiles, what tells one house from another, and what grows wild by the river and in the grass. As in Things.cs, each stands where the plain blocks stood and
// their colliders stay; 'Stop' adds one where something new is solid.
public static partial class LuminarSceneBuilder
{
    static readonly Quaternion squarely = Quaternion.identity;
    static void Stop(Transform root, string name, Vector3 at, Vector3 size, Quaternion q) { var g = new GameObject(name); g.transform.SetParent(root, false); g.transform.localPosition = at; g.transform.localRotation = q; g.transform.localScale = size; g.AddComponent<BoxCollider>(); g.isStatic = true; }

    // something that comes and goes (a weed, a split log): the painted piece hangs on it, so it comes and goes too. The brush works in metres from the thing's own middle
    static void Dress(Transform k, Action<Brush> paint)
    {
        var br = new Brush(); paint(br); Vector3 s = k.localScale; var g = new GameObject("Dress").transform; g.SetParent(k, false); g.localScale = new Vector3(1 / s.x, 1 / s.y, 1 / s.z); br.Hang(g, 0, false); var r = k.GetComponent<Renderer>(); if (r != null) Object.DestroyImmediate(r); var f = k.GetComponent<MeshFilter>(); if (f != null) Object.DestroyImmediate(f);
    }

    // ---------- timber and stone ----------
    static void Post9(Brush br, Vector3 foot, float w, float h, Quaternion q, bool cap = true)
    {   // a squared post with a pointed cap over a collar
        br.Wood("oak", foot + Vector3.up * (h / 2), new Vector3(w, h, w), q); if (!cap) return; Vector3 t = foot + Vector3.up * h; br.Wood("oak", t + Vector3.up * 0.03f, new Vector3(w * 1.3f, 0.08f, w * 1.3f), q); Vector3 a = t + Vector3.up * (0.07f + w * 0.55f);
        for (int i = 0; i < 4; i++) { Quaternion f = q * Quaternion.Euler(0, i * 90, 0); Vector3 l = t + f * new Vector3(w * 0.62f, 0.07f, w * 0.62f), r = t + f * new Vector3(-w * 0.62f, 0.07f, w * 0.62f); br.Quad("oak", l, a, a, r, new Vector2(0.1f, 0.1f), new Vector2(0.2f, 0.6f), new Vector2(0.2f, 0.6f), new Vector2(0.3f, 0.1f)); }
    }
    static void StoneFoot(Brush br, Vector3 foot, float w, float h) { br.Tiled("mossy", foot + Vector3.up * (h * 0.27f), new Vector3(w * 1.28f, h * 0.60f, w * 1.28f), squarely, 1.9f, 1.9f); br.Tiled("mossy", foot + Vector3.up * (h * 0.74f), new Vector3(w * 1.05f, h * 0.52f, w * 1.05f), squarely, 1.9f, 1.9f); }
    static void Band(Brush br, Vector3 at, float w, Quaternion q, float h = 0.12f) => br.Tiled("cryptiron", at, new Vector3(w, h, w), q, 0.7f, 0.7f, true);
    static void Timber(Brush br, Vector3 a, Vector3 b, float w, Vector3 face) => br.Beam("oak", a, b, w, w * 0.8f, face);
    static void RoundLog(Brush br, Vector3 a, Vector3 b, float r, string bark = "bark", bool ends = true) { Vector3 d = (b - a).normalized; float L = (b - a).magnitude; Quaternion q = Quaternion.FromToRotation(Vector3.up, d); br.Turned(bark, a, q, new[] { 0f, L }, new[] { r, r }, 9, 2f); if (ends) foreach (int e in new[] { -1, 1 }) br.Disc("logend", e < 0 ? a : b, d * e, Mathf.Abs(d.y) > 0.9f ? Vector3.forward : Vector3.up, r, 9, new Vector2(0.5f, 0.5f), new Vector2(0.45f, 0.45f)); }
    // a roof of two slopes with the ridge along 'along', eaves at y0, ridge at y1
    static void GableRoof(Brush br, string tex, Vector3 mid, Vector3 along, float len, float half, float y0, float y1, float thick = 0.12f)
    {
        Vector3 side = Vector3.Cross(Vector3.up, along).normalized; bool th = tex == "thatch"; foreach (int e in new[] { -1, 1 }) { Vector3 top = mid + Vector3.up * y1, low = mid + side * (e * half) + Vector3.up * y0, dn = (low - top).normalized; br.Slope(tex, (top + low) / 2, along, dn, len, (low - top).magnitude, thick, th ? 0.6f : 0.42f, th ? 0.08f : 0.05f, 3.4f, 3.5f); }
        if (th) br.Turned("thatch", mid + Vector3.up * (y1 + thick) - along * (len / 2), Quaternion.FromToRotation(Vector3.up, along), new[] { 0f, len }, new[] { 0.2f, 0.2f }, 8, 0.6f, 0.26f); else br.Beam("oak", mid + Vector3.up * (y1 + thick * 1.1f) - along * (len / 2 + 0.05f), mid + Vector3.up * (y1 + thick * 1.1f) + along * (len / 2 + 0.05f), 0.22f, 0.16f, Vector3.up);
    }
    static void GableWall(Brush br, string tex, Vector3 at, Vector3 face, float half, float rise, float tile = 2.2f) { Vector3 r = Vector3.Cross(face, Vector3.up).normalized; Vector2 T(float x, float y) => new Vector2(x / tile, y / tile); br.Quad(tex, at - r * half, at + Vector3.up * rise, at + Vector3.up * rise, at + r * half, T(-half, 0), T(0, rise), T(0, rise), T(half, 0), face); }
    static void CrossOn(Brush br, Vector3 at, float h, Quaternion q, string tex = "gold") { br.Tiled(tex, at + Vector3.up * (h / 2), new Vector3(h * 0.16f, h, h * 0.12f), q, 0.6f, 0.6f, true); br.Tiled(tex, at + Vector3.up * (h * 0.66f), new Vector3(h * 0.62f, h * 0.16f, h * 0.12f), q, 0.6f, 0.6f, true); }

    static void Bale(Brush br, Vector3 foot, Quaternion q)
    {   // his bale on the long sides, its ends and top from the same straw
        const float w = 1.24f, h = 0.82f, d = 0.80f; Thing t = Its("hay-bale"); Vector3 P(float x, float y, float z) => foot + q * new Vector3(x, y, z); foreach (int e in new[] { -1, 1 }) { Cut(br, "hay-bale", P(0, 0, e * d / 2), q * Quaternion.Euler(0, e > 0 ? 0 : 180, 0), w, h, 0f, 0, 1, false); Vector3 n = q * new Vector3(e, 0, 0), r = Vector3.Cross(n, Vector3.up) * (d / 2), m = P(e * w * 0.475f, 0, 0); br.Quad(t.sheet, m - r + Vector3.up * 0.03f, m - r + Vector3.up * (h - 0.03f), m + r + Vector3.up * (h - 0.03f), m + r + Vector3.up * 0.03f, t.At(0.34f, 0.06f), t.At(0.34f, 0.94f), t.At(0.68f, 0.94f), t.At(0.68f, 0.06f), n); }
        br.Quad(t.sheet, P(w * 0.475f, h * 0.95f, d / 2), P(w * 0.475f, h * 0.95f, -d / 2), P(-w * 0.475f, h * 0.95f, -d / 2), P(-w * 0.475f, h * 0.95f, d / 2), t.At(0.04f, 0.08f), t.At(0.04f, 0.92f), t.At(0.96f, 0.92f), t.At(0.96f, 0.08f), q * Vector3.up);
    }
    static void TroughOf(Brush br, Vector3 foot, Quaternion q, float w, float d)
    {   // his trough before and behind, its water lying between
        Thing t = Its("trough"); float h = w / t.aspect, lip = 0.76f * h; Vector3 P(float x, float y, float z) => foot + q * new Vector3(x, y, z); foreach (int e in new[] { -1, 1 }) { Cut(br, "trough", P(0, 0, e * (d / 2 - 0.03f)), q * Quaternion.Euler(0, e > 0 ? 0 : 180, 0), w, h, 0.06f, 0f, 0.74f, false); br.Tiled("oak", P(e * w * 0.46f, lip * 0.58f, 0), new Vector3(0.07f, lip * 0.92f, d - 0.04f), q, 2.6f, 0.45f); }
        foreach (int e in new[] { -1, 1 }) br.Tiled("oak", P(0, lip * 0.62f, e * (d / 2 - 0.05f)), new Vector3(w * 0.90f, lip * 0.76f, 0.05f), q, 2.6f, 0.45f); br.Quad(t.sheet, P(w * 0.44f, lip * 0.86f, d / 2 - 0.05f), P(w * 0.44f, lip * 0.86f, -d / 2 + 0.05f), P(-w * 0.44f, lip * 0.86f, -d / 2 + 0.05f), P(-w * 0.44f, lip * 0.86f, d / 2 - 0.05f), t.At(0.14f, 0.77f), t.At(0.14f, 0.845f), t.At(0.86f, 0.845f), t.At(0.86f, 0.77f), Vector3.up);
    }
    // the lower of two rails, one over the other (up on a hillside their heights say nothing by themselves)
    static bool Lowest(Transform root, Transform k) { for (int i = 0; i < k.parent.childCount; i++) { var o = k.parent.GetChild(i); Vector3 d = o.localPosition - k.localPosition; if (o != k && o.name == k.name && Mathf.Abs(d.x) + Mathf.Abs(d.z) < 0.05f && d.y < -0.2f) return false; } return true; }
    static void PenBays(Brush br, Vector3 foot, Vector3 dir, float L, float h) { int n = Mathf.Max(1, Mathf.RoundToInt(L / 2.05f)); float bay = L / n; Vector3 face = Vector3.Cross(dir, Vector3.up).normalized; Quaternion q = Quaternion.LookRotation(face, Vector3.Cross(face, dir)); for (int i = 0; i < n; i++) Cut(br, "pen-fence", foot + dir * ((i + 0.5f) * bay - L / 2), q, bay / 0.76f, h, 0.13f, 0, 1, true, 0.12f, 0.88f); }
    static void CropRow(Brush br, string what, Vector3 mid, float L, float h) { float bay = h * Its(what).aspect; int n = Mathf.Max(1, Mathf.RoundToInt(L / bay)); bay = L / n; for (int i = 0; i < n; i++) foreach (int e in new[] { -1, 1 }) Plant(br, what, mid + new Vector3(0, 0, (i + 0.5f) * bay - L / 2), 90 + e * 24, bay * 1.10f, h); }
    static void Wild(Brush br, string what, Vector3 foot, float h, float yaw) { float w = h * Its(what).aspect; foreach (float a in new[] { 0f, 70f }) Plant(br, what, foot, yaw + a, w, h); }
    static void Plant(Brush br, string what, Vector3 foot, float yaw, float w, float h) { Thing t = Its(what); Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; br.Card(t.sheet, foot + Vector3.up * (h / 2), f, w, h, null, t.u0, t.v0, t.u1, t.v1, (Vector3.up + f * 0.35f).normalized); }   // (one picture seen from both sides, lit from the sky as the grass is)
    // boulders after his: a big one and two small, moss on their backs
    static void Rocks(Brush br, Vector3 foot, float w, float yaw)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0); foreach (var (x, z, d, h) in new[] { (0.05f, 0f, 0.62f, 0.56f), (-0.36f, 0.14f, 0.46f, 0.36f), (0.40f, 0.18f, 0.34f, 0.26f) }) { Vector3 c = foot + q * new Vector3(x * w, h * w * 0.34f, z * w); Quaternion t = q * Quaternion.Euler(x * 30, x * 200, 8); Puff(br, "rockface", c, new Vector3(d * w, h * w, d * w * 0.82f), t, 2.5f, 1.5f * w * d); Puff(br, "turf", c + Vector3.up * (h * w * 0.13f), new Vector3(d * w * 0.72f, h * w * 0.80f, d * w * 0.58f), t, 2.3f, 0.9f); }
    }

    // one of his river stones made round: his picture lies on it before and behind, and its foot is in the ground
    static void Boulder(Brush br, string what, Vector3 foot, float w, float yaw)
    {
        Thing t = Its(what); float h = w / t.aspect; Quaternion q = Quaternion.Euler(0, yaw, 0); const int A = 9, R = 6; foreach (int s in new[] { 1, -1 })
        {
            var p = new Vector3[A * R]; var n = new Vector3[A * R]; var uv = new Vector2[A * R]; for (int j = 0; j < R; j++) for (int i = 0; i < A; i++)
                { float a = Mathf.PI * i / (A - 1), b = Mathf.Lerp(-0.42f, Mathf.PI / 2, j / (R - 1f)), x = Mathf.Cos(b) * Mathf.Cos(a), y = Mathf.Sin(b), z = Mathf.Cos(b) * Mathf.Sin(a) * s; p[j * A + i] = foot + q * new Vector3(x * w / 2, (y + 0.25f) / 1.25f * h, z * w * 0.42f); n[j * A + i] = q * new Vector3(x, y * 1.2f + 0.2f, z).normalized; uv[j * A + i] = t.At(0.5f + 0.45f * x, 0.06f + 0.89f * Mathf.Clamp01((y + 0.41f) / 1.41f)); }
            br.Round(t.sheet, p, n, uv, A);
        }
    }

    // ---------- the yards and the village's own buildings ----------
    static bool PaintYard(Brush br, Transform root, Transform k, string nm, string mat, Vector3 c0, Vector3 s, Quaternion q, HashSet<string> once, float W, float D)
    {
        bool First(string x) => once.Add(x); Vector3 foot = c0 + Vector3.down * (s.y / 2), along = q * Vector3.forward; Quaternion no = squarely; float A(string n) => Its(n).aspect;
        switch (nm)
        {   // things found in more than one yard
            case "Fence Post": return true;
            case "Fence Rail": if (Lowest(root, k)) PenBays(br, new Vector3(c0.x, c0.y - 0.45f, c0.z), along, s.z, 1.22f); return true;
            case "Gate": if (root.name != "The Sheep Pasture") return false; { float w = s.z * 1.06f; Cut(br, "farm-gate", c0 + Vector3.down * 0.74f, Quaternion.LookRotation(Vector3.Cross(along, Vector3.up)), w, w / A("farm-gate") * 1.02f, 0.13f); } return true;
            case "Trough": { bool x = s.x > s.z; TroughOf(br, foot, x ? q : q * Quaternion.Euler(0, 90, 0), Mathf.Max(s.x, s.z) * 1.05f, Mathf.Min(s.x, s.z) * 1.15f); } return true;
            case "Sheep": { float h = s.z * 1.02f; Carved(br, "sheep", new Vector3(c0.x, c0.y - 0.62f * s.z, c0.z), q, h); } return true;   // (the bodies the artist drew stand in for the plain ones, legs, head and all)
            case "Sheep Head": case "Goat Head": return true;
            case "Goat": case "Abigail": { float k9 = s.z / 0.9f; Vector3 g9 = new Vector3(c0.x, c0.y - 0.55f * k9, c0.z); Carved(br, nm == "Goat" ? "goat" : "abigail", g9, q, 1.06f * k9); if (nm == "Abigail") Carved(br, "milking-stool", g9 + new Vector3(0.95f, 0, 0.35f), Quaternion.Euler(0, 40, 0), 0.40f); } return true;
            case "Sheep Leg": case "Goat Leg": return true;
            case "Bed" when mat.Contains("Soil"): br.Tiled("soil", c0, s + new Vector3(0, 0.06f, 0), q, 2.4f, 2.4f); return true;
            case "Crop Row": { int i = Mathf.RoundToInt((c0.x + W / 2) / 0.9f); string what = root.name.Contains("Peas") ? "row-peas" : new[] { "row-cabbages", "row-carrots", "row-pumpkins", "row-peas" }[i % 4]; CropRow(br, what, new Vector3(c0.x, 0.05f, c0.z), s.z, what == "row-peas" ? 1.15f : what == "row-carrots" ? 0.62f : 0.52f); } return true;
            case "Garden Rail": br.Wood("oak", c0, s.x > s.z ? new Vector3(s.x, 0.11f, 0.08f) : new Vector3(0.08f, 0.11f, s.z), no); if (First("posts")) { foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Post9(br, new Vector3(x * W / 2, 0, z * D / 2), 0.15f, 0.72f, no); GardenThings(br, root, W, D); } return true;
            case "Weed": Dress(k, b => { foreach (float a in new[] { 0f, 80f }) Plant(b, "tall-grass", Vector3.down * 0.16f, a, 0.5f, 0.5f); }); return true;
            case "Firewood": RoundLog(br, c0 - along * (s.z / 2), c0 + along * (s.z / 2), s.x * 0.54f); return true;
            case "Split Wood": Dress(k, b => { b.Tiled("oak", Vector3.zero, new Vector3(s.x, s.y * 0.8f, s.z), squarely, 2.6f, 0.45f, true); RoundLog(b, new Vector3(0, -0.02f, -s.z / 2), new Vector3(0, -0.02f, s.z / 2), s.y * 0.52f); }); return true;
            case "Log Round": Dress(k, b => RoundLog(b, Vector3.down * (s.y / 2), Vector3.up * (s.y / 2), 0.21f)); return true;
            case "Chopping Block": if (First("block")) { float w = 0.80f; Vector3 f = new Vector3(c0.x, 0, c0.z); RoundLog(br, f, f + Vector3.up * 0.60f, 0.30f); Cut(br, "chopping-block", f + new Vector3(0.12f, -0.02f, 0), no, w * 1.35f, w * 1.35f / A("chopping-block"), 0.05f, 0.46f, 1f, true, 0.10f, 1f); } return true;
            case "Washing Basket": Dress(k, b => { float h = 0.46f; Turn(b, "laundry-basket", Vector3.down * (s.y / 2), squarely, h, 0.80f); }); return true;
            case "Washing in the Basket": Dress(k, b => { Puff(b, "linen", new Vector3(0, -0.02f, 0), new Vector3(0.44f, 0.18f, 0.40f), squarely, 2.4f, 0.8f); Puff(b, "cushion", new Vector3(0.08f, 0.03f, 0.05f), new Vector3(0.28f, 0.14f, 0.24f), Quaternion.Euler(0, 30, 0), 2.4f, 0.8f); }); return true;
            case "Washing": { int i = Mathf.Abs(Mathf.RoundToInt((c0.x + W / 2 - 0.9f) / 1.4f)); string what = new[] { "wash-sheet", "wash-dress", "wash-tunic", "wash-trousers", "wash-shirt" }[i % 5]; float h = what == "wash-sheet" ? 1.15f : what == "wash-dress" ? 1.02f : 0.86f; Dress(k, b => Cut(b, what, new Vector3(0, 0.46f - h, 0), squarely, h * A(what), h, 0.02f)); } return true;
            case "Line": br.Tiled("sack", c0, new Vector3(s.x, 0.025f, 0.025f), q, 0.5f, 0.5f, true); return true;
            case "Line Post": Cut(br, "washing-post", foot + Vector3.down * 0.12f, Quaternion.Euler(0, 90, 0), (s.y + 0.24f) * A("washing-post"), s.y + 0.24f, 0.15f); return true;
            case "Banner Finial": br.Turned("gold", c0 + Vector3.down * 0.1f, no, new[] { 0f, 0.05f, 0.12f, 0.19f, 0.22f }, new[] { 0.02f, 0.09f, 0.11f, 0.06f, 0.005f }, 10, 1f); return true;
        }
        switch (root.name)
        {
            case "The Well":
                if (nm == "Well Post") { Post9(br, foot, 0.24f, s.y, no, false); Timber(br, new Vector3(c0.x, 2.05f, 0), new Vector3(c0.x * 0.55f, 2.62f, 0), 0.13f, Vector3.forward); return true; }
                if (nm == "Windlass") { RoundLog(br, c0 + Vector3.left * 1.05f, c0 + Vector3.right * 1.38f, 0.085f, "oak"); for (int i = 0; i < 9; i++) br.Turned("sack", c0 + Vector3.right * (0.02f + i * 0.062f), Quaternion.Euler(0, 0, -90), new[] { 0f, 0.03f, 0.06f }, new[] { 0.095f, 0.135f, 0.095f }, 10, 3f); br.Beam("cryptiron", c0 + Vector3.right * 1.36f, c0 + new Vector3(1.36f, -0.34f, 0.10f), 0.06f, 0.05f, Vector3.right); RoundLog(br, c0 + new Vector3(1.36f, -0.34f, 0.10f), c0 + new Vector3(1.68f, -0.34f, 0.10f), 0.045f, "oak"); return true; }
                if (nm == "Bucket") { Dipper(br, new Vector3(0.42f, 1.02f, 0.97f), Quaternion.Euler(0, 118, 0)); br.Tiled("sack", new Vector3(c0.x, 1.72f, 0), new Vector3(0.03f, 0.36f, 0.03f), no, 0.4f, 0.4f); br.Turned("barrel", foot + Vector3.down * 0.02f, no, new[] { 0f, 0.36f }, new[] { 0.15f, 0.19f }, 12, 3f, 0f, true); br.Disc("cryptdark", foot + Vector3.up * 0.33f, Vector3.up, Vector3.forward, 0.17f, 12, new Vector2(0.5f, 0.5f), new Vector2(0.2f, 0.2f)); foreach (int e in new[] { -1, 1 }) br.Beam("cryptiron", new Vector3(c0.x + e * 0.18f, foot.y + 0.33f, 0), new Vector3(c0.x, foot.y + 0.54f, 0), 0.03f, 0.03f, Vector3.forward); return true; }
                return false;
            case "The Watchtower": return PaintWatch(br, root, nm, c0, s, q, First);
            case "The Barn": return PaintBarn(br, root, nm, c0, s, q, First, W, D);
            case "The Sawmill": return PaintSaw(br, root, nm, c0, s, q, First, W, D);
            case "The Shepherds' Tomb": return PaintTombHill(br, root, nm, c0, s, q, First);
            case "The Village Bridge": case "The Sawmill Bridge": return PaintBridge(br, nm, c0, s, q);
            case "The Stage":
                if (nm == "Stage Boards")
                {
                    br.Tiled("bridgeplank", c0, s, q, 2.2f, 2.2f); float y = c0.y + s.y / 2, x = s.x / 2, z = s.z / 2; foreach (int e in new[] { -1, 1 }) { br.Wood("oak", new Vector3(0, y - 0.10f, e * (z + 0.03f)), new Vector3(s.x + 0.2f, 0.24f, 0.10f), no); br.Wood("oak", new Vector3(e * (x + 0.03f), y - 0.10f, 0), new Vector3(0.10f, 0.24f, s.z), no); Post9(br, new Vector3(e * x, -0.1f, z), 0.22f, y + 0.75f, no); Tub(br, new Vector3(e * (x + 0.05f), -0.05f, z + 0.62f), 0.38f, 0.58f); Bush(br, new Vector3(e * (x + 0.1f), -0.1f, -z + 0.35f), 1.5f, 1.35f, 4, "bush2"); br.Wood("oak", new Vector3(e * x, y + 0.5f, z * 0.62f), new Vector3(0.10f, 0.12f, z * 0.76f), no); }
                    return true;
                }
                if (nm == "Stage Post") { Post9(br, foot, 0.28f, 3.75f, no); CrossOn(br, foot + Vector3.up * 3.93f, 0.55f, no); foreach (float h in new[] { 3.42f, 3.50f, 3.58f }) br.Turned("sack", foot + Vector3.up * h, no, new[] { 0f, 0.04f, 0.08f }, new[] { 0.18f, 0.22f, 0.18f }, 8, 3f); return true; }
                return false;
            case "The Beehives":
                if (nm == "Hive Bench") { br.Tiled("oak", new Vector3(0, 0.65f, 0), new Vector3(s.x, 0.10f, s.z), no, 2.6f, 0.45f, true); foreach (int z in new[] { -1, 1 }) { br.Wood("oak", new Vector3(0, 0.50f, z * (s.z / 2 - 0.1f)), new Vector3(s.x, 0.20f, 0.1f), no); for (int i = -1; i <= 1; i++) br.Wood("oak", new Vector3(i * (s.x / 2 - 0.25f), 0.2f, z * (s.z / 2 - 0.22f)), new Vector3(0.2f, 0.62f, 0.2f), no); } for (int i = -1; i <= 1; i++) Wild(br, "wildflowers", new Vector3(i * 1.9f, -0.08f, s.z / 2 + 0.45f), 0.62f, i * 40); return true; }
                if (nm == "Skep") { Turn(br, "skep", new Vector3(c0.x, 0.70f, c0.z), no, 1.16f); return true; }
                if (nm == "Roof Post") { if (First("posts")) foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { Vector3 p = new Vector3(x * 2.4f, 0, z * 1.4f); Post9(br, p, 0.17f, 2.05f, no, false); Timber(br, p + Vector3.up * 1.55f, p + new Vector3(-x * 0.5f, 2.05f, 0), 0.11f, Vector3.forward); } return true; }
                if (nm == "Hive Roof") { GableRoof(br, "thatch", Vector3.zero, Vector3.right, 5.7f, 1.95f, 1.92f, 2.75f, 0.2f); return true; }
                return false;
            case "Hen House":
                if (nm == "Hen House")
                {
                    float y = 0.42f, h = 1.0f, w = 1.9f, d = 1.7f; br.Tiled("boardwall", new Vector3(0, y + h / 2, 0), new Vector3(w, h, d), no, 1.7f, 1.7f); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) br.Wood("oak", new Vector3(x * (w / 2 - 0.02f), (y + h) / 2, z * (d / 2 - 0.02f)), new Vector3(0.14f, y + h, 0.14f), no); br.Wood("oak", new Vector3(0, y, d / 2), new Vector3(w, 0.13f, 0.1f), no); foreach (int e in new[] { -1, 1 }) { br.Wood("oak", new Vector3(e * w / 2, y, 0), new Vector3(0.1f, 0.13f, d), no); GableWall(br, "boardwall", new Vector3(0, y + h, e * (d / 2 - 0.01f)), Vector3.forward * e, w / 2, 0.72f, 1.7f); }
                    br.Card("cryptdark", new Vector3(0, y + 0.42f, d / 2 + 0.012f), Vector3.forward, 0.52f, 0.62f); br.Tiled("sawdust", new Vector3(0, y + 0.12f, d / 2 + 0.03f), new Vector3(0.50f, 0.09f, 0.08f), no, 0.5f, 0.5f); foreach (int e in new[] { -1, 1 }) br.Wood("oak", new Vector3(e * 0.30f, y + 0.42f, d / 2 + 0.03f), new Vector3(0.09f, 0.74f, 0.07f), no); br.Wood("oak", new Vector3(0, y + 0.79f, d / 2 + 0.03f), new Vector3(0.76f, 0.10f, 0.08f), no);
                    foreach (int e in new[] { -1, 1 }) { br.Card("cryptdark", new Vector3(e * (w / 2 + 0.012f), y + 0.6f, 0), Vector3.right * e, 0.52f, 0.36f); for (int i = -1; i <= 1; i++) { br.Tiled("cryptiron", new Vector3(e * (w / 2 + 0.03f), y + 0.6f, i * 0.15f), new Vector3(0.025f, 0.36f, 0.025f), no, 0.5f, 0.5f); } br.Tiled("cryptiron", new Vector3(e * (w / 2 + 0.03f), y + 0.6f, 0), new Vector3(0.025f, 0.025f, 0.5f), no, 0.5f, 0.5f, true); }
                    return true;
                }
                if (nm == "Hen Roof") { GableRoof(br, "shingle", Vector3.zero, Vector3.forward, 2.2f, 1.22f, 1.24f, 2.12f, 0.09f); return true; }
                if (nm == "Hen Ramp") { Vector3 a = new Vector3(0, 0.45f, 0.86f), b = new Vector3(0, 0.02f, 1.85f); br.Beam("oak", a, b, 0.46f, 0.05f, Vector3.up); for (int i = 1; i < 6; i++) br.Wood("oak", Vector3.Lerp(a, b, i / 6f) + Vector3.up * 0.04f, new Vector3(0.44f, 0.04f, 0.05f), no); return true; }
                return false;
        }
        return false;
    }

    static void GardenThings(Brush br, Transform root, float W, float D)
    {
        float A(string n) => Its(n).aspect; Cut(br, "watering-can", new Vector3(W / 2 + 0.55f, 0f, D / 2 - 0.4f), Quaternion.Euler(0, 40, 0), 0.62f, 0.62f / A("watering-can"), 0.12f); if (!root.name.Contains("Farmer")) return;
        Cut(br, "scarecrow", new Vector3(0.45f, 0f, -0.35f), squarely, 2.25f * A("scarecrow"), 2.25f, 0.10f);
        // his barrow: the tray's two sides and the one wheel between them
        Quaternion q = Quaternion.Euler(0, 65, 0); Vector3 at = new Vector3(-W / 2 - 1.1f, 0, 0.6f); float w = 1.75f, h = w / A("wheelbarrow"); foreach (int e in new[] { -1, 1 }) Cut(br, "wheelbarrow", at + q * new Vector3(0, 0, e * 0.26f), q, w, h, 0.05f, 0f, 1f, true, 0.33f, 1f); Cut(br, "wheelbarrow", at, q, w, h, 0.09f, 0f, 0.56f, true, 0f, 0.36f); br.Tiled("soil", at + q * new Vector3(w * 0.05f, h * 0.70f, 0), new Vector3(w * 0.42f, 0.2f, 0.48f), q, 1.5f, 1.5f); Stop(root, "Barrow", at + Vector3.up * 0.4f, new Vector3(1.6f, 0.8f, 0.6f), q);
        for (int i = 0; i < 2; i++) PaintSack(br, new Vector3(-W / 2 - 0.7f, 0, -0.9f - i * 0.62f), 0.28f, 0.62f);
    }

    static bool PaintWatch(Brush br, Transform root, string nm, Vector3 c0, Vector3 s, Quaternion q, Func<string, bool> First)
    {
        const float R = 2.88f; Quaternion no = squarely; switch (nm)
        {
            case "Leg": { Vector3 f = new Vector3(c0.x, 0, c0.z); StoneFoot(br, f + Vector3.down * 0.15f, 0.72f, 1.35f); br.Wood("oak", new Vector3(c0.x, 7.1f, c0.z), new Vector3(0.40f, 12.2f, 0.40f), no); foreach (float y in new[] { 1.42f, 5.2f, 9.5f, 11.0f }) Band(br, new Vector3(c0.x, y, c0.z), 0.46f, no); foreach (var d in new[] { new Vector3(-Mathf.Sign(c0.x), 0, 0), new Vector3(0, 0, -Mathf.Sign(c0.z)) }) { Vector3 n = Vector3.Cross(d, Vector3.up); Timber(br, f + Vector3.up * 8.7f, f + d * 1.2f + Vector3.up * 9.9f, 0.18f, n); Timber(br, f + Vector3.up * 12.1f, f + d * 0.9f + Vector3.up * 13.0f, 0.16f, n); } } return true;
            case "Brace":
                if (First("braces")) for (int i = 0; i < 4; i++) { Quaternion f = Quaternion.Euler(0, i * 90, 0); Vector3 n = f * Vector3.forward; foreach (var (y0, y1) in new[] { (1.7f, 5.1f), (5.3f, 9.0f) }) { foreach (int e in new[] { -1, 1 }) Timber(br, f * new Vector3(-e * R, y0, R - 0.05f * e), f * new Vector3(e * R, y1, R - 0.05f * e), 0.20f, n); br.Tiled("cryptiron", f * new Vector3(0, (y0 + y1) / 2, R + 0.12f), new Vector3(0.24f, 0.24f, 0.05f), f, 0.7f, 0.7f, true); } br.Wood("oak", f * new Vector3(0, 5.2f, R), new Vector3(R * 2, 0.22f, 0.18f), f); br.Wood("oak", f * new Vector3(0, 9.75f, R + 0.12f), new Vector3(R * 2 + 0.8f, 0.30f, 0.2f), f); }
                return true;
            case "Platform": br.Tiled("bridgeplank", c0, s, q, 2.2f, 2.2f, true); return true;
            case "Parapet":
                {
                    bool x = s.x > s.z; float L = x ? s.x : s.z; Vector3 d = x ? Vector3.right : Vector3.forward, o = x ? Vector3.forward : Vector3.right; foreach (var (y, h) in new[] { (0.24f, 0.24f), (0.60f, 0.24f), (0.95f, 0.13f) }) br.Wood("oak", new Vector3(c0.x, 10.1f + y, c0.z), x ? new Vector3(L, h, 0.11f) : new Vector3(0.11f, h, L), no); int n = Mathf.Max(2, Mathf.RoundToInt(L / 1.6f) + 1);
                    for (int i = 0; i < n; i++) { Vector3 p = new Vector3(c0.x, 10.05f, c0.z) + d * (L * (i / (n - 1f) - 0.5f) * 0.97f); br.Wood("oak", p + Vector3.up * 0.55f, new Vector3(0.17f, 1.15f, 0.17f), no); Band(br, p + Vector3.up * 0.3f, 0.21f, no, 0.08f); }
                }
                return true;
            case "Tower Roof":
                {
                    GableRoof(br, "shingle", Vector3.zero, Vector3.forward, 7.6f, 3.95f, 12.95f, 16.0f, 0.16f); foreach (int e in new[] { -1, 1 }) { Vector3 f = Vector3.forward * e, at = new Vector3(0, 13.15f, e * R); GableWall(br, "boardwall", at, f, 3.4f, 2.65f); br.Wood("oak", at + f * 0.05f, new Vector3(6.9f, 0.3f, 0.2f), no); foreach (int x in new[] { -1, 1 }) br.Beam("oak", new Vector3(x * 4.05f, 12.95f, e * 3.82f), new Vector3(0, 16.12f, e * 3.82f), 0.34f, 0.12f, f); CrossOn(br, at + f * 0.10f + Vector3.up * 0.85f, 1.1f, no, "beam"); br.Wood("oak", new Vector3(0, 16.1f, e * 3.86f), new Vector3(0.4f, 0.8f, 0.2f), no); }
                    // the village's flag: the oak over the wheel, gold on blue
                    Vector3 p = new Vector3(0, 15.9f, -3.3f); br.Turned("oak", p, no, new[] { 0f, 3.6f }, new[] { 0.075f, 0.06f }, 8, 2f, 0.5f); br.Turned("gold", p + Vector3.up * 3.58f, no, new[] { 0f, 0.07f, 0.17f, 0.27f, 0.32f }, new[] { 0.05f, 0.13f, 0.16f, 0.10f, 0.005f }, 10, 1f); float w = 3.1f, h = w / Its("village-flag").aspect; Cut(br, "village-flag", p + new Vector3(-w / 2 - 0.05f, 3.45f - h, 0), no, w, h, 0f);
                    var arms = root.Find("Flag of Luminar"); if (arms != null) Object.DestroyImmediate(arms.gameObject);
                }
                return true;
            case "Flag Staff": case "Flag Arm": case "Lantern": return true;
            case "Brazier": { float h = 1.25f, w = h * Its("brazier").aspect; Vector3 f = new Vector3(c0.x, 10.1f, c0.z) - new Vector3(0.25f, 0, -0.25f); br.Turned("cryptiron", f, no, new[] { 0f, 0.05f, 0.4f }, new[] { 0.2f, 0.06f, 0.06f }, 8, 1f); foreach (float a in new[] { 0f, 90f }) { Quaternion t = Quaternion.Euler(0, a + 45, 0); Cut(br, "brazier", f + Vector3.up * 0.38f, t, w, h, 0f); Lit(br, "brazier", f + Vector3.up * 0.38f, t, w, h, 0.004f, 0f, 0f, 1f, 1f, true); } } return true;
        }
        return false;
    }

    static bool PaintBarn(Brush br, Transform root, string nm, Vector3 c0, Vector3 s, Quaternion q, Func<string, bool> First, float W, float D)
    {
        Quaternion no = squarely; float A(string n) => Its(n).aspect; const float H = 6.8f; switch (nm)
        {
            case "Board Seam": case "Hay": return true;
            case "Wall Back": case "Wall Side": case "Wall Front": case "Door Head":
                br.Tiled("boardwall", c0, s, q, 2.4f, 2.4f, true);
                if (nm == "Wall Side")
                {   // a stone foot, posts and rails outside, three little slatted windows, his pitchfork and barrels by the door
                    float o = Mathf.Sign(c0.x), x = c0.x + o * 0.13f; br.Tiled("mossy", new Vector3(x + o * 0.06f, 0.42f, 0), new Vector3(0.22f, 1.0f, D + 0.1f), no, 2.2f, 2.2f); foreach (float y in new[] { 0.98f, 3.0f, H - 0.12f }) br.Wood("oak", new Vector3(x + o * 0.06f, y, 0), new Vector3(0.16f, 0.24f, D), no);
                    for (int i = -2; i <= 2; i++) br.Wood("oak", new Vector3(x + o * 0.05f, H / 2 + 0.4f, i * D / 4 * 0.985f), new Vector3(0.18f, H - 0.9f, 0.30f), no); for (int i = -1; i <= 2; i++) { Vector3 m = new Vector3(x + o * 0.02f, 4.6f, (i - 0.5f) * D / 4); br.Card("cryptdark", m, Vector3.right * o, 1.3f, 0.8f); for (int j = 0; j < 4; j++) br.Wood("oak", m + new Vector3(o * 0.05f, -0.28f + j * 0.19f, 0), new Vector3(0.05f, 0.09f, 1.3f), Quaternion.Euler(0, 0, o * 30)); foreach (int e in new[] { -1, 1 }) { br.Wood("oak", m + new Vector3(o * 0.05f, e * 0.45f, 0), new Vector3(0.12f, 0.13f, 1.6f), no); br.Wood("oak", m + new Vector3(o * 0.05f, 0, e * 0.70f), new Vector3(0.12f, 0.9f, 0.13f), no); } }
                    foreach (int z in new[] { -1, 1 }) StoneFoot(br, new Vector3(o * (W / 2 + 0.03f), -0.15f, z * (D / 2 + 0.02f)), 0.66f, 1.35f);
                }
                else if (nm != "Door Head") { float o = Mathf.Sign(c0.z), z = c0.z + o * 0.13f; br.Tiled("mossy", new Vector3(c0.x, 0.42f, z + o * 0.04f), new Vector3(s.x, 1.0f, 0.18f), no, 2.2f, 2.2f); foreach (float y in new[] { 0.98f, H - 0.12f }) br.Wood("oak", new Vector3(c0.x, y, z + o * 0.06f), new Vector3(s.x, 0.24f, 0.16f), no); foreach (int e in new[] { -1, 1 }) { Vector3 p = new Vector3(c0.x + e * (s.x / 2 - 0.15f), 0, z + o * 0.05f); br.Wood("oak", p + Vector3.up * (H / 2 + 0.3f), new Vector3(0.32f, H - 0.7f, 0.2f), no); Timber(br, p + Vector3.up * 4.4f, p + new Vector3(-e * 1.5f, H - 0.3f, 0), 0.2f, Vector3.forward * o); } }
                else { br.Tiled("boardwall", new Vector3(0, 6.4f, c0.z), new Vector3(s.x, 0.82f, s.z), q, 2.4f, 2.4f, true); br.Wood("oak", new Vector3(0, H - 0.12f, c0.z + 0.19f), new Vector3(4.6f, 0.24f, 0.16f), no); br.Wood("oak", new Vector3(0, 4.52f, c0.z + 0.2f), new Vector3(4.9f, 0.34f, 0.24f), no); }
                return true;
            case "Barn Door": Cut(br, "barn-door", new Vector3(c0.x, 0.02f, c0.z), q * Quaternion.Euler(0, 90, 0), s.z, s.y, 0.12f); return true;
            case "Loft Door": { float h = 3.1f; Cut(br, "barn-loft", new Vector3(0, 7.15f, D / 2 + 0.10f), no, h * A("barn-loft"), h, 0.12f); foreach (int e in new[] { -1, 1 }) { br.Wood("oak", new Vector3(e * (h * A("barn-loft") / 2 + 0.1f), 7.15f + h / 2, D / 2 + 0.12f), new Vector3(0.22f, h + 0.3f, 0.2f), no); br.Wood("oak", new Vector3(0, 7.05f + (e > 0 ? h + 0.2f : 0), D / 2 + 0.12f), new Vector3(h * A("barn-loft") + 0.5f, 0.22f, 0.2f), no); } } return true;
            case "Hoist Beam": br.Wood("oak", new Vector3(0, 11.4f, c0.z), new Vector3(0.34f, 0.36f, 2.6f), no); br.Tiled("sack", new Vector3(0, 10.75f, D / 2 + 0.55f), new Vector3(0.05f, 1.2f, 0.05f), no, 0.4f, 0.4f); return true;
            case "Hay Bale":
                Bale(br, foot9(c0, s), q);
                if (First("inside"))
                {   // more hay stacked at the back, the horse-breeder's saddle, a barrel or two, the pitchfork against the door post and the cart outside
                    for (int i = 0; i < 5; i++) for (int j = 0; j < 3 - i / 2; j++) Bale(br, new Vector3(-W / 2 + 1.1f + i * 1.28f + (j & 1) * 0.3f, j * 0.80f, -D / 2 + 0.75f), Quaternion.Euler(0, (i * 7 + j * 11) % 9 - 4, 0)); Stop(root, "Hay Stack", new Vector3(-W / 2 + 3.7f, 1.1f, -D / 2 + 0.75f), new Vector3(6.6f, 2.2f, 0.95f), no);
                    float h = 1.35f; Vector3 sd = new Vector3(W / 2 - 1.1f, 0, -5.5f); Quaternion sq = Quaternion.Euler(0, -90, 0); foreach (float z in new[] { -0.22f, 0.22f }) Cut(br, "saddle", sd + sq * new Vector3(0, 0, z), sq, h * A("saddle"), h, 0.10f); br.Wood("oak", sd + Vector3.up * (h * 0.38f), new Vector3(1.0f, 0.14f, 0.36f), sq); Puff(br, "cryptred", sd + Vector3.up * (h * 0.66f), new Vector3(0.9f, 0.34f, 0.46f), sq, 2.4f, 0.8f); Stop(root, "Saddle Stand", sd + Vector3.up * 0.6f, new Vector3(0.7f, 1.2f, 1.2f), no);
                    for (int i = 0; i < 2; i++) { Vector3 b = new Vector3(W / 2 + 0.75f, 0, D / 2 - 1.2f - i * 0.95f); br.Turned("barrel", b, no, new[] { 0f, 0.15f, 0.45f, 0.75f, 0.9f }, new[] { 0.29f, 0.34f, 0.38f, 0.34f, 0.29f }, 14, 4f, 0f, true); br.Disc("logend", b + Vector3.up * 0.88f, Vector3.up, Vector3.forward, 0.29f, 14, new Vector2(0.5f, 0.5f), new Vector2(0.4f, 0.4f)); Stop(root, "Barn Barrel", b + Vector3.up * 0.45f, new Vector3(0.66f, 0.9f, 0.66f), no); }
                    Cut(br, "pitchfork", new Vector3(W / 2 - 0.9f, 0, D / 2 + 0.62f), Quaternion.Euler(-9, 0, 0), 1.75f * A("pitchfork"), 1.75f, 0.05f); Cart9(br, root, new Vector3(-W / 2 - 2.6f, 0, 3.6f), Quaternion.Euler(0, 78, 0));
                }
                return true;
        }
        return false;
    }
    static Vector3 foot9(Vector3 c, Vector3 s) => c + Vector3.down * (s.y / 2);
    static void Cart9(Brush br, Transform root, Vector3 at, Quaternion q)
    {   // his cart: a side and a wheel to each side, boards between
        float w = 3.5f, h = w / Its("cart").aspect; Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z); foreach (int e in new[] { -1, 1 }) { Cut(br, "cart", P(0, 0, e * 0.62f), q, w, h, 0.08f); br.Turned("cryptiron", P(w * 0.268f, h * 0.36f, e * 0.6f), q * Quaternion.Euler(90 * e, 0, 0), new[] { 0f, 0.14f }, new[] { 0.10f, 0.08f }, 8, 1f); }
        br.Tiled("oak", P(w * 0.13f, h * 0.55f, 0), new Vector3(w * 0.66f, 0.07f, 1.2f), q, 2.6f, 0.45f, true); br.Tiled("oak", P(w * 0.45f, h * 0.76f, 0), new Vector3(0.07f, h * 0.42f, 1.2f), q, 2.6f, 0.45f, true); br.Tiled("oak", P(-w * 0.18f, h * 0.76f, 0), new Vector3(0.07f, h * 0.42f, 1.2f), q, 2.6f, 0.45f, true); br.Turned("beam", P(w * 0.268f, h * 0.36f, -0.6f), q * Quaternion.Euler(90, 0, 0), new[] { 0f, 1.2f }, new[] { 0.06f, 0.06f }, 8, 1f); Bale(br, P(w * 0.24f, h * 0.58f, 0), q * Quaternion.Euler(0, 90, 0)); Stop(root, "Cart", P(0.4f, 0.8f, 0), new Vector3(2.7f, 1.6f, 1.4f), q);
    }

    static bool PaintSaw(Brush br, Transform root, string nm, Vector3 c0, Vector3 s, Quaternion q, Func<string, bool> First, float W, float D)
    {
        Quaternion no = squarely; Vector3 along = q * Vector3.forward; switch (nm)
        {
            case "Deck": br.Tiled("bridgeplank", c0, s, q, 2.3f, 2.3f); return true;
            case "Footing": br.Tiled("mossy", c0, s, q, 2.4f, 2.4f); return true;
            case "Shed Post": { float y = 0.08f; Vector3 f = new Vector3(c0.x, y, c0.z); StoneFoot(br, f, 0.62f, 1.05f); br.Wood("oak", new Vector3(c0.x, 2.75f, c0.z), new Vector3(0.38f, 3.7f, 0.38f), no); foreach (int e in new[] { -1, 1 }) { if (Mathf.Abs(c0.z + e * 1.2f) < D / 2) Timber(br, f + Vector3.up * 3.3f, f + new Vector3(0, 4.5f, e * 1.2f), 0.2f, Vector3.right); if (Mathf.Abs(c0.x + e * 1.2f) < W / 2) Timber(br, f + Vector3.up * 3.3f, f + new Vector3(e * 1.2f, 4.5f, 0), 0.2f, Vector3.forward); } br.Wood("oak", new Vector3(c0.x, 4.62f, 0), new Vector3(0.3f, 0.3f, D), no); } return true;
            case "Back Wall":
                br.Tiled("boardwall", c0, s, q, 2.4f, 2.4f, true); br.Wood("oak", new Vector3(0, 0.5f, c0.z + 0.2f), new Vector3(s.x, 0.22f, 0.12f), no); br.Wood("oak", new Vector3(0, 2.6f, c0.z + 0.2f), new Vector3(s.x, 0.22f, 0.12f), no);
                foreach (float z in new[] { -D / 2 + 0.2f, 0f, D / 2 - 0.2f }) { br.Wood("oak", new Vector3(0, 4.62f, z), new Vector3(W, 0.34f, 0.3f), no); br.Wood("oak", new Vector3(0, 5.75f, z), new Vector3(0.3f, 2.1f, 0.26f), no); foreach (int e in new[] { -1, 1 }) Timber(br, new Vector3(e * 3.4f, 4.7f, z), new Vector3(e * 0.1f, 6.1f, z), 0.24f, Vector3.forward); }
                // the logs waiting at the back, his heap of sawn boards in a crib
                LogRack(br, new Vector3(-W / 2 + 2.45f, 0.10f, -3.2f)); Stop(root, "Log Pile", new Vector3(-W / 2 + 2.45f, 1.3f, -3.2f), new Vector3(3.7f, 2.4f, 3.5f), no);
                return true;
            case "Saw Frame L": if (First("frame")) { Carved(br, "saw-frame", new Vector3(0, 0.05f, c0.z), no, 0, new Vector3(2.55f, 3.75f, 1.05f)); Cut(br, "saw-disc", new Vector3(W / 2 - 1.6f, 0.08f, 2.3f), Quaternion.Euler(0, -90, 0), 1.35f, 1.35f / Its("saw-disc").aspect, 0.10f); Stop(root, "Spare Blade", new Vector3(W / 2 - 1.6f, 0.65f, 2.3f), new Vector3(0.5f, 1.3f, 1.35f), no); } return true;
            case "Saw Frame R": case "Saw Head": case "Saw Blade": return true;
            case "Carriage": foreach (int e in new[] { -1, 1 }) br.Tiled("cryptiron", new Vector3(e * 0.52f, 0.14f, 0), new Vector3(0.08f, 0.10f, s.z + 0.6f), no, 0.7f, 0.7f); for (int i = -5; i <= 5; i++) br.Wood("oak", new Vector3(0, 0.10f, i * 0.95f), new Vector3(1.5f, 0.07f, 0.24f), no); foreach (float z in new[] { 2.3f, -2.3f }) Carved(br, "log-carriage", new Vector3(0, 0.12f, z), Quaternion.Euler(0, 90, 0), 0, new Vector3(2.2f, 1.30f, 1.25f)); return true;
            case "Log": RoundLog(br, c0 - along * (s.z / 2), c0 + along * (s.z / 2), s.x * 0.56f); return true;
            case "Planks": br.Tiled("oak", c0, s, q, 2.6f, 0.45f, true); if (First("crib")) { Carved(br, "sawn-planks", new Vector3(5.5f, 0.08f, -3.6f), no, 0, new Vector3(2.5f, 1.35f, 1.8f)); Stop(root, "Sawn Boards", new Vector3(5.5f, 0.65f, -3.6f), new Vector3(2.6f, 1.2f, 1.7f), no); } return true;
            case "Sawdust": Carved(br, "sawdust-pile", new Vector3(c0.x, 0.06f, c0.z), no, 0, new Vector3(2.7f, 0.92f, 2.6f)); return true;
        }
        return false;
    }

    static bool PaintTombHill(Brush br, Transform root, string nm, Vector3 c0, Vector3 s, Quaternion q, Func<string, bool> First)
    {
        Quaternion no = squarely; float A(string n) => Its(n).aspect; Vector3 foot = c0 + Vector3.down * (s.y / 2); switch (nm)
        {
            case "Tomb Wall": case "Tomb Back": case "Tomb Step": br.Tiled("mossy", c0, s, q, 2.4f, 2.4f); return true;
            case "Tomb Roof": return true;
            case "Tomb Moss": case "Carved Crook": case "Tomb Turf Crown": return true;
            case "Tomb Turf":
                {   // the green hill over it, stones breaking through, flowers in the grass
                    const int N = 26, M = 9; const float hx = 5.6f, hz = 5.2f, hy = 5.1f, cz = -1.55f; var p = new Vector3[(N + 1) * (M + 1)]; var n = new Vector3[p.Length]; var uv = new Vector2[p.Length];
                    for (int j = 0; j <= M; j++) for (int i = 0; i <= N; i++) { float a = -i * Mathf.PI * 2 / N, u = j / (float)M * Mathf.PI / 2, bump = 1 + 0.045f * Mathf.Sin(a * 5 + j) + 0.03f * Mathf.Sin(a * 9 + 2); Vector3 d = new Vector3(Mathf.Sin(a) * Mathf.Cos(u) * hx * bump, Mathf.Pow(Mathf.Sin(u), 0.92f) * hy, Mathf.Cos(a) * Mathf.Cos(u) * hz * bump); int k = j * (N + 1) + i; p[k] = d + new Vector3(0, -0.35f, cz); p[k].z = Mathf.Min(p[k].z, 2.72f); n[k] = new Vector3(d.x / hx, d.y / hy + 0.25f, d.z / hz).normalized; uv[k] = new Vector2(p[k].x / 3f, (p[k].z - p[k].y * 0.6f) / 3f); }
                    br.Round("turf", p, n, uv, N + 1); for (int i = 0; i < 9; i++) { float a = (50 + i * 32.5f) * Mathf.Deg2Rad; Vector3 at = new Vector3(Mathf.Sin(a) * hx * 1.02f, 0.05f, cz + Mathf.Cos(a) * hz * 1.02f); if (at.z > 2.2f) continue; float w = 1.5f + (i % 3) * 0.35f; Rocks(br, at + Vector3.down * 0.35f, w * 1.1f, i * 70); }
                    for (int i = 0; i < 16; i++) { float a = i * 2.39996f, u = 0.25f + (i % 5) * 0.19f; Vector3 at = new Vector3(Mathf.Sin(a) * Mathf.Cos(u) * hx, Mathf.Pow(Mathf.Sin(u), 0.92f) * hy - 0.45f, cz + Mathf.Cos(a) * Mathf.Cos(u) * hz); if (at.z > 2.4f) continue; Wild(br, i % 3 == 0 ? "tall-grass" : "wildflowers", at, i % 3 == 0 ? 0.7f : 0.5f, i * 50); }
                    foreach (int e in new[] { -1, 1 }) { Rocks(br, new Vector3(e * 3.55f, -0.1f, 2.7f), 1.9f, e * 25); Wild(br, "wildflowers", new Vector3(e * 2.7f, -0.1f, 3.75f), 0.6f, e * 30); Stop(root, "Hill", new Vector3(e * 3.9f, 1.2f, -1.5f), new Vector3(2.6f, 2.6f, 6.4f), no); }
                    Stop(root, "Hill Back", new Vector3(0, 1.2f, -4.9f), new Vector3(6.4f, 2.6f, 3.2f), no);
                }
                return true;
            case "Tomb Pillar": br.Tiled("mossy", c0, new Vector3(0.74f, s.y, 0.74f), no, 2.4f, 2.4f); foreach (float y in new[] { 0.16f, s.y - 0.14f }) br.Tiled("mossy", new Vector3(c0.x, y, c0.z), new Vector3(0.98f, 0.32f, 0.98f), no, 2.4f, 2.4f, true); return true;
            case "Tomb Lintel": br.Tiled("mossy", c0 + Vector3.up * 0.13f, new Vector3(5.5f, 0.52f, 1.0f), no, 2.4f, 2.4f, true); return true;
            case "Tomb Pediment": { Vector3 m = new Vector3(0, 3.92f, 3.05f); br.Tiled("mossy", m, new Vector3(4.6f, 1.06f, 0.86f), no, 2.4f, 2.4f, true); Cut(br, "tomb-crooks", m + new Vector3(0, -0.52f, 0.44f), no, 3.0f, 1.04f, 0.03f, 0, 1, false); foreach (int e in new[] { -1, 1 }) br.Tiled("mossy", m + new Vector3(e * 2.35f, -0.05f, 0.02f), new Vector3(0.72f, 0.94f, 0.96f), no, 1.9f, 1.9f); for (int i = -2; i <= 2; i++) Wild(br, i % 2 == 0 ? "tall-grass" : "wildflowers", m + new Vector3(i * 1.05f, 0.42f, -0.1f), 0.5f, i * 33); } return true;
            case "Tomb Door (ajar)":
                { Vector3 d = new Vector3(-1.18f, c0.y, 3.28f); Carved(br, "tomb-door", d + Vector3.down * (s.y / 2), q, 0, new Vector3(1.42f, s.y, 0.34f)); } return true;
            case "Old Gravestone": { bool a = First("grave" + Mathf.RoundToInt(c0.x)) && c0.x < 0; string g = a ? "gravestone-a" : "gravestone-b"; float h = 1.55f; cutRim = "cstone"; Cut(br, g, new Vector3(c0.x, -0.32f, c0.z), q, h * A(g), h, 0.24f); cutRim = null; foreach (int e in new[] { -1, 1 }) Wild(br, e < 0 ? "wildflowers" : "tall-grass", new Vector3(c0.x + e * 0.6f, -0.12f, c0.z + 0.25f), 0.45f, c0.x * 40); } return true;
        }
        return false;
    }

    // his log pile: six logs, three, two and one, between four stout posts pinned to a beam across the front and the back
    static void LogRack(Brush br, Vector3 at)
    {
        const float r = 0.48f; for (int j = 0; j < 3; j++) for (int i = 0; i < 3 - j; i++)
            { Vector3 c = at + new Vector3((i - (2 - j) / 2f) * 1.0f, 0.30f + r + j * 0.85f, 0); float z0 = -1.62f + (i * 5 + j * 3) % 4 * 0.07f, z1 = 1.62f - (i * 7 + j * 5) % 4 * 0.10f - j * 0.12f; Quaternion q = Quaternion.FromToRotation(Vector3.up, Vector3.forward); br.Turned("bark", c + Vector3.forward * z0, q, new[] { 0f, z1 - z0 }, new[] { r, r * 0.97f }, 14, 3f, i * 1.3f + j); foreach (int e in new[] { -1, 1 }) br.Disc("logend", c + Vector3.forward * (e < 0 ? z0 : z1), Vector3.forward * e, Quaternion.Euler(0, 0, i * 70 + j * 130) * Vector3.up, r * (e < 0 ? 1f : 0.97f), 14, new Vector2(0.5f, 0.5f), new Vector2(0.415f, 0.415f)); }
        foreach (int z in new[] { -1, 1 })
        {
            br.Wood("oak", at + new Vector3(0, 0.18f, z * 1.05f), new Vector3(3.2f, 0.30f, 0.26f), squarely);
            foreach (int e in new[] { -1, 1 }) { float h = z > 0 ? 2.05f : 2.3f; Vector3 p = at + new Vector3(e * 1.68f, 0, z * 1.05f); br.Wood("oak", p + Vector3.up * (h / 2), new Vector3(0.34f, h, 0.34f), squarely); br.Wood("oak", p + Vector3.up * (h + 0.03f), new Vector3(0.27f, 0.07f, 0.27f), squarely); br.Turned("cryptiron", p + new Vector3(0, 0.22f, z * 0.17f), Quaternion.FromToRotation(Vector3.up, Vector3.forward * z), new[] { 0f, 0.035f, 0.055f }, new[] { 0.075f, 0.065f, 0.001f }, 8, 1f); }
        }
    }

    // his dipper: a little coopered cup in two iron hoops, its handle slanting up from the rim
    static void Dipper(Brush br, Vector3 foot, Quaternion q)
    {
        br.Turned("barrel", foot, q, new[] { 0f, 0.19f }, new[] { 0.095f, 0.115f }, 12, 3f, 0f, true); br.Turned("barrel", foot, q, new[] { 0.19f, 0.191f }, new[] { 0.115f, 0.092f }, 12, 3f); br.Disc("cryptdark", foot + Vector3.up * 0.186f, Vector3.up, Vector3.forward, 0.094f, 12, new Vector2(0.5f, 0.5f), new Vector2(0.2f, 0.2f));
        foreach (float y in new[] { 0.045f, 0.145f }) { float r = 0.099f + y * 0.105f; br.Turned("cryptiron", foot + Vector3.up * (y - 0.013f), q, new[] { 0f, 0.001f, 0.025f, 0.026f }, new[] { r - 0.006f, r, r + 0.002f, r - 0.006f }, 12, 1f); }
        RoundLog(br, foot + q * new Vector3(0, 0.150f, 0.10f), foot + q * new Vector3(0, 0.255f, 0.46f), 0.021f, "oak");
    }

    static bool PaintBridge(Brush br, string nm, Vector3 c0, Vector3 s, Quaternion q)
    {   // his footbridge: broad planks across, chunky capped posts, two rails, a timber under each edge and stout legs
        Vector3 up = q * Vector3.up, f = q * Vector3.forward; switch (nm)
        {
            case "Deck": br.Tiled("bridgeplank", c0, s, q, 2.2f, 2.2f, true); foreach (int e in new[] { -1, 1 }) br.Wood("oak", c0 + q * new Vector3(e * (s.x / 2 + 0.04f), -0.10f, 0), new Vector3(0.18f, 0.36f, s.z + 0.04f), q); return true;
            case "Rail": foreach (float y in new[] { -0.10f, -0.60f }) RoundLog(br, c0 + up * y - f * (s.z / 2), c0 + up * y + f * (s.z / 2), 0.095f, "oak", false); return true;
            case "Rail Post": { Quaternion y = Quaternion.LookRotation(new Vector3(f.x, 0, f.z)); Vector3 g = c0 - up * 0.62f; Post9(br, g, 0.28f, 1.34f, y, false); foreach (var (h, w, t) in new[] { (1.36f, 0.36f, 0.05f), (1.45f, 0.39f, 0.15f), (1.55f, 0.33f, 0.06f) }) br.Wood("oak", g + Vector3.up * h, new Vector3(w, t, w), y);
                    foreach (float h in new[] { 0.90f, 0.40f }) foreach (int e in new[] { -1, 1 }) { Vector3 n = y * Vector3.right * e; br.Turned("cryptiron", c0 + up * (h - 0.5f) + n * 0.13f, Quaternion.FromToRotation(Vector3.up, n), new[] { 0f, 0.03f, 0.045f }, new[] { 0.055f, 0.05f, 0.001f }, 8, 1f); } } return true;   // (a chunky cap, and a bolt through at each rail)
            case "Pile": br.Wood("oak", c0, new Vector3(0.44f, s.y, 0.44f), q); foreach (int e in new[] { -1, 1 }) Timber(br, c0 + Vector3.up * (s.y / 2 - 1.0f), c0 + Vector3.up * (s.y / 2 - 0.15f) + Flat9(e), 0.18f, Vector3.Cross(Flat9(e), Vector3.up)); return true;
        }
        return false;
    }
    static Vector3 Flat9(int e) => Quaternion.Euler(0, 46.9f, 0) * new Vector3(0, 0, e * 0.95f);

    // the market's bunting: little pennants of blue and gold, each still its own
    static void PaintBunting(Transform village)
    {
        foreach (var r in village.GetComponentsInChildren<Renderer>(true))
        {
            if (r.sharedMaterial == null || r.sharedMaterial.name.StartsWith("Valley", StringComparison.Ordinal)) continue; Transform k = r.transform; Vector3 s = k.localScale, at = k.localPosition; string mat = r.sharedMaterial.name;
            if (k.name == "Bunting")
            {
                int w9 = mat.Contains("Blue") ? 4 : mat.Contains("Red") ? 3 : new[] { 5, 6, 9 }[Mathf.Abs(Mathf.RoundToInt(at.x * 1.7f + at.z)) % 3]; float u9 = new[] { 0.044f, 0.104f, 0.201f, 0.295f, 0.389f, 0.482f, 0.575f, 0.669f, 0.761f, 0.854f }[w9]; var pn = Its("pennants"); Quaternion up = Quaternion.Inverse(k.localRotation);
                Dress(k, b => { foreach (int e in new[] { -1, 1 }) { Vector3 f = up * Vector3.forward * e, side = up * Vector3.right * (e * 0.22f), top = up * Vector3.up * 0.2f, tip = up * Vector3.down * 0.32f; Vector3 low = up * Vector3.down * 0.34f; b.Quad(pn.sheet, low - side * 1.15f, top - side * 1.15f, top + side * 1.15f, low + side * 1.15f, pn.At(u9 - 0.042f, 0f), pn.At(u9 - 0.042f, 1f), pn.At(u9 + 0.042f, 1f), pn.At(u9 + 0.042f, 0f), f); } });
                continue;
            }
            // the gate's own guards wear his kettle hat and carry his spear
            if (k.name == "Kettle Helm" && CarvedOf("guard-helmet") != null) { Dress(k, b => Carved(b, "guard-helmet", new Vector3(0, -0.25f, 0.01f), squarely, 0, new Vector3(0.40f, 0.38f, 0.41f))); continue; }
            if (k.name == "Helm Brim" || k.name == "Spearhead") { r.enabled = false; continue; }
            if (k.name == "Shaft" && k.parent != null && k.parent.name == "Spear") { float h9 = 2.25f; Dress(k, b => Cut(b, "guard-spear", new Vector3(0.135f, -1.02f, 0), Quaternion.Euler(0, 180, 0), h9 * Its("guard-spear").aspect, h9, 0.03f)); continue; }
            bool fair = false; for (Transform t = k.parent; t != null && !fair; t = t.parent) fair = t.name == "Fair"; if (!fair || r.GetComponentInParent<LuminarRig>() != null) continue;
            switch (k.name)
            {   // the two games: painted oak, iron and rope
                case "Striker Base": Dress(k, b => { b.Tiled("boardwall", Vector3.zero, s * 0.96f, squarely, 1.6f, 1.6f, true); foreach (int e in new[] { -1, 1 }) { b.Wood("oak", new Vector3(e * s.x * 0.47f, 0, 0), new Vector3(0.12f, s.y * 1.06f, s.z), squarely); b.Wood("oak", new Vector3(0, 0, e * s.z * 0.47f), new Vector3(s.x, s.y * 1.06f, 0.12f), squarely); } }); break;
                case "Striker Post": Dress(k, b => { Carved(b, "strikers-bell", new Vector3(0, s.y * 0.5f - 0.05f, 0), squarely, 1.25f); b.Wood("oak", Vector3.zero, s, squarely); foreach (float y in new[] { -0.44f, 0f, 0.44f }) b.Tiled("cryptiron", new Vector3(0, y * s.y, 0), new Vector3(s.x * 1.12f, 0.12f, s.z * 1.15f), squarely, 0.8f, 0.8f, true); }); break;
                case "Mark": r.sharedMaterial = Painted("gold"); break;
                case "Pad": Dress(k, b => { b.Turned("oak", Vector3.down * 0.03f, squarely, new[] { 0f, 0.10f }, new[] { 0.30f, 0.28f }, 14, 1f, 0f, true); }); break;
                case "Mallet": case "Ring Table": case "Peg Board": case "Board Leg": Dress(k, b => b.Wood("oak", Vector3.zero, s, squarely)); break;
                case "Mallet Head": Dress(k, b => { b.Turned("oak", Vector3.back * s.z / 2, Quaternion.Euler(90, 0, 0), new[] { 0f, s.z }, new[] { 0.15f, 0.15f }, 12, 1f, 0f, true); foreach (float z in new[] { -0.36f, 0.36f }) b.Turned("cryptiron", new Vector3(0, 0, z * s.z - 0.03f), Quaternion.Euler(90, 0, 0), new[] { 0f, 0.06f }, new[] { 0.162f, 0.162f }, 12, 1f, 0f, true); }); break;
                case "Peg": Dress(k, b => { b.Turned("oak", Vector3.down * s.y / 2, squarely, new[] { 0f, s.y * 0.8f, s.y }, new[] { 0.035f, 0.032f, 0.012f }, 8, 0.5f, 0f, true); }); break;
                case "Ring": Dress(k, b => { const int N = 14; for (int i = 0; i < N; i++) { float a0 = i * Mathf.PI * 2 / N, a1 = (i + 1) * Mathf.PI * 2 / N; b.Beam("thatch", new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.11f, new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.11f, 0.035f, 0.035f, Vector3.up); } }); break;
            }
        }
    }

    // ---------- the palisade and the gate ----------
    static void PaintGateway(Transform village)
    {
        Transform wall = village.Find("Palisade"); if (wall == null) return; var br = new Brush(); Vector3 mid = Vector3.zero; int n = 0; foreach (Transform k in wall) if (k.name == "Stake") { mid += k.localPosition; n++; } if (n > 0) mid /= n; var hold = new GameObject("Stakes").transform; hold.SetParent(wall, false); hold.localPosition = mid; Vector3 last = Vector3.zero;
        for (int i = wall.childCount - 1; i >= 0; i--)
        {
            Transform k = wall.GetChild(i); if (k.name == "Stake Point") { Object.DestroyImmediate(k.gameObject); continue; } if (k.name != "Stake") continue; Vector3 p = k.localPosition, s = k.localScale; Quaternion q = k.localRotation * Quaternion.Euler(0, 90, 0); Vector3 foot = p - Vector3.up * (s.y / 2) - mid;
            Turn(br, "stake", foot, q, s.y + 0.25f, 1f, 0f, 0.52f / ((s.y + 0.25f) * Its("stake").aspect), 10); Object.DestroyImmediate(k.GetComponent<MeshRenderer>()); Object.DestroyImmediate(k.GetComponent<MeshFilter>());
            if (last != Vector3.zero && (p - last).magnitude < 0.9f) foreach (float y in new[] { 0.95f, 2.55f }) { Vector3 a = new Vector3(p.x, p.y - s.y / 2 + y, p.z) - mid, b = new Vector3(last.x, p.y - s.y / 2 + y, last.z) - mid, o = q * Vector3.forward; foreach (int e in new[] { -1, 1 }) br.Beam("oak", a + o * (e * 0.26f), b + o * (e * 0.26f), 0.20f, 0.10f, o * e); } last = p;   // (the rails that hold them, outside and in)
        }
        br.Hang(hold, 0); Transform gate = wall.Find("East Gate"); if (gate == null) return; br = new Brush(); float half = 2.7f; foreach (Transform k in gate) if (k.name == "Gate Post") half = Mathf.Abs(k.localPosition.x); Quaternion id = squarely; float A(string t) => Its(t).aspect;
        foreach (int e in new[] { -1, 1 })
        {
            Vector3 f = new Vector3(e * half, 0, 0); StoneFoot(br, f + Vector3.down * 0.2f, 0.98f, 1.55f); Post9(br, f + Vector3.up * 1.2f, 0.72f, 4.5f, id); Band(br, f + Vector3.up * 1.48f, 0.80f, id, 0.2f);
            // the leaf, standing open: planks between iron straps, a ring to pull it by
            Transform leaf = null; foreach (Transform k in gate) if (k.name == "Gate Leaf" && k.localPosition.x * e > 0) leaf = k; if (leaf != null) { Vector3 c = leaf.localPosition, s = leaf.localScale; Quaternion q = leaf.localRotation; br.Tiled("boardwall", c, new Vector3(0.13f, s.y, s.z), q, 2.0f, 2.0f); for (int i = 0; i < 6; i++) { float z = (i - 2.5f) * s.z / 6; foreach (int w in new[] { -1, 1 }) { Vector3 b = c + q * new Vector3(w * 0.065f, s.y / 2, 0); Vector3 l = b + q * new Vector3(0, 0, z - s.z / 12), r = b + q * new Vector3(0, 0, z + s.z / 12), t = c + q * new Vector3(0, s.y / 2 + 0.26f, z); br.Quad("boardwall", l, t, t, r, new Vector2(i / 6f, 0), new Vector2(i / 6f + 0.08f, 0.13f), new Vector2(i / 6f + 0.08f, 0.13f), new Vector2(i / 6f + 0.16f, 0), q * new Vector3(w, 0.2f, 0)); } } foreach (float y in new[] { -0.95f, 0.95f }) br.Tiled("cryptiron", c + q * new Vector3(0, y, 0), new Vector3(0.19f, 0.18f, s.z * 0.98f), q, 0.7f, 0.7f, true); foreach (int w in new[] { -1, 1 }) for (int i = 0; i < 10; i++) { Vector3 R(int j) => c + q * new Vector3(w * 0.12f, -0.1f + Mathf.Cos(j * 0.628f) * 0.17f, -s.z * 0.36f + Mathf.Sin(j * 0.628f) * 0.17f); br.Beam("cryptiron", R(i), R(i + 1), 0.05f, 0.05f, q * new Vector3(w, 0, 0)); } }
            // a banner before and behind, a lantern on its bracket outside
            foreach (int z in new[] { -1, 1 }) { Vector3 m = f + new Vector3(0, 3.92f, z * 0.45f); br.Turned("gold", m + Vector3.left * 0.5f, Quaternion.Euler(0, 0, -90), new[] { 0f, 0.02f, 0.1f, 0.9f, 0.98f, 1f }, new[] { 0.01f, 0.06f, 0.035f, 0.035f, 0.06f, 0.01f }, 8, 1f); Cut(br, "gate-banner", m + Vector3.down * 1.98f + Vector3.forward * (z * 0.03f), Quaternion.Euler(0, z > 0 ? 0 : 180, 0), 0.80f, 2.0f, 0f); }
            foreach (float a in new[] { 0f, 90f }) br.Card("lantern", new Vector3(e * (half - 0.62f), 4.12f, 0.1f), Quaternion.Euler(0, a, 0) * Vector3.forward, 0.52f, 0.86f, null, 0.345f, 0f, 1f, 0.8f); br.Wood("oak", new Vector3(e * (half - 0.45f), 4.66f, 0.1f), new Vector3(0.5f, 0.10f, 0.10f), id);
            Timber(br, new Vector3(e * (half - 0.2f), 4.35f, 0), new Vector3(e * (half - 1.1f), 5.1f, 0), 0.2f, Vector3.forward);
        }
        RoundLog(br, new Vector3(-half - 0.95f, 5.25f, 0), new Vector3(half + 0.95f, 5.25f, 0), 0.36f, "oak"); foreach (int e in new[] { -1, 1 }) { br.Turned("cryptiron", new Vector3(e * 1.05f - 0.09f, 5.25f, 0), Quaternion.Euler(0, 0, -90), new[] { 0f, 0.18f }, new[] { 0.385f, 0.385f }, 14, 1f, 0f, true); br.Tiled("cryptiron", new Vector3(e * 1.05f, 4.8f, 0), new Vector3(0.07f, 0.35f, 0.07f), id, 0.5f, 0.5f); }
        float sw = 3.3f, sh = sw / A("gate-sign"); foreach (int e in new[] { -1, 1 }) Cut(br, "gate-sign", new Vector3(0, 4.72f - sh, e * 0.05f), Quaternion.Euler(0, e > 0 ? 0 : 180, 0), sw, sh, 0.10f, 0, 1, false);   // (his board, to be read coming and going)
        foreach (Transform k in gate) { var r = k.GetComponent<MeshRenderer>(); if (r != null) { Object.DestroyImmediate(r); Object.DestroyImmediate(k.GetComponent<MeshFilter>()); } } br.Hang(gate, 0);
    }

    // ---------- what tells one house from another ----------
    static readonly Dictionary<string, string> silvered = new Dictionary<string, string> { { "log", "greylog" }, { "logend", "greylogend" }, { "planks", "greyplanks" }, { "board", "greyboard" }, { "tip", "greyboard" } };   // the Lake House: its logs gone grey with the weather off the water
    static void PaintOwn(Brush br, Transform root, string name, float W, float D)
    {
        float A(string n) => Its(n).aspect; Quaternion no = squarely; float zf = D / 2 + 0.16f, deck = 0f, half = W / 2, rise = 0, zg = zf; var pd = root.Find("Porch Deck"); if (pd != null) deck = pd.localPosition.y + pd.localScale.y / 2; var gb = root.Find("Gables"); float eave = gb != null ? gb.localPosition.y : 4.4f; if (gb != null) { var g = gb.GetComponent<MeshFilter>(); if (g != null && g.sharedMesh != null) foreach (var v in g.sharedMesh.vertices) { rise = Mathf.Max(rise, v.y); zg = Mathf.Max(zg, v.z + 0.26f); } }
        void Boxes() { foreach (var n in new[] { "Balcony Rail Front" }) { var r = root.Find(n); if (r == null) continue; Vector3 c = r.localPosition, s = r.localScale; for (int i = -1; i <= 1; i++) { Vector3 at = c + new Vector3(i * s.x * 0.3f, 0.30f, 0.12f); br.Wood("oak", at + new Vector3(0, -0.16f, 0.12f), new Vector3(1.25f, 0.22f, 0.28f), no); br.Card("flowers", at + new Vector3(0, 0.06f, 0.30f), Vector3.forward, 1.6f, 0.78f, null, 0, 0, 1, 1, new Vector3(0, 0.7f, 0.7f)); br.Card("flowers", at + new Vector3(0, 0.16f, 0.12f), new Vector3(0, 0.5f, 0.86f), 1.45f, 0.5f, null, 0, 0.3f, 1, 1, Vector3.up); } } }
        switch (name)
        {
            case "Martha's Bakehouse":
                {   // the loaf on its board, hung out from the corner post
                    var dh = root.Find("Door Hinge"); Vector3 p = new Vector3((dh != null ? dh.localPosition.x + 0.7f : 0f) + 2.15f, 3.42f, D / 2 + 0.05f); br.Wood("oak", p + new Vector3(0, 0, 0.85f), new Vector3(0.13f, 0.13f, 1.75f), no); br.Turned("cryptiron", p + new Vector3(0, 0, 1.68f), Quaternion.Euler(90, 0, 0), new[] { 0f, 0.14f }, new[] { 0.11f, 0.09f }, 10, 1f, 0f, true); br.Beam("oak", p + new Vector3(0, -0.7f, 0.02f), p + new Vector3(0, -0.05f, 0.7f), 0.1f, 0.1f, Vector3.right); foreach (float z in new[] { 0.62f, 1.38f }) br.Tiled("cryptiron", p + new Vector3(0, -0.14f, z), new Vector3(0.03f, 0.2f, 0.03f), no, 0.4f, 0.4f); Cut(br, "loaf-sign", p + new Vector3(0, -1.17f, 1.0f), Quaternion.Euler(0, 90, 0), 1.15f, 0.96f, 0.11f);
                    Bench9(br, "long-bench-front", new Vector3(W / 2 - 2.6f, 0, D / 2 + 0.75f), no, 2.1f, 0.48f, 0.42f, 0.995f); Stop(root, "Bench", new Vector3(W / 2 - 2.6f, 0.24f, D / 2 + 0.75f), new Vector3(2.1f, 0.48f, 0.42f), no);
                }
                break;
            case "The Lake House": { float h = 2.0f; Cut(br, "lake-oars", new Vector3(1.75f, deck, zf + 0.22f), Quaternion.Euler(-7, 0, 0), h * A("lake-oars"), h, 0.07f); Turn(br, "lake-rope-coil", new Vector3(-1.75f, deck, zf + 0.42f), no, 0.42f); Cut(br, "lake-fishing-net", new Vector3(-W / 2 + 1.5f, deck + 0.5f, zf + 0.14f), no, 1.9f, 1.9f / A("lake-fishing-net"), 0.06f); } break;
            case "The Trapper's House":
                { float w = 2.7f; Cut(br, "antlers", new Vector3(0, eave + rise * 0.50f, zg), no, w, w / A("antlers"), 0.16f); Cut(br, "trapper-snowshoes", new Vector3(-W / 2 + 1.0f, deck + 1.0f, zf + 0.14f), no, 1.35f * A("trapper-snowshoes"), 1.35f, 0.06f); foreach (float x in new[] { -W / 2 + 0.9f, W / 2 - 1.0f }) PeltFrame(br, new Vector3(x, deck, D / 2 + 2.35f), Quaternion.Euler(0, x < 0 ? 18 : -18, 0)); }
                break;
            case "The High House":
                Boxes(); { float w = 1.9f; Vector3 b = new Vector3(-W / 2 + 2.9f, deck, D / 2 + 0.85f); Bench9(br, "long-bench-front", b, no, w, 0.52f, 0.46f, 0.995f); Cut(br, "toys", b + Vector3.up * 0.50f, no, 1.5f, 1.5f / A("toys"), 0.14f); Stop(root, "Toy Bench", b + Vector3.up * 0.26f, new Vector3(w, 0.52f, 0.46f), no); }
                {   // the swing at the side of the house: a frame off the porch, two ropes, a seat
                    Vector3 b = new Vector3(W / 2 + 2.4f, 0, D / 2 - 5.2f); if (paintLand != null) { float low = 9e9f; foreach (int e in new[] { -1, 1 }) low = Mathf.Min(low, GroundAt(paintLand, root.TransformPoint(b + new Vector3(0, 0, e * 1.25f)))); b.y = low - root.position.y; } Carved(br, "swing", b + Vector3.down * 0.12f, Quaternion.Euler(0, 90, 0), 2.85f); foreach (int e in new[] { -1, 1 }) Stop(root, "Swing Post", b + new Vector3(0, 1.4f, e * 1.25f), new Vector3(0.3f, 2.8f, 0.3f), no);
                }
                break;
            case "Hilltop Lodge": Boxes(); { float w = 3.5f; Cut(br, "oak-carving", new Vector3(0, eave + rise * 0.46f, zg), no, w, w / A("oak-carving") , 0.14f); } break;
            case "The Watchman's House": { float h = 2.2f; Quaternion lean = Quaternion.Euler(-8, 0, 0); foreach (float x in new[] { 1.45f, 2.35f }) Cut(br, "porch-spear", new Vector3(x, deck, zf + 0.34f), lean * Quaternion.Euler(0, 0, x < 2 ? -9 : 9), h * A("porch-spear"), h, 0.05f); Carved(br, "porch-shield", new Vector3(1.9f, deck + 0.02f, zf + 0.44f), lean, 0.95f); } break;
        }
    }
    static void PeltFrame(Brush br, Vector3 foot, Quaternion q)
    {   // two poles and two bars lashed together, a pelt laced on it to dry
        Vector3 P(float x, float y, float z) => foot + q * new Vector3(x, y, z); foreach (int e in new[] { -1, 1 }) { RoundLog(br, P(e * 0.62f, 0, 0.05f), P(e * 0.52f, 1.55f, -0.18f), 0.05f, "oak"); foreach (float y in new[] { 0.28f, 1.38f }) br.Turned("sack", P(e * (0.60f - y * 0.06f), y - 0.06f, 0.03f - y * 0.14f), q, new[] { 0f, 0.06f, 0.12f }, new[] { 0.06f, 0.085f, 0.06f }, 7, 2f); } foreach (float y in new[] { 0.28f, 1.38f }) RoundLog(br, P(-0.72f, y, 0.01f - y * 0.14f), P(0.72f, y, 0.01f - y * 0.14f), 0.045f, "oak"); float h = 1.18f; Cut(br, "pelt", P(0, 0.26f, 0.07f), q * Quaternion.Euler(-8, 0, 0), h * Its("pelt").aspect, h, 0.03f);
    }

    // ---------- what grows wild ----------
    // reeds, stones and lilies along the river, flowers and long grass in the meadow, a hedge behind each cottage. Laid out in patches, so that only what's near is drawn
    static void PaintWilds(Transform village, VillageLayout lay, Terrain terrain)
    {
        var meta = JsonUtility.FromJson<WorldMeta>(File.ReadAllText($"{WorldDir}/world.json")); var patches = new Dictionary<(int, int), Brush>(); var home = new GameObject("Wild Growth").transform; home.SetParent(village, false); uint seed = 9001; float Rnd() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 16777216f; } const float cell = 16f, reach = 112f;
        Vector3 mid = Centre(0, 0); Brush At(Vector3 p, out Vector3 o) { var k = (Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.z / cell)); if (!patches.TryGetValue(k, out var b)) patches[k] = b = new Brush(); o = new Vector3((k.Item1 + 0.5f) * cell, mid.y, (k.Item2 + 0.5f) * cell); return b; }
        var water = new List<(Vector3 a, Vector3 b, float w, int of)>(); if (meta.rivers != null) for (int q9 = 0; q9 < meta.rivers.Length; q9++) for (int i = 0; i + 7 < meta.rivers[q9].points.Length; i += 4) { var r = meta.rivers[q9]; var a = new Vector3(r.points[i], r.points[i + 1], r.points[i + 2]); var b = new Vector3(r.points[i + 4], r.points[i + 5], r.points[i + 6]); if (Off(a, mid) < reach + 40 || Off(b, mid) < reach + 40) water.Add((a, b, (r.points[i + 3] + r.points[i + 7]) / 2, q9)); }
        float Off(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude; float Seg(Vector3 p, Vector3 a, Vector3 b) { Vector2 q = new Vector2(p.x - a.x, p.z - a.z), d = new Vector2(b.x - a.x, b.z - a.z); float u = d.sqrMagnitude < 1e-6f ? 0 : Mathf.Clamp01(Vector2.Dot(q, d) / d.sqrMagnitude); return (q - d * u).magnitude; }
        float ToWater(Vector3 p) { float m = 999; foreach (var s in water) m = Mathf.Min(m, Seg(p, s.a, s.b) - s.w); return m; }
        float ToLane(Vector3 p) { float m = 999; if (lay.lanes != null) foreach (var l in lay.lanes) for (int i = 0; i + 3 < l.points.Length; i += 2) m = Mathf.Min(m, Seg(p, Centre(l.points[i], l.points[i + 1]), Centre(l.points[i + 2], l.points[i + 3]))); return m; }
        float ToHouse(Vector3 p, string but = null) { float m = 999; foreach (var b in lay.buildings) { if (b.name == but) continue; Vector3 q = Quaternion.Euler(0, -b.yaw, 0) * (p - Centre(b.x, b.z)); float porch = b.kind == "log" ? 4.6f : 0f, dx = Mathf.Max(0, Mathf.Abs(q.x) - b.w / 2), dz = Mathf.Max(0, q.z > 0 ? q.z - b.d / 2 - porch : -q.z - b.d / 2); m = Mathf.Min(m, Mathf.Sqrt(dx * dx + dz * dz)); } if (lay.square != null) { Vector3 q = Quaternion.Euler(0, -lay.square.yaw, 0) * (p - Centre(lay.square.x, lay.square.z)); m = Mathf.Min(m, Mathf.Max(Mathf.Abs(q.x) - lay.square.w / 2, Mathf.Abs(q.z) - lay.square.d / 2)); } return m; }
        float ToPale(Vector3 p) { if (lay.palisade == null || lay.palisade.radius <= 0) return 999; float a = Mathf.Atan2(p.z - mid.z, p.x - mid.x) * Mathf.Rad2Deg; return a > lay.palisade.from_deg - 3 && a < lay.palisade.to_deg + 3 ? Mathf.Abs(Off(p, mid) - lay.palisade.radius) : 999; }
        void Put(string what, Vector3 p, float h, float sink = 0.06f) { p.y = GroundAt(terrain, p) - sink; var br = At(p, out var o); Wild(br, what, p - o, h, Rnd() * 360); }
        var trees = new List<Vector3>(); foreach (System.Text.RegularExpressions.Match t in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText($"{WorldDir}/Villages/hearthvale.json"), "\\[\\s*(-?[\\d.]+)\\s*,\\s*(-?[\\d.]+)\\s*,\\s*\"[A-Z][a-z]+\"\\s*\\]")) trees.Add(Centre(float.Parse(t.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), float.Parse(t.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture)));
        // the river's edge
        foreach (var s in water)
        {
            Vector3 d = s.b - s.a; d.y = 0; float L = d.magnitude; if (L < 0.1f) continue; d /= L; Vector3 side = new Vector3(d.z, 0, -d.x); for (float t = 0; t < L; t += 2.3f) foreach (int e in new[] { -1, 1 })
                {
                    float dice = Rnd(); Vector3 c = s.a + d * (t + Rnd() * 1.6f); float wy = Mathf.Lerp(s.a.y, s.b.y, t / L); if (Off(c, mid) > reach) continue; float shore = Shore(terrain, new Vector3(c.x, wy, c.z), side * e, s.w); if (shore < 0) shore = s.w + 0.4f; Vector3 bank = c + side * (e * (shore - 0.55f + Rnd() * 0.7f)); if (ToHouse(bank) < 2.6f || ToLane(bank) < 2.4f || ToWater(bank) < -0.6f) continue; float g = GroundAt(terrain, bank); bool real = Mathf.Abs(g - wy) < 9f;
                    if (dice < 0.34f) for (int i = 0; i < 2; i++) { Vector3 p = bank + d * (i * 0.8f - 0.4f) + side * (-e * i * 0.3f); Put(Rnd() < 0.5f ? "cattails" : "reeds", p, 1.35f + Rnd() * 0.5f, 0.12f); }
                    else if (dice < 0.50f) { bank.y = g - 0.18f; var br = At(bank, out var o); float w = 1.1f + Rnd() * 0.9f; if (dice < 0.39f) Rocks(br, bank - o, w, Rnd() * 360); else for (int i = 0; i < 2; i++) { Vector3 p = bank + d * (i * 0.95f) + side * (e * i * 0.25f); p.y = GroundAt(terrain, p) - 0.05f; Boulder(br, "river-stone-" + (1 + (int)(Rnd() * 2.99f)), p - o, 0.55f + Rnd() * 0.55f, Rnd() * 360); } }
                    else if (dice < 0.62f && real) { Vector3 p = c + side * (e * (s.w * (0.55f + Rnd() * 0.28f))); p.y = wy + 0.035f; var br = At(p, out var o); float w = 1.5f + Rnd() * 0.8f; if (Rnd() < 0.5f) Laid(br, "lily-pads", p - o, Quaternion.Euler(0, Rnd() * 360, 0), w, w * 0.72f); else for (int i = 0; i < 4; i++) { float a = i * 1.7f + Rnd(), k = 0.55f + Rnd() * 0.4f; Laid(br, "lily-pad", p - o + new Vector3(Mathf.Cos(a), 0.004f * i, Mathf.Sin(a)) * (i * 0.26f + 0.1f), Quaternion.Euler(0, Rnd() * 360, 0), k, k * 0.86f); } }
                    else if (dice < 0.80f) Put(Rnd() < 0.4f ? "tall-grass" : "grass-tuft-2", bank + side * (e * 1.5f), 0.8f + Rnd() * 0.4f);
                }
        }
        // the meadow: clumps of flowers, long grass between
        for (int i = 0; i < 150; i++) { float a = Rnd() * Mathf.PI * 2, r = 14 + Mathf.Sqrt(Rnd()) * (reach - 18); Vector3 c = mid + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); bool bloom = Rnd() < 0.55f; int n = bloom ? 3 : 2; for (int j = 0; j < n; j++) { Vector3 p = c + new Vector3(Rnd() - 0.5f, 0, Rnd() - 0.5f) * 3.4f; if (ToHouse(p) < 2.2f || ToLane(p) < 2.0f || ToWater(p) < 4.4f || ToPale(p) < 1.6f) continue; Put(bloom ? (Rnd() < 0.5f ? "flower-patch" : "wildflowers") : Rnd() < 0.35f ? "tall-grass" : Rnd() < 0.5f ? "grass-tuft-1" : "grass-tuft-2", p, bloom ? 0.42f + Rnd() * 0.22f : 0.6f + Rnd() * 0.35f); } }
        PaintStrips();
        // his hedge, behind each cottage and down one side, wherever nothing else is
        foreach (var b in lay.buildings) if (b.kind == "cottage")
            {
                Quaternion q = Quaternion.Euler(0, b.yaw, 0); Vector3 c = Centre(b.x, b.z); const float bay = 1.86f; float w = b.w / 2 + 2.6f, z0 = -b.d / 2 - 3.0f; var run = new List<(Vector3, float)>(); for (float x = -w; x <= w; x += bay) run.Add((new Vector3(x, 0, z0), 180f)); for (float z = z0 + bay; z < b.d / 2 - 2; z += bay) run.Add((new Vector3(-w - bay / 2, 0, z), -90f));
                foreach (var (l, yaw) in run) { Vector3 p = c + q * l; if (ToHouse(p, b.name) < 2.4f || ToLane(p) < 2.7f || ToWater(p) < 4f || ToPale(p) < 2f) continue; p.y = GroundAt(terrain, p) - 0.06f; if (trees.Exists(t9 => Off(t9, p) < 1.5f)) continue; var br = At(p, out var o); Quaternion t = q * Quaternion.Euler(0, yaw, 0); foreach (float z in new[] { -0.24f, 0f, 0.24f }) Plant(br, "hedge", p - o + t * new Vector3(z * 0.6f, z == 0 ? 0.05f : 0, z), t.eulerAngles.y, bay * 1.10f, 1.12f); var g = new GameObject("Hedge"); g.transform.SetParent(home, false); g.transform.SetPositionAndRotation(p + Vector3.up * 0.55f, t); g.transform.localScale = new Vector3(bay, 1.1f, 0.55f); g.AddComponent<BoxCollider>(); g.isStatic = true; }
            }
        // ---- the strips that lie on the ground: the lanes and the grass that hangs over their sides, the river's bank, the foam along it
        void PaintStrips()
        {
            var laid = new Dictionary<(int, int), Brush>(); const float big = 40f;
            void Piece(string tex, Vector3[] a, Vector3[] b, float[] v, float ua, float ub)
            {
                var k = (Mathf.FloorToInt(a[0].x / big), Mathf.FloorToInt(a[0].z / big)); if (!laid.TryGetValue(k, out var br)) laid[k] = br = new Brush(); Vector3 o = new Vector3((k.Item1 + 0.5f) * big, mid.y, (k.Item2 + 0.5f) * big);
                for (int i = 0; i + 1 < v.Length; i++) br.Quad(tex, a[i] - o, a[i + 1] - o, b[i + 1] - o, b[i] - o, new Vector2(ua, v[i]), new Vector2(ua, v[i + 1]), new Vector2(ub, v[i + 1]), new Vector2(ub, v[i]), Vector3.up);
            }
            // a strip along a line: at each step, how far out its near and far sides are (or nothing there)
            void Strip(string tex, List<Vector3> at, Func<int, Vector3> side, Func<int, float> from, float wide, float v0, float v1, float every, Func<Vector3, float> height)
            {
                const int K = 4; Vector3[] had = null; float hadU = 0, run = 0; var v = new float[K]; for (int q = 0; q < K; q++) v[q] = Mathf.Lerp(v0, v1, q / (K - 1f));
                for (int i = 0; i < at.Count; i++)
                {
                    if (i > 0) run += Off(at[i], at[i - 1]); float f = from(i); if (float.IsNaN(f)) { had = null; continue; } Vector3 s = side(i); var row = new Vector3[K]; for (int q = 0; q < K; q++) { Vector3 p = at[i] + s * (f + wide * q / (K - 1f)); p.y = height(p); row[q] = p; }
                    if (had != null) Piece(tex, had, row, v, hadU, run / every); had = row; hadU = run / every;
                }
            }
            Func<int, Vector3> Across(List<Vector3> at, float e) => i => { Vector3 d = at[Mathf.Min(at.Count - 1, i + 1)] - at[Mathf.Max(0, i - 1)]; d.y = 0; d.Normalize(); return new Vector3(d.z, 0, -d.x) * e; };
            List<Vector3> Steps(List<Vector3> p, float step) { var o = new List<Vector3>(); for (int i = 0; i + 1 < p.Count; i++) { int n = Mathf.Max(1, Mathf.RoundToInt(Off(p[i], p[i + 1]) / step)); for (int k = 0; k < n; k++) o.Add(Vector3.Lerp(p[i], p[i + 1], k / (float)n)); } o.Add(p[p.Count - 1]); return o; }
            List<Vector3> Eased(List<Vector3> p) { for (int go = 0; go < 2 && p.Count > 2; go++) { var o = new List<Vector3> { p[0] }; for (int i = 0; i + 1 < p.Count; i++) { if (i > 0) o.Add(Vector3.Lerp(p[i], p[i + 1], 0.25f)); if (i + 2 < p.Count) o.Add(Vector3.Lerp(p[i], p[i + 1], 0.75f)); } o.Add(p[p.Count - 1]); p = o; } return p; }
            float Lie(Vector3 p) => GroundAt(terrain, p) + 0.02f;

            // the lanes, and the realm's road where it comes through
            var ways = new List<(List<Vector3> at, float half)>();
            void Way(float[] pts, float half, bool own) { var p = new List<Vector3>(); for (int i = 0; i + 1 < pts.Length; i += 2) p.Add(own ? Centre(pts[i], pts[i + 1]) : new Vector3(pts[i], mid.y, pts[i + 1])); if (p.Count < 2) return; var fine = Steps(Eased(p), 1f); var part = new List<Vector3>(); foreach (var q in fine) { if (Off(q, mid) < reach + 20) part.Add(q); else { if (part.Count > 1) ways.Add((part, half)); part = new List<Vector3>(); } } if (part.Count > 1) ways.Add((part, half)); }
            if (meta.roads != null) foreach (var r in meta.roads) Way(r.points, 2.0f, false); if (lay.lanes != null) foreach (var l in lay.lanes) Way(l.points, 1.5f, true);
            bool OnOther(Vector3 p, int but, float more) { for (int w = 0; w < ways.Count; w++) { if (w == but || Off(ways[w].at[0], p) > 400) continue; foreach (var q in ways[w].at) if (Off(q, p) < ways[w].half + more) return true; } return false; }
            for (int w = 0; w < ways.Count; w++)
            {
                var (at, half) = ways[w]; var side = Across(at, 1); int me = w; bool Bare(Vector3 p) => ToHouse(p) < 0.25f || ToWater(p) < 3.4f;
                Strip("lane", at, side, i => Bare(at[i]) ? float.NaN : -half - 0.1f, half * 2 + 0.2f, 0, 1, 5.5f, Lie);
                foreach (int e in new[] { -1, 1 })
                {
                    var out9 = Across(at, e); Strip("pathedge", at, out9, i => { Vector3 p = at[i] + out9(i) * half; return Bare(at[i]) || Bare(p) || OnOther(p, me, 0.1f) ? float.NaN : half - 0.42f; }, 1.0f, 0, 1, 8f, Lie);
                    for (int i = 0; i < at.Count; i += 2) { if (Rnd() > 0.34f) continue; Vector3 p = at[i] + out9(i) * (half + 0.45f + Rnd() * 0.7f); if (ToHouse(p) < 0.9f || ToWater(p) < 4f || ToPale(p) < 1.2f || OnOther(p, me, 0.35f)) continue; Put(Rnd() < 0.7f ? "grass-tuft-1" : Rnd() < 0.6f ? "grass-tuft-2" : "flower-patch", p, 0.30f + Rnd() * 0.22f, 0.04f); }
                }
            }
            // the water's edge
            if (meta.rivers != null) for (int r = 0; r < meta.rivers.Length; r++)
                {
                    var raw = new List<Vector3>(); var wide = new List<float>(); var pts = meta.rivers[r].points; for (int i = 0; i + 7 < pts.Length; i += 4) { Vector3 a = new Vector3(pts[i], pts[i + 1], pts[i + 2]), b = new Vector3(pts[i + 4], pts[i + 5], pts[i + 6]); int n = Mathf.Max(1, Mathf.RoundToInt(Off(a, b) / 1.2f)); for (int k = 0; k < n; k++) { Vector3 c = Vector3.Lerp(a, b, k / (float)n); if (Off(c, mid) > reach + 30) continue; raw.Add(c); wide.Add(Mathf.Lerp(pts[i + 3], pts[i + 7], k / (float)n)); } }
                    if (raw.Count < 6) continue; foreach (int e in new[] { -1, 1 })
                    {
                        var side = Across(raw, e); var edge = new float[raw.Count]; for (int i = 0; i < raw.Count; i++) { float s = i > 0 && Off(raw[i], raw[i - 1]) > 3f ? -1 : Shore(terrain, raw[i], side(i), wide[i]); Vector3 p = raw[i] + side(i) * Mathf.Max(s, 0); bool gone = s < 0 || ToHouse(p) < 0.3f; if (!gone) foreach (var o in water) if (o.of != r && Seg(p, o.a, o.b) < o.w + 0.6f) { gone = true; break; } edge[i] = gone ? float.NaN : s; }
                        var even = new float[raw.Count]; for (int i = 0; i < raw.Count; i++) { if (float.IsNaN(edge[i])) { even[i] = float.NaN; continue; } float sum = 0; int n = 0; for (int k = -2; k <= 2; k++) if (i + k >= 0 && i + k < raw.Count && !float.IsNaN(edge[i + k])) { sum += edge[i + k]; n++; } even[i] = sum / n; }
                        float Top(Vector3 p) { float best = 1e9f, y = 0; for (int i = 0; i < raw.Count; i++) { float d = Off(raw[i], p); if (d < best) { best = d; y = raw[i].y; } } return y; }
                        Strip("riverbank", raw, side, i => even[i] - 0.12f, 1.55f, 0, 1, 13f, p => Mathf.Max(GroundAt(terrain, p), Top(p)) + 0.02f);
                        Strip("foamedge", raw, side, i => even[i] - 0.72f, 0.9f, -0.5f, 1.5f, 12f, p => Top(p) + 0.02f);
                    }
                }
            foreach (var kv in laid) { var g = new GameObject("Laid Patch").transform; g.SetParent(home, false); g.position = new Vector3((kv.Key.Item1 + 0.5f) * big, mid.y, (kv.Key.Item2 + 0.5f) * big); kv.Value.Hang(g, 0, true, "Laid "); foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }
        foreach (var kv in patches) { var g = new GameObject("Wild Patch").transform; g.SetParent(home, false); g.position = new Vector3((kv.Key.Item1 + 0.5f) * cell, mid.y, (kv.Key.Item2 + 0.5f) * cell); kv.Value.Hang(g, 0, true, "Wild "); }   // ("Wild": not drawn from far off, and casts no shadow; see Smooth.cs)
    }
}
