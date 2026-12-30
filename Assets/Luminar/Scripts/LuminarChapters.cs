using System;
using System.Collections.Generic;
using UnityEngine;

// Play from any chapter (the menu's Chapters page). A chapter is started with a knight made for it: the chapels before it
// free, their generals' tools and gifts, the level of the last guardian, and gold to match. It's kept in a save of its own
// (Slot), so the player's own game, slot 1, is never written over; Back() goes home to it. Where each begins is in
// Resources/Story/starts.json (Tools/story/chapter_starts.py): on the road just outside its town. Chapter 1 begins as a new
// game does: the storybook, then waking at Tobias the miller's.
public static class LuminarChapters
{
    public const int Mine = 1, Slot = 9;
    [Serializable] class Begin { public int chapter; public string town; public float x, z, yaw; }
    [Serializable] class Begins { public Begin[] starts; }
    static readonly string[] Tools = { "staff", "hammer", "bell", "lantern", "mirror", "rope", "horn", "shield", "oil", "trumpet" };   // in the order the tombs give them
    static readonly string[] Gifts = { "gear:aiden-blade", "gear:miriam-armour", "gear:caleb-gauntlets", "gear:deborah-helm", "gear:josiah-cloak", "gear:lydia-ring", "gear:gideon-sword", "gear:ruth-shield", "gear:samuel-bow", "gear:michael-armour" };
    public static readonly string[] Dungeons = { "HearthvaleCatacombs", "IronholdDeepcut", "SaltmereSeaCaves", "ThornwoodRootCrypts", "DusthavenCisterns", "CrystalpeakCrypts", "AshfieldCellars", "StormgateCrypt", "ShadowmereBarrow", "HellgateOssuary", "HellgateThroneHall" };
    public static readonly string[] Naves = { "HearthvaleSanctum", "IronholdSanctum", "SaltmereSanctum", "ThornwoodSanctum", "DusthavenSanctum", "CrystalpeakSanctum", "AshfieldSanctum", "StormgateSanctum", "ShadowmereSanctum", "HellgateSanctum", "HellgateThroneHall" };

    public static bool Playing => LuminarGame.Current != null && LuminarGame.Current.slot == Slot;
    public static int Count { get { int n = 0; foreach (var q in LuminarStory.Story.quests) n = Mathf.Max(n, q.chapter); return n; } }
    public static LuminarStory.Quest Of(int chapter) => Array.Find(LuminarStory.Story.quests, q => q.chapter == chapter);
    public static string Town(int chapter) => chapter > 10 ? "Hellgate" : LuminarStory.ChapelData(chapter - 1)?.town ?? "";
    public static int Level(int chapter) => chapter <= 1 ? 1 : LuminarStory.ChapelData(chapter - 2)?.level ?? 1;
    public static int Gold(int chapter) => (chapter - 1) * 90;
    public static bool Done(int chapter) { var q = Of(chapter); return q != null && LuminarStory.Quests.Exists(s => s.id == q.id && s.done); }
    public static int Now { get { var c = LuminarStory.Current; var d = c != null ? LuminarStory.Def(c.id) : null; return d != null ? Mathf.Max(1, d.chapter) : 0; } }

    // the knight who stands at the start of it. (own: the player's own save, for the companion he chose)
    public static LuminarGame.SaveData Knight(int chapter, LuminarGame.SaveData own)
    {
        var d = new LuminarGame.SaveData { scene = LuminarGame.World, level = Level(chapter), gold = Gold(chapter), potions = chapter > 1 ? 3 : 0, chapels = chapter - 1, day = 1 + (chapter - 1) * 3 };
        if (chapter <= 1) return d;   // (no quests: the story begins at its beginning)
        for (int i = 0; i < chapter - 1 && i < 10; i++) { d.flags.Add("chapel:" + i); d.flags.Add("tool:" + Tools[i]); d.flags.Add(Gifts[i]); }
        if (chapter > 10) d.flags.Add("chapels:all");
        d.flags.Add("lyre");
        if (own != null) foreach (var f in own.flags) if (f.StartsWith("pet:") || f.StartsWith("petgrown:")) d.flags.Add(f);
        foreach (var q in LuminarStory.Story.quests) if (q.chapter < chapter) d.quests.Add(new LuminarStory.QuestState { id = q.id, step = q.steps.Length, done = true });
        d.quests.Add(new LuminarStory.QuestState { id = Of(chapter).id, step = 0 });
        return d;
    }

    // "" if it can be done, or why not
    public static string Start(int chapter)
    {
        var game = LuminarGame.Current; if (game == null) return "There's no story in this test scene. Press Play in the world (menu 6 or 6b).";
        bool full = Application.CanStreamedLevelBeLoaded(LuminarGame.World), one = Application.CanStreamedLevelBeLoaded(LuminarGame.QuickWorld);
        if (chapter > 1 && !full) return $"{Town(chapter)} is only in the whole world. Build it once with menu 6, then choose this again.";
        if (!full && !one) return "Build the world first: menu 6b for Hearthvale alone, or menu 6 for all of it.";
        if (!Playing) game.Save();   // his own game, as it is this moment
        var own = LuminarGame.Read(Mine); var d = Knight(chapter, own); string at = chapter <= 1 ? LuminarGame.NewGameStart : null; Vector3? spot = null; float yaw = 0f;
        if (chapter > 10) at = "Chapel Arrival 9";   // out of Hellgate's cathedral, up on the Citadel
        else if (chapter > 1)
        {
            var t = Resources.Load<TextAsset>("Story/starts"); var b = t != null ? Array.Find(JsonUtility.FromJson<Begins>(t.text).starts, s => s.chapter == chapter) : null;
            if (b == null) return "This chapter's starting place is missing (Resources/Story/starts.json)."; spot = new Vector3(b.x, 0f, b.z); yaw = b.yaw;
        }
        game.Slot(Slot); game.Begin(d, at, spot, yaw, chapter > 1, chapter <= 1);
        return "";
    }

    public static void Back() { var game = LuminarGame.Current; if (game == null || !Playing) return; game.Save(); game.Slot(Mine); game.Home(); }
}
