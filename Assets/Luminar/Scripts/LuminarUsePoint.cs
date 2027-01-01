using UnityEngine;

public sealed class LuminarUsePoint : MonoBehaviour
{
    public enum ActionKind { Talk, Door, GuardianDoor, General, Ride, Find, Rest, Buy, Game, Enter, Sit, Lie, Mount, PickUp, Place, Take, Light, Open, Unlock, Kneel, Gate, Errand, Chore, Winch, Cart, Mirror, Forge }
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
    public string scene;                   // Enter: the scene beyond the door
    public string arriveAt;                // Enter: the object you stand at on arrival (empty: the scene's own start)
    public string afterFlag;               // Talk: once this story flag is set (e.g. chapel:0) ...
    public string insideSpot;              // Enter: once afterFlag is set, step in to this object (the cleansed chapel's nave)
    [TextArea] public string[] linesAfter; // ... they say these instead
    public Transform seat;                 // Sit / Lie: where (this object if empty); Lie: lengthwise along its longer side
    public float seatYaw = float.NaN;      // Lie: which way the bed runs (degrees); NaN: sit facing back the way he came
    public LuminarSeat seatKind; public float seatHalf = 0.55f;   // Sit / Lie: what sort of seat; half the bed's width (LuminarRest)
    public LuminarSteed steed;             // Mount: the horse
    public LuminarCarryable carry;         // PickUp: the thing to lift
    public LuminarSocket socket;           // Place / Take: the niche, pen or wagon
    public LuminarChest chest;             // Open
    public LuminarKeyDoor keyDoor;         // Unlock
    public LuminarTomb tomb;               // Kneel
    public LuminarToolGate gate;           // Gate: a cracked wall, a dark passage, a ring out of reach
    public LuminarWinch winch;             // Winch: one of a pair (the Deepcut's portcullis)
    public LuminarSunMirror mirror;         // Mirror: a mirror stand or the empty bracket (Dusthaven's cisterns)
    public LuminarMineCart cart;           // Cart: climb into an ore cart and ride its line
    public LuminarBrazier brazier;         // Light: a brazier (light it from a lit torch, or light the torch from it)
    public string errand;                  // Talk: this person gives an errand (a side quest id); Errand: what this spot is for
    public LuminarChore chore; public int part;   // Chore: which chore, which part of it
    public string setFlag;                 // Talk: once said, set this story flag (a test rack hands out tools this way)
    public bool underwater;                // Find: only reachable by diving down to it (the bottom of a pond, a river, a lake)
    public bool blessingRequired;          // Use on a separate exit / next-chapter door.
    public LuminarShop shop;                 // a keeper: speak, and the shop opens (LuminarShop)
    public LuminarInnGames games;            // an inn's patron: dice, draughts and Lumenfyre at his table (LuminarInnGames)
    public LuminarEldan eldan;               // Eldan the Sage: his trials, and changing companions (LuminarEldan)
    public LuminarFishing fishing;           // a bank to fish from (LuminarFishing)
    public LuminarBard bard;                 // an inn's bard: ask for a hymn (LuminarBard)
    public MonoBehaviour custom;             // anything else that answers a Talk (ILuminarTalk: the lists' herald...)
    public LuminarFlagTalk flagTalk;       // Talk: what they say depends on the story (the woodcutters, the hermit)
    public LuminarTide tide;               // Talk: a bell-post: ring the Tide Bell here and the tide turns
    public LuminarSteed recall;            // Talk: once said, this boat is rowed back round to her mooring
    public Transform warpTo;               // Enter: step through to this spot in the same scene (a cave mouth, the falls)
    public LuminarForgeStation forge;        // Forge: an anvil and its material stall
    bool opened;

    public bool Visible => isActiveAndEnabled && !opened
        && (action != ActionKind.General || (chapel != null && chapel.GeneralAvailable))
        && (action != ActionKind.Ride || (lift != null && !lift.Moving))
        && (!underwater || LuminarKnight.Diving)
        && (action != ActionKind.Mount || (steed != null && steed.Rider == null))
        && (action != ActionKind.PickUp || (carry != null && !carry.Held && !carry.Broken && !carry.Moving && !carry.Socketed))
        && (action != ActionKind.Place || (socket != null && socket.CanTake(Held)))
        && (action != ActionKind.Take || (socket != null && socket.CanGiveBack && Held == null))
        && (action != ActionKind.Open || (chest != null && !chest.Opened))
        && (action != ActionKind.Unlock || (keyDoor != null && !keyDoor.Open))
        && (action != ActionKind.Gate || (gate != null && !gate.Opened))
        && (action != ActionKind.Winch || (winch != null && !winch.On))
        && (action != ActionKind.Cart || (cart != null && !LuminarMineCart.Busy))
        && (action != ActionKind.Errand || !LuminarErrands.Found(errand))
        && (action != ActionKind.Chore || (chore != null && chore.PartOpen(part)))
        && (action != ActionKind.Light || (brazier != null && Held != null && Held.kind == "torch" && Held.lit != brazier.lit));
    static LuminarCarryable Held => LuminarKnight.Main != null ? LuminarKnight.Main.Carried : null;
    public bool HandsFull => action == ActionKind.Place || action == ActionKind.Light;   // what E does with something in his hands
    public string Prompt => action == ActionKind.Ride ? "Ride the lift " + (liftTop ? "down" : "up")
        : action == ActionKind.Find ? "Look at " + label
        : action == ActionKind.Forge ? "Use " + label
        : action == ActionKind.Rest ? "Rest at " + label
        : action == ActionKind.Buy ? $"Buy {label} ({price} gold)"
        : action == ActionKind.Game ? "Play " + label
        : action == ActionKind.Sit ? "Sit on " + label
        : action == ActionKind.Lie ? "Lie on " + label
        : action == ActionKind.Talk && tide != null ? (LuminarDungeon.HasTool("bell") ? "Ring the Tide Bell at " : "Look at ") + label
        : action == ActionKind.Mount ? (steed != null && steed.boat ? "Get into " : "Mount ") + label
        : action == ActionKind.PickUp ? "Pick up " + label
        : action == ActionKind.Open ? "Open " + label
        : action == ActionKind.Unlock ? "Unlock " + label + (keyDoor != null ? $" ({keyDoor.Wants})" : "")
        : action == ActionKind.Kneel ? "Kneel at " + label
        : action == ActionKind.Gate ? "Look at " + label
        : action == ActionKind.Winch ? "Turn " + label
        : action == ActionKind.Cart ? "Ride " + label
        : action == ActionKind.Mirror ? (mirror != null ? mirror.Prompt : "Turn " + label)
        : action == ActionKind.Chore ? (chore.kind == LuminarChore.Kind.Sweep ? "Sweep " : chore.kind == LuminarChore.Kind.Chop ? "Split "
            : chore.kind == LuminarChore.Kind.Weed ? "Pull " : chore.kind == LuminarChore.Kind.Hang ? "Hang " : "Gather ") + label + $" ({chore.owner})"
        : action == ActionKind.Errand ? (string.IsNullOrEmpty(verb) ? "Look at " : verb + " ") + label
        : action == ActionKind.Place ? $"Put the {(Held != null ? Held.itemName : "it")} {label}"
        : action == ActionKind.Take ? $"Take the {(socket != null && socket.Item != null ? socket.Item.itemName : "it")}"
        : action == ActionKind.Light ? (Held != null && Held.lit ? "Light " + label : "Light the torch at " + label)
        : action == ActionKind.Enter ? (blessingRequired ? "Return to " : "Enter ") + label
        : !string.IsNullOrEmpty(verb) ? verb + " " + label
        : (action == ActionKind.Talk || action == ActionKind.General ? "Talk to " : "Open ") + label;

    LuminarFolk Folk { get { var f = GetComponentInParent<LuminarFolk>(); if (f == null && transform.parent != null) f = transform.parent.GetComponentInChildren<LuminarFolk>(); return f; } }   // whoever it is that talks here

    public void Use(LuminarInteractor actor)
    {
        if (!Visible) return;
        if (action == ActionKind.Talk)
        {
            string who = string.IsNullOrEmpty(speaker) ? label : speaker;
            var folk = Folk; if (folk != null) { folk.Talk(5f); folk.Attend(actor); }   // they turn to him, and talk with their hands while they answer
            if (LuminarStory.TryTalk(who, actor)) return;   // the quest has something for them to say
            if (!string.IsNullOrEmpty(errand) && LuminarErrands.TryTalk(errand, actor)) return;   // their errand
            if (shop != null && !LuminarShop.IsOpen) { var sh = shop; actor.Say(who, sh.greet, () => sh.Open(actor)); return; }   // a shop, a smithy, an inn's counter
            if (games != null && !LuminarInnGames.IsOpen && !LuminarShop.IsOpen) { games.Open(actor); return; }   // a game at the inn's table
            if (eldan != null) { eldan.Talk(actor); return; }   // Eldan's trials and his glade's companions
            if (fishing != null) { fishing.Cast(actor); return; }   // sit on the bank and cast
            if (bard != null) { bard.Talk(actor); return; }   // a song
            if (custom is ILuminarTalk ct) { ct.Talk(actor); return; }
            if (tide != null) { tide.Ring(actor); return; }
            if (recall != null) recall.ReturnHome();
            if (flagTalk != null && flagTalk.TryTalk(who, actor)) return;   // it depends what has happened
            bool after = !string.IsNullOrEmpty(afterFlag) && LuminarStory.Flags.Contains(afterFlag) && linesAfter != null && linesAfter.Length > 0;
            actor.Say(who, after ? linesAfter : lines);
            if (!string.IsNullOrEmpty(setFlag)) LuminarStory.SetFlag(setFlag);
            return;
        }
        if (action == ActionKind.Enter)
        {
            if (warpTo != null)   // a way in or out within this scene: a cave mouth, the curtain of the falls
            {
                var walker = actor.GetComponent<LuminarKnight>();
                if (walker != null) LuminarGame.Place(walker, warpTo.position, warpTo.eulerAngles.y);
                if (lines != null && lines.Length > 0) LuminarJournal.Toast(lines[0]);
                return;
            }
            if (!string.IsNullOrEmpty(afterFlag) && LuminarStory.Flags.Contains(afterFlag))
            {
                // the chapel is free: walk straight in (the door swings open too, but this never leaves you outside)
                var spot = string.IsNullOrEmpty(insideSpot) ? null : GameObject.Find(insideSpot);
                var knight = actor.GetComponent<LuminarKnight>();
                if (spot != null && knight != null) { LuminarGame.Place(knight, spot.transform.position, spot.transform.eulerAngles.y); return; }
                if (linesAfter != null && linesAfter.Length > 0) { actor.Say(label, linesAfter); return; }
            }
            if (blessingRequired && (chapel == null || !chapel.Cleansed)) { actor.Say(label, new[] { "Receive the Lumin's blessing first." }); return; }
            if (string.IsNullOrEmpty(scene)) { actor.Say(label, lines); return; }   // a door that won't open (yet): just what it says
            if (!Application.CanStreamedLevelBeLoaded(scene))   // its scene isn't built (or added to the build) yet
            {
                var say = new System.Collections.Generic.List<string>(lines ?? new string[0]) { "(That part isn't built yet: run its menu once, so the way through has a scene to open.)" };
                actor.Say(label, say.ToArray()); return;
            }
            if (LuminarGame.Current != null) LuminarGame.Current.Travel(scene, arriveAt);
            else UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
            return;
        }
        if (action == ActionKind.Forge) { if (forge != null) forge.Open(actor); return; }
        if (action == ActionKind.Ride) { lift.Ride(actor, liftTop); return; }
        if (action == ActionKind.Sit || action == ActionKind.Lie)
        {
            var sitter = actor.GetComponent<LuminarKnight>();
            Transform at = seat != null ? seat : transform;
            if (sitter != null) sitter.SitOn(at.position, seatYaw, action == ActionKind.Lie, seatKind, seatHalf);
            return;
        }
        if (action == ActionKind.Chore) { chore.DoPart(part, actor); return; }
        if (action == ActionKind.Errand) { LuminarErrands.Find(errand, actor, lines); return; }
        if (action == ActionKind.Open) { chest.Open(actor); return; }
        if (action == ActionKind.Unlock) { keyDoor.TryUnlock(actor); return; }
        if (action == ActionKind.Kneel) { tomb.Kneel(actor); return; }
        if (action == ActionKind.Gate) { gate.Use(actor); return; }
        if (action == ActionKind.Winch) { winch.Turn(actor); return; }
        if (action == ActionKind.Cart) { cart.Ride(actor); return; }
        if (action == ActionKind.Mirror) { if (mirror != null) mirror.Use(actor); return; }
        if (action == ActionKind.Place) { var k = actor.GetComponent<LuminarKnight>(); if (k != null) socket.Put(k); return; }
        if (action == ActionKind.Take) { var k = actor.GetComponent<LuminarKnight>(); if (k != null) socket.Take(k); return; }
        if (action == ActionKind.Light)
        {
            var torch = Held;
            if (torch == null) return;
            if (torch.lit) brazier.SetLit(true); else torch.SetLit(true);
            return;
        }
        if (action == ActionKind.PickUp) { var lifter = actor.GetComponent<LuminarKnight>(); if (lifter != null) lifter.PickUp(carry); return; }
        if (action == ActionKind.Mount) { var rider = actor.GetComponent<LuminarKnight>(); if (rider != null && steed != null) rider.MountSteed(steed); return; }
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
            if (LuminarGame.Current != null) LuminarGame.Current.Save();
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
            if (!string.IsNullOrEmpty(setFlag)) LuminarStory.SetFlag(setFlag);
            if (LuminarGame.Current != null) { LuminarGame.Current.Rested(knight); LuminarGame.Current.Save(); }
            return;
        }
        if (action == ActionKind.General) { var lumin = Folk; if (lumin != null) lumin.Attend(actor); chapel.OpenTrial(actor); return; }
        if (blessingRequired && (chapel == null || !chapel.Cleansed))
        {
            actor.Say(label, new[] { "Receive the Lumin's blessing first." });
            return;
        }
        if (action == ActionKind.GuardianDoor && (chapel == null || !chapel.Begin(actor))) return;
        opened = true;
        if (barrier != null) barrier.SetActive(false);
    }
}

// something a use point hands its Talk to (the lists' herald and marshal, and whatever comes next)
public interface ILuminarTalk { void Talk(LuminarInteractor actor); }
