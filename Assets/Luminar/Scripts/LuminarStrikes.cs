using UnityEngine;

// The ten strikes, one from each of the Lumins: what they're called, how they're done, and what he who teaches it has to say. Learned on the threshing floor (LuminarSpar), known
// by the flag "strike:n". Each answers a moment in the fight (out of a roll, after a parry, from the air), so it needs no button of its own; the doing of it is LuminarKnight.Strikes.cs.
public static class LuminarStrikes
{
    public const int Step = 0, Open = 1, Tide = 2, Root = 3, Descent = 4, Reach = 5, Wind = 6, Door = 7, Eye = 8, Trumpet = 9;
    public sealed class Strike { public string name, lumin, pad, keys, does, line, verse; public string[] teach; public float rest; public Color light; public string How => LuminarUi.UsingPad ? pad : keys; }
    static Color C(float r, float g, float b) => new Color(r, g, b);
    public static readonly Strike[] All = {
        new Strike { name = "The Stepping Word", lumin = "Lumin Aiden", pad = "Roll toward him (B), then strike (X) as you come up", keys = "Roll toward him (C), then strike (J or click) as you come up", light = C(1f, 0.80f, 0.52f),
            does = "A long step in, and a blow that goes through a guard.", verse = "“Order my steps in thy word.” (Psalm 119:133)", teach = new[] {
            "You hold that sword the way I held the Book: close, and careful, and never once putting your weight on it.",
            "A word you only know is a stone you've never stepped on. So step. Roll in, under his arm, and strike as you come up, with everything you have behind it.", "Watch." } },
        new Strike { name = "The Open Hand", lumin = "Lumin Miriam", pad = "Parry him (LB just as his blow falls), then strike (X)", keys = "Parry him (K or right click, just as his blow falls), then strike (J or click)", light = C(1f, 0.66f, 0.42f),
            does = "The strength of the blow you turned goes back to him, double.", verse = "“My strength is made perfect in weakness.” (2 Corinthians 12:9)", teach = new[] {
            "I made everything I ever wore into a fight. I'd have been ashamed to win with strength that wasn't mine.",
            "This one isn't yours. That's the whole of it. Let his blow come, turn it with your shield as it falls, and then strike: all the strength he spent goes back with you.", "You don't make it. You're given it. Open your hand, knight. Watch." } },
        new Strike { name = "The Returning Tide", lumin = "Lumin Caleb", pad = "Step back (B with the stick let go, or pulled back), then strike (X)", keys = "Step back (C with no direction, or S and C), then strike (J or click)", light = C(0.62f, 0.86f, 0.95f),
            does = "Out of his reach, and then in again from further than he'd think.", verse = "“To every thing there is a season.” (Ecclesiastes 3:1)", teach = new[] {
            "I was always reckoning what the next man would cost me. I never gave one of them room to be a man.",
            "Give ground. Not because you're beaten: because the sea does it twice a day, and nobody ever called the sea a coward.", "Step back, let him lean after you, and come in again. Watch." } },
        new Strike { name = "The Root Cutter", lumin = "Lumin Deborah", pad = "Crouch (press the right stick), then strike (X)", keys = "Crouch (Ctrl), then strike (J or click)", light = C(0.74f, 0.95f, 0.62f), rest = 3f,
            does = "Low, and all the way round. It takes the legs from everyone near you.", verse = "“The axe is laid unto the root of the trees.” (Matthew 3:10)", teach = new[] {
            "I could find rot in any house in Thornwood but one. I never thought to lift my own floor.",
            "Everybody watches the sword at the height of their eyes. Get down where the trouble grows. Crouch, and cut low, and go all the way round.", "Watch." } },
        new Strike { name = "The Descent", lumin = "Lumin Josiah", pad = "Jump (A), then strike (X) in the air", keys = "Jump (Space), then strike (J or click) in the air", light = C(1f, 0.90f, 0.58f),
            does = "Down from above. The ground itself feels it, and so does everyone on it.", verse = "“For I came down from heaven.” (John 6:38)", teach = new[] {
            "I taught them He was a good man who climbed very high, and that they might climb after Him.",
            "I had it upside down. He came down. All the way down, to where we were lying. That is the whole of the good news, and I left it out.", "So: leave the ground, and then come down with all of it. Watch." } },
        new Strike { name = "The Long Reach", lumin = "Lumin Lydia", pad = "Hold him in your eye (LT), pull the stick back, and strike (X)", keys = "Hold him in your eye (R), hold S, and strike (J or click)", light = C(0.74f, 0.88f, 1f), rest = 4f,
            does = "A cast of the rope. It brings him to you, off his feet.", verse = "“He brought me up also out of an horrible pit.” (Psalm 40:2)", teach = new[] {
            "I climbed every night until my hands bled, to get to a place I'd already been forgiven.",
            "You can wear yourself to nothing going after a thing. Or you can stand where you are and be someone who reaches.", "Fix your eyes on him, lean back, and cast. My rope's longer than it looks. Watch." } },
        new Strike { name = "The Fair Wind", lumin = "Lumin Gideon", pad = "Run (press the left stick) for a moment, then strike (X)", keys = "Run (V) for a moment, then strike (J or click)", light = C(1f, 0.70f, 0.44f),
            does = "A running blow that carries you a long way in.", verse = "“The wind bloweth where it listeth.” (John 3:8)", teach = new[] {
            "I ran ahead of the wind and told everyone I was the wind. Ashfield burned eleven days.",
            "He doesn't need you to blow. He needs you to put your sail up. Run with Him, not for Him, and when you strike, don't stop: let it carry you through.", "Watch." } },
        new Strike { name = "The Doorward", lumin = "Lumin Ruth", pad = "Hold your guard (LB) and strike (X)", keys = "Hold your guard (K or right click) and strike (J or click)", light = C(0.78f, 0.84f, 1f), rest = 3.5f,
            does = "Your shoulder behind your guard. Little hurt in it, but it throws him wide open, shield and all.", verse = "“Bear ye one another's burdens.” (Galatians 6:2)", teach = new[] {
            "I stood at the King's door for years. I could have told you every blade that ever came near him. I never once asked how it was with his soul.",
            "A shield isn't to hide behind. It's for the one standing behind you. So when they crowd him, don't wait: get your shoulder into it and move them off.", "Watch." } },
        new Strike { name = "The Unturned Eye", lumin = "Lumin Samuel", pad = "Hold him in your eye (LT), roll to one side (B), then strike (X)", keys = "Hold him in your eye (R), roll to one side (A or D, and C), then strike (J or click)", light = C(1f, 0.88f, 0.62f),
            does = "Round him, and a sure blow where he isn't looking.", verse = "“Let thine eyes look right on.” (Proverbs 4:25)", teach = new[] {
            "I studied the dark so long that I began to think it handsome. It looked back at me, and it was so very pleased to be looked at.",
            "He wants your eyes. Keep them where they belong, and walk right round him. He's a small thing from behind.", "Watch." } },
        new Strike { name = "The Last Trumpet", lumin = "Lumin Michael", pad = "Land four blows without being struck, then hold X to its full and let go", keys = "Land four blows without being struck, then hold J (or click) to its full and let go", light = C(1f, 0.88f, 0.62f),
            does = "Light, all round you, as far as you can see a man's face.", verse = "“The battle is not yours, but God's.” (2 Chronicles 20:15)", teach = new[] {
            "I fought as if the last day hung on my own arm. Do you know how tired a man gets, holding up the sky?",
            "It was never mine to hold. Do the small things well, one after another. Four of them. And then stop, and draw breath, and let Him finish it.", "Watch." } } };

    public static bool Known(int i) => i >= 0 && i < All.Length && (LuminarSpar.Teaching == i || LuminarStory.Flags.Contains("strike:" + i));
    public static void Learn(int i)
    {
        if (i < 0 || i >= All.Length || LuminarStory.Flags.Contains("strike:" + i)) return; var s = All[i]; LuminarStory.SetFlag("strike:" + i); LuminarSounds.Play("levelUp", 0.8f);
        LuminarJournal.Toast($"{s.name} is yours. {s.How}."); LuminarJournal.Write("strike:" + i, "The threshing floor", $"{s.lumin} taught me {s.name} on the threshing floor. {s.does} {s.verse}");
    }
    public static int Of(string lumin) => System.Array.FindIndex(All, s => lumin != null && lumin.Contains(s.lumin.Substring(6)));
}
