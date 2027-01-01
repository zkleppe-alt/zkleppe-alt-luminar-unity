using System.Collections.Generic;
using UnityEngine;
using S = LuminarSurfRules;

// The Surfer's Road: five things to do at each break and its contest to win, a star for each; ranks, and what the stars earn.
// It only watches the game. The same list as Web/surf/road.js (keep the two in step). A goal done is the flag
// "surf:goal:<break>:<key>"; a gift earned is "surf:road:<stars>" (the board designs and the wetsuit look for those).
public sealed class LuminarSurfRoad
{
    // need: all of these on one wave. pts, tube (s), barrels, mult, rode (to the end), flow (bottom turn, snap and cutback), hang,
    // airs, spin (half turns), both (a grab and a flip in one air), section, dragon, sig, kinds (different moves), knights (its height), secs (on his feet), metres (along the beach)
    public sealed class Goal { public string key, text; public (string what, float least)[] need; }
    static Goal G(string key, string text, params (string, float)[] need) => new Goal { key = key, text = text, need = need };
    public static readonly Dictionary<string, Goal[]> Goals = new Dictionary<string, Goal[]>
    {
        ["thornwood"] = new[] { G("rode", "Ride a wave all the way to the end", ("rode", 1)), G("flow", "Bottom turn, snap and cutback on one wave", ("flow", 1)), G("hang", "Hang five: hold TRICK on the face", ("hang", 1)), G("air", "Land an air off the lip", ("airs", 1)), G("pts", "1,500 grace on one wave", ("pts", 1500)) },
        ["saltmere"] = new[] { G("tube", "2.5 seconds in the barrel, and out", ("tube", 2.5f)), G("section", "Float a falling section, or outrun it", ("section", 1)), G("spin", "Land a 360 off the lip", ("spin", 2)), G("mult", "Build a ×3 combo", ("mult", 3)), G("pts", "3,500 grace on one wave", ("pts", 3500)) },
        ["sunfall"] = new[] { G("tube", "4 seconds in the barrel, and out", ("tube", 4)), G("dragon", "Slay the Barrel Dragon", ("dragon", 1)), G("two", "Two barrels on one wave", ("barrels", 2)), G("both", "A grab and a flip in the same air", ("both", 1)), G("pts", "5,000 grace on one wave", ("pts", 5000)) },
        ["mistral"] = new[] { G("giant", "Ride a five-knight wave to the end", ("rode", 1), ("knights", 5)), G("sig", "Throw your board's own move", ("sig", 1)), G("spin", "Land a 540 off the lip", ("spin", 3)), G("kinds", "Ten different moves on one wave", ("kinds", 10)), G("pts", "8,000 grace on one wave", ("pts", 8000)) },
        ["elimpoint"] = new[] { G("secs", "Stay up for fifty seconds", ("secs", 50)), G("far", "Ride one to the very end, four hundred metres", ("rode", 1), ("metres", 400)), G("hang", "Hang five or ten off the nose", ("hang", 1)), G("kinds", "Eight different moves on one wave", ("kinds", 8)), G("pts", "4,000 grace on one wave", ("pts", 4000)) },
        ["outerbank"] = new[] { G("giant", "Ride a six-knight wave to the end", ("rode", 1), ("knights", 6)), G("air", "Land an air on a five-knight wave", ("airs", 1), ("knights", 5)), G("tube", "3 seconds in a giant's barrel, and out", ("tube", 3), ("knights", 5)), G("both", "A grab and a flip in the same air", ("both", 1)), G("pts", "10,000 grace on one wave", ("pts", 10000)) },
    };
    static readonly (int stars, string name)[] Ranks = { (0, "Page of the Beach"), (4, "Squire of the Surf"), (9, "Knight of the Waves"), (15, "Captain of the Swell"), (24, "Legend of the Four Breaks"), (30, "Rider of the Far Swells"), (36, "Friend of Every Wave") };
    static readonly (int need, string what)[] Gifts = { (4, "a board design: Ichthys"), (9, "a board design: Tongues of Fire"), (15, "a board design: The Crown"), (24, "a wetsuit: The King's Guard"), (30, "a sail for your ship: The Rolling Swell") };
    public const int Total = 36;
    public static bool Done(string spot, string key) => LuminarStory.Flags.Contains("surf:goal:" + spot + ":" + key);
    public static bool Champ(string spot) => LuminarStory.Flags.Contains("surf:champ:" + spot);
    public static int Stars() { int n = 0; foreach (var q in Goals) { foreach (var g in q.Value) if (Done(q.Key, g.key)) n++; if (Champ(q.Key)) n++; } return n; }
    public static string Rank(int n) { string r = Ranks[0].name; foreach (var q in Ranks) if (n >= q.stars) r = q.name; return r; }
    public static (int need, string what) NextGift(int n) { foreach (var g in Gifts) if (n < g.need) return g; return (0, ""); }
    // stars earn things; done once whenever the count goes up
    public static void Give(bool loud) { int n = Stars(); foreach (var g in Gifts) if (n >= g.need && !LuminarStory.Flags.Contains("surf:road:" + g.need)) { LuminarStory.SetFlag("surf:road:" + g.need); if (loud) LuminarJournal.Toast($"{g.need} stars! {char.ToUpper(g.what[0])}{g.what.Substring(1)}"); } }
    public static string List(string spot)
    {
        var s = new System.Text.StringBuilder(); foreach (var g in Goals[spot]) s.Append(Done(spot, g.key) ? "<color=#ffd75a>★ " + g.text + "</color>\n" : "☆ " + g.text + "\n");
        s.Append(Champ(spot) ? "<color=#ffd75a>★ Win the contest</color>" : "☆ Win the contest"); return s.ToString();
    }

    // ---------- the watcher ----------
    readonly Dictionary<string, float> w = new Dictionary<string, float>(); readonly HashSet<string> seen = new HashSet<string>(); bool on, air, pair; int wave, n, from, bar0; float tube, t0, x0;
    public string Text { get; private set; }
    float V(string k) => w.TryGetValue(k, out float v) ? v : 0f;
    void Most(string k, float v) { if (v > V(k)) w[k] = v; }
    // returns the goals done this frame
    public List<Goal> Tick(S R)
    {
        var got = new List<Goal>(); if (Text == null) Text = List(R.spot.key);
        if (R.phase == S.Phase.Ride && R.wavesRidden != wave) { wave = R.wavesRidden; n = 0; on = true; w.Clear(); seen.Clear(); from = R.score; bar0 = R.barrelsMade; tube = 0f; air = pair = false; t0 = R.sessionT; x0 = R.W.CurlX; w["knights"] = Mathf.Floor(R.W.A0 / 1.8f * 2f + 0.5f) / 2f; }
        if (!on) return got; if (R.phase != S.Phase.Ride && R.phase != S.Phase.Kick) { on = false; return got; }
        if (R.combo.Count < n) n = 0;
        for (; n < R.combo.Count; n++)
        {
            var c = R.combo[n]; string k = c.kind; if (seen.Add(c.key) && k != "drop" && k != "land") w["kinds"] = V("kinds") + 1;
            if (k == "nose") w["hang"] = 1; if (k == "air") { w["airs"] = V("airs") + 1; if (int.TryParse(c.key.Substring(3), out int half)) Most("spin", half); } if (k == "section" || k == "outran") w["section"] = 1; if (c.key == "dragon") w["dragon"] = 1; if (c.key == "sig") w["sig"] = 1; if (k == "barrel") Most("tube", tube);
        }
        if (R.air != null) { air = true; pair = R.air.grabName != null && R.air.flip != null; } else { if (air && pair && R.phase == S.Phase.Ride) w["both"] = 1; air = pair = false; }
        if (seen.Contains("bottom") && seen.Contains("snap") && seen.Contains("cutback")) w["flow"] = 1; if (R.tube > 0) tube = (float)R.tube; w["secs"] = R.sessionT - t0; if (R.W != null) Most("metres", Mathf.Abs(R.W.CurlX - x0)); w["barrels"] = R.barrelsMade - bar0; Most("mult", R.Mult); Most("pts", R.score + R.Pending - from); if (R.phase == S.Phase.Kick) w["rode"] = 1;
        foreach (var g in Goals[R.spot.key])
        {
            if (Done(R.spot.key, g.key)) continue; bool ok = true; foreach (var q in g.need) if (V(q.what) < q.least) ok = false; if (!ok) continue;
            string was = Rank(Stars()); LuminarStory.SetFlag("surf:goal:" + R.spot.key + ":" + g.key); int s = Stars(); string now = Rank(s); got.Add(g);
            LuminarJournal.Toast($"★ {g.text}{(now != was ? " — you're now " + now + "!" : "")}  ({s} of {Total})"); Give(true); Text = List(R.spot.key);
        }
        return got;
    }
}
