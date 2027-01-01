using System.Collections.Generic;
using UnityEngine;
using P = LuminarShipParts;

// How he fishes: the cast, the wait, the strike, the fight and the catch: the phone's angler.js, line for line. Change one, change the other. Nothing here decides anything about the fish (that's LuminarShipParts.Line);
// it only moves him. Each part of him is on its own spring, so the big parts lead and the small ones follow after. His feet stay where they're put, his weight moves over them, both hands stay on the rod, and the rod
// bends to what's on the line.
//   The sums are in the phone's own space (x his left, y up, z ahead of him; degrees), turned over into Unity's (x his right) as they're laid on his rig's joints. LuminarShip.Fishing tells him what's happening.
[DefaultExecutionOrder(68)]   // his hands close after everything else has had them
public sealed class LuminarAngler : MonoBehaviour
{
    public const float Long = 2.9f, Butt = 0.36f, Wind = 0.56f; const float R = Mathf.Deg2Rad;
    sealed class Spr { public float x, v; public bool on; public void To(float to, float w, float z, float dt) { if (!on) { on = true; x = to; } v += ((to - x) * w * w - 2f * z * w * v) * dt; x += v * dt; } }   // w: how quick; z: how much it's damped (under 1 it goes past and comes back)
    Spr hx, hy, hz, lean, twist, side, hp, hd, gx, gy, gz, el, az, cr, fr, fl, sh, bx, by, turn;
    public string Phase { get; private set; } = "idle"; public float Turn => turn != null ? turn.x : 0f; float t, T, pump, crank, twitch = 5f, hit, prevEl, prevAz, elV, azV, len9 = 99f, ste = 0.016f; Vector3 look = new Vector3(0, 0, 3), bobAt, bobV, from; Vector2 shift = new Vector2(0, 3); bool hasBob, caught; float fishLong, high;
    LuminarRig rig; Transform me, rod, reel; Mesh mesh; Vector3[] rest, now; Transform held; readonly Vector3[] foot = new Vector3[2], palm = new Vector3[2], off = new Vector3[2]; readonly string[] last = new string[2]; readonly float[] fist = { 1f, 1f };
    static Vector3 V(float x, float y, float z) => new Vector3(-x, y, z);
    static Quaternion Ax(float a, int k) { float s = Mathf.Sin(a / 2f), c = Mathf.Cos(a / 2f); return new Quaternion(k == 0 ? s : 0f, k == 1 ? s : 0f, k == 2 ? s : 0f, c); } static Quaternion U(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w); static Quaternion Deg(float x, float y, float z) => U(Ax(x * R, 0) * Ax(y * R, 1) * Ax(z * R, 2));
    static float Ss(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

    public void Begin(LuminarRig r)
    {
        rig = r; me = r.transform; hx = new Spr(); hy = new Spr(); hz = new Spr(); lean = new Spr(); twist = new Spr(); side = new Spr(); hp = new Spr(); hd = new Spr(); gx = new Spr(); gy = new Spr(); gz = new Spr(); el = new Spr(); az = new Spr(); cr = new Spr(); fr = new Spr(); fl = new Spr(); sh = new Spr(); bx = new Spr(); by = new Spr(); turn = new Spr();
        Phase = "idle"; t = pump = prevEl = prevAz = elV = azV = 0f; hasBob = caught = false; len9 = 99f; last[0] = last[1] = null; off[0] = off[1] = Vector3.zero; Move(0.008f, null, false); if (rod == null) Rod(); rod.gameObject.SetActive(true); rod.localScale = me.lossyScale;
        high = rig.HipsRest.y - 0.854f; foot[0] = rig.HipsRest + rig.thighL.localPosition + rig.shinL.localPosition + rig.footL.localPosition; foot[1] = rig.HipsRest + rig.thighR.localPosition + rig.shinR.localPosition + rig.footR.localPosition; rig.after -= Lay; rig.after += Lay; enabled = true;
    }
    public void End() { if (rig != null) { rig.after -= Lay; rig.hips.localPosition = rig.HipsRest; } rig = null; if (rod != null) rod.gameObject.SetActive(false); Drop(); enabled = false; }
    void OnDestroy() { if (mesh != null) Destroy(mesh); if (rod != null) Destroy(rod.gameObject); }
    void Rod()
    {
        var s = new LuminarHuntArt.Shape(); const int wood = 0x7a5230, ring = 0xd8b04a; for (int i = 0; i < 18; i++) { float a = i / 18f * Long, b = (i + 1) / 18f * Long; s.Rod(i % 6 == 5 ? ring : wood, new Vector3(0, 0, (a + b) / 2f), Mathf.Lerp(0.024f, 0.006f, i / 18f), Mathf.Lerp(0.024f, 0.006f, (i + 1) / 18f), b - a, new Vector3(90, 0, 0), 7); }
        s.Rod(0xc8a060, new Vector3(0, 0, (0.34f - Butt) / 2f), 0.030f, 0.030f, 0.34f + Butt, new Vector3(90, 0, 0), 9).Ball(0x6a4426, new Vector3(0, 0, -Butt), Vector3.one * 0.042f, default, 0f, 8, 6).Rod(0x8a6a3a, new Vector3(0, -0.055f, 0.18f), 0.016f, 0.016f, 0.07f);
        mesh = s.Mesh("His rod"); mesh.MarkDynamic(); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 8f); rest = mesh.vertices; now = (Vector3[])rest.Clone(); rod = LuminarHuntArt.Put("His rod", null, mesh).transform;
        // the winder under it, and its handle on his left
        reel = LuminarHuntArt.Put("The winder", rod, LuminarHuntArt.Keep("The winder", () => new LuminarHuntArt.Shape().Rod(0xd8c79a, Vector3.zero, 0.062f, 0.062f, 0.07f, new Vector3(0, 0, 90), 14).Rod(0x8a5a30, new Vector3(0.041f, 0, 0), 0.078f, 0.078f, 0.012f, new Vector3(0, 0, 90), 14).Rod(0x8a5a30, new Vector3(-0.041f, 0, 0), 0.078f, 0.078f, 0.012f, new Vector3(0, 0, 90), 14).Rod(0xb98a3a, new Vector3(-0.05f, 0.035f, 0), 0.010f, 0.010f, 0.07f).Rod(0x6a4426, new Vector3(-0.09f, 0.07f, 0), 0.014f, 0.014f, 0.08f, new Vector3(0, 0, 90)))).transform; reel.localPosition = new Vector3(0, -0.10f, 0.18f);
    }

    public void Lost() { Phase = "lost"; t = 0f; }
    public void Landed(Vector3 at, Mesh fish, Material paint, float length) { Phase = "hold"; t = 0f; from = at; hasBob = false; caught = true; fishLong = length; Drop(); held = LuminarHuntArt.Put("The catch", null, fish, paint).transform; held.localScale = Vector3.one * length; held.position = at; }
    public void Keep() { caught = false; Drop(); } void Drop() { if (held != null) Destroy(held.gameObject); held = null; }

    // one moment of it. line: the line in the water or nothing; cast: how far the throw has gone (under 1 it's still in the air); hold: the button's down
    public void Step(float dt, P.Line line, float cast, bool hold)
    {
        T = Time.time; ste = dt; t += dt; string n9 = caught ? "hold" : line != null ? cast < 1f && line.ph == P.Ph.Wait ? "cast" : line.ph == P.Ph.Wait ? "wait" : line.ph == P.Ph.Bite ? "bite" : "reel" : Phase == "lost" && t < 2f ? "lost" : "idle"; if (n9 == "reel" && Phase != "reel") hit = 0.42f; if (n9 != Phase) { Phase = n9; t = 0f; } hit = Mathf.Max(0f, hit - dt);
        int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120f)); for (int i = 0; i < n; i++) Move(dt / n, line, hold);
    }
    static float Sin(float a) => Mathf.Sin(a); static float Rnd => Random.value;
    void Move(float dt, P.Line line, bool hold)
    {
        // small things that are never quite still
        float br = Sin(T * 1.5f), slow = 0.5f * Sin(T * 0.43f) + 0.5f * Sin(T * 0.29f + 1.3f), W = 6f, Z = 0.85f, wr = 9f, zr = 0.62f, p = line != null ? (float)line.pull : 0f, sd = 0f, below = 0f; bool run = line != null && line.run > 0, nib = line != null && line.nib > 0; double lt = line != null ? line.t : 0;
        float oLean = 2f, oTwist = 0f, oSide = 0f, oHx = 0f, oHy = -0.03f, oHz = 0f, oEl = 40f, oAz = 0f, oGx = -0.10f, oGy = 1.04f, oGz = 0.34f, oHp = 4f, oHd = 0f, oFr = -0.15f, oFl = 0.13f, oCr = 0f, oSh = 0f;
        shift.y -= dt; if (shift.y < 0f) { shift.y = 3.5f + Rnd * 5f; shift.x = (Rnd < 0.5f ? -1f : 1f) * (0.03f + Rnd * 0.03f); } look.z -= dt; if (look.z < 0f) { bool away = look.x == 0f; look.z = away ? 1.2f + Rnd * 1.6f : 3f + Rnd * 5f; look.x = away ? (Rnd * 2f - 1f) * 48f : 0f; look.y = away ? -4f : 0f; }
        if (line != null && hasBob) { Vector3 v = me.InverseTransformPoint(bobAt); sd = Mathf.Clamp(Mathf.Atan2(-v.x, Mathf.Max(0.8f, v.z)) / R, -60f, 60f); below = Mathf.Clamp(Mathf.Atan2(1.6f + high - v.y, Mathf.Max(1f, v.z)) / R, 0f, 40f); }
        if (Phase == "idle") { oEl = 60f + 2f * slow; oGx = -0.15f; oGy = 0.99f; oGz = 0.31f; oHx = shift.x; oSide = -shift.x * 60f; oHd = look.x; oHp = 2f + look.y; oTwist = look.x * 0.16f; oLean = 1f; W = 3.2f; wr = 6f; }
        else if (Phase == "cast")
        {
            if (t < 0.38f) { float a = Ss(0f, 0.3f, t); oEl = 128f; oGx = -0.21f; oGy = 1.42f; oGz = 0.08f; oTwist = -42f; oLean = -16f; oSide = 9f; oHz = -0.14f; oHy = -0.09f; oHd = 30f; oHp = -2f; oFr = -0.24f; W = 11f; wr = 12f + 3f * a; zr = 0.85f; }
            else if (t < 0.66f) { oEl = 20f; oGx = -0.03f; oGy = 1.24f; oGz = 0.52f; oTwist = 24f; oLean = 23f; oHz = 0.15f; oHy = -0.05f; oHd = -8f; oHp = -8f; oFr = -0.22f; W = 15f; wr = 21f; zr = 0.70f; }
            else { oEl = 27f; oGy = 1.15f; oGz = 0.45f; oTwist = 9f; oLean = 9f; oHz = 0.09f; oHp = -4f; oFr = -0.19f; W = 6f; wr = 8f; }
        }
        else if (Phase == "wait")
        {
            twitch -= dt; if (twitch < -0.30f) twitch = 3.5f + Rnd * 5f; float tw = twitch < 0f ? Sin(-twitch / 0.30f * Mathf.PI) : 0f, ni = nib ? 1f : 0f; bool near = lt < 2.4;
            oEl = 36f + 2.5f * slow + 11f * tw - 9f * ni; oAz = sd * 0.5f + 3f * Sin(T * 0.37f); oGy = 1.03f + 0.03f * tw; oGz = 0.35f + 0.04f * ni; oHx = shift.x; oSide = -shift.x * 60f; oHd = sd * 0.7f + (near ? 0f : look.x * 0.8f); oHp = near ? below * 0.6f : 5f + look.y; oLean = near ? 8f : 3f; oHy = near ? -0.07f : -0.03f; oTwist = sd * 0.12f + 2f * slow; W = nib || near ? 6f : 3.2f; wr = nib ? 16f : tw != 0f ? 13f : 6f;
        }
        else if (Phase == "bite") { oEl = 13f + 5f * Sin(T * 21f); oAz = sd * 0.8f; oGy = 1.0f; oGz = 0.47f; oLean = 15f; oHz = 0.08f; oHy = -0.11f; oHp = below * 0.6f; oHd = sd * 0.8f; W = 12f; wr = 17f; }
        else if (Phase == "reel")
        {
            if (hit > 0f) { oEl = 86f; oAz = sd * 0.3f; oGx = -0.10f; oGy = 1.24f; oGz = 0.20f; oLean = -21f; oHz = -0.16f; oHy = -0.10f; oTwist = -10f; oHp = 10f; oFr = -0.34f; W = 14f; wr = 17f; }
            else
            {
                // he draws the rod up, then winds in what that gave him as he lets it down
                pump += dt * (hold && !run ? 2f * Mathf.PI * 0.52f : 0f); float up = 0.5f - 0.5f * Mathf.Cos(pump), fall = Mathf.Max(0f, -Sin(pump)), jig = Sin(T * 19f) * 0.6f + Sin(T * 31f) * 0.4f;
                oCr = hold ? 1f : 0f; oAz = sd * 0.75f; oTwist = sd * 0.45f + (hold ? 3.5f * Sin(crank) : 0f); oSide = sd * 0.22f + (hold ? 1.5f * Mathf.Cos(crank) : 0f); oHx = sd * -0.0016f; oHd = sd * 0.55f; oHp = 3f + below * 0.45f; oFr = -0.32f; oFl = 0.17f; oSh = run ? 1f : 0f;
                if (run && !hold) { oEl = 24f + 5f * jig; oGy = 1.05f; oGz = 0.47f; oLean = 9f + 1.5f * jig; oHz = 0.05f; oHy = -0.15f; W = 9f; wr = 15f; }
                else if (run) { oEl = 38f + 6f * jig - 14f * p; oGy = 1.06f; oGz = 0.38f; oLean = -14f - 12f * p + 2f * jig; oHz = -0.12f - 0.08f * p; oHy = -0.16f; W = 9f; wr = 15f; }
                else if (hold) { oEl = 40f + 30f * up - 8f * p; oGy = 1.03f + 0.09f * up; oGz = 0.37f - 0.12f * up; oLean = -4f - 13f * up - 10f * p; oHz = -0.03f - 0.08f * up - 0.07f * p; oHy = -0.10f - 0.05f * up; W = 7f; wr = 9f; crank += dt * (5.5f + 8f * fall) * (1f - 0.45f * p); }
                else { oEl = 44f + 3f * slow; oGz = 0.36f; oLean = -2f - 5f * p; oHz = -0.03f; oHy = -0.09f; W = 5f; wr = 8f; }
                if (run && !hold) crank -= dt * 26f;
            }
        }
        else if (Phase == "lost")
        {
            if (t < 0.42f) { oEl = 98f; oGy = 1.18f; oGz = 0.24f; oLean = -24f; oHz = -0.17f; oHy = -0.09f; oHp = -4f; oFr = -0.40f; W = 13f; wr = 15f; zr = 0.45f; }
            else { oEl = 14f; oGy = 0.93f; oGz = 0.36f; oLean = 13f; oHp = 22f; oHy = -0.05f; oHd = t > 0.9f && t < 1.7f ? 17f * Sin((t - 0.9f) * 11f) : 0f; oFr = -0.20f; W = 5f; wr = 6f; }
        }
        else if (Phase == "hold") { float up9 = Ss(0.35f, 1f, t); oLean = Mathf.Lerp(12f, -6f, up9) + br; oHy = Mathf.Lerp(-0.12f, -0.02f, up9); oHp = Mathf.Lerp(16f, 6f, up9); oHd = 8f * Sin(T * 0.9f) * up9; oHx = 0.03f * Sin(T * 1.1f) * up9; oSide = -1.5f * Sin(T * 1.1f) * up9; oEl = 60f; W = 8f; }
        oLean += 0.9f * br; oGy += 0.006f * br;
        hx.To(oHx, W * 0.8f, Z, dt); hy.To(oHy, W, Z, dt); hz.To(oHz, W, Z, dt); lean.To(oLean, W * 0.95f, 0.75f, dt); twist.To(oTwist, W * 0.9f, 0.75f, dt); side.To(oSide, W * 0.8f, Z, dt); hp.To(oHp, 6f, 0.8f, dt); hd.To(oHd, 5.5f, 0.85f, dt);
        gx.To(oGx, wr, 0.8f, dt); gy.To(oGy, wr, 0.8f, dt); gz.To(oGz, wr, 0.8f, dt); el.To(oEl, wr, zr, dt); az.To(oAz, wr * 0.6f, 0.8f, dt); cr.To(oCr, 11f, 1f, dt); fr.To(oFr, 9f, 1f, dt); fl.To(oFl, 9f, 1f, dt); sh.To(oSh, 10f, 1f, dt);
        // the rod: it lags behind his hands, and gives to the pull of the line
        if (prevEl == 0f) { prevEl = el.x; prevAz = az.x; } elV = (el.x - prevEl) / dt; azV = (az.x - prevAz) / dt; prevEl = el.x; prevAz = az.x;
        float ten = Phase == "reel" ? 0.16f + 0.62f * p + (run ? 0.12f + 0.05f * Sin(T * 27f) : 0f) : Phase == "bite" ? 0.30f + 0.08f * Sin(T * 21f) : Phase == "wait" ? nib ? 0.20f : 0.03f : 0.035f, dx = 0f, dy = -1f;
        if (line != null && hasBob && Phase != "cast" && rod != null) { Vector3 v = rod.InverseTransformPoint(bobAt); float l = Mathf.Sqrt(v.x * v.x + v.y * v.y); if (l < 1e-5f) l = 1f; dx = -v.x / l; dy = v.y / l; }
        bx.To(dx * ten + Mathf.Clamp(azV * -0.0011f, -0.3f, 0.3f), 27f, 0.24f, dt); by.To(dy * ten + Mathf.Clamp(elV * -0.0011f, -0.45f, 0.45f), 27f, 0.24f, dt); turn.To(Phase == "hold" ? 2.6f : 0f, 6.5f, 0.9f, dt);
    }
    // where along the rod a point goes when it's bent (in the rod's own space, Unity's way round)
    Vector3 Bent(Vector3 v) { float u = Mathf.Clamp01((v.z - 0.35f) / (Long - 0.35f)), k = u * u * (Long - 0.35f), ox = -bx.x * k, oy = by.x * k; return new Vector3(v.x + ox, v.y + oy, v.z - (ox * ox + oy * oy) * 0.42f / (Long - 0.35f) / Mathf.Max(0.35f, u)); }

    // once his rig has posed him: his trunk, his weight, his feet, the rod, his hands
    void Lay()
    {
        if (rig == null || rig.hips == null || rig.handL == null || rig.handR == null) return; float l = lean.x, w = twist.x, s = side.x, dt = ste;
        rig.hips.localPosition = rig.HipsRest + V(hx.x, hy.x, hz.x); rig.hips.localRotation = Deg(l * 0.24f, w * 0.28f, s * 0.35f); rig.spine.localRotation = Deg(l * 0.42f, w * 0.34f, -s * 0.55f); rig.chest.localRotation = Deg(l * 0.34f, w * 0.38f, -s * 0.30f); if (rig.neck != null) rig.neck.localRotation = Quaternion.identity; rig.head.localRotation = Deg(hp.x - l * 0.75f, hd.x - w * 0.8f, 0f);
        for (int i = 0; i < 2; i++)
        {
            bool left = i == 0; float sg = left ? 1f : -1f; var f = left ? fl : fr; float lift = Mathf.Clamp(Mathf.Abs(f.v) * 0.10f, 0f, 0.10f); Vector3 at = me.TransformPoint(new Vector3(foot[i].x - sg * 0.055f, foot[i].y + lift, foot[i].z + f.x)); Transform th = left ? rig.thighL : rig.thighR, ca = left ? rig.shinL : rig.shinR, ft = left ? rig.footL : rig.footR;
            LuminarRig.Reach(th, ca, ft, at, me.TransformDirection(V(sg * 0.28f, 0.05f, 1f))); ft.rotation = me.rotation * U(Ax(lift * 3f, 0) * Ax(sg * (left ? 0.14f : 0.42f), 1));
        }
        if (caught) { rod.gameObject.SetActive(false); Show(); return; }
        // the rod in his right hand
        if (!rod.gameObject.activeSelf) rod.gameObject.SetActive(true); rod.SetPositionAndRotation(me.TransformPoint(V(gx.x, gy.x + high, gz.x)), me.rotation * U(Ax(az.x * R, 1) * Ax(-el.x * R, 0))); for (int i = 0; i < rest.Length; i++) now[i] = rest[i].z <= 0.35f ? rest[i] : Bent(rest[i]); mesh.vertices = now; reel.localRotation = Quaternion.AngleAxis(crank * Mathf.Rad2Deg, Vector3.right);
        // his left hand must come to it too. Where his arm won't stretch that far, the hand goes lower on the grip, and he draws the rod in to him
        Vector3 dir = rod.forward, lf = -rod.right; float k = Mathf.Clamp01(cr.x), low = 0.36f, arm = (rig.foreL.localPosition.magnitude + rig.handL.localPosition.magnitude + 0.035f) * me.lossyScale.x; Vector3 sho = rig.armL.position; Vector3 Goal() => Vector3.Lerp(rod.TransformPoint(new Vector3(0, 0, low)), reel.TransformPoint(new Vector3(-0.10f, 0.07f, 0)), k) + lf * (0.10f * Sin(k * Mathf.PI)); Vector3 far = Goal() - sho; float ex = far.magnitude - arm;
        if (ex > 0f) { low = 0.36f - Mathf.Min(0.20f, ex * 1.3f) * (1f - k); far = Goal() - sho; ex = far.magnitude - arm; if (ex > 0f) rod.position -= far.normalized * Mathf.Min(0.26f, ex); }
        float back = Mathf.Max(0f, Mathf.Cos(el.x * R + Mathf.PI)), bk = Ss(45f, 100f, el.x); Take(1, "rod", rod.position, dir, V(-0.75f, -0.8f + 0.5f * back, -0.15f), 1.1f, 1f);
        // his left: on the rod above the winder, or turning it
        Vector3 to = Goal(), d = Vector3.Lerp(dir, -lf, k * 0.8f).normalized; Take(0, "rod", to, d, V(Mathf.Lerp(0.8f, 0.2f, bk), Mathf.Lerp(-0.7f, -0.5f, bk), Mathf.Lerp(0f, 0.9f, bk)), 1.1f, Mathf.Lerp(1f, 0.9f, k) - 0.5f * Sin(k * Mathf.PI));
    }
    // a hand going from one thing to another gets there; it doesn't jump
    void Take(int i, string what, Vector3 at, Vector3 d, Vector3 pole, float bend, float close)
    {
        Vector3 p = me.InverseTransformPoint(at); if (last[i] != null && last[i] != what) off[i] = palm[i] - p; last[i] = what; off[i] *= Mathf.Exp(-11f * ste); p += off[i]; palm[i] = p; fist[i] = close; LuminarGrip.Hold(rig, i == 1, me.TransformPoint(p), d, me.TransformDirection(pole), bend);
    }
    // the catch: up out of the water to his hands, and how it lies in them
    void Show()
    {
        if (held == null) return; float k = Ss(0f, 0.62f, t), up = Ss(0.45f, 1.05f, t), half = Mathf.Min(0.34f, fishLong * 0.24f + 0.05f), flap = 0.32f * Mathf.Exp(-Mathf.Max(0f, t - 0.3f) * 0.55f) * (0.5f + 0.5f * Sin(T * 2.3f)) + 0.02f, wag = Sin(T * 17f) * flap, y = high + Mathf.Lerp(0.98f, 1.31f, up) + 0.012f * Sin(T * 1.5f), z = Mathf.Lerp(0.42f, 0.50f, up);
        Vector3 to = me.TransformPoint(new Vector3(0, y, z)); held.position = k < 1f ? Vector3.Lerp(from, to, k) + Vector3.up * (Sin(k * Mathf.PI) * 1.1f) : to; held.rotation = me.rotation * U(Ax(Mathf.PI / 2f + wag * 0.8f, 1) * Ax(Mathf.Lerp(-1.25f, 0f, k), 0) * Ax(0.5f * wag, 2));
        for (int i = 0; i < 2; i++) { float s = i == 0 ? 1f : -1f; Take(i, "fish", me.TransformPoint(V(s * half, y - 0.07f + s * wag * -0.05f + (1f - k) * 0.05f, z - 0.04f - s * wag * 0.10f)), me.TransformDirection(V(1f, 0f, 0f)), V(s, -0.8f, 0f), 0.95f, 0.35f + 0.35f * k); }
    }
    void LateUpdate() { if (rig == null) return; var b = rig.GetComponent<LuminarBody>(); if (b != null) { b.Fist(false, fist[0]); b.Fist(true, fist[1]); } }

    public Vector3 Tip => rod == null ? transform.position : rod.TransformPoint(Bent(new Vector3(0, 0, Long)));
    // the float hanging from the end of the rod, before it's thrown
    public Vector3 Hang(float dt)
    {
        Vector3 tip = Tip; if (!hasBob) { bobAt = tip + Vector3.down * 0.62f; bobV = Vector3.zero; hasBob = true; } float len = Mathf.Max(0.62f, Mathf.Min(len9 > 0f ? len9 : 99f, (bobAt - tip).magnitude) - 15f * dt); len9 = len; int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120f)); float h = dt / n;
        for (int i = 0; i < n; i++) { bobV.y -= 9.8f * h; bobV *= 1f - 1.1f * h; bobAt += bobV * h; Vector3 v = bobAt - tip; float l = v.magnitude; if (l > len) { v /= l; bobAt = tip + v * len; float o = Vector3.Dot(bobV, v); if (o > 0f) bobV -= v * o; } } return bobAt;
    }
    public void Bob(Vector3 p) { bobAt = p; bobV = Vector3.zero; hasBob = true; len9 = 0f; }
}
