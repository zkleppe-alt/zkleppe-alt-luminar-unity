using System;
using System.Collections.Generic;
using UnityEngine;

// The eight great weapons, one to each kind, and the Sword of the Spirit: the phone's own (Web/forge/masters.js; Tools/art/great.js writes
// Resources/Forge/great.bytes and greatarms.json). A weapon takes its great look when its line's last skill is learned ("Master of the ..."),
// unless he has chosen to carry it plain (the Skills page); and with the look comes its gift (LuminarGifts).
public static class LuminarGreat
{
    [Serializable] public class Halo { public float[] at; public float size, alpha; public int colour; }
    [Serializable] public class Moving { public string part; public float[] at, turn; public float spin, bob; }
    [Serializable] public class Falling { public string kind; public int colour; public float lo, hi, z; public bool both; }
    [Serializable] public class Arm { public string id, node, name, line, verse, reference, gift, does; public float[] trail; public string[] parts; public Halo[] halos; public Moving[] moves; public float[] fires; public int arcs; public Falling aura; }
    [Serializable] class Data { public Arm[] arms; }

    static Arm[] arms; static Dictionary<string, Mesh> meshes; static readonly Dictionary<string, Material> stuff = new Dictionary<string, Material>();
    public static Arm[] Arms { get { if (arms == null) { var t = Resources.Load<TextAsset>("Forge/greatarms"); arms = t != null ? JsonUtility.FromJson<Data>(t.text).arms : Array.Empty<Arm>(); } return arms; } }
    public static Arm Get(string id) => Array.Find(Arms, a => a.id == id);
    public static Arm OfNode(string node) => string.IsNullOrEmpty(node) ? null : Array.Find(Arms, a => a.node == node);

    // ---------- whether he carries it ----------
    const string Plain = "great:plain:";
    public static bool Shown(string kind) => !LuminarStory.Flags.Contains(Plain + kind);
    public static void Show(string kind, bool on) { if (on) LuminarStory.Flags.Remove(Plain + kind); else LuminarStory.Flags.Add(Plain + kind); if (LuminarGame.Current != null) LuminarGame.Current.Save(); }
    // the great weapon this kind is in his hand just now ("" when it's only a weapon)
    public static string Of(string kind)
    {
        var f = LuminarForgeLoadout.Main; if (kind == "sword" && (f != null && f.SpiritEquipped || !LuminarForgeLoadout.Forged && LuminarGear.Worn("weapon") == "sword_spirit")) return "spirit";
        var a = Get(kind); return a != null && LuminarSkills.Has(a.node) && Shown(kind) ? kind : "";
    }
    public static string InHand => Of(LuminarSkills.Arm);

    // ---------- made ----------
    static Material Stuff(string part)
    {
        if (stuff.TryGetValue(part, out var m) && m != null) return m; bool lit = part != "glow" && part != "veil";
        if (lit) { m = new Material(LuminarHuntArt.Painted) { name = "Great " + part }; float smooth = part == "metal" ? 0.72f : part == "gold" ? 0.66f : part == "down" ? 0.3f : 0.12f; if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth); if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", part == "metal" || part == "gold" ? 0.35f : 0f); if (part == "down" || part == "gold") { m.EnableKeyword("_EMISSION"); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", part == "down" ? new Color(0.29f, 0.27f, 0.21f) : new Color(0.16f, 0.10f, 0.02f)); } }
        else { var sh = Shader.Find("Universal Render Pipeline/Unlit"); if (sh == null) sh = Shader.Find("Unlit/Texture"); if (part == "veil") sh = Shader.Find("Sprites/Default"); m = new Material(sh) { name = "Great " + part }; m.mainTexture = LuminarHuntArt.Painted.mainTexture; if (part == "veil") m.color = new Color(1f, 1f, 1f, 0.22f); else if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white * 1.35f); }
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); return stuff[part] = m;
    }
    static Mesh MeshOf(string name)
    {
        if (meshes == null) { meshes = new Dictionary<string, Mesh>(); var a = Resources.Load<TextAsset>("Forge/great"); if (a != null) LuminarHomesteadArt.Meshes(a, meshes); else Debug.LogWarning("[Luminar] Resources/Forge/great.bytes is missing: the great weapons won't be seen."); LuminarHuntArt.Settle(); }
        return meshes.TryGetValue(name, out var m) ? m : null;
    }
    public static GameObject Make(string id, Transform under)
    {
        var a = Get(id); var g = new GameObject("Great " + id); g.transform.SetParent(under, false); if (a == null) return g; foreach (var p in a.parts) { var m = MeshOf(id + ":" + p); if (m == null) continue; var o = LuminarHuntArt.Put(p, g.transform, m, Stuff(p)); if (p == "glow" || p == "veil") o.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        g.AddComponent<LuminarGreatLook>().Begin(a, i => MeshOf($"{id}:move{i}"), Stuff); return g;
    }
    public static Color Hex(int c, float a = 1f) => new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, a);
}

// What lives on a great weapon: its lights breathe, its rings turn, its fire climbs, its lightning walks, and small things fall from it as he goes.
public sealed class LuminarGreatLook : MonoBehaviour
{
    sealed class Kind { public float n, life, up, spread, size, fall; public bool plain; }
    static readonly Dictionary<string, Kind> Kinds = new Dictionary<string, Kind> {
        ["mote"] = new Kind { n = 9, life = 1.1f, up = 0.16f, spread = 0.10f, size = 0.035f }, ["ember"] = new Kind { n = 15, life = 0.9f, up = 0.55f, spread = 0.18f, size = 0.026f }, ["dust"] = new Kind { n = 8, life = 1.3f, up = -0.06f, spread = 0.16f, size = 0.034f, fall = 0.25f },
        ["feather"] = new Kind { n = 5, life = 1.7f, up = -0.12f, spread = 0.12f, size = 0.055f, plain = true }, ["star"] = new Kind { n = 12, life = 0.9f, spread = 0.30f, size = 0.030f, fall = 0.5f }, ["spark"] = new Kind { n = 11, life = 0.45f, up = 0.2f, spread = 0.7f, size = 0.020f, fall = 2.2f }, ["petal"] = new Kind { n = 6, life = 2f, up = -0.22f, spread = 0.16f, size = 0.045f, plain = true } };
    sealed class Bit { public SpriteRenderer s; public Vector3 v; public float l, l0; }
    LuminarGreat.Arm a; readonly List<SpriteRenderer> halos = new List<SpriteRenderer>(), flames = new List<SpriteRenderer>(); readonly List<Transform> turns = new List<Transform>(); readonly List<LineRenderer> arcs = new List<LineRenderer>(); float[] arcT; readonly List<Bit> bits = new List<Bit>(); Transform loose; float due, t; int next; Kind k; public float Hot;   // Hot: flares when its gift is given
    static SpriteRenderer Soft(string name, Transform under, Color c) { var g = new GameObject(name); if (under != null) g.transform.SetParent(under, false); var s = g.AddComponent<SpriteRenderer>(); s.sprite = LuminarHuntArt.Puff; s.color = c; return s; }
    public void Begin(LuminarGreat.Arm arm, Func<int, Mesh> mesh, Func<string, Material> stuff)
    {
        a = arm; foreach (var h in a.halos) { var s = Soft("Light", transform, LuminarGreat.Hex(h.colour, h.alpha)); s.transform.localPosition = V(h.at, 0); halos.Add(s); }
        for (int i = 0; i < a.moves.Length; i++) { var m = a.moves[i]; var hub = new GameObject("Turning").transform; hub.SetParent(transform, false); hub.localPosition = V(m.at, 0); hub.localRotation = new Quaternion(m.turn[0], m.turn[1], m.turn[2], m.turn[3]); var g = mesh(i); if (g != null) turns.Add(LuminarHuntArt.Put("Ring", hub, g, stuff(m.part)).transform); }
        for (int i = 0; i + 2 < a.fires.Length; i += 3) for (int j = 0; j < 3; j++) flames.Add(Soft("Flame", transform, LuminarGreat.Hex(new[] { 0xff5a14, 0xff9a30, 0xffe090 }[j])));
        arcT = new float[a.arcs]; for (int i = 0; i < a.arcs; i++) { var g = new GameObject("Arc"); g.transform.SetParent(transform, false); var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = false; l.positionCount = 8; l.startWidth = l.endWidth = 0.006f; l.sharedMaterial = Line; l.startColor = l.endColor = LuminarGreat.Hex(0xbfe4ff); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; arcs.Add(l); }
        k = Kinds.TryGetValue(a.aura.kind, out var q) ? q : Kinds["mote"]; loose = new GameObject("What falls from it").transform;
    }
    static Material line; public static Material Line { get { if (line == null) line = new Material(Shader.Find("Sprites/Default")) { name = "Light line" }; return line; } }
    static Vector3 V(float[] f, int i) => new Vector3(f[i], f[i + 1], f[i + 2]);
    void OnDestroy() { if (loose != null) Destroy(loose.gameObject); }
    void OnDisable() { foreach (var b in bits) if (b.s != null) b.s.enabled = false; }

    void LateUpdate()
    {
        float dt = Mathf.Min(0.05f, Time.deltaTime); if (dt <= 0f || a == null) return; t += dt; Hot = Mathf.Max(0f, Hot - dt * 1.4f); var cam = Camera.main; Quaternion face = cam != null ? cam.transform.rotation : Quaternion.identity; float own = transform.lossyScale.y;
        for (int i = 0; i < halos.Count; i++) { var h = a.halos[i]; var c = halos[i].color; c.a = Mathf.Min(1f, h.alpha * (0.82f + 0.18f * Mathf.Sin(t * 2.3f + i * 1.7f) + Hot * 0.7f)); halos[i].color = c; halos[i].transform.rotation = face; halos[i].transform.localScale = Vector3.one * (h.size * (1f + 0.05f * Mathf.Sin(t * 2.3f + i) + Hot * 0.35f)); }
        for (int i = 0; i < turns.Count; i++) { turns[i].localRotation = Quaternion.Euler(0f, a.moves[i].spin * t, 0f); if (a.moves[i].bob != 0f) turns[i].localPosition = Vector3.up * (a.moves[i].bob * Mathf.Sin(t * 1.7f)); }
        for (int i = 0; i < flames.Count; i++) { int f = i / 3 * 3; float p = i % 3 / 3f + i / 3 * 0.21f, u = Mathf.Repeat(t * 1.5f + p, 1f); var s = flames[i]; s.transform.localPosition = new Vector3(0.01f * Mathf.Sin(t * 6f + p * 20f), a.fires[f + 1] + u * 0.115f, a.fires[f + 2] + 0.015f * u); s.transform.rotation = face; s.transform.localScale = Vector3.one * (0.085f * (1.15f - u) * (1f + Hot)); var c = s.color; c.a = 0.75f * (1f - u) * Mathf.Min(1f, u * 6f); s.color = c; }
        for (int i = 0; i < arcs.Count; i++) { if ((arcT[i] -= dt) >= 0f) continue; arcT[i] = 0.04f + UnityEngine.Random.value * (Hot > 0.2f ? 0.05f : 0.16f); arcs[i].enabled = UnityEngine.Random.value < 0.6f + Hot; float th = UnityEngine.Random.value * 6.28f, y0 = 1f + UnityEngine.Random.value * 0.15f, y1 = y0 + 0.12f + UnityEngine.Random.value * 0.22f, r = 0.075f * (0.6f + 0.6f * UnityEngine.Random.value) * (1f + Hot); for (int n = 0; n < 8; n++) { float u = n / 7f, q = r * Mathf.Sin(Mathf.PI * u) + 0.012f; arcs[i].SetPosition(n, new Vector3(Mathf.Cos(th + u * 1.2f) * q, y0 + (y1 - y0) * u, Mathf.Sin(th + u * 1.2f) * q) + UnityEngine.Random.insideUnitSphere * 0.011f); } }
        due += dt * k.n; while (due > 1f) { due--; Let(); }
        foreach (var b in bits)
        {
            if (!b.s.enabled) continue; b.l -= dt; if (b.l <= 0f) { b.s.enabled = false; continue; } float u = b.l / b.l0; b.v.y -= k.fall * dt; var tr = b.s.transform; tr.position += b.v * dt; if (k.plain) tr.position += Vector3.right * (Mathf.Sin(b.l * 5f) * 0.12f * dt); tr.rotation = face; tr.localScale = Vector3.one * (k.size * own * (k.plain ? 1f : 0.6f + 0.9f * u)); var c = b.s.color; c.a = Mathf.Min(1f, u * 2.2f) * Mathf.Min(1f, (1f - u) * 8f); b.s.color = c;
        }
    }
    void Let()
    {
        Bit b; if (bits.Count < 32) { b = new Bit { s = Soft("Bit", loose, LuminarGreat.Hex(a.aura.colour)) }; bits.Add(b); } else b = bits[next++ % bits.Count]; float R() => UnityEngine.Random.value; float y = Mathf.Lerp(a.aura.lo, a.aura.hi, R()); if (a.aura.both && R() < 0.5f) y = -y;
        b.s.transform.position = transform.TransformPoint(new Vector3((R() - 0.5f) * 0.05f, y, a.aura.z * (0.5f + 0.5f * R()) + (R() - 0.5f) * 0.07f)); b.v = new Vector3((R() - 0.5f) * k.spread * 2f, k.up * (0.6f + 0.8f * R()), (R() - 0.5f) * k.spread * 2f); b.l = b.l0 = k.life * (0.7f + 0.6f * R()); b.s.enabled = true;
    }
}
