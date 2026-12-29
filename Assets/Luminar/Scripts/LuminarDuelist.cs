using System.Collections.Generic;
using UnityEngine;
using R = LuminarDuelRules;

// A swordsman in the ring: how he stands, steps, cuts and guards, worked out each frame from what the rules say he's doing
// (the same poses as Web/duel/look.js). LuminarRig settles the body (Pose.Duel); then this plants the feet, holds the shield
// on its line, and carries the sword arm through the cut.
public sealed class LuminarDuelist
{
    public readonly LuminarRig rig; public Transform sword, shield; public Vector3 pos; public float yaw, back, jolt, rock; public bool fallen, landed, stop, said, puffed; public Vector3 tip, body; public string mood = "";
    public System.Action<Vector3> onStep; public System.Action onLand, onDrop;
    float size; readonly float ankle, tall; readonly Transform under; TrailRenderer trail; readonly Color tint; float length = 1f;
    Vector3 hand = new Vector3(-0.3f, 1.08f, 0.34f), dir = new Vector3(0.18f, 0.8f, 0.56f), held = new Vector3(0.12f, 1.2f, 0.46f), b = new Vector3(8, -10, 0.07f); float lunge, ft, fa, spin; Vector3 fp, fv, sv; bool tired, set;
    sealed class Foot { public Vector3 p, a; public float t = 1f; } readonly Foot[] feet = new Foot[2]; R.Man man; float dt;

    // where the hand goes and which way the blade points, as { left, up, forward } in his own frame; then lean, twist (left +) and crouch
    struct Key { public Vector3 h, d; public Key(float a, float b, float c, float x, float y, float z) { h = new Vector3(a, b, c); d = new Vector3(x, y, z); } }
    static readonly Key Rest = new Key(-0.30f, 1.08f, 0.34f, 0.18f, 0.80f, 0.56f), Salute = new Key(-0.04f, 1.30f, 0.30f, 0, 1, 0.04f), Wide = new Key(-0.72f, 1.42f, -0.05f, -0.75f, 0.6f, -0.3f), Tired = new Key(-0.34f, 0.78f, 0.28f, 0.05f, -0.62f, 0.78f), Cheer = new Key(-0.28f, 1.95f, 0.1f, 0.05f, 1, 0.05f),
        High = new Key(-0.12f, 2.0f, -0.10f, 0, 0.35f, -0.93f), Down = new Key(0, 0.75f, 0.55f, 0.05f, -0.55f, 0.83f), Turned = new Key(-0.42f, 1.42f, 0.12f, -0.2f, 0.9f, 0.3f);
    static readonly Key[] Up = { new Key(-0.56f, 0.86f, -0.28f, -0.45f, -0.25f, -0.85f), new Key(-0.66f, 1.30f, -0.06f, -0.80f, 0.22f, -0.56f), new Key(-0.26f, 1.86f, -0.04f, 0.06f, 0.50f, -0.86f) },
        At = { new Key(-0.06f, 0.92f, 0.60f, 0.10f, -0.26f, 0.96f), new Key(-0.06f, 1.26f, 0.60f, 0.12f, 0.02f, 0.99f), new Key(-0.08f, 1.52f, 0.60f, 0.06f, 0.16f, 0.98f) },
        On = { new Key(0.26f, 1.42f, 0.46f, 0.45f, 0.70f, 0.55f), new Key(0.40f, 1.22f, 0.36f, 0.93f, -0.05f, 0.36f), new Key(0.18f, 0.92f, 0.52f, 0.40f, -0.52f, 0.75f) };
    static readonly Vector3[] Shields = { new Vector3(0.12f, 0.76f, 0.44f), new Vector3(0.12f, 1.18f, 0.46f), new Vector3(0.08f, 1.58f, 0.42f) }, BUp = { new Vector3(14, -34, 0.16f), new Vector3(4, -46, 0.08f), new Vector3(-8, -20, 0.03f) }, BAt = { new Vector3(24, 22, 0.18f), new Vector3(16, 26, 0.10f), new Vector3(24, 12, 0.10f) };
    static readonly Vector3 Side = new Vector3(0.42f, 1.02f, 0.14f);

    public LuminarDuelist(LuminarRig rig, Transform under, Color tint)
    {
        this.rig = rig; this.under = under; this.tint = tint; rig.transform.SetParent(under, false); float foot = rig.transform.position.y; ankle = Mathf.Clamp(rig.footL.position.y - foot, 0.04f, 0.25f); size = Mathf.Clamp((rig.armL.position.y - foot) / 1.4257f, 0.7f, 1.4f); tall = rig.Lift;   // the poses are measured on the browser's knight
        if (rig.sword != null) rig.sword.SetActive(false); rig.pose = LuminarRig.Pose.Duel; rig.after = Limbs;
    }
    public void Arm(R.Sword s, string a, string b2, R.Crest crest)
    {
        if (sword != null) Object.Destroy(sword.gameObject); if (shield != null) Object.Destroy(shield.gameObject); sword = Sword(under, s, out length).transform; shield = Crested(under, a, b2, crest).transform;
        var g = new GameObject("Edge"); g.transform.SetParent(sword, false); g.transform.localPosition = new Vector3(0, 0, length * 0.72f); trail = g.AddComponent<TrailRenderer>(); trail.time = 0.13f; trail.startWidth = 0.5f; trail.endWidth = 0.05f; trail.minVertexDistance = 0.03f; trail.emitting = false; trail.sharedMaterial = Glow; trail.startColor = new Color(tint.r, tint.g, tint.b, 0.5f); trail.endColor = new Color(tint.r, tint.g, tint.b, 0f);
    }
    static Material glow; static Material Glow { get { if (glow == null) glow = new Material(Shader.Find("Sprites/Default")); return glow; } }
    static int Rgb(string h) { var c = LuminarCharger.Hex(h); return Mathf.RoundToInt(c.r * 255) << 16 | Mathf.RoundToInt(c.g * 255) << 8 | Mathf.RoundToInt(c.b * 255); }
    public static GameObject Sword(Transform under, R.Sword s, out float length)   // along +z from the hand
    {
        float broad = s.id == "falchion" ? 1.5f : s.id == "side" ? 0.75f : 1f, len = s.id == "side" ? 0.92f : s.id == "falchion" ? 0.80f : 0.88f; int blade = Rgb(s.blade); length = 0.09f + len + 0.08f;
        return LuminarHuntArt.Put("Duelling Sword", under, new LuminarHuntArt.Shape().Rod(Rgb(s.hilt), new Vector3(0, 0, -0.02f), 0.018f, 0.018f, 0.19f, new Vector3(90, 0, 0), 6).Ball(0xd8b24a, new Vector3(0, 0, -0.13f), Vector3.one * 0.032f, default, 0f, 8, 6).Box(s.id == "champion" ? 0xf0c040 : 0x9aa2ae, new Vector3(0, 0, 0.08f), new Vector3(0.035f, 0.25f, 0.035f)).Box(blade, new Vector3(0, 0, 0.09f + len / 2f), new Vector3(0.012f, 0.052f * broad, len)).Box(0x8e98a6, new Vector3(0, 0, 0.09f + len * 0.4f), new Vector3(0.018f, 0.014f, len * 0.8f)).Rod(blade, new Vector3(0, 0, 0.09f + len + 0.045f), 0.026f * broad, 0f, 0.09f, new Vector3(90, 0, 0), 4).Mesh("Duelling Sword"));
    }
    public static GameObject Crested(Transform under, string a, string b, R.Crest c)
    {
        var g = LuminarCharger.Shield(under, a, b, true); if (c == null) return g; var s = new LuminarHuntArt.Shape(); foreach (var q in c.d) s.Box(Rgb(b), new Vector3(-q[0] * 1.1f, q[1] * 1.1f + 0.02f, 0.078f - 0.45f * q[0] * q[0]), new Vector3(q[2] * 1.1f, q[3] * 1.1f, 0.03f), new Vector3(0, 0, -q[4])); LuminarHuntArt.Put("Crest", g.transform, s.Mesh("Crest")); return g;   // (its left is our right: Unity's axes are the browser's mirrored)
    }

    // left as a shadow while he's between you and the camera (the melee)
    bool veiled; public void Veil(bool on) { if (veiled == on) return; veiled = on; foreach (var root in new[] { rig.transform, sword, shield }) if (root != null) foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On; }
    public void Show(bool on) { rig.gameObject.SetActive(on); if (sword != null) sword.gameObject.SetActive(on); if (shield != null) shield.gameObject.SetActive(on); }
    float grown; public void Stand() { if (rig.Lift - tall != grown) { size += (rig.Lift - tall - grown) / 1.4257f; grown = rig.Lift - tall; } fallen = landed = false; feet[0] = feet[1] = null; rock = jolt = back = 0f; rig.pose = LuminarRig.Pose.Duel; rig.flail = 0f; stop = said = puffed = false; if (trail != null) trail.Clear(); rig.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); }

    // before the rig settles: what he's about, and how the body stands to do it
    public void Tick(R.Man m, float step)
    {
        dt = step; man = m; if (fallen) { Lie(); return; } Think(out Key to, out Vector3 bt, out float k, out bool cutting, out float lg); float kk = 1f - Mathf.Exp(-k * dt); hand = Vector3.Lerp(hand, to.h, kk); dir = Vector3.Lerp(dir, to.d, kk); b = Vector3.Lerp(b, bt, 1f - Mathf.Exp(-Mathf.Min(k, 20f) * dt));
        int g = Guard; held = Vector3.Lerp(held, g >= 0 ? Shields[g] : Side, 1f - Mathf.Exp(-20f * dt)); lunge = Mathf.Lerp(lunge, lg, 1f - Mathf.Exp(-22f * dt)); rock *= Mathf.Exp(-5f * dt); jolt *= Mathf.Exp(-9f * dt); if (trail != null) trail.emitting = cutting;
        float t = Time.time, br = Mathf.Sin(t * (tired ? 7f : 2.4f)) * (tired ? 2.6f : 0.9f); rig.duelLean = b.x - rock * 34f + br; rig.duelTwist = b.y; rig.duelCrouch = (b.z + (g == 0 ? 0.10f : 0f)) * size; rig.duelNod = rock * 20f; Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; rig.transform.SetPositionAndRotation(pos + f * ((lunge - rock * 0.12f) * size), Quaternion.Euler(0, yaw, 0));
    }
    int Guard => mood != "" || (man != null && man.st != R.St.Ready) ? -1 : man != null ? man.guard : 1;
    void Think(out Key to, out Vector3 bt, out float k, out bool cutting, out float lg)
    {
        to = Rest; bt = new Vector3(8, -10, 0.07f); k = 10f; cutting = false; lg = 0f; var m = man; if (m != null) tired = m.breath < 22;
        if (mood == "salute") { to = Salute; bt = new Vector3(0, 0, 0.02f); k = 7f; return; } if (mood == "cheer") { to = Cheer; bt = new Vector3(-4, 0, 0.01f); k = 6f; return; } if (m == null) return;
        if (m.st == R.St.Cut)
        {
            int L = m.line; float w = (float)m.w, t = (float)m.t, s = Mathf.Min(0.15f, w * 0.52f); Key up = m.crush ? High : Up[L];
            if (t < w - s) { to = up; bt = m.crush ? new Vector3(-16, -6, 0) : BUp[L]; k = w < 0.5f ? 26f : 9f; lg = -0.05f; }
            else if (t < w + 0.13f) { bool a = t < w; float u = a ? (t - (w - s)) / s : (t - w) / 0.13f; Key p = a ? up : At[L], q = a ? At[L] : m.crush ? Down : stop ? At[L] : On[L]; if (a) u *= u; to.h = Vector3.Lerp(p.h, q.h, u); to.d = Vector3.Lerp(p.d, q.d, u); bt = BAt[L]; k = 60f; cutting = true; lg = 0.30f * (a ? u : 1f); }
            else { k = 9f; lg = 0.12f; to = stop ? Turned : t < w + 0.24f ? On[L] : Rest; }
        }
        else if (m.st == R.St.Open) { to = puffed || (m.dur < 0.95 && m.dur != 0.75) ? Tired : Wide; bt = puffed ? new Vector3(30, 0, 0.16f) : new Vector3(-14, -24, 0.06f); k = 14f; }
        else if (m.st == R.St.Step) { bt = new Vector3(16, -14, 0.14f); k = 12f; }
        else if (tired) bt = new Vector3(18, -8, 0.13f);
    }
    // once the body has settled: the feet, the shield arm, the sword arm
    void Limbs()
    {
        if (fallen || sword == null || shield == null) return; Vector3 root = rig.transform.position, f = rig.transform.forward, left = -rig.transform.right;
        for (int i = 0; i < 2; i++)   // feet stay planted, and are picked up when he's moved on from them
        {
            Vector3 w = root + left * ((i == 0 ? 0.15f : -0.17f) * size) + f * ((i == 0 ? 0.24f + lunge * 0.7f : -0.22f - lunge * 0.8f) * size); w.y = pos.y; if (feet[i] == null) feet[i] = new Foot { p = w, a = w }; Foot ft0 = feet[i], o = feet[1 - i]; float d = (new Vector3(ft0.p.x, w.y, ft0.p.z) - w).magnitude;
            if (ft0.t >= 1f && d > 0.13f && (o == null || o.t >= 0.75f || d > 0.4f)) { ft0.t = 0f; ft0.a = ft0.p; if (d > 0.18f) onStep?.Invoke(ft0.p); } if (ft0.t < 1f) { ft0.t = Mathf.Min(1f, ft0.t + dt / 0.17f); ft0.p = Vector3.Lerp(ft0.a, w, Mathf.SmoothStep(0f, 1f, ft0.t)); ft0.p.y = w.y + Mathf.Sin(ft0.t * Mathf.PI) * 0.09f; }
            Transform th = i == 0 ? rig.thighL : rig.thighR, sh = i == 0 ? rig.shinL : rig.shinR, fo = i == 0 ? rig.footL : rig.footR; LuminarRig.Reach(th, sh, fo, ft0.p + Vector3.up * ankle, f + left * (i == 0 ? 0.25f : -0.25f)); fo.rotation = Quaternion.Euler(0, yaw + (i == 0 ? -9f : 40f), 0);
        }
        float fl = rig.duelLean * Mathf.Deg2Rad * 0.75f, floor = root.y - rig.duelCrouch; Vector3 W(Vector3 v) { float y = v.y - 1f, z = v.z; if (y > 0f) { z += Mathf.Sin(fl) * y; y *= Mathf.Cos(fl); } Vector3 q = root + left * (v.x * size) + f * (z * size); q.y = floor + (1f + y) * size; return q; }
        Vector3 s1 = W(held) - f * (jolt * 0.16f); float fc = Mathf.Clamp01((held.z - 0.14f) / 0.3f); Vector3 face = f * (0.25f + 0.75f * fc) + left * (0.9f - 0.62f * fc); face.y += (held.y - 1.2f) * 0.8f * fc; shield.SetPositionAndRotation(s1, Quaternion.LookRotation(face, Vector3.up)); LuminarGrip.Hold(rig, false, s1 - face.normalized * 0.06f, Vector3.up, Vector3.down + left * 0.7f);
        Vector3 d2 = (left * dir.x + Vector3.up * dir.y + f * dir.z).normalized, h = LuminarGrip.Hold(rig, true, W(hand), d2, Vector3.down * 0.8f - left * 0.8f - f * 0.3f, 0.7f) + d2 * 0.02f; sword.SetPositionAndRotation(h, Quaternion.LookRotation(d2, Mathf.Abs(d2.y) > 0.9f ? f : Vector3.up)); tip = h + d2 * length;
    }

    // ---------- down he goes ----------
    public void Fall(Vector3 away) { fallen = true; landed = false; ft = fa = 0f; fp = body = rig.transform.position + Vector3.up * (0.95f * size); fv = away * 2.2f + Vector3.up * 1.7f; sv = away * -0.6f + Vector3.up * 2.6f + rig.transform.right * 1.4f; spin = 520f; rig.pose = LuminarRig.Pose.Tumble; if (trail != null) trail.emitting = false; }
    void Lie()
    {
        ft += dt; fv.y -= 9.8f * dt; fp += fv * dt; float low = pos.y + 0.24f; if (fp.y < low) { if (fv.y < -2f && !landed) { landed = true; onLand?.Invoke(); } fp.y = low; fv.y *= -0.22f; fv.x *= Mathf.Exp(-7f * dt); fv.z *= Mathf.Exp(-7f * dt); }
        body = fp; fa = Mathf.Lerp(fa, -90f, 1f - Mathf.Exp(-3.4f * dt)); var q = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(fa, 0, 0); rig.transform.SetPositionAndRotation(fp - q * new Vector3(0, 0.95f * size, 0), q); rig.flail = landed ? Mathf.Clamp01(1f - (ft - 0.8f) * 1.2f) : 1f;
        if (spin > 0f) { sv.y -= 9.8f * dt; sword.position += sv * dt; sword.Rotate(spin * dt, 0, 0, Space.Self); if (sword.position.y < pos.y + 0.05f) { var p = sword.position; p.y = pos.y + 0.05f; sword.SetPositionAndRotation(p, Quaternion.Euler(0, yaw + 60f, 90f)); spin = 0f; onDrop?.Invoke(); } }
        Vector3 at = fp - Quaternion.Euler(0, yaw, 0) * Vector3.right * 0.45f; if (landed) { at.y = Mathf.Max(pos.y + 0.06f, fp.y - 0.12f); shield.rotation = Quaternion.Slerp(shield.rotation, Quaternion.Euler(-83f, 0, 0), 1f - Mathf.Exp(-8f * dt)); } shield.position = at;
    }
}
