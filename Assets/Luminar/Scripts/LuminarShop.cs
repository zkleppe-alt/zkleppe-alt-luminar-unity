using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// A shop, a smithy, or an inn's counter (the browser's services.js: openShop and openInn, with KLK's rules and prices).
// Speak to the keeper and the window opens over the game: the wares, each with its price (click Buy; gear you own can be
// put on from here too). An inn also makes up a bed: sleep until Dawn, Morning or Evening, rise whole, and the game saves.
//  - kind "inn": the innkeeper: a bed, draughts and bread.
//  - kind "store": a general store (the capital's Market Hall, the Mistmarket, the Woodcutter's Trade): draughts, greater
//    draughts, elixirs, bread, and plain leather and a short sword.
//  - kind "smith": a forge (Ironhold's Great Forge, Ashfield's Emberforge): swords, the war hammer, leather, mail; plate and
//    the greatsword once Crystalpeak is free (sold "smith:late").
public sealed class LuminarShop : MonoBehaviour
{
    public string kind = "store";
    public string title = "The Market Hall";
    public string keeper = "A merchant";
    [TextArea] public string[] greet = { "Wares from every corner of the realm!" };
    public string lateFlag = "chapel:5";

    public static bool IsOpen => open != null;
    static LuminarShop open;
    LuminarInteractor actor; LuminarKnight knight;
    string note = ""; Vector2 scroll; CursorLockMode cursorBefore;
    static readonly Color Panel = new Color(0.08f, 0.07f, 0.06f, 0.97f), Ink = new Color(0.93f, 0.89f, 0.80f), Dim = new Color(0.62f, 0.58f, 0.50f),
                          Gold = new Color(0.86f, 0.68f, 0.30f), Box = new Color(0.16f, 0.14f, 0.12f, 1f);
    static Texture2D white; GUIStyle titleS, label, small, head, button;

    List<LuminarGear.Item> Wares()
    {
        var l = new List<LuminarGear.Item>();
        bool late = LuminarStory.Flags.Contains(lateFlag);
        foreach (var it in LuminarGear.Items)
        {
            if (string.IsNullOrEmpty(it.sold)) continue;
            foreach (var s in it.sold.Split(','))
                if (s == kind || (s == kind + ":late" && late)) { l.Add(it); break; }
        }
        return l;
    }

    public void Open(LuminarInteractor who)
    {
        actor = who; knight = who != null ? who.GetComponent<LuminarKnight>() : null;
        if (knight == null) return;
        open = this; note = ""; scroll = Vector2.zero;
        actor.ExternalLock = true;
        cursorBefore = Cursor.lockState; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }

    void Close()
    {
        if (open != this) return;
        open = null;
        if (actor != null) actor.ExternalLock = false;
        Cursor.lockState = cursorBefore == CursorLockMode.Locked ? CursorLockMode.Locked : CursorLockMode.None;
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }

    void Update()
    {
        if (open != this) return;
        var kb = Keyboard.current; var pad = Gamepad.current;
        if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) Close();
    }

    void Buy(LuminarGear.Item it)
    {
        if (it.kind == "gear" && LuminarGear.Owns(it.id)) { note = $"You already own the {it.name}."; return; }
        if (knight.gold < it.price) { note = $"Not enough gold for the {it.name} ({it.price}, and you have {knight.gold})."; return; }
        knight.gold -= it.price;
        if (it.kind == "gear") { LuminarGear.Give(it.id); LuminarProgress.Recalc(knight); note = LuminarGear.Wearing(it.id) ? $"Bought the {it.name}, and put it on." : $"Bought the {it.name}. Put it on from here or the Gear page."; }
        else if (it.id == "potion") { knight.potions++; note = $"Bought a {it.name}. You carry {knight.potions}."; }
        else if (it.id == "arrow") { LuminarGear.Add("arrow", 12); note = $"A sheaf of twelve. You carry {LuminarGear.Count("arrow")}."; }
        else { LuminarGear.Add(it.id); note = $"Bought: {it.name}. You carry {LuminarGear.Count(it.id)}."; }
    }

    void Pour(LuminarMug.Drink d)
    {
        if (knight.gold < d.price) { note = $"Not enough gold for the {d.name.ToLower()}. The water's free."; return; }
        knight.gold -= d.price; var k = knight; Close(); LuminarMug.Of(k).Take(d);
    }

    void Rest(float fraction, string phrase)
    {
        var clock = LuminarVillageClock.Main;
        if (clock != null) { if (fraction <= clock.Fraction) clock.day++; clock.dayFraction = fraction; }
        knight.Health.RestoreFull();
        note = phrase + " Fully rested; saved.";
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }

    void Styles()
    {
        if (titleS != null) return;
        if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
        titleS = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold }; titleS.normal.textColor = Gold;
        head = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold }; head.normal.textColor = Gold;
        label = new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true, richText = true }; label.normal.textColor = Ink;
        small = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, richText = true }; small.normal.textColor = Dim;
        button = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true };
    }
    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }

    void OnGUI()
    {
        if (open != this || knight == null) return;
        Styles();
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));
        Fill(new Rect(0, 0, 1920, 1080), new Color(0, 0, 0, 0.5f));
        Rect p = new Rect(260, 80, 1400, 920);
        Fill(p, Panel); Fill(new Rect(p.x, p.y, p.width, 4), Gold);
        GUI.Label(new Rect(p.x + 30, p.y + 18, 900, 50), title, titleS);
        GUI.Label(new Rect(p.x + 960, p.y + 28, 420, 40), $"Gold {knight.gold}     Health {knight.Health.HP} / {knight.Health.maxHP}", label);
        GUI.Label(new Rect(p.x + 30, p.y + 72, p.width - 60, 34), $"{keeper}: “{(greet != null && greet.Length > 0 ? greet[0] : "")}”", small);
        float y = p.y + 116;
        if (kind == "inn")
        {
            GUI.Label(new Rect(p.x + 30, y, 600, 36), "A bed for the night (free to a knight of the realm)", head); y += 40;
            var opts = new (string, float, string)[] { ("Sleep until dawn (6:00)", 6f / 24f, "You rise with the first light."), ("Sleep until morning (7:00)", 7f / 24f, "You rest until morning."), ("Sleep until evening (20:30)", 20.5f / 24f, "You sleep the day away and rise at dusk.") };
            for (int i = 0; i < opts.Length; i++)
                if (GUI.Button(new Rect(p.x + 30 + i * 450, y, 430, 48), opts[i].Item1, button)) Rest(opts[i].Item2, opts[i].Item3);
            y += 66;
        }
        if (kind == "inn")   // over the bar: he takes the mug with him
        {
            GUI.Label(new Rect(p.x + 30, y, 900, 36), "A drink at the bar (take it to a table: sit, and sip)", head); y += 40; var bar = LuminarMug.Bar;
            for (int i = 0; i < bar.Length; i++) if (GUI.Button(new Rect(p.x + 30 + i * 338, y, 322, 48), bar[i].name + (bar[i].price > 0 ? $"  ({bar[i].price} gold)" : "  (free)"), button)) Pour(bar[i]);
            y += 66;
        }
        GUI.Label(new Rect(p.x + 30, y, 600, 36), kind == "smith" ? "Arms and armour" : kind == "inn" ? "From the kitchen and the cellar" : "Wares", head); y += 40;
        var wares = Wares();
        Rect view = new Rect(p.x + 30, y, p.width - 60, p.yMax - y - 120);
        scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, view.width - 24, wares.Count * 84));
        for (int i = 0; i < wares.Count; i++)
        {
            var it = wares[i]; float ry = i * 84;
            Fill(new Rect(0, ry, view.width - 24, 76), Box);
            bool owned = it.kind == "gear" && LuminarGear.Owns(it.id), worn = owned && LuminarGear.Wearing(it.id);
            string carry = it.id == "potion" ? $" · you carry {knight.potions}" : it.kind != "gear" && LuminarGear.Count(it.id) > 0 ? $" · you carry {LuminarGear.Count(it.id)}" : "";
            string slot = it.kind == "gear" ? LuminarGear.SlotName(it.slot) + " · " : "";
            GUI.Label(new Rect(16, ry + 6, 760, 36), $"{it.name}   <color=#DDAA4C>{it.price} gold</color>", head);
            GUI.Label(new Rect(16, ry + 42, 900, 32), slot + it.note + carry, small);
            if (worn) GUI.Label(new Rect(view.width - 260, ry + 20, 220, 40), "worn", label);
            else if (owned) { if (GUI.Button(new Rect(view.width - 260, ry + 14, 220, 48), "Put it on", button)) { LuminarGear.Wear(it.id); LuminarProgress.Recalc(knight); note = $"You put on the {it.name}."; } }
            else if (GUI.Button(new Rect(view.width - 260, ry + 14, 220, 48), "Buy", button)) Buy(it);
        }
        GUI.EndScrollView();
        if (!string.IsNullOrEmpty(note)) GUI.Label(new Rect(p.x + 30, p.yMax - 96, p.width - 320, 40), note, label);
        GUI.Label(new Rect(p.x + 30, p.yMax - 40, p.width - 60, 30), "Esc / B to leave  ·  your attack " + knight.attack + ", defence " + knight.defense, small);
        if (GUI.Button(new Rect(p.xMax - 250, p.yMax - 76, 220, 50), "Leave", button)) Close();
        GUI.matrix = keep;
    }
}
