using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Hearthvale painted. Zak's artist painted a cottage, a log house, their rooms, the square and an oak; Tools/art/valley/cut.py cut those pictures into
// squares that repeat, flat fronts, and leaves and flowers (Art/Valley). This goes over the village once it's built and puts that paint on it: every block
// keeps its place, its size and its collider, and only what's seen is made anew - round logs with moss between, thatch and shingle laid in courses, stone
// feet, timber frames, shuttered windows, arched doors, boards and rugs and a fire within. Other towns are left as they were.
// Tools/art/valley/Show.cs.txt runs this same code without Unity and writes what it makes for the browser (Web/valley).
public static partial class LuminarSceneBuilder
{
    const string ValleyArt = Root + "/Art/Valley";
    static readonly HashSet<string> valleyCut = new HashSet<string> { "copywords", "copyblot", "copypool", "foldfoam", "foldprints", "s_hearthvale", "s_ironhold", "s_saltmere", "s_thornwood", "s_dusthaven", "s_crystalpeak", "s_ashfield", "s_stormgate", "s_shadowmere", "s_hellgate", "s_abaddon", "irona", "ironb", "ironr", "anvilr", "yardb", "keeps", "puppets", "homea", "homeb", "tradea", "tradeb", "inna", "chapela", "yarda", "bush3", "cryptseal", "cryptweb", "arch", "window", "window2", "flowers", "lantern", "leaf1", "leaf2", "leaf3", "bush1", "bush2", "fringe", "doorframe", "rugB", "chairback", "wheel", "millstone", "bedboard", "chestside", "cupfront", "cupside", "shelf", "cwindow", "glass1", "glass2", "glass3", "east", "chapelarch", "innarch", "belfry", "grave1", "grave2", "grave3", "innwin", "innwin2", "dormer", "innsign", "bracket", "innrail", "flame", "vegtop", "cart", "scale", "benchleg", "arms3", "armsr", "butt", "birchleaf", "pineleaf", "appleleaf", "willowleaf", "treeoak", "treebirch", "treepine", "treeapple", "treewillow", "viewsoak", "viewsbirch", "viewspine", "viewsapple", "viewswillow", "bits", "rooms", "wilds", "lane", "pathedge", "riverbank", "foamedge" };
    static readonly List<string> laidOn = new List<string> { "lane", "pathedge", "riverbank", "foamedge" };   // strips that lie on the ground, each over the one before (Shaders/LuminarLaid)

    static Material Painted(string tex)
    {
        string path = $"{Root}/Materials/Valley {tex}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool glow = tex[tex.Length - 1] == '+'; string of = glow ? tex.Substring(0, tex.Length - 1) : tex; bool cut = valleyCut.Contains(of); string pic = $"{ValleyArt}/{of}.{(cut ? "png" : "jpg")}"; if (m != null && m.mainTexture != null && AssetDatabase.GetAssetPath(m.mainTexture) == pic) return m;   // (one made from an older picture is made over)
        if (AssetImporter.GetAtPath(pic) is TextureImporter ti)
        {
            ti.wrapMode = cut && tex != "fringe" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; ti.alphaIsTransparency = cut; ti.mipmapEnabled = true; ti.mipMapsPreserveCoverage = cut; ti.alphaTestReferenceValue = 0.45f; ti.anisoLevel = 8; ti.maxTextureSize = thingSheets.Contains(of) || laidOn.Contains(of) ? 2048 : 1024; if (laidOn.Contains(of)) { ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; ti.mipMapsPreserveCoverage = false; } ti.SaveAndReimport();
        }
        m = Matte("Valley " + tex, Color.white); var t = AssetDatabase.LoadAssetAtPath<Texture2D>(pic); m.mainTexture = t; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.04f);
        if (cut) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.45f); m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; m.EnableKeyword("_ALPHATEST_ON"); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest; }
        var laid = laidOn.Contains(of) ? Shader.Find("Luminar/Laid") : null; if (laid != null) { m.shader = laid; m.SetTexture("_BaseMap", t); m.renderQueue = (int)RenderQueue.AlphaTest + 2 + laidOn.IndexOf(of); m.SetFloat("_Run", of == "foamedge" ? 0.02f : 0f); m.SetFloat("_Lap", of == "foamedge" ? 0.16f : 0f); }
        bool lit = glow || tex == "gold" || tex == "east" || tex == "cwindow" || tex.StartsWith("glass", StringComparison.Ordinal); if (tex == "fire" || tex == "lantern" || tex == "flame" || tex == "lamp" || lit) { m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", Color.white * (tex == "fire" || tex == "flame" ? 0.7f : glow ? 0.75f : lit ? 0.35f : 0.45f)); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
        EditorUtility.SetDirty(m); return m;
    }

    // What's painted so far on one building, picture by picture, in the building's own metres
    sealed class Brush
    {
        sealed class Coat { public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>(); }
        readonly Dictionary<string, Coat> coats = new Dictionary<string, Coat>(); uint seed = 77;
        public float Rnd() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 16777216f; }
        public Dictionary<string, string> wear;   // pictures worn in place of others (the Lake House's silvered logs)
        Coat Of(string tex) { if (wear != null && wear.TryGetValue(tex, out string other)) tex = other; if (!coats.TryGetValue(tex, out var c)) coats[tex] = c = new Coat(); return c; }

        // four corners, from the lower left as you look at it: lower left, upper left, upper right, lower right
        public void Quad(string tex, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector3? normal = null)
        {
            if (iron && (tex == "flowers" || tex.StartsWith("bush", StringComparison.Ordinal))) return;   // (nothing blooms at Ironhold)
            var o = Of(tex); int k = o.v.Count; Vector3 n = normal ?? Vector3.Cross(b - a, d - a).normalized; if (n == Vector3.zero) n = Vector3.Cross(c - b, d - b).normalized;
            o.v.Add(a); o.v.Add(b); o.v.Add(c); o.v.Add(d); for (int i = 0; i < 4; i++) o.n.Add(n); o.uv.Add(ua); o.uv.Add(ub); o.uv.Add(uc); o.uv.Add(ud);
            bool wrong = Vector3.Dot(Vector3.Cross(b - a, d - a) + Vector3.Cross(d - c, b - c), n) < -1e-6f; o.t.AddRange(wrong ? new[] { k, k + 2, k + 1, k, k + 3, k + 2 } : new[] { k, k + 1, k + 2, k, k + 2, k + 3 });   // always turned to the side its light falls on
        }
        public void Round(string tex, Vector3[] p, Vector3[] n, Vector2[] uv, int across)   // a sheet of points, 'across' to a row, each row above the last, seen from the side its left is on the left
        {
            var o = Of(tex); int k = o.v.Count, rows = p.Length / across; o.v.AddRange(p); o.n.AddRange(n); o.uv.AddRange(uv);
            for (int j = 0; j + 1 < rows; j++) for (int i = 0; i + 1 < across; i++) { int a = k + j * across + i, b = a + across; o.t.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 }); }
        }
        public void Mass(string tex, Vector3[] v, Vector3[] n, Vector2[] uv, int[] t) { var o = Of(tex); int k = o.v.Count; o.v.AddRange(v); o.n.AddRange(n); o.uv.AddRange(uv); foreach (int i in t) o.t.Add(k + i); }   // a whole body
        // a picture standing in a place: its middle, the way it faces, its size, the part of the picture wanted
        public void Card(string tex, Vector3 at, Vector3 face, float w, float h, Vector3? up = null, float u0 = 0, float v0 = 0, float u1 = 1, float v1 = 1, Vector3? light = null)
        {
            Vector3 u = (up ?? Vector3.up).normalized, r = Vector3.Cross(face, u).normalized * (w / 2); u *= h / 2;
            Quad(tex, at - r - u, at - r + u, at + r + u, at + r - u, new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0), light ?? face);
        }
        public static readonly Vector3[] Ways = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        // a box in a picture that repeats every tw by th metres, laid by where it is, so that neighbours meet
        public void Tiled(string tex, Vector3 c, Vector3 s, Quaternion q, float tw, float th, bool bottom = false)
        {
            foreach (Vector3 w in Ways)
            {
                if (w.y < 0 && !bottom) continue; Vector3 n = q * w, u = q * (w.y != 0 ? Vector3.forward : Vector3.up), r = Vector3.Cross(n, u); float d = Mathf.Abs(Vector3.Dot(w, s)) / 2;
                Vector3 rl = Quaternion.Inverse(q) * r, ul = Quaternion.Inverse(q) * u; float hw = Mathf.Abs(Vector3.Dot(rl, s)) / 2, hh = Mathf.Abs(Vector3.Dot(ul, s)) / 2; if (hw < 0.004f || hh < 0.004f) continue;
                Vector3 m = c + n * d; float x = Vector3.Dot(m, r), y = Vector3.Dot(m, u);
                Quad(tex, m - r * hw - u * hh, m - r * hw + u * hh, m + r * hw + u * hh, m + r * hw - u * hh, new Vector2((x - hw) / tw, (y - hh) / th), new Vector2((x - hw) / tw, (y + hh) / th), new Vector2((x + hw) / tw, (y + hh) / th), new Vector2((x + hw) / tw, (y - hh) / th), n);
            }
        }
        // a length of timber: the grain runs the long way of every face
        public void Wood(string tex, Vector3 c, Vector3 s, Quaternion q, float along = 2.6f, float across = 0.45f)
        {
            float o = Rnd();
            foreach (Vector3 w in Ways)
            {
                Vector3 n = q * w, u = q * (w.y != 0 ? Vector3.forward : Vector3.up), r = Vector3.Cross(n, u); float d = Mathf.Abs(Vector3.Dot(w, s)) / 2; Vector3 rl = Quaternion.Inverse(q) * r, ul = Quaternion.Inverse(q) * u;
                float hw = Mathf.Abs(Vector3.Dot(rl, s)) / 2, hh = Mathf.Abs(Vector3.Dot(ul, s)) / 2; if (hw < 0.004f || hh < 0.004f) continue; Vector3 m = c + n * d; bool side = hw >= hh;
                float L = Mathf.Max(hw, hh) * 2 / along, A = Mathf.Max(1f, Mathf.Round(Mathf.Min(hw, hh) * 2 / across)); if (Mathf.Min(hw, hh) * 2 < 0.12f) A = Mathf.Min(hw, hh) * 2 / 0.16f;
                Vector2 U(float x, float y) => side ? new Vector2(o + x * L, y * A) : new Vector2(o + y * L, x * A);
                Quad(tex, m - r * hw - u * hh, m - r * hw + u * hh, m + r * hw + u * hh, m + r * hw - u * hh, U(0, 0), U(0, 1), U(1, 1), U(1, 0), n);
            }
        }
        public void Beam(string tex, Vector3 a, Vector3 b, float w, float t, Vector3 face) => Wood(tex, (a + b) / 2, new Vector3(w, (b - a).magnitude, t), Quaternion.LookRotation(face, (b - a).normalized));
        // a turned thing (barrel, tub, well, stub of a log): radii at heights, the picture wrapped 'times' round it
        public void Turned(string tex, Vector3 at, Quaternion q, float[] y, float[] r, int sides, float times, float vPerMetre = 0f, bool mirror = false, float from = 0f)
        {
            int A = sides + 1; var p = new Vector3[A * y.Length]; var n = new Vector3[p.Length]; var uv = new Vector2[p.Length];
            for (int j = 0; j < y.Length; j++) for (int i = 0; i < A; i++)
                {
                    float a = -i * Mathf.PI * 2 / sides, f = i * times / sides; if (mirror) f = Mathf.PingPong(f, 1f); Vector3 o = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); int k = j * A + i; int j0 = Mathf.Max(0, j - 1), j1 = Mathf.Min(y.Length - 1, j + 1);
                    p[k] = at + q * (o * r[j] + Vector3.up * y[j]); n[k] = q * (o * (y[j1] - y[j0]) - Vector3.up * (r[j1] - r[j0])).normalized; uv[k] = new Vector2(f, vPerMetre > 0 ? from + y[j] * vPerMetre : (y[j] - y[0]) / (y[y.Length - 1] - y[0]));
                }
            Round(tex, p, n, uv, A);
        }
        public void Disc(string tex, Vector3 at, Vector3 face, Vector3 up, float r, int sides, Vector2 mid, Vector2 half)
        {
            Vector3 u = up.normalized, x = Vector3.Cross(face, u).normalized; var o = Of(tex); int k = o.v.Count; o.v.Add(at); o.n.Add(face); o.uv.Add(mid);
            for (int i = 0; i <= sides; i++) { float a = i * Mathf.PI * 2 / sides, s = Mathf.Sin(a), c = Mathf.Cos(a); o.v.Add(at + (x * s + u * c) * r); o.n.Add(face); o.uv.Add(mid + new Vector2(s * half.x, c * half.y)); if (i > 0) o.t.AddRange(new[] { k, k + i, k + i + 1 }); }
        }
        static readonly float[] logMoss = { 56, 282, 552, 819, 1080 };   // where the moss lies in his log wall, from the top
        // one log lying against a wall, from a to b, its belly out; top is how high it stands
        public void Log(Vector3 a, Vector3 b, float h, float belly, Vector3 face)
        {
            const int S = 5; int which = Mathf.Min(3, (int)(Rnd() * 4)); float lo = logMoss[which + 1], hi = logMoss[which]; float L = (b - a).magnitude, o = Rnd(); var p = new Vector3[(S + 1) * 2]; var n = new Vector3[p.Length]; var uv = new Vector2[p.Length]; Vector3 r = Vector3.Cross(face, Vector3.up); if (Vector3.Dot(b - a, r) < 0) { var c = a; a = b; b = c; }
            for (int j = 0; j <= S; j++) { float w = Mathf.PI * j / S, y = -Mathf.Cos(w) * h / 2, d = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(w)), 0.7f) * belly; Vector3 m = (Vector3.up * -Mathf.Cos(w) * 0.8f + face * (Mathf.Sin(w) + 0.35f)).normalized; for (int i = 0; i < 2; i++) { int k = j * 2 + i; p[k] = (i == 0 ? a : b) + Vector3.up * y + face * d; n[k] = m; uv[k] = new Vector2(o + i * L / 2.3f, 1f - Mathf.Lerp(lo, hi, j / (float)S) / 1024f); } }
            Round("log", p, n, uv, 2);
        }
        // a round log's stub, sticking out past a corner, its rings to the front
        public void Stub(Vector3 from, Vector3 dir, float len, float r)
        {
            Quaternion q = Quaternion.LookRotation(Mathf.Abs(dir.y) > 0.9f ? Vector3.forward : Vector3.up, dir); Turned("board", from, q, new[] { 0f, len }, new[] { r, r * 0.96f }, 10, 2f, 0f); Disc("logend", from + dir * len, dir, Vector3.up, r * 0.96f, 10, new Vector2(0.5f, 0.5f), new Vector2(0.40f, 0.40f));
        }
        // one side of a roof, laid in courses from the ridge down. c: middle of the slab; len: along the ridge; run: down the slope
        public void Slope(string tex, Vector3 c, Vector3 ridge, Vector3 down, float len, float run, float thick, float course, float lift, float tw, float th)
        {
            Vector3 up = Vector3.Cross(down, ridge).normalized; if (up.y < 0) { ridge = -ridge; up = -up; } Vector3 r = -ridge * 1f; if (Vector3.Dot(Vector3.Cross(up, -down), r) < 0) r = -r;   // r: to the right, looking down on it with the ridge at the top
            int N = Mathf.Max(1, Mathf.RoundToInt(run / course)); float C = run / N; Vector3 top = c - down * (run / 2); float x0 = Vector3.Dot(c, r), o = Mathf.Abs(x0) * 0.37f;
            Vector3 P(float x, float s, float y) => top + r * x + down * s + up * y; float hw = len / 2;
            for (int k = 0; k < N; k++)
            {
                float s0 = k * C, s1 = s0 + C, y0 = thick, y1 = thick + lift; int rows = tex == "slate" ? 8 : tex == "shingle" ? 7 : tex.StartsWith("ihslate", StringComparison.Ordinal) ? 6 : 0; float off = tex == "slate" ? 0.077f : rows == 6 ? 0.095f : 0.045f; Vector2 T(float x, float s) => new Vector2(o + (x + hw) / tw, rows > 0 ? 1f - off - s / C / rows : -s / th);   // each course one of the rows he painted
                Vector3 n = Vector3.Cross(P(-hw, s0, y0) - P(-hw, s1, y1), P(hw, s1, y1) - P(-hw, s1, y1)).normalized; Quad(tex, P(-hw, s1, y1), P(-hw, s0, y0), P(hw, s0, y0), P(hw, s1, y1), T(-hw, s1), T(-hw, s0), T(hw, s0), T(hw, s1), n);
                float foot = k == N - 1 ? 0f : y0; Quad(tex, P(-hw, s1, foot), P(-hw, s1, y1), P(hw, s1, y1), P(hw, s1, foot), T(-hw, s1 + (y1 - foot) * 0.8f), T(-hw, s1), T(hw, s1), T(hw, s1 + (y1 - foot) * 0.8f), down);
                foreach (int e in new[] { -1, 1 }) { Vector2 E(float s, float y) => new Vector2(s / tw * 1.7f, y / th * 1.4f); Vector3 a = P(e * hw, s0, 0), b = P(e * hw, s0, y0), d = P(e * hw, s1, y1), f = P(e * hw, s1, 0); if (e > 0) Quad(tex, f, d, b, a, E(s1, 0), E(s1, y1), E(s0, y0), E(s0, 0), r); else Quad(tex, a, b, d, f, E(s0, 0), E(s0, y0), E(s1, y1), E(s1, 0), -r); }
            }
            Quad("beam", P(-hw, 0, 0), P(-hw, run, 0), P(hw, run, 0), P(hw, 0, 0), new Vector2(0, 0), new Vector2(0, run / 0.35f), new Vector2(len / 2.6f, run / 0.35f), new Vector2(len / 2.6f, 0), -up);
            if (tex == "thatch") { Vector3 f = (down + Vector3.down * 0.5f).normalized; Vector3 e0 = P(0, run + 0.02f, thick + lift); float h = 0.62f; Quad("fringe", e0 - r * hw + f * h, e0 - r * hw, e0 + r * hw, e0 + r * hw + f * h, new Vector2(o, 0), new Vector2(o, 1), new Vector2(o + len / 2.4f, 1), new Vector2(o + len / 2.4f, 0), (down + up * 0.6f).normalized); }
        }

        // the same, picture by picture, for a prefab
        public IEnumerable<(string tex, Mesh mesh)> Meshes() { foreach (var kv in coats) { if (kv.Value.t.Count == 0) continue; var m = new Mesh { name = kv.Key }; m.SetVertices(kv.Value.v); m.SetNormals(kv.Value.n); m.SetUVs(0, kv.Value.uv); m.SetTriangles(kv.Value.t, 0); yield return (kv.Key, m); } }
        public void Hang(Transform root, int layer, bool still = true, string name = "Paint ")
        {
            foreach (var kv in coats)
            {
                if (kv.Value.t.Count == 0) continue; var mesh = new Mesh { name = $"{root.name} {kv.Key}" }; mesh.indexFormat = kv.Value.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16; mesh.SetVertices(kv.Value.v); mesh.SetNormals(kv.Value.n); mesh.SetUVs(0, kv.Value.uv); mesh.SetTriangles(kv.Value.t, 0); mesh.RecalculateBounds();
                var go = new GameObject(name + kv.Key); go.transform.SetParent(root, false); go.layer = layer; go.isStatic = still; go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = Painted(kv.Key);
            }
        }
    }

    // ---------- going over the village ----------

    static Terrain paintLand;   // the ground the painted things stand on
    static void PaintValley(Transform village, VillageLayout lay, Terrain terrain)
    {
        paintLand = terrain; var kinds = new Dictionary<string, VBuilding>(); foreach (var b in lay.buildings) kinds[b.name] = b; int n = 0;
        for (int i = 0; i < village.childCount; i++) { var t = village.GetChild(i); kinds.TryGetValue(t.name, out VBuilding b); if (b == null && t.name != "Town Square") continue; PaintBuilding(t, b, n++); }
        PaintWheels(village); PaintGateway(village); PaintBunting(village); PaintLife(village, terrain); PaintWilds(village, lay, terrain);
        foreach (var w in village.GetComponentsInChildren<MeshRenderer>(true)) if (w.sharedMaterial != null && (w.name == "Spoke" || w.name == "Rim" || w.name == "Paddle" || w.name == "Axle" || w.name.StartsWith("Fence", StringComparison.Ordinal) || w.name == "Rail Post")) w.sharedMaterial = Painted("beam");   // the mill wheel, the palisade and the rails keep their own shapes
        Debug.Log($"Luminar: painted {n} of Hearthvale's buildings and yards.");
    }

    static readonly HashSet<string> indoors = new HashSet<string> { "Table Top", "Chair Seat", "Shelf", "Chest", "Foot Chest", "Linen Chest", "Cupboard", "Barrel", "Sitting Table", "Find Stand", "Wheel Stand", "Flour Sack", "Grain Sack", "Window Inside", "Cask", "Stave", "Threshold" };

    static void PaintBuilding(Transform root, VBuilding b, int index)
    {
        // (what stands in the rooms is kept by itself: it isn't drawn till he's near the house. See Smooth.cs and LuminarNear)
        Brush br = new Brush(), outside = br, within = new Brush(); string kind = b == null ? "square" : b.kind; bool log = kind == "log", cot = kind == "cottage", home = log || cot; float W = b == null ? 34 : b.w, D = b == null ? 27 : b.d; float H = log ? b.storeys >= 2 ? 8.2f : 4.4f : 4.4f, eaves = 0f; int pick = root.name.Length > 0 ? root.name[root.name.Length - 1] : 0; bool well = false; int great = 0;
        var kids = new List<Transform>(); for (int i = 0; i < root.childCount; i++) kids.Add(root.GetChild(i)); var once = new HashSet<string>(); var gone = new List<Transform>(); var set = new List<(string nm, Vector3 at, Vector3 s, Quaternion q)>();
        halls.TryGetValue(root.name, out hallNow); foreach (var k in kids) if (k.name == "Gables") eaves = k.localPosition.y; if (root.name == "The Lake House") outside.wear = silvered; if (iron) outside.wear = ironWear; PaintOwn(outside, root, root.name, W, D);
        foreach (var k in kids)
        {
            if (k == null) continue;   // (taken down while something else was painted: the old arms come off the gate tower with its new roof)
            if (k.name == "Door Hinge") { for (int i = 0; i < k.childCount; i++) { var c = k.GetChild(i); if (c.name == "Door") PaintLeaf(k, c, iron ? kind == "chapel" ? "ihchapeldoor" : kind == "inn" ? "ihinndoor" : "ihdoor" : log ? "door2" : kind == "chapel" ? "chapeldoor" : kind == "inn" ? "inndoor" : "door1"); else if (c.name == "Door Ring") c.GetComponent<MeshRenderer>().enabled = false; } if (cot) Arch(br, k.localPosition + new Vector3(0.7f, 0, 0), D); continue; }
            var r = k.GetComponent<MeshRenderer>(); if (r == null || r.sharedMaterial == null || k.GetComponent<MonoBehaviour>() != null) continue; if (iron && IronHome(outside, kind, k, W, D, once)) { gone.Add(k); set.Add((k.name, k.localPosition, k.localScale, k.localRotation)); continue; }
            string mat = r.sharedMaterial.name, nm = k.name; Vector3 c0 = k.localPosition, s = k.localScale; Quaternion q = k.localRotation; Vector3 front = q * Vector3.forward; bool done = true;
            bool room = (home || kind == "inn" || kind == "chapel" || root.name == "The Mill") && nm != "Chimney" && nm != "Axle" && Mathf.Abs(c0.x) < W / 2 - 0.1f && Mathf.Abs(c0.z) < (kind == "chapel" ? 15.4f : D / 2 - 0.1f); br = room ? within : outside;
            if ((kind == "chapel" && PaintNave(br, nm, mat, c0, s, q, once)) || (kind == "inn" && PaintCommonRoom(br, nm, c0, s, q, root, once, W, D)) || (root.name == "The Mill" && PaintMill(br, nm, c0, s, q, W, D)) || PaintYard(br, root, k, nm, mat, c0, s, q, once, W, D) || PaintThing(br, kind, nm, mat, c0, s, q, root, once, index, W, D)) { gone.Add(k); set.Add((nm, c0, s, q)); continue; }
            br = room && indoors.Contains(nm) ? within : outside; set.Add((nm, c0, s, q)); if ((kind == "chapel" && PaintChapelPiece(br, nm, mat, c0, s, q, W, D, ref great)) || (kind == "inn" && PaintInnPiece(br, nm, mat, c0, s, q, W, D))) { Object.DestroyImmediate(r); var gm = k.GetComponent<MeshFilter>(); if (gm != null) Object.DestroyImmediate(gm); continue; }
            if (kind == "stall" && PaintStallPiece(br, nm, c0, s, W, D)) { Object.DestroyImmediate(r); var gs = k.GetComponent<MeshFilter>(); if (gs != null) Object.DestroyImmediate(gs); continue; }
            switch (nm)
            {
                // ---- walls ----
                case "Wall Back": case "Wall Front": case "Wall Side": case "Wall Over Door": case "Wall Front Over Door": case "Wall Front Over Balcony Door":
                    if (!home) { done = false; break; }
                    {
                        Vector3 o = nm == "Wall Side" ? new Vector3(Mathf.Sign(c0.x), 0, 0) : nm == "Wall Back" ? Vector3.back : Vector3.forward; bool side = o.x != 0; float len = side ? s.z : s.x, y0 = c0.y - s.y / 2, y1 = c0.y + s.y / 2, t = side ? s.x : s.z; Vector3 a = side ? Vector3.forward : Vector3.right;
                        br.Tiled(log ? "planks" : iron ? "ihgranite" : "plaster", c0, s, q, log ? 2.5f : 2.8f, log ? 2.2f : 2.8f); Vector3 skin = c0 + o * (t / 2), inner = c0 - o * (t / 2); skin.y = inner.y = 0;
                        if (log) { int rows = Mathf.RoundToInt(H / 0.49f); float rh = H / rows; for (int j = 0; j < rows; j++) { float y = (j + 0.5f) * rh; if (y < y0 || y > y1) continue; br.Log(skin - a * (len / 2) + Vector3.up * y, skin + a * (len / 2) + Vector3.up * y, rh, 0.13f, o); } }
                        if (iron) { br.Tiled("ihwithin", c0 - o * (t / 2 + 0.004f), side ? new Vector3(0.008f, s.y, len) : new Vector3(len, s.y, 0.008f), q, 1.8f, 1.8f); if (y0 < 0.1f) { br.Tiled("ihkeep", skin + o * 0.05f + Vector3.up * 0.4f, side ? new Vector3(0.2f, 1.2f, len + 0.2f) : new Vector3(len, 1.2f, 0.2f), Quaternion.identity, 2.6f, 2.6f); if (side) foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 6; j++) br.Tiled("ihgranite", new Vector3(skin.x, 1.0f + j * 0.62f + 0.31f, e * (D / 2 - 0.2f)), new Vector3(j % 2 == 0 ? 0.42f : 0.66f, 0.58f, j % 2 == 0 ? 0.8f : 0.56f), Quaternion.identity, 1.9f, 1.9f, true); } }   // granite without, its corners stoned; his grey stone within, framed in oak by IronRooms.cs
                        else if (y0 < 0.1f)
                        {
                            if (cot)
                            {   // the stone foot outside, with a rail over it; blue boards and a rail within
                                br.Tiled("stone", skin + o * 0.03f + Vector3.up * 0.45f, side ? new Vector3(0.12f, 1.1f, len + 0.12f) : new Vector3(len + 0.0f, 1.1f, 0.12f), Quaternion.identity, 2.5f, 2.5f);
                                br.Wood("beam", skin + o * 0.03f + Vector3.up * 1.07f, side ? new Vector3(0.14f, 0.16f, len) : new Vector3(len, 0.16f, 0.14f), Quaternion.identity);
                                br.Tiled("boards", inner - o * 0.015f + Vector3.up * 0.46f, side ? new Vector3(0.03f, 0.92f, len - 0.8f) : new Vector3(len, 0.92f, 0.03f), Quaternion.identity, 1.25f, 0.92f);
                                br.Wood("beam", inner - o * 0.03f + Vector3.up * 0.96f, side ? new Vector3(0.07f, 0.12f, len - 0.8f) : new Vector3(len, 0.12f, 0.07f), Quaternion.identity);
                                // the frame: short posts under the eaves, and braces at the corners where there's no window
                                int m = Mathf.Max(1, Mathf.RoundToInt(len / 1.35f)); for (int j = 1; j < m; j++) br.Wood("beam", skin + a * (len * (j / (float)m - 0.5f)) + o * 0.015f + Vector3.up * 3.95f, side ? new Vector3(0.09f, 0.9f, 0.18f) : new Vector3(0.18f, 0.9f, 0.09f), Quaternion.identity);
                                if (side) br.Wood("beam", skin + o * 0.02f + Vector3.up * 3.4f, new Vector3(0.12f, 0.24f, len), Quaternion.identity);
                                if (nm != "Wall Front") foreach (int e in new[] { -1, 1 }) { Vector3 at = skin + a * (e * (len / 2 - 0.15f)) + o * 0.02f; br.Beam("beam", at + Vector3.up * 1.2f - a * (e * 1.55f), at + Vector3.up * 3.25f, 0.18f, 0.08f, o); }
                            }
                            else foreach (int e in new[] { -1, 1 }) br.Wood("beam", inner + a * (e * (len / 2 - (side ? 0.6f : 0.12f))) - o * 0.05f + Vector3.up * (H / 2), new Vector3(0.22f, H, 0.22f), Quaternion.identity);
                        }
                    }
                    break;
                case "Inner Wall": case "Inner Wall Over Door":
                    br.Tiled(log ? "planks" : iron ? "ihwithin" : "plaster", c0, s, q, log ? 2.5f : iron ? 1.8f : 2.8f, log ? 2.2f : iron ? 1.8f : 2.8f);
                    if (cot && !iron && nm == "Inner Wall") { float y0 = c0.y - s.y / 2; bool ax = s.x > s.z; br.Tiled("boards", new Vector3(c0.x, y0 + 0.46f, c0.z), ax ? new Vector3(s.x, 0.92f, s.z + 0.05f) : new Vector3(s.x + 0.05f, 0.92f, s.z), q, 1.25f, 0.92f); br.Wood("beam", new Vector3(c0.x, y0 + 0.96f, c0.z), ax ? new Vector3(s.x, 0.12f, s.z + 0.12f) : new Vector3(s.x + 0.12f, 0.12f, s.z), q); }
                    break;
                case "Log Seam": case "Log End": case "Horn": case "Barrel Hoop": case "Window Frame": case "Shutter": case "Sett Joint": case "Fire": break;
                case "Gables": PaintGables(br, k, log ? "log" : cot && iron ? "ihgranite" : cot ? "plaster" : kind == "barn" || root.name == "The Barn" || root.name == "The Mill" ? "boardwall" : mat.Contains("Stone") ? "stone" : "plaster", W, D, log || kind == "chapel", home); break;
                // ---- roofs ----
                case "Roof": case "Porch Roof": case "Lean-to": case "Hen Roof": case "Dormer Roof":
                    {
                        string tex = iron ? kind == "chapel" ? "ihslatered" : "ihslate" : cot ? "thatch" : kind == "chapel" ? "slate" : "shingle"; Vector3 x = q * Vector3.right, z = q * Vector3.forward; bool dx = Mathf.Abs(x.y) > Mathf.Abs(z.y); Vector3 dn = dx ? x : z, rg = dx ? z : x; if (dn.y > 0) dn = -dn; float run = dx ? s.x : s.z, len = dx ? s.z : s.x;
                        bool th = tex == "thatch", big = nm == "Roof"; br.Slope(tex, c0 - q * Vector3.up * (s.y / 2), rg, dn, len, run + (big ? 0.1f : 0f), th ? big ? 0.34f : 0.2f : 0.16f, th ? 0.75f : tex == "slate" ? 0.42f : 0.5f, th ? 0.1f : tex == "slate" ? 0.045f : 0.06f, th ? 3.85f : iron ? 2.9f : 3.4f, th ? 3.85f : 3.5f);
                    }
                    break;
                case "Ridge":
                    if (cot && !iron) { br.Turned("thatch", c0 + new Vector3(0, 0.12f, 0) - Vector3.right * (s.x / 2), Quaternion.Euler(0, 0, -90), new[] { 0f, s.x }, new[] { 0.36f, 0.36f }, 10, 0.6f, 1f / 3.85f); foreach (int e in new[] { -1, 1 }) br.Wood("beam", c0 + new Vector3(e * (s.x / 2 - 0.1f), 0.18f, 0), new Vector3(0.22f, 0.95f, 0.9f), Quaternion.identity); }
                    else br.Wood(log ? "board" : "beam", c0 + Vector3.up * 0.1f, s + new Vector3(s.x < 1 ? 0.12f : 0, 0.06f, s.z < 1 ? 0.12f : 0), q);
                    break;
                case "Well Roof": case "Board Roof":
                    { float run = s.z / 2 + 0.12f, rise = nm == "Well Roof" ? 0.8f : 0.32f, sl = Mathf.Sqrt(run * run + rise * rise); foreach (int e in new[] { -1, 1 }) br.Slope("slate", c0 + new Vector3(0, rise / 2, e * run / 2), Vector3.right, new Vector3(0, -rise, e * run).normalized, s.x, sl, 0.06f, 0.27f, 0.03f, 2.1f, 2.1f); foreach (int e in new[] { -1, 1 }) { Vector3 g = c0 + Vector3.right * (e * (s.x / 2 - 0.12f)), f = Vector3.right * e, w = Vector3.Cross(f, Vector3.up) * run; br.Quad("beam", g - w, g + Vector3.up * rise, g + Vector3.up * rise, g + w, new Vector2(0, 0), new Vector2(0.4f, 2), new Vector2(0.4f, 2), new Vector2(0.8f, 0), f); br.Quad("beam", g + w, g + Vector3.up * rise, g + Vector3.up * rise, g - w, new Vector2(0, 0), new Vector2(0.4f, 2), new Vector2(0.4f, 2), new Vector2(0.8f, 0), -f); } br.Wood("beam", c0 + Vector3.up * (rise + 0.07f), new Vector3(s.x + 0.1f, 0.14f, 0.16f), Quaternion.identity); }
                    break;
                // ---- doors and windows ----
                case "Window": PaintWindow(br, c0, front, log ? 0.13f : 0.02f, home, s.y / 1.45f); break;
                case "Window Inside": br.Card("window", c0 - front * 0.06f, -front, 2.62f, 2.25f); break;
                case "Door": case "Upper Door": case "Mill Door": br.Tiled("beam", c0, s, q, 1f, 1f); br.Card(iron ? "ihdoor" : log ? "door2" : "door1", c0 + front * (s.z / 2 + 0.01f), front, s.x, s.y); br.Card(iron ? "ihdoor" : log ? "door2" : "door1", c0 - front * (s.z / 2 + 0.01f), -front, s.x, s.y); if (cot) Arch(br, new Vector3(c0.x, 0, D / 2), D); break;
                case "Door Frame": br.Wood("board", new Vector3(c0.x, 2.95f, D / 2 + 0.12f), new Vector3(2.1f, 0.3f, 0.24f), q); foreach (int e in new[] { -1, 1 }) br.Wood("board", new Vector3(c0.x + e * 0.87f, 1.4f, D / 2 + 0.11f), new Vector3(0.24f, 2.82f, 0.22f), q); br.Card("doorframe", new Vector3(c0.x, 1.62f, D / 2 + 0.25f), Vector3.forward, 2.42f, 3.24f); break;
                case "Flower Box": break;
                case "Flowers":
                    if (s.x > 0.6f) { Vector3 f = front; br.Wood("beam", c0 + Vector3.down * 0.2f + f * (log ? 0.12f : 0f), new Vector3(1.15f, 0.2f, 0.3f), q); br.Card("flowers", c0 + f * (log ? 0.3f : 0.18f) + Vector3.down * 0.04f, f, 1.6f, 0.78f, null, 0, 0, 1, 1, (f + Vector3.up).normalized); br.Card("flowers", c0 + f * (log ? 0.12f : 0f) + Vector3.up * 0.12f, (f + Vector3.up * 0.5f).normalized, 1.45f, 0.5f, null, 1, 0.42f, 0, 1, (f + Vector3.up).normalized); }
                    else Bush(br, c0 + Vector3.down * 0.12f, 0.95f, 0.85f, 3, "bush2");
                    break;
                case "Flower Tub": Tub(br, c0 + Vector3.down * s.y / 2, 0.34f, 0.52f); break;
                case "Barrel": br.Turned("barrel", new Vector3(c0.x, c0.y - s.y / 2, c0.z), Quaternion.identity, new[] { 0f, 0.15f, 0.45f, 0.75f, 0.9f }, new[] { 0.29f, 0.34f, 0.38f, 0.34f, 0.29f }, 14, 4f, 0f, true); br.Disc("floor2", new Vector3(c0.x, c0.y + s.y / 2 - 0.03f, c0.z), Vector3.up, Vector3.forward, 0.29f, 14, new Vector2(0.4f, 0.4f), new Vector2(0.15f, 0.15f)); break;
                case "Cask": br.Turned("barrel", c0 - Vector3.right * 0.36f, Quaternion.Euler(0, 0, -90), new[] { 0f, 0.36f, 0.72f }, new[] { 0.28f, 0.34f, 0.28f }, 14, 4f, 0f, true); br.Disc("floor2", c0 - Vector3.right * 0.35f, Vector3.left, Vector3.up, 0.28f, 14, new Vector2(0.4f, 0.4f), new Vector2(0.15f, 0.15f)); break;
                case "Lantern": if (kind != "square") foreach (float a in new[] { 0f, 90f }) br.Card("lantern", c0, Quaternion.Euler(0, a, 0) * Vector3.forward, 0.44f, 0.72f, null, 0.345f, 0f, 1f, 0.8f); break;
                // ---- the porch, the yard, the square ----
                case "Porch Deck": br.Tiled("floor2", c0, s, q, 2.3f, 2.3f); br.Tiled("stone", c0 + Vector3.down * 0.45f, new Vector3(s.x - 0.16f, 0.8f, s.z - 0.12f), q, 2.5f, 2.5f); break;
                case "Porch Post": PorchPost(br, c0, s.y); foreach (int e in new[] { -1, 1 }) br.Beam("board", c0 + new Vector3(e * 0.1f, s.y / 2 - 0.95f, 0), c0 + new Vector3(e * 0.85f, s.y / 2 - 0.15f, 0), 0.16f, 0.14f, Vector3.forward); break;
                case "Paving": br.Tiled("paving", c0, s, q, 4.4f, 4.4f); break;
                case "Well Stone": if (!well) { well = true; br.Turned("stone", Vector3.down * 0.1f, Quaternion.identity, new[] { 0f, 1.02f }, new[] { 1.17f, 1.15f }, 20, 3f, 0.4f); br.Turned("stone", Vector3.up * 0.92f, Quaternion.identity, new[] { 0f, 0.001f, 0.1f, 0.101f }, new[] { 1.1f, 1.24f, 1.22f, 0.86f }, 20, 3f, 2.2f); br.Turned("stone", Vector3.zero, Quaternion.identity, new[] { 1.02f, 0.10f }, new[] { 0.86f, 0.86f }, 20, 3f, 0.4f);   /* (downward: it faces in) */ for (int j = 0; j < 7; j++) Bush(br, Quaternion.Euler(0, 26 + j * 51, 0) * new Vector3(0, -0.05f, 1.42f), 0.9f, 0.62f, 2, "bush2"); } break;
                case "Awning":
                    {
                        string tex = new[] { "stripeA", "stripeB", "stripeC" }[pick % 3]; Vector3 x = q * Vector3.right, z = q * Vector3.forward, y = q * Vector3.up; Vector3 P(float i, float j, float h) => c0 + x * (i * s.x / 2) + z * (j * s.z / 2) + y * h; int n9 = Mathf.Max(4, Mathf.RoundToInt(s.x / 0.55f)); float R = n9 / 4f;
                        br.Quad(tex, P(1, -1, 0.05f), P(1, 1, 0.05f), P(-1, 1, 0.05f), P(-1, -1, 0.05f), new Vector2(0, 0), new Vector2(0, 1), new Vector2(R, 1), new Vector2(R, 0), y); br.Quad(tex, P(-1, -1, 0), P(-1, 1, 0), P(1, 1, 0), P(1, -1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(R, 1), new Vector2(R, 0), -y);
                        foreach (int e in new[] { -1, 1 }) for (int j = 0; j < n9; j++) { float a = -1 + 2f * j / n9, d = -1 + 2f * (j + 1) / n9, m = (a + d) / 2; Vector3 dn = Vector3.down; Vector3 A = P(a, e, 0.05f), B = P(d, e, 0.05f), M = P(m, e, 0.05f); float u = (n9 - 1 - j + 0.1f) / 4f, v = (n9 - 1 - j + 0.9f) / 4f; for (int f = -1; f <= 1; f += 2) { Vector3 l = f * e > 0 ? B : A, g = f * e > 0 ? A : B; Vector3 fc = z * (e * (f > 0 ? 1 : -1)); if (e < 0) { } br.Quad(tex, l + dn * 0.26f, l, g, g + dn * 0.26f, new Vector2(u, 0), new Vector2(u, 0.2f), new Vector2(v, 0.2f), new Vector2(v, 0), fc); br.Quad(tex, l + dn * 0.26f, l + dn * 0.26f, g + dn * 0.26f, M + dn * 0.42f, new Vector2(u, 0), new Vector2(u, 0), new Vector2(v, 0), new Vector2((u + v) / 2, 0.1f), fc); } }
                        foreach (int e in new[] { -1, 1 }) { Tub(br, new Vector3(e * (W / 2 + 0.45f), 0, D / 2 - 0.2f), 0.33f, 0.5f); }
                    }
                    break;
                case "Bunting": { bool red = mat.Contains("Red"); float u = (Mathf.RoundToInt(c0.x * 0.7f + 40) & 1) == 0 ? 0.12f : 0.37f; foreach (int e in new[] { -1, 1 }) { Vector3 f = Vector3.forward * e, w = Vector3.Cross(f, Vector3.up) * 0.24f; br.Quad("stripeA", c0 - w + Vector3.up * 0.25f, c0 + w + Vector3.up * 0.25f, c0 + w + Vector3.up * 0.25f, c0 + Vector3.down * 0.32f, new Vector2(u, 0.9f), new Vector2(u, 0.9f), new Vector2(u + 0.02f, 0.9f), new Vector2(u, 0.4f), f); } } break;
                case "Stage Beam": br.Wood("beam", c0, s, q); { Vector3 m = new Vector3(0, 1.62f, c0.z + 0.03f); br.Card("cloth9", m, Vector3.forward, 6.2f, 2.81f); br.Tiled("beam", m - Vector3.forward * 0.04f, new Vector3(6.4f, 2.95f, 0.05f), Quaternion.identity, 2.6f, 0.35f); } break;
                case "Bench Seat": if (kind != "square") { done = false; break; } PaintBench(br, c0, q, 1.6f, c0.z < 0, Mathf.Sign(c0.x)); break;
                case "Bench Leg": if (kind != "square") { done = false; break; } break;
                case "Lamp Post": LampPost(br, new Vector3(c0.x, 0, c0.z)); Bush(br, new Vector3(c0.x, 0, c0.z) + new Vector3(Mathf.Sign(c0.x) * 0.55f, 0, 0), 1.1f, 0.95f, 2, "bush2"); break;
                // ---- the rooms ----
                case "Firebox": br.Card("fire", c0 + new Vector3(0, 0.27f, 0.03f), Vector3.forward, 1.62f, 1.5f); break;
                case "Hearth Breast": br.Tiled("stone", c0, s, q, 1.9f, 1.9f); if (home) { float z = c0.z + s.z / 2; if (log) br.Card("banner", new Vector3(c0.x, 2.75f, z + 0.03f), Vector3.forward, 0.86f, 1.3f); else { br.Wood("board", new Vector3(c0.x, 2.75f, z + 0.04f), new Vector3(0.13f, 1.05f, 0.07f), q); br.Wood("board", new Vector3(c0.x, 2.95f, z + 0.045f), new Vector3(0.68f, 0.13f, 0.07f), q); } } break;
                case "Mantel": br.Wood("beam", c0, s + new Vector3(0, 0.08f, 0), q); if (home) { foreach (int e in new[] { -1, 1 }) Bush(br, c0 + new Vector3(e * 0.95f, 0.08f, 0.02f), 0.6f, 0.5f, 2, "bush2"); foreach (int e in new[] { -1, 1 }) foreach (float a in new[] { 0f, 90f }) br.Card("lantern", c0 + new Vector3(e * 0.52f, 0.36f, 0.05f), Quaternion.Euler(0, a, 0) * Vector3.forward, 0.32f, 0.52f, null, 0.345f, 0f, 1f, 0.8f); } break;
                case "Hearth Rug": case "Sitting Rug": case "Bedroom Rug": case "Passage Runner": { bool turn = s.z > s.x; Vector3 u = turn ? Vector3.right : Vector3.forward; br.Card(nm == "Hearth Rug" && log || nm == "Sitting Rug" || nm == "Passage Runner" ? "rugA" : "rugB", c0 + Vector3.up * (s.y / 2 + 0.004f), Vector3.up, turn ? s.z : s.x, turn ? s.x : s.z, q * u); } break;
                case "Bed Frame": PaintBed(br, new Vector3(c0.x, c0.y - s.y / 2, c0.z), q, s.x, s.z); break;
                case "Table Top": PaintTable(br, new Vector3(c0.x, c0.y + s.y / 2 - 0.9f, c0.z), q, s.x, s.z, 0.9f); break;
                case "Sitting Table": case "Bedside Table": case "Find Stand": PaintTable(br, c0 + Vector3.down * (s.y / 2), q, s.x, s.z, s.y); break;
                case "Chair Seat": if (home && Mathf.Abs(Mathf.DeltaAngle(q.eulerAngles.y, 225f)) < 1f) { if (hallNow != null) PaintFireside(br, c0 + Vector3.down * 0.47f + new Vector3(0.18f, 0, 0.12f), q, hallNow); else PaintArmchair(br, c0 + Vector3.down * 0.47f + new Vector3(0.18f, 0, 0.12f), q); } else PaintChair(br, c0 + Vector3.down * 0.47f, q); break;
                case "Shelf": br.Tiled("beam", c0 - front * 0.02f, s - new Vector3(0.05f, 0.04f, 0.06f), q, 2.6f, 0.45f); br.Card("shelf", c0 + front * (s.z / 2 - 0.045f), front, s.x, s.y); foreach (int e in new[] { -1, 1 }) br.Wood("beam", c0 + q * new Vector3(e * (s.x / 2 - 0.07f), 0, 0), new Vector3(0.14f, s.y, s.z), q); br.Wood("beam", c0 + Vector3.up * (s.y / 2), new Vector3(s.x + 0.06f, 0.07f, s.z + 0.04f), q); break;
                case "Chest": case "Foot Chest": case "Linen Chest": case "Toy Chest": PaintChest(br, c0 + Vector3.down * (s.y / 2), q, s.x, s.y * 1.12f, s.z); break;
                case "Cupboard":
                    { Vector3 n = c0.x < 0 ? Vector3.right : Vector3.left; Quaternion t = Quaternion.LookRotation(n); Vector3 m = c0 - n * 0.08f; br.Tiled("boards", m, new Vector3(1.0f, s.y - 0.06f, 0.48f), t, 1.25f, 0.92f); br.Card("cupfront", m + n * 0.26f, n, 1.06f, s.y); foreach (int e in new[] { -1, 1 }) { Vector3 w = t * new Vector3(e, 0, 0); br.Card("cupside", m + w * 0.51f, w, 0.52f, s.y, null, e > 0 ? 0 : 1, 0, e > 0 ? 1 : 0, 1); } br.Wood("boards", m + Vector3.up * (s.y / 2), new Vector3(1.04f, 0.05f, 0.52f), t); }
                    break;
                case "Cloak": { bool sideways = s.z > s.x; Vector3 n = sideways ? new Vector3(-Mathf.Sign(c0.x) * 0f + (c0.x < -W / 4 ? 1 : c0.x > W / 4 && c0.x > W / 2 - 1 ? -1 : 1), 0, 0) : Vector3.forward; Quaternion t = Quaternion.LookRotation(n); br.Wood("beam", c0 + Vector3.up * 0.47f, new Vector3(0.5f, 0.07f, 0.07f), t); Puff(br, "cushion", c0 + n * 0.03f + Vector3.up * 0.1f, new Vector3(0.40f, 0.13f, 0.74f), t * Quaternion.Euler(-90, 0, 0), 3f); Puff(br, "cushion", c0 + n * 0.02f + Vector3.down * 0.14f, new Vector3(0.52f, 0.10f, 0.62f), t * Quaternion.Euler(-90, 0, 0), 3f); } break;
                case "Yarn Basket": { Vector3 at = c0 + Vector3.down * (s.y / 2); br.Turned("barrel", at, q, new[] { 0f, 0.15f, 0.27f }, new[] { 0.19f, 0.25f, 0.26f }, 14, 4f, 0f, true); for (int e = 0; e < 4; e++) Puff(br, (e & 1) == 0 ? "cushion" : "linen", at + q * Quaternion.Euler(0, e * 90 + 30, 0) * new Vector3(0, 0.29f, 0.12f), Vector3.one * 0.19f, Quaternion.Euler(20 * e, e * 50, 0), 2f); } break;
                case "Bread": case "Loaf": Puff(br, "board", c0, s * 1.1f, q, 2.4f); break;
                case "Wheel Stand": PaintWheel(br, c0 + Vector3.down * (s.y / 2), q); break;
                case "Flour Sack": case "Grain Sack": PaintSack(br, c0 + Vector3.down * (s.y / 2), 0.3f, s.y * 0.95f); break;
                case "Sacks": for (int e = -1; e <= 1; e++) PaintSack(br, c0 + new Vector3(e * 0.55f, -s.y / 2, (e & 1) * 0.12f), 0.32f, 0.78f); break;
                case "Spinning Wheel": case "Blanket": case "Pillow": case "Headboard": case "Table Leg": case "Chair Back": case "Chair Leg": case "Shelf Board": if (home || nm != "Headboard") break; done = false; break;
                case "Books": case "Jars": if (home || kind == "inn") break; done = false; break;
                default: done = false; break;
            }
            if (!done)
            {
                string tex = null; float tw = 2.6f, thh = 2.6f; bool wood = false;
                switch (mat)
                {
                    case "Look Stone": case "Village Fieldstone": case "Chapel Flagstones": case "Tomb Stone":
                        if (nm == "Chimney" && cot) { tex = "chimney"; tw = s.x; thh = s.x * 4.4f; if (cot) { float top = c0.y + s.y / 2; br.Tiled("stone", new Vector3(c0.x, top, c0.z), new Vector3(s.x + 0.2f, 0.26f, s.z + 0.2f), q, 2.2f, 2.2f); br.Turned("pot", new Vector3(c0.x, top + 0.1f, c0.z), Quaternion.identity, new[] { 0f, 0.62f }, new[] { 0.3f, 0.27f }, 12, 2f); br.Turned("pot", new Vector3(c0.x, top + 0.7f, c0.z), Quaternion.identity, new[] { 0f, 0.001f, 0.12f, 0.121f }, new[] { 0.27f, 0.34f, 0.34f, 0.1f }, 12, 2f); } }
                        else tex = mat == "Chapel Flagstones" ? "paving" : "stone"; break;
                    case "Interior Hearth Stone": tex = "stone"; tw = thh = 1.9f; break;
                    case "Look Timber": case "Village Log Shadow": case "Ledge Iron" when nm == "Post": tex = log && !nm.Contains("Chair") && !nm.Contains("Table") && !nm.Contains("Shelf") && !nm.Contains("Ceiling") && !nm.Contains("Lintel") && !nm.Contains("Bed") && !nm.Contains("Chest") && !nm.Contains("Window") && c0.z > D / 2 - 0.3f ? "board" : "beam"; wood = true; break;
                    case "Village Plank": if (Mathf.Min(s.x, s.z) > 1.2f || nm == "Counter" || nm == "Notice Board" || nm == "Hen House") { tex = "floor2"; tw = thh = 2.3f; } else { tex = "board"; wood = true; } break;
                    case "Village Log": tex = "board"; wood = true; break;
                    case "Interior Floorboards": tex = log ? "floor2" : "floor"; tw = thh = 2.4f; break;
                    case "Interior Ceiling": tex = "beam"; tw = 2.6f; thh = 0.36f; break;
                    case "Look Plaster": tex = "plaster"; break;
                    case "Village Shingle": case "Look Roof": case "Town Slate": tex = kind == "chapel" ? "slate" : "shingle"; tw = thh = 3.4f; break;
                    case "Village Door": if (nm.EndsWith("Door", StringComparison.Ordinal)) { tex = "boards"; tw = 1.25f; thh = 0.92f; } break;
                }
                if (tex == null) continue;   // a cup, a loaf, a sheep: as it was
                if (nm == "Spire")
                {   // a tall slated cap: the slates run round it, level
                    var m = k.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; var t = m.triangles; Vector3 At(int i) => c0 + q * Vector3.Scale(v[t[i]], s);
                    for (int i = 0; i + 2 < t.Length; i += 3) { Vector3 a = At(i), b2 = At(i + 1), d = At(i + 2), n = Vector3.Cross(b2 - a, d - a).normalized, w = Vector3.Cross(n, Vector3.up).normalized; Vector2 U(Vector3 p) => new Vector2(Vector3.Dot(p, w) / 3.4f, p.y / 3.4f); br.Quad("slate", a, b2, d, d, U(a), U(b2), U(d), U(d), n); }
                    Object.DestroyImmediate(r); Object.DestroyImmediate(k.GetComponent<MeshFilter>()); continue;
                }
                if (wood) br.Wood(tex, c0, s, q); else br.Tiled(tex, c0, s, q, tw, thh, mat == "Interior Ceiling" || nm.StartsWith("Upper Floor", StringComparison.Ordinal) || nm == "Balcony" || nm == "Jetty Soffit");
            }
            Object.DestroyImmediate(r); var mf = k.GetComponent<MeshFilter>(); if (mf != null) Object.DestroyImmediate(mf);
        }
        foreach (var k in gone) { if (k == null) continue; var gr = k.GetComponent<MeshRenderer>(); if (gr != null) Object.DestroyImmediate(gr); var gm = k.GetComponent<MeshFilter>(); if (gm != null) Object.DestroyImmediate(gm); }   // (his pieces have taken their place; the blocks stay to stand against)
        if (home) { DressHome(within, set, log, index, W, D); if (iron) IronHouse(within, root, set, index, W, D); DressHall(within, root, set, log, W, D); hallNow = null; } if (kind == "inn") DressInn(within, W, D); br = outside;
        if (kind == "stall") { var op = root.Find("Open"); if (op != null) PaintGoods(op, D); foreach (Transform sh in root) if (sh.Find("Shutter") != null) PaintShut(sh, W, D); }
        if (log) PaintLogHouse(br, W, D, H);
        if (kind == "chapel") PaintChapel(br, W, D); if (kind == "inn") PaintInn(br, W, D);
        if (root.name == "The Miller's House")
        {   // a stone and two sacks on the miller's porch, as he painted it
            Vector3 at = new Vector3(W * 0.16f, 0.50f, D / 2 + 0.46f), f = new Vector3(0, 0.22f, 1f).normalized; br.Card("millstone", at + f * 0.09f, f, 1.04f, 1.04f, new Vector3(0, 1f, -0.22f)); br.Card("millstone", at - f * 0.09f, -f, 1.04f, 1.04f, new Vector3(0, 1f, -0.22f)); br.Turned("stone", at - f * 0.09f, Quaternion.FromToRotation(Vector3.up, f), new[] { 0f, 0.18f }, new[] { 0.505f, 0.505f }, 24, 3f, 0.4f);
            PaintSack(br, at + new Vector3(0.85f, -0.5f, 0.1f), 0.3f, 0.72f); PaintSack(br, at + new Vector3(1.42f, -0.5f, 0.02f), 0.28f, 0.66f);
        }
        if (home && !iron)
        {   // what grows along the foot of the walls
            float z1 = D / 2 + (log ? 3.75f : 0.45f), x1 = W / 2 + 0.45f; foreach (int e in new[] { -1, 1 }) { Bush(br, new Vector3(e * x1, -0.15f, z1), 1.5f, 1.35f, 3, "bush2"); Bush(br, new Vector3(e * x1, -0.15f, -D / 2 - 0.3f), 1.4f, 1.2f, 3, "bush2"); for (float z = -D / 2 + 1.8f; z < D / 2 - 0.6f; z += 2.9f) if (Mathf.Abs(z) > 1f) Bush(br, new Vector3(e * x1, -0.15f, z + br.Rnd() - 0.5f), 1.1f + br.Rnd() * 0.5f, 0.8f + br.Rnd() * 0.5f, 2, "bush2"); }
            for (float x = -W / 2 + 1.6f; x < W / 2 - 1; x += 2.6f) Bush(br, new Vector3(x + br.Rnd(), -0.15f, -D / 2 - 0.4f), 1.1f + br.Rnd() * 0.4f, 0.8f + br.Rnd() * 0.4f, 2, "bush2");
            if (cot) foreach (int e in new[] { -1, 1 }) { br.Card("bush1", new Vector3(e * (W / 2 - 0.35f), 1.35f, D / 2 + 0.24f), Vector3.forward, 1.35f, 3.0f, null, e > 0 ? 1 : 0, 0, e > 0 ? 0 : 1, 1); br.Card("bush1", new Vector3(e * (W / 2 + 0.24f), 1.2f, D / 2 - 0.45f), Vector3.right * e, 1.3f, 2.7f); }
        }
        br.Hang(root, 0); within.Hang(root, 0, true, "Inside "); if (kind == "chapel") HangBell(root, !iron);
    }

    // a door that swings: his picture on both faces, its hinges on the side it really hangs from
    static void PaintLeaf(Transform hinge, Transform leaf, string tex)
    {
        var br = new Brush(); Vector3 c = leaf.localPosition, s = leaf.localScale; br.Tiled("boards", c, new Vector3(s.x, s.y, s.z - 0.01f), Quaternion.identity, 1.25f, 0.92f);
        br.Card(tex, c + Vector3.forward * (s.z / 2), Vector3.forward, s.x, s.y, null, 1, 0, 0, 1); br.Card(tex, c - Vector3.forward * (s.z / 2), Vector3.back, s.x, s.y); leaf.GetComponent<MeshRenderer>().enabled = false; br.Hang(hinge, 0, false);
    }

    static void PaintWindow(Brush br, Vector3 at, Vector3 f, float out9, bool shutters, float k)
    {
        if (iron) { IronWindow(br, at, f, 1.55f * k); return; }
        Vector3 r = Vector3.Cross(f, Vector3.up); Quaternion q = Quaternion.LookRotation(f); Vector3 o = at + f * out9;
        if (!shutters) { br.Card("window", o + f * 0.05f, f, 1.5f * k, 1.95f * k, null, 0.24f, 0.14f, 0.76f, 0.86f); return; }
        // the frame and its glass a little back; the shutters stand off the wall; a heavy head and sill
        br.Tiled("beam", o - f * (out9 / 2), new Vector3(1.46f * k, 1.72f * k, out9 + 0.06f), q, 2.6f, 0.45f); br.Card("window", o + f * 0.045f, f, 1.40f * k, 1.62f * k, null, 0.2355f, 0.176f, 0.7645f, 0.815f);
        foreach (int s in new[] { -1, 1 }) { Vector3 c = o + r * (s * 1.02f * k) + f * 0.07f; br.Tiled("boards", c, new Vector3(0.64f * k, 1.62f * k, 0.07f), q, 1.25f, 0.92f, true); if (s < 0) br.Card("window", c + f * 0.045f, f, 0.66f * k, 1.64f * k, null, 0.004f, 0.146f, 0.236f, 0.811f); else br.Card("window", c + f * 0.045f, f, 0.66f * k, 1.64f * k, null, 0.764f, 0.146f, 0.996f, 0.811f); }
        br.Wood("beam", o + f * 0.09f + Vector3.up * 0.97f * k, new Vector3(1.9f * k, 0.3f * k, 0.2f), q); br.Wood("beam", o + f * 0.09f + Vector3.down * 0.93f * k, new Vector3(1.75f * k, 0.22f * k, 0.2f), q);
    }

    // the stone arch round a cottage door, and the thickness of it going in
    static void Arch(Brush br, Vector3 door, float D)
    {
        if (iron) { Cut(br, "ih-arch", new Vector3(door.x, -0.02f, D / 2 + 0.02f), Quaternion.identity, 2.42f, 3.47f, 0.42f); return; }
        float x = door.x, z = D / 2 + 0.14f; br.Card("arch", new Vector3(x, 1.735f, z), Vector3.forward, 2.40f, 3.47f);
        var p = new List<Vector2> { new Vector2(-0.75f, 0) }; for (int i = 0; i <= 10; i++) { float a = Mathf.PI * (1 - i / 10f); p.Add(new Vector2(Mathf.Cos(a) * 0.75f, 2.13f + Mathf.Sin(a) * 0.75f)); } p.Add(new Vector2(0.75f, 0)); float L = 0;
        for (int i = 0; i + 1 < p.Count; i++) { Vector2 a = p[i], b = p[i + 1]; float l = Vector2.Distance(a, b); Vector3 A(Vector2 v, float zz) => new Vector3(x + v.x, v.y, zz); br.Quad("stone", A(a, z), A(b, z), A(b, D / 2 - 0.16f), A(a, D / 2 - 0.16f), new Vector2(0, L / 2.5f), new Vector2(0, (L + l) / 2.5f), new Vector2(0.12f, (L + l) / 2.5f), new Vector2(0.12f, L / 2.5f)); L += l; }
        var w = new List<Vector2> { new Vector2(-1.18f, 0) }; for (int i = 0; i <= 10; i++) { float a = Mathf.PI * (1 - i / 10f); w.Add(new Vector2(Mathf.Cos(a) * 1.18f, 2.13f + Mathf.Sin(a) * 1.3f)); } w.Add(new Vector2(1.18f, 0)); L = 0;
        for (int i = 0; i + 1 < w.Count; i++) { Vector2 a = w[i], b = w[i + 1]; float l = Vector2.Distance(a, b); Vector3 A(Vector2 v, float zz) => new Vector3(x + v.x, v.y, zz); br.Quad("stone", A(a, D / 2 - 0.02f), A(b, D / 2 - 0.02f), A(b, z), A(a, z), new Vector2(0, L / 2.5f), new Vector2(0, (L + l) / 2.5f), new Vector2(0.06f, (L + l) / 2.5f), new Vector2(0.06f, L / 2.5f)); L += l; }
    }

    static void PaintGables(Brush br, Transform g, string tex, float W, float D, bool alongZ, bool home)
    {
        Vector3[] v = g.GetComponent<MeshFilter>().sharedMesh.vertices; float half = 0, rise = 0, deep = 0; foreach (var p in v) { half = Mathf.Max(half, p.x); rise = Mathf.Max(rise, p.y); deep = Mathf.Max(deep, p.z); } float H = g.localPosition.y;
        foreach (int e in new[] { -1, 1 })
        {
            Vector3 f = g.localRotation * new Vector3(0, 0, e), r = Vector3.Cross(f, Vector3.up), at = Vector3.up * H + f * deep; Vector2 T(float x, float y) => new Vector2(x / 2.8f, y / 2.8f);
            if (tex == "log")
            {
                int rows = Mathf.RoundToInt(rise / 0.49f); float rh = rise / rows; br.Quad("planks", at - r * half, at + Vector3.up * rise, at + Vector3.up * rise, at + r * half, T(-half, 0), T(0, rise), T(0, rise), T(half, 0), f);
                for (int j = 0; j < rows; j++) { float y = (j + 0.5f) * rh, w = half * (1 - y / rise) - 0.02f; if (w < 0.25f) continue; br.Log(at - r * w + Vector3.up * y, at + r * w + Vector3.up * y, rh, 0.13f, f); if (j % 2 == 0 && w > 0.9f) foreach (int s in new[] { -1, 1 }) br.Stub(at + r * (s * (w - 0.12f)) + Vector3.up * (y - 0.03f) + f * 0.02f, f, 0.34f, rh * 0.5f); }
                // the great crossed boards, a cross cut where they meet and a window under them
                Vector3 b = at + f * 0.64f; Vector3 pk = b + Vector3.up * (rise + 0.2f); foreach (int s in new[] { -1, 1 }) { Vector3 foot = b + r * (s * (half + 0.5f)) + Vector3.up * (-0.5f * rise / half + 0.05f), dir = (pk - foot).normalized; br.Beam("board", foot, pk + dir * 1.25f, 0.5f, 0.16f, f); br.Card("tip", pk + dir * 0.91f + f * 0.085f, f, 0.5f, 0.68f, dir, s > 0 ? 0 : 1, 0, s > 0 ? 1 : 0, 1); }
                PaintWindow(br, at + Vector3.up * Mathf.Min(2.0f, rise * 0.27f), f, 0.13f, true, 1f); Blooms(br, at + Vector3.up * (Mathf.Min(2.0f, rise * 0.27f) - 0.72f) + f * 0.22f, f);
            }
            else
            {
                br.Quad(tex, at - r * half, at + Vector3.up * rise, at + Vector3.up * rise, at + r * half, T(-half, H), T(0, H + rise), T(0, H + rise), T(half, H), f); if (tex == "boardwall" || iron && !home) br.Quad(tex, at + r * half - f * 0.1f, at + Vector3.up * rise - f * 0.1f, at + Vector3.up * rise - f * 0.1f, at - r * half - f * 0.1f, T(half, H), T(0, H + rise), T(0, H + rise), T(-half, H), -f); if (!home) continue; if (iron) { IronWindow(br, at + Vector3.up * (rise * 0.33f), f, 1.15f); foreach (int s in new[] { -1, 1 }) br.Beam("oak", at + r * (s * (half + 0.15f)) + f * 0.55f + Vector3.down * 0.12f, at + Vector3.up * rise + f * 0.55f, 0.30f, 0.12f, f); continue; }
                foreach (int s in new[] { -1, 1 }) br.Beam("beam", at + r * (s * (half + 0.15f)) + f * 0.05f + Vector3.down * 0.12f, at + Vector3.up * rise + f * 0.05f, 0.34f, 0.12f, f);
                br.Wood("beam", at + f * 0.03f + Vector3.up * 0.05f, new Vector3(half * 2, 0.26f, 0.12f), Quaternion.LookRotation(f)); float cy = rise * 0.62f; br.Wood("beam", at + f * 0.03f + Vector3.up * cy, new Vector3(half * 2 * (1 - cy / rise), 0.2f, 0.1f), Quaternion.LookRotation(f)); br.Wood("beam", at + f * 0.03f + Vector3.up * (cy + rise) / 2, new Vector3(0.2f, rise - cy, 0.1f), Quaternion.LookRotation(f));
                foreach (int s in new[] { -1, 1 }) { br.Wood("beam", at + r * (s * 1.35f) + f * 0.03f + Vector3.up * cy / 2, new Vector3(0.18f, cy, 0.09f), Quaternion.LookRotation(f)); br.Beam("beam", at + r * (s * 1.45f) + f * 0.025f + Vector3.up * 0.1f, at + r * (s * half * 0.62f) + f * 0.025f + Vector3.up * (rise * 0.34f), 0.17f, 0.08f, f); }
                PaintWindow(br, at + Vector3.up * (cy * 0.52f), f, 0.03f, true, 0.78f); Blooms(br, at + Vector3.up * (cy * 0.52f - 0.62f) + f * 0.12f, f);
            }
        }
    }

    static void PaintLogHouse(Brush br, float W, float D, float H)
    {   // the crossed ends of the logs at each corner
        int rows = Mathf.RoundToInt(H / 0.49f); float rh = H / rows;
        foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) for (int j = 0; j < rows; j++) { float y = (j + 0.5f) * rh; br.Stub(new Vector3(sx * (W / 2 - 0.2f), y, sz * (D / 2 - 0.13f)), new Vector3(sx, 0, 0), 0.62f, rh * 0.5f); if (j + 1 < rows) br.Stub(new Vector3(sx * (W / 2 - 0.13f), y + rh * 0.5f, sz * (D / 2 - 0.2f)), new Vector3(0, 0, sz), 0.62f, rh * 0.5f); }
    }

    static void Blooms(Brush br, Vector3 at, Vector3 f) { br.Card("flowers", at + f * 0.16f, f, 1.5f, 0.74f, null, 0, 0, 1, 1, (f + Vector3.up).normalized); br.Card("flowers", at + Vector3.up * 0.1f, (f + Vector3.up * 0.5f).normalized, 1.35f, 0.46f, null, 1, 0.42f, 0, 1, (f + Vector3.up).normalized); }
    static void Bush(Brush br, Vector3 foot, float w, float h, int cards, string tex) { if (tex == "bush2" && br.Rnd() < 0.55f) tex = "bush3"; float a0 = br.Rnd() * 60f; for (int i = 0; i < cards; i++) { Vector3 f = Quaternion.Euler(0, a0 + i * 180f / cards, 0) * Vector3.forward; bool m = br.Rnd() > 0.5f; br.Card(tex, foot + Vector3.up * (h / 2 - 0.03f), f, w, h, null, m ? 1 : 0, 0, m ? 0 : 1, 1, Vector3.up + f * 0.35f); } }
    static void Tub(Brush br, Vector3 foot, float r, float h) { br.Turned("barrel", foot, Quaternion.identity, new[] { 0f, h * 0.5f, h }, new[] { r * 0.86f, r * 1.04f, r }, 12, 4f, 0f, true); Bush(br, foot + Vector3.up * (h - 0.12f), r * 3.1f, r * 2.5f, 3, "bush2"); }

    // ---------- the oak ----------

    static void PaintedOak(Transform root)
    {
        var br = new Brush(); const float TH = 3.4f; const int A = 19; float Lean(float y) => 0.35f * Mathf.Sin(y * 0.75f);
        // the trunk: wide roots, a slow twist
        float[] ys = { -0.3f, 0f, 0.3f, 0.8f, 1.5f, 2.3f, 3.0f, TH }, rs = { 1.75f, 1.45f, 1.12f, 0.9f, 0.78f, 0.74f, 0.82f, 0.95f }; var p = new Vector3[A * ys.Length]; var n = new Vector3[p.Length]; var uv = new Vector2[p.Length];
        for (int j = 0; j < ys.Length; j++) for (int i = 0; i < A; i++) { float a = -i * Mathf.PI * 2 / (A - 1), w = a + ys[j] * 0.35f, ridge = 1 + (0.10f + 0.16f * Mathf.Clamp01(1 - ys[j])) * Mathf.Cos(w * 6); Vector3 o = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); int k = j * A + i; p[k] = o * (rs[j] * ridge) + new Vector3(Lean(ys[j]), ys[j], 0); n[k] = (o + Vector3.up * (ys[j] < 0.8f ? 0.5f : 0f)).normalized; uv[k] = new Vector2(i * 4f / (A - 1), ys[j] / 2.4f); }
        br.Round("bark", p, n, uv, A);
        // its limbs, each with a mass of leaves at the end and along it
        var masses = new List<(Vector3 c, float r)>(); Vector3 fork = new Vector3(Lean(TH), TH - 0.35f, 0);
        void Limb(Vector3 a, Vector3 b, Vector3 c, float r0, float r1) { const int S = 7, R = 8; var q = new Vector3[S * R]; var m = new Vector3[q.Length]; var t = new Vector2[q.Length]; float L = 0; Vector3 last = a; for (int j = 0; j < S; j++) { float u = j / (S - 1f); Vector3 at = Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(b, c, u), u), d = Vector3.Lerp(b - a, c - b, u).normalized; L += (at - last).magnitude; last = at; Quaternion turn = Quaternion.FromToRotation(Vector3.up, d); for (int i = 0; i < R; i++) { float w = -i * Mathf.PI * 2 / (R - 1); Vector3 o = turn * new Vector3(Mathf.Sin(w), 0, Mathf.Cos(w)); q[j * R + i] = at + o * Mathf.Lerp(r0, r1, u); m[j * R + i] = o; t[j * R + i] = new Vector2(i * 2f / (R - 1), L / 2.4f); } } br.Round("bark", q, m, t, R); }
        for (int i = 0; i < 7; i++) { float a = i * 51.4f + 12 + br.Rnd() * 18, o = i % 2 == 0 ? 3.9f : 3.0f, y = i % 2 == 0 ? 5.6f + br.Rnd() * 0.8f : 7.0f + br.Rnd(); Vector3 d = Quaternion.Euler(0, a, 0) * Vector3.forward, end = fork + d * o + Vector3.up * (y - TH); Limb(fork + d * 0.25f, fork + d * (o * 0.55f) + Vector3.up * ((y - TH) * 0.35f), end, 0.42f, 0.10f); masses.Add((end + Vector3.up * 0.3f, 1.75f)); masses.Add((fork + d * (o * 0.62f) + Vector3.up * ((y - TH) * 0.95f + 0.7f), 1.7f)); }
        Limb(fork, fork + new Vector3(0.1f, 2f, 0.1f), fork + new Vector3(-0.2f, 4.4f, 0.2f), 0.45f, 0.1f); masses.Add((fork + new Vector3(0, 5.2f, 0), 2.1f)); masses.Add((fork + new Vector3(1.2f, 4.4f, 1.0f), 1.8f)); masses.Add((fork + new Vector3(-1.4f, 4.3f, -0.9f), 1.8f)); masses.Add((fork + new Vector3(0, 3.4f, 0), 2.0f));
        Vector3 heart = fork + Vector3.up * 2.2f; string[] leaf = { "leaf2", "leaf1", "leaf2", "leaf3" };
        foreach (var (c, r) in masses)
        {
            br.Turned("leaf2", c, Quaternion.identity, new[] { -r * 0.62f, -r * 0.36f, 0f, r * 0.36f, r * 0.62f }, new[] { 0.05f, r * 0.5f, r * 0.62f, r * 0.5f, 0.05f }, 8, 0.0001f, 0.0001f, false, 0.42f);   // dark within, so the sky doesn't show through
            for (int k = 0; k < 17; k++) { float y = 1 - 2 * (k + 0.5f) / 17, w = k * 2.39996f + br.Rnd() * 0.5f, s = Mathf.Sqrt(1 - y * y); Vector3 d = new Vector3(Mathf.Sin(w) * s, y, Mathf.Cos(w) * s); if (d.y < -0.75f) continue; Vector3 at = c + Vector3.Scale(d, new Vector3(r * 0.72f, r * 0.6f, r * 0.72f)), up = Quaternion.AngleAxis((br.Rnd() - 0.5f) * 70, d) * (Vector3.up - d * d.y + new Vector3(0.01f, 0, 0)); string t9 = leaf[k % 4]; float z = r * (0.98f + br.Rnd() * 0.3f); br.Card(t9, at, (d + new Vector3(br.Rnd() - 0.5f, br.Rnd() * 0.4f, br.Rnd() - 0.5f) * 0.6f).normalized, t9 == "leaf1" ? z * 1.25f : z, t9 == "leaf3" ? z * 1.25f : t9 == "leaf1" ? z * 0.84f : z, up, 0, 0, 1, 1, ((at - heart).normalized + Vector3.up * 0.55f + d * 0.4f).normalized); }
        }
        // a low stone ring round its foot, and flowers
        br.Turned("stone", Vector3.down * 0.3f, Quaternion.identity, new[] { 0f, 0.82f }, new[] { 2.75f, 2.7f }, 28, 7f, 0.4f); br.Turned("stone", Vector3.up * 0.5f, Quaternion.identity, new[] { 0f, 0.001f, 0.1f, 0.101f }, new[] { 2.7f, 2.82f, 2.8f, 2.4f }, 28, 7f, 2.2f); br.Turned("stone", Vector3.up * 0.6f, Quaternion.Euler(180, 0, 0), new[] { 0f, 0.4f }, new[] { -2.4f, -2.4f }, 28, 7f, 0.4f); br.Disc("leaf2", Vector3.up * 0.38f, Vector3.up, Vector3.forward, 2.42f, 24, new Vector2(0.5f, 0.42f), new Vector2(0.01f, 0.01f));
        for (int k = 0; k < 15; k++) Bush(br, Quaternion.Euler(0, k * 24f + br.Rnd() * 8, 0) * new Vector3(0, 0.33f, 2.02f), 1.05f, 0.7f + br.Rnd() * 0.15f, 2, "bush2");
        br.Hang(root, 0); foreach (var (at, size) in new[] { (new Vector3(0, 0.15f, 0), new Vector3(3.9f, 1f, 5.2f)), (new Vector3(0, 0.15f, 0), new Vector3(5.2f, 1f, 3.9f)), (new Vector3(0.2f, 2f, 0), new Vector3(1.4f, 4f, 1.4f)) }) { var g = new GameObject("Oak Collider"); g.transform.SetParent(root, false); g.transform.localPosition = at; g.AddComponent<BoxCollider>().size = size; }
    }
}
