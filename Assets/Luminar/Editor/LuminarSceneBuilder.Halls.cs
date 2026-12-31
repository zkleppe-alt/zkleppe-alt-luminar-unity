using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Hearthvale's main rooms, dressed as the artist painted each of them (batch 12: fifteen pictures from the front door): the hearth in the middle with its ivy, log bucket and irons, every family's own rug, fireside
// chair and table, and round the walls what they live by. The rooms' plan, the furniture people use and where folk stand are Interior's (Village.cs); nothing here is set where someone stands or a thing is used.
public static partial class LuminarSceneBuilder
{
    sealed class HallLook { public string rug = "rug-green", cushion = "cushion", over, cloth = "rug-plain-wool", posy = "posy-daisies", jug = "jug"; public float w = 2.6f, d = 1.6f; public bool rocker, second; }
    static readonly Dictionary<string, HallLook> halls = new Dictionary<string, HallLook>
    {
        { "Martha's Bakehouse", new HallLook { rug = "rug-plain-wool", rocker = true, over = "quilt-blue", cloth = "quilt-blue", jug = "milk-jug" } },
        { "The Beekeeper's Cottage", new HallLook { rug = "rug-round-straw", w = 2.5f, d = 2.5f, cushion = "cushionamber", over = "quilt-amber", cloth = "quilt-amber", posy = "posy-sunflowers", jug = "milk-jug" } },
        { "The Carpenter's House", new HallLook { rug = "rug-plain-wool", rocker = true, over = "quilt-blue", cloth = "rug-navy" } },
        { "The Cooper's House", new HallLook { rug = "rug-striped", cloth = "rug-brown" } },
        { "The Down House", new HallLook { rug = "rug-plain-wool", rocker = true, over = "wash-white", posy = "posy-daisies", jug = "milk-jug" } },
        { "The Farmer's Cottage", new HallLook { rug = "rug-green", rocker = true, over = "quilt-green", cloth = "quilt-green" } },
        { "Hannah's House", new HallLook { rug = "rug-plain-wool", over = "wash-check", jug = "milk-jug" } },
        { "The High House", new HallLook { rug = "rug-red", w = 3.4f, d = 2.0f, cushion = "cushionred", over = "rug-navy", cloth = "rug-navy", second = true } },
        { "The Lake House", new HallLook { rug = "rug-striped", w = 2.8f, d = 1.6f, over = "rug-striped", cloth = "rug-striped", jug = "cider-jug" } },
        { "Hilltop Lodge", new HallLook { rug = "rug-navy", w = 3.2f, d = 2.0f, over = "rug-navy", cloth = "rug-navy", posy = "posy-harebells", second = true } },
        { "The Sawyer's House", new HallLook { rug = "rug-round-blue", w = 2.5f, d = 2.5f, rocker = true, over = "quilt-blue", cloth = "rug-brown" } },
        { "Amos the Shepherd's Cottage", new HallLook { rug = "rug-fleece", w = 3.2f, d = 2.1f, cushion = "fleece", cloth = "rug-brown", jug = "milk-jug", second = true } },
        { "The Trapper's House", new HallLook { rug = "rug-hide", w = 3.2f, d = 2.2f, cushion = "fur", cloth = "rug-brown" } },
        { "The Watchman's House", new HallLook { rug = "rug-navy", w = 3.2f, d = 1.8f, over = "rug-navy", cloth = "rug-navy" } },
        { "The Weaver's House", new HallLook { rug = "rug-striped", w = 2.4f, d = 1.3f, rocker = true, over = "weaver-folded-cloth", cloth = "rug-plain-wool", posy = "posy-harebells", jug = "milk-jug" } },
        { "Widow Ruth's Cottage", new HallLook { rug = "rug-round-blue", w = 2.2f, d = 2.2f, rocker = true, over = "quilt-red", posy = "posy-harebells" } },
        { "The Miller's House", new HallLook { rug = "rug-brown", rocker = true, cloth = "rug-brown" } },
    };
    static HallLook hallNow;   // the house being painted, if it's one of these

    // a fireside chair of plain oak: arms, a cushioned seat and back, a throw over it; on rockers if it's that kind. As high in the seat as the one it stands in for
    static void PaintFireside(Brush br, Vector3 p, Quaternion q, HallLook k)
    {
        Vector3 At(float x, float y, float z) => p + q * new Vector3(x, y, z); float up = k.rocker ? 0.055f : 0f; Quaternion lean = q * Quaternion.Euler(-9, 0, 0);
        foreach (int s in new[] { -1, 1 })
        {
            br.Wood("oak", At(s * 0.35f, up + 0.31f, 0.30f), new Vector3(0.08f, 0.62f, 0.08f), q); br.Beam("oak", At(s * 0.35f, up, -0.27f), At(s * 0.35f, 1.06f, -0.44f), 0.08f, 0.08f, q * Vector3.right); br.Wood("oak", At(s * 0.36f, 0.64f + up * 0.5f, -0.02f), new Vector3(0.12f, 0.05f, 0.78f), q); br.Wood("oak", At(s * 0.35f, up + 0.18f, 0), new Vector3(0.05f, 0.07f, 0.56f), q); br.Wood("oak", At(0, up + 0.27f, s * 0.29f), new Vector3(0.68f, 0.12f, 0.06f), q);
            if (k.rocker) for (int i = 0; i < 6; i++) { float a = (i / 6f - 0.5f) * 1.1f, b = ((i + 1) / 6f - 0.5f) * 1.1f; br.Beam("oak", At(s * 0.35f, 0.022f + a * a * 0.42f, a * 0.98f), At(s * 0.35f, 0.022f + b * b * 0.42f, b * 0.98f), 0.06f, 0.05f, q * Vector3.right); }
        }
        br.Wood("oak", At(0, 1.02f, -0.43f), new Vector3(0.66f, 0.12f, 0.05f), lean); for (int i = -2; i <= 2; i++) br.Beam("oak", At(i * 0.13f, 0.44f, -0.31f), At(i * 0.13f, 0.98f, -0.42f), 0.05f, 0.025f, q * Vector3.right); br.Tiled("oak", At(0, 0.345f, 0), new Vector3(0.64f, 0.05f, 0.60f), q, 2.6f, 0.45f, true);
        bool soft = k.cushion == "fur" || k.cushion == "fleece"; Puff(br, k.cushion, At(0, 0.42f, 0.02f), new Vector3(0.62f, soft ? 0.18f : 0.15f, 0.62f), q, 4f, 0.5f); Puff(br, k.cushion, At(0, 0.73f, -0.31f), new Vector3(0.56f, soft ? 0.18f : 0.13f, 0.56f), lean * Quaternion.Euler(-90, 0, 0), 4f, 0.5f);
        if (soft) { Puff(br, k.cushion, At(0, 1.06f, -0.42f), new Vector3(0.64f, 0.16f, 0.22f), q, 2.6f, 0.5f); Puff(br, k.cushion, At(0, 0.36f, 0.33f), new Vector3(0.58f, 0.24f, 0.08f), q, 2.6f, 0.5f); }
        else if (k.over != null)
        {   // the throw: over the top of the back, down before and behind
            Thing t = Its(k.over); float w = 0.42f; Vector3 r = q * Vector3.left * (w / 2); Vector3 a = At(0.08f, 0.62f, -0.235f), b = At(0.08f, 1.085f, -0.37f), c = At(0.08f, 1.09f, -0.475f), d = At(0.08f, 0.55f, -0.41f); Vector3 f = q * Vector3.forward;
            br.Quad(t.sheet, a - r, b - r, b + r, a + r, t.At(0.1f, 0.05f), t.At(0.1f, 0.48f), t.At(0.9f, 0.48f), t.At(0.9f, 0.05f), f); br.Quad(t.sheet, b - r, c - r, c + r, b + r, t.At(0.1f, 0.48f), t.At(0.1f, 0.56f), t.At(0.9f, 0.56f), t.At(0.9f, 0.48f), Vector3.up); br.Quad(t.sheet, d + r, c + r, c - r, d - r, t.At(0.1f, 0.95f), t.At(0.1f, 0.56f), t.At(0.9f, 0.56f), t.At(0.9f, 0.95f), -f);
        }
    }
    // flowers in a jug
    static void Posy(Brush br, Vector3 foot, string posy, string jug, float h = 0.26f) { Turn(br, jug, foot, Quaternion.Euler(0, 35, 0), h); float w = h * 1.45f; foreach (float a in new[] { 0f, 62f, 118f }) Cut(br, posy, foot + Vector3.up * (h * 0.80f), Quaternion.Euler(0, a, 0), w, w / Its(posy).aspect, 0f); }
    // a cloth along a table's middle, hanging down at both ends
    static void Drape(Brush br, string cloth, Vector3 top, Quaternion q, float len, float w, float drop)
    {
        Thing t = Its(cloth); Vector3 r = q * Vector3.left * (w / 2), f = q * Vector3.forward; Vector3 a = top + f * (len / 2 + 0.012f), b = top - f * (len / 2 + 0.012f), dn = Vector3.down * drop; float whole = len + 2 * drop, v = drop / whole; bool long9 = t.aspect > 1.2f; Vector2 U(float x, float y) => long9 ? t.At(y, x) : t.At(x, y); Vector3 lift = Vector3.up * 0.006f;
        br.Quad(t.sheet, b - r + lift, a - r + lift, a + r + lift, b + r + lift, U(0, v), U(0, 1 - v), U(1, 1 - v), U(1, v), Vector3.up); br.Quad(t.sheet, a - r + dn, a - r + lift, a + r + lift, a + r + dn, U(0, 1), U(0, 1 - v), U(1, 1 - v), U(1, 1), f); br.Quad(t.sheet, b + r + dn, b + r + lift, b - r + lift, b - r + dn, U(1, 0), U(1, v), U(0, v), U(0, 0), -f);
    }
    static void LogBucket(Brush br, Vector3 foot, float h = 0.62f) { float w = h * Its("log-bucket").aspect; br.Turned("barrel", foot, squarely, new[] { 0f, h * 0.62f }, new[] { w * 0.40f, w * 0.475f }, 14, 3f, 0f, true); br.Disc("cryptdark", foot + Vector3.up * (h * 0.60f), Vector3.up, Vector3.forward, w * 0.45f, 14, new Vector2(0.5f, 0.5f), new Vector2(0.2f, 0.2f)); foreach (float a in new[] { 0f, 60f, 120f }) Cut(br, "log-bucket", foot, Quaternion.Euler(0, a, 0), w * 0.94f, h, 0f, 0.58f, 1f); }
    static void Cask9(Brush br, Vector3 foot, float k = 1f) { br.Turned("barrel", foot, squarely, new[] { 0f, 0.15f * k, 0.45f * k, 0.75f * k, 0.9f * k }, new[] { 0.29f * k, 0.34f * k, 0.38f * k, 0.34f * k, 0.29f * k }, 14, 4f, 0f, true); br.Disc("floor2", foot + Vector3.up * (0.87f * k), Vector3.up, Vector3.forward, 0.29f * k, 14, new Vector2(0.4f, 0.4f), new Vector2(0.15f, 0.15f)); }
    // boards on brackets along a wall, with things to stand on them
    static float Ledge(Brush br, Vector3 at, Quaternion q, float w) { br.Wood("beam", at, new Vector3(w, 0.06f, 0.28f), q); foreach (int e in new[] { -1, 1 }) br.Beam("beam", at + q * new Vector3(e * w * 0.38f, -0.26f, -0.12f), at + q * new Vector3(e * w * 0.38f, -0.02f, 0.10f), 0.06f, 0.05f, q * Vector3.right); return at.y + 0.03f; }

    static void DressHall(Brush br, Transform root, List<(string nm, Vector3 at, Vector3 s, Quaternion q)> set, bool log, float W, float D)
    {
        var k = hallNow; if (k == null) return; float A(string n) => Its(n).aspect; Quaternion no = squarely, toRoom = squarely, fromL = Quaternion.Euler(0, 90, 0), fromR = Quaternion.Euler(0, 270, 0);
        Vector3 hs = Vector3.zero, tb = Vector3.zero, ts = Vector3.zero, seat = Vector3.zero, rug = Vector3.zero; bool two = false, table = false, chair = false; float wi = W - 0.8f, di = D - 0.8f, upper = 99f;
        foreach (var b in set) { if (b.nm == "Hearth Surround" && b.at.y < 3) hs = b.at; else if (b.nm == "Upper Floor") { two = true; upper = b.at.y + 0.125f; } else if (b.nm == "Floorboards") { wi = b.s.x; di = b.s.z; } else if (b.nm == "Table Top" && !table && b.at.y < 2) { table = true; tb = b.at; ts = b.s; } else if (b.nm == "Hearth Rug") rug = b.at; else if (b.nm == "Chair Seat" && Mathf.Abs(Mathf.DeltaAngle(b.q.eulerAngles.y, 225f)) < 1f) { chair = true; seat = b.at; } }
        float xL = -wi / 2, xR = wi / 2, zF = di / 2, back = two ? -di / 2 : -0.1f * di + 0.1f; bool small = !two && D - (W - wi) < 8.0f; if (small) back = -di / 2; if (small) foreach (var b in set) if (b.nm.StartsWith("Inner Wall", StringComparison.Ordinal) && b.s.z > b.s.x) xL = Mathf.Max(xL, b.at.x + 0.1f);
        // where folk stand and things are used: nothing solid goes there
        var keep = new List<(Vector3 at, float r)>(); foreach (var f9 in Object.FindObjectsByType<LuminarFolk>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { Vector3 p = root.InverseTransformPoint(f9.transform.position); if (Mathf.Abs(p.x) < W && Mathf.Abs(p.z) < D && p.y < 2.5f) keep.Add((p, 0.55f)); } foreach (var u in Object.FindObjectsByType<LuminarUsePoint>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { Vector3 p = root.InverseTransformPoint(u.transform.position); if (Mathf.Abs(p.x) < W / 2 && Mathf.Abs(p.z) < D / 2 && p.y < 2.5f) keep.Add((p, 0.45f)); }
        var solid = new List<(Vector3 at, float r)>(); foreach (var b in set) if (b.at.y < 1.6f && b.s.y > 0.2f && (b.nm == "Table Top" || b.nm == "Chest" || b.nm == "Cupboard" || b.nm == "Shelf" || b.nm == "Barrel" || b.nm == "Chair Seat")) solid.Add((b.at, 0.3f));
        // a solid thing: put where it's meant to go, or a little along the wall, if there's room; false if there isn't
        bool Set(string what, ref Vector3 at, Vector3 size, Quaternion q, Vector3 along)
        {
            foreach (float o in new[] { 0f, 0.35f, -0.35f, 0.7f, -0.7f, 1.1f, -1.1f })
            {
                Vector3 p = at + along * o; bool ok = true; foreach (var (w, r) in keep) { Vector3 d = Quaternion.Inverse(q) * (w - p); if (Mathf.Abs(d.x) < size.x / 2 + r && Mathf.Abs(d.z) < size.z / 2 + r) ok = false; }
                if (ok) foreach (var (w, r) in solid) { Vector3 d = Quaternion.Inverse(q) * (w - p); if (Mathf.Abs(d.x) < size.x / 2 + r && Mathf.Abs(d.z) < size.z / 2 + r) ok = false; }
                if (!ok) continue; at = p; solid.Add((p, Mathf.Min(size.x, size.z) / 2)); Stop(root, what, p + Vector3.up * (size.y / 2), size, q); return true;
            }
            Debug.Log($"[Luminar] {root.name}: no room for the {what}."); return false;
        }
        Vector3 aL = new Vector3(xL + 1.05f, 0, back + 0.38f), aR = new Vector3(xR - 0.38f, 0, back + 2.5f), xs = Vector3.right, zs = Vector3.forward;   // the corners left and right of the hearth, along the back wall and along the right

        // ---- the hearth
        Vector3 h = new Vector3(hs.x, 0, hs.z + 0.30f); float mantel = log ? 1.66f : 1.75f, mx = log ? 1.02f : 1.10f; { float ih = 0.92f; Cut(br, "ivy-left", h + new Vector3(mx, mantel + 0.20f - ih, 0.03f), toRoom, ih * A("ivy-left"), ih, 0.03f); if (log) Cut(br, "ivy-right", h + new Vector3(-mx, mantel + 0.20f - ih, 0.03f), toRoom, ih * A("ivy-right"), ih, 0.03f); }
        if (!log) { float ph = 0.24f; foreach (float a in new[] { 0f, 62f, 118f }) Cut(br, k.posy, h + new Vector3(0.85f, 1.73f + 0.26f, -0.22f), Quaternion.Euler(0, a, 0), ph * A(k.posy), ph, 0f); Cut(br, "wall-cross", h + new Vector3(0, 2.02f, -0.27f), toRoom, 0.78f * A("wall-cross"), 0.78f, 0.07f); }
        Cut(br, "fire-irons", h + new Vector3(-1.24f, 0, 0.16f), toRoom, 0.80f * A("fire-irons"), 0.80f, 0.05f); { Vector3 p = h + new Vector3(-1.72f, 0, 0.0f); if (Set("Log Bucket", ref p, new Vector3(0.44f, 0.55f, 0.44f), no, zs)) LogBucket(br, p); }
        // ---- the rug and the chairs by the fire
        if (k.rug != null) Laid(br, k.rug, new Vector3(rug.x, 0.048f, rug.z), Quaternion.Euler(0, 180, 0), k.w, k.d);
        if (k.second && chair) { Vector3 p = new Vector3(2 * h.x - seat.x + 0.1f, 0, seat.z + 0.75f); if (Set("Fireside Chair", ref p, new Vector3(0.8f, 0.9f, 0.8f), Quaternion.Euler(0, 125, 0), zs)) PaintFireside(br, p, Quaternion.Euler(0, 125, 0), k); }
        if (chair) { Vector3 p = new Vector3(seat.x + 0.95f, 0, seat.z + 0.1f); if (Set("Side Stool", ref p, new Vector3(0.42f, 0.5f, 0.42f), no, zs)) { Carved(br, "milking-stool", p, Quaternion.Euler(0, 30, 0), 0, new Vector3(0.50f, 0.50f, 0.46f)); Turn(br, "clay-cup", p + new Vector3(0.05f, 0.50f, 0.03f), no, 0.12f, 0.92f, 0.10f); } }
        // ---- the table
        if (table) { bool turn = ts.x > ts.z; float len = turn ? ts.x : ts.z, wide = turn ? ts.z : ts.x, y = tb.y + ts.y / 2; if (k.cloth != null) Drape(br, k.cloth, new Vector3(tb.x, y + 0.004f, tb.z), turn ? Quaternion.Euler(0, 90, 0) : no, len, Mathf.Min(wide * 0.62f, 1.0f), 0.26f); Posy(br, new Vector3(tb.x, y + 0.01f, tb.z - 0.05f) + (turn ? Vector3.forward : Vector3.right) * (wide * 0.27f), k.posy, k.jug); }
        // ---- a timber frame to every inside door
        foreach (var b in set) if (b.nm == "Door Lintel") { bool x = b.s.x > b.s.z; float floor = two && b.at.y > upper ? upper : 0f, top = b.at.y - b.s.y / 2, half = (x ? b.s.x : b.s.z) / 2 - 0.10f; foreach (int e in new[] { -1, 1 }) br.Wood("beam", new Vector3(b.at.x + (x ? e * half : 0), (floor + top) / 2, b.at.z + (x ? 0 : e * half)), x ? new Vector3(0.19f, top - floor, b.s.z) : new Vector3(b.s.x, top - floor, 0.19f), no); }

        void Boxed(string n, Vector3 foot, Quaternion q, float w, float deep) => Cut(br, n, foot, q, w, w / A(n), deep);   // one of his pieces, so wide
        void Tall(string n, Vector3 foot, Quaternion q, float high, float deep) => Cut(br, n, foot, q, high * A(n), high, deep);
        void Jars(Vector3 mid, Quaternion q, float w) { float y = Ledge(br, mid, q, w); Boxed("shelf-jars", new Vector3(mid.x, y, mid.z), q, w * 0.86f, 0.13f); }
        void Sacks(Vector3 p, int n) { for (int i = 0; i < n; i++) PaintSack(br, p + new Vector3((i % 2) * 0.46f, 0, (i / 2) * 0.42f), 0.22f, 0.62f + (i % 2) * 0.1f); }
        void Shavings9(Vector3 p, float w) { for (int i = 0; i < 5; i++) { float a = i * 2.4f; Carved(br, "sawdust-pile", p + new Vector3(Mathf.Cos(a) * w * 0.3f, -0.02f, Mathf.Sin(a) * w * 0.3f), Quaternion.Euler(0, i * 70, 0), 0, new Vector3(w * 0.42f, 0.07f, w * 0.38f)); } }
        void Stool9(Vector3 p) { if (Set("Stool", ref p, new Vector3(0.4f, 0.5f, 0.4f), no, zs)) Carved(br, "bar-stool", p, Quaternion.Euler(0, 20, 0), 0, new Vector3(0.46f, 0.50f, 0.46f)); }
        void Basket9(string n, Vector3 p, float high, float rim = 1f) { if (rim < 1f) { Turn(br, n, p, no, high * rim, rim, 0.05f); Crossed(br, n, p, no, high * A(n), high, rim - 0.02f); } else Turn(br, n, p, no, high); }
        void Low(Vector3 p, string cloth) { if (!Set("Low Table", ref p, new Vector3(1.0f, 0.45f, 0.62f), no, zs)) return; PaintTable(br, p, no, 1.0f, 0.62f, 0.45f); if (cloth != null) Drape(br, cloth, p + Vector3.up * 0.455f, fromL, 1.0f, 0.36f, 0.16f); Posy(br, p + new Vector3(0.1f, 0.46f, 0), k.posy, k.jug, 0.18f); }
        void Settle9(Vector3 p, Quaternion q, Vector3 along, string cloth) { float w = 1.9f; if (!Set("Settle", ref p, new Vector3(w, 0.5f, 0.6f), q, along)) return; Boxed("settle", p + q * new Vector3(0, 0, -0.24f), q, w, 0.08f); br.Tiled("oak", p + q * new Vector3(0, 0.40f, 0.03f), new Vector3(w * 0.96f, 0.07f, 0.54f), q, 2.6f, 0.45f, true); br.Tiled("oak", p + q * new Vector3(0, 0.19f, 0.26f), new Vector3(w * 0.94f, 0.36f, 0.05f), q, 2.6f, 0.45f); Puff(br, cloth, p + q * new Vector3(0, 0.485f, 0.04f), new Vector3(w * 0.90f, 0.13f, 0.50f), q, 5f, 0.5f); foreach (int e in new[] { -1, 1 }) Puff(br, e < 0 ? "cushionred" : "linen", p + q * new Vector3(e * w * 0.32f, 0.70f, -0.10f), new Vector3(0.42f, 0.13f, 0.40f), q * Quaternion.Euler(-72, 0, e * 6), 3f, 0.7f); }
        float mid = (back + zF) / 2;

        void Books(Vector3 p, Quaternion q, Vector3 along) { if (!Set("Bookcase", ref p, new Vector3(1.1f, 1.9f, 0.4f), q, along)) return; br.Tiled("beam", p + Vector3.up * 0.95f - q * Vector3.forward * 0.02f, new Vector3(1.05f, 1.86f, 0.30f), q, 2.6f, 0.45f, true); br.Card("shelf", p + Vector3.up * 0.95f + q * Vector3.forward * 0.15f, q * Vector3.forward, 1.1f, 1.9f); foreach (int e in new[] { -1, 1 }) br.Wood("beam", p + Vector3.up * 0.95f + q * new Vector3(e * 0.55f, 0, 0), new Vector3(0.07f, 1.92f, 0.36f), q); br.Wood("beam", p + Vector3.up * 1.92f, new Vector3(1.2f, 0.07f, 0.40f), q); Posy(br, p + Vector3.up * 1.955f, k.posy, k.jug, 0.24f); }
        if (two)
        {   // the great halls: four oak posts under the beams, braced as in his picture of the lodge
            float roof = upper - 0.30f; foreach (float x in new[] { -2.9f, 2.5f }) foreach (float z in new[] { back + 5.4f, back + 10.2f })
                { Vector3 p = new Vector3(x, 0, z); if (!Set("Hall Post", ref p, new Vector3(0.34f, roof, 0.34f), no, zs)) continue; br.Wood("oak", p + Vector3.up * (roof / 2), new Vector3(0.28f, roof, 0.28f), no); br.Wood("beam", p + Vector3.up * 0.14f, new Vector3(0.40f, 0.28f, 0.40f), no); br.Wood("beam", p + Vector3.up * (roof - 0.12f), new Vector3(0.40f, 0.22f, 0.40f), no); br.Wood("beam", p + Vector3.up * 1.95f, new Vector3(0.33f, 0.07f, 0.33f), no); foreach (int e in new[] { -1, 1 }) Timber(br, p + Vector3.up * (roof - 1.15f), p + new Vector3(e * 0.95f, roof - 0.05f, 0), 0.17f, Vector3.forward); }
            foreach (float z in new[] { back + 5.4f, back + 10.2f }) br.Wood("beam", new Vector3(-0.2f, roof + 0.02f, z), new Vector3(xR - xL - 1.4f, 0.24f, 0.26f), no);
            Low(new Vector3(h.x, 0, rug.z + 1.15f), k.cloth); 
            Books(new Vector3(xR - 0.22f, 0, back + 2.6f), fromR, zs); Settle9(new Vector3(xR - 0.38f, 0, back + 4.6f), fromR, zs, "cushion"); Boxed("framed-verse", new Vector3(xR - 0.06f, 1.55f, back + 4.6f), fromR, 1.05f, 0.06f);
        }
        // ---- each family's own
        switch (root.name)
        {
            case "Martha's Bakehouse":
                { Vector3 p = aR + new Vector3(0, 0, 1.2f); if (Set("Bread Rack", ref p, new Vector3(1.0f, 1.7f, 0.4f), fromR, zs)) Tall("bakehouse-loaf-rack", p, fromR, 1.75f, 0.36f); }
                { Vector3 p = aL; if (Set("Flour Bin", ref p, new Vector3(0.9f, 0.8f, 0.5f), no, xs)) { Boxed("flour-bin", p, no, 0.95f, 0.5f); Sacks(p + new Vector3(-0.75f, 0, 0.0f), 1); } } Jars(new Vector3(xL + 1.2f, 1.75f, back + 0.16f), no, 1.2f); if (table) Boxed("loaf", new Vector3(tb.x - 0.35f, tb.y + ts.y / 2, tb.z + 0.45f), Quaternion.Euler(0, 20, 0), 0.40f, 0.18f);
                break;
            case "The Beekeeper's Cottage":
                Jars(new Vector3(xL + 1.1f, 1.45f, back + 0.16f), no, 1.3f); Jars(new Vector3(xL + 1.1f, 1.95f, back + 0.16f), no, 1.3f); { Vector3 p = aL + new Vector3(-0.1f, 0, 0.05f); if (Set("Skep Stand", ref p, new Vector3(1.1f, 0.5f, 0.5f), no, xs)) { PaintTable(br, p, no, 1.1f, 0.5f, 0.45f); Turn(br, "skep", p + new Vector3(-0.25f, 0.45f, 0), no, 0.52f); Posy(br, p + new Vector3(0.32f, 0.45f, 0), k.posy, k.jug, 0.24f); } }
                foreach (float x in new[] { -2.6f, 2.6f }) HangHerbs(br, new Vector3(x, 4.2f, back + 0.9f), x < 0 ? 1 : 0, 20); break;
            case "The Carpenter's House":
                Tall("carpenter-planks", new Vector3(xL + 0.8f, 0, back + 0.30f), Quaternion.Euler(-5, 0, 0), 2.35f, 0.14f); Tall("carpenter-planks", new Vector3(xL + 1.6f, 0, back + 0.28f), Quaternion.Euler(-5, 0, 0), 1.9f, 0.14f); Stop(root, "Leaning Planks", new Vector3(xL + 1.15f, 0.9f, back + 0.22f), new Vector3(1.7f, 1.8f, 0.36f), no); Boxed("lodge-tool-board", new Vector3(xR - 0.06f, 1.35f, mid + 1.3f), fromR, 1.5f, 0.08f); Shavings9(new Vector3(xR - 2.0f, 0.02f, zF - 1.7f), 1.5f); Stool9(new Vector3(xR - 2.7f, 0, zF - 1.5f)); break;
            case "The Cooper's House":
                for (int i = 0; i < 2; i++) { Vector3 p = new Vector3(xL + 0.6f + i * 0.85f, 0, back + 0.5f); if (Set("Cask", ref p, new Vector3(0.7f, 0.9f, 0.7f), no, zs)) Cask9(br, p); } Cask9(br, new Vector3(xL + 1.02f, 0.89f, back + 0.5f), 0.8f); foreach (float z in new[] { mid + 1.2f, mid + 2.0f }) { Vector3 p = new Vector3(xR - 0.42f, 0, z); if (Set("Hoop Stack", ref p, new Vector3(0.66f, 0.4f, 0.66f), no, zs)) Turn(br, "cooper-barrel-hoops", p, no, 0.62f); } Tall("barrel-stave", new Vector3(xR - 0.35f, 0, mid + 1.6f), fromR * Quaternion.Euler(-7, 0, 0), 1.2f, 0.05f); Tall("barrel-stave", new Vector3(xR - 0.35f, 0, mid + 1.9f), fromR * Quaternion.Euler(-7, 0, 4), 1.1f, 0.05f);
                Shavings9(new Vector3(xR - 1.7f, 0.02f, zF - 1.8f), 1.6f); { Vector3 p = new Vector3(xR - 0.6f, 0, mid + 2.6f); if (Set("Bucket of Shavings", ref p, new Vector3(0.5f, 0.5f, 0.5f), no, zs)) { br.Turned("barrel", p, no, new[] { 0f, 0.42f }, new[] { 0.22f, 0.27f }, 14, 3f, 0f, true); Carved(br, "sawdust-pile", p + Vector3.up * 0.38f, no, 0, new Vector3(0.5f, 0.18f, 0.5f)); } } break;
            case "The Down House":
                { Vector3 p = aL; if (Set("Cheese Bench", ref p, new Vector3(1.6f, 0.8f, 0.6f), no, xs)) Bench9(br, "dairy-table", p, no, 1.6f, 0.78f, 0.6f, 0.585f); } Boxed("plate-rail", new Vector3(xL + 1.2f, 1.75f, back + 0.10f), no, 1.45f, 0.14f); { Vector3 p = new Vector3(xR - 0.5f, 0, mid + 1.6f); if (Set("Churn", ref p, new Vector3(0.5f, 1f, 0.5f), no, zs)) Turn(br, "butter-churn", p, no, 1.35f); } Turn(br, "butter-crock", new Vector3(xR - 1.0f, 0, mid + 1.9f), no, 0.42f, 1f, 0f, 1f, 16, 0.10f); Boxed("toy-horse", new Vector3(xR - 2.6f, 0, zF - 1.9f), Quaternion.Euler(0, 150, 0), 0.75f, 0.14f); break;
            case "The Farmer's Cottage":
                { Vector3 p = aL + new Vector3(-0.3f, 0, 0.1f); if (Set("Sacks of Grain", ref p, new Vector3(1.3f, 0.7f, 0.5f), no, xs)) Boxed("farmer-grain-sacks", p, no, 1.35f, 0.42f); } Basket9("farmer-vegetable-basket", new Vector3(xL + 0.6f, 0, back + 1.15f), 0.62f, 0.48f); for (int i = 0; i < 4; i++) { string n = i % 2 == 0 ? "onions-hanging" : "herbs-hanging"; Tall(n, new Vector3(xL + 0.55f + i * 0.42f, 1.62f, back + 0.14f), no, 0.68f, 0.05f); } br.Wood("beam", new Vector3(xL + 1.2f, 2.33f, back + 0.10f), new Vector3(1.9f, 0.09f, 0.10f), no);
                Crossed(br, "miller-wheat-sheaf", h + new Vector3(1.75f, 0, -0.1f), no, 0.85f * A("miller-wheat-sheaf"), 0.85f); Boxed("toy-horse", h + new Vector3(2.3f, 0, 1.5f), Quaternion.Euler(0, 200, 0), 0.75f, 0.14f); Sacks(new Vector3(xR - 0.55f, 0, mid + 1.7f), 1); break;
            case "Hannah's House":
                { Vector3 p = new Vector3(xL + 1.3f, 0, back + 1.4f); if (Set("Goat", ref p, new Vector3(0.6f, 0.9f, 0.9f), Quaternion.Euler(0, 150, 0), xs)) Carved(br, "goat", p, Quaternion.Euler(0, 150, 0), 0.92f); } { Vector3 p = new Vector3(xR - 0.5f, 0, mid + 1.6f); if (Set("Churn", ref p, new Vector3(0.5f, 1f, 0.5f), no, zs)) Turn(br, "butter-churn", p, no, 1.35f); } Turn(br, "shepherd-milk-pail", new Vector3(xR - 1.05f, 0, mid + 1.9f), no, 0.40f, 0.91f, 0.08f); Stool9(new Vector3(xR - 2.6f, 0, zF - 1.6f));
                { float y = Ledge(br, new Vector3(xL + 1.2f, 1.75f, back + 0.16f), no, 1.5f); Boxed("cheese-basket", new Vector3(xL + 0.8f, y, back + 0.18f), no, 0.46f, 0.16f); Turn(br, "milk-jug", new Vector3(xL + 1.3f, y, back + 0.18f), no, 0.28f); Turn(br, "butter-crock", new Vector3(xL + 1.65f, y, back + 0.18f), no, 0.26f, 1f, 0f, 1f, 16, 0.08f); } Tall("wash-check", new Vector3(xL + 2.15f, 1.05f, back + 0.06f), no, 0.62f, 0f); break;
            case "The High House":
                foreach (float x in new[] { -3.4f, -5.2f }) Tall("peg-rail-cloak", new Vector3(x, 0.55f, back + 0.08f), no, 1.38f, 0.07f); { Vector3 p = new Vector3(3.6f, 0, back + 0.45f); if (Set("Toy Box", ref p, new Vector3(1.0f, 0.5f, 0.6f), no, xs)) { Boxed("toy-chest-ball", p + Vector3.forward * 0.1f, no, 1.05f, 0.5f); } } Boxed("toy-horse", new Vector3(4.6f, 0, back + 1.6f), Quaternion.Euler(0, 200, 0), 0.95f, 0.16f); Boxed("toys", new Vector3(3.2f, 0, back + 1.7f), Quaternion.Euler(0, 170, 0), 0.9f, 0.12f); Boxed("twins-slate", new Vector3(3.5f, 1.35f, back + 0.06f), no, 0.8f, 0.05f);
                if (table) Laid(br, "rug-round-blue", new Vector3(tb.x, 0.045f, tb.z), no, 4.0f, 4.0f); Laid(br, "rug-striped", new Vector3(-0.7f, 0.046f, zF - 1.2f), no, 2.2f, 1.2f); break;
            case "The Lake House":
                Tall("lake-oars", new Vector3(-3.6f, 1.55f, back + 0.09f), no, 1.55f, 0.07f); { float y = Ledge(br, new Vector3(-3.6f, 1.38f, back + 0.16f), no, 1.3f); Tall("lake-model-boat", new Vector3(-3.6f, y, back + 0.17f), no, 0.50f, 0.10f); } Boxed("lake-fishing-net", new Vector3(3.4f, 1.0f, back + 0.09f), no, 1.9f, 0.06f); { Vector3 p = new Vector3(-3.7f, 0, back + 0.45f); if (Set("Sea Chest", ref p, new Vector3(1.1f, 0.6f, 0.6f), no, xs)) { PaintChest(br, p, no, 1.1f, 0.6f, 0.62f); } } Turn(br, "lake-rope-coil", new Vector3(3.0f, 0, back + 0.5f), no, 0.40f); { Vector3 p = new Vector3(3.9f, 0, back + 0.5f); if (Set("Cask", ref p, new Vector3(0.7f, 0.9f, 0.7f), no, xs)) { Cask9(br, p); Posy(br, p + Vector3.up * 0.89f, k.posy, k.jug); } }
                Laid(br, "rug-striped", new Vector3(-0.7f, 0.046f, zF - 1.3f), no, 2.8f, 1.5f); Tall("lake-model-boat", h + new Vector3(0, mantel - 0.02f, -0.16f), toRoom, 0.46f, 0.09f); break;
            case "Hilltop Lodge":
                Books(new Vector3(-4.0f, 0, back + 0.24f), no, xs); Boxed("lodge-tool-board", new Vector3(3.8f, 1.25f, back + 0.08f), no, 1.95f, 0.08f); { Vector3 p = new Vector3(3.8f, 0, back + 0.5f); if (Set("Reading Desk", ref p, new Vector3(1.6f, 0.8f, 0.6f), no, xs)) Bench9(br, "watch-desk-book", p, no, 1.7f, 0.78f, 0.6f, 0.635f, 0.22f, 0.06f, 0f); } Laid(br, "rug-navy", new Vector3(-0.7f, 0.046f, zF - 1.3f), no, 2.6f, 1.4f); Basket9("ruth-yarn-basket", new Vector3(-5.1f, 0, back + 0.6f), 0.5f, 0.52f); break;
            case "The Sawyer's House":
                for (int j = 0; j < 3; j++) { float y = Ledge(br, new Vector3(xL + 1.2f, 1.15f + j * 0.48f, back + 0.16f), no, 1.7f); for (int i = 0; i < 4; i++) Boxed("birch-dove", new Vector3(xL + 0.58f + i * 0.42f + (j % 2) * 0.08f, y - 0.02f, back + 0.18f), Quaternion.Euler(0, (i + j) % 2 * 180, 0), 0.30f, 0.09f); }
                { Vector3 p = new Vector3(xR - 0.6f, 0, mid + 1.7f); if (Set("Stump", ref p, new Vector3(0.6f, 0.5f, 0.6f), no, zs)) { RoundLog(br, p, p + Vector3.up * 0.48f, 0.27f); Boxed("birch-dove", p + Vector3.up * 0.46f, Quaternion.Euler(0, 260, 0), 0.30f, 0.09f); } } Shavings9(new Vector3(xR - 1.7f, 0.02f, zF - 1.7f), 1.8f); Stool9(new Vector3(xR - 2.8f, 0, zF - 1.5f)); break;
            case "Amos the Shepherd's Cottage":
                Low(new Vector3(h.x, 0, rug.z + 0.35f), null); { Vector3 p = aL + new Vector3(-0.1f, 0, 0.1f); if (Set("Fleeces", ref p, new Vector3(1.2f, 0.7f, 0.6f), no, xs)) Boxed("shepherd-fleeces", p, no, 1.25f, 0.5f); } Tall("shepherd-crooks", new Vector3(xR - 0.16f, 0, mid + 1.3f), fromR, 1.75f, 0.10f); Turn(br, "shepherd-milk-pail", new Vector3(xR - 0.6f, 0, mid + 2.2f), no, 0.42f, 0.91f, 0.08f); Boxed("plate-rail", new Vector3(xL + 1.2f, 1.75f, back + 0.10f), no, 1.3f, 0.14f); break;
            case "The Trapper's House":
                Boxed("trapper-pelts", new Vector3(xL + 1.2f, 1.35f, back + 0.08f), no, 1.9f, 0.07f); Tall("trapper-snowshoes", new Vector3(xR - 0.10f, 1.15f, mid + 1.4f), fromR, 1.15f, 0.05f); { Vector3 p = aL + new Vector3(-0.1f, 0, 0.1f); if (Set("Trapper's Chest", ref p, new Vector3(1.2f, 0.65f, 0.65f), no, xs)) { PaintChest(br, p, no, 1.2f, 0.62f, 0.64f); Puff(br, "fur", p + new Vector3(0.25f, 0.62f, 0), new Vector3(0.6f, 0.12f, 0.62f), no, 2.6f, 0.5f); } } Tall("pelt", new Vector3(xR - 0.08f, 1.05f, mid + 2.4f), fromR, 1.25f, 0.04f); break;
            case "The Watchman's House":
                { Vector3 p = new Vector3(-3.7f, 0, back + 0.35f); if (Set("Spears", ref p, new Vector3(1.6f, 1.5f, 0.4f), no, xs)) Tall("watch-spear-rack", p, no, 1.95f, 0.16f); } Carved(br, "porch-shield", new Vector3(-5.3f, 1.2f, back + 0.12f), no, 0.85f); { Vector3 p = new Vector3(3.7f, 0, back + 0.5f); if (Set("Watch Desk", ref p, new Vector3(1.6f, 0.8f, 0.6f), no, xs)) Bench9(br, "watch-desk-book", p, no, 1.7f, 0.78f, 0.6f, 0.635f, 0.22f, 0.06f, 0f); } Carved(br, "guard-helmet", new Vector3(5.0f, 1.45f, back + 0.25f), no, 0, new Vector3(0.40f, 0.38f, 0.41f)); Ledge(br, new Vector3(5.0f, 1.50f, back + 0.16f), no, 0.6f); Boxed("framed-verse", new Vector3(3.7f, 1.45f, back + 0.07f), no, 1.1f, 0.06f); Laid(br, "rug-navy", new Vector3(-0.7f, 0.046f, zF - 1.3f), no, 2.6f, 1.4f); break;
            case "The Weaver's House":
                Laid(br, "rug-round-blue", new Vector3(tb.x, 0.045f, tb.z), no, 2.4f, 2.4f); { float y = Ledge(br, new Vector3(xR - 0.75f, 1.55f, back + 0.16f), no, 1.1f); Boxed("weaver-folded-cloth", new Vector3(xR - 0.75f, y, back + 0.17f), no, 0.55f, 0.26f); Boxed("dove-cloth", new Vector3(xR - 0.75f, 2.05f, back + 0.05f), no, 0.95f, 0.02f); } Basket9("ruth-yarn-basket", new Vector3(xR - 0.55f, 0, back + 0.55f), 0.55f, 0.52f); break;
        }
    }
}
