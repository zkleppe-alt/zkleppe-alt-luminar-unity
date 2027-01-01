using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menu 6b: one village by itself, on the real land with the trees round it, for testing on a computer the whole realm is too much for. It's built by the same
// code as menu 6, into a scene of its own (LuminarQuick), and doesn't touch the big one. Doors down into the dungeons and back work as they do there.
public static partial class LuminarSceneBuilder
{
    static string quickVillage;             // null: the whole realm
    const float quickReach = 480f;          // metres of trees round it
    static Vector3 QuickCentre() { if (quickVillage == null) return Vector3.zero; string p = $"{WorldDir}/Villages/{quickVillage.ToLowerInvariant()}.json"; if (!File.Exists(p)) return Vector3.zero; var c = JsonUtility.FromJson<VillageLayout>(File.ReadAllText(p)).centre; return new Vector3(c[0], c[1], c[2]); }
    public static void QuickAgain(string village) => Quick(village);
    static void Quick(string village) { try { quickVillage = village; RaiseWorld(); } finally { quickVillage = null; } }

    const string QuickMenu = "Luminar/6b. Quick test: one village by itself/";
    // everything of Hearthvale's, one after another: the chapel's sanctum and the Ossuary are scenes of their own, and 6 and 6b build neither (Zak: "I probably have to load other things first?")
    [MenuItem("Luminar/6a. Build ALL of Hearthvale (sanctum, Ossuary, village)", priority = 6)]
    static void AllOfHearthvale() { BuildHearthvaleSanctum(); BuildCatacombs(); Quick("Hearthvale"); }
    [MenuItem("Luminar/6c. Build ALL of Saltmere (surf, town, ship and southern sea)", priority = 6)]
    static void AllOfSaltmere() { BuildSurfBreaks(); Quick("Saltmere"); }
    [MenuItem(QuickMenu + "Hearthvale", priority = 6)] static void QuickHearthvale() => Quick("Hearthvale");
    [MenuItem(QuickMenu + "Ironhold", priority = 6)] static void QuickIronhold() => Quick("Ironhold");
    [MenuItem(QuickMenu + "Saltmere", priority = 6)] static void QuickSaltmere() => Quick("Saltmere");
    [MenuItem(QuickMenu + "Thornwood", priority = 6)] static void QuickThornwood() => Quick("Thornwood");
    [MenuItem(QuickMenu + "Dusthaven", priority = 6)] static void QuickDusthaven() => Quick("Dusthaven");
    [MenuItem(QuickMenu + "Crystalpeak", priority = 6)] static void QuickCrystalpeak() => Quick("Crystalpeak");
    [MenuItem(QuickMenu + "Ashfield", priority = 6)] static void QuickAshfield() => Quick("Ashfield");
    [MenuItem(QuickMenu + "Stormgate", priority = 6)] static void QuickStormgate() => Quick("Stormgate");
    [MenuItem(QuickMenu + "Shadowmere", priority = 6)] static void QuickShadowmere() => Quick("Shadowmere");
    [MenuItem(QuickMenu + "Hellgate", priority = 6)] static void QuickHellgate() => Quick("Hellgate");
    [MenuItem(QuickMenu + "The Homestead and its forest", priority = 6)] static void QuickHomestead() => Quick("Homestead");
}

// The Scene window draws the realm too, whether or not the game is playing, and nothing trims it there. In the world's scenes it's kept to a few hundred metres,
// so opening the scene doesn't bring the computer to its knees. "Luminar/Scene window: see the whole realm" turns that off and on.
[InitializeOnLoad]
public static class LuminarLightView
{
    const string Key = "luminar.sceneview.whole", Item = "Luminar/Scene window: see the whole realm"; const float Far = 350f;
    static bool Whole { get => EditorPrefs.GetBool(Key, false); set => EditorPrefs.SetBool(Key, value); }
    // Play starts from the scene as it's saved, afresh, each time. Unity can be set to skip that to start sooner, but then "nothing yet" in the scripts comes back as "an empty list"
    // (the knight lost his legs to it, and the talk its words), and what was left from the last play stays about
    static void Afresh() { if (!EditorSettings.enterPlayModeOptionsEnabled) return; EditorSettings.enterPlayModeOptionsEnabled = false; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.None; Debug.Log("[Luminar] Play now starts afresh each time (Project Settings > Editor > Enter Play Mode)."); }
    // ground painted before the land's shine was put right
    static void Dull(Terrain land)
    {
        if (land == null || land.terrainData == null) return; foreach (var l in land.terrainData.terrainLayers)
        {
            var t = l != null ? l.diffuseTexture as Texture2D : null; if (t == null || !t.isReadable || !t.name.StartsWith("Ground")) continue; var px = t.GetPixels32(); if (px.Length == 0 || px[0].a == 0) continue; for (int i = 0; i < px.Length; i++) px[i].a = 0; t.SetPixels32(px); t.Apply(true); EditorUtility.SetDirty(t); AssetDatabase.SaveAssetIfDirty(t); land.terrainData.SetBaseMapDirty();
        }
    }
    // a village built before the builder was last changed: offer to build it again (once a sitting)
    static void Old(bool quick)
    {
        var near = UnityEngine.Object.FindFirstObjectByType<LuminarNear>(); string key = "luminar.asked." + LuminarNear.Newest + (quick ? "q" : "w"); if (near == null || near.built >= LuminarNear.Newest || SessionState.GetBool(key, false)) return; SessionState.SetBool(key, true);
        if (!quick) { Debug.LogWarning("[Luminar] This world was built before the last update. Run Luminar > 6 again when you have a while, to bring it up to date."); return; }
        string village = null; foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name.EndsWith(" (village)", StringComparison.Ordinal)) village = g.name.Substring(0, g.name.Length - 10); if (village == null) return;
        if (EditorUtility.DisplayDialog("Luminar", $"{village} was built before the last update, so some of the fixes aren't in it yet. Build it again now?", "Build it again", "Not now")) EditorApplication.delayCall += () => LuminarSceneBuilder.QuickAgain(village);
    }
    static LuminarLightView() { EditorApplication.delayCall += Afresh; EditorSceneManager.sceneOpened += (s, m) => Apply(); EditorApplication.delayCall += Apply; EditorApplication.playModeStateChanged += Hold; }
    // new scripts that arrive while the game is playing wait until it stops: swapping them in half way loses track of the story, the save and the talk on screen
    static bool held;
    static void Hold(PlayModeStateChange to)
    {
        if (to == PlayModeStateChange.EnteredPlayMode && !held) { held = true; EditorApplication.LockReloadAssemblies(); }
        else if (to == PlayModeStateChange.EnteredEditMode && held) { held = false; EditorApplication.UnlockReloadAssemblies(); }
    }
    [MenuItem(Item, priority = 90)] static void Toggle() { Whole = !Whole; Apply(); }
    [MenuItem(Item, true)] static bool Check() { Menu.SetChecked(Item, Whole); return true; }

    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return; string at = SceneManager.GetActiveScene().name; bool world = at == LuminarGame.World || at == LuminarGame.QuickWorld, near = world && !Whole;
        foreach (object o in SceneView.sceneViews) if (o is SceneView v) { var c = v.cameraSettings; if (near) { c.dynamicClip = false; c.nearClip = 0.1f; c.farClip = Far; } else if (!c.dynamicClip && Mathf.Approximately(c.farClip, Far)) c.dynamicClip = true; v.Repaint(); }
        var land = world ? Terrain.activeTerrain : null; Dull(land); if (land != null) { land.treeDistance = near ? 200f : 900f; land.heightmapPixelError = near ? 20f : 7f; land.basemapDistance = near ? 80f : 500f; } if (world) Old(at == LuminarGame.QuickWorld);   // how the window draws it; play sets its own (LuminarSmoothness)
    }
}
