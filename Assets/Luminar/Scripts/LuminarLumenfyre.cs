using System;
using System.Collections.Generic;
using System.Linq;

// LUMENFYRE: Zak's board game (the 2D game's own table, index.html "const LF": its board, its rules and its three
// opponents, taken as they are). A round board of five rings and twelve spokes, a castle at the north gate and one at the
// south; each host has seven men: the Torchbearer (bears the flame, cannot strike), a Guard Knight (+1 defence to friends
// beside him), a Faith Knight (he and friends beside him throw one failed die again), a Valor Knight (may move, then
// strike), the Templar (never has to stop beside a foe), and two Rangers (shoot two or three spaces along a clear way).
// Move one man or strike with one man, then it is his turn; you must stop when you step beside a foe. Strike and guard are
// dice: a 5 or a 6 counts, more strikes than guards and he falls; each friend beside the target adds a die (up to two).
// The Torchbearer can't be struck until a second man pins him; if he falls, his flame goes home to the man nearest his
// own castle. Carry your flame onto his castle's gate, be there still when your next turn comes, and light it.
// You are the south (owner 1, blue) and move first. Skill: 0 the Squire (often distracted), 1 the Knight (plays what looks
// best), 2 the Master (plays each good move out in his head before he touches a piece).
public static class Lumenfyre
{
    public const int RINGS = 5, SP = 12, N = 1 + RINGS * SP;
    public sealed class Cls { public int mv, atk, def; public Cls(int m, int a, int d) { mv = m; atk = a; def = d; } }
    public static readonly Dictionary<string, Cls> CL = new Dictionary<string, Cls> {
        { "Torch", new Cls(2, 0, 2) }, { "Valor", new Cls(2, 2, 1) }, { "Guard", new Cls(1, 1, 2) },
        { "Faith", new Cls(2, 1, 2) }, { "Templar", new Cls(2, 2, 2) }, { "Ranger", new Cls(2, 1, 1) } };
    public static readonly Dictionary<string, string> NAME = new Dictionary<string, string> {
        { "Torch", "Torchbearer" }, { "Valor", "Valor Knight" }, { "Guard", "Guard Knight" }, { "Faith", "Faith Knight" }, { "Templar", "Templar" }, { "Ranger", "Ranger" } };
    public static readonly Dictionary<string, string> RULE = new Dictionary<string, string> {
        { "Torch", "Bears your flame. Cannot strike." }, { "Valor", "May move, then strike." }, { "Guard", "Friends beside him: +1 defence." },
        { "Faith", "He and friends beside him: one re-roll." }, { "Templar", "Never has to stop beside a foe." }, { "Ranger", "Shoots 2 or 3 spaces, if the way is clear." } };
    public static int Id(int r, int p) => 1 + (r - 1) * SP + ((p % SP) + SP) % SP;
    public static readonly (int r, int p)[] Nodes;
    public static readonly List<int>[] Adj;
    public static readonly int[,] D;
    public static readonly int[] GOAL = { Id(RINGS, 0), Id(RINGS, 6) };
    static readonly (string cls, int r, int off)[] ROST = { ("Torch", 4, 0), ("Guard", 4, -1), ("Faith", 4, 1), ("Valor", 5, -1), ("Templar", 5, 1), ("Ranger", 5, -2), ("Ranger", 5, 2) };

    static Lumenfyre()
    {
        Nodes = new (int, int)[N]; Adj = new List<int>[N];
        for (int i = 0; i < N; i++) Adj[i] = new List<int>();
        Nodes[0] = (0, 0);
        for (int r = 1; r <= RINGS; r++) for (int p = 0; p < SP; p++) Nodes[Id(r, p)] = (r, p);
        void Link(int a, int b) { Adj[a].Add(b); Adj[b].Add(a); }
        for (int r = 1; r <= RINGS; r++) for (int p = 0; p < SP; p++) { Link(Id(r, p), Id(r, p + 1)); Link(Id(r, p), r == 1 ? 0 : Id(r - 1, p)); }
        D = new int[N, N];
        for (int s = 0; s < N; s++)
        {
            for (int i = 0; i < N; i++) D[s, i] = 99;
            D[s, s] = 0; var q = new Queue<int>(); q.Enqueue(s);
            while (q.Count > 0) { int x = q.Dequeue(); foreach (int y in Adj[x]) if (D[s, y] > D[s, x] + 1) { D[s, y] = D[s, x] + 1; q.Enqueue(y); } }
        }
    }

    public sealed class Unit { public int id, owner, node, arrived = -1; public string cls; public bool alive = true, torch; public Unit Copy() => (Unit)MemberwiseClone(); }
    public sealed class Game { public List<Unit> units = new List<Unit>(); public int turn = 1, n, winner = -1; public string how = ""; public int[] last; public Random rand; }
    public sealed class Act { public int u; public int to = -1, hit = -1; public bool light; }
    public sealed class Fight { public int[] A, B; public bool won; public int u, t; }

    public static Game NewGame(int seed)
    {
        var g = new Game { rand = new Random(seed) };
        foreach (int o in new[] { 0, 1 }) foreach (var (cls, r, off) in ROST) g.units.Add(new Unit { id = g.units.Count, owner = o, cls = cls, node = Id(r, o * 6 + off), torch = cls == "Torch" });
        return g;
    }
    public static Unit At(Game s, int n) => s.units.FirstOrDefault(u => u.alive && u.node == n);
    static IEnumerable<Unit> Foes(Game s, Unit u) => s.units.Where(e => e.alive && e.owner != u.owner);
    static bool Engaged(Game s, Unit u, int n) => u.cls != "Templar" && Adj[n].Any(y => { var e = At(s, y); return e != null && e.owner != u.owner; });

    public static List<int> Moves(Game s, Unit u)
    {
        var res = new List<int>(); var q = new Queue<(int, int)>(); var seen = new HashSet<int> { u.node }; q.Enqueue((u.node, 0));
        while (q.Count > 0)
        {
            var (x, d) = q.Dequeue();
            if (d == CL[u.cls].mv || (x != u.node && Engaged(s, u, x))) continue;
            foreach (int y in Adj[x]) if (!seen.Contains(y) && At(s, y) == null) { seen.Add(y); q.Enqueue((y, d + 1)); if (y != GOAL[u.owner]) res.Add(y); }
        }
        return res;
    }
    static int Shot(Game s, int a, int b)   // an arrow's path must be clear
    {
        var q = new Queue<(int, int)>(); var seen = new HashSet<int> { a }; q.Enqueue((a, 0));
        while (q.Count > 0)
        {
            var (x, d) = q.Dequeue(); if (d >= 3) continue;
            foreach (int y in Adj[x]) if (!seen.Contains(y)) { seen.Add(y); if (y == b) return d + 1; if (At(s, y) == null) q.Enqueue((y, d + 1)); }
        }
        return 99;
    }
    public static List<Unit> Targets(Game s, Unit u, int from = -1)
    {
        if (from < 0) from = u.node;
        if (CL[u.cls].atk == 0) return new List<Unit>();
        int f = from;
        return Foes(s, u).Where(t =>
        {
            int d = D[f, t.node];
            if (!(d == 1 || (u.cls == "Ranger" && d >= 2 && Shot(s, f, t.node) <= 3))) return false;
            if (t.cls != "Torch") return true;
            return s.units.Any(e => e.alive && e != u && e.owner == u.owner && D[e.node, t.node] == 1);   // the Torchbearer is safe until a second piece pins him
        }).ToList();
    }
    static bool Blessed(Game s, Unit x) => s.units.Any(f => f.alive && f.cls == "Faith" && f.owner == x.owner && (f == x || D[f.node, x.node] == 1));
    public static (int a, int d, int fl, int sh, bool ba, bool bd) Dice(Game s, Unit u, Unit t)
    {
        int fl = Math.Min(2, s.units.Count(f => f.alive && f != u && f.owner == u.owner && CL[f.cls].atk > 0 && D[f.node, t.node] == 1));
        int sh = s.units.Any(g => g.alive && g != t && g.cls == "Guard" && g.owner == t.owner && D[g.node, t.node] == 1) ? 1 : 0;
        return (CL[u.cls].atk + fl, CL[t.cls].def + sh, fl, sh, Blessed(s, u), Blessed(s, t));
    }
    static double Bin(int n, int k) { double c = 1; for (int i = 0; i < k; i++) c = c * (n - i) / (i + 1); return c * Math.Pow(1.0 / 3, k) * Math.Pow(2.0 / 3, n - k); }
    static double[] Dist(int n, bool b) { var p = new double[n + 2]; for (int k = 0; k <= n; k++) { double q = Bin(n, k); if (b && k < n) { p[k] += q * 2 / 3; p[k + 1] += q / 3; } else p[k] += q; } return p; }
    static readonly Dictionary<string, double> memo = new Dictionary<string, double>();
    public static double Odds(int a, int d, bool ba = false, bool bd = false)
    {
        string key = a + "/" + d + (ba ? "b" : "") + "/" + (bd ? "b" : "");
        if (memo.TryGetValue(key, out double m)) return m;
        var A = Dist(a, ba); var B = Dist(d, bd); double s = 0;
        for (int h = 0; h < A.Length; h++) for (int x = 0; x < B.Length; x++) if (h > x) s += A[h] * B[x];
        return memo[key] = s;
    }
    static bool CanLight(int n, Unit u) => u.torch && u.node == GOAL[1 - u.owner] && u.arrived != n;
    public static bool Lightable(Game s, Unit u) => CanLight(s.n + 1, u);
    static Fight DoFight(Game s, Unit u, Unit t)
    {
        var q = Dice(s, u, t);
        int[] Roll(int n) { var r = new int[n]; for (int i = 0; i < n; i++) r[i] = 1 + s.rand.Next(6); return r; }
        int[] A = Roll(q.a), B = Roll(q.d);
        foreach (var (r, x) in new[] { (A, u), (B, t) })
            if (Blessed(s, x)) { int i = Array.FindIndex(r, v => v < 5); if (i >= 0) r[i] = 1 + s.rand.Next(6); }   // one failed die thrown again
        bool won = A.Count(v => v > 4) > B.Count(v => v > 4);
        if (won)
        {
            t.alive = false;
            if (t.torch)
            {
                t.torch = false;
                var h = s.units.Where(x => x.alive && x.owner == t.owner).OrderBy(x => D[x.node, GOAL[t.owner]]).FirstOrDefault();
                if (h != null) h.torch = true;
            }
        }
        return new Fight { A = A, B = B, won = won, u = u.id, t = t.id };
    }
    // a Valor Knight may move and then strike; anyone else does one or the other; null passes
    public static Fight Play(Game s, Act act)
    {
        if (s.winner >= 0) return null;
        if (act == null) { s.n++; s.last = null; s.turn = 1 - s.turn; return null; }
        var u = s.units[act.u]; Fight outF = null; s.n++; s.last = null;
        if (act.light) { s.winner = u.owner; s.how = "flame"; return null; }
        if (act.to >= 0) { s.last = new[] { u.node, act.to }; u.node = act.to; u.arrived = s.n; }
        if (act.hit >= 0) outF = DoFight(s, u, s.units[act.hit]);
        if (!s.units.Any(x => x.alive && x.owner != u.owner)) { s.winner = u.owner; s.how = "field"; }
        s.turn = 1 - s.turn;
        return outF;
    }

    static double Threat(Game s, Unit me, int n)
    {
        double t = 0;
        foreach (var e in Foes(s, me)) { var c = CL[e.cls]; if (c.atk > 0 && D[e.node, n] <= c.mv + (e.cls == "Ranger" ? 3 : 1)) t += Odds(c.atk, CL[me.cls].def); }
        return t;
    }
    static Act Weigh(Game s, int skill, List<(Act a, double v)> all = null)
    {
        int me = s.turn, mine = GOAL[me], his = GOAL[1 - me];
        var carr = s.units.FirstOrDefault(u => u.alive && u.torch && u.owner == me);
        var ec = s.units.FirstOrDefault(u => u.alive && u.torch && u.owner != me);
        (Act a, double v)? best = null;
        void Put(Act a, double v) { v += s.rand.NextDouble() * (skill > 0 ? 6 : 420); all?.Add((a, v)); if (best == null || v > best.Value.v) best = (a, v); }
        foreach (var u in s.units.ToList())
        {
            if (!u.alive || u.owner != me) continue;
            if (Lightable(s, u)) return new Act { u = u.id, light = true };
            double Val(int from, Unit t) { int o = u.node; u.node = from; var q = Dice(s, u, t); u.node = o; return 100 * Odds(q.a, q.d, q.ba, q.bd) * (t.torch ? 60 : 10); }
            double Pos(int n)
            {
                if (u.torch) return -30 * D[n, his] - 60 * Threat(s, u, n) + (n == his ? 200 : 0);
                double v = 0;
                if (ec != null)
                {
                    int ur = 1 + Math.Max(0, 6 - D[ec.node, mine]);
                    v -= 7 * ur * Math.Max(0, D[n, ec.node] - (u.cls == "Ranger" ? 2 : 1));
                    if (D[ec.node, n] + D[n, mine] == D[ec.node, mine] && D[ec.node, n] <= 3) v += 6 * ur;
                    if (D[n, ec.node] == 1) v += Adj[ec.node].Any(y => { var f = At(s, y); return f != null && f != u && f.owner == me; }) ? 40 : 15;
                }
                if (carr != null) v -= 3 * Math.Max(0, D[n, carr.node] - 1);
                v -= 10 * Threat(s, u, n) / (u.cls == "Guard" ? 2 : 1);
                v += 2 * Adj[n].Count(y => { var f = At(s, y); return f != null && f != u && f.owner == me; });
                var F = Foes(s, u).ToList(); if (F.Count > 0) v -= 2 * F.Min(e => D[n, e.node]);
                return v;
            }
            foreach (var t in Targets(s, u)) Put(new Act { u = u.id, hit = t.id }, Val(u.node, t));
            double here = Pos(u.node);
            foreach (int to in Moves(s, u))
            {
                int hit = -1; double bv = 0;
                if (u.cls == "Valor") { int o = u.node; u.node = to; foreach (var t in Targets(s, u)) { double v = Val(to, t); if (v > bv) { bv = v; hit = t.id; } } u.node = o; }
                Put(new Act { u = u.id, to = to, hit = hit }, Pos(to) - here + bv);
            }
        }
        return best?.a;
    }
    static Game Copy(Game s) => new Game { units = s.units.Select(u => u.Copy()).ToList(), turn = s.turn, n = s.n, winner = s.winner, rand = s.rand };
    static double Stand(Game s, int me)
    {
        if (s.winner >= 0) return s.winner == me ? 1 : 0;
        double v = 0;
        foreach (int o in new[] { 0, 1 })
        {
            int k = o == me ? 1 : -1;
            foreach (var u in s.units) if (u.alive && u.owner == o)
            {
                v += k * (u.cls == "Torch" ? 1 : u.cls == "Guard" ? 1.1 : u.cls == "Templar" ? 1.5 : u.cls == "Valor" ? 1.1 : 1);
                if (u.torch) v += k * (10 - D[u.node, GOAL[1 - o]]) * .35;
            }
        }
        return 1 / (1 + Math.Exp(-v * .55));
    }
    public static Act Choose(Game s, int skill)
    {
        if (skill != 2) return Weigh(s, skill);
        var all = new List<(Act a, double v)>(); var quick = Weigh(s, 1, all);
        if (quick == null || quick.light || all.Count < 2) return quick;
        all.Sort((a, b) => b.v.CompareTo(a.v));
        int me = s.turn; Act best = null; double bv = double.MinValue;
        foreach (var c in all.Take(8))
        {
            double v = 0;
            for (int i = 0; i < 14; i++) { var g = Copy(s); Play(g, c.a); for (int k = 0; k < 10 && g.winner < 0; k++) Play(g, Weigh(g, 1)); v += Stand(g, me); }
            if (v > bv) { bv = v; best = c.a; }
        }
        return best;
    }
}
