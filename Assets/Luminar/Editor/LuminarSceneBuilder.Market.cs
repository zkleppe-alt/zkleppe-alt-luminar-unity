using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// The market and the square, painted: the stalls and what's sold on them, the lamp posts, the benches, the signpost, the pedlar's cart.
// Every ware is a solid thing (a wheel of cheese is a wheel, a pot is turned) wearing the paint taken off the artist's picture of it (Art/Valley/goods.jpg: four by four).
public static partial class LuminarSceneBuilder
{
    // which square of goods.jpg holds what
    const int gApple = 0, gLoaf = 1, gRound = 2, gRind = 3, gCheese = 4, gHoles = 5, gHoney = 6, gWicker = 7, gStave = 8, gPotRed = 9, gPotBlue = 10, gPotGreen = 11, gJug = 12, gBlue = 13, gRed = 14, gCream = 15;
    static Vector2 GoodsAt(int cell, float x, float y) => new Vector2((cell % 4 + 0.025f + 0.95f * Mathf.Clamp01(x)) / 4f, 1f - (cell / 4 + 1 - 0.025f - 0.95f * Mathf.Clamp01(y)) / 4f);

    // a thing turned on a lathe, its paint run round it and back again so there's no seam; 'length': the paint's own left and right run along it instead (a bolt of cloth)
    static void Ware(Brush br, int cell, Vector3 at, Quaternion q, float[] y, float[] r, int sides = 10, float times = 4f, bool length = false, float v0 = 0f, float v1 = 1f)
    {
        int A = sides + 1; var p = new Vector3[A * y.Length]; var n = new Vector3[p.Length]; var uv = new Vector2[p.Length];
        for (int j = 0; j < y.Length; j++) for (int i = 0; i < A; i++)
            {
                float a = -i * Mathf.PI * 2 / sides, f = Mathf.PingPong(i * times / sides, 1f), g = Mathf.Lerp(v0, v1, (y[j] - y[0]) / (y[y.Length - 1] - y[0])); Vector3 o = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); int k = j * A + i, j0 = Mathf.Max(0, j - 1), j1 = Mathf.Min(y.Length - 1, j + 1);
                p[k] = at + q * (o * r[j] + Vector3.up * y[j]); n[k] = q * (o * (y[j1] - y[j0]) - Vector3.up * (r[j1] - r[j0])).normalized; uv[k] = length ? GoodsAt(cell, g, 0.36f + 0.28f * f) : GoodsAt(cell, f, g);
            }
        br.Round("goods", p, n, uv, A);
    }
    // a rounded top, seen from above in its picture: a cake, a loaf. soft: 2 is a ball, 8 a drum
    static void Dome(Brush br, int cell, Vector3 at, Quaternion q, Vector3 s, float soft)
    {
        const int A = 11; float[] rs = { 1f, 0.94f, 0.78f, 0.45f, 0.001f }; var p = new Vector3[A * rs.Length]; var n = new Vector3[p.Length]; var uv = new Vector2[p.Length];
        for (int j = 0; j < rs.Length; j++) for (int i = 0; i < A; i++)
            {
                float a = -i * Mathf.PI * 2 / (A - 1), r = rs[j], w = Mathf.Pow(r, soft); Vector3 o = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); int k = j * A + i;
                p[k] = at + q * new Vector3(o.x * r * s.x / 2, Mathf.Sqrt(Mathf.Max(0f, 1 - w)) * s.y, o.z * r * s.z / 2); n[k] = q * (o * (w * 1.3f) + Vector3.up * (1.05f - w)).normalized; uv[k] = GoodsAt(cell, 0.5f + o.x * r * 0.49f, 0.5f + o.z * r * 0.49f);
            }
        br.Round("goods", p, n, uv, A);
    }
    static void GoodsDisc(Brush br, int cell, Vector3 at, Vector3 face, Vector3 up, float r, float part = 1f) { Vector2 m = GoodsAt(cell, 0.5f, 0.5f); br.Disc("goods", at, face, up, r, 14, m, new Vector2(0.115f, 0.115f) * part); }
    static void Ball(Brush br, int cell, Vector3 at, float r) => Ware(br, cell, at, Quaternion.Euler(0, br.Rnd() * 360, 0), new[] { -r * 0.92f, -r * 0.55f, r * 0.05f, r * 0.62f, r * 0.9f, r * 0.8f }, new[] { r * 0.3f, r * 0.86f, r, r * 0.76f, r * 0.34f, 0.004f }, 8, 4f);
    // a pot: heights and widths read off his picture, from the foot up
    static void Pot(Brush br, int cell, Vector3 at, float h, bool handles)
    {
        float[] y, r; switch (cell)
        {
            case gPotRed: y = new[] { 0f, 0.29f, 0.48f, 0.68f, 0.845f, 0.92f, 1f, 0.97f }; r = new[] { 0.20f, 0.32f, 0.36f, 0.28f, 0.13f, 0.15f, 0.155f, 0.10f }; break;
            case gPotBlue: y = new[] { 0f, 0.28f, 0.50f, 0.70f, 0.83f, 0.93f, 1f, 0.95f }; r = new[] { 0.27f, 0.43f, 0.47f, 0.38f, 0.23f, 0.27f, 0.27f, 0.18f }; break;
            case gPotGreen: y = new[] { 0f, 0.28f, 0.52f, 0.68f, 0.86f, 0.95f, 1f, 0.97f }; r = new[] { 0.14f, 0.24f, 0.26f, 0.21f, 0.093f, 0.12f, 0.13f, 0.08f }; break;
            default: y = new[] { 0f, 0.25f, 0.47f, 0.70f, 0.86f, 0.95f, 1f, 0.96f }; r = new[] { 0.20f, 0.30f, 0.337f, 0.25f, 0.157f, 0.18f, 0.20f, 0.13f }; break;
        }
        for (int i = 0; i < y.Length; i++) { y[i] *= h; r[i] *= h; }
        Quaternion q = Quaternion.Euler(0, br.Rnd() * 360, 0); Ware(br, cell, at, q, y, r, 12, 4f); GoodsDisc(br, cell, at + Vector3.up * (h * 0.9f), Vector3.up, Vector3.forward, h * 0.12f, 0.02f);
        if (handles) foreach (int e in new[] { -1, 1 }) { if (cell == gJug && e < 0) continue; Vector3 o = q * Vector3.right * e; Hoop(br, "pot", at + o * (h * 0.14f) + Vector3.up * (h * 0.77f), o, Vector3.up, h * 0.16f, h * 0.032f, 6); }
    }
    // half a ring from 'up' round by 'way' to down (or, for a basket, over the top)
    static void Hoop(Brush br, string tex, Vector3 c, Vector3 way, Vector3 up, float r, float thick, int steps)
    {
        Vector3 side = Vector3.Cross(way, up).normalized; for (int i = 0; i < steps; i++) { float a = Mathf.PI * i / steps, b = Mathf.PI * (i + 1) / steps; Vector3 p = c + (up * Mathf.Cos(a) + way * Mathf.Sin(a)) * r, d = c + (up * Mathf.Cos(b) + way * Mathf.Sin(b)) * r; br.Beam(tex, p, d + (d - p) * 0.12f, thick, thick, side); }
    }
    static void Wheel(Brush br, Vector3 at, float r, float h) { Quaternion q = Quaternion.Euler(0, br.Rnd() * 360, 0); Ware(br, gRind, at, q, new[] { 0f, h * 0.18f, h * 0.5f, h * 0.85f, h }, new[] { r * 0.93f, r, r * 1.02f, r, r * 0.92f }, 16, 4f); GoodsDisc(br, gCheese, at + Vector3.up * h, Vector3.up, q * Vector3.forward, r * 0.925f); }
    static void Wedge(Brush br, Vector3 at, float yaw, float r, float h)
    {   // a cut of it: two holed faces, the rind behind
        Quaternion q = Quaternion.Euler(0, yaw, 0); Vector3 t = at + q * new Vector3(0, 0, r * 0.55f); Vector3 a = at + q * new Vector3(-r * 0.42f, 0, -r * 0.4f), b = at + q * new Vector3(r * 0.42f, 0, -r * 0.4f), u = Vector3.up * h;
        void Face(int cell, Vector3 l, Vector3 m) => br.Quad("goods", l, l + u, m + u, m, GoodsAt(cell, 0, 0), GoodsAt(cell, 0, 1), GoodsAt(cell, 1, 1), GoodsAt(cell, 1, 0), Vector3.Cross(u, m - l).normalized);
        Vector3 mid = (a + b + t) / 3; void Out(int cell, Vector3 l, Vector3 m) { Vector3 n = Vector3.Cross(u, m - l); if (Vector3.Dot(n, (l + m) / 2 - mid) > 0) Face(cell, l, m); else Face(cell, m, l); } Out(gHoles, t, a); Out(gHoles, b, t); Out(gRind, a, b);
        br.Quad("goods", a + u, t + u, t + u, b + u, GoodsAt(gCheese, 0, 0), GoodsAt(gCheese, 0.5f, 1), GoodsAt(gCheese, 0.5f, 1), GoodsAt(gCheese, 1, 0), Vector3.up);
    }
    // a box with his picture on its sides, open at the top or with a lid; what's in it stands at the returned height
    static void PaintBox(Brush br, string tex, Vector3 foot, Quaternion q, Vector3 s, string floor = "planks", float full = 0.8f, float endsTo = 1f)
    {
        foreach (var w in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left }) { bool end = w.x != 0; br.Card(tex, foot + q * (Vector3.Scale(w, s) / 2) + Vector3.up * (s.y / 2), q * w, end ? s.z : s.x, s.y, null, 0, 0, end ? endsTo : 1, 1); float t = 0.035f; br.Wood("board", foot + q * (Vector3.Scale(w, s - new Vector3(t, 0, t)) / 2) + Vector3.up * (s.y - 0.02f), end ? new Vector3(t, 0.045f, s.z) : new Vector3(s.x, 0.045f, t), q); }
        br.Tiled(floor, foot + Vector3.up * (s.y * full / 2), new Vector3(s.x - 0.05f, s.y * full, s.z - 0.05f), q, 1.6f, 1.6f);
    }
    static void PaintBasket(Brush br, int cell, Vector3 at, float r, float h, int hoop)
    {   // hoop 1: a handle over the top; 2: two rope ears
        Quaternion q = Quaternion.Euler(0, 12, 0); Ware(br, cell, at, q, new[] { 0f, h * 0.45f, h }, new[] { r * 0.76f, r * 0.91f, r }, 14, 4f); Ware(br, cell, at + Vector3.up * h, Quaternion.identity, new[] { -0.02f, 0.012f, 0.03f, 0.012f }, new[] { r, r * 1.05f, r, r * 0.9f }, 14, 6f, false, 0.6f, 0.9f); br.Disc("board", at + Vector3.up * (h * 0.78f), Vector3.up, Vector3.forward, r * 0.95f, 14, new Vector2(0.4f, 0.4f), new Vector2(0.2f, 0.2f));
        if (hoop == 1) for (int i = 0; i < 8; i++) { float a = Mathf.PI * i / 8, b = Mathf.PI * (i + 1.1f) / 8; Vector3 P(float t) => at + Vector3.up * h + new Vector3(Mathf.Cos(t) * r * 0.97f, Mathf.Sin(t) * r * 1.35f, 0); br.Beam("board", P(a), P(b), 0.035f, 0.035f, Vector3.forward); }
        if (hoop == 2) foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { float a = Mathf.PI * i / 5, b = Mathf.PI * (i + 1.1f) / 5; Vector3 P(float t) => at + Vector3.up * (h * 0.95f) + new Vector3(e * r, Mathf.Sin(t) * r * 0.5f, Mathf.Cos(t) * r * 0.32f); br.Beam("board", P(a), P(b), 0.035f, 0.035f, Vector3.right); }
    }
    static void LoafAt(Brush br, Vector3 at, float yaw, float tilt, float len) => Dome(br, br.Rnd() < 0.6f ? gLoaf : gRound, at, Quaternion.Euler(tilt, yaw, 0), new Vector3(len, len * 0.36f, len * 0.56f), 2.4f);
    static void BreadBasket(Brush br, Vector3 at, float r) { PaintBasket(br, gWicker, at, r, r * 1.05f, 2); Vector3 t = at + Vector3.up * (r * 0.86f); for (int i = 0; i < 5; i++) { float a = i * 72; LoafAt(br, t + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, r * 0.45f), a + 90, 0, r * 0.95f); } LoafAt(br, t + Vector3.up * (r * 0.28f), 25, 0, r); }
    static void AppleTub(Brush br, Vector3 at, float r) { PaintBasket(br, gStave, at, r, r * 1.15f, 2); float a = r * 0.31f; Vector3 t = at + Vector3.up * (r * 1.12f); for (int i = 0; i < 6; i++) Ball(br, gApple, t + Quaternion.Euler(0, i * 60, 0) * new Vector3(0, 0, r * 0.62f), a); for (int i = 0; i < 3; i++) Ball(br, gApple, t + Quaternion.Euler(0, i * 120 + 30, 0) * new Vector3(0, a * 1.15f, r * 0.34f), a); }
    static void VegBox(Brush br, Vector3 foot, float yaw, float w)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0); float h = w * 0.40f, d = w * 0.62f; PaintBox(br, "vegbox", foot, q, new Vector3(w, h, d), "planks", 0.6f, 0.5f); for (int i = 0; i < 3; i++) foreach (int e in i == 1 ? new[] { 1 } : new[] { 1, -1 }) br.Card("vegtop", foot + q * new Vector3((i - 1) * 0.02f * w, 0, (1 - i) * d * 0.3f) + Vector3.up * (h * 0.86f + w * 0.19f), q * Quaternion.Euler(-14 * e, 0, 0) * Vector3.forward * e, w * 0.95f, w * 0.41f, null, 0, 0, 1, 1, (q * Vector3.forward * e + Vector3.up).normalized);
    }
    static void CakeBox(Brush br, Vector3 foot, float w)
    {
        float h = w * 0.23f, d = w * 0.52f; PaintBox(br, "cakebox", foot, Quaternion.identity, new Vector3(w, h, d), "linen", 0.72f, 0.5f); float c = w * 0.265f; for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) Cake(br, foot + new Vector3((i - 1) * w * 0.295f, h * 0.72f, (j - 0.5f) * d * 0.46f), c);
        Cake(br, foot + new Vector3(0.02f, h * 0.72f + c * 0.56f, 0), c);
    }
    static void Cake(Brush br, Vector3 at, float w) { float r = w / 2; Ware(br, gHoney, at, Quaternion.Euler(0, br.Rnd() * 360, 0), new[] { 0f, r * 0.75f, r * 0.95f }, new[] { r * 0.88f, r * 0.98f, r * 0.96f }, 11, 6f, false, 0.02f, 0.3f); Dome(br, gHoney, at + Vector3.up * (r * 0.93f), Quaternion.Euler(0, br.Rnd() * 360, 0), new Vector3(w * 0.96f, r * 0.24f, w * 0.96f), 5f); }
    static void Candle(Brush br, Vector3 at, float r, float h, float turn)
    {
        br.Turned("candle", at, Quaternion.Euler(0, turn, 0), new[] { 0f, h * 0.94f, h, h * 0.965f }, new[] { r, r, r * 0.93f, 0.004f }, 12, 2f, 0f); foreach (float a in new[] { 0f, 90f }) br.Card("flame", at + Vector3.up * (h + r * 0.95f), Quaternion.Euler(0, a, 0) * Vector3.forward, r * 1.3f, r * 2.1f);
    }
    static void CandleTray(Brush br, Vector3 at)
    {
        br.Wood("board", at + Vector3.up * 0.03f, new Vector3(0.62f, 0.06f, 0.36f), Quaternion.identity); at += Vector3.up * 0.06f; Candle(br, at + new Vector3(-0.1f, 0, -0.05f), 0.085f, 0.36f, 90); Candle(br, at + new Vector3(0.12f, 0, -0.04f), 0.07f, 0.26f, 90); Candle(br, at + new Vector3(0.02f, 0, 0.09f), 0.06f, 0.16f, 90); foreach (int e in new[] { -1, 1 }) Bush(br, at + new Vector3(e * 0.23f, -0.03f, 0.06f), 0.22f, 0.17f, 2, "bush2");
    }
    static void Bolt(Brush br, int cell, Vector3 mid, float yaw, float len, float r)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, -90); Vector3 x = q * Vector3.up; Ware(br, cell, mid - x * (len / 2), q, new[] { 0f, len * 0.03f, len * 0.97f, len }, new[] { r * 0.92f, r, r, r * 0.92f }, 12, 4f, true); foreach (int e in new[] { -1, 1 }) { GoodsDisc(br, cell, mid + x * (e * len / 2), x * e, Vector3.up, r * 0.92f, 0.25f); br.Turned("board", mid + x * (e * len / 2), Quaternion.LookRotation(Vector3.up, x * e), new[] { 0f, r * 0.45f }, new[] { r * 0.3f, r * 0.3f }, 8, 2f); br.Disc("logend", mid + x * (e * (len / 2 + r * 0.45f)), x * e, Vector3.up, r * 0.3f, 8, new Vector2(0.5f, 0.5f), new Vector2(0.4f, 0.4f)); }
    }
    static void ClothPile(Brush br, Vector3 at, float r, float len)
    {
        int[] c = { gBlue, gCream, gRed, gRed, gCream, gBlue }; int k = 0; for (int row = 0; row < 3; row++) for (int i = 0; i < 3 - row; i++) Bolt(br, c[k++], at + new Vector3(0, r + row * r * 1.72f, (i - (2 - row) / 2f) * r * 2.02f), 0, len, r);
    }
    static void Scales(Brush br, Vector3 at, float h) { foreach (int e in new[] { -1, 1 }) br.Card("scale", at + new Vector3(0, h / 2, e * 0.012f), Vector3.forward * e, h * 1.03f, h, null, 0, 0, 1, 1, (Vector3.forward * e + Vector3.up).normalized); br.Tiled("beam", at + Vector3.up * (h * 0.07f), new Vector3(h * 0.36f, h * 0.14f, h * 0.3f), Quaternion.identity, 1f, 0.4f); br.Turned("gold", at + Vector3.up * (h * 0.14f), Quaternion.identity, new[] { 0f, h * 0.62f }, new[] { h * 0.045f, h * 0.03f }, 8, 1f); }

    // the pedlar's hand cart: its two sides and wheels are his picture, its bed is boards. It points along +x
    static void HandCart(Brush br, Vector3 at, Quaternion q)
    {
        const float L = 2.7f, HH = 1.5f; float px = L / 1165f; Vector3 P(float x, float y, float z) => at + q * new Vector3(x, y, z); float X(float p) => (p - 599f) * px; float Y(float p) => (655f - p) * px;
        Vector3 b0 = P((X(30) + X(790)) / 2, Y(415) + 0.05f, 0); br.Tiled("planks", b0, new Vector3(X(790) - X(30), 0.08f, 0.8f), q, 1.6f, 1.6f, true);
        foreach (int e in new[] { -1, 1 })
        {
            Vector3 f = q * Vector3.forward * e; br.Card("cart", P(0, HH / 2, e * 0.42f), f, L, HH, null, e > 0 ? 1 : 0, 0, e > 0 ? 0 : 1, 1); br.Tiled("planks", P((X(60) + X(770)) / 2, (Y(105) + Y(415)) / 2, e * 0.39f), new Vector3(X(770) - X(60), Y(105) - Y(415), 0.04f), q, 1.6f, 1.6f, true);
            br.Tiled("planks", P(e < 0 ? X(50) : X(780), (Y(105) + Y(415)) / 2, 0), new Vector3(0.05f, Y(105) - Y(415), 0.8f), q, 1.6f, 1.6f, true);
            Vector3 w = P(X(285), Y(440), e * 0.5f); float r = 219 * px; br.Disc("cart", w + f * 0.035f, f, Vector3.up, r, 20, new Vector2((285f - 17f) / 1165f, 1f - (440f - 14f) / 648f), new Vector2((e > 0 ? -1 : 1) * 219f / 1165f, 219f / 648f)); br.Disc("cart", w - f * 0.035f, -f, Vector3.up, r, 20, new Vector2((285f - 17f) / 1165f, 1f - (440f - 14f) / 648f), new Vector2((e > 0 ? 1 : -1) * 219f / 1165f, 219f / 648f));
            br.Turned("chimstone", w - f * 0.035f, Quaternion.FromToRotation(Vector3.up, f), new[] { 0f, 0.07f }, new[] { r, r }, 24, 6f); br.Beam("board", P(X(790), Y(335), e * 0.33f), P(X(1150), Y(300), e * 0.33f), 0.07f, 0.07f, q * Vector3.forward);
        }
        PaintSack(br, P(X(180), Y(400), 0.1f), 0.26f, 0.62f); Pot(br, gPotRed, P(X(400), Y(405), -0.05f), 0.72f, true); Pot(br, gPotGreen, P(X(570), Y(405), 0.14f), 0.7f, false); Bolt(br, gRed, P(X(660), Y(385) + 0.1f, -0.05f), q.eulerAngles.y + 90, 0.62f, 0.1f);
    }

    // one stall's frame. True if that piece is painted here
    static bool PaintStallPiece(Brush br, string nm, Vector3 c, Vector3 s, float W, float D)
    {
        float zf = D / 2 - 0.1f, x1 = W / 2 - 0.1f;
        switch (nm)
        {
            case "Stall Post":
                br.Wood("beam", c, new Vector3(0.2f, s.y, 0.2f), Quaternion.identity);
                if (c.z > 0)
                {   // a block at the head with a cross cut in it, and a brace to the rail
                    float e = Mathf.Sign(c.x); br.Wood("board", new Vector3(c.x, 2.28f, c.z), new Vector3(0.27f, 0.5f, 0.27f), Quaternion.identity); br.Wood("bark", new Vector3(c.x, 2.28f, c.z + 0.136f), new Vector3(0.045f, 0.27f, 0.012f), Quaternion.identity); br.Wood("bark", new Vector3(c.x, 2.33f, c.z + 0.136f), new Vector3(0.17f, 0.045f, 0.012f), Quaternion.identity);
                    br.Beam("beam", new Vector3(c.x - e * 0.08f, 1.72f, c.z), new Vector3(c.x - e * 0.62f, 2.3f, c.z), 0.11f, 0.09f, Vector3.forward); if (e > 0) br.Wood("board", new Vector3(0, 2.36f, c.z), new Vector3(W - 0.3f, 0.2f, 0.13f), Quaternion.identity);
                }
                else if (c.x > 0) br.Wood("beam", new Vector3(0, 2.75f, c.z), new Vector3(W - 0.3f, 0.16f, 0.1f), Quaternion.identity);
                return true;
            case "Counter":
                foreach (int e in new[] { -1, 1 }) { br.Card("counter", new Vector3(e * W / 4, 0.47f, c.z + 0.25f), Vector3.forward, W / 2, 0.94f); br.Card("crate", new Vector3(e * W / 2, 0.47f, c.z), Vector3.right * e, 0.5f, 0.94f); }
                br.Tiled("planks", new Vector3(0, 0.47f, c.z - 0.24f), new Vector3(W - 0.02f, 0.94f, 0.02f), Quaternion.identity, 2.2f, 2.2f); br.Wood("board", new Vector3(0, 0.965f, c.z - 0.03f), new Vector3(W + 0.14f, 0.07f, 0.74f), Quaternion.identity, 2.6f, 0.37f); return true;
            case "Crate":
                PaintBox(br, "crate", new Vector3(c.x, 0, c.z), Quaternion.identity, new Vector3(0.66f, 0.62f, 0.66f), "sack", 0.86f); PaintBox(br, "crate", new Vector3(c.x + 0.74f, 0, c.z + 0.02f), Quaternion.Euler(0, 9, 0), new Vector3(0.6f, 0.56f, 0.6f), "sack", 0.86f); return true;
        }
        return false;
    }

    // what's laid out on market day: the flat blocks go, his wares take their places (and are cleared away with the rest at closing)
    static void PaintGoods(Transform open, float D)
    {
        var br = new Brush(); string sells = null; float z = D / 2 - 0.33f, T = 1.0f; var gone = new List<Transform>();
        for (int i = 0; i < open.childCount; i++)
        {
            Transform k = open.GetChild(i); switch (k.name)
            {
                case "Honey Cake": case "Honey Pot": sells = "cakes"; gone.Add(k); break;
                case "Cheese Wheel": sells = "cheese"; gone.Add(k); break;
                case "Bolt of Cloth": sells = "cloth"; gone.Add(k); break;
                case "Basket": case "Produce": sells = "veg"; gone.Add(k); break;
                case "Fish": sells = "fish"; gone.Add(k); break;
                case "Trinket": case "Cart Wheel": gone.Add(k); break;
                case "Pedlar Cart": sells = "pedlar"; k.localPosition = new Vector3(-0.2f, 0.6f, -1.15f); Object.DestroyImmediate(k.GetComponent<MeshRenderer>()); break;
                case "Hanging Cloth": case "Ribbons": k.GetComponent<MeshRenderer>().sharedMaterial = Painted(k.name == "Ribbons" ? "stripeC" : "stripeA"); break;
                case "Ice Tub": { Vector3 c = k.localPosition; br.Turned("barrel", new Vector3(c.x, 0, c.z), Quaternion.identity, new[] { 0f, 0.35f, 0.7f }, new[] { 0.36f, 0.42f, 0.42f }, 14, 4f, 0f, true); br.Disc("linen", new Vector3(c.x, 0.64f, c.z), Vector3.up, Vector3.forward, 0.4f, 14, new Vector2(0.5f, 0.5f), new Vector2(0.2f, 0.2f)); Object.DestroyImmediate(k.GetComponent<MeshRenderer>()); } break;
            }
        }
        foreach (var k in gone) Object.DestroyImmediate(k.gameObject);
        Vector3 On(float x, float dz = 0f) => new Vector3(x, T, z + dz); Vector3 By(float x, float dz = 0f) => new Vector3(x, 0, D / 2 + 0.42f + dz);
        switch (sells)
        {
            case "cakes": CakeBox(br, On(-1.75f), 1.1f); CakeBox(br, On(-0.45f), 1.1f); BreadBasket(br, On(0.75f), 0.3f); Pot(br, gJug, On(1.35f, 0.08f), 0.34f, true); Pot(br, gPotBlue, On(1.68f, -0.05f), 0.3f, false); CandleTray(br, On(2.25f)); BreadBasket(br, By(2.0f), 0.36f); break;
            case "cheese": Wheel(br, On(-1.8f), 0.33f, 0.2f); Wheel(br, On(-1.8f) + Vector3.up * 0.2f, 0.3f, 0.19f); Wheel(br, On(-1.78f) + Vector3.up * 0.39f, 0.25f, 0.18f); Wedge(br, On(-1.28f, 0.1f), 160, 0.36f, 0.2f); Wheel(br, On(-0.72f), 0.31f, 0.2f); Wheel(br, On(-0.7f) + Vector3.up * 0.2f, 0.27f, 0.18f); Wedge(br, On(-0.2f, 0.05f), 215, 0.34f, 0.2f); Scales(br, On(0.42f), 0.62f); Wheel(br, On(1.12f), 0.3f, 0.19f); Wedge(br, On(1.12f) + Vector3.up * 0.19f, 190, 0.32f, 0.17f); BreadBasket(br, On(1.85f), 0.29f); Pot(br, gJug, On(2.35f), 0.36f, true); break;
            case "cloth": ClothPile(br, On(-1.75f), 0.115f, 1.15f); ClothPile(br, On(0.05f), 0.115f, 1.15f); Bolt(br, gRed, On(1.55f, 0.12f) + Vector3.up * 0.12f, 4, 1.1f, 0.12f); Bolt(br, gCream, On(1.55f, -0.13f) + Vector3.up * 0.12f, -3, 1.1f, 0.12f); Bolt(br, gBlue, On(1.58f) + Vector3.up * 0.33f, 2, 1.05f, 0.12f); PaintBasket(br, gWicker, By(-2.1f), 0.34f, 0.36f, 1); Bolt(br, gBlue, By(-2.16f) + Vector3.up * 0.42f, 60, 0.5f, 0.09f); Bolt(br, gRed, By(-2.02f, 0.03f) + Vector3.up * 0.5f, 110, 0.46f, 0.085f); break;
            case "veg": VegBox(br, On(-1.7f), 0, 1.15f); AppleTub(br, On(-0.55f), 0.29f); Scales(br, On(0.2f), 0.6f); VegBox(br, On(1.15f), 0, 1.05f); PaintBasket(br, gWicker, On(2.15f), 0.27f, 0.28f, 1); for (int i = 0; i < 6; i++) Ball(br, gApple, On(2.15f) + Vector3.up * 0.27f + Quaternion.Euler(0, i * 72, 0) * new Vector3(0, i == 5 ? 0.09f : 0, i == 5 ? 0 : 0.15f), 0.09f); AppleTub(br, By(-2.0f), 0.36f); VegBox(br, By(1.9f), 6, 0.95f); break;
            case "fish": for (int i = 0; i < 4; i++) FishCrate(br, On(-1.95f + i * 1.12f), 1.02f); Scales(br, On(2.2f), 0.6f); PaintBasket(br, gWicker, By(-2.0f), 0.36f, 0.4f, 1); break;
            case "pedlar": HandCart(br, new Vector3(-0.2f, 0, -1.15f), Quaternion.identity); Pot(br, gPotRed, On(-2.2f), 0.52f, true); Pot(br, gPotGreen, On(-1.82f, -0.08f), 0.5f, false); Pot(br, gPotBlue, On(-1.55f, 0.1f), 0.32f, false); Pot(br, gJug, On(-1.2f, -0.03f), 0.4f, true); CandleTray(br, On(-0.5f)); CandleTray(br, On(0.3f)); Scales(br, On(1.0f), 0.55f); PaintBasket(br, gWicker, On(1.65f), 0.25f, 0.27f, 1); Bolt(br, gCream, On(2.2f) + Vector3.up * 0.11f, 8, 0.6f, 0.11f); Pot(br, gPotRed, By(2.2f), 0.62f, true); break;
        }
        br.Hang(open, 0, false);
    }

    static void FishCrate(Brush br, Vector3 at, float w)
    {   // his crate of fish: its front, then the catch lying back in it, sloping up behind
        float h = w / Its("crate-of-fish").aspect; Cut(br, "crate-of-fish", at + Vector3.forward * 0.2f, Quaternion.identity, w, h, 0.05f, 0f, 0.41f); Thing t = Its("crate-of-fish"); float y = 0.40f * h; Vector3 a = at + new Vector3(w / 2, y, 0.18f), b = at + new Vector3(w / 2, y + 0.16f, -0.24f), d = Vector3.left * w; br.Quad(t.sheet, a, b, b + d, a + d, t.At(0, 0.40f), t.At(0, 1), t.At(1, 1), t.At(1, 0.40f), new Vector3(0, 1, 0.35f).normalized);
        foreach (int e in new[] { -1, 1 }) br.Tiled("crate", at + new Vector3(e * w * 0.47f, y * 0.6f, -0.02f), new Vector3(0.04f, y * 1.2f, 0.42f), Quaternion.identity, 0.8f, 0.8f); br.Tiled("crate", at + new Vector3(0, (y + 0.16f) / 2, -0.24f), new Vector3(w * 0.95f, y + 0.16f, 0.04f), Quaternion.identity, 0.8f, 0.8f);
    }

    // shut for the week: carved boards stood along the counter in place of the wares, a bar across them
    static void PaintShut(Transform shut, float W, float D)
    {
        var br = new Brush(); float z = D / 2 - 0.3f, w = (W - 0.4f) / 2; for (int i = shut.childCount - 1; i >= 0; i--) if (shut.GetChild(i).name.StartsWith("Shutter")) Object.DestroyImmediate(shut.GetChild(i).gameObject);
        foreach (int e in new[] { -1, 1 }) { br.Card("counter", new Vector3(e * w / 2, 1.41f, z + 0.135f), Vector3.forward, w, 0.82f); br.Wood("beam", new Vector3(e * (W / 2 - 0.2f), 1.42f, z + 0.1f), new Vector3(0.1f, 0.9f, 0.1f), Quaternion.identity); }
        br.Tiled("planks", new Vector3(0, 1.41f, z + 0.1f), new Vector3(W - 0.42f, 0.82f, 0.05f), Quaternion.identity, 2.2f, 2.2f); br.Wood("board", new Vector3(0, 1.84f, z + 0.1f), new Vector3(W - 0.25f, 0.07f, 0.13f), Quaternion.identity); br.Hang(shut, 0, false);
    }

    // ---------- the square ----------
    static readonly float[] lampY = { 0.000f, 0.018f, 0.023f, 0.053f, 0.065f, 0.093f, 0.173f, 0.193f, 0.208f, 0.226f, 0.243f, 0.376f, 0.391f, 0.414f, 0.682f, 0.692f, 0.709f, 0.742f, 0.757f, 0.772f, 0.777f, 0.892f, 0.907f, 0.922f, 0.930f, 0.960f, 0.980f, 1.000f }, lampR = { 0.075f, 0.077f, 0.083f, 0.081f, 0.065f, 0.052f, 0.047f, 0.053f, 0.038f, 0.043f, 0.033f, 0.028f, 0.037f, 0.026f, 0.021f, 0.032f, 0.024f, 0.039f, 0.065f, 0.069f, 0.063f, 0.083f, 0.101f, 0.104f, 0.082f, 0.037f, 0.034f, 0.010f };
    static void LampPost(Brush br, Vector3 foot)
    {
        const float H = 3.7f; var y = new float[lampY.Length]; var r = new float[y.Length]; for (int i = 0; i < y.Length; i++) { y[i] = lampY[i] * H; r[i] = Mathf.Max(0.004f, lampR[i] * H); }
        br.Turned("lamp", foot, Quaternion.identity, y, r, 12, 4f, 0f, true); GoldCross(br, foot + Vector3.up * (H - 0.03f), 0.34f, Quaternion.identity);
    }
    static void PaintBench(Brush br, Vector3 seat, Quaternion q, float len, bool stone, float back)
    {
        Vector3 at = new Vector3(seat.x, 0, seat.z);
        if (stone)
        {
            foreach (Vector3 w in new[] { Vector3.forward, Vector3.back }) br.Card("benchslab", at + q * (w * 0.24f) + Vector3.up * 0.41f, q * w, len + 0.2f, 0.15f); foreach (int e in new[] { -1, 1 }) br.Card("benchslab", at + q * new Vector3(e * (len / 2 + 0.1f), 0.41f, 0), q * Vector3.right * e, 0.48f, 0.15f, null, 0.02f, 0, 0.25f, 1); br.Tiled("cstone", at + Vector3.up * 0.41f, new Vector3(len + 0.18f, 0.148f, 0.46f), q, 1.8f, 1.8f, true);
            foreach (int e in new[] { -1, 1 }) { Vector3 l = at + q * new Vector3(e * (len / 2 - 0.15f), 0, 0); br.Tiled("cstone", l + Vector3.up * 0.17f, new Vector3(0.24f, 0.34f, 0.26f), q, 1.8f, 1.8f); foreach (var w in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left }) br.Card("benchleg", l + q * w * (w.x != 0 ? 0.165f : 0.17f) + Vector3.up * 0.17f, q * w, 0.36f, 0.35f); }
            return;
        }
        for (int i = 0; i < 3; i++) br.Wood("board", at + q * new Vector3(0, 0.44f, (i - 1) * 0.155f), new Vector3(len + 0.12f, 0.06f, 0.145f), q); br.Wood("beam", at + q * new Vector3(0, 0.36f, 0), new Vector3(len - 0.1f, 0.1f, 0.3f), q); foreach (int e in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) br.Wood("beam", at + q * new Vector3(e * (len / 2 - 0.07f), 0.2f, g * 0.17f), new Vector3(0.12f, 0.42f, 0.12f), q);
        Vector3 b = at + q * new Vector3(0, 0, back * 0.25f); foreach (int e in new[] { -1, 1 }) { Vector3 p = b + q * new Vector3(e * (len / 2 - 0.05f), 0.5f, 0); br.Wood("beam", p, new Vector3(0.13f, 1.0f, 0.11f), q); br.Wood("board", p + Vector3.up * 0.52f, new Vector3(0.16f, 0.06f, 0.14f), q); } foreach (float y in new[] { 0.62f, 0.83f }) br.Wood("board", b + Vector3.up * y - q * Vector3.forward * (back * 0.01f), new Vector3(len - 0.1f, 0.17f, 0.05f), q);
    }

    // a signpost where the lanes meet the square, its arms turned to the places they name
    static void Signpost(Transform village, VillageLayout lay, List<LuminarUsePoint> points)
    {
        Transform sq = village.Find("Town Square"); if (sq == null) return; var g = new GameObject("The Signpost"); g.transform.SetParent(village, false); g.transform.position = sq.position + new Vector3(16.6f, 0, 13.6f); g.transform.rotation = Quaternion.identity; var br = new Brush();
        br.Wood("beam", new Vector3(0, 1.35f, 0), new Vector3(0.19f, 2.8f, 0.19f), Quaternion.identity); br.Turned("beam", Vector3.up * 2.75f, Quaternion.Euler(0, 45, 0), new[] { 0f, 0.05f, 0.18f }, new[] { 0.17f, 0.17f, 0.01f }, 4, 4f); br.Tiled("stone", Vector3.up * 0.08f, new Vector3(0.44f, 0.3f, 0.44f), Quaternion.identity, 1.8f, 1.8f); Bush(br, new Vector3(-0.35f, 0, -0.25f), 0.9f, 0.7f, 2, "bush2");
        string[] to = { "Hearth & Home Inn", "Hearthvale Chapel", "The Mill" };
        for (int i = 0; i < 3; i++)
        {
            Transform t = village.Find(to[i]); if (t == null) continue; Vector3 d = t.position - g.transform.position; d.y = 0; d.Normalize(); Vector3 f = Vector3.Cross(d, Vector3.up).normalized, m = d * 0.60f + Vector3.up * (2.45f - i * 0.46f); const float w = 1.12f, h = 0.45f; float v0 = 1 - (i + 1) / 3f, v1 = 1 - i / 3f;
            // seen from one side it points right, from the other left: each has its own lettering
            foreach (int e in new[] { -1, 1 }) { Vector3 n = f * e; bool right = Vector3.Dot(Vector3.Cross(n, Vector3.up), d) > 0; br.Card("arms3", m + n * 0.05f, n, w, h, null, right ? 0f : 0.5f, v0, right ? 0.5f : 1f, v1, (n + Vector3.up * 0.4f).normalized); }
            br.Wood("board", m - d * 0.13f, new Vector3(0.09f, 0.33f, w * 0.7f), Quaternion.LookRotation(d));
        }
        br.Hang(g.transform, 0); var post = g.AddComponent<BoxCollider>(); post.center = Vector3.up * 1.3f; post.size = new Vector3(0.3f, 2.6f, 0.3f);
        var u = new GameObject("Read: the signpost").AddComponent<LuminarUsePoint>(); u.transform.SetParent(g.transform, false); u.action = LuminarUsePoint.ActionKind.Talk; u.label = "the signpost"; u.verb = "Read"; u.speaker = "The signpost"; u.lines = new[] { "Three arms, each turned the way it says: the Inn, the Chapel, the Mill." }; u.reach = 2.0f; points?.Add(u);
    }
}
