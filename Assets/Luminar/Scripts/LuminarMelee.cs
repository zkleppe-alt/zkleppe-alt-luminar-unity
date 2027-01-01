using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using D = LuminarDuelRules;
using R = LuminarMeleeRules;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The melee: you and two friends against a company, in the same ring as the duel. The rules are in LuminarMeleeRules (and the
// phone's version in Web/melee plays the same); the fighters are LuminarDuelist's. Wynn, by the ring's gate, opens its page.
// Cuts, guards and the step back are the duel's keys. New ones:
//   NEXT   E, or the right mouse button (X): turn to another foe.
//   RALLY  R (Y), when it's full.
public sealed class LuminarMelee : MonoBehaviour, ILuminarTalk
{
    public LuminarRig[] rigs; public Transform[] crowd; public Transform knightReturn;   // rigs: you, two friends, then five foes. This object stands at the ring's middle, its floor
    enum Phase { Off, Pick, Ready, Fight, After, Result } Phase phase; R.Melee B; int side; float pt, slow = 1f, hold, cheer, noise, angle, sweep = 1f, hurt, shake; bool fresh, winded;
    readonly List<LuminarDuelist> men = new List<LuminarDuelist>(); LuminarKnight knight; LuminarOrbit orbit; readonly List<Renderer> hidden = new List<Renderer>(); readonly System.Random rnd = new System.Random(); float[] crowdY; string resultText = "", wonText = ""; LuminarDuelSound sound;
    string call = "", sub = "", tip = ""; Color callCol; float callUntil, tipUntil; int lesson, guard = -1; Vector2 flick; bool flicking, stickOut;
    public static bool Running { get; private set; }
    static readonly Color Cream = new Color(1f, 0.95f, 0.8f), Bright = new Color(1f, 0.89f, 0.48f), Sore = new Color(1f, 0.6f, 0.48f), Friend = new Color(0.42f, 0.71f, 1f), Foe = new Color(1f, 0.42f, 0.29f);

    static HashSet<string> F => LuminarStory.Flags;
    static bool Beat(int i) => i > 0 && F.Contains("melee:beat:" + i); static bool Open(int i) => i <= 1 || Beat(i - 1); static bool Has(int f, int i) => F.Contains($"melee:star:{f}:{i}") || (i == 0 && Beat(f));
    static int Stars() { int n = 0; for (int f = 1; f < R.Sides.Length; f++) for (int i = 0; i < 3; i++) if (Has(f, i)) n++; return n; }
    static int Chosen(string what, int many, int other = 0) { foreach (var f in F) if (f.StartsWith(what + "=") && int.TryParse(f.Substring(what.Length + 1), out int i) && i >= 0 && i < many) return i; return other; }
    static void Choose(string what, int i) { LuminarStory.ClearFlags(what + "="); LuminarStory.SetFlag(what + "=" + i); }
    static int FriendA => Chosen("melee:friendA", R.Friends.Length, 0); static int FriendB => Chosen("melee:friendB", R.Friends.Length, 1);
    static (string a, string b) Colours(int banner) { var q = R.Banners[banner]; if (q.a != "") return (q.a, q.b); var c = LuminarJoustRules.Cloths[Chosen("joust:cloth", LuminarJoustRules.Cloths.Length)]; return (c.a, c.b); }
    static D.Crest Crest(string id) { foreach (var c in D.Crests) if (c.id == id) return c; return null; } static readonly int[] Kit = { 0, 1, 2, 0 }, CapSword = { 0, 0, 2, 1, 3 }; static readonly string[] FriendCrest = { "cross", "star", "chevron", "anchor" };

    void Start()
    {
        if (crowd != null) { crowdY = new float[crowd.Length]; for (int i = 0; i < crowd.Length; i++) crowdY[i] = crowd[i].localPosition.y; } sound = gameObject.AddComponent<LuminarDuelSound>(); sound.tuneName = "shoulder-to-shoulder";
        if (rigs == null || rigs.Length < 8) { Debug.LogWarning("[Luminar] The melee has no fighters: rebuild menu 31."); enabled = false; return; }
        for (int i = 0; i < rigs.Length; i++) { LuminarSuit.Dress(rigs[i], i == 0 ? null : i == 1 ? "argent" : i == 2 ? "stormward" : "gideon"); var d = new LuminarDuelist(rigs[i], transform, i < 3 ? new Color(0.8f, 0.92f, 1f) : new Color(1f, 0.6f, 0.4f)); int k = i; d.onStep = p => { Dust(p + Vector3.up * 0.08f, 0.45f); if (k == 0 && phase != Phase.Off) sound.Play("step", 0.2f); }; d.onLand = () => { sound.Play("fall", Loud(d)); Dust(d.body, 1.9f); shake = Mathf.Max(shake, 0.3f); }; d.onDrop = () => sound.Play("clash", 0.25f * Loud(d), 0.8f); men.Add(d); d.Arm(D.Swords[0], "#24489a", "#e0b040", null); d.Show(false); }
    }
    float Loud(LuminarDuelist d) => Mathf.Clamp(1.15f - (d.pos - men[0].pos).magnitude / 7f, 0.2f, 1f);
    LuminarDuelist this[int i] => men[i < 0 ? 0 : i];

    // ---------- Wynn ----------
    public void Talk(LuminarInteractor actor)
    {
        if (phase != Phase.Off || men.Count == 0 || LuminarDuel.Running) return; knight = actor != null ? actor.GetComponent<LuminarKnight>() : LuminarKnight.Main; if (knight == null) return;
        actor.Say("Wynn", new[] { Beat(4) ? "We beat the King's Guard. WE beat the King's GUARD. I've told everyone. Twice. Who's next?" : "You're the one who's been fighting Godric's lot? Good. Tobin and I need a third.", "It's not like the duel. Don't stand there admiring one fellow while his friend walks round behind you. And if one of us goes down, call a rally and get us up!" }, OpenPick);
    }
    void OpenPick() { phase = Phase.Pick; Running = true; if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    void ClosePick() { phase = Phase.Off; Running = false; if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

    // ---------- the tournament ---------- a match arranged by LuminarTourney: against a rival's company, no career and no purse, and then back to him: won, and whether in style (or, losing, with a good showing)
    R.Side drawn; System.Action<bool, bool> onDone;
    public void Enter(LuminarKnight who, R.Side against, System.Action<bool, bool> done) { if (phase != Phase.Off || who == null || men.Count == 0) return; knight = who; drawn = against; onDone = done; if (knight.interactions != null) knight.interactions.ExternalLock = true; Running = true; Begin(-1); }
    bool HandBack(bool won, bool extra) { if (onDone == null) return false; var d = onDone; onDone = null; drawn = null; End(); d(won, extra); return true; }

    // ---------- a battle ----------
    void Begin(int which)
    {
        side = which; int fa = FriendA, fb = FriendB == FriendA ? (FriendA + 1) % 2 : FriendB, mine = Chosen("duel:sword", D.Swords.Length); B = new R.Melee(which < 0 ? drawn : R.Sides[which], mine, fa, fb, () => rnd.NextDouble()); orbit = knight.orbit; if (orbit != null) orbit.enabled = false; hidden.Clear(); foreach (var r in knight.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
        var c = Colours(Chosen("melee:banner", R.Banners.Length)); var s = B.f; for (int i = 0; i < men.Count; i++) { bool on = i < B.men.Count; men[i].Show(on); if (!on) continue; var m = B.men[i]; if (i > 2) LuminarSuit.Dress(rigs[i], m.cap && s.id == "guard" ? "champion" : m.cap && s.id == "violet" ? "argent" : LuminarSuits.Of(s.id)); if (i == 0) men[i].Arm(D.Swords[mine], c.a, c.b, D.Crests[Chosen("duel:crest", D.Crests.Length - 1)]); else if (i < 3) { int f = i == 1 ? fa : fb; men[i].Arm(D.Swords[Kit[f]], c.a, c.b, Crest(FriendCrest[f])); } else men[i].Arm(D.Swords[!m.cap ? 0 : which < 0 ? 1 : CapSword[which]], m.cap ? s.second : s.col, m.cap ? s.col : s.second, Crest(s.crest)); }
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; phase = Phase.Ready; pt = 0f; slow = 1f; hold = 0f; guard = -1; fresh = true; flicking = winded = false; angle = 0f; sweep = Random.value < 0.5f ? 1f : -1f; lesson = 0; for (int i = 0; i < B.men.Count; i++) men[i].fallen = false; Place(); for (int i = 0; i < B.men.Count; i++) men[i].Stand();
        Call(s.name, s.says, Cream, 2.6f); Tip(B.practice ? Lessons[0] : which == 1 ? "Strike the ones busy with your friends: they can't see you coming." : "", 8f); sound.Play("fanfare", 0.6f);
    }
    // the rules' ring is measured like the browser's (its x is our -x)
    Vector3 At(R.Man m) => transform.position + new Vector3(-(float)m.x, 0, (float)m.z); static float Turn(double yaw) => -(float)yaw * Mathf.Rad2Deg;
    void Place() { for (int i = 0; i < B.men.Count; i++) if (!men[i].fallen) { men[i].pos = At(B.men[i]); men[i].yaw = Turn(B.men[i].yaw); } }
    void Call(string a, string b, Color c, float secs) { call = a; sub = b; callCol = c; callUntil = Time.unscaledTime + secs; } void Tip(string s, float secs) { tip = s; tipUntil = Time.unscaledTime + secs; }
    static readonly string[] Lessons = { "Flick the left button (arrow keys, right stick) to cut at the man you're facing (the yellow bar), where his little blue shield isn't.", "E or the right button (X) turns you to another. One who's busy with your friend can't see you coming: hit him!", "Now hold a guard (W, A, S) to match a mark. You'll turn to meet whoever is about to strike you, from any side.", "Your rally's full! R (Y): friends heal, the fallen get up, and foes near you reel.", "That's all of it. Put them both down!" };
    void Learn(int n) { if (B != null && B.practice && lesson == n) { lesson++; if (lesson == 3) B.rally = 100; Tip(Lessons[lesson], 90f); } }
    void Practise() { bool again = false; foreach (var m in B.men) { if (m.Down) continue; if (m.team == 1 && lesson < 4 && m.b.hp < 20) { m.b.hp = m.b.max; again = true; } if (m.team == 0 && m.b.hp < 20) { m.b.hp = m.b.max; if (m.i == 0) again = true; } } if (again) Call("Good. Again, from fresh.", "", Bright, 1.6f); }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); Running = phase != Phase.Off; cheer *= Mathf.Exp(-0.7f * dt); noise += (Mathf.Clamp01(cheer + (phase == Phase.Fight ? 0.12f : 0f)) - noise) * Mathf.Min(1f, dt * 5f); hurt *= Mathf.Exp(-4f * dt); if (Running && crowd != null && crowdY != null) for (int i = 0; i < crowd.Length; i++) { var p = crowd[i].localPosition; p.y = crowdY[i] + Mathf.Max(0f, Mathf.Sin(Time.time * (2f + noise * 7f) + i * 1.7f)) * (0.03f + noise * 0.26f); crowd[i].localPosition = p; }
        sound.Tick(Running, phase == Phase.Fight, noise, dt); TickBits(dt * slow); if (phase == Phase.Off) return; var kb = Keyboard.current; var pad = Gamepad.current; if (phase == Phase.Pick) { if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) ClosePick(); return; }
        pt += dt; if (hold > 0f) hold -= dt; else slow = Mathf.Min(1f, slow + dt * 6f); float g = dt * slow;
        if (phase == Phase.Ready && pt > 2.8f) { phase = Phase.Fight; pt = 0f; sound.Play("ready", 0.4f); Call("Fight!", "", Cream, 0.6f); }
        else if (phase == Phase.Fight)
        {
            Hands(kb, pad); B.Tick(g, guard); foreach (var h in B.men) { var d = men[h.i]; if (h.b.st != D.St.Open) d.puffed = false; if (h.i > 0 && h.b.st == D.St.Cut && !h.b.hit) { if (!d.said && h.b.w - h.b.t < 0.15) { d.said = true; d.stop = false; sound.Play("swish", h.at == 0 ? 0.5f : 0.18f * Loud(d), h.b.crush ? 0.7f : 0.9f); } } else d.said = false; }
            if (B.log.Count > 0 || B.over) Events();   // (it can end with no blow struck: you down, and no friend left to pull you up)
             if (B.practice && !B.over) Practise();
        }
        else if (phase == Phase.After) { B.Tick(g, -1); if (pt > 5f) Finish(); }
        Place(); for (int i = 0; i < B.men.Count; i++) { var m = B.men[i]; men[i].mood = phase == Phase.Ready && pt > 0.3f && pt < 1.7f ? "salute" : (phase == Phase.After && pt > 0.8f || phase == Phase.Result) && (m.team == 0) == B.won && !m.Down ? "cheer" : ""; men[i].Tick(m.b, g); }
    }
    void Hands(Keyboard kb, Gamepad pad)
    {
        int g = -1; if (kb != null) { if (kb.wKey.isPressed) g = 2; else if (kb.sKey.isPressed) g = 0; else if (kb.aKey.isPressed || kb.dKey.isPressed) g = 1; if (kb.upArrowKey.wasPressedThisFrame) B.Cut(2); if (kb.downArrowKey.wasPressedThisFrame) B.Cut(0); if (kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) B.Cut(1); if (kb.spaceKey.wasPressedThisFrame) Back(); if (kb.eKey.wasPressedThisFrame) B.Next(); if (kb.rKey.wasPressedThisFrame) B.Call(); }
        if (pad != null) { Vector2 l = pad.leftStick.ReadValue(), r = pad.rightStick.ReadValue(); if (g < 0 && l.magnitude > 0.5f) g = Line(l); if (!stickOut && r.magnitude > 0.6f) { stickOut = true; B.Cut(Line(r)); } else if (r.magnitude < 0.35f) stickOut = false; if (pad.buttonSouth.wasPressedThisFrame) Back(); if (pad.buttonWest.wasPressedThisFrame) B.Next(); if (pad.buttonNorth.wasPressedThisFrame) B.Call(); }
        var mouse = Mouse.current; if (mouse != null) { if (mouse.rightButton.wasPressedThisFrame) B.Next(); if (mouse.leftButton.wasPressedThisFrame) { flicking = true; flick = Vector2.zero; } if (flicking) { flick += mouse.delta.ReadValue(); if (flick.magnitude > 22f) { flicking = false; B.Cut(Line(flick)); } else if (!mouse.leftButton.isPressed) { flicking = false; B.Cut(1); } } } guard = g;
    }
    static int Line(Vector2 v) => Mathf.Abs(v.y) > Mathf.Abs(v.x) * 0.9f ? (v.y > 0f ? 2 : 0) : 1; void Back() { if (B.StepBack()) sound.Play("step", 0.7f); }

    // ---------- what just happened ----------
    void Events()
    {
        foreach (var o in B.log)
        {
            LuminarDuelist a = this[o.a], d = this[o.d]; var dm = o.d >= 0 ? B.men[o.d] : null; var am = o.a >= 0 ? B.men[o.a] : null; bool mine = o.a == 0, me = o.d == 0, near = mine || me; float v = near ? 1f : 0.45f * Loud(d);
            switch (o.e)
            {
                case "swish": a.stop = false; sound.Play("swish", 0.4f); if (am.b.soft) { sound.Play("breath", 0.4f); if (!winded) { winded = true; Tip("You're out of breath! Block or wait a moment, and it comes back.", 6f); } } break;
                case "tell": a.said = false; if (o.crush) sound.Play("crush", 0.5f); break; case "mark": sound.Play("step", 0.4f, 1.4f); Learn(1); break; case "puffed": a.puffed = true; break;
                case "miss": if (me) { cheer = Mathf.Max(cheer, o.crush ? 0.6f : 0.2f); if (o.crush) { sound.Play("shield", 0.5f, 0.6f); Dust(new Vector3(a.tip.x, transform.position.y + 0.1f, a.tip.z), 1.8f); } } break;
                case "parry": a.stop = true; Sparks(d.shield.position, 26, 4.4f, new Color(1f, 0.85f, 0.45f), 1.7f); sound.Play("parry", 0.95f); d.jolt = 1f; a.rock = 0.35f; a.puffed = false; hold = 0.26f; slow = 0.25f; shake = 0.4f; Call("Parried!", "", Bright, 0.8f); cheer = Mathf.Max(cheer, 0.7f); sound.Play("cheer", 0.3f); Learn(2); break;
                case "block": case "broken": a.stop = true; Sparks(d.shield.position, near ? 8 : 3, 2.4f, new Color(1f, 0.85f, 0.45f), near ? 0.7f : 0.45f); sound.Play("shield", 0.65f * v); sound.Play("clash", 0.28f * v); d.jolt = 0.8f; if (near) shake = Mathf.Max(shake, 0.16f); if (o.e == "broken") { d.puffed = true; if (near) Call(me ? "Your guard is broken!" : "His guard is broken!", "", me ? Sore : Bright, 1f); } if (me) Learn(2); break;
                case "hit":
                    Sparks(Vector3.Lerp(a.tip, d.rig.chest.position, 0.35f), near ? 11 : 3, 3f, me ? new Color(1f, 0.4f, 0.25f) : new Color(1f, 0.95f, 0.7f), (o.open || o.behind ? 1.3f : 0.9f) * (near ? 1f : 0.6f)); sound.Play("hit", (o.crush || o.open ? 1f : 0.75f) * v); d.rock = Mathf.Min(1f, 0.35f + (float)o.dmg / 40f); if (near) { hold = o.open || o.crush || o.behind ? 0.09f : 0.05f; slow = 0.08f; shake = Mathf.Max(shake, me ? 0.5f + (float)o.dmg / 60f : 0.28f); }
                    if (mine) { cheer = Mathf.Max(cheer, 0.3f); Learn(0); if (o.behind) Call("From behind!", "", Bright, 0.7f); else if (am.b.chain == 3) Call("Three in a flow!", "", Bright, 0.7f); } if (me) { hurt = 1f; if (o.crush) { Tip("A red mark can't be blocked. Step back!", 6f); sound.Play("gasp", 0.6f); } } break;
                case "ready": sound.Play("ready", 0.5f); if (!B.practice) Call("Rally!", "", Bright, 0.9f); break;
                case "rally": sound.Play("rally", 1f); Call("To me! To me!", "", Bright, 1.4f); cheer = 1.3f; sound.Play("cheer", 0.6f); hold = 0.5f; slow = 0.35f; for (int i = 0; i < 16; i++) Dust(men[0].pos + Quaternion.Euler(0, i * 22.5f, 0) * new Vector3(0, 0.15f, 2.2f), 1.3f); Sparks(men[0].pos + Vector3.up * 1.6f, 24, 6f, new Color(1f, 0.85f, 0.4f), 3f); Learn(3); break;
                case "rise": d.pos = At(dm); d.yaw = Turn(dm.yaw); d.Stand(); Dust(d.pos + Vector3.up * 0.2f, 1.8f); if (me) Call(am.name + " pulls you up!", "Stay up this time", Bright, 1.8f); else Call(dm.name + " is up again!", "", Bright, 1.2f); break;
                case "fall":
                    Vector3 away = d.pos - a.pos; away.y = 0f; d.Fall(away.sqrMagnitude > 0.01f ? away.normalized : -d.rig.transform.forward);
                    if (dm.team == 1) { cheer = Mathf.Max(cheer, mine ? 1.2f : 0.7f); sound.Play("cheer", mine ? 0.8f : 0.4f); if (!B.over) Call(dm.cap ? dm.name + " is down!" : mine ? "Down he goes!" : am.name + " puts one down!", "", Bright, 1.2f); if (mine) { hold = 0.25f; slow = 0.2f; LuminarGear.Add("melee:downs"); } }
                    else { sound.Play("gasp", 0.8f); if (!B.over) Call(me ? "You're down!" : dm.name + " is down!", me ? "Hold on..." : "A rally would get " + (dm.name == "Wynn" ? "her" : "him") + " up", Sore, 2f); if (me) { hold = 0.6f; slow = 0.2f; } } break;
            }
        }
        B.log.Clear(); if (!B.over || phase != Phase.Fight) return; phase = Phase.After; pt = 0f; hold = 1f; slow = 0.18f; Tip("", 0f); Call(B.won ? "The ring is yours!" : "The day is lost", B.won ? "" : "But nobody's hurt that a hot supper won't mend", B.won ? Bright : Sore, 3.4f); cheer = B.won ? 1.5f : 0.4f; if (B.won) sound.Play("cheer", 1f);
    }

    // ---------- sparks and dust ----------
    sealed class Mote { public SpriteRenderer r; public Vector3 v; public float t = 9f, life, size, grow, fall; public Color c; } readonly List<Mote> motes = new List<Mote>(); int moteAt;
    Mote Next() { if (motes.Count < 140) { var g = new GameObject("Mote"); g.transform.SetParent(transform, false); var r = g.AddComponent<SpriteRenderer>(); r.sprite = LuminarHuntArt.Puff; motes.Add(new Mote { r = r }); return motes[motes.Count - 1]; } moteAt = (moteAt + 1) % motes.Count; return motes[moteAt]; }
    void Mint(Vector3 at, Vector3 v, float life, float size, float grow, float fall, Color c) { var m = Next(); m.r.transform.position = at; m.v = v; m.t = 0f; m.life = life; m.size = size; m.grow = grow; m.fall = fall; m.c = c; }
    void Dust(Vector3 at, float size) => Mint(at, Vector3.up * 0.35f, 0.9f, size * 0.4f, size * 1.5f, 0f, new Color(0.85f, 0.75f, 0.58f, 0.34f));
    void Sparks(Vector3 at, int n, float speed, Color c, float flash) { for (int i = 0; i < n; i++) { Vector3 v = Random.insideUnitSphere; v.y += 0.3f; Mint(at, v * speed * Random.Range(0.6f, 1.5f), 0.45f, 0.07f, -0.05f, 9f, c); } Mint(at, Vector3.zero, 0.16f, flash * 0.6f, flash * 0.8f, 0f, new Color(c.r, c.g, c.b, 0.9f)); }
    void TickBits(float dt) { var cam = UnityEngine.Camera.main; foreach (var m in motes) { m.t += dt; float u = m.t / Mathf.Max(0.01f, m.life); if (u >= 1f) { if (m.r.enabled) m.r.enabled = false; continue; } m.r.enabled = true; m.v.y -= m.fall * dt; var tr = m.r.transform; tr.position += m.v * dt; tr.localScale = Vector3.one * Mathf.Max(0.01f, m.size + m.grow * u); var c = m.c; c.a *= 1f - u; m.r.color = c; if (cam != null) tr.rotation = cam.transform.rotation; } }

    // ---------- the camera ---------- over your shield shoulder, turning with your mark; a sweep over both sides first; round the winners last
    Vector3 cp, cl;
    void LateUpdate()
    {
        var cam = UnityEngine.Camera.main; if (cam == null || B == null || phase == Phase.Off || phase == Phase.Pick || phase == Phase.Result) return; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), k = 9f; var m = B.men[0]; Vector3 p = men[0].pos, c = transform.position, w, look; if (phase != Phase.After && !m.Down) { float want = men[0].yaw; if (m.tgt >= 0) { Vector3 to = men[m.tgt].pos - p; if (to.sqrMagnitude > 0.01f) want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; } angle = Mathf.LerpAngle(angle, want, 1f - Mathf.Exp(-4.5f * dt)); }
        var q = Quaternion.Euler(0, angle, 0); Vector3 d = q * Vector3.forward, l = q * Vector3.left, over = p - d * 3f + l * 1.75f + Vector3.up * 2.6f, on = p + d * 1.9f + Vector3.up * 1.12f;
        if (phase == Phase.Ready) { float u = Mathf.SmoothStep(0f, 1f, pt / 2.7f), a = (1f - u) * 1.9f * sweep, r = 9f * (1f - u); w = Vector3.Lerp(c + new Vector3(Mathf.Sin(a) * r, 2.4f, -Mathf.Cos(a) * r), over, u); look = Vector3.Lerp(c + Vector3.up * 1.1f, on, u); k = 12f; }
        else if (phase == Phase.After) { var g = Quaternion.Euler(0, men[0].yaw + (pt * 0.28f * sweep + 0.6f) * Mathf.Rad2Deg, 0); Vector3 at = B.won ? p : c; w = at + g * new Vector3(0, 1.5f, 3.6f); look = at + Vector3.up * 1.15f; k = 3f; }
        else if (m.Down) { w = p - d * 3.2f + l * 1.6f + Vector3.up * 2.6f; look = men[0].body; k = 4f; } else { w = over; look = on; }
        if (fresh) { cp = w; cl = look; fresh = false; } float kk = 1f - Mathf.Exp(-k * dt); cp = Vector3.Lerp(cp, w, kk); cl = Vector3.Lerp(cl, look, kk); shake *= Mathf.Exp(-7f * dt); cam.transform.position = cp + new Vector3(Mathf.Sin(Time.unscaledTime * 71f), Mathf.Sin(Time.unscaledTime * 57f), 0) * (shake * 0.07f); cam.transform.rotation = Quaternion.LookRotation(cl - cam.transform.position); cam.fieldOfView += (52f - cam.fieldOfView) * (1f - Mathf.Exp(-7f * dt));
        for (int i = 1; i < B.men.Count; i++) { Vector3 o = men[i].pos - p; bool close = phase == Phase.Fight && !men[i].fallen && Vector3.Dot(o, d) < 0.35f && Vector3.Dot(o, l) > -1.1f && (cam.transform.position - men[i].pos - Vector3.up * 1.6f).magnitude < 4.2f; men[i].Veil(close); }   // whoever stands between you and the camera is left as a shadow
    }

    // ---------- the end of it ----------
    void Finish()
    {
        if (HandBack(B.won, B.won ? B.falls == 0 : B.downs > 1)) return;
        phase = Phase.Result; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; wonText = ""; var f = B.f; if (B.practice) { resultText = "“That's how it's done. Look out for each other, and the rest looks after itself.”"; return; }
        int n0 = Stars(); bool first = B.won && !Beat(side); var got = new List<string>(); for (int i = 0; i < 3; i++) if (B.Star(i)) { if (!Has(side, i)) got.Add(R.Stars[i]); LuminarStory.SetFlag($"melee:star:{side}:{i}"); } int n = Stars(); sound.Play(B.won ? "win" : "lose", 0.75f); string beside = ""; for (int i = 1; i < 3; i++) if (!B.men[i].Down) beside += (beside == "" ? "" : " and ") + B.men[i].name;
        if (B.won)
        {
            LuminarStory.SetFlag("melee:beat:" + side); int gold = first ? f.gold : f.gold / 3, xp = first ? f.xp : f.xp / 3; if (knight != null) { LuminarProgress.AddGold(knight, gold); LuminarProgress.GainXp(knight, xp); } resultText = $"{f.name} yield. You put down {B.downs} of their {f.men}{(beside != "" ? ", with " + beside + " still standing beside you" : "")}.\n+{gold} gold, +{xp} XP";
            if (first) LuminarJournal.Write("melee:" + side, "Stormgate", side == 4 ? "Three of us stood against the King's Guard in the ring at Stormgate, and when the dust came down we were the ones still on our feet. A threefold cord is not quickly broken." : $"We beat {f.name} in the melee at Stormgate, three against {f.men}."); if (first && side == 4) { LuminarStory.SetFlag("melee:champion"); resultText += "\nThe finest company in Stormgate!"; }
        }
        else resultText = $"{f.name} hold the ring. {B.men[1].name}'s already asking when you'll all try again.";
        if (got.Count > 0) wonText += "New star" + (got.Count > 1 ? "s" : "") + ": " + string.Join("; ", got) + "\n"; foreach (var q in R.Friends) if (q.stars > n0 && q.stars <= n) wonText += q.name + " will fight beside you\n"; foreach (var q in R.Banners) if (q.stars > n0 && q.stars <= n) wonText += "Won: the banner of " + q.name.ToLower() + "\n"; if (R.Rank(n) != R.Rank(n0)) wonText += "The heralds call you " + R.Rank(n); if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }
    void End()
    {
        phase = Phase.Off; Running = false; B = null; slow = 1f; foreach (var m in men) { m.Veil(false); m.Show(false); } foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear(); if (orbit != null) orbit.enabled = true; var cam = UnityEngine.Camera.main; if (cam != null) cam.fieldOfView = 55f;
        if (knight != null) { if (knightReturn != null) LuminarGame.Place(knight, knightReturn.position, knightReturn.eulerAngles.y); if (knight.interactions != null) knight.interactions.ExternalLock = false; } Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    // ---------- the screens ----------
    static Texture2D white, ringTx, triTx, shieldTx, starTx; GUIStyle big, head, label, small, button, mid; static readonly Color Gold = new Color(0.86f, 0.68f, 0.30f);
    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }
    static void Draw(Texture2D t, Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, t); GUI.color = o; }
    static Texture2D Paint(int n, System.Func<float, float, Color> f) { var t = new Texture2D(n, n, TextureFormat.RGBA32, false); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) t.SetPixel(x, y, f((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f)); t.Apply(false); return t; }   // -1..1, up is +
    void Styles()
    {
        if (big != null) return; white = Texture2D.whiteTexture; ringTx = Paint(256, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(2.8f - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.92f) * 50f))); triTx = Paint(64, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(((1f - y) * 0.5f - Mathf.Abs(x)) * 24f)));
        shieldTx = Paint(64, (x, y) => { float half = y > 0f ? 0.72f : 0.72f * Mathf.Sqrt(Mathf.Max(0f, 1f + y / 0.95f)), e = Mathf.Min(half - Mathf.Abs(x), 0.85f - y); return e < 0f ? Color.clear : e < 0.16f ? Color.white : new Color(0.16f, 0.35f, 0.75f, 0.9f); }); starTx = Paint(64, (x, y) => new Color(1, 1, 1, Mathf.Clamp01((0.72f + 0.2f * Mathf.Cos(Mathf.Atan2(y, x) * 8f) - Mathf.Sqrt(x * x + y * y)) * 20f)));
        big = new GUIStyle(GUI.skin.label) { fontSize = 50, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true }; head = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold }; head.normal.textColor = Gold; label = new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true, richText = true }; label.normal.textColor = new Color(0.95f, 0.91f, 0.82f); small = new GUIStyle(label) { fontSize = 18 }; mid = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 24 }; button = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true, richText = true };
    }
    void OnGUI()
    {
        if (phase == Phase.Off || LuminarMenu.IsOpen) return; Styles(); var keep = GUI.matrix; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f)); if (phase == Phase.Pick) DrawPick(); else if (phase == Phase.Result) DrawResult(); else DrawBattle(); GUI.matrix = keep;
    }
    static string StarRow(int f) { string s = ""; for (int i = 0; i < 3; i++) s += Has(f, i) ? "★ " : "☆ "; return s; } static readonly string[] Many = { "", "", "two", "three", "four", "five" }; static string StarsNeeded(int n) => n + (n == 1 ? " star" : " stars");
    void DrawPick()
    {
        Rect p = new Rect(260, 60, 1400, 960); Fill(p, new Color(0.13f, 0.085f, 0.05f, 0.96f)); Fill(new Rect(p.x, p.y, p.width, 4), Gold); int n = Stars(); GUI.Label(new Rect(p.x + 30, p.y + 16, 900, 40), "The Melee at Stormgate", head); GUI.Label(new Rect(p.x + 30, p.y + 52, p.width - 60, 34), $"{R.Rank(n)}   ·   {n} of 12 stars   ·   {LuminarGear.Count("melee:downs")} foes put down", label);
        for (int i = 0; i < R.Sides.Length; i++)
        {
            var f = R.Sides[i]; bool open = Open(i); Rect r = new Rect(p.x + 30, p.y + 96 + i * 88, p.width - 60, 80); Fill(r, new Color(0.24f, 0.16f, 0.10f)); Fill(new Rect(r.x, r.y, 9, r.height), LuminarCharger.Hex(f.col)); GUI.Label(new Rect(r.x + 26, r.y + 6, 760, 34), f.name + (i > 0 ? $"  (three against {Many[f.men]})" : ""), head); GUI.Label(new Rect(r.x + 26, r.y + 40, 900, 34), open ? f.says : $"Beat {R.Sides[i - 1].name} first.", small); if (i > 0) GUI.Label(new Rect(r.xMax - 370, r.y + 22, 130, 40), $"<color=#ffd860><size=28>{StarRow(i)}</size></color>", label);
            GUI.enabled = open; if (GUI.Button(new Rect(r.xMax - 210, r.y + 14, 190, 52), i == 0 ? "Practise" : "Fight!", button)) { GUI.enabled = true; Begin(i); return; } GUI.enabled = true;
        }
        float y = p.y + 544; GUI.Label(new Rect(p.x + 30, y, p.width - 60, 30), $"<color=#DDD2BA>Stars: {R.Stars[0].ToLower()}; {R.Stars[1].ToLower()}; {R.Stars[2].ToLower()}.   You carry the sword and crest you chose for the duel.</color>", small); y += 36; GUI.Label(new Rect(p.x + 30, y, 400, 34), "Your two friends", head); int fa = FriendA, fb = FriendB; float w = (p.width - 60) / 4f;
        for (int i = 0; i < R.Friends.Length; i++) { var l = R.Friends[i]; bool chosen = i == fa || i == fb; GUI.enabled = n >= l.stars; GUI.backgroundColor = chosen ? new Color(1f, 0.8f, 0.35f) : Color.white; if (GUI.Button(new Rect(p.x + 30 + i * w, y + 36, w - 8, 84), $"<b>{l.name}</b>\n<size=15>{(n >= l.stars ? l.note : StarsNeeded(l.stars))}</size>", button) && !chosen) { Choose("melee:friendA", fb); Choose("melee:friendB", i); } }
        y += 126; GUI.enabled = true; GUI.backgroundColor = Color.white; GUI.Label(new Rect(p.x + 30, y, 400, 34), "Your side's banner", head); w = (p.width - 60) / 5f; int banner = Chosen("melee:banner", R.Banners.Length);
        for (int i = 0; i < R.Banners.Length; i++) { var b = R.Banners[i]; var c = Colours(i); Rect r = new Rect(p.x + 30 + i * w, y + 36, w - 8, 52); GUI.enabled = n >= b.stars; GUI.backgroundColor = banner == i ? new Color(1f, 0.8f, 0.35f) : Color.white; if (GUI.Button(r, $"<size=16>{b.name}{(n >= b.stars ? "" : "  (" + StarsNeeded(b.stars) + ")")}</size>", button)) Choose("melee:banner", i); Fill(new Rect(r.x, r.yMax + 3, r.width * 0.6f, 9), LuminarCharger.Hex(c.a)); Fill(new Rect(r.x + r.width * 0.6f, r.yMax + 3, r.width * 0.4f, 9), LuminarCharger.Hex(c.b)); }
        GUI.enabled = true; GUI.backgroundColor = Color.white; GUI.Label(new Rect(p.x + 30, p.yMax - 112, p.width - 300, 106), "<color=#DDD2BA>Cuts, guards, parries and the step back are the duel's.  <b>Next foe</b>: E or the right button (X); a foe busy with your friend can't block you.  <b>Guarding</b> turns you to whoever's about to strike.  <b>Rally</b>: R (Y) when it's full: friends heal, the fallen get up, foes near you reel.  Fall once, and a friend will pull you up.</color>", small); if (GUI.Button(new Rect(p.xMax - 250, p.yMax - 70, 220, 50), "Not today", button)) ClosePick();
    }
    static Color Health(float v) => v > 0.6f ? new Color(0.42f, 0.77f, 0.41f) : v > 0.3f ? new Color(0.91f, 0.72f, 0.24f) : new Color(0.88f, 0.35f, 0.24f); static readonly Color Dark = new Color(0.08f, 0.05f, 0.03f, 0.65f);
    void Bar(float x, float y, float h, float v, Color c, bool right) { Fill(new Rect(x, y, 400, h), Dark); float w = 400f * Mathf.Clamp01(v); Fill(new Rect(right ? x + 400f - w : x, y, w, h), c); }
    bool Screened(Vector3 at, out Vector2 p) { var cam = UnityEngine.Camera.main; p = default; if (cam == null) return false; var s = cam.WorldToScreenPoint(at); if (s.z < 0.2f) { p = new Vector2(cam.transform.InverseTransformPoint(at).x > 0f ? 9999f : -9999f, 480f); return false; } p = new Vector2(s.x / Screen.width * 1920f, (1f - s.y / Screen.height) * 1080f); return true; }
    void DrawBattle()
    {
        float fix = Screen.height / 1080f / (Screen.width / 1920f); Rect Sq(Vector2 c, float r) => new Rect(c.x - r * fix, c.y - r, 2f * r * fix, 2f * r); if (hurt > 0.02f) Fill(new Rect(0, 0, 1920, 1080), new Color(0.75f, 0.1f, 0.06f, hurt * 0.22f)); var you = B.men[0]; var tg = you.tgt >= 0 ? B.men[you.tgt] : null; Vector2 at;
        GUI.Label(new Rect(480, 18, 400, 32), "You", label); Bar(480, 52, 15, (float)(you.b.hp / you.b.max), Health((float)(you.b.hp / you.b.max)), false); float br = (float)you.b.breath / 100f; Bar(480, 71, 9, br, new Color(0.42f, 0.71f, 0.91f, br < 0.15f ? 0.5f + 0.5f * Mathf.Sin(Time.time * 16f) : 1f), false);
        if (tg != null) { GUI.Label(new Rect(1040, 18, 400, 32), tg.name != "" ? tg.name : "Your mark", new GUIStyle(label) { alignment = TextAnchor.MiddleRight }); Bar(1040, 52, 15, (float)(tg.b.hp / tg.b.max), Health((float)(tg.b.hp / tg.b.max)), true); } GUI.Label(new Rect(880, 22, 160, 50), $"<color=#ffd860><b><size=40>{B.Up(0)} : {B.Up(1)}</size></b></color>", mid);
        if (Time.unscaledTime < callUntil) { bool low = phase == Phase.Fight; float y = low ? 850f : 200f; var cs = new GUIStyle(big); if (low) cs.fontSize = 40; cs.normal.textColor = new Color(0, 0, 0, 0.7f); GUI.Label(new Rect(263, y + 3, 1400, 80), call, cs); cs.normal.textColor = callCol; GUI.Label(new Rect(260, y, 1400, 80), call, cs); GUI.Label(new Rect(260, y + 66, 1400, 44), sub, new GUIStyle(mid) { fontSize = 26 }); }
        if (tip != "" && Time.unscaledTime < tipUntil) { Fill(new Rect(420, 962, 1080, 74), new Color(0.11f, 0.06f, 0.03f, 0.7f)); GUI.Label(new Rect(440, 962, 1040, 74), tip, mid); } if (phase != Phase.Fight) return;
        for (int g = 2; g >= 0; g--) { bool on = guard == g; Rect r = new Rect(110, 760 + (2 - g) * 76, 210, 68); Fill(r, on ? new Color(1f, 0.85f, 0.38f, 0.95f) : new Color(0.14f, 0.28f, 0.6f, 0.5f)); GUI.Label(r, g == 2 ? "W  High" : g == 1 ? "A  Level" : "S  Low", new GUIStyle(mid) { normal = { textColor = on ? new Color(0.16f, 0.1f, 0.02f) : Color.white } }); }
        bool full = B.rally >= 100; Rect rb = new Rect(1600, 900, 210, 68); Fill(rb, Dark); Fill(new Rect(rb.x, rb.y, rb.width * (float)B.rally / 100f, rb.height), full ? new Color(1f, 0.85f, 0.38f, 0.75f + 0.25f * Mathf.Sin(Time.time * 6f)) : new Color(0.88f, 0.69f, 0.25f, 0.65f)); GUI.Label(rb, "R  Rally", new GUIStyle(mid) { normal = { textColor = full ? new Color(0.16f, 0.1f, 0.02f) : Color.white } }); GUI.Label(new Rect(1600, 850, 210, 44), "E  Next foe", mid);
        foreach (var h in B.men) if (h.i > 0 && !men[h.i].fallen && Screened(men[h.i].rig.head.position + Vector3.up * 0.38f, out at)) { float w = h.cap ? 130f : 92f, u = (float)(h.b.hp / h.b.max); Fill(new Rect(at.x - w / 2 - 3, at.y - 8, w + 6, 16), Dark); Fill(new Rect(at.x - w / 2, at.y - 5, w * u, 10), h.i == you.tgt ? new Color(1f, 0.82f, 0.24f) : h.team == 1 ? Foe : Friend); }
        if (tg != null && tg.b.guard >= 0 && tg.tgt == 0 && !men[tg.i].fallen && Screened(men[tg.i].shield.position, out at)) Draw(shieldTx, Sq(at, 42f), Color.white); var th = B.Threat();
        foreach (var h in B.men)   // the marks over whoever is striking at you; if he's off the screen, at its edge on his side
        {
            if (h.team == 0 || h.b.st != D.St.Cut || h.b.hit || h.at != 0) continue; bool on = th == h, crush = h.b.crush; int line = h.b.line; float left = (float)(h.b.w - h.b.t), z = on ? 1f : 0.72f; Screened(men[h.i].rig.head.position + Vector3.up * 0.72f, out at); at.x = Mathf.Clamp(at.x, 180f, 1740f); at.y = Mathf.Clamp(at.y, 160f, 800f); bool gold = on && !crush && left < R.Parry && (you.b.raised > 0.42 || guard == line); Color c = gold ? new Color(1f, 0.82f, 0.24f) : crush ? new Color(0.95f, 0.2f, 0.12f) : new Color(1f, 0.48f, 0.35f); c.a = on ? 1f : 0.6f;
            Draw(ringTx, Sq(at, (68f + Mathf.Clamp01(left / 1.2f) * 135f) * z), gold || crush ? c : new Color(1, 1, 1, c.a)); if (crush) { Draw(starTx, Sq(at, 66f * z), c); if (on) GUI.Label(new Rect(at.x - 150, at.y + 66, 300, 36), "<b>STEP BACK</b>", mid); } else if (line == 1) { Fill(new Rect(at.x - 26f * fix * z, at.y - 9f * z, 52f * fix * z, 18f * z), c); var keep = GUI.matrix; foreach (float s in new[] { -1f, 1f }) { Vector2 e = new Vector2(at.x + s * 34f * fix * z, at.y); GUI.matrix = keep; GUIUtility.RotateAroundPivot(s * 90f, e); Draw(triTx, Sq(e, 22f * z), c); } GUI.matrix = keep; } else { Rect r = Sq(at, 48f * z); Draw(triTx, line == 2 ? r : new Rect(r.x, r.yMax, r.width, -r.height), c); }
        }
    }
    void DrawResult()
    {
        Rect p = new Rect(510, 250, 900, 520); Fill(p, new Color(0.13f, 0.085f, 0.05f, 0.95f)); Fill(new Rect(p.x, p.y, p.width, 4), Gold); GUI.Label(new Rect(p.x + 30, p.y + 20, p.width - 60, 40), B.practice ? "Practice" : B.won ? "Victory!" : "Overrun", head); GUI.Label(new Rect(p.x + 30, p.y + 72, p.width - 60, 130), resultText, new GUIStyle(label) { fontSize = 25 }); if (!B.practice) GUI.Label(new Rect(p.x + 30, p.y + 204, 300, 46), $"<color=#ffd860><size=36>{StarRow(side)}</size></color>", label); GUI.Label(new Rect(p.x + 30, p.y + 256, p.width - 60, 160), $"<color=#ffe27a>{wonText}</color>", label);
        if (GUI.Button(new Rect(p.x + 30, p.yMax - 82, 200, 56), "Fight again", button)) { int f = side; End(); Restart(f); return; } if (side < 4 && B.won && GUI.Button(new Rect(p.x + 240, p.yMax - 82, 250, 56), R.Sides[side + 1].name, button)) { int f = side + 1; End(); Restart(f); return; }
        if (GUI.Button(new Rect(p.x + 500, p.yMax - 82, 170, 56), "The ring", button)) { End(); OpenPick(); return; } if (GUI.Button(new Rect(p.x + 680, p.yMax - 82, 190, 56), "Leave", button)) End();
    }
    void Restart(int f) { if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = true; Running = true; Begin(f); }
}
