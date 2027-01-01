using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using S = LuminarSail;
using P = LuminarShipParts;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The shipwright. He's found by his board at the end of Saltmere's Long Pier, and at Zebulun's Haven. Four bodies (each a word from the New Testament), four rigs, five hulls, six sails, four carvings for her bow, three keels;
// she's given a name, and it's painted on her stern; and a new body is built on the slip, a plank at a time. (The phone's look.js Ship, game.js shop and yard.js.)
// Her shapes are in Resources/Sail/ships.bytes (Tools/sail/ships.py); what she's made of, and the prices, in LuminarShipParts.
public sealed partial class LuminarShip
{
    // ---------- her shapes ----------
    [Serializable] class Piece9 { public int n, k, mat, at; } [Serializable] class Canvas0 { public float[] at, c; public float b; public int gaff; public int[] boom; } [Serializable] class Oar0 { public float[] at; public float s, ph; public int piece; } [Serializable] class Prop0 { public string k; public float x, z, r, hx, hz, y; }
    [Serializable] class Plan { public string body, rig; public int carved; public int[] pieces; public float[] masts, flag, lamp; public Prop0[] props; public Canvas0[] sails; public Oar0[] oars; } [Serializable] class Carving { public string body, figure; public int[] pieces; }
    [Serializable] class Frame9 { public string id; public float ln; public float[] half, sheer; public int staging; } [Serializable] class Fish0 { public string id; public int piece; }
    [Serializable] class Plans { public Plan[] ships; public Carving[] carvings; public Frame9[] bodies; public Fish0[] fish; public int[] gull; public Piece9[] pieces; }
    static Plans plans; static byte[] raw; static int raw0; static bool looked;
    static Plans All9()
    {
        if (looked) return plans; looked = true; var t = Resources.Load<TextAsset>("Sail/ships"); if (t == null) return null;
        try { using (var z = new GZipStream(new MemoryStream(t.bytes), CompressionMode.Decompress)) using (var m = new MemoryStream()) { z.CopyTo(m); raw = m.ToArray(); } int n = BitConverter.ToInt32(raw, 0); raw0 = 4 + n; plans = JsonUtility.FromJson<Plans>(Encoding.UTF8.GetString(raw, 4, n)); } catch (Exception e) { Debug.LogWarning("[Luminar] The shipwright's plans couldn't be read: " + e.Message); plans = null; } return plans;
    }
    // pieces laid together into one shape for each of the three stuffs: planks, deck, and plain paint
    sealed class Heap { public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Color> c = new List<Color>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>(); public Mesh Make(string name) { var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; } }
    static void Lay(Heap h, int piece, Color main, Color trim)
    {
        var p = plans.pieces[piece]; int o = raw0 + p.at, s = h.v.Count, N = o + p.n * 6, C = N + p.n * 3, W = C + p.n * 3, U = W + p.n * 2, T = U + (p.mat < 2 ? p.n * 8 : 0);
        for (int i = 0; i < p.n; i++) { h.v.Add(new Vector3(BitConverter.ToInt16(raw, o + i * 6), BitConverter.ToInt16(raw, o + i * 6 + 2), BitConverter.ToInt16(raw, o + i * 6 + 4)) / 2500f); h.n.Add(new Vector3((sbyte)raw[N + i * 3], (sbyte)raw[N + i * 3 + 1], (sbyte)raw[N + i * 3 + 2]) / 127f); float a = raw[W + i * 2] / 200f, b = raw[W + i * 2 + 1] / 200f; h.c.Add(new Color(raw[C + i * 3] / 200f + a * main.r + b * trim.r, raw[C + i * 3 + 1] / 200f + a * main.g + b * trim.g, raw[C + i * 3 + 2] / 200f + a * main.b + b * trim.b, 1f)); h.uv.Add(p.mat < 2 ? new Vector2(BitConverter.ToSingle(raw, U + i * 8), BitConverter.ToSingle(raw, U + i * 8 + 4)) : Vector2.zero); }
        for (int i = 0; i < p.k; i++) h.t.Add(s + BitConverter.ToUInt16(raw, T + i * 2));
    }
    static Mesh One(string name, params int[] pieces) { var h = new Heap(); foreach (int i in pieces) Lay(h, i, Color.white, Color.white); return h.Make(name); }
    static Color Hex(int h) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f);

    // ---------- dressing her ---------- whatever he's had built, on the same wheel, lamp and flag
    Material planks, decking, paint, canvas0, jib; readonly List<Material> dyed = new List<Material>(); readonly List<Mesh> cut = new List<Mesh>(); readonly List<GameObject> worn = new List<GameObject>(), rails = new List<GameObject>(); Transform lamp; GameObject bed; Frame9 frame; string[] wears; string wearsName; TextMeshPro plate; bool second;
    sealed class Oar { public Transform t; public float s, ph; } readonly List<Oar> oars = new List<Oar>(); float row;
    float LN => frame != null ? frame.ln : 5.6f;
    void Dress() { var eq = P.Fitted; string name = P.Name; if (wears != null && name == wearsName && string.Join(";", eq) == string.Join(";", wears)) return; Dress(eq, name); }
    void Dress(string[] eq, string name)
    {
        boat.S = P.Reckon(eq); if (All9() == null || hull == null) return; string rig9 = P.RigOf(eq); bool carved = eq[3] != "fig_none"; var plan = Array.Find(plans.ships, q => q.body == eq[0] && q.rig == rig9 && q.carved == (carved ? 1 : 0)); var body = Array.Find(plans.bodies, q => q.id == eq[0]); if (plan == null || body == null) return;
        if (paint == null) { Renderer R(string n) { var t = hull.Find(n); return t != null ? t.GetComponent<Renderer>() : null; } planks = R("ship part 0")?.sharedMaterial; decking = R("ship part 1")?.sharedMaterial; paint = R("ship part 3")?.sharedMaterial; lamp = hull.Find("ship lamp"); foreach (Transform t in hull) if (t.name.StartsWith("Bed ", StringComparison.Ordinal)) bed = t.gameObject; if (sails != null && sails.Length > 0) canvas0 = sails[0].cloth.GetComponent<Renderer>().sharedMaterial; jib = sails != null && sails.Length > 1 ? sails[1].cloth.GetComponent<Renderer>().sharedMaterial : canvas0; if (planks == null || decking == null || paint == null || canvas0 == null) { paint = null; return; } }
        // off with the old
        if (wears == null) { foreach (Transform t in hull) if (t.name.StartsWith("ship part ", StringComparison.Ordinal)) worn.Add(t.gameObject); foreach (var s in sails) worn.Add(s.boom.gameObject); foreach (Transform t in transform) if (t.name == "Deck" || t.name == "Step" || t.name == "Rail" || t.name == "Stern Rail" || t.name.StartsWith("On deck: ", StringComparison.Ordinal)) rails.Add(t.gameObject); }
        foreach (var g in worn) { if (g != null) { g.SetActive(false); Destroy(g); } } worn.Clear(); foreach (var m in dyed) Destroy(m); dyed.Clear(); foreach (var m in cut) Destroy(m); cut.Clear(); oars.Clear(); wears = (string[])eq.Clone(); wearsName = name; frame = body;

        Material Dye(Material m) { var c = new Material(m); dyed.Add(c); return c; } Material[] stuff = { Dye(planks), Dye(decking), Dye(paint) };
        GameObject Hang(string n, Transform under, Mesh m, Material mat) { var g = new GameObject(n); g.transform.SetParent(under, false); g.layer = hull.gameObject.layer; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; cut.Add(m); return g; }
        var h9 = P.Of(eq[1]); Color main = Hex(h9.color), trim = Hex(h9.trim); var heaps = new[] { new Heap(), new Heap(), new Heap() }; foreach (int i in plan.pieces) Lay(heaps[plans.pieces[i].mat], i, main, trim); if (carved) { var fig = Array.Find(plans.carvings, q => q.body == eq[0] && q.figure == eq[3]); if (fig != null) foreach (int i in fig.pieces) Lay(heaps[plans.pieces[i].mat], i, main, trim); }
        for (int i = 0; i < 3; i++) if (heaps[i].v.Count > 0) worn.Add(Hang(new[] { "Her planks", "Her decks", "Her fittings" }[i], hull, heaps[i].Make("Ship " + i), stuff[i]));
        // her canvas
        var sp = P.Of(eq[2]); var pic = Resources.Load<Texture2D>("Sail/" + eq[2]); var big9 = Dye(canvas0); if (pic != null) big9.SetTexture("_BaseMap", pic); var fore = Dye(jib); Color sc = Hex(sp.color); if (fore.HasProperty("_Glow")) fore.SetVector("_BaseColor", new Vector4(sc.r * 0.97f, sc.g * 0.95f, sc.b * 0.92f, 1f));
        var set = new List<Canvas9>(); foreach (var q in plan.sails)
        {
            var boom = new GameObject("Boom " + set.Count).transform; boom.SetParent(hull, false); boom.localPosition = At(q.at); worn.Add(boom.gameObject); if (q.boom != null && q.boom.Length > 0) Hang("Spars", boom, One("Spars", q.boom), stuff[2]); var mesh = Cloth(); var c = Hang("Canvas", boom, mesh, q.gaff != 0 ? big9 : fore); var k = new Vector3[4]; for (int j = 0; j < 4; j++) k[j] = new Vector3(q.c[j * 3], q.c[j * 3 + 1], q.c[j * 3 + 2]); set.Add(new Canvas9 { boom = boom, cloth = c.GetComponent<MeshFilter>(), corners = k, belly = q.b, gaff = q.gaff != 0 });
        }
        sails = set.ToArray(); shownSail = -1f; if (plan.oars != null) foreach (var q in plan.oars) { var g = Hang("Oar", hull, One("Oar", q.piece), stuff[2]); g.transform.localPosition = At(q.at); worn.Add(g); oars.Add(new Oar { t = g.transform, s = q.s, ph = q.ph }); }
        if (flag != null) { flag.localPosition = At(plan.flag); mastTop = plan.flag[1]; } if (lamp != null) lamp.localPosition = At(plan.lamp); Lantern();
        // her name across her stern
        plate = null; if (name != "") { float w = Mathf.Min(2.3f, body.half[0] * 1.75f), t = w * 100f / 640f; var hb = new Heap(); void Board(float x, float y, float z, Color c) { int s = hb.v.Count; foreach (var (a, b) in new[] { (-1f, -1f), (-1f, 1f), (1f, 1f), (1f, -1f) }) { hb.v.Add(new Vector3(a * x, b * y, z)); hb.n.Add(Vector3.back); hb.c.Add(c); hb.uv.Add(Vector2.zero); } hb.t.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 }); } Board(w / 2f, t / 2f, 0f, trim); Board(w / 2f * 0.978f, t / 2f * 0.86f, -0.004f, new Color(0.29f, 0.17f, 0.08f)); Board(w / 2f * 0.968f, t / 2f * 0.80f, -0.008f, trim); var g = Hang("Her name", hull, hb.Make("Her name"), stuff[2]); g.transform.localPosition = new Vector3(0f, body.sheer[0] - 0.42f, -body.ln - 0.40f); g.transform.localRotation = Quaternion.Euler(0.12f * Mathf.Rad2Deg, 0f, 0f); worn.Add(g);
            var l = new GameObject("Words"); l.transform.SetParent(g.transform, false); l.transform.localPosition = new Vector3(0f, 0f, -0.02f); plate = l.AddComponent<TextMeshPro>(); plate.rectTransform.sizeDelta = new Vector2(w * 0.92f, t * 0.74f); plate.alignment = TextAlignmentOptions.Center; plate.fontStyle = FontStyles.Bold; plate.enableAutoSizing = true; plate.fontSizeMin = 0.4f; plate.fontSizeMax = 2.6f; plate.color = new Color(0.20f, 0.10f, 0.04f); plate.text = name; }
        Solid(body, plan); if (built < 1f) Built(built); Pose();
    }
    static Vector3 At(float[] a) => new Vector3(a[0], a[1], a[2]);
    // what's solid: her decks, the rail all round, what stands on them (as LuminarSceneBuilder.SouthSea lays them for the first ship)
    void Solid(Frame9 b, Plan plan)
    {
        foreach (var g in rails) if (g != null) { g.SetActive(false); Destroy(g); } rails.Clear(); const float D = 1.05f, Step = -2.24f; float ln = b.ln; float Z(float u) => Mathf.Lerp(-ln, ln, u); float Half(float u) { float x = Mathf.Clamp01(u) * 24f; int i = Mathf.Min(23, (int)x); return Mathf.Lerp(b.half[i], b.half[i + 1], x - i); }
        void Box(string n, Vector3 at, Vector3 size, float yaw = 0f) { var g = new GameObject(n); g.transform.SetParent(transform, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); g.AddComponent<BoxCollider>().size = size; rails.Add(g); }
        for (int i = 0; i < 12; i++) { float z0 = Z(i / 12f), z1 = Z((i + 1) / 12f), w = Mathf.Max(0.25f, (Half(i / 12f) + Half((i + 1) / 12f)) / 2f); float y = (z0 + z1) / 2f < Step ? D + 0.42f : D; Box("Deck", new Vector3(0, y / 2f - 0.35f, (z0 + z1) / 2f), new Vector3(w * 2f, y + 0.7f, z1 - z0 + 0.01f)); }
        Box("Step", new Vector3(0, D + 0.11f, Step + 0.2f), new Vector3(1.1f, 0.22f, 0.36f)); for (int i = 0; i < 18; i++) foreach (int s in new[] { -1, 1 }) { float u0 = i / 18f, u1 = (i + 1) / 18f; Vector3 a = new Vector3(s * Half(u0) * 1.07f, 0, Z(u0)), c = new Vector3(s * Half(u1) * 1.07f, 0, Z(u1)), m = (a + c) / 2f; float top = b.sheer[Mathf.RoundToInt((u0 + u1) * 12f)] + (u0 < 0.33f ? 0.45f : 0.1f); m.y = (top + 0.6f) / 2f; Box("Rail", m, new Vector3(0.14f, top - 0.6f, (c - a).magnitude + 0.06f), Quaternion.LookRotation(c - a).eulerAngles.y); } Box("Stern Rail", new Vector3(0, 1.5f, -ln - 0.12f), new Vector3(Half(0) * 2.1f, 1.8f, 0.14f));
        foreach (var p in plan.props) { if (p.k == "coil" || p.k == "lamp") continue; float h = p.k == "mast" ? 6f : p.k == "wheel" ? 1.7f : p.k == "hatch" ? 0.3f : string.IsNullOrEmpty(p.k) ? 3f : Mathf.Max(0.45f, p.y), y = p.z < Step ? D + 0.42f : D, wx = p.r > 0f ? p.r * 1.8f : p.hx * 2f, wz = p.r > 0f ? p.r * 1.8f : p.hz * 2f; Box("On deck: " + p.k, new Vector3(p.x, y + h / 2f, p.z), new Vector3(wx, h, wz)); }
    }
    void Row(float dt)
    {
        if (oars.Count == 0) return; float on = boat.sail < 0.05f && Mathf.Abs(boat.v) > 0.25f && !boat.anchor ? 1f : 0f; row += (on - row) * Mathf.Min(1f, dt * 3f); foreach (var o in oars) { float a = Time.time * 3f + o.ph; o.t.localRotation = Quaternion.AngleAxis(o.s * (0.35f * Mathf.Sin(a) * row - 0.95f * (1f - row)) * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(o.s * (row * (-0.36f + 0.2f * Mathf.Cos(a)) + 0.10f * (1f - row)) * Mathf.Rad2Deg, Vector3.forward); }
    }

    // ---------- on the slip ---------- 0 is a keel, 1 is a ship. Only what's below the line is there yet
    float built = 1f; GameObject staging;
    void Built(float k)
    {
        built = k; float y = k >= 1f ? 1e5f : Mathf.Lerp(-1.1f, 11.5f, k), w = transform.position.y; foreach (var m in dyed) if (m.HasProperty("_Cut")) m.SetFloat("_Cut", k >= 1f ? 1e5f : w + y); foreach (var g in worn) if (g != null) foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = k >= 1f ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        void See(Transform t, float from) { if (t != null) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.enabled = y > from; } See(wheel, 2.6f); See(lamp, 3.9f); See(flag, mastTop); if (bed != null) bed.SetActive(y > 1.4f); if (plate != null) See(plate.transform, 1.5f); if (k >= 1f && staging != null) { Destroy(staging); staging = null; }
    }

    // ---------- his board on the pier ----------
    sealed class Yard9 { public GameObject g; public LuminarUsePoint u; } Yard9[] yards; LuminarInteractor told;
    void Boards()   // put up when there's a knight to read them (nothing in the built world to change)
    {
        var k = LuminarKnight.Main; var i9 = k != null ? k.interactions : null; if (i9 == null || i9 == told || All9() == null) return; told = i9;
        if (yards == null) { yards = new Yard9[berths.Length]; for (int i = 0; i < berths.Length; i++) { var g = LuminarHuntArt.Put("The shipwright's board", transform.parent, BoardMesh()); g.transform.position = berths[i].land; var p = g.AddComponent<LuminarShipPoint>(); p.ship = this; p.what = "yard"; p.which = i; var u = g.AddComponent<LuminarUsePoint>(); u.action = LuminarUsePoint.ActionKind.Talk; u.verb = "Call over"; u.label = "the shipwright"; u.reach = 2.2f; u.custom = p; g.SetActive(false); yards[i] = new Yard9 { g = g, u = u }; } }
        foreach (var y in yards) i9.AddPoint(y.u);
        // the two who know a word for a ship
        foreach (var u in FindObjectsByType<LuminarUsePoint>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { string w = u.label == "Zebulun of the Haven" ? "ploion" : u.label == "The keeper of Lantern Rock" ? "naus" : null; if (w == null || u.custom != null) continue; var p = u.gameObject.AddComponent<LuminarShipPoint>(); p.ship = this; p.what = "word:" + w; u.custom = p; }
    }
    // stood on the planks once he's near enough for the pier to be there
    int stood; void Stood()
    {
        if (yards == null) return; Vector3 me = LuminarKnight.Main.transform.position; for (int i = 0; i < yards.Length; i++)
        {
            var g = yards[i].g; if (g == null || g.activeSelf) continue; Vector3 land = berths[i].land; if ((me - land).sqrMagnitude > 60f * 60f) continue; Vector3 out9 = berths[i].at - land; out9.y = 0f; out9.Normalize(); Vector3 side = Vector3.Cross(Vector3.up, out9);
            foreach (float d in new[] { 2.4f, -2.4f, 1.9f, -1.9f, 1.3f, -1.3f }) if (Physics.Raycast(land + side * d - out9 * 0.5f + Vector3.up * 1.6f, Vector3.down, out RaycastHit h, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.point.y - land.y) < 0.3f && !Physics.CheckSphere(h.point + Vector3.up * 0.9f, 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { g.transform.SetPositionAndRotation(h.point, Quaternion.LookRotation(-out9)); g.SetActive(true); break; }
            if (!g.activeSelf && (me - land).sqrMagnitude < 12f * 12f && ++stood > 3) { g.transform.SetPositionAndRotation(land + side * 1.2f - out9 * 1.2f, Quaternion.LookRotation(-out9)); g.SetActive(true); }   // (no clear planks found: beside where he steps off, then. He must always be there to call)
        }
    }
    static Mesh BoardMesh() => LuminarHuntArt.Keep("The shipwright's board", () =>
    {
        const int oak = 0x8a6236, dark = 0x5a3a1e, page = 0xe8dcb8, ink = 0x5a4632, steel = 0x7a828a; var s = new LuminarHuntArt.Shape(); foreach (int q in new[] { -1, 1 }) s.Box(oak, new Vector3(q * 0.52f, 0.78f, 0f), new Vector3(0.08f, 1.56f, 0.08f)).Box(dark, new Vector3(q * 0.52f, 0.05f, 0f), new Vector3(0.14f, 0.10f, 0.5f)); s.Box(oak, new Vector3(0f, 1.15f, 0f), new Vector3(1.1f, 0.78f, 0.05f)).Box(dark, new Vector3(0f, 1.58f, 0f), new Vector3(1.24f, 0.07f, 0.16f)).Box(page, new Vector3(-0.10f, 1.16f, 0.032f), new Vector3(0.72f, 0.56f, 0.01f));
        for (int i = 0; i < 8; i++) { float a = i / 8f, b = (i + 1) / 8f; float H(float u) => 0.95f + 0.10f * (2f * u - 1f) * (2f * u - 1f); Vector3 p = new Vector3(-0.40f + 0.60f * a, H(a), 0.040f), q = new Vector3(-0.40f + 0.60f * b, H(b), 0.040f); s.Box(ink, (p + q) / 2f, new Vector3((q - p).magnitude + 0.005f, 0.014f, 0.006f), new Vector3(0f, 0f, Mathf.Atan2(q.y - p.y, q.x - p.x) * Mathf.Rad2Deg)); } s.Box(ink, new Vector3(-0.10f, 1.06f, 0.040f), new Vector3(0.60f, 0.014f, 0.006f)).Box(ink, new Vector3(-0.10f, 1.22f, 0.040f), new Vector3(0.014f, 0.34f, 0.006f)).Box(ink, new Vector3(0.02f, 1.24f, 0.040f), new Vector3(0.014f, 0.32f, 0.006f), new Vector3(0f, 0f, 32f));
        s.Rod(oak, new Vector3(0.40f, 1.16f, 0.06f), 0.014f, 0.014f, 0.30f).Box(steel, new Vector3(0.40f, 1.30f, 0.06f), new Vector3(0.13f, 0.055f, 0.05f)); s.Box(dark, new Vector3(0.1f, 0.17f, 0.10f), new Vector3(0.52f, 0.24f, 0.26f)).Rod(oak, new Vector3(0.1f, 0.40f, 0.10f), 0.014f, 0.014f, 0.5f, new Vector3(0f, 0f, 90f)); return s;
    });
    void Word(string id, LuminarUsePoint at, LuminarInteractor who)   // Zebulun's, and the lamp-keeper's
    {
        var b = P.BodyOf(id); var l = new List<string>(at.lines ?? new string[0]); bool had = P.Knows(b); if (!had) { l.Add(id == "naus" ? $"“You want the word for the big ones? {b.greek}. {b.said}. Long as a street. Tell your shipwright, he'll know.”" : $"“My fathers called a proper ship {b.greek}. {b.said}. Say it to your shipwright and watch his face.”"); }
        who.Say(at.label, l.ToArray(), had ? null : (Action)(() => { LuminarStory.Flags.Add("ship:word:" + id); Banner(b.greek, $"{b.said}: {b.means}", b.verse, b.where); LuminarHuntSound.Play("good", 0.5f); LuminarJournal.Write("ship:word:" + id, "The southern sea", $"A word to take to the shipwright: {b.greek}, {b.said}, {b.means}."); }));
    }
    // a part from a chest out on the isles is his for good, whenever he opened it
    float lookIn; void Found()
    {
        if ((lookIn -= Time.deltaTime) > 0f) return; lookIn = 0.7f; if (LuminarKnight.Main == null) return; Boards(); Stood(); Won(); foreach (var (isle, part) in P.Chests) { if (LuminarStory.Flags.Contains("ship:own:" + part) || !LuminarDungeon.Has("sea", "chest:" + isle)) continue; P.Own(part); var p = P.Of(part); Banner(p.name, "And under the gold, something for your ship. The shipwright will fit it.", "", ""); LuminarJournal.Write("ship:" + part, "The southern sea", $"In a sea-chest I found something for the ship: {p.name}. The shipwright can fit it."); return; }
    }

    void Won()   // thirty stars on the Surfer's Road (LuminarSurfRoad)
    {
        if (!LuminarStory.Flags.Contains("surf:road:30") || LuminarStory.Flags.Contains("ship:own:sail_wave")) return; P.Own("sail_wave"); Banner("The Rolling Swell", "A sail with a wave on it, for a rider who sails to his waves. The shipwright will bend it on.", "", ""); LuminarJournal.Write("ship:sail_wave", "The southern sea", "Thirty stars on the Surfer's Road, and a sail to show for it: the Rolling Swell. The shipwright can fit it.");
    }

    // ---------- talking to him ----------
    enum Page { Shut, Parts, Body, Name, Build } Page page; static int shutAt = -9; static LuminarShip yard; public static bool YardOpen => (yard != null && yard.page != Page.Shut) || Time.frameCount <= shutAt + 1;   // (still open for the press that shut it)
    int slot; string pick, note = ""; bool first; Vector2 scroll; CursorLockMode lockWas; bool seenWas; Transform gaze; float backY, highY, aside, spin, yawY, t9, knock; Transform eyeY; int opened; readonly LuminarNaming letters = new LuminarNaming("", P.Clean);
    IEnumerator Shipwright(int i, LuminarInteractor who)
    {
        var k = who.GetComponent<LuminarKnight>(); if (k == null || page != Page.Shut || he != Where.Off) yield break; if (k.Carrying) { LuminarJournal.Toast("Put down what you're carrying first."); yield break; } busy = true; who.ExternalLock = true; yield return Dark(); actor = who; knight = k; if (k.Hunt != null) k.Hunt.PutAway(); if (Alongside(4f) != berths[i]) { Moor(i); if (dinghy != null) dinghy.gameObject.SetActive(false); Remember(); }
        orbit = k.orbit; if (gaze == null) gaze = new GameObject("The view of her").transform; if (orbit != null) { eyeY = orbit.target; backY = orbit.distance; highY = orbit.pivotHeight; aside = orbit.shoulder; orbit.target = gaze; orbit.pivotHeight = 0f; orbit.focus = null; } Vector3 to = berths[i].land - berths[i].at; yawY = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        lockWas = Cursor.lockState; seenWas = Cursor.visible; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; yard = this; first = P.Name == ""; was = P.Fitted[0]; pick = was; slot = 0; string sold = Sell(); note = sold; opened = Time.frameCount; Turn(first ? Page.Body : Page.Parts); note = sold; spin = 0f; Gaze(99f); veilTo = 0f; busy = false;
    }
    string was; void Turn(Page p) { letters.Listen(p == Page.Name); page = p; scroll = Vector2.zero; note = ""; GUI.Fresh(); }
    void Cast()   // done with him
    {
        if (page == Page.Shut) return; letters.Listen(false); page = Page.Shut; shutAt = Time.frameCount; if (built < 1f) Built(1f); Dress(); if (orbit != null && eyeY != null) { orbit.target = eyeY; orbit.distance = backY; orbit.pivotHeight = highY; orbit.shoulder = aside; eyeY = null; if (knight != null) orbit.Face(knight.transform.eulerAngles.y); } Cursor.lockState = lockWas; Cursor.visible = seenWas; StartCoroutine(LetGo(actor)); if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }
    static IEnumerator LetGo(LuminarInteractor a) { yield return null; yield return null; if (a != null) a.ExternalLock = false; }
    string Sell() { var l = P.Hold; if (l.Count == 0 || knight == null) return ""; int g = P.HoldWorth(P.Fitted); knight.gold += g; P.Empty(); LuminarHuntSound.Play("coin", 0.5f); return $"{l.Count} fish sold for {g} gold."; }
    int Price(P.Body b) => first || b.id == was ? 0 : b.cost;

    void YardKeys()
    {
        if (page == Page.Shut) return; if (knight == null || !knight.Health.Alive) { Cast(); return; } Gaze(Time.deltaTime); if (page == Page.Build) { Raise(Time.deltaTime); return; } if (Time.frameCount <= opened + 1 || LuminarMenu.IsOpen) return;
        var k = Keyboard.current; var g = Gamepad.current; bool back = (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame); if (page == Page.Name) { if (back) Turn(Page.Body); else if (letters.Keys()) Finish(); return; } if (back) { if (page == Page.Body && !first) { Try(was); Turn(Page.Parts); } else Cast(); return; }
        if (page == Page.Parts) { int d = (g != null && g.rightShoulder.wasPressedThisFrame ? 1 : 0) - (g != null && g.leftShoulder.wasPressedThisFrame ? 1 : 0); if (d != 0) { slot = (slot + d + P.Slots.Length + 1) % (P.Slots.Length + 1); scroll = Vector2.zero; note = ""; GUI.Fresh(); } }
    }
    void Try(string body) { pick = body; Dress(P.With(P.Fitted, "body", body), P.Name); }
    // the eye goes round her: to her bow for a carving, her stern for her name, and right round while she's building
    void Gaze(float dt)
    {
        if (orbit == null || eyeY == null) return; spin += dt > 50f ? 0f : dt; bool wide = page == Page.Build, bow = page == Page.Parts && slot < P.Slots.Length && P.Slots[slot].id == "figure", stern = page == Page.Name; float a = yawY + (bow ? -48f : stern ? 52f : -35f) + (wide ? Mathf.Sin(spin * 0.35f) * 34f : 6f * Mathf.Sin(spin * 0.22f)), far = (bow || stern ? 9.5f : 17f) + Mathf.Max(0f, LN - 5.6f) * 2f, u = 1f - Mathf.Exp(-dt * 2.6f);
        // (yawY looks from the sea to the pier; her bow is to the right of that at both piers)
        Vector3 at = transform.TransformPoint(new Vector3(0f, bow ? 2.2f : stern ? 1.6f : wide ? 4.2f : 3.6f, bow ? LN : stern ? -LN : 0f)); gaze.position = Vector3.Lerp(gaze.position, at, dt > 50f ? 1f : u); orbit.Drift(a, dt > 50f ? 1f : u, 7f, dt > 50f ? 1f : u); orbit.distance = Mathf.Lerp(orbit.distance, far, dt > 50f ? 1f : u); orbit.shoulder = Mathf.Lerp(orbit.shoulder, wide ? 0f : bow || stern ? -2.6f : -5f, dt > 50f ? 1f : u);
    }

    void Finish()   // her name's given: paint it on, or lay the keel
    {
        string n = P.Clean(letters.text).Trim(); if (n == "") { note = "She needs a name first."; return; } var b = P.BodyOf(pick); int cost = Price(b); if (knight.gold < cost) { note = $"You need {cost - knight.gold} more gold for her."; return; } knight.gold -= cost; P.Name = n; P.Fitted = P.With(P.Fitted, "body", pick); bool same = pick == was && !first; was = pick; Dress(); if (LuminarGame.Current != null) LuminarGame.Current.Save();
        if (same) { Turn(Page.Parts); Banner(n, "The paint's still wet.", "", ""); LuminarHuntSound.Play("wood", 0.5f); return; }
        Turn(Page.Build); t9 = 0f; knock = 0.3f; Built(0f); if (staging != null) Destroy(staging); staging = new GameObject("The staging"); staging.transform.SetParent(transform, false); staging.AddComponent<MeshFilter>().sharedMesh = One("Staging", frame.staging); staging.AddComponent<MeshRenderer>().sharedMaterial = paint; Say(n + ". He writes it on a board and nails it up where he can see it."); sayT = 5f;
    }
    void Raise(float dt)
    {
        t9 += dt; float k = Mathf.Min(1f, t9 / 9.5f), e = k < 0.45f ? k / 0.45f * 0.32f : 0.32f + (k - 0.45f) / 0.55f * 0.68f; Built(Mathf.Min(0.999f, e)); if ((knock -= dt) < 0f) { knock = 0.16f + UnityEngine.Random.value * 0.30f; LuminarHuntSound.Play("wood", 0.25f + UnityEngine.Random.value * 0.25f); } if (t9 < 10.3f) return;
        Built(1f); LuminarHuntSound.Play("water", 0.8f); LuminarHuntSound.Play("good", 0.5f); for (int i = -4; i < 5; i += 2) foreach (int s in new[] { -1, 1 }) Spray(transform.TransformPoint(new Vector3(s * 2f, 0.3f, i)), 8, 1.8f, 4f); var b = P.BodyOf(wears[0]); string line = ""; foreach (var w in P.Words) if (w.greek == P.Name) line = $"{w.said}, {w.means}.  "; Banner(P.Name, line + $"{b.greek}, {b.means}.", b.verse, b.where);
        LuminarJournal.Write("ship:name:" + P.Name, "The southern sea", $"The shipwright built her, and she has a name now: {P.Name}."); if (first) { first = false; Cast(); Say("She's yours. South is open water."); sayT = 6f; } else Turn(Page.Parts);
    }

    // ---------- his page ----------
    static GUIStyle yTitle, yText, ySmall, yHead, yButton, yOn; static readonly Color Ink9 = new Color(0.96f, 0.92f, 0.83f), Gold9 = new Color(0.90f, 0.72f, 0.34f), Box9 = new Color(0.17f, 0.145f, 0.12f);
    static void YardStyles() { if (yTitle != null) return; GUIStyle S9(int size, Color c, bool bold) { var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, wordWrap = true, richText = true, alignment = TextAnchor.MiddleLeft }; s.normal.textColor = c; return s; } yTitle = S9(34, Gold9, true); yText = S9(22, Ink9, false); ySmall = S9(18, new Color(0.84f, 0.79f, 0.69f), false); yHead = S9(23, Ink9, true); yButton = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true }; yOn = new GUIStyle(yButton) { fontStyle = FontStyle.Bold }; yOn.normal.textColor = new Color(1f, 0.85f, 0.45f); }
    void YardPage(float W)
    {
        YardStyles(); Rect p = new Rect(40, 40, 860, 1000); Fill(p, new Color(0.08f, 0.07f, 0.06f, 0.95f)); Fill(new Rect(p.x, p.y, p.width, 4), Gold9); Rect b = new Rect(p.x + 32, p.y + 20, p.width - 64, p.height - 36); var eq = P.Fitted; int gold = knight.gold;
        if (page == Page.Parts)
        {
            GUI.Label(new Rect(b.x, b.y, b.width - 200, 50), P.Name == "" ? "Your ship" : P.Name, yTitle); GUI.Label(new Rect(b.x, b.y + 52, b.width, 64), note != "" ? note : $"“What'll it be?”   You have {gold} gold.", yText); GUI.Label(new Rect(b.x, b.y + 116, b.width, 36), P.Tell(eq), ySmall);
            GUI.Tabs(true); if (GUI.Button(new Rect(b.xMax - 170, b.y + 2, 170, 48), "Cast off", yButton)) { Cast(); return; } float w = b.width / (P.Slots.Length + 1); for (int i = 0; i <= P.Slots.Length; i++) if (GUI.Button(new Rect(b.x + i * w, b.y + 160, w - 8, 48), i == P.Slots.Length ? "Diving" : P.Slots[i].name, i == slot ? yOn : yButton) && i != slot) { slot = i; scroll = Vector2.zero; note = ""; GUI.Fresh(); } GUI.Tabs(false);
            if (slot == P.Slots.Length) { GearPage(b); return; } var l = Array.FindAll(P.Parts, q => q.slot == P.Slots[slot].id); Rect view = new Rect(b.x, b.y + 222, b.width, b.height - 300); scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, view.width - 22, l.Length * 134f)); for (int i = 0; i < l.Length; i++)
            {
                var q = l[i]; Rect r = new Rect(0, i * 134f, view.width - 28, 124); bool own = P.Owns(q), on = P.In(eq, q.slot) == q.id; Fill(r, Box9); if (on) Fill(new Rect(r.x, r.y, 5, r.height), Gold9); float x = r.x + 18; if (q.color >= 0) { Fill(new Rect(x, r.y + 30, 50, 50), Hex(q.color)); if (q.trim > 0) Fill(new Rect(x, r.y + 70, 50, 10), Hex(q.trim)); x += 66; }
                string more = (q.speed > 0 ? $"Speed +{q.speed:0}.  " : "") + (q.accel > 0 ? $"Pick-up +{q.accel:0}.  " : "") + (q.handling > 0 ? $"Handling +{q.handling * 100f:0}.  " : ""); GUI.Label(new Rect(x, r.y + 6, r.width - 210 - (x - r.x), 34), q.name, yHead); GUI.Label(new Rect(x, r.y + 40, r.width - 210 - (x - r.x), 78), q.desc + "  " + more + (!own && q.found != null ? "\n" + q.found + "." : ""), ySmall);
                if (GUI.Button(new Rect(r.xMax - 180, r.y + 34, 168, 56), on ? "Fitted" : own ? "Fit" : q.found != null ? "Find it" : $"{q.cost} gold", on ? yOn : yButton)) { if (!own) { if (q.found != null) { note = q.found + "."; continue; } if (gold < q.cost) { note = $"You need {q.cost - gold} more gold."; continue; } knight.gold -= q.cost; P.Own(q.id); LuminarHuntSound.Play("coin", 0.5f); } P.Fitted = P.With(eq, q.slot, q.id); eq = P.Fitted; note = q.slot == "engine" && P.RigOf(eq) != q.id ? "A skiff carries one mast. He'll keep this one in the shed for you." : ""; Dress(); LuminarHuntSound.Play("wood", 0.4f); }
            }
            GUI.EndScrollView(); if (GUI.Button(new Rect(b.x, b.yMax - 62, b.width, 56), "Rebuild her, or give her another name", yButton)) { pick = was = eq[0]; Turn(Page.Body); }
        }
        else if (page == Page.Body)
        {
            GUI.Label(new Rect(b.x, b.y, b.width, 50), "The shipwright's yard", yTitle); GUI.Label(new Rect(b.x, b.y + 54, b.width, 96), note != "" ? note : first ? "“You've been out in her all this while, and she hasn't got a name? Sit down. We'll do this properly.”" : $"“Want her different, do you? Say the word and I'll build it.”   You have {gold} gold.", yText);
            for (int i = 0; i < P.Bodies.Length; i++)
            {
                var q = P.Bodies[i]; Rect r = new Rect(b.x, b.y + 162 + i * 158f, b.width, 148); bool k = P.Knows(q), on = pick == q.id; Fill(r, Box9); if (on) Fill(new Rect(r.x, r.y, 5, r.height), Gold9); GUI.Label(new Rect(r.x + 20, r.y + 8, r.width - 220, 40), k ? $"{q.greek}   {q.said}, {q.means}" : "A word you haven't learned", yHead); GUI.Label(new Rect(r.x + 20, r.y + 48, r.width - 220, 94), k ? q.desc : q.from + ".", ySmall);
                if (GUI.Button(new Rect(r.xMax - 186, r.y + 46, 172, 58), !k ? "Learn it" : on ? "This one" : Price(q) > 0 ? Price(q) + " gold" : "Choose", on ? yOn : yButton)) { if (!k) note = q.from + ", and he'll teach you the word."; else { note = ""; if (!on) { Try(q.id); LuminarHuntSound.Play("wood", 0.4f); } } }
            }
            if (GUI.Button(new Rect(b.x, b.yMax - 62, b.width * 0.62f, 56), pick == was && !first ? "Same body, new name" : "Next: her name", yOn)) { int c = Price(P.BodyOf(pick)); if (gold < c) note = $"You need {c - gold} more gold for her."; else { letters.text = P.Name; Turn(Page.Name); } } if (GUI.Button(new Rect(b.x + b.width * 0.64f, b.yMax - 62, b.width * 0.36f, 56), "Never mind", yButton)) { if (first) Cast(); else { Try(was); Turn(Page.Parts); } }
        }
        else if (page == Page.Name)
        {
            GUI.Label(new Rect(b.x, b.y, b.width, 46), "What's her name?", yTitle); GUI.Label(new Rect(b.x, b.y + 46, b.width, 34), note != "" ? note : "He has the brush ready.", ySmall); if (letters.Draw(new Rect(b.x, b.y + 84, b.width, 440), pick == was && !first ? "Paint it" : "Build her", 64f)) { Finish(); return; }
            float y = b.y + 524; GUI.Label(new Rect(b.x, y, b.width, 30), "Greek you've learned out on the sea", ySmall); y += 32; int n = 0; float w3 = b.width / 3f; void Chip(string t, string m) { if (GUI.Button(new Rect(b.x + n % 3 * w3, y + n / 3 * 46f, w3 - 8, 42), m == null ? t : $"{t}  ({m})", yButton)) letters.text = P.Clean(t); n++; }
            foreach (var q in P.Words) if (n < 15 && LuminarStory.Flags.Contains("sea:seen:" + q.place)) Chip(q.greek, q.means); if (n == 0) { GUI.Label(new Rect(b.x, y, b.width, 56), "None yet. There's a word to keep at every isle, and you can come back and rename her.", ySmall); y += 58; } else y += (n + 2) / 3 * 46f + 6; GUI.Label(new Rect(b.x, y, b.width, 28), "Or one of these", ySmall); y += 30; n = 0; foreach (var q in new[] { "Good Hope", "Morning Star", "Ebenezer", "Fair Wind", "Restful Knight", "Galilee" }) Chip(q, null);
        }
    }
}
