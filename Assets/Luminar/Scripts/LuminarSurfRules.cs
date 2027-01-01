using System;
using System.Collections.Generic;

// The surf, the rules alone (no Unity in it, so a bot can play it outside the game: Tools/story/surf_odds_check.cs).
// LuminarSurf draws it and feeds it the pad. Began as a port of the browser's engine/surf.js (one wave at a time, seen
// from the curl); now a break you paddle around in, as in TransWorld Surf and the Kelly Slater games:
//
//  - Sets of swells roll in from the open sea, the third in a set the biggest, a lull between sets.
//  - Each swell rises as it nears the break line, stands up and breaks at its peak, then peels along the line (to the
//    right, the left, or either at a beach's shifting peaks) while it keeps rolling toward the shore, until it dies.
//  - Catching is easy and unhurried (Zak: chill and relaxing, like Kelly Slater): left alone you drift to the right spot;
//    when a swell's yours it's offered, and one tap of RIDE does the rest (turn, paddle, stand). Miss it and it rolls under
//    you, with another close behind. The stick still paddles you about; whitewater only rocks you.
//  - Riding looks after you too: hands off the stick he trims along just ahead of the curl. After a ride, a soft fade back out.
//  - The face is a soft slope blended into a hollow wall (SteepAt), by break, by wave and by how near the curl you are; a
//    hollow wave throws its lip in stretches: hold STALL to sit in the barrel, let go to come out before it closes.
//  - The ride itself began as the browser's: in the curl's frame, x along the wave from the curl (+ toward the shoulder), z
//    toward the shore from the lip's line, s on the face (0 trough .. 1 lip). Drop for speed, climb, snap, cutback, air,
//    barrel; tricks gather into a combo.
//  - Stage 2, the board: turning goes through the rail (the stick asks for a heading, your weight leans the board onto its
//    rail and the rail carves the turn; tighter with speed, and a hard carve scrubs speed; lean it all the way at a crawl and
//    the rail catches). RIDE on the face pumps (in rhythm, on the way down, it builds speed). Sections: now and then a stretch
//    of the wave ahead throws all at once (warned a moment before): outrun it, or climb to the lip and float over it.
//    Up at the lip near the curl, holding up, you float along the breaking lip: steer down to land the floater.
//  - A wave breaks at its peak and runs off both ways: one side's better (longer, steeper, the barrels), the other quicker and
//    shorter. Lean the stick either way as you take off to choose. Once you're up, RIDE is JUMP: hold it to crouch and pick up
//    speed down the face, let go to jump; high on the face that's an air.
//  - Stage 3, the tricks: two more buttons, GRAB and TRICK, with the stick. In the air: GRAB + a direction for Indy, Mute,
//    Lien, Stalefish or a Tail grab (hold it longer for more), TRICK + a direction for a flip (Alley-oop, Rodeo, Superman,
//    Kick flip; it must finish before you land). At the lip: TRICK + a direction (Fins-free snap, Tail slide, Reentry,
//    Off the lip). On the face: hold TRICK to walk to the nose (Hang five, Hang ten), GRAB in a hard carve for a Rail grab,
//    GRAB in the barrel to grab the rail (the barrel scores more). Every trick fills the SPECIAL meter (a wipeout empties it);
//    full, GRAB and TRICK together throw a signature move: in the air ON WINGS OF EAGLES, in the barrel THE RED SEA PARTS,
//    on the face WALKING ON WATER.
//  - Stage 4, the contests: each break holds one (Round 1, the Semifinal, the Final), four surfers to a heat, five minutes
//    a heat. Five judges score every wave you ride from 0 to 10 (the top and bottom marks dropped); your best two count.
//    Top two go through; win the Final and you're the break's champion. Catch a wave a rival's already riding and it's
//    interference: your second-best wave counts half. The rivals paddle and ride the same sets you do.
//  - A session: five waves ridden, or eight minutes, or hold STALL while paddling to come in.
//
// The scene: X along the beach, Z out to sea (the break line at Z = 0, the beach toward -Z). A wave's curl frame sits at
// (curlX, crestZ) with x along dir (+1 peels toward +X, -1 toward -X) and z toward the shore (scene -Z).
public class LuminarSurfRules
{
    public const float PI = (float)Math.PI, TAU = PI * 2f;
    public const int Waves = 5;            // waves ridden in a session
    public const float SessionTime = 480f; // ...or eight minutes

    // ── the breaks ──
    public class Spot
    {
        public string key, name, place, feel, gate;
        public int dir;                                  // +1 rights, -1 lefts, 0 either (a beach's shifting peaks)
        public float steep, a0Min, a0Max, fMin, fMax, hollow, peelMin, peelMax, durMin, durMax, approach = 6f, lull = 24f, gap = 10f, jitter, purse = 1f;
        public int setMin = 3, setMax = 5; public bool sea;   // sea: far out in the southern sea; he sails to it, and goes back to his ship
        public float sections = 1f;                      // how many sections a wave throws, on average
        public float longs = 0.3f;                       // how often a long one comes: a longer ride along a longer wall
        public float waveK = 1f;                         // the judges count bigger waves for more: every banked combo is scaled by this
    }
    public static readonly Spot[] Spots =
    {
        new Spot { key = "thornwood", name = "Thornwood Rivermouth", place = "Thornwood", gate = "Thornwood Rivermouth (the beach)", feel = "soft sandbar peaks where the river meets the sea: lefts and rights, forgiving, a good place to learn",
                   dir = 0, steep = 0.4f, longs = 0.25f, a0Min = 1.3f * Knight, a0Max = 1.9f * Knight, fMin = 6.6f, fMax = 7.6f, hollow = 0.2f, peelMin = 5.6f, peelMax = 6.6f, durMin = 14f, durMax = 19f, lull = 20f, gap = 9f, jitter = 14f, purse = 0.6f, sections = 1.2f, waveK = 0.65f },
        new Spot { key = "saltmere", name = "Saltmere Point", place = "Saltmere", gate = "The Long Pier (Saltmere)", feel = "a long left peeling off the Gull Head, hollow on the bigger sets",
                   dir = 1, steep = 0.7f, longs = 0.45f, a0Min = 2.1f * Knight, a0Max = 3.1f * Knight, fMin = 8f, fMax = 9.6f, hollow = 0.6f, peelMin = 6.5f, peelMax = 8f, durMin = 19f, durMax = 26f, jitter = 4f, purse = 1f },
        new Spot { key = "sunfall", name = "Sunfall Reef", place = "Sunfall Atoll", gate = "Sunfall Reef (the pass)", feel = "a fast, hollow right over the atoll's coral pass: barrels, and a shallow reef if you fall",
                   dir = -1, steep = 0.95f, longs = 0.35f, a0Min = 2.6f * Knight, a0Max = 3.5f * Knight, fMin = 7.8f, fMax = 9f, hollow = 0.9f, peelMin = 7.4f, peelMax = 8.6f, durMin = 16f, durMax = 22f, jitter = 3f, purse = 1.5f, sections = 0.5f, waveK = 1.15f },
        new Spot { key = "mistral", name = "Mistral Bluffs", place = "Mistral Isle", gate = "Mistral Bluffs (the cliff path)", feel = "the big-wave point under Mistral's cliffs: huge drops, long walls, long paddles",
                   dir = 1, steep = 0.75f, longs = 0.45f, a0Min = 4.2f * Knight, a0Max = 5.8f * Knight, fMin = 14.5f, fMax = 17.5f, hollow = 0.45f, peelMin = 6.6f, peelMax = 7.6f, durMin = 22f, durMax = 30f, approach = 7f, lull = 34f, gap = 13f, jitter = 8f, purse = 1.8f, sections = 1.6f, waveK = 1.35f },
        // far out in the southern sea: you sail to these (LuminarShip.Surf)
        new Spot { key = "elimpoint", name = "Elim Point", place = "The southern sea", gate = "", sea = true, feel = "a long, gentle left that wraps right round the cay and goes on, and on",
                   dir = 1, steep = 0.5f, longs = 0.4f, a0Min = 1.7f * Knight, a0Max = 2.4f * Knight, fMin = 7.6f, fMax = 8.8f, hollow = 0.15f, peelMin = 5.6f, peelMax = 6.4f, durMin = 32f, durMax = 42f, lull = 22f, gap = 10f, jitter = 4f, purse = 1.1f, sections = 1.4f, waveK = 0.85f },
        new Spot { key = "outerbank", name = "The Outer Bank", place = "The southern sea", gate = "", sea = true, feel = "open-ocean giants standing up on a sunken bank, with no beach behind you",
                   dir = 0, steep = 0.8f, longs = 0.45f, a0Min = 5.4f * Knight, a0Max = 6.9f * Knight, fMin = 17f, fMax = 20f, hollow = 0.6f, peelMin = 7f, peelMax = 8f, durMin = 22f, durMax = 30f, approach = 7f, lull = 34f, gap = 13f, jitter = 9f, purse = 2.4f, sections = 1.2f, waveK = 1.5f },
    };
    public static Spot SpotFor(string key) { foreach (var s in Spots) if (s.key == key) return s; return Spots[1]; }
    public const float Knight = 1.8f;   // the game's knight, to the top of his helm (LuminarScale.KnightHeight): every wave is sized in knights
    // How much of a giant a wave is, 0 (up to about two knights) .. 1 (five and a half). A giant's a bigger place to surf, not just a
    // bigger picture: its face is as far to cross as it looks, he goes faster down it, and it gives him more room out on the shoulder.
    public static float Giant(Wave w) => Clamp01((w.A0 - 3.6f) / 6.4f);
    public bool FarOut => W != null && W.broken && x > 17f * (1f + 0.6f * Giant(W));
    static readonly float[] SetSize = { 0.88f, 0.94f, 1.06f, 0.97f, 0.92f };   // the third wave's always the best

    public class Tier { public int min, gold, sp, xp; public string name, line, col; }
    public static readonly Tier[] Tiers =
    {
        new Tier { min = 25000, name = "✝ THE NARROW WAY", gold = 400, sp = 1, xp = 120, col = "#8ef0ff", line = "You walked where few dare ride." },
        new Tier { min = 11000, name = "🏆 GOLDEN BARREL", gold = 250, sp = 1, xp = 80, col = "#ffe04a", line = "The sea itself applauds." },
        new Tier { min = 3500, name = "🥈 SILVER CURL", gold = 120, sp = 0, xp = 50, col = "#cfd8e6", line = "A rider of real grace." },
        new Tier { min = 1000, name = "🥉 BRONZE CONCH", gold = 60, sp = 0, xp = 30, col = "#d89a5e", line = "The fishermen nod approvingly." },
        new Tier { min = 0, name = "🪵 DRIFTWOOD", gold = 25, sp = 0, xp = 12, col = "#9a8a78", line = "Even falling is practice." },
    };
    public static Tier TierFor(int score) { foreach (var t in Tiers) if (score >= t.min) return t; return Tiers[Tiers.Length - 1]; }
    public const string TrDrop = "DROP OF FAITH", TrCutback = "TURN OF REPENTANCE", TrAir = "ASCENSION AIR", TrLand = "STEADFAST LANDING", TrBarrel = "THE NARROW WAY", TrMissLip = "SEEK THE HEIGHTS";

    // ride/stall: pressed this frame; stallHeld: held. While paddling x,y is the way to paddle in the scene (x → +X,
    // y → +Z, out to sea): LuminarSurf turns the stick by the camera. While riding x,y is the stick (right = down the line).
    public struct Pad { public float x, y; public bool sig, ride, rideHeld, stallHeld, stall, grab, grabHeld, trick, trickHeld; }
    public struct Trick { public string name, kind, key; public int pts; }
    public class Air { public float t, y, vy, spin, spinT, grab, grab2, flipP; public string grabName, flip; public bool special, small, sig; }

    // ── a swell ──
    public class Wave
    {
        public float st, A0, F, peel, dur, peakX, crestZ, tb, lp, fade = 1f, g, rise, reach = 30f, drift = 1.2f, hush; public bool isLong; public bool hollow, broken, dead; public int dir;
        // A wave breaks at its peak and runs off both ways. "dir" is the side being ridden (or the better one, until someone picks);
        // the other side has its own speed, length, steepness and barrel. Flip() swaps the two over.
        public float peel2, dur2, st2, jump, jump2, left, left2, secRate, jumpT = -9f; public bool hollow2, better = true;   // jump: how far sections have thrown the curl on; left: still going over
        public List<float[]> sections = new List<float[]>(), sections2 = new List<float[]>();   // { when (s after it broke), length (m), warned 0/1 }
        // (it opens gently: for the first second and a half the two curls are only gathering speed, so there's time to choose a side)
        public float Run => tb < 1.6f ? tb * tb / 3.2f : tb - 0.8f; public float heave = 1f;
        public float Broken => peel * Run + jump;                        // metres of the wave broken so far, on this side
        public float Span => broken ? Broken + peel2 * Run + jump2 : 0f; // curl to curl
        public float CurlX => peakX + dir * (broken ? Broken : 0f);
        public float CurlSpeed => broken ? peel * Math.Min(1f, tb / 1.6f) : 0f;
        public void Flip()
        {
            (peel, peel2) = (peel2, peel); (dur, dur2) = (dur2, dur); (st, st2) = (st2, st); (hollow, hollow2) = (hollow2, hollow);
            (jump, jump2) = (jump2, jump); (left, left2) = (left2, left); (sections, sections2) = (sections2, sections); dir = -dir; better = !better;
        }
        public float Grow => (broken ? 1f : 0.3f + 0.7f * (float)Math.Pow(g, 1.4f)) * rise;   // (rise: a new swell lifts out of the sea, never pops up)
    }
    public readonly List<Wave> waves = new List<Wave>();
    public Wave W;                                                    // the wave you're on (or catching)
    public Spot spot;

    public enum Phase { Paddle, Pop, Ride, Wipe, Kick, Results }
    public Phase phase;
    public int score, wavesRidden, bestTrick, barrelsMade;
    public float t, sessionT, popT, popRing, x, s, th, v, tube, tubeBank, comboT, speedPts, wipe, lipT, kickT, resT, inHold;
    public bool stall, turnBottom, turnTop, turnBack, Covered;
    public float rail, pumpPulse, floatT, bogT;
    public bool partWas; public float meter, lipTrickT, hangT, walkT, partT; public string lipTrick; public bool railGrabbed, barrelGrab;   // stage 3: the special meter, a lip trick under way, the nose-ride, the signature moves   // the board: its lean onto the rail (-1..1), since the last pump, the pump's crouch, floating, bogging
    public Air air;
    public readonly List<Trick> combo = new List<Trick>();
    public float fallX, fallY, fallZ, fallVy;
    // paddling, in the scene: where you are, the way you face (0 = out to sea, +Z; π/2 = +X), how fast you go
    public float px, pz, heading, pspeed, popX, backT;
    public Wave commit, offer; public Rival taken; public int returns;   // the swell you're going for; the one that's yours for a tap of RIDE; who has this one; times back to the line-up
    // how a board rides: its drive on small waves and on big ones, how it turns, jumps, holds a nose-ride, and how kind the take-off is.
    // This one, like the Pilgrim, changes nothing (LuminarSurfBoards has the shapes)
    public class Board { public string key; public float small = 1f, big = 1f, turn = 1f, air = 1f, hang = 1f, ease = 1f; }
    public Board bd = new Board(); public int dragons;
    // each board's own signature: for the whole special bar, one button. Those with "dur" are ridden on the face, untouchable while
    // they last; those with "up" go into the air (how hard he goes up, the pull going up and coming down, full turns)
    public class Sig { public string name, button; public int pts, turns; public float dur, up, g, fall; }
    public static readonly Dictionary<string, Sig> Sigs = new Dictionary<string, Sig>
    {
        ["pilgrim"] = new Sig { name = "✝ THE PILGRIM'S PRAYER", button = "PRAYER", pts = 300, dur = 2.8f },
        ["squire"] = new Sig { name = "⚔ THE ACCOLADE", button = "ACCOLADE", pts = 330, up = 8.5f, g = 9f, fall = 9f, turns = 2 },
        ["loaves"] = new Sig { name = "✝ THE MIRACULOUS CATCH", button = "CATCH", pts = 300, dur = 2.8f },
        ["jonah"] = new Sig { name = "✝ THE GREAT FISH", button = "WHALE", pts = 360, dur = 3.8f },
        ["goliath"] = new Sig { name = "⚔ THE GIANT FALLS", button = "GIANT", pts = 340, up = 9.5f, g = 9f, fall = 24f, turns = 0 },
    };
    public bool chose;   // he's picked his side himself (the camera waits to see)
    // Surfers name a wave from the water, facing the beach: one that runs to the right of your screen is a left.
    public static string GoingName(int d) => d > 0 ? "GOING LEFT ▶" : "◀ GOING RIGHT";
    public float farT, slowT;   // how long he's been too far out in front, or stalled
    public float sigT; public int slams;   // time left of one on the face; how many he's slammed down from the air
    public const float Lineup = 5f, PopTime = 1.3f;
    public Tier tier; public int gold;
    public string lastCall; public string lastCallCol = "#f4f8ff"; public int callSerial;
    public Action<float, float, float, int> spray;   // x, y, z in the ridden wave's curl frame, how many (may be null)

    readonly Random rng; float nextSet; int setLeft, setIdx; float setGapT;
    public LuminarSurfRules(int seed = 0) { rng = seed == 0 ? new Random() : new Random(seed); }
    float R() => (float)rng.NextDouble();
    float Rr(float a, float b) => a + (b - a) * R();
    static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    static float Clamp01(float v) => Clamp(v, 0f, 1f);
    static float AngD(float a) { a = (a + PI) % TAU; if (a < 0) a += TAU; return a - PI; }
    static float Exp(float a) => (float)Math.Exp(a);

    // ── a wave's shape, in its curl frame ──
    public const float X1 = 88f;
    // (x: along the wave from the ridden curl, + down the line; past the middle of the whitewater it's the other shoulder's,
    // measured from its own curl)
    public static float Side(Wave w, float x) => Clamp01((x + w.Span / 2f) / 7f + 0.5f);   // 1 on the ridden side, 0 on the other, blended in the foam between
    public static float LipOpenOf(Wave w, bool other = false) => (other ? w.hollow2 : w.hollow) && w.broken ? Clamp01(0.55f + 0.45f * (float)Math.Sin(w.lp * 0.45f)) * Clamp01(w.tb / 1.5f) * w.fade : 0f;
    public static float TubeLen(Wave w, bool other = false) => Math.Min(9f * LipOpenOf(w, other), w.Span / 2f);   // the face stands this far back behind the curl while the lip's thrown: the barrel
    // How hollow the face stands (0 a soft slope .. 1 a wall curling to vertical at the lip): steepest in the pocket, easing off
    // down the shoulder, breathing as the wave runs over shallow and deep.
    static float Steep1(Wave w, float st, float x)
    {
        float pocket = x > 2f ? Exp(-(x - 2f) / 15f) : 1f, breathe = 0.87f + 0.13f * (float)Math.Sin(w.tb * 0.6f + w.peakX);
        return Clamp01(st * (0.5f + 0.5f * Clamp01(w.tb / 1.2f)) * (0.3f + 0.7f * pocket) * breathe);
    }
    public static float SteepAt(Wave w, float x)
    {
        float k = Side(w, x);
        if (!w.broken) return (w.st * k + w.st2 * (1f - k)) * 0.5f * Clamp01((w.g - 0.7f) / 0.3f);
        return (k > 0f ? Steep1(w, w.st, x) * k : 0f) + (k < 1f ? Steep1(w, w.st2, -x - w.Span) * (1f - k) : 0f);
    }
    // across the wave, z from the lip's line (0) to the trough (F): a soft slope blended into a quarter-round hollow
    public static float FaceP(Wave w, float z, float x)
    {
        if (z < 0f) return Exp(-(z / 7f) * (z / 7f));
        if (z >= w.F) return 0f;
        float q = 1f - z / w.F, st = SteepAt(w, x), pow = w.broken ? 1.6f : 2.6f - 1.0f * w.g;
        return (float)Math.Pow(q, pow) * (1f - st) + (1f - (float)Math.Sqrt(Math.Max(0f, 1f - q * q))) * st;
    }
    // where on the face s is (0 trough .. 1 lip), out from the lip's line
    public static float ZFace(Wave w, float s, float x) { float st = SteepAt(w, x); return w.F * ((1f - s) * (1f - st) + (1f - (float)Math.Sin(Clamp01(s) * PI / 2f)) * st); }
    // the broken wave: tallest at each curl, tapering down each shoulder; whitewater between the two
    // behind the curl the broken wave rolls down gradually, the taller the longer, and stays a good wall of white water
    static float Slump(float d, float A0) { d /= Math.Max(3.2f, A0); return 0.46f + 0.54f * Exp(-d * d); }
    static float Ax1(float x, float L, float reach, float A0) => x >= 0f ? (0.32f + 0.68f * Exp(-x / reach)) * Clamp01((X1 - x) / 30f) : x >= -L ? 1f : Slump(x + L, A0);
    public static float AxBroken(Wave w, float x)
    {
        float k = Side(w, x);
        return w.A0 * ((k > 0f ? Ax1(x, TubeLen(w), w.reach, w.A0) * k : 0f) + (k < 1f ? Ax1(-x - w.Span, TubeLen(w, true), w.reach, w.A0) * (1f - k) : 0f)) * Clamp01((x + 108f) / 14f);
    }
    // the swell before it breaks: a long hump, highest at the peak, steepening as it comes in
    public static float AxSwell(Wave w, float x) => w.A0 * (0.35f + 0.65f * Exp(-(x / 22f) * (x / 22f))) * Clamp01((70f - Math.Abs(x)) / 30f);
    public static float Height(Wave w, float x, float z)
    {
        float b = w.broken ? Clamp01(w.tb / 1.2f) : 0f, ax = b < 1f ? AxSwell(w, x + (w.broken ? w.Broken : 0f)) * (1f - b) : 0f;
        if (b > 0f) ax += AxBroken(w, x) * b;
        return ax < 1e-4f ? 0f : ax * FaceP(w, z, x) * w.Grow * w.fade * (1f - w.hush);
    }
    public static float Amp(Wave w, float x) => Height(w, x, 0f);
    // in the scene
    public float SeaHeight(float X, float Z)
    {
        float h = 0f;
        foreach (var w in waves) if (!w.dead) h += Height(w, w.dir * (X - w.CurlX), w.crestZ - Z);
        return h;
    }

    // the ridden wave (the browser's names)
    public float Ax(float xx) => Amp(W, xx);
    public float HAt(float xx, float z) => Height(W, xx, z);
    public float ZOf(float ss) => ZFace(W, ss, x);
    public static string Knights(Wave w) { double n = Math.Round(w.A0 / Knight * 2f) / 2; return n.ToString(System.Globalization.CultureInfo.InvariantCulture) + (n == 1 ? " KNIGHT" : " KNIGHTS"); }
    public static int Feet(Wave w) => (int)Math.Round(w.A0 * 3.28f);
    public float LipR(float xx) => LipROf(W, xx);
    public static float LipROf(Wave w, float xx) { float k = Clamp01((2.4f - xx) / 2.2f); return k * k * (3f - 2f * k) * w.F * 0.64f; }
    public float LipOpen() => partT > 0f ? 1f : LipOpenOf(W);
    public float RiderY() => HAt(x, ZOf(s)) + 0.02f;
    // the ridden wave's frame → the scene
    public float SceneX(float xx) => W.CurlX + W.dir * xx;
    public float SceneZ(float z) => W.crestZ - z;

    public int Mult { get { var k = new HashSet<string>(); foreach (var c in combo) k.Add(c.kind); return Math.Min(5, 1 + Math.Max(0, k.Count - 1) / 3 + (k.Count >= 8 ? 1 : 0)); } }   // 4 kinds ×2, 7 ×3, 8 ×5 (of drop, bottom turn, snap, cutback, floater, air, landing, barrel, section)
    public int Pending { get { int p = 0; foreach (var c in combo) p += c.pts; return (int)Math.Round(p * (float)Mult * (spot != null ? spot.waveK : 1f)); } }

    void Call(string txt, string col = "#f4f8ff") { lastCall = txt; lastCallCol = col; callSerial++; }
    void Spray(float a, float b, float c, int n) { spray?.Invoke(a, b, c, n); }
    // the same move again in one combo is worth a third as much each time (the browser let a steady pump up and down the
    // face run a ×5 combo through the whole wave: thirty thousand points for wiggling the stick). Variety is what scores.
    void TrickAdd(string name, int pts, string kind = null, string key = null)
    {
        kind = kind ?? name; key = key ?? kind; int seen = 0; foreach (var c in combo) if (c.key == key) seen++;
        if (seen > 0) pts = (int)Math.Round(pts / Math.Pow(3, seen));
        if (pts < 5) { comboT = 2.6f; return; }   // worn out: it keeps the combo alive but adds nothing
        combo.Add(new Trick { name = name, pts = pts, kind = kind, key = key }); comboT = 2.6f; bestTrick = Math.Max(bestTrick, pts);
        if (kind != "special") { bool was = meter >= 1f; meter = Math.Min(1f, meter + pts / 1100f); if (!was && meter >= 1f) { Call("⚔ SPECIAL READY!", "#ffd75a"); return; } }
        Call(name + " +" + pts + (combo.Count > 1 ? " ×" + Mult : ""), "#fff2c8");
    }
    void Bank(string why) { int p = Pending; if (p > 0) { score += p; if (!string.IsNullOrEmpty(why)) Call(why + " +" + p, "#bff5c4"); } combo.Clear(); comboT = 0; }

    // ── the session ──
    // heatRound: -2 just surf (no score, no clock, as long as you like), -1 a scored session, 0..2 a contest heat
    public bool free, warned, loading, rebound; public float load, lipTurn, pickT; int turnSign; float foamT; public float exitT; bool pickOk; public bool dragon;   // the sword's out: Slaying the Barrel Dragon   // JUMP held, and how long; the lip turning him down; a cutback rebounding; picking the other way; which way round he's turning
    public float sens = 1f;   // sens: the stick, 0.7 mellow .. 1.4 sharp
    public void Begin(string spotKey, int heatRound = -1)
    {
        heat = heatRound >= 0; free = heatRound == -2; round = Math.Max(0, heatRound); myWaves.Clear(); interfered = false; standings.Clear(); place = 0; rivals.Clear();
        spot = SpotFor(spotKey); waves.Clear(); W = null;
        score = wavesRidden = bestTrick = barrelsMade = dragons = 0; t = sessionT = 0; tier = null; gold = 0; meter = 0f;
        px = spot.dir * 5f; pz = Lineup; commit = offer = null; taken = null; backT = 9f; returns = 0; heading = 0f; pspeed = 0f; inHold = 0f;
        phase = Phase.Paddle; setLeft = 0; nextSet = 2f;
        SpawnSet(); waves[0].crestZ = 55f;   // the first set's already on its way
        Call("🏄 " + spot.name + " — sit back and watch for a swell", "#fff2c8");
        if (heat)
        {
            var list = RivalsFor(spot.key); float bonus = round * 0.45f;
            for (int i = 0; i < 3; i++)
            {
                var (nm, rate) = list[(i + (round == 2 ? 0 : round)) % list.Length];
                if (round == 2 && i == 0) { nm = list[0].name; rate = list[0].rating; }   // the break's own surfer waits in the Final
                float hx = (i - 1) * 9f + (spot.dir == 0 ? 0f : spot.dir * 6f);
                rivals.Add(new Rival { name = nm, rating = rate + bonus, px = hx, hx = hx, pz = 4f + i * 2f, cool = 3f + i * 4f });
            }
            Call("🏆 " + spot.name + " — " + RoundName(round) + ": five minutes, your best two waves count", "#ffd75a");
        }
    }
    void SpawnSet() { setLeft = rng.Next(spot.setMin, spot.setMax + 1); setIdx = 0; setGapT = 0f; Spawn(); }
    void Spawn()
    {
        float k = SetSize[Math.Min(setIdx, SetSize.Length - 1)] * (1f + 0.04f * Math.Min(5, wavesRidden));
        int d = spot.dir != 0 ? spot.dir : (R() < 0.5f ? -1 : 1);
        waves.Add(new Wave
        {
            A0 = Rr(spot.a0Min, spot.a0Max) * k, F = Rr(spot.fMin, spot.fMax), peel = Rr(spot.peelMin, spot.peelMax), dur = Rr(spot.durMin, spot.durMax),
            hollow = R() < spot.hollow || (setIdx == 2 && spot.hollow >= 0.5f), dir = d, peakX = Rr(-spot.jitter, spot.jitter), crestZ = 120f
        });
        var nw = waves[waves.Count - 1];
        // now and then a long one: it runs half as far again and more, with a longer open wall, and stays further out while it does
        float dur0 = nw.dur; nw.isLong = R() < spot.longs; if (nw.isLong) { nw.reach = 42f; nw.dur *= Rr(1.45f, 1.75f); } nw.reach *= 1f + 0.45f * Giant(nw);
        nw.drift = Math.Min(1.2f, 36f / nw.dur);   // (it stands up well out, so there's open water all along in front of it)
        // the other shoulder: quicker to close, shorter, not so steep, seldom hollow
        nw.peel2 = nw.peel * Rr(1.08f, 1.25f); nw.dur2 = dur0 * Rr(0.45f, 0.65f); nw.hollow2 = nw.hollow && R() < 0.3f; nw.st2 = Clamp01(spot.steep * 0.75f + Rr(-0.1f, 0.1f));
        nw.st = Clamp01(spot.steep + Rr(-0.15f, 0.15f)); if (nw.hollow) nw.st = Math.Max(nw.st, 0.85f);   // a hollow wave stands up straight
        int n = 0; float want = spot.sections * (0.6f + 0.8f * R()) * (nw.isLong ? 1.4f : 1f); while (want >= 1f || R() < want) { n++; want -= 1f; if (n >= 3 || want <= 0f) break; }
        for (int i = 0; i < n; i++) nw.sections.Add(new[] { Rr(4.5f, Math.Max(5f, nw.dur - 4f)), Rr(7f, 13f), 0f });
        nw.sections.Sort((a, b) => a[0].CompareTo(b[0]));
        setIdx++; setLeft--;
    }
    // the lip opens and shuts on its own clock, but it waits for a rider who's run on ahead: open when he turns back for it
    float LipClock(Wave w, float dt)
    {
        if (w != W || phase != Phase.Ride || !w.hollow) return dt;
        double sl = Math.Sin(w.lp * 0.45f); bool up = Math.Cos(w.lp * 0.45f) > 0;
        // (waiting, it's never still: it heaves a little wider and a little closer, over and over)
        if (exitT > 0f || (x >= 3.5f && sl > 0.82)) { if (!up || sl > 0.99) w.heave = -1f; else if (sl < 0.84) w.heave = 1f; return sl > 0.7 ? dt * w.heave : 0f; }
        w.heave = 1f; if (x < 3.5f) return dt;
        return x > 6f && !up && sl < 0.5 ? dt * 2.5f : dt;
    }
    void Swells(float dt)
    {
        // the sets: a wave every gap seconds while the set lasts, then the lull
        if (setLeft > 0) { setGapT += dt; if (setGapT >= spot.gap) { setGapT = 0f; Spawn(); if (setLeft == 0) nextSet = spot.lull + Rr(-4f, 6f); } }
        else { nextSet -= dt; if (nextSet <= 0) SpawnSet(); }
        foreach (var w in waves)
        {
            if (w.dead) continue;
            // your wave has the sea to itself: while you're on it the others lie down, so nothing rolls through your ride
            w.hush = Clamp01(w.hush + (w != W && W != null && phase != Phase.Paddle && phase != Phase.Results ? dt / 0.9f : -dt / 2.2f));
            w.rise = Math.Min(1f, w.rise + dt / 2.5f);
            if (!w.broken)
            {
                w.crestZ -= spot.approach * dt; w.g = Clamp01(1f - w.crestZ / 110f);
                if (w.crestZ <= 0f) { w.broken = true; w.tb = 0f; w.g = 1f; }
            }
            else
            {
                w.tb += dt; w.lp += LipClock(w, dt); w.crestZ -= w.drift * dt; if (w.left > 0f) RunSection(w, dt);
                foreach (var sec in w.sections)
                {
                    if (w == W && phase == Phase.Ride && sec[2] < 2f && (tube > 0 || exitT > 0f || SigOn) && w.tb >= sec[0] - 1.7f) { sec[0] += dt; continue; }   // (never on top of a man in the barrel)
                    if (sec[2] == 0f && w.tb >= sec[0] - 1.6f) { sec[2] = 1f; if (w == W && phase == Phase.Ride) Call("SECTION AHEAD! — outrun it or float it", "#ffd27a"); }
                    if (sec[2] == 1f && w.tb >= sec[0]) { sec[2] = 2f; Section(w, sec[1]); }
                }
                bool riding = w == W && (phase == Phase.Ride || phase == Phase.Pop);
                if (!riding && w.tb > w.dur) w.fade -= dt / 4f;
                if (w.crestZ < -62f) w.fade -= dt / 2f;
                if (w.fade <= 0f) { w.fade = 0f; w.dead = true; }
            }
        }
        waves.RemoveAll(w => w.dead && w != W);
    }

    // a section throws: a stretch of the wave ahead goes over in about half a second (never a jump), and the curl runs on with
    // it. Up on the lip you float over it; past its end you've outrun it; caught in it, it carries you through.
    void Section(Wave w, float len) { w.left += len; w.secRate = len / 0.6f; w.jumpT = w.tb; }
    void RunSection(Wave w, float dt)
    {
        float d = Math.Min(w.left, w.secRate * dt); w.left -= d; w.jump += d;
        if (w != W || (phase != Phase.Ride && phase != Phase.Pop)) return;
        x = Math.Max(x - d, phase == Phase.Pop ? 3f : -1f);
        if (w.left > 0f || phase != Phase.Ride || air != null) return;
        if (floatT > 0f || s > 0.82f)
        {
            floatT = 0f; x = Math.Max(x, 0.8f); s = 0.78f; th = -0.7f; v = Math.Max(v, 8f);
            TrickAdd("FLOAT THE SECTION", 120, "section"); Spray(0.8f, RiderY() + 0.4f, ZOf(s), 18);
        }
        else if (x > 0.5f) TrickAdd("OUTRAN THE SECTION", 90, "outran");
        else
        {   // on your feet all the way (in a contest it costs you the combo)
            x = 1.2f; s = Clamp(s, 0.14f, 0.6f); v = Math.Max(v, 7.5f); if (heat) { combo.Clear(); comboT = 0f; }
            Call("THROUGH THE WHITEWATER", "#bfe8ff");
        }
    }
    // which way: the other shoulder, while the wave's young enough to choose
    public void GoOther()
    {
        var w = W ?? commit; if (w == null) return;
        chose = true; pickOk = false; pickT = 0f; float sp = w.Span; w.Flip();
        if (W != null) { x = -x - sp; th = AngD(PI - th); rail = -rail; turnSign = 0; if (phase == Phase.Ride) x = Math.Max(x, 1f); }
        Call(GoingName(w.dir) + (w.better ? "" : " — the short side"), "#bff5c4");
    }

    // a frame; returns true once the results are shown and the player taps to come ashore
    public bool Tick(float dt, Pad p)
    {
        dt = Math.Min(dt, 0.05f); t += dt;
        if (phase == Phase.Results) { resT += dt; Swells(dt); return resT > 1f && (p.ride || p.stall); }
        sessionT += dt;
        Swells(dt);
        switch (phase)
        {
            case Phase.Paddle: Paddle(dt, p); break;
            case Phase.Pop:
            {
                // he stands up by himself, just ahead of the curl; a tap in the green is only a bonus
                popT += dt; float r = 1f - popT / PopTime, ease = Math.Min(1f, dt * 5f); popRing = r;
                x += (Clamp(W.dir * (popX - W.CurlX), 2f + 2f * Clamp01(W.tb / 1.2f), 14f) - x) * ease; s += (0.85f - s) * ease;
                if (Math.Abs(p.x) < 0.25f) pickOk = true;
                if (pickOk && p.x > 0.45f) chose = true;
                if (pickOk && p.x < -0.45f && W.tb < 1.6f) GoOther();
                if ((p.ride && popT > 0.25f) || r <= 0f)
                {
                    int q = r > 0f && Math.Abs(r - 0.2f) < 0.14f * bd.ease ? 2 : 1;
                    phase = Phase.Ride; load = 0f; loading = false; lipTurn = 0f; turnSign = 0; rebound = false; foamT = exitT = sigT = farT = slowT = 0f; dragon = false; StopGlide(); pickT = 0f; th = -1f; v = q == 2 ? 10f : 8.5f;
                    air = null; tube = tubeBank = 0; rail = 0f; floatT = 0f; bogT = 0f; lipTrickT = 0f; hangT = 0f; walkT = 0f; partT = 0f; railGrabbed = barrelGrab = false; turnBottom = turnTop = turnBack = false; speedPts = 0; lipT = 0; combo.Clear(); comboT = 0;
                    TrickAdd(TrDrop, q == 2 ? 80 : 40, "drop");
                }
                break;
            }
            case Phase.Ride: Ride(dt, p); Glide(dt); break;
            case Phase.Wipe:
                wipe -= dt; fallVy -= 10f * dt; fallY += fallVy * dt; fallX -= W.CurlSpeed * dt * 0.2f; fallZ += dt * 2f;
                if (wipe <= 0) BackToPaddle();
                break;
            case Phase.Kick:
                kickT -= dt; if (kickT <= 0) BackToPaddle();
                break;
        }
        if (heat) Rivals(dt);
        if (phase == Phase.Paddle && !free && (heat ? sessionT >= HeatTime : (wavesRidden >= Waves || sessionT >= SessionTime))) Results();
        return false;
    }
    // back out to the line-up, with a soft fade (no long paddle, no whitewater to fight): the next swell's on its way
    void BackToPaddle()
    {
        foreach (var q in waves) if (q != W && q.broken && q.hush > 0.5f && RiderOn(q) == null) q.dead = true;   // (what broke behind your back has gone)
        if (heat && W != null) Judge(score - rideStart);
        px = spot.dir * 5f; pz = Lineup; heading = 0f; pspeed = 0f; W = null; phase = Phase.Paddle; commit = offer = null; backT = 0f; returns++;
    }
    // he's had enough, wherever he is (the menu): what he's done so far is counted up
    public void ComeIn() { if (phase == Phase.Results) return; if (phase != Phase.Paddle) { tube = 0f; dragon = false; air = null; sigT = 0f; BackToPaddle(); } Results(); }
    void Results()
    {
        if (heat) { HeatResults(); return; }
        phase = Phase.Results; resT = 0; if (free) { tier = null; gold = 0; Call("A GOOD SESSION", "#fff2c8"); return; }
        tier = TierFor(score); gold = (int)Math.Round(tier.gold * spot.purse);
        Call(wavesRidden >= Waves ? "SESSION OVER" : sessionT >= SessionTime ? "THE TIDE'S TURNED" : "YOU PADDLE IN", "#fff2c8");
    }

    // ── paddling ──
    public Wave Nearest;   // the swell nearest you, still coming in (for the camera and the screen)
    Rival RiderOn(Wave w) { foreach (var rv in rivals) if (rv.state == 1 && rv.w == w) return rv; return null; }
    void Take(Wave w)
    {
        if (commit == null) chose = false;
        W = w; popX = px; x = w.dir * (px - w.CurlX); s = Clamp(1f - (w.crestZ - pz) / w.F, 0.1f, 0.95f);
        commit = offer = null; Covered = false; warned = false; phase = Phase.Pop; popT = 0f; popRing = 1f; wavesRidden++; rideStart = score;
        Call(Feet(w) + " FT, " + Knights(w) + " HIGH" + (w.isLong && w.better ? ", A LONG ONE" : "") + (w.hollow ? ", AND HOLLOW" : ""), "#fff2c8");
        var rv = RiderOn(w); if (rv == null) return;
        if (rv.t < 1.2f) { rv.state = 2; rv.px = w.CurlX + w.dir * rv.x; rv.pz = w.crestZ - w.F * 0.4f; rv.w = null; Call(rv.name + " pulls back: your wave", "#cfe0ff"); }   // you were both going: he gives it to you
        else if (!interfered) { interfered = true; Call("INTERFERENCE! — " + rv.name + " was on it. Your second-best wave counts half", "#e0563a"); }
    }
    void Paddle(float dt, Pad p)
    {
        backT += dt;
        if (p.stallHeld) { inHold += dt; if (inHold > 1.5f) { Results(); return; } } else inHold = 0f;   // come in: hold STALL a moment (in a heat: the rest of it goes on without you)
        // never a long wait: if nothing's coming, a swell is
        Nearest = null; float nd = 1e9f;
        foreach (var q in waves) { if (q.dead || q.broken) continue; float dq = q.crestZ - pz; if (dq > 0.5f && dq < nd) { nd = dq; Nearest = q; } }
        if (Nearest == null)
        {
            if (setLeft > 0) Spawn(); else SpawnSet();
            if (setLeft <= 0) nextSet = spot.lull; setGapT = 0f;
            Nearest = waves[waves.Count - 1]; Nearest.crestZ = 70f;
        }
        if (commit != null && (commit.dead || commit.broken || p.stall)) commit = null;
        Wave w; float d;
        if (commit != null)
        {   // going: he turns for the beach, paddles, and slides across to the peak as it comes
            if (Math.Abs(p.x) < 0.25f) pickOk = true;   // (a thumb still on the stick from paddling isn't a choice: it counts once it's been let go and pushed again)
            if (pickOk && Math.Abs(p.x) > 0.45f && Math.Sign(p.x) != commit.dir) GoOther();   // lean the way you want to go
            w = commit; d = w.crestZ - pz;
            float left = Math.Max(0.3f, (d - w.F * 0.6f) / spot.approach), tx = w.peakX + w.dir * 1.5f;
            heading = AngD(heading + Clamp(AngD(PI - heading), -2.6f * dt, 2.6f * dt));
            pspeed += (3.2f - pspeed) * 2f * dt;
            px += Clamp((tx - px) / left, -9f, 9f) * dt; pz += Clamp((Lineup - pz) / left, -5f, 5f) * dt;
            if (w.crestZ - pz < w.F * 0.7f && w.g > 0.8f) Take(w);
            return;
        }
        // is this one yours?
        w = Nearest; d = w.crestZ - pz; taken = RiderOn(w);
        offer = d < 34f && pz > -9f && Math.Abs(w.peakX - px) < 30f && taken == null ? w : null;
        if (offer != null && p.ride) { commit = w; chose = false; pickOk = Math.Abs(p.x) < 0.25f; Call("GOING…", "#bff5c4"); return; }

        float mag = (float)Math.Sqrt(p.x * p.x + p.y * p.y), cruise = 0f;
        if (mag > 0.3f) { heading = AngD(heading + Clamp(AngD((float)Math.Atan2(p.x, p.y) - heading), -2.4f * dt, 2.4f * dt)); cruise = 2.2f * Math.Min(1f, mag); }
        else
        {   // left alone: he faces the swells and drifts to the spot
            heading = AngD(heading + Clamp(AngD(0f - heading), -1.2f * dt, 1.2f * dt));
            px += Clamp((w.peakX + w.dir * 1.5f - px) * 0.5f, -1.6f, 1.6f) * dt; pz += Clamp((Lineup - pz) * 0.5f, -2.5f, 2.5f) * dt;
        }
        if (p.ride) pspeed = Math.Min(4.4f, pspeed + 1f);
        pspeed += (cruise - pspeed) * (pspeed > cruise ? 0.7f : 1.5f) * dt;
        px = Clamp(px + (float)Math.Sin(heading) * pspeed * dt, -70f, 70f); pz = Clamp(pz + (float)Math.Cos(heading) * pspeed * dt, -58f, 18f);
        foreach (var q in waves)
        {
            if (q.dead || q.fade < 0.5f) continue;
            float relX = q.dir * (px - q.CurlX), z = q.crestZ - pz;
            if (z < 0f || z > q.F) continue;
            if (q.broken && relX < -1.5f && relX > -q.Span + 1.5f) { pz = Math.Max(-58f, pz - 1.2f * dt); continue; }   // whitewater: it only rocks you
            if (q.g > 0.8f && relX > -4f && relX < 18f && RiderOn(q) == null && z < q.F * 0.8f && Math.Cos(heading) < -0.3 && pspeed > 1.2f) { Take(q); return; }   // caught by hand
        }
    }
    // the soft fade between a ride and the line-up (0..1)
    public float Veil => phase == Phase.Kick ? Clamp01(1f - kickT / 0.4f) : phase == Phase.Wipe ? Clamp01(1f - wipe / 0.4f) : phase == Phase.Paddle ? Clamp01(1f - backT / 0.8f) : 0f;

    // ── the contests ──
    public const float HeatTime = 300f;
    public bool heat, interfered; public int round, place; int rideStart;
    public readonly List<float> myWaves = new List<float>();
    public class Rival { public string name; public float rating, px, pz, cool, x, s, th, t, rideDur, wipeAt, hx; public int state; public Wave w; public readonly List<float> waves = new List<float>(); public bool wiped; }
    public readonly List<Rival> rivals = new List<Rival>();
    public class Standing { public string name; public float a, b, total; public bool you; }
    public readonly List<Standing> standings = new List<Standing>();
    public string lastJudges = "";
    public static string RoundName(int r) => r == 0 ? "Round 1" : r == 1 ? "the Semifinal" : "the Final";
    // each break's surfers (name, how they score a wave on average); the first is the break's own, met in the Final
    public static (string name, float rating)[] RivalsFor(string key) => key switch
    {
        "thornwood" => new[] { ("Ezra the river-boy", 4.0f), ("Hannah of Thornwood", 3.7f), ("Tom the miller's son", 3.3f), ("Little Joanna", 3.5f) },
        "sunfall" => new[] { ("Kai of Sunfall", 5.2f), ("Leilani", 4.8f), ("Old Makoa", 4.5f), ("Pua the net-diver", 4.7f) },
        "mistral" => new[] { ("Old Bran of the Bluffs", 5.6f), ("Rhiannon of the Cliffs", 5.3f), ("Gareth Stormbreak", 5.0f), ("Idris the Gull", 5.1f) },
        "elimpoint" => new[] { ("Miriam of the Springs", 4.9f), ("Old Tamar", 4.5f), ("Joash the palm-climber", 4.3f), ("Little Dinah", 4.4f) },
        "outerbank" => new[] { ("Ithai the Unafraid", 6.0f), ("Selah of the Deep Water", 5.8f), ("Captain Harod", 5.4f), ("Shiphrah", 5.6f) },
        _ => new[] { ("Surfer Zeb", 4.6f), ("Netmender Dara", 4.2f), ("Jonah of the Strand", 3.9f), ("Ruth, Fisher Abner's girl", 4.0f) },
    };
    float Gauss() { float u = Math.Max(1e-6f, R()), v = R(); return (float)(Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(2.0 * Math.PI * v)); }
    // five judges mark the wave you just rode, from the points it made; the top and bottom marks are dropped
    public static float Mark(int pts) => 10f * (1f - Exp(-Math.Max(0, pts) / 6600f));
    void Judge(int pts)
    {
        float m = Mark((int)Math.Round(pts / spot.waveK)); var j = new float[5];
        for (int i = 0; i < 5; i++) j[i] = (float)Math.Round(Clamp(m + Gauss() * 0.25f, 0.1f, 10f) * 10f) / 10f;
        Array.Sort(j); float avg = (float)Math.Round((j[1] + j[2] + j[3]) / 3f * 100f) / 100f;
        myWaves.Add(avg);
        lastJudges = string.Join("  ", Array.ConvertAll(j, q => q.ToString("0.0")));
        Call(avg.ToString("0.00") + " — the judges: " + lastJudges, avg >= 8f ? "#8ef0ff" : avg >= 5f ? "#bff5c4" : "#f4f8ff");
    }
    float RivalMark(Rival rv) => rv.wiped ? Rr(0.5f, 2.5f) : Clamp(rv.rating + Gauss() * 0.9f, 0.8f, 9.8f);
    public static (float a, float b) BestTwo(List<float> w) { var l = new List<float>(w); l.Sort(); l.Reverse(); return (l.Count > 0 ? l[0] : 0f, l.Count > 1 ? l[1] : 0f); }
    // the rivals: sit in the lineup, take a wave of the set when it's theirs, ride it, paddle back out
    void Rivals(float dt)
    {
        foreach (var rv in rivals)
        {
            rv.cool -= dt;
            if (rv.state == 0)
            {
                if (sessionT >= HeatTime) continue;
                rv.px += (rv.hx - rv.px) * 0.2f * dt;
                if (rv.cool > 0f) continue;
                foreach (var w in waves)
                {
                    if (w.dead || w.broken || w.g < 0.85f || w == W || w == commit) continue;
                    float z = w.crestZ - rv.pz, relX = w.dir * (rv.px - w.CurlX);
                    if (z < w.F * 0.3f || z > w.F * 0.7f || Math.Abs(relX) > 14f) continue;
                    bool taken = false; foreach (var o in rivals) if (o != rv && o.state == 1 && o.w == w) taken = true;
                    if (taken || R() > 0.55f) { rv.cool = 2.5f; break; }
                    rv.state = 1; rv.w = w; rv.t = 0f; rv.x = Clamp(relX, 3f, 10f); rv.s = 0.85f; rv.th = -1f;
                    rv.rideDur = Rr(8f, 18f); rv.wiped = R() < 0.13f; rv.wipeAt = rv.wiped ? Rr(1.5f, rv.rideDur) : 99f;
                    break;
                }
            }
            else if (rv.state == 1)
            {   // a ride, sketched: down, up, down along the face near the curl
                rv.t += dt; float ph = rv.t * 2.2f;
                rv.s = 0.5f + 0.38f * (float)Math.Sin(ph); rv.th = 0.9f * (float)Math.Cos(ph);
                rv.x = 2.6f + 1.6f * (float)Math.Sin(rv.t * 0.6f);
                bool over = rv.t >= rv.rideDur || rv.t >= rv.wipeAt || rv.w.dead || rv.w.fade < 0.6f || sessionT >= HeatTime;
                if (over)
                {
                    float m = RivalMark(rv); rv.waves.Add((float)Math.Round(m * 100f) / 100f);
                    if (rv.t >= rv.wipeAt) Call(rv.name + " wipes out", "#cfe0ff");
                    else if (m >= 7.5f) Call(rv.name + ": " + m.ToString("0.00") + "!", "#cfe0ff");
                    rv.px = rv.w.CurlX + rv.w.dir * rv.x; rv.pz = rv.w.crestZ - rv.w.F * (1f - rv.s); rv.state = 2; rv.w = null;
                }
            }
            else
            {   // paddling back out to the lineup
                float tx = rv.hx, tz = 4f, dx = tx - rv.px, dz = tz - rv.pz, d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d < 1f) { rv.state = 0; rv.cool = Rr(10f, 22f); }
                else { rv.px += dx / d * 1.9f * dt; rv.pz += dz / d * 1.9f * dt; }
            }
        }
    }
    void HeatResults()
    {
        phase = Phase.Results; resT = 0; tier = null;
        float left = Math.Max(0f, HeatTime - sessionT);
        foreach (var rv in rivals)
        {   // a rider still out there finishes his wave; if you came in early, the rest of the heat goes on without you
            if (rv.state == 1) { rv.waves.Add((float)Math.Round(RivalMark(rv) * 100f) / 100f); rv.state = 2; rv.w = null; }
            for (float tt = left; tt > 30f; tt -= Rr(40f, 70f)) { rv.wiped = R() < 0.13f; rv.waves.Add((float)Math.Round(RivalMark(rv) * 100f) / 100f); }
        }
        standings.Clear();
        var (ma, mb) = BestTwo(myWaves); if (interfered) mb *= 0.5f;
        standings.Add(new Standing { name = "You", a = ma, b = mb, total = ma + mb, you = true });
        foreach (var rv in rivals) { var (a, b) = BestTwo(rv.waves); standings.Add(new Standing { name = rv.name, a = a, b = b, total = a + b }); }
        standings.Sort((x1, x2) => x2.total.CompareTo(x1.total));
        place = standings.FindIndex(q => q.you) + 1;
        int[] purse = { 150, 80, 40, 15 };
        gold = (int)Math.Round(purse[place - 1] * spot.purse * (1 + round));
        Call(place == 1 && round == 2 ? "🏆 CHAMPION OF " + spot.name.ToUpper() + "!" : place <= 2 && round < 2 ? "THROUGH TO " + RoundName(round + 1).ToUpper() + "!" : "THE HORN — " + (place == 1 ? "1st" : place == 2 ? "2nd" : place == 3 ? "3rd" : "4th"), "#ffd75a");
    }
    public bool Advances => heat && place > 0 && place <= 2 && round < 2;
    public bool Champion => heat && place == 1 && round == 2;

    // ── the trick list ──
    // the stick in the ride's frame: x + is down the line, y + is up the face (toward the wave)
    public static string GrabName(float sx, float sy)
    {
        if (Math.Abs(sx) < 0.35f && Math.Abs(sy) < 0.35f) return "TAIL GRAB";
        if (Math.Abs(sy) >= Math.Abs(sx)) return sy > 0 ? "INDY GRAB" : "STALEFISH";
        return sx > 0 ? "MUTE GRAB" : "LIEN";
    }
    public static string FlipName(float sx, float sy)
    {
        if (Math.Abs(sx) < 0.35f && Math.Abs(sy) < 0.35f) return "KICK FLIP";
        if (Math.Abs(sy) >= Math.Abs(sx)) return sy > 0 ? "ALLEY-OOP" : "RODEO FLIP";
        return sx > 0 ? "SUPERMAN" : "FRONTSIDE FLIP";
    }
    public static int FlipPts(string f) => f == "RODEO FLIP" ? 280 : f == "ALLEY-OOP" ? 240 : f == "FRONTSIDE FLIP" ? 260 : f == "SUPERMAN" ? 210 : 180;
    public static string LipName(float sx, float sy)
    {
        if (Math.Abs(sx) < 0.35f && Math.Abs(sy) < 0.35f) return "OFF THE LIP";
        if (Math.Abs(sy) >= Math.Abs(sx)) return sy > 0 ? "FINS-FREE SNAP" : "REENTRY";
        return sx < 0 ? "TAIL SLIDE" : "LIP SLASH";
    }
    public static int LipPts(string t) => t == "FINS-FREE SNAP" ? 150 : t == "TAIL SLIDE" ? 140 : t == "REENTRY" ? 120 : t == "LIP SLASH" ? 110 : 100;

    // ── the ride's physics (the browser's, in the moving wave's frame) ──
    void Wipeout(string why)
    {
        if (phase != Phase.Ride) return;
        dragon = false; int lost = Pending; combo.Clear(); comboT = 0; tubeBank = 0; tube = 0; air = null; meter = 0f; lipTrickT = hangT = walkT = partT = sigT = 0f;
        phase = Phase.Wipe; wipe = 1.6f; fallX = x; fallY = RiderY(); fallZ = ZOf(s); fallVy = 2f;
        Call(why + (lost > 0 ? " — lost " + lost : ""), "#e0563a"); Spray(x, RiderY() + 0.5f, ZOf(s), 24);
    }
    // ── the signatures ──
    public Sig Signature => bd != null && bd.key != null && Sigs.TryGetValue(bd.key, out Sig q) ? q : null;
    public bool SigOn => sigT > 0f || (air != null && air.sig);
    public float SigP => Signature != null && sigT > 0f ? 1f - sigT / Signature.dur : 0f;   // how far through one on the face, 0..1
    public bool SigReady
    {
        get
        {
            var q = Signature;
            if (q == null || phase != Phase.Ride || meter < 1f || W == null || !W.broken || W.left > 0f || SigOn) return false;
            if (Covered || tube > 0 || exitT > 0f || floatT > 0f || lipTrickT > 0f || walkT > 0f || partT > 0f) return false;
            if (W.dur - W.tb < (q.dur > 0f ? q.dur : 2.4f) + 0.4f || W.crestZ < -45f) return false;   // (no time left on the wave)
            return air == null || (q.up > 0f && !air.special && air.flip == null && air.grabName == null && air.spinT - air.spin < 0.1f);
        }
    }
    void SigGo()
    {
        var q = Signature; meter = 0f; hangT = 0f; loading = false; load = 0f; rebound = false; turnSign = 0; lipTurn = 0f; rail = 0f;
        v = Math.Max(v, W.CurlSpeed + 1f); if (Math.Cos(th) < 0.3) th = 0.2f;
        if (q.up > 0f)
        {
            if (air == null) { s = Math.Max(s, 0.35f); air = new Air { y = RiderY() + 0.05f }; Spray(x, RiderY() + 0.2f, ZOf(s), 14); }
            air.vy = Math.Max(air.vy, 0f) * 0.3f + q.up; air.spinT = air.spin + TAU * q.turns; air.small = false; air.sig = true; air.t = 0f;
        }
        else sigT = q.dur;
        Call(q.name, "#ffd75a");
    }
    void SigTick(float dt, float peel)
    {
        var q = Signature; if (comboT > 0) comboT = 2.6f;
        if (air != null)
        {
            var a = air; a.t += dt; a.vy -= (a.vy > 0 ? q.g : q.fall) * dt; a.y += a.vy * dt; x = Clamp(x + Clamp(v * (float)Math.Cos(th) - peel, x < 3f ? 0f : -3f, x > 14f ? 0f : 5f) * dt, 0.8f, 32f);
            a.spin += Clamp(a.spinT - a.spin, 0f, dt * PI * 2.7f);
            if (q.turns == 0 && a.vy < 0) s += (0.3f - s) * Math.Min(1f, 3f * dt);   // (the giant comes down the whole face)
            if (a.vy < 0 && a.y <= HAt(x, ZOf(s)))
            {
                air = null; slams++; s = Math.Min(s, 0.82f); th = q.turns > 0 ? -0.4f : 0.15f; v = Math.Max(v, peel + (q.turns > 0 ? 2f : 5f));
                TrickAdd(q.name, q.pts, "special", "sig"); Spray(x, RiderY() + 0.4f, ZOf(s), q.turns > 0 ? 16 : 40);
            }
            return;
        }
        // on the face: easy down the line, out in front of the curl, and nothing can touch him
        sigT -= dt; th = AngD(th + Clamp(AngD(0f - th), -2f * dt, 2f * dt)); rail = 0f;
        v += (peel + Clamp((6f - x) * 0.6f, -4f, 4f) - v) * 2.5f * dt; s += (0.5f - s) * 1.5f * dt; x = Math.Max(0.8f, x + (v * (float)Math.Cos(th) - peel) * dt);
        bool over = W.tb > W.dur || W.crestZ < -50f;
        if (sigT <= 0f || over) { sigT = 0f; TrickAdd(q.name, q.pts, "special", "sig"); Spray(x, RiderY() + 0.4f, ZOf(s), 16); }
        if (over) EndWave();
    }
    void Leap()
    {
        float ld = Math.Min(1f, load / 0.9f), up = v * (float)Math.Sin(th); bool high = s > 0.68f && th > 0.1f && Math.Cos(th) > -0.3; load = 0f;
        air = new Air { vy = high ? Clamp(up * 0.8f + 3.2f + 2.6f * ld, 5f, 10.5f) * bd.air : 2.4f + 1.5f * ld, small = !high };
        if (high) { s = 1f; Call("AIR! tap to spin", "#bfe8ff"); Spray(x, RiderY() + 0.2f, ZOf(1f), 12); }
        air.y = RiderY() + 0.05f; rail = 0f; lipTurn = 0f;
    }
    // ── no jumps ── The rules put him where he ought to be (out in front of a section, up on the lip for an air, back on the
    // face after one). Whatever they moved him all at once is kept in off, and glides away: where he's drawn is never a jump.
    public float offX, offY, offZ; readonly float[] gp = new float[3], gv = new float[3], go = new float[3]; bool glideOn, glideHop;
    void StopGlide() { offX = offY = offZ = 0f; glideOn = glideHop = false; for (int i = 0; i < 3; i++) gp[i] = gv[i] = go[i] = 0f; }
    void Glide(float dt)
    {
        if (W == null || dt <= 0f) return;
        float[] q = { W.CurlX + W.dir * x, air != null ? air.y : RiderY(), W.crestZ - ZOf(s) }, off = { offX, offY, offZ };
        if (glideOn && phase == Phase.Ride)
        {
            var j = new float[3]; float big = 0f; for (int i = 0; i < 3; i++) { j[i] = q[i] - gp[i] - gv[i] * dt; big += j[i] * j[i]; }
            bool jump = Math.Sqrt(big) > 0.06 + 3.2 * dt;
            if (jump && (!glideHop || big > 1200f * dt * dt)) { for (int i = 0; i < 3; i++) off[i] -= j[i]; glideHop = true; }      // a jump: keep it back, and let it glide
            else { for (int i = 0; i < 3; i++) { float nv = (q[i] - gp[i]) / dt; if (jump || glideHop) go[i] += gv[i] - nv; gv[i] = nv; } glideHop = false; }   // a new speed: ease into that too
        }
        else { gv[0] = W.dir * W.CurlSpeed; gv[1] = gv[2] = 0f; }
        int n = Math.Max(1, (int)Math.Ceiling(dt * 60f)); float h = dt / n;
        for (int i = 0; i < 3; i++) { gp[i] = q[i]; for (int k = 0; k < n; k++) { go[i] += (-64f * off[i] - 16f * go[i]) * h; off[i] += go[i] * h; } }
        glideOn = phase == Phase.Ride; offX = off[0]; offY = off[1]; offZ = off[2];
    }
    void EndWave() { Bank("RODE IT OUT"); phase = Phase.Kick; kickT = 1.2f; }
    void Ride(float dt, Pad p)
    {
        float A = Ax(x) / W.A0, F = W.F, G = Giant(W), room = 1f + 0.6f * G, face = (float)Math.Sqrt(F * F + W.A0 * W.A0) * 0.9f * (1f + 0.38f * G), peel = W.CurlSpeed;   // (face: how far it is up the face, so a big wave takes longer to climb)
        if (p.sig && SigReady) SigGo();
        if (SigOn) { SigTick(dt, peel); return; }
        bool specialGo = meter >= 1f && ((p.grab && (p.trick || p.trickHeld)) || (p.trick && p.grabHeld));
        if (air != null)
        {
            var a = air; a.t += dt; a.vy -= (a.special ? 9f : 16f) * dt; a.y += a.vy * dt; x += (x < 3f ? Math.Max(0f, v * (float)Math.Cos(th) - peel) : v * (float)Math.Cos(th) - peel) * dt;   // (the wave carries him along with it: he never comes down behind the curl)
            if (specialGo && !a.special)
            {   // ON WINGS OF EAGLES (Isaiah 40:31): he soars, two full turns, and lands it
                a.special = true; meter = 0f; a.vy = Math.Max(a.vy, 0f) + 5f; a.spinT = a.spin + TAU * 2f; a.flip = null; a.grabName = null;
                Call("✝ ON WINGS OF EAGLES", "#ffd75a");
            }
            if (p.ride && !a.special)
            {   // a spin only starts if there's time left in the air to finish it
                float up0 = Math.Max(0f, a.y - HAt(x, ZOf(s))), airLeft = (a.vy + (float)Math.Sqrt(Math.Max(0f, a.vy * a.vy + 32f * up0))) / 16f;
                if (airLeft > (a.spinT + PI - a.spin) / (PI * 3.2f) - 0.1f) a.spinT += PI;
            }
            a.spin += Clamp(a.spinT - a.spin, 0f, dt * PI * (a.special ? 4.5f : 3.2f));
            if (p.stallHeld) a.grab += dt;                                   // (STALL: the old tail grab)
            if (p.grab && a.grabName == null && !a.special) a.grabName = GrabName(p.x, p.y);
            if (p.grabHeld && a.grabName != null) a.grab2 += dt;
            if (p.trick && !p.grab && a.flip == null && !a.special && a.vy > -3f) { a.flip = FlipName(p.x, p.y); a.flipP = 0f; Call(a.flip + "!", "#bfe8ff"); }
            if (a.flip != null && a.flipP < 1f) a.flipP = Math.Min(1f, a.flipP + dt / 0.55f);
            float ground = HAt(x, ZOf(s));
            if (a.y <= ground && a.vy < 0)
            {
                if (a.special || a.spinT - a.spin < 1.6f) a.spin = a.spinT;   // (the last of a spin finishes itself as he lands)
                float off = Math.Abs(AngD(a.spin % TAU));
                bool clean = off < 0.6f || (Math.Abs(off - PI) < 0.5f && a.spin >= PI - 0.1f);
                if (a.spinT - a.spin > 0.3f || !clean) { air = null; Wipeout("OVER-ROTATED"); return; }
                if (a.flip != null && a.flipP < 0.75f) { air = null; Wipeout("BAILED THE " + a.flip); return; }
                int turns = (int)Math.Round(a.spin / PI), pts = 120 + turns * 90 + (int)Math.Round(Math.Min(1.2f, a.grab) * 80f);
                bool small = a.small; air = null; loading = false; load = 0f;
                if (small) { v *= 0.97f; if (turns > 0 || a.grabName != null || a.flip != null) TrickAdd((turns > 0 ? turns * 180 + " " : "") + "HOP", 30 + turns * 70, "hop", "hop" + turns); }
                else { s = 0.82f; th = -0.5f; v *= 0.94f; }
                if (a.special) { TrickAdd("✝ ON WINGS OF EAGLES (720)", 560, "special", "eagles"); Spray(x, RiderY() + 0.4f, ZOf(s), 30); }
                else if (!small) TrickAdd((turns > 0 ? turns * 180 + " " : "") + TrAir + (a.grab > 0.25f ? " · GRAB" : ""), pts, "air", "air" + turns);
                if (a.grabName != null) TrickAdd(a.grabName, 60 + (int)Math.Round(Math.Min(1.2f, a.grab2) * 100f), "grab", a.grabName);
                if (a.flip != null) TrickAdd(a.flip, FlipPts(a.flip), "flip", a.flip);
                if (!small) TrickAdd(TrLand, 40, "land");
            }
            return;
        }
        // the signature moves on the wave: in or by the barrel THE RED SEA PARTS, anywhere else on the face WALKING ON WATER
        if (specialGo && floatT <= 0f && lipTrickT <= 0f && walkT <= 0f && partT <= 0f)
        {
            meter = 0f; hangT = 0f;
            if (W.hollow && W.broken && x < 3f && s < 0.9f) { partT = 4f; tube = Math.Max(tube, 0.01f); Call("✝ THE RED SEA PARTS", "#ffd75a"); }
            else { walkT = 3f; Call("✝ WALKING ON WATER", "#ffd75a"); }
        }
        if (walkT > 0f)
        {   // he walks the face, untroubled: down the line, fast, and no whitewater can take him
            walkT -= dt; th = AngD(th + Clamp(AngD(-0.15f - th), -2f * dt, 2f * dt)); rail = 0f;
            v += (12f - v) * 2f * dt; s += (0.45f - s) * 1.5f * dt; x = Math.Max(0.8f, x + (v * (float)Math.Cos(th) - peel) * dt);
            if (walkT <= 0f) TrickAdd("✝ WALKING ON WATER", 460, "special", "walk");
            if (comboT > 0) comboT = 2.6f;
            if (W.tb > W.dur || W.crestZ < -50f) EndWave();
            return;
        }
        if (partT > 0f) { partT -= dt; if (partT <= 0f && tube <= 0f) TrickAdd("✝ THE RED SEA PARTS", 300, "special", "redsea"); }
        // floating along the breaking lip: hold on, steer down to come off it
        if (floatT > 0f)
        {
            floatT += dt; s = 1f; th = 0f; v = Math.Max(3f, v - dt * 1.5f); x += (v - peel) * dt;
            float wantDown = (float)Math.Atan2(p.y, p.x);
            if ((Math.Sqrt(p.x * p.x + p.y * p.y) > 0.3f && Math.Sin(wantDown) < -0.3f) || floatT > 1.9f || x < -1.2f)
            {   // (or he comes down by himself)
                x = Math.Max(x, 0.5f);
                int pts = 45 + (int)Math.Round(Math.Min(1.6f, floatT) * 55f); floatT = 0f; s = 0.84f; th = -0.7f; v += 1.5f;
                TrickAdd("FLOATER", pts, "floater"); Spray(x, RiderY() + 0.3f, ZOf(s), 12);
            }
            if (comboT > 0) comboT = 2.6f;   // (the combo waits while you're up there)
            return;
        }
        // a lip trick under way: up on the lip a moment, then back down the face
        if (lipTrickT > 0f)
        {
            lipTrickT -= dt; s = Math.Min(1f, s + dt); v = Math.Max(3f, v - 2f * dt); x += (v * 0.6f - peel) * dt;
            if (lipTrickT <= 0f) { th = -0.8f; s = 0.85f; v += 1f; TrickAdd(lipTrick, LipPts(lipTrick), "lip", lipTrick); Spray(x, RiderY() + 0.3f, ZOf(s), 16); }
            else if (x < -1.6f) { lipTrickT = 0f; Wipeout("CAUGHT BY THE WHITEWATER"); return; }
            if (comboT > 0) comboT = 2.6f;
            return;
        }
        if (p.trick && !p.grab && s > 0.86f && x < 6f && x > -1f && air == null)
        {
            lipTrick = LipName(p.x, p.y); lipTrickT = 0.6f; hangT = 0f; Call(lipTrick + "!", "#bfe8ff"); return;
        }
        // the nose-ride: hold TRICK on the face (no turning while you're up there)
        if (p.trickHeld && s < 0.75f && Math.Abs(rail) < 0.45f && !p.grabHeld)
        {
            hangT += dt; rail *= 0.8f; v += (9f - v) * 0.8f * dt; th = AngD(th + Clamp(AngD(-0.1f - th), -0.8f * dt, 0.8f * dt));
            s += v * (float)Math.Sin(th) / F * dt; x += (v * (float)Math.Cos(th) - peel) * dt;
            if (hangT > 3.5f * bd.hang) { hangT = 0f; Wipeout("NOSE-DIVED"); return; }
            if (x < -1.6f && W.broken) { hangT = 0f; Wipeout("CAUGHT BY THE WHITEWATER"); return; }
            if (comboT > 0) comboT = 2.6f;
            return;
        }
        if (hangT > 0f) { if (hangT > 0.5f) TrickAdd(hangT > 1.4f ? "HANG TEN" : "HANG FIVE", 40 + (int)Math.Round(Math.Min(3f * bd.hang, hangT) * 70f * Math.Min(1.5f, bd.hang)), "nose", hangT > 1.4f ? "hang10" : "hang5"); hangT = 0f; }
        // a rail grab in a hard carve; grabbing the rail in the barrel
        if (p.grab && Math.Abs(rail) > 0.6f && !railGrabbed && tube <= 0f) { railGrabbed = true; TrickAdd("RAIL GRAB", 60 + (int)Math.Round(v * 3f), "railgrab", "railgrab"); }
        if (Math.Abs(rail) < 0.3f) railGrabbed = false;
        if (p.grab && tube > 0f && !barrelGrab) { barrelGrab = true; Call("GRABBING THE RAIL", "#8ef0ff"); }
        // steer: the stick asks for a heading (right is down the line, up is up the face); your weight leans the board onto
        // its rail, and the rail carves the turn: tighter with speed
        // The stick: how far you push is how hard he leans. A nudge draws a long easy line, all the way over buries the rail.
        // Straight up or down still runs a little down the line, so a turn always flows on into the next.
        float open = LipOpen(); bool canTube = W.hollow && open > (Covered ? 0.45f : 0.65f) && (Covered || open > 0.8f || Math.Cos(W.lp * 0.45f) > 0);   // (never into a barrel that's shutting)
        float mag = Math.Min(1f, (float)Math.Sqrt(p.x * p.x + p.y * p.y)), want;
        bool hands = mag > 0.14f; float push = hands ? (float)Math.Pow((mag - 0.14f) / 0.86f, 1.35f) : 0f;
        // the first moments, while the wave's just breaking: hold the stick the other way and you take the other shoulder
        if (Math.Abs(p.x) < 0.25f) pickOk = true;
        pickT = pickOk && p.x < -0.6f && W.tb < 1.6f && -x - W.Span > -10f ? pickT + dt : 0f;
        if (pickT > 0.12f) { pickT = 0f; GoOther(); return; }
        if (hands)
        {
            want = (float)Math.Atan2(p.y, p.x + (p.x > -0.3f * mag ? 0.28f * mag : 0f));
            if (Math.Cos(want) >= 0) want = Math.Max(want, -1.33f * Clamp01(s / 0.28f));   // at the bottom he runs out flat instead of digging in
        }
        else want = Clamp(((Covered || (p.stallHeld && canTube) ? 0.6f : 0.5f + 0.17f * (float)Math.Sin(W.tb * 1.15f)) - s) * 1.5f, -0.6f, 0.6f);   // hands off: he trims along, drawing easy lines up and down the face
        // the barrel: STALL, or just pulling the stick back by an open one, lets it come over him and sits him deeper. Pushing on
        // down the line (or JUMP) drives him out; left alone he drifts slowly toward the light. Up and down still move him on the face.
        bool drive = Covered && (p.x > 0.35f || loading), slot = !drive && (p.stallHeld || (canTube && x < 3f && p.x < -0.35f && Math.Cos(th) > 0.3 && !rebound));
        if ((Covered && !rebound) || (slot && canTube && x < 3f && p.x < 0.3f && Math.Cos(th) > 0.3)) { want = Clamp((0.52f + 0.16f * p.y - s) * 1.6f, -0.7f, 0.7f); hands = false; }
        if (exitT > 0f) { want = Clamp((0.45f - s) * 1.2f, -0.4f, 0.4f); hands = false; rebound = false; }
        if (lipTurn > 0f) { lipTurn -= dt; want = -1f; hands = true; push = 1f; }   // off the top: the lip turns him back down
        // a cutback runs back to the foam and rebounds off it by itself
        if (Math.Cos(th) < 0.2 && x < 1.4f + 0.26f * (peel - v * (float)Math.Cos(th))) rebound = true;
        if (rebound) { if (Math.Cos(th) > 0.6) rebound = false; else { want = s < 0.3f ? 0.3f : 0f; hands = true; push = 1f; } }
        // turning right round, he goes one way about it and sticks to it: over the shoulder you lean on, else down the face from high, up it from low
        float err = AngD(want - th);
        if (Math.Abs(err) > 1.9f)
        {
            if (turnSign == 0) { bool viaDown = s > 0.22f && (Math.Abs(p.y) > 0.3f && !rebound ? p.y < 0f : s > 0.45f); turnSign = (Math.Cos(th) >= 0) == viaDown ? -1 : 1; }
            err = Math.Abs(err) * turnSign;
        }
        else turnSign = 0;
        float leanT = hands ? Clamp(err * 1.9f, -1f, 1f) * (0.35f + 0.65f * push) : Clamp(err * 1.2f, -0.6f, 0.6f);
        rail += (leanT - rail) * (1f - Exp(-(hands ? 8.5f : 6f) * sens * dt));   // the weight goes over smoothly, never in a jerk
        // how the board suits the wave: some come alive on small ones, some need a giant
        float fit = Clamp01((W.A0 - 2.5f) / 6f), zip = bd.small + (bd.big - bd.small) * fit;
        float turnK = (1.5f + 2.7f * Clamp01(v / 12f)) * (0.6f + 0.4f * sens) * bd.turn, d = rail * turnK * dt;
        if (Math.Sign(d) == Math.Sign(err) && Math.Abs(d) > Math.Abs(err)) d = err;
        th = AngD(th + d);
        // JUMP (the same button as RIDE): hold it and he crouches, which picks up speed (most of it going down the face, and only
        // for a second or so); let go and he jumps. High on the face that's an air, low down a hop.
        if (p.ride) { loading = true; load = 0f; }
        if (loading && p.rideHeld)
        {
            load += dt; float fresh = load < 1.4f ? 1f : 0.25f, down = Math.Sin(th) < 0.1 ? 1f : 0.35f;
            v += 6.5f * zip * fresh * down * Math.Max(0f, 1f - v / (17f + 6f * G)) * dt;
        }
        pumpPulse = loading ? Math.Min(1f, load / 0.5f) : Math.Max(0f, pumpPulse - dt * 4f);
        if (loading && !p.rideHeld) { loading = false; if (!Covered) { Leap(); return; } }
        // speed: down the face is free speed, up costs it; near the curl the wave drives you; stalling sheds it; a hard carve scrubs it
        stall = slot && exitT <= 0f; float st = SteepAt(W, x), big = Clamp((float)Math.Sqrt(W.A0 / 4.5f), 0.85f, 1.35f), steep = A * (0.8f + 0.55f * st * s) * big, near = Exp(-Math.Max(0f, x) / 10f);
        v += (-(float)Math.Sin(th) * 9.5f * steep * (Math.Sin(th) < 0 ? zip * (1f + 0.15f * G) : 1f - 0.42f * G) + 3.2f * zip * near * A - (v - 4f) * 0.35f - (stall && !Covered ? 6f : 0f) - rail * rail * Math.Max(0f, v - 3f) * 0.3f) * dt;
        // the wave looks after you: hands off, he keeps pace just ahead of the curl; steering, a push if it's about to catch you
        // (STALL in the barrel: he sits deep and stays there; let go and he comes out)
        if (peel > 0f)
        {
            if (stall && Covered) v += (peel + (-3.5f - x) * 0.7f - v) * 2.5f * dt;
            else if (Covered) v += (peel + (drive ? 5f : 1.6f) - v * (float)Math.Cos(th)) * 3f * dt;
            else if (exitT <= 0f && !hands && !stall && !loading) v += (Math.Max(W.tb < 2f ? 5f : 0f, peel + (4.5f + 2f * (float)Math.Sin(W.tb * 0.6f) - x) * 0.7f) - v) * 2.5f * dt;
            float edge = stall ? (canTube ? -99f : 2.2f) : 2f;
            if (x < edge && !Covered && exitT <= 0f && Math.Cos(th) > -0.2) { v += 7f * (edge - x) * dt; x += Math.Min(1f, edge - x) * (1.6f + 0.9f * Math.Max(0f, peel - v * (float)Math.Cos(th))) * dt; }
        }
        // out ahead of the wave the shoulder goes flat: it lets him run on a way, then holds him to its own pace
        if (peel > 0f && x > 19f * room && v * Math.Cos(th) > peel) v -= Math.Min((x - 19f * room) * 0.9f, 12f) * dt;
        v = Clamp(v, 1.5f, 17f * Clamp(zip, 0.92f, 1.12f) * (1f + 0.38f * G));
        // all the way over at a crawl, the rail catches
        if (Math.Abs(rail) > 0.85f && v < 3.2f) { bogT += dt; if (bogT > 0.6f) { bogT = 0f; rail = 0f; v = 4.5f; Call("A WOBBLE", "#f0a050"); } } else bogT = Math.Max(0f, bogT - dt);
        s += v * (float)Math.Sin(th) / face * dt; x += (v * (float)Math.Cos(th) - peel) * dt; if (W.broken) x = Math.Min(x, 32f * room);
        // run too far out in front and the wave goes flat under him; stall too long and she runs him over. Both give fair warning.
        if (peel > 0f && x > 17f * room && W.tb > 2.5f && exitT <= 0f) { if (farT <= 0f) Call("TOO FAR OUT — back to the curl!", "#ffd27a"); farT += dt; if (farT > 2.6f) { Wipeout("LOST THE WAVE"); return; } } else farT = Math.Max(0f, farT - 2f * dt);
        if (p.stallHeld && stall && !Covered && !canTube && W.tb > 1.5f) { float was = slowT; slowT += dt; if (was < 1.3f && slowT >= 1.3f) Call("TOO SLOW — let go of STALL!", "#ffd27a"); if (slowT > 2.8f) { Wipeout("STALLED OUT"); return; } } else slowT = Math.Max(0f, slowT - 2f * dt);
        if (s < 0f) { s = 0f; if (Math.Sin(th) < 0 && turnSign == 0) th = AngD(th + AngD((Math.Cos(th) >= 0 ? 0f : PI) - th) * Math.Min(1f, dt * 9f)); }
        // up at the lip: loaded, you fly; holding up by the curl, you float along it; else it turns you back down the face
        if (s >= 1f)
        {
            float up = v * (float)Math.Sin(th); s = 1f;
            if (loading && up > 2.5f && !Covered) { loading = false; Leap(); return; }
            if (W.broken && x < 4f && x > -1f && up > 1.2f && hands && p.y > 0.3f) { floatT = 0.001f; rail = 0f; loading = false; Call("ON THE LIP — steer down to land it", "#bfe8ff"); return; }
            if (up > 0.5f && lipTurn <= 0f) lipTurn = 0.4f;
        }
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
        bool pinch = open < 0.72f && Math.Cos(W.lp * 0.45f) < 0 && partT <= 0f;
        bool covered = !pinch && exitT <= 0f && open > 0.32f && x < 1.2f && x > -8f && s > 0.15f && s < 0.85f && ZOf(s) < LipR(x) * open * 0.95f;
        Covered = covered;
        bool dying = W.tb > W.dur || W.crestZ < -50f;
        if (covered && open < 0.9f && Math.Cos(W.lp * 0.45f) < 0 && partT <= 0f && !warned) { warned = true; Call("SHE'S CLOSING — drive for the light!", "#ffd27a"); }
        if (!covered) warned = false;
        if (covered) { if (tube <= 0) { dragon = meter >= 0.5f; Call(dragon ? "⚔ SLAYING THE BARREL DRAGON" : "COVERED! — hold your line", dragon ? "#ffd75a" : "#8ef0ff"); } tube += dt; tubeBank += dt * (80f + 35f * Math.Max(0f, -x)) * (barrelGrab ? 1.3f : 1f) * (partT > 0f ? 2f : 1f); }
        if (tube > 0 && (!covered || dying))   // (the wave dying under him lets him out too)
        {
            // on his way out as she closes: the barrel spits him out the end in a blast of spray
            bool late = stall && !dying, spat = x < 0.8f, slipped = spat && !dying && !pinch;   // (held on till she shut: half the points; slid off his line: out he comes, but no barrel)
            if (late && spat && pinch && tube > 0.4f) { Wipeout("SHE SHUT ON YOU"); return; }   // (still digging in deep when she closed)
            if (tube > 0.4f || spat) { exitT = 1.6f; loading = false; Spray(0.5f, RiderY() + 0.6f, ZOf(s), 30); }
            if (tube > 0.4f && !slipped)
            {
                int pts = (int)Math.Round((tubeBank + 60f) * (spat && late ? 0.5f : 1f)); barrelsMade++; TrickAdd(TrBarrel + " " + tube.ToString("0.0") + "s" + (barrelGrab ? " · RAIL GRAB" : ""), pts, "barrel");
                if (dragon) dragons++;
                if (dragon) TrickAdd("⚔ SLAYING THE BARREL DRAGON", 130 + (int)Math.Round(60f * Math.Min(6f, tube)), "special", "dragon");
                if (partT > 0f || partWas) TrickAdd("✝ THE RED SEA PARTS", 300, "special", "redsea");
                Call((spat ? late ? "SHE SHUT — SPAT OUT! " : "SPAT OUT! " : "MADE IT OUT! ") + (dragon ? "⚔ THE DRAGON IS SLAIN" : TrBarrel), dragon ? "#ffd75a" : "#8ef0ff");
            }
            tube = 0; tubeBank = 0; barrelGrab = false; partWas = false; dragon = false;
        }
        // out he comes: the barrel spits, and it blows him clear of the lip onto the open face with all that speed
        if (exitT > 0f) { exitT -= dt; x += Clamp((8f - x) * 2.2f, 0f, 7.5f) * dt; v = Math.Max(v, peel + 1.5f); v += (peel + 3.5f - v) * 3f * dt; foamT = 0f; if (x > 7.2f) exitT = 0f; }
        // the whitewater: fall behind it and you're taken (deep in the barrel it takes you too)
        if (partT > 0f) { partWas = true; if (x < -6f) x = -6f; }   // the sea holds back while it's parted
        if (rebound && x < -1f) x = -1f;
        // in the foam and not in the barrel: it's never left at that, it carries him back out in front
        if (W.broken && W.left <= 0f && !covered && tube <= 0 && x < 0.6f && !(canTube && stall && s > 0.15f)) foamT += dt; else foamT = Math.Max(0f, foamT - dt * 3f);
        if (foamT > 0.5f) { foamT = 0f; rebound = false; turnSign = 0; x = Math.Max(x, 0.8f); s = Math.Max(s, 0.14f); th = 0.2f; rail = 0f; v = Math.Max(v, peel + 4f); Spray(0.5f, RiderY() + 0.4f, ZOf(s), 18); Call("THROUGH THE WHITEWATER", "#bfe8ff"); }
        if (W.broken && W.left <= 0f && exitT <= 0f && x < (covered ? -8f : -1.6f)) { Wipeout(covered ? "THE BARREL CLOSED ON YOU" : "CAUGHT BY THE WHITEWATER"); return; }
        // a little score for speed in the pocket (5 a second at speed 10; the browser gave 14)
        if (x > -1f && x < 7f && v > 7f) { speedPts += dt * 5f * (v / 10f); if (speedPts >= 1f) { int k = (int)speedPts; score += k; speedPts -= k; } }
        if (comboT > 0) { comboT -= dt; if (comboT <= 0) Bank(combo.Count > 1 ? "COMBO ×" + Mult : ""); }
        if (W.tb > W.dur || W.crestZ < -50f) EndWave();
    }
}
