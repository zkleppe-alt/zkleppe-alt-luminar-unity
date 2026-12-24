using System.Collections;
using UnityEngine;

// A room's demons: on once they're all down (and the save remembers the room's cleared; they don't come back).
public sealed class LuminarRoomClear : MonoBehaviour, ILuminarSwitch
{
    public string dungeon = "cata0";
    public string id;
    public LuminarClaw[] claws;
    public string message = "The hall falls quiet.";
    bool cleared;
    public bool On => cleared || LuminarDungeon.Has(dungeon, "clear:" + id);   // (read even while it is hidden: the drowned galleries' clear lives under the low water)

    void OnEnable() { LuminarGame.Applied += Refresh; Refresh(); }
    void OnDisable() => LuminarGame.Applied -= Refresh;
    void Refresh()
    {
        cleared = LuminarDungeon.Has(dungeon, "clear:" + id);
        if (cleared && claws != null) foreach (var c in claws) if (c != null) c.gameObject.SetActive(false);
    }

    void Update()
    {
        if (cleared || claws == null) return;
        foreach (var c in claws) if (c != null && c.gameObject.activeInHierarchy && c.Health != null && c.Health.Alive) return;
        cleared = true;
        LuminarDungeon.Set(dungeon, "clear:" + id);
        if (!string.IsNullOrEmpty(message)) LuminarJournal.Toast(message);
    }
}
