using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using S = LuminarSurfRules;

// The surf's sound: the sea's loops, the splashes, and the minstrels' jukebox (Resources/Surf, all made by
// Tools/audio/songs.py). It only watches the game and never touches the rules. The same mix as Web/surf/sound.js.
// N: the next tune. M: the music on and off (remembered).
public sealed class LuminarSurfSound : MonoBehaviour
{
    static readonly (string key, string title)[] Tunes = { ("storm-the-breakers", "Storm the Breakers"), ("three-chords-and-a-drawbridge", "Three Chords and a Drawbridge"), ("slow-tide-abbey", "Slow Tide Abbey"), ("siege-engine", "Siege Engine"), ("the-skanking-friar", "The Skanking Friar"), ("vespers-at-the-point", "Vespers at the Point") };
    static readonly string[] Loops = { "sea", "roar", "tube", "wind", "carve" };
    readonly Dictionary<string, AudioSource> loop = new Dictionary<string, AudioSource>(); readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    readonly AudioSource[] voices = new AudioSource[10]; int voice; AudioSource band; AudioLowPassFilter low; readonly List<int> order = new List<int>(); int tune = -1; bool music = true;
    public string Title { get; private set; } = ""; public float TitleUntil { get; private set; }
    struct Then { public bool set, air, sig, dragon, exit, commit; public S.Phase ph; public float meter, airT; public int n, score, slams; }
    Then was; float gull = 6f, plip; readonly List<(float at, string clip, float v, float rate, float side)> later = new List<(float, string, float, float, float)>();

    static AudioSource Source(Transform t, string n) { var g = new GameObject(n); g.transform.SetParent(t, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0f; return a; }
    AudioClip Clip(string n) { if (!clips.TryGetValue(n, out var c)) clips[n] = c = Resources.Load<AudioClip>("Surf/" + n); return c; }
    void Awake()
    {
        foreach (string n in Loops) { var a = Source(transform, n); a.loop = true; a.volume = 0f; a.clip = Clip(n); if (a.clip != null) a.Play(); loop[n] = a; }
        for (int i = 0; i < voices.Length; i++) voices[i] = Source(transform, "Voice " + i);
        band = Source(transform, "The Minstrels"); low = band.gameObject.AddComponent<AudioLowPassFilter>(); low.cutoffFrequency = 1500f; band.volume = 0f; music = PlayerPrefs.GetInt("surf:music", 1) == 1; if (music) Next();
    }
    public void Next()
    {
        if (order.Count == 0) { for (int i = 0; i < Tunes.Length; i++) if (i != tune) order.Insert(Random.Range(0, order.Count + 1), i); }
        tune = order[0]; order.RemoveAt(0); band.clip = Resources.Load<AudioClip>("Surf/" + Tunes[tune].key); if (band.clip == null) return; band.Play(); Title = Tunes[tune].title; TitleUntil = Time.unscaledTime + 4.5f;
    }
    void Shot(string n, float v = 1f, float rate = 1f, float side = 0f, float wait = 0f)
    {
        if (wait > 0f) { later.Add((Time.time + wait, n, v, rate, side)); return; }
        var c = Clip(n); if (c == null) return; var a = voices[voice = (voice + 1) % voices.Length]; a.clip = c; a.volume = v; a.pitch = rate; a.panStereo = Mathf.Clamp(side, -1f, 1f); a.Play();
    }
    public void Star() { Shot("bank", 0.8f); Shot("ready", 0.5f, 1.12f); }
    static float To(float a, float b, float t, float dt) => a + (b - a) * (1f - Mathf.Exp(-dt / t));

    public void Tick(S R, float dt)
    {
        var kb = Keyboard.current; if (kb != null) { if (kb.nKey.wasPressedThisFrame) { music = true; Next(); } if (kb.mKey.wasPressedThisFrame) { music = !music; PlayerPrefs.SetInt("surf:music", music ? 1 : 0); if (music) Next(); else band.Stop(); } }
        if (music && band.clip != null && !band.isPlaying && Application.isFocused) Next();
        for (int i = later.Count - 1; i >= 0; i--) if (Time.time >= later[i].at) { var q = later[i]; later.RemoveAt(i); Shot(q.clip, q.v, q.rate, q.side); }
        Events(R, dt);
        var w = R.W; var ph = R.phase; bool on = ph == S.Phase.Ride; float sea = 0.42f, roar = 0f, tube = 0f, wind = 0.06f, carve = 0f, side = 0f;
        foreach (var q in R.waves)
        {
            if (!q.broken || q.dead) continue; float d = Mathf.Max(0f, Mathf.Abs((w != null ? w.CurlX + w.dir * R.x : R.px) - q.CurlX) - 4f) + Mathf.Abs((w != null ? w.crestZ : R.pz) - q.crestZ) * 0.7f, a = Mathf.Exp(-d / 20f) * Mathf.Min(1.25f, 0.55f + q.A0 / 11f) * q.fade * (1f - q.hush) * Mathf.Min(1f, q.tb);
            if (a > roar) { roar = a; side = w == q ? -q.dir * 0.55f : 0f; }
        }
        float v = on ? Mathf.Clamp01(R.v / 16f) : 0f; if (on) { wind = 0.1f + 0.55f * v * v + (R.air != null ? 0.35f : 0f); if (R.air == null) carve = (0.1f + 0.85f * Mathf.Abs(R.rail)) * v; }
        if (on && R.tube > 0) { tube = 0.95f; roar *= 0.55f; wind *= 0.4f; side = 0f; } if (ph == S.Phase.Wipe) { sea = 0.1f; roar *= 0.3f; wind = 0f; }
        void L(string n, float to, float t) { var a = loop[n]; a.volume = To(a.volume, Mathf.Clamp01(to), t, dt); }
        L("sea", sea, 0.16f); L("roar", roar, 0.16f); L("tube", tube, 0.16f); L("wind", wind, 0.16f); L("carve", carve, 0.05f); loop["roar"].panStereo = To(loop["roar"].panStereo, side, 0.3f, dt);
        // the band: far off while you wait, right there when you ride, all round you in the barrel, and gone under with you
        bool inTube = on && R.tube > 0; float cut = ph == S.Phase.Paddle ? (R.commit != null ? 4200f : 1500f) : ph == S.Phase.Pop ? 9000f : ph == S.Phase.Wipe ? 320f : inTube ? 900f : 18000f, vol = ph == S.Phase.Paddle ? 0.37f : ph == S.Phase.Wipe ? 0.46f : ph == S.Phase.Ride || ph == S.Phase.Kick ? 0.62f : 0.53f;
        low.cutoffFrequency = To(low.cutoffFrequency, cut, ph == S.Phase.Wipe || inTube ? 0.08f : 0.25f, dt); low.lowpassResonanceQ = To(low.lowpassResonanceQ, inTube ? 2.5f : 1f, 0.2f, dt); band.volume = To(band.volume, vol, 0.25f, dt);
        gull -= dt; if (gull < 0f) { gull = 9f + Random.value * 20f; if (ph == S.Phase.Paddle || ph == S.Phase.Results) Shot("gull", 0.1f + Random.value * 0.12f, 0.9f + Random.value * 0.25f, Random.value * 1.6f - 0.8f); }
    }
    void Events(S R, float dt)
    {
        var p = was; var q = new Then { set = true, ph = R.phase, air = R.air != null, meter = R.meter, sig = R.SigOn, dragon = R.dragon && R.Covered, exit = R.exitT > 0f, n = R.combo.Count, score = R.score, slams = R.slams, commit = R.commit != null, airT = R.air != null ? R.air.t : 0f }; was = q; if (!p.set) return;
        float side = R.W != null ? R.W.dir * 0.3f : 0f; string key = R.bd.key; const S.Phase Ride = S.Phase.Ride, Wipe = S.Phase.Wipe, Pop = S.Phase.Pop, Done = S.Phase.Results;
        if (q.commit && !p.commit) Shot("splash", 0.25f, 1.2f); if (q.ph == Pop && p.ph != Pop) Shot("whoosh", 0.7f); if (q.ph == Ride && p.ph == Pop) Shot("spray", 0.4f, 0.9f);
        if (q.ph == Wipe && p.ph != Wipe) { Shot("crash", 0.9f); Shot("under", 0.9f, 1f, 0f, 0.18f); }
        if (q.ph == Ride)
        {
            if (q.air && !p.air) { Shot("spray", 0.6f, 1.1f); if (!R.air.small) Shot("whoosh", 0.45f, 1.3f); }
            if (!q.air && p.air) { Shot("land", Mathf.Min(1f, 0.35f + p.airT * 0.5f)); Shot("splash", Mathf.Min(0.8f, 0.2f + p.airT * 0.4f)); }
            if (q.n > p.n) { string k = R.combo[R.combo.Count - 1].kind; if (k == "snap" || k == "cutback" || k == "floater" || k == "lip" || k == "section" || k == "railgrab") Shot("spray", 0.75f, 0.85f + Random.value * 0.3f, -side); }
            if (q.meter >= 1f && p.meter < 1f) Shot("ready", 0.55f);
            if (q.sig && !p.sig)
            {
                Shot("sig", 0.7f); if (key == "pilgrim" || key == "squire" || key == "goliath") Shot("sword", 0.5f, 1f, 0f, 0.1f);
                if (key == "jonah") { Shot("whale", 0.85f, 1f, 0f, 0.15f); Shot("crash", 0.7f, 0.8f, -side * 2f, 0.95f); Shot("crash", 0.95f, 0.75f, side * 2f, 3.1f); }
            }
            if (q.dragon && !p.dragon) Shot("sword", 0.7f); if (q.exit && !p.exit) { Shot("crash", 0.5f, 1.25f); Shot("spray", 0.7f, 0.8f); }
            if (q.sig && key == "loaves" && (plip -= dt) < 0f) { plip = 0.12f + Random.value * 0.16f; Shot("splash", 0.16f + Random.value * 0.14f, 1.5f + Random.value * 0.7f, Random.value * 1.4f - 0.7f); }
            if (q.slams > p.slams && key == "goliath") { Shot("crash", 1f, 0.75f); Shot("land", 1f, 0.7f); }
        }
        if (q.n < p.n && q.n == 0 && q.score - p.score > 300) Shot("bank", Mathf.Min(0.75f, 0.35f + (q.score - p.score) / 8000f));
        if (q.ph == Done && p.ph != Done && !R.free) Shot((R.heat ? R.Advances || R.Champion : R.score >= 3500) ? "win" : "bank", 0.85f, 1f, 0f, 0.5f);
    }
}
