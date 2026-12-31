using System.Collections.Generic;
using UnityEngine;

// The Lumin, held on the sanctum's wall, and set free (the 2D game's generals_set_free, Dec 2026; Zak, Dec 31: "the camera looks over as the chains break and the body crumples to the floor then a flash of
// light glows over the body and it comes to life"). Put on the encounter's chainedGeneral: its child with a LuminarRig is the body; every other renderer under it is what holds him.
// While held he's grey and hangs: by the wrists from two chains, his head down, turning a little, where the scene gives the chains' places (anchors: Hearthvale so far); else as the scene hung him.
// When the guardian falls (LuminarChapelEncounter.Defeated calls Begin) it's played as a scene, the view leaving the knight (LuminarWatch.Film): the guardian's end; one chain goes, and he swings by the other;
// that goes, and he drops, strikes his knees and folds onto his side, and lies there; the light comes down, brightens to a flash, and the colour comes back; he gets a knee under him, lifts his head, and
// stands; and the freed one takes his place. E, the strike or Escape cuts it short.
[DefaultExecutionOrder(45)]   // after the rig (his is off), before the body you see (LuminarBody)
public sealed class LuminarGeneralFall : MonoBehaviour
{
    public Light glow;                         // the light that comes down on him (made here if not given)
    public float floorY = float.NaN;           // where he lands (found by a ray down if not given)
    public Transform[] anchors;                // the two rings in the wall his chains hang from
    public Material iron, vellum;              // the chains, and what's wound about him
    public Renderer window;                    // what brightens behind him when the light comes
    public System.Action onLight;
    const float ONE = 0.95f, TWO = 2.15f, LIGHT = 5.1f, FLASH = 6.1f, KNEEL = 7.2f, LOOK = 8.5f, STAND = 9.2f, STOOD = 10.3f, END = 11.6f;

    Transform body; LuminarRig rig; Renderer[] bodyR = new Renderer[0]; Renderer[] ties = new Renderer[0]; Vector3[] tieScale; Vector3 land; Quaternion facing = Quaternion.identity, hungAt; Vector3 hungFrom;
    MaterialPropertyBlock grey, pane; static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");
    GameObject freed; float t = -99f, lead; bool[] gone; bool begun, over; Transform[] J; float hipsHigh; Vector3 hipsIn; float swing, seed;

    // ---------- how he's bent, joint by joint ----------
    enum Q9 { Spine, Chest, Head, ArmL, ForeL, ArmR, ForeR, ThighL, ShinL, FootL, ThighR, ShinR, FootR, N }
    sealed class Key { public readonly Vector3[] a = new Vector3[(int)Q9.N]; public Vector3 tilt, off; public float high = 1f; public Key Put(Q9 j, float x, float y = 0f, float z = 0f) { a[(int)j] = new Vector3(x, y, z); return this; } }   // tilt: all of him, leaning; high: his hips over the floor (1: as he stands); off: to his right, and forward
    static readonly Key Hang = new Key().Put(Q9.Spine, 5).Put(Q9.Chest, 4).Put(Q9.Head, 36, 8, 7).Put(Q9.ArmL, -10, 0, -146).Put(Q9.ForeL, 0, 0, -8).Put(Q9.ArmR, -10, 0, 146).Put(Q9.ForeR, 0, 0, 8).Put(Q9.ThighL, -6, 0, -3).Put(Q9.ShinL, 13).Put(Q9.FootL, 38).Put(Q9.ThighR, 3, 0, 3).Put(Q9.ShinR, 18).Put(Q9.FootR, 42);
    static readonly Key ByOne = new Key().Put(Q9.Spine, 8, 0, 6).Put(Q9.Chest, 6, 0, 6).Put(Q9.Head, 40, -10, -14).Put(Q9.ArmL, 8, 0, -12).Put(Q9.ForeL, -14).Put(Q9.ArmR, -6, 0, 164).Put(Q9.ForeR, 0, 0, 6).Put(Q9.ThighL, -10, 0, -4).Put(Q9.ShinL, 20).Put(Q9.FootL, 38).Put(Q9.ThighR, 6, 0, 3).Put(Q9.ShinR, 12).Put(Q9.FootR, 42);
    static readonly Key Drop = new Key().Put(Q9.Spine, 12).Put(Q9.Chest, 8).Put(Q9.Head, 22).Put(Q9.ArmL, -40, 0, -88).Put(Q9.ForeL, -30).Put(Q9.ArmR, -30, 0, 118).Put(Q9.ForeR, -25).Put(Q9.ThighL, -28, 0, -4).Put(Q9.ShinL, 46).Put(Q9.FootL, 24).Put(Q9.ThighR, -12, 0, 4).Put(Q9.ShinR, 34).Put(Q9.FootR, 28);
    static readonly Key Knees = new Key { high = 0.56f, tilt = new Vector3(6, 0, 0) }.Put(Q9.Spine, 24).Put(Q9.Chest, 14).Put(Q9.Head, 42).Put(Q9.ArmL, -18, 0, -16).Put(Q9.ForeL, -22).Put(Q9.ArmR, -14, 0, 14).Put(Q9.ForeR, -18).Put(Q9.ThighL, -14, 0, -7).Put(Q9.ShinL, 102).Put(Q9.FootL, 46).Put(Q9.ThighR, -8, 0, 7).Put(Q9.ShinR, 97).Put(Q9.FootR, 46);
    static readonly Key Lies = new Key { high = 0.25f, tilt = new Vector3(0, -14, -84), off = new Vector3(0.30f, 0, 0.06f) }.Put(Q9.Spine, 14, -10, 3).Put(Q9.Chest, 10, -12, 3).Put(Q9.Head, 20, 6, -12).Put(Q9.ArmL, -58, 0, 14).Put(Q9.ForeL, -34).Put(Q9.ArmR, -104, 0, 8).Put(Q9.ForeR, -16).Put(Q9.ThighL, -52, 0, 6).Put(Q9.ShinL, 66).Put(Q9.FootL, 24).Put(Q9.ThighR, -20, 0, 2).Put(Q9.ShinR, 42).Put(Q9.FootR, 30);
    static readonly Key OneKnee = new Key { high = 0.56f, tilt = new Vector3(4, 0, 0) }.Put(Q9.Spine, 22).Put(Q9.Chest, 12).Put(Q9.Head, 34).Put(Q9.ArmL, -52, 0, -4).Put(Q9.ForeL, -42).Put(Q9.ArmR, -26, 0, 16).Put(Q9.ForeR, -12).Put(Q9.ThighL, -90, 0, -5).Put(Q9.ShinL, 86).Put(Q9.FootL, 0).Put(Q9.ThighR, 4, 0, 5).Put(Q9.ShinR, 88).Put(Q9.FootR, 40);
    static readonly Key LooksUp = new Key { high = 0.57f }.Put(Q9.Spine, 6).Put(Q9.Chest, 2).Put(Q9.Head, -16).Put(Q9.ArmL, -50, 0, -4).Put(Q9.ForeL, -44).Put(Q9.ArmR, -8, 0, 12).Put(Q9.ForeR, -14).Put(Q9.ThighL, -88, 0, -5).Put(Q9.ShinL, 88).Put(Q9.FootL, 0).Put(Q9.ThighR, 6, 0, 5).Put(Q9.ShinR, 86).Put(Q9.FootR, 40);
    static readonly Key Stands = new Key().Put(Q9.Spine, -3).Put(Q9.Chest, -3).Put(Q9.Head, -6).Put(Q9.ArmL, 2, 0, -13).Put(Q9.ForeL, -12).Put(Q9.ArmR, 2, 0, 13).Put(Q9.ForeR, -12).Put(Q9.ThighL, 0, 0, -3).Put(Q9.ThighR, 0, 0, 3);
    static float Ss(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

    void Pose(Key p, Key q, float u, float limp = 0f)
    {
        for (int i = 0; i < J.Length; i++) { if (J[i] == null) continue; Quaternion a = Quaternion.Slerp(Quaternion.Euler(p.a[i]), Quaternion.Euler(q.a[i]), u); if (limp > 0f && i >= (int)Q9.Head) a = a * Quaternion.Euler(Mathf.Sin(t * 5.1f + i * 1.7f) * limp, 0f, Mathf.Cos(t * 4.3f + i) * limp * 0.5f); J[i].localRotation = a; }
        Quaternion tilt = Quaternion.Slerp(Quaternion.Euler(p.tilt), Quaternion.Euler(q.tilt), u); body.rotation = facing * tilt; float high = Mathf.Lerp(p.high, q.high, u) * hipsHigh; Vector3 off = Vector3.Lerp(p.off, q.off, u); body.position = land + facing * new Vector3(off.x, 0f, off.z) + Vector3.up * high - body.rotation * hipsIn;
    }

    void Awake()
    {
        rig = GetComponentInChildren<LuminarRig>(true); body = rig != null ? rig.transform : null; if (body != null) bodyR = body.GetComponentsInChildren<Renderer>(true); var all = GetComponentsInChildren<Renderer>(true); ties = System.Array.FindAll(all, r => body == null || !r.transform.IsChildOf(body));
        tieScale = new Vector3[ties.Length]; for (int i = 0; i < ties.Length; i++) tieScale[i] = ties[i].transform.localScale; gone = new bool[ties.Length]; grey = new MaterialPropertyBlock(); pane = new MaterialPropertyBlock(); seed = Random.value * 9f; if (body == null) return;
        J = new[] { rig.spine, rig.chest, rig.head, rig.armL, rig.foreL, rig.armR, rig.foreR, rig.thighL, rig.shinL, rig.footL, rig.thighR, rig.shinR, rig.footR }; hungAt = body.rotation; hungFrom = body.position; hipsIn = Quaternion.Inverse(body.rotation) * (rig.hips.position - body.position); hipsHigh = hipsIn.y;
        Vector3 fwd = body.forward; fwd.y = 0f; fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.back; facing = Quaternion.LookRotation(fwd); land = hungFrom + fwd * (anchors != null && anchors.Length == 2 ? 0.55f : 2.4f);
        if (float.IsNaN(floorY)) { floorY = hungFrom.y - 4f; foreach (var hit in Physics.RaycastAll(new Vector3(land.x, hungFrom.y + 0.5f, land.z), Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore)) if (!hit.collider.transform.IsChildOf(transform) && (floorY == hungFrom.y - 4f || hit.point.y > floorY)) floorY = hit.point.y; } land.y = floorY;
        // his own movements are off: he's posed here, and the body you see follows the joints (LuminarBody: as it does for a rider)
        rig.enabled = false; rig.pose = LuminarRig.Pose.Ride; var folk = body.GetComponentInChildren<LuminarFolk>(true); if (folk != null) { folk.enabled = false; var an = folk.GetComponent<Animation>(); if (an != null) an.enabled = false; } foreach (var c in body.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        Grey(1f); if (anchors != null && anchors.Length == 2 && anchors[0] != null && anchors[1] != null) { Bind(); Held(0f); }
    }

    // lifeless: the colour drained out of him (a, 1 grey to 0 himself)
    void Grey(float a, float shine = 0f)
    {
        foreach (var r in bodyR)
        {
            if (r == null) continue; if (a <= 0.001f && shine <= 0.001f) { r.SetPropertyBlock(null); continue; } var m = r.sharedMaterial; Color c = m != null && m.HasProperty(BaseColor) ? m.GetColor(BaseColor) : Color.white; float g = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            Color to = Color.Lerp(c, new Color(g * 0.50f, g * 0.55f, g * 0.66f), a); to = new Color(to.r * (1f + shine), to.g * (1f + shine * 0.94f), to.b * (1f + shine * 0.78f), c.a); grey.Clear(); grey.SetColor(BaseColor, to); r.SetPropertyBlock(grey);
        }
    }

    // ---------- his chains ----------
    sealed class Link { public Transform t; public int side, i; public bool loose, wall; public Vector3 v, w; public float age; }
    readonly List<Link> links = new List<Link>(); const int Many = 15; readonly bool[] cut = new bool[2]; readonly float[] cutAt = new float[2]; readonly int[] ringOf = new int[2]; readonly List<Transform> bands = new List<Transform>(); static Mesh linkMesh, bandMesh;
    static Mesh Ring(string n, float rx, float ry, float thick, float wide, int N)   // an oval loop, its section thick by wide (a link's is round enough; a band's is broad and thin). It lies in x and y
    {
        var v = new List<Vector3>(); var nn = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>(); for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2f / N; Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), c = new Vector3(o.x * rx, o.y * ry, 0f); for (int k = 0; k <= 6; k++) { float b = k * Mathf.PI * 2f / 6f; Vector3 d = o * (Mathf.Cos(b) * thick) + Vector3.forward * (Mathf.Sin(b) * wide); v.Add(c + d); nn.Add((o * (Mathf.Cos(b) / thick) + Vector3.forward * (Mathf.Sin(b) / wide)).normalized); uv.Add(new Vector2(i / (float)N * 3f, k / 6f)); } }
        for (int i = 0; i < N; i++) for (int k = 0; k < 6; k++) { int q = i * 7 + k; tr.AddRange(new[] { q, q + 1, q + 7, q + 1, q + 8, q + 7 }); } var m = new Mesh { name = n }; m.SetVertices(v); m.SetNormals(nn); m.uv = uv.ToArray(); m.triangles = tr.ToArray(); m.RecalculateBounds(); return m;
    }
    Transform Made(string n, Mesh m, Material mat, Transform on) { var g = new GameObject(n); g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; return g.transform; }
    void Bind()
    {
        if (linkMesh == null) linkMesh = Ring("Chain link", 0.032f, 0.058f, 0.0115f, 0.0115f, 12); if (bandMesh == null) bandMesh = Ring("Scroll-strap", 1f, 1f, 0.03f, 0.16f, 22);
        for (int s = 0; s < 2; s++) for (int i = 0; i < Many; i++) links.Add(new Link { t = Made("Chain", linkMesh, iron, transform), side = s, i = i });
        // the scroll-straps of his own books, wound about him; and one round each wrist
        Transform Bone(string n, Transform or) { var b = body.GetComponent<LuminarBody>(); if (b != null && b.bones != null) foreach (var x in b.bones) if (x != null && x.name == n) return x; return or; }
        void Band(string bone, Transform or, Vector3 at, float rx, float rz, float wide, Vector3 turn) { var b = Made("Scroll-strap", bandMesh, vellum, transform); b.rotation = body.rotation * Quaternion.Euler(90f + turn.x, turn.y, turn.z); b.position = body.position + body.rotation * at; b.localScale = new Vector3(rx, rz, wide); b.SetParent(Bone(bone, or), true); bands.Add(b); }
        foreach (var j in J) if (j != null) j.localRotation = Quaternion.identity; var bod = body.GetComponent<LuminarBody>(); if (bod != null) bod.Now(); float k9 = hipsHigh / 0.95f;
        Band("spine_03", rig.chest, new Vector3(0, 1.31f, -0.01f) * k9, 0.205f, 0.158f, 0.27f, new Vector3(13, 9, 0)); Band("spine_03", rig.chest, new Vector3(0, 1.21f, 0f) * k9, 0.195f, 0.150f, 0.27f, new Vector3(-15, -10, 0)); Band("spine_01", rig.spine, new Vector3(0, 1.07f, 0f) * k9, 0.172f, 0.138f, 0.25f, new Vector3(10, 12, 0)); Band("pelvis", rig.hips, new Vector3(0, 0.90f, 0f) * k9, 0.190f, 0.150f, 0.25f, new Vector3(-9, -8, 0));
        foreach (bool r in new[] { true, false }) { var h = r ? rig.handR : rig.handL; if (h != null) Band(r ? "lowerarm_r" : "lowerarm_l", r ? rig.foreR : rig.foreL, Quaternion.Inverse(body.rotation) * (h.position - body.position) + Vector3.up * 0.045f, 0.055f, 0.055f, 0.24f, Vector3.zero); }
    }
    // hung by both wrists (one = 0), or swinging by his right (1): what holds him stays where it is and the rest of him hangs from it
    void Held(float one)
    {
        float s = Mathf.Sin(t * 0.9f + seed) * 1.6f + swing; Pose(Hang, ByOne, one, 1.2f); Vector3 l = rig.handL.position, r = rig.handR.position, W = (hold[0] + hold[1]) / 2f; if (!held9) { held9 = true; Vector3 up = hungFrom + facing * Vector3.up * 0f; Vector3 move = up + Vector3.up * (hipsHigh) - (body.position + body.rotation * hipsIn); hold[0] = l + move; hold[1] = r + move; ringOf[0] = (anchors[0].position - hold[0]).sqrMagnitude < (anchors[1].position - hold[0]).sqrMagnitude ? 0 : 1; ringOf[1] = 1 - ringOf[0]; W = (hold[0] + hold[1]) / 2f; }
        body.rotation = facing * Quaternion.Euler(Mathf.Sin(t * 0.7f + seed) * 1.2f, Mathf.Sin(t * 0.5f) * 2.5f * (1f + one * 4f), s + one * 11f); Vector3 pin = Vector3.Lerp((rig.handL.position + rig.handR.position) / 2f, rig.handR.position, one), at = Vector3.Lerp(W, hold[1] + (anchors[ringOf[1]].position - hold[1]) * 0.05f + Vector3.down * 0.22f + (W - hold[1]) * -0.10f, one); body.position += at - pin;
    }
    readonly Vector3[] hold = new Vector3[2]; bool held9;
    void Chains(float dt)
    {
        foreach (var k in links)
        {
            if (k.t == null) continue; Vector3 ring = anchors[ringOf[k.side]].position, wrist = (k.side == 0 ? rig.handL : rig.handR).position; float u = (k.i + 0.5f) / Many;
            if (!cut[k.side]) { Vector3 d = wrist - ring; k.t.SetPositionAndRotation(ring + d * u + Vector3.down * (0.05f * Mathf.Sin(u * Mathf.PI)), Quaternion.FromToRotation(Vector3.up, d) * Quaternion.Euler(0, k.i % 2 * 90f, 0)); continue; }
            float at = t - cutAt[k.side];
            if (k.i < Many * 0.55f)   // what's left on the wall swings down and hangs
            { float a = Mathf.Exp(-at * 1.5f) * Mathf.Cos(at * 5.2f); Vector3 was = (hold[k.side] - ring).normalized, d = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.down, was), Mathf.Abs(a)) * Vector3.down; if (a < 0f) { d.x = -d.x * 0.6f; } k.t.SetPositionAndRotation(ring + d * ((k.i + 0.5f) * 0.098f), Quaternion.FromToRotation(Vector3.up, d) * Quaternion.Euler(0, k.i % 2 * 90f, 0)); continue; }
            if (!k.loose) { k.loose = true; k.v = Random.insideUnitSphere * 1.6f + Vector3.up * 1.1f + facing * Vector3.forward * 0.9f; k.w = Random.insideUnitSphere * 700f; }
            k.age += dt; if (k.age > 9f) continue; k.v += Vector3.down * 9.8f * dt; Vector3 p = k.t.position + k.v * dt; if (p.y < floorY + 0.03f) { p.y = floorY + 0.03f; k.v = new Vector3(k.v.x * 0.4f, -k.v.y * 0.3f, k.v.z * 0.4f); k.w *= 0.3f; } k.t.position = p; if (k.v.sqrMagnitude > 0.05f) k.t.Rotate(k.w * dt, Space.World);
        }
    }
    void Cut(int side) { if (cut[side]) return; cut[side] = true; cutAt[side] = t; LuminarHuntSound.Play("clang", 0.7f); LuminarHuntSound.Play("lock", 0.6f); Vector3 at = Vector3.Lerp(anchors[ringOf[side]].position, hold[side], 0.55f); LuminarFx.Splinter(at, 0xffe0a0); LuminarFx.Splinter(at, 0x8a8a92); }

    // ---------- the scene ----------
    LuminarGuardianBody guardian; Transform foe;
    public void Begin(GameObject freedGeneral, LuminarGuardianBody dying = null)
    {
        if (begun) return; begun = true; freed = freedGeneral; guardian = dying; foe = dying != null ? dying.transform : null; if (freed != null) { var other = System.Array.Find(freed.GetComponentsInChildren<LuminarRig>(true), q => q != null); if (other != null && anchors != null && anchors.Length == 2) { land = other.transform.position; land.y = floorY; facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(other.transform.forward, Vector3.up)); } freed.SetActive(false); }
        gameObject.SetActive(true); lead = foe != null ? 3.1f : 0.5f; t = -lead; foeAt = foe != null ? foe.position : land; var k = LuminarKnight.Main; eyeFrom = k != null ? k.transform.position : land + facing * Vector3.forward * 5f; if (body == null) { Done(); return; } LuminarWatch.Film(lead + END, View, Done);
    }
    Vector3 foeAt, eyeFrom, seen; bool seenYet;
    // where it's seen from, and what's looked at, at each moment of it
    void View(float at, out Vector3 eye, out Vector3 look, out bool fresh)
    {
        Vector3 f = facing * Vector3.forward, r = facing * Vector3.right; fresh = false;
        if (at < lead) { Vector3 d = eyeFrom - foeAt; d.y = 0f; d = d.sqrMagnitude > 0.2f ? d.normalized : f; d = Quaternion.Euler(0, 24f + at * 7f, 0) * d; look = foeAt + Vector3.up * Mathf.Lerp(1.4f, 1.9f, at / lead); eye = Clear(look, foeAt + d * Mathf.Lerp(5.6f, 4.5f, Ss(0f, lead, at)) + Vector3.up * 1.5f); return; }
        float u = at - lead; Vector3 hips = rig != null && rig.chest != null ? rig.chest.position : land + Vector3.up; if (!seenYet) { seenYet = true; seen = hips; fresh = true; } seen = Vector3.Lerp(seen, hips, 1f - Mathf.Exp(-6f * Time.deltaTime));
        Vector3 A = land + f * (5.4f - 0.35f * u) + r * 1.9f + Vector3.up * 1.6f, B = land + f * 3.1f + r * 1.7f + Vector3.up * 0.85f, C = land + f * 3.0f + r * 0.9f + Vector3.up * 0.95f, D = land + f * 3.3f - r * 0.7f + Vector3.up * 0.8f;
        eye = Vector3.Lerp(A, B, Ss(TWO + 0.1f, TWO + 1.9f, u)); eye = Vector3.Lerp(eye, C, Ss(LIGHT + 0.6f, KNEEL + 1f, u)); eye = Vector3.Lerp(eye, D, Ss(STAND - 0.2f, STOOD + 0.8f, u)); look = seen + Vector3.up * Mathf.Lerp(0.1f, 0.0f, Ss(TWO, TWO + 1f, u)); eye = Clear(look, eye);
    }
    static Vector3 Clear(Vector3 look, Vector3 eye) { var k = LuminarKnight.Main; Vector3 d = eye - look; float L = d.magnitude; if (k == null || k.orbit == null || L < 0.1f) return eye; return Physics.SphereCast(look, 0.2f, d / L, out var h, L, k.orbit.walls, QueryTriggerInteraction.Ignore) ? look + d / L * Mathf.Max(0.8f, h.distance - 0.1f) : eye; }

    void Done()
    {
        if (over) return; over = true; LuminarWatch.White = 0f; if (!lit) Lit(); if (freed != null) freed.SetActive(true); foreach (var k in links) if (k.t != null && !k.loose && !cut[k.side]) k.t.gameObject.SetActive(false); if (window != null) Pane(1f);
        // (what's left of the chains stays on the wall and on the floor; he and all that was wound about him is the other's now)
        if (links.Count > 0) { if (body != null) body.gameObject.SetActive(false); if (glow != null) glow.enabled = false; if (beam != null) beam.gameObject.SetActive(false); foreach (var m in motes) if (m.r != null) m.r.gameObject.SetActive(false); enabled = false; } else gameObject.SetActive(false);
    }
    bool lit; void Lit() { lit = true; onLight?.Invoke(); }
    void Pane(float u) { if (window == null) return; pane.Clear(); Color c = Color.Lerp(new Color(0.21f, 0.18f, 0.40f), new Color(1f, 0.80f, 0.46f), u); pane.SetColor(BaseColor, c); pane.SetColor(Emission, c * Mathf.Lerp(0.55f, 1.25f, u)); window.SetPropertyBlock(pane); }

    // ---------- the light ----------
    Transform beam; Renderer beamR; MaterialPropertyBlock beamTint; sealed class Mote { public SpriteRenderer r; public float a, s, at, rad; } readonly List<Mote> motes = new List<Mote>(); SpriteRenderer burst;
    void Light9()
    {
        if (glow == null) { glow = new GameObject("The Light that comes down on him").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.type = LightType.Spot; glow.spotAngle = 38f; glow.range = 13f; glow.color = new Color(1f, 0.93f, 0.76f); glow.intensity = 0f; glow.transform.SetPositionAndRotation(land + Vector3.up * 7.5f, Quaternion.Euler(90, 0, 0)); }
        if (beam == null)
        {
            const int N = 24; var v = new List<Vector3>(); var c = new List<Color32>(); var tr = new List<int>(); for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2f / N; Vector3 o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v.Add(o * 1.05f); v.Add(o * 0.42f + Vector3.up * 8f); c.Add(new Color32(255, 236, 190, 150)); c.Add(new Color32(255, 240, 205, 0)); if (i < N) { int q = i * 2; tr.AddRange(new[] { q, q + 1, q + 2, q + 1, q + 3, q + 2 }); } }
            var m = new Mesh { name = "Beam", vertices = v.ToArray(), colors32 = c.ToArray(), triangles = tr.ToArray(), uv = new Vector2[v.Count] }; m.RecalculateBounds(); beam = Made("Beam", m, new Material(Shader.Find("Sprites/Default")), transform); beam.position = land + Vector3.up * 0.02f; beamR = beam.GetComponent<Renderer>(); beamR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; beamTint = new MaterialPropertyBlock();
            SpriteRenderer Puff(float s, Color k) { var g = new GameObject("Mote"); g.transform.SetParent(transform, false); g.transform.localScale = Vector3.one * s; var r = g.AddComponent<SpriteRenderer>(); r.sprite = LuminarHuntArt.Puff; r.color = k; return r; }
            for (int i = 0; i < 30; i++) motes.Add(new Mote { r = Puff(0.07f + Random.value * 0.07f, Color.clear), a = Random.value * 6.28f, s = 0.35f + Random.value * 0.7f, at = Random.value * 3f, rad = 0.2f + Random.value * 0.8f }); burst = Puff(1f, Color.clear);
        }
    }
    void Shine(float dt)
    {
        if (t < LIGHT) return; Light9(); if (!lit && t >= FLASH) { Lit(); LuminarSounds.Play("levelUp", 0.9f); LuminarSounds.Play("say_chime", 2f); } else if (!rang) { rang = true; LuminarSounds.Play("portal", 0.8f); }
        float up = Ss(LIGHT, FLASH, t), flash = t < FLASH - 0.18f ? 0f : t < FLASH ? (t - FLASH + 0.18f) / 0.18f : Mathf.Exp(-(t - FLASH) * 1.9f), end = 1f - Ss(STOOD, END, t) * 0.75f; glow.intensity = (3f * up + 11f * flash) * end; glow.range = 13f + 6f * flash; LuminarWatch.White = flash * 0.5f;
        beamTint.Clear(); beamTint.SetColor("_Color", new Color(1f, 1f, 1f, Mathf.Clamp01(0.55f * up + 0.45f * flash) * end)); beamR.SetPropertyBlock(beamTint); beam.localScale = new Vector3(1f + flash * 0.7f, 1f, 1f + flash * 0.7f); Grey(1f - Ss(FLASH - 0.15f, FLASH + 0.9f, t), flash * 1.4f); Pane(Ss(FLASH - 0.1f, FLASH + 1.2f, t));
        var cam = Camera.main; Vector3 c = rig != null && rig.chest != null ? rig.chest.position : land; if (cam != null) burst.transform.rotation = cam.transform.rotation; burst.transform.position = c; burst.transform.localScale = Vector3.one * (1.6f + 5f * (1f - flash)); burst.color = new Color(1f, 0.94f, 0.78f, flash * 0.85f);
        foreach (var m in motes) { float k = ((t - LIGHT) * m.s + m.at) % 3f; m.r.transform.position = land + new Vector3(Mathf.Cos(m.a + t * 0.4f) * m.rad, k * 1.1f, Mathf.Sin(m.a + t * 0.4f) * m.rad); if (cam != null) m.r.transform.rotation = cam.transform.rotation; m.r.color = new Color(1f, 0.88f, 0.58f, up * end * Mathf.Sin(k / 3f * Mathf.PI) * 0.9f); }
    }
    bool rang, thud, fell;

    void LateUpdate()
    {
        if (body == null || over) return; float dt = Time.deltaTime; bool chained = links.Count > 0; if (!begun) { if (chained) { t += dt; Held(0f); Chains(dt); } return; }
        t += dt; if (t < 0f) { if (chained) { Held(0f); Chains(dt); } return; } if (!chained) Untie();
        float strain = Mathf.Clamp01(t / 0.6f) * (t < TWO ? 1f : 0f);
        if (t < TWO)
        {
            if (chained) { if (t >= ONE) Cut(0); swing = t < ONE ? Mathf.Sin(t * 46f) * 0.5f * strain : Mathf.Exp(-(t - ONE) * 1.6f) * Mathf.Sin((t - ONE) * 6.5f) * 15f; Held(Ss(ONE, ONE + 0.32f, t)); }
            else body.position = hungFrom + new Vector3(Mathf.Sin(t * 47f), 0, Mathf.Cos(t * 39f)) * 0.03f * strain;
        }
        else
        {
            if (!fell) { fell = true; if (chained) Cut(1); from = rig.hips.position; fromTurn = body.rotation; float h = Mathf.Max(0.1f, from.y - land.y - Knees.high * hipsHigh); fallFor = Mathf.Clamp(Mathf.Sqrt(2f * h / 11f), 0.25f, 1.1f); }
            float f = t - TWO; if (f < fallFor)   // down, his arms trailing
            { float u = f / fallFor; Pose(chained ? ByOne : Drop, Drop, Ss(0f, 0.6f, u)); if (u > 0.8f) Pose(Drop, Knees, Ss(0.8f, 1f, u) * 0.6f); body.rotation = Quaternion.Slerp(fromTurn, facing, Ss(0f, 0.8f, u)); Vector3 hip = Vector3.Lerp(from, land + Vector3.up * (Knees.high * hipsHigh), u); hip.y = Mathf.Lerp(from.y, land.y + Knees.high * hipsHigh, u * u); body.position = hip - body.rotation * hipsIn; }
            else
            {
                if (!thud) { thud = true; LuminarSounds.Play("knock"); LuminarHuntSound.Play("hit", 0.6f); LuminarFx.Splinter(land + Vector3.up * 0.1f, 0x9a8a78); } f -= fallFor; float g = t;
                if (g < KNEEL) { if (f < 0.42f) { float d = Mathf.Sin(Mathf.Clamp01(f / 0.42f) * Mathf.PI) * 0.05f; Pose(Drop, Knees, 0.6f + 0.4f * Ss(0f, 0.16f, f)); body.position += Vector3.down * d; } else { float u = Mathf.Clamp01((f - 0.42f) / 0.62f); u = u * u; float b = f > 1.04f ? Mathf.Exp(-(f - 1.04f) * 7f) * Mathf.Abs(Mathf.Sin((f - 1.04f) * 15f)) * 0.03f : 0f; Pose(Knees, Lies, u, 0f); body.position += Vector3.up * (b + 0.035f * Mathf.Exp(-Mathf.Pow((g - FLASH) * 3.2f, 2f))); if (g > FLASH) J[(int)Q9.Chest].localRotation *= Quaternion.Euler(-9f * Mathf.Sin(Mathf.Clamp01((g - FLASH) / 0.9f) * Mathf.PI), 0f, 0f); if (u >= 1f && !flat) { flat = true; LuminarHuntSound.Play("earth", 0.6f); } } }
                else if (g < LOOK) { float u = Ss(KNEEL, LOOK - 0.15f, g); Pose(Lies, OneKnee, u); body.position += Vector3.up * (0.09f * Mathf.Sin(u * Mathf.PI)); } else if (g < STAND) Pose(OneKnee, LooksUp, Ss(LOOK, STAND - 0.05f, g)); else Pose(LooksUp, Stands, Ss(STAND, STOOD, g));
            }
        }
        if (chained) { Chains(dt); if (t >= TWO) for (int i = 0; i < bands.Count; i++) { var b = bands[i]; if (b == null) continue; float at = TWO + 0.12f + i * 0.13f; if (t < at) continue; if (b.parent != transform) { b.SetParent(transform, true); } float k = (t - at) / 0.7f; b.localScale = new Vector3(b.localScale.x * (1f + dt * 0.7f), b.localScale.y * (1f + dt * 0.7f), b.localScale.z * (1f - dt * 1.2f)); b.position += Vector3.down * (dt * 5f * k); b.Rotate(90f * dt, 40f * dt, 0f); if (b.position.y < floorY + 0.05f || k > 0.8f) { b.gameObject.SetActive(false); bands[i] = null; } } }
        Shine(dt); if (t >= END + 0.1f) Done();   // (nothing to film it with: it plays out all the same)
    }
    Vector3 from; Quaternion fromTurn; float fallFor; bool flat;

    // the other sanctums': ice melts, roots and vines wither and snap, chains fall, half of them and then the rest
    bool Kind(Renderer r, params string[] words) { string n = r.name; foreach (var w in words) if (n.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0) return true; return false; }
    void Untie()
    {
        for (int i = 0; i < ties.Length; i++)
        {
            var r = ties[i]; if (r == null || gone[i]) continue; float at = i % 2 == 0 ? ONE : TWO, k = Mathf.Clamp01((t - at) / 0.6f); if (t < at - 0.25f) continue;
            if (Kind(r, "ice", "frost")) { r.transform.localScale = Vector3.Lerp(tieScale[i], tieScale[i] * 0.05f, Mathf.Clamp01((t - ONE) / (TWO - ONE + 0.6f))); if (t > TWO + 0.6f) { r.gameObject.SetActive(false); gone[i] = true; } }
            else if (Kind(r, "root", "vine", "net", "rope", "straw", "strap", "scroll")) { r.transform.localScale = new Vector3(tieScale[i].x * (1f - 0.6f * k), tieScale[i].y, tieScale[i].z * (1f - 0.6f * k)); if (k > 0.5f) r.transform.position += Vector3.down * 6f * Time.deltaTime * (k - 0.5f) * 2f; if (k >= 1f) { r.gameObject.SetActive(false); gone[i] = true; } }
            else { if (t >= at) { if (t - at < 0.05f) LuminarHuntSound.Play("clang", 0.35f); r.transform.position += Vector3.down * 9f * Time.deltaTime * (t - at + 0.2f); } if (t > at + 0.7f) { r.gameObject.SetActive(false); gone[i] = true; } }
        }
    }
}
