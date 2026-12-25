using System.Collections.Generic;
using UnityEngine;

// The three cups of the Grand Tournament (0 bronze, 1 silver, 2 gold with a ring of stones): turned metal, two handles and a foot,
// about 0.44 m tall, standing on its own origin. In the champion's hand at the ring, and on the shelf at home (LuminarPrizeShelf).
public static class LuminarTourneyCup
{
    static readonly Color[] Metals = { new Color(0.72f, 0.45f, 0.25f), new Color(0.83f, 0.85f, 0.89f), new Color(0.96f, 0.75f, 0.25f) }; public static Color Metal(int cup) => Metals[cup];
    static readonly float[,] Turned = { { 0, 0 }, { 0.13f, 0 }, { 0.135f, 0.02f }, { 0.07f, 0.05f }, { 0.028f, 0.09f }, { 0.026f, 0.14f }, { 0.045f, 0.16f }, { 0.026f, 0.18f }, { 0.05f, 0.21f }, { 0.12f, 0.25f }, { 0.155f, 0.33f }, { 0.165f, 0.42f }, { 0.18f, 0.44f }, { 0.17f, 0.445f }, { 0.145f, 0.42f }, { 0.13f, 0.33f }, { 0, 0.26f } };
    static Mesh body; static readonly Material[] mats = new Material[3];
    static Material Shine(int cup) { if (mats[cup] != null) return mats[cup]; var sh = Shader.Find("Universal Render Pipeline/Lit"); if (sh == null) sh = Shader.Find("Standard"); var m = new Material(sh) { color = Metals[cup] }; if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.75f); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.72f); m.EnableKeyword("_EMISSION"); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Metals[cup] * 0.18f); return mats[cup] = m; }
    static Mesh Body()
    {
        if (body != null) return body; var v = new List<Vector3>(); var t = new List<int>(); const int N = 28; int rows = Turned.GetLength(0);
        for (int r = 0; r < rows - 1; r++) for (int i = 0; i < N; i++) { float a = i * 2f * Mathf.PI / N, b = (i + 1) * 2f * Mathf.PI / N; Vector3 P(int k, float g) => new Vector3(Mathf.Sin(g) * Turned[k, 0], Turned[k, 1], Mathf.Cos(g) * Turned[k, 0]); Quad(v, t, P(r, a), P(r, b), P(r + 1, a), P(r + 1, b)); }
        foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 16; i++) for (int j = 0; j < 8; j++) { Vector3 P(int u, int w) { float a = Mathf.Lerp(-112f, 112f, u / 16f) * Mathf.Deg2Rad, b = w * Mathf.PI / 4f, r = 0.075f + 0.013f * Mathf.Cos(b); return new Vector3(s * (0.165f + Mathf.Cos(a) * r), 0.33f + Mathf.Sin(a) * r, 0.013f * Mathf.Sin(b)); } Quad(v, t, P(i, j), P(i, j + 1), P(i + 1, j), P(i + 1, j + 1)); }
        body = new Mesh { name = "Cup", vertices = v.ToArray(), triangles = t.ToArray() }; body.RecalculateNormals(); body.RecalculateBounds(); return body;
    }
    static void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { for (int side = 0; side < 2; side++) { int s = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); t.AddRange(side == 0 ? new[] { s, s + 1, s + 2, s + 1, s + 3, s + 2 } : new[] { s, s + 2, s + 1, s + 1, s + 2, s + 3 }); } }   // both faces: you can see into it
    public static GameObject Make(int cup, Transform under)
    {
        var g = LuminarHuntArt.Put(LuminarTourneyRules.Cups[cup].name, under, Body(), Shine(cup)); if (cup < 2) return g; var s = new LuminarHuntArt.Shape(); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; s.Ball(i % 2 == 1 ? 0xc81e3a : 0x2450c8, new Vector3(Mathf.Sin(a) * 0.163f, 0.38f, Mathf.Cos(a) * 0.163f), Vector3.one * 0.017f, default, 0f, 8, 6); } LuminarHuntArt.Put("Stones", g.transform, s.Mesh("Cup Stones")); return g;
    }
}
