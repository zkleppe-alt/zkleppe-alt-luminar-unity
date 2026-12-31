using System.Collections.Generic;
using UnityEngine;

public enum LuminarSeat { Bench, Stool, Chair, Armchair, Settle, Pew, Bed }

// Sitting down, being sat, lying down, and getting up again. He walks to the front of the seat, turns, leans forward and lets himself
// down onto it with his feet planted; on a bed he sits on the edge first, swings his legs up and lies back with his head on the pillow.
// Once he's settled he doesn't freeze: he breathes, looks about, and every so often shifts how he's sitting. Getting up is the same, backwards.
// The rig (LuminarRig) calls this once a frame when its own joints have been set; villagers sat on a bench use the same (no knight).
public sealed class LuminarRest
{
    readonly LuminarRig rig; readonly LuminarKnight knight; public readonly LuminarSeat kind;
    readonly Vector3 seat, edgeSeat; readonly float yaw, floor; readonly bool front; Vector3 G; float gYaw;      // the seat's top, which way it faces, the floor; G: where he stands to sit, and gets up to
    readonly Vector3 bedRoot; readonly float bedYaw; readonly float table = float.NaN;                             // the bed: where his feet end, which way his head is; a table before him: its height
    readonly List<Vector3> path = new List<Vector3>(); float walked, length; readonly float take, seed; bool rising, over;
    public float U { get; private set; }            // 0 standing, 1 sat
    public float V { get; private set; }            // 0 sat on the edge of the bed, 1 lying in it
    public bool Walking { get; private set; }
    public bool Settled => !Walking && !rising && U >= 1f && (kind != LuminarSeat.Bed || V >= 1f);
    public bool Rising => rising;
    public bool HasBack => kind == LuminarSeat.Chair || kind == LuminarSeat.Armchair || kind == LuminarSeat.Settle || kind == LuminarSeat.Pew;
    public float SeatTop => kind == LuminarSeat.Bed ? edgeSeat.y : seat.y;

    double[] back; public double[] Back { get { if (HasBack && back == null) { Vector3 f = Y(yaw) * Vector3.forward, p = edgeSeat - f * 0.165f; back = new double[] { p.x, p.z, f.x, f.z }; } return back; } }   // the back of the chair, for his cape to stop at: a point, and the way it faces

    static float Ss(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
    static Quaternion Y(float deg) => Quaternion.Euler(0f, deg, 0f);
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    static bool Clear(Vector3 feet) => LuminarKnight.ClearAt(feet);

    // a villager on his bench (his feet's place is his root)
    public LuminarRest(LuminarRig r, float height, float phase) { rig = r; kind = LuminarSeat.Bench; seed = phase; yaw = gYaw = r.transform.eulerAngles.y; floor = r.transform.position.y; seat = edgeSeat = r.transform.position + Vector3.up * height; G = Flat(seat + Y(yaw) * Vector3.forward * 0.42f) + Vector3.up * floor; front = true; U = 1f; mood = Mathf.FloorToInt(phase) % 2 == 0 ? 0 : 3; Take(true); next = 3f + phase % 7f; }

    // the knight. top: the top of the seat (a bed: the middle of it); face: which way the seat faces (a bed: which way its pillow is); half: half the bed's width
    public LuminarRest(LuminarKnight who, LuminarRig r, LuminarSeat k, Vector3 top, float face, float half)
    {
        knight = who; rig = r; kind = k; seed = Random.value * 10f; Vector3 from = who.transform.position; floor = from.y; next = 6f; if (top.y - floor < 0.2f || top.y - floor > 1.1f) floor = top.y - 0.46f;
        if (k == LuminarSeat.Bed)
        {
            bedYaw = face; Vector3 along = Y(face) * Vector3.forward, across = Y(face) * Vector3.right; float side = Vector3.Dot(Flat(from - top), across) >= 0f ? 1f : -1f;
            Vector3 By(float s) => top + across * (s * (half + 0.24f)) - along * 0.05f; if (!Clear(Ground(By(side))) && Clear(Ground(By(-side)))) side = -side;   // the side that isn't against the wall
            seat = edgeSeat = top + across * (side * (half - 0.19f)) - along * 0.05f; yaw = Quaternion.LookRotation(across * side).eulerAngles.y; bedRoot = top - along * 0.92f; footSide = -side;
        }
        else { seat = edgeSeat = top; yaw = face; }
        Vector3 fwd = Y(yaw) * Vector3.forward, right = Y(yaw) * Vector3.right, stand = Ground(seat + fwd * 0.44f); front = Clear(stand);
        if (k != LuminarSeat.Bed && Physics.Raycast(new Vector3(seat.x, seat.y + 0.62f, seat.z) + fwd * 0.46f, Vector3.down, out RaycastHit on, 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && on.normal.y > 0.8f) table = on.point.y;
        path.Add(from); Vector3 rel = Flat(from - seat); float ahead = Vector3.Dot(rel, fwd), beside = Vector3.Dot(rel, right) >= 0f ? 1f : -1f;
        if (front) { if (ahead < 0.25f && Mathf.Abs(Vector3.Dot(rel, right)) < 0.6f) path.Add(Ground(seat + right * (beside * 0.72f))); if (ahead < 0.25f) path.Add(Ground(seat + right * (beside * 0.6f) + fwd * 0.44f)); path.Add(stand); G = stand; }
        else if (HasBack) { Vector3 a = Ground(seat + right * (beside * 0.52f) + fwd * 0.06f), b = Ground(seat - right * (beside * 0.52f) + fwd * 0.06f); G = Clear(a) || !Clear(b) ? a : b; path.Add(G); }   // drawn up to a table: in from the side
        else { Vector3 off = rel.sqrMagnitude > 0.01f ? rel.normalized : -fwd; G = Ground(seat + off * Mathf.Clamp(rel.magnitude, 0.42f, 0.55f)); path.Add(G); over = true; }                                      // a bench at a table: over it
        for (int i = 1; i < path.Count; i++) length += (path[i] - path[i - 1]).magnitude; Walking = length > 0.12f; gYaw = who.transform.eulerAngles.y; if (!Walking) G = from;
        take = 0.95f + (front ? 0f : 0.35f); Take(true);
    }
    Vector3 Ground(Vector3 p) => new Vector3(p.x, floor, p.z);
    public void Rise() { if (rising) return; rising = true; if (Walking) { Walking = false; G = knight.transform.position; gYaw = knight.transform.eulerAngles.y; U = 0f; return; } if (U >= 1f) gYaw = front ? yaw : Quaternion.LookRotation(Flat(G - seat).sqrMagnitude > 0.001f ? Flat(G - seat) : Y(yaw) * Vector3.forward).eulerAngles.y; }

    // moves him through it; true when he's on his feet again and done
    public bool Tick(float dt)
    {
        var tr = knight.transform;
        if (Walking)
        {
            walked += 1.75f * dt; float left = walked; int i = 1; while (i < path.Count && left > (path[i] - path[i - 1]).magnitude) { left -= (path[i] - path[i - 1]).magnitude; i++; }
            if (i >= path.Count) { Walking = false; tr.position = G; gYaw = tr.eulerAngles.y; return false; }
            Vector3 d = Flat(path[i] - path[i - 1]); tr.position = Vector3.MoveTowards(path[i - 1], path[i], left); if (d.sqrMagnitude > 1e-4f) tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-9f * dt)); return false;
        }
        float turn = Mathf.Abs(Mathf.DeltaAngle(gYaw, yaw)) / 180f, T = take + 0.45f * turn;
        if (!rising) { if (U < 1f) U = Mathf.Min(1f, U + dt / T); else if (kind == LuminarSeat.Bed) V = Mathf.Min(1f, V + dt / 1.7f); }
        else if (V > 0f) V = Mathf.Max(0f, V - dt / 1.35f); else { U -= dt / (T * 0.9f); if (U <= 0f) { U = 0f; tr.SetPositionAndRotation(G, Y(gYaw)); return true; } }
        float m = Ss(0f, 1f, U), v = Ss(0f, 1f, V); Vector3 at = Vector3.Lerp(G, Ground(seat), m); float y = Mathf.LerpAngle(gYaw, yaw, Turned); if (v > 0f) { at = Vector3.Lerp(at, bedRoot, v); y = Mathf.LerpAngle(yaw, bedYaw, v); }
        tr.SetPositionAndRotation(at, Y(y)); return false;
    }
    Vector3 wasL = new Vector3(float.NaN, 0f, 0f), wasR = new Vector3(float.NaN, 0f, 0f);
    float Turned => Ss(0f, 0.62f, U);
    public Vector3 StandAt => G;

    // ---------- how he sits ----------
    int mood; float next; readonly float[] now = new float[20], aim = new float[20]; float footSide;
    // lean, side, twist, head down, head turn; each foot: out, forward, heel up; each hand: out, up (from the seat), forward, along his thigh (1) or not (0)
    enum N { Lean, Side, Twist, HeadX, HeadY, LX, LZ, LH, RX, RZ, RH, HLx, HLy, HLz, HLt, HRx, HRy, HRz, HRt, Knee }
    void Aim(N n, float v) => aim[(int)n] = v; float Now(N n) => now[(int)n];
    void Hands(float lx, float ly, float lz, float lt, float rx, float ry, float rz, float rt) { Aim(N.HLx, lx); Aim(N.HLy, ly); Aim(N.HLz, lz); Aim(N.HLt, lt); Aim(N.HRx, rx); Aim(N.HRy, ry); Aim(N.HRz, rz); Aim(N.HRt, rt); }
    void Feet(float lx, float lz, float lh, float rx, float rz, float rh) { Aim(N.LX, lx); Aim(N.LZ, lz); Aim(N.LH, lh); Aim(N.RX, rx); Aim(N.RZ, rz); Aim(N.RH, rh); }
    void Take(bool atOnce)
    {
        bool stool = kind == LuminarSeat.Stool; float ty = float.IsNaN(table) ? 0f : table - seat.y + 0.035f; Aim(N.Knee, 0f);
        if (kind == LuminarSeat.Bed) { Aim(N.Lean, 4f); Aim(N.Twist, 0f); Aim(N.Side, 0f); Aim(N.HeadX, 5f); Feet(0.13f, 0.38f, 0f, 0.13f, 0.34f, 0f); Hands(0.17f, 0f, 0.62f, 1f, 0.17f, 0f, 0.62f, 1f); Aim(N.Knee, mood == 1 || mood == 3 ? 1f : 0f); }
        else if (ty > 0.15f && ty < 0.5f && mood != 2) { Aim(N.Lean, mood == 1 ? 17f : 11f); Aim(N.Twist, mood == 3 ? 9f : 0f); Aim(N.Side, mood == 3 ? 3f : 0f); Aim(N.HeadX, 5f); Feet(0.13f, 0.36f, 0f, 0.15f, mood == 3 ? 0.16f : 0.40f, mood == 3 ? 1f : 0f); if (mood == 3) Hands(0.10f, ty, 0.42f, 0f, 0.17f, 0f, 0.60f, 1f); else Hands(0.13f, ty, 0.42f, 0f, mood == 1 ? 0.06f : 0.15f, ty, mood == 1 ? 0.36f : 0.44f, 0f); }
        else if (mood == 1) { Aim(N.Lean, 29f); Aim(N.Twist, 0f); Aim(N.Side, 0f); Aim(N.HeadX, 10f); Feet(0.17f, 0.36f, 0f, 0.17f, 0.31f, 0f); Hands(0.045f, 0.15f, 0.50f, 0f, 0.045f, 0.13f, 0.49f, 0f); }                          // elbows on his knees, his hands together
        else if (mood == 2) { Aim(N.Lean, HasBack ? -9f : -3f); Aim(N.Twist, 0f); Aim(N.Side, 1f); Aim(N.HeadX, 3f); Feet(0.12f, 0.62f, 0f, 0.15f, 0.38f, 0f); if (kind == LuminarSeat.Armchair) Hands(0.385f, 0.19f, 0.27f, 0f, 0.385f, 0.19f, 0.24f, 0f); else Hands(0.05f, 0.20f, 0.16f, 0f, 0.05f, 0.17f, 0.17f, 0f); }   // back at his ease, one leg out
        else if (mood == 3) { Aim(N.Lean, 6f); Aim(N.Twist, 13f); Aim(N.Side, 3f); Aim(N.HeadX, 4f); Feet(0.12f, 0.17f, 1f, 0.16f, 0.45f, 0f); Hands(0.16f, 0f, 0.50f, 1f, 0.18f, 0f, 0.78f, 1f); }                                                // turned a little, a heel drawn back
        else { Aim(N.Lean, HasBack ? 1f : 4f); Aim(N.Twist, 0f); Aim(N.Side, 0f); Aim(N.HeadX, 4f); Feet(0.13f, 0.41f, 0f, 0.14f, 0.35f, 0f); if (kind == LuminarSeat.Armchair) Hands(0.385f, 0.19f, 0.25f, 0f, 0.17f, 0f, 0.64f, 1f); else Hands(0.17f, 0f, 0.64f, 1f, 0.17f, 0f, 0.70f, 1f); }
        if (stool) { Aim(N.LZ, 0.27f); Aim(N.RZ, mood == 3 ? 0.40f : 0.24f); Aim(N.LH, 0f); Aim(N.RH, 0f); } if (rig != null && rig.elder) aim[(int)N.Lean] += 9f; if (atOnce) aim.CopyTo(now, 0);
    }

    public void Pose(float dt, float t)
    {
        float S = Mathf.Max(0.1f, rig.transform.lossyScale.y); bool still = knight == null || Settled; if (still) { next -= dt; if (next < 0f) { next = 7f + Random.value * 8f; mood = (mood + 1 + Random.Range(0, 3)) % 4; Take(false); } }
        float k = 1f - Mathf.Exp(-2.6f * dt); for (int i = 0; i < now.Length; i++) now[i] = Mathf.Lerp(now[i], aim[i], k);
        float br = Mathf.Sin(t * 1.5f + seed), look = Ss(0.8f, 1f, U) * (17f * Mathf.Sin(t * 0.31f + seed) * Mathf.Sin(t * 0.17f + seed * 2f) + 5f * Mathf.Sin(t * 0.53f + seed));
        float yN = Mathf.LerpAngle(gYaw, yaw, Turned); Quaternion fr = Y(yN), sat = Y(yaw); float on = Ss(0.45f, 1f, U), bow = Mathf.Sin(Mathf.PI * Ss(0.08f, 1f, U)) * (rising ? 37f : 31f);

        // his hips: back and down onto it, his chest going forward to balance them
        Vector3 up = Vector3.up, p0 = G + up * (rig.HipsRest.y * S), p1 = edgeSeat + up * (0.105f * S) + sat * new Vector3(0f, 0f, HasBack ? 0.03f + 0.006f * Mathf.Max(0f, -Now(N.Lean)) : -0.02f); float far = Flat(p1 - p0).magnitude, hz = far > 0.5f || over ? Ss(0.08f, 0.9f, U) : Ss(0.12f, 0.95f, U), hy = Ss(0.10f, 1f, U);
        Vector3 hip = new Vector3(Mathf.Lerp(p0.x, p1.x, hz), Mathf.Lerp(p0.y, p1.y, over ? Ss(0.45f, 1f, U) : hy), Mathf.Lerp(p0.z, p1.z, hz)); float lean = Now(N.Lean) * on; Quaternion hipQ = fr * Quaternion.Euler(bow * 0.55f + lean * 0.35f - 5f * on, 0f, -Now(N.Side) * 0.5f * on);
        float bend = bow * 0.55f + lean * 0.65f + 6f * on + 0.9f * br, tw = Now(N.Twist) * on;

        // lying down: a quarter turn on the bed with his legs coming up, then back
        float a1 = Ss(0f, 0.56f, V), a2 = Ss(0.48f, 1f, V); Vector3 bedHip = bedRoot + Y(bedYaw) * Vector3.forward * 0.92f; if (V > 0f)
        {
            Quaternion mid = Y(bedYaw + 180f) * Quaternion.Euler(-34f, 0f, 0f), flat = Y(bedYaw + 180f) * Quaternion.Euler(-90f, 0f, 0f); hip = Vector3.Lerp(Vector3.Lerp(hip, bedHip + up * (0.12f * S), a1), bedHip + up * (0.135f * S), a2); hipQ = Quaternion.Slerp(Quaternion.Slerp(hipQ, mid, a1), flat, a2);
            bend = Mathf.Lerp(Mathf.Lerp(bend, 20f, a1), 3f + 1.2f * br, a2); tw *= 1f - a1;
        }
        rig.hips.SetPositionAndRotation(hip, hipQ); rig.spine.localRotation = Quaternion.Euler(bend * 0.55f, tw * 0.5f, 0f); rig.chest.localRotation = Quaternion.Euler(bend * 0.45f, tw * 0.5f, Now(N.Side) * 0.4f * on);
        float hx = Mathf.Lerp(Now(N.HeadX) * on - (bow * 0.75f + lean * 0.8f), 9f, a2), hyaw = look * (1f - 0.35f * a2) - tw * 0.4f; if (rig.neck != null) rig.neck.localRotation = Quaternion.Euler(hx * 0.4f + 8f * a2, hyaw * 0.35f, 0f); rig.head.localRotation = Quaternion.Euler(hx * 0.6f, hyaw * 0.65f, 0f);

        // his legs: each foot stays where it is, or steps to where it's going
        float drop = -(rig.thighL.localPosition.y + rig.shinL.localPosition.y + rig.footL.localPosition.y) - 0f, sole = (rig.HipsRest.y - drop) * S; Leg(-1f, rig.thighL, rig.shinL, rig.footL, Now(N.LX), Now(N.LZ), Now(N.LH), 0.02f, 0.50f); Leg(1f, rig.thighR, rig.shinR, rig.footR, Now(N.RX), Now(N.RZ), Now(N.RH), 0.24f, 0.74f);
        void Leg(float sd, Transform th, Transform sh, Transform ft, float x, float z, float heel, float w0, float w1)
        {
            float high = seat.y - floor, step = Ss(w0, w1, U); Vector3 a = G + fr * new Vector3(sd * 0.105f * S, 0f, 0f), b = Ground(edgeSeat) + sat * new Vector3(sd * x * S, 0f, z * S); if (kind == LuminarSeat.Stool && high > 0.54f) b.y += 0.17f * on; b.y += 0.075f * S * heel * on;
            if (U < 0.3f && !rising) { ref Vector3 was = ref (sd < 0f ? ref wasL : ref wasR); if (float.IsNaN(was.x)) was = ft.position - up * sole; a = Vector3.Lerp(was, a, Ss(0f, 0.22f, U)); }   // from wherever his last step left it
            float go = Flat(b - a).magnitude, hop = Mathf.Sin(Mathf.PI * step) * (over ? high + 0.10f : Mathf.Clamp(go * 0.35f, 0f, 0.09f)); Vector3 to = Vector3.Lerp(a, b, step) + up * (sole + hop); if (over) to += (hip - to) * (0.25f * Mathf.Sin(Mathf.PI * step));
            th.localRotation = sh.localRotation = Quaternion.identity; LuminarRig.Reach(th, sh, ft, to, fr * new Vector3(sd * (0.10f + 0.55f * Mathf.Max(0f, x - 0.13f)), 0.25f, 1f)); ft.rotation = fr * Quaternion.Euler(34f * heel * on, sd * 9f, 0f);
            if (V <= 0f) return; float lift = Mathf.Sin(Mathf.PI * Ss(sd < 0f ? 0f : 0.08f, sd < 0f ? 0.50f : 0.58f, V)), knee = sd > 0f ? Now(N.Knee) * a2 : 0f; Quaternion tm = Quaternion.Euler(-57f - 16f * lift, 0f, sd * 4f), sm = Quaternion.Euler(14f + 34f * lift, 0f, 0f), tl = Quaternion.Euler(-3f - 36f * knee, 0f, sd * (4f - 2f * knee)), sl = Quaternion.Euler(5f + 64f * knee, 0f, 0f);
            th.localRotation = Quaternion.Slerp(Quaternion.Slerp(th.localRotation, tm, a1), tl, a2); sh.localRotation = Quaternion.Slerp(Quaternion.Slerp(sh.localRotation, sm, a1), sl, a2); ft.localRotation = Quaternion.Slerp(ft.localRotation, Quaternion.Euler(24f - 6f * knee, sd * 10f, 0f), a1);
        }

        // his arms: hanging as he goes down, then to his thighs, his knees, the table or the arms of the chair; back to prop him as he lies down; then one on his chest
        bool full = knight != null && knight.Mug != null && knight.Mug.InHand; Arm(-1f, rig.armL, rig.foreL, rig.handL, rig.thighL, rig.shinL, Now(N.HLx), Now(N.HLy), Now(N.HLz), Now(N.HLt)); if (!full) Arm(1f, rig.armR, rig.foreR, rig.handR, rig.thighR, rig.shinR, Now(N.HRx), Now(N.HRy), Now(N.HRz), Now(N.HRt));
        void Arm(float sd, Transform ar, Transform fo, Transform ha, Transform th, Transform sh, float x, float y, float z, float thigh)
        {
            float prop = a1 * (1f - a2); ar.localRotation = Quaternion.Euler(3f - bow * 0.5f - 12f * on * (1f - a1) + 52f * prop + 9f * a2, 0f, sd * (4f + 14f * prop + 9f * a2)); fo.localRotation = Quaternion.Euler(Mathf.Lerp(-9f - 16f * on, -3f, a2), 0f, 0f); ha.localRotation = Quaternion.identity;
            float w = Ss(0.38f, 0.95f, U) * (1f - Ss(0f, 0.30f, V)); Vector3 rest9 = sat * Vector3.forward, to; Vector3 along, palm = Vector3.down;
            Vector3 hip9 = th.position, knee9 = sh.position; Vector3 bone = (knee9 - hip9).normalized; Vector3 top = Vector3.Lerp(hip9, knee9, Mathf.Clamp01(z)) + up * (0.098f * S) - sat * Vector3.right * (sd * 0.012f), free = edgeSeat + sat * new Vector3(sd * x * S, y * S, z * S); if (!float.IsNaN(table) && y > 0.15f && thigh < 0.5f) free.y = edgeSeat.y + y;
            to = Vector3.Lerp(free, top, thigh); along = Vector3.Lerp((rest9 - sat * Vector3.right * (sd * (x < 0.1f ? 0.9f : 0.25f)) + Vector3.down * 0.06f).normalized, (bone - sat * Vector3.right * (sd * 0.22f)).normalized, thigh).normalized; Vector3 pole = sat * new Vector3(sd * 0.75f, -0.45f, -0.6f);
            if (V > 0f && sd < 0f) { float b9 = Ss(0.62f, 1f, V); if (b9 > 0f) { Vector3 body = rig.chest.rotation * Vector3.forward, r9 = rig.chest.rotation * Vector3.right; w = b9; to = Vector3.Lerp(rig.hips.position, rig.chest.position, 0.72f) + body * ((0.185f + 0.004f * br) * S) + r9 * (0.02f * S); along = (r9 * 0.9f + rig.chest.rotation * Vector3.up * 0.35f).normalized; palm = -body; pole = r9 * -1f - body * 0.25f; } }
            if (w <= 0f) return; to = Vector3.Lerp(ha.position, to, w); Quaternion was = ha.rotation; Vector3 wrist = to - along * (0.075f * S * w); LuminarRig.Reach(ar, fo, ha, wrist, pole);
            fo.rotation = fo.rotation * Quaternion.Euler(0f, -sd * 38f * w, 0f); Vector3 Yd = -along, Xd = palm * -sd; Xd = (Xd - Yd * Vector3.Dot(Xd, Yd)).normalized; ha.rotation = Quaternion.Slerp(ha.rotation, Quaternion.LookRotation(Vector3.Cross(Xd, Yd), Yd), w);
        }
    }

    // where his shield waits for him: on the floor before the seat, leaning back on it, clear of his feet. False: there's no room (a table), so it's out of sight
    public bool Lean(float tall, out Vector3 at, out Quaternion turn)
    {
        float side = kind == LuminarSeat.Bed ? footSide : -1f; Quaternion f = Y(yaw); at = Ground(edgeSeat) + f * new Vector3(side * (kind == LuminarSeat.Armchair ? 0.62f : 0.52f), tall * 0.97f, kind == LuminarSeat.Bed ? 0.30f : kind == LuminarSeat.Armchair ? 0.46f : 0.34f); turn = f * Quaternion.Euler(-13f, 0f, 0f); return front;
    }
    public float Aside => Mathf.Clamp01(Ss(0.05f, 0.5f, U));     // how far his shield has gone from his back to where it leans
}
