using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController), typeof(LuminarHealth))]
public sealed class LuminarKnight : MonoBehaviour
{
    public LuminarOrbit orbit;
    public LuminarClaw enemy;              // Current target. Auto-picks the nearest claw when empty or dead.
    public LayerMask walls;
    public float baseSpeed = 4.6f;         // chapel.js: speed
    public float actorPace = 0.78f;        // core.js: FOOT_PACE with chapel actorS
    public int attack = 12;                // systems.json: level 1 with the Rusty Old Sword
    public const int Defense = 0;          // systems.json: unarmored level 1

    public LuminarHealth Health { get; private set; }
    public enum DefenseResult { Miss, Hit, Block, Parry }

    const float JumpVelocity = 4.9f, Gravity = 17f;              // core.js
    const float HitAt = 11f / 60f, SwingTime = 24f / 60f;        // combat.js: effective light timings
    const float Reach = 2.4f, ArcHalf = 86.4f;                   // combat.js: 1.5 + 0.9; pi * 0.48 radians
    const float DodgeTime = 9f / 60f, DodgeCooldown = 32f / 60f; // combat.js

    CharacterController motor;
    float vy, swingLeft, dodgeLeft, nextDodge, safeUntil, guardSince, bufferUntil;
    Vector3 dodgeDir;
    bool sprint, crouch, guarding, hitPending;
    string feedback = "Find the claw demon.";

    void Awake()
    {
        motor = GetComponent<CharacterController>();
        Health = GetComponent<LuminarHealth>();
    }

    void Update()
    {
        if (!Health.Alive) return;
        // Unity port: lets one knight fight a whole floor of claws (the guide's slice had one).
        if (enemy == null || enemy.Health == null || !enemy.Health.Alive)
            enemy = LuminarClaw.Nearest(transform.position);

        Keyboard k = Keyboard.current; Mouse m = Mouse.current; Gamepad g = Gamepad.current;
        float dt = Time.deltaTime, now = Time.time;

        Vector2 axes = g == null ? Vector2.zero : g.leftStick.ReadValue();
        if (k != null)
        {
            axes.x += ((k.dKey.isPressed || k.rightArrowKey.isPressed) ? 1 : 0) - ((k.aKey.isPressed || k.leftArrowKey.isPressed) ? 1 : 0);
            axes.y += ((k.wKey.isPressed || k.upArrowKey.isPressed) ? 1 : 0) - ((k.sKey.isPressed || k.downArrowKey.isPressed) ? 1 : 0);
        }
        axes = Vector2.ClampMagnitude(axes, 1f);
        if (axes.sqrMagnitude < 0.08f * 0.08f) axes = Vector2.zero;
        Vector3 wish = (orbit == null ? Quaternion.identity : orbit.Planar) * new Vector3(axes.x, 0, axes.y);

        bool wantsSprint = (k != null && k.vKey.wasPressedThisFrame) || (g != null && g.leftStickButton.wasPressedThisFrame);
        bool wantsCrouch = (k != null && k.leftCtrlKey.wasPressedThisFrame) || (g != null && g.rightStickButton.wasPressedThisFrame);
        if (wantsSprint) { sprint = !sprint; if (sprint) crouch = false; }
        if (wantsCrouch) { crouch = !crouch; if (crouch) sprint = false; }

        bool guardInput = (m != null && m.rightButton.isPressed) || (g != null && g.leftShoulder.isPressed);
        if (guardInput && !guarding) guardSince = now;
        guarding = guardInput;

        bool dodge = (k != null && (k.leftAltKey.wasPressedThisFrame || k.cKey.wasPressedThisFrame)) || (g != null && g.buttonEast.wasPressedThisFrame);
        if (dodge && now >= nextDodge && dodgeLeft <= 0f && swingLeft <= SwingTime / 2f)
        {
            swingLeft = 0f; hitPending = false;
            dodgeDir = wish.sqrMagnitude > 0.04f ? wish.normalized : -transform.forward;
            if (wish.sqrMagnitude > 0.04f) transform.rotation = Quaternion.LookRotation(dodgeDir);
            dodgeLeft = DodgeTime; nextDodge = now + DodgeCooldown;
            safeUntil = Mathf.Max(safeUntil, now + (wish.sqrMagnitude > 0.04f ? 26f : 22f) / 60f);
            feedback = "Dodged";
        }

        if (dodgeLeft <= 0f && wish.sqrMagnitude > 0f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(wish), 1080f * dt);

        bool swing = (m != null && (orbit == null ? Cursor.lockState == CursorLockMode.Locked : orbit.MouseWasLocked) && m.leftButton.wasPressedThisFrame)
                     || (g != null && (g.buttonWest.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame));
        if (swing && swingLeft <= SwingTime * 0.6f) bufferUntil = now + 20f / 60f;
        if (swingLeft <= 0f && dodgeLeft <= 0f && bufferUntil > now) { swingLeft = SwingTime; hitPending = true; bufferUntil = 0f; }

        // core.js walking uses the chapel speed and actor scale; combat.js slows guard and a swing.
        float mul = swingLeft > 0f ? (swingLeft > SwingTime * 0.35f ? 0.25f : 0.6f) : guarding ? 0.6f : 1f;
        Vector3 move = wish * (baseSpeed * actorPace * (crouch ? 0.45f : sprint ? 1f : 0.66f) * mul * dt);

        if (dodgeLeft > 0f)
        {
            float step = Mathf.Min(dodgeLeft, dt);
            // Average of a linear easing curve, matching about 2.4 tiles from the JS's nine eased steps.
            float remaining = (dodgeLeft - step * 0.5f) / DodgeTime;
            move = dodgeDir * (22.5f * (0.386111f + 0.65f * remaining) * step);
            dodgeLeft -= step;
        }

        bool jump = (k != null && k.spaceKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame);
        if (motor.isGrounded && vy <= 0f) vy = jump && dodgeLeft <= 0f ? JumpVelocity : -2f;
        move.y = vy * dt - 0.5f * Gravity * dt * dt;
        vy -= Gravity * dt;

        CollisionFlags touches = motor.Move(move);
        if ((touches & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;
        if ((touches & CollisionFlags.Below) != 0 && vy < 0f) vy = -2f;

        if (swingLeft <= 0f) return;
        swingLeft = Mathf.Max(0f, swingLeft - dt);
        if (hitPending && SwingTime - swingLeft >= HitAt) { hitPending = false; ResolveSwing(); }
    }

    void ResolveSwing()
    {
        if (enemy == null || !enemy.Health.Alive) { feedback = "Miss"; return; }
        Vector3 delta = enemy.transform.position - transform.position;
        float height = Mathf.Abs(delta.y);
        delta.y = 0f;
        if (height > 1.1f || delta.sqrMagnitude > Reach * Reach
            || (delta.sqrMagnitude > 0.0001f && Vector3.Angle(transform.forward, delta) > ArcHalf)
            || Physics.Linecast(transform.position + Vector3.up, enemy.transform.position + Vector3.up, walls, QueryTriggerInteraction.Ignore))
        { feedback = "Miss"; return; }

        int damage = Mathf.Max(1, attack + Random.Range(-2, 3));            // combat.js: light x1.0, jitter -2 to +2
        if (Random.value < 0.06f) damage = Mathf.RoundToInt(damage * 1.8f); // starter stats + base crit
        if (enemy.Staggered) damage = Mathf.RoundToInt(damage * 1.5f);      // combat.js: parry opening
        enemy.ReceiveSword(damage);
        feedback = enemy.Health.Alive ? $"Sword hit: {damage}"
                 : LuminarClaw.Remaining == 0 ? "Room clear!" : $"Demon down. {LuminarClaw.Remaining} left.";
    }

    public DefenseResult ReceiveClaw(int damage)
    {
        if (!Health.Alive || Time.time < safeUntil) return DefenseResult.Miss;
        if (guarding && Time.time - guardSince < 0.2f) // combat.js: base parry window (200 ms)
        {
            safeUntil = Time.time + 16f / 60f;
            feedback = "Parry! Strike while it reels.";
            return DefenseResult.Parry;
        }
        if (guarding) damage = Mathf.Max(1, Mathf.CeilToInt(damage * 0.1f));
        safeUntil = Time.time + 26f / 60f; // combat.js: chapel post-hit immunity
        Health.Hurt(damage);
        feedback = guarding ? $"Blocked: {damage}" : $"Claw hit: {damage}";
        return guarding ? DefenseResult.Block : DefenseResult.Hit;
    }

    void OnGUI()
    {
        // Editor/desktop diagnostic HUD only. Replace with a Canvas for the real game.
        if (Health == null) return;
        GUI.Label(new Rect(12, 12, 300, 24), $"Knight: {Health.HP} / {Health.maxHP} HP");
        if (enemy != null && enemy.Health != null)
            GUI.Label(new Rect(12, 36, 300, 24), $"Claw: {enemy.Health.HP} / {enemy.Health.maxHP} HP");
        GUI.Label(new Rect(12, 60, 350, 24), Health.Alive ? feedback : "Knight down. Stop and restart Play Mode.");
    }
}
