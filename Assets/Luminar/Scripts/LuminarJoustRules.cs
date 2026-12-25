using System;

// The joust's rules, apart from anything on screen. Kept in step with Web/joust/rules.js, line for line: what's tuned on the
// phone is what plays here. (Zak: in the browser game the joust was near impossible to win. The rules are played out by
// thousands of model riders to see that each opponent can be beaten, and gets harder fairly.)
//   SPUR   while the horses gather, a beat comes round every 0.62 s. Spur on it and he runs faster: a harder blow.
//   LANCE  hold to lower it, move to aim, let go to drive it home. Let go as the horses' heads meet for the best blow. Hold on
//          and it still lands, only weaker. Held down too long, the arm tires and the point wanders.
//   GUARD  his lance comes in high, level or low. Put your shield where it's going and it glances off.
// Every blow has a strength from 0 to about 1: where it struck x when you drove it x how fast you rode. It earns points (1 on
// the shield, 2 a good blow, 3 a broken lance) and shakes him in the saddle. Shake him right out and the bout is yours at
// once; otherwise, after three passes, the points decide.
public static class LuminarJoustRules
{
    public sealed class Foe { public string id, name, says, col, second, coat; public double seat, sway, lo, hi, read, feint, turn, shift; public bool helm; public int gold, xp; }
    public static readonly Foe[] Foes = {
        new Foe { id = "quintain", name = "The quintain", says = "A shield on a post, for practice. It won't hit back.", seat = 9, sway = 0, lo = 0, hi = 0, read = 60, feint = 0, turn = 0, shift = 0, col = "#b08850", second = "#7a5830", coat = "bay" },
        new Foe { id = "bart", name = "Squire Bartholomew", says = "Brave, keen, and a little afraid of his own horse.", seat = 0.92, sway = 0.03, lo = 0.28, hi = 0.72, read = 46, feint = 0, turn = 0, shift = 0, col = "#4a7a3a", second = "#f0e4b8", coat = "bay", gold = 20, xp = 30 },
        new Foe { id = "percival", name = "Ser Percival", says = "Steady in the saddle. He lands what he aims at, mostly.", seat = 1.15, sway = 0.05, lo = 0.62, hi = 1.10, read = 36, feint = 0, turn = 0, shift = 0.55, helm = true, col = "#2a4a9a", second = "#f0f0f0", coat = "grey", gold = 40, xp = 50 },
        new Foe { id = "cordelia", name = "Dame Cordelia", says = "The quickest lance in Stormgate. Watch her point: she changes her mind.", seat = 1.24, sway = 0.08, lo = 0.88, hi = 1.26, read = 30, feint = 0.5, turn = 15, shift = 0.8, helm = true, col = "#7a2a6a", second = "#f0c8d8", coat = "chestnut", gold = 70, xp = 70 },
        new Foe { id = "champion", name = "The Grand Champion", says = "Undefeated these five summers. They say no one has ever put him in the sand.", seat = 1.4, sway = 0.09, lo = 1.06, hi = 1.40, read = 26, feint = 0.6, turn = 12, shift = 0.9, helm = true, col = "#c8a030", second = "#201c24", coat = "black", gold = 150, xp = 120 } };

    public sealed class Lance { public string id, name, note, wood; public double power, quick, steady; public int stars; }
    public static readonly Lance[] Lances = {
        new Lance { id = "ash", name = "Ash lance", note = "The herald's own. Sound and honest.", power = 1, quick = 1, steady = 1, stars = 0, wood = "#e4d8bc" },
        new Lance { id = "pine", name = "Pine lance", note = "Light. Comes down fast and holds steady, but strikes softer.", power = 0.94, quick = 1.5, steady = 0.6, stars = 2, wood = "#efe0b4" },
        new Lance { id = "oak", name = "Oak lance", note = "Heavy. Slow to lower and tiring to hold, but it lands like a gate.", power = 1.1, quick = 0.7, steady = 1.35, stars = 5, wood = "#9a6c40" },
        new Lance { id = "gilded", name = "The Champion's lance", note = "Gilded cedar. Strong, quick and true.", power = 1.06, quick = 1.2, steady = 0.8, stars = 9, wood = "#f0c850" } };
    public sealed class Cloth { public string id, name, a, b; public int stars; }
    public static readonly Cloth[] Cloths = {
        new Cloth { id = "blue", name = "Knight's blue", a = "#24489a", b = "#e0b040", stars = 0 }, new Cloth { id = "red", name = "Red and white", a = "#a82424", b = "#f0ece0", stars = 1 }, new Cloth { id = "green", name = "Forest green", a = "#2e6a38", b = "#e8dcb0", stars = 3 },
        new Cloth { id = "black", name = "Black and gold", a = "#22222a", b = "#e0b040", stars = 6 }, new Cloth { id = "white", name = "White and crimson cross", a = "#f2efe6", b = "#b01c28", stars = 8 }, new Cloth { id = "royal", name = "Royal purple", a = "#5a2a82", b = "#ffd860", stars = 11 } };
    static readonly (int n, string name)[] Ranks = { (0, "Newcomer to the lists"), (2, "Squire of the lists"), (4, "Knight of the lists"), (7, "Lance of Stormgate"), (10, "Terror of the tilt"), (12, "Champion of champions") };
    public static string Rank(int stars) { string r = Ranks[0].name; foreach (var q in Ranks) if (stars >= q.n) r = q.name; return r; }
    public static readonly string[] Stars = { "Win the bout", "Put them in the sand", "Win, breaking two lances in the bout" };

    public const double Run = 104, Beat = 0.62, SlowAt = 30, Slow = 0.36, Boss = 0.15, Shield = 0.42, Helm = 0.16, HelmY = 0.62, SpurTo = 44, GoldNear = 0.9, GoldFar = 4.6, GreenNear = 0.2, GreenFar = 9.0;
    static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;

    public struct Input { public bool hold; public double dx, dy; public int guard; }
    public sealed class Drive { public string when, at; public double gap; }
    public struct Blow { public double P, H; public int pts, hp; public string at, when; public bool turned, foeFell, iFell; }

    public sealed class Bout
    {
        public readonly Foe f; public readonly bool practice; public readonly Lance L; readonly Func<double> r;
        public int pass, mine, his, turned, broke, guard, aim, show, shieldTo, good; public double mySeat = 100, foeSeat = 100, gap, t, v, hv, cap, low, held, ax, ay, sh, force, ph, shiftAt, wx, wy, lastSpur; public bool over, won, met; public Drive let; public Blow last;
        public Bout(int foe, int lance, Func<double> rnd) : this(Foes[foe], lance, rnd) { }
        public Bout(Foe who, int lance, Func<double> rnd) { f = who; practice = who == Foes[0]; L = Lances[lance]; r = rnd; Next(); }
        public void Next()
        {
            pass++; gap = practice ? Run / 2 : Run; t = 0; v = 0; hv = 0; cap = 9.5; good = 0; low = 0; held = 0; ax = r() < 0.5 ? -0.55 : 0.55; ay = -0.35; guard = 1; let = null; met = false; lastSpur = -9; wx = wy = 0;
            if (pass > 1) { mySeat = Math.Min(100, mySeat + 12); foeSeat = Math.Min(100, foeSeat + 12); }
            aim = (int)Math.Floor(r() * 3); show = aim; if (r() < f.feint) show = (aim + 1 + (int)Math.Floor(r() * 2)) % 3;   // a feint: the point shows one way, then turns
            shieldTo = r() < f.shift ? (r() < 0.5 ? 0 : 2) : 1; shiftAt = 26 - r() * 10; sh = 0; force = f.lo + (f.hi - f.lo) * r(); ph = r() * 6;
        }
        // where his shield is just now, about the middle of his chest (x: to your right)
        public void ShieldAt(out double x, out double y) { x = Math.Sin(t * 1.7 + ph) * f.sway; y = Math.Sin(t * 1.2 + ph * 2) * f.sway * 0.6 + sh; }
        public int Tell => practice || gap > f.read ? -1 : gap < f.turn || show == aim ? aim : show;   // what his point shows: 0 low, 1 level, 2 high, -1 nothing yet
        public double Pace => gap < SlowAt && !met ? Slow + (1 - Slow) * Clamp((gap - 22) / 8, 0, 1) : 1;
        public double BeatAt => t / Beat % 1;
        public bool CanSpur => gap > SpurTo * (practice ? 0.5 : 1);
        public int Spur()   // how near the beat: 2 on it, 1 near, 0 off, -1 not now
        { if (!CanSpur || t - lastSpur < 0.25) return -1; lastSpur = t; double b = BeatAt, off = Math.Min(b, 1 - b) * Beat; int q = off < 0.10 ? 2 : off < 0.18 ? 1 : 0; cap = Clamp(cap + (q == 2 ? 0.95 : q == 1 ? 0.5 : -0.3), 8.5, 14); if (q == 2) good++; return q; }
        public void Step(double real, Input i)
        {
            if (met) return; double dt = real * Pace; t += dt; v += Clamp(cap - v, -4 * dt, 5 * dt); if (!practice) hv += Clamp(10.5 - hv, -4 * dt, 5 * dt); guard = i.guard;
            if (i.hold && let == null) { low = Math.Min(1, low + real * 1.5 * L.quick); held += real; } else if (let == null) { low = Math.Max(0, low - real * 2); held = Math.Max(0, held - real * 1.5); }
            double tire = Clamp(held - 4.5, 0, 3) / 3 * 0.12 * L.steady; wx = Math.Sin(t * 2.3) * tire; wy = Math.Sin(t * 3.1 + 1) * tire;
            if (let == null) { ax = Clamp(ax + i.dx, -0.7, 0.7); ay = Clamp(ay + i.dy, -0.6, 0.95); }
            ShieldAt(out double sx, out double sy); double ox = sx - ax, oy = sy - ay;   // near his shield, a still hand settles toward its middle (and only then: the point never wanders off by itself)
            if (let == null && i.hold && ox * ox + oy * oy < 0.12 && Math.Abs(i.dx) + Math.Abs(i.dy) < 0.25 * real) { double st = 1 - Math.Exp(-1.5 * real); ax += ox * st; ay += oy * st; }
            if (gap < shiftAt) sh += Clamp((shieldTo - 1) * 0.24 - sh, -0.35 * dt * 2, 0.35 * dt * 2);
            gap -= (v + hv) * dt; if (gap <= 0) Meet();
        }
        public string Where() { ShieldAt(out double sx, out double sy); double x = ax + wx, y = ay + wy, m = Math.Sqrt((x - sx) * (x - sx) + (y - sy) * (y - sy)), h = Math.Sqrt(x * x + (y - HelmY) * (y - HelmY)); return f.helm && h < Helm ? "helm" : m < Boss ? "boss" : m < Shield ? "shield" : "miss"; }
        public string Strike()   // he lets go: how well timed
        { if (let != null || met || low < 0.6) return null; if (gap > GreenFar) { low = 0.3; return "early"; } let = new Drive { when = gap >= GoldNear && gap <= GoldFar ? "gold" : gap >= GreenNear ? "green" : "late", at = Where(), gap = gap }; return let.when; }
        void Meet()
        {
            met = true; gap = 0; var l = let ?? new Drive { when = low > 0.75 ? "held" : "none", at = Where() };
            double place = l.at == "boss" ? 1 : l.at == "helm" ? 1.12 : l.at == "shield" ? 0.62 : 0, when = l.when == "gold" ? 1 : l.when == "green" ? 0.82 : l.when == "late" ? 0.6 : l.when == "held" ? 0.62 : 0, pace = 0.76 + 0.24 * Clamp((v - 8.5) / 5, 0, 1), P = place * when * pace * L.power;
            int pts = P >= 0.88 ? 3 : P >= 0.55 ? 2 : P > 0 ? 1 : 0; bool ok = guard == aim; double H = practice ? 0 : force * (ok ? 0.42 : guard == 1 || aim == 1 ? 0.85 : 1); int hp = H >= 0.80 ? 3 : H >= 0.52 ? 2 : H >= 0.17 ? 1 : 0;
            if (ok && !practice) turned++; if (pts == 3) broke++; mine += pts; his += hp; foeSeat = Math.Max(0, foeSeat - 58 * P / f.seat); mySeat = Math.Max(0, mySeat - 47 * H);
            last = new Blow { P = P, pts = pts, at = l.at, when = l.when, H = H, hp = hp, turned = ok && !practice, foeFell = foeSeat <= 0, iFell = mySeat <= 0 };
            if (practice) { over = true; won = pts > 0; }
            else if (last.foeFell || last.iFell) { over = true; won = last.foeFell && (!last.iFell || P >= H); if (last.foeFell && last.iFell) { if (won) last.iFell = false; else last.foeFell = false; } }
            else if (pass >= 3 && mine != his || pass >= 6) { over = true; won = mine > his; }
        }
        public bool Star(int i) => won && !practice && (i == 0 || (i == 1 ? last.foeFell : broke >= 2));
    }
}
