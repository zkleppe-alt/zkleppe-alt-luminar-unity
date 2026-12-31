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
    public Doing Now => stage == Stage.Dormant ? Doing.Asleep : stage == Stage.Intro ? Doing.Rises : stage != Stage.Fight ? Doing.Rests : air != Air.No ? air == Air.Cling ? spat && airT < airFor * 0.35f + 0.9f ? Doing.Spits : Doing.Clings : air == Air.Dive ? Doing.Dives : air == Air.Fall ? Doing.Falls : air == Air.Aim && !low ? Doing.Clings : Doing.Flies : Snuffing && beat == Beat.Approach ? Doing.Snuffs : beat == Beat.Tell ? Doing.Winds : beat == Beat.Recover ? since < 0.26f ? Doing.Strikes : Doing.Rests : beat == Beat.Roar ? Doing.Roars : beat == Beat.Stagger ? Doing.Reels : Doing.Comes;

    public bool Crawls => air == Air.Cling && airT % 1f < 0.57f;
    // the Shadow Imp in its own shape, in place of the capsule the scene was built with
    void Dress() { if (style == 0 && look == null) look = LuminarGuardianBody.Make(this, "guard0", 2.9f); }
    // its next stroke: the claw at first, then the tail as well, and the slam last
    void Choose() { float r = Random.value; blow = Phase == 1 ? 0 : Phase == 2 ? (r < 0.45f ? 0 : 1) : r < 0.28f ? 0 : r < 0.62f ? 1 : 2; }
}
