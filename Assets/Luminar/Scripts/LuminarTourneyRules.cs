using System;
using System.Collections.Generic;
using J = LuminarJoustRules;
using D = LuminarDuelRules;
using M = LuminarMeleeRules;

// The Grand Tournament: who enters, the table, the days, and how strong each rival is at each cup. Kept in step with
// Web/tourney/rules.js. Eight knights. Day one the joust, day two the sword, day three the melee (each lord against another's
// company); the top two on the table meet before the King, on horse or on foot as you choose.
//   A win is 3 points, and 1 more for winning in style (unhorsed him; lost no fall; never knocked down).
//   A loss is nothing, or 1 for a good showing (broke a lance; took a fall; put two down).
public static class LuminarTourneyRules
{
    // j, d: how good he is on horse and on foot, on the scale of the career's opponents (1 the first, 4 the champion)
    public sealed class Rival { public string id, name, town, way, coat, col, second, crest; public double j, d; public bool her; }
    public static readonly Rival[] Rivals = {
        new Rival { id = "bart", name = "Squire Bartholomew", town = "Sunfall", j = 1.3, d = 1, way = "", coat = "bay", col = "#4a7a3a", second = "#f0e4b8", crest = "chevron", her = false },
        new Rival { id = "aldous", name = "Squire Aldous", town = "Crystalpeak", j = 1.2, d = 1.6, way = "careful", coat = "bay", col = "#3a6a7a", second = "#e8e0c8", crest = "chevron", her = false },
        new Rival { id = "brannoc", name = "Brannoc the Red", town = "Ironhold", j = 2, d = 2.4, way = "wild", coat = "chestnut", col = "#a8321e", second = "#2a2220", crest = "boar", her = false },
        new Rival { id = "percival", name = "Ser Percival", town = "Thornwood", j = 2.5, d = 2, way = "", coat = "grey", col = "#2a4a9a", second = "#f0f0f0", crest = "cross", her = false },
        new Rival { id = "isolde", name = "Lady Isolde", town = "Shadowmere", j = 2.3, d = 3.1, way = "sly", coat = "black", col = "#4a2a7a", second = "#e0d0f0", crest = "star", her = true },
        new Rival { id = "cordelia", name = "Dame Cordelia", town = "Saltmere", j = 3.1, d = 2.4, way = "sly", coat = "chestnut", col = "#7a2a6a", second = "#f0c8d8", crest = "anchor", her = true },
        new Rival { id = "lionel", name = "Ser Lionel", town = "Stormgate", j = 3.5, d = 3.8, way = "", coat = "black", col = "#c8a030", second = "#7a1420", crest = "lion", her = false } };
    public sealed class Cup { public string id, name, says, metal; public double shift, side; public int men, press, gold, xp; }
    public static readonly Cup[] Cups = {
        new Cup { id = "town", name = "The Townsman's Cup", says = "Open to any knight with a horse and a name. Bronze, and proud of it.", shift = -0.8, side = 1.2, men = 3, press = 2, metal = "bronze", gold = 100, xp = 100 },
        new Cup { id = "knight", name = "The Knights' Cup", says = "Silver, and three hundred years old. The names on it go all the way round.", shift = -0.1, side = 2.2, men = 4, press = 2, metal = "silver", gold = 250, xp = 200 },
        new Cup { id = "king", name = "The King's Cup", says = "Gold. The King hands it over himself, and he remembers who he gave it to.", shift = 0.5, side = 3.4, men = 5, press = 3, metal = "gold", gold = 600, xp = 400 } };
    public static readonly string[] Days = { "The joust", "The sword", "The melee", "The final" }, Stars = { "Win the cup", "Win on every day", "Win every day in style" };
    static readonly (int n, string name)[] Ranks = { (0, "Unknown at court"), (1, "A name on a cup"), (3, "Tournament knight"), (5, "Pride of Hearthvale"), (7, "The King's favourite"), (9, "Knight of the age") };
    public static string Rank(int stars) { string r = Ranks[0].name; foreach (var q in Ranks) if (stars >= q.n) r = q.name; return r; }
    static double Mix(double a, double b, double u) => a + (b - a) * u; static int Round(double v) => (int)Math.Floor(v + 0.5);
    static int Between(double v, out double u) { v = v < 1 ? 1 : v > 4.4 ? 4.4 : v; int a = Math.Min(3, (int)Math.Floor(v)); u = v - a; return a; }

    // ---------- the rival, made up for the event at this cup ----------
    public static J.Foe Jouster(int i, int cup)
    {
        var q = Rivals[i]; int a = Between(q.j + Cups[cup].shift, out double u); J.Foe x = J.Foes[a], y = J.Foes[a + 1]; var f = new J.Foe { id = q.id, name = q.name, says = "For " + q.town + ".", col = q.col, second = q.second, coat = q.coat, seat = Mix(x.seat, y.seat, u), sway = Mix(x.sway, y.sway, u), lo = Mix(x.lo, y.lo, u), hi = Mix(x.hi, y.hi, u), read = Mix(x.read, y.read, u), feint = Mix(x.feint, y.feint, u), shift = Mix(x.shift, y.shift, u) };
        f.turn = f.feint > 0 ? 13 : 0; f.helm = a + u >= 2; return f;
    }
    public static D.Foe Swordsman(int i, int cup)
    {
        var q = Rivals[i]; int a = Between(q.d + Cups[cup].shift, out double u); D.Foe x = D.Foes[a], y = D.Foes[a + 1]; var f = new D.Foe { id = q.id, name = q.name, says = "For " + q.town + ".", col = q.col, second = q.second, crest = q.crest, hp = Mix(x.hp, y.hp, u), dmg = Mix(x.dmg, y.dmg, u), wind = Mix(x.wind, y.wind, u), next = Mix(x.next, y.next, u), rest = Mix(x.rest, y.rest, u), block = Mix(x.block, y.block, u), learn = Mix(x.learn, y.learn, u), answer = Mix(x.answer, y.answer, u), feint = Mix(x.feint, y.feint, u), crush = Mix(x.crush, y.crush, u), parry = Mix(x.parry, y.parry, u), breath = Mix(x.breath, y.breath, u), flurry = Round(Mix(x.flurry, y.flurry, u)) };
        if (q.way == "wild") { f.flurry++; f.breath *= 0.75; } if (q.way == "sly") f.feint = Math.Min(0.6, f.feint + 0.2); if (q.way == "careful") f.block = Math.Min(0.7, f.block + 0.1); return f;
    }
    static readonly M.Kind Plain = new M.Kind { hp = 110, dmg = 13, wind = 0.95, next = 0.75, flurry = 2, rest = 1.0, block = 0.4, answer = 0.4, feint = 0, crush = 0.1, breath = 1 };
    static M.Kind Blend(M.Kind x, M.Kind y, double u) => new M.Kind { hp = Mix(x.hp, y.hp, u), dmg = Mix(x.dmg, y.dmg, u), wind = Mix(x.wind, y.wind, u), next = Mix(x.next, y.next, u), rest = Mix(x.rest, y.rest, u), block = Mix(x.block, y.block, u), answer = Mix(x.answer, y.answer, u), feint = Mix(x.feint, y.feint, u), crush = Mix(x.crush, y.crush, u), breath = Mix(x.breath, y.breath, u), flurry = Round(Mix(x.flurry, y.flurry, u)) };
    public static M.Side Company(int i, int cup) { var q = Rivals[i]; var c = Cups[cup]; int a = Between(c.side, out double u); M.Side x = M.Sides[a], y = M.Sides[a + 1]; return new M.Side { id = q.id, name = q.name + "'s company", says = "For " + q.town + ".", col = q.col, second = q.second, crest = q.crest, captain = q.name, men = c.men, press = c.press, man = Blend(x.man, y.man, u), cap = Blend(x.cap ?? Plain, y.cap, u) }; }

    // ---------- the tournament itself ---------- place 0 on the table is you; 1..7 the rivals
    public sealed class Run
    {
        public int cup, day, opp, met, place, champ; public int[] pts = new int[8], wins = new int[8]; public readonly List<int> mine = new List<int>(); public readonly List<(int w, int l)> news = new List<(int, int)>(); public bool done;
        public Run(int cup, Func<double> r) { this.cup = cup; opp = met = 1 + (int)Math.Floor(r() * 4); } Run() { }
        bool Better(int a, int b) => pts[a] != pts[b] ? pts[a] > pts[b] : wins[a] != wins[b] ? wins[a] > wins[b] : a < b;   // level on points and wins, the King looks to you first
        public int[] Table() { int[] o = { 0, 1, 2, 3, 4, 5, 6, 7 }; for (int i = 1; i < 8; i++) for (int k = i; k > 0 && Better(o[k], o[k - 1]); k--) { int t = o[k]; o[k] = o[k - 1]; o[k - 1] = t; } return o; }
        static double Skill(int i, int day) { var q = Rivals[i - 1]; return day == 0 ? q.j : day == 1 ? q.d : (q.j + q.d) / 2; }
        void Award(int w, int l, Func<double> r) { pts[w] += 3 + (r() < 0.4 ? 1 : 0); wins[w]++; pts[l] += r() < 0.3 ? 1 : 0; news.Add((w, l)); }
        // the day's done: won, and whether in style (or, losing, whether it was a good showing)
        public int Settle(bool won, bool extra, Func<double> r)
        {
            news.Clear(); int got = won ? (extra ? 4 : 3) : extra ? 1 : 0; mine.Add(got); if (day == 3) { done = true; place = won ? 1 : 2; champ = won ? 0 : opp; return got; }
            pts[0] += got; if (won) { wins[0]++; pts[opp] += r() < 0.3 ? 1 : 0; } else { pts[opp] += 3 + (r() < 0.4 ? 1 : 0); wins[opp]++; }
            var rest = new List<int>(); for (int i = 1; i < 8; i++) if (i != opp) rest.Add(i); for (int i = 5; i > 0; i--) { int a = (int)Math.Floor(r() * (i + 1)), b = rest[i]; rest[i] = rest[a]; rest[a] = b; }
            for (int i = 0; i < 6; i += 2) { int a = rest[i], b = rest[i + 1]; if (r() < 1 / (1 + Math.Exp((Skill(b, day) - Skill(a, day)) * 1.5))) Award(a, b, r); else Award(b, a, r); }
            day++; var o = Table(); if (day == 1) { do opp = 2 + (int)Math.Floor(r() * 5); while (opp == met); } else if (day == 2 || o[0] == 0 || o[1] == 0) opp = o[0] == 0 ? o[1] : o[0]; else { done = true; for (int i = 0; i < 8; i++) if (o[i] == 0) place = i + 1; champ = r() < 1 / (1 + Math.Exp((Skill(o[1], 2) - Skill(o[0], 2)) * 1.5)) ? o[0] : o[1]; }
            return got;
        }
        public bool Star(int i) { bool ok = done && place == 1; if (i > 0) foreach (int p in mine) if (p < (i == 1 ? 3 : 4)) ok = false; return ok; }
        // kept in the save as one line, so a tournament half-ridden is still there tomorrow
        public string Pack() { string N() { var s = new List<string>(); foreach (var (w, l) in news) s.Add(w + "." + l); return string.Join(",", s); } return string.Join("/", cup, day, opp, met, place, champ, done ? 1 : 0, string.Join(",", pts), string.Join(",", wins), string.Join(",", mine), N()); }
        public static Run Unpack(string s)
        {
            try { var a = s.Split('/'); int I(int i) => int.Parse(a[i]); int[] L(int i) => a[i] == "" ? new int[0] : Array.ConvertAll(a[i].Split(','), int.Parse); var t = new Run { cup = I(0), day = I(1), opp = I(2), met = I(3), place = I(4), champ = I(5), done = I(6) == 1, pts = L(7), wins = L(8) }; t.mine.AddRange(L(9)); if (a[10] != "") foreach (var n in a[10].Split(',')) { var q = n.Split('.'); t.news.Add((int.Parse(q[0]), int.Parse(q[1]))); } return t.pts.Length == 8 && t.wins.Length == 8 && t.cup >= 0 && t.cup < Cups.Length && t.day >= 0 && t.day < 4 && t.opp > 0 && t.opp < 8 ? t : null; }
            catch (Exception) { return null; }
        }
    }
}
