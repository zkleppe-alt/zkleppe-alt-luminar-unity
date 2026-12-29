using System;
using System.Collections.Generic;
using UnityEngine;

// The great weapons' gifts: a small thing each adds of its own, as in the phone's arena (Web/arena/rules.js P.gift and P.great9; seen as gifts.js has it).
//   Daystar      a parry lights it: the next blow lands half as hard again, and all close by reel
//   Lionsong     a full great cut roars: all within 4.4 m lose their footing        Mountainmover  a full earthbreaker breaks the ground again, wider
//   Seraph's Wing  a true shot sends two arrows of light at two others               The Unconsumed what it bites burns four seconds
//   Starfall     every third blow calls down a star        Stormreach  each hit leaps to the two nearest       The Budding Rod  every third blow heals him 5
//   Sword of the Spirit  a full whirling cut sends light out through all before him
// What comes of a gift brings on no gift itself.
public sealed class LuminarGifts : MonoBehaviour
{
    const float Near = 3.2f, Roar = 4.4f, Quake = 5f, Leap = 4.8f, Far = 9.5f;
    sealed class Burn { public LuminarClaw c; public float t = 4f, n = 0.5f; public int d; public readonly List<SpriteRenderer> s = new List<SpriteRenderer>(); }
    sealed class Wave { public Vector3 at; public Quaternion way; public float go = 0.6f; public int dmg; public Transform look; public readonly HashSet<LuminarClaw> met = new HashSet<LuminarClaw>(); }
    LuminarKnight knight; readonly List<Burn> burns = new List<Burn>(); readonly List<Wave> waves = new List<Wave>(); readonly List<(float at, Action go)> later = new List<(float, Action)>(); int count; float countAt = -1f; public bool Lit { get; private set; }
    void Awake() => knight = GetComponent<LuminarKnight>();
    static bool Up(LuminarClaw c) => c != null && c.isActiveAndEnabled && c.Health != null && c.Health.Alive && c.Shown;
    static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
    static List<LuminarClaw> Around(Vector3 at, float r, LuminarClaw but = null) { var l = new List<LuminarClaw>(); foreach (var c in LuminarClaw.Live) if (c != but && Up(c) && Flat(c.transform.position, at) < r && Mathf.Abs(c.transform.position.y - at.y) < 2.5f) l.Add(c); l.Sort((a, b) => Flat(a.transform.position, at).CompareTo(Flat(b.transform.position, at))); return l; }
    void After(LuminarClaw c, int dmg) { if (!Up(c)) return; dmg = Mathf.Max(1, dmg); LuminarFx.Pop(c.gameObject, c.Would(dmg).ToString(), new Color(1f, 0.88f, 0.55f), false); c.ReceiveSword(dmg); }
    static void Reel(LuminarClaw c) { if (c.Boss == null && !c.Staggered) c.Stagger(); }
    void Flare() { foreach (var l in GetComponentsInChildren<LuminarGreatLook>()) l.Hot = 1f; }

    // ---------- when each is given ----------
    public void Parried() { if (LuminarGreat.InHand != "sword") return; Lit = true; Flare(); LuminarHuntSound.Play("golden", 0.5f); }
    public float Edge => Lit && LuminarGreat.InHand == "sword" ? 1.5f : 1f;   // on the blow about to land
    public void Daybreak(Vector3 at)   // it has landed
    {
        if (!Lit) return; Lit = false; Flare(); LuminarFx.Pop(gameObject, "Daybreak!", LuminarFx.Gold, false); Ring(at + Vector3.up, Near, 0xffd070, 0.5f); Glow(at + Vector3.up * 1.2f, 0xffe6a0, 1.2f, 5f, 0.45f); LuminarHuntSound.Play("golden", 0.8f); foreach (var c in Around(at, Near)) Reel(c);
    }
    // a blow has landed on this one, for so much. third: it's his third blow since the last (Swing says)
    public void Landed(LuminarClaw c, int dmg, bool third)
    {
        string w = LuminarGreat.InHand; if (w == "" || c == null) return; Vector3 at = c.transform.position;
        if (w == "axe") { if (!Up(c)) return; var b = burns.Find(x => x.c == c); if (b == null) { burns.Add(b = new Burn { c = c }); Glow(at + Vector3.up, 0xff7a20, 0.8f, 2.4f, 0.35f); LuminarHuntSound.Play("flame", 0.6f); Flare(); } b.t = 4f; b.d = Mathf.Max(1, Mathf.RoundToInt(dmg * 0.07f)); }
        else if (w == "spear") { var l = Around(at, Leap, c); for (int i = 0; i < Mathf.Min(2, l.Count); i++) { Bolt(at + Vector3.up, l[i].transform.position + Vector3.up * 0.9f); Glow(l[i].transform.position + Vector3.up * 0.9f, 0x9fc8ff, 0.5f, 1.5f, 0.25f); After(l[i], Mathf.RoundToInt(dmg * 0.32f)); } if (l.Count > 0) { LuminarHuntSound.Play("zap", 0.6f); Flare(); } }
        else if (w == "mace" && third) { int d = Mathf.RoundToInt(dmg * 0.65f); Star(c, at); LuminarHuntSound.Play("fall", 0.6f); Flare(); later.Add((Time.time + 0.55f, () => { Vector3 p = c != null ? c.transform.position : at; Ring(p, 2f, 0x9fc8ff, 0.5f); Glow(p + Vector3.up * 0.6f, 0xcfe4ff, 1.4f, 3.4f, 0.4f); LuminarHuntSound.Play("boom", 0.5f); Jolt(0.5f); foreach (var f in Around(p, 1.7f)) After(f, f == c ? d : d / 2); })); }
    }
    // one swing has landed on something, whatever it was
    public bool Swing()
    {
        string w = LuminarGreat.InHand; if (w != "mace" && w != "staff" || Time.time == countAt) return false; countAt = Time.time; if (++count % 3 != 0) return false; if (w == "mace") return true;
        int got = knight.Health.Heal(5); Flare(); if (got > 0) { LuminarFx.Pop(gameObject, $"+{got}", LuminarFx.Heal, false); Ring(transform.position, 1.2f, 0xffb8d0, 0.6f); for (int i = 0; i < 9; i++) Petal(transform.position + Quaternion.Euler(0, i * 40f, 0) * Vector3.forward * 0.6f + Vector3.up * (0.3f + 0.15f * (i % 4))); LuminarHuntSound.Play("golden", 0.5f); } return true;
    }
    // his held blow, let go at its full. dmg: what a clean one is worth
    public void Full(int dmg)
    {
        string w = LuminarGreat.InHand; Vector3 me = transform.position;
        if (w == "longsword") { for (int i = 0; i < 3; i++) Ring(me + Vector3.up * (0.7f + i * 0.35f), Roar, new[] { 0xffa040, 0xffd080, 0xff8030 }[i], 0.55f, i * 0.09f); Glow(me + Vector3.up * 1.2f, 0xffa850, 1f, 4.2f, 0.5f); LuminarHuntSound.Play("lion", 0.9f); Jolt(0.4f); foreach (var c in Around(me, Roar)) Reel(c); Flare(); }
        else if (w == "hammer") { Vector3 p = me + transform.forward * 1.3f; int d = Mathf.RoundToInt(dmg * 0.4f); later.Add((Time.time + 0.42f, () => { Ring(p, Quake, 0x7affc0, 0.6f); Ring(p, Quake * 0.7f, 0xd8ffe8, 0.45f, 0.07f); for (int i = 0; i < 10; i++) Glow(p + Quaternion.Euler(0, i * 36f + 17f, 0) * Vector3.forward * (Quake * (0.45f + 0.45f * (i % 3) / 2f)) + Vector3.up * 0.25f, 0x6affb8, 0.3f, 1.1f, 0.55f); LuminarHuntSound.Play("boom", 0.8f); Jolt(0.8f); Flare(); foreach (var c in Around(p, Quake)) After(c, d); })); }
        else if (w == "spirit") { var v = new Wave { at = me, way = transform.rotation, dmg = Mathf.RoundToInt(dmg * 0.4f), look = new GameObject("Light").transform }; for (int i = 0; i < 2; i++) { var g = LuminarHuntArt.Put("Crescent", v.look, Crescent, LuminarGreatLook.Line); g.transform.localScale = new Vector3(i == 0 ? 1f : 1.12f, 1f, i == 0 ? 1f : 1.12f); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } waves.Add(v); LuminarHuntSound.Play("golden", 0.8f); Flare(); }
    }
    // a true shot has struck
    public void TrueShot(LuminarClaw c, int dmg)
    {
        if (LuminarGreat.InHand != "bow") return; Vector3 from = c.transform.position + Vector3.up * 1.2f; var l = Around(from, 12f, c); if (l.Count == 0 && Up(c)) l.Add(c); Flare();
        for (int i = 0; i < Mathf.Min(2, l.Count); i++) { var f = l[i]; float t = 0.22f + 0.08f * i; for (int n = 0; n < 4; n++) { int k = n; var s = Soft(n > 0 ? 0xffe08a : 0xffffff); Add(s.gameObject, t, 0f, u => { if (f == null) return; float v = Mathf.Max(0f, u - k * 0.07f); s.transform.position = Vector3.Lerp(from, f.transform.position + Vector3.up, v) + Vector3.up * (1.3f * Mathf.Sin(Mathf.PI * v)); s.transform.localScale = Vector3.one * (0.5f - k * 0.09f); Fade(s, 0.95f - 0.2f * k); }); } later.Add((Time.time + t, () => After(f, Mathf.RoundToInt(dmg * 0.45f)))); }
    }

    // ---------- every frame ----------
    void Update()
    {
        float dt = Time.deltaTime; if (Lit && LuminarGreat.InHand != "sword") Lit = false;
        for (int i = later.Count - 1; i >= 0; i--) if (Time.time >= later[i].at) { var go = later[i].go; later.RemoveAt(i); go(); }
        for (int i = burns.Count - 1; i >= 0; i--)
        {
            var b = burns[i]; b.t -= dt; b.n -= dt; if (b.t <= 0f || !Up(b.c)) { foreach (var s in b.s) if (s != null) Destroy(s.gameObject); burns.RemoveAt(i); continue; }
            while (b.s.Count < 6) b.s.Add(Soft(new[] { 0xff4a10, 0xff8a20, 0xffd070 }[b.s.Count % 3])); float r = b.c.Radius * 0.7f; for (int n = 0; n < b.s.Count; n++) { float u = Mathf.Repeat(Time.time * 1.3f + n / 6f, 1f), a = n * 2.4f + Time.time; b.s[n].transform.SetPositionAndRotation(b.c.transform.position + new Vector3(Mathf.Sin(a) * r, 0.25f + u * 1.5f, Mathf.Cos(a) * r), Face); b.s[n].transform.localScale = Vector3.one * (0.62f * (1.1f - u)); Fade(b.s[n], 0.8f * (1f - u) * Mathf.Min(1f, u * 6f) * Mathf.Min(1f, b.t * 2f)); }
            if (b.n <= 0f) { b.n += 0.5f; int d = b.d; LuminarFx.Pop(b.c.gameObject, b.c.Would(d).ToString(), new Color(1f, 0.6f, 0.31f), false); b.c.Singe(d); }
        }
        for (int i = waves.Count - 1; i >= 0; i--)
        {
            var w = waves[i]; w.go += 15f * dt; w.at += w.way * Vector3.forward * (15f * dt); w.look.SetPositionAndRotation(w.at + Vector3.up * 1.05f, w.way * Quaternion.Euler(0, 0, -18f)); float u = Mathf.Clamp01(w.go / Far); foreach (var m in w.look.GetComponentsInChildren<MeshRenderer>()) Tint(m, new Color(0.75f, 0.95f, 1f, 0.9f * (1f - u * u * u)));
            foreach (var c in Around(w.at, 3f)) if (!w.met.Contains(c) && Flat(c.transform.position, w.at) < 1.15f + c.Radius) { w.met.Add(c); After(c, w.dmg); } if (w.go >= Far || Physics.Raycast(w.at + Vector3.up, w.way * Vector3.forward, 0.6f, 1, QueryTriggerInteraction.Ignore) && w.met.Count == 0 && w.go > 3f) { Destroy(w.look.gameObject); waves.RemoveAt(i); }
        }
        for (int i = fx.Count - 1; i >= 0; i--) { var f = fx[i]; f.t += dt; if (f.g == null) { fx.RemoveAt(i); continue; } if (f.t < 0f) continue; if (!f.g.activeSelf) f.g.SetActive(true); if (f.t >= f.l) { Destroy(f.g); fx.RemoveAt(i); continue; } f.f(f.t / f.l); if (f.g.TryGetComponent<SpriteRenderer>(out _)) f.g.transform.rotation = Face; }
    }
    void OnDestroy() { foreach (var f in fx) if (f.g != null) Destroy(f.g); foreach (var w in waves) if (w.look != null) Destroy(w.look.gameObject); foreach (var b in burns) foreach (var s in b.s) if (s != null) Destroy(s.gameObject); }

    // ---------- light ----------
    sealed class Fx { public GameObject g; public float t, l; public Action<float> f; } readonly List<Fx> fx = new List<Fx>();
    static MaterialPropertyBlock tint; static readonly int Colour = Shader.PropertyToID("_Color"); static void Tint(Renderer r, Color c) { if (tint == null) tint = new MaterialPropertyBlock(); tint.Clear(); tint.SetColor(Colour, c); r.SetPropertyBlock(tint); }
    static Quaternion Face => Camera.main != null ? Camera.main.transform.rotation : Quaternion.identity; static void Fade(SpriteRenderer s, float a) { var c = s.color; c.a = a; s.color = c; }
    static SpriteRenderer Soft(int colour) { var s = new GameObject("Light").AddComponent<SpriteRenderer>(); s.sprite = LuminarHuntArt.Puff; s.color = LuminarGreat.Hex(colour, 0f); return s; }
    void Add(GameObject g, float life, float late, Action<float> f) { g.SetActive(late <= 0f); fx.Add(new Fx { g = g, t = -late, l = life, f = f }); f(0f); }
    void Glow(Vector3 at, int c, float from, float to, float life, float late = 0f) { var s = Soft(c); s.transform.position = at; Add(s.gameObject, life, late, u => { s.transform.localScale = Vector3.one * Mathf.Lerp(from, to, u); Fade(s, 0.9f * (1f - u) * (1f - u)); }); }
    void Petal(Vector3 at) { var s = Soft(0xffb0cc); float d = UnityEngine.Random.value * 6f; Add(s.gameObject, 1f, 0f, u => { s.transform.position = at + new Vector3(0.2f * Mathf.Sin(d + u * 5f), 1.7f * u, 0.2f * Mathf.Cos(d + u * 5f)); s.transform.localScale = Vector3.one * 0.13f; Fade(s, 1f - u); }); }
    void Ring(Vector3 at, float r, int c, float life, float late = 0f) { var g = LuminarHuntArt.Put("Ring of light", null, Band, LuminarGreatLook.Line); var m = g.GetComponent<MeshRenderer>(); m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.transform.position = at + Vector3.up * 0.07f; var col = LuminarGreat.Hex(c); Add(g, life, late, u => { float e = 1f - Mathf.Pow(1f - u, 2.5f), s = 0.3f + (r - 0.3f) * e; g.transform.localScale = new Vector3(s, 1f, s); col.a = 0.75f * (1f - u); Tint(m, col); }); }
    void Bolt(Vector3 a, Vector3 b) { for (int j = 0; j < 2; j++) { var g = new GameObject("Lightning"); var l = g.AddComponent<LineRenderer>(); l.sharedMaterial = LuminarGreatLook.Line; l.positionCount = 12; l.startWidth = l.endWidth = j == 0 ? 0.10f : 0.03f; Color c = j == 0 ? LuminarGreat.Hex(0x6aa8ff) : Color.white; float was = -1f; Add(g, 0.26f, 0f, u => { if (was < 0f || u > was + 0.22f) { was = u; for (int i = 0; i < 12; i++) { float v = i / 11f; l.SetPosition(i, Vector3.Lerp(a, b, v) + UnityEngine.Random.insideUnitSphere * (0.2f * Mathf.Sin(Mathf.PI * v))); } } c.a = 1f - u; l.startColor = l.endColor = c; }); } }
    void Star(LuminarClaw f, Vector3 at) { for (int n = 0; n < 5; n++) { int k = n; var s = Soft(n > 0 ? 0x6aa8ff : 0xf0f8ff); Add(s.gameObject, 0.55f, 0f, u => { if (f != null) at = f.transform.position; float v = Mathf.Max(0f, u - k * 0.045f), e = 1f - v * v; s.transform.position = at + new Vector3(2.6f * e, 0.7f + 8.5f * e, 1.8f * e); s.transform.localScale = Vector3.one * (k > 0 ? 0.75f - k * 0.12f : 0.85f); Fade(s, 0.95f - k * 0.16f); }); } }
    static void Jolt(float u) { var c = Camera.main != null ? Camera.main.GetComponent<LuminarOrbit>() : null; if (c != null) c.Jolt(u); }
    static Mesh band, crescent; static Mesh Sheet(string name, List<Vector3> v, List<Color32> c, List<int> t) { var m = new Mesh { name = name, vertices = v.ToArray(), colors32 = c.ToArray(), triangles = t.ToArray() }; m.RecalculateBounds(); return m; }
    static Mesh Strip(string name, int n, Func<float, (Vector3 a, Vector3 b)> f, byte inner) { var v = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>(); for (int i = 0; i <= n; i++) { var (a, b) = f(i / (float)n); v.Add(a); v.Add(b); c.Add(new Color32(255, 255, 255, 255)); c.Add(new Color32(255, 255, 255, inner)); if (i < n) { int q = i * 2; t.AddRange(new[] { q, q + 2, q + 3, q, q + 3, q + 1 }); } } return Sheet(name, v, c, t); }
    static Mesh Band { get { if (band == null) band = Strip("Ring of light", 48, u => { var d = new Vector3(Mathf.Sin(u * 2f * Mathf.PI), 0, Mathf.Cos(u * 2f * Mathf.PI)); return (d, d * 0.8f); }, 0); return band; } }
    static Mesh Crescent { get { if (crescent == null) crescent = Strip("Crescent", 28, u => { float a = -1.25f + 2.5f * u, w = 0.42f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a / 1.25f * Mathf.PI / 2f)), 0.8f); Vector3 P(float r) => new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r - 0.9f); return (P(1.35f), P(1.35f - w)); }, 0); return crescent; } }
}
