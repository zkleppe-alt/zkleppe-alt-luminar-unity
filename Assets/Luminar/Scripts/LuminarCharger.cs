using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// A tournament horse: Quaternius's horse (CC0) with its own gallop, in a caparison, from Resources/Hunt/horse.bytes (made by
// Tools/art/horse.py). Every point keeps a zone, so its coat and its cloth take any colours. Also the joust's shield and lance.
public sealed class LuminarCharger
{
    sealed class Clip { public float d; public int n; public short[] m; }
    static bool loaded; static Vector3[] V; static Color[] C; static byte[] Z; static BoneWeight[] W; static int[] T; static int joints, seatAt; static readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();
    static readonly Dictionary<string, string[]> Coats = new Dictionary<string, string[]> { ["bay"] = new[] { "#7a4a2a", "#4a2c1a", "#9a6a40", "#1c1614" }, ["grey"] = new[] { "#c4c0b8", "#8a8680", "#e0dcd4", "#5a5650" }, ["black"] = new[] { "#2e2a2c", "#1c191c", "#4a4448", "#0e0c0e" }, ["chestnut"] = new[] { "#9a5226", "#6e3818", "#c08048", "#b8783c" }, ["white"] = new[] { "#ece8de", "#c8c2b6", "#f8f4ec", "#d8d0c0" } };
    public static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out Color c) ? c : Color.white;

    static void Load()
    {
        loaded = true; var a = Resources.Load<TextAsset>("Hunt/horse"); if (a == null) { Debug.LogWarning("[Luminar] Resources/Hunt/horse.bytes is missing: no chargers."); return; }
        using (var r = new BinaryReader(new MemoryStream(a.bytes)))
        {
            r.ReadBytes(4); int n = r.ReadInt32(), t = r.ReadInt32(); joints = r.ReadInt32(); float lim = r.ReadSingle(); r.ReadSingle(); seatAt = r.ReadInt32(); int cs = r.ReadInt32(); V = new Vector3[n]; C = new Color[n]; W = new BoneWeight[n]; T = new int[t];
            for (int i = 0; i < n; i++) V[i] = new Vector3(-r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) * (lim / 32767f); for (int i = 0; i < n; i++) C[i] = new Color(r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f); Z = r.ReadBytes(n);
            for (int i = 0; i < n; i++) { W[i].boneIndex0 = r.ReadByte(); W[i].boneIndex1 = r.ReadByte(); W[i].boneIndex2 = r.ReadByte(); W[i].boneIndex3 = r.ReadByte(); }
            for (int i = 0; i < n; i++) { float p = r.ReadByte(), q = r.ReadByte(), s = r.ReadByte(), u = r.ReadByte(), all = Mathf.Max(1f, p + q + s + u); W[i].weight0 = p / all; W[i].weight1 = q / all; W[i].weight2 = s / all; W[i].weight3 = u / all; }
            for (int i = 0; i < t; i += 3) { T[i] = r.ReadUInt16(); T[i + 2] = r.ReadUInt16(); T[i + 1] = r.ReadUInt16(); }
            for (int c = 0; c < cs; c++) { int l = r.ReadUInt16(); string name = Encoding.ASCII.GetString(r.ReadBytes(l)); var k = new Clip { d = r.ReadSingle(), n = r.ReadInt32() }; k.m = new short[k.n * joints * 12]; for (int i = 0; i < k.m.Length; i++) k.m[i] = r.ReadInt16(); clips[name] = k; }
        }
    }

    public readonly GameObject go; readonly Transform[] bones; readonly Mesh mesh; string clip = "idle", was; float at, wasAt, fade = 1f; public float Phase { get; private set; }
    public LuminarCharger(string name, Transform under)
    {
        if (!loaded) Load(); go = new GameObject(name); go.transform.SetParent(under, false); if (V == null) return; bones = new Transform[joints]; for (int i = 0; i < joints; i++) { bones[i] = new GameObject("J" + i).transform; bones[i].SetParent(go.transform, false); }
        // both sides of the cloth are seen: every face again, the other way out
        int n = V.Length; var v = new Vector3[n * 2]; var w = new BoneWeight[n * 2]; V.CopyTo(v, 0); V.CopyTo(v, n); W.CopyTo(w, 0); W.CopyTo(w, n); var t = new List<int>(T); for (int i = 0; i < T.Length; i += 3) if (Z[T[i]] >= 5) { t.Add(T[i] + n); t.Add(T[i + 2] + n); t.Add(T[i + 1] + n); }
        var pose = new Matrix4x4[joints]; for (int i = 0; i < joints; i++) pose[i] = Matrix4x4.identity; mesh = new Mesh { name = name, vertices = v, boneWeights = w, bindposes = pose, triangles = t.ToArray() }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var skin = new GameObject("Skin"); skin.transform.SetParent(go.transform, false); var s = skin.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = mesh; s.sharedMaterial = LuminarHuntArt.Painted; s.bones = bones; s.rootBone = go.transform; s.localBounds = new Bounds(new Vector3(0, 1.2f, 0), new Vector3(3f, 3.5f, 5f)); at = Random.value;
    }
    public void Dress(string coat, string a, string b)
    {
        if (mesh == null) return; var q = Coats.TryGetValue(coat, out var l) ? l : Coats["bay"]; int n = V.Length; var uv = new Vector2[n * 2]; Vector2 A = LuminarHuntArt.Uv(Hex(a)), B = LuminarHuntArt.Uv(Hex(b)); var k = new Vector2[4]; for (int i = 0; i < 4; i++) k[i] = LuminarHuntArt.Uv(Hex(q[i]));
        for (int i = 0; i < n; i++) uv[i] = uv[i + n] = Z[i] == 5 ? A : Z[i] == 6 ? B : Z[i] > 0 ? k[Z[i] - 1] : LuminarHuntArt.Uv(C[i]); mesh.uv = uv; LuminarHuntArt.Settle();
    }
    void Joint(Clip c, float time, int j, out Vector3 p, out Quaternion q, out float s)
    {
        float f = Mathf.Repeat(time, c.d) / c.d * (c.n - 1); int i = (int)f; float u = f - i; int a = (i * joints + j) * 12, b = (Mathf.Min(c.n - 1, i + 1) * joints + j) * 12; float M(int k) => (c.m[a + k] * (1f - u) + c.m[b + k] * u) * 0.001f;
        p = new Vector3(-M(3), M(7), M(11)); Vector3 up = new Vector3(-M(1), M(5), M(9)), fwd = new Vector3(-M(2), M(6), M(10)); s = up.magnitude; q = s > 1e-5f ? Quaternion.LookRotation(fwd, up) : Quaternion.identity;
    }
    public void Tick(float dt, float speed)
    {
        if (bones == null) return; string want = speed > 4f ? "run" : speed > 0.3f ? "walk" : "idle"; if (want != clip) { was = clip; wasAt = at; clip = want; fade = 0f; if (want == "run") at = 0f; } fade = Mathf.Min(1f, fade + dt * 4f); var c = clips[clip]; at += dt * (clip == "run" ? speed / 11.5f : clip == "walk" ? speed / 1.6f : 1f); Phase = Mathf.Repeat(at, c.d) / c.d; var o = was != null && fade < 1f ? clips[was] : null;
        for (int j = 0; j < joints; j++) { Joint(c, at, j, out var p, out var q, out var s); if (o != null) { Joint(o, wasAt, j, out var p0, out var q0, out var s0); p = Vector3.Lerp(p0, p, fade); q = Quaternion.Slerp(q0, q, fade); s = Mathf.Lerp(s0, s, fade); } bones[j].localPosition = p; bones[j].localRotation = q; bones[j].localScale = Vector3.one * s; }
    }
    // the saddle, in the world, as his back rises and falls
    public Vector3 Saddle { get { if (bones == null) return go.transform.position + Vector3.up * 1.6f; var w = W[seatAt]; Vector3 v = V[seatAt], p = bones[w.boneIndex0].TransformPoint(v) * w.weight0 + bones[w.boneIndex1].TransformPoint(v) * w.weight1 + bones[w.boneIndex2].TransformPoint(v) * w.weight2 + bones[w.boneIndex3].TransformPoint(v) * w.weight3; Vector3 l = go.transform.InverseTransformPoint(p); l.x = 0f; return go.transform.TransformPoint(l); } }

    static int Rgb(string h) { var c = Hex(h); return Mathf.RoundToInt(c.r * 255) << 16 | Mathf.RoundToInt(c.g * 255) << 8 | Mathf.RoundToInt(c.b * 255); }
    // a heater shield: curved, quartered in his colours, a gold rim and boss; its face looks along its +z
    public static GameObject Shield(Transform under, string a, string b, bool plain = false)   // plain: one colour and no boss, for the duel's crests
    {
        const float W = 0.33f, H = 0.42f; const int n = 12; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); Vector2 A = LuminarHuntArt.Uv(Hex(a)), B = LuminarHuntArt.Uv(Hex(b)), G = LuminarHuntArt.Uv(Hex("#d8b24a")); LuminarHuntArt.Settle();
        Vector3 At(float x, float y) { float half = y > -0.1f ? W : W * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow((-0.1f - y) / 0.9f, 1.7f)), 0.8f); return new Vector3(x * half, y * H, 0.07f * (1f - x * x)); }
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
        {
            float x0 = i / (float)n * 2 - 1, x1 = (i + 1f) / n * 2 - 1, y0 = j / (float)n * 2 - 1, y1 = (j + 1f) / n * 2 - 1; bool edge = Mathf.Max(Mathf.Abs(x0 + x1) / 2, Mathf.Abs(y0 + y1) / 2) > 0.88f; Vector2 c = edge ? G : !plain && (Mathf.Abs(x0 + x1) < 0.34f || Mathf.Abs(y0 + y1 - 0.4f) < 0.3f) ? B : A;
            for (int back = 0; back < 2; back++) { int s = v.Count; v.Add(At(x0, y0)); v.Add(At(x1, y0)); v.Add(At(x0, y1)); v.Add(At(x1, y1)); for (int k = 0; k < 4; k++) uv.Add(c); if (back == 0) t.AddRange(new[] { s, s + 1, s + 2, s + 1, s + 3, s + 2 }); else t.AddRange(new[] { s, s + 2, s + 1, s + 1, s + 2, s + 3 }); }
        }
        var m = new Mesh { name = "Shield", vertices = v.ToArray(), uv = uv.ToArray(), triangles = t.ToArray() }; m.RecalculateNormals(); m.RecalculateBounds(); var g = LuminarHuntArt.Put("Shield", under, m); if (!plain) LuminarHuntArt.Put("Boss", g.transform, new LuminarHuntArt.Shape().Ball(0xffe08a, new Vector3(0, 0, 0.075f), new Vector3(0.12f, 0.12f, 0.05f)).Mesh("Boss")); return g;
    }
    // a lance along +z from the hand: grip, steel guard, the striped shaft and its crown; and what's left when it breaks
    public const float LanceLength = 2.75f;
    public static GameObject Lance(Transform under, string wood, string stripe)
    {
        var g = new GameObject("Lance"); g.transform.SetParent(under, false); int w = Rgb(wood), s = Rgb(stripe); const int n = 13; var lie = new Vector3(90, 0, 0);
        LuminarHuntArt.Shape Make(int k) { var sh = new LuminarHuntArt.Shape().Rod(w, new Vector3(0, 0, -0.36f), 0.045f, 0.024f, 0.55f, lie, 8).Rod(0xb8bec8, new Vector3(0, 0, 0.13f), 0.05f, 0.15f, 0.17f, lie, 12); float d = (LanceLength - 0.2f) / n; for (int i = 0; i < k; i++) { float r = 0.040f - i * 0.0012f; sh.Rod(i % 2 == 1 ? s : w, new Vector3(0, 0, 0.2f + (i + 0.5f) * d), r, r - 0.0012f, d, lie, 8); } return sh; }
        var whole = Make(n).Rod(0xc8ced6, new Vector3(0, 0, LanceLength), 0.03f, 0.03f, 0.05f, lie, 8); for (int i = 0; i < 3; i++) whole.Rod(0xc8ced6, new Vector3(Mathf.Cos(i * 2.1f) * 0.024f, Mathf.Sin(i * 2.1f) * 0.024f, LanceLength + 0.05f), 0.014f, 0f, 0.06f, lie, 5);
        LuminarHuntArt.Put("Whole", g.transform, whole.Mesh("Lance")); LuminarHuntArt.Put("Stump", g.transform, Make(3).Mesh("Broken Lance")).SetActive(false); return g;
    }
}
