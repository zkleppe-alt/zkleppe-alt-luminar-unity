using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The knight's menu (the browser's ☰ menu, engine/menu.js): Character · Gear · Items · Skills · Companion · Quests · Map · Chapters · System.
// I (gamepad: Start) opens and closes it (Esc closes it too: in the Unity editor Esc also lets go of the Game view); the game waits while it's open. Tabs: click, 1–9, the arrow keys, or LB / RB
// on a gamepad (B closes). Drawn with Unity's immediate GUI at a 1920 x 1080 reference size.
public sealed class LuminarMenu : MonoBehaviour
{
    static bool open; public static bool IsOpen => open || LuminarIntro.IsOpen;   // (the storybook holds the game the same way)
    public static float MouseSensitivity => PlayerPrefs.GetFloat("luminar.mouse", 1f);
    public static bool InvertY => PlayerPrefs.GetInt("luminar.invertY", 0) == 1;

    static readonly string[] Tabs = { "Character", "Gear", "Items", "Skills", "Strikes", "Companion", "Quests", "Map", "Chapters", "System" };
    int tab;
    string note = "", selected;
    Vector2 scrollJournal, scrollQuests;
    LuminarKnight knight;
    CursorLockMode cursorBefore;

    // the look: dark panel, gold and parchment
    static readonly Color Panel = new Color(0.08f, 0.07f, 0.06f, 0.96f), Ink = new Color(0.93f, 0.89f, 0.80f),
                          Dim = new Color(0.82f, 0.78f, 0.69f), Gold = new Color(0.86f, 0.68f, 0.30f), Box = new Color(0.16f, 0.14f, 0.12f, 1f);
    GUIStyle title, label, small, head, button, tabOn, tabOff;
    static Texture2D white;

    void Awake() => knight = GetComponent<LuminarKnight>();
    void OnDisable() { if (open) Close(); }

    void Update()
    {
        var kb = Keyboard.current; var pad = Gamepad.current;
        if (LuminarIntro.IsOpen || LuminarShop.IsOpen || LuminarCampfire.IsOpen || LuminarInnGames.IsOpen || LuminarLyre.IsOut || LuminarSongbook.IsOpen || LuminarBible.IsOpen || LuminarShip.YardOpen || LuminarJoust.Running || LuminarDuel.Running || LuminarMelee.Running || LuminarTourney.Running || LuminarHomestead.Busy || LuminarRace.Running || LuminarSurf.Running) return;   // a shop, an inn game or the lyre has the keys
        bool toggle = (kb != null && kb.iKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame) || (open && kb != null && kb.escapeKey.wasPressedThisFrame);
        if (toggle) { if (open) Close(); else Open(); }
        if (!open) return;
        int step = 0;
        if (kb != null) { if (kb.rightArrowKey.wasPressedThisFrame) step = 1; if (kb.leftArrowKey.wasPressedThisFrame) step = -1; }
        if (pad != null) { if (pad.rightShoulder.wasPressedThisFrame) step = 1; if (pad.leftShoulder.wasPressedThisFrame) step = -1; if (pad.buttonEast.wasPressedThisFrame) Close(); }
        if (step != 0) { tab = (tab + step + Tabs.Length) % Tabs.Length; note = ""; GUI.Fresh(); }
        if (kb != null) for (int i = 0; i < Tabs.Length; i++) if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { tab = i; note = ""; GUI.Fresh(); }
    }

    void Open()
    {
        open = true; note = "";
        cursorBefore = Cursor.lockState;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        Time.timeScale = 0f;
        if (knight != null && LuminarSkills.Points(knight) > 0) tab = System.Array.IndexOf(Tabs, "Skills");
    }

    void Close()
    {
        open = false;
        Time.timeScale = 1f;
        Cursor.lockState = cursorBefore == CursorLockMode.Locked ? CursorLockMode.Locked : CursorLockMode.None;
    }

    // ---------- drawing ----------

    void Styles()
    {
        if (title != null) return;
        white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply();
        title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold }; title.normal.textColor = Gold;
        head = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, richText = true }; head.normal.textColor = Gold;
        label = new GUIStyle(GUI.skin.label) { fontSize = 23, wordWrap = true, richText = true }; label.normal.textColor = Ink;
        small = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true, richText = true }; small.normal.textColor = Dim;
        button = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true };
        tabOn = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold }; tabOn.normal.textColor = Gold;
        tabOff = new GUIStyle(GUI.skin.button) { fontSize = 22 };
    }

    static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = old; }

    void OnGUI()
    {
        if (!open || knight == null) return;
        Styles();
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));
        Fill(new Rect(0, 0, 1920, 1080), new Color(0, 0, 0, 0.55f));
        Rect p = new Rect(110, 70, 1700, 940);
        Fill(p, Panel);
        Fill(new Rect(p.x, p.y, p.width, 4), Gold);
        // header: who, and the chips
        var hp = knight.Health;
        GUI.Label(new Rect(p.x + 30, p.y + 18, 900, 50), $"Knight of Luminar  ·  Level {knight.level}", title);
        GUI.Label(new Rect(p.x + 760, p.y + 24, 910, 46),
            $"Health {hp.HP} / {hp.maxHP}     Gold {knight.gold}     Skill points <color=#DDAA4C>{LuminarSkills.Points(knight)}</color>", new GUIStyle(label) { wordWrap = false, alignment = TextAnchor.MiddleRight });
        // the tabs
        float tw = (p.width - 60) / Tabs.Length;
        GUI.Tabs(true);
        for (int i = 0; i < Tabs.Length; i++)
        {
            string name = Tabs[i] + (Tabs[i] == "Skills" && LuminarSkills.Points(knight) > 0 ? " ★" : "");
            if (GUI.Button(new Rect(p.x + 30 + i * tw, p.y + 80, tw - 8, 46), $"{i + 1}  {name}", i == tab ? tabOn : tabOff)) { tab = i; note = ""; GUI.Fresh(); }
        }
        GUI.Tabs(false);
        Rect body = new Rect(p.x + 30, p.y + 146, p.width - 60, p.height - 216);
        switch (Tabs[tab])
        {
            case "Character": Character(body); break;
            case "Gear": Gear(body); break;
            case "Items": Items(body); break;
            case "Skills": Skills(body); break;
            case "Strikes": Strikes(body); break;
            case "Companion": Companion(body); break;
            case "Quests": Quests(body); break;
            case "Map": Map(body); break;
            case "Chapters": Chapters(body); break;
            default: SystemPage(body); break;
        }
        if (!string.IsNullOrEmpty(note)) GUI.Label(new Rect(p.x + 30, p.yMax - 66, p.width - 360, 40), note, label);
        GUI.Label(new Rect(p.x + 30, p.yMax - 34, p.width - 60, 30), GUI.UsingPad ? "Stick or d-pad: go round  ·  A: choose  ·  LB / RB: pages  ·  right stick: run a long list  ·  B or Start: close" : "I or Esc: close  ·  1–0 or ← →: pages", small);
        if (GUI.Button(new Rect(p.xMax - 220, p.yMax - 70, 190, 46), "Resume", button)) Close();
        GUI.matrix = keep;
    }

    void Tile(Rect r, string big, string what)
    {
        Fill(r, Box);
        GUI.Label(new Rect(r.x + 16, r.y + 10, r.width - 32, 44), big, head);
        GUI.Label(new Rect(r.x + 16, r.y + 52, r.width - 32, 30), what, small);
    }

    // ---------- the pages ----------

    void Character(Rect b)
    {
        var hp = knight.Health;
        float crit = (0.06f + LuminarSkills.Sum(x => x.crit) + LuminarGear.Crit + (knight.forgeLoadout != null && knight.forgeLoadout.SpiritEquipped ? 0.12f : 0f)) * 100f, reduce = Mathf.Min(0.6f, LuminarSkills.Sum(x => x.dmgReduce)) * 100f;
        int chores = 0; foreach (string f in LuminarStory.Flags) if (f.StartsWith("chore:")) chores++;
        int errands = 0; foreach (var q in LuminarStory.Story.sideQuests ?? new LuminarStory.SideQuest[0]) if (LuminarErrands.Done(q.id)) errands++;
        var clock = LuminarVillageClock.Main;
        var tiles = new (string, string)[] {
            ($"{knight.level}", "Level"), ($"{knight.xp} / {LuminarProgress.XpNext(knight.level)}", "Experience to the next level"),
            ($"{hp.HP} / {hp.maxHP}", "Health"), ($"{knight.attack}", "Attack"), ($"{knight.defense}", "Defence"),
            ($"{crit:0}%", "Critical blow chance"), ($"{reduce:0}%", "Damage turned aside"), ($"+{knight.potionHeal}", "Health from a draught"),
            ($"{knight.gold}", "Gold"), ($"{LuminarSkills.Points(knight)}", "Skill points to spend"), ($"{Mathf.Min(10, LuminarStory.Chapels)} / 10", "Chapels cleansed"),
            ($"{errands}", "Errands done for the folk"), ($"{chores}", "Chores done (a knight serves)"), ($"{(clock != null ? clock.day : 1)}", "Days in Luminar"),
            ($"{LuminarJournal.Entries.Count}", "Pages in the journal") };
        int cols = 5; float w = (b.width - (cols - 1) * 14) / cols, h = 96;
        for (int i = 0; i < tiles.Length; i++)
            Tile(new Rect(b.x + (i % cols) * (w + 14), b.y + (i / cols) * (h + 14), w, h), tiles[i].Item1, tiles[i].Item2);
        GUI.Label(new Rect(b.x, b.y + 3 * (h + 14) + 20, b.width, 120),
            "“Finally, my brethren, be strong in the Lord, and in the power of his might. Put on the whole armour of God.” (Ephesians 6:10–11)", small);
    }

    // how his armor looks (LuminarSuits): only the look, whatever he wears underneath it
    void Suit(Rect r)
    {
        var all = LuminarSuits.List; int i = System.Array.FindIndex(all, s => s.key == LuminarSuit.Worn), n = all.Length + 1; if (i < 0) i = all.Length; int go = 0;
        if (GUI.Button(new Rect(r.x, r.y, 40, r.height), "<", button)) go = n - 1; if (GUI.Button(new Rect(r.xMax - 40, r.y, 40, r.height), ">", button)) go = 1;
        GUI.Label(new Rect(r.x + 52, r.y + 4, r.width - 104, r.height), "Look  ·  " + LuminarSuits.Name(LuminarSuit.Worn), small); if (go > 0) { i = (i + go) % n; LuminarSuit.Worn = i < all.Length ? all[i].key : ""; note = $"{LuminarSuits.Name(LuminarSuit.Worn)}. Only the look changes."; }
    }

    void Gear(Rect b)
    {
        // what is worn in each slot; click another piece you own to put it on instead (bought at the shops and forges, or a general's gift)
        float y = b.y;
        GUI.Label(new Rect(b.x, y, b.width, 30), $"Attack {knight.attack}  ·  Defence {knight.defense}  ·  Health {knight.Health.maxHP}  ·  choose a piece to wear it", small); Suit(new Rect(b.xMax - 430, y - 2, 430, 32)); y += 34;
        foreach (string slot in LuminarGear.Slots)
        {
            var worn = LuminarGear.Get(LuminarGear.Worn(slot) ?? "");
            Fill(new Rect(b.x, y, b.width, 57), Box);
            GUI.Label(new Rect(b.x + 14, y + 13, 120, 32), LuminarGear.SlotName(slot), small);
            var made = slot == "weapon" && knight.forgeLoadout != null ? knight.forgeLoadout.Equipped : null; if (made != null) worn = null;   // his own make, from a forge
            GUI.Label(new Rect(b.x + 140, y + (made == null && worn == null ? 13 : 0), 530, 33), made != null ? made.Name : worn != null ? worn.name : "— none —", head);
            GUI.Label(new Rect(b.x + 140, y + 29, 530, 27), made != null ? "Made at the forge. Change it at any anvil." : worn != null ? worn.note : "", small);
            float x = b.x + 680;
            foreach (var it in LuminarGear.OwnedIn(slot))
            {
                if (worn != null && it.id == worn.id) continue;
                if (x > b.xMax - 200) break;
                if (GUI.Button(new Rect(x, y + 5, 190, 47), it.name, button)) { LuminarGear.Wear(it.id); LuminarProgress.Recalc(knight); note = $"You put on the {it.name}."; }
                x += 198;
            }
            y += 61;
        }
        y += 6;
        var rows = new List<(string, string, string)>();
        string[,] tools = { { "staff", "The Shepherd's Staff", "Lumin Aiden's crook. Sprint and jump to vault the chasms." },
                            { "hammer", "The Smith's Hammer", "Breaks a cracked wall. (Ironhold's.)" },
                            { "bell", "The Tide Bell", "Rung at a bell-post, turns the tide in the sea-caves. (Saltmere's.)" },
                            { "lantern", "Deborah's Lantern", "Lights the dark where no torch will burn, and burns the roots. (Thornwood's.)" },
                            { "mirror", "Josiah's Sun Mirror", "Set it in an empty mirror-bracket and turn it to send the sun where you will. (Dusthaven's.)" },
                            { "rope", "Lydia's Rope", "Cast it over an iron pulley and let it lift you. (Crystalpeak's.)" },
                            { "horn", "Gideon's Horn", "Blow it at a drift of ash and the breath scatters it; at a wind-vane, and it turns. (Ashfield's.)" },
                            { "shield", "Ruth's Shield", "Raise it (hold Guard) in a storm-column's bolt and the lightning breaks on it; turn it to a copper rod and the bolt goes there. (Stormgate's.)" },
                            { "oil", "Samuel's Horn of Oil", "Anoint with it what is set apart: the knights' seal opens to nothing else. (Shadowmere's.)" },
                            { "trumpet", "Michael's Trumpet", "Sound it at the sealed vault: one note, and it opens. (Hellgate's.)" } };
        for (int i = 0; i < tools.GetLength(0); i++)
        {
            bool has = LuminarDungeon.HasTool(tools[i, 0]);
            rows.Add(("Tool", has ? tools[i, 1] : "— not found yet —", has ? tools[i, 2] : ""));
        }
        // the tools, three to a row, small
        for (int i = 0; i < rows.Count; i++)
        {
            var (slot, what, about) = rows[i];
            float cw = (b.width - 20) / 3, cx = b.x + (i % 3) * (cw + 10), cy = y + (i / 3) * 34;
            GUI.Label(new Rect(cx, cy, cw, 36), $"<color=#CFC7B2>{slot}</color>  {what}", small);
        }
    }

    void Items(Rect b)
    {
        Fill(new Rect(b.x, b.y, b.width, 90), Box);
        GUI.Label(new Rect(b.x + 16, b.y + 10, 700, 40), $"Healing draughts × {knight.potions}", head);
        GUI.Label(new Rect(b.x + 16, b.y + 50, 900, 34), $"Each gives back {knight.potionHeal} health. (Q / RB in a fight.)", small);
        if (GUI.Button(new Rect(b.xMax - 220, b.y + 20, 200, 50), "Drink one", button))
        {
            if (knight.potions <= 0) note = "No draughts left.";
            else if (knight.Health.HP >= knight.Health.maxHP) note = "You're already whole.";
            else { knight.potions--; note = $"+{knight.Health.Heal(knight.potionHeal)} health."; }
        }
        float y = b.y + 110;
        foreach (var it in LuminarGear.Items)
        {
            if (it.kind == "gear" || it.id == "potion" || LuminarGear.Count(it.id) <= 0) continue;
            Fill(new Rect(b.x, y, b.width, 60), Box);
            GUI.Label(new Rect(b.x + 16, y + 6, 700, 34), $"{it.name} × {LuminarGear.Count(it.id)}", head);
            GUI.Label(new Rect(b.x + 16, y + 36, 900, 24), it.note, small);
            if (it.kind != "raw" && GUI.Button(new Rect(b.xMax - 220, y + 8, 200, 44), it.kind == "food" ? "Eat one" : "Drink one", button)) note = LuminarGear.Use(it.id, knight);
            y += 68;
        }
        foreach (var id in LuminarMeals.Carried())   // what he's cooked at his campfires
        {
            Fill(new Rect(b.x, y, b.width, 60), Box);
            GUI.Label(new Rect(b.x + 16, y + 6, 700, 34), $"{LuminarMeals.Name(id)} × {LuminarGear.Count(id)}", head);
            GUI.Label(new Rect(b.x + 16, y + 36, 900, 24), LuminarMeals.Describe(id), small);
            if (GUI.Button(new Rect(b.xMax - 220, y + 8, 200, 44), "Eat one", button)) note = LuminarMeals.Eat(id, knight);
            y += 68;
        }
        if (LuminarHunt.Sticks > 0 && LuminarHunt.Main != null) { if (GUI.Button(new Rect(b.x, y, 340, 48), $"Lay a campfire ({LuminarHunt.Sticks} of 3 sticks)", button)) { Close(); LuminarJournal.Toast(LuminarHunt.Main.MakeCamp()); return; } y += 60; }
        if (LuminarBible.Has) { if (GUI.Button(new Rect(b.x, y, 340, 48), "Read your Bible", button)) { Close(); LuminarBible.Open(); return; } y += 60; }
        GUI.Label(new Rect(b.x, y, 600, 40), "Keepsakes", head); y += 44;
        var keeps = new List<string>();
        if (LuminarErrands.Done("q0a")) keeps.Add("A little lamb carved out of olive wood, worn smooth by a thumb. Old Ezra's, from Widow Hannah.");
        if (LuminarErrands.Done("q0b")) keeps.Add("A loaf from Martha's oven, every morning, for as long as she's an oven.");
        if (LuminarErrands.Done("q0c")) keeps.Add("Brother Silas reads matins from the old psalter you brought home.");
        if (LuminarErrands.Done("q3a")) keeps.Add("The old stump Elah felled the year Gideon was born, with the axe-head set on it.");
        if (LuminarErrands.Done("q5a")) keeps.Add("Zacchaeus's cairn of valley stones, one for every climb. Old Silas says: add one now and then.");
        if (LuminarErrands.Done("q7a")) keeps.Add("Ira's round shield on its old stand, from the royal crypt. Old Benaiah says: let it keep your gate.");
        if (LuminarErrands.Done("q8a")) keeps.Add("Sir Gareth's dented helm on a post by the gate, from the knights' barrow. Old Mordecai says: let it keep the road to your door.");
        if (LuminarErrands.Done("q9a")) keeps.Add("Eli's pilgrim staff with its scallop shell, from the ossuary under Hellgate. Widow Naomi says: every road has an end; mind you look for it.");
        if (LuminarErrands.Done("q6a")) keeps.Add("Jael's hearthstone from the old inn, still faintly warm. Old Naomi says: light it of a winter's night.");
        if (LuminarErrands.Done("q4a")) keeps.Add("Keturah's water-jar, still full. Old Hagar says: never cross the sand with an empty jar.");
        if (keeps.Count == 0) keeps.Add("Nothing yet. The folk of the towns may give you something to keep.");
        foreach (var k in keeps) { GUI.Label(new Rect(b.x + 16, y, b.width - 32, 34), "· " + k, label); y += 38; }
        y += 16;
        GUI.Label(new Rect(b.x, y, 600, 40), "The Ossuary of the Shepherds", head); y += 44;
        const string d = "cata0";
        GUI.Label(new Rect(b.x + 16, y, b.width - 32, 34),
            $"Small keys: {LuminarDungeon.SmallKeys(d)}     Great key: {(LuminarDungeon.Has(d, "bosskey") ? "yes" : "no")}     Map: {(LuminarDungeon.Has(d, "map") ? "yes" : "no")}     Compass: {(LuminarDungeon.Has(d, "compass") ? "yes" : "no")}", label);
    }

    int way; float sureBack;
    void Skills(Rect b)
    {
        var tree = LuminarSkills.All;   // the knight's three ways, the weapons, and the companion's
        int pts = LuminarSkills.Points(knight);
        GUI.Label(new Rect(b.x, b.y - 2, 1260, 38), $"<color=#DDAA4C>{pts}</color> skill point{(pts == 1 ? "" : "s")} to spend  ·  {LuminarSkills.Spent} spent  ·  two points every level; follow the lines", label);
        int rc = LuminarSkills.RespecCost(knight);
        GUI.Tabs(true);   // (he doesn't begin on these: on the first skill)
        if (GUI.Button(new Rect(b.xMax - 320, b.y - 6, 320, 44), sureBack > Time.unscaledTime ? "Sure? Every skill goes back" : $"Give them all back ({(rc > 0 ? rc + " gold" : "free")})", button)) { if (sureBack > Time.unscaledTime) { note = LuminarSkills.Respec(knight); sureBack = 0f; } else sureBack = Time.unscaledTime + 5f; }
        if (tree.Length == 0) { GUI.Tabs(false); GUI.Label(new Rect(b.x, b.y + 50, b.width, 40), "(No skills found: Resources/Story/skills.json is missing.)", label); return; }
        way = Mathf.Clamp(way, 0, tree.Length - 1); float ww = b.width / tree.Length; var ts = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
        for (int c = 0; c < tree.Length; c++)
        {
            int got = 0; foreach (var n in tree[c].nodes) if (LuminarSkills.Has(n.id)) got++; ColorUtility.TryParseHtmlString(tree[c].color, out Color wc); Rect r = new Rect(b.x + c * ww, b.y + 46, ww - 8, 44);
            Fill(r, c == way ? new Color(wc.r * 0.42f, wc.g * 0.42f, wc.b * 0.42f, 1f) : Box); if (c == way) Fill(new Rect(r.x, r.yMax - 4, r.width, 4), wc); GUI.Label(r, $"{tree[c].name.Split('·')[0].Trim()}  {got}/{tree[c].nodes.Length}", ts); if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { way = c; selected = null; }
        }
        GUI.Tabs(false); var br = tree[way]; ColorUtility.TryParseHtmlString(br.color, out Color bc); bool arms = br.key == "arms"; int lo = 0, hi = 0, wide = 0; foreach (var n in br.nodes) { lo = Mathf.Min(lo, n.row); hi = Mathf.Max(hi, n.row); wide = Mathf.Max(wide, Col(n)); }
        float x0 = b.x + (arms ? 190f : 0f), y0 = b.y + (lo < 0 ? 158f : 140f), cw = Mathf.Min(250f, (b.width - (x0 - b.x)) / (wide + 1)), nw = cw - 22f, rh = Mathf.Min(142f, 460f / Mathf.Max(1, hi - lo + 1)), nh = Mathf.Min(62f, rh - 12f); bool low = nh < 56f;   // (eight lines of weapons: the price goes beside the name)
        Rect Of(LuminarSkills.Node n) => new Rect(x0 + Col(n) * cw, y0 + (n.row - lo) * rh, nw, nh);
        GUI.Label(new Rect(b.x, b.y + 98, b.width, 30), br.style, small);
        foreach (var n in br.nodes)   // the lines between them
        {
            var from = LuminarSkills.Previous(n); if (from == null || System.Array.IndexOf(br.nodes, from) < 0) continue; Rect a = Of(from), to = Of(n); Color lc = LuminarSkills.Has(n.id) ? bc : new Color(0.36f, 0.29f, 0.18f);
            if (from.row == n.row) Fill(new Rect(a.xMax, a.center.y - 2, to.x - a.xMax, 4), lc); else { float vx = a.x + nw * 0.8f; Fill(new Rect(vx - 2, Mathf.Min(a.center.y, to.center.y), 4, Mathf.Abs(to.center.y - a.center.y)), lc); Fill(new Rect(vx - 2, to.center.y - 2, to.x - vx + 2, 4), lc); }
        }
        LuminarSkills.Node sel = null; var ls = new GUIStyle(label) { fontSize = 19, alignment = TextAnchor.MiddleCenter }; var cs = new GUIStyle(small) { fontSize = 16, alignment = TextAnchor.MiddleCenter }; var hs = new GUIStyle(head) { fontSize = 19 }; hs.normal.textColor = bc;
        foreach (var n in br.nodes)
        {
            bool has = LuminarSkills.Has(n.id), can = LuminarSkills.CanLearn(n, knight); Rect r = Of(n); if (!string.IsNullOrEmpty(n.line)) GUI.Label(arms ? new Rect(b.x, r.center.y - 15, 180, 30) : new Rect(r.x, n.row < 0 ? r.y - 28 : r.yMax + 16, 300, 28), n.line, hs);
            if (n.id == selected) Fill(new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 10), Gold); Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), has ? bc : can ? new Color(0.62f, 0.49f, 0.25f) : new Color(0.24f, 0.20f, 0.13f)); Fill(r, has ? new Color(bc.r * 0.42f, bc.g * 0.42f, bc.b * 0.42f, 1f) : can ? new Color(0.22f, 0.17f, 0.10f) : new Color(0.13f, 0.11f, 0.08f));
            ls.normal.textColor = has ? Color.white : can ? Ink : Dim; GUI.Label(low ? new Rect(r.x + 4, r.y, r.width - 66, r.height) : new Rect(r.x + 4, r.y, r.width - 8, r.height - 6), n.name, ls); if (!low) Fill(new Rect(r.center.x - 34, r.yMax - 9, 68, 20), new Color(0.09f, 0.07f, 0.04f)); GUI.Label(low ? new Rect(r.xMax - 66, r.y, 64, r.height) : new Rect(r.center.x - 40, r.yMax - 11, 80, 24), has ? "learned" : $"{n.cost} ★", cs);
            if (GUI.On(r)) selected = n.id; if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { bool again = selected == n.id; selected = n.id; if (again && GUI.UsingPad && can && LuminarSkills.Learn(n, knight)) note = $"Learned {n.name}."; }
            if (n.id == selected) sel = n;
        }
        // the one chosen: what it does, and learn it
        Rect d = new Rect(b.x, b.yMax - 110, b.width, 104);
        Fill(d, Box);
        if (sel == null) { GUI.Label(new Rect(d.x + 16, d.y + 30, d.width - 32, 40), GUI.UsingPad ? "Go to a skill to read it; A learns it." : "Choose a skill to read it.", small); return; }
        var great = LuminarGreat.OfNode(sel.id); GUI.Label(new Rect(d.x + 16, d.y + 8, d.width - 420, 40), sel.name + (great != null ? $"  <size=20><color=#DDAA4C>{great.name}: {great.gift}</color></size>" : ""), head);
        string later = LuminarSkills.NotYet(sel);
        GUI.Label(new Rect(d.x + 16, d.y + 44, d.width - 420, 56), sel.desc + (great != null ? ". " + great.does : "") + (later != null ? $"  <color=#CFC7B2>({later})</color>" : ""), label);
        var prev = LuminarSkills.Previous(sel);
        string why = LuminarSkills.Has(sel.id) ? "Learned" : prev != null && !LuminarSkills.Has(prev.id) ? $"Needs {prev.name} first" : pts < sel.cost ? $"Needs {sel.cost}★ (you have {pts})" : $"Learn  ({sel.cost}★)";
        if (great != null && LuminarSkills.Has(sel.id)) { bool on = LuminarGreat.Shown(great.id); if (GUI.Button(new Rect(d.xMax - 380, d.y + 24, 360, 56), on ? "Carry it plain" : "Carry " + great.name, button)) LuminarGreat.Show(great.id, !on); return; }
        GUI.enabled = LuminarSkills.CanLearn(sel, knight);
        if (GUI.Button(new Rect(d.xMax - 380, d.y + 24, 360, 56), why, button) && LuminarSkills.Learn(sel, knight)) note = $"Learned {sel.name}.";
        GUI.enabled = true;
    }
    static int Col(LuminarSkills.Node n) => n.col > 0 ? n.col : n.tier;   // (the companions' trees have only their order)

    // what the Lumins have taught him, and how it's done
    void Strikes(Rect b)
    {
        int n = 0; for (int i = 0; i < LuminarStrikes.All.Length; i++) if (LuminarStrikes.Known(i)) n++;
        GUI.Label(new Rect(b.x, b.y - 2, b.width, 34), $"<color=#DDAA4C>{n}</color> of {LuminarStrikes.All.Length} learned  ·  the Lumins teach them  ·  one straight after another, a different one, is stronger", label);
        float h = (b.height - 40f) / 5f, w = b.width / 2f; for (int i = 0; i < LuminarStrikes.All.Length; i++)
        {
            var s = LuminarStrikes.All[i]; bool has = LuminarStrikes.Known(i); Rect r = new Rect(b.x + (i / 5) * w, b.y + 40f + (i % 5) * h, w - 12f, h - 10f); Fill(r, Box); Fill(new Rect(r.x, r.y, 5f, r.height), has ? s.light : new Color(0.3f, 0.27f, 0.2f));
            if (!has) { GUI.Label(new Rect(r.x + 20, r.y + r.height / 2f - 18, r.width - 30, 36), "<color=#8F8874>Not yet learned</color>", label); continue; }
            GUI.Label(new Rect(r.x + 20, r.y + 6, r.width - 30, 34), $"{s.name}  <size=18><color=#CFC7B2>· {s.lumin}</color></size>", head); GUI.Label(new Rect(r.x + 20, r.y + 40, r.width - 30, 28), $"<color=#DDAA4C>{s.How}</color>", small); GUI.Label(new Rect(r.x + 20, r.y + 66, r.width - 30, r.height - 68), s.does, small);
        }
    }

    void Companion(Rect b)
    {
        var line = LuminarCompanion.Current;
        if (line == null) { GUI.Label(new Rect(b.x, b.y, b.width, 80), "No companion walks with you yet. One will find you when you're out in the world.", label); return; }
        int f = LuminarCompanion.FormNow; var fm = line.forms[f];
        GUI.Label(new Rect(b.x, b.y, b.width, 40), $"{fm.name}  <color=#CFC7B2>· {line.name}, {line.focus}</color>", head);
        GUI.Label(new Rect(b.x, b.y + 40, b.width, 60), line.desc, label);
        float y = b.y + 110;
        for (int i = 0; i < line.forms.Length; i++)
        {
            var x = line.forms[i]; Rect r = new Rect(b.x + i * (b.width / 3f), y, b.width / 3f - 14, 200);
            Fill(r, i == f ? new Color(0.24f, 0.21f, 0.16f) : Box);
            if (i == f) Fill(new Rect(r.x, r.y, r.width, 4), Gold);
            int at = i == 0 ? 1 : i == 1 ? 6 : 12;
            GUI.Label(new Rect(r.x + 14, r.y + 10, r.width - 28, 34), x.name + (i == f ? "  (now)" : i > f ? $"  (level {at})" : ""), head);
            var bn = x.bonus; var parts = new System.Collections.Generic.List<string>();
            if (bn != null)
            {
                if (bn.atk > 0) parts.Add($"+{bn.atk:0} attack"); if (bn.def > 0) parts.Add($"+{bn.def:0} defence"); if (bn.maxHp > 0) parts.Add($"+{bn.maxHp:0} health");
                if (bn.crit > 0) parts.Add($"+{bn.crit * 100f:0}% crit"); if (bn.healMult > 0) parts.Add($"+{bn.healMult * 100f:0}% healing"); if (bn.dmgReduce > 0) parts.Add($"{bn.dmgReduce * 100f:0}% damage turned aside");
            }
            GUI.Label(new Rect(r.x + 14, r.y + 50, r.width - 28, 60), string.Join(", ", parts), label);
            if (!string.IsNullOrEmpty(x.ability)) GUI.Label(new Rect(r.x + 14, r.y + 112, r.width - 28, 84), $"<color=#DDAA4C>{x.abilityName}</color>: {x.abilityDesc}", small);
        }
        y += 220;
        GUI.Label(new Rect(b.x, y, b.width, 34), $"Command: <color=#DDAA4C>{line.cmd.name}</color>  ·  {line.tree.style}", label); y += 44;
        if (LuminarStory.Flags.Contains("barding:seraph"))   // the King's prize for the Royal Park's record
        {
            bool wear = LuminarStory.Flags.Contains("barding:wear");
            GUI.Label(new Rect(b.x, y, 700, 34), $"Seraph's Pet Barding: <color=#DDAA4C>{(wear ? "worn" : "put away")}</color>  <color=#CFC7B2>(white and gold, on the final form)</color>", label);
            if (GUI.Button(new Rect(b.x + 720, y - 4, 220, 40), wear ? "Take it off" : "Put it on")) { if (wear) LuminarStory.ClearFlag("barding:wear"); else LuminarStory.SetFlag("barding:wear"); }
            y += 46;
        }
        GUI.Label(new Rect(b.x, y, b.width, 130),
            "G (d-pad down): its command, in a fight.   H (d-pad up): ride its final form, in the open world; Z or Ctrl to get down.\n" +
            "Riding the Great Dove: Space climbs, Shift dives; it comes down to land before you get off. The Sea Dragon swims; get down on solid ground.\n" +
            $"Its own skills are on the Skills page ({line.tree.name}), bought with the same points as yours.", small);
    }

    // left: the story, the errands he's been asked, today's chores. Right: the one chosen, step by step, and whether the compass follows it (or the journal)
    string questSeen; bool journal; const string StoryKey = "story";
    void Quests(Rect b)
    {
        const float lw = 560f; Rect left = new Rect(b.x, b.y, lw, b.height), right = new Rect(b.x + lw + 24, b.y, b.width - lw - 24, b.height); string follow = LuminarQuestGuide.Followed ?? StoryKey;
        var rows = new List<(string key, string big, string little, bool done)>(); var c = LuminarStory.Current; var now = c != null ? LuminarStory.Def(c.id) : null;
        rows.Add((null, "THE STORY", null, false)); if (now != null) rows.Add((StoryKey, now.title, now.chapter > 0 ? $"Chapter {now.chapter} of {LuminarChapters.Count}" : "The beginning", false));
        else rows.Add((null, null, "The story is told. The realm is at peace.", false));
        rows.Add((null, "ERRANDS", null, false)); int n = 0; var finished = new List<LuminarStory.SideQuest>();
        foreach (var q in LuminarStory.Story.sideQuests ?? new LuminarStory.SideQuest[0])
        { if (LuminarErrands.Done(q.id)) { finished.Add(q); continue; } if (!LuminarErrands.Asked(q.id)) continue; n++; rows.Add((q.id, Big(LuminarErrands.Short(q)), $"{q.giver}, {q.town}" + (LuminarErrands.Found(q.id) ? "  ·  go back to them" : ""), false)); }
        if (n == 0) rows.Add((null, null, "None just now. The folk of a village may ask a knight's help.", false));
        var chores = FindObjectsByType<LuminarChore>(FindObjectsSortMode.None); if (chores.Length > 0) { rows.Add((null, "TODAY'S CHORES", null, false)); foreach (var h in chores) rows.Add((null, null, $"{(h.DoneToday ? "✓ " : "·  ")}{h.owner}: {h.title}", h.DoneToday)); }
        bool any = false; foreach (var qs in LuminarStory.Quests) if (qs.done) any = true;
        if (any || finished.Count > 0) { rows.Add((null, "DONE", null, true)); foreach (var qs in LuminarStory.Quests) { var d = LuminarStory.Def(qs.id); if (qs.done && d != null) rows.Add((null, null, (d.chapter > 0 ? $"✓ Chapter {d.chapter}: " : "✓ ") + d.title, true)); } foreach (var q in finished) rows.Add((null, null, $"✓ {q.giver}: {LuminarErrands.Short(q)}", true)); }
        if (questSeen == null || !rows.Exists(x => x.key == questSeen)) questSeen = rows.Exists(x => x.key == follow) ? follow : rows.Find(x => x.key != null).key;
        float Tall((string key, string big, string little, bool done) x) => x.key != null ? 74 : x.big != null ? 46 : 32;
        float all = 0; foreach (var x in rows) all += Tall(x);
        scrollQuests = GUI.BeginScrollView(left, scrollQuests, new Rect(0, 0, lw - 24, all)); float y = 0; var cap = new GUIStyle(small) { fontSize = 18, fontStyle = FontStyle.Bold }; cap.normal.textColor = Gold; var line = new GUIStyle(small) { wordWrap = false };
        foreach (var x in rows)
        {
            float h = Tall(x); if (x.key == null && x.big != null) GUI.Label(new Rect(2, y + 16, lw - 30, 26), x.big, cap); else if (x.key == null) GUI.Label(new Rect(2, y + 2, lw - 30, 28), x.little, line);
            else
            {
                Rect card = new Rect(0, y, lw - 30, h - 8); bool on = !journal && x.key == questSeen; Fill(card, on ? new Color(0.25f, 0.21f, 0.15f) : Box); if (on) Fill(new Rect(card.x, card.y, 4, card.height), Gold);
                GUI.Label(new Rect(card.x + 18, card.y + 7, card.width - 60, 30), x.big, new GUIStyle(label) { wordWrap = false }); GUI.Label(new Rect(card.x + 18, card.y + 36, card.width - 60, 26), x.little, line);
                if (x.key == follow) GUI.Label(new Rect(card.xMax - 40, card.y + 16, 30, 34), "◆", head);
                if (GUI.Button(card, GUIContent.none, GUIStyle.none)) { questSeen = x.key; journal = false; }
            }
            y += h;
        }
        GUI.EndScrollView();
        Fill(right, Box); if (GUI.Button(new Rect(right.xMax - 210, right.y + 16, 190, 42), journal ? "The quest" : "The journal", button)) journal = !journal;
        if (journal) { Journal(new Rect(right.x + 28, right.y + 20, right.width - 48, right.height - 36)); return; }
        if (questSeen == null) return; bool story = questSeen == StoryKey; var er = story ? null : LuminarErrands.Get(questSeen); float x0 = right.x + 28, w = right.width - 56; y = right.y + 18;
        GUI.Label(new Rect(x0, y, w - 210, 46), story ? now.title : Big(LuminarErrands.Short(er)), new GUIStyle(title) { fontSize = 30, wordWrap = true }); y += story ? 44 : 78;
        GUI.Label(new Rect(x0, y, w, 28), story ? (now.chapter > 0 ? $"Chapter {now.chapter}  ·  {LuminarChapters.Town(now.chapter)}" : "Hearthvale") : $"For {er.giver}  ·  {er.town}", small); y += 40;
        if (story && !string.IsNullOrEmpty(now.start)) { float h = Height(now.start, w); GUI.Label(new Rect(x0, y, w, h), now.start, label); y += h + 16; }
        Fill(new Rect(x0, y, w, 1), new Color(Gold.r, Gold.g, Gold.b, 0.35f)); y += 16;
        if (story)
            for (int i = 0; i < now.steps.Length && i <= c.step + 1; i++)   // done, now, and only that there is more
            {
                bool past = i < c.step, here = i == c.step; if (i > c.step) { GUI.Label(new Rect(x0 + 2, y, w, 30), "·  ·  ·", small); break; }
                var st = past ? small : label; float h = Mathf.Max(30, GUI.Tall(st, now.steps[i].text, w - 44)); GUI.Label(new Rect(x0, y - (here ? 3 : 0), 34, 34), past ? "✓" : "◆", past ? small : head); GUI.Label(new Rect(x0 + 40, y, w - 44, h), now.steps[i].text, st); y += h + 10;
            }
        else
        {
            bool found = LuminarErrands.Found(er.id); string[] st = { Big(LuminarErrands.Short(er)) + ".", $"Take word back to {er.giver} in {er.town}." };
            for (int i = 0; i < 2; i++) { bool past = i == 0 && found, here = i == (found ? 1 : 0); GUI.Label(new Rect(x0, y - (here ? 3 : 0), 34, 34), past ? "✓" : here ? "◆" : "·", here ? head : small); GUI.Label(new Rect(x0 + 40, y, w - 44, 60), st[i], here ? label : small); y += 46; }
            if (er.ask != null && er.ask.Length > 0) { y += 10; string said = "“" + er.ask[0].Trim('“', '”') + "”"; GUI.Label(new Rect(x0, y, w, 150), said, small); }
        }
        if (questSeen == follow) GUI.Label(new Rect(x0, right.yMax - 56, w, 34), "◆  The compass is following this", new GUIStyle(label) { normal = { textColor = Gold } });
        else if (GUI.Button(new Rect(x0, right.yMax - 66, 320, 48), "Follow this one", button)) { LuminarQuestGuide.SetFollowed(story ? null : questSeen); note = "The compass follows it."; }
    }
    static string Big(string t) => string.IsNullOrEmpty(t) ? "" : char.ToUpper(t[0]) + t.Substring(1);

    void Journal(Rect r)   // newest first
    {
        GUI.Label(new Rect(r.x, r.y, r.width, 40), "The journal", head); var entries = LuminarJournal.Entries; Rect view = new Rect(r.x, r.y + 50, r.width, r.height - 50);
        float jh = 0; for (int i = 0; i < entries.Count; i++) jh += Height(entries[i].text, view.width - 30) + 44;
        scrollJournal = GUI.BeginScrollView(view, scrollJournal, new Rect(0, 0, view.width - 24, Mathf.Max(jh, 10))); float y = 0; if (entries.Count == 0) GUI.Label(new Rect(0, 0, view.width - 30, 40), "Empty, so far.", small);
        for (int i = entries.Count - 1; i >= 0; i--) { var e = entries[i]; GUI.Label(new Rect(0, y, view.width - 30, 30), e.place, small); y += 28; float th = Height(e.text, view.width - 30); GUI.Label(new Rect(0, y, view.width - 30, th), e.text, label); y += th + 16; }
        GUI.EndScrollView();
    }

    // the chapters: start from any of them, with a knight made for it, in a save of its own (LuminarChapters)
    int chapterSeen;
    void Chapters(Rect b)
    {
        int count = LuminarChapters.Count, now = LuminarChapters.Now; bool away = LuminarChapters.Playing; if (chapterSeen < 1) chapterSeen = Mathf.Clamp(now, 1, count);
        GUI.Label(new Rect(b.x, b.y + 4, b.width - 660, 34), away ? "You're playing from a chosen chapter. Your own game is waiting, just as you left it." : "Start from any chapter. Your own game is kept safe and is never written over.", label);
        GUI.Tabs(true); if (away && GUI.Button(new Rect(b.xMax - 640, b.y - 2, 330, 44), "Back to my own game", button)) { GUI.Tabs(false); Close(); LuminarChapters.Back(); return; }
        if (GUI.Button(new Rect(b.xMax - 300, b.y - 2, 300, 44), "Watch the opening", button)) { GUI.Tabs(false); Close(); LuminarIntro.Play(null); return; } GUI.Tabs(false);
        const int cols = 4; float gap = 14, cw = (b.width - gap * (cols - 1)) / cols, ch = 138, y0 = b.y + 60; var tiny = new GUIStyle(small) { fontSize = 17, fontStyle = FontStyle.Bold }; tiny.normal.textColor = Gold; var name = new GUIStyle(label) { fontStyle = FontStyle.Bold };
        for (int i = 1; i <= count; i++)
        {
            var q = LuminarChapters.Of(i); if (q == null) continue; Rect r = new Rect(b.x + (i - 1) % cols * (cw + gap), y0 + (i - 1) / cols * (ch + gap), cw, ch); bool on = i == chapterSeen, done = LuminarChapters.Done(i);
            Fill(r, on ? new Color(0.25f, 0.21f, 0.15f) : Box); if (on) Fill(new Rect(r.x, r.y, r.width, 4), Gold);
            GUI.Label(new Rect(r.x + 18, r.y + 14, r.width - 120, 24), $"CHAPTER {i}", tiny); GUI.Label(new Rect(r.xMax - 120, r.y + 14, 104, 24), done ? "✓ done" : i == now ? "◆ now" : "", new GUIStyle(small) { fontSize = 17, alignment = TextAnchor.UpperRight });
            GUI.Label(new Rect(r.x + 18, r.y + 40, r.width - 34, 58), q.title, name); GUI.Label(new Rect(r.x + 18, r.yMax - 34, r.width - 34, 26), LuminarChapters.Town(i), small);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) chapterSeen = i;
        }
        var s = LuminarChapters.Of(chapterSeen); if (s == null) return; Rect d = new Rect(b.x, y0 + 3 * (ch + gap) + 4, b.width, b.yMax - y0 - 3 * (ch + gap) - 4); Fill(d, Box);
        GUI.Label(new Rect(d.x + 22, d.y + 14, d.width - 420, 40), $"Chapter {chapterSeen}: {s.title}", head); GUI.Label(new Rect(d.x + 22, d.y + 54, d.width - 420, 60), s.start, label);
        GUI.Label(new Rect(d.x + 22, d.yMax - 56, d.width - 420, 50), chapterSeen == 1 ? "The storybook opening, then you wake at your grandfather Tobias's house. Level 1."
            : chapterSeen > 10 ? $"You start at the door of Hellgate's cathedral. Level {LuminarChapters.Level(chapterSeen)}, with every Lumin's gift and tool." : $"You start on the road outside {LuminarChapters.Town(chapterSeen)}. Level {LuminarChapters.Level(chapterSeen)}, with the gifts and tools from the chapters before.", small);
        if (GUI.Button(new Rect(d.xMax - 350, d.center.y - 32, 328, 64), chapterSeen == 1 ? "Start from the beginning" : $"Start chapter {chapterSeen}", button)) { string why = LuminarChapters.Start(chapterSeen); if (why == "") Close(); else note = why; }
    }

    float Height(string text, float width) => GUI.Tall(label, text, width);

    void Map(Rect b)
    {
        if (LuminarDungeonMap.Current != null) { LuminarDungeonMap.Current.Draw(b); return; }
        // out in the realm: the map of the town he's in, or of the whole land (Tools/world/map_pictures.py draws them from the land itself)
        if (atlas == null) { var t = Resources.Load<TextAsset>("Map/map"); atlas = t != null ? JsonUtility.FromJson<Atlas>(t.text) : new Atlas(); }
        Vector3 me = knight.transform.position; AtlasTown here = null; if (LuminarGame.Here == LuminarGame.World && atlas.towns != null) foreach (var t in atlas.towns) if (Mathf.Abs(me.x - t.x) < t.r && Mathf.Abs(me.z - t.z) < t.r) here = t;
        if (LuminarGame.Here != LuminarGame.World || atlas.towns == null) { GUI.Label(b, "No map of here.", label); return; }
        bool town = here != null && !wholeRealm; string pic = town ? here.name.ToLowerInvariant() : "realm"; if (pic != chartOf) { chart = Resources.Load<Texture2D>("Map/" + pic); chartOf = pic; }
        float x0 = town ? here.x - here.r : atlas.x0, x1 = town ? here.x + here.r : atlas.x1, z0 = town ? here.z - here.r : atlas.z0, z1 = town ? here.z + here.r : atlas.z1, hgt = b.height, wid = hgt * (x1 - x0) / (z1 - z0);
        var m = new Rect(b.x + (town ? 0f : 90f), b.y, wid, hgt); Fill(new Rect(m.x - 4, m.y - 4, m.width + 8, m.height + 8), new Color(0.42f, 0.30f, 0.18f)); if (chart != null) GUI.DrawTexture(m, chart, ScaleMode.StretchToFill); else Fill(m, Box);
        Vector2 P(Vector3 w) => new Vector2(m.x + (w.x - x0) / (x1 - x0) * m.width, m.y + (z1 - w.z) / (z1 - z0) * m.height);
        if (mapName == null) { mapName = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false }; mapName.normal.textColor = Color.white; }
        var taken = new List<Rect>(); void Name(Vector2 at, string s, bool must)
        {   // a name under its place, dark round the edge so it reads on any ground; left out where it would lie over another
            float w = mapName.CalcSize(new GUIContent(s)).x + 14f; var r = new Rect(Mathf.Clamp(at.x - w / 2f, m.x, m.xMax - w), at.y, w, 24f); foreach (var o in taken) if (o.Overlaps(r)) { if (!must) return; r.y = o.yMax; } taken.Add(r);
            var old = GUI.color; GUI.color = new Color(0f, 0f, 0f, 0.85f); foreach (var o in new[] { new Vector2(-1.5f, 0f), new Vector2(1.5f, 0f), new Vector2(0f, -1.5f), new Vector2(0f, 1.5f) }) GUI.Label(new Rect(r.x + o.x, r.y + o.y, r.width, r.height), s, mapName); GUI.color = must ? new Color(1f, 0.90f, 0.60f) : Color.white; GUI.Label(r, s, mapName); GUI.color = old;
        }
        if (!town) foreach (var t in atlas.towns) { var at = P(new Vector3(t.x, 0f, t.z)); Fill(new Rect(at.x - 5, at.y - 5, 10, 10), new Color(0.25f, 0.16f, 0.10f)); Fill(new Rect(at.x - 3, at.y - 3, 6, 6), Gold); Name(at + new Vector2(0f, 5f), t.name, false); }
        else
        { if (here.spots != null) foreach (var sp in here.spots) Name(P(new Vector3(sp.x, 0f, sp.z)) + new Vector2(0f, -12f), sp.name, false); }
        // what he's about, and he himself
        var goal = LuminarQuestGuide.Target; if (goal != null) { var g = P(goal.Value); g.x = Mathf.Clamp(g.x, m.x + 14, m.xMax - 14); g.y = Mathf.Clamp(g.y, m.y + 14, m.yMax - 14); var keep = GUI.matrix; LuminarUi.Turn(45f, g); Fill(new Rect(g.x - 11, g.y - 11, 22, 22), new Color(0.2f, 0.12f, 0.05f)); Fill(new Rect(g.x - 8, g.y - 8, 16, 16), Gold); GUI.matrix = keep; }
        if (arrow == null) { arrow = new Texture2D(48, 48, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "arrow" }; for (int y = 0; y < 48; y++) for (int x = 0; x < 48; x++) { float u = Mathf.Abs(x - 23.5f), v = y / 47f, half = (1f - v) * 17f, notch = 0.26f * (1f - u / 17f); arrow.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(half - u + 0.5f) * Mathf.Clamp01((v - notch) * 24f))); } arrow.Apply(); }
        { var k = P(me); var keep = GUI.matrix; var old = GUI.color; LuminarUi.Turn(knight.transform.eulerAngles.y, k); GUI.color = new Color(0.05f, 0.08f, 0.2f); GUI.DrawTexture(new Rect(k.x - 20, k.y - 20, 40, 40), arrow); GUI.color = new Color(0.55f, 0.80f, 1f); GUI.DrawTexture(new Rect(k.x - 14, k.y - 13, 28, 28), arrow); GUI.color = old; GUI.matrix = keep; }
        // beside it: where this is, and what it wants of him
        float sx = m.xMax + 44f, sw = b.xMax - sx; GUI.Label(new Rect(sx, b.y, sw, 40), town ? here.name : "The realm of Luminar", head);
        if (here != null) { if (GUI.Button(new Rect(sx, b.y + 52, 300, 50), town ? "See the whole realm" : "See " + here.name, button)) wholeRealm = !wholeRealm; }
        string line = LuminarQuestGuide.Line(LuminarQuestGuide.Followed); if (line != "") { GUI.Label(new Rect(sx, b.y + 130, sw, 34), LuminarQuestGuide.Title(LuminarQuestGuide.Followed), head); GUI.Label(new Rect(sx, b.y + 166, sw, 190), LuminarQuestGuide.Words(LuminarQuestGuide.Followed), label); }
        GUI.Label(new Rect(sx, b.yMax - 72, sw, 70), "Blue arrow: you, and the way you face.\nGold diamond: what you're about.  North is up.", small);
    }
    [System.Serializable] class AtlasSpot { public string name; public float x, z; }
    [System.Serializable] class AtlasTown { public string name; public float x, z, r; public AtlasSpot[] spots; }
    [System.Serializable] class Atlas { public float x0, x1, z0, z1; public AtlasTown[] towns; }
    static Atlas atlas; bool wholeRealm; string chartOf; Texture2D chart; static Texture2D arrow; static GUIStyle mapName;

    void SystemPage(Rect b)
    {
        var game = LuminarGame.Current;
        float y = b.y;
        if (GUI.Button(new Rect(b.x, y, 300, 56), "Save now", button)) { if (game != null) { game.Save(); note = "Saved."; } else note = "No save here (no LuminarGame in this scene)."; }
        if (GUI.Button(new Rect(b.x + 320, y, 300, 56), "Load the last save", button)) { if (game != null && game.HasSave) { Close(); game.LoadSaved(); } else note = "No save yet."; }
        y += 90;
        GUI.Label(new Rect(b.x, y, 600, 40), "Settings", head); y += 48;
        float sens = MouseSensitivity;
        GUI.Label(new Rect(b.x, y, 360, 36), $"Mouse sensitivity  {sens:0.00}", label);
        float nsens = GUI.HorizontalSlider(new Rect(b.x + 380, y + 12, 400, 30), sens, 0.25f, 3f);
        if (!Mathf.Approximately(nsens, sens)) PlayerPrefs.SetFloat("luminar.mouse", nsens);
        y += 50;
        bool inv = GUI.Toggle(new Rect(b.x, y - 2, 400, 42), InvertY, InvertY ? "Camera up and down: turned over" : "Camera up and down: as usual", button);
        if (inv != InvertY) PlayerPrefs.SetInt("luminar.invertY", inv ? 1 : 0);
        GUI.Label(new Rect(b.x + 440, y, 110, 36), $"Music  {LuminarSounds.Music * 100f:0}", label); float mu = GUI.HorizontalSlider(new Rect(b.x + 570, y + 12, 170, 30), LuminarSounds.Music, 0f, 1f); if (!Mathf.Approximately(mu, LuminarSounds.Music)) LuminarSounds.Music = mu;
        GUI.Label(new Rect(b.x + 770, y, 120, 36), $"Sounds  {LuminarSounds.Effects * 100f:0}", label); float ef = GUI.HorizontalSlider(new Rect(b.x + 900, y + 12, 170, 30), LuminarSounds.Effects, 0f, 1f); if (!Mathf.Approximately(ef, LuminarSounds.Effects)) LuminarSounds.Effects = ef;
        y += 50;
        GUI.Label(new Rect(b.x, y + 4, 360, 36), "How hard the demons fight", label);
        for (int i = 0; i < LuminarDemonRules.Levels.Length; i++) { bool on = LuminarClaw.Hard == i; if (GUI.Toggle(new Rect(b.x + 380 + i * 170, y, 160, 40), on, LuminarDemonRules.Levels[i].name, button) && !on) { LuminarClaw.Hard = i; note = "Their health changes the next time you go in."; } }
        y += 52;
        GUI.Label(new Rect(b.x, y + 4, 370, 36), "How much is drawn (F8)", label);
        for (int i = -1; i < LuminarSmoothness.Levels.Length; i++) { bool on = LuminarSmoothness.Choice == i; if (GUI.Toggle(new Rect(b.x + 380 + (i + 1) * 170, y, 160, 40), on, LuminarSmoothness.ChoiceName(i), button) && !on) { LuminarSmoothness.Choice = i; note = i < 0 ? "Auto: draws as much as your computer keeps up with." : "Drawing: " + LuminarSmoothness.ChoiceName(i) + "."; } }
        y += 56;
        GUI.Label(new Rect(b.x, y + 4, 370, 36), "Quest compass", label);
        for (int i = 0; i < LuminarQuestGuide.Ways.Length; i++) { bool on = LuminarQuestGuide.Way == i; if (GUI.Toggle(new Rect(b.x + 380 + i * 170, y, 160, 40), on, LuminarQuestGuide.Ways[i], button) && !on) { LuminarQuestGuide.Way = i; note = i == 0 ? "The compass, and a mark over the place itself." : i == 1 ? "The compass at the top only." : "Nothing: find your own way."; } }
        y += 56;
        GUI.Label(new Rect(b.x, y + 4, 370, 36), "Size of the words", label);
        for (int i = 0; i < GUI.Sizes.Length; i++) { bool on = GUI.Size == i; if (GUI.Toggle(new Rect(b.x + 380 + i * 170, y, 160, 40), on, GUI.Sizes[i], button) && !on) GUI.Size = i; }
        y += 50;
        string[] keys = GUI.UsingPad ? Pad : new[] {
            "W A S D move  ·  mouse look  ·  V sprint  ·  Space jump  ·  Ctrl crouch (sprinting: slide)  ·  C / Alt roll",
            "J or click strike  ·  K or right-click guard (just as a blow lands: parry)  ·  R or middle mouse: focus on a foe",
            "E use, talk, pick up, set down  ·  holding something: strike throws it  ·  Q drink a draught",
            "Z sit (again: lie down)  ·  Tab the quest's words (in a dungeon: the map)  ·  F5 save, F9 load  ·  I this menu",
            "Climb by walking into a ledge  ·  jump at a high one to hang (W pull up, A / D along, S let go)",
            "With the Shepherd's Staff: sprint and jump to vault  ·  in deep water: Space / Ctrl to dive and rise" };
        foreach (var k in keys) { GUI.Label(new Rect(b.x, y, b.width, 32), k, label); y += 33; }
    }
    static readonly string[] Pad = {
            "Left stick move  ·  right stick look  ·  L3 sprint  ·  A jump  ·  B roll",
            "X strike  ·  LB guard (just as a blow lands: parry)  ·  LT focus on a foe  ·  RB drink a draught",
            "Y use, talk, pick up, set down  ·  d-pad down: your companion's command, up: ride it",
            "Climb by walking into a ledge  ·  jump at a high one to hang  ·  Start: this menu" };
}
