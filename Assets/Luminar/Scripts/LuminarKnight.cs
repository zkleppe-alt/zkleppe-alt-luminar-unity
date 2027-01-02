using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

[RequireComponent(typeof(CharacterController), typeof(LuminarHealth))]
public sealed partial class LuminarKnight : MonoBehaviour
{
    public LuminarOrbit orbit;
    public LuminarClaw enemy;              // Current claw. Auto-picks the nearest living claw when empty or dead.
    public LuminarChapelEncounter chapel;
    public LuminarInteractor interactions;
    public Animator rollAnimator;          // Optional child Animator, root motion off.
    public bool showDebugHud = true;       // Uncheck when the Canvas HUD is wired.
    public bool IsDodging => dodgeLeft > 0f;
    public string Feedback => feedback;
    static readonly int Roll = Animator.StringToHash("Roll");
    static readonly int Backstep = Animator.StringToHash("Backstep");

    public LayerMask walls;
    public float baseSpeed = 4.6f * LuminarScale.Tile; // chapel.js: speed (tiles), in metres
    public float actorPace = 0.78f;        // core.js: FOOT_PACE with chapel actorS
    public int attack = 12;                // systems.json: level 1 with the Rusty Old Sword
    public int defense = 0;                // systems.json: unarmored level 1 (state.js recalc adds floor(1.5 per level) + gear)
    public int level = 1;                  // Display only here; stats are set directly above.
    public int potions = 0;                // systems.json POTIONS.potion
    public int potionHeal = 40;            // systems.json: Healing Potion +40 HP
    public int gold = 0;                   // state.js gold (finds and rewards; saving comes with the story data)
    public int xp = 0;                     // state.js xp (finds give 25)
    public GameObject guardVisual;         // Optional shield shape shown while guarding.

    public LuminarHealth Health { get; private set; }
    public enum DefenseResult { Miss, Hit, Block, Parry }

    const float JumpVelocity = 4.9f * LuminarScale.Tile, Gravity = 17f * LuminarScale.Tile; // core.js, same airtime
    // the blow he's in the middle of: a sword's one quick cut (combat.js: 11/60 and 24/60 s, 2.4 tiles, 86.4 degrees), or whatever the weapon in
    // his hand does (LuminarForgeRules.Next): the longsword's three in a row, or its great cut from a held press
    LuminarForgeRules.Blow blow = LuminarForgeRules.Next(ForgeClass.Sword, 0); int chain; float chainAt = -9f, charge = -1f, power = 1f, pressed; bool full, tapped;
    float HitAt => blow.at * pace; float SwingTime => blow.swing * pace; float Reach => blow.reach * LuminarScale.Tile * stretch; float ArcHalf => blow.arc;
    float pace = 1f, stretch = 1f, renewUntil = -9f, aegisUntil = -9f; int flowing, landed;   // his skills: quicker swings, a longer reach; Strength Renewed, Strong Tower; blows in a row, and blows in all
    ForgeClass InHand => forgeLoadout != null ? forgeLoadout.Kind : ForgeClass.Sword;
    public string WeaponId => LuminarForgeRules.Kinds[(int)InHand].id; public bool Met { get; private set; }   // Met: this blow has struck something (it checks on it)
    public bool TwoHanded => LuminarForgeRules.TwoHanded(InHand);
    public bool Charging => charge >= 0f && swingLeft > 0f; public float Charged => charge; public string BlowId => blow.id; public bool Loosed => blow.full > 0f;   // a held blow, let go
    public string PoseId => Charging && Time.time - pressed >= LuminarForgeRules.Tap ? LuminarForgeRules.Held(InHand)?.id ?? blow.id : blow.id;   // the blow whose shape his arms are in
     public float BlowAt => HitAt; public float BlowTime => swingLeft > 0f ? SwingTime - swingLeft : -1f; public float BlowSwing => SwingTime; public bool MoreToCome => bufferUntil > Time.time;
    const float DodgeTime = 9f / 60f, DodgeCooldown = 32f / 60f; // combat.js

    CharacterController motor;
    float vy, swingLeft, dodgeLeft, nextDodge, safeUntil, guardSince, bufferUntil;
    Vector3 dodgeDir;
    bool sprint, crouch, guarding, hitPending;
    string feedback = "";

    public LuminarHunt Hunt { get; private set; }   // his bow, and the hunt
    [System.NonSerialized] public LuminarMug Mug; public void Hint(string s) => feedback = s;
    public LuminarForgeLoadout forgeLoadout;         // what he has made at a forge, and which of it is in his hand (none: the old way of fighting, unchanged)

    void Awake()
    {
        Hunt = GetComponent<LuminarHunt>(); if (Hunt == null && GetComponent<LuminarInteractor>() != null) Hunt = gameObject.AddComponent<LuminarHunt>();
        if (forgeLoadout == null) forgeLoadout = GetComponent<LuminarForgeLoadout>(); if (forgeLoadout == null && GetComponent<LuminarInteractor>() != null) forgeLoadout = gameObject.AddComponent<LuminarForgeLoadout>();
        motor = GetComponent<CharacterController>(); transform.localScale = Vector3.one * LuminarScale.Stature; motor.stepOffset /= LuminarScale.Stature;   // (he still takes the same stairs)
        Health = GetComponent<LuminarHealth>(); if (GetComponent<LuminarSuit>() == null) gameObject.AddComponent<LuminarSuit>();   // the artist's armor, over the body he was built with
        Main = this;
        InitMoves(); LuminarFx.Warm();
    }

    void Update()
    {
        if (!Health.Alive || LuminarMenu.IsOpen) return;
        // Unity port: lets one knight fight a whole floor of claws (Part 1's slice had one).
        if (enemy == null || enemy.Health == null || !enemy.Health.Alive)
            enemy = LuminarClaw.Nearest(transform.position);

        if (interactions != null && interactions.ControlsLocked)
        {
            guarding = false;
            swingLeft = dodgeLeft = bufferUntil = 0f;
            hitPending = false;
            if (!Traversing) MoveWithGravity(Vector3.zero, false, Time.deltaTime);   // reading something under the water or on a ledge: stay put
            return;
        }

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
        Vector3 wish = (orbit == null ? Quaternion.identity : orbit.Planar) * new Vector3(axes.x, 0, axes.y); wish = Circle(axes, wish);

        bool wantsSprint = (k != null && k.vKey.wasPressedThisFrame) || (g != null && g.leftStickButton.wasPressedThisFrame);
        bool wantsCrouch = (k != null && k.leftCtrlKey.wasPressedThisFrame) || (g != null && g.rightStickButton.wasPressedThisFrame);
        // hanging, climbing, swimming or pulling himself up: the moves have the knight this frame (no sword, no guard)
        bool jumpPressed = (k != null && k.spaceKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame);
        if (Traversing) { guarding = false; swingLeft = dodgeLeft = bufferUntil = 0f; hitPending = false; TraverseUpdate(wish, axes, jumpPressed, wantsCrouch, wantsSprint, dt); return; }

        if (TrySitOnGround()) return;
        if (wantsSprint) { sprint = !sprint; if (sprint && crouch && !SetCrouch(false)) sprint = false; }
        if (wantsCrouch) ToggleCrouch(wish);

        bool guardInput = (m != null && m.rightButton.isPressed) || (k != null && k.kKey.isPressed) || (g != null && g.leftShoulder.isPressed);
        bool bowOut = Hunt != null && Hunt.Out;   // both hands on the bow: no shield, no sword
        if (bowOut) guardInput = false;
        if (guardInput && !guarding) guardSince = now;
        guarding = guardInput && Carried == null;   // hands full: no shield

        bool dodge = Carried == null && ((k != null && (k.leftAltKey.wasPressedThisFrame || k.cKey.wasPressedThisFrame)) || (g != null && g.buttonEast.wasPressedThisFrame));
        if (dodge && now >= nextDodge && dodgeLeft <= 0f && (Charging || swingLeft <= SwingTime / 2f))
        {
            swingLeft = 0f; charge = -1f; hitPending = false;
            bool moving = wish.sqrMagnitude > 0.1f * 0.1f;
            dodgeDir = moving ? wish.normalized : -transform.forward;
            if (moving) transform.rotation = Quaternion.LookRotation(dodgeDir);
            dodgeLeft = DodgeTime; nextDodge = now + DodgeCooldown * (1f - Mathf.Min(0.6f, LuminarSkills.Sum(b => b.rollK))); rollAt = now; Rolled9(moving);
            // Browser uses 26 ticks if the moving roll clip plays; keep Part 1's
            // moving-roll timing even on a capsule. Backstep uses 22 ticks.
            safeUntil = Mathf.Max(safeUntil, now + (moving ? 26f : 22f) / 60f);
            if (rollAnimator != null) rollAnimator.SetTrigger(moving ? Roll : Backstep);
            feedback = moving ? "Roll" : "Backstep";
        }

        StrikeTick(wish); FocusUpdate(k, m, g);
        SkillTick();
        if (dodgeLeft <= 0f && bowOut && Hunt.Aiming)   // aiming: he faces where he looks
            transform.rotation = Quaternion.RotateTowards(transform.rotation, orbit != null ? orbit.Planar : transform.rotation, 900f * dt);
        else if (dodgeLeft <= 0f && Focus != null)   // fixed on a foe: always facing it; W A S D close in, back off and circle
        {
            Vector3 toFoe = Focus.position - transform.position; toFoe.y = 0f;
            if (toFoe.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toFoe), 720f * dt);
        }
        else if (dodgeLeft <= 0f && wish.sqrMagnitude > 0f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(wish), 1080f * dt);

        bool swing = (m != null && (orbit == null ? Cursor.lockState == CursorLockMode.Locked : orbit.MouseWasLocked) && m.leftButton.wasPressedThisFrame)
                     || (k != null && k.jKey.wasPressedThisFrame)
                     || (g != null && (g.buttonWest.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame));
        if (bowOut || (Mug != null && Mug.InHand)) swing = false;   // a mug in his hand: that button sips (LuminarMug)
        if (Carried != null) { if (swing) Throw(wish); swing = false; }   // hands full: the strike button throws it
        if (swing) { pressed = now; if (swingLeft > 0f && charge < 0f) tapped = true; }   // a new press is for the next blow, never to hold back this one
        if (swing && swingLeft <= SwingTime * 0.6f) bufferUntil = now + 20f / 60f;
        if (swingLeft <= 0f && tapped && !bowOut && Carried == null) { tapped = false; if ((m != null && m.leftButton.isPressed) || (k != null && k.jKey.isPressed) || (g != null && (g.buttonWest.isPressed || g.rightTrigger.isPressed))) bufferUntil = now + 20f / 60f; }   // pressed early in the last blow and still held: it begins the next
        if (swingLeft <= 0f && dodgeLeft <= 0f && bufferUntil > now) { if (now - chainAt > LuminarForgeRules.Gap) chain = 0; blow = LuminarForgeRules.Next(InHand, chain++); power = blow.power * (blow.id == "cleave" ? 1f + LuminarSkills.Sum(b => b.cleaveK) : 1f); pace = 1f - Mathf.Min(0.4f, LuminarSkills.Sum(b => b.swingK)); stretch = 1f + LuminarSkills.Sum(b => b.reachK); charge = -1f; full = tapped = false; Met = false; swingLeft = SwingTime; hitPending = true; bufferUntil = 0f; StrikeBegin(axes); Aim(wish); }
        if (swingLeft > 0f) { chainAt = now; HeldBlow(k, m, g, guarding, dt); }

        // core.js walking uses the chapel speed and actor scale; combat.js slows guard and a swing.
        float mul = Charging ? 0.45f : swingLeft > 0f ? (swingLeft > SwingTime * 0.35f ? 0.25f : 0.6f) : guarding && LuminarSkills.Sum(b => b.guardMove) <= 0f ? Mathf.Min(0.92f, 0.6f * (TwoHanded ? 1f : LuminarShields.Now.move)) : 1f;
        mul *= Footwork(wish); mul *= LuminarMeals.Speed * (1f + LuminarSkills.Sum(b => b.moveK)); if (bowOut && Hunt.Aiming) { sprint = false; mul *= crouch ? 0.8f : 0.55f; }
        if (Carried != null && Carried.heavy) { sprint = false; mul *= 0.6f; jumpPressed = false; }   // a heavy load: slow, and no jumping
        Vector3 move = wish * (baseSpeed * actorPace * (crouch ? 0.45f : sprint ? 1f : 0.66f) * mul * dt);
        if (Sliding(ref move, dt)) jumpPressed = false;   // a slide carries him; no jumping out of it
        if (TryStartVault(jumpPressed, wish)) jumpPressed = false;
        if (Vaulting) move = VaultMove(wish, dt);

        bool rolledThisFrame = IsDodging;
        if (rolledThisFrame)
        {
            float step = Mathf.Min(dodgeLeft, dt);
            // Average of a linear easing curve, matching about 2.4 tiles from the JS's nine eased steps.
            float remaining = (dodgeLeft - step * 0.5f) / DodgeTime;
            move = dodgeDir * (22.5f * LuminarScale.Tile * (0.386111f + 0.65f * remaining) * step);
            dodgeLeft -= step;
        }

        if (!rolledThisFrame && !Vaulting) move += Special == LuminarStrikes.Eye ? Around(dt) : Spring(dt);   // the axe's splitter
        bool drink = (k != null && (k.qKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame)) || (g != null && g.rightShoulder.wasPressedThisFrame);
        if (drink) DrinkPotion();

        if (!rolledThisFrame && !Vaulting) move = IceMove(move, wish, dt);   // on ice: the slide carries him (LuminarKnight.Ice.cs)
        if (!rolledThisFrame && !onIce) move = EdgeGuard(move, wish);
        if (Traversing) return;   // crouched at an edge and kept going: he's lowered himself to hang
        MoveWithGravity(move, jumpPressed && !rolledThisFrame, dt);
        if (!rolledThisFrame && swingLeft <= 0f && TryTraverse(wish)) return;

        if (swingLeft <= 0f || Charging || Plunging) return;
        swingLeft = Mathf.Max(0f, swingLeft - dt);
        if (hitPending && SwingTime - swingLeft >= HitAt) { hitPending = false; ResolveSwing(); }
    }

    LuminarGifts gifts; public LuminarGifts Gifts { get { if (gifts == null) { gifts = GetComponent<LuminarGifts>(); if (gifts == null) gifts = gameObject.AddComponent<LuminarGifts>(); } return gifts; } }   // the great weapons'
    float Clean9 => forgeLoadout != null && forgeLoadout.Equipped != null ? forgeLoadout.Clean : attack;
    // what his skills add to every blow, as a share of it: his craft with this weapon, blows landed in a row, a draught just drunk, full health,
    // and the nearer he is to falling
    public float Zeal(bool close) => 1f + LuminarSkills.Sum(b => b.dmgK) + (close ? LuminarSkills.Sum(b => b.flow) * flowing : 0f) + (Time.time < renewUntil ? LuminarSkills.Sum(b => b.renew) : 0f)
        + (Health.HP >= Health.maxHP ? LuminarSkills.Sum(b => b.fullK) : 0f) + LuminarSkills.Sum(b => b.valor) * (1f - Health.HP / (float)Mathf.Max(1, Health.maxHP));
    // and for the one he strikes: not yet hurt, nearly down, or one of many
    public static float Mark(LuminarHealth h, int struck) => h == null ? 0f : (h.HP >= h.maxHP ? LuminarSkills.Sum(b => b.first) : h.HP * 3 < h.maxHP ? LuminarSkills.Sum(b => b.execute) : 0f) + LuminarSkills.Sum(b => b.crowd) * (struck - 1);
    void Fed() { float t = LuminarSkills.Sum(b => b.thirst); if (t <= 0f) return; int got = Health.Heal(Mathf.Max(1, Mathf.RoundToInt(Health.maxHP * t))); if (got > 0) LuminarFx.Pop(gameObject, $"+{got}", LuminarFx.Heal, false); }
    // Shake the Earth: those close by the one he strikes feel it too
    void Shake(LuminarClaw at, System.Collections.Generic.List<LuminarClaw> struck, int dmg)
    {
        float k = LuminarSkills.Sum(b => b.splash); if (k <= 0f) return; int part = Mathf.Max(1, Mathf.RoundToInt(dmg * k));
        foreach (var c in new System.Collections.Generic.List<LuminarClaw>(LuminarClaw.Live)) if (c != null && !struck.Contains(c) && c.Health != null && c.Health.Alive && Vector3.Distance(c.transform.position, at.transform.position) < 2.5f) { LuminarFx.Pop(c.gameObject, part.ToString(), LuminarFx.Damage, true); c.ReceiveSword(part); }
    }

    // the longsword's great cut and every other weapon's held blow: still pressed as the weapon comes back, he holds it there, and it falls when he lets go. Guard or roll lets it down.
    void HeldBlow(Keyboard k, Mouse m, Gamepad g, bool guard, float dt)
    {
        if (Special >= 0) return; var h = LuminarForgeRules.Held(InHand); if (h == null || blow == h || !hitPending) return; bool down = (m != null && m.leftButton.isPressed) || (k != null && k.jKey.isPressed) || (g != null && (g.buttonWest.isPressed || g.rightTrigger.isPressed));
        if (charge < 0f) { if (down && !tapped && (SwingTime - swingLeft >= h.least * pace || SwingTime - swingLeft + dt >= HitAt)) charge = 0f; return; }
        if (guard) { charge = -1f; swingLeft = 0f; hitPending = false; bufferUntil = 0f; return; }
        if (!down && Time.time - pressed < LuminarForgeRules.Tap) { tapped = true; charge = -1f; swingLeft = Mathf.Max(swingLeft, SwingTime - HitAt * 0.6f); return; }
        charge += dt * (1f + LuminarSkills.Sum(b => b.chargeK)); bufferUntil = 0f; if (down && charge < 4f) return;
        float held = charge + h.least; full = held >= h.most; blow = h; power = LuminarForgeRules.Charge(h, held) * (1f + LuminarSkills.Sum(b => b.heavyK)); charge = -1f; chain = 0; Met = false; TrumpetMaybe(); swingLeft = SwingTime; Aim(Vector3.zero);   // + Whirlwind
    }

    // he steps into every blow, toward the one he means; the axe's splitter and the spear's skewer, let go, carry him a long way. Short of the first in the way
    Vector3 Spring(float dt)
    {
        Vector3 back = knocked * dt; knocked *= Mathf.Exp(-9f * dt); if (swingLeft <= 0f || Charging || !hitPending || HitAt <= 0f) return back; float leap = Loosed ? blow.leap : 0f, most = leap, room = leap; bool one = meant != null && meant.isActiveAndEnabled && meant.Health.Alive;
        if (one) { Vector3 d = meant.transform.position - transform.position; d.y = 0f; float l = d.magnitude; if (l > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 340f * dt); if (leap <= 0f) most = Mathf.Clamp(l - blow.reach * 0.75f, 0.75f, 1.7f); room = Mathf.Max(0f, l - meant.Radius - Mathf.Min(1f, blow.reach - 1.2f)); }
        else if (leap <= 0f) return back; float step = Mathf.Min(most * dt / HitAt, room);
        void Near(Transform t) { if (t == null) return; Vector3 d = t.position - transform.position; if (Mathf.Abs(d.y) > 1.5f) return; d.y = 0f; if (Vector3.Angle(transform.forward, d) < 50f) step = Mathf.Min(step, Mathf.Max(0f, d.magnitude - blow.reach + 1.05f)); }
        if (!one) { foreach (var m in LuminarStrawMan.Live) Near(m.transform); if (chapel != null && chapel.CanTarget) Near(chapel.Guardian); } return back + transform.forward * step;
    }
    public float Spin => swingLeft > 0f && Loosed && !Charging && blow.spin && BlowTime < HitAt ? -360f * LuminarSwing.Spun(BlowTime, HitAt) : 0f;   // degrees, to his left
    public float Hop => swingLeft > 0f && Loosed && blow.hop > 0f && BlowTime < HitAt ? blow.hop * Mathf.Sin(Mathf.PI * Mathf.Clamp01(BlowTime / HitAt)) : 0f;   // and off the ground (metres)

    void DrinkPotion()
    {
        if (potions <= 0) { feedback = "No healing potions left"; return; }
        if (Health.HP >= Health.maxHP) { feedback = "Already at full health"; return; }
        potions--;
        int healed = Health.Heal(potionHeal); renewUntil = Time.time + 12f;   // Strength Renewed
        feedback = $"Potion: +{healed} HP ({potions} left)";
        LuminarFx.Pop(gameObject, $"+{healed}", LuminarFx.Heal, false);
    }

    [System.NonSerialized] Renderer[] guardSeen; bool guardShown;
    void LateUpdate()
    {
        bool show = guarding && !TwoHanded && Health != null && Health.Alive;
        if (guardVisual == null) return; if (guardSeen == null) { guardSeen = guardVisual.GetComponentsInChildren<Renderer>(true); foreach (var r in guardSeen) r.enabled = false; guardVisual.SetActive(true); }
        if (guardShown != show) { guardShown = show; foreach (var r in guardSeen) if (r != null) r.enabled = show; }   // (by its renderers: see LuminarFx)
    }

    void MoveWithGravity(Vector3 move, bool jump, float dt)
    {
        // a little forgiveness: jump just after running off an edge (coyote time), or just before landing (buffered)
        float now = Time.time;
        if (jump) jumpPressedAt = now;
        if (motor.isGrounded) groundedAt = now;
        if (now - groundedAt < LuminarMoves.Coyote && now - jumpPressedAt < LuminarMoves.Buffer && vy <= 0.5f)
        { vy = JumpVelocity; jumpPressedAt = groundedAt = -9f; }
        else if (motor.isGrounded && vy <= 0f) vy = -2f;
        move.y = vy * dt - 0.5f * Gravity * dt * dt;
        vy -= Gravity * dt;
        CollisionFlags touches = motor.Move(move);
        IceHit(touches);
        if ((touches & CollisionFlags.Above) != 0 && vy > 0f) vy = 0f;
        if ((touches & CollisionFlags.Below) != 0 && vy < 0f) vy = -2f;
    }

    bool InSwordArc(Transform target, out float squaredDistance)
    {
        Vector3 delta = target.position - transform.position;
        float height = Mathf.Abs(delta.y);
        delta.y = 0f;
        squaredDistance = delta.sqrMagnitude;
        return height <= 1.1f * LuminarScale.Tile && squaredDistance <= Reach * Reach
            && (squaredDistance < 0.0001f || Vector3.Angle(transform.forward, delta) <= ArcHalf)
            && !Physics.Linecast(transform.position + Vector3.up, target.position + Vector3.up, walls, QueryTriggerInteraction.Ignore);
    }

    // a demon is reached as the phone's arena has it: metres, not tiles, and its own thickness counts (the guardians keep the wider reach their fights were made for)
    bool InReach(LuminarClaw c, out float squaredDistance)
    {
        Vector3 d = c.transform.position - transform.position; float height = Mathf.Abs(d.y); d.y = 0f; squaredDistance = d.sqrMagnitude; float far = d.magnitude, size = c.Radius * Mathf.Max(1f, c.transform.localScale.x), arc = blow.arc >= 180f ? 180f : Mathf.Max(blow.arc, Mathf.Asin(Mathf.Min(0.99f, size / Mathf.Max(far, 0.01f))) * Mathf.Rad2Deg);
        return height <= 1.1f * LuminarScale.Tile && far <= blow.reach * stretch + size * 0.6f && (far < 0.01f || Vector3.Angle(transform.forward, d) <= arc) && !Physics.Linecast(transform.position + Vector3.up, c.transform.position + Vector3.up, walls, QueryTriggerInteraction.Ignore);
    }
    // the one he means as he strikes: his focus, or the nearest before him. He turns to it, and steps into the blow (Spring)
    LuminarClaw meant;
    void Aim(Vector3 wish)
    {
        meant = null; if (orbit != null && Focus != null) { meant = Focus.GetComponent<LuminarClaw>(); return; } Vector3 want = wish.sqrMagnitude > 0.01f ? wish : transform.forward; float best = float.MaxValue, far = blow.reach + 1.8f + (LuminarForgeRules.Held(InHand)?.leap ?? 0f);
        foreach (var c in LuminarClaw.Live) { if (c == null || c.Health == null || !c.Health.Alive) continue; Vector3 d = c.transform.position - transform.position; if (Mathf.Abs(d.y) > 1.5f) continue; d.y = 0f; float a = Vector3.Angle(want, d), l = d.magnitude; if (l > far || a > 110f) continue; float score = l + a * 0.019f; if (score < best) { best = score; meant = c; } }
        if (meant != null) { Vector3 d = meant.transform.position - transform.position; d.y = 0f; if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d); }
    }
    // knocked back by a blow (metres a second, dying away)
    Vector3 knocked; public void Shoved(Vector3 way, float speed) { way.y = 0f; if (way.sqrMagnitude > 0.001f) knocked = way.normalized * speed; }

    void ResolveSwing()
    {
        float bossDistance = float.PositiveInfinity, clawDistance = float.PositiveInfinity;
        bool boss = chapel != null && chapel.CanTarget && InSwordArc(chapel.Guardian, out bossDistance);
        // every living demon in the sword's arc, nearest first (not just the one the knight last had in mind)
        var struck = new System.Collections.Generic.List<LuminarClaw>();
        foreach (var c in LuminarClaw.Live)
            if (c != null && c.isActiveAndEnabled && c.Health != null && c.Health.Alive && InReach(c, out float d))
            { struck.Add(c); if (d < clawDistance) { clawDistance = d; enemy = c; } }
        bool claw = struck.Count > 0;
        bool crush = blow.crush || LuminarSkills.Sum(b => b.crushAll) > 0f;   // Master of the Mace
        if (full && Loosed) Gifts.Full(Mathf.RoundToInt(Clean9 * power * Zeal(true)));   // what a great weapon adds to a full held blow
        if (blow.ring) { Met = true; LuminarFx.Quake(transform, Reach, power, full); } else LuminarFx.Arc(transform, Reach, ArcHalf);
        // the Dark Paladin's reflections (Shadowmere): the nearest thing in the arc may be only a reflection
        if (chapel != null && chapel.InFight && chapel.reflections != null)
        {
            Transform refl = null; float rd = float.PositiveInfinity;
            foreach (var r in chapel.reflections)
                if (r != null && r.gameObject.activeInHierarchy && InSwordArc(r, out float d) && d < rd) { rd = d; refl = r; }
            if (refl != null && (!boss || rd < bossDistance) && (!claw || rd < clawDistance))
            {
                LuminarFx.Pop(refl.gameObject, "a reflection", LuminarFx.Muted, false);
                chapel.StrikeReflection(refl);
                feedback = "Only a reflection.";
                return;
            }
        }
        LuminarStrawMan straw = null; if (!boss && !claw) foreach (var m in LuminarStrawMan.Live) if (InSwordArc(m.transform, out _)) straw = m;   // nobody but the straw man
        if (!boss && !claw && straw == null) { feedback = ""; return; }

        bool forged = forgeLoadout != null && forgeLoadout.Equipped != null;   // a sword of his own making: its metal, then his level and learning (LuminarForgeRules)
        int damage = Mathf.Max(1, Mathf.RoundToInt(((forged ? forgeLoadout.Clean : attack) + Random.Range(-2, 3)) * power * Zeal(true)));            // combat.js: light x1.0, jitter -2 to +2; then the blow's own power
        float chance = 0.06f + LuminarSkills.Sum(b => b.crit) + LuminarGear.Crit + LuminarMeals.Crit; if (forged) chance = LuminarForgeRules.CritChance(chance, forgeLoadout.SpiritEquipped);
        bool crit = punishReady || Random.value < chance || (landed % 5 == 4 && LuminarSkills.Sum(b => b.fifth) > 0f);   // base crit + Keen Edge, Battle Fury...
        if (crit) damage = Mathf.RoundToInt(damage * (1.8f + LuminarSkills.Sum(b => b.critMult)));
        if (counterReady) damage = Mathf.RoundToInt(damage * (1f + LuminarSkills.Sum(b => b.counter)));   // Counter, after a parry
        punishReady = counterReady = false; Met = true; StrikeLanded();
        if (Gifts.Lit) { damage = Mathf.RoundToInt(damage * Gifts.Edge); Gifts.Daybreak(claw ? struck[0].transform.position : boss ? chapel.Guardian.position : straw.transform.position); } bool starfall = Gifts.Swing();   // Daystar, lit by a parry; the third blow of the star or the rod
        if (landed % 3 == 2) damage = Mathf.RoundToInt(damage * (1f + LuminarSkills.Sum(b => b.third)));   // Master of the Sword
        landed++; flowing = Mathf.Min(5, flowing + 1); if (landed % 5 == 0) Burst(LuminarSkills.Sum(b => b.radiant));   // Flow; Radiant Blade
        if (straw != null) { straw.Struck(damage, transform.forward); feedback = $"The straw man: {damage}"; return; }

        if (boss && (!claw || bossDistance <= clawDistance))
        {
            if (chapel.Reeling && forgeLoadout != null && forgeLoadout.Boost == "sent") damage = Mathf.RoundToInt(damage * 1.25f);   // Gideon's sword
            damage = Mathf.RoundToInt(damage * (1f + LuminarSkills.Sum(b => b.bossK) + Mark(chapel.guardianHealth, 1)));
            if (Special == LuminarStrikes.Reach) Drew(chapel.Guardian, null);
            int applied = chapel.ReceiveSword(damage, crush);
            if (applied > 0) LuminarFx.Pop(chapel.Guardian.gameObject, applied.ToString(), LuminarFx.Damage, true);
            else LuminarFx.Pop(chapel.Guardian.gameObject, chapel.MissWord, LuminarFx.Muted, false);
            feedback = applied > 0 ? $"Sword hit: {applied}" : "Guardian braced.";
            return;
        }

        bool anyDown = false;
        foreach (var c in struck)
        {
            int dmg = c.Staggered ? Mathf.RoundToInt(damage * (1.5f + LuminarSkills.Sum(b => b.openDmg))) : damage;   // parry opening (+ Opening Strike, Riposte)
            dmg = Mathf.RoundToInt(dmg * (1f + Mark(c.Health, struck.Count) + (c.name.Contains("Warden") ? LuminarSkills.Sum(b => b.bossK) : 0f)));
            if (c.Staggered && forgeLoadout != null && forgeLoadout.Boost == "sent") dmg = Mathf.RoundToInt(dmg * 1.25f);   // Gideon's sword
            bool reel = full || blow.reel || Random.value < LuminarSkills.Sum(b => b.reelK);   // a held blow at its full; the hammerfall; the hammer's Ringing Blow
            float heft = LuminarSwing.Of(WeaponId)?.heft ?? 0.15f, far = LuminarDemonRules.Shove(heft, power, c.Kind != null && c.Kind.red) * (1f + LuminarSkills.Sum(b => b.shoveK)); if (c.Boss == null && !c.Faded && !c.Blocks(transform.position)) LuminarFx.Pop(c.gameObject, dmg.ToString(), LuminarFx.Damage, true); // before it can vanish
            var took = c.Strike(dmg, transform.position, heft, far, blow.ring || blow.spin, crush, reel); if (orbit != null) orbit.Jolt(0.12f + 0.42f * heft * power / 2f); LuminarFx.Freeze(0.035f + 0.085f * heft + (blow.full > 0f ? 0.03f : 0f));
            if (took == LuminarClaw.Took.Broke) { LuminarFx.Pop(c.gameObject, "SHIELD BROKEN!", LuminarFx.Gold, false); LuminarHuntSound.Play("broken", 0.8f); continue; } if (took == LuminarClaw.Took.OnShield) { LuminarFx.Pop(c.gameObject, reel ? "guard knocked wide!" : "on the shield", reel ? LuminarFx.Gold : LuminarFx.Muted, false); LuminarHuntSound.Play("shield", 0.6f); continue; } LuminarHuntSound.Play("hit", 0.4f + 0.3f * heft);
            if (!c.Health.Alive) { anyDown = true; if (forgeLoadout != null && forgeLoadout.Boost == "mend" && Health.HP < Health.maxHP) LuminarFx.Pop(gameObject, $"+{Health.Heal(8)}", LuminarFx.Heal, false); Fed(); }   // General Aiden's
            if (Special == LuminarStrikes.Reach && c == struck[0]) Drew(c.transform, c); Shake(c, struck, dmg); Gifts.Landed(c, dmg, starfall && c == struck[0]);
        }
        feedback = !anyDown ? $"Sword hit: {damage}{(struck.Count > 1 ? $" (x{struck.Count})" : "")}"
                 : LuminarClaw.Remaining == 0 ? "Room clear!" : $"Demon down. {LuminarClaw.Remaining} left.";
    }

    public DefenseResult ReceiveClaw(int damage) => ReceiveStrike(damage);
    public void Shelter(float seconds) => safeUntil = Mathf.Max(safeUntil, Time.time + seconds);   // the dove's Cleansing: no blow can touch you

    public DefenseResult ReceiveStrike(int damage, bool unblockable = false)
    {
        if (!Health.Alive || LuminarWatch.On) return DefenseResult.Miss;
        if (Time.time < safeUntil)
        {
            // rolled clear just as the blow came: a perfect dodge (Punisher, Psalm of Mending, Holy Burst)
            if (Time.time - rollAt < 0.35f && !perfectThisRoll) { perfectThisRoll = true; OnTurnedBlow("Perfect dodge!"); if (LuminarSkills.Sum(b => b.punish) > 0) punishReady = true; }
            return DefenseResult.Miss;
        }
        var board = TwoHanded ? null : LuminarShields.Now; float parryWindow = 0.2f * (board != null ? board.parry : 1f) + (TwoHanded ? 0.04f : 0f) + LuminarSkills.Sum(b => b.parryMs) / 1000f;   // base 200 ms (+ Sure Guard, Watchful)
        if (!unblockable && guarding && Time.time - guardSince < parryWindow)
        {
            safeUntil = Time.time + 16f / 60f; parriedAt = Time.time;
            feedback = "Parry! Strike while it reels.";
            LuminarFx.Pop(gameObject, "Parry!", LuminarFx.Gold, false); LuminarSounds.Play("parry", 1.2f);
            if (LuminarSkills.Sum(b => b.counter) > 0) counterReady = true;
            aegisUntil = Time.time + 4f;   // Strong Tower
            Gifts.Parried();
            OnTurnedBlow(null);
            return DefenseResult.Parry;
        }
        bool holdsRed = unblockable && guarding && LuminarSkills.Sum(b => b.redBlock) > 0;   // Unbroken
        bool blocked = (!unblockable && guarding) || holdsRed;
        if (LuminarSpar.Running)   // on the threshing floor: a touch, and no harm done
        {
            safeUntil = Time.time + 0.7f; if (!blocked) { flowing = 0; LuminarSpar.Touched(); } LuminarFx.Pop(gameObject, blocked ? "turned" : "touched!", blocked ? LuminarFx.Muted : LuminarFx.Hurt, !blocked); LuminarSounds.Play("block", 1.1f); return blocked ? DefenseResult.Block : DefenseResult.Hit;
        }
        if (blocked) damage = holdsRed ? Mathf.Max(1, damage / 2) : Mathf.Max(1, Mathf.CeilToInt(damage * Mathf.Max(0.02f, (TwoHanded ? 0.22f : 0.1f * board.block) - LuminarSkills.Sum(b => b.blockK))));
        else if (unblockable && guarding && board == LuminarShields.Tower) damage = Mathf.Max(1, damage / 2);   // the tower takes the half of even a red blow
        damage = Mathf.Max(1, Mathf.RoundToInt(damage * (1f - Mathf.Min(0.6f, LuminarSkills.Sum(b => b.dmgReduce)))));   // Stand Firm, Iron Will...
        float off = (Health.HP * 3 < Health.maxHP ? LuminarSkills.Sum(b => b.grit) : 0f) + (Time.time < aegisUntil ? LuminarSkills.Sum(b => b.aegis) : 0f); if (off > 0f) damage = Mathf.Max(1, Mathf.RoundToInt(damage * (1f - off)));   // Grit, Strong Tower
        if (blocked) Answer(); else flowing = 0;
        // the companion: the turtle's shell takes a blow now and then; under the Shell Wall they land light
        int soaked = LuminarCompanion.Soak(damage, unblockable, out string shell);
        if (shell != null)
        {
            LuminarFx.Pop(gameObject, shell, LuminarFx.Heal, false);
            if (soaked <= 0) { safeUntil = Time.time + 16f / 60f; feedback = shell; return DefenseResult.Block; }
            damage = soaked;
        }
        // Living Water: once a fight (once a scene here), a blow that would fell you leaves you standing
        float revive = LuminarSkills.Sum(b => b.revive);
        if (revive > 0f && !revivedHere && damage >= Health.HP)
        {
            revivedHere = true;
            Health.SetHP(Mathf.Max(1, Mathf.RoundToInt(Health.maxHP * revive)));
            safeUntil = Time.time + 1f;
            feedback = "Living water: you stand.";
            LuminarFx.Pop(gameObject, "Living Water", LuminarFx.Heal, false);
            return DefenseResult.Block;
        }
        safeUntil = Time.time + 26f / 60f + (blocked ? 0f : LuminarSkills.Sum(b => b.safe)); // combat.js: chapel post-hit immunity (+ Rise Up)
        Health.Hurt(damage);
        LuminarFx.Pop(gameObject, blocked ? $"block {damage}" : $"-{damage}", blocked ? LuminarFx.Muted : LuminarFx.Hurt, !blocked);
        feedback = blocked ? $"Blocked: {damage}" : $"Hit: {damage}"; LuminarSounds.Play(blocked ? "block" : "hurt", blocked ? 1.2f : 1.6f);
        return blocked ? DefenseResult.Block : DefenseResult.Hit;
    }

    // Answer in Kind: what's caught on his guard goes back to whoever gave it
    void Answer()
    {
        float k = LuminarSkills.Sum(b => b.thorn); if (k <= 0f) return; int back = Mathf.Max(1, Mathf.RoundToInt(attack * k));
        if (chapel != null && chapel.InFight) { int got = chapel.PetStrike(back, 0f); if (got > 0) LuminarFx.Pop(chapel.Guardian.gameObject, got.ToString(), LuminarFx.Damage, true); return; }
        var c = LuminarClaw.Nearest(transform.position); if (c == null || Vector3.Distance(c.transform.position, transform.position) > 4f) return; LuminarFx.Pop(c.gameObject, back.ToString(), LuminarFx.Damage, true); c.ReceiveSword(back);
    }

    void OnGUI()
    {
        // Editor/desktop diagnostic HUD only. Replace with a Canvas for the real game.
        if (!showDebugHud || Health == null) return;
        GUI.Label(new Rect(12, 12, 300, 24), $"Knight: {Health.HP} / {Health.maxHP} HP");
        if (enemy != null && enemy.Health != null)
            GUI.Label(new Rect(12, 36, 300, 24), $"Claw: {enemy.Health.HP} / {enemy.Health.maxHP} HP");
        GUI.Label(new Rect(12, 60, 350, 24), Health.Alive ? feedback : "");
    }
}
