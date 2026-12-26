using System;
using System.Collections.Generic;
using UnityEngine;

// How each kind of weapon is carried and swung: the phone's numbers (Resources/Forge/moves.json, written by Tools/art/homestead.js out of
// Web/forge/moves.js, where the whole of it is explained) and the phone's sums.
//   A POSE   [x, y, z, dx, dy, dz, left]: the middle of his right fist and which way the weapon points from it, in his own space (x his LEFT,
//            y up, z before him), and how far up the weapon the left hand holds.
//   HEFT     0 light, 1 heavy: the pull back, the hang, the head trailing the hands, the check on what it strikes, the carrying on past.
public static class LuminarSwing
{
    [Serializable] public class Blow { public string id; public float[] back, land, through, turn; public float side, deep; public Vector3 Turn => new Vector3(turn[0], turn[1], turn[2]); }
    [Serializable] public class Kind { public string id; public float heft, slide; public float[] rest; public Blow[] blows; public Blow Of(string b) => Array.Find(blows, q => q.id == b) ?? blows[0]; }
    [Serializable] class Book { public Kind[] kinds; public float[] ward; }
    static Dictionary<string, Kind> kinds; static float[] ward = { -0.06f, 1.18f, 0.45f, 0.62f, 0.74f, 0.20f, 0f };
    public static float[] Ward { get { Of(""); return ward; } }
    public static Kind Of(string id)
    {
        if (kinds == null) { kinds = new Dictionary<string, Kind>(); var t = Resources.Load<TextAsset>("Forge/moves"); if (t == null) Debug.LogWarning("[Luminar] Resources/Forge/moves.json is missing: weapons will hang from his hand."); else { var b = JsonUtility.FromJson<Book>(t.text); foreach (var k in b.kinds) kinds[k.id] = k; ward = b.ward; } }
        return kinds.TryGetValue(id, out var q) ? q : null;
    }

    public static void Mix(float[] o, float[] a, float[] b, float u, float v) { for (int i = 0; i < 7; i++) o[i] = a[i] + (b[i] - a[i]) * (i > 2 && i < 6 ? v : u); }
    static float Marks(float h, float hit) => hit * (0.58f + 0.14f * h);
    // the whole turn he makes with some of them, to his left: how far round he is (0..1); the blow lands as he comes back to face it
    public static float Spun(float u, float hit) { float x = Mathf.Clamp01(u / hit); return x * x * (3f - 2f * x); }
    public static float Past(float h) => 0.09f + 0.08f * h;
    public static float Stop(float h) => 0.025f + 0.065f * h;
    // where the weapon is u seconds into a blow that lands at `hit`, begun from the pose `from`. False: it's over, let it come back
    public static bool Pose(float[] o, Blow b, float h, float u, float hit, float[] from, bool struck, bool straight)
    {
        float t = straight ? 0f : Marks(h, hit), x; if (u < t) { x = 1f - Mathf.Pow(1f - u / t, 2f + 1.2f * h); Mix(o, from, b.back, x, x); return true; }
        if (u < hit) { x = (u - t) / (hit - t); Mix(o, b.back, b.land, Mathf.Pow(x, 1.4f + 0.9f * h), Mathf.Pow(x, 2f + 2.1f * h)); return true; }
        u -= hit; if (struck) { if (u < Stop(h)) { b.land.CopyTo(o, 0); return true; } u -= Stop(h); }
        if (u < Past(h)) { x = 1f - Mathf.Pow(1f - u / Past(h), 2f); Mix(o, b.land, b.through, x, x); return true; }
        return false;
    }
    // what his body does with it: twist and hips (degrees, + his right shoulder back), lean (degrees forward), drop (metres), step (0..1)
    public struct Body { public float twist, hips, lean, drop, step; }
    public static Body BodyOf(Blow b, float h, float u, float hit, float swing, bool held)
    {
        float t = Marks(h, hit), w = held ? 1f : Mathf.Clamp01(u / t), s = held ? 0f : Mathf.Clamp01((u - t) / (hit - t)), a = held ? 0f : Mathf.Clamp01((u - hit - Past(h)) / Mathf.Max(0.05f, swing - hit - Past(h)));
        w = 1f - Mathf.Pow(1f - w, 2f); a = a * a * (3f - 2f * a); float e = Mathf.Pow(s, 1.2f), q = Mathf.Pow(s, 0.6f), k = 1f - a;
        return new Body { twist = b.side * (w * (15f + 20f * h) - e * (30f + 34f * h)) * k, hips = b.side * (w * (4f + 12f * h) - q * (8f + 24f * h)) * k, lean = (-w * (3f + 9f * h) + e * (11f + 24f * h + 50f * b.deep)) * k, drop = (w * 0.02f * h + e * (0.02f + 0.10f * h + b.deep)) * k, step = (0.35f * w * h + e * (0.45f + 0.55f * h)) * k };
    }
    // his legs under it, both feet on the ground: the left one steps out, the right one goes back on its toes. a, b: thigh and shin (metres).
    // hips: how far they come down (metres, below nought); each leg: thigh (- forward), knee, ankle, in degrees
    public struct Stance { public float hips; public float[] left, right; }
    public static Stance Legs(float drop, float step, float a, float b)
    {
        float L = a + b, H = Mathf.Min(L - drop, Mathf.Sqrt(Mathf.Max(0.05f, 0.97f * L * L - 0.176f * step * step))); if (step < 0.01f && drop < 0.005f) H = L; H = Mathf.Max(0.36f, H);
        float[] Leg(float f, float up, float toe) { float h = H - up, d = Mathf.Min(L * 0.9999f, Mathf.Sqrt(h * h + f * f)), t = (Mathf.Acos(Mathf.Clamp01((a * a + d * d - b * b) / (2f * a * d))) + Mathf.Atan2(f, h)) * 57.2958f, k = 180f - Mathf.Acos(Mathf.Max(-1f, Mathf.Min(1f, (a * a + b * b - d * d) / (2f * a * b)))) * 57.2958f; return new[] { -t, k, t - k + toe }; }
        return new Stance { hips = H - L, left = Leg(0.42f * step, 0f, 0f), right = Leg(-0.32f * step, 0.05f * step, 24f * step) };
    }
}
