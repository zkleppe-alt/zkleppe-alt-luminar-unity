using System;
using System.Collections.Generic;

// The steeplechase's rules (the browser's race.js, KLK's "THE STEEPLECHASE"), in metres and seconds and apart from
// anything on screen, so a whole race can be ridden out thousands of times and checked. Zak wanted it winnable: in the
// browser the rivals ran at or above your top speed on the Royal Park, so only a near-perfect rider ever won. Here the
// rivals are set so a rider who keeps a decent rhythm and clears most fences wins, and a careless one comes in behind.
//   The horse follows the turf by itself; you pick your lane (to pass, or to tuck in behind a rival and draft).
//   URGE once a stride, on the beat (the gold mark in the green): a burst of speed for a little breath.
//   Ease off (don't urge) and the breath comes back; ride close behind a rival and it comes back twice as fast.
//   JUMP as you cross the white take-off line before each fence. Miss it and he refuses, or splashes through the water,
//   or stumbles in the ditch.
// The Royal Park: three laps, five fences (hedge, rails, water, hedge, rails), round the park under Stormgate's walls.
public static class LuminarRaceRules
{
    public sealed class Mount
    {
        public string id, name, blurb, coat; public float speed, stamina, jump;
        public Mount(string i, string n, string b, string c, float s, float st, float j) { id = i; name = n; blurb = b; coat = c; speed = s; stamina = st; jump = j; }
        public float Top => 16.6f + 3.4f * speed;                      // m/s (the mounts closer together than the browser's, so each is a fair choice)
        public float Stride => 0.62f - 0.08f * speed;              // seconds a stride
        public float JumpWindow => 0.16f + 0.12f * jump;           // seconds either side of the take-off line
    }
    public static readonly Mount[] Horses = {
        new Mount("tempest", "Tempest", "swift", "#3a4a6a", 0.9f, 0.5f, 0.6f),
        new Mount("ember", "Ember", "quick off the gate", "#8a3a20", 0.72f, 0.82f, 0.7f),
        new Mount("psalm", "Psalm", "sure over fences", "#d8d0c0", 0.7f, 0.62f, 0.96f),
        new Mount("raven", "Raven", "relentless", "#2a2430", 0.84f, 0.86f, 0.5f) };
    // your companion, once it has grown to its final form, can carry you instead
    public static Mount Companion(string line) =>
        line == "faithful" ? new Mount("own", "your Lion", "your lion", "#d8a050", 0.86f, 0.7f, 0.74f) :
        line == "grace" ? new Mount("own", "your Great Dove", "your great dove", "#eeeef4", 0.72f, 0.8f, 1f) :
        line == "steadfast" ? new Mount("own", "your Sea Dragon", "your sea dragon", "#2a7a74", 0.66f, 1f, 0.7f) : null;

    // ---------- the course ----------
    public sealed class Course
    {
        public readonly List<float> x = new List<float>(), z = new List<float>(), dist = new List<float>(), rad = new List<float>();
        public float len, width = 11f, takeoff = 2.9f; public int laps = 3;
        public (float d, string kind)[] jumps;
        public (float x, float z, float r) pond;
        public (float x, float z, float ang, int i) At(float d)
        {
            d = ((d % len) + len) % len; int lo = 0, hi = x.Count;
            while (hi - lo > 1) { int m = (lo + hi) >> 1; if (dist[m] <= d) lo = m; else hi = m; }
            int nx = (lo + 1) % x.Count; float t = (d - dist[lo]) / Math.Max(1e-4f, dist[lo + 1] - dist[lo]);
            return (x[lo] + (x[nx] - x[lo]) * t, z[lo] + (z[nx] - z[lo]) * t, (float)Math.Atan2(z[nx] - z[lo], x[nx] - x[lo]), lo);
        }
    }
    static readonly float[,] RoyalPark = { { 620, 1560 }, { 1080, 1620 }, { 1480, 1500 }, { 1600, 1160 }, { 1440, 840 }, { 1060, 760 }, { 700, 840 }, { 500, 1160 } };
    public static Course RoyalParkCourse()
    {
        var c = new Course(); const float S = 0.12f, cx = 1050f, cz = 1180f; int n = RoyalPark.GetLength(0);
        for (int i = 0; i < n; i++)
            for (int k = 0; k < 24; k++)
            {
                float t = k / 24f, t2 = t * t, t3 = t2 * t;
                float P(int j, int a) => RoyalPark[((i + j) % n + n) % n, a];
                float X(int a) => 0.5f * ((2 * P(0, a)) + (-P(-1, a) + P(1, a)) * t + (2 * P(-1, a) - 5 * P(0, a) + 4 * P(1, a) - P(2, a)) * t2 + (-P(-1, a) + 3 * P(0, a) - 3 * P(1, a) + P(2, a)) * t3);
                c.x.Add((X(0) - cx) * S); c.z.Add(-(X(1) - cz) * S);   // (the browser's y runs down the screen: north is -y)
            }
        c.dist.Add(0f);
        for (int i = 1; i <= c.x.Count; i++) { int a = i - 1, b = i % c.x.Count; c.dist.Add(c.dist[a] + (float)Math.Sqrt((c.x[b] - c.x[a]) * (c.x[b] - c.x[a]) + (c.z[b] - c.z[a]) * (c.z[b] - c.z[a]))); }
        c.len = c.dist[c.x.Count];
        int N = c.x.Count; var r = new float[N];
        for (int i = 0; i < N; i++)
        {
            int a = (i - 2 + N) % N, d = (i + 2) % N;
            float ab = Dist(c, a, i), bc = Dist(c, i, d), ca = Dist(c, a, d);
            float ar = Math.Abs((c.x[i] - c.x[a]) * (c.z[d] - c.z[a]) - (c.z[i] - c.z[a]) * (c.x[d] - c.x[a])) / 2f;
            r[i] = ar < 1e-6f ? 1e6f : ab * bc * ca / (4f * ar);
        }
        for (int i = 0; i < N; i++) { float m = 1e6f; for (int j = 0; j <= 6; j++) m = Math.Min(m, r[(i + j) % N]); c.rad.Add(m); }
        c.jumps = new[] { (0.1f * c.len, "hedge"), (0.3f * c.len, "rails"), (0.5f * c.len, "water"), (0.7f * c.len, "hedge"), (0.88f * c.len, "rails") };
        c.pond = ((1050f - cx) * S, -(1180f - cz) * S, 130f * S);
        return c;
    }
    static float Dist(Course c, int a, int b) => (float)Math.Sqrt((c.x[b] - c.x[a]) * (c.x[b] - c.x[a]) + (c.z[b] - c.z[a]) * (c.z[b] - c.z[a]));

    // ---------- the riders ----------
    public sealed class Rider
    {
        public Mount mount; public float prog, lane, v, stamina = 1f, phase, sinceUrge = 9f, air, stagger; public bool tired, finished, draft; public int place, lastTap = -1;
        public float pace, laneBase; public float finishTime;
        public readonly HashSet<string> jumped = new HashSet<string>();
        public int perfect, good, broke, clean, untidy, refused;
    }
    public enum Beat { Perfect, Good, Broke, Tired, Again }
    public const float Perfect = 0.11f, Good = 0.24f;

    // two races on the Royal Park. The rivals' paces (m/s) were set by riding each race out with model riders
    // (Tools/story/race_odds_check.cs): the Novice Plate a first-timer wins more often than not; the King's Cup wants a good,
    // steady rhythm and clean fences (a good rider wins it about half the time or better, a great one nearly always).
    public sealed class Race { public string name, says; public float[] pace; public int gold1, gold2, gold3, xp; public Race(string n, string s, float[] p, int g1, int g2, int g3, int x) { name = n; says = s; pace = p; gold1 = g1; gold2 = g2; gold3 = g3; xp = x; } }
    public static readonly Race[] Races = {
        new Race("The Novice Plate", "For riders new to the park. Three laps, five fences, and a kindly field.", new[] { 15.2f, 15.8f, 16.4f }, 80, 40, 20, 40),
        new Race("The King's Cup", "The great race of the year. The best horses in the realm, and the King watching.", new[] { 16.9f, 17.5f, 18.1f }, 250, 140, 75, 100) };
    public static float[] RivalPace = Races[0].pace;

    public static Beat Urge(Rider r)
    {
        int cyc = (int)Math.Floor(r.phase); float f = r.phase - cyc, e = Math.Min(f, 1f - f); int tgt = f > 0.5f ? cyc + 1 : cyc;
        if (tgt == r.lastTap) return Beat.Again;
        r.lastTap = tgt; r.sinceUrge = 0f;
        if (r.tired || r.stamina < 0.03f) return Beat.Tired;
        float T = r.mount.Top, cost = r.draft ? 0.5f : 1f; Beat b;
        if (e > Good) { r.v *= 0.97f; r.stamina = Math.Max(0f, r.stamina - 0.03f * cost); r.broke++; b = Beat.Broke; }
        else if (e <= Perfect) { r.v = Math.Min(T * 1.18f, r.v + T * 0.15f); r.stamina = Math.Max(0f, r.stamina - 0.045f * cost); r.perfect++; b = Beat.Perfect; }
        else { r.v = Math.Min(T * 1.18f, r.v + T * 0.10f); r.stamina = Math.Max(0f, r.stamina - 0.05f * cost); r.good++; b = Beat.Good; }
        if (r.stamina <= 0.0001f) r.tired = true;
        return b;
    }

    // the next fence ahead not yet taken (its distance along the whole race, and its key)
    public static (float d, string kind, string key)? NextFence(Course c, Rider r, float lim)
    {
        (float, string, string)? best = null; float bd = 1e9f;
        foreach (var j in c.jumps)
        {
            float lapBase = (float)Math.Floor(r.prog / c.len) * c.len, d = lapBase + j.d; if (d < r.prog - 1f) d += c.len;
            string key = j.kind + ":" + j.d.ToString("0") + ":" + (int)Math.Floor(d / c.len);
            if (r.jumped.Contains(key)) continue;
            float ahead = d - r.prog; if (ahead < bd && ahead < lim) { bd = ahead; best = (d, j.kind, key); }
        }
        return best;
    }
    public enum Leap { Perfect, Clean, Early, Late, Nothing }
    public static Leap Jump(Course c, Rider r)
    {
        if (r.air > 0f) return Leap.Nothing;
        var J = NextFence(c, r, 17f); r.air = 0.45f;
        if (J == null) { r.air = 0.32f; r.stamina = Math.Max(0f, r.stamina - 0.02f); return Leap.Nothing; }
        float e = ((J.Value.d - c.takeoff) - r.prog) / Math.Max(4f, r.v), win = r.mount.JumpWindow;
        if (Math.Abs(e) <= win * 0.45f) { r.jumped.Add(J.Value.key); r.v *= 1.05f; r.clean++; return Leap.Perfect; }
        if (Math.Abs(e) <= win) { r.jumped.Add(J.Value.key); r.clean++; return Leap.Clean; }
        if (e > 0) { r.v *= 0.85f; r.untidy++; return Leap.Early; }          // (the fence still to come: jump again)
        r.jumped.Add(J.Value.key); r.v *= 0.75f; r.untidy++; return Leap.Late;
    }

    // one step for the knight's horse: returns what happened at a fence, if anything ("refused", "splash", "ditch")
    public static string Step(Course c, Rider me, List<Rider> rivals, float laneWant, bool steering, float dt)
    {
        float T = me.mount.Top;
        float lim = c.width / 2f - 1.2f;
        if (!(me.air > 0f || me.stagger > 0f)) me.lane = Math.Max(-lim, Math.Min(lim, me.lane + (laneWant - me.lane) * Math.Min(1f, dt * 4f)));
        me.draft = false;
        foreach (var rv in rivals) { float gap = rv.prog - me.prog; if (gap > 1f && gap < 6f && Math.Abs(rv.lane - me.lane) < 1.8f) { me.draft = true; break; } }
        me.sinceUrge += dt;
        if (me.sinceUrge > 0.6f) me.stamina = Math.Min(1f, me.stamina + dt * 0.14f * (0.6f + 0.8f * me.mount.stamina) * (me.draft ? 2f : 1f));
        if (me.tired && me.stamina >= 0.3f) me.tired = false;
        float cruise = T * (me.tired ? 0.72f : 0.8f) * (steering ? 0.98f : 1f) * (me.draft ? 1.04f : 1f);
        if (me.stagger > 0f) { me.stagger -= dt; cruise *= 0.5f; }
        me.v += (cruise - me.v) * Math.Min(1f, dt * (me.v > cruise ? 0.9f : 0.7f));
        me.phase += dt / me.mount.Stride; if (me.air > 0f) me.air -= dt;
        float was = me.prog; me.prog += me.v * dt;
        string hit = null;
        foreach (var j in c.jumps)
        {
            float d = (float)Math.Floor(was / c.len) * c.len + j.d; string key = j.kind + ":" + j.d.ToString("0") + ":" + (int)Math.Floor(d / c.len);
            if (was < d - 0.5f && me.prog >= d - 0.5f && !me.jumped.Contains(key))
            {
                me.jumped.Add(key);
                if (me.air > 0f) { me.clean++; continue; }   // (aloft anyway: over it)
                me.refused++;
                if (j.kind == "water") { me.v *= 0.5f; hit = "splash"; }
                else if (j.kind == "ditch") { me.v *= 0.55f; hit = "ditch"; }
                else { me.v *= 0.45f; me.stagger = 0.4f; hit = "refused"; }
            }
        }
        // the rivals: they keep their pace, ease off for tight turns, take every fence a little slower
        for (int i = 0; i < rivals.Count; i++)
        {
            var r = rivals[i]; if (r.finished) continue;
            var p = c.At(r.prog); float cap = 1.6f * (c.rad[p.i] + c.width * 0.35f);
            r.v += (Math.Min(r.pace, cap) - r.v) * Math.Min(1f, dt * 0.8f);
            float rw = r.prog; r.prog += r.v * dt; r.phase += dt / 0.56f; if (r.air > 0f) r.air -= dt;
            foreach (var j in c.jumps) { float d = (float)Math.Floor(rw / c.len) * c.len + j.d; if (rw < d - c.takeoff && r.prog >= d - c.takeoff) { r.air = 0.45f; r.v *= 0.94f; } }
            if (Math.Abs(r.prog - me.prog) < 1.6f && Math.Abs(r.lane - me.lane) < 1.4f && r.air <= 0f && me.air <= 0f) { me.v *= 0.985f; r.v *= 0.985f; me.lane += me.lane > r.lane ? 0.05f : -0.05f; }
        }
        return hit;
    }
    public static List<Rider> Field(Mount mine, out Rider me)
    {
        me = new Rider { mount = mine, prog = -6f, lane = 2.2f };
        var rivals = new List<Rider>(); float[] start = { -2f, -2f, -6f }; float[] lanes = { -2.4f, 2.6f, -3.6f }; int k = 0;
        foreach (var h in Horses) { if (h.id == mine.id || k >= 3) continue; rivals.Add(new Rider { mount = h, prog = start[k], lane = lanes[k], laneBase = lanes[k], pace = RivalPace[k] }); k++; }
        return rivals;
    }
}
