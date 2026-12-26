using System.Collections.Generic;
using UnityEngine;

// The forge's weapons: eight kinds, three shapes of each, in four parts (blade or head by its metal; guard, wrap and pommel plain or
// decorated), the very ones the phone draws. Resources/Forge/arms.bytes, written by Tools/art/homestead.js out of Web/forge/arms.js.
// The grip is at the middle, the weapon stands up +y. A first set to try the forge with, not the last word on how they look.
public static class LuminarForgeArt
{
    static Dictionary<string, Mesh> meshes; static readonly Material[] metals = new Material[5]; static Material trim;
    static Mesh MeshOf(string name)
    {
        if (meshes == null) { meshes = new Dictionary<string, Mesh>(); var a = Resources.Load<TextAsset>("Forge/arms"); if (a == null) Debug.LogWarning("[Luminar] Resources/Forge/arms.bytes is missing: forged weapons won't be seen."); else LuminarHomesteadArt.Meshes(a, meshes); }
        return meshes.TryGetValue(name, out var m) ? m : null;
    }
    static Material Shiny(float smooth, float metal) { var m = new Material(LuminarHuntArt.Painted); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth); if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal); return m; }
    static readonly float[] Polish = { 0.12f, 0.2f, 0.45f, 0.65f, 0.78f };
    static Material Metal(ForgeTier t) { int i = (int)t; if (metals[i] == null) { metals[i] = Shiny(Polish[i], i < 2 ? 0f : 0.35f); if (i == 4) Lit(metals[i], new Color(0.42f, 0.62f, 0.95f) * 0.9f); } return metals[i]; }
    static void Lit(Material m, Color c) { m.EnableKeyword("_EMISSION"); if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", LuminarHuntArt.Painted.mainTexture); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c); }
    static Material stone; public static Material LightStone { get { if (stone == null) { stone = Shiny(0.6f, 0f); Lit(stone, new Color(0.6f, 0.82f, 1.15f) * 1.9f); } return stone; } }
    static Material Trim { get { if (trim == null) trim = Shiny(0.5f, 0.3f); return trim; } }

    public static GameObject Make(string id, ForgeTier tier, ForgeLook look, Transform under)
    {
        var g = new GameObject("Forged " + id); g.transform.SetParent(under, false); string at = $"arm:{id}:";
        void Part(string name, string key, Material m) { var mesh = MeshOf(at + key); if (mesh != null) LuminarHuntArt.Put(name, g.transform, mesh, m); }
        Part("Blade", $"b:{look.Shape}:{(int)tier}", Metal(tier)); Part("Guard", $"g:{look.Shape}:{(look.Guard ? 1 : 0)}", Trim); Part("Wrap", $"w:0:{(look.Wrap ? 1 : 0)}", null); Part("Pommel", $"p:{look.Shape}:{(look.Pommel ? 1 : 0)}", Trim); return g;
    }
    public static Bounds Size(GameObject arm) { var b = new Bounds(); bool any = false; foreach (var f in arm.GetComponentsInChildren<MeshFilter>()) { if (f.sharedMesh == null) continue; if (any) b.Encapsulate(f.sharedMesh.bounds); else b = f.sharedMesh.bounds; any = true; } return b; }
}
