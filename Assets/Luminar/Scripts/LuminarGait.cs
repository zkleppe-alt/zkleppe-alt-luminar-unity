using System;
using System.Collections.Generic;
using UnityEngine;

// The knight standing, walking, jogging, running and creeping: an animator's own movements (the Universal Animation Library, Quaternius, CC0; Resources/Body/gait.json, made by Tools/art/gait.py),
// blended by how fast he goes and fitted to his longer legs, with whichever foot is lower always on the ground. LuminarRig asks for it whenever he's simply on his feet; everything else he does
// (climbing, swimming, riding, a blow) is still worked out there. The same sums as the phone's (Web/forge/gait.js); only left and right change hands.
public sealed class LuminarGait
{
    [Serializable] class Turn { public string joint; public float[] q; }
    [Serializable] class Clip { public string name; public int n; public float dur, cycle; public float[] hips, fly; public Turn[] turns; [NonSerialized] public Quaternion[][] at; }
    [Serializable] class Book { public Clip[] clips; }
    public static readonly string[] Joints = { "hips", "spine", "chest", "head", "arm_l", "fore_l", "thigh_l", "shin_l", "foot_l", "arm_r", "fore_r", "thigh_r", "shin_r", "foot_r" };
    const int Hips = 0, ArmL = 4, ThighL = 6, ArmR = 9, ThighR = 11;
    static Clip idle, walk, jog, sprint, creep, crouch; static bool looked;
    public static bool Ready
    {
        get
        {
            if (looked) return idle != null; looked = true; var t = Resources.Load<TextAsset>("Body/gait"); if (t == null) { Debug.LogWarning("[Luminar] Resources/Body/gait.json is missing: the knight walks the old way."); return false; }
            var by = new Dictionary<string, Clip>(); foreach (var c in JsonUtility.FromJson<Book>(t.text).clips)
            {
                c.at = new Quaternion[Joints.Length][]; for (int j = 0; j < Joints.Length; j++) { var q = Array.Find(c.turns, x => x.joint == Joints[j]).q; c.at[j] = new Quaternion[c.n]; for (int i = 0; i < c.n; i++) c.at[j][i] = new Quaternion(q[i * 4], -q[i * 4 + 1], -q[i * 4 + 2], q[i * 4 + 3]); }
                by[c.name] = c;
            }
            idle = by["idle"]; walk = by["walk"]; jog = by["jog"]; sprint = by["sprint"]; creep = by["creep"]; crouch = by["crouch"]; return true;
        }
    }

    public readonly Quaternion[] turns = new Quaternion[Joints.Length]; public Vector3 hips; float ph, t;
    static float Ss(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static Quaternion At(Clip c, int j, float ph) { float x = (ph - Mathf.Floor(ph)) * c.n; int i = Mathf.FloorToInt(x); return Quaternion.Slerp(c.at[j][i % c.n], c.at[j][(i + 1) % c.n], x - i); }
    static float Num(float[] a, int n, int w, int d, float ph) { float x = (ph - Mathf.Floor(ph)) * n; int i = Mathf.FloorToInt(x); return Mathf.Lerp(a[i % n * w + d], a[(i + 1) % n * w + d], x - i); }

    // v: metres a second. thighL, thighR: where his legs hang from his hips; shin, foot: how long they are; rest: his hips as he stands straight
    public void Pose(float v, float dt, bool low, Vector3 thighL, Vector3 thighR, float A, float B, Vector3 rest)
    {
        // steps come quicker as he speeds up, but not in proportion: the rest is longer strides
        float f = v < 1.1f ? 0.55f + 0.2f * v / 1.1f : v < 3.6f ? 0.77f + 0.53f * (v - 1.1f) / 2.5f : 1.30f + 0.16f * (v - 3.6f) / 1.8f, on = Ss(v / 0.9f), run = Mathf.Clamp01((v / f - 1.5f) / 3.7f), dash = Mathf.Clamp01((v - 4f) / 1.8f), L = A + B; Clip still = idle, go = walk;
        if (low) { still = crouch; go = creep; run = dash = 0f; f = Mathf.Max(0.3f, v / Mathf.Max(0.5f, creep.cycle * L)); f = Mathf.Min(f, 1.5f); }
        ph = (ph + dt * f) % 1f; t = (t + dt / still.dur) % 1f;
        for (int j = 0; j < Joints.Length; j++)
        {
            var q = At(still, j, t); if (on > 0f) { var w = At(go, j, ph); if (run > 0f) { var r = At(jog, j, ph); if (dash > 0f) r = Quaternion.Slerp(r, At(sprint, j, ph), dash * 0.6f); w = Quaternion.Slerp(w, r, run); } q = Quaternion.Slerp(q, w, on); } turns[j] = q;
        }
        turns[ArmL] = Quaternion.Euler(0f, 0f, -5.7f) * turns[ArmL]; turns[ArmR] = Quaternion.Euler(0f, 0f, 5.7f) * turns[ArmR];   // clear of the armor
        float down = float.MaxValue; for (int s = 0; s < 2; s++)
        {
            int j = s == 0 ? ThighL : ThighR; Vector3 hang = s == 0 ? thighL : thighR; Quaternion q = turns[Hips] * turns[j]; float y = (turns[Hips] * hang).y - hang.y + (q * new Vector3(0f, -A, 0f)).y; q = q * turns[j + 1]; y += (q * new Vector3(0f, -B, 0f)).y; q = q * turns[j + 2];
            down = Mathf.Min(down, Mathf.Min(y + (q * new Vector3(0f, -0.09f, -0.07f)).y, y + (q * new Vector3(0f, -0.09f, 0.15f)).y));   // his heel, and his toes
        }
        float side = Mathf.Lerp(Num(still.hips, still.n, 3, 0, t), Mathf.Lerp(Num(go.hips, go.n, 3, 0, ph), Num(jog.hips, jog.n, 3, 0, ph), run), on), fly = Num(jog.fly, jog.n, 1, 0, ph) * run * on * 0.55f;
        hips = new Vector3(rest.x - side * L * 0.7f, rest.y - L - 0.09f - down + fly * L, rest.z);
    }
}
