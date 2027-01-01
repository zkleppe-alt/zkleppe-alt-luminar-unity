using UnityEngine;

// What the guardian's body needs to know of the fight (LuminarGuardianBody): what it's doing, how far through it is, and the ground its blow will take.
public sealed partial class LuminarChapelEncounter
{
    public enum Doing { Asleep, Rises, Comes, Winds, Strikes, Rests, Roars, Reels, Flies, Clings, Spits, Dives, Falls, Snuffs }
    LuminarGuardianBody look; float since; int blow;   // since: how long it has been at it; blow: which of its strokes (0 claw, 1 tail, 2 slam)
    public int Blow => blow;
    public float Since => since;
    public float Through => beat == Beat.Tell ? Mathf.Clamp01(1f - timer / Mathf.Max(0.01f, Imp ? windFor : Windup[blow])) : 0f;
    public float BlowReach => Reach[blow];
    public bool BlowRed => blow > 0;                    // it can't be turned: roll
    public bool BlowRound => blow == 1;                 // all round it, not only before it
    public Doing Now => stage == Stage.Dormant ? Doing.Asleep : stage == Stage.Intro ? Doing.Rises : stage != Stage.Fight ? Doing.Rests : style == 4 && airborne ? Doing.Flies : air != Air.No ? air == Air.Cling ? spat && airT < airFor * 0.35f + 0.9f ? Doing.Spits : Doing.Clings : air == Air.Dive ? Doing.Dives : air == Air.Fall ? Doing.Falls : air == Air.Aim && !low ? Doing.Clings : Doing.Flies : Snuffing && beat == Beat.Approach ? Doing.Snuffs : beat == Beat.Tell ? Doing.Winds : beat == Beat.Recover ? (style > 0 ? since9 : since) < (style > 0 ? 0.32f : 0.26f) ? Doing.Strikes : Doing.Rests : beat == Beat.Roar ? Doing.Roars : beat == Beat.Stagger ? Doing.Reels : Doing.Comes;

    public bool Crawls => air == Air.Cling && airT % 1f < 0.57f;
    // the Shadow Imp in its own shape, in place of the capsule the scene was built with; the rest in the artist's (LuminarGuardianForm), the Dark Paladin's reflections with him
    LuminarGuardianForm form; readonly System.Collections.Generic.List<LuminarGuardianForm> mirages = new System.Collections.Generic.List<LuminarGuardianForm>();
    void Dress()
    {
        if (style == 0) { if (look == null) look = LuminarGuardianBody.Make(this, "guard0", 2.9f); return; } if (style == 10) { Abaddon9(); return; } if (form != null || Guardian == null || style >= LuminarGuardianForm.Kinds.Length) return; var kind = LuminarGuardianForm.Kinds[style]; form = LuminarGuardianForm.Make(this, Guardian, kind);
        if (form != null && style == 8 && reflections != null) foreach (var r in reflections) { var m = LuminarGuardianForm.Make(this, r, kind, true); if (m != null) mirages.Add(m); }
    }
    int worn = -1; void Abaddon9() { int k = Mathf.Clamp(Phase - 1, 0, 2); if (worn == k || Guardian == null) return; var was = form; var now = LuminarGuardianForm.Make(this, Guardian, LuminarGuardianForm.Abaddon[k]); if (now == null) return; form = now; worn = k; if (was != null) Destroy(was.gameObject); }   // a shape for each phase
    // how far through its wind-up it is, by the clock the fight itself keeps; and what sort of blow it is
    public float Winding => beat == Beat.Tell ? Mathf.Clamp01(since9 / Mathf.Max(0.05f, since9 + Mathf.Max(0f, timer))) : 0f; float since9 => Time.time - began; float began;
    public LuminarGuardianForm.Way Wave
    {
        get
        {
            if (ring != null && style == 2 && tstate == "sink" || style == 3 && rstate == "sink") return LuminarGuardianForm.Way.Sink;
            switch (style)
            {
                case 1: return move == WMove.Ring ? LuminarGuardianForm.Way.Two : move == WMove.Charge ? LuminarGuardianForm.Way.Rush : move == WMove.Lash ? LuminarGuardianForm.Way.Cast : LuminarGuardianForm.Way.Strike;
                case 2: return tmove == TMove.Wave || tmove == TMove.Pool ? LuminarGuardianForm.Way.Two : LuminarGuardianForm.Way.Strike;
                case 3: return rmove == RMove.Charge ? LuminarGuardianForm.Way.Rush : rmove == RMove.Spikes ? LuminarGuardianForm.Way.Two : LuminarGuardianForm.Way.Strike;
                case 4: return fmove == FMove.Breath ? LuminarGuardianForm.Way.Rush : fmove == FMove.Rain ? LuminarGuardianForm.Way.Two : LuminarGuardianForm.Way.Strike;
                case 5: return frmove == FrMove.Slam || frmove == FrMove.Spread ? LuminarGuardianForm.Way.Two : frmove == FrMove.Volley ? LuminarGuardianForm.Way.Cast : LuminarGuardianForm.Way.Strike;
                case 6: return chmove == ChMove.Charge ? LuminarGuardianForm.Way.Rush : chmove == ChMove.Volley ? LuminarGuardianForm.Way.Cast : LuminarGuardianForm.Way.Two;
                case 7: return thmove == ThMove.Volley ? LuminarGuardianForm.Way.Cast : thmove == ThMove.Sword ? LuminarGuardianForm.Way.Strike : LuminarGuardianForm.Way.Two;
                case 8: return pmove == PMove.Lunge ? LuminarGuardianForm.Way.Rush : LuminarGuardianForm.Way.Strike;
                case 9: return vmove == VMove.Silence ? LuminarGuardianForm.Way.Two : vmove == VMove.Orbs ? LuminarGuardianForm.Way.Cast : LuminarGuardianForm.Way.Strike;
                case 10: return amove == AMove.Charge ? LuminarGuardianForm.Way.Rush : amove == AMove.Volley ? LuminarGuardianForm.Way.Cast : LuminarGuardianForm.Way.Two;
            }
            return LuminarGuardianForm.Way.Strike;
        }
    }
    // its next stroke: the claw at first, then the tail as well, and the slam last
    void Choose() { float r = Random.value; blow = Phase == 1 ? 0 : Phase == 2 ? (r < 0.45f ? 0 : 1) : r < 0.28f ? 0 : r < 0.62f ? 1 : 2; }
}
