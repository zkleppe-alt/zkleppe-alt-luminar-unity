using System.Collections.Generic;
using UnityEngine;

// The joust's sounds (Resources/Joust, made by Tools/audio/joust.py): the march "Lances at Noon", the crowd, the herald's
// trumpets, hooves in the sand, and lances on shields. The march stands back as the riders close.
public sealed class LuminarJoustSound : MonoBehaviour
{
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); readonly AudioSource[] voices = new AudioSource[10]; int voice, hoof; AudioSource march, murmur;
    AudioSource Source(string n) { var g = new GameObject(n); g.transform.SetParent(transform, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0f; return a; }
    AudioClip Clip(string n) { if (!clips.TryGetValue(n, out var c)) clips[n] = c = Resources.Load<AudioClip>("Joust/" + n); return c; }
    AudioSource Loop(string n) { var a = Source(n); a.clip = Clip(n); a.loop = true; a.volume = 0f; if (a.clip != null) a.Play(); return a; }
    void Awake() { for (int i = 0; i < voices.Length; i++) voices[i] = Source("Voice " + i); march = Loop("lances-at-noon"); murmur = Loop("murmur"); }
    public void Play(string n, float volume, float rate = 1f) { var c = Clip(n); if (c == null) return; var a = voices[voice = (voice + 1) % voices.Length]; a.clip = c; a.volume = volume; a.pitch = rate; a.Play(); }
    public void Hoof(float volume, bool slow) => Play("hoof" + (1 + hoof++ % 3), volume, Random.Range(0.92f, 1.08f) * (slow ? 0.8f : 1f));
    public void Tick(bool on, bool closing, float noise, float dt) { float k = 1f - Mathf.Exp(-3f * dt); bool ring = LuminarDuel.Running || LuminarMelee.Running; march.volume += ((ring ? 0f : on ? closing ? 0.12f : 0.34f : 0.14f) - march.volume) * k; murmur.volume += ((ring ? 0f : on ? 0.3f + 0.35f * noise : 0.16f) - murmur.volume) * k; }
}
