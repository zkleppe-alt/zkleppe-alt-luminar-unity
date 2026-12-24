using System;
using System.Collections.Generic;
using UnityEngine;

// The story as data (Resources/Story/story.json, written by Tools/story/export_story.py from the browser game),
// and where the knight is in it: chapels cleansed (the browser's stage c0..c10), flags, and the quests.
// Saved and loaded by LuminarGame.
public static class LuminarStory
{
    [Serializable] public class Data { public string[] stages; public Chapel[] chapels; public SideQuest[] sideQuests; public Quest[] quests; }
    [Serializable] public class Chapel { public int index, guardianHp, level, trialRight; public string town, general, guardian, doctrine, division, falseClaim, trialQuestion, trialExplain, fall, reward; public string[] trialAnswers; public Verse[] verses; public Book[] books; }
    [Serializable] public class Verse { public string reference, text; public bool right; }
    [Serializable] public class Book { public string title; public string[] lines; }
    [Serializable] public class SideQuest { public string town, id, kind, giver, journal, verse; public int level; public string[] ask, wait, found, done; }
    [Serializable] public class Quest { public string id, title, start, journal, next; public int chapter, xp, gold; public Step[] steps; }
    [Serializable] public class Step { public string kind, who, text, skipIf; public int chapel; public string[] lines; }
    [Serializable] public class QuestState { public string id; public int step; public bool done; }

    static Data data;
    public static Data Story { get { if (data == null) Load(); return data; } }

    public static int Chapels;                       // how many chapels are cleansed
    public static readonly HashSet<string> Flags = new HashSet<string>();
    public static readonly List<QuestState> Quests = new List<QuestState>();
    public static event Action Changed;              // LuminarGame saves when the story moves on

    public static string Stage => "c" + Mathf.Min(10, Chapels);

    static void Load()
    {
        var text = Resources.Load<TextAsset>("Story/story");
        data = text != null ? JsonUtility.FromJson<Data>(text.text) : new Data { quests = new Quest[0], chapels = new Chapel[0] };
    }

    public static Quest Def(string id) { foreach (var q in Story.quests) if (q.id == id) return q; return null; }
    public static Chapel ChapelData(int i) { foreach (var c in Story.chapels) if (c.index == i) return c; return null; }

    // The quest shown on the HUD: the first one not done
    public static QuestState Current { get { foreach (var q in Quests) if (!q.done) return q; return null; } }
    public static Step CurrentStep { get { var s = Current; var d = s != null ? Def(s.id) : null; return d != null && s.step < d.steps.Length ? d.steps[s.step] : null; } }
    public static string CurrentTitle { get { var s = Current; var d = s != null ? Def(s.id) : null; return d != null ? d.title : ""; } }

    public static void Reset() { Chapels = 0; Flags.Clear(); Quests.Clear(); }

    public static void Begin(string id)
    {
        if (string.IsNullOrEmpty(id) || Def(id) == null || Quests.Exists(q => q.id == id)) return;
        Quests.Add(new QuestState { id = id, step = 0 });
        LuminarJournal.Toast("New quest: " + Def(id).title);
        Changed?.Invoke();
        SkipSatisfied();
    }

    // forget every flag that starts so (a skills respec); returns how many went
    public static int ClearFlags(string prefix)
    {
        int n = Flags.RemoveWhere(f => f.StartsWith(prefix));
        if (n > 0) Changed?.Invoke();
        return n;
    }

    public static void SetFlag(string flag) { if (Flags.Add(flag)) { Changed?.Invoke(); SkipSatisfied(); } }
    public static void Refresh() => SkipSatisfied();   // after a load

    // A talk step: if this person is who the current step wants, they say the step's lines and the quest moves on
    public static bool TryTalk(string who, LuminarInteractor actor)
    {
        Step st = CurrentStep;
        if (st == null || st.kind != "talk" || !Same(st.who, who)) return false;
        actor.Say(who, st.lines != null && st.lines.Length > 0 ? st.lines : new[] { "…" }, () => Advance(actor));
        return true;
    }

    // A go step: LuminarGame calls this each frame with where the knight is
    public static void Reached(string place, LuminarInteractor actor)
    {
        Step st = CurrentStep;
        if (st != null && st.kind == "go" && Same(st.who, place)) Advance(actor);
    }

    public static void CleanseChapel(int index, LuminarInteractor actor)
    {
        Chapels = Mathf.Max(Chapels, index + 1);
        Step st = CurrentStep;
        if (st != null && st.kind == "chapel" && st.chapel == index) { Flags.Add("chapel:" + index); Advance(actor); }
        else SetFlag("chapel:" + index);
        Changed?.Invoke();
    }

    static void Advance(LuminarInteractor actor)
    {
        var s = Current; var d = s != null ? Def(s.id) : null;
        if (d == null) return;
        s.step++;
        if (s.step >= d.steps.Length)
        {
            s.done = true;
            if (!string.IsNullOrEmpty(d.journal)) LuminarJournal.Write("quest:" + d.id, "Luminar", d.journal);
            var k = actor != null ? actor.GetComponent<LuminarKnight>() : UnityEngine.Object.FindFirstObjectByType<LuminarKnight>();
            if (k != null) { LuminarProgress.GainXp(k, d.xp); LuminarProgress.AddGold(k, d.gold); }
            LuminarJournal.Toast($"Quest complete: {d.title}" + (d.xp > 0 ? $"  +{d.xp} XP" : "") + (d.gold > 0 ? $"  +{d.gold} gold" : ""));
            Changed?.Invoke();
            Begin(d.next);
            return;
        }
        Changed?.Invoke();
        SkipSatisfied();
    }

    // steps already true (a chapel cleansed before the step came up) pass at once
    static void SkipSatisfied()
    {
        Step st = CurrentStep;
        if (st == null) return;
        if ((st.kind == "chapel" && Flags.Contains("chapel:" + st.chapel)) || (!string.IsNullOrEmpty(st.skipIf) && Flags.Contains(st.skipIf))) Advance(null);
    }

    static bool Same(string a, string b) => string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
}

// Levels as the browser game counts them (state.js): xpNext = floor(20 + 7 * level²); each level +3 attack,
// +1.5 defence, +12 max HP, and a full heal.
public static class LuminarProgress
{
    public static int XpNext(int level) => Mathf.FloorToInt(20 + 7 * level * level);

    public static void GainXp(LuminarKnight k, int amount)
    {
        if (k == null || amount <= 0) return;
        k.xp += amount;
        bool up = false;
        while (k.xp >= XpNext(k.level)) { k.xp -= XpNext(k.level); SetLevel(k, k.level + 1); up = true; }
        if (up) LuminarJournal.Toast($"Level {k.level}!  A skill point to spend (I, then Skills).  Attack {k.attack}, defence {k.defense}, health {k.Health.maxHP}.");
    }

    // gold, with the Psalmist's Provision
    public static int AddGold(LuminarKnight k, int amount)
    {
        if (k == null || amount <= 0) return 0;
        int got = Mathf.RoundToInt(amount * (1f + LuminarSkills.Sum(b => b.goldMult)));
        k.gold += got;
        return got;
    }

    // attack, defence and health from the level, the gear and the skills learned (heal: fill up to the new most)
    public static void Recalc(LuminarKnight k, bool heal = false)
    {
        int level = Mathf.Max(1, k.level);
        bool gauntlets = LuminarStory.Flags.Contains("gear:caleb-gauntlets");
        bool ring = LuminarStory.Flags.Contains("gear:lydia-ring");
        k.attack = 12 + 3 * (level - 1) + (LuminarStory.Flags.Contains("gear:gideon-sword") ? 12 : LuminarStory.Flags.Contains("gear:aiden-blade") ? 6 : 0) + (gauntlets ? 4 : 0) + (ring ? 3 : 0) + (LuminarStory.Flags.Contains("gear:samuel-bow") ? 5 : 0) + Mathf.RoundToInt(LuminarSkills.Sum(b => b.atk));
        bool plate = LuminarStory.Flags.Contains("gear:miriam-armour"), mplate = LuminarStory.Flags.Contains("gear:michael-armour");
        bool helm = LuminarStory.Flags.Contains("gear:deborah-helm");
        bool cloak = LuminarStory.Flags.Contains("gear:josiah-cloak");
        bool rshield = LuminarStory.Flags.Contains("gear:ruth-shield");
        k.defense = Mathf.FloorToInt(1.5f * (level - 1)) + (mplate ? 14 : plate ? 8 : 0) + (gauntlets ? 4 : 0) + (helm ? 5 : 0) + (cloak ? 6 : 0) + (ring ? 4 : 0) + (rshield ? 7 : 0) + Mathf.RoundToInt(LuminarSkills.Sum(b => b.def));
        k.potionHeal = Mathf.RoundToInt(40f * (1f + LuminarSkills.Sum(b => b.healMult)));
        var hp = k.GetComponent<LuminarHealth>();
        if (hp != null)
        {
            hp.maxHP = 100 + 12 * (level - 1) + (mplate ? 20 : plate ? 8 : 0) + (helm ? 10 : 0) + (cloak ? 12 : 0) + (ring ? 15 : 0) + (rshield ? 12 : 0) + (LuminarStory.Flags.Contains("gear:samuel-bow") ? 10 : 0) + Mathf.RoundToInt(LuminarSkills.Sum(b => b.maxHp));
            if (heal) hp.RestoreFull(); else hp.SetHP(Mathf.Min(hp.HP, hp.maxHP));
        }
    }

    // the stats for a level (level 1: 100 HP, attack 12, defence 0 — the browser's new knight)
    public static void SetLevel(LuminarKnight k, int level)
    {
        k.level = Mathf.Max(1, level);
        Recalc(k, heal: true);
    }
}
