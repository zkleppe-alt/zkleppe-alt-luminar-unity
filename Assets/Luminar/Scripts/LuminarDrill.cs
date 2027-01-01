using UnityEngine;
using R = LuminarDuelRules;

// Knights at practice: two in a ring who trade blows for ever and never hurt each other, or one working through his cuts on a straw man. They stand, cut and guard with the duel's own fighters (LuminarDuelist);
// what each does next is only a pattern, not a fight. Asleep when he's far off (with the bodies: LuminarNear).
public sealed class LuminarDrill : MonoBehaviour
{
    public LuminarRig one, two; public string oneWears = "sable", twoWears = "crimson"; public LuminarStrawMan straw;
    LuminarDuelist a, b; readonly R.Man ma = new R.Man(100), mb = new R.Man(100); float wait = 1.2f, turn, breather; bool his, struck, answered; int line = 1, bouts, blows; const float Gap = 1.78f; System.Random dice = new System.Random(11);

    void Start()
    {
        if (one == null) { enabled = false; return; } a = Make(one, oneWears, 0, "#3a4252", "#c8d0da"); if (two != null) b = Make(two, twoWears, 1, "#7a2a26", "#e0b03c"); ma.guard = mb.guard = 1;
    }
    LuminarDuelist Make(LuminarRig rig, string wears, int crest, string c1, string c2) { LuminarSuit.Dress(rig, wears); var d = new LuminarDuelist(rig, transform, new Color(0.9f, 0.94f, 1f)); d.Arm(R.Swords[0], c1, c2, R.Crests[crest]); return d; }

    void Update()
    {
        if (a == null || one == null || !one.enabled) return; float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return; var near = LuminarKnight.Main; float far = near != null ? (near.transform.position - transform.position).magnitude : 99f, loud = Mathf.Clamp01(1f - far / 26f);
        var m = his ? mb : ma; var o = his ? ma : mb; var d = his ? b : a; var e = his ? a : b;
        if (breather > 0f)
        {   // a salute, a rest, and on again
            breather -= dt; ma.st = mb.st = R.St.Ready; a.mood = breather > 1.4f ? "salute" : ""; if (b != null) b.mood = a.mood; ma.guard = mb.guard = -1; if (breather <= 0f) { ma.guard = mb.guard = 1; wait = 0.8f; }
        }
        else if (m.st == R.St.Cut)
        {
            m.t += dt; if (e != null && !answered && m.t > m.w * 0.45f) { answered = true; o.guard = m.line; }
            if (!struck && m.t >= m.w)
            {
                struck = true; blows++; d.stop = true; if (e != null) { e.jolt = 1f; e.rock = 0.12f; } if (straw != null) straw.Rock(transform.forward, m.crush ? 3.4f : 2.2f); if (loud > 0f) LuminarHuntSound.Play(straw != null ? "wood" : "shield", 0.34f * loud * loud);
            }
            if (m.t > m.w + m.rec) { m.st = R.St.Ready; m.guard = 1; d.stop = false; wait = 0.25f + (float)dice.NextDouble() * (blows % 3 == 0 ? 1.5f : 0.45f); if (b != null && blows % 2 == 0) his = !his; if (++bouts >= 14) { bouts = 0; breather = 3.4f; } }
        }
        else if ((wait -= dt) <= 0f)
        {
            int was = line; line = straw != null ? (line + 1) % 3 : dice.Next(3); if (b != null && line == was && dice.Next(2) == 0) line = (line + 1) % 3; m.st = R.St.Cut; m.t = 0; m.w = 0.62 + dice.NextDouble() * 0.25; m.rec = 0.55; m.line = line; m.crush = blows % 7 == 6; m.guard = -1; struck = answered = false; d.stop = false;
        }
        if (b != null) turn += dt * 5f * Mathf.Sin(Time.time * 0.21f); Vector3 c = transform.position, along = Quaternion.Euler(0, transform.eulerAngles.y + turn, 0) * Vector3.forward; float yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
        a.pos = c - along * (Gap / 2f); a.yaw = yaw; a.Tick(ma, dt); if (b != null) { b.pos = c + along * (Gap / 2f); b.yaw = yaw + 180f; b.Tick(mb, dt); }
    }
}
