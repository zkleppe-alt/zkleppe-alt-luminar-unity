using UnityEngine;
using UnityEngine.Events;

[DefaultExecutionOrder(15)]
public sealed class LuminarChapelEncounter : MonoBehaviour
{
    public LuminarKnight player;
    public LuminarHealth guardianHealth;   // Put this on the Guardian root; set Max HP to 276.
    public Renderer tellMesh;              // Optional URP/Lit renderer on the Guardian's visual child.
    public LayerMask walls;
    [Min(1)] public int guardianLevel = 6; // head.js: actual Hearthvale sanctum spawn, not town summary.
    public UnityEvent onCleansed;          // Wire inventory, next chapter or save later.

    // which chapel this is (the defaults are Hearthvale's, so the old sanctum scene needs nothing new)
    public int chapelIndex = 0;
    public int style = 0;                                // 0 the Shadow Imp, 1 the Iron Wraith
    public string bossName = "Shadow Imp";
    public string generalName = "General Aiden";
    public string townName = "Hearthvale";
    public string rewardId = "staff_aiden";
    public float tune = 0.70f;                           // combat.js town tune on the guardian's damage
    [TextArea] public string[] introLines = { "Shadow Imp holds this chapel. Free General Aiden.", "Read the red flash before the strike. Roll away from the tail sweep and slam." };
    public string trialTitle = "General Aiden's trial\nWhat does the inspiration of Scripture (2 Tim 3:16) mean?";
    public string[] answers =
    {
        "The Bible only contains helpful ideas from wise people.",
        "God breathed out the words of Scripture through human authors.",
        "The authors' personalities had no role.",
        "Only the original manuscripts were inspired, so copies are unreliable."
    };
    public int rightAnswer = 1;
    [TextArea] public string[] wrongLines = { "Not quite. Scripture is 'God-breathed'; the authors wrote in their own voices." };
    [TextArea] public string[] rightLines = { "Correct. E / Y to receive the blessing." };
    public GameObject gate;                              // hidden on a return visit once the chapel is free
    public GameObject chainedGeneral, freedGeneral;      // the general hung in chains over the altar, and set down
    public Transform ring;                               // the Iron Wraith's slam ring (a flat disc, scaled)
    public Transform lashLine;                           // its chain lash (a long thin box)
    public string BossName => bossName;
    public string GeneralName => generalName;
    public string EarnedRewardId => Cleansed ? rewardId : ""; // Session flag, not an inventory entry.
    public string MissWord => style == 1 && Ghostly ? "passes through" : "braced";
    public bool Ghostly => style == 1 && InFight && (beat == Beat.Approach || beat == Beat.Roar);

    public Transform Guardian => guardianHealth == null ? null : guardianHealth.transform;
    public bool InFight => stage == Stage.Fight;
    public bool CanTarget => InFight && guardianHealth != null && guardianHealth.Alive;
    public bool GeneralAvailable => stage == Stage.Trial || stage == Stage.Cleansed;
    public bool Cleansed => stage == Stage.Cleansed;
    public int Phase { get; private set; } = 1;
    public int EarnedSkillPoints { get; private set; }
    public string Status { get; private set; } = "Open the sanctum door.";

    enum Stage { Dormant, Intro, Fight, Trial, Cleansed, Defeat }
    enum Beat { Approach, Tell, Recover, Roar, Stagger }
    Stage stage;
    Beat beat;
    CharacterController motor;
    MaterialPropertyBlock tint;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    float timer, verticalSpeed, nextSword;
    bool enraged;
    LuminarInteractor interaction;

    // One representative attack per phase from bossfight.js, grounded and with no lunge.
    // Wind-up in ticks, reach in tiles; arc half-angle in radians. Spin has no facing check.
    static readonly float[] Windup = { 26f / 60f, 20f / 60f, 20f / 60f };
    static readonly float[] Reach = { 1.8f * LuminarScale.Tile, 2.3f * LuminarScale.Tile, 1.7f * LuminarScale.Tile };
    static readonly float[] DamageMul = { 1f, 1.2f, 1.5f };
    static readonly string[] AttackName = { "Claw", "Tail sweep (roll away)", "Slam (roll away)" };

    void Start()
    {
        if (guardianHealth == null || player == null || Guardian == transform || Guardian == player.transform
            || transform.IsChildOf(Guardian) || (motor = Guardian.GetComponent<CharacterController>()) == null)
        {
            Debug.LogWarning("Assign a separate Guardian with Health and CharacterController, and the Knight.", this);
            enabled = false;
            return;
        }
        tint = new MaterialPropertyBlock();
        guardianHealth.gameObject.SetActive(false);
        if (ring != null) ring.gameObject.SetActive(false);
        if (lashLine != null) lashLine.gameObject.SetActive(false);
        bool free = LuminarStory.Flags.Contains("chapel:" + chapelIndex);   // back again, after: the chapel is already free
        if (chainedGeneral != null) chainedGeneral.SetActive(!free);
        if (freedGeneral != null) freedGeneral.SetActive(free);
        if (free)
        {
            stage = Stage.Cleansed;
            if (gate != null) gate.SetActive(false);
            Status = $"{townName} is cleansed.";
        }
    }

    public bool Begin(LuminarInteractor actor)
    {
        if (!isActiveAndEnabled || motor == null || actor == null || stage != Stage.Dormant) return false;
        interaction = actor;
        stage = Stage.Intro;
        guardianHealth.gameObject.SetActive(true);
        actor.Say("The general's sanctum", introLines, () =>
        {
            stage = Stage.Fight;
            Enter(Beat.Approach, 50f / 60f);
            Status = "Watch for the red flash.";
        });
        return true;
    }

    void Update()
    {
        if (stage != Stage.Fight) return;
        if (!player.Health.Alive)
        {
            stage = Stage.Defeat;
            Paint(false);
            Status = "Knight down. Stop and restart Play Mode.";
            return;
        }
        if (interaction.ControlsLocked) return;
        if (style == 1) { WraithUpdate(Time.deltaTime); return; }

        float dt = Time.deltaTime;
        timer -= dt;
        Vector3 delta = player.transform.position - Guardian.position;
        float height = Mathf.Abs(delta.y);
        delta.y = 0f;
        float gap = delta.magnitude;
        bool see = !Physics.Linecast(Guardian.position + Vector3.up, player.transform.position + Vector3.up, walls, QueryTriggerInteraction.Ignore);

        float hp = (float)guardianHealth.HP / guardianHealth.maxHP;
        if (hp < 0.35f) enraged = true; // combat.js: enrage damage at low HP.
        if (Phase < 3 && hp < (Phase == 1 ? 0.66f : 0.33f) && beat != Beat.Tell && beat != Beat.Roar)
        {
            Phase++;
            Enter(Beat.Roar, 84f / 60f); // V415 phase break; no shockwave in this slice.
            Status = Phase == 2 ? "Phase 2: The shadows multiply!" : "Phase 3: The Imp is frenzied!";
        }

        int p = Phase - 1;
        Vector3 step = Vector3.zero;
        switch (beat)
        {
            case Beat.Approach:
                if (!see || height > 1.1f * LuminarScale.Tile) break;
                if (gap > 0.001f) Guardian.rotation = Quaternion.LookRotation(delta);
                float stoppingGap = Reach[p] - 0.15f * LuminarScale.Tile;
                // bossfight.js: base 0.062 tiles per tick. No air/strafe multiplier.
                if (gap > stoppingGap) step = delta.normalized * Mathf.Min(0.062f * 60f * LuminarScale.Tile * dt, gap - stoppingGap);
                if (timer <= 0f && gap <= Reach[p]) { Enter(Beat.Tell, Windup[p]); Status = AttackName[p]; }
                break;

            case Beat.Tell:
                if (timer > 0f) break;
                bool facing = p == 1 || gap < 0.001f || Vector3.Angle(Guardian.forward, delta) <= 0.95f * Mathf.Rad2Deg;
                if (see && facing && height <= 1.1f * LuminarScale.Tile && gap <= Reach[p])
                {
                    // bossfight.js level scaling + combat.js Hearthvale tune (0.70), then starter defense.
                    int damage = Mathf.Max(1, Mathf.RoundToInt((6f + guardianLevel * 0.9f) * DamageMul[p] * (enraged ? 1.4f : 1f) * tune - player.defense * 0.5f));
                    if (player.ReceiveStrike(damage, unblockable: p > 0) == LuminarKnight.DefenseResult.Parry)
                    {
                        Enter(Beat.Stagger, 72f / 60f); // Reuse the Part 1 stagger length.
                        Status = "Parried. Strike while it reels.";
                        break;
                    }
                }
                Enter(Beat.Recover, 44f / 60f);
                Status = "Recovery. Your opening.";
                break;

            case Beat.Roar:
            case Beat.Stagger:
            case Beat.Recover:
                if (timer <= 0f)
                {
                    Enter(Beat.Approach, p == 0 ? 34f / 60f : p == 1 ? 22f / 60f : 16f / 60f);
                    Status = "Watch for the red flash.";
                }
                break;
        }

        if (motor.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed -= 17f * LuminarScale.Tile * dt;
        step.y = verticalSpeed * dt;
        motor.Move(step);
    }

    public int ReceiveSword(int damage)
    {
        if (!CanTarget || beat == Beat.Roar || Time.time < nextSword) return 0;
        if (Ghostly) { Status = "The blade passes through it. It's only solid while it acts: strike as it swings, or as it recovers."; return 0; }
        if (beat == Beat.Stagger) damage = Mathf.RoundToInt(damage * 1.5f);
        if (!guardianHealth.Hurt(damage)) return 0;
        nextSword = Time.time + (beat == Beat.Approach || beat == Beat.Tell ? 0.65f : 0.20f);
        if (!guardianHealth.Alive)
        {
            Paint(false);
            guardianHealth.gameObject.SetActive(false);
            if (ring != null) ring.gameObject.SetActive(false);
            if (lashLine != null) lashLine.gameObject.SetActive(false);
            if (chainedGeneral != null) chainedGeneral.SetActive(false);   // the chains break, and she comes down
            if (freedGeneral != null) freedGeneral.SetActive(true);
            stage = Stage.Trial;
            Status = $"{BossName} defeated. Speak to {GeneralName}.";
        }
        return damage;
    }

    public void OpenTrial(LuminarInteractor actor)
    {
        if (Cleansed) { actor.Say(GeneralName, new[] { $"{townName} is cleansed." }); return; }
        if (stage != Stage.Trial) return;
        actor.Ask(trialTitle, answers, answer =>
        {
            if (answer != rightAnswer) actor.Say(GeneralName, wrongLines, () => OpenTrial(actor));
            else actor.Say(GeneralName, rightLines, CompleteBlessing);
        });
    }

    void CompleteBlessing()
    {
        if (stage != Stage.Trial) return;
        stage = Stage.Cleansed;
        EarnedSkillPoints += 2;
        player.Health.RestoreFull();
        Status = $"{townName} cleansed. Blessing received. Return to {townName} by the gate.";
        LuminarProgress.GainXp(player, 40 + 30 * chapelIndex);   // the guardian and the general's blessing
        LuminarStory.CleanseChapel(chapelIndex, player.GetComponent<LuminarInteractor>());
        onCleansed?.Invoke();
    }

    void Enter(Beat next, float duration)
    {
        beat = next;
        timer = duration;
        Paint(next == Beat.Tell);
    }

    void Paint(bool red)
    {
        if (tellMesh == null) return;
        if (!red) { tellMesh.SetPropertyBlock(null); return; }
        tint.Clear();
        tint.SetColor(BaseColor, new Color(1f, 0.2f, 0.2f));
        tellMesh.SetPropertyBlock(tint);
    }

    // ---------- the Iron Wraith (Ironhold, bossfight.js chapel 1 and guardians.js) ----------
    // A hooded thing in an iron crown, wound in chains. It is only solid while it acts: strike it while it stands or
    // drifts and the blade passes through; strike it as it swings, or in the moment after. Its moves, from the
    // brothers' notes: flail arcs ending in an iron slam you can't block; the chain lash, a long straight line; the
    // charge, committed and unable to turn (break sideways); and from phase 2 the slam that throws a ring outward (put
    // distance between you, or jump it), and the phase-step, out of the dark behind you.
    enum WMove { None, Flail, Lash, Charge, Ring, Phase }
    WMove move; int stepIndex; Vector3 lockDir; float runLeft; bool chargeHit; float ringR;
    static readonly float T_ = LuminarScale.Tile;

    void WraithUpdate(float dt)
    {
        timer -= dt;
        Vector3 delta = player.transform.position - Guardian.position;
        float height = Mathf.Abs(delta.y); delta.y = 0f;
        float gap = delta.magnitude;
        float hp = (float)guardianHealth.HP / guardianHealth.maxHP;
        if (hp < 0.35f) enraged = true;
        if (Phase < 3 && hp < (Phase == 1 ? 0.66f : 0.33f) && beat != Beat.Tell && beat != Beat.Roar && move != WMove.Charge)
        {
            Phase++; move = WMove.None; Enter(Beat.Roar, 84f / 60f);
            Status = Phase == 2 ? "Phase 2: The chains rise!" : "Phase 3: The iron howls: the chains fly faster!";
        }
        float quick = Phase == 3 ? 0.85f : 1f;
        Vector3 step = Vector3.zero;

        switch (beat)
        {
            case Beat.Approach:   // drifting: ghostly, the blade passes through
                if (gap > 0.001f) Guardian.rotation = Quaternion.Slerp(Guardian.rotation, Quaternion.LookRotation(delta), dt * 6f);
                if (gap > 2.2f * T_) step = delta.normalized * Mathf.Min(0.04f * 60f * T_ * dt * (Phase == 3 ? 1.3f : 1f), gap - 2.2f * T_);
                if (timer > 0f) break;
                move = PickMove(gap);
                stepIndex = 0;
                StartStep(quick, delta);
                break;

            case Beat.Tell:       // winding up (solid): read it
                if (move == WMove.Ring && ring != null) { ring.gameObject.SetActive(true); ring.position = Guardian.position + Vector3.up * 0.05f; ring.localScale = new Vector3(0.6f, 0.02f, 0.6f); }
                if (timer > 0f) break;
                Resolve(gap, height, delta, quick);
                break;

            case Beat.Stagger:
            case Beat.Recover:
                if (move == WMove.Charge && runLeft > 0f)   // the charge itself: straight, fast, committed
                {
                    float d = Mathf.Min(runLeft, 7f * T_ * dt);
                    runLeft -= d;
                    step = lockDir * d;
                    Vector3 rel = player.transform.position - Guardian.position; rel.y = 0;
                    if (!chargeHit && rel.magnitude < 1.0f * T_ && height < 1.2f * T_) { chargeHit = true; Hit(1.4f, true); }
                    if ((motor.collisionFlags & CollisionFlags.Sides) != 0) runLeft = 0f;   // into the wall: stuck a moment
                    if (runLeft <= 0f) { timer = 1.2f; Status = "It's stuck in the charge's end. Strike now!"; }
                    break;
                }
                if (move == WMove.Ring && ring != null && ring.gameObject.activeSelf)   // the ring rolling outward
                {
                    float before = ringR;
                    ringR += 4.4f * T_ * dt;
                    ring.localScale = new Vector3(ringR * 2f, 0.02f, ringR * 2f);
                    Vector3 rel = player.transform.position - Guardian.position; float pr = new Vector2(rel.x, rel.z).magnitude;
                    if (pr >= before - 0.3f && pr <= ringR + 0.3f && player.Grounded && Mathf.Abs(rel.y) < 1.0f && !chargeHit) { chargeHit = true; Hit(1.3f, true); }
                    if (ringR > 7f * T_) ring.gameObject.SetActive(false);
                }
                if (timer <= 0f)
                {
                    if (ring != null) ring.gameObject.SetActive(false);
                    if (lashLine != null) lashLine.gameObject.SetActive(false);
                    move = WMove.None;
                    Enter(Beat.Approach, (Phase == 1 ? 40f : Phase == 2 ? 30f : 22f) / 60f);
                    Status = "It drifts, half there. Wait for it to act.";
                }
                break;

            case Beat.Roar:
                if (timer <= 0f) { Enter(Beat.Approach, 20f / 60f); Status = "It drifts, half there. Wait for it to act."; }
                break;
        }

        if (motor.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed -= 17f * T_ * dt;
        step.y = verticalSpeed * dt;
        motor.Move(step);
    }

    WMove PickMove(float gap)
    {
        float r = Random.value;
        if (Phase >= 2 && r < 0.2f) return WMove.Phase;
        if (gap <= 2.6f * T_) return Phase >= 2 && r > 0.75f ? WMove.Ring : WMove.Flail;
        if (gap <= 4.4f * T_) return r < 0.6f ? WMove.Lash : WMove.Charge;
        return r < 0.7f ? WMove.Charge : WMove.Lash;
    }

    // one blow's wind-up
    void StartStep(float quick, Vector3 delta)
    {
        float tel; string name; bool phased = false;
        switch (move)
        {
            case WMove.Flail:
                int n = Phase == 1 ? 3 : 4;
                bool last = stepIndex == n - 1;
                tel = last ? 38f : stepIndex == 0 ? 32f : 20f;
                name = last ? "Iron slam (you can't block it: roll away)" : "Flail arc";
                break;
            case WMove.Lash: tel = stepIndex == 0 ? 34f : 22f; name = "Chain lash (step out of the line)"; break;
            case WMove.Charge: tel = 40f; name = "It lowers itself to charge (break sideways at the last moment)"; lockDir = delta.sqrMagnitude > 0.01f ? delta.normalized : Guardian.forward; break;
            case WMove.Ring: tel = 40f; name = "It rears up (get clear of the ring, or jump it)"; break;
            default:   // the phase-step: gone, and out of the dark behind you
                Vector3 behind = player.transform.position - player.transform.forward * 1.6f * T_;
                motor.enabled = false; Guardian.position = new Vector3(behind.x, Guardian.position.y, behind.z); motor.enabled = true;
                Guardian.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(player.transform.position - Guardian.position, Vector3.up).normalized + Vector3.forward * 0.001f);
                tel = 18f; name = "Behind you!";
                move = WMove.Flail; stepIndex = (Phase == 1 ? 3 : 4) - 2; phased = true;
                break;
        }
        if (!phased && (move == WMove.Lash || move == WMove.Flail) && delta.sqrMagnitude > 0.01f) Guardian.rotation = Quaternion.LookRotation(delta);
        if (move == WMove.Charge) Guardian.rotation = Quaternion.LookRotation(lockDir);
        if (move == WMove.Lash && lashLine != null)
        {
            lashLine.gameObject.SetActive(true);
            lashLine.position = Guardian.position + Guardian.forward * (2.2f * T_) + Vector3.up * 0.05f;
            lashLine.rotation = Guardian.rotation;
            lashLine.localScale = new Vector3(1.0f * T_, 0.02f, 4.4f * T_);
        }
        Enter(Beat.Tell, tel / 60f * quick);
        Status = name;
    }

    // the blow lands (or doesn't)
    void Resolve(float gap, float height, Vector3 delta, float quick)
    {
        bool hitIt = false, unblockable = false; float mul = 1f;
        Vector3 local = Quaternion.Inverse(Guardian.rotation) * delta;
        switch (move)
        {
            case WMove.Flail:
                int n = Phase == 1 ? 3 : 4;
                bool slam = stepIndex == n - 1;
                if (slam) { hitIt = gap <= 2.1f * T_; unblockable = true; mul = 1.6f; }
                else hitIt = gap <= 2.6f * T_ && Vector3.Angle(Guardian.forward, delta) <= 66f;
                if (hitIt && height <= 1.1f * T_ && Land(mul, unblockable)) return;
                stepIndex++;
                if (stepIndex < n) { StartStep(quick, delta); return; }
                Enter(Beat.Recover, 52f / 60f); Status = "It hangs on the flail's end: solid. Strike!";
                return;
            case WMove.Lash:
                if (lashLine != null) lashLine.gameObject.SetActive(false);
                hitIt = local.z > 0 && local.z <= 4.4f * T_ && Mathf.Abs(local.x) <= 0.5f * T_;
                if (hitIt && height <= 1.1f * T_ && Land(1.1f, false)) return;
                if (stepIndex == 0) { stepIndex++; StartStep(quick, delta); return; }
                Enter(Beat.Recover, 52f / 60f); Status = "The chain drags back: it's solid. Strike!";
                return;
            case WMove.Charge:
                chargeHit = false; runLeft = 10f * T_;
                Enter(Beat.Recover, 9f); Status = "The charge!";
                return;
            case WMove.Ring:
                chargeHit = false; ringR = 0.6f;
                if (gap <= 1.6f * T_ && height <= 1.1f * T_) Hit(1.6f, true);   // under the slam itself
                Enter(Beat.Recover, 70f / 60f); Status = "The ring rolls out. It's solid while it rises: strike!";
                return;
        }
    }

    bool Land(float mul, bool unblockable)
    {
        int damage = Damage(mul);
        if (player.ReceiveStrike(damage, unblockable: unblockable) == LuminarKnight.DefenseResult.Parry)
        {
            move = WMove.None; Enter(Beat.Stagger, 72f / 60f); Status = "Parried! It reels, solid. Strike while it reels.";
            return true;
        }
        return false;
    }

    void Hit(float mul, bool unblockable) => player.ReceiveStrike(Damage(mul), unblockable: unblockable);
    int Damage(float mul) => Mathf.Max(1, Mathf.RoundToInt((6f + guardianLevel * 0.9f) * mul * (enraged ? 1.4f : 1f) * tune - player.defense * 0.5f));
}
