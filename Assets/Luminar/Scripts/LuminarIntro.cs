using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The opening: the browser game's storybook, seven pages of paper puppets (Luminar in its light, Abaddon, Sir Aldric rides out,
// Lady Elara and the twins, Tobias takes the child to Hearthvale, the call, and a verse). The pages are pictures taken from
// the browser's own intro.js (Tools/story/intro_frames.py): page0-7 the open book, show<page>_<sheet> the puppets moving,
// sixteen little frames to a sheet, six to the second. Shown when a new knight begins, and from the menu's Chapters page.
// Click, Space, Enter, E or A turns the page; Esc or B skips it.
// The puppet books of the generals (LuminarPuppetBook, Resources/Books, Tools/story/books) are read in the same way: Read(book, which pages, then).
[DefaultExecutionOrder(-100)]
public sealed class LuminarIntro : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    static LuminarIntro one; static float curtainUntil;
    public static void Curtain() { curtainUntil = Time.unscaledTime + 12f; Make(); }   // black, while the world behind it loads
    public static void Lift() => curtainUntil = 0f;
    void OnDestroy() { if (one == this) { one = null; IsOpen = false; } }
    static void Make() { if (one != null) return; var go = new GameObject("The opening"); DontDestroyOnLoad(go); one = go.AddComponent<LuminarIntro>(); }

    static readonly float[] Opening = { 8.5f, 11f, 8.5f, 9.5f, 10f, 9.5f, 7f };   // seconds to a page (intro.js)
    const float Fps = 6f, Turn = 0.9f, CoverFor = 3.4f;
    static readonly Rect Picture = new Rect(1018, 140, 662, 705);
    const float Spine = 960f, PageW = 778f, PageY = 75.6f, PageH = 864f;

    string from = "Intro/"; float[] Long = Opening; int[] order; Texture2D[] pages = new Texture2D[8];   // from: where its pictures are; order: which of them, in turn (one that hasn't happened yet is left out)
    Texture2D cover, white; readonly List<ResourceRequest> sheets = new List<ResourceRequest>();
    int page = -1; float at, fade = 1f; Action done; AudioSource music; GUIStyle hint; CursorLockMode cursorWas;

    [Serializable] sealed class Times { public float[] seconds; }
    // a puppet book: Books/<book>_..., its pages by number from 1
    public static void Read(string book, int[] which, Action then)
    {
        var a = Resources.Load<TextAsset>("Books/" + book); var t = a == null ? null : JsonUtility.FromJson<Times>(a.text); if (t == null || t.seconds == null) { Debug.LogWarning("Luminar: no puppet book called " + book); then?.Invoke(); return; }
        which = Array.FindAll(which, n => n >= 1 && n <= t.seconds.Length); Begin("Books/" + book + "_", Array.ConvertAll(which, n => t.seconds[n - 1]), which, then);
    }
    public static void Play(Action then) => Begin("Intro/", Opening, new[] { 1, 2, 3, 4, 5, 6, 7 }, then);

    static void Begin(string from, float[] seconds, int[] which, Action then)
    {
        Make(); var o = one; if (IsOpen) return; o.from = from; o.Long = seconds; o.order = which; o.pages = new Texture2D[which.Length + 1];
        o.cover = Resources.Load<Texture2D>(from + "cover"); for (int i = 0; i < o.pages.Length; i++) o.pages[i] = Resources.Load<Texture2D>(from + "page" + (i == 0 ? 0 : which[i - 1]));
        curtainUntil = 0f; o.done = then;
        if (o.cover == null || o.pages[1] == null) { Debug.LogWarning("Luminar: a storybook's pictures (Resources/Intro, Resources/Books) are missing."); o.done = null; then?.Invoke(); return; }
        IsOpen = true; o.page = 0; o.at = 0f; o.fade = 1f; Time.timeScale = 0f; o.cursorWas = Cursor.lockState; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; o.Sheets(1);
        if (o.music == null) { o.music = o.gameObject.AddComponent<AudioSource>(); o.music.spatialBlend = 0f; }
        o.music.volume = 0f; LuminarMusic.Get(2, t => { if (IsOpen && o.music != null) { o.music.clip = t.clip; o.music.loop = true; o.music.Play(); } });   // What Child Is This, softly
    }

    // the moving pictures for a page, fetched while the one before is read
    void Sheets(int p)
    {
        foreach (var s in sheets) if (s.isDone && s.asset != null) Resources.UnloadAsset(s.asset);
        sheets.Clear(); if (p < 1 || p > Long.Length) return;
        for (int i = 0; i * 16 < (int)(Long[p - 1] * Fps); i++) sheets.Add(Resources.LoadAsync<Texture2D>($"{from}show{order[p - 1]}_{i}"));
    }

    void Next() { if (page >= Long.Length) { Finish(); return; } page++; at = 0f; if (page > 1) Sheets(page); }

    void Finish()
    {
        if (!IsOpen) return; IsOpen = false; Time.timeScale = 1f; Cursor.lockState = cursorWas == CursorLockMode.Locked ? CursorLockMode.Locked : CursorLockMode.None; fade = 1f;
        var then = done; done = null; then?.Invoke();
    }

    void Update()
    {
        float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
        if (music != null) { music.volume = Mathf.MoveTowards(music.volume, IsOpen ? 0.35f : 0f, dt * 0.4f); if (!IsOpen && music.volume <= 0f && music.isPlaying) music.Stop(); }
        if (!IsOpen)
        {
            if (fade > 0f && page >= 0) { fade -= dt / 0.9f; if (fade <= 0f) { page = -1; Sheets(0); if (cover != null) Resources.UnloadAsset(cover); foreach (var p in pages) if (p != null) Resources.UnloadAsset(p); } }
            return;
        }
        Time.timeScale = 0f; at += dt;
        var kb = Keyboard.current; var pad = Gamepad.current; var mouse = Mouse.current;
        if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) { Finish(); return; }
        bool turn = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) || (pad != null && pad.buttonSouth.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame);
        if ((turn && at > 0.25f) || at >= (page == 0 ? CoverFor : Long[page - 1])) Next();
    }

    static void Part(Texture2D t, Rect from, Rect to) => GUI.DrawTextureWithTexCoords(to, t, new Rect(from.x / 1920f, 1f - from.yMax / 1080f, from.width / 1920f, from.height / 1080f));

    void OnGUI()
    {
        bool black = Time.unscaledTime < curtainUntil; if ((page < 0 && !black) || Event.current.type != EventType.Repaint) return;
        if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); hint = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter }; hint.normal.textColor = new Color(1f, 0.91f, 0.75f, 0.65f); }
        GUI.depth = -100; var keep = GUI.matrix; var tint = GUI.color; float a = black ? 1f : Mathf.Clamp01(fade);
        GUI.color = new Color(0f, 0f, 0f, a); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white);
        if (page < 0) { GUI.color = tint; return; }
        float s = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f); var all = new Rect(0, 0, 1920, 1080);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920f * s) / 2f, (Screen.height - 1080f * s) / 2f, 0f), Quaternion.identity, new Vector3(s, s, 1f));
        GUI.color = new Color(1f, 1f, 1f, a);
        if (page == 0)
        {
            float open = Mathf.SmoothStep(0f, 1f, (at - 1.1f) / 0.9f); GUI.DrawTexture(all, open < 1f ? cover : pages[0]);
            if (open > 0f && open < 1f) { GUI.color = new Color(1f, 1f, 1f, a * open); GUI.DrawTexture(all, pages[0]); }
        }
        else
        {
            float tr = Mathf.SmoothStep(0f, 1f, at / Turn); var was = pages[page - 1]; GUI.DrawTexture(all, pages[page]);
            Moving();
            if (tr < 1f)   // the old page's leaf lifts off the picture, goes over the spine, and lands with the new words on its back
            {
                Rect left = new Rect(Spine - PageW, PageY, PageW, PageH), right = new Rect(Spine, PageY, PageW, PageH); Part(was, left, left); float c = Mathf.Cos(tr * Mathf.PI), w = PageW * Mathf.Abs(c), dim = 1f - 0.35f * Mathf.Sin(tr * Mathf.PI);
                GUI.color = new Color(dim, dim, dim, a); if (c > 0f) Part(was, right, new Rect(Spine, PageY, w, PageH)); else Part(pages[page], left, new Rect(Spine - w, PageY, w, PageH));
            }
        }
        GUI.color = new Color(1f, 1f, 1f, a); GUI.Label(new Rect(0, 1010, 1920, 40), "Click, Space or A: turn the page   ·   Esc or B: skip", hint);
        GUI.matrix = keep; GUI.color = tint;
    }

    void Moving()
    {
        int n = (int)(Long[page - 1] * Fps), f = Mathf.Min(n - 1, (int)(at * Fps)), sheet = f / 16, k = f % 16; if (sheet >= sheets.Count || !sheets[sheet].isDone) return;
        var t = sheets[sheet].asset as Texture2D; if (t == null) return; const float e = 0.5f / 2048f;
        GUI.DrawTextureWithTexCoords(Picture, t, new Rect((k % 4) * 0.25f + e, 1f - (k / 4 + 1) * 0.25f + e, 0.25f - 2f * e, 0.25f - 2f * e));
    }
}
