using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Luminar > Saves: start a new game, find the save, or bring a knight over from the browser game.
public static class LuminarSaveMenu
{
    [MenuItem("Luminar/Saves/New game (delete slot 1)", priority = 40)]
    static void NewGame()
    {
        PlayerPrefs.SetInt("luminar.slot", 1);   // (not a chapter chosen from the menu)
        string path = LuminarGame.PathFor(1);
        if (!File.Exists(path)) { EditorUtility.DisplayDialog("Luminar", "There's no save yet: the next Play starts a new game.", "OK"); return; }
        if (!EditorUtility.DisplayDialog("Luminar", "Delete the save in slot 1? The next Play starts a new game.", "Delete", "Keep it")) return;
        File.Delete(path);
    }

    [MenuItem("Luminar/Saves/Show the save folder", priority = 41)]
    static void ShowFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath + "/");

    // The browser game's ☰ → System → Saves → Export gives a code (its save, base64 JSON). Copy it, then run this:
    // level, XP, gold, potions, chapels cleansed and the journal come across. The browser game itself is untouched.
    [MenuItem("Luminar/Saves/Import a browser save (code on the clipboard)", priority = 42)]
    static void ImportBrowser()
    {
        string code = (EditorGUIUtility.systemCopyBuffer ?? "").Trim();
        if (code.Length < 20) { EditorUtility.DisplayDialog("Luminar", "Copy the export code from the browser game first (☰ → System → Saves → Export).", "OK"); return; }
        BrowserSave o;
        try
        {
            string json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(code));
            o = JsonUtility.FromJson<BrowserSave>(json);
        }
        catch (Exception e) { EditorUtility.DisplayDialog("Luminar", "That doesn't look like a browser save code.\n\n" + e.Message, "OK"); return; }
        if (o == null || o.v != 1) { EditorUtility.DisplayDialog("Luminar", "That doesn't look like a browser save code.", "OK"); return; }
        var d = new LuminarGame.SaveData
        {
            level = Mathf.Max(1, o.level), xp = o.xp, gold = o.gold, chapels = Mathf.Clamp(o.chapels, 0, 10),
            potions = o.inventory != null ? o.inventory.potion : 0, day = Mathf.Max(1, o.day), dayFraction = o.dayFrac > 0 ? o.dayFrac % 1f : 0.42f,
        };
        for (int i = 0; i < d.chapels; i++) d.flags.Add("chapel:" + i);
        if (o.journal != null)
            foreach (var e in o.journal) d.journal.Add(new LuminarJournal.Entry { id = "", place = e.p, text = StripTags(e.x) });
        if (d.chapels < 1) d.quests.Add(new LuminarStory.QuestState { id = "c1", step = 0 });
        else { d.quests.Add(new LuminarStory.QuestState { id = "c1", step = 99, done = true }); d.quests.Add(new LuminarStory.QuestState { id = "c2", step = 0 }); }
        string path = LuminarGame.PathFor(1);
        if (File.Exists(path) && !EditorUtility.DisplayDialog("Luminar", "Replace the save in slot 1 with this knight?", "Replace", "Cancel")) return;
        File.WriteAllText(path, JsonUtility.ToJson(d, true)); PlayerPrefs.SetInt("luminar.slot", 1);
        EditorUtility.DisplayDialog("Luminar", $"Imported: level {d.level}, {d.gold} gold, {d.chapels} chapels, {d.journal.Count} journal pages.\nPress Play in the world scene.", "OK");
    }

    static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s ?? "", "<[^>]+>", "");

    [Serializable] class BrowserSave { public int v, level, xp, gold, chapels, day; public float dayFrac; public BrowserInv inventory; public BrowserPage[] journal; }
    [Serializable] class BrowserInv { public int potion; }
    [Serializable] class BrowserPage { public int d; public string h, p, x; }
}
