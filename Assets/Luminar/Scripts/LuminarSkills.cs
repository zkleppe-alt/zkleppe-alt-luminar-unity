using System;
using UnityEngine;

// The knight's three ways (the browser's SKILL_TREE, Resources/Story/skills.json from Tools/story/export_skills.py):
// Striker (the sword), Guardian (the shield), Psalmist (the spirit): ten skills each in a row, and four side lines that grow off them; and a
// fourth, the Master-at-Arms, a line for each kind of weapon that counts only while it is in his hand (Tools/story/skills_more.json; Zak,
// Dec 2026). Two points come with every level after the first. Learned skills are story flags (skill:<id>), so the save keeps them;
// the points left are worked out from the level, less what's been spent. A respec gives them all back (the first one
// free, then 150 + 25 a level in gold).
public static class LuminarSkills
{
    [Serializable] public class Bonus
    {
        public float atk, def, maxHp, crit, critMult, openDmg, staggerK, parryMs, dmgReduce, counter, blockK, redBlock,
                     healMult, goldMult, mend, burst, regen, revive, punish, heavyK, cmdCd, petDmg,
                     petHeal, cmdPow, roar, gbreak, dive, cleanse, petGuard, wallT, wallShots, wallHeal, wallK,   // the companion's tree (pets.json)
                     dmgK, swingK, flow, execute, first, crowd, thirst, rollK, valor, bossK, fifth, guardMove, thorn, grit, safe, aegis, mealK, renew, moveK, xpK, burstR, burstReel, radiant, fullK,
                     third, reachK, chargeK, cleaveK, reelK, splash, drawK, arrowSave, pierce, shoveK, sunder, crushAll;   // the wider trees' (skills_more.json says what each is)
    }
    [Serializable] public class Node { public string id, name, desc, after, line, arm; public int tier, cost, row, col; public Bonus bonus; [NonSerialized] string key; public string Key => key ?? (key = "skill:" + id); }
    [Serializable] public class Branch { public string key, name, color, style; public Node[] nodes; }
    [Serializable] class Data { public Branch[] branches; }

    static Branch[] tree;
    public static Branch[] Tree
    {
        get
        {
            if (tree == null)
            {
                var t = Resources.Load<TextAsset>("Story/skills");
                tree = t != null ? JsonUtility.FromJson<Data>(t.text).branches : new Branch[0];
            }
            return tree;
        }
    }

    // the knight's three ways, and the companion's tree once there is a companion (LuminarCompanion)
    static Branch[] withPet;
    public static Branch[] All
    {
        get
        {
            var pet = LuminarCompanion.Current;
            if (pet == null || pet.tree == null || pet.tree.nodes == null || pet.tree.nodes.Length == 0) return Tree;
            if (withPet != null && withPet[Tree.Length] == pet.tree) return withPet;
            withPet = new Branch[Tree.Length + 1]; Tree.CopyTo(withPet, 0); withPet[Tree.Length] = pet.tree; return withPet;
        }
    }

    // every tree there is, the companions' you're not using now too (their points stay spent)
    static System.Collections.Generic.IEnumerable<Branch> Everything
    {
        get { foreach (var b in Tree) yield return b; foreach (var l in LuminarCompanion.Lines) if (l.tree != null && l.tree.nodes != null) yield return l.tree; }
    }

    public static bool Has(string id) => LuminarStory.Flags.Contains("skill:" + id);

    public static int Spent { get { int n = 0; foreach (var b in Everything) foreach (var x in b.nodes) if (Has(x.id)) n += x.cost; return n; } }
    public const int PerLevel = 2;
    public static int Points(LuminarKnight k) => k == null ? 0 : Mathf.Max(0, (k.level - 1) * PerLevel + BonusPoints - Spent);
    // points earned outside the levels: one for each flag "sp:<what>" (the surf's Golden Barrel and Narrow Way, once each)
    public static int BonusPoints { get { int n = 0; foreach (var f in LuminarStory.Flags) if (f.StartsWith("sp:")) n++; return n; } }

    // the weapon in his hand this frame, for the lines that belong to one ("bow" while his bow is out)
    static int armFrame = -1; static string arm = "sword";
    public static string Arm { get { if (armFrame == Time.frameCount) return arm; armFrame = Time.frameCount; var k = LuminarKnight.Main; arm = k != null && k.Hunt != null && k.Hunt.Out ? "bow" : k != null && k.forgeLoadout != null ? LuminarForgeRules.Kinds[(int)k.forgeLoadout.Kind].id : "sword"; return arm; } }
    public static void Rearmed() => armFrame = -1;

    // the sum of one bonus over every skill learned
    public static float Sum(Func<Bonus, float> f)
    {
        float s = 0f;
        foreach (var b in All) foreach (var x in b.nodes) if (x.bonus != null && LuminarStory.Flags.Contains(x.Key) && (string.IsNullOrEmpty(x.arm) || x.arm == Arm)) s += f(x.bonus);
        return s + LuminarCompanion.FormSum(f);   // and what the companion's form lends (a Lion: +16 attack, 6% crit)
    }

    public static Node Previous(Node n)
    {
        if (!string.IsNullOrEmpty(n.after)) { foreach (var b in All) { var a = Array.Find(b.nodes, x => x.id == n.after); if (a != null) return a; } return null; }   // a side line, from where it grows
        if (!string.IsNullOrEmpty(n.line)) return null;   // a weapon's line begins here
        foreach (var b in All) { int i = Array.IndexOf(b.nodes, n); if (i > 0) return b.nodes[i - 1]; }
        return null;
    }

    public static bool CanLearn(Node n, LuminarKnight k)
    {
        if (n == null || Has(n.id) || Points(k) < n.cost) return false;
        var prev = Previous(n);
        return prev == null || Has(prev.id);
    }

    public static bool Learn(Node n, LuminarKnight k)
    {
        if (!CanLearn(n, k)) return false;
        LuminarStory.SetFlag("skill:" + n.id);
        LuminarProgress.Recalc(k);
        return true;
    }

    public static int RespecCost(LuminarKnight k) => LuminarStory.Flags.Contains("respec:used") ? 150 + 25 * (k != null ? k.level : 1) : 0;

    public static string Respec(LuminarKnight k)
    {
        if (Spent == 0) return "Nothing to give back.";
        int cost = RespecCost(k);
        if (k.gold < cost) return $"A respec costs {cost} gold.";
        k.gold -= cost;
        LuminarStory.ClearFlags("skill:");
        LuminarStory.SetFlag("respec:used");
        LuminarProgress.Recalc(k);
        return cost > 0 ? $"Every point given back, for {cost} gold." : "Every point given back. (The first time is free.)";
    }

    // what isn't in the Unity game yet: said beside the skill
    public static string NotYet(Node n)
    {
        var b = n.bonus; if (b == null) return null;
        if ((b.cmdCd > 0 || b.petDmg > 0) && LuminarCompanion.Current == null) return "with your companion, once one walks with you";
        if (!string.IsNullOrEmpty(n.arm) && n.arm != Arm) return "counts while " + (n.arm == "bow" ? "your bow is out" : $"{(n.arm == "axe" ? "an" : "a")} {n.arm} is in your hand");
        if (b.heavyK > 0) return "a blow held back and let go (any weapon but the bow)";
        return null;
    }
}
