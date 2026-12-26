using System.Collections.Generic;
using UnityEngine;
using R = LuminarHuntRules;

// What he's eaten, and the good it does him for a while: light feet, strength, hardiness or a keen eye. One at a time: the
// newest meal's. Meals he has cooked are carried as "meal:<dish>:<quality>" among what he carries, so they're saved with it.
public static class LuminarMeals
{
    public static string Fx { get; private set; } = ""; static float until;
    public static float Left => Mathf.Max(0f, until - Time.time);
    static bool On(string fx) => Fx == fx && Time.time < until;
    public static float Attack => On("might") ? 1.25f : 1f;
    public static float Defence => On("iron") ? 1.25f : 1f;
    public static float Crit => On("eagle") ? 0.15f : 0f;
    public static float Speed => On("swift") ? 1.15f : 1f;
    public static float Steady => On("eagle") ? 0.4f : 1f;
    public static string Word(string fx) => fx == "might" ? "Strength" : fx == "iron" ? "Hardy" : fx == "eagle" ? "Keen eye" : fx == "swift" ? "Light feet" : "";
    public static string Note(string fx) => fx == "might" ? "+25% attack" : fx == "iron" ? "+25% defence" : fx == "eagle" ? "a steadier aim, +15% critical" : fx == "swift" ? "you move faster" : "";

    public static string Id(string dish, int q) => "meal:" + dish + ":" + q;
    static bool Parse(string id, out string dish, out int q) { dish = null; q = 1; var p = id.Split(':'); if (p.Length != 3 || p[0] != "meal" || R.DishOf(p[1]) == null || !int.TryParse(p[2], out q)) return false; dish = p[1]; return true; }
    public static List<string> Carried() { var l = new List<string>(); foreach (var kv in LuminarGear.All) if (kv.Value > 0 && Parse(kv.Key, out _, out _)) l.Add(kv.Key); l.Sort(string.CompareOrdinal); return l; }
    public static string Name(string id) => Parse(id, out var d, out int q) ? R.MealName(d, q) : id;
    public static string Describe(string id)
    {
        if (!Parse(id, out var d, out int q)) return ""; var D = R.DishOf(d); int s = R.MealSeconds(d, q);
        return (D.heal > 900 && q > 0 ? "all your health" : $"+{R.MealHeal(d, q)} health") + (D.fx != "" ? $", {Note(D.fx)} for {s / 60f:0.#} min" : "");
    }
    public static string Eat(string id, LuminarKnight k)
    {
        if (k == null || LuminarGear.Count(id) <= 0 || !Parse(id, out var d, out int q)) return ""; LuminarGear.Add(id, -1); var D = R.DishOf(d); int got = k.Health.Heal(R.MealHeal(d, q));
        if (D.fx != "") { Fx = D.fx; until = Time.time + R.MealSeconds(d, q) * (1f + LuminarSkills.Sum(b => b.mealK)); LuminarProgress.Recalc(k); }
        return $"{R.MealName(d, q)}: +{got} health" + (D.fx != "" ? $", and {Note(D.fx)} for {Left / 60f:0.#} minutes." : ".");
    }
    public static void Tick(LuminarKnight k) { if (Fx == "" || Time.time < until) return; Fx = ""; if (k != null) LuminarProgress.Recalc(k); LuminarJournal.Toast("The good of that meal has worn off."); }
}
