using System.Collections;
using UnityEngine;

// A dungeon's state lives in the story's flags (so the save keeps it): "<dungeon>:<what>", e.g. cata0:chest:west-key,
// cata0:door:room-b, cata0:clear:hall, cata0:map. Small keys are counted: keys found minus doors unlocked with them.
// Tools are story-wide: tool:staff, tool:hammer, tool:lantern, tool:rope.
public static class LuminarDungeon
{
    public static bool Has(string dungeon, string what) => LuminarStory.Flags.Contains(dungeon + ":" + what);
    public static void Set(string dungeon, string what) => LuminarStory.SetFlag(dungeon + ":" + what);
    public static int Count(string dungeon, string head)
    {
        string p = dungeon + ":" + head + ":"; int n = 0;
        foreach (string f in LuminarStory.Flags) if (f.StartsWith(p)) n++;
        return n;
    }
    public static int SmallKeys(string dungeon) => Count(dungeon, "key") - Count(dungeon, "unlock");
    public static bool HasTool(string tool) => LuminarStory.Flags.Contains("tool:" + tool);
}
