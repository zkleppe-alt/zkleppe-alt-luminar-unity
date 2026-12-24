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
    public int style = 0;                                // 0 the Shadow Imp, 1 the Iron Wraith, 2 the Tide Specter, 3 the Root Fiend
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
    public Transform[] stones;                           // the Tide Specter's nave: the counting-stones (stand on one when it strikes)
    public Transform fin, wave, pool;                    // its fin cutting the water, the tidal wall, the whirlpool
    public Transform[] spikes;                           // the Root Fiend's lines of root from the floor (thin marks)
    public Transform mound;                              // the earth heaving where it tunnels
    public LuminarClaw[] shoots;                         // its shoots (put up behind you; each one alive feeds it)
    public Vector3[] shootSpots;                         // where a shoot can come up
    public string BossName => bossName;
    public string GeneralName => generalName;
    public string EarnedRewardId => Cleansed ? rewardId : ""; // Session flag, not an inventory entry.
    public string MissWord => style == 1 && Ghostly ? "passes through" : style == 2 && Ghostly ? "cuts only water" : style == 3 && Ghostly ? "bites earth" : "braced";
    public bool Ghostly => (style == 1 && InFight && (beat == Beat.Approach || beat == Beat.Roar)) || ((style == 2 || style == 3) && InFight && sunk);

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
        foreach (var fx in new[] { fin, wave, pool, mound }) if (fx != null) fx.gameObject.SetActive(false);
        if (spikes != null) foreach (var sp in spikes) if (sp != null) sp.gameObject.SetActive(false);
        if (shoots != null) foreach (var sh in shoots) if (sh != null) sh.gameObject.SetActive(false);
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
        if (style == 2) { TideUpdate(Time.deltaTime); return; }
        if (style == 3) { RootUpdate(Time.deltaTime); return; }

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
        if (Ghostly) { Status = style == 3 ? "Your blade bites only earth. Wait for it to come up." : style == 2 ? "Your blade cuts only water. Wait for it to rise." : "The blade passes through it. It's only solid while it acts: strike as it swings, or as it recovers."; return 0; }
        if (beat == Beat.Stagger) damage = Mathf.RoundToInt(damage * 1.5f);
        if (!guardianHealth.Hurt(damage)) return 0;
        nextSword = Time.time + (beat == Beat.Approach || beat == Beat.Tell ? 0.65f : 0.20f);
        if (!guardianHealth.Alive)
        {
            Paint(false);
            guardianHealth.gameObject.SetActive(false);
            if (ring != null) ring.gameObject.SetActive(false);
            if (lashLine != null) lashLine.gameObject.SetActive(false);
            foreach (var fx in new[] { fin, wave, pool, mound }) if (fx != null) fx.gameObject.SetActive(false);
            if (spikes != null) foreach (var sp in spikes) if (sp != null) sp.gameObject.SetActive(false);
            if (shoots != null) foreach (var sh in shoots) if (sh != null) sh.gameObject.SetActive(false);   // its shoots wither with it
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

    // ---------- the Tide Specter (Saltmere, bossfight.js chapel 2, bossmove.js and guardians.js) ----------
    // A drowned thing in weed and sea-green fire, with a trident. Its moves: the trident (thrusts down a line, then a
    // spin you can't block); it sinks into the flood (your blade cuts only water), circles you as a fin, marks where you
    // stand and lunges up out of it (be up on a counting-stone and it strikes the rock and is stunned); the tidal wall
    // it raises at the far wall and sends down the nave (only a stone breaks it); and from phase 2 the whirlpool that
    // drags you to its eye. As it loses, the water takes the stones, one by one, until one is left.
    enum TMove { None, Trident, Sink, Wave, Pool }
    TMove tmove; bool sunk; int lungesLeft; Vector3 mark, swimTo; float swimAng, waveRun, waveLen, poolTick, hidY; string tstate = "";
    float tideStart = -1f; bool[] stoneSunk; float[] stoneY;

    bool OnStone()
    {
        if (stones == null) return false;
        Vector3 p = player.transform.position;
        for (int i = 0; i < stones.Length; i++)
        {
            if (stones[i] == null || (stoneSunk != null && stoneSunk[i])) continue;
            Vector3 l = Quaternion.Inverse(stones[i].rotation) * (p - stones[i].position);
            Vector3 h = stones[i].localScale * 0.5f;
            if (Mathf.Abs(l.x) <= h.x + 0.15f && Mathf.Abs(l.z) <= h.z + 0.15f && l.y >= h.y - 0.25f) return true;
        }
        return false;
    }

    void SinkStones(float hp)
    {
        if (stones == null || stones.Length == 0) return;
        if (stoneSunk == null) { stoneSunk = new bool[stones.Length]; stoneY = new float[stones.Length]; for (int i = 0; i < stones.Length; i++) stoneY[i] = stones[i].position.y; }
        if (tideStart < 0f) tideStart = Time.time;
        float el = Time.time - tideStart;
        int sinkable = stones.Length - 1, byHp = Mathf.FloorToInt((1f - Mathf.Max(0f, hp)) * sinkable), byTime = el <= 45f ? 0 : Mathf.FloorToInt((el - 45f) / 12f);
        int want = Mathf.Min(sinkable, Mathf.Max(byHp, byTime));
        for (int i = 0; i < stones.Length; i++)
        {
            if (i < want && !stoneSunk[i]) { stoneSunk[i] = true; LuminarJournal.Toast("The water takes another stone."); }
            float target = stoneSunk[i] ? stoneY[i] - 0.45f : stoneY[i];
            var p = stones[i].position; p.y = Mathf.MoveTowards(p.y, target, 0.4f * Time.deltaTime); stones[i].position = p;
        }
    }

    void Hide(bool down)
    {
        sunk = down;
        foreach (var r in Guardian.GetComponentsInChildren<Renderer>()) r.enabled = !down;
        if (fin != null) fin.gameObject.SetActive(down);
    }

    void TideUpdate(float dt)
    {
        timer -= dt;
        Vector3 delta = player.transform.position - Guardian.position;
        float height = Mathf.Abs(delta.y); delta.y = 0f;
        float gap = delta.magnitude;
        float hp = (float)guardianHealth.HP / guardianHealth.maxHP;
        SinkStones(hp);
        if (hp < 0.35f) enraged = true;
        if (Phase < 3 && hp < (Phase == 1 ? 0.66f : 0.33f) && beat != Beat.Tell && beat != Beat.Roar && !sunk && tstate == "")
        {
            Phase++; tmove = TMove.None; Enter(Beat.Roar, 84f / 60f);
            Status = Phase == 2 ? "Phase 2: The sea comes in: waves from the deep!" : "Phase 3: The flood rises: the tide comes from both sides!";
        }
        float quick = Phase == 3 ? 0.85f : 1f;
        Vector3 step = Vector3.zero;
        if (fin != null && sunk) fin.position = new Vector3(Guardian.position.x, fin.position.y, Guardian.position.z);

        switch (beat)
        {
            case Beat.Approach:
                if (gap > 0.001f) Guardian.rotation = Quaternion.Slerp(Guardian.rotation, Quaternion.LookRotation(delta), dt * 6f);
                if (gap > 2.2f * T_) step = delta.normalized * Mathf.Min(0.045f * 60f * T_ * dt, gap - 2.2f * T_);
                if (timer > 0f) break;
                float r = Random.value;
                tmove = gap > 4.4f * T_ ? (r < 0.5f ? TMove.Sink : TMove.Wave)
                      : Phase >= 2 && r < 0.22f ? TMove.Pool : r < 0.62f ? TMove.Trident : r < 0.85f ? TMove.Sink : TMove.Wave;
                stepIndex = 0;
                if (tmove == TMove.Trident) TridentStep(quick, delta);
                else if (tmove == TMove.Pool) { tstate = "pool"; Enter(Beat.Tell, 40f / 60f * quick); Status = "It raises its trident: the water starts to turn (get away from the middle)"; }
                else { tstate = "sink"; Enter(Beat.Tell, 28f / 60f); Status = "It sinks into the flood!"; lungesLeft = Phase; }
                break;

            case Beat.Tell:
                if (timer > 0f) break;
                if (tmove == TMove.Trident) { TridentResolve(gap, height, delta, quick); break; }
                if (tmove == TMove.Pool)   // the whirlpool: it stands in the eye and the water drags you in
                {
                    if (pool != null) { pool.gameObject.SetActive(true); pool.position = new Vector3(Guardian.position.x, pool.position.y, Guardian.position.z); }
                    poolTick = 0f; Enter(Beat.Recover, 3.6f); tstate = "pool"; Status = "The whirlpool drags at you: wade out of it, and strike it in the eye";
                    break;
                }
                // under the water: a fin, circling you (or making for the far wall to raise the tidal wall)
                Hide(true);
                hidY = Guardian.position.y;
                if (tmove == TMove.Wave)
                {
                    Vector3 c = Guardian.position; Vector3 away = (Guardian.position - player.transform.position); away.y = 0;
                    swimTo = player.transform.position + (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward) * 9f * T_;
                    tstate = "swimTo";
                }
                else { tstate = "swim"; swimAng = Mathf.Atan2(-delta.x, -delta.z); timer = 2.4f + Random.value * 1.2f; }
                beat = Beat.Recover;
                break;

            case Beat.Stagger:
            case Beat.Recover:
                if (tstate == "swim")
                {
                    swimAng += dt * 1.3f;
                    Vector3 p = player.transform.position, want = p + new Vector3(Mathf.Sin(swimAng), 0, Mathf.Cos(swimAng)) * 3.4f * T_ - Guardian.position; want.y = 0;
                    step = want.sqrMagnitude > 0.01f ? want.normalized * Mathf.Min(want.magnitude, 6f * dt) : Vector3.zero;
                    if (timer <= 0f) { tstate = "mark"; timer = 40f / 60f * quick; mark = player.transform.position; if (ring != null) { ring.gameObject.SetActive(true); ring.localScale = new Vector3(1.3f * T_ * 2f, 0.02f, 1.3f * T_ * 2f); } Status = "The water bulges under you: get up on a stone!"; }
                    break;
                }
                if (tstate == "mark")
                {
                    if (timer > 0.3f * 40f / 60f) mark = player.transform.position;   // it follows you until the last moment
                    if (ring != null) ring.position = new Vector3(mark.x, mark.y + 0.06f, mark.z);
                    Vector3 to = mark - Guardian.position; to.y = 0; step = to.sqrMagnitude > 0.01f ? to.normalized * Mathf.Min(to.magnitude, 5.4f * dt) : Vector3.zero;
                    if (timer > 0f) break;
                    // the lunge: up out of the water where it marked
                    if (ring != null) ring.gameObject.SetActive(false);
                    motor.enabled = false; Guardian.position = new Vector3(mark.x, hidY, mark.z); motor.enabled = true;
                    Hide(false);
                    Vector3 rel = player.transform.position - mark; rel.y = 0;
                    if (rel.magnitude < 1.4f * T_)
                    {
                        if (OnStone()) { tmove = TMove.None; tstate = ""; Enter(Beat.Stagger, 2.2f); Status = "It strikes the stone! Stunned: strike now!"; break; }
                        Hit(1.3f, true); Status = "Dragged under!";
                    }
                    lungesLeft--;
                    if (lungesLeft > 0) { Hide(true); tstate = "swim"; timer = 1.2f; swimAng = Mathf.Atan2(-rel.x, -rel.z); break; }
                    tstate = ""; tmove = TMove.None; Enter(Beat.Recover, 46f / 60f); Status = "It surfaces, spent. Strike!";
                    break;
                }
                if (tstate == "swimTo")
                {
                    Vector3 to = swimTo - Guardian.position; to.y = 0;
                    step = to.sqrMagnitude > 0.01f ? to.normalized * Mathf.Min(to.magnitude, 6.6f * dt) : Vector3.zero;
                    if (to.magnitude < 0.5f || (motor.collisionFlags & CollisionFlags.Sides) != 0 || timer < -4f)
                    {
                        Hide(false); tstate = "rise"; timer = 50f / 60f * quick;
                        Vector3 dir = player.transform.position - Guardian.position; dir.y = 0; lockDir = dir.sqrMagnitude > 0.01f ? dir.normalized : Guardian.forward;
                        Guardian.rotation = Quaternion.LookRotation(lockDir);
                        if (wave != null) { wave.gameObject.SetActive(true); wave.rotation = Guardian.rotation; wave.position = Guardian.position + lockDir * 1.2f; wave.localScale = new Vector3(4.2f, 0.4f, 0.8f); }
                        Status = "It raises the tidal wall! Get up on a stone: only a stone breaks it.";
                    }
                    break;
                }
                if (tstate == "rise")
                {
                    if (wave != null) wave.localScale = new Vector3(4.2f, Mathf.Lerp(0.4f, 2.6f, 1f - Mathf.Max(0f, timer) / (50f / 60f)), 0.8f);
                    if (timer > 0f) break;
                    tstate = "wave"; waveRun = 0f; chargeHit = false;
                    waveLen = Physics.Raycast(Guardian.position + Vector3.up * 0.6f, lockDir, out RaycastHit wallHit, 30f, walls, QueryTriggerInteraction.Ignore) ? Mathf.Max(2f, wallHit.distance - 1.6f) : 18f;
                    break;
                }
                if (tstate == "wave")
                {
                    float d = 9f * dt; waveRun += d;
                    if (wave != null) wave.position = Guardian.position + lockDir * (1.2f + waveRun) + Vector3.up * 0f;
                    if (wave != null && !chargeHit)
                    {
                        Vector3 rel = player.transform.position - wave.position; Vector3 loc = Quaternion.Inverse(wave.rotation) * rel;
                        if (Mathf.Abs(loc.z) < 0.9f && Mathf.Abs(loc.x) < 2.2f && loc.y < 2.2f)
                        {
                            chargeHit = true;
                            if (OnStone()) Status = "The wave breaks on your stone!"; else { Hit(1.4f, true); Status = "The wave knocks you down!"; }
                        }
                    }
                    if (waveRun >= waveLen)
                    {
                        if (wave != null) wave.gameObject.SetActive(false);
                        tstate = ""; tmove = TMove.None; Enter(Beat.Recover, 70f / 60f); Status = "It stands in the spent water, solid. Strike!";
                    }
                    break;
                }
                if (tstate == "pool")
                {
                    Vector3 toEye = Guardian.position - player.transform.position; toEye.y = 0;
                    float dEye = toEye.magnitude;
                    if (dEye < 6f * T_ && dEye > 0.2f)
                    {
                        var cc = player.GetComponent<CharacterController>();
                        if (cc != null && cc.enabled && player.Move == LuminarKnight.Moves.Free) cc.Move(toEye.normalized * 2.0f * dt);
                    }
                    poolTick -= dt;
                    if (dEye < 1.2f * T_ && poolTick <= 0f) { poolTick = 0.8f; Hit(0.6f, true); Status = "The eye of the whirlpool!"; }
                    if (timer <= 0f) { if (pool != null) pool.gameObject.SetActive(false); tstate = ""; tmove = TMove.None; Enter(Beat.Recover, 46f / 60f); Status = "The water slows. Strike!"; }
                    break;
                }
                if (timer <= 0f)
                {
                    tmove = TMove.None;
                    Enter(Beat.Approach, (Phase == 1 ? 38f : Phase == 2 ? 28f : 22f) / 60f);
                    Status = "It wades toward you, trident low.";
                }
                break;

            case Beat.Roar:
                if (timer <= 0f) { Enter(Beat.Approach, 20f / 60f); Status = "It wades toward you, trident low."; }
                break;
        }

        if (motor.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed -= 17f * T_ * dt;
        step.y = verticalSpeed * dt;
        motor.Move(step);
    }

    void TridentStep(float quick, Vector3 delta)
    {
        int n = Phase == 1 ? 3 : 4;
        bool spin = stepIndex == n - 1;
        float tel = spin ? (Phase == 1 ? 34f : 30f) : stepIndex == 0 ? 30f : 18f;
        if (!spin && delta.sqrMagnitude > 0.01f) Guardian.rotation = Quaternion.LookRotation(delta);
        if (!spin && lashLine != null)
        {
            lashLine.gameObject.SetActive(true);
            lashLine.position = Guardian.position + Guardian.forward * (1.6f * T_) + Vector3.up * 0.06f;
            lashLine.rotation = Guardian.rotation; lashLine.localScale = new Vector3(0.9f * T_, 0.02f, 3.2f * T_);
        }
        if (spin && ring != null) { ring.gameObject.SetActive(true); ring.position = Guardian.position + Vector3.up * 0.06f; ring.localScale = new Vector3(2.5f * T_ * 2f, 0.02f, 2.5f * T_ * 2f); }
        Enter(Beat.Tell, tel / 60f * quick);
        Status = spin ? "The trident spins (you can't block it: roll away)" : "Trident thrust (step out of the line)";
    }

    void TridentResolve(float gap, float height, Vector3 delta, float quick)
    {
        int n = Phase == 1 ? 3 : 4;
        bool spin = stepIndex == n - 1;
        if (lashLine != null) lashLine.gameObject.SetActive(false);
        if (ring != null) ring.gameObject.SetActive(false);
        Vector3 local = Quaternion.Inverse(Guardian.rotation) * delta;
        bool hitIt = spin ? gap <= 2.5f * T_ : (local.z > 0 && local.z <= 3.2f * T_ && Mathf.Abs(local.x) <= 0.45f * T_ + 0.35f);
        if (hitIt && height <= 1.1f * T_ && Land(spin ? 1.4f : 1f, spin)) return;
        stepIndex++;
        if (stepIndex < n) { TridentStep(quick, delta); return; }
        tmove = TMove.None; Enter(Beat.Recover, 46f / 60f); Status = "It drags the trident back. Strike!";
    }

    // ---------- the Root Fiend (Thornwood, bossfight.js chapel 3, guardians.js) ----------
    // A hulk of root and bark with fists like stumps. Its fists (two swipes and a pound you can't block; a thrust from phase
    // 2, a second pound in phase 3); it burrows (your blade bites only earth), the earth heaves toward you, and it bursts up
    // where you stand; lines of root that run out from it along the floor; a charge. And all the while something under the
    // floor puts up shoots behind you, as far from you as it can: every one alive feeds it. Cut them down.
    enum RMove { None, Fists, Burrow, Spikes, Charge }
    RMove rmove; string rstate = ""; int burrowsLeft; float shootTimer = 4f, healCarry; Vector3 rmark;

    void RootShoots(float dt)
    {
        if (shoots == null || shoots.Length == 0) return;
        int alive = 0;
        foreach (var sh in shoots) if (sh != null && sh.gameObject.activeSelf && sh.Health != null && sh.Health.Alive) alive++;
        if (alive > 0 && guardianHealth.Alive)   // each living shoot knits it back together
        {
            healCarry += alive * guardianHealth.maxHP * 0.018f * dt;
            int heal = Mathf.FloorToInt(healCarry);
            if (heal > 0) { healCarry -= heal; guardianHealth.Heal(heal); if (Random.value < 0.01f) Status = "It knits itself back together. Something under the floor is still feeding it."; }
        }
        shootTimer -= dt;
        if (shootTimer > 0f || alive >= 3 || shootSpots == null || shootSpots.Length == 0) return;
        shootTimer = Phase == 3 ? 4.5f : 6f;
        LuminarClaw free = null;
        foreach (var sh in shoots) if (sh != null && (!sh.gameObject.activeSelf || !sh.Health.Alive)) { free = sh; break; }
        if (free == null) return;
        Vector3 best = shootSpots[0]; float far = -1f;   // as far from the knight as the floor allows
        foreach (var p in shootSpots)
        {
            float d = (p - player.transform.position).sqrMagnitude;
            bool taken = false; foreach (var sh in shoots) if (sh != null && sh.gameObject.activeSelf && sh.Health.Alive && (sh.transform.position - p).sqrMagnitude < 1f) taken = true;
            if (!taken && d > far) { far = d; best = p; }
        }
        var cc = free.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
        free.transform.position = best; if (cc != null) cc.enabled = true;
        free.gameObject.SetActive(true); free.Health.SetHP(free.Health.maxHP);
        LuminarJournal.Toast("Something puts up a shoot behind you. It is under the floor. It always was.");
    }

    void RootUpdate(float dt)
    {
        timer -= dt;
        Vector3 delta = player.transform.position - Guardian.position;
        float height = Mathf.Abs(delta.y); delta.y = 0f;
        float gap = delta.magnitude;
        float hp = (float)guardianHealth.HP / guardianHealth.maxHP;
        RootShoots(dt);
        if (hp < 0.35f) enraged = true;
        if (Phase < 3 && hp < (Phase == 1 ? 0.66f : 0.33f) && beat != Beat.Tell && beat != Beat.Roar && !sunk && rstate == "")
        {
            Phase++; rmove = RMove.None; Enter(Beat.Roar, 84f / 60f); shootTimer = 0.5f;
            Status = Phase == 2 ? "Phase 2: The roots wake!" : "Phase 3: The whole floor is roots. It will not stay down!";
        }
        float quick = Phase == 3 ? 0.85f : 1f;
        Vector3 step = Vector3.zero;

        switch (beat)
        {
            case Beat.Approach:
                if (gap > 0.001f) Guardian.rotation = Quaternion.Slerp(Guardian.rotation, Quaternion.LookRotation(delta), dt * 5f);
                if (gap > 2.0f * T_) step = delta.normalized * Mathf.Min(0.036f * 60f * T_ * dt, gap - 2.0f * T_);
                if (timer > 0f) break;
                float r = Random.value;
                rmove = gap > 4.5f * T_ ? (r < 0.4f ? RMove.Burrow : r < 0.75f ? RMove.Spikes : RMove.Charge)
                      : r < 0.55f ? RMove.Fists : r < 0.85f ? RMove.Burrow : RMove.Spikes;
                stepIndex = 0;
                if (rmove == RMove.Fists) FistStep(quick, delta);
                else if (rmove == RMove.Burrow) { rstate = "sink"; burrowsLeft = Phase == 3 ? 2 : 1; Enter(Beat.Tell, 32f / 60f); Status = "It sinks into the floor. Watch the earth!"; }
                else if (rmove == RMove.Spikes)
                {
                    Enter(Beat.Tell, 48f / 60f * quick); Status = "Lines of root run out under the floor (step off them)";
                    if (spikes != null)
                        for (int i = 0; i < spikes.Length; i++)
                        {
                            if (spikes[i] == null) continue;
                            float ang = (i - (spikes.Length - 1) / 2f) * (Phase == 1 ? 26f : 20f) * (i < (Phase == 1 ? 3 : spikes.Length) ? 1f : 0f);
                            bool on = i < (Phase == 1 ? 3 : spikes.Length);
                            spikes[i].gameObject.SetActive(on);
                            Vector3 dir = Quaternion.Euler(0, ang, 0) * (delta.sqrMagnitude > 0.01f ? delta.normalized : Guardian.forward);
                            spikes[i].rotation = Quaternion.LookRotation(dir); spikes[i].position = Guardian.position + dir * (6f * T_) / 2f + Vector3.up * 0.06f;
                            spikes[i].localScale = new Vector3(0.7f * T_, 0.02f, 12f * T_);
                        }
                }
                else { Enter(Beat.Tell, 38f / 60f * quick); lockDir = delta.sqrMagnitude > 0.01f ? delta.normalized : Guardian.forward; Guardian.rotation = Quaternion.LookRotation(lockDir); Status = "It lowers itself to charge (break sideways at the last moment)"; }
                break;

            case Beat.Tell:
                if (timer > 0f) break;
                if (rmove == RMove.Fists) { FistResolve(gap, height, delta, quick); break; }
                if (rmove == RMove.Spikes)
                {
                    bool struck = false;
                    if (spikes != null)
                        foreach (var sp in spikes)
                        {
                            if (sp == null || !sp.gameObject.activeSelf) continue;
                            Vector3 l = Quaternion.Inverse(sp.rotation) * (player.transform.position - sp.position);
                            if (!struck && Mathf.Abs(l.x) <= sp.localScale.x / 2f + 0.3f && Mathf.Abs(l.z) <= sp.localScale.z / 2f && height < 1.2f * T_) struck = true;
                            sp.gameObject.SetActive(false);
                        }
                    if (struck) { Hit(1.2f, true); Status = "The roots spear up under you!"; } else Status = "The roots spear up behind you. Strike!";
                    rmove = RMove.None; Enter(Beat.Recover, 50f / 60f);
                    break;
                }
                if (rmove == RMove.Charge) { rstate = "charge"; chargeHit = false; runLeft = 12f * T_; Enter(Beat.Recover, 3f); break; }
                // the burrow: under the floor, the earth heaving toward you
                Hide3(true); rstate = "tunnel"; timer = 1.6f + Random.value * 0.8f; beat = Beat.Recover;
                break;

            case Beat.Stagger:
            case Beat.Recover:
                if (rstate == "tunnel")
                {
                    Vector3 want = player.transform.position - Guardian.position; want.y = 0;
                    step = want.sqrMagnitude > 0.01f ? want.normalized * Mathf.Min(want.magnitude, 5.5f * dt) : Vector3.zero;
                    if (mound != null) mound.position = new Vector3(Guardian.position.x, Guardian.position.y + 0.05f, Guardian.position.z);
                    if (timer <= 0f)
                    {
                        rstate = "mark"; timer = 40f / 60f * quick; rmark = player.transform.position;
                        if (ring != null) { ring.gameObject.SetActive(true); ring.localScale = new Vector3(1.4f * T_ * 2f, 0.02f, 1.4f * T_ * 2f); }
                        Status = "The floor heaves under you: roll clear!";
                    }
                    break;
                }
                if (rstate == "mark")
                {
                    if (timer > 0.3f * 40f / 60f) rmark = player.transform.position;
                    if (ring != null) ring.position = rmark + Vector3.up * 0.06f;
                    Vector3 to = rmark - Guardian.position; to.y = 0; step = to.sqrMagnitude > 0.01f ? to.normalized * Mathf.Min(to.magnitude, 6f * dt) : Vector3.zero;
                    if (mound != null) mound.position = new Vector3(Guardian.position.x, Guardian.position.y + 0.05f, Guardian.position.z);
                    if (timer > 0f) break;
                    if (ring != null) ring.gameObject.SetActive(false);
                    motor.enabled = false; Guardian.position = new Vector3(rmark.x, Guardian.position.y, rmark.z); motor.enabled = true;
                    Hide3(false);
                    Vector3 rel = player.transform.position - rmark; rel.y = 0;
                    if (rel.magnitude < 1.4f * T_ && height < 1.6f * T_) { Hit(1.4f, true); Status = "It bursts up under you!"; }
                    burrowsLeft--;
                    if (burrowsLeft > 0) { Hide3(true); rstate = "tunnel"; timer = 1.1f; break; }
                    rstate = ""; rmove = RMove.None; Enter(Beat.Recover, 56f / 60f); Status = "It heaves itself out of the floor, open. Strike!";
                    break;
                }
                if (rstate == "charge")
                {
                    float d = 11f * dt; runLeft -= d; step = lockDir * d;
                    Vector3 rel = player.transform.position - Guardian.position; rel.y = 0;
                    if (!chargeHit && rel.magnitude < 1.1f * T_ && height < 1.2f * T_) { chargeHit = true; Hit(1.4f, true); Status = "It runs you down!"; }
                    if (runLeft <= 0f || (motor.collisionFlags & CollisionFlags.Sides) != 0)
                    {
                        rstate = ""; rmove = RMove.None; Enter(Beat.Recover, 56f / 60f);
                        Status = (motor.collisionFlags & CollisionFlags.Sides) != 0 ? "It runs into the wall, stunned for a moment. Strike!" : "It digs in, spent. Strike!";
                    }
                    break;
                }
                if (timer <= 0f)
                {
                    rmove = RMove.None;
                    Enter(Beat.Approach, (Phase == 1 ? 42f : Phase == 2 ? 32f : 24f) / 60f);
                    Status = "It lumbers toward you, fists dragging.";
                }
                break;

            case Beat.Roar:
                if (timer <= 0f) { Enter(Beat.Approach, 20f / 60f); Status = "It lumbers toward you, fists dragging."; }
                break;
        }

        if (motor.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed -= 17f * T_ * dt;
        step.y = verticalSpeed * dt;
        motor.Move(step);
    }

    void Hide3(bool down)
    {
        sunk = down;
        foreach (var r in Guardian.GetComponentsInChildren<Renderer>()) r.enabled = !down;
        if (mound != null) mound.gameObject.SetActive(down);
    }

    // the fists: swipe, swipe, (a thrust in phase 2,) and a pound you can't block (twice in phase 3)
    int FistCount => Phase == 1 ? 3 : 4;
    bool FistSlam(int i) => i == FistCount - 1 || (Phase == 3 && i == FistCount - 2);
    bool FistThrust(int i) => Phase == 2 && i == 2;
    void FistStep(float quick, Vector3 delta)
    {
        bool slam = FistSlam(stepIndex), thrust = FistThrust(stepIndex);
        float tel = slam ? (Phase == 1 ? 40f : 34f) : stepIndex == 0 ? 30f : 18f;
        if (!slam && delta.sqrMagnitude > 0.01f) Guardian.rotation = Quaternion.LookRotation(delta);
        if (thrust && lashLine != null)
        {
            lashLine.gameObject.SetActive(true);
            lashLine.position = Guardian.position + Guardian.forward * (1.5f * T_) + Vector3.up * 0.06f;
            lashLine.rotation = Guardian.rotation; lashLine.localScale = new Vector3(1.2f * T_, 0.02f, 3.0f * T_);
        }
        if (slam && ring != null) { ring.gameObject.SetActive(true); ring.position = Guardian.position + Vector3.up * 0.06f; ring.localScale = new Vector3(2.4f * T_ * 2f, 0.02f, 2.4f * T_ * 2f); }
        Enter(Beat.Tell, tel / 60f * quick);
        Status = slam ? "It raises both fists (a pound you can't block: roll away)" : thrust ? "A thrust of root (step out of the line)" : "A fist swings (step back, or guard as it lands)";
    }

    void FistResolve(float gap, float height, Vector3 delta, float quick)
    {
        bool slam = FistSlam(stepIndex), thrust = FistThrust(stepIndex);
        if (lashLine != null) lashLine.gameObject.SetActive(false);
        if (ring != null) ring.gameObject.SetActive(false);
        Vector3 local = Quaternion.Inverse(Guardian.rotation) * delta;
        bool hitIt = slam ? gap <= 2.4f * T_
                   : thrust ? (local.z > 0 && local.z <= 3.0f * T_ && Mathf.Abs(local.x) <= 0.6f * T_ + 0.35f)
                   : (gap <= 2.5f * T_ && Vector3.Angle(Guardian.forward, delta) <= 1.1f * Mathf.Rad2Deg);
        if (hitIt && height <= 1.1f * T_ && Land(slam ? 1.7f : 1f, slam)) { rmove = RMove.None; return; }
        stepIndex++;
        if (stepIndex < FistCount) { FistStep(quick, delta); return; }
        rmove = RMove.None; Enter(Beat.Recover, 56f / 60f); Status = "It drags its fists back. Strike!";
    }
}
