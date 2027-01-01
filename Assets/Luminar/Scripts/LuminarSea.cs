using UnityEngine;

// The sea about Luminar, alive: a round sheet of painted water that goes along with the camera and is raised by the swell the ship rides (Shaders/LuminarSwell, LuminarSail), calm in the harbours and high out at sea.
// The flat sheet the world was built with lies still under it all for anything that asks (LuminarWaterBody), and is drawn instead if this one can't be.
[DefaultExecutionOrder(150)]
public sealed class LuminarSea : MonoBehaviour
{
    public Material water; public float level = 20f;
    public static LuminarSea Main { get; private set; }
    public readonly LuminarSail.Sky sky = new LuminarSail.Sky(); Transform sheet; Texture2D deep; Mesh mesh; AudioSource wash;
    static readonly int floorOf = Shader.PropertyToID("_SeaFloor"), boxOf = Shader.PropertyToID("_SeaBox"), timeOf = Shader.PropertyToID("_SeaTime"), ampOf = Shader.PropertyToID("_SeaAmp");

    void OnEnable() => Main = this;
    void OnDisable() { if (Main == this) Main = null; }
    void OnDestroy() { if (deep != null) Destroy(deep); if (mesh != null) Destroy(mesh); }

    // how high the water stands here, just now
    public float Surface(Vector3 p) => level + LuminarSail.Chop(p.x, -p.z, sky.t, sky.amp * LuminarSail.Damp(p.x, p.z)) + LuminarSail.Rise(p.x, -p.z, sky.t);

    void Start()
    {
        var f = LuminarSail.FloorGrid(); if (f == null || water == null || water.shader == null || !water.shader.isSupported) { enabled = false; Debug.LogWarning("[Luminar] The sea keeps still: its swell can't be drawn here."); return; }
        bool half = SystemInfo.SupportsTextureFormat(TextureFormat.RHalf); deep = new Texture2D(LuminarSail.Side, LuminarSail.Side, half ? TextureFormat.RHalf : TextureFormat.RFloat, false, true) { name = "The sea's floor", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        if (half) { var h = new ushort[f.Length]; for (int i = 0; i < h.Length; i++) h[i] = Mathf.FloatToHalf(f[i]); deep.SetPixelData(h, 0); } else deep.SetPixelData(f, 0); deep.Apply(false, true);
        float w = LuminarSail.Cell * LuminarSail.Side; Shader.SetGlobalTexture(floorOf, deep); Shader.SetGlobalVector(boxOf, new Vector4(LuminarSail.West - LuminarSail.Cell / 2f, LuminarSail.South - LuminarSail.Cell / 2f, 1f / w, 1f / w));
        mesh = Sheet(); var g = new GameObject("The Swell"); g.transform.SetParent(transform, false); g.layer = gameObject.layer; g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = water; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; sheet = g.transform; Put();
        gameObject.AddComponent<LuminarWeather>().sea = this;
        foreach (var b in FindObjectsByType<LuminarWaterBody>(FindObjectsSortMode.None)) if (b.kind == LuminarWaterBody.Kind.Sea) { var flat = b.GetComponent<MeshRenderer>(); if (flat != null) flat.enabled = false; }
        wash = gameObject.AddComponent<AudioSource>(); wash.playOnAwake = false; wash.loop = true; wash.spatialBlend = 0f; wash.volume = 0f; wash.clip = Wash();
    }

    static Mesh Sheet()
    {
        const int R = 112, N = 150; var v = new Vector3[R * N + 1]; var t = new int[(R - 1) * N * 6 + N * 3]; float r = 0.7f; int k = 1, q = 0;
        for (int i = 0; i < R; i++) { for (int j = 0; j < N; j++) { float a = (j + (i & 1) * 0.5f) / N * Mathf.PI * 2f; v[k++] = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); } r += Mathf.Max(0.62f, r * 0.068f); }
        for (int j = 0; j < N; j++) { t[q++] = 0; t[q++] = 1 + (j + 1) % N; t[q++] = 1 + j; }
        for (int i = 0; i + 1 < R; i++) for (int j = 0; j < N; j++) { int a = 1 + i * N + j, b = 1 + i * N + (j + 1) % N, c = a + N, d = b + N; t[q++] = a; t[q++] = b; t[q++] = c; t[q++] = b; t[q++] = d; t[q++] = c; }
        return new Mesh { name = "The swell", vertices = v, triangles = t, bounds = new Bounds(Vector3.zero, new Vector3(20000f, 40f, 20000f)) };
    }

    // the wash of it: soft noise that swells and falls, made once, its end running into its beginning
    static AudioClip Wash()
    {
        const int rate = 22050, n = rate * 9; var d = new float[n]; var rnd = new System.Random(4); float a = 0f, b = 0f; for (int pass = 0; pass < 2; pass++) for (int i = 0; i < n; i++) { float w = (float)rnd.NextDouble() * 2f - 1f; a += (w - a) * 0.10f; b += (a - b) * 0.25f; float u = i / (float)n * Mathf.PI * 2f; d[i] = b * (0.55f + 0.28f * Mathf.Sin(u * 2f) + 0.17f * Mathf.Sin(u * 3f + 1f)) * 2.2f; }
        for (int i = 0; i < 2000; i++) { float k = i / 2000f; d[i] = d[i] * k + d[n - 2000 + i] * (1f - k); } int m = n - 2000; var o = new float[m]; System.Array.Copy(d, o, m); var c = AudioClip.Create("The sea", m, 1, rate, false); c.SetData(o, 0); return c;
    }

    void Update()
    {
        float dt = Time.deltaTime; sky.atSea = LuminarShip.Aboard != null; if (LuminarVillageClock.Main != null) sky.hour = LuminarVillageClock.Main.Fraction * 24f; if (dt > 0f) sky.Tick(Mathf.Min(dt, 0.1f)); if (wash == null) return; var k = LuminarKnight.Main; float near = 0f;
        if (k != null && !LuminarKnight.Diving) { Vector3 p = k.transform.position; float g = 99f; for (int i = 0; i < 8; i++) { Vector3 q = Quaternion.Euler(0, i * 45f, 0) * Vector3.forward; if (LuminarSail.Ground(p.x + q.x * 22f, p.z + q.z * 22f) < -1f && p.y < level + 14f && p.z < 1240f) { g = 22f; break; } } near = g < 30f ? 0.22f : 0f; if (LuminarShip.Aboard != null) near = 0.24f + Mathf.Min(0.26f, LuminarShip.Aboard.Speed * 0.026f) + 0.16f * Mathf.Clamp01(sky.amp - 1.35f); }
        wash.volume = Mathf.MoveTowards(wash.volume, near * LuminarSounds.Effects, dt * 0.25f); if (wash.volume > 0.001f != wash.isPlaying) { if (wash.isPlaying) wash.Pause(); else wash.Play(); }
    }
    void LateUpdate() => Put();
    void Put()
    {
        var cam = Camera.main; if (cam != null && sheet != null) { Vector3 c = cam.transform.position; sheet.position = new Vector3(c.x, level, c.z); } Shader.SetGlobalFloat(timeOf, (float)(sky.t % 36000.0)); Shader.SetGlobalFloat(ampOf, sky.amp);
    }
}
