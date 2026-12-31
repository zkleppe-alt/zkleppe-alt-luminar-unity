using System;
using System.Collections.Generic;
using UnityEngine;

// One of the artist's suits (LuminarSuits), worn. On the knight it goes over the body he already has: his own joints carry it, so every move he knows
// works in it, and it can be changed or taken off whenever he likes (the story's flag suit:worn= remembers which). On anyone else (own) it brings its
// own joints, turned by their LuminarRig, in place of the body they were made with.
// The legs are a little longer than the old body's and the head a shade smaller, as the artist drew them; the hands close on what they hold; the cape,
// skirts and pelts hang on LuminarCloth, and a plume swings behind his head. Runs last, when the body and the hands have settled.
[DefaultExecutionOrder(70)]
public sealed class LuminarSuit : MonoBehaviour
{
    public string key = "";      // whose suit; for the knight, whatever he last chose
    public bool own;             // not the knight: bring the joints as well
    public bool mine;            // the player's own figure in a game (the duel, the joust...): whatever the knight wears
    const float Leg = 1.17f, Lift = 0.792f * (Leg - 1f), Head = 0.91f, Deep = 1.26f;   // Deep: his legs from front to back. The artist drew him from the front, and from the side they were no thicker than sticks
    
    static readonly int[] Ends = { 10, 11, 13, 14, 11, 12, 14, 15, 4, 5, 7, 8, 5, 6, 8, 9 };   // thighs, shins, upper arms, forearms (LuminarCloth's limbs)

    // ---------- which one the knight wears ----------
    const string Flag = "suit:worn=";
    public static string Worn
    {
        get { foreach (var f in LuminarStory.Flags) if (f.StartsWith(Flag, StringComparison.Ordinal)) { string k = f.Substring(Flag.Length); return k == "" || LuminarSuits.Known(k) ? k : "azure"; } return "azure"; }
        set { LuminarStory.Flags.RemoveWhere(f => f.StartsWith(Flag, StringComparison.Ordinal)); LuminarStory.Flags.Add(Flag + value); }
    }

    // ---------- his joints ----------
    LuminarRig rig; LuminarBody body; LuminarKnight knight; Transform[] at; readonly Dictionary<string, (Transform t, Vector3 p, Quaternion turned)> bones = new Dictionary<string, (Transform, Vector3, Quaternion)>(); bool ready;   // p: where it sat under its parent at rest; turned: from his own frame into that parent's
    LuminarSuits.Suit suit; GameObject skin; GameObject cloth; SkinnedMeshRenderer skinR; MeshRenderer clothR; Mesh clothMesh; LuminarCloth net; LuminarCloth.Piece piece; Vector3[] P, N; Material[] mats; readonly List<Renderer> old = new List<Renderer>(); string shown = null; float t; Vector3 pq, pv, pp, pu; bool swung;
    public Transform Joint(string name) { int i = Array.IndexOf(LuminarSuits.Joints, name); return at == null || i < 0 ? null : at[i]; }
    public LuminarSuits.Suit Wearing => suit;
    public Material[] Paint => mats;

    // what he carries, so the cape gives way to it: the scabbard at his hip, end to end; and how far behind his chest something on his back presses (LuminarCarry)
    readonly double[] hip = new double[6];
    public void Hip(Vector3? a, Vector3? b) { if (net == null) return; if (!a.HasValue || !b.HasValue) { net.scabbard = null; return; } hip[0] = a.Value.x; hip[1] = a.Value.y; hip[2] = a.Value.z; hip[3] = b.Value.x; hip[4] = b.Value.y; hip[5] = b.Value.z; net.scabbard = hip; }
    public void Press(double? hold) { if (net != null) net.hold = hold; }

    void Awake()
    {
        knight = GetComponent<LuminarKnight>(); rig = GetComponentInChildren<LuminarRig>(); body = GetComponentInChildren<LuminarBody>(); if (!LuminarSuits.Ready) { enabled = false; return; }
        if (own) Bring(); ready = Hang(); if (!ready) { enabled = false; return; } Wear(knight != null || mine ? Worn : key);
    }
    void OnEnable() => about++; void OnDisable() => about--; static int about;   // how many there are to dress

    // put one on a figure of a game: the player's (key null), or another's. The first time, before it has moved
    public static LuminarSuit Dress(LuminarRig who, string key)
    {
        if (who == null || !LuminarSuits.Ready) return null; var s = who.GetComponent<LuminarSuit>(); if (s == null) { var g = who.gameObject; bool on = g.activeSelf; g.SetActive(false); s = g.AddComponent<LuminarSuit>(); s.mine = key == null; s.own = key != null; s.key = key ?? ""; g.SetActive(on); } else if (key != null) { s.key = key; s.Wear(key); } return s;
    }

    // joints of his own, for one who isn't the knight
    void Bring()
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true)) old.Add(r); var under = new GameObject("Suit joints").transform; under.SetParent(transform, false); var made = new Transform[LuminarSuits.At.Length];
        string[] names = (string[])LuminarSuits.Joints.Clone(); foreach (string s in new[] { "l", "r" }) { names[Array.IndexOf(names, "fing_" + s)] = "middle_01_" + s; names[Array.IndexOf(names, "tip_" + s)] = "middle_02_" + s; names[Array.IndexOf(names, "thumb_" + s)] = "thumb_01_" + s; }
        for (int i = 0; i < made.Length; i++) { int p = LuminarSuits.Parent[i]; made[i] = new GameObject(names[i]).transform; made[i].SetParent(p < 0 ? under : made[p], false); made[i].localPosition = LuminarSuits.At[i] - (p < 0 ? Vector3.zero : LuminarSuits.At[p]); }
        if (rig == null) { foreach (var m in made) bones[m.name] = (m, m.localPosition, Quaternion.identity); return; }
        Transform B(string n) => Array.Find(made, m => m.name == n); if (body == null) body = gameObject.AddComponent<LuminarBody>(); body.rig = rig; body.folk = null; body.halves = null;
        body.pivots = new[] { rig.hips, rig.spine, rig.chest, rig.head, rig.armL, rig.foreL, rig.handL, rig.armR, rig.foreR, rig.handR, rig.thighL, rig.shinL, rig.footL, rig.thighR, rig.shinR, rig.footR };
        body.bones = new[] { B("pelvis"), B("spine_02"), B("spine_03"), B("Head"), B("upperarm_l"), B("lowerarm_l"), B("hand_l"), B("upperarm_r"), B("lowerarm_r"), B("hand_r"), B("thigh_l"), B("calf_l"), B("foot_l"), B("thigh_r"), B("calf_r"), B("foot_r") };
        for (int i = 0; i < body.pivots.Length; i++) if (body.pivots[i] != null) body.pivots[i].position = body.bones[i].position; rig.Settle();   // his joints go where the suit's are, parents first, so what he reaches for is where his hand is
        body.offsets = new Quaternion[body.bones.Length]; for (int i = 0; i < body.offsets.Length; i++) body.offsets[i] = Quaternion.identity; body.pelvis = made[0]; body.pelvisInHips = rig.hips.InverseTransformPoint(made[0].position);
    }

    // the suit's joints, hung square on his (he must be standing at rest: as he was built, before anything has moved him)
    bool Hang()
    {
        if (body != null && bones.Count == 0 && body.pelvis != null) foreach (var b in (body.pelvis.parent != null ? body.pelvis.parent : body.pelvis).GetComponentsInChildren<Transform>()) if (!bones.ContainsKey(b.name)) bones[b.name] = (b, b.localPosition, b.parent == null ? Quaternion.identity : Quaternion.Inverse(b.parent.rotation) * transform.rotation);
        at = new Transform[LuminarSuits.At.Length]; var scale = transform.lossyScale; for (int i = 0; i < at.Length; i++)
        {
            string n = LuminarSuits.Joints[i], on = n.StartsWith("fing_") ? "middle_01_" + n.Substring(5) : n.StartsWith("tip_") ? "middle_02_" + n.Substring(4) : n.StartsWith("thumb_") ? "thumb_01_" + n.Substring(6) : n.StartsWith("half_") || n.StartsWith("cape") ? "spine_03" : n == "spine_02" && !bones.ContainsKey(n) ? "spine_01" : n;
            if (!bones.TryGetValue(on, out var b)) { Debug.LogWarning($"[Luminar] {name} has no {on}: he can't wear the suits."); return false; }
            var g = new GameObject("Suit " + n).transform; g.SetParent(b.t, false); g.SetPositionAndRotation(transform.TransformPoint(LuminarSuits.At[i]), transform.rotation); at[i] = g;
        }
        return true;
    }

    // ---------- on and off ----------
    public void Wear(string which)
    {
        if (!ready || which == shown) return; Off(); shown = which; suit = LuminarSuits.Get(which); if (suit == null) { Fit(false); return; }
        if (old.Count == 0) foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Hero ") && r.name.IndexOf("(shield)", StringComparison.Ordinal) < 0) old.Add(r); foreach (var r in old) if (r != null) r.forceRenderingOff = true;
        Fit(true); mats = new[] { LuminarSuits.Skin(suit), LuminarSuits.Skin(suit, true) }; skin = new GameObject("Suit"); skin.transform.SetParent(transform, false); skin.layer = gameObject.layer; skinR = skin.AddComponent<SkinnedMeshRenderer>(); skinR.sharedMesh = suit.body; skinR.bones = at; skinR.rootBone = at[0]; skinR.sharedMaterials = mats; skinR.localBounds = new Bounds(Vector3.zero, Vector3.one * 4.4f); skinR.updateWhenOffscreen = false;
        if (suit.sheets.Count > 0 && suit.cloth != null)
        {
            net = new LuminarCloth(suit.sheets, -1); if (suit.tied == null) suit.tied = net.Tie(suit.rawP, suit.rawN, suit.kind); piece = net.Bind(suit.tied, suit.rawP, suit.rawN); P = (Vector3[])suit.softP.Clone(); N = (Vector3[])suit.softN.Clone(); clothMesh = Instantiate(suit.cloth); clothMesh.name = suit.cloth.name; clothMesh.MarkDynamic();
            cloth = new GameObject("Suit cloth"); cloth.transform.SetParent(transform, false); cloth.layer = gameObject.layer; cloth.AddComponent<MeshFilter>().sharedMesh = clothMesh; clothR = cloth.AddComponent<MeshRenderer>(); clothR.sharedMaterial = mats[0];
        }
    }
    void Off()
    {
        if (skin != null) Destroy(skin); if (cloth != null) Destroy(cloth); if (clothMesh != null) Destroy(clothMesh); if (mats != null) foreach (var m in mats) Destroy(m); skin = cloth = null; clothMesh = null; mats = null; net = null; piece = null; skinR = null; clothR = null; swung = false; if (!own) foreach (var r in old) if (r != null) r.forceRenderingOff = false;
    }
    void OnDestroy() { if (clothMesh != null) Destroy(clothMesh); if (mats != null) foreach (var m in mats) Destroy(m); }

    // the artist's proportions: longer in the leg, arms and legs set out by how broad the suit is
    void Fit(bool on)
    {
        float k = on ? Leg : 1f; foreach (string s in new[] { "l", "r" })
        {
            float side = s == "l" ? -1f : 1f; void Put(string n, float stretch, float outward) { var b = bones[n]; b.t.localPosition = b.p * stretch + b.turned * new Vector3(outward * side, 0f, 0f); } Put("calf_" + s, k, 0f); Put("foot_" + s, k, 0f); Put("upperarm_" + s, 1f, on ? suit.arm : 0f); Put("thigh_" + s, 1f, on ? suit.leg : 0f);
            Joint("thigh_" + s).localScale = Joint("calf_" + s).localScale = new Vector3(1f, k, on ? Deep : 1f); Joint("foot_" + s).localScale = new Vector3(1f, 1f, on ? 1.06f : 1f);
        }
        Joint("Head").localScale = Vector3.one * (on ? Head : 1f); if (rig != null) rig.Lengthen(k, on ? Lift : 0f); else { var p = bones["pelvis"]; p.t.localPosition = p.p + new Vector3(0f, on ? Lift : 0f, 0f); }
    }

    float owed;
    void LateUpdate()
    {
        if (!ready) return; if ((knight != null || mine) && Time.frameCount % 5 == 0 && Worn != shown) Wear(Worn); if (suit == null || skinR == null) return; float dt = Time.deltaTime; if (dt <= 0f) return; t += dt; if (!skinR.enabled || skinR.forceRenderingOff) return;
        for (int s = 0; s < 2; s++) { Transform half = at[16 + s], arm = at[s == 0 ? 4 : 7]; half.position = arm.position; half.rotation = Quaternion.Slerp(at[2].rotation, arm.rotation, 0.6f); }   // the pauldrons go six tenths of the way with his arm
        if (suit.sways) Plume(dt); if (net == null) return; var cam = Camera.main; if (cam != null && (cam.transform.position - transform.position).sqrMagnitude > 28f * 28f) return;   // too far off to see it stir
        Put(at[0], net.pelvis); Put(at[2], net.spine); for (int i = 0; i < 16; i++) { Vector3 p = at[Ends[i]].position; net.limbs[i * 3] = p.x; net.limbs[i * 3 + 1] = p.y; net.limbs[i * 3 + 2] = p.z; }
        Into(transform.worldToLocalMatrix, net.root); float low = 0.17f * transform.lossyScale.y; net.floor = Mathf.Min(transform.position.y, at[12].position.y - low, at[15].position.y - low); if (lain && layAt.HasValue) net.floor = layAt.Value; net.capeFloor = layAt; net.capeWall = layAt.HasValue ? wall : null; owed += dt; if (LuminarSmoothness.Light && Time.frameCount % 2 != 0 && owed < 0.05f) return; net.Tick(t, owed, about > 4 || LuminarSmoothness.Light); owed = 0f;   // (every other frame when the computer is hard put to it)
        var a = piece.P; var b = piece.N; for (int i = 0, j = 0; i < P.Length; i++, j += 3) { P[i] = new Vector3(a[j], a[j + 1], a[j + 2]); N[i] = new Vector3(b[j], b[j + 1], b[j + 2]); } clothMesh.SetVertices(P); clothMesh.SetNormals(N);
    }
    float? layAt; bool lain; double[] wall; public void Lay(float? on, bool all, double[] back) { layAt = on; lain = all; wall = back; }   // sat against a back, or lying: his cape lies on the seat (or all his cloth on the bed) instead of going through it (LuminarCarry)
    static void Put(Transform j, LuminarCloth.Frame f) => Into(j.localToWorldMatrix, f.e);
    static void Into(Matrix4x4 m, double[] e) { e[0] = m.m00; e[1] = m.m10; e[2] = m.m20; e[3] = m.m01; e[4] = m.m11; e[5] = m.m21; e[6] = m.m02; e[7] = m.m12; e[8] = m.m22; e[9] = m.m03; e[10] = m.m13; e[11] = m.m23; }

    // horsehair: it lags behind his head and swings back
    void Plume(float dt)
    {
        Vector3 w = at[3].TransformPoint(new Vector3(0f, 0.5f, -0.1f)); if (!swung || (w - pp).sqrMagnitude > 1.44f) { swung = true; pp = w; pu = pv = pq = Vector3.zero; } Vector3 a = (w - pp) / Mathf.Max(dt, 0.001f); pp = w; pv += (a - pu) * -0.75f; pu = a; int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Min(dt, 0.1f) / 0.012f)); float h = Mathf.Min(dt, 0.1f) / n, wx = 0.3f * Mathf.Sin(t);
        for (int i = 0; i < n; i++) { pv.x += h * (-95f * pq.x - 7f * pv.x + 3.2f * wx + 2.2f * Mathf.Sin(t * 5.1f) * Mathf.Abs(wx) - 1.5f * a.x); pv.y += h * (-130f * pq.y - 9f * pv.y); pv.z += h * (-95f * pq.z - 7f * pv.z + 1.4f * Mathf.Sin(t * 6.3f) - 1.5f * a.z); pq += pv * h; }
        pq = Vector3.ClampMagnitude(pq, 0.16f); mats[0].SetVector("_Sway", pq);
    }
}
