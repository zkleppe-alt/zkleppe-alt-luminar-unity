using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;

// What every screen is drawn through. A script that draws words or buttons says "using GUI = LuminarUi;" at its top and then goes on as it would with Unity's own GUI. What it gains:
//  · the words: as large as their place has room for (the menu's System page: Normal, Large, Largest), never too dim to read, and on a dark box of their own wherever nothing dark lies behind them already;
//  · the gamepad: the left stick or the d-pad goes from button to button (the one it's on is ringed in gold), A presses it, left and right move a slider, and the right stick runs a long list up and down.
// A screen that has its own way with the pad says "using var quiet = GUI.Quiet();" before it draws its buttons.
public static class LuminarUi
{
    // turn what's drawn next about a place on the page. (Unity's own RotateAroundPivot takes the place in the screen's dots, so on a page drawn to another size, as ours are, things flew off round the wrong one)
    public static void Turn(float degrees, Vector2 at) { var keep = UnityEngine.GUI.matrix; UnityEngine.GUI.matrix = Matrix4x4.identity; GUIUtility.RotateAroundPivot(degrees, at); UnityEngine.GUI.matrix = keep * UnityEngine.GUI.matrix; }
    // ---------- as Unity's own ----------
    public static Matrix4x4 matrix { get => UnityEngine.GUI.matrix; set => UnityEngine.GUI.matrix = value; }
    public static Color color { get => UnityEngine.GUI.color; set => UnityEngine.GUI.color = value; }
    public static Color backgroundColor { get => UnityEngine.GUI.backgroundColor; set => UnityEngine.GUI.backgroundColor = value; }
    public static bool enabled { get => UnityEngine.GUI.enabled; set => UnityEngine.GUI.enabled = value; }
    public static int depth { get => UnityEngine.GUI.depth; set => UnityEngine.GUI.depth = value; }
    public static GUISkin skin => UnityEngine.GUI.skin;
    public static void DrawTexture(Rect r, Texture t) { UnityEngine.GUI.DrawTexture(r, t); Behind(r); }
    public static void DrawTexture(Rect r, Texture t, ScaleMode m) { UnityEngine.GUI.DrawTexture(r, t, m); Behind(r); }
    public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect c) { UnityEngine.GUI.DrawTextureWithTexCoords(r, t, c); Behind(r); }
    public static void Box(Rect r, string s) { UnityEngine.GUI.Box(r, s); Behind(r); }

    // ---------- the words ----------
    public static readonly string[] Sizes = { "Normal", "Large", "Largest" }; static readonly float[] grow = { 1f, 1.2f, 1.4f }; static int size = -1;
    public static int Size { get { if (size < 0) size = Mathf.Clamp(PlayerPrefs.GetInt("luminar.words", 1), 0, 2); return size; } set { size = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt("luminar.words", size); fits.Clear(); tags.Clear(); } }
    static int Bigger(int was) { float g = grow[Size]; if (was >= 30) g = 1f + (g - 1f) * 0.4f; return Mathf.RoundToInt(was * g); }

    static readonly Dictionary<(string, int, int, int, int), int> fits = new Dictionary<(string, int, int, int, int), int>(); static readonly Dictionary<(string, int), string> tags = new Dictionary<(string, int), string>(); static readonly GUIContent one = new GUIContent();
    static int Was(GUIStyle st) => st.fontSize > 0 ? st.fontSize : 13;
    // the largest size, up to the one that's wanted, at which these words keep inside their place
    static int Fit(GUIStyle st, string s, float w, float h)
    {
        int was = Was(st), kind = ((int)st.fontStyle << 1) | (st.wordWrap ? 1 : 0); var key = (s, was, Mathf.RoundToInt(w), Mathf.RoundToInt(h), kind); if (fits.TryGetValue(key, out int n)) return n; if (fits.Count > 3000) fits.Clear();
        int least = Mathf.Min(was, Mathf.Max(14, Mathf.RoundToInt(was * 0.8f))), keep = st.fontSize; for (n = Mathf.Max(Bigger(was), least); n > least; n--)
        {
            st.fontSize = n; one.text = Sized(s, was, n); if (st.wordWrap) { if (st.CalcHeight(one, w) <= h + 3f) break; } else { var c = st.CalcSize(one); if (c.x <= w + 1f && c.y <= h + 5f) break; }
        }
        st.fontSize = keep; fits[key] = n; return n;
    }
    static readonly Regex sizeTag = new Regex(@"<size=(\d+)>"), colourTag = new Regex(@"</?color[^>]*>");
    static string Sized(string s, int was, int now) { if (was == now || s.IndexOf("<size=", System.StringComparison.Ordinal) < 0) return s; var key = (s, was * 1000 + now); if (tags.TryGetValue(key, out string t)) return t; if (tags.Count > 1000) tags.Clear(); return tags[key] = sizeTag.Replace(s, m => $"<size={Mathf.RoundToInt(int.Parse(m.Groups[1].Value) * now / (float)was)}>"); }
    // how tall a run of words will stand at this width, at the size they'll be drawn (for pages that lay one thing under another)
    public static float Tall(GUIStyle st, string s, float w) { int was = Was(st), n = Bigger(was), keep = st.fontSize; st.fontSize = n; one.text = Sized(s ?? "", was, n); float h = st.CalcHeight(one, w); st.fontSize = keep; return h + 1f; }

    public static float Wide(GUIStyle st, string s) { int was = Was(st), n = Bigger(was), keep = st.fontSize; st.fontSize = n; one.text = Sized(s, was, n); float w = st.CalcSize(one).x; st.fontSize = keep; return w; }
    public static void Back(Rect r) { Mind(); r.position += origin; behind.Add(r); }   // something dark has been laid here by other means

    static float Light(Color c) => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
    static Color Clear(Color c) { float l = Light(c); if (l < 0.3f || l > 0.72f) return c; float k = 0.72f / l; return new Color(Mathf.Min(1f, c.r * k), Mathf.Min(1f, c.g * k), Mathf.Min(1f, c.b * k), c.a); }

    public static void Label(Rect r, string s) => Label(r, s, UnityEngine.GUI.skin.label);
    public static void Label(Rect r, string s, GUIStyle st)
    {
        if (string.IsNullOrEmpty(s)) return; if (Event.current != null && Event.current.type != EventType.Repaint) return; Mind();
        int was = Was(st), n = Fit(st, s, r.width, r.height), keep = st.fontSize; Color ink = st.normal.textColor, clear = Clear(ink); st.fontSize = n; st.normal.textColor = clear; s = Sized(s, was, n); var tint = UnityEngine.GUI.color; Color shown = new Color(clear.r * tint.r, clear.g * tint.g, clear.b * tint.b, clear.a * tint.a);
        if (shown.a > 0.02f && Light(shown) > 0.3f)
        {
            one.text = s; var c = st.CalcSize(one); bool wraps = st.wordWrap && c.x > r.width; float w = Mathf.Min(c.x, r.width), h = wraps ? st.CalcHeight(one, r.width) : c.y; int a = (int)st.alignment, across = a % 3, down = a / 3;   // (as TextAnchor counts them: three across, three down)
            float x = r.x + (r.width - w) * 0.5f * across, y = r.y + (r.height - h) * 0.5f * down;
            if (!Backed(new Vector2(x + w / 2f, y + h / 2f), w))
            {
                if (n < 40) Plate(new Rect(x - 14f, y - 5f, w + 28f, h + 10f), 0.74f * shown.a);
                else { string dark = colourTag.Replace(s, ""); st.normal.textColor = Color.black; UnityEngine.GUI.color = new Color(1f, 1f, 1f, 0.75f * shown.a); foreach (var o in round) UnityEngine.GUI.Label(new Rect(r.x + o.x, r.y + o.y, r.width, r.height), dark, st); UnityEngine.GUI.color = tint; st.normal.textColor = clear; }
            }
        }
        UnityEngine.GUI.Label(r, s, st); st.fontSize = keep; st.normal.textColor = ink;
    }
    static readonly Vector2[] round = { new Vector2(-2f, 0f), new Vector2(2f, 0f), new Vector2(0f, -2f), new Vector2(2f, 3f) };
    // a dark box with soft corners
    public static void Plate(Rect r, float a) { var k = UnityEngine.GUI.color; UnityEngine.GUI.color = Color.white; UnityEngine.GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.05f, 0.045f, 0.06f, a), 0f, 9f); UnityEngine.GUI.color = k; }
    // one line for the whole screen to see, a good size on any window: how far down it stands, 0 to 1, and where across
    static GUIStyle note; public static void Note(float down, string s, float across = 0.5f)
    {
        if (string.IsNullOrEmpty(s)) return; if (note == null) { note = new GUIStyle(UnityEngine.GUI.skin.label) { fontSize = 24, wordWrap = true }; note.normal.textColor = new Color(0.97f, 0.94f, 0.86f); } note.alignment = across < 0.3f ? TextAnchor.MiddleLeft : across > 0.7f ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
        var keep = UnityEngine.GUI.matrix; float k = Screen.height / 1080f, wide = Screen.width / k; UnityEngine.GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f)); float w = Mathf.Min(1100f, wide - 60f); Label(new Rect(30f + (wide - 60f - w) * across, down * 1080f - 34f, w, 68f), s, note); UnityEngine.GUI.matrix = keep;
    }

    // what dark (or painted) things have been laid down this frame, for words to lie on
    static readonly List<Rect> behind = new List<Rect>(); static int mindOf = -1; static Vector2 origin;
    static void Mind() { if (mindOf == Time.frameCount) return; tabs = false; mindOf = Time.frameCount; behind.Clear(); origin = Vector2.zero; inView = false; }
    static void Behind(Rect r) { if (Event.current != null && Event.current.type != EventType.Repaint) return; Mind(); if (UnityEngine.GUI.color.a < 0.4f || r.width < 40f || r.height < 16f) return; r.position += origin; behind.Add(r); if (behind.Count > 400) behind.RemoveAt(40); }
    static bool Backed(Vector2 at, float w) { at += origin; for (int i = behind.Count - 1; i >= 0; i--) if (behind[i].Contains(at) && behind[i].width > w * 0.6f) return true; return false; }

    // ---------- the gamepad ----------
    struct Spot { public Rect r, view; public Vector2 slid; public bool inView, tab, slider; public Vector2 At => inView ? view.position - slid + r.center : r.center; }   // r: where it was drawn; view: the list it's in, if it's in one, and how far that has been run along
    static List<Spot> now = new List<Spot>(), last = new List<Spot>(); static int frame = -9; static Spot? focus; static bool drop, press, reveal, inView, tabs; static Rect view; static Vector2 slid; static int nudge; static float again; static Vector2Int held;
    public static bool Plain; public static bool UsingPad; public struct Hush : System.IDisposable { public bool was; public void Dispose() => Plain = was; } public static Hush Quiet() { var h = new Hush { was = Plain }; Plain = true; return h; }   // UsingPad: the pad was the last thing he touched (LuminarPadWatch)
    // another page has come up: begin again at its first button
    public static void Fresh() => drop = true;
    public static void Tabs(bool on) => tabs = on;   // the buttons drawn between these two are the page's tabs: they can be gone to, but it doesn't begin on them
    static bool Same(Spot a, Spot b) => a.inView == b.inView && (!a.inView || (a.view.position - b.view.position).sqrMagnitude < 9f) && (a.r.center - b.r.center).sqrMagnitude < 64f;
    static Spot Here(Rect r) => new Spot { r = r, view = view, slid = slid, inView = inView, tab = tabs };
    public static bool On(Rect r) => UsingPad && focus != null && Same(focus.Value, Here(r));

    static void Turn()
    {
        if (frame == Time.frameCount) return; bool after = frame == Time.frameCount - 1; frame = Time.frameCount; var t = last; last = now; now = t; now.Clear(); press = false; nudge = 0; if (!after || drop) { last.Clear(); focus = null; drop = false; held = Vector2Int.zero; }
        var pad = Gamepad.current; if (pad == null || last.Count == 0) return; if (!UsingPad) { focus = null; return; }
        if (focus == null) { int first = last.FindIndex(q => !q.tab && Seen(q)); focus = last[first < 0 ? 0 : first]; held = Way(pad); again = Time.unscaledTime + 0.38f; return; }   // (a stick still pushed from walking doesn't carry him off down the page)
        int at = last.FindIndex(q => Same(q, focus.Value)); if (at < 0) { float best = 1e9f; for (int i = 0; i < last.Count; i++) { float d = (last[i].At - focus.Value.At).sqrMagnitude + (last[i].tab ? 1e6f : 0f); if (d < best) { best = d; at = i; } } } focus = last[at];
        var w = Way(pad); bool step = w != Vector2Int.zero && (w != held || Time.unscaledTime > again); if (step) again = Time.unscaledTime + (w != held ? 0.38f : 0.12f); held = w;
        if (step) { if (focus.Value.slider && w.x != 0) nudge = w.x; else Go(w); } press = pad.buttonSouth.wasPressedThisFrame;
    }
    static Vector2Int Way(Gamepad p) { Vector2 s = p.leftStick.ReadValue() + p.dpad.ReadValue(); return s.magnitude < 0.55f ? Vector2Int.zero : Mathf.Abs(s.x) > Mathf.Abs(s.y) ? new Vector2Int(s.x > 0f ? 1 : -1, 0) : new Vector2Int(0, s.y > 0f ? -1 : 1); }   // (down the page is +y)
    static bool Seen(Spot q) { if (!q.inView) return true; var a = q.At; return q.view.Contains(a); }
    static void Go(Vector2Int w)
    {
        var f = focus.Value; Rect a = f.r; a.center = f.At; float best = 1e9f; Spot? to = null; foreach (var q in last)
        {
            if (Same(q, f)) continue; bool kin = q.inView && f.inView && (q.view.position - f.view.position).sqrMagnitude < 9f; if (!kin && !Seen(q)) continue; Rect b = q.r; b.center = q.At; Vector2 d = b.center - a.center; float ahead = d.x * w.x + d.y * w.y; if (ahead < 4f) continue;
            float gap = w.x != 0 ? (w.x > 0 ? b.xMin - a.xMax : a.xMin - b.xMax) : (w.y > 0 ? b.yMin - a.yMax : a.yMin - b.yMax), off = w.x != 0 ? Mathf.Max(0f, Mathf.Max(b.yMin - a.yMax, a.yMin - b.yMax)) : Mathf.Max(0f, Mathf.Max(b.xMin - a.xMax, a.xMin - b.xMax)), lean = w.x != 0 ? Mathf.Abs(d.y) : Mathf.Abs(d.x);
            if (w.x != 0 && off > ahead * 1.5f) continue; float cost = Mathf.Max(0f, gap) + off * 3f + lean * 0.3f; if (gap < -Mathf.Min(w.x != 0 ? a.width : a.height, w.x != 0 ? b.width : b.height) * 0.5f) cost += 400f; if (cost < best) { best = cost; to = q; }
        }
        if (to != null) { focus = to; reveal = true; LuminarSounds.Play("blip", 1.3f); }
    }
    // a button's turn: put down where it is, ring it if he's on it, and say whether he's pressed it
    static bool Take(Rect r, bool slider = false)
    {
        if (Plain || Event.current == null || Event.current.type != EventType.Repaint) return false; Mind(); Turn(); if (!UnityEngine.GUI.enabled) return false; var q = Here(r); q.slider = slider; now.Add(q); if (!On(r)) return false; Ring(r);
        if (!press) return false; press = false; return true;
    }
    static void Ring(Rect r) { var k = UnityEngine.GUI.color; UnityEngine.GUI.color = Color.white; float s = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f); UnityEngine.GUI.DrawTexture(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Color.Lerp(new Color(1f, 0.80f, 0.30f), new Color(1f, 0.95f, 0.72f), s), 4f, 8f); UnityEngine.GUI.color = k; }

    static bool Press(Rect r, string s, GUIStyle st)
    {
        if (string.IsNullOrEmpty(s)) return UnityEngine.GUI.Button(r, s ?? "", st); int was = Was(st), keep = st.fontSize, n = Fit(st, s, r.width - 12f, r.height - 4f); st.fontSize = n; bool hit = UnityEngine.GUI.Button(r, Sized(s, was, n), st); st.fontSize = keep; return hit;
    }
    public static bool Button(Rect r, string s) => Button(r, s, UnityEngine.GUI.skin.button);
    public static bool Button(Rect r, string s, GUIStyle st) { bool hit = Press(r, s, st); return Take(r) || hit; }
    public static bool Button(Rect r, GUIContent c, GUIStyle st) { bool hit = UnityEngine.GUI.Button(r, c, st); return Take(r) || hit; }
    public static bool Toggle(Rect r, bool on, string s, GUIStyle st) { int was = Was(st), keep = st.fontSize, n = Fit(st, s, r.width - 12f, r.height - 4f); st.fontSize = n; bool now9 = UnityEngine.GUI.Toggle(r, on, Sized(s, was, n), st); st.fontSize = keep; return Take(r) ? !on : now9; }
    public static float HorizontalSlider(Rect r, float v, float a, float b) { float n = UnityEngine.GUI.HorizontalSlider(r, v, a, b); Take(r, true); if (nudge != 0 && !Plain && On(r)) { n = Mathf.Clamp(v + nudge * (b - a) / 20f, a, b); nudge = 0; } return n; }

    public static Vector2 BeginScrollView(Rect r, Vector2 at, Rect all)
    {
        if (!Plain && Event.current != null && Event.current.type == EventType.Repaint)
        {
            Mind(); Turn(); float most = Mathf.Max(0f, all.height - r.height); var pad = Gamepad.current; if (pad != null) { float y = pad.rightStick.ReadValue().y; if (Mathf.Abs(y) > 0.2f) at.y = Mathf.Clamp(at.y - y * 1100f * Mathf.Min(Time.unscaledDeltaTime, 0.05f), 0f, most); }
            if (reveal && focus != null && focus.Value.inView && (focus.Value.view.position - r.position).sqrMagnitude < 9f)
            { var f = focus.Value; float top = f.r.y - 12f, foot = f.r.yMax + 12f; if (top < at.y) at.y = top; else if (foot > at.y + r.height) at.y = foot - r.height; at.y = Mathf.Clamp(at.y, 0f, most); reveal = false; }
        }
        at = UnityEngine.GUI.BeginScrollView(r, at, all); Mind(); slid = at; origin = r.position - at; inView = true; view = r; return at;
    }
    public static Vector2 BeginScrollView(Rect r, Vector2 at, Rect all, bool across, bool down) { at = UnityEngine.GUI.BeginScrollView(r, at, all, across, down); Mind(); slid = at; origin = r.position - at; inView = true; view = r; return at; }
    public static void EndScrollView() { UnityEngine.GUI.EndScrollView(); inView = false; origin = Vector2.zero; }
}
