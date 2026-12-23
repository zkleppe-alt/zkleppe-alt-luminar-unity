using UnityEngine;

public sealed class LuminarUsePoint : MonoBehaviour
{
    public enum ActionKind { Talk, Door, GuardianDoor, General, Ride, Find, Rest, Buy, Game }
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
    public int price;                      // Buy: gold
    public string give = "potion";        // Buy: what you get (a healing food counts as a potion)
    public LuminarFairGame game;           // Game: the fair game
    public bool blessingRequired;          // Use on a separate exit / next-chapter door.
    bool opened;

    public bool Visible => isActiveAndEnabled && !opened
        && (action != ActionKind.General || (chapel != null && chapel.GeneralAvailable))
        && (action != ActionKind.Ride || (lift != null && !lift.Moving));
    public string Prompt => action == ActionKind.Ride ? "Ride the lift " + (liftTop ? "down" : "up")
        : action == ActionKind.Find ? "Look at " + label
        : action == ActionKind.Rest ? "Rest at " + label
        : action == ActionKind.Buy ? $"Buy {label} ({price} gold)"
        : action == ActionKind.Game ? "Play " + label
        : !string.IsNullOrEmpty(verb) ? verb + " " + label
        : (action == ActionKind.Talk || action == ActionKind.General ? "Talk to " : "Open ") + label;

    public void Use(LuminarInteractor actor)
    {
        if (!Visible) return;
        if (action == ActionKind.Talk) { actor.Say(string.IsNullOrEmpty(speaker) ? label : speaker, lines); return; }
        if (action == ActionKind.Ride) { lift.Ride(actor, liftTop); return; }
        if (action == ActionKind.Find) { if (find != null) find.Look(actor); return; }
        if (action == ActionKind.Game) { if (game != null) game.Play(actor); return; }
        if (action == ActionKind.Buy)
        {
            var buyer = actor.GetComponent<LuminarKnight>();
            if (buyer == null) return;
            if (buyer.gold < price) { actor.Say(speaker ?? label, new[] { $"That’s {price} gold, and you’ve {buyer.gold}. Come back when your purse is heavier — or have a taste anyway, go on." }); return; }
            buyer.gold -= price;
            if (give == "potion") buyer.potions++;
            actor.Say(speaker ?? label, lines != null && lines.Length > 0 ? lines : new[] { "There you are. Mind it’s still warm." });
            LuminarJournal.Toast($"Bought {label}.  −{price} gold");
            return;
        }
        if (action == ActionKind.Rest)
        {
            // a night's sleep: health restored, and if it's dark, the morning
            var knight = actor.GetComponent<LuminarKnight>();
            if (knight != null && knight.Health != null) knight.Health.RestoreFull();
            var clock = LuminarVillageClock.Main;
            bool night = clock != null && clock.Night;
            if (night) clock.SkipToMorning();
            actor.Say(label, lines != null && lines.Length > 0 ? lines : new[] { night ? "You sleep through the night and wake to the river and the bread from Martha's." : "You rest a while by the window over the river." });
            LuminarJournal.Toast("Rested: health restored.");
            return;
        }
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
