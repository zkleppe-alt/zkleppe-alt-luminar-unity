using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using D = LuminarDeep;

// Under the water at the Coral Gardens: the reef, all who live in it, the light, and the diver himself, as the phone's sailing game has them (Web/sail/deep.js). LuminarShip.Dive takes him down and brings him up; what's so down there is LuminarDeep.
// It stands by itself far beneath the world, so nothing of the world is in it and none of it in the world. The shapes are in Resources/Sail/reef.bytes (Tools/sail/reef.py), kept with the phone's own numbers: x east, y up, z SOUTH.
// So everything hangs under "wet", which is turned over in z, and is moved by the phone's own sums. (The shader draws both sides of everything, so it's no matter that it's turned over.)
public sealed class LuminarDive : MonoBehaviour
{
    // ---------- the shapes ----------
    [Serializable] class Node { public int up, mesh, stuff; public string name; public float[] p, q, s; } [Serializable] class Piece { public string tag; public int tex, mesh, stuff; } [Serializable] class Joint { public string n; public int up; public float[] at; }
    [Serializable] class Shape { public int n, k, has, at; public float[] lo, size; } [Serializable] class Stuff { public string kind; public int two, bare; public float[] col, glow, spec; public float shine; }
    [Serializable] class Book { public Node[] nodes; public Piece[] man; public Joint[] joints; public Shape[] shapes; public Stuff[] stuffs; }
    sealed class Cut { public Vector3[] v, n; public Color32[] c; public Vector2[] uv, sway; public BoneWeight[] w; public byte[] zone; public int[] t; }
    static Book book; static Cut[] cuts; static Task reading; static bool failed;
    // read it while he's still sailing there, off to one side, so that nothing waits for it
    public static void Prepare() { if (reading != null || failed) return; var a = Resources.Load<TextAsset>("Sail/reef"); if (a == null) { failed = true; return; } var b = a.bytes; Resources.UnloadAsset(a); reading = Task.Run(() => Read(b)); }
    public static bool Ready { get { if (reading == null || !reading.IsCompleted) return false; if (reading.IsFaulted && !failed) { failed = true; Debug.LogWarning("[Luminar] The Coral Gardens couldn't be read: " + reading.Exception?.InnerException?.Message); } return !failed; } } public static bool Failed => failed;
    static void Read(byte[] packed)
    {
        byte[] r; using (var z = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress)) using (var m = new MemoryStream()) { z.CopyTo(m); r = m.ToArray(); } int head = BitConverter.ToInt32(r, 0), at0 = 4 + head; var b = JsonUtility.FromJson<Book>(Encoding.UTF8.GetString(r, 4, head)); var l = new Cut[b.shapes.Length];
        for (int k = 0; k < l.Length; k++)
        {
            var s = b.shapes[k]; var q = l[k] = new Cut(); int o = at0 + s.at, n = s.n; q.v = new Vector3[n]; q.n = new Vector3[n]; q.c = new Color32[n]; float sx = s.size[0] / 65535f, sy = s.size[1] / 65535f, sz = s.size[2] / 65535f; for (int i = 0; i < n; i++, o += 6) q.v[i] = new Vector3(s.lo[0] + BitConverter.ToUInt16(r, o) * sx, s.lo[1] + BitConverter.ToUInt16(r, o + 2) * sy, s.lo[2] + BitConverter.ToUInt16(r, o + 4) * sz);
            for (int i = 0; i < n; i++, o += 3) q.n[i] = new Vector3((sbyte)r[o] / 127f, (sbyte)r[o + 1] / 127f, (sbyte)r[o + 2] / 127f); for (int i = 0; i < n; i++, o += 3) q.c[i] = new Color32(r[o], r[o + 1], r[o + 2], 255);
            if ((s.has & 1) != 0) { q.sway = new Vector2[n]; for (int i = 0; i < n; i++, o += 4) q.sway[i] = new Vector2(Half(BitConverter.ToUInt16(r, o)), Half(BitConverter.ToUInt16(r, o + 2))); } if ((s.has & 2) != 0) { q.uv = new Vector2[n]; for (int i = 0; i < n; i++, o += 4) q.uv[i] = new Vector2(BitConverter.ToUInt16(r, o) / 65535f, BitConverter.ToUInt16(r, o + 2) / 65535f); }
            if ((s.has & 4) != 0) { q.w = new BoneWeight[n]; int w = o + n * 2; for (int i = 0; i < n; i++) q.w[i] = new BoneWeight { boneIndex0 = r[o + i * 2], boneIndex1 = r[o + i * 2 + 1], weight0 = r[w + i] / 255f, weight1 = 1f - r[w + i] / 255f }; o += n * 3; } if ((s.has & 8) != 0) { q.zone = new byte[n]; Array.Copy(r, o, q.zone, 0, n); o += n; }
            bool big = n > 65535; q.t = new int[s.k]; for (int i = 0; i < s.k; i++) q.t[i] = big ? BitConverter.ToInt32(r, o + i * 4) : BitConverter.ToUInt16(r, o + i * 2);
        }
        cuts = l; book = b;
    }
    static float Half(ushort h) { int e = h >> 10 & 31, m = h & 1023; float v = e == 0 ? m / 16777216f : (1f + m / 1024f) * (float)Math.Pow(2, e - 15); return (h & 32768) != 0 ? -v : v; }

    // ---------- putting it up ---------- a little in each frame, while the screen is dark
    public const float Down = 700f; Transform stage, wet; readonly List<Mesh> shapes = new List<Mesh>(); readonly List<Material> mats = new List<Material>(); readonly Dictionary<int, Mesh> cutOnce = new Dictionary<int, Mesh>(); readonly Dictionary<string, Transform> by = new Dictionary<string, Transform>(); Shader paint; public bool Built { get; private set; }
    Mesh Of(int i, bool bones = false)
    {
        if (!bones && cutOnce.TryGetValue(i, out var was)) return was; var c = cuts[i]; var m = new Mesh { name = "Reef " + i, indexFormat = c.v.Length > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.vertices = c.v; m.normals = c.n; m.colors32 = c.c; if (c.uv != null) m.uv = c.uv; if (c.sway != null) m.uv2 = c.sway; if (bones) m.boneWeights = c.w; m.triangles = c.t; m.RecalculateBounds();
        if (c.sway != null) { var b = m.bounds; b.Expand(3f); m.bounds = b; } shapes.Add(m); if (!bones) cutOnce[i] = m; return m;
    }
    Material Made(Stuff s)
    {
        var m = new Material(paint) { name = s.kind }; mats.Add(m); m.SetFloat("_Gain", 255f / 200f); m.SetFloat("_Two", s.two); m.SetFloat("_Kind", s.kind == "sway" ? 1f : s.kind == "wag" ? 2f : s.kind == "ground" ? 3f : 0f); m.SetVector("_Col", new Vector4(s.col[0], s.col[1], s.col[2], s.col[3])); m.SetVector("_Glow", new Vector4(s.glow[0], s.glow[1], s.glow[2], s.bare));   // (bare: it has neither the sun's net nor the cave's dark on it)
        m.SetVector("_Spec", new Vector4(s.spec[0], s.spec[1], s.spec[2], s.shine));
        if (s.kind == "glass") { m.SetFloat("_Src", 5f); m.SetFloat("_Dst", 10f); m.SetFloat("_ZW", 0f); m.renderQueue = 3000; } if (s.kind == "ground") { var a = Resources.Load<Texture2D>("Sail/reef_rock"); var b = Resources.Load<Texture2D>("Sail/reef_sand"); if (a != null) m.SetTexture("_RockTex", a); if (b != null) m.SetTexture("_SandTex", b); } return m;
    }
    static Renderer Draw(GameObject g, Mesh m, Material mat) { g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); Plain(r); r.sharedMaterial = mat; return r; }
    static void Plain(Renderer r) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; }
    static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);
    public static bool Can { get { var s = Resources.Load<Shader>("Shaders/LuminarDeep"); return s != null && s.isSupported; } }
    public IEnumerator Build(Vector3 mark)   // mark: where it lies, in Unity's own metres, at the water
    {
        if (Built) yield break; paint = Resources.Load<Shader>("Shaders/LuminarDeep"); stage = new GameObject("Under the water").transform; stage.position = mark + Vector3.down * Down; wet = new GameObject("The Coral Gardens").transform; wet.SetParent(stage, false); wet.localScale = new Vector3(1f, 1f, -1f); stage.gameObject.SetActive(false);
        var clock = System.Diagnostics.Stopwatch.StartNew(); var stuffs = Array.ConvertAll(book.stuffs, Made); var l = new Transform[book.nodes.Length]; clownless = new List<Transform>();
        for (int i = 0; i < l.Length; i++)
        {
            var q = book.nodes[i]; var t = new GameObject(q.name == "" ? "thing" : q.name).transform; l[i] = t; t.SetParent(q.up < 0 ? wet : l[q.up], false); t.localPosition = V(q.p); t.localRotation = new Quaternion(q.q[0], q.q[1], q.q[2], q.q[3]); t.localScale = V(q.s); if (q.name != "") by[q.name] = t;
            if (q.mesh >= 0) { if (q.name.StartsWith("school ", StringComparison.Ordinal)) Shoal(int.Parse(q.name.Substring(7)), t, Of(q.mesh), stuffs[q.stuff]); else Draw(t.gameObject, Of(q.mesh), stuffs[q.stuff]); } if (clock.ElapsedMilliseconds > 14) { yield return null; clock.Restart(); }
        }
        Gather(stuffs); yield return null; Man(stuffs); yield return null; Water(); cuts = null; book = null; reading = null; Built = true;   // (it's all in the shapes now; if this ship goes, it's read again)
    }
    void OnDestroy() { foreach (var m in shapes) if (m != null) Destroy(m); foreach (var m in mats) if (m != null) Destroy(m); if (helm != null) Destroy(helm); if (stage != null) Destroy(stage.gameObject); foreach (var c in new[] { bubble9, kick9 }) if (c != null) Destroy(c); if (Here) Leave(); }

    // ---------- those who live there ----------
    sealed class Fish { public Transform t; public float a, r, h, w, z, yaw, sh, g; public Vector3 p; public bool on; } sealed class School { public string k; public float spin; public bool bold; public Func<double, Vector3> path; public Fish[] f; } readonly List<School> schools = new List<School>(); List<Transform> clownless;
    static Func<double, Vector3> Round(float x, float z, float r, float? y, float w, float ph = 0f, float q = 1f) => T => { double a = T * w + ph; float X = x + (float)Math.Cos(a) * r, Z = z + (float)Math.Sin(a * q) * r * 0.8f; return new Vector3(X, y ?? D.Ground(X, Z) + 2.2f, Z); };
    static Func<double, Vector3> Stay(float x, float z) { var v = new Vector3(x, D.Ground(x, z) + 0.95f, z); return T => v; }
    void Shoal(int i, Transform under, Mesh m, Material mat)
    {
        School S(string k, int s, int n, float len, float wide, float tall, float spin, Func<double, Vector3> path, bool bold = false) { var o = new School { k = k, spin = spin, bold = bold, path = path, f = new Fish[n] }; for (int j = 0; j < n; j++) o.f[j] = new Fish { a = (float)D.Hash(j, s) * 2f * Mathf.PI, r = Mathf.Pow((float)D.Hash(j, s + 1), 0.4f) * wide, h = ((float)D.Hash(j, s + 2) - 0.5f) * tall, w = 0.6f + 0.8f * (float)D.Hash(j, s + 3), z = len * (0.8f + 0.4f * (float)D.Hash(j, s + 4)) }; return o; }
        School o9; switch (i)
        {
            case 0: case 1: case 2: case 3: { var q = new[] { new Vector2(-12, -2), new Vector2(18, -10), new Vector2(-34, -22), new Vector2(46, -24) }[i]; o9 = S("clown", i * 7 + 1, 4, 0.26f, 0.75f, 0.5f, 0.8f, Stay(q.x, q.y), true); break; }
            case 4: o9 = S("tang", 40, 46, 0.42f, 3.4f, 2.2f, 0.35f, Round(0, -20, 34, null, 0.045f)); break; case 5: o9 = S("tang", 60, 26, 0.40f, 2.6f, 1.8f, 0.4f, Round(10, 10, 40, -5f, -0.05f, 2, 2)); break;
            case 6: o9 = S("angel", 70, 2, 0.75f, 0.8f, 0.3f, 0.3f, Round(8, -24, 9, null, 0.07f)); break; case 7: o9 = S("angel", 75, 2, 0.8f, 0.8f, 0.3f, 0.3f, Round(-36, 6, 10, null, 0.06f, 3)); break;
            case 8: o9 = S("butter", 80, 7, 0.36f, 1.8f, 0.8f, 0.3f, Round(28, -14, 12, null, 0.05f)); break; case 9: o9 = S("butter", 86, 6, 0.36f, 1.8f, 0.8f, 0.3f, Round(-24, -34, 10, null, 0.05f, 1)); break;
            case 10: o9 = S("parrot", 90, 6, 0.85f, 2.6f, 0.5f, 0.25f, Round(10, -30, 24, null, 0.05f, 4)); break; case 11: o9 = S("silver", 100, 90, 0.26f, 4.2f, 3.4f, 0.7f, Round(0, 44, 36, -13f, 0.06f, 1, 2)); break; default: o9 = S("silver", 120, 60, 0.24f, 3.4f, 2.4f, 0.7f, Round(-10, -30, 40, -3.6f, -0.05f, 4)); break;
        }
        foreach (var f in o9.f) { var g = new GameObject(o9.k); g.transform.SetParent(under, false); g.transform.localScale = Vector3.one * f.z; Draw(g, m, mat); f.t = g.transform; } schools.Add(o9);
    }
    static float Wrap(float a) => Mathf.Atan2(Mathf.Sin(a), Mathf.Cos(a));
    // the phone's turns, one after another, by the same sums
    static Quaternion X(float a) => new Quaternion(Mathf.Sin(a / 2f), 0, 0, Mathf.Cos(a / 2f)); static Quaternion Y(float a) => new Quaternion(0, Mathf.Sin(a / 2f), 0, Mathf.Cos(a / 2f)); static Quaternion Z(float a) => new Quaternion(0, 0, Mathf.Sin(a / 2f), Mathf.Cos(a / 2f));
    static Quaternion XYZ(float x, float y, float z) => X(x) * Y(y) * Z(z); static Quaternion YXZ(float x, float y, float z) => Y(y) * X(x) * Z(z);
    int turn9; void Swim(float dt)
    {
        turn9++; float e4 = Mathf.Min(1f, dt * 4f), e2 = Mathf.Min(1f, dt * 2.2f), e5 = Mathf.Min(1f, dt * 5f); Vector3 me = man9.at; foreach (var o in schools)
        {
            Vector3 c = o.path(T); for (int j = 0; j < o.f.Length; j++)
            {
                var f = o.f[j]; double a = f.a + T * f.w * o.spin; Vector3 q = new Vector3(c.x + (float)Math.Cos(a) * f.r, c.y + f.h + 0.25f * (float)Math.Sin(T * f.w + f.a), c.z + (float)Math.Sin(a) * f.r * 0.8f); if (!f.on) { f.on = true; f.p = q; f.g = -99f; } Vector3 d = f.p - me; float l = d.magnitude, sh = l < 2.4f ? (2.4f - l) * (o.bold ? 0.3f : 1.5f) : 0f; f.sh += (sh - f.sh) * e4; if (l > 0.01f) { float k = f.sh / l; q.x += d.x * k; q.y += d.y * k * 0.5f; q.z += d.z * k; }
                if (f.g < -90f || (turn9 + j) % 5 == 0) f.g = D.Ground(q.x, q.z) + 0.45f; if (q.y < f.g) q.y = f.g; if (q.y > -0.7f) q.y = -0.7f; Vector3 v = (q - f.p) * e2; f.p += v; float sp = Mathf.Sqrt(v.x * v.x + v.z * v.z); if (sp > 0.0005f) f.yaw += Wrap(Mathf.Atan2(v.x, v.z) - f.yaw) * e5; f.t.localPosition = f.p; f.t.localRotation = YXZ(-Mathf.Clamp(Mathf.Atan2(v.y, sp + 0.002f), -0.6f, 0.6f), f.yaw, 0f);
            }
        }
    }
    sealed class Track { public Vector3 p; public float yaw, pit, r; public bool on; } readonly Dictionary<string, Track> tracks = new Dictionary<string, Track>();
    void Follow(Transform o, string k, Vector3 p, float dt, float roll)
    {
        if (!tracks.TryGetValue(k, out var q)) tracks[k] = q = new Track(); if (!q.on) { q.on = true; q.p = p; } Vector3 v = p - q.p; float h = Mathf.Sqrt(v.x * v.x + v.z * v.z); if (h > 1e-5f) { float dy = Wrap(Mathf.Atan2(v.x, v.z) - q.yaw); q.yaw = Wrap(q.yaw + dy * Mathf.Min(1f, dt * 3f)); q.r += (Mathf.Clamp(-dy * 3f, -0.6f, 0.6f) * roll - q.r) * Mathf.Min(1f, dt * 2f); q.pit += (-Mathf.Atan2(v.y, h) * 0.7f - q.pit) * Mathf.Min(1f, dt * 2f); } q.p = p; o.localPosition = p; o.localRotation = YXZ(q.pit, q.yaw, q.r);
    }

    sealed class Clam { public Transform t, lid, pearl; public bool full; public float open; } Clam[] clams; Transform turtle, manta, shark, octo, eel, eelBody, eelJaw, great, greatPearl, chest, chestLid; readonly Transform[] fins = new Transform[4], horses = new Transform[3]; readonly Transform[,] arms = new Transform[8, 4]; Transform[] jelly, bell, legs; Vector3[] horseAt, jellyAt; Mesh[] wing; Vector3[] wing0, wingV; Material octoMat; float octoN, octoYaw, eelW, lid;
    void Gather(Material[] stuffs)
    {
        turtle = by["turtle"]; manta = by["manta"]; shark = by["shark"]; octo = by["octo"]; eel = by["eel"]; eelBody = by["eel body"]; eelJaw = by["eel jaw"]; great = by["great"]; greatPearl = by["great pearl"]; chest = by["chest"]; chestLid = by["chest lid"]; by["great lid"].localRotation = X(-0.95f); for (int i = 0; i < 4; i++) fins[i] = by["turtle fin " + i]; for (int i = 0; i < 8; i++) for (int s = 0; s < 4; s++) arms[i, s] = by["octo arm " + i + " " + s];
        horseAt = new Vector3[3]; for (int i = 0; i < 3; i++) { horses[i] = by["horse " + i]; horseAt[i] = horses[i].localPosition; } int n = 0; while (by.ContainsKey("jelly " + n)) n++; jelly = new Transform[n]; bell = new Transform[n]; legs = new Transform[n]; jellyAt = new Vector3[n]; for (int i = 0; i < n; i++) { jelly[i] = by["jelly " + i]; bell[i] = by["jelly bell " + i]; legs[i] = by["jelly legs " + i]; jellyAt[i] = jelly[i].localPosition; }
        n = 0; while (by.ContainsKey("clam " + n)) n++; clams = new Clam[n]; for (int i = 0; i < n; i++) clams[i] = new Clam { t = by["clam " + i], lid = by["clam lid " + i], pearl = by["clam pearl " + i] };
        octoMat = null; foreach (var r in octo.GetComponentsInChildren<MeshRenderer>(true)) { if (octoMat == null) { octoMat = new Material(r.sharedMaterial); mats.Add(octoMat); } r.sharedMaterial = octoMat; }
        // the manta: one broad sheet that beats. Its two sides each have a shape of their own, to bend
        wing = new Mesh[2]; for (int j = 0; j < 2; j++) { var f = by[j == 0 ? "manta top" : "manta under"].GetComponent<MeshFilter>(); var m = Instantiate(f.sharedMesh); m.MarkDynamic(); shapes.Add(m); f.sharedMesh = wing[j] = m; } var v = wing[0].vertices; wing0 = new Vector3[v.Length]; wingV = new Vector3[v.Length];
        for (int i = 0; i < v.Length; i++) { float u = v[i].x * 2f, w = v[i].y + 0.5f, le = 1.25f - 1.15f * Mathf.Pow(Mathf.Abs(u), 1.15f), te = -1f + 0.8f * Mathf.Abs(u); wing0[i] = new Vector3(u * 2.9f, Mathf.Lerp(te, le, w), 0.30f * Mathf.Max(0f, 1f - Mathf.Abs(u) * 1.6f) * Mathf.Sin(w * Mathf.PI)); }
    }
    void Creatures(float dt)
    {
        float S(double a) => (float)Math.Sin(a); float C(double a) => (float)Math.Cos(a); Vector3 me = man9.at; double a9 = T * 0.05; float x = 6f + C(a9) * 36f, z = -14f + S(a9 * 2) * 22f; Follow(turtle, "turtle", new Vector3(x, Mathf.Max(D.Ground(x, z) + 1.6f, -5.5f + 1.8f * S(T * 0.11)), z), dt, 1f);
        for (int i = 0; i < 4; i++) { float s = i % 2 == 0 ? 1f : -1f, b = S(T * 1.7 + (i < 2 ? 0 : 1.5)); fins[i].localRotation = XYZ(i < 2 ? -0.25f * C(T * 1.7) : 0f, (i < 2 ? 0.2f : 0.25f * b) * s, s * b * (i < 2 ? 0.55f : 0.12f)); }
        a9 = -T * 0.055; x = 4f + C(a9) * 46f; z = 38f + S(a9) * 15f; Follow(manta, "manta", new Vector3(x, -11f + 3.5f * S(T * 0.13), z), dt, 1f); if ((manta.localPosition - me).sqrMagnitude < 70f * 70f) for (int j = 0; j < 2; j++) { for (int i = 0; i < wing0.Length; i++) { var b = wing0[i]; float e = Mathf.Abs(b.x) / 2.9f; wingV[i] = new Vector3(b.x * (1f - 0.06f * e), (j == 1 ? -b.z * 0.7f - 0.01f : b.z) + e * e * 0.85f * S(T * 1.5 - e * 1.5), b.y); } wing[j].vertices = wingV; wing[j].RecalculateNormals(); wing[j].RecalculateBounds(); }
        a9 = T * 0.045 + 2; x = C(a9) * 60f; z = 58f + S(a9 * 2) * 13f; Follow(shark, "shark", new Vector3(x, Mathf.Max(D.Ground(x, z) + 2.4f, -21f + 2f * S(T * 0.09)), z), dt, 0.6f);
        for (int i = 0; i < jelly.Length; i++) { double p = T * 1.5 + i * 1.3; float s = 0.5f + 0.5f * S(p); var j = jellyAt[i]; jelly[i].localPosition = new Vector3(j.x + 2.4f * S(T * 0.06 + i), j.y + 1.4f * S(T * 0.12 + i * 2) + 0.12f * S(p - 0.8), j.z + 2f * C(T * 0.05 + i)); bell[i].localScale = new Vector3(1f + 0.16f * s, 1f - 0.14f * s, 1f + 0.16f * s); legs[i].localScale = new Vector3(1f + 0.12f * s, 1f + 0.10f * (1f - s), 1f + 0.12f * s); jelly[i].localRotation = XYZ(0.12f * S(T * 0.3 + i), i, 0.12f * C(T * 0.27 + i)); }
        for (int i = 0; i < 3; i++) { var h = horseAt[i]; horses[i].localPosition = new Vector3(h.x + 0.12f * S(T * 0.5 + i), h.y + 0.08f * S(T * 1.1 + i * 2), h.z + 0.12f * C(T * 0.4 + i)); horses[i].localRotation = XYZ(0.1f * S(T * 0.9 + i), i * 2f + 0.6f * S(T * 0.2 + i), 0f); }
        // the octopus is a rock till he's near; the eel draws in from him
        Vector3 d = me - octo.localPosition; float dd = Mathf.Sqrt(d.x * d.x + d.z * d.z), n = D.Smooth(7f, 3.4f, dd); octoN += (n - octoN) * Mathf.Min(1f, dt * 1.6f); octoMat.SetVector("_Col", new Vector4(Mathf.Lerp(0.52f, 1.15f, octoN), Mathf.Lerp(0.52f, 0.62f, octoN), Mathf.Lerp(0.60f, 0.56f, octoN), 1f)); octoYaw += Wrap(Mathf.Atan2(d.x, d.z) - octoYaw) * Mathf.Min(1f, dt * n * 1.5f); octo.localRotation = Y(octoYaw); octo.localScale = new Vector3(1.3f, 1.3f * (0.86f + 0.14f * octoN + 0.03f * S(T * 2)), 1.3f);
        for (int i = 0; i < 8; i++) for (int s = 0; s < 4; s++) arms[i, s].localRotation = XYZ(s > 0 ? 0.18f * S(T * 1.1 - s * 0.9 + i) - 0.05f : 0.5f + 0.12f * S(T * 0.8 + i), 0.35f * S(T * 0.7 - s * 0.8 + i * 1.7) * (s > 0 ? 1f : 0.3f), 0f);
        d = me - eel.localPosition; float ed = Mathf.Sqrt(d.x * d.x + d.z * d.z), to = ed < 1.8f ? -0.55f : 0.15f + 0.22f * S(T * 0.5); eelW += (to - eelW) * Mathf.Min(1f, dt * (ed < 1.8f ? 9f : 1.5f)); eelBody.localPosition = new Vector3(0.04f * S(T * 0.9), 0.03f * S(T * 1.2), eelW); eelBody.localRotation = XYZ(0.08f * S(T * 0.7), 0.25f * S(T * 0.45), 0f); eelJaw.localRotation = X(0.12f + 0.11f * S(T * 1.8));
        bool look = (turn9 & 31) == 0 || turn9 < 3; for (int i = 0; i < clams.Length; i++) { var c = clams[i]; if (look) c.full = D.Full(i); c.open = D.Open(i, T); c.lid.localRotation = X(-0.10f - 0.95f * c.open); bool see = c.full && c.open > 0.08f; if (c.pearl.gameObject.activeSelf != see) c.pearl.gameObject.SetActive(see); }
        if (greatPearl.gameObject.activeSelf == D.Great) greatPearl.gameObject.SetActive(!D.Great); lid += ((D.Chest ? -1.9f : 0f) - lid) * Mathf.Min(1f, dt * 2.5f); chestLid.localRotation = X(lid);
    }
    // how near is the nearest of them? (and where)
    float Nearest(string k, out Vector3 at)
    {
        float best = 1e9f; Vector3 b = default, me = man9.at; void F(Vector3 p) { float q = (p - me).magnitude; if (q < best) { best = q; b = p; } } void G(Transform t) => F(t.localPosition + Vector3.up * 0.3f);
        switch (k) { case "turtle": G(turtle); break; case "manta": G(manta); break; case "shark": G(shark); break; case "octo": G(octo); break; case "eel": G(eel); break; case "horse": foreach (var h in horses) G(h); break; case "jelly": foreach (var j in jelly) G(j); break; default: foreach (var s in schools) if (s.k == k) foreach (var f in s.f) F(f.p); break; } at = b; return best;
    }
    float look9; readonly Dictionary<string, float> seenT = new Dictionary<string, float>(); public Action<int> wrote;   // he has come close and looked: it goes in his book
    void Watch(float dt) { if ((look9 -= dt) > 0f) return; look9 = 0.25f; Vector3 f = Way(yaw, pit); for (int i = 0; i < D.Who.Length; i++) { var w = D.Who[i]; if (D.Seen(w.id)) continue; float s = 0f; if (Nearest(w.id, out Vector3 at) < w.near) { seenT.TryGetValue(w.id, out s); s = Vector3.Dot((at - eye).normalized, f) > 0.72f ? s + 0.25f : 0f; } seenT[w.id] = s; if (s > 0.7f) { D.See(w.id); wrote?.Invoke(i); } } }

    // ---------- the man himself ---------- the surf's wetsuit, his own helm, a glass over the eyes, his air on his back
    Transform man, body; string[] jn; readonly Dictionary<string, Transform> J = new Dictionary<string, Transform>(); readonly Dictionary<string, Vector3> cur = new Dictionary<string, Vector3>(), tgt = new Dictionary<string, Vector3>(); readonly List<(string tag, GameObject g)> gear = new List<(string, GameObject)>(); Mesh suit; byte[] zone; Color32[] dye; Texture2D helm; float lay, ph, bank; string palWas;
    static readonly Color[] Blue = { H(0x1b2748), H(0x24489a), H(0xe0a934), H(0x9aa6b8), H(0xd6a47c), H(0xf0c850) }; static Color H(int h) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f);
    void Man(Material[] stuffs)
    {
        man = new GameObject("The diver").transform; man.SetParent(wet, false); body = new GameObject("Body").transform; body.SetParent(man, false); body.localPosition = new Vector3(0f, -1f, 0f); var l = new Transform[book.joints.Length]; var bind = new Matrix4x4[l.Length]; jn = new string[l.Length];
        for (int i = 0; i < l.Length; i++) { var q = book.joints[i]; var t = new GameObject(q.n).transform; t.SetParent(q.up < 0 ? body : l[q.up], false); t.localPosition = V(q.at) - (q.up < 0 ? Vector3.zero : V(book.joints[q.up].at)); l[i] = t; J[q.n] = t; jn[i] = q.n; cur[q.n] = Vector3.zero; bind[i] = Matrix4x4.Translate(-V(q.at)); }
        var a = Resources.Load<TextAsset>("Suits/azure_paint"); if (a != null) { helm = new Texture2D(2, 2, TextureFormat.RGB24, true) { name = "His helm", wrapMode = TextureWrapMode.Clamp }; helm.LoadImage(a.bytes); Resources.UnloadAsset(a); } var steel = new Material(paint) { name = "His helm" }; mats.Add(steel); steel.SetFloat("_Gain", 255f / 200f); steel.SetFloat("_Two", 1f); steel.SetVector("_Spec", new Vector4(0.35f, 0.36f, 0.38f, 50f)); steel.SetVector("_Glow", new Vector4(0f, 0f, 0f, 1f)); if (helm != null) steel.SetTexture("_BaseMap", helm);
        foreach (var q in book.man) { var g = new GameObject(q.tag); g.transform.SetParent(body, false); var m = Of(q.mesh, true); m.bindposes = bind; var r = g.AddComponent<SkinnedMeshRenderer>(); Plain(r); r.sharedMesh = m; r.bones = l; r.rootBone = l[0]; r.updateWhenOffscreen = true; r.sharedMaterial = q.tex != 0 ? steel : stuffs[q.stuff]; if (cuts[q.mesh].zone != null) { var own = new Material(stuffs[q.stuff]); own.SetVector("_Glow", new Vector4(0f, 0f, 0f, 1f)); mats.Add(own); r.sharedMaterial = own; } if (q.tag != "man") gear.Add((q.tag, g)); if (cuts[q.mesh].zone != null) { suit = m; zone = cuts[q.mesh].zone; dye = new Color32[zone.Length]; } }
    }
    public void Fit()   // what he's wearing now: his gear, and the best of his wetsuits
    {
        var w = D.Worn; foreach (var (tag, g) in gear) g.SetActive(Array.IndexOf(w, tag) >= 0); var p = LuminarSurfPrizes.Wearing(); string key = p.pal != null ? p.key : ""; if (suit == null || key == palWas) return; palWas = key; var pal = p.pal ?? Blue; for (int i = 0; i < dye.Length; i++) { var c = pal[Mathf.Min(zone[i], pal.Length - 1)]; dye[i] = new Color32((byte)(c.r * 200f), (byte)(c.g * 200f), (byte)(c.b * 200f), 255); } suit.colors32 = dye;
    }
    public void Regear() { man9.k = D.Reckon(D.Worn); Fit(); }
    void Pose(float dt, bool grab)
    {
        var d = man9; void P(string b, float x, float y = 0f, float z = 0f) => tgt[b] = new Vector3(x, y, z) * Mathf.Deg2Rad; tgt.Clear(); float sp = Mathf.Clamp(d.speed / (d.k.pace * 0.9f), 0f, 1.5f), on = Mathf.Min(1f, sp); lay += (D.Smooth(0.12f, 0.55f, sp) - lay) * Mathf.Min(1f, dt * 3.2f); ph += dt * (2.2f + 5.5f * on + (d.kick > 0f ? 7f : 0f));
        float s = Mathf.Sin(ph), c = Mathf.Cos(ph), l = lay, k = 9f + 15f * on + (d.kick > 0f ? 8f : 0f), t = (float)(T % 10000.0), slow = Mathf.Sin(t * 1.3f), scull = Mathf.Sin(t * 1.9f), sc1 = Mathf.Sin(t * 1.9f + 1f); float Lp(float a, float b) => Mathf.Lerp(a, b, l);
        P("thigh_l", Lp(-16, 4) - k * s); P("thigh_r", Lp(-16, 4) + k * s); P("calf_l", Lp(26, 8) + k * 0.8f * Mathf.Max(0f, -c) + 4f); P("calf_r", Lp(26, 8) + k * 0.8f * Mathf.Max(0f, c) + 4f); P("foot_l", Lp(30, 58) + 14f * s); P("foot_r", Lp(30, 58) - 14f * s);
        if (grab) { P("upperarm_r", -80); P("lowerarm_r", -18); P("upperarm_l", -34, 0, 14); P("lowerarm_l", -40); } else { P("upperarm_l", Lp(-24 + 9 * slow, 14), 0, Lp(34 + 10 * scull, 9)); P("upperarm_r", Lp(-24 + 9 * slow, 14), 0, -Lp(34 + 10 * scull, 9)); P("lowerarm_l", Lp(-34, -10), 0, Lp(12 * sc1, 0)); P("lowerarm_r", Lp(-34, -10), 0, -Lp(12 * sc1, 0)); } P("spine_02", Lp(6, -4), 3 * s * l); P("spine_03", Lp(2, -8)); P("Head", Lp(4, -34), 8 * Mathf.Sin(t * 0.4f) * (1f - l));
        float e = 1f - Mathf.Exp(-9f * dt); foreach (var n in jn) { tgt.TryGetValue(n, out var w); var q = cur[n]; q += (w - q) * e; cur[n] = q; J[n].localRotation = XYZ(q.x, q.y, q.z); }
        if (d.speed > 0.3f) { float h = Mathf.Sqrt(d.v.x * d.v.x + d.v.z * d.v.z), dy = h > 0.25f ? Wrap(Mathf.Atan2(d.v.x, d.v.z) - d.yaw) : 0f; d.yaw = Wrap(d.yaw + dy * Mathf.Min(1f, dt * 4.5f)); bank += (Mathf.Clamp(-dy, -0.6f, 0.6f) - bank) * Mathf.Min(1f, dt * 4f); d.pitch += (Mathf.Atan2(d.v.y, h + 0.05f) - d.pitch) * Mathf.Min(1f, dt * 4f); } else { d.pitch *= 1f - Mathf.Min(1f, dt * 2f); bank *= 1f - Mathf.Min(1f, dt * 2f); }
        man.localPosition = d.at + Vector3.up * (0.05f * Mathf.Sin(t * 1.1f) * (1f - l)); man.localRotation = YXZ(Lp(0.12f, Mathf.PI / 2f - Mathf.Clamp(d.pitch, -1.35f, 1.35f)), d.yaw, bank * l);
    }

    // ---------- the water ----------
    Material Wet(float kind, int queue) { var m = new Material(Resources.Load<Shader>("Shaders/LuminarDeepWater")); mats.Add(m); m.SetFloat("_Kind", kind); m.renderQueue = queue; return m; }
    Renderer Hang(string n, Transform under, Mesh m, Material mat) { shapes.Add(m); var g = new GameObject(n); g.transform.SetParent(under, false); m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f); return Draw(g, m, mat); }
    Transform roof, shafts; Material shaftMat, speckMat; Mesh bubs; const int BN = 240; readonly Vector3[] bp = new Vector3[BN], bv = new Vector3[BN * 4]; readonly float[] bs = new float[BN]; int bi;
    static Mesh Specks(Vector3[] at, string name) { int n = at.Length; var v = new Vector3[n * 4]; var u = new Vector2[n * 4]; var t = new int[n * 6]; for (int i = 0; i < n; i++) { for (int c = 0; c < 4; c++) { v[i * 4 + c] = at[i]; u[i * 4 + c] = new Vector2(c & 1, c >> 1); } int a = i * 4, k = i * 6; t[k] = a; t[k + 1] = a + 2; t[k + 2] = a + 1; t[k + 3] = a + 1; t[k + 4] = a + 2; t[k + 5] = a + 3; } return new Mesh { name = name, vertices = v, uv = u, triangles = t }; }
    void Water()
    {
        var ball = new Mesh { name = "All round" }; { const int A = 24, B = 16; var v = new Vector3[(A + 1) * (B + 1)]; var t = new List<int>(); for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++) { float a = i * 2f * Mathf.PI / A, b = j * Mathf.PI / B; v[j * (A + 1) + i] = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)); if (i < A && j < B) { int k = j * (A + 1) + i; t.AddRange(new[] { k, k + 1, k + A + 1, k + 1, k + A + 2, k + A + 1 }); } } ball.vertices = v; ball.triangles = t.ToArray(); }
        var blue = Wet(0, 1000); blue.SetFloat("_ZT", 8f); Hang("The blue", stage, ball, blue); var top = Wet(1, 2450); top.SetFloat("_ZW", 1f); { var v = new Vector3[50]; var t = new int[48 * 3]; for (int i = 0; i <= 48; i++) v[i + 1] = new Vector3(Mathf.Cos(i * Mathf.PI / 24f), 0f, Mathf.Sin(i * Mathf.PI / 24f)) * 260f; for (int i = 0; i < 48; i++) { t[i * 3] = 0; t[i * 3 + 1] = i + 1; t[i * 3 + 2] = i + 2; } roof = Hang("The roof of the water", stage, new Mesh { name = "Roof", vertices = v, triangles = t }, top).transform; }
        shaftMat = Wet(2, 3010); shaftMat.SetFloat("_Src", 1f); shaftMat.SetFloat("_Dst", 1f); { var v = new List<Vector3>(); var u = new List<Vector2>(); var p = new List<Vector2>(); var t = new List<int>(); for (int i = 0; i < 26; i++) { float R(int q) => (float)D.Hash(i, q); float a = R(81) * 6.28f, d = 5f + R(82) * 40f, x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d, w = 1.4f + R(83) * 2.4f, r = R(84) * Mathf.PI; int o = v.Count; foreach (var q in new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(-1.5f, 1), new Vector2(1.5f, 1) }) { v.Add(new Vector3(x + Mathf.Cos(r) * w * q.x + q.y * 6f, -17f * q.y, z + Mathf.Sin(r) * w * q.x + q.y * 3f)); u.Add(new Vector2(q.x < 0 ? 0 : 1, 1 - q.y)); p.Add(new Vector2(i * 1.7f, 0)); } t.AddRange(new[] { o, o + 1, o + 2, o + 1, o + 3, o + 2 }); } var m = new Mesh { name = "Shafts of light" }; m.vertices = v.ToArray(); m.uv = u.ToArray(); m.uv2 = p.ToArray(); m.triangles = t.ToArray(); shafts = Hang("Shafts of light", wet, m, shaftMat).transform; }
        speckMat = Wet(3, 3020); speckMat.SetFloat("_Src", 5f); speckMat.SetFloat("_Dst", 10f); { var at = new Vector3[500]; for (int i = 0; i < 500; i++) at[i] = new Vector3((float)D.Hash(i, 91) * 30f, (float)D.Hash(i, 92) * 20f, (float)D.Hash(i, 93) * 30f); Hang("Specks adrift", stage, Specks(at, "Specks"), speckMat); }
        var air = Wet(4, 3030); air.SetFloat("_Src", 5f); air.SetFloat("_Dst", 10f); for (int i = 0; i < BN; i++) bp[i] = new Vector3(0, 99, 0); bubs = Specks(bp, "Bubbles"); bubs.MarkDynamic(); Hang("Bubbles", wet, bubs, air);
    }
    public void Bubble(Vector3 at, int n, float w) { for (int i = 0; i < n; i++) { bp[bi] = at + new Vector3(UnityEngine.Random.value - 0.5f, UnityEngine.Random.value - 0.5f, UnityEngine.Random.value - 0.5f) * w; bs[bi] = 1.1f + UnityEngine.Random.value; bi = (bi + 1) % BN; } }
    void Bubbles(float dt)
    {
        for (int i = 0; i < D.Vents.GetLength(0); i++) { float x = D.Vents[i, 0], z = D.Vents[i, 1], a = x - man9.at.x, b = z - man9.at.z; if (a * a + b * b < 45f * 45f && UnityEngine.Random.value < dt * 9f) Bubble(new Vector3(x, D.Ground(x, z) + 0.1f, z), 1, 0.4f); } float t = (float)(T % 10000.0);
        for (int i = 0; i < BN; i++) { var p = bp[i]; if (p.y < 90f) { p.y += bs[i] * dt; p.x += Mathf.Sin(t * 5f + i) * 0.25f * dt; p.z += Mathf.Cos(t * 4f + i * 2f) * 0.25f * dt; if (p.y > -0.05f) p.y = 99f; bp[i] = p; } if (p.y > 90f) p = new Vector3(0, -500f, 0); bv[i * 4] = bv[i * 4 + 1] = bv[i * 4 + 2] = bv[i * 4 + 3] = p; } bubs.vertices = bv;
    }

    // ---------- the light ---------- the hour above, and what of it comes down (look.js hour(); deep.js step())
    static readonly (float h, int sun, float light)[] Hours = { (0f, 0x9ab4e8, 0.26f), (4.6f, 0xb0b8e0, 0.24f), (6.2f, 0xffc890, 0.62f), (8.5f, 0xfff0d0, 0.80f), (13f, 0xfff8e4, 0.86f), (16.8f, 0xffecc0, 0.84f), (18.8f, 0xffa858, 0.72f), (20.2f, 0xd890a0, 0.34f), (21.6f, 0x9ab4e8, 0.26f), (24f, 0x9ab4e8, 0.26f) };
    static readonly int atOf = Shader.PropertyToID("_DeepAt"), sunOf = Shader.PropertyToID("_DeepSun"), dirOf = Shader.PropertyToID("_DeepSunDir"), netOf = Shader.PropertyToID("_DeepNet"), skyOf = Shader.PropertyToID("_DeepSky"), earthOf = Shader.PropertyToID("_DeepEarth"), lampOf = Shader.PropertyToID("_DeepLamp"), lampCOf = Shader.PropertyToID("_DeepLampC"), pearlOf = Shader.PropertyToID("_DeepPearl"), pearlCOf = Shader.PropertyToID("_DeepPearlC"), caveOf = Shader.PropertyToID("_DeepCave"), fogOf = Shader.PropertyToID("_DeepFog"), upOf = Shader.PropertyToID("_DeepUp"), lowOf = Shader.PropertyToID("_DeepLow"), timeOf = Shader.PropertyToID("_DeepTime");
    float dark; static Vector4 W(Color c, float k, float w = 0f) => new Vector4(c.r * k, c.g * k, c.b * k, w);
    void Light(float dt, LuminarSail.Sky sky)
    {
        float h = Mathf.Repeat(sky.hour, 24f); int i = 0; while (i < Hours.Length - 2 && h > Hours[i + 1].h) i++; var a = Hours[i]; var b = Hours[i + 1]; float u = Mathf.Clamp01((h - a.h) / (b.h - a.h)); Color sun = Color.Lerp(H(a.sun), H(b.sun), u); float light = Mathf.Lerp(a.light, b.light, u) * (1f - 0.5f * sky.cloud * sky.cloud) * (1f - 0.35f * sky.fog), night = 1f - D.Smooth(4.8f, 6.4f, h) * (1f - D.Smooth(19.4f, 21f, h));
        bool risen = h > 5.6f && h < 19.9f; float p = risen ? (h - 6f) / 13.5f : (h + 24f - 19.8f) % 24f / 9.9f, el = Mathf.Sin(Mathf.Clamp(p, 0.02f, 0.98f) * Mathf.PI) * (risen ? 1.05f : 0.8f) + 0.07f, az = Mathf.PI * (1f - p) * 0.9f + 0.2f; Vector3 dir = new Vector3(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(az) * Mathf.Cos(el) * 0.8f + 0.12f).normalized;
        var d = man9; float day = Mathf.Clamp(light / 0.86f, 0.1f, 1f), k = Mathf.Clamp01(-d.at.y / 28f); dark += ((D.Inside(d.at) ? 1f : 0f) - dark) * Mathf.Min(1f, dt * 1.5f); Color fog = new Color(Mathf.Lerp(0.16f, 0.05f, k), Mathf.Lerp(0.62f, 0.36f, k), Mathf.Lerp(0.80f, 0.60f, k)); fog = Color.Lerp(fog, new Color(0.02f, 0.09f, 0.19f), night * 0.86f) * ((0.72f + 0.28f * day) * (1f - 0.55f * dark)); float thick = Mathf.Lerp(0.021f, 0.027f, k) + night * 0.012f, sunk = (1f - night * 0.8f) * day * (1f - 0.6f * sky.cloud * sky.cloud);
        Color up = Color.Lerp(new Color(0.62f, 0.94f, 0.98f) * Mathf.Lerp(0.25f, 1f, day), fog, 0.35f * k), low = new Color(0.03f, 0.24f, 0.42f) * Mathf.Lerp(0.3f, 1f, day); float hemi = Mathf.Lerp(0.95f, 0.72f, k) * (1f - 0.58f * night) * (1f - 0.45f * dark), beam = 0.72f * day * (1f - 0.55f * k) * (1f - 0.7f * night) * (1f - 0.8f * dark); Vector3 from = dir * 40f; if (from.y < 20f) from.y = 20f; from.Normalize();
        float lamp = (1.15f + 0.2f * d.k.lamp) * Mathf.Max(night, Mathf.Max((d.k.lamp > 0 ? 1f : 0.55f) * dark, k > 0.6f ? 0.25f + 0.35f * d.k.lamp : 0f)); Vector3 g = D.Grotto;
        Shader.SetGlobalVector(atOf, stage.position); Shader.SetGlobalVector(sunOf, W(sun, beam)); Shader.SetGlobalVector(dirOf, from); Shader.SetGlobalVector(netOf, W(sun, 1f, sunk)); Shader.SetGlobalVector(skyOf, W(H(0xc8f4ff), hemi)); Shader.SetGlobalVector(earthOf, W(H(0x3a7a80), hemi)); Shader.SetGlobalVector(lampOf, new Vector4(d.at.x + Mathf.Sin(d.yaw) * 1.4f, d.at.y + 0.95f, d.at.z + Mathf.Cos(d.yaw) * 1.4f, d.k.lamp > 0 ? 24f : 17f)); Shader.SetGlobalVector(lampCOf, W(H(0xffe2a8), lamp));
        Shader.SetGlobalVector(pearlOf, new Vector4(g.x - 0.5f, great.localPosition.y + 2.1f, g.z - 3.6f, 15f)); Shader.SetGlobalVector(pearlCOf, W(H(0xc8e4ff), D.Great ? 0.7f : 1.5f + 0.2f * Mathf.Sin((float)(T % 10000.0) * 1.4f))); Shader.SetGlobalVector(caveOf, new Vector4(g.x, g.y, g.z, D.GR)); Shader.SetGlobalVector(fogOf, W(fog, 1f, thick)); Shader.SetGlobalVector(upOf, W(up, 1f, day * (1f - 0.8f * night))); Shader.SetGlobalVector(lowOf, W(low, 1f)); Shader.SetGlobalFloat(timeOf, (float)(T % 3600.0)); shaftMat.SetFloat("_Much", sunk * (1f - dark)); speckMat.SetFloat("_Much", 0.6f + 0.4f * day);
    }

    // ---------- down, and up again ----------
    public bool Here { get; private set; } public D.Diver Him => man9; D.Diver man9; double T; float yaw, pit, farNow, grabT, breath; Vector3 eye, held; bool snap, vented; Camera cam; float far0; bool post0; CameraClearFlags clear0; LuminarOrbit orbit; AudioLowPassFilter deaf; AudioSource one; AudioClip bubble9, kick9; GameObject over; Material hullMat; LuminarSail.Sky sky9;
    static Vector3 Way(float y, float p) => new Vector3(Mathf.Sin(y) * Mathf.Cos(p), -Mathf.Sin(p), Mathf.Cos(y) * Mathf.Cos(p)); public float Yaw => yaw; public Vector3 Boat { get; private set; } public Action<string> say;
    public void Enter(LuminarOrbit o, LuminarSail.Sky sky, GameObject hull, Vector3 boat)   // boat: where the ship lies, from the mark (the phone's way round)
    {
        sky9 = sky; stage.gameObject.SetActive(true); Here = true; Fit(); man9 = new D.Diver(D.Reckon(D.Worn)) { at = new Vector3(boat.x + 3.2f, -1.2f, boat.z), v = new Vector3(0f, -2f, 0f) }; Boat = boat; yaw = man9.yaw = Mathf.Atan2(-man9.at.x, -man9.at.z); pit = 0.3f; snap = true; grabT = 0f; breath = 1f; lay = bank = dark = 0f; vented = false; seenT.Clear(); T = sky.t;
        orbit = o; cam = o != null ? o.GetComponent<Camera>() : Camera.main; if (orbit != null) orbit.enabled = false; if (cam != null) { far0 = cam.farClipPlane; clear0 = cam.clearFlags; cam.clearFlags = CameraClearFlags.SolidColor; var u = cam.GetUniversalAdditionalCameraData(); post0 = u.renderPostProcessing; u.renderPostProcessing = false; deaf = cam.GetComponent<AudioListener>() != null ? cam.gameObject.AddComponent<AudioLowPassFilter>() : null; if (deaf != null) deaf.cutoffFrequency = 900f; } if (one == null) { one = gameObject.AddComponent<AudioSource>(); one.playOnAwake = false; one.spatialBlend = 0f; one.bypassListenerEffects = true; bubble9 = Blub(3, 0.5f); kick9 = Blub(7, 0.7f); }
        // the bottom of his ship, up above
        if (over != null) Destroy(over); if (hull != null) { over = Instantiate(hull); over.name = "His ship, from below"; over.transform.SetParent(stage, false); foreach (var c in over.GetComponentsInChildren<Collider>(true)) Destroy(c); foreach (var l in over.GetComponentsInChildren<Light>(true)) l.enabled = false; if (hullMat == null) { hullMat = new Material(paint) { name = "Her hull" }; hullMat.SetFloat("_Two", 1f); mats.Add(hullMat); } foreach (var r in over.GetComponentsInChildren<Renderer>(true)) { if (!(r is MeshRenderer) || r.GetComponent<MeshFilter>() == null) { r.enabled = false; continue; } var l = new Material[r.sharedMaterials.Length]; for (int i = 0; i < l.Length; i++) l[i] = hullMat; r.sharedMaterials = l; Plain(r); } }
        Bubble(new Vector3(man9.at.x, -1f, man9.at.z), 40, 1.6f); Step(0.001f, Vector3.zero, false);
    }
    public void Leave()
    {
        Here = false; if (stage != null) stage.gameObject.SetActive(false); if (over != null) Destroy(over); over = null; if (deaf != null) Destroy(deaf); deaf = null; if (cam != null) { cam.clearFlags = clear0; cam.farClipPlane = far0; cam.GetUniversalAdditionalCameraData().renderPostProcessing = post0; } if (orbit != null) orbit.enabled = true;
    }
    static AudioClip Blub(int seed, float secs) { const int rate = 22050; int n = (int)(rate * secs); var d = new float[n]; var r = new System.Random(seed); for (int b = 0; b < 9; b++) { int at = (int)(r.NextDouble() * n * 0.7); double f = 260 + r.NextDouble() * 520, p = 0; int len = (int)(rate * (0.05 + r.NextDouble() * 0.07)); for (int i = 0; i < len && at + i < n; i++) { double u = i / (double)len; p += f * (1 + 0.9 * u) / rate * Math.PI * 2; d[at + i] += (float)(Math.Sin(p) * Math.Sin(u * Math.PI) * 0.22); } } var c = AudioClip.Create("Bubbles", n, 1, rate, false); c.SetData(d, 0); return c; }
    void Blow(bool big, float v) { if (one != null) one.PlayOneShot(big ? kick9 : bubble9, v * LuminarSounds.Effects); }
    public void Look(float x, float y) { yaw = Wrap(yaw - x); pit = Mathf.Clamp(pit + y, -1.15f, 1.25f); }
    public void Kick() { if (man9.Dash()) { Blow(true, 0.5f); Bubble(man9.at, 10, 0.6f); } }

    // one moment of it. stick: across, and along the way he looks; up: 1 rising, -1 sinking. True when he's out of air
    public bool Step(float dt, Vector3 want, bool still)   // want: x across, y along, z up
    {
        T += dt; Vector3 f = Way(yaw, pit), m = new Vector3(f.x * want.y - Mathf.Cos(yaw) * want.x, f.y * want.y + want.z, f.z * want.y + Mathf.Sin(yaw) * want.x); if (m.magnitude > 1f) m.Normalize(); if (man9.kick > 0f && m.magnitude < 0.2f) { m.x = Mathf.Sin(man9.yaw); m.z = Mathf.Cos(man9.yaw); } float had = man9.air; bool gone = man9.Tick(dt, m);
        if (man9.vent && !vented) Blow(false, 0.6f); vented = man9.vent; if (had > man9.k.air * 0.25f && man9.air <= man9.k.air * 0.25f) { say?.Invoke("A quarter of your air left. Up, or to a stream of bubbles."); LuminarSounds.Play("blip", 0.7f); }
        grabT -= dt; Pose(dt, grabT > 0f); if ((breath -= dt) < 0f) { breath = 2.6f + UnityEngine.Random.value; Bubble(new Vector3(man9.at.x + Mathf.Sin(man9.yaw) * 0.8f * lay, man9.at.y + 0.7f * (1f - lay) + 0.15f, man9.at.z + Mathf.Cos(man9.yaw) * 0.8f * lay), 6, 0.22f); Blow(false, 0.28f); }
        Bubbles(dt); Swim(dt); Creatures(dt); Light(dt, sky9); Eye(dt); Watch(dt); return gone;
    }
    public void Under(Vector3 boat, float y, Quaternion turned) { Boat = boat; if (over != null) { over.transform.localPosition = new Vector3(boat.x, y, -boat.z); over.transform.localRotation = turned; } }
    void Eye(float dt)   // the view swims behind him
    {
        bool cave = D.Inside(man9.at); float ds = cave ? 3f : 4.1f, far = ds; Vector3 f = Way(yaw, pit), to = man9.at + Vector3.up * 0.85f; for (float j = 0.5f; j <= ds; j += 0.35f) { Vector3 q = to - f * j; if (q.y < D.Ground(q.x, q.z) + 0.3f) { far = Mathf.Max(0.9f, j - 0.4f); break; } } if (snap) { farNow = far; held = to; } farNow += (far - farNow) * Mathf.Min(1f, dt * (far < farNow ? 14f : 2.5f)); held += (to - held) * (1f - Mathf.Exp(-dt * 8f)); snap = false;
        eye = held - f * farNow; eye.y = Mathf.Min(-0.25f, eye.y); Vector3 at = held + f * 3f; if (cam != null) { if (cam.farClipPlane != 130f) cam.farClipPlane = 130f; Vector3 U(Vector3 v) => stage.position + new Vector3(v.x, v.y, -v.z); cam.transform.SetPositionAndRotation(U(eye), Quaternion.LookRotation(U(at) - U(eye))); } roof.localPosition = new Vector3(man9.at.x, 0f, -man9.at.z); shafts.localPosition = new Vector3(Mathf.Round(man9.at.x / 12f) * 12f, 0f, Mathf.Round(man9.at.z / 12f) * 12f);
    }

    // ---------- what's in reach ---------- "" for nothing; "!" first: not yet
    public string What(out int which)
    {
        which = -1; Vector3 me = man9.at; for (int i = 0; i < clams.Length; i++) { Vector3 d = clams[i].t.localPosition - me; if (d.x * d.x + d.z * d.z < 1.9f * 1.9f && Mathf.Abs(d.y) < 2.2f) { which = i; return !clams[i].full ? "" : clams[i].open > 0.55f ? "pearl" : "!Wait for it to open"; } }
        { Vector3 d = chest.localPosition - me; if (!D.Chest && d.x * d.x + d.z * d.z < 2.3f * 2.3f && Mathf.Abs(d.y) < 2.4f) return "chest"; d = great.localPosition - me; d.z += 1f; if (!D.Great && d.x * d.x + d.z * d.z < 3.6f * 3.6f && D.Inside(me)) return "great"; float a = Boat.x - me.x, b = Boat.z - me.z; if (me.y > -3.5f && a * a + b * b < 121f) return "out"; } return "";
    }
    public void Took(string what, int which) { grabT = 0.7f; if (what == "pearl") { D.Take(which); clams[which].full = false; Bubble(clams[which].t.localPosition + Vector3.up * 0.5f, 8, 0.4f); } else if (what == "chest") Bubble(chest.localPosition + Vector3.up * 0.6f, 26, 0.8f); }
}
