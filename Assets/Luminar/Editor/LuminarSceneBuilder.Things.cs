using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// What stands and hangs in Hearthvale's rooms, made solid from the artist's single pieces (batches 7 to 9). Tools/art/valley/things.py lays his pictures out on a few sheets
// (Art/Valley/homea ... yarda) and traces round each (things.json); here a traced piece is given its thickness, or is turned round if it's a round thing, or is set out as a
// bench with its goods on it. Every piece stands where the plain block stood and keeps that block's collider. 'foot' is the floor under its middle, 'q' the way it faces (front +z).
public static partial class LuminarSceneBuilder
{
    [Serializable] class Outline { public float[] p; }
    [Serializable] class Thing { public string name, sheet; public float u0, v0, u1, v1, aspect, axis; public Outline[] loops, more; public float[] rows, ry, rr; public Vector2 At(float u, float v) => new Vector2(u0 + (u1 - u0) * u, v0 + (v1 - v0) * v); }
    [Serializable] class ThingBook { public Thing[] things; }
    static Dictionary<string, Thing> thingBook; static DateTime thingWhen;
    static readonly HashSet<string> thingSheets = new HashSet<string> { "s_hearthvale", "s_ironhold", "s_saltmere", "s_thornwood", "s_dusthaven", "s_crystalpeak", "s_ashfield", "s_stormgate", "s_shadowmere", "s_hellgate", "s_abaddon", "s_hearthvalefar", "s_ironholdfar", "s_saltmerefar", "s_thornwoodfar", "s_dusthavenfar", "s_crystalpeakfar", "s_ashfieldfar", "s_stormgatefar", "s_shadowmerefar", "s_hellgatefar", "s_abaddonfar", "homea", "homeb", "tradea", "tradeb", "inna", "chapela", "yarda", "yardb", "keeps", "bits", "rooms", "carveda", "carvedb", "carvedc", "carvedd", "carvede", "carvedf", "carvedg", "irona", "ironb", "ironr", "anvilr" };
    static Thing Its(string name)
    {
        string f = ValleyArt + "/things.json"; if (File.Exists(f) && (thingBook == null || File.GetLastWriteTimeUtc(f) != thingWhen)) { thingWhen = File.GetLastWriteTimeUtc(f); thingBook = new Dictionary<string, Thing>(); foreach (var t in JsonUtility.FromJson<ThingBook>(File.ReadAllText(f)).things) thingBook[t.name] = t; string g = ValleyArt + "/sanctums.json"; if (File.Exists(g)) foreach (var t in JsonUtility.FromJson<ThingBook>(File.ReadAllText(g)).things) thingBook[t.name] = t; }
        return thingBook[name];
    }

    // ---------- the ways of making a picture solid ----------

    // the piece cut out like a shape from a board, 'deep' thick: his picture on the front and the back, its own edge colours round the side. y0..y1: only so much of its height; x0..x1 of its width
    static string cutRim;   // when set, the edge all round is this picture instead of the piece's own colours (a stone's)
    static void Cut(Brush br, string name, Vector3 foot, Quaternion q, float w, float h, float deep, float y0 = 0f, float y1 = 1f, bool back = true, float x0 = 0f, float x1 = 1f)
    {
        Thing t = Its(name); Vector3 P(float u, float v, float z) => foot + q * new Vector3(-(u - 0.5f) * w, v * h, z); float d = deep / 2; Vector3 f = q * Vector3.forward;
        foreach (int e in back ? new[] { 1, -1 } : new[] { 1 }) br.Quad(t.sheet, P(x0, y0, e * d), P(x0, y1, e * d), P(x1, y1, e * d), P(x1, y0, e * d), t.At(x0, y0), t.At(x0, y1), t.At(x1, y1), t.At(x1, y0), f * e);
        if (deep < 0.015f) return; float px = 5f / 2048f, au = (t.u1 - t.u0), av = (t.v1 - t.v0);
        foreach (var l in t.loops)
        {
            int n = l.p.Length / 2; for (int i = 0; i < n; i++)
            {
                Vector2 a = new Vector2(l.p[i * 2], l.p[i * 2 + 1]), b = new Vector2(l.p[(i + 1) % n * 2], l.p[(i + 1) % n * 2 + 1]);
                if (!Trim(ref a, ref b, y0, y1, true) || !Trim(ref a, ref b, x0, x1, false)) continue; Vector2 along = new Vector2((b.x - a.x) * au, (b.y - a.y) * av); if (along.sqrMagnitude < 1e-9f) continue; along = along.normalized; Vector2 inw = new Vector2(-along.y, along.x) * px;
                Vector2 ua = t.At(a.x, a.y) + inw, ub = t.At(b.x, b.y) + inw; Vector3 A = P(a.x, a.y, 0), B = P(b.x, b.y, 0), n3 = Vector3.Cross(f, B - A).normalized; Vector3 inside = q * new Vector3(-inw.x / au * w, inw.y / av * h, 0); if (Vector3.Dot(n3, inside) > 0) n3 = -n3;
                if (cutRim != null) { float L9 = (B - A).magnitude; br.Quad(cutRim, A - f * d, B - f * d, B + f * d, A + f * d, new Vector2(0, 0), new Vector2(L9 / 1.6f, 0), new Vector2(L9 / 1.6f, deep / 1.6f), new Vector2(0, deep / 1.6f), n3); } else br.Quad(t.sheet, A - f * d, B - f * d, B + f * d, A + f * d, ua, ub, ub, ua, n3);
            }
        }
    }
    static bool Trim(ref Vector2 a, ref Vector2 b, float lo, float hi, bool up)
    {
        float A = up ? a.y : a.x, B = up ? b.y : b.x; if ((A <= lo && B <= lo && lo > 0) || (A >= hi && B >= hi && hi < 1)) return false; Vector2 s = a, d = b - a; float r = B - A; if (Mathf.Abs(r) < 1e-6f) return true;
        float ta = Mathf.Clamp01(((r > 0 ? lo : hi) - A) / r), tb = Mathf.Clamp01(((r > 0 ? hi : lo) - A) / r); if (lo <= 0 && (r > 0)) ta = 0; if (hi >= 1 && r < 0) ta = 0; if (hi >= 1 && r > 0) tb = 1; if (lo <= 0 && r < 0) tb = 1; if (tb <= ta) return false; a = s + d * ta; b = s + d * tb; return true;
    }

    // two of it crossed, for what's bushy and hangs or stands free
    static void Crossed(Brush br, string name, Vector3 foot, Quaternion q, float w, float h, float y0 = 0f, float y1 = 1f) { foreach (float a in new[] { 0f, 90f }) Cut(br, name, foot, q * Quaternion.Euler(0, a, 0), w, h, 0f, y0, y1); }

    // a round thing turned from the shape of its picture, the picture lying on it before and behind; what sticks out (a handle, a spout) is cut from the picture. Seen into from above: 'rim' is where its open top
    // lies across the picture and 'eye' half how tall that oval is there
    static void Turn(Brush br, string name, Vector3 foot, Quaternion q, float h, float rim = 1f, float eye = 0f, float stretch = 1f, int sides = 16, float handle = 0.05f)
    {
        Thing t = Its(name); float H = h / rim, w = H * t.aspect * stretch; var y = new List<float>(); var r = new List<float>(); float At(float v) { for (int i = 1; i < t.ry.Length; i++) if (t.ry[i] >= v) return Mathf.Lerp(t.rr[i - 1], t.rr[i], Mathf.InverseLerp(t.ry[i - 1], t.ry[i], v)); return t.rr[t.rr.Length - 1]; }
        for (int i = 0; i < t.ry.Length; i++) if (t.ry[i] < rim - 0.004f) { y.Add(t.ry[i]); r.Add(t.rr[i]); } y.Add(rim); r.Add(At(rim)); if (eye <= 0f) { y.Add(Mathf.Min(rim, 0.985f)); r.Add(0.0005f); }
        int A = sides + 1; var p = new Vector3[A * y.Count]; var n = new Vector3[p.Length]; var uv = new Vector2[p.Length];
        for (int j = 0; j < y.Count; j++) for (int i = 0; i < A; i++)
            {
                float a = -i * Mathf.PI * 2 / sides, s = Mathf.Sin(a); Vector3 o = new Vector3(s, 0, Mathf.Cos(a)); int k = j * A + i, j0 = Mathf.Max(0, j - 1), j1 = Mathf.Min(y.Count - 1, j + 1); float flat = Mathf.Asin(Mathf.Clamp(s, -1f, 1f)) / (Mathf.PI / 2), c = Mathf.Lerp(s, flat, 0.5f) * 0.96f;
                p[k] = foot + q * (o * (r[j] * w) + Vector3.up * (y[j] * H)); n[k] = q * (o * ((y[j1] - y[j0]) * H + 1e-4f) - Vector3.up * ((r[j1] - r[j0]) * w)).normalized; uv[k] = t.At(Mathf.Clamp(t.axis - c * r[j], 0.005f, 0.995f), Mathf.Clamp(y[j], 0.006f, 0.994f));
            }
        br.Round(t.sheet, p, n, uv, A); if (eye > 0f) br.Disc(t.sheet, foot + q * Vector3.up * (h - 0.004f), q * Vector3.up, q * Vector3.back, At(rim) * w, sides, t.At(t.axis, rim), new Vector2(At(rim) * 0.97f * (t.u1 - t.u0), eye * (t.v1 - t.v0)));
        if (t.more != null && t.more.Length > 0) { var keep = t.loops; t.loops = t.more; Cut(br, name, foot + q * new Vector3((t.axis - 0.5f) * w, 0, 0), q, w, H, handle * h); t.loops = keep; }
    }

    // lying flat: a rug, a quilt, a book. up: which way the top of the picture points
    static void Laid(Brush br, string name, Vector3 at, Quaternion q, float w, float d, float thick = 0f) { Thing t = Its(name); Vector3 r = q * Vector3.left * (w / 2), u = q * Vector3.back * (d / 2); br.Quad(t.sheet, at - r - u, at - r + u, at + r + u, at + r - u, t.At(0, 0), t.At(0, 1), t.At(1, 1), t.At(1, 0), q * Vector3.up); if (thick > 0) Cut(br, name, at + u * -1f + q * Vector3.down * (thick / 2 + 0.002f), q * Quaternion.Euler(-90, 0, 0), w, d, thick); }

    // a long rug from a picture that stands up: his ends once, its middle as often as it takes. q: its length runs along z
    static void Runner(Brush br, string name, Vector3 at, Quaternion q, float w, float len)
    {
        Thing t = Its(name); float full = w / t.aspect, e = full * 0.18f, mid = len - 2 * e; int k = Mathf.Max(1, Mathf.RoundToInt(mid / (full * 0.64f))); float m = mid / k, z = -len / 2;
        void Bit(float a, float b, float v0, float v1) => br.Quad(t.sheet, at + q * new Vector3(w / 2, 0, a), at + q * new Vector3(w / 2, 0, b), at + q * new Vector3(-w / 2, 0, b), at + q * new Vector3(-w / 2, 0, a), t.At(0, v0), t.At(0, v1), t.At(1, v1), t.At(1, v0), Vector3.up);
        Bit(z, z + e, 0, 0.18f); for (int i = 0; i < k; i++) Bit(z + e + i * m, z + e + (i + 1) * m, (i & 1) == 0 ? 0.18f : 0.82f, (i & 1) == 0 ? 0.82f : 0.18f); if ((k & 1) == 1) Bit(z + len - e, z + len, 0.82f, 1); else Bit(z + len - e, z + len, 0.18f, 0);
    }

    // the lit part of a picture (flame, lamp glass, embers) shining a little over it
    static void Lit(Brush br, string name, Vector3 foot, Quaternion q, float w, float h, float z, float u0, float v0, float u1, float v1, bool both = false)
    {
        Thing t = Its(name); foreach (int e in both ? new[] { 1, -1 } : new[] { 1 }) { Vector3 P(float u, float v) => foot + q * new Vector3(-(u - 0.5f) * w, v * h, e * z); br.Quad(t.sheet + "+", P(u0, v0), P(u0, v1), P(u1, v1), P(u1, v0), t.At(u0, v0), t.At(u0, v1), t.At(u1, v1), t.At(u1, v0), q * Vector3.forward * e); }
    }

    // a bench or a table with its goods: the picture up to 'top' (a part of its height) before and behind, a real top between them, a shelf if it has one, and what's on it standing on it
    static void Bench9(Brush br, string name, Vector3 foot, Quaternion q, float w, float top, float d, float part, float shelf = 0f, float goods = 0.10f, float sit = 0.05f)
    {
        float h = top / part; Vector3 At(float x, float y, float z) => foot + q * new Vector3(x, y, z); foreach (int e in new[] { 1, -1 }) Cut(br, name, At(0, 0, e * (d / 2 - 0.03f)), q, w, h, 0.06f, 0f, part);
        br.Tiled("oak", At(0, top - 0.035f, 0), new Vector3(w * 0.985f, 0.07f, d + 0.01f), q, 2.6f, 0.45f, true); if (shelf > 0) br.Tiled("oak", At(0, shelf * h - 0.02f, 0), new Vector3(w * 0.88f, 0.04f, d - 0.1f), q, 2.6f, 0.45f, true);
        foreach (int s in new[] { -1, 1 }) br.Wood("oak", At(s * w * 0.42f, top * 0.80f, 0), new Vector3(0.06f, 0.12f, d - 0.1f), q); if (part < 0.99f) Cut(br, name, At(0, 0, sit), q, w, h, goods, part - 0.005f, 1f);
    }

    // a closed thing with four faces: the picture on each, its top in wood
    static void Cabinet(Brush br, string name, Vector3 foot, Quaternion q, float w, float top, float d, float part)
    {
        float h = top / part; foreach (int e in new[] { 1, -1 }) { Cut(br, name, foot + q * new Vector3(0, 0, e * (d / 2 - 0.02f)), q, w, h, 0.04f, 0f, part); Cut(br, name, foot + q * new Vector3(e * (w / 2 - 0.02f), 0, 0), q * Quaternion.Euler(0, 90, 0), d, h, 0f, 0f, part); }
        br.Tiled("oak", foot + q * Vector3.up * (top - 0.025f), new Vector3(w, 0.05f, d + 0.02f), q, 2.6f, 0.45f, true);
    }

    static void HangLamp(Brush br, Vector3 beam, float drop, string name = "hanging-lamp", float h = 0.95f)
    {   // from the beam down: a cord, the chain, the lantern lit
        float w = h * Its(name).aspect; bool chapel = name == "hanging-lamp-chapel"; Vector3 foot = beam + Vector3.down * (drop + h); float body = chapel ? 0.62f : 0.66f; br.Tiled("beam", beam + Vector3.down * (drop / 2), new Vector3(0.025f, drop, 0.025f), Quaternion.identity, 9f, 9f);
        Crossed(br, name, foot, Quaternion.identity, w, h, body); Turn(br, name, foot, Quaternion.identity, h * body, body, 0f, 1f, 12); foreach (float a in new[] { 0f, 90f }) { if (chapel) Lit(br, name, foot, Quaternion.Euler(0, a, 0), w, h, w * 0.27f, 0.27f, 0.42f, 0.73f, 0.62f, true); else Lit(br, name, foot, Quaternion.Euler(0, a, 0), w, h, w * 0.41f, 0.2f, 0.14f, 0.8f, 0.47f, true); }
    }

    static void HangHerbs(Brush br, Vector3 under, int which, float yaw) { string n = new[] { "herbs-hanging", "lavender-hanging", "onions-hanging" }[Mathf.Abs(which) % 3]; float h = 0.62f; Crossed(br, n, under + Vector3.down * h, Quaternion.Euler(0, yaw, 0), h * Its(n).aspect, h); }

    // a railing in bays between two points, his balusters before and behind with the rails and posts made real
    static void Railing(Brush br, Vector3 a, Vector3 b, float h)
    {
        Vector3 d = b - a; float L = d.magnitude; d /= L; float bay = h * Its("balcony-railing").aspect; int k = Mathf.Max(1, Mathf.RoundToInt(L / bay)); float w = L / k; Quaternion q = Quaternion.LookRotation(Vector3.Cross(d, Vector3.up)); for (int i = 0; i < k; i++) Cut(br, "balcony-railing", a + d * (w * (i + 0.5f)), q, w, h, 0.08f);
    }

    // his hearths. at: the floor in the middle of its front; wall: how far behind that the chimney breast begins; roof: how high the breast goes
    static void Fireplace(Brush br, string name, Vector3 at, Quaternion q, float w, float h, float mantel, float wall, float deep, float roof, float shoulder, float neck, float breast)
    {
        Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z); float m = mantel * h; Cut(br, name, P(0, 0, -0.07f), q, w, h, 0.14f, 0f, mantel, false); Cut(br, name, P(0, 0, -wall + 0.06f), q, w, h, 0.12f, mantel - 0.004f, 1f, false);
        br.Tiled("stone", P(0, m * 0.47f, -(wall + deep) / 2 - 0.05f), new Vector3(w * 0.88f, m * 0.94f, wall + deep - 0.14f), q, 1.9f, 1.9f); br.Wood("oak", P(0, m - 0.055f, -wall / 2 - 0.05f), new Vector3(w * 0.96f, 0.11f, wall + 0.04f), q);
        Vector3 f = q * Vector3.forward, r = q * Vector3.left; foreach (int e in new[] { -1, 1 }) { Vector3 a = P(0, m, -wall) + r * (e * shoulder * w), b = P(0, h * 0.99f, -wall) + r * (e * neck * w); br.Quad("stone", a, b, b - f * deep, a - f * deep, new Vector2(0, 0), new Vector2(0, (h - m) / 1.9f), new Vector2(deep / 1.9f, (h - m) / 1.9f), new Vector2(deep / 1.9f, 0), r * e); }
        br.Tiled("stone", P(0, (h * 0.97f + roof) / 2, -wall - deep / 2), new Vector3(breast, roof - h * 0.97f, deep), q, 1.9f, 1.9f);
    }

    // ---------- the homes ----------

    static readonly string[] quiltOf = { null, "quilt-green", "quilt-red" };

    // a block of a home, a yard or the inn made from his pieces; false if it isn't one of them (Paint.cs goes on with it)
    static bool PaintThing(Brush br, string kind, string nm, string mat, Vector3 c0, Vector3 s, Quaternion q, Transform root, HashSet<string> once, int index, float W, float D)
    {
        Vector3 foot = c0 + Vector3.down * (s.y / 2), F = q * Vector3.forward; Vector3 At(float x, float y, float z) => foot + q * new Vector3(x, y, z); bool home = kind == "cottage" || kind == "log", inn = kind == "inn", log = kind == "log"; bool First(string k) => once.Add(k); if (iron && IronThing(br, nm, c0, s, q, foot, root, home, inn)) return true;
        switch (nm)
        {
            // ---- the hearth ----
            case "Hearth Surround":
                if (!home) return false;
                { Vector3 at = new Vector3(c0.x, 0, c0.z + 0.30f); float roof = 4.4f; Transform bt = root.Find("Hearth Breast"); if (bt != null) roof = bt.localPosition.y + bt.localScale.y / 2;
                    { var hf = Its("hearth-fire"); foreach (float turn9 in new[] { -13f, 13f }) br.Card("bits+", at + new Vector3(0, (log ? 0.40f : 0.36f) + 0.36f, 0.10f), Quaternion.Euler(0, turn9, 0) * Vector3.forward, 0.60f, 0.72f, null, hf.u0, hf.v0, hf.u1, hf.v1); }   // (his fire, standing in the hearth)
                    if (log) { Fireplace(br, "hearth-grand-front", at, Quaternion.identity, 2.25f, 3.1f, 0.53f, 0.36f, 0.85f, roof, 0.29f, 0.17f, 0.76f); Lit(br, "hearth-grand-front", at, Quaternion.identity, 2.25f, 3.1f, 0.004f, 0.30f, 0.12f, 0.70f, 0.40f); foreach (float u in new[] { 0.22f, 0.70f }) Lit(br, "hearth-grand-front", at + Vector3.back * 0.24f, Quaternion.identity, 2.25f, 3.1f, 0.004f, u, 0.55f, u + 0.10f, 0.68f); }
                    else { Fireplace(br, "hearth-plain-front", at, Quaternion.identity, 2.5f, 2.75f, 0.63f, 0.36f, 0.85f, roof, 0.38f, 0.27f, 1.3f); Lit(br, "hearth-plain-front", at, Quaternion.identity, 2.5f, 2.75f, 0.004f, 0.26f, 0.11f, 0.74f, 0.44f); Turn(br, "table-candle", at + new Vector3(-0.85f, 1.73f, -0.22f), Quaternion.identity, 0.34f); Turn(br, "jug", at + new Vector3(0.85f, 1.73f, -0.22f), Quaternion.identity, 0.32f); }
                    Turn(br, "kettle", at + new Vector3(0.86f, 0.24f, 0.30f), Quaternion.Euler(0, 25, 0), 0.38f); Cut(br, "broom", at + new Vector3(1.42f, 0f, -0.55f), Quaternion.Euler(-6, 0, 4), 1.35f * Its("broom").aspect, 1.35f, 0.07f); br.Tiled("stone", at + new Vector3(0, 0.10f, 0.10f), new Vector3(2.3f, 0.28f, 0.5f), Quaternion.identity, 1.9f, 1.9f); }
                return true;
            case "Hearth Breast": return home && root.Find("Hearth Surround") != null && Mathf.Abs(root.Find("Hearth Surround").localPosition.z - c0.z) < 0.7f;   // with the hearth
            case "Mantel": case "Firebox": return home;
            // ---- beds and what's by them ----
            case "Bed Frame": { int k = index + once.Count; string quilt = inn ? c0.x < -1 ? "inn-bed-quilt-green" : c0.x > 1 ? "inn-bed-quilt-red" : "inn-bed-quilt-blue" : quiltOf[k % 3]; once.Add("bed" + once.Count); PaintBed(br, foot, q, s.x, s.z, quilt); } return true;
            case "Bedside Table": { float h = s.y; Cabinet(br, "bedside-table", foot, q, 0.60f, h, 0.52f, 0.685f); float t = h / 0.685f; Crossed(br, "bedside-table", foot, q, 0.60f, t, 0.69f); Lit(br, "bedside-table", foot, q, 0.60f, t, 0.006f, 0.18f, 0.88f, 0.42f, 1f, true); } return true;
            case "Candle": if (kind == "chapel") return false; if (inn && c0.y > 2) return true; foreach (string k in new[] { "Bedside Table" }) for (int i = 0; i < root.childCount; i++) { var x = root.GetChild(i); if (x.name == k && (x.localPosition - c0).sqrMagnitude < 0.5f) return true; } Turn(br, "table-candle", foot, q, 0.32f); Lit(br, "table-candle", foot, q, 0.32f * Its("table-candle").aspect, 0.32f, 0.02f, 0.28f, 0.76f, 0.62f, 1f, true); return true;
            case "Peg Rail": { Vector3 n = Side(c0, s, W); Cut(br, "peg-rail-cloak", c0 + Vector3.down * 1.22f + n * 0.03f, Quaternion.LookRotation(n), 1.38f * Its("peg-rail-cloak").aspect, 1.38f, 0.07f); } return true;
            case "Cloak": return true;
            case "Bedroom Rug": Laid(br, "rug-plain-wool", c0 + Vector3.up * (s.y / 2 + 0.004f), q * Quaternion.Euler(0, 180, 0), s.x, s.z); return true;
            case "Hearth Rug" when hallNow != null: return true;   // (each family has its own: Halls.cs)
            case "Sitting Rug": case "Hearth Rug": Laid(br, "rug-green", c0 + Vector3.up * (s.y / 2 + 0.004f), q * Quaternion.Euler(0, 180, 0), s.x, s.z); return true;
            case "Passage Runner": if (!inn) return false; Runner(br, "runner-rug", c0 + Vector3.up * (s.y / 2 + 0.004f), Quaternion.Euler(0, 90, 0), s.z, s.x); return true;
            case "Toy Horse": Cut(br, "toy-horse", foot, q * Quaternion.Euler(0, 90, 0), 0.62f * Its("toy-horse").aspect, 0.62f, 0.12f); return true;
            // ---- the table, the bench, the shelves ----
            case "Bread": Cut(br, "bread-and-cups", foot + new Vector3(0, -0.01f, 0.05f), Quaternion.Euler(0, 15, 0), 0.72f, 0.72f / Its("bread-and-cups").aspect, 0.05f); Turn(br, "bowls", foot + new Vector3(-0.55f, 0, -0.15f), Quaternion.identity, 0.2f); Turn(br, "jug", foot + new Vector3(0.5f, 0, -0.2f), Quaternion.Euler(0, 40, 0), 0.3f); return true;
            case "Bench Seat": if (kind == "square" || kind == "stall") return false; { float h = c0.y + s.y / 2; float floor = h > 3 ? h - 0.46f : 0f; Bench9(br, "long-bench-front", new Vector3(c0.x, floor, c0.z), q, s.x, h - floor, s.z, 0.995f); } return true;
            case "Bench Leg": return kind != "square" && kind != "stall";
            case "Ceiling": if (!home && !inn) return false; br.Tiled("ceilboards", c0, s, q, 2.0f, 2.0f, true); return true;
            case "Ceiling Beam": case "Beam": br.Wood("ceilbeam", c0, s, q, 2.0f, 0.27f); if (home && (index + once.Count) % 2 == 0) { for (int i = 0; i < 2; i++) HangHerbs(br, new Vector3(c0.x, c0.y - s.y / 2, (i == 0 ? 0.27f : 0.14f) * D + br.Rnd() * 0.6f), index + i + once.Count, br.Rnd() * 90); } once.Add("beam" + once.Count); return true;
            case "Herb Bundle": HangHerbs(br, c0 + Vector3.up * (s.y / 2), Mathf.RoundToInt(c0.x * 3.7f + c0.z * 5.1f), br.Rnd() * 90); return true;
            // ---- outside, upstairs ----
            case "Balcony Rail Front": Railing(br, new Vector3(c0.x - s.x / 2, c0.y - 0.48f, c0.z), new Vector3(c0.x + s.x / 2, c0.y - 0.48f, c0.z), 1.02f); return true;
            case "Balcony Rail Left": Railing(br, new Vector3(c0.x, c0.y - 0.48f, c0.z - s.z / 2), new Vector3(c0.x, c0.y - 0.48f, c0.z + s.z / 2), 1.02f); return true;
            case "Baluster": return home;
            case "Stairwell Rail": case "Stairwell Rail Back": { bool z = s.z > s.x; Vector3 a = foot, h = (z ? Vector3.forward * s.z : Vector3.right * s.x) / 2; Railing(br, a - h, a + h, s.y); } return true;
            case "Chimney": if (!log) return false; { float w = Mathf.Max(s.x, s.z), H = s.x / Its("log-house-chimney").aspect; br.Tiled("stone", c0, s - new Vector3(0.06f, 0, 0.06f), q, 2.5f, 2.5f); int n = Mathf.Max(1, Mathf.CeilToInt(s.y / H)); for (int i = 0; i < 4; i++) { Quaternion t = q * Quaternion.Euler(0, i * 90, 0); float wide = (i & 1) == 0 ? s.x : s.z, off = (i & 1) == 0 ? s.z / 2 : s.x / 2; for (int j = 0; j < n; j++) { float y1 = s.y - j * H, k = Mathf.Min(1f, y1 / H); Cut(br, "log-house-chimney", foot + Vector3.up * (y1 - H) + t * Vector3.forward * (off - 0.02f), t, wide + 0.06f, H, 0f, 1 - k, 1f, false); } } }
                return true;
            case "Notice Board": { Quaternion no = Quaternion.identity; float w = 2.35f, h = w / Its("notice-board-papers").aspect; Cut(br, "notice-board-papers", Vector3.zero, no, w, h, 0.13f); Cut(br, "notice-board-papers", Vector3.zero, no, w, h, 0.52f, 0.66f, 0.865f); } return true;
            case "Board Post": case "Notice": case "Board Roof": return true;
        }
        if (home || inn) if (PaintTrade(br, nm, c0, s, q, root, once, D)) return true;
        return false;
    }

    static Vector3 Side(Vector3 c0, Vector3 s, float W) => s.z > s.x ? new Vector3(c0.x < -W / 4 ? 1 : c0.x > W / 2 - 1 ? -1 : 1, 0, 0) : Vector3.forward;   // which way a thing on a wall looks (as the cloaks were hung)

    static bool PaintTrade(Brush br, string nm, Vector3 c0, Vector3 s, Quaternion q, Transform root, HashSet<string> once, float D)
    {
        Vector3 foot = c0 + Vector3.down * (s.y / 2); Vector3 At(float x, float y, float z) => foot + q * new Vector3(x, y, z); Quaternion turn = q * Quaternion.Euler(0, 90, 0); bool First(string k) => once.Add(k); bool Has(string n) => root.Find(n) != null; float A(string n) => Its(n).aspect;
        switch (nm)
        {
            case "Carving Bench": Bench9(br, "sawyer-carving-bench", foot, q, 1.95f, s.y, s.z, 0.67f, 0.21f); return true;
            case "Carved Bird": return true;
            // ---- the keepsakes, each where its owner left it (batch 10) ----
            case "Dove": { float w = 0.46f; Cut(br, "birch-dove", foot + Vector3.down * 0.03f, q, w, w / A("birch-dove"), 0.09f); } return true;
            case "Stave" when !Has("Shaving Horse") || s.z > 0.6f && s.x < 0.2f: { float h = 0.62f; Cut(br, "barrel-stave", foot + Vector3.up * 0.02f + q * new Vector3(0, 0, -h / 2), q * Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 180, 0), h * A("barrel-stave"), h, 0.04f); } return true;
            case "Basket": { float w = 0.50f; Cut(br, "cheese-basket", foot, q, w, w / A("cheese-basket"), 0.16f); } return true;
            case "Pouch": Turn(br, "leather-pouch", foot, q, 0.32f, 1f, 0f, 1f, 14, 0.05f); return true;
            case "Crock" when s.x > 0.28f: Turn(br, "butter-crock", foot, q, 0.40f, 1f, 0f, 1f, 16, 0.10f); return true;
            case "Model Boat": { float h = 0.55f; Cut(br, "boat-and-letter", foot, q, h * A("boat-and-letter"), h, 0.10f); } return true;
            case "Loaf" when s.x > 0.33f: { float w = 0.55f; Cut(br, "loaf", foot + Vector3.down * 0.02f, q, w, w / A("loaf"), 0.20f); } return true;
            case "Folded Cloth": { float w = 0.48f; Cut(br, "dove-cloth", foot, q * Quaternion.Euler(-14, 0, 0), w, w / A("dove-cloth"), 0.09f); } return true;
            case "Seed Bag": Turn(br, "seed-bag", foot, q, 0.40f, 1f, 0f, 1f, 16); return true;
            case "Crook": { float h = 1.0f; Cut(br, "crook-and-flask", foot + new Vector3(0, 0.01f, -0.02f), q * Quaternion.Euler(-10, 0, 0), h * A("crook-and-flask"), h, 0.06f); } return true;
            case "Oil Flask" when Has("Crook"): return true;
            case "Honey Jar" when s.x >= 0.19f: { float h = 0.36f; Cut(br, "heather-honey", foot, q, h * A("heather-honey"), h, 0.14f); } return true;
            case "Carved Cup":
                {   // Samuel's chair with his cup by it: standing on the floor beside the thing it was found on
                    var st = root.Find("Find Stand"); float w = 1.05f; if (st == null) { Turn(br, "tankard", foot, q, 0.18f, 1f, 0f, 1f, 12, 0.12f); return true; } Vector3 f = st.localPosition + Vector3.down * (st.localScale.y / 2); float h = w / A("samuels-chair"); foreach (float z in new[] { -0.2f, 0.2f }) Cut(br, "samuels-chair", f + q * new Vector3(0.12f, 0, z), q, w, h, 0.09f, 0f, z > 0 ? 0.62f : 1f, true, 0f, 0.74f); br.Tiled("cushion", f + q * new Vector3(0.12f + w * 0.13f, h * 0.44f, 0), new Vector3(w * 0.5f, 0.09f, 0.36f), q, 0.8f, 0.8f); Turn(br, "tankard", foot, q, 0.18f, 1f, 0f, 1f, 12, 0.12f);
                }
                return true;
            case "Dove Head": return true;
            case "Shaving Horse": Bench9(br, "cooper-shaving-horse", foot, turn, 1.65f, 0.56f, 0.38f, 0.70f, 0f, 0.12f, 0f); return true;
            case "Hoops": Turn(br, "cooper-barrel-hoops", new Vector3(c0.x, 0, c0.z), q, 0.52f); return true;
            case "Churn": Turn(br, "butter-churn", new Vector3(c0.x, 0, c0.z), Quaternion.identity, 1.40f); return true;
            case "Dasher": case "Trap": case "Oar" when !First("oar"): case "Hoe": case "Vegetables": case "Smoker": case "Tool": case "Scales": case "Saw": case "Plane": case "Spear": case "Oven Mouth": case "Oven Dome": case "Peel": case "Loom Post": case "Loom Bench": case "Basket Cloth": case "Sail": case "Basin": case "Tap": return true;
            case "Dairy Table": Bench9(br, "dairy-table", foot, q, 1.75f, s.y, s.z, 0.585f); return true;
            case "Crock": if (Has("Dairy Table") && s.x < 0.28f) return true; Turn(br, "jug", foot, q, 0.34f); return true;
            case "Flask": case "Oil Flask": Turn(br, "pewter-jug", foot, q, 0.2f); return true;
            case "Cheese Wheel": return Has("Dairy Table");
            case "Trap Bench": Bench9(br, "trapper-bench", foot, q, 1.85f, s.y + 0.05f, s.z, 0.585f, 0.15f, 0.10f, -0.22f); if (hallNow == null) Cut(br, "trapper-pelts", At(0, 1.62f, -0.40f), q, 1.75f, 1.75f / A("trapper-pelts"), 0.06f); return true;
            case "Pelt": return true;
            case "Snowshoes": Cut(br, "trapper-snowshoes", new Vector3(c0.x, 0.02f, c0.z), q * Quaternion.Euler(-5, 0, 0), 1.0f * A("trapper-snowshoes"), 1.0f, 0.05f); return true;
            case "Weapon Rack": { float w = 2.0f, h = w / A("watch-weapon-rack"); foreach (float z in new[] { -0.12f, 0.12f }) Cut(br, "watch-weapon-rack", At(0, 0, z), q, w, h, 0.07f); foreach (float y in new[] { 0.10f, 0.36f }) br.Wood("oak", At(0, y * h, 0), new Vector3(w * 0.9f, 0.09f, 0.26f), q); } return true;
            case "Spear Rack": { Quaternion f = Quaternion.Euler(0, -90, 0); float h = 1.95f; Cut(br, "watch-spear-rack", new Vector3(c0.x, foot.y, c0.z), f, h * A("watch-spear-rack"), h, 0.14f); } return true;
            case "Desk": Bench9(br, "watch-desk-book", foot, q, 1.8f, s.y + 0.1f, s.z, 0.635f, 0.22f, 0.06f, 0f); return true;
            case "Book": case "Pages": if (nm == "Pages" || Has("Desk")) return true; Laid(br, "open-book", foot + Vector3.up * 0.035f, q * Quaternion.Euler(0, 180, 0), 0.42f, 0.42f / A("open-book"), 0.05f); return true;
            case "Net": Cut(br, "lake-fishing-net", c0 + Vector3.down * 0.85f, q, 2.2f, 2.2f / A("lake-fishing-net"), 0.07f); return true;
            case "Oar": Cut(br, "lake-oars", new Vector3(c0.x, 0, c0.z) + q * new Vector3(-0.35f, 0, 0.10f), q * Quaternion.Euler(-6, 0, 0), 1.75f * A("lake-oars"), 1.75f, 0.06f); return true;
            case "Rope Coil": Turn(br, "lake-rope-coil", new Vector3(c0.x, c0.y > 0.4f ? foot.y : 0, c0.z), q, 0.34f); return true;
            case "Toy Chest": { float h = 0.92f, w = 1.0f; Cut(br, "toy-chest-ball", At(0, 0, 0), q, w, h, s.z, 0f, 0.45f); br.Tiled("oak", At(0, 0.37f, 0), new Vector3(w * 0.92f, 0.04f, s.z * 0.9f), q, 2.6f, 0.45f); Cut(br, "toy-chest-ball", At(0, 0, -s.z * 0.18f), q, w, h, 0.16f, 0.44f, 1f); } return true;
            case "Ball": { var y = new float[9]; var r = new float[9]; for (int i = 0; i < 9; i++) { float a = Mathf.PI * i / 8; y[i] = -Mathf.Cos(a) * 0.13f; r[i] = Mathf.Max(0.001f, Mathf.Sin(a) * 0.13f); } br.Turned("stripeA", new Vector3(c0.x, foot.y + 0.13f, c0.z), Quaternion.Euler(20, 0, 15), y, r, 16, 2f); } return true;
            case "Oven": { float w = 2.15f, h = w / A("bakehouse-oven-front"); Cut(br, "bakehouse-oven-front", At(0, 0, 0), q, w, h, s.z, 0f, 0.375f); Cut(br, "bakehouse-oven-front", At(0, 0, -0.05f), q, w, h, s.z - 0.2f, 0.37f, 0.815f); Cut(br, "bakehouse-oven-front", At(0, 0, -0.15f), q, w, h, 0.5f, 0.80f, 1f); br.Tiled("stone", At(0, 0.365f * h, 0), new Vector3(w * 0.96f, 0.05f, s.z), q, 1.9f, 1.9f); br.Tiled("brick", At(0, 1f * h, -0.15f), new Vector3(0.5f, 0.06f, 0.52f), q, 1.3f, 0.5f); Lit(br, "bakehouse-oven-front", foot, q, w, h, s.z / 2 - 0.145f, 0.30f, 0.37f, 0.70f, 0.58f); } return true;
            case "Loaf Rack": { float h = 1.75f; Cut(br, "bakehouse-loaf-rack", At(0, 0, 0), q, h * A("bakehouse-loaf-rack"), h, 0.36f); } return true;
            case "Loaf": if (Has("Loaf Rack") && s.x < 0.33f) return true; Cut(br, "bread-board", foot, q, 0.62f, 0.62f / A("bread-board"), 0.10f); return true;
            case "Loaf Cloth": return true;
            case "Loom Beam": { Vector3 b = new Vector3(c0.x, 0, c0.z); float h = 2.0f; foreach (int e in new[] { -1, 1 }) Cut(br, "weaver-loom-side", b + q * new Vector3(e * 0.95f, 0, 0.32f), q * Quaternion.Euler(0, 90, 0), 1.55f, 1.55f / A("weaver-loom-side"), 0.08f); Cut(br, "weaver-loom-front", b + q * new Vector3(0, 0, 0.02f), q, h * A("weaver-loom-front"), h, 0.10f, 0.33f, 1f); br.Tiled("oak", b + q * new Vector3(0, 0.50f, 0.78f), new Vector3(1.9f, 0.05f, 0.34f), q, 2.6f, 0.45f, true); Laid(br, "weaver-folded-cloth", b + q * new Vector3(0, 0.95f, 0.30f), q * Quaternion.Euler(0, 180, 0), 1.3f, 0.5f); } return true;
            case "Cloth": return Has("Loom Beam");
            case "Yarn Basket": Turn(br, "ruth-yarn-basket", new Vector3(c0.x, foot.y, c0.z), q, 0.30f, 0.52f, 0.05f); Crossed(br, "ruth-yarn-basket", new Vector3(c0.x, foot.y, c0.z), q, 0.30f / 0.52f * A("ruth-yarn-basket"), 0.30f / 0.52f, 0.5f); return true;
            case "Workbench": Bench9(br, "carpenter-workbench", foot, q, 2.15f, s.y, s.z, 0.80f, 0.27f); return true;
            case "Plank": if (First("planks")) Cut(br, "carpenter-planks", new Vector3(c0.x, 0, c0.z), q * Quaternion.Euler(-5, 0, 0), 1.95f * A("carpenter-planks"), 1.95f, 0.14f); return true;
            case "Cradle": { float w = 1.05f, h = w / A("carpenter-cradle"); foreach (int e in new[] { -1, 1 }) Cut(br, "carpenter-cradle", new Vector3(c0.x, 0, c0.z) + q * new Vector3(e * 0.24f, -0.1f * h, 0), turn, w, h, 0.05f, 0.10f); foreach (int e in new[] { -1, 1 }) br.Tiled("oak", new Vector3(c0.x, 0.40f, c0.z) + q * new Vector3(0, 0, e * 0.42f), new Vector3(0.46f, 0.42f, 0.04f), q, 2.6f, 0.45f, true); Puff(br, "linen", new Vector3(c0.x, 0.30f, c0.z), new Vector3(0.44f, 0.16f, 0.82f), q, 4f, 0.8f); } return true;
            case "Rake": Cut(br, "farmer-hoe-rake", new Vector3(c0.x, 0, c0.z) + q * new Vector3(-0.15f, 0, 0), q * Quaternion.Euler(-5, 0, 0), 1.75f * A("farmer-hoe-rake"), 1.75f, 0.05f); return true;
            case "Vegetable Basket": Turn(br, "farmer-vegetable-basket", foot, q, 0.30f, 0.48f, 0.05f); Crossed(br, "farmer-vegetable-basket", foot, q, 0.30f / 0.48f * A("farmer-vegetable-basket"), 0.30f / 0.48f, 0.46f); return true;
            case "Fleece": if (First("fleece")) Cut(br, "shepherd-fleeces", new Vector3(c0.x, 0, c0.z) + q * new Vector3(0.6f, 0, 0.05f), q, 1.35f, 1.35f / A("shepherd-fleeces"), 0.55f); return true;
            case "Crook Rack": Cut(br, "shepherd-crooks", new Vector3(c0.x, 0, c0.z) + q * new Vector3(0, 0, 0.06f), q, 1.75f * A("shepherd-crooks"), 1.75f, 0.10f); return true;
            case "Milk Pail": Turn(br, "shepherd-milk-pail", foot, q, 0.40f, 0.91f, 0.08f); return true;
            case "Honey Bench": Bench9(br, "beekeeper-honey-bench", foot, q, 1.95f, s.y, s.z, 0.625f, 0.16f); return true;
            case "Honey Jar": if (Has("Honey Bench") && s.x < 0.19f) return true; Cut(br, "beekeeper-honey-bench", foot + q * new Vector3((0.55f - 0.5f) * 1.95f, -0.63f * 1.45f, 0), q, 1.95f, 1.45f, 0.12f, 0.63f, 0.905f, true, 0.475f, 0.61f); return true;
            case "Hive Frames": br.Tiled("crate", c0, s, q, 0.8f, 0.8f); return true;
            case "Scales Bench": Bench9(br, "miller-scales-bench", foot, q, 1.45f, s.y, s.z, 0.575f); return true;
            case "Tool Board": Cut(br, "lodge-tool-board", c0 + Vector3.down * 0.62f, q, 1.95f, 1.95f / A("lodge-tool-board"), 0.08f); return true;
            case "Slate": Laid(br, "twins-slate", c0 + Vector3.up * 0.015f, q * Quaternion.Euler(0, 160, 0), 0.46f, 0.36f, 0.03f); return true;
            case "Wheat Sheaf": Crossed(br, "miller-wheat-sheaf", foot, q, 0.5f * A("miller-wheat-sheaf"), 0.5f); return true;
            case "Small Sack": PaintSack(br, foot, 0.11f, 0.24f); return true;
            case "Shavings": br.Card("board", c0 + Vector3.up * 0.02f, Vector3.up, s.x, s.z, q * Vector3.forward); return true;
        }
        return false;
    }

    // what he hung on the walls and set about the rooms, once the blocks are done: by each window, over each chest, by each inside door
    static void DressHome(Brush br, List<(string nm, Vector3 at, Vector3 s, Quaternion q)> blocks, bool log, int index, float W, float D)
    {
        float A(string n) => Its(n).aspect; int k = index, table = 0; bool twoFloors = false; foreach (var b in blocks) if (b.nm == "Upper Floor") twoFloors = true;
        foreach (var b in blocks)
        {
            Vector3 f = b.q * Vector3.forward; switch (b.nm)
            {
                case "Window Inside": if (log && b.at.z > D / 2 - 1 && b.at.y < 4) break; { Quaternion q = b.q * Quaternion.Euler(0, 180, 0); Cut(br, "curtains", b.at - f * 0.13f + Vector3.down * 1.12f, q, 2.75f, 2.42f, 0.05f); } break;
                case "Chest":
                    {   // on the wall over the chest, or as near it as the windows and shelves leave room
                        Vector3 w = b.at - f * 0.42f, along = b.q * Vector3.right; float best = -1; Vector3 put = w; foreach (float o in new[] { 0f, 1.3f, -1.3f, 2.2f, -2.2f, 3.1f, -3.1f }) { Vector3 at = w + along * o; float room = 9; foreach (var x in blocks) if (x.nm == "Window Inside" || x.nm == "Shelf" || x.nm == "Cupboard" || x.nm == "Door Lintel" || x.nm == "Inner Wall") { if (Mathf.Abs(x.at.y - b.at.y) > 4 || (x.nm == "Inner Wall" && Mathf.Abs(Vector3.Dot(x.at - w, along)) > 9)) continue; Vector3 d = x.at - at; float off = Mathf.Abs(Vector3.Dot(d, f)); if (off > 1f && x.nm != "Inner Wall") continue; room = Mathf.Min(room, Mathf.Abs(Vector3.Dot(d, along))); } if (Mathf.Min(room, 2f) - Mathf.Abs(o) * 0.05f > best + 0.01f) { best = Mathf.Min(room, 2f) - Mathf.Abs(o) * 0.05f; put = at; } }
                        w = put; string n = k++ % 2 == 0 ? "framed-verse" : "plate-rail"; float wide = n == "framed-verse" ? 1.05f : 1.45f; w.y = b.at.y + 1.25f; Cut(br, n, w, b.q, wide, wide / A(n), n == "framed-verse" ? 0.06f : 0.14f);
                    }
                    break;
                case "Linen Chest": { Vector3 w = b.at - f * 0.36f; w.y = b.at.y + 0.85f; Cut(br, "small-mirror", w, b.q, 1.0f * A("small-mirror"), 1.0f, 0.06f); } break;
                case "Cupboard": { Vector3 n = b.at.x < 0 ? Vector3.right : Vector3.left; Cut(br, "copper-pots", b.at + Vector3.up * (b.s.y / 2 + 0.02f) - n * 0.05f, Quaternion.LookRotation(n), 0.95f, 0.95f / A("copper-pots"), 0.12f); } break;
                case "Door Lintel": foreach (int e in new[] { -1, 1 }) { Quaternion q = b.s.x > b.s.z ? Quaternion.Euler(0, e > 0 ? 0 : 180, 0) : Quaternion.Euler(0, 90 * e, 0); Vector3 n = q * Vector3.forward; if (hallNow == null) Cut(br, "wall-cross", b.at + n * 0.15f + Vector3.up * 0.18f, q, 0.62f * A("wall-cross"), 0.62f, 0.06f); if (e > 0) { float h = 0.75f, w = h * A("wall-lamp"); Vector3 at = b.at + n * 0.22f + q * new Vector3(hallNow != null && b.at.x < 0 && b.s.x > b.s.z ? 1.05f : -1.05f, -0.75f, 0);   // (toward the hearth: the corners are full)
                             Turn(br, "wall-lamp", at, q, h, 1f, 0f, 1f, 12); Lit(br, "wall-lamp", at, q, w, h, w * 0.43f, 0.16f, 0.17f, 0.84f, 0.50f); } } break;
                case "Table Top": if (Mathf.Abs(b.at.z) > D / 2 || table++ > 0) break; { float under = twoFloors ? 3.92f : 4.36f; HangLamp(br, new Vector3(b.at.x, under, b.at.z), under - 3.2f); } break;
            }
        }
    }
}
