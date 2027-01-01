using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The songbook (the browser's lyrebook.js): the songs he's written, the page he writes them on, and the one he names them with. Opened from the lyre (Tab, or Select on the pad), and by asking an
// inn's bard for a song: there he can be taught one, asked to play it, or to forget it (LuminarBard). Nothing here is for winning anything; it's only for making music.
//   On the writing page: a square is set, and heard, with a click or Ⓐ. Ⓧ or Space plays and stops it, Ⓑ or Esc steps back.
public sealed class LuminarSongbook : MonoBehaviour
{
    enum Page { Shut, List, Write, Name, Bard }
    static Page page; static int shutAt = -9; public static bool IsOpen => page != Page.Shut || Time.frameCount <= shutAt + 1;   // (still open for the press that shut it, so that B doesn't roll him and Esc doesn't put the lyre by)
    [NonSerialized] public LuminarLyre lyre;
    static LuminarSongbook main; LuminarSongs.Song song; bool dirty, loop, sureBack, sureClear; string sure = "", msg = "", name9 = ""; Vector2 scroll; CursorLockMode lockWas; bool seenWas; LuminarBard bard; LuminarInteractor actor; int opened;
    LuminarSongPlayer P => lyre.Player;

    void Awake() { main = this; page = Page.Shut; }
    public void Open() { Begin(Page.List); }
    public static bool AskBard(LuminarBard b, LuminarInteractor by) { if (main == null) return false; main.bard = b; main.actor = by; if (by != null) by.ExternalLock = true; main.Begin(Page.Bard); return true; }
    void Begin(Page p) { P.Hush(); page = p; msg = ""; sure = ""; scroll = Vector2.zero; opened = Time.frameCount; lockWas = Cursor.lockState; seenWas = Cursor.visible; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; GUI.Fresh(); }
    void Shut() { if (page == Page.Shut) return; Listen(false); P.Stop(); page = Page.Shut; song = null; Cursor.lockState = lockWas; Cursor.visible = seenWas; shutAt = Time.frameCount; bard = null; }
    void To(Page p) { Listen(p == Page.Name); page = p; msg = ""; sure = ""; sureBack = sureClear = false; scroll = Vector2.zero; GUI.Fresh(); }
    void OnDisable() { Listen(false); page = Page.Shut; if (actor != null) actor.ExternalLock = false; actor = null; }

    void Update()
    {
        if (page == Page.Shut) { if (actor != null && !IsOpen) { actor.ExternalLock = false; actor = null; } return; } var me = LuminarKnight.Main; if (me == null || !me.Health.Alive || (page != Page.Bard && !LuminarLyre.IsOut) || (page == Page.Bard && (bard == null || actor == null))) { Shut(); return; } if (Time.frameCount <= opened + 1) return;
        var k = Keyboard.current; var g = Gamepad.current; if ((k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame)) { Back(); return; }
        if (page == Page.Name) { if (k != null && k.enterKey.wasPressedThisFrame) Named(); if (k != null && k.backspaceKey.wasPressedThisFrame) Rub(); if (g != null && g.buttonWest.wasPressedThisFrame) Rub(); if (g != null && g.startButton.wasPressedThisFrame) Named(); return; }
        if (page == Page.Write && ((k != null && k.spaceKey.wasPressedThisFrame) || (g != null && g.buttonWest.wasPressedThisFrame))) PlayStop();
        if (page != Page.Bard && ((g != null && g.selectButton.wasPressedThisFrame) || (k != null && k.tabKey.wasPressedThisFrame))) { if (page == Page.Write) Back(); else Shut(); }
    }
    void Back()
    {
        if (page == Page.Name) { To(Page.Write); return; } if (page != Page.Write) { Shut(); return; }
        if (dirty && !sureBack) { sureBack = true; msg = "Not saved yet. Go back again to leave it, or Save."; return; } P.Stop(); song = null; To(Page.List);
    }

    // ---------- writing ----------
    void Write(LuminarSongs.Song s, bool fresh) { P.Stop(); song = s; dirty = false; To(Page.Write); if (fresh) msg = ""; }
    void PlayStop() { if (P.Playing) P.Stop(); else if (LuminarSongs.Silent(song)) msg = "Nothing to play yet. Set a few squares first."; else P.Play(song, loop); }
    void Changed() { dirty = true; sureBack = sureClear = false; }
    void Faster() { if (P.Playing) P.Play(song, loop); }   // (the speed's reckoned when the notes are set down)

    // ---------- naming ---------- by the keyboard, or a letter at a time
    bool listening; void Listen(bool on) { var k = Keyboard.current; if (on == listening || k == null) return; listening = on; if (on) k.onTextInput += Typed; else k.onTextInput -= Typed; }
    void Typed(char c) { if (page == Page.Name && c >= ' ' && c != 127) Add(c); }
    void Add(char c) { if (name9 == "A new song") name9 = ""; name9 = LuminarSongs.Title(name9 + c); } void Rub() { if (name9.Length > 0) name9 = name9.Substring(0, name9.Length - 1); }
    void Named() { string t = name9.Trim(); if (t != "") { if (t != song.title) Changed(); song.title = t; } To(Page.Write); }

    // ---------- drawing ----------
    static GUIStyle title, label, small, mid, button, on9; static readonly Color Panel = new Color(0.08f, 0.07f, 0.06f, 0.97f), Box = new Color(0.17f, 0.145f, 0.12f), Gold = new Color(0.90f, 0.72f, 0.34f), Ink = new Color(0.96f, 0.92f, 0.83f);
    static void Styles()
    {
        if (title != null) return; GUIStyle S(int size, Color c, bool bold, TextAnchor a) { var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, wordWrap = true, richText = true, alignment = a }; s.normal.textColor = c; return s; }
        title = S(36, Gold, true, TextAnchor.MiddleLeft); label = S(24, Ink, false, TextAnchor.MiddleLeft); small = S(20, new Color(0.84f, 0.79f, 0.69f), false, TextAnchor.MiddleLeft); mid = S(23, Ink, true, TextAnchor.MiddleCenter); button = new GUIStyle(GUI.skin.button) { fontSize = 22, wordWrap = true, richText = true }; on9 = new GUIStyle(button) { fontStyle = FontStyle.Bold }; on9.normal.textColor = new Color(1f, 0.85f, 0.45f);
    }
    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }
    void OnGUI()
    {
        if (page == Page.Shut || LuminarMenu.IsOpen) return; Styles(); var keep = GUI.matrix; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f)); Fill(new Rect(0, 0, 1920, 1080), new Color(0, 0, 0, 0.5f));
        Rect p = new Rect(130, 50, 1660, 980); Fill(p, Panel); Fill(new Rect(p.x, p.y, p.width, 4), Gold); Rect b = new Rect(p.x + 40, p.y + 24, p.width - 80, p.height - 48);
        switch (page) { case Page.List: List(b); break; case Page.Write: Paper(b); break; case Page.Name: Naming(b); break; default: AtBard(b); break; } GUI.matrix = keep;
    }
    static string About(LuminarSongs.Song s) => $"Key of {LuminarSongs.KeyName(s.key)}  ·  {LuminarSongs.MoodOf(s).name}";

    void List(Rect b)
    {
        GUI.Label(new Rect(b.x, b.y, 700, 56), "Your songs", title); GUI.Tabs(true); if (GUI.Button(new Rect(b.xMax - 180, b.y + 4, 180, 50), "Close", button)) { Shut(); return; } if (GUI.Button(new Rect(b.xMax - 480, b.y + 4, 280, 50), "Bring in a song", button)) msg = LuminarSongs.Import(); GUI.Tabs(false);
        if (GUI.Button(new Rect(b.x, b.y + 74, 320, 58), "Write a new song", button)) { Write(LuminarSongs.Blank(), true); dirty = true; return; } GUI.Label(new Rect(b.x + 350, b.y + 70, b.width - 350, 66), msg, label);
        var all = LuminarSongs.All; if (all.Count == 0) { GUI.Label(new Rect(b.x, b.y + 170, b.width, 120), "No songs yet. Start a new one: four chords and eight strings, over sixteen steps. Nothing here is for winning anything; it's only for making music.", label); return; }
        Rect view = new Rect(b.x, b.y + 156, b.width, b.height - 166); scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, view.width - 24, all.Count * 88f));
        for (int i = 0; i < all.Count; i++)
        {
            var s = all[i]; Rect r = new Rect(0, i * 88f, view.width - 30, 78); Fill(r, Box); bool going = P.Playing && P.Song.id == s.id; GUI.Label(new Rect(r.x + 18, r.y + 4, 560, 40), (s.fav ? "★ " : "") + s.title, mid2); GUI.Label(new Rect(r.x + 18, r.y + 42, 560, 32), About(s), small); float x = r.xMax - 956;
            bool B(float w, string t, bool lit = false) { var q = new Rect(x, r.y + 13, w, 52); x += w + 10; return GUI.Button(q, t, lit ? on9 : button); }
            if (B(130, going ? "Stop" : "Play", going)) { if (going) P.Stop(); else P.Play(s, false); } if (B(130, "Change")) { Write(LuminarSongs.Clean(s), false); GUI.EndScrollView(); return; } if (B(190, s.fav ? "★ Favourite" : "Favourite", s.fav)) LuminarSongs.Favour(s.id); if (B(120, "Copy")) LuminarSongs.Copy(s.id); if (B(130, "Share")) msg = LuminarSongs.Export(s.id);
            if (B(190, sure == s.id ? "Sure? It's gone" : "Delete", sure == s.id)) { if (sure == s.id) { if (going) P.Stop(); LuminarSongs.Delete(s.id); sure = ""; } else sure = s.id; }
        }
        GUI.EndScrollView();
    }
    static GUIStyle mid3; static GUIStyle mid2 => mid3 ?? (mid3 = new GUIStyle(label) { fontSize = 26, fontStyle = FontStyle.Bold, wordWrap = false });

    void Paper(Rect b)
    {
        var s = song; GUI.Tabs(true);   // (he begins on the squares)
        GUI.Label(new Rect(b.x, b.y, 980, 56), s.title, title); if (GUI.Button(new Rect(b.xMax - 480, b.y + 4, 200, 50), "Name it", button)) { name9 = s.title; To(Page.Name); GUI.Tabs(false); return; } if (GUI.Button(new Rect(b.xMax - 260, b.y + 4, 260, 50), "Back to your songs", button)) { GUI.Tabs(false); Back(); return; }
        float y = b.y + 72, x = b.x; const float H = 50f; GUI.Label(new Rect(x, y, 60, H), "Key", label); if (GUI.Button(new Rect(x + 64, y, 50, H), "<", button)) Key(-1); GUI.Label(new Rect(x + 118, y, 70, H), LuminarSongs.KeyName(s.key), mid); if (GUI.Button(new Rect(x + 192, y, 50, H), ">", button)) Key(1);
        x += 280; GUI.Label(new Rect(x, y, 80, H), "Speed", label); if (GUI.Button(new Rect(x + 88, y, 50, H), "<", button)) Speed(-4); GUI.Label(new Rect(x + 142, y, 74, H), s.tempo.ToString(), mid); if (GUI.Button(new Rect(x + 220, y, 50, H), ">", button)) Speed(4);
        x += 310; GUI.Label(new Rect(x, y, 80, H), "Mood", label); x += 84; foreach (var m in LuminarSongs.Moods) { bool lit = s.mood == m.id; if (GUI.Toggle(new Rect(x, y, 218, H), lit, m.name, button) && !lit) { s.mood = m.id; s.tempo = m.tempo; Changed(); Faster(); } x += 226; }
        y += 64; x = b.x; if (GUI.Button(new Rect(x, y, 170, H), P.Playing ? "Stop" : "Play", P.Playing ? on9 : button)) PlayStop(); bool lp = GUI.Toggle(new Rect(x + 182, y, 250, H), loop, loop ? "Round and round" : "Once through", button); if (lp != loop) { loop = lp; P.Loop = lp; }
        if (GUI.Button(new Rect(x + 444, y, 170, H), dirty ? "Save  ●" : "Save", button)) { dirty = !LuminarSongs.Save(s); sureBack = false; msg = dirty ? "It couldn't be saved on this computer." : "Saved in your songbook."; } if (GUI.Button(new Rect(x + 626, y, 220, H), sureClear ? "Sure? Rub it out" : "Rub it all out", button)) { if (sureClear) { foreach (var q in s.steps) { q.c = -1; Array.Clear(q.m, 0, q.m.Length); } Changed(); } else sureClear = true; }
        GUI.Label(new Rect(x + 870, y - 4, b.xMax - x - 870, H + 8), msg, small); GUI.Tabs(false);

        // the squares: gold for the four chords, one to a step; then the strings, high to low
        y += 68; const float left = 150f, ch = 47f; float cw = (b.width - left) / LuminarSongs.Steps; int now = P.Playing ? P.Now : -1;
        for (int i = 0; i < LuminarSongs.Steps; i++) { float cx = b.x + left + i * cw; if (now == i) Fill(new Rect(cx - 1, y - 4, cw - 4, 12 * (ch + 4) + 22), new Color(0.45f, 0.38f, 0.25f)); if (i % 4 == 0) Fill(new Rect(cx - 6, y - 2, 3, 12 * (ch + 4) + 16), new Color(0.62f, 0.48f, 0.24f, 0.9f)); }
        for (int row = 0; row < 12; row++)
        {
            bool chord = row < 4; int n = chord ? row : 11 - row; float ry = y + row * (ch + 4) + (chord ? 0 : 14); GUI.Label(new Rect(b.x, ry, left - 20, ch), chord ? LuminarSongs.ChordName(n, s.key) : "String " + (n + 1), chord ? mid : small);
            for (int i = 0; i < LuminarSongs.Steps; i++)
            {
                var st = s.steps[i]; bool set = chord ? st.c == n : st.m[n]; var r = new Rect(b.x + left + i * cw + 2, ry, cw - 10, ch); Fill(r, set ? chord ? new Color(0.90f, 0.66f, 0.22f) : new Color(0.50f, 0.82f, 0.76f) : i / 4 % 2 == 0 ? new Color(0.235f, 0.20f, 0.165f) : new Color(0.195f, 0.165f, 0.135f)); if (set && now == i) Fill(new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8), new Color(1f, 0.97f, 0.86f));
                if (!GUI.Button(r, GUIContent.none, GUIStyle.none)) continue; if (chord) { st.c = set ? -1 : n; if (!set && !P.Playing) P.Chord(n, s.key); } else { st.m[n] = !set; if (!set && !P.Playing) P.String(n, s.key); } Changed(); msg = "";
            }
        }
        GUI.Label(new Rect(b.x, b.yMax - 34, b.width, 34), GUI.UsingPad ? "A: set a square, and hear it  ·  X: play or stop  ·  B: back        Gold: the chords, one to a step.  Green: the strings." : "Click a square to set it, and hear it  ·  Space: play or stop  ·  Esc: back        Gold: the chords, one to a step.  Green: the strings.", small);
    }
    void Key(int d) { int k = Mathf.Clamp(song.key + d, -6, 6); if (k == song.key) return; song.key = k; Changed(); if (!P.Playing) P.Chord(0, k); }
    void Speed(int d) { int t = Mathf.Clamp(song.tempo + d, 60, 160); if (t == song.tempo) return; song.tempo = t; Changed(); Faster(); }

    bool low = true; static readonly string[] Letters = { "abcdefghij", "klmnopqrst", "uvwxyz'-,!", "1234567890" };
    void Naming(Rect b)
    {
        GUI.Label(new Rect(b.x, b.y, b.width, 56), "What's it called?", title); Rect r = new Rect(b.x + 120, b.y + 90, b.width - 240, 84); Fill(r, Box); Fill(new Rect(r.x, r.yMax - 4, r.width, 4), Gold); GUI.Label(new Rect(r.x + 24, r.y, r.width - 48, r.height), name9 + (Time.unscaledTime % 1f < 0.55f ? "|" : " "), new GUIStyle(label) { fontSize = 34, wordWrap = false });
        const float w = 122f, h = 78f; float x0 = b.x + (b.width - 10 * w) / 2f, y = b.y + 220; bool capital = name9 == "" || name9 == "A new song" || name9.EndsWith(" ") || !low;
        foreach (var line in Letters) { for (int i = 0; i < line.Length; i++) { char c = capital ? char.ToUpperInvariant(line[i]) : line[i]; if (GUI.Button(new Rect(x0 + i * w, y, w - 10, h - 10), c.ToString(), new GUIStyle(button) { fontSize = 30 })) Add(c); } y += h; }
        y += 10; if (GUI.Button(new Rect(x0, y, 2 * w - 10, h - 10), low ? "CAPITALS" : "small letters", button)) low = !low; if (GUI.Button(new Rect(x0 + 2 * w, y, 4 * w - 10, h - 10), "Space", button)) Add(' '); if (GUI.Button(new Rect(x0 + 6 * w, y, 2 * w - 10, h - 10), "Rub out", button)) Rub(); if (GUI.Button(new Rect(x0 + 8 * w, y, 2 * w - 10, h - 10), "Done", on9)) { Named(); return; }
        GUI.Label(new Rect(b.x, b.yMax - 40, b.width, 36), GUI.UsingPad ? "A: a letter  ·  X: rub out  ·  Start: done  ·  B: leave the name as it was" : "Type it, and press Enter  ·  Esc: leave the name as it was", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
    }

    // ---------- the bard ----------
    void AtBard(Rect b)
    {
        Vector3 at = bard.transform.position; bool has = LuminarStory.Flags.Contains("lyre"); var knows = LuminarSongs.Knows(at); var others = LuminarSongs.All.FindAll(s => !knows.Contains(s));
        GUI.Label(new Rect(b.x, b.y, 700, 56), bard.who, title); GUI.Tabs(true); if (GUI.Button(new Rect(b.xMax - 180, b.y + 4, 180, 50), "Leave him", button)) { Shut(); return; } if (bard.Busy && GUI.Button(new Rect(b.xMax - 480, b.y + 4, 280, 50), "Enough for now", button)) bard.Enough(); GUI.Tabs(false);
        GUI.Label(new Rect(b.x, b.y + 60, b.width, 66), msg != "" ? msg : !has ? "“A song, knight? The old hymns are the ones this room loves best.”" : knows.Count > 0 ? $"“I know {knows.Count} of yours now. Shall I play one, or have you another to teach me?”" : "“You carry a lyre! Teach me one of your songs, and this room will hear it long after you've gone.”", label);
        var hymns = LuminarMusic.Songs; Rect view = new Rect(b.x, b.y + 140, b.width, b.height - 150); float all = 52 + hymns.Length * 72 + (has ? 62 + Mathf.Max(1, knows.Count) * 72 + 62 + Mathf.Max(1, others.Count) * 72 : 0), y = 0, w = view.width - 30; scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, view.width - 24, all)); bool shut = false;
        void Head(string t) { GUI.Label(new Rect(4, y, w, 46), t, mid2); y += 52; } void None(string t) { GUI.Label(new Rect(22, y, w - 30, 60), t, small); y += 72; }
        bool Row(string t, string about, string act, string act2, out bool second) { Rect r = new Rect(0, y, w, 64); Fill(r, Box); y += 72; GUI.Label(new Rect(20, r.y, 700, 64), t, label); GUI.Label(new Rect(740, r.y, 340, 64), about, small); second = act2 != null && GUI.Button(new Rect(w - 220, r.y + 7, 206, 50), act2, button); return GUI.Button(new Rect(w - (act2 != null ? 440 : 220), r.y + 7, 206, 50), act, button); }
        Head("The old hymns"); for (int i = 0; i < hymns.Length; i++) if (Row(hymns[i].name, "the whole band, and the words", "Sing it", null, out _)) { bard.Hymn(i); shut = true; }
        if (has)
        {
            y += 10; Head("Songs of yours he knows"); if (knows.Count == 0) None("None yet."); foreach (var s in knows) { if (Row(s.title, About(s), "Play it", sure == s.id ? "Sure? Forget it" : "Forget it", out bool forget)) { bard.Mine(s.id); shut = true; } if (forget) { if (sure == s.id) { LuminarSongs.Forget(at, s.id); bard.Forgot(s.id); sure = ""; msg = $"“{s.title}? Gone clean out of my head.”"; } else sure = s.id; } }
            y += 10; Head("Teach him a song"); if (others.Count == 0) None(knows.Count > 0 ? "He knows every song in your book." : "You've written no songs yet. Take out the lyre, and open your songs to write one."); foreach (var s in others) if (Row(s.title, About(s), "Teach him", null, out _)) { LuminarSongs.Teach(at, s.id); msg = $"“{s.title}”. He has it by heart."; }
        }
        GUI.EndScrollView(); if (shut) Shut();
    }
}
