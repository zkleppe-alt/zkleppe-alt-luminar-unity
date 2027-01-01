using System;
using System.Collections.Generic;
using UnityEngine;
using S = LuminarSurfRules;

// How the knight moves on a board: the phone's own body (Web/surf/body.js), line for line. Change one, change the other.
// His feet are planted on the deck and his legs bend to reach them; his hips swing free on springs between them, his chest leads the turn, his eyes go
// before his chest, and his arms come last and swing past. Tricks: he reaches for the rail he grabs, tucks for a flip and opens out of it, winds up for a
// spin. The signature moves are small scenes, in beats.
//   The sums are done in the phone's own space (x his left, y up, z ahead of him; turns go x, then y, then z), on a small skeleton of sticks; Put() then
// turns it over into Unity's and lays it on his real bones. So nothing else may pose him while he surfs: his LuminarRig and LuminarBody are off.
public sealed class LuminarSurfBody
{
    // ---------- a joint ----------
    sealed class J
    {
        public J up; public Vector3 p, e; public Quaternion q = Quaternion.identity; public string n;
        public void Set(float x, float y = 0f, float z = 0f) { e = new Vector3(x, y, z); q = Turn(x, y, z); }
        public void Add(float x, float y = 0f, float z = 0f) => Set(e.x + x, e.y + y, e.z + z);
        public void Times(float x, float y, float z) => Set(e.x * x, e.y * y, e.z * z);
        public void Flat() { q = Quaternion.identity; e = Vector3.zero; }
        public Quaternion Q => up == null ? q : up.Q * q;                       // in the board's space
        public Vector3 P => up == null ? p : up.Out(p);
        public Vector3 Out(Vector3 v) => up == null ? p + q * v : up.Out(p + q * v);
        public Vector3 In(Vector3 v) { if (up != null) v = up.In(v); return Quaternion.Inverse(q) * (v - p); }
    }
    const float PI = Mathf.PI;
    static Quaternion Ax(float a, int k) { float s = Mathf.Sin(a / 2f), c = Mathf.Cos(a / 2f); return new Quaternion(k == 0 ? s : 0f, k == 1 ? s : 0f, k == 2 ? s : 0f, c); }
    static Quaternion Turn(float x, float y, float z) => Ax(x, 0) * Ax(y, 1) * Ax(z, 2);
    static Quaternion Arc(Vector3 a, Vector3 b)   // the shortest turn from one way to another (both of length 1)
    {
        float r = Vector3.Dot(a, b) + 1f; Vector3 v; if (r < 1e-6f) { r = 0f; v = Mathf.Abs(a.x) > Mathf.Abs(a.z) ? new Vector3(-a.y, a.x, 0f) : new Vector3(0f, -a.z, a.y); } else v = Vector3.Cross(a, b);
        float l = Mathf.Sqrt(v.x * v.x + v.y * v.y + v.z * v.z + r * r); return new Quaternion(v.x / l, v.y / l, v.z / l, r / l);
    }
    static float Cl(float v, float a, float b) => v < a ? a : v > b ? b : v;
    static float Sm(float x) { x = Cl(x, 0f, 1f); return x * x * (3f - 2f * x); }
    static float Mix(float a, float b, float k) => a + (b - a) * k;
    static float Sin(float a) => Mathf.Sin(a); static float Cos(float a) => Mathf.Cos(a); static float Abs(float a) => Mathf.Abs(a); static float Max(float a, float b) => a > b ? a : b; static float Min(float a, float b) => a < b ? a : b;
    sealed class Spr { public float x, v; public Spr(float x = 0f) { this.x = x; } public float To(float to, float w, float z, float dt) { int n = Mathf.Max(1, Mathf.CeilToInt(dt * 90f)); float h = dt / n; while (n-- > 0) { v += (w * w * (to - x) - 2f * z * w * v) * h; x += v * h; } return x; } }

    // ---------- his sticks ----------
    static readonly string[] Names = { "pelvis", "spine_02", "spine_03", "Head", "upperarm_l", "lowerarm_l", "hand_l", "upperarm_r", "lowerarm_r", "hand_r", "thigh_l", "calf_l", "foot_l", "thigh_r", "calf_r", "foot_r", "cape", "cape2" };
    static readonly int[] Up = { -1, 0, 1, 2, 2, 4, 5, 2, 7, 8, 0, 10, 11, 0, 13, 14, 2, 16 };
    static readonly float[] Rate = { 18f, 15f, 12f, 10f, 9.5f, 7.5f, 6.5f, 9.5f, 7.5f, 6.5f, 13f, 13f, 13f, 13f, 13f, 13f, 13f, 13f };   // the joints ease at different speeds: his back answers first, his hands last
    readonly J tilt = new J(), board = new J(), body = new J(); readonly J[] j = new J[18]; readonly Quaternion[] last = new Quaternion[18]; bool eased;
    J pelvis, sp2, sp3, head; J UA(bool l) => j[l ? 4 : 7]; J LA(bool l) => j[l ? 5 : 8]; J HA(bool l) => j[l ? 6 : 9]; J TH(bool l) => j[l ? 10 : 13]; J CA(bool l) => j[l ? 11 : 14]; J FT(bool l) => j[l ? 12 : 15];
    public float hip0, sole;

    public LuminarSurfBody()
    {
        board.up = tilt; body.up = tilt; for (int i = 0; i < 18; i++) j[i] = new J { n = Names[i], up = Up[i] < 0 ? body : null }; for (int i = 0; i < 18; i++) if (Up[i] >= 0) j[i].up = j[Up[i]];
        pelvis = j[0]; sp2 = j[1]; sp3 = j[2]; head = j[3];
    }
    void Rest(Vector3[] at) { for (int i = 0; i < 18; i++) j[i].p = at[i] - (Up[i] < 0 ? Vector3.zero : at[Up[i]]); hip0 = j[0].p.y; sole = hip0 + j[12].p.y + j[11].p.y + j[10].p.y - 0.062f; }
    public static LuminarSurfBody Of(Vector3[] at) { var b = new LuminarSurfBody(); b.Rest(at); return b; }   // (for checking it against the phone's)
    public Vector3 Where(int i) => j[i].P;

    // what carries over from moment to moment
    readonly Spr r = new Spr(), r2 = new Spr(), cS = new Spr(0.4f), hxS = new Spr(), hzS = new Spr(), twS = new Spr(), upS = new Spr();
    bool air, live; float ik, gk, spinWas, thWas, su, fast = 1f, nose, fn, popK; string grab; (bool l, float side, float z)? rail; public bool Fish { get; private set; }
    sealed class Scene { public string key; public float t, v0; public bool done, left; }
    Scene sg, hold; public string Holding => hold?.key; public bool HoldLeft => hold != null && hold.left; public float[] Fists { get; } = new float[2];   // how far each hand is closed: his left, his right
    sealed class Move { public float w, two, feet, kneel, pitch, fw, lw; public Vector3? at, free, look; public Vector3 dir; public bool left, freeLeft; }
    Move M; public float? yaw;

    void Arm(bool l, float x, float z, float e) { float q = l ? 1f : -1f; UA(l).Set(x, 0f, q * z); LA(l).Set(e); HA(l).Set(-0.12f, 0f, q * 0.10f); }

    // ---------- riding ----------
    void Ride(S s, S.Wave w, float dt, float fac)
    {
        var a = s.air; float t = s.t, n = fac < 0f ? 1f : -1f; bool F = n > 0f, K = !F; float rl = a != null || s.floatT > 0f ? 0f : s.rail, v = Cl(s.v / 14f, 0f, 1.2f), lt = s.lipTrickT > 0f ? Sin((1f - s.lipTrickT / 0.6f) * PI) : 0f;
        // toe: over his toes, chest to the water; heel: sat back on his heels
        float R = r.To(rl, 13f, 0.75f, dt), R2 = r2.To(rl, 7f, 0.42f, dt), toe = Max(0f, R), heel = Max(0f, -R), dth = (s.th - thWas) / Max(dt, 0.004f); thWas = s.th; dth = Cl(dth, -6f, 6f); float up = upS.To(Abs(dth) > 5.9f ? 0f : dth, 8f, 0.7f, dt);
        float load = s.loading ? Min(1f, s.load / 0.45f) : s.pumpPulse; bool tube = s.tube > 0f; float ns = s.hangT > 0f ? Sm(s.hangT / 0.9f) : fn, sp = a != null ? a.spin : 0f, ds = Cl((sp - spinWas) / Max(dt, 0.004f), 0f, 12f); spinWas = sp;
        float c = tube ? 0.98f : s.stall ? 0.75f : s.floatT > 0f ? 0.42f + 0.12f * Sin(t * 7f) : 0.30f + 0.62f * load + 0.42f * Abs(R) * v + 0.10f * Abs(up) * 0.25f; c = Mix(c, 0.10f, ns); if (s.walkT > 0f) c = 0.12f;
        string gr = a != null && !string.IsNullOrEmpty(a.grabName) ? a.grabName : a != null && a.grab > 0.08f ? "INDY GRAB" : a == null && s.railGrabbed && Abs(s.rail) > 0.45f ? "RAIL" : a == null && tube && s.barrelGrab ? "PIG DOG" : null;
        bool flip = a != null && !string.IsNullOrEmpty(a.flip), man = flip && a.flip == "SUPERMAN"; float fp = flip && a.flipP < 1f ? a.flipP : -1f, tuck = fp >= 0f && !man ? Sm(fp / 0.22f) * (1f - Sm((fp - 0.68f) / 0.27f)) : 0f, sup = man && fp >= 0f ? Sm(fp / 0.25f) * (1f - Sm((fp - 0.70f) / 0.28f)) : 0f;
        if (a != null) { bool low = a.vy < -2.5f && gr == null && fp < 0f; c = a.t < 0.12f ? -0.1f : low ? 0.22f : a.special ? 0.35f : 0.55f + (ds > 1f ? 0.18f : 0f); c = Mix(Mix(c, 1.12f, tuck), -0.1f, sup); if (gr != null) c = 1.18f; if (a.t < 0.02f && !air) cS.v -= 4f; air = true; } else if (air) { air = false; cS.v += 9f; r2.v += 2.5f; }   // off the lip he springs up; coming down his knees take it
        c = cS.To(c, 13f, 0.55f, dt); float h = 0.70f - 0.36f * Cl(c, -0.18f, 1.28f), chat = v * 0.006f * Sin(t * 27f) + 0.004f * Sin(t * 1.9f);
        // hips: forward over the front foot when he's driving, back on the tail when he turns hard or stalls; out over his toes, or back over his heels
        float hx = hxS.To(a != null ? 0f : 0.05f * v - 0.13f * Abs(R) - (s.stall ? 0.14f : 0f) + 0.06f * load - 0.10f * lt, 9f, 0.6f, dt), hz = hzS.To(0.02f + 0.09f * toe - 0.17f * heel - 0.05f * c + (tube ? -0.06f : 0f), 9f, 0.6f, dt), lead = n * (-0.62f * R - 0.05f * up) + (ds > 0.5f ? Cl(ds, 0f, 8f) * 0.07f * w.dir : 0f), tw = twS.To(lead, 10f, 0.5f, dt);
        if (lt != 0f && !string.IsNullOrEmpty(s.lipTrick)) tw -= (s.lipTrick == "TAIL SLIDE" ? 0.5f : s.lipTrick == "FINS-FREE SNAP" ? 0.9f : s.lipTrick == "LIP SLASH" ? -0.6f : 0.5f) * lt;
        body.Set(0f, fac); body.p = new Vector3(0f, 0.09f, 0f); pelvis.p = new Vector3(n * hx, sole + h + chat, hz); pelvis.Set(0.10f + 0.24f * c + 0.10f * toe + 0.26f * heel, n * 0.24f + tw * 0.35f, -n * 0.05f + n * 0.10f * R2);
        float dip = gr != null ? 0.42f : 0f, arch = 0.42f * ns + (s.floatT > 0f ? 0.12f : 0f) + (a != null && a.special ? 0.25f : 0f), bend = 0.08f + 0.24f * c + 0.16f * toe + 0.10f * heel + dip + 0.35f * tuck - arch;
        sp2.Set(bend, n * 0.16f + tw * 0.40f, n * (0.07f * Sin(t * 1.4f) - 0.16f * R2 * 0.6f - (s.stall ? 0.12f : 0f))); sp3.Set(0.04f + bend * 0.62f, n * 0.14f + tw * 0.45f, n * (0.05f * Sin(t * 1.4f + 0.8f) - 0.10f * R2));
        float lean = 0.14f + 0.24f * c + bend * 1.6f; head.Set(Cl(-lean * 0.72f, -0.95f, 0.2f) + 0.7f * tuck - 0.15f * ns, n * Cl(0.66f - 0.22f * tuck, 0f, 1f) + Cl(tw * 0.55f, -0.45f, 0.45f), -n * 0.10f * R2);
        if (sup > 0f) { float o = 1f - sup; pelvis.Times(o, o, o); pelvis.p = new Vector3(Mix(pelvis.p.x, 0f, sup), Mix(pelvis.p.y, hip0, sup), Mix(pelvis.p.z, 0f, sup)); sp2.Set(Mix(sp2.e.x, -0.14f, sup), sp2.e.y * o, sp2.e.z * o); sp3.Set(Mix(sp3.e.x, -0.16f, sup), sp3.e.y * o, sp3.e.z * o); head.Set(Mix(head.e.x, -0.65f, sup), head.e.y * o, 0f); }
        // arms: loose and low, one ahead, one behind; thrown about by what the rest of him does
        float s1 = Sin(t * 2.1f), s2 = Sin(t * 1.7f + 1f), fx = -0.42f - 0.40f * toe + 0.15f * heel - 0.30f * load + 0.10f * s1 + 0.35f * R2, fz = 0.82f - 0.20f * toe + 0.42f * heel + 0.08f * s2 + 0.22f * Abs(R2 - R) * 2f, fe = -0.62f + 0.25f * heel - 0.12f * s1, kx = 0.10f - 0.75f * toe - 0.10f * heel + 0.35f * load - 0.10f * s2 - 0.45f * R2, kz = 0.92f - 0.25f * toe + 0.60f * heel + 0.09f * s1, ke = -0.72f + 0.35f * heel + 0.30f * toe;
        if (tube) { fx = -1.05f + 0.06f * s1; fz = 0.42f; fe = -0.35f; kx = 0.25f; kz = 1.25f + 0.10f * Sin(t * 5f); ke = -0.35f; }   // pointing the way out, the other hand trailing in the wall
        if (s.floatT > 0f) { fx = -0.15f; fz = 1.45f + 0.22f * Sin(t * 8f); fe = -0.25f; kx = 0.05f; kz = 1.50f - 0.22f * Sin(t * 8f); ke = -0.3f; }
        if (s.stall && !tube) { kx = 0.55f; kz = 0.7f; ke = -0.2f; fx = -0.95f; fz = 0.55f; }
        if (ns != 0f) { fx = Mix(fx, 0.55f, ns); kx = Mix(kx, 0.60f, ns); fz = Mix(fz, 0.55f, ns); kz = Mix(kz, 0.62f, ns); fe = Mix(fe, -0.15f, ns); ke = Mix(ke, -0.15f, ns); }
        if (s.bogT > 0.1f) { fz += 0.7f * Sin(t * 17f); kz += 0.7f * Sin(t * 15f + 2f); fx += 0.5f * Sin(t * 13f); }
        if (lt != 0f) { fz += 0.55f * lt; kx -= 0.9f * lt; kz += 0.30f * lt; fx += 0.5f * lt; }
        if (a != null)
        {
            float rise = Sm(a.vy / 6f); fx = -0.55f - 0.5f * rise; kx = -0.15f - 0.4f * rise; fz = 1.15f + 0.15f * s1; kz = 1.20f - 0.15f * s1; fe = -0.55f; ke = -0.55f; if (ds > 1f) { fx = -0.95f; kx = -0.75f; fz = 0.55f; kz = 0.45f; fe = ke = -1.35f; }
            if (a.special) { float fl = 0.35f * Sin(t * 9f); fx = kx = -0.05f; fz = kz = 1.75f + fl; fe = ke = -0.12f; } if (gr != null) { fx = 0.15f; fz = 2.05f; fe = -0.25f; kx = 0.15f; kz = 2.05f; ke = -0.25f; }
            if (tuck != 0f && sup == 0f) { fx = Mix(fx, -1.15f, tuck); kx = Mix(kx, -1.15f, tuck); fz = Mix(fz, 0.22f, tuck); kz = Mix(kz, 0.22f, tuck); fe = Mix(fe, -1.25f, tuck); ke = Mix(ke, -1.25f, tuck); }
        }
        if (sup != 0f) { fx = kx = Mix(fx, -2.55f, sup); fz = kz = Mix(fz, 0.20f, sup); fe = ke = Mix(fe, -0.10f, sup); }
        if (gr != null && a == null) { fz = 1.5f; kz = 1.5f; }
        Arm(F, fx, fz, fe); Arm(K, kx, kz, ke); j[16].Set(0.45f + 0.08f * Sin(t * 5.1f), 0f, -n * 0.45f); j[17].Set(0.2f, 0f, -n * 0.2f);
        // legs as they'd hang if the board were gone: for flying, and for the moment between
        for (int i = 0; i < 2; i++) { bool l = i == 0; float g = l ? 1f : -1f; TH(l).Set(sup != 0f ? 0.05f + 0.10f * Sin(t * 11f + g) : -0.7f, 0f, g * (sup != 0f ? 0.14f : 0.3f)); CA(l).Set(sup != 0f ? 0.12f : 0.9f); FT(l).Set(sup != 0f ? 0.8f : -0.2f); }
        su = sup; grab = gr; fast = a != null || gr != null || lt != 0f ? 1.9f : 1f; nose = ns;
        if (eased && ik > 0.5f) for (int i = 10; i < 16; i++) last[i] = j[i].q;
    }

    // every joint eases into its pose, so he never snaps from one to the next
    void Ease(float dt)
    {
        for (int i = 0; i < 18; i++) { if (!eased) last[i] = j[i].q; else { last[i] = Quaternion.Slerp(last[i], j[i].q, 1f - Mathf.Exp(-(live ? Rate[i] * fast : 13f) * dt)); j[i].q = last[i]; } } eased = true;
    }

    // once he's placed: feet on the board, hand on the rail
    static void Aim(J b, J child, Vector3 dir) => b.q = Arc(child.p.normalized, (Quaternion.Inverse(b.up.Q) * dir).normalized);
    static void Reach(J up, J low, J end, Vector3 to, Vector3 pole)   // bend a limb so its end comes to a point, the elbow out toward the pole
    {
        Vector3 s = up.P, d = to - s; float a = low.p.magnitude, b = end.p.magnitude, L = Max(0.05f, Min((a + b) * 0.998f, d.magnitude)); d = d.normalized; float c = Cl((a * a + L * L - b * b) / (2f * a * L), -1f, 1f), h = a * Mathf.Sqrt(1f - c * c); Vector3 pp = (pole - d * Vector3.Dot(pole, d)).normalized, e = s + d * (a * c) + pp * h;
        Aim(up, low, e - s); Aim(low, end, s + d * L - e);
    }
    void After(S s, float dt, float fac)
    {
        var a = s.air; float n = fac < 0f ? 1f : -1f, nx = fac < 0f ? -1f : 1f, kf = a != null && a.flip == "KICK FLIP" && a.flipP < 1f ? a.flipP : -1f, bz = body.p.z; bool F = n > 0f, K = !F; bool flip = a != null && !string.IsNullOrEmpty(a.flip);
        if (M != null && M.pitch != 0f) tilt.Add(M.pitch);
        if (su > 0f) { body.q = Quaternion.Slerp(body.q, Turn(PI * 0.47f, 0f, 0f), su); body.p += new Vector3(0f, 0.42f * su, -0.98f * su); }
        if (s.lipTrickT > 0f) body.Add(0f, board.e.y * (s.lipTrick == "FINS-FREE SNAP" ? 0.86f : 0.45f));
        // a flip goes round the middle of him, not round his feet
        if (flip && a.flipP < 1f && a.flip != "KICK FLIP" && a.flip != "SUPERMAN") { Vector3 mid = new Vector3(0f, 0.62f, 0f); tilt.p = mid - tilt.q * mid; } else tilt.p = new Vector3(0f, s.lipTrickT > 0f && s.lipTrick == "REENTRY" ? 0.75f * Abs(Sin(tilt.e.x)) : 0f, 0f);
        ik += (1f - ik) * (1f - Mathf.Exp(-14f * dt)); float W = ik * (1f - Sm(su * 1.6f)); Quaternion q3 = tilt.q; bool twist = s.lipTrickT > 0f || (a != null && a.flip != "KICK FLIP"); float walk = s.hangT > 0f && s.hangT < 0.9f ? s.hangT / 0.9f : fn > 0.01f && fn < 0.99f ? fn : -1f, kn = M != null ? M.kneel : 0f;
        if (W > 0.01f) for (int o = 0; o < 2; o++)
        {
            bool front = o == 0, l = front ? F : K; J th = TH(l), ca = CA(l), ft = FT(l); float z = front ? Mix(0.29f, 0.10f, nose) : Mix(-0.33f, -0.06f, nose), y = 0.09f + sole, x = nx * -0.03f; if (M != null && M.feet != 0f) z *= M.feet; if (kn != 0f) { x = Mix(x, l ? 0.11f : -0.11f, kn); if (front) z = Mix(z, 0.27f, kn); }
            Quaternion w0 = th.q, w1 = ca.q, w2 = ft.q;
            if (walk >= 0f) { float st = walk * 3f + (front ? 0f : 0.5f); st -= Mathf.Floor(st); z += (st < 0.5f ? Mix(-0.18f, 0.20f, Sm(st * 2f)) : Mix(0.20f, -0.18f, Sm(st * 2f - 1f))) * Sin(walk * PI); y += 0.10f * Max(0f, Sin(st * 2f * PI)) * Sin(walk * PI); }   // cross-stepping up to the nose
            if (kf >= 0f) { y += 0.40f * Sin(kf * PI); z *= 1f + 0.15f * Sin(kf * PI); }
            Vector3 to = new Vector3(x, y, z); if (twist) { to.y -= 0.09f; to = board.q * to; to.y += 0.09f; } to.z += bz; to = tilt.Out(to); Reach(th, ca, ft, to, q3 * new Vector3(nx, 0.25f, front ? 0.62f : -0.50f));
            Quaternion flat = q3; if (twist) flat *= board.q; flat *= Ax((fac - nx * (front ? 0.45f : -0.10f)) * (1f - kn), 1); ft.q = Quaternion.Inverse(ca.Q) * flat;
            float u = front ? W : W * (1f - kn); th.q = Quaternion.Slerp(w0, th.q, u); ca.q = Quaternion.Slerp(w1, ca.q, u); ft.q = Quaternion.Slerp(w2, ft.q, u);
        }
        // the hand on the rail
        (bool, float, float)? P = grab switch { "INDY GRAB" => (K, 1f, 0.02f), "MUTE GRAB" => (F, 1f, 0.10f), "STALEFISH" => (K, -1f, -0.12f), "LIEN" => (F, -1f, 0.22f), "TAIL GRAB" => (K, 0f, -0.62f), "RAIL" => (s.rail > 0f ? K : F, s.rail > 0f ? 1f : -1f, 0.05f), "PIG DOG" => (F, 1f, 0.34f), _ => ((bool, float, float)?)null };
        if (P != null) rail = P; gk += ((P != null ? 1f : 0f) - gk) * (1f - Mathf.Exp(-15f * dt)); Fists[0] = Fists[1] = 0f;
        if (gk > 0.02f && rail != null)
        {
            var g = rail.Value; J u = UA(g.l), lo = LA(g.l); Quaternion k0 = u.q, k1 = lo.q; Reach(u, lo, HA(g.l), tilt.Out(new Vector3(nx * g.side * 0.25f, 0.15f, g.z + bz)), q3 * new Vector3(nx * g.side * 0.6f, 0.4f, g.z > 0f ? 0.5f : -0.6f));
            u.q = Quaternion.Slerp(k0, u.q, gk); lo.q = Quaternion.Slerp(k1, lo.q, gk); Fists[g.l ? 0 : 1] = 0.8f * gk;
        }
        if (M != null) Blade();
    }

    // ---------- the signatures ----------
    // Each a small scene, in beats. A blade is a place for his fist and a way for the steel to point, both in his body's own space, carried from beat to
    // beat; Blade() then bends the arm to it.
    static readonly Vector3 D0 = new Vector3(0f, -1f, 0f), Off = new Vector3(0.032f, -0.074f, 0.022f);
    static (Vector3 at, Vector3 dir) Beats(float t, params float[] L)   // each: when, where, which way
    {
        int i = 0, n = L.Length / 7; while (i < n - 1 && t > L[(i + 1) * 7]) i++; int b = Mathf.Min(n - 1, i + 1); float k = b == i ? 0f : Sm((t - L[i * 7]) / (L[b * 7] - L[i * 7])); Vector3 V(int q, int o) => new Vector3(L[q * 7 + o], L[q * 7 + o + 1], L[q * 7 + o + 2]);
        return (V(i, 1) + (V(b, 1) - V(i, 1)) * k, (V(i, 4) + (V(b, 4) - V(i, 4)) * k).normalized);
    }
    void Bend(bool l, Vector3 p, Vector3 pole, float W) { J u = UA(l), lo = LA(l); Quaternion k0 = u.q, k1 = lo.q; Reach(u, lo, HA(l), p, pole); u.q = Quaternion.Slerp(k0, u.q, W); lo.q = Quaternion.Slerp(k1, lo.q, W); }
    void Blade()
    {
        Quaternion bq = body.Q;
        if (M.at != null && M.w > 0.01f)
        {
            bool s = M.left; float sgn = s ? 1f : -1f; J h = HA(s); Vector3 g1 = body.Out(M.at.Value), g2 = (bq * M.dir).normalized, g3 = bq * new Vector3(sgn * 0.9f, -0.5f, -0.35f), g4 = g1; Quaternion hw = h.q;
            for (int i = 0; i < 2; i++) { h.q = hw; Bend(s, g4, g3, M.w); h.q = Quaternion.Slerp(h.q, Arc(D0, Quaternion.Inverse(h.up.Q) * g2), M.w); g4 = g1 - h.Q * new Vector3(Off.x * -sgn, Off.y, Off.z); }
            if (M.two > 0.01f) { Bend(!s, g1 - g2 * 0.10f, bq * new Vector3(-sgn * 0.9f, -0.5f, -0.35f), M.two); Fists[s ? 1 : 0] = M.two; }
        }
        if (M.free != null && M.fw > 0.01f) Bend(M.freeLeft, body.Out(M.free.Value), bq * new Vector3(M.freeLeft ? 0.9f : -0.9f, -0.4f, -0.2f), M.fw);
        if (M.look != null) { Vector3 g = sp3.In(M.look.Value) - head.p; float yw = Cl(Mathf.Atan2(g.x, Max(0.2f, Abs(g.z)) * (g.z < 0f ? 1f : 1f)), -1.15f, 1.15f), pt = Cl(-Mathf.Atan2(g.y, Mathf.Sqrt(g.x * g.x + g.z * g.z)), -1.0f, 0.5f); head.q = Quaternion.Slerp(head.q, Ax(yw, 1) * Ax(pt, 0), M.lw); }
    }
    // after each, a beat to finish it (hold)
    static float HoldFor(string k) => k switch { "squire" => 0.75f, "goliath" => 1f, "loaves" => 1f, "dragon" => 1f, "jonah" => 0.5f, _ => 0f };
    string Track(S s, float dt, string key)
    {
        bool riding = s.phase == S.Phase.Ride; if (key == "") key = null;
        if (key != null) { if (sg == null || sg.key != key || sg.done) { sg = new Scene { key = key, v0 = s.air != null ? Max(4f, s.air.vy) : 0f }; hold = null; } sg.t += dt; }
        else if (sg != null && !sg.done) { sg.done = true; if (HoldFor(sg.key) > 0f && sg.t > 0.5f && riding) hold = new Scene { key = sg.key, left = sg.left }; }
        if (hold != null) { hold.t += dt; if (hold.t > HoldFor(hold.key) || s.air != null || !riding) hold = null; }
        if (key == null && hold == null) { M = null; fn = 0f; } return key ?? (hold != null ? "hold" : null);
    }
    void Low(float y, float k) => pelvis.p.y = Mix(pelvis.p.y, sole + y, k);
    void Back(float x2, float x3, float hd) { sp2.Add(x2); sp3.Add(x3); head.Add(hd); }
    void Beat((Vector3 at, Vector3 dir) k) { M.at = k.at; M.dir = k.dir; }
    static readonly float[] HipAt = { 0.17f, 0.80f, 0.14f, 0.35f, -0.55f, -0.75f };
    void Sig(S s, S.Wave w, float dt, string key, float p, float sf, Vector3? look)
    {
        var a = s.air; float t = sg.t, T = s.t; M = new Move(); float n = sf < 0f ? 1f : -1f; bool F = n > 0f; float vy = a != null ? a.vy / Max(0.001f, sg.v0) : -1f; fn = 0f; live = true; var H = HipAt;
        if (key == "jonah") fn = Sm(p / 0.17f) * (1f - Sm((p - 0.90f) / 0.10f));
        Ride(s, w, dt, sf); fast = 1.7f; Fish = false;
        if (key == "hold")
        {
            string k = hold.key; float q = hold.t, done = 1f - Sm((q - HoldFor(k) + 0.28f) / 0.28f);
            if (k == "squire") { Beat(Beats(q, 0f, -0.10f, 1.05f, 0.34f, 0f, 1f, 0.1f, 0.16f, -0.34f, 0.86f, 0.30f, -0.5f, 0.1f, 0.9f, 0.36f, -0.52f, 0.80f, -0.06f, -0.9f, -0.15f, -0.55f, 0.75f, -0.50f, 0.78f, -0.10f, -0.8f, -0.35f, -0.6f)); M.w = done; Low(0.42f, Sm(q / 0.12f) * (1f - Sm((q - 0.35f) / 0.35f))); Arm(true, -0.5f, 1.35f, -0.3f); Back(0.10f, 0.08f, -0.12f); }
            else if (k == "goliath") { float kn = Sm(q / 0.08f) * (1f - Sm((q - 0.55f) / 0.35f)); Beat(Beats(q, 0f, 0f, 0.66f, 0.46f, 0f, -0.85f, 0.5f, 0.42f, 0f, 0.62f, 0.46f, 0f, -0.85f, 0.5f, 0.66f, -0.42f, 0.95f, 0.30f, -0.7f, 0.2f, 0.7f, 1f, -0.55f, 0.92f, -0.05f, -0.8f, -0.2f, -0.6f)); M.w = done; M.two = 1f - Sm((q - 0.42f) / 0.12f); Low(0.26f + 0.02f * Sin(T * 40f) * (1f - Sm(q / 0.4f)), kn); Back(0.34f * kn, 0.22f * kn, -0.05f + 0.30f * kn); }
            else if (k == "dragon") { float x = hold.left ? 0.18f : -0.18f; Beat(Beats(q, 0f, 0f, 0.95f, 0.42f, 0f, 0.3f, 1f, 0.22f, x, 1.76f, 0.10f, 0f, 1f, 0f, 1f, x, 1.78f, 0.06f, 0f, 1f, -0.05f)); M.left = hold.left; M.w = done; Back(-0.22f * done, -0.18f * done, -0.25f * done); Low(0.70f, 0.6f * done); Arm(!hold.left, -0.2f, 1.2f, -1.5f); }
            else if (k == "loaves") { M.free = new Vector3(-0.20f, 1.74f + 0.03f * Sin(T * 16f), 0.12f); M.freeLeft = false; M.fw = Sm(q / 0.18f) * done; Back(-0.15f * done, -0.12f * done, -0.30f * done); Arm(true, -0.4f, 1.35f, -1.3f); Low(0.70f, 0.6f * done); Fish = done > 0.05f; }
            else if (k == "jonah") { Arm(true, -2.7f, 0.45f, -0.7f - 0.4f * Sin(T * 14f)); Arm(false, -2.7f, 0.45f, -0.7f + 0.4f * Sin(T * 14f)); }
            return;
        }
        if (key == "squire")
        {   // out of the scabbard as he leaves the water; tall and narrow through the turns, blade to heaven and a hand on his heart; a salute as he comes down
            float dn = Sm((-vy - 0.30f) / 0.45f), hi = Sm((t - 0.16f) / 0.26f) * (1f - dn), o = 1f - hi; var k = Beats(t, 0f, H[0], H[1], H[2], H[3], H[4], H[5], 0.14f, H[0], H[1], H[2], H[3], H[4], H[5], 0.28f, -0.30f, 1.25f, 0.42f, -0.2f, 0.5f, 0.9f, 0.46f, -0.15f, 1.80f, 0.05f, 0f, 1f, 0f); if (dn > 0f) k.at += (new Vector3(-0.06f, 1.12f, 0.34f) - k.at) * dn;
            Beat(k); M.w = Sm(t / 0.08f); M.feet = 1f - 0.42f * hi; M.free = new Vector3(0.05f, 1.20f, 0.19f); M.freeLeft = true; M.fw = hi; Low(0.755f, hi); Low(0.60f, dn * 0.7f); pelvis.Times(o, 1f, 1f); sp2.Times(o, 1f, 1f); sp3.Times(o, 1f, 1f); head.Times(o, 1f, 1f); Back(-0.10f * hi, -0.10f * hi, -0.42f * hi + 0.15f * dn); M.pitch = -0.10f * hi;
        }
        else if (key == "goliath")
        {   // both hands: swung up from behind him, held over his head at the top with his heels drawn up, then down with all his weight
            float chop = Sm((0.10f - vy) / 0.62f), up = Sm((t - 0.05f) / 0.30f) * (1f - chop); var k = Beats(t, 0f, -0.30f, 0.72f, 0.10f, -0.5f, -0.5f, -0.7f, 0.16f, -0.20f, 0.95f, 0.44f, -0.2f, 0.3f, 1f, 0.34f, 0f, 1.62f, 0.12f, 0f, 0.95f, -0.25f, 0.52f, 0f, 1.66f, -0.04f, 0.10f, 0.62f, -0.78f);
            if (chop > 0f) { float c2 = Mix(-PI * 0.28f, PI * 0.70f, chop); k = (new Vector3(0f, Mix(1.66f, 0.72f, Sm(chop * 1.1f)), Mix(-0.06f, 0.50f, Sin(chop * PI * 0.5f))), new Vector3(0f, Cos(c2), Sin(c2))); } Beat(k); M.w = Sm(t / 0.08f); M.two = Sm((t - 0.10f) / 0.10f);
            Low(0.45f, up); Low(0.62f, Sin(chop * PI)); Low(0.40f, Sm((chop - 0.8f) / 0.2f) * 0.8f); Back(-0.34f * up + 0.42f * chop, -0.26f * up + 0.26f * chop, -0.10f * up - 0.10f * chop); pelvis.Add(-0.22f * up + 0.25f * chop); M.pitch = -0.34f * up + 0.30f * Sin(chop * PI * 0.75f); pelvis.Times(1f, 0.4f, 1f); sp2.Times(1f, 0.4f, 1f); sp3.Times(1f, 0.4f, 1f);
        }
        else if (key == "pilgrim")
        {   // draws, lifts it to heaven, drives it into the deck as he goes down on one knee; bows his head; and gets up again
            float ri = Sm((p - 0.80f) / 0.13f), kn = Sm((p - 0.19f) / 0.10f) * (1f - ri), bow = Sm((p - 0.30f) / 0.10f) * (1f - Sm((p - 0.76f) / 0.08f)), sky = Sm((p - 0.06f) / 0.09f) * (1f - Sm((p - 0.18f) / 0.07f));
            Beat(Beats(p, 0f, H[0], H[1], H[2], H[3], H[4], H[5], 0.03f, H[0], H[1], H[2], H[3], H[4], H[5], 0.08f, -0.25f, 1.30f, 0.40f, -0.1f, 0.6f, 0.9f, 0.14f, 0f, 1.76f, 0.12f, 0f, 1f, 0.02f, 0.18f, 0f, 1.76f, 0.12f, 0f, 1f, 0.05f, 0.225f, 0f, 1.55f, 0.36f, 0f, 0.05f, 1f, 0.28f, 0f, 1.03f, 0.37f, 0f, -1f, 0.03f, 0.80f, 0f, 1.03f, 0.37f, 0f, -1f, 0.03f, 0.87f, -0.10f, 1.10f, 0.36f, 0f, 0.1f, 1f, 0.93f, -0.08f, 1.12f, 0.34f, 0f, 1f, 0f, 1f, H[0], H[1], H[2], H[3], H[4], H[5]));
            M.w = Sm(p / 0.03f) * (1f - Sm((p - 0.95f) / 0.05f)); M.two = Sm((p - 0.09f) / 0.04f) * (1f - Sm((p - 0.82f) / 0.05f)); M.kneel = kn; float st = Sm(p / 0.08f) * (1f - Sm((p - 0.92f) / 0.08f)), o = 1f - st; for (int i = 0; i < 4; i++) j[i].Times(o, o, o);
            Low(0.70f, st * (1f - kn)); pelvis.p.x = Mix(pelvis.p.x, 0f, st); pelvis.p.z = Mix(pelvis.p.z, 0f, st); pelvis.p.y = Mix(pelvis.p.y, 0.452f + 0.006f * Sin(T * 2.2f), kn); pelvis.p.z = Mix(pelvis.p.z, -0.02f, kn);
            Back(-0.10f * sky + 0.12f * bow, -0.12f * sky + 0.14f * bow + 0.02f * Sin(T * 2.2f) * bow, -0.50f * sky + 0.55f * bow); bool b9 = !F; TH(b9).Set(Mix(-0.7f, 0.10f, kn)); CA(b9).Set(Mix(0.9f, 1.46f, kn)); FT(b9).Set(Mix(-0.2f, 0.62f, kn)); if (eased) { int i = b9 ? 10 : 13; for (int k = i; k < i + 3; k++) last[k] = j[k].q; }
        }
        else if (key == "jonah")
        {   // up to the nose, ten toes over; it comes up behind him and he turns his face to follow it, ducks as it goes over, and throws his arms up when it lands
            float s9 = p * 3.8f, wp = (s9 - 0.75f) / 2.7f, over = Sm((wp - 0.05f) / 0.15f) * (1f - Sm((wp - 0.95f) / 0.12f)), duck = Sm((wp - 0.34f) / 0.10f) * (1f - Sm((wp - 0.62f) / 0.12f)), joy = Sm((wp - 0.93f) / 0.07f), a9 = fn; Back(-0.16f * a9 * (1f - duck) + 0.22f * duck, -0.14f * a9 * (1f - duck) + 0.16f * duck, 0f); Low(0.42f, duck);
            for (int i = 0; i < 2; i++) { bool l = i == 0; Arm(l, Mix(Mix(0.45f, -0.7f, duck), -2.65f, joy), Mix(Mix(0.95f + 0.08f * Sin(T * 3f + i), 0.7f, duck), 0.42f, joy), Mix(Mix(-0.12f, -1.7f, duck), -0.6f + (l ? -0.45f : 0.45f) * Sin(T * 15f), joy)); } if (look != null) { M.look = look; M.lw = 0.85f * over; }
        }
        else if (key == "loaves")
        {   // wound up, then let go: small and tight through three turns, low enough to trail a hand, and opening out of the last with the catch
            float wd = Sm(p / 0.09f) * (1f - Sm((p - 0.10f) / 0.08f)), sp = Sm((p - 0.12f) / 0.12f) * (1f - Sm((p - 0.78f) / 0.14f)), op = Sm((p - 0.80f) / 0.14f); sp2.Add(0f, -0.55f * wd * w.dir); sp3.Add(0f, -0.55f * wd * w.dir); head.Add(0f, (0.5f * sp - 0.4f * wd) * w.dir); sp3.Add(0f, 0.30f * sp * w.dir); Low(0.34f, Max(wd, sp)); M.feet = 1f - 0.25f * sp; Back(0.14f * sp - 0.18f * op, 0.12f * sp - 0.12f * op, -0.12f * sp);
            for (int i = 0; i < 2; i++) Arm(i == 0, Mix(-0.9f, -0.3f, op), Mix(Mix(0.30f, 1.0f, wd), 1.55f, op), Mix(-1.55f, -0.15f, Max(op, wd)));
        }
        else if (key == "dragon")
        {   // facing the wall: a long low lunge, his back hand driving the blade in, the water dragging at it
            bool bk = !F; float jd = Sin(T * 31f) * 0.035f + Sin(T * 47f) * 0.02f; sg.left = bk; Low(0.40f, Sm(t / 0.2f)); M.feet = 1.22f; pelvis.p.z += 0.05f; sp2.Add(0f, -n * 0.18f, -n * 0.16f); sp3.Add(0f, -n * 0.14f); head.Set(-0.12f, n * 0.35f, 0f); Arm(bk, -0.05f + jd, 0.5f, -1.2f + jd); HA(bk).Set(0f); Arm(!bk, -1.05f, 0.75f + jd, -0.35f);
        }
    }
    // tricks at the lip that move the whole board: where it goes, before his feet are put on it
    void Lip(S s, float dir)
    {
        float k = Sin(Cl(1f - s.lipTrickT / 0.6f, 0f, 1f) * PI); string n = s.lipTrick; if (n == "TAIL SLIDE") board.Set(0f, 1.15f * k); else if (n == "FINS-FREE SNAP") board.Set(0f, 2.3f * k); else if (n == "LIP SLASH") { board.Set(0f, -0.85f * k); tilt.Add(0f, 0f, 0.45f * k * dir); }
        else if (n == "REENTRY") { float p = 1f - s.lipTrickT / 0.6f; tilt.Add(-0.75f * Sin(Min(1f, p * 2f) * PI) + 0.35f * Sin(Cl(p * 2f - 1f, 0f, 1f) * PI)); } else { board.Set(0f, 0.55f * k); tilt.Add(0f, 0f, 0.32f * k * dir); }
    }
    // on his belly: each arm reaches out ahead, digs, pulls through under the board and comes back over with the elbow high; his shoulders roll and his feet flutter
    void Paddle(float t, bool stroke)
    {
        float a = t * (stroke ? 5.4f : 1.6f), k = stroke ? 1f : 0.35f; body.Set(PI / 2f); body.p = new Vector3(0f, 0.25f, -0.98f); pelvis.p = new Vector3(0f, hip0, 0f); pelvis.Set(0f, 0.05f * k * Sin(a));
        sp2.Set(-0.16f, 0.12f * k * Sin(a), 0.05f * k * Cos(a)); sp3.Set(-0.24f, 0.16f * k * Sin(a), 0.06f * k * Cos(a)); head.Set(-0.72f + 0.05f * Sin(a * 2f), -0.18f * k * Sin(a));
        for (int i = 0; i < 2; i++)
        {
            bool l = i == 0; float ph = (a / (2f * PI) + (l ? 0f : 0.5f)) % 1f; if (ph < 0f) ph++; bool pull = ph < 0.55f; float u = pull ? ph / 0.55f : (ph - 0.55f) / 0.45f, e = Sm(u), hi = Sin(u * PI);
            if (stroke) Arm(l, pull ? Mix(-2.75f, -0.35f, e) : Mix(-0.35f, -2.75f, e), pull ? Mix(0.20f, 0.42f, hi) : Mix(0.3f, 1.25f, hi), pull ? Mix(-0.12f, -0.55f, hi) : Mix(-0.25f, -1.45f, hi)); else Arm(l, -1.95f + 0.12f * Sin(a + i * PI), 0.55f, -0.75f);
            float g = l ? 1f : -1f; TH(l).Set(0.05f + 0.07f * k * Sin(a * 2f + i * PI), 0f, g * 0.06f); CA(l).Set(0.18f + 0.16f * k * Max(0f, Sin(a * 2f + i * PI + 1f))); FT(l).Set(0.9f);
        }
        j[16].Set(-0.08f); j[17].Set(0f); ik = 0f; live = false; gk = 0f; Fists[0] = Fists[1] = 0f;
    }
    // up: hands flat by his ribs, a push, the feet drawn through under him, then up out of the crouch
    bool Pop(S s, S.Wave w, float dt, float k, float fac)
    {
        if (k < 0.28f) { Paddle(s.t, k < 0.12f); if (k >= 0.12f) { float p = Sm((k - 0.12f) / 0.16f); Arm(true, Mix(-1.2f, -0.95f, p), 0.35f, Mix(-1.7f, -0.55f, p)); Arm(false, Mix(-1.2f, -0.95f, p), 0.35f, Mix(-1.7f, -0.55f, p)); sp2.Set(-0.16f - 0.30f * p, sp2.e.y, sp2.e.z); sp3.Set(-0.24f - 0.30f * p, sp3.e.y, sp3.e.z); body.p.y += 0.10f * p; } return false; }
        float u = Sm((k - 0.28f) / 0.34f); Ride(s, w, dt, fac); live = true; fast = 1.6f;
        if (u < 1f) { cS.x = Max(cS.x, 1.15f); cS.v = 0f; body.q = Quaternion.Slerp(Turn(PI / 2f, 0f, 0f), body.q, u); body.p = new Vector3(0f, Mix(0.35f, 0.09f, u) + 0.22f * Sin(u * PI), Mix(-0.98f, 0f, u)); for (int i = 0; i < 2; i++) Arm(i == 0, Mix(-0.95f, -0.6f, u), Mix(0.35f, 0.9f, u), Mix(-0.5f, -0.7f, u)); }
        popK = u; return true;
    }
    void Tumble(float t)
    {
        body.Set(0f); pelvis.Set(0.3f * Sin(t * 5f), 0.3f * Sin(t * 4f + 1f)); sp2.Set(0.35f * Sin(t * 6f), 0.3f * Sin(t * 5f + 2f), 0.25f * Sin(t * 7f)); sp3.Set(0.3f * Sin(t * 6f - 0.6f), 0.3f * Sin(t * 5f + 1.4f)); head.Set(0.4f * Sin(t * 7f), 0.4f * Sin(t * 6f));
        for (int i = 0; i < 2; i++) { bool l = i == 0; float o = i * 2.3f, g = l ? 1f : -1f; Arm(l, -1.1f + 1.3f * Sin(t * 7f + o), 1.1f + 0.9f * Sin(t * 6f + o * 1.7f), -0.7f + 0.6f * Sin(t * 9f + o)); TH(l).Set(-0.7f + 0.8f * Sin(t * 6f + o), 0f, g * (0.35f + 0.2f * Sin(t * 5f + o))); CA(l).Set(0.9f + 0.7f * Sin(t * 7f + o + 1f)); FT(l).Set(0.4f); } ik = 0f; live = false; Fists[0] = Fists[1] = 0f;
    }

    // ---------- a moment of it ---------- (the phone's rideMe). boardNose: from the board's middle to its tip. whale: the great fish, in the board's space, if it's up
    public void Pose(S s, float dt, float boardNose, Vector3? whale)
    {
        var w = s.W; var ph = s.phase; board.Set(0f); tilt.p = Vector3.zero; if (ph != S.Phase.Ride && ph != S.Phase.Kick) yaw = null;
        if ((ph == S.Phase.Ride || ph == S.Phase.Kick) && w != null)
        {
            string key = s.SigOn ? s.bd.key : ""; float p = s.SigP, spin = s.air != null ? s.air.spin : 0f, lean = s.air != null || s.floatT > 0f ? 0f : s.rail * 0.52f * w.dir; if (key == "loaves") spin += PI * 6f * p * p * (3f - 2f * p) * w.dir; tilt.Set(0f, spin, lean);
            float fac = (w.dir > 0 ? -1f : 1f) * PI / 2f; bool slays = s.dragon && s.Covered; if (slays) fac = -fac; if (key == "pilgrim" && p > 0.02f && p < 0.9f) fac = 0f;   // (he turns to face the wall for it)
            float sf = key == "pilgrim" ? (w.dir > 0 ? -1f : 1f) * PI / 2f : fac; string act = Track(s, dt, key != "" ? key : slays ? "dragon" : null); if (act != null) Sig(s, w, dt, act, p, sf, whale); else { Fish = false; Ride(s, w, dt, fac); } live = true;
            if (yaw == null) yaw = fac; yaw += (fac - yaw) * (1f - Mathf.Exp(-9f * dt)); body.Set(0f, yaw.Value); Ease(dt);
            var a = s.air; if (a != null && !string.IsNullOrEmpty(a.flip)) { float f = Min(1f, a.flipP) * PI * 2f; if (a.flip == "RODEO FLIP") { float h = Sin(f / 2f) * 0.70710678f; tilt.q *= new Quaternion(h, 0f, h, Cos(f / 2f)); } else if (a.flip == "FRONTSIDE FLIP") tilt.q *= Ax(f, 0); else if (a.flip == "ALLEY-OOP") tilt.q *= Ax(-f, 1); else if (a.flip == "KICK FLIP") board.Set(0f, 0f, f); }
            if (s.lipTrickT > 0f) Lip(s, w.dir);
            if (key == "jonah") body.p.z = (boardNose - 0.42f) * Min(1f, Min(p * 5f, (1f - p) * 7f)); if (s.hangT > 0f) body.p.z = (boardNose - 0.42f) * Min(1f, s.hangT / 1.2f);
            After(s, dt, sf);
        }
        else if (ph == S.Phase.Wipe && w != null) { tilt.Add(dt * 3f, 0f, dt * 6f); Tumble(s.t); Ease(dt); }
        else if (ph == S.Phase.Pop && w != null) { tilt.Set(0f); float k = Min(1f, s.popT / 0.9f), pf = w.dir > 0 ? -PI / 2f : PI / 2f; bool stood = Pop(s, w, dt, k, pf); Ease(dt); if (stood && popK > 0.45f) After(s, dt, pf); }
        else { M = null; sg = hold = null; fn = 0f; Fish = false; tilt.Set(tilt.e.x * 0.9f, 0f, tilt.e.z * 0.9f); Paddle(s.t, s.pspeed > 0.5f); Ease(dt); }
    }

    // ---------- onto his own bones ----------
    // The phone's x runs to his left and Unity's to his right: a place turns over in x, a turn in y and z.
    static Vector3 V(Vector3 v) => new Vector3(-v.x, v.y, v.z); static Quaternion U(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);
    Transform him, deck, lean9; LuminarBody skin; LuminarRig rig; readonly Transform[] bone = new Transform[18]; readonly Quaternion[] still = new Quaternion[18]; readonly List<(Transform t, int j, Vector3 at, Quaternion turn)> pivots = new List<(Transform, int, Vector3, Quaternion)>();
    public bool Bound => him != null;

    // he must be standing at rest: as he was built, before anything has moved him. tilt: what carries the board and him
    public static LuminarSurfBody Bind(LuminarRig rig, Transform tilt, Transform board)
    {
        if (rig == null || rig.hips == null) return null; var b = new LuminarSurfBody { him = rig.transform, deck = board, lean9 = tilt, rig = rig, skin = rig.GetComponent<LuminarBody>() }; Quaternion back = Quaternion.Inverse(rig.transform.rotation); Transform[] own = { rig.hips, rig.spine, rig.chest, rig.head, rig.armL, rig.foreL, rig.handL, rig.armR, rig.foreR, rig.handR, rig.thighL, rig.shinL, rig.footL, rig.thighR, rig.shinR, rig.footR, rig.cape, rig.cape2 };
        var all = new Dictionary<string, Transform>(); if (b.skin != null && b.skin.pelvis != null) foreach (var t in b.skin.pelvis.GetComponentsInChildren<Transform>(true)) if (!all.ContainsKey(t.name)) all[t.name] = t;
        var at = new Vector3[18]; for (int i = 0; i < 18; i++)
        {
            Transform t = i < 16 && all.TryGetValue(Names[i], out var q) ? q : own[i]; if (i < 16 && t == null) return null; b.bone[i] = t; b.still[i] = t == null ? Quaternion.identity : back * t.rotation; at[i] = t == null ? at[Up[i]] : V(rig.transform.InverseTransformPoint(t.position));
            if (own[i] != null && own[i] != t) b.pivots.Add((own[i], i, back * (own[i].position - t.position), back * own[i].rotation));
        }
        if (rig.neck != null && b.bone[2] != null && all.Count > 0) b.pivots.Insert(Mathf.Min(3, b.pivots.Count), (rig.neck, 2, back * (rig.neck.position - b.bone[2].position), back * rig.neck.rotation));
        b.Rest(at); rig.enabled = false; if (b.skin != null) b.skin.enabled = false; return b;
    }
    // his suit may have longer legs than he was made with (LuminarSuit): the sticks are as long as his bones are now
    void Measure() { for (int i = 1; i < 16; i++) { int u = Up[i]; if (bone[i] == null || bone[u] == null) continue; j[i].p = V(Quaternion.Inverse(bone[u].rotation * Quaternion.Inverse(still[u])) * (bone[i].position - bone[u].position)); } }
    public Vector3 Space(Vector3 world) => V(Quaternion.Inverse(lean9.parent.rotation) * (world - lean9.parent.position));   // a place in the world, in the board's space (before it tilts)
    public void Moment(S s, float dt, float boardNose, Vector3? whale) { Measure(); Pose(s, dt, boardNose, whale); Put(); }
    void Put()
    {
        lean9.localPosition = V(tilt.p); lean9.localRotation = U(tilt.q); if (deck != null) deck.localRotation = U(board.q); him.localPosition = V(body.p); him.localRotation = U(body.q);
        Quaternion q0 = him.rotation; var turn = new Quaternion[18]; for (int i = 0; i < 18; i++) turn[i] = Up[i] < 0 ? j[i].q : turn[Up[i]] * j[i].q;
        for (int i = 0; i < 18; i++) { var t = bone[i]; if (t == null) continue; if (i == 0) t.position = him.TransformPoint(V(j[0].p)); else if (i >= 16) t.position = bone[Up[i]].position + q0 * U(turn[Up[i]]) * V(j[i].p); if (i == 6 || i == 9) { int h = i == 6 ? 0 : 1; steel[h] = q0 * U(turn[i]); if (Hilt[h] > 0f) turn[i] *= Ax(0.9f * Hilt[h], 0); } t.rotation = q0 * U(turn[i]) * still[i]; }
        foreach (var (t, i, at, r0) in pivots) { Quaternion f = q0 * U(turn[i]); t.SetPositionAndRotation(bone[i].position + f * at, f * r0); }
        if (skin != null) { skin.Pauldrons(); skin.Fist(false, Mathf.Max(Fists[0], Hilt[0])); skin.Fist(true, Mathf.Max(Fists[1], Hilt[1])); }
    }
    public float[] Hilt { get; } = new float[2];   // a sword in this hand: closed on it
    readonly Quaternion[] steel = { Quaternion.identity, Quaternion.identity };   // the way a blade lies in each hand: his wrist turns up along the hilt, and the blade goes where the pose has it
    // the middle of a fist, and the way a blade runs out of it
    public Vector3 Palm(bool left, out Vector3 along, out Vector3 flat) { int i = left ? 6 : 9; Quaternion f = bone[i].rotation * Quaternion.Inverse(still[i]); Quaternion g = steel[left ? 0 : 1]; along = g * Vector3.down; flat = g * Vector3.right; return bone[i].position + f * V(new Vector3(Off.x * (left ? -1f : 1f), Off.y, Off.z)); }
}
