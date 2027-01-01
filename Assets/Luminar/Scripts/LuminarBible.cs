using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The Bible he's given when his first chapel is clean: the whole of the King James Version (public domain), to open anywhere and read, as in the browser game (bible.js). It opens from the menu, on the page
// of his things. Books, chapters, a chapter at a time; it keeps his place. The text is Resources/Bible/kjv.bytes, gzipped: "#" a book, "=" a chapter, then a line to a verse ("¶" begins a paragraph).
public sealed class LuminarBible : MonoBehaviour
{
    public const string Flag = "item:bible", Place = "bible:at:";
    public static bool Has => LuminarStory.Flags.Contains(Flag);
    public sealed class Book { public string name; public readonly List<List<string>> chapters = new List<List<string>>(); }
    static List<Book> books;
    public static List<Book> Books
    {
        get
        {
            if (books != null) return books; books = new List<Book>(); var t = Resources.Load<TextAsset>("Bible/kjv"); if (t == null) return books;
            using (var g = new GZipStream(new MemoryStream(t.bytes), CompressionMode.Decompress)) using (var r = new StreamReader(g, Encoding.UTF8))
            { string l; while ((l = r.ReadLine()) != null) { if (l.Length == 0) continue; if (l[0] == '#') books.Add(new Book { name = l.Substring(1) }); else if (l[0] == '=') books[books.Count - 1].chapters.Add(new List<string>()); else { var c = books[books.Count - 1].chapters; c[c.Count - 1].Add(l); } } }
            return books;
        }
    }

    enum Page { Shut, Read, Books, Chapters }
    static LuminarBible main; static int shutAt = -9; Page page; int b, c, pick, opened; Vector2 scroll; LuminarInteractor actor; CursorLockMode lockWas; bool seenWas; readonly List<(string text, float y, float h)> laid = new List<(string, float, float)>(); float tall; string laidFor;
    public static bool IsOpen => (main != null && main.page != Page.Shut) || Time.frameCount <= shutAt + 1;

    public static void Open()
    {
        if (!Has || LuminarKnight.Main == null || Books.Count == 0) return; if (main == null) main = new GameObject("The Bible").AddComponent<LuminarBible>(); main.Begin();
    }
    void Begin()
    {
        b = 42; c = 0; foreach (var f in LuminarStory.Flags) if (f.StartsWith(Place)) { var q = f.Substring(Place.Length).Split(':'); if (q.Length == 2 && int.TryParse(q[0], out int i) && int.TryParse(q[1], out int j)) { b = i; c = j; } } Mend();   // (the Gospel of John, until he has a place of his own)
        actor = LuminarKnight.Main.interactions; if (actor != null) actor.ExternalLock = true; lockWas = Cursor.lockState; seenWas = Cursor.visible; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; opened = Time.frameCount; To(Page.Read);
    }
    void Mend() { b = Mathf.Clamp(b, 0, Books.Count - 1); c = Mathf.Clamp(c, 0, Books[b].chapters.Count - 1); }
    void To(Page p) { page = p; scroll = Vector2.zero; GUI.Fresh(); }
    void Shut()
    {
        if (page == Page.Shut) return; page = Page.Shut; shutAt = Time.frameCount; Cursor.lockState = lockWas; Cursor.visible = seenWas; if (actor != null) actor.ExternalLock = false; actor = null; LuminarStory.ClearFlags(Place); LuminarStory.SetFlag($"{Place}{b}:{c}");
    }
    void OnDestroy() { if (actor != null) actor.ExternalLock = false; if (main == this) main = null; }
    void Turn(int by) { c += by; if (c < 0) { if (b == 0) { c = 0; return; } b--; c = Books[b].chapters.Count - 1; } else if (c >= Books[b].chapters.Count) { if (b == Books.Count - 1) { c--; return; } b++; c = 0; } To(Page.Read); }

    void Update()
    {
        if (page == Page.Shut) return; var me = LuminarKnight.Main; if (me == null || !me.Health.Alive) { Shut(); return; } Cursor.lockState = CursorLockMode.None; Cursor.visible = true; if (Time.frameCount <= opened + 1) return;
        var k = Keyboard.current; var g = Gamepad.current; if ((k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame)) { if (page == Page.Read) Shut(); else To(page == Page.Chapters ? Page.Books : Page.Read); return; }
        if (page != Page.Read) return; if ((k != null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)) || (g != null && g.rightShoulder.wasPressedThisFrame)) Turn(1); else if ((k != null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)) || (g != null && g.leftShoulder.wasPressedThisFrame)) Turn(-1);
        if (k != null) { float by = (k.downArrowKey.isPressed || k.sKey.isPressed ? 1f : 0f) - (k.upArrowKey.isPressed || k.wKey.isPressed ? 1f : 0f); scroll.y = Mathf.Max(0f, scroll.y + by * 900f * Time.unscaledDeltaTime); if (k.spaceKey.wasPressedThisFrame) scroll.y += 620f; }
    }

    static GUIStyle title, text, button, here; static readonly Color Ink = new Color(0.16f, 0.11f, 0.07f), Leaf = new Color(0.93f, 0.87f, 0.74f), Hide = new Color(0.25f, 0.15f, 0.09f);
    static void Styles()
    {
        if (title != null) return; title = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; title.normal.textColor = Ink; text = new GUIStyle(GUI.skin.label) { fontSize = 27, wordWrap = true, richText = true, alignment = TextAnchor.UpperLeft }; text.normal.textColor = Ink;
        button = new GUIStyle(GUI.skin.button) { fontSize = 22 }; here = new GUIStyle(button) { fontStyle = FontStyle.Bold }; here.normal.textColor = new Color(1f, 0.85f, 0.45f);
    }
    static void Fill(Rect r, Color k) { var o = GUI.color; GUI.color = k; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }

    void OnGUI()
    {
        if (page == Page.Shut) return; Styles(); GUI.depth = -40; var keep = GUI.matrix; float s = Screen.height / 1080f, W = Screen.width / s; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f)); Fill(new Rect(0, 0, W, 1080), new Color(0, 0, 0, 0.6f));
        float w = Mathf.Min(1180f, W - 60f); Rect p = new Rect((W - w) / 2f, 30, w, 1020); Fill(new Rect(p.x - 14, p.y - 10, p.width + 28, p.height + 20), Hide); Fill(p, Leaf); var bk = Books[b];
        if (GUI.Button(new Rect(p.x + 24, p.y + 20, 150, 50), page == Page.Read ? "Books" : "Back to it", button)) To(page == Page.Read ? Page.Books : Page.Read); if (GUI.Button(new Rect(p.xMax - 174, p.y + 20, 150, 50), "Close", button)) { Shut(); GUI.matrix = keep; return; }
        GUI.Label(new Rect(p.x + 190, p.y + 16, p.width - 380, 58), page == Page.Read ? $"{(bk.name == "Psalms" ? "Psalm" : bk.name)} {c + 1}" : page == Page.Books ? "The Holy Bible" : Books[pick].name, title); Rect v = new Rect(p.x + 50, p.y + 92, p.width - 100, 840);
        if (page == Page.Read) Read(v, bk); else if (page == Page.Books) Shelf(v); else Chapters(v);
        if (page == Page.Read) { if (GUI.Button(new Rect(p.x + 50, p.yMax - 70, 260, 50), "The chapter before", button)) Turn(-1); if (GUI.Button(new Rect(p.xMax - 310, p.yMax - 70, 260, 50), "The next chapter", button)) Turn(1); } GUI.matrix = keep;
    }

    void Read(Rect v, Book bk)
    {
        float w = v.width - 34f; string now = $"{b}:{c}:{w:0}:{GUI.Size}"; if (laidFor != now)   // set out a few verses to a run of words, a paragraph's space between them
        {
            laidFor = now; laid.Clear(); tall = 0f; var ch = bk.chapters[c]; var run = new StringBuilder(); int n = 0; void Lay(bool gap) { if (run.Length == 0) return; string t = run.ToString(); float h = GUI.Tall(text, t, w); laid.Add((t, tall, h)); tall += h + (gap ? 14f : 2f); run.Clear(); n = 0; }
            for (int i = 0; i < ch.Count; i++) { bool para = ch[i].StartsWith("¶"); if ((para && n > 0) || n >= 10) Lay(para); run.Append(run.Length > 0 ? "  " : "").Append($"<color=#9a5a22><b>{i + 1}</b></color> ").Append(para ? ch[i].Substring(1).TrimStart() : ch[i]); n++; } Lay(false);
        }
        scroll = GUI.BeginScrollView(v, scroll, new Rect(0, 0, w, Mathf.Max(tall + 20f, 10f))); foreach (var (t, y, h) in laid) if (y + h > scroll.y - 40f && y < scroll.y + v.height + 40f) GUI.Label(new Rect(0, y, w, h + 8f), t, text); GUI.EndScrollView();
    }
    void Shelf(Rect v)
    {
        int across = 5; float w = (v.width - 30f) / across; int rows = (Books.Count + across - 1) / across + 1; scroll = GUI.BeginScrollView(v, scroll, new Rect(0, 0, v.width - 24f, rows * 58f + 40f)); float y = 0f; int at = 0;
        for (int i = 0; i < Books.Count; i++) { if (i == 39) { y += 58f + 22f; at = 0; } else if (at == across) { at = 0; y += 58f; } if (GUI.Button(new Rect(at * w, y, w - 8f, 50f), Books[i].name, i == b ? here : button)) { pick = i; To(Page.Chapters); break; } at++; } GUI.EndScrollView();
    }
    void Chapters(Rect v)
    {
        int across = 12; float w = (v.width - 30f) / across; int many = Books[pick].chapters.Count; scroll = GUI.BeginScrollView(v, scroll, new Rect(0, 0, v.width - 24f, (many / across + 1) * 58f + 10f));
        for (int i = 0; i < many; i++) if (GUI.Button(new Rect(i % across * w, i / across * 58f, w - 8f, 50f), (i + 1).ToString(), pick == b && i == c ? here : button)) { b = pick; c = i; To(Page.Read); break; } GUI.EndScrollView();
    }
}
