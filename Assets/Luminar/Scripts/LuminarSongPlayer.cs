using System;
using System.Collections.Generic;
using UnityEngine;

// The lyre's strings, and a song played on them. Every note is set down a little ahead on the sound's own clock (AudioSettings.dspTime), so the tune keeps time whatever the picture is doing.
// The knight has one (LuminarLyre), heard all round; and each bard who's been taught a song, heard from his corner (LuminarBard).
public sealed class LuminarSongPlayer : MonoBehaviour
{
    sealed class Voice { public AudioSource s; public double at; public float vol; }
    Voice[] voices; float cut = -1f; bool corner;
    public LuminarSongs.Song Song { get; private set; } public bool Loop; public bool Playing => Song != null; public int Now { get; private set; } = -1;   // the step that's sounding
    public Action<int, bool[]> Struck; Action<bool> end; int step; double next, over; bool all; readonly Queue<(double at, int step)> marks = new Queue<(double, int)>();
    public float Swing => Song == null ? 0f : 60f / Song.tempo;   // a beat of it, in seconds

    public static LuminarSongPlayer On(GameObject g, bool corner)
    {
        var p = g.AddComponent<LuminarSongPlayer>(); p.corner = corner; p.voices = new Voice[30]; for (int i = 0; i < p.voices.Length; i++) { var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = corner ? 1f : 0f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 4f; s.maxDistance = 30f; s.priority = 60; p.voices[i] = new Voice { s = s }; } return p;
    }
    void Pluck(int midi, double when, float vel)
    {
        Voice v = null; foreach (var q in voices) { if (!q.s.isPlaying) { v = q; break; } if (v == null || q.at < v.at) v = q; } v.s.Stop(); v.at = when; v.vol = vel * (corner ? 0.85f : 0.62f) * LuminarSounds.Effects; v.s.volume = v.vol; v.s.clip = LuminarMusic.Pluck(midi); v.s.PlayScheduled(when);
    }
    void Ready() { if (cut >= 0f) { foreach (var v in voices) v.s.Stop(); cut = -1f; } }
    public void Chord(int i, int key, double when = 0, float vel = 0.9f, bool up = false) { Ready(); if (when <= 0) when = AudioSettings.dspTime + 0.01; var t = LuminarSongs.Tones(i, key); for (int k = 0; k < 4; k++) Pluck(t[up ? 3 - k : k], when + k * 0.04, vel * (1f - k * 0.05f)); }   // rolled, as a harp's is; going back up the strings when it's struck again
    public void String(int n, int key, double when = 0, float vel = 0.85f) { Ready(); Pluck(LuminarSongs.String(n, key), when <= 0 ? AudioSettings.dspTime + 0.005 : when, vel); }

    public void Play(LuminarSongs.Song s, bool loop, Action<bool> done = null)
    {
        Stop(); Ready(); foreach (var p in s.steps) { if (p.c >= 0) foreach (int m in LuminarSongs.Tones(p.c, s.key)) LuminarMusic.Pluck(m); for (int n = 0; n < LuminarSongs.Strings; n++) if (p.m[n]) LuminarMusic.Pluck(LuminarSongs.String(n, s.key)); }   // (the strings it needs are strung before it starts)
        Song = s; Loop = loop; end = done; step = 0; all = false; marks.Clear(); next = AudioSettings.dspTime + 0.12;
    }
    public void Change(LuminarSongs.Song s) { if (Playing) Song = s; }
    public void Stop() { if (Playing) { Finish(false); cut = 0.08f; } }
    public void Hush() { Stop(); cut = 0.08f; }
    void Finish(bool whole) { Song = null; Now = -1; var e = end; end = null; e?.Invoke(whole); }
    void OnDisable() { if (voices == null) return; Song = null; end = null; Now = -1; foreach (var v in voices) if (v.s != null) v.s.Stop(); }

    void Update()
    {
        if (cut >= 0f) { cut -= Time.unscaledDeltaTime; foreach (var v in voices) if (v.s.isPlaying) v.s.volume = v.vol * Mathf.Clamp01(cut / 0.08f); if (cut < 0f) foreach (var v in voices) v.s.Stop(); }
        if (!Playing) return; double clock = AudioSettings.dspTime; if (next < clock - 0.05) next = clock + 0.05;   // after a long stop, on from here; not every missed note at once
        while (!all && next < clock + 0.3)
        {
            var mood = LuminarSongs.MoodOf(Song); double each = 60.0 / Song.tempo / 2, at = next + (step % 2 == 1 ? mood.swing * each : 0); var p = Song.steps[step]; if (p.c >= 0) Chord(p.c, Song.key, at, mood.vel); for (int n = 0; n < LuminarSongs.Strings; n++) if (p.m[n]) String(n, Song.key, at, mood.vel * 0.95f);
            marks.Enqueue((at, step)); next += each; if (++step >= LuminarSongs.Steps) { step = 0; if (!Loop) { all = true; over = next + 1.2; } }
        }
        while (marks.Count > 0 && marks.Peek().at <= clock) { Now = marks.Dequeue().step; var p = Song.steps[Now]; if (p.c >= 0 || Array.IndexOf(p.m, true) >= 0) Struck?.Invoke(p.c, p.m); }
        if (all && clock > over) Finish(true);
    }
}
