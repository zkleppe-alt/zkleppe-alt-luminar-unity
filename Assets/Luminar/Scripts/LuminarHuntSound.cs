using System;
using System.Collections.Generic;
using UnityEngine;

// The hunt's sounds, made in code when first heard (as everywhere in Luminar, nothing recorded): the bow drawn and loosed, a
// shaft striking, wings going up, sticks, the fire's crackle and the pan's sizzle.
public static class LuminarHuntSound
{
    const int Rate = 32000; static readonly Dictionary<string, AudioClip> made = new Dictionary<string, AudioClip>(); static AudioSource one; static readonly System.Random rnd = new System.Random(5);
    sealed class Buf { public float[] s; public Buf(float secs) { s = new float[(int)(secs * Rate)]; } }
    // filtered noise that dies away
    static void Noise(Buf b, float at, float f, float q, float d, float v, float to = 0f) { int i0 = (int)(at * Rate), n = (int)(d * Rate); double lo = 0, band = 0; for (int i = 0; i < n && i0 + i < b.s.Length; i++) { float u = i / (float)n; double g = 2 * Math.Sin(Math.PI * Mathf.Lerp(f, to > 0f ? to : f, u) / Rate); double x = rnd.NextDouble() * 2 - 1, hi = x - lo - band / q; band += g * hi; lo += g * band; b.s[i0 + i] += (float)band * v * Mathf.Min(1f, i / 80f) * Mathf.Exp(-5f * u); } }
    static void Tone(Buf b, float at, float f, float to, float d, float v) { int i0 = (int)(at * Rate), n = (int)(d * Rate); double p = 0; for (int i = 0; i < n && i0 + i < b.s.Length; i++) { float u = i / (float)n; p += Mathf.Lerp(f, to, u) / Rate; double w = 4 * Math.Abs(p - Math.Floor(p + 0.5)) - 1; b.s[i0 + i] += (float)w * v * Mathf.Min(1f, i / 160f) * Mathf.Exp(-5f * u); } }
    static AudioClip Clip(string id)
    {
        if (made.TryGetValue(id, out var c) && c != null) return c; Buf b;
        switch (id)
        {
            case "churchbell": b = new Buf(4.5f); foreach (var (k9, v9, d9) in new[] { (0.5f, 0.30f, 4.4f), (1f, 0.50f, 3.6f), (1.19f, 0.30f, 2.8f), (1.5f, 0.20f, 2.2f), (2f, 0.28f, 1.8f), (2.74f, 0.12f, 1.0f), (3.76f, 0.08f, 0.6f) }) Tone(b, 0, 196f * k9, 196f * k9, d9, v9); Noise(b, 0, 1900, 1.2f, 0.05f, 0.4f); break;
            case "draw": b = new Buf(0.75f); for (int i = 0; i < 5; i++) Noise(b, i * 0.13f, 380 + i * 60, 9f, 0.09f, 0.25f); break;
            case "loose": b = new Buf(0.35f); Tone(b, 0, 190, 95, 0.25f, 0.5f); Noise(b, 0, 2800, 1.2f, 0.3f, 0.35f, 900); break;
            case "wood": b = new Buf(0.2f); Tone(b, 0, 230, 120, 0.14f, 0.6f); Noise(b, 0, 1500, 2f, 0.07f, 0.4f); break;
            case "earth": b = new Buf(0.2f); Noise(b, 0, 420, 0.8f, 0.16f, 0.6f); break;
            case "hit": b = new Buf(0.25f); Noise(b, 0, 240, 1f, 0.2f, 0.9f); break;
            case "wings": b = new Buf(0.8f); for (int i = 0; i < 12; i++) Noise(b, i * 0.055f, 500 - i * 14, 1.2f, 0.06f, 0.6f * (1 - i / 14f)); break;
            case "sticks": b = new Buf(0.8f); for (int i = 0; i < 4; i++) Noise(b, i * 0.16f, 1400 + (float)rnd.NextDouble() * 1200, 5f, 0.06f, 0.5f); break;
            case "golden": b = new Buf(1f); Tone(b, 0, 880, 880, 0.6f, 0.2f); Tone(b, 0.08f, 1318, 1318, 0.8f, 0.15f); break;
            case "good": b = new Buf(1.6f); for (int i = 0; i < 4; i++) { float f = 392f * Mathf.Pow(2f, new[] { 0, 4, 7, 12 }[i] / 12f); Tone(b, i * 0.09f, f, f, 1.2f, 0.16f); } break;
            case "fire": b = new Buf(4f); for (int i = 0; i < 34; i++) Noise(b, (float)rnd.NextDouble() * 3.9f, 1200 + (float)rnd.NextDouble() * 2600, 3f, 0.05f, 0.5f * (float)rnd.NextDouble()); Bed(b, 700, 0.05f); break;
            case "sizzle": b = new Buf(3f); for (int i = 0; i < 60; i++) Noise(b, (float)rnd.NextDouble() * 2.9f, 3500 + (float)rnd.NextDouble() * 3000, 4f, 0.03f, 0.3f); Bed(b, 4200, 0.10f); break;
            // the Homestead's
            case "water": b = new Buf(0.9f); for (int i = 0; i < 9; i++) Noise(b, i * 0.07f, 1500 + (float)rnd.NextDouble() * 1500, 3f, 0.12f, 0.35f); break;
            case "dig": b = new Buf(0.8f); for (int i = 0; i < 3; i++) Noise(b, i * 0.22f, 900, 0.9f, 0.16f, 0.6f, 400); break;
            case "coin": b = new Buf(0.8f); for (int i = 0; i < 3; i++) Tone(b, i * 0.07f, new[] { 1180, 1570, 1980 }[i], new[] { 1180, 1570, 1980 }[i], 0.45f, 0.16f); break;
            case "lock": b = new Buf(0.3f); Tone(b, 0, 660, 660, 0.09f, 0.22f); Tone(b, 0.06f, 990, 990, 0.2f, 0.2f); break;   // his eyes fix on one
            // the great weapons' (LuminarGifts)
            case "zap": b = new Buf(0.4f); for (int i = 0; i < 7; i++) Noise(b, i * 0.028f, 2400 + (float)rnd.NextDouble() * 3600, 3f, 0.05f, 0.55f); Tone(b, 0, 1900, 260, 0.2f, 0.18f); break;
            case "fall": b = new Buf(0.75f); Tone(b, 0, 2100, 420, 0.6f, 0.20f); Noise(b, 0.05f, 4200, 1.4f, 0.6f, 0.3f, 700); break;
            case "lion": b = new Buf(1.4f); Tone(b, 0, 96, 142, 0.5f, 0.5f); Tone(b, 0.25f, 138, 62, 1.0f, 0.6f); Tone(b, 0.27f, 121, 55, 1.0f, 0.4f); Noise(b, 0.05f, 420, 0.7f, 1.2f, 0.9f, 220); break;
            case "flame": b = new Buf(0.7f); Noise(b, 0, 500, 0.7f, 0.6f, 0.8f, 1500); Noise(b, 0.05f, 2600, 1.2f, 0.4f, 0.25f, 900); break;
            // the demons'
            case "growl": b = new Buf(0.6f); Tone(b, 0, 150, 210, 0.5f, 0.35f); Noise(b, 0, 640, 0.8f, 0.5f, 0.5f, 900); break;
            case "shout": b = new Buf(0.45f); Tone(b, 0, 150, 92, 0.35f, 0.4f); Tone(b, 0.01f, 226, 140, 0.3f, 0.2f); Noise(b, 0, 700, 1.4f, 0.3f, 0.35f, 420); break;   // a man's (the cult)
            case "roar": b = new Buf(1.2f); Tone(b, 0, 62, 92, 1.1f, 0.7f); Tone(b, 0.03f, 71, 84, 1.0f, 0.4f); Noise(b, 0, 300, 0.7f, 1.0f, 0.8f, 420); break;
            case "die": b = new Buf(1f); Tone(b, 0, 210, 60, 0.9f, 0.45f); Noise(b, 0, 900, 0.8f, 0.8f, 0.5f, 240); break;
            case "spit": b = new Buf(0.4f); Noise(b, 0, 500, 1.4f, 0.28f, 0.8f, 1400); break;
            case "swish": b = new Buf(0.35f); Noise(b, 0, 700, 1.2f, 0.25f, 0.6f, 1700); break;
            case "unsheathe": b = new Buf(0.4f); Noise(b, 0, 4200, 1.6f, 0.20f, 0.45f); Tone(b, 0.06f, 2500, 3000, 0.28f, 0.07f); break;
            case "sheathe": b = new Buf(0.4f); Noise(b, 0, 2600, 1.4f, 0.22f, 0.4f); Tone(b, 0.2f, 520, 420, 0.08f, 0.25f); break;
            case "shield": b = new Buf(0.5f); Tone(b, 0, 340, 300, 0.3f, 0.4f); Tone(b, 0, 910, 880, 0.35f, 0.25f); Noise(b, 0, 1500, 1.2f, 0.08f, 0.9f); break;
            case "broken": b = new Buf(0.7f); Tone(b, 0, 210, 90, 0.2f, 0.7f); for (int i = 0; i < 5; i++) Noise(b, i * 0.05f, 900 + i * 220, 1.4f, 0.16f, 0.7f, 300); break;
            case "boom": b = new Buf(1f); Tone(b, 0, 74, 28, 0.9f, 1f); Tone(b, 0, 130, 40, 0.25f, 0.5f); Noise(b, 0, 260, 0.6f, 0.6f, 1f, 90); Noise(b, 0.05f, 1100, 0.7f, 0.4f, 0.35f, 300); break;
            case "clang": b = new Buf(1.1f); Tone(b, 0, 1240, 1190, 1.0f, 0.4f); Tone(b, 0, 2710, 2650, 0.7f, 0.22f); Tone(b, 0, 4130, 4080, 0.4f, 0.14f); Noise(b, 0, 3000, 1.5f, 0.06f, 0.9f); break;
            case "hen": b = new Buf(0.9f); for (int i = 0; i < 4; i++) Tone(b, i * 0.18f, 680, 430, 0.1f, 0.3f); break;
            case "duck": b = new Buf(0.6f); for (int i = 0; i < 3; i++) Tone(b, i * 0.16f, 310, 250, 0.1f, 0.35f); break;
            case "sheep": b = new Buf(0.8f); for (int i = 0; i < 7; i++) Tone(b, i * 0.075f, 410 + i % 2 * 40, 380, 0.12f, 0.35f); break;
            case "cow": b = new Buf(1.6f); Tone(b, 0, 150, 116, 1.5f, 0.7f); break;
            case "dog": b = new Buf(0.5f); Tone(b, 0, 380, 200, 0.13f, 0.6f); Tone(b, 0.24f, 400, 210, 0.13f, 0.6f); break;
            default: b = new Buf(0.1f); break;
        }
        for (int i = 0; i < b.s.Length; i++) b.s[i] = (float)Math.Tanh(b.s[i]);
        c = AudioClip.Create("Hunt " + id, b.s.Length, 1, Rate, false); c.SetData(b.s, 0); return made[id] = c;
    }
    static void Bed(Buf b, float f, float v) { double lo = 0, band = 0, g = 2 * Math.Sin(Math.PI * f / Rate); for (int i = 0; i < b.s.Length; i++) { double x = rnd.NextDouble() * 2 - 1, hi = x - lo - band / 0.7; band += g * hi; lo += g * band; b.s[i] += (float)band * v; } }
    public static void Warm(params string[] ids) { foreach (var id in ids) Clip(id); }
    public static void Play(string id, float volume = 0.6f)
    {
        if (one == null) { var g = new GameObject("Hunt Sounds"); UnityEngine.Object.DontDestroyOnLoad(g); one = g.AddComponent<AudioSource>(); one.playOnAwake = false; one.spatialBlend = 0f; }
        one.PlayOneShot(Clip(id), volume * LuminarSounds.Effects);
    }
    public static AudioSource Loop(GameObject on, string id, float volume, bool inWorld) { var a = on.AddComponent<AudioSource>(); a.clip = Clip(id); a.loop = true; a.playOnAwake = false; a.volume = volume; a.spatialBlend = inWorld ? 1f : 0f; a.minDistance = 2f; a.maxDistance = 22f; a.rolloffMode = AudioRolloffMode.Linear; a.Play(); return a; }
}
