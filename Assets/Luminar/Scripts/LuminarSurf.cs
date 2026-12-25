using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using S = LuminarSurfRules;

// The surf breaks (LuminarSurfRules has the rules): one scene, SurfBreaks, laid out for whichever break you paddled out
// at: Thornwood Rivermouth, Saltmere Point, Sunfall Reef or Mistral Bluffs. The surfer at each one (LuminarSurfer, below)
// sets NextSpot. Sets roll in across a sea that moves around you; you paddle where you like, catch a wave, ride it.
//
// The scene: X along the beach, +Z out to sea, the break line at Z = 0, the waterline at about Z = -58, the beach behind.
//
// Controls. Paddling: the left stick (WASD / arrows) points you, camera-relative; RIDE (Space, left mouse, pad Ⓐ) strokes;
// tap STALL (Shift, right mouse, pad Ⓑ) heading out to duck-dive under whitewater; hold STALL to come in. Turn for the
// beach and stroke hard as a steep face lifts you near the peak to catch it. Riding: as before (the stick points the board,
// down the line is toward the shoulder on screen, RIDE pumps on the face and spins in the air, hold STALL to slow into the
// barrel). Tricks (stage 3): GRAB (E, pad Ⓧ) and TRICK (Q, pad Ⓨ) with the stick; both together when the SPECIAL meter is
// full throw the signature move (see LuminarSurfRules).
public sealed class LuminarSurf : MonoBehaviour
{
    public Material waveMat, lipMat, foamMat, seaMat, boardMat;
    public LuminarRig rider;          // the knight's stand-in on the board
    public Transform board;
    public Renderer sea;              // the far sea, out past the moving water
    public string backScene = "LuminarWorld";
    public static string NextSpot = "saltmere";
    public static int NextHeat = -1;  // -1 a free surf; 0, 1, 2 a contest heat (Round 1, the Semifinal, the Final)
    public LuminarRig[] rivalRigs = new LuminarRig[3];   // the rivals' stand-ins, each on his own board (a contest)
    public Transform[] rivalBoards = new Transform[3];
    readonly Transform[] rivalRoots = new Transform[3];

    public static bool Running { get; private set; }
    S R; Mesh seaMesh; readonly Mesh[] lipMeshes = new Mesh[3]; readonly MeshRenderer[] lipShows = new MeshRenderer[3];
    Transform riderRoot, tilt;
    LuminarKnight knight; LuminarOrbit orbit; readonly List<Renderer> hidden = new List<Renderer>();
    string call = ""; Color callCol = Color.white; float callUntil; int seenCall;
    bool awarded, leaving, newBest, spGiven = true; int best; float camT; Vector3 camP, camL; bool camInit; float camYaw;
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
        foreach (var p in Both())
        {
            if (p.life <= 0) continue;
            p.life -= dt; p.t.position += p.v * dt; p.v.y -= 6f * dt; p.v *= 1f - dt * 1.2f;
            float f = Mathf.Max(0f, p.life / p.max); p.t.localScale = Vector3.one * p.size * (0.4f + 0.8f * (1f - f)) * f;
            if (p.life <= 0) p.t.gameObject.SetActive(false);
        }
    }
    IEnumerable<Puff> Both() { foreach (var p in pool) yield return p; foreach (var p in glory) yield return p; }
    // a point in a wave's curl frame → the scene (local to this object)
    static Vector3 C(S.Wave w, float x, float y, float z) => new Vector3(w.CurlX + w.dir * x, y, w.crestZ - z);
    Vector3 World(Vector3 local) => transform.TransformPoint(local);

    void Awake()
    {
        R = new S();
        R.spray = (x, y, z, n) => { if (R.W == null) return; for (int i = 0; i < n; i++) PuffAt(World(C(R.W, x, y, z)), new Vector3(Random.Range(-2f, 2f), 2f + Random.value * 4f, Random.Range(-2f, 2f)), 0.7f, 0.9f); };
        var sgo = new GameObject("The Moving Sea"); sgo.transform.SetParent(transform, false);
        seaMesh = new Mesh { name = "The Moving Sea" }; seaMesh.MarkDynamic(); sgo.AddComponent<MeshFilter>().sharedMesh = seaMesh; sgo.AddComponent<MeshRenderer>().sharedMaterial = waveMat;
        for (int i = 0; i < lipMeshes.Length; i++)
        {
            var lgo = new GameObject("A Thrown Lip"); lgo.transform.SetParent(transform, false);
            lipMeshes[i] = new Mesh { name = "Lip" }; lipMeshes[i].MarkDynamic(); lgo.AddComponent<MeshFilter>().sharedMesh = lipMeshes[i];
            lipShows[i] = lgo.AddComponent<MeshRenderer>(); lipShows[i].sharedMaterial = lipMat; lipShows[i].enabled = false;
        }
        for (int i = 0; i < 140; i++)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); s.name = "Spray"; Destroy(s.GetComponent<Collider>());
            s.transform.SetParent(transform, false); s.GetComponent<Renderer>().sharedMaterial = foamMat; s.SetActive(false);
            pool.Add(new Puff { t = s.transform });
        }
        var gold = new Material(foamMat) { color = new Color(1f, 0.84f, 0.38f) }; gold.EnableKeyword("_EMISSION"); if (gold.HasProperty("_EmissionColor")) gold.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.3f) * 2.2f);
        for (int i = 0; i < 60; i++)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); s.name = "Glory"; Destroy(s.GetComponent<Collider>());
            s.transform.SetParent(transform, false); s.GetComponent<Renderer>().sharedMaterial = gold; s.SetActive(false);
            glory.Add(new Puff { t = s.transform });
        }
        riderRoot = new GameObject("Rider").transform; riderRoot.SetParent(transform, false);
        tilt = new GameObject("Tilt").transform; tilt.SetParent(riderRoot, false);
        if (board != null) { board.SetParent(tilt, false); board.localPosition = Vector3.zero; board.localRotation = Quaternion.identity; }
        if (rider != null) { rider.transform.SetParent(tilt, false); var c = rider.GetComponent<Collider>(); if (c != null) Destroy(c); }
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
    }

    void Start()
    {
        knight = LuminarKnight.Main;
        if (knight != null)
        {
            orbit = knight.orbit; if (orbit != null) orbit.enabled = false;
            foreach (var r in knight.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
            if (knight.interactions != null) knight.interactions.ExternalLock = true;
        }
        var body = FindFirstObjectByType<LuminarCompanionBody>();   // the companion waits on the beach (out of sight)
        if (body != null) foreach (var r in body.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        R.Begin(NextSpot, NextHeat); Running = true;
        for (int i = 0; i < rivalRoots.Length; i++) if (rivalRoots[i] != null) rivalRoots[i].gameObject.SetActive(i < R.rivals.Count);
    }
    void OnDestroy() { Running = false; }

    // ---------- the pad ----------
    S.Pad Read()
    {
        var p = new S.Pad(); var kb = Keyboard.current; var mouse = Mouse.current; var pad = Gamepad.current;
        if (kb != null)
        {
            p.x += (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0);
            p.y += (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0);
            p.ride |= kb.spaceKey.wasPressedThisFrame;
            p.stall |= kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame;
            p.stallHeld |= kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
        }
        if (kb != null) { p.grab |= kb.eKey.wasPressedThisFrame; p.grabHeld |= kb.eKey.isPressed; p.trick |= kb.qKey.wasPressedThisFrame; p.trickHeld |= kb.qKey.isPressed; }
        if (pad != null) { p.grab |= pad.buttonWest.wasPressedThisFrame; p.grabHeld |= pad.buttonWest.isPressed; p.trick |= pad.buttonNorth.wasPressedThisFrame; p.trickHeld |= pad.buttonNorth.isPressed; }
        if (mouse != null) { p.ride |= mouse.leftButton.wasPressedThisFrame; p.stall |= mouse.rightButton.wasPressedThisFrame; p.stallHeld |= mouse.rightButton.isPressed; }
        if (pad != null)
        {
            var st = pad.leftStick.ReadValue(); p.x += st.x; p.y += st.y;
            p.ride |= pad.buttonSouth.wasPressedThisFrame; p.stall |= pad.buttonEast.wasPressedThisFrame; p.stallHeld |= pad.buttonEast.isPressed;
        }
        p.x = Mathf.Clamp(p.x, -1f, 1f); p.y = Mathf.Clamp(p.y, -1f, 1f);
        if (R.phase == S.Phase.Paddle)
        {   // the stick, turned by the camera, into a way to paddle in the scene
            float yaw = camYaw * Mathf.Deg2Rad, sx = p.x, sy = p.y;
            p.x = sx * Mathf.Cos(yaw) + sy * Mathf.Sin(yaw); p.y = -sx * Mathf.Sin(yaw) + sy * Mathf.Cos(yaw);
        }
        else if (R.W != null && R.W.dir < 0) p.x = -p.x;   // a left: down the line is to the left on screen
        return p;
    }

    void Update()
    {
        if (leaving) return;
        float dt = Time.deltaTime;
        bool done = R.Tick(dt, Read());
        if (R.callSerial != seenCall) { seenCall = R.callSerial; call = R.lastCall; ColorUtility.TryParseHtmlString(R.lastCallCol, out callCol); callUntil = Time.unscaledTime + 1.4f; }
        if (R.phase == S.Phase.Results && !awarded) Award();
        if (done) Leave();
        Draw(Mathf.Min(dt, 0.05f));
    }

    void Award()
    {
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

    int heatXp;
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
                LuminarStory.SetFlag(f);
                var me = R.standings.Find(q => q.you);
                LuminarJournal.Write(f, spot.place, $"I won the contest at {spot.name}: the Final, {me.a:0.00} and {me.b:0.00} for {me.total:0.00}. {S.RivalsFor(spot.key)[0].name} shook my hand on the beach and called me champion of the break.");
            }
        }
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }

    void Leave()
    {
        if (R.heat)
        {
            leaving = true; Running = false;
            foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear();
            if (orbit != null) orbit.enabled = true;
            if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = false;
            string ord = new[] { "1st", "2nd", "3rd", "4th" }[Mathf.Clamp(R.place - 1, 0, 3)];
            LuminarJournal.Toast($"{R.spot.name}, {S.RoundName(R.round)}: {ord}{(R.Champion ? " — champion!" : R.Advances ? " — through!" : "")} · +{R.gold} gold · +{heatXp} XP");
            if (LuminarGame.Current != null) LuminarGame.Current.Travel(backScene, R.spot.gate); else UnityEngine.SceneManagement.SceneManager.LoadScene(backScene);
            return;
        }
        leaving = true; Running = false;
        var t = R.tier ?? S.Tiers[S.Tiers.Length - 1];
        foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear();
        if (orbit != null) orbit.enabled = true;
        if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = false;
        LuminarJournal.Toast($"{R.spot.name}: {t.name} — {R.score} grace · +{R.gold} gold · +{t.xp} XP{(t.sp > 0 && spGiven ? " · +1 skill point" : "")}{(newBest ? " · a new best!" : "")}");
        if (LuminarGame.Current != null) LuminarGame.Current.Travel(backScene, R.spot.gate);
        else UnityEngine.SceneManagement.SceneManager.LoadScene(backScene);
    }

    // ---------- the moving sea: a grid around you, every swell summed into it ----------
    const int NX = 118, NZ = 104; const float Step = 1.2f;
    readonly List<Vector3> sv = new List<Vector3>(); readonly List<Vector2> suv = new List<Vector2>(); readonly List<int> st = new List<int>();
    void ShapeSea(Vector3 focus)
    {
        float ox = Mathf.Round(focus.x / Step) * Step - NX * Step * 0.5f, oz = Mathf.Round(focus.z / Step) * Step - NZ * Step * 0.42f;
        sv.Clear(); suv.Clear();
        for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++)
        {
            float X = ox + i * Step, Z = Mathf.Max(oz + j * Step, -60f);
            float edge = Mathf.Min(Mathf.Min(i, NX - 1 - i), Mathf.Min(j, NZ - 1 - j)) / 6f;   // (sinks to the far sea at the rim)
            float h = R.SeaHeight(X, Z) * Mathf.Clamp01(edge) + 0.06f * Mathf.Sin(X * 0.7f + R.t * 1.3f) * Mathf.Sin(Z * 0.5f - R.t);
            sv.Add(new Vector3(X, h + 0.02f, Z)); suv.Add(new Vector2(X * 0.08f, Z * 0.08f - R.t * 0.1f));
        }
        if (st.Count == 0)
        {
            for (int i = 0; i < NX - 1; i++) for (int j = 0; j < NZ - 1; j++)
            {
                int a = i * NZ + j, b = a + 1, c = a + NZ, d = c + 1;
                st.Add(a); st.Add(b); st.Add(c); st.Add(c); st.Add(b); st.Add(d);
            }
            Vector3 n = Vector3.Cross(sv[st[1]] - sv[st[0]], sv[st[2]] - sv[st[0]]);
            if (n.y < 0) for (int k = 0; k < st.Count; k += 3) { int s = st[k + 1]; st[k + 1] = st[k + 2]; st[k + 2] = s; }
            seaMesh.SetVertices(sv); seaMesh.SetUVs(0, suv); seaMesh.SetTriangles(st, 0);
        }
        else { seaMesh.SetVertices(sv); seaMesh.SetUVs(0, suv); }
        seaMesh.RecalculateNormals(); seaMesh.RecalculateBounds();
    }
    static float Bez(float a, float b, float c, float d, float u) { float m = 1 - u; return m * m * m * a + 3 * m * m * u * b + 3 * m * u * u * c + u * u * u * d; }
    readonly List<Vector3> lv = new List<Vector3>(); readonly List<Vector2> luv = new List<Vector2>(); readonly List<int> lt = new List<int>();
    readonly bool[] lipMade = new bool[3];
    void ShapeLip(int k, S.Wave w, float open)
    {
        const int LX = 30, LU = 12; var mesh = lipMeshes[k];
        lv.Clear(); luv.Clear();
        for (int i = 0; i < LX; i++)
        {
            float x = -10f + i * 0.5f, A = S.Amp(w, x), Rr = Mathf.Max(0.02f, S.LipROf(w, x) * open);
            for (int j = 0; j < LU; j++)
            {
                float u = j / (float)(LU - 1);
                lv.Add(C(w, x, Bez(A * 0.98f, A * 1.18f, A * 0.95f, Mathf.Max(0.05f, S.Height(w, x, Rr)), u), Bez(0f, Rr * 0.35f, Rr * 0.9f, Rr, u))); luv.Add(new Vector2(x * 0.1f, u));
            }
        }
        if (!lipMade[k])
        {
            if (lt.Count == 0)
                for (int i = 0; i < LX - 1; i++) for (int j = 0; j < LU - 1; j++)
                {
                    int a = i * LU + j, b = a + 1, c = a + LU, d = c + 1;
                    lt.Add(a); lt.Add(b); lt.Add(c); lt.Add(c); lt.Add(b); lt.Add(d);
                    lt.Add(a); lt.Add(c); lt.Add(b); lt.Add(c); lt.Add(d); lt.Add(b);   // both sides: you see it from under it, in the barrel
                }
            mesh.SetVertices(lv); mesh.SetUVs(0, luv); mesh.SetTriangles(lt, 0); lipMade[k] = true;
        }
        else { mesh.SetVertices(lv); mesh.SetUVs(0, luv); }
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
    }

    Vector3 SeaNormal(float X, float Z)
    {
        const float e = 0.25f;
        return new Vector3(-(R.SeaHeight(X + e, Z) - R.SeaHeight(X - e, Z)) / (2 * e), 1f, -(R.SeaHeight(X, Z + e) - R.SeaHeight(X, Z - e)) / (2 * e)).normalized;
    }

    float lastTh; readonly Dictionary<S.Wave, float> lastJump = new Dictionary<S.Wave, float>();
    void Draw(float dt)
    {
        var ph = R.phase;
        Vector3 focus = R.W != null && ph != S.Phase.Paddle ? C(R.W, ph == S.Phase.Wipe ? R.fallX : R.x, 0f, ph == S.Phase.Wipe ? R.fallZ : R.ZOf(R.s)) : new Vector3(R.px, 0f, R.pz);
        ShapeSea(focus);
        // the thrown lips: the hollow waves near you
        int li = 0;
        foreach (var w in R.waves)
        {
            if (li >= lipMeshes.Length) break;
            float op = S.LipOpenOf(w); if (op < 0.05f) continue;
            if (Mathf.Abs(w.CurlX - focus.x) > 70f || Mathf.Abs(w.crestZ - focus.z) > 70f) continue;
            ShapeLip(li, w, op); lipShows[li].enabled = true; li++;
        }
        for (; li < lipMeshes.Length; li++) lipShows[li].enabled = false;
        if (sea != null) sea.material.mainTextureOffset = new Vector2(R.t * 0.02f, -R.t * 0.19f);
        Puffs(dt);
        // whitewater along every broken wave near you, and the feathering lips
        foreach (var w in R.waves)
        {
            if (!w.broken || w.fade < 0.2f || Mathf.Abs(w.CurlX - focus.x) > 80f) continue;
            float a0 = S.Amp(w, 0f), len = Mathf.Min(40f, w.peel * w.tb + 6f);
            if (Random.value < 0.9f * w.fade) { float xb = -1f - Random.value * (len - 1f); PuffAt(World(C(w, xb, S.Amp(w, xb) * 0.7f + Random.value * 0.8f, w.F * (0.2f + Random.value * 0.6f))), new Vector3(Random.Range(-1f, 1f), 1f + Random.value * 2f, -(1.5f + Random.value * 2f)), 0.9f + Random.value * 0.6f, 0.9f); }
            if (Random.value < 0.5f * w.fade) PuffAt(World(C(w, Random.value * 4f, a0 * 1.02f, 0.2f)), new Vector3(Random.Range(-0.5f, 0.5f), 1.5f, 1.2f), 0.45f, 0.6f);
        }
        // a section throwing: the whole stretch goes at once
        foreach (var w in R.waves)
        {
            if (w.jumpT < 0f) continue;
            if (!lastJump.TryGetValue(w, out float seen) || seen != w.jumpT)
            {
                lastJump[w] = w.jumpT;
                for (int i = 0; i < 40; i++) { float xb = -Random.value * 13f; PuffAt(World(C(w, xb, S.Amp(w, xb) * (0.6f + Random.value * 0.6f), Random.value * w.F * 0.6f)), new Vector3(Random.Range(-2f, 2f), 2f + Random.value * 4f, -(1f + Random.value * 3f)), 1.0f + Random.value * 0.8f, 1.2f); }
            }
        }
        if (R.Covered && Random.value < 0.7f) { var w = R.W; float a0 = S.Amp(w, 0f); PuffAt(World(C(w, 1.5f + Random.value, a0 * 0.55f + Random.value * 0.6f, w.F * 0.4f + Random.value)), new Vector3(w.dir * (5f + Random.value * 3f), Random.Range(-0.3f, 1.2f), -0.5f), 0.5f, 0.6f); }
        DrawRider(dt); DrawRivals(dt);
        lastTh = R.th;
        Camera(dt);
    }

    void DrawRider(float dt)
    {
        if (rider == null) return;
        var ph = R.phase; var w = R.W;
        if (board != null && ph != S.Phase.Ride) board.localRotation = Quaternion.identity;
        if (ph == S.Phase.Ride || (ph == S.Phase.Kick && w != null))
        {
            float z = R.ZOf(R.s), y = R.air != null ? R.air.y : R.RiderY();
            if (ph == S.Phase.Kick) y -= (1.2f - R.kickT) * 0.6f;   // kicking out over the back
            Vector3 at = C(w, R.x, y, z); riderRoot.position = World(at);
            Vector3 up = R.air != null ? Vector3.up : SeaNormal(at.x, at.z);
            Vector3 fw = new Vector3(w.dir * Mathf.Cos(R.th), 0f, Mathf.Sin(R.th));   // up the face is toward the lip: out to sea, +Z
            fw = (fw - up * Vector3.Dot(fw, up)).normalized;
            riderRoot.rotation = Quaternion.Slerp(riderRoot.rotation, transform.rotation * Quaternion.LookRotation(fw, up), Mathf.Min(1f, dt * 10f));
            float spin = R.air != null ? R.air.spin * Mathf.Rad2Deg : 0f;
            float lean = R.air != null || R.floatT > 0f ? 0f : R.rail * 30f * w.dir;   // over on the rail
            tilt.localRotation = Quaternion.Euler(0f, spin, -lean);
            rider.pose = LuminarRig.Pose.Surf;
            rider.surfCrouch = R.stall || R.tube > 0 ? 1f : R.air != null && R.air.grab > 0 ? 0.8f : R.floatT > 0f ? 0.6f : 0.15f + 0.5f * R.pumpPulse + 0.25f * Mathf.Abs(R.rail);
            // spray off the tail on a hard carve
            if (R.air == null && R.floatT <= 0f && Mathf.Abs(R.rail) > 0.5f && R.v > 6f && Random.value < Mathf.Abs(R.rail) * 0.6f)
                PuffAt(riderRoot.position - riderRoot.forward * 0.8f + Vector3.up * 0.2f, -riderRoot.forward * 2f + riderRoot.right * (R.rail * w.dir * 2.5f) + Vector3.up * (1.5f + Random.value * 2f), 0.45f, 0.7f);
            rider.transform.localPosition = new Vector3(0f, 0.06f, 0f); rider.transform.localRotation = Quaternion.Euler(0f, w.dir > 0 ? -90f : 90f, 0f);   // (facing the wave)
            TrickPose(w, dt);
        }
        else if (ph == S.Phase.Wipe && w != null)
        {
            riderRoot.position = World(C(w, R.fallX, Mathf.Max(R.HAt(R.fallX, R.fallZ) - 0.4f, R.fallY), R.fallZ));
            tilt.localRotation *= Quaternion.Euler(dt * 170f, 0f, dt * 340f);
        }
        else if (ph == S.Phase.Pop && w != null)
        {   // pushing up off the board as the wave takes you
            float k = Mathf.Clamp01(R.popT / 0.6f), x = R.popRelX - w.CurlSpeed * R.popT, z = Mathf.Lerp(R.popZ, R.ZOf(0.9f), k);
            Vector3 at = C(w, x, S.Height(w, x, z) + 0.02f, z); riderRoot.position = World(at);
            riderRoot.rotation = Quaternion.Slerp(riderRoot.rotation, transform.rotation * Quaternion.LookRotation(Vector3.back, SeaNormal(at.x, at.z)), Mathf.Min(1f, dt * 8f));
            tilt.localRotation = Quaternion.identity; rider.pose = k < 0.5f ? LuminarRig.Pose.Paddle : LuminarRig.Pose.Surf; rider.surfCrouch = 1f;
            rider.transform.localRotation = Quaternion.Slerp(Quaternion.Euler(90f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f), k);
            rider.transform.localPosition = new Vector3(0f, 0.14f - 0.08f * k, -0.35f * (1f - k));
        }
        else
        {   // paddling: lying on the board, riding up over the swells
            Vector3 at = new Vector3(R.px, R.SeaHeight(R.px, R.pz) + 0.03f, R.pz);
            Vector3 fw = new Vector3(Mathf.Sin(R.heading), 0f, Mathf.Cos(R.heading)), up = SeaNormal(at.x, at.z);
            fw = (fw - up * Vector3.Dot(fw, up)).normalized;
            riderRoot.rotation = Quaternion.Slerp(riderRoot.rotation, transform.rotation * Quaternion.LookRotation(fw, up), Mathf.Min(1f, dt * 6f));
            if (R.tumble > 0f) tilt.localRotation *= Quaternion.Euler(dt * 300f, 0f, dt * 90f);
            else if (R.duckT > 0.4f) tilt.localRotation = Quaternion.Euler(20f, 0f, 0f);   // nose pushed under
            else tilt.localRotation = Quaternion.Slerp(tilt.localRotation, Quaternion.identity, Mathf.Min(1f, dt * 6f));
            rider.pose = LuminarRig.Pose.Paddle;
            rider.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); rider.transform.localPosition = new Vector3(0f, 0.14f, -0.35f);
            riderRoot.position = World(at + Vector3.down * (R.duckT > 0.4f ? 0.6f : 0f));
        }
    }

    // the rivals: paddling, sitting in the lineup, or riding their waves (sketched by the rules)
    void DrawRivals(float dt)
    {
        for (int i = 0; i < R.rivals.Count && i < rivalRoots.Length; i++)
        {
            var rv = R.rivals[i]; var root = rivalRoots[i]; var rig = rivalRigs[i]; if (root == null || rig == null) continue;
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
                rig.pose = rv.state == 2 ? LuminarRig.Pose.Paddle : LuminarRig.Pose.Sit;
                if (rv.state == 2) { rig.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); rig.transform.localPosition = new Vector3(0f, 0.14f, -0.35f); }
                else { rig.transform.localRotation = Quaternion.identity; rig.transform.localPosition = new Vector3(0f, -0.55f, -0.1f); }   // sitting astride, legs in the water
            }
        }
    }

    // the tricks, as the body and board show them
    void TrickPose(S.Wave w, float dt)
    {
        var a = R.air; Quaternion boardRot = Quaternion.identity;
        if (a != null)
        {
            if (a.grabName != null || a.grab > 0f) rider.surfCrouch = 1f;
            if (a.flip != null)
            {
                float f = Mathf.Clamp01(a.flipP) * 360f;
                switch (a.flip)
                {
                    case "RODEO FLIP": tilt.localRotation *= Quaternion.AngleAxis(f, new Vector3(1f, 0f, 1f).normalized); break;
                    case "FRONTSIDE FLIP": tilt.localRotation *= Quaternion.Euler(f, 0f, 0f); break;
                    case "ALLEY-OOP": tilt.localRotation *= Quaternion.Euler(0f, -f, 0f); break;
                    case "KICK FLIP": boardRot = Quaternion.Euler(0f, 0f, f); break;
                    case "SUPERMAN": rider.transform.localPosition += new Vector3(0f, 0.5f * Mathf.Sin(a.flipP * Mathf.PI), -0.4f * Mathf.Sin(a.flipP * Mathf.PI)); rider.surfCrouch = 0f; break;
                }
            }
            if (a.special && Random.value < 0.8f) PuffAt(riderRoot.position + Random.insideUnitSphere * 0.6f, Random.insideUnitSphere * 2f + Vector3.up, 0.35f, 1.2f, true);
        }
        else if (R.lipTrickT > 0f)
        {
            float k = 1f - R.lipTrickT / 0.6f;
            switch (R.lipTrick)
            {
                case "TAIL SLIDE": boardRot = Quaternion.Euler(0f, 70f * Mathf.Sin(k * Mathf.PI), 0f); break;
                case "FINS-FREE SNAP": boardRot = Quaternion.Euler(0f, 160f * Mathf.Sin(k * Mathf.PI), 0f); break;
                case "REENTRY": tilt.localRotation *= Quaternion.Euler(-35f * Mathf.Sin(k * Mathf.PI), 0f, 0f); break;
                default: rider.surfCrouch = 0.8f; break;
            }
            if (Random.value < 0.6f) PuffAt(riderRoot.position + Vector3.up * 0.3f, Random.insideUnitSphere * 3f + Vector3.up * 2f, 0.5f, 0.7f);
        }
        else if (R.hangT > 0f)
        {   // walked up to the nose
            float k = Mathf.Clamp01(R.hangT / 1.2f); rider.transform.localPosition = new Vector3(0f, 0.06f, 0.75f * k); rider.surfCrouch = 0.1f;
            rider.transform.localRotation = Quaternion.Euler(0f, w.dir > 0 ? -60f : 60f, 0f);
        }
        if (R.walkT > 0f) { rider.surfCrouch = 0f; if (Random.value < 0.9f) PuffAt(riderRoot.position + Vector3.up * 0.1f, new Vector3(Random.Range(-1f, 1f), 1.5f, Random.Range(-1f, 1f)), 0.3f, 1.4f, true); }
        if (R.partT > 0f && Random.value < 0.9f) { float xb = -Random.value * 8f; PuffAt(World(C(w, xb, S.Amp(w, xb) * 1.05f, Random.value * S.LipROf(w, xb))), Random.insideUnitSphere + Vector3.up, 0.4f, 1.2f, true); }
        if (board != null) board.localRotation = boardRot;
    }

    void Camera(float dt)
    {
        var cam = UnityEngine.Camera.main; if (cam == null) return;
        float k = Mathf.Min(1f, dt * 3.2f); Vector3 p, l; var ph = R.phase; var w = R.W;
        if (ph == S.Phase.Results)
        {   // the beach, looking out at the sets
            p = new Vector3(R.px * 0.3f, 6f, -66f); l = new Vector3(R.px * 0.3f, 1.5f, 10f);
        }
        else if (ph == S.Phase.Paddle || w == null)
        {   // behind you, low over the water; facing out it looks at the swells coming
            Vector3 at = new Vector3(R.px, R.SeaHeight(R.px, R.pz), R.pz), fw = new Vector3(Mathf.Sin(R.heading), 0f, Mathf.Cos(R.heading));
            p = at - fw * 7.5f + Vector3.up * 3.2f; l = at + fw * 12f + Vector3.up * 1.0f;
            p.y = Mathf.Max(p.y, R.SeaHeight(p.x, p.z) + 1.4f);
            camT = 0f;
        }
        else
        {   // on the wave: from the beach side of the face, as the browser did, turned into the scene
            float rx = ph == S.Phase.Wipe ? R.fallX : R.x, rz = R.ZOf(R.s), ry = S.Height(w, rx, rz);
            p = C(w, rx - 7.5f, ry * 0.55f + 2.6f, w.F + 8.5f); l = C(w, rx + 4.5f, ry * 0.6f + 0.8f, rz - 1.5f);
            if (ph == S.Phase.Pop) { p = C(w, R.popRelX - 3f, 3.4f, w.F + 9f); l = C(w, R.popRelX + 3f, 1.4f, 0f); }
            // in the barrel the camera swings round to the mouth and looks back up the tube at you
            camT = Mathf.Clamp01(camT + (R.tube > 0 && ph == S.Phase.Ride ? dt * 2.6f : -dt * 1.4f)); float e = camT * camT * (3 - 2 * camT);
            if (e > 0)
            {
                float cx = Mathf.Min(rx + 4.4f, 2f), Rr = R.LipR(cx) * Mathf.Max(0.5f, R.LipOpen()), zc = Rr * 0.55f, cy = (R.Ax(Mathf.Max(0, cx)) + R.HAt(cx, zc)) * 0.5f + 0.1f;
                p = Vector3.Lerp(p, C(w, cx, cy, zc), e); l = Vector3.Lerp(l, C(w, rx - 5f, ry + 0.55f, rz * 0.85f), e);
            }
        }
        p = World(p); l = World(l);
        if (!camInit) { camP = p; camL = l; camInit = true; }
        camP = Vector3.Lerp(camP, p, k); camL = Vector3.Lerp(camL, l, k);
        cam.transform.position = camP; cam.transform.rotation = Quaternion.LookRotation(camL - camP);
        var lf = transform.InverseTransformDirection(camL - camP); camYaw = Mathf.Atan2(lf.x, lf.z) * Mathf.Rad2Deg;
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
        GUI.Label(new Rect(36, 166 + rows.Count * 34 + 4, 440, 34), $"<color=#9fb6c8>your waves: {mine}{(R.interfered ? "  (interference)" : "")}</color>", label);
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
        GUI.Label(new Rect(500, 580, 920, 70), $"+{R.gold} gold   ·   +{heatXp} XP" + (R.Champion ? "\nYour name goes up on the board in the surf shack." : R.Advances ? "\nTalk to the surfer on the beach when you're ready for the next heat." : "\nTry the heat again whenever you like."), small);
        if (R.resT > 1f) GUI.Label(new Rect(500, 700, 920, 40), "tap RIDE or STALL to come ashore", small);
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
        var ph = R.phase; int P_ = R.Pending;
        float left = Mathf.Max(0f, (R.heat ? S.HeatTime : S.SessionTime) - R.sessionT);
        Fill(new Rect(520, 20, 880, ph == S.Phase.Ride ? 92 : 64), new Color(0.03f, 0.08f, 0.14f, 0.72f));
        string top = (R.heat ? $"<b>{S.RoundName(R.round).ToUpper()}</b>   ·   {(int)left / 60}:{(int)left % 60:00}" : $"<b>{R.score}</b> GRACE   ·   WAVES {R.wavesRidden}/{S.Waves}   ·   {(int)left / 60}:{(int)left % 60:00}") + (P_ > 0 ? $"   ·   <color=#fff2c8><b>+{P_}{(R.combo.Count > 1 ? " ×" + R.Mult : "")}</b></color>" : "") + (R.tube > 0 ? $"   ·   <color=#8ef0ff><b>BARREL {R.tube:0.0}s</b></color>" : "");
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
            GUI.Label(new Rect(1700, 726, 200, 60), full ? "<b>SPECIAL!</b>\nGRAB + TRICK" : "special", small);
        }
        if (R.heat && ph != S.Phase.Results) HeatPanel();
        string tip = "";
        if (ph == S.Phase.Paddle)
        {
            var n = R.Nearest; string sw = "";
            if (n != null) { float d = n.crestZ - R.pz; sw = n.broken ? "whitewater coming: head out and tap STALL to duck-dive" : d > 40f ? "a swell out the back…" : d > n.F + 3f ? "<color=#fff2c8><b>a set's coming!</b></color> get to the peak, turn for the beach" : "<b>NOW — paddle! (RIDE, RIDE, RIDE)</b>"; }
            tip = (R.tumble > 0 ? "<color=#e0563a><b>caught inside — tumbling</b></color>" : sw) + "\nstick: paddle   ·   RIDE: stroke   ·   hold STALL: paddle in";
            Rect m = new Rect(810, 1000, 300, 10); Fill(m, new Color(1, 1, 1, 0.15f)); Fill(new Rect(m.x, m.y, m.width * Mathf.Clamp01(R.pspeed / 4.4f), m.height), R.pspeed >= 2.4f ? new Color(0.37f, 0.83f, 0.42f) : new Color(0.95f, 0.76f, 0.31f));
            Fill(new Rect(m.x + m.width * (2.4f / 4.4f) - 1, m.y - 4, 3, m.height + 8), Color.white);
        }
        else if (ph == S.Phase.Pop)
        {
            tip = "<b>POP UP</b>  — tap RIDE as the marker reaches the bright green";
            Rect m = new Rect(760, 1000, 400, 22); float r = Mathf.Max(0f, R.popRing);
            Fill(m, new Color(1, 1, 1, 0.12f)); Fill(new Rect(m.x, m.y, m.width * 0.42f, m.height), new Color(0.18f, 0.48f, 0.23f)); Fill(new Rect(m.x + m.width * 0.08f, m.y, m.width * 0.2f, m.height), new Color(0.75f, 0.96f, 0.77f));
            Fill(new Rect(m.x + m.width * r - 3, m.y - 5, 6, m.height + 10), new Color(0.95f, 0.76f, 0.31f));
        }
        else if (ph == S.Phase.Ride) tip = R.air != null ? "RIDE: spin 180°   ·   GRAB + stick: Indy, Mute, Lien, Stalefish, Tail   ·   TRICK + stick (early): Alley-oop, Rodeo, Superman, flips   ·   land facing down the line"
            : R.tube > 0 ? "<color=#8ef0ff><b>COVERED</b></color> — stay low on the face, keep your line, get out the end"
            : R.floatT > 0f ? "<b>FLOATING</b> on the lip — steer down to land it"
            : R.hangT > 0f ? "<b>ON THE NOSE</b> — let go of TRICK to step back (don't stay too long)"
            : R.walkT > 0f ? "<color=#ffd75a><b>✝ WALKING ON WATER</b></color>"
            : "stick: carve   ·   RIDE: pump   ·   lip by the curl: floater   ·   STALL: barrel   ·   TRICK at the lip: lip trick   ·   hold TRICK: hang ten   ·   GRAB in a carve: rail grab";
        if (tip != "") GUI.Label(new Rect(360, 920, 1200, 76), tip, small);
        if (Time.unscaledTime < callUntil && !string.IsNullOrEmpty(call))
        {
            var o = big.normal.textColor; big.normal.textColor = new Color(0, 0, 0, 0.6f); GUI.Label(new Rect(263, 263, 1400, 80), call, big);
            big.normal.textColor = callCol; GUI.Label(new Rect(260, 260, 1400, 80), call, big); big.normal.textColor = o;
        }
        if (ph == S.Phase.Results && R.heat) HeatResultsPanel();
        if (ph == S.Phase.Results && R.tier != null)
        {
            var t = R.tier; ColorUtility.TryParseHtmlString(t.col, out Color tc);
            Fill(new Rect(560, 340, 800, 360), new Color(0.03f, 0.08f, 0.14f, 0.9f)); Fill(new Rect(560, 340, 800, 4), tc);
            GUI.Label(new Rect(600, 352, 720, 30), R.spot.name, small);
            var o = big.normal.textColor; big.normal.textColor = tc; GUI.Label(new Rect(580, 384, 760, 70), t.name, big); big.normal.textColor = o;
            GUI.Label(new Rect(600, 460, 720, 40), $"<i>{t.line}</i>", small);
            GUI.Label(new Rect(600, 510, 720, 130), $"{R.score} grace from {R.wavesRidden} waves   ·   best trick {R.bestTrick}   ·   barrels {R.barrelsMade}\n+{R.gold} gold   ·   +{t.xp} XP{(t.sp > 0 && spGiven ? "   ·   +1 skill point" : "")}{(newBest ? "\n<color=#8ef0ff>A new best here!</color>" : $"\nYour best here: {best}")}", small);
            if (R.resT > 1f) GUI.Label(new Rect(600, 650, 720, 40), "tap RIDE or STALL to come ashore", small);
        }
        GUI.matrix = keep;
    }
}

// The surfer at each break: Zeb on Saltmere's Long Pier, and one on each other break's beach. He sends you out to the
// SurfBreaks scene for his break, and you come back to him.
public sealed class LuminarSurfer : MonoBehaviour, ILuminarTalk
{
    public string who = "Surfer Zeb", scene = "SurfBreaks", arriveAt = "The Surf (arrival)", spot = "saltmere";
    public string[] intro;
    public void Talk(LuminarInteractor actor)
    {
        var sp = LuminarSurfRules.SpotFor(spot);
        int best = 0; string pre = "surf:best:" + spot + ":";
        foreach (var f in LuminarStory.Flags) if (f.StartsWith(pre) && int.TryParse(f.Substring(pre.Length), out int b) && b > best) best = b;
        bool won = LuminarStory.Flags.Contains("surf:champ:" + spot);
        string[] say = won ? new[] { $"The champion of {sp.name}! Your name's on the board in the shack. Out for a free surf, or will you defend it?" }
            : best > 0 ? new[] { $"Your best session here's {best} grace. The sets are still rolling. Out again? Or try the contest: three heats, four of us out there, the judges on the beach." }
            : intro != null && intro.Length > 0 ? intro
            : new[] { $"{sp.name}: {sp.feel}.", "Sit out past the break and watch for the sets. When one stands up near you, turn for the beach and paddle hard: it'll lift you and you're on.",
                      "Get caught inside and the whitewater rolls you, unless you duck under it. And mix your turns, the old men on the beach hate the same move twice.",
                      "When you're ready there's the contest: three heats, four surfers in each, five judges on the beach. Your best two waves count." };
        int reached = 0; for (int r = 1; r <= 2; r++) if (LuminarStory.Flags.Contains("surf:round:" + spot + ":" + r)) reached = r;
        bool champ = LuminarStory.Flags.Contains("surf:champ:" + spot);
        string contest = champ ? "Ride the Final again" : "The contest: " + LuminarSurfRules.RoundName(reached);
        actor.Say(who, say, () =>
            actor.Ask($"Paddle out at {sp.name}?", new[] { "Free surf", contest, "Not now" }, pick =>
            {
                if (pick == 2) return;
                LuminarSurf.NextSpot = spot; LuminarSurf.NextHeat = pick == 1 ? (champ ? 2 : reached) : -1;
                if (LuminarGame.Current != null) LuminarGame.Current.Travel(scene, arriveAt); else UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
            }));
    }
}
