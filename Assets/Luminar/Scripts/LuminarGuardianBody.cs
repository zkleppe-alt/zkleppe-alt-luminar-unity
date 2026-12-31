using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// A sanctum's guardian in the browser game's own shape (Resources/Demons/guard<N>.bytes, Tools/art/guard.js): trunk, head and two arms on their joints, and for the
// Shadow Imp its ragged wings and its crown of violet fire. Every frame it takes the pose of what LuminarChapelEncounter says it's doing (bosses3d.js's own poses), and
// the ground its blow will take is painted before it falls: gold can be guarded, red can't.
public sealed class LuminarGuardianBody : MonoBehaviour
{
    sealed class Part { public string name; public Vector3 at; public Mesh mesh; } sealed class Shape { public LuminarPaintedFoe.Solid art; public float low, high; public List<Part> parts = new List<Part>(); public List<(Vector3 p, float r, int c)> eyes = new List<(Vector3, float, int)>(); }
    static readonly Dictionary<string, Shape> shapes = new Dictionary<string, Shape>(); static Material glow, skin; static Mesh ball; static readonly int Colour = Shader.PropertyToID("_Color"), Emission = Shader.PropertyToID("_EmissionColor");
    static Material Glow { get { if (glow == null) glow = new Material(Shader.Find("Sprites/Default")) { name = "Guardian glow" }; return glow; } }
    static Material Skin { get { if (skin == null) { skin = new Material(LuminarHuntArt.Painted) { name = "Guardian" }; skin.EnableKeyword("_EMISSION"); if (skin.HasProperty(Emission)) skin.SetColor(Emission, Color.black); } return skin; } }

    static Shape Load(string id)
    {
        if (shapes.TryGetValue(id, out var had)) return had; var a = Resources.Load<TextAsset>("Demons/" + id); if (a == null) { Debug.LogWarning($"[Luminar] Resources/Demons/{id}.bytes is missing: this guardian stays as the scene was built."); return shapes[id] = null; }
        LuminarHuntArt.Settle(); var o = new Shape();
        using (var r = new BinaryReader(new MemoryStream(a.bytes)))
        {
            r.ReadBytes(4); o.low = r.ReadSingle(); o.high = r.ReadSingle(); int many = r.ReadInt32();
            for (int q = 0; q < many; q++)
            {
                var p = new Part { name = Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())), at = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) }; int n = r.ReadInt32(), tris = r.ReadInt32(); float s = r.ReadSingle(); var v = new Vector3[n]; var nn = new Vector3[n]; var uv = new Vector2[n]; var t = new int[tris];
                for (int i = 0; i < n; i++) v[i] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / s - p.at; for (int i = 0; i < n; i++) nn[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized; for (int i = 0; i < n; i++) uv[i] = LuminarHuntArt.Uv(new Color(r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f)); for (int i = 0; i < tris; i++) t[i] = r.ReadUInt16();
                p.mesh = new Mesh { name = id + " " + p.name, vertices = v, normals = nn, uv = uv, triangles = t }; p.mesh.RecalculateBounds(); o.parts.Add(p);
            }
            int e = r.ReadByte(); for (int i = 0; i < e; i++) o.eyes.Add((new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), r.ReadSingle(), r.ReadInt32()));
        }
        LuminarHuntArt.Settle(); o.art = LuminarPaintedFoe.Whole(id); if (o.art != null) { o.low = o.art.low; o.high = o.art.high; o.eyes = o.art.eyes; foreach (var p in o.parts) { var q = o.art.parts.Find(b => b.name == p.name); if (q != null) { p.at = q.at; p.mesh = q.mesh; } } } return shapes[id] = o;   // (the artist's own Shadow Imp)
    }

    // a wing, out to +x, a metre long: its skin between four fingers, seen from both sides
    static Mesh wing; static Mesh Wing
    {
        get
        {
            if (wing != null) return wing; Vector2[] tips = { new Vector2(0.95f, 0.55f), new Vector2(1.0f, 0.05f), new Vector2(0.84f, -0.10f), new Vector2(0.78f, -0.36f), new Vector2(0.62f, -0.31f), new Vector2(0.52f, -0.58f), new Vector2(0.36f, -0.42f), new Vector2(0.22f, -0.64f), new Vector2(0.12f, -0.38f), new Vector2(0f, -0.3f) };
            var s = new LuminarHuntArt.Shape(); var mv = new List<Vector3>(); var mt = new List<int>(); var mn = new List<Vector3>(); var mu = new List<Vector2>(); Vector2 hide = LuminarHuntArt.Uv(new Color(0.24f, 0.13f, 0.34f)), edge = LuminarHuntArt.Uv(new Color(0.13f, 0.07f, 0.19f));
            foreach (float side in new[] { 1f, -1f }) { int b = mv.Count; mv.Add(Vector3.zero); mn.Add(Vector3.forward * side); mu.Add(edge); foreach (var p in tips) { mv.Add(new Vector3(p.x, p.y, 0.05f * Mathf.Sin(p.x * 3f))); mn.Add(new Vector3(0, 0, side)); mu.Add(p.y > -0.05f ? edge : hide); } for (int i = 1; i < tips.Length; i++) { mt.Add(b); mt.Add(b + (side > 0 ? i + 1 : i)); mt.Add(b + (side > 0 ? i : i + 1)); } }
            foreach (int k in new[] { 0, 3, 5, 7 })   // its fingers: thin bones, square in section
            {
                Vector3 a = Vector3.zero, e = new Vector3(tips[k].x, tips[k].y, 0.05f * Mathf.Sin(tips[k].x * 3f)), d = (e - a).normalized, x = Vector3.Cross(d, Vector3.forward).normalized, bone = Vector3.zero; for (int f = 0; f < 4; f++) { Vector3 n = Quaternion.AngleAxis(f * 90f, d) * x, m = Vector3.Cross(d, n); int b = mv.Count; foreach (var (end, w) in new[] { (a, 0.026f), (e, 0.008f) }) { mv.Add(end + (n + m) * w + bone); mv.Add(end + (n - m) * w + bone); mn.Add(n); mn.Add(n); mu.Add(edge); mu.Add(edge); } mt.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 }); mt.AddRange(new[] { b, b + 3, b + 1, b, b + 2, b + 3 }); }
            }
            wing = new Mesh { name = "Guardian wing", vertices = mv.ToArray(), normals = mn.ToArray(), uv = mu.ToArray(), triangles = mt.ToArray() }; wing.RecalculateBounds(); LuminarHuntArt.Settle(); return wing;
        }
    }

    LuminarChapelEncounter W; Transform guard, art, ground; Shape form; readonly Dictionary<string, Transform> by = new Dictionary<string, Transform>(); readonly List<MeshRenderer> skins = new List<MeshRenderer>(); readonly Transform[] wings = new Transform[2]; readonly List<Transform> fires = new List<Transform>(); readonly SpriteRenderer[] crown = new SpriteRenderer[2]; readonly Renderer[] paint = new Renderer[3]; readonly MeshFilter[] marks = new MeshFilter[3]; SpriteRenderer ring; Light fire;
    MaterialPropertyBlock block, tint; float size, own, t, spin, wake, dead = -1f, after, hurt, hp = -1f, walked, side = 1f; int drawn = -1; Vector3 was; LuminarChapelEncounter.Doing last; readonly float[] cur = new float[11];

    public static LuminarGuardianBody Make(LuminarChapelEncounter w, string id, float tall)
    {
        var f = Load(id); if (f == null || f.parts.Count == 0) return null; var g = w.Guardian; foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.enabled = false;   // the capsule, its nose
        var o = new GameObject("Look"); o.transform.SetParent(g, false); var b = o.AddComponent<LuminarGuardianBody>(); b.W = w; b.guard = g; b.form = f; b.own = Mathf.Max(0.01f, g.lossyScale.y); b.size = tall / f.high / b.own; b.Build(); return b;
    }
    static GameObject Soft(string n, Transform on, Vector3 at, float s, Color c) { var g = new GameObject(n); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localScale = Vector3.one * s; var r = g.AddComponent<SpriteRenderer>(); r.sprite = LuminarHuntArt.Puff; r.color = c; return g; }
    void Build()
    {
        if (ball == null) ball = new LuminarHuntArt.Shape().Ball(0xffffff, Vector3.zero, Vector3.one, default, 0f, 10, 7).Mesh("Guardian ball");
        block = new MaterialPropertyBlock(); tint = new MaterialPropertyBlock(); art = new GameObject("Sculpt").transform; art.SetParent(transform, false); art.localScale = Vector3.one * size; Vector3 Of(string n) => form.parts.Find(p => p.name == n).at;
        foreach (var p in form.parts) { var g = new GameObject(p.name).transform; g.SetParent(p.name == "body" ? art : by["body"], false); g.localPosition = p.at; by[p.name] = g; skins.Add(LuminarHuntArt.Put("Hide", g, p.mesh, form.art != null ? form.art.skin : Skin).GetComponent<MeshRenderer>()); }
        foreach (var (p, r, c) in form.eyes) { var col = new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f); var e = LuminarHuntArt.Put("Eye", by["hd"], ball, LuminarFx.Glow(col)).transform; e.localPosition = p - Of("hd") + Vector3.forward * (r * 0.3f); e.localScale = new Vector3(r * 0.8f, r * 0.62f, r * 0.6f); Soft("Eye glow", by["hd"], p - Of("hd") + Vector3.forward * (r * 1.2f), r * 7f, new Color(col.r, col.g, col.b, 0.35f)); }
        if (form.art != null && form.art.wing != null) { var a = form.art.wing; for (int i = 0; i < 2; i++) { float s = i == 0 ? 1f : -1f; var g = new GameObject("Wing").transform; g.SetParent(by["body"], false); g.localPosition = new Vector3(-s * a.at.x, a.at.y, a.at.z); g.localScale = new Vector3(-s, 1f, 1f); skins.Add(LuminarHuntArt.Put("Hide", g, a.mesh, form.art.wingSkin).GetComponent<MeshRenderer>()); wings[i] = g; } }   // (drawn as his left)
        else foreach (int i in new[] { 0, 1 }) { float s = i == 0 ? 1f : -1f; var g = new GameObject("Wing").transform; g.SetParent(by["body"], false); g.localPosition = new Vector3(s * 0.16f, 1.3f, -0.1f); skins.Add(LuminarHuntArt.Put("Hide", g, Wing, Skin).GetComponent<MeshRenderer>()); g.localScale = new Vector3(s * 1.1f, 1.1f, 1.1f); wings[i] = g; }
        for (int i = 0; i < 9; i++) fires.Add(Soft("Violet fire", by["hd"], new Vector3(0, 1.72f, 0.02f) - Of("hd"), 0.2f, new Color(0.42f, 0.17f, 1f, 0.7f)).transform);   // its crown
        if (form.art != null) for (int i = 0; i < 2; i++) { var tx = Resources.Load<Texture2D>(i == 0 ? "Demons/crown_back" : "Demons/crown_front"); if (tx == null) continue; var g = new GameObject("Crown of fire"); g.transform.SetParent(by["hd"], false); var r = g.AddComponent<SpriteRenderer>(); r.sprite = Sprite.Create(tx, new Rect(0, 0, tx.width, tx.height), new Vector2(0.5f, 0.32f), tx.width); crown[i] = r; }   // (the artist's: its far side behind the horns, its near side before them)
        fire = new GameObject("Its fire").AddComponent<Light>(); fire.transform.SetParent(by["hd"], false); fire.transform.localPosition = new Vector3(0, 0.5f, 0.4f); fire.type = LightType.Point; fire.range = 7f; fire.intensity = 2f; fire.color = new Color(0.62f, 0.42f, 1f); fire.shadows = LightShadows.None;
        ground = new GameObject("Guardian's ground").transform; for (int i = 0; i < 3; i++) { var g = new GameObject("Paint"); g.transform.SetParent(ground, false); g.transform.localPosition = Vector3.up * (0.05f + i * 0.006f); marks[i] = g.AddComponent<MeshFilter>(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Glow; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.sortingOrder = i; r.enabled = false; paint[i] = r; }
        var k = new GameObject("Its mark"); k.transform.SetParent(ground, false); ring = k.AddComponent<SpriteRenderer>(); ring.sprite = LuminarDemon.Ring; ring.enabled = false; was = guard.position;
    }
    static readonly Vector3 CrownAt = new Vector3(0f, 0.45f, -0.02f);   // from the joint of its head: round the horns
    void OnEnable() { wake = 0f; }
    void OnDisable() { if (ground != null) ground.gameObject.SetActive(false); }
    void OnDestroy() { foreach (var g in rags) if (g.t != null) Destroy(g.t.gameObject); if (ground != null) Destroy(ground.gameObject); foreach (var f in marks) if (f != null && f.sharedMesh != null) Destroy(f.sharedMesh); }
    // beaten: it comes away from what it was, staggers, and goes to nothing
    public void Fall() { if (!gameObject.activeInHierarchy) return; dead = 0f; transform.SetParent(null, true); own = 1f; if (ground != null) ground.gameObject.SetActive(false); LuminarHuntSound.Play("die", 0.7f); }

    // the Shadow Imp's end: it reels back, clawing at itself as light breaks out through its hide; is lifted, arched, its wings beating wildly; and comes apart in a burst, its shadow blown to rags that rise and thin away
    float dieY = float.NaN; sealed class Rag { public Transform t; public SpriteRenderer r; public Vector3 v; public float age, life, size; public Color c; } readonly List<Rag> rags = new List<Rag>(); float ragAt; bool burst;
    void Perish(float dt)
    {
        if (float.IsNaN(dieY)) { dieY = transform.position.y; foreach (var h in Physics.RaycastAll(transform.position + Vector3.up, Vector3.down, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) dieY = Mathf.Min(dieY, h.point.y + 0.02f); }
        Vector3 p = transform.position; float lift = Mathf.SmoothStep(0f, 1f, (dead - 0.9f) / 1.2f) * 0.75f; p.y = Mathf.MoveTowards(p.y, dieY + lift, dt * (p.y > dieY + 1f ? 9f : 1.6f)); if (dead < 0.6f) p -= transform.forward * (dt * 0.9f * (1f - dead / 0.6f)); transform.position = p;
        ragAt -= dt; if (dead < 2.3f && ragAt <= 0f) { ragAt = 0.05f; Tear(0.5f + dead * 0.5f, false); } if (!burst && dead >= 2.3f) { burst = true; for (int i = 0; i < 46; i++) Tear(3.2f, i % 3 == 0); LuminarHuntSound.Play("boom", 0.8f); LuminarSounds.Play("bossStrike"); var cam = Camera.main != null ? Camera.main.GetComponent<LuminarOrbit>() : null; if (cam != null) cam.Jolt(0.8f); }
        for (int i = rags.Count - 1; i >= 0; i--) { var g = rags[i]; g.age += dt; float k = g.age / g.life; if (k >= 1f) { Destroy(g.t.gameObject); rags.RemoveAt(i); continue; } g.v = Vector3.Lerp(g.v, Vector3.up * 0.9f, 1f - Mathf.Exp(-2.4f * dt)); g.t.position += g.v * dt; g.t.localScale = Vector3.one * (g.size * (0.5f + 1.3f * k)); var c = g.c; c.a *= 1f - k; g.r.color = c; if (Camera.main != null) g.t.rotation = Camera.main.transform.rotation; }
        foreach (var f in fires) f.gameObject.SetActive(dead < 2.2f); foreach (var c in crown) if (c != null) c.gameObject.SetActive(dead < 2.2f); fire.intensity = dead < 2.3f ? 2f + dead * 5f : 14f * Mathf.Exp(-(dead - 2.3f) * 4f); fire.range = 7f + dead * 2f; fire.color = Color.Lerp(new Color(0.62f, 0.42f, 1f), new Color(1f, 0.93f, 0.8f), dead / 2f);
    }
    void Tear(float force, bool bright)
    {
        Vector3 d = Random.insideUnitSphere.normalized; d.y = d.y * 0.7f + 0.25f; var g = new GameObject("Rag of shadow"); g.transform.position = transform.position + Vector3.up * (0.8f + Random.value * 1.3f) + d * 0.35f; var r = g.AddComponent<SpriteRenderer>(); r.sprite = LuminarHuntArt.Puff; rags.Add(new Rag { t = g.transform, r = r, v = d * force * (0.5f + Random.value), life = 0.7f + Random.value * 0.9f, size = bright ? 0.5f : 0.7f + Random.value * 0.6f, c = bright ? new Color(1f, 0.9f, 0.72f, 0.9f) : Random.value < 0.5f ? new Color(0.13f, 0.06f, 0.2f, 0.85f) : new Color(0.45f, 0.2f, 0.8f, 0.6f) });
    }

    void Mark(int blow)
    {
        drawn = blow; for (int i = 0; i < 3; i++) if (marks[i].sharedMesh != null) { Destroy(marks[i].sharedMesh); marks[i].sharedMesh = null; } float far = W.BlowReach, half = W.BlowRound ? Mathf.PI : 0.95f;
        Mesh Fan(float a, float b) { var v = new List<Vector3>(); var tr = new List<int>(); var c = new List<Color32>(); const int N = 40; for (int i = 0; i <= N; i++) { float w = Mathf.Lerp(-half, half, i / (float)N); var d = new Vector3(Mathf.Sin(w), 0, Mathf.Cos(w)); v.Add(d * a); v.Add(d * b); c.Add(new Color32(255, 255, 255, 255)); c.Add(new Color32(255, 255, 255, 255)); if (i < N) { int q = i * 2; tr.AddRange(new[] { q, q + 1, q + 3, q, q + 3, q + 2 }); } } return new Mesh { name = "Guardian's blow", vertices = v.ToArray(), triangles = tr.ToArray(), colors32 = c.ToArray() }; }
        marks[0].sharedMesh = Fan(0f, far); marks[1].sharedMesh = Fan(0f, far); marks[2].sharedMesh = Fan(far * 0.955f, far);
    }
    void Tint(Renderer r, Color c) { tint.Clear(); tint.SetColor(Colour, c); r.SetPropertyBlock(tint); }
    // turn a joint in the browser's own sense (radians; its x runs the other way, so y and z turn back)
    static Quaternion Q(float x, float y, float z) => Quaternion.AngleAxis(x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(-z * Mathf.Rad2Deg, Vector3.forward);

    void LateUpdate()
    {
        float dt = Mathf.Min(0.05f, Time.deltaTime); if (dt <= 0f) return; t += dt; wake += dt; bool gone = dead >= 0f; var now = gone ? LuminarChapelEncounter.Doing.Reels : W.Now;
        if (gone) { dead += dt; if (form.art != null) Perish(dt); else transform.position += Vector3.down * (0.5f * dt); if (dead > (form.art != null ? 3.4f : 2.4f)) { Destroy(gameObject); return; } } else { float left = W.guardianHealth.HP; if (hp >= 0f && left < hp) hurt = 0.3f; hp = left; Vector3 d = guard.position - was; d.y = 0f; walked += (d.magnitude / dt - walked) * Mathf.Min(1f, dt * 8f); was = guard.position; }
        hurt = Mathf.Max(0f, hurt - dt); if (now != last) { if (now == LuminarChapelEncounter.Doing.Winds) { side = -side; LuminarHuntSound.Play(W.BlowRed ? "roar" : "growl", 0.45f); } if (now == LuminarChapelEncounter.Doing.Strikes) LuminarHuntSound.Play(W.Blow == 2 ? "boom" : "swish", 0.5f); if (now == LuminarChapelEncounter.Doing.Roars || now == LuminarChapelEncounter.Doing.Rises) LuminarHuntSound.Play("roar", 0.8f); last = now; }
        float up = gone ? form.art != null ? 1f + 0.10f * Mathf.SmoothStep(0f, 1f, dead / 2.2f) - 1.1f * Mathf.SmoothStep(0f, 1f, (dead - 2.25f) / 0.35f) : Mathf.Clamp01(1.25f - dead / 1.9f) : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(wake / 0.9f)); art.localScale = Vector3.one * (size * Mathf.Max(0.001f, up)); Pose(dt, now, gone);
        float fl = hurt > 0.18f ? now == LuminarChapelEncounter.Doing.Reels ? 0.5f : 0.28f : 0f, hot = !gone && W.Phase > 2 ? 0.06f + 0.04f * Mathf.Sin(t * 7f) : 0f, red = now == LuminarChapelEncounter.Doing.Winds && W.BlowRed ? 0.14f * W.Through : 0f; if (gone && form.art != null) { float q = Mathf.Clamp01(dead / 2.3f); q = q * q * (0.75f + 0.25f * Mathf.Sin(t * 31f)); block.SetColor(Emission, new Color(q * 1.1f, q * 0.95f, q * 1.1f)); } else block.SetColor(Emission, new Color(fl + hot + red, fl, fl + hot * 1.4f)); foreach (var r in skins) r.SetPropertyBlock(block);
        for (int i = 0; i < fires.Count; i++) { float u = (t * 1.6f + i * 0.37f) % 1f, a = i / (float)fires.Count * Mathf.PI * 2f, s = 0.2f * (1.4f - u) * 1.15f; fires[i].localPosition = new Vector3(Mathf.Cos(a) * 0.2f * (1f - u * 0.6f), 0.32f + u * 0.40f, 0.04f + Mathf.Sin(a) * 0.12f * (1f - u * 0.6f)); fires[i].localScale = new Vector3(s, s * 1.5f, 1f); var r = fires[i].GetComponent<SpriteRenderer>(); var c = i % 3 == 0 ? new Color(1f, 0.85f, 0.66f) : new Color(0.45f, 0.2f, 1f); c.a = 0.75f * (1f - u) * up; r.color = c; }
        var cam = Camera.main; if (cam != null) foreach (var s in art.GetComponentsInChildren<SpriteRenderer>()) s.transform.rotation = cam.transform.rotation; if (cam != null) for (int i = 0; i < 2; i++) if (crown[i] != null) { var c = crown[i].transform; float big = 0.52f, lick = 1f + 0.07f * Mathf.Sin(t * 9f + i * 1.7f) + 0.05f * Mathf.Sin(t * 14.3f); Vector3 near = cam.transform.forward; near.y = 0f; near.Normalize(); c.position = by["hd"].TransformPoint(CrownAt) + near * ((i == 0 ? 0.15f : -0.15f) * art.lossyScale.x); c.localScale = new Vector3((Mathf.FloorToInt(t * 6f) % 2 == 1 ? -big : big) * (1f + 0.02f * Mathf.Sin(t * 11f)), big * lick, 1f); crown[i].color = new Color(1f, 1f, 1f, up * (0.88f + 0.12f * Mathf.Sin(t * 17f + i))); }
        if (!gone) fire.intensity = 2f * up * (now == LuminarChapelEncounter.Doing.Reels ? 0.4f : 1f);
        if (gone) return; if (!ground.gameObject.activeSelf) ground.gameObject.SetActive(true); Vector3 at = guard.position - Vector3.up * W.Height;
        ring.enabled = true; ring.transform.SetPositionAndRotation(at + Vector3.up * 0.04f, Quaternion.Euler(90f, t * 28f, 0f)); ring.transform.localScale = Vector3.one * 1.3f; ring.color = now == LuminarChapelEncounter.Doing.Reels || now == LuminarChapelEncounter.Doing.Rests ? new Color(1f, 0.85f, 0.38f, 0.75f) : new Color(0.54f, 0.29f, 0.85f, 0.5f);
        // the ground its blow will take
        bool wind = now == LuminarChapelEncounter.Doing.Winds; if (wind) { if (drawn != W.Blow) Mark(W.Blow); after = 1f; } else after = Mathf.Max(0f, after - dt * 5f); foreach (var r in paint) r.enabled = after > 0f; if (after <= 0f) return; Color k = W.BlowRed && wind || drawn > 0 ? new Color(1f, 0.16f, 0.11f) : new Color(1f, 0.68f, 0.22f);
        if (wind) { float w = W.Through; ground.SetPositionAndRotation(at, guard.rotation); paint[1].transform.localScale = new Vector3(Mathf.Max(0.02f, w), 1f, Mathf.Max(0.02f, w)); k.a = 0.16f + 0.1f * w; Tint(paint[0], k); k.a = 0.2f + 0.3f * w; Tint(paint[1], k); k.a = 0.5f + 0.4f * w; Tint(paint[2], k); }
        else { k.a = 0.5f * after; Tint(paint[0], k); Tint(paint[1], k); k.a = after; Tint(paint[2], k); }
    }

    void Pose(float dt, LuminarChapelEncounter.Doing now, bool gone)
    {
        const float L = 0.18f; float k = gone ? 0f : W.Through, rate = 7f, bx = 0, y9 = 0.16f + Mathf.Sin(t * 1.7f) * 0.07f, bz = 0, ty = 0, hx = Mathf.Sin(t * 0.9f) * 0.05f, hy = Mathf.Sin(t * 0.55f) * 0.18f, lx = Mathf.Sin(t * 1.3f) * 0.08f, lz = 0.12f, rx = -lx, rz = -0.12f, flap = 0.18f + Mathf.Sin(t * 5f) * 0.22f; int blow = gone ? 0 : W.Blow; bool turning = false; float zs = side > 0 ? -1f : 1f;
        void Lead(float x, float z) { if (side > 0) { rx = x; rz = z; } else { lx = x; lz = z; } } void Off(float x) { if (side > 0) lx = x; else rx = x; }
        if (gone && form.art != null) { float u = Mathf.Clamp01(dead / 0.7f), w = Mathf.SmoothStep(0f, 1f, (dead - 0.9f) / 0.8f), j = Mathf.Sin(t * 37f) * 0.05f * (0.4f + w); rate = 14f; bx = Mathf.Lerp(L * 2.4f, -L * 3.2f, w) * u + j; bz = Mathf.Sin(t * 23f) * 0.07f; hx = Mathf.Lerp(0.5f, -0.95f, w) * u; hy = Mathf.Sin(t * 17f) * 0.25f * (1f - w); lx = Mathf.Lerp(-1.9f, -0.5f, w) + Mathf.Sin(t * 19f) * 0.2f; rx = Mathf.Lerp(-1.7f, -0.5f, w) - Mathf.Sin(t * 21f) * 0.2f; lz = Mathf.Lerp(0.5f, -1.5f, w); rz = -lz; flap = 0.6f + Mathf.Sin(t * 26f) * 0.75f; now = (LuminarChapelEncounter.Doing)99; }
        switch (now)
        {
            case LuminarChapelEncounter.Doing.Reels: rate = 8f; bx = -L * 1.2f + Mathf.Sin(t * 6f) * 0.04f; bz = Mathf.Sin(t * 3.2f) * 0.12f; hx = 0.4f + Mathf.Sin(t * 4f) * 0.1f; lx = 0.3f; rx = 0.2f; lz = -0.35f; rz = 0.35f; y9 -= 0.12f; flap = -0.3f + Mathf.Sin(t * 19f) * 0.12f; break;
            case LuminarChapelEncounter.Doing.Roars: case LuminarChapelEncounter.Doing.Rises: rate = 9f; bx = -L * 1.6f; hx = -0.55f; lx = rx = -0.7f; lz = -1.15f; rz = 1.15f; bz = Mathf.Sin(t * 40f) * 0.02f; y9 += 0.15f; flap = 0.7f + Mathf.Sin(t * 22f) * 0.12f; break;
            case LuminarChapelEncounter.Doing.Winds:
                rate = 4f + k * 6f; flap = 0.55f * k; if (blow == 2) { lx = rx = -2.7f * k; lz = 0.25f; rz = -0.25f; bx = -L * 1.3f * k; hx = -0.3f * k; y9 += 0.35f * k; } else if (blow == 1) { lz = -1.25f * k; rz = 1.25f * k; lx = rx = -0.4f; ty = -1f * k; bx = L * 0.3f; } else { Lead(-2.4f * k, zs * -0.7f * k); ty = side * 0.6f * k; bx = -L * 0.6f * k; Off(0.3f * k); } bz = Mathf.Sin(t * 28f) * 0.012f * k; break;
            case LuminarChapelEncounter.Doing.Strikes: rate = 22f; flap = -0.35f; if (blow == 2) { lx = rx = -0.7f; bx = L * 2.2f; y9 -= 0.02f; hx = 0.25f; } else if (blow == 1) { lz = -1.35f; rz = 1.35f; lx = rx = -0.3f; turning = true; } else { Lead(-1f, zs * -0.4f); ty = -side * 0.8f; bx = L * 1.5f; } break;
            case LuminarChapelEncounter.Doing.Rests: rate = 6f; bx = L * 1.7f; hx = 0.35f; lx = rx = 0.25f; lz = 0.05f; rz = -0.05f; y9 += Mathf.Sin(t * 5f) * 0.02f - 0.1f; flap = -0.2f + Mathf.Sin(t * 4f) * 0.08f; break;
            case LuminarChapelEncounter.Doing.Flies: rate = 10f; bx = L * 2.8f; hx = -0.45f; lx = rx = 0.55f; lz = -0.3f; rz = 0.3f; flap = 0.25f + Mathf.Sin(t * 15f) * 0.85f; break;
            case LuminarChapelEncounter.Doing.Clings: { float c = W.Crawls ? Mathf.Sin(t * 13f) : 0f; rate = 11f; bx = L * 1.4f; hx = 0.15f; hy = 0f; lx = -2.5f + c * 0.45f; rx = -2.5f - c * 0.45f; lz = -0.55f; rz = 0.55f; bz = c * 0.12f; flap = 0.95f + Mathf.Sin(t * 3f) * 0.08f; break; }
            case LuminarChapelEncounter.Doing.Spits: rate = 12f; bx = L * 2.4f; hx = -0.35f + Mathf.Sin(t * 27f) * 0.12f; hy = 0f; lx = rx = -2.6f; lz = -0.6f; rz = 0.6f; flap = 1.1f; break;
            case LuminarChapelEncounter.Doing.Dives: rate = 24f; bx = L * 5f; hx = -0.6f; hy = 0f; lx = rx = -2.2f; lz = -0.2f; rz = 0.2f; flap = 1.25f; break;
            case LuminarChapelEncounter.Doing.Falls: rate = 16f; bx = -L * 3f; bz = Mathf.Sin(t * 9f) * 0.5f; hx = 0.4f; lx = Mathf.Sin(t * 21f) * 1.2f - 1f; rx = -Mathf.Sin(t * 19f) * 1.2f - 1f; lz = -0.7f; rz = 0.7f; flap = Mathf.Sin(t * 24f) * 0.8f; break;
            case LuminarChapelEncounter.Doing.Snuffs: rate = 9f; bx = L * 2.2f + Mathf.Sin(t * 11f) * 0.05f; hx = 0.2f; lx = rx = -1.5f + Mathf.Sin(t * 14f) * 0.15f; lz = 0.25f; rz = -0.25f; flap = 0.9f + Mathf.Sin(t * 8f) * 0.2f; break;
            case (LuminarChapelEncounter.Doing)99: break;
            default: if (walked > 0.3f) { float w = Mathf.Sin(t * 11f); lx = w * 0.55f; rx = -w * 0.55f; y9 += Mathf.Abs(w) * 0.05f; bx = L * 0.9f; flap = 0.2f + Mathf.Sin(t * 13f) * 0.45f; } break;
        }
        float e = Mathf.Min(1f, dt * rate); var T = new[] { bx, y9, bz, ty, hx, hy, lx, lz, rx, rz, flap }; for (int i = 0; i < T.Length; i++) cur[i] += (T[i] - cur[i]) * e; if (turning) spin += dt * 24f; else spin *= Mathf.Max(0f, 1f - dt * 10f);
        // (the sculpt's own left arm, aL, hangs on Unity's right: x is turned over, and so are the turns)
        by["body"].localRotation = Q(cur[0], cur[3] + spin, cur[2]); by["body"].localPosition = Vector3.up * (cur[1] - form.low); by["hd"].localRotation = Q(cur[4], cur[5], 0f); by["aL"].localRotation = Q(cur[6], 0f, cur[7]); by["aR"].localRotation = Q(cur[8], 0f, cur[9]);
        for (int i = 0; i < 2; i++) wings[i].localRotation = Quaternion.Euler(0f, (i == 0 ? 1f : -1f) * (20f + cur[10] * Mathf.Rad2Deg), 0f);
    }
}
