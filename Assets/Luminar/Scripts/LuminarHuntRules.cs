using System;
using System.Collections.Generic;

// The hunt, the fire and the pan: the rules alone. Kept in step with Web/hunt/rules.js, line for line, so what's tuned on the
// phone is what plays here. Metres and seconds; a heading h looks along (sin h, cos h).
//   SENSES: every animal watches, listens and smells, and what it makes of you is one number, its wariness (0..1): at 0.4 it
//     lifts its head and looks your way; at 1 it goes. Hold still and it settles again.
//   ARROWS: a shaft is swept along its whole path each step against the animal's real shape, so it can't pass through one
//     between frames, and can't sail over one it was plainly aimed at.
public static class LuminarHuntRules
{
    public const double Alert = 0.4, Full = 0.9, G = 9.8;   // Full: seconds to a full draw

    public sealed class Kind
    {
        public string id, name, meat; public double y, L, r, hy, hz, hr, sight, run, walk; public int n;
        public Kind(string id, string name, double y, double L, double r, double hy, double hz, double hr, double sight, double run, double walk, string meat, int n)
        { this.id = id; this.name = name; this.y = y; this.L = L; this.r = r; this.hy = hy; this.hz = hz; this.hr = hr; this.sight = sight; this.run = run; this.walk = walk; this.meat = meat; this.n = n; }
    }
    public static readonly Kind Doe = new Kind("doe", "doe", 0.80, 0.44, 0.21, 1.16, 0.60, 0.14, 48, 10.5, 1.1, "venison", 2),
        Stag = new Kind("stag", "stag", 1.02, 0.56, 0.27, 1.50, 0.76, 0.18, 54, 11.5, 1.2, "venison", 3),
        Rabbit = new Kind("rabbit", "rabbit", 0.15, 0.13, 0.12, 0.26, 0.18, 0.09, 26, 8.0, 0.9, "rabbitMeat", 1),
        Grouse = new Kind("grouse", "grouse", 0.18, 0.12, 0.13, 0.30, 0.15, 0.07, 22, 9.0, 0.5, "fowl", 1),
        Hart = new Kind("hart", "White Hart", 1.02, 0.56, 0.27, 1.50, 0.76, 0.18, 60, 12.0, 1.0, null, 0);
    public static readonly Kind[] Kinds = { Doe, Stag, Rabbit, Grouse, Hart };

    static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;
    public static double Wrap(double a) { while (a > Math.PI) a -= 2 * Math.PI; while (a < -Math.PI) a += 2 * Math.PI; return a; }
    static double Turn(double h, double to, double by) => h + Clamp(Wrap(to - h), -by, by);
    static double Hyp(double a, double b) => Math.Sqrt(a * a + b * b);

    public sealed class Trunk { public double x, z, r, h; }
    public sealed class Bush { public double x, z, r; }
    public sealed class Hunter { public double x, z, speed; public bool crouch, brush; }
    public sealed class Shot { public Beast b; public bool clean, wing, run, unseen; public double d; }
    public sealed class Beast
    {
        public int id; public Kind k; public double x, z, y, up, h, hx, hz, t, w, v, h0, zig, zag, hurt, track, fly, gone, to; public double side = 1;
        public string st = "graze", act = "eat"; public bool scared, clean, away; public Shot shot; public bool ran;
    }
    public sealed class Arrow { public double x, y, z, vx, vy, vz, t, d, x0, z0; public bool on = true, gone, wood; }
    public struct Mark { public double x, y, z, d; public Beast b; }
    public struct Take { public string meat; public int n, hide; public bool clean; }

    public sealed class Wood
    {
        public Func<double, double, double> Ground; public Func<double, double, double, bool> Inside; public Func<double, double, bool> Keep;   // Inside(x, z, margin); Keep: leave this place be
        public Func<double, double> CentreX = _ => 0, CentreZ = _ => 0; public Func<double> Rnd;
        public readonly List<Beast> beasts = new List<Beast>(); public readonly List<Arrow> arrows = new List<Arrow>();
        public double windA, windS = 0.7, windTo, t; int next = 1;
        readonly Dictionary<long, List<Trunk>> grid = new Dictionary<long, List<Trunk>>(); readonly Dictionary<long, List<Bush>> bushes = new Dictionary<long, List<Bush>>();
        public Action<Beast, string> OnBolt; public Action<Beast> OnAlert, OnDown; public Action<Shot> OnHit; public Action<Arrow> OnStuck; public Action<Beast, double, double, double> OnTrack;

        public Wood(Func<double> rnd) { Rnd = rnd; windA = rnd() * 6.283; windTo = rnd() * 6.283; }
        static long Key(int a, int b) => ((long)a << 32) ^ (uint)b;
        static int Sq(double v) => (int)Math.Floor(v / 8);
        public void AddTrunk(double x, double z, double r, double h) { long k = Key(Sq(x), Sq(z)); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<Trunk>(); l.Add(new Trunk { x = x, z = z, r = r, h = h }); }
        public void AddBush(double x, double z, double r) { long k = Key(Sq(x), Sq(z)); if (!bushes.TryGetValue(k, out var l)) bushes[k] = l = new List<Bush>(); l.Add(new Bush { x = x, z = z, r = r }); }

        public Trunk TrunkAt(double x, double z, double pad)
        {
            int cx = Sq(x), cz = Sq(z);
            for (int a = -1; a < 2; a++) for (int b = -1; b < 2; b++) if (grid.TryGetValue(Key(cx + a, cz + b), out var l))
                foreach (var q in l) if ((x - q.x) * (x - q.x) + (z - q.z) * (z - q.z) < (q.r + pad) * (q.r + pad)) return q;
            return null;
        }
        public int Trees(double x, double z, double within) { int n = 0, s = (int)Math.Ceiling(within / 8), cx = Sq(x), cz = Sq(z); for (int a = -s; a <= s; a++) for (int b = -s; b <= s; b++) if (grid.TryGetValue(Key(cx + a, cz + b), out var l)) foreach (var q in l) if (Hyp(q.x - x, q.z - z) < within) n++; return n; }
        public bool InBrush(double x, double z)
        {
            int cx = Sq(x), cz = Sq(z);
            for (int a = -1; a < 2; a++) for (int b = -1; b < 2; b++) if (bushes.TryGetValue(Key(cx + a, cz + b), out var l)) foreach (var q in l) if ((x - q.x) * (x - q.x) + (z - q.z) * (z - q.z) < q.r * q.r) return true;
            return false;
        }
        public bool Screened(double ax, double az, double bx, double bz)   // a trunk between them hides one from the other
        {
            double dx = bx - ax, dz = bz - az, d = Math.Sqrt(dx * dx + dz * dz); int n = (int)Math.Ceiling(d / 0.8);
            for (int i = 1; i < n; i++) { double u = (double)i / n; if (u * d > 1 && (1 - u) * d > 1 && TrunkAt(ax + dx * u, az + dz * u, 0.0) != null) return true; }
            return false;
        }

        // ---------- the animals ----------
        public Beast Add(Kind k, double x, double z) { var b = new Beast { id = next++, k = k, x = x, z = z, y = Ground(x, z), h = Rnd() * 6.283, hx = x, hz = z }; b.t = 2 + Rnd() * 6; beasts.Add(b); return b; }
        public List<Beast> Place(Kind kind, int n, Hunter P, double far, bool deer = false)   // a few together, well away from him, where there's room (deer: a stag and does)
        {
            var got = new List<Beast>();
            for (int t = 0; t < 80; t++)
            {
                double a = Rnd() * 6.283, d = far + Rnd() * 34, x = P.x + Math.Sin(a) * d, z = P.z + Math.Cos(a) * d; if (!Inside(x, z, 8) || TrunkAt(x, z, 1.4) != null) continue; if (Keep != null && Keep(x, z)) continue;
                for (int i = 0; i < n; i++) { double bx = x + (i > 0 ? (Rnd() - 0.5) * 9 : 0), bz = z + (i > 0 ? (Rnd() - 0.5) * 9 : 0); if (TrunkAt(bx, bz, 0.8) != null) continue; got.Add(Add(deer ? (i > 0 ? Doe : Stag) : kind, bx, bz)); }
                return got;
            }
            return got;
        }
        public double Sense(Beast b, Hunter P)   // how fast its wariness climbs this instant (0 = it makes nothing of him)
        {
            double dx = P.x - b.x, dz = P.z - b.z, d = Math.Sqrt(dx * dx + dz * dz) + 0.01, rate = 0; var k = b.k;
            double stance = P.crouch ? 0.42 : 1, move = P.speed < 0.15 ? 0.3 : P.speed < 1.7 ? 0.6 : P.speed < 3.6 ? 1 : 1.6, cover = P.brush ? (P.crouch ? 0.22 : 0.6) : 1;
            if (d < k.sight)
            {
                double off = Math.Abs(Wrap(Math.Atan2(dx, dz) - b.h)), cone = off < 1.2 ? 1 : off < 2.35 ? 0.65 : 0.12, head = b.act == "eat" ? 0.4 : 1, near = 1 - d / k.sight;
                if (!Screened(P.x, P.z, b.x, b.z)) rate += 1.9 * stance * move * cover * cone * head * near * near;
            }
            double noise = P.speed < 0.15 ? 0 : P.crouch ? 3.2 : P.speed < 1.7 ? 6 : P.speed < 3.6 ? 14 : 30; if (P.brush) noise *= 1.35; if (d < noise) rate += 1.4 * (1 - d / noise);
            double down = -(dx / d) * Math.Sin(windA) - (dz / d) * Math.Cos(windA); if (down > 0.6 && d < 42) rate += 0.2 * windS * (down - 0.6) / 0.4 * (1 - d / 42);   // his scent on the wind
            if (d < 3.5) rate += 1.2; return rate;
        }
        public void Bolt(Beast b, double fx, double fz, string why)
        {
            if (b.st == "flee" || b.st == "fly" || b.st == "down") return; b.st = b.k == Grouse ? "fly" : "flee"; b.act = "run"; b.w = 1; b.h0 = Math.Atan2(b.x - fx, b.z - fz) + (Rnd() - 0.5) * 0.8; b.t = b.k == Rabbit ? 3 + Rnd() * 1.5 : 5 + Rnd() * 2; b.fly = 0; b.ran = true; OnBolt?.Invoke(b, why);
            foreach (var c in beasts) if (c != b && c.k.meat == b.k.meat && (c.st == "graze" || c.st == "alert") && Hyp(c.x - b.x, c.z - b.z) < 16) { c.w = Math.Max(c.w, 0.99); c.st = "alert"; c.t = 0.25 + Rnd() * 0.5; c.scared = true; }
        }
        void StepBeast(Beast b, Hunter P, double dt)
        {
            if (b.st == "down") { b.gone += dt; return; }
            var k = b.k; double d = Hyp(P.x - b.x, P.z - b.z), want = 0;
            if (b.st == "graze" || b.st == "alert")
            {
                double s = Sense(b, P); b.w = Clamp(b.w + (s - (b.st == "alert" ? 0.10 : 0.12)) * dt, 0, 1);
                if (b.w >= 1) { Bolt(b, P.x, P.z, "seen"); return; }
                if (b.st == "graze" && b.w > Alert) { b.st = "alert"; b.act = "look"; b.t = 3 + Rnd() * 2; OnAlert?.Invoke(b); }
                if (b.st == "alert") { b.t -= dt; if (b.scared && b.t <= 0) { b.scared = false; Bolt(b, P.x, P.z, "herd"); return; } if (b.k != Grouse) b.h = Turn(b.h, Math.Atan2(P.x - b.x, P.z - b.z), 1.6 * dt); if (!b.scared && b.w < 0.18 && b.t <= 0) { b.st = "graze"; b.act = "eat"; b.t = 3 + Rnd() * 4; } }
                else
                {
                    b.t -= dt;
                    if (b.t <= 0) { double q = Rnd(); b.act = b.act == "eat" ? (q < 0.55 ? "look" : "walk") : "eat"; b.t = b.act == "eat" ? 4 + Rnd() * 6 : b.act == "look" ? 1.4 + Rnd() * 1.8 : 2.5 + Rnd() * 4; if (b.act == "walk") b.to = Hyp(b.x - b.hx, b.z - b.hz) > 11 ? Math.Atan2(b.hx - b.x, b.hz - b.z) : b.h + (Rnd() - 0.5) * 2.4; }
                    if (b.act == "walk") { b.h = Turn(b.h, b.to, 1.5 * dt); want = k.walk; }
                }
            }
            else if (b.st == "flee")
            {
                b.t -= dt; want = k.run * (b.hurt > 0 ? 0.62 : 1); if (b.k == Rabbit) { b.zig -= dt; if (b.zig <= 0) { b.zig = 0.35 + Rnd() * 0.4; b.zag = (Rnd() - 0.5) * 1.9; } }
                b.h = Turn(b.h, b.h0 + b.zag, (b.k == Rabbit ? 9 : 5) * dt);
                if (b.hurt > 0) { b.hurt -= dt; if (b.hurt <= 0) { Lie(b); return; } b.track += k.run * 0.62 * dt; if (b.track > 1.5) { b.track = 0; OnTrack?.Invoke(b, b.x, b.z, b.h); } }
                else if (b.t <= 0 && d > 30) { b.st = "graze"; b.act = "look"; b.t = 4; b.w = 0.35; b.hx = b.x; b.hz = b.z; }
            }
            else if (b.st == "fly") { b.fly += dt; b.v += (k.run - b.v) * Math.Min(1, dt * 4); b.h = Turn(b.h, b.h0, 3 * dt); b.x += Math.Sin(b.h) * b.v * dt; b.z += Math.Cos(b.h) * b.v * dt; b.up += (b.fly < 0.9 ? 5.2 : b.fly < 3 ? 1.5 : 0.6) * dt; b.y = Ground(b.x, b.z); if (b.fly > 6) b.away = true; return; }
            b.v += (want - b.v) * Math.Min(1, dt * (want > 3 ? 5 : 3)); if (b.v < 0.03) { b.v = 0; b.y = Ground(b.x, b.z); return; }
            double a = b.h, sign = b.side; bool ok = false; int n = 0;   // round the trunks, and never out of the wood
            for (; n < 7 && !ok; n++) { a = b.h + (n > 0 ? Math.Ceiling(n / 2.0) * 0.42 * (n % 2 == 1 ? sign : -sign) : 0); double look = 0.5 + b.v * 0.22, nx = b.x + Math.Sin(a) * look, nz = b.z + Math.Cos(a) * look; ok = TrunkAt(nx, nz, k.r + 0.12) == null && Inside(nx, nz, 2); if (ok && n > 0) b.side = n % 2 == 1 ? sign : -sign; }
            if (!ok) { b.h0 = (b.ran ? b.h0 : b.h) + 1.7; b.ran = true; a = b.h + 1.7; if (b.act == "walk") b.t = 0; }
            if (ok) { b.h = Turn(b.h, a, 7 * dt); if (n > 1 && b.st == "flee") b.h0 += (a - b.h) * 0.2; b.x += Math.Sin(a) * b.v * dt; b.z += Math.Cos(a) * b.v * dt; }
            if (b.st == "flee" && !Inside(b.x, b.z, 7) && !(b.hurt > 0)) { if (d > 34) b.away = true; else b.h0 = Math.Atan2(CentreX(b.x) - b.x, CentreZ(b.z) - b.z) + (Rnd() - 0.5); }
            b.y = Ground(b.x, b.z);
        }
        public void Lie(Beast b) { b.st = "down"; b.act = "die"; b.v = 0; b.up = 0; b.hurt = 0; b.gone = 0; b.y = Ground(b.x, b.z); OnDown?.Invoke(b); }

        // ---------- the bow ---------- (draw 0..1; the lob for that distance is worked out for him)
        public static double Speed(double draw, double bow) => (24 + 26 * Clamp(draw, 0, 1)) * bow;
        public Arrow Loose(double x, double y, double z, double mx, double my, double mz, double draw, double bow)
        {
            double sp = Speed(draw, bow), dx = mx - x, dy = my - y, dz = mz - z, hd = Math.Sqrt(dx * dx + dz * dz) + 1e-4, s2 = sp * sp, D = s2 * s2 - G * (G * hd * hd + 2 * dy * s2);
            double tan = D > 0 ? (s2 - Math.Sqrt(D)) / (G * hd) : 1, c = 1 / Math.Sqrt(1 + tan * tan); if (D <= 0) c = 0.7071;
            var a = new Arrow { x = x, y = y, z = z, vx = dx / hd * c * sp, vy = tan * c * sp, vz = dz / hd * c * sp, x0 = x, z0 = z }; arrows.Add(a);
            foreach (var b in beasts) { double q = Hyp(b.x - x, b.z - z); if (q < 14 && (b.st == "graze" || b.st == "alert")) b.w = Math.Min(0.97, b.w + 0.22 * (1 - q / 14)); }
            return a;
        }
        // does the shaft's path p to q touch this animal? 0 no, 1 the body, 2 clean (the forequarters or the head)
        public int Hit(Beast b, double px, double py, double pz, double qx, double qy, double qz, double pad)
        {
            if (b.st == "down" || Math.Abs(px - b.x) + Math.Abs(pz - b.z) > 6) return 0;
            double s = Math.Sin(b.h), c = Math.Cos(b.h), y = b.y + b.up; var k = b.k; bool low = b.act == "eat" && b.st == "graze";
            if (SegPoint(px, py, pz, qx, qy, qz, b.x + s * k.hz, y + (low ? k.y * 0.45 : k.hy), b.z + c * k.hz) < k.hr + pad) return 2;
            double ax = b.x - s * k.L, az = b.z - c * k.L, bx = b.x + s * k.L, bz = b.z + c * k.L, Y = y + k.y;
            if (SegSeg(px, py, pz, qx, qy, qz, ax, Y, az, bx, Y, bz, out _) >= k.r + pad) return 0; if (k.L < 0.2) return 2;
            double ux = qx - px, uy = qy - py, uz = qz - pz, l = 0.9 / (Math.Sqrt(ux * ux + uy * uy + uz * uz) + 1e-9);   // where it would pass through him, not where it first touches
            SegSeg(px, py, pz, px + ux * l, py + uy * l, pz + uz * l, ax, Y, az, bx, Y, bz, out double v); return v > 0.46 ? 2 : 1;
        }
        // something else the arrow may strike (a demon, a wall, a post): given its path, true if it did
        public Func<Arrow, double, double, double, bool> Other;
        void StepArrow(Arrow a, double dt, Hunter P)
        {
            if (!a.on) return; double left = dt;
            while (left > 1e-6 && a.on)
            {
                double h = Math.Min(left, 1.0 / 90), px = a.x, py = a.y, pz = a.z; left -= h; a.t += h; a.vy -= G * h; double qx = a.x + a.vx * h, qy = a.y + a.vy * h, qz = a.z + a.vz * h;
                Beast got = null; int how = 0; foreach (var b in beasts) { if (b.k == Hart) continue; how = Hit(b, px, py, pz, qx, qy, qz, 0.06 + 0.0025 * a.d); if (how > 0) { got = b; break; } }
                a.d += Hyp(qx - px, qz - pz);
                if (got == null && Other != null && Other(a, qx, qy, qz)) { a.on = false; OnStuck?.Invoke(a); Fright(a.x, a.z); return; }
                a.x = qx; a.y = qy; a.z = qz;
                if (got != null) { a.on = false; a.gone = true; Struck(got, how == 2, a, P); return; }
                double gy = Ground(qx, qz); var T = TrunkAt(qx, qz, 0); if (qy <= gy || (T != null && qy < gy + T.h)) { a.on = false; a.wood = T != null; if (T == null) a.y = gy + 0.02; OnStuck?.Invoke(a); Fright(qx, qz); }
                if (a.t > 6) { a.on = false; a.gone = true; }
            }
        }
        void Fright(double x, double z) { for (int i = 0; i < beasts.Count; i++) { var b = beasts[i]; if (b.st != "graze" && b.st != "alert") continue; double d = Hyp(b.x - x, b.z - z); if (d < 5) Bolt(b, x, z, "shaft"); else if (d < 14) b.w = Math.Min(0.97, b.w + 0.35); } }
        void Struck(Beast b, bool clean, Arrow a, Hunter P)
        {
            string was = b.st; b.clean = clean; b.shot = new Shot { b = b, clean = clean, d = Hyp(b.x - a.x0, b.z - a.z0), wing = was == "fly", run = was == "flee", unseen = was == "graze" }; OnHit?.Invoke(b.shot);
            if (clean) Lie(b); else { Bolt(b, P.x, P.z, "struck"); b.st = "flee"; b.act = "run"; b.hurt = 2.6 + Rnd() * 2.2; }
            foreach (var c in beasts) if (c != b && (c.st == "graze" || c.st == "alert") && Hyp(c.x - b.x, c.z - b.z) < 18) { c.st = "alert"; c.scared = true; c.w = 0.99; c.t = 0.3 + Rnd() * 0.6; }
        }
        // where the crosshair's ray first meets something: an animal, a trunk or the ground
        public Mark Look(double ox, double oy, double oz, double dx, double dy, double dz, double far)
        {
            const double s = 0.6; double px = ox, py = oy, pz = oz;
            for (int i = 1; i * s < far; i++)
            {
                double t = i * s, qx = ox + dx * t, qy = oy + dy * t, qz = oz + dz * t;
                foreach (var b in beasts) if (Hit(b, px, py, pz, qx, qy, qz, 0.05 + 0.002 * t) > 0) return new Mark { x = qx - dx * s / 2, y = qy - dy * s / 2, z = qz - dz * s / 2, d = t, b = b };
                double gy = Ground(qx, qz); var T = TrunkAt(qx, qz, 0); if (qy < gy || (T != null && qy < gy + T.h && t > 2.5)) return new Mark { x = qx, y = Math.Max(qy, gy), z = qz, d = t }; px = qx; py = qy; pz = qz;
            }
            return new Mark { x = ox + dx * far, y = oy + dy * far, z = oz + dz * far, d = far };
        }
        public bool Gather(Beast b, out Take got) { got = default; if (b.st != "down" || !beasts.Remove(b)) return false; bool big = b.k.n > 1; got = new Take { meat = b.k.meat, n = b.k.n + (b.clean && big ? 1 : 0), hide = big ? 1 : 0, clean = b.clean }; return true; }
        public double Eye(Hunter P) { double w = 0; foreach (var b in beasts) if ((b.st == "graze" || b.st == "alert") && Hyp(b.x - P.x, b.z - P.z) < 60) w = Math.Max(w, b.w); return w; }
        public void Step(double dt, Hunter P)
        {
            t += dt; if (Rnd() < dt / 25) windTo = windA + (Rnd() - 0.5) * 1.6; windA += Clamp(Wrap(windTo - windA), -0.05 * dt, 0.05 * dt); windS = 0.7 + 0.3 * Math.Sin(t * 0.21);
            for (int i = beasts.Count - 1; i >= 0; i--) { var b = beasts[i]; StepBeast(b, P, dt); if (b.away) beasts.Remove(b); }
            for (int i = 0; i < arrows.Count; i++) StepArrow(arrows[i], dt, P); arrows.RemoveAll(a => a.gone);
        }
    }

    static double SegPoint(double px, double py, double pz, double qx, double qy, double qz, double x, double y, double z)
    { double dx = qx - px, dy = qy - py, dz = qz - pz, L = dx * dx + dy * dy + dz * dz + 1e-9, u = Clamp(((x - px) * dx + (y - py) * dy + (z - pz) * dz) / L, 0, 1), a = px + dx * u - x, b = py + dy * u - y, c = pz + dz * u - z; return Math.Sqrt(a * a + b * b + c * c); }
    // the closest two segments come; v: how far along the second
    static double SegSeg(double ax, double ay, double az, double bx, double by, double bz, double cx, double cy, double cz, double dx, double dy, double dz, out double v)
    {
        double ux = bx - ax, uy = by - ay, uz = bz - az, vx = dx - cx, vy = dy - cy, vz = dz - cz, wx = ax - cx, wy = ay - cy, wz = az - cz, a = ux * ux + uy * uy + uz * uz + 1e-9, e = vx * vx + vy * vy + vz * vz + 1e-9, f = vx * wx + vy * wy + vz * wz, c = ux * wx + uy * wy + uz * wz, b = ux * vx + uy * vy + uz * vz, D = a * e - b * b;
        double s = D > 1e-9 ? Clamp((b * f - c * e) / D, 0, 1) : 0, t = (b * s + f) / e; if (t < 0) { t = 0; s = Clamp(-c / a, 0, 1); } else if (t > 1) { t = 1; s = Clamp((b - c) / a, 0, 1); }
        double X = wx + ux * s - vx * t, Y = wy + uy * s - vy * t, Z = wz + uz * s - vz * t; v = t; return Math.Sqrt(X * X + Y * Y + Z * Z);
    }

    // ---------- the pan ---------- up to three things; a known match is a named dish, anything else a plain, honest meal
    public sealed class Dish { public string id, name, fx; public int heal, mins; public Dish(string id, string name, int heal, string fx, int mins) { this.id = id; this.name = name; this.heal = heal; this.fx = fx; this.mins = mins; } }
    public static readonly string[] Fish = { "perch", "trout", "roach", "dace" };
    public static readonly string[] Pantry = { "venison", "rabbitMeat", "fowl", "perch", "trout", "roach", "dace", "bread", "wheat", "barley", "grapes", "mustard", "salt", "spices" };
    // swift = lighter feet, might = +25% attack, iron = +25% defence, eagle = +15% critical and a steadier aim
    public static readonly Dish[] Dishes = {
        new Dish("grilledFish", "Grilled Fish", 35, "swift", 3), new Dish("venisonSteak", "Venison Steak", 70, "might", 4), new Dish("rabbitStew", "Rabbit Stew", 50, "iron", 4), new Dish("roastFowl", "Roast Fowl", 40, "eagle", 4),
        new Dish("saltFish", "Salt-Baked Fish", 65, "swift", 6), new Dish("loavesFishes", "Loaves and Fishes", 110, "might", 6), new Dish("fishermansBread", "Fisherman's Bread", 75, "eagle", 5), new Dish("spicedVenison", "Spiced Venison", 110, "might", 8), new Dish("huntersStew", "Hunter's Stew", 130, "iron", 8),
        new Dish("rabbitPie", "Rabbit Pie", 95, "iron", 7), new Dish("glazedFowl", "Grape-Glazed Fowl", 85, "eagle", 7), new Dish("raisinCake", "Raisin Cake", 50, "swift", 5), new Dish("barleyPorridge", "Barley Porridge", 30, "", 0), new Dish("flatbread", "Flatbread", 25, "", 0),
        new Dish("pilgrimsBroth", "Pilgrim's Broth", 90, "swift", 8), new Dish("harvestBread", "Harvest Bread", 80, "iron", 6), new Dish("feastPlatter", "Feast Platter", 999, "might", 10), new Dish("plainMeal", "Plain Meal", 40, "", 0) };
    static readonly Dictionary<string, string> Recipes = new Dictionary<string, string> {
        ["fish"] = "grilledFish", ["venison"] = "venisonSteak", ["rabbitMeat"] = "rabbitStew", ["fowl"] = "roastFowl", ["fish+salt"] = "saltFish", ["bread+fish"] = "loavesFishes", ["fish+wheat"] = "fishermansBread", ["spices+venison"] = "spicedVenison", ["barley+salt+venison"] = "huntersStew",
        ["mustard+rabbitMeat+wheat"] = "rabbitPie", ["fowl+grapes"] = "glazedFowl", ["grapes+wheat"] = "raisinCake", ["barley"] = "barleyPorridge", ["wheat"] = "flatbread", ["barley+fowl+mustard"] = "pilgrimsBroth", ["barley+grapes+wheat"] = "harvestBread", ["fowl+grapes+venison"] = "feastPlatter" };
    public static Dish DishOf(string id) => Array.Find(Dishes, d => d.id == id);
    public static string Recipe(IEnumerable<string> picks) { var l = new List<string>(); foreach (var p in picks) l.Add(Array.IndexOf(Fish, p) >= 0 ? "fish" : p); l.Sort(string.CompareOrdinal); return Recipes.TryGetValue(string.Join("+", l), out var r) ? r : "plainMeal"; }
    // cooking it: two sides, each browning from 0 to 1. Golden is 0.62 to 0.80; past 0.92 it's burning. Turn it, then take it off.
    public sealed class Pan
    {
        public string id, last; public int side; public double b; public readonly int[] done = new int[2]; public bool over; readonly double pace;
        public Pan(string id, Func<double> rnd) { this.id = id; pace = 0.13 + rnd() * 0.05; }
        public void Step(double dt) { if (over) return; b += pace * (0.75 + b * 0.6) * dt; if (b >= 1.12) Press(); }
        public string Press() { if (over || b < 0.12) return null; int g = b >= 0.62 && b <= 0.80 ? 2 : b >= 0.42 && b <= 0.92 ? 1 : 0; done[side] = g; last = b < 0.42 ? "underdone" : b > 0.92 ? "burnt" : g == 2 ? "golden" : b < 0.62 ? "a little pale" : "a little dark"; if (side == 0) { side = 1; b = 0; } else over = true; return last; }
        public int Quality { get { int s = done[0] + done[1]; return s == 4 ? 2 : s >= 2 ? 1 : 0; } }   // 2 golden on both sides, 1 good, 0 scorched
    }
    public static string MealName(string id, int q) => (q == 2 ? "Perfect " : q == 0 ? "Scorched " : "") + DishOf(id).name;
    public static int MealHeal(string id, int q) => (int)Math.Floor(DishOf(id).heal * (q == 2 ? 1.25 : q == 1 ? 1 : 0.5) + 0.5);
    public static int MealSeconds(string id, int q) => (int)Math.Floor(DishOf(id).mins * 60 * (q == 2 ? 1.5 : q == 1 ? 1 : 0.5) + 0.5);

    // ---------- Hunter Esau's marks ----------
    public static readonly (string id, string text)[] Marks = { ("small", "Bring home a rabbit or a grouse"), ("deer", "A clean shot on a deer"), ("far", "A clean shot from thirty paces"), ("wing", "A bird on the wing"), ("stag", "The great stag, with one shaft"), ("hart", "Watch the White Hart, unseen, for ten breaths") };
    public static IEnumerable<string> MarksFor(Shot s)
    { var k = s.b.k; bool deer = k == Doe || k == Stag; if (k == Rabbit || k == Grouse) yield return "small"; if (s.clean && deer) yield return "deer"; if (s.clean && s.d >= 25) yield return "far"; if (s.wing) yield return "wing"; if (s.clean && k == Stag) yield return "stag"; }
}
