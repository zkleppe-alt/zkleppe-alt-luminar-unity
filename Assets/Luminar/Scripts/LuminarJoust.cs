using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The joust in Stormgate's lists (the browser's lists.js joust, remade so it can be won: LuminarJoustRules has the scoring
// and why). The herald (this component, on his use point) sends you down the lists against the quintain for practice, then
// Squire Bartholomew, Ser Percival, Dame Cordelia and the Grand Champion, each opened by beating the one before.
// A pass: the horses come on from either end of the tilt, and as they close the world slows.
//   AIM: the mouse, WASD or the left stick put the gold ring on his shield. It goes only where you put it; his shield
//        sways a little (more for the better riders). The boss in its middle is worth most.
//   STRIKE: Space, the left button or A (or RT), once, while the marker's in the green, best in the gold.
//   BRACE: hold Shift, the right button or LB (or LT) as you meet: his blow lands lighter and he can't unhorse you, but a
//        braced lance can't shatter.
// Three passes, the most points wins (more passes if level); a shattered lance may unhorse him outright.
// While a joust runs, the knight himself is set aside (hidden, his controls held, his camera taken); his stand-in rides.
public sealed class LuminarJoust : MonoBehaviour, ILuminarTalk
{
    public LuminarSteed myHorse, foeHorse;
    public LuminarRig myRider, foeRider;
    public Transform myLance, foeLance;            // pivots at the riders' right hips; each lance runs along its local +z
    public Transform foePivot, foeDisc;            // his shield: the pivot at rest, the disc on it (it sways)
    public Transform quintain, quintainPivot, quintainDisc;
    public Transform myShield;                     // where his lance aims
    public Renderer foePaint;                      // his shield's field (his colours)
    public Transform reticle;
    public Transform[] crowd;
    public Transform knightReturn;                 // where the knight stands again after a joust
    public float laneX = 1.25f, startZ = 34f;

    enum Phase { Off, Pick, Ready, Charge, After, Result }
    Phase phase;
    int foe, pass, mine, his; float myZ, foeZ, speed, t, callUntil, cheer; string call = ""; Color callCol = Color.white;
    bool struck, unhorsedFoe, unhorsedMe, won; float strikeGap, miss; LuminarJoustRules.Timing timing; bool earlyWarned;
    float ax, ay, sx, sy; Vector3 restFoe; Quaternion riderRot;
    LuminarKnight knight; LuminarOrbit orbit; readonly List<Renderer> hidden = new List<Renderer>();
    readonly System.Random rnd = new System.Random();
    readonly List<(Transform t, Vector3 v, Vector3 w)> splinters = new List<(Transform, Vector3, Vector3)>();
    string resultText = "";
    float[] crowdY;
    static Texture2D white; GUIStyle big, label, small, head, button;

    public static bool Running { get; private set; }   // (the menu stays shut while a joust runs)
    LuminarJoustRules.Foe F => LuminarJoustRules.Foes[foe];
    bool Practice => foe == 0;
    static bool Beat(int i) => LuminarStory.Flags.Contains("joust:beat:" + i);
    static bool Open(int i) => i <= 1 || Beat(i - 1);

    void Start()
    {
        if (crowd != null) { crowdY = new float[crowd.Length]; for (int i = 0; i < crowd.Length; i++) crowdY[i] = crowd[i].localPosition.y; }
        foreach (var h in new[] { myHorse, foeHorse }) if (h != null) { h.puppet = true; var cc = h.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false; }
        Show(false);
    }

    void Show(bool on)
    {
        foreach (var h in new[] { myHorse, foeHorse }) if (h != null) h.gameObject.SetActive(on);
        if (reticle != null) reticle.gameObject.SetActive(false);
    }

    // ---------- the herald ----------
    public void Talk(LuminarInteractor actor)
    {
        if (phase != Phase.Off) return;
        knight = actor != null ? actor.GetComponent<LuminarKnight>() : LuminarKnight.Main;
        if (knight == null) return;
        actor.Say("The Herald", new[] { "Hear ye! The lists are open to any knight with a lance and the nerve to lower it.", "Three passes down the tilt. Points for every blow on the shield, more on the boss, and a broken lance may put him in the sand." }, () =>
        {
            phase = Phase.Pick;
            if (knight.interactions != null) knight.interactions.ExternalLock = true;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        });
    }

    void ClosePick()
    {
        phase = Phase.Off;
        if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = false;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    // ---------- a joust ----------
    void Begin(int which)
    {
        foe = which; pass = 0; mine = his = 0; unhorsedFoe = unhorsedMe = false;
        orbit = knight.orbit; if (orbit != null) orbit.enabled = false;
        hidden.Clear();
        foreach (var r in knight.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
        Show(true);
        foeHorse.gameObject.SetActive(!Practice);
        if (quintain != null) quintain.gameObject.SetActive(Practice);
        if (foePaint != null) { ColorUtility.TryParseHtmlString(F.colour, out Color c); foePaint.material.color = c; }
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        NextPass();
    }

    void NextPass()
    {
        pass++; struck = false; earlyWarned = false; timing = LuminarJoustRules.Timing.None; ax = ay = 0f; speed = 0f; t = 0f;
        myZ = startZ; foeZ = -startZ;
        Seat(myRider, myHorse); Seat(foeRider, foeHorse);
        foreach (var s in splinters) if (s.t != null) Destroy(s.t.gameObject); splinters.Clear();
        if (myLance != null) foreach (Transform c in myLance) c.gameObject.SetActive(true);
        if (foeLance != null) foreach (Transform c in foeLance) c.gameObject.SetActive(true);
        Place();
        phase = Phase.Ready;
        Call(pass == 1 ? (Practice ? "PRACTICE AT THE QUINTAIN: LOWER YOUR LANCE!" : $"{F.name.ToUpper()}! LOWER YOUR LANCE!") : $"PASS {pass}{(pass > 3 ? " (TO BREAK THE TIE)" : $" OF 3")}", new Color(0.97f, 0.85f, 0.47f), 2.2f);
    }

    void Seat(LuminarRig rider, LuminarSteed horse)
    {
        if (rider == null || horse == null) return;
        rider.transform.SetParent(horse.saddle != null ? horse.saddle : horse.transform, false);
        rider.transform.localPosition = Vector3.zero; rider.transform.localRotation = Quaternion.identity;
        rider.pose = LuminarRig.Pose.Ride;
    }

    void Place()
    {
        myHorse.transform.SetPositionAndRotation(new Vector3(-laneX, 0f, myZ), Quaternion.Euler(0, 180, 0));
        if (!Practice) foeHorse.transform.SetPositionAndRotation(new Vector3(laneX, 0f, foeZ), Quaternion.identity);
    }

    Transform Pivot => Practice ? quintainPivot : foePivot;
    Transform Disc => Practice ? quintainDisc : foeDisc;
    float Gap => Practice ? (myZ - 1.1f) - (quintainPivot != null ? quintainPivot.position.z : 0f) : (myZ - 1.1f) - (foeZ + 1.1f);

    void Call(string s, Color c, float secs = 1.6f) { call = s; callCol = c; callUntil = Time.unscaledTime + secs; }

    void Update()
    {
        float udt = Time.unscaledDeltaTime;
        Running = phase != Phase.Off;
        cheer = Mathf.Max(0f, cheer - udt * 0.5f);
        if (crowd != null && crowdY != null)
            for (int i = 0; i < crowd.Length; i++) { var p = crowd[i].localPosition; p.y = crowdY[i] + Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * (3f + cheer * 4f) + i * 1.7f)) * (0.05f + cheer * 0.22f); crowd[i].localPosition = p; }
        for (int i = splinters.Count - 1; i >= 0; i--)
        {
            var s = splinters[i]; if (s.t == null) { splinters.RemoveAt(i); continue; }
            s.v += Physics.gravity * Time.deltaTime; s.t.position += s.v * Time.deltaTime; s.t.Rotate(s.w * Time.deltaTime, Space.Self);
            if (s.t.position.y < 0.05f) { s.v = Vector3.zero; s.w = Vector3.zero; var p = s.t.position; p.y = 0.05f; s.t.position = p; }
            splinters[i] = s;
        }
        var kb = Keyboard.current; var mouse = Mouse.current; var pad = Gamepad.current;
        if (phase == Phase.Pick) { if (kb != null && kb.escapeKey.wasPressedThisFrame) ClosePick(); return; }
        if (phase == Phase.Off) return;
        if (phase == Phase.Result) { Time.timeScale = 1f; return; }

        // aim: wherever you put it, and nowhere else
        Vector2 aim = Vector2.zero;
        if (mouse != null) aim += mouse.delta.ReadValue() * 0.0016f;
        Vector2 keys = Vector2.zero;
        if (kb != null) keys += new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
        if (pad != null) keys += pad.leftStick.ReadValue();
        aim += Vector2.ClampMagnitude(keys, 1f) * 0.6f * udt;
        ax = Mathf.Clamp(ax + aim.x, -0.6f, 0.6f); ay = Mathf.Clamp(ay + aim.y, -0.5f, 0.5f);
        bool strike = (kb != null && kb.spaceKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame) || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame));
        bool brace = (kb != null && kb.leftShiftKey.isPressed) || (mouse != null && mouse.rightButton.isPressed) || (pad != null && (pad.leftShoulder.isPressed || pad.leftTrigger.ReadValue() > 0.5f));

        // his shield sways (gently: more for the better riders)
        float sw = Practice ? 0f : F.sway;
        sx = Mathf.Sin(Time.time * 1.3f + pass) * sw; sy = Mathf.Sin(Time.time * 0.9f + pass * 2f) * sw * 0.6f;
        if (Disc != null) Disc.localPosition = new Vector3(-sx, sy, 0f);

        float dt = Time.deltaTime;
        if (phase == Phase.Ready) { t += udt; if (t > 2.0f) { phase = Phase.Charge; t = 0f; } }
        else if (phase == Phase.Charge)
        {
            t += dt; speed = Mathf.Min(11f, speed + 5f * dt);
            myZ -= speed * dt; if (!Practice) foeZ += speed * dt;
            float gap = Gap;
            Time.timeScale = gap < 11f && gap > -2f ? 0.38f : 1f;   // the meeting runs slow: the strike is a choice, not a reflex
            if (strike && !struck)
            {
                if (gap > LuminarJoustRules.GreenFar) { if (!earlyWarned) { earlyWarned = true; Call("NOT YET: WAIT FOR THE GREEN", new Color(0.8f, 0.84f, 0.88f), 1.0f); } }
                else { struck = true; strikeGap = gap; timing = LuminarJoustRules.When(gap); miss = new Vector2(ax - sx, ay - sy).magnitude; if (timing == LuminarJoustRules.Timing.Gold) Call("NOW!", new Color(1f, 0.95f, 0.78f), 0.6f); }
            }
            if (gap <= 0f) Meet(brace);
        }
        else if (phase == Phase.After)
        {
            t += dt; speed = Mathf.Max(unhorsedFoe || unhorsedMe ? 0f : 4f, speed - 4f * dt);
            myZ -= speed * dt; if (!Practice && !unhorsedFoe) foeZ += speed * dt;
            Time.timeScale = Mathf.MoveTowards(Time.timeScale, 1f, udt * 1.5f);
            if (t > 2.6f) AfterPass();
        }
        Place();
        foreach (var h in new[] { myHorse, foeHorse }) if (h != null) h.PuppetSpeed(phase == Phase.Ready ? 0f : speed);
        if (myRider != null) myRider.rideBob = Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.04f * Mathf.Clamp01(speed / 8f);
        if (foeRider != null) foeRider.rideBob = Mathf.Abs(Mathf.Sin(Time.time * 9f + 1f)) * 0.04f * Mathf.Clamp01(speed / 8f);
        PointLances();
        Camera();
    }

    void Meet(bool braced)
    {
        int m = struck ? LuminarJoustRules.Mine(miss, timing, braced) : 0;
        int h = Practice ? 0 : LuminarJoustRules.His(F, braced, rnd);
        mine += m; his += h;
        Vector3 at = Disc != null ? Disc.position : transform.position;
        if (m >= 3) Shatter(myLance, at);
        if (h >= 3 && foeLance != null) Shatter(foeLance, myShield != null ? myShield.position : at);
        string said = m >= 3 ? "SQUARE ON THE BOSS! YOUR LANCE SHATTERS!" : m == 2 ? "ON THE BOSS! TWO POINTS" : m == 1 ? "ON THE SHIELD: A POINT" : !struck ? "YOU NEVER STRUCK" : timing == LuminarJoustRules.Timing.None ? "TOO LATE!" : "MISSED THE SHIELD";
        if (!Practice) said += h == 0 ? "   ·   His lance glances off" : h >= 3 ? "   ·   His lance shatters on you!" : $"   ·   He lands {h}";
        if (braced && !Practice) said += " (braced)";
        Call(said, m >= 2 ? new Color(1f, 0.95f, 0.78f) : m == 1 ? new Color(0.45f, 0.85f, 0.5f) : new Color(0.9f, 0.4f, 0.3f), 2.4f);
        cheer = Mathf.Min(1.5f, cheer + 0.3f * m + (m >= 3 ? 0.6f : 0f));
        if (Practice && m > 0 && quintain != null) quintain.Rotate(0f, 160f, 0f);   // the quintain spins round
        if (!Practice && LuminarJoustRules.Unhorsed(F, m, rnd)) { unhorsedFoe = true; Fall(foeRider); Call($"{F.name.ToUpper()} IS UNHORSED!", new Color(1f, 0.92f, 0.6f), 3f); cheer = 2f; }
        else if (!Practice && LuminarJoustRules.KnightUnhorsed(h, braced, rnd)) { unhorsedMe = true; Fall(myRider); Call("YOU ARE UNHORSED!", new Color(0.95f, 0.45f, 0.35f), 3f); }
        phase = Phase.After; t = 0f;
    }

    void Shatter(Transform lance, Vector3 at)
    {
        if (lance == null) return;
        foreach (Transform c in lance) c.gameObject.SetActive(false);
        var shared = lance.GetComponentInChildren<Renderer>(true);
        for (int i = 0; i < 7; i++)
        {
            var sp = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(sp.GetComponent<Collider>());
            sp.transform.position = at + Random.insideUnitSphere * 0.3f; sp.transform.localScale = new Vector3(0.06f, 0.06f, Random.Range(0.3f, 0.8f));
            if (shared != null) sp.GetComponent<Renderer>().sharedMaterial = shared.sharedMaterial;
            splinters.Add((sp.transform, new Vector3(Random.Range(-3f, 3f), Random.Range(2f, 6f), Random.Range(-3f, 3f)), Random.insideUnitSphere * 600f));
        }
    }

    void Fall(LuminarRig rider)
    {
        if (rider == null) return;
        var tr = rider.transform; Vector3 p = tr.position; tr.SetParent(transform, true);
        rider.pose = LuminarRig.Pose.Lie;
        tr.position = new Vector3(p.x + (p.x > 0 ? 1.2f : -1.2f), 0.05f, p.z);
        tr.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
    }

    void AfterPass()
    {
        bool over = unhorsedFoe || unhorsedMe || Practice || (pass >= 3 && mine != his) || pass >= 6;
        if (!over) { NextPass(); return; }
        won = !unhorsedMe && (unhorsedFoe || mine > his);
        Finish();
    }

    void Finish()
    {
        phase = Phase.Result; Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        if (Practice) { resultText = mine >= 3 ? "Square on the boss, and the quintain spun like a top. You're ready." : mine == 2 ? "On the boss! Now time it in the gold, and the lance will shatter." : mine == 1 ? "On the shield. Put the ring on the boss for more." : "The quintain is unmoved. Strike while the marker is in the green, with the ring on the shield."; return; }
        if (won)
        {
            bool first = !Beat(foe);
            LuminarStory.SetFlag("joust:beat:" + foe);
            int gold = first ? F.gold : F.gold / 3, xp = first ? F.xp : F.xp / 3;
            if (knight != null) { LuminarProgress.AddGold(knight, gold); LuminarProgress.GainXp(knight, xp); }
            resultText = (unhorsedFoe ? $"{F.name} lies in the sand, and the lists are yours!" : $"You win on the passes, {mine} to {his}!") + $"\n+{gold} gold, +{xp} XP";
            if (first) LuminarJournal.Write("joust:" + foe, "Stormgate", foe == 4 ? "I beat the Grand Champion in Stormgate's lists. The crowd carried me round the tilt on their shoulders. The heralds will be singing it for a week." : $"I beat {F.name} in the joust at Stormgate's lists, {mine} to {his}{(unhorsedFoe ? ", and put them in the sand" : "")}.");
            if (first && foe == 4) { LuminarStory.SetFlag("joust:champion"); LuminarJournal.Toast("Champion of the Lists!"); resultText += "\nYou are the Champion of the Lists!"; }
            else if (first && foe < 4) resultText += $"\n{LuminarJoustRules.Foes[foe + 1].name} will ride against you now.";
        }
        else resultText = unhorsedMe ? $"In the sand! {F.name} offers you a hand up. \"Again, when you've your breath back.\"" : mine == his ? $"Level at {mine} apiece after six passes: the herald calls it even." : $"{F.name} wins on the passes, {his} to {mine}. Rise, and ride again.";
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }

    void End()
    {
        phase = Phase.Off; Time.timeScale = 1f;
        Show(false); if (quintain != null) quintain.gameObject.SetActive(true);
        foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear();
        if (orbit != null) orbit.enabled = true;
        if (knight != null)
        {
            if (knightReturn != null) LuminarGame.Place(knight, knightReturn.position, knightReturn.eulerAngles.y);
            if (knight.interactions != null) knight.interactions.ExternalLock = false;
        }
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    // ---------- the lances, the ring, the camera ----------
    void PointLances()
    {
        Transform piv = Pivot;
        if (piv == null) return;
        Vector3 ring = piv.TransformPoint(new Vector3(-ax, ay, 0.06f));   // just in front of the shield
        if (reticle != null) { reticle.gameObject.SetActive(phase == Phase.Charge && !struck && Gap < 30f); reticle.position = ring; reticle.rotation = piv.rotation; }
        if (myLance != null && !unhorsedMe) Aim(myLance, ring, myHorse.transform.forward);
        if (foeLance != null && !Practice && !unhorsedFoe && myShield != null) Aim(foeLance, myShield.position, foeHorse.transform.forward);
    }
    static void Aim(Transform lance, Vector3 at, Vector3 fwd)
    {
        Vector3 to = at - lance.position;
        if (Vector3.Dot(to, fwd) < 0.5f) to = fwd * 4f + (at - lance.position - fwd * Vector3.Dot(at - lance.position, fwd)).normalized * 2f;   // passed: carry it on ahead
        var want = Quaternion.LookRotation(to.normalized, Vector3.up);
        var ahead = Quaternion.LookRotation(fwd, Vector3.up);
        lance.rotation = Quaternion.RotateTowards(ahead, want, 55f);
    }

    void Camera()
    {
        var cam = UnityEngine.Camera.main; if (cam == null || myHorse == null) return;
        Vector3 me = myHorse.transform.position;
        Vector3 pos = me + new Vector3(-1.1f, 3.3f, 6.2f);
        Vector3 look = me + new Vector3(1.0f, 1.7f, -12f);
        float g = Gap;
        if (phase == Phase.Charge && g < 14f && Pivot != null) look = Vector3.Lerp(look, Pivot.position, Mathf.Clamp01((14f - g) / 8f) * 0.7f);
        cam.transform.position = Vector3.Lerp(cam.transform.position, pos, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
        var rot = Quaternion.LookRotation(look - cam.transform.position);
        cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, rot, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
    }

    // ---------- the screens ----------
    void Styles()
    {
        if (big != null) return;
        if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
        big = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        head = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, wordWrap = true }; head.normal.textColor = new Color(0.86f, 0.68f, 0.30f);
        label = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true, richText = true }; label.normal.textColor = new Color(0.93f, 0.89f, 0.80f);
        small = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, richText = true, alignment = TextAnchor.MiddleCenter }; small.normal.textColor = new Color(0.85f, 0.82f, 0.74f);
        button = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true };
    }
    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }

    void OnGUI()
    {
        if (phase == Phase.Off) return;
        Styles();
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));
        if (phase == Phase.Pick) DrawPick();
        else if (phase == Phase.Result) DrawResult();
        else DrawPass();
        GUI.matrix = keep;
    }

    void DrawPick()
    {
        Rect p = new Rect(360, 110, 1200, 860);
        Fill(new Rect(0, 0, 1920, 1080), new Color(0, 0, 0, 0.45f)); Fill(p, new Color(0.08f, 0.07f, 0.06f, 0.97f)); Fill(new Rect(p.x, p.y, p.width, 4), new Color(0.86f, 0.68f, 0.30f));
        GUI.Label(new Rect(p.x + 30, p.y + 18, 900, 50), "The Lists of Stormgate", head);
        GUI.Label(new Rect(p.x + 30, p.y + 64, p.width - 60, 60), "Who will you ride against? Beat each to face the next.", label);
        for (int i = 0; i < LuminarJoustRules.Foes.Length; i++)
        {
            var f = LuminarJoustRules.Foes[i]; bool open = Open(i);
            Rect r = new Rect(p.x + 30, p.y + 130 + i * 120, p.width - 60, 104);
            Fill(r, new Color(0.16f, 0.14f, 0.12f));
            ColorUtility.TryParseHtmlString(f.colour, out Color c); Fill(new Rect(r.x, r.y, 8, r.height), c);
            GUI.Label(new Rect(r.x + 24, r.y + 8, 700, 34), f.name + (Beat(i) && i > 0 ? "   ✓" : ""), head);
            GUI.Label(new Rect(r.x + 24, r.y + 46, 820, 56), open ? f.says + (i > 0 ? $"  <color=#9C9480>{f.gold} gold, {f.xp} XP the first time</color>" : "") : $"<color=#8A8274>Beat {LuminarJoustRules.Foes[i - 1].name} first.</color>", label);
            GUI.enabled = open;
            if (GUI.Button(new Rect(r.xMax - 220, r.y + 24, 196, 56), i == 0 ? "Practise" : "Ride!", button)) { phase = Phase.Off; Begin(i); }
            GUI.enabled = true;
        }
        GUI.Label(new Rect(p.x + 30, p.yMax - 120, p.width - 60, 80), "<color=#BFB29A>Aim: mouse, WASD or left stick, the ring on his shield (the boss scores most).  Strike: Space, left click or A, in the green; best in the gold.  Brace: hold Shift, right click or LB as you meet.</color>", label);
        if (GUI.Button(new Rect(p.xMax - 250, p.yMax - 66, 220, 50), "Not today", button)) ClosePick();
    }

    void DrawPass()
    {
        GUI.Label(new Rect(560, 30, 800, 44), Practice ? "<b>The quintain</b>" : $"<b>Pass {pass}{(pass <= 3 ? " of 3" : "")}</b>   ·   You {mine}  –  {his} {F.name}", new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 28 });
        if (Time.unscaledTime < callUntil)
        {
            var cs = new GUIStyle(big); cs.normal.textColor = new Color(0, 0, 0, 0.7f);
            GUI.Label(new Rect(262, 302, 1400, 120), call, cs); cs.normal.textColor = callCol; GUI.Label(new Rect(260, 300, 1400, 120), call, cs);
        }
        if (phase != Phase.Charge && phase != Phase.Ready) return;
        // the timing bar: the gap between the horses' heads, from 30 m down to the meeting
        Rect bar = new Rect(560, 940, 800, 34);
        Fill(new Rect(bar.x - 4, bar.y - 4, bar.width + 8, bar.height + 8), new Color(0.06f, 0.05f, 0.04f, 0.85f));
        float X(float gap) => bar.x + bar.width * (1f - Mathf.Clamp(gap, 0f, 30f) / 30f);
        Fill(new Rect(bar.x, bar.y, bar.width, bar.height), new Color(0.22f, 0.19f, 0.16f));
        Fill(new Rect(X(LuminarJoustRules.GreenFar), bar.y, X(LuminarJoustRules.GreenNear) - X(LuminarJoustRules.GreenFar), bar.height), new Color(0.22f, 0.52f, 0.26f));
        Fill(new Rect(X(LuminarJoustRules.GoldFar), bar.y, X(LuminarJoustRules.GoldNear) - X(LuminarJoustRules.GoldFar), bar.height), new Color(0.93f, 0.78f, 0.35f));
        float g = phase == Phase.Ready ? 30f : struck ? strikeGap : Gap;
        Fill(new Rect(X(g) - 3, bar.y - 8, 6, bar.height + 16), struck ? new Color(0.65f, 0.6f, 0.5f) : Color.white);
        string hint = struck ? (timing == LuminarJoustRules.Timing.Gold ? "Struck in the gold!" : timing == LuminarJoustRules.Timing.Green ? "Struck" : "Struck too late") : Gap > LuminarJoustRules.GreenFar ? "Aim the ring at his shield's boss" : "STRIKE NOW!";
        GUI.Label(new Rect(560, 980, 800, 30), hint + "   ·   <color=#9C9480>Space / click / A: strike   ·   hold Shift / right click / LB: brace</color>", small);
        if (pass == 1 && phase == Phase.Ready)
            GUI.Label(new Rect(460, 820, 1000, 80), "Move the gold ring onto his shield with the mouse, WASD or the left stick: it stays where you put it. Strike once while the marker is in the green: in the gold, on the boss, the lance shatters.", small);
    }

    void DrawResult()
    {
        Rect p = new Rect(560, 300, 800, 380);
        Fill(p, new Color(0.08f, 0.07f, 0.06f, 0.95f)); Fill(new Rect(p.x, p.y, p.width, 4), new Color(0.86f, 0.68f, 0.30f));
        GUI.Label(new Rect(p.x + 30, p.y + 20, p.width - 60, 50), Practice ? "The quintain" : won ? "Victory!" : "Bested", head);
        GUI.Label(new Rect(p.x + 30, p.y + 80, p.width - 60, 180), resultText, label);
        if (GUI.Button(new Rect(p.x + 30, p.yMax - 80, 240, 56), "Ride again", button)) { int f = foe; End(); Begin(f); }
        if (GUI.Button(new Rect(p.x + 290, p.yMax - 80, 240, 56), "Another opponent", button)) { End(); phase = Phase.Pick; if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (GUI.Button(new Rect(p.x + 550, p.yMax - 80, 220, 56), "Leave the lists", button)) End();
    }
}
