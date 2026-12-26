using System;
using System.Collections.Generic;
using System.Linq;

public sealed class ForgeWeapon
{
    public readonly LuminarWeaponClass Class;
    public readonly ForgeTier Tier;
    public readonly ForgeLook Look;
    public readonly string UniqueId;
    public readonly int Id;   // its place in the save; a refit keeps it
    internal ForgeWeapon(int id, LuminarWeaponClass kind, ForgeTier tier, ForgeLook look, string uniqueId = null)
    { Id = id; Class = kind; Tier = tier; Look = look; UniqueId = uniqueId; }
    public string Name => UniqueId != null ? "Sword of the Spirit" : tierName(Tier) + " " + Class.Shapes[Look.Shape].ToLowerInvariant();
    static string tierName(ForgeTier t) => t == ForgeTier.Peak ? "Light stone" : t.ToString();
}

// What the forge holds: the stall's shelf and what he has made. On its own (the editor checks) it keeps its own small purse and bag, as
// the starter did; in the game its purse is the knight's gold and its bag what he carries (LuminarForgeLoadout joins them with Join).
public sealed class LuminarForgeStock
{
    static readonly int[] Starter = { 2, 2, 2, 0, 0 }, Shelf = { 6, 4, 4, 2, 0 };
    readonly int[] own = (int[])Starter.Clone(), stall = (int[])Shelf.Clone();
    int ownGold = 35, next = 1;
    Func<int> purse; Action<int> pay; Func<string, int> have; Action<string, int> put;
    public event Action Changed;   // something to save
    public void Join(Func<int> purse, Action<int> pay, Func<string, int> have, Action<string, int> put) { this.purse = purse; this.pay = pay; this.have = have; this.put = put; }
    int Bag(int i) => have != null ? have(Goods[i]) : own[i];
    void Add(int i, int n) { if (put != null) put(Goods[i], n); else own[i] += n; }
    static readonly int[] Price = { 5, 6, 9, 16, 48 };
    static readonly string[] Goods = { "timber", "scrap_iron", "iron", "steel", "forge_peak" };
    readonly List<ForgeWeapon> owned = new List<ForgeWeapon>();
    public IReadOnlyList<ForgeWeapon> Owned => owned.AsReadOnly();
    public int Gold { get => purse != null ? purse() : ownGold; private set { if (pay != null) pay(value); else ownGold = value; } }
    public int Count(ForgeTier tier) => Bag((int)tier);
    public int Stock(ForgeTier tier) => stall[(int)tier];
    public static string GoodId(ForgeTier tier) => Goods[(int)tier];
    public static int Quote(ForgeTier tier, int affinity, int civicTrust)
        => LuminarForgeRules.BuyPrice(Price[(int)tier], affinity, civicTrust);
    public static int Sale(ForgeTier tier) => LuminarForgeRules.SellPrice(Price[(int)tier]);
    public static bool Open(int affinity, int civicTrust) => affinity > -2 && civicTrust > -2;

    public string Trade(ForgeTier tier, bool buy, int shownPrice, int affinity, int civicTrust)
    {
        if (!Open(affinity, civicTrust)) return "This stall is closed to you.";
        if (buy && tier == ForgeTier.Peak) return "Light stone is never sold. Look where a star has come down, or deep in a mine.";
        int i = (int)tier;
        int price = buy ? Quote(tier, affinity, civicTrust) : Sale(tier);
        if (shownPrice != price) return "The quote changed. Review the new price.";
        if (buy)
        {
            if (stall[i] == 0 || Gold < price) return "Sold out or not enough gold.";
            stall[i]--; Gold -= price; Add(i, 1); Changed?.Invoke();
            return "Bought one unit.";
        }
        if (Bag(i) == 0) return "No units to sell.";
        if (Gold > int.MaxValue - price) return "Purse full.";
        Add(i, -1); Gold += price;
        if (tier != ForgeTier.Peak) stall[i]++;
        Changed?.Invoke();
        return "Sold one unit.";
    }

    // Invoke from a validated one-time world reward, not from the shop.
    public void GrantMaterial(ForgeTier tier, int amount)
    { if (amount > 0) { Add((int)tier, amount); Changed?.Invoke(); } }

    public bool TryAwardSpirit(LuminarWeaponClass sword, out ForgeWeapon weapon)
    {
        weapon = null;
        if (sword == null || sword.kind != ForgeClass.Sword ||
            owned.Exists(w => w.UniqueId == "sword_spirit")) return false;
        weapon = new ForgeWeapon(next++, sword, ForgeTier.Peak, default, "sword_spirit");
        owned.Add(weapon); Changed?.Invoke();
        return true;
    }

    public string Commit(LuminarWeaponClass kind, ForgeTier tier, ForgeLook look,
        ForgeWeapon refit, out ForgeWeapon result)
    {
        result = null;
        if (kind == null) return "Choose a weapon class.";
        int index = refit == null ? -1 : owned.IndexOf(refit);
        if (refit != null && (index < 0 || refit.UniqueId != null || refit.Class.kind != kind.kind))
            return "Only a regular weapon you own can be refitted in its own class.";
        int cost = refit != null && refit.Tier == tier ? 0 : Math.Max(1, kind.materialUnits);
        int slot = (int)tier;
        if (Bag(slot) < cost) return "Not enough material. Nothing spent.";
        result = new ForgeWeapon(refit != null ? refit.Id : next++, kind, tier, look);
        if (index >= 0) owned[index] = result; else owned.Add(result);
        if (cost > 0) Add(slot, -cost);
        Changed?.Invoke();
        return cost == 0 ? "Appearance changed. No materials spent." : "Weapon ready.";
    }

    // the stall fills again each morning (ours: the starter's stall never did)
    public void Restock() { for (int i = 0; i < stall.Length; i++) stall[i] = Math.Max(stall[i], Shelf[i]); Changed?.Invoke(); }
    public ForgeWeapon Get(int id) => owned.Find(w => w.Id == id);

    // for the save: the shelf apart from the weapons, everything by its id, never by its place in a list
    public string PackStall() => string.Join(",", stall.Select((n, i) => Goods[i] + ":" + n));
    public string PackOwned() => next + "|" + string.Join(";", owned.Select(w => $"{w.Id}.{w.Class.Id}.{Goods[(int)w.Tier]}.{w.Look.Bits}.{w.UniqueId}"));
    public void Unpack(string shelf, string weapons)
    {
        if (shelf != null) foreach (var q in shelf.Split(',')) { int c = q.IndexOf(':'); int i = c > 0 ? Array.IndexOf(Goods, q.Substring(0, c)) : -1; if (i >= 0 && int.TryParse(q.Substring(c + 1), out int n)) stall[i] = Math.Max(0, n); }
        if (weapons == null) return; int bar = weapons.IndexOf('|'); if (bar < 0) return; owned.Clear(); int most = 0;
        foreach (var q in weapons.Substring(bar + 1).Split(';'))
        {
            var p = q.Split('.'); if (p.Length < 5 || !int.TryParse(p[0], out int id) || !int.TryParse(p[3], out int bits)) continue; var kind = Array.Find(LuminarWeaponClass.All, k => k.Id == p[1]); int tier = Array.IndexOf(Goods, p[2]); if (kind == null || tier < 0) continue;
            owned.Add(new ForgeWeapon(id, kind, (ForgeTier)tier, ForgeLook.Of(bits), p[4] == "" ? null : p[4])); most = Math.Max(most, id);
        }
        next = Math.Max(most + 1, int.TryParse(weapons.Substring(0, bar), out int n2) ? n2 : 1);
    }
}
