using System;
using UnityEngine;

// What someone says depends on what has happened (the Forest of Disillusionment's woodcutters: ask about the axe, thank you
// for it, pay you for the rockfall). Stages are tried top to bottom; the first whose flags all hold is said. A flag
// written "!x" must NOT be set. When the talk ends the stage's reward is given and its flag set (once: give each paying
// stage a "!" of its own flag).
[Serializable]
public class LuminarTalkStage
{
    public string[] need;
    [TextArea] public string[] lines;
    public string set;          // story flag set once said
    public int gold, potions;   // the reward, given as the talk ends
    public int cost;            // gold it takes (a thing bought): short of it, they say so and nothing happens
    public string toast;
    [TextArea] public string journal;
}

public sealed class LuminarFlagTalk : MonoBehaviour
{
    public LuminarTalkStage[] stages;
    public string place = "Forest of Disillusionment";

    public static bool Met(string[] need)
    {
        if (need == null) return true;
        foreach (string n in need)
        {
            if (string.IsNullOrEmpty(n)) continue;
            bool not = n[0] == '!';
            if (LuminarStory.Flags.Contains(not ? n.Substring(1) : n) == not) return false;
        }
        return true;
    }

    public bool TryTalk(string who, LuminarInteractor actor)
    {
        if (stages == null) return false;
        foreach (var s in stages)
        {
            if (!Met(s.need) || s.lines == null || s.lines.Length == 0) continue;
            var stage = s;
            var buyer = actor != null ? actor.GetComponent<LuminarKnight>() : null;
            if (s.cost > 0 && buyer != null && buyer.gold < s.cost)
            { actor.Say(who, new[] { $"That's {s.cost} gold, and you've {buyer.gold}. Come back when your purse is heavier." }); return true; }
            actor.Say(who, s.lines, () => Reward(stage, actor));
            return true;
        }
        return false;
    }

    void Reward(LuminarTalkStage s, LuminarInteractor actor)
    {
        if (!string.IsNullOrEmpty(s.set)) LuminarStory.SetFlag(s.set);
        var knight = actor != null ? actor.GetComponent<LuminarKnight>() : null;
        if (knight != null && s.cost > 0) knight.gold = Mathf.Max(0, knight.gold - s.cost);
        if (knight != null && s.gold > 0) LuminarProgress.AddGold(knight, s.gold);
        if (knight != null && s.potions > 0) knight.potions += s.potions;
        if (!string.IsNullOrEmpty(s.toast)) LuminarJournal.Toast(s.toast);
        if (!string.IsNullOrEmpty(s.journal)) LuminarJournal.Write("talk:" + (s.set ?? s.journal.GetHashCode().ToString()), place, s.journal);
        if ((s.gold > 0 || s.potions > 0 || s.cost > 0 || !string.IsNullOrEmpty(s.set)) && LuminarGame.Current != null) LuminarGame.Current.Save();
    }
}
