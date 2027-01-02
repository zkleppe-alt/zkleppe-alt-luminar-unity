using System.Collections;
using UnityEngine;

// The general's tomb (Aiden's under Hearthvale, Miriam's in the Deepcut): kneel, and the general appears, tells what happened, asks his question, and gives his relic.
public sealed class LuminarTomb : MonoBehaviour
{
    public string dungeon = "cata0";
    public string general = "Lumin Aiden";
    public string tool = "staff";
    public string place = "Hearthvale's catacombs";   // for the journal
    public string cleanFlag = "chapel:0";           // once this chapel is free, the tomb is only a tomb
    public GameObject ghost;
    public GameObject relicInDust;            // the crook lying where he was laid (gone once taken)
    [TextArea] public string[] open, vision, again, clean, wrong, give;
    public string question;
    public string[] answers;
    public int right;
    public string journal;
    public string toast = "The Shepherd's Staff is yours. Sprint and jump to vault the chasms.";

    void OnEnable() { LuminarGame.Applied += Refresh; Refresh(); }
    void OnDisable() => LuminarGame.Applied -= Refresh;
    void Refresh() { if (ghost != null) ghost.SetActive(false); if (relicInDust != null) relicInDust.SetActive(!LuminarDungeon.HasTool(tool)); }

    // the threshing floor (LuminarSpar): he teaches the knight a strike, and they spar. At the first meeting, before the question; and again whenever he comes back to kneel here
    Transform Light => ghost != null ? ghost.transform : transform; int Strike => LuminarStrikes.Of(general);
    void Train(LuminarInteractor actor, System.Action then)
    {
        int i = Strike; if (i < 0) { then(); return; } bool known = LuminarStrikes.Known(i); var s = LuminarStrikes.All[i];
        actor.Ask(general + "\n" + (known ? "Again, knight?" : "“Stand up a moment. Let me see how you hold that sword.”"), known ? new[] { "Spar with me", "Show me " + s.name + " again", "Not now" } : new[] { "Stand up, and show " + (Her ? "her" : "him"), "“Not yet. Tell me why you've come.”" }, pick =>
        {
            if (pick == (known ? 2 : 1)) { then(); return; } LuminarSpar.Begin(actor, general, i, Light, !known || pick == 1, then);
        });
    }
    bool Her => general.Contains("Miriam") || general.Contains("Deborah") || general.Contains("Lydia") || general.Contains("Ruth");

    public void Kneel(LuminarInteractor actor)
    {
        if (LuminarStory.Flags.Contains(cleanFlag)) { actor.Say("The tomb", clean, () => LuminarLetters.Read(actor, dungeon, general)); return; }
        if (LuminarDungeon.HasTool(tool)) { if (ghost != null) ghost.SetActive(true); actor.Say(general, again, () => Train(actor, () => { if (ghost != null) StartCoroutine(Fade()); LuminarLetters.Read(actor, dungeon, general); })); return; }
        actor.Say("The tomb", open, () =>
        {
            if (ghost != null) ghost.SetActive(true);
            actor.Say(general, vision, () => Train(actor, () => Ask(actor)));
        });
    }

    void Ask(LuminarInteractor actor)
    {
        actor.Ask(general + "\n" + question, answers, pick =>
        {
            if (pick == right) actor.Say(general, give, () => { Grant(); LuminarLetters.Read(actor, dungeon, general); });
            else actor.Say(general, wrong, () => Ask(actor));
        });
    }

    void Grant()
    {
        LuminarStory.SetFlag("tool:" + tool);
        LuminarJournal.Write(dungeon + ":" + tool, place, journal);
        LuminarJournal.Toast(toast);
        if (relicInDust != null) relicInDust.SetActive(false);
        StartCoroutine(Fade());
    }

    IEnumerator Fade()
    {
        yield return new WaitForSeconds(2f);
        if (ghost != null) ghost.SetActive(false);
    }
}
