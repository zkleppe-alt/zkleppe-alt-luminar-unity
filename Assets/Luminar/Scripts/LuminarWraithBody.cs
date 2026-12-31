using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// The Iron Wraith's shape: the browser game's own sculpt (Resources/Demons/wraith.bytes, Tools/art/wraith.js), four parts on their joints, posed from what
// LuminarWraith says it is doing. With it go the ground it means to strike (gold: guard it; red: roll), the chain it throws, the chains that sweep the ring
// and the wave of its roar.
public sealed class LuminarWraithBody : MonoBehaviour
{
    const float Tall = 3.5f, Lean = 0.12f; sealed class Part { public string name; public Vector3 at; public Mesh mesh; } static LuminarPaintedFoe.Solid mine; static List<Part> parts; static float high = 2f; static Mesh chainMesh, bandMesh, ball;
    static readonly int Emission = Shader.PropertyToID("_EmissionColor"); static Material glow; static Material Glow { get { if (glow == null) glow = new Material(Shader.Find("Sprites/Default")) { name = "Wraith glow" }; return glow; } }
    static Mesh Flat(string name, List<Vector3> v, List<int> t) { var c = new Color32[v.Count]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 255, 255, 255); var m = new Mesh { name = name, vertices = v.ToArray(), triangles = t.ToArray(), colors32 = c }; m.RecalculateBounds(); return m; }
    static void Load()
    {
        parts = new List<Part>(); LuminarHuntArt.Settle(); var a = Resources.Load<TextAsset>("Demons/wraith"); if (a == null) { Debug.LogWarning("[Luminar] Resources/Demons/wraith.bytes is missing: the Iron Wraith stays a capsule."); return; }
        using (var r = new BinaryReader(new MemoryStream(a.bytes)))
        {
            r.ReadBytes(4); high = r.ReadSingle(); int many = r.ReadInt32(); for (int q = 0; q < many; q++)
            {
                var p = new Part { name = Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())), at = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) }; int n = r.ReadInt32(), tris = r.ReadInt32(); float s = r.ReadSingle(); var v = new Vector3[n]; var nn = new Vector3[n]; var uv = new Vector2[n]; var t = new int[tris];
                for (int i = 0; i < n; i++) v[i] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / s - p.at; for (int i = 0; i < n; i++) nn[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized; for (int i = 0; i < n; i++) uv[i] = LuminarHuntArt.Uv(new Color(r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f)); for (int i = 0; i < tris; i++) t[i] = r.ReadUInt16();
                p.mesh = new Mesh { name = "Wraith " + p.name, vertices = v, normals = nn, uv = uv, triangles = t }; p.mesh.RecalculateBounds(); parts.Add(p);
            }
        }
        mine = LuminarPaintedFoe.Whole("wraith"); if (mine != null) { high = mine.high; foreach (var p in parts) { var q = mine.parts.Find(b => b.name == p.name); if (q != null) { p.at = q.at; p.mesh = q.mesh; } } }   // (the artist's own Wraith)
        // a chain as long as the ring is wide, along z; and a band a metre high and a metre out, for the wave
        var c = new LuminarHuntArt.Shape(); int links = Mathf.RoundToInt(LuminarWraith.Hall / 0.21f); for (int i = 0; i < links; i++) { float z = (i + 0.5f) * 0.21f; bool up = i % 2 == 0; Vector3 o = up ? Vector3.up : Vector3.right; foreach (float s in new[] { -1f, 1f }) { c.Box(0x8a929c, new Vector3(0, 0, z) + o * (0.07f * s), new Vector3(0.045f, 0.045f, 0.23f)); c.Box(0x767e88, new Vector3(0, 0, z + 0.115f * s), up ? new Vector3(0.045f, 0.17f, 0.045f) : new Vector3(0.17f, 0.045f, 0.045f)); } } chainMesh = c.Mesh("Wraith chain"); ball = new LuminarHuntArt.Shape().Ball(0xffffff, Vector3.zero, Vector3.one, default, 0f, 8, 6).Mesh("Wraith eye");
        var bv = new List<Vector3>(); var bt = new List<int>(); for (int i = 0; i <= 56; i++) { float an = i * Mathf.PI / 28f; bv.Add(new Vector3(Mathf.Sin(an) * 1.03f, 0, Mathf.Cos(an) * 1.03f)); bv.Add(new Vector3(Mathf.Sin(an), 1, Mathf.Cos(an))); if (i < 56) { int b = i * 2; bt.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 }); } } bandMesh = Flat("Wraith wave", bv, bt);
    }

    LuminarWraith W; Transform art, ground; readonly Dictionary<string, Transform> by = new Dictionary<string, Transform>(); readonly List<MeshRenderer> skins = new List<MeshRenderer>(); readonly Renderer[] paint = new Renderer[3]; readonly MeshFilter[] shape = new MeshFilter[3]; readonly Transform[] sweep = new Transform[2]; Transform lash; readonly List<Renderer> bands = new List<Renderer>(); SpriteRenderer mark; Light fire;
    MaterialPropertyBlock block, tint; float scale, size = 1f, after, t, spin, dead = -1f, own; LuminarWraith.Blow drawn; readonly float[] cur = new float[11];   // bx by bz ty hx hy lx lz rx rz spin
    static readonly int Colour = Shader.PropertyToID("_Color");

    public static LuminarWraithBody Make(LuminarWraith w)
    {
        if (parts == null || chainMesh == null) Load(); if (parts.Count == 0) return null; var g = new GameObject("Look"); g.transform.SetParent(w.transform, false); var b = g.AddComponent<LuminarWraithBody>(); b.W = w; b.own = Mathf.Max(0.01f, w.transform.lossyScale.y); b.Build(); return b;
    }
    void Build()
    {
        block = new MaterialPropertyBlock(); tint = new MaterialPropertyBlock(); scale = Tall / high; art = new GameObject("Sculpt").transform; art.SetParent(transform, false); foreach (var p in parts) { var g = new GameObject(p.name).transform; g.SetParent(p.name == "body" ? art : by["body"], false); g.localPosition = p.at; by[p.name] = g; var o = LuminarHuntArt.Put("Hide", g, p.mesh, mine != null ? mine.skin : Skin); skins.Add(o.GetComponent<MeshRenderer>()); }
        var hd = by["hd"]; Vector3 hv = parts.Find(p => p.name == "hd").at; if (mine != null) foreach (var (p, r, c) in mine.eyes) { var e = LuminarHuntArt.Put("Eye", hd, ball, LuminarFx.Glow(new Color(0.55f, 1f, 0.45f))).transform; e.localPosition = p - hv; e.localScale = new Vector3(r, r * 0.5f, r * 0.4f); }
        else foreach (float s in new[] { -1f, 1f }) { var e = LuminarHuntArt.Put("Eye", hd, ball, LuminarFx.Glow(new Color(0.85f, 1f, 0.88f))).transform; e.localPosition = new Vector3(s * 0.06f, 2.07f, 0.226f) - hv; e.localScale = Vector3.one * 0.022f; } if (mine == null) { var core = LuminarHuntArt.Put("Fire", hd, ball, LuminarFx.Glow(new Color(0.48f, 1f, 0.66f))).transform; core.localPosition = new Vector3(0, 2.04f, 0.18f) - hv; core.localScale = Vector3.one * 0.045f; }
        fire = new GameObject("Its fire").AddComponent<Light>(); fire.transform.SetParent(hd, false); fire.transform.localPosition = new Vector3(0, 0.2f, 0.6f); fire.type = LightType.Point; fire.range = 6f; fire.intensity = 1.4f; fire.color = new Color(0.60f, 0.88f, 0.75f);
        ground = new GameObject("Wraith's ground").transform; for (int i = 0; i < 3; i++) { var g = new GameObject("Paint"); g.transform.SetParent(ground, false); g.transform.localPosition = Vector3.up * (0.055f + i * 0.006f); shape[i] = g.AddComponent<MeshFilter>(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Glow; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.sortingOrder = i; paint[i] = r; r.enabled = false; }
        var things = new GameObject("Wraith's things").transform; things.SetParent(ground, false); lash = LuminarHuntArt.Put("Lash", things, chainMesh).transform; for (int i = 0; i < 2; i++) sweep[i] = LuminarHuntArt.Put("Sweeping chain", things, chainMesh).transform;
        var mk = new GameObject("Its mark"); mk.transform.SetParent(ground, false); mark = mk.AddComponent<SpriteRenderer>(); mark.sprite = LuminarDemon.Ring; mark.enabled = false; lash.gameObject.SetActive(false); foreach (var s in sweep) s.gameObject.SetActive(false); art.gameObject.SetActive(false);
    }
    static Material skin; static Material Skin { get { if (skin == null) { skin = new Material(LuminarHuntArt.Painted) { name = "Iron Wraith" }; skin.EnableKeyword("_EMISSION"); if (skin.HasProperty(Emission)) skin.SetColor(Emission, Color.black); } return skin; } }
    void OnDestroy() { if (ground != null) Destroy(ground.gameObject); foreach (var f in shape) if (f != null && f.sharedMesh != null) Destroy(f.sharedMesh); }
    public void Fall() { dead = 0f; transform.SetParent(null, true); }

    // the ground a blow means to take, a metre's worth for every metre: all of it, what's filled so far, and its edge
    void Draw(LuminarWraith.Blow s)
    {
        drawn = s; for (int i = 0; i < 3; i++) { if (shape[i].sharedMesh != null) Destroy(shape[i].sharedMesh); shape[i].sharedMesh = null; } if (s == null) return;
        Mesh Fan(float from, float to, float half, string n) { var v = new List<Vector3>(); var tr = new List<int>(); int N = 40; for (int i = 0; i <= N; i++) { float a = Mathf.Lerp(-half, half, i / (float)N); var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); v.Add(d * from); v.Add(d * to); if (i < N) { int b = i * 2; tr.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 }); } } return Flat(n, v, tr); }
        Mesh Strip(float from, float to) => Flat("Strip", new List<Vector3> { new Vector3(-s.w / 2, 0, from), new Vector3(-s.w / 2, 0, to), new Vector3(s.w / 2, 0, to), new Vector3(s.w / 2, 0, from) }, new List<int> { 0, 1, 2, 0, 2, 3 });
        if (s.sh == LuminarWraith.Shape.Line) { shape[0].sharedMesh = Strip(0, s.far); shape[1].sharedMesh = Strip(0, s.far); shape[2].sharedMesh = Strip(s.far - 0.05f, s.far + 0.05f); } else { float half = s.sh == LuminarWraith.Shape.Arc ? s.arc : Mathf.PI; shape[0].sharedMesh = Fan(0, s.far, half, "Fan"); shape[1].sharedMesh = Fan(0, s.far, half, "Fan"); shape[2].sharedMesh = Fan(s.far * 0.955f, s.far, half, "Edge"); }
    }
    void Tint(Renderer r, Color c) { tint.Clear(); tint.SetColor(Colour, c); r.SetPropertyBlock(tint); }
    // turn a joint in the browser's own sense (radians; its x runs the other way, so y and z turn back)
    static Quaternion Q(float x, float y, float z) => Quaternion.AngleAxis(x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(-z * Mathf.Rad2Deg, Vector3.forward);

    void LateUpdate()
    {
        float dt = Mathf.Min(0.05f, Time.deltaTime); if (dt <= 0f) return; t += dt; var st = W != null ? W.State : LuminarWraith.St.Dead; bool gone = dead >= 0f; if (!gone && st == LuminarWraith.St.Asleep) { if (art.gameObject.activeSelf) { art.gameObject.SetActive(false); Hide(); } return; } if (!art.gameObject.activeSelf) art.gameObject.SetActive(true);
        if (gone) { dead += dt; transform.position += Vector3.down * (0.7f * dt); if (dead > 2.4f) { Destroy(gameObject); return; } }
        float want = gone ? Mathf.Clamp01(1.25f - dead / 1.9f) : st == LuminarWraith.St.Gone ? Mathf.Clamp01(1f - W.T / 0.22f) : 1f; size += (want - size) * Mathf.Min(1f, dt * 14f); bool open = !gone && W.Open; var s = gone ? null : W.Step;
        if (!gone) transform.localPosition = Vector3.up * ((W.Hop - W.Born * 2.3f) / own); art.localScale = Vector3.one * (scale * Mathf.Max(0.001f, size) / own); art.localRotation = gone ? Q(-0.3f * Mathf.Clamp01(dead), 0, 0) : Quaternion.identity;
        Pose(dt, st, s, gone); float fl = !gone && W.Hurt > 0.2f ? open ? 0.5f : 0.2f : 0f, hot = !gone && W.Phase > 1 ? 0.05f + 0.03f * Mathf.Sin(t * 6f) : 0f; block.SetColor(Emission, new Color(fl + hot, fl, fl * (open ? 0.7f : 1.1f))); foreach (var r in skins) r.SetPropertyBlock(block); fire.intensity = 1.4f * size * (open ? 0.4f : 1f);
        if (gone) { Hide(); return; } Vector3 at = W.transform.position; mark.enabled = size > 0.5f && W.Born <= 0f; mark.transform.SetPositionAndRotation(at + Vector3.up * 0.05f, Quaternion.Euler(90f, t * 28f, 0f)); mark.transform.localScale = Vector3.one * 1.3f; mark.color = open ? new Color(1f, 0.85f, 0.38f, 0.75f) : new Color(0.60f, 0.88f, 0.75f, 0.4f);
        // the ground it means to strike
        if (drawn != s) Draw(s); float w = st == LuminarWraith.St.Wind ? W.T / (W.WindFor + 0.12f) : st == LuminarWraith.St.Act && !W.Fallen ? (W.WindFor + W.T) / (W.WindFor + 0.12f) : -1f; after = w >= 0f ? 1f : Mathf.Max(0f, after - dt * 5f); bool show = s != null && after > 0f; Color c = s != null && s.red ? new Color(1f, 0.16f, 0.11f) : new Color(1f, 0.68f, 0.22f); foreach (var r in paint) r.enabled = show;
        if (show && w >= 0f)
        {
            float go = 0f; if (st == LuminarWraith.St.Wind) { go = s.lunge; if (!s.lept && s.sh != LuminarWraith.Shape.Slam && W.GetComponent<LuminarClaw>().player != null) { Vector3 d = W.GetComponent<LuminarClaw>().player.transform.position - at; d.y = 0f; go = Mathf.Min(go, Mathf.Max(0f, d.magnitude - 1.75f)); } ground.SetPositionAndRotation(at + W.transform.forward * (go + s.at), W.transform.rotation); }
            paint[1].transform.localScale = s.sh == LuminarWraith.Shape.Line ? new Vector3(1f, 1f, Mathf.Max(0.02f, w)) : new Vector3(Mathf.Max(0.02f, w), 1f, Mathf.Max(0.02f, w)); c.a = 0.16f + 0.1f * w; Tint(paint[0], c); c.a = 0.2f + 0.3f * w; Tint(paint[1], c); c.a = 0.5f + 0.4f * w; Tint(paint[2], c);
        }
        else if (show) { c.a = 0.5f * after; Tint(paint[0], c); Tint(paint[1], c); c.a = after; Tint(paint[2], c); }
        // its chain, thrown out along a lash
        float u = s != null && s.sh == LuminarWraith.Shape.Line && st == LuminarWraith.St.Act ? Mathf.Sin(Mathf.Clamp01(W.T / 0.36f) * Mathf.PI) : 0f; if (u > 0.05f) { Vector3 h = at + W.transform.rotation * new Vector3(s.side * -0.45f, 1.75f, 0.7f); Chain(lash, h, at + W.transform.forward * (s.far * u) + Vector3.up * 0.9f); } else if (lash.gameObject.activeSelf) lash.gameObject.SetActive(false);
        var k = W.chains; for (int i = 0; i < 2; i++) { if (k == null || k.wait > 0f || i >= k.n || k.up <= 0.01f) { if (sweep[i].gameObject.activeSelf) sweep[i].gameObject.SetActive(false); continue; } Vector3 f = Quaternion.Euler(0f, k.a + i * 180f, 0f) * Vector3.forward, y = W.Home + Vector3.up * (-0.4f + 1.1f * k.up); Chain(sweep[i], y + f * 0.3f, y + f * (LuminarWraith.Hall * k.up)); }
        while (bands.Count < W.waves.Count) { var b = LuminarHuntArt.Put("Wave", ground.GetChild(3), bandMesh, Glow).GetComponent<MeshRenderer>(); b.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; bands.Add(b); }
        for (int i = 0; i < bands.Count; i++) { bool on = i < W.waves.Count; bands[i].enabled = on; if (!on) continue; var q = W.waves[i]; bands[i].transform.SetPositionAndRotation(q.at, Quaternion.identity); bands[i].transform.localScale = new Vector3(q.r, 0.55f, q.r); Tint(bands[i], new Color(0.60f, 0.88f, 0.75f, 0.75f * Mathf.Clamp01((LuminarWraith.Hall * 1.8f - q.r) / 5f))); }
    }
    void Chain(Transform c, Vector3 a, Vector3 b) { Vector3 d = b - a; if (d.sqrMagnitude < 0.01f) return; if (!c.gameObject.activeSelf) c.gameObject.SetActive(true); c.SetPositionAndRotation(a, Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, t * 115f)); c.localScale = new Vector3(1f, 1f, d.magnitude / LuminarWraith.Hall); }
    void Hide() { foreach (var r in paint) if (r != null) r.enabled = false; if (mark != null) mark.enabled = false; if (lash != null) lash.gameObject.SetActive(false); foreach (var c in sweep) if (c != null) c.gameObject.SetActive(false); foreach (var b in bands) if (b != null) b.enabled = false; drawn = null; after = 0f; }

    // bosses3d.js's own poses
    void Pose(float dt, LuminarWraith.St st, LuminarWraith.Blow s, bool gone)
    {
        float k = st == LuminarWraith.St.Wind ? Mathf.Clamp01(W.T / W.WindFor) : 0f, L = Lean, rate = 7f, bx = 0, by9 = Mathf.Sin(t * 1.9f) * 0.012f, bz = 0, ty = 0, hx = Mathf.Sin(t * 0.9f) * 0.05f, hy = Mathf.Sin(t * 0.55f) * 0.18f, lx = Mathf.Sin(t * 1.3f) * 0.08f, lz = 0.12f, rx = -lx, rz = -0.12f; bool turning = false; int sd = s != null ? s.side : 1; var sh = s != null ? s.sh : LuminarWraith.Shape.Arc;
        void Lead(float x, float z) { if (sd > 0) { rx = x; rz = z; } else { lx = x; lz = z; } } void Off(float x) { if (sd > 0) lx = x; else rx = x; } float zs = sd > 0 ? -1f : 1f;
        if (gone || st == LuminarWraith.St.Reel) { rate = 8f; bx = -L * 1.2f + Mathf.Sin(t * 6f) * 0.04f; bz = Mathf.Sin(t * 3.2f) * 0.12f; hx = 0.4f + Mathf.Sin(t * 4f) * 0.1f; lx = 0.3f; rx = 0.2f; lz = 0.35f; rz = -0.35f; by9 -= 0.1f; }
        else if (W.Born > 0f) { rate = 6f; float q = 1f - W.Born / 1.6f; lx = rx = -1.9f * (0.6f + 0.4f * q); lz = -0.4f; rz = 0.4f; hx = -0.3f; bx = -L * 0.5f; }
        else if (st == LuminarWraith.St.Wind)
        {
            rate = 4f + k * 6f; if (sh == LuminarWraith.Shape.Slam) { lx = rx = -2.7f * k; lz = 0.25f; rz = -0.25f; bx = -L * 1.3f * k; hx = -0.3f * k; } else if (sh == LuminarWraith.Shape.Line) { Lead(0.7f * k, zs * 0.2f); ty = sd * 0.55f * k; bx = -L * 0.4f * k; Off(-0.6f * k); }
            else if (sh == LuminarWraith.Shape.Spin) { lz = -0.8f * k; rz = 0.8f * k; lx = rx = -0.4f; ty = -1f * k; bx = L * 0.3f; } else { Lead(-2.4f * k, zs * -0.7f * k); ty = sd * 0.6f * k; bx = -L * 0.6f * k; Off(0.3f * k); } bz = Mathf.Sin(t * 28f) * 0.012f * k;
        }
        else if (st == LuminarWraith.St.Act) { rate = 22f; if (sh == LuminarWraith.Shape.Slam) { lx = rx = -0.7f; bx = L * 2.2f; by9 -= 0.08f; hx = 0.25f; } else if (sh == LuminarWraith.Shape.Line) { Lead(-1.65f, 0f); ty = -sd * 0.35f; bx = L * 1.6f; } else if (sh == LuminarWraith.Shape.Spin) { lz = -0.95f; rz = 0.95f; lx = rx = -0.3f; turning = true; } else { Lead(-1f, zs * -0.4f); ty = -sd * 0.8f; bx = L * 1.5f; } }
        else if (st == LuminarWraith.St.Rest) { rate = 6f; bx = L * 1.7f; hx = 0.35f; lx = rx = 0.25f; lz = 0.05f; rz = -0.05f; by9 += Mathf.Sin(t * 5f) * 0.02f - 0.04f; }
        else if (st == LuminarWraith.St.Roar) { rate = 9f; bx = -L * 1.6f; hx = -0.55f; lx = rx = -0.9f; lz = -0.7f; rz = 0.7f; bz = Mathf.Sin(t * 40f) * 0.02f; }
        else if (W.Speed > 0.3f) { float w = Mathf.Sin(t * 6.5f); lx = w * 0.55f; rx = -w * 0.55f; by9 += Mathf.Abs(w) * 0.05f; bx = L * 0.5f; }
        float e = Mathf.Min(1f, dt * rate); var T = new[] { bx, by9, bz, ty, hx, hy, lx, lz, rx, rz }; for (int i = 0; i < T.Length; i++) cur[i] += (T[i] - cur[i]) * e; if (turning) spin += dt * 16f; else spin *= Mathf.Max(0f, 1f - dt * 10f);
        by["body"].localRotation = Q(cur[0], cur[3] + spin, cur[2]); by["body"].localPosition = Vector3.up * cur[1]; by["hd"].localRotation = Q(cur[4], cur[5], 0f); by["aL"].localRotation = Q(cur[6], 0f, cur[7]); by["aR"].localRotation = Q(cur[8], 0f, cur[9]);
    }
}
