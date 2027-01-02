using System;
using UnityEngine;

// A chore in the village, done for someone: sweep the inn, split wood, pull weeds, gather eggs, hang the washing, carry
// water to the goats. Each part is done with E (the knight works at it a moment); a carrying chore is done when its
// sockets are filled. When it's all done the owner thanks you and pays a little. Chores come round again each new day
// (LuminarVillageClock.day); the save remembers which were done today.
public sealed class LuminarChore : MonoBehaviour
{
    public enum Kind { Sweep, Chop, Weed, Gather, Hang, Carry }
    [Serializable] public class Part { public Transform spot; public GameObject[] hideWhenDone, showWhenDone; }
    public string id;
    public string title = "sweep the inn";
    public string owner = "Bess";
    public string village = "Hearthvale";
    public Kind kind;
    public Part[] parts = new Part[0];
    public LuminarSocket[] sockets = new LuminarSocket[0];       // a carrying chore: done when these are all right
    public LuminarCarryable[] returnHome = new LuminarCarryable[0];   // put back each new day (the bucket to the well)
    public int gold = 5, xp = 12;
    public string thanks = "Bless you, knight.";
    public float workSeconds = 1.4f;

    bool[] done;
    int dayNow = int.MinValue;
    public bool DoneToday { get; private set; }

    static int Day => LuminarVillageClock.Main != null ? LuminarVillageClock.Main.day : 0;
    string Flag(int day) => $"chore:{id}:{day}";

    void Start() { done = new bool[parts.Length]; NewDay(); }

    float tellAt = -1f;
    void Update()
    {
        // what they know of the crypts, once the coins have been counted out and he's on his feet again
        if (tellAt > 0f && Time.time > tellAt) { var k = LuminarKnight.Main; if (k == null || k.interactions == null || LuminarClues.Of(id) == null || LuminarClues.Known(LuminarClues.Of(id))) tellAt = -1f; else if (!k.interactions.ControlsLocked && !LuminarMenu.IsOpen && k.Health.Alive && LuminarClues.Tell(id, k.interactions)) tellAt = -1f; }
        if (Day != dayNow) NewDay();
        if (!DoneToday && sockets.Length > 0)
        {
            foreach (var s in sockets) if (s == null || !s.On) return;
            Complete(LuminarKnight.Main);
        }
    }

    void NewDay()
    {
        dayNow = Day;
        DoneToday = LuminarStory.Flags.Contains(Flag(dayNow));
        for (int i = 0; i < parts.Length; i++) { done[i] = DoneToday; Apply(i); }
        if (!DoneToday)
        {
            foreach (var s in sockets) if (s != null) s.Release();
            foreach (var c in returnHome) if (c != null && !c.Held) c.ReturnHome();
        }
    }

    public bool PartOpen(int i) => !DoneToday && done != null && i < done.Length && !done[i];

    public void DoPart(int i, LuminarInteractor actor)
    {
        var knight = actor.GetComponent<LuminarKnight>();
        if (knight == null || !PartOpen(i)) return;
        var how = kind == Kind.Sweep ? LuminarKnight.Chores.Sweep : kind == Kind.Chop ? LuminarKnight.Chores.Chop
                : kind == Kind.Hang ? LuminarKnight.Chores.Reach : LuminarKnight.Chores.Kneel;
        Vector3 at = parts[i].spot != null ? parts[i].spot.position : transform.position;
        knight.Work(how, workSeconds, at, () =>
        {
            done[i] = true; Apply(i);
            foreach (bool d in done) if (!d) return;
            Complete(knight);
        });
    }

    void Apply(int i)
    {
        var p = parts[i];
        if (p.hideWhenDone != null) foreach (var g in p.hideWhenDone) if (g != null) g.SetActive(!done[i]);
        if (p.showWhenDone != null) foreach (var g in p.showWhenDone) if (g != null) g.SetActive(done[i]);
    }

    void Complete(LuminarKnight knight)
    {
        if (DoneToday) return;
        DoneToday = true;
        LuminarStory.SetFlag(Flag(dayNow));
        if (knight != null) { LuminarProgress.AddGold(knight, gold); LuminarProgress.GainXp(knight, xp); LuminarFx.Pop(knight.gameObject, $"+{gold} gold", LuminarFx.Gold, false); }
        LuminarJournal.Toast($"{owner}: “{thanks}”  +{gold} gold  +{xp} XP");
        tellAt = Time.time + 1.1f;
        LuminarJournal.Write("chore:" + id, village, $"I helped {owner}: {title}. A knight serves.");
    }
}
