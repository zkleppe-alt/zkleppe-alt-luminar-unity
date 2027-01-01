using UnityEngine;
using S = LuminarSail;

// The weather out at sea: cloud drawing over, a blow with its dark sky and its rain, and the mist that comes down on the water (the phone's look.js hour() and game.js pour()). What the weather is, and when it turns, is LuminarSail.Sky;
// here it's only shown. It belongs to the sea: it thins away when he goes ashore. Also the two places where the swell stands up for a board, drawn from the same shape that lifts the ship (LuminarSail.Rise).
[DefaultExecutionOrder(40)]
public sealed class LuminarWeather : MonoBehaviour
{
    public LuminarSea sea; float here; bool held; Color haze0, up0, mid0, low0; static readonly int cloudOf = Shader.PropertyToID("_LuminarCloud");
    static Color H(int h) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f); static readonly Color Blow = H(0x98a8b0), Mist = H(0xdfe6e6), Over = H(0x586878);
    public static float Rain { get; private set; } public static bool Thick => Main != null && Main.shownFog > 0.45f; static LuminarWeather Main; float shownFog, rumble = 9f;

    void OnEnable() => Main = this;
    void OnDisable() { if (held) PutBack(); Rain = 0f; LuminarSmoothness.Close = 1e6f; Shader.SetGlobalVector(cloudOf, Vector4.zero); if (LuminarVillageClock.Main != null) LuminarVillageClock.Main.dim = 1f; if (Main == this) Main = null; }
    void OnDestroy() { if (drops != null) Destroy(drops); if (wet != null) Destroy(wet); foreach (var r in rollers) if (r != null) { Destroy(r.sharedMaterial); } if (roller != null) Destroy(roller); }
    void PutBack() { held = false; RenderSettings.fogColor = haze0; RenderSettings.ambientSkyColor = up0; RenderSettings.ambientEquatorColor = mid0; RenderSettings.ambientGroundColor = low0; }

    void Update()
    {
        if (sea == null) return; var sky = sea.sky; float dt = Time.deltaTime; here = Mathf.MoveTowards(here, LuminarShip.Aboard != null ? 1f : 0f, dt / 4f); Rollers();
        float cloud = sky.cloud * here, fog = sky.fog * here, d = Mathf.Max(0f, cloud * cloud - 0.12f), blow = S.Smooth(0.55f, 0.95f, cloud), gloom = blow * (1f - fog), m = Mathf.Clamp01(0.55f * d + 0.35f * blow); shownFog = fog; bool on = m > 0.002f || fog > 0.002f, mine = !LuminarFogZone.Holding && !LuminarKnight.Diving;
        if (!on || !mine) { if (held && mine) PutBack(); if (!mine) held = false; Rain = 0f; if (drops != null) pour.enabled = false; LuminarSmoothness.Close = 1e6f; Shader.SetGlobalVector(cloudOf, Vector4.zero); if (LuminarVillageClock.Main != null) LuminarVillageClock.Main.dim = 1f; return; }
        if (!held) { held = true; haze0 = RenderSettings.fogColor; up0 = RenderSettings.ambientSkyColor; mid0 = RenderSettings.ambientEquatorColor; low0 = RenderSettings.ambientGroundColor; }
        bool night = LuminarVillageClock.Main != null && LuminarVillageClock.Main.Night; float lum = night ? 0.5f : 1f; Color Grey(Color c) => new Color(c.r * lum, c.g * lum, c.b * lum); RenderSettings.fogColor = Color.Lerp(Color.Lerp(haze0, Grey(Blow), m * 0.9f), Grey(Mist), fog * 0.85f);
        float k = (1f - 0.30f * blow) * (1f - 0.08f * fog); RenderSettings.ambientSkyColor = Color.Lerp(up0, Grey(Blow), 0.6f * m + 0.4f * fog) * k; RenderSettings.ambientEquatorColor = Color.Lerp(mid0, Grey(Blow), 0.6f * m + 0.4f * fog) * k; RenderSettings.ambientGroundColor = low0 * k;
        if (LuminarVillageClock.Main != null) LuminarVillageClock.Main.dim = (1f - 0.55f * d) * (1f - 0.45f * fog); LuminarSmoothness.Close = fog > 0.01f ? Mathf.Lerp(1700f, 190f, Mathf.Pow(fog, 0.55f)) : blow > 0.01f ? Mathf.Lerp(1700f, 1000f, blow) : 1e6f;
        Shader.SetGlobalVector(cloudOf, new Vector4(0.10f + 0.62f * cloud, gloom, fog, Mathf.Max(m, fog * 0.7f))); Rain = gloom; Pour(dt, gloom, sky.dir);
        if (gloom > 0.7f && (rumble -= dt) < 0f) { rumble = 9f + Random.value * 14f; LuminarHuntSound.Play("boom", 0.10f + 0.10f * Random.value); }   // thunder, a long way off
    }

    // ---------- rain ---------- a box of it goes along with the eye
    const int N = 420; Vector3[] at, line; Mesh drops; MeshRenderer pour; Material wet;
    void Pour(float dt, float a, float dir)
    {
        bool on = a > 0.5f && !LuminarShip.Below; if (!on) { if (pour != null) pour.enabled = false; return; } var cam = Camera.main; if (cam == null) return;
        if (drops == null)
        {
            at = new Vector3[N]; line = new Vector3[N * 2]; var ix = new int[N * 2]; for (int i = 0; i < N; i++) at[i] = new Vector3(Random.value * 44f - 22f, Random.value * 20f, Random.value * 44f - 22f); for (int i = 0; i < N * 2; i++) ix[i] = i; drops = new Mesh { name = "Rain" }; drops.MarkDynamic(); drops.vertices = line; drops.SetIndices(ix, MeshTopology.Lines, 0); drops.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
            var g = new GameObject("Rain"); g.transform.SetParent(transform, false); g.transform.position = Vector3.zero; g.AddComponent<MeshFilter>().sharedMesh = drops; pour = g.AddComponent<MeshRenderer>(); wet = new Material(Shader.Find("Sprites/Default")); wet.renderQueue = 3100; pour.sharedMaterial = wet; pour.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        pour.enabled = true; wet.color = new Color(0.875f, 0.918f, 0.949f, (a - 0.5f) * 0.7f); float wx = Mathf.Sin(dir) * 7f, wz = -Mathf.Cos(dir) * 7f; Vector3 c = cam.transform.position; float M(float v) => Mathf.Repeat(v + 22f, 44f) - 22f;
        for (int i = 0; i < N; i++) { var q = at[i]; q.y -= 24f * dt; q.x = Mathf.Repeat(q.x + wx * dt, 44f); q.z = Mathf.Repeat(q.z + wz * dt, 44f); if (q.y < 0f) q.y += 20f; at[i] = q; var p = new Vector3(c.x + M(q.x - c.x), c.y - 9f + q.y, c.z + M(q.z - c.z)); line[i * 2] = p; line[i * 2 + 1] = new Vector3(p.x - wx * 0.035f, p.y + 0.84f, p.z - wz * 0.035f); } drops.vertices = line;
    }

    // ---------- the two sea breaks ----------
    Mesh roller; MeshRenderer[] rollers = new MeshRenderer[0]; bool tried; const int NX = 72, NZ = 16;
    void Rollers()
    {
        if (!tried)
        {
            tried = true; var sh = Resources.Load<Shader>("Shaders/LuminarBreaker"); if (sh == null || !sh.isSupported) return; var v = new Vector3[3 * (NX + 1) * (NZ + 1)]; var ph = new Vector2[v.Length]; var t = new int[3 * NX * NZ * 6]; int o = 0, q = 0;
            for (int w = 0; w < 3; w++) for (int j = 0; j <= NZ; j++) for (int i = 0; i <= NX; i++) { v[o] = new Vector3(i / (float)NX * 2f - 1f, 0f, j / (float)NZ * 2f - 1f); ph[o] = new Vector2(w / 3f, 0f); if (i < NX && j < NZ) { t[q++] = o; t[q++] = o + 1; t[q++] = o + NX + 1; t[q++] = o + 1; t[q++] = o + NX + 2; t[q++] = o + NX + 1; } o++; }
            roller = new Mesh { name = "A sea break", vertices = v, uv = ph, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 400f) }; rollers = new MeshRenderer[S.Breaks.Length]; for (int i = 0; i < rollers.Length; i++) { var b = S.Breaks[i]; var g = new GameObject(b.name + " (the waves)"); g.transform.SetParent(transform, false); g.transform.position = new Vector3(b.x, sea.level, -b.z); g.AddComponent<MeshFilter>().sharedMesh = roller; var m = new Material(sh); m.SetVector("_Way", new Vector4(b.dx, b.dz, 0f, 0f)); m.SetVector("_Size", new Vector4(b.h, b.w, b.r, S.Roll)); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.enabled = false; rollers[i] = r; }
        }
        var cam = Camera.main; if (cam == null) return; for (int i = 0; i < rollers.Length; i++) { Vector3 d = rollers[i].transform.position - cam.transform.position; bool near = d.x * d.x + d.z * d.z < 900f * 900f; if (rollers[i].enabled != near) rollers[i].enabled = near; }
    }
}
