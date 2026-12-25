using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using S = LuminarSurfRules;

// Saltmere Point: the surf (the browser's engine/surf.js; the rules are LuminarSurfRules). Surfer Zeb on the Long Pier
// sends you out here (LuminarSurfer, below); a set of five waves, then the tier, the purse and back to the pier.
//
// The rules work in the curl's frame: x along the wave (+ down the line, toward the shoulder), z toward the shore, y up.
// Here that frame is laid in the scene with the shore toward -Z (so the camera, on the shore side looking out, sees the
// wave peel left to right as it did in the browser): scene = (x, y, -z). The wave stands still and the sea moves past.
//
// Controls: the left stick (WASD / arrows) points the board (right is down the line, up is up the face). RIDE: Space,
// the left mouse button or the pad's south button (paddle, pop up, spin in the air). STALL: Shift, the right mouse
// button or the pad's east button, held (slow into the barrel, grab in the air; at the start of a lineup it ends the set).
public sealed class LuminarSurf : MonoBehaviour
{
    public Material waveMat, lipMat, foamMat, seaMat, boardMat;
    public LuminarRig rider;          // the knight's stand-in on the board
    public Transform board;           // the board under him (the rider proxy's parent sets its pose)
    public Renderer sea;
    public string backScene = "LuminarWorld", backAt = "The Long Pier (Saltmere)";

    public static bool Running { get; private set; }
    S R; Mesh waveMesh, lipMesh; MeshRenderer lipShow; Transform riderRoot, tilt;
    LuminarKnight knight; LuminarOrbit orbit; readonly List<Renderer> hidden = new List<Renderer>();
    string call = ""; Color callCol = Color.white; float callUntil; int seenCall;
    bool awarded, leaving, newBest; int best; float camT; Vector3 camP, camL; bool camInit;
    Texture2D rippleTex;

    // ---------- spray ----------
    class Puff { public Transform t; public Vector3 v; public float life, max, size; }
    readonly List<Puff> pool = new List<Puff>(); int poolI;
    void PuffAt(Vector3 at, Vector3 v, float size, float life)
    {
        if (pool.Count == 0) return;
        var p = pool[poolI = (poolI + 1) % pool.Count]; p.t.position = at; p.v = v; p.life = p.max = life; p.size = size; p.t.gameObject.SetActive(true);
    }
    void Puffs(float dt)
    {
        foreach (var p in pool)
        {
            if (p.life <= 0) continue;
            p.life -= dt; p.t.position += p.v * dt; p.v.y -= 6f * dt; p.v *= 1f - dt * 1.2f;
            float f = Mathf.Max(0f, p.life / p.max); p.t.localScale = Vector3.one * p.size * (0.4f + 0.8f * (1f - f)) * f;
            if (p.life <= 0) p.t.gameObject.SetActive(false);
        }
    }
    static Vector3 P(float x, float y, float z) => new Vector3(x, y, -z);   // the curl's frame → the scene

    void Awake()
    {
        R = new S();
        R.spray = (x, y, z, n) => { for (int i = 0; i < n; i++) PuffAt(P(x, y, z), new Vector3(Random.Range(-2f, 2f), 2f + Random.value * 4f, -Random.Range(-2f, 2f)), 0.7f, 0.9f); };
        var wgo = new GameObject("The Wave"); wgo.transform.SetParent(transform, false);
        waveMesh = new Mesh { name = "The Wave" }; waveMesh.MarkDynamic(); wgo.AddComponent<MeshFilter>().sharedMesh = waveMesh; wgo.AddComponent<MeshRenderer>().sharedMaterial = waveMat;
        var lgo = new GameObject("The Lip"); lgo.transform.SetParent(transform, false);
        lipMesh = new Mesh { name = "The Lip" }; lipMesh.MarkDynamic(); lgo.AddComponent<MeshFilter>().sharedMesh = lipMesh; lipShow = lgo.AddComponent<MeshRenderer>(); lipShow.sharedMaterial = lipMat;
        for (int i = 0; i < 90; i++)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); s.name = "Spray"; Destroy(s.GetComponent<Collider>());
            s.transform.SetParent(transform, false); s.GetComponent<Renderer>().sharedMaterial = foamMat; s.SetActive(false);
            pool.Add(new Puff { t = s.transform });
        }
        // the rider: a root that follows the board's place and slope, a tilt under it (lean, the air's spin), the board and him
        riderRoot = new GameObject("Rider").transform; riderRoot.SetParent(transform, false);
        tilt = new GameObject("Tilt").transform; tilt.SetParent(riderRoot, false);
        if (board != null) { board.SetParent(tilt, false); board.localPosition = Vector3.zero; board.localRotation = Quaternion.identity; }
        if (rider != null) { rider.transform.SetParent(tilt, false); var c = rider.GetComponent<Collider>(); if (c != null) Destroy(c); }
        // the sea's ripples, scrolled past the wave
        rippleTex = new Texture2D(64, 64); rippleTex.wrapMode = TextureWrapMode.Repeat;
        var rnd = new System.Random(1234567);
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
        {
            float n = 0.5f + 0.25f * Mathf.Sin(x * 0.39f + y * 0.11f) + 0.15f * Mathf.Sin(y * 0.6f - x * 0.2f) + 0.1f * (float)rnd.NextDouble();
            rippleTex.SetPixel(x, y, Color.Lerp(new Color(0.78f, 0.88f, 0.94f), Color.white, n));
        }
        rippleTex.Apply();
        if (sea != null) { sea.material.mainTexture = rippleTex; sea.material.mainTextureScale = new Vector2(24f, 24f); }
        foreach (var f in LuminarStory.Flags) if (f.StartsWith("surf:best:") && int.TryParse(f.Substring(10), out int b) && b > best) best = b;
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
        R.Begin(); Running = true;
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
        if (mouse != null) { p.ride |= mouse.leftButton.wasPressedThisFrame; p.stall |= mouse.rightButton.wasPressedThisFrame; p.stallHeld |= mouse.rightButton.isPressed; }
        if (pad != null)
        {
            var st = pad.leftStick.ReadValue(); p.x += st.x; p.y += st.y;
            p.ride |= pad.buttonSouth.wasPressedThisFrame; p.stall |= pad.buttonEast.wasPressedThisFrame; p.stallHeld |= pad.buttonEast.isPressed;
        }
        p.x = Mathf.Clamp(p.x, -1f, 1f); p.y = Mathf.Clamp(p.y, -1f, 1f);
        return p;
    }

    void Update()
    {
        if (leaving) return;
        float dt = Time.deltaTime;
        bool done = R.Tick(dt, Read());
        if (R.callSerial != seenCall) { seenCall = R.callSerial; call = R.lastCall; ColorUtility.TryParseHtmlString(R.lastCallCol, out callCol); callUntil = Time.unscaledTime + 1.2f; }
        if (R.phase == S.Phase.Results && !awarded) Award();
        if (done) Leave();
        Draw(Mathf.Min(dt, 0.05f));
    }

    void Award()
    {
        awarded = true; var t = R.tier;
        if (knight != null) { LuminarProgress.AddGold(knight, t.gold); LuminarProgress.GainXp(knight, t.xp); }
        int ti = System.Array.IndexOf(S.Tiers, t);
        // the browser gave its skill point every time: here once for each of the two top tiers
        if (t.sp > 0) { string f = ti == 0 ? "sp:surf:narrow" : "sp:surf:golden"; if (!LuminarStory.Flags.Contains(f)) LuminarStory.SetFlag(f); else spGiven = false; }
        newBest = R.score > best;
        if (newBest) { foreach (var f in new List<string>(LuminarStory.Flags)) if (f.StartsWith("surf:best:")) LuminarStory.ClearFlag(f); LuminarStory.SetFlag("surf:best:" + R.score); best = R.score; }
        string tf = "surf:tier:" + (S.Tiers.Length - 1 - ti);
        if (!LuminarStory.Flags.Contains(tf))
        {
            LuminarStory.SetFlag(tf);
            if (ti <= 3) LuminarJournal.Write(tf, "Saltmere", ti == 0 ? $"I rode the Narrow Way at Saltmere Point: {R.score} grace in a five-wave set, and out of the barrel clean. Zeb says the sea itself took notice."
                : ti == 1 ? $"A Golden Barrel at Saltmere Point: {R.score} grace in a set. The fishermen on the pier were cheering."
                : ti == 2 ? $"A Silver Curl at Saltmere Point: {R.score} grace."
                : $"My first Bronze Conch in the surf at Saltmere Point: {R.score} grace. Zeb grinned.");
        }
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }
    bool spGiven = true;

    void Leave()
    {
        leaving = true; Running = false;
        var t = R.tier ?? S.Tiers[S.Tiers.Length - 1];
        foreach (var r in hidden) if (r != null) r.enabled = true; hidden.Clear();
        if (orbit != null) orbit.enabled = true;
        if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = false;
        LuminarJournal.Toast($"{t.name} — {R.score} grace · +{t.gold} gold · +{t.xp} XP{(t.sp > 0 && spGiven ? " · +1 skill point" : "")}{(newBest ? " · a new best!" : "")}");
        if (LuminarGame.Current != null) LuminarGame.Current.Travel(backScene, backAt);
        else UnityEngine.SceneManagement.SceneManager.LoadScene(backScene);
    }

    // ---------- the wave's shape, each frame ----------
    readonly List<Vector3> wv = new List<Vector3>(); readonly List<Vector2> wuv = new List<Vector2>(); readonly List<int> wt = new List<int>();
    readonly List<Vector3> lv = new List<Vector3>(); readonly List<Vector2> luv = new List<Vector2>(); readonly List<int> lt = new List<int>();
    static readonly float[] Zs = BuildZs();
    static float[] BuildZs()
    {
        var l = new List<float>();
        for (float z = -16f; z < 0f; z += 1.6f) l.Add(z);
        for (int i = 0; i <= 18; i++) l.Add(i / 18f);   // (fractions of F: the face, finely)
        for (float z = 1.5f; z <= 14f; z += 1.5f) l.Add(100f + z);   // (F + this: the flat in front)
        return l.ToArray();
    }
    float ZAt(int j)
    {
        float z = Zs[j]; return z >= 100f ? R.W.F + (z - 100f) : z >= 0f ? z * R.W.F : z;   // (behind the lip in metres; the face in fractions of F; the flat past F)
    }
    void ShapeWave(float grow)
    {
        wv.Clear(); wuv.Clear();
        int nx = 0;
        for (float x = S.X0 - 10f; x <= S.X1 + 10f; x += 1f) nx++;
        int nz = Zs.Length; float A0 = R.W.A0; R.W.A0 = A0 * grow;
        for (int i = 0; i < nx; i++)
        {
            float x = S.X0 - 10f + i;
            for (int j = 0; j < nz; j++) { float z = ZAt(j); wv.Add(P(x, R.HAt(x, z), z)); wuv.Add(new Vector2(x * 0.08f + R.t * 0.05f, z * 0.08f)); }
        }
        R.W.A0 = A0;
        if (wt.Count == 0)
        {
            for (int i = 0; i < nx - 1; i++) for (int j = 0; j < nz - 1; j++)
            {
                int a = i * nz + j, b = a + 1, c = a + nz, d = c + 1;
                wt.Add(a); wt.Add(b); wt.Add(c); wt.Add(c); wt.Add(b); wt.Add(d);
            }
            // face it up whichever way the frame turned it
            Vector3 n = Vector3.Cross(wv[wt[1]] - wv[wt[0]], wv[wt[2]] - wv[wt[0]]);
            if (n.y < 0) for (int k = 0; k < wt.Count; k += 3) { int s = wt[k + 1]; wt[k + 1] = wt[k + 2]; wt[k + 2] = s; }
            waveMesh.SetVertices(wv); waveMesh.SetUVs(0, wuv); waveMesh.SetTriangles(wt, 0);
        }
        else { waveMesh.SetVertices(wv); waveMesh.SetUVs(0, wuv); }
        waveMesh.RecalculateNormals(); waveMesh.RecalculateBounds();
    }
    static float Bez(float a, float b, float c, float d, float u) { float m = 1 - u; return m * m * m * a + 3 * m * m * u * b + 3 * m * u * u * c + u * u * u * d; }
    void ShapeLip(float open)
    {
        lv.Clear(); luv.Clear();
        const int NX = 30, NU = 12; bool first = lt.Count == 0;
        for (int i = 0; i < NX; i++)
        {
            float x = -10f + i * 0.5f, A = R.Ax(x), Rr = Mathf.Max(0.02f, R.LipR(x) * open);
            for (int k = 0; k < NU; k++)
            {
                float u = k / (float)(NU - 1);
                float z = Bez(0f, Rr * 0.35f, Rr * 0.9f, Rr, u);
                float y = Bez(A * 0.98f, A * 1.18f, A * 0.95f, Mathf.Max(0.05f, R.HAt(x, Rr)), u);
                lv.Add(P(x, y, z)); luv.Add(new Vector2(x * 0.1f, u));
            }
        }
        if (first)
        {
            for (int i = 0; i < NX - 1; i++) for (int k = 0; k < NU - 1; k++)
            {
                int a = i * NU + k, b = a + 1, c = a + NU, d = c + 1;
                lt.Add(a); lt.Add(b); lt.Add(c); lt.Add(c); lt.Add(b); lt.Add(d);
                lt.Add(a); lt.Add(c); lt.Add(b); lt.Add(c); lt.Add(d); lt.Add(b);   // both sides: you see it from under it, in the barrel
            }
            lipMesh.SetVertices(lv); lipMesh.SetUVs(0, luv); lipMesh.SetTriangles(lt, 0);
        }
        else { lipMesh.SetVertices(lv); lipMesh.SetUVs(0, luv); }
        lipMesh.RecalculateNormals(); lipMesh.RecalculateBounds();
    }

    Vector3 SurfNormal(float x, float z)
    {
        const float e = 0.15f;
        return new Vector3(-(R.HAt(x + e, z) - R.HAt(x - e, z)) / (2 * e), 1f, (R.HAt(x, z + e) - R.HAt(x, z - e)) / (2 * e)).normalized;   // (z flipped into the scene)
    }

    float lastTh;
    void Draw(float dt)
    {
        var ph = R.phase;
        float grow = ph == S.Phase.Lineup ? 0.35f + 0.65f * Mathf.Clamp01(R.swell) : ph == S.Phase.Fade ? Mathf.Max(0.35f, R.fadeT / 1.6f) : ph == S.Phase.Results ? 0.35f : 1f;
        float op = (ph == S.Phase.Ride || ph == S.Phase.Wipe) ? R.LipOpen() : 0f;
        ShapeWave(grow);
        ShapeLip(op); lipShow.enabled = op > 0.05f;   // (the lip shows only while it's thrown)
        if (sea != null) sea.material.mainTextureOffset = new Vector2(R.t * R.W.peel * 0.5f / 12.9f, -R.t * 2.5f / 12.9f);
        Puffs(dt);
        // whitewater behind the curl, and the feathering lip
        if (ph == S.Phase.Ride || ph == S.Phase.Wipe)
        {
            float a0 = R.Ax(0);
            if (Random.value < 0.9f) PuffAt(P(-1f - Random.value * 8f, a0 * 0.7f + Random.value * 0.8f, R.W.F * (0.2f + Random.value * 0.6f)), new Vector3(Random.Range(-1f, 1f), 1f + Random.value * 2f, -(1.5f + Random.value * 2f)), 0.9f + Random.value * 0.6f, 0.9f);
            if (Random.value < 0.6f) PuffAt(P(Random.value * 4f, a0 * 1.02f, 0.2f), new Vector3(Random.Range(-0.5f, 0.5f), 1.5f, 1.2f), 0.45f, 0.6f);
            if (R.Covered && Random.value < 0.7f) PuffAt(P(1.5f + Random.value, a0 * 0.55f + Random.value * 0.6f, R.W.F * 0.4f + Random.value), new Vector3(5f + Random.value * 3f, Random.Range(-0.3f, 1.2f), -0.5f), 0.5f, 0.6f);
        }
        // the rider
        if (rider != null)
        {
            if (ph == S.Phase.Ride)
            {
                float z = R.ZOf(R.s), y = R.air != null ? R.air.y : R.RiderY();
                riderRoot.position = transform.TransformPoint(P(R.x, y, z));
                Vector3 up = R.air != null ? Vector3.up : SurfNormal(R.x, z);
                Vector3 fw = new Vector3(Mathf.Cos(R.th), 0f, Mathf.Sin(R.th));   // (up the face is toward the sea: +Z here)
                fw = (fw - up * Vector3.Dot(fw, up)).normalized;
                riderRoot.rotation = Quaternion.Slerp(riderRoot.rotation, transform.rotation * Quaternion.LookRotation(fw, up), Mathf.Min(1f, dt * 10f));
                float spin = R.air != null ? R.air.spin * Mathf.Rad2Deg : 0f;
                float lean = R.air != null ? 0f : Mathf.Clamp(Mathf.DeltaAngle(lastTh * Mathf.Rad2Deg, R.th * Mathf.Rad2Deg) / Mathf.Max(dt, 1e-3f) * 0.08f, -28f, 28f);
                tilt.localRotation = Quaternion.Euler(0f, spin, -lean);
                rider.pose = LuminarRig.Pose.Surf; rider.surfCrouch = R.stall || R.tube > 0 ? 1f : R.air != null && R.air.grab > 0 ? 0.8f : 0.15f;
                rider.transform.localPosition = new Vector3(0f, 0.06f, 0f); rider.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            }
            else if (ph == S.Phase.Wipe)
            {
                riderRoot.position = transform.TransformPoint(P(R.fallX, Mathf.Max(R.HAt(R.fallX, R.fallZ) - 0.4f, R.fallY), R.fallZ));
                tilt.localRotation *= Quaternion.Euler(dt * 170f, 0f, dt * 340f);
            }
            else
            {   // lying on the board, paddling in ahead of the swell (pushing up to stand as the pop comes)
                float z = R.W.F * 0.6f, x = 6f;
                riderRoot.position = transform.TransformPoint(P(x, R.HAt(x, z) + 0.02f, z));
                riderRoot.rotation = transform.rotation * Quaternion.LookRotation(Vector3.back, Vector3.up);   // nose to the shore
                if (ph == S.Phase.Pop)
                {
                    float k = Mathf.Clamp01(R.popT / 0.6f);
                    tilt.localRotation = Quaternion.identity; rider.pose = k < 0.5f ? LuminarRig.Pose.Paddle : LuminarRig.Pose.Surf; rider.surfCrouch = 1f;
                    rider.transform.localRotation = Quaternion.Slerp(Quaternion.Euler(90f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f), k);
                    rider.transform.localPosition = new Vector3(0f, 0.14f - 0.08f * k, -0.35f * (1f - k));
                }
                else
                {
                    tilt.localRotation = Quaternion.identity; rider.pose = LuminarRig.Pose.Paddle;
                    rider.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); rider.transform.localPosition = new Vector3(0f, 0.14f, -0.35f);
                }
            }
        }
        lastTh = R.th;
        Camera(dt);
    }

    void Camera(float dt)
    {
        var cam = UnityEngine.Camera.main; if (cam == null) return;
        float k = Mathf.Min(1f, dt * 3.5f); Vector3 p, l; var ph = R.phase;
        if (ph == S.Phase.Lineup || ph == S.Phase.Pop || ph == S.Phase.Results || ph == S.Phase.Fade)
        {
            float sw = ph == S.Phase.Results ? 0.5f : Mathf.Clamp01(R.swell);
            p = P(-3f, 2.6f + sw * 1.2f, R.W.F + 12f); l = P(4f, 1.2f + sw * 1.5f, 0f);
        }
        else
        {
            float rx = ph == S.Phase.Wipe ? R.fallX : R.x, rz = R.ZOf(R.s), ry = R.HAt(rx, rz);
            p = P(rx - 7.5f, ry * 0.55f + 2.6f, R.W.F + 8.5f); l = P(rx + 4.5f, ry * 0.6f + 0.8f, rz - 1.5f);
            // in the barrel the camera swings round to the mouth and looks back up the tube at you
            camT = Mathf.Clamp01(camT + (R.tube > 0 && ph == S.Phase.Ride ? dt * 2.6f : -dt * 1.4f)); float e = camT * camT * (3 - 2 * camT);
            if (e > 0)
            {
                float cx = Mathf.Min(rx + 4.4f, 2f), Rr = R.LipR(cx) * Mathf.Max(0.5f, R.LipOpen()), zc = Rr * 0.55f, cy = (R.Ax(Mathf.Max(0, cx)) + R.HAt(cx, zc)) * 0.5f + 0.1f;
                p = Vector3.Lerp(p, P(cx, cy, zc), e); l = Vector3.Lerp(l, P(rx - 5f, ry + 0.55f, rz * 0.85f), e);
            }
        }
        p = transform.TransformPoint(p); l = transform.TransformPoint(l);
        if (!camInit) { camP = p; camL = l; camInit = true; }
        camP = Vector3.Lerp(camP, p, k); camL = Vector3.Lerp(camL, l, k);
        cam.transform.position = camP; cam.transform.rotation = Quaternion.LookRotation(camL - camP);
    }

    // ---------- the screen ----------
    static Texture2D whiteTex; GUIStyle big, label, small;
    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, whiteTex); GUI.color = o; }
    void OnGUI()
    {
        if (R == null || R.W == null) return;
        if (whiteTex == null) { whiteTex = new Texture2D(1, 1); whiteTex.SetPixel(0, 0, Color.white); whiteTex.Apply(); }
        if (big == null)
        {
            big = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };
            label = new GUIStyle(GUI.skin.label) { fontSize = 24, wordWrap = true, richText = true }; label.normal.textColor = new Color(0.96f, 0.97f, 1f);
            small = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true, richText = true, alignment = TextAnchor.MiddleCenter }; small.normal.textColor = new Color(0.85f, 0.90f, 0.96f);
        }
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));
        var ph = R.phase; int P_ = R.Pending, wave = Mathf.Min(S.Waves, R.wavesRidden + (ph == S.Phase.Results ? 0 : 1));
        // the bar along the top
        Fill(new Rect(560, 20, 800, ph == S.Phase.Ride ? 92 : 64), new Color(0.03f, 0.08f, 0.14f, 0.72f));
        string top = $"<b>{R.score}</b> GRACE   ·   WAVE {wave}/{S.Waves}" + (P_ > 0 ? $"   ·   <color=#fff2c8><b>+{P_}{(R.combo.Count > 1 ? " ×" + R.Mult : "")}</b></color>" : "") + (R.tube > 0 ? $"   ·   <color=#8ef0ff><b>BARREL {R.tube:0.0}s</b></color>" : "");
        GUI.Label(new Rect(580, 28, 760, 40), top, label);
        if (ph == S.Phase.Ride)
        {
            float f = Mathf.Clamp01(R.v / 17f); Fill(new Rect(580, 78, 760, 14), new Color(1, 1, 1, 0.12f));
            Fill(new Rect(580, 78, 760 * f, 14), R.v > 11f ? new Color(0.56f, 0.94f, 1f) : R.v > 6f ? new Color(0.37f, 0.83f, 0.42f) : new Color(0.88f, 0.63f, 0.25f));
        }
        // the tip and its meters
        string tip = "";
        if (ph == S.Phase.Lineup)
        {
            tip = "<b>PADDLE!</b>  tap RIDE (Space / Ⓐ) to fill the meter past the line before the swell stands" + (R.swell < 0.25f ? "   ·   STALL (Shift / Ⓑ) now ends the set" : "");
            Rect m = new Rect(810, 930, 300, 16); Fill(m, new Color(1, 1, 1, 0.15f));
            Fill(new Rect(m.x, m.y, m.width * R.paddle, m.height), R.paddle >= 0.5f ? new Color(0.37f, 0.83f, 0.42f) : new Color(0.95f, 0.76f, 0.31f)); Fill(new Rect(m.x + m.width * 0.5f - 1, m.y - 4, 3, m.height + 8), Color.white);
        }
        else if (ph == S.Phase.Pop)
        {
            tip = "<b>POP UP</b>  — tap RIDE as the marker reaches the bright green";
            Rect m = new Rect(760, 926, 400, 22); float r = Mathf.Max(0f, R.popRing);
            Fill(m, new Color(1, 1, 1, 0.12f)); Fill(new Rect(m.x, m.y, m.width * 0.42f, m.height), new Color(0.18f, 0.48f, 0.23f)); Fill(new Rect(m.x + m.width * 0.08f, m.y, m.width * 0.2f, m.height), new Color(0.75f, 0.96f, 0.77f));
            Fill(new Rect(m.x + m.width * r - 3, m.y - 5, 6, m.height + 10), new Color(0.95f, 0.76f, 0.31f));
        }
        else if (ph == S.Phase.Ride) tip = R.air != null ? "RIDE: spin 180°   ·   hold STALL: grab   ·   land facing down the line"
            : R.tube > 0 ? "<color=#8ef0ff><b>COVERED</b></color> — stay low on the face, keep your line, get out the end"
            : "stick: point the board   ·   drop for speed, climb to the lip, snap back   ·   hold STALL to slow into the barrel";
        if (tip != "") GUI.Label(new Rect(360, 960, 1200, 70), tip, small);
        // the calls
        if (Time.unscaledTime < callUntil && !string.IsNullOrEmpty(call))
        {
            var o = big.normal.textColor; big.normal.textColor = new Color(0, 0, 0, 0.6f); GUI.Label(new Rect(263, 263, 1400, 80), call, big);
            big.normal.textColor = callCol; GUI.Label(new Rect(260, 260, 1400, 80), call, big); big.normal.textColor = o;
        }
        if (ph == S.Phase.Results && R.tier != null)
        {
            var t = R.tier; ColorUtility.TryParseHtmlString(t.col, out Color tc);
            Fill(new Rect(560, 360, 800, 330), new Color(0.03f, 0.08f, 0.14f, 0.9f)); Fill(new Rect(560, 360, 800, 4), tc);
            var o = big.normal.textColor; big.normal.textColor = tc; GUI.Label(new Rect(580, 380, 760, 70), t.name, big); big.normal.textColor = o;
            GUI.Label(new Rect(600, 460, 720, 40), $"<i>{t.line}</i>", small);
            GUI.Label(new Rect(600, 510, 720, 120), $"{R.score} grace   ·   best trick {R.bestTrick}   ·   barrels made {R.barrelsMade}\n+{t.gold} gold   ·   +{t.xp} XP{(t.sp > 0 && spGiven ? "   ·   +1 skill point" : "")}{(newBest ? "\n<color=#8ef0ff>A new best!</color>" : $"\nYour best: {best}")}", small);
            if (R.resT > 1f) GUI.Label(new Rect(600, 640, 720, 40), "tap RIDE or STALL to come ashore", small);
        }
        GUI.matrix = keep;
    }
}

// Surfer Zeb on Saltmere's Long Pier: he sends you out to the Point (the scene SaltmerePoint), and you come back to him.
public sealed class LuminarSurfer : MonoBehaviour, ILuminarTalk
{
    public string who = "Surfer Zeb", scene = "SaltmerePoint", arriveAt = "Saltmere Point (arrival)";
    public void Talk(LuminarInteractor actor)
    {
        int best = 0; foreach (var f in LuminarStory.Flags) if (f.StartsWith("surf:best:") && int.TryParse(f.Substring(10), out int b) && b > best) best = b;
        string[] say = best > 0
            ? new[] { $"Your best set's {best} grace. The sea's still running. Out again?" }
            : new[] { "Paddle out past the shallows by the pier and wait for the set. The third wave's always the best.",
                      "Paddle hard to catch it, pop up as the ring closes, then carve: down the face for speed, up to the lip, back again. Mix your turns, the judges on the pier hate the same move twice.",
                      "And if she's hollow, hold back and let her throw over you. That's the Narrow Way. Few make it out." };
        actor.Say(who, say, () =>
            actor.Ask("Paddle out at Saltmere Point?", new[] { "Paddle out!", "Not now" }, pick =>
            {
                if (pick != 0) return;
                if (LuminarGame.Current != null) LuminarGame.Current.Travel(scene, arriveAt); else UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
            }));
    }
}
