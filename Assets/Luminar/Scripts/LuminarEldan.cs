using UnityEngine;

// Eldan the Sage in his glade in the Forest of Disillusionment (the browser's forest.js sage, and Zak's opening: he was the
// hooded stranger on the lane outside Tobias's door). He knows you, and smiles about it. His two trials each bring a
// companion of the line you didn't choose, fully grown (the browser's eldanGift):
//  1. The Golden Fish: catch it in Old Abiel's pond (LuminarFishing) and bring it to him.
//  2. Kindness: he gives you a sacred scroll; get three measures of wheat (Farmer Eli in Hearthvale) and carry both to the
//     forgotten monk at the Hermit's Cell up past the Scholar's Way. Then come back to him.
// Once more than one companion is yours he keeps the others in the glade, and you can change which walks with you.
// Flags: eldan:met, eldan:fish:on, has:goldenfish, eldan:fish:done, eldan:kind:on, has:wheat, eldan:kind:done, eldan:kind:thanked;
// the gifts are LuminarCompanion's own (pet:own:<line>, petgrown:<line>).
public sealed class LuminarEldan : MonoBehaviour
{
    public string who = "Eldan the Sage";
    [TextArea] public string[] idle = { "Sit a while. The trees are patient, and so am I." };

    LuminarTalkStage[] stages;
    static LuminarTalkStage S(string[] need, string set, string toast, string journal, params string[] lines) => new LuminarTalkStage { need = need, set = set, toast = toast, journal = journal, lines = lines };

    void Awake()
    {
        stages = new[] {
            S(new[] { "pet:met", "!eldan:met" }, "eldan:met", null, "In the glade at the heart of the Forest of Disillusionment I found Eldan the Sage. I would swear he was the hooded stranger who met me outside Tobias's door. He only smiled.",
                "Ah... a knight walks the old wood. Few find my glade, and fewer still by accident. Sit; the trees are patient.",
                "Hm? Have we met? Well. It's a small realm, and I walk a good deal of it.",
                "(He smiles into his beard, and his eyes go to your companion. It goes to him at once, as if it knew him.)",
                "It has grown well with you. I knew it would."),
            S(new[] { "!pet:met", "!eldan:met" }, "eldan:met", null, "In the glade at the heart of the Forest of Disillusionment I found Eldan the Sage.",
                "Ah... a knight walks the old wood. Few find my glade, and fewer still by accident. Sit; the trees are patient."),
            S(new[] { "eldan:met", "!eldan:fish:on" }, "eldan:fish:on", "Eldan's first trial: the Golden Fish.", "Eldan's first trial: catch the Golden Fish in Old Abiel's pond, in the west of the forest, and bring it to him. \"Patience is a sword that never dulls.\"",
                "One companion walks with you. There are others who would, if you showed them you were worth walking beside.",
                "So: two trials. The first asks patience. In Old Abiel's pond, west of here, swims a fish of gold. Abiel has fished there forty years and never caught it.",
                "Sit on the bank. Cast. Wait. Bring it to me.",
                "“Rest in the LORD, and wait patiently for him.” — Psalm 37:7"),
            S(new[] { "eldan:fish:on", "has:goldenfish", "!eldan:fish:done" }, "eldan:fish:done", null, "I brought Eldan the Golden Fish. He let it go in his pool, and gave me a second companion, fully grown, to keep in his glade.",
                "The Golden Fish! It shimmers like a promise kept. You have the patience of the old saints, knight.",
                "(He kneels and lets it go into his pool. It turns once, flashing, and is gone.)",
                "The first trial is done. And look who has come out of the trees to meet you.",
                "It will wait here in the glade with me. Come to me whenever you would change who walks at your side."),
            S(new[] { "eldan:fish:done", "!eldan:kind:on" }, "eldan:kind:on", "Eldan's second trial: Kindness. You carry his sacred scroll.", "Eldan's second trial: carry his sacred scroll and three measures of wheat to the forgotten monk at the Hermit's Cell, north past the Scholar's Way. Farmer Eli in Hearthvale has wheat.",
                "Now the second trial, the harder one, for it asks your time, not your blade.",
                "Take this sacred scroll. And bring bread for the body as well as the soul: three measures of wheat. Farmer Eli in Hearthvale grows the best in the vale.",
                "Carry them to one the world forgot: north, past the Scholar's Way, where the seminary road climbs. A door of stone, an old flame waiting.",
                "“Inasmuch as ye have done it unto one of the least of these my brethren, ye have done it unto me.” — Matthew 25:40"),
            S(new[] { "eldan:kind:done", "!eldan:kind:thanked" }, "eldan:kind:thanked", null, "Eldan's trials are done. He gave me a third companion, fully grown; they wait in his glade.",
                "You have done well, knight: the fish caught, kindness carried. The old brother sent word on the wind. He hasn't laughed like that in years.",
                "And so the last of them comes to you. All three lines walk with you now, though only one at a time at your side.",
                "Come to me whenever you would change who goes with you.") };
    }

    static string Reminder()
    {
        var f = LuminarStory.Flags;
        if (f.Contains("eldan:fish:on") && !f.Contains("eldan:fish:done")) return "The pond, knight. West of here, where Abiel sits. Cast, and wait. It will come when you have stopped hurrying it.";
        if (f.Contains("eldan:kind:on") && !f.Contains("eldan:kind:done"))
            return f.Contains("has:wheat") ? "You have the scroll and the grain. Now find him: north, past the Scholar's Way. A door of stone, an old flame waiting."
                                           : "Bring the sacred scroll and three measures of wheat to the forgotten one past the Scholar's Way. Farmer Eli in Hearthvale will spare you the grain.";
        return null;
    }

    public void Talk(LuminarInteractor actor)
    {
        if (actor == null) return;
        foreach (var s in stages)
        {
            if (!LuminarFlagTalk.Met(s.need) || (!string.IsNullOrEmpty(s.set) && LuminarStory.Flags.Contains(s.set))) continue;
            var st = s;
            actor.Say(who, s.lines, () =>
            {
                if (!string.IsNullOrEmpty(st.set)) LuminarStory.SetFlag(st.set);
                if (!string.IsNullOrEmpty(st.toast)) LuminarJournal.Toast(st.toast);
                if (!string.IsNullOrEmpty(st.journal)) LuminarJournal.Write("eldan:" + st.set, "Forest of Disillusionment", st.journal);
                if (st.set == "eldan:fish:done") LuminarCompanion.Gift(actor);
                if (st.set == "eldan:kind:thanked") LuminarCompanion.Gift(actor);
                if (LuminarGame.Current != null) LuminarGame.Current.Save();
            });
            return;
        }
        string r = Reminder();
        if (LuminarCompanion.Owned.Count > 1) { LuminarCompanion.OfferSwap(actor, who, r); return; }
        actor.Say(who, new[] { r ?? idle[Random.Range(0, idle.Length)] });
    }
}
