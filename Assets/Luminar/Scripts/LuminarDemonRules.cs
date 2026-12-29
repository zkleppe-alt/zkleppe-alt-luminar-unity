using System;

// What each kind of demon is, and how hard they fight: settled in the phone's arena (Web/arena/rules.js) and the same here. Metres and seconds.
// Damage is a share of the old rule (8 + 0.7 a level); health is a share of what the scene gives it.
public static class LuminarDemonRules
{
    public sealed class Kind
    {
        public string id, name, model;
        public float hp, r, tall, speed, range, keep, wind, act, rest, dash, far, dmg, poise, cool, spit, shield, size;   // poise: a share of its health; a blow of less doesn't break its own
        public float[] beats; public bool once, red;   // red: can't be blocked or parried, only rolled
    }
    public static readonly Kind[] Kinds = {
        new Kind { id = "raker", name = "Raker", model = "claw", hp = 1.6f, r = 0.45f, tall = 1.75f, speed = 2.9f, range = 2.1f, wind = 0.62f, beats = new[] { 0.08f, 0.30f }, act = 0.50f, rest = 0.75f, dash = 0.8f, far = 1.9f, dmg = 1f, cool = 1.0f, size = 1.27f },
        new Kind { id = "hound", name = "Hound", model = "pounce", hp = 0.95f, r = 0.5f, tall = 1.35f, speed = 4.4f, range = 3.6f, wind = 0.55f, beats = new[] { 0.16f, 0.26f }, act = 0.36f, rest = 0.85f, dash = 3.4f, far = 1.25f, dmg = 1.18f, cool = 1.2f, once = true, size = 1.18f },
        new Kind { id = "warder", name = "Shield-bearer", model = "claw", hp = 1.85f, r = 0.5f, tall = 1.75f, speed = 2.4f, range = 2.1f, wind = 0.70f, beats = new[] { 0.08f, 0.30f }, act = 0.50f, rest = 0.80f, dash = 0.9f, far = 1.95f, dmg = 1.27f, poise = 0.25f, cool = 1.3f, shield = 0.86f, size = 1.27f },
        new Kind { id = "gorger", name = "Gorger", model = "spit", hp = 1.05f, r = 0.45f, tall = 1.15f, speed = 2.2f, range = 8f, keep = 5.5f, wind = 0.85f, beats = new[] { 0.10f }, act = 0.40f, rest = 0.9f, dmg = 1.09f, cool = 1.7f, spit = 8.5f, size = 1.27f },
        new Kind { id = "ogre", name = "Ogre", model = "brute", hp = 1.25f, r = 0.85f, tall = 2.35f, speed = 1.7f, range = 2.6f, wind = 1.05f, beats = new[] { 0.14f }, act = 0.55f, rest = 1.35f, dash = 0.6f, far = 2.7f, dmg = 2.8f, poise = 0.15f, cool = 1.0f, red = true, size = 1.43f },
        // the cult: men, not demons. The Thrall is quick and frail, the Raider hides behind his board, the High Priest keeps off and throws fire
        new Kind { id = "thrall", name = "Thrall", model = "cult", hp = 1.1f, r = 0.42f, tall = 2.05f, speed = 3.1f, range = 1.75f, wind = 0.60f, beats = new[] { 0.12f }, act = 0.42f, rest = 0.75f, dash = 1.0f, far = 1.75f, dmg = 0.82f, cool = 0.9f, once = true, size = 1f },
        new Kind { id = "raider", name = "Raider", model = "cult", hp = 2.4f, r = 0.5f, tall = 2.1f, speed = 2.6f, range = 2.2f, wind = 0.78f, beats = new[] { 0.14f }, act = 0.52f, rest = 0.85f, dash = 1.0f, far = 2.1f, dmg = 1.64f, poise = 0.18f, cool = 1.1f, once = true, shield = 0.6f, size = 1f },
        new Kind { id = "priest", name = "High Priest", model = "cult", hp = 2.1f, r = 0.45f, tall = 2.25f, speed = 2.0f, range = 8.5f, keep = 6f, wind = 0.95f, beats = new[] { 0.14f }, act = 0.50f, rest = 1.0f, dmg = 1.36f, poise = 0.1f, cool = 1.4f, spit = 9.5f, size = 1f },
        // the arena's guardian: how it fights is its own affair (LuminarWraith)
        new Kind { id = "wraith", name = "Iron Wraith", model = "guardian", hp = 1f, r = 0.85f, tall = 3.3f, speed = 2.1f, range = 3.3f, wind = 0.7f, beats = new[] { 0.12f }, act = 0.34f, rest = 1.25f, far = 3.3f, dmg = 1.5f, cool = 1f, size = 1f } };
    public static Kind Of(string id) => Array.Find(Kinds, k => k.id == id) ?? Kinds[0];

    // how hard: their health, their blows, their warning, the rest between, how many come at once, how often one waits a beat, how often one follows on
    public sealed class Level { public string name; public float hp, dmg, wind, cool, wait, again; public int many; }
    public static readonly Level[] Levels = {
        new Level { name = "Squire", hp = 1f, dmg = 1f, wind = 1f, cool = 1f, many = 1 },
        new Level { name = "Knight", hp = 1.3f, dmg = 1.5f, wind = 0.88f, cool = 0.6f, many = 2, wait = 0.28f, again = 0.3f },
        new Level { name = "Champion", hp = 1.6f, dmg = 2.1f, wind = 0.76f, cool = 0.35f, many = 3, wait = 0.35f, again = 0.5f } };

    // which kind one placed in a scene is: by its name where that says, else by where it stands, so it's the same one every time
    public static string Choose(string name, int level, float x, float z)
    {
        string n = name ?? ""; if (n.Contains("Warden") || n.Contains("Crystal-eater")) return "ogre"; if (n.Contains("Cinder-thing")) return "hound"; if (n.Contains("Shade")) return "raker"; foreach (var k in Kinds) if (n.Contains(k.name)) return k.id;
        int h = ((int)Math.Round(x * 2f) * 73856093 ^ (int)Math.Round(z * 2f) * 19349663) & 0x7fffffff; h = (h ^ h >> 13) % 100;
        if (level <= 3) return h < 68 ? "raker" : "hound"; if (level <= 5) return h < 48 ? "raker" : h < 78 ? "hound" : h < 90 ? "gorger" : "warder"; return h < 36 ? "raker" : h < 62 ? "hound" : h < 80 ? "warder" : "gorger";
    }
    public static float Damage(Kind k, int level, Level hard) => (8f + level * 0.7f) * k.dmg * hard.dmg;
    // how far a blow sends one: by the weapon's weight and the blow's power. Past Thrown, it leaves the ground
    public const float Thrown = 1.75f; public static float Shove(float heft, float power, bool heavyOne) => Math.Min(3.6f, 0.22f + heft * power * 0.72f) * (heavyOne ? 0.3f : 1f);
    public static float Lift(float far) => 2.2f + far * 0.55f;
}
