using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

// What a ship can be made of, what she's made of now, and the fish of the southern sea: the phone's rules (Web/sail/rules.js), number for number. Nothing here draws.
// What he has is kept with the story's flags: ship:eq=body;hull;sail;figure;engine;keel   ship:own:<part>   ship:name=...   ship:word:<body>   ship:hold=fish:kg;...   ship:log=fish:how many:best;...
public static class LuminarShipParts
{
    public sealed class Part { public string id, slot, name, desc, found; public int cost, color = -1, trim; public float speed, accel, handling, close; }
    public sealed class Body { public string id, greek, said, means, desc, verse, where, from; public int cost; public float speed, accel, handling, steady = 1f, hold = 1f; public bool small; }   // small: she carries one mast
    public static readonly (string id, string name)[] Slots = { ("hull", "Hull"), ("engine", "Rig"), ("sail", "Sail"), ("figure", "Figurehead"), ("keel", "Keel") };
    public static readonly Part[] Parts =
    {
        new Part { id = "hull_oak", slot = "hull", name = "Oak Hull", desc = "Standard fisher's hull.", color = 0x8a5a34, trim = 0xd8a24a },
        new Part { id = "hull_pitch", slot = "hull", name = "Pitch-Black Hull", desc = "Tarred and trim.", cost = 220, color = 0x33323a, trim = 0xc8a050, handling = 0.1f },
        new Part { id = "hull_ivory", slot = "hull", name = "Ivory Hull", desc = "Carved bone-white planking.", cost = 480, color = 0xe8dcba, trim = 0x3a62a8, handling = 0.2f },
        new Part { id = "hull_crimson", slot = "hull", name = "Crimson Reaver", desc = "Won, not bought.", found = "In the broken ship at the Teeth", color = 0x9a2c28, trim = 0xe0b050, handling = 0.25f },
        new Part { id = "hull_pearl", slot = "hull", name = "Deepwater Pearl", desc = "Shines like the inside of a shell.", found = "For bringing light back to a house in the deep", color = 0xbfdce2, trim = 0xe6c670, speed = 4f, handling = 0.35f },
        new Part { id = "sail_plain", slot = "sail", name = "Plain Canvas", desc = "Honest linen.", color = 0xf4ead2 },
        new Part { id = "sail_cross", slot = "sail", name = "Crusader Cross", desc = "A red cross on white.", cost = 180, color = 0xf8f2e2, speed = 4f },
        new Part { id = "sail_gold", slot = "sail", name = "Gilded Sail", desc = "Threaded with gold.", cost = 520, color = 0xf0d284, speed = 9f },
        new Part { id = "sail_storm", slot = "sail", name = "Stormcaller", desc = "Catches wind others can't.", found = "On the Outer Cay", color = 0x44587c, speed = 14f },
        new Part { id = "sail_fish", slot = "sail", name = "Ichthus Sail", desc = "The old sign, scratched on many a wall.", found = "For a full reef book from the Coral Gardens", color = 0x3f9a9c, speed = 12f },
        new Part { id = "sail_wave", slot = "sail", name = "The Rolling Swell", desc = "The mark of a rider who sails to his waves.", found = "Earn 30 stars on the Surfer's Road", color = 0xf6e8cc, speed = 15f },
        new Part { id = "fig_none", slot = "figure", name = "No Figurehead", desc = "Bare prow." },
        new Part { id = "fig_lamb", slot = "figure", name = "Lamb of Light", desc = "Carved white lamb.", cost = 260, accel = 8f },
        new Part { id = "fig_dove", slot = "figure", name = "Descending Dove", desc = "White wings over the bow.", found = "On Mistral Isle", accel = 13f, handling = 0.15f },
        new Part { id = "fig_lion", slot = "figure", name = "Lion of Judah", desc = "Roaring gilded lion.", found = "On Emberhead", accel = 16f },
        new Part { id = "fig_whale", slot = "figure", name = "Jonah's Whale", desc = "Mouth open. Come on in.", found = "For a full book from the Broken Ship", accel = 18f, handling = 0.1f },
        new Part { id = "eng_oar", slot = "engine", name = "Single Mast", desc = "One mast, one sail, and oars for a calm." },
        new Part { id = "eng_lateen", slot = "engine", name = "Lateen Rig", desc = "A foresail with her main. She goes better toward the wind.", cost = 340, speed = 10f, accel = 10f, close = 0.12f },
        new Part { id = "eng_double", slot = "engine", name = "Double Mast", desc = "Twice the canvas.", cost = 700, speed = 22f, accel = 14f },
        new Part { id = "eng_galley", slot = "engine", name = "Pilgrim Galley", desc = "Two masts and a bank of oars.", found = "On Mount Tabor", speed = 26f, accel = 20f, close = 0.1f },
        new Part { id = "keel_flat", slot = "keel", name = "Flat Keel", desc = "Steady, and slow to turn." },
        new Part { id = "keel_fin", slot = "keel", name = "Fin Keel", desc = "Bites the water.", cost = 300, handling = 0.45f },
        new Part { id = "keel_blade", slot = "keel", name = "Bladed Keel", desc = "Turns on a coin.", found = "On the Whale's Back", handling = 0.7f },
    };
    // the New Testament has four words for a boat, and the shipwright builds each of them. Learn the word and he'll build it
    public static readonly Body[] Bodies =
    {
        new Body { id = "skaphe", greek = "ΣΚΑΦΗ", said = "skáphē", means = "a skiff", cost = 250, desc = "Small and quick. Turns on a thought, and carries one sail.", verse = "We had much work to come by the boat.", where = "Acts 27:16", steady = 1.15f, hold = 1f, speed = -5f, accel = 14f, handling = 0.45f, small = true },
        new Body { id = "ploiarion", greek = "ΠΛΟΙΑΡΙΟΝ", said = "ploiárion", means = "a little ship", cost = 250, desc = "A fisherman's boat, like the ones on Galilee. Good at everything.", verse = "And the other disciples came in a little ship.", where = "John 21:8", steady = 1f, hold = 1f },
        new Body { id = "ploion", greek = "ΠΛΟΙΟΝ", said = "ploîon", means = "a ship", cost = 700, desc = "Broad and steady in any sea. Her deep hold keeps fish fresh, so they sell for a quarter more.", verse = "And they immediately left the ship and their father, and followed him.", where = "Matthew 4:22", steady = 0.55f, hold = 1.25f, from = "Ask Zebulun, at his Haven", speed = -2f, accel = -4f, handling = -0.1f },
        new Body { id = "naus", greek = "ΝΑΥΣ", said = "naûs", means = "a great ship", cost = 1200, desc = "Long, lean and fast. The whole New Testament uses this word once, for the ship Paul was wrecked in.", verse = "They ran the ship aground.", where = "Acts 27:41", steady = 0.75f, hold = 1f, from = "Ask the keeper on Lantern Rock", speed = 18f, accel = 4f, handling = -0.15f },
    };
    // a word to keep from every place in the sea, and a good name for a ship
    public static readonly (string place, string greek, string said, string means)[] Words =
    {
        ("mistral", "ΠΝΕΥΜΑ", "pneûma", "spirit, or wind"),
        ("tabor", "ΔΟΞΑ", "dóxa", "glory"),
        ("sunfall", "ΖΩΗ", "zōḗ", "life"),
        ("gullrocks", "ΕΙΡΗΝΗ", "eirḗnē", "peace"),
        ("elim", "ΥΔΩΡ", "hýdōr", "water"),
        ("lantern", "ΦΩΣ", "phôs", "light"),
        ("teeth", "ΣΩΤΗΡΙΑ", "sōtēría", "salvation"),
        ("whaleback", "ΧΑΡΑ", "chará", "joy"),
        ("ember", "ΠΥΡ", "pŷr", "fire"),
        ("hermit", "ΧΑΡΙΣ", "cháris", "grace"),
        ("outer", "ΕΛΠΙΣ", "elpís", "hope"),
        ("haven", "ΑΓΑΠΗ", "agápē", "love"),
        ("coral", "ΙΧΘΥΣ", "ichthŷs", "fish"),
        ("tarshish", "ΑΛΗΘΕΙΑ", "alḗtheia", "truth"),
        ("eddy", "ΛΟΓΟΣ", "lógos", "word"),
        ("bank", "ΠΙΣΤΙΣ", "pístis", "faith"),
        ("elimpoint", "ΟΔΟΣ", "hodós", "the way"),
    };
    // the chests of the isles, and the part that's in each of them
    public static readonly (string isle, string part)[] Chests = { ("mistral", "fig_dove"), ("tabor", "eng_galley"), ("teeth", "hull_crimson"), ("whaleback", "keel_blade"), ("ember", "fig_lion"), ("outer", "sail_storm") };
    public static Part Of(string id) => Array.Find(Parts, p => p.id == id); public static Body BodyOf(string id) => Array.Find(Bodies, b => b.id == id) ?? Bodies[1];

    // ---------- what she is now ----------
    static HashSet<string> F => LuminarStory.Flags; static readonly string[] First = { "ploiarion", "hull_oak", "sail_cross", "fig_none", "eng_lateen", "keel_flat" }, Order = { "body", "hull", "sail", "figure", "engine", "keel" };
    static string Read(string key) { foreach (var f in F) if (f.StartsWith(key, StringComparison.Ordinal)) return f.Substring(key.Length); return null; }
    static void Write(string key, string v) { F.RemoveWhere(f => f.StartsWith(key, StringComparison.Ordinal)); if (!string.IsNullOrEmpty(v)) F.Add(key + v); }
    public static string[] Fitted { get { var a = (string[])First.Clone(); var s = Read("ship:eq=")?.Split(';'); if (s != null) for (int i = 0; i < a.Length && i < s.Length; i++) if (i == 0 ? Array.Exists(Bodies, b => b.id == s[0]) : Of(s[i]) is Part p && p.slot == Order[i]) a[i] = s[i]; return a; } set => Write("ship:eq=", string.Join(";", value)); }
    public static string In(string[] eq, string slot) => eq[Array.IndexOf(Order, slot)];
    public static string[] With(string[] eq, string slot, string id) { var a = (string[])eq.Clone(); a[Array.IndexOf(Order, slot)] = id; return a; }
    public static string RigOf(string[] eq) => BodyOf(eq[0]).small && eq[4] != "eng_oar" ? "eng_lateen" : eq[4];   // a skiff carries one mast, whatever he has in the shed
    public static string Name { get => Read("ship:name=") ?? ""; set => Write("ship:name=", Clean(value).Trim()); }
    public static string Clean(string t) { t = new string((t ?? "").Where(c => c >= ' ' && c != '<' && c != '>').ToArray()); return t.Length > 18 ? t.Substring(0, 18) : t; }
    public static bool Owns(Part p) => (p.cost == 0 && p.found == null) || Array.IndexOf(First, p.id) >= 0 || F.Contains("ship:own:" + p.id); public static void Own(string id) => F.Add("ship:own:" + id);
    public static bool Knows(Body b) => b.from == null || F.Contains("ship:word:" + b.id);

    public struct Stats { public float speed, accel, handling, close, steady, hold, top, pick, turn; }
    public static Stats Reckon(string[] eq)
    {
        var o = BodyOf(eq[0]); var s = new Stats { speed = o.speed, accel = o.accel, handling = o.handling, steady = o.steady, hold = o.hold }; for (int i = 1; i < eq.Length; i++) { var p = Of(eq[i]); if (p == null) continue; s.speed += p.speed; s.accel += p.accel; s.handling += p.handling; s.close += p.close; }
        s.top = 9f * (1f + s.speed / 80f); s.pick = Mathf.Max(0.6f, 1f + s.accel / 40f); s.turn = 0.30f * (1f + s.handling * 0.6f); return s;
    }
    public static string Tell(string[] eq) { var s = Reckon(eq); return $"Top speed {Mathf.RoundToInt(s.top * 1.94f)} knots, {(s.pick < 1.2f ? "slow" : s.pick < 1.6f ? "steady" : "quick")} to pick up, {(s.turn < 0.32f ? "slow" : s.turn < 0.42f ? "handy" : "nimble")} in a turn."; }

    // ---------- the fish ---------- kilos: how small, how big; gold a kilo; how hard it fights; how common; where it lives
    public sealed class Fish { public string id, name, at; public float small, big, gold, fight, often; public bool night; }
    public static readonly Fish[] Fishes =
    {
        new Fish { id = "perch", name = "Sea Perch", small = 0.3f, big = 1.4f, gold = 5f, fight = 0.1f, often = 30f, at = "shore sea" },
        new Fish { id = "bass", name = "Sea Bass", small = 0.8f, big = 5f, gold = 6f, fight = 0.24f, often = 26f, at = "shore sea" },
        new Fish { id = "mackerel", name = "Mackerel", small = 0.4f, big = 1.8f, gold = 7f, fight = 0.3f, often = 24f, at = "sea deep" },
        new Fish { id = "parrot", name = "Parrotfish", small = 1f, big = 6f, gold = 9f, fight = 0.28f, often = 22f, at = "reef" },
        new Fish { id = "snapper", name = "Red Snapper", small = 1.5f, big = 9f, gold = 9f, fight = 0.42f, often = 20f, at = "reef shore" },
        new Fish { id = "kingfish", name = "Kingfish", small = 4f, big = 22f, gold = 8f, fight = 0.58f, often = 14f, at = "sea deep" },
        new Fish { id = "tuna", name = "Bluefin Tuna", small = 20f, big = 160f, gold = 3.2f, fight = 0.76f, often = 9f, at = "deep" },
        new Fish { id = "lantern", name = "Lanternfish", small = 0.2f, big = 0.9f, gold = 60f, fight = 0.2f, often = 16f, at = "deep sea", night = true },
        new Fish { id = "marlin", name = "Marlin", small = 60f, big = 320f, gold = 2.4f, fight = 0.94f, often = 3.5f, at = "deep" },
    };
    static uint seed = 7; public static void Seed(uint s) => seed = s; public static double Rnd() { seed = (uint)(seed * 1664525UL + 1013904223UL); return seed / 4294967296.0; }
    public static Fish FishOf(string id) => Array.Find(Fishes, f => f.id == id);
    public static string Water(float x, float z)   // what sort of water this is (the phone's x and z)
    {
        float h = LuminarSail.Ground(x, -z), a = x - 590f, b = z - 1010f; return Mathf.Sqrt(a * a + b * b) < 90f * 1.5f ? "reef" : h > -9f ? "shore" : z > 950f ? "deep" : "sea";
    }
    static Fish Pick(string where, bool night, bool shoal)
    {
        var l = Array.FindAll(Fishes, f => f.at.Split(' ').Contains(where) && (!f.night || night)); double s = 0; double W(Fish f) => shoal && f.often < 15f ? f.often * 2.2 : f.often; foreach (var f in l) s += W(f); double r = Rnd() * s; foreach (var f in l) { r -= W(f); if (r <= 0) return f; } return l[0];
    }
    public static int Worth(string id, double kg) => Mathf.Max(1, (int)Math.Floor(FishOf(id).gold * kg * 0.55 + 0.5));
    public static float Long(double kg) => Mathf.Clamp(0.34f * Mathf.Pow((float)kg, 0.36f), 0.28f, 2.3f);   // how long a fish of this weight is, in metres

    // one line in the water. wait -> bite (strike in time) -> reel (hold to wind, let go when it runs) -> landed or lost
    public enum Ph { Wait, Bite, Reel, Landed, Lost }
    public sealed class Line
    {
        public readonly Fish f; public double kg, big, t, nib, @out, full, pull = 0.3, run, next = 1.6, slack, over, tired; public Ph ph = Ph.Wait; public string why, said;
        public Line(string where, bool night, bool shoal) { f = Pick(where, night, shoal); double k = Math.Pow(Rnd(), 1.8); kg = Math.Floor((f.small + (f.big - (double)f.small) * k) * 10 + 0.5) / 10; big = k; t = (shoal ? 1.5 : 2.5) + Rnd() * (shoal ? 3 : 6); @out = 11 + Rnd() * 5 + f.fight * 8; full = @out; }
        void Lose(string w) { ph = Ph.Lost; why = w; }
        public string Tick(double dt, bool hold, bool tapped)
        {
            said = null; if (ph == Ph.Wait) { t -= dt; if (nib > 0) nib -= dt; else if (t < 2.2 && t > 0.6 && Rnd() < dt * 0.9) { nib = 0.3; said = "nibble"; } if (tapped && t < 2.2 && nib > 0) Lose("Too soon. It only nibbled."); if (t <= 0) { ph = Ph.Bite; t = 1.7; said = "bite"; } return said; }
            if (ph == Ph.Bite) { t -= dt; if (tapped || hold) { ph = Ph.Reel; said = "hooked"; } else if (t <= 0) Lose("It took the bait and went."); return said; }
            if (ph != Ph.Reel) return null; tired += dt; double F = f.fight * (0.8 + 0.35 * big) * Math.Max(0.42, 1 - tired / 48);   // it tires
            next -= dt; if (run > 0) run -= dt; else if (next <= 0) { run = 0.7 + F * 1.5 * Rnd() + 0.3; next = run + 1.5 + Rnd() * 2.4 * (1.2 - F); said = "run"; }
            bool r = run > 0; pull = Math.Max(0, Math.Min(1.05, pull + (hold ? (r ? 0.10 + 0.95 * F : 0.03 + 0.22 * F) : (r ? -0.20 : -0.55)) * dt));
            if (hold) @out -= (r ? 0.5 : 3.1 - 1.5 * F) * dt; else @out = Math.Min(full + 8, @out + (r ? 0.8 + 2.6 * F : 0.1) * dt);
            if (pull >= 1) { over += dt; if (over > 0.45) Lose("The line parted. Let go when it runs."); } else over = 0; if (pull <= 0.02) { slack += dt; if (slack > 3) Lose("The line went slack and it slipped the hook."); } else slack = 0;
            if (@out <= 0) { ph = Ph.Landed; said = "landed"; } return said;
        }
    }

    // ---------- the hold, and the log ----------
    static string N(double v) => v.ToString("0.#", CultureInfo.InvariantCulture); static double D(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : 0;
    public static List<(string id, double kg)> Hold { get { var l = new List<(string, double)>(); var s = Read("ship:hold="); if (s != null) foreach (var q in s.Split(';')) { var p = q.Split(':'); if (p.Length == 2 && FishOf(p[0]) != null) l.Add((p[0], D(p[1]))); } return l; } }
    public static Dictionary<string, (int n, double best)> Log { get { var l = new Dictionary<string, (int, double)>(); var s = Read("ship:log="); if (s != null) foreach (var q in s.Split(';')) { var p = q.Split(':'); if (p.Length == 3 && int.TryParse(p[1], out int n)) l[p[0]] = (n, D(p[2])); } return l; } }
    public static int Caught => Log.Values.Sum(v => v.n);
    // a fish in the hold. Gives how many of its kind he's had, and whether it's the biggest
    public static (int n, bool best) Stow(Line l)
    {
        string h = Read("ship:hold="), q = l.f.id + ":" + N(l.kg); Write("ship:hold=", string.IsNullOrEmpty(h) ? q : h + ";" + q); var log = Log; log.TryGetValue(l.f.id, out var was); bool best = l.kg > was.best; log[l.f.id] = (was.n + 1, Math.Max(was.best, l.kg)); Write("ship:log=", string.Join(";", log.Select(k => $"{k.Key}:{k.Value.n}:{N(k.Value.best)}"))); return (was.n + 1, best);
    }
    public static int HoldWorth(string[] eq) { double g = 0; foreach (var (id, kg) in Hold) g += Worth(id, kg) * Reckon(eq).hold; return (int)Math.Floor(g + 0.5); }
    public static void Empty() => Write("ship:hold=", null);
}
