using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// The Ossuary of the Shepherds painted, as Hearthvale is above it (LuminarSceneBuilder.Paint.cs): once the dungeon is built, every block keeps its
// place, its size and its collider, and only what's seen is made anew, in the artist's stone, oak and iron and the crypt's own pictures
// (Tools/art/crypt.py): burial shelves cut into the walls with the shepherds in their linen, walls of bones, carved tombs, pointed arches over every way
// through, barrel vaults on ribs, columns and balustrades, candles, and the Good Shepherd in glass over the great doors.
// It's laid down in patches a few metres across, so that each has its own few lamps to be lit by.
public static partial class LuminarSceneBuilder
{
    struct Shell { public string name; public float x0, z0, x1, z1, y, h; public string skip; public Gap[] gaps; public bool ceiling; }
    static readonly List<Shell> cShells = new List<Shell>();                     // every room, as CRoom built it
    static readonly List<(Vector3 at, Vector3 face)> cGraves = new List<(Vector3, Vector3)>();   // every burial shelf (Loculi)

    sealed class Patches   // a Brush for every few metres
    {
        public const float Size = 5f; readonly Dictionary<(int, int, int), Brush> all = new Dictionary<(int, int, int), Brush>();
        public Brush At(Vector3 p) { var k = (Mathf.FloorToInt(p.x / Size), Mathf.FloorToInt((p.y + 0.5f) / Size), Mathf.FloorToInt(p.z / Size)); if (!all.TryGetValue(k, out var b)) all[k] = b = new Brush(); return b; }
        public void Hang(Transform root) { foreach (var kv in all) { var g = new GameObject($"Painted {kv.Key.Item1} {kv.Key.Item2} {kv.Key.Item3}"); g.transform.SetParent(root, false); g.isStatic = true; kv.Value.Hang(g.transform, 0); } }
    }
    static Patches cPaint; static List<Bounds> cSolid;
    static bool Buried(Vector3 p) { foreach (var b in cSolid) if (p.x > b.min.x + 0.004f && p.x < b.max.x - 0.004f && p.y > b.min.y + 0.004f && p.y < b.max.y - 0.004f && p.z > b.min.z + 0.004f && p.z < b.max.z - 0.004f) return true; return false; }

    // a piece of a face hidden altogether, inside one other block (a piece only partly hidden is laid whole, or there'd be a hole in the wall)
    static bool Hidden(Vector3 a, Vector3 c)
    {
        Vector3 lo = Vector3.Min(a, c), hi = Vector3.Max(a, c); const float e = 0.012f;
        foreach (var b in cSolid) if (lo.x > b.min.x - e && hi.x < b.max.x + e && lo.y > b.min.y - e && hi.y < b.max.y + e && lo.z > b.min.z - e && hi.z < b.max.z + e && Buried((a + c) / 2)) return true; return false;
    }

    // one face of a block, laid by where it is so that neighbours meet, in pieces no longer than a stride; what's buried in the next block, or cut away, is left out
    static void Wall9(string tex, Vector3 mid, Vector3 n, Vector3 r, Vector3 u, float w, float h, float tile, List<Rect> holes = null, float bit = 1.25f)
    {
        float x0 = Vector3.Dot(mid, r) - w / 2, y0 = Vector3.Dot(mid, u) - h / 2, d = Vector3.Dot(mid, n);
        List<float> Cuts(float a, float len, bool across) { var c = new List<float> { a, a + len }; int k = Mathf.Max(1, Mathf.CeilToInt(len / bit)); for (int i = 1; i < k; i++) c.Add(a + len * i / k); if (holes != null) foreach (var o in holes) { c.Add(across ? o.x : o.y); c.Add(across ? o.xMax : o.yMax); } return c.Where(v => v >= a - 0.001f && v <= a + len + 0.001f).Distinct().OrderBy(v => v).ToList(); }
        var X = Cuts(x0, w, true); var Y = Cuts(y0, h, false);
        for (int i = 0; i + 1 < X.Count; i++) for (int j = 0; j + 1 < Y.Count; j++)
            {
                float a = X[i], b = X[i + 1], c = Y[j], e = Y[j + 1]; if (b - a < 0.003f || e - c < 0.003f) continue; float mx = (a + b) / 2, my = (c + e) / 2; bool cut = false; if (holes != null) foreach (var o in holes) if (mx > o.x && mx < o.xMax && my > o.y && my < o.yMax) cut = true; if (cut) continue;
                Vector3 P(float x, float y) => r * x + u * y + n * d; if (Hidden(P(a, c) + n * 0.02f, P(b, e) + n * 0.02f)) continue; Vector2 T(float x, float y) => new Vector2(x / tile, y / tile);
                cPaint.At(P(mx, my) + n * 0.1f).Quad(tex, P(a, c), P(a, e), P(b, e), P(b, c), T(a, c), T(a, e), T(b, e), T(b, c), n);
            }
    }
    static void Block9(Vector3 c, Vector3 s, string side, string top, string under, float tile, float topTile = 3f, List<Rect> holes = null, Vector3 holed = default)
    {
        foreach (Vector3 w in Brush.Ways)
        {
            Vector3 u = w.y != 0 ? Vector3.forward : Vector3.up, r = Vector3.Cross(w, u); float W = Mathf.Abs(Vector3.Dot(r, s)), H = Mathf.Abs(Vector3.Dot(u, s)), D = Mathf.Abs(Vector3.Dot(w, s)); if (W < 0.004f || H < 0.004f) continue; string tex = w.y > 0 ? top : w.y < 0 ? under : side; if (tex == null) continue;
            Wall9(tex, c + w * (D / 2), w, r, u, W, H, w.y != 0 ? topTile : tile, holes != null && w == holed ? holes : null);
        }
    }

    // ---------- the things in it ----------

    static void Trim(Vector3 a, Vector3 b, Vector3 n, float y, float h, float deep, string tex, float len)   // a moulding along a wall
    {
        Vector3 along = b - a; float L = along.magnitude; if (L < 0.05f) return; along /= L; int k = Mathf.Max(1, Mathf.CeilToInt(L / 1.5f)); float top = tex == "cstone" ? 0.27f : 1f, at0 = tex == "cstone" ? 0.72f : 0f; float V(float v) => at0 + v * top; Vector3 r = Vector3.Cross(n, Vector3.up); bool turn = Vector3.Dot(along, r) < 0;
        for (int i = 0; i < k; i++)
        {
            Vector3 p = a + along * (L * i / k), q = a + along * (L * (i + 1) / k); if (turn) { var t = p; p = q; q = t; } var br = cPaint.At((p + q) / 2 + Vector3.up * y + n * 0.1f); float u0 = Vector3.Dot(p, r) / len, u1 = Vector3.Dot(q, r) / len; Vector3 lo = Vector3.up * y, hi = Vector3.up * (y + h), o = n * deep;
            br.Quad(tex, p + lo + o, p + hi + o, q + hi + o, q + lo + o, new Vector2(u0, V(0)), new Vector2(u0, V(1)), new Vector2(u1, V(1)), new Vector2(u1, V(0)), n);
            br.Quad(tex, p + hi + o, p + hi, q + hi, q + hi + o, new Vector2(u0, V(0.9f)), new Vector2(u0, V(1)), new Vector2(u1, V(1)), new Vector2(u1, V(0.9f)), Vector3.up); br.Quad(tex, p + lo, p + lo + o, q + lo + o, q + lo, new Vector2(u0, V(0)), new Vector2(u0, V(0.1f)), new Vector2(u1, V(0.1f)), new Vector2(u1, V(0)), Vector3.down);
        }
    }

    // a pointed arch in a square opening: its stones stand a hand proud of the wall, and the corners over it are filled. foot: the middle of the threshold, on the wall's face
    static void Archway(Vector3 foot, Vector3 n, float w, float h, float deep, bool fill = true)
    {
        Vector3 r = Vector3.Cross(n, Vector3.up); var br = cPaint.At(foot + Vector3.up * h * 0.6f + n * 0.1f); float a = w / 2, rise = Mathf.Min(h * 0.42f, a * 1.15f), spring = h - rise; const int N = 9; float ring = Mathf.Clamp(w * 0.13f, 0.2f, 0.34f), proud = 0.09f;
        Vector2 In(float t) { float x = 1f - t; return new Vector2(a * x, spring + rise * Mathf.Pow(Mathf.Max(0f, 1f - x * x), 0.62f)); }   // t 0: the springing, 1: the point
        Vector2 Out(float t) { var p = In(t); var d = new Vector2(p.x * 0.9f, Mathf.Max(0.02f, p.y - spring) + 0.12f * t); float l = d.magnitude; return p + d * (ring / l) + new Vector2(0, t * ring * 0.25f); }
        Vector3 W(Vector2 p, float s, float z) => foot + r * (p.x * s) + Vector3.up * p.y + n * z;
        foreach (float s in new[] { 1f, -1f })
        {
            int stones = Mathf.Max(3, Mathf.RoundToInt(spring / 0.42f));   // the jamb, long and short work
            for (int i = 0; i < stones; i++) { float y0 = spring * i / stones, y1 = spring * (i + 1) / stones, wide = ring * (i % 2 == 0 ? 1.25f : 0.92f); Vector3 c = foot + r * (s * (a + wide / 2)) + Vector3.up * ((y0 + y1) / 2) + n * (proud / 2); if (y1 - y0 > 0.02f) br.Tiled("cstone", c, new Vector3(Mathf.Abs(r.x) > 0.5f ? wide : proud, y1 - y0 - 0.015f, Mathf.Abs(r.x) > 0.5f ? proud : wide), Quaternion.identity, 1.7f, 1.7f, true); }
            for (int i = 0; i < N; i++)
            {
                float t0 = i / (float)N, t1 = (i + 1) / (float)N; Vector2 p = In(t0), q = In(t1), P = Out(t0), Q = Out(t1); float v = (i * 0.29f + (s > 0 ? 0 : 0.5f)) % 1f; Vector2 ua = new Vector2(v, 0.72f), ub = new Vector2(v, 0.86f), uc = new Vector2(v + 0.12f, 0.86f), ud = new Vector2(v + 0.12f, 0.72f);
                br.Quad("cstone", W(p, s, proud), W(P, s, proud), W(Q, s, proud), W(q, s, proud), ua, ub, uc, ud, n);
                Vector3 mid = W((p + q) * 0.5f, s, 0), inward = (foot + Vector3.up * spring * 0.8f - mid); inward -= n * Vector3.Dot(inward, n); br.Quad("cstone", W(p, s, -deep), W(p, s, proud), W(q, s, proud), W(q, s, -deep), ua, ub, uc, ud, inward.normalized); br.Quad("cstone", W(P, s, 0), W(P, s, proud), W(Q, s, proud), W(Q, s, 0), ua, ub, uc, ud, -inward.normalized);
                if (fill) { Vector2 p2 = new Vector2(p.x, h), q2 = new Vector2(q.x, h); Vector2 T(Vector2 z) => new Vector2((z.x * s + Vector3.Dot(foot, r)) / 3f, (z.y + foot.y) / 3f); br.Quad("stone", W(p, s, 0.004f), W(p2, s, 0.004f), W(q2, s, 0.004f), W(q, s, 0.004f), T(p), T(p2), T(q2), T(q), n); }
            }
        }
        br.Tiled("cstone", foot + Vector3.up * (h + ring * 0.42f) + n * (proud * 0.8f), new Vector3(Mathf.Abs(r.x) > 0.5f ? ring * 0.72f : proud * 1.6f, ring * 1.5f, Mathf.Abs(r.x) > 0.5f ? proud * 1.6f : ring * 0.72f), Quaternion.identity, 1.7f, 1.7f, true);   // the keystone
    }

    // a barrel vault under a flat ceiling, on ribs
    static void Vaulted(Shell s)
    {
        float W = s.x1 - s.x0, D = s.z1 - s.z0; bool alongZ = D >= W * 0.85f; float a = (alongZ ? W : D) / 2, L = alongZ ? D : W, rise = Mathf.Min(s.h >= 7.5f ? a * 0.36f : 0.75f, a * 0.55f), y = s.y + s.h - rise - 0.02f; if (s.h < 2.3f || a < 0.9f) return;
        Vector3 c0 = new Vector3(alongZ ? (s.x0 + s.x1) / 2 : s.x0, 0, alongZ ? s.z0 : (s.z0 + s.z1) / 2), ax = alongZ ? Vector3.forward : Vector3.right, r = alongZ ? Vector3.right : Vector3.forward; const int N = 10; int M = Mathf.Max(1, Mathf.RoundToInt(L / 1.5f));
        Vector2 C(int i, float grow) { float w = Mathf.PI * i / N; return new Vector2(-Mathf.Cos(w) * (a + grow), Mathf.Sin(w) * (rise + grow)); } Vector3 P(Vector2 q, float z) => c0 + r * q.x + ax * z + Vector3.up * (y + q.y); Vector3 Nn(int i) { float w = Mathf.PI * (i + 0.5f) / N; return -(r * (-Mathf.Cos(w) / a) + Vector3.up * (Mathf.Sin(w) / rise)).normalized; }
        for (int j = 0; j < M; j++) for (int i = 0; i < N; i++)
            { float z0 = L * j / M, z1 = L * (j + 1) / M; Vector3 p = P(C(i, 0), z0), q = P(C(i + 1, 0), z0); float v0 = i * 0.5f / 3f * (a * 3f / N) * 2f, v1 = (i + 1) * 0.5f / 3f * (a * 3f / N) * 2f; cPaint.At((p + q) / 2 - Vector3.up * 0.2f).Quad("cryptvault", p, q, P(C(i + 1, 0), z1), P(C(i, 0), z1), new Vector2(z0 / 3f, v0), new Vector2(z0 / 3f, v1), new Vector2(z1 / 3f, v1), new Vector2(z1 / 3f, v0), Nn(i)); }
        int ribs = Mathf.Max(1, Mathf.RoundToInt(L / (s.h >= 7.5f ? 6f : 4f))); float t = s.h >= 7.5f ? 0.55f : 0.34f, drop = s.h >= 7.5f ? 0.34f : 0.2f;
        for (int k = 0; k <= ribs; k++)
        {
            float z = Mathf.Clamp(L * k / ribs, t / 2, L - t / 2);
            for (int i = 0; i < N; i++) { Vector3 n = Nn(i), A = P(C(i, -drop), z), B = P(C(i + 1, -drop), z), A2 = P(C(i, 0), z), B2 = P(C(i + 1, 0), z), o = ax * (t / 2); var br = cPaint.At((A + B) / 2 - Vector3.up * 0.2f); float u = (i % 3) * 0.33f; Vector2 a1 = new Vector2(u, 0.72f), a2 = new Vector2(u, 0.86f), a3 = new Vector2(u + 0.3f, 0.86f), a4 = new Vector2(u + 0.3f, 0.72f); br.Quad("cstone", A - o, A + o, B + o, B - o, a1, a2, a3, a4, n); br.Quad("cstone", A - o, A2 - o, B2 - o, B - o, a1, a2, a3, a4, -ax); br.Quad("cstone", A + o, A2 + o, B2 + o, B + o, a1, a2, a3, a4, ax); }
            foreach (float s9 in new[] { -1f, 1f })   // what it rests on: a corbel
            { Vector3 e = c0 + ax * z + r * (s9 * (a - 0.13f)) + Vector3.up * (y - 0.14f); Vector3 size = alongZ ? new Vector3(0.28f, 0.34f, t * 1.15f) : new Vector3(t * 1.15f, 0.34f, 0.28f); char wall = alongZ ? s9 < 0 ? 'W' : 'E' : s9 < 0 ? 'S' : 'N'; float along = alongZ ? e.z : e.x; bool way = s.gaps.Any(g => g.side == wall && Mathf.Abs(g.at - along) < g.w / 2 + 0.5f && s.y + g.sill + g.h > y - 0.5f); if (!way && !Buried(e)) { cPaint.At(e).Tiled("cstone", e, size, Quaternion.identity, 1.7f, 1.7f, true); cPaint.At(e).Tiled("cstone", e - Vector3.up * 0.28f + r * (s9 * 0.05f), Vector3.Scale(size, new Vector3(alongZ ? 0.6f : 0.7f, 0.7f, alongZ ? 0.7f : 0.6f)), Quaternion.identity, 1.7f, 1.7f, true); } }
        }
        if (rise > 0.3f) for (int e = 0; e < 2; e++)   // the ends, under the curve, are the wall itself; above it nothing shows
            { }
    }

    static void Skull(Brush br, Vector3 p, float yaw, float s = 0.12f)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => p + q * (new Vector3(x, y, z) * s); Puff(br, "cryptbone", A(0, 1.02f, -0.12f), new Vector3(1.75f, 1.75f, 2.1f) * s, q, 2.2f); Puff(br, "cryptbone", A(0, 0.36f, 0.45f), new Vector3(1.05f, 0.75f, 0.95f) * s, q, 3f);
        foreach (int k in new[] { -1, 1 }) br.Disc("cryptdark", A(0.36f * k, 0.86f, 0.90f), q * new Vector3(0.22f * k, 0.05f, 1f).normalized, Vector3.up, 0.27f * s, 8, new Vector2(0.5f, 0.5f), new Vector2(0.1f, 0.1f)); br.Disc("cryptdark", A(0, 0.55f, 0.95f), q * Vector3.forward, Vector3.up, 0.11f * s, 5, new Vector2(0.5f, 0.5f), new Vector2(0.1f, 0.1f));
    }
    static void ThighBone(Brush br, Vector3 a, float yaw, float len) { Quaternion q = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(90, 0, 0); br.Turned("cryptbone", a, q, new[] { 0f, len * 0.06f, len * 0.14f, len * 0.86f, len * 0.94f, len }, new[] { 0.012f, 0.04f, 0.021f, 0.021f, 0.042f, 0.012f }, 7, 1f); }
    static void FlameCard(Brush br, Vector3 foot, float h) { for (int i = 0; i < 2; i++) br.Card("flame", foot + Vector3.up * h * 0.5f, Quaternion.Euler(0, 45 + i * 90, 0) * Vector3.forward, h * 0.72f, h); }
    static void Candle(Brush br, Vector3 p, float r, float h) { br.Turned("candle", p, Quaternion.Euler(0, p.x * 70f, 0), new[] { 0f, 0.02f, h - 0.02f, h }, new[] { r * 1.5f, r, r * 0.95f, r * 0.7f }, 8, 1f); br.Disc("candle", p + Vector3.up * h, Vector3.up, Vector3.forward, r * 0.72f, 8, new Vector2(0.3f, 0.7f), new Vector2(0.08f, 0.05f)); FlameCard(br, p + Vector3.up * (h + 0.004f), 0.085f + r * 0.5f); }
    static void Candles(Vector3 p, int n, float spread, int seed) { var br = cPaint.At(p + Vector3.up * 0.1f); for (int i = 0; i < n; i++) { float a = i * 2.4f + seed, d = spread * Mathf.Sqrt((i + 0.3f) / n); Candle(br, p + new Vector3(Mathf.Sin(a) * d, 0, Mathf.Cos(a) * d), 0.028f + 0.012f * ((i + seed) % 3), 0.09f + 0.075f * ((i * 2 + seed) % 4)); } }

    static void TombPaint(Brush br, Vector3 at, float yaw, Transform lid)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z); br.Tiled("cstone", A(0, 0.06f, 0), new Vector3(1.13f, 0.12f, 2.38f), q, 1.7f, 1.7f); br.Tiled("stone", A(0, 0.4f, 0), new Vector3(0.86f, 0.7f, 2.1f), q, 3f, 3f);
        foreach (int s in new[] { -1, 1 }) { br.Card("cryptside", A(s * 0.47f, 0.42f, 0), q * new Vector3(s, 0, 0), 2.14f, 0.62f, Vector3.up); br.Card("cryptside", A(0, 0.42f, s * 1.08f), q * new Vector3(0, 0, s), 0.9f, 0.62f, Vector3.up, 0.2f, 0, 0.6f, 1); br.Tiled("cstone", A(s * 0.44f, 0.42f, 1.05f), new Vector3(0.12f, 0.66f, 0.12f), q, 1.7f, 1.7f); br.Tiled("cstone", A(s * 0.44f, 0.42f, -1.05f), new Vector3(0.12f, 0.66f, 0.12f), q, 1.7f, 1.7f); }
        if (lid != null) { Vector3 c = lid.position; Quaternion lq = lid.rotation; br.Tiled("cstone", c, new Vector3(1.05f, 0.12f, 2.3f), lq, 1.7f, 1.7f, true); br.Card("cryptlid", c + lq * new Vector3(0, 0.082f, 0), lq * Vector3.up, 0.98f, 2.22f, lq * Vector3.back); br.Tiled("cstone", c + lq * new Vector3(0, 0.04f, 0), new Vector3(1.0f, 0.08f, 2.24f), lq, 1.7f, 1.7f); }
        if (lid != null && Mathf.Abs(Mathf.DeltaAngle(lid.eulerAngles.z, 0)) > 20f) br.Card("cryptdark", A(0, 0.752f, 0), Vector3.up, 0.72f, 1.96f, q * Vector3.forward);   // (it's open)
    }

    static void ColumnPaint(Vector3 foot, float h, float r)
    {
        Brush B(float y) => cPaint.At(foot + Vector3.up * y); B(0.1f).Tiled("cstone", foot + Vector3.up * 0.11f, new Vector3(r * 2.7f, 0.22f, r * 2.7f), Quaternion.identity, 1.7f, 1.7f); B(0.3f).Turned("cstone", foot, Quaternion.identity, new[] { 0.22f, 0.30f, 0.38f, 0.46f }, new[] { r * 1.28f, r * 1.32f, r * 1.12f, r }, 12, 1f, 0.6f);
        int k = Mathf.Max(1, Mathf.RoundToInt((h - 1.0f) / 1.6f)); for (int i = 0; i < k; i++) { float a = 0.46f + (h - 0.98f) * i / k, b = 0.46f + (h - 0.98f) * (i + 1) / k; B((a + b) / 2).Turned("cstone", foot, Quaternion.identity, new[] { a, b }, new[] { r, r }, 12, 2f, 1 / 1.7f); }
        B(h - 0.3f).Turned("cstone", foot, Quaternion.identity, new[] { h - 0.52f, h - 0.46f, h - 0.40f, h - 0.2f }, new[] { r, r * 1.14f, r * 1.05f, r * 1.42f }, 12, 1f, 0.6f); B(h - 0.1f).Tiled("cstone", foot + Vector3.up * (h - 0.1f), new Vector3(r * 3f, 0.2f, r * 3f), Quaternion.identity, 1.7f, 1.7f, true);
    }

    static void RailPaint(Vector3 c, Vector3 s)   // a stone balustrade in the rail's place
    {
        bool z = s.z > s.x; float L = z ? s.z : s.x, y0 = c.y - s.y / 2; Vector3 ax = z ? Vector3.forward : Vector3.right; int n = Mathf.Max(2, Mathf.RoundToInt(L / 0.42f)); Vector3 At(float t, float y) => new Vector3(c.x, y0 + y, c.z) + ax * (t - L / 2);
        for (int i = 0; i * 2f < L; i++) { float a = i * 2f, b = Mathf.Min(L, a + 2f); Vector3 m = At((a + b) / 2, 0); Vector3 bar(float t) => z ? new Vector3(t, 0.13f, b - a) : new Vector3(b - a, 0.13f, t); cPaint.At(m + Vector3.up).Tiled("cstone", m + Vector3.up * (s.y - 0.065f), bar(0.30f), Quaternion.identity, 1.7f, 1.7f, true); cPaint.At(m + Vector3.up * 0.1f).Tiled("cstone", m + Vector3.up * 0.065f, bar(0.26f), Quaternion.identity, 1.7f, 1.7f, true); }
        for (int i = 0; i <= n; i++) { float t = Mathf.Clamp(L * i / n, 0.13f, L - 0.13f); Vector3 p = At(t, 0); if (i % 6 == 0 || i == n) { cPaint.At(p + Vector3.up * 0.5f).Tiled("cstone", p + Vector3.up * (s.y / 2 + 0.03f), new Vector3(0.28f, s.y + 0.06f, 0.28f), Quaternion.identity, 1.7f, 1.7f); continue; } float h = s.y - 0.26f; cPaint.At(p + Vector3.up * 0.5f).Turned("cstone", p + Vector3.up * 0.13f, Quaternion.identity, new[] { 0f, h * 0.12f, h * 0.38f, h * 0.7f, h * 0.88f, h }, new[] { 0.085f, 0.055f, 0.095f, 0.05f, 0.055f, 0.085f }, 8, 0.5f, 0.6f); }
    }

    // a thing that moves, painted in its own metres: the block keeps its collider and its scale, the paint hangs under it
    static void PaintMoving(Transform t, Action<Brush, Vector3> how)
    {
        Vector3 s = t.localScale; var r = t.GetComponent<MeshRenderer>(); if (r != null) r.enabled = false; var h = new GameObject("Painted"); h.transform.SetParent(t, false); h.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z); var br = new Brush(); how(br, s); br.Hang(h.transform, 0, false);
    }
    static void DoorLeaf(Brush br, Vector3 c, Vector3 s, bool across, float u0, float u1)
    {
        Vector3 f = across ? Vector3.forward : Vector3.right; float w = across ? s.x : s.z, t = across ? s.z : s.x; br.Tiled("oak", c, s * 0.995f, Quaternion.identity, 2.6f, 0.45f, true); foreach (int k in new[] { -1, 1 }) br.Card("chapeldoor", c + f * (k * (t / 2 + 0.004f)), f * k, w, s.y, null, k > 0 ? u0 : 1 - u1, 0, k > 0 ? u1 : 1 - u0, 1);
    }

    // ---------- going over it ----------

    static void PaintOssuary()
    {
        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp && urp.maxAdditionalLightsCount < 8) { urp.maxAdditionalLightsCount = 8; EditorUtility.SetDirty(urp); }   // eight lamps to a patch of wall
        cPaint = new Patches(); cSolid = new List<Bounds>(); var kids = new List<Transform>(); for (int i = 0; i < cata.childCount; i++) kids.Add(cata.GetChild(i));
        string Mt(Transform k) { var r = k.GetComponent<MeshRenderer>(); return r != null && r.sharedMaterial != null ? r.sharedMaterial.name : ""; } bool Upright(Transform k) => (k.forward - Vector3.forward).sqrMagnitude < 1e-4f && (k.up - Vector3.up).sqrMagnitude < 1e-4f;
        foreach (var k in kids) if (k.gameObject.isStatic && Mt(k) != "" && Upright(k) && k.GetComponent<Collider>() != null && !k.name.Contains("Rail") && !k.name.Contains("Pillar") && !k.name.Contains("Balustrade") && !k.name.StartsWith("Sarcophagus", StringComparison.Ordinal)) cSolid.Add(new Bounds(k.position, k.localScale));
        void Gone(Transform k) { var r = k.GetComponent<MeshRenderer>(); if (r != null) Object.DestroyImmediate(r); var f = k.GetComponent<MeshFilter>(); if (f != null) Object.DestroyImmediate(f); }

        // the shelves the shepherds lie on are cut into the walls: every wall face learns where
        var holes = new Dictionary<Transform, (Vector3 n, List<Rect> cut)>();
        foreach (var g in cGraves) foreach (var k in kids)
            {
                if (!k.name.Contains(" Wall ") || Mathf.Abs(Vector3.Dot(k.position + g.face * (Mathf.Abs(Vector3.Dot(g.face, k.localScale)) / 2) - g.at, g.face)) > 0.06f) continue; Vector3 r = Vector3.Cross(g.face, Vector3.up), d = g.at - k.position; if (Mathf.Abs(Vector3.Dot(d, r)) > Mathf.Abs(Vector3.Dot(r, k.localScale)) / 2 || Mathf.Abs(d.y) > k.localScale.y / 2) continue;
                if (!holes.TryGetValue(k, out var o)) holes[k] = o = (g.face, new List<Rect>()); o.cut.Add(new Rect(Vector3.Dot(g.at, r) - 0.66f, g.at.y - 0.33f, 1.32f, 0.66f)); break;
            }

        var lids = kids.Where(k => k.name.StartsWith("Sarcophagus Lid", StringComparison.Ordinal)).ToList();
        foreach (var k in kids)
        {
            string mat = Mt(k), nm = k.name; if (mat == "") continue; Vector3 c = k.position, s = k.localScale;
            if (!k.gameObject.isStatic)
            {
                if (nm == "Darkness") continue;
                if (nm == "Cobweb") { PaintMoving(k, (br, z) => { br.Card("cryptweb", Vector3.zero, Vector3.left, z.z, z.y); br.Card("cryptweb", new Vector3(0.12f, 0.3f, 0.5f), new Vector3(-1f, 0, 0.15f).normalized, z.z * 0.8f, z.y * 0.8f); }); continue; }
                if (nm == "Cracked Wall") { foreach (var cr in k.GetComponentsInChildren<MeshRenderer>(true)) cr.enabled = false; PaintMoving(k, (br, z) => { br.Tiled("chimstone", Vector3.zero, z * 1.01f, Quaternion.identity, 1.3f, 3.2f); foreach (var (x, y, a, l) in new[] { (-0.5f, 0.55f, 62f, 0.9f), (-0.16f, 0.02f, 20f, 0.8f), (0.28f, 0.34f, -48f, 0.7f), (0.1f, -0.5f, 75f, 0.8f), (0.62f, -0.3f, -20f, 0.5f) }) foreach (int f in new[] { -1, 1 }) br.Card("cryptdark", new Vector3(x, y, f * (z.z / 2 + 0.008f)), new Vector3(0, 0, f), 0.045f, l, Quaternion.Euler(0, 0, a) * Vector3.up); }); continue; }
                if (nm.StartsWith("Rope", StringComparison.Ordinal)) { PaintMoving(k, (br, z) => br.Turned("sack", new Vector3(0, -z.y / 2, 0), Quaternion.identity, new[] { 0f, z.y }, new[] { 0.05f, 0.05f }, 8, 1f, 3f)); continue; }
                if (nm.Contains("Door") && mat == "Cata Dark")   // the stone doors: a slab with a cross cut in it
                { PaintMoving(k, (br, z) => { bool ac = z.x > z.z; Vector3 f = ac ? Vector3.forward : Vector3.right; float w = ac ? z.x : z.z, t = ac ? z.z : z.x; br.Tiled("cstone", Vector3.zero, z * 0.998f, Quaternion.identity, 1.7f, 1.7f, true); foreach (int e in new[] { -1, 1 }) br.Card("cryptlid", f * (e * (t / 2 + 0.006f)), f * e, w * 0.94f, z.y * 0.97f); }); continue; }
                continue;
            }
            if (nm.StartsWith("Sarcophagus Lid", StringComparison.Ordinal)) { Gone(k); continue; }
            if (nm == "Sarcophagus") { Vector3 foot = c - Vector3.up * 0.38f; var lid = lids.OrderBy(l => (l.position - c).sqrMagnitude).First(); TombPaint(cPaint.At(c), foot, k.eulerAngles.y, lid); Gone(k); continue; }
            if (nm == "Tablet") { Vector3 f = k.forward; Vector3 foot = c - Vector3.up * 0.6f; var br = cPaint.At(c); br.Tiled("cstone", foot + Vector3.up * 0.09f, new Vector3(1.1f, 0.18f, 0.42f), k.rotation, 1.7f, 1.7f); br.Tiled("cstone", foot + Vector3.up * 0.66f, new Vector3(0.88f, 1.02f, 0.2f), k.rotation, 1.7f, 1.7f); br.Card("crypttablet", foot + Vector3.up * 0.66f + f * 0.106f, f, 0.88f, 1.02f); Gone(k); continue; }
            if (nm == "Sconce") { Vector3 f = k.forward; Gone(k); var br = cPaint.At(c); br.Tiled("cryptiron", c - f * 0.02f, new Vector3(0.16f, 0.42f, 0.05f), k.rotation, 1f, 1f, true); br.Beam("cryptiron", c - f * 0.02f - Vector3.up * 0.12f, c + f * 0.2f + Vector3.up * 0.02f, 0.045f, 0.045f, Vector3.Cross(f, Vector3.up)); br.Turned("cryptiron", c + f * 0.2f, Quaternion.identity, new[] { -0.06f, 0f, 0.1f, 0.14f }, new[] { 0.03f, 0.08f, 0.13f, 0.12f }, 9, 2f); continue; }
            if (nm == "Bone" || nm == "Bone Skull") { if (nm == "Bone Skull") { var br = cPaint.At(c); Vector3 g = c - Vector3.up * 0.11f; for (int i = 0; i < 5; i++) ThighBone(br, g + new Vector3(Mathf.Sin(i * 2.4f) * 0.35f, 0.035f + i * 0.012f, Mathf.Cos(i * 1.7f) * 0.3f), i * 67f + c.x * 40f, 0.38f); Skull(br, g + new Vector3(0, 0.03f, 0.05f), c.x * 57f); Skull(br, g + new Vector3(0.34f, 0f, -0.2f), c.z * 83f, 0.11f); } Gone(k); continue; }
            if (nm == "Crook Mark") { cPaint.At(c).Tiled("gold", c, s, k.rotation, 0.4f, 0.4f); Gone(k); continue; }
            if (nm == "Carved Lamb") { var br = cPaint.At(c); Vector3 g = c - Vector3.up * 0.11f; Puff(br, "cryptbone", g + new Vector3(0, 0.12f, -0.02f), new Vector3(0.24f, 0.22f, 0.36f), Quaternion.identity, 3f); Puff(br, "cryptbone", g + new Vector3(0, 0.23f, 0.17f), new Vector3(0.13f, 0.13f, 0.17f), Quaternion.Euler(20, 0, 0), 3f); foreach (int e in new[] { -1, 1 }) Puff(br, "cryptbone", g + new Vector3(0.085f * e, 0.25f, 0.13f), new Vector3(0.09f, 0.035f, 0.05f), Quaternion.Euler(0, 0, -20 * e), 3f); Gone(k); continue; }
            if (!Upright(k)) continue;
            if (nm.StartsWith("Nave Stair", StringComparison.Ordinal) || nm.StartsWith("Niche Mark", StringComparison.Ordinal)) { Gone(k); continue; }   // (its steps are laid below)
            if (nm.Contains("Pillar")) { ColumnPaint(c - Vector3.up * s.y / 2, s.y, s.x * 0.44f); Gone(k); continue; }
            if (nm.Contains("Balustrade")) { Block9(c, s, "stone", "cstone", null, 3f, 1.7f); Block9(c + Vector3.up * (s.y / 2 + 0.05f), new Vector3(s.x + 0.14f, 0.1f, s.z + 0.02f), "cstone", "cstone", "cstone", 1.7f, 1.7f); Vector3 post = c + new Vector3(0, s.y / 2 + 0.1f, -s.z / 2 + 0.2f); Candles(post, 2, 0.07f, (int)(c.z * 3)); Gone(k); continue; }
            if (nm.Contains("Rail")) { RailPaint(c, s); Gone(k); continue; }
            if (mat == "Look Timber") { cPaint.At(c).Wood("oak", c, s, Quaternion.identity); if (nm == "Pit Ladder") { for (float y = 0.25f; y < s.y; y += 0.32f) cPaint.At(c).Wood("beam", new Vector3(c.x + 0.06f, c.y - s.y / 2 + y, c.z), new Vector3(0.09f, 0.06f, s.z), Quaternion.identity); } Gone(k); continue; }
            if (mat == "Cata Loose Stone") { cPaint.At(c).Tiled("fieldstone", c, s, Quaternion.identity, 2.4f, 2.4f); Gone(k); continue; }
            bool cut = holes.TryGetValue(k, out var cutIn); bool stairs = nm.Contains("Steps") || nm.Contains("Stair"), slab = mat == "Cata Floor" || stairs;
            if (nm.Contains("Ceiling") && nm != "Low Ceiling (crawl)") { Gone(k); continue; }   // (the vaults, below)
            if (mat == "Cata Stone" || mat == "Cata Floor" || mat == "Cata Dark")
            {
                Block9(c, s, stairs ? "cstone" : "stone", slab ? "cryptfloor" : "cstone", slab ? "cryptvault" : "stone", stairs ? 1.7f : 3f, 3f, cut ? cutIn.cut : null, cut ? cutIn.n : default); Gone(k);
            }
        }

        // ---- the graves themselves ----
        int gi = 0;
        foreach (var (at, f) in cGraves)
        {
            var br = cPaint.At(at + f * 0.2f); Vector3 r = Vector3.Cross(f, Vector3.up); Vector3 B(float x, float y, float z) => at + r * x + Vector3.up * y - f * z; const float w = 0.66f, h = 0.33f, d = 0.44f; int what = (gi * 7 + gi / 3) % 9; gi++;
            Vector2 a = new Vector2(0, 0), b = new Vector2(0, 0.22f), c = new Vector2(0.44f, 0.22f), e = new Vector2(0.44f, 0);
            br.Quad(what == 4 || what == 7 ? "cryptbones" : "cryptvault", B(-w, -h, what == 4 || what == 7 ? 0.12f : d), B(-w, h, what == 4 || what == 7 ? 0.12f : d), B(w, h, what == 4 || what == 7 ? 0.12f : d), B(w, -h, what == 4 || what == 7 ? 0.12f : d), a, what == 4 || what == 7 ? new Vector2(0, 0.33f) : b, what == 4 || what == 7 ? new Vector2(0.62f, 0.33f) : c, what == 4 || what == 7 ? new Vector2(0.62f, 0) : e, f);
            br.Quad("cryptvault", B(-w, -h, 0), B(-w, -h, d), B(w, -h, d), B(w, -h, 0), a, b, c, e, Vector3.up); br.Quad("cryptvault", B(-w, h, d), B(-w, h, 0), B(w, h, 0), B(w, h, d), a, b, c, e, Vector3.down); br.Quad("cryptvault", B(-w, -h, 0), B(-w, h, 0), B(-w, h, d), B(-w, -h, d), a, b, c, e, r); br.Quad("cryptvault", B(w, -h, d), B(w, h, d), B(w, h, 0), B(w, -h, 0), a, b, c, e, -r);
            br.Tiled("cstone", B(0, -h - 0.045f, -0.03f), new Vector3(Mathf.Abs(r.x) * 1.44f + Mathf.Abs(f.x) * 0.1f, 0.09f, Mathf.Abs(r.z) * 1.44f + Mathf.Abs(f.z) * 0.1f), Quaternion.identity, 1.7f, 1.7f, true);   // the sill
            Quaternion lie = Quaternion.LookRotation(r); float feet = what % 2 == 0 ? 1f : -1f;
            if (what == 0 || what == 2 || what == 3 || what == 6 || what == 8) { Puff(br, "cryptshroud", B(0.06f * feet, -h + 0.13f, 0.21f), new Vector3(0.34f, 0.24f, 0.86f), lie, 3.2f); Puff(br, "cryptshroud", B(-0.45f * feet, -h + 0.13f, 0.21f), new Vector3(0.2f, 0.21f, 0.24f), lie, 2.4f); Puff(br, "cryptshroud", B(0.5f * feet, -h + 0.12f, 0.21f), new Vector3(0.2f, 0.22f, 0.16f), lie, 2.6f); }
            else if (what == 1) { Candle(br, B(0.32f, -h, 0.14f), 0.045f, 0.16f); Candle(br, B(0.19f, -h, 0.2f), 0.035f, 0.09f); Skull(br, B(-0.2f, -h, 0.2f), Quaternion.LookRotation(f).eulerAngles.y, 0.12f); }
            else if (what == 5) { for (int i = 0; i < 3; i++) Skull(br, B(-0.36f + i * 0.34f, -h, 0.2f), Quaternion.LookRotation(f).eulerAngles.y + (i - 1) * 14f, 0.12f); }
        }

        // ---- the rooms: arches over the ways, a carved band, a stone foot, the vaults ----
        var shut = new HashSet<Vector3>(); foreach (var d in cata.GetComponentsInChildren<LuminarKeyDoor>(true)) shut.Add(d.transform.position);
        foreach (var s in cShells)
        {
            bool hall = s.name == "The Great Hall"; if (s.ceiling && s.name != "The Great Hall") Vaulted(s); if (hall) Vaulted(s); if (s.ceiling) { var cap = new Vector3((s.x0 + s.x1) / 2, s.y + s.h + 0.02f, (s.z0 + s.z1) / 2); Wall9("cryptvault", cap - Vector3.up * 0.05f, Vector3.down, Vector3.Cross(Vector3.down, Vector3.forward), Vector3.forward, s.x1 - s.x0, s.z1 - s.z0, 3f, null, 3f); }
            foreach (char side in "SNWE")
            {
                if (s.skip.Contains(side)) continue; bool x = side == 'S' || side == 'N'; Vector3 n = side == 'S' ? Vector3.forward : side == 'N' ? Vector3.back : side == 'W' ? Vector3.right : Vector3.left; float fix = side == 'S' ? s.z0 : side == 'N' ? s.z1 : side == 'W' ? s.x0 : s.x1, lo = x ? s.x0 : s.z0, hi = x ? s.x1 : s.z1; Vector3 On(float t, float y) => x ? new Vector3(t, y, fix) : new Vector3(fix, y, t);
                var ways = s.gaps.Where(g => g.side == side).ToList(); void Run(float y, float h, float deep, string tex, float len, float headroom) { float at = lo; foreach (var g in ways.Where(g => y + h > s.y + g.sill - 0.05f && y < s.y + g.sill + g.h + headroom).OrderBy(g => g.at)) { float m = headroom > 0 ? 0.36f : 0.3f; if (g.at - g.w / 2 - m > at) Trim(On(at, 0), On(g.at - g.w / 2 - m, 0), n, y, h, deep, tex, len); at = Mathf.Max(at, g.at + g.w / 2 + m); } if (hi > at) Trim(On(at, 0), On(hi, 0), n, y, h, deep, tex, len); }
                bool graves = cGraves.Any(g => Vector3.Dot(g.face, n) > 0.9f && Mathf.Abs(Vector3.Dot(g.at - On(0, 0), n)) < 0.2f && g.at.x > s.x0 - 0.1f && g.at.x < s.x1 + 0.1f && g.at.z > s.z0 - 0.1f && g.at.z < s.z1 + 0.1f && g.at.y > s.y && g.at.y < s.y + s.h);
                if (s.h > 2.3f && !s.name.Contains("Flooded") && !s.name.Contains("Chasm")) Run(s.y, graves ? 0.16f : 0.3f, 0.07f, "cstone", 1.7f, 0f);
                if (s.h >= 3.9f && !graves) { float y = hall ? s.y + 8.1f : s.y + s.h - (s.h >= 5.5f ? 1.6f : 1.02f); if (s.name != "The Stair Down") Run(y, hall ? 0.42f : 0.26f, 0.08f, "cryptband", hall ? 1.68f : 1.04f, 0.45f); }
                foreach (var g in ways) { if (g.w > 5f) continue; Vector3 foot = On(g.at, s.y + g.sill); if (!(s.name == "The Brothers' Rest" && side == 'W')) Archway(foot, n, g.w, g.h, 0.09f);   // (the way into the library is behind a bookcase, and says nothing of itself)
                    Vector3 back = foot - n * 0.5f; if (!Buried(back + Vector3.up * g.h * 0.5f - n * 0.15f)) { bool door = false; foreach (var d in shut) if ((d - (foot - n * 0.25f)).magnitude < 0.4f) door = true; if (!door) Archway(back, -n, g.w, g.h, 0.09f); } }
            }
        }

        // ---- the great hall ----
        foreach (float x in new[] { -9f, 9f }) Trim(new Vector3(x, 0, 0), new Vector3(x, 0, 20f), x < 0 ? Vector3.right : Vector3.left, 4.62f, 0.36f, 0.06f, "cryptband", 1.44f); foreach (float s9 in new[] { -1f, 1f }) Trim(new Vector3(s9 * 3f, 0, 20f), new Vector3(s9 * 9f, 0, 20f), Vector3.back, 4.62f, 0.36f, 0.06f, "cryptband", 1.44f); Trim(new Vector3(-3f, 0, 2.5f), new Vector3(3f, 0, 2.5f), Vector3.forward, 6.62f, 0.36f, 0.06f, "cryptband", 1.44f);
        { var br = cPaint.At(new Vector3(0, 0.1f, 5.6f)); Vector3 m = new Vector3(0, 0.012f, 5.6f); br.Card("cryptseal", m, Vector3.up, 5.2f, 5.2f, Vector3.forward); }
        foreach (float x in new[] { -3f, 3f }) foreach (float z in new[] { 0.2f, 2.2f }) { Vector3 e = new Vector3(x * 0.96f, 6.35f, 0.3f); if (z < 1f) { cPaint.At(e).Tiled("cstone", e, new Vector3(0.4f, 0.5f, 0.6f), Quaternion.identity, 1.7f, 1.7f, true); cPaint.At(e).Tiled("cstone", e + new Vector3(0, -0.4f, -0.12f), new Vector3(0.3f, 0.36f, 0.34f), Quaternion.identity, 1.7f, 1.7f, true); } }
        {   // the Good Shepherd, in glass, over the great doors, candles before him
            Vector3 g = new Vector3(0, 9.35f, 23.94f); var br = cPaint.At(g + new Vector3(0, 1f, -0.3f)); br.Tiled("cryptdark", g + new Vector3(0, 0.95f, 0.02f), new Vector3(0.98f, 2.0f, 0.02f), Quaternion.identity, 1f, 1f); br.Card("glass1", g + new Vector3(0, 0.98f, -0.01f), Vector3.back, 0.95f, 2.1f); Archway(new Vector3(0, 9.28f, 24f), Vector3.back, 1.0f, 2.1f, 0.05f, false);
            br.Tiled("cstone", g + new Vector3(0, -0.12f, -0.12f), new Vector3(1.9f, 0.16f, 0.4f), Quaternion.identity, 1.7f, 1.7f, true); foreach (float x in new[] { -0.8f, -0.66f, 0.66f, 0.8f }) Candle(br, g + new Vector3(x, -0.04f, -0.16f), 0.04f, 0.16f + Mathf.Abs(x) * 0.12f);
            var li = new GameObject("Light of the Shepherd").AddComponent<Light>(); li.transform.SetParent(cata, false); li.transform.position = g + new Vector3(0, 0.7f, -1.5f); li.type = LightType.Point; li.range = 12f; li.intensity = 4.5f; li.color = new Color(1f, 0.86f, 0.62f); li.shadows = LightShadows.None;
        }
        foreach (float z in new[] { 7.4f, 15f })   // two rings of candles hung over the hall
        {
            Vector3 c = new Vector3(0, 7.7f, z); var br = cPaint.At(c); const int N = 16; const float R0 = 1.35f; for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N, b = (i + 1) * Mathf.PI * 2 / N; Vector3 p = c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * R0, q = c + new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b)) * R0; br.Beam("cryptiron", p, q, 0.05f, 0.12f, Vector3.Cross(q - p, Vector3.up).normalized); if (i % 2 == 0) { br.Turned("cryptiron", p, Quaternion.identity, new[] { 0.03f, 0.07f }, new[] { 0.03f, 0.08f }, 7, 1f); Candle(br, p + Vector3.up * 0.07f, 0.036f, 0.17f); } if (i % 4 == 0) br.Beam("cryptiron", p, c + Vector3.up * 1.7f, 0.022f, 0.022f, Vector3.Cross(p - c, Vector3.up).normalized); }
            br.Beam("cryptiron", c + Vector3.up * 1.7f, c + Vector3.up * 4.1f, 0.035f, 0.035f, Vector3.forward); var li = new GameObject("Candle Ring Light").AddComponent<Light>(); li.transform.SetParent(cata, false); li.transform.position = c + Vector3.up * 0.1f; li.type = LightType.Point; li.range = 15f; li.intensity = 6f; li.color = new Color(1f, 0.78f, 0.5f); li.shadows = LightShadows.None;
        }
        foreach (float x in new[] { -9.02f, 9.02f }) foreach (float z in new[] { 7f, 13f }) { Vector3 p = new Vector3(x + (x < 0 ? 0.09f : -0.09f), 3.55f, z); cPaint.At(p).Card("banner", p, x < 0 ? Vector3.right : Vector3.left, 1.15f, 2.1f); cPaint.At(p).Card("banner", p, x < 0 ? Vector3.left : Vector3.right, 1.15f, 2.1f); }   // the shepherds' banners, down from the galleries
        // ---- candles where the brothers left them ----
        int cs = 3; foreach (var (x, y, z, n) in new[] { (-11.2f, 0f, 10f, 5), (-10.1f, 0f, 13.2f, 4), (11.3f, 0f, 9.4f, 5), (-3.9f, 0f, 9.3f, 6), (3.9f, 0f, 9.3f, 6), (-2.6f, 0f, 23.4f, 4), (2.6f, 0f, 23.4f, 4), (-2.7f, 5f, 23.5f, 7), (2.7f, 5f, 23.5f, 7), (-4.9f, 0f, 1.2f, 4), (-37.2f, 0f, 6.6f, 4), (-25.4f, 5f, 15.3f, 4), (-25.4f, 5f, 22.9f, 4), (-17.6f, 5f, 23.5f, 4), (-14.4f, 5f, 23.5f, 4), (30.2f, 0f, 2.6f, 4), (13.1f, 5f, 28.8f, 5), (27.4f, 7f, 28.9f, 6), (3.72f, 6.66f, 28.35f, 4), (3.74f, 6.66f, 29.7f, 3), (-12.9f, -6f, 64.6f, 6), (-7.1f, -6f, 64.6f, 6), (-11.6f, -6f, 69.3f, 7), (-8.4f, -6f, 69.3f, 7), (-15.3f, -6f, 59.4f, 4), (13.6f, -4f, 49f, 3), (1.1f, -2f, 37f, 3) }) Candles(new Vector3(x, y, z), n, 0.24f, cs++);
        foreach (var (x, y, z, w, yaw) in new[] { (-11.98f, 11.0f, 0.6f, 1.6f, 0), (11.6f, 3.9f, 0.05f, 1.3f, 0), (-29.4f, 3.3f, 9.05f, 1.2f, 0), (-40.2f, 3.2f, 19.95f, 1.5f, 180), (41.5f, 3.1f, 21.95f, 1.6f, 180), (13f, 10.2f, 29.95f, 1.8f, 180), (-15.6f, 1.2f, 59.95f, 1.6f, 180) }) { Vector3 p = new Vector3(x, y, z); cPaint.At(p).Card("cryptweb", p + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, 0.05f), Quaternion.Euler(0, yaw + 20, 0) * Vector3.forward, w, w, Quaternion.Euler(0, 0, 30) * Vector3.up); }
        // ---- walls of bones, in the deep places ----
        foreach (var (a, b, n, y, h) in new[] { (new Vector3(-16f, 0, 44.6f), new Vector3(-16f, 0, 59.4f), Vector3.right, -5.6f, 1.5f), (new Vector3(-15.4f, 0, 44f), new Vector3(-5f, 0, 44f), Vector3.forward, -5.6f, 1.5f), (new Vector3(-3.6f, 0, 55f), new Vector3(3.8f, 0, 55f), Vector3.back, -5.4f, 1.5f), (new Vector3(12.5f, 0, 14f), new Vector3(27.8f, 0, 14f), Vector3.back, 1.2f, 1.5f), (new Vector3(13f, 0, 10f), new Vector3(27.6f, 0, 10f), Vector3.forward, 1.2f, 1.5f), (new Vector3(-40.5f, 0, 4.6f), new Vector3(-40.5f, 0, 19.4f), Vector3.right, 1.2f, 1.5f) })
        { Vector3 along = (b - a).normalized; float L = (b - a).magnitude; int k = Mathf.CeilToInt(L / 1.5f); for (int i = 0; i < k; i++) { Vector3 p = a + along * (L * i / k), q = a + along * (L * (i + 1) / k); Vector3 r = Vector3.Cross(n, Vector3.up); if (Vector3.Dot(q - p, r) < 0) { var t = p; p = q; q = t; } float u0 = Vector3.Dot(p, r) / 1.6f, u1 = Vector3.Dot(q, r) / 1.6f; Vector3 o = n * 0.05f, lo = Vector3.up * y, hi = Vector3.up * (y + h); cPaint.At((p + q) / 2 + lo + n * 0.2f).Quad("cryptbones", p + lo + o, p + hi + o, q + hi + o, q + lo + o, new Vector2(u0, 0), new Vector2(u0, h / 1.6f), new Vector2(u1, h / 1.6f), new Vector2(u1, 0), n); } Trim(a, b, n, y - 0.14f, 0.14f, 0.1f, "cstone", 1.7f); Trim(a, b, n, y + h, 0.2f, 0.1f, "cryptband", 0.8f); }
        // ---- the niches in the Shepherds' Rest: each a little shrine, hung with the colour of what belongs there ----
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = new Vector3(-26f, 5.94f, 16.5f + i * 2.5f); Archway(p, Vector3.right, 0.72f, 1.25f, 0.02f, false); var br = cPaint.At(p + Vector3.right * 0.3f); br.Tiled("cryptvault", p + new Vector3(0.012f, 0.42f, 0), new Vector3(0.02f, 0.8f, 0.7f), Quaternion.identity, 2.2f, 2.2f); br.Tiled("cstone", p + new Vector3(0.2f, 0.06f, 0), new Vector3(0.42f, 0.13f, 0.95f), Quaternion.identity, 1.7f, 1.7f, true); foreach (float z in new[] { -0.62f, 0.62f }) { br.Tiled("cstone", p + new Vector3(0.12f, -0.02f, z), new Vector3(0.24f, 0.1f, 0.24f), Quaternion.identity, 1.7f, 1.7f, true); }
        }

        // ---- the stair to the nave, going up out of sight, with the chapel's cold light on it ----
        for (int i = 0; i < 13; i++) { float h = i * 0.25f + 0.25f; Vector3 c = new Vector3(0, 5f + h / 2, 32.19f + i * 0.28f); cPaint.At(c).Tiled("cstone", c, new Vector3(2f, h, 0.28f), Quaternion.identity, 1.7f, 1.7f); cPaint.At(c).Tiled("cryptfloor", c + Vector3.up * (h / 2), new Vector3(2f, 0.03f, 0.31f), Quaternion.identity, 3f, 3f); }
        foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { Vector3 c = new Vector3(e * 1.1f, 7.7f, 33.05f + i * 1.1f); cPaint.At(c).Tiled("stone", c, new Vector3(0.2f, 5.6f, 1.1f), Quaternion.identity, 3f, 3f); } { Vector3 c = new Vector3(0, 8.4f, 36f); cPaint.At(c).Tiled("stone", c, new Vector3(2.2f, 5f, 0.2f), Quaternion.identity, 3f, 3f); cPaint.At(c).Tiled("cryptvault", new Vector3(0, 10.4f, 34.2f), new Vector3(2.2f, 0.2f, 3.6f), Quaternion.identity, 3f, 3f, true); }
        { var li = new GameObject("Light from the Nave").AddComponent<Light>(); li.transform.SetParent(cata, false); li.transform.position = new Vector3(0, 9.4f, 34.2f); li.type = LightType.Point; li.range = 8f; li.intensity = 5f; li.color = new Color(0.72f, 0.80f, 1f); li.shadows = LightShadows.None; }
        // ---- the light: the fires reach further on pale stone, the dark between them is brown and not black, and the thickest clusters of candles give a glow of their own ----
        RenderSettings.ambientLight = new Color(0.21f, 0.185f, 0.18f); RenderSettings.fogDensity = 0.014f; RenderSettings.fogColor = new Color(0.055f, 0.042f, 0.035f);
        foreach (var li in cata.GetComponentsInChildren<Light>(true)) if (li.name == "Fire Light") { li.intensity = 3.6f; li.range = 11.5f; li.color = new Color(1f, 0.72f, 0.42f); } else if (li.name == "Hall Glow") { li.intensity = 5f; li.range = 30f; li.color = new Color(1f, 0.86f, 0.68f); }
        foreach (var (x, y, z) in new[] { (-3.9f, 0.7f, 8.9f), (3.9f, 0.7f, 8.9f), (0f, 5.8f, 22.6f), (-21f, 1.6f, 12f), (-28f, 1.6f, 12f), (-37f, 1.8f, 8f), (-33.6f, 1.7f, 21.6f), (-36.5f, 2f, 15f), (-19.5f, 7.2f, 18.6f), (-17f, 7.6f, 7f), (-23.5f, 7.6f, 7f), (15f, 7.2f, 26.5f), (15f, 7.4f, 17f), (26f, 8.8f, 27f), (20f, 7.0f, 22f), (22.5f, 7.4f, 17f), (32f, 2.6f, 5f), (37.5f, 2.4f, 17f), (-10f, -4.2f, 67.4f), (-10.2f, -3.2f, 52f), (35f, 2.6f, 12f), (23.5f, 2.2f, 12f) })
        { var li = new GameObject("Candle Glow").AddComponent<Light>(); li.transform.SetParent(cata, false); li.transform.position = new Vector3(x, y, z); li.type = LightType.Point; li.range = 9f; li.intensity = 3.2f; li.color = new Color(1f, 0.80f, 0.54f); li.shadows = LightShadows.None; }
        PaintBrothersRest(); PaintCopying(); PaintFold();
        cPaint.Hang(new GameObject("The Ossuary, painted").transform); var painted = GameObject.Find("The Ossuary, painted"); if (painted != null) painted.transform.SetParent(cata, true); PaintOssuaryThings();
        Debug.Log("Luminar: painted the Ossuary of the Shepherds.");
    }

    // the fires, chests, doors, pots and the rest that move or are used
    static void PaintOssuaryThings()
    {
        void Blank(Transform t) { foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterial == null || !r.sharedMaterial.name.StartsWith("Valley ", StringComparison.Ordinal)) r.enabled = false; }
        var every = new List<Transform>(); void Walk(Transform t) { every.Add(t); for (int i = 0; i < t.childCount; i++) Walk(t.GetChild(i)); } Walk(cata);
        foreach (var t in every) if (t.name == "Flame")
            { var core = t.Find("Fire"); float s = core != null ? core.localScale.x : 0.12f; Blank(t); Vector3 k = Vector3.zero; if (t.parent == cata) foreach (var u in every) if (u.name == "Sconce" && (u.position + Vector3.up * 0.25f - t.position).sqrMagnitude < 0.01f) k = u.forward * 0.2f; var br = new Brush(); FlameCard(br, new Vector3(0, -s * 1.2f, 0) + k, s * 3.6f); br.Hang(t, 0, false); }
        foreach (var c in cata.GetComponentsInChildren<LuminarChest>(true))
        {
            Blank(c.transform); bool great = c.contents == LuminarChest.Contents.BossKey; const float w = 0.96f, d = 0.64f, b = 0.54f; var br = new Brush(); br.Tiled("oak", new Vector3(0, b / 2, 0), new Vector3(w * 0.97f, b, d * 0.95f), Quaternion.identity, 2.6f, 0.45f);
            foreach (int s in new[] { -1, 1 }) { br.Card("chestfront", new Vector3(0, b / 2, s * d * 0.485f), new Vector3(0, 0, s), w * 0.985f, b); br.Card("chestside", new Vector3(s * w * 0.493f, b / 2, 0), new Vector3(s, 0, 0), d, b, null, 0, 0, 1, 0.62f); if (great) foreach (float x in new[] { -0.32f, 0.32f }) br.Tiled("gold", new Vector3(x, b / 2, s * d * 0.49f), new Vector3(0.07f, b, 0.03f), Quaternion.identity, 0.4f, 0.4f); }
            br.Hang(c.transform, 0, false); if (c.lid == null) continue; var lb = new Brush(); const int N = 13; const float lh = 0.3f; var pt = new Vector3[N * 2]; var nn = new Vector3[N * 2]; var uv = new Vector2[N * 2]; for (int j = 0; j < N; j++) { float a = Mathf.PI * j / (N - 1), cs = Mathf.Cos(a), sn = Mathf.Sin(a); for (int i = 0; i < 2; i++) { int k = j * 2 + i; pt[k] = new Vector3((i == 0 ? 0.495f : -0.495f) * w, sn * lh, 0.3f + cs * d * 0.49f); nn[k] = new Vector3(0, sn, cs).normalized; uv[k] = new Vector2(i, 1 - Mathf.Abs(cs) * 0.98f); } } lb.Round("chestlid", pt, nn, uv, 2);
            foreach (int s in new[] { -1, 1 }) lb.Card("chestside", new Vector3(s * w * 0.493f, lh / 2, 0.3f), new Vector3(s, 0, 0), d, lh, null, 0, 0.62f, 1, 1); lb.Quad("oak", new Vector3(-w / 2, 0.004f, 0), new Vector3(-w / 2, 0.004f, 0.6f), new Vector3(w / 2, 0.004f, 0.6f), new Vector3(w / 2, 0.004f, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(0.4f, 1), new Vector2(0.4f, 0), Vector3.down); if (great) GoldCross(lb, new Vector3(0, lh * 0.62f, 0.3f + d * 0.42f), 0.2f, Quaternion.identity); lb.Hang(c.lid, 0, false);
        }
        foreach (var d in cata.GetComponentsInChildren<LuminarKeyDoor>(true))   // two leaves that swing in, away from him, where the slab sank into the floor (the great doors came to rest across the doorway below)
        {
            var slab = d.slide; if (slab == null) continue; Vector3 s = slab.localScale, foot = slab.position - Vector3.up * s.y / 2; bool ac = s.x > s.z; float w = ac ? s.x : s.z, t = 0.14f; Vector3 r = ac ? Vector3.right : Vector3.forward; Vector3 from = Vector3.zero; foreach (var p in d.GetComponentsInChildren<LuminarUsePoint>(true)) from = p.transform.position - foot; from.y = 0; Vector3 inward = -(ac ? new Vector3(0, 0, from.z) : new Vector3(from.x, 0, 0)).normalized;
            Object.DestroyImmediate(slab.gameObject); var leaves = new Transform[2]; d.slide = null;
            for (int k = 0; k < 2; k++)
            {
                float e = k == 0 ? -1f : 1f; var hinge = new GameObject("Leaf").transform; hinge.SetParent(d.transform, false); hinge.position = foot + r * (e * w / 2); var leaf = Solid(d.boss ? "Great Door" : "Iron-bound Door", hinge, foot + r * (e * w / 4) + Vector3.up * s.y / 2, new Vector3(ac ? w / 2 : t, s.y, ac ? t : w / 2), Quaternion.identity, cWood, cWall); leaf.isStatic = false; leaves[k] = hinge;
                PaintMoving(leaf.transform, (br, z) => { bool right = e > 0; Vector3 seen = Vector3.Cross(ac ? Vector3.forward : Vector3.right, Vector3.up); bool flip = Vector3.Dot(seen, r) < 0; DoorLeaf(br, Vector3.zero, z, ac, right != flip ? 0.5f : 0f, right != flip ? 1f : 0.5f); });
            }
            d.leaves = leaves; float way = Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, -r * -1f), inward)); d.swing = 98f * way;
            var plate = new GameObject("Lock"); plate.transform.SetParent(leaves[0], false); plate.transform.position = foot + Vector3.up * 1.25f - inward * (t / 2 + 0.02f) - r * 0.11f; var pb = new Brush(); if (d.boss) GoldCross(pb, new Vector3(0, -0.24f, 0), 0.6f, Quaternion.LookRotation(-inward)); else { pb.Tiled("cryptiron", Vector3.zero, new Vector3(ac ? 0.16f : 0.04f, 0.26f, ac ? 0.04f : 0.16f), Quaternion.identity, 0.6f, 0.6f, true); } pb.Hang(plate.transform, 0, false);
        }
        foreach (var it in cata.GetComponentsInChildren<LuminarCarryable>(true))
        {
            var t = it.transform; Vector3 s = t.localScale; if (it.kind == "torch") { var fl = t.Find("Flame"); foreach (var n in new[] { "Body", "Part" }) { var p = t.Find(n); if (p != null) { var pr = p.GetComponent<MeshRenderer>(); if (pr != null) pr.enabled = false; } } var tb = new Brush(); tb.Turned("bark", new Vector3(0, -0.35f, 0), Quaternion.identity, new[] { 0f, 0.66f }, new[] { 0.028f, 0.04f }, 8, 1f, 1f); tb.Turned("sack", new Vector3(0, 0.29f, 0), Quaternion.identity, new[] { 0f, 0.03f, 0.13f, 0.17f }, new[] { 0.045f, 0.07f, 0.066f, 0.03f }, 8, 1f, 2f); tb.Hang(t, 0, false); continue; }
            Blank(t); var h = new GameObject("Painted").transform; h.SetParent(t, false); h.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z); var br = new Brush();
            if (it.heavy) foreach (Vector3 w in Brush.Ways) br.Card("crate", w * 0.375f, w, 0.75f, 0.75f, w.y != 0 ? Vector3.forward : Vector3.up);
            else if (it.kind == "skull") Skull(br, new Vector3(0, -0.13f, 0), 0, 0.14f);
            else if (it.kind.StartsWith("cross-", StringComparison.Ordinal))
            {   // enamel in a gold edge, and big enough to know by its colour across a dark room
                string col = it.kind.Substring(6); string tex = col == "red" ? "cryptred" : col == "blue" ? "cryptblue" : "gold"; foreach (var (c, z) in new[] { (new Vector3(0, 0, 0), new Vector3(0.1f, 0.46f, 0.05f)), (new Vector3(0, 0.08f, 0), new Vector3(0.34f, 0.1f, 0.05f)) }) { br.Tiled("gold", c, z, Quaternion.identity, 0.5f, 0.5f, true); br.Tiled(tex, c, new Vector3(z.x - 0.035f, z.y - 0.035f, 0.068f), Quaternion.identity, 0.5f, 0.5f, true); }
            }
            else br.Turned("pot", new Vector3(0, -0.25f, 0), Quaternion.identity, new[] { 0f, 0.02f, 0.12f, 0.27f, 0.38f, 0.44f, 0.5f, 0.52f }, new[] { 0.10f, 0.13f, 0.20f, 0.215f, 0.15f, 0.10f, 0.125f, 0.10f }, 12, 2f, 0f, true);
            br.Hang(h, 0, false);
        }
        foreach (var bz in cata.GetComponentsInChildren<LuminarBrazier>(true)) { foreach (var n in new[] { "Brazier Stand", "Brazier Bowl", "Brazier Coals" }) { var p = bz.transform.Find(n); if (p != null) { var pr = p.GetComponent<MeshRenderer>(); if (pr != null) pr.enabled = false; } } var br = new Brush(); br.Turned("cryptiron", Vector3.zero, Quaternion.identity, new[] { 0.78f, 0.82f, 0.9f, 1.04f, 1.1f, 1.12f, 1.06f }, new[] { 0.05f, 0.16f, 0.27f, 0.36f, 0.38f, 0.34f, 0.30f }, 14, 3f); br.Disc("cryptdark", new Vector3(0, 1.07f, 0), Vector3.up, Vector3.forward, 0.32f, 12, new Vector2(0.5f, 0.5f), new Vector2(0.1f, 0.1f)); for (int i = 0; i < 3; i++) { Vector3 o = Quaternion.Euler(0, i * 120 + 30, 0) * Vector3.forward; br.Beam("cryptiron", o * 0.34f, o * 0.1f + Vector3.up * 0.86f, 0.05f, 0.05f, Vector3.Cross(o, Vector3.up)); } br.Turned("cryptiron", Vector3.zero, Quaternion.identity, new[] { 0.4f, 0.44f }, new[] { 0.2f, 0.2f }, 12, 2f); br.Hang(bz.transform, 0, false); }
        // the three niches: a cloth of the right colour under each, and a candle that lights when it's right
        var sockets = cata.GetComponentsInChildren<LuminarSocket>(true).Where(s => s.wants == "skull" || s.wants.StartsWith("cross-", StringComparison.Ordinal)).ToList();
        foreach (var s in sockets)
        {
            string tex = s.wants == "skull" ? "cryptshroud" : s.wants == "cross-red" ? "cryptred" : "cryptblue"; Vector3 p = new Vector3(-26f, 5.94f, s.transform.position.z); var hang = new GameObject("Niche cloth"); hang.transform.SetParent(cata, false); hang.transform.position = p; var br = new Brush(); br.Tiled(tex, new Vector3(0.412f, -0.3f, 0), new Vector3(0.012f, 0.62f, 0.7f), Quaternion.identity, 1.2f, 1.2f, true); br.Tiled(tex, new Vector3(0.21f, 0.128f, 0), new Vector3(0.41f, 0.012f, 0.7f), Quaternion.identity, 1.2f, 1.2f); br.Tiled("gold", new Vector3(0.42f, -0.62f, 0), new Vector3(0.012f, 0.05f, 0.72f), Quaternion.identity, 0.5f, 0.5f, true); if (s.wants == "skull") Skull(br, new Vector3(0.425f, -0.4f, 0), 90f, 0.07f); else foreach (var (c, z) in new[] { (new Vector3(0.422f, -0.3f, 0), new Vector3(0.012f, 0.36f, 0.07f)), (new Vector3(0.422f, -0.23f, 0), new Vector3(0.012f, 0.07f, 0.24f)) }) br.Tiled("gold", c, z, Quaternion.identity, 0.5f, 0.5f); br.Hang(hang.transform, 0);
            var lit = new GameObject("Niche candles"); lit.transform.SetParent(cata, false); lit.transform.position = p; var cb = new Brush(); foreach (float z in new[] { -0.62f, 0.62f }) FlameCard(cb, new Vector3(0.12f, 0.205f, z), 0.16f); cb.Hang(lit.transform, 0, false); var li = new GameObject("Light").AddComponent<Light>(); li.transform.SetParent(lit.transform, false); li.transform.localPosition = new Vector3(0.6f, 0.5f, 0); li.type = LightType.Point; li.range = 3f; li.intensity = 1f; li.color = new Color(1f, 0.82f, 0.5f); li.shadows = LightShadows.None;
            var wax = new Brush(); foreach (float z in new[] { -0.62f, 0.62f }) wax.Turned("candle", new Vector3(0.12f, 0.03f, z), Quaternion.identity, new[] { 0f, 0.16f, 0.175f }, new[] { 0.055f, 0.05f, 0.035f }, 9, 1f); wax.Hang(hang.transform, 0); s.showWhenRight = (s.showWhenRight ?? new GameObject[0]).Concat(new[] { lit }).ToArray(); lit.SetActive(false);
        }
    }
}
