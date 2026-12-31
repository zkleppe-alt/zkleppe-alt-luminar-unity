using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// What a demon looks like and how it moves: the browser game's own four (3dlumi's demons2.js: the Raker, the Hound, the Ogre, the Gorger), on their
// joints, from Resources/Demons/demons.bytes (Tools/art/demons.js). Nothing is baked: every frame the joints go back to rest and the pose of the
// moment is laid over it, from what LuminarClaw says it is doing, so what you read in its body is exactly when the blow comes.
// what any foe's body is told by the fight (LuminarClaw sets these every frame), and the ring on the ground that warns of its blow
public abstract class LuminarFoe : MonoBehaviour
{
    [NonSerialized] public float wind = -1f, blow = -1f, hurt, lay, speed, guard, mark = -1f; [NonSerialized] public bool open, reel, dead, mad, shielded; [NonSerialized] public Vector3 struck = Vector3.back; [NonSerialized] public Transform watch;
    public abstract void Fall(Vector3 how); public virtual void Break() { shielded = false; }
}

public sealed class LuminarDemon : LuminarFoe
{
    sealed class Hide { public Mesh mesh; public string[] joints; public int[] parent; public Vector3[] at; public Vector3 head; public (Vector3 p, float r, int j)[] eyes; public (Vector3 p, float r, int c, int j)[] glows; public (Vector3 p, float len, int c, int j)[] drips; public bool wings; public float wy, wz, ws; public int wj; public LuminarPaintedFoe.Beast art; }
    static Dictionary<string, Hide> hides; static Mesh ball, wingMesh, board; static readonly Dictionary<int, Material> plain = new Dictionary<int, Material>(), skins = new Dictionary<int, Material>(); static Sprite ringSprite;
    static readonly int Emission = Shader.PropertyToID("_EmissionColor");

    static void Load()
    {
        hides = new Dictionary<string, Hide>(); var a = Resources.Load<TextAsset>("Demons/demons"); if (a == null) { Debug.LogWarning("[Luminar] Resources/Demons/demons.bytes is missing: the demons stay capsules."); return; }
        using (var r = new BinaryReader(new MemoryStream(a.bytes)))
        {
            string Name() { int n = r.ReadUInt16(); return Encoding.ASCII.GetString(r.ReadBytes(n)); } Vector3 P() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            r.ReadBytes(4); int many = r.ReadInt32();
            for (int q = 0; q < many; q++)
            {
                string id = Name(); int nj = r.ReadByte(); var h = new Hide { joints = new string[nj], parent = new int[nj], at = new Vector3[nj] }; for (int i = 0; i < nj; i++) { h.joints[i] = Name(); h.parent[i] = r.ReadSByte(); h.at[i] = P(); }
                int n = r.ReadInt32(), tris = r.ReadInt32(); float s = r.ReadSingle(); var v = new Vector3[n]; var nn = new Vector3[n]; var uv = new Vector2[n]; var w = new BoneWeight[n]; var t = new int[tris];
                for (int i = 0; i < n; i++) v[i] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / s; for (int i = 0; i < n; i++) nn[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized; for (int i = 0; i < n; i++) uv[i] = LuminarHuntArt.Uv(new Color(r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f));
                for (int i = 0; i < n; i++) { w[i].boneIndex0 = r.ReadByte(); w[i].boneIndex1 = r.ReadByte(); w[i].boneIndex2 = r.ReadByte(); w[i].boneIndex3 = r.ReadByte(); }
                for (int i = 0; i < n; i++) { float a0 = r.ReadByte(), b = r.ReadByte(), c = r.ReadByte(), d = r.ReadByte(), sum = Mathf.Max(1f, a0 + b + c + d); w[i].weight0 = a0 / sum; w[i].weight1 = b / sum; w[i].weight2 = c / sum; w[i].weight3 = d / sum; }
                for (int i = 0; i < tris; i++) t[i] = r.ReadUInt16();
                var poses = new Matrix4x4[nj]; for (int i = 0; i < nj; i++) poses[i] = Matrix4x4.TRS(-h.at[i], Quaternion.identity, Vector3.one);   // every joint stands square at rest
                h.mesh = new Mesh { name = "Demon " + id, vertices = v, normals = nn, uv = uv, boneWeights = w, bindposes = poses, triangles = t }; h.mesh.RecalculateBounds(); h.head = P();
                h.eyes = new (Vector3, float, int)[r.ReadByte()]; for (int i = 0; i < h.eyes.Length; i++) h.eyes[i] = (P(), r.ReadSingle(), r.ReadByte()); h.glows = new (Vector3, float, int, int)[r.ReadByte()]; for (int i = 0; i < h.glows.Length; i++) h.glows[i] = (P(), r.ReadSingle(), r.ReadInt32(), r.ReadByte());
                h.drips = new (Vector3, float, int, int)[r.ReadByte()]; for (int i = 0; i < h.drips.Length; i++) { h.drips[i] = (P(), r.ReadSingle(), r.ReadInt32(), r.ReadByte()); r.ReadByte(); } h.wings = r.ReadByte() == 1; if (h.wings) { h.wy = r.ReadSingle(); h.wz = r.ReadSingle(); h.ws = r.ReadSingle(); h.wj = r.ReadByte(); } Paint(id, h); hides[id] = h;
            }
        }
        LuminarHuntArt.Settle(); ball = new LuminarHuntArt.Shape().Ball(0xffffff, Vector3.zero, Vector3.one, default, 0f, 8, 6).Mesh("Demon ball");
        // one ragged little wing, out to +x
        var P2 = new[] { new Vector2(0, 0), new Vector2(0.62f, 0.32f), new Vector2(0.6f, 0f), new Vector2(0.5f, -0.1f), new Vector2(0.47f, -0.24f), new Vector2(0.38f, -0.12f), new Vector2(0.3f, -0.3f), new Vector2(0.22f, -0.14f), new Vector2(0.08f, -0.26f) }; var wv = new List<Vector3>(); var wt = new List<int>();
        for (int side = 0; side < 2; side++) { int b = wv.Count; foreach (var p in P2) wv.Add(p); for (int i = 1; i < P2.Length - 1; i++) { wt.Add(b); wt.Add(b + (side == 0 ? i : i + 1)); wt.Add(b + (side == 0 ? i + 1 : i)); } } wingMesh = new Mesh { name = "Demon wing", vertices = wv.ToArray(), triangles = wt.ToArray() }; wingMesh.RecalculateNormals(); wingMesh.RecalculateBounds();
        var bs = new LuminarHuntArt.Shape().Rod(0x5a3f28, Vector3.zero, 0.36f, 0.36f, 0.05f, new Vector3(90, 0, 0), 18).Ball(0x54525a, new Vector3(0, 0, 0.05f), new Vector3(0.12f, 0.12f, 0.09f)).Rod(0xd8cfb8, new Vector3(0, 0, 0.17f), 0.035f, 0f, 0.16f, new Vector3(90, 0, 0), 6); for (int i = 0; i < 4; i++) bs.Box(0x3c3a40, new Vector3(0, 0, 0.03f), new Vector3(0.05f, 0.66f, 0.018f), new Vector3(0, 0, i * 45));
        for (int i = 0; i < 16; i++) { float an = i * Mathf.PI / 8f; bs.Box(0x3c3a40, new Vector3(Mathf.Sin(an) * 0.35f, Mathf.Cos(an) * 0.35f, 0.01f), new Vector3(0.15f, 0.06f, 0.07f), new Vector3(0, 0, -i * 22.5f)); if (i % 2 == 0) bs.Rod(0xd8cfb8, new Vector3(Mathf.Sin(an) * 0.41f, Mathf.Cos(an) * 0.41f, 0.02f), 0.025f, 0f, 0.09f, new Vector3(0, 0, -i * 22.5f), 5); } board = bs.Mesh("Demon shield");
    }
    // the artist's own painting of it, where there is one: the same joints, where he drew them; his eyes are painted on
    static void Paint(string id, Hide h)
    {
        var b = LuminarPaintedFoe.Of(id); if (b == null || b.at.Length != h.at.Length) return; h.art = b; h.at = b.at; int n = b.body.mesh.vertexCount; var w = new BoneWeight[n]; for (int i = 0; i < n; i++) { int o = i * 4; float sum = Mathf.Max(1f, b.body.weight[o] + b.body.weight[o + 1] + b.body.weight[o + 2] + b.body.weight[o + 3]); w[i].boneIndex0 = b.body.joint[o]; w[i].boneIndex1 = b.body.joint[o + 1]; w[i].boneIndex2 = b.body.joint[o + 2]; w[i].boneIndex3 = b.body.joint[o + 3]; w[i].weight0 = b.body.weight[o] / sum; w[i].weight1 = b.body.weight[o + 1] / sum; w[i].weight2 = b.body.weight[o + 2] / sum; w[i].weight3 = b.body.weight[o + 3] / sum; }
        var poses = new Matrix4x4[h.at.Length]; for (int i = 0; i < poses.Length; i++) poses[i] = Matrix4x4.TRS(-h.at[i], Quaternion.identity, Vector3.one); h.mesh = b.body.mesh; h.mesh.boneWeights = w; h.mesh.bindposes = poses; h.eyes = new (Vector3, float, int)[0]; h.glows = new (Vector3, float, int, int)[0]; for (int i = 0; i < h.drips.Length && i < b.drips.Length; i++) h.drips[i].p = b.drips[i];
    }
    static Material Skin(Texture2D t, int tint) { int key = tint ^ (t.GetHashCode() << 8 | 0x40000000); if (skins.TryGetValue(key, out var m) && m != null) return m; return skins[key] = LuminarPaintedFoe.Skin(t, new Color((tint >> 16 & 255) / 255f, (tint >> 8 & 255) / 255f, (tint & 255) / 255f)); }
    static Material Plain(int c) { if (plain.TryGetValue(c, out var m) && m != null) return m; var s = Shader.Find("Universal Render Pipeline/Unlit"); if (s == null) s = Shader.Find("Unlit/Color"); var col = new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f); m = new Material(s) { color = col }; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col); return plain[c] = m; }
    static Material Skin(int tint) { if (skins.TryGetValue(tint, out var m) && m != null) return m; var c = new Color((tint >> 16 & 255) / 255f, (tint >> 8 & 255) / 255f, (tint & 255) / 255f); m = new Material(LuminarHuntArt.Painted) { color = c }; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); m.EnableKeyword("_EMISSION"); if (m.HasProperty(Emission)) m.SetColor(Emission, Color.black); return skins[tint] = m; }
    public static Sprite Ring { get { if (ringSprite != null) return ringSprite; var tx = new Texture2D(128, 128, TextureFormat.RGBA32, false); for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float d = new Vector2(x - 63.5f, y - 63.5f).magnitude / 63.5f; tx.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1f - Mathf.Abs(d - 0.95f) / 0.045f))); } tx.Apply(false); return ringSprite = Sprite.Create(tx, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 64f); } }   // two across, so a scale is a radius

    // ---------- one of them ----------
    Hide h; string kind; LuminarDemonRules.Kind k; Transform rig, shield, ring; Transform[] bones; readonly Dictionary<string, Transform> by = new Dictionary<string, Transform>(); readonly List<Transform> eyes = new List<Transform>(), drips = new List<Transform>(), wings = new List<Transform>(); SkinnedMeshRenderer skin; SpriteRenderer ringR; MaterialPropertyBlock block; float flash = -1f, size;
    float t, ph, sp, blink, shut, look, dying, hop, up = 1f, gone = -1f; Vector3 fling;

    public static LuminarDemon Make(Transform under, LuminarDemonRules.Kind k, int level, int tint, float extra)
    {
        if (hides == null || ball == null) Load(); if (!hides.TryGetValue(k.model, out var h)) return null;
        var g = new GameObject("Look"); g.transform.SetParent(under, false); var d = g.AddComponent<LuminarDemon>(); d.h = h; d.k = k; d.kind = k.model; float own = Mathf.Max(0.01f, under.lossyScale.y); d.size = k.size * (0.93f + Mathf.Min(0.35f, level * 0.012f)) * extra / own; g.transform.localScale = Vector3.one * d.size; d.Build(tint); return d;
    }
    GameObject Bit(string name, Mesh m, Material mat, Transform on, Vector3 at, Vector3 scale) { var g = LuminarHuntArt.Put(name, on, m, mat); g.transform.localPosition = at; g.transform.localScale = scale; g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g; }
    void Build(int tint)
    {
        rig = new GameObject("Rig").transform; rig.SetParent(transform, false); bones = new Transform[h.joints.Length];
        for (int i = 0; i < bones.Length; i++) { var b = new GameObject(h.joints[i]).transform; b.SetParent(h.parent[i] < 0 ? rig : bones[h.parent[i]], false); b.localPosition = h.at[i] - (h.parent[i] < 0 ? Vector3.zero : h.at[h.parent[i]]); bones[i] = b; by[h.joints[i]] = b; }
        var s = new GameObject("Hide"); s.transform.SetParent(rig, false); skin = s.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = h.mesh; skin.sharedMaterial = h.art != null ? Skin(h.art.skin, tint) : Skin(tint); skin.bones = bones; skin.rootBone = rig; skin.localBounds = new Bounds(new Vector3(0, 0.8f, 0), new Vector3(3.4f, 3.4f, 3.4f)); block = new MaterialPropertyBlock();
        int eye = kind == "pounce" ? 0xffc83a : kind == "claw" ? 0xff5a3a : kind == "brute" ? 0xff8a2a : 0xb8ff5a;
        foreach (var e in h.eyes) { var g = new GameObject("Eye").transform; g.SetParent(bones[e.j], false); g.localPosition = e.p - h.at[e.j]; Bit("Ball", ball, Plain(eye), g, Vector3.zero, Vector3.one * e.r); Bit("Slit", ball, Plain(0x0a0206), g, new Vector3(0, 0, e.r * 0.74f), new Vector3(e.r * 0.26f, e.r * 0.8f, e.r * 0.3f)); eyes.Add(g); }
        foreach (var e in h.glows) Bit("Glow", ball, Plain(e.c), bones[e.j], e.p - h.at[e.j], Vector3.one * e.r);
        foreach (var e in h.drips) { var g = new GameObject("Drip").transform; g.SetParent(bones[e.j], false); g.localPosition = e.p - h.at[e.j]; float l = Mathf.Max(0.01f, e.len); Bit("Strand", ball, Plain(e.c), g, new Vector3(0, -l / 2f, 0), new Vector3(0.005f, l / 2f, 0.005f)); Bit("Drop", ball, Plain(e.c), g, new Vector3(0, -l, 0), new Vector3(0.014f, 0.02f, 0.014f)); drips.Add(g); }
        if (h.art != null && h.art.wing != null && h.wings) for (int sd = -1; sd <= 1; sd += 2) { var a = h.art.wing.at; var g = Bit("Wing", h.art.wing.mesh, Skin(h.art.wingSkin, tint), bones[h.wj], new Vector3(-sd * a.x, a.y, a.z) - h.at[h.wj], new Vector3(-sd, 1f, 1f)).transform; g.localRotation = Quaternion.Euler(0, sd * 14.3f, 0); wings.Add(g); }   // (drawn as his left)
        else if (h.wings) for (int sd = -1; sd <= 1; sd += 2) { var g = Bit("Wing", wingMesh, Plain(0x4a1820), bones[h.wj], new Vector3(sd * 0.14f, h.wy, h.wz) - h.at[h.wj], new Vector3(sd * h.ws, h.ws, 1f)); g.transform.localRotation = Quaternion.Euler(0, sd * 14.3f, 0); }
        if (k.shield > 0f) { var own = LuminarPaintedFoe.Whole("shield"); var g = own != null ? LuminarHuntArt.Put("Shield", transform, own.parts[0].mesh, own.skin) : LuminarHuntArt.Put("Shield", transform, board); shield = g.transform; }
        ring = new GameObject("Warning").transform; ring.SetParent(transform.parent, false); ringR = ring.gameObject.AddComponent<SpriteRenderer>(); ringR.sprite = Ring; ringR.enabled = false; blink = 2f + UnityEngine.Random.value * 3f; t = UnityEngine.Random.value * 10f; ph = UnityEngine.Random.value * 6f;
    }

    // it's dead: it comes away from what it was, falls where the blow sent it, and sinks into the ground
    public override void Fall(Vector3 how) { dead = true; wind = blow = mark = -1f; open = reel = false; fling = how; gone = 0f; if (ring != null) Destroy(ring.gameObject); ring = null; transform.SetParent(null, true); if (shield != null) shield.gameObject.SetActive(false); }
    public override void Break() { if (shield == null) return; for (int i = 0; i < 9; i++) LuminarFx.Splinter(shield.position, i % 3 == 0 ? 0x3c3a40 : 0x5a3f28); shielded = false; }

    // turn a joint, in the browser's own sense (radians; its x runs the other way, so y and z turn back)
    void R(string n, float x, float y = 0f, float z = 0f) { if (by.TryGetValue(n, out var b)) b.localRotation *= Quaternion.AngleAxis(x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(-z * Mathf.Rad2Deg, Vector3.forward); }
    void P(string n, float y, float z = 0f) { if (by.TryGetValue(n, out var b)) b.localPosition += new Vector3(0, y, z); }
    void S(string n, float s, float sy = -1f) { if (by.TryGetValue(n, out var b)) b.localScale = new Vector3(s, sy < 0f ? s : sy, s); }
    static float Sm(float u) => u * u * (3f - 2f * u); static float Sin(float a) => Mathf.Sin(a);

    void LateUpdate()
    {
        float dt = Mathf.Min(0.1f, Time.deltaTime); if (dt <= 0f) return; t += dt; for (int i = 0; i < bones.Length; i++) { bones[i].localRotation = Quaternion.identity; bones[i].localScale = Vector3.one; bones[i].localPosition = h.at[i] - (h.parent[i] < 0 ? Vector3.zero : h.at[h.parent[i]]); } rig.localRotation = Quaternion.identity; rig.localPosition = Vector3.zero;
        if (gone >= 0f) { gone += dt; transform.position += fling * dt + Vector3.down * (gone > 1.3f ? 0.9f * dt : 0f); fling *= Mathf.Exp(-7f * dt); if (gone > 2.4f) { Destroy(gameObject); return; } }
        sp += (Mathf.Min(6f, speed) - sp) * Mathf.Min(1f, dt * 8f); bool moving = sp > 0.15f, tell = wind >= 0f, hit = blow >= 0f; float run = Mathf.Clamp01((sp - 1.3f) / 1.2f), wk = Mathf.Clamp01(sp / 0.6f) * (moving ? 1f : 0f); ph += dt * (2.2f + sp * 3.2f) * (kind == "brute" ? 0.7f : kind == "spit" ? 0.75f : 1f); float s1 = Sin(ph), c1 = Mathf.Cos(ph);
        float wu = tell ? Sm(Mathf.Clamp01(wind)) : 0f, su = hit ? Mathf.Clamp01(blow / 0.28f) : 0f, hu = hurt > 0f ? Sin(Mathf.Clamp01(hurt / 0.32f) * Mathf.PI) : 0f, br = Sin(t * (kind == "brute" ? 1.6f : 2.4f)); dying = dead ? Mathf.Min(1f, dying + dt * 3.2f) : 0f;
        float la = 0f; if (watch != null && !dead) { Vector3 to = transform.InverseTransformPoint(watch.position); la = -Mathf.Atan2(to.x, to.z); } look += (Mathf.Clamp(la, -0.7f, 0.7f) - look) * Mathf.Min(1f, dt * 5f); bool calm = !tell && !hit && !dead && !reel;
        if (kind == "pounce") Hound(s1, c1, run, wk, wu, su, br, moving, tell, hit, calm); else if (kind == "claw") Raker(s1, c1, run, wk, wu, su, br, tell, hit, calm); else if (kind == "brute") Ogre(s1, c1, wk, wu, su, br, tell, hit, calm); else Gorger(dt, run, wu, su, br, hu, moving, tell, hit, calm);
        if (hu > 0f && !dead) { float sd = Mathf.FloorToInt(t * 3f) % 2 == 1 ? 1f : -1f; R(by.ContainsKey("spine") ? "spine" : "body", -0.25f * hu, 0.2f * sd * hu); R("head", -0.3f * hu, 0.3f * sd * hu); R("jaw", 0.4f * hu); }
        if (reel && !dead && lay < 0.2f) { rig.localRotation *= Quaternion.Euler((-0.08f + 0.05f * Sin(t * 5f)) * Mathf.Rad2Deg, 0f, -0.12f * Sin(t * 7f) * Mathf.Rad2Deg); R("head", 0.2f, 0.35f * Sin(t * 11f)); R("jaw", 0.3f); }
        float down = Sm(dying); if (down > 0f) { if (kind == "brute") { rig.localRotation *= Quaternion.Euler(-83f * down, 0f, 0f); rig.localPosition += Vector3.up * 0.08f * down; } else { rig.localRotation *= Quaternion.Euler(0f, 0f, -83f * down); rig.localPosition += Vector3.up * (kind == "claw" ? 0.25f : 0.22f) * down; } R("jaw", 0.35f * down); R("head", 0.3f * down); }
        // struck, it rocks the way the blow sent it; thrown, it's on its back till it finds its feet
        else { float push = Mathf.Max(lay * 1.45f, hurt > 0f ? 0.36f * hurt / 0.32f : 0f); if (push > 0.001f) { Vector3 way = transform.InverseTransformDirection(struck); way.y = 0f; if (way.sqrMagnitude > 0.001f) rig.localRotation = Quaternion.AngleAxis(push * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, way.normalized)) * rig.localRotation; rig.localPosition += Vector3.up * 0.18f * lay; } }
        for (int i = 0; i < wings.Count; i++) wings[i].localRotation = Quaternion.Euler(0f, (i == 0 ? -1f : 1f) * (14f + (moving ? 12f * Sin(t * 9f) : 4f * Sin(t * 2.1f)) - 26f * wu + 24f * (hit ? 1f : 0f)), 0f);
        blink -= dt; if (blink < 0f) { shut = 0.12f; blink = 2.5f + UnityEngine.Random.value * 4f; } shut = Mathf.Max(0f, shut - dt); float ey = dead || hu > 0.5f ? 0.08f : shut > 0f ? 0.1f : 1f; foreach (var e in eyes) e.localScale = new Vector3(1f, ey, 1f);
        for (int i = 0; i < drips.Count; i++) { drips[i].localRotation = Quaternion.Euler((0.1f * Sin(t * 3f + i) + (moving ? -0.3f * Mathf.Clamp01(sp / 2f) : 0f)) * Mathf.Rad2Deg, 0f, -0.15f * Sin(t * 2.3f + i) * Mathf.Rad2Deg); }
        if (shield != null && !dead) { if (shield.gameObject.activeSelf != shielded) shield.gameObject.SetActive(shielded); up += (guard - up) * Mathf.Min(1f, dt * 12f); shield.localPosition = new Vector3(-(0.06f + 0.42f * (1f - up)), 0.74f - 0.12f * (1f - up), 0.50f - 0.32f * (1f - up)); shield.localRotation = Quaternion.Euler(0f, -72f * (1f - up), -hurt * Mathf.Rad2Deg); if (shielded) { R("sh_L", -0.75f * up, 0f, -0.35f * up); R("el_L", -0.7f * up, 0f, -0.5f * up); } }
        float fl = hurt > 0.2f ? 0.7f : mad ? 0.14f : 0f; if (!Mathf.Approximately(fl, flash)) { flash = fl; block.SetColor(Emission, mad && fl < 0.5f ? new Color(fl, 0.01f, 0.01f) : new Color(fl, fl, fl)); skin.SetPropertyBlock(block); }
        if (ring != null) { bool on = mark >= 0f; if (ringR.enabled != on) ringR.enabled = on; if (on) { Color c = k.red ? new Color(1f, 0.19f, 0.13f) : new Color(1f, 0.85f, 0.38f); c.a = 0.25f + 0.7f * Mathf.Clamp01(mark); ringR.color = c; ring.SetPositionAndRotation(transform.parent.position + Vector3.up * 0.07f, Quaternion.Euler(90f, 0f, 0f)); float own = Mathf.Max(0.01f, transform.parent.lossyScale.x); ring.localScale = Vector3.one * ((k.r + 0.25f + (1f - Mathf.Clamp01(mark)) * 1.5f) / own); } }
    }

    // ---------- how each one goes about it ---------- (demons2.js's own numbers)
    static readonly string[] Side = { "_L", "_R" }; static float Sd(int i) => i == 0 ? 1f : -1f;
    void Hound(float s1, float c1, float run, float wk, float wu, float su, float br, bool moving, bool tell, bool hit, bool calm)
    {   // trot to gallop; crouch, spring
        float A = 0.5f * wk * (1f - run) + 0.85f * run;
        if (run > 0.05f) { float g1 = Sin(ph * 1.3f), g2 = Sin(ph * 1.3f + 0.9f); foreach (var s in Side) { R("fu" + s, -A * g1); R("fl" + s, 0.6f * Mathf.Max(0f, g1) * run); R("hu" + s, A * g2); R("hl" + s, -0.5f * Mathf.Max(0f, -g2)); } R("spine", 0.18f * g1 * run); R("chest", -0.12f * g1 * run); P("hips", 0.03f * Mathf.Abs(g1) * run); }
        else { for (int i = 0; i < 2; i++) { string s = Side[i]; float q = Sd(i) * s1; R("fu" + s, -A * q); R("fl" + s, 0.5f * Mathf.Max(0f, q) * wk); R("hu" + s, A * q); R("hl" + s, -0.4f * Mathf.Max(0f, -q) * wk); } P("hips", 0.015f * Mathf.Abs(c1) * wk); }
        float tw = t * (moving ? 6f : 2.5f); R("tail1", 0.15f + 0.1f * Sin(t * 2f), Sin(tw) * 0.35f); R("tail2", 0f, Sin(tw - 0.8f) * 0.4f); R("tail3", 0f, Sin(tw - 1.6f) * 0.45f);
        if (calm) { R("neck", 0.05f * s1 * wk, look * 0.4f); R("head", 0.04f * Sin(t * 1.7f), look * 0.6f); R("jaw", 0.12f + 0.08f * Sin(t * 9f)); S("chest", 1f + 0.025f * br); }
        if (tell) { P("hips", -0.09f * wu); P("chest", -0.06f * wu); foreach (var s in Side) { R("fu" + s, -0.35f * wu); R("fl" + s, 0.75f * wu); R("hu" + s, 0.55f * wu); R("hl" + s, -0.9f * wu); } R("head", 0.25f * wu, look * 0.5f); R("neck", 0.15f * wu); R("jaw", 0.35f * wu); R("tail1", 0.4f * wu); }
        if (hit) { float e = 1f - Mathf.Abs(su * 2f - 1f) * 0.4f; foreach (var s in Side) { R("fu" + s, -1.1f * e); R("fl" + s, -0.2f * e); R("hu" + s, 0.95f * e); R("hl" + s, 0.4f * e); } R("spine", -0.15f * e); R("head", -0.25f * e); R("jaw", 0.7f * e); P("hips", 0.06f * e); }
        if (open) { R("jaw", 0.25f + 0.15f * Sin(t * 14f)); R("head", 0.15f); }
    }
    void Raker(float s1, float c1, float run, float wk, float wu, float su, float br, bool tell, bool hit, bool calm)
    {   // a stooped lope, arms swinging; rear up, rake
        float A = (0.45f + 0.25f * run) * wk; for (int i = 0; i < 2; i++) { string s = Side[i]; float sd = Sd(i), q = sd * s1; R("th" + s, -A * q); R("kn" + s, 0.7f * Mathf.Max(0f, -q) * wk + 0.1f); R("an" + s, -0.2f * Mathf.Max(0f, q) * wk); R("sh" + s, A * 0.8f * q, 0f, sd * 0.06f); R("el" + s, -0.25f - 0.2f * Mathf.Max(0f, q) * wk); R("wr" + s, 0.1f * Sin(t * 3f + sd)); }
        P("hips", 0.02f * Mathf.Abs(c1) * wk); R("hips", 0f, 0.08f * s1 * wk, 0.06f * s1 * wk); R("spine", 0.12f + 0.06f * run); R("chest", 0.04f * br, -0.06f * s1 * wk); R("tail1", 0f, 0.2f * Sin(t * 2f)); R("tail2", 0f, 0.25f * Sin(t * 2f - 0.7f));
        if (calm) { R("neck", 0f, look * 0.35f, 0.06f * Sin(t * 1.3f)); R("head", 0.05f * Sin(t * 0.9f), look * 0.55f, 0.12f * Sin(t * 1.3f)); R("jaw", 0.08f + 0.05f * Sin(t * 2f)); }
        if (tell) { R("spine", -0.35f * wu); R("chest", -0.25f * wu); for (int i = 0; i < 2; i++) { string s = Side[i]; R("sh" + s, -2.3f * wu, 0f, Sd(i) * 0.35f * wu); R("el" + s, -0.7f * wu); R("wr" + s, -0.4f * wu); } R("head", -0.25f * wu, look * 0.4f); R("jaw", 0.5f * wu); P("hips", 0.04f * wu); }
        if (hit) { float a = Sm(Mathf.Clamp01(su * 1.6f)), b = Sm(Mathf.Clamp01(su * 1.6f - 0.6f)); R("spine", 0.35f * a); R("chest", 0.2f * a, 0.4f * (a - b)); R("sh_L", -2.3f + 2.6f * a, 0f, 0.35f - 0.6f * a); R("sh_R", -2.3f + 2.6f * b, 0f, -0.35f + 0.6f * b); R("el_L", -0.7f + 0.5f * a); R("el_R", -0.7f + 0.5f * b); R("jaw", 0.6f); R("head", 0.2f * a); }
        if (open) { R("spine", 0.3f); foreach (var s in Side) { R("sh" + s, 0.2f); R("el" + s, -0.2f); } R("jaw", 0.3f + 0.1f * Sin(t * 10f)); }
    }
    void Ogre(float s1, float c1, float wk, float wu, float su, float br, bool tell, bool hit, bool calm)
    {   // a heavy lumber, the belly heaving; fists overhead, the slam
        float A = 0.38f * wk; for (int i = 0; i < 2; i++) { string s = Side[i]; float sd = Sd(i), q = sd * s1; R("th" + s, -A * q); R("kn" + s, 0.5f * Mathf.Max(0f, -q) * wk); R("sh" + s, 0.3f * q * wk, 0f, sd * 0.05f); R("el" + s, -0.25f - 0.15f * Mathf.Max(0f, -q) * wk); }
        rig.localRotation = Quaternion.Euler(0f, 0f, -0.07f * s1 * wk * Mathf.Rad2Deg); P("hips", 0.03f * Mathf.Abs(c1) * wk); R("chest", 0f, -0.1f * s1 * wk); S("spine", 1f + 0.035f * br, 1f + 0.02f * br);
        if (calm) { R("head", 0.05f * Sin(t * 0.7f), look * 0.6f + (Sin(t * 0.37f) > 0.93f ? 0.25f * Sin(t * 14f) : 0f)); R("jaw", 0.06f + 0.04f * br); }
        if (tell) { for (int i = 0; i < 2; i++) { string s = Side[i]; R("sh" + s, -2.7f * wu, 0f, Sd(i) * 0.25f * wu); R("el" + s, -0.9f * wu); } R("spine", -0.25f * wu); R("chest", -0.2f * wu); R("head", -0.3f * wu); R("jaw", 0.4f * wu); P("hips", 0.03f * wu); }
        if (hit) { float a = Sm(Mathf.Clamp01(su * 2.2f)); for (int i = 0; i < 2; i++) { string s = Side[i]; R("sh" + s, -2.7f + 2.6f * a, 0f, Sd(i) * 0.25f * (1f - a)); R("el" + s, -0.9f + 0.8f * a); R("th" + s, -0.45f * a); R("kn" + s, 0.8f * a); } R("spine", -0.25f + 0.75f * a); R("chest", -0.2f + 0.35f * a); R("head", -0.3f + 0.6f * a); R("jaw", 0.5f); P("hips", -0.12f * a); }
        if (open) { R("spine", 0.4f); R("chest", 0.15f); foreach (var s in Side) { R("sh" + s, 0.1f); R("th" + s, -0.35f); R("kn" + s, 0.7f); } P("hips", -0.1f); R("head", 0.15f, 0.15f * Sin(t * 3f)); R("jaw", 0.25f + 0.15f * br); }
    }
    void Gorger(float dt, float run, float wu, float su, float br, float hu, bool moving, bool tell, bool hit, bool calm)
    {   // it hops; sucks in, spits
        float air = 0f, hp = ph * 0.55f % 1f; if (moving && calm) { air = hp < 0.62f ? Sin(hp / 0.62f * Mathf.PI) : 0f; hop = 0.2f * air * (0.6f + 0.4f * run); } else hop *= Mathf.Max(0f, 1f - dt * 10f); float land = moving && calm && hp >= 0.62f ? Mathf.Max(0f, 1f - (hp - 0.62f) / 0.12f) : 0f; rig.localPosition = Vector3.up * hop;
        foreach (var s in Side) { R("th" + s, 0.9f * air); R("kn" + s, -0.7f * air); R("an" + s, 0.6f * air); R("ft" + s, 0.5f * air); R("sh" + s, -0.5f * air); R("el" + s, 0.3f * air); }
        R("chest", -0.2f * air); R("tail1", -0.35f * air + 0.1f * Sin(t * 1.5f), 0.15f * Sin(t * 1.2f)); R("tail2", -0.2f * air, 0.2f * Sin(t * 1.2f - 0.6f)); R("tail3", 0f, 0.25f * Sin(t * 1.2f - 1.2f)); S("body", 1f + 0.1f * land - 0.03f * air, 1f - 0.14f * land + 0.06f * air); float sac = 0.5f + 0.5f * Sin(t * 3.2f); S("sac", 1f + 0.22f * sac);
        if (calm) { R("head", 0.05f * Sin(t * 1.1f), look * 0.5f); R("jaw", 0.04f * sac); }
        if (tell) { S("sac", 1f + 0.75f * wu); R("head", -0.3f * wu, look * 0.4f); R("chest", -0.2f * wu); foreach (var s in Side) { R("th" + s, -0.15f * wu); R("kn" + s, 0.2f * wu); } S("body", 1f + 0.06f * wu, 1f + 0.05f * wu); }
        if (hit) { float a = Sm(Mathf.Clamp01(su * 2f)); S("sac", 1.75f - 0.95f * a); R("head", -0.3f + 0.55f * a); R("chest", -0.2f + 0.35f * a); R("jaw", 0.75f * a); P("chest", 0f, 0.06f * a); }
        if (open) { S("sac", 0.85f); R("jaw", 0.3f + 0.1f * Sin(t * 8f)); S("body", 1.04f, 0.94f); } if (hu > 0f) S("body", 1f + 0.12f * hu, 1f - 0.22f * hu);
    }
}
