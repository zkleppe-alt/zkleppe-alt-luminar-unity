using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// The last step of building the world: make it light enough to run. The villages are put together from thousands of small blocks, and each one is a
// separate thing for the computer to draw. Whatever never moves, and that no script holds on to, is joined into a few large pieces, by colour and by
// place, and by how large it is (so the small things can stop being drawn long before the houses do). Colliders stay just as they were.
// LuminarNear does the rest while it plays.
public static partial class LuminarSceneBuilder
{
    // Two blocks of different stuff that end in the very same plane flicker through each other as he walks (a floor let into a footing, a beam flush with its wall).
    // So every plain block is drawn a hair bigger than it is, by its stuff, and a thin one a hair more than a thick one: which of the two is seen is settled, and no gap opens anywhere.
    static Matrix4x4 Apart(MeshFilter f, Material m, Dictionary<Material, int> stuffs)
    {
        Matrix4x4 at = f.transform.localToWorldMatrix; if (f.sharedMesh.vertexCount != 24 || !f.sharedMesh.name.StartsWith("Cube", StringComparison.Ordinal)) return at;
        if (!stuffs.TryGetValue(m, out int n)) stuffs[m] = n = stuffs.Count; Vector3 s = f.transform.lossyScale; s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)); float least = Mathf.Min(s.x, Mathf.Min(s.y, s.z)); if (least < 0.004f) return at;
        float more = 2f * (0.0006f * (n % 5) + (least < 0.2f ? 0.003f : 0f)); return at * Matrix4x4.Scale(new Vector3(1f + more / s.x, 1f + more / s.y, 1f + more / s.z));
    }

    static void Smooth(string name)
    {
        Scene scene = SceneManager.GetActiveScene(); string folder = $"{WorldDir}/Generated", path = $"{folder}/{name} joined.asset"; EnsureFolder(folder);
        // everything a script points at might be moved, hidden or lit by it: leave all that alone
        // (a script on a whole village, or one that only keeps a village's place, isn't going to move it: more than forty pieces under it says so)
        var held = new HashSet<Transform>(); void Hold(Transform t, bool toggles) { if (t != null && (toggles || t.GetComponentsInChildren<MeshRenderer>(true).Length <= 40)) held.Add(t); }
        foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m == null) continue; if (!(m is LuminarPlace)) Hold(m.transform, m is LuminarFlagShow || m is LuminarFlagSwitch); var so = new SerializedObject(m); var p = so.GetIterator();
            while (p.NextVisible(true)) { if (p.propertyType != SerializedPropertyType.ObjectReference) continue; if (p.objectReferenceValue is GameObject g) Hold(g.transform, true); else if (p.objectReferenceValue is Component c) Hold(c.transform, false); }
        }
        // anyone who goes about, whole, however many pieces he's made of (the knight has more than forty: his belt was taken for part of the village and left standing by the bridge)
        foreach (var w in Object.FindObjectsByType<LuminarRig>(FindObjectsInactive.Include, FindObjectsSortMode.None)) held.Add(w.transform); foreach (var w in Object.FindObjectsByType<CharacterController>(FindObjectsInactive.Include, FindObjectsSortMode.None)) held.Add(w.transform); foreach (var w in Object.FindObjectsByType<LuminarFolk>(FindObjectsInactive.Include, FindObjectsSortMode.None)) held.Add(w.transform);
        foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None)) held.Add(a.transform); foreach (var b in Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None)) held.Add(b.transform);

        var stuffs = new Dictionary<Material, int>();
        var groups = new Dictionary<(Material, int, int, int, int, bool), List<(CombineInstance ci, int points)>>(); var gone = new List<MeshRenderer>(); int left = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null || !r.enabled || !f.sharedMesh.isReadable || r.transform.localToWorldMatrix.determinant <= 0f || r.GetComponentInParent<LODGroup>() != null || r.GetComponentInParent<LuminarSea>() != null) { left++; continue; }
            bool mine = false; for (var t = r.transform; t != null && !mine; t = t.parent) mine = held.Contains(t); if (mine) { left++; continue; } var mats = r.sharedMaterials; if (mats.Length == 0 || mats.Any(m => m == null || m.renderQueue >= 3000)) { left++; continue; }   // clear things are drawn back to front, one by one
            // ('Inside': what stands in a house. It needn't be drawn until he is by the house, and casts no shadow)
            Bounds b = r.bounds; float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)); int kind = r.name.StartsWith("Inside ", StringComparison.Ordinal) ? 3 : size < 1.6f || r.name.StartsWith("Wild ", StringComparison.Ordinal) ? 0 : size < 5.5f ? 1 : 2; float cell = kind == 0 ? 32f : kind == 1 ? 48f : kind == 3 ? 16f : 80f; int x = Mathf.FloorToInt(b.center.x / cell), z = Mathf.FloorToInt(b.center.z / cell);
            for (int s = 0; s < f.sharedMesh.subMeshCount; s++)
            {
                var key = (mats[Mathf.Min(s, mats.Length - 1)], kind, x, z, r.gameObject.layer, r.shadowCastingMode != ShadowCastingMode.Off); if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<(CombineInstance, int)>(); list.Add((new CombineInstance { mesh = f.sharedMesh, subMeshIndex = s, transform = Apart(f, key.Item1, stuffs) }, f.sharedMesh.vertexCount));
            }
            gone.Add(r);
        }
        AssetDatabase.DeleteAsset(path); Transform root = new GameObject("Joined (what never moves)").transform; bool first = true; int made = 0; string[] kinds = { "small", "middling", "large", "inside" };
        foreach (var g in groups)
        {
            for (int at = 0; at < g.Value.Count;)
            {
                var take = new List<CombineInstance>(); int points = 0; while (at < g.Value.Count && (take.Count == 0 || points + g.Value[at].points < 200000)) { take.Add(g.Value[at].ci); points += g.Value[at].points; at++; }
                var mesh = new Mesh { name = $"Joined {made} {kinds[g.Key.Item2]}", indexFormat = points > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.CombineMeshes(take.ToArray(), true, true); mesh.RecalculateBounds(); MeshUtility.Optimize(mesh); if (first) AssetDatabase.CreateAsset(mesh, path); else AssetDatabase.AddObjectToAsset(mesh, path); first = false;
                var go = new GameObject(mesh.name); go.transform.SetParent(root, false); go.layer = g.Key.Item5; go.isStatic = true; go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = g.Key.Item1; r.shadowCastingMode = g.Key.Item6 && g.Key.Item2 > 0 && g.Key.Item2 < 3 ? ShadowCastingMode.On : ShadowCastingMode.Off; made++;
            }
        }
        foreach (var r in gone) { var f = r.GetComponent<MeshFilter>(); if (PrefabUtility.IsPartOfPrefabInstance(r.gameObject)) { r.enabled = false; continue; } Object.DestroyImmediate(r); Object.DestroyImmediate(f); }
        AssetDatabase.SaveAssets(); new GameObject("Near and Far").AddComponent<LuminarNear>().built = LuminarNear.Newest; Debug.Log($"[Luminar] {gone.Count} pieces of the realm joined into {made}; {left} left as they are, for they move or a script holds them.");
    }
}
