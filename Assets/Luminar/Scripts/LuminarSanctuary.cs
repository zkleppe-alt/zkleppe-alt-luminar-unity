using System;
using System.Collections;
using UnityEngine;

// A chapel once it's clean (the browser's sanctuary.js): the Lumin keeps it again, helmet and all; a priest teaches from the lectern; people are in the pews; and by the door stands an old page of the
// Scriptures in Greek, to be learned one day. The first Lumin he meets so gives him a Bible of his own. What each chapel's priest says and its page are in Resources/Story/sanctuaries.json
// (Tools/story/export_sanctuaries.py). Zak, Jan 1 2027.
public static class LuminarSanctuary
{
    [Serializable] public class Chapel { public string priest, greekRef, greek, english; public string[] teachings; }
    [Serializable] class All { public Chapel[] chapels; }
    static All all; public static Chapel Of(int i) { if (all == null) { var t = Resources.Load<TextAsset>("Story/sanctuaries"); all = t != null ? JsonUtility.FromJson<All>(t.text) : new All { chapels = new Chapel[0] }; } return all.chapels != null && i >= 0 && i < all.chapels.Length ? all.chapels[i] : null; }
}

// the Lumin in his own chapel again
public sealed class LuminarKeeper : MonoBehaviour, ILuminarTalk
{
    public string who = "Lumin Aiden"; public int chapel; [TextArea] public string[] lines;
    public void Talk(LuminarInteractor actor)
    {
        if (LuminarBible.Has)
        {
            int i = LuminarStrikes.Of(who); actor.Say(who, lines, i < 0 ? (System.Action)null : () =>   // and he'll still spar, on the threshing floor
            {
                bool known = LuminarStrikes.Known(i); string name = LuminarStrikes.All[i].name; actor.Ask(who, known ? new[] { "Will you spar with me?", "Show me " + name + " again", "God be with you" } : new[] { "Teach me to strike as you do", "God be with you" }, pick =>
                { if (pick == (known ? 2 : 1)) return; LuminarSpar.Begin(actor, who, i, transform.parent != null ? transform.parent : transform, !known || pick == 1, null); });
            });
            return;
        }
        string[] gift = chapel == 0 ? new[] {
            "“Knight! Come in, come in. It's yours as much as mine, now.”",
            "The voice is warm inside the helmet. From under the lectern comes a heavy book, bound in worn brown leather, and it's put into your hands.",
            "“There were two of these by the altar when I came here. One I let gather dust, because I thought I had it by heart. The other the old priest kept for the next soldier who asked. You never asked, but I think you're the one.”",
            "“It is the whole of it: the Law and the Prophets, the Psalms, the Gospels, the letters. Read it at every fire.”",
            "“‘Thy word have I hid in mine heart, that I might not sin against thee.’ Carry it, and it will carry you.”" }
            : new[] { "“You've come all this way without one?” A heavy book, bound in worn brown leather, is put into your hands.", "“It is the whole of it: the Law and the Prophets, the Psalms, the Gospels, the letters. Read it at every fire.”", "“‘Thy word is a lamp unto my feet, and a light unto my path.’ Carry it, and it will carry you.”" };
        actor.Say(who, gift, () =>
        {
            LuminarStory.SetFlag(LuminarBible.Flag); LuminarSounds.Play("levelUp", 0.7f); LuminarJournal.Toast("The Holy Bible is yours. Open it from the menu, on the page of your things.");
            LuminarJournal.Write("bible:gift", LuminarGame.Here == LuminarGame.World ? "The chapel" : "", $"{who} gave me a Bible, the whole of it, Genesis to Revelation. “Thy word have I hid in mine heart.” (Psalm 119:11)"); if (LuminarGame.Current != null) LuminarGame.Current.Save();
        });
    }
}

// the priest: another word each time he's asked
public sealed class LuminarPriest : MonoBehaviour, ILuminarTalk
{
    public string who; public int chapel; int next;
    public void Talk(LuminarInteractor actor) { var c = LuminarSanctuary.Of(chapel); if (c == null || c.teachings == null || c.teachings.Length == 0) { actor.Say(who, new[] { "Peace be to this house, and to you." }); return; } actor.Say(who, new[] { c.teachings[next++ % c.teachings.Length] }); }
}

// the page in Greek by the door. Lessons are to come; until he has had them (LuminarGreek.Lessons) he can only look at it
public static class LuminarGreek { public static int Lessons { get { int n = 0; foreach (var f in LuminarStory.Flags) if (f.StartsWith("greek:lesson:")) n++; return n; } } }
public sealed class LuminarGreekStand : MonoBehaviour, ILuminarTalk
{
    public int chapel; public string town = "Hearthvale"; public int need = 1;
    public void Talk(LuminarInteractor actor)
    {
        var c = LuminarSanctuary.Of(chapel); if (c == null) return; string title = "An old page, in Greek";
        if (LuminarGreek.Lessons >= need) { actor.Say(title, new[] { c.greek, $"“{c.english}”  ({c.greekRef})" }); return; }
        bool first = !LuminarStory.Flags.Contains("greek:seen:" + chapel);
        actor.Say(title, first ? new[] { c.greek, "You turn your head to one side, and then the other. It's the tongue the apostles wrote in, and you can't read a word of it.", $"Somebody has written small in the margin: {c.greekRef}. You could look that up, at least. And one day, perhaps, someone will teach you the letters." } : new[] { c.greek, $"{c.greekRef}, says the margin. You can't read the rest. Not yet." }, () =>
        {
            if (!first) return; LuminarStory.SetFlag("greek:seen:" + chapel); LuminarJournal.Write("greek:seen:" + chapel, town, $"On a stand by the door of {town}'s chapel there's an old page of the Scriptures in Greek, {c.greekRef}. I can't read it. I'd like to.");
        });
    }
}

// the chapel's step, the moment he's set down on it: out of the white, the bell ringing over him, and the doors open
public sealed class LuminarChapelStep : MonoBehaviour
{
    public int chapel; public string town = "Hearthvale", lumin = "Lumin Aiden"; public Transform door; public float high = 12f;
    IEnumerator Start()
    {
        if (LuminarChapelEncounter.Fresh != chapel) yield break; LuminarChapelEncounter.Fresh = -1; LuminarKnight k = null; for (float w = 0f; w < 6f && (k = LuminarKnight.Main) == null; w += Time.deltaTime) yield return null; if (k == null || door == null) yield break; yield return null; yield return null;
        Vector3 at = door.position, o = door.forward; o.y = 0f; o.Normalize(); Vector3 side = Vector3.Cross(Vector3.up, o); float yaw = Quaternion.LookRotation(-o).eulerAngles.y; int rung = 0; bool still = chapel == 0; /* Hearthvale's is for him to ring: the story asks it of him */ LuminarGame.Place(k, k.transform.position, yaw); if (k.Steed == null) k.Work(LuminarKnight.Chores.Kneel, 0.2f, at, null);   // (still on his knees, as he was; he gets up as the view comes back to him)
        LuminarWatch.Film(6.4f, (float t, out Vector3 eye, out Vector3 look, out bool cut) =>
        {
            cut = false; LuminarWatch.White = 1f - Mathf.Clamp01((t - 0.2f) / 1.6f); float u = Mathf.Clamp01(t / 6.4f); u = u * u * (3f - 2f * u); look = at + Vector3.up * Mathf.Lerp(high * 0.82f, 1.9f, u); eye = at + o * Mathf.Lerp(15f, 8.5f, u) + side * Mathf.Lerp(5f, 2.6f, u) + Vector3.up * Mathf.Lerp(2.0f, 2.3f, u);
            var land = Terrain.activeTerrain; if (land != null) eye.y = Mathf.Max(eye.y, land.SampleHeight(eye) + land.GetPosition().y + 0.6f);
            if (!still && t > 0.5f + rung * 1.7f && rung < 4) { rung++; LuminarHuntSound.Play("churchbell", 0.8f); }
        }, () => { LuminarWatch.White = 0f; LuminarJournal.Toast(still ? $"The chapel doors stand open. {lumin} is inside. And the bell rope hangs in the porch, for anyone to pull." : $"The bell of {town} is ringing, and the chapel doors stand open. {lumin} is inside."); });
    }
}
