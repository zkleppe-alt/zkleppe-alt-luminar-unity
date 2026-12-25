using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class LuminarForgeChecks
{
    [MenuItem("Luminar/Run forge checks")]
    public static void Run()
    {
        var sword = ScriptableObject.CreateInstance<LuminarWeaponClass>();
        try
        {
            var s = new LuminarForgeStock();
            var plain = default(ForgeLook);
            for (int i = 1; i <= 4; i++)
                Check(LuminarForgeRules.Quality((ForgeTier)(i - 1)) < LuminarForgeRules.Quality((ForgeTier)i), "ordered tiers");
            Check(LuminarForgeRules.CleanHit(13, ForgeTier.Peak, 6, 3) ==
                LuminarForgeRules.SwordOfSpiritHit(13, 6, 3), "same clean hit");
            Check(LuminarForgeRules.CritChance(.06f, true) > LuminarForgeRules.CritChance(.06f, false), "relic crit");
            Check(LuminarForgeRules.CleanHit(13, ForgeTier.Iron, 6, 3) >
                LuminarForgeRules.CleanHit(13, ForgeTier.Peak, 1, 0), "progression exceeds material gain");
            s.Commit(sword, ForgeTier.Steel, plain, null, out var missing);
            Check(missing == null && s.Owned.Count == 0 && s.Gold == 35, "failed craft is atomic");
            int price = LuminarForgeStock.Quote(ForgeTier.Iron, 1, 1);
            Check(price == 7, "affinity and civic trust both feed price");
            s.Trade(ForgeTier.Iron, true, 9, 1, 1);
            Check(s.Gold == 35 && s.Stock(ForgeTier.Iron) == 4, "stale quote not committed");
            s.Trade(ForgeTier.Iron, true, price, 1, 1);
            Check(s.Gold == 28 && s.Stock(ForgeTier.Iron) == 3 && s.Count(ForgeTier.Iron) == 3, "trade updates same bag as forge");
            s.Commit(sword, ForgeTier.Iron, plain, null, out var crafted);
            Check(crafted != null && s.Count(ForgeTier.Iron) == 1, "craft consumes just the recipe");
            s.Commit(sword, ForgeTier.Iron, new ForgeLook(true, false, true), crafted, out var refit);
            Check(refit != null && refit.Look.Guard && refit.Look.Pommel && s.Owned.Count == 1 && s.Count(ForgeTier.Iron) == 1, "cosmetic refit is free");
            Check(s.TryAwardSpirit(sword, out var spirit) && !s.TryAwardSpirit(sword, out _), "no duplicate relic");
            s.Commit(sword, ForgeTier.Iron, plain, spirit, out var changedRelic);
            Check(changedRelic == null && s.Owned.Count == 2, "fixed relic cannot be refitted");
            s.Trade(ForgeTier.Peak, true, 48, 0, 0);
            Check(s.Count(ForgeTier.Peak) == 0, "peak cannot be bought from the common stall");
            int sale = LuminarForgeStock.Sale(ForgeTier.Iron);
            s.Trade(ForgeTier.Iron, false, sale, 1, 1);
            Check(s.Count(ForgeTier.Iron) == 0 && s.Gold == 28 + sale && s.Stock(ForgeTier.Iron) == 4, "sale clears one shared unit");
            var gear = new Dictionary<string, string>();
            foreach (var p in LuminarForgeRelics.ArmorOfGod) gear[p.Slot] = p.Id;
            Check(LuminarForgeRelics.FullSet(gear), "six correct slots unlock the set");
            gear["weapon"] = "forge_peak";
            Check(!LuminarForgeRelics.FullSet(gear), "peak material cannot complete the set");
            Debug.Log("Luminar forge rule checks passed (not a scene or input test).");
        }
        finally { UnityEngine.Object.DestroyImmediate(sword); }
    }
    static void Check(bool pass, string label)
    { if (!pass) throw new InvalidOperationException("Forge check failed: " + label); }
}
