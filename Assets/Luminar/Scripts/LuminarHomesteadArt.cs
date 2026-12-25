using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using R = LuminarHomesteadRules;

// What stands at the Homestead: every building, tree, crop and animal, the very ones the phone's game draws, from
// Resources/Homestead/pieces.bytes (written by Tools/art/homestead.js out of Web/homestead/look.js). Drawn with the hunt's one
// painted material (LuminarHuntArt), and a second that glows for windows and lamps after dusk.
public static class LuminarHomesteadArt
{
    [Serializable] sealed class Piece { public string id; public bool glow, glass; public float[] lights, spin, swing, smoke, flame; }
    [Serializable] sealed class Kind { public string id; public int kind, wings; public float speed, dip; public float[] legs, head, tail; }
    [Serializable] sealed class Book { public Piece[] pieces; public Kind[] beasts; }
    static Dictionary<string, Mesh> meshes; static readonly Dictionary<string, Piece> pieces = new Dictionary<string, Piece>(); static Kind[] kinds = new Kind[0]; static Material glow; static Sprite puff;
    static void Load()
    {
        if (meshes != null) return; meshes = new Dictionary<string, Mesh>(); var a = Resources.Load<TextAsset>("Homestead/pieces"); if (a == null) { Debug.LogWarning("[Luminar] Resources/Homestead/pieces.bytes is missing: the Homestead will be bare."); return; }
        var b = Read(a, meshes); if (b == null) return; foreach (var p in b.pieces) pieces[p.id] = p; kinds = b.beasts;
    }
    // a file of meshes (the forge's weapons are one as well: LuminarForgeArt)
    public static void Meshes(TextAsset a, Dictionary<string, Mesh> into) => Read(a, into);
    static Book Read(TextAsset a, Dictionary<string, Mesh> into)
    {
        Book book; using (var r = new BinaryReader(new MemoryStream(a.bytes)))
        {
            r.ReadBytes(4); int count = r.ReadInt32();
            for (int m = 0; m < count; m++)
            {
                string name = Encoding.ASCII.GetString(r.ReadBytes(r.ReadUInt16())); int n = r.ReadInt32(), t = r.ReadInt32(); float lim = r.ReadSingle() / 32767f; var v = new Vector3[n]; var nn = new Vector3[n]; var uv = new Vector2[n]; var tri = new int[t];
                for (int i = 0; i < n; i++) v[i] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) * lim; for (int i = 0; i < n; i++) nn[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()) / 127f;
                for (int i = 0; i < n; i++) uv[i] = LuminarHuntArt.Uv(new Color(r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f)); for (int i = 0; i < t; i++) tri[i] = r.ReadUInt16();
                var k = new Mesh { name = name, vertices = v, normals = nn, uv = uv, triangles = tri }; k.RecalculateBounds(); into[name] = k;
            }
            book = JsonUtility.FromJson<Book>(Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())));
        }
        LuminarHuntArt.Settle(); return book;
    }
    public static Mesh MeshOf(string name) { Load(); return meshes.TryGetValue(name, out var m) ? m : null; }
    static Vector3 V(float[] a) => a != null && a.Length >= 3 ? new Vector3(a[0], a[1], a[2]) : Vector3.zero; static bool Has(float[] a) => a != null && a.Length >= 3;

    // windows and lamps: the same picture, giving its own light. night: 0..1
    static Material Glow { get { if (glow == null) { var p = LuminarHuntArt.Painted; glow = new Material(p); glow.EnableKeyword("_EMISSION"); if (glow.HasProperty("_EmissionMap")) glow.SetTexture("_EmissionMap", p.mainTexture); Night(0f); } return glow; } }
    static Material ember; public static Material Ember { get { if (ember == null) { ember = new Material(Glow); if (ember.HasProperty("_EmissionColor")) ember.SetColor("_EmissionColor", Color.white * 1.6f); } return ember; } }   // embers and candles, lit at any hour
    public static void Night(float n) { if (glow != null && glow.HasProperty("_EmissionColor")) glow.SetColor("_EmissionColor", Color.white * Mathf.Lerp(0.05f, 1.5f, n)); }
    public static Sprite Puff { get { if (puff == null) { const int S = 32; var t = new Texture2D(S, S, TextureFormat.RGBA32, false); for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f; t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d))); } t.Apply(false); puff = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S); } return puff; } }

    // one piece, standing on its own middle, its front toward +z
    public sealed class Look
    {
        public GameObject go; public string key = ""; public Transform spin, swing; public readonly List<Vector4> lights = new List<Vector4>(); public bool flame; public Vector3 flameAt, smokeAt; public bool smoke; MeshFilter main; GameObject extra;
        public Look(string k, Transform under, bool ghost = false)
        {
            Load(); var q = R.Get(k); go = new GameObject(q.name); go.transform.SetParent(under, false); pieces.TryGetValue(k, out var p);
            if (q.field) { main = Part("Soil", MeshOf("soil")); return; } if (q.fruit != null) { main = Part(q.name, MeshOf($"fruit:{k}:{(ghost ? 4 : 0)}")); return; } if (q.path) return;
            main = Part(q.name, MeshOf(k)); if (k == "smithy") { Part("Patterns", MeshOf("smithy:patterns")); LuminarStrawMan.Make(go.transform, new Vector3(1.6f, 0.2f, 1.95f), !ghost); } if (p == null) return; if (p.glow) Part("Windows", MeshOf(k + ":glow"), Glow); if (Has(p.spin)) { spin = Part("Sails", MeshOf(k + ":spin")).transform; spin.localPosition = V(p.spin); } if (Has(p.swing)) { swing = Part("Swing", MeshOf(k + ":swing")).transform; swing.localPosition = V(p.swing); }
            for (int i = 0; p.lights != null && i + 3 < p.lights.Length; i += 4) lights.Add(new Vector4(p.lights[i], p.lights[i + 1], p.lights[i + 2], p.lights[i + 3])); if (Has(p.flame)) { flame = true; flameAt = V(p.flame); } if (Has(p.smoke)) { smoke = true; smokeAt = V(p.smoke); }
        }
        MeshFilter Part(string n, Mesh m, Material mat = null) => LuminarHuntArt.Put(n, go.transform, m, mat).GetComponent<MeshFilter>();
        // a field's soil and crop, a fruit tree's age and fruit
        public void Field(bool wet, string crop, int stage) { main.sharedMesh = MeshOf(wet ? "soil:wet" : "soil"); string want = crop == "" ? "" : $"crop:{crop}:{stage}"; if (want == key) return; key = want; if (extra != null) UnityEngine.Object.Destroy(extra); extra = want == "" ? null : LuminarHuntArt.Put("Crop", go.transform, MeshOf(want)); }
        public void Fruit(string k, int stage) { string want = $"fruit:{k}:{stage}"; if (want == key) return; key = want; main.sharedMesh = MeshOf(want); }
        // things he walks round: a trunk, or the shape itself (so he can stand in the stable and cross the bridge)
        public void Solid(R.Item q)
        {
            if (q.Tree) { var c = go.AddComponent<CapsuleCollider>(); c.radius = q.id == "willow" ? 0.4f : 0.28f; c.height = 3f; c.center = q.id == "swing" ? new Vector3(-1.1f, 1.5f, -0.4f) : new Vector3(0, 1.5f, 0); return; }
            if (!q.solid && !q.over) return; if (q.id == "vine" || q.cat == 4 && !q.over) { var b = go.AddComponent<BoxCollider>(); b.size = new Vector3((float)q.w, 1.3f, 0.35f); b.center = new Vector3(0, 0.65f, 0); return; } main.gameObject.AddComponent<MeshCollider>().sharedMesh = main.sharedMesh;
        }
        public void Tint(Color c) { var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", c); b.SetColor("_Color", c); foreach (var r in go.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(b); }
    }

    // an animal: legs that step, a head that goes down to graze, a dove's wings, a dog's tail. It faces its own +z.
    public sealed class Beast
    {
        public readonly GameObject go; public readonly string k; public readonly float speed; readonly Transform head, tail; readonly List<Transform> legs = new List<Transform>(), wings = new List<Transform>(); readonly float dip; float t = UnityEngine.Random.value * 9f, amble, down;
        public Beast(string k, int which, Transform under)
        {
            Load(); this.k = k; go = new GameObject(char.ToUpper(k[0]) + k.Substring(1)); go.transform.SetParent(under, false); var of = Array.FindAll(kinds, q => q.id == k); if (of.Length == 0) return; var d = of[which % of.Length]; speed = d.speed; dip = d.dip; string id = $"beast:{k}:{d.kind}"; LuminarHuntArt.Put("Body", go.transform, MeshOf(id));
            if (MeshOf(id + ":head") != null) { head = LuminarHuntArt.Put("Head", go.transform, MeshOf(id + ":head")).transform; head.localPosition = V(d.head); } if (Has(d.tail)) { tail = LuminarHuntArt.Put("Tail", go.transform, MeshOf(id + ":tail")).transform; tail.localPosition = V(d.tail); }
            for (int i = 0; d.legs != null && i * 3 + 2 < d.legs.Length; i++) { var l = LuminarHuntArt.Put("Leg", go.transform, MeshOf($"{id}:leg{i}")).transform; l.localPosition = new Vector3(d.legs[i * 3], d.legs[i * 3 + 1], d.legs[i * 3 + 2]); legs.Add(l); } for (int i = 0; i < d.wings; i++) wings.Add(LuminarHuntArt.Put("Wing", go.transform, MeshOf($"{id}:wing{i}")).transform);
        }
        public void Tick(float dt, float v, bool graze)
        {
            t += dt; float s = t * (k == "hen" ? 14f : 6.5f); amble = Mathf.Lerp(amble, v > 0.05f ? 0.5f : 0f, 1f - Mathf.Exp(-6f * dt)); down = Mathf.Lerp(down, graze ? 1f : 0f, 1f - Mathf.Exp(-3f * dt));
            for (int i = 0; i < legs.Count; i++) legs[i].localRotation = Quaternion.Euler(Mathf.Sin(s + (i == 0 || i == 3 ? 0f : Mathf.PI)) * amble * Mathf.Rad2Deg, 0, 0);
            if (head != null) head.localRotation = Quaternion.Euler((down * dip + (k == "hen" ? 0.12f * Mathf.Sin(t * 5f) * (0.3f + down) : 0.05f * Mathf.Sin(t * 1.3f))) * Mathf.Rad2Deg, 8f * Mathf.Sin(t * 0.6f) * (1f - down), 0); if (tail != null) tail.localRotation = Quaternion.Euler(-40f, 0, 28f * Mathf.Sin(t * 13f));
            for (int i = 0; i < wings.Count; i++) wings[i].localRotation = Quaternion.Euler(0, 0, (i == 0 ? 1f : -1f) * Mathf.Sin(t * 15f) * 46f * (v > 0.05f ? 1f : 0f));
        }
    }

    // the paths, one mesh laid over the ground: a tile every two metres, soft-edged by a few loose corners
    public static Mesh Paths(IEnumerable<R.Thing> items, Func<float, float, float> ground)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); Color[] dirt = { new Color(0.62f, 0.50f, 0.34f), new Color(0.58f, 0.46f, 0.31f) }, stone = { new Color(0.70f, 0.67f, 0.60f), new Color(0.64f, 0.61f, 0.55f), new Color(0.74f, 0.71f, 0.64f) }; Color joint = new Color(0.44f, 0.42f, 0.33f);
        void Quad(float x, float z, float hx, float hz, Color c, float up) { int s = v.Count; for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { float a = x + (i * 2 - 1) * hx, b = z + (j * 2 - 1) * hz; v.Add(new Vector3(a, ground(a, b) + up, b)); uv.Add(LuminarHuntArt.Uv(c)); } t.AddRange(new[] { s, s + 2, s + 1, s + 1, s + 2, s + 3 }); }
        foreach (var o in items) { if (!R.Get(o.k).path) continue; float x = (float)o.x, z = (float)o.z; int seed = Mathf.Abs(o.i * 7); bool st = o.k == "stone"; for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) { float cx = x - 0.75f + i * 0.5f, cz = z - 0.75f + j * 0.5f; Quad(cx, cz, 0.25f, 0.25f, st ? joint : dirt[(seed + i * 3 + j * 5) % 2], 0.035f); if (st) Quad(cx, cz, 0.215f, 0.215f, stone[(seed + i * 2 + j) % 3], 0.055f); } }
        LuminarHuntArt.Settle(); var m = new Mesh { name = "Paths", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v.ToArray(), uv = uv.ToArray(), triangles = t.ToArray() }; m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
}
