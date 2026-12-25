using System;

public enum ForgeTier { Wood, Rusty, Iron, Steel, Peak }
public enum ForgeClass { Sword, Longsword, Spear, Axe, Bow, Hammer, Mace, Staff }   // saved by id (LuminarForgeRules.Kinds), so new ones go on the end

// Pure rules. Level/skill bonuses are added after the small quality adjustment.
public static class LuminarForgeRules
{
    public const float Peak = 1.16f;
    // The eight kinds, the same table as the phone's (Web/forge/rules.js). Sword to Bow are the plan's draft numbers; Hammer, Mace and
    // Staff were added after it and are drafts too. Reach is in browser tiles, the arc is half of it in degrees, times are seconds.
    // Shapes are looks alone.
    public sealed class Kind { public ForgeClass kind; public string id, name, part, note; public string[] shapes; public int hit, units; public float reach, arc, at, swing, second; }
    public static readonly Kind[] Kinds = {
        new Kind { kind = ForgeClass.Sword, id = "sword", name = "Sword", hit = 13, units = 2, reach = 2.4f, arc = 86.4f, at = 11f / 60f, swing = 24f / 60f, part = "Blade", shapes = new[] { "Sword", "Falchion", "Leaf sword" }, note = "Quick and sure. A shield goes with it." },
        new Kind { kind = ForgeClass.Longsword, id = "longsword", name = "Longsword", hit = 16, units = 3, reach = 2.7f, arc = 90f, at = 0.23f, swing = 0.58f, second = -0.15f, part = "Blade", shapes = new[] { "Longsword", "Flamberge", "Claymore" }, note = "Two hands, a long reach, a wide cut." },
        new Kind { kind = ForgeClass.Spear, id = "spear", name = "Spear", hit = 14, units = 3, reach = 3.1f, arc = 28f, at = 0.20f, swing = 0.52f, second = 0.5f, part = "Spearhead", shapes = new[] { "Spear", "Partisan", "Trident" }, note = "The longest reach, straight ahead." },
        new Kind { kind = ForgeClass.Axe, id = "axe", name = "Axe", hit = 17, units = 3, reach = 2.2f, arc = 68f, at = 0.27f, swing = 0.64f, part = "Axe head", shapes = new[] { "Axe", "Double axe", "Crescent axe" }, note = "Short, and it bites." },
        new Kind { kind = ForgeClass.Bow, id = "bow", name = "Bow", hit = 12, units = 2, reach = 24f, arc = 4f, at = 0.75f, swing = 1.05f, part = "Bow stave", shapes = new[] { "Bow", "Longbow", "Horn bow" }, note = "Draw, breathe, let go." },
        new Kind { kind = ForgeClass.Hammer, id = "hammer", name = "Hammer", hit = 18, units = 4, reach = 2.3f, arc = 60f, at = 0.32f, swing = 0.72f, second = -0.24f, part = "Hammer head", shapes = new[] { "Hammer", "Barrel maul", "Beaked hammer" }, note = "The hardest blow there is, and the slowest." },
        new Kind { kind = ForgeClass.Mace, id = "mace", name = "Mace", hit = 15, units = 3, reach = 2.1f, arc = 78f, at = 0.21f, swing = 0.48f, part = "Mace head", shapes = new[] { "Mace", "Morning star", "Knobbed mace" }, note = "One hand, close in, and heavy for its size." },
        new Kind { kind = ForgeClass.Staff, id = "staff", name = "Bo staff", hit = 12, units = 2, reach = 2.9f, arc = 110f, at = 0.17f, swing = 0.42f, second = 0.42f, part = "Staff caps", shapes = new[] { "Bo staff", "Knobbed staff", "Shepherd's crook" }, note = "Both ends of it. Quick, and it sweeps wide." } };
    public static float Quality(ForgeTier tier) => tier switch
    {
        ForgeTier.Wood => 0.60f, ForgeTier.Rusty => 0.92f,
        ForgeTier.Iron => 1.00f, ForgeTier.Steel => 1.08f,
        ForgeTier.Peak => Peak, _ => throw new ArgumentOutOfRangeException(nameof(tier))
    };
    public static float CleanHit(float classBase, ForgeTier tier, int level, int skillAttack)
        => classBase * Quality(tier) + (Math.Max(1, level) - 1) * 3f + Math.Max(0, skillAttack);
    public static float SwordOfSpiritHit(float swordBase, int level, int skillAttack)
        => CleanHit(swordBase, ForgeTier.Peak, level, skillAttack);
    public static float CritChance(float playerCrit, bool spiritEquipped)
        => Math.Max(0f, Math.Min(0.75f, playerCrit + (spiritEquipped ? 0.12f : 0f)));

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
