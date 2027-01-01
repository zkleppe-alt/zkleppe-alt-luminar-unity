using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using R = LuminarTourneyRules;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The Grand Tournament at Stormgate: the joust, the sword and the melee over three days, then the final before the King. The rules
// (the field, the table, how strong each rival is) are LuminarTourneyRules, the same as the phone's Web/tourney. The Lord Steward
// (this component, on his use point) keeps the table; the matches are fought by LuminarJoust, LuminarDuel and LuminarMelee (Enter),
// which hand back the result. A tournament half-ridden is kept in the save. This object stands at the ring's middle: that's
// where the cup is given.
public sealed class LuminarTourney : MonoBehaviour, ILuminarTalk
{
    public LuminarJoust joust; public LuminarDuel duel; public LuminarMelee melee; public LuminarRig myRig, champRig; public Transform knightReturn;
    enum Page { Off, Table, Prize } Page page; R.Run run; string news = ""; bool sure; Vector2 scroll; float since; LuminarKnight knight; LuminarOrbit orbit; LuminarDuelist me, champ; GameObject cup; readonly List<Renderer> hidden = new List<Renderer>(); readonly System.Random rnd = new System.Random(); readonly List<string> won = new List<string>();
    public static bool Running { get; private set; }
    static HashSet<string> F => LuminarStory.Flags; double Next() => rnd.NextDouble();
    public static bool HasCup(int c) => F.Contains("tourney:cup:" + R.Cups[c].id); static bool Has(int c, int i) => F.Contains($"tourney:star:{c}:{i}"); static int Stars() { int n = 0; for (int c = 0; c < R.Cups.Length; c++) for (int i = 0; i < 3; i++) if (Has(c, i)) n++; return n; }
    void Keep() { LuminarStory.ClearFlags("tourney:now="); if (run != null) LuminarStory.SetFlag("tourney:now=" + run.Pack()); if (LuminarGame.Current != null) LuminarGame.Current.Save(); }
    static int Chosen(string what, int many) { foreach (var f in F) if (f.StartsWith(what + "=") && int.TryParse(f.Substring(what.Length + 1), out int i) && i >= 0 && i < many) return i; return 0; }
    static string Name(int i) => i == 0 ? "You" : R.Rivals[i - 1].name; static LuminarDuelRules.Crest Crest(string id) { foreach (var c in LuminarDuelRules.Crests) if (c.id == id) return c; return null; }

    void Start() { if (myRig == null || champRig == null || joust == null || duel == null || melee == null) { Debug.LogWarning("[Luminar] The tournament is missing its lists: rebuild menu 31."); enabled = false; return; } LuminarSuit.Dress(myRig, null); LuminarSuit.Dress(champRig, "champion"); me = new LuminarDuelist(myRig, transform, Color.white); champ = new LuminarDuelist(champRig, transform, Color.white); me.Show(false); champ.Show(false); }

    // ---------- the Lord Steward ----------
    public void Talk(LuminarInteractor actor)
    {
        if (page != Page.Off || me == null || LuminarJoust.Running || LuminarDuel.Running || LuminarMelee.Running) return; knight = actor != null ? actor.GetComponent<LuminarKnight>() : LuminarKnight.Main; if (knight == null) return;
        run = null; foreach (var f in F) if (f.StartsWith("tourney:now=")) run = R.Run.Unpack(f.Substring(12)); bool on = run != null && !run.done;
        actor.Say("The Lord Steward", on ? new[] { $"There you are. {R.Cups[run.cup].name}, and it's {(run.day == 3 ? "the final" : "day " + new[] { "one", "two", "three" }[run.day])}. The trumpets are waiting on you." }
            : HasCup(2) ? new[] { "The King's own champion. His Majesty asks after you, you know. Will you defend it?" } : new[] { "Eight knights, four days. The joust, the sword, the melee; and then the best two before the King.", "It isn't enough to be good at one thing. Bring your lance, your sword, and your friends." }, Open);
    }
    void Lock(bool on) { Running = on; if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = on; Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = on; }
    void Open() { sure = false; scroll = Vector2.zero; if (run != null && run.done) run = null; page = Page.Table; Lock(true); }
    void Leave() { page = Page.Off; news = ""; Lock(false); }
    void Fight(string kind)
    {
        int i = run.opp - 1, c = run.cup; page = Page.Off; news = ""; Running = false;
        if (kind == "joust") joust.Enter(knight, R.Jouster(i, c), Done); else if (kind == "duel") duel.Enter(knight, R.Swordsman(i, c), Done); else melee.Enter(knight, R.Company(i, c), Done);
    }
    void Done(bool win, bool extra)
    {
        bool final = run.day == 3; int day = run.day, was = Stars(), got = run.Settle(win, extra, Next); string foe = R.Rivals[lastOpp - 1].name;
        news = final ? "" : win ? $"You beat {foe}{(day == 2 ? "'s company" : "")}: {got} points{(got == 4 ? ", with one for style" : "")}." : $"{foe}{(day == 2 ? "'s company" : "")} had the better of you: {got} {(got == 1 ? "point, for a good showing" : "points")}."; duel.Sound(win ? "win" : "lose", 0.75f); won.Clear();
        if (run.done)
        {
            for (int s = 0; s < 3; s++) if (run.Star(s)) { if (!Has(run.cup, s)) won.Add("New star: " + R.Stars[s]); LuminarStory.SetFlag($"tourney:star:{run.cup}:{s}"); }
            if (run.place == 1) { var c = R.Cups[run.cup]; bool first = !HasCup(run.cup); LuminarStory.SetFlag("tourney:cup:" + c.id); int gold = first ? c.gold : c.gold / 3, xp = first ? c.xp : c.xp / 3; LuminarProgress.AddGold(knight, gold); LuminarProgress.GainXp(knight, xp); won.Insert(0, $"+{gold} gold, +{xp} XP"); if (first) { won.Add($"{c.name} is yours to keep, for your house"); LuminarJournal.Write("tourney:" + c.id, "Stormgate", run.cup == 2 ? "I won the King's Cup. He put it in my hands himself. All that running, for a crown of gold; and I kept thinking of the one that doesn't fade." : $"I won {c.name} at Stormgate: the joust, the sword, the melee and the final."); } if (run.cup == 2) LuminarStory.SetFlag("tourney:champion"); }
            if (R.Rank(Stars()) != R.Rank(was)) won.Add("At court they call you " + R.Rank(Stars())); Prize();
        }
        else { page = Page.Table; sure = false; scroll = Vector2.zero; Lock(true); } Keep();
    }
    int lastOpp;   // whom he fought today: the table has already drawn tomorrow's by the time it's read

    // ---------- the cup is given ----------
    void Prize()
    {
        page = Page.Prize; since = 0f; Lock(true); orbit = knight.orbit; if (orbit != null) orbit.enabled = false; hidden.Clear(); foreach (var r in knight.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); } var c = LuminarJoustRules.Cloths[Chosen("joust:cloth", LuminarJoustRules.Cloths.Length)]; bool mine = run.champ == 0; Vector3 at = transform.position;
        me.Arm(LuminarDuelRules.Swords[Chosen("duel:sword", LuminarDuelRules.Swords.Length)], c.a, c.b, LuminarDuelRules.Crests[Chosen("duel:crest", LuminarDuelRules.Crests.Length - 1)]); me.Show(true); me.pos = at + (mine ? Vector3.zero : new Vector3(0.75f, 0, 0.25f)); me.yaw = mine ? 0f : -17f; me.mood = mine ? "cheer" : ""; me.Stand();
        if (!mine) { var q = R.Rivals[run.champ - 1]; LuminarSuit.Dress(champRig, LuminarSuits.Of(q.id)); champ.Arm(LuminarDuelRules.Swords[0], q.col, q.second, Crest(q.crest)); champ.Show(true); champ.pos = at + new Vector3(-0.55f, 0, 0); champ.yaw = -6f; champ.mood = "cheer"; champ.Stand(); }
        var hand = (mine ? me : champ).sword; foreach (var r in hand.GetComponentsInChildren<Renderer>()) r.enabled = false; cup = LuminarTourneyCup.Make(run.cup, hand); cup.transform.localRotation = Quaternion.Euler(90f, 0, 0); duel.Cheer(mine ? 1.5f : 0.7f); duel.Sound("fanfare", 0.7f); if (mine) duel.Sound("cheer", 1f);
    }
    void EndPrize() { me.Show(false); champ.Show(false); foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear(); if (orbit != null) orbit.enabled = true; var cam = UnityEngine.Camera.main; if (cam != null) cam.fieldOfView = 55f; if (knight != null && knightReturn != null) LuminarGame.Place(knight, knightReturn.position, knightReturn.eulerAngles.y); run = null; Keep(); }
    void Update()
    {
        if (page == Page.Off) return; var kb = Keyboard.current; var pad = Gamepad.current; if (page == Page.Table && ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))) { Leave(); return; }
        if (page != Page.Prize) return; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); since += dt; me.Tick(null, dt); if (run.champ != 0) champ.Tick(null, dt); else if (since < 6f) duel.Cheer(1f);
    }
    void LateUpdate() { if (page != Page.Prize) return; var cam = UnityEngine.Camera.main; if (cam == null) return; Vector3 at = transform.position; cam.transform.position = at + new Vector3(Mathf.Sin(since * 0.13f) * 1.4f, 1.5f, 5.6f); cam.transform.rotation = Quaternion.LookRotation(at + Vector3.up * 0.95f - cam.transform.position); cam.fieldOfView = 42f; }

    // ---------- the screens ----------
    static Texture2D white; GUIStyle head, label, small, button, mid; static readonly Color Gold = new Color(0.86f, 0.68f, 0.30f), Dark = new Color(0.13f, 0.085f, 0.05f, 0.96f), Row = new Color(0.24f, 0.16f, 0.10f);
    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }
    void Styles() { if (head != null) return; white = Texture2D.whiteTexture; head = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold }; head.normal.textColor = Gold; label = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true, richText = true }; label.normal.textColor = new Color(0.95f, 0.91f, 0.82f); small = new GUIStyle(label) { fontSize = 18 }; mid = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 26 }; button = new GUIStyle(GUI.skin.button) { fontSize = 21, wordWrap = true, richText = true }; }
    void OnGUI() { if (page == Page.Off || LuminarMenu.IsOpen) return; Styles(); var keep = GUI.matrix; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f)); if (page == Page.Prize) DrawPrize(); else if (run == null) DrawCups(); else DrawTable(); GUI.matrix = keep; }
    static string StarRow(int c) { string s = ""; for (int i = 0; i < 3; i++) s += Has(c, i) ? "★ " : "☆ "; return s; }
    void DrawCups()
    {
        Rect p = new Rect(360, 130, 1200, 820); Fill(p, Dark); Fill(new Rect(p.x, p.y, p.width, 4), Gold); int n = Stars(); GUI.Label(new Rect(p.x + 30, p.y + 18, 900, 42), "The Grand Tournament", head); GUI.Label(new Rect(p.x + 30, p.y + 58, p.width - 60, 34), $"{R.Rank(n)}   ·   {n} of 9 stars", label);
        for (int i = 0; i < R.Cups.Length; i++) { var c = R.Cups[i]; bool open = i == 0 || HasCup(i - 1); Rect r = new Rect(p.x + 30, p.y + 110 + i * 112, p.width - 60, 102); Fill(r, Row); Fill(new Rect(r.x, r.y, 10, r.height), LuminarTourneyCup.Metal(i)); GUI.Label(new Rect(r.x + 30, r.y + 10, 620, 40), c.name + (HasCup(i) ? "   (won)" : ""), head); GUI.Label(new Rect(r.x + 30, r.y + 50, 690, 50), open ? c.says : $"Win {R.Cups[i - 1].name} first.", small); GUI.Label(new Rect(r.xMax - 390, r.y + 32, 140, 40), $"<color=#ffd860><size=28>{StarRow(i)}</size></color>", label); GUI.enabled = open; if (GUI.Button(new Rect(r.xMax - 220, r.y + 24, 190, 54), "Enter", button)) { run = new R.Run(i, Next); news = ""; scroll = Vector2.zero; Keep(); duel.Sound("fanfare", 0.7f); } GUI.enabled = true; }
        GUI.Label(new Rect(p.x + 30, p.y + 462, p.width - 60, 250), $"<color=#DDD2BA>Stars: {R.Stars[0].ToLower()}; {R.Stars[1].ToLower()}; {R.Stars[2].ToLower()}.\n\nEight knights, four days: the joust, the sword, the melee, and then the final between the top two, on horse or on foot as you choose.\nA win is 3 points, and 1 more for style: unhorse him, lose no fall, never be knocked down. Lose well (break a lance, take a fall, put two down) and there's still 1 in it.\nYou bring the lance, sword, crest, colours and friends you've chosen with the Herald, Godric and Wynn.</color>", small); if (GUI.Button(new Rect(p.xMax - 250, p.yMax - 76, 220, 52), "Not today", button)) Leave();
    }
    void DrawTable()
    {
        Rect p = new Rect(410, 60, 1100, 960); Fill(p, Dark); Fill(new Rect(p.x, p.y, p.width, 4), Gold); GUI.Label(new Rect(p.x + 30, p.y + 16, 900, 42), R.Cups[run.cup].name, head); float w = (p.width - 60) / 4f;
        for (int i = 0; i < 4; i++) { Rect r = new Rect(p.x + 30 + i * w, p.y + 62, w - 8, 40); Fill(r, i == run.day ? new Color(0.66f, 0.48f, 0.24f) : i < run.mine.Count ? run.mine[i] >= 3 ? new Color(0.29f, 0.48f, 0.23f) : new Color(0.48f, 0.20f, 0.15f) : Row); GUI.Label(r, R.Days[i], new GUIStyle(mid) { fontSize = 20 }); }
        var q = R.Rivals[run.opp - 1]; bool final = run.day == 3; Rect b = new Rect(p.x + 30, p.y + 116, p.width - 60, 168); Fill(b, new Color(0.34f, 0.22f, 0.11f)); string who = $"<b>{q.name}</b> of {q.town}"; GUI.Label(new Rect(b.x + 20, b.y + 10, b.width - 40, 84), (news != "" ? "<color=#ffe27a>" + news + "</color>\n" : "") + (final ? $"<b>The final!</b> You and {who}, before the King. He asks how you'll have it." : run.day == 0 ? $"Day one. You ride against {who}." : run.day == 1 ? $"Day two. You cross swords with {who}." : $"Day three. Three of you against the company of {who}."), label);
        if (final) { if (GUI.Button(new Rect(b.x + 20, b.yMax - 66, 220, 52), "On horse", button)) { Go("joust"); return; } if (GUI.Button(new Rect(b.x + 256, b.yMax - 66, 220, 52), "On foot", button)) { Go("duel"); return; } } else if (GUI.Button(new Rect(b.x + 20, b.yMax - 66, 260, 52), run.day == 0 ? "Ride out" : "Into the ring", button)) { Go(run.day == 0 ? "joust" : run.day == 1 ? "duel" : "melee"); return; }
        float y = p.y + 298; if (run.news.Count > 0) { string s = ""; foreach (var (a, l) in run.news) s += $"{Name(a)} beat {Name(l)}. "; GUI.Label(new Rect(p.x + 30, y, p.width - 60, 56), "<color=#DDD2BA>Yesterday's others: " + s + "</color>", small); } y += 62; GUI.Label(new Rect(p.x + 30, y, 900, 38), final ? "The table" : "The table (the top two meet in the final)", head); y += 44; var o = run.Table(); var c = LuminarJoustRules.Cloths[Chosen("joust:cloth", LuminarJoustRules.Cloths.Length)];
        for (int k = 0; k < 8; k++) { int i = o[k]; Rect r = new Rect(p.x + 30, y + k * 52, p.width - 60, 48); Fill(r, i == 0 ? new Color(0.44f, 0.33f, 0.14f) : Row); Fill(new Rect(r.x, r.y, 9, r.height), LuminarCharger.Hex(i == 0 ? c.a : R.Rivals[i - 1].col)); GUI.Label(new Rect(r.x + 26, r.y + 9, 50, 34), (k + 1).ToString(), label); GUI.Label(new Rect(r.x + 80, r.y + 9, 420, 34), i == 0 ? "<b>You</b>" : Name(i), label); GUI.Label(new Rect(r.x + 520, r.y + 9, 300, 34), i == 0 ? "Hearthvale" : R.Rivals[i - 1].town, small); GUI.Label(new Rect(r.xMax - 90, r.y + 9, 70, 34), $"<color=#ffd860><b>{run.pts[i]}</b></color>", new GUIStyle(label) { alignment = TextAnchor.MiddleRight }); if (k == 1) Fill(new Rect(r.x, r.yMax + 1, r.width, 2), Gold); }
        if (GUI.Button(new Rect(p.x + 30, p.yMax - 66, 420, 50), sure ? "Withdraw? You'd lose your place" : "Withdraw", button)) { if (sure) { run = null; Keep(); } sure = !sure; } if (GUI.Button(new Rect(p.xMax - 330, p.yMax - 66, 300, 50), "Back soon (they'll wait)", button)) Leave();
    }
    void Go(string kind) { lastOpp = run.opp; Fight(kind); }
    static readonly string[] Words = { "The town crier has already lost his voice. They're ringing the bell in Hearthvale.", "The smith is cutting your name into the silver, under three hundred years of others.", "The King puts it in your hands himself. “Well done,” he says, and only you hear the rest." }, Place = { "", "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "last" };
    void DrawPrize()
    {
        bool mine = run.champ == 0; var c = R.Cups[run.cup]; Rect p = new Rect(360, 720, 1200, 330); Fill(p, new Color(Dark.r, Dark.g, Dark.b, 0.88f)); Fill(new Rect(p.x, p.y, p.width, 4), Gold); GUI.Label(new Rect(p.x + 30, p.y + 14, p.width - 60, 50), mine ? c.name + " is yours!" : run.place == 2 ? "Second of eight" : "You finish " + Place[run.place], new GUIStyle(head) { alignment = TextAnchor.MiddleCenter, fontSize = 38 });
        GUI.Label(new Rect(p.x + 30, p.y + 70, p.width - 60, 70), mine ? Words[run.cup] : $"{Name(run.champ)} lifts {c.name}" + (run.place == 2 ? ", then turns and lifts your hand as well." : ". The final went on without you this time, but they'll remember you came."), new GUIStyle(mid) { fontSize = 23 }); GUI.Label(new Rect(p.x + 30, p.y + 140, p.width - 60, 104), "<color=#ffe27a>" + string.Join("   ·   ", won) + "</color>", new GUIStyle(mid) { fontSize = 21 });
        if (since < 1f) return; int again = run.cup; if (GUI.Button(new Rect(p.x + 380, p.yMax - 74, 210, 54), "Enter again", button)) { EndPrize(); run = new R.Run(again, Next); news = ""; Keep(); page = Page.Table; Lock(true); return; } if (GUI.Button(new Rect(p.x + 610, p.yMax - 74, 210, 54), "Leave", button)) { EndPrize(); Leave(); }
    }
}
