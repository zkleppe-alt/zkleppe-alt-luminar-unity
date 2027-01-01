using System;
using System.Collections.Generic;
using UnityEngine;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// What the surf contests win him: wetsuits (worn on the board), and trophies for his house. The same list as
// Web/surf/prizes.js. Won Finals are the flags "surf:champ:<break>"; the suit he's in is "surf:suit:<key>"; Barrel Dragons
// slain are counted in "surf:slain:<n>". Talk to any surfer, "Your prizes". LuminarPrizeShelf stands the trophies on a shelf.
public static class LuminarSurfPrizes
{
    public sealed class Prize { public string key, name, how; public string[] need = new string[0]; public int slain; public bool spines; public Color[] pal; public string flag; }
    static Color H(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
    static Color[] P(params int[] h) => Array.ConvertAll(h, H);
    static readonly string[] All = { "thornwood", "saltmere", "sunfall", "mistral" };
    // colours by zone (Tools/art/knight_suit.py): suit, tabard, trim, plate, skin, emblem
    public static readonly Prize[] Suits =
    {
        new Prize { key = "armour", name = "Your armour", how = "" },
        new Prize { key = "forest", name = "The Woodsman", how = "win the Final at Thornwood", need = new[] { "thornwood" }, pal = P(0x1f2a22, 0x2f6b45, 0xe9dcae, 0x8a6a42, 0xd6a47c, 0xf0e4b8) },
        new Prize { key = "royal", name = "The Royal Guard", how = "win the Final at Saltmere", need = new[] { "saltmere" }, pal = P(0x222634, 0x24448c, 0xe0a934, 0x96a0b0, 0xd6a47c, 0xecbe50) },
        new Prize { key = "sunrise", name = "The Dawn Rider", how = "win the Final at Sunfall", need = new[] { "sunfall" }, pal = P(0x16424c, 0xe87b3e, 0xf6e6b4, 0x33a6b0, 0xd6a47c, 0xfff0c0) },
        new Prize { key = "storm", name = "The Stormbreaker", how = "win the Final at Mistral", need = new[] { "mistral" }, pal = P(0x14171e, 0x3b4556, 0xa8dcf0, 0x5d6b80, 0xd6a47c, 0xf2fbff) },
        new Prize { key = "elim", name = "The Seventy Palms", how = "win the Final at Elim Point", need = new[] { "elimpoint" }, pal = P(0x14484a, 0x2fa08a, 0xf4e2a4, 0x3f7a4a, 0xd6a47c, 0xfff0c0) },
        new Prize { key = "abyss", name = "The Far Rider", how = "win the Final at the Outer Bank", need = new[] { "outerbank" }, pal = P(0x0c1a34, 0x1f3f7a, 0xf0b88a, 0x5a6a9a, 0xd6a47c, 0xffd8b0) },
        new Prize { key = "dragon", name = "The Dragon Slayer", how = "win the Finals at the four home breaks", need = All, spines = true, pal = P(0x1a1214, 0x8c1f1c, 0xe0a934, 0x2a1c1c, 0xd6a47c, 0xffc94a) },
        new Prize { key = "king", name = "The King's Guard", how = "earn 24 stars", flag = "surf:road:24", pal = P(0xf2ead8, 0xc9962e, 0x7a1f2b, 0xf0cf6a, 0xd6a47c, 0x7a1f2b) },
    };
    public static readonly Prize[] Trophies =
    {
        new Prize { key = "acorn", name = "The Thornwood Acorn", how = "win the Final at Thornwood", need = new[] { "thornwood" } },
        new Prize { key = "conch", name = "The Saltmere Conch", how = "win the Final at Saltmere", need = new[] { "saltmere" } },
        new Prize { key = "sun", name = "The Sunfall Sun", how = "win the Final at Sunfall", need = new[] { "sunfall" } },
        new Prize { key = "gull", name = "The Mistral Gull", how = "win the Final at Mistral", need = new[] { "mistral" } },
        new Prize { key = "palm", name = "The Elim Palm", how = "win the Final at Elim Point", need = new[] { "elimpoint" } },
        new Prize { key = "whale", name = "The Outer Bank Whale", how = "win the Final at the Outer Bank", need = new[] { "outerbank" } },
        new Prize { key = "fang", name = "The Dragon's Fang", how = "slay the Barrel Dragon ten times", slain = 10 },
        new Prize { key = "barrel", name = "The Golden Barrel", how = "win the Finals at the four home breaks", need = All },
    };
    public static int Slain() { int n = 0; foreach (var f in LuminarStory.Flags) if (f.StartsWith("surf:slain:") && int.TryParse(f.Substring(11), out int k) && k > n) n = k; return n; }
    public static void Slay(int more) { int n = Slain() + more; LuminarStory.ClearFlags("surf:slain:"); LuminarStory.SetFlag("surf:slain:" + n); }
    public static bool Won(Prize p)
    {
        if (p.flag != null) return LuminarStory.Flags.Contains(p.flag);
        if (p.slain > 0) return Slain() >= p.slain;
        foreach (string k in p.need) if (!LuminarStory.Flags.Contains("surf:champ:" + k)) return false;
        return true;
    }
    public static List<Prize> AllWon() { var l = new List<Prize>(); foreach (var p in Suits) if (p.pal != null && Won(p)) l.Add(p); foreach (var p in Trophies) if (Won(p)) l.Add(p); return l; }
    public static Prize Wearing() { foreach (var p in Suits) if (p.pal != null && LuminarStory.Flags.Contains("surf:suit:" + p.key) && Won(p)) return p; return Suits[0]; }
    public static void Wear(Prize p) { LuminarStory.ClearFlags("surf:suit:"); if (p.pal != null) LuminarStory.SetFlag("surf:suit:" + p.key); }

    // ---------- the trophies, each on its plinth, about 0.36 m tall ----------
    public static GameObject Trophy(string key, Transform under, Material like)
    {
        var root = new GameObject("Trophy: " + key); root.transform.SetParent(under, false);
        Material M(Color c, float metal, float smooth) { var m = new Material(like); m.mainTexture = null; m.color = c; if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth); return m; }
        Material gold = M(H(0xe0a934), 0.85f, 0.7f), wood = M(H(0x3a2214), 0f, 0.5f), pearl = M(H(0xf4ecd8), 0.1f, 0.75f);
        void Add(PrimitiveType t, Material m, Vector3 at, Vector3 size, Vector3 turn = default)
        { var g = GameObject.CreatePrimitive(t); UnityEngine.Object.Destroy(g.GetComponent<Collider>()); g.transform.SetParent(root.transform, false); g.transform.localPosition = at; g.transform.localScale = size; g.transform.localRotation = Quaternion.Euler(turn); g.GetComponent<Renderer>().sharedMaterial = m; }
        const PrimitiveType Ball = PrimitiveType.Sphere, Box = PrimitiveType.Cube, Cyl = PrimitiveType.Cylinder;
        Add(Box, wood, new Vector3(0, 0.025f, 0), new Vector3(0.17f, 0.05f, 0.17f)); Add(Box, wood, new Vector3(0, 0.07f, 0), new Vector3(0.13f, 0.04f, 0.13f)); Add(Cyl, gold, new Vector3(0, 0.112f, 0), new Vector3(0.05f, 0.025f, 0.05f));
        switch (key)
        {
            case "acorn":
                Add(Ball, gold, new Vector3(0, 0.21f, 0), new Vector3(0.124f, 0.17f, 0.124f)); Add(Ball, pearl, new Vector3(0, 0.262f, 0), new Vector3(0.148f, 0.072f, 0.148f)); Add(Cyl, gold, new Vector3(0, 0.31f, 0), new Vector3(0.018f, 0.02f, 0.018f));
                for (int i = -1; i < 2; i += 2) Add(Ball, gold, new Vector3(i * 0.075f, 0.15f, 0), new Vector3(0.1f, 0.024f, 0.048f), new Vector3(0, 0, i * 29f)); break;
            case "conch":
                for (int i = 0; i < 26; i++) { float a = i * 0.62f, q = i / 25f, r = 0.052f * (1 - q), s = 0.1f * (1 - q) + 0.016f; Add(Ball, i % 2 == 1 ? gold : pearl, new Vector3(Mathf.Cos(a) * r, 0.17f + q * 0.17f, Mathf.Sin(a) * r), Vector3.one * s); }
                Add(Ball, gold, new Vector3(0.06f, 0.165f, 0.03f), new Vector3(0.12f, 0.07f, 0.05f), new Vector3(0, 0, 20f)); break;
            case "sun":
                Add(Cyl, gold, new Vector3(0, 0.235f, 0), new Vector3(0.124f, 0.011f, 0.124f), new Vector3(90f, 0, 0));
                for (int i = 0; i < 12; i++) { float a = i * 30f * Mathf.Deg2Rad; Add(Box, i % 2 == 1 ? pearl : gold, new Vector3(Mathf.Sin(a) * 0.092f, 0.235f + Mathf.Cos(a) * 0.092f, 0), new Vector3(0.014f, i % 2 == 1 ? 0.04f : 0.056f, 0.01f), new Vector3(0, 0, -i * 30f)); } break;
            case "gull":
                Add(Ball, pearl, new Vector3(0, 0.235f, 0), new Vector3(0.064f, 0.06f, 0.16f), new Vector3(-20f, 0, 0)); Add(Ball, pearl, new Vector3(0, 0.268f, 0.066f), Vector3.one * 0.044f); Add(Ball, gold, new Vector3(0, 0.266f, 0.096f), new Vector3(0.014f, 0.014f, 0.036f)); Add(Cyl, gold, new Vector3(0, 0.17f, 0), new Vector3(0.012f, 0.045f, 0.012f));
                for (int i = -1; i < 2; i += 2) { Add(Ball, gold, new Vector3(i * 0.075f, 0.27f, -0.005f), new Vector3(0.14f, 0.016f, 0.064f), new Vector3(0, 0, i * 31f)); Add(Ball, gold, new Vector3(i * 0.165f, 0.29f, -0.02f), new Vector3(0.11f, 0.014f, 0.044f), new Vector3(0, i * 17f, i * -11f)); } break;
            case "palm":
                for (int i = 0; i < 8; i++) { float q = i / 7f; Add(Cyl, gold, new Vector3(0.02f * Mathf.Sin(q * 2f), 0.145f + q * 0.17f, 0), new Vector3(0.027f, 0.0175f, 0.027f)); }
                for (int i = 0; i < 7; i++) { float a = i * Mathf.PI * 2f / 7f; Add(Ball, i % 2 == 1 ? gold : pearl, new Vector3(0.02f + Mathf.Cos(a) * 0.05f, 0.325f, Mathf.Sin(a) * 0.05f), new Vector3(0.116f, 0.016f, 0.034f), new Vector3(0, -a * Mathf.Rad2Deg, -20f)); } Add(Ball, gold, new Vector3(0.03f, 0.31f, 0.01f), Vector3.one * 0.028f); Add(Ball, gold, new Vector3(0.008f, 0.308f, -0.012f), Vector3.one * 0.028f); break;
            case "whale":
                Add(Ball, gold, new Vector3(0, 0.225f, 0.01f), new Vector3(0.10f, 0.092f, 0.23f), new Vector3(-14f, 0, 0)); Add(Ball, pearl, new Vector3(0, 0.205f, 0.03f), new Vector3(0.088f, 0.06f, 0.19f), new Vector3(-11f, 0, 0)); Add(Ball, gold, new Vector3(0, 0.285f, -0.115f), new Vector3(0.15f, 0.018f, 0.052f), new Vector3(-52f, 0, 0)); Add(Ball, pearl, new Vector3(0, 0.31f, 0.06f), new Vector3(0.034f, 0.07f, 0.034f));
                for (int i = -1; i < 2; i += 2) Add(Ball, gold, new Vector3(i * 0.062f, 0.2f, 0.03f), new Vector3(0.09f, 0.014f, 0.04f), new Vector3(0, i * -23f, i * -29f)); break;
            case "fang":
                for (int i = 0; i < 12; i++) { float q = i / 11f; Add(Ball, pearl, new Vector3(0.055f - Mathf.Cos(q * 1.5f) * 0.06f + q * 0.03f, 0.145f + Mathf.Sin(q * 1.5f) * 0.2f, 0), Vector3.one * (0.08f * (1 - q) + 0.008f)); }
                Add(Cyl, gold, new Vector3(-0.004f, 0.148f, 0), new Vector3(0.098f, 0.009f, 0.098f)); break;
            default:   // a wave curling over, and his sword through it
                for (int i = 0; i < 18; i++) { float a = (-34f + i * 16.4f) * Mathf.Deg2Rad; Add(Ball, gold, new Vector3(Mathf.Cos(a) * 0.08f, 0.23f + Mathf.Sin(a) * 0.08f, 0), new Vector3(0.054f, 0.054f, 0.09f)); }
                Add(Box, pearl, new Vector3(0.012f, 0.26f, 0), new Vector3(0.012f, 0.27f, 0.004f), new Vector3(7f, 0, 20f)); Add(Box, gold, new Vector3(-0.026f, 0.355f, 0.01f), new Vector3(0.07f, 0.012f, 0.012f), new Vector3(0, 0, 20f)); break;
        }
        return root;
    }
}

// A shelf for the trophies he's won (his house: the farmhouse at the Homestead, once it's built). It looks along its own +z.
public sealed class LuminarPrizeShelf : MonoBehaviour
{
    public Material material; public float spacing = 0.42f, size = 1.1f, upper = 0.55f;
    int shown = -1;
    void Update()
    {
        int n = LuminarSurfPrizes.AllWon().Count; for (int c = 0; c < 3; c++) if (LuminarTourney.HasCup(c)) n += 100 << c; if (n == shown || material == null) return; shown = n;
        for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
        for (int i = 0; i < LuminarSurfPrizes.Trophies.Length; i++)
        {
            var p = LuminarSurfPrizes.Trophies[i]; if (!LuminarSurfPrizes.Won(p)) continue;
            var t = LuminarSurfPrizes.Trophy(p.key, transform, material); t.transform.localPosition = new Vector3((i - (LuminarSurfPrizes.Trophies.Length - 1) / 2f) * spacing * 6f / LuminarSurfPrizes.Trophies.Length * 1.1f, 0f, 0f); t.transform.localScale = Vector3.one * size;
        }
        for (int c = 0; c < 3; c++) if (LuminarTourney.HasCup(c)) { var t = LuminarTourneyCup.Make(c, transform); t.transform.localPosition = new Vector3((c - 1) * spacing * 1.3f, upper, 0f); t.transform.localScale = Vector3.one * size; }   // the tournament cups, on the shelf above
    }
}

// "Your prizes": the suits to choose from, the trophies won and how to win the rest.
public sealed class LuminarPrizeRoom : MonoBehaviour
{
    LuminarInteractor actor; bool wasVisible; CursorLockMode wasLock; static int rooms; public static bool IsOpen => rooms > 0; void OnEnable() => rooms++; void OnDisable() => rooms--;
    public static void Open(LuminarInteractor by)
    {
        var s = new GameObject("Prize Room").AddComponent<LuminarPrizeRoom>(); s.actor = by; if (by != null) by.ExternalLock = true;
        s.wasVisible = Cursor.visible; s.wasLock = Cursor.lockState; Cursor.visible = true; Cursor.lockState = CursorLockMode.None;
    }
    void Close() { if (actor != null) actor.ExternalLock = false; Cursor.visible = wasVisible; Cursor.lockState = wasLock; Destroy(gameObject); }
    void Update() { var g = UnityEngine.InputSystem.Gamepad.current; if (g != null && g.buttonEast.wasPressedThisFrame) Close(); }
    static void Fill(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white; }
    void OnGUI()
    {
        float k = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f); GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920f * k) * 0.5f, (Screen.height - 1080f * k) * 0.5f, 0f), Quaternion.identity, new Vector3(k, k, 1f));
        var head = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, richText = true }; var text = new GUIStyle(GUI.skin.label) { fontSize = 24, richText = true, wordWrap = true }; var btn = new GUIStyle(GUI.skin.button) { fontSize = 28 };
        Fill(new Rect(160, 60, 1600, 960), new Color(0.07f, 0.05f, 0.035f, 0.95f));
        GUI.Label(new Rect(220, 90, 800, 60), "<color=#fff2c8>Wetsuits</color>", head); GUI.Label(new Rect(990, 90, 700, 60), "<color=#fff2c8>Trophies</color>", head); var on = LuminarSurfPrizes.Wearing();
        for (int i = 0; i < LuminarSurfPrizes.Suits.Length; i++)
        {
            var p = LuminarSurfPrizes.Suits[i]; bool won = LuminarSurfPrizes.Won(p); var r = new Rect(220, 160 + i * 83, 700, 76); Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), p == on ? new Color(1f, 0.84f, 0.35f) : new Color(0.35f, 0.27f, 0.19f)); Fill(r, new Color(0.17f, 0.13f, 0.10f));
            if (p.pal != null) for (int c = 0; c < 4; c++) Fill(new Rect(r.x + 18 + c * 26, r.y + 13, 26, 50), won ? p.pal[new[] { 1, 0, 2, 3 }[c]] : Color.Lerp(p.pal[new[] { 1, 0, 2, 3 }[c]], new Color(0.17f, 0.13f, 0.10f), 0.6f));
            GUI.Label(new Rect(r.x + 144, r.y + 3, 540, 36), "<b>" + p.name + "</b>", text); GUI.Label(new Rect(r.x + 144, r.y + 38, 540, 36), won ? p == on ? "<color=#ffd75a>wearing it</color>" : "wear it" : "<color=#D2BC98>" + p.how + "</color>", text);
            if (won && GUI.Button(r, GUIContent.none, GUIStyle.none)) LuminarSurfPrizes.Wear(p);
        }
        for (int i = 0; i < LuminarSurfPrizes.Trophies.Length; i++)
        {
            var p = LuminarSurfPrizes.Trophies[i]; bool won = LuminarSurfPrizes.Won(p); var r = new Rect(990, 160 + i * 94, 700, 86); Fill(r, new Color(0.17f, 0.13f, 0.10f)); Fill(new Rect(r.x, r.y, 10, r.height), won ? new Color(0.88f, 0.66f, 0.20f) : new Color(0.3f, 0.24f, 0.18f));
            GUI.Label(new Rect(r.x + 34, r.y + 6, 640, 38), won ? "<color=#ffd75a><b>" + p.name + "</b></color>" : "<color=#D2BC98>" + p.name + "</color>", text); GUI.Label(new Rect(r.x + 34, r.y + 44, 640, 38), won ? "won" : "<color=#D2BC98>" + p.how + (p.slain > 0 ? $" ({LuminarSurfPrizes.Slain()} so far)" : "") + "</color>", text);
        }
        int st = LuminarSurfRoad.Stars(); var gift = LuminarSurfRoad.NextGift(st); GUI.Label(new Rect(220, 930, 1150, 70), $"<color=#ffd75a><b>★ {st} of {LuminarSurfRoad.Total}   {LuminarSurfRoad.Rank(st)}</b></color>" + (gift.need > 0 ? $"\nNext, at {gift.need} stars: {gift.what}" : ""), text);
        if (GUI.Button(new Rect(1390, 925, 320, 66), "Done", btn) || (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)) Close();
    }
}
