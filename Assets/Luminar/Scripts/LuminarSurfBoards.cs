using System;
using System.Collections.Generic;
using UnityEngine;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The boards: shapes, how each rides, colours and designs. The same numbers as Web/surf/boards.js (keep the two in step).
// A design is a formula over the deck in metres (x across, z toward the nose), so it's never stretched. What he's chosen is
// kept as one story flag, "surf:board:shape|colour|colour|design". Pick it by talking to any surfer ("Choose a board").
public static class LuminarSurfBoards
{
    public sealed class Shape : LuminarSurfRules.Board
    {
        public string name, kind, line, sig; public float len, N, hw, wp, np, nq, tr, tp, notch, rock; public float[] fins;   // fins: x, z from the tail, size
        public float T => len - N;
        public float Half(float z)
        {
            if (z > wp) return hw * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Clamp01((z - wp) / (N - wp)), np)), nq) + 0.006f;
            return hw * (1f - (1f - tr) * Mathf.Pow(Mathf.Clamp01((wp - z) / (T + wp)), tp));
        }
        public float Rock(float z) { float a = Mathf.Max(0f, z - 0.25f * N) / (0.75f * N), b = Mathf.Max(0f, -z - 0.45f * T) / (0.55f * T); return rock * a * a + 0.035f * b * b; }
    }
    public static readonly Shape[] Shapes =
    {
        new Shape { key = "pilgrim", name = "The Pilgrim", kind = "all-rounder, 7'6\"", line = "Does everything well, on any wave.", sig = "He kneels over his planted sword and lets the wave carry him.", len = 2.30f, N = 1.18f, hw = 0.300f, wp = 0f, np = 2.3f, nq = 0.75f, tr = 0.50f, tp = 2.6f, rock = 0.13f, fins = new[] { 0f, 0.17f, 1f, 0.16f, 0.34f, 1f, -0.16f, 0.34f, 1f } },
        new Shape { key = "squire", name = "The Squire", kind = "shortboard, 6'2\"", line = "Quick as a page boy. Snappy turns, the highest airs.", sig = "Sword held high, two full turns, like a knight at his dubbing.", len = 1.88f, N = 0.98f, hw = 0.245f, wp = 0.02f, np = 2.0f, nq = 0.85f, tr = 0.46f, tp = 2.4f, rock = 0.15f, fins = new[] { 0f, 0.10f, 0.9f, 0.13f, 0.26f, 0.9f, -0.13f, 0.26f, 0.9f },
                    small = 0.96f, big = 1f, turn = 1.2f, air = 1.15f, hang = 0.7f, ease = 0.9f },
        new Shape { key = "loaves", name = "Loaves & Fish", kind = "fish, 5'8\"", line = "Makes a feast of small waves. Skittish on the giants.", sig = "Three quick spins, and the sea gives up its fish all round you.", len = 1.73f, N = 0.88f, hw = 0.275f, wp = 0.06f, np = 2.6f, nq = 0.62f, tr = 0.66f, tp = 2.2f, notch = 0.17f, rock = 0.08f, fins = new[] { 0.13f, 0.22f, 1.25f, -0.13f, 0.22f, 1.25f },
                    small = 1.18f, big = 0.88f, turn = 1.1f, air = 1.05f, hang = 0.8f, ease = 1f },
        new Shape { key = "jonah", name = "The Jonah", kind = "longboard, 9'4\"", line = "Big, calm and patient. Made for hanging ten.", sig = "He hangs ten, and something very big jumps over him.", len = 2.84f, N = 1.56f, hw = 0.300f, wp = 0.05f, np = 3.4f, nq = 0.50f, tr = 0.60f, tp = 3.0f, rock = 0.09f, fins = new[] { 0f, 0.26f, 1.7f },
                    small = 1.08f, big = 0.92f, turn = 0.78f, air = 0.82f, hang = 1.8f, ease = 1.6f },
        new Shape { key = "goliath", name = "The Goliath", kind = "big-wave gun, 9'8\"", line = "For facing giants. Fast and sure at Mistral, slow on ripples.", sig = "He leaps, and comes down on the wave like the giant falling.", len = 2.95f, N = 1.55f, hw = 0.262f, wp = 0.12f, np = 1.8f, nq = 0.95f, tr = 0.13f, tp = 1.9f, rock = 0.17f, fins = new[] { 0f, 0.24f, 1.15f, 0.12f, 0.46f, 1.05f, -0.12f, 0.46f, 1.05f },
                    small = 0.84f, big = 1.2f, turn = 0.86f, air = 0.95f, hang = 1f, ease = 1.2f },
    };
    static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
    public static readonly (string key, string name, Color c)[] Colors =
    {
        ("cream", "Cream", Hex(0xf6e6b4)), ("white", "White", Hex(0xf6f8fa)), ("royal", "Royal blue", Hex(0x24448c)), ("crimson", "Crimson", Hex(0xb23a2c)), ("gold", "Gold", Hex(0xe0a934)),
        ("forest", "Forest", Hex(0x2f6b45)), ("sea", "Sea", Hex(0x33a6b0)), ("violet", "Violet", Hex(0x6a4596)), ("sunset", "Sunset", Hex(0xe87b3e)), ("night", "Night", Hex(0x1c2230)),
    };
    // locked: the story flag (or its beginning) that opens it, and how it's earned
    public static readonly (string key, string name, string locked, string how)[] Designs =
    {
        ("cross", "Pilgrim's Cross", null, null), ("plain", "Plain", null, null), ("crusade", "Crusader", null, null), ("stripes", "Pinstripes", null, null), ("halves", "Halves", null, null), ("chevrons", "Chevrons", null, null),
        ("sunrise", "Sunrise", null, null), ("swell", "Rolling Swell", null, null), ("scales", "Dragon Scales", "surf:dragon", "slay the Barrel Dragon"), ("shield", "Champion's Shield", "surf:champ:", "win a contest Final"),
        ("ichthys", "Ichthys", "surf:road:4", "earn 4 stars"), ("fire", "Tongues of Fire", "surf:road:9", "earn 9 stars"), ("crown", "The Crown", "surf:road:15", "earn 15 stars"),
    };
    public static bool Open(int design)
    {
        string f = Designs[design].locked; if (f == null) return true;
        foreach (var q in LuminarStory.Flags) if (q.StartsWith(f)) return true;
        return false;
    }

    public sealed class Choice { public int shape, a, b = 3, design; public Shape Board => Shapes[shape]; public Color A => Colors[a].c; public Color B => Colors[b].c; }
    const string Pre = "surf:board:";
    public static Choice Mine()
    {
        var c = new Choice();
        foreach (var f in LuminarStory.Flags)
        {
            if (!f.StartsWith(Pre)) continue; var q = f.Substring(Pre.Length).Split('|'); if (q.Length != 4) continue;
            c.shape = Math.Max(0, Array.FindIndex(Shapes, s => s.key == q[0])); c.a = Math.Max(0, Array.FindIndex(Colors, s => s.key == q[1])); c.b = Math.Max(0, Array.FindIndex(Colors, s => s.key == q[2])); c.design = Math.Max(0, Array.FindIndex(Designs, s => s.key == q[3]));
        }
        return c;
    }
    public static void Keep(Choice c)
    {
        LuminarStory.ClearFlags(Pre);
        LuminarStory.SetFlag(Pre + Shapes[c.shape].key + "|" + Colors[c.a].key + "|" + Colors[c.b].key + "|" + Designs[c.design].key);
    }

    // ---------- the designs ----------
    static float Band(float d, float w) => Mathf.Clamp01((w - Mathf.Abs(d)) / 0.006f + 0.5f);
    static float Bar(float x, float z, float cx, float cz, float hx, float hz) => Mathf.Min(Band(x - cx, hx), Band(z - cz, hz));
    public static float Ink(string design, Shape b, float x, float z)   // how much of the second colour lies here
    {
        float T = b.T, h = b.Half(z), a = Mathf.Abs(x), k = 0f, q;
        switch (design)
        {
            case "cross": return Mathf.Max(Bar(x, z, 0f, -0.18f * b.len + 0.12f, 0.022f, b.len * 0.26f), Mathf.Max(Bar(x, z, 0f, b.N * 0.55f, 0.026f, 0.17f), Bar(x, z, 0f, b.N * 0.55f + 0.06f, 0.115f, 0.026f)));
            case "crusade":
                q = b.N * 0.42f; k = Mathf.Max(Band(x, 0.036f), Band(z - q, 0.036f));
                for (int i = 0; i < 4; i++) { float cx = ((i & 1) != 0 ? 1f : -1f) * b.hw * 0.5f, cz = q + ((i & 2) != 0 ? 1f : -1f) * 0.2f; k = Mathf.Max(k, Mathf.Max(Bar(x, z, cx, cz, 0.017f, 0.062f), Bar(x, z, cx, cz, 0.062f, 0.017f))); }
                return k;
            case "stripes": return Mathf.Max(Band(a - (h - 0.035f), 0.007f), Mathf.Max(Band(a - (h - 0.06f), 0.003f), Band(x, 0.006f)));
            case "ichthys":   // the old sign of the fish, swimming up the board
                for (int i = 0; i < 3; i++) { q = (z - (b.N * 0.72f - i * b.len * 0.29f) + b.len * 0.25f) / (b.len * 0.25f); if (q < 0f || q > 1f) continue; k = Mathf.Max(k, Band(a - b.hw * 0.36f * Mathf.Abs(Mathf.Sin(Mathf.PI * Mathf.Pow(q, 0.8f) * 1.24f - 0.76f)), 0.0105f)); }
                return k;
            case "fire":   // tongues of flame up from the tail, a second row burning inside the first
            {
                q = (z + T) / b.len; float f1 = 0.30f + 0.17f * Mathf.Pow(Mathf.Abs(Mathf.Cos(x * 15.5f)), 1.6f) + 0.05f * Mathf.Cos(x * 31f + 0.6f), f2 = f1 * 0.6f - 0.02f;
                return Mathf.Clamp01(Mathf.Min((f1 - q) / 0.004f + 0.5f, 1f) - Mathf.Clamp01((f2 - q) / 0.004f + 0.5f) + Mathf.Clamp01((f2 * 0.52f - q) / 0.004f + 0.5f));
            }
            case "crown":   // a crown with three points and its jewels, and a border
            {
                q = z - b.N * 0.34f; float top = 0.035f + 0.115f * Mathf.Pow(Mathf.Abs(Mathf.Cos(x / 0.135f * Mathf.PI)), 1.7f); k = a < 0.135f && q > -0.06f ? Mathf.Clamp01((top - q) / 0.006f + 0.5f) * Mathf.Clamp01((q + 0.06f) / 0.006f + 0.5f) * Mathf.Clamp01((0.135f - a) / 0.006f + 0.5f) : 0f;
                for (int i = -1; i < 2; i++) { float jx = x - i * 0.085f, jz = q + 0.018f, bx = x - i * 0.135f, bz = q - 0.168f; k = Mathf.Min(k, 1f - Mathf.Clamp01((0.015f - Mathf.Sqrt(jx * jx + jz * jz)) / 0.006f + 0.5f)); k = Mathf.Max(k, Mathf.Clamp01((0.017f - Mathf.Sqrt(bx * bx + bz * bz)) / 0.006f + 0.5f)); }
                return Mathf.Max(k, Mathf.Max(Band(a - (h - 0.022f), 0.012f), Band(a - (h - 0.044f), 0.004f)));
            }
            case "halves": return Mathf.Clamp01(x / 0.006f + 0.5f);
            case "chevrons": q = z + a * 0.9f; for (int i = 0; i < 4; i++) k = Mathf.Max(k, Band(q - (b.N * 0.62f - i * 0.19f), 0.05f - i * 0.008f)); return k;
            case "sunrise":
            {
                float dz = z + T - 0.12f * b.len, r = Mathf.Sqrt(x * x + dz * dz); if (r < 0.15f) return Mathf.Clamp01((0.13f - r) / 0.006f + 0.5f); if (r < 0.17f) return 0f;
                q = Mathf.Atan2(x, dz) / (Mathf.PI / 9f); return Mathf.Clamp01((0.25f - Mathf.Abs(q - Mathf.Round(q))) * r * 0.35f / 0.006f + 0.5f);
            }
            case "swell": for (int i = 0; i < 4; i++) { q = z + T - (0.2f + i * 0.13f) * b.len - 0.045f * Mathf.Sin(x * 15f + i * 1.7f); k = Mathf.Max(k, i == 0 ? Mathf.Clamp01(-q / 0.006f + 0.5f) : Band(q, 0.036f - i * 0.008f)); } return k;
            case "scales":
            {
                const float S = 0.115f; int row = Mathf.FloorToInt(z / (S * 0.62f));
                for (int i = 1; i >= 0; i--) { int rr = row + i; float oz = rr * S * 0.62f; q = x - ((rr & 1) != 0 ? S * 0.5f : 0f); q -= Mathf.Round(q / S) * S; float r = Mathf.Sqrt(q * q + (z - oz) * (z - oz) * 0.9f); if (r < S * 0.6f) return Mathf.Clamp01((r - S * 0.47f) / 0.006f + 0.5f); }
                return 1f;
            }
            case "shield":
            {
                q = (z - b.N * 0.2f) / 1.45f; a /= 1.45f; x /= 1.45f; h /= 1.45f; float w = q > 0f ? 0.15f : 0.15f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(-q / 0.24f, 2.2f)));
                float inS = q < 0.15f && q > -0.24f ? Mathf.Clamp01((w - a) / 0.006f + 0.5f) : 0f, inn = q < 0.127f && q > -0.215f ? Mathf.Clamp01((w - 0.024f - a) / 0.006f + 0.5f) : 0f;
                return Mathf.Max(inS - inn, Mathf.Max(inn * Mathf.Max(Band(x, 0.017f), Band(q - 0.02f, 0.017f)), Band(a - (h - 0.022f), 0.012f)));
            }
        }
        return 0f;
    }
    // a picture of the deck, nose up; clip: see-through outside the board (for the menu)
    public static Texture2D Paint(Choice c, int w, int h, bool clip)
    {
        Shape b = c.Board; string d = Designs[c.design].key; var tex = new Texture2D(w, h, TextureFormat.RGBA32, !clip); tex.wrapMode = TextureWrapMode.Clamp; var px = new Color[w * h]; float sc = b.len / (h - 4);
        for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
        {
            float x = clip ? (i + 0.5f - w * 0.5f) * sc : ((i + 0.5f) / w - 0.5f) * 2f * b.hw, z = clip ? (j - 1.5f) * sc - b.T : (j + 0.5f) / h * b.len - b.T;
            Color col = Color.Lerp(c.A, c.B, Ink(d, b, x, z));
            if (clip)
            {
                float hh = b.Half(z), al = z > b.N || z < -b.T ? 0f : Mathf.Clamp01((hh - Mathf.Abs(x)) / sc + 0.5f); if (b.notch > 0f && z < -b.T + b.notch * (1f - Mathf.Abs(x) / Mathf.Max(0.01f, hh))) al = 0f;
                if (hh - Mathf.Abs(x) < sc * 1.6f) col *= 0.72f; col.a = al;
            }
            px[j * w + i] = col;
        }
        tex.SetPixels(px); tex.Apply(); return tex;
    }

    // ---------- the board itself ----------
    public static GameObject Build(Choice c, Material like, Transform under)
    {
        Shape b = c.Board; const int NZ = 26, NU = 8; float T = b.T;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int side = 0; side < 2; side++)   // the deck, then the bottom
            for (int k = 0; k <= NZ; k++) for (int i = 0; i <= NU; i++)
            {
                float u = i / (float)NU * 2f - 1f, f = k / (float)NZ, z = f * b.len - T, h = b.Half(z), tail = b.notch > 0f ? Mathf.Max(0f, 1f - f * b.len / (b.notch * 2.4f)) : 0f, u4 = u * u * u * u;
                float zz = z + b.notch * (1f - Mathf.Abs(u)) * tail; v.Add(new Vector3(u * h, (side == 0 ? 0.088f - 0.024f * u4 : 0.02f + 0.03f * u4) + b.Rock(zz), zz)); uv.Add(new Vector2(u * h / (2f * b.hw) + 0.5f, (zz + T) / b.len));
            }
        int row = NU + 1, half = row * (NZ + 1);
        void Quad(int p, int q, int r, int s) { t.Add(p); t.Add(q); t.Add(r); t.Add(p); t.Add(r); t.Add(s); }   // clockwise seen from outside
        for (int k = 0; k < NZ; k++) for (int i = 0; i < NU; i++) { int p = k * row + i; Quad(p, p + row, p + row + 1, p + 1); p += half; Quad(p, p + 1, p + row + 1, p + row); }
        for (int k = 0; k < NZ; k++) { int l = k * row, r = l + NU; Quad(l + half, l + row + half, l + row, l); Quad(r, r + row, r + row + half, r + half); }   // the rails
        for (int i = 0; i < NU; i++) { int n = NZ * row + i; Quad(i, i + 1, i + 1 + half, i + half); Quad(n + half, n + 1 + half, n + 1, n); }
        var mesh = new Mesh { name = b.name }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject(b.name); go.transform.SetParent(under, false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var m = new Material(like); m.mainTexture = Paint(c, 192, 640, false); m.color = Color.white; if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.6f); go.AddComponent<MeshRenderer>().sharedMaterial = m;
        var fm = new Material(like); fm.color = c.B; fm.mainTexture = null;
        for (int i = 0; i + 2 < b.fins.Length; i += 3)
        {
            var fin = GameObject.CreatePrimitive(PrimitiveType.Cube); fin.name = "Fin"; UnityEngine.Object.Destroy(fin.GetComponent<Collider>()); fin.transform.SetParent(go.transform, false);
            float s = b.fins[i + 2], fz = b.fins[i + 1] - T; fin.transform.localScale = new Vector3(0.014f, 0.13f * s, 0.10f * s); fin.transform.localPosition = new Vector3(b.fins[i], b.Rock(fz) - 0.045f * s, fz - 0.03f * s); fin.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
            fin.GetComponent<Renderer>().sharedMaterial = fm;
        }
        return go;
    }
}

// The board shack: pick a shape, two colours and a design (talk to any surfer, "Choose a board"). Closes with Done or Esc.
public sealed class LuminarBoardShack : MonoBehaviour
{
    static int rooms; public static bool IsOpen => rooms > 0; void OnEnable() => rooms++; void OnDisable() => rooms--;
    LuminarSurfBoards.Choice c; Texture2D big; Texture2D[] shapes, designs; LuminarInteractor actor; bool wasVisible; CursorLockMode wasLock; int shownShape = -1; string shown = "";
    public static void Open(LuminarInteractor by)
    {
        var s = new GameObject("Board Shack").AddComponent<LuminarBoardShack>(); s.actor = by; s.c = LuminarSurfBoards.Mine();
        if (by != null) by.ExternalLock = true; s.wasVisible = Cursor.visible; s.wasLock = Cursor.lockState; Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
    }
    void Close()
    {
        LuminarSurfBoards.Keep(c); if (actor != null) actor.ExternalLock = false; Cursor.visible = wasVisible; Cursor.lockState = wasLock; Destroy(gameObject);
    }
    void Refresh()
    {
        string now = c.shape + "|" + c.a + "|" + c.b + "|" + c.design; if (now == shown) return; shown = now; shownShape = c.shape;
        foreach (var o in new[] { big }) if (o != null) Destroy(o);
        if (shapes != null) foreach (var o in shapes) Destroy(o); if (designs != null) foreach (var o in designs) Destroy(o);
        big = LuminarSurfBoards.Paint(c, 170, 760, true);
        shapes = new Texture2D[LuminarSurfBoards.Shapes.Length]; for (int i = 0; i < shapes.Length; i++) shapes[i] = LuminarSurfBoards.Paint(new LuminarSurfBoards.Choice { shape = i, a = c.a, b = c.b, design = c.design }, 48, 130, true);
        designs = new Texture2D[LuminarSurfBoards.Designs.Length]; for (int i = 0; i < designs.Length; i++) designs[i] = LuminarSurfBoards.Paint(new LuminarSurfBoards.Choice { shape = 3, a = c.a, b = c.b, design = i }, 48, 130, true);
    }
    static string Dots(float v, float lo, float hi) { int n = Mathf.Clamp(Mathf.RoundToInt(1f + 4f * (v - lo) / (hi - lo)), 1, 5); return "<color=#ffd75a>" + new string('■', n) + "</color><color=#3c5a70>" + new string('■', 5 - n) + "</color>"; }
    void Update() { var g = UnityEngine.InputSystem.Gamepad.current; if (g != null && g.buttonEast.wasPressedThisFrame) Close(); }
    void OnGUI()
    {
        Refresh(); float k = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f); GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920f * k) * 0.5f, (Screen.height - 1080f * k) * 0.5f, 0f), Quaternion.identity, new Vector3(k, k, 1f));
        var head = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, richText = true }; var text = new GUIStyle(GUI.skin.label) { fontSize = 24, richText = true, wordWrap = true }; var tiny = new GUIStyle(GUI.skin.label) { fontSize = 18, richText = true, wordWrap = true, alignment = TextAnchor.UpperCenter }; var btn = new GUIStyle(GUI.skin.button) { fontSize = 28 };
        GUI.color = new Color(0.03f, 0.08f, 0.13f, 0.95f); GUI.DrawTexture(new Rect(160, 60, 1600, 960), Texture2D.whiteTexture); GUI.color = Color.white;
        GUI.DrawTexture(new Rect(270, 130, 185, 827), big, ScaleMode.ScaleToFit);
        var b = c.Board; GUI.Label(new Rect(600, 90, 1100, 60), "<color=#fff2c8>" + b.name + "</color>", head); GUI.Label(new Rect(600, 146, 1100, 40), "<b>" + b.kind + "</b>   " + b.line, text);
        GUI.Label(new Rect(600, 188, 1100, 70), $"Small waves {Dots(b.small, 0.84f, 1.18f)}   Big waves {Dots(b.big, 0.84f, 1.2f)}   Turns {Dots(b.turn, 0.78f, 1.2f)}\nAirs {Dots(b.air, 0.82f, 1.15f)}   Nose rides {Dots(b.hang, 0.6f, 1.8f)}   Easy take-off {Dots(b.ease, 0.8f, 1.6f)}", text);
        GUI.Label(new Rect(600, 250, 1100, 36), $"<color=#ffd75a><b>{LuminarSurfRules.Sigs[b.key].name}</b></color>   {b.sig}", text);
        void Ring(Rect r, bool on) { GUI.color = on ? new Color(1f, 0.84f, 0.35f) : new Color(0.17f, 0.34f, 0.45f); GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Texture2D.whiteTexture); GUI.color = new Color(0.09f, 0.20f, 0.29f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white; }
        for (int i = 0; i < shapes.Length; i++) { var r = new Rect(600 + i * 150, 290, 134, 190); Ring(r, i == c.shape); GUI.DrawTexture(new Rect(r.x + 43, r.y + 8, 48, 130), shapes[i]); GUI.Label(new Rect(r.x, r.y + 142, r.width, 46), LuminarSurfBoards.Shapes[i].name, tiny); if (GUI.Button(r, GUIContent.none, GUIStyle.none)) c.shape = i; }
        for (int i = 0; i < designs.Length; i++)
        {
            bool open = LuminarSurfBoards.Open(i); var r = new Rect(600 + i % 10 * 112, 510, 102, 206); Ring(r, i == c.design); GUI.color = open ? Color.white : new Color(1f, 1f, 1f, 0.35f); GUI.DrawTexture(new Rect(r.x + 27, r.y + 6, 48, 130), designs[i]); GUI.color = Color.white;
            GUI.Label(new Rect(r.x, r.y + 138, r.width, 68), open ? LuminarSurfBoards.Designs[i].name : "<color=#C6D8E6>" + LuminarSurfBoards.Designs[i].how + "</color>", tiny); if (open && GUI.Button(r, GUIContent.none, GUIStyle.none)) c.design = i;
        }
        for (int w = 0; w < 2; w++)
        {
            GUI.Label(new Rect(600, 738 + w * 92, 220, 40), w == 0 ? "The board" : "The design", text);
            for (int i = 0; i < LuminarSurfBoards.Colors.Length; i++) { var r = new Rect(790 + i * 74, 730 + w * 92, 58, 58); Ring(r, i == (w == 0 ? c.a : c.b)); GUI.color = LuminarSurfBoards.Colors[i].c; GUI.DrawTexture(new Rect(r.x + 5, r.y + 5, 48, 48), Texture2D.whiteTexture); GUI.color = Color.white; if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { if (w == 0) c.a = i; else c.b = i; } }
        }
        if (GUI.Button(new Rect(1390, 925, 320, 66), "That's the one", btn) || (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)) Close();
    }
}
