using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// What the knight is about, and which way it lies. A thin compass at the top of the screen with a gold mark on it, one short
// line under it with how far, and a small gold diamond over the place itself once it's near. The whole of the quest's words
// come up at the left for a few seconds when it moves on, or when Tab is pressed, then go. All of it gives way to a fight, a
// window or a contest. The menu's Quests page chooses which quest is followed (the story, unless he picks an errand); its
// System page how much is shown. Down in a dungeon the mark appears once its compass has been found.
public sealed class LuminarQuestGuide : MonoBehaviour
{
    public static readonly string[] Ways = { "All of it", "Compass only", "Nothing" };
    public static int Way { get => Mathf.Clamp(PlayerPrefs.GetInt("luminar.guide", 0), 0, 2); set => PlayerPrefs.SetInt("luminar.guide", value); }
    static LuminarQuestGuide one;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make() { if (one != null) return; var go = new GameObject("Quest guide"); DontDestroyOnLoad(go); one = go.AddComponent<LuminarQuestGuide>(); }

    // ---------- which one he follows ----------
    const string Follow = "follow:";
    public static string Followed { get { foreach (var f in LuminarStory.Flags) if (f.StartsWith(Follow)) { string id = f.Substring(Follow.Length); if (LuminarErrands.Asked(id) && !LuminarErrands.Done(id)) return id; } return null; } }   // an errand's id, or null for the story
    public static void SetFollowed(string id) { LuminarStory.ClearFlags(Follow); if (id != null) LuminarStory.SetFlag(Follow + id); if (one != null) one.key = null; }

    public static string Title(string errand) { if (errand == null) return LuminarStory.CurrentTitle; var q = LuminarErrands.Get(errand); return q != null ? "An errand for " + q.giver : ""; }
    // the short line under the compass
    public static string Line(string errand)
    {
        if (errand != null) { var q = LuminarErrands.Get(errand); if (q == null) return ""; string s = LuminarErrands.Found(errand) ? "go back to " + q.giver : LuminarErrands.Short(q); return char.ToUpper(s[0]) + s.Substring(1); }
        var st = LuminarStory.CurrentStep; if (st == null) return "";
        if (st.kind == "ring") return "Ring the chapel bell"; if (st.kind == "help") return "Lend someone a hand";
        if (st.kind != "chapel") return (st.kind == "go" ? st.who.StartsWith("Behind ") ? "Go " : "Go to " : st.who == "The notice board" ? "Read " : "Speak with ") + Lower(st.who);
        return st.chapel >= 10 ? "Cast down Abaddon" : "Free " + (LuminarStory.ChapelData(st.chapel)?.general ?? "the Lumin");
    }
    static string Lower(string who) => who != null && (who.StartsWith("The ") || who.StartsWith("Behind ")) ? char.ToLower(who[0]) + who.Substring(1) : who;
    public static string Words(string errand)
    {
        if (errand == null) return LuminarStory.CurrentStep?.text ?? "";
        var q = LuminarErrands.Get(errand); if (q == null) return ""; return LuminarErrands.Found(errand) ? $"It's done. Take word back to {q.giver} in {q.town}." : $"{q.giver} of {q.town} asked you to {LuminarErrands.Short(q)}.";
    }

    // ---------- where it lies ----------
    public static Vector3? Target => one != null && one.to != null && !one.barred ? one.to.position : (Vector3?)null;   // (the map marks it)
    Transform to; float up; bool barred; string key; float lookAt, wordsUntil, shown; LuminarHud hud; GameObject oldPanel;

    void OnEnable() => SceneManager.sceneLoaded += Loaded;
    void OnDisable() => SceneManager.sceneLoaded -= Loaded;
    void Loaded(Scene s, LoadSceneMode m) { to = null; key = null; hud = null; oldPanel = null; }

    static int Chapter(string town) { foreach (var c in LuminarStory.Story.chapels) if (c.town == town) return c.index; return -1; }
    static bool Same(string a, string b) => string.Equals((a ?? "").Trim(), (b ?? "").Trim(), System.StringComparison.OrdinalIgnoreCase);

    void Find(string errand, Vector3 me)
    {
        to = null; up = 1.4f; barred = false; string here = LuminarGame.Here; bool realm = here == LuminarGame.World; int dungeon = System.Array.IndexOf(LuminarChapters.Dungeons, here), nave = System.Array.IndexOf(LuminarChapters.Naves, here);
        var points = FindObjectsByType<LuminarUsePoint>(FindObjectsInactive.Include, FindObjectsSortMode.None); Transform best = null; float near = float.MaxValue;
        void Try(LuminarUsePoint p) { float d = (p.transform.position - me).sqrMagnitude + (p.isActiveAndEnabled ? 0f : 1e8f); if (d < near) { near = d; best = p.transform; } }
        void Door(string scene) { foreach (var p in points) if (p.action == LuminarUsePoint.ActionKind.Enter && p.scene == scene) Try(p); }
        void Who(string who, string er) { foreach (var p in points) if (p.action == LuminarUsePoint.ActionKind.Talk && (er != null && p.errand == er || Same(string.IsNullOrEmpty(p.speaker) ? p.label : p.speaker, who))) Try(p); }
        int want = -1;   // the chapel whose dungeon it lies in, if it does
        if (errand != null)
        {
            var q = LuminarErrands.Get(errand);
            if (LuminarErrands.Found(errand)) Who(q.giver, errand);
            else { foreach (var p in points) if (p.action == LuminarUsePoint.ActionKind.Errand && p.errand == errand) Try(p); if (best == null) want = Chapter(q.town); else barred = !realm && !LuminarDungeon.Has("cata" + Mathf.Max(0, dungeon), "compass"); }
        }
        else
        {
            var st = LuminarStory.CurrentStep; if (st == null) return;
            if (st.kind == "go") { foreach (var p in FindObjectsByType<LuminarPlace>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (Same(p.placeName, st.who)) { float d = (p.transform.position - me).sqrMagnitude; if (d < near) { near = d; best = p.transform; } } up = 2.6f; }
            else if (st.kind == "chapel") want = st.chapel; else Who(st.who, null);
        }
        if (want >= 0 && best == null)
        {
            if (realm) { Door(LuminarChapters.Dungeons[want]); up = 1.8f; }
            else if (nave == want) { foreach (var p in points) if (p.action == LuminarUsePoint.ActionKind.General && p.Visible) Try(p); to = best; return; }   // there: he needs no telling
            else if (dungeon == want) { if (errand == null) { Door(LuminarChapters.Naves[want]); barred = !LuminarDungeon.Has("cata" + want, "compass"); } to = best; return; }
        }
        if (best == null && !realm) { Door(LuminarGame.World); up = 1.8f; }   // it's out in the world: the way out
        to = best;
    }

    static bool Busy => LuminarMenu.IsOpen || LuminarBible.IsOpen || LuminarShop.IsOpen || LuminarCampfire.IsOpen || LuminarInnGames.IsOpen || LuminarLyre.IsOut || LuminarJoust.Running || LuminarDuel.Running || LuminarMelee.Running || LuminarTourney.Running
        || LuminarHomestead.Busy || LuminarRace.Running || LuminarSurf.Running || (LuminarCompanion.Main != null && LuminarCompanion.Main.Choosing);

    void Update()
    {
        var k = LuminarKnight.Main; bool story = LuminarGame.Current != null && k != null; string errand = story ? Followed : null; string line = story ? Line(errand) : "";
        if (hud == null && Time.time >= lookAt) { hud = FindFirstObjectByType<LuminarHud>(); if (hud != null && hud.questTitle != null) oldPanel = hud.questTitle.transform.parent.gameObject; }
        if (oldPanel != null && oldPanel.name == "Quest Panel") { bool keep = !story || line == ""; if (oldPanel.activeSelf != keep) oldPanel.SetActive(keep); }   // its long words stood there always; now they come and go
        if (!story || line == "") { shown = 0f; key = null; return; }
        string now = (errand ?? "story") + "|" + (errand == null ? LuminarStory.Current.id + LuminarStory.Current.step : LuminarErrands.Found(errand) ? "back" : "out");
        if (now != key) { key = now; Find(errand, k.transform.position); lookAt = Time.time + 6f; wordsUntil = Time.time + 9f; }
        else if (Time.time >= lookAt) { lookAt = Time.time + (to == null ? 4f : 12f); Find(errand, k.transform.position); }   // someone gone home, a compass found
        var kb = Keyboard.current; if (kb != null && kb.tabKey.wasPressedThisFrame && LuminarDungeonMap.Current == null) wordsUntil = Time.time > wordsUntil - 1f ? Time.time + 7f : Time.time;
        bool fight = (k.chapel != null && k.chapel.InFight) || !k.Health.Alive;
        shown = Mathf.MoveTowards(shown, Way == 2 || Busy || fight ? 0f : 1f, Time.unscaledDeltaTime * (Busy ? 20f : 3f));
    }

    // ---------- drawn ----------
    static readonly Color Gold = new Color(0.96f, 0.78f, 0.36f), Pale = new Color(0.97f, 0.94f, 0.86f);
    static Texture2D white, diamond, chevron, glow; static GUIStyle mid, midGold, words, head;
    static void Looks()
    {
        if (white != null) return; white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply();
        diamond = Shape("diamond", 32, (x, y) => Mathf.Clamp01((0.92f - (Mathf.Abs(x) + Mathf.Abs(y))) * 9f)); chevron = Shape("chevron", 32, (x, y) => Mathf.Clamp01((0.24f - Mathf.Abs(y * 0.5f + 0.1f - (0.45f - Mathf.Abs(x) * 0.8f))) * 9f) * Mathf.Clamp01((0.85f - Mathf.Abs(x)) * 9f));
        glow = Shape("glow", 64, (x, y) => { float r = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return r * r * (3f - 2f * r); });
        GUIStyle S(int size, TextAnchor a, Color c, bool bold) { var s = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = a, wordWrap = a == TextAnchor.UpperLeft, richText = true, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal }; s.normal.textColor = c; return s; }
        mid = S(24, TextAnchor.MiddleCenter, Pale, false); midGold = S(20, TextAnchor.MiddleCenter, Gold, true); words = S(21, TextAnchor.UpperLeft, Pale, false); head = S(25, TextAnchor.UpperLeft, Gold, true);
    }
    static Texture2D Shape(string called, int n, System.Func<float, float, float> f)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = called }; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) t.SetPixel(x, y, new Color(1f, 1f, 1f, f((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f))); t.Apply(); return t;
    }
    static void Fill(Rect r, Texture2D t, Color c, float a) { GUI.color = new Color(c.r, c.g, c.b, c.a * a); GUI.DrawTexture(r, t); }
    static void Write(Rect r, string s, GUIStyle st, float a) { GUI.color = new Color(0f, 0f, 0f, 0.75f * a); var c = st.normal.textColor; st.normal.textColor = Color.white; GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), Plain(s), st); st.normal.textColor = c; GUI.color = new Color(1f, 1f, 1f, a); GUI.Label(r, s, st); }
    static string Plain(string s) => s.IndexOf('<') < 0 ? s : System.Text.RegularExpressions.Regex.Replace(s, "</?color[^>]*>", "");

    void OnGUI()
    {
        if (shown <= 0.01f || Event.current.type != EventType.Repaint) return; var cam = Camera.main; var k = LuminarKnight.Main; if (cam == null || k == null || key == null) return;
        Looks(); var keep = GUI.matrix; var tint = GUI.color; float s = Screen.height / 1080f, wide = Screen.width / s; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f)); GUI.depth = 5;
        string errand = Followed; Draw(wide, shown, cam.transform.eulerAngles.y, to != null && !barred ? to.position + Vector3.up * up : (Vector3?)null, k.transform.position, cam, s, Line(errand), Title(errand), Words(errand), Mathf.Clamp01(wordsUntil - Time.time), barred);
        GUI.matrix = keep; GUI.color = tint;
    }

    // everything on a screen 1080 high and so wide (the preview tool draws with this too)
    static void Draw(float wide, float a, float facing, Vector3? target, Vector3 me, Camera cam, float s, string line, string title, string all, float card, bool barred)
    {
        float cx = wide / 2f, half = 270f, y = 34f; const float Span = 90f;   // degrees either side
        Fill(new Rect(cx - half * 1.6f, y - 62f, half * 3.2f, 160f), glow, new Color(0f, 0f, 0f, 0.62f), a);
        for (int i = 0; i < 12; i++) { float x0 = -half + i * half / 6f; Fill(new Rect(cx + x0, y + 13f, half / 6f, 2f), white, Pale, a * 0.75f * Edge((x0 + half / 12f) / half)); }
        for (int d = 0; d < 360; d += 15)
        {
            float off = Mathf.DeltaAngle(facing, d); if (Mathf.Abs(off) > Span) continue; float x = cx + off / Span * half, e = a * Edge(off / Span);
            if (d % 90 == 0) Write(new Rect(x - 20f, y - 17f, 40f, 28f), d == 0 ? "N" : d == 90 ? "E" : d == 180 ? "S" : "W", midGold, e); else Fill(new Rect(x - 1f, y + (d % 45 == 0 ? 2f : 6f), 2f, d % 45 == 0 ? 11f : 7f), white, Pale, e * 0.85f);
        }
        float far = 0f;
        if (target != null)
        {
            Vector3 v = target.Value - me; v.y = 0f; far = v.magnitude; float off = Mathf.DeltaAngle(facing, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg), t = Mathf.Clamp(off / Span, -1f, 1f); float x = cx + t * half;
            if (far < 1.5f) { x = cx; off = 0f; }
            if (Mathf.Abs(off) <= Span) { Fill(new Rect(x - 18f, y - 4f, 36f, 36f), glow, Gold, a * 0.45f); Fill(new Rect(x - 11f, y + 3f, 22f, 22f), diamond, Gold, a); }
            else { var m = GUI.matrix; float side = Mathf.Sign(off); LuminarUi.Turn(side * 90f, new Vector2(cx + side * (half + 14f), y + 14f)); Fill(new Rect(cx + side * (half + 14f) - 11f, y + 3f, 22f, 22f), chevron, Gold, a); GUI.matrix = m; }   // it's behind him: turn this way
        }
        Write(new Rect(cx - 420f, y + 27f, 840f, 34f), line + (target != null && far > 3f ? $"   <color=#F5C75C>{Far(far)}</color>" : barred ? "   <color=#C9B98F>(find the compass, or Tab: map)</color>" : ""), mid, a);
        // over the place itself
        if (target != null && cam != null && Way == 0 && far > 3.5f && far < 220f)
        {
            Vector3 p = cam.WorldToScreenPoint(target.Value); if (p.z > 0f) { float px = p.x / s, py = (Screen.height - p.y) / s, b = a * Mathf.Clamp01((far - 3.5f) / 2f) * Mathf.Clamp01((220f - far) / 40f) * 0.9f; float r = Mathf.Lerp(13f, 8f, far / 150f); if (py > 110f) { Fill(new Rect(px - r * 2f, py - r * 2f, r * 4f, r * 4f), glow, Gold, b * 0.35f); Fill(new Rect(px - r, py - r, r * 2f, r * 2f), diamond, Gold, b); } }
        }
        // the whole of it, for a little while
        if (card > 0f)
        {
            float h = 62f + GUI.Tall(words, all, 470f), c = a * card; Fill(new Rect(36f, 36f, 520f, h), white, new Color(0.05f, 0.05f, 0.07f, 0.62f), c); Fill(new Rect(36f, 36f, 4f, h), white, Gold, c);
            Write(new Rect(60f, 46f, 480f, 36f), title, head, c); Write(new Rect(60f, 84f, 470f, h), all, words, c);
        }
    }
    static float Edge(float t) => Mathf.Clamp01((1f - Mathf.Abs(t)) * 2.6f);
    static string Far(float m) => m >= 1000f ? $"{m / 1000f:0.0} km" : m >= 100f ? $"{Mathf.Round(m / 10f) * 10f:0} m" : $"{m:0} m";
}
