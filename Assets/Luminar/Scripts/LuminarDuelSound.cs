using System.Collections.Generic;
using UnityEngine;

// The duel's sounds (Resources/Duel, made by Tools/audio/duel.py): "Steel and Courtesy", and blades on blades and on shields.
// The crowd and the herald's trumpets are the joust's
// (Resources/Joust); the melee's tune and rally horn are its own (Resources/Melee, Tools/audio/melee.py).
public sealed class LuminarDuelSound : MonoBehaviour
{
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); readonly AudioSource[] voices = new AudioSource[12]; int voice; AudioSource tune, murmur;
    static readonly Dictionary<string, int> Many = new Dictionary<string, int> { ["clash"] = 3, ["shield"] = 2, ["hit"] = 2, ["swish"] = 3, ["step"] = 2 }; readonly Dictionary<string, int> last = new Dictionary<string, int>();
    AudioSource Source(string n) { var g = new GameObject(n); g.transform.SetParent(transform, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0f; return a; }
    AudioClip Clip(string n) { if (!clips.TryGetValue(n, out var c)) { c = Resources.Load<AudioClip>("Duel/" + n); if (c == null) c = Resources.Load<AudioClip>("Joust/" + n); if (c == null) c = Resources.Load<AudioClip>("Melee/" + n); clips[n] = c; } return c; }
    AudioSource Loop(string n) { var a = Source(n); a.clip = Clip(n); a.loop = true; a.volume = 0f; return a; }
    void Awake() { for (int i = 0; i < voices.Length; i++) voices[i] = Source("Voice " + i); murmur = Loop("murmur"); }
    public void Play(string n, float volume, float rate = 1f)
    {
        if (Many.TryGetValue(n, out int k)) { last.TryGetValue(n, out int was); int at = (was + 1 + Random.Range(0, k - 1)) % k; last[n] = at; n += at + 1; rate *= Random.Range(0.95f, 1.05f); }
        var c = Clip(n); if (c == null) return; var a = voices[voice = (voice + 1) % voices.Length]; a.clip = c; a.volume = volume; a.pitch = rate; a.Play();
    }
    [System.NonSerialized] public string tuneName = "steel-and-courtesy";   // the melee has its own: "Shoulder to Shoulder"
    public void Tick(bool on, bool fighting, float noise, float dt) { if (tune == null) { if (!on) return; tune = Loop(tuneName); } float k = 1f - Mathf.Exp(-3f * dt); foreach (var a in new[] { tune, murmur }) if (on && a.clip != null && !a.isPlaying) a.Play(); else if (!on && a.isPlaying && a.volume < 0.005f) a.Stop(); tune.volume += ((on ? fighting ? 0.30f : 0.20f : 0f) - tune.volume) * k; murmur.volume += ((on ? 0.28f + 0.4f * noise : 0f) - murmur.volume) * k; }
}
