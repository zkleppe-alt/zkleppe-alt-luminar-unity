using UnityEngine;
using UnityEngine.InputSystem;

// A horse the knight can ride (E to mount). Carrying him: W A S D steer (camera-relative), V toggles a gallop, Space jumps
// a fence; Z or Ctrl puts him down (LuminarKnight.Dismount). It won't swim: it stops at deep water. Riderless, it stands.
// With boat set it's a rowing boat instead (Saltmere, your boat with the blue thwart): it sits on the water and goes only
// where there's water under it, V pulls hard, and Z or Ctrl steps you out onto dry land within reach (a quay, the steps,
// a beach, the grotto landing), not into the sea. It won't go past the bay: the swell out there is too much for her.
[RequireComponent(typeof(CharacterController))]
public sealed class LuminarSteed : MonoBehaviour
{
    public string steedName = "the horse";
    public Transform saddle;                 // the knight's feet go here, riding
    public float walk = 3.2f, trot = 6.5f, gallop = 11f;   // m/s
    public float turnRate = 160f;            // degrees a second at a walk (less at a gallop)
    public float jumpHeight = 1.1f;          // clears a fence or a low wall
    public bool boat;                        // a rowing boat, not a horse
    public float draft = 0.3f;               // boat: how deep her keel sits
    public float bayRadius = 700f;           // boat: how far from her mooring she'll go
    // the companion (LuminarCompanion): its final form is ridden, and every form follows you about when you're on foot
    public enum Gait { Land, Fly, Swim }
    public Gait gait = Gait.Land;            // Fly: the Great Dove and the Unicorn; Swim: the Sea Dragon
    public bool hasLead; public Vector3 lead; // riderless: walk (or fly) to here, keeping up
    public float hover = 1.6f;               // Fly, riderless: how high it keeps over the ground
    public float swimDepth = 0.75f;          // Swim: how deep the body rides below the surface
    public Transform ignore;                 // the knight (left out when it looks for the ground under it)
    bool landing; float altY;
    public bool Landing => landing;
    public void Land() { landing = true; }
    Vector3 home; Quaternion homeRot; float warnUntil;

    public LuminarKnight Rider { get; private set; }
    public float Speed => speed;                       // m/s along its facing
    // driven from outside (the joust: LuminarJoust moves it down the lists and says how fast); its own Update stands aside
    public bool puppet;
    public void PuppetSpeed(float s) { speed = s; }
    public bool Grounded => puppet || (motor != null && motor.isGrounded);
    public float Bob { get; private set; }             // how much the back is lifting this moment (the rider rises with it)
    CharacterController motor;
    float speed, vy;
    bool galloping;
    const float Gravity = 25f;

    void Awake() { motor = GetComponent<CharacterController>(); home = transform.position; homeRot = transform.rotation; }

    // the harbour lads row her back round to her mooring (when you've left her somewhere you can't walk to)
    public void ReturnHome()
    {
        if (Rider != null) return;
        motor.enabled = false; transform.SetPositionAndRotation(home, homeRot); motor.enabled = true; speed = 0f;
    }

    // boat: somewhere dry within a long step of the gunwale (a quay, steps, a beach), the nearest first
    public bool FindLanding(out Vector3 at)
    {
        at = transform.position;
        float water = transform.position.y + draft;
        float best = float.MaxValue; bool found = false;
        for (float r = 1.6f; r <= 3.6f; r += 0.5f)
            for (int k = 0; k < 16; k++)
            {
                Vector3 d = Quaternion.Euler(0, k * 22.5f, 0) * transform.forward;
                Vector3 p = transform.position + d * r;
                if (!Physics.Raycast(new Vector3(p.x, water + 4f, p.z), Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (hit.collider.transform.IsChildOf(transform) || hit.normal.y < 0.7f) continue;
                if (hit.point.y < water + 0.12f || hit.point.y > water + 2.2f) continue;
                if (LuminarWaterBody.SurfaceAt(hit.point, out float s2) && s2 > hit.point.y + 0.3f) continue;   // under water: not land
                if (Physics.CheckCapsule(hit.point + Vector3.up * 0.4f, hit.point + Vector3.up * 1.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                float score = r + Mathf.Abs(Vector3.SignedAngle(transform.forward, d, Vector3.up) - 90f) * 0.002f;
                if (score < best) { best = score; at = hit.point; found = true; }
            }
        return found;
    }

    public void Carry(LuminarKnight rider) { Rider = rider; galloping = false; if (rider == null) speed = 0f; }

    void Update()
    {
        if (puppet) return;
        float dt = Time.deltaTime;
        Vector2 axes = Vector2.zero; bool jump = false;
        if (Rider != null && (Rider.interactions == null || !Rider.interactions.ControlsLocked))
        {
            Keyboard k = Keyboard.current; Gamepad g = Gamepad.current;
            if (g != null) axes = g.leftStick.ReadValue();
            if (k != null)
            {
                axes.x += (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
                axes.y += (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
            }
            axes = Vector2.ClampMagnitude(axes, 1f);
            if ((k != null && k.vKey.wasPressedThisFrame) || (g != null && g.leftStickButton.wasPressedThisFrame)) galloping = !galloping;
            jump = (k != null && k.spaceKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame);
        }

        // steer toward where the stick points (camera-relative), turning like a horse, not spinning on the spot
        Quaternion planar = Rider != null && Rider.orbit != null ? Rider.orbit.Planar : Quaternion.identity;
        Vector3 wish = planar * new Vector3(axes.x, 0, axes.y);
        float target = 0f;
        bool climb = false, dive = false;
        if (Rider != null && (Rider.interactions == null || !Rider.interactions.ControlsLocked))
        {
            Keyboard k2 = Keyboard.current; Gamepad g2 = Gamepad.current;
            climb = (k2 != null && k2.spaceKey.isPressed) || (g2 != null && g2.buttonSouth.isPressed);
            dive = (k2 != null && k2.leftShiftKey.isPressed) || (g2 != null && g2.leftShoulder.isPressed);
        }
        if (Rider == null && hasLead)
        {
            Vector3 to = lead - transform.position; to.y = 0f; float d = to.magnitude;
            if (d > 1.4f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to / d), 420f * dt);
                float want = d > 9f ? gallop : d > 4f ? trot : walk * Mathf.Clamp01((d - 1.4f) / 1.2f + 0.3f);
                speed = Mathf.MoveTowards(speed, want * Mathf.Clamp01(0.2f + Vector3.Dot(transform.forward, to / d)), 14f * dt);
            }
            else speed = Mathf.MoveTowards(speed, 0f, 12f * dt);
            wish = Vector3.zero;
        }
        else if (wish.sqrMagnitude > 0.04f)
        {
            float rate = turnRate * (galloping ? 0.6f : 1f);
            Quaternion want = Quaternion.LookRotation(wish.normalized);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, rate * dt);
            float facing = Vector3.Dot(transform.forward, wish.normalized);   // slows while it comes round
            target = (galloping ? gallop : wish.magnitude > 0.7f ? trot : walk) * Mathf.Clamp01(0.25f + facing);
        }
        if (target <= 0f) galloping = false;
        if (!(Rider == null && hasLead)) speed = Mathf.MoveTowards(speed, target, (target > speed ? 6f : 10f) * dt);

        if (boat) { RowUpdate(dt); return; }
        if (gait == Gait.Fly) { FlyUpdate(dt, climb, dive); return; }
        if (gait == Gait.Swim && LuminarWaterBody.SurfaceAt(transform.position + Vector3.up * 0.2f, out float sw) && sw - GroundY(transform.position) > swimDepth + 0.35f)
        { SwimUpdate(dt, sw); return; }

        // it won't wade into water deeper than its chest
        Vector3 ahead = transform.position + transform.forward * 1.4f;
        if (gait == Gait.Land && LuminarWaterBody.SurfaceAt(ahead, out float surface) && surface - transform.position.y > 1.1f && speed > 0f) speed = 0f;

        if (motor.isGrounded && vy <= 0f) vy = jump ? Mathf.Sqrt(2f * Gravity * jumpHeight) : -2f;
        Vector3 move = transform.forward * (speed * dt);
        move.y = vy * dt;
        vy -= Gravity * dt;
        CollisionFlags hit = motor.Move(move);
        Bob = Mathf.Abs(Mathf.Sin(Time.time * Mathf.Lerp(4f, 9f, speed / gallop))) * Mathf.Lerp(0f, 0.06f, speed / gallop);
        if ((hit & CollisionFlags.Sides) != 0 && speed > walk) speed = walk;   // ran into something: pulled up short
    }

    // the boat: on the water, only where there is water enough under her keel, not past the bay
    void RowUpdate(float dt)
    {
        Vector3 ahead = transform.position + transform.forward * (Mathf.Sign(speed + 0.001f) * 2.2f);
        bool afloat = LuminarWaterBody.SurfaceAt(ahead, out float surfAhead);
        Terrain t = Terrain.activeTerrain;
        float groundAhead = t != null ? t.SampleHeight(ahead) + t.GetPosition().y : float.MinValue;
        if (speed != 0f && (!afloat || groundAhead > surfAhead - 0.12f)) { speed = 0f; Warn("She grounds on the shallows. Back her off, or step out if there's dry land."); }
        Vector3 flat = transform.position - home; flat.y = 0f;
        if (flat.magnitude > bayRadius && Vector3.Dot(flat, transform.forward * speed) > 0f) { speed = 0f; Warn("Past here the swell is too much for a rowing boat. Turn back into the bay."); }
        float y = transform.position.y;
        if (LuminarWaterBody.SurfaceAt(transform.position, out float surf)) y = surf - draft;
        Vector3 move = transform.forward * (speed * dt);
        move.y = y - transform.position.y;
        CollisionFlags hit = motor.Move(move);
        if ((hit & CollisionFlags.Sides) != 0) speed *= 0.3f;
        Bob = Mathf.Sin(Time.time * 1.7f) * 0.03f;
    }

    // the ground under a point (the terrain, a floor, a bridge), not this body or its rider
    public float GroundY(Vector3 at)
    {
        float best = float.MinValue;
        foreach (var h in Physics.RaycastAll(at + Vector3.up * 3f, Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(transform) || (ignore != null && h.collider.transform.IsChildOf(ignore))) continue;
            if (h.point.y > best) best = h.point.y;
        }
        if (best == float.MinValue) { Terrain t = Terrain.activeTerrain; best = t != null ? t.SampleHeight(at) + t.GetPosition().y : at.y - 1f; }
        return best;
    }
    public float Height => transform.position.y - GroundY(transform.position);
    public bool InDeepWater => gait == Gait.Swim && LuminarWaterBody.SurfaceAt(transform.position + Vector3.up * 0.2f, out float s) && s - GroundY(transform.position) > swimDepth + 0.35f;

    // on the wing: ridden, Space (A) climbs and Shift (LB) dives; riderless it keeps a little over the ground (or your shoulder);
    // landing comes straight down and sets you on your feet
    void FlyUpdate(float dt, bool climb, bool dive)
    {
        float ground = GroundY(transform.position + transform.forward * 0.8f);
        float y = transform.position.y, rate;
        if (landing)
        {
            rate = -7f;
            if (y - ground < 0.25f) { landing = false; var r = Rider; if (r != null) r.Dismount(); }
        }
        else if (Rider != null)
        {
            if (altY < ground + 0.3f) altY = Mathf.Max(y, ground + 0.3f);
            altY += ((climb ? 7f : 0f) - (dive ? 9f : 0f)) * dt;
            if (speed > walk && !dive) altY = Mathf.Max(altY, ground + 2.5f);   // on the wing it lifts clear of the ground
            altY = Mathf.Clamp(altY, ground + 0.05f, ground + 45f);
            rate = Mathf.Clamp((altY - y) * 3f, -9f, 9f);
        }
        else
        {
            float want = Mathf.Max(ground, hasLead ? lead.y : ground) + hover + Mathf.Sin(Time.time * 2.1f) * 0.12f;
            rate = Mathf.Clamp((want - y) * 4f, -8f, 8f);
            altY = y;
        }
        Vector3 move = transform.forward * (speed * dt); move.y = rate * dt;
        motor.Move(move);
        Bob = 0f;
    }

    // in deep water: it swims at the surface; ashore it walks as any beast does
    void SwimUpdate(float dt, float surface)
    {
        float want = surface - swimDepth;
        Vector3 move = transform.forward * (speed * dt); move.y = Mathf.Clamp((want - transform.position.y) * 4f, -4f, 4f) * dt;
        motor.Move(move);
        vy = 0f;
        Bob = Mathf.Sin(Time.time * 1.6f) * 0.04f;
    }

    void Warn(string text) { if (Time.time < warnUntil) return; warnUntil = Time.time + 3f; LuminarJournal.Toast(text); }
}
