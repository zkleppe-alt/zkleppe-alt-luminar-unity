using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// What's so under the water, out of the phone's game (Web/sail/deep_rules.js, line for line): the ground, the gear, the air, and who lives in the Coral Gardens. Nothing here draws (LuminarDive does).
// Everything is measured from the place's mark on the chart, as there: x to the east, z to the SOUTH (minus Unity's), y down from the water at 0.
// What he has is kept with the story's flags: deep:eq=mask;air;fins;lamp   deep:own:<gear>   deep:seen:<creature>   deep:clam:<which>=<when he took its pearl>   deep:pearls=<how many>   deep:chest   deep:great
public static class LuminarDeep
{
    public sealed class Gear { public string id, slot, name, desc, found; public int cost, see, lamp; public float air, pace; }
    public static readonly string[] Slots = { "mask", "air", "fins", "lamp" }; static readonly string[] First = { "mask_none", "air_lungs", "fins_none", "lamp_none" };
    public static readonly Gear[] Gears =
    {
        new Gear { id = "mask_none", slot = "mask", name = "No Mask", desc = "Salt water and good intentions." },
        new Gear { id = "mask_glass", slot = "mask", name = "Pearl Diver's Glass", cost = 120, see = 1, desc = "A round of clear glass in a brass rim. You can't dive without one." },
        new Gear { id = "air_lungs", slot = "air", name = "One Good Breath", air = 55f, desc = "Fifty-five seconds, if you're calm." },
        new Gear { id = "air_skin", slot = "air", name = "Goatskin Air Bag", cost = 240, air = 120f, desc = "Two minutes down." },
        new Gear { id = "air_flask", slot = "air", name = "Brass Air Flask", cost = 680, air = 240f, desc = "Four minutes. Made by the smith at Saltmere, who won't say how." },
        new Gear { id = "fins_none", slot = "fins", name = "Bare Boots", pace = 2.3f, desc = "He swims like a knight." },
        new Gear { id = "fins_palm", slot = "fins", name = "Palmwood Fins", cost = 160, pace = 3.2f, desc = "Light and springy." },
        new Gear { id = "fins_ray", slot = "fins", name = "Ray Fins", found = "Under the arch in the Coral Gardens", pace = 4.3f, desc = "Broad as a manta's wings." },
        new Gear { id = "lamp_none", slot = "lamp", name = "No Lamp", desc = "Daylight does for the shallows." },
        new Gear { id = "lamp_jar", slot = "lamp", name = "Lamp in a Jar", cost = 180, lamp = 1, desc = "Oil and a wick, sealed in thick glass. It lights the dark of a cave." },
    };
    public static Gear Of(string id) => Array.Find(Gears, g => g.id == id);
    public struct Kit { public int see, lamp; public float air, pace; }

    // ---------- what he has ----------
    static HashSet<string> F => LuminarStory.Flags;
    static string Read(string key) { foreach (var f in F) if (f.StartsWith(key, StringComparison.Ordinal)) return f.Substring(key.Length); return null; }
    static void Write(string key, string v) { F.RemoveWhere(f => f.StartsWith(key, StringComparison.Ordinal)); if (!string.IsNullOrEmpty(v)) F.Add(key + v); }
    public static string[] Worn { get { var a = (string[])First.Clone(); var s = Read("deep:eq=")?.Split(';'); if (s != null) for (int i = 0; i < a.Length && i < s.Length; i++) if (Of(s[i]) is Gear g && g.slot == Slots[i]) a[i] = s[i]; return a; } set => Write("deep:eq=", string.Join(";", value)); }
    public static void Wear(Gear g) { var a = Worn; a[Array.IndexOf(Slots, g.slot)] = g.id; Worn = a; }
    public static bool Owns(Gear g) => (g.cost == 0 && g.found == null) || F.Contains("deep:own:" + g.id); public static void Own(string id) => F.Add("deep:own:" + id);
    public static Kit Reckon(string[] worn) => new Kit { see = Of(worn[0]).see, air = Of(worn[1]).air, pace = Of(worn[2]).pace, lamp = Of(worn[3]).lamp };
    public static bool Chest { get => F.Contains("deep:chest"); set { if (value) F.Add("deep:chest"); } } public static bool Great { get => F.Contains("deep:great"); set { if (value) F.Add("deep:great"); } }
    public static int Pearls { get => int.TryParse(Read("deep:pearls="), out int n) ? n : 0; set => Write("deep:pearls=", value.ToString(CultureInfo.InvariantCulture)); }
    const long Regrow = 1200; static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public static bool Full(int clam) => !long.TryParse(Read("deep:clam:" + clam + "="), out long t) || Now - t > Regrow || Now < t;   // (a clock put back mustn't empty it for ever)
    public static void Take(int clam) => Write("deep:clam:" + clam + "=", Now.ToString(CultureInfo.InvariantCulture));
    public static int Pearl(int i) => 35 + (int)Math.Floor(Hash(i, 4) * 60 + 0.5);
    public static float Open(int i, double t) { double u = t * 0.11 + Hash(i, 9); u -= Math.Floor(u); return Smooth(0.10f, 0.22f, (float)u) * (1f - Smooth(0.72f, 0.78f, (float)u)); }   // how far open a clam is: slow to open, quick to shut

    // ---------- who lives there ----------
    public static readonly (string id, string name, string line, float near)[] Who =
    {
        ("clown", "Anemone Fish", "They live among the stinging arms, and the arms don't mind.", 4f), ("tang", "Blue Tang", "A cloud of them, all turning on one thought.", 4f), ("angel", "Angelfish", "Always in twos.", 4f), ("butter", "Butterfly Fish", "Picks its supper out of the coral like a man with a very small fork.", 4f), ("parrot", "Parrotfish", "It eats rock and leaves sand. That beach had to come from somewhere.", 5f),
        ("horse", "Seahorse", "The father carries the young.", 3.4f), ("eel", "Moray Eel", "He isn't angry. That's how he breathes.", 4.5f), ("octo", "Octopus", "It was a rock a moment ago.", 5f), ("turtle", "Sea Turtle", "Older than you, and in less of a hurry.", 6f), ("jelly", "Moon Jelly", "Nothing to it but water and light.", 4.5f), ("manta", "Manta Ray", "It came over like a cloak on the wind.", 9f), ("shark", "Reef Shark", "She looked, and went on by.", 9f),
    };
    public static bool Seen(string id) => F.Contains("deep:seen:" + id); public static int SeenAll { get { int n = 0; foreach (var w in Who) if (Seen(w.id)) n++; return n; } } public static void See(string id) => F.Add("deep:seen:" + id);

    // ---------- the Coral Gardens ---------- a sunlit shelf with coral heads on it, sandy lanes between; to the south it breaks and goes down a wall to white sand, with a grotto at the foot
    public const float MarkX = 590f, MarkZ = 1010f, MarkR = 90f, Edge0 = 88f, Floor = -27f, Near = 62f;   // where it's marked (the phone's x and z); how far out he can swim; the sand's depth; how near the ship must lie
    static readonly float[,] heads = { { -8, -14, 7, 4.2f }, { 14, -22, 6, 3.6f }, { -30, -30, 8, 4.6f }, { 34, -8, 7, 4.4f }, { -22, 4, 5, 3.4f }, { 4, 6, 6, 3.8f }, { 52, -30, 8, 4.0f }, { -54, -8, 8, 4.8f }, { -46, -50, 7, 3.6f }, { 10, -52, 8, 4.4f }, { 40, -54, 6, 3.4f }, { -4, -36, 4.5f, 3 }, { 24, 8, 4.5f, 3.2f }, { -40, 16, 5, 3 }, { 62, 0, 6, 3.6f }, { -66, -34, 6, 3.4f } };
    static readonly float[,] stacks = { { -34, 52, 6, 13 }, { 44, 46, 7, 15 }, { -4, 66, 5, 8 }, { 66, 34, 6, 12 } };
    public static readonly float[,] Vents = { { -18, -20 }, { 22, -36 }, { 46, 6 }, { -28, 34 }, { 14, 63 }, { 60, 52 }, { -58, 18 } };
    public const float GX = 20f, GZ = 47f, GR = 9.5f; static readonly Vector3 GE = new Vector3(0.15f, 0.10f, 0.98f); const float GOpen = 0.86f; static float gy = float.NaN; public static Vector3 Grotto { get { if (float.IsNaN(gy)) gy = Ground(GX, GZ) + 0.5f; return new Vector3(GX, gy, GZ); } }
    static Vector4[] arch; static Vector4[] Arch { get { if (arch != null) return arch; var l = new Vector4[13]; float y0 = Ground(-14f, 40f); for (int i = 0; i < 13; i++) { float u = i / 12f, a = u * Mathf.PI, w = Mathf.Cos(a) * 7.2f; l[i] = new Vector4(-14f + Mathf.Cos(0.35f) * w, y0 + Mathf.Sin(a) * 7.2f * 1.05f - 0.6f, 40f - Mathf.Sin(0.35f) * w, 2f * (0.9f + 0.5f * Mathf.Abs(Mathf.Cos(a)) + 0.25f * Mathf.Sin(u * 23f))); } return arch = l; } }   // a string of boulders

    public static double Hash(int x, int y) { unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (int)((uint)h >> 13)) * 1274126177; return (uint)(h ^ (int)((uint)h >> 16)) / 4294967295.0; } }
    public static float Noise(float x, float y) { int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float u = x - i, v = y - j; u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v); float a = (float)Hash(i, j), b = (float)Hash(i + 1, j), c = (float)Hash(i, j + 1), d = (float)Hash(i + 1, j + 1); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v; }
    public static float Smooth(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3f - 2f * v); }
    static float Hyp(float x, float z) => Mathf.Sqrt(x * x + z * z);
    public static float Ground(float x, float z)
    {
        float h = -9.5f + 1.6f * Smooth(0.40f, 0.52f, Noise(x * 0.045f + 7.3f, z * 0.045f + 2.1f)) + 1.1f * Noise(x * 0.09f, z * 0.09f) - 0.02f * Hyp(x, z); h += Smooth(-50f, -80f, z) * 1.5f;
        for (int i = 0; i < 16; i++) { float d = Hyp(x - heads[i, 0], z - heads[i, 1]) / heads[i, 2]; if (d < 1.25f) { float k = 1f - Smooth(0.45f, 1.2f, d + 0.25f * (Noise(x * 0.3f + i, z * 0.3f) - 0.5f)); h += k * heads[i, 3] * (0.85f + 0.3f * Noise(x * 0.4f, z * 0.4f + i)); } }
        float f = Floor + 1.4f * Noise(x * 0.05f + 3f, z * 0.05f) + 0.12f * Mathf.Sin(x * 1.1f + 2f * Mathf.Sin(z * 0.3f)) - Smooth(50f, 90f, z) * 2.5f, e = 24f + 6f * Mathf.Sin(x * 0.06f) + 3f * Mathf.Sin(x * 0.17f + 1f) + 5f * (Noise(x * 0.12f, z * 0.12f) - 0.5f), u = Smooth(e - 1f, e + 11f, z); u = u * u * (3f - 2f * u); h = Mathf.Lerp(h, f, u) + (u > 0f && u < 1f ? 2.2f * (Noise(x * 0.22f, z * 0.35f) - 0.5f) * Mathf.Sin(u * Mathf.PI) : 0f);
        for (int i = 0; i < 4; i++) { float d = Hyp(x - stacks[i, 0], z - stacks[i, 1]) / stacks[i, 2]; if (d < 1.3f) h += stacks[i, 3] * (1f - Smooth(0.35f, 1.1f, d + 0.3f * (Noise(x * 0.25f, z * 0.25f + i) - 0.5f))); } return h;
    }
    public static bool Inside(Vector3 p) => (p - Grotto).magnitude < GR - 0.6f;

    // ---------- a man in the water ----------
    public sealed class Diver
    {
        public Vector3 at = new Vector3(0f, -0.6f, 0f), v; public float yaw, pitch, air, speed, kick, wait; public bool vent; public Kit k; public Diver(Kit kit) { k = kit; air = kit.air; }
        public bool Dash() { if (wait > 0f) return false; kick = 0.55f; wait = 1.1f; return true; }
        // want: which way he'd go, 0..1 long. True when he has had to go up for air
        public bool Tick(float dt, Vector3 want)
        {
            float p = k.pace * (kick > 0f ? 2.1f : 1f), e = 1f - Mathf.Exp(-dt * (kick > 0f ? 4f : 2.4f)); kick = Mathf.Max(0f, kick - dt); wait = Mathf.Max(0f, wait - dt); v += (want * p - v) * e; float r = Hyp(at.x, at.z); if (r > Edge0 - 4f) { float o = (r - Edge0 + 4f) * 0.9f; v.x -= at.x / r * o * dt * 6f; v.z -= at.z / r * o * dt * 6f; }
            at += v * dt; const float me = 0.62f; float g = Ground(at.x, at.z) + me;
            if (at.y < g) { float a = Ground(at.x + 0.5f, at.z) - Ground(at.x - 0.5f, at.z), b = Ground(at.x, at.z + 0.5f) - Ground(at.x, at.z - 0.5f), st = Hyp(a, b); if (st > 1.2f) { float q = Mathf.Min(0.12f, (g - at.y) * 0.3f); at.x -= a / st * q; at.z -= b / st * q; } at.y += (g - at.y) * Mathf.Min(1f, dt * 12f); if (at.y < g - 0.35f) at.y = g - 0.35f; if (v.y < 0f) v.y *= 0.5f; }
            foreach (var q in Arch) { Vector3 d = at - (Vector3)q; float l = q.w + me, m = d.magnitude; if (m < l && m > 0.01f) at += d / m * (l - m); }
            { Vector3 c = Grotto, d = at - c; float m = d.magnitude; if (m < 1e-4f) m = 1f; if (Mathf.Abs(m - GR) < 1.5f && Vector3.Dot(d, GE) / m < GOpen) at = c + d / m * (m < GR ? GR - 1.5f : GR + 1.5f); }
            if (at.y > -0.45f) { at.y = -0.45f; if (v.y > 0f) v.y = 0f; } speed = v.magnitude; vent = false; for (int i = 0; i < Vents.GetLength(0); i++) if (Hyp(at.x - Vents[i, 0], at.z - Vents[i, 1]) < 1.9f && at.y - Ground(Vents[i, 0], Vents[i, 1]) < 12f) vent = true;
            if (at.y > -1f || vent) air = Mathf.Min(k.air, air + dt * k.air / 3f); else air -= dt; if (air <= 0f) { air = 0f; return true; } return false;
        }
    }
}
