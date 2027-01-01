using System.Collections.Generic;
using UnityEngine;

// The artist's guardians two to ten and Abaddon (Resources/Demons/g_<name>_painted, made by Tools/art/foes/guardians.py), put on in place of the shapes the chapels were built with.
// Every part turns on its own joint: trunk, head, arms, legs, cape or hair, wings, tail, tentacles; what's in a hand goes with the hand. Each frame it takes the pose of what
// LuminarChapelEncounter says it is doing: its wind-up draws back as long as the wind-up lasts, its blow comes as the blow lands. It changes nothing of the fight.
public sealed class LuminarGuardianForm : MonoBehaviour
{
    // what each does when it winds up
    public enum Way { Strike, Two, Cast, Rush, Sweep, Sink }
    public sealed class Kind { public string id, name; public float tall, hover, heavy = 1f; public int lead = 1; public bool glides, upright;   // upright: what it carries stands head up in its hand, and is laid back over the shoulder to strike
         public Color light; }   // lead: 1 its right hand has the weapon, -1 its left
    public static readonly Kind[] Kinds =
    {
        null,
        new Kind { id = "wraith", name = "Iron Wraith", tall = 3.5f, hover = 0.1f, glides = true, light = new Color(0.6f, 0.9f, 0.75f) },
        new Kind { id = "g_tide", name = "Tide Specter", tall = 3.9f, glides = true, upright = true, light = new Color(0.4f, 1f, 0.85f) },
        new Kind { id = "g_root", name = "Root Fiend", tall = 4.2f, heavy = 1.5f, light = new Color(0.72f, 1f, 0.3f) },
        new Kind { id = "g_ember", name = "Ember Hollow", tall = 3.9f, hover = 0.22f, glides = true, light = new Color(1f, 0.55f, 0.2f) },
        new Kind { id = "g_frost", name = "Frost Revenant", tall = 4.0f, hover = 0.16f, lead = -1, glides = true, light = new Color(0.5f, 0.85f, 1f) },
        new Kind { id = "g_char", name = "Char Demon", tall = 3.9f, lead = -1, heavy = 1.15f, light = new Color(1f, 0.45f, 0.15f) },
        new Kind { id = "g_thunder", name = "Thunder Lord", tall = 4.3f, lead = -1, heavy = 1.4f, upright = true, light = new Color(0.6f, 0.8f, 1f) },
        new Kind { id = "g_paladin", name = "Dark Paladin", tall = 4.1f, light = new Color(0.7f, 0.35f, 1f) },
        new Kind { id = "g_void", name = "Void Champion", tall = 4.3f, light = new Color(0.65f, 0.4f, 1f) },
        null,
    };
    // Abaddon, a shape for each phase: the Deceiver, the Destroyer, the last of him
    public static readonly Kind[] Abaddon =
    {
        new Kind { id = "g_ab1", name = "The Deceiver", tall = 5.6f, hover = 0.12f, heavy = 1.2f, glides = true, light = new Color(1f, 0.4f, 0.3f) },
        new Kind { id = "g_ab2", name = "The Destroyer", tall = 6.6f, hover = 0.25f, heavy = 1.1f, lead = -1, glides = true, light = new Color(1f, 0.35f, 0.2f) },
        new Kind { id = "g_ab3", name = "The last of him", tall = 6.7f, hover = 0.12f, glides = true, light = new Color(1f, 0.5f, 0.15f) },
    };

    LuminarChapelEncounter W; Kind kind; Transform follow, art; LuminarPaintedFoe.Solid form; readonly Dictionary<string, Transform> by = new Dictionary<string, Transform>(); readonly Dictionary<string, Quaternion> turn = new Dictionary<string, Quaternion>(); readonly List<MeshRenderer> skins = new List<MeshRenderer>();
    readonly Transform[] tents = new Transform[8]; Transform heart; Light fire; MaterialPropertyBlock block; float t, walk, pace, hurt, hp = -1f, dead = -1f, wake, size, spin, own = 1f; Vector3 was; readonly float[] cur = new float[16]; static Mesh ball; static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    public bool mirage;   // one of the Dark Paladin's reflections: it throws no shadow and has no light of its own

    // on: the thing it stands in for (its old shapes are put away). tall: how high, in metres, whatever that thing's own size
    public static LuminarGuardianForm Make(LuminarChapelEncounter w, Transform on, Kind kind, bool mirage = false)
    {
        if (kind == null || on == null) return null; var s = LuminarPaintedFoe.Whole(kind.id); if (s == null) return null;
        foreach (var f in on.GetComponentsInChildren<MeshFilter>(true)) f.sharedMesh = null;   // (emptied, not switched off: the fight hides and shows all its renderers as it sinks and rises)
        foreach (var l in on.GetComponentsInChildren<Light>(true)) l.enabled = false;
        var g = new GameObject("Look"); g.transform.SetParent(on, false); var b = g.AddComponent<LuminarGuardianForm>(); b.W = w; b.kind = kind; b.follow = on; b.form = s; b.mirage = mirage; b.Build(); return b;
    }
    void Build()
    {
        if (ball == null) ball = new LuminarHuntArt.Shape().Ball(0xffffff, Vector3.zero, Vector3.one, default, 0f, 12, 8).Mesh("Form's light"); own = Mathf.Max(0.01f, follow.lossyScale.y); size = kind.tall / Mathf.Max(0.1f, form.high) / own; block = new MaterialPropertyBlock();
        float foot = 0f; var cc = follow.GetComponent<CharacterController>(); if (cc != null) foot = cc.center.y - cc.height / 2f; art = new GameObject("Form").transform; art.SetParent(transform, false); art.localPosition = Vector3.up * foot; art.localScale = Vector3.one * size;
        foreach (var p in form.parts) { int k = p.name.IndexOf('@'); if (k < 0) Joint(p.name, p.at); } foreach (var p in form.parts) { int k = p.name.IndexOf('@'); string to = k < 0 ? p.name : p.name.Substring(k + 1); var at = by.TryGetValue(to, out var j) ? j : art; var r = LuminarHuntArt.Put(k < 0 ? "Hide" : p.name.Substring(0, k), at, p.mesh, form.skin).GetComponent<MeshRenderer>(); if (mirage) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; skins.Add(r); }
        for (int i = 0; i < 8; i++) by.TryGetValue("t" + i, out tents[i]); Vector3 hd = Where("hd");
        for (int i = 0; i < form.eyes.Count; i++)
        {
            var (p, r, c) = form.eyes[i]; var col = new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f); bool big = r > 0.05f; Transform on = by[big || !by.ContainsKey("hd") ? "body" : "hd"]; var e = LuminarHuntArt.Put(big ? "Heart" : "Eye", on, ball, LuminarFx.Glow(big ? Color.Lerp(col, Color.white, 0.25f) : col)).transform; e.localPosition = p - (big || !by.ContainsKey("hd") ? Vector3.zero : hd); e.localScale = big ? new Vector3(r, r, r * 0.7f) : new Vector3(r * 0.8f, r * 0.55f, r * 0.6f); if (big) heart = e;
        }
        if (!mirage) { fire = new GameObject("Its light").AddComponent<Light>(); fire.transform.SetParent(by["body"], false); fire.transform.localPosition = new Vector3(0, form.high * 0.62f, 1.1f); fire.type = LightType.Point; fire.range = 9f; fire.intensity = 1.8f; fire.color = kind.light; fire.shadows = LightShadows.None; }
        was = follow.position;
    }
    Vector3 Where(string n) { var p = form.parts.Find(q => q.name == n); return p != null ? p.at : Vector3.zero; }
    void Joint(string n, Vector3 at)
    {
        if (by.ContainsKey(n)) return; var g = new GameObject(n).transform; if (n == "body" || n[0] == 't' && n.Length == 2 || n == "lL" || n == "lR") g.SetParent(art, false); else { if (!by.ContainsKey("body")) Joint("body", Vector3.zero); g.SetParent(by["body"], false); }   // (legs and tentacles stay on the floor as the trunk leans)
        g.localPosition = at; by[n] = g;
    }
    public void Fall() { dead = 0f; transform.SetParent(null, true); }
    void OnEnable() { wake = 0f; }

    void LateUpdate()
    {
        float dt = Mathf.Min(0.05f, Time.deltaTime); if (dt <= 0f || art == null) return; t += dt; wake += dt; bool gone = dead >= 0f; if (!gone && (follow == null || W == null)) return; var now = gone ? LuminarChapelEncounter.Doing.Reels : W.Now;
        if (gone) { dead += dt; if (dead > 3.2f) { Destroy(gameObject); return; } } else { Vector3 d = follow.position - was; d.y = 0f; float v = d.magnitude / dt; was = follow.position; if (v > 30f) v = 0f; pace += (v - pace) * Mathf.Min(1f, dt * 8f); walk += pace * dt * (kind.glides ? 1.2f : 2.1f / kind.heavy); float left = W.guardianHealth.HP; if (hp >= 0f && left < hp) hurt = 0.3f; hp = left; } hurt = Mathf.Max(0f, hurt - dt);
        float up = gone ? 1f - Mathf.SmoothStep(0f, 1f, (dead - 1.9f) / 1.2f) : 1f; art.localScale = Vector3.one * (size * Mathf.Max(0.001f, up)); Pose(dt, now, gone);
        bool wind = now == LuminarChapelEncounter.Doing.Winds; float fl = hurt > 0.18f ? 0.35f : 0f, red = wind ? 0.10f * W.Winding : 0f, white = gone ? Mathf.Pow(Mathf.Clamp01(dead / 2.3f), 2f) * (0.8f + 0.2f * Mathf.Sin(t * 29f)) : 0f; block.SetColor(Emission, new Color(fl + red + white, fl + white, fl + white)); foreach (var r in skins) if (r != null) r.SetPropertyBlock(block);
        if (heart != null) { float b = 1f + 0.06f * Mathf.Sin(t * 3.1f) + (wind ? 0.25f * W.Winding : 0f); heart.localScale = new Vector3(HeartR * b, HeartR * b, HeartR * 0.7f * b); } if (fire != null) fire.intensity = (1.6f + 0.25f * Mathf.Sin(t * 5.3f) + (wind ? 1.4f * W.Winding : 0f)) * up;
    }
    float HeartR { get { foreach (var (p, r, c) in form.eyes) if (r > 0.05f) return r; return 0.1f; } }
    // turn a joint: x nods it forward, y turns it to its right, z tips it to its left (degrees)
    void Turn(string n, float x, float y, float z) { if (by.TryGetValue(n, out var j)) j.localRotation = Quaternion.Euler(x, y, z); }

    void Pose(float dt, LuminarChapelEncounter.Doing now, bool gone)
    {
        // trunk: nod, turn, tip, height; head: nod, turn; lead arm: swing (back +), out; other arm the same; legs: a stride; cape; wings; spin
        float k = gone ? 0f : W.Winding, e = k * k * (3f - 2f * k), rate = 6f / Mathf.Sqrt(kind.heavy), bx = 2f, by9 = 0f, bz = 0f, y = Mathf.Sin(t * 1.6f) * (kind.hover > 0f ? 0.07f : 0.012f), hx = Mathf.Sin(t * 0.9f) * 2.5f, hy = Mathf.Sin(t * 0.55f) * 8f, ax = Mathf.Sin(t * 1.3f) * 3f, az = 3f, ox = -Mathf.Sin(t * 1.3f) * 3f, oz = 3f, cape = 2f + Mathf.Sin(t * 1.1f) * 2.5f, wing = 8f + Mathf.Sin(t * 1.9f) * 7f, legs = 0f, crouch = 0f; bool turning = false; var way = gone ? Way.Strike : W.Wave; if (pace > 5f && (now == LuminarChapelEncounter.Doing.Rests || now == LuminarChapelEncounter.Doing.Comes)) { now = LuminarChapelEncounter.Doing.Strikes; way = Way.Rush; }   // (in the middle of its charge)
        float go = Mathf.Clamp01(pace / 2.2f);
        switch (now)
        {
            case LuminarChapelEncounter.Doing.Reels: rate = 8f; bx = -14f + Mathf.Sin(t * 6f) * 3f; bz = Mathf.Sin(t * 3.2f) * 6f; hx = 20f + Mathf.Sin(t * 4f) * 5f; ax = 18f; az = 20f; ox = 12f; oz = 24f; crouch = 0.05f; wing = -12f; break;
            case LuminarChapelEncounter.Doing.Roars: case LuminarChapelEncounter.Doing.Rises: rate = 9f; bx = -14f; hx = -26f; ax = ox = -32f; az = oz = 58f; bz = Mathf.Sin(t * 40f) * 1.2f; y += 0.05f; cape = 14f; wing = 42f + Mathf.Sin(t * 20f) * 6f; break;
            case LuminarChapelEncounter.Doing.Winds:
                rate = 5f + e * 8f; bz = Mathf.Sin(t * 28f) * 0.7f * e; wing = 8f + 34f * e; cape = 2f + 8f * e;
                if (way == Way.Two) { ax = ox = -165f * e; az = oz = 8f; bx = -16f * e; hx = -16f * e; y += 0.12f * e; }
                else if (way == Way.Cast) { ox = -95f * e; oz = 8f; ax = 16f * e; az = 14f * e; bx = 4f; by9 = -14f * e * kind.lead; }
                else if (way == Way.Rush) { bx = 24f * e; hx = -16f * e; ax = ox = 40f * e; az = oz = 16f * e; crouch = 0.07f * e; legs = 16f * e; }
                else if (way == Way.Sweep) { ax = ox = -50f * e; az = oz = 72f * e; by9 = -50f * e; bx = 5f; }
                else if (way == Way.Sink) { ax = ox = -150f * e; bx = 12f * e; y -= kind.tall * 0.55f * e * e; }
                else { ax = -150f * e; az = 26f * e; ox = 18f * e; by9 = 30f * e * kind.lead; bx = -9f * e; crouch = 0.02f * e; } break;
            case LuminarChapelEncounter.Doing.Strikes: rate = 24f; wing = -14f; cape = 20f;
                if (way == Way.Two) { ax = ox = -32f; bx = 30f; hx = 12f; crouch = 0.08f; } else if (way == Way.Cast) { ox = -86f; bx = 8f; by9 = 10f * kind.lead; } else if (way == Way.Rush) { bx = 30f; hx = -24f; ax = ox = 50f; az = oz = 20f; if (!kind.glides) legs = Mathf.Sin(walk) * 34f; } else if (way == Way.Sweep) { ax = ox = -20f; az = oz = 80f; turning = true; } else if (way == Way.Sink) { bx = 16f; } else { ax = -48f; az = -14f; by9 = -42f * kind.lead; bx = 20f; ox = 26f; oz = 20f; legs = 18f; } break;
            case LuminarChapelEncounter.Doing.Rests: rate = 5f; bx = 15f; hx = 14f; ax = ox = -8f + Mathf.Sin(t * 5f) * 1.5f; az = oz = 4f; y += Mathf.Sin(t * 5f) * 0.015f; crouch = 0.04f; wing = -6f; break;
            case LuminarChapelEncounter.Doing.Flies: rate = 9f; bx = 26f; hx = -22f; ax = ox = 34f; az = oz = 22f; cape = 30f; wing = 16f + Mathf.Sin(t * 11f) * 44f; y += Mathf.Sin(t * 11f) * -0.06f; break;
            default: if (go > 0.1f) { bx = 2f + 7f * go; cape = 2f + 16f * go; if (!kind.glides) { float s = Mathf.Sin(walk); legs = s * 24f * go; ax += -s * 15f * go * kind.lead; ox += s * 15f * go * kind.lead; y += Mathf.Abs(Mathf.Cos(walk)) * 0.035f * kind.heavy * go; bz = s * 1.6f * kind.heavy * go; } } break;
        }
        if (now == LuminarChapelEncounter.Doing.Winds && go > 0.15f && !kind.glides) legs += Mathf.Sin(walk) * 20f * go;
        if (gone) { float u = Mathf.Clamp01(dead / 0.9f), f = Mathf.SmoothStep(0f, 1f, (dead - 0.8f) / 0.9f); rate = 9f; bx = Mathf.Lerp(-16f, 34f, f) * u; hx = Mathf.Lerp(-24f, 34f, f); ax = ox = Mathf.Lerp(-40f, 8f, f); az = oz = Mathf.Lerp(46f, 6f, f); crouch = 0.24f * f; bz = Mathf.Sin(t * 23f) * 2f * (1f - f); wing = Mathf.Lerp(30f, -20f, f); cape = 6f; }
        if (kind.upright && !gone) { if (now == LuminarChapelEncounter.Doing.Winds && ax < 0f) ax *= 0.5f; if (now == LuminarChapelEncounter.Doing.Strikes && (way == Way.Two || way == Way.Strike)) ax = 44f; }
        // crowded in a hall, or off the floor: the fight moves the thing itself; this only leans on it
        float q = Mathf.Min(1f, dt * rate); var T = new[] { bx, by9, bz, y, hx, hy, ax, az, ox, oz, legs, cape, wing, crouch }; for (int i = 0; i < T.Length; i++) cur[i] += (T[i] - cur[i]) * q; if (turning) spin += dt * 900f; else spin = Mathf.MoveTowards(Mathf.Repeat(spin, 360f), spin % 360f > 180f ? 360f : 0f, dt * 700f);
        float hop = (kind.hover + cur[3]) - cur[13] * form.high * 0.5f; bool feet = by.ContainsKey("lL"); Turn("body", cur[0], cur[1] + spin, cur[2]); by["body"].localPosition = Vector3.up * hop; float Out(string n, float v) => Where(n).x >= 0f ? v : -v;
        // the trunk turns about its hips, not the floor
        { float hip = form.high * (feet ? 0.36f : 0.2f); Quaternion b = by["body"].localRotation; by["body"].localPosition += Vector3.up * hip - b * (Vector3.up * hip); }
        Turn("hd", cur[4], cur[5], 0f); string a = kind.lead > 0 ? "aR" : "aL", o = kind.lead > 0 ? "aL" : "aR"; Turn(a, cur[6], 0f, Out(a, cur[7])); Turn(o, cur[8], 0f, Out(o, cur[9]));
        if (feet) { float bend = cur[13] * 60f; Turn("lR", cur[10] - bend, spin, 0f); Turn("lL", -cur[10] - bend, spin, 0f); foreach (string n in new[] { "lR", "lL" }) { Vector3 w = Where(n); by[n].localPosition = Quaternion.Euler(0f, spin, 0f) * new Vector3(w.x, w.y + hop * 0.6f, w.z); } }
        Turn("cape", cur[11], 0f, Mathf.Sin(t * 0.8f) * 1.5f); Turn("hair", cur[11] * 0.8f, 0f, Mathf.Sin(t * 0.7f) * 2f); Turn("skirt", cur[11] * 0.7f, 0f, 0f); Turn("wR", 0f, cur[12], cur[12] * 0.35f); Turn("wL", 0f, -cur[12], -cur[12] * 0.35f); Turn("tail", Mathf.Sin(t * 1.4f) * 4f, Mathf.Sin(t * 1.7f) * 16f, 0f);
        for (int i = 0; i < 8; i++) if (tents[i] != null) { float s = t * (1.5f + go * 3.5f) + i * 1.9f, lift = now == LuminarChapelEncounter.Doing.Winds ? e * 14f : 0f; Vector3 away = Where("t" + i); away.y = 0f; Vector3 side = Vector3.Cross(Vector3.up, away.normalized); tents[i].localRotation = Quaternion.AngleAxis(Mathf.Sin(s) * (7f + 6f * go) + spin, Vector3.up) * Quaternion.AngleAxis(-(1f + Mathf.Sin(s * 0.7f + 1f)) * 2.2f - lift * (i % 2), side); }
    }
}
