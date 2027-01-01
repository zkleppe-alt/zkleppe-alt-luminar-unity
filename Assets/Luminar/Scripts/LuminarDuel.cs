using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using R = LuminarDuelRules;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The sword duel, in the ring beside Stormgate's lists: the bout, its cameras, its sounds, the career. The rules are in
// LuminarDuelRules (and the phone's version in Web/duel plays the same). Godric at the ring's gate (this component, on his
// use point) opens its page.
//   CUT    press the left mouse button and flick up, across or down (a plain click is a level cut), or the arrow keys, or
//          flick the right stick.
//   GUARD  hold W (high), A or D (level), S (low), or hold the left stick that way.
//   STEP   Space (A): back out of reach.
// While a duel runs the knight himself is set aside, as in the joust; his stand-in fights.
public sealed class LuminarDuel : MonoBehaviour, ILuminarTalk
{
    public LuminarRig myRig, foeRig; public Transform[] crowd; public Transform knightReturn;   // this object stands at the ring's middle, its floor
    const float Gap = 1.78f, Out = 1.62f;   // Out: the camera stands out to your left, so your back never hides his sword arm or his shield
    enum Phase { Off, Pick, Ready, Fight, After, Result } Phase phase; R.Duel B; int foe; float pt, slow = 1f, hold, cheer, noise, angle, turn, side = 1f, hurt, shake; bool fresh;
    LuminarDuelist me, him; int dressed = -1; LuminarKnight knight; LuminarOrbit orbit; readonly List<Renderer> hidden = new List<Renderer>(); readonly System.Random rnd = new System.Random(); float[] crowdY; string resultText = "", wonText = ""; LuminarDuelSound sound;
    string call = "", sub = "", tip = ""; Color callCol; float callUntil, tipUntil; int lesson, tries, guard = -1; Vector2 flick; bool flicking, stickOut; bool winded;
    public static bool Running { get; private set; }
    static readonly Color Cream = new Color(1f, 0.95f, 0.8f), Bright = new Color(1f, 0.89f, 0.48f), Sore = new Color(1f, 0.6f, 0.48f);

    static HashSet<string> F => LuminarStory.Flags;
    static bool Beat(int i) => i > 0 && F.Contains("duel:beat:" + i); static bool Open(int i) => i <= 1 || Beat(i - 1); static bool Has(int f, int i) => F.Contains($"duel:star:{f}:{i}") || (i == 0 && Beat(f));
    static int Stars() { int n = 0; for (int f = 1; f < R.Foes.Length; f++) for (int i = 0; i < 3; i++) if (Has(f, i)) n++; return n; }
    static int Chosen(string what, int many) { foreach (var f in F) if (f.StartsWith(what + "=") && int.TryParse(f.Substring(what.Length + 1), out int i) && i >= 0 && i < many) return i; return 0; }
    static void Choose(string what, int i) { LuminarStory.ClearFlags(what + "="); LuminarStory.SetFlag(what + "=" + i); }
    static LuminarJoustRules.Cloth Colours => LuminarJoustRules.Cloths[Chosen("joust:cloth", LuminarJoustRules.Cloths.Length)];   // the colours you won at the joust
    static R.Crest Crest(string id) { foreach (var c in R.Crests) if (c.id == id) return c; return null; }
    bool Her => B != null && (B.f.id == "isolde" || B.f.id == "cordelia"); static readonly int[] Steel = { 0, 0, 2, 1, 3 };

    void Start()
    {
        if (crowd != null) { crowdY = new float[crowd.Length]; for (int i = 0; i < crowd.Length; i++) crowdY[i] = crowd[i].localPosition.y; }
        sound = gameObject.AddComponent<LuminarDuelSound>(); if (myRig == null || foeRig == null) { Debug.LogWarning("[Luminar] The duel has no fighters: rebuild menu 31."); enabled = false; return; }
        LuminarSuit.Dress(myRig, null); LuminarSuit.Dress(foeRig, LuminarSuits.Of(R.Foes[0].id)); me = Make(myRig, new Color(0.8f, 0.92f, 1f)); him = Make(foeRig, new Color(1f, 0.6f, 0.4f)); DressMe(); him.Arm(R.Swords[0], R.Foes[0].col, R.Foes[0].second, Crest(R.Foes[0].crest)); dressed = 0; Show(false);
    }
    LuminarDuelist Make(LuminarRig rig, Color tint)
    {
        var d = new LuminarDuelist(rig, transform, tint); d.onStep = p => { Dust(p + Vector3.up * 0.08f, 0.5f); if (phase != Phase.Off) sound.Play("step", 0.22f); };
        d.onLand = () => { sound.Play("fall", 0.9f); Dust(d.body, 2f); Dust(d.body, 1.6f); shake = 0.5f; }; d.onDrop = () => sound.Play("clash", 0.3f, 0.8f); return d;
    }
    void DressMe() { var c = Colours; me.Arm(R.Swords[Chosen("duel:sword", R.Swords.Length)], c.a, c.b, R.Crests[Chosen("duel:crest", R.Crests.Length - 1)]); }
    void Show(bool on) { me.Show(on); him.Show(on); }

    // ---------- Godric ----------
    public void Talk(LuminarInteractor actor)
    {
        if (phase != Phase.Off || me == null || LuminarMelee.Running) return; knight = actor != null ? actor.GetComponent<LuminarKnight>() : LuminarKnight.Main; if (knight == null) return;
        actor.Say("Godric, Master-at-Arms", new[] { Beat(4) ? "The King's own sword! They still talk about it in the barracks. Who's next?" : "This is the ring. Blunted swords, best of three falls, and you shake hands after.", "A strong arm wins a scrap. A patient eye wins a duel. Watch where he's guarding, and watch where he's going to strike." }, OpenPick);
    }
    void OpenPick() { DressMe(); me.Show(false); phase = Phase.Pick; Running = true; if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    void ClosePick() { phase = Phase.Off; Running = false; if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

    // ---------- the tournament ---------- a match arranged by LuminarTourney: against a rival of his choosing, no career and no purse, and then back to him: won, and whether in style (or, losing, with a good showing)
    R.Foe drawn; System.Action<bool, bool> onDone;
    public void Enter(LuminarKnight who, R.Foe against, System.Action<bool, bool> done) { if (phase != Phase.Off || who == null || me == null) return; knight = who; drawn = against; onDone = done; if (knight.interactions != null) knight.interactions.ExternalLock = true; Running = true; Begin(-1); }
    bool HandBack(bool won, bool extra) { if (onDone == null) return false; var d = onDone; onDone = null; drawn = null; End(); d(won, extra); return true; }

    public void Cheer(float much) => cheer = Mathf.Max(cheer, much); public void Sound(string name, float volume) => sound.Play(name, volume);

    // ---------- a bout ----------
    void Begin(int which)
    {
        foe = which; B = new R.Duel(which < 0 ? drawn : R.Foes[which], Chosen("duel:sword", R.Swords.Length), () => rnd.NextDouble()); orbit = knight.orbit; if (orbit != null) orbit.enabled = false; hidden.Clear(); foreach (var r in knight.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
        if (which < 0 || dressed != which) { dressed = which; var f = B.f; LuminarSuit.Dress(foeRig, LuminarSuits.Of(f.id)); him.Arm(R.Swords[which < 0 ? 0 : Steel[which]], f.col, f.second, Crest(f.crest)); } Show(true); Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; angle = -40f; winded = false; NextFall(); sound.Play("fanfare", 0.6f);
    }
    void NextFall()
    {
        phase = Phase.Ready; pt = 0f; slow = 1f; hold = 0f; guard = -1; fresh = true; side = Random.value < 0.5f ? 1f : -1f; turn = side * 7f; flicking = false; lesson = tries = 0; me.back = 0f; me.fallen = him.fallen = false; Place(); me.Stand(); him.Stand(); int n = B.round;
        Call(B.practice ? "Practice" : n == 1 ? B.f.name : n == 2 ? "Second fall" : "The deciding fall", n == 1 ? B.f.says : "", Cream, 2.2f); Tip(B.practice ? Lessons[0] : n == 1 && foe == 1 ? "Watch his shield: cut where it isn't. Hold a guard where he's winding up to strike." : "", 8f);
    }
    Vector3 Along => Quaternion.Euler(0, angle, 0) * Vector3.forward; Vector3 Left => Quaternion.Euler(0, angle, 0) * Vector3.left;   // from you to him; and your left
    void Place() { Vector3 c = transform.position, d = Along; if (!me.fallen) { me.pos = c - d * (Gap / 2f + me.back); me.yaw = angle; } if (!him.fallen) { him.pos = c + d * (Gap / 2f); him.yaw = angle + 180f; } }
    void Call(string a, string b, Color c, float secs) { if (Her) a = a.Replace("He's", "She's").Replace("His", "Her").Replace("He turned", "She turned"); call = a; sub = b; callCol = c; callUntil = Time.unscaledTime + secs; }
    void Tip(string s, float secs) { tip = s; tipUntil = Time.unscaledTime + secs; }
    // the master-at-arms teaches one thing at a time, and moves on when you've done it
    static readonly string[] Lessons = { "Cut: press the left button and flick up for high, across for level, down for low. (Or the arrow keys, or the right stick.)", "The little blue shield shows where he's guarding. Cut along a line it isn't on.", "Now defend. Hold W for high, A or D for level, S for low (or the left stick), to match the mark over his head.", "Now a parry: wait, and press the guard just as the mark turns gold.", "That's a parry! He's wide open. Cut, cut, cut!", "A red mark is a crushing blow. No shield stops it: Space (A) to step back as the ring closes.", "Good. Watch your blue bar: when your breath is gone your cuts are slow and soft. Finish him!" };
    // nobody loses at practice: whoever's nearly beaten before the lessons are done gets a breather, and is told so
    void Practise(R.Man h)
    {
        B.teach = lesson < 5 ? 1 : lesson == 5 ? 2 : 0; if (lesson == 5) h.breath = System.Math.Max(h.breath, 60);
        if (h.hp < 25 && lesson < 6) { h.hp = h.max; Call("Ha! Good. Again, from fresh.", "", Bright, 1.8f); Tip(Lessons[lesson], 60f); } if (B.me.hp < 25) { B.me.hp = B.me.max; Call("Breathe. Start again.", "", Cream, 1.8f); Tip(Lessons[lesson], 60f); }
    }
    void Learn(int n) { if (B != null && B.practice && lesson == n) { lesson++; Tip(Lessons[lesson], 60f); } }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); Running = phase != Phase.Off; cheer *= Mathf.Exp(-0.7f * dt); noise += (Mathf.Clamp01(cheer + (phase == Phase.Fight ? 0.08f : 0f)) - noise) * Mathf.Min(1f, dt * 5f); hurt *= Mathf.Exp(-4f * dt);
        if (crowd != null && crowdY != null && !LuminarMelee.Running && (Running || Time.frameCount % 3 == 0)) for (int i = 0; i < crowd.Length; i++) { var p = crowd[i].localPosition; p.y = crowdY[i] + Mathf.Max(0f, Mathf.Sin(Time.time * (2f + noise * 7f) + i * 1.7f)) * (0.03f + noise * 0.26f); crowd[i].localPosition = p; }
        sound.Tick(Running, phase == Phase.Fight, noise, dt); TickBits(dt * slow); if (phase == Phase.Off) return; var kb = Keyboard.current; var pad = Gamepad.current;
        if (phase == Phase.Pick) { if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) ClosePick(); return; }
        pt += dt; if (hold > 0f) hold -= dt; else slow = Mathf.Min(1f, slow + dt * 6f);
        if (phase == Phase.Ready && pt > (B.round == 1 ? 2.4f : 1.5f)) { phase = Phase.Fight; pt = 0f; sound.Play("ready", 0.4f); Call("Fight!", "", Cream, 0.6f); }
        else if (phase == Phase.Fight)
        {
            Hands(kb, pad); B.Tick(dt * slow, guard); var h = B.him; if (h.st != R.St.Open) him.puffed = false; if (B.me.st != R.St.Open) me.puffed = false;
            if (B.Coming && !him.said && B.Left < 0.15) { him.said = true; sound.Play("swish", 0.5f, h.crush ? 0.7f : 0.9f); } if (B.log.Count > 0) Events();
            if (B.practice && B.fell == 0) Practise(h);
        }
        else if (phase == Phase.After && pt > (B.over ? 4.6f : 3f)) { if (B.over) Finish(); else { B.Begin(); NextFall(); } }
        float g = dt * slow; turn += (Mathf.Sin(Time.time * 0.23f) * 12.6f - turn) * dt * 0.4f; if (phase == Phase.Ready || phase == Phase.Fight) angle += turn * g * (phase == Phase.Ready ? 0.3f : 1f); bool stepping = B.me.st == R.St.Step; me.back += ((stepping ? 0.85f : 0f) - me.back) * (1f - Mathf.Exp(-(stepping ? 13f : 5f) * g)); Place();
        bool bow = phase == Phase.Ready && pt < 1.5f && B.round == 1, end = (phase == Phase.After && pt > 1.3f || phase == Phase.Result) && B.over; me.mood = bow ? "salute" : end && B.won ? "cheer" : ""; him.mood = bow ? "salute" : end && !B.won ? "cheer" : ""; me.Tick(B.me, g); him.Tick(B.him, g);
    }
    void Hands(Keyboard kb, Gamepad pad)
    {
        int g = -1; if (kb != null) { if (kb.wKey.isPressed) g = 2; else if (kb.sKey.isPressed) g = 0; else if (kb.aKey.isPressed || kb.dKey.isPressed) g = 1; if (kb.upArrowKey.wasPressedThisFrame) B.Cut(2); if (kb.downArrowKey.wasPressedThisFrame) B.Cut(0); if (kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) B.Cut(1); if (kb.spaceKey.wasPressedThisFrame) Back(); }
        if (pad != null) { Vector2 l = pad.leftStick.ReadValue(), r = pad.rightStick.ReadValue(); if (g < 0 && l.magnitude > 0.5f) g = Line(l); if (!stickOut && r.magnitude > 0.6f) { stickOut = true; B.Cut(Line(r)); } else if (r.magnitude < 0.35f) stickOut = false; if (pad.buttonSouth.wasPressedThisFrame) Back(); }
        var mouse = Mouse.current; if (mouse != null) { if (mouse.leftButton.wasPressedThisFrame) { flicking = true; flick = Vector2.zero; } if (flicking) { flick += mouse.delta.ReadValue(); if (flick.magnitude > 22f) { flicking = false; B.Cut(Line(flick)); } else if (!mouse.leftButton.isPressed) { flicking = false; B.Cut(1); } } } guard = g;
    }
    static int Line(Vector2 v) => Mathf.Abs(v.y) > Mathf.Abs(v.x) * 0.9f ? (v.y > 0f ? 2 : 0) : 1; void Back() { if (B.StepBack()) sound.Play("step", 0.7f); }

    // ---------- what just happened ----------
    void Events()
    {
        foreach (var o in B.log)
        {
            LuminarDuelist a = o.me ? me : him, d = o.me ? him : me;
            switch (o.e)
            {
                case "swish": me.stop = false; sound.Play("swish", 0.4f); if (B.me.soft) { sound.Play("breath", 0.4f); if (!winded) { winded = true; Tip("You're out of breath! Block or wait a moment, and it comes back.", 6f); } } Learn(0); break;
                case "tell": him.stop = him.said = false; if (o.crush) sound.Play("crush", 0.55f); if (B.practice && lesson < 3) Call(o.line == 0 ? "Low!" : o.line == 1 ? "Level!" : "High!", "", Cream, 0.8f); break;
                case "turn": sound.Play("swish", 0.2f, 0.8f); break;
                case "puffed": him.puffed = true; sound.Play("breath", 0.7f); Call("He's out of breath!", "", Bright, 1.1f); break;
                case "miss": if (!o.me) { cheer = Mathf.Max(cheer, o.crush ? 0.6f : 0.25f); if (o.crush) { sound.Play("shield", 0.5f, 0.6f); Dust(new Vector3(him.tip.x, transform.position.y + 0.1f, him.tip.z), 1.8f); Learn(5); } } break;
                case "parry":
                    a.stop = true; Sparks(d.shield.position, 26, 4.4f, new Color(1f, 0.85f, 0.45f), 1.7f); sound.Play("parry", 0.95f); d.jolt = 1f; a.rock = 0.35f; a.puffed = false; hold = 0.34f; slow = 0.22f; shake = 0.4f;
                    if (o.me) Call("He turned it!", "", Sore, 0.8f); else { LuminarGear.Add("duel:parries"); Call("Parried!", "", Bright, 0.8f); cheer = Mathf.Max(cheer, 0.7f); sound.Play("cheer", 0.3f); if (lesson == 2) lesson = 3; Learn(3); } break;
                case "block": case "broken":
                    a.stop = true; Sparks(d.shield.position, 8, 2.4f, new Color(1f, 0.85f, 0.45f), 0.7f); sound.Play("shield", o.me ? 0.55f : 0.75f); sound.Play("clash", 0.28f); d.jolt = 0.8f; shake = Mathf.Max(shake, 0.16f);
                    if (o.e == "broken") { d.puffed = true; Call(o.me ? "His guard is broken!" : "Your guard is broken!", "", o.me ? Bright : Sore, 1f); } if (!o.me) { Learn(2); if (B.practice && lesson == 3 && ++tries > 5) { lesson = 5; Tip("Parrying takes time, and you'll get it. Now: " + Lessons[5], 60f); } } break;
                case "hit":
                    Vector3 chest = d.rig.chest.position; Sparks(Vector3.Lerp(a.tip, chest, 0.35f), o.me ? 12 : 9, 3f, o.me ? new Color(1f, 0.95f, 0.7f) : new Color(1f, 0.4f, 0.25f), o.open ? 1.3f : 0.9f); sound.Play("hit", o.crush || o.open ? 1f : 0.75f); if (o.open || o.crush) sound.Play("clash", 0.4f, 0.9f);
                    d.rock = Mathf.Min(1f, 0.35f + (float)o.dmg / 40f); hold = o.open || o.crush ? 0.10f : 0.055f; slow = 0.06f; shake = Mathf.Max(shake, o.me ? 0.28f : 0.5f + (float)o.dmg / 60f);
                    if (o.me) { cheer = Mathf.Max(cheer, 0.3f + (o.open ? 0.3f : 0f)); Learn(1); Learn(4); if (B.me.chain == 3) Call("Three in a flow!", "", Bright, 0.7f); } else { hurt = 1f; if (o.crush) { Tip("A red mark can't be blocked. Step back!", 6f); sound.Play("gasp", 0.6f); } } break;
                case "fall":
                    phase = Phase.After; pt = 0f; hold = 0.9f; slow = 0.16f; fresh = true; d.Fall(o.me ? Along : -Along); bool last = B.over; Call(o.me ? (last ? (B.practice ? "That'll do!" : "The bout is yours!") : "He's down!") : last ? "You're beaten" : "You're down!", last ? "" : o.me ? "One more fall wins it" : "Up you get", o.me ? Bright : Sore, 3f);
                    cheer = o.me ? 1.4f : 0.5f; sound.Play(o.me ? "cheer" : "gasp", 0.9f); Tip("", 0f); break;
            }
        }
        B.log.Clear();
    }

    // ---------- sparks and dust ----------
    sealed class Mote { public SpriteRenderer r; public Vector3 v; public float t = 9f, life, size, grow, fall; public Color c; } readonly List<Mote> motes = new List<Mote>(); int moteAt;
    Mote Next() { if (motes.Count < 90) { var g = new GameObject("Mote"); g.transform.SetParent(transform, false); var r = g.AddComponent<SpriteRenderer>(); r.sprite = LuminarHuntArt.Puff; motes.Add(new Mote { r = r }); return motes[motes.Count - 1]; } moteAt = (moteAt + 1) % motes.Count; return motes[moteAt]; }
    void Mint(Vector3 at, Vector3 v, float life, float size, float grow, float fall, Color c) { var m = Next(); m.r.transform.position = at; m.v = v; m.t = 0f; m.life = life; m.size = size; m.grow = grow; m.fall = fall; m.c = c; }
    void Dust(Vector3 at, float size) => Mint(at, Vector3.up * 0.35f, 0.9f, size * 0.4f, size * 1.5f, 0f, new Color(0.85f, 0.75f, 0.58f, 0.34f));
    void Sparks(Vector3 at, int n, float speed, Color c, float flash) { for (int i = 0; i < n; i++) { Vector3 v = Random.insideUnitSphere; v.y += 0.3f; Mint(at, v * speed * Random.Range(0.6f, 1.5f), 0.45f, 0.07f, -0.05f, 9f, c); } Mint(at, Vector3.zero, 0.16f, flash * 0.6f, flash * 0.8f, 0f, new Color(c.r, c.g, c.b, 0.9f)); }
    void TickBits(float dt) { var cam = UnityEngine.Camera.main; foreach (var m in motes) { m.t += dt; float u = m.t / Mathf.Max(0.01f, m.life); if (u >= 1f) { if (m.r.enabled) m.r.enabled = false; continue; } m.r.enabled = true; m.v.y -= m.fall * dt; var tr = m.r.transform; tr.position += m.v * dt; tr.localScale = Vector3.one * Mathf.Max(0.01f, m.size + m.grow * u); var c = m.c; c.a *= 1f - u; m.r.color = c; if (cam != null) tr.rotation = cam.transform.rotation; } }

    // ---------- the cameras ---------- over your shield shoulder, close and well to the side; a turn about the ring first; the falls seen from the side
    Vector3 cp, cl;
    void LateUpdate()
    {
        var cam = UnityEngine.Camera.main; if (cam == null || B == null || phase == Phase.Off || phase == Phase.Pick || phase == Phase.Result) return; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), k = 9f; Vector3 c = transform.position, d = Along, l = Left, w, look; Vector3 P(float along, float left, float up) => c + d * along + l * left + Vector3.up * up;
        if (phase == Phase.Ready && B.round == 1) { float u = Mathf.SmoothStep(0f, 1f, pt / 2.3f), a = (1f - u) * 2.5f * side, r = 3.1f * (1f - u); w = P(-Mathf.Cos(a) * r - u * 2.72f, Mathf.Sin(a) * r + u * Out, 1.35f + 0.51f * u); look = P(u * 0.55f, 0.1f * u, 1.2f + 0.16f * u); k = 12f; }
        else if (phase == Phase.After)
        {
            var down = B.fell == 1 ? him : me; float s = B.fell == 1 ? 1f : -1f; if (B.over && B.fell == 1 && pt > 2.2f) { w = me.pos + d * 2.3f + l * (1.1f + pt * 0.05f) + Vector3.up; look = me.pos + Vector3.up * 1.35f; k = 4f; }
            else { w = P(0.6f * s, side * (3.5f + pt * 0.1f), 1.15f); look = Vector3.Lerp(P(0.45f * s, 0, 1f), down.body, Mathf.Clamp(pt - 0.2f, 0f, 0.45f)); }
        }
        else { w = P(-2.72f - me.back * 0.5f, Out, 1.86f); look = P(0.55f, 0.10f, 1.36f); }
        if (fresh) { cp = w; cl = look; fresh = false; } float kk = 1f - Mathf.Exp(-k * dt); cp = Vector3.Lerp(cp, w, kk); cl = Vector3.Lerp(cl, look, kk); shake *= Mathf.Exp(-7f * dt); cam.transform.position = cp + new Vector3(Mathf.Sin(Time.unscaledTime * 71f), Mathf.Sin(Time.unscaledTime * 57f), 0) * (shake * 0.07f); cam.transform.rotation = Quaternion.LookRotation(cl - cam.transform.position); cam.fieldOfView += (46f - cam.fieldOfView) * (1f - Mathf.Exp(-7f * dt));
    }

    // ---------- the end of it ----------
    static readonly string[] Kind = { "", "Sorry! Are you all right?", "HA! Again! Again!", "You watched my sword. Watch my shoulder.", "Well fought. Come back when you've your breath." };
    void Finish()
    {
        if (HandBack(B.won, B.won ? B.falls[1] == 0 : B.falls[0] > 0)) return;
        phase = Phase.Result; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; wonText = ""; string name = B.f.name; if (B.practice) { resultText = B.won ? "“Good. Your feet are honest and your eyes are open. The rest is patience. Go and try the squire.”" : "“Again. Watch my arm, not my face.”"; return; }
        int n0 = Stars(); bool first = B.won && !Beat(foe); var got = new List<string>(); for (int i = 0; i < 3; i++) if (B.Star(i)) { if (!Has(foe, i)) got.Add(R.Stars[i]); LuminarStory.SetFlag($"duel:star:{foe}:{i}"); } int n = Stars(); sound.Play(B.won ? "win" : "lose", 0.75f);
        if (B.won)
        {
            LuminarStory.SetFlag("duel:beat:" + foe); int gold = first ? B.f.gold : B.f.gold / 3, xp = first ? B.f.xp : B.f.xp / 3; if (knight != null) { LuminarProgress.AddGold(knight, gold); LuminarProgress.GainXp(knight, xp); } resultText = $"{name} takes your hand and gets to {(Her ? "her" : "his")} feet. Falls {B.falls[0]} to {B.falls[1]}, with {B.parries} {(B.parries == 1 ? "parry" : "parries")}.\n+{gold} gold, +{xp} XP";
            if (first) LuminarJournal.Write("duel:" + foe, "Stormgate", foe == 4 ? "I beat Ser Lionel, the King's Champion, in the ring at Stormgate. He shook my hand and asked me to teach him the last parry." : $"I beat {name} in the ring at Stormgate, {B.falls[0]} falls to {B.falls[1]}."); if (first && foe == 4) { LuminarStory.SetFlag("duel:champion"); resultText += "\nYou are the finest sword in Stormgate!"; }
        }
        else resultText = $"{name} helps you up. “{Kind[foe]}”";
        if (got.Count > 0) wonText += "New star" + (got.Count > 1 ? "s" : "") + ": " + string.Join("; ", got) + "\n"; foreach (var q in R.Swords) if (q.stars > n0 && q.stars <= n) wonText += "Won: " + q.name + "\n"; foreach (var q in R.Crests) if (q.name != "" && q.stars > n0 && q.stars <= n) wonText += "Won: " + q.name + "\n"; if (R.Rank(n) != R.Rank(n0)) wonText += "The heralds call you " + R.Rank(n); if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }
    void End()
    {
        phase = Phase.Off; Running = false; B = null; slow = 1f; Show(false); foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear(); if (orbit != null) orbit.enabled = true; var cam = UnityEngine.Camera.main; if (cam != null) cam.fieldOfView = 55f;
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
        if (phase == Phase.Off || LuminarMenu.IsOpen) return; Styles(); var keep = GUI.matrix; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f)); if (phase == Phase.Pick) DrawPick(); else if (phase == Phase.Result) DrawResult(); else DrawBout(); GUI.matrix = keep;
    }
    static string StarRow(int f) { string s = ""; for (int i = 0; i < 3; i++) s += Has(f, i) ? "★ " : "☆ "; return s; }
    void DrawPick()
    {
        Rect p = new Rect(260, 60, 1400, 960); Fill(p, new Color(0.13f, 0.085f, 0.05f, 0.96f)); Fill(new Rect(p.x, p.y, p.width, 4), Gold); int n = Stars(); GUI.Label(new Rect(p.x + 30, p.y + 16, 900, 40), "The Ring at Stormgate", head); GUI.Label(new Rect(p.x + 30, p.y + 52, p.width - 60, 34), $"{R.Rank(n)}   ·   {n} of 12 stars   ·   {LuminarGear.Count("duel:parries")} parries", label);
        for (int i = 0; i < R.Foes.Length; i++)
        {
            var f = R.Foes[i]; bool open = Open(i); Rect r = new Rect(p.x + 30, p.y + 96 + i * 88, p.width - 60, 80); Fill(r, new Color(0.24f, 0.16f, 0.10f)); Fill(new Rect(r.x, r.y, 9, r.height), LuminarCharger.Hex(f.col)); GUI.Label(new Rect(r.x + 26, r.y + 6, 700, 34), f.name, head); GUI.Label(new Rect(r.x + 26, r.y + 40, 860, 34), open ? f.says : $"Beat {R.Foes[i - 1].name} first.", small); if (i > 0) GUI.Label(new Rect(r.xMax - 370, r.y + 22, 130, 40), $"<color=#ffd860><size=28>{StarRow(i)}</size></color>", label);
            GUI.enabled = open; if (GUI.Button(new Rect(r.xMax - 210, r.y + 14, 190, 52), i == 0 ? "Practise" : "Fight!", button)) { GUI.enabled = true; Begin(i); return; } GUI.enabled = true;
        }
        float y = p.y + 544; GUI.Label(new Rect(p.x + 30, y, p.width - 60, 30), $"<color=#DDD2BA>Stars: {R.Stars[0].ToLower()}; {R.Stars[1].ToLower()}; {R.Stars[2].ToLower()}.</color>", small); y += 36; GUI.Label(new Rect(p.x + 30, y, 300, 34), "Your sword", head); int mine = Chosen("duel:sword", R.Swords.Length), crest = Chosen("duel:crest", R.Crests.Length - 1); float w = (p.width - 60) / 4f;
        for (int i = 0; i < R.Swords.Length; i++) { var l = R.Swords[i]; GUI.enabled = n >= l.stars; GUI.backgroundColor = mine == i ? new Color(1f, 0.8f, 0.35f) : Color.white; if (GUI.Button(new Rect(p.x + 30 + i * w, y + 36, w - 8, 80), $"<b>{l.name}</b>\n<size=15>{(n >= l.stars ? l.note : l.stars + " stars")}</size>", button)) Choose("duel:sword", i); }
        y += 122; GUI.enabled = true; GUI.backgroundColor = Color.white; GUI.Label(new Rect(p.x + 30, y, 300, 34), "Your crest", head); w = (p.width - 60) / 6f; var col = Colours;
        for (int i = 0; i < R.Crests.Length - 1; i++)
        {
            var c = R.Crests[i]; Rect r = new Rect(p.x + 30 + i * w, y + 36, w - 8, 78); GUI.enabled = n >= c.stars; GUI.backgroundColor = crest == i ? new Color(1f, 0.8f, 0.35f) : Color.white; if (GUI.Button(r, "", button)) Choose("duel:crest", i); GUI.Label(new Rect(r.x + 72, r.y, r.width - 76, r.height), $"<size=16>{c.name}{(n >= c.stars ? "" : "\n" + c.stars + " stars")}</size>", new GUIStyle(label) { alignment = TextAnchor.MiddleLeft });
            var m = new Vector2(r.x + 38, r.y + 39); Fill(new Rect(m.x - 27, m.y - 33, 54, 66), LuminarCharger.Hex(col.a)); var keep = GUI.matrix; foreach (var q in c.d) { var at = new Vector2(m.x + q[0] * 80f, m.y - q[1] * 80f); GUI.matrix = keep; GUIUtility.RotateAroundPivot(-q[4], at); Fill(new Rect(at.x - q[2] * 40f, at.y - q[3] * 40f, q[2] * 80f, q[3] * 80f), LuminarCharger.Hex(col.b)); } GUI.matrix = keep;
        }
        GUI.enabled = true; GUI.backgroundColor = Color.white; GUI.Label(new Rect(p.x + 30, p.yMax - 116, p.width - 300, 110), "<color=#DDD2BA><b>Cut</b>: press the left button and flick up, across or down (arrow keys, or the right stick), where his shield isn't.  <b>Guard</b>: hold W high, A or D level, S low (left stick).  <b>Parry</b>: press it just as the mark turns gold.  <b>Step back</b>: Space (A), from a red mark.  Mind your breath, the blue bar.</color>", small); if (GUI.Button(new Rect(p.xMax - 250, p.yMax - 70, 220, 50), "Not today", button)) ClosePick();
    }
    void Bars(float x, string name, R.Man m, bool right)
    {
        GUI.Label(new Rect(x, 18, 400, 32), name, new GUIStyle(label) { alignment = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft }); float hp = (float)(m.hp / m.max), br = (float)m.breath / 100f; void One(float y, float h, float v, Color c) { Fill(new Rect(x, y, 400, h), new Color(0.08f, 0.05f, 0.03f, 0.65f)); float w = 400f * v; Fill(new Rect(right ? x + 400f - w : x, y, w, h), c); }
        One(52, 15, hp, hp > 0.6f ? new Color(0.42f, 0.77f, 0.41f) : hp > 0.3f ? new Color(0.91f, 0.72f, 0.24f) : new Color(0.88f, 0.35f, 0.24f)); One(71, 9, br, new Color(0.42f, 0.71f, 0.91f, !right && br < 0.15f ? 0.5f + 0.5f * Mathf.Sin(Time.time * 16f) : 1f));
    }
    bool Screened(Vector3 at, out Vector2 p) { var cam = UnityEngine.Camera.main; p = default; if (cam == null) return false; var s = cam.WorldToScreenPoint(at); p = new Vector2(s.x / Screen.width * 1920f, (1f - s.y / Screen.height) * 1080f); return s.z > 0f; }
    void DrawBout()
    {
        float fix = Screen.height / 1080f / (Screen.width / 1920f); Rect Sq(Vector2 c, float r) => new Rect(c.x - r * fix, c.y - r, 2f * r * fix, 2f * r); if (hurt > 0.02f) Fill(new Rect(0, 0, 1920, 1080), new Color(0.75f, 0.1f, 0.06f, hurt * 0.22f));
        Bars(480, "You", B.me, false); Bars(1040, B.f.name, B.him, true); if (!B.practice) { string dots = (B.falls[0] > 0 ? "●" : "○") + (B.falls[0] > 1 ? "●" : "○") + "  " + (B.falls[1] > 1 ? "●" : "○") + (B.falls[1] > 0 ? "●" : "○"); GUI.Label(new Rect(880, 22, 160, 50), $"<color=#ffd860><size=30>{dots}</size></color>", mid); }
        if (Time.unscaledTime < callUntil) { bool low = phase == Phase.Fight; float y = low ? 860f : 200f; var cs = new GUIStyle(big); if (low) cs.fontSize = 40; cs.normal.textColor = new Color(0, 0, 0, 0.7f); GUI.Label(new Rect(263, y + 3, 1400, 90), call, cs); cs.normal.textColor = callCol; GUI.Label(new Rect(260, y, 1400, 90), call, cs); GUI.Label(new Rect(260, y + 86, 1400, 80), sub, new GUIStyle(mid) { fontSize = 28 }); }
        if (tip != "" && Time.unscaledTime < tipUntil) { Fill(new Rect(420, 962, 1080, 74), new Color(0.11f, 0.06f, 0.03f, 0.7f)); GUI.Label(new Rect(440, 962, 1040, 74), tip, mid); } if (phase != Phase.Fight) return;
        for (int g = 2; g >= 0; g--) { bool on = guard == g; Rect r = new Rect(110, 760 + (2 - g) * 76, 210, 68); Fill(r, on ? new Color(1f, 0.85f, 0.38f, 0.95f) : new Color(0.14f, 0.28f, 0.6f, 0.5f)); GUI.Label(r, g == 2 ? "W  High" : g == 1 ? "A  Level" : "S  Low", new GUIStyle(mid) { normal = { textColor = on ? new Color(0.16f, 0.1f, 0.02f) : Color.white } }); }
        if (B.him.guard >= 0 && Screened(him.shield.position, out Vector2 at)) Draw(shieldTx, Sq(at, 42f), Color.white);   // where his shield is, even when yours is in the way
        if (!B.Coming || !Screened(him.rig.head.position + Vector3.up * 0.62f, out at)) return; bool crush = B.him.crush; int line = B.him.line; float left = (float)B.Left; bool gold = !crush && left < R.Parry && (B.me.raised > 0.42 || guard == line); Color c2 = gold ? new Color(1f, 0.82f, 0.24f) : crush ? new Color(0.95f, 0.2f, 0.12f) : new Color(1f, 0.48f, 0.35f);
        at.y = Mathf.Max(130f, at.y); Draw(ringTx, Sq(at, 68f + Mathf.Clamp01(left / 1.2f) * 135f), gold || crush ? c2 : Color.white); if (crush) { Draw(starTx, Sq(at, 66f), c2); GUI.Label(new Rect(at.x - 150, at.y + 66, 300, 36), "<b>STEP BACK</b>", mid); } else if (line == 1) { Fill(new Rect(at.x - 26f * fix, at.y - 9f, 52f * fix, 18f), c2); var keep = GUI.matrix; foreach (float s in new[] { -1f, 1f }) { Vector2 e = new Vector2(at.x + s * 34f * fix, at.y); GUI.matrix = keep; GUIUtility.RotateAroundPivot(s * 90f, e); Draw(triTx, Sq(e, 22f), c2); } GUI.matrix = keep; } else { Rect r = Sq(at, 48f); Draw(triTx, line == 2 ? r : new Rect(r.x, r.yMax, r.width, -r.height), c2); }
    }
    void DrawResult()
    {
        Rect p = new Rect(510, 250, 900, 520); Fill(p, new Color(0.13f, 0.085f, 0.05f, 0.95f)); Fill(new Rect(p.x, p.y, p.width, 4), Gold); GUI.Label(new Rect(p.x + 30, p.y + 20, p.width - 60, 40), B.practice ? "Practice" : B.won ? "Victory!" : "Bested", head); GUI.Label(new Rect(p.x + 30, p.y + 72, p.width - 60, 130), resultText, new GUIStyle(label) { fontSize = 25 }); if (!B.practice) GUI.Label(new Rect(p.x + 30, p.y + 204, 300, 46), $"<color=#ffd860><size=36>{StarRow(foe)}</size></color>", label); GUI.Label(new Rect(p.x + 30, p.y + 256, p.width - 60, 160), $"<color=#ffe27a>{wonText}</color>", label);
        if (GUI.Button(new Rect(p.x + 30, p.yMax - 82, 200, 56), "Fight again", button)) { int f = foe; End(); Restart(f); return; } if (foe < 4 && (B.practice || B.won) && GUI.Button(new Rect(p.x + 240, p.yMax - 82, 250, 56), R.Foes[foe + 1].name, button)) { int f = foe + 1; End(); Restart(f); return; }
        if (GUI.Button(new Rect(p.x + 500, p.yMax - 82, 170, 56), "The ring", button)) { End(); OpenPick(); return; } if (GUI.Button(new Rect(p.x + 680, p.yMax - 82, 190, 56), "Leave", button)) End();
    }
    void Restart(int f) { if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = true; Running = true; Begin(f); }
}
