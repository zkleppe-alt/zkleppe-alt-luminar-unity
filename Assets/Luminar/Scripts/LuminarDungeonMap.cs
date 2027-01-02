using System;
using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The dungeon's map, on Tab (gamepad: Select). Rooms show once you've been in them, or all of them with the brothers' map;
// the compass adds every chest not yet opened (gold) and the great doors (red). Your floor is drawn bright, the others faint.
// Also: the words said on first coming down, and the keys you hold.
public sealed class LuminarDungeonMap : MonoBehaviour
{
    [Serializable] public class Room { public string name; public Vector2 min, max; public float floorY; }
    public string dungeon = "cata0";
    public string title = "The Ossuary of the Shepherds";
    public Room[] rooms;
    [TextArea] public string[] intro;
    bool show; float nextCheck, introAt = -1f;
    public static LuminarDungeonMap Current { get; private set; }
    void OnEnable() => Current = this;
    void OnDisable() { if (Current == this) Current = null; }
    static Texture2D white; static GUIStyle mark, line;

    void Start() { introAt = Time.time + 0.8f; }

    void Update()
    {
        var kb = Keyboard.current; var pad = Gamepad.current;
        if (!LuminarLyre.IsOut && !LuminarSongbook.IsOpen && !LuminarBible.IsOpen) if ((kb != null && kb.tabKey.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame)) show = !show;
        var k = LuminarKnight.Main;
        if (k == null) return;
        if (introAt > 0f && Time.time > introAt)
        {
            introAt = -1f;
            if (!LuminarDungeon.Has(dungeon, "seen") && intro != null && intro.Length > 0 && k.interactions != null)
            { LuminarDungeon.Set(dungeon, "seen"); k.interactions.Say(title, intro); }
        }
        if (Time.time < nextCheck || rooms == null) return;
        nextCheck = Time.time + 0.3f;
        Vector3 p = k.transform.position;
        for (int i = 0; i < rooms.Length; i++)
            if (Inside(rooms[i], p) && !LuminarDungeon.Has(dungeon, "seen:" + i)) LuminarDungeon.Set(dungeon, "seen:" + i);
    }

    static bool Inside(Room r, Vector3 p) => p.x >= r.min.x && p.x <= r.max.x && p.z >= r.min.y && p.z <= r.max.y && Mathf.Abs(p.y - r.floorY) < 3.2f;

    void OnGUI()
    {
        if (!show || LuminarMenu.IsOpen) return;
        float pw0 = Screen.width * 0.8f, ph0 = Screen.height * 0.8f;
        Draw(new Rect((Screen.width - pw0) / 2f, (Screen.height - ph0) / 2f, pw0, ph0));
    }

    // the map, drawn into a panel (its own on Tab, or the menu's Map page)
    public void Draw(Rect panel)
    {
        if (rooms == null || rooms.Length == 0) return;
        if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
        bool hasMap = LuminarDungeon.Has(dungeon, "map"), hasCompass = LuminarDungeon.Has(dungeon, "compass");
        float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
        foreach (var r in rooms) { minX = Mathf.Min(minX, r.min.x); minZ = Mathf.Min(minZ, r.min.y); maxX = Mathf.Max(maxX, r.max.x); maxZ = Mathf.Max(maxZ, r.max.y); }
        float pw = panel.width, ph = panel.height;
        Fill(panel, new Color(0.08f, 0.07f, 0.06f, 0.9f));
        float aside = 0f; foreach (var clue in LuminarClues.All) if (clue.dungeon == dungeon && LuminarClues.Known(clue)) aside = Mathf.Min(300f, pw * 0.25f);   // (room down the left for what the village told him)
        float s = Mathf.Min((pw - 60f - aside) / (maxX - minX), (ph - 110f) / (maxZ - minZ));
        float ox = panel.x + aside + (pw - aside - (maxX - minX) * s) / 2f, oy = panel.y + 60f;
        Rect ToScreen(float x0, float z0, float x1, float z1) => new Rect(ox + (x0 - minX) * s, oy + (maxZ - z1) * s, (x1 - x0) * s, (z1 - z0) * s);   // north is up
        var k = LuminarKnight.Main;
        float myY = k != null ? k.transform.position.y : 0f;
        // the other floors first, faint; then this floor
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < rooms.Length; i++)
            {
                var r = rooms[i];
                bool mine = Mathf.Abs(r.floorY - myY) < 3.2f;
                if ((pass == 0) == mine) continue;
                bool seen = LuminarDungeon.Has(dungeon, "seen:" + i);
                if (!seen && !hasMap) continue;
                Color c = mine ? (seen ? new Color(0.78f, 0.70f, 0.55f, 0.95f) : new Color(0.55f, 0.50f, 0.42f, 0.8f)) : new Color(0.45f, 0.42f, 0.38f, 0.35f);
                Rect rr = ToScreen(r.min.x, r.min.y, r.max.x, r.max.y);
                Fill(rr, c);
                if (mine && rr.width > 50f) GUI.Label(new Rect(rr.x + 3, rr.y + 2, rr.width - 6, 40), r.name);
            }
        if (hasCompass)
        {
            foreach (var chest in FindObjectsByType<LuminarChest>(FindObjectsSortMode.None))
                if (!chest.Opened) Dot(ToScreen, chest.transform.position, new Color(1f, 0.82f, 0.25f), 8f);
            foreach (var d in FindObjectsByType<LuminarKeyDoor>(FindObjectsSortMode.None))
                if (d.boss && !d.Open) Dot(ToScreen, d.transform.position, new Color(0.9f, 0.2f, 0.15f), 12f);
        }
        // what the village told him (LuminarClues): a green mark at the place, a number on it, and the words down the side
        int told = 0; foreach (var clue in LuminarClues.All)
        {
            if (clue.dungeon != dungeon || !LuminarClues.Known(clue)) continue; told++; Rect at = ToScreen(clue.at.x, clue.at.z, clue.at.x, clue.at.z); Fill(new Rect(at.x - 13f, at.y - 13f, 26f, 26f), new Color(0.16f, 0.42f, 0.24f, 0.95f)); if (mark == null) mark = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 15 }; GUI.Label(new Rect(at.x - 13f, at.y - 13f, 26f, 26f), told.ToString(), mark);
            if (line == null) line = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 14 }; GUI.Label(new Rect(panel.x + 16f, panel.y + 60f + (told - 1) * 62f, Mathf.Min(290f, pw * 0.24f), 60f), $"{told}. {clue.note}", line);
        }
        if (k != null) Dot(ToScreen, k.transform.position, new Color(0.35f, 0.6f, 1f), 10f);
        GUI.Label(new Rect(panel.x + 16, panel.y + 12, pw - 32, 24), title + (hasMap ? "" : "   (rooms appear as you find them)"));
        string keys = $"Small keys: {LuminarDungeon.SmallKeys(dungeon)}    Great key: {(LuminarDungeon.Has(dungeon, "bosskey") ? "yes" : "no")}    Map: {(hasMap ? "yes" : "no")}    Compass: {(hasCompass ? "yes" : "no")}";
        GUI.Label(new Rect(panel.x + 16, panel.y + 32, pw - 32, 24), keys);
        float ey = panel.yMax - 52f;
        foreach (var q in LuminarStory.Story.sideQuests ?? new LuminarStory.SideQuest[0])
            if (LuminarErrands.Active(q.id))
            {
                GUI.Label(new Rect(panel.x + 16, ey, pw - 32, 24), $"Errand for {q.giver}: {LuminarErrands.Short(q)}{(LuminarErrands.Found(q.id) ? " (found: go back to them)" : "")}");
                ey -= 20f;
            }
        GUI.Label(new Rect(panel.x + 16, panel.yMax - 28, pw - 32, 24), "Blue: you.  Green: what the village told you.  Gold: chests (compass).  Red: the great doors.  Tab to close.");
    }

    static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = old; }
    static void Dot(Func<float, float, float, float, Rect> map, Vector3 p, Color c, float size)
    {
        Rect at = map(p.x, p.z, p.x, p.z);
        Fill(new Rect(at.x - size / 2f, at.y - size / 2f, size, size), c);
    }
}
