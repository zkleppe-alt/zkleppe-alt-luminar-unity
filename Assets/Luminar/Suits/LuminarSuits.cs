using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

// The artist's suits of armor, as they come from Resources/Suits (Tools/unity/suits.py makes those from the phone's own, Web/forge/wraps):
// <key>.bytes is the shape, already turned to Unity's hand; <key>_paint and <key>_form are its two pictures.
public static class LuminarSuits
{
    // what he can wear, in the order the artist drew them; then the folk who wear only their own
    public static readonly (string key, string name)[] List = {
        ("azure", "Luminar Knight"), ("plated", "Luminar Knight, in plate"), ("crimson", "Crimson Laurel"), ("forest", "Forest Stag"), ("sable", "Sable Owl"), ("argent", "Argent Wing"), ("gilt", "Sunfall Gilt"), ("stormward", "Stormward"), ("fallen", "The Fallen"), ("champion", "Lion Champion"),
        ("ranger", "Ranger of the Fold"), ("deepwater", "Deepwater"), ("gideon", "Gideon"), ("wyrm", "Wyrm"), ("guardian", "Bear Guardian"), ("winter", "Winter Wolf"), ("robby", "Robby's Demise"), ("glory", "The Armor of God"),
        ("striker", "The Striker"), ("bulwark", "The Guardian"), ("psalmist", "The Psalmist") };
    public static bool Known(string key) => Array.Exists(List, s => s.key == key);
    public static string Name(string key) { foreach (var s in List) if (s.key == key) return s.name; return "The old armor"; }
    // what the knights of the lists ride and fight in, by who they are (and, in the melee, by whose side they're on)
    public static string Of(string who) { switch (who) { case "bart": return "forest"; case "aldous": case "apprentices": return "deepwater"; case "brannoc": case "red": return "crimson"; case "percival": return "stormward"; case "isolde": return "argent"; case "violet": case "cordelia": return "sable"; case "lionel": return "champion"; case "guard": case "champion": return "gilt"; default: return "gideon"; } }
    static float Build(string key) => key == "thrall" || key == "priest" ? 0f : 1f;   // lean, or strong

    // the joints it is hung on, and where they stand at rest (his left is -x)
    public static readonly string[] Joints = { "pelvis", "spine_02", "spine_03", "Head", "upperarm_l", "lowerarm_l", "hand_l", "upperarm_r", "lowerarm_r", "hand_r", "thigh_l", "calf_l", "foot_l", "thigh_r", "calf_r", "foot_r", "half_l", "half_r", "cape", "cape2", "fing_l", "tip_l", "thumb_l", "fing_r", "tip_r", "thumb_r" };
    public static readonly int[] Parent = { -1, 0, 1, 2, 2, 4, 5, 2, 7, 8, 0, 10, 11, 0, 13, 14, 2, 2, 2, 18, 6, 20, 6, 9, 23, 9 };
    public static readonly Vector3[] At = { new Vector3(0f, 0.9599f, -0.0384f), new Vector3(0f, 1.1641f, 0.0035f), new Vector3(0f, 1.3073f, 0.0067f), new Vector3(0f, 1.5653f, -0.015f), new Vector3(-0.2454f, 1.4257f, 0f), new Vector3(-0.2582f, 1.1376f, 0f), new Vector3(-0.2625f, 0.8761f, 0.0213f), new Vector3(0.2454f, 1.4257f, 0f), new Vector3(0.2582f, 1.1376f, 0f), new Vector3(0.2625f, 0.8761f, 0.0213f), new Vector3(-0.1051f, 0.9668f, 0f), new Vector3(-0.1051f, 0.5826f, 0f), new Vector3(-0.1051f, 0.175f, 0f), new Vector3(0.1051f, 0.9668f, 0f), new Vector3(0.1051f, 0.5826f, 0f), new Vector3(0.1051f, 0.175f, 0f), new Vector3(-0.2454f, 1.4257f, 0f), new Vector3(0.2454f, 1.4257f, 0f), new Vector3(0f, 1.3126f, -0.1387f), new Vector3(0f, 0.8324f, -0.1387f), new Vector3(-0.2595f, 0.775f, 0.0395f), new Vector3(-0.2588f, 0.7434f, 0.0408f), new Vector3(-0.2394f, 0.8475f, 0.0601f), new Vector3(0.2595f, 0.775f, 0.0395f), new Vector3(0.2588f, 0.7434f, 0.0408f), new Vector3(0.2394f, 0.8475f, 0.0601f) };

    public sealed class Suit
    {
        public string key; public Mesh body, cloth, sword, scabbard; public Texture2D paint, form; public float steel, arm, leg; public bool real; public List<LuminarCloth.Sheet> sheets = new List<LuminarCloth.Sheet>(); public Vector3[] softP, softN; public float[] rawP, rawN; public byte[] kind; public LuminarCloth.Tied tied; public bool sways;
        public readonly Dictionary<string, int[]> parts = new Dictionary<string, int[]>();
    }
    static readonly Dictionary<string, Suit> got = new Dictionary<string, Suit>(); static Shader shader;
    public static Shader Painted { get { if (shader == null) shader = Resources.Load<Shader>("Suits/LuminarPainted"); return shader; } }
    public static bool Ready => Painted != null;

    public static Suit Get(string key)
    {
        if (string.IsNullOrEmpty(key)) return null; if (got.TryGetValue(key, out var s) && (s == null || s.body != null)) return s;
        var a = Resources.Load<TextAsset>("Suits/" + key); if (a == null) { Debug.LogWarning($"[Luminar] Resources/Suits/{key}.bytes is missing: that suit can't be worn."); return got[key] = null; }
        s = Read(key, a.bytes); s.paint = Picture(key + "_paint", false); s.form = Picture(key + "_form", true); Resources.UnloadAsset(a); return got[key] = s;
    }
    static Texture2D Picture(string name, bool plain) { var a = Resources.Load<TextAsset>("Suits/" + name); if (a == null) return null; var t = new Texture2D(2, 2, TextureFormat.RGB24, true, plain) { name = name, anisoLevel = 4, wrapMode = TextureWrapMode.Clamp }; t.LoadImage(a.bytes, true); Resources.UnloadAsset(a); return t; }

    static Suit Read(string key, byte[] packed)
    {
        byte[] b; using (var z = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress)) using (var m = new MemoryStream()) { z.CopyTo(m); b = m.ToArray(); }
        int at = 8; float k = Build(key); var s = new Suit { key = key };   // LSUT, then 1, or 2 for those painted from life
        int Int() { int v = BitConverter.ToInt32(b, at); at += 4; return v; } float F() { float v = BitConverter.ToSingle(b, at); at += 4; return v; } byte B() => b[at++];
        short[] Shorts(int n) { var o = new short[n]; Buffer.BlockCopy(b, at, o, 0, n * 2); at += n * 2; return o; } ushort[] Words(int n) { var o = new ushort[n]; Buffer.BlockCopy(b, at, o, 0, n * 2); at += n * 2; return o; }
        int[] Tris(int add = 0) { var w = Words(Int()); var o = new int[w.Length]; for (int i = 0; i < o.Length; i++) o[i] = w[i] + add; return o; }
        Vector3[] Points(int n, bool two) { var p = Shorts(n * 3); var q = two ? Shorts(n * 3) : null; var o = new Vector3[n]; for (int i = 0; i < n; i++) { int j = i * 3; Vector3 v = new Vector3(p[j], p[j + 1], p[j + 2]); if (q != null) v += (new Vector3(q[j], q[j + 1], q[j + 2]) - v) * k; o[i] = v / 8000f; } return o; }
        Vector3 Way() { var v = new Vector3((sbyte)b[at], (sbyte)b[at + 1], (sbyte)b[at + 2]) / 127f; at += 3; return v; }

        s.real = BitConverter.ToInt32(b, 4) == 2; s.steel = F(); s.arm = F() * k; s.leg = F() * k; int nv = Int(); bool Q = B() == 1, Y = B() == 1; var P = new List<Vector3>(Points(nv, Q)); var N = new List<Vector3>(nv); for (int i = 0; i < nv; i++) N.Add(Way());
        var U = new List<Vector2>(nv); var uw = Words(nv * 2); for (int i = 0; i < nv; i++) U.Add(new Vector2(uw[i * 2] / 65535f, uw[i * 2 + 1] / 65535f)); int si = at, sw = at + nv * 4; at += nv * 8; var W = new List<BoneWeight>(nv);
        void Weight(int i, int from, int by) { int j = from + i * 4, w = by + i * 4; float all = Mathf.Max(1f, b[w] + b[w + 1] + b[w + 2] + b[w + 3]); W.Add(new BoneWeight { boneIndex0 = b[j], boneIndex1 = b[j + 1], boneIndex2 = b[j + 2], boneIndex3 = b[j + 3], weight0 = b[w] / all, weight1 = b[w + 1] / all, weight2 = b[w + 2] / all, weight3 = b[w + 3] / all }); }
        for (int i = 0; i < nv; i++) Weight(i, si, sw); var S = new List<Vector2>(nv); for (int i = 0; i < nv; i++) S.Add(new Vector2(Y ? b[at + i] / 255f : 0f, 0f)); if (Y) at += nv; s.sways = Y; var T = Tris();

        int ns = Int(); bool SQ = B() == 1; if (ns > 0)
        {
            s.softP = Points(ns, SQ); s.softN = new Vector3[ns]; for (int i = 0; i < ns; i++) s.softN[i] = Way(); var su = Words(ns * 2); var uv = new Vector2[ns]; for (int i = 0; i < ns; i++) uv[i] = new Vector2(su[i * 2] / 65535f, su[i * 2 + 1] / 65535f); s.kind = new byte[ns]; Buffer.BlockCopy(b, at, s.kind, 0, ns); at += ns;
            s.cloth = new Mesh { name = key + " cloth", vertices = s.softP, normals = s.softN, uv = uv }; s.cloth.triangles = Tris(); s.cloth.bounds = new Bounds(new Vector3(0, 1, 0), Vector3.one * 5f); s.rawP = Flat(s.softP); s.rawN = Flat(s.softN);
        }
        for (int i = 0, n = Int(); i < n; i++)
        {
            var h = new LuminarCloth.Sheet { kind = B(), side = (sbyte)B(), bone = B(), pin = B(), nu = B(), nv = B(), fur = B() == 1, pad = F() }; int c = (h.nu + 1) * (h.nv + 1) * 3; h.g = new float[c]; for (int j = 0; j < c; j++) h.g[j] = F(); for (int j = 0; j < c; j++) h.g[j] += (F() - h.g[j]) * k; s.sheets.Add(h);
        }
        var blade = Tris(); var scab = Tris(); for (int i = 0, n = Int(); i < n; i++) { int l = B(); string name = System.Text.Encoding.UTF8.GetString(b, at, l); at += l; var r = new int[Int()]; for (int j = 0; j < r.Length; j++) r[j] = Int(); s.parts[name] = r; }
        s.sword = Part(key + " sword", blade, P, N, U); s.scabbard = Part(key + " scabbard", scab, P, N, U);

        // his hands go on the same skin, coloured by the point
        int nh = Int(); for (int i = 0; i < nh; i++) P.Add(new Vector3(F(), F(), F())); for (int i = 0; i < nh; i++) N.Add(Way()); var C = new Color32[nv + nh]; for (int i = 0; i < nv; i++) C[i] = new Color32(255, 255, 255, 255); for (int i = 0; i < nh; i++) { C[nv + i] = new Color32(b[at], b[at + 1], b[at + 2], 255); at += 3; U.Add(Vector2.zero); S.Add(Vector2.zero); }
        si = at; sw = at + nh * 4; at += nh * 8; for (int i = 0; i < nh; i++) Weight(i, si, sw); var H = Tris(nv);
        var pose = new Matrix4x4[At.Length]; for (int i = 0; i < pose.Length; i++) pose[i] = Matrix4x4.Translate(-At[i]);
        var e = s.body = new Mesh { name = key, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; e.SetVertices(P); e.SetNormals(N); e.SetUVs(0, U); e.SetUVs(1, S); e.colors32 = C; e.boneWeights = W.ToArray(); e.bindposes = pose; e.subMeshCount = 2; e.SetTriangles(T, 0); e.SetTriangles(H, 1); e.RecalculateBounds(); return s;
    }
    static float[] Flat(Vector3[] v) { var o = new float[v.Length * 3]; for (int i = 0; i < v.Length; i++) { o[i * 3] = v[i].x; o[i * 3 + 1] = v[i].y; o[i * 3 + 2] = v[i].z; } return o; }
    // his own sword and scabbard, painted with the rest
    static Mesh Part(string name, int[] t, List<Vector3> P, List<Vector3> N, List<Vector2> U)
    {
        if (t.Length == 0) return null; var to = new Dictionary<int, int>(); var p = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var o = new int[t.Length]; for (int i = 0; i < t.Length; i++) { if (!to.TryGetValue(t[i], out int j)) { j = to[t[i]] = p.Count; p.Add(P[t[i]]); n.Add(N[t[i]]); u.Add(U[t[i]]); } o[i] = j; }
        var m = new Mesh { name = name }; m.SetVertices(p); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(o, 0); m.RecalculateBounds(); return m;
    }

    // the paint and ink for one who wears it (his own, for his plume swings by itself)
    public static Material Skin(Suit s, bool hands = false)
    {
        var m = new Material(Painted) { name = s.key + (hands ? " hands" : "") }; m.SetTexture("_Paint", s.paint); m.SetTexture("_Form", s.form); if (s.real) { m.SetFloat("_Real", 1f); m.SetFloat("_Ink", 0.0011f); } if (hands) { m.SetFloat("_Bare", 1f); m.SetFloat("_Steel", s.steel); m.SetFloat("_Ink", 0f); } return m;
    }
}
