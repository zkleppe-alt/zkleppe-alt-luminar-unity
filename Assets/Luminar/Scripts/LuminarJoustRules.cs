using System;

// The joust's rules, apart from anything on screen, so they can be played out thousands of times and checked (Zak: in the
// browser game the joust was near impossible to win; this one must be winnable, and fairly).
// What went wrong before: the aim drifted on its own, a hit that wasn't both perfectly timed and dead centre did little,
// and the foe hit for a fixed amount every pass whatever you did, so a good pass rarely made up for him.
// Now a pass is scored the way real tilts were, in points:
//   your lance:  missed the shield 0 · on the shield 1 · on the boss (the shield's centre) 2 · on the boss in the golden
//                moment: the lance shatters, 3 (and he may be unhorsed: an outright win)
//   his lance:   drawn from his skill (the Squire lands little; the Grand Champion lands well), less if you brace
//   bracing (hold it at the moment you meet): his blow is turned one point lighter about half the time and you can't be
//                unhorsed, but your own lance can't shatter, and a blow on the boss only counts for two in the golden moment
// Three passes; the most points wins; level after three, one more pass until someone leads. Your aim never drifts: the
// shield sways a little (more for the better riders) and the ring is yours to put on it.
public static class LuminarJoustRules
{
    public sealed class Foe
    {
        public string name, says, colour; public float sway; public float[] odds; public float unhorse; public int gold, xp;
        public Foe(string n, string say, string col, float sw, float[] o, float u, int g, int x) { name = n; says = say; colour = col; sway = sw; odds = o; unhorse = u; gold = g; xp = x; }
    }
    // odds: his chance of landing 0, 1, 2 or 3 points on a pass
    public static readonly Foe[] Foes = {
        new Foe("The quintain", "A shield on a post, for practice. It never strikes back (well, hardly).", "#b08850", 0.0f, new[] { 1f, 0f, 0f, 0f }, 1f, 0, 0),
        new Foe("Squire Bartholomew", "Brave, keen, and a little afraid of his own horse.", "#4a7a3a", 0.03f, new[] { 0.50f, 0.38f, 0.11f, 0.01f }, 0.6f, 20, 30),
        new Foe("Ser Percival", "Steady in the saddle. He lands what he aims at, mostly.", "#2a4a9a", 0.06f, new[] { 0.22f, 0.44f, 0.27f, 0.07f }, 0.42f, 40, 50),
        new Foe("Dame Cordelia", "The quickest lance in Stormgate. Watch her shield: it never keeps still.", "#7a2a6a", 0.09f, new[] { 0.14f, 0.40f, 0.32f, 0.14f }, 0.32f, 70, 70),
        new Foe("The Grand Champion", "Undefeated these five summers. They say he has never been unhorsed.", "#c8a030", 0.12f, new[] { 0.09f, 0.33f, 0.37f, 0.21f }, 0.24f, 150, 120) };

    public const float Boss = 0.12f, Shield = 0.36f;               // metres from the shield's centre
    public const float GreenFar = 6.0f, GreenNear = 0.4f, GoldFar = 3.6f, GoldNear = 1.4f;   // the gap between the horses' heads (m)

    public enum Timing { None, Green, Gold }
    public static Timing When(float gap) => gap <= GoldFar && gap >= GoldNear ? Timing.Gold : gap <= GreenFar && gap >= GreenNear ? Timing.Green : Timing.None;

    // your lance on his shield: how far the ring was from its centre, and when you struck
    public static int Mine(float miss, Timing when, bool braced)
    {
        if (when == Timing.None) return 0;
        int p = miss <= Boss ? 2 : miss <= Shield ? 1 : 0;
        if (p == 2 && when == Timing.Gold && !braced) p = 3;
        if (p == 2 && braced && when != Timing.Gold) p = 1;   // braced, only a well-timed blow on the boss counts for two
        return p;
    }
    public static int His(Foe f, bool braced, Random r)
    {
        double x = r.NextDouble(); int p = 0; float acc = 0f;
        for (int i = 0; i < 4; i++) { acc += f.odds[i]; if (x < acc) { p = i; break; } p = i; }
        if (braced && p > 0 && r.NextDouble() < 0.45) p--;
        return p;
    }
    public static bool Unhorsed(Foe f, int points, Random r) => points >= 3 && r.NextDouble() < f.unhorse;
    public static bool KnightUnhorsed(int hisPoints, bool braced, Random r) => hisPoints >= 3 && !braced && r.NextDouble() < 0.25;
}
