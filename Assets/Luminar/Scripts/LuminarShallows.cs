using UnityEngine;
using UnityEngine.SceneManagement;

// Tells the water how high the land lies under it (Shaders/LuminarPaintedWater, LuminarSwell), so it's clear where it's shallow. The land's own heights are used, as the computer already has them: nothing is made or kept.
public static class LuminarShallows
{
    static readonly int heights = Shader.PropertyToID("_LandHeights"), box = Shader.PropertyToID("_LandBox"), up = Shader.PropertyToID("_LandUp");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin() { Tell(); SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; }
    static void Loaded(Scene s, LoadSceneMode m) => Tell();
    public static void Tell()
    {
        var land = Terrain.activeTerrain; var d = land != null ? land.terrainData : null; var t = d != null ? d.heightmapTexture : null; if (t == null) { Shader.SetGlobalVector(box, Vector4.zero); return; }
        Vector3 at = land.transform.position, size = d.size; float most = size.y * 65535f / 32766f;   // (Unity keeps heights in the lower half of what the picture can hold)
        bool two = t.format == RenderTextureFormat.RG16;   // on a machine that can't draw into sixteen bits of red, they're split between red and green
        t.filterMode = two ? FilterMode.Point : FilterMode.Bilinear; Shader.SetGlobalTexture(heights, t); Shader.SetGlobalVector(box, new Vector4(1f / size.x, 1f / size.z, at.x, at.z));
        Shader.SetGlobalVector(up, new Vector4(two ? most / 257f : most, two ? most * 256f / 257f : 0f, 0.5f / t.width, at.y));
    }
}
