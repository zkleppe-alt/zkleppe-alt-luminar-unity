using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// The trees round Hearthvale, painted: oak, birch, pine, apple in blossom, willow. Each is a trunk and limbs in his bark with his clumps of leaves about them;
// far off, a picture taken of that very tree stands in for it, and the one dissolves into the other as you walk up (Shaders/LuminarTree). They take the places of the plain ones within a walk of the village (the rest of the world keeps its own).
public static partial class LuminarSceneBuilder
{
    const float groveReach = 240f;
    static readonly (string name, float tall, float wide, float trunk)[] Grove = { ("oak", 7.4f, 1f, 0.45f), ("birch", 8.2f, 0.93f, 0.3f), ("pine", 9.6f, 0.67f, 0.35f), ("apple", 4.4f, 1.01f, 0.3f), ("willow", 6.8f, 1.01f, 0.45f) };
    // which painted tree stands where a plain one was; null where it's left as it is. Every fourth oak is a birch
    static string PaintedKind(string plain, float dx, float dz, int i) => dx * dx + dz * dz > groveReach * groveReach ? null : plain == "Oak" ? i % 4 == 1 ? "birch" : "oak" : plain == "Willow" ? "willow" : plain == "Orchard" ? "apple" : plain == "Pine" ? "pine" : null;

    static void Tube(Brush br, string tex, Vector3[] pts, float[] rad, int R, float roots = 0f, float perMetre = 0.4f)
    {
        int S = pts.Length; R++; var p = new Vector3[S * R]; var n = new Vector3[p.Length]; var uv = new Vector2[p.Length]; float L = 0;
        for (int j = 0; j < S; j++)
        {
            Vector3 d = (pts[Mathf.Min(S - 1, j + 1)] - pts[Mathf.Max(0, j - 1)]).normalized; if (j > 0) L += (pts[j] - pts[j - 1]).magnitude; Quaternion t = Quaternion.FromToRotation(Vector3.up, d); float f = roots * Mathf.Clamp01(1 - pts[j].y / 0.9f);
            for (int i = 0; i < R; i++) { float w = -i * Mathf.PI * 2 / (R - 1), ridge = 1 + f * Mathf.Cos(w * 5 + pts[j].y); Vector3 o = t * new Vector3(Mathf.Sin(w), 0, Mathf.Cos(w)); int k = j * R + i; p[k] = pts[j] + o * (rad[j] * ridge); n[k] = o; uv[k] = new Vector2(i * (roots > 0 ? 2f : 1f) / (R - 1), L * perMetre); }
        }
        br.Round(tex, p, n, uv, R);
    }
    static void Bough(Brush br, string tex, Vector3 a, Vector3 b, Vector3 c, float r0, float r1) { var p = new Vector3[4]; var r = new float[4]; for (int j = 0; j < 4; j++) { float u = j / 3f; p[j] = Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(b, c, u), u); r[j] = Mathf.Lerp(r0, r1, u); } Tube(br, tex, p, r, 5); }
    // a clump out of the sheet of three (a strip of plain shade runs down its left edge)
    static void Clump(Brush br, string kind, int which, Vector3 at, Vector3 face, float size, Vector3 up, Vector3 light)
    {
        if (kind == "oak") { br.Card(which == 1 ? "leaf1" : "leaf2", at, face, which == 1 ? size * 1.2f : size, which == 1 ? size * 0.8f : size, up, 0, 0, 1, 1, light); return; }
        br.Card(kind + "leaf", at, face, size, size, up, (44f + which * 400f) / 1240f, 0.01f, (436f + which * 400f) / 1240f, 0.99f, light);
    }
    // a mass of leaves: dark at heart, clumps turned every way about it
    static void Mass(Brush br, string kind, Vector3 c, float r, int cards, Vector3 heart, float droop)
    {
        br.Turned(kind == "oak" ? "leaf2" : kind + "leaf", c, Quaternion.identity, new[] { -r * 0.34f, 0f, r * 0.34f }, new[] { 0.05f, r * 0.38f, 0.05f }, 6, 0.0001f, 0.0001f, false, kind == "oak" ? 0.42f : 0.5f);
        for (int k = 0; k < cards; k++)
        {
            float y = 1 - 2 * (k + 0.5f) / cards, w = k * 2.39996f + br.Rnd() * 0.6f, s = Mathf.Sqrt(1 - y * y); Vector3 d = new Vector3(Mathf.Sin(w) * s, y, Mathf.Cos(w) * s); if (d.y < -0.8f) continue; Vector3 at = c + Vector3.Scale(d, new Vector3(r * 0.72f, r * 0.58f, r * 0.72f));
            Vector3 f = (d + new Vector3(br.Rnd() - 0.5f, br.Rnd() * 0.4f - droop, br.Rnd() - 0.5f) * 0.6f).normalized, up = Quaternion.AngleAxis((br.Rnd() - 0.5f) * 50, f) * Vector3.ProjectOnPlane(Vector3.up + new Vector3(0.01f, 0, 0), f); Clump(br, kind, k % 3, at, f, r * (1.05f + br.Rnd() * 0.35f), up.normalized, ((at - heart).normalized + Vector3.up * 0.6f + d * 0.4f).normalized);
        }
    }

    static void PaintTree(Brush br, string kind)
    {
        string bark = kind == "oak" ? "bark" : kind + "bark"; Vector3 Out(float a) => Quaternion.Euler(0, a, 0) * Vector3.forward;
        void Trunk9(float r, float lean, params float[] ys) { var p = new Vector3[ys.Length]; var w = new float[ys.Length]; for (int j = 0; j < ys.Length; j++) { float y = ys[j], u = Mathf.Clamp01(y / ys[ys.Length - 1]); p[j] = new Vector3(lean * Mathf.Sin(u * 3.4f), y, lean * 0.6f * Mathf.Sin(u * 2.3f + 1) - lean * 0.6f * Mathf.Sin(1)); w[j] = r * (1.05f - 0.45f * u + 1.1f * Mathf.Pow(Mathf.Clamp01(1 - y / 0.8f), 2f)); } Tube(br, bark, p, w, 9, 0.28f); }
        if (kind == "oak")
        {
            Trunk9(0.46f, 0.12f, -0.3f, 0f, 0.35f, 0.9f, 1.7f, 2.6f); Vector3 k = new Vector3(0, 2.4f, 0), h = new Vector3(0, 4.6f, 0);
            for (int i = 0; i < 5; i++) { Vector3 d = Out(i * 72 + 10), e = k + d * 2.0f + Vector3.up * (1.5f + (i & 1) * 0.7f); Bough(br, bark, k, k + d * 1.1f + Vector3.up * 0.5f, e, 0.24f, 0.07f); Mass(br, kind, e + Vector3.up * 0.25f, 1.35f, 11, h, 0); }
            Bough(br, bark, k, k + Vector3.up, k + Vector3.up * 2.6f, 0.26f, 0.08f); Mass(br, kind, new Vector3(0, 6.1f, 0), 1.45f, 12, h, 0); Mass(br, kind, new Vector3(0.9f, 5.4f, 0.7f), 1.35f, 10, h, 0); Mass(br, kind, new Vector3(-0.9f, 5.3f, -0.6f), 1.35f, 10, h, 0); Mass(br, kind, new Vector3(0, 4.3f, 0), 1.3f, 8, h, 0);
        }
        else if (kind == "birch")
        {
            Trunk9(0.30f, 0.16f, -0.3f, 0f, 0.35f, 0.9f, 2f, 3.4f, 5f, 6.6f); Vector3 h = new Vector3(0, 5f, 0);
            for (int i = 0; i < 7; i++) { float y = 2.3f + i * 0.55f, o = 2.3f - Mathf.Abs(i - 2) * 0.22f; Vector3 d = Out(i * 137.5f), a = new Vector3(0.1f, y, 0), e = a + d * o + Vector3.up * 1.3f; Bough(br, bark, a, a + d * (o * 0.5f) + Vector3.up * 0.9f, e, 0.13f, 0.04f); Mass(br, kind, e, 1.15f, 9, h, 0.5f); for (int j = 0; j < 3; j++) { Vector3 g = Out(i * 137.5f + (j - 1) * 45); Clump(br, kind, 1, e + g * 0.75f + Vector3.down * (0.85f + br.Rnd() * 0.4f), g, 1.25f, Vector3.up, (g + Vector3.up * 0.5f).normalized); } if ((i & 1) == 0) Mass(br, kind, a + d * (o * 0.45f) + Vector3.up * 1.3f, 1.0f, 7, h, 0.3f); }
            Mass(br, kind, new Vector3(0, 7.1f, 0), 1.2f, 11, h, 0.2f); Mass(br, kind, new Vector3(0.3f, 6.2f, 0.5f), 1.2f, 8, h, 0.2f);
        }
        else if (kind == "pine")
        {
            Tube(br, bark, new[] { new Vector3(0, -0.3f, 0), Vector3.zero, new Vector3(0, 0.35f, 0), new Vector3(0, 0.9f, 0), new Vector3(0, 3f, 0), new Vector3(0, 6f, 0), new Vector3(0, 8.3f, 0) }, new[] { 0.68f, 0.56f, 0.42f, 0.33f, 0.25f, 0.14f, 0.03f }, 9, 0.28f);
            const int T = 12; for (int t = 0; t < T; t++)
            {   // boughs in rough tiers, no two the same length, each sweeping down and out with a skirt of needles under it
                float u = t / (T - 1f), y = 1.9f + u * 6.7f, r = Mathf.Lerp(2.75f, 0.5f, Mathf.Pow(u, 0.9f)); int n = Mathf.RoundToInt(Mathf.Lerp(8, 4, u)); br.Turned("pineleaf", new Vector3(0, y - 0.45f, 0), Quaternion.identity, new[] { -0.1f, 0.12f, 0.8f }, new[] { r * 0.34f, r * 0.3f, 0.04f }, 6, 0.0001f, 0.0001f, false, 0.5f);
                for (int i = 0; i < n; i++)
                {
                    float o = r * (0.78f + br.Rnd() * 0.42f), lift = (br.Rnd() - 0.5f) * 0.45f * (1 - u * 0.6f); Vector3 d = Out(i * 360f / n + t * 53 + br.Rnd() * 22), dn = (d + Vector3.down * (0.62f - 0.2f * u)).normalized, side = Vector3.Cross(d, Vector3.up), f = (Vector3.Cross(side, dn).y < 0 ? -Vector3.Cross(side, dn) : Vector3.Cross(side, dn)).normalized, at = new Vector3(0, y + lift, 0); float s = o * 0.85f + 0.42f;
                    foreach (int e in new[] { -1, 1 }) Clump(br, kind, 2, at + dn * (o * 0.6f), (f + side * (e * 0.55f)).normalized, s, Vector3.ProjectOnPlane(-dn, (f + side * (e * 0.55f)).normalized).normalized, (d * 0.8f + Vector3.up).normalized);
                    Clump(br, kind, 1, at + dn * (o * 0.86f) + Vector3.down * 0.12f, (d + Vector3.up * 0.5f).normalized, s * 1.05f, Vector3.up, (d + Vector3.up * 0.7f).normalized); if (u < 0.85f) Clump(br, kind, 0, at + dn * (o * 0.42f) + side * (br.Rnd() - 0.5f), (d + Vector3.up * 0.7f).normalized, s, Vector3.up, (d + Vector3.up * 0.7f).normalized);
                }
            }
            for (int i = 0; i < 3; i++) { Clump(br, kind, 2, new Vector3(0, 9.0f, 0), Out(i * 60), 0.95f, Vector3.up, (Out(i * 60) + Vector3.up).normalized); Clump(br, kind, 2, new Vector3(0, 8.5f, 0), Out(i * 60 + 30), 1.2f, Vector3.up, (Out(i * 60) + Vector3.up).normalized); }
        }
        else if (kind == "apple")
        {
            Trunk9(0.27f, 0.10f, -0.3f, 0f, 0.3f, 0.7f, 1.2f, 1.7f); Vector3 k = new Vector3(0, 1.55f, 0), h = new Vector3(0, 2.7f, 0);
            for (int i = 0; i < 6; i++) { Vector3 d = Out(i * 60 + 8), e = k + d * (1.35f + (i & 1) * 0.15f) + Vector3.up * (0.75f + (i & 1) * 0.6f); Bough(br, bark, k, k + d * 0.8f + Vector3.up * 0.25f, e, 0.15f, 0.04f); Mass(br, kind, e, 0.85f, 11, h, 0); }
            Bough(br, bark, k, k + Vector3.up * 0.7f, k + Vector3.up * 1.8f, 0.16f, 0.05f); Mass(br, kind, new Vector3(0.1f, 3.65f, 0), 0.95f, 12, h, 0); Mass(br, kind, new Vector3(-0.1f, 2.85f, 0.1f), 1.0f, 8, h, 0);
        }
        else
        {   // the willow: a twisted trunk, boughs arching over, and the long strands hanging from them all round
            Trunk9(0.44f, 0.28f, -0.3f, 0f, 0.35f, 0.9f, 1.6f, 2.5f); Vector3 k = new Vector3(0.05f, 2.35f, -0.05f), h = new Vector3(0, 4.2f, 0);
            for (int i = 0; i < 8; i++)
            {
                Vector3 d = Out(i * 45 + 9); bool hi = (i & 1) == 0; float o = hi ? 1.7f : 2.5f, y = hi ? 5.3f : 4.5f; Vector3 e = new Vector3(0, y, 0) + d * o; Bough(br, bark, k, k + d * (o * 0.35f) + Vector3.up * (y - 1.7f), e, 0.22f, 0.05f);
                Mass(br, kind, e + Vector3.up * 0.1f, 1.0f, 6, h, 0.6f); for (int j = 0; j < 6; j++) { Vector3 g = Out(i * 45 + 9 + (j - 2.5f) * 17); float len = 2.3f + br.Rnd() * 1.1f; Vector3 top = e + g * (0.55f + br.Rnd() * 0.5f) - d * (j % 2 * 0.5f) + Vector3.up * 0.35f; Clump(br, kind, j % 3 == 2 ? 0 : 1, top + Vector3.down * (len * 0.46f), Quaternion.Euler(0, (br.Rnd() - 0.5f) * 60, 0) * g, len, Vector3.up, (g + Vector3.up * 0.55f).normalized); }
            }
            Bough(br, bark, k, k + Vector3.up * 1.6f, new Vector3(0.1f, 5.7f, 0), 0.25f, 0.07f); Mass(br, kind, new Vector3(0, 5.95f, 0), 1.15f, 10, h, 0.2f); for (int j = 0; j < 9; j++) { Vector3 g = Out(j * 40); Clump(br, kind, j % 2, new Vector3(0, 5.0f, 0) + g * 1.0f, g, 2.1f, Vector3.up, (g + Vector3.up * 0.8f).normalized); }
        }
    }
    // the artist's own picture of the tree, on two crossed cards (the phone's Hearthvale still uses it)
    static void PaintFarTree(Brush br, string kind) { foreach (var g in Grove) if (g.name == kind) for (int i = 0; i < 4; i++) { Vector3 f = Quaternion.Euler(0, i * 90 + 20, 0) * Vector3.forward; if (i < 2) br.Card("tree" + kind, Vector3.up * (g.tall / 2 - 0.05f), f, g.tall * g.wide, g.tall, null, 0, 0, 1, 1, (f * 0.5f + Vector3.up * 0.8f).normalized); } }

    // his picture of the built tree, from eight sides (Tools/art/valley/views.py takes them): half the width of what's in it, the height of its middle, the
    // tree's top, how wide it is about its trunk, and the height of the heart its leaves are lit from (below 0: a pine, lit from its trunk), and how much the picture is dimmed to stand as bright as the tree (measured with the sun all round)
    static readonly Dictionary<string, float[]> Views = new Dictionary<string, float[]>
    {
        { "oak", new[] { 4.0118f, 3.5787f, 7.39f, 3.767f, 4.6f, 0.802f } }, { "birch", new[] { 4.4496f, 4.0129f, 8.24f, 3.61f, 5f, 0.765f } }, { "pine", new[] { 5.0856f, 4.6437f, 9.475f, 3.537f, -1f, 0.736f } },
        { "apple", new[] { 2.5596f, 2.1384f, 4.57f, 2.471f, 2.7f, 0.827f } }, { "willow", new[] { 4.5883f, 2.7861f, 7.145f, 4.455f, 4.2f, 0.77f } },
    };
    static Material TreePaint(string kind, string tex)   // the picture, in the paint that lets a tree dissolve (Shaders/LuminarTree)
    {
        var plain = Painted(tex); var shader = Shader.Find("Luminar/Tree"); if (shader == null) return plain; string path = $"{Root}/Materials/Tree {kind} {tex}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); } m.shader = shader; var v = Views[kind]; m.SetTexture("_BaseMap", plain.mainTexture); m.SetFloat("_Cutoff", valleyCut.Contains(tex) ? 0.45f : 0f);
        m.SetFloat("_Size", Mathf.Max(v[2], v[3] * 2f)); m.SetFloat("_Centre", v[2] * 0.5f); m.SetVector("_Round", new Vector4(v[4], v[3], v[5], 0)); m.SetVector("_Swap", new Vector4(0.155f, 0.12f, 0, 0)); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
    }
    static GameObject PaintedTreePrefab(string kind, float colliderR)
    {
        // three makings of it: the whole tree; the whole tree and its picture, one dissolving into the other; the picture alone
        string dir = $"{WorldDir}/Generated/Trees"; var go = new GameObject("Painted " + kind); var v = Views[kind]; var shown = new Renderer[3]; bool fades = Shader.Find("Luminar/Tree") != null;
        for (int step = 0; step < 3; step++)
        {
            var subs = new List<CombineInstance>(); var mats = new List<Material>();
            void Add(string tex, Mesh m, float part, float picture) { var parts = new List<Vector2>(); for (int i = 0; i < m.vertexCount; i++) parts.Add(new Vector2(part, picture)); m.SetUVs(1, parts); subs.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity }); mats.Add(TreePaint(kind, tex)); }
            var br = new Brush(); if (step < 2) PaintTree(br, kind); else if (!fades) PaintFarTree(br, kind); foreach (var (tex, m) in br.Meshes()) Add(tex, m, step == 1 ? 1f : 0f, 0f);
            if (step > 0 && fades)
            {
                float h = v[0], y = v[1]; var q = new Mesh(); q.SetVertices(new List<Vector3> { new Vector3(-h, y - h, 0), new Vector3(-h, y + h, 0), new Vector3(h, y + h, 0), new Vector3(h, y - h, 0) }); q.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
                q.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }); q.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0); Add("views" + kind, q, step == 1 ? 2f : 0f, 1f);
            }
            string what = step == 0 ? "" : step == 1 ? " between" : " far"; var mesh = new Mesh { name = $"Painted {kind}{what}" }; mesh.CombineMeshes(subs.ToArray(), false, false); mesh.bounds = new Bounds(new Vector3(0, v[2] * 0.5f, 0), new Vector3(v[3] * 2f, v[2], v[3] * 2f));   // (the picture turns, so it needs room all round)
            string path = $"{dir}/Painted_{kind}{what.Replace(' ', '_')}.asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(mesh, path);
            var g = go; if (step > 0) { g = new GameObject(step == 1 ? "Between" : "Far"); g.transform.SetParent(go.transform, false); }
            g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = mats.ToArray(); if (step > 0) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; shown[step] = r;
        }
        // the middle one is up a little before the dissolving starts and stays a little after it's done (TreePaint: _Swap)
        var lods = go.AddComponent<LODGroup>(); lods.SetLODs(new[] { new LOD(0.16f, new[] { shown[0] }), new LOD(0.115f, new[] { shown[1] }), new LOD(0.007f, new[] { shown[2] }) }); lods.RecalculateBounds();
        var cap = go.AddComponent<CapsuleCollider>(); cap.radius = colliderR; cap.height = 3f; cap.center = new Vector3(0, 1.5f, 0);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/Painted_{kind}.prefab"); Object.DestroyImmediate(go); return prefab;
    }
    static Vector3 GroveCentre() { string p = $"{WorldDir}/Villages/hearthvale.json"; if (!File.Exists(p)) return new Vector3(1e6f, 0, 1e6f); var c = JsonUtility.FromJson<VillageLayout>(File.ReadAllText(p)).centre; return new Vector3(c[0], 0, c[2]); }
}
