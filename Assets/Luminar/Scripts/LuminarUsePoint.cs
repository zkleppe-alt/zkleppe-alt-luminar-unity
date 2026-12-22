using UnityEngine;

public sealed class LuminarUsePoint : MonoBehaviour
{
    public enum ActionKind { Talk, Door, GuardianDoor, General }
    public ActionKind action;
    public string label = "Villager";
    [Min(0.1f)] public float reach = 1.7f * LuminarScale.Tile; // core.js: default nearest check (tiles), in metres
    [TextArea] public string[] lines;
    public GameObject barrier;             // Closed mesh/collider. Keep this point on a separate object.
    public LuminarChapelEncounter chapel;
    public bool blessingRequired;          // Use on a separate exit / next-chapter door.
    bool opened;

    public bool Visible => isActiveAndEnabled && !opened
        && (action != ActionKind.General || (chapel != null && chapel.GeneralAvailable));
    public string Prompt => (action == ActionKind.Talk || action == ActionKind.General ? "Talk to " : "Open ") + label;

    public void Use(LuminarInteractor actor)
    {
        if (!Visible) return;
        if (action == ActionKind.Talk) { actor.Say(label, lines); return; }
        if (action == ActionKind.General) { chapel.OpenTrial(actor); return; }
        if (blessingRequired && (chapel == null || !chapel.Cleansed))
        {
            actor.Say(label, new[] { "Receive the general's blessing first." });
            return;
        }
        if (action == ActionKind.GuardianDoor && (chapel == null || !chapel.Begin(actor))) return;
        opened = true;
        if (barrier != null) barrier.SetActive(false);
    }
}
