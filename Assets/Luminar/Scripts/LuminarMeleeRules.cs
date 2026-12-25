using System;
using System.Collections.Generic;
using St = LuminarDuelRules.St;

// The melee's rules, apart from anything on screen. Kept in step with Web/melee/rules.js. You and two friends against a
// company, all in the ring at once, until one side is down. The swordplay is the duel's (LuminarDuelRules); what's new:
//   YOUR MARK    you face one foe at a time and your cuts go at him. Next turns you to another.
//   YOUR GUARD   meets whoever is about to strike you, from any side: you turn to him as you raise it.
//   BEHIND       a man busy with someone else can't see you coming: no guard, and half as much again.
//   RALLY        parries, blows and men put down fill it. Spend it: friends heal, the fallen get up, foes near you reel.
//   DOWN         the first time you fall, a friend who's still standing pulls you up. Not the second time.
public static class LuminarMeleeRules
{
    public sealed class Kind { public double hp, dmg, wind, next, rest, block, answer, feint, crush, breath; public int flurry; }
    public sealed class Side { public string id, name, says, col, second, crest, captain; public int men, press, gold, xp; public Kind man, cap; }
    public static readonly Side[] Sides = {
        new Side { id = "yard", name = "The Barracks Yard", says = "Two of Godric's lads, going gently. Practice.", col = "#6a5a44", second = "#d8c8a0", crest = "cross", captain = "", men = 2, press = 1, gold = 0, xp = 0,
            man = new Kind { hp = 48, dmg = 5, wind = 1.35, next = 1.2, flurry = 1, rest = 1.8, block = 0.2, answer = 0, feint = 0, crush = 0.1, breath = 1 }, cap = null },
        new Side { id = "apprentices", name = "The Apprentices", says = "Keen, loud, and forever getting in each other's way.", col = "#3a6a7a", second = "#e8e0c8", crest = "chevron", captain = "", men = 3, press = 2, gold = 30, xp = 40,
            man = new Kind { hp = 80, dmg = 12, wind = 1.05, next = 0.9, flurry = 1, rest = 1.2, block = 0.34, answer = 0.35, feint = 0, crush = 0.06, breath = 1 }, cap = null },
        new Side { id = "red", name = "The Red Company", says = "Brannoc's own. They all swing at once, and none of them stops to think.", col = "#a8321e", second = "#2a2220", crest = "boar", captain = "Brannoc the Red", men = 4, press = 2, gold = 60, xp = 70,
            man = new Kind { hp = 80, dmg = 12, wind = 0.92, next = 0.68, flurry = 2, rest = 1.1, block = 0.32, answer = 0.4, feint = 0, crush = 0.14, breath = 0.75 }, cap = new Kind { hp = 140, dmg = 15, wind = 0.84, next = 0.6, flurry = 3, rest = 0.8, block = 0.42, answer = 0.45, feint = 0, crush = 0.2, breath = 0.75 } },
        new Side { id = "violet", name = "The Violet Order", says = "Lady Isolde drills them daily. Don't believe the first thing you see.", col = "#4a2a7a", second = "#e0d0f0", crest = "star", captain = "Lady Isolde", men = 4, press = 2, gold = 100, xp = 100,
            man = new Kind { hp = 88, dmg = 14.5, wind = 0.88, next = 0.68, flurry = 2, rest = 1, block = 0.46, answer = 0.5, feint = 0.35, crush = 0.1, breath = 1 }, cap = new Kind { hp = 155, dmg = 18, wind = 0.78, next = 0.58, flurry = 2, rest = 0.7, block = 0.56, answer = 0.6, feint = 0.5, crush = 0.12, breath = 1.1 } },
        new Side { id = "guard", name = "The King's Guard", says = "Ser Lionel and the four best swords in the palace. The crowd has come for this.", col = "#c8a030", second = "#7a1420", crest = "lion", captain = "Ser Lionel", men = 5, press = 3, gold = 200, xp = 160,
            man = new Kind { hp = 86, dmg = 15, wind = 0.84, next = 0.62, flurry = 2, rest = 1, block = 0.5, answer = 0.55, feint = 0.25, crush = 0.14, breath = 1.1 }, cap = new Kind { hp = 165, dmg = 19, wind = 0.73, next = 0.54, flurry = 3, rest = 0.65, block = 0.6, answer = 0.65, feint = 0.35, crush = 0.18, breath = 1.2 } } };
    public sealed class Friend { public string id, name, note; public int stars; public double draw, mend; public Kind man; }
    public static readonly Friend[] Friends = {
        new Friend { id = "tobin", name = "Tobin", note = "Broad as a door. Foes go for him first, and he doesn't mind.", stars = 0, draw = 1.6, mend = 0, man = new Kind { hp = 120, dmg = 8, wind = 1.1, next = 0.9, flurry = 1, rest = 1.5, block = 0.66, answer = 0.2, feint = 0, crush = 0, breath = 1 } },
        new Friend { id = "wynn", name = "Wynn", note = "Quick on her feet, quick with a blade, and never quiet.", stars = 0, draw = 0.8, mend = 0, man = new Kind { hp = 82, dmg = 9, wind = 0.75, next = 0.55, flurry = 3, rest = 1, block = 0.42, answer = 0.2, feint = 0.2, crush = 0, breath = 1.2 } },
        new Friend { id = "osric", name = "Osric", note = "A blacksmith. Slow to swing, and nobody asks for a second.", stars = 3, draw = 1, mend = 0, man = new Kind { hp = 100, dmg = 17, wind = 1.25, next = 1.1, flurry = 1, rest = 1.4, block = 0.34, answer = 0.1, feint = 0, crush = 0.5, breath = 0.9 } },
        new Friend { id = "anselm", name = "Brother Anselm", note = "A hospitaller. While he stands, everyone's hurts slowly mend.", stars = 6, draw = 0.9, mend = 1.5, man = new Kind { hp = 90, dmg = 8, wind = 1, next = 0.85, flurry = 1, rest = 1.6, block = 0.55, answer = 0.2, feint = 0, crush = 0, breath = 1 } } };
    public static readonly (string name, int stars, string a, string b)[] Banners = { ("Your own colours", 0, "", ""), ("The lily", 1, "#e8e4da", "#3a6ab0"), ("The oak", 4, "#2e5a34", "#e8c860"), ("The ember", 8, "#2a2428", "#f07830"), ("The dawn", 11, "#e8b448", "#fff6e0") };
    static readonly (int n, string name)[] Ranks = { (0, "New to the melee"), (2, "One of the lads"), (4, "Shield-brother"), (7, "Captain of the ring"), (10, "Lion of the melee"), (12, "First of the King's companions") };
    public static string Rank(int stars) { string r = Ranks[0].name; foreach (var q in Ranks) if (stars >= q.n) r = q.name; return r; }
    public static readonly string[] Stars = { "Win the melee", "Win without being knocked down", "Win without calling a rally" };
    public const double Parry = LuminarDuelRules.Parry, Step = LuminarDuelRules.Step, Gap = 1.75, Reach = 2.35, Ring = 6.3;
    static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v; public static double Wrap(double a) { while (a > Math.PI) a -= 2 * Math.PI; while (a < -Math.PI) a += 2 * Math.PI; return a; }

    // the duel's man (LuminarDuelist poses him from it), with a place in the ring and a mind of his own
    public sealed class Man
    {
        public readonly LuminarDuelRules.Man b; public readonly int i, team; public readonly string name; public readonly Kind K; public double draw = 1, mend; public bool cap;
        public double x, z, yaw, vx, vz, re, think, swap, seeT; public int tgt = -1, left, see, at; public bool quick;
        public Man(int i, int team, string name, Kind k, double hp) { this.i = i; this.team = team; this.name = name; K = k; b = new LuminarDuelRules.Man(hp); Fresh(); }
        public void Fresh() { b.Fresh(); left = 0; think = 0; swap = 0.8; see = -1; seeT = 0; quick = false; at = -1; } public bool Down => b.st == St.Down;
    }
    public struct Event { public string e; public int a, d, line; public bool crush, open, behind; public double dmg; }

    public sealed class Melee
    {
        public readonly Side f; public readonly bool practice; public readonly LuminarDuelRules.Sword S; public readonly List<Man> men = new List<Man>(); public readonly List<Event> log = new List<Event>(); public double time, rally; public bool over, won; public int parries, downs, falls, calls;
        readonly Func<double> r; int buf = -1, held = -1; double bufT;
        public Melee(int side, int sword, int friendA, int friendB, Func<double> random) : this(Sides[side], sword, friendA, friendB, random) { }
        public Melee(Side who, int sword, int friendA, int friendB, Func<double> random)
        {
            f = who; practice = who == Sides[0]; S = LuminarDuelRules.Swords[sword]; r = random; men.Add(new Man(0, 0, "You", null, 100));
            for (int n = 0; n < 2; n++) { var q = Friends[n == 0 ? friendA : friendB]; men.Add(new Man(n + 1, 0, q.name, q.man, q.man.hp) { draw = q.draw, mend = q.mend }); }
            for (int n = 0; n < f.men; n++) { bool c = n == 0 && f.cap != null; var k = c ? f.cap : f.man; men.Add(new Man(3 + n, 1, c ? f.captain : "", k, k.hp) { cap = c }); }
            for (int n = 0; n < men.Count; n++) { var m = men[n]; int many = m.team == 1 ? f.men : 3, j = m.team == 1 ? n - 3 : n == 0 ? 1 : n == 1 ? 0 : 2; m.x = (j - (many - 1) / 2.0) * 1.9; m.z = m.team == 1 ? 3.2 + (j % 2) * 0.7 : -3.2 - (j % 2) * 0.4; m.yaw = m.team == 1 ? Math.PI : 0; m.think = 1.2 + r() * 1.4; m.b.guard = m.i != 0 ? 1 : -1; }
            foreach (var m in men) Choose(m);
        }
        void Say(string e, Man a = null, Man d = null, int line = 0, bool crush = false, double dmg = 0, bool open = false, bool behind = false) => log.Add(new Event { e = e, a = a != null ? a.i : -1, d = d != null ? d.i : -1, line = line, crush = crush, dmg = dmg, open = open, behind = behind });
        static void Spend(Man m, double n) { m.b.breath = Math.Max(0, m.b.breath - n); m.b.idle = 0; }
        static double Dist(Man a, Man b) { double x = a.x - b.x, z = a.z - b.z; return Math.Sqrt(x * x + z * z); }
        public int Up(int team) { int n = 0; foreach (var m in men) if (m.team == team && !m.Down) n++; return n; }
        int Load(int i, int but) { int n = 0; foreach (var m in men) if (m.tgt == i && m.i != but && !m.Down) n++; return n; }
        // who he goes for: near, not already mobbed, and never more on you than the company's allowed
        void Choose(Man m) { int best = -1; double bs = 1e9; foreach (var q in men) { if (q.team == m.team || q.Down) continue; int l = Load(q.i, m.i); double s = Dist(m, q) + l * 2.4 - (q.draw - 1) * 3; if (q.i == 0 && l >= f.press) s += 20; if (m.i == 0) s = Dist(m, q) - (q.tgt == 0 ? 1.5 : 0); if (s < bs) { bs = s; best = q.i; } } m.tgt = best; m.re = 4 + r() * 4; }

        // ---------- you ----------
        public void Cut(int line) { buf = line; bufT = 0.32; }
        public bool StepBack() { var m = men[0]; var b = m.b; if (over || b.st == St.Open || b.st == St.Step || b.st == St.Down || (b.st == St.Cut && b.t < b.w)) return false; Spend(m, 12); b.st = St.Step; b.t = 0; b.dur = Step; b.guard = -1; Say("step", m); return true; }
        public bool Next() { var m = men[0]; double a0 = m.yaw, ba = 9; int best = -1; if (m.tgt >= 0) { var c = men[m.tgt]; a0 = Math.Atan2(c.x - m.x, c.z - m.z); } for (int k = 3; k < men.Count; k++) { var q = men[k]; if (q.Down || k == m.tgt) continue; double a = Wrap(a0 - Math.Atan2(q.x - m.x, q.z - m.z)); if (a <= 0) a += 2 * Math.PI; if (a < ba) { ba = a; best = k; } } if (best >= 0) { m.tgt = best; Say("mark", m, men[best]); } return best >= 0; }
        public bool Call()
        {
            var me = men[0]; if (rally < 100 || me.Down || over) return false; rally = 0; calls++; me.b.breath = 100; me.b.hp = Math.Min(me.b.max, me.b.hp + 25); Say("rally", me);
            foreach (var m in men) { if (m.i == 0) continue; if (m.team == 0) { if (m.Down) { m.Fresh(); m.b.hp = m.b.max * 0.5; m.think = 0.8; m.b.guard = 1; Choose(m); Say("rise", me, m); } else { m.b.hp = Math.Min(m.b.max, m.b.hp + m.b.max * 0.45); m.b.breath = 100; } } else if (!m.Down && Dist(me, m) < 3.4) { m.b.st = St.Open; m.b.t = 0; m.b.dur = 1.3; m.b.guard = -1; m.left = 0; } } return true;
        }
        void Fill(double n) { double was = rally; rally = Math.Min(100, rally + n); if (was < 100 && rally >= 100) Say("ready"); }
        static void Swing(Man m, int line, double w, double rec, bool crush, int at) { var b = m.b; b.st = St.Cut; b.t = 0; b.line = line; b.w = w; b.rec = rec; b.hit = false; b.crush = crush; b.turnTo = -1; b.guard = -1; m.at = at; }
        void Mine(double dt, int guard)
        {
            var m = men[0]; var b = m.b; bool fresh = guard >= 0 && guard != held; held = guard; bufT -= dt; if (bufT <= 0) buf = -1; if (b.st == St.Down) return;
            if (buf >= 0 && m.tgt >= 0) { bool flow = b.st == St.Cut && b.hit && b.chain < 3 && b.t > b.w + 0.10; if (b.st == St.Ready || flow) { int L = buf; double cost = 11 * S.cost; buf = -1; b.chain = flow ? b.chain + 1 : 1; b.soft = b.breath < cost; b.same = b.last == L ? b.same + 1 : 0; b.last = L; Spend(m, cost); Swing(m, L, (flow ? 0.23 : 0.28) / S.quick * (b.soft ? 1.6 : 1), b.chain == 3 ? 0.52 : 0.34, false, m.tgt); Say("swish", m, men[m.tgt], L); Glimpse(men[m.tgt], m, L); } }
            if (guard >= 0) { if (b.st == St.Cut && ((fresh && b.t < b.w * 0.45) || (b.hit && b.t > b.w + 0.12))) { b.st = St.Ready; b.chain = 0; } if (b.st == St.Ready && b.guard != guard) { b.sharp = fresh && b.raised > 0.42; b.guard = guard; b.gt = 0; b.raised = 0; } } else b.guard = -1;
        }
        // whether the man struck at sees it in time to put his shield there
        void Glimpse(Man d, Man a, int L) { if (d.i == 0 || d.b.st != St.Ready) return; if (d.tgt != a.i) { d.see = -1; return; } double p = d.K.block + (a.i == 0 ? 0.13 * Math.Min(3, a.b.same) + (d.b.guard == L ? 1 : 0) - (a.b.chain > 1 ? 0.06 : 0) : 0) - (d.b.breath < 25 ? 0.25 : 0); if (r() < p) { d.see = L; d.seeT = 0.08 + r() * 0.10; } else { d.see = -1; if (a.i != 0 && d.b.guard == L) d.b.guard = (L + 1) % 3; } }
        // the next blow that will reach you, and whose
        public Man Threat() { Man t = null; foreach (var m in men) if (m.team == 1 && m.b.st == St.Cut && !m.b.hit && m.at == 0 && (t == null || m.b.w - m.b.t < t.b.w - t.b.t)) t = m; return t; }
        bool Clear(double land) { foreach (var m in men) if (m.team == 1 && m.b.st == St.Cut && !m.b.hit && m.at == 0 && Math.Abs(m.b.w - m.b.t - land) < 0.55) return false; return true; }   // blows at you never come two at the same instant

        // ---------- everyone else ----------
        void His(Man h, double dt)
        {
            if (h.Down) return; var k = h.K; var b = h.b; h.re -= dt; if (h.tgt < 0 || men[h.tgt].Down || (h.re <= 0 && b.st == St.Ready && h.left <= 0)) Choose(h); if (h.tgt < 0) return; var d = men[h.tgt];
            if (h.see >= 0 && b.st == St.Ready) { h.seeT -= dt; if (h.seeT <= 0) { b.guard = h.see; b.gt = 1; h.see = -1; h.swap = 0.5 + r() * 0.5; } }
            if (b.st == St.Cut && b.turnTo >= 0 && b.t > b.w * 0.40) { b.line = b.turnTo; b.turnTo = -1; Say("turn", h, null, b.line); }
            if (b.st != St.Ready) return; h.swap -= dt; if (h.swap <= 0 && h.see < 0) { b.guard = (int)Math.Floor(r() * 3); h.swap = 0.8 + r() * 1.1; }
            h.think -= dt; if (h.think > 0 || Dist(h, d) > Reach || d.Down) return;
            if (b.breath < 14) { h.left = 0; b.st = St.Open; b.t = 0; b.dur = 1.5; b.guard = -1; Say("puffed", h); h.think = 0.7; return; }
            bool first = h.left <= 0; if (first) h.left = 1 + (int)Math.Floor(r() * k.flurry); bool crush = h.left == 1 && r() < k.crush; int L = (int)Math.Floor(r() * 3); double w = (crush ? 1.15 : h.quick ? Math.Max(0.55, k.wind * 0.75) : first ? k.wind : k.next) * (0.94 + r() * 0.12); if (h.quick) crush = false; h.quick = false; if (d.i == 0 && !Clear(w)) { h.think = 0.18; h.left = 0; return; }
            Swing(h, L, w, crush ? 0.75 : 0.40, crush, d.i); if (d.i == 0 && !crush && first && r() < k.feint) { b.turnTo = L; b.line = (L + 1 + (int)Math.Floor(r() * 2)) % 3; } Spend(h, (crush ? 24 : 15) / k.breath); h.left--; h.think = h.left > 0 ? 0.02 : k.rest * (0.7 + r() * 0.8); if (d.i == 0) Say("tell", h, d, b.line, crush); else Glimpse(d, h, b.line);
        }
        void Land(Man am)
        {
            var a = am.b; a.hit = true; var dm = men[am.at]; var d = dm.b; bool mine = am.i == 0, me = dm.i == 0; int L = a.line; if (dm.Down || Dist(am, dm) > Reach + 0.45) { a.rec += 0.1; Say("miss", am, dm, L, a.crush); return; }
            double dmg = mine ? 5.2 * S.dmg * (a.chain == 3 ? 1.45 : 1) * (a.soft ? 0.35 : 1) : am.K.dmg * (a.crush ? 1.6 : 1) * (me ? 1 : am.team == 1 ? 0.8 : 0.45); if (d.st == St.Step && d.t < Step * 0.86) { a.rec += a.crush ? 0.75 : 0.30; Say("miss", am, dm, L, a.crush); return; }
            bool behind = !me && dm.tgt != am.i && d.st != St.Open;
            if (d.st == St.Ready && d.guard == L && !a.crush && !behind)
            {
                if (me && d.sharp && d.gt < Parry) { a.st = St.Open; a.t = 0; a.dur = 1.5; am.left = 0; am.think = 0.6; a.guard = -1; d.breath = Math.Min(100, d.breath + 16); dm.tgt = am.i; parries++; Fill(20); Say("parry", am, dm, L); return; }
                Spend(dm, me ? 10 : 6); a.rec += mine ? 0.24 : 0.10; if (mine) { a.chain = 3; if (r() < dm.K.answer) { dm.left = 0; dm.think = 0; dm.quick = true; } } if (d.breath <= 0) { d.st = St.Open; d.t = 0; d.dur = 0.9; d.guard = -1; Say("broken", am, dm, L); return; } Say("block", am, dm, L); return;
            }
            bool open = d.st == St.Open; if (open) dmg *= 1.45; else if (behind) dmg *= 1.5; else if (d.st == St.Cut && !d.hit) dmg *= 0.75; if (d.guard >= 0 && a.crush) dmg *= 0.7; d.hp = Math.Max(0, d.hp - dmg);
            if (mine) { Fill(3); d.taken++; if (behind) { dm.tgt = 0; dm.re = 4; } else if (!open && d.st == St.Ready && d.taken >= 2) { d.taken = 0; d.guard = L; dm.see = -1; dm.think = Math.Min(dm.think, 0.35); } } else { d.chain = 0; if (d.st == St.Ready && me) d.guard = -1; if (a.crush && d.st != St.Open) { d.st = St.Open; d.t = 0; d.dur = 0.7; } }
            Say("hit", am, dm, L, a.crush, dmg, open, behind); if (d.hp <= 0) Fell(am, dm);
        }
        void Fell(Man a, Man d) { d.b.st = St.Down; d.b.t = 0; d.b.guard = -1; d.left = 0; d.vx = d.vz = 0; Say("fall", a, d); if (a.i == 0) { downs++; Fill(20); } if (d.i == 0) falls++; if (men[0].tgt == d.i) Choose(men[0]); if (Up(1) == 0) { over = true; won = true; } else if (d.i == 0 && (falls > 1 || Up(0) == 0)) over = true; }
        void Run(Man m, double dt)
        {
            var b = m.b; b.t += dt; b.gt += dt; b.raised += dt; b.idle += dt; if (b.st == St.Cut && b.t >= b.w + b.rec) { b.st = St.Ready; b.chain = 0; b.t = 0; b.taken = 0; } if ((b.st == St.Open || b.st == St.Step) && b.t >= b.dur) { b.st = St.Ready; b.t = 0; b.taken = 0; if (m.i != 0) b.guard = (int)Math.Floor(r() * 3); } if (b.idle > 0.45 && b.st != St.Down) b.breath = Math.Min(100, b.breath + (b.guard >= 0 && m.i == 0 ? 14 : 28) * dt);
            if (m.i == 0 && b.st == St.Down && b.t > 2.2 && !over) { Man h = null; for (int k = 1; k < 3; k++) if (!men[k].Down) h = men[k]; if (h == null) { over = true; return; } m.Fresh(); b.hp = b.max * 0.6; Choose(m); Say("rise", h, m); foreach (var q in men) if (q.team == 1) { q.think = Math.Max(q.think, 1.2); if (q.b.st == St.Cut && q.at == 0) { q.b.st = St.Ready; q.b.t = 0; q.left = 0; q.b.guard = 1; } } }
        }
        // feet: up to your man, not on top of anyone, inside the ring
        void Walk(Man m, double dt)
        {
            if (m.Down) return; Man th = m.i == 0 && m.b.guard >= 0 ? Threat() : null, d = th ?? (m.tgt >= 0 ? men[m.tgt] : null); double vx = 0, vz = 0, sp = m.i == 0 ? 3.6 : 2.5;
            if (d != null)
            {
                double dx = d.x - m.x, dz = d.z - m.z, L = Math.Sqrt(dx * dx + dz * dz); if (L == 0) L = 0.01; double lim = (m.i == 0 ? 13 : 8) * dt; m.yaw = Wrap(m.yaw + Clamp(Wrap(Math.Atan2(dx, dz) - m.yaw), -lim, lim)); dx /= L; dz /= L;
                if (m.b.st == St.Step) { vx = -dx * 3.0; vz = -dz * 3.0; }
                else if (m.b.st != St.Open && th == null)
                {
                    double want = L - Gap, go = Clamp(want * 3, -1, 1) * sp; if (Math.Abs(want) < 0.12) go = 0; if (m.b.st == St.Cut) go *= m.i == 0 ? 1 : 0.35; vx = dx * go; vz = dz * go;
                    var y = men[0]; if (m.team == 1 && m.tgt == 0 && y.tgt >= 0 && y.tgt != m.i && L < 3.2) { var c = men[y.tgt]; double off = Wrap(Math.Atan2(-dx, -dz) - Math.Atan2(c.x - y.x, c.z - y.z)); if (Math.Abs(off) > 0.95) { double g = (off > 0 ? -1 : 1) * 2.0; vx += -dz * g; vz += dx * g; } }   // he circles round to where you can see him
                }
            }
            foreach (var q in men) { if (q == m) continue; double x = m.x - q.x, z = m.z - q.z, l = Math.Sqrt(x * x + z * z); if (l == 0) l = 0.01; double near = q.Down ? 0.8 : 1.45; if (l < near) { double p = (near - l) * 3.2; vx += x / l * p; vz += z / l * p; } }
            double e = 1 - Math.Exp(-10 * dt); m.vx += (vx - m.vx) * e; m.vz += (vz - m.vz) * e; m.x += m.vx * dt; m.z += m.vz * dt; double R = Math.Sqrt(m.x * m.x + m.z * m.z); if (R > Ring) { m.x *= Ring / R; m.z *= Ring / R; }
        }
        public void Tick(double dt, int guard)
        {
            time += dt; if (over) { foreach (var m in men) m.b.t += dt; return; } foreach (var m in men) Run(m, dt); if (over) return; double heal = 0; for (int k = 1; k < 3; k++) if (!men[k].Down) heal += men[k].mend; if (heal > 0) for (int k = 0; k < 3; k++) if (!men[k].Down) men[k].b.hp = Math.Min(men[k].b.max, men[k].b.hp + heal * dt);
            if (men[0].tgt < 0 || men[men[0].tgt].Down) Choose(men[0]); Mine(dt, guard); for (int k = 1; k < men.Count; k++) His(men[k], dt); foreach (var m in men) Walk(m, dt); for (int k = 0; k < men.Count && !over; k++) { var m = men[k]; if (m.b.st == St.Cut && !m.b.hit && m.b.t >= m.b.w) Land(m); }
        }
        public bool Star(int i) => won && !practice && (i == 0 || (i == 1 ? falls == 0 : calls == 0));
    }
}
