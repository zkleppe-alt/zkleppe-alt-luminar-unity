using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(-20)]
public sealed class LuminarOrbit : MonoBehaviour
{
    public Transform target;
    public LayerMask walls;               // Select ChapelWall. Exclude the knight and enemy.
    public float distance = 3f * LuminarScale.Tile; // chapel.js: cam.dist (tiles), in metres
    public float pivotHeight = 1.5f;      // shoulder height of the 1.8 m knight
    public float shoulder = 0f;           // Sideways offset in metres; positive keeps the knight left of centre.
    public float yawStart;
    [System.NonSerialized] public float focusTall; float mix, near9, tall9;   // how much taller than a man it is; and the view easing out to take in the two of them
    public Transform focus;               // a foe the knight has fixed on: the camera swings round to keep it in view

    public Quaternion Planar => Quaternion.Euler(0f, yaw, 0f);
    public bool MouseWasLocked { get; private set; }

    // the bow (LuminarHunt): 0..1 into the aim, how far it's drawn, the sway of his hands (degrees), slower over a mark
    [System.NonSerialized] public float aim, pull, slow = 1f; [System.NonSerialized] public Vector2 sway; float kick;
    public Vector3 Forward => Quaternion.Euler(pitch + sway.y + kick, yaw + sway.x, 0f) * Vector3.forward;
    public float Back => actualDistance;   // how far behind him the camera stands
    public void Kick(float degrees) => kick = degrees;
    float jolt; public void Jolt(float much) => jolt = Mathf.Max(jolt, much);   // the ground shakes (the hammer): 1 is a hard one
    float levelling; public void Level() => levelling = 0.35f;   // as he draws, the view lifts from the ground at his feet to what's ahead (or every shaft would go into the turf)
    float Low => Mathf.Lerp(0.02f, -0.62f, aim > 0.01f ? 1f : 0f) * Mathf.Rad2Deg;   // with the bow up he can look up too

    float yaw, pitch, actualDistance;
    public void Face(float degrees) { yaw = degrees; owed = lastMove = Vector2.zero; }   // he has been set down somewhere: look the way he does

    public void Drift(float toYaw, float k, float toPitch, float k2) { yaw += Mathf.DeltaAngle(yaw, toYaw) * k; pitch = Mathf.Lerp(pitch, toPitch, k2); }   // (at the ship's wheel) the view comes round behind by itself

    // the mouse's (or a laptop's touch pad's) movement comes in lumps, a lot in one frame and none in the next: it's let out evenly over a few hundredths of a second, all of it, so
    // the view turns smoothly. A sudden leap as the pointer is caught or put back in the middle of the window isn't his hand, and is left out
    Vector2 owed, lastMove; int caught; float still;
    Vector2 Look(Mouse mouse)
    {
        if (mouse == null || Cursor.lockState != CursorLockMode.Locked) { owed = lastMove = Vector2.zero; caught = 3; return Vector2.zero; }
        Vector2 d = mouse.delta.ReadValue(); if (caught > 0) { caught--; d = Vector2.zero; } float most = Mathf.Max(260f, lastMove.magnitude * 6f); bool leap = d.sqrMagnitude > most * most; lastMove = d; if (leap) d = Vector2.zero;   // (a second one straight after is a real, fast turn)
        if (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame) still = 0.09f; if (still > 0f) { still -= Time.unscaledDeltaTime; if (d.sqrMagnitude < 60f * 60f) d *= 0.2f; }   // pressing a touch pad shoves the finger along it: a strike or a guard mustn't twitch the view
        owed += d; Vector2 now = owed * (1f - Mathf.Exp(-42f * Mathf.Min(Time.unscaledDeltaTime, 0.1f))); if (owed.sqrMagnitude < 0.01f) now = owed; owed -= now; return now;
    }

    static bool Windowed() => (LuminarCompanion.Main != null && LuminarCompanion.Main.Choosing) || LuminarShop.IsOpen || LuminarInnGames.IsOpen
        || (Main != null && Main.interactions != null && Main.interactions.ExternalLock && Cursor.lockState != CursorLockMode.Locked);   // the tournament, the duel, the joust, the melee, the homestead: they all hold him still while their buttons are up
    static LuminarKnight Main => LuminarKnight.Main;

    void Awake()
    {
        yaw = yawStart;
        pitch = 0.26f * Mathf.Rad2Deg;    // chapel.js: default orbit pitch (radians)
        actualDistance = distance;
        GetComponent<Camera>().fieldOfView = 55f; // core.js: vertical field of view
    }

    void Update()
    {
        MouseWasLocked = Cursor.lockState == CursorLockMode.Locked;
        if (LuminarMenu.IsOpen || LuminarWatch.On) return;   // the menu has the mouse; or he's watching a door open
        Mouse mouse = Mouse.current;
        Keyboard keys = Keyboard.current;
        if (Windowed()) return;           // so does any window with buttons (a click on one mustn't take the mouse away from it)
        if (keys != null && keys.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && !MouseWasLocked) Cursor.lockState = CursorLockMode.Locked;   // only if it isn't already: asking again on every blow makes some computers (Linux) seize the pointer afresh, and the game stops for a moment while they do

        Vector2 moved = Look(mouse);
        if (focus != null && target != null)
        {
            // fixed on a foe: it swings round behind him, quickest when it's far to go, gently when the two are close (the mouse and stick only tilt the view)
            Vector3 d = focus.position - target.position; d.y = 0f;
            float dt = Time.deltaTime, off = Mathf.DeltaAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), most = 252f * dt; if (d.sqrMagnitude > 0.01f) yaw += Mathf.Clamp(off * (1f - Mathf.Exp(-6.5f * dt)), -most, most) * Mathf.Clamp((d.magnitude - 0.5f) / 1.6f, 0.25f, 1f);
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked) pitch -= moved.y * 0.0019f * Mathf.Rad2Deg * LuminarMenu.MouseSensitivity * (LuminarMenu.InvertY ? -1f : 1f); if (Gamepad.current != null) pitch -= Curve(Gamepad.current.rightStick.ReadValue().y) * 1.5f * Mathf.Rad2Deg * dt;
            pitch = Mathf.Clamp(pitch, 0.02f * Mathf.Rad2Deg, 1.3f * Mathf.Rad2Deg);
            return;
        }
        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 delta = moved;
            // core.js: 0.0024 rad/pixel yaw, 0.0019 pitch, translated to Unity axes.
            float fine = Mathf.Lerp(1f, 0.55f * slow, aim);
            yaw += delta.x * 0.0024f * Mathf.Rad2Deg * LuminarMenu.MouseSensitivity * fine;
            pitch -= delta.y * 0.0019f * Mathf.Rad2Deg * LuminarMenu.MouseSensitivity * fine * (LuminarMenu.InvertY ? -1f : 1f);
        }

        Gamepad pad = Gamepad.current;
        if (pad != null)
        {
            Vector2 stick = pad.rightStick.ReadValue();
            // core.js: curved stick response and base angular speeds. No boost or smoothing here.
            float fine = Mathf.Lerp(1f, 0.42f * slow, aim);
            yaw += Curve(stick.x) * 3.4f * Mathf.Rad2Deg * Time.deltaTime * fine;
            pitch -= Curve(stick.y) * 1.5f * Mathf.Rad2Deg * Time.deltaTime * fine;
        }
        if (levelling > 0f) { levelling -= Time.deltaTime; if (pitch > 3f) pitch = Mathf.Lerp(pitch, 3f, 1f - Mathf.Exp(-9f * Time.deltaTime)); }
        if (aim > 0.01f || pitch >= 0.02f * Mathf.Rad2Deg) pitch = Mathf.Clamp(pitch, Low, 1.3f * Mathf.Rad2Deg);
        else pitch = Mathf.MoveTowards(pitch, 0.02f * Mathf.Rad2Deg, 90f * Time.deltaTime);   // the bow is down: ease back to the usual view
    }

    static float Curve(float x) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 1.7f);

    bool lensOut; float low;
    void LateUpdate()
    {
        if (target == null) return;
        kick *= Mathf.Exp(-9f * Time.deltaTime);
        Quaternion look = Quaternion.Euler(pitch + sway.y + kick, yaw + sway.x, 0f);
        float shoulder = Mathf.Lerp(this.shoulder, 0.87f, aim), distance; { float dt = Time.deltaTime; bool on = focus != null; mix = Mathf.MoveTowards(mix, on ? 1f : 0f, 4f * dt * Mathf.Max(0.15f, Mathf.Abs((on ? 1f : 0f) - mix))); if (on) { Vector3 f = focus.position - target.position; f.y = 0f; near9 += (f.magnitude - near9) * Mathf.Min(1f, dt * 4f); } tall9 += ((on ? focusTall : 0f) - tall9) * Mathf.Min(1f, dt * 3f); distance = Mathf.Lerp(this.distance + mix * (Mathf.Clamp(near9 - 3f, -0.4f, 2.2f) * 0.35f + tall9 * 1.1f), 1.95f, aim); }
        var lens = GetComponent<Camera>(); if (aim > 0.001f || lensOut) { lens.fieldOfView = 55f - 22f * aim * (0.45f + 0.55f * pull); lensOut = aim > 0.001f; }
        Vector3 side = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * shoulder;
        low = Mathf.MoveTowards(low, aim > 0.01f && LuminarKnight.Main != null && LuminarKnight.Main.transform == target && LuminarKnight.Main.Crouching ? 0.4f : 0f, 2f * Time.deltaTime);
        Vector3 pivot = target.position + Vector3.up * (pivotHeight - low + tall9 * 0.35f * (1f - aim));
        // Slide out to the shoulder first, stopping short of any wall, then pull back.
        if (shoulder != 0f && Physics.SphereCast(pivot, 0.16f, side.normalized, out RaycastHit sideHit, Mathf.Abs(shoulder), walls, QueryTriggerInteraction.Ignore))
            side = side.normalized * Mathf.Max(0f, sideHit.distance - 0.05f);
        pivot += side;
        Vector3 back = look * Vector3.back;
        float room = distance;
        if (Physics.SphereCast(pivot, 0.16f, back, out RaycastHit hit, distance, walls, QueryTriggerInteraction.Ignore))
            room = Mathf.Max(0.05f, hit.distance - 0.05f);
        actualDistance = room < actualDistance ? room : Mathf.MoveTowards(actualDistance, room, 5f * Time.deltaTime);
        jolt *= Mathf.Exp(-7f * Time.deltaTime); Vector3 shake = jolt < 0.01f ? Vector3.zero : look * new Vector3(Mathf.Sin(Time.time * 71f) * 0.05f, Mathf.Sin(Time.time * 93f) * 0.07f, 0f) * jolt;
        transform.SetPositionAndRotation(pivot + back * actualDistance + shake, look); LuminarWatch.Frame(transform);
    }
}
