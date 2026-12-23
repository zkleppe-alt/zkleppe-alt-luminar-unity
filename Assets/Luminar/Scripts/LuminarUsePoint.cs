using UnityEngine;

public sealed class LuminarUsePoint : MonoBehaviour
{
    public enum ActionKind { Talk, Door, GuardianDoor, General, Ride, Find }
    public ActionKind action;
    public string label = "Villager";
    [Min(0.1f)] public float reach = 1.7f * LuminarScale.Tile; // core.js: default nearest check (tiles), in metres
    [TextArea] public string[] lines;
    public GameObject barrier;             // Closed mesh/collider. Keep this point on a separate object.
    public LuminarChapelEncounter chapel;
    public string verb;                    // Talk: what the prompt says instead of "Talk to" (doors: "Knock at")
    public string speaker;                 // Talk: who answers, when it isn't the label (the house's door)
    public LuminarLift lift;               // Ride: the lift this landing belongs to
    public bool liftTop;                   // Ride: this is the top landing
    public LuminarFind find;               // Find: the thing worth a look
    public bool blessingRequired;          // Use on a separate exit / next-chapter door.
    bool opened;

    public bool Visible => isActiveAndEnabled && !opened
        && (action != ActionKind.General || (chapel != null && chapel.GeneralAvailable))
        && (action != ActionKind.Ride || (lift != null && !lift.Moving));
    public string Prompt => action == ActionKind.Ride ? "Ride the lift " + (liftTop ? "down" : "up")
        : action == ActionKind.Find ? "Look at " + label
        : !string.IsNullOrEmpty(verb) ? verb + " " + label
        : (action == ActionKind.Talk || action == ActionKind.General ? "Talk to " : "Open ") + label;

    public void Use(LuminarInteractor actor)
    {
        if (!Visible) return;
        if (action == ActionKind.Talk) { actor.Say(string.IsNullOrEmpty(speaker) ? label : speaker, lines); return; }
        if (action == ActionKind.Ride) { lift.Ride(actor, liftTop); return; }
        if (action == ActionKind.Find) { if (find != null) find.Look(actor); return; }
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
