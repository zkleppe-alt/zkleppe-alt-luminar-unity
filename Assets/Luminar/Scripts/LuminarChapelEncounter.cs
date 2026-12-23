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

    public const string BossName = "Shadow Imp";
    public const string GeneralName = "General Aiden";
    public const string RewardId = "staff_aiden";
    public string EarnedRewardId => Cleansed ? RewardId : ""; // Session flag, not an inventory entry.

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
    static readonly string[] Answers =
    {
        "The Bible only contains helpful ideas from wise people.",
        "God breathed out the words of Scripture through human authors.",
        "The authors' personalities had no role.",
        "Only the original manuscripts were inspired, so copies are unreliable."
    };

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
    }

    public bool Begin(LuminarInteractor actor)
    {
        if (!isActiveAndEnabled || motor == null || actor == null || stage != Stage.Dormant) return false;
        interaction = actor;
        stage = Stage.Intro;
        guardianHealth.gameObject.SetActive(true);
        actor.Say("The general's sanctum", new[]
        {
            $"{BossName} holds this chapel. Free {GeneralName}.",
            "Read the red flash before the strike. Roll away from the tail sweep and slam."
        }, () =>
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
                    int damage = Mathf.Max(1, Mathf.RoundToInt((6f + guardianLevel * 0.9f) * DamageMul[p] * (enraged ? 1.4f : 1f) * 0.70f - player.defense * 0.5f));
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
        if (beat == Beat.Stagger) damage = Mathf.RoundToInt(damage * 1.5f);
        if (!guardianHealth.Hurt(damage)) return 0;
        nextSword = Time.time + (beat == Beat.Approach || beat == Beat.Tell ? 0.65f : 0.20f);
        if (!guardianHealth.Alive)
        {
            Paint(false);
            guardianHealth.gameObject.SetActive(false);
            stage = Stage.Trial;
            Status = $"{BossName} defeated. Speak to {GeneralName}.";
        }
        return damage;
    }

    public void OpenTrial(LuminarInteractor actor)
    {
        if (Cleansed) { actor.Say(GeneralName, new[] { "Hearthvale is cleansed." }); return; }
        if (stage != Stage.Trial) return;
        actor.Ask("General Aiden's trial\nWhat does the inspiration of Scripture (2 Tim 3:16) mean?", Answers, answer =>
        {
            if (answer != 1)
                actor.Say(GeneralName, new[] { "Not quite. Scripture is 'God-breathed'; the authors wrote in their own voices." }, () => OpenTrial(actor));
            else
                actor.Say(GeneralName, new[] { "Correct. E / Y to receive the blessing." }, CompleteBlessing);
        });
    }

    void CompleteBlessing()
    {
        if (stage != Stage.Trial) return;
        stage = Stage.Cleansed;
        EarnedSkillPoints += 2;
        player.Health.RestoreFull();
        Status = "Hearthvale cleansed. Blessing received. Return to Hearthvale by the gate.";
        LuminarProgress.GainXp(player, 40);   // the guardian and the general's blessing
        LuminarStory.CleanseChapel(0, player.GetComponent<LuminarInteractor>());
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
}
