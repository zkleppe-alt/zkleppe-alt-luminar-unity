using UnityEngine;

// The cult that worships Abaddon: Thrall, Raider and High Priest. They're men, sick with what they've given themselves to; so they stand, walk, strike
// and fall as men do (LuminarRig), in what the artist painted for them (LuminarSuit). LuminarClaw does the fighting; this is only how it looks.
public sealed class LuminarCultist : LuminarFoe
{
    LuminarDemonRules.Kind k; LuminarRig rig; LuminarSuit suit; Transform ring, weapon; SpriteRenderer ringR; Material steel; int blows; float was = -1f, gone = -1f, tip; Vector3 fling; readonly Vector3[] now = new Vector3[5];   // right arm, right forearm, left arm, left forearm, trunk

    public static LuminarCultist Make(Transform under, LuminarDemonRules.Kind k)
    {
        if (!LuminarSuits.Ready || LuminarSuits.Get(k.id) == null) return null; var g = new GameObject("Look"); g.SetActive(false); g.transform.SetParent(under, false); g.transform.localScale = Vector3.one * (k.size / Mathf.Max(0.01f, under.lossyScale.y)); var c = g.AddComponent<LuminarCultist>(); c.k = k; c.rig = Frame(g.transform);
        c.suit = g.AddComponent<LuminarSuit>(); c.suit.key = k.id; c.suit.own = true; g.SetActive(true); c.Arm(); c.Ring(under); return c;
    }

    // the joints LuminarRig turns, set where the suits' own joints stand
    public static LuminarRig Frame(Transform root)
    {
        Transform J(string name, Transform on, int at, float down = 0f) { var t = new GameObject(name).transform; t.SetParent(root, false); t.localPosition = LuminarSuits.At[at] - new Vector3(0f, down, 0f); t.SetParent(on, true); return t; }
        var r = root.gameObject.AddComponent<LuminarRig>(); r.hips = J("Hips", root, 0); r.spine = J("Spine", r.hips, 1); r.chest = J("Chest", r.spine, 2); r.neck = J("Neck", r.chest, 3, 0.07f); r.head = J("Head", r.neck, 3);
        r.armL = J("Arm L", r.chest, 4); r.foreL = J("Forearm L", r.armL, 5); r.handL = J("Hand L", r.foreL, 6); r.armR = J("Arm R", r.chest, 7); r.foreR = J("Forearm R", r.armR, 8); r.handR = J("Hand R", r.foreR, 9);
        r.thighL = J("Thigh L", r.hips, 10); r.shinL = J("Shin L", r.thighL, 11); r.footL = J("Foot L", r.shinL, 12); r.thighR = J("Thigh R", r.hips, 13); r.shinR = J("Shin R", r.thighR, 14); r.footR = J("Foot R", r.shinR, 15); return r;
    }
    void Arm()
    {
        rig.grips = true; rig.after = Arms; var s = suit.Wearing; var hand = suit.Joint("hand_r"); if (s == null || s.sword == null || hand == null) return; weapon = new GameObject("Weapon").transform; weapon.SetParent(hand, false); weapon.localPosition = new Vector3(-0.032f, -0.074f, 0.022f); weapon.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);   // it's drawn standing on its grip, the edge toward -z
        steel = LuminarSuits.Skin(s); weapon.gameObject.AddComponent<MeshFilter>().sharedMesh = s.sword; weapon.gameObject.AddComponent<MeshRenderer>().sharedMaterial = steel;
    }
    void Ring(Transform under) { ring = new GameObject("Warning").transform; ring.SetParent(under, false); ringR = ring.gameObject.AddComponent<SpriteRenderer>(); ringR.sprite = LuminarDemon.Ring; ringR.enabled = false; }
    void OnDestroy() { if (steel != null) Destroy(steel); }

    public override void Fall(Vector3 how) { dead = true; wind = blow = mark = -1f; open = reel = false; fling = how; gone = 0f; if (ring != null) Destroy(ring.gameObject); ring = null; transform.SetParent(null, true); }

    // ---------- his arms and back, laid over the walk ----------
    static Vector3 V(float x, float y = 0f, float z = 0f) => new Vector3(x, y, z); static float Sm(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }
    void Arms()
    {
        float dt = Mathf.Min(0.1f, Time.deltaTime); if (wind >= 0f && (was < 0f || wind < was)) blows++; was = wind; bool tell = wind >= 0f, hit = blow >= 0f, priest = k.keep > 0f, board = k.shield > 0f && shielded, over = priest || (blows & 1) == 0; float beat = k.beats[0], rate = 9f; Vector3 ra, rf, la, lf, tr;
        // at rest: the weapon ready, the board before him while it holds
        ra = priest ? V(-22f, 0f, 14f) : V(-22f, 0f, 10f); rf = priest ? V(-68f) : V(-42f); la = board ? V(-34f, 0f, -8f) : V(-14f, 0f, -10f); lf = board && guard > 0f ? V(-86f, 72f, 0f) : V(-34f); tr = V(k.id == "thrall" ? 14f : 5f);
        if (tell)
        {
            float u = Sm(wind); if (priest) { ra = Vector3.Lerp(ra, V(-70f, 0f, 24f), u); rf = V(-62f); la = Vector3.Lerp(la, V(-150f, 0f, -26f), u); lf = V(-30f); tr = V(-9f * u); }
            else if (over) { ra = Vector3.Lerp(ra, V(-172f, 0f, 14f), u); rf = Vector3.Lerp(rf, V(-74f), u); tr = V(-10f * u, 16f * u); } else { ra = Vector3.Lerp(ra, V(-78f, 82f, 0f), u); rf = Vector3.Lerp(rf, V(-48f), u); tr = V(2f, 34f * u); } rate = 13f;
        }
        else if (hit)
        {
            float u = blow < beat ? 0.55f + 0.45f * blow / beat : 1f, past = Mathf.Clamp01((blow - beat) / 0.16f); if (priest) { ra = V(-46f, 0f, 14f); rf = V(-60f); la = V(-86f, 6f, 0f); lf = V(-6f); tr = V(14f, 12f); }
            else if (over) { ra = Vector3.Lerp(Vector3.Lerp(V(-172f, 0f, 14f), V(-66f, 0f, -6f), u), V(-18f, 0f, -20f), past); rf = V(Mathf.Lerp(-74f, -8f, u)); tr = V(Mathf.Lerp(-10f, 24f, u), -12f * u); } else { ra = Vector3.Lerp(Vector3.Lerp(V(-78f, 82f, 0f), V(-78f, -6f, 0f), u), V(-66f, -62f, 0f), past); rf = V(Mathf.Lerp(-48f, -8f, u)); tr = V(10f, Mathf.Lerp(34f, -26f, u)); } rate = 52f;
        }
        else if (reel || dead) { ra = V(-30f, 0f, 48f); rf = V(-26f); la = V(-30f, 0f, -48f); lf = V(-26f); tr = V(-16f); rate = 11f; } if (hurt > 0f) tr += V(-20f * Mathf.Sin(Mathf.Clamp01(hurt / 0.32f) * Mathf.PI));
        float e = 1f - Mathf.Exp(-rate * dt); now[0] = Vector3.Lerp(now[0], ra, e); now[1] = Vector3.Lerp(now[1], rf, e); now[2] = Vector3.Lerp(now[2], la, e); now[3] = Vector3.Lerp(now[3], lf, e); now[4] = Vector3.Lerp(now[4], tr, e);
        rig.armR.localRotation = Quaternion.Euler(now[0]); rig.foreR.localRotation = Quaternion.Euler(now[1]); rig.armL.localRotation = Quaternion.Euler(now[2]); rig.foreL.localRotation = Quaternion.Euler(now[3]); rig.spine.localRotation = Quaternion.Euler(now[4]) * rig.spine.localRotation; rig.head.localRotation = Quaternion.Euler(-now[4].x * 0.7f, -now[4].y * 0.8f, 0f) * rig.head.localRotation;
    }

    void Update()
    {
        float dt = Mathf.Min(0.1f, Time.deltaTime); if (gone >= 0f) { gone += dt; transform.position += fling * dt + Vector3.down * (gone > 1.5f ? 0.8f * dt : 0f); fling *= Mathf.Exp(-7f * dt); if (gone > 3.2f) { Destroy(gameObject); return; } }
        // knocked flat, or down for good: over he goes, the way the blow sent him
        tip = dead ? Mathf.Min(1f, tip + dt * (1.2f + 3.4f * tip)) : lay; Vector3 way = transform.parent != null ? transform.parent.InverseTransformDirection(struck) : struck; way.y = 0f; if (dead || tip > 0.01f || transform.localPosition.y != 0f && transform.parent != null)
        {
            Vector3 axis = Vector3.Cross(Vector3.up, way.sqrMagnitude > 0.01f ? way.normalized : Vector3.back); if (dead) { if (!down) { down = true; stand = transform.rotation; } transform.rotation = Quaternion.AngleAxis(88f * tip, axis) * stand; if (!raised && tip >= 1f) { raised = true; transform.position += Vector3.up * 0.12f; } }
            else { transform.localRotation = Quaternion.AngleAxis(82f * tip, axis); transform.localPosition = new Vector3(0f, 0.14f * tip, 0f); }
        }
        if (ring == null) return; bool on = mark >= 0f; if (ringR.enabled != on) ringR.enabled = on; if (!on) return; ringR.color = new Color(1f, 0.85f, 0.38f, 0.25f + 0.7f * Mathf.Clamp01(mark)); ring.SetPositionAndRotation(ring.parent.position + Vector3.up * 0.07f, Quaternion.Euler(90f, 0f, 0f)); ring.localScale = Vector3.one * ((k.r + 0.25f + (1f - Mathf.Clamp01(mark)) * 1.5f) / Mathf.Max(0.01f, ring.parent.lossyScale.x));
    }
    Quaternion stand; bool raised, down;

    // ---------- their colours ----------
    static Texture2D Picture(string name) { var a = Resources.Load<TextAsset>("Suits/" + name); if (a == null) return null; var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp }; t.LoadImage(a.bytes); return t; }
    static Material Cloth(string name, bool clear)
    {
        var s = Shader.Find("Universal Render Pipeline/Lit"); var m = new Material(s) { name = name, mainTexture = Picture(name) }; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", m.mainTexture); m.SetFloat("_Smoothness", 0.05f); m.SetFloat("_Cull", 0f);
        if (clear) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.35f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450; } return m;
    }
    static Mesh Sheet(float w, float h, bool hung)
    {
        const int nx = 8, ny = 10; var v = new Vector3[(nx + 1) * (ny + 1)]; var u = new Vector2[v.Length]; var t = new int[nx * ny * 6]; int q = 0;
        for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++) { float x = i / (float)nx, y = j / (float)ny; int n = j * (nx + 1) + i; v[n] = new Vector3((x - 0.5f) * w, (y - 0.5f) * h, hung ? 0.05f * Mathf.Sin((x - 0.5f) * w * 4.4f) * (1f - y) * 2f : 0f); u[n] = new Vector2(x, y); if (i < nx && j < ny) { t[q++] = n; t[q++] = n + nx + 1; t[q++] = n + 1; t[q++] = n + 1; t[q++] = n + nx + 1; t[q++] = n + nx + 2; } }
        var m = new Mesh { name = "Cult cloth", vertices = v, uv = u, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }
    // a banner on two poles, facing the way its object faces; or their mark, painted on the ground
    public static void Banner(Transform on) { Part("Banner", on, Sheet(1.9f, 1.96f, true), Cloth("cult_banner", false), new Vector3(0f, 2.55f, 0.06f), Quaternion.Euler(0f, 180f, 0f)); var wood = new LuminarHuntArt.Shape().Rod(0x33231a, new Vector3(0f, 3.55f, 0f), 0.045f, 0.045f, 2.2f, new Vector3(0f, 0f, 90f), 7).Rod(0x33231a, new Vector3(-0.98f, 1.87f, 0f), 0.08f, 0.06f, 3.75f, default, 7).Rod(0x33231a, new Vector3(0.98f, 1.87f, 0f), 0.08f, 0.06f, 3.75f, default, 7); LuminarHuntArt.Put("Poles", on, wood.Mesh("Cult poles")); }
    public static void Mark(Transform on) => Part("Mark", on, Sheet(4.6f, 5.4f, false), Cloth("cult_mark", true), new Vector3(0f, 0.03f, 0f), Quaternion.Euler(90f, 0f, 0f));
    static void Part(string name, Transform on, Mesh m, Material mat, Vector3 at, Quaternion turn) { var g = new GameObject(name); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localRotation = turn; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; }
}
