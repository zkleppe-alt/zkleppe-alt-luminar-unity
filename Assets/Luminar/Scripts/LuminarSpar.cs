using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using GUI = LuminarUi;
using S = LuminarStrikes;

// The threshing floor. A Lumin takes the knight there, out of the tomb or the chapel, to a round stone floor in a field of ripe wheat, at night, a little before the dawn. There he's shown
// a strike (LuminarStrikes), does it three times, and then they spar: first to five touches, and nobody's hurt. Then he's set back where he was. All of it is made here as it's needed, so
// it can be reached from any scene. The Lumin fights as a LuminarClaw does (its warning, its rests, its blows that can be turned), but what lands on him is only counted.
public sealed class LuminarSpar : MonoBehaviour
{
    public static bool Running => one != null; public static int Teaching => one != null ? one.strike : -1; static LuminarSpar one;
    const int Touches = 5, Lessons = 3;
    enum Part { Going, Talk, Show, Learn, Bout, Over } Part part; public bool Attacks => part == Part.Bout || part == Part.Learn && strike == S.Open; public LuminarDemonRules.Kind Ways { get; private set; }

    LuminarInteractor actor; LuminarKnight knight; LuminarClaw him; LuminarSparFoe look; System.Action done; string who; int strike, mine, his, did; bool lesson; float white, struckAt, touchedAt, saidAt; string call = ""; Vector3 backAt; float backYaw; Transform floor;
    static readonly Vector3 Away = new Vector3(0f, 420f, 0f);

    // who: his name; like: the man himself, or his light in the tomb, to be copied; teach: the lesson first (or only the sparring)
    public static void Begin(LuminarInteractor actor, string who, int strike, Transform like, bool teach, System.Action done)
    {
        var k = actor != null ? actor.GetComponent<LuminarKnight>() : null; if (k == null || one != null || like == null || strike < 0) { done?.Invoke(); return; }
        one = new GameObject("The threshing floor").AddComponent<LuminarSpar>(); one.actor = actor; one.knight = k; one.who = who; one.strike = strike; one.lesson = teach; one.done = done; one.StartCoroutine(one.Run(like));
    }
    void OnDestroy() { if (one == this) one = null; PutBack(); }

    // ---------- how each of them fights ---------- their own way, all with the same warning a man can see
    static LuminarDemonRules.Kind Way(int i)
    {
        var k = new LuminarDemonRules.Kind { id = "lumin", name = "Lumin", model = "lumin", hp = 1f, r = 0.42f, tall = 1.85f, speed = 2.9f, range = 2.3f, wind = 0.72f, beats = new[] { 0.14f }, act = 0.46f, rest = 0.80f, dash = 1.1f, far = 2.2f, dmg = 0.1f, cool = 0.9f, once = true, size = 1f };
        switch (i)
        {
            case S.Open: k.wind = 0.95f; k.rest = 1.1f; k.cool = 1.0f; break;                                                                     // slow and heavy
            case S.Tide: k.speed = 3.2f; k.dash = 1.9f; k.range = 2.9f; break;
            case S.Root: k.wind = 0.62f; k.cool = 0.7f; break;
            case S.Descent: k.beats = new[] { 0.12f, 0.36f }; k.act = 0.56f; k.once = false; break;                                               // two in a row
            case S.Wind: k.speed = 4.0f; k.dash = 3.2f; k.range = 3.6f; k.act = 0.42f; break;                                                        // he comes from a long way off
            case S.Door: k.poise = 9f; k.wind = 0.85f; k.speed = 2.4f; break;                                                                     // a blow doesn't put her off
            case S.Eye: k.speed = 3.4f; k.wind = 0.66f; k.cool = 0.6f; break;
            case S.Trumpet: k.speed = 3.5f; k.wind = 0.58f; k.cool = 0.55f; k.beats = new[] { 0.12f, 0.34f }; k.act = 0.52f; k.once = false; k.dash = 1.6f; break;
        }
        return k;
    }

    // ---------- the whole of it ----------
    IEnumerator Run(Transform like)
    {
        part = Part.Going; actor.ExternalLock = true; LuminarSounds.Play("levelUp", 0.3f); yield return Fade(1f, 0.8f);
        backAt = knight.transform.position; backYaw = knight.transform.eulerAngles.y; transform.position = new Vector3(backAt.x, 0f, backAt.z) + Away; Build(); Him(like); Light(); LuminarGame.Place(knight, transform.position + new Vector3(0f, 0.05f, -2.6f), 0f); yield return null; yield return Fade(0f, 1.1f);
        part = Part.Talk; actor.ExternalLock = false; var s = S.All[strike]; if (lesson) { yield return Say(s.teach); yield return Lesson(); if (part == Part.Over) { yield return Leave(); yield break; } yield return Say(Ready[strike % Ready.Length]); }
        else yield return Say("Well, now. Let's see what you've kept.");
        bool won = false;
        while (true)
        {
            yield return Bout(); if (part == Part.Over) break; won = mine >= Touches; yield return Say(won ? Won[strike] : Lost[strike % Lost.Length]); int pick = -1; actor.Ask(who, won ? new[] { "Thank you. I'm ready.", "Once more?" } : new[] { "Once more", "I'm ready to go on" }, p => pick = p); while (pick < 0) yield return null; if (pick == (won ? 0 : 1)) break;
        }
        yield return Leave(won);
    }
    IEnumerator Leave(bool won = false)
    {
        part = Part.Over; if (him != null) him.enabled = false; actor.ExternalLock = true; yield return Fade(1f, 0.8f); bool learned = did >= Lessons; int i = strike; if (him != null) him.gameObject.SetActive(false); LuminarGame.Place(knight, backAt, backYaw); PutBack(); if (floor != null) floor.gameObject.SetActive(false); one = null; yield return null;
        if (learned) S.Learn(i); if (won && !LuminarStory.Flags.Contains("spar:won:" + i)) { LuminarStory.SetFlag("spar:won:" + i); LuminarProgress.GainXp(knight, 50 + 30 * i); }
        yield return Fade(0f, 1f); actor.ExternalLock = false; var d = done; done = null; d?.Invoke(); Destroy(gameObject);
    }
    IEnumerator Fade(float to, float secs) { while (!Mathf.Approximately(white, to)) { white = Mathf.MoveTowards(white, to, Time.unscaledDeltaTime / secs); yield return null; } }
    IEnumerator Say(params string[] lines) { bool on = true; if (him != null) him.enabled = false; part = part == Part.Going ? Part.Talk : part; actor.Say(who, lines, () => on = false); while (on) yield return null; }

    IEnumerator Show()
    {
        part = Part.Show; him.enabled = false; actor.ExternalLock = true; Vector3 c = transform.position; var h = him.transform; float yaw = 180f; LuminarGame.Place(knight, c + new Vector3(-1.1f, 0.05f, -4.0f), 0f); knight.orbit?.Face(8f); var cc = h.GetComponent<CharacterController>(); cc.enabled = false; h.SetPositionAndRotation(c + new Vector3(1.0f, 0.03f, 2.4f), Quaternion.Euler(0f, yaw, 0f)); yield return new WaitForSeconds(0.5f);
        call = S.All[strike].name; for (int n = 0; n < 2; n++) { look.Show(strike); while (look.Showing) yield return null; yield return new WaitForSeconds(0.45f); } call = ""; cc.enabled = true; actor.ExternalLock = false;
    }
    IEnumerator Lesson()
    {
        yield return Show(); part = Part.Learn; him.enabled = true; did = 0; struckAt = 0f; saidAt = Time.time; float since = Time.time; int seen = 0;
        while (did < Lessons)
        {
            yield return null; if (Stops()) { yield return Ask("Show me again", "That's enough for now"); if (answer == 1) { part = Part.Over; yield break; } yield return Show(); part = Part.Learn; him.enabled = true; since = Time.time; }
            if (did != seen) { seen = did; since = Time.time; call = did == 1 ? "Yes. Like that." : did == 2 ? "Again." : "You have it."; saidAt = Time.time; } else if (Time.time - saidAt > 2f) call = "";
            if (Time.time - since > 40f) { since = Time.time; yield return Say("Watch my feet this time, and not the sword."); yield return Show(); part = Part.Learn; him.enabled = true; }
        }
        yield return new WaitForSeconds(0.9f); call = ""; him.enabled = false;
    }
    IEnumerator Bout()
    {
        mine = his = 0; Vector3 c = transform.position; var cc = him.GetComponent<CharacterController>(); cc.enabled = false; him.transform.SetPositionAndRotation(c + new Vector3(0f, 0.03f, 2.6f), Quaternion.Euler(0f, 180f, 0f)); cc.enabled = true; LuminarGame.Place(knight, c + new Vector3(0f, 0.05f, -2.6f), 0f); actor.ExternalLock = true; part = Part.Show; call = "Ready…"; yield return new WaitForSeconds(1.1f); call = "Begin!"; actor.ExternalLock = false; part = Part.Bout; him.enabled = true; saidAt = Time.time;
        while (mine < Touches && his < Touches)
        {
            yield return null; if (Time.time - saidAt > 1.3f) call = ""; if (!Stops()) continue; him.enabled = false; yield return Ask("Go on", "That's enough for now"); if (answer == 1) { part = Part.Over; yield break; } him.enabled = true;
        }
        him.enabled = false; part = Part.Talk; call = mine >= Touches ? "The bout is yours" : "The bout is " + (Her ? "hers" : "his"); yield return new WaitForSeconds(1.4f); call = "";
    }
    bool Her => strike == S.Open || strike == S.Root || strike == S.Reach || strike == S.Door;
    bool Stops() => !actor.ControlsLocked && !LuminarMenu.IsOpen && (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame || Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);
    int answer; IEnumerator Ask(string a, string b) { answer = -1; him.enabled = false; yield return null; actor.Ask(who, new[] { a, b }, p => answer = p); while (answer < 0) yield return null; }

    // ---------- what lands ----------
    public void Landed()
    {
        if (Time.time - struckAt < 0.3f) return; struckAt = Time.time; bool own = knight.Special == strike;
        if (part == Part.Learn) { if (own) { did++; LuminarSounds.Play("parry", 0.6f); } }
        else if (part == Part.Bout) { mine = Mathf.Min(Touches, mine + (own ? 2 : 1)); saidAt = Time.time; call = own ? S.All[strike].name + ": two!" : "A touch!"; }
    }
    public static void Touched() { if (one == null || one.part != Part.Bout || Time.time - one.touchedAt < 0.3f) return; one.touchedAt = Time.time; one.his++; one.saidAt = Time.time; one.call = one.Her ? "Hers" : "His"; }

    static readonly string[][] Ready = { new[] { "There. That's yours now; nobody can take it back. Now, come at me properly. First to five touches. Nobody's hurt here." }, new[] { "Good. Now do it while someone's trying to stop you. First to five touches, and no harm done." } };
    static readonly string[] Lost = { "Ha! Don't look so. I've had fifteen years with nothing else to think about. Again?", "You were watching the sword. Watch my shoulders. Again?" };
    static readonly string[] Won = {
        "Well struck. You put your weight on it. I saw you do it.", "You let it come. Do you know how long it took me to let anything come?", "You gave me room, and then you didn't. Good.", "Low and clean. Mind your own floor, too, knight.", "All the way down. That's it. That's the whole of it.",
        "You didn't chase me once. I wish I'd had you to spar with.", "There! Did you feel it? You weren't doing the half of that.", "I'd have you at my door. And I'd ask you how you slept.", "Your eyes never left me. Keep them so, when it isn't me.", "You took a breath. At the very end, you stopped, and took a breath. I never learned that." };

    // ---------- him ----------
    void Him(Transform like)
    {
        Ways = Way(strike); var g = new GameObject(who); g.SetActive(false); g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(0f, 0.03f, 2.4f); g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); var cc = g.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = 0.36f; cc.center = new Vector3(0f, 0.93f, 0f); var h = g.AddComponent<LuminarHealth>(); h.maxHP = 100;
        var folk = like.GetComponentInChildren<LuminarFolk>(true); var from = folk != null ? folk.gameObject : like.gameObject; var body = Instantiate(from, g.transform); body.name = "Body"; body.SetActive(true); foreach (var m in body.GetComponentsInChildren<MonoBehaviour>(true)) if (!(m is LuminarFolk)) DestroyImmediate(m); foreach (var c in body.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
        body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; body.transform.localScale = from.transform.lossyScale; foreach (var r in body.GetComponentsInChildren<Renderer>(true)) { r.enabled = true; r.forceRenderingOff = false; }
        look = body.AddComponent<LuminarSparFoe>(); look.Arm(S.All[strike].light, Ways); look.watch = knight.transform; him = g.AddComponent<LuminarClaw>(); him.spar = this; him.player = knight; him.walls = knight.walls; him.demonLevel = 1; him.enabled = false; g.SetActive(true);
    }

    // ---------- the floor, the wheat and the night ----------
    static Mesh disc, wheat; static Material Paint(string name, bool clear)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; var t = name == "earth" ? null : Resources.Load<Texture2D>("Threshing/" + name); m.mainTexture = t; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t); m.SetFloat("_Smoothness", 0.04f); if (!clear) return m;
        m.SetFloat("_Cull", 0f); m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.45f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450; return m;
    }
    void Build()
    {
        floor = new GameObject("Floor").transform; floor.SetParent(transform, false); if (disc == null)
        {
            const int n = 64; var v = new List<Vector3> { Vector3.zero }; var u = new List<Vector2> { new Vector2(0.5f, 0.5f) }; var t = new List<int>(); for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2f / n, x = Mathf.Sin(a), z = Mathf.Cos(a); v.Add(new Vector3(x, 0f, z) * 9.98f); u.Add(new Vector2(0.5f + x * 0.499f, 0.5f + z * 0.499f)); if (i < n) { t.Add(0); t.Add(i + 1); t.Add(i + 2); } }
            disc = new Mesh { name = "Threshing floor" }; disc.SetVertices(v); disc.SetUVs(0, u); disc.SetTriangles(t, 0); disc.RecalculateNormals(); disc.RecalculateTangents(); disc.RecalculateBounds();
            // the wheat: round and round, thinner far off
            var rnd = new System.Random(7); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a); v = new List<Vector3>(); u = new List<Vector2>(); t = new List<int>(); var up = new List<Vector3>(); foreach (float r0 in new[] { 10.5f, 11.2f, 12f, 12.9f, 14f, 15.4f, 17.2f, 19.5f, 22.5f, 26.5f, 32f, 40f, 50f })
            {
                int many = Mathf.CeilToInt(r0 * 6.2832f / 1.9f); for (int i = 0; i < many; i++)
                {
                    float a = (i + R(-0.3f, 0.3f)) / many * 6.2832f, r = r0 + R(-0.3f, 0.3f), turn = a + R(-0.5f, 0.5f), h = R(1.05f, 1.3f) * (r0 > 20f ? 1.15f : 1f), off = R(0f, 1f); Vector3 at = new Vector3(Mathf.Sin(a) * r, -0.05f, Mathf.Cos(a) * r), side = new Vector3(Mathf.Cos(turn), 0f, -Mathf.Sin(turn)) * 1.2f, lean = new Vector3(R(-0.12f, 0.12f), h, R(-0.12f, 0.12f)); int b = v.Count;
                    v.Add(at - side); v.Add(at + side); v.Add(at + side + lean); v.Add(at - side + lean); u.Add(new Vector2(off, 0f)); u.Add(new Vector2(off + 1f, 0f)); u.Add(new Vector2(off + 1f, 1f)); u.Add(new Vector2(off, 1f)); for (int q = 0; q < 4; q++) up.Add(Vector3.up); t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b); t.Add(b + 3); t.Add(b + 2);
                }
            }
            wheat = new Mesh { name = "Wheat", indexFormat = IndexFormat.UInt32 }; wheat.SetVertices(v); wheat.SetNormals(up); wheat.SetUVs(0, u); wheat.SetTriangles(t, 0); wheat.RecalculateBounds();
        }
        LuminarHuntArt.Put("Stones", floor, disc, Paint("floor", false)); var w = LuminarHuntArt.Put("Wheat", floor, wheat, Paint("wheat", true)); w.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; var earth = Paint("earth", false); earth.color = new Color(0.30f, 0.21f, 0.10f); if (earth.HasProperty("_BaseColor")) earth.SetColor("_BaseColor", earth.color); var field = LuminarHuntArt.Put("Field", floor, disc, earth); field.transform.localPosition = Vector3.down * 0.03f; field.transform.localScale = new Vector3(6f, 1f, 6f);
        int wall = 0; for (int i = 0; i < 32; i++) if (((int)knight.walls & 1 << i) != 0) { wall = i; break; } var ground = new GameObject("Ground") { layer = wall }; ground.transform.SetParent(floor, false); var gb = ground.AddComponent<BoxCollider>(); gb.size = new Vector3(60f, 1f, 60f); gb.center = Vector3.down * 0.5f;
        for (int i = 0; i < 24; i++) { var e = new GameObject("Edge"); e.transform.SetParent(floor, false); e.transform.localRotation = Quaternion.Euler(0f, i * 15f, 0f); e.transform.localPosition = e.transform.localRotation * new Vector3(0f, 2.5f, 9.9f); e.AddComponent<BoxCollider>().size = new Vector3(2.8f, 6f, 0.5f); }   // (not the walls' layer: the camera may stand out in the wheat)
        var sky = GameObject.CreatePrimitive(PrimitiveType.Sphere); sky.name = "Night"; Destroy(sky.GetComponent<Collider>()); sky.transform.SetParent(floor, false); sky.transform.localScale = Vector3.one * 124f; var sh = Resources.Load<Shader>("Threshing/LuminarNight"); var sr = sky.GetComponent<MeshRenderer>(); sr.shadowCastingMode = ShadowCastingMode.Off; sr.receiveShadows = false; if (sh != null) { var sm = new Material(sh); sm.SetColor("_Tint", S.All[strike].light); sr.sharedMaterial = sm; } else sr.enabled = false;
        var moon = new GameObject("Moon").AddComponent<Light>(); moon.transform.SetParent(floor, false); moon.transform.localRotation = Quaternion.Euler(52f, -35f, 0f); moon.type = LightType.Directional; moon.intensity = 1.25f; moon.color = new Color(0.84f, 0.88f, 1f); moon.shadows = LightShadows.Soft;
        var dawn = new GameObject("Dawn").AddComponent<Light>(); dawn.transform.SetParent(floor, false); dawn.transform.localPosition = new Vector3(0f, 3.2f, 7.5f); dawn.type = LightType.Point; dawn.range = 15f; dawn.intensity = 1.6f; dawn.color = S.All[strike].light;
    }

    // the night's own light and haze, and how the place he came from had them
    bool held, fog0; FogMode mode0; float a0, b0, far0; Color fogC, amb0, back0; AmbientMode am0; Camera cam; Light sun; bool sun0; CameraClearFlags clear0;
    void Light()
    {
        held = true; fog0 = RenderSettings.fog; mode0 = RenderSettings.fogMode; a0 = RenderSettings.fogStartDistance; b0 = RenderSettings.fogEndDistance; fogC = RenderSettings.fogColor; amb0 = RenderSettings.ambientLight; am0 = RenderSettings.ambientMode; sun = RenderSettings.sun; sun0 = sun != null && sun.enabled; cam = Camera.main; if (cam != null) { far0 = cam.farClipPlane; clear0 = cam.clearFlags; back0 = cam.backgroundColor; }
    }
    void LateUpdate()
    {
        if (!held) return; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 16f; RenderSettings.fogEndDistance = 62f; RenderSettings.fogColor = Color.Lerp(new Color(0.10f, 0.13f, 0.24f), S.All[strike].light, 0.12f); RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.40f, 0.42f, 0.52f); if (sun != null) sun.enabled = false; if (cam != null && cam.farClipPlane != 180f) cam.farClipPlane = 180f;
    }
    void PutBack()
    {
        if (!held) return; held = false; RenderSettings.fog = fog0; RenderSettings.fogMode = mode0; RenderSettings.fogStartDistance = a0; RenderSettings.fogEndDistance = b0; RenderSettings.fogColor = fogC; RenderSettings.ambientMode = am0; if (am0 == AmbientMode.Flat) RenderSettings.ambientLight = amb0; if (sun != null) sun.enabled = sun0; if (cam != null) cam.farClipPlane = far0;
    }

    void OnGUI()
    {
        if (LuminarMenu.IsOpen) return; var s = S.All[strike];
        if (part == Part.Learn) { GUI.Note(0.10f, $"{s.name}   {did} of {Lessons}"); GUI.Note(0.17f, s.How + (strike == S.Trumpet ? $".   Landed: {Mathf.Min(4, knight.Flowing)} of 4" : ".")); }
        if (part == Part.Bout) { GUI.Note(0.08f, $"You  {Dots(mine)}        {Dots(his)}  {who.Replace("Lumin ", "")}"); GUI.Note(0.14f, $"First to five. {s.name} counts two."); }
        if (!string.IsNullOrEmpty(call)) GUI.Note(0.30f, call); if ((part == Part.Learn || part == Part.Bout) && Time.time - saidAt > 6f) GUI.Note(0.93f, (GUI.UsingPad ? "Y" : "E") + ": stop a moment");
        if (white > 0.005f) { var c = UnityEngine.GUI.color; UnityEngine.GUI.color = new Color(1f, 0.97f, 0.88f, white); UnityEngine.GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); UnityEngine.GUI.color = c; }
    }
    static string Dots(int n) { string s = ""; for (int i = 0; i < Touches; i++) s += i < n ? "●" : "○"; return s; }
}

// How the Lumin looks as he fights: his own body, walking as it always does, and over that his arms, his back and his knees, and a blade of light in his hand.
[DefaultExecutionOrder(75)]
public sealed class LuminarSparFoe : LuminarFoe
{
    LuminarDemonRules.Kind k; Transform upR, loR, haR, fiR, upL, loL, haL, spine, head, pelvis, blade; readonly Transform[] leg = new Transform[6]; Vector3 fist, point, fistL; float was = -1f, demo = -1f, bend, spin, hop, lean, twist; int blows, strike; Vector3 off; SpriteRenderer ring; bool ready;
    public bool Showing => demo >= 0f; public void Show(int i) { strike = i; demo = 0f; } public override void Fall(Vector3 how) { }

    public void Arm(Color c, LuminarDemonRules.Kind kind)
    {
        k = kind; foreach (var t in GetComponentsInChildren<Transform>(true)) switch (t.name)
        {
            case "upperarm_r": upR = t; break; case "lowerarm_r": loR = t; break; case "hand_r": haR = t; break; case "middle_01_r": fiR = t; break; case "upperarm_l": upL = t; break; case "lowerarm_l": loL = t; break; case "hand_l": haL = t; break; case "spine_02": spine = t; break; case "Head": head = t; break; case "pelvis": pelvis = t; break;
            case "thigh_l": leg[0] = t; break; case "calf_l": leg[1] = t; break; case "foot_l": leg[2] = t; break; case "thigh_r": leg[3] = t; break; case "calf_r": leg[4] = t; break; case "foot_r": leg[5] = t; break;
        }
        ready = upR != null && loR != null && haR != null; fist = Rest; point = Up; fistL = RestL; if (!ready) return;
        blade = new GameObject("Blade of light").transform; blade.SetParent(transform, false); var q = new LuminarHuntArt.Shape(); q.Rod(0xffffff, new Vector3(0f, 0f, 0.56f), 0.017f, 0.017f, 0.92f, new Vector3(90f, 0f, 0f), 6); q.Rod(0xffffff, new Vector3(0f, 0f, 0.10f), 0.014f, 0.014f, 0.24f, new Vector3(0f, 0f, 90f), 6); q.Rod(0xffffff, Vector3.zero, 0.014f, 0.014f, 0.20f, new Vector3(90f, 0f, 0f), 6);
        LuminarHuntArt.Put("Light", blade, q.Mesh("Blade of light"), LuminarFx.Glow(Color.Lerp(c, Color.white, 0.55f))); var s = transform.lossyScale.x; blade.localScale = Vector3.one / Mathf.Max(0.01f, s); var l = blade.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.range = 3.2f; l.intensity = 0.9f; l.color = c;
        var g = new GameObject("Warning"); g.transform.SetParent(transform, false); ring = g.AddComponent<SpriteRenderer>(); ring.sprite = LuminarDemon.Ring; ring.enabled = false;
    }

    static readonly Vector3 Rest = new Vector3(0.24f, 1.08f, 0.36f), Up = new Vector3(-0.15f, 0.75f, 0.64f), RestL = new Vector3(-0.22f, 1.10f, 0.26f);
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z); static float Sm(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }
    // a blow, from drawn back (0) to landed (1) and past (2): over the shoulder, level from the right, or a thrust
    static void Blow(int way, float u, out Vector3 f, out Vector3 d, out float ln, out float tw)
    {
        Vector3 f0, f1, f2, d0, d1, d2; if (way == 0) { f0 = V(0.26f, 1.78f, -0.04f); d0 = V(0.05f, 0.45f, -0.9f); f1 = V(0.04f, 1.12f, 0.66f); d1 = V(0f, 0.05f, 1f); f2 = V(-0.16f, 0.78f, 0.50f); d2 = V(-0.35f, -0.75f, 0.55f); }
        else if (way == 1) { f0 = V(0.62f, 1.36f, 0.02f); d0 = V(0.65f, 0.35f, -0.7f); f1 = V(0.08f, 1.22f, 0.66f); d1 = V(0.05f, 0f, 1f); f2 = V(-0.48f, 1.16f, 0.36f); d2 = V(-0.95f, 0.05f, 0.2f); }
        else { f0 = V(0.34f, 1.12f, -0.10f); d0 = V(0f, 0.05f, 1f); f1 = V(0.08f, 1.28f, 0.72f); d1 = V(0f, 0.02f, 1f); f2 = V(0.10f, 1.24f, 0.62f); d2 = V(0f, 0.05f, 1f); }
        if (u < 1f) { float e = Mathf.Pow(Mathf.Clamp01(u), 1.5f); f = Vector3.Lerp(f0, f1, e); if (way == 0 && e < 1f) f += V(0f, 0.16f, 0.10f) * Mathf.Sin(e * 3.14f); if (way == 1) f += V(0.14f, 0f, 0.12f) * Mathf.Sin(e * 3.14f); d = Vector3.Slerp(d0, d1, e); ln = Mathf.Lerp(-8f, 20f, e); tw = Mathf.Lerp(way == 0 ? 14f : 32f, way == 0 ? -10f : -14f, e); }
        else { float e = Sm(u - 1f); f = Vector3.Lerp(f1, f2, e); d = Vector3.Slerp(d1, d2, e); ln = Mathf.Lerp(20f, 12f, e); tw = Mathf.Lerp(way == 0 ? -10f : -14f, way == 0 ? -18f : -34f, e); }
    }

    void LateUpdate()
    {
        if (!ready) return; float dt = Mathf.Min(0.05f, Time.deltaTime), rate = 9f, wantLean = 3f, wantTwist = 0f, wantBend = 0.04f, wantHop = 0f, wantSpin = 0f; Vector3 f = Rest, d = Up, l = RestL, wantOff = Vector3.zero; bool quick = false;
        if (wind >= 0f && (was < 0f || wind < was)) blows++; was = wind; int way = k.range > 2.6f ? 2 * (blows & 1) : blows % 2;
        if (demo >= 0f) { demo += dt; Demo(ref f, ref d, ref l, ref wantLean, ref wantTwist, ref wantBend, ref wantHop, ref wantSpin, ref wantOff); quick = true; rate = 30f; }
        else if (wind >= 0f) { Blow(way, 0f, out var f0, out var d0, out float a, out float b); float u = Sm(wind); f = Vector3.Lerp(Rest, f0, u); d = Vector3.Slerp(Up, d0, u); wantLean = a * u; wantTwist = b * u; wantBend = 0.04f + 0.05f * u; rate = 16f; }
        else if (blow >= 0f) { float b0 = k.beats[0], u = blow < b0 ? 0.15f + 0.85f * blow / b0 : 1f + (blow - b0) / 0.18f; if (k.beats.Length > 1 && blow > b0 + 0.06f) { way = 1 - Mathf.Min(1, way); float b1 = k.beats[1]; u = blow < b1 ? (blow - b0 - 0.06f) / (b1 - b0 - 0.06f) : 1f + (blow - b1) / 0.18f; } Blow(way, u, out f, out d, out wantLean, out wantTwist); wantBend = 0.10f; rate = 40f; }
        else if (reel) { f = V(0.52f, 1.02f, 0.12f); d = V(0.6f, -0.5f, 0.5f); l = V(-0.50f, 1.15f, 0.20f); wantLean = -16f; wantBend = 0.07f; rate = 12f; }
        else if (open) { wantLean = 9f; f = V(0.26f, 0.92f, 0.34f); d = V(-0.1f, -0.35f, 0.9f); wantBend = 0.08f; }
        if (hurt > 0f) wantLean -= 15f * Mathf.Sin(Mathf.Clamp01(hurt / 0.32f) * 3.14f); float e = 1f - Mathf.Exp(-rate * dt);
        fist = Vector3.Lerp(fist, f, e); point = Vector3.Slerp(point, d.normalized, e).normalized; fistL = Vector3.Lerp(fistL, l, e); lean = Mathf.Lerp(lean, wantLean, e); twist = Mathf.Lerp(twist, wantTwist, e); bend = Mathf.Lerp(bend, wantBend, e); hop = quick ? wantHop : 0f; spin = quick ? wantSpin : 0f; off = quick ? wantOff : Vector3.Lerp(off, Vector3.zero, 1f - Mathf.Exp(-8f * dt));
        var root = transform.parent; transform.localPosition = off + Vector3.up * hop; transform.localRotation = Quaternion.Euler(0f, spin, 0f) * Quaternion.AngleAxis(-70f * lay, Vector3.right); float size = transform.lossyScale.y; Vector3 W(Vector3 p) => transform.TransformPoint(p / transform.localScale.y); Vector3 D(Vector3 p) => transform.TransformDirection(p);
        // his knees: the hips come down and the feet stay where they are
        if (pelvis != null && sunk && (pelvis.localPosition - sunkTo).sqrMagnitude < 1e-10f) pelvis.localPosition = sunkFrom; sunk = false;   // (if the walk hasn't set them itself)
        if (pelvis != null && bend > 0.005f && System.Array.IndexOf(leg, null) < 0) { Vector3 a = leg[2].position, b = leg[5].position; Quaternion qa = leg[2].rotation, qb = leg[5].rotation; sunk = true; sunkFrom = pelvis.localPosition; pelvis.position += Vector3.down * bend; sunkTo = pelvis.localPosition; LuminarRig.Reach(leg[0], leg[1], leg[2], a, transform.forward); LuminarRig.Reach(leg[3], leg[4], leg[5], b, transform.forward); leg[2].rotation = qa; leg[5].rotation = qb; }
        if (spine != null) { spine.rotation = Quaternion.AngleAxis(twist, Vector3.up) * Quaternion.AngleAxis(lean, transform.right) * spine.rotation; if (head != null) head.rotation = Quaternion.AngleAxis(-twist * 0.8f, Vector3.up) * Quaternion.AngleAxis(-lean * 0.7f, transform.right) * head.rotation; }
        Vector3 to = W(fist - Vector3.up * bend), dir = D(point); LuminarRig.Reach(upR, loR, haR, to - dir * 0.02f, D(V(0.7f, -0.7f, -0.3f))); if (fiR != null) { Vector3 palm = fiR.position - haR.position, want = Vector3.ProjectOnPlane(loR.forward.sqrMagnitude > 0f ? haR.position - loR.position : transform.forward, dir); if (want.sqrMagnitude > 1e-5f) haR.rotation = Quaternion.FromToRotation(palm, want) * haR.rotation; }
        if (upL != null && loL != null && haL != null) LuminarRig.Reach(upL, loL, haL, W(fistL - Vector3.up * bend), D(V(-0.7f, -0.7f, -0.3f)));
        Vector3 grip = fiR != null ? Vector3.Lerp(haR.position, fiR.position, 0.85f) : haR.position; if (blade != null) blade.SetPositionAndRotation(grip, Quaternion.LookRotation(dir, transform.up));
        if (ring != null) { bool on = mark >= 0f; if (ring.enabled != on) ring.enabled = on; if (on && root != null) { ring.color = new Color(1f, 0.85f, 0.38f, 0.25f + 0.7f * Mathf.Clamp01(mark)); ring.transform.SetPositionAndRotation(root.position + Vector3.up * 0.07f, Quaternion.Euler(90f, 0f, 0f)); ring.transform.localScale = Vector3.one * ((0.7f + (1f - Mathf.Clamp01(mark)) * 1.5f) / Mathf.Max(0.01f, size)); } }
    }

    // the strike, shown: what he does before it (0 to 1), the blow, and back to where he stood
    void Demo(ref Vector3 f, ref Vector3 d, ref Vector3 l, ref float ln, ref float tw, ref float bn, ref float hp, ref float sp, ref Vector3 at)
    {
        const float A = 0.75f, H = 0.30f, P = 0.45f, B = 0.8f; float t = demo, a = Sm(t / A), h = Mathf.Clamp01((t - A) / H), past = Mathf.Clamp01((t - A - H) / P), home = Sm((t - A - H - P) / B); if (t > A + H + P + B) { demo = -1f; return; } bool struck = t >= A;
        int way = strike == S.Step || strike == S.Open ? 2 : strike == S.Descent || strike == S.Wind || strike == S.Trumpet ? 0 : 1; Blow(way, struck ? h + past : 0f, out var f1, out var d1, out float ln1, out float tw1); float into = struck ? 1f : Sm((t / A - 0.35f) / 0.6f), u = into * (1f - home);
        f = Vector3.Lerp(Rest, f1, u); d = Vector3.Slerp(Up, d1, u); ln = Mathf.Lerp(3f, ln1, u); tw = tw1 * u; float go = Sm(h);
        switch (strike)
        {
            case S.Step: bn = 0.04f + 0.42f * Mathf.Sin(Mathf.Clamp01(t / (A + 0.1f)) * 3.14f); at = V(0f, 0f, 1.1f * a + 1.1f * go) * (1f - home); break;
            case S.Open: if (!struck) { f = Vector3.Lerp(Rest, V(-0.10f, 1.34f, 0.46f), Mathf.Sin(Mathf.Clamp01(t / A * 1.4f) * 3.14f)); d = Vector3.Slerp(Up, V(0.9f, 0.4f, 0.1f), Mathf.Sin(Mathf.Clamp01(t / A * 1.4f) * 3.14f)); } at = V(0f, 0f, 1.0f * go) * (1f - home); break;
            case S.Tide: at = V(0f, 0f, -1.3f * a + 3.0f * go) * (1f - home); bn = 0.08f + 0.06f * a; break;
            case S.Root: bn = 0.04f + 0.38f * a * (1f - home); sp = struck ? -360f * Sm((t - A) / 0.5f) : 0f; f.y -= 0.34f * u; break;
            case S.Descent: { float up = t < A ? 1.15f * Mathf.Sin(a * 1.571f) : 1.15f * (1f - h * h); hp = up; bn = struck && h >= 1f ? 0.26f * (1f - home) * (1f - 0.4f * past) : 0.05f; at = V(0f, 0f, 0.5f * a + 0.9f * go) * (1f - home); if (struck && h >= 1f && !thud) { thud = true; LuminarGlow9.Ring(transform.position, 2.2f, new Color(1f, 0.9f, 0.6f)); LuminarHuntSound.Play("earth", 0.5f); } if (!struck) thud = false; break; }
            case S.Reach: at = V(0f, 0f, -0.3f * a) * (1f - home); l = Vector3.Lerp(RestL, struck ? V(-0.16f, 1.34f, 0.66f) : V(-0.45f, 1.5f, -0.2f), u); f = Rest; d = Up; ln = struck ? 12f * u : -8f * u; tw = (struck ? 22f : -18f) * u; if (struck && !thud && watch != null) { thud = true; var k9 = watch.GetComponent<LuminarKnight>(); if (k9 != null) LuminarGlow9.Rope(k9, transform); } if (!struck) thud = false; break;
            case S.Wind: at = V(0f, 0f, 2.6f * (0.45f * a * a + 0.55f * go)) * (1f - home); ln += 10f * (struck ? 0f : a); hp = struck ? 0.16f * Mathf.Sin(h * 3.14f) : 0f; break;
            case S.Door: l = Vector3.Lerp(RestL, struck ? V(-0.02f, 1.28f, 0.58f) : V(-0.08f, 1.24f, 0.30f), u); f = Vector3.Lerp(Rest, V(0.40f, 1.0f, -0.05f), u); d = Vector3.Slerp(Up, V(0.3f, 0.6f, -0.5f), u); tw = (struck ? 34f : 6f) * u; ln = (struck ? 20f : 6f) * u; bn = 0.10f + 0.06f * u; at = V(0f, 0f, 1.3f * go) * (1f - home); break;
            case S.Eye: { float g = (0.5f * a + 0.5f * go) * (1f - home) * 2.4f; at = V(Mathf.Sin(g) * 1.2f, 0f, 1.2f - Mathf.Cos(g) * 1.2f); sp = -g * 57.3f; bn = 0.04f + 0.16f * Mathf.Sin(a * 3.14f); break; }
            case S.Trumpet: if (!struck) { f = Vector3.Lerp(Rest, V(0.10f, 1.95f, 0.14f), a); d = Vector3.Slerp(Up, V(0f, 1f, 0.05f), a); } bn = struck ? 0.16f * (1f - home) : 0.03f; if (struck && h >= 1f && !thud) { thud = true; LuminarGlow9.Ring(transform.position, 4f, new Color(1f, 0.9f, 0.62f)); LuminarSounds.Play("levelUp", 0.35f); } if (!struck) thud = false; break;
        }
    }
    bool thud, sunk; Vector3 sunkFrom, sunkTo;
}
