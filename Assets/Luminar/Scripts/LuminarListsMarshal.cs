using UnityEngine;

// Dame Elspeth, the Marshal of the Lists, at Stormgate's Training Yard: she sends you out to the tiltyard (StormgateLists,
// the joust). The way back from the lists brings you here (the marker beside her, "The Lists Gate (Stormgate)").
public sealed class LuminarListsMarshal : MonoBehaviour, ILuminarTalk
{
    public string who = "Dame Elspeth";
    public string scene = "StormgateLists", arriveAt = "The Lists (arrival)";

    public void Talk(LuminarInteractor actor)
    {
        bool champ = LuminarStory.Flags.Contains("joust:champion");
        var lines = champ ? new[] { "The Champion of the Lists! The heralds won't stop singing about you, you know. Another tilt?" }
                          : new[] { "The lists are open, knight, and the crowd is restless. Three passes down the tilt: points for every blow on the shield, more on the boss.",
                                    "Try the quintain first, if you've never held a lance at a gallop. There's no shame in it." };
        actor.Say(who, lines, () =>
            actor.Ask("Ride out to the lists?", new[] { "To the lists!", "Not now" }, pick =>
            {
                if (pick != 0) return;
                if (LuminarGame.Current != null) LuminarGame.Current.Travel(scene, arriveAt);
                else UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
            }));
    }
}
