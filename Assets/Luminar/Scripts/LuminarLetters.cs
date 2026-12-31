// Ten letters General Aldric wrote to his Lumins, one laid with each of them. The knight knows his father was the General, head of the Lumins, who were entrusted with keeping the truths; he doesn't
// know what all that means (Zak, Dec 31 2026). He learns it a little at a time here and in the books of the towns; who first gave them the truths, and why ten, is left for the second game.
// Read once, after the Lumin's gift; kept in the journal from then on.
public static class LuminarLetters
{
    public const string Heading = "A letter, in your father's hand";
    static readonly string[][] letters = {
        new[] { "“Aiden, you asked me what to tell the recruits a Lumin is. Tell them this much. Ten truths; ten towns; one of us to keep each; and I answer to the King for all ten.",
                "Yours is the Word of God, and it comes first because the rest stand on it. Open it every day, old friend. Don't tell me again that you have it by heart.",
                "More than that I won't set down in a letter. — Aldric, General”", "Under his name: “Keep that which is committed to thy trust.” (1 Timothy 6:20)" },
        new[] { "“Miriam, you ask why we keep the truths in towns, and not in a vault under Stormgate. A truth in a vault is only safe. A truth in a town is lived: at the forge, at the table, at the graveside.",
                "Yours is God himself, and you'll be tempted to carry it like iron. You didn't forge Him, Miriam. He made you. Bank the fire some nights, and rest. — Aldric”",
                "Under his name: “We have this treasure in earthen vessels, that the excellency of the power may be of God, and not of us.” (2 Corinthians 4:7)" },
        new[] { "“Caleb, tell the harbour children this, when they ask why the same sign hangs over the chapel, the market and the court. The wheel is our life together, and it turns true only on its hub. The thorns are what it cost Him to have us. The crown is His. No king of Luminar has ever claimed it. Ours kneels to it.",
                "And learn their names while you're telling them. Don't only count them. — Aldric”", "Under his name: “Except the LORD build the house, they labour in vain that build it.” (Psalm 127:1)" },
        new[] { "“Deborah, I've seen it now with my own eyes, cut into the bark at the wood's edge: our wheel broken, and a crown set over the wreck of it.",
                "It isn't the paint they hate. They hate that a whole people should rest on God, and not on them. They mean to smash the sign because they can't reach the thing it stands for.",
                "Watch the trees. But look to your own heart first, and I'll look to mine. — Aldric”", "Under his name: “If the foundations be destroyed, what can the righteous do?” (Psalm 11:3)" },
        new[] { "“Josiah, you think me hard, to fret over one soft word in a good sermon. But the ten stand like the stones of an arch. Ease one out, to make the load lighter, and the other nine come down on whoever is standing under it.",
                "Yours is Christ. Preach all of Him. — Aldric”", "Under his name: “Other foundation can no man lay than that is laid, which is Jesus Christ.” (1 Corinthians 3:11)" },
        new[] { "“Lydia, my eldest is three this spring, and took hold of my thumb last night and asked me what I guard. I said: something I was given. ‘Did you pay for it?’ No, little one. Nobody could.",
                "I thought of you, up there, still counting out what was forgiven you. Come down and see us. Let a child explain it to you. — Aldric”", "Under his name: “It is the gift of God.” (Ephesians 2:8)", "(You read it twice. You don't remember asking.)" },
        new[] { "“Gideon, two of my own riders came home with the broken wheel sewn inside their cloaks. Good men, and tired. Nobody took the truth from them by force. Someone was only kinder to them than we had been.",
                "So mind who warms himself at your fire, and mind what's burning in it. — Aldric”", "Under his name: “Try the spirits whether they are of God.” (1 John 4:1)" },
        new[] { "“Ruth, tonight the King had the doors shut, and asked me who first put the ten truths into our hands, and why ten. I told him what I know. It took until morning, and it begins a long way from Luminar.",
                "I won't write it here. If anything should happen to me, he has it, and so does one other.", "Keep the people, Ruth, before the walls. — Aldric”", "Under his name: “Feed my sheep.” (John 21:17)" },
        new[] { "“Samuel, I know now what they want, and it isn't the towns, or even the throne. Break ten keepers and the truths go quiet; and when the truths go quiet, a people will kneel to whoever speaks loudest.",
                "Know your enemy. But don't sit up nights with him. — Aldric”", "Under his name: “Be sober, be vigilant.” (1 Peter 5:8)" },
        new[] { "“Michael, this is the last I'll write. Nine towns are dark, and I ride tonight. Elara knows. Tobias has the lyre.",
                "If I don't come back, the truths aren't lost. They never rested on us. We only stood the watch.",
                "And if a child of mine should ever read this: I meant to tell you all of it myself, by a fire, when you were grown. There is more than ten letters can hold. Ask, and keep asking, and don't be afraid of how far the road goes. — your father”",
                "“Though it tarry, wait for it; because it will surely come.” (Habakkuk 2:3)" } };
    static readonly string[] told = {
        "a Lumin keeps one of ten truths, in one of ten towns, and my father answered to the King for them all", "the truths are kept in towns, not in a vault, because they're meant to be lived",
        "the wheel is our life together, the thorns are what it cost Him, and the crown is God's and no king's", "those who break the wheel hate that a whole people should rest on God, and not on them",
        "the ten truths stand like the stones of an arch, and none can be eased out", "what the Lumins guard was given to them, and never paid for. I was in this one. I was three",
        "the broken wheel was sewn inside the cloaks of his own riders", "he told the King who first gave the Lumins the ten truths, and it begins a long way from Luminar. One other knows",
        "the enemy wanted the ten keepers silenced, so that the people would kneel to whoever spoke loudest", "he wrote the last one the night he rode out, and the end of it is to me" };

    static int Of(string dungeon) => dungeon != null && dungeon.StartsWith("cata") && int.TryParse(dungeon.Substring(4), out int i) && i >= 0 && i < letters.Length ? i : -1;
    // once the gift is given: the letter that lay with it
    public static void Read(LuminarInteractor actor, string dungeon, string general)
    {
        int i = Of(dungeon); if (i < 0 || actor == null || LuminarStory.Flags.Contains("letter:" + i)) return;
        actor.Say(Heading, letters[i], () => { LuminarStory.SetFlag("letter:" + i); LuminarJournal.Write("letter:" + i, "My father's letters", $"With {general} I found a letter from my father. He wrote that {told[i]}."); int n = 0; for (int q = 0; q < letters.Length; q++) if (LuminarStory.Flags.Contains("letter:" + q)) n++; LuminarJournal.Toast($"Your father's letters: {n} of {letters.Length}"); });
    }
}
