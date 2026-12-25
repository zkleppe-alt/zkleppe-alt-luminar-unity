using System;
using System.Collections.Generic;

// The music, made in code and nothing recorded (the browser's minstrels.js and lyre.js, the same voices and the same
// arrangement, rendered ahead into a buffer instead of played live on a Web Audio graph):
//   recorder (the tune: a sine with a little octave, breath at each note's start, vibrato that grows as the note is held)
//   lute (each bar's chord struck and broken; a sawtooth through a closing low-pass) · harp (rippling chord tones, the
//   second time through) · hurdy-gurdy (the drone on the keynote, its fifth and octave, with the trompette's buzz on the
//   beat) · frame drum (soft, on the strong beats) · all into a stone-hall reverb.
// The lyre's strings are the lute's pluck, one note at a time (Pluck), for the knight's own playing.
// Pure C#: no Unity here (LuminarMusic turns the samples into an AudioClip), so it can be heard outside Unity too.
public static class LuminarSynth
{
    public const int Rate = 32000;
    [Serializable] public class Song { public string name, key; public int tempo, bar; public float pick; public bool minor; public int[] pitch; public float[] beats; public string[] chords; public string[] verse1, verse2; }

    static float Hz(float m) => 440f * (float)Math.Pow(2, (m - 69) / 12.0);
    static readonly Dictionary<char, int> Root = new Dictionary<char, int> { { 'C', 0 }, { 'D', 2 }, { 'E', 4 }, { 'F', 5 }, { 'G', 7 }, { 'A', 9 }, { 'B', 11 } };
    static int[] ChordNotes(string c, int oct)
    {
        int r = Root[c[0]] + (c.Length > 1 && c[1] == '#' ? 1 : 0); bool minor = c.EndsWith("m");
        return new[] { 12 * (oct + 1) + r, 12 * (oct + 1) + r + (minor ? 3 : 4), 12 * (oct + 1) + r + 7 };
    }
    static int KeyRoot(string key, int oct) => 12 * (oct + 1) + Root[key[0]] + (key.Length > 1 && key[1] == '#' ? 1 : 0);

    // ---------- the voices: each adds itself into the dry and the reverb's buffers ----------
    sealed class Mix { public float[] dry, wet; public Random rnd = new Random(7); }
    static void Add(Mix m, int i, float v, float send) { if (i < 0 || i >= m.dry.Length) return; m.dry[i] += v; m.wet[i] += v * send; }

    // a plucked string: a bright attack falling quickly to a long tail, the tone darkening as it fades
    static void PluckInto(Mix m, float f, float t, float vel, float dec, float bright, bool harp)
    {
        int i0 = (int)(t * Rate), n = (int)((dec + 0.05f) * Rate);
        double p1 = 0, p2 = 0, p3 = 0; float lp = 0f, lp2 = 0f;
        float send = harp ? 0.6f : 0.35f;
        for (int k = 0; k < n; k++)
        {
            float tt = k / (float)Rate;
            float env = tt < 0.006f ? vel * tt / 0.006f : tt < 0.09f ? vel * (float)Math.Exp(Math.Log(0.35) * (tt - 0.006f) / 0.084f) : vel * 0.35f * (float)Math.Exp(Math.Log(0.0001 / 0.35) * (tt - 0.09f) / Math.Max(0.01f, dec - 0.09f));
            p1 += f / Rate; p2 += 2 * f / Rate; p3 += 1.003 * f / Rate;
            float a = harp ? (float)Math.Sin(p1 * Math.PI * 2) : (float)(2 * (p1 - Math.Floor(p1 + 0.5)));
            float b = Tri(p2) * 0.35f;
            float c = harp ? Tri(p3) * 0.4f : ((p3 - Math.Floor(p3)) < 0.5 ? 0.12f : -0.12f);
            float cut = bright * (float)Math.Pow(0.18, Math.Min(1.0, tt / (dec * 0.7)));
            float al = 1f - (float)Math.Exp(-2 * Math.PI * Math.Max(300f, cut) / Rate);
            lp += al * ((a + b + c) - lp); lp2 += al * (lp - lp2);   // two poles: the browser's biquad, near enough
            Add(m, i0 + k, lp2 * env, send);
        }
    }
    static float Tri(double p) { double x = p - Math.Floor(p); return (float)(x < 0.5 ? 4 * x - 1 : 3 - 4 * x); }

    static void Recorder(Mix m, float f, float t, float d, float vel)
    {
        int i0 = (int)(t * Rate), n = (int)(d * 0.94f * Rate) + Rate / 20;
        float end = d * 0.94f; double ph = 0; float bp1 = 0, bp2 = 0;
        float vStart = Math.Min(0.35f, d * 0.5f), vFull = Math.Min(0.7f, d);
        for (int k = 0; k < n; k++)
        {
            float tt = k / (float)Rate;
            float env = tt < 0.035f ? vel * 1.15f * tt / 0.035f : tt < 0.1f ? vel * (1.15f - 0.15f * (tt - 0.035f) / 0.065f) : tt < end - 0.06f ? vel : tt < end ? vel * (end - tt) / 0.06f : 0f;
            float depth = tt < vStart ? 0f : tt < vFull ? f * 0.006f * (tt - vStart) / Math.Max(0.001f, vFull - vStart) : f * 0.006f;
            float fn = f + depth * (float)Math.Sin(2 * Math.PI * 5.2 * tt);
            ph += fn / Rate;
            float v = (float)Math.Sin(ph * Math.PI * 2) + Tri(ph * 2) * 0.06f;
            if (tt < 0.12f)   // the breath: band-passed noise
            {
                float nz = (float)(m.rnd.NextDouble() * 2 - 1) * (1f - tt / 0.12f);
                bp1 += 0.25f * (nz - bp1); bp2 += 0.25f * (bp1 - bp2);
                v += (bp1 - bp2) * 2.5f * 0.25f;
            }
            Add(m, i0 + k, v * env, 0.5f);
        }
    }

    static void Drum(Mix m, float t, float vel)
    {
        int i0 = (int)(t * Rate), n = (int)(0.5f * Rate); double ph = 0; float bp1 = 0, bp2 = 0;
        for (int k = 0; k < n; k++)
        {
            float tt = k / (float)Rate;
            float f = 110f * (float)Math.Pow(58.0 / 110.0, Math.Min(1.0, tt / 0.18));
            ph += f / Rate;
            float env = tt < 0.006f ? vel * tt / 0.006f : vel * (float)Math.Exp(Math.Log(0.0001) * (tt - 0.006f) / 0.444f);
            float v = (float)Math.Sin(ph * Math.PI * 2);
            if (tt < 0.08f) { float nz = (float)(m.rnd.NextDouble() * 2 - 1) * (float)Math.Pow(1 - tt / 0.08f, 3); bp1 += 0.16f * (nz - bp1); bp2 += 0.16f * (bp1 - bp2); v += (bp1 - bp2) * 0.35f * 3f; }
            Add(m, i0 + k, v * env, 0.3f);
        }
    }

    static void Drone(Mix m, int root, float t, float dur, float beat, float vel)
    {
        int i0 = (int)(t * Rate), n = (int)(dur * Rate);
        var parts = new[] { (root - 12, 0.5f), (root - 5, 0.35f), (root, 0.18f) };
        var ph = new double[3]; double tph = 0; float lpA = 0, lpB = 0, tb1 = 0, tb2 = 0;
        float al = 1f - (float)Math.Exp(-2 * Math.PI * 950 / Rate);
        float tf = Hz(root) * 4, ta = Math.Min(0.9f, 2 * (float)Math.PI * tf / Rate);
        for (int k = 0; k < n; k++)
        {
            float tt = k / (float)Rate;
            float env = tt < 1.2f ? vel * tt / 1.2f : tt > dur - 1f ? vel * Math.Max(0f, (dur - tt) / 1f) : vel;
            float s = 0f;
            for (int j = 0; j < 3; j++) { ph[j] += Hz(parts[j].Item1) / Rate; s += (float)(2 * (ph[j] - Math.Floor(ph[j] + 0.5))) * parts[j].Item2; }
            // the trompette: a buzz that pulses on each beat
            tph += Hz(root) / Rate;
            float sq = (tph - Math.Floor(tph)) < 0.5 ? 1f : -1f;
            float bt = tt - 0.6f; float pulse = 0f;
            if (bt > 0 && tt < dur - 0.8f) { float ph2 = bt % beat; pulse = ph2 < 0.02f ? 0.05f * ph2 / 0.02f : 0.05f * (float)Math.Exp(Math.Log(0.002) * (ph2 - 0.02f) / Math.Max(0.01f, beat * 0.45f - 0.02f)); }
            tb1 += ta * (sq * pulse - tb1); tb2 += ta * (tb1 - tb2);
            s += (tb1 - tb2) * 3f;
            lpA += al * (s - lpA); lpB += al * (lpA - lpB);
            Add(m, i0 + k, lpB * env, 0.3f);
        }
    }

    // one pass of the tune from time t (seconds); returns its length
    static float Pass(Mix m, Song S, float t, bool harp)
    {
        float b = 60f / S.tempo, at = 0f;
        for (int i = 0; i < S.pitch.Length; i++) { if (S.pitch[i] >= 0) Recorder(m, Hz(S.pitch[i]), t + at * b, S.beats[i] * b, 0.11f); at += S.beats[i]; }
        float total = at;
        int root = KeyRoot(S.key, 3);
        Drone(m, root, t, total * b, b, 0.045f);
        int bars = (int)Math.Ceiling((total - S.pick) / S.bar);
        for (int i = 0; i < bars; i++)
        {
            float b0 = S.pick + i * S.bar;
            var cs = (i < S.chords.Length ? S.chords[i] : S.chords[S.chords.Length - 1]).Split('|');
            for (int k = 0; k < cs.Length; k++)
            {
                float s0 = b0 + k * ((float)S.bar / cs.Length); var ns = ChordNotes(cs[k], 3);
                for (int j = 0; j < 3; j++) PluckInto(m, Hz(ns[j]), t + s0 * b + j * 0.028f, 0.07f, 2.0f, 2600f, false);
                if (S.bar == 4 && cs.Length == 1) for (int j = 0; j < 3; j++) PluckInto(m, Hz(ns[j]), t + (s0 + 2) * b + j * 0.028f, 0.042f, 2.0f, 2600f, false);
                if (S.bar == 3) PluckInto(m, Hz(ns[2] + (m.rnd.NextDouble() < 0.5 ? 0 : -12)), t + (s0 + 2) * b, 0.05f, 1.2f, 2200f, false);
                if (harp)
                {
                    var ar = new[] { ns[0] + 12, ns[1] + 12, ns[2] + 12, ns[0] + 24 }; int steps = (int)Math.Round(((float)S.bar / cs.Length) * 2);
                    for (int s = 0; s < steps; s++) PluckInto(m, Hz(ar[s % 4]), t + (s0 + s * 0.5f) * b, 0.035f, 2.4f, 4200f, true);
                }
            }
            if (harp || i % 2 == 0) { Drum(m, t + b0 * b, 0.16f); Drum(m, t + (b0 + 2) * b, 0.16f * (S.bar == 4 ? 0.5f : 0.35f)); }
        }
        return total * b;
    }

    // a stone hall: four combs and two all-passes, its tail darkened, then mixed back under the dry sound
    static void Hall(Mix m, float[] outp)
    {
        int[] combs = { 1557, 1617, 1491, 1422 }, alls = { 556, 341 };
        var cb = new float[combs.Length][]; var ci = new int[combs.Length]; var cf = new float[combs.Length];
        for (int j = 0; j < combs.Length; j++) cb[j] = new float[combs[j] * Rate / 44100 + 1];
        var ab = new float[alls.Length][]; var ai = new int[alls.Length];
        for (int j = 0; j < alls.Length; j++) ab[j] = new float[alls[j] * Rate / 44100 + 1];
        float lp = 0f, al = 1f - (float)Math.Exp(-2 * Math.PI * 3800 / Rate);
        for (int i = 0; i < outp.Length; i++)
        {
            float x = m.wet[i] * 0.42f, y = 0f;
            for (int j = 0; j < combs.Length; j++)
            {
                float o = cb[j][ci[j]]; cf[j] = o * 0.7f + cf[j] * 0.3f;
                cb[j][ci[j]] = x + cf[j] * 0.84f; ci[j] = (ci[j] + 1) % cb[j].Length; y += o;
            }
            y *= 0.25f;
            for (int j = 0; j < alls.Length; j++) { float o = ab[j][ai[j]]; ab[j][ai[j]] = y + o * 0.5f; y = o - y * 0.5f; ai[j] = (ai[j] + 1) % ab[j].Length; }
            lp += al * (y - lp);
            outp[i] = m.dry[i] + lp;
        }
    }

    // a hymn played twice through (the harp joins the second time), as an inn's bard plays a request; also where each pass starts
    public static float[] Render(Song S, out float secondPass, out float beat)
    {
        beat = 60f / S.tempo; float total = 0f; foreach (var x in S.beats) total += x;
        float one = total * beat, t0 = 0.3f;
        int n = (int)((t0 + one * 2 + 0.6f + 3.5f) * Rate);
        var m = new Mix { dry = new float[n], wet = new float[n] };
        Pass(m, S, t0, false);
        secondPass = t0 + one + 0.6f;
        Pass(m, S, secondPass, true);
        var outp = new float[n];
        Hall(m, outp);
        float peak = 0f; foreach (var v in outp) peak = Math.Max(peak, Math.Abs(v));
        if (peak > 0.0001f) { float g = 0.85f / peak; for (int i = 0; i < n; i++) outp[i] *= g; }
        return outp;
    }

    // one plucked lyre string (or a chord's note), a little reverb on it, normalised to a comfortable level
    public static float[] Pluck(int midi, float seconds = 2.2f)
    {
        int n = (int)(seconds * Rate);
        var m = new Mix { dry = new float[n], wet = new float[n] };
        PluckInto(m, Hz(midi), 0.005f, 0.5f, seconds - 0.2f, 3000f, false);
        var outp = new float[n]; Hall(m, outp);
        float peak = 0f; foreach (var v in outp) peak = Math.Max(peak, Math.Abs(v));
        if (peak > 0.0001f) { float g = 0.6f / peak; for (int i = 0; i < n; i++) outp[i] *= g; }
        return outp;
    }
}
