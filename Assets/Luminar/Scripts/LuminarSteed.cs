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
    Vector3 home; Quaternion homeRot; float warnUntil;

    public LuminarKnight Rider { get; private set; }
    public float Speed => speed;                       // m/s along its facing
    public bool Grounded => motor != null && motor.isGrounded;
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
        if (wish.sqrMagnitude > 0.04f)
        {
            float rate = turnRate * (galloping ? 0.6f : 1f);
            Quaternion want = Quaternion.LookRotation(wish.normalized);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, rate * dt);
            float facing = Vector3.Dot(transform.forward, wish.normalized);   // slows while it comes round
            target = (galloping ? gallop : wish.magnitude > 0.7f ? trot : walk) * Mathf.Clamp01(0.25f + facing);
        }
        if (target <= 0f) galloping = false;
        speed = Mathf.MoveTowards(speed, target, (target > speed ? 6f : 10f) * dt);

        if (boat) { RowUpdate(dt); return; }

        // it won't wade into water deeper than its chest
        Vector3 ahead = transform.position + transform.forward * 1.4f;
        if (LuminarWaterBody.SurfaceAt(ahead, out float surface) && surface - transform.position.y > 1.1f && speed > 0f) speed = 0f;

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

    void Warn(string text) { if (Time.time < warnUntil) return; warnUntil = Time.time + 3f; LuminarJournal.Toast(text); }
}
