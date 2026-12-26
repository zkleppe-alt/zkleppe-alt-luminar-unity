using UnityEngine;

// An anvil and its material stall, in one panel. It opens through a use point (action Forge), or the Homestead's smithy opens it itself.
// The weapon turns in the air over the anvil while he chooses; making one takes three blows of the hammer.
public sealed class LuminarForgeStation : MonoBehaviour
{
    public LuminarWeaponClass[] classes; // Empty: the eight of LuminarForgeRules.Kinds. Else one of each, in ForgeClass order, Sword first.
    public Vector3 anvil = new Vector3(0, 1f, 0);   // where its face is, from this object
    public System.Action<Vector3> rung;             // each blow (the Homestead's sparks)
    [Range(-2, 2)] public int merchantAffinity, civicTrust;
    LuminarForgeLoadout loadout;
    LuminarInteractor actor;
    ForgeWeapon refit;
    int classIndex, browseIndex;
    ForgeTier tier, marketTier;
    ForgeLook look;
    LuminarForgeStock Stock => loadout.Stock;
    LuminarWeaponClass Kind => classes[classIndex];
    static string TierName(ForgeTier t) => t == ForgeTier.Peak ? "Light stone" : t.ToString();
    static ForgeTier Next(ForgeTier t) => (ForgeTier)(((int)t + 1) % 5);
    bool Ready => actor != null && actor.isActiveAndEnabled && loadout != null && isActiveAndEnabled;

    public void Open(LuminarInteractor user)
    {
        actor = user;
        loadout = user.GetComponent<LuminarForgeLoadout>();
        if (classes == null || classes.Length == 0) classes = LuminarWeaponClass.All;
        if (loadout == null || classes.Length != LuminarForgeRules.Kinds.Length)
        { user.Say("Forge", new[] { "Forge setup needs a loadout and one class asset of each kind." }); return; }
        loadout.Morning();
        for (int i = 0; i < classes.Length; i++)
            if (classes[i] == null || (int)classes[i].kind != i)
            { user.Say("Forge", new[] { "Check the forge class assets and order." }); return; }
        Home();
    }

    void Home(string message = "The forge")
    {
        if (!Ready) return; Show(loadout.Equipped);
        actor.Ask(message, new[] { "Make a weapon", "Owned weapons", "Trade materials", "Leave" }, i => {
            if (!Ready) return; if (i == 3) Hide();
            if (i == 0) { refit = null; classIndex = 0; tier = ForgeTier.Rusty; look = default; Design(); }
            if (i == 1) { browseIndex = 0; Browse(); }
            if (i == 2) { marketTier = ForgeTier.Iron; Market(); }
        });
    }

    void Design()
    {
        string type = refit == null ? "Next kind" : "Back to owned weapons"; Show(classIndex, tier, look);
        float hit = LuminarForgeRules.CleanHit(Kind.baseHit, tier, loadout.level, loadout.skillAttack) * LuminarForgeRules.Kinds[classIndex].power;
        int cost = refit != null && refit.Tier == tier ? 0 : Mathf.Max(1, Kind.materialUnits);
        actor.Ask($"{Kind.Name}: {Kind.Shapes[look.Shape].ToLowerInvariant()}, {Kind.MaterialSlot.ToLowerInvariant()} of {TierName(tier).ToLowerInvariant()}\nA blow {hit:0.0} | Need {cost} / Have {Stock.Count(tier)}",
            new[] { type, "Next shape", "Next material", "Style & review" }, i => {
                if (!Ready) return;
                if (i == 0 && refit != null) { Browse(); return; }
                if (i == 0) { classIndex = (classIndex + 1) % classes.Length; look = new ForgeLook(look.Guard, look.Wrap, look.Pommel); }
                if (i == 1) look = new ForgeLook(look.Guard, look.Wrap, look.Pommel, (look.Shape + 1) % 3);
                if (i == 2) tier = Next(tier);
                if (i == 3) Style(); else Design();
            });
    }

    void Style()
    {
        Show(classIndex, tier, look); string guardLabel = Kind.Ranged ? "Limb trim" : "Guard / collar";
        string pommelLabel = Kind.Ranged ? "Tip caps" : "Pommel / endcap";
        actor.Ask("Style changes looks only", new[] {
            $"{guardLabel}: {(look.Guard ? "decorated" : "plain")}",
            $"Grip wrap: {(look.Wrap ? "blue" : "brown")}",
            $"{pommelLabel}: {(look.Pommel ? "decorated" : "plain")}", "Review" }, i => {
                if (!Ready) return;
                if (i == 3) { Review(); return; }
                look = new ForgeLook(i == 0 ? !look.Guard : look.Guard,
                    i == 1 ? !look.Wrap : look.Wrap, i == 2 ? !look.Pommel : look.Pommel, look.Shape);
                Style();
            });
    }

    void Review()
    {
        int cost = refit != null && refit.Tier == tier ? 0 : Mathf.Max(1, Kind.materialUnits);
        string message = $"{TierName(tier)} {Kind.Shapes[look.Shape].ToLowerInvariant()}: {cost} units (have {Stock.Count(tier)})\n" +
            $"Trim {(look.Guard ? "decorated" : "plain")}; wrap {(look.Wrap ? "blue" : "brown")}; " +
            $"end {(look.Pommel ? "decorated" : "plain")}";
        string action = refit == null ? "Confirm craft" : "Confirm refit";
        actor.Ask(message, new[] { action, "Back to design", "Cancel" }, i => {
            if (!Ready) return;
            if (i == 0)
            {
                string result = Stock.Commit(Kind, tier, look, refit, out ForgeWeapon item);
                if (item != null && refit != null && loadout.Equipped == item) loadout.Equip(item);   // made over in his hand: his numbers follow
                if (item != null && refit == null) Strike(item, result); else if (item != null) Home(result); else actor.Say("Forge", new[] { result }, Design);
            }
            else if (i == 1) Design(); else Home("Cancelled. Nothing spent.");
        });
    }

    void Browse()
    {
        if (Stock.Owned.Count == 0) { Home("No weapons made yet."); return; }
        var item = Stock.Owned[browseIndex % Stock.Owned.Count];
        Show(item); bool held = loadout.Equipped == item; string title = $"{item.Name}{(item.UniqueId == null ? "" : " (fixed)")}{(held ? ", in your hand" : "")}\n{browseIndex % Stock.Owned.Count + 1} of {Stock.Owned.Count}";
        actor.Ask(title, new[] { held ? "Put it by" : "Equip", "Refit", "Next weapon", "Back" }, i => {
            if (!Ready) return;
            if (i == 0 && held) { LuminarForgeLoadout.PutBy(); Home("Put by. You take up your old sword."); return; }
            if (i == 0) Home(loadout.Equip(item) ? "Equipped." : "It's yours, but he hasn't learned to fight with one yet. Swords, longswords and hammers for now.");
            if (i == 1 && item.UniqueId != null) { Home("Relics keep their original form."); return; }
            if (i == 1) { refit = item; classIndex = (int)item.Class.kind; tier = item.Tier; look = item.Look; Design(); }
            if (i == 2) { browseIndex = (browseIndex + 1) % Stock.Owned.Count; Browse(); }
            if (i == 3) Home();
        });
    }

    void Market(string note = "")
    {
        int price = LuminarForgeStock.Quote(marketTier, merchantAffinity, civicTrust);
        int sale = LuminarForgeStock.Sale(marketTier);
        bool open = LuminarForgeStock.Open(merchantAffinity, civicTrust);
        string buy = marketTier == ForgeTier.Peak ? "World find only" : $"Buy 1: {price} gold";
        string sell = $"Sell 1: {sale} gold";
        actor.Ask($"{note}{(note == "" ? "" : "\n")}{TierName(marketTier)} | {Stock.Gold} gold\n" +
            $"Stall {Stock.Stock(marketTier)} / Yours {Stock.Count(marketTier)}" +
            (open ? $" | Affinity {merchantAffinity} / trust {civicTrust}" : " | Stall closed"),
            new[] { "Next material", open ? buy : "Cannot buy", open ? sell : "Cannot sell", "Back" }, i => {
                if (!Ready) return;
                if (i == 3) { Home(); return; }
                if (i == 0) { marketTier = Next(marketTier); Market(); return; }
                Market(Stock.Trade(marketTier, i == 1, i == 1 ? price : sale, merchantAffinity, civicTrust));
            });
    }

    // ---------- the blows, and the weapon turning over the anvil ----------
    GameObject over; string shown = "";
    void Show(ForgeWeapon w) { if (w == null) Hide(); else Show((int)w.Class.kind, w.Tier, w.Look); }
    void Show(int kind, ForgeTier t, ForgeLook l)
    {
        string key = $"{kind}.{(int)t}.{l.Bits}"; if (key == shown && over != null) return; var was = over != null ? over.transform.rotation : transform.rotation; Hide(); shown = key;
        over = new GameObject("On the anvil"); over.transform.SetParent(transform, false); over.transform.localPosition = anvil + Vector3.up * 0.85f; over.transform.rotation = was;
        var arm = LuminarForgeArt.Make(LuminarForgeRules.Kinds[kind].id, t, l, over.transform); var b = LuminarForgeArt.Size(arm); arm.transform.localPosition = -b.center; over.transform.localScale = Vector3.one * (1.15f / Mathf.Max(b.size.y, 0.9f));
    }
    void Hide() { if (over != null) Destroy(over); over = null; shown = ""; }
    void Update()
    {
        if (over == null) return; over.transform.Rotate(0, 32f * Time.deltaTime, 0, Space.World);
        if (actor == null || !hammering && !actor.ControlsLocked) Hide();   // he has left it
    }
    void OnDisable() { Hide(); hammering = false; }
    bool hammering;
    void Strike(ForgeWeapon made, string result)
    {
        var knight = actor.GetComponent<LuminarKnight>(); Vector3 at = transform.TransformPoint(anvil); hammering = true;
        if (knight != null && knight.Work(LuminarKnight.Chores.Chop, 2.1f, at, () => { hammering = false; Home($"{made.Name}: {char.ToLower(result[0])}{result.Substring(1)}"); })) { StartCoroutine(Ring(at)); return; }
        hammering = false; Home(result);
    }
    System.Collections.IEnumerator Ring(Vector3 at) { for (int n = 0; n < 3; n++) { yield return new WaitForSeconds(n == 0 ? 0.45f : 0.62f); LuminarHuntSound.Play("clang", 0.6f); rung?.Invoke(at); } yield return new WaitForSeconds(0.8f); hammering = false; }
}
