using System;
using System.Collections.Generic;

// Cloth that hangs, swings and folds: his cape, the skirts of his tabard, the hide on his back. The same sums as the phone's (Web/forge/cloth.js),
// number for number: each is a small net of points with weight, pinned where it's sewn to him; the points fall, drag on the air and are kept out
// of his body, and what's drawn rides on the net. Done in the world's own space, so his running, turning and stopping swing it by themselves.
//   new LuminarCloth(sheets, side)      sheets: the bare cloth as cut; side: -1 where his left is -x (Unity), 1 where it's +x (the phone, the test)
//   Bind(points, normals, kind)         a piece of the drawing, tied to the nets as both were made; Tick fills its P and N
//   Tick(T, dt)                         every frame, once spine, pelvis, limbs and root say where he is
public sealed class LuminarCloth
{
    public sealed class Sheet { public int kind, side, bone, pin, nu, nv; public bool fur; public float pad; public float[] g; }   // kind: 0 skirt, 1 cape, 2 and 3 its flaps; side: 1 before him, -1 behind; bone: 0 pelvis, 1 the top of his back
    const int S3 = 3;
    static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v; static double Sqrt(double v) => Math.Sqrt(v); static double Sin(double v) => Math.Sin(v);

    // ---------- a finer net (three to a square) smooth through the coarse one's points, each with its own cross, down and out ----------
    static readonly double[][] CR = MakeCR(); static double[][] MakeCR() { var r = new double[3][]; for (int k = 0; k < 3; k++) { double t = k / 3.0, t2 = t * t, t3 = t2 * t; r[k] = new[] { -0.5 * t + t2 - 0.5 * t3, 1 - 2.5 * t2 + 1.5 * t3, 0.5 * t + 2 * t2 - 1.5 * t3, -0.5 * t2 + 0.5 * t3 }; } return r; }
    sealed class Fine
    {
        public readonly int w, h, nu, nv; public readonly float[] P, A, B, C, L; public float[] L0, fold; readonly float[] row;
        public Fine(int nu, int nv) { w = nu * S3 + 1; h = nv * S3 + 1; this.nu = nu; this.nv = nv; int n = w * h; P = new float[n * 3]; A = new float[n * 3]; B = new float[n * 3]; C = new float[n * 3]; L = new float[n]; fold = new float[n]; row = new float[(nu + 1) * 3]; }
        public void Set(double[] X)
        {
            int W = nu + 1; var R = row; for (int j = 0; j < h; j++)
            {
                int b = Math.Min(nv - 1, j / S3), t = j - b * S3; bool e = t == S3; var a = CR[e ? 0 : t]; int r0 = e ? b + 1 : b, i0 = r0 * W * 3, im = Math.Max(0, r0 - 1) * W * 3, i1 = Math.Min(nv, r0 + 1) * W * 3, i2 = Math.Min(nv, r0 + 2) * W * 3; double a0 = a[0], a1 = a[1], a2 = a[2], a3 = a[3];
                for (int i = 0; i < W * 3; i++) R[i] = (float)(a0 * X[im + i] + a1 * X[i0 + i] + a2 * X[i1 + i] + a3 * X[i2 + i]);
                for (int i = 0; i < w; i++) { b = Math.Min(nu - 1, i / S3); t = i - b * S3; e = t == S3; a = CR[e ? 0 : t]; r0 = e ? b + 1 : b; int k = (j * w + i) * 3, q0 = r0 * 3, qm = Math.Max(0, r0 - 1) * 3, q1 = Math.Min(nu, r0 + 1) * 3, q2 = Math.Min(nu, r0 + 2) * 3; for (int c = 0; c < 3; c++) P[k + c] = (float)(a[0] * R[qm + c] + a[1] * R[q0 + c] + a[2] * R[q1 + c] + a[3] * R[q2 + c]); }
            }
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
            {
                int k = j * w + i, l = (i > 0 ? k - 1 : k) * 3, r = (i < w - 1 ? k + 1 : k) * 3, u = (j > 0 ? k - w : k) * 3, d = (j < h - 1 ? k + w : k) * 3, m = k * 3; double ax = P[r] - P[l], ay = P[r + 1] - P[l + 1], az = P[r + 2] - P[l + 2], bx = P[d] - P[u], by = P[d + 1] - P[u + 1], bz = P[d + 2] - P[u + 2], la = Sqrt(ax * ax + ay * ay + az * az) + 1e-9; L[k] = (float)(la / (i > 0 && i < w - 1 ? 2 : 1)); ax /= la; ay /= la; az /= la;
                double cx = ay * bz - az * by, cy = az * bx - ax * bz, cz = ax * by - ay * bx, lc = Sqrt(cx * cx + cy * cy + cz * cz) + 1e-9; cx /= lc; cy /= lc; cz /= lc; A[m] = (float)ax; A[m + 1] = (float)ay; A[m + 2] = (float)az; C[m] = (float)cx; C[m + 1] = (float)cy; C[m + 2] = (float)cz; B[m] = (float)(cy * az - cz * ay); B[m + 1] = (float)(cz * ax - cx * az); B[m + 2] = (float)(cx * ay - cy * ax);
            }
        }
    }

    // ---------- his body, as the cloth meets it ----------
    static readonly double[][] TorRows = { new[] { 0.90, 0.186, 0.160, 0.172 }, new[] { 0.97, 0.166, 0.142, 0.154 }, new[] { 1.04, 0.150, 0.130, 0.142 }, new[] { 1.12, 0.156, 0.140, 0.142 }, new[] { 1.22, 0.180, 0.168, 0.158 }, new[] { 1.32, 0.202, 0.186, 0.178 }, new[] { 1.40, 0.196, 0.166, 0.180 }, new[] { 1.46, 0.160, 0.124, 0.168 }, new[] { 1.50, 0.118, 0.100, 0.130 } };
    readonly double[] tor = new double[3]; double[] Tor(double y) { TorAt(y, tor); return tor; }
    static void TorAt(double y, double[] o)
    {
        var R = TorRows; int i = 0; while (i < R.Length - 2 && y > R[i + 1][0]) i++; double[] a = R[i], b = R[i + 1], p = R[Math.Max(0, i - 1)], n = R[Math.Min(R.Length - 1, i + 2)]; double u = Clamp((y - a[0]) / (b[0] - a[0]), 0, 1), u2 = u * u, u3 = u2 * u;
        for (int k = 1; k < 4; k++) { double m0 = (b[k] - p[k]) / 2, m1 = (n[k] - a[k]) / 2; o[k - 1] = (2 * u3 - 3 * u2 + 1) * a[k] + (u3 - 2 * u2 + u) * m0 + (-2 * u3 + 3 * u2) * b[k] + (u3 - u2) * m1; }
    }
    // thigh, shin, upper arm, forearm: left and right, as the joints stand at rest (his left +x here), and how thick
    static readonly double[][] Limb = { new[] { 0.1051, 0.9668, 0, 0.1051, 0.5826, 0, 0.134 }, new[] { -0.1051, 0.9668, 0, -0.1051, 0.5826, 0, 0.134 }, new[] { 0.1051, 0.5826, 0, 0.1051, 0.175, 0, 0.138 }, new[] { -0.1051, 0.5826, 0, -0.1051, 0.175, 0, 0.138 }, new[] { 0.2454, 1.4257, 0, 0.2582, 1.1376, 0, 0.08 }, new[] { -0.2454, 1.4257, 0, -0.2582, 1.1376, 0, 0.08 }, new[] { 0.2582, 1.1376, 0, 0.2625, 0.8761, 0.0213, 0.076 }, new[] { -0.2582, 1.1376, 0, -0.2625, 0.8761, 0.0213, 0.076 } };
    static readonly double[][] Bone = { new[] { 0, 0.9599, -0.0384 }, new[] { 0, 1.3073, 0.0067 } };   // the pelvis, the top of his back, at rest
    static double Seg(double x, double y, double z, double ax, double ay, double az, double bx, double by, double bz) { double ux = bx - ax, uy = by - ay, uz = bz - az, t = Clamp(((x - ax) * ux + (y - ay) * uy + (z - az) * uz) / (ux * ux + uy * uy + uz * uz), 0, 1); ax += ux * t - x; ay += uy * t - y; az += uz * t - z; return Sqrt(ax * ax + ay * ay + az * az); }

    sealed class Panel
    {
        public readonly Sheet d; public readonly int nu, nv, n; public readonly double[] o, x, q, v, t, t0, l, w, far, T; public readonly int[] Ta; public readonly Fine fine; public readonly double[] at; public float[][] near; public float[] in9; public byte[] hit; public Panel over; public double[] lz;
        public Panel(Sheet d, LuminarCloth c)
        {
            this.d = d; nu = d.nu; nv = d.nv; int W = nu + 1; n = W * (nv + 1); o = new double[n * 3]; for (int i = 0; i < n * 3; i++) o[i] = d.g[i]; x = new double[n * 3]; q = new double[n * 3]; v = new double[n * 3]; t = new double[n * 3]; t0 = new double[n * 3]; l = new double[n * 3]; w = new double[n]; far = new double[n]; hit = new byte[n]; for (int k = 0; k < n; k++) w[k] = k / W < d.pin ? 0 : 1;
            // what ties point to point: which two; how long, how hard it won't stretch, how hard it won't shorten
            var ta = new List<int>(); var tv = new List<double>(); void Tie(int a, int b, double s, double e) { if (w[a] == 0 && w[b] == 0) return; ta.Add(a); ta.Add(b); tv.Add(Len(a, b)); tv.Add(s); tv.Add(e); }
            for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) { int k = j * W + i; if (j > 0) Tie(k - W, k, 1, d.fur ? 0.8 : 0.5); if (i > 0) Tie(k - 1, k, 0.9, d.fur ? 0.6 : 0.16); if (i > 0 && j > 0) { Tie(k - W - 1, k, 0.35, d.fur ? 0.3 : 0.05); Tie(k - W, k - 1, 0.35, d.fur ? 0.3 : 0.05); } if (j > 1) Tie(k - 2 * W, k, 0, d.fur ? 0.22 : 0.035); if (i > 1) Tie(k - 2, k, 0, d.fur ? 0.35 : 0.05); }
            Ta = ta.ToArray(); T = tv.ToArray(); for (int i = 0; i <= nu; i++) { double s = 0; for (int j = d.pin; j <= nv; j++) { int k = j * W + i; s += Len(k - W, k); far[k] = s * 1.015; } }
            fine = new Fine(nu, nv); fine.Set(o); fine.L0 = (float[])fine.L.Clone(); at = c.At(d.bone);
            // how near each point already lies to his body as it was made: nothing pushes it further off than that
            double fat = d.kind == 1 ? 0 : Math.Max(0, d.pad - 0.0301); near = new float[Limb.Length][]; for (int i = 0; i < Limb.Length; i++) { var L = Limb[i]; var N = near[i] = new float[n]; for (int k = 0; k < n; k++) N[k] = (float)Math.Min(L[6] + fat, Seg(o[k * 3], o[k * 3 + 1], o[k * 3 + 2], L[0] * c.side, L[1], L[2], L[3] * c.side, L[4], L[5]) - 0.002); }
            in9 = new float[n]; for (int k = 0; k < n; k++) { int i = k * 3; var r = c.Tor(o[i + 1]); double e = Sqrt(Math.Pow(o[i] / (r[0] + d.pad), 2) + Math.Pow(o[i + 2] / ((o[i + 2] > 0 ? r[1] : r[2]) + d.pad), 2)); in9[k] = (float)Math.Min(1, e); }
        }
        double Len(int a, int b) { a *= 3; b *= 3; double e = o[a] - o[b], f = o[a + 1] - o[b + 1], g = o[a + 2] - o[b + 2]; return Sqrt(e * e + f * f + g * g); }
    }
    double[] At(int bone) => new[] { Bone[bone][0] * side, Bone[bone][1], Bone[bone][2] };

    // a joint's place in the world: its three axes (as long as he is scaled), then where it is
    public sealed class Frame { public readonly double[] e = new double[12]; internal double[] a; internal double s, k; internal void Ready() { s = Sqrt(e[0] * e[0] + e[1] * e[1] + e[2] * e[2]); k = 1 / (s * s); } }
    public readonly Frame pelvis = new Frame(), spine = new Frame(); public readonly double[] limbs = new double[8 * 6]; public readonly double[] root = new double[12];   // limbs: both ends of each, in the world, in Limb's order; root: into his own space (three axes, then the shift)
    public double floor, windX, windZ; public double? hold, capeFloor; public double[] capeWall;   // hold: how far behind his chest something on his back presses the cape
    public double[] scabbard;                                 // the scabbard at his hip, end to end in the world, or null
    readonly double side; readonly Panel[] list; readonly List<Piece> pieces = new List<Piece>(); double age = -1, left, sc; double[] was;

    public LuminarCloth(IList<Sheet> sheets, double side)
    {
        this.side = side; pelvis.a = At(0); spine.a = At(1); list = new Panel[sheets.Count]; for (int i = 0; i < list.Length; i++) list[i] = new Panel(sheets[i], this);
        Panel skirt = Array.Find(list, p => p.d.kind == 0 && p.d.side < 0); foreach (var p in list) p.over = p.d.kind == 1 && p.d.side < 0 ? skirt : null;
    }

    // ---------- the drawing, tied to the nets ----------
    public sealed class Tied { internal byte[] pan; internal int[] c; internal float[] s, p, m; internal int n; }   // worked out once for a suit, and shared by all who wear it
    public sealed class Piece { internal Tied b; public float[] P, N; }
    public Tied Tie(float[] P, float[] N, byte[] K)
    {
        int n = P.Length / 3; var b = new Tied { n = n, pan = new byte[n], c = new int[n], s = new float[n * 2], p = new float[n * 3], m = new float[n * 3] }; var o = new double[3]; var du = new double[3]; var dv = new double[3]; var d = new double[3]; var A = new double[3]; var B = new double[3]; var C = new double[3];
        for (int k = 0; k < n; k++)
        {
            double x = P[k * 3], y = P[k * 3 + 1], z = P[k * 3 + 2], bd = 1e9; int best = 0, j = 0;
            for (int q = 0; q < list.Length; q++) { var pn = list[q]; if (pn.d.kind != K[k]) continue; if (pn.d.kind == 0 && pn.d.side * z < 0) continue; var Q = pn.fine.P; for (int i = 0; i < Q.Length; i += 6) { double e = (Q[i] - x) * (Q[i] - x) + (Q[i + 1] - y) * (Q[i + 1] - y) + (Q[i + 2] - z) * (Q[i + 2] - z); if (e < bd) { bd = e; best = q; j = i / 3; } } }
            var F = list[best].fine; int w = F.w, iu, iv, a; double u = j % w, v = j / w, fu, fv; void Where() { iu = (int)Clamp(Math.Floor(u), 0, w - 2); iv = (int)Clamp(Math.Floor(v), 0, F.h - 2); a = (iv * w + iu) * 3; fu = u - iu; fv = v - iv; Bil(F.P, a, w * 3, fu, fv, o); }
            iu = iv = a = 0; fu = fv = 0; for (int t = 0; t < 4; t++)
            {
                Where(); for (int c = 0; c < 3; c++) { du[c] = (F.P[a + 3 + c] - F.P[a + c]) * (1 - fv) + (F.P[a + w * 3 + 3 + c] - F.P[a + w * 3 + c]) * fv; dv[c] = (F.P[a + w * 3 + c] - F.P[a + c]) * (1 - fu) + (F.P[a + w * 3 + 3 + c] - F.P[a + 3 + c]) * fu; }
                d[0] = x - o[0]; d[1] = y - o[1]; d[2] = z - o[2]; double uu = Dot(du, du), vv = Dot(dv, dv), uv = Dot(du, dv), pu = Dot(d, du), pv = Dot(d, dv), D = uu * vv - uv * uv + 1e-14; u = Clamp(u + (pu * vv - pv * uv) / D, 0, w - 1); v = Clamp(v + (pv * uu - pu * uv) / D, 0, F.h - 1);
            }
            Where(); d[0] = x - o[0]; d[1] = y - o[1]; d[2] = z - o[2]; Bil(F.A, a, w * 3, fu, fv, A); Bil(F.B, a, w * 3, fu, fv, B); Bil(F.C, a, w * 3, fu, fv, C); double nx = N[k * 3], ny = N[k * 3 + 1], nz = N[k * 3 + 2]; b.pan[k] = (byte)best; b.c[k] = a; b.s[k * 2] = (float)fu; b.s[k * 2 + 1] = (float)fv;
            b.p[k * 3] = (float)Dot(d, A); b.p[k * 3 + 1] = (float)Dot(d, B); b.p[k * 3 + 2] = (float)Dot(d, C); b.m[k * 3] = (float)(nx * A[0] + ny * A[1] + nz * A[2]); b.m[k * 3 + 1] = (float)(nx * B[0] + ny * B[1] + nz * B[2]); b.m[k * 3 + 2] = (float)(nx * C[0] + ny * C[1] + nz * C[2]);
        }
        return b;
    }
    public Piece Bind(Tied b, float[] P, float[] N) { var g = new Piece { b = b, P = (float[])P.Clone(), N = (float[])N.Clone() }; pieces.Add(g); return g; }
    static double Dot(double[] a, double[] b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
    static void Bil(float[] P, int a, int w, double u, double v, double[] to) { double p = (1 - u) * (1 - v), q = u * (1 - v), r = (1 - u) * v, s = u * v; for (int c = 0; c < 3; c++) to[c] = p * P[a + c] + q * P[a + 3 + c] + r * P[a + w + c] + s * P[a + w + 3 + c]; }

    static void Out(Frame f, double x, double y, double z, double[] T, int i) { var e = f.e; x -= f.a[0]; y -= f.a[1]; z -= f.a[2]; T[i] = e[0] * x + e[3] * y + e[6] * z + e[9]; T[i + 1] = e[1] * x + e[4] * y + e[7] * z + e[10]; T[i + 2] = e[2] * x + e[5] * y + e[8] * z + e[11]; }
    readonly double[] l9 = new double[3];
    double[] Into(Frame f, double[] X, int i) { var e = f.e; double x = X[i] - e[9], y = X[i + 1] - e[10], z = X[i + 2] - e[11]; l9[0] = (e[0] * x + e[1] * y + e[2] * z) * f.k + f.a[0]; l9[1] = (e[3] * x + e[4] * y + e[5] * z) * f.k + f.a[1]; l9[2] = (e[6] * x + e[7] * y + e[8] * z) * f.k + f.a[2]; return l9; }

    public void Tick(double T, double dt, bool crowd = false)   // crowd: many to do, so one step a frame
    {
        if (list.Length == 0) return; pelvis.Ready(); spine.Ready(); sc = pelvis.s; var e = pelvis.e; bool jump = was == null || Sqrt(Math.Pow(e[9] - was[0], 2) + Math.Pow(e[10] - was[1], 2) + Math.Pow(e[11] - was[2], 2)) > 1.2; was = was ?? new double[3]; was[0] = e[9]; was[1] = e[10]; was[2] = e[11]; bool fresh = jump || age < 0;
        foreach (var p in list) { Array.Copy(p.t, p.t0, p.t.Length); var f = p.d.bone == 1 ? spine : pelvis; for (int k = 0; k < p.n; k++) Out(f, p.o[k * 3], p.o[k * 3 + 1], p.o[k * 3 + 2], p.t, k * 3); if (fresh) { Array.Copy(p.t, p.x, p.t.Length); Array.Copy(p.t, p.q, p.t.Length); Array.Copy(p.t, p.t0, p.t.Length); Array.Clear(p.v, 0, p.v.Length); } }
        left += Math.Min(dt, 0.05); if (fresh) { age = 0; left = 0; for (int i = 0; i < 70; i++) Step(1.0 / 60, T + i / 60.0 - 70 / 60.0, 1, i < 45 ? 0.90 : 1); } else if (left >= 0.006) { int n = crowd ? 1 : (int)Math.Ceiling(left / 0.0172); double h = left / n; for (int i = 0; i < n; i++) Step(h, T - left + (i + 1) * h, (i + 1) / (double)n, 1); left = 0; }
        Draw();
    }

    void Step(double h, double T, double u, double calm)
    {
        const double g = 11;   // the air: hardly stirring, with a breath in it now and then
        double gust = 0.35 + 0.55 * Math.Pow(0.5 + 0.5 * Sin(T * 0.37 + 1.3 * Sin(T * 0.23)), 3), wa = 0.9 + 0.7 * Sin(T * 0.11), wx = Sin(wa) * gust + windX, wz = Math.Cos(wa) * gust + windZ;
        foreach (var p in list)
        {
            double[] x = p.x, q = p.q, v = p.v, t = p.t, t0 = p.t0, w = p.w; int W = p.nu + 1, n = p.n, nv = p.nv, nu = p.nu, pin = p.d.pin; bool fur = p.d.fur; double kd = fur ? 1.0 : p.d.kind != 1 ? 1.5 : 1.75; Array.Copy(x, q, x.Length);
            for (int k = 0; k < n; k++)
            {
                int m = k * 3; if (w[k] == 0) { x[m] = t0[m] + (t[m] - t0[m]) * u; x[m + 1] = t0[m + 1] + (t[m + 1] - t0[m + 1]) * u; x[m + 2] = t0[m + 2] + (t[m + 2] - t0[m + 2]) * u; continue; }
                int c = k % W, r = k / W, l = (c > 0 ? k - 1 : k) * 3, R = (c < nu ? k + 1 : k) * 3, U = (k - W) * 3, D = (r < nv ? k + W : k) * 3; double ax = q[R] - q[l], ay = q[R + 1] - q[l + 1], az = q[R + 2] - q[l + 2], bx = q[D] - q[U], by = q[D + 1] - q[U + 1], bz = q[D + 2] - q[U + 2], nx = ay * bz - az * by, ny = az * bx - ax * bz, nz = ax * by - ay * bx, ln = Sqrt(nx * nx + ny * ny + nz * nz) + 1e-9; nx /= ln; ny /= ln; nz /= ln;
                double rx = wx - v[m], ry = -v[m + 1], rz = wz - v[m + 2], sp = Sqrt(rx * rx + ry * ry + rz * rz), un = Clamp(rx * nx + ry * ny + rz * nz, -9, 9), fl = sp * sp * 0.16 * Sin(T * (5 + sp) - r * 0.85 + c * 0.55 + p.d.side) * (r / (double)nv), a = kd * un + (fur ? 0.3 : 1) * Clamp(fl, -5, 5), dr = fur ? 0.5 : 0.34;
                v[m] = (v[m] + h * (a * nx + dr * rx)) * calm; v[m + 1] = (v[m + 1] + h * (a * ny + dr * ry - g)) * calm; v[m + 2] = (v[m + 2] + h * (a * nz + dr * rz)) * calm; x[m] += v[m] * h; x[m + 1] += v[m + 1] * h; x[m + 2] += v[m + 2] * h;
                // the first of it below the seam still keeps something of the shape he was measured for
                int below = r - pin; if (below < 2) { double mem = (below > 0 ? 0.05 : 0.16) * (fur ? 1.8 : 1) * h * 60; x[m] += (t[m] - x[m]) * mem; x[m + 1] += (t[m + 1] - x[m + 1]) * mem; x[m + 2] += (t[m + 2] - x[m + 2]) * mem; }
            }
            var E = p.T; var Ea = p.Ta; int ne = Ea.Length / 2; var far = p.far; for (int it = 0; it < 6; it++)
            {
                for (int i = 0; i < ne; i++) { int A = Ea[i * 2], B = Ea[i * 2 + 1], a3 = A * 3, b3 = B * 3; double wa9 = w[A], wb = w[B], dx = x[b3] - x[a3], dy = x[b3 + 1] - x[a3 + 1], dz = x[b3 + 2] - x[a3 + 2], d = Sqrt(dx * dx + dy * dy + dz * dz) + 1e-9, want = E[i * 3] * sc, s = d > want ? E[i * 3 + 1] : E[i * 3 + 2]; if (s == 0) continue; s *= (d - want) / d / (wa9 + wb); x[a3] += dx * s * wa9; x[a3 + 1] += dy * s * wa9; x[a3 + 2] += dz * s * wa9; x[b3] -= dx * s * wb; x[b3 + 1] -= dy * s * wb; x[b3 + 2] -= dz * s * wb; }
                if ((it & 1) == 1) Keep(p);
            }
            for (int k = pin * W; k < n; k++) { int m = k * 3, o = ((pin - 1) * W + k % W) * 3; double dx = x[m] - x[o], dy = x[m + 1] - x[o + 1], dz = x[m + 2] - x[o + 2], d = Sqrt(dx * dx + dy * dy + dz * dz), F = far[k] * sc; if (d > F) { double s = F / d; x[m] = x[o] + dx * s; x[m + 1] = x[o + 1] + dy * s; x[m + 2] = x[o + 2] + dz * s; } }
            for (int k = pin * W; k < n; k++) { int m = k * 3; double dx = (x[m] - q[m]) / h, dy = (x[m + 1] - q[m + 1]) / h, dz = (x[m + 2] - q[m + 2]) / h, d = Sqrt(dx * dx + dy * dy + dz * dz), s = (d > 14 ? 14 / d : 1) * Math.Exp(-0.7 * h) * (p.hit[k] != 0 ? 1 - Math.Min(0.5, 9 * h) : 1); v[m] = dx * s; v[m + 1] = dy * s; v[m + 2] = dz * s; }
        }
    }

    // out of his body, his legs, his arms and the ground
    void Keep(Panel p)
    {
        var x = p.x; int n = p.n, W = p.nu + 1; var d = p.d; bool cape = d.kind == 1; double pad = d.pad, gy = (cape && capeFloor.HasValue ? capeFloor.Value : floor) + 0.014; Frame S = spine, H = pelvis; var hit = p.hit; var sk = p.over; var L = limbs; Array.Clear(hit, 0, n);
        if (sk != null) { if (sk.lz == null) sk.lz = new double[sk.n * 3]; for (int k = 0; k < sk.n; k++) { var l = Into(H, sk.x, k * 3); sk.lz[k * 3] = l[0]; sk.lz[k * 3 + 1] = l[1]; sk.lz[k * 3 + 2] = l[2]; } }
        for (int k = d.pin * W; k < n; k++)
        {
            int m = k * 3; for (int i = 0; i < (cape ? 8 : 4); i++) { int c = i * 6; double ux = L[c + 3] - L[c], uy = L[c + 4] - L[c + 1], uz = L[c + 5] - L[c + 2], t = Clamp(((x[m] - L[c]) * ux + (x[m + 1] - L[c + 1]) * uy + (x[m + 2] - L[c + 2]) * uz) / (ux * ux + uy * uy + uz * uz), 0, 1), dx = x[m] - L[c] - ux * t, dy = x[m + 1] - L[c + 1] - uy * t, dz = x[m + 2] - L[c + 2] - uz * t, R = p.near[i][k] * sc, q = dx * dx + dy * dy + dz * dz; if (R > 0 && q < R * R) { q = Sqrt(q) + 1e-6; double e = (R - q) / q; x[m] += dx * e; x[m + 1] += dy * e; x[m + 2] += dz * e; hit[k] = 1; } }
            if (cape && scabbard != null)   // the cape lies over the outside of the scabbard
            {
                var g = scabbard; double vx = g[3] - g[0], vy = g[4] - g[1], vz = g[5] - g[2], u9 = Clamp(((x[m] - g[0]) * vx + (x[m + 1] - g[1]) * vy + (x[m + 2] - g[2]) * vz) / (vx * vx + vy * vy + vz * vz), 0, 1), qx = x[m] - g[0] - vx * u9, qy = x[m + 1] - g[1] - vy * u9, qz = x[m + 2] - g[2] - vz * u9; var h9 = H.e; double bx = -h9[6] / sc, bz = -h9[8] / sc, sx9 = h9[0] / sc, sz9 = h9[2] / sc, al = qx * sx9 + qz * sz9, bh = qx * bx + qz * bz; const double want9 = 0.055;
                if (Math.Abs(al) < 0.10 && Math.Abs(qy) < 0.12 && bh < want9 && bh > -0.30) { double ps = (want9 - bh) * (1 - Math.Abs(al) / 0.10 * 0.7); x[m] += bx * ps; x[m + 2] += bz * ps; hit[k] = 1; }
            }
            double[] l; if (cape)   // his trunk, as it was measured
            {
                l = Into(S, x, m); if (l[1] > 1.12 && l[1] < 1.47) { var r = Tor(l[1]); if (Push(l, r, pad, p.in9[k])) { hit[k] = 1; Out(S, l[0], l[1], l[2], x, m); } if (hold.HasValue && l[1] > 0.95 && Math.Abs(l[0]) < 0.26 && l[2] < hold.Value) { l = Into(S, x, m); Out(S, l[0], l[1], hold.Value, x, m); hit[k] = 1; } }
                else if (hold.HasValue && l[1] > 0.95 && l[1] < 1.13 && Math.Abs(l[0]) < 0.26 && l[2] < hold.Value) Out(S, l[0], l[1], hold.Value, x, m);
            }
            l = Into(H, x, m); if (l[1] > 0.84 && l[1] < 1.13) { var r = Tor(Math.Max(0.90, l[1])); if (Push(l, r, pad, p.in9[k])) { hit[k] = 1; Out(H, l[0], l[1], l[2], x, m); } }
            // the front stays in front and the back behind; and the cape outside the skirt under it
            l = Into(H, x, m); if (l[1] > 0.45 && l[1] < 1.0 && d.side != 0 && Math.Abs(l[0]) < 0.17 && l[2] * d.side < 0.10) { l[2] = 0.10 * d.side; Out(H, l[0], l[1], l[2], x, m); l = Into(H, x, m); }
            if (sk != null) { double z = l[2]; var Z = sk.lz; for (int i = 0; i < Z.Length; i += 3) { double a = l[0] - Z[i], b = l[1] - Z[i + 1], w = a * a + b * b; if (w < 0.0049 && Z[i + 2] < 0) z = Math.Min(z, Z[i + 2] - 0.030 + w * 3); } if (z < l[2]) { Out(H, l[0], l[1], z, x, m); hit[k] = 1; } }
            if (cape && capeWall != null) { double cw = (x[m] - capeWall[0]) * capeWall[2] + (x[m + 2] - capeWall[1]) * capeWall[3]; if (cw < 0) { x[m] -= cw * capeWall[2]; x[m + 2] -= cw * capeWall[3]; hit[k] = 1; } }   // the back of the chair he's sat in
            if (x[m + 1] < gy) { x[m + 1] = gy; hit[k] = 1; }
        }
    }
    static bool Push(double[] l, double[] r, double pad, double lim) { double a = r[0] + pad, b = (l[2] > 0 ? r[1] : r[2]) + pad, e = Sqrt(l[0] * l[0] / (a * a) + l[2] * l[2] / (b * b)); if (e >= lim) return false; e = lim / (e + 1e-6); l[0] *= e; l[2] *= e; return true; }

    // lay the drawing over the nets
    void Draw()
    {
        var e = root; foreach (var p in list) { double[] x = p.x, l = p.l; for (int k = 0; k < p.n; k++) { int m = k * 3; double X = x[m], Y = x[m + 1], Z = x[m + 2]; l[m] = e[0] * X + e[3] * Y + e[6] * Z + e[9]; l[m + 1] = e[1] * X + e[4] * Y + e[7] * Z + e[10]; l[m + 2] = e[2] * X + e[5] * Y + e[8] * Z + e[11]; } var F = p.fine; F.Set(l); for (int k = 0; k < F.L.Length; k++) F.fold[k] = (float)Clamp(Math.Pow(F.L0[k] / F.L[k], 1.5), 0.55, 1.7); }
        foreach (var g in pieces)
        {
            var b = g.b; float[] P = g.P, N = g.N; for (int k = 0; k < b.n; k++)
            {
                var F = list[b.pan[k]].fine; int a = b.c[k], w = F.w * 3, m = k * 3, a1 = a + 3, a2 = a + w, a3 = a + w + 3; float u = b.s[k * 2], v = b.s[k * 2 + 1], p0 = (1 - u) * (1 - v), p1 = u * (1 - v), p2 = (1 - u) * v, p3 = u * v, x = b.p[m], y = b.p[m + 1], z = b.p[m + 2] * F.fold[a / 3], nx = b.m[m], ny = b.m[m + 1], nz = b.m[m + 2]; float[] Q = F.P, A = F.A, B = F.B, C = F.C;
                for (int c = 0; c < 3; c++) { float Ac = p0 * A[a + c] + p1 * A[a1 + c] + p2 * A[a2 + c] + p3 * A[a3 + c], Bc = p0 * B[a + c] + p1 * B[a1 + c] + p2 * B[a2 + c] + p3 * B[a3 + c], Cc = p0 * C[a + c] + p1 * C[a1 + c] + p2 * C[a2 + c] + p3 * C[a3 + c]; P[m + c] = p0 * Q[a + c] + p1 * Q[a1 + c] + p2 * Q[a2 + c] + p3 * Q[a3 + c] + Ac * x + Bc * y + Cc * z; N[m + c] = Ac * nx + Bc * ny + Cc * nz; }
            }
        }
    }
}
