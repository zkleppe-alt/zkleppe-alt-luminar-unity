using System.Collections;
using UnityEngine;

// The general's tomb: kneel, and his ghost appears, tells what happened, asks his question, and gives his relic.
public sealed class LuminarTomb : MonoBehaviour
{
    public string dungeon = "cata0";
    public string general = "General Aiden";
    public string tool = "staff";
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

    public void Kneel(LuminarInteractor actor)
    {
        if (LuminarStory.Flags.Contains("chapel:0")) { actor.Say("The tomb", clean); return; }
        if (LuminarDungeon.HasTool(tool)) { actor.Say(general, again); return; }
        actor.Say("The tomb", open, () =>
        {
            if (ghost != null) ghost.SetActive(true);
            actor.Say(general, vision, () => Ask(actor));
        });
    }

    void Ask(LuminarInteractor actor)
    {
        actor.Ask(general + "\n" + question, answers, pick =>
        {
            if (pick == right) actor.Say(general, give, Grant);
            else actor.Say(general, wrong, () => Ask(actor));
        });
    }

    void Grant()
    {
        LuminarStory.SetFlag("tool:" + tool);
        LuminarJournal.Write(dungeon + ":" + tool, "Hearthvale's catacombs", journal);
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
