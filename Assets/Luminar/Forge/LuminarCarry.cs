using System.Collections.Generic;
using UnityEngine;

// Where the knight keeps what he isn't using (the phone's own: Web/forge/carry.js, Web/arena/look.js): a sword in the scabbard on his left hip, an axe or a mace
// through a ring on his right, anything for two hands across his back; and his shield on his back over the cape, whenever no one is near or he has both hands
// full. He reaches for it as soon as there's a foe about, and puts it by a few breaths after the last; a blow or a raised shield has it out at once.
// All the places are given as on the phone (his left is +x) and turned to Unity's hand by M. After the hands (LuminarGrip), before the suit (LuminarSuit).
[DefaultExecutionOrder(65)]
public sealed class LuminarCarry : MonoBehaviour
{
    struct Place { public bool hip; public Vector3 at, along, flat; public Place(bool h, float x, float y, float z, float a, float b, float c, float f, float g, float i) { hip = h; at = new Vector3(x, y, z); along = new Vector3(a, b, c); flat = new Vector3(f, g, i); } }   // the middle of its grip, which way it points, which way its flat faces: by his hips or his chest
    sealed class Way { public float hold, grab, lift; public Vector3 by; public Vector3? turn; public bool low; }   // how far up it he takes hold, how far it slides before it's clear, past where it comes round; turn: first pointed this way
    static readonly Dictionary<string, Place> At = new Dictionary<string, Place> {
        ["sword"] = new Place(true, 0.235f, 0.075f, 0.105f, 0.10f, -0.84f, -0.53f, 1, 0, 0), ["axe"] = new Place(true, -0.235f, -0.42f, -0.02f, -0.05f, 0.99f, -0.12f, -1, 0, 0), ["mace"] = new Place(true, -0.250f, -0.40f, -0.02f, -0.03f, 0.99f, -0.12f, -1, 0, 0),
        ["longsword"] = new Place(false, -0.255f, 0.305f, -0.235f, 0.46f, -0.885f, -0.03f, 0, 0, -1), ["hammer"] = new Place(false, 0.145f, -0.335f, -0.270f, -0.44f, 0.895f, 0.02f, 0, 0, -1), ["spear"] = new Place(false, 0.045f, -0.23f, -0.245f, -0.32f, 0.945f, 0, 0, 0, -1), ["staff"] = new Place(false, -0.01f, -0.09f, -0.245f, -0.38f, 0.925f, 0, 0, 0, -1), ["bow"] = new Place(false, 0, -0.05f, -0.245f, 0.50f, 0.866f, 0, 0, 0, -1) };
    static readonly Dictionary<string, Way> Ways = new Dictionary<string, Way> {
        ["sword"] = new Way { grab = 0f, lift = -0.52f, by = new Vector3(-0.02f, 1.24f, 0.46f), low = true }, ["axe"] = new Way { grab = 0.36f, lift = 0.17f, by = new Vector3(-0.44f, 1.02f, 0.24f), low = true }, ["mace"] = new Way { grab = 0.32f, lift = 0.17f, by = new Vector3(-0.44f, 1.02f, 0.24f), low = true },
        ["longsword"] = new Way { grab = 0f, lift = -0.42f, by = new Vector3(-0.44f, 1.74f, 0.10f), turn = new Vector3(-0.05f, 0.40f, -0.92f) }, ["hammer"] = new Way { grab = 0.60f, lift = 0.20f, by = new Vector3(-0.46f, 1.78f, 0.14f) }, ["spear"] = new Way { grab = 0.50f, lift = 0.24f, by = new Vector3(-0.46f, 1.70f, 0.14f) }, ["staff"] = new Way { hold = -0.45f, grab = 0.50f, lift = 0.22f, by = new Vector3(-0.46f, 1.70f, 0.14f) }, ["bow"] = new Way { grab = 0.36f, lift = 0.16f, by = new Vector3(0.46f, 1.66f, 0.16f) } };
    static readonly Vector3 Front = new Vector3(0.10f, 1.18f, 0.47f), Side = new Vector3(0.49f, 0.88f, 0.12f), Behind = new Vector3(0.45f, 0.93f, 0.02f), TallFront = new Vector3(0.06f, 0.90f, 0.50f), TallSide = new Vector3(0.52f, 0.80f, 0.10f), TallBehind = new Vector3(0.49f, 0.84f, 0f);

    LuminarKnight knight; LuminarRig rig; LuminarGrip grip; LuminarSuit suit; string kind = ""; float easy = 9f, p, snap, away = 1f, drawn; bool near, drawing, moving; Vector3 fromAt; Quaternion fromTurn; Vector3 sh = Side; Transform board; string boardIs = ""; Renderer[] old; GameObject hang; string hangs = "";
    public bool InHand { get; private set; }                 // it's out, and his hands have it (LuminarGrip)
    public bool Home => !InHand && !moving;                  // it's put by
    public float Away => away;                               // his shield: 0 on his arm, 1 on his back
    public Vector2 Twist { get; private set; }               // how his body goes with it: lean, turn (degrees; LuminarRig)

    void Awake() { knight = GetComponent<LuminarKnight>(); grip = GetComponent<LuminarGrip>(); }
    bool Ready() { if (rig == null) rig = GetComponentInChildren<LuminarRig>(); if (suit == null) suit = GetComponentInChildren<LuminarSuit>(); if (grip == null) grip = GetComponent<LuminarGrip>(); return rig != null && rig.sword != null && suit != null && grip != null && suit.Joint("spine_03") != null; }
    public bool Works => Ready();
    static Vector3 M(Vector3 v) => new Vector3(-v.x, v.y, v.z);
    Vector3 Dir(float x, float y, float z) => transform.TransformDirection(new Vector3(-x, y, z)).normalized; Vector3 Spot(Vector3 v) => transform.TransformPoint(M(v) + Vector3.up * (rig.Lift + rig.HipDrop * 0.7f));
    static float Ss(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

    // how it lies when it's put by: where, which way it points, which way its edge is
    void Put(string id, out Vector3 at, out Vector3 along, out Vector3 edge)
    {
        var a = At[id]; var j = suit.Joint(a.hip ? "pelvis" : "spine_03"); Vector3 d = a.along.normalized, x = (a.flat - d * Vector3.Dot(a.flat, d)).normalized, z = Vector3.Cross(x, d); at = j.TransformPoint(M(a.at)); along = j.TransformDirection(M(d)); edge = j.TransformDirection(M(z));   // (three's cross and Unity's are the same sum)
    }

    void LateUpdate()
    {
        if (!Ready()) { InHand = true; return; } float dt = Time.deltaTime; if (dt <= 0f) return; string id = knight.WeaponId; if (!At.ContainsKey(id)) id = "sword"; if (id != kind) { if (kind != "" && !InHand) { moving = false; p = 0f; } kind = id; }
        bool two = knight.TwoHanded, bow = knight.Hunt != null && knight.Hunt.Out, free = !knight.Traversing && !knight.Carrying, blow = knight.BlowTime >= 0f || knight.Charging, busy = blow || knight.Guarding;
        if (Time.frameCount % 10 == 0) near = knight.Focus != null || knight.FoeNear(9f); easy = busy || near ? 0f : easy + dt; bool want = free && !bow && easy < 4f; Step(dt, want, busy, free && !bow);

        // the weapon
        var sword = rig.sword.transform; Put(id, out var at, out var along, out var edge); Hanger(id, at, along, edge); Twist = Vector2.zero;
        if (InHand) { if (snap > 0f) { snap -= dt; float u = Ss(0f, 1f, 1f - snap / 0.14f); sword.SetPositionAndRotation(Vector3.Lerp(transform.TransformPoint(fromAt), sword.position, u), Quaternion.Slerp(transform.rotation * fromTurn, sword.rotation, u)); } }
        else if (!moving) sword.SetPositionAndRotation(at, Quaternion.LookRotation(along, -edge));
        else Reach(id, sword, at, along, edge, two);
        if (!InHand) { fromAt = transform.InverseTransformPoint(sword.position); fromTurn = Quaternion.Inverse(transform.rotation) * sword.rotation; }
        Shield(dt, id, two || bow || !free, blow);
    }

    void Step(float dt, bool want, bool busy, bool able)
    {
        if (LuminarLyre.IsOut || LuminarShip.HandsFull || (knight.Mug != null && knight.Mug.InHand)) want = busy = false;   // a drink in that hand, or the lyre: the weapon's put by
        if (!able) { InHand = false; moving = false; p = 0f; return; }
        if (busy && !InHand) { InHand = true; moving = false; snap = 0.14f; drawn = 0f; LuminarHuntSound.Play("unsheathe", 0.35f); return; }
        if (InHand) { drawn += dt; if (!want) { InHand = false; moving = true; drawing = false; p = 0f; } return; }
        if (!moving) { if (!want) return; moving = true; drawing = true; p = 0f; } else if (want != drawing) { drawing = want; p = 1f - p; }
        float was = p, mid = drawing ? 0.36f : 0.66f; p += dt / (drawing ? 0.74f : 1.05f); if (was < mid && p >= mid) LuminarHuntSound.Play(drawing ? "unsheathe" : "sheathe", 0.35f); if (p < 1f) return; p = 1f; moving = false; if (drawing) { InHand = true; snap = 0f; }
    }

    // drawing it (u from 0 to 1) or putting it by (the same, backwards): his hand goes to it, slides it clear, and brings it round to where he holds it
    void Reach(string id, Transform sword, Vector3 at, Vector3 along, Vector3 edge, bool two)
    {
        var w = Ways[id]; float u = drawing ? p : 1f - p; Quaternion q0 = Quaternion.LookRotation(along, -edge); Vector3 g0 = at + along * w.grab, fist = grip.Palm(true), hand; bool high = !w.low;
        float gg = Ss(0f, 0.3f, u) * (1f - Ss(0.5f, 0.85f, u)), oo = Ss(0.45f, 0.7f, u) * (1f - Ss(0.8f, 1f, u)); Twist = id == "sword" ? new Vector2(6f * gg, -(-16f) * gg - 8f * oo) : w.low ? new Vector2(7f * gg, 14f * gg - 8f * oo) : new Vector2(9f * gg - 3f * oo, 20f * gg - 12f * oo);
        if (u < 0.28f)
        {
            sword.SetPositionAndRotation(at, q0); float e = Ss(0f, 0.26f, u); Vector3 by = Spot(new Vector3(w.by.x, w.low ? w.by.y : 1.62f, w.low ? id == "sword" ? 0.30f : 0f : 0.02f)); hand = Vector3.Lerp(Vector3.Lerp(fist, by, e), Vector3.Lerp(by, g0, e), e);
        }
        else
        {
            grip.Ready(id, out var g, out var d, out var e2); float up = Ss(0.28f, 0.54f, u) * w.lift, v = Ss(0.50f, 1f, u), gb = Mathf.Lerp(w.grab, w.hold, Ss(0.6f, 0.96f, u)); Quaternion q = q0; if (w.turn.HasValue) q = Quaternion.Slerp(q, Quaternion.FromToRotation(along, Dir(w.turn.Value.x, w.turn.Value.y, w.turn.Value.z)) * q0, Ss(0.46f, 0.70f, u));
            q = Quaternion.Slerp(q, Quaternion.LookRotation(d, -e2), Ss(w.turn.HasValue ? 0.64f : 0.52f, 0.97f, u)); hand = (g0 + along * up) * ((1f - v) * (1f - v)) + Spot(w.by) * (2f * v * (1f - v)) + (g + d * w.hold) * (v * v); sword.SetPositionAndRotation(hand - q * Vector3.forward * gb, q);
        }
        grip.Take(true, hand, sword.forward, Dir(-0.9f, high ? 0.15f : -0.55f, high ? 0.1f : -0.25f), 1.1f, u < 0.28f ? 0.25f + 0.75f * Ss(0.18f, 0.27f, u) : 1f);
        if (two) { float l = Ss(0.82f, 1f, u); if (l > 0f) { grip.Ready(id, out var g, out var d, out _); grip.Take(false, Vector3.Lerp(grip.Palm(false), g + d * grip.Second(id), l), sword.forward, Dir(0.62f, -0.6f, -0.3f), 0.95f, l); } }
    }

    // his scabbard, or the ring at his belt: always on him while he has that kind
    void Hanger(string id, Vector3 at, Vector3 along, Vector3 edge)
    {
        var s = suit.Wearing; string want = id == "sword" ? s != null && s.scabbard != null && s.scabbard.vertexCount > 0 && suit.Paint != null ? "sword " + s.key : "" : id == "axe" || id == "mace" ? "ring" : "";
        if (want != hangs || hang == null && want != "")
        {
            if (hang != null) Destroy(hang); hang = null; hangs = want; if (want == "ring" && LuminarShields.Ring != null) hang = LuminarHuntArt.Put("Belt ring", transform, LuminarShields.Ring); else if (want.StartsWith("sword")) hang = LuminarHuntArt.Put("Scabbard", transform, s.scabbard, LuminarSuits.Skin(s));
        }
        if (hang != null) hang.transform.SetPositionAndRotation(at, Quaternion.LookRotation(edge, along));
        if (id == "sword") suit.Hip(at + along * 0.12f, at + along * 1.05f); else suit.Hip(null, null);
    }

    // his shield: before him on guard, at his side with one of them near, else on his back, over whatever hangs there
    void Shield(float dt, string id, bool full, bool blow)
    {
        if (!LuminarShields.Ready) return; string worn = LuminarShields.Worn; if (old == null) old = rig.foreL == null ? new Renderer[0] : System.Array.FindAll(rig.foreL.GetComponentsInChildren<Renderer>(true), r => r.name.IndexOf("shield", System.StringComparison.OrdinalIgnoreCase) >= 0); if (Time.frameCount % 30 == 0 || board == null) foreach (var r in old) if (r != null) r.forceRenderingOff = true;
        if (board == null || worn != boardIs) { if (board != null) Destroy(board.gameObject); boardIs = worn; board = LuminarShields.Make(worn, transform).transform; }
        var k = LuminarShields.Of(worn); bool on = knight.Guarding && !full, tall = k == LuminarShields.Tower; away = Mathf.Clamp01(away + dt * (full ? 4f : easy > 0.9f ? 2.2f : on ? -11f : moving && drawing && p < 0.64f ? 0f : -4f));
        var chest = suit.Joint("spine_03"); bool over = !At[id].hip && Home; Vector3 ba = chest.TransformPoint(M(k.back - Vector3.forward * (over ? 0.075f : 0f))); Quaternion bq = Quaternion.LookRotation(chest.TransformDirection(new Vector3(0f, 0.10f, -1f)), chest.TransformDirection(new Vector3(-Mathf.Sin(k.askew), Mathf.Cos(k.askew), 0f)));
        if (away > 0.99f) { sh = Side; board.SetPositionAndRotation(ba, bq); }
        else
        {
            Vector3 want = tall ? on ? TallFront : blow ? TallBehind : TallSide : on ? Front : blow ? Behind : Side; sh = Vector3.Lerp(sh, want, 1f - Mathf.Exp(-(on ? 26f : 12f) * dt)); float fc = Ss(0f, 0.3f, sh.z - 0.13f); Vector3 s = Spot(sh), f = Dir(0.9f - 0.68f * fc, 0f, 0.25f + 0.75f * fc); Quaternion q = Quaternion.LookRotation(f, transform.up);
            if (away > 0.01f) { float u = away * away * (3f - 2f * away), ha = Mathf.Min(1f, away * 1.6f); Vector3 c = Vector3.Lerp(s, ba, u) + transform.TransformDirection(M(new Vector3(0.42f, 0.22f, -0.08f))) * Mathf.Sin(u * Mathf.PI); board.SetPositionAndRotation(c, Quaternion.Slerp(q, bq, u)); if (!full) grip.Take(false, Vector3.Lerp(c, grip.Palm(false), ha * ha), transform.up, Dir(0.9f, -0.4f, -0.3f), 0.95f, 1f - 0.7f * ha); }
            else { board.SetPositionAndRotation(s, q); grip.Take(false, s - f * 0.06f, transform.up, Dir(0.7f, -1f, 0f), 0.95f, 1f); }
        }
        suit.Press(away > 0.97f || over ? over ? -0.205f : -0.285f : (double?)null);
        var rest = knight.Rest; bool seen = knight.Move != LuminarKnight.Moves.Lie || rest != null; if (rest != null && !rest.Walking && (rest.HasBack || rest.kind == LuminarSeat.Bed))   // sitting back against something: his shield off his back, and leant by the seat
        {
            var f9 = board.GetComponentInChildren<MeshFilter>(); float tall9 = f9 == null || f9.sharedMesh == null ? 0.45f : -f9.sharedMesh.bounds.min.y * f9.transform.lossyScale.y; if (tall9 < 0.2f) tall9 = 0.45f; if (rest.Lean(tall9, out Vector3 la, out Quaternion lq)) { float a9 = rest.Aside; Vector3 c9 = Vector3.Lerp(board.position, la, a9) + transform.right * (-0.25f * Mathf.Sin(a9 * Mathf.PI)); board.SetPositionAndRotation(c9, Quaternion.Slerp(board.rotation, lq, a9)); } else seen = rest.Aside < 0.4f;
            suit.Press(-0.19f);
        }
        suit.Lay(rest == null || rest.Walking || rest.U < 0.6f || !rest.HasBack && rest.kind != LuminarSeat.Bed ? (float?)null : rest.SeatTop, rest != null && rest.V > 0.35f, rest == null ? null : rest.Back); if (hang != null && (rest == null ? knight.Move == LuminarKnight.Moves.Lie : rest.V > 0.04f)) { if (hang.activeSelf) hang.SetActive(false); } else if (hang != null && !hang.activeSelf) hang.SetActive(true);
        if (board.gameObject.activeSelf != seen) board.gameObject.SetActive(seen);
    }
}
