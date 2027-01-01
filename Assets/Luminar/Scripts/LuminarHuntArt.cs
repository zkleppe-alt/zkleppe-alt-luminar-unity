using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using R = LuminarHuntRules;

// What the hunt looks like, made when it's needed (nothing to place in a scene): the stag and the doe (Quaternius, CC0, from
// Resources/Hunt/animals.bytes, made by Tools/art/animals.py) on their own joints with their own walk, run, graze and fall;
// the rabbit and the grouse from simple shapes; the bow and its arrows; sticks, tracks and the campfire.
// Colours by the point go into one small palette picture, so the ordinary lit material draws them all.
public static class LuminarHuntArt
{
    // ---------- one material, and its palette ----------
    const int Side = 64; static Texture2D palette; static Material painted, pale; static readonly Dictionary<int, int> slot = new Dictionary<int, int>(); static bool dirty;
    static Material Lit() { var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"); var m = new Material(sh); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.12f); return m; }
    public static Material Painted { get { if (painted == null) { slot.Clear(); palette = new Texture2D(Side, Side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; painted = Lit(); painted.mainTexture = palette; } return painted; } }
    static Material Pale { get { if (pale == null) { pale = new Material(Painted); pale.EnableKeyword("_EMISSION"); if (pale.HasProperty("_EmissionColor")) pale.SetColor("_EmissionColor", new Color(0.30f, 0.32f, 0.30f)); } return pale; } }
    internal static Vector2 Uv(Color c)
    {
        var _ = Painted; int r = Mathf.RoundToInt(Mathf.Clamp01(c.r) * 31), g = Mathf.RoundToInt(Mathf.Clamp01(c.g) * 31), b = Mathf.RoundToInt(Mathf.Clamp01(c.b) * 31), k = r << 10 | g << 5 | b;
        if (!slot.TryGetValue(k, out int i)) { i = Mathf.Min(slot.Count, Side * Side - 1); slot[k] = i; palette.SetPixel(i % Side, i / Side, new Color(r / 31f, g / 31f, b / 31f)); dirty = true; }
        return new Vector2((i % Side + 0.5f) / Side, (i / Side + 0.5f) / Side);
    }
    internal static void Settle() { if (dirty && palette != null) { palette.Apply(false); dirty = false; } }

    // ---------- simple shapes, glued into one mesh ----------
    public sealed class Shape
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> t = new List<int>();
        static Color Hex(int h) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f);
        void Tri(int a, int b, int c, Vector3 mid) { Vector3 f = Vector3.Cross(v[b] - v[a], v[c] - v[a]), o = (v[a] + v[b] + v[c]) / 3f - mid; t.Add(a); if (Vector3.Dot(f, o) >= 0f) { t.Add(b); t.Add(c); } else { t.Add(c); t.Add(b); } }   // outward, whichever way it was listed
        public Shape Ball(int col, Vector3 at, Vector3 size, Vector3 turn = default, float top = 0f, int w = 10, int h = 7)
        {
            int s = v.Count; var q = Quaternion.Euler(turn); Color c = Hex(col);
            for (int j = 0; j <= h; j++) for (int i = 0; i <= w; i++) { float a = i * 2f * Mathf.PI / w, b = j * Mathf.PI / h; var p = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)); v.Add(at + q * Vector3.Scale(p, size)); Vector3 nn = q * new Vector3(p.x / size.x, p.y / size.y, p.z / size.z).normalized; n.Add(nn); uv.Add(Uv(c * (1f + top * nn.y))); }
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { int a = s + j * (w + 1) + i, b = a + w + 1; if (j > 0) Tri(a, a + 1, b, at); if (j < h - 1) Tri(a + 1, b + 1, b, at); }
            return this;
        }
        // a rod, a cone (one end 0) or a disc, standing on y, about its middle
        public Shape Rod(int col, Vector3 at, float r0, float r1, float len, Vector3 turn = default, int w = 7, float flat = 1f)
        {
            var q = Quaternion.Euler(turn); Color c = Hex(col); Vector2 u = Uv(c); Vector3 P(float r, float y, float a) => at + q * new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r * flat);
            for (int i = 0; i < w; i++) { float a = i * 2f * Mathf.PI / w, b = (i + 1) * 2f * Mathf.PI / w; int s = v.Count; Vector3 na = q * new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a) / flat).normalized, nb = q * new Vector3(Mathf.Cos(b), 0.05f, Mathf.Sin(b) / flat).normalized;
                v.Add(P(r0, -len / 2, a)); v.Add(P(r0, -len / 2, b)); v.Add(P(r1, len / 2, a)); v.Add(P(r1, len / 2, b)); n.Add(na); n.Add(nb); n.Add(na); n.Add(nb); for (int k = 0; k < 4; k++) uv.Add(u); if (r0 > 0f) Tri(s, s + 1, s + 2, at); if (r1 > 0f) Tri(s + 1, s + 3, s + 2, at);
                foreach (float e in new[] { -1f, 1f }) { float r = e < 0 ? r0 : r1; if (r <= 0f) continue; s = v.Count; v.Add(at + q * new Vector3(0, e * len / 2, 0)); v.Add(P(r, e * len / 2, a)); v.Add(P(r, e * len / 2, b)); for (int k = 0; k < 3; k++) { n.Add(q * new Vector3(0, e, 0)); uv.Add(u); } Tri(s, s + 1, s + 2, at); } }
            return this;
        }
        public Shape Box(int col, Vector3 at, Vector3 size, Vector3 turn = default)
        {
            var q = Quaternion.Euler(turn); Vector2 u = Uv(Hex(col));
            foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back }) { Vector3 a = Mathf.Abs(d.y) > 0.5f ? Vector3.right : Vector3.up, b = Vector3.Cross(d, a); int s = v.Count; foreach (var (i, j) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) { v.Add(at + q * Vector3.Scale((d + a * i + b * j) * 0.5f, size)); n.Add(q * d); uv.Add(u); } Tri(s, s + 1, s + 2, at); Tri(s + 1, s + 3, s + 2, at); }
            return this;
        }
        public Mesh Mesh(string name) { Settle(); var m = new Mesh { name = name, vertices = v.ToArray(), normals = n.ToArray(), uv = uv.ToArray(), triangles = t.ToArray() }; m.RecalculateBounds(); return m; }
    }
    static readonly Dictionary<string, Mesh> kept = new Dictionary<string, Mesh>();
    internal static Mesh Keep(string id, Func<Shape> make) { if (!kept.TryGetValue(id, out var m) || m == null) kept[id] = m = make().Mesh(id); return m; }
    public static GameObject Put(string name, Transform under, Mesh m, Material mat = null) { var g = new GameObject(name); if (under != null) g.transform.SetParent(under, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat != null ? mat : Painted; return g; }

    // his father's lyre: a round wooden body, two arms that curl at the top, a gold-pegged bar and eight strings. Its front is +z
    public static Mesh LyreMesh() => Keep("Lyre", () =>
    {
        const int w = 0x8a5526, dark = 0x5a3517, gold = 0xd8ac48; var s = new Shape().Ball(w, new Vector3(0, -0.155f, 0), new Vector3(0.135f, 0.085f, 0.042f), default, 0f, 18, 12).Ball(0xb47c3c, new Vector3(0, -0.15f, 0.026f), new Vector3(0.108f, 0.062f, 0.022f), default, 0f, 18, 10).Ball(dark, new Vector3(0, -0.15f, 0.046f), new Vector3(0.021f, 0.021f, 0.006f));
        void Rod(int c, Vector3 a, Vector3 b, float r0, float r1, int sides) => s.Rod(c, (a + b) / 2f, r0, r1, (b - a).magnitude, Quaternion.FromToRotation(Vector3.up, (b - a).normalized).eulerAngles, sides);
        foreach (float q in new[] { -1f, 1f })
        {
            var p = new[] { new Vector3(0.095f, -0.13f), new Vector3(0.145f, -0.06f), new Vector3(0.160f, 0.02f), new Vector3(0.150f, 0.10f), new Vector3(0.128f, 0.165f), new Vector3(0.135f, 0.225f), new Vector3(0.165f, 0.25f) }; for (int i = 0; i < p.Length; i++) p[i].x *= q;
            for (int i = 0; i + 1 < p.Length; i++) { float r = 0.0195f - 0.0018f * i; Rod(i > 3 ? gold : w, p[i], p[i + 1], r, r - 0.0018f, 9); s.Ball(i >= 3 ? gold : w, p[i + 1], Vector3.one * (r - 0.0016f)); } s.Ball(gold, p[6], Vector3.one * 0.016f); s.Ball(gold, new Vector3(q * 0.168f, 0.172f, 0), Vector3.one * 0.017f);
        }
        Rod(dark, new Vector3(-0.168f, 0.172f, 0), new Vector3(0.168f, 0.172f, 0), 0.0125f, 0.0125f, 9); Rod(dark, new Vector3(-0.072f, -0.183f, 0.05f), new Vector3(0.072f, -0.183f, 0.05f), 0.006f, 0.006f, 6);
        for (int i = 0; i < 8; i++) { float x = -0.084f + i * 0.024f; Rod(0xf2ead2, new Vector3(x * 0.8f, -0.183f, 0.055f), new Vector3(x, 0.172f, 0.014f), 0.0016f, 0.0016f, 4); s.Ball(gold, new Vector3(x, 0.172f, 0.014f), Vector3.one * 0.0065f, default, 0f, 6, 5); } return s;
    });
    public static Mesh ArrowMesh() => Keep("Arrow", () => new Shape().Rod(0xc8a878, new Vector3(0, 0, 0.39f), 0.006f, 0.006f, 0.78f, new Vector3(90, 0, 0), 5).Rod(0xb8c0c8, new Vector3(0, 0, 0.80f), 0.014f, 0f, 0.05f, new Vector3(90, 0, 0), 5).Box(0xe8e0d0, new Vector3(0, 0.02f, 0.08f), new Vector3(0.003f, 0.05f, 0.12f)).Box(0xc83a2c, new Vector3(0, 0, 0.08f), new Vector3(0.05f, 0.003f, 0.12f)));
    public static Mesh SticksMesh() => Keep("Sticks", () => new Shape().Rod(0x6e553a, new Vector3(0, 0.05f, 0), 0.045f, 0.03f, 0.9f, new Vector3(90, 17, 0), 5).Rod(0x7c6244, new Vector3(0.1f, 0.06f, 0.05f), 0.04f, 0.025f, 0.8f, new Vector3(90, -29, 0), 5).Rod(0x5c462e, new Vector3(-0.1f, 0.09f, 0), 0.035f, 0.02f, 0.7f, new Vector3(90, 68, 0), 5));
    public static Mesh TrackMesh() => Keep("Track", () => new Shape().Ball(0x2c1e10, new Vector3(-0.09f, 0, 0), new Vector3(0.045f, 0.008f, 0.075f)).Ball(0x2c1e10, new Vector3(0.09f, 0, 0.3f), new Vector3(0.045f, 0.008f, 0.075f)));
    public static Mesh LogMesh() => Keep("Log Seat", () => new Shape().Rod(0x5a4028, Vector3.zero, 0.2f, 0.19f, 1.2f, new Vector3(0, 0, 90), 10));
    public static Mesh HearthMesh() => Keep("Hearth", () => { var s = new Shape().Rod(0x241d18, new Vector3(0, 0.012f, 0), 0.44f, 0.44f, 0.03f, default, 14); for (int i = 0; i < 10; i++) { float a = i * 0.6283f; s.Ball(new[] { 0x7a766c, 0x6c685f, 0x8a857a }[i % 3], new Vector3(Mathf.Cos(a) * 0.5f, 0.06f, Mathf.Sin(a) * 0.5f), new Vector3(0.15f, 0.1f, 0.13f), new Vector3(0, i * 47, 0), 0.1f, 6, 4); } for (int i = 0; i < 6; i++) s.Rod(i % 2 == 1 ? 0x4e3421 : 0x3a261a, Quaternion.Euler(0, i * 60, 0) * new Vector3(0, 0.19f, 0.17f), 0.055f, 0.045f, 0.62f, new Vector3(-54, i * 60, 0), 6); return s; });

    // ---------- the deer ----------
    sealed class Clip { public float d; public int n; public short[] m; }
    sealed class Deer { public Mesh dark, light; public int joints; public Dictionary<string, Clip> clips = new Dictionary<string, Clip>(); }
    static Dictionary<string, Deer> deer;
    static void Load()
    {
        deer = new Dictionary<string, Deer>(); var asset = Resources.Load<TextAsset>("Hunt/animals"); if (asset == null) { Debug.LogWarning("[Luminar] Resources/Hunt/animals.bytes is missing: no deer."); return; }
        using (var r = new BinaryReader(new MemoryStream(asset.bytes)))
        {
            string Name() { int n = r.ReadUInt16(); return Encoding.ASCII.GetString(r.ReadBytes(n)); }
            r.ReadBytes(4); int many = r.ReadInt32();
            for (int q = 0; q < many; q++)
            {
                string id = Name(); int n = r.ReadInt32(), tris = r.ReadInt32(), joints = r.ReadInt32(); float lim = r.ReadSingle(); var v = new Vector3[n]; var uv = new Vector2[n]; var uvPale = new Vector2[n]; var w = new BoneWeight[n]; var t = new int[tris];
                for (int i = 0; i < n; i++) v[i] = new Vector3(-r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) * (lim / 32767f);   // (its picture is made in a right-handed world: turned over left to right here)
                for (int i = 0; i < n; i++) { var c = new Color(r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f); float g = (c.r + c.g + c.b) / 3f, p = g < 0.2f ? g : 0.8f + g * 0.35f; uv[i] = Uv(c); uvPale[i] = Uv(new Color(p, p * 0.985f, p * 0.94f)); }
                for (int i = 0; i < n; i++) { w[i].boneIndex0 = r.ReadByte(); w[i].boneIndex1 = r.ReadByte(); w[i].boneIndex2 = r.ReadByte(); w[i].boneIndex3 = r.ReadByte(); }
                for (int i = 0; i < n; i++) { float a = r.ReadByte(), b = r.ReadByte(), c = r.ReadByte(), d = r.ReadByte(), s = Mathf.Max(1f, a + b + c + d); w[i].weight0 = a / s; w[i].weight1 = b / s; w[i].weight2 = c / s; w[i].weight3 = d / s; }
                for (int i = 0; i < tris; i += 3) { t[i] = r.ReadUInt16(); t[i + 2] = r.ReadUInt16(); t[i + 1] = r.ReadUInt16(); }
                var D = new Deer { joints = joints }; var poses = new Matrix4x4[joints]; for (int i = 0; i < joints; i++) poses[i] = Matrix4x4.identity;
                Mesh Make(string nm, Vector2[] u) { var m = new Mesh { name = nm, vertices = v, uv = u, boneWeights = w, bindposes = poses, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); return m; }
                D.dark = Make(id, uv); D.light = Make(id + " (white)", uvPale);
                int cs = r.ReadInt32(); for (int c = 0; c < cs; c++) { string cn = Name(); var k = new Clip { d = r.ReadSingle(), n = r.ReadInt32() }; k.m = new short[k.n * joints * 12]; for (int i = 0; i < k.m.Length; i++) k.m[i] = r.ReadInt16(); D.clips[cn] = k; }
                deer[id] = D;
            }
        }
        Settle();
    }

    // ---------- one animal in the world, driven by what the rules say it's doing ----------
    public sealed class Look
    {
        public readonly R.Beast b; public readonly GameObject go; readonly Transform root; Deer d; Transform[] bones; Transform body, head, wingL, wingR;
        string clip = "idle", was; float at, wasAt, fade = 1f, rate = 1f, t, pitch; bool once;
        public Look(R.Beast beast)
        {
            b = beast; go = new GameObject("Game: " + b.k.name); root = go.transform; t = UnityEngine.Random.value * 9f; at = t;
            bool big = b.k == R.Doe || b.k == R.Stag || b.k == R.Hart;
            if (big)
            {
                if (deer == null) Load(); if (!deer.TryGetValue(b.k == R.Doe ? "doe" : "stag", out d)) return;
                var skin = new GameObject("Skin"); skin.transform.SetParent(root, false); bones = new Transform[d.joints]; for (int i = 0; i < bones.Length; i++) { bones[i] = new GameObject("J" + i).transform; bones[i].SetParent(root, false); }
                var s = skin.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = b.k == R.Hart ? d.light : d.dark; s.sharedMaterial = b.k == R.Hart ? Pale : Painted; s.bones = bones; s.rootBone = root; s.localBounds = new Bounds(new Vector3(0, 1f, 0), new Vector3(3f, 3f, 4f)); if (b.k == R.Hart) root.localScale = Vector3.one * 1.1f;
            }
            else if (b.k == R.Rabbit)
            {
                int c = new[] { 0x9a7f62, 0x8a745e, 0xa88d6c }[UnityEngine.Random.Range(0, 3)]; const int w = 0xefe6d8;
                body = Put("Body", root, Keep("Rabbit" + c, () => new Shape().Ball(c, new Vector3(0, 0.13f, -0.05f), new Vector3(0.092f, 0.105f, 0.14f), default, 0.15f).Ball(c, new Vector3(0, 0.13f, 0.06f), new Vector3(0.075f, 0.085f, 0.10f), default, 0.15f).Ball(w, new Vector3(0, 0.085f, 0.03f), new Vector3(0.066f, 0.06f, 0.13f)).Ball(w, new Vector3(0, 0.15f, -0.19f), Vector3.one * 0.042f)
                    .Ball(c, new Vector3(0.062f, 0.065f, -0.09f), new Vector3(0.036f, 0.062f, 0.075f)).Ball(c, new Vector3(-0.062f, 0.065f, -0.09f), new Vector3(0.036f, 0.062f, 0.075f)).Ball(c, new Vector3(0.06f, 0.02f, -0.03f), new Vector3(0.024f, 0.02f, 0.07f)).Ball(c, new Vector3(-0.06f, 0.02f, -0.03f), new Vector3(0.024f, 0.02f, 0.07f)).Ball(c, new Vector3(0.035f, 0.05f, 0.12f), new Vector3(0.02f, 0.055f, 0.022f)).Ball(c, new Vector3(-0.035f, 0.05f, 0.12f), new Vector3(0.02f, 0.055f, 0.022f)))).transform;
                head = Put("Head", body, Keep("Rabbit Head" + c, () => new Shape().Ball(c, new Vector3(0, 0.02f, 0.03f), new Vector3(0.052f, 0.054f, 0.072f), default, 0.12f).Ball(w, new Vector3(0, 0, 0.085f), new Vector3(0.028f, 0.024f, 0.022f)).Ball(0x5a3a34, new Vector3(0, 0.012f, 0.106f), Vector3.one * 0.009f).Ball(0x16100c, new Vector3(0.045f, 0.035f, 0.05f), Vector3.one * 0.011f).Ball(0x16100c, new Vector3(-0.045f, 0.035f, 0.05f), Vector3.one * 0.011f)
                    .Ball(c, new Vector3(0.024f, 0.115f, -0.01f), new Vector3(0.017f, 0.07f, 0.009f), new Vector3(-14, 0, -7)).Ball(c, new Vector3(-0.024f, 0.115f, -0.01f), new Vector3(0.017f, 0.07f, 0.009f), new Vector3(-14, 0, 7)))).transform; head.localPosition = new Vector3(0, 0.2f, 0.12f);
            }
            else
            {
                const int c = 0x7a5434, dk = 0x54371f, w = 0xd8c09a;
                body = Put("Body", root, Keep("Grouse", () => new Shape().Ball(c, new Vector3(0, 0.17f, 0), new Vector3(0.085f, 0.09f, 0.14f), new Vector3(-9, 0, 0), 0.2f).Ball(w, new Vector3(0, 0.145f, 0.035f), new Vector3(0.07f, 0.07f, 0.105f)).Ball(c, new Vector3(0, 0.25f, 0.115f), new Vector3(0.036f, 0.075f, 0.04f), new Vector3(28, 0, 0)).Ball(c, new Vector3(0, 0.315f, 0.135f), new Vector3(0.034f, 0.034f, 0.042f)).Rod(0x3a3026, new Vector3(0, 0.31f, 0.185f), 0.012f, 0f, 0.035f, new Vector3(97, 0, 0), 5)
                    .Ball(0xc23a28, new Vector3(0.022f, 0.338f, 0.145f), new Vector3(0.009f, 0.008f, 0.014f)).Ball(0xc23a28, new Vector3(-0.022f, 0.338f, 0.145f), new Vector3(0.009f, 0.008f, 0.014f)).Rod(dk, new Vector3(0, 0.2f, -0.17f), 0.1f, 0.01f, 0.17f, new Vector3(72, 0, 0), 7, 0.25f).Rod(0xa08a60, new Vector3(0.03f, 0.045f, 0.01f), 0.007f, 0.007f, 0.09f, default, 4).Rod(0xa08a60, new Vector3(-0.03f, 0.045f, 0.01f), 0.007f, 0.007f, 0.09f, default, 4))).transform;
                Transform Wing(int s) { var g = Put("Wing", body, Keep("Wing" + s, () => new Shape().Ball(dk, new Vector3(s * 0.1f, 0, -0.02f), new Vector3(0.12f, 0.012f, 0.075f), default, 0.1f).Ball(c, new Vector3(s * 0.18f, 0, -0.03f), new Vector3(0.09f, 0.009f, 0.06f)))).transform; g.localPosition = new Vector3(s * 0.05f, 0.2f, 0.02f); return g; }
                wingL = Wing(-1); wingR = Wing(1);
            }
        }
        void Play(string c, float speed = 1f, bool one = false) { rate = speed; if (clip == c || !d.clips.ContainsKey(c)) return; was = clip; wasAt = at; fade = 0f; clip = c; once = one; at = one ? 0f : UnityEngine.Random.value * d.clips[c].d; }
        void Joint(Clip c, float time, bool one, int j, out Vector3 p, out Quaternion q, out float s)
        {
            float f = (one ? Mathf.Min(time / c.d, 0.9999f) : Mathf.Repeat(time, c.d) / c.d) * (c.n - 1); int i = (int)f; float u = f - i; int a = (i * d.joints + j) * 12, b2 = (Mathf.Min(c.n - 1, i + 1) * d.joints + j) * 12; float M(int k) => (c.m[a + k] * (1f - u) + c.m[b2 + k] * u) * 0.001f;
            p = new Vector3(-M(3), M(7), M(11)); Vector3 up = new Vector3(-M(1), M(5), M(9)), fwd = new Vector3(-M(2), M(6), M(10)); s = up.magnitude; q = s > 1e-5f ? Quaternion.LookRotation(fwd, up) : Quaternion.identity;   // the joint's matrix, turned over left to right
        }
        public void Tick(float dt, Func<double, double, double> ground)
        {
            t += dt; float sx = Mathf.Sin((float)b.h), cz = Mathf.Cos((float)b.h); root.position = new Vector3((float)b.x, (float)(b.y + b.up), (float)b.z); float v = (float)b.v; bool down = b.st == "down";
            if (d != null)
            {
                if (down) Play("die", 1f, true); else if (v > 3.2f) Play("run", v / (b.k == R.Doe ? 9f : 11f)); else if (v > 0.15f) Play("walk", v / 1.1f); else if (b.act == "eat") Play("eat"); else Play(b.st == "alert" ? "idle" : "look");
                float rise = (float)(ground(b.x + sx * 0.5, b.z + cz * 0.5) - ground(b.x - sx * 0.5, b.z - cz * 0.5)); pitch = Mathf.Lerp(pitch, -Mathf.Atan(rise) * Mathf.Rad2Deg, Mathf.Min(1f, dt * 6f)); root.rotation = Quaternion.Euler(pitch, (float)b.h * Mathf.Rad2Deg, 0);
                at += dt * rate; wasAt += dt; fade = Mathf.Min(1f, fade + dt * 5f); var c = d.clips[clip]; Clip o = was != null && fade < 1f ? d.clips[was] : null;
                for (int j = 0; j < bones.Length; j++) { Joint(c, at, once, j, out var p, out var q, out var s); if (o != null) { Joint(o, wasAt, false, j, out var p0, out var q0, out var s0); p = Vector3.Lerp(p0, p, fade); q = Quaternion.Slerp(q0, q, fade); s = Mathf.Lerp(s0, s, fade); } bones[j].localPosition = p; bones[j].localRotation = q; bones[j].localScale = Vector3.one * s; }
                return;
            }
            if (body == null) return; root.rotation = Quaternion.Euler(0, (float)b.h * Mathf.Rad2Deg, 0);
            if (b.k == R.Rabbit)
            {
                bool run = b.st == "flee", up = b.st == "alert" || b.act == "look"; float hop = v > 0.1f ? Mathf.Abs(Mathf.Sin(t * (run ? 13f : 7f))) : 0f; body.localPosition = new Vector3(0, down ? 0.05f : hop * (run ? 0.16f : 0.06f), 0);
                body.localRotation = down ? Quaternion.Euler(0, 0, 86f) : Quaternion.Euler(v > 0.1f ? -Mathf.Sin(t * (run ? 26f : 14f)) * 12f : up ? -26f : 0f, 0, 0); head.localRotation = Quaternion.Euler(down ? 17f : up ? 23f : b.act == "eat" ? 26f + Mathf.Sin(t * 14f) * 3f : 0f, 0, 0);
            }
            else
            {
                bool fly = b.st == "fly"; float beat = fly ? Mathf.Sin((float)b.fly * 38f) * (b.fly % 2.4 < 1.7 ? 57f : 9f) : -77f; wingR.localRotation = Quaternion.Euler(0, 0, beat); wingL.localRotation = Quaternion.Euler(0, 0, -beat); wingL.localScale = wingR.localScale = Vector3.one * (fly ? 1.5f : 0.8f);
                body.localRotation = down ? Quaternion.Euler(0, 0, 92f) : Quaternion.Euler(fly ? -14f : b.act == "eat" ? 20f + Mathf.Max(0f, Mathf.Sin(t * 6f)) * 29f : 0f, 0, 0); body.localPosition = new Vector3(0, down ? -0.06f : v > 0.1f && !fly ? Mathf.Abs(Mathf.Sin(t * 10f)) * 0.025f : 0f, 0);
            }
        }
    }

    // ---------- the bow ---------- its own +z is where it points; the string follows the drawing hand
    public sealed class Bow
    {
        public readonly GameObject go; readonly GameObject nocked, stave; GameObject great; readonly LineRenderer line; public float Nock { get; private set; }
        public Bow(int wood)
        {
            go = new GameObject("Bow"); var s = new Shape(); Vector3 prev = default; const int n = 14;
            for (int i = 0; i <= n; i++) { float u = i / (float)n * 2f - 1f, a = Mathf.Abs(u); var p = new Vector3(0, u * 0.74f, -0.24f * u * u + (a > 0.85f ? (a - 0.85f) * 0.5f : 0f)); if (i > 0) { Vector3 d = p - prev; float th = 0.017f * (1.15f - a * 0.6f); s.Rod(wood, (p + prev) / 2f, th, th, d.magnitude * 1.08f, new Vector3(Mathf.Atan2(d.z, d.y) * Mathf.Rad2Deg, 0, 0), 6, 1.4f); } prev = p; }
            s.Rod(0x3a2416, Vector3.zero, 0.022f, 0.022f, 0.15f, default, 7, 1.4f); stave = Put("Stave", go.transform, s.Mesh("Bow Stave"));
            line = go.AddComponent<LineRenderer>(); line.useWorldSpace = false; line.positionCount = 3; line.startWidth = line.endWidth = 0.006f; line.material = new Material(Shader.Find("Sprites/Default")); line.startColor = line.endColor = new Color(0.94f, 0.90f, 0.82f);
            nocked = Put("Arrow", go.transform, ArrowMesh()); Set(0f, false);
        }
        // Seraph's Wing, once he is Master of the Bow. (Written with the string toward +z: turned about)
        public void Great(bool on) { if (on == (great != null)) return; stave.SetActive(!on); if (on) { great = LuminarGreat.Make("bow", go.transform); great.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); } else { UnityEngine.Object.Destroy(great); great = null; } line.startColor = line.endColor = on ? new Color(1f, 0.92f, 0.62f) : new Color(0.94f, 0.90f, 0.82f); }
        public void Set(float pull, bool arrow) { Nock = -0.17f - pull * 0.50f; float f = pull * 0.07f; line.SetPosition(0, new Vector3(0, 0.74f - f, -0.165f - f)); line.SetPosition(1, new Vector3(0, 0, Nock)); line.SetPosition(2, new Vector3(0, -0.74f + f, -0.165f - f)); if (nocked.activeSelf != arrow) nocked.SetActive(arrow); nocked.transform.localPosition = new Vector3(0.015f, 0, Nock); }
    }

    // a soft round puff, for flames, smoke and sparks (they always face you)
    static Sprite puff; public static Sprite Puff { get { if (puff != null) return puff; var tx = new Texture2D(64, 64, TextureFormat.RGBA32, false); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float r = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f; float a = Mathf.Clamp01(1f - r); tx.SetPixel(x, y, new Color(1, 1, 1, a * a * (3f - 2f * a))); } tx.Apply(false); return puff = Sprite.Create(tx, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f); } }
}
