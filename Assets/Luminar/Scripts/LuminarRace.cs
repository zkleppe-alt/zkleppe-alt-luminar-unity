using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using R = LuminarRaceRules;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The King's Tourney: the steeplechase (the browser's race.js; the rules and their checking are in LuminarRaceRules), on
// four courses, one scene: the Hearthvale Steeplechase, the Ironhold Moor Chase, the Dusthaven Sand Mile and Stormgate's
// Royal Park. Each town's horse-master sends you out (LuminarListsMarshal sets NextCourse) and the grounds are laid for
// that course when the scene wakes: the turf and its fences, the ponds, the trees of that country (apple and birch, fir and
// gorse, palm and cactus, topiary and banners), the town on the skyline, the grandstand at the finish; the Clerk, the gate
// and the knight's arrival are set beside it. The Clerk of the Course (this component, on his use point) enters you for
// the course's race (the Royal Park has two: the Novice Plate and the King's Cup) and gives you your pick of the four
// horses (or your companion, once it can carry you). Beat the Royal Park's course record and Seraph's Pet Barding is yours.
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
    public Renderer meadow;                                      // the ground, coloured for the course's country
    public Transform clerk, arrival, back;                       // set beside the finish for whichever course
    public LuminarUsePoint exit;
    public static string NextCourse = "stormgate";               // set by the town's horse-master before you ride out
    R.CourseDef def; R.Race[] races;

    enum Phase { Off, Pick, Count, Race, Done }
    Phase phase;
    R.Course course; R.Rider me; List<R.Rider> rivals; LuminarSteed myMount; LuminarSteed[] rivalMount = new LuminarSteed[3];
    int race, pick; float t, countT; int count; string call = ""; Color callCol = Color.white; float callUntil; float laneWant; float camAng;
    LuminarKnight knight; LuminarOrbit orbit; readonly List<Renderer> hidden = new List<Renderer>(); GameObject ownBody;
    string resultText = ""; int place;
    public static bool Running { get; private set; }
    static Texture2D whiteTex; GUIStyle big, label, small, head, button;

    void Awake()
    {
        def = R.Def(NextCourse); races = R.RacesFor(def.key);
        course = R.Build(def);
        wallM = Lit(new Color(0.62f, 0.60f, 0.56f)); brushM = Lit(new Color(0.52f, 0.42f, 0.24f));
        BuildCourse();
        BuildGrounds();
    }

    void Start()
    {
        foreach (var h in horses) if (h != null) { h.puppet = true; var cc = h.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false; }
        Park();
    }

    // ---------- the course, from the rules' line ----------
    void BuildCourse()
    {
        int N = course.x.Count; float W = course.width;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        Vector3 Edge(int k, float side)
        {
            int nx = (k + 1) % N, pv = (k - 1 + N) % N;
            Vector2 h = new Vector2(course.x[nx] - course.x[pv], course.z[nx] - course.z[pv]).normalized, n = new Vector2(-h.y, h.x);
            return new Vector3(course.x[k] + n.x * side, 0.03f, course.z[k] + n.y * side);
        }
        for (int i = 0; i < N; i++)   // a quad a segment, each wound to face up (on a tight bend the inside edge folds back on itself)
        {
            int j = (i + 1) % N; float hw = W / 2f + 0.6f;
            Vector3 a = Edge(i, hw), b = Edge(i, -hw), c = Edge(j, hw), d = Edge(j, -hw);
            int o = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            float u0 = course.dist[i] / 6f, u1 = course.dist[i + 1] / 6f; uv.Add(new Vector2(0, u0)); uv.Add(new Vector2(1, u0)); uv.Add(new Vector2(0, u1)); uv.Add(new Vector2(1, u1));
            void Tri(int p, int q, int r)
            {
                Vector3 n = Vector3.Cross(v[q] - v[p], v[r] - v[p]);
                if (n.y >= 0f) tri.AddRange(new[] { p, q, r }); else tri.AddRange(new[] { p, r, q });
            }
            Tri(o, o + 2, o + 1); Tri(o + 1, o + 2, o + 3);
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
                if (OnCourse(at, 0.9f)) continue;   // (on a tight bend the inside rail would land across the turf)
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
                case "wall": Box("Stone Wall", at + Vector3.up * 0.48f, new Vector3(W, 0.95f, 0.6f), p.ang, wallM, true); break;
                case "brush": Box("Brush Fence", at + Vector3.up * 0.5f, new Vector3(W, 1.0f, 0.8f), p.ang, brushM, true); break;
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
    Material wallM, brushM;
    static Material Lit(Color c) { var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"); var m = new Material(sh) { color = c }; if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f); return m; }
    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out Color c); return c; }
    GameObject Prim(PrimitiveType k, string n, Vector3 at, Vector3 size, Material m, float yaw = 0f, bool solid = false)
    {
        var go = GameObject.CreatePrimitive(k); go.name = n; go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); go.transform.localScale = size; go.GetComponent<Renderer>().sharedMaterial = m;
        if (!solid) Destroy(go.GetComponent<Collider>()); return go;
    }
    bool OnCourse(Vector3 p, float margin) { for (int i = 0; i < course.x.Count; i += 2) if ((new Vector2(course.x[i] - p.x, course.z[i] - p.z)).sqrMagnitude < (course.width / 2f + margin) * (course.width / 2f + margin)) return true; return false; }
    bool InPond(Vector3 p, float margin) { foreach (var q in course.ponds) if (new Vector2(p.x - q.x, (p.z - q.z) / 0.7f).magnitude < q.r + margin) return true; return false; }

    // the grounds of the course's country, and the finish's people put beside it
    void BuildGrounds()
    {
        if (meadow != null) meadow.material.color = Hex(def.meadow);
        turf = Lit(Hex(def.turf)); foreach (var r in GetComponentsInChildren<MeshRenderer>()) if (r.name == "The Turf") r.sharedMaterial = turf;
        RenderSettings.fogColor = Hex(def.sky);
        bool desert = def.key == "dusthaven", moor = def.key == "ironhold";
        if (desert) { RenderSettings.ambientEquatorColor = new Color(0.72f, 0.64f, 0.50f); }
        if (moor) { RenderSettings.ambientSkyColor = new Color(0.55f, 0.60f, 0.70f); RenderSettings.fogStartDistance = 60f; RenderSettings.fogEndDistance = 200f; }
        Material water2 = water, bark = Lit(new Color(0.36f, 0.24f, 0.13f)), leaf = Lit(new Color(0.24f, 0.46f, 0.24f)), apple = Lit(new Color(0.78f, 0.16f, 0.12f)), birchBark = Lit(new Color(0.90f, 0.88f, 0.84f)),
                 fir = Lit(new Color(0.13f, 0.30f, 0.18f)), gorse = Lit(new Color(0.85f, 0.72f, 0.20f)), cactus = Lit(new Color(0.34f, 0.52f, 0.30f)), palmLeaf = Lit(new Color(0.30f, 0.56f, 0.26f)), palmBark = Lit(new Color(0.55f, 0.42f, 0.26f)),
                 scrub = Lit(new Color(0.55f, 0.48f, 0.30f)), clay = Lit(new Color(0.63f, 0.35f, 0.23f)), blue = Lit(new Color(0.18f, 0.28f, 0.58f)), gold = Lit(new Color(0.84f, 0.68f, 0.30f)), timber = Lit(new Color(0.48f, 0.34f, 0.20f));
        foreach (var q in course.ponds) Prim(PrimitiveType.Cylinder, desert ? "The Oasis" : "The Pond", new Vector3(q.x, 0.02f, q.z), new Vector3(q.r * 2f, 0.02f, q.r * 1.4f), water2);
        var rnd = new System.Random(def.key.GetHashCode() & 0xffff);
        for (int i = 0; i < 170; i++)
        {
            var p = new Vector3((float)rnd.NextDouble() * 240f - 120f, 0, (float)rnd.NextDouble() * 210f - 105f);
            if (OnCourse(p, 7f) || InPond(p, 4f)) continue;
            string kind = def.trees[rnd.Next(def.trees.Length)]; float sc = 0.8f + (float)rnd.NextDouble() * 0.5f;
            switch (kind)
            {
                case "oak": Prim(PrimitiveType.Cylinder, "Oak", p + Vector3.up * 1.4f * sc, new Vector3(0.6f, 1.4f, 0.6f) * sc, bark); Prim(PrimitiveType.Sphere, "Oak Crown", p + Vector3.up * 4.0f * sc, new Vector3(4.6f, 3.6f, 4.6f) * sc, leaf); break;
                case "apple": Prim(PrimitiveType.Cylinder, "Apple Tree", p + Vector3.up * 0.9f * sc, new Vector3(0.35f, 0.9f, 0.35f) * sc, bark); Prim(PrimitiveType.Sphere, "Apple Crown", p + Vector3.up * 2.4f * sc, new Vector3(2.8f, 2.2f, 2.8f) * sc, leaf);
                    for (int k = 0; k < 5; k++) Prim(PrimitiveType.Sphere, "Apple", p + new Vector3(Mathf.Cos(k * 1.3f) * 1.2f, 2.2f + (k % 2) * 0.5f, Mathf.Sin(k * 1.3f) * 1.2f) * sc, Vector3.one * 0.2f, apple); break;
                case "birch": Prim(PrimitiveType.Cylinder, "Birch", p + Vector3.up * 2.2f * sc, new Vector3(0.3f, 2.2f, 0.3f) * sc, birchBark); Prim(PrimitiveType.Sphere, "Birch Crown", p + Vector3.up * 4.6f * sc, new Vector3(2.2f, 3.2f, 2.2f) * sc, Lit(new Color(0.42f, 0.62f, 0.30f))); break;
                case "fir": Prim(PrimitiveType.Cylinder, "Fir", p + Vector3.up * 0.8f * sc, new Vector3(0.4f, 0.8f, 0.4f) * sc, bark); Prim(PrimitiveType.Capsule, "Fir Boughs", p + Vector3.up * 3.4f * sc, new Vector3(2.4f, 2.8f, 2.4f) * sc, fir); break;
                case "gorse": Prim(PrimitiveType.Sphere, "Gorse", p + Vector3.up * 0.5f * sc, new Vector3(2.0f, 1.0f, 1.6f) * sc, gorse); break;
                case "cactus": Prim(PrimitiveType.Capsule, "Cactus", p + Vector3.up * 1.4f * sc, new Vector3(0.6f, 1.4f, 0.6f) * sc, cactus); Prim(PrimitiveType.Capsule, "Cactus Arm", p + new Vector3(0.5f, 1.6f, 0) * sc, new Vector3(0.35f, 0.6f, 0.35f) * sc, cactus); break;
                case "palm": Prim(PrimitiveType.Cylinder, "Palm", p + Vector3.up * 3.0f * sc, new Vector3(0.35f, 3.0f, 0.35f) * sc, palmBark);
                    for (int k = 0; k < 5; k++) { var fr = Prim(PrimitiveType.Sphere, "Frond", p + new Vector3(Mathf.Cos(k * 1.26f) * 1.1f, 5.9f, Mathf.Sin(k * 1.26f) * 1.1f) * sc, new Vector3(2.4f, 0.12f, 0.7f) * sc, palmLeaf, -k * 72f); } break;
                case "scrub": Prim(PrimitiveType.Sphere, "Scrub", p + Vector3.up * 0.35f * sc, new Vector3(1.4f, 0.7f, 1.2f) * sc, scrub); break;
                case "topiary": Prim(PrimitiveType.Cylinder, "Topiary Pot", p + Vector3.up * 0.3f, new Vector3(0.8f, 0.3f, 0.8f), clay); Prim(PrimitiveType.Sphere, "Topiary", p + Vector3.up * 1.2f, Vector3.one * 1.4f, hedge); Prim(PrimitiveType.Sphere, "Topiary Top", p + Vector3.up * 2.2f, Vector3.one * 0.9f, hedge); break;
                default: Prim(PrimitiveType.Cylinder, "Banner Pole", p + Vector3.up * 1.7f, new Vector3(0.1f, 1.7f, 0.1f), timber); Prim(PrimitiveType.Cube, "Banner", p + new Vector3(0, 2.6f, 0.36f), new Vector3(0.04f, 1.0f, 0.7f), blue); break;
            }
        }
        // the town on the skyline
        Material stone = Lit(desert ? new Color(0.86f, 0.74f, 0.52f) : moor ? new Color(0.42f, 0.42f, 0.46f) : new Color(0.72f, 0.69f, 0.62f)), roof = Lit(desert ? new Color(0.92f, 0.88f, 0.80f) : moor ? new Color(0.25f, 0.25f, 0.30f) : def.key == "hearthvale" ? new Color(0.70f, 0.36f, 0.22f) : new Color(0.29f, 0.40f, 0.66f));
        float far = -130f;
        switch (def.town)
        {
            case "cottages": for (int i = 0; i < 9; i++) { float x = -80f + i * 20f + (i % 2) * 5f; Prim(PrimitiveType.Cube, "Cottage", new Vector3(x, 2.5f, far), new Vector3(8f, 5f, 6f), Lit(new Color(0.90f, 0.85f, 0.72f))); Prim(PrimitiveType.Cube, "Cottage Roof", new Vector3(x, 6f, far), new Vector3(8.6f, 2.4f, 6.6f), roof, 0f).transform.rotation = Quaternion.Euler(0, 0, 45f); }
                Prim(PrimitiveType.Cylinder, "The Mill", new Vector3(60f, 6f, far - 6f), new Vector3(6f, 6f, 6f), stone); break;
            case "keep": Prim(PrimitiveType.Cube, "Ironhold Keep", new Vector3(0, 12f, far), new Vector3(22f, 24f, 18f), stone); for (int i = -1; i <= 1; i += 2) Prim(PrimitiveType.Cylinder, "Keep Tower", new Vector3(i * 14f, 15f, far), new Vector3(8f, 15f, 8f), stone);
                for (int i = 0; i < 6; i++) Prim(PrimitiveType.Cube, "Ironhold Wall", new Vector3(-75f + i * 30f, 5f, far + 6f), new Vector3(30f, 10f, 3f), stone); Prim(PrimitiveType.Cylinder, "Smelter Chimney", new Vector3(50f, 14f, far - 4f), new Vector3(3f, 14f, 3f), Lit(new Color(0.2f, 0.2f, 0.22f))); break;
            case "domes": for (int i = 0; i < 8; i++) { float x = -70f + i * 20f; Prim(PrimitiveType.Cube, "Dusthaven House", new Vector3(x, 4f, far), new Vector3(14f, 8f, 10f), stone); Prim(PrimitiveType.Sphere, "Dome", new Vector3(x, 8f, far), new Vector3(9f, 7f, 9f), i % 3 == 0 ? Lit(new Color(0.30f, 0.50f, 0.72f)) : roof); }
                for (int i = 0; i < 6; i++) Prim(PrimitiveType.Cube, "Dusthaven Wall", new Vector3(-75f + i * 30f, 5f, far + 8f), new Vector3(30f, 10f, 3f), stone); break;
            default: for (int i = 0; i < 10; i++) Prim(PrimitiveType.Cube, "City Wall", new Vector3(-80f + i * 17f, 8f, far), new Vector3(17f, 16f, 3f), stone);
                for (int i = 0; i < 5; i++) { Prim(PrimitiveType.Cylinder, "City Tower", new Vector3(-72f + i * 36f, 12f, far), new Vector3(7f, 12f, 7f), stone); Prim(PrimitiveType.Capsule, "Tower Roof", new Vector3(-72f + i * 36f, 25f, far), new Vector3(7.6f, 3f, 7.6f), roof); }
                Prim(PrimitiveType.Cube, "The Cathedral", new Vector3(0, 18f, far - 15f), new Vector3(16f, 36f, 10f), stone); Prim(PrimitiveType.Capsule, "Cathedral Spire", new Vector3(0, 40f, far - 15f), new Vector3(6f, 8f, 6f), roof); break;
        }
        // the grandstand outside the finish (the King's box at the Royal Park), the Clerk beside it, the gate behind
        var fp = course.At(0f); Vector3 fn = new Vector3(-Mathf.Sin(fp.ang), 0, Mathf.Cos(fp.ang)), ff = new Vector3(Mathf.Cos(fp.ang), 0, Mathf.Sin(fp.ang));
        Vector3 inside = course.ponds.Length > 0 ? new Vector3(course.ponds[0].x, 0, course.ponds[0].z) : Vector3.zero;
        Vector3 outside = Vector3.Dot(new Vector3(fp.x, 0, fp.z) - inside, fn) > 0 ? fn : -fn;
        float yaw = Quaternion.LookRotation(-outside).eulerAngles.y;
        Vector3 stand = new Vector3(fp.x, 0, fp.z) + outside * (course.width / 2f + 6f);
        Material[] crowdM = { Lit(new Color(0.70f, 0.18f, 0.18f)), Lit(new Color(0.20f, 0.32f, 0.62f)), Lit(new Color(0.84f, 0.70f, 0.32f)), Lit(new Color(0.92f, 0.90f, 0.84f)), Lit(new Color(0.24f, 0.48f, 0.30f)) };
        Material skin = Lit(new Color(0.88f, 0.70f, 0.54f)), standM = Lit(desert ? new Color(0.80f, 0.68f, 0.46f) : new Color(0.46f, 0.32f, 0.18f));
        int tiers = def.key == "stormgate" ? 4 : 3;
        for (int t = 0; t < tiers; t++)
        {
            float h = 0.6f + t * 0.8f; Vector3 at = stand + outside * (t * 1.5f);
            Prim(PrimitiveType.Cube, "Grandstand", at + Vector3.up * h / 2f, new Vector3(def.key == "stormgate" ? 30f : 20f, h, 1.5f), standM, yaw, true);
            for (float x = def.key == "stormgate" ? -14f : -9f; x <= (def.key == "stormgate" ? 14f : 9f); x += 1.1f)
            {
                if (rnd.NextDouble() < 0.15) continue;
                Vector3 sp = at + ff * x + Vector3.up * h;
                Prim(PrimitiveType.Cube, "Spectator", sp + Vector3.up * 0.3f, new Vector3(0.4f, 0.55f, 0.34f), crowdM[rnd.Next(crowdM.Length)], yaw);
                Prim(PrimitiveType.Sphere, "Head", sp + Vector3.up * 0.72f, Vector3.one * 0.26f, skin);
            }
        }
        if (def.key == "stormgate")
        {
            Vector3 box = stand + outside * 3.5f + Vector3.up * 2.8f;
            Prim(PrimitiveType.Cube, "The King's Box Canopy", box + Vector3.up * 2.8f, new Vector3(6f, 0.2f, 4f), blue, yaw);
            foreach (int sd in new[] { -1, 1 }) Prim(PrimitiveType.Cube, "Canopy Pole", box + ff * sd * 2.9f + Vector3.up * 1.4f, new Vector3(0.15f, 2.8f, 0.15f), gold, yaw);
            Prim(PrimitiveType.Cube, "The King's Chair", box + Vector3.up * 0.6f, new Vector3(1f, 1.2f, 1f), gold, yaw);
        }
        Vector3 clerkAt = new Vector3(fp.x, 0, fp.z) + outside * (course.width / 2f + 3f) - ff * (def.key == "stormgate" ? 18f : 13f);
        if (clerk != null) clerk.SetPositionAndRotation(clerkAt, Quaternion.LookRotation(-outside));
        if (back != null) back.SetPositionAndRotation(clerkAt + outside * 1.6f + ff * 1.5f + Vector3.up * 0.05f, Quaternion.LookRotation(-outside));
        Vector3 gateAt = clerkAt + outside * 9f;
        Prim(PrimitiveType.Cube, "Grounds Gate Arch", gateAt + Vector3.up * 4.2f, new Vector3(6f, 1.2f, 1.2f), stone, yaw, true);
        foreach (int sd in new[] { -1, 1 }) Prim(PrimitiveType.Cube, "Grounds Gate Pier", gateAt + ff * sd * 3.4f + Vector3.up * 2f, new Vector3(1.2f, 4f, 1.2f), stone, yaw, true);
        if (arrival != null) arrival.SetPositionAndRotation(gateAt - outside * 2f + Vector3.up * 0.05f, Quaternion.LookRotation(-outside));
        if (exit != null) { exit.transform.position = gateAt; exit.arriveAt = def.gate; exit.label = $"the gate (back to {def.place})"; }
        var place = GetComponentInParent<LuminarPlace>(); if (place != null) place.placeName = def.name;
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
        R.RivalPace = races[Mathf.Clamp(race, 0, races.Length - 1)].pace;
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
        var rc = races[Mathf.Clamp(race, 0, races.Length - 1)];
        int gold = place == 1 ? rc.gold1 : place == 2 ? rc.gold2 : place == 3 ? rc.gold3 : 0, xp = place <= 3 ? rc.xp / place : 10;
        int cs = Mathf.RoundToInt(t * 100f), best = Best(race); bool record = best == 0 || cs < best;
        if (record) LuminarStory.SetFlag($"race:best:{def.key}:{race}:{cs}");
        if (knight != null) { if (gold > 0) LuminarProgress.AddGold(knight, gold); LuminarProgress.GainXp(knight, xp); }
        string ord = new[] { "1st", "2nd", "3rd", "4th" }[Mathf.Clamp(place - 1, 0, 3)];
        resultText = $"{ord} place in {rc.name}, in {Fmt(cs)}{(record ? "  (a new best!)" : $"  (your best {Fmt(best)})")}\n" +
                     $"Strides: {me.perfect} perfect, {me.good} good, {me.broke} broken.   Fences: {me.clean} clean, {me.untidy} untidy, {me.refused} not jumped.\n" +
                     (gold > 0 ? $"+{gold} gold, " : "No purse this time, ") + $"+{xp} XP";
        string wonFlag = $"race:won:{def.key}:{race}";
        if (place == 1 && !LuminarStory.Flags.Contains(wonFlag))
        {
            LuminarStory.SetFlag(wonFlag);
            bool cup = def.key == "stormgate" && race == 1;
            LuminarJournal.Write(wonFlag, def.place, cup ? $"I won the King's Cup round the Royal Park in {Fmt(cs)}. The King himself gave me the cup, and the crowd on the rails sang." : $"I won {rc.name} in {Fmt(cs)}.");
            if (cup) { LuminarStory.SetFlag("race:cup"); resultText += "\nThe King gives you the cup with his own hands!"; }
            else if (def.key == "stormgate") resultText += "\nThe King's Cup is open to you now.";
        }
        // Seraph's Pet Barding: the Royal Park's course record broken (the browser's raceBarding)
        if (def.key == "stormgate" && t <= R.RoyalParkPar && !LuminarStory.Flags.Contains("barding:seraph"))
        {
            LuminarStory.SetFlag("barding:seraph"); LuminarStory.SetFlag("barding:wear");
            resultText += $"\nYou broke the Royal Park's record ({Fmt(Mathf.RoundToInt(R.RoyalParkPar * 100))})! The King gives you Seraph's Pet Barding for your companion: white and gold, with little wings.";
            LuminarJournal.Write("barding:seraph", "Stormgate", "I broke the Royal Park's course record. The King gave me Seraph's Pet Barding: a caparison of white and gold for my companion, with two little wings at the saddle. It is wearing it now (I can take it off on the Companion page).");
            LuminarJournal.Toast("Seraph's Pet Barding! Your companion wears it now.");
        }
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }
    int Best(int race)
    {
        int best = 0; string pre = $"race:best:{def.key}:{race}:";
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
        GUI.Label(new Rect(p.x + 30, p.y + 16, 900, 44), $"The King's Tourney: {def.name}  <size=18><color=#CFC7B2>{def.feel}, {def.laps} laps, {def.jumps.Length} fences</color></size>", new GUIStyle(head) { richText = true });
        for (int i = 0; i < races.Length; i++)
        {
            bool open = i == 0 || LuminarStory.Flags.Contains($"race:won:{def.key}:0"), on = race == i;
            Rect r = new Rect(p.x + 30 + i * 600, p.y + 70, 580, 120);
            Fill(r, on ? new Color(0.24f, 0.21f, 0.16f) : new Color(0.16f, 0.14f, 0.12f)); if (on) Fill(new Rect(r.x, r.y, r.width, 4), new Color(0.86f, 0.68f, 0.30f));
            GUI.Label(new Rect(r.x + 16, r.y + 8, 540, 32), races[i].name + (LuminarStory.Flags.Contains($"race:won:{def.key}:{i}") ? "  ✓" : ""), head);
            GUI.Label(new Rect(r.x + 16, r.y + 44, 540, 70), open ? races[i].says + $"  <color=#CFC7B2>Best: {Fmt(Best(i))}</color>" + (def.key == "stormgate" && !LuminarStory.Flags.Contains("barding:seraph") ? $"  <color=#DDAA4C>Record: {Fmt(Mathf.RoundToInt(R.RoyalParkPar * 100))}</color>" : "") : "<color=#B8AF9B>Win the Novice Plate first.</color>", label);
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
            GUI.Label(new Rect(r.x + 24, r.y + 8, 400, 32), $"{m.name}  <size=17><color=#CFC7B2>{m.blurb}</color></size>", label);
            Bar(new Rect(r.x + 460, r.y + 20, 180, 12), m.speed, new Color(0.88f, 0.69f, 0.25f), "speed");
            Bar(new Rect(r.x + 700, r.y + 20, 180, 12), m.stamina, new Color(0.37f, 0.83f, 0.42f), "breath");
            Bar(new Rect(r.x + 940, r.y + 20, 180, 12), m.jump, new Color(0.42f, 0.67f, 0.88f), "jumping");
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) pick = i;
        }
        if (LuminarCompanion.Current == null || LuminarCompanion.FormNow < 2) GUI.Label(new Rect(p.x + 30, p.y + 248 + mounts.Count * 96, p.width - 60, 30), "<color=#CFC7B2>Your companion can carry you here once it reaches its final form.</color>", label);
        GUI.Label(new Rect(p.x + 30, p.yMax - 160, p.width - 60, 80), "<color=#DDD2BA>Steer: A / D or the stick picks your lane.  Urge: Space, left click or A, once a stride as the gold mark meets the beat.  Ease off to get your breath back; ride close behind a rival to draft.  Jump: Shift, right click or B, on the white line before each fence.</color>", label);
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
        GUI.Label(new Rect(460, 965, 1000, 30), (me.draft ? "DRAFTING  ·  " : "") + next + "   ·   <color=#CFC7B2>Space / click / A: urge   ·   Shift / right click / B: jump   ·   A / D: lane</color>", small);
    }
}
