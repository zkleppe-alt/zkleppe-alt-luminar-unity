using System.Collections.Generic;
using UnityEngine;

// The companion's body, built in code from rounded parts (the browser's pets.js and steeds.js, each built as itself):
//  - the Lion (faithful): a cub, a young lion, the lion. Long and low in the back, a mane ruff round the head, heavy paws,
//    a tufted tail; it bounds rather than trots.
//  - the Dove (grace): a dove, a falcon, the Great Dove. An egg of a body, a puffed breast, a small head and beak, two
//    broad wings and a fanned tail; the small ones fly at your shoulder, the Great Dove waddles and takes wing.
//  - the Turtle (steadfast): a turtle, a tortoise, the Sea Dragon. A domed shell; the dragon a serpent of eight scaled
//    segments that ripple as it goes, a fin crest, four flippers, a tall neck and a horned head.
//  - the Unicorn: a white horse with a spiral horn, a flowing mane and gilt hooves.
// It moves its own joints each frame from the LuminarSteed it rides on (legs, wings, segments, tail, a breathing idle).
public sealed class LuminarCompanionBody : MonoBehaviour
{
    public string line; public int form;
    public Transform saddle;
    readonly List<(Transform hip, Transform knee, float off)> legs = new List<(Transform, Transform, float)>();
    readonly List<Transform> wings = new List<Transform>(), segs = new List<Transform>();
    Transform body, head, tail; Vector3 bodyRest; float phase, flap; LuminarSteed steed;
    static readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();

    internal static Material M(Color c)
    {
        if (mats.TryGetValue(c, out var m) && m != null) return m;
        var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        m = new Material(sh) { color = c };
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
        return mats[c] = m;
    }
    static Transform G(string n, Transform p, Vector3 at) { var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = at; return t; }
    static Transform P(PrimitiveType k, Transform p, Vector3 at, Vector3 size, Color c, Vector3 rot = default)
    {
        var go = GameObject.CreatePrimitive(k); go.name = k.ToString();
        var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
        go.transform.SetParent(p, false); go.transform.localPosition = at; go.transform.localScale = size; go.transform.localEulerAngles = rot;
        go.GetComponent<Renderer>().sharedMaterial = M(c);
        return go.transform;
    }
    static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out Color c); return c; }

    // the seat height (m) for each final form, and the size of the follower
    public static float Scale(string line, int form) =>
        line == "faithful" ? new[] { 0.45f, 0.72f, 1f }[form] : line == "grace" ? new[] { 0.32f, 0.42f, 1f }[form] : line == "steadfast" ? new[] { 0.45f, 0.7f, 1f }[form] : 1f;

    public void Build(string ln, int fm)
    {
        line = ln; form = fm; steed = GetComponent<LuminarSteed>();
        body = G("Body", transform, Vector3.zero);
        if (Painted()) { if (line == "steadfast" && form == 2) body.localPosition = Vector3.down * 0.22f; if (Barded(form)) PaintedBarding(); bodyRest = body.localPosition; return; }
        if (line == "faithful") Lion();
        else if (line == "grace") Bird();
        else if (line == "steadfast") { if (form < 2) Turtle(); else Dragon(); }
        else Unicorn();
        if (form == 2 && LuminarStory.Flags.Contains("barding:seraph") && LuminarStory.Flags.Contains("barding:wear")) Barding();
        float s = Scale(line, form);
        body.localScale = Vector3.one * s;
        bodyRest = body.localPosition;
    }

    // ---------- the artist's own (batch 8, Jan 1 2027; Tools/art/foes/pets.py): head, trunk, legs with their knees, tail, wings and the saddle, each on its joint, at their true size ----------
    bool drawn; Vector3 tailRest, wingScale = Vector3.one; readonly List<Renderer> wingSkins = new List<Renderer>();
    static string Drawn(string line, int form) => line == "faithful" ? new[] { "cub", "young", "lion" }[form] : line == "grace" ? new[] { "dove", "falcon", "great" }[form] : line == "steadfast" ? new[] { "turtle", "tortoise", "dragon" }[form] : "unicorn";
    bool Painted()
    {
        var art = LuminarPaintedFoe.Whole("p_" + Drawn(line, form)); if (art == null) return false; drawn = true; var by = new Dictionary<string, Transform>();
        Vector3 At(string n) { var p = art.parts.Find(q => q.name == n); return p != null ? p.at : Vector3.zero; } Transform Of(string n) { string up = n.Length == 3 && n[2] == '2' ? n.Substring(0, 2) : null; if (n == "body" || n == "saddle") return body; if (by.TryGetValue(n, out var had)) return had; return by[n] = up != null ? G("Knee", Of(up), At(n) - At(up)) : G(n, body, At(n)); }
        foreach (var p in art.parts) { var g = new GameObject(p.name); g.transform.SetParent(Of(p.name), false); g.AddComponent<MeshFilter>().sharedMesh = p.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = art.skin; if (p.name[0] == 'w') wingSkins.Add(r); }
        head = by.TryGetValue("hd", out var h) ? h : null; tail = by.TryGetValue("tail", out var t) ? t : null; bool cat = line == "faithful", horse = line == "unicorn", sea = line == "steadfast" && form == 2;
        foreach (var (n, off) in cat ? new[] { ("fl", 0.5f), ("fr", 0.58f), ("hl", 0f), ("hr", 0.08f) } : horse ? new[] { ("fl", 0.25f), ("fr", 0.75f), ("hl", 0f), ("hr", 0.5f) } : line == "grace" ? new[] { ("fl", 0f), ("fr", 0.5f) } : new[] { ("fl", 0.5f), ("fr", 0f), ("hl", 0f), ("hr", 0.5f) })
            if (by.TryGetValue(n, out var hip)) legs.Add((hip, by.TryGetValue(n + "2", out var knee) ? knee : sea ? null : G("Knee", hip, Vector3.zero), off));
        foreach (string n in new[] { "wR", "wL" }) if (by.TryGetValue(n, out var w)) wings.Add(w);   // (his right first, out to +x)
        var seat = art.parts.Find(q => q.name == "saddle"); if (seat != null) { float lo = 9f, hi = -9f, z0 = 9f, z1 = -9f; foreach (var v in seat.mesh.vertices) { lo = Mathf.Min(lo, v.y); hi = Mathf.Max(hi, v.y); z0 = Mathf.Min(z0, v.z); z1 = Mathf.Max(z1, v.z); } float top = seat.at.y + Mathf.Lerp(lo, hi, 0.85f); saddle = G("Saddle", transform, new Vector3(0, top - 0.33f, seat.at.z + (z0 + z1) / 2f)); }   // (where the rider's feet hang to, as before)
        return true;
    }
    void PaintedBarding()
    {
        float y = saddle != null ? saddle.localPosition.y + 0.02f : 1f, half = line == "steadfast" ? 0.5f : 0.36f; Color goldC = H("#e2b84a"), whiteC = H("#f6f4ee");
        foreach (int sd in new[] { -1, 1 }) { P(PrimitiveType.Cube, body, new Vector3(sd * half, y - 0.02f, -0.42f), new Vector3(0.03f, 0.40f, 0.5f), whiteC); P(PrimitiveType.Cube, body, new Vector3(sd * (half + 0.005f), y - 0.22f, -0.42f), new Vector3(0.035f, 0.06f, 0.52f), goldC); }
        if (line != "grace") foreach (int sd in new[] { -1, 1 }) { var w = G(sd < 0 ? "Seraph Wing L" : "Seraph Wing R", body, new Vector3(sd * (half - 0.05f), y + 0.3f, -0.2f)); w.localEulerAngles = new Vector3(-20f, sd * 25f, sd * -35f); P(PrimitiveType.Sphere, w, new Vector3(sd * 0.22f, 0.12f, -0.05f), new Vector3(0.5f, 0.06f, 0.26f), whiteC); P(PrimitiveType.Sphere, w, new Vector3(sd * 0.4f, 0.22f, -0.12f), new Vector3(0.3f, 0.05f, 0.18f), whiteC); }
    }

    void Leg(Transform p, Vector3 hipAt, float upper, float lower, float w, Color c, Color foot, float off, bool paw)
    {
        var hip = G("Hip", p, hipAt);
        P(PrimitiveType.Capsule, hip, new Vector3(0, -upper / 2f, 0), new Vector3(w, upper / 2f, w), c);
        var knee = G("Knee", hip, new Vector3(0, -upper, 0));
        P(PrimitiveType.Capsule, knee, new Vector3(0, -lower / 2f, 0), new Vector3(w * 0.8f, lower / 2f, w * 0.8f), c);
        P(PrimitiveType.Sphere, knee, new Vector3(0, -lower, 0.03f), paw ? new Vector3(w * 1.25f, w * 0.7f, w * 1.5f) : new Vector3(w * 0.9f, w * 0.5f, w * 1.0f), foot);
        legs.Add((hip, knee, off));
    }

    void Lion()
    {
        Color coat = H("#d8a050"), pale = H("#f0c878"), dark = H("#a8702a"), mane = H("#7a3a12");
        P(PrimitiveType.Sphere, body, new Vector3(0, 0.86f, -0.05f), new Vector3(0.6f, 0.53f, 1.3f), coat);
        P(PrimitiveType.Sphere, body, new Vector3(0, 0.9f, 0.45f), new Vector3(0.72f, 0.72f, 0.8f), coat);
        P(PrimitiveType.Sphere, body, new Vector3(0, 0.9f, -0.6f), new Vector3(0.65f, 0.63f, 0.69f), coat);
        P(PrimitiveType.Sphere, body, new Vector3(0, 0.68f, 0f), new Vector3(0.45f, 0.22f, 1.05f), pale);
        if (form > 0) P(PrimitiveType.Sphere, body, new Vector3(0, 1.08f, 0.62f), new Vector3(0.8f, 0.8f, 0.66f) * (form == 2 ? 1f : 0.7f), mane);
        head = G("Head", body, new Vector3(0, 1.24f, 0.9f));
        if (form > 0) P(PrimitiveType.Sphere, head, new Vector3(0, 0.02f, -0.06f), new Vector3(0.78f, 0.74f, 0.5f) * (form == 2 ? 1f : 0.72f), mane);
        P(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.48f, 0.46f, 0.5f), coat);
        P(PrimitiveType.Sphere, head, new Vector3(0, -0.09f, 0.22f), new Vector3(0.27f, 0.2f, 0.25f), pale);
        P(PrimitiveType.Sphere, head, new Vector3(0, -0.04f, 0.34f), new Vector3(0.09f, 0.06f, 0.05f), H("#3a2418"));
        foreach (int sd in new[] { -1, 1 })
        {
            P(PrimitiveType.Sphere, head, new Vector3(sd * 0.11f, 0.07f, 0.22f), Vector3.one * 0.06f, H("#2a1a10"));
            P(PrimitiveType.Sphere, head, new Vector3(sd * 0.17f, 0.22f, -0.02f), new Vector3(0.1f, 0.12f, 0.05f), form == 2 ? dark : coat);
        }
        foreach (var (x, z, front) in new[] { (-0.2f, 0.52f, true), (0.2f, 0.52f, true), (-0.2f, -0.6f, false), (0.2f, -0.6f, false) })
            Leg(body, new Vector3(x, 0.78f, z), 0.42f, 0.32f, 0.19f, coat, pale, front ? (x < 0 ? 0.5f : 0.58f) : (x < 0 ? 0f : 0.08f), true);
        tail = G("Tail", body, new Vector3(0, 0.98f, -0.95f));
        P(PrimitiveType.Capsule, tail, new Vector3(0, 0, -0.35f), new Vector3(0.07f, 0.36f, 0.07f), coat, new Vector3(90, 0, 0));
        P(PrimitiveType.Sphere, tail, new Vector3(0, 0, -0.72f), new Vector3(0.13f, 0.13f, 0.18f), mane);
        tail.localEulerAngles = new Vector3(-25, 0, 0);
        if (form == 2) Saddle(new Vector3(0, 1.12f, -0.08f), H("#2a4a8a"));
    }

    void Bird()
    {
        bool falcon = form == 1;
        Color coat = falcon ? H("#8a6a48") : H("#eeeef4"), wing = falcon ? H("#6a4a2a") : H("#dcdce8"), breast = falcon ? H("#e8d8b8") : H("#ffffff"), beak = falcon ? H("#e8b83a") : H("#e89a9a");
        float lift = form == 2 ? 0.55f : 0f;
        P(PrimitiveType.Sphere, body, new Vector3(0, 0.55f + lift, 0), new Vector3(0.8f, 0.78f, 1.25f), coat);
        P(PrimitiveType.Sphere, body, new Vector3(0, 0.6f + lift, 0.35f), new Vector3(0.66f, 0.7f, 0.6f), breast);
        head = G("Head", body, new Vector3(0, 1.02f + lift, 0.55f));
        P(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.36f, 0.36f, 0.38f), coat);
        P(PrimitiveType.Capsule, head, new Vector3(0, -0.03f, 0.23f), new Vector3(0.07f, 0.09f, 0.07f), beak, new Vector3(90, 0, 0));
        foreach (int sd in new[] { -1, 1 }) P(PrimitiveType.Sphere, head, new Vector3(sd * 0.12f, 0.05f, 0.11f), Vector3.one * 0.06f, H("#1a1410"));
        foreach (int sd in new[] { -1, 1 })
        {
            var w = G(sd < 0 ? "Wing L" : "Wing R", body, new Vector3(sd * 0.3f, 0.72f + lift, 0.08f));
            P(PrimitiveType.Sphere, w, new Vector3(sd * 0.45f, 0, -0.05f), new Vector3(0.95f, 0.07f, 0.6f), wing);
            P(PrimitiveType.Sphere, w, new Vector3(sd * 0.95f, 0, -0.18f), new Vector3(0.6f, 0.05f, 0.42f), wing);
            wings.Add(w);
        }
        tail = G("Tail", body, new Vector3(0, 0.6f + lift, -0.6f));
        P(PrimitiveType.Sphere, tail, new Vector3(0, 0, -0.2f), new Vector3(0.5f, 0.06f, 0.5f), wing);
        foreach (int sd in new[] { -1, 1 }) Leg(body, new Vector3(sd * 0.14f, 0.22f + lift, 0.05f), 0.12f + lift * 0.5f, 0.12f + lift * 0.4f, 0.06f, beak, beak, sd < 0 ? 0f : 0.5f, false);
        if (form == 2) Saddle(new Vector3(0, 1.47f, -0.05f), H("#2a4a8a"));
    }

    void Turtle()
    {
        Color shell = form == 0 ? H("#4a7a3a") : H("#6a5a3a"), skin = form == 0 ? H("#8ab060") : H("#9a8a60"), rim = H("#d8c890");
        P(PrimitiveType.Sphere, body, new Vector3(0, 0.38f, 0), new Vector3(0.95f, 0.55f, 1.15f), shell);
        P(PrimitiveType.Sphere, body, new Vector3(0, 0.25f, 0), new Vector3(0.9f, 0.2f, 1.08f), rim);
        for (int i = 0; i < 5; i++) P(PrimitiveType.Sphere, body, new Vector3((i % 2 == 0 ? 0 : (i < 3 ? -0.22f : 0.22f)), 0.62f, (i - 2) * 0.18f), new Vector3(0.24f, 0.08f, 0.22f), Color.Lerp(shell, rim, 0.25f));
        head = G("Head", body, new Vector3(0, 0.38f, 0.64f));
        P(PrimitiveType.Sphere, head, new Vector3(0, 0.04f, 0.1f), new Vector3(0.28f, 0.26f, 0.34f), skin);
        foreach (int sd in new[] { -1, 1 }) P(PrimitiveType.Sphere, head, new Vector3(sd * 0.09f, 0.1f, 0.22f), Vector3.one * 0.05f, H("#1a1410"));
        foreach (var (x, z, o) in new[] { (-0.36f, 0.35f, 0.5f), (0.36f, 0.35f, 0f), (-0.36f, -0.38f, 0f), (0.36f, -0.38f, 0.5f) })
            Leg(body, new Vector3(x, 0.28f, z), 0.12f, 0.12f, 0.17f, skin, skin, o, true);
        tail = G("Tail", body, new Vector3(0, 0.3f, -0.6f));
        P(PrimitiveType.Sphere, tail, new Vector3(0, 0, -0.08f), new Vector3(0.1f, 0.08f, 0.2f), skin);
    }

    void Dragon()
    {
        Color c0 = H("#17504e"), c1 = H("#2a7a74"), c2 = H("#4aa09a"), fin = H("#123a44"), eye = H("#ffe070");
        for (int i = 0; i < 8; i++)
        {
            float r = Mathf.Lerp(0.62f, 0.22f, i / 7f);
            var sg = G("Segment " + i, body, new Vector3(0, 0.75f, 0.55f - i * 0.38f));
            P(PrimitiveType.Sphere, sg, Vector3.zero, new Vector3(r * 1.15f, r, r * 1.3f), i % 2 == 0 ? c1 : c0);
            P(PrimitiveType.Sphere, sg, new Vector3(0, -r * 0.3f, 0), new Vector3(r * 0.9f, r * 0.5f, r * 1.1f), c2);
            P(PrimitiveType.Cube, sg, new Vector3(0, r * 0.55f, 0), new Vector3(0.04f, r * 0.55f, r * 0.7f), fin, new Vector3(-20, 0, 0));
            segs.Add(sg);
        }
        var fanT = segs[7];
        P(PrimitiveType.Sphere, fanT, new Vector3(0, 0, -0.3f), new Vector3(0.6f, 0.06f, 0.4f), fin);
        // the neck rises from the front and the head looks out
        Transform at = body;
        for (int i = 0; i < 3; i++) P(PrimitiveType.Sphere, body, new Vector3(0, 1.0f + i * 0.35f, 0.75f + i * 0.18f), new Vector3(0.42f, 0.42f, 0.42f) * (1f - i * 0.1f), i % 2 == 0 ? c1 : c0);
        head = G("Head", body, new Vector3(0, 2.0f, 1.25f));
        P(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.44f, 0.38f, 0.6f), c1);
        P(PrimitiveType.Sphere, head, new Vector3(0, -0.1f, 0.28f), new Vector3(0.3f, 0.2f, 0.36f), c2);
        foreach (int sd in new[] { -1, 1 })
        {
            P(PrimitiveType.Sphere, head, new Vector3(sd * 0.15f, 0.08f, 0.18f), Vector3.one * 0.08f, eye);
            P(PrimitiveType.Capsule, head, new Vector3(sd * 0.12f, 0.25f, -0.12f), new Vector3(0.06f, 0.16f, 0.06f), H("#d8d0b0"), new Vector3(-35, 0, sd * 15));
            P(PrimitiveType.Capsule, head, new Vector3(sd * 0.14f, -0.16f, 0.3f), new Vector3(0.025f, 0.14f, 0.025f), fin, new Vector3(20, 0, sd * 40));   // whiskers
        }
        foreach (var (x, z, o) in new[] { (-0.55f, 0.35f, 0f), (0.55f, 0.35f, 0.5f), (-0.4f, -0.9f, 0.5f), (0.4f, -0.9f, 0f) })
        {
            var hip = G("Flipper", body, new Vector3(x, 0.6f, z));
            P(PrimitiveType.Sphere, hip, new Vector3(Mathf.Sign(x) * 0.25f, -0.25f, 0), new Vector3(0.5f, 0.08f, 0.32f), fin, new Vector3(0, 0, Mathf.Sign(x) * 30));
            legs.Add((hip, null, o));
        }
        Saddle(new Vector3(0, 1.09f, 0.05f), H("#8a2a2a"));
    }

    void Unicorn()
    {
        Color coat = H("#f2f2f8"), shade = H("#d8d8e4"), mane = H("#e8a8d8"), gold = H("#e8c060");
        P(PrimitiveType.Sphere, body, new Vector3(0, 1.02f, 0), new Vector3(0.66f, 0.62f, 1.33f), coat);
        P(PrimitiveType.Sphere, body, new Vector3(0, 1.08f, 0.52f), new Vector3(0.59f, 0.62f, 0.62f), coat);
        P(PrimitiveType.Sphere, body, new Vector3(0, 1.12f, -0.52f), new Vector3(0.66f, 0.66f, 0.69f), coat);
        var neck = G("Neck", body, new Vector3(0, 1.36f, 0.6f)); neck.localEulerAngles = new Vector3(-37, 0, 0);
        P(PrimitiveType.Capsule, neck, new Vector3(0, 0.4f, 0), new Vector3(0.3f, 0.45f, 0.36f), coat);
        for (int i = 0; i < 6; i++) P(PrimitiveType.Cube, neck, new Vector3(i % 2 == 0 ? -0.04f : 0.04f, 0.1f + i * 0.14f, -0.17f), new Vector3(0.08f, 0.2f, 0.16f), mane, new Vector3(0, 0, i % 2 == 0 ? -12 : 12));
        head = G("Head", body, new Vector3(0, 2.05f, 1.05f));
        P(PrimitiveType.Capsule, head, new Vector3(0, -0.1f, 0.22f), new Vector3(0.24f, 0.33f, 0.28f), coat, new Vector3(70, 0, 0));
        P(PrimitiveType.Sphere, head, new Vector3(0, 0.02f, -0.02f), new Vector3(0.3f, 0.32f, 0.32f), coat);
        P(PrimitiveType.Capsule, head, new Vector3(0, 0.3f, 0.14f), new Vector3(0.05f, 0.24f, 0.05f), gold, new Vector3(30, 0, 0));   // the horn
        foreach (int sd in new[] { -1, 1 })
        {
            P(PrimitiveType.Sphere, head, new Vector3(sd * 0.13f, 0.04f, 0.1f), Vector3.one * 0.06f, H("#2a1a3a"));
            P(PrimitiveType.Capsule, head, new Vector3(sd * 0.08f, 0.2f, -0.06f), new Vector3(0.05f, 0.08f, 0.04f), shade, new Vector3(0, 0, -sd * 15));
        }
        foreach (var (x, z, front) in new[] { (-0.19f, 0.56f, true), (0.19f, 0.56f, true), (-0.19f, -0.56f, false), (0.19f, -0.56f, false) })
            Leg(body, new Vector3(x, 1.0f, z), 0.52f, 0.46f, 0.14f, coat, gold, front ? (x < 0 ? 0.25f : 0.75f) : (x < 0 ? 0f : 0.5f), false);
        tail = G("Tail", body, new Vector3(0, 1.22f, -0.84f));
        P(PrimitiveType.Capsule, tail, new Vector3(0, -0.3f, -0.12f), new Vector3(0.14f, 0.38f, 0.14f), mane, new Vector3(-25, 0, 0));
        Saddle(new Vector3(0, 1.34f, 0f), H("#2a4a8a"));
    }

    // Seraph's Pet Barding (the King's prize for the Royal Park's record): a caparison of white edged in gold down either flank,
    // a gold breast-band, and two small white wings at the saddle (not on the Great Dove, who has her own)
    public static bool Barded(int form) => form == 2 && LuminarStory.Flags.Contains("barding:seraph") && LuminarStory.Flags.Contains("barding:wear");
    void Barding()
    {
        Color whiteC = H("#f6f4ee"), goldC = H("#e2b84a");
        float y = line == "faithful" ? 0.86f : line == "grace" ? 1.1f : line == "steadfast" ? 0.75f : 1.02f, half = line == "steadfast" ? 0.62f : line == "grace" ? 0.42f : 0.34f;
        float len = line == "steadfast" ? 1.6f : line == "unicorn" ? 1.5f : 1.3f, z = line == "steadfast" ? -0.2f : -0.05f;
        foreach (int sd in new[] { -1, 1 })
        {
            P(PrimitiveType.Cube, body, new Vector3(sd * half, y - 0.08f, z), new Vector3(0.03f, 0.46f, len), whiteC);
            P(PrimitiveType.Cube, body, new Vector3(sd * (half + 0.005f), y - 0.32f, z), new Vector3(0.035f, 0.07f, len + 0.02f), goldC);
            P(PrimitiveType.Cube, body, new Vector3(sd * (half + 0.005f), y + 0.14f, z), new Vector3(0.035f, 0.05f, len + 0.02f), goldC);
        }
        P(PrimitiveType.Cube, body, new Vector3(0, y + 0.05f, z + len / 2f), new Vector3(half * 2f, 0.08f, 0.04f), goldC);
        if (line != "grace")
            foreach (int sd in new[] { -1, 1 })
            {
                var w = G(sd < 0 ? "Seraph Wing L" : "Seraph Wing R", body, new Vector3(sd * (half - 0.05f), y + 0.3f, z - 0.15f));
                w.localEulerAngles = new Vector3(-20f, sd * 25f, sd * -35f);
                P(PrimitiveType.Sphere, w, new Vector3(sd * 0.22f, 0.12f, -0.05f), new Vector3(0.5f, 0.06f, 0.26f), whiteC);
                P(PrimitiveType.Sphere, w, new Vector3(sd * 0.4f, 0.22f, -0.12f), new Vector3(0.3f, 0.05f, 0.18f), whiteC);
            }
    }

    void Saddle(Vector3 at, Color cloth)
    {
        P(PrimitiveType.Cube, body, at + new Vector3(0, -0.05f, 0), new Vector3(0.62f, 0.05f, 0.7f), cloth);
        P(PrimitiveType.Cube, body, at + new Vector3(0, -0.02f, 0), new Vector3(0.42f, 0.07f, 0.5f), H("#6a3a1a"));
        saddle = G("Saddle", transform, at - new Vector3(0, 0.3f, 0));   // the rider's feet hang to here (as a horse's: about the middle of the barrel)
    }

    void LateUpdate()
    {
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        float speed = steed != null ? Mathf.Abs(steed.Speed) : 0f, s = Scale(line, form);
        bool flying = steed != null && steed.gait == LuminarSteed.Gait.Fly && (steed.Rider == null ? form < 2 || steed.Height > 0.6f : steed.Height > 0.4f);
        if (line == "grace" && form < 2) flying = true;
        float stride = (line == "faithful" ? 2.2f : line == "steadfast" ? 1.2f : 2.4f) * s;
        phase = (phase + speed * dt / Mathf.Max(0.3f, stride)) % 1f;
        float move = Mathf.Clamp01(speed / 2f), run = Mathf.Clamp01((speed - 5f) / 4f);
        foreach (var (hip, knee, off) in legs)
        {
            float a = Mathf.Sin((phase + off) * Mathf.PI * 2f);
            if (knee == null) { hip.localEulerAngles = new Vector3(a * 25f * move, 0, Mathf.Cos((phase + off) * Mathf.PI * 2f) * 20f); continue; }   // the dragon's flippers paddle
            if (flying) { hip.localEulerAngles = new Vector3(-60f, 0, 0); knee.localEulerAngles = new Vector3(90f, 0, 0); continue; }   // tucked
            hip.localEulerAngles = new Vector3(a * Mathf.Lerp(22f, 40f, run) * move, 0, 0);
            knee.localEulerAngles = new Vector3(Mathf.Max(0f, -Mathf.Cos((phase + off) * Mathf.PI * 2f)) * 50f * move, 0, 0);
        }
        // wings: a beat aloft (faster climbing), folded at rest on the ground
        flap += dt * (flying ? (steed != null && steed.Rider != null ? 3.2f : 5.5f) : 0f);
        for (int i = 0; i < wings.Count; i++)
        {
            float sd = i == 0 ? 1f : -1f;
            if (drawn) { foreach (var r in wingSkins) if (r.enabled != flying) r.enabled = flying; if (flying) { float beat = Mathf.Sin(flap * Mathf.PI * 2f); wings[i].localRotation = Quaternion.AngleAxis(sd * (beat * 38f + 8f), Vector3.forward) * Quaternion.AngleAxis(sd * -34f, Vector3.up) * Quaternion.AngleAxis(78f, Vector3.right); wings[i].localScale = Vector3.one * (form == 2 ? 1.35f : 1.5f); } continue; }   // (on the ground his wings are folded as they're painted; aloft they're opened flat, and beat)
            wings[i].localEulerAngles = flying ? new Vector3(0, 0, sd * Mathf.Sin(flap * Mathf.PI * 2f) * 50f) : new Vector3(0, sd * 70f, sd * -10f);
        }
        for (int i = 0; i < segs.Count; i++)   // the dragon ripples
        {
            Vector3 p = segs[i].localPosition;
            p.x = Mathf.Sin(Time.time * (1.5f + speed * 0.6f) - i * 0.8f) * 0.06f * i * (0.4f + move);
            p.y = 0.75f + (steed != null && steed.InDeepWater ? 0f : Mathf.Sin(Time.time * 2f - i * 0.7f) * 0.03f);
            segs[i].localPosition = p;
        }
        if (drawn) { if (tail != null) { float sway = line == "grace" ? 5f : line == "steadfast" && form == 2 ? 14f : line == "steadfast" ? 8f : 12f; tail.localEulerAngles = new Vector3((flying && line == "grace" ? -14f : 0f) + Mathf.Sin(Time.time * 1.7f) * 3f, Mathf.Sin(Time.time * (1.5f + speed * 0.3f)) * sway, 0f); } }
        else if (tail != null) tail.localEulerAngles = new Vector3(line == "faithful" ? -25f + Mathf.Sin(Time.time * 2f) * 8f : 0f, Mathf.Sin(Time.time * (1.6f + speed)) * 18f, 0);
        if (head != null) head.localEulerAngles = new Vector3(Mathf.Sin(phase * Mathf.PI * 4f) * 4f * move + Mathf.Sin(Time.time * 0.7f) * 3f, Mathf.Sin(Time.time * 0.37f) * 12f * (1f - move), 0);
        float bob = flying ? Mathf.Sin(flap * Mathf.PI * 2f) * 0.04f : Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2f)) * 0.05f * move * s + Mathf.Sin(Time.time * 1.8f) * 0.008f;
        body.localPosition = bodyRest + Vector3.up * bob;
    }
}
