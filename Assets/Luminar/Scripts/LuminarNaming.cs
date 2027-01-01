using System;
using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// Writing a name: typed, or a letter at a time with the pad. (A song's: LuminarSongbook. A ship's: LuminarShip.)
public sealed class LuminarNaming
{
    public string text = ""; readonly string blank; readonly Func<string, string> clean; bool low = true, listening; static GUIStyle big, key, done; static readonly string[] Letters = { "abcdefghij", "klmnopqrst", "uvwxyz'-,!", "1234567890" };
    public LuminarNaming(string blank, Func<string, string> clean) { this.blank = blank; this.clean = clean; }   // blank: a name that's only there till he gives it one of his own
    public void Listen(bool on) { var k = Keyboard.current; if (on == listening || k == null) return; listening = on; if (on) k.onTextInput += Typed; else k.onTextInput -= Typed; }
    void Typed(char c) { if (c >= ' ' && c != 127) Add(c); }
    public void Add(char c) { if (text == blank) text = ""; text = clean(text + c); } public void Rub() { if (text.Length > 0) text = text.Substring(0, text.Length - 1); }
    public bool Keys() { var k = Keyboard.current; var g = Gamepad.current; if (k != null && k.backspaceKey.wasPressedThisFrame) Rub(); if (g != null && g.buttonWest.wasPressedThisFrame) Rub(); return (k != null && k.enterKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame); }   // true: he's done
    public const float High = 520f;
    public bool Draw(Rect b, string finish = "Done", float h = 78f)   // from the top of b, as wide as it is. True: he's done
    {
        if (big == null) { big = new GUIStyle(GUI.skin.label) { fontSize = 34, wordWrap = false, alignment = TextAnchor.MiddleLeft }; big.normal.textColor = new Color(0.96f, 0.92f, 0.83f); key = new GUIStyle(GUI.skin.button) { fontSize = 28, wordWrap = true }; done = new GUIStyle(key) { fontStyle = FontStyle.Bold }; done.normal.textColor = new Color(1f, 0.85f, 0.45f); }
        Rect r = new Rect(b.x, b.y, b.width, 80); void Fill(Rect q, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(q, Texture2D.whiteTexture); GUI.color = o; } Fill(r, new Color(0.17f, 0.145f, 0.12f)); Fill(new Rect(r.x, r.yMax - 4, r.width, 4), new Color(0.90f, 0.72f, 0.34f)); GUI.Label(new Rect(r.x + 24, r.y, r.width - 48, r.height), text + (Time.unscaledTime % 1f < 0.55f ? "|" : " "), big);
        float w = Mathf.Min(122f, b.width / 10f), x0 = b.x + (b.width - 10 * w) / 2f, y = b.y + 104; bool capital = text == "" || text == blank || text.EndsWith(" ") || !low;
        foreach (var line in Letters) { for (int i = 0; i < line.Length; i++) { char c = capital ? char.ToUpperInvariant(line[i]) : line[i]; if (GUI.Button(new Rect(x0 + i * w, y, w - 10, h - 10), c.ToString(), key)) Add(c); } y += h; }
        if (GUI.Button(new Rect(x0, y, 2 * w - 10, h - 10), low ? "CAPITALS" : "small", key)) low = !low; if (GUI.Button(new Rect(x0 + 2 * w, y, 4 * w - 10, h - 10), "Space", key)) Add(' '); if (GUI.Button(new Rect(x0 + 6 * w, y, 2 * w - 10, h - 10), "Rub out", key)) Rub(); return GUI.Button(new Rect(x0 + 8 * w, y, 2 * w - 10, h - 10), finish, done);
    }
}
