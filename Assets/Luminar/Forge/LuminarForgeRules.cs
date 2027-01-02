using System;
using System.Collections.Generic;

public enum ForgeTier { Wood, Rusty, Iron, Steel, Peak }
public enum ForgeClass { Sword, Longsword, Spear, Axe, Bow, Hammer, Mace, Staff }   // saved by id (LuminarForgeRules.Kinds), so new ones go on the end

// Pure rules. Level/skill bonuses are added after the small quality adjustment.
public static class LuminarForgeRules
{
    public const float Peak = 1.16f;
    // Speeds sit about where Skyrim puts them (sword 1, axe 0.9, mace 0.7, longsword 0.7, hammer 0.5); the axe is the light one, the mace the heavy.
    // The eight kinds, the same table as the phone's (Web/forge/rules.js). Sword to Bow are the plan's draft numbers; Hammer, Mace and
    // Staff were added after it and are drafts too. Reach is in browser tiles, the arc is half of it in degrees, times are seconds.
    // Shapes are looks alone.
    public sealed class Kind { public ForgeClass kind; public string id, name, part, note; public string[] shapes; public int hit, units; public float reach, arc, at, swing, second, power; }
    public static readonly Kind[] Kinds = {
        new Kind { kind = ForgeClass.Sword, id = "sword", power = 1f, name = "Sword", hit = 13, units = 2, reach = 2.4f, arc = 86.4f, at = 11f / 60f, swing = 24f / 60f, part = "Blade", shapes = new[] { "Sword", "Falchion", "Leaf sword" }, note = "Quick and sure. A shield goes with it. Hold to cut all the way round." },
        new Kind { kind = ForgeClass.Longsword, id = "longsword", power = 1.35f, name = "Longsword", hit = 16, units = 3, reach = 2.7f, arc = 90f, at = 0.23f, swing = 0.58f, second = -0.15f, part = "Blade", shapes = new[] { "Longsword", "Flamberge", "Claymore" }, note = "Two hands, three cuts in a row. Hold for a great cut." },
        new Kind { kind = ForgeClass.Spear, id = "spear", power = 1.25f, name = "Spear", hit = 14, units = 3, reach = 3.1f, arc = 28f, at = 0.20f, swing = 0.52f, second = 0.5f, part = "Spearhead", shapes = new[] { "Spear", "Partisan", "Trident" }, note = "The longest reach. Thrust, low thrust, haft sweep. Hold to run them through." },
        new Kind { kind = ForgeClass.Axe, id = "axe", power = 1.14f, name = "Axe", hit = 15, units = 3, reach = 2.2f, arc = 68f, at = 0.20f, swing = 0.45f, part = "Axe head", shapes = new[] { "Axe", "Double axe", "Crescent axe" }, note = "Light and quick. Chop, backhand, hew. Hold, and he springs at them." },
        new Kind { kind = ForgeClass.Bow, id = "bow", power = 2.4f, name = "Bow", hit = 12, units = 2, reach = 24f, arc = 4f, at = 0.75f, swing = 1.05f, part = "Bow stave", shapes = new[] { "Bow", "Longbow", "Horn bow" }, note = "Draw, breathe, let go." },
        new Kind { kind = ForgeClass.Hammer, id = "hammer", power = 1.95f, name = "Hammer", hit = 18, units = 4, reach = 2.3f, arc = 60f, at = 0.36f, swing = 0.80f, second = -0.24f, part = "Hammer head", shapes = new[] { "Hammer", "Barrel maul", "Beaked hammer" }, note = "The hardest blows there are, and the slowest. Haymaker, backswing, hammerfall. Hold to break the earth." },
        new Kind { kind = ForgeClass.Mace, id = "mace", power = 1.5f, name = "Mace", hit = 17, units = 3, reach = 2.1f, arc = 70f, at = 0.29f, swing = 0.60f, part = "Mace head", shapes = new[] { "Mace", "Morning star", "Knobbed mace" }, note = "Heavy, for one hand. Crush, backhand, knell. Hold to break through a guard." },
        new Kind { kind = ForgeClass.Staff, id = "staff", power = 1.05f, name = "Bo staff", hit = 12, units = 2, reach = 2.9f, arc = 110f, at = 0.17f, swing = 0.42f, second = -0.34f, part = "Staff caps", shapes = new[] { "Bo staff", "Knobbed staff", "Shepherd's crook" }, note = "Four quick blows, and it sweeps wide. Hold to take their legs from under them." } };
    public static float Quality(ForgeTier tier) => tier switch
    {
        ForgeTier.Wood => 0.60f, ForgeTier.Rusty => 0.92f,
        ForgeTier.Iron => 1.00f, ForgeTier.Steel => 1.08f,
        ForgeTier.Peak => Peak, _ => throw new ArgumentOutOfRangeException(nameof(tier))
    };
    public static float CleanHit(float classBase, ForgeTier tier, int level, int skillAttack)
        => CleanHit(classBase, Quality(tier), level, skillAttack);
    public static float CleanHit(float classBase, float quality, int level, int skillAttack)
        => classBase * quality + (Math.Max(1, level) - 1) * 3f + Math.Max(0, skillAttack);
    public static float SwordOfSpiritHit(float swordBase, int level, int skillAttack)
        => CleanHit(swordBase, ForgeTier.Peak, level, skillAttack);
    public static float CritChance(float playerCrit, bool spiritEquipped)
        => Math.Max(0f, Math.Min(0.75f, playerCrit + (spiritEquipped ? 0.12f : 0f)));

    // A blow: when it lands and how long it takes (s), reach (tiles), half arc (degrees), and its power, which multiplies the whole of it, his
    // strength and skill as well: a slow weapon must earn its time, or it would fall behind as he grows. The same numbers as the phone's.
    public sealed class Blow { public string id, name; public float at, swing, reach, arc, power, full, least, most, leap, hop; public bool reel, ring, crush, spin; }   // reel: what it strikes reels, always; ring: it goes into the ground, and everything about him within reach feels it; crush: it goes through a guard; leap: he springs this far forward with it (metres); hop: and up; spin: he turns right round
    // a kind with moves of its own: its chain, one after another while he keeps on, and what a held press does
    static readonly Blow[] Long = {
        new Blow { id = "sweep", name = "Sweep", at = 0.23f, swing = 0.58f, reach = 2.7f, arc = 90f, power = 1.35f }, new Blow { id = "return", name = "Return", at = 0.20f, swing = 0.52f, reach = 2.7f, arc = 90f, power = 1.35f },
        new Blow { id = "cleave", name = "Cleave", at = 0.32f, swing = 0.80f, reach = 2.8f, arc = 42f, power = 1.9f } };
    static readonly Blow[] Maul = {
        new Blow { id = "haymaker", name = "Haymaker", at = 0.34f, swing = 0.76f, reach = 2.5f, arc = 80f, power = 1.7f }, new Blow { id = "backswing", name = "Backswing", at = 0.33f, swing = 0.76f, reach = 2.5f, arc = 80f, power = 1.7f },
        new Blow { id = "hammerfall", name = "Hammerfall", at = 0.46f, swing = 1.10f, reach = 2.4f, arc = 40f, power = 3.0f, reel = true } };
    static readonly Blow[] Hatchet = {
        new Blow { id = "chop", name = "Chop", at = 0.17f, swing = 0.40f, reach = 2.2f, arc = 60f, power = 1f }, new Blow { id = "backhand", name = "Backhand", at = 0.16f, swing = 0.38f, reach = 2.2f, arc = 75f, power = 1f },
        new Blow { id = "hew", name = "Hew", at = 0.24f, swing = 0.56f, reach = 2.3f, arc = 40f, power = 1.4f } };
    static readonly Blow Split = new Blow { id = "split", name = "Splitter", at = 0.28f, swing = 0.62f, reach = 2.4f, arc = 45f, power = 1.5f, full = 3.2f, least = 0.14f, most = 0.80f, leap = 2.2f, hop = 0.30f };
    static readonly Blow[] Club = {
        new Blow { id = "crush", name = "Crush", at = 0.28f, swing = 0.58f, reach = 2.1f, arc = 65f, power = 1.35f }, new Blow { id = "backhand", name = "Backhand", at = 0.26f, swing = 0.56f, reach = 2.1f, arc = 75f, power = 1.35f },
        new Blow { id = "knell", name = "Knell", at = 0.36f, swing = 0.80f, reach = 2.2f, arc = 40f, power = 2.2f, crush = true } };
    static readonly Blow Ram = new Blow { id = "ram", name = "Doorbreaker", at = 0.18f, swing = 0.78f, reach = 2.3f, arc = 50f, power = 1.9f, full = 4.0f, least = 0.18f, most = 1.05f, crush = true };
    static readonly Blow[] Blade = {
        new Blow { id = "cut", name = "Cut", at = 11f / 60f, swing = 24f / 60f, reach = 2.4f, arc = 86.4f, power = 1f }, new Blow { id = "back", name = "Back cut", at = 11f / 60f, swing = 24f / 60f, reach = 2.4f, arc = 86.4f, power = 1f },
        new Blow { id = "thrust", name = "Thrust", at = 11f / 60f, swing = 24f / 60f, reach = 2.4f, arc = 86.4f, power = 1f } };
    static readonly Blow Whirl = new Blow { id = "whirl", name = "Whirling cut", at = 0.30f, swing = 0.66f, reach = 2.6f, arc = 180f, power = 1.4f, full = 2.8f, least = 0.15f, most = 0.80f, spin = true };
    static readonly Blow[] Pike = {
        new Blow { id = "thrust", name = "Thrust", at = 0.18f, swing = 0.46f, reach = 3.1f, arc = 26f, power = 1.15f }, new Blow { id = "low", name = "Low thrust", at = 0.18f, swing = 0.46f, reach = 3.1f, arc = 26f, power = 1.15f },
        new Blow { id = "haft", name = "Haft sweep", at = 0.27f, swing = 0.66f, reach = 2.9f, arc = 85f, power = 1.7f } };
    static readonly Blow Skewer = new Blow { id = "skewer", name = "Skewer", at = 0.24f, swing = 0.68f, reach = 3.7f, arc = 16f, power = 1.5f, full = 3.4f, least = 0.15f, most = 0.85f, leap = 1.6f };
    static readonly Blow[] Pole = {
        new Blow { id = "strike", name = "Strike", at = 0.17f, swing = 0.42f, reach = 2.9f, arc = 100f, power = 1.05f }, new Blow { id = "back", name = "Back strike", at = 0.16f, swing = 0.40f, reach = 2.9f, arc = 100f, power = 1.05f },
        new Blow { id = "lift", name = "Lift", at = 0.16f, swing = 0.38f, reach = 2.7f, arc = 45f, power = 1f }, new Blow { id = "crack", name = "Crack", at = 0.24f, swing = 0.56f, reach = 2.9f, arc = 40f, power = 1.6f } };
    static readonly Blow Legs = new Blow { id = "legs", name = "Leg sweep", at = 0.32f, swing = 0.76f, reach = 3.0f, arc = 180f, power = 1.2f, full = 2.4f, least = 0.14f, most = 0.75f, spin = true, reel = true };
    static readonly Blow Quake = new Blow { id = "quake", name = "Earthbreaker", at = 0.22f, swing = 0.95f, reach = 3.2f, arc = 180f, power = 2.2f, full = 4.9f, least = 0.24f, most = 1.30f, ring = true };
    static readonly Blow Great = new Blow { id = "great", name = "Great cut", at = 0.13f, swing = 0.62f, reach = 3.0f, arc = 100f, power = 1.6f, full = 3.4f, least = 0.18f, most = 0.95f };   // least: held this long, it's raised; most: as strong as it gets, and what it strikes reels
    public const float Tap = 0.34f;   // let go sooner than this and it was only a tap: the ordinary blow falls, however soon the arm was drawn back
    public const float Gap = 0.35f;   // rest longer than this between blows and he begins again
    static readonly Dictionary<ForgeClass, (Blow[] chain, Blow held)> Moves = new Dictionary<ForgeClass, (Blow[], Blow)> { [ForgeClass.Sword] = (Blade, Whirl), [ForgeClass.Longsword] = (Long, Great), [ForgeClass.Spear] = (Pike, Skewer),
        [ForgeClass.Axe] = (Hatchet, Split), [ForgeClass.Hammer] = (Maul, Quake), [ForgeClass.Mace] = (Club, Ram), [ForgeClass.Staff] = (Pole, Legs) };   // (after the blows themselves: they are made in this order)
    static readonly Blow Shot = new Blow { id = "cut", name = "Bow", at = 0.75f, swing = 1.05f, reach = 24f, arc = 4f, power = 2.4f };   // the bow has its own ways (LuminarHunt)
    public static Blow Next(ForgeClass k, int n) => Moves.TryGetValue(k, out var m) ? m.chain[n % m.chain.Length] : Shot;
    public static Blow Last(ForgeClass k) => Moves.TryGetValue(k, out var m) ? m.chain[m.chain.Length - 1] : Shot;
    public static Blow Held(ForgeClass k) => Moves.TryGetValue(k, out var m) ? m.held : null;
    public static float Charge(Blow h, float held) => h.power + (h.full - h.power) * Math.Max(0f, Math.Min(1f, (held - h.least) / (h.most - h.least)));
    // which kinds he knows how to fight with so far, and which take both his hands
    public static bool Fights(ForgeClass k) => k != ForgeClass.Bow;
    public static bool TwoHanded(ForgeClass k) => Kinds[(int)k].second != 0f;

    public static int BuyPrice(int baseline, int affinity, int civicTrust)
        => Math.Max(2, baseline - ClampStanding(affinity) - ClampStanding(civicTrust));
    public static int SellPrice(int baseline) => Math.Max(1, (baseline - 4) / 2);
    static int ClampStanding(int n) => Math.Max(-2, Math.Min(2, n));
}

public readonly struct ForgeLook
{
    // 0 = plain, 1 = decorated; and which of the kind's three shapes. No stat hooks here.
    public readonly bool Guard, Wrap, Pommel;
    public readonly int Shape;
    public ForgeLook(bool guard, bool wrap, bool pommel, int shape = 0)
    { Guard = guard; Wrap = wrap; Pommel = pommel; Shape = Math.Max(0, Math.Min(2, shape)); }
    // one number for the save, the same as the phone's: guard 1, wrap 2, pommel 4, shape times 8
    public int Bits => (Guard ? 1 : 0) | (Wrap ? 2 : 0) | (Pommel ? 4 : 0) | Shape << 3;
    public static ForgeLook Of(int bits) => new ForgeLook((bits & 1) != 0, (bits & 2) != 0, (bits & 4) != 0, bits >> 3 & 3);
}
