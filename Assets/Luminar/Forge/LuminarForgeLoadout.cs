using System;
using UnityEngine;

// What the knight has made at a forge, and which of it is in his hand. It sits on the knight (he adds it himself) and joins the forge's
// stock to the rest of the game: his gold, the materials he carries (LuminarGear's items: timber, scrap_iron, iron, steel, forge_peak),
// his level and what he has learned.
//   SAVED    as the story's flags, each apart from the others: forge:own= (what he has made), forge:held= (which is in his hand),
//            forge:stall= (the shelf) and forge:day= (the last morning it was filled).
//   COMBAT   what's in his hand, forged or from the gear he wears, goes by one rule (LuminarForgeRules): its kind gives the blows, its metal
//            a little, his level and his skills the most. Everything but a forged bow can be fought with so far.
public sealed class LuminarForgeLoadout : MonoBehaviour
{
    const string Own = "forge:own=", Held = "forge:held=", Stall = "forge:stall=", Day = "forge:day=", Begun = "forge:begun";
    public static LuminarForgeLoadout Main { get; private set; }
    LuminarKnight knight; LuminarForgeStock stock; GameObject shape; string shown = ""; LuminarRig rig;

    void Awake() { Main = this; knight = GetComponent<LuminarKnight>(); LuminarGame.Applied += Again; if (GetComponent<LuminarGrip>() == null) gameObject.AddComponent<LuminarGrip>(); if (GetComponent<LuminarHands>() == null) gameObject.AddComponent<LuminarHands>(); if (GetComponent<LuminarCarry>() == null) gameObject.AddComponent<LuminarCarry>(); }
    void Start() => LuminarLightStone.Wake(GetComponent<LuminarInteractor>());   // the fallen stars, and the veins in the mines
    void OnDestroy() { if (Main == this) Main = null; LuminarGame.Applied -= Again; }
    void Again() { stock = null; }   // a save was put on: read it afresh (his numbers are worked out again just after)

    public int level => knight != null ? Mathf.Max(1, knight.level) : 1;
    public int skillAttack => Mathf.RoundToInt(LuminarSkills.Sum(b => b.atk));   // from the skills he has learned, nothing else
    public LuminarForgeStock Stock { get { if (stock == null) Load(); return stock; } }
    static string Flag(string key) { foreach (var f in LuminarStory.Flags) if (f.StartsWith(key, StringComparison.Ordinal)) return f.Substring(key.Length); return null; }
    static void Put(string key, string value) { LuminarStory.Flags.RemoveWhere(f => f.StartsWith(key, StringComparison.Ordinal)); if (value != null) LuminarStory.Flags.Add(key + value); }
    void Load()
    {
        stock = new LuminarForgeStock(); stock.Join(() => knight != null ? knight.gold : 0, g => { if (knight != null) knight.gold = g; }, LuminarGear.Count, (id, n) => LuminarGear.Add(id, n)); stock.Unpack(Flag(Stall), Flag(Own)); stock.Changed += Keep;
    }
    void Keep() { Put(Own, stock.PackOwned()); Put(Stall, stock.PackStall()); if (LuminarGame.Current != null) LuminarGame.Current.Save(); }

    // he comes to the anvil: two each of timber, scrap and iron the first time, and the shelf filled if it's a new day
    public void Morning()
    {
        var s = Stock; if (LuminarStory.Flags.Add(Begun)) for (int t = 0; t < 3; t++) s.GrantMaterial((ForgeTier)t, 2);
        int day = LuminarVillageClock.Main != null ? LuminarVillageClock.Main.day : 0; if (Flag(Day) == day.ToString()) return; Put(Day, day.ToString()); s.Restock();
    }

    // ---------- in his hand ----------
    public static bool Forged { get { var h = Flag(Held); return h != null && h != "0"; } }
    public ForgeWeapon Equipped => Flag(Held) is string h && int.TryParse(h, out int id) ? Stock.Get(id) : null;
    public bool SpiritEquipped => Equipped?.UniqueId == "sword_spirit";
    public bool Equip(ForgeWeapon item)
    {
        if (item == null || !LuminarForgeRules.Fights(item.Class.kind)) return false; if (Stock.Get(item.Id) != item) return false;
        Put(Held, item.Id.ToString()); LuminarProgress.Recalc(knight); if (LuminarGame.Current != null) LuminarGame.Current.Save(); return true;
    }
    public static void PutBy() { if (!Forged) return; Put(Held, null); if (Main != null && Main.knight != null) LuminarProgress.Recalc(Main.knight); }
    // a clean blow, before luck: the metal changes only the sword's own part of it, then +3 a level and what he has learned
    // (LuminarForgeRules); then what else he wears (gauntlets, a ring) and a good meal, as with any sword
    public float Clean { get { var w = Equipped; float hit; if (w != null) hit = LuminarForgeRules.CleanHit(w.Class.baseHit, w.Tier, level, skillAttack); else { var g = Worn; hit = LuminarForgeRules.CleanHit(LuminarForgeRules.Kinds[(int)KindOf(g)].hit, g != null && g.quality > 0f ? g.quality : 0.92f, level, skillAttack); } return (hit + LuminarGear.Atk) * LuminarMeals.Attack; } }
    // the bought or given weapon he wears, when nothing forged is in his hand
    static LuminarGear.Item Worn => Forged ? null : LuminarGear.Get(LuminarGear.Worn("weapon") ?? "");
    static ForgeClass KindOf(LuminarGear.Item g) { int i = g == null || string.IsNullOrEmpty(g.arm) ? 0 : Array.FindIndex(LuminarForgeRules.Kinds, k => k.id == g.arm); return (ForgeClass)Mathf.Max(0, i); }
    public ForgeClass Kind { get { var w = Equipped; return w != null ? w.Class.kind : KindOf(Worn); } }
    public string Boost => Worn?.boost ?? "";   // a general's sword: "mend" (Aiden's), "sent" (Gideon's)
    public static float Worth(LuminarGear.Item g) => string.IsNullOrEmpty(g.arm) ? 0f : LuminarForgeRules.Kinds[(int)KindOf(g)].hit * g.quality;

    // ---------- seen ---------- what is in his hand, in place of the old sword, wherever that is carried
    void LateUpdate()
    {
        if (rig == null) { rig = GetComponentInChildren<LuminarRig>(); if (rig == null) return; } if (rig.sword == null || Time.frameCount % 6 != 0) return; var w = Equipped; var g = w == null ? Worn : null; if (g != null && (string.IsNullOrEmpty(g.arm) || g.metal < 0)) g = null; string great = LuminarGreat.Of(LuminarForgeRules.Kinds[(int)Kind].id); string want = great != "" ? "great." + great : w != null ? $"{w.Class.Id}.{(int)w.Tier}.{w.Look.Bits}" : g != null ? $"{g.arm}.{g.metal}.{g.look}" : ""; if (want == shown) return; shown = want;
        if (shape != null) { shape.transform.SetParent(null); Destroy(shape); shape = null; } foreach (var r in rig.sword.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = want != ""; if (want == "") return;
        shape = great != "" ? LuminarGreat.Make(great, rig.sword.transform) : w != null ? LuminarForgeArt.Make(w.Class.Id, w.Tier, w.Look, rig.sword.transform) : LuminarForgeArt.Make(g.arm, (ForgeTier)g.metal, ForgeLook.Of(g.look), rig.sword.transform); shape.transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);   // the models stand up +y with the edge toward -z; his sword lies along +z, and cuts downward
    }
}
