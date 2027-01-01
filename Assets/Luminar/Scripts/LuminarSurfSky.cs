using UnityEngine;

// The sky over each break, painted once into a picture wrapped round the world: its hour, its sun and its clouds. The same
// numbers and the same clouds as Web/surf/sky.js (keep the two in step). Also the water's own textures and the spray's.
public static class LuminarSurfSky
{
    public sealed class Hour { public string name; public Color zen, hor, sunCol, lit, shade; public Vector3 sun; public float cover, low, light, amb, glit; }
    static Color H(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
    // sun: x along the beach, y up, z out to sea
    public static Hour Of(string key)
    {
        switch (key)
        {
            case "thornwood": return new Hour { name = "a misty morning", zen = H(0x6fa3d8), hor = H(0xf3e3cf), sun = new Vector3(-0.55f, 0.34f, 0.76f), sunCol = H(0xffe2b0), cover = 0.42f, lit = H(0xfff6ea), shade = H(0xb9c3d6), low = 0.5f, light = 0.7f, amb = 0.72f, glit = 0.8f };
            case "sunfall": return new Hour { name = "the golden hour", zen = H(0x4a6fb4), hor = H(0xffc98a), sun = new Vector3(0.36f, 0.15f, 0.92f), sunCol = H(0xffc070), cover = 0.44f, lit = H(0xffd9a8), shade = H(0xa0708e), low = 0.45f, light = 0.82f, amb = 0.62f, glit = 1.7f };
            case "mistral": return new Hour { name = "a storm rolling in", zen = H(0x5c7186), hor = H(0xc9d3d8), sun = new Vector3(-0.45f, 0.3f, 0.84f), sunCol = H(0xfff0cc), cover = 0.72f, lit = H(0xe4e8ea), shade = H(0x55636f), low = 0.8f, light = 0.6f, amb = 0.68f, glit = 0.9f };
            case "elimpoint": return new Hour { name = "high noon among the palms", zen = H(0x1f74d4), hor = H(0xc4f0f6), sun = new Vector3(-0.3f, 0.78f, 0.55f), sunCol = H(0xfffbe6), cover = 0.34f, lit = H(0xffffff), shade = H(0xb4cce4), low = 0.25f, light = 0.84f, amb = 0.74f, glit = 1.2f };
            case "outerbank": return new Hour { name = "first light on the open sea", zen = H(0x3a5aa0), hor = H(0xffc4a4), sun = new Vector3(-0.62f, 0.20f, 0.76f), sunCol = H(0xffd0a0), cover = 0.5f, lit = H(0xffe0cc), shade = H(0x7a7aa4), low = 0.6f, light = 0.8f, amb = 0.64f, glit = 1.6f };
            default: return new Hour { name = "a bright afternoon", zen = H(0x2f79cf), hor = H(0xcfe8fa), sun = new Vector3(0.42f, 0.62f, 0.66f), sunCol = H(0xfff4d6), cover = 0.46f, lit = H(0xffffff), shade = H(0xa9bdd8), low = 0.35f, light = 0.76f, amb = 0.7f, glit = 1f };
        }
    }
    static float Hash(int x, int y) { unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (int)((uint)h >> 13)) * 1274126177; return ((uint)(h ^ (int)((uint)h >> 16))) / 4294967295f; } }
    static float Noise(float x, float y) { int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); float a = Hash(i, j), b = Hash(i + 1, j), c = Hash(i, j + 1), d = Hash(i + 1, j + 1); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v; }
    public static float Fbm(float x, float y, int n) { float s = 0, a = 0.5f; for (int k = 0; k < n; k++) { s += a * Noise(x, y); x = x * 2.03f + 17.1f; y = y * 2.03f + 9.2f; a *= 0.5f; } return s / (1 - Mathf.Pow(0.5f, n)); }
    static float SS(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3 - 2 * v); }
    public static Texture2D Paint(Hour q, int W = 1024, int Hh = 256)
    {
        var d = new Color[W * Hh]; Vector3 S = q.sun.normalized;
        for (int y = 0; y < Hh; y++) for (int x = 0; x < W; x++)
        {
            float az = x / (float)W * Mathf.PI * 2f, el = Mathf.Pow(y / (Hh - 1f), 1.6f) * Mathf.PI / 2f, ce = Mathf.Cos(el), dx = Mathf.Cos(az) * ce, dy = Mathf.Sin(el), dz = Mathf.Sin(az) * ce, near = dx * S.x + dy * S.y + dz * S.z, a = Mathf.Max(0f, near);
            Color c = Color.Lerp(q.hor, q.zen, Mathf.Pow(Mathf.Clamp01(dy * 1.25f), 0.55f)); c = Color.Lerp(c, q.sunCol, Mathf.Pow(a, 9f) * 0.55f * (1 - 0.6f * dy) + Mathf.Pow(a, 60f) * 0.35f);
            // the clouds lie on a flat ceiling, so they crowd together toward the horizon
            float px = dx / (dy + 0.13f), pz = dz / (dy + 0.13f), n = Fbm(px * 0.85f + 3.7f, pz * 0.85f + 11.3f, 5), k = SS(1 - q.cover - 0.13f, 1 - q.cover + 0.2f, n) * SS(0.015f, 0.12f, dy);
            float toSun = Fbm(px * 0.85f + 3.7f + S.x * 0.28f, pz * 0.85f + 11.3f + S.z * 0.28f, 4), thick = Mathf.Clamp01((n - (1 - q.cover)) * 2.6f), light = Mathf.Clamp01(0.62f + (n - toSun) * 3.2f - thick * 0.42f); Color cc = Color.Lerp(q.shade, q.lit, light); cc = Color.Lerp(cc, q.sunCol, Mathf.Pow(a, 5f) * 0.5f * (1 - thick * 0.6f));
            c = Color.Lerp(c, cc, k * 0.94f);
            // the bank along the horizon, heaped up
            float hb = 0.045f + 0.13f * q.low * Fbm(az * 3.1f + 40f, 2.5f, 4) + 0.03f * Fbm(az * 13f + 7f, 5.5f, 3), b = SS(hb + 0.012f, hb - 0.012f, dy) * SS(-0.01f, 0.03f, dy) * q.low; c = Color.Lerp(c, Color.Lerp(Color.Lerp(q.shade, q.hor, 0.45f), q.lit, SS(hb * 0.3f, hb, dy) * 0.75f + 0.2f * Mathf.Pow(a, 4f)), b * 0.85f);
            c = Color.Lerp(c, q.hor, 0.75f * Mathf.Exp(-dy * 26f)); if (near > 0.9993f) c = Color.Lerp(c, new Color(1f, 1f, 0.94f), SS(0.9993f, 0.9997f, near) * (1 - k * 0.8f)); c.a = 1f; d[y * W + x] = c;
        }
        var t = new Texture2D(W, Hh); t.SetPixels(d); t.wrapMode = TextureWrapMode.Repeat; t.Apply(false); return t;
    }
    // the dome it's shown on: it goes round with the camera, behind everything
    public static Transform Dome(Transform under, Texture2D sky)
    {
        const int A = 48, E = 14; const float Rd = 600f; var v = new System.Collections.Generic.List<Vector3>(); var uv = new System.Collections.Generic.List<Vector2>(); var t = new System.Collections.Generic.List<int>(); var col = new System.Collections.Generic.List<Color>();
        for (int e = -1; e <= E; e++) for (int a = 0; a <= A; a++) { float k = Mathf.Max(0f, e / (float)E), el = e < 0 ? -0.25f : Mathf.Pow(k, 1.6f) * Mathf.PI / 2f, az = a / (float)A * Mathf.PI * 2f; v.Add(new Vector3(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(az) * Mathf.Cos(el)) * Rd); uv.Add(new Vector2(a / (float)A, k * 255f / 256f * 0.996f + 0.002f)); col.Add(Color.white); }
        for (int e = 0; e <= E; e++) for (int a = 0; a < A; a++) { int i = e * (A + 1) + a; t.Add(i); t.Add(i + 1); t.Add(i + A + 1); t.Add(i + 1); t.Add(i + A + 2); t.Add(i + A + 1); }
        var m = new Mesh { name = "Sky", vertices = v.ToArray(), uv = uv.ToArray(), colors = col.ToArray(), triangles = t.ToArray() }; m.RecalculateBounds();
        var g = new GameObject("The Sky"); g.transform.SetParent(under, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); var mat = new Material(Shader.Find("Sprites/Default")); mat.mainTexture = sky; mat.renderQueue = 1000; r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g.transform;
    }
    // the foam's lace: the walls between two sizes of bubbles
    public static Texture2D Net()
    {
        const int N = 256; var rnd = new System.Random(77); int[] G = { 13, 29 }; var pts = new Vector2[2][]; for (int o = 0; o < 2; o++) { pts[o] = new Vector2[G[o] * G[o]]; for (int i = 0; i < pts[o].Length; i++) pts[o][i] = new Vector2((float)rnd.NextDouble(), (float)rnd.NextDouble()); }
        var d = new Color[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            float v = 0; for (int o = 0; o < 2; o++) { int n = G[o]; float fx = x / (float)N * n, fy = y / (float)N * n, a = 9, b = 9; int cx = (int)fx, cy = (int)fy; for (int dx = -1; dx < 2; dx++) for (int dy = -1; dy < 2; dy++) { var q = pts[o][((cy + dy + n) % n) * n + (cx + dx + n) % n]; float ex = cx + dx + q.x - fx, ey = cy + dy + q.y - fy, D = Mathf.Sqrt(ex * ex + ey * ey); if (D < a) { b = a; a = D; } else if (D < b) b = D; } v += (1 - Mathf.Min(1f, (b - a) * (o == 1 ? 2f : 2.6f))) * (o == 1 ? 0.42f : 0.58f); }
            v = Mathf.Min(1f, v); d[y * N + x] = new Color(v, v, v, 1f);
        }
        var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true); t.SetPixels(d); t.wrapMode = TextureWrapMode.Repeat; t.Apply(true); return t;
    }
    // ripples that tile
    public static Texture2D Ripples()
    {
        const int N = 256; var rnd = new System.Random(5); var w = new Vector4[16]; for (int i = 0; i < 16; i++) { int a = 2 + rnd.Next(13), b = 2 + rnd.Next(13); w[i] = new Vector4(a * (rnd.Next(2) == 0 ? -1 : 1), b, (float)rnd.NextDouble() * 6.3f, 1f / Mathf.Sqrt(a * a + b * b)); }
        var d = new Color[N * N]; float k = Mathf.PI * 2f / N; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float v = 0; foreach (var q in w) v += (1 - 2 * Mathf.Abs(Mathf.Sin((q.x * x + q.y * y) * k + q.z))) * q.w; v = Mathf.Clamp01((208f + v * 58f) / 255f); d[y * N + x] = new Color(v, v, v, 1f); }
        var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true); t.SetPixels(d); t.wrapMode = TextureWrapMode.Repeat; t.Apply(true); return t;
    }
    // a handful of thrown water: ragged, full of holes, denser at its heart
    public static Sprite Burst(float seed)
    {
        const int n = 96; var d = new Color[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = x / (n - 1f) * 2 - 1, v = y / (n - 1f) * 2 - 1, r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u), e = 0.62f + 0.38f * Fbm(Mathf.Cos(a) * 1.7f + seed, Mathf.Sin(a) * 1.7f + 5f, 3), f = Fbm(x * 0.09f + seed * 7f, y * 0.09f, 4), g = Mathf.Max(0f, 1 - r / e), k = Mathf.Clamp01((g * 1.5f + f - 0.62f) * 1.5f) * Mathf.Min(1f, g * 2.6f), lit = 0.88f + 0.12f * Mathf.Clamp01(f * 1.5f - v * 0.4f); d[y * n + x] = new Color(0.97f * lit, 0.995f * lit, lit, 0.88f * k); }
        var t = new Texture2D(n, n); t.SetPixels(d); t.wrapMode = TextureWrapMode.Clamp; t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }
}
