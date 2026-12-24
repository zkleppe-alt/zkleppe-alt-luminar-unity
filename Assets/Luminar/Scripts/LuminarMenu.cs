using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The knight's menu (the browser's ☰ menu, engine/menu.js): Character · Gear · Items · Skills · Quests · Map · System.
// I (gamepad: Start) opens and closes it (Esc closes it too: in the Unity editor Esc also lets go of the Game view); the game waits while it's open. Tabs: click, 1–7, the arrow keys, or LB / RB
// on a gamepad (B closes). Drawn with Unity's immediate GUI at a 1920 x 1080 reference size.
public sealed class LuminarMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    public static float MouseSensitivity => PlayerPrefs.GetFloat("luminar.mouse", 1f);
    public static bool InvertY => PlayerPrefs.GetInt("luminar.invertY", 0) == 1;

    static readonly string[] Tabs = { "Character", "Gear", "Items", "Skills", "Quests", "Map", "System" };
    int tab;
    string note = "", selected;
    Vector2 scrollJournal, scrollQuests;
    LuminarKnight knight;
    CursorLockMode cursorBefore;

    // the look: dark panel, gold and parchment
    static readonly Color Panel = new Color(0.08f, 0.07f, 0.06f, 0.96f), Ink = new Color(0.93f, 0.89f, 0.80f),
                          Dim = new Color(0.62f, 0.58f, 0.50f), Gold = new Color(0.86f, 0.68f, 0.30f), Box = new Color(0.16f, 0.14f, 0.12f, 1f);
    GUIStyle title, label, small, head, button, tabOn, tabOff;
    static Texture2D white;

    void Awake() => knight = GetComponent<LuminarKnight>();
    void OnDisable() { if (IsOpen) Close(); }

    void Update()
    {
        var kb = Keyboard.current; var pad = Gamepad.current;
        bool toggle = (kb != null && kb.iKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame) || (IsOpen && kb != null && kb.escapeKey.wasPressedThisFrame);
        if (toggle) { if (IsOpen) Close(); else Open(); }
        if (!IsOpen) return;
        int step = 0;
        if (kb != null) { if (kb.rightArrowKey.wasPressedThisFrame) step = 1; if (kb.leftArrowKey.wasPressedThisFrame) step = -1; }
        if (pad != null) { if (pad.rightShoulder.wasPressedThisFrame) step = 1; if (pad.leftShoulder.wasPressedThisFrame) step = -1; if (pad.buttonEast.wasPressedThisFrame) Close(); }
        if (step != 0) { tab = (tab + step + Tabs.Length) % Tabs.Length; note = ""; }
        if (kb != null) for (int i = 0; i < Tabs.Length; i++) if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { tab = i; note = ""; }
    }

    void Open()
    {
        IsOpen = true; note = "";
        cursorBefore = Cursor.lockState;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        Time.timeScale = 0f;
        if (knight != null && LuminarSkills.Points(knight) > 0) tab = System.Array.IndexOf(Tabs, "Skills");
    }

    void Close()
    {
        IsOpen = false;
        Time.timeScale = 1f;
        Cursor.lockState = cursorBefore == CursorLockMode.Locked ? CursorLockMode.Locked : CursorLockMode.None;
    }

    // ---------- drawing ----------

    void Styles()
    {
        if (title != null) return;
        white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply();
        title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold }; title.normal.textColor = Gold;
        head = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold }; head.normal.textColor = Gold;
        label = new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true, richText = true }; label.normal.textColor = Ink;
        small = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, richText = true }; small.normal.textColor = Dim;
        button = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true };
        tabOn = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold }; tabOn.normal.textColor = Gold;
        tabOff = new GUIStyle(GUI.skin.button) { fontSize = 22 };
    }

    static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = old; }

    void OnGUI()
    {
        if (!IsOpen || knight == null) return;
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
        GUI.Label(new Rect(p.x + 960, p.y + 28, 710, 40),
            $"Health {hp.HP} / {hp.maxHP}     Gold {knight.gold}     Skill points <color=#DDAA4C>{LuminarSkills.Points(knight)}</color>", label);
        // the tabs
        float tw = (p.width - 60) / Tabs.Length;
        for (int i = 0; i < Tabs.Length; i++)
        {
            string name = Tabs[i] + (Tabs[i] == "Skills" && LuminarSkills.Points(knight) > 0 ? " ★" : "");
            if (GUI.Button(new Rect(p.x + 30 + i * tw, p.y + 80, tw - 8, 46), $"{i + 1}  {name}", i == tab ? tabOn : tabOff)) { tab = i; note = ""; }
        }
        Rect body = new Rect(p.x + 30, p.y + 146, p.width - 60, p.height - 216);
        switch (Tabs[tab])
        {
            case "Character": Character(body); break;
            case "Gear": Gear(body); break;
            case "Items": Items(body); break;
            case "Skills": Skills(body); break;
            case "Quests": Quests(body); break;
            case "Map": Map(body); break;
            default: SystemPage(body); break;
        }
        if (!string.IsNullOrEmpty(note)) GUI.Label(new Rect(p.x + 30, p.yMax - 66, p.width - 360, 40), note, label);
        GUI.Label(new Rect(p.x + 30, p.yMax - 34, p.width - 60, 30), "I / Start to close  ·  1–7, ← →, LB / RB for the tabs", small);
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
        float crit = (0.06f + LuminarSkills.Sum(x => x.crit)) * 100f, reduce = Mathf.Min(0.6f, LuminarSkills.Sum(x => x.dmgReduce)) * 100f;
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

    void Gear(Rect b)
    {
        bool blade = LuminarStory.Flags.Contains("gear:aiden-blade"), gsword = LuminarStory.Flags.Contains("gear:gideon-sword");
        var rows = new List<(string, string, string)> {
            gsword ? ("Sword", "Gideon's Sword", "+12 attack. Plain steel, a ram's horn on the pommel. Swing it when you're sent, and not before.")
                : ("Sword", blade ? "General Aiden's blade" : "Rusty old sword", blade ? "+6 attack. His own sword, kept bright all those years." : "It has seen better days."),
            LuminarStory.Flags.Contains("gear:ruth-shield") ? ("Shield", "The Captain's Buckler", "+7 defence, +12 health. Ruth's, oak under iron, the cross worn where her arm rested. Guard (K / LB); a guard just as a blow lands is a parry.")
                : ("Shield", "The knight's shield", "Blue, with the gold cross. Guard (K / LB); a guard just as a blow lands is a parry."),
            LuminarStory.Flags.Contains("gear:michael-armour") ? ("Armour", "Michael's Armour", "+14 defence, +20 health. Gate-plate over Miriam's breastplate, a gold trumpet over the heart: wear it lighter than he did.")
                : LuminarStory.Flags.Contains("gear:miriam-armour") ? ("Armour", "Miriam's Breastplate", "+8 defence, +8 health. Forged by the General of Ironhold; given, not earned.")
                : ("Armour", "Knight's plate over mail", "The cape, the plume, the crosses front and back."),
            LuminarStory.Flags.Contains("gear:deborah-helm") ? ("Head", "Deborah's Helm", "+5 defence, +10 health. A lamp worked into the brow: look inward first.")
                : ("Head", "The knight's helm", "Plumed, and dented once or twice."),
            LuminarStory.Flags.Contains("gear:caleb-gauntlets") ? ("Hands", "Caleb's Gauntlets", "+4 attack, +4 defence. Worn bright from twenty years of ledgers; given back to hold people.")
                : ("Hands", "Mailed gloves", "Plain, and cold in the mornings."),
            LuminarStory.Flags.Contains("gear:josiah-cloak") ? ("Cloak", "Josiah's Cloak", "+6 defence, +12 health. Caravan wool over your plate; a little bronze mirror at the clasp.")
                : ("Cloak", "The knight's cape", "Blue, with the gold cross."),
            LuminarStory.Flags.Contains("gear:samuel-bow") ? ("Bow", "Samuel's Bow", "+5 attack, +10 health. Yew, unstrung, a lamp carved at the grip: the enemy is real; keep your distance, and never admire its shape.")
                : ("Bow", "— none —", ""),
            LuminarStory.Flags.Contains("gear:lydia-ring") ? ("Ring", "Lydia's Ring", "+3 attack, +4 defence, +15 health. Plain gold, a coil of rope cut round it: pardoned in full, nothing owing.")
                : ("Ring", "— none —", ""),
        };
        string[,] tools = { { "staff", "The Shepherd's Staff", "General Aiden's crook. Sprint and jump to vault the chasms." },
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
        float y = b.y;
        foreach (var (slot, what, about) in rows)
        {
            Fill(new Rect(b.x, y, b.width, 78), Box);
            GUI.Label(new Rect(b.x + 16, y + 8, 160, 40), slot, small);
            GUI.Label(new Rect(b.x + 180, y + 6, 600, 40), what, head);
            GUI.Label(new Rect(b.x + 180, y + 42, b.width - 200, 34), about, small);
            y += 88;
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

    void Skills(Rect b)
    {
        var tree = LuminarSkills.Tree;
        int pts = LuminarSkills.Points(knight);
        GUI.Label(new Rect(b.x, b.y, 1100, 34), $"<color=#DDAA4C>{pts}</color> skill point{(pts == 1 ? "" : "s")} to spend  ·  {LuminarSkills.Spent} spent  ·  one point every level; learn each way in order", label);
        int rc = LuminarSkills.RespecCost(knight);
        if (GUI.Button(new Rect(b.xMax - 300, b.y - 6, 300, 44), $"Give them all back ({(rc > 0 ? rc + " gold" : "free")})", button)) note = LuminarSkills.Respec(knight);
        if (tree.Length == 0) { GUI.Label(new Rect(b.x, b.y + 50, b.width, 40), "(No skills found: Resources/Story/skills.json is missing.)", label); return; }
        float colW = (b.width - 2 * 20) / tree.Length, top = b.y + 50, nodeH = 40, gap = 6;
        LuminarSkills.Node sel = null;
        for (int c = 0; c < tree.Length; c++)
        {
            var br = tree[c];
            ColorUtility.TryParseHtmlString(br.color, out Color bc);
            float x = b.x + c * (colW + 20);
            int got = 0; foreach (var n in br.nodes) if (LuminarSkills.Has(n.id)) got++;
            var hs = new GUIStyle(head); hs.normal.textColor = bc;
            GUI.Label(new Rect(x, top, colW, 34), $"{br.name}  {got}/{br.nodes.Length}", hs);
            GUI.Label(new Rect(x, top + 32, colW, 30), br.style, small);
            for (int i = 0; i < br.nodes.Length; i++)
            {
                var n = br.nodes[i];
                bool has = LuminarSkills.Has(n.id), can = LuminarSkills.CanLearn(n, knight);
                Rect r = new Rect(x, top + 70 + i * (nodeH + gap), colW, nodeH);
                Fill(r, has ? new Color(bc.r * 0.55f, bc.g * 0.55f, bc.b * 0.55f, 1f) : can ? new Color(0.24f, 0.21f, 0.16f) : new Color(0.12f, 0.11f, 0.10f));
                if (n.id == selected) Fill(new Rect(r.x, r.y, 5, r.height), Gold);
                var ls = new GUIStyle(label) { fontSize = 19 };
                ls.normal.textColor = has ? Color.white : can ? Ink : Dim;
                GUI.Label(new Rect(r.x + 14, r.y + 6, r.width - 90, r.height), (has ? "✓ " : "") + n.name, ls);
                GUI.Label(new Rect(r.xMax - 70, r.y + 6, 64, r.height), $"{n.cost}★", ls);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) selected = n.id;
                if (n.id == selected) sel = n;
            }
        }
        // the one chosen: what it does, and learn it
        Rect d = new Rect(b.x, b.yMax - 110, b.width, 104);
        Fill(d, Box);
        if (sel == null) { GUI.Label(new Rect(d.x + 16, d.y + 30, d.width - 32, 40), "Choose a skill to read it.", small); return; }
        GUI.Label(new Rect(d.x + 16, d.y + 8, 900, 40), sel.name, head);
        string later = LuminarSkills.NotYet(sel);
        GUI.Label(new Rect(d.x + 16, d.y + 44, d.width - 420, 56), sel.desc + (later != null ? $"  <color=#9C9480>({later})</color>" : ""), label);
        var prev = LuminarSkills.Previous(sel);
        string why = LuminarSkills.Has(sel.id) ? "Learned" : prev != null && !LuminarSkills.Has(prev.id) ? $"Needs {prev.name} first" : pts < sel.cost ? $"Needs {sel.cost}★ (you have {pts})" : $"Learn  ({sel.cost}★)";
        GUI.enabled = LuminarSkills.CanLearn(sel, knight);
        if (GUI.Button(new Rect(d.xMax - 380, d.y + 24, 360, 56), why, button) && LuminarSkills.Learn(sel, knight)) note = $"Learned {sel.name}.";
        GUI.enabled = true;
    }

    void Quests(Rect b)
    {
        float half = (b.width - 30) / 2f;
        Rect left = new Rect(b.x, b.y, half, b.height), right = new Rect(b.x + half + 30, b.y, half, b.height);
        // left: the story, the errands, today's chores
        var lines = new List<(string, GUIStyle)>();
        lines.Add(("The story", head));
        foreach (var qs in LuminarStory.Quests)
        {
            var d = LuminarStory.Def(qs.id); if (d == null) continue;
            if (qs.done) lines.Add(($"✓ Chapter {d.chapter}: {d.title}", small));
            else
            {
                lines.Add(($"Chapter {d.chapter}: {d.title}", label));
                var st = qs.step < d.steps.Length ? d.steps[qs.step] : null;
                if (st != null) lines.Add(("    " + st.text, small));
            }
        }
        lines.Add(("", small));
        lines.Add(("Errands", head));
        bool anyErrand = false;
        foreach (var q in LuminarStory.Story.sideQuests ?? new LuminarStory.SideQuest[0])
        {
            if (!LuminarErrands.Asked(q.id) && !LuminarErrands.Found(q.id)) continue;
            anyErrand = true;
            string state = LuminarErrands.Done(q.id) ? "✓ " : LuminarErrands.Found(q.id) ? "Found: go back to them. " : "";
            lines.Add(($"{state}{q.giver}: {LuminarErrands.Short(q)}", LuminarErrands.Done(q.id) ? small : label));
        }
        if (!anyErrand) lines.Add(("None yet. The folk of a village may ask a knight's help.", small));
        lines.Add(("", small));
        lines.Add(("Today's chores", head));
        var chores = FindObjectsByType<LuminarChore>(FindObjectsSortMode.None);
        if (chores.Length == 0) lines.Add(("None here.", small));
        foreach (var c in chores) lines.Add(($"{(c.DoneToday ? "✓ " : "")}{c.owner}: {c.title}", c.DoneToday ? small : label));
        float h = 0; foreach (var l in lines) h += l.Item2 == head ? 40 : 34;
        scrollQuests = GUI.BeginScrollView(left, scrollQuests, new Rect(0, 0, left.width - 24, h));
        float y = 0;
        foreach (var (text, style) in lines) { float lh = style == head ? 40 : 34; GUI.Label(new Rect(0, y, left.width - 30, lh), text, style); y += lh; }
        GUI.EndScrollView();
        // right: the journal, newest first
        GUI.Label(new Rect(right.x, right.y, right.width, 40), "The journal", head);
        var entries = LuminarJournal.Entries;
        float jh = 0; for (int i = 0; i < entries.Count; i++) jh += Height(entries[i].text, right.width - 30) + 34;
        Rect view = new Rect(right.x, right.y + 44, right.width, right.height - 44);
        scrollJournal = GUI.BeginScrollView(view, scrollJournal, new Rect(0, 0, view.width - 24, Mathf.Max(jh, 10)));
        y = 0;
        if (entries.Count == 0) GUI.Label(new Rect(0, 0, view.width - 30, 40), "Empty, so far.", small);
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            var e = entries[i];
            GUI.Label(new Rect(0, y, view.width - 30, 30), e.place, small); y += 28;
            float th = Height(e.text, view.width - 30);
            GUI.Label(new Rect(0, y, view.width - 30, th), e.text, label); y += th + 6;
        }
        GUI.EndScrollView();
    }

    float Height(string text, float width) => label.CalcHeight(new GUIContent(text), width);

    void Map(Rect b)
    {
        if (LuminarDungeonMap.Current != null) { LuminarDungeonMap.Current.Draw(b); return; }
        // out in the world: the places you can go (villages and landmarks), and you
        var places = FindObjectsByType<LuminarPlace>(FindObjectsSortMode.None);
        if (places.Length == 0) { GUI.Label(b, "No map of here.", label); return; }
        Fill(b, Box);
        float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
        foreach (var pl in places) { var q = pl.transform.position; minX = Mathf.Min(minX, q.x); maxX = Mathf.Max(maxX, q.x); minZ = Mathf.Min(minZ, q.z); maxZ = Mathf.Max(maxZ, q.z); }
        Vector3 me = knight.transform.position;
        minX = Mathf.Min(minX, me.x); maxX = Mathf.Max(maxX, me.x); minZ = Mathf.Min(minZ, me.z); maxZ = Mathf.Max(maxZ, me.z);
        float pad = 60f, s = Mathf.Min((b.width - 2 * pad) / Mathf.Max(1f, maxX - minX), (b.height - 2 * pad) / Mathf.Max(1f, maxZ - minZ));
        Vector2 P(Vector3 w) => new Vector2(b.x + pad + (w.x - minX) * s, b.y + pad + (maxZ - w.z) * s);
        var seen = new HashSet<string>();
        foreach (var pl in places)
        {
            if (string.IsNullOrEmpty(pl.placeName) || !seen.Add(pl.placeName)) continue;
            Vector2 at = P(pl.transform.position);
            Fill(new Rect(at.x - 5, at.y - 5, 10, 10), Gold);
            GUI.Label(new Rect(at.x + 8, at.y - 14, 260, 30), pl.placeName, small);
        }
        Vector2 k = P(me);
        Fill(new Rect(k.x - 7, k.y - 7, 14, 14), new Color(0.35f, 0.6f, 1f));
        GUI.Label(new Rect(b.x + 16, b.yMax - 36, b.width, 30), "Blue: you.  Gold: villages and landmarks.  (In a dungeon this page shows its map; Tab there too.)", small);
    }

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
        bool inv = GUI.Toggle(new Rect(b.x, y, 400, 36), InvertY, "  Invert the camera's up and down", label);
        if (inv != InvertY) PlayerPrefs.SetInt("luminar.invertY", inv ? 1 : 0);
        y += 64;
        GUI.Label(new Rect(b.x, y, 600, 40), "Controls", head); y += 46;
        string[] keys = {
            "W A S D move  ·  mouse look  ·  V sprint  ·  Space jump  ·  Ctrl crouch (sprinting: slide)  ·  C / Alt roll",
            "J or click strike  ·  K or right-click guard (just as a blow lands: parry)  ·  R or middle mouse: focus on a foe",
            "E use, talk, pick up, set down  ·  holding something: strike throws it  ·  Q drink a draught",
            "Z sit (again: lie down)  ·  Tab the dungeon map  ·  F5 save, F9 load  ·  I this menu",
            "Climb by walking into a ledge  ·  jump at a high one to hang (W pull up, A / D along, S let go)",
            "With the Shepherd's Staff: sprint and jump to vault  ·  in deep water: Space / Ctrl to dive and rise" };
        foreach (var k in keys) { GUI.Label(new Rect(b.x, y, b.width, 34), k, label); y += 38; }
    }
}
