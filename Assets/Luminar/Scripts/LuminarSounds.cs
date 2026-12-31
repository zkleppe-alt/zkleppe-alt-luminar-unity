using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// The world's music and its sounds, as the 3D browser game has them (its sound.js): the very recordings and the very effects, played out to files by Tools/audio/world.py (Resources/World). A tune for each
// kind of place, one fading across another and each picking up where it was left; the guardian's while it fights; steps by what's underfoot, blows, the shield, hurts, doors, coins, a level gained;
// and round him the wind, birds by day, crickets by night, a town's murmur with its hammers and laughter, a river near by, a hearth. It makes itself in every scene, so nothing needs building again.
// A place with music of its own (the lists, the surf, the Homestead, a bard close by, the opening book) has the floor: this one stands back.
public sealed class LuminarSounds : MonoBehaviour
{
    [System.Serializable] class Levels { public string[] names; public float[] levels; }
    static LuminarSounds one; static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); static readonly Dictionary<string, float> loud = new Dictionary<string, float>();
    public static float Music { get => PlayerPrefs.GetFloat("luminar.vol.music", 0.8f); set => PlayerPrefs.SetFloat("luminar.vol.music", value); }
    public static float Effects { get => effects < 0f ? effects = PlayerPrefs.GetFloat("luminar.vol.sound", 0.9f) : effects; set { effects = value; PlayerPrefs.SetFloat("luminar.vol.sound", value); } } static float effects = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin() { if (one != null) return; effects = -1f; clips.Clear(); loud.Clear(); var g = new GameObject("Luminar Sounds"); DontDestroyOnLoad(g); one = g.AddComponent<LuminarSounds>(); }

    AudioSource[] voices; int voice; readonly Dictionary<string, AudioSource> tunes = new Dictionary<string, AudioSource>(), beds = new Dictionary<string, AudioSource>(); readonly Dictionary<string, float> wants = new Dictionary<string, float>();
    void Awake()
    {
        var t = Resources.Load<TextAsset>("World/levels"); if (t != null) { var l = JsonUtility.FromJson<Levels>(t.text); if (l != null && l.names != null) for (int i = 0; i < l.names.Length; i++) loud[l.names[i]] = l.levels[i]; }
        voices = new AudioSource[14]; for (int i = 0; i < voices.Length; i++) voices[i] = Source("Voice"); SceneManager.sceneLoaded += Arrived; Arrived(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }
    void OnDestroy() { SceneManager.sceneLoaded -= Arrived; if (one == this) one = null; }
    AudioSource Source(string n) { var g = new GameObject(n); g.transform.SetParent(transform, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0f; return a; }
    static AudioClip Clip(string n) { if (clips.TryGetValue(n, out var c) && c != null) return c; return clips[n] = Resources.Load<AudioClip>("World/" + n); }

    // one of the game's sounds. gain: over how loud the browser has it; pan -1 (left) to 1
    public static void Play(string n, float gain = 1f, float pan = 0f, float pitch = 1f)
    {
        if (one == null || Effects <= 0.001f) return; var c = Clip(n); if (c == null) return; loud.TryGetValue(n, out float l); if (l <= 0f) l = 0.2f; var a = one.voices[one.voice = (one.voice + 1) % one.voices.Length]; a.clip = c; a.volume = Mathf.Clamp01(l * 1.5f * gain * Effects); a.panStereo = Mathf.Clamp(pan, -1f, 1f); a.pitch = pitch; a.Play();
    }
    // from somewhere about him: quieter with distance, and to the side it's on
    static void From(string n, Vector3 at, float far, float gain = 1f)
    {
        var k = LuminarKnight.Main; var cam = Camera.main; if (k == null || cam == null) return; Vector3 d = at - k.transform.position; float near = Mathf.Clamp01(1f - d.magnitude / far); if (near <= 0f) return; Vector3 to = at - cam.transform.position; to.y = 0f; Play(n, gain * (0.35f + 0.65f * near), Vector3.Dot(to.normalized, cam.transform.right) * 0.8f);
    }

    // ---------- where he is ----------
    string scene = "", town; Transform[] people = new Transform[0]; LuminarShop[] shops = new LuminarShop[0]; LuminarVillageClock clock; Transform homeTown; float look, others; bool roofed, inn; int about; float river = 99f; bool quietened; LuminarKnight knight;
    void Arrived(Scene s, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return; bool first = scene == ""; scene = s.name; knight = null; look = 0f; people = System.Array.ConvertAll(FindObjectsByType<LuminarFolk>(FindObjectsInactive.Include, FindObjectsSortMode.None), f => f.transform); shops = FindObjectsByType<LuminarShop>(FindObjectsInactive.Include, FindObjectsSortMode.None); clock = FindFirstObjectByType<LuminarVillageClock>();
        towns.Clear(); foreach (var g in s.GetRootGameObjects()) if (g.name.EndsWith(" (village)", System.StringComparison.Ordinal)) towns.Add(g.transform); if (!first) Play("door");
        if (FindFirstObjectByType<AudioListener>() == null) { var cam = Camera.main; (cam != null ? cam.gameObject : gameObject).AddComponent<AudioListener>(); }   // (without an ear in the scene nothing at all is heard)
    }
    readonly List<Transform> towns = new List<Transform>();
    bool World => scene == LuminarGame.World || scene == LuminarGame.QuickWorld || scene.Contains("Look") || scene.Contains("Village"); bool Dungeon => !World && (scene.Contains("Catacomb") || scene.Contains("Crypt") || scene.Contains("Deepcut") || scene.Contains("SeaCaves") || scene.Contains("Cistern") || scene.Contains("Mine") || scene.Contains("Cellar") || scene.Contains("Barrow") || scene.Contains("Ossuary") || scene.Contains("Vault"));
    static bool Wooden(string s) => s.Contains("HearthvaleSanctum") || s.Contains("Thornwood");
    bool Night => clock != null && clock.Night;

    // which tune: the browser's musicFor()
    string Tune()
    {
        if (knight != null && knight.chapel != null && knight.chapel.InFight) return scene.Contains("Throne") ? "tune-finale" : "tune-boss"; if (scene.Contains("Throne")) return "tune-finale"; if (scene.Contains("Sanctum")) return "theme-chapel"; if (Dungeon) return "theme-dungeon";
        if (scene.Contains("Lists")) return "tune-town"; if (scene.Contains("Surf")) return null; if (inn) return "theme-inn"; return "theme-luminar";
    }
    void Look()
    {
        roofed = inn = false; about = 0; river = 99f; town = null; if (knight == null) return; Vector3 p = knight.transform.position; roofed = Physics.Raycast(p + Vector3.up * 2.1f, Vector3.up, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (World && roofed) foreach (var s in shops) if (s != null && s.kind == "inn" && (s.transform.position - p).sqrMagnitude < 16f * 16f) inn = true; foreach (var t in people) if (t != null && t.gameObject.activeInHierarchy && (t.position - p).sqrMagnitude < 24f * 24f) about++;
        if (World) { river = LuminarWaterBody.Beside(p, LuminarWaterBody.Kind.River, 30f); float best = 130f; foreach (var t in towns) if (t != null) { Vector3 d = t.position - p; d.y = 0f; if (d.magnitude < best) { best = d.magnitude; town = t.name.Substring(0, t.name.Length - 10); } } }
    }
    // is anything else playing a tune of its own?
    bool Others() { foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) if (a.isPlaying && a.clip != null && a.volume > 0.03f && !a.transform.IsChildOf(transform) && a.clip.length > 20f && (a.spatialBlend < 0.5f || knight != null && (a.transform.position - knight.transform.position).magnitude < Mathf.Min(16f, a.maxDistance * 0.7f))) return true; return false; }

    void Update()
    {
        float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime); if (knight == null) { knight = LuminarKnight.Main; fresh = true; } if ((look -= dt) <= 0f) { look = 0.5f; Look(); } if ((others -= dt) <= 0f) { others = 1.2f; quietened = Others(); }
        // the music
        string want = quietened || LuminarIntro.IsOpen ? null : Tune(); if (want != null && !tunes.ContainsKey(want)) { var c = Clip(want); var a = Source(want); a.clip = c; a.loop = true; a.volume = 0f; tunes[want] = a; }
        foreach (var kv in tunes)
        {
            var a = kv.Value; if (a.clip == null) continue; bool on = kv.Key == want; loud.TryGetValue(kv.Key, out float l); float full = (kv.Key.StartsWith("tune-", System.StringComparison.Ordinal) ? Mathf.Max(0.3f, l) * 0.8f : 0.42f * (roofed && kv.Key == "theme-luminar" ? 0.55f : 1f)) * Music;
            if (on && !a.isPlaying) { if (kv.Key.StartsWith("tune-", System.StringComparison.Ordinal)) a.time = 0f; a.Play(); } a.volume = Mathf.MoveTowards(a.volume, on ? full : 0f, dt * (on ? 0.32f : 0.42f)); if (!on && a.isPlaying && a.volume <= 0.001f) a.Pause();
        }
        Beds(dt); if (knight == null || Time.timeScale <= 0f) return; Feet(dt); Watch(); Round(dt);
    }

    // ---------- the air about him ----------
    void Bed(string n, float v, float dt) { if (!beds.TryGetValue(n, out var a)) { if (v <= 0f) return; a = Source(n); a.clip = Clip(n); a.loop = true; a.volume = 0f; beds[n] = a; if (a.clip != null) { a.time = Random.value * a.clip.length * 0.9f; a.Play(); } } a.volume = Mathf.Lerp(a.volume, v * Effects, 1f - Mathf.Exp(-1.6f * dt)); }
    void Beds(float dt)
    {
        bool outside = World && !roofed && knight != null; float high = knight == null ? 0f : Mathf.Clamp01((knight.transform.position.y - 40f) / 120f), gust = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime / 2.7f);
        Bed("bed_wind", outside ? (0.10f + 0.16f * high) * gust : Dungeon ? 0.03f : 0f, dt); Bed("bed_leaves", outside ? 0.022f * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime / 1.9f)) : 0f, dt); Bed("bed_river", World && river < 24f ? 0.30f * (1f - river / 24f) * (roofed ? 0.3f : 1f) : 0f, dt); Bed("bed_crowd", inn ? 0.16f : outside && !Night ? 0.13f * Mathf.Clamp01(about / 10f) : 0f, dt); Bed("bed_fire", inn ? 0.22f : 0f, dt);
    }
    float bird = 3f, cricket = 1f, work = 5f, laugh = 8f;
    void Round(float dt)
    {
        if (!World || roofed) return; Vector3 Near(float a, float b) { float w = Random.value * Mathf.PI * 2f, r = Random.Range(a, b); return knight.transform.position + new Vector3(Mathf.Cos(w) * r, 4f, Mathf.Sin(w) * r); }
        if (!Night) { if ((bird -= dt) <= 0f) { bird = 2f + Random.value * 6f; From("bird_" + Random.Range(1, 6), Near(5f, 20f), 34f); } } else if ((cricket -= dt) <= 0f) { cricket = 0.5f + Random.value * 0.9f; From("crickets", Near(4f, 14f), 34f); }
        if (town == null || about < 3) return; bool forge = town == "Ironhold" || town == "Ashfield";
        if ((work -= dt) <= 0f) { work = (forge ? 7f : 13f) * (0.6f + Random.value * 0.8f); string v = Night ? town == "Thornwood" || town == "Shadowmere" ? "say_owl" : null : forge && Random.value < 0.6f ? "say_anvil" : town == "Saltmere" ? "say_gull" : town == "Thornwood" ? "say_woodpecker" : town == "Crystalpeak" || town == "Dusthaven" ? "say_chime" : "say_hammer"; if (v != null) From(v, Near(8f, 24f), 34f, 1.4f); }
        if ((laugh -= dt) <= 0f) { laugh = 9f + Random.value * 9f; if (!Night) From("say_laugh", Near(6f, 18f), 30f, 1.6f); }
    }

    // ---------- his feet ----------
    Vector3 stood; float gone; bool fresh = true, wasDown = true; int foot; float fallen;
    void Feet(float dt)
    {
        Vector3 p = knight.transform.position; if (fresh) { stood = p; gone = 0f; return; } Vector3 d = p - stood; stood = p; d.y = 0f; float m = d.magnitude; if (m > 1.8f || dt <= 0f) return; float v = m / dt; var mv = knight.Move;
        if (mv == LuminarKnight.Moves.Ride) { gone += m; if (gone > 1.9f) { gone = 0f; Play((++foot & 1) == 0 ? "hoof_1" : "hoof_2", 1.4f); } return; }
        if (mv == LuminarKnight.Moves.Swim) { gone += m; if (gone > 1.7f) { gone = 0f; Play("splash", 0.6f, 0f, Random.Range(0.9f, 1.1f)); } return; }
        if (mv != LuminarKnight.Moves.Free) { gone = 0f; return; } bool down = knight.Grounded; if (!down) { fallen += dt; wasDown = false; return; } if (!wasDown) { wasDown = true; if (fallen > 0.28f) { Step(1.8f); gone = 0f; } fallen = 0f; }
        gone += m; if (v > 0.4f && gone >= 0.66f + Mathf.Min(0.72f, v * 0.12f)) { gone = 0f; Step(knight.Crouching ? 0.55f : 1f); }
    }
    void Step(float gain) => Play($"step_{Underfoot()}_{Random.Range(1, 4)}", 2.2f * gain, 0f, Random.Range(0.94f, 1.07f));
    static float[,,] paint; static int paintX = -1, paintZ = -1; static TerrainData paintOf;
    string Underfoot()
    {
        if (!Physics.Raycast(knight.transform.position + Vector3.up * 0.4f, Vector3.down, out RaycastHit h, 1.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return "earth";
        var land = h.collider as TerrainCollider; if (land != null)
        {
            var d = land.terrainData; if (d == null || d.terrainLayers == null || d.terrainLayers.Length == 0) return "grass"; Vector3 at = h.point - land.transform.position; int x = Mathf.Clamp(Mathf.FloorToInt(at.x / d.size.x * d.alphamapWidth), 0, d.alphamapWidth - 1), z = Mathf.Clamp(Mathf.FloorToInt(at.z / d.size.z * d.alphamapHeight), 0, d.alphamapHeight - 1);
            if (paint == null || x != paintX || z != paintZ || paintOf != d) { paint = d.GetAlphamaps(x, z, 1, 1); paintX = x; paintZ = z; paintOf = d; } int top = 0; for (int i = 1; i < d.alphamapLayers; i++) if (paint[0, 0, i] > paint[0, 0, top]) top = i; string n = d.terrainLayers[top] == null ? "" : d.terrainLayers[top].name;
            return n.Contains("dirt") ? "earth" : n.Contains("sand") || n.Contains("Sand") ? "sand" : n.Contains("Snow") ? "snow" : n.Contains("ock") ? "stone" : n.Contains("Ash") || n.Contains("scrub") ? "gravel" : "grass";
        }
        string k = h.collider.name; if (!World) return Wooden(scene) ? "wood" : "stone"; if (k.Contains("Bridge") || k.Contains("Deck") || k.Contains("Plank") || k.Contains("Pier") || k.Contains("Porch") || k.Contains("Stage") || k.Contains("Ladder")) return "plank"; if (k.Contains("Paving") || k.Contains("Stone") || k.Contains("Kerb") || k.Contains("Cobble") || k.Contains("Flag") || k.Contains("Wall") || k.Contains("Rock")) return "stone"; return roofed ? "wood" : "stone";
    }

    // ---------- what happens to him ----------
    int gold, level, potions, bossHp = -1, line; bool swinging, rolling, menu, riding;
    void Watch()
    {
        var k = knight; var boss = k.chapel != null && k.chapel.InFight ? k.chapel.guardianHealth : null; bool sw = k.BlowTime >= 0f, ro = k.RollT >= 0f, me = LuminarMenu.IsOpen, ri = k.Move == LuminarKnight.Moves.Ride;
        if (!fresh)
        {
            if (sw && !swinging) Play("swing", 1.6f, 0f, Random.Range(0.93f, 1.07f)); if (ro && !rolling) Play("dodge"); if (k.gold > gold) Play("coin", 0.7f); if (k.level > level) Play("levelUp", 0.8f); if (k.potions < potions) Play("potion", 0.7f); if (me != menu) Play("menu"); if (ri && !riding) Play("mount", 0.7f);
            if (boss != null && bossHp >= 0 && boss.HP < bossHp) Play(bossHp - boss.HP > 40 ? "crit" : "hit", 1.3f);
        }
        fresh = false; swinging = sw; rolling = ro; gold = k.gold; level = k.level; potions = k.potions; menu = me; riding = ri; bossHp = boss != null ? boss.HP : -1;
    }
}
