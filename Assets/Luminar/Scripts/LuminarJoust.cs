using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using R = LuminarJoustRules;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The joust in Stormgate's lists: the pass, its cameras, its sounds, the career. The rules are in LuminarJoustRules (and the
// phone's version in Web/joust plays the same). The herald (this component, on his use point) opens the lists' page.
//   SPUR   Space (A) as the ring closes on the beat, while the horses gather.
//   GUARD  W and S (left stick up and down) carry your shield high, level or low: put it where the red mark by his lance points.
//   LANCE  hold the left mouse button (RT) to lower it, the mouse (right stick) moves the ring onto his shield, and let go as
//          you meet, when the ring turns gold.
// While a joust runs the knight himself is set aside (hidden, his controls held, his camera taken); his stand-in rides.
public sealed class LuminarJoust : MonoBehaviour, ILuminarTalk
{
    public LuminarRig myRider, foeRider; public Transform[] crowd; public Transform knightReturn;
    const float Lane = 1.15f, SeatDrop = 0.36f, Heart = 0.56f;   // the riders' lanes either side of the tilt; a rider's root under the saddle; the middle of his body over that
    enum Phase { Off, Pick, Ready, Ride, After, Result } Phase phase; R.Bout B; int foe; float pt, z1, z2, v1, v2, slow = 1f, hitZ, cheer, noise, thrust, side = 1f;   // z1, z2: how far along the run each horse is (yours goes toward -z in the world)
    sealed class Man { public LuminarCharger horse; public LuminarRig rig; public GameObject shield, lance; public float rock, lean, guardY, low, hoof; public bool falling, hit; public Vector3 p, v; public float a, ft; public Vector3 aim; public float wantLow, wantGuard, push, wantLean; }
    Man me, him; Transform quintain, quintArm, quintShield; float spin; int dressed = -1;
    LuminarKnight knight; LuminarOrbit orbit; readonly List<Renderer> hidden = new List<Renderer>(); readonly System.Random rnd = new System.Random(); float[] crowdY; string resultText = "", wonText = ""; Vector2 scroll; int guard = 1; bool hold, fresh; float stickHeld;
    string call = "", sub = ""; Color callCol; float callUntil, spurGlow; int spurHow;
    public static bool Running { get; private set; }

    static HashSet<string> F => LuminarStory.Flags;
    static bool Beat(int i) => i > 0 && (F.Contains("joust:beat:" + i) || F.Contains("joust:star:" + i + ":0")); static bool Open(int i) => i <= 1 || Beat(i - 1);
    static bool Has(int f, int i) => F.Contains($"joust:star:{f}:{i}") || (i == 0 && Beat(f));
    static int Stars() { int n = 0; for (int f = 1; f < R.Foes.Length; f++) for (int i = 0; i < 3; i++) if (Has(f, i)) n++; return n; }
    static int Chosen(string what, int many) { foreach (var f in F) if (f.StartsWith("joust:" + what + "=") && int.TryParse(f.Substring(what.Length + 7), out int i) && i < many) return i; return 0; }
    static void Choose(string what, int i) { LuminarStory.ClearFlags("joust:" + what + "="); LuminarStory.SetFlag("joust:" + what + "=" + i); }
    static R.Lance MyLance => R.Lances[Chosen("lance", R.Lances.Length)]; static R.Cloth MyCloth => R.Cloths[Chosen("cloth", R.Cloths.Length)];

    void Start()
    {
        if (crowd != null) { crowdY = new float[crowd.Length]; for (int i = 0; i < crowd.Length; i++) crowdY[i] = crowd[i].localPosition.y; }
        LuminarSuit.Dress(myRider, null); LuminarSuit.Dress(foeRider, "forest"); me = Saddle(myRider, "Your Charger"); him = Saddle(foeRider, "His Charger"); BuildQuintain(); quintain.position = World(Lane * 2f, 0, 0); DressMe(); Show(false); sound = gameObject.AddComponent<LuminarJoustSound>();
    }
    LuminarJoustSound sound;
    Man Saddle(LuminarRig rig, string name) { var m = new Man { rig = rig, horse = new LuminarCharger(name, transform) }; if (rig != null) { rig.transform.SetParent(transform, false); rig.pose = LuminarRig.Pose.Ride; rig.grips = true; rig.after = () => Arms(m); } return m; }
    void Arm(Man m, string a, string b, string wood) { if (m.shield != null) Destroy(m.shield); if (m.lance != null) Destroy(m.lance); m.shield = LuminarCharger.Shield(transform, a, b); m.lance = LuminarCharger.Lance(transform, wood, a); }
    void DressMe() { var c = MyCloth; me.horse.Dress("white", c.a, c.b); Arm(me, c.a, c.b, MyLance.wood); }
    void BuildQuintain()
    {
        quintain = LuminarHuntArt.Put("The Quintain", transform, new LuminarHuntArt.Shape().Rod(0x6a4a2c, new Vector3(0, 1.37f, 0), 0.14f, 0.1f, 2.75f, default, 8).Rod(0x5a3e26, new Vector3(0, 0.06f, 0), 0.6f, 0.5f, 0.12f, default, 10).Mesh("Quintain")).transform;
        quintArm = LuminarHuntArt.Put("Arm", quintain, new LuminarHuntArt.Shape().Box(0x7a5632, new Vector3(-0.25f, 0, 0), new Vector3(2.1f, 0.12f, 0.12f)).Ball(0xc8a870, new Vector3(-1.2f, -0.55f, 0), new Vector3(0.2f, 0.3f, 0.2f)).Rod(0xd8c8a0, new Vector3(-1.2f, -0.2f, 0), 0.015f, 0.015f, 0.4f, default, 4).Mesh("Quintain Arm")).transform; quintArm.localPosition = new Vector3(0, 2.72f, 0);
        quintShield = LuminarCharger.Shield(quintArm, "#b08850", "#7a5830").transform; quintShield.localPosition = new Vector3(0, -1.02f, 0.12f);
    }
    void Show(bool on) { foreach (var m in new[] { me, him }) { bool q = on && (m == me || B == null || !B.practice); m.horse.go.SetActive(q); if (m.rig != null) m.rig.gameObject.SetActive(q); if (m.shield != null) m.shield.SetActive(q); if (m.lance != null) m.lance.SetActive(q); } }

    // ---------- the herald ----------
    public void Talk(LuminarInteractor actor)
    {
        if (phase != Phase.Off) return; knight = actor != null ? actor.GetComponent<LuminarKnight>() : LuminarKnight.Main; if (knight == null) return;
        actor.Say("The Herald", new[] { Beat(4) ? "Make way for the Champion of the Lists! Who will you ride against?" : "Hear ye! The lists are open to any knight with a lance and the nerve to lower it.", "Three passes down the tilt. Points for every blow, more for a lance well broken, and put him in the sand and it's yours outright." }, OpenPick);
    }
    void OpenPick() { phase = Phase.Pick; Running = true; if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    void ClosePick() { phase = Phase.Off; if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

    // ---------- the tournament ---------- a match arranged by LuminarTourney: against a rival of his choosing, no career and no purse, and then back to him: won, and whether in style (or, losing, with a good showing)
    R.Foe drawn; System.Action<bool, bool> onDone;
    public void Enter(LuminarKnight who, R.Foe against, System.Action<bool, bool> done) { if (phase != Phase.Off || who == null) return; knight = who; drawn = against; onDone = done; if (knight.interactions != null) knight.interactions.ExternalLock = true; Running = true; Begin(-1); }
    bool HandBack(bool won, bool extra) { if (onDone == null) return false; var d = onDone; onDone = null; drawn = null; End(); d(won, extra); return true; }

    // ---------- a bout ----------
    void Begin(int which)
    {
        foe = which; B = new R.Bout(which < 0 ? drawn : R.Foes[which], Chosen("lance", R.Lances.Length), () => rnd.NextDouble()); orbit = knight.orbit; if (orbit != null) orbit.enabled = false; hidden.Clear(); foreach (var r in knight.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
        if (which < 0 || (dressed != which && which > 0)) { dressed = which; var f = B.f; LuminarSuit.Dress(foeRider, LuminarSuits.Of(f.id)); him.horse.Dress(f.coat, f.col, f.second); Arm(him, f.col, f.second, "#e8dcc0"); } Show(true); quintain.gameObject.SetActive(B.practice); Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; NextPass(); sound.Play("fanfare", 0.7f);
    }
    void NextPass()
    {
        phase = Phase.Ready; pt = 0f; z1 = -(float)R.Run / 2f - 1.3f; z2 = B.practice ? 0f : (float)R.Run / 2f + 1.3f; v1 = v2 = 0f; slow = 1f; thrust = spin = 0f; guard = 1; hold = false; fresh = true; foreach (var s in splinters) if (s.t != null) Destroy(s.t.gameObject); splinters.Clear(); quintArm.localRotation = Quaternion.identity;
        foreach (var m in new[] { me, him }) { m.falling = m.hit = false; m.rock = 0f; Break(m, false); if (m.rig != null) { m.rig.pose = LuminarRig.Pose.Ride; m.rig.grips = true; } }
        Call(B.pass > 3 ? "Level! Ride again." : B.practice ? "The quintain" : B.pass == 1 ? B.f.name : B.pass == 2 ? "Second pass" : "Third pass", B.pass == 1 ? B.f.says : "", new Color(1f, 0.95f, 0.8f), 2.2f);
    }
    static void Break(Man m, bool broken) { if (m.lance == null) return; m.lance.transform.GetChild(0).gameObject.SetActive(!broken); m.lance.transform.GetChild(1).gameObject.SetActive(broken); }
    void Call(string a, string b, Color c, float secs) { call = a; sub = b; callCol = c; callUntil = Time.unscaledTime + secs; }
    // the run's own measure to the world's: x toward the tilt from his lane, z along your gallop
    static Vector3 World(float x, float y, float z) => new Vector3(x - Lane, y, -z);

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); Running = phase != Phase.Off; cheer *= Mathf.Exp(-0.45f * dt); noise = Mathf.MoveTowards(noise, Mathf.Clamp01(cheer + (phase == Phase.Ride ? Mathf.Clamp((60f - (float)B.gap) / 90f, 0f, 0.35f) : 0f)), dt * 3f);
        if (crowd != null && crowdY != null && (Running || Time.frameCount % 3 == 0)) for (int i = 0; i < crowd.Length; i++) { var p = crowd[i].localPosition; p.y = crowdY[i] + Mathf.Max(0f, Mathf.Sin(Time.time * (2f + noise * 7f) + i * 1.7f)) * (0.03f + noise * 0.26f); crowd[i].localPosition = p; }
        sound.Tick(phase != Phase.Off, phase == Phase.Ride && B.gap < 30, noise, dt); TickBits(dt * slow); if (phase == Phase.Off) return;
        var kb = Keyboard.current; var mouse = Mouse.current; var pad = Gamepad.current; if (phase == Phase.Pick || phase == Phase.Result) { if (phase == Phase.Pick && ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))) { ClosePick(); return; } if (phase == Phase.Pick) return; }
        pt += dt;
        if (phase == Phase.Ready && pt > 2.1f) { phase = Phase.Ride; pt = 0f; }
        else if (phase == Phase.Ride)
        {
            if ((kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame)) { int q = B.Spur(); if (q >= 0) { spurHow = q; spurGlow = 0.2f; if (q == 2) sound.Play("hoof2", 0.7f, 0.7f); } }
            if (kb != null) { if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) guard = Mathf.Min(2, guard + 1); if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) guard = Mathf.Max(0, guard - 1); }
            if (pad != null) { float y = pad.leftStick.ReadValue().y; if (Mathf.Abs(y) > 0.4f) { guard = y > 0f ? 2 : 0; stickHeld = 1f; } else if (stickHeld > 0f) { stickHeld = 0f; guard = 1; } }
            bool now = (mouse != null && mouse.leftButton.isPressed) || (pad != null && pad.rightTrigger.ReadValue() > 0.4f), let = hold && !now; hold = now; Vector2 move = Vector2.zero; float per = 1.15f / PerMetre(); if (mouse != null) move += mouse.delta.ReadValue() * (per * 0.7f * LuminarMenu.MouseSensitivity); if (pad != null) { Vector2 s = pad.rightStick.ReadValue(); move += s * (s.magnitude * 0.9f * dt); }
            B.Step(dt, new R.Input { hold = hold || let, dx = move.x, dy = move.y, guard = guard });
            if (let && !B.met && B.low > 0.6 && B.gap < 13) { string w = B.Strike(); if (w == "early") Call("Too soon", "Wait for him to come to you", new Color(0.85f, 0.87f, 0.9f), 0.9f); else if (w != null) { thrust = 1f; if (w == "gold") Call("Now!", "", new Color(1f, 0.89f, 0.48f), 0.5f); } }
            slow = (float)B.Pace; v1 = (float)B.v; v2 = B.practice ? 0f : (float)B.hv; z1 += v1 * dt * slow; z2 = z1 + (float)B.gap + (B.practice ? 1.9f : 3.9f); if (B.met) Meet();
        }
        else if (phase == Phase.After)
        {
            slow = pt < 0.9f ? 0.16f : Mathf.Min(0.8f, slow + dt * 0.7f); v1 = Mathf.Max(5f, v1 - 2.5f * dt * slow); if (!B.practice) v2 = Mathf.Max(5f, v2 - 2.5f * dt * slow); z1 += v1 * dt * slow; if (!B.practice) z2 -= v2 * dt * slow; if (pt > (B.over ? 4.2f : 3.3f)) { if (B.over) Finish(); else { B.Next(); NextPass(); sound.Play("ready", 0.45f); } }
        }
        thrust *= Mathf.Exp(-2.5f * dt); spurGlow -= dt; Ride(dt);
    }

    // ---------- horses and riders ----------
    void Ride(float real)
    {
        float dt = real * slow; me.horse.go.transform.SetPositionAndRotation(World(0, 0, z1), Quaternion.Euler(0, 180, 0)); me.horse.Tick(dt, v1); bool after = phase == Phase.After || phase == Phase.Result; float gap = (float)B.gap;
        if (!me.falling) { me.rig.transform.SetPositionAndRotation(me.horse.Saddle + Vector3.down * SeatDrop, Quaternion.Euler(0, 180, 0)); me.wantLow = after ? (pt < 1.2f ? 1f : 0f) : (float)B.low; me.aim = after ? World(Lane * 1.6f, 1.7f, z1 + 5f) : Ring; me.wantGuard = (guard - 1) * 0.30f; me.wantLean = Mathf.Clamp01((40f - gap) / 20f) * (after ? 0.3f : 1f); me.push = thrust; }
        if (B.practice) { quintain.SetPositionAndRotation(World(Lane * 2f, 0, z2), Quaternion.identity); spin *= Mathf.Exp(-1.1f * dt); quintArm.Rotate(0, -spin * dt * Mathf.Rad2Deg, 0); }
        else
        {
            him.horse.go.transform.SetPositionAndRotation(World(Lane * 2f, 0, z2), Quaternion.identity); him.horse.Tick(dt, v2);
            if (!him.falling) { him.rig.transform.SetPositionAndRotation(him.horse.Saddle + Vector3.down * SeatDrop, Quaternion.identity); int tell = B.Tell; him.wantLow = phase == Phase.Ride ? Mathf.Clamp01((62f - gap) / 10f) : after && pt < 1.4f ? 1f : 0f; int show = tell >= 0 && !after ? tell : after ? B.aim : B.show; him.aim = new Vector3(-Lane, me.rig.transform.position.y + Heart + (show - 1) * 0.30f, me.rig.transform.position.z - 0.4f); B.ShieldAt(out _, out double sy); him.wantGuard = after ? 0f : (float)sy; him.wantLean = Mathf.Clamp01((40f - gap) / 20f); him.push = after ? 1f : 0f; }
        }
        foreach (var m in new[] { me, him }) { if (m == him && B.practice) continue; m.rock *= Mathf.Exp(-2.2f * dt); m.lean += (m.wantLean - m.lean) * (1f - Mathf.Exp(-9f * dt)); m.guardY += (m.wantGuard - m.guardY) * (1f - Mathf.Exp(-12f * dt)); m.low += (m.wantLow - m.low) * (1f - Mathf.Exp(-14f * dt)); m.rig.rideLean = m.lean * 14f - m.rock * 34f; if (m.falling) Tumble(m, dt); float v = m == me ? v1 : v2; m.hoof += v * dt; if (m.hoof > 1.45f && v > 1f) { m.hoof = 0f; Dust(m.horse.go.transform.position + Vector3.up * 0.12f, 0.9f); float loud = m == me ? 0.45f : 0.4f * Mathf.Clamp01(1f - gap / 60f); if (loud > 0.03f) sound.Hoof(loud, slow < 0.6f); } }
    }
    // the shield, the lance and the arms that carry them, once the body has settled (LuminarRig calls this)
    void Arms(Man m)
    {
        if (m.shield == null || m.lance == null || m.falling || phase == Phase.Off || phase == Phase.Pick) return; var r = m.rig; Vector3 f = r.transform.forward, left = -r.transform.right, chest = r.chest.position + Vector3.up * 0.05f; bool his = m == him && phase == Phase.Ride;
        Vector3 mid = chest + left * 0.10f + f * 0.38f; mid.y = r.transform.position.y + Heart + m.guardY; if (his) mid = Target + ShieldOffset(); m.shield.transform.SetPositionAndRotation(mid, Quaternion.LookRotation(f + left * 0.28f, Vector3.up)); LuminarGrip.Hold(r, false, mid - f * 0.06f, Vector3.up, Vector3.down + left * 0.7f);
        float w = m.low * m.low * (3f - 2f * m.low); Vector3 hand = chest - left * 0.27f + f * (0.24f + 0.26f * m.push) + Vector3.down * (0.20f - 0.02f * m.low), up = (f * 0.34f + Vector3.up).normalized, to = Vector3.RotateTowards(f, (m.aim - hand).normalized, 0.75f, 0f), d = Vector3.Lerp(up, to, w).normalized; Vector3 fist = LuminarGrip.Hold(r, true, hand + f * 0.05f, d, Vector3.down * 0.6f - left); m.lance.transform.SetPositionAndRotation(fist, Quaternion.LookRotation(d, Vector3.up - f * 0.01f));
    }
    Vector3 Target => B != null && B.practice ? World(Lane * 2f, 1.70f, z2 - 0.2f) : him.rig.transform.position + Vector3.up * Heart + him.rig.transform.forward * 0.42f;   // the middle of his chest, toward you
    Vector3 ShieldOffset() { B.ShieldAt(out double x, out double y); return new Vector3(-(float)x, (float)y, 0f); }
    Vector3 Ring => Target + new Vector3(-(float)(B.ax + B.wx), (float)(B.ay + B.wy), 0f);

    // ---------- the blow ----------
    void Meet()
    {
        var L = B.last; hitZ = z1 + 1.9f; phase = Phase.After; pt = 0f; slow = 0.16f; fresh = true; side = Random.value < 0.5f ? 1f : -1f; shake = (float)(L.P + L.H); Vector3 at = B.practice ? World(Lane * 2f, 1.75f, hitZ) : him.shield.transform.position; string name = B.f.name; bool her = B.f.id == "cordelia" || B.f.id == "isolde";
        if (L.pts == 3) { Break(me, true); Burst(at, 26, -3f); sound.Play("shatter", 1f); LuminarGear.Add("joust:broken"); } else if (L.pts > 0) { Burst(at, 6, -1f); sound.Play("blow", 0.9f); } if (L.hp == 3) { Break(him, true); Burst(me.shield.transform.position, 20, 3f); sound.Play("shatter", 0.8f, 0.9f); } else if (L.hp > 0) sound.Play("blow", 0.6f, 0.85f); if (L.turned) sound.Play("glance", 0.8f);
        him.rock = (float)L.P * 1.15f; me.rock = (float)L.H * 0.9f; if (B.practice && L.pts > 0) spin = 5f + (float)L.P * 13f; if (L.foeFell) Throw(him, -3.2f); if (L.iFell) Throw(me, 3.2f);
        string a = L.foeFell ? name + " is in the sand!" : L.iFell ? "You are unhorsed!" : L.pts == 3 ? (L.at == "helm" ? "Square on the helm! Your lance shatters!" : "Your lance shatters!") : L.pts == 2 ? "A good blow!" : L.pts == 1 ? "On the shield" : L.when == "none" ? "Your lance was never down" : Wide(her), b = B.practice ? "" : L.turned ? (her ? "You turned her lance aside" : "You turned his lance aside") + (L.hp > 0 ? ", but it still told" : "") : L.hp == 0 ? (her ? "Her lance slid off" : "His lance slid off") : L.hp == 3 ? (her ? "Her lance broke on you" : "His lance broke on you") : (her ? "She" : "He") + " struck you for " + L.hp;
        if (L.when == "held" && L.pts > 0 && L.pts < 3) b += (b != "" ? "\n" : "") + "Let go as you meet for a harder blow"; Call(a, b, L.pts >= 2 || L.foeFell ? new Color(1f, 0.89f, 0.48f) : L.iFell ? new Color(1f, 0.6f, 0.48f) : new Color(1f, 0.95f, 0.8f), 3.2f); cheer = Mathf.Max(cheer, L.foeFell ? 1.3f : L.pts * 0.36f); if (L.pts >= 2 || L.foeFell) sound.Play("cheer", L.foeFell ? 1f : 0.65f); else if (L.iFell || L.hp >= 2) sound.Play("gasp", 0.8f);
    }
    string Wide(bool her) { B.ShieldAt(out double sx, out double sy); double x = B.ax + B.wx - sx, y = B.ay + B.wy - sy; return System.Math.Abs(y) > System.Math.Abs(x) ? (y > 0 ? "Over " : "Under ") + (her ? "her" : "his") + " shield" : "Wide of " + (her ? "her" : "him") + ", to the " + (x > 0 ? "right" : "left"); }
    void Throw(Man m, float dz) { m.falling = true; m.hit = false; m.ft = m.a = 0f; m.p = m.rig.transform.position + Vector3.up * 0.5f; m.v = new Vector3(m == him ? 0.9f : -0.9f, 3.4f, dz); if (m.lance != null) m.lance.SetActive(false); if (m.shield != null) m.shield.SetActive(false); m.rig.pose = LuminarRig.Pose.Tumble; m.rig.grips = false; }
    void Tumble(Man m, float dt)   // back over the crupper, and into the sand
    {
        m.ft += dt; m.v.y -= 9.8f * dt; m.p += m.v * dt; if (m.p.y < 0.24f) { if (m.v.y < -2f && !m.hit) { m.hit = true; sound.Play("fall", 1f); Dust(new Vector3(m.p.x, 0.2f, m.p.z), 2.4f); } m.p.y = 0.24f; m.v.y *= -0.22f; m.v.x *= Mathf.Exp(-7f * dt); m.v.z *= Mathf.Exp(-5f * dt); }
        m.a = Mathf.Lerp(m.a, -90f, 1f - Mathf.Exp(-3.4f * dt)); var q = Quaternion.Euler(0, m == me ? 180f : 0f, 0) * Quaternion.Euler(m.a, 0, 0); m.rig.transform.SetPositionAndRotation(m.p - q * new Vector3(0, 0.95f, 0), q); m.rig.flail = m.hit ? Mathf.Clamp01(1f - (m.ft - 0.8f) * 1.2f) : 1f;
    }

    // ---------- splinters and dust ----------
    struct Bit { public Transform t; public Vector3 v, w; } readonly List<Bit> splinters = new List<Bit>(); static Mesh chip; readonly List<(SpriteRenderer r, float[] s)> dust = new List<(SpriteRenderer, float[])>(); int dustAt; float shake;
    void Burst(Vector3 at, int n, float dz) { if (chip == null) chip = new LuminarHuntArt.Shape().Box(0xe8dcbc, Vector3.zero, new Vector3(0.035f, 0.035f, 0.3f)).Mesh("Splinter"); for (int i = 0; i < n; i++) { var t = LuminarHuntArt.Put("Splinter", transform, chip).transform; t.position = at; t.rotation = Random.rotation; t.localScale = new Vector3(Random.Range(0.6f, 1.6f), Random.Range(0.6f, 1.6f), Random.Range(0.3f, 2.7f)); splinters.Add(new Bit { t = t, v = new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(1f, 7f), Random.Range(-3.5f, 3.5f) + dz), w = Random.insideUnitSphere * 800f }); } }
    void Dust(Vector3 at, float size) { if (dust.Count < 40) { var g = new GameObject("Dust"); g.transform.SetParent(transform, false); var r = g.AddComponent<SpriteRenderer>(); r.sprite = LuminarHuntArt.Puff; dust.Add((r, new float[2])); dustAt = dust.Count - 1; } else dustAt = (dustAt + 1) % dust.Count; var d = dust[dustAt]; d.s[0] = 0f; d.s[1] = size; d.r.transform.position = at + new Vector3(Random.Range(-0.2f, 0.2f), 0, 0); }
    void TickBits(float dt)
    {
        for (int i = 0; i < splinters.Count; i++) { var s = splinters[i]; if (s.t == null) continue; s.v.y -= 9.8f * dt; s.t.position += s.v * dt; s.t.Rotate(s.w * dt, Space.Self); if (s.t.position.y < 0.03f) { var p = s.t.position; p.y = 0.03f; s.t.position = p; s.v = s.w = Vector3.zero; } splinters[i] = s; }
        var cam = UnityEngine.Camera.main; foreach (var (r, s) in dust) { s[0] += dt; float u = s[0] / 0.9f; r.color = new Color(0.85f, 0.75f, 0.58f, u >= 1f ? 0f : 0.34f * (1f - u)); if (u >= 1f) continue; r.transform.localScale = Vector3.one * (s[1] * (0.4f + u * 1.5f)); r.transform.position += Vector3.up * (0.35f * dt); if (cam != null) r.transform.rotation = cam.transform.rotation; }
    }

    // ---------- the cameras ---------- low behind him on the tilt's side, closing in as they meet; then out to the side, slowly
    Vector3 cp, cl;
    void LateUpdate()
    {
        var cam = UnityEngine.Camera.main; if (cam == null || B == null || phase == Phase.Off || phase == Phase.Pick || phase == Phase.Result) return; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), fov = 58f, gap = (float)B.gap; Vector3 w;
        if (phase == Phase.Ready) { float u = Mathf.SmoothStep(0f, 1f, pt / 2f); w = World(-3.4f + 3.8f * u, 1.3f + 1.6f * u, z1 + 2.6f - 6.1f * u); if (fresh) { cp = w; fresh = false; } cp = Vector3.Lerp(cp, w, 1f - Mathf.Exp(-9f * dt)); cl = World(0.5f * u, 1.9f - 0.1f * u, z1 + 0.3f + 9f * u); }
        else if (phase == Phase.Ride)
        {
            float near = Mathf.Clamp01((46f - gap) / 40f), k = Mathf.Clamp01((52f - gap) / 26f) * 0.86f; w = World(0.42f + 0.62f * near, 2.95f - 0.05f * near, z1 - 3.5f + 0.8f * near); w.y += Mathf.Abs(Mathf.Sin(me.horse.Phase * Mathf.PI * 2f)) * 0.05f * Mathf.Clamp01(v1 / 9f); cp.x = Mathf.Lerp(cp.x, w.x, 1f - Mathf.Exp(-6f * dt)); cp.y = Mathf.Lerp(cp.y, w.y, 1f - Mathf.Exp(-10f * dt)); cp.z = Mathf.Lerp(cp.z, w.z, 1f - Mathf.Exp(-22f * dt)); cl = Vector3.Lerp(World(0.7f, 1.75f, z1 + 12f), Target, k); fov = 58f - 34f * (float)B.low * Mathf.Clamp01((50f - gap) / 22f) * Mathf.Clamp((gap + 1f) / 4.5f, 0.3f, 1f);
        }
        else { bool over = B.last.foeFell; cp = World(over ? Lane * 2f + 3.0f + pt * 0.08f : -3.0f - pt * 0.08f, 1.15f + pt * 0.12f, hitZ + side * 1.5f - 0.2f); Man d = B.last.foeFell ? him : B.last.iFell ? me : null; w = d != null ? new Vector3(d.p.x, 1.75f - Mathf.Clamp01(pt - 0.35f) * 0.9f, d.p.z) : World(1.1f, 1.75f, hitZ); if (fresh) { cl = w; fresh = false; } cl = Vector3.Lerp(cl, w, 1f - Mathf.Exp(-5f * dt)); fov = 60f; }
        shake *= Mathf.Exp(-5f * dt); Vector3 jolt = new Vector3(Mathf.Sin(Time.unscaledTime * 61f), Mathf.Sin(Time.unscaledTime * 53f), 0) * (shake * 0.07f); cam.transform.position = cp + jolt; cam.transform.rotation = Quaternion.LookRotation(cl - cam.transform.position); cam.fieldOfView += (fov - cam.fieldOfView) * (1f - Mathf.Exp(-7f * dt));
    }
    float PerMetre() { var cam = UnityEngine.Camera.main; if (cam == null) return 100f; float d = Mathf.Max(1.5f, (Target - cam.transform.position).magnitude); return Mathf.Max(0.2f * Screen.height, Screen.height / (2f * d * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2f))); }

    // ---------- the end of it ----------
    void Finish()
    {
        if (HandBack(B.won, B.won ? B.last.foeFell : B.broke > 0)) return;
        phase = Phase.Result; pt = 9f; v1 = v2 = 0f; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; wonText = ""; var L = B.last; scroll = Vector2.zero;
        if (B.practice) { resultText = L.pts == 3 ? "It spun like a top. You're ready." : L.pts > 0 ? "You struck it. Put the ring on the middle, and let go when it turns gold." : "The quintain is unmoved. Keep the ring on the shield, and don't let go too soon."; return; }
        int n0 = Stars(); bool first = B.won && !Beat(foe); var got = new List<string>(); for (int i = 0; i < 3; i++) if (B.Star(i) && !Has(foe, i)) got.Add(R.Stars[i]); for (int i = 0; i < 3; i++) if (B.Star(i)) LuminarStory.SetFlag($"joust:star:{foe}:{i}"); int n = Stars(); sound.Play(B.won ? "win" : "lose", 0.75f); string name = B.f.name;
        if (B.won)
        {
            cheer = 1.4f; sound.Play("cheer", 0.9f); LuminarStory.SetFlag("joust:beat:" + foe); int gold = first ? B.f.gold : B.f.gold / 3, xp = first ? B.f.xp : B.f.xp / 3; if (knight != null) { LuminarProgress.AddGold(knight, gold); LuminarProgress.GainXp(knight, xp); }
            resultText = (L.foeFell ? $"{name} is down, and the lists are yours!" : $"You win it on the passes, {B.mine} to {B.his}.") + $"\n+{gold} gold, +{xp} XP";
            if (first) LuminarJournal.Write("joust:" + foe, "Stormgate", foe == 4 ? "I beat the Grand Champion in Stormgate's lists. The crowd carried me round the tilt on their shoulders. The heralds will be singing it for a week." : $"I beat {name} in the joust at Stormgate's lists, {B.mine} to {B.his}{(L.foeFell ? ", and put them in the sand" : "")}."); if (first && foe == 4) { LuminarStory.SetFlag("joust:champion"); resultText += "\nYou are the Champion of the Lists!"; }
        }
        else resultText = L.iFell ? $"{name} offers you a hand up. “Again, when you've your breath back.”" : B.mine == B.his ? "Level after six passes. The herald calls it even." : $"{name} wins it, {B.his} to {B.mine}.";
        if (got.Count > 0) wonText += "New star" + (got.Count > 1 ? "s" : "") + ": " + string.Join("; ", got) + "\n"; foreach (var q in R.Lances) if (q.stars > n0 && q.stars <= n) wonText += "Won: " + q.name + "\n"; foreach (var q in R.Cloths) if (q.stars > n0 && q.stars <= n) wonText += "Won: " + q.name + "\n"; if (R.Rank(n) != R.Rank(n0)) wonText += "The heralds call you " + R.Rank(n); if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }
    void End()
    {
        phase = Phase.Off; B = null; slow = 1f; Show(false); quintain.gameObject.SetActive(true); quintain.position = World(Lane * 2f, 0, 0); foreach (var s in splinters) if (s.t != null) Destroy(s.t.gameObject); splinters.Clear(); foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear(); if (orbit != null) orbit.enabled = true; var cam = UnityEngine.Camera.main; if (cam != null) cam.fieldOfView = 55f;
        if (knight != null) { if (knightReturn != null) LuminarGame.Place(knight, knightReturn.position, knightReturn.eulerAngles.y); if (knight.interactions != null) knight.interactions.ExternalLock = false; } Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    // ---------- the screens ----------
    static Texture2D white, ringTx, triTx; GUIStyle big, head, label, small, button, mid; static readonly Color Gold = new Color(0.86f, 0.68f, 0.30f);
    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }
    static void Draw(Texture2D t, Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, t); GUI.color = o; }
    void Styles()
    {
        if (big != null) return; white = Texture2D.whiteTexture; ringTx = new Texture2D(256, 256, TextureFormat.RGBA32, false); for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++) { float d = new Vector2(x - 127.5f, y - 127.5f).magnitude / 127.5f; ringTx.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(2.2f - Mathf.Abs(d - 0.94f) * 50f))); } ringTx.Apply(false);
        triTx = new Texture2D(64, 64, TextureFormat.RGBA32, false); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) triTx.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1f - y / 63f) * 31f - Mathf.Abs(x - 31.5f) + 1f))); triTx.Apply(false);
        big = new GUIStyle(GUI.skin.label) { fontSize = 50, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true }; head = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold }; head.normal.textColor = Gold; label = new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true, richText = true }; label.normal.textColor = new Color(0.95f, 0.91f, 0.82f); small = new GUIStyle(label) { fontSize = 18 }; mid = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 24 }; button = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true, richText = true };
    }
    void OnGUI()
    {
        if (phase == Phase.Off || LuminarMenu.IsOpen) return; Styles(); var keep = GUI.matrix; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f)); if (phase == Phase.Pick) DrawPick(); else if (phase == Phase.Result) DrawResult(); else DrawPass(); GUI.matrix = keep;
    }
    static string StarRow(int f) { string s = ""; for (int i = 0; i < 3; i++) s += Has(f, i) ? "★ " : "☆ "; return s; }
    void DrawPick()
    {
        Rect p = new Rect(260, 60, 1400, 960); Fill(p, new Color(0.13f, 0.085f, 0.05f, 0.96f)); Fill(new Rect(p.x, p.y, p.width, 4), Gold); int n = Stars(); GUI.Label(new Rect(p.x + 30, p.y + 16, 900, 40), "The Lists of Stormgate", head); GUI.Label(new Rect(p.x + 30, p.y + 52, p.width - 60, 34), $"{R.Rank(n)}   ·   {n} of 12 stars   ·   {LuminarGear.Count("joust:broken")} lances broken", label);
        for (int i = 0; i < R.Foes.Length; i++)
        {
            var f = R.Foes[i]; bool open = Open(i); Rect r = new Rect(p.x + 30, p.y + 96 + i * 88, p.width - 60, 80); Fill(r, new Color(0.24f, 0.16f, 0.10f)); Fill(new Rect(r.x, r.y, 9, r.height), LuminarCharger.Hex(f.col)); GUI.Label(new Rect(r.x + 26, r.y + 6, 600, 34), f.name, head); GUI.Label(new Rect(r.x + 26, r.y + 40, 860, 34), open ? f.says : $"Beat {R.Foes[i - 1].name} first.", small); if (i > 0) GUI.Label(new Rect(r.xMax - 370, r.y + 22, 130, 40), $"<color=#ffd860><size=28>{StarRow(i)}</size></color>", label);
            GUI.enabled = open; if (GUI.Button(new Rect(r.xMax - 210, r.y + 14, 190, 52), i == 0 ? "Practise" : "Ride!", button)) { Begin(i); GUI.enabled = true; return; } GUI.enabled = true;
        }
        float y = p.y + 544; GUI.Label(new Rect(p.x + 30, y, p.width - 60, 30), $"<color=#DDD2BA>Stars: {R.Stars[0].ToLower()}; {R.Stars[1].ToLower()}; {R.Stars[2].ToLower()}.</color>", small); y += 38; GUI.Label(new Rect(p.x + 30, y, 300, 34), "Your lance", head); int mine = Chosen("lance", 9), cloth = Chosen("cloth", 9); float w = (p.width - 60) / 4f;
        for (int i = 0; i < R.Lances.Length; i++) { var l = R.Lances[i]; GUI.enabled = n >= l.stars; GUI.backgroundColor = mine == i ? new Color(1f, 0.8f, 0.35f) : Color.white; if (GUI.Button(new Rect(p.x + 30 + i * w, y + 38, w - 8, 84), $"<b>{l.name}</b>\n<size=15>{(n >= l.stars ? l.note : l.stars + " stars")}</size>", button)) { Choose("lance", i); DressMe(); Show(false); } }
        y += 132; GUI.enabled = true; GUI.backgroundColor = Color.white; GUI.Label(new Rect(p.x + 30, y, 300, 34), "Your colours", head); w = (p.width - 60) / 6f;
        for (int i = 0; i < R.Cloths.Length; i++) { var c = R.Cloths[i]; Rect r = new Rect(p.x + 30 + i * w, y + 38, w - 8, 62); GUI.enabled = n >= c.stars; GUI.backgroundColor = cloth == i ? new Color(1f, 0.8f, 0.35f) : Color.white; if (GUI.Button(r, $"<size=16>{c.name}{(n >= c.stars ? "" : "\n" + c.stars + " stars")}</size>", button)) { Choose("cloth", i); DressMe(); Show(false); } Fill(new Rect(r.x, r.yMax + 3, r.width * 0.6f, 9), LuminarCharger.Hex(c.a)); Fill(new Rect(r.x + r.width * 0.6f, r.yMax + 3, r.width * 0.4f, 9), LuminarCharger.Hex(c.b)); }
        GUI.enabled = true; GUI.backgroundColor = Color.white; GUI.Label(new Rect(p.x + 30, p.yMax - 112, p.width - 300, 100), "<color=#DDD2BA><b>Spur</b>: Space (A) as the ring closes on the beat.  <b>Guard</b>: W and S (left stick): put your shield where his lance is aimed, high, level or low.  <b>Lance</b>: hold the left mouse button (RT) to lower it, bring the ring to the middle of his shield, and let go as you meet, when it turns gold.</color>", small); if (GUI.Button(new Rect(p.xMax - 250, p.yMax - 70, 220, 50), "Not today", button)) ClosePick();
    }
    void Bar(Rect r, string name, double seat, bool right) { GUI.Label(new Rect(r.x, r.y - 34, r.width, 32), name, new GUIStyle(label) { alignment = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft }); Fill(r, new Color(0.08f, 0.05f, 0.03f, 0.65f)); float w = r.width * (float)seat / 100f; Fill(new Rect(right ? r.xMax - w : r.x, r.y, w, r.height), seat > 60 ? new Color(0.42f, 0.77f, 0.41f) : seat > 30 ? new Color(0.91f, 0.72f, 0.24f) : new Color(0.88f, 0.35f, 0.24f)); }
    bool Screened(Vector3 at, out Vector2 p) { var cam = UnityEngine.Camera.main; p = default; if (cam == null) return false; var s = cam.WorldToScreenPoint(at); p = new Vector2(s.x / Screen.width * 1920f, (1f - s.y / Screen.height) * 1080f); return s.z > 0f; }
    void DrawPass()
    {
        float fix = Screen.height / 1080f / (Screen.width / 1920f);   // keeps rings round whatever the window's shape
        if (!B.practice) { Bar(new Rect(500, 52, 380, 14), "You", B.mySeat, false); Bar(new Rect(1040, 52, 380, 14), B.f.name, B.foeSeat, true); GUI.Label(new Rect(880, 14, 160, 60), $"<b><size=44>{B.mine} : {B.his}</size></b>", mid); GUI.Label(new Rect(860, 72, 200, 30), B.pass <= 3 ? $"Pass {B.pass} of 3" : "To break the tie", new GUIStyle(mid) { fontSize = 19 }); }
        if (Time.unscaledTime < callUntil) { var cs = new GUIStyle(big); cs.normal.textColor = new Color(0, 0, 0, 0.7f); GUI.Label(new Rect(263, 203, 1400, 90), call, cs); cs.normal.textColor = callCol; GUI.Label(new Rect(260, 200, 1400, 90), call, cs); GUI.Label(new Rect(260, 286, 1400, 80), sub, new GUIStyle(mid) { fontSize = 28 }); } if (phase == Phase.After) return; bool ride = phase == Phase.Ride;
        if (!ride || B.CanSpur)   // the spur: a ring closing on the beat
        { float u = ride ? 1f - (float)B.BeatAt : 1f, r = 90f, o = r * (1f + u * 0.9f); var c = new Vector2(250, 850); Draw(LuminarHuntArt.Puff.texture, new Rect(c.x - 130 * fix, c.y - 130, 260 * fix, 260), spurGlow > 0f ? (spurHow == 2 ? new Color(1f, 0.85f, 0.38f, 0.9f) : spurHow == 1 ? new Color(0.43f, 0.7f, 0.35f, 0.8f) : new Color(0.4f, 0.4f, 0.4f, 0.8f)) : new Color(0.3f, 0.18f, 0.08f, 0.7f)); Draw(ringTx, new Rect(c.x - r * fix, c.y - r, 2 * r * fix, 2 * r), new Color(1f, 0.94f, 0.8f, 0.8f)); Draw(ringTx, new Rect(c.x - o * fix, c.y - o, 2 * o * fix, 2 * o), new Color(1f, 0.85f, 0.38f, ride ? 1f - u * 0.6f : 0.3f)); GUI.Label(new Rect(c.x - 100, c.y - 30, 200, 60), "<b>SPUR</b>\nSpace / A", mid); }
        else if (!B.practice) for (int g = 2; g >= 0; g--) { Rect r = new Rect(130, 740 + (2 - g) * 88, 230, 78); Fill(r, guard == g ? new Color(1f, 0.85f, 0.38f, 0.95f) : new Color(0.14f, 0.28f, 0.6f, 0.5f)); GUI.Label(r, g == 2 ? "High" : g == 1 ? "Level" : "Low", new GUIStyle(mid) { normal = { textColor = guard == g ? new Color(0.16f, 0.1f, 0.02f) : Color.white } }); }
        GUI.Label(new Rect(1420, 930, 440, 70), B.let != null ? "Driven home!" : hold ? (B.gap < 9 ? "<b>LET GO</b> as you meet" : "Aim at the boss of his shield") : "Hold the left button (RT) to lower your lance", mid);
        if (ride && B.low > 0.35 && Screened(Ring, out Vector2 at)) { string wh = B.Where(); bool gold = B.gap <= R.GoldFar; Color c = wh == "miss" ? Color.white : wh == "shield" ? new Color(0.56f, 0.88f, 0.54f) : new Color(1f, 0.82f, 0.24f); float r = 24f, o = r + Mathf.Clamp(((float)B.gap - 2.75f) / 26f, 0f, 1.4f) * 220f; Draw(ringTx, new Rect(at.x - r * fix, at.y - r, 2 * r * fix, 2 * r), c); Draw(ringTx, new Rect(at.x - o * fix, at.y - o, 2 * o * fix, 2 * o), gold ? new Color(1f, 0.82f, 0.24f) : new Color(1, 1, 1, 0.9f)); Fill(new Rect(at.x - 3 * fix, at.y - 3, 6 * fix, 6), c); }
        int tell = ride ? B.Tell : -1; if (tell >= 0 && Screened(him.rig.transform.position + Vector3.up * 1.85f, out at)) { float k = 26f * (1f + Mathf.Clamp((30f - (float)B.gap) / 60f, 0f, 0.5f)), ty = Mathf.Max(150f, at.y - 30f); Rect r = new Rect(at.x - k * fix, ty - k, 2 * k * fix, 2 * k); Color c = new Color(1f, 0.35f, 0.24f); if (tell == 1) Fill(new Rect(r.x, ty - k * 0.3f, r.width, k * 0.6f), c); else Draw(triTx, tell == 2 ? r : new Rect(r.x, r.yMax, r.width, -r.height), c); }
    }
    void DrawResult()
    {
        Rect p = new Rect(510, 250, 900, 520); Fill(p, new Color(0.13f, 0.085f, 0.05f, 0.95f)); Fill(new Rect(p.x, p.y, p.width, 4), Gold); GUI.Label(new Rect(p.x + 30, p.y + 20, p.width - 60, 40), B.practice ? "The quintain" : B.won ? "Victory!" : "Bested", head); GUI.Label(new Rect(p.x + 30, p.y + 72, p.width - 60, 130), resultText, new GUIStyle(label) { fontSize = 25 }); if (!B.practice) GUI.Label(new Rect(p.x + 30, p.y + 204, 300, 46), $"<color=#ffd860><size=36>{StarRow(foe)}</size></color>", label); GUI.Label(new Rect(p.x + 30, p.y + 256, p.width - 60, 160), $"<color=#ffe27a>{wonText}</color>", label);
        if (GUI.Button(new Rect(p.x + 30, p.yMax - 82, 200, 56), "Ride again", button)) { int f = foe; End(); Begin(f); return; } if (foe < 4 && (B.practice || B.won) && GUI.Button(new Rect(p.x + 240, p.yMax - 82, 250, 56), R.Foes[foe + 1].name, button)) { int f = foe + 1; End(); Begin(f); return; }
        if (GUI.Button(new Rect(p.x + 500, p.yMax - 82, 170, 56), "The lists", button)) { End(); OpenPick(); return; } if (GUI.Button(new Rect(p.x + 680, p.yMax - 82, 190, 56), "Leave", button)) End();
    }
}
