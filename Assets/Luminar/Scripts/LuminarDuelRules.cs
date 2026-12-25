using System;
using System.Collections.Generic;

// The sword duel's rules, apart from anything on screen. Kept in step with Web/duel/rules.js: what's tuned on the phone is
// what plays here. Two knights, blunted swords, best of three falls. Everything goes by three lines: 0 low, 1 level, 2 high.
//   CUT     along a line. If his shield is on that line it's turned; on another, or down, it lands. Up to three in a flow.
//   GUARD   hold your shield on the line he's winding up for and the blow is stopped, at some cost in breath.
//   PARRY   raise it there (or move it there) just before the blow lands and it's thrown aside: he's left wide open.
//   STEP    back out of reach. The only answer to a crushing blow, which no shield will stop.
//   BREATH  every cut, block and step costs some. Swing wildly and your blows come slow and soft until you've got it back.
// Only the opponent's mind (which line, when, whether he sees your cut coming) is chance.
public static class LuminarDuelRules
{
    public sealed class Foe { public string id, name, says, col, second, crest; public double hp, dmg, wind, next, rest, block, learn, answer, feint, crush, parry, breath; public int flurry, gold, xp; }
    public static readonly Foe[] Foes = {
        new Foe { id = "godric", name = "Godric, Master-at-Arms", says = "He'll go slowly, and call out every blow. Practice.", hp = 100, dmg = 7, wind = 1.35, next = 1.2, flurry = 1, rest = 1.5, block = 0.25, learn = 0.1, answer = 0, feint = 0, crush = 0.12, parry = 0, breath = 1, col = "#6a5a44", second = "#d8c8a0", crest = "cross", gold = 0, xp = 0 },
        new Foe { id = "aldous", name = "Squire Aldous", says = "Careful. He hides behind his shield and waits for you to do something silly.", hp = 104, dmg = 17, wind = 1.02, next = 0.9, flurry = 1, rest = 1, block = 0.55, learn = 0.16, answer = 0.62, feint = 0, crush = 0, parry = 0, breath = 1, col = "#3a6a7a", second = "#e8e0c8", crest = "chevron", gold = 20, xp = 30 },
        new Foe { id = "brannoc", name = "Brannoc the Red", says = "He never stops swinging. But then, he never stops to breathe, either.", hp = 124, dmg = 16, wind = 0.84, next = 0.58, flurry = 4, rest = 0.62, block = 0.4, learn = 0.1, answer = 0.35, feint = 0, crush = 0.16, parry = 0, breath = 0.62, col = "#a8321e", second = "#2a2220", crest = "boar", gold = 40, xp = 50 },
        new Foe { id = "isolde", name = "Lady Isolde", says = "Her sword starts one way and arrives another. Trust the second look, not the first.", hp = 130, dmg = 20, wind = 0.76, next = 0.57, flurry = 2, rest = 0.72, block = 0.56, learn = 0.16, answer = 0.55, feint = 0.5, crush = 0.1, parry = 0.1, breath = 1.1, col = "#4a2a7a", second = "#e0d0f0", crest = "star", gold = 70, xp = 70 },
        new Foe { id = "lionel", name = "Ser Lionel, the King's Champion", says = "The finest sword in the kingdom, and he's very polite about it.", hp = 148, dmg = 23, wind = 0.69, next = 0.51, flurry = 3, rest = 0.55, block = 0.62, learn = 0.16, answer = 0.65, feint = 0.32, crush = 0.16, parry = 0.18, breath = 1.25, col = "#c8a030", second = "#7a1420", crest = "lion", gold = 150, xp = 120 } };
    // swords: how hard, how quick, how much breath
    public sealed class Sword { public string id, name, note, blade, hilt; public double dmg, quick, cost; public int stars; }
    public static readonly Sword[] Swords = {
        new Sword { id = "arming", name = "Arming sword", note = "The yard's own. Straight, honest, and a little dented.", dmg = 1, quick = 1, cost = 1, stars = 0, blade = "#c8d0da", hilt = "#8a6a34" },
        new Sword { id = "side", name = "Side-sword", note = "Slim and quick. Lighter blows, but less breath spent on them.", dmg = 0.86, quick = 1.22, cost = 0.8, stars = 2, blade = "#dfe8f0", hilt = "#4a4a58" },
        new Sword { id = "falchion", name = "Falchion", note = "Broad and heavy. Slow, tiring, and they remember it.", dmg = 1.28, quick = 0.84, cost = 1.25, stars = 5, blade = "#aab2bc", hilt = "#5a2e1c" },
        new Sword { id = "champion", name = "The King's sword", note = "Lent to one knight in a generation. Quick and strong.", dmg = 1.12, quick = 1.12, cost = 0.95, stars = 9, blade = "#f4f0dc", hilt = "#e0b03c" } };
    // crests for the shield: boxes { x, y, wide, high, turn in degrees }
    public sealed class Crest { public string id, name; public int stars; public float[][] d; }
    public static readonly Crest[] Crests = {
        new Crest { id = "cross", name = "The cross", stars = 0, d = new[] { new[] { 0f, 0.04f, 0.09f, 0.52f, 0f }, new[] { 0f, 0.12f, 0.36f, 0.09f, 0f } } },
        new Crest { id = "star", name = "The morning star", stars = 1, d = new[] { new[] { 0f, 0.06f, 0.07f, 0.46f, 0f }, new[] { 0f, 0.06f, 0.07f, 0.46f, 60f }, new[] { 0f, 0.06f, 0.07f, 0.46f, 120f } } },
        new Crest { id = "chevron", name = "The mountain", stars = 3, d = new[] { new[] { -0.1f, 0f, 0.08f, 0.32f, -42f }, new[] { 0.1f, 0f, 0.08f, 0.32f, 42f }, new[] { -0.1f, 0.16f, 0.08f, 0.32f, -42f }, new[] { 0.1f, 0.16f, 0.08f, 0.32f, 42f } } },
        new Crest { id = "anchor", name = "The anchor of hope", stars = 4, d = new[] { new[] { 0f, 0.04f, 0.07f, 0.46f, 0f }, new[] { 0f, 0.19f, 0.26f, 0.07f, 0f }, new[] { -0.1f, -0.13f, 0.07f, 0.2f, 50f }, new[] { 0.1f, -0.13f, 0.07f, 0.2f, -50f } } },
        new Crest { id = "crown", name = "The crown of life", stars = 7, d = new[] { new[] { 0f, -0.06f, 0.4f, 0.1f, 0f }, new[] { -0.16f, 0.08f, 0.07f, 0.24f, 14f }, new[] { 0f, 0.1f, 0.08f, 0.28f, 0f }, new[] { 0.16f, 0.08f, 0.07f, 0.24f, -14f } } },
        new Crest { id = "lion", name = "The Lion of Judah", stars = 11, d = new[] { new[] { 0f, 0.1f, 0.2f, 0.2f, 45f }, new[] { 0f, 0.1f, 0.2f, 0.2f, 0f }, new[] { 0.02f, -0.08f, 0.16f, 0.22f, 0f }, new[] { -0.05f, -0.2f, 0.05f, 0.14f, 0f }, new[] { 0.09f, -0.2f, 0.05f, 0.14f, 0f }, new[] { 0.15f, -0.02f, 0.04f, 0.2f, -30f }, new[] { 0.2f, 0.09f, 0.08f, 0.08f, 45f } } },
        new Crest { id = "boar", name = "", stars = 99, d = new[] { new[] { 0f, 0.02f, 0.36f, 0.18f, 0f }, new[] { 0.19f, 0f, 0.14f, 0.12f, 20f }, new[] { -0.12f, -0.12f, 0.05f, 0.14f, 0f }, new[] { 0.1f, -0.12f, 0.05f, 0.14f, 0f }, new[] { 0f, 0.13f, 0.26f, 0.04f, 0f } } } };
    static readonly (int n, string name)[] Ranks = { (0, "New to the ring"), (2, "Yard fighter"), (4, "Sword of the ring"), (7, "Blade of Stormgate"), (10, "Master of the sword"), (12, "The King's own sword") };
    public static string Rank(int stars) { string r = Ranks[0].name; foreach (var q in Ranks) if (stars >= q.n) r = q.name; return r; }
    public static readonly string[] Stars = { "Win the bout", "Win without losing a fall", "Win with five clean parries" };
    public const double Parry = 0.26, Step = 0.46; public const int Falls = 2;

    public enum St { Ready, Cut, Open, Step, Down }
    public sealed class Man
    {
        public double max, hp, breath, t, dur, w, rec, gt, raised, idle; public St st; public int line, chain, guard, taken, last, same, turnTo; public bool hit, crush, sharp, soft;
        public Man(double hp) { max = hp; Fresh(); }
        public void Fresh() { hp = max; breath = 100; st = St.Ready; t = dur = w = rec = 0; line = 1; hit = crush = false; chain = 0; guard = -1; gt = raised = 9; sharp = false; idle = 0; taken = 0; last = -1; same = 0; soft = false; turnTo = -1; }
    }
    public struct Event { public string e; public bool me, crush, open; public int line; public double dmg; }

    public sealed class Duel
    {
        public readonly Foe f; public readonly Sword S; public readonly bool practice; public readonly Man me, him; public readonly int[] falls = new int[2]; public int parries, landed, round, teach;   // teach: in practice, 1 no crushing blows yet, 2 nothing but
         public bool over, won; public double time; public int fell; public readonly List<Event> log = new List<Event>();
        readonly Func<double> r; int buf, left, see, held; double bufT, think, swap, seeT; bool quick, sharp;
        public Duel(int foe, int sword, Func<double> random) : this(Foes[foe], sword, random) { }
        public Duel(Foe who, int sword, Func<double> random) { f = who; practice = who == Foes[0]; S = Swords[sword]; r = random; me = new Man(100); him = new Man(f.hp); Begin(); }
        public void Begin() { round++; me.Fresh(); him.Fresh(); time = 0; fell = 0; buf = -1; bufT = 0; left = 0; think = 1.6 + r() * 0.6; swap = 0.8; him.guard = 1; see = -1; seeT = 0; quick = false; held = -1; }
        void Say(string e, bool mine = false, int line = 0, bool crush = false, double dmg = 0, bool open = false) => log.Add(new Event { e = e, me = mine, line = line, crush = crush, dmg = dmg, open = open });
        static void Spend(Man m, double n) { m.breath = Math.Max(0, m.breath - n); m.idle = 0; }

        // ---------- you ----------
        public void Cut(int line) { buf = line; bufT = 0.32; }
        public bool StepBack() { var m = me; if (m.st == St.Open || m.st == St.Step || m.st == St.Down || fell != 0 || (m.st == St.Cut && m.t < m.w)) return false; Spend(m, 12); m.st = St.Step; m.t = 0; m.dur = Step; m.guard = -1; Say("step"); return true; }
        static void Swing(Man m, int line, double w, double rec, bool crush) { m.st = St.Cut; m.t = 0; m.line = line; m.w = w; m.rec = rec; m.hit = false; m.crush = crush; m.turnTo = -1; m.guard = -1; }
        void Mine(double dt, int guard)
        {
            var m = me; bool fresh = guard >= 0 && guard != held; held = guard; bufT -= dt; if (bufT <= 0) buf = -1;
            if (buf >= 0)
            {
                bool flow = m.st == St.Cut && m.hit && m.chain < 3 && m.t > m.w + 0.10;
                if (m.st == St.Ready || flow) { int L = buf; double cost = 13 * S.cost; buf = -1; m.chain = flow ? m.chain + 1 : 1; m.soft = m.breath < cost; m.same = m.last == L ? m.same + 1 : 0; m.last = L; Spend(m, cost); Swing(m, L, (flow ? 0.23 : 0.28) / S.quick * (m.soft ? 1.6 : 1), m.chain == 3 ? 0.56 : 0.36, false); Say("swish", true, L); Glimpse(L); }
            }
            if (guard >= 0) { if (m.st == St.Cut && ((fresh && m.t < m.w * 0.45) || (m.hit && m.t > m.w + 0.12))) { m.st = St.Ready; m.chain = 0; } if (m.st == St.Ready) Raise(m, guard, fresh); } else m.guard = -1;
        }
        static void Raise(Man m, int g, bool fresh) { if (m.guard == g) return; m.sharp = fresh && m.raised > 0.42; m.guard = g; m.gt = 0; m.raised = 0; }   // a shield already held up can't parry: it has to be moved to meet the blow

        // ---------- him ----------
        void Glimpse(int L) { var h = him; double p = f.block + f.learn * Math.Min(3, me.same) + (h.guard == L ? 1 : 0) - (h.breath < 25 ? 0.25 : 0) - (me.chain > 1 ? 0.06 : 0); if (h.st == St.Ready && r() < p) { see = L; seeT = 0.08 + r() * 0.10; sharp = r() < f.parry; } else see = -1; }
        void His(double dt)
        {
            var h = him; var m = me;
            if (see >= 0 && h.st == St.Ready) { seeT -= dt; if (seeT <= 0) { h.guard = see; h.gt = sharp ? 0 : 1; h.sharp = sharp; see = -1; swap = 0.5 + r() * 0.5; } }
            if (h.st == St.Cut && h.turnTo >= 0 && h.t > h.w * 0.40) { h.line = h.turnTo; h.turnTo = -1; Say("turn", false, h.line); }
            if (h.st != St.Ready) return;
            swap -= dt; if (swap <= 0 && see < 0) { h.guard = (int)Math.Floor(r() * 3); h.gt = 1; h.sharp = false; swap = 0.8 + r() * 1.1; }
            think -= dt; if (think > 0 || (m.st == St.Cut && !m.hit && left <= 0)) return;
            if (h.breath < 14) { left = 0; h.st = St.Open; h.t = 0; h.dur = 1.7; h.guard = -1; Say("puffed"); think = 0.7; return; }   // blown: he drops his guard to breathe
            bool first = left <= 0; if (first) left = 1 + (int)Math.Floor(r() * f.flurry); bool crush = left == 1 && r() < f.crush; int L = (int)Math.Floor(r() * 3); if (teach != 0) crush = teach == 2; double w = (crush ? 1.15 : quick ? Math.Max(0.5, f.wind * 0.72) : first ? f.wind : f.next) * (0.94 + r() * 0.12); if (quick) crush = false; quick = false;
            Swing(h, L, w, crush ? 0.75 : 0.40, crush); if (!crush && first && r() < f.feint) { h.turnTo = L; h.line = (L + 1 + (int)Math.Floor(r() * 2)) % 3; } Spend(h, (crush ? 24 : 15) / f.breath); left--; think = left > 0 ? 0.02 : f.rest * (0.7 + r() * 0.7); Say("tell", false, h.line, crush);
        }

        // ---------- a blow arrives ----------
        void Land(Man a, Man d, bool mine)
        {
            a.hit = true; int L = a.line; double dmg = mine ? 7 * S.dmg * (a.chain == 3 ? 1.45 : 1) * (a.soft ? 0.35 : 1) : f.dmg * (a.crush ? 1.6 : 1);
            if (d.st == St.Step && d.t < Step * 0.86) { a.rec += a.crush ? 0.75 : 0.30; Say("miss", mine, L, a.crush); return; }
            if (d.st == St.Ready && d.guard == L && !a.crush)
            {
                if (d.sharp && d.gt < Parry) { a.st = St.Open; a.t = 0; a.dur = mine ? 0.75 : 1.35; a.chain = 0; a.guard = -1; d.breath = Math.Min(100, d.breath + 16); if (!mine) { parries++; left = 0; think = 0.5 + r() * 0.4; } Say("parry", mine, L); return; }
                Spend(d, mine ? 6 : 11); a.rec += mine ? 0.24 : 0.10; if (mine) { a.chain = 3; if (r() < f.answer) { left = 0; think = 0; quick = true; } }
                if (d.breath <= 0) { d.st = St.Open; d.t = 0; d.dur = 0.9; d.guard = -1; Say("broken", mine, L); return; } Say("block", mine, L); return;
            }
            bool open = d.st == St.Open; if (open) dmg *= 1.45; else if (d.st == St.Cut && !d.hit) dmg *= 0.75; if (d.guard >= 0 && a.crush) dmg *= 0.7; d.hp = Math.Max(0, d.hp - dmg);
            if (mine) { landed++; d.taken++; if (!open && d.st == St.Ready && d.taken >= 2) { d.taken = 0; d.guard = L; d.gt = 1; see = -1; think = Math.Min(think, 0.35); } }
            else { d.chain = 0; if (d.st == St.Ready) d.guard = -1; if (a.crush && d.st != St.Open) { d.st = St.Open; d.t = 0; d.dur = 0.7; } }
            Say("hit", mine, L, a.crush, dmg, open); if (d.hp <= 0) { d.st = St.Down; d.t = 0; d.guard = -1; fell = mine ? 1 : 2; falls[mine ? 0 : 1]++; Say("fall", mine); if (practice || falls[0] >= Falls || falls[1] >= Falls) { over = true; won = mine; } }
        }
        void Run(Man m, double dt)
        {
            m.t += dt; m.gt += dt; m.raised += dt; m.idle += dt; if (m.st == St.Cut && m.t >= m.w + m.rec) { m.st = St.Ready; m.chain = 0; m.t = 0; m.taken = 0; }
            if ((m.st == St.Open || m.st == St.Step) && m.t >= m.dur) { m.st = St.Ready; m.t = 0; m.taken = 0; if (m == him) m.guard = (int)Math.Floor(r() * 3); } if (m.idle > 0.45 && m.st != St.Down) m.breath = Math.Min(100, m.breath + (m.guard >= 0 && m == me ? 13 : 26) * dt);
        }
        // guard: -1 shield down, or the line it's held on
        public void Tick(double dt, int guard)
        {
            time += dt; if (fell != 0) { me.t += dt; him.t += dt; return; } Run(me, dt); Run(him, dt); Mine(dt, guard); His(dt);
            if (me.st == St.Cut && !me.hit && me.t >= me.w) Land(me, him, true); if (fell == 0 && him.st == St.Cut && !him.hit && him.t >= him.w) Land(him, me, false);
        }
        public bool Coming => him.st == St.Cut && !him.hit; public double Left => him.w - him.t;   // a blow is on its way, and how long till it lands
        public bool Star(int i) => won && !practice && (i == 0 || (i == 1 ? falls[1] == 0 : parries >= 5));
    }
}
