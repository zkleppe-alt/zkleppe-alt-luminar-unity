using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// The southern sea: the phone's sailing game in the realm itself. Its nine new isles stand where they stood there, south of the land (Art/Sail, out of Web/sail by Tools/sail/bake.py), with their palms, springs,
// lighthouse, wreck, hermit's garden and far harbour; the sea has its swell (LuminarSea); and your ship lies at the end of Saltmere's Long Pier (LuminarShip).
public static partial class LuminarSceneBuilder
{
    [Serializable] class SailPart { public string name, isle, tex; public int n, k, at; public float[] pos, gain; }
    [Serializable] class SailCloth { public float[] at, c; public float b; public int gaff; }
    [Serializable] class SailProp { public string k; public float x, z, r, hx, hz, y; }
    [Serializable] class SailShip { public SailCloth[] sails; public SailProp[] props; public float[] half, sheer, masts, flag, lamp; public float deck, step; }
    [Serializable] class SailIsle { public string id, name, line, verse, where, part, who; public float x, z, r; public bool real; public int gold; public float[] chest, man; }
    [Serializable] class SailMark { public string id, name, kind; public float x, z, r; }
    [Serializable] class SailData { public SailPart[] parts; public SailShip ship; public SailIsle[] isles; public SailMark[] marks; }

    static Material SailPaint(string name, Texture tex, Vector3 gain, bool land = false, float glow = 0f)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>($"{Root}/Shaders/LuminarSailPaint.shader"); string path = $"{WorldDir}/Generated/Sail {name}.mat"; if (shader == null || !shader.isSupported) return Matte("Sail " + name, new Color(0.62f, 0.50f, 0.34f));
        var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); } m.shader = shader; m.SetTexture("_BaseMap", tex); m.SetVector("_BaseColor", new Vector4(gain.x, gain.y, gain.z, 1f)); m.SetFloat("_Land", land ? 1f : 0f); m.SetFloat("_Glow", glow);
        if (land) { m.SetTexture("_GrassTex", PaintedGround("fell_grass")); m.SetTexture("_RockTex", PaintedGround("rock")); m.SetTexture("_SandTex", PaintedGround("desert_sand")); } EditorUtility.SetDirty(m); return m;
    }

    static void SouthSea(WorldMeta meta, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        string dir = $"{Root}/Art/Sail"; if (!File.Exists($"{dir}/sail.json") || !File.Exists($"{dir}/sail.bytes")) { Debug.LogWarning("Luminar: Art/Sail is missing (run Tools/sail/bake.py): no southern sea."); return; }
        var d = JsonUtility.FromJson<SailData>(File.ReadAllText($"{dir}/sail.json")); var raw = File.ReadAllBytes($"{dir}/sail.bytes"); var root = new GameObject("The Southern Sea"); float level = meta.seaLevel; EnsureFolder($"{WorldDir}/Generated");
        var sea = root.AddComponent<LuminarSea>(); sea.level = level; var water = AssetDatabase.LoadAssetAtPath<Shader>($"{Root}/Shaders/LuminarSwell.shader"); if (water != null && water.isSupported) { string path = $"{WorldDir}/Generated/Swell.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(water); AssetDatabase.CreateAsset(m, path); } m.shader = water; m.SetTexture("_MainTex", PaintedGround("water")); EditorUtility.SetDirty(m); sea.water = m; }

        // the shapes, kept in one file of their own so the scene stays small
        string keep = $"{WorldDir}/Generated/Southern sea shapes.asset"; AssetDatabase.DeleteAsset(keep); bool first = true; var shapes = new Dictionary<string, Mesh>();
        foreach (var p in d.parts)
        {
            int o = p.at; var v = new Vector3[p.n]; var n = new Vector3[p.n]; var c = new Color32[p.n]; var uv = new Vector2[p.n]; var t = new int[p.k]; for (int i = 0; i < p.n; i++, o += 12) v[i] = new Vector3(BitConverter.ToSingle(raw, o), BitConverter.ToSingle(raw, o + 4), BitConverter.ToSingle(raw, o + 8)); for (int i = 0; i < p.n; i++, o += 3) n[i] = new Vector3((sbyte)raw[o] / 127f, (sbyte)raw[o + 1] / 127f, (sbyte)raw[o + 2] / 127f);
            for (int i = 0; i < p.n; i++, o += 3) c[i] = new Color32(raw[o], raw[o + 1], raw[o + 2], 255); for (int i = 0; i < p.n; i++, o += 8) uv[i] = new Vector2(BitConverter.ToSingle(raw, o), BitConverter.ToSingle(raw, o + 4)); for (int i = 0; i < p.k; i++, o += 4) t[i] = BitConverter.ToInt32(raw, o);
            var m = new Mesh { name = p.name, indexFormat = p.n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(new List<Vector3>(v)); m.SetNormals(new List<Vector3>(n)); m.colors32 = c; m.uv = uv; m.SetTriangles(t, 0); m.RecalculateBounds(); if (first) { AssetDatabase.CreateAsset(m, keep); first = false; } else AssetDatabase.AddObjectToAsset(m, keep); shapes[p.name] = m;
        }
        GameObject Hang(SailPart p, Transform under, Material m) { var g = new GameObject(p.name); g.transform.SetParent(under, false); g.transform.localPosition = new Vector3(p.pos[0], p.pos[1], p.pos[2]); g.AddComponent<MeshFilter>().sharedMesh = shapes[p.name]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; return g; }
        Material plain = SailPaint("plain", null, Vector3.one), ground = SailPaint("ground", null, Vector3.one * 0.82f, true);

        // ---- the floor of it, for a diver ----
        { var f = GameObject.CreatePrimitive(PrimitiveType.Cube); f.name = "The sea's floor"; f.transform.SetParent(root.transform, false); f.transform.position = new Vector3(1140f, level - 31f, 200f); f.transform.localScale = new Vector3(5200f, 2f, 6400f); f.layer = wallLayer; f.GetComponent<Renderer>().sharedMaterial = Matte("Sea Floor", new Color(0.42f, 0.48f, 0.40f)); }

        // ---- the isles ----
        var places = new List<LuminarShip.Place>(); foreach (var q in d.isles)
        {
            var at = new Vector3(q.x, level, q.z); places.Add(new LuminarShip.Place { id = q.id, name = q.name, line = q.line, verse = q.verse, where = q.where, at = at, r = q.r }); var isle = new GameObject(q.name + " (isle)").transform; isle.SetParent(root.transform, false);
            if (!q.real) { isle.position = at; var mark = isle.gameObject.AddComponent<LuminarPlace>(); mark.placeName = q.name; mark.radius = q.r; }
            foreach (var p in d.parts) if (p.isle == q.id)
                {
                    bool land = p.name.Contains(" ground "), leaves = p.name.Contains(" leaves "); var g = Hang(p, root.transform, land ? ground : plain); g.transform.localPosition = new Vector3(p.pos[0], level + p.pos[1], p.pos[2]); g.transform.SetParent(isle, true); g.isStatic = true; if (land) g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    if (!leaves) { g.AddComponent<MeshCollider>().sharedMesh = shapes[p.name]; if (land) g.layer = wallLayer; }
                }
            Vector3 On(float[] a) { var p = new Vector3(a[0], level + a[1], a[2]); if (q.real) p.y = GroundAt(terrain, p); return p; }
            if (q.chest != null && q.chest.Length == 3)
            {
                Vector3 p = On(q.chest), away = p - at; cata = isle; if (cIron == null) { cIron = Matte("Cata Iron", new Color(0.25f, 0.25f, 0.28f)); } if (cGold == null) cGold = Matte("Cata Gold", new Color(0.85f, 0.66f, 0.25f)); cPoints = new List<LuminarUsePoint>(); int gold = q.gold > 0 ? q.gold : 150; var chest = MakeChest(q.id, LuminarChest.Contents.Gold, p, Quaternion.LookRotation(new Vector3(away.x, 0, away.z)).eulerAngles.y, gold);
                chest.dungeon = "sea"; chest.lines = new[] { $"A sea-chest, the salt dried white in its seams. {gold} gold. It was worth the row." }; points.AddRange(cPoints);
            }
            if (!string.IsNullOrEmpty(q.who) && q.man != null && q.man.Length == 3)
            {
                (string name, string look, string[] says) = q.who switch
                {
                    "keeper" => ("The keeper of Lantern Rock", "elder", new[] { "“I light her at dusk and I put her out at dawn. Forty years, and the sea has never once said thank you.”", "“Two boats went down on the Teeth before my time. East of here. Take the gap in the middle and go slow.”", "“If the water turns in a ring and there's no wind to turn it, come away. That's the Dark Eddy, south and east. Nobody goes down there and nobody should.”" }),
                    "hermit" => ("The hermit", "elder", new[] { "“I came for a week.” He looks at his beans. “They needed watering.”", "“There's a singing under the sea some nights. South of Emberhead. Psalms, I think. I don't go looking. It isn't for me to find.”", "“Ring the bell on your way down, if you like. I do like to know someone's about.”" }),
                    _ => ("Zebulun of the Haven", "peasant", new[] { "“You sailed that all the way out here? Come and tie up. You'll not find a quieter harbour.”", "“Marlin run west of here in the deep water. You won't hold one on your first try.”", "“Swell stands up on the Outer Bank like a wall, out past the cay. A madman could ride it on a plank.”" })
                };
                Vector3 p = On(q.man); var man = Npc(name, p, null, 1f, look); man.transform.SetParent(isle, true); man.transform.rotation = Quaternion.LookRotation(new Vector3(0, 0, 1f)); var talk = new GameObject("Talk"); talk.transform.SetParent(man.transform, false); var u = talk.AddComponent<LuminarUsePoint>(); u.action = LuminarUsePoint.ActionKind.Talk; u.label = name; u.reach = 2.6f; u.lines = says; points.Add(u);
            }
        }
        Ship9(root.transform, d, level, plain, points, places.ToArray(), Hang); Debug.Log($"Luminar: the southern sea: {d.isles.Length} isles, and a ship at Saltmere's pier.");
    }

    static void Ship9(Transform root, SailData d, float level, Material plain, List<LuminarUsePoint> points, LuminarShip.Place[] places, Func<SailPart, Transform, Material, GameObject> Hang)
    {
        var S = d.ship; var go = new GameObject("Your Ship"); go.transform.SetParent(root, false); var ship = go.AddComponent<LuminarShip>(); ship.places = places; var hull = new GameObject("Hull").transform; hull.SetParent(go.transform, false); ship.hull = hull; var solid = go.AddComponent<Rigidbody>(); solid.isKinematic = true; solid.useGravity = false;
        Material Dyed(SailPart p) { Vector3 g = new Vector3(p.gain[0], p.gain[1], p.gain[2]); if (string.IsNullOrEmpty(p.tex) && (g - Vector3.one).sqrMagnitude < 1e-4f) return plain; Texture t = string.IsNullOrEmpty(p.tex) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"{ValleyArt}/{p.tex}"); return SailPaint((string.IsNullOrEmpty(p.tex) ? "dye" : Path.GetFileNameWithoutExtension(p.tex)) + $" {Mathf.RoundToInt(g.x * 100)}-{Mathf.RoundToInt(g.y * 100)}-{Mathf.RoundToInt(g.z * 100)}", t, g); }
        var cloth = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Sail/cloth.png"); var canvas = SailPaint("cloth", cloth, Vector3.one, false, 0.7f); var bare = SailPaint("canvas", null, new Vector3(0.95f, 0.90f, 0.80f), false, 0.7f); var set = new List<LuminarShip.Canvas9>();
        for (int i = 0; i < S.sails.Length; i++)
        {
            var q = S.sails[i]; var boom = new GameObject("Boom " + i).transform; boom.SetParent(hull, false); boom.localPosition = new Vector3(q.at[0], q.at[1], q.at[2]); foreach (var p in d.parts) if (p.name == "ship boom " + i) Hang(p, boom, plain); var c = new GameObject("Canvas " + i); c.transform.SetParent(boom, false); var f = c.AddComponent<MeshFilter>(); c.AddComponent<MeshRenderer>().sharedMaterial = q.gaff != 0 ? canvas : bare;
            var k = new Vector3[4]; for (int j = 0; j < 4; j++) k[j] = new Vector3(q.c[j * 3], q.c[j * 3 + 1], q.c[j * 3 + 2]); set.Add(new LuminarShip.Canvas9 { boom = boom, cloth = f, corners = k, belly = q.b, gaff = q.gaff != 0 });
        }
        ship.sails = set.ToArray(); foreach (var p in d.parts) if (p.name.StartsWith("ship part ", StringComparison.Ordinal)) Hang(p, hull, Dyed(p)); else if (p.name == "ship wheel") ship.wheel = Hang(p, hull, plain).transform;
            else if (p.name == "ship lamp") { var g = Hang(p, hull, plain); g.GetComponent<MeshRenderer>().sharedMaterial = tGlow ?? plain; var l = new GameObject("Lamp Light").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.type = LightType.Point; l.range = 9f; l.intensity = 1.3f; l.color = new Color(1f, 0.80f, 0.50f); l.shadows = LightShadows.None; }
        var flag = new GameObject("Masthead flag"); flag.transform.SetParent(hull, false); flag.transform.localPosition = new Vector3(S.flag[0], S.flag[1], S.flag[2]); ship.flag = flag.transform; ship.flagCloth = flag.AddComponent<MeshFilter>(); flag.AddComponent<MeshRenderer>().sharedMaterial = plain; ship.mastTop = S.flag[1];

        // ---- what's solid: her decks, the rail all round, what stands on them ----
        void Box(string n, Vector3 at, Vector3 size, float yaw = 0f) { var g = new GameObject(n); g.transform.SetParent(go.transform, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); g.AddComponent<BoxCollider>().size = size; }
        const float LN = 5.6f; float D = S.deck; float Z(float u) => Mathf.Lerp(-LN, LN, u); float Half(float u) { float x = Mathf.Clamp01(u) * 24f; int i = Mathf.Min(23, (int)x); return Mathf.Lerp(S.half[i], S.half[i + 1], x - i); } float us = (S.step + LN) / (2f * LN);
        for (int i = 0; i < 12; i++) { float u0 = i / 12f, u1 = (i + 1) / 12f, z0 = Z(u0), z1 = Z(u1), w = Mathf.Max(0.25f, (Half(u0) + Half(u1)) / 2f); bool aft = (z0 + z1) / 2f < S.step; float y = aft ? D + 0.42f : D; Box("Deck", new Vector3(0, y / 2f - 0.35f, (z0 + z1) / 2f), new Vector3(w * 2f, y + 0.7f, z1 - z0 + 0.01f)); }
        Box("Step", new Vector3(0, D + 0.11f, S.step + 0.2f), new Vector3(1.1f, 0.22f, 0.36f)); for (int i = 0; i < 18; i++) foreach (int s in new[] { -1, 1 }) { float u0 = i / 18f, u1 = (i + 1) / 18f; Vector3 a = new Vector3(s * Half(u0) * 1.07f, 0, Z(u0)), b = new Vector3(s * Half(u1) * 1.07f, 0, Z(u1)), m = (a + b) / 2f; float top = S.sheer[Mathf.RoundToInt((u0 + u1) * 12f)] + (u0 < 0.33f ? 0.45f : 0.1f); m.y = (top + 0.6f) / 2f; Box("Rail", m, new Vector3(0.14f, top - 0.6f, (b - a).magnitude + 0.06f), Quaternion.LookRotation(b - a).eulerAngles.y); } Box("Stern Rail", new Vector3(0, 1.5f, -LN - 0.12f), new Vector3(Half(0) * 2.1f, 1.8f, 0.14f));
        foreach (var p in S.props) { if (p.k == "coil" || p.k == "lamp") continue; float h = p.k == "mast" ? 6f : p.k == "wheel" ? 1.7f : p.k == "hatch" ? 0.3f : Mathf.Max(0.45f, p.y), y = p.z < S.step ? D + 0.42f : D; float wx = p.r > 0f ? p.r * 1.8f : p.hx * 2f, wz = p.r > 0f ? p.r * 1.8f : p.hz * 2f; Box("On deck: " + p.k, new Vector3(p.x, y + h / 2f, p.z), new Vector3(wx, h, wz)); }
        // the lion's bed by the bow
        { var br = new Brush(); br.Disc("rugA", new Vector3(0, D + 0.03f, 3.75f), Vector3.up, Vector3.forward, 0.78f, 20, new Vector2(0.5f, 0.5f), new Vector2(0.45f, 0.45f)); br.Hang(hull, 0, false, "Bed "); }

        // ---- where he stands, where she ties up, and the places to press E ----
        Transform Spot(string n, Transform under, Vector3 at) { var t = new GameObject(n).transform; t.SetParent(under, false); t.localPosition = at; return t; } ship.helmSpot = Spot("Helm", go.transform, new Vector3(0, D + 0.43f, -3.88f)); ship.eyes = Spot("The view from her", root, Vector3.zero);
        ship.berths = new[] { new LuminarShip.Berth { name = "Saltmere", at = new Vector3(342f, level, 861.3f), yaw = 90f, land = new Vector3(342f, level + 2.09f, 865.4f) }, new LuminarShip.Berth { name = "Zebulun's Haven", at = new Vector3(2163.8f, level, -1941f), yaw = 0f, land = new Vector3(2160f, level + 1.64f, -1942f) } };
        GameObject Point(string n, Transform under, Vector3 at, string verb, string label, float reach, string what, int which = 0) { var t = Spot(n, under, at); var u = t.gameObject.AddComponent<LuminarUsePoint>(); u.action = LuminarUsePoint.ActionKind.Talk; u.verb = verb; u.label = label; u.reach = reach; var p = t.gameObject.AddComponent<LuminarShipPoint>(); p.ship = ship; p.what = what; p.which = which; u.custom = p; points.Add(u); return t.gameObject; }
        ship.board = Point("Go aboard", go.transform, new Vector3(0, 1.2f, 0), "Go aboard", "your ship", 7.5f, "board"); ship.takeWheel = Point("Take the wheel", go.transform, new Vector3(0, D + 0.5f, -3.6f), "Take", "the wheel", 1.5f, "wheel"); ship.stepOff = Point("Step off", go.transform, new Vector3(-1.2f, D + 0.1f, 0.2f), "Step", "off onto the pier", 1.5f, "off");
        ship.calls = new GameObject[ship.berths.Length]; for (int i = 0; i < ship.calls.Length; i++) ship.calls[i] = Point("Call for your ship", root, ship.berths[i].land, "Call for", "your ship", 5f, "call", i);

        // ---- the ship's boat, drawn up where he's landed ----
        var boat = new GameObject("The ship's boat").transform; boat.SetParent(root, false); ship.dinghy = boat; { var br = new Brush(); foreach (int s in new[] { -1, 1 }) { br.Wood("boards", new Vector3(s * 0.55f, 0.34f, -0.1f), new Vector3(0.07f, 0.52f, 2.3f), Quaternion.Euler(0, 0, -s * 14f)); br.Wood("boards", new Vector3(s * 0.30f, 0.36f, 1.35f), new Vector3(0.07f, 0.54f, 0.85f), Quaternion.Euler(0, -s * 38f, -s * 8f)); } br.Wood("boards", new Vector3(0, 0.34f, -1.25f), new Vector3(1.1f, 0.52f, 0.07f), Quaternion.identity); br.Wood("planks", new Vector3(0, 0.10f, 0.05f), new Vector3(0.95f, 0.06f, 2.6f), Quaternion.identity); foreach (float z in new[] { -0.7f, 0.25f }) br.Wood("oak", new Vector3(0, 0.44f, z), new Vector3(1.1f, 0.06f, 0.26f), Quaternion.identity); foreach (int s in new[] { -1, 1 }) br.Wood("oak", new Vector3(s * 0.28f, 0.52f, 0f), new Vector3(0.05f, 0.05f, 2.2f), Quaternion.Euler(0, s * 4f, 0)); br.Hang(boat, 0, false, "Boat "); }
        Point("Row back", boat, new Vector3(0, 0.4f, -1.2f), "Row back to", "your ship", 4f, "row");
        var foam = AssetDatabase.LoadAssetAtPath<Shader>($"{Root}/Shaders/LuminarFoam.shader"); if (foam != null && foam.isSupported) { string path = $"{WorldDir}/Generated/Foam.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(foam); AssetDatabase.CreateAsset(m, path); } m.shader = foam; ship.wakeMat = m; } go.transform.SetPositionAndRotation(ship.berths[0].at, Quaternion.Euler(0, 90f, 0));
    }
}
