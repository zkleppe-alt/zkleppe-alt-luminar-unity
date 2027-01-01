using UnityEngine;

// The Master-at-Arms of Ironhold's training ground: lends a bow and shafts to a knight who has none, and says how the marks and the straw men are used.
public sealed class LuminarArmsMaster : MonoBehaviour, ILuminarTalk
{
    public string who = "Dathan, Master-at-Arms"; [TextArea] public string[] lines;
    public void Talk(LuminarInteractor actor)
    {
        bool met = LuminarStory.Flags.Contains("arms:met"); LuminarStory.SetFlag("arms:met"); var opts = new[] { "I'd like to shoot", "The straw men", "Farewell" };
        actor.Say(who, met || lines == null || lines.Length == 0 ? new[] { "Back again? Good. The sand's always open." } : lines, () => actor.Ask(who, opts, i =>
        {
            if (i == 0)
            {
                bool lent = false; if (LuminarGear.Count("arrow") < 12) LuminarGear.Add("arrow", 12 - LuminarGear.Count("arrow")); if (!LuminarHunt.HasBow) { LuminarGear.Give("huntbow"); LuminarProgress.Recalc(actor.GetComponent<LuminarKnight>()); lent = true; } if (LuminarGame.Current != null) LuminarGame.Current.Save(); int best = LuminarButt.Best;
                actor.Say(who, new[] { lent ? "No bow? Take one of ours, and a dozen shafts. Keep it; we've more bows than men." : "Your quiver's filled, on the garrison.", "Ten for the gold, seven for the red, five for the blue, three for the white. Five shafts to a score, from the near line or the far one.", best > 0 ? $"Your best is {best}. {(best >= 45 ? "I'd not stand under that wall with you on top of it." : best >= 35 ? "That's a wall-guard's score." : "Thirty-five is a wall-guard's score.")}" : "Thirty-five is a wall-guard's score. There's a purse for it, the first time." });
            }
            else if (i == 1) actor.Say(who, new[] { "Hit them as hard as you like, they've no families. The number tells you what the blow was worth.", "Try the light blow, then the held one, and see which you'd rather be under. And leave the third man to the squire. He's counting." });
        }));
    }
}
