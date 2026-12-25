using System;
using System.Collections.Generic;

// Saltmere Point's surf, the rules alone (a port of the browser's engine/surf.js, with no Unity in it, so it can be
// played by a bot outside the game to check the tiers can be reached). LuminarSurf draws it and feeds it the pad.
//
// Everything is in the curl's frame: x along the wave (0 = the curl, + = down the line toward the shoulder, - = the
// broken whitewater behind it), z toward the shore (0 = the base of the face, F = the lip's line, s = 0 trough .. 1 lip),
// y up. The wave peels left to right, so to stay with the curl you must move down the line at about the peel speed.
//
// A set is five waves. Each: LINEUP (tap RIDE to paddle; fill the meter past half before the swell stands) → POP (tap
// RIDE as the ring closes into the green) → RIDE (the stick points the board: down the face for speed, up to the lip,
// back again; turns score; through the lip fast and you're in the AIR: RIDE spins 180°, hold STALL to grab, land facing
// down the line; on hollow waves hold STALL to sit in the barrel) → the wave ends, or the whitewater takes you.
// Tricks gather in a combo (×1..×5) that banks after a pause; a wipeout loses what isn't banked.
public class LuminarSurfRules
{
    public const int Waves = 5;
    public const float PI = (float)Math.PI, TAU = PI * 2f;

    public class Tier { public int min, gold, sp, xp; public string name, line, col; }
    public static readonly Tier[] Tiers =
    {
        new Tier { min = 5200, name = "✝ THE NARROW WAY", gold = 400, sp = 1, xp = 120, col = "#8ef0ff", line = "You walked where few dare ride." },
        new Tier { min = 3500, name = "🏆 GOLDEN BARREL", gold = 250, sp = 1, xp = 80, col = "#ffe04a", line = "The sea itself applauds." },
        new Tier { min = 2200, name = "🥈 SILVER CURL", gold = 120, sp = 0, xp = 50, col = "#cfd8e6", line = "A rider of real grace." },
        new Tier { min = 1200, name = "🥉 BRONZE CONCH", gold = 60, sp = 0, xp = 30, col = "#d89a5e", line = "The fishermen nod approvingly." },
        new Tier { min = 0, name = "🪵 DRIFTWOOD", gold = 25, sp = 0, xp = 12, col = "#9a8a78", line = "Even falling is practice." },
    };
    public static Tier TierFor(int score) { foreach (var t in Tiers) if (score >= t.min) return t; return Tiers[Tiers.Length - 1]; }
    public const string TrDrop = "DROP OF FAITH", TrCutback = "TURN OF REPENTANCE", TrAir = "ASCENSION AIR", TrLand = "STEADFAST LANDING", TrBarrel = "THE NARROW WAY", TrMissLip = "SEEK THE HEIGHTS";

    public struct Pad { public float x, y; public bool ride, stallHeld, stall; }   // ride/stall: pressed this frame; stallHeld: held
    public class Wave { public float A0, F, peel, life, dur; public bool hollow; }
    public class Air { public float t, y, vy, spin, spinT, grab; }
    public struct Trick { public string name, kind; public int pts; }
    public enum Phase { Lineup, Pop, Ride, Wipe, Fade, Results }

    public Wave W;
    public Phase phase;
    public int score, wavesRidden, bestTrick, barrelsMade;
    public float t, swell, paddle, popT, popRing, x, s, th, v, tube, tubeBank, comboT, speedPts, wipe, lipT, fadeT, resT;
    public bool stall, turnBottom, turnTop, turnBack;
    public Air air;
    public readonly List<Trick> combo = new List<Trick>();
    public float fallX, fallY, fallZ, fallVy;
    public Tier tier;
    // what to say on screen (the runtime shows the last one for a moment) and puffs of spray to throw
    public string lastCall; public string lastCallCol = "#f4f8ff"; public int callSerial;
    public Action<float, float, float, int> spray;   // x, y, z, how many (may be null)

    readonly Random rng;
    public LuminarSurfRules(int seed = 0) { rng = seed == 0 ? new Random() : new Random(seed); }
    float R() => (float)rng.NextDouble();
    static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    static float Clamp01(float v) => Clamp(v, 0f, 1f);
    static float AngD(float a) { a = (a + PI) % TAU; if (a < 0) a += TAU; return a - PI; }

    // ── the wave's shape ──
    public const float X0 = -40f, X1 = 60f;
    public float Ax(float xx)
    {
        float A = W.A0 * Clamp01((xx - X0) / 18f) * Clamp01((X1 - xx) / 30f);
        return xx >= 0 ? A * (0.32f + 0.68f * (float)Math.Exp(-xx / 24f)) : A * (0.42f + 0.58f * (float)Math.Exp(xx / 2.2f));
    }
    public float FaceP(float z) => z >= 0 ? (z < W.F ? (float)Math.Pow(1f - z / W.F, 1.6f) : 0f) : (float)Math.Exp(-(z / 7f) * (z / 7f));
    public float HAt(float xx, float z) => Ax(xx) * FaceP(z);
    public float ZOf(float ss) => W.F * (1f - ss);
    public float LipR(float xx) { float k = Clamp01((3.5f - xx) / 4f); return k * k * (3f - 2f * k) * W.F * 0.78f; }
    public float LipOpen() => W.hollow ? Clamp01(0.55f + 0.45f * (float)Math.Sin(W.life * 0.45f)) : 0f;
    public float RiderY() => HAt(x, ZOf(s)) + 0.02f;

    // the multiplier grows with the different moves in the combo (drop, bottom turn, snap, cutback, air, landing, barrel)
    public int Mult { get { var k = new HashSet<string>(); foreach (var c in combo) k.Add(c.kind); return Math.Min(5, 1 + Math.Max(0, k.Count - 1) / 2 + (k.Count >= 7 ? 1 : 0)); } }   // 3 kinds ×2, 5 ×3, all 7 ×5
    public int Pending { get { int p = 0; foreach (var c in combo) p += c.pts; return (int)Math.Round(p * (float)Mult); } }

    void Call(string txt, string col = "#f4f8ff") { lastCall = txt; lastCallCol = col; callSerial++; }
    void Spray(float a, float b, float c, int n) { spray?.Invoke(a, b, c, n); }
    // the same move again in one combo is worth a third as much each time (the browser let a steady pump up and down the face
    // run a ×5 combo through the whole wave: thirty thousand points for wiggling the stick). Variety is what scores.
    void TrickAdd(string name, int pts, string kind = null)
    {
        kind = kind ?? name; int seen = 0; foreach (var c in combo) if (c.kind == kind) seen++;
        if (seen > 0) pts = (int)Math.Round(pts / Math.Pow(3, seen));
        if (pts < 5) { comboT = 2.6f; return; }   // worn out: it keeps the combo alive but adds nothing
        combo.Add(new Trick { name = name, pts = pts, kind = kind }); comboT = 2.6f; bestTrick = Math.Max(bestTrick, pts); Call(name + " +" + pts + (combo.Count > 1 ? " ×" + Mult : ""), "#fff2c8");
    }
    void Bank(string why) { int p = Pending; if (p > 0) { score += p; if (!string.IsNullOrEmpty(why)) Call(why + " +" + p, "#bff5c4"); } combo.Clear(); comboT = 0; }
    void Wipeout(string why)
    {
        if (phase != Phase.Ride) return;
        int lost = Pending; combo.Clear(); comboT = 0; tubeBank = 0; tube = 0; air = null;
        phase = Phase.Wipe; wipe = 1.6f; fallX = x; fallY = RiderY(); fallZ = ZOf(s); fallVy = 2f;
        Call(why + (lost > 0 ? " — lost " + lost : ""), "#e0563a"); Spray(x, RiderY() + 0.5f, ZOf(s), 24);
    }
    void EndWave(bool clean) { if (clean) Bank("RODE IT OUT"); wavesRidden++; phase = Phase.Fade; fadeT = 1.6f; }
    void Results() { phase = Phase.Results; resT = 0; tier = TierFor(score); }

    void NewWave()
    {
        int n = wavesRidden;
        W = new Wave { A0 = 2.7f + R() * 1.0f + n * 0.12f, F = 6.2f + R() * 1.2f, hollow = R() < 0.6f || n == Waves - 1, peel = 6.5f + R() * 1.5f, life = 0, dur = 19f + R() * 7f };
    }
    void Lineup()
    {
        NewWave(); phase = Phase.Lineup; swell = paddle = popT = popRing = 0;
        x = 6; s = 0; th = 0; v = 0; air = null; stall = false; tube = tubeBank = 0; combo.Clear(); comboT = 0;
        turnBottom = turnTop = turnBack = false; speedPts = 0; wipe = 0; lipT = 0;
    }
    public void Begin() { score = wavesRidden = bestTrick = barrelsMade = 0; t = 0; tier = null; Lineup(); Call("🏄 Saltmere Point — a " + Waves + "-wave set", "#fff2c8"); }

    // a frame; returns true once the results are shown and the player taps to come ashore
    public bool Tick(float dt, Pad p)
    {
        dt = Math.Min(dt, 0.05f); t += dt;
        switch (phase)
        {
            case Phase.Results:
                resT += dt; return resT > 1f && (p.ride || p.stall);
            case Phase.Lineup:
                swell += dt / 3.4f;
                if (p.ride) paddle = Math.Min(1f, paddle + 0.16f);
                paddle = Math.Max(0f, paddle - dt * 0.22f);
                if (p.stall && swell < 0.25f) { Results(); return false; }
                if (swell >= 1f)
                {
                    if (paddle >= 0.5f) { phase = Phase.Pop; popT = 0; Call("POP UP!", "#fff2c8"); }
                    else { Call("THE WAVE ROLLED UNDER YOU", "#e0563a"); wavesRidden++; phase = Phase.Fade; fadeT = 1.2f; }
                }
                break;
            case Phase.Pop:
            {
                popT += dt; float r = 1f - popT / 2.1f; popRing = r;
                if (p.ride || r <= -0.15f)
                {
                    float e = Math.Abs(r - 0.18f); int q = r <= -0.15f ? 0 : e < 0.1f ? 2 : e < 0.24f ? 1 : 0;
                    phase = Phase.Ride; x = 4.5f; s = 0.95f; th = -1.15f; v = q == 2 ? 9f : q == 1 ? 7f : 4.5f;
                    if (q > 0) TrickAdd(TrDrop, q == 2 ? 80 : 40, "drop"); else Call("A WOBBLY DROP", "#f0a050");
                }
                break;
            }
            case Phase.Ride: Ride(dt, p); break;
            case Phase.Wipe:
                wipe -= dt; fallVy -= 10f * dt; fallY += fallVy * dt; fallX -= W.peel * dt * 0.2f; fallZ += dt * 2f; W.life += dt;
                if (wipe <= 0) { wavesRidden++; phase = Phase.Fade; fadeT = 0.8f; }
                break;
            case Phase.Fade:
                fadeT -= dt;
                if (fadeT <= 0) { if (wavesRidden >= Waves) Results(); else Lineup(); }
                break;
        }
        return false;
    }

    // ── the ride's physics ──
    public bool Covered;
    void Ride(float dt, Pad p)
    {
        W.life += dt; float A = Ax(x) / W.A0, F = W.F;
        if (air != null)
        {
            var a = air; a.t += dt; a.vy -= 16f * dt; a.y += a.vy * dt; x += v * (float)Math.Cos(th) * dt - W.peel * dt;
            if (p.ride) a.spinT += PI;
            a.spin += Clamp(a.spinT - a.spin, 0f, dt * PI * 3.2f);
            if (p.stallHeld) a.grab += dt;
            float ground = HAt(x, ZOf(s));
            if (a.y <= ground && a.vy < 0)
            {
                float off = Math.Abs(AngD(a.spin % TAU));
                bool clean = off < 0.6f || (Math.Abs(off - PI) < 0.5f && a.spin >= PI - 0.1f);
                if (a.spinT - a.spin > 0.3f || !clean) { air = null; Wipeout("OVER-ROTATED"); return; }
                int turns = (int)Math.Round(a.spin / PI), pts = 120 + turns * 90 + (int)Math.Round(Math.Min(1.2f, a.grab) * 80f);
                air = null; s = 0.82f; th = -0.5f; v *= 0.9f;
                TrickAdd((turns > 0 ? turns * 180 + " " : "") + TrAir + (a.grab > 0.25f ? " · GRAB" : ""), pts, "air"); TrickAdd(TrLand, 40, "land");
            }
            return;
        }
        // steer: the stick points where you want the nose — right is down the line, up is up the face
        float mag = (float)Math.Sqrt(p.x * p.x + p.y * p.y), want;
        if (mag > 0.3f) want = (float)Math.Atan2(p.y, p.x); else want = th + AngD(0 - th) * Math.Min(1f, dt * 0.8f);
        float rate = (2.6f + 1.4f * Clamp01(v / 12f)) * dt, d = Clamp(AngD(want - th), -rate, rate); th = AngD(th + d);
        float turnRate = Math.Abs(d) / dt;
        // speed: down the face is free speed, up costs it; near the curl the wave drives you; stalling sheds it
        stall = p.stallHeld; float steep = A * (1.3f - 0.6f * s), near = (float)Math.Exp(-Math.Max(0f, x) / 10f);
        v += (-(float)Math.Sin(th) * 9.5f * steep + 3.2f * near * A - (v - 4f) * 0.35f - (stall ? 6f : 0f) - turnRate * 0.25f * Math.Max(0f, v - 6f) * 0.2f) * dt;
        v = Clamp(v, 1.5f, 17f);
        s += v * (float)Math.Sin(th) / F * dt; x += (v * (float)Math.Cos(th) - W.peel) * dt;
        if (s < 0) { s = 0; if (Math.Sin(th) < 0) th *= 0.9f; v -= dt * 2f; }
        // up through the lip: fast enough and you fly; slow and you stall on the lip
        if (s >= 1f)
        {
            if (v * Math.Sin(th) > 5.5f && !(W.hollow && x < 2f))
            {
                s = 1f; air = new Air { y = RiderY() + 0.1f, vy = v * (float)Math.Sin(th) * 0.9f };
                Call("AIRBORNE! RIDE spins · STALL grabs", "#bfe8ff"); Spray(x, RiderY() + 0.2f, ZOf(1f), 12); return;
            }
            s = 1f; th = Math.Min(th, 0.2f); v -= dt * 4f; lipT += dt; if (lipT > 0.9f) { lipT = 0; Call(TrMissLip, "#cfe0ff"); }
        }
        else lipT = 0;
        // turns score themselves
        float sn = (float)Math.Sin(th), cs = (float)Math.Cos(th);
        if (s < 0.3f && sn < -0.3f) turnBottom = true;
        if (turnBottom && sn > 0.35f) { turnBottom = false; if (v > 6f) TrickAdd("BOTTOM TURN", 30 + (int)Math.Round(v * 2f), "bottom"); }
        if (s > 0.72f && sn > 0.3f) turnTop = true;
        if (turnTop && sn < -0.25f && s > 0.6f) { turnTop = false; TrickAdd("SNAP OFF THE LIP", 50 + (int)Math.Round(v * 5f), "snap"); Spray(x, RiderY() + 0.3f, ZOf(s), 14); }
        if (s < 0.3f && sn > 0) turnTop = false;
        if (cs < -0.45f && x > 2f) turnBack = true;
        if (turnBack && cs > 0.45f) { turnBack = false; TrickAdd(TrCutback, 90 + (int)Math.Round(v * 4f), "cutback"); }
        // the barrel: covered when the lip is thrown over you
        float open = W.hollow ? LipOpen() : 0f;
        bool covered = open > 0.4f && x < 1.2f && x > -8f && s > 0.15f && s < 0.85f && ZOf(s) < LipR(x) * open * 0.95f;
        Covered = covered;
        if (covered) { if (tube <= 0) Call("COVERED! — hold your line", "#8ef0ff"); tube += dt; tubeBank += dt * (110f + 40f * Math.Max(0f, -x)); }
        else if (tube > 0)
        {
            if (x >= 0.8f) { int pts = (int)Math.Round(tubeBank) + 60; barrelsMade++; TrickAdd(TrBarrel + " " + tube.ToString("0.0") + "s", pts, "barrel"); Call("MADE IT OUT! " + TrBarrel, "#8ef0ff"); }
            tube = 0; tubeBank = 0;
        }
        // the whitewater: fall behind it and you're taken (deep in the barrel it takes you too)
        if (x < (covered ? -8f : -1.6f)) { Wipeout(covered ? "THE BARREL CLOSED ON YOU" : "CAUGHT BY THE WHITEWATER"); return; }
        if (x > W.peel * 7f) v -= dt * 3f;   // out on the flat shoulder the wave has nothing left
        // a little score for speed in the pocket (5 a second at speed 10; the browser gave 14, which with a steady pump was
        // most of the top tier on its own)
        if (x > -1f && x < 7f && v > 7f) { speedPts += dt * 5f * (v / 10f); if (speedPts >= 1f) { int k = (int)speedPts; score += k; speedPts -= k; } }
        if (comboT > 0) { comboT -= dt; if (comboT <= 0) Bank(combo.Count > 1 ? "COMBO ×" + Mult : ""); }
        if (W.life > W.dur) EndWave(true);
    }
}
