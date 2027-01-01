using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using S = LuminarSurfRules;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The surf breaks (LuminarSurfRules has the rules): one scene, SurfBreaks, laid out for whichever break you paddled out
// at: Thornwood Rivermouth, Saltmere Point, Sunfall Reef or Mistral Bluffs. The surfer at each one (LuminarSurfer, below)
// sets NextSpot. Sets roll in across a sea that moves around you; you paddle where you like, catch a wave, ride it.
//
// The scene: X along the beach, +Z out to sea, the break line at Z = 0, the waterline at about Z = -58, the beach behind.
//
// Controls. Catching a wave: left alone you drift to the right spot; when a swell's yours the screen says so, and one tap
// of RIDE (Space, left mouse, pad Ⓐ) does the rest. The left stick (WASD / arrows) still paddles you about; hold STALL
// (Shift, right mouse, pad Ⓑ) to come in. Riding: as before (the stick points the board,
// down the line is toward the shoulder on screen, RIDE pumps on the face and spins in the air, hold STALL to slow into the
// barrel). Tricks (stage 3): GRAB (E, pad Ⓧ) and TRICK (Q, pad Ⓨ) with the stick; both together when the SPECIAL meter is
// full throw the signature move (see LuminarSurfRules).
public sealed class LuminarSurf : MonoBehaviour
{
    public Material waveMat, lipMat, foamMat, seaMat, boardMat, waterMat;   // waterMat: Luminar/Surf Water, if this machine can run it
    public LuminarRig rider;          // the knight's stand-in on the board
    public Transform board; float boardNose = 1.18f, boardLift = 1f;
    public Renderer sea;              // the far sea, out past the moving water
    public string backScene = "LuminarWorld";
    public static string NextSpot = "saltmere";
    public static int NextHeat = -1;  // -2 just surf (no score, no clock); -1 a scored session; 0, 1, 2 a contest heat (Round 1, the Semifinal, the Final)
    [Range(0.7f, 1.4f)] public float stick = 1f;   // how quickly the board answers the stick: 0.7 mellow .. 1.4 sharp
    public LuminarRig[] rivalRigs = new LuminarRig[3];   // the rivals' stand-ins, each on his own board (a contest)
    public Transform[] rivalBoards = new Transform[3];
    readonly Transform[] rivalRoots = new Transform[3];

    public static bool Running { get; private set; }
    S R; 
    Transform riderRoot, tilt; LuminarSurfBody man;   // man: how he moves on it, as on the phone
    LuminarKnight knight; LuminarOrbit orbit; readonly List<Renderer> hidden = new List<Renderer>();
    string call = ""; Color callCol = Color.white; float callUntil; int seenCall;
    bool awarded, leaving, newBest, spGiven = true; int best; float camT; Vector3 camP, camL; bool camInit; float camYaw; int camReturns; float roll;
    Texture2D rippleTex;

    // ---------- spray ----------
    class Puff { public Transform t; public Vector3 v; public float life, max, size; }
    readonly List<Puff> pool = new List<Puff>(), glory = new List<Puff>(); int poolI, gloryI;
    void PuffAt(Vector3 at, Vector3 v, float size, float life, bool gold = false)
    {
        var list = gold ? glory : pool; if (list.Count == 0) return;
        var p = gold ? list[gloryI = (gloryI + 1) % list.Count] : list[poolI = (poolI + 1) % list.Count]; p.t.position = at; p.v = v; p.life = p.max = life; p.size = size; p.t.gameObject.SetActive(true);
    }
    void Puffs(float dt)
    {
        var cam = UnityEngine.Camera.main;
        foreach (var p in Both())
        {
            if (p.life <= 0) continue;
            p.life -= dt; p.t.position += p.v * dt; p.v.y -= 6f * dt; p.v *= 1f - dt * 1.2f;
            float f = Mathf.Max(0f, p.life / p.max); if (cam != null) p.t.gameObject.SetActive((p.t.position - cam.transform.position).sqrMagnitude > 7f); p.t.localScale = Vector3.one * p.size * 1.7f * (0.5f + 1.1f * (1f - f)) * Mathf.Min(1f, f * 2f); if (cam != null) p.t.rotation = cam.transform.rotation;
            if (p.life <= 0) p.t.gameObject.SetActive(false);
        }
    }
    static Sprite Dot(Color c)
    {
        const int N = 64; var t = new Texture2D(N, N); t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            float d = Mathf.Clamp01(new Vector2(x - 31.5f, y - 31.5f).magnitude / 31f); c.a = d < 0.45f ? Mathf.Lerp(0.85f, 0.42f, d / 0.45f) : Mathf.Lerp(0.42f, 0f, (d - 0.45f) / 0.55f); t.SetPixel(x, y, c);
        }
        t.Apply(); return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
    }
    IEnumerable<Puff> Both() { foreach (var p in pool) yield return p; foreach (var p in glory) yield return p; }
    // a point in a wave's curl frame → the scene (local to this object)
    static Vector3 C(S.Wave w, float x, float y, float z) => new Vector3(w.CurlX + w.dir * x, y, w.crestZ - z);
    Vector3 World(Vector3 local) => transform.TransformPoint(local);

    void Awake()
    {
        R = new S();
        R.spray = (x, y, z, n) => { if (R.W == null) return; for (int i = 0; i < n; i++) PuffAt(World(C(R.W, x, y, z)), new Vector3(Random.Range(-2f, 2f), 2f + Random.value * 4f, Random.Range(-2f, 2f)), 0.7f, 0.9f); };
        waveMat = new Material(waveMat); lipMat = new Material(lipMat);   // (our own copies: the palette goes on them below)
        seaSkin = MakeSkin("The Moving Sea", NX, NZ, waveMat);
        for (int i = 0; i < skins.Length; i++) skins[i] = MakeSkin("A Wave", WC, WB.Length + WS + 1, waveMat);
        for (int i = 0; i < lips.Length; i++) lips[i] = MakeSkin("A Thrown Lip", 34, 15, lipMat, true);
        var bursts = new Sprite[6]; for (int i = 0; i < 6; i++) bursts[i] = LuminarSurfSky.Burst((i + 1) * 3.1f); Sprite goldDot = Dot(new Color(1f, 0.84f, 0.43f));
        for (int i = 0; i < 230; i++)
        {
            bool gold = i >= 170; var s = new GameObject(gold ? "Glory" : "Spray"); s.transform.SetParent(transform, false);
            s.AddComponent<SpriteRenderer>().sprite = gold ? goldDot : bursts[i % 6]; s.SetActive(false); (gold ? glory : pool).Add(new Puff { t = s.transform });
        }
        riderRoot = new GameObject("Rider").transform; riderRoot.SetParent(transform, false);
        tilt = new GameObject("Tilt").transform; tilt.SetParent(riderRoot, false);
        if (board != null) { board.SetParent(tilt, false); board.localPosition = Vector3.zero; board.localRotation = Quaternion.identity; }
        if (rider != null) { rider.transform.SetParent(tilt, false); var c = rider.GetComponent<Collider>(); if (c != null) Destroy(c); man = LuminarSurfBody.Bind(rider, tilt, board); }
        for (int i = 0; i < rivalRigs.Length; i++)
        {
            if (rivalRigs[i] == null) continue;
            var rr = new GameObject("Rival " + (i + 1)).transform; rr.SetParent(transform, false); rivalRoots[i] = rr;
            if (rivalBoards[i] != null) { rivalBoards[i].SetParent(rr, false); rivalBoards[i].localPosition = Vector3.zero; rivalBoards[i].localRotation = Quaternion.identity; }
            rivalRigs[i].transform.SetParent(rr, false); var c = rivalRigs[i].GetComponent<Collider>(); if (c != null) Destroy(c);
        }
        rippleTex = new Texture2D(64, 64); rippleTex.wrapMode = TextureWrapMode.Repeat;
        var rnd = new System.Random(1234567);
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
        {
            float n = 0.5f + 0.25f * Mathf.Sin(x * 0.39f + y * 0.11f) + 0.15f * Mathf.Sin(y * 0.6f - x * 0.2f) + 0.1f * (float)rnd.NextDouble();
            rippleTex.SetPixel(x, y, Color.Lerp(new Color(0.78f, 0.88f, 0.94f), Color.white, n));
        }
        rippleTex.Apply();
        if (sea != null) { sea.material.mainTexture = rippleTex; sea.material.mainTextureScale = new Vector2(24f, 24f); }
        var spot = S.SpotFor(NextSpot);
        foreach (var f in LuminarStory.Flags) { string pre = "surf:best:" + spot.key + ":"; if (f.StartsWith(pre) && int.TryParse(f.Substring(pre.Length), out int b) && b > best) best = b; }
        LuminarSurfShores.Build(transform, spot.key, sea, waveMat, lipMat);
        var palette = Palette(waveMat.color, lipMat.color);
        lipMat.EnableKeyword("_EMISSION"); if (lipMat.HasProperty("_EmissionColor")) lipMat.SetColor("_EmissionColor", waveMat.color * 0.35f);   // daylight through the lip, seen from inside
        waveMat.mainTexture = lipMat.mainTexture = palette; waveMat.color = lipMat.color = Color.white;
        // the hour at this break: its sky, its sun, and the water that takes their light
        var hour = LuminarSurfSky.Of(spot.key); dome = LuminarSurfSky.Dome(transform, LuminarSurfSky.Paint(hour)); RenderSettings.fogColor = hour.hor; RenderSettings.fogStartDistance = spot.key == "mistral" ? 70f : 100f; RenderSettings.fogEndDistance = spot.key == "thornwood" ? 360f : spot.key == "outerbank" ? 720f : 460f; if (spot.sea && UnityEngine.Camera.main != null) UnityEngine.Camera.main.farClipPlane = 1100f;
        RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(hour.zen, hour.hor, 0.6f), Color.white, 0.35f) * (hour.amb * 1.15f); RenderSettings.ambientEquatorColor = hour.hor * (hour.amb * 0.95f); var sunL = RenderSettings.sun; if (sunL == null) { var sg = GameObject.Find("Directional Light"); sunL = sg != null ? sg.GetComponent<Light>() : null; } if (sunL != null) { sunL.color = Color.Lerp(hour.sunCol, Color.white, 0.35f); sunL.intensity = 1.75f * hour.light; }
        if (waterMat != null && waterMat.shader != null && waterMat.shader.isSupported)
        {
            Texture2D net = LuminarSurfSky.Net(), rip = LuminarSurfSky.Ripples(); Color seaCol = sea != null ? sea.material.color : Color.white;
            Material Water(bool far) { var m = new Material(waterMat); m.SetTexture("_Net", net); m.SetTexture("_Rip", rip); m.SetFloat("_Far", far ? 1f : 0f); m.SetFloat("_Glit", hour.glit); m.SetVector("_SunDir", transform.TransformDirection(hour.sun.normalized)); m.SetColor("_SunCol", hour.sunCol); m.SetColor("_Hor", hour.hor); m.SetColor("_Zen", hour.zen); m.SetColor("_BaseColor", far ? seaCol : Color.white); if (!far) m.SetTexture("_MainTex", palette); return m; }
            waveMat = Water(false); lipMat = Water(false); wetMats = new[] { waveMat, lipMat, Water(true) }; seaSkin.show.sharedMaterial = waveMat; foreach (var k in skins) k.show.sharedMaterial = waveMat; foreach (var k in lips) k.show.sharedMaterial = lipMat; if (sea != null) sea.sharedMaterial = wetMats[2];
        }
        if (spot.key == "outerbank" && sea != null) { var more = Instantiate(sea.gameObject, sea.transform.parent); more.name = "The sea he came by"; more.transform.localPosition = new Vector3(0f, -0.10f, -(200f + 345f)); more.transform.localScale = new Vector3(160f, 1f, 70f); }   // (no beach: the sea goes on behind him)
        if (spot.sea) hullAt = spot.key == "outerbank" ? new Vector3(70f, 0f, 165f) : new Vector3(-62f, 0f, 142f); if (spot.sea) hull9 = LuminarShip.Borrow(transform); if (hull9 != null) Anchored();
        MakeShadow();
    }
    // his own ship, riding at anchor in the channel, as he left her
    Transform hull9; Vector3 hullAt; void Anchored() { float T = Time.time; hull9.localPosition = hullAt + Vector3.up * (0.15f + 0.35f * Mathf.Sin(T * 0.8f)); hull9.localRotation = Quaternion.Euler(-2f * Mathf.Sin(T * 0.9f), (hullAt.x > 0f ? 65f : 111f) + 3.4f * Mathf.Sin(T * 0.17f), 2.9f * Mathf.Sin(T * 0.7f + 1f)); }
    Transform dome; Material[] wetMats;
    // ---------- his shadow ----------
    // lying on the wave under him, bending with it; the higher he flies the fainter and wider it gets, so you can see how high he is
    const int SHN = 7; Mesh shadM; MeshRenderer shadS; readonly Vector3[] shadV = new Vector3[SHN * SHN]; readonly Color[] shadC = new Color[SHN * SHN];
    void MakeShadow()
    {
        const int N = 48; var tx = new Texture2D(N, N); tx.wrapMode = TextureWrapMode.Clamp; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = x / (N - 1f) * 2 - 1, v = y / (N - 1f) * 2 - 1; tx.SetPixel(x, y, new Color(0.01f, 0.07f, 0.11f, Mathf.Min(1f, Mathf.Max(0f, 1 - Mathf.Sqrt(u * u + v * v)) * 1.9f))); } tx.Apply();
        var uv = new Vector2[SHN * SHN]; var t = new List<int>(); for (int i = 0; i < SHN; i++) for (int j = 0; j < SHN; j++) { uv[i * SHN + j] = new Vector2(i / (SHN - 1f), j / (SHN - 1f)); if (i < SHN - 1 && j < SHN - 1) { int a = i * SHN + j; t.Add(a); t.Add(a + 1); t.Add(a + SHN); t.Add(a + 1); t.Add(a + SHN + 1); t.Add(a + SHN); } }
        var g = new GameObject("His Shadow"); g.transform.SetParent(transform, false); shadM = new Mesh { name = "His Shadow", vertices = shadV, uv = uv, triangles = t.ToArray() }; shadM.MarkDynamic(); g.AddComponent<MeshFilter>().sharedMesh = shadM; shadS = g.AddComponent<MeshRenderer>(); var m = new Material(Shader.Find("Sprites/Default")); m.mainTexture = tx; m.renderQueue = 3005; shadS.sharedMaterial = m; shadS.enabled = false;
    }
    void Shadow()
    {
        var w = R.W; bool on = w != null && (R.phase == S.Phase.Ride || R.phase == S.Phase.Kick) && R.floatT <= 0f && R.lipTrickT <= 0f; shadS.enabled = on; if (!on) return;
        Vector3 at = riderRoot.localPosition; float up = Mathf.Max(0f, at.y - R.SeaHeight(at.x, at.z)), k = 1f + up * 0.16f, hx = w.dir * Mathf.Cos(R.th), hz = Mathf.Sin(R.th), sp = R.air != null ? R.air.spin * w.dir : 0f, cs = Mathf.Cos(sp), sn = Mathf.Sin(sp), fx = hx * cs - hz * sn, fz = hx * sn + hz * cs, L = (R.bd is LuminarSurfBoards.Shape b ? b.len : 2.3f) * 0.62f * k, W1 = 0.62f * k; var c = new Color(1f, 1f, 1f, 0.62f / (1f + up * 0.35f));
        for (int i = 0; i < SHN; i++) for (int j = 0; j < SHN; j++) { float a = (i / (SHN - 1f) * 2 - 1) * W1, q = (j / (SHN - 1f) * 2 - 1) * L, x = at.x + fx * q - fz * a, z = at.z + fz * q + fx * a; shadV[i * SHN + j] = new Vector3(x, R.SeaHeight(x, z) + 0.09f, z); shadC[i * SHN + j] = c; }
        shadM.vertices = shadV; shadM.colors = shadC; shadM.RecalculateBounds();
    }
    // where the lip comes down, the water blows up
    void LipSplash()
    {
        foreach (var w in R.waves)
        {
            if (!w.broken || w.fade < 0.2f || w.hush > 0.3f) continue; float open = S.LipOpenOf(w); if (open < 0.3f) continue;
            for (int n = 0; n < 2; n++)
            {
                if (Random.value > 0.8f * open * w.fade) continue; float x = 0.5f - Random.value * (S.TubeLen(w) + 2f), z = S.LipROf(w, x) * open * 1.05f + 0.4f; if (w == R.W && R.tube > 0 && Mathf.Abs(x - R.x) < 5f) continue;
                PuffAt(World(C(w, x, S.Height(w, x, z) + 0.4f, z)), transform.TransformVector(new Vector3(w.dir * (w.CurlSpeed * 0.5f - 1f), 2.5f + Random.value * 3.5f * Mathf.Min(1.6f, w.A0 / 4f), -1.5f - Random.value * 2.5f)), 0.7f + Random.value * 0.6f + w.A0 * 0.09f, 1f);
            }
        }
    }

    void Start()
    {
        knight = LuminarKnight.Main;
        if (knight != null)
        {
            orbit = knight.orbit; if (orbit != null) orbit.enabled = false;
            foreach (var r in knight.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
            if (knight.interactions != null) knight.interactions.ExternalLock = true; knight.enabled = false;   // (the keys are the surfer's now)
        }
        foreach (var h in FindObjectsByType<LuminarHud>(FindObjectsSortMode.None)) { var c = h.GetComponentInParent<Canvas>(); if (c == null) c = h.GetComponentInChildren<Canvas>(); if (c != null && c.enabled) { c.enabled = false; screens.Add(c); } }   // the surf has a page of its own: the road's bars and buttons come back with him
        OutOfSight();
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        var mine = LuminarSurfBoards.Mine(); R.bd = mine.Board; boardNose = mine.Board.N; boardLift = mine.Board.len * mine.Board.len / 5.29f;
        if (board != null && boardMat != null) { foreach (Transform q in board) q.gameObject.SetActive(false); LuminarSurfBoards.Build(mine, boardMat, board); }   // his own board, as he chose it
        var suit = rider != null ? rider.GetComponent<LuminarWetsuit>() : null; if (suit != null) suit.Wear(LuminarSurfPrizes.Wearing()); if (rider != null && LuminarSurfPrizes.Wearing().pal == null) LuminarSuit.Dress(rider, null);   // (no wetsuit: the armour he came in)
        slainSeen = 0; foreach (var f in LuminarStory.Flags) if (f.StartsWith(Feel) && int.TryParse(f.Substring(Feel.Length), out int q) && q >= 0 && q < 3) feel = q; R.sens = Feels[feel]; R.Begin(NextSpot, NextHeat); Running = true;
        for (int i = 0; i < rivalRoots.Length; i++) if (rivalRoots[i] != null) rivalRoots[i].gameObject.SetActive(i < R.rivals.Count);
    }
    void OnDestroy() { Running = false; }
    // the knight and his companion wait on the beach, out of sight: with whatever is put on them after the start too (his shield, his scabbard, the companion itself)
    readonly List<Canvas> screens = new List<Canvas>(); float lookAgain;
    void OutOfSight()
    {
        if (knight != null) foreach (var r in knight.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
        foreach (var body in FindObjectsByType<LuminarCompanionBody>(FindObjectsSortMode.None)) foreach (var r in body.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
    }
    void Return() { foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear(); foreach (var c in screens) if (c != null) c.enabled = true; screens.Clear(); }

    // ---------- the pad ----------
    S.Pad Read()
    {
        var p = new S.Pad(); var kb = Keyboard.current; var mouse = Mouse.current; var pad = Gamepad.current;
        if (kb != null)
        {
            p.x += (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0);
            p.y += (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0);
            p.ride |= kb.spaceKey.wasPressedThisFrame; p.rideHeld |= kb.spaceKey.isPressed;
            p.stall |= kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame;
            p.stallHeld |= kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
        }
        if (kb != null) { p.grab |= kb.eKey.wasPressedThisFrame; p.grabHeld |= kb.eKey.isPressed; p.trick |= kb.qKey.wasPressedThisFrame; p.trickHeld |= kb.qKey.isPressed; p.sig |= kb.fKey.wasPressedThisFrame; }
        if (pad != null) { p.grab |= pad.buttonWest.wasPressedThisFrame; p.grabHeld |= pad.buttonWest.isPressed; p.trick |= pad.buttonNorth.wasPressedThisFrame; p.trickHeld |= pad.buttonNorth.isPressed; p.sig |= pad.rightShoulder.wasPressedThisFrame; }
        if (mouse != null) { p.ride |= mouse.leftButton.wasPressedThisFrame; p.rideHeld |= mouse.leftButton.isPressed; p.stall |= mouse.rightButton.wasPressedThisFrame; p.stallHeld |= mouse.rightButton.isPressed; }
        if (pad != null)
        {
            var st = pad.leftStick.ReadValue() + pad.dpad.ReadValue(); p.x += st.x; p.y += st.y;
            p.ride |= pad.buttonSouth.wasPressedThisFrame; p.rideHeld |= pad.buttonSouth.isPressed; p.stall |= pad.buttonEast.wasPressedThisFrame; p.stallHeld |= pad.buttonEast.isPressed;
        }
        p.x = Mathf.Clamp(p.x, -1f, 1f); p.y = Mathf.Clamp(p.y, -1f, 1f);
        if (pad != null && (pad.leftStick.ReadValue().sqrMagnitude > 0.1f || pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed || pad.buttonNorth.isPressed)) byPad = true; else if ((kb != null && kb.anyKey.isPressed) || (mouse != null && mouse.leftButton.isPressed)) byPad = false;
        // in the line-up the camera always looks out to sea, so the stick is simply the way you want to go
        if (R.phase != S.Phase.Paddle && R.W != null && R.W.dir < 0) p.x = -p.x;   // a left: down the line is to the left on screen
        return p;
    }

    void Update()
    {
        if (hull9 != null) Anchored();
        if (leaving) return;
        float dt = Time.deltaTime; if (Time.time > lookAgain) { lookAgain = Time.time + (Time.timeSinceLevelLoad < 3f ? 0f : 0.5f); OutOfSight(); }
        dt = Mathf.Min(dt, 0.05f); if (Paused()) return; dt *= Tempo(dt); bool done = R.Tick(dt, Read());
        if (R.dragons > slainSeen) { LuminarSurfPrizes.Slay(R.dragons - slainSeen); slainSeen = R.dragons; if (LuminarSurfPrizes.Slain() == 10) LuminarJournal.Toast("Ten dragons slain: the Dragon's Fang is yours"); }
        if (R.dragons > 0 && !LuminarStory.Flags.Contains("surf:dragon")) { LuminarStory.SetFlag("surf:dragon"); LuminarJournal.Toast("New board design: Dragon Scales"); }
        if (R.callSerial != seenCall) { seenCall = R.callSerial; call = R.free ? System.Text.RegularExpressions.Regex.Replace(R.lastCall, @"( \+\d+( ×\d+)?| — lost \d+)$", "") : R.lastCall; ColorUtility.TryParseHtmlString(R.lastCallCol, out callCol); callUntil = Time.unscaledTime + 1.4f; }
        if (R.phase == S.Phase.Results && !awarded) Award();
        if (done) Leave();
        flowV += ((R.W != null && R.phase != S.Phase.Paddle && R.phase != S.Phase.Results ? 5f : 0f) - flowV) * Mathf.Min(1f, dt * 2f); flow += flowV * dt;
        if (sound == null) sound = new GameObject("Surf Sound").AddComponent<LuminarSurfSound>(); sound.Tick(R, dt); foreach (var g in road.Tick(R)) sound.Star();
        Draw(dt);
    }
    // time hangs a moment at the top of a great leap, and catches when the giant lands
    float slamT; int slamsWas;
    float Tempo(float dt)
    {
        if (R.slams > slamsWas && R.bd.key == "goliath") slamT = 0.16f; slamsWas = R.slams; if (slamT > 0f) { slamT -= dt; return 0.22f; }
        if (R.phase == S.Phase.Ride && R.air != null && R.air.sig) { float k = Mathf.Max(0f, 1f - Mathf.Abs(R.air.vy - 0.6f) / 2.4f); return 1f - 0.55f * k * k * (3f - 2f * k); } return 1f;
    }

    // ---------- a rest from it ---------- Esc, or Start on the pad: stay, change how the board answers, or go back to the beach
    const string Feel = "surf:feel="; static readonly float[] Feels = { 0.7f, 1f, 1.4f }; static readonly string[] FeelNames = { "Mellow", "Smooth", "Sharp" };
    bool paused, byPad, tilted; int choice, feel = 1;
    bool Paused()
    {
        var kb = Keyboard.current; var pad = Gamepad.current; bool key = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
        if (!paused) { if (!key) return false; if (R.phase == S.Phase.Results) { if (R.resT > 1f) Leave(); return leaving; } paused = true; choice = 0; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; return true; }
        if (key || (pad != null && pad.buttonEast.wasPressedThisFrame)) { Resume(); return true; }
        float y = pad != null ? pad.leftStick.ReadValue().y + pad.dpad.ReadValue().y : 0f; int step = (kb != null && (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)) || (y < -0.5f && !tilted) ? 1 : (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)) || (y > 0.5f && !tilted) ? -1 : 0; tilted = Mathf.Abs(y) > 0.5f; choice = (choice + step + 3) % 3;
        if ((kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) || (pad != null && pad.buttonSouth.wasPressedThisFrame)) Choose(choice); return true;
    }
    void Resume() { paused = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
    void Choose(int i)
    {
        if (i == 0) Resume();
        else if (i == 1) { feel = (feel + 1) % 3; R.sens = Feels[feel]; LuminarStory.ClearFlags(Feel); LuminarStory.SetFlag(Feel + feel); }
        else { Resume(); if (R.free || R.phase == S.Phase.Results) Leave(); else R.ComeIn(); }   // (a scored session or a heat: what he's earned so far is counted up first)
    }
    LuminarSurfSound sound; readonly LuminarSurfRoad road = new LuminarSurfRoad();

    void Award()
    {
        if (R.free) { awarded = true; return; }   // just surfing: no purse, no ladder
        if (R.heat) { AwardHeat(); return; }
        awarded = true; var t = R.tier; var spot = R.spot;
        if (knight != null) { LuminarProgress.AddGold(knight, R.gold); LuminarProgress.GainXp(knight, t.xp); }
        int ti = System.Array.IndexOf(S.Tiers, t);
        // the browser gave its skill point every time: here once for each of the two top tiers (at any break)
        if (t.sp > 0) { string f = ti == 0 ? "sp:surf:narrow" : "sp:surf:golden"; if (!LuminarStory.Flags.Contains(f)) LuminarStory.SetFlag(f); else spGiven = false; }
        newBest = R.score > best;
        if (newBest)
        {
            string pre = "surf:best:" + spot.key + ":";
            foreach (var f in new List<string>(LuminarStory.Flags)) if (f.StartsWith(pre)) LuminarStory.ClearFlag(f);
            LuminarStory.SetFlag(pre + R.score); best = R.score;
        }
        string tf = "surf:tier:" + spot.key + ":" + (S.Tiers.Length - 1 - ti);
        if (!LuminarStory.Flags.Contains(tf) && ti <= 3)
        {
            LuminarStory.SetFlag(tf);
            LuminarJournal.Write(tf, spot.place, ti == 0 ? $"I rode the Narrow Way at {spot.name}: {R.score} grace in a session, and out of the barrel clean."
                : ti == 1 ? $"A Golden Barrel at {spot.name}: {R.score} grace in a session."
                : ti == 2 ? $"A Silver Curl at {spot.name}: {R.score} grace."
                : $"My first Bronze Conch at {spot.name}: {R.score} grace.");
        }
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }

    int heatXp, slainSeen;
    void AwardHeat()
    {
        awarded = true; var spot = R.spot;
        heatXp = new[] { 60, 35, 20, 10 }[Mathf.Clamp(R.place - 1, 0, 3)] * (1 + R.round);
        if (knight != null) { LuminarProgress.AddGold(knight, R.gold); LuminarProgress.GainXp(knight, heatXp); }
        if (R.Advances)
        {
            string f = "surf:round:" + spot.key + ":" + (R.round + 1);
            if (!LuminarStory.Flags.Contains(f)) LuminarStory.SetFlag(f);
        }
        if (R.Champion)
        {
            string f = "surf:champ:" + spot.key;
            if (!LuminarStory.Flags.Contains(f))
            {
                var had = LuminarSurfPrizes.AllWon(); LuminarStory.SetFlag(f);
                foreach (var p in LuminarSurfPrizes.AllWon()) if (!had.Contains(p)) LuminarJournal.Toast((p.pal != null ? "A wetsuit: " : "A trophy: ") + p.name);
                LuminarSurfRoad.Give(true);
                var me = R.standings.Find(q => q.you);
                LuminarJournal.Write(f, spot.place, $"I won the contest at {spot.name}: the Final, {me.a:0.00} and {me.b:0.00} for {me.total:0.00}. {S.RivalsFor(spot.key)[0].name} {(spot.sea ? "came aboard my ship" : "shook my hand on the beach")} and called me champion of the break.");
            }
        }
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }

    void Leave()
    {
        if (R.spot.sea) LuminarShip.ComingHome = true;   // (back at the wheel, where he dropped anchor)
        if (R.heat)
        {
            leaving = true; Running = false;
            Return();
            if (orbit != null) orbit.enabled = true;
            if (knight != null) { knight.enabled = true; if (knight.interactions != null) knight.interactions.ExternalLock = false; }
            string ord = new[] { "1st", "2nd", "3rd", "4th" }[Mathf.Clamp(R.place - 1, 0, 3)];
            LuminarJournal.Toast($"{R.spot.name}, {S.RoundName(R.round)}: {ord}{(R.Champion ? " — champion!" : R.Advances ? " — through!" : "")} · +{R.gold} gold · +{heatXp} XP");
            if (LuminarGame.Current != null) LuminarGame.Current.Travel(backScene, R.spot.gate); else UnityEngine.SceneManagement.SceneManager.LoadScene(backScene);
            return;
        }
        leaving = true; Running = false;
        var t = R.tier ?? S.Tiers[S.Tiers.Length - 1];
        Return();
        if (orbit != null) orbit.enabled = true;
        if (knight != null) { knight.enabled = true; if (knight.interactions != null) knight.interactions.ExternalLock = false; }
        if (R.free) LuminarJournal.Toast($"{R.spot.name}: {R.wavesRidden} waves, {R.barrelsMade} barrels. A good session.");
        else LuminarJournal.Toast($"{R.spot.name}: {t.name} — {R.score} grace · +{R.gold} gold · +{t.xp} XP{(t.sp > 0 && spGiven ? " · +1 skill point" : "")}{(newBest ? " · a new best!" : "")}");
        if (LuminarGame.Current != null) LuminarGame.Current.Travel(backScene, R.spot.gate);
        else UnityEngine.SceneManagement.SceneManager.LoadScene(backScene);
    }

    // ---------- the water ----------
    // The sea is a plain grid round you; the three swells nearest you wear a skin of their own, fine where it matters (close-set
    // round the curl, and up the face from trough to lip), and a lip. Everything is coloured through one small palette
    // (texture U = foam, V = deep water .. sunlit lip), so no special shader's needed.
    class Skin { public Mesh mesh; public MeshRenderer show; public int nx, nz, dir; public bool twoSided; public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); }
    Skin seaSkin; readonly Skin[] skins = new Skin[3], lips = new Skin[5];
    Skin MakeSkin(string n, int nx, int nz, Material m, bool twoSided = false)
    {
        var go = new GameObject(n); go.transform.SetParent(transform, false);
        var k = new Skin { mesh = new Mesh { name = n }, nx = nx, nz = nz, twoSided = twoSided }; k.mesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = k.mesh; k.show = go.AddComponent<MeshRenderer>(); k.show.sharedMaterial = m; k.show.enabled = false; return k;
    }
    // hand the points over; the triangles only when new, or when a skin moves from a right to a left (the winding turns over)
    void Finish(Skin k, int dir)
    {
        int n = k.nx * k.nz;
        if (k.twoSided) for (int i = 0; i < n; i++) { k.v.Add(k.v[i]); k.uv.Add(k.uv[i]); }   // a second face for the underside, with its own normals
        k.mesh.SetVertices(k.v); k.mesh.SetUVs(0, k.uv);
        if (k.dir != dir)
        {
            k.dir = dir; var t = new List<int>();
            void Quad(int a, int b, int c, int d, bool flip) { if (!flip) { t.Add(a); t.Add(b); t.Add(c); t.Add(c); t.Add(b); t.Add(d); } else { t.Add(a); t.Add(c); t.Add(b); t.Add(c); t.Add(d); t.Add(b); } }
            // rows run toward the shore (-Z) on a wave and out to sea (+Z) on the plain grid; columns run along dir
            bool up = k == seaSkin ? true : dir < 0;
            for (int i = 0; i < k.nx - 1; i++) for (int j = 0; j < k.nz - 1; j++)
            {
                int a = i * k.nz + j, b = a + 1, c = a + k.nz, d = c + 1;
                Quad(a, b, c, d, !up); if (k.twoSided) Quad(a + n, b + n, c + n, d + n, up);
            }
            k.mesh.SetTriangles(t, 0);
        }
        k.mesh.RecalculateNormals(); k.mesh.RecalculateBounds(); k.show.enabled = true;
    }
    static Texture2D Palette(Color sea, Color lip)
    {
        const int N = 64; var tx = new Texture2D(N, N); tx.wrapMode = TextureWrapMode.Clamp; Color foam = new Color(0.93f, 0.97f, 0.99f);
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            float v = y / (N - 1f), f = x / (N - 1f);
            Color c = v < 0.5f ? Color.Lerp(sea * 0.6f, sea * 1.08f, v * 2f) : Color.Lerp(sea * 1.08f, lip, v * 2f - 1f); c = Color.Lerp(c, foam, f); c.a = 1f; tx.SetPixel(x, y, c);
        }
        tx.Apply(); return tx;
    }
    float LipVis(S.Wave w, bool other = false) => !other && w == R.W && R.partT > 0f ? 1f : Mathf.Max(S.LipOpenOf(w, other), w.broken ? 0.16f * w.fade * Mathf.Min(1f, w.tb / 1.5f) : 0f);   // a soft wave only spills
    float Wash(S.Wave w, bool other, float x, float rz)   // the foam on one shoulder, x from its own curl
    {
        float L = S.TubeLen(w, other), back = 0.8f - L - x, f = 0f, land = S.LipROf(w, x) * LipVis(w, other);
        if (back > 0f && rz > -2.5f) f = Mathf.Min(1f, back / 2.4f) * 0.95f * (rz < w.F * 0.8f ? 1f : Mathf.Max(0f, 1f - (rz - w.F * 0.8f) / (w.F * 0.6f)));
        if (L > 1f && x < 3f && rz > land * 0.8f) f = Mathf.Max(f, 0.95f * Mathf.Max(0f, 1f - Mathf.Abs(rz - land * 1.12f) / 1.7f) * Mathf.Min(1f, (3f - x) / 2f));   // where the lip lands
        if (x > -L && x < 12f) f = Mathf.Max(f, 0.7f * Mathf.Max(0f, 1f - Mathf.Abs(rz + 0.1f) / 0.5f) * (1f - Mathf.Max(0f, x) / 12f));   // the crest, feathering
        return f;
    }
    // the water at a spot on a wave: darker in the trough, lit through near the lip, ripples that stay put in the sea while the
    // wave runs through them, and foam (lacy where it's spreading, left lying on the water behind)
    // The wave is always running in under the water, so the water's always running up the wave: from the flat, up the face and over
    // the lip. "flow" is how far it's run (the wave itself hardly moves in the scene; this is what makes it live).
    float flow, flowV;
    Vector2 Water(S.Wave w, float rx, float rz, float h)
    {
        float shade = 0.74f + 0.32f * Mathf.Min(1f, h / 3.5f), glow = 0f, foam = 0f, t = R.t;
        if (w != null)
        {
            float q = rz >= 0f ? Mathf.Max(0f, 1f - rz / w.F) : Mathf.Max(0f, 1f + rz / 5f), st = S.SteepAt(w, rx), wx = w.dir * rx + w.CurlX, wz = w.crestZ - rz;
            float fz = wz - flow, run = Mathf.Sin(wx * 1.35f + 1.5f * Mathf.Sin(fz * 0.42f)) * Mathf.Sin(fz * 1.25f + 1.3f * Mathf.Sin(wx * 0.55f)); shade += Mathf.Min(1f, h * 1.5f) * (0.13f * run + 0.03f * Mathf.Sin(wx * 4.7f + fz * 1.3f));
            float fleck = w.broken && rz > -1f ? 0.5f * Mathf.Max(0f, run - 0.62f) / 0.38f * Mathf.Min(1f, h) * Mathf.Max(0f, 1f - Mathf.Max(0f, rx) / 26f) : 0f;   // scraps of foam, carried up with it
            glow = Mathf.Min(0.8f, q * q * (0.2f + 0.55f * st) * Mathf.Min(1f, h / 1.5f));
            if (w.broken)
            {
                float k = S.Side(w, rx); foam = (k > 0f ? Wash(w, false, rx, rz) * k : 0f) + (k < 1f ? Wash(w, true, -rx - w.Span, rz) * (1f - k) : 0f);
                float lace = 0.5f + 0.5f * Mathf.Sin(wx * 2.3f + Mathf.Sin(wz * 1.7f + t) * 1.6f) * Mathf.Sin(wz * 2.1f + Mathf.Sin(wx * 1.3f - t * 0.8f) * 1.8f);
                foam *= foam > 0.75f ? 0.86f + 0.14f * lace : 0.45f + 0.55f * lace;
                if (rz < -2f && rx < 0f && rx > -w.Span) foam = Mathf.Max(foam, 0.5f * lace * Mathf.Max(0f, 1f + (rz + 2f) / 14f));
            }
            else if (w.g > 0.75f) foam = 0.45f * (w.g - 0.75f) / 0.25f * Mathf.Max(0f, 1f - Mathf.Abs(rz) / 0.5f) * Mathf.Max(0f, 1f - Mathf.Abs(rx) / 14f);
            foam = Mathf.Max(foam, fleck) * w.fade;
            // round a barrel the water's drawn up in bright streaks that run along the tube
            if (w.broken && rx < 7f && rx > -14f && rz >= 0f)
            {
                float tb = S.LipOpenOf(w) * Mathf.Min(1f, (7f - rx) / 5f);
                if (tb > 0.05f) { float sk = Mathf.Max(0f, Mathf.Sin(q * 21f - wx * w.dir * 0.75f - t * 3.2f + 1.3f * Mathf.Sin(q * 6f + wx * 0.31f))); glow = Mathf.Min(0.95f, glow + tb * 0.5f * sk * sk); foam = Mathf.Max(foam, tb * 0.42f * Mathf.Pow(sk, 5f) * Mathf.Min(1f, q * 4f)); }
            }
        }
        return new Vector2(Mathf.Clamp01(foam), Mathf.Clamp01((shade - 0.6f) / 0.92f * (1f - glow) + glow));
    }
    const int NX = 72, NZ = 64; const float Step = 2f;
    static readonly float[] WB = { -15f, -10.5f, -7f, -4.6f, -2.8f, -1.5f, -0.6f }; const int WS = 20, WC = 92;
    // the columns of a wave's skin are dealt out afresh each frame, close-set round both curls
    readonly float[] cols = new float[WC], dens = new float[206];
    void Columns(S.Wave w)
    {
        float sp = w.Span, sum = 0f, acc = 0f; int n = 0;
        for (int i = 0; i <= 205; i++) { float a = (i - 110f) / 9f, b = (i - 110f + sp) / 8f; dens[i] = 0.13f + 1.3f * Mathf.Exp(-a * a) + (w.broken ? 0.9f * Mathf.Exp(-b * b) : 0f); sum += dens[i]; }
        for (int i = 0; i <= 180 && n < WC; i++)
        {
            float lo = acc / sum * (WC - 1); acc += dens[i]; float hi = acc / sum * (WC - 1);
            while (n < WC && n <= hi + 1e-4f) { cols[n] = -110f + i + (n - lo) / (hi - lo); n++; }
        }
        while (n < WC) cols[n++] = 71f;
    }
    readonly List<S.Wave> near = new List<S.Wave>();
    void ShapeSea(Vector3 focus)
    {
        near.Clear(); foreach (var w in R.waves) if (!w.dead && w.fade > 0.02f && w.hush < 0.98f) near.Add(w);
        float Key(S.Wave w) => w == R.W ? -99f : Mathf.Abs(w.crestZ - focus.z);
        near.Sort((u, v) => Key(u).CompareTo(Key(v))); if (near.Count > skins.Length) near.RemoveRange(skins.Length, near.Count - skins.Length);
        float ox = Mathf.Round(focus.x / Step) * Step - NX * Step * 0.5f, oz = Mathf.Round(focus.z / Step) * Step - NZ * Step * 0.42f;
        seaSkin.v.Clear(); seaSkin.uv.Clear();
        for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++)
        {
            float X = ox + i * Step, Z = Mathf.Max(oz + j * Step, -60f), h = 0f, th = 0f; S.Wave top = null;
            foreach (var w in R.waves) { if (w.dead || near.Contains(w)) continue; float hh = S.Height(w, w.dir * (X - w.CurlX), w.crestZ - Z); h += hh; if (hh > th) { th = hh; top = w; } }
            h *= Mathf.Clamp01(Mathf.Min(Mathf.Min(i, NX - 1 - i), Mathf.Min(j, NZ - 1 - j)) / 5f);   // (sinks to the far sea at the rim)
            seaSkin.v.Add(new Vector3(X, h + 0.05f * Mathf.Sin(X * 0.7f + R.t * 1.3f) * Mathf.Sin(Z * 0.5f - R.t), Z));
            seaSkin.uv.Add(Water(top, top != null ? top.dir * (X - top.CurlX) : 0f, top != null ? top.crestZ - Z : 0f, h));
        }
        Finish(seaSkin, 1);
        int ln = 0;
        for (int k = 0; k < skins.Length; k++)
        {
            if (k >= near.Count) { skins[k].show.enabled = false; continue; }
            var w = near[k]; ShapeSkin(skins[k], w);
            for (int o = 0; o < 2; o++) { float open = LipVis(w, o == 1); if (open > 0.05f && ln < lips.Length && (o == 0 || w.Span < 90f)) ShapeLip(lips[ln++], w, open, o == 1); }
        }
        for (; ln < lips.Length; ln++) lips[ln].show.enabled = false;
        if (R.tube > 0 && camT < 0.9f) lips[0].show.enabled = false;   // (gone for the moment the camera slips in under it)
    }
    bool ph0() => R.phase != S.Phase.Paddle && R.phase != S.Phase.Results;
    // ⚔ Slaying the Barrel Dragon: the special at least half full as he's covered, and he turns to face the wall, draws his sword
    // in his back hand and runs the blade through the water. Otherwise he rides as ever, his back to it. The signatures draw it too.
    float drawn; bool aloft; const float Steel = 0.84f; Vector3 hilt, edge; bool Out => drawn > 0.02f;
    sealed class Strip { public int n; public Mesh m; public MeshRenderer r; public Vector3[] v; public Color[] c; public int[] t; }
    Strip MakeStrip(string name, int n)
    {
        var g = new GameObject(name); g.transform.SetParent(transform, false); var k = new Strip { n = n, m = new Mesh { name = name }, v = new Vector3[n * 2], c = new Color[n * 2], t = new int[(n - 1) * 6] }; k.m.MarkDynamic(); for (int i = 0; i < n - 1; i++) { int a = i * 2, q = i * 6; k.t[q] = a; k.t[q + 1] = a + 1; k.t[q + 2] = a + 2; k.t[q + 3] = a + 1; k.t[q + 4] = a + 3; k.t[q + 5] = a + 2; }
        g.AddComponent<MeshFilter>().sharedMesh = k.m; k.r = g.AddComponent<MeshRenderer>(); k.r.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { renderQueue = 3020 }; k.r.enabled = false; return k;
    }
    static void Show(Strip k) { bool fresh = k.m.vertexCount == 0; k.m.vertices = k.v; k.m.colors = k.c; if (fresh) k.m.triangles = k.t; k.m.RecalculateBounds(); k.r.enabled = true; }
    struct Cut { public float X, s, t; public S.Wave w; } readonly List<Cut> cuts = new List<Cut>(); Strip cutS; const int CUT = 34;
    struct Arc { public Vector3 a, b, h; public float t; } readonly List<Arc> arcs = new List<Arc>(); Strip arcS; const int ARC = 48;
    void Slay(float dt)
    {
        var w = R.phase == S.Phase.Ride || R.phase == S.Phase.Kick ? R.W : null; bool on = w != null && R.dragon && R.Covered, left = w != null && w.dir > 0;   // (his back hand, facing the wall)
        string key = R.SigOn ? R.bd.key : "", hold = w != null ? man.Holding ?? "" : ""; bool up = key == "pilgrim" || key == "squire" || key == "goliath" || hold == "squire" || hold == "goliath", won = hold == "dragon"; if (won) left = man.HoldLeft; if (up) aloft = true; else if (on || drawn <= 0f) aloft = false; if (aloft) left = false;   // (his signature: always the right hand)
        drawn = Mathf.Clamp01(drawn + (on || up || won ? dt * (up ? 9f : 4f) : -dt * 5f)); man.Hilt[0] = man.Hilt[1] = 0f; if (Out) man.Hilt[left ? 0 : 1] = Mathf.Min(1f, drawn * 2f);
        var sword = rider.sword; if (sword != null && sword.activeSelf != Out) sword.SetActive(Out);
        if (Out) { hilt = man.Palm(left, out edge, out Vector3 flat); if (sword != null) { sword.transform.SetPositionAndRotation(hilt, Quaternion.LookRotation(edge, flat)); sword.transform.localScale = new Vector3(1f, 1f, Mathf.Max(0.05f, drawn)); } }
        Light9(w, dt, on);
        // the cut: a bright line left in the wave where the blade's been, lying on the water as it moves
        for (int i = cuts.Count - 1; i >= 0; i--) { var q = cuts[i]; q.t += dt; if (q.t > 0.9f || q.w != w) cuts.RemoveAt(i); else cuts[i] = q; }
        if (on && drawn > 0.9f && man.yaw != null && Mathf.Abs(Mathf.Abs(man.yaw.Value) - Mathf.PI / 2f) < 0.35f)
        {
            // where the blade goes in: run down it from the guard till it's under the water
            Vector3 tip = Vector3.zero; for (float b = 0.15f; b < 1.02f; b += 0.06f) { tip = transform.InverseTransformPoint(hilt + edge * b); if (S.Height(w, w.dir * (tip.x - w.CurlX), w.crestZ - tip.z) > tip.y - 0.04f) break; }
            float x = w.dir * (tip.x - w.CurlX), best = Mathf.Max(0.1f, R.s); for (float q = best; q < 0.97f; q += 0.03f) { best = q; if (S.Height(w, x, S.ZFace(w, q, x)) >= tip.y) break; } if (cuts.Count > 0) best = cuts[0].s + (best - cuts[0].s) * Mathf.Min(1f, dt * 8f);
            cuts.Insert(0, new Cut { X = tip.x, s = best, w = w }); if (cuts.Count > CUT) cuts.RemoveAt(cuts.Count - 1); float z = S.ZFace(w, best, x); Vector3 at = World(C(w, x, S.Height(w, x, z), z));
            for (int i = 0; i < 2; i++) PuffAt(at + Random.insideUnitSphere * 0.08f, new Vector3(w.dir * (w.CurlSpeed - 3f), 1.2f + Random.value * 1.8f, -1.5f - Random.value * 1.5f), 0.16f + Random.value * 0.16f, 0.4f);
            if (Random.value < 0.6f) PuffAt(at, new Vector3(w.dir * (w.CurlSpeed - 2f), 1f + Random.value * 2f, -1.5f), 0.13f, 0.6f, true);
        }
        if (cuts.Count < 3) { if (cutS != null) cutS.r.enabled = false; return; } if (cutS == null) cutS = MakeStrip("The Cut", CUT);
        for (int i = 0; i < CUT; i++)
        {
            var q = cuts[Mathf.Min(i, cuts.Count - 1)]; float x = w.dir * (q.X - w.CurlX), f = Mathf.Max(0f, 1f - q.t / 0.9f), hw = 0.0065f * f + 0.0015f;
            for (int e = 0; e < 2; e++) { float s = Mathf.Clamp(q.s + (e == 1 ? hw : -hw), 0.02f, 1f), z = S.ZFace(w, s, x); cutS.v[i * 2 + e] = C(w, x, S.Height(w, x, z) + 0.05f, z + 0.12f); cutS.c[i * 2 + e] = new Color(0.8f + 0.2f * f, 1f, 1f, i < cuts.Count ? f : 0f); }
        }
        Show(cutS);
    }
    // the light a drawn sword leaves on the air behind it
    void Light9(S.Wave w, float dt, bool cutting)
    {
        float go = w != null ? w.dir * w.CurlSpeed * dt : 0f; for (int i = arcs.Count - 1; i >= 0; i--) { var q = arcs[i]; q.t += dt; q.a.x += go; q.b.x += go; q.h.x += go; if (q.t > 0.22f) arcs.RemoveAt(i); else arcs[i] = q; }   // (it's carried along with him, so it shows his swing and not his speed)
        if (Out && w != null && drawn > 0.5f && !cutting)
        {
            Vector3 h = transform.InverseTransformPoint(hilt), a = transform.InverseTransformPoint(hilt + edge * (Steel * 0.58f)), b = transform.InverseTransformPoint(hilt + edge * Steel);
            if (arcs.Count > 0) { var l = arcs[0]; for (int i = 1; i < 4; i++) { float k = i / 4f; Vector3 hh = Vector3.Lerp(l.h, h, k); arcs.Insert(0, new Arc { t = l.t * (1f - k), h = hh, a = hh + Vector3.Lerp(l.a - l.h, a - h, k).normalized * (Steel * 0.58f), b = hh + Vector3.Lerp(l.b - l.h, b - h, k).normalized * Steel }); } }   // (filled in between, along the arc)
            arcs.Insert(0, new Arc { a = a, b = b, h = h }); while (arcs.Count > ARC) arcs.RemoveAt(arcs.Count - 1);
        }
        if (arcs.Count < 3) { if (arcS != null) arcS.r.enabled = false; return; } if (arcS == null) arcS = MakeStrip("The Blade's Light", ARC);
        for (int i = 0; i < ARC; i++) { var q = arcs[Mathf.Min(i, arcs.Count - 1)]; float f = i < arcs.Count ? Mathf.Pow(Mathf.Max(0f, 1f - q.t / 0.22f), 1.6f) : 0f; arcS.v[i * 2] = q.a; arcS.v[i * 2 + 1] = q.b; arcS.c[i * 2] = new Color(1f, 0.9f, 0.6f, 0f); arcS.c[i * 2 + 1] = new Color(1f, 0.88f, 0.5f, 0.75f * f); }
        Show(arcS);
    }
    void ShapeSkin(Skin k, S.Wave w)
    {
        k.v.Clear(); k.uv.Clear(); Columns(w);
        foreach (float x in cols) for (int j = 0; j < k.nz; j++)
        {
            float z = j < WB.Length ? WB[j] : S.ZFace(w, 1f - (j - WB.Length) / (float)WS, x), h = S.Height(w, x, z);
            var c = Water(w, x, z, h);
            float y = h + 0.09f * Mathf.Min(1f, h * 4f) + (c.x > 0.3f && z > -3f ? c.x * (0.3f + 0.2f * Mathf.Sin((w.CurlX + w.dir * x) * 2.1f + R.t * 3f) * Mathf.Sin(z * 1.7f - R.t * 4f) + 0.12f * Mathf.Sin((w.CurlX + w.dir * x) * 4.7f - R.t * 5f)) : 0f);
            k.v.Add(C(w, x, y, z)); k.uv.Add(c);
        }
        Finish(k, w.dir);
    }
    void ShapeLip(Skin k, S.Wave w, float open, bool other)
    {
        k.v.Clear(); k.uv.Clear(); float L = S.TubeLen(w, other), sp = w.Span;
        for (int i = 0; i < k.nx; i++)
        {   // fell: at the front the lip's only just been thrown and hangs in the air; further back it has landed
            float xl = -L - 2.5f + i * (L + 6f) / (k.nx - 1), x = other ? -xl - sp : xl, wx = w.CurlX + w.dir * x, A = S.Amp(w, x), rag = 1f + 0.09f * Mathf.Sin(wx * 0.85f + R.t * 0.7f) + 0.06f * Mathf.Sin(wx * 2.7f) + 0.04f * Mathf.Sin(wx * 6.1f + R.t * 3f),
                  Rr = w.F * 0.64f * open * rag, land = S.Height(w, x, Rr), fell = Mathf.Clamp((3.5f - xl) / 4.6f, 0.03f, 1f) * Mathf.Min(1f, 0.12f + open * 1.4f) * (xl > 0f ? rag : 1f), shade = Water(w, x, w.F * 0.3f, A).y * 0.95f;
            for (int j = 0; j < k.nz; j++)
            {   // thrown forward off the crest, then falling away: an almond of air under it
                float n = j / (float)(k.nz - 1), u = Mathf.Min(1f, n * fell), z = Rr * (Mathf.Sin(u * Mathf.PI / 2f) * 0.55f + u * 0.45f), y = A + 0.16f * A * Mathf.Sin(u * Mathf.PI) * open - (A - land) * Mathf.Pow(u, 2.4f);
                float f = Mathf.Max(0f, (n - 0.76f) / 0.24f) * 0.9f + Mathf.Max(0f, (-L + 1f - xl) / 2f) + 0.22f * Mathf.Max(0f, n - 0.35f) * (1f + Mathf.Sin(wx * 4.3f + u * 9f - R.t * 6f));
                k.v.Add(C(w, x, y + 0.1f, z)); k.uv.Add(new Vector2(Mathf.Clamp01(f), shade));
            }
        }
        Finish(k, other ? -w.dir : w.dir);
    }

    Vector3 SeaNormal(float X, float Z)
    {
        const float e = 0.25f;
        return new Vector3(-(R.SeaHeight(X + e, Z) - R.SeaHeight(X - e, Z)) / (2 * e), 1f, -(R.SeaHeight(X, Z + e) - R.SeaHeight(X, Z - e)) / (2 * e)).normalized;
    }

    float lastTh;
    void Draw(float dt)
    {
        var ph = R.phase;
        Vector3 focus = R.W != null && ph != S.Phase.Paddle ? C(R.W, ph == S.Phase.Wipe ? R.fallX : R.x, 0f, ph == S.Phase.Wipe ? R.fallZ : R.ZOf(R.s)) : new Vector3(R.px, 0f, R.pz);
        ShapeSea(focus);
        if (sea != null) sea.material.mainTextureOffset = new Vector2(R.t * 0.02f, -R.t * 0.19f);
        Puffs(dt);
        // whitewater boiling along every broken wave near you, thickest by the two curls; the crests blown back; sections going over
        foreach (var w in R.waves)
        {
            if (!w.broken || w.fade < 0.2f || w.hush > 0.3f || Mathf.Abs(w.CurlX - focus.x) > 110f) continue;
            float sp = w.Span;
            for (int n = 0; n < 2; n++)
            {
                float d = Mathf.Min(sp / 2f, Mathf.Pow(Random.value, 1.8f) * 26f), xb = Random.value < 0.5f ? -d : d - sp, zb = w.F * (0.45f + Random.value * 0.6f);
                if (Random.value < 0.75f * w.fade) PuffAt(World(C(w, xb, S.Height(w, xb, zb) + 0.3f + Random.value * 0.5f, zb)), new Vector3(Random.Range(-1f, 1f), 1.2f + Random.value * 2.2f, -(1.5f + Random.value * 2f)), 0.7f + Random.value * 0.7f, 0.8f);
                if (Random.value < 0.55f * w.fade) { float xc = Random.value * 5f, xx = n == 1 ? -xc - sp : xc; PuffAt(World(C(w, xx, S.Amp(w, xx) * 1.03f, -0.1f)), new Vector3(0f, 1.4f, 2.2f), 0.5f, 0.7f); }
            }
            if (w.left > 0f) for (int n = 0; n < 5; n++) { float xs = Random.value * 5f - 1f; PuffAt(World(C(w, xs, S.Amp(w, xs) * (0.4f + Random.value * 0.7f), Random.value * w.F * 0.7f)), new Vector3(Random.Range(-2f, 2f), 2f + Random.value * 4f, -(1f + Random.value * 3f)), 1.3f, 1f); }
        }
        if (R.tube > 0 && R.W != null) for (int fb = 0; fb < 2; fb++)   // the foam ball, chasing him down the barrel
        { var w = R.W; float bx = R.x - 1.8f - Random.value * 4f; PuffAt(World(C(w, bx, S.Height(w, bx, w.F * 0.35f) + 0.3f + Random.value * 0.9f, w.F * (0.5f + Random.value * 0.25f))), new Vector3(w.dir * (w.CurlSpeed + 1f), 0.6f * Random.value, -0.5f), 0.3f + Random.value * 0.3f, 0.45f); }
        if (R.exitT > 0.75f && R.x < 5f && R.W != null) for (int fb = 0; fb < 3; fb++)   // the spit: the air it shut in, blown out as mist
        { var w = R.W; PuffAt(World(C(w, -1f + Random.value * 2.5f, S.Amp(w, 0f) * (0.25f + Random.value * 0.45f), w.F * (0.2f + Random.value * 0.35f))), new Vector3(w.dir * (w.CurlSpeed + 9f + Random.value * 6f), 0.5f + Random.value, -1f - Random.value * 2f), 0.35f + Random.value * 0.35f, 0.55f); }
        DrawRider(dt); if (riderRoot != null) { if (man != null && rider != null) Slay(dt); Creatures(dt); Shadow(); LipSplash(); Wake(dt); if (wetMats != null) foreach (var m in wetMats) m.SetFloat("_Flow", flow); if (dome != null) { var cm = UnityEngine.Camera.main; if (cm != null) dome.position = cm.transform.position; dome.Rotate(0f, -dt * 0.086f, 0f); } } DrawRivals(dt);
        lastTh = R.th;
        Camera(dt);
    }

    Vector3? Whale => whT >= 0f && whale != null ? man.Space(whale.position) : (Vector3?)null;
    void DrawRider(float dt)
    {
        if (rider == null || man == null) return;
        var ph = R.phase; var w = R.W; Vector3 at, fw, up; float quick = 6f;
        if ((ph == S.Phase.Ride || ph == S.Phase.Kick) && w != null)
        {
            float z = R.ZOf(R.s), y = R.air != null ? R.air.y : R.RiderY(); if (ph == S.Phase.Kick) y -= (1.2f - R.kickT) * 0.6f;   // kicking out over the back
            Vector3 foot = C(w, R.x, y, z); at = foot + new Vector3(R.offX, R.offY, R.offZ); if (man.Holding == "goliath" || man.Holding == "squire") at.y = Mathf.Max(at.y, R.SeaHeight(at.x, at.z) + 0.04f);   // (he comes down on the wave, not into it)
            up = R.air != null ? Vector3.up : Vector3.Lerp(SeaNormal(foot.x, foot.z), Vector3.up, 0.3f).normalized; if (R.air == null) at += up * ((0.05f + 0.2f * S.SteepAt(w, R.x)) * boardLift);   // (a flat board on a hollow face: up on it, not through it)
            fw = new Vector3(w.dir * Mathf.Cos(R.th), 0f, Mathf.Sin(R.th)); quick = 10f;   // up the face is toward the lip: out to sea, +Z
        }
        else if (ph == S.Phase.Wipe && w != null) { riderRoot.position = World(C(w, R.fallX, Mathf.Max(R.HAt(R.fallX, R.fallZ) - 0.4f, R.fallY), R.fallZ)); man.Moment(R, dt, boardNose, null); return; }
        else if (ph == S.Phase.Pop && w != null) { float z = R.ZOf(R.s); at = C(w, R.x, S.Height(w, R.x, z) + 0.02f, z); up = SeaNormal(at.x, at.z); fw = new Vector3(w.dir * 0.8f * Mathf.Clamp01(R.popT / 0.9f), 0f, -1f); }
        else { at = new Vector3(R.px, R.SeaHeight(R.px, R.pz) + 0.03f, R.pz); up = SeaNormal(at.x, at.z); fw = new Vector3(Mathf.Sin(R.heading), 0f, Mathf.Cos(R.heading)); }   // paddling: lying on the board, riding up over the swells
        riderRoot.position = World(at); fw = (fw - up * Vector3.Dot(fw, up)).normalized; riderRoot.rotation = Quaternion.Slerp(riderRoot.rotation, transform.rotation * Quaternion.LookRotation(fw, up), Mathf.Min(1f, dt * quick));
        man.Moment(R, dt, boardNose, Whale); if (ph == S.Phase.Ride || ph == S.Phase.Kick) Splashes(w);
    }
    // the gold of a great trick, the water off a hard rail
    void Splashes(S.Wave w)
    {
        var a = R.air; Vector3 me = riderRoot.position;
        if (a != null && a.special && Random.value < 0.8f) PuffAt(me + Random.insideUnitSphere * 0.6f, Random.insideUnitSphere * 2f + Vector3.up, 0.3f, 1.2f, true);
        if (R.lipTrickT > 0f && Random.value < 0.6f) PuffAt(me + Vector3.up * 0.3f, Random.insideUnitSphere * 2.5f + Vector3.up * 2f, 0.5f, 0.7f);
        if (R.walkT > 0f && Random.value < 0.9f) PuffAt(me, new Vector3(Random.Range(-1f, 1f), 1.5f, Random.Range(-1f, 1f)), 0.25f, 1.4f, true);
        if (R.partT > 0f && Random.value < 0.8f) { float xb = -Random.value * 8f; PuffAt(World(C(w, xb, S.Amp(w, xb) * 1.05f, Random.value * S.LipROf(w, xb))), Random.insideUnitSphere + Vector3.up, 0.35f, 1.2f, true); }
        if (a == null && R.floatT <= 0f && Mathf.Abs(R.rail) > 0.5f && R.v > 6f && Random.value < Mathf.Abs(R.rail))   // spray off the tail on a hard carve
            for (int dr = 0; dr < 2; dr++) PuffAt(me - riderRoot.forward * (0.8f + Random.value * 0.5f) + Vector3.up * 0.15f, -riderRoot.forward * (1.5f + Random.value * 2f) + Random.insideUnitSphere * 0.8f + Vector3.up * (2f + Random.value * 2.5f), 0.07f + Random.value * 0.16f, 0.65f);
    }

    // the rivals: paddling, sitting in the lineup, or riding their waves (sketched by the rules)
    void DrawRivals(float dt)
    {
        for (int i = 0; i < R.rivals.Count && i < rivalRoots.Length; i++)
        {
            var rv = R.rivals[i]; var root = rivalRoots[i]; var rig = rivalRigs[i]; if (root == null || rig == null) continue;
            bool away = R.W != null && ph0() && !(rv.state == 1 && rv.w == R.W); root.gameObject.SetActive(!away); if (away) continue;   // (off on waves of their own while you ride)
            if (rv.state == 1 && rv.w != null)
            {
                var w = rv.w; float z = w.F * (1f - rv.s);
                Vector3 at = C(w, rv.x, S.Height(w, rv.x, z) + 0.02f, z); root.position = World(at);
                Vector3 up = SeaNormal(at.x, at.z), fw = new Vector3(w.dir * Mathf.Cos(rv.th), 0f, Mathf.Sin(rv.th)); fw = (fw - up * Vector3.Dot(fw, up)).normalized;
                root.rotation = Quaternion.Slerp(root.rotation, transform.rotation * Quaternion.LookRotation(fw, up), Mathf.Min(1f, dt * 8f));
                rig.pose = LuminarRig.Pose.Surf; rig.surfCrouch = 0.3f;
                rig.transform.localPosition = new Vector3(0f, 0.06f, 0f); rig.transform.localRotation = Quaternion.Euler(0f, w.dir > 0 ? -90f : 90f, 0f);
                if (Random.value < 0.25f) PuffAt(root.position - root.forward * 0.8f, -root.forward * 2f + Vector3.up * 2f, 0.4f, 0.6f);
            }
            else
            {
                Vector3 at = new Vector3(rv.px, R.SeaHeight(rv.px, rv.pz) + 0.03f, rv.pz); root.position = World(at);
                Vector3 fw = rv.state == 2 ? new Vector3(rv.hx - rv.px, 0f, 4f - rv.pz) : Vector3.forward; if (fw.sqrMagnitude < 0.01f) fw = Vector3.forward;
                Vector3 up = SeaNormal(at.x, at.z); fw = (fw.normalized - up * Vector3.Dot(fw.normalized, up)).normalized;
                root.rotation = Quaternion.Slerp(root.rotation, transform.rotation * Quaternion.LookRotation(fw, up), Mathf.Min(1f, dt * 4f));
                rig.pose = rv.state == 2 ? LuminarRig.Pose.Paddle : LuminarRig.Pose.Sit; rig.afloat = true;
                if (rv.state == 2) { rig.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); rig.transform.localPosition = new Vector3(0f, 0.14f, -0.35f); }
                else { rig.transform.localRotation = Quaternion.identity; rig.transform.localPosition = new Vector3(0f, -0.55f, -0.1f); }   // sitting astride, legs in the water
            }
        }
    }

    // ---------- the wake ----------
    // What the board draws on the water: two white lines off the rails with lace between them, spreading and fading as they lie
    // on the face; and off a hard turn a fan, a lacy sheet thrown up from the rail that hangs a moment and falls.
    struct WakePoint { public Vector2 at, across; public float t, wet, d, fan, side; public S.Wave w; }
    const int WK = 84; readonly List<WakePoint> wk = new List<WakePoint>(); float wkT; Mesh wakeM, fanM; MeshRenderer wakeS, fanS;
    readonly Vector3[] wkV = new Vector3[WK * 2], fnV = new Vector3[WK * 2]; readonly Color[] wkC = new Color[WK * 2], fnC = new Color[WK * 2]; readonly Vector2[] wkU = new Vector2[WK * 2], fnU = new Vector2[WK * 2];
    static Texture2D Lace(int seed, bool edge)
    {
        const int N = 128; var tx = new Texture2D(N, N); tx.wrapMode = TextureWrapMode.Repeat; float k = Mathf.PI * 2f / N;
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            float v = 0f, u = x / (N - 1f);
            for (int i = 0; i < 7; i++) v += 1f - 2f * Mathf.Abs(Mathf.Sin(((1 + (seed + i * 3) % 5) * x + ((i & 1) == 1 ? -1 : 1) * (2 + (seed * 2 + i * 5) % 7) * y) * k + i * 1.7f + seed + 0.7f * Mathf.Sin(y * k * 2f + i)));
            v = Mathf.Pow(Mathf.Clamp01(0.42f + v * 0.17f), 2.2f); float r = (Mathf.Abs(u - 0.5f) - 0.42f) / 0.05f, rim = Mathf.Exp(-r * r), e = (u - 0.9f) / 0.06f;
            v = edge ? Mathf.Max(v * 0.55f, rim * (0.55f + 0.45f * v)) * Mathf.Min(1f, Mathf.Min(u, 1f - u) * 14f) : v * Mathf.Min(1f, u * 10f) * Mathf.Pow(1f - u, 0.7f) + Mathf.Exp(-e * e) * v;
            tx.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(v)));
        }
        tx.Apply(); return tx;
    }
    MeshRenderer Ribbon(string n, Texture2D tx, out Mesh mesh)
    {
        var g = new GameObject(n); g.transform.SetParent(transform, false); mesh = new Mesh { name = n }; mesh.MarkDynamic(); g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var m = new Material(Shader.Find("Sprites/Default")); m.mainTexture = tx; m.renderQueue = 3010; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.enabled = false; return r;
    }
    static void Lay(Mesh m, Vector3[] v, Color[] c, Vector2[] u)
    {
        bool fresh = m.vertexCount == 0; m.vertices = v; m.colors = c; m.uv = u;
        if (fresh) { var t = new int[(WK - 1) * 6]; for (int i = 0; i < WK - 1; i++) { int a = i * 2, k = i * 6; t[k] = a; t[k + 1] = a + 1; t[k + 2] = a + 2; t[k + 3] = a + 1; t[k + 4] = a + 3; t[k + 5] = a + 2; } m.triangles = t; }
        m.RecalculateBounds();
    }
    void Wake(float dt)
    {
        var w = R.W; bool on = w != null && R.phase == S.Phase.Ride; wkT += dt;
        for (int i = wk.Count - 1; i >= 0; i--) { var q = wk[i]; q.t += dt; q.at.y += flowV * dt; if (q.t > 2.3f || q.w != w) wk.RemoveAt(i); else wk[i] = q; }
        if (on && (wkT > 0.028f || wk.Count == 0))
        {
            wkT = 0f; float hx = w.dir * Mathf.Cos(R.th), hz = Mathf.Sin(R.th), T = R.bd is LuminarSurfBoards.Shape b ? b.len - b.N : 1.1f, hard = Mathf.Max(0f, Mathf.Abs(R.rail) - 0.22f) / 0.6f; bool wet = R.air == null && R.tube <= 0.05f;
            wk.Insert(0, new WakePoint { at = new Vector2(w.CurlX + w.dir * R.x + R.offX - hx * T * 0.6f, w.crestZ - R.ZOf(R.s) + R.offZ - hz * T * 0.42f), across = new Vector2(-hz, hx), w = w, wet = wet ? Mathf.Min(1f, R.v / 7f) : 0f, d = (wk.Count > 0 ? wk[0].d : 0f) + R.v * 0.03f, fan = wet && R.v > 5f ? hard * Mathf.Min(1.25f, R.v / 10f) : 0f, side = -(R.rail >= 0f ? 1f : -1f) * w.dir });
            if (wk.Count > WK) wk.RemoveAt(wk.Count - 1);
        }
        int n = wk.Count; if (n < 3) { if (wakeS != null) wakeS.enabled = fanS.enabled = false; return; }
        if (wakeS == null) { wakeS = Ribbon("Wake", Lace(3, true), out wakeM); fanS = Ribbon("Fan", Lace(8, false), out fanM); }
        for (int i = 0; i < WK; i++)
        {
            var q = wk[Mathf.Min(i, n - 1)]; float life = q.t / 2.3f, hw = 0.13f + 0.85f * Mathf.Sqrt(life), a = i >= n ? 0f : Mathf.Clamp01(q.wet * Mathf.Pow(1f - life, 1.3f) * 1.5f);
            for (int e = 0; e < 2; e++) { Vector2 g = q.at + q.across * (hw * (e == 1 ? 1f : -1f)); wkV[i * 2 + e] = new Vector3(g.x, R.SeaHeight(g.x, g.y) + 0.13f, g.y); wkC[i * 2 + e] = new Color(0.96f, 1f, 1f, a); wkU[i * 2 + e] = new Vector2(e, q.d * 0.22f); }
            // the fan: its foot on the rail's line, its top thrown out and up, then falling back
            float f = Mathf.Min(1f, q.t / 1.15f), up = q.fan * Mathf.Max(0f, 5.6f * q.t - 5.2f * q.t * q.t), far = q.fan * 3.1f * q.t, fa = i >= n ? 0f : Mathf.Clamp01(Mathf.Min(1f, q.fan * 2f) * Mathf.Pow(1f - f, 1.1f) * 1.5f); Vector2 foot = q.at + q.across * (q.side * (0.15f + far * 0.25f)), top = foot + q.across * (q.side * far * 0.75f); float y = R.SeaHeight(foot.x, foot.y) + 0.08f;
            fnV[i * 2] = new Vector3(foot.x, y, foot.y); fnV[i * 2 + 1] = new Vector3(top.x, y + up, top.y); fnC[i * 2] = fnC[i * 2 + 1] = new Color(0.96f, 1f, 1f, fa); fnU[i * 2] = new Vector2(0f, q.d * 0.3f); fnU[i * 2 + 1] = new Vector2(1f, q.d * 0.3f);
        }
        Lay(wakeM, wkV, wkC, wkU); Lay(fanM, fnV, fnC, fnU); wakeS.enabled = fanS.enabled = true;
    }
    // ---------- the signatures ----------
    // The creatures: the great fish (one mesh, made here: ribbed rings, dark above and pale below, with its flukes and fins) and a
    // shoal. The same shapes and paths as Web/surf/index.html.
    sealed class Fish { public Transform g, tail; public bool on, fresh; public float t, dur, x, dx, z, dz, h; public S.Wave w; }
    Transform whale, whaleTail; readonly Transform[] whaleFins = new Transform[2]; readonly List<Fish> shoal = new List<Fish>(); float whT = -1f, whX, wide, shake; S.Wave whW; int slamSeen; string sigWas = "";
    Material Hide(Color c, float smooth) { var m = new Material(boardMat); m.mainTexture = null; m.color = c; if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth); return m; }
    static Transform Ball(Transform under, Material m, Vector3 at, Vector3 half, Vector3 turn = default)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(o.GetComponent<Collider>()); o.transform.SetParent(under, false); o.transform.localPosition = at; o.transform.localScale = half * 2f; o.transform.localRotation = Quaternion.Euler(turn); o.GetComponent<Renderer>().sharedMaterial = m; return o.transform;
    }
    static readonly float[] WhaleU = { 0f, 0.1f, 0.25f, 0.4f, 0.55f, 0.7f, 0.84f, 0.94f, 0.985f, 1f }, WhaleR = { 0.13f, 0.22f, 0.55f, 0.98f, 1.3f, 1.45f, 1.32f, 0.92f, 0.45f, 0.04f };
    static float WhaleRad(float u) { for (int q = 1; q < WhaleU.Length; q++) if (u <= WhaleU[q]) return Mathf.Lerp(WhaleR[q - 1], WhaleR[q], (u - WhaleU[q - 1]) / (WhaleU[q] - WhaleU[q - 1])); return 0f; }
    void MakeWhale()
    {
        const int NR = 26, NA = 18; var v = new List<Vector3>(); var dark = new List<int>(); var pale = new List<int>();
        for (int i = 0; i <= NR; i++) for (int j = 0; j < NA; j++)
        { float u = i / (float)NR, z = -5.2f + 10f * u, a = j / (float)NA * Mathf.PI * 2f, r = WhaleRad(u), y = Mathf.Sin(a); v.Add(new Vector3(Mathf.Cos(a) * r, y * r * (y < 0 ? 0.92f : 0.85f) - 0.035f * z * z, z)); }
        for (int i = 0; i < NR; i++) for (int j = 0; j < NA; j++)
        { int A = i * NA + j, Bb = i * NA + (j + 1) % NA; var t = i / (float)NR > 0.36f && Mathf.Sin((j + 0.5f) / NA * Mathf.PI * 2f) < -0.12f ? pale : dark; t.Add(A); t.Add(Bb); t.Add(A + NA); t.Add(Bb); t.Add(Bb + NA); t.Add(A + NA); }
        var mesh = new Mesh { name = "The Great Fish", vertices = v.ToArray(), subMeshCount = 2 }; mesh.SetTriangles(dark.ToArray(), 0); mesh.SetTriangles(pale.ToArray(), 1); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        Material skin = Hide(new Color(0.16f, 0.26f, 0.35f), 0.75f), belly = Hide(new Color(0.85f, 0.86f, 0.85f), 0.5f), eye = Hide(new Color(0.03f, 0.04f, 0.06f), 0.95f);
        var g = new GameObject("The Great Fish"); whale = g.transform; whale.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterials = new[] { skin, belly };
        whaleTail = new GameObject("Flukes").transform; whaleTail.SetParent(whale, false); whaleTail.localPosition = new Vector3(0f, -0.92f, -5.1f);
        for (int k = 0; k < 2; k++)
        {
            float s = k == 0 ? -1f : 1f; Ball(whaleTail, skin, new Vector3(s * 0.85f, 0f, -0.5f), new Vector3(1.1f, 0.09f, 0.42f), new Vector3(0f, s * 29f, 0f)); Ball(whale, eye, new Vector3(s * 1.27f, -0.45f, 2.9f), new Vector3(0.09f, 0.09f, 0.12f));
            var fin = whaleFins[k] = new GameObject("Fin").transform; fin.SetParent(whale, false); fin.localPosition = new Vector3(s * 1.15f, -0.75f, 1.5f); Ball(fin, skin, new Vector3(s * 1.2f, 0f, -0.45f), new Vector3(1.45f, 0.1f, 0.42f), new Vector3(0f, s * 23f, 0f)); Ball(fin, belly, new Vector3(s * 1.2f, -0.05f, -0.45f), new Vector3(1.38f, 0.09f, 0.38f), new Vector3(0f, s * 23f, 0f));
        }
        Ball(whale, skin, new Vector3(0f, 0.6f, -2f), new Vector3(0.09f, 0.42f, 0.42f), new Vector3(-29f, 0f, 0f));
    }
    void MakeShoal()
    {
        var ms = new[] { Hide(new Color(0.72f, 0.82f, 0.86f), 0.9f), Hide(new Color(0.91f, 0.69f, 0.29f), 0.9f), Hide(new Color(0.50f, 0.71f, 0.78f), 0.9f), Hide(new Color(0.88f, 0.48f, 0.29f), 0.9f) };
        for (int i = 0; i < 14; i++)
        {
            var g = new GameObject("Fish").transform; g.SetParent(transform, false); Ball(g, ms[i % 4], Vector3.zero, new Vector3(0.05f, 0.095f, 0.27f)); Ball(g, ms[i % 4], new Vector3(0f, 0.09f, -0.02f), new Vector3(0.012f, 0.08f, 0.09f));
            var t = new GameObject("Tail").transform; t.SetParent(g, false); t.localPosition = new Vector3(0f, 0f, -0.26f); Ball(t, ms[i % 4], new Vector3(0f, 0.07f, -0.1f), new Vector3(0.012f, 0.05f, 0.12f), new Vector3(35f, 0f, 0f)); Ball(t, ms[i % 4], new Vector3(0f, -0.07f, -0.1f), new Vector3(0.012f, 0.05f, 0.12f), new Vector3(-35f, 0f, 0f));
            g.gameObject.SetActive(false); shoal.Add(new Fish { g = g, tail = t });
        }
    }
    Vector3 WhalePath(S.Wave w, float k) => C(w, whX - 12f + 18f * k, -4.5f + (S.Amp(w, R.x) + 9f) * 4f * k * (1f - k), Mathf.Lerp(-7f, w.F * 0.55f, k));
    static Vector3 FishPath(Fish q, float k) { float x = q.x + q.dx * k, z = q.z + q.dz * k; return C(q.w, x, S.Height(q.w, x, z) - 0.15f + q.h * 4f * k * (1f - k), z); }
    static Vector3 Up(float spread, float y) { Vector3 v = Random.insideUnitSphere * spread; v.y = y; return v; }
    void Creatures(float dt)
    {
        var w = R.phase == S.Phase.Ride || R.phase == S.Phase.Kick ? R.W : null; string on = R.SigOn && w != null ? R.bd.key : "";
        if (on != "" && on != sigWas) { LuminarStory.SetFlag("surf:sig:" + on); if (on == "jonah") { whT = 0f; whW = w; whX = R.x + 4.5f; } } sigWas = on;
        // the great fish: up from behind the wave at his back, right over his head, and down on the face ahead of him
        if (whT >= 0f)
        {
            if (whale == null) MakeWhale(); whT += dt; float p = (whT - 0.75f) / 2.7f;
            if (w == null || w != whW || p > 1.1f) { whT = -1f; whale.gameObject.SetActive(false); }
            else
            {
                whX += (R.x + 4.5f - whX) * Mathf.Min(1f, dt * 2f); whale.gameObject.SetActive(p > -0.05f); Vector3 at = WhalePath(w, p); whale.localPosition = at; whale.localRotation = Quaternion.LookRotation(WhalePath(w, p + 0.02f) - at);
                whaleTail.localRotation = Quaternion.Euler(20f * Mathf.Sin(whT * 5f), 0f, 0f); for (int k = 0; k < 2; k++) whaleFins[k].localRotation = Quaternion.Euler(0f, 0f, (k == 0 ? -1f : 1f) * (-20f + 23f * Mathf.Sin(whT * 4f)));
                for (int i = 0; i < 3; i++) { if (p > 0f && p < 0.32f) PuffAt(World(WhalePath(w, 0.13f)) + Random.insideUnitSphere * 2f, Up(2.5f, 5f + Random.value * 5f), 1.1f, 1.1f); if (p > 0.8f) PuffAt(World(WhalePath(w, 0.9f)) + Random.insideUnitSphere * 2.5f, Up(3.5f, 5f + Random.value * 6f), 1.2f, 1.1f); }
                if (p > 0.1f && p < 0.9f) PuffAt(World(at) + Random.insideUnitSphere * 1.5f, Vector3.down, 0.35f, 0.8f);   // the sea running off him
            }
        }
        // the catch: fish leaping out of the wave all round him
        if (on == "loaves" && shoal.Count == 0) MakeShoal();
        for (int i = 0; i < shoal.Count; i++)
        {
            var q = shoal[i];
            if (!q.on)
            {
                if (on != "loaves" || Random.value > dt * 4f) { q.g.gameObject.SetActive(false); continue; }
                q.on = q.fresh = true; q.t = 0f; q.w = w; q.dur = 0.85f + Random.value * 0.4f; q.x = R.x + (Random.value - 0.35f) * 8f; q.dx = (Random.value - 0.3f) * 2.5f; q.z = Mathf.Max(0.6f, R.ZOf(R.s) + (Random.value - 0.6f) * 5f); q.dz = 1f + Random.value * 2f; q.h = 1.5f + Random.value * 1.6f; q.g.localScale = Vector3.one * (0.85f + Random.value * 0.5f);
            }
            if (w == null || q.w != w) { q.on = false; q.g.gameObject.SetActive(false); continue; }
            q.t += dt / q.dur; if (q.fresh) { q.fresh = false; for (int k = 0; k < 2; k++) PuffAt(World(FishPath(q, 0f)), Up(0.8f, 2f), 0.28f, 0.5f); }
            if (q.t >= 1f) { PuffAt(World(FishPath(q, 1f)), Up(0.8f, 2f), 0.3f, 0.5f); q.on = false; q.g.gameObject.SetActive(false); continue; }
            q.g.gameObject.SetActive(true); Vector3 a = FishPath(q, q.t); q.g.localPosition = a; q.g.localRotation = Quaternion.LookRotation(FishPath(q, q.t + 0.05f) - a); q.tail.localRotation = Quaternion.Euler(0f, 34f * Mathf.Sin(R.t * 30f + i), 0f);
        }
        // the last of the catch, held up for all to see
        if (man != null && man.Fish)
        {
            if (shoal.Count == 0) MakeShoal(); if (prize == null) { prize = Instantiate(shoal[1].g.gameObject, transform).transform; prize.localScale = Vector3.one * 1.5f; prizeTail = prize.Find("Tail"); }
            prize.gameObject.SetActive(true); prize.position = man.Palm(false, out _, out _) + Vector3.up * 0.20f; prize.rotation = Quaternion.Euler(-77f + 10f * Mathf.Sin(R.t * 17f), R.t * 34f, 14f * Mathf.Sin(R.t * 21f)); if (prizeTail != null) prizeTail.localRotation = Quaternion.Euler(0f, 40f * Mathf.Sin(R.t * 34f), 0f); if (Random.value < 0.3f) PuffAt(prize.position, Up(0.5f, 0.5f), 0.1f, 0.5f);
        }
        else if (prize != null) prize.gameObject.SetActive(false);
        // light from above, brightest where he kneels and fading up into the sky
        beamK += ((on == "pilgrim" ? 1f : 0f) - beamK) * Mathf.Min(1f, dt * 3f);
        if (beamK > 0.02f)
        {
            if (beam == null) MakeBeam(); beam.enabled = true; var eye = UnityEngine.Camera.main; beam.transform.position = riderRoot.position + Vector3.up * 5.2f; if (eye != null) { Vector3 to = beam.transform.position - eye.transform.position; to.y = 0f; if (to.sqrMagnitude > 0.01f) beam.transform.rotation = Quaternion.LookRotation(to); } beam.color = new Color(1f, 0.87f, 0.55f, beamK * (0.5f + 0.08f * Mathf.Sin(R.t * 3f)));
        }
        else if (beam != null) beam.enabled = false;
        if (on == "pilgrim") { if (Random.value < 0.9f) PuffAt(riderRoot.position + Random.insideUnitSphere * 0.8f + Vector3.up * 0.2f, transform.TransformVector(new Vector3(w.dir * w.CurlSpeed, 4f + Random.value * 3f, 0f)), 0.2f, 1.5f, true); }   // light going up
        else if ((on == "squire" || on == "goliath") && Out) for (int i = 0; i < 2; i++) PuffAt(hilt + edge * Steel + Random.insideUnitSphere * 0.1f, Random.insideUnitSphere * 0.3f, 0.2f, 0.7f, true);
        // the giant's down: a ring of water goes up all round
        if (R.slams == slamSeen) return;
        bool big = R.slams > slamSeen && R.bd.key == "goliath" && w != null; slamSeen = R.slams; if (!big) return;
        shake = 0.5f;
        for (int i = 0; i < 34; i++)
        {
            float an = i / 34f * Mathf.PI * 2f, r = 0.8f + Random.value * 0.8f, c = Mathf.Cos(an), s = Mathf.Sin(an); PuffAt(riderRoot.position + new Vector3(c * r, 0.2f, s * r), transform.TransformVector(new Vector3(c * 5f + w.dir * w.CurlSpeed, 4f + Random.value * 6f, s * 5f)), 0.7f + Random.value * 0.5f, 1.1f);
            if (i % 3 == 0) PuffAt(riderRoot.position, transform.TransformVector(new Vector3(c * 6f + w.dir * w.CurlSpeed, 3f, s * 6f)), 0.25f, 1f, true);
        }
    }

    Transform prize, prizeTail; SpriteRenderer beam; float beamK;
    void MakeBeam()
    {
        const int N = 64; var tx = new Texture2D(N, N); tx.wrapMode = TextureWrapMode.Clamp; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) tx.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Max(0f, Mathf.Cos((x / (N - 1f) - 0.5f) * Mathf.PI)), 2.2f) * Mathf.Pow(1f - y / (N - 1f), 1.4f) * Mathf.Min(1f, y / 4f))); tx.Apply();
        var g = new GameObject("Light From Above"); g.transform.SetParent(transform, false); beam = g.AddComponent<SpriteRenderer>(); beam.sprite = Sprite.Create(tx, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N); g.transform.localScale = new Vector3(3.4f, 11f, 1f);
    }

    // ---------- the camera ----------
    // Where it sits: on the beach side of the wave, looking across the open face and on down the line, so he, the wall ahead and
    // the curl behind are all in shot; well back, further on a bigger wave; in the barrel it swings in low behind him.
    // How it moves: like something with weight, on a spring that rides along at his speed. It never starts with a jerk. Until he's
    // chosen his side it holds nearly square on, with only a hint of the side the wave favours, then swings round through the front.
    Vector3 camPv, camLv; Vector3 hisP, hisV; float cSide, cSideV, cUp, cX, cVx;   // the side it's on (-1..1, eased), risen from the take-off shot to the riding shot (0..1), his place along the beach and speed
    static void Spring(ref Vector3 pos, ref Vector3 vel, Vector3 to, Vector3 tv, float om, float dt)
    {   // critically damped: no overshoot, no jerk; keeps up with something moving at tv
        int n = Mathf.Max(1, Mathf.CeilToInt(dt * 90f)); float h = dt / n;
        for (int i = 0; i < n; i++) { vel += (om * om * (to - pos) + 2f * om * (tv - vel)) * h; pos += vel * h; }
    }
    void Camera(float dt)
    {
        var cam = UnityEngine.Camera.main; if (cam == null) return;
        float om = 3.8f; Vector3 p, l; var ph = R.phase; var w = R.W; var wv = w ?? R.commit; bool on = ph != S.Phase.Paddle && ph != S.Phase.Results && w != null, riding = ph == S.Phase.Ride || ph == S.Phase.Kick;
        if (R.returns != camReturns) { camReturns = R.returns; camInit = false; }   // (cut under the fade)
        float sideTo = wv == null ? 0f : on && ph != S.Phase.Pop && (R.chose || w.tb > 1.2f) ? wv.dir : wv.dir * (R.chose ? 0.8f : 0.3f);
        cSideV += (7f * (sideTo - cSide) - 5.3f * cSideV) * dt; cSide += cSideV * dt; cUp = Mathf.Clamp01(cUp + (on && ph != S.Phase.Pop ? dt / 1.1f : on ? dt / 4f : -dt * 2f));
        float X = on ? w.CurlX + w.dir * (ph == S.Phase.Wipe ? R.fallX : R.x) + (riding ? R.offX : 0f) : R.px;
        if (!camInit) { cX = X; cVx = cSideV = 0f; cSide = sideTo; cUp = on ? 1f : 0f; }
        float raw = (X - cX) / Mathf.Max(dt, 0.001f); cX = X; if (Mathf.Abs(raw) < 30f) cVx += (raw - cVx) * Mathf.Min(1f, dt * 7f);
        if (ph == S.Phase.Results)
        {   // the beach, looking out at the sets
            p = new Vector3(R.px * 0.3f, 6f, -66f); l = new Vector3(R.px * 0.3f, 1.5f, 10f);
        }
        else if (!on)
        {   // behind you, low over the water; always looking out to sea, so the stick never turns under your thumb
            float ay = R.SeaHeight(R.px, R.pz); p = new Vector3(R.px, ay + 3.2f, R.pz - 7.5f); l = new Vector3(R.px, ay + 1f, R.pz + 12f);
            p.y = Mathf.Max(p.y, R.SeaHeight(p.x, p.z) + 1.4f); camT = 0f;
            if (R.commit != null) { p = new Vector3(R.px - cSide * 3f, 3.4f, R.pz - 10f); l = new Vector3(R.px + cSide * 2f, 1.6f, R.pz + 4f); }   // from the beach side, the swell rising behind you
        }
        else
        {
            float rx = ph == S.Phase.Wipe ? R.fallX : R.x, rz = R.ZOf(R.s), ry = S.Height(w, rx, rz), air = R.air != null ? Mathf.Max(0f, R.air.y - ry) : 0f, big = Mathf.Clamp(Mathf.Pow(w.A0 / 4.5f, 0.62f), 0.95f, 1.7f), ahead = 4.2f * LipVis(w) * Mathf.Clamp01((6.5f - rx) / 3f);   // (round the front of a thrown lip, never behind it)
            // as he drops back to the curl it swings round in front of the wave: him, the curl over his shoulder and the white water rolling behind
            float nr = Mathf.SmoothStep(0f, 1f, (9f - rx) / 7f) * (1f - 0.6f * S.LipOpenOf(w)), u = Mathf.SmoothStep(0f, 1f, cUp), square = 1f - Mathf.Min(1f, Mathf.Abs(cSide));   // (square on it stands a little further out)
            Vector3 o = riding ? new Vector3(R.offX, R.offY, R.offZ) : Vector3.zero;
            p = new Vector3(X + cSide * Mathf.Lerp(ahead - 3f * big, 1.5f, nr), Mathf.Lerp(ry * 0.72f + 1.6f, ry * 0.62f + 1.8f, nr) + air * 0.35f, w.crestZ - Mathf.Lerp(rz * 0.8f + w.F * 0.2f + 5.6f * big, rz + 7.2f + 0.28f * w.A0, nr) - 1.5f * square);
            l = new Vector3(X + cSide * Mathf.Lerp(1.6f, -0.6f, nr), ry * 0.85f + 2f + air * 0.8f, w.crestZ - rz + 1f);
            if (u < 1f) { p = Vector3.Lerp(p, new Vector3(X - cSide * 3.5f, 2.8f, w.crestZ - w.F - 7.5f), 1f - u); l = Vector3.Lerp(l, new Vector3(X + cSide * 2.5f, 1.8f + ry * 0.25f, w.crestZ - 1f), 1f - u); }
            // a signature gets a wider shot: well back and looking up for the whale, back a little and higher for the big airs
            float wd = ph == S.Phase.Ride && R.SigOn ? R.bd.key == "jonah" ? 1f : R.air != null ? 0.45f : R.bd.key == "loaves" ? 0.2f : 0f : whT >= 0f ? 1f : 0f; wide += (wd - wide) * (1f - Mathf.Exp(-(wd > wide ? 2.6f : 1.6f) * dt));
            if (wide > 0.01f) { p += new Vector3(-cSide * 2.5f, 1.2f + air * 0.55f, -9f) * wide; l.y += (2.4f + air * 0.55f) * wide; if (R.air != null) om = 6f; }
            camT = Mathf.Clamp01(camT + (ph == S.Phase.Ride && R.air == null && (R.tube > 0 || (R.exitT > 0f && camT > 0.3f)) ? dt * 1.5f : -dt * 1.2f)); float e = camT * camT * (3 - 2 * camT);
            // clear of the water, where it is and where it's going
            if (e < 0.5f) p.y = Mathf.Max(Mathf.Max(p.y, R.SeaHeight(p.x, p.z) + 0.9f), Mathf.Max(R.SeaHeight(camP.x, camP.z), R.SeaHeight(camP.x + camPv.x * 0.35f, camP.z + camPv.z * 0.35f)) + 0.9f);
            if (e > 0)
            {   // in the barrel: low behind him, inside the curve of it, looking out of the mouth. It follows him right out through the mouth before it swings away.
                float cxr = rx - 4.3f + 0.9f * Mathf.Clamp01(rx / 6f), op = Mathf.Max(0.62f, R.LipOpen()), mid = Mathf.Max(rz + 0.25f, R.LipR(Mathf.Min(0f, cxr)) * op * 0.46f), low = Mathf.Clamp01((cxr + 1f) / 2f); Vector3 ox = new Vector3(o.x, 0f, 0f);
                p = Vector3.Lerp(p, C(w, cxr, Mathf.Max(ry + 0.95f - 0.35f * low, S.Height(w, cxr, mid) + 0.55f), mid) + ox, e); l = Vector3.Lerp(l, C(w, rx + 6f, ry + 0.95f, mid + 0.4f) + ox, e); om = 3.8f + 5.5f * e;
            }
            p.y += o.y; p.z += o.z; l.y += o.y; l.z += o.z;
            p.y = Mathf.Max(p.y, R.SeaHeight(p.x, p.z) + 0.6f);
        }
        // (camP and camL are in the surf's own space)
        if (!camInit) { camP = p; camL = l; camPv = camLv = Vector3.zero; camInit = true; }
        // it knows how fast he's climbing and dropping too, so he's never out of the picture on a big drop
        Vector3 now = riderRoot.localPosition, d = (now - hisP) / Mathf.Max(dt, 0.001f); hisP = now;
        if (!on) hisV = Vector3.zero; else if (Mathf.Abs(d.y) < 25f && Mathf.Abs(d.z) < 30f) { hisV.y += (d.y - hisV.y) * Mathf.Min(1f, dt * 9f); hisV.z += (d.z - hisV.z) * Mathf.Min(1f, dt * 9f); } hisV.x = on ? cVx : 0f;
        Spring(ref camP, ref camPv, p, new Vector3(hisV.x, hisV.y * (R.air != null ? 0.4f : 0.65f), hisV.z * 0.8f), om, dt); Spring(ref camL, ref camLv, l, new Vector3(hisV.x, hisV.y * 0.85f, hisV.z), om * 1.7f, dt);
        if (ph != S.Phase.Results) { float floor = R.SeaHeight(camP.x, camP.z) + 0.45f; if (camP.y < floor) { camP.y = floor; camPv.y = Mathf.Max(camPv.y, 0f); } }   // (the last resort)
        cam.transform.position = World(camP); if (sea != null) { Vector3 sp = sea.transform.localPosition; sp.x = camP.x; sea.transform.localPosition = sp; }
        roll += ((ph == S.Phase.Ride && w != null && R.air == null ? -R.rail * w.dir * 4f : 0f) - roll) * Mathf.Min(1f, dt * 5f);   // leans a touch with him
        cam.transform.rotation = Quaternion.LookRotation(transform.TransformVector(camL - camP)) * Quaternion.Euler(0f, 0f, roll);
        if (shake > 0f) { shake -= dt; cam.transform.position += Vector3.up * (0.12f * Mathf.Max(0f, shake) * Mathf.Sin(R.t * 60f)); }
        cam.fieldOfView += (58f + (ph == S.Phase.Ride ? Mathf.Max(0f, R.v - 8f) * 0.9f : 0f) + camT * 10f - cam.fieldOfView) * Mathf.Min(1f, dt * 3f);
        var lf = camL - camP; camYaw = Mathf.Atan2(lf.x, lf.z) * Mathf.Rad2Deg;
    }

    // ---------- the screen ----------
    // the heat: who's where (best two waves each), your waves, and names over the rivals
    void HeatPanel()
    {
        var rows = new List<(string n, float a, float b, bool you, string state)>();
        var (ma, mb) = S.BestTwo(R.myWaves); if (R.interfered) mb *= 0.5f;
        rows.Add(("You", ma, mb, true, ""));
        foreach (var rv in R.rivals) { var (a, b) = S.BestTwo(rv.waves); rows.Add((rv.name, a, b, false, rv.state == 1 ? " (riding)" : "")); }
        rows.Sort((x1, x2) => (x2.a + x2.b).CompareTo(x1.a + x1.b));
        Fill(new Rect(20, 120, 470, 46 + rows.Count * 34 + 40), new Color(0.03f, 0.08f, 0.14f, 0.72f));
        GUI.Label(new Rect(36, 126, 440, 34), "<b>THE HEAT</b> — best two waves count", label);
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i]; string c = r.you ? "#ffd75a" : "#e8f0f8";
            GUI.Label(new Rect(36, 166 + i * 34, 440, 34), $"<color={c}>{i + 1}. {r.n}{r.state}</color>   {r.a:0.00} + {r.b:0.00} = <b>{r.a + r.b:0.00}</b>", label);
        }
        string mine = R.myWaves.Count == 0 ? "no waves yet" : string.Join(", ", R.myWaves.ConvertAll(q => q.ToString("0.00")));
        GUI.Label(new Rect(36, 166 + rows.Count * 34 + 4, 440, 34), $"<color=#C6D8E6>your waves: {mine}{(R.interfered ? "  (interference)" : "")}</color>", label);
        var cam = UnityEngine.Camera.main;
        if (cam != null)
            for (int i = 0; i < R.rivals.Count && i < rivalRoots.Length; i++)
            {
                if (rivalRoots[i] == null) continue;
                Vector3 sp = cam.WorldToScreenPoint(rivalRoots[i].position + Vector3.up * 2.2f); if (sp.z < 1f || sp.z > 120f) continue;
                float gx = sp.x * 1920f / Screen.width, gy = (Screen.height - sp.y) * 1080f / Screen.height;
                GUI.Label(new Rect(gx - 150, gy - 18, 300, 30), $"<b>{R.rivals[i].name}</b>", small);
            }
    }
    void HeatResultsPanel()
    {
        Fill(new Rect(480, 260, 960, 520), new Color(0.03f, 0.08f, 0.14f, 0.92f)); Fill(new Rect(480, 260, 960, 4), new Color(1f, 0.84f, 0.38f));
        GUI.Label(new Rect(500, 276, 920, 30), $"{R.spot.name} — {S.RoundName(R.round)}", small);
        string head = R.Champion ? "🏆 CHAMPION OF THE BREAK!" : R.Advances ? "THROUGH TO " + S.RoundName(R.round + 1).ToUpper() + "!" : R.place == 1 ? "YOU WIN THE HEAT" : "OUT IN " + S.RoundName(R.round).ToUpper();
        var o = big.normal.textColor; big.normal.textColor = R.Champion || R.Advances ? new Color(1f, 0.84f, 0.38f) : new Color(0.9f, 0.9f, 0.95f); GUI.Label(new Rect(500, 306, 920, 70), head, big); big.normal.textColor = o;
        for (int i = 0; i < R.standings.Count; i++)
        {
            var q = R.standings[i]; string c = q.you ? "#ffd75a" : "#e8f0f8";
            GUI.Label(new Rect(560, 392 + i * 44, 820, 40), $"<color={c}>{i + 1}.  {q.name}</color>        {q.a:0.00}  +  {q.b:0.00}   =   <b>{q.total:0.00}</b>", label);
        }
        GUI.Label(new Rect(500, 580, 920, 70), $"+{R.gold} gold   ·   +{heatXp} XP" + (R.Champion ? "\nYour name goes up on the board in the surf shack." : R.Advances ? (R.spot.sea ? "\nPaddle out from your ship again when you're ready for the next heat." : "\nTalk to the surfer on the beach when you're ready for the next heat.") : "\nTry the heat again whenever you like."), small);
        if (R.resT > 1f) GUI.Label(new Rect(500, 700, 920, 40), "press " + Key("Space", "Ⓐ") + " to come ashore", small);
    }
    string Key(string keys, string pad) => byPad ? pad : keys;
    // the phone's four buttons, each with the key it's on
    void Caps(S.Phase ph)
    {
        GUI.Label(new Rect(1560, 26, 330, 34), $"<b>{Key("Esc", "Start")}</b>  menu", small); if (ph == S.Phase.Results) return; bool up = ph == S.Phase.Ride; var kb = Keyboard.current; var gp = Gamepad.current;
        string[] n = { !up ? "RIDE" : R.air != null ? "SPIN" : "JUMP", "STALL", "GRAB", "TRICK" }, k = { Key("Space", "Ⓐ"), Key("Shift", "Ⓑ"), Key("E", "Ⓧ"), Key("Q", "Ⓨ") };
        bool[] on = { (kb != null && kb.spaceKey.isPressed) || (gp != null && gp.buttonSouth.isPressed), (kb != null && kb.leftShiftKey.isPressed) || (gp != null && gp.buttonEast.isPressed), (kb != null && kb.eKey.isPressed) || (gp != null && gp.buttonWest.isPressed), (kb != null && kb.qKey.isPressed) || (gp != null && gp.buttonNorth.isPressed) };
        for (int i = 0; i < 4; i++) { var r = new Rect(1428 + i * 118, 992, 110, 66); Fill(r, on[i] ? new Color(0.85f, 0.62f, 0.18f, 0.85f) : new Color(0.03f, 0.08f, 0.14f, up || i < 2 ? 0.6f : 0.3f)); GUI.Label(r, $"<b>{n[i]}</b>\n<size=17>{k[i]}</size>", small); }
        var q = new Rect(24, 1016, 300, 42); Fill(q, new Color(0.03f, 0.08f, 0.14f, 0.5f)); GUI.Label(q, $"<size=17>{Key("W A S D", "left stick")}: {(up ? "lean and steer" : "paddle")}</size>", small);
    }
    void PausePanel()
    {
        using var quiet = GUI.Quiet();
        Fill(new Rect(0, 0, 1920, 1080), new Color(0.01f, 0.04f, 0.08f, 0.55f)); Fill(new Rect(560, 210, 800, 660), new Color(0.03f, 0.08f, 0.14f, 0.95f)); Fill(new Rect(560, 210, 800, 4), new Color(1f, 0.84f, 0.38f)); GUI.Label(new Rect(580, 226, 760, 60), R.spot.name, big);
        string[] n = { "Keep surfing", $"The board answers: {FeelNames[feel]}", R.free || R.phase == S.Phase.Results ? R.spot.sea ? "Back to your ship" : "Back to the beach" : "Come in, and count it up" };
        for (int i = 0; i < 3; i++)
        {
            var r = new Rect(660, 300 + i * 74, 600, 62); if (r.Contains(Event.current.mousePosition) && Event.current.delta.sqrMagnitude > 0f) choice = i; Fill(r, i == choice ? new Color(0.85f, 0.62f, 0.18f, 0.9f) : new Color(0.10f, 0.18f, 0.28f, 0.9f)); GUI.Label(r, $"<size=26><color={(i == choice ? "#2a1a04" : "#f2f6fb")}><b>{n[i]}</b></color></size>", small); if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Choose(i);
        }
        string A = Key("Space", "Ⓐ"), B = Key("Shift", "Ⓑ"), X = Key("E", "Ⓧ"), Y = Key("Q", "Ⓨ"), St = Key("W A S D", "left stick");
        GUI.Label(new Rect(610, 536, 700, 320), $"<b>{A}</b>  take the wave  ·  hold down the face for speed, let go to jump  ·  spin in the air\n<b>{St}</b>  up to the lip, down for speed, back toward the curl for the barrel\n<b>{B}</b>  stall: slower, deeper in the barrel\n<b>{X}</b> + {St} in the air  grabs  ·  on a hard turn, the rail\n<b>{Y}</b> + {St}  flips in the air, tricks at the lip, the nose-ride\n<b>{Key("F", "RB")}</b>  your board's own move, when the gold bar is full\n<b>{Key("N  /  M", "N / M on the keyboard")}</b>  next song  /  music", new GUIStyle(small) { alignment = TextAnchor.UpperLeft, fontSize = 21 });
    }
    static Texture2D whiteTex; GUIStyle big, label, small;
    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, whiteTex); GUI.color = o; }
    void OnGUI()
    {
        if (R == null || R.spot == null) return;
        if (whiteTex == null) { whiteTex = new Texture2D(1, 1); whiteTex.SetPixel(0, 0, Color.white); whiteTex.Apply(); }
        if (big == null)
        {
            big = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };
            label = new GUIStyle(GUI.skin.label) { fontSize = 24, wordWrap = true, richText = true }; label.normal.textColor = new Color(0.96f, 0.97f, 1f);
            small = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true, richText = true, alignment = TextAnchor.MiddleCenter }; small.normal.textColor = new Color(0.85f, 0.90f, 0.96f);
        }
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));
        if (R.Veil > 0f) Fill(new Rect(0, 0, 1920, 1080), new Color(0.86f, 0.93f, 0.96f, R.Veil));   // the soft fade back out to the line-up
        var ph = R.phase; int P_ = R.Pending;
        float left = Mathf.Max(0f, (R.heat ? S.HeatTime : S.SessionTime) - R.sessionT);
        Fill(new Rect(520, 20, 880, ph == S.Phase.Ride ? 92 : 64), new Color(0.03f, 0.08f, 0.14f, 0.72f));
        string top = R.free ? (R.wavesRidden > 0 ? "WAVE " + R.wavesRidden : R.spot.name.ToUpper()) + (R.W != null ? "   ·   " + S.Feet(R.W) + " FT, " + S.Knights(R.W) : "") + (R.tube > 0 ? $"   ·   <color=#8ef0ff><b>BARREL {R.tube:0.0}s</b></color>" : "") : (R.heat ? $"<b>{S.RoundName(R.round).ToUpper()}</b>   ·   {(int)left / 60}:{(int)left % 60:00}" : $"<b>{R.score}</b> GRACE   ·   WAVES {R.wavesRidden}/{S.Waves}   ·   {(int)left / 60}:{(int)left % 60:00}") + (P_ > 0 ? $"   ·   <color=#fff2c8><b>+{P_}{(R.combo.Count > 1 ? " ×" + R.Mult : "")}</b></color>" : "") + (R.tube > 0 ? $"   ·   <color=#8ef0ff><b>BARREL {R.tube:0.0}s</b></color>" : "");
        GUI.Label(new Rect(540, 28, 840, 40), top, label);
        if (ph == S.Phase.Ride)
        {
            float f = Mathf.Clamp01(R.v / 17f); Fill(new Rect(540, 78, 840, 14), new Color(1, 1, 1, 0.12f));
            Fill(new Rect(540, 78, 840 * f, 14), R.v > 11f ? new Color(0.56f, 0.94f, 1f) : R.v > 6f ? new Color(0.37f, 0.83f, 0.42f) : new Color(0.88f, 0.63f, 0.25f));
        }
        // the special meter, gold, down the right side
        {
            Rect m = new Rect(1830, 300, 26, 420); Fill(m, new Color(0.03f, 0.08f, 0.14f, 0.7f));
            float h = (m.height - 8) * Mathf.Clamp01(R.meter); bool full = R.meter >= 1f;
            Fill(new Rect(m.x + 4, m.y + m.height - 4 - h, m.width - 8, h), full ? Color.Lerp(new Color(1f, 0.84f, 0.38f), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f)) : new Color(1f, 0.78f, 0.3f));
            if (R.SigReady)
            {   // his board's own move
                Rect b = new Rect(1540, 620, 260, 74); Fill(b, Color.Lerp(new Color(0.85f, 0.60f, 0.13f), new Color(1f, 0.91f, 0.63f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f)));
                GUI.Label(b, $"<color=#3a2204><b>{R.Signature.button}</b>\n{Key("F", "RB")}</color>", small);
            }
            GUI.Label(new Rect(1700, 726, 200, 60), full ? "<b>SPECIAL!</b>\nGRAB + TRICK" : "special", small);
        }
        if (R.heat && ph != S.Phase.Results) HeatPanel();
        if (sound != null && Time.unscaledTime < sound.TitleUntil) GUI.Label(new Rect(560, 1036, 800, 34), "<color=#ffe9a8>♪ " + sound.Title + "</color>   <size=16>N: next   M: music</size>", small);
        if (ph == S.Phase.Paddle && R.commit == null && R.offer == null && !R.heat && road.Text != null)
        {   // the Surfer's Road, while he waits
            Fill(new Rect(40, 40, 520, 236), new Color(0.03f, 0.08f, 0.14f, 0.55f)); var lines = new GUIStyle(small) { alignment = TextAnchor.UpperLeft, fontSize = 21, wordWrap = false }; int st = LuminarSurfRoad.Stars();
            GUI.Label(new Rect(60, 52, 490, 34), $"<color=#ffd75a><b>★ {st} of {LuminarSurfRoad.Total}   {LuminarSurfRoad.Rank(st)}</b></color>", lines); GUI.Label(new Rect(60, 88, 490, 184), road.Text, lines);
        }
        string tip = "";
        if (ph == S.Phase.Paddle)
        {
            var n = R.Nearest; float d = n != null ? n.crestZ - R.pz : 99f;
            string Way(int dir) => dir > 0 ? "left ▶" : "◀ right";   // (as surfers say it, facing the beach; the arrow is the way on screen)
            tip = R.commit != null ? $"<b>going {Way(R.commit.dir)}</b>{(R.commit.better ? "" : "  (the short side)")}   ·   push the stick {(R.commit.dir > 0 ? "◀" : "▶")} to go the other way"
                : R.offer != null ? $"<color=#fff2c8><size=34><b>This one's yours — press {Key("Space", "Ⓐ")}</b></size></color>   best to the {Way(R.offer.dir)}{(R.offer.isLong ? "  ·  <b>a long one</b>" : "")}"
                : R.taken != null && d < 34f ? R.taken.name + "'s on this one. The next is yours"
                : d < 60f ? "a swell's on its way…" : "sit back. The next set's coming   ·   hold " + Key("Shift", "Ⓑ") + " to paddle in";
        }
        else if (ph == S.Phase.Pop)
        {
            tip = $"press {Key("Space", "Ⓐ")} in the green for a cleaner drop";
            Rect m = new Rect(760, 1000, 400, 22); float r = Mathf.Max(0f, R.popRing);
            Fill(m, new Color(1, 1, 1, 0.12f)); Fill(new Rect(m.x + m.width * 0.06f, m.y, m.width * 0.28f, m.height), new Color(0.75f, 0.96f, 0.77f));
            Fill(new Rect(m.x + m.width * r - 3, m.y - 5, 6, m.height + 10), new Color(0.95f, 0.76f, 0.31f));
        }
        else if (ph == S.Phase.Ride) tip = R.SigOn ? "" : R.SigReady && !LuminarStory.Flags.Contains("surf:sig:" + R.bd.key) ? $"<color=#ffd75a><b>your board's own move is ready:</b></color> press {Key("F", "RB")} for the {R.Signature.name}" : R.air != null ? "<b>SPIN</b>: tap JUMP   ·   GRAB + stick: Indy, Mute, Lien, Stalefish, Tail   ·   TRICK + stick (early): flips"
            : R.tube > 0 ? (R.dragon ? "<color=#ffd75a><b>⚔ stay in to deal more</b></color>" : "<color=#8ef0ff><b>COVERED</b></color>") + " — STALL or stick back: deeper   ·   stick down the line: out"
            : R.floatT > 0f ? "<b>FLOATING</b> on the lip — steer down to land it"
            : R.hangT > 0f ? "<b>ON THE NOSE</b> — let go of TRICK to step back (don't stay too long)"
            : R.walkT > 0f ? "<color=#ffd75a><b>✝ WALKING ON WATER</b></color>"
            : R.loading ? (R.s > 0.6f && R.th > 0f ? "<color=#fff2c8><b>LET GO — JUMP!</b></color>" : R.load < 1.4f ? "<b>picking up speed…</b>  now aim up at the lip" : "aim up and let go to jump")
            : R.FarOut ? "<color=#ffd27a><b>too far out!</b></color>  stick back toward the curl, or you'll lose the wave"
            : R.v < 5.2f && R.W != null && R.W.tb > 2.5f ? "<color=#ffd27a><b>slow?</b></color>  aim down the face and hold " + Key("Space", "Ⓐ")
            : R.wavesRidden <= 3 ? "down the face for speed (hold JUMP for more)   ·   up to the lip   ·   let go to jump" : "";
        if (tip != "") GUI.Label(new Rect(360, 920, 1200, 76), tip, small);
        if (Time.unscaledTime < callUntil && !string.IsNullOrEmpty(call))
        {
            var o = big.normal.textColor; big.normal.textColor = new Color(0, 0, 0, 0.6f); GUI.Label(new Rect(263, 263, 1400, 80), call, big);
            big.normal.textColor = callCol; GUI.Label(new Rect(260, 260, 1400, 80), call, big); big.normal.textColor = o;
        }
        Caps(ph);
        if (ph == S.Phase.Results && R.heat) HeatResultsPanel();
        if (ph == S.Phase.Results && R.free)
        {
            Fill(new Rect(560, 380, 800, 240), new Color(0.03f, 0.08f, 0.14f, 0.9f)); GUI.Label(new Rect(600, 396, 720, 30), R.spot.name, small); GUI.Label(new Rect(580, 430, 760, 60), "A good session", big);
            GUI.Label(new Rect(600, 505, 720, 40), $"{R.wavesRidden} waves   ·   {R.barrelsMade} barrels   ·   {Mathf.Max(1, Mathf.RoundToInt(R.sessionT / 60f))} min in the water", small);
            if (R.resT > 1f) GUI.Label(new Rect(600, 570, 720, 40), "press " + Key("Space", "Ⓐ") + " to come ashore", small);
        }
        if (ph == S.Phase.Results && R.tier != null)
        {
            var t = R.tier; ColorUtility.TryParseHtmlString(t.col, out Color tc);
            Fill(new Rect(560, 340, 800, 360), new Color(0.03f, 0.08f, 0.14f, 0.9f)); Fill(new Rect(560, 340, 800, 4), tc);
            GUI.Label(new Rect(600, 352, 720, 30), R.spot.name, small);
            var o = big.normal.textColor; big.normal.textColor = tc; GUI.Label(new Rect(580, 384, 760, 70), t.name, big); big.normal.textColor = o;
            GUI.Label(new Rect(600, 460, 720, 40), $"<i>{t.line}</i>", small);
            GUI.Label(new Rect(600, 510, 720, 130), $"{R.score} grace from {R.wavesRidden} waves   ·   best trick {R.bestTrick}   ·   barrels {R.barrelsMade}\n+{R.gold} gold   ·   +{t.xp} XP{(t.sp > 0 && spGiven ? "   ·   +1 skill point" : "")}{(newBest ? "\n<color=#8ef0ff>A new best here!</color>" : $"\nYour best here: {best}")}", small);
            if (R.resT > 1f) GUI.Label(new Rect(600, 650, 720, 40), "press " + Key("Space", "Ⓐ") + " to come ashore", small);
        }
        if (paused) PausePanel();
        GUI.matrix = keep;
    }
}
