using System;
using System.Collections.Generic;
using UnityEngine;

// The knight's gear, the shops' wares, and what he carries (Resources/Story/gear.json, from the browser game's EQUIP,
// SHOP_ITEMS and POTIONS by Tools/story/export_gear.py). One piece worn in each slot: weapon, shield, helm, body, legs,
// hands, cloak, ring, bow. What he owns and what he wears are kept in the story's flags (own:<id>, wear:<slot>=<id>), so
// they save with everything else; what he carries (bread, greater draughts, elixirs) is counted in the save's items.
// The generals' gifts are gear like the rest now: the old "gear:..." flags of an earlier save become them (Migrate).
public static class LuminarGear
{
    [Serializable] public class Item { public string id, name, slot, note, kind, type, special, suit, sold; public int price, atk, defence, hp, heal; public float crit; public bool gift; public string arm, boost; public float quality; public int metal, look; }   // arm..: a weapon's kind, how good its metal is, how it looks, and a general's gift's own virtue (LuminarForgeRules)
    [Serializable] class Data { public Item[] items; public string[] slots; }

    static Data data;
    static Data D
    {
        get
        {
            if (data != null) return data;
            var t = Resources.Load<TextAsset>("Story/gear");
            data = t != null ? JsonUtility.FromJson<Data>(t.text) : new Data { items = new Item[0], slots = new string[0] };
            return data;
        }
    }
    public static Item[] Items => D.items;
    public static string[] Slots => D.slots;
    public static Item Get(string id) => Array.Find(D.items, i => i.id == id);
    public static string SlotName(string s) => s == "body" ? "Armour" : s == "helm" ? "Helm" : char.ToUpper(s[0]) + s.Substring(1);
    static readonly Dictionary<string, string> Starting = new Dictionary<string, string> { { "weapon", "rusty" }, { "shield", "knight_shield" }, { "body", "knight_plate" }, { "helm", "knight_helm" } };

    // ---------- owning and wearing ----------
    public static bool Owns(string id) => Starting.ContainsValue(id) || LuminarStory.Flags.Contains("own:" + id);
    public static string Worn(string slot)
    {
        foreach (var f in LuminarStory.Flags) if (f.StartsWith("wear:" + slot + "=")) return f.Substring(6 + slot.Length);
        return Starting.TryGetValue(slot, out var s) ? s : null;
    }
    public static bool Wearing(string id) { var it = Get(id); return it != null && Worn(it.slot) == id; }
    public static void Wear(string id)
    {
        var it = Get(id); if (it == null || !Owns(id)) return;
        if (it.slot == "weapon") LuminarForgeLoadout.PutBy();   // one sword in his hand at a time
        LuminarStory.Flags.RemoveWhere(f => f.StartsWith("wear:" + it.slot + "="));
        LuminarStory.Flags.Add("wear:" + it.slot + "=" + id);
    }
    public static void TakeOff(string slot) { LuminarStory.Flags.RemoveWhere(f => f.StartsWith("wear:" + slot + "=")); LuminarStory.Flags.Add("wear:" + slot + "="); }
    static int Score(Item i) => i == null ? -1 : Mathf.RoundToInt(LuminarForgeLoadout.Worth(i) * 3f) + i.atk * 3 + i.defence * 2 + i.hp + Mathf.RoundToInt(i.crit * 100f);
    // a new piece: kept, and put on at once if it is better than what is worn in its slot
    public static void Give(string id)
    {
        var it = Get(id); if (it == null) return;
        LuminarStory.Flags.Add("own:" + id);
        if (it.slot == "weapon" && LuminarForgeLoadout.Forged) return;   // his own make stays in his hand; the gift is in the menu when he wants it
        if (Score(it) > Score(Get(Worn(it.slot)))) Wear(id);
    }
    public static IEnumerable<Item> OwnedIn(string slot) { foreach (var i in D.items) if (i.slot == slot && i.kind == "gear" && Owns(i.id)) yield return i; }

    // what the worn pieces add up to (a weapon only while it's in his hand: a forged one is counted by the forge's rule instead)
    static bool Laid(string slot) => slot == "weapon" && LuminarForgeLoadout.Forged;
    public static int Atk => Sum(i => i.atk);
    public static int Def => Sum(i => i.defence);
    public static int Hp => Sum(i => i.hp);
    public static float Crit { get { float c = 0f; foreach (var s in D.slots) { if (Laid(s)) continue; var i = Get(Worn(s) ?? ""); if (i != null) c += i.crit; } return c; } }
    static int Sum(Func<Item, int> f) { int n = 0; foreach (var s in D.slots) { if (Laid(s)) continue; var i = Get(Worn(s) ?? ""); if (i != null) n += f(i); } return n; }

    // an earlier save: the generals' gifts were flags that simply added up; now they are gear, and worn
    static readonly (string flag, string id)[] Old = {
        ("gear:aiden-blade", "blade_aiden"), ("gear:gideon-sword", "sword_gideon"), ("gear:ruth-shield", "shield_ruth"), ("gear:miriam-armour", "armor_miriam"),
        ("gear:michael-armour", "armor_michael"), ("gear:deborah-helm", "helm_deborah"), ("gear:caleb-gauntlets", "gaunt_caleb"), ("gear:josiah-cloak", "cloak_josiah"),
        ("gear:lydia-ring", "ring_lydia"), ("gear:samuel-bow", "bow_samuel") };
    public static void Migrate()
    {
        foreach (var (flag, id) in Old)
            if (LuminarStory.Flags.Contains(flag) && !LuminarStory.Flags.Contains("own:" + id)) Give(id);
    }

    // ---------- what he carries ----------
    static readonly Dictionary<string, int> carried = new Dictionary<string, int>();
    public static int Count(string id) => carried.TryGetValue(id, out int n) ? n : 0;
    public static IEnumerable<KeyValuePair<string, int>> All => carried;
    public static void Add(string id, int n = 1) { carried[id] = Mathf.Max(0, Count(id) + n); }
    public static List<string> Capture() { var l = new List<string>(); foreach (var kv in carried) if (kv.Value > 0) l.Add(kv.Key + "=" + kv.Value); return l; }
    public static void Restore(List<string> saved)
    {
        carried.Clear();
        if (saved == null) return;
        foreach (var s in saved) { int e = s.IndexOf('='); if (e > 0 && int.TryParse(s.Substring(e + 1), out int n)) carried[s.Substring(0, e)] = n; }
    }
    // eat or drink something carried (the healing draughts are the knight's own count, as before)
    public static string Use(string id, LuminarKnight knight)
    {
        var it = Get(id); if (it == null || knight == null) return "";
        int have = id == "potion" ? knight.potions : Count(id);
        if (have <= 0) return "You have none.";
        if (knight.Health.HP >= knight.Health.maxHP) return "You're already whole.";
        if (id == "potion") knight.potions--; else Add(id, -1);
        int got = knight.Health.Heal(id == "potion" ? knight.potionHeal : it.heal);
        return $"{it.name}: +{got} health.";
    }
}
