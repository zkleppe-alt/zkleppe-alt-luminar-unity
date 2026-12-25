using System.Collections.Generic;
using UnityEngine;
using R = LuminarHuntRules;

// Hunter Esau at Thornwood's fire-ring: he lends a bow to a knight who has none, sets the six marks, gives a yew longbow for
// three of them and a purse for all six, and buys hides. What he had to say before is still the first thing he says.
public sealed class LuminarHuntMaster : MonoBehaviour, ILuminarTalk
{
    public string who = "Hunter Esau"; [TextArea] public string[] lines, after; public string afterFlag;
    public void Talk(LuminarInteractor actor)
    {
        var k = actor.GetComponent<LuminarKnight>(); int n = LuminarHunt.Marks(); var F = LuminarStory.Flags;
        if (n >= R.Marks.Length && !F.Contains("hunt:done")) { LuminarStory.SetFlag("hunt:done"); LuminarProgress.AddGold(k, 300); LuminarProgress.GainXp(k, 150); actor.Say(who, new[] { "You saw him, then. The White Hart. And left your bow be.", "Forty years I've walked these woods and I've seen him twice. That's not a mark you earn with a bow.", "All six. There's a purse here the lodge keeps for it, 300 gold. Hunter of Thornwood, that's what you are now." }); Save(); return; }
        if (n >= 3 && !F.Contains("hunt:yew")) { LuminarStory.SetFlag("hunt:yew"); Lend(k); actor.Say(who, new[] { "Three marks! I've a thing put by for this.", "Yew. My father's. It throws a shaft faster than that old thing I lent you, so you'll need less lead on a running deer.", "Look after it. It looked after us." }); Save(); return; }
        var opts = new List<string> { "Teach me to hunt", "What are the marks?" }; int hides = LuminarGear.Count("hide"); if (hides > 0) opts.Add($"Sell {hides} hide{(hides > 1 ? "s" : "")} ({hides * 12} gold)"); opts.Add("Farewell");
        var first = after != null && after.Length > 0 && !string.IsNullOrEmpty(afterFlag) && F.Contains(afterFlag) ? after : lines; bool met = F.Contains("hunt:met"); LuminarStory.SetFlag("hunt:met");
        actor.Say(who, met || first == null || first.Length == 0 ? new[] { "Walk quiet, knight. What'll it be?" } : first, () => actor.Ask(who, opts.ToArray(), i =>
        {
            string o = opts[i];
            if (o.StartsWith("Teach")) { bool gave = Lend(k); actor.Say(who, new[] { gave ? "You've no bow? Take this one, and a dozen shafts. Bring it back when you've a better." : "You've a bow. Good. Then it's only the walking you need.", "They see, they hear, and they smell. Creep, and keep a tree between you. If a head comes up, stop. Don't breathe. It'll settle.", "Watch the wind. If it blows from you to them, go round. Then draw, wait for the string to still, and put it just behind the shoulder.", "If you don't hit clean it'll run a little way and lie down. Follow the tracks and finish what you began. And give thanks, mind. Always give thanks." }); Save(); }
            else if (o.StartsWith("What")) { var l = new List<string>(); string s = ""; int c = 0; foreach (var (id, text) in R.Marks) { s += (F.Contains("hunt:" + id) ? "Done: " : "Still to do: ") + char.ToLower(text[0]) + text.Substring(1) + ". "; if (++c % 2 == 0) { l.Add(s); s = ""; } } l.Add($"That's {n} of {R.Marks.Length}. There's a better bow in it at three."); actor.Say(who, l.ToArray()); }
            else if (o.StartsWith("Sell")) { LuminarGear.Add("hide", -hides); int got = LuminarProgress.AddGold(k, hides * 12); actor.Say(who, new[] { $"Good hides, cleanly taken. {got} gold." }); Save(); }
        }));
    }
    static bool Lend(LuminarKnight k) { if (LuminarGear.Count("arrow") < 12) LuminarGear.Add("arrow", 12 - LuminarGear.Count("arrow")); if (LuminarGear.Owns("huntbow") || LuminarGear.Owns("bow_samuel")) return false; LuminarGear.Give("huntbow"); LuminarProgress.Recalc(k); return true; }
    static void Save() { if (LuminarGame.Current != null) LuminarGame.Current.Save(); }
}
