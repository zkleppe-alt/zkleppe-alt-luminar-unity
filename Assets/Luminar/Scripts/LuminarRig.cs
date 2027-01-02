using UnityEngine;

// A jointed body, and the way it moves, worked out in code each frame instead of from animation clips: idle, walk and run,
// crouch, slide, roll, jump and fall, the sword swing and the shield, hang and shimmy, climb, pull up, swim and dive,
// sit, lie down and ride. The knight's state drives it; villagers (no LuminarKnight) walk from how fast they move and
// otherwise hold their Pose. The bones are made by LuminarSceneBuilder.Rig; every bone starts with no rotation, limbs
// hang straight down from their joint, and the body faces +z.
//   Bone angles: about x, negative swings a limb forward (and leans the hips forward when positive); about z, positive
//   swings a limb toward the body's right.
public sealed class LuminarRig : MonoBehaviour
{
    public enum Pose { Stand, Sit, SitGround, Lie, Work, Ride, Surf, Paddle, Tumble, Duel }   // Ride: astride a horse (the joust's riders), lance couched under the right arm
    public Pose pose = Pose.Stand;          // villagers: what they do when they're not walking
    public float seatHeight = 0.45f;
    public bool elder;                      // a stoop and a shorter step
    public float stride = 1.6f;             // metres for one full step cycle, walking

    public GameObject staff;
    public GameObject broom, axe;
    public GameObject sword;                // put away while his hands are full or he's working           // the knight's chore tools, in his hands only while he's at it                // the Shepherd's Staff on his back, shown once he has it
    public Transform hips, spine, chest, neck, head, armL, armR, foreL, foreR, handL, handR,
                     thighL, thighR, shinL, shinR, footL, footR, cape, cape2;

    enum B { Spine, Chest, Neck, Head, ArmL, ArmR, ForeL, ForeR, HandL, HandR, ThighL, ThighR, ShinL, ShinR, FootL, FootR, Cape, Cape2, Count }
    [System.NonSerialized] Transform[] bones;
    Vector3[] cur, tgt;
    Vector3 hipsRest, hipsPos, hipsPosTgt;
    Quaternion hipsRot = Quaternion.identity, hipsRotTgt = Quaternion.identity;
    LuminarKnight knight; LuminarCarry carry;
    Vector3 lastPos, vel;
    float phase, climbPhase, swimPhase, t, sway, hipHeight;
    bool snap;

    LuminarGait gait; bool easy; float ease9;
    static readonly B[] Walks = { B.Count, B.Spine, B.Chest, B.Head, B.ArmL, B.ForeL, B.ThighL, B.ShinL, B.FootL, B.ArmR, B.ForeR, B.ThighR, B.ShinR, B.FootR };   // LuminarGait.Joints, in its order (the first is his hips)

    void Awake()
    {
        knight = GetComponent<LuminarKnight>();
        bones = new[] { spine, chest, neck, head, armL, armR, foreL, foreR, handL, handR, thighL, thighR, shinL, shinR, footL, footR, cape, cape2 };
        cur = new Vector3[(int)B.Count]; tgt = new Vector3[(int)B.Count];
        if (hips != null && legs == null) { hipsRest = hipsPos = hipsPosTgt = hips.localPosition; hipHeight = hipsRest.y; }
        lastPos = transform.position;
        sway = Random.value * 10f;
    }

    void Set(B b, float x, float y = 0f, float z = 0f) => tgt[(int)b] = new Vector3(x, y, z);
    void Add(B b, float x, float y = 0f, float z = 0f) => tgt[(int)b] += new Vector3(x, y, z);

    void LateUpdate()
    {
        if (hips == null) return;
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        t += dt;
        Vector3 p = transform.position;
        Vector3 v = (p - lastPos) / dt; lastPos = p;
        if (v.sqrMagnitude > 400f) v = Vector3.zero;                // a teleport, not a run
        if (carried) v = vel = Vector3.zero;                        // borne along: the ground goes, not his feet
        vel = Vector3.Lerp(vel, v, 1f - Mathf.Exp(-12f * dt));
        Vector3 flat = new Vector3(vel.x, 0, vel.z);
        float speed = flat.magnitude;

        for (int i = 0; i < tgt.Length; i++) tgt[i] = Vector3.zero;
        hipsPosTgt = hipsRest; hipsRotTgt = Quaternion.identity;
        float rate = 14f; snap = false;

        if (knight != null) { if (knight.Rest != null) knight.RestOn(dt); rest = knight.Rest; } else Bench();
        easy = false; if (knight != null) KnightPose(speed, dt, ref rate);
        else FolkPose(speed, dt);

        // follow the targets smoothly (the roll and the swing snap, so they stay crisp)
        float k = snap ? 1f : 1f - Mathf.Exp(-rate * dt);
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i] == null) continue;
            cur[i] = Vector3.Lerp(cur[i], tgt[i], k);
            bones[i].localRotation = Quaternion.Euler(cur[i]);
        }
        hipsPos = Vector3.Lerp(hipsPos, hipsPosTgt, k);
        hipsRot = snap ? hipsRotTgt : Quaternion.Slerp(hipsRot, hipsRotTgt, k);
        Vector3 stand = hipsPos; Quaternion facing = hipsRot;
        if (knight != null && LuminarGait.Ready)
        {
            ease9 = Mathf.MoveTowards(ease9, easy ? 1f : 0f, dt / (easy ? 0.22f : 0.10f)); if (ease9 > 0f)
            {
                if (gait == null) gait = new LuminarGait(); float u = ease9 * ease9 * (3f - 2f * ease9); gait.Pose(speed / Size, dt, knight.Crouching, thighL.localPosition, thighR.localPosition, shinL.localPosition.magnitude, footL.localPosition.magnitude, hipsRest);
                for (int i = 1; i < Walks.Length; i++) { var b = bones[(int)Walks[i]]; bool arm = Walks[i] == B.ArmL || Walks[i] == B.ArmR || Walks[i] == B.ForeL || Walks[i] == B.ForeR; if (b != null && !(arm && knight.Carrying && (knight.HandsFull || Walks[i] == B.ArmR || Walks[i] == B.ForeR))) b.localRotation = Quaternion.Slerp(b.localRotation, gait.turns[i], u); }
                stand = Vector3.Lerp(hipsPos, gait.hips, u); facing = Quaternion.Slerp(hipsRot, gait.turns[0], u);
            }
        }
        hips.localPosition = stand;
        hips.localRotation = knight != null && knight.Spin != 0f ? Quaternion.Euler(0f, knight.Spin, 0f) * facing : facing;   // the whirling cut, the leg sweep: round he goes
        if (rest != null && !rest.Walking) { rest.Pose(dt, t); hipsPos = hips.localPosition; hipsRot = hips.localRotation; }   // sitting, lying, and on the way there and back (LuminarRest)
        if (knight != null && knight.Hunt != null && knight.Hunt.Out && !knight.Traversing && handL != null && handR != null) BowArms();
        if (knight != null && knight.Mug != null && knight.Mug.InHand && armR != null && handR != null) knight.Mug.Arm(this);
        after?.Invoke();
    }
    LuminarRest rest; public Vector3 HipsRest => hipsRest; public bool afloat;   // afloat: sat astride a board (the surf), not on a seat
    void Bench()   // a villager who sits: he settles on his bench as the knight does
    {
        bool sat = pose == Pose.Sit && !afloat && seatHeight > 0.3f && thighL != null && shinL != null && footL != null && head != null && handL != null && handR != null && vel.sqrMagnitude < 0.06f; if (!sat) { rest = null; return; }
        if (rest == null || (transform.position - benchAt).sqrMagnitude > 1e-4f) { rest = new LuminarRest(this, seatHeight, sway); benchAt = transform.position; }
    }
    Vector3 benchAt;
    [System.NonSerialized] public bool carried;   // standing on something that moves (the ship: LuminarShip)
    public System.Action after;          // called once the body has settled this frame (the joust's shield and lance: LuminarJoust)
    public bool grips;                   // a rider with a shield and a lance: his fists stay closed (LuminarBody)
    public float rideLean, flail;        // the joust: leaning into the charge (or rocked back by a blow), degrees; and how wildly he throws his limbs as he falls

    // ---------- the knight ----------

    void KnightPose(float speed, float dt, ref float rate)
    {
        var mv = knight.Move;
        bool sweeping = mv == LuminarKnight.Moves.Work && knight.Working == LuminarKnight.Chores.Sweep, chopping = mv == LuminarKnight.Moves.Work && knight.Working == LuminarKnight.Chores.Chop;
        bool bowOut = knight.Hunt != null && knight.Hunt.Out;
        if (carry == null) carry = knight.GetComponent<LuminarCarry>(); bool stowed = carry != null && carry.enabled && !carry.InHand, music = LuminarLyre.IsOut || LuminarShip.HandsFull; bool lying = mv == LuminarKnight.Moves.Lie && (knight.Rest == null || knight.Rest.V > 0.04f), swordOut = knight.Mug != null && knight.Mug.InHand && !stowed ? false : stowed ? !lying : !music && knight.Rest == null && !knight.Carrying && mv != LuminarKnight.Moves.Work && !bowOut && !LuminarCampfire.IsOpen;
        if (sword != null && sword.activeSelf != swordOut) sword.SetActive(swordOut);
        if (broom != null && broom.activeSelf != sweeping) broom.SetActive(sweeping);
        if (axe != null && axe.activeSelf != chopping) axe.SetActive(chopping);
        if (mv == LuminarKnight.Moves.Work) { WorkPose(knight.Working); rate = 18f; return; }
        if (LuminarLyre.IsOut && mv == LuminarKnight.Moves.Free && speed < 0.2f) { Idle(); float s9 = Mathf.Sin(t * 1.1f); Set(B.Spine, 2f, -5.5f + 1.5f * s9); Set(B.Chest, 3.5f, -4.5f + 1.5f * s9, 0.8f * s9); Set(B.Head, 14f + 1.5f * Mathf.Sin(t * 0.7f), -12f + 2f * s9, -3f); return; }   // playing: his head bent to the strings; his arms come after (LuminarLyre)
        if (knight.Rest != null) { if (!knight.Rest.Walking) { Idle(); Set(B.Cape, -4f); return; } Locomotion(speed, dt, false); easy = true; CapeFollow(speed); return; }
        if (mv == LuminarKnight.Moves.Lie) { LiePose(); return; }
        if (mv == LuminarKnight.Moves.Sit) { SitPose(knight.SeatHeight); return; }
        if (mv == LuminarKnight.Moves.Ride) { RidePose(); return; }
        if (mv == LuminarKnight.Moves.Hang) { HangPose(speed); return; }
        if (mv == LuminarKnight.Moves.Climb) { ClimbPose(dt); return; }
        if (mv == LuminarKnight.Moves.Mantle) { MantlePose(); rate = 20f; return; }
        if (mv == LuminarKnight.Moves.Swim) { SwimPose(speed, dt, knight.Underwater); return; }

        if (staff != null && staff.activeSelf != knight.HasStaff) staff.SetActive(knight.HasStaff);
        if (knight.Vaulting)   // up on the pole: arms high, legs swung through
        {
            hipsRotTgt = Quaternion.Euler(-15f, 0, 0);
            Set(B.ArmL, -165f, 0f, 10f); Set(B.ArmR, -165f, 0f, -10f); Set(B.ForeL, -10f); Set(B.ForeR, -10f);
            Set(B.ThighL, -70f); Set(B.ThighR, -55f); Set(B.ShinL, 60f); Set(B.ShinR, 75f);
            CapeFollow(9f); rate = 18f; return;
        }
        float roll = knight.RollT;
        if (roll >= 0f) { RollPose(roll); return; }
        if (knight.IsSliding) { SlidePose(); rate = 20f; }
        else if (!knight.Grounded && Mathf.Abs(knight.VerticalSpeed) > 1.2f) AirPose(knight.VerticalSpeed);
        else if (knight.Crouching) CrouchPose(speed, dt);
        else Locomotion(speed, dt, knight.Sprinting);
        easy = !knight.IsSliding && (knight.Grounded || Mathf.Abs(knight.VerticalSpeed) <= 1.2f) && knight.SwingT < 0f && !(bowOut && knight.Hunt.Aim > 0.01f);   // simply on his feet: the animator's movements (LuminarGait)

        // the arms over whatever the legs are doing: the sword and the shield
        if (!stowed) Set(B.ForeR, -18f);                                         // the sword held ready
        float s = knight.SwingT;
        var kind = LuminarSwing.Of(knight.WeaponId); if (s >= 0f && kind != null)   // his body behind the blow (LuminarSwing); LuminarGrip has the arms
        {
            float u = knight.BlowTime, at = knight.BlowAt, sw = knight.BlowSwing, stand = 1f - Mathf.Clamp01((speed - 1f) / 2f); var bl = kind.Of(knight.PoseId); var bd = knight.Straight ? LuminarSwing.BodyOf(bl, kind.heft, 0.62f * at + u, 1.62f * at, sw + 0.62f * at, false) : LuminarSwing.BodyOf(bl, kind.heft, u, at, sw, knight.Charging);
            Add(B.Spine, bd.lean, bd.twist * 0.55f, 0f); Add(B.Chest, bd.lean * 0.3f, bd.twist * 0.45f, 0f); Add(B.Head, -bd.lean * 0.8f, -(bd.twist + bd.hips) * 0.7f, 0f); hipsRotTgt = hipsRotTgt * Quaternion.Euler(0, bd.hips, 0);
            if (!knight.Crouching && knight.Grounded && stand > 0f) 
            {   // both feet on the ground, however far he steps and drops
                var lg = LuminarSwing.Legs(bd.drop, bd.step, shinL.localPosition.magnitude, footL.localPosition.magnitude); float on = stand * Mathf.Clamp01(bd.step * 8f + bd.drop * 40f), side = -bd.hips * 0.7f; hipsPosTgt.y += lg.hips * on + knight.Hop;
                void Leg(B t, B s, B f, float[] q) { tgt[(int)t] = Vector3.Lerp(tgt[(int)t], new Vector3(q[0], side, 0f), on); tgt[(int)s] = Vector3.Lerp(tgt[(int)s], new Vector3(q[1], 0f, 0f), on); tgt[(int)f] = Vector3.Lerp(tgt[(int)f], new Vector3(q[2], 0f, 0f), on); }
                Leg(B.ThighL, B.ShinL, B.FootL, lg.left); Leg(B.ThighR, B.ShinR, B.FootR, lg.right);
            }
            rate = 30f;
        }
        if (carry != null && carry.Twist.sqrMagnitude > 0f) { Add(B.Spine, carry.Twist.x * 0.6f, carry.Twist.y * 0.5f, 0f); Add(B.Chest, carry.Twist.x * 0.4f, carry.Twist.y * 0.5f, 0f); }
        if (knight.Guarding && !knight.TwoHanded) { Set(B.ArmL, -78f, 0f, 30f); Set(B.ForeL, -75f, 0f, 0f); }
        if (knight.Carrying && !knight.HandsFull) { Set(B.ArmR, -30f, 0f, -8f); Set(B.ForeR, -70f); }   // (a torch, a skull: LuminarHands puts his hand where it goes)
        else if (knight.Carrying)   // both hands under it, held out in front
        { Set(B.ArmL, -72f, 0f, 14f); Set(B.ArmR, -72f, 0f, -14f); Set(B.ForeL, -38f, 0f, 10f); Set(B.ForeR, -38f, 0f, -10f); Add(B.Spine, -4f); }
        CapeFollow(speed);
        if (bowOut && knight.Hunt.Aim > 0.01f)   // side on to the mark: the hips turn, the head turns back along the arrow
        {
            float a = knight.Hunt.Aim, turn = 54f * a; hipsRotTgt = hipsRotTgt * Quaternion.Euler(0, turn, 0); tgt[(int)B.Spine] *= 1f - 0.6f * a; Set(B.Head, Mathf.Lerp(tgt[(int)B.Head].x, Mathf.Asin(-knight.Hunt.AimDirection.y) * Mathf.Rad2Deg * 0.7f, a), -turn * 0.95f, 0f);
        }
    }

    // longer (or shorter) in the leg than he was built: k times, so his hips stand that much higher (LuminarSuit)
    public float Lift { get; private set; } float leg = 1f; [System.NonSerialized] Vector3[] legs;
    public void Lengthen(float k, float lift)
    {
        if (hips == null || shinL == null || footL == null) return; if (legs == null || legs.Length < 5) legs = new[] { shinL.localPosition, footL.localPosition, shinR.localPosition, footR.localPosition, bones == null ? hips.localPosition : hipsRest };
        shinL.localPosition = legs[0] * k; footL.localPosition = legs[1] * k; shinR.localPosition = legs[2] * k; footR.localPosition = legs[3] * k; float was = Lift; Lift = lift; leg = k; hipsRest = legs[4] + new Vector3(0f, lift, 0f); hipHeight = hipsRest.y; hipsPos.y += lift - was; if (bones == null) { hips.localPosition = hipsRest; hipsPos = hipsRest; }
    }

    public void Settle() { if (hips != null) hipsRest = hipsPos = hipsPosTgt = hips.localPosition; }   // his joints were moved: this is how he stands now

    public float HipDrop => hips == null ? 0f : hips.localPosition.y - hipsRest.y;
    public Vector3 Nock { get; private set; }   // where his right hand draws to (LuminarGrip)

    // the bow in his left hand and the string in his right, worked out after everything else has settled
    void BowArms()
    {
        var hunt = knight.Hunt; float a = hunt.Aim; Vector3 dir = hunt.AimDirection, side = Vector3.Cross(Vector3.up, dir).normalized;   // side: his right
        if (a <= 0.02f) { hunt.Hold(handL.position, transform.rotation * Quaternion.Euler(60f, 8f, 0f)); return; }
        Vector3 neck = (armL.position + armR.position) * 0.5f + Vector3.up * 0.10f, bow = Vector3.Lerp(handL.position, neck + dir * 0.68f + side * 0.05f, a); Reach(armL, foreL, handL, bow, Vector3.down - side * 0.6f);
        Vector3 grip = handL.position + dir * 0.05f, nock = grip + dir * hunt.NockBack; if (hunt.Between) nock += side * 0.12f - dir * 0.12f; Nock = nock; Reach(armR, foreR, handR, Vector3.Lerp(handR.position, nock, a), side + Vector3.up * 0.25f - dir * 0.7f);
        hunt.Hold(grip, Quaternion.Slerp(transform.rotation * Quaternion.Euler(60f, 8f, 0f), Quaternion.LookRotation(dir, Vector3.up + side * 0.16f), Mathf.Clamp01(a * 1.6f)));
    }
    // bend a limb so its end comes to a point, the elbow out toward the pole
    internal static void Reach(Transform up, Transform low, Transform end, Vector3 to, Vector3 pole)
    {
        Vector3 s = up.position, d = to - s; float a = (low.position - s).magnitude, b = (end.position - low.position).magnitude, L = Mathf.Clamp(d.magnitude, 0.05f, (a + b) * 0.998f); d.Normalize();
        float c = Mathf.Clamp((a * a + L * L - b * b) / (2f * a * L), -1f, 1f), h = a * Mathf.Sqrt(1f - c * c); Vector3 pp = (pole - d * Vector3.Dot(pole, d)).normalized, e = s + d * (a * c) + pp * h;
        up.rotation = Quaternion.FromToRotation(low.position - s, e - s) * up.rotation; low.rotation = Quaternion.FromToRotation(end.position - low.position, s + d * L - low.position) * low.rotation;
    }

    // ---------- villagers ----------

    void FolkPose(float speed, float dt)
    {
        if (pose == Pose.Ride) { RideFolk(); return; }
        if (pose == Pose.Tumble) { TumbleFolk(); return; }
        if (pose == Pose.Duel) { DuelFolk(speed); return; }
        if (pose == Pose.Surf) { SurfFolk(); return; }
        if (pose == Pose.Paddle) { PaddleFolk(); return; }
        if (speed > 0.25f) { Locomotion(speed, dt, false); CapeFollow(speed); return; }
        switch (pose)
        {
            case Pose.Sit: SitPose(seatHeight); break;
            case Pose.SitGround: SitPose(0f); break;
            case Pose.Lie: LiePose(); break;
            case Pose.Work:
            {
                Idle();
                float w = Mathf.Sin(t * 3.2f + sway);                   // working at something: the right arm going
                Set(B.ArmR, -55f + 30f * w, 0f, 8f); Set(B.ForeR, -60f + 20f * w);
                Set(B.ArmL, -40f, 0f, -6f); Set(B.ForeL, -50f);
                Add(B.Spine, 14f); Add(B.Head, 12f);
                break;
            }
            default: Idle(); break;
        }
    }

    // ---------- the poses ----------

    void Idle()
    {
        float b = Mathf.Sin(t * 1.7f + sway);
        Set(B.Chest, 1.5f * b); Set(B.Spine, elder ? 14f : 0f);
        Set(B.ArmL, 3f, 0f, -4f - b); Set(B.ArmR, 3f, 0f, 4f + b);
        Set(B.ForeL, -8f); Set(B.ForeR, -8f);
        Set(B.Head, elder ? -10f : 0f, 18f * Mathf.Sin(t * 0.37f + sway) * Mathf.Sin(t * 0.13f + sway * 2f), 0f);
        Set(B.ShinL, 2f); Set(B.ShinR, 2f);
        hipsPosTgt = hipsRest + new Vector3(0, -0.005f * (1f + b), 0);
    }

    void Locomotion(float speed, float dt, bool sprinting)
    {
        if (speed < 0.15f) { Idle(); return; }
        float run = Mathf.Clamp01((speed - 3.8f) / 1.6f);           // walking pace up to about 3.6 m/s, running past it
        float len = Mathf.Lerp(stride * (elder ? 0.8f : 1f), stride * 1.6f, run);
        phase = (phase + speed * dt / len) % 1f;
        float a = phase * Mathf.PI * 2f, s = Mathf.Sin(a), c = Mathf.Cos(a);
        float amp = Mathf.Lerp(Mathf.Lerp(8f, 30f, Mathf.Clamp01(speed / 2.5f)), 46f, run) * (elder ? 0.7f : 1f);
        float knee = Mathf.Lerp(38f, 85f, run);
        Set(B.ThighL, -amp * s); Set(B.ThighR, amp * s);
        Set(B.ShinL, 6f + knee * Mathf.Max(0f, c)); Set(B.ShinR, 6f + knee * Mathf.Max(0f, -c));
        Set(B.FootL, amp * s * 0.4f - 8f * Mathf.Max(0f, c)); Set(B.FootR, -amp * s * 0.4f - 8f * Mathf.Max(0f, -c));
        float arm = amp * Mathf.Lerp(0.75f, 1.1f, run);
        Set(B.ArmL, arm * s, 0f, -5f); Set(B.ArmR, -arm * s, 0f, 5f);
        Set(B.ForeL, -Mathf.Lerp(15f, 80f, run)); Set(B.ForeR, -Mathf.Lerp(15f, 80f, run));
        Set(B.Spine, Mathf.Lerp(3f, 12f, run) + (elder ? 14f : 0f), 6f * s * (1f - run), 0f);
        Set(B.Chest, 0f, -8f * s, 0f);
        Set(B.Head, elder ? -10f : -Mathf.Lerp(2f, 8f, run));
        float bob = Mathf.Lerp(0.035f, 0.07f, run);
        hipsPosTgt = hipsRest + new Vector3(0, -bob * (1f - Mathf.Abs(c)) + bob * 0.5f, 0);
        hipsRotTgt = Quaternion.Euler(0, 5f * s, 2.5f * c * (1f - run));
    }

    void CrouchPose(float speed, float dt)
    {
        float a = 0f;
        if (speed > 0.15f) { phase = (phase + speed * dt / 0.9f) % 1f; a = phase * Mathf.PI * 2f; }
        float s = speed > 0.15f ? Mathf.Sin(a) : 0f, c = speed > 0.15f ? Mathf.Cos(a) : 0f;
        hipsPosTgt = hipsRest + new Vector3(0, -0.4f * leg, 0);
        Set(B.Spine, 22f); Set(B.Head, -18f);
        Set(B.ThighL, -62f - 18f * s); Set(B.ThighR, -62f + 18f * s);
        Set(B.ShinL, 100f + 15f * Mathf.Max(0f, c)); Set(B.ShinR, 100f + 15f * Mathf.Max(0f, -c));
        Set(B.FootL, -35f); Set(B.FootR, -35f);
        Set(B.ArmL, -25f + 12f * s, 0f, -8f); Set(B.ArmR, -25f - 12f * s, 0f, 8f);
        Set(B.ForeL, -40f); Set(B.ForeR, -40f);
    }

    void SlidePose()
    {
        hipsPosTgt = hipsRest + new Vector3(0, -0.58f * leg, 0);
        hipsRotTgt = Quaternion.Euler(-28f, 0, 0);
        Set(B.ThighL, -78f); Set(B.ShinL, 4f); Set(B.FootL, 10f);
        Set(B.ThighR, -10f, 0f, 10f); Set(B.ShinR, 120f);
        Set(B.ArmL, 25f, 0f, -45f); Set(B.ArmR, 25f, 0f, 45f);
        Set(B.Spine, 6f); Set(B.Head, 18f);
    }

    void RollPose(float u)
    {
        float e = u * u * (3f - 2f * u);
        hipsPosTgt = hipsRest + new Vector3(0, -0.45f * leg, 0);
        hipsRotTgt = Quaternion.Euler(360f * e, 0, 0);
        float tuck = Mathf.Sin(Mathf.PI * u);
        Set(B.ThighL, -110f * tuck); Set(B.ThighR, -110f * tuck);
        Set(B.ShinL, 125f * tuck); Set(B.ShinR, 125f * tuck);
        Set(B.Spine, 35f * tuck); Set(B.Head, 30f * tuck);
        Set(B.ArmL, -80f * tuck); Set(B.ArmR, -80f * tuck);
        Set(B.ForeL, -90f * tuck); Set(B.ForeR, -90f * tuck);
        snap = true;
    }

    void AirPose(float vy)
    {
        float up = Mathf.Clamp01(vy / 6f), down = Mathf.Clamp01(-vy / 8f);
        Set(B.ThighL, Mathf.Lerp(-25f, -45f, up)); Set(B.ShinL, Mathf.Lerp(30f, 70f, up));
        Set(B.ThighR, Mathf.Lerp(5f, 12f, up)); Set(B.ShinR, Mathf.Lerp(25f, 55f, up));
        Set(B.ArmL, -20f - 40f * down, 0f, -25f - 35f * down); Set(B.ArmR, -20f - 40f * down, 0f, 25f + 35f * down);
        Set(B.ForeL, -25f); Set(B.ForeR, -25f);
        Set(B.Spine, 6f * up - 4f * down);
    }

    float Size => Mathf.Max(0.1f, transform.lossyScale.y);   // how big he stands: ledges, seats and saddles stay the size they are
    void HangPose(float speed)
    {
        float s = Mathf.Sin(t * 9f) * Mathf.Clamp01(speed / 1.2f);   // hand over hand along the ledge
        hipsPosTgt = hipsRest - new Vector3(0, Lift - 2.2f * (1f / Size - 1f), 0);            // his hands on the ledge, however long his legs
        Set(B.ArmL, -176f, 0f, 8f + 10f * s); Set(B.ArmR, -176f, 0f, -8f + 10f * s);
        Set(B.ForeL, -6f); Set(B.ForeR, -6f);
        Set(B.HandL, -10f); Set(B.HandR, -10f);
        float dangle = Mathf.Sin(t * 1.9f + sway) * 4f;
        Set(B.ThighL, -6f + dangle, 0f, -4f * s); Set(B.ThighR, -2f - dangle, 0f, -4f * s);
        Set(B.ShinL, 16f); Set(B.ShinR, 10f);
        Set(B.FootL, 20f); Set(B.FootR, 20f);
        Set(B.Head, 20f);
        CapeFollow(0f);
    }

    void ClimbPose(float dt)
    {
        climbPhase += vel.magnitude * dt / 0.9f;
        float s = Mathf.Sin(climbPhase * Mathf.PI * 2f);
        Set(B.ArmL, -150f + 28f * s, 0f, 10f); Set(B.ArmR, -150f - 28f * s, 0f, -10f);
        Set(B.ForeL, -40f - 20f * Mathf.Max(0f, s)); Set(B.ForeR, -40f - 20f * Mathf.Max(0f, -s));
        Set(B.ThighL, -45f - 28f * s); Set(B.ThighR, -45f + 28f * s);
        Set(B.ShinL, 75f + 20f * s); Set(B.ShinR, 75f - 20f * s);
        Set(B.FootL, -25f); Set(B.FootR, -25f);
        Set(B.Head, 14f);
        hipsPosTgt = hipsRest + new Vector3(0, 0, 0.05f);
        CapeFollow(0f);
    }

    void MantlePose()
    {
        hipsPosTgt = hipsRest + new Vector3(0, -0.2f, 0);
        hipsRotTgt = Quaternion.Euler(28f, 0, 0);
        Set(B.ArmL, -60f, 0f, -10f); Set(B.ArmR, -60f, 0f, 10f);
        Set(B.ForeL, -35f); Set(B.ForeR, -35f);
        Set(B.ThighL, -85f); Set(B.ShinL, 110f);
        Set(B.ThighR, -30f); Set(B.ShinR, 70f);
    }

    void SwimPose(float speed, float dt, bool under)
    {
        swimPhase += dt * (0.55f + speed * 0.35f);
        float a = swimPhase * Mathf.PI * 2f, s = Mathf.Sin(a), c = Mathf.Cos(a);
        hipsRotTgt = Quaternion.Euler(under ? 84f : 72f, 0, 0);
        hipsPosTgt = hipsRest + new Vector3(0, under ? 0.1f : 0.28f, 0);
        // breaststroke: reach forward, sweep out and back, then the frog kick
        Set(B.ArmL, -160f + 45f * Mathf.Max(0f, s), 0f, -15f - 55f * Mathf.Max(0f, s));
        Set(B.ArmR, -160f + 45f * Mathf.Max(0f, s), 0f, 15f + 55f * Mathf.Max(0f, s));
        Set(B.ForeL, -20f - 60f * Mathf.Max(0f, c)); Set(B.ForeR, -20f - 60f * Mathf.Max(0f, c));
        Set(B.ThighL, -25f * Mathf.Max(0f, -s), 0f, -18f * Mathf.Max(0f, -c)); Set(B.ThighR, -25f * Mathf.Max(0f, -s), 0f, 18f * Mathf.Max(0f, -c));
        Set(B.ShinL, 80f * Mathf.Max(0f, -s)); Set(B.ShinR, 80f * Mathf.Max(0f, -s));
        Set(B.FootL, 40f); Set(B.FootR, 40f);
        Set(B.Head, under ? -10f : -55f);                           // at the surface, head up out of the water
        Set(B.Cape, 70f); Set(B.Cape2, 10f);
    }

    void SitPose(float seat)
    {
        bool ground = seat < 0.1f;
        if (ground)
        {
            hipsPosTgt = new Vector3(hipsRest.x, 0.16f, hipsRest.z - 0.05f);
            Set(B.ThighL, -70f, 0f, -22f); Set(B.ThighR, -70f, 0f, 22f);
            Set(B.ShinL, 115f, 0f, 0f); Set(B.ShinR, 115f, 0f, 0f);
            Set(B.ArmL, -30f, 0f, -12f); Set(B.ArmR, -30f, 0f, 12f);
            Set(B.ForeL, -50f); Set(B.ForeR, -50f);
            Set(B.Spine, 8f);
        }
        else
        {
            hipsPosTgt = new Vector3(hipsRest.x, seat / Size + 0.06f, hipsRest.z - 0.06f);
            Set(B.ThighL, -86f, 0f, -4f); Set(B.ThighR, -86f, 0f, 4f);
            Set(B.ShinL, 84f); Set(B.ShinR, 84f);
            Set(B.ArmL, -38f, 0f, -6f); Set(B.ArmR, -38f, 0f, 6f);
            Set(B.ForeL, -45f); Set(B.ForeR, -45f);
            Set(B.Spine, elder ? 12f : 2f);
        }
        float b = Mathf.Sin(t * 1.5f + sway);
        Add(B.Chest, 1.2f * b);
        Set(B.Head, 4f, 15f * Mathf.Sin(t * 0.3f + sway), 0f);
        Set(B.Cape, -6f);
    }

    void LiePose()
    {
        // on his back, along +z from the feet: the hips laid flat, face to the sky
        hipsRotTgt = Quaternion.Euler(0, 180f, 0) * Quaternion.Euler(-90f, 0, 0);
        hipsPosTgt = new Vector3(0, 0.14f, hipsRest.y);
        Set(B.ArmL, 4f, 0f, -10f); Set(B.ArmR, 4f, 0f, 10f);
        Set(B.ForeL, -20f); Set(B.ForeR, -20f);
        Set(B.ShinL, 4f); Set(B.ShinR, 4f);
        Set(B.FootL, -30f); Set(B.FootR, -30f);
        Set(B.Chest, 1.5f * Mathf.Sin(t * 1.1f));
        Set(B.Head, 8f);
        Set(B.Cape, 0f);
    }

    void RidePose()
    {
        float bob = 0f;
        var steed = knight.Steed;
        if (steed != null) bob = steed.Bob;
        hipsPosTgt = new Vector3(hipsRest.x, (0.46f + bob * 0.5f) / Size, hipsRest.z);
        Set(B.ThighL, -58f, 0f, -28f); Set(B.ThighR, -58f, 0f, 28f);
        Set(B.ShinL, 62f, 0f, 6f); Set(B.ShinR, 62f, 0f, -6f);
        Set(B.FootL, -10f); Set(B.FootR, -10f);
        Set(B.ArmL, -42f, 0f, -4f); Set(B.ArmR, -42f, 0f, 4f);        // reins in both hands
        Set(B.ForeL, -48f, 0f, 14f); Set(B.ForeR, -48f, 0f, -14f);
        Set(B.Spine, 6f + bob * 40f);
        CapeFollow(steed != null ? steed.Speed : 0f);
    }

    // a rider in the lists: astride, reins in the left hand, the lance couched under the right arm; the body leans in as it goes
    public float rideBob;
    void RideFolk()
    {
        hipsPosTgt = new Vector3(hipsRest.x, 0.46f + rideBob * 0.5f, hipsRest.z);
        Set(B.ThighL, -58f, 0f, -28f); Set(B.ThighR, -58f, 0f, 28f);
        Set(B.ShinL, 62f, 0f, 6f); Set(B.ShinR, 62f, 0f, -6f);
        Set(B.FootL, -10f); Set(B.FootR, -10f);
        Set(B.ArmL, -42f, 0f, -4f); Set(B.ForeL, -48f, 0f, 14f);       // the reins
        Set(B.ArmR, -14f, 0f, 22f); Set(B.ForeR, -78f, 0f, -10f);      // the lance, couched
        Set(B.Spine, 10f + rideBob * 40f + rideLean); Set(B.Head, -rideLean * 0.6f);
        CapeFollow(10f);
    }
    void TumbleFolk()   // thrown from the saddle (LuminarJoust turns the whole of him over): arms and legs every way, then still
    {
        float f = flail, s = Mathf.Sin(t * 13f) * 22f * f; hipsPosTgt = hipsRest;
        Set(B.ArmL, -60f * f, 0f, -30f - s); Set(B.ArmR, -60f * f, 0f, 30f - s); Set(B.ForeL, -25f); Set(B.ForeR, -25f); Set(B.Spine, -10f * f);
        Set(B.ThighL, -30f * f - 6f + s, 0f, -10f); Set(B.ThighR, -46f * f - 14f - s, 0f, 10f); Set(B.ShinL, 40f * f + 10f); Set(B.ShinR, 50f * f + 24f);
    }

    // sword in hand in the ring: only the trunk is set here; LuminarDuelist plants the feet and carries the arms (after)
    [System.NonSerialized] public float duelLean, duelTwist, duelCrouch, duelNod;   // degrees forward; degrees, his left +; metres; degrees the head is knocked back
    void DuelFolk(float speed)
    {
        float turn = -duelTwist; hipsPosTgt = hipsRest + new Vector3(0, -duelCrouch, 0); hipsRotTgt = Quaternion.Euler(duelLean * 0.2f, 14f + turn * 0.25f, 0);
        Set(B.Spine, duelLean * 0.45f, -8f + turn * 0.4f); Set(B.Chest, duelLean * 0.35f, -6f + turn * 0.35f); Set(B.Head, -duelLean * 0.8f - duelNod, -turn * 0.85f); CapeFollow(speed); snap = true;
    }

    // on a surfboard: side-on, knees bent, arms out for balance (crouch deepens it: stalling, in the barrel); and lying on
    // the board paddling, arms going round
    public float surfCrouch, surfSlash; public bool slashLeft;   // surfSlash: the sword run through the wall of the barrel, in his back hand
    public string surfMove = ""; public float surfMoveK;   // his board's signature (LuminarSurf), and how far through its pose he is (0..1)
    void SurfFolk()
    {
        float c = Mathf.Clamp01(surfCrouch);
        hipsPosTgt = new Vector3(hipsRest.x, hipsRest.y - 0.12f - 0.18f * c, hipsRest.z);
        Set(B.ThighL, -30f - 35f * c, 0f, -18f); Set(B.ThighR, -30f - 35f * c, 0f, 18f);
        Set(B.ShinL, 45f + 50f * c); Set(B.ShinR, 45f + 50f * c);
        Set(B.FootL, -12f); Set(B.FootR, -12f);
        Set(B.ArmL, -10f, 0f, -70f + 10f * Mathf.Sin(t * 2f)); Set(B.ArmR, -10f, 0f, 70f + 10f * Mathf.Sin(t * 2.3f));
        Set(B.ForeL, -15f); Set(B.ForeR, -15f);
        Set(B.Spine, 14f + 18f * c); Set(B.Head, -10f - 10f * c);
        if (surfSlash > 0f)
        {
            float k = surfSlash, sw = 3f * Mathf.Sin(t * 9f);
            Vector3 back = new Vector3(-3f + sw, 0f, 29f), backF = new Vector3(-69f + sw, 0f, 0f), lead = new Vector3(-52f, 0f, 32f), leadF = new Vector3(-14f, 0f, 0f);
            Vector3 armL = slashLeft ? back : lead, foreL = slashLeft ? backF : leadF, armR = slashLeft ? lead : back, foreR = slashLeft ? leadF : backF;
            Set(B.ArmL, Mathf.Lerp(-10f, armL.x, k), 0f, Mathf.Lerp(-70f, -armL.z, k)); Set(B.ArmR, Mathf.Lerp(-10f, armR.x, k), 0f, Mathf.Lerp(70f, armR.z, k));
            Set(B.ForeL, Mathf.Lerp(-15f, foreL.x, k)); Set(B.ForeR, Mathf.Lerp(-15f, foreR.x, k));
        }
        switch (surfMove)
        {
            case "pilgrim":   // down on one knee, both hands on the hilt of his planted sword, head bowed
                hipsPosTgt = new Vector3(hipsRest.x, hipsRest.y * 0.53f, hipsRest.z);
                Set(B.ThighL, -86f, 0f, -7f); Set(B.ShinL, 86f); Set(B.FootL, 0f); Set(B.ThighR, 7f, 0f, 6f); Set(B.ShinR, 80f); Set(B.FootR, 29f);
                Set(B.Spine, 14f); Set(B.Head, 24f); Set(B.ArmL, -43f, 0f, 17f); Set(B.ArmR, -43f, 0f, -17f); Set(B.ForeL, -36f); Set(B.ForeR, -36f); Set(B.HandR, 65f); break;
            case "squire":    // his sword to heaven, the other arm out
                Set(B.ArmR, -169f, 0f, 7f); Set(B.ForeR, -3f); Set(B.ArmL, -11f, 0f, -72f); Set(B.ForeL, -11f); Set(B.Head, -26f); Set(B.Spine, 0f); break;
            case "goliath":   // both hands up over his head, and down
            {
                float up = Mathf.Lerp(-158f, -43f, surfMoveK * surfMoveK); Set(B.ArmL, up, 0f, 16f); Set(B.ArmR, up, 0f, -16f); Set(B.ForeL, -17f); Set(B.ForeR, -17f); Set(B.Spine, -14f + 34f * surfMoveK); break;
            }
            case "jonah":     // ten toes over, arching back, arms flung wide
                Set(B.Spine, 14f - 34f * surfMoveK); Set(B.Head, -10f - 22f * surfMoveK); Set(B.ArmL, 20f, 0f, -100f); Set(B.ArmR, 20f, 0f, 100f); Set(B.ForeL, -6f); Set(B.ForeR, -6f); break;
            case "loaves":    // spinning, arms wide
                Set(B.ArmL, -17f, 0f, -86f); Set(B.ArmR, -17f, 0f, 86f); Set(B.ForeL, -6f); Set(B.ForeR, -6f); break;
        }
        CapeFollow(6f);
    }
    void PaddleFolk()   // (the surf lays the whole body face down on the board; here the arms go round, the legs lie straight)
    {
        hipsPosTgt = hipsRest;
        Set(B.ThighL, 0f, 0f, -4f); Set(B.ThighR, 0f, 0f, 4f); Set(B.ShinL, 8f); Set(B.ShinR, 8f); Set(B.FootL, 40f); Set(B.FootR, 40f);
        float a = t * 5f;
        Set(B.ArmL, -90f + 80f * Mathf.Sin(a), 0f, -12f); Set(B.ArmR, -90f - 80f * Mathf.Sin(a), 0f, 12f);
        Set(B.ForeL, -10f); Set(B.ForeR, -10f); Set(B.Spine, -12f); Set(B.Head, -30f);
    }

    void CapeFollow(float speed)
    {
        float fall = knight != null && !knight.Grounded ? Mathf.Clamp(-knight.VerticalSpeed * 4f, 0f, 40f) : 0f;
        float lift = Mathf.Clamp(6f + speed * 7f + fall, 0f, 75f) + 2f * Mathf.Sin(t * 2.3f + sway);
        Set(B.Cape, lift); Set(B.Cape2, lift * 0.35f);
    }

    void WorkPose(LuminarKnight.Chores how)
    {
        float s = Mathf.Sin(t * 5f);
        switch (how)
        {
            case LuminarKnight.Chores.Sweep:   // broom low, swept side to side
                Set(B.Spine, 16f); Add(B.Chest, 0f, 22f * s, 0f);
                Set(B.ArmL, -40f, 0f, 22f + 8f * s); Set(B.ForeL, -45f);
                Set(B.ArmR, -25f, 0f, -6f + 8f * s); Set(B.ForeR, -40f);
                Set(B.ThighL, -8f); Set(B.ThighR, 6f); Set(B.ShinL, 10f); Set(B.ShinR, 8f);
                Set(B.Head, 14f);
                break;
            case LuminarKnight.Chores.Chop:   // the axe up over the shoulder, and down
            {
                float u = (t / 0.7f) % 1f;
                float x = u < 0.5f ? Mathf.Lerp(-30f, -170f, u / 0.5f) : Mathf.Lerp(-170f, -35f, Mathf.Clamp01((u - 0.5f) / 0.15f));
                Set(B.ArmL, x, 0f, 14f); Set(B.ArmR, x, 0f, -14f); Set(B.ForeL, -20f); Set(B.ForeR, -20f);
                Set(B.Spine, u < 0.5f ? -6f : 22f);
                Set(B.ThighL, -18f); Set(B.ThighR, 10f); Set(B.ShinL, 22f); Set(B.ShinR, 12f);
                snap = true;
                break;
            }
            case LuminarKnight.Chores.Reach:   // up to the line, one hand then the other
                Set(B.ArmL, -150f + 12f * s, 0f, 12f); Set(B.ArmR, -150f - 12f * s, 0f, -12f);
                Set(B.ForeL, -20f); Set(B.ForeR, -20f); Set(B.Head, -18f);
                break;
            default:   // down on one knee, reaching to the ground
                hipsPosTgt = hipsRest + new Vector3(0, -0.45f * leg, 0);
                Set(B.ThighL, -85f); Set(B.ShinL, 95f); Set(B.ThighR, -15f); Set(B.ShinR, 105f); Set(B.FootR, 45f);
                Set(B.Spine, 32f); Set(B.Head, 18f);
                Set(B.ArmR, -55f + 14f * s, 0f, -6f); Set(B.ForeR, -25f);
                Set(B.ArmL, -20f, 0f, 10f); Set(B.ForeL, -40f);
                break;
        }
    }
}
