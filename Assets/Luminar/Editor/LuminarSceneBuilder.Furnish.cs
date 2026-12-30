using System.Collections.Generic;
using UnityEngine;

// The furniture of Hearthvale's homes, made solid from the artist's pictures of each piece (his front, side, back and top, Art/Valley). Each stands where
// the plain block stood and keeps that block's collider. 'p' is the floor under its middle and 'q' the way it faces (its front is +z). See Paint.cs.
public static partial class LuminarSceneBuilder
{
    // a soft thing: a box with every edge rounded over. The picture lies on it from above (or, with a size, repeats every so many metres)
    static void Puff(Brush br, string tex, Vector3 c, Vector3 s, Quaternion q, float soft = 4f, float tile = 0f)
    {
        const int N = 9;
        foreach (int side in new[] { 1, -1 })
        {
            var p = new Vector3[N * N]; var n = new Vector3[N * N]; var uv = new Vector2[N * N];
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
                {
                    float a = Mathf.Sin((i / (N - 1f) - 0.5f) * Mathf.PI) , b = Mathf.Sin((j / (N - 1f) - 0.5f) * Mathf.PI); float px = Mathf.Pow(Mathf.Abs(a), soft), pz = Mathf.Pow(Mathf.Abs(b), soft); float h = Mathf.Pow(Mathf.Max(0f, (1 - px) * (1 - pz)), 1f / soft);
                    float x = a * (1 - 0.06f * pz), z = b * (1 - 0.06f * px); int k = j * N + i; p[k] = c + q * new Vector3(x * side * s.x / 2, h * side * s.y / 2, z * s.z / 2);
                    n[k] = (q * new Vector3(side * Mathf.Sign(a) * px * (1.2f - h) * 1.6f, side * (h + 0.05f), Mathf.Sign(b) * pz * (1.2f - h) * 1.6f)).normalized; uv[k] = tile > 0 ? new Vector2((a * s.x / 2 + (h - 1) * Mathf.Sign(a) * -s.y / 4) / tile + 0.5f, (b * s.z / 2 + (h - 1) * Mathf.Sign(b) * -s.y / 4) / tile + 0.5f) : new Vector2((a + 1) / 2, (b + 1) / 2);
                }
            br.Round(tex, p, n, uv, N);
        }
    }

    static void PaintTable(Brush br, Vector3 p, Quaternion q, float w, float d, float h)
    {
        bool turn = d > w; Vector3 At(float x, float y, float z) => p + q * new Vector3(x, y, z); float t = h > 0.75f ? 0.09f : 0.07f, leg = h > 0.75f ? 0.13f : 0.09f, x1 = w / 2 - leg * 0.7f, z1 = d / 2 - leg * 0.7f;
        br.Wood("oak", At(0, h - t / 2, 0), new Vector3(w, t, d), q); br.Card("tabletop", At(0, h + 0.003f, 0), Vector3.up, turn ? d : w, turn ? w : d, q * (turn ? Vector3.right : Vector3.forward));
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) br.Wood("oak", At(sx * x1, (h - t) / 2, sz * z1), new Vector3(leg, h - t, leg), q);
        foreach (int s in new[] { -1, 1 }) { br.Wood("oak", At(0, h - t - 0.05f, s * z1), new Vector3(x1 * 2, 0.10f, 0.04f), q); br.Wood("oak", At(s * x1, h - t - 0.05f, 0), new Vector3(0.04f, 0.10f, z1 * 2), q); if (h > 0.75f) br.Wood("oak", At(s * x1, 0.18f, 0), new Vector3(0.06f, 0.08f, z1 * 2), q); }
        if (h > 0.75f) br.Wood("oak", At(0, 0.18f, 0), new Vector3(x1 * 2, 0.08f, 0.06f), q);
    }

    static void PaintChair(Brush br, Vector3 p, Quaternion q)
    {
        Vector3 At(float x, float y, float z) => p + q * new Vector3(x, y, z); const float X = 0.215f, Z = 0.20f, P = 0.065f;
        foreach (int s in new[] { -1, 1 })
        {
            br.Wood("oak", At(s * X, 0.215f, Z), new Vector3(P, 0.43f, P), q); br.Wood("oak", At(s * X, 0.51f, -Z - 0.01f), new Vector3(P, 1.02f, P), q);
            br.Wood("oak", At(s * X, 0.39f, 0), new Vector3(0.035f, 0.07f, Z * 2), q); br.Wood("oak", At(s * X, 0.17f, 0), new Vector3(0.03f, 0.05f, Z * 2), q); br.Wood("oak", At(0, 0.39f, s * Z), new Vector3(X * 2, 0.07f, 0.035f), q); br.Wood("oak", At(0, 0.17f, s * Z), new Vector3(X * 2, 0.05f, 0.03f), q);
            br.Card("chairback", At(0, 0.795f, -Z - 0.01f + s * 0.0345f), q * new Vector3(0, 0, s), 0.505f, 0.46f, q * Vector3.up);   // the slats, seen from either side
        }
        br.Card("chairback", At(0, 0.795f, -Z - 0.01f), q * Vector3.forward, 0.505f, 0.46f, q * Vector3.up); br.Tiled("oak", At(0, 0.43f, 0), new Vector3(0.46f, 0.02f, 0.44f), q, 2.6f, 0.45f); Puff(br, "cushion", At(0, 0.485f, 0.01f), new Vector3(0.47f, 0.11f, 0.43f), q);
    }

    static void PaintBed(Brush br, Vector3 p, Quaternion q, float w, float len, string quilt = null)
    {
        Vector3 At(float x, float y, float z) => p + q * new Vector3(x, y, z); float z1 = len / 2, W = w + 0.12f, px = W * 0.42f;
        foreach (int s in new[] { -1, 1 })
        {   // the boards at head and foot, each his picture on both faces with its thickness between, and knobs you can walk round
            float h = s < 0 ? 1.32f : 0.92f, z = s * (z1 + 0.02f), pw = W * 0.124f; foreach (int e in new[] { -1, 1 }) { br.Card("bedboard", At(0, h / 2, z + e * 0.052f), q * new Vector3(0, 0, e), W, h, q * Vector3.up); br.Wood("oakbed", At(e * (W / 2 - pw / 2 - 0.004f), h * 0.425f, z), new Vector3(pw, h * 0.85f, 0.10f), q); var y = new float[7]; var r = new float[7]; float R = Mathf.Min(0.105f, W * 0.064f); for (int i = 0; i < 7; i++) { float a = Mathf.PI * i / 6; y[i] = -Mathf.Cos(a) * R; r[i] = Mathf.Max(0.001f, Mathf.Sin(a) * R); } br.Turned("oakbed", At(e * (W / 2 - pw / 2 - 0.004f), h * 0.925f, z), q, y, r, 12, 1f); }
            br.Wood("oakbed", At(0, h * 0.42f, z), new Vector3(W - pw * 1.8f, h * 0.44f, 0.09f), q); br.Wood("oakbed", At(s * (w / 2 - 0.01f), 0.30f, 0), new Vector3(0.06f, 0.22f, len - 0.06f), q);
        }
        br.Tiled("linen", At(0, 0.45f, 0), new Vector3(w - 0.08f, 0.22f, len - 0.08f), q, 0.8f, 0.8f);
        // the quilt: over the top and down both sides
        float[] X = { -w / 2 - 0.035f, -w / 2 - 0.045f, -w / 2 - 0.02f, -w / 2 + 0.05f, -w / 4, 0, w / 4, w / 2 - 0.05f, w / 2 + 0.02f, w / 2 + 0.045f, w / 2 + 0.035f }, Y = { 0.30f, 0.42f, 0.545f, 0.595f, 0.615f, 0.62f, 0.615f, 0.595f, 0.545f, 0.42f, 0.30f }; int A = X.Length; float[] Zs = { z1 - 0.05f, z1 - 0.07f, z1 * 0.55f, 0.1f, -z1 + 0.62f, -z1 + 0.60f }; var pt = new Vector3[A * 6]; var nr = new Vector3[A * 6]; var uv = new Vector2[A * 6]; float full = 0; for (int i = 1; i < A; i++) full += Vector2.Distance(new Vector2(X[i], Y[i]), new Vector2(X[i - 1], Y[i - 1]));
        for (int j = 0; j < 6; j++) { float l = 0; for (int i = 0; i < A; i++) { if (i > 0) l += Vector2.Distance(new Vector2(X[i], Y[i]), new Vector2(X[i - 1], Y[i - 1])); int k = j * A + i, a = Mathf.Max(0, i - 1), b = Mathf.Min(A - 1, i + 1); bool end = j == 0 || j == 5; pt[k] = At(-X[i], Y[i] - (end ? 0.05f : 0f), Zs[j]); nr[k] = (q * new Vector3(Y[a] - Y[b] == 0 ? 0 : -(Y[a] - Y[b]), X[b] - X[a], 0)).normalized; uv[k] = new Vector2(l / full, Mathf.Clamp01((Zs[0] - Zs[j]) / (Zs[0] - Zs[5]))); } }
        if (quilt != null) { Thing t = Its(quilt); for (int i = 0; i < uv.Length; i++) uv[i] = t.At(Mathf.Lerp(0.015f, 0.985f, uv[i].x), Mathf.Lerp(0.015f, 0.985f, uv[i].y)); } br.Round(quilt != null ? Its(quilt).sheet : "quilt", pt, nr, uv, A);
        int many = w > 1.4f ? 2 : 1; for (int i = 0; i < many; i++) Puff(br, "pillow", At(many == 1 ? 0 : (i - 0.5f) * w * 0.47f, 0.66f, -z1 + 0.33f), new Vector3(many == 1 ? 0.78f : w * 0.44f, 0.2f, 0.42f), q * Quaternion.Euler(-14, 180, 0) * Quaternion.identity, 3f);
    }

    static void PaintChest(Brush br, Vector3 p, Quaternion q, float w, float h, float d)
    {
        Vector3 At(float x, float y, float z) => p + q * new Vector3(x, y, z); float b = h * 0.62f, foot = h * 0.03f; br.Tiled("oak", At(0, (b + foot) / 2, 0), new Vector3(w * 0.97f, b - foot, d * 0.94f), q, 2.6f, 0.45f);
        foreach (int s in new[] { -1, 1 }) { br.Card("chestfront", At(0, b / 2, s * d * 0.475f), q * new Vector3(0, 0, s), w * 0.975f, b, q * Vector3.up); br.Card("chestside", At(s * w * 0.49f, h / 2, 0), q * new Vector3(s, 0, 0), d, h, q * Vector3.up); }
        const int N = 13; var pt = new Vector3[N * 2]; var n = new Vector3[N * 2]; var uv = new Vector2[N * 2];   // the round lid, his from the front, and the same behind
        for (int j = 0; j < N; j++) { float a = Mathf.PI * j / (N - 1), c = Mathf.Cos(a), sn = Mathf.Sin(a); for (int i = 0; i < 2; i++) { int k = j * 2 + i; pt[k] = At((i == 0 ? 0.49f : -0.49f) * w, b + sn * (h - b) * 0.985f, c * d * 0.475f); n[k] = q * new Vector3(0, sn, c).normalized; uv[k] = new Vector2(i, 1 - Mathf.Abs(c) * 0.98f); } }
        br.Round("chestlid", pt, n, uv, 2);
    }

    static void PaintArmchair(Brush br, Vector3 p, Quaternion q)
    {
        Vector3 At(float x, float y, float z) => p + q * new Vector3(x, y, z); const string C = "armcloth"; const float T = 0.32f;
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float z in new[] { -0.28f, 0.28f }) br.Wood("beam", At(s * 0.36f, 0.045f, z), new Vector3(0.10f, 0.09f, 0.10f), q);
            br.Tiled(C, At(s * 0.385f, 0.27f, 0.02f), new Vector3(0.17f, 0.38f, 0.70f), q, T, T); br.Turned(C, At(s * 0.415f, 0.49f, -0.35f), q * Quaternion.Euler(90, 0, 0), new[] { 0f, 0.02f, 0.72f, 0.75f }, new[] { 0.10f, 0.125f, 0.125f, 0.10f }, 14, 2.5f, 3.1f); br.Disc(C, At(s * 0.415f, 0.49f, 0.4f), q * Vector3.forward, q * Vector3.up, 0.102f, 14, new Vector2(0.5f, 0.45f), new Vector2(0.3f, 0.3f)); br.Disc(C, At(s * 0.415f, 0.49f, -0.35f), q * Vector3.back, q * Vector3.up, 0.102f, 14, new Vector2(0.5f, 0.45f), new Vector2(0.3f, 0.3f));
            Puff(br, C, At(s * 0.335f, 0.76f, -0.25f), new Vector3(0.17f, 0.24f, 0.58f), q * Quaternion.Euler(-84, 0, 0), 3f, T);   // the wings
        }
        br.Tiled(C, At(0, 0.20f, 0.0f), new Vector3(0.62f, 0.24f, 0.68f), q, T, T); Puff(br, C, At(0, 0.385f, 0.06f), new Vector3(0.62f, 0.19f, 0.64f), q, 4f, T); Puff(br, C, At(0, 0.69f, -0.29f), new Vector3(0.56f, 0.21f, 0.86f), q * Quaternion.Euler(-82, 0, 0), 4f, T);
    }

    static void PaintWheel(Brush br, Vector3 p, Quaternion q)
    {   // his picture on both faces, with a real rim, bench and feet to give it thickness
        Vector3 At(float x, float y, float z) => p + q * new Vector3(x, y, z); foreach (float z in new[] { -0.012f, 0.012f }) br.Card("wheel", At(0, 0.69f, z), q * new Vector3(0, 0, z > 0 ? 1 : -1), 1.02f, 1.38f, null, z > 0 ? 0 : 1, 0, z > 0 ? 1 : 0, 1);
        Quaternion lie = q * Quaternion.Euler(90, 0, 0); Vector3 hub = At(0.148f, 0.988f, -0.035f); br.Turned("oak", hub, lie, new[] { 0f, 0.07f }, new[] { 0.362f, 0.362f }, 28, 1f); br.Turned("oak", hub, lie, new[] { 0.07f, 0f }, new[] { 0.302f, 0.302f }, 28, 1f); foreach (int e in new[] { -1, 1 }) br.Turned("oak", At(0.148f, 0.988f, e * 0.035f), lie, new[] { 0f, 0.0005f }, e > 0 ? new[] { 0.362f, 0.302f } : new[] { 0.302f, 0.362f }, 28, 2f);
        br.Wood("oak", At(-0.02f, 0.59f, 0), new Vector3(0.80f, 0.07f, 0.20f), q); foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) br.Beam("oak", At(-0.02f + s * 0.38f, 0, e * 0.15f), At(-0.02f + s * 0.28f, 0.57f, e * 0.06f), 0.05f, 0.05f, q * Vector3.forward);
    }

    static void PaintSack(Brush br, Vector3 p, float r, float h)
    {
        Quaternion q = Quaternion.Euler(0, p.x * 97f, 0); br.Turned("sack", p, q, new[] { 0f, h * 0.05f, h * 0.18f, h * 0.45f, h * 0.68f, h * 0.76f, h * 0.84f, h * 0.93f, h * 0.96f }, new[] { r * 1.02f, r * 1.1f, r * 1.02f, r * 0.94f, r * 0.84f, r * 0.80f, r * 0.94f, r * 0.94f, r * 0.80f }, 16, 3f);
        br.Turned("flour", p, q, new[] { h * 0.88f, h * 0.95f, h * 1.04f, h * 1.09f }, new[] { r * 0.82f, r * 0.62f, r * 0.26f, 0.002f }, 12, 2f);
    }

    static void PorchPost(Brush br, Vector3 c, float h)
    {   // cap, neck, the long shaft with its cross, the lower shaft, the foot: each a block with its own part of his picture round it
        float k = h / 1588f; void Part(float y0, float y1, float x0, float x1, float w, float w2 = 0) { float lo = c.y + h / 2 - y1 * k, hi = c.y + h / 2 - y0 * k; float a = w / 2, b = (w2 > 0 ? w2 : w) / 2; foreach (Vector3 f in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) { Vector3 r = Vector3.Cross(f, Vector3.up), m = new Vector3(c.x, 0, c.z); br.Quad("post", m + (f - r) * b + Vector3.up * lo, m + (f - r) * a + Vector3.up * hi, m + (f + r) * a + Vector3.up * hi, m + (f + r) * b + Vector3.up * lo, new Vector2(x0 / 348, 1 - y1 / 1588), new Vector2(x0 / 348, 1 - y0 / 1588), new Vector2(x1 / 348, 1 - y0 / 1588), new Vector2(x1 / 348, 1 - y1 / 1588)); } }
        Part(0, 50, 10, 338, 0.62f, 0.54f); Part(50, 250, 68, 280, 0.42f); Part(250, 300, 72, 276, 0.42f, 0.36f); Part(300, 950, 78, 268, 0.38f); Part(950, 985, 82, 264, 0.38f, 0.43f); Part(985, 1395, 67, 279, 0.43f); Part(1395, 1440, 30, 318, 0.44f, 0.60f); Part(1440, 1588, 16, 333, 0.60f);
        foreach (var (y, w, f) in new[] { (985f, 0.43f, 0.01f), (1440f, 0.60f, 0.01f) }) br.Tiled("board", new Vector3(c.x, c.y + h / 2 - y * k - f / 2, c.z), new Vector3(w, f, w), Quaternion.identity, 2f, 0.4f);
    }
}
