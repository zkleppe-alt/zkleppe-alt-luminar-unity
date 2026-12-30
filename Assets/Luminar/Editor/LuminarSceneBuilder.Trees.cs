using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Low-poly trees made in code (faceted, flat-coloured, art-bible sizes), planted on the terrain
// from Assets/Luminar/World/trees.json. Swap these prefabs for Quaternius trees later; the planting stays.
public static partial class LuminarSceneBuilder
{
    [Serializable] class TreesMeta { public string[] kinds; public int[] k; public float[] x, z, s, r; }

    enum Part { Trunk, Blob, Cone }
    struct Piece { public Part part; public bool leaves; public Vector3 pos, size, euler; }
    static Piece Trunk(float r, float h, float x = 0, float y = 0, float z = 0, float rx = 0, float rz = 0) =>
        new Piece { part = Part.Trunk, pos = new Vector3(x, y, z), size = new Vector3(r, h, r), euler = new Vector3(rx, 0, rz) };
    static Piece Blob(float x, float y, float z, float w, float h) =>
        new Piece { part = Part.Blob, leaves = true, pos = new Vector3(x, y, z), size = new Vector3(w / 2, h / 2, w / 2) };
    static Piece Cone(float y, float r, float h) =>
        new Piece { part = Part.Cone, leaves = true, pos = new Vector3(0, y, 0), size = new Vector3(r, h, r) };

    // name, leaf colour, trunk collider radius (0 = walk through), pieces
    static readonly (string name, Color leaf, float colliderR, Piece[] pieces)[] TreeKinds =
    {
        ("Oak", new Color(0.33f, 0.52f, 0.21f), 0.3f, new[] {                               // 7 m, crown about 5.2 m
            Trunk(0.28f, 3.4f), Blob(0, 4.8f, 0, 4.4f, 3.2f), Blob(1.2f, 4.3f, 0.5f, 2.8f, 2.3f),
            Blob(-1.1f, 4.4f, -0.6f, 2.9f, 2.4f), Blob(0.2f, 6.0f, -0.2f, 2.6f, 2.0f) }),
        ("Thornwood giant", new Color(0.22f, 0.42f, 0.18f), 0.8f, new[] {                    // 16 m: room for treehouses
            Trunk(0.8f, 10f), Trunk(0.25f, 3.5f, 0.4f, 7f, 0, 0, -50), Trunk(0.25f, 3.2f, -0.4f, 8f, 0.2f, 0, 45),
            Blob(0, 12.5f, 0, 9f, 5.5f), Blob(2.6f, 11f, 1f, 5f, 3.6f), Blob(-2.5f, 11.4f, -1.2f, 5.4f, 3.8f), Blob(0.4f, 14.6f, 0, 5f, 3f) }),
        ("Pine", new Color(0.17f, 0.34f, 0.24f), 0.25f, new[] {                              // 9 m
            Trunk(0.22f, 2.4f), Cone(1.6f, 2.1f, 4.0f), Cone(3.8f, 1.7f, 3.6f), Cone(6.0f, 1.15f, 3.2f) }),
        ("Orchard", new Color(0.44f, 0.60f, 0.24f), 0.18f, new[] {                           // small round fruit tree
            Trunk(0.16f, 1.7f), Blob(0, 2.7f, 0, 3.0f, 2.3f) }),
        ("Willow", new Color(0.52f, 0.64f, 0.30f), 0.3f, new[] {                             // wide and drooping, by water
            Trunk(0.3f, 2.6f), Blob(0, 4.0f, 0, 6.0f, 3.2f), Blob(0, 2.9f, 0, 6.8f, 2.2f) }),
        ("Dead tree", new Color(0.36f, 0.31f, 0.28f), 0.2f, new[] {                          // ash plain and marsh snags
            Trunk(0.2f, 4.2f), Trunk(0.08f, 1.8f, 0.3f, 2.8f, 0, 0, -40), Trunk(0.08f, 1.5f, -0.25f, 3.3f, 0.1f, 0, 35),
            Trunk(0.06f, 1.2f, 0, 3.8f, -0.2f, 30, 0) }),
        ("Shrub", new Color(0.42f, 0.46f, 0.24f), 0f, new[] {
            Blob(0, 0.5f, 0, 2.0f, 1.3f), Blob(0.6f, 0.4f, 0.3f, 1.4f, 1.0f), Blob(-0.5f, 0.35f, -0.3f, 1.3f, 0.9f) }),
    };

    static void PlantTrees(TerrainData data, Terrain terrain, string dir)
    {
        string path = Path.Combine(dir, "trees.json");
        if (!File.Exists(path)) return;
        var meta = JsonUtility.FromJson<TreesMeta>(File.ReadAllText(path));
        EnsureFolder($"{WorldDir}/Generated/Trees");

        var prototypes = new List<TreePrototype>();
        var indexOf = new Dictionary<string, int>();
        foreach (var kind in TreeKinds)
        {
            indexOf[kind.name] = prototypes.Count;
            prototypes.Add(new TreePrototype { prefab = TreePrefab(kind.name, kind.leaf, kind.colliderR, kind.pieces) });
        }
        // round Hearthvale, the artist's own (Grove.cs)
        Vector3 vale = GroveCentre(); foreach (var g in Grove) { indexOf["painted " + g.name] = prototypes.Count; prototypes.Add(new TreePrototype { prefab = PaintedTreePrefab(g.name, g.trunk) }); }
        data.treePrototypes = prototypes.ToArray();

        var size = data.size;
        var instances = new List<TreeInstance>(meta.k.Length);
        Vector3 mid = QuickCentre();
        for (int i = 0; i < meta.k.Length; i++)
        {
            if (quickVillage != null && (new Vector2(meta.x[i] - mid.x, meta.z[i] - mid.z)).sqrMagnitude > quickReach * quickReach) continue;
            if (!indexOf.TryGetValue(meta.kinds[meta.k[i]], out int proto)) continue; string his = PaintedKind(meta.kinds[meta.k[i]], meta.x[i] - vale.x, meta.z[i] - vale.z, i); if (his != null) proto = indexOf["painted " + his];
            instances.Add(new TreeInstance
            {
                position = new Vector3(meta.x[i] / size.x, 0, meta.z[i] / size.z),
                widthScale = meta.s[i], heightScale = meta.s[i],
                rotation = meta.r[i] * Mathf.Deg2Rad,
                color = new Color32(255, 255, 255, 255), lightmapColor = new Color32(255, 255, 255, 255),
                prototypeIndex = proto,
            });
        }
        data.SetTreeInstances(instances.ToArray(), true);   // true: sit each tree on the ground
        terrain.treeDistance = 250f;                        // in the Scene window; LuminarSmoothness sets it for play
        terrain.treeBillboardDistance = 250f;                // these are mesh trees, drawn whole to the tree distance
        terrain.drawTreesAndFoliage = true;
        EditorUtility.SetDirty(data);
        Debug.Log($"[Luminar] Planted {instances.Count} trees.");
    }

    static GameObject TreePrefab(string name, Color leaf, float colliderR, Piece[] pieces)
    {
        string dir = $"{WorldDir}/Generated/Trees";
        string safe = name.Replace(' ', '_');
        Material bark = Matte("Tree Bark", new Color(0.36f, 0.26f, 0.19f));
        Material leaves = Matte($"Tree Leaves {name}", leaf);
        if (name == "Dead tree") bark = Matte("Tree Bark Dead", leaf);
        bark.enableInstancing = true;
        leaves.enableInstancing = true;

        var barkParts = new List<CombineInstance>();
        var leafParts = new List<CombineInstance>();
        int seed = safe.GetHashCode();
        foreach (Piece p in pieces)
        {
            Mesh m = p.part == Part.Trunk ? PrismMesh6() : p.part == Part.Cone ? ConeMesh(7) : BlobMesh(seed++);
            var ci = new CombineInstance { mesh = m, transform = Matrix4x4.TRS(p.pos, Quaternion.Euler(p.euler), p.size) };
            (p.leaves ? leafParts : barkParts).Add(ci);
        }
        var subs = new List<CombineInstance>();
        var mats = new List<Material>();
        if (barkParts.Count > 0) { var b = new Mesh(); b.CombineMeshes(barkParts.ToArray(), true, true); subs.Add(new CombineInstance { mesh = b, transform = Matrix4x4.identity }); mats.Add(bark); }
        if (leafParts.Count > 0) { var l = new Mesh(); l.CombineMeshes(leafParts.ToArray(), true, true); subs.Add(new CombineInstance { mesh = l, transform = Matrix4x4.identity }); mats.Add(leaves); }
        var mesh = new Mesh { name = name };
        mesh.CombineMeshes(subs.ToArray(), false, false);   // one submesh per material
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        string meshPath = $"{dir}/{safe}.asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);

        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = mats.ToArray();
        // a one-level LOD group: the terrain then treats it as a mesh tree (no billboard, no Soft Occlusion shader
        // wanted, no warning), drawn until it's a speck on the screen
        // Beyond a hundred metres or so a far simpler one stands in for it, and throws no shadow
        var far = new GameObject("Far"); far.transform.SetParent(go.transform, false); far.AddComponent<MeshFilter>().sharedMesh = FarTree(name, $"{dir}/{safe} far.asset", pieces, out bool bark9, out bool leaf9); var farR = far.AddComponent<MeshRenderer>(); farR.sharedMaterials = bark9 && leaf9 ? new[] { bark, leaves } : new[] { bark9 ? bark : leaves }; farR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var lods = go.AddComponent<LODGroup>();
        lods.SetLODs(new[] { new LOD(name == "Shrub" ? 0.03f : 0.065f, new Renderer[] { renderer }), new LOD(name == "Shrub" ? 0.012f : 0.007f, new Renderer[] { farR }) });
        lods.RecalculateBounds();
        if (colliderR > 0)
        {
            var cap = go.AddComponent<CapsuleCollider>();
            cap.radius = colliderR;
            cap.height = 3f;
            cap.center = new Vector3(0, 1.5f, 0);
        }
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/{safe}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    // the same tree in a handful of facets: eight for a cluster of leaves, four for a tier of a pine
    static Mesh FarTree(string name, string path, Piece[] pieces, out bool bark, out bool leaf)
    {
        var parts = new[] { new List<CombineInstance>(), new List<CombineInstance>() }; int trunks = 0;
        foreach (Piece p in pieces) { if (p.part == Part.Trunk && trunks++ > 1) continue; parts[p.leaves ? 1 : 0].Add(new CombineInstance { mesh = p.part == Part.Trunk ? ConeMesh(3) : p.part == Part.Cone ? ConeMesh(4) : Eight(), transform = Matrix4x4.TRS(p.pos, Quaternion.Euler(p.euler), p.part == Part.Blob ? p.size * 1.12f : p.size) }); }
        bark = parts[0].Count > 0; leaf = parts[1].Count > 0; var subs = new List<CombineInstance>(); foreach (var l in parts) if (l.Count > 0) { var m = new Mesh(); m.CombineMeshes(l.ToArray(), true, true); subs.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity }); }
        var mesh = new Mesh { name = name + " far" }; mesh.CombineMeshes(subs.ToArray(), false, false); mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(mesh, path); return mesh;
    }
    static Mesh Eight()
    {
        var t = new List<Vector3>(); var ring = new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left }; for (int i = 0; i < 4; i++) { Vector3 a = ring[i], b = ring[(i + 1) % 4]; t.AddRange(new[] { a, Vector3.up, b }); t.AddRange(new[] { b, Vector3.down, a }); }
        for (int i = 0; i < t.Count; i += 3) if (Vector3.Dot(Vector3.Cross(t[i + 1] - t[i], t[i + 2] - t[i]), t[i] + t[i + 1] + t[i + 2]) < 0f) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); return Faceted(t);
    }

    // ---------- faceted primitives (every face has its own vertices, so each facet is flat-lit) ----------

    static Mesh Faceted(List<Vector3> tris)
    {
        var idx = new int[tris.Count];
        for (int i = 0; i < idx.Length; i++) idx[i] = i;
        var m = new Mesh { vertices = tris.ToArray(), triangles = idx };
        m.RecalculateNormals();
        return m;
    }

    // Six-sided trunk, base at 0, top at 1, slightly tapered. Unit radius.
    static Mesh PrismMesh6()
    {
        var t = new List<Vector3>();
        const int n = 6;
        for (int i = 0; i < n; i++)
        {
            float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
            var b0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var b1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
            var t0 = b0 * 0.75f + Vector3.up; var t1 = b1 * 0.75f + Vector3.up;
            t.AddRange(new[] { b0, t1, b1, b0, t0, t1 });
        }
        return Faceted(t);
    }

    // Cone with a base disc: base at 0, apex at 1, unit radius.
    static Mesh ConeMesh(int n)
    {
        var t = new List<Vector3>();
        var apex = Vector3.up;
        for (int i = 0; i < n; i++)
        {
            float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
            var b0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var b1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
            t.AddRange(new[] { b0, apex, b1, b0, b1, Vector3.zero });
        }
        return Faceted(t);
    }

    // Lumpy leaf cluster: an icosahedron split once (80 facets), each corner pushed in or out a little.
    static Mesh BlobMesh(int seed)
    {
        float p = (1 + Mathf.Sqrt(5)) / 2;
        var v = new List<Vector3> {
            new Vector3(-1, p, 0), new Vector3(1, p, 0), new Vector3(-1, -p, 0), new Vector3(1, -p, 0),
            new Vector3(0, -1, p), new Vector3(0, 1, p), new Vector3(0, -1, -p), new Vector3(0, 1, -p),
            new Vector3(p, 0, -1), new Vector3(p, 0, 1), new Vector3(-p, 0, -1), new Vector3(-p, 0, 1) };
        int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                    3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        var rand = new System.Random(seed);
        var bump = new Dictionary<Vector3Int, float>();
        Vector3 Corner(Vector3 a)
        {
            a = a.normalized;
            var key = Vector3Int.RoundToInt(a * 1000);
            if (!bump.TryGetValue(key, out float k)) { k = 0.86f + 0.24f * (float)rand.NextDouble(); bump[key] = k; }
            return a * k;
        }
        var tris = new List<Vector3>();
        for (int i = 0; i < f.Length; i += 3)
        {
            Vector3 a = v[f[i]], b = v[f[i + 1]], c = v[f[i + 2]];
            Vector3 ab = (a + b) / 2, bc = (b + c) / 2, ca = (c + a) / 2;
            foreach (var tri in new[] { new[] { a, ab, ca }, new[] { b, bc, ab }, new[] { c, ca, bc }, new[] { ab, bc, ca } })
            {
                // this face list already gives Cross(b - a, c - a) pointing outward, which Unity treats as the front
                tris.Add(Corner(tri[0])); tris.Add(Corner(tri[1])); tris.Add(Corner(tri[2]));
            }
        }
        return Faceted(tris);
    }
}
