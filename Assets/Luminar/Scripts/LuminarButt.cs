using System.Collections.Generic;
using UnityEngine;

// An archer's mark: a painted boss of straw. A shaft that strikes it is worth ten in the gold, seven in the red, five in the blue, three in the white and one in the straw, shot from ten paces off or more;
// five shafts make a score, and the best is remembered (the first score of thirty-five earns a purse).
public sealed class LuminarButt : MonoBehaviour
{
    static int shots, sum; static float last;
    public static int Best { get { foreach (var f in LuminarStory.Flags) if (f.StartsWith("butts:best=") && int.TryParse(f.Substring(11), out int n)) return n; return 0; } }
    public static int Worth(float r) => r < 0.133f ? 10 : r < 0.28f ? 7 : r < 0.42f ? 5 : r < 0.56f ? 3 : 1;
    public void Struck(Vector3 at, LuminarKnight by)
    {
        Vector3 l = transform.InverseTransformPoint(at); int n = l.z < 0f ? 0 : Worth(new Vector2(l.x, l.y).magnitude); LuminarHuntSound.Play("hit", 0.5f); if (n == 0 || by == null) return;
        if (Vector3.Distance(by.transform.position, transform.position) < 7.5f) { LuminarFx.Pop(gameObject, "too near to count", LuminarFx.Muted, false); return; }
        LuminarFx.Pop(gameObject, n.ToString(), n >= 10 ? new Color(1f, 0.85f, 0.35f) : LuminarFx.Damage, true); if (Time.time - last > 90f) shots = sum = 0; last = Time.time; shots++; sum += n; if (n == 10) LuminarHuntSound.Play("good", 0.4f);
        if (shots < 5) { LuminarJournal.Toast($"{(n == 10 ? "In the gold!" : n == 7 ? "The red." : n == 5 ? "The blue." : n == 3 ? "The white." : "Only straw.")} {sum} from {shots}."); return; }
        int best = Best, got = sum; shots = sum = 0; bool better = got > best; if (better) { LuminarStory.ClearFlags("butts:best="); LuminarStory.SetFlag("butts:best=" + got); }
        string more = better ? best > 0 ? $" Your best yet (it was {best})." : "" : $" Your best is {best}."; if (got >= 35 && !LuminarStory.Flags.Contains("butts:purse")) { LuminarStory.SetFlag("butts:purse"); LuminarProgress.AddGold(by, 40); LuminarProgress.GainXp(by, 25); more += " The Master-at-Arms tosses you a purse: 40 gold."; }
        LuminarJournal.Toast($"Five shafts: {got} of 50.{more}"); if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }
}
