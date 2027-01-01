using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// How much the computer is asked to draw. Five levels, from Lightest (for testing on a computer that struggles) to Full (as the finished game should
// look), and Auto, which watches how fast the game is running and moves between them by itself. F8 goes round them; the menu's System page has them too.
// It makes itself in every scene when play begins, so no scene has to be built again for it. Nothing it changes is kept: the project's own settings are
// put back when play stops. When the game is nearer done: raise Start and Ceiling, or make Full the first choice.
[DefaultExecutionOrder(-400)]
public sealed class LuminarSmoothness : MonoBehaviour
{
    public struct Level { public string name; public float reach, view, scale, shadows, trees, ground, blend, detail; }
    // reach: how far things are drawn, of their full distance; view: metres to where the haze closes; scale: how finely it's drawn before it's stretched to the
    // window (words and buttons stay sharp); shadows: metres; trees: metres; ground: coarseness of the land; blend: metres of full ground paint; detail: how soon trees turn into pictures
    // (the trees end where the haze is four fifths closed, so none is seen to spring up)
    public static readonly Level[] Levels =
    {
        new Level { name = "Lightest", reach = 0.25f, view = 200f, scale = 0.55f, shadows = 0f, trees = 165f, ground = 28f, blend = 40f, detail = 0.5f },
        new Level { name = "Light", reach = 0.35f, view = 320f, scale = 0.7f, shadows = 24f, trees = 270f, ground = 20f, blend = 80f, detail = 0.65f },
        new Level { name = "Middling", reach = 0.55f, view = 620f, scale = 0.85f, shadows = 35f, trees = 500f, ground = 14f, blend = 160f, detail = 0.85f },
        new Level { name = "High", reach = 0.8f, view = 1800f, scale = 1f, shadows = 50f, trees = 650f, ground = 9f, blend = 320f, detail = 1f },
        new Level { name = "Full", reach = 1f, view = 0f, scale = 1f, shadows = 0f, trees = 900f, ground = 7f, blend = 500f, detail = 1f },   // everything as it's set in the project
    };
    const int Start0 = 1, Ceiling = 3;     // where Auto begins, and the highest it goes by itself
    const float Slow = 29f, Quick = 54f;   // frames a second: below the one it draws less, above the other for a good while, more

    public static LuminarSmoothness Current { get; private set; }
    public static int Choice { get => Mathf.Clamp(PlayerPrefs.GetInt("luminar.smooth", -1), -1, Levels.Length - 1); set { PlayerPrefs.SetInt("luminar.smooth", value); if (Current != null) Current.Chosen(); } }   // -1: Auto
    public static string ChoiceName(int c) => c < 0 ? "Auto" : Levels[c].name;
    public static int Now { get; private set; } = Start0;
    public static float Reach => Current == null ? 1f : Levels[Now].reach;
    public static float View => Current == null || Levels[Now].view <= 0f ? 1e6f : Levels[Now].view;
    public static bool Light => Current != null && Now <= 1;   // go easy: on the cloth, too
    static float atSea; public static float AtSea { get => atSea; set { if (atSea == value) return; atSea = value; if (Current != null) Current.Set(Now); } }   // aboard ship he sees further, whatever the level: there's little out there to draw, and the isles are far apart
    public static int Turn { get; private set; }   // goes up each time the level changes

    int ceiling = Ceiling, frames, good, patience = 15; float time, settle, fps; bool showAlways; LuminarSpeedReport report; float step0;
    // as they were
    UniversalRenderPipelineAsset urp; float scale0, shadow0, lod0; int casc0, msaa0, rate0, sync0; bool hdr0; readonly List<ScriptableRendererFeature> resting = new List<ScriptableRendererFeature>();
    Camera cam; float far0, fogA0, fogB0; bool post0, world, old; Light sun; LightShadows sun0; Terrain land;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Make() { if (Current != null) return; Now = Start0; Turn = 0; var go = new GameObject("Smoothness"); DontDestroyOnLoad(go); go.AddComponent<LuminarSmoothness>().report = go.AddComponent<LuminarSpeedReport>(); }

    void Awake()
    {
        Current = this; urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; lod0 = QualitySettings.lodBias; rate0 = Application.targetFrameRate; sync0 = QualitySettings.vSyncCount; step0 = Time.maximumDeltaTime;
        if (urp != null) { scale0 = urp.renderScale; shadow0 = urp.shadowDistance; casc0 = urp.shadowCascadeCount; msaa0 = urp.msaaSampleCount; hdr0 = urp.supportsHDR; }
        SceneManager.sceneLoaded += Entered; Now = Choice < 0 ? Start0 : Choice;
    }
    void OnEnable() { if (Current == null) Current = this; }
    void OnDestroy() { if (Current != this) return; SceneManager.sceneLoaded -= Entered; PutBack(); Current = null; }
    void OnApplicationQuit() => PutBack();

    // a scene has opened (its things are awake, but haven't started: the fog zones will learn the haze as it's set here)
    void Entered(Scene s, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return; cam = Camera.main; land = Terrain.activeTerrain; var nf = FindFirstObjectByType<LuminarNear>(); world = land != null && nf != null; old = nf != null && nf.built < LuminarNear.Newest; if (cam != null) { far0 = cam.farClipPlane; post0 = cam.GetUniversalAdditionalCameraData().renderPostProcessing; }
        fogA0 = RenderSettings.fogStartDistance; fogB0 = RenderSettings.fogEndDistance; sun = RenderSettings.sun; if (sun == null) foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
        if (sun != null) sun0 = sun.shadows; ceiling = Ceiling; patience = 15; Set(Now); settle = 12f;
    }
    void Chosen() { ceiling = Ceiling; good = 0; settle = 3f; Set(Choice < 0 ? Mathf.Min(Now, Ceiling) : Choice); }

    void Set(int to)
    {
        Now = Mathf.Clamp(to, 0, Levels.Length - 1); var l = Levels[Now]; bool full = Now == Levels.Length - 1, light = Now <= 1; Turn++;
        if (urp != null)
        {
            urp.renderScale = full ? scale0 : Mathf.Min(scale0, l.scale); urp.shadowDistance = full ? shadow0 : l.shadows <= 0f ? 1f : Mathf.Min(shadow0, l.shadows); urp.shadowCascadeCount = full ? casc0 : Mathf.Min(casc0, Now <= 2 ? 1 : 2); urp.msaaSampleCount = full ? msaa0 : Mathf.Min(msaa0, Now <= 2 ? 1 : 2); urp.supportsHDR = hdr0 && !light; Rest(Now <= 2);
        }
        QualitySettings.lodBias = full ? lod0 : Mathf.Min(lod0, l.detail); Shader.SetGlobalFloat(treeLod, QualitySettings.lodBias); Shader.SetGlobalFloat(treeEnd, world ? l.trees : 0f); if (full) { Application.targetFrameRate = rate0; QualitySettings.vSyncCount = sync0; } else { QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; }   // sixty is plenty, and it keeps the computer cool
        Time.maximumDeltaTime = full ? step0 : Mathf.Min(step0, 0.1f);   // when a frame is slow, no more than five steps of physics in the next, or each slow frame makes the next one slower
        if (sun != null) sun.shadows = full || Now == 3 ? sun0 : l.shadows <= 0f ? LightShadows.None : sun0 == LightShadows.None ? sun0 : LightShadows.Hard;
        if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = post0 && !light;
        if (!world) return;
        if (cam != null) cam.farClipPlane = full ? far0 : Mathf.Min(atSea > 0f ? Mathf.Max(far0, atSea) : far0, Mathf.Max(l.view, atSea)); Haze();
        if (land != null) { land.treeDistance = l.trees; land.treeBillboardDistance = l.trees; land.heightmapPixelError = l.ground; land.basemapDistance = l.blend; land.shadowCastingMode = Now <= 2 ? ShadowCastingMode.Off : ShadowCastingMode.On; }
    }
    static readonly int treeLod = Shader.PropertyToID("_LuminarLod"), treeEnd = Shader.PropertyToID("_LuminarTrees"), hazeOf = Shader.PropertyToID("_LuminarHaze"), sunOf = Shader.PropertyToID("_LuminarSun");
    // the sky's horizon takes the haze's colour, whatever it is just now (Shaders/LuminarSky)
    void Sky() { Color c = QualitySettings.activeColorSpace == ColorSpace.Linear ? RenderSettings.fogColor.linear : RenderSettings.fogColor; Shader.SetGlobalVector(hazeOf, new Vector4(c.r, c.g, c.b, 1f)); Vector3 s = sun != null ? -sun.transform.forward : Vector3.up; Shader.SetGlobalVector(sunOf, new Vector4(s.x, s.y, s.z, sun != null ? 1f : 0f)); }
    // the haze closes just before the view ends, so nothing is seen to be cut off
    public static float Close = 1e6f;   // mist at sea shuts the view in to this many metres (LuminarWeather)
    void Haze() { if (!world || LuminarFogZone.Holding || LuminarKnight.Diving) return; float v = Levels[Now].view; bool full = v <= 0f; if (!full && v < atSea) v = atSea; float a = full ? fogA0 : Mathf.Min(fogA0, v * 0.3f), b = full ? fogB0 : Mathf.Min(fogB0, v * 0.94f); if (b > Close) { b = Close; a = Mathf.Min(a, Close * 0.06f); } if (Mathf.Abs(RenderSettings.fogEndDistance - b) > 0.5f || Mathf.Abs(RenderSettings.fogStartDistance - a) > 0.5f) { RenderSettings.fogStartDistance = a; RenderSettings.fogEndDistance = b; } }

    // the renderer's extras (the soft shading in corners, SSAO, costs the most of them)
    static readonly System.Reflection.FieldInfo rendererList = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    void Rest(bool on)
    {
        if (!on) { foreach (var f in resting) if (f != null) f.SetActive(true); resting.Clear(); return; }
        if (resting.Count > 0 || rendererList == null || !(rendererList.GetValue(urp) is ScriptableRendererData[] all)) return;
        foreach (var d in all) if (d != null) foreach (var f in d.rendererFeatures) if (f != null && f.isActive && f.GetType().Name.Contains("AmbientOcclusion")) { f.SetActive(false); resting.Add(f); }
    }
    void PutBack()
    {
        if (urp != null) { Rest(false); urp.renderScale = scale0; urp.shadowDistance = shadow0; urp.shadowCascadeCount = casc0; urp.msaaSampleCount = msaa0; urp.supportsHDR = hdr0; }
        QualitySettings.lodBias = lod0; Shader.SetGlobalFloat(treeLod, 0f); Shader.SetGlobalFloat(treeEnd, 0f); Shader.SetGlobalVector(hazeOf, Vector4.zero); Shader.SetGlobalVector(sunOf, Vector4.zero); QualitySettings.vSyncCount = sync0; Application.targetFrameRate = rate0; Time.maximumDeltaTime = step0;
    }

    void Update()
    {
        var k = Keyboard.current; if (k != null && k.f8Key.wasPressedThisFrame) { if (k.shiftKey.isPressed) showAlways = !showAlways; else { Choice = Choice >= Levels.Length - 1 ? -1 : Choice + 1; shown = Time.unscaledTime + 4f; } }
        Sky(); Haze(); float dt = Time.unscaledDeltaTime; if (dt > 1.5f || !Application.isFocused || LuminarMenu.IsOpen) { frames = 0; time = 0f; return; }   // a hitch while something loads isn't slowness
        if (settle > 0f) { settle -= dt; frames = 0; time = 0f; return; }
        frames++; time += dt; if (time < 2f) return; fps = frames / time; frames = 0; time = 0f; if (fps < 20f && Now == 0 && report != null) report.Once(); if (Choice >= 0) return;
        if (fps < Slow) { good = 0; if (Now > 0) { ceiling = Mathf.Min(ceiling, Now - 1); patience = Mathf.Min(120, patience * 2); settle = 3f; Set(Now - 1); } }   // what was too much once isn't tried again for a while, and longer each time
        else if (fps > Quick && Now < Ceiling && atSea <= 0f) { if (++good >= (Now < ceiling ? 4 : patience)) { good = 0; settle = 3f; ceiling = Mathf.Max(ceiling, Now + 1); Set(Now + 1); } } else good = 0;
    }

    float shown = 12f; GUIStyle style;
    void OnGUI()
    {
        if (!(Application.isEditor || showAlways) && Time.unscaledTime > shown) return; if (LuminarMenu.IsOpen) return; if (style == null) { style = new GUIStyle(GUI.skin.label) { fontSize = 13 }; style.normal.textColor = new Color(1f, 1f, 1f, 0.75f); }
        if (old && Application.isEditor) GUI.Label(new Rect(12, Screen.height - 46, 900, 22), "This world was built before the last update: press Stop, then run Luminar > 6b (or 6) again.", style);
        GUI.Label(new Rect(12, Screen.height - 26, 620, 22), $"{(fps > 0f ? Mathf.RoundToInt(fps) + " frames a second" : "measuring")} · drawing: {ChoiceName(Choice)}{(Choice < 0 ? $" ({Levels[Now].name})" : "")} · F8 to change · F7 speed report", style);
    }
}
