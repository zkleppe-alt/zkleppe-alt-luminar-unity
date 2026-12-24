using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController), typeof(LuminarHealth))]
[DefaultExecutionOrder(20)]
public sealed class LuminarClaw : MonoBehaviour
{
    public LuminarKnight player;
    public LayerMask walls;
    public Renderer tellMesh;               // Optional. Material turns red during wind-up.
    [Min(1)] public int demonLevel = 3;     // head.js, CHAPELS[0].floors[0]: maze demon (35 HP)
    public bool rooted;                     // a shoot (the Root Fiend's): it stands where it grew and only takes blows

    public LuminarHealth Health { get; private set; }
    public bool Staggered => phase == Phase.Stagger;

    // Unity port: registry so the knight can find the nearest living claw on a full floor.
    static readonly List<LuminarClaw> live = new List<LuminarClaw>();
    public static int Remaining => live.Count;
    public static IReadOnlyList<LuminarClaw> Live => live;
    public static LuminarClaw Nearest(Vector3 from)
    {
        LuminarClaw best = null; float bestSq = float.MaxValue;
        foreach (LuminarClaw c in live)
        {
            if (c.Health == null || !c.Health.Alive) continue;
            float sq = (c.transform.position - from).sqrMagnitude;
            if (sq < bestSq) { bestSq = sq; best = c; }
        }
        return best;
    }
    void OnEnable() => live.Add(this);
    void OnDisable() => live.Remove(this);

    enum Phase { Approach, Windup, Rake, Recover, Stagger }
    Phase phase;
    CharacterController motor;
    float elapsed, nextWindup, vy;
    MaterialPropertyBlock tint;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    // combat.js: dungeon claw aggro 3, wind-up 14 ticks, rake 18, recovery 22, at 60 Hz.
    const float Aggro = 3f * LuminarScale.Tile, Windup = 14f / 60f, Rake = 18f / 60f, Recover = 22f / 60f;

    void Awake()
    {
        motor = GetComponent<CharacterController>();
        Health = GetComponent<LuminarHealth>();
        tint = new MaterialPropertyBlock();
    }

    void Update()
    {
        if (!Health.Alive || player == null || !player.Health.Alive) return;
        if (rooted) return;
        float dt = Time.deltaTime, previous = elapsed;
        elapsed += dt;

        Vector3 delta = player.transform.position - transform.position;
        float height = Mathf.Abs(delta.y);
        delta.y = 0f;
        float gap = delta.magnitude;
        bool see = height < 1.1f * LuminarScale.Tile && !Physics.Linecast(transform.position + Vector3.up, player.transform.position + Vector3.up, walls, QueryTriggerInteraction.Ignore);
        Vector3 travel = Vector3.zero;

        if ((phase == Phase.Approach || phase == Phase.Windup) && gap > 0.001f && gap <= Aggro && see)
            transform.rotation = Quaternion.LookRotation(delta);

        switch (phase)
        {
            case Phase.Approach:
                if (!see || gap > Aggro) break;
                // JS press speed: 0.8 * (1/16) * 0.8 * 60 = 2.4. No patrol or pack circling.
                // Start closer than the JS 2.4 trigger to keep this simplified lunge threatening.
                if (gap > 1.32f * LuminarScale.Tile) travel = delta.normalized * Mathf.Min(2.4f * LuminarScale.Tile * dt, gap - 1.32f * LuminarScale.Tile);
                if (gap <= 1.36f * LuminarScale.Tile && Time.time >= nextWindup) Enter(Phase.Windup);
                break;

            case Phase.Windup:
                if (!see || gap > Aggro) Enter(Phase.Approach);
                else if (elapsed >= Windup) Enter(Phase.Rake);
                break;

            case Phase.Rake:
                // JS lunges on two beats; here it advances smoothly during the short rake.
                travel = transform.forward * (2.25f * LuminarScale.Tile * Mathf.Min(dt, Mathf.Max(0, Rake - previous)));
                if (see && gap < 1.25f * LuminarScale.Tile && gap > 0.001f && Vector3.Dot(transform.forward, delta / gap) > 0.3f
                    && (Crossed(previous, 5f / 60f) || Crossed(previous, 14f / 60f)))
                {
                    // combat.js: chapel 0 tier 0.70; claw multiplier 0.70; unarmored level 1.
                    int damage = Mathf.Max(1, Mathf.RoundToInt((8f + demonLevel * 0.7f) * 0.7f * 0.7f - player.defense * 0.5f));
                    if (player.ReceiveClaw(damage) == LuminarKnight.DefenseResult.Parry)
                    {
                        nextWindup = Time.time + 80f / 60f;
                        travel = Vector3.zero;
                        Enter(Phase.Stagger);
                    }
                }
                if (phase == Phase.Rake && elapsed >= Rake)
                {
                    nextWindup = Time.time + Recover + 1f; // deterministic low end of the JS random cooldown
                    Enter(Phase.Recover);
                }
                break;

            case Phase.Recover:
                if (elapsed >= Recover) Enter(Phase.Approach);
                break;

            case Phase.Stagger:
                if (elapsed >= 72f / 60f * (1f + LuminarSkills.Sum(b => b.staggerK))) Enter(Phase.Approach);   // + Off Balance, Relentless
                break;
        }

        if (motor.isGrounded && vy < 0f) vy = -2f;
        vy -= 17f * LuminarScale.Tile * dt;
        travel.y = vy * dt;
        motor.Move(travel);
    }

    bool Crossed(float previous, float at) => previous < at && elapsed >= at;

    public void ReceiveSword(int damage)
    {
        if (!Health.Hurt(damage)) return;
        if (!Health.Alive)
        {
            // a demon down is worth something: more for a stronger one
            if (player != null) { int xp = 6 + 4 * demonLevel; LuminarProgress.GainXp(player, xp); LuminarFx.Pop(player.gameObject, $"+{xp} XP", LuminarFx.Gold, false); }
            gameObject.SetActive(false); return;
        }
        if (phase == Phase.Windup || phase == Phase.Rake)
        {
            nextWindup = Time.time + 50f / 60f; // combat.js: a hit interrupts a claw's wind-up
            Enter(Phase.Recover);
        }
    }

    // the companion's pounce (or its roar): it reels, as from a parry
    public void Stagger() { if (Health != null && Health.Alive && !rooted) Enter(Phase.Stagger); }

    void Enter(Phase next)
    {
        phase = next;
        elapsed = 0f;
        if (tellMesh == null) return;
        if (next == Phase.Windup)
        {
            tint.Clear();
            tint.SetColor(BaseColor, new Color(1f, 0.2f, 0.2f));
            tellMesh.SetPropertyBlock(tint);
        }
        else tellMesh.SetPropertyBlock(null);
    }
}
