using System;
using UnityEngine;
using UnityEngine.InputSystem;

// The forge's test scene alone (menu 34): N puts the next of the great weapons in his hand, its last skill learned for nothing, so that every look and gift can be
// tried; and H does the same with his shields. No game scene has it, and it does nothing anywhere else.
public sealed class LuminarForgeTrial : MonoBehaviour
{
    static readonly string[] Turn = { "sword", "longsword", "hammer", "axe", "mace", "spear", "staff", "bow", "spirit" }; int at = -1, board;
    void Update()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "ForgeTest" || LuminarMenu.IsOpen) return; var k = Keyboard.current; if (k != null && k.hKey.wasPressedThisFrame) { board = (board + 1) % LuminarShields.All.Length; string s = LuminarShields.All[board]; LuminarStory.Flags.Add("own:" + s); LuminarGear.Wear(s); LuminarJournal.Toast($"{LuminarGear.Get(s).name}. {LuminarShields.Of(s).note}"); return; } if (k == null || !k.nKey.wasPressedThisFrame) return; var knight = LuminarKnight.Main; if (knight == null || knight.forgeLoadout == null) return;
        at = (at + 1) % Turn.Length; string id = Turn[at]; var a = LuminarGreat.Get(id); if (a == null) return; var stock = knight.forgeLoadout.Stock; if (!string.IsNullOrEmpty(a.node)) LuminarStory.Flags.Add("skill:" + a.node);
        if (id == "bow") { LuminarStory.Flags.Add("own:huntbow"); LuminarGear.Wear("huntbow"); LuminarGear.Add("arrow", 24); LuminarJournal.Toast($"{a.name}: B takes it out. {a.gift}: {a.does}"); return; }
        if (knight.Hunt != null && knight.Hunt.Out) knight.Hunt.PutAway(); var kind = Array.Find(LuminarWeaponClass.All, w => w.Id == (id == "spirit" ? "sword" : id)); ForgeWeapon mine = null;
        foreach (var w in stock.Owned) if (id == "spirit" ? w.UniqueId == "sword_spirit" : w.UniqueId == null && w.Class.kind == kind.kind) mine = w;
        if (mine == null && id == "spirit") stock.TryAwardSpirit(kind, out mine); else if (mine == null) { stock.GrantMaterial(ForgeTier.Steel, Mathf.Max(1, kind.materialUnits)); stock.Commit(kind, ForgeTier.Steel, default, null, out mine); }
        knight.forgeLoadout.Equip(mine); LuminarJournal.Toast($"{a.name}. {a.gift}: {a.does}");
    }
}
