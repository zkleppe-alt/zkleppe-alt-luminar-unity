using System.Collections.Generic;
using UnityEngine;

// One thing in each Hearthvale home worth a look (browser V379): the first look gives its reward
// (25 XP, and a healing draught or 20 gold for some) and writes a journal entry; after that it's just a look.
public sealed class LuminarFind : MonoBehaviour
{
    public string id;                // e.g. "hv:saw"
    public string who;               // what it is: "A whittled dove"
    [TextArea] public string[] lines;
    [TextArea] public string journal;
    public string give;              // "", "potion" or "gold"
    [Min(1)] public int many = 1;    // how many draughts
    public GameObject[] taken;       // gone once he has had it
    [TextArea] public string[] after; // what he sees from then on (empty: the first line again)
    public string place = "Hearthvale";

    void OnEnable() { LuminarGame.Applied += Clear; Clear(); }
    void OnDisable() => LuminarGame.Applied -= Clear;
    void Clear() { if (taken != null) foreach (var g in taken) if (g != null) g.SetActive(!LuminarJournal.Found(id)); }

    public void Look(LuminarInteractor actor)
    {
        if (LuminarJournal.Found(id)) { actor.Say(who, after != null && after.Length > 0 ? after : new[] { lines[0] }); return; }
        actor.Say(who, lines, () =>
        {
            LuminarJournal.Write(id, place, journal);
            var knight = actor.GetComponent<LuminarKnight>();
            if (knight != null)
            {
                LuminarProgress.GainXp(knight, 25);
                if (give == "potion") knight.potions += Mathf.Max(1, many);
                if (give == "gold") LuminarProgress.AddGold(knight, 20);
            }
            Clear();
            LuminarJournal.Toast($"Written in your journal.  +25 XP{(give == "potion" ? many > 1 ? $"  +{many} healing draughts" : "  +1 healing draught" : give == "gold" ? "  +20 gold" : "")}");
        });
    }
}

// The knight's journal (browser JOURNAL): for now it lives for the session; the story data and saving step will keep it.
public static class LuminarJournal
{
    [System.Serializable] public struct Entry { public string id, place, text; }
    static readonly List<Entry> entries = new List<Entry>();
    static readonly HashSet<string> found = new HashSet<string>();
    public static IReadOnlyList<Entry> Entries => entries;
    public static event System.Action Written;   // LuminarGame saves
    public static void Restore(List<Entry> saved)
    {
        entries.Clear(); found.Clear();
        if (saved == null) return;
        foreach (var e in saved) { entries.Add(e); if (!string.IsNullOrEmpty(e.id)) found.Add(e.id); }
    }
    public static string ToastText { get; private set; }
    public static float ToastUntil { get; private set; }

    public static bool Found(string id) => found.Contains(id);
    public static void Write(string id, string place, string text)
    {
        if (!found.Add(id)) return;
        entries.Add(new Entry { id = id, place = place, text = text });
        Written?.Invoke();
        Debug.Log($"Journal ({place}): {text}");
    }
    public static void Toast(string text, float seconds = 4f) { ToastText = text; ToastUntil = Time.time + seconds; }
}
