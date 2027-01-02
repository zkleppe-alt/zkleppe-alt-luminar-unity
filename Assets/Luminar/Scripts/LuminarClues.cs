using System.Collections.Generic;
using UnityEngine;

// What the village remembers about the crypts (Zak, Jan 1 2027: "have the chores play a role on information gathering before entering the dungeon"). Lend someone a hand (LuminarChore) and they talk while
// you work: each knows one true thing about what's down there, from before the doors were barred. It's written in the journal, and on the crypts' map at the place it's about (LuminarDungeonMap).
public static class LuminarClues
{
    public sealed class Clue { public string chore, who, dungeon, title, note; public Vector3 at; public string[] tell; }   // at: where in the dungeon it's about
    public static readonly Clue[] All = {
        new Clue { chore = "inn-sweep", who = "Bess the innkeeper", dungeon = "cata0", title = "the three niches", at = new Vector3(-24.5f, 5f, 19f), note = "Skull on the white, red on the red, blue on the blue. Blue is in the west shelves. Leave the gold.",
            tell = new[] { "You sweep like my gran did, right into the corners. She used to clean for the brothers, you know, down in the crypts, before the doors were barred.", "There's a room called the Shepherds' Rest, she said, up off the gallery. Three niches in the wall, each with a cloth in it. The skull goes on the white, the red cross on the red, the blue cross on the blue.", "And the gold one's only there to fool a thief. She'd left the blue one down on the shelves in the west wing, where she'd been polishing it. I don't suppose anyone ever put it back." } },
        new Clue { chore = "wood-split", who = "Martha", dungeon = "cata0", title = "the two braziers", at = new Vector3(-24.6f, 5f, 7f), note = "Light both from one torch, and be quick: the first goes out before long.",
            tell = new[] { "That's good oak. It wants lighting quickly or not at all. Like the brothers' lamps, down below.", "My father carried their wood. There's a room with a fire that's always kept, and two cold braziers at the far end. You take a torch to the one, and run for the other.", "If the first goes out before the second's lit, you start again. He said a young brother once did it nineteen times before supper." } },
        new Clue { chore = "peas-weed", who = "Keturah", dungeon = "cata0", title = "the map in the water", at = new Vector3(38.5f, 0f, 19f), note = "The brothers' map is at the bottom of the flooded crypt. Swim down for it.",
            tell = new[] { "Mind the roots. It's all water under here, you know, if you go down far enough.", "The river came up into the east crypt the same spring the shadow came. The brothers ran. Brother Hollis dropped the chest with their map in it, and he's never forgiven himself.", "It's still at the bottom. If you can swim, and hold your breath, you'd know every room of the place." } },
        new Clue { chore = "goats-water", who = "Hannah the goatherd", dungeon = "cata0", title = "the stone and the bars", at = new Vector3(-35f, 0f, 17f), note = "The bars stay up only while there's weight on the stone. There's a crate in the west shelves.",
            tell = new[] { "Look at him, he's stood on his own bucket. He'll stand on anything, that billy.", "He got into the crypts once, when I was a girl. There's a pale stone in the floor out west, with a gold edge. He stood on it, and the bars of the cell went up. He stepped off to see, and down they came.", "We'd never have got him out of there. Only my brother shoved a crate onto the stone, and left it." } },
        new Clue { chore = "washing", who = "Grandmother Lois", dungeon = "cata0", title = "what Lumin Aiden forgot", at = new Vector3(-10f, -6f, 66f), note = "When you're asked about God's word, don't trust to memory. Open the Book.",
            tell = new[] { "Bless you. Aiden used to carry this basket for me, when he was a young man and new to the chapel.", "He knew the whole Book by heart. He'd say it to me over the washing, page after page. And one day I asked him when he'd last opened it, and he laughed, and said, why would I need to?", "I've thought about that for fifteen years. If ever somebody asks you what God has said, child, don't tell them what you remember. Go and look." } },
        new Clue { chore = "eggs", who = "Farmer Eli", dungeon = "cata0", title = "the key across the chasm", at = new Vector3(26.5f, 5f, 26.5f), note = "Only the shepherd's crook gets you over to the great key, and the crook lies in the deep tomb.",
            tell = new[] { "Careful, she pecks. My grandfather cut stone for the brothers, and he had hands like yours. Gentle.", "He cut the chasm. It's up off the gallery, on the east side, and the great key sits on the far edge of it, where a thief can see it and never reach it. A shepherd can, with his crook. You run, and plant it, and over you go.", "But the crook was buried with whoever kept the chapel. That's down. Right down, past the big doorway in the hall, as deep as it goes." } } };

    static string Flag(string chore) => "clue:0:" + chore;
    public const string Any = "clue:0";
    public static Clue Of(string chore) => System.Array.Find(All, c => c.chore == chore);
    public static bool Known(Clue c) => LuminarStory.Flags.Contains(Flag(c.chore));
    public static int Count { get { int n = 0; foreach (var c in All) if (Known(c)) n++; return n; } }

    // the chore's done: they come over and tell him, the first time. False: they've nothing new to say
    public static bool Tell(string chore, LuminarInteractor actor)
    {
        var c = Of(chore); if (c == null || Known(c) || actor == null || actor.ControlsLocked) return false;
        actor.Say(c.who, c.tell, () =>
        {
            LuminarStory.SetFlag(Flag(c.chore)); LuminarStory.SetFlag(Any); LuminarJournal.Write(Flag(c.chore), "The crypts", $"{c.who} told me about {c.title}. {c.note}");
            LuminarJournal.Toast($"Learned of {c.title}. It's marked on the map of the crypts.  ({Count} of {All.Length})"); if (LuminarGame.Current != null) LuminarGame.Current.Save();
        });
        return true;
    }
}
