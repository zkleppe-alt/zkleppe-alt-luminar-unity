using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// Something to do in the inns (the browser's innlife.js and the 2D game's Lumenfyre table). Zak's choices: friendly
// games, no betting. The patron at each inn's table plays any of three:
//  - Dice: three dice and a cup, best of three hands. Roll, keep what you like (click a die), roll the rest once more.
//    Three of a kind beats a run (1-2-3 ... 4-5-6) beats a pair beats nothing; the higher pips break ties.
//  - Draughts: English draughts on 8x8. You are the light pieces and move first; a capture must be taken, and carried on;
//    a piece reaching the far row is crowned. He plays a careful, simple game (one move ahead, the worst reply in mind).
//  - Lumenfyre: Zak's board game (LuminarLumenfyre.cs), against the Squire, the Knight or the Master, as at the 2D game's
//    table. The first win against each pays what the 2D game pays (50, 150, 400 gold); after that, for the love of it.
// Three games won at one inn's tables earn the regulars' respect: a toast, the journal, 60 XP, and they greet you as one of
// their own. Wins are flags: inn:<village>:won1..3, and lumenfyre:beat:0..2.
public sealed class LuminarInnGames : MonoBehaviour
{
    public string village = "Hearthvale";
    public string inn = "the inn";
    public string who = "A patron";
    // Ironhold Keep's war table (Zak: Lumenfyre in place of the browser's Vanquish, on a plainer board than Stormgate's):
    // straight to Lumenfyre, against the keep's own captains, on a scarred oak board; no gold, no inn respect
    public bool warTable;
    [TextArea] public string[] lines = { "Evening." };

    public static bool IsOpen => open != null;
    static LuminarInnGames open;
    LuminarInteractor actor; LuminarKnight knight; CursorLockMode cursorBefore;
    enum Page { Pick, Dice, Draughts, LumenPick, Lumen, Rules }
    Page page;
    string msg = "";

    static readonly Color Panel = new Color(0.08f, 0.07f, 0.06f, 0.97f), Ink = new Color(0.93f, 0.89f, 0.80f), Dim = new Color(0.62f, 0.58f, 0.50f),
                          Gold = new Color(0.86f, 0.68f, 0.30f), Box = new Color(0.16f, 0.14f, 0.12f, 1f);
    static Texture2D white, disc, ring, lumenBoard, oakBoard; GUIStyle titleS, label, small, head, button, big;

    // ---------- the regulars' respect ----------
    int Wins() { int n = 0; for (int i = 1; i <= 99; i++) if (LuminarStory.Flags.Contains($"inn:{village}:won{i}")) n = i; else break; return n; }
    bool Respected => Wins() >= 3;
    void Won()
    {
        int n = Wins() + 1;
        LuminarStory.SetFlag($"inn:{village}:won{n}");
        if (n == 3)
        {
            LuminarJournal.Toast($"The regulars of {inn} count you one of their own.");
            LuminarJournal.Write($"inn:{village}:respect", village, $"Won three games at the tables of {inn}. The regulars raised their mugs to me: no coin, just good company.");
            if (knight != null) LuminarProgress.GainXp(knight, 60);
        }
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }

    public void Open(LuminarInteractor by)
    {
        actor = by; knight = by != null ? by.GetComponent<LuminarKnight>() : null;
        if (knight == null) return;
        open = this; page = warTable ? Page.LumenPick : Page.Pick; msg = "";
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
        if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
        {
            if (page == Page.Rules) page = Page.LumenPick;
            else if (page == Page.Pick || (warTable && page == Page.LumenPick)) Close();
            else if (page == Page.Lumen && (lSel >= 0)) { lSel = -1; lTo = -1; }
            else page = warTable ? Page.LumenPick : Page.Pick;
        }
        if (page == Page.Draughts && dFoeAt > 0 && Time.time >= dFoeAt) DraughtsFoe();
        if (page == Page.Lumen && lFoeAt > 0 && Time.time >= lFoeAt) LumenFoe();
    }

    // ═══ DICE ═══
    int dRound, dMe, dHim, dRolled; int[] dMine, dHis; bool[] dKeep;
    static int R6() => Random.Range(1, 7);
    void DiceNew() { dRound = 1; dMe = dHim = 0; DiceHand(); }
    void DiceHand() { dMine = new[] { R6(), R6(), R6() }; dKeep = new bool[3]; dRolled = 1; dHis = null; msg = "Click the dice to keep, then roll the rest once more."; }
    static (int a, int b, string s) Rank(int[] d)
    {
        var a = d.OrderBy(x => x).ToArray(); int sum = a[0] + a[1] + a[2];
        if (a[0] == a[2]) return (3, a[0] * 10 + sum, $"three {a[0]}s");
        if (a[1] == a[0] + 1 && a[2] == a[1] + 1) return (2, sum, $"a run {a[0]}-{a[1]}-{a[2]}");
        if (a[0] == a[1] || a[1] == a[2]) return (1, a[1] * 10 + sum, $"a pair of {a[1]}s");
        return (0, sum, $"nothing ({sum} pips)");
    }
    static bool[] FoeKeep(int[] a)
    {
        var c = new Dictionary<int, int>(); foreach (var v in a) c[v] = c.TryGetValue(v, out int k) ? k + 1 : 1;
        foreach (var kv in c) if (kv.Value >= 2) return a.Select(v => v == kv.Key).ToArray();
        var s = a.OrderBy(x => x).ToArray();
        if (s[1] == s[0] + 1 && s[2] == s[1] + 1) return new[] { true, true, true };
        if (s[1] == s[0] + 1 || s[2] == s[1] + 1) { int drop = s[1] == s[0] + 1 ? s[2] : s[0]; return a.Select(v => v != drop).ToArray(); }
        return a.Select(v => v >= 5).ToArray();
    }
    void DiceStand()
    {
        var h = new[] { R6(), R6(), R6() }; var k = FoeKeep(h); for (int i = 0; i < 3; i++) if (!k[i]) h[i] = R6(); dHis = h;
        var A = Rank(dMine); var B = Rank(h); int c = A.a != B.a ? A.a.CompareTo(B.a) : A.b.CompareTo(B.b);
        string first = who.Split(' ').Last();
        if (c > 0) { dMe++; msg = $"You have {A.s}; he has {B.s}. <b>Your hand.</b>"; }
        else if (c < 0) { dHim++; msg = $"You have {A.s}; he has {B.s}. <b>His hand.</b>"; }
        else msg = $"Both {A.s}. <b>A tie: no one takes it.</b>";
        if (dMe >= 2) { msg += "\n<b>You win the game!</b> “Well thrown, Sir Knight.”"; Won(); }
        else if (dHim >= 2) msg += "\nHe grins and gathers the dice. “Better luck next round, friend.”";
        if (c != 0) dRound++;
    }

    // ═══ DRAUGHTS ═══ 0 empty, 1 mine, 2 mine crowned, -1 his, -2 his crowned; I am at the bottom (rows 5-7), moving up
    int[,] dB; int dSelR = -1, dSelC = -1; bool dOver; float dFoeAt;
    sealed class DMove { public int fr, fc; public List<int[]> path = new List<int[]>(); public bool Cap => path.Count > 0 && path[0].Length > 2; }
    static int[,] DInit() { var B = new int[8, 8]; for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++) B[r, c] = (r + c) % 2 == 1 ? (r < 3 ? -1 : r > 4 ? 1 : 0) : 0; return B; }
    static bool Own(int v, bool me) => me ? v > 0 : v < 0;
    static bool InB(int r, int c) => r >= 0 && r < 8 && c >= 0 && c < 8;
    static int[][] Dirs(int v) => System.Math.Abs(v) == 2 ? new[] { new[] { 1, 1 }, new[] { 1, -1 }, new[] { -1, 1 }, new[] { -1, -1 } } : v > 0 ? new[] { new[] { -1, 1 }, new[] { -1, -1 } } : new[] { new[] { 1, 1 }, new[] { 1, -1 } };
    static bool Jumps(int[,] B, int r, int c, int v, List<int[]> path, List<List<int[]>> outp)
    {
        bool any = false;
        foreach (var d in Dirs(v))
        {
            int mr = r + d[0], mc = c + d[1], tr = r + 2 * d[0], tc = c + 2 * d[1];
            if (!InB(tr, tc) || B[tr, tc] != 0 || B[mr, mc] == 0 || Own(B[mr, mc], v > 0)) continue;
            int cap = B[mr, mc]; B[mr, mc] = 0; B[r, c] = 0; int nv = v; bool crown = (v == 1 && tr == 0) || (v == -1 && tr == 7); if (crown) nv = v * 2; B[tr, tc] = nv;
            var p = new List<int[]>(path) { new[] { tr, tc, mr, mc } };
            if (crown || !Jumps(B, tr, tc, nv, p, outp)) outp.Add(p);
            B[tr, tc] = 0; B[r, c] = v; B[mr, mc] = cap; any = true;
        }
        return any;
    }
    static List<DMove> DMoves(int[,] B, bool me)
    {
        var caps = new List<DMove>(); var steps = new List<DMove>();
        for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++)
        {
            int v = B[r, c]; if (v == 0 || !Own(v, me)) continue;
            var o = new List<List<int[]>>(); Jumps(B, r, c, v, new List<int[]>(), o);
            foreach (var p in o) caps.Add(new DMove { fr = r, fc = c, path = p });
            if (caps.Count == 0) foreach (var d in Dirs(v)) { int tr = r + d[0], tc = c + d[1]; if (InB(tr, tc) && B[tr, tc] == 0) steps.Add(new DMove { fr = r, fc = c, path = new List<int[]> { new[] { tr, tc } } }); }
        }
        return caps.Count > 0 ? caps : steps;
    }
    static int[,] DApply(int[,] B, DMove m)
    {
        var N = (int[,])B.Clone(); int r = m.fr, c = m.fc, v = N[r, c]; N[r, c] = 0;
        foreach (var s in m.path) { if (s.Length > 2) N[s[2], s[3]] = 0; r = s[0]; c = s[1]; }
        if ((v == 1 && r == 0) || (v == -1 && r == 7)) v *= 2; N[r, c] = v; return N;
    }
    static int DScore(int[,] B) { int s = 0; foreach (int v in B) s += v == -1 ? -3 : v == -2 ? -5 : v == 1 ? 3 : v == 2 ? 5 : 0; return s; }   // lower is better for him
    static DMove FoeMove(int[,] B)
    {
        var ms = DMoves(B, false); if (ms.Count == 0) return null; DMove best = null; float bs = 1e9f;
        foreach (var m in ms)
        {
            var N = DApply(B, m); var rep = DMoves(N, true); int worst = int.MinValue;
            if (rep.Count == 0) worst = DScore(N); else foreach (var r in rep) worst = System.Math.Max(worst, DScore(DApply(N, r)));
            float v = worst + Random.value * 0.8f; if (v < bs) { bs = v; best = m; }
        }
        return best;
    }
    void DraughtsNew() { dB = DInit(); dSelR = dSelC = -1; dOver = false; dFoeAt = 0; msg = "You are the light pieces. Click a piece, then where it goes. Captures must be taken."; }
    void DraughtsClick(int r, int c)
    {
        if (dOver || dFoeAt > 0) return;
        var ms = DMoves(dB, true);
        if (ms.Any(m => m.fr == r && m.fc == c)) { dSelR = r; dSelC = c; return; }
        var mv = ms.FirstOrDefault(m => m.fr == dSelR && m.fc == dSelC && m.path.Last()[0] == r && m.path.Last()[1] == c);
        if (mv == null) return;
        dB = DApply(dB, mv); dSelR = dSelC = -1;
        if (DMoves(dB, false).Count == 0) { dOver = true; msg = "<b>You win!</b> “Ha! I never saw that coming.”"; Won(); return; }
        msg = "He studies the board..."; dFoeAt = Time.time + 0.65f;
    }
    void DraughtsFoe()
    {
        dFoeAt = 0; var fm = FoeMove(dB); if (fm != null) dB = DApply(dB, fm);
        if (DMoves(dB, true).Count == 0) { dOver = true; msg = "He takes the game. “Good match. Come back and try me again.”"; }
        else msg = fm != null && fm.Cap ? "He takes a piece. Your move." : "Your move.";
    }

    // ═══ LUMENFYRE ═══
    (string n, string s, int gold)[] Foes => warTable ? WarFoes : InnFoes;
    static readonly (string n, string s, int gold)[] WarFoes = { ("Sir Brannoc", "Plays it like a shield wall: slow, and hard to break.", 0), ("The Warden of Ironhold", "This keep has never fallen. Nor has he, at this table.", 0) };
    int Skill(int i) => warTable ? i + 1 : i;   // Sir Brannoc plays as the Knight does, the Warden as the Master
    static readonly (string n, string s, int gold)[] InnFoes = { ("The Squire", "Eager. Easily distracted.", 50), ("The Knight", "Plays the board in front of him.", 150), ("The Master", "Nine years at this table.", 400) };
    static readonly (string h, string t)[] Pages = {
        ("The flame", "Each host has one flame. Carry yours onto the ring at his castle's gate, and be there still when your next turn comes. Then light his castle, and the day is yours. If every man on one side falls, the other side wins."),
        ("Your turn", "Move one man, or strike with one man. Then it is his turn. You must stop as soon as you step beside a foe. Only the Templar may pass on."),
        ("Striking", "Each point of strike is a die, and so is each point of guard. A 5 or a 6 counts. More strikes than guards, and he falls. Every friend beside your target adds a die, up to two."),
        ("The Torchbearer", "He cannot be struck until another of your men stands beside him. Pin him first. If he falls, his flame goes home to the man nearest his own castle.") };
    Lumenfyre.Game lg; int lSkill, lSel = -1, lTo = -1, rulesPage; float lFoeAt; Lumenfyre.Fight lFight; string lFightText = "";
    void LumenStart(int k) { lSkill = k; lg = Lumenfyre.NewGame(Random.Range(0, int.MaxValue)); lSel = lTo = -1; lFight = null; lFightText = ""; lFoeAt = 0; page = Page.Lumen; LumenMine(); }
    void LumenMine()
    {
        var L = lg.units.FirstOrDefault(u => u.alive && u.owner == 1 && Lumenfyre.Lightable(lg, u));
        if (L != null) { msg = "Your flame is at his gate! Light his castle."; return; }
        if (!lg.units.Any(u => u.alive && u.owner == 1 && (Lumenfyre.Moves(lg, u).Count > 0 || Lumenfyre.Targets(lg, u).Count > 0))) msg = "None of your men can move. Pass.";
        else msg = "Your move. Click one of your men (blue).";
    }
    void LumenDo(Lumenfyre.Act a)
    {
        string fight = "";
        Lumenfyre.Unit u = a != null ? lg.units[a.u] : null, t = a != null && a.hit >= 0 ? lg.units[a.hit] : null;
        lFight = Lumenfyre.Play(lg, a);
        if (lFight != null)
        {
            string side = u.owner == 1 ? "Your" : "His";
            fight = $"{side} {Lumenfyre.NAME[u.cls]} strikes the {Lumenfyre.NAME[t.cls]}: strike [{string.Join(" ", lFight.A)}] against guard [{string.Join(" ", lFight.B)}]. " + (lFight.won ? "<b>Struck down!</b>" : "He stands.");
        }
        lFightText = fight; lSel = lTo = -1;
        if (lg.winner >= 0) { LumenEnd(); return; }
        if (lg.turn == 0) { msg = $"{Foes[lSkill].n} studies the board..."; lFoeAt = Time.time + (lFight != null ? 1.6f : 0.8f); }
        else LumenMine();
    }
    void LumenFoe() { lFoeAt = 0; LumenDo(Lumenfyre.Choose(lg, Skill(lSkill))); }
    void LumenEnd()
    {
        if (lg.winner != 1) { msg = warTable ? (lSkill == 1 ? "\"Ironhold holds,\" says the Warden, and sets the pieces back. \"Again, if you like.\"" : "Sir Brannoc grins. \"The shield wall holds! Again?\"") : "Set them up again, knight. The Squire lost forty games before he won one."; return; }
        msg = lg.how == "flame" ? "His castle burns." : "The field is yours.";
        if (warTable)
        {
            string wf = $"war:beat:{lSkill}";
            if (!LuminarStory.Flags.Contains(wf))
            {
                LuminarStory.SetFlag(wf);
                msg += lSkill == 1 ? " The Warden looks at the board a long while. \"Well. There's a first time for everything.\"" : " Sir Brannoc laughs and knocks his king over. \"Again tomorrow.\"";
                LuminarJournal.Write(wf, village, lSkill == 1 ? "I beat the Warden of Ironhold at Lumenfyre on the keep's war table. They say he has never lost a game there." : "I beat Sir Brannoc at Lumenfyre on Ironhold Keep's war table.");
                if (lSkill == 1 && knight != null) LuminarProgress.GainXp(knight, 80);
                if (LuminarGame.Current != null) LuminarGame.Current.Save();
            }
            return;
        }
        string flag = $"lumenfyre:beat:{lSkill}";
        if (!LuminarStory.Flags.Contains(flag)) { LuminarStory.SetFlag(flag); LuminarProgress.AddGold(knight, Foes[lSkill].gold); msg += $" {Foes[lSkill].n} pays you {Foes[lSkill].gold} gold."; }
        Won();
    }
    void LumenClick(int n)
    {
        if (lg.winner >= 0 || lg.turn != 1 || lFoeAt > 0) return;
        var at = Lumenfyre.At(lg, n);
        if (lSel < 0) { if (at != null && at.owner == 1) { lSel = at.id; lTo = -1; } return; }
        var u = lg.units[lSel];
        int from = lTo >= 0 ? lTo : u.node;
        if (at != null && at.owner != 1 && Lumenfyre.Targets(lg, u, from).Contains(at)) { LumenDo(new Lumenfyre.Act { u = u.id, to = lTo, hit = at.id }); return; }
        if (lTo >= 0) return;
        if (at != null && at.owner == 1) { lSel = at.id; return; }
        if (Lumenfyre.Moves(lg, u).Contains(n))
        {
            if (u.cls == "Valor") { int o = u.node; u.node = n; bool any = Lumenfyre.Targets(lg, u).Count > 0; u.node = o; if (any) { lTo = n; msg = "Strike from there (click a red foe), or just move."; return; } }
            LumenDo(new Lumenfyre.Act { u = u.id, to = n });
        }
    }
    static Vector2 NodeXY(int n, Rect r)
    {
        var nd = Lumenfyre.Nodes[n]; if (nd.r == 0) return r.center;
        float rad = (95f + (nd.r - 1) * (345f - 95f) / (Lumenfyre.RINGS - 1)) / 1000f * r.width, a = nd.p / (float)Lumenfyre.SP * Mathf.PI * 2f;
        return new Vector2(r.center.x + rad * Mathf.Sin(a), r.center.y - rad * Mathf.Cos(a));
    }

    // ---------- drawing ----------
    static Texture2D Disc(int s, bool hollow)
    {
        var t = new Texture2D(s, s) { filterMode = FilterMode.Bilinear }; float c = (s - 1) / 2f;
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
        {
            float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
            float a = Mathf.Clamp01(c - d + 0.5f); if (hollow) a *= Mathf.Clamp01(d - (c - s * 0.12f) + 0.5f);
            t.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        t.Apply(); return t;
    }
    static Texture2D BoardTex(bool oak = false)
    {
        const int S = 512; var t = new Texture2D(S, S) { filterMode = FilterMode.Bilinear };
        Color parch = oak ? new Color(0.55f, 0.40f, 0.24f) : new Color(0.86f, 0.78f, 0.60f), road = oak ? new Color(0.26f, 0.17f, 0.09f) : new Color(0.56f, 0.42f, 0.22f), edge = oak ? new Color(0.36f, 0.25f, 0.14f) : new Color(0.34f, 0.10f, 0.08f);
        float cx = S / 2f, r1 = 345f / 1000f * S, r0 = 95f / 1000f * S, step = (r1 - r0) / (Lumenfyre.RINGS - 1);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float dx = x - cx, dy = y - cx, d = Mathf.Sqrt(dx * dx + dy * dy); Color c = d > S * 0.47f ? edge : parch;
            if (d < r1 + 3)
            {
                for (int k = 0; k < Lumenfyre.RINGS; k++) if (Mathf.Abs(d - (r0 + k * step)) < 1.6f) c = road;
                float a = Mathf.Atan2(dx, dy) / (Mathf.PI * 2f) * Lumenfyre.SP; float f = Mathf.Abs(a - Mathf.Round(a)) * (Mathf.PI * 2f / Lumenfyre.SP) * d;
                if (f < 1.6f) c = road;
            }
            t.SetPixel(x, y, c);
        }
        t.Apply(); return t;
    }
    void Styles()
    {
        if (titleS != null) return;
        if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
        if (disc == null) disc = Disc(64, false);
        if (ring == null) ring = Disc(64, true);
        if (lumenBoard == null) lumenBoard = BoardTex();
        if (oakBoard == null) oakBoard = BoardTex(true);
        titleS = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold }; titleS.normal.textColor = Gold;
        head = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold, wordWrap = true }; head.normal.textColor = Gold;
        label = new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true, richText = true }; label.normal.textColor = Ink;
        small = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, richText = true }; small.normal.textColor = Dim;
        button = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true };
        big = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; big.normal.textColor = new Color(0.16f, 0.10f, 0.06f);
    }
    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }
    static void Tex(Rect r, Texture2D t, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, t); GUI.color = o; }
    static readonly int[][] PIPS = {
        new int[0], new[] { 50, 50 }, new[] { 28, 28, 72, 72 }, new[] { 26, 26, 50, 50, 74, 74 }, new[] { 28, 28, 72, 28, 28, 72, 72, 72 },
        new[] { 28, 28, 72, 28, 50, 50, 28, 72, 72, 72 }, new[] { 28, 26, 72, 26, 28, 50, 72, 50, 28, 74, 72, 74 } };
    bool Die(Rect r, int v, bool keep, bool act)
    {
        if (keep) Fill(new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 10), new Color(0.94f, 0.69f, 0.25f));
        Fill(r, keep ? new Color(0.78f, 0.25f, 0.18f) : new Color(0.42f, 0.29f, 0.16f));
        Fill(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), new Color(1f, 0.98f, 0.94f));
        var p = PIPS[v]; float s = r.width * 0.17f;
        for (int i = 0; i < p.Length; i += 2) Tex(new Rect(r.x + r.width * p[i] / 100f - s / 2, r.y + r.height * p[i + 1] / 100f - s / 2, s, s), disc, new Color(0.16f, 0.10f, 0.06f));
        return act && GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    void OnGUI()
    {
        if (open != this || knight == null) return;
        Styles();
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));
        Fill(new Rect(0, 0, 1920, 1080), new Color(0, 0, 0, 0.5f));
        Rect p = new Rect(260, 60, 1400, 960);
        Fill(p, Panel); Fill(new Rect(p.x, p.y, p.width, 4), Gold);
        switch (page)
        {
            case Page.Pick: DrawPick(p); break;
            case Page.Dice: DrawDice(p); break;
            case Page.Draughts: DrawDraughts(p); break;
            case Page.LumenPick: DrawLumenPick(p); break;
            case Page.Rules: DrawRules(p); break;
            case Page.Lumen: DrawLumen(p); break;
        }
        if (page != Page.Pick && GUI.Button(new Rect(p.xMax - 250, p.yMax - 70, 220, 50), warTable && page == Page.LumenPick ? "Leave the table" : "Back", button))
        {
            if (warTable && page == Page.LumenPick) Close();
            else { page = page == Page.Rules || warTable ? Page.LumenPick : Page.Pick; lFoeAt = dFoeAt = 0; msg = ""; }
        }
        GUI.Label(new Rect(p.x + 30, p.yMax - 40, 900, 30), warTable ? "Esc / B to step back" : $"Esc / B to step back  ·  games won at {inn}: {Wins()}" + (Respected ? "  ·  one of the regulars" : ""), small);
        GUI.matrix = keep;
    }

    void DrawPick(Rect p)
    {
        GUI.Label(new Rect(p.x + 30, p.y + 18, 900, 50), who, titleS);
        GUI.Label(new Rect(p.x + 30, p.y + 80, p.width - 60, 60), Respected ? "“Ah, it’s you! Sit, sit. The board’s been waiting.”" : "“Fancy a game? Just for the fun of it. No coin on this table.”", label);
        float y = p.y + 170;
        if (GUI.Button(new Rect(p.x + 30, y, 640, 64), "Dice: best of three hands", button)) { DiceNew(); page = Page.Dice; }
        if (GUI.Button(new Rect(p.x + 30, y + 80, 640, 64), "Draughts", button)) { DraughtsNew(); page = Page.Draughts; }
        if (GUI.Button(new Rect(p.x + 30, y + 160, 640, 64), "Lumenfyre: the board of the realm", button)) { page = Page.LumenPick; msg = ""; }
        if (GUI.Button(new Rect(p.x + 30, y + 240, 640, 64), "Talk", button)) { var a = actor; var l = lines; string w = who; Close(); a.Say(w, l); }
        if (GUI.Button(new Rect(p.x + 30, y + 320, 640, 64), "Leave the table", button)) Close();
    }

    void DrawDice(Rect p)
    {
        GUI.Label(new Rect(p.x + 30, p.y + 18, 900, 50), "Dice with " + who, titleS);
        GUI.Label(new Rect(p.x + 30, p.y + 76, p.width - 60, 40), $"Best of three hands. Three of a kind beats a run beats a pair.   <b>You {dMe} – {dHim} him</b>   ·   hand {dRound}", label);
        float cx = p.center.x;
        GUI.Label(new Rect(cx - 200, p.y + 140, 400, 30), "Your dice", small);
        for (int i = 0; i < 3; i++) if (Die(new Rect(cx - 190 + i * 130, p.y + 180, 110, 110), dMine[i], dKeep[i], dRolled == 1 && dHis == null)) dKeep[i] = !dKeep[i];
        if (dHis != null) { GUI.Label(new Rect(cx - 200, p.y + 320, 400, 30), who, small); for (int i = 0; i < 3; i++) Die(new Rect(cx - 190 + i * 130, p.y + 360, 110, 110), dHis[i], false, false); }
        GUI.Label(new Rect(p.x + 120, p.y + 500, p.width - 240, 110), msg.Replace("<b>", "<color=#DDAA4C>").Replace("</b>", "</color>"), label);
        float by = p.y + 630;
        if (dHis == null)
        {
            if (dRolled == 1 && GUI.Button(new Rect(cx - 330, by, 300, 56), "Roll the rest", button)) { for (int i = 0; i < 3; i++) if (!dKeep[i]) dMine[i] = R6(); dRolled = 2; msg = "That’s your one re-roll. Stand with what you have."; }
            if (GUI.Button(new Rect(cx + 30, by, 300, 56), "Stand with these", button)) DiceStand();
        }
        else if (dMe < 2 && dHim < 2) { if (GUI.Button(new Rect(cx - 150, by, 300, 56), "Next hand", button)) DiceHand(); }
        else if (GUI.Button(new Rect(cx - 150, by, 300, 56), "Another game", button)) DiceNew();
    }

    void DrawDraughts(Rect p)
    {
        GUI.Label(new Rect(p.x + 30, p.y + 18, 900, 50), "Draughts with " + who, titleS);
        float S = 92, ox = p.x + 60, oy = p.y + 100;
        var ms = dOver ? new List<DMove>() : DMoves(dB, true);
        var targ = ms.Where(m => m.fr == dSelR && m.fc == dSelC).ToList();
        Fill(new Rect(ox - 8, oy - 8, S * 8 + 16, S * 8 + 16), new Color(0.35f, 0.23f, 0.10f));
        for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++)
        {
            var cell = new Rect(ox + c * S, oy + r * S, S, S); bool dark = (r + c) % 2 == 1;
            bool t = targ.Any(m => m.path.Last()[0] == r && m.path.Last()[1] == c);
            Fill(cell, dark ? (t ? new Color(0.48f, 0.60f, 0.29f) : new Color(0.42f, 0.27f, 0.15f)) : new Color(0.91f, 0.82f, 0.63f));
            int v = dB[r, c];
            if (v != 0)
            {
                bool sel = r == dSelR && c == dSelC, mine = v > 0;
                var pr = new Rect(cell.x + S * 0.12f, cell.y + S * 0.12f, S * 0.76f, S * 0.76f);
                Tex(pr, disc, sel ? new Color(0.94f, 0.69f, 0.25f) : mine ? new Color(0.72f, 0.63f, 0.47f) : new Color(0.10f, 0.04f, 0.02f));
                Tex(new Rect(pr.x + 4, pr.y + 4, pr.width - 8, pr.height - 8), disc, mine ? new Color(0.96f, 0.93f, 0.85f) : new Color(0.23f, 0.10f, 0.07f));
                if (System.Math.Abs(v) == 2) { var k = new GUIStyle(big); k.normal.textColor = mine ? new Color(0.63f, 0.48f, 0.16f) : new Color(0.91f, 0.75f, 0.38f); GUI.Label(pr, "♛", k); }
            }
            if (dark && GUI.Button(cell, GUIContent.none, GUIStyle.none)) DraughtsClick(r, c);
        }
        float rx = ox + S * 8 + 50;
        GUI.Label(new Rect(rx, oy, p.xMax - rx - 30, 200), msg.Replace("<b>", "<color=#DDAA4C>").Replace("</b>", "</color>"), label);
        GUI.Label(new Rect(rx, oy + 220, p.xMax - rx - 30, 200), "You are the light pieces, moving up the board. A capture must be taken, and carried on if another follows. A piece reaching the far row is crowned and moves both ways.", small);
        if (dOver && GUI.Button(new Rect(rx, oy + 440, 300, 56), "Another game", button)) { DraughtsNew(); msg = "A fresh board. Your move."; }
    }

    void DrawLumenPick(Rect p)
    {
        GUI.Label(new Rect(p.x + 30, p.y + 18, 900, 50), warTable ? "The war table: Lumenfyre" : "Lumenfyre", titleS);
        GUI.Label(new Rect(p.x + 30, p.y + 76, p.width - 60, 60), warTable ? "The garrison plans its campaigns here, and settles its arguments. An old oak board, the rings cut with a knife, the pieces whittled from spear-shafts. Who will you face?"
                                                                           : "The board of the realm: two hosts of seven, a flame each, and a castle to light. Who will you sit across from?", label);
        for (int i = 0; i < Foes.Length; i++)
        {
            float y = p.y + 160 + i * 120; Fill(new Rect(p.x + 30, y, 900, 100), Box);
            bool beat = LuminarStory.Flags.Contains(warTable ? $"war:beat:{i}" : $"lumenfyre:beat:{i}");
            GUI.Label(new Rect(p.x + 50, y + 10, 600, 36), Foes[i].n, head);
            GUI.Label(new Rect(p.x + 50, y + 52, 640, 36), Foes[i].s + (beat ? "  ·  beaten" : Foes[i].gold > 0 ? $"  ·  {Foes[i].gold} gold the first time you beat him" : ""), small);
            if (GUI.Button(new Rect(p.x + 720, y + 22, 190, 56), "Sit down", button)) LumenStart(i);
        }
        if (GUI.Button(new Rect(p.x + 30, p.y + 160 + Foes.Length * 120 + 20, 300, 56), "How it's played", button)) { page = Page.Rules; rulesPage = 0; }
    }

    void DrawRules(Rect p)
    {
        var pg = Pages[rulesPage];
        GUI.Label(new Rect(p.x + 30, p.y + 18, 900, 50), "Lumenfyre: " + pg.h, titleS);
        GUI.Label(new Rect(p.x + 30, p.y + 100, 900, 300), pg.t, label);
        float y = p.y + 420;
        foreach (var kv in Lumenfyre.RULE) { var c = Lumenfyre.CL[kv.Key]; GUI.Label(new Rect(p.x + 30, y, 1100, 34), $"<color=#DDAA4C>{Lumenfyre.NAME[kv.Key]}</color>  move {c.mv}, strike {(c.atk > 0 ? c.atk.ToString() : "-")}, guard {c.def}.  {kv.Value}", small); y += 40; }
        if (rulesPage > 0 && GUI.Button(new Rect(p.x + 30, p.yMax - 140, 200, 56), "Back a page", button)) rulesPage--;
        if (rulesPage < Pages.Length - 1 && GUI.Button(new Rect(p.x + 250, p.yMax - 140, 200, 56), "Next page", button)) rulesPage++;
    }

    void DrawLumen(Rect p)
    {
        Rect B = new Rect(p.x + 30, p.y + 20, 900, 900);
        GUI.DrawTexture(B, warTable ? oakBoard : lumenBoard);
        var g = lg; var sel = lSel >= 0 ? g.units[lSel] : null;
        var moves = sel != null && lTo < 0 && g.turn == 1 ? Lumenfyre.Moves(g, sel) : new List<int>();
        var hits = sel != null && g.turn == 1 ? Lumenfyre.Targets(g, sel, lTo >= 0 ? lTo : sel.node).Select(t => t.node).ToList() : new List<int>();
        // the castles at the two gates
        for (int o = 0; o < 2; o++) { var c = NodeXY(Lumenfyre.GOAL[o], B); var cr = new Rect(c.x - 34, c.y - 34, 68, 68); Fill(cr, o == 0 ? new Color(0.64f, 0.13f, 0.11f) : new Color(0.12f, 0.31f, 0.62f)); Fill(new Rect(cr.x + 6, cr.y + 6, 56, 56), new Color(0.72f, 0.70f, 0.64f)); }
        float R = 26;
        for (int n = 0; n < Lumenfyre.N; n++)
        {
            var c = NodeXY(n, B); var r = new Rect(c.x - R, c.y - R, R * 2, R * 2);
            bool mv = moves.Contains(n), ht = hits.Contains(n);
            Tex(r, disc, new Color(0.72f, 0.70f, 0.63f));
            if (mv) Tex(r, disc, new Color(0.40f, 0.66f, 0.30f));
            if (n == lTo) Tex(r, disc, new Color(0.94f, 0.69f, 0.25f));
            if (g.last != null && (n == g.last[0] || n == g.last[1])) Tex(r, ring, new Color(1f, 0.85f, 0.4f, 0.8f));
            var u = Lumenfyre.At(g, n);
            if (u != null && !(sel != null && u == sel && lTo >= 0))
            {
                var pr = new Rect(c.x - R * 0.92f, c.y - R * 0.92f, R * 1.84f, R * 1.84f);
                Tex(pr, disc, u.owner == 1 ? new Color(0.16f, 0.35f, 0.82f) : new Color(0.78f, 0.20f, 0.17f));
                if (u == sel) Tex(new Rect(pr.x - 4, pr.y - 4, pr.width + 8, pr.height + 8), ring, new Color(0.94f, 0.69f, 0.25f));
                if (ht) Tex(new Rect(pr.x - 5, pr.y - 5, pr.width + 10, pr.height + 10), ring, new Color(1f, 0.3f, 0.2f));
                var ls = new GUIStyle(big) { fontSize = 22 }; ls.normal.textColor = Color.white;
                GUI.Label(pr, u.cls == "Torch" ? "T" : u.cls.Substring(0, 1), ls);
                if (u.torch) Tex(new Rect(c.x + R * 0.4f, c.y - R * 1.1f, 16, 16), disc, new Color(1f, 0.6f, 0.15f));
            }
            if (sel != null && lTo >= 0 && n == lTo) { var pr = new Rect(c.x - R * 0.92f, c.y - R * 0.92f, R * 1.84f, R * 1.84f); Tex(pr, disc, new Color(0.16f, 0.35f, 0.82f)); var ls = new GUIStyle(big) { fontSize = 22 }; ls.normal.textColor = Color.white; GUI.Label(pr, "V", ls); }
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) LumenClick(n);
        }
        float rx = B.xMax + 30, w = p.xMax - rx - 30, y = p.y + 20;
        GUI.Label(new Rect(rx, y, w, 40), "Lumenfyre with " + Foes[lSkill].n, head); y += 50;
        int mine = g.units.Count(u => u.alive && u.owner == 1), his = g.units.Count(u => u.alive && u.owner == 0);
        GUI.Label(new Rect(rx, y, w, 34), $"<color=#6A9AF4>Your host</color> {mine}   ·   <color=#F0705C>His host</color> {his}", label); y += 50;
        GUI.Label(new Rect(rx, y, w, 140), msg, label); y += 140;
        if (!string.IsNullOrEmpty(lFightText)) { GUI.Label(new Rect(rx, y, w, 120), lFightText.Replace("<b>", "<color=#DDAA4C>").Replace("</b>", "</color>"), small); }
        y += 130;
        if (sel != null) { var c = Lumenfyre.CL[sel.cls]; GUI.Label(new Rect(rx, y, w, 34), Lumenfyre.NAME[sel.cls], head); GUI.Label(new Rect(rx, y + 36, w, 80), $"Move {c.mv}, strike {(c.atk > 0 ? c.atk.ToString() : "-")}, guard {c.def}. {Lumenfyre.RULE[sel.cls]}", small); }
        y += 130;
        if (g.winner < 0 && g.turn == 1 && lFoeAt <= 0)
        {
            var L = g.units.FirstOrDefault(u => u.alive && u.owner == 1 && Lumenfyre.Lightable(g, u));
            if (L != null && GUI.Button(new Rect(rx, y, w, 56), "Light his castle!", button)) LumenDo(new Lumenfyre.Act { u = L.id, light = true });
            else if (lTo >= 0 && GUI.Button(new Rect(rx, y, w, 56), "Just move there", button)) LumenDo(new Lumenfyre.Act { u = lSel, to = lTo });
            else if (!g.units.Any(u => u.alive && u.owner == 1 && (Lumenfyre.Moves(g, u).Count > 0 || Lumenfyre.Targets(g, u).Count > 0)) && GUI.Button(new Rect(rx, y, w, 56), "Pass", button)) LumenDo(null);
        }
        if (g.winner >= 0 && GUI.Button(new Rect(rx, y, w, 56), "Set them up again", button)) LumenStart(lSkill);
    }
}
