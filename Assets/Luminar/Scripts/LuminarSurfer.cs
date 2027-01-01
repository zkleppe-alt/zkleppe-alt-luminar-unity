using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using S = LuminarSurfRules;

// The surfer at each break: Zeb on Saltmere's Long Pier, and one on each other break's beach. He sends you out to the
// SurfBreaks scene for his break, and you come back to him.
public sealed class LuminarSurfer : MonoBehaviour, ILuminarTalk
{
    public string who = "Surfer Zeb", scene = "SurfBreaks", arriveAt = "The Surf (arrival)", spot = "saltmere";
    public string[] intro; [System.NonSerialized] public System.Action leaving;   // leaving: what whoever sent him wants done first (the ship: LuminarShip.Surf)
    public void Talk(LuminarInteractor actor)
    {
        var sp = LuminarSurfRules.SpotFor(spot);
        int best = 0; string pre = "surf:best:" + spot + ":";
        foreach (var f in LuminarStory.Flags) if (f.StartsWith(pre) && int.TryParse(f.Substring(pre.Length), out int b) && b > best) best = b;
        bool won = LuminarStory.Flags.Contains("surf:champ:" + spot);
        string[] say = won ? new[] { $"The champion of {sp.name}! Your name's on the board in the shack. Out for a free surf, or will you defend it?" }
            : best > 0 ? new[] { $"Your best session here's {best} grace. The sets are still rolling. Out again? Or try the contest: three heats, four of us out there, the judges on the beach." }
            : intro != null && intro.Length > 0 ? intro
            : new[] { $"{sp.name}: {sp.feel}.", "Sit out there and let the sea do the work. When a swell's yours you'll feel it: go once, and it'll lift you up on your feet.",
                      "No hurry. Miss one and there's another behind it. Let your hands hang and the board finds its own line. But mix your turns, the old men on the beach hate the same move twice.",
                      "When you're ready there's the contest: three heats, four surfers in each, five judges on the beach. Your best two waves count." };
        int reached = 0; for (int r = 1; r <= 2; r++) if (LuminarStory.Flags.Contains("surf:round:" + spot + ":" + r)) reached = r;
        bool champ = LuminarStory.Flags.Contains("surf:champ:" + spot);
        string contest = champ ? "Ride the Final again" : "The contest: " + LuminarSurfRules.RoundName(reached);
        actor.Say(who, say, () =>
            actor.Ask($"{sp.name}. Ready?", new[] { "Paddle out", "Choose a board", "Your prizes", "Not now" }, first =>
            {
            if (first == 1) { LuminarBoardShack.Open(actor); return; }
            if (first == 2) { LuminarPrizeRoom.Open(actor); return; }
            if (first != 0) return;
            actor.Ask($"Paddle out at {sp.name}?", new[] { "Just surf", "A scored session", contest, "Not now" }, pick =>
            {
                if (pick == 3) return;
                LuminarSurf.NextSpot = spot; LuminarSurf.NextHeat = pick == 2 ? (champ ? 2 : reached) : pick == 1 ? -1 : -2; leaving?.Invoke();
                if (LuminarGame.Current != null) LuminarGame.Current.Travel(scene, arriveAt); else UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
            });
            }));
    }
}
