using UnityEngine;

// A general's puppet book, open on the table in the hidden library: read it and the brothers' paper puppets act out how he fell (LuminarIntro turns the pages; Tools/story/books draws them).
// The book keeps up with the story: until he's freed it ends with him waiting, and afterwards the brothers have set down the page where a knight came.
public sealed class LuminarPuppetBook : MonoBehaviour, ILuminarTalk
{
    public string book = "aiden", freedFlag = "chapel:0";
    public int[] before = { 1, 2, 3, 4, 5, 6, 7, 8, 10 }, after = { 1, 2, 3, 4, 5, 6, 7, 9, 10 };

    public void Talk(LuminarInteractor actor)
    {
        bool freed = LuminarStory.Flags.Contains(freedFlag); LuminarHuntSound.Play("wood", 0.35f);
        LuminarIntro.Read(book, freed ? after : before, () => LuminarStory.SetFlag("book:" + book));
    }
}
