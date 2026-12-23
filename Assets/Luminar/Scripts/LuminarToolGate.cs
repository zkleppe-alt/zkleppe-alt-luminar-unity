using System.Collections;
using UnityEngine;

// A way that a later tool opens: a cracked wall (the hammer), a passage too dark to enter (the lantern), a ring out of
// reach (the rope). Without the tool, E gives a hint; with it, the way opens (and stays open).
public sealed class LuminarToolGate : MonoBehaviour
{
    public string dungeon = "cata0";
    public string id;
    public string tool = "hammer";
    public GameObject[] blockers;
    public GameObject[] reveal;              // shown once it's open (a rope let down, a way through)
    public string title = "A cracked wall";
    [TextArea] public string[] hint, opened;
    public bool Opened => LuminarDungeon.Has(dungeon, "gate:" + id);

    void OnEnable() { LuminarGame.Applied += Refresh; Refresh(); }
    void OnDisable() => LuminarGame.Applied -= Refresh;
    void Refresh()
    {
        if (blockers != null) foreach (var b in blockers) if (b != null) b.SetActive(!Opened);
        if (reveal != null) foreach (var r in reveal) if (r != null) r.SetActive(Opened);
    }

    public void Use(LuminarInteractor actor)
    {
        if (Opened) return;
        if (!LuminarDungeon.HasTool(tool)) { actor.Say(title, hint); return; }
        LuminarDungeon.Set(dungeon, "gate:" + id);
        Refresh();
        actor.Say(title, opened);
    }
}
