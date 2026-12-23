using UnityEngine;
using UnityEngine.InputSystem;

// A horse the knight can ride (E to mount). Carrying him: W A S D steer (camera-relative), V toggles a gallop, Space jumps
// a fence; Z or Ctrl puts him down (LuminarKnight.Dismount). It won't swim: it stops at deep water. Riderless, it stands.
[RequireComponent(typeof(CharacterController))]
public sealed class LuminarSteed : MonoBehaviour
{
    public string steedName = "the horse";
    public Transform saddle;                 // the knight's feet go here, riding
    public float walk = 3.2f, trot = 6.5f, gallop = 11f;   // m/s
    public float turnRate = 160f;            // degrees a second at a walk (less at a gallop)
    public float jumpHeight = 1.1f;          // clears a fence or a low wall

    public LuminarKnight Rider { get; private set; }
    public float Speed => speed;                       // m/s along its facing
    public bool Grounded => motor != null && motor.isGrounded;
    public float Bob { get; private set; }             // how much the back is lifting this moment (the rider rises with it)
    CharacterController motor;
    float speed, vy;
    bool galloping;
    const float Gravity = 25f;

    void Awake() => motor = GetComponent<CharacterController>();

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
}
