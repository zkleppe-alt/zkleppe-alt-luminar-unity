using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

// The sailing's rules, out of the phone's game (Web/sail/rules.js, line for line where it can be): the swell, the wind and its gusts, how deep it is, and how the ship goes. Nothing here draws. Metres and seconds.
// As there, x is east and z is south (minus Unity's z), and a heading of 0 is south, a quarter turn east: LuminarShip turns these into Unity's.
public static class LuminarSail
{
    public const float West = -900f, South = -2750f, Cell = 4f; public const int Side = 1001;   // the floor's grid: Unity's x from West, z from South
    static float[] floor;
    public static float[] FloorGrid()
    {
        if (floor != null) return floor; var t = Resources.Load<TextAsset>("Sail/floor"); if (t == null) return null; var raw = new byte[Side * Side * 2];
        using (var z = new GZipStream(new MemoryStream(t.bytes), CompressionMode.Decompress)) { int n = 0, k; while (n < raw.Length && (k = z.Read(raw, n, raw.Length - n)) > 0) n += k; if (n < raw.Length) return null; }
        var f = new float[Side * Side]; for (int i = 0; i < f.Length; i++) f[i] = (short)(raw[i * 2] | raw[i * 2 + 1] << 8) / 40f; return floor = f;
    }
    // the ground, over the sea's level (below it: less than nothing), by Unity's own x and z
    public static float Ground(float X, float Z)
    {
        var f = FloorGrid(); if (f == null) return -20f; float u = Mathf.Clamp((X - West) / Cell, 0f, Side - 1.001f), v = Mathf.Clamp((Z - South) / Cell, 0f, Side - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int o = j * Side + i;
        return (f[o] * (1 - u) + f[o + 1] * u) * (1 - v) + (f[o + Side] * (1 - u) + f[o + Side + 1] * u) * v;
    }
    static float Height(float x, float z) => Ground(x, -z);

    // ---------- the swell ---------- four long waves, one on another. Shoals take it down. (Shaders/LuminarSwell raises the sea by the very same)
    static readonly float[,] W = { { 0.30f, -0.954f, 74f, 0.42f, 0f }, { -0.31f, -0.951f, 43f, 0.28f, 1.7f }, { 0.82f, -0.572f, 25f, 0.19f, 4.1f }, { -0.88f, -0.475f, 14f, 0.11f, 2.6f } };
    public static float Damp(float X, float Z) => Mathf.Lerp(0.06f, Mathf.Clamp(-Ground(X, Z) / 9f, 0.06f, 1f), Smooth(1245f, 1120f, Z));
    public static float Chop(float x, float z, double t, float amp)
    {
        float y = 0f; for (int i = 0; i < 4; i++) { float k = 2f * Mathf.PI / W[i, 2]; double om = Math.Sqrt(9.81 * k) * 0.82; y += W[i, 3] * (float)Math.Sin((W[i, 0] * x + W[i, 1] * z) * k - om * t + W[i, 4]); } return y * amp;
    }
    // ---------- the two sea breaks ---------- where each one's waves roll (the phone's x and z), which way, how high, half as wide, and how far they run. Three waves at a time.
    // (Resources/Shaders/LuminarBreaker draws them from this same shape, so what's seen is what lifts her)
    public sealed class Break { public string id, name, note; public float mx, mz, mr, dx, dz, h, w, r, x, z; }   // mx, mz, mr: where it's marked on the chart, and how wide
    public const float Roll = 21f; static Break[] breaks; public static Break[] Breaks
    {
        get
        {
            if (breaks != null) return breaks; breaks = new[] { new Break { id = "bank", name = "The Outer Bank", note = "Open-ocean swell, standing up on a bank no one has surfed. Slow down in the channel, and paddle out.", mx = 1180f, mz = 2370f, mr = 110f, dx = 0f, dz = -1f, h = 7.0f, w = 95f, r = 40f }, new Break { id = "elimpoint", name = "Elim Point", note = "A long, gentle wave wraps round the cay. Slow down in the channel, and paddle out.", mx = 20f, mz = 890f, mr = 60f, dx = 0.5524f, dz = -0.8336f, h = 3.3f, w = 80f, r = 30f } };
            foreach (var b in breaks) { float d = b.w + 42f; b.x = b.mx + (b.id == "bank" ? 1f : -b.dz) * d; b.z = b.mz + (b.id == "bank" ? 0f : b.dx) * d; } return breaks;
        }
    }
    static float Pulse(float s) => Mathf.Exp(-s * s * (s > 0f ? 1.35f : 0.75f));
    public static float Rise(float x, float z, double t)
    {
        float y = 0f; foreach (var b in Breaks)
        {
            float a = x - b.x, d = z - b.z; if (a > 260f || a < -260f || d > 260f || d < -260f) continue; float u = (a * b.dz - d * b.dx) / b.w; d = a * b.dx + d * b.dz; if (u <= -1f || u >= 1f) continue;
            for (int k = 0; k < 3; k++)
            {
                double q = t / Roll + k / 3.0; float p = (float)(q - Math.Floor(q)), h = b.h * Smooth(0.02f, 0.42f, p) * (1f - Smooth(0.80f, 0.98f, p)) * Mathf.Pow(1f - u * u, 0.7f); if (h < 0.02f) continue; h *= Mathf.Lerp(1f, 0.42f, (p > 0.40f ? Smooth(0f, 0.10f, (p - 0.40f) * 2.6f - Mathf.Abs(-u - 0.08f)) : 0f) * Smooth(0.42f, 0.75f, p));
                float run = Mathf.Lerp(-b.r * 2.2f, b.r * 1.6f, p); if (Mathf.Abs(d - run) > b.r) continue; float le = 0f, pr = 0f; for (int n = 0; n < 3; n++) { float zz = (d - run - le) / (b.r * 0.62f); pr = Pulse(zz * 3f + 0.25f); le = h * pr * pr * 0.30f; } y = Mathf.Max(y, h * pr);
            }
        }
        return y;
    }
    // is there a break to paddle out to from here? (Unity's x and z)
    public static Break Near(float X, float Z) { foreach (var b in Breaks) { float a = X - b.mx, c = -Z - b.mz, d = X - b.x, g = -Z - b.z; if (Mathf.Sqrt(a * a + c * c) < b.mr + 40f || Mathf.Sqrt(d * d + g * g) < b.w + 90f) return b; } return null; }

    public static float Smooth(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3f - 2f * v); }
    public static float Wrap(float a) => Mathf.Atan2(Mathf.Sin(a), Mathf.Cos(a));
    static float Ease(float dt, float rate) => 1f - Mathf.Exp(-dt * rate);

    // ---------- the wind ---------- it turns over by itself, and never for the worse for long
    public sealed class Sky
    {
        static readonly (string name, float amp, float wind, float cloud, float fog)[] Kinds = { ("Light airs", 0.45f, 0.62f, 0.15f, 0f), ("Fair wind", 0.85f, 0.85f, 0.34f, 0f), ("Fresh breeze", 1.35f, 1.08f, 0.5f, 0f), ("Sea mist", 0.4f, 0.62f, 0.6f, 1f), ("A blow", 2.5f, 1.3f, 1f, 0.3f) }; public const int Mist = 3, Storm = 4;
        public double t; public float amp = 0.6f, wind = 0.85f, dir = 2.4f, cloud = 0.34f, fog = 0f, hour = 9f; float to = 2.4f, left = 140f; int kind = 1; public int Kind => kind; public bool atSea; public string Name => Kinds[kind].name;   // hour: the clock's (LuminarSea tells it); atSea: he's out in it, and mist and storms come only then;   // dir: the way it blows toward
        public void Tick(float dt)
        {
            t += dt; left -= dt; if (!atSea && kind >= Mist) { kind = 1; left = 110f; } if (left <= 0f) { float r = UnityEngine.Random.value; kind = Next(r); left = kind == Storm ? 80f : kind == Mist ? 75f : 110f + UnityEngine.Random.value * 90f; to = Wrap(to + (UnityEngine.Random.value - 0.5f) * 1.6f); }
            float k = Ease(dt, 1f / 9f); amp += (Kinds[kind].amp - amp) * k; wind += (Kinds[kind].wind - wind) * k; dir = Wrap(dir + Wrap(to - dir) * Ease(dt, 1f / 14f)); cloud += (Kinds[kind].cloud - cloud) * k; fog += (Kinds[kind].fog - fog) * k;
        }
        // never two storms together. Mist is a thing of the early morning, and now and then of any hour (the phone's day is ten minutes long and this one's over an hour, or he might never see it)
        int Next(float r) { if (!atSea) return r < 0.3f ? 0 : r < 0.75f ? 1 : 2; if (kind == Storm) return 1; if (hour > 4.5f && hour < 8f && r < 0.4f) return Mist; return r < 0.06f && kind != Mist ? Mist : r < 0.27f ? 0 : r < 0.62f ? 1 : r < 0.89f ? 2 : Storm; }
        public void Turn(int to9) { kind = to9 % Kinds.Length; left = kind >= Mist ? 90f : 130f; }   // (for trying them out)
    }

    // ---------- the ship ----------
    public const float Len = 5.2f, Beam = 1.55f, Draft = 1.1f;
    public sealed class Boat
    {
        public float x, z, y, yaw, v, side, r, sail, pitch, roll, heel, helm, boost, touch, gone, point = 1f; public bool anchor = true, edge; float vy, vp, vr, cut = 1f, next = 6f, gx, gz, gr, gt; bool gust; public string said; public LuminarShipParts.Stats S = new LuminarShipParts.Stats { top = 10.575f, pick = 1.25f, turn = 0.30f, close = 0.12f, steady = 1f, hold = 1f };   // S: what she's made of (LuminarShipParts.Reckon). said: what has just happened to her, if anything
        public bool Gusting => gust && gt > 0f; public Vector3 GustAt => new Vector3(gx, 0f, -gz); public float GustSize => gr;
        public float Knots => Mathf.Abs(v) * 1.94f;
        // how well she goes on this heading: c is 1 straight before the wind, 0 with it on the beam, -1 dead into it. It never stops her
        float Point(float c) => c >= 0f ? Mathf.Lerp(1.12f, 1f, c) : Mathf.Lerp(1.12f, 0.66f + S.close, Mathf.Pow(-c, 1.4f));

        // steer: -1..1 (right is +); canvas: -1..1 (more of it, less)
        public void Tick(float dt, float steer, float canvas, Sky sky)
        {
            said = null; double t = sky.t; helm += (Mathf.Clamp(steer, -1f, 1f) - helm) * Mathf.Min(1f, dt * 5f);
            if (canvas != 0f) { sail = Mathf.Clamp01(sail + canvas * dt * 0.75f); if (sail > 0.02f && canvas > 0f) anchor = false; } if (anchor) sail = Mathf.Max(0f, sail - dt * 0.8f);
            float c = Mathf.Cos(Wrap(yaw - sky.dir)), sd = Mathf.Sin(Wrap(sky.dir - yaw)); point = Point(c);
            // a gust crossing the water: sail into it and she leaps
            next -= dt; if (next < 0f && !anchor) { next = 9f + UnityEngine.Random.value * 9f; float a = yaw + (UnityEngine.Random.value - 0.5f) * 1.3f, d = 90f + UnityEngine.Random.value * 110f; gx = x + Mathf.Sin(a) * d; gz = z + Mathf.Cos(a) * d; gust = Height(gx, gz) < -3f; gr = 22f + UnityEngine.Random.value * 14f; gt = 26f; }
            if (gust) { gt -= dt; gx += Mathf.Sin(sky.dir) * 5f * dt; gz += Mathf.Cos(sky.dir) * 5f * dt; if (gt < 0f) gust = false; else if (sail > 0.3f && new Vector2(gx - x, gz - z).magnitude < gr) { if (boost <= 0f) said = "gust"; boost = Mathf.Min(5f, boost + dt * 5f); } } boost = Mathf.Max(0f, boost - dt);
            float bo = Mathf.Min(1f, boost / 1.2f), want = sail * S.top * point * (0.55f + 0.45f * sky.wind) * (1f + 0.42f * bo); if (sail < 0.03f && !anchor) want = canvas < 0f ? -1.4f : Mathf.Abs(helm) > 0.2f ? 1.1f : 0f;   // no canvas: the oars
            v += (want - v) * (1f - Mathf.Exp(-dt / (want > v ? 3.6f / S.pick / (1f + bo) : anchor ? 1.6f : 4.5f)));
            // down the face of a swell she runs, up the back of it she labours
            float fx = Mathf.Sin(yaw), fz = Mathf.Cos(yaw), A = sky.amp * Damp(x, -z), yb = Chop(x + fx * Len, z + fz * Len, t, A), ys = Chop(x - fx * Len, z - fz * Len, t, A), slope = (yb - ys) / (2f * Len), qb = Rise(x + fx * Len, z + fz * Len, t), qs = Rise(x - fx * Len, z - fz * Len, t); if (sail > 0.1f) v -= (slope + Mathf.Clamp((qb - qs) / (2f * Len), -0.35f, 0.35f) * 0.8f) * 7.5f * dt * (v > S.top * 1.5f && slope < 0f ? 0f : 1f);
            // the helm bites better with way on her, and she can always be turned
            float bite = 0.42f + 0.58f * Smooth(0.5f, 6f, Mathf.Abs(v)), wr = -helm * S.turn * bite * (anchor ? 0.15f : 1f); r += (wr - r) * Ease(dt, 2f); yaw = Wrap(yaw + r * dt);
            float lee = -r * v * 0.45f + sd * sail * 0.35f * sky.wind; side += (lee - side) * Ease(dt, 1.3f); if (anchor) side *= 1f - Mathf.Min(1f, dt * 2f);
            float rx = fz, rz = -fx; x += (fx * v + rx * side) * dt; z += (fz * v + rz * side) * dt; gone += Mathf.Abs(v) * dt;   // (rx, rz): off her left hand
            // the shallows: she slides off, unhurt
            bool hit = false; for (int i = 0; i < 4; i++)
            {
                float a = i == 0 ? Len : i == 3 ? -Len * 0.8f : Len * 0.4f, b = i == 1 ? Beam : i == 2 ? -Beam : 0f, px = x + fx * a + rx * b, pz = z + fz * a + rz * b, g = Height(px, pz); if (g <= -Draft) continue; const float e = 4f;
                float gx9 = Height(px + e, pz) - Height(px - e, pz), gz9 = Height(px, pz + e) - Height(px, pz - e), l = Mathf.Sqrt(gx9 * gx9 + gz9 * gz9); if (l < 1e-4f) { gx9 = fx; gz9 = fz; l = 1f; } float push = Mathf.Min(1.2f, 0.15f + (g + Draft) * 0.3f) * Mathf.Min(1f, dt * 9f); x -= gx9 / l * push; z -= gz9 / l * push; hit = true;
                if (i == 0) { float tn = fx * -gz9 / l + fz * gx9 / l, turn = tn >= 0f ? 1f : -1f; yaw = Wrap(yaw + Mathf.Clamp(Wrap(Mathf.Atan2(-gz9 / l * turn, gx9 / l * turn) - yaw), -1f, 1f) * Mathf.Min(1f, dt * 1.1f)); }
            }
            if (hit) { if (touch <= 0f && v > 2f) said = "touch"; touch = 1.5f; v -= v * Mathf.Min(1f, dt * 1.6f); } else touch = Mathf.Max(0f, touch - dt);
            // the edge of the chart: the current brings her round
            float ex = x < West + 90f ? 1f : x > West + 4000f - 90f ? -1f : 0f, ez = z > -South - 90f ? -1f : 0f; edge = ex != 0f || ez != 0f; if (edge) { yaw = Wrap(yaw + Mathf.Clamp(Wrap(Mathf.Atan2(ex, ez) - yaw), -1f, 1f) * dt * 0.9f); x = Mathf.Clamp(x, West + 20f, West + 3980f); z = Mathf.Min(z, -South - 20f); }
            // how she sits: heavy, a little behind the water, leaning from the wind and out of her turns
            float yl = Chop(x + rx * Beam, z + rz * Beam, t, A), yr = Chop(x - rx * Beam, z - rz * Beam, t, A), ql = Rise(x + rx * Beam * 1.3f, z + rz * Beam * 1.3f, t), qr = Rise(x - rx * Beam * 1.3f, z - rz * Beam * 1.3f, t), qa = (qb + qs + ql + qr + Rise(x, z, t)) / 5f, qt = Mathf.Max(Mathf.Max(qb, qs), Mathf.Max(ql, qr)), y0 = (yb + ys + yl + yr) / 4f, cut0 = Mathf.Lerp(1f, 0.42f, Smooth(5f, 14f, Mathf.Abs(v))) * S.steady, hw = sd * sail * sky.wind * 0.17f * (1f + 0.5f * bo) - r * v * 0.035f; heel += (hw - heel) * Ease(dt, 1.5f); cut += (cut0 - cut) * Mathf.Min(1f, dt * 0.8f);
            y0 *= Mathf.Lerp(1f, cut, 0.75f); y0 += Mathf.Lerp(qa, qt, 0.78f); bool big = qt > 0.15f; vy += ((y0 - y) * (big ? 60f : 15f) - vy * (big ? 12f : 5.2f)) * dt; y += vy * dt; float pt = Mathf.Atan(slope) * 0.95f * cut + Mathf.Clamp(Mathf.Atan((qb - qs) / (2f * Len)) * 1.12f, -0.6f, 0.6f) + Mathf.Min(0.05f, v * 0.0035f) + bo * 0.02f, rt = Mathf.Atan((yl - yr) / (2f * Beam)) * 0.6f * Mathf.Lerp(1f, cut, 0.6f) + Mathf.Clamp(Mathf.Atan((ql - qr) / (2.6f * Beam)) * 0.7f, -0.42f, 0.42f); vp += ((pt - pitch) * 13f - vp * 5f) * dt; pitch += vp * dt; vr += ((rt - roll) * 11f - vr * 3.6f) * dt; roll += vr * dt;
        }
        // lying still: she settles to an even keel, so that he can walk her deck
        public void Rest(float dt) { float k = Ease(dt, 2.2f); v -= v * k; side -= side * k; r -= r * k; helm -= helm * k; sail = Mathf.Max(0f, sail - dt * 0.6f); y -= y * k; pitch -= pitch * k; roll -= roll * k; heel -= heel * k; vy = vp = vr = 0f; boost = 0f; if (Mathf.Abs(y) < 0.004f && Mathf.Abs(pitch) + Mathf.Abs(roll) + Mathf.Abs(heel) < 0.002f) y = pitch = roll = heel = 0f; }
    }
}
