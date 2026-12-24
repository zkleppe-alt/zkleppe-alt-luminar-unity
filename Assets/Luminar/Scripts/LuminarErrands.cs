using System;
using UnityEngine;

// Side quests (the browser's SIDEQUEST_DATA, in story.json): a villager asks an errand, you do it (often down in the
// catacombs), and you come back to them. Kept in the story's flags: sq:<id>:asked, :found, :done.
public static class LuminarErrands
{
    public static LuminarStory.SideQuest Get(string id) => Array.Find(LuminarStory.Story.sideQuests ?? new LuminarStory.SideQuest[0], q => q.id == id);
    static string F(string id, string step) => "sq:" + id + ":" + step;
    public static bool Asked(string id) => LuminarStory.Flags.Contains(F(id, "asked"));
    public static bool Found(string id) => LuminarStory.Flags.Contains(F(id, "found"));
    public static bool Done(string id) => LuminarStory.Flags.Contains(F(id, "done"));
    public static string DoneFlag(string id) => F(id, "done");   // (for a LuminarFlagShow: the dove back over the altar once it is brought home)
    public static bool Active(string id) => Asked(id) && !Done(id);

    // the giver: ask, then wait, then thank (true if they had something errand-ish to say)
    public static bool TryTalk(string id, LuminarInteractor actor)
    {
        var q = Get(id);
        if (q == null || Done(id)) return false;
        if (!Asked(id))
        {
            if (Found(id))   // done before they ever asked: tell them straight away
            {
                var all = new System.Collections.Generic.List<string>(q.ask) { "(You tell them what you found down there.)" };
                all.AddRange(q.done);
                LuminarStory.SetFlag(F(id, "asked"));
                actor.Say(q.giver, all.ToArray(), () => Complete(q, actor));
                return true;
            }
            actor.Say(q.giver, q.ask, () => { LuminarStory.SetFlag(F(id, "asked")); LuminarJournal.Toast($"Errand for {q.giver}: {Short(q)}"); });
            return true;
        }
        if (!Found(id)) { actor.Say(q.giver, q.wait); return true; }
        actor.Say(q.giver, q.done, () => Complete(q, actor));
        return true;
    }

    // the thing itself, found where the errand said (lines: what you see; empty: the quest's own "found" words)
    public static void Find(string id, LuminarInteractor actor, string[] lines)
    {
        var q = Get(id);
        if (q == null || Found(id)) return;
        string[] say = lines != null && lines.Length > 0 ? lines : q.found;
        actor.Say(Title(q), say, () =>
        {
            LuminarStory.SetFlag(F(id, "found"));
            LuminarJournal.Toast(Asked(id) ? $"Take word back to {q.giver}." : $"Someone in {q.town} might want to know about this.");
        });
    }

    static void Complete(LuminarStory.SideQuest q, LuminarInteractor actor)
    {
        LuminarStory.SetFlag(F(q.id, "done"));
        var knight = actor.GetComponent<LuminarKnight>();
        if (knight != null) { LuminarProgress.GainXp(knight, 40); LuminarProgress.AddGold(knight, 15); if (q.kind == "lost") knight.potions++; }
        LuminarJournal.Write("sq:" + q.id, q.town, q.journal + " " + q.verse);
        LuminarJournal.Toast($"Errand done: {Short(q)}  +40 XP  +15 gold{(q.kind == "lost" ? "  +1 loaf (a healing draught)" : "")}");
    }

    static string Title(LuminarStory.SideQuest q) => q.id == "q0a" ? "A shepherd's tomb" : q.id == "q2c" ? "In the silt" : q.id == "q2a" ? "A net-mender's tomb" : q.id == "q3a" ? "A woodsman's tomb" : q.id == "q4a" ? "A caravan-mistress's tomb" : q.id == "q3c" ? "In the ash" : q.id == "q4c" ? "Wrapped in a cloth" : q.id == "q5a" ? "A guide's tomb" : q.id == "q5c" ? "Under a crust of frost" : q.id == "q6a" ? "A hearth-keeper's tomb" : q.id == "q6c" ? "Under the ash" : q.id == "q7a" ? "A guardsman's tomb" : q.id == "q7c" ? "Behind the lightning" : q.id == "q8a" ? "A knight's tomb" : q.id == "q8c" ? "On the high ledge" : q.id == "q9a" ? "A pilgrim's tomb" : q.id == "q9c" ? "Behind the roots" : q.kind == "tomb" ? "A grave"
        : q.kind == "lost" ? (q.id == "q0b" ? "Someone hiding" : "Someone in the dark") : "Behind a loose stone";
    public static string Short(LuminarStory.SideQuest q) => q.id switch
    {
        "q0a" => "find Old Ezra's tomb in the catacombs",
        "q0b" => "find Martha's boy Asa in the catacombs",
        "q0c" => "bring home the old psalter from across the chasm",
        "q1a" => "visit Tubalcain's grave by the old rails in the Deepcut",
        "q1b" => "find Zillah's husband Enoch in the Deepcut",
        "q1c" => "bring up the forge-lamp's wick-cutter from Tubal's cage",
        "q2a" => "read Dorcas's name in the net-menders' crypt",
        "q2b" => "find Rhoda's brother Jonah in the flooded galleries",
        "q2c" => "find the founder's seal on the gallery floor at low water",
        "q3a" => "find Elah's tomb in the root-crypts and bring up his axe-head",
        "q3b" => "find Tirzah's husband Abel in the dark galleries",
        "q3c" => "bring the communion cup out of the heart of the roots",
        "q4a" => "visit Keturah's tomb in the cisterns and bring up her water-jar",
        "q4b" => "find Jethro's daughter Zipporah by the Hall of the Teacher",
        "q4c" => "bring the plain cross out of the vault behind the images",
        "q5a" => "visit Zacchaeus's tomb in the frost hall and bring up his cairn of stones",
        "q5b" => "find Brother Matthias by the frozen falls",
        "q5c" => "bring the pardon-book down from the bell-ringers' perch",
        "q6a" => "visit Jael's tomb in the hearth-hall and bring up her hearthstone",
        "q6b" => "find Joab's boy Eli in the burnt galleries",
        "q6c" => "blow the ash out of the side vault and bring up the dove banner",
        "q7a" => "visit Ira's tomb in the guard's ossuary and bring up his shield",
        "q7b" => "find Leah's husband Uriah in the storm galleries",
        "q7c" => "bring the guard roll out from behind the lightning",
        "q8a" => "visit Sir Gareth's tomb in the barrow hall and bring up his helm",
        "q8b" => "find Hannah's boy Tobiah in the drowned galleries",
        "q8c" => "bring the knights' roll down from the high ledge in the drowned galleries",
        "q9a" => "visit Eli's tomb in the pilgrims' hall and bring up his staff and shell",
        "q9b" => "find Captain Joab's sergeant Ira in the void galleries",
        "q9c" => "bring the book of names out of the little crypt behind the roots",
        _ => q.id,
    };

}
