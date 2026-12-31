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

    public void Kneel(LuminarInteractor actor)
    {
        if (LuminarStory.Flags.Contains(cleanFlag)) { actor.Say("The tomb", clean, () => LuminarLetters.Read(actor, dungeon, general)); return; }
        if (LuminarDungeon.HasTool(tool)) { actor.Say(general, again, () => LuminarLetters.Read(actor, dungeon, general)); return; }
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
