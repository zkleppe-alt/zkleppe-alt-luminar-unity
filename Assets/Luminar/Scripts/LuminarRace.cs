using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using R = LuminarRaceRules;

// The King's Tourney: the steeplechase round Stormgate's Royal Park (the browser's race.js; the rules and their checking
// are in LuminarRaceRules). The Clerk of the Course (this component, on his use point) enters you for the Novice Plate or
// the King's Cup and gives you your pick of the four horses (or your companion, once it can carry you).
//   Steer: A / D or the left stick pick your lane (the horse follows the turf itself).
//   Urge: Space, left click or A, once a stride, as the gold mark meets the beat. Ease off for your breath.
//   Jump: Shift, right click or B, as you cross the white take-off line before each fence.
// The course is built here from the rules' own line, so what you ride is what the rules score: the turf, its rails, the
// five fences and their take-off lines, the water's pool, the finish post.
public sealed class LuminarRace : MonoBehaviour, ILuminarTalk
{
    public LuminarSteed[] horses = new LuminarSteed[4];          // Tempest, Ember, Psalm, Raven (the rules' order)
    public LuminarRig[] jockeys = new LuminarRig[4];
    public LuminarRig knightRider;                               // the knight's stand-in, set on whichever mount he rides
    public Transform knightReturn;
    public Material turf, rail, hedge, water, white, ditch;

    enum Phase { Off, Pick, Count, Race, Done }
    Phase phase;
    R.Course course; R.Rider me; List<R.Rider> rivals; LuminarSteed myMount; LuminarSteed[] rivalMount = new LuminarSteed[3];
    int race, pick; float t, countT; int count; string call = ""; Color callCol = Color.white; float callUntil; float laneWant; float camAng;
    LuminarKnight knight; LuminarOrbit orbit; readonly List<Renderer> hidden = new List<Renderer>(); GameObject ownBody;
    string resultText = ""; int place;
    public static bool Running { get; private set; }
    static Texture2D whiteTex; GUIStyle big, label, small, head, button;

    void Start()
    {
        course = R.RoyalParkCourse();
        BuildCourse();
        foreach (var h in horses) if (h != null) { h.puppet = true; var cc = h.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false; }
        Park();
    }

    // ---------- the course, from the rules' line ----------
    void BuildCourse()
    {
        int N = course.x.Count; float W = course.width;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int i = 0; i <= N; i++)
        {
            int k = i % N, nx = (k + 1) % N;
            Vector2 h = new Vector2(course.x[nx] - course.x[k], course.z[nx] - course.z[k]).normalized, n = new Vector2(-h.y, h.x);
            Vector3 c = new Vector3(course.x[k], 0.03f, course.z[k]);
            v.Add(c + new Vector3(n.x, 0, n.y) * (W / 2f + 0.6f)); v.Add(c - new Vector3(n.x, 0, n.y) * (W / 2f + 0.6f));
            uv.Add(new Vector2(0, course.dist[Mathf.Min(i, N)] / 6f)); uv.Add(new Vector2(1, course.dist[Mathf.Min(i, N)] / 6f));
            if (i < N) { int a = i * 2; tri.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
        }
        var mesh = new Mesh { name = "The Turf" }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals();
        var turfGo = new GameObject("The Turf"); turfGo.transform.SetParent(transform, false);
        turfGo.AddComponent<MeshFilter>().sharedMesh = mesh; turfGo.AddComponent<MeshRenderer>().sharedMaterial = turf;
        // the white rails either side, a post every few metres
        for (float d = 0; d < course.len; d += 4f)
        {
            var p = course.At(d); Vector3 n = new Vector3(-Mathf.Sin(p.ang), 0, Mathf.Cos(p.ang));
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 at = new Vector3(p.x, 0, p.z) + n * s * (W / 2f + 1.1f);
                Box("Rail Post", at + Vector3.up * 0.45f, new Vector3(0.1f, 0.9f, 0.1f), p.ang, rail);
                Box("Rail", at + Vector3.up * 0.85f, new Vector3(0.06f, 0.08f, 4.05f), p.ang, rail);
            }
        }
        // the fences, their wings, the take-off lines
        foreach (var j in course.jumps)
        {
            var p = course.At(j.d);
            Vector3 at = new Vector3(p.x, 0, p.z), fwd = new Vector3(Mathf.Cos(p.ang), 0, Mathf.Sin(p.ang)), n = new Vector3(-fwd.z, 0, fwd.x);
            switch (j.kind)
            {
                case "hedge": Box("Hedge", at + Vector3.up * 0.52f, new Vector3(W, 1.05f, 0.75f), p.ang, hedge, true); Box("Hedge Top", at + Vector3.up * 1.08f, new Vector3(W, 0.14f, 0.85f), p.ang, hedge, true); break;
                case "rails":
                    foreach (float y in new[] { 0.35f, 0.65f, 0.95f }) Box("Rail Bar", at + Vector3.up * y, new Vector3(W, 0.1f, 0.1f), p.ang, white, true);
                    for (float x = -W / 2f; x <= W / 2f + 0.01f; x += W / 4f) Box("Rail Upright", at + n * x + Vector3.up * 0.52f, new Vector3(0.1f, 1.05f, 0.1f), p.ang, white, true); break;
                case "water":
                    Box("Water Hedge", at + Vector3.up * 0.3f, new Vector3(W, 0.6f, 0.6f), p.ang, hedge, true);
                    Box("The Water", at + fwd * 2.2f + Vector3.up * 0.02f, new Vector3(W, 0.04f, 3.4f), p.ang, water, true); break;
                default: Box("Ditch", at + Vector3.up * 0.01f, new Vector3(W, 0.03f, 1.6f), p.ang, ditch, true); break;
            }
            foreach (int s in new[] { -1, 1 }) Box("Wing", at + n * s * (W / 2f + 0.15f) + Vector3.up * 0.75f, new Vector3(0.12f, 1.5f, 1.2f), p.ang, white, true);
            var lp = course.At(j.d - course.takeoff);
            Box("Take-off Line", new Vector3(lp.x, 0.05f, lp.z), new Vector3(W, 0.02f, 0.3f), lp.ang, white, true);
        }
        var fp = course.At(0f); Vector3 fn = new Vector3(-Mathf.Sin(fp.ang), 0, Mathf.Cos(fp.ang));
        foreach (int s in new[] { -1, 1 }) Box("Finish Post", new Vector3(fp.x, 0, fp.z) + fn * s * (W / 2f + 1.6f) + Vector3.up * 1.6f, new Vector3(0.2f, 3.2f, 0.2f), fp.ang, white);
        Box("Finish Line", new Vector3(fp.x, 0.05f, fp.z), new Vector3(W, 0.02f, 0.4f), fp.ang, white, true);
    }
    void Box(string n, Vector3 at, Vector3 size, float ang, Material m, bool noCollide = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = n; go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 90f - ang * Mathf.Rad2Deg, 0)); go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m; if (noCollide) Destroy(go.GetComponent<Collider>());
    }

    // the horses wait by the rails when there's no race
    void Park()
    {
        for (int i = 0; i < horses.Length; i++)
        {
            if (horses[i] == null) continue;
            var p = course.At(-14f - i * 3f); Vector3 n = new Vector3(-Mathf.Sin(p.ang), 0, Mathf.Cos(p.ang));
            horses[i].transform.SetPositionAndRotation(new Vector3(p.x, 0, p.z) + n * (course.width / 2f + 3.5f), Quaternion.Euler(0, 90f - p.ang * Mathf.Rad2Deg, 0));
            horses[i].PuppetSpeed(0f);
            if (jockeys[i] != null) Seat(jockeys[i], horses[i]);
        }
        if (knightRider != null) knightRider.gameObject.SetActive(false);
    }
    static void Seat(LuminarRig rider, LuminarSteed horse)
    {
        if (rider == null || horse == null) return;
        rider.gameObject.SetActive(true);
        rider.transform.SetParent(horse.saddle != null ? horse.saddle : horse.transform, false);
        rider.transform.localPosition = Vector3.zero; rider.transform.localRotation = Quaternion.identity; rider.pose = LuminarRig.Pose.Ride;
    }

    // ---------- the clerk ----------
    public void Talk(LuminarInteractor actor)
    {
        if (phase != Phase.Off) return;
        knight = actor != null ? actor.GetComponent<LuminarKnight>() : LuminarKnight.Main; if (knight == null) return;
        actor.Say("The Clerk of the Course", new[] { "The King's Tourney! Three laps of the Royal Park, five fences, and the whole city on the rails.", "Enter a race, choose your horse, and mind the take-off lines: a horse that isn't asked won't jump." }, () =>
        {
            phase = Phase.Pick; pick = 0;
            if (knight.interactions != null) knight.interactions.ExternalLock = true;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        });
    }
    List<R.Mount> Mounts()
    {
        var l = new List<R.Mount>();
        var own = LuminarCompanion.Current; if (own != null && LuminarCompanion.FormNow >= 2) { var m = R.Companion(own.key); if (m != null) l.Add(m); }
        l.AddRange(R.Horses); return l;
    }

    void Begin()
    {
        var mounts = Mounts(); var mount = mounts[Mathf.Clamp(pick, 0, mounts.Count - 1)];
        R.RivalPace = R.Races[race].pace;
        rivals = R.Field(mount, out me);
        orbit = knight.orbit; if (orbit != null) orbit.enabled = false;
        hidden.Clear(); foreach (var r in knight.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
        if (LuminarCompanion.Main != null) foreach (var r in FindCompanionRenderers()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
        // the knight's mount: one of the four, or his companion's own body
        myMount = null; if (ownBody != null) Destroy(ownBody);
        if (mount.id == "own")
        {
            ownBody = new GameObject("Your Companion (racing)"); ownBody.transform.SetParent(transform, false);
            var st = ownBody.AddComponent<LuminarSteed>(); st.puppet = true;
            var body = ownBody.AddComponent<LuminarCompanionBody>(); body.Build(LuminarCompanion.Current.key, 2); st.saddle = body.saddle;
            myMount = st;
        }
        int k = 0;
        for (int i = 0; i < horses.Length; i++)
        {
            if (horses[i] == null) continue;
            if (R.Horses[i].id == mount.id) { myMount = horses[i]; if (jockeys[i] != null) jockeys[i].gameObject.SetActive(false); continue; }
            if (k < 3) { rivalMount[k] = horses[i]; Seat(jockeys[i], horses[i]); k++; }
            else horses[i].gameObject.SetActive(false);
        }
        foreach (var h in horses) if (h != null && (h == myMount || System.Array.IndexOf(rivalMount, h) >= 0)) h.gameObject.SetActive(true);
        Seat(knightRider, myMount);
        laneWant = me.lane; t = 0f; count = 3; countT = 0f; phase = Phase.Count; camAng = course.At(me.prog).ang;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        Call("3", new Color(1f, 0.95f, 0.78f), 0.8f);
        Place();
    }
    IEnumerable<Renderer> FindCompanionRenderers()
    {
        var body = FindFirstObjectByType<LuminarCompanionBody>();
        if (body != null && body.transform.parent != transform) foreach (var r in body.GetComponentsInChildren<Renderer>()) yield return r;
    }

    void Call(string s, Color c, float secs = 1.2f) { call = s; callCol = c; callUntil = Time.unscaledTime + secs; }

    void Update()
    {
        Running = phase != Phase.Off;
        var kb = Keyboard.current; var mouse = Mouse.current; var pad = Gamepad.current;
        if (phase == Phase.Pick) { if (kb != null && kb.escapeKey.wasPressedThisFrame) ClosePick(); return; }
        if (phase == Phase.Off || phase == Phase.Done) return;
        float dt = Time.deltaTime;
        if (phase == Phase.Count)
        {
            countT += dt; if (countT >= 0.8f) { countT = 0f; count--; if (count <= 0) { phase = Phase.Race; Call("THEY'RE OFF!", new Color(1f, 0.95f, 0.78f)); } else Call(count.ToString(), new Color(1f, 0.95f, 0.78f), 0.8f); }
            Place(); Camera(dt); return;
        }
        t += dt;
        float steer = 0f;
        if (kb != null) steer += (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0);
        if (pad != null) steer += pad.leftStick.ReadValue().x;
        steer = Mathf.Clamp(steer, -1f, 1f); if (Mathf.Abs(steer) < 0.15f) steer = 0f;
        float lim = course.width / 2f - 1.2f;
        laneWant = Mathf.Clamp(laneWant - steer * 5.5f * dt, -lim, lim);   // (the lane runs to the left of the heading: right on the stick is a lower lane)
        bool urge = (kb != null && kb.spaceKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
        bool jump = (kb != null && (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame)) || (mouse != null && mouse.rightButton.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
        if (urge)
        {
            var b = R.Urge(me);
            if (b == R.Beat.Perfect) Call("PERFECT STRIDE!", new Color(1f, 0.95f, 0.78f), 0.7f);
            else if (b == R.Beat.Good) Call("GOOD STRIDE", new Color(0.45f, 0.85f, 0.5f), 0.7f);
            else if (b == R.Beat.Broke) Call("BROKE STRIDE", new Color(0.9f, 0.4f, 0.3f), 0.8f);
            else if (b == R.Beat.Tired) Call("TOO TIRED: EASE OFF", new Color(0.9f, 0.4f, 0.3f), 1f);
        }
        if (jump)
        {
            var l = R.Jump(course, me);
            if (l == R.Leap.Perfect) Call("PERFECT JUMP!", new Color(1f, 0.95f, 0.78f));
            else if (l == R.Leap.Clean) Call("CLEAN JUMP", new Color(0.45f, 0.85f, 0.5f));
            else if (l == R.Leap.Early) Call("TOO EARLY! (jump again at the line)", new Color(0.95f, 0.65f, 0.3f));
            else if (l == R.Leap.Late) Call("TOO LATE: SCRAMBLED OVER", new Color(0.95f, 0.65f, 0.3f));
        }
        for (int i = 0; i < rivals.Count; i++) rivals[i].lane = rivals[i].laneBase + Mathf.Sin(t * 0.4f + i * 2f) * 1.0f;
        int lapWas = Lap(me.prog);
        string hit = R.Step(course, me, rivals, laneWant, steer != 0f, dt);
        if (hit == "splash") Call("SPLASH!", new Color(0.5f, 0.7f, 0.95f)); else if (hit == "ditch") Call("STUMBLED IN THE DITCH", new Color(0.95f, 0.65f, 0.3f)); else if (hit == "refused") Call("REFUSED!", new Color(0.9f, 0.4f, 0.3f));
        if (me.tired && Time.unscaledTime > callUntil) Call("OUT OF BREATH: EASE OFF", new Color(0.9f, 0.4f, 0.3f), 1f);
        int lapNow = Lap(me.prog); if (lapNow > lapWas && lapNow <= course.laps) Call(lapNow == course.laps ? "LAST LAP!" : $"LAP {lapNow}!", new Color(1f, 0.95f, 0.78f));
        foreach (var r in rivals) if (!r.finished && r.prog >= course.len * course.laps) { r.finished = true; r.finishTime = t; }
        place = 1; foreach (var r in rivals) if (r.finished || r.prog > me.prog) place++;
        Place(); Camera(dt);
        if (me.prog >= course.len * course.laps) Finish();
    }
    int Lap(float prog) => Mathf.Clamp(Mathf.FloorToInt(prog / course.len) + 1, 1, course.laps);

    void Place()
    {
        PlaceOne(myMount, me, 0f);
        for (int i = 0; i < rivals.Count && i < 3; i++) PlaceOne(rivalMount[i], rivals[i], i + 1f);
    }
    void PlaceOne(LuminarSteed h, R.Rider r, float seed)
    {
        if (h == null || r == null) return;
        var p = course.At(r.prog); Vector3 n = new Vector3(-Mathf.Sin(p.ang), 0, Mathf.Cos(p.ang));
        float lift = r.air > 0f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(1f - r.air / 0.45f)) * 1.1f : 0f;
        h.transform.SetPositionAndRotation(new Vector3(p.x, lift, p.z) + n * r.lane, Quaternion.Euler(0, 90f - p.ang * Mathf.Rad2Deg, 0));
        h.PuppetSpeed(phase == Phase.Race ? r.v : 0f);
    }

    void Camera(float dt)
    {
        var cam = UnityEngine.Camera.main; if (cam == null || myMount == null) return;
        var p = course.At(me.prog);
        camAng = Mathf.LerpAngle(camAng * Mathf.Rad2Deg, p.ang * Mathf.Rad2Deg, 1f - Mathf.Exp(-4f * dt)) * Mathf.Deg2Rad;
        Vector3 at = myMount.transform.position, fwd = new Vector3(Mathf.Cos(camAng), 0, Mathf.Sin(camAng));
        cam.transform.position = Vector3.Lerp(cam.transform.position, at - fwd * 8.5f + Vector3.up * 4.0f, 1f - Mathf.Exp(-6f * dt));
        cam.transform.rotation = Quaternion.LookRotation((at + fwd * 7f + Vector3.up * 1.2f) - cam.transform.position);
    }

    void Finish()
    {
        phase = Phase.Done; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        var rc = R.Races[race];
        int gold = place == 1 ? rc.gold1 : place == 2 ? rc.gold2 : place == 3 ? rc.gold3 : 0, xp = place <= 3 ? rc.xp / place : 10;
        int cs = Mathf.RoundToInt(t * 100f), best = Best(race); bool record = best == 0 || cs < best;
        if (record) LuminarStory.SetFlag($"race:best:{race}:{cs}");
        if (knight != null) { if (gold > 0) LuminarProgress.AddGold(knight, gold); LuminarProgress.GainXp(knight, xp); }
        string ord = new[] { "1st", "2nd", "3rd", "4th" }[Mathf.Clamp(place - 1, 0, 3)];
        resultText = $"{ord} place in {rc.name}, in {Fmt(cs)}{(record ? "  (a new best!)" : $"  (your best {Fmt(best)})")}\n" +
                     $"Strides: {me.perfect} perfect, {me.good} good, {me.broke} broken.   Fences: {me.clean} clean, {me.untidy} untidy, {me.refused} not jumped.\n" +
                     (gold > 0 ? $"+{gold} gold, " : "No purse this time, ") + $"+{xp} XP";
        if (place == 1 && !LuminarStory.Flags.Contains("race:won:" + race))
        {
            LuminarStory.SetFlag("race:won:" + race);
            LuminarJournal.Write("race:won:" + race, "Stormgate", race == 1 ? $"I won the King's Cup round the Royal Park in {Fmt(cs)}. The King himself gave me the cup, and the crowd on the rails sang." : $"I won the Novice Plate at the Royal Park in {Fmt(cs)}. The King's Cup next.");
            if (race == 1) { LuminarStory.SetFlag("race:cup"); resultText += "\nThe King gives you the cup with his own hands!"; }
            else resultText += "\nThe King's Cup is open to you now.";
        }
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }
    static int Best(int race)
    {
        int best = 0; string pre = $"race:best:{race}:";
        foreach (var f in LuminarStory.Flags) if (f.StartsWith(pre) && int.TryParse(f.Substring(pre.Length), out int v) && (best == 0 || v < best)) best = v;
        return best;
    }
    static string Fmt(int cs) => cs <= 0 ? "-" : $"{cs / 6000}:{(cs / 100) % 60:00}.{cs % 100:00}";

    void ClosePick()
    {
        phase = Phase.Off;
        if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = false;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }
    void End()
    {
        phase = Phase.Off;
        foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear();
        if (ownBody != null) Destroy(ownBody);
        foreach (var h in horses) if (h != null) h.gameObject.SetActive(true);
        Park();
        if (orbit != null) orbit.enabled = true;
        if (knight != null)
        {
            if (knightReturn != null) LuminarGame.Place(knight, knightReturn.position, knightReturn.eulerAngles.y);
            if (knight.interactions != null) knight.interactions.ExternalLock = false;
        }
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    // ---------- the screens ----------
    void Styles()
    {
        if (big != null) return;
        if (whiteTex == null) { whiteTex = new Texture2D(1, 1); whiteTex.SetPixel(0, 0, Color.white); whiteTex.Apply(); }
        big = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        head = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, wordWrap = true }; head.normal.textColor = new Color(0.86f, 0.68f, 0.30f);
        label = new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true, richText = true }; label.normal.textColor = new Color(0.93f, 0.89f, 0.80f);
        small = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, richText = true, alignment = TextAnchor.MiddleCenter }; small.normal.textColor = new Color(0.85f, 0.82f, 0.74f);
        button = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true };
    }
    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, whiteTex); GUI.color = o; }

    void OnGUI()
    {
        if (phase == Phase.Off) return;
        Styles();
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));
        if (phase == Phase.Pick) DrawPick(); else DrawRace();
        GUI.matrix = keep;
    }

    void DrawPick()
    {
        Rect p = new Rect(340, 80, 1240, 920);
        Fill(new Rect(0, 0, 1920, 1080), new Color(0, 0, 0, 0.45f)); Fill(p, new Color(0.08f, 0.07f, 0.06f, 0.97f)); Fill(new Rect(p.x, p.y, p.width, 4), new Color(0.86f, 0.68f, 0.30f));
        GUI.Label(new Rect(p.x + 30, p.y + 16, 900, 44), "The King's Tourney: the Royal Park", head);
        for (int i = 0; i < R.Races.Length; i++)
        {
            bool open = i == 0 || LuminarStory.Flags.Contains("race:won:0"), on = race == i;
            Rect r = new Rect(p.x + 30 + i * 600, p.y + 70, 580, 120);
            Fill(r, on ? new Color(0.24f, 0.21f, 0.16f) : new Color(0.16f, 0.14f, 0.12f)); if (on) Fill(new Rect(r.x, r.y, r.width, 4), new Color(0.86f, 0.68f, 0.30f));
            GUI.Label(new Rect(r.x + 16, r.y + 8, 540, 32), R.Races[i].name + (LuminarStory.Flags.Contains("race:won:" + i) ? "  ✓" : ""), head);
            GUI.Label(new Rect(r.x + 16, r.y + 44, 540, 70), open ? R.Races[i].says + $"  <color=#9C9480>Best: {Fmt(Best(i))}</color>" : "<color=#8A8274>Win the Novice Plate first.</color>", label);
            GUI.enabled = open; if (GUI.Button(new Rect(r.x, r.y, r.width, r.height), GUIContent.none, GUIStyle.none)) race = i; GUI.enabled = true;
        }
        GUI.Label(new Rect(p.x + 30, p.y + 206, 600, 34), "Your mount", head);
        var mounts = Mounts();
        for (int i = 0; i < mounts.Count; i++)
        {
            var m = mounts[i]; bool on = pick == i;
            Rect r = new Rect(p.x + 30, p.y + 248 + i * 96, p.width - 60, 86);
            Fill(r, on ? new Color(0.24f, 0.21f, 0.16f) : new Color(0.16f, 0.14f, 0.12f));
            ColorUtility.TryParseHtmlString(m.coat, out Color c); Fill(new Rect(r.x, r.y, 8, r.height), c);
            GUI.Label(new Rect(r.x + 24, r.y + 8, 400, 32), $"{m.name}  <size=17><color=#9C9480>{m.blurb}</color></size>", label);
            Bar(new Rect(r.x + 460, r.y + 20, 180, 12), m.speed, new Color(0.88f, 0.69f, 0.25f), "speed");
            Bar(new Rect(r.x + 700, r.y + 20, 180, 12), m.stamina, new Color(0.37f, 0.83f, 0.42f), "breath");
            Bar(new Rect(r.x + 940, r.y + 20, 180, 12), m.jump, new Color(0.42f, 0.67f, 0.88f), "jumping");
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) pick = i;
        }
        if (LuminarCompanion.Current == null || LuminarCompanion.FormNow < 2) GUI.Label(new Rect(p.x + 30, p.y + 248 + mounts.Count * 96, p.width - 60, 30), "<color=#9C9480>Your companion can carry you here once it reaches its final form.</color>", label);
        GUI.Label(new Rect(p.x + 30, p.yMax - 160, p.width - 60, 80), "<color=#BFB29A>Steer: A / D or the stick picks your lane.  Urge: Space, left click or A, once a stride as the gold mark meets the beat.  Ease off to get your breath back; ride close behind a rival to draft.  Jump: Shift, right click or B, on the white line before each fence.</color>", label);
        if (GUI.Button(new Rect(p.x + 30, p.yMax - 70, 300, 52), "Ride!", button)) Begin();
        if (GUI.Button(new Rect(p.xMax - 250, p.yMax - 70, 220, 52), "Not today", button)) ClosePick();
    }
    void Bar(Rect r, float v, Color c, string name)
    {
        GUI.Label(new Rect(r.x, r.y + 14, r.width, 26), $"<size=15>{name}</size>", label);
        Fill(r, new Color(0.12f, 0.1f, 0.12f)); Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), c);
    }

    void DrawRace()
    {
        string ord = new[] { "1st", "2nd", "3rd", "4th" }[Mathf.Clamp(place - 1, 0, 3)];
        int cs = Mathf.RoundToInt(t * 100f);
        GUI.Label(new Rect(560, 24, 800, 40), $"<b>Lap {Lap(me.prog)} of {course.laps}</b>   ·   {ord}   ·   {Fmt(cs)}", new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 28 });
        if (Time.unscaledTime < callUntil)
        {
            var c = new GUIStyle(big); c.normal.textColor = new Color(0, 0, 0, 0.7f); GUI.Label(new Rect(262, 262, 1400, 100), call, c);
            c.normal.textColor = callCol; GUI.Label(new Rect(260, 260, 1400, 100), call, c);
        }
        if (phase == Phase.Done)
        {
            Rect p = new Rect(510, 330, 900, 360);
            Fill(p, new Color(0.08f, 0.07f, 0.06f, 0.95f)); Fill(new Rect(p.x, p.y, p.width, 4), new Color(0.86f, 0.68f, 0.30f));
            GUI.Label(new Rect(p.x + 30, p.y + 18, p.width - 60, 44), place == 1 ? "Victory!" : $"Finished {ord}", head);
            GUI.Label(new Rect(p.x + 30, p.y + 72, p.width - 60, 200), resultText, label);
            if (GUI.Button(new Rect(p.x + 30, p.yMax - 76, 260, 54), "Ride again", button)) { End(); Begin(); }
            if (GUI.Button(new Rect(p.x + 310, p.yMax - 76, 260, 54), "Another race", button)) { End(); phase = Phase.Pick; if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (GUI.Button(new Rect(p.x + 590, p.yMax - 76, 280, 54), "Leave the grounds", button)) End();
            return;
        }
        // breath
        Rect sb = new Rect(560, 900, 800, 14);
        Fill(new Rect(sb.x - 3, sb.y - 3, sb.width + 6, sb.height + 6), new Color(0.06f, 0.05f, 0.04f, 0.85f));
        Fill(new Rect(sb.x, sb.y, sb.width * me.stamina, sb.height), me.tired ? new Color(0.88f, 0.34f, 0.23f) : me.draft ? new Color(0.42f, 0.67f, 0.88f) : new Color(0.37f, 0.83f, 0.42f));
        // the stride: the gold mark runs across; the beat is at either end (the bright bands)
        Rect rb = new Rect(560, 930, 800, 26);
        Fill(new Rect(rb.x - 3, rb.y - 3, rb.width + 6, rb.height + 6), new Color(0.06f, 0.05f, 0.04f, 0.85f));
        Fill(rb, new Color(0.2f, 0.18f, 0.15f));
        Fill(new Rect(rb.x, rb.y, rb.width * R.Good, rb.height), new Color(0.18f, 0.48f, 0.23f)); Fill(new Rect(rb.xMax - rb.width * R.Good, rb.y, rb.width * R.Good, rb.height), new Color(0.18f, 0.48f, 0.23f));
        Fill(new Rect(rb.x, rb.y, rb.width * R.Perfect, rb.height), new Color(0.75f, 0.96f, 0.77f)); Fill(new Rect(rb.xMax - rb.width * R.Perfect, rb.y, rb.width * R.Perfect, rb.height), new Color(0.75f, 0.96f, 0.77f));
        float f = me.phase - Mathf.Floor(me.phase);
        Fill(new Rect(rb.x + rb.width * f - 3, rb.y - 6, 6, rb.height + 12), new Color(0.95f, 0.76f, 0.31f));
        // the next fence
        var nj = R.NextFence(course, me, 1e9f); string next = "";
        if (nj != null)
        {
            float to = nj.Value.d - course.takeoff - me.prog, e = to / Mathf.Max(4f, me.v);
            bool now = Mathf.Abs(e) <= me.mount.JumpWindow && me.air <= 0f;
            next = now ? $"<b><color=#BFF5C4>JUMP NOW!</color></b>  {nj.Value.kind.ToUpper()}" : $"Next fence: {nj.Value.kind.ToUpper()}, {Mathf.Max(0, Mathf.RoundToInt(to))} m to the line";
        }
        GUI.Label(new Rect(460, 965, 1000, 30), (me.draft ? "DRAFTING  ·  " : "") + next + "   ·   <color=#9C9480>Space / click / A: urge   ·   Shift / right click / B: jump   ·   A / D: lane</color>", small);
    }
}
