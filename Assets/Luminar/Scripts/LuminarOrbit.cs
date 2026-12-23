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
    public Transform focus;               // a foe the knight has fixed on: the camera swings round to keep it in view

    public Quaternion Planar => Quaternion.Euler(0f, yaw, 0f);
    public bool MouseWasLocked { get; private set; }

    float yaw, pitch, actualDistance;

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
        if (LuminarMenu.IsOpen) return;   // the menu has the mouse
        Mouse mouse = Mouse.current;
        Keyboard keys = Keyboard.current;
        if (keys != null && keys.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;

        if (focus != null && target != null)
        {
            // fixed on a foe: look past the knight at it (the mouse and stick only tilt the view)
            Vector3 d = focus.position - target.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 300f * Time.deltaTime);
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked) pitch -= mouse.delta.ReadValue().y * 0.0019f * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(pitch, 0.02f * Mathf.Rad2Deg, 1.3f * Mathf.Rad2Deg);
            return;
        }
        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 delta = mouse.delta.ReadValue();
            // core.js: 0.0024 rad/pixel yaw, 0.0019 pitch, translated to Unity axes.
            yaw += delta.x * 0.0024f * Mathf.Rad2Deg * LuminarMenu.MouseSensitivity;
            pitch -= delta.y * 0.0019f * Mathf.Rad2Deg * LuminarMenu.MouseSensitivity * (LuminarMenu.InvertY ? -1f : 1f);
        }

        Gamepad pad = Gamepad.current;
        if (pad != null)
        {
            Vector2 stick = pad.rightStick.ReadValue();
            // core.js: curved stick response and base angular speeds. No boost or smoothing here.
            yaw += Curve(stick.x) * 3.4f * Mathf.Rad2Deg * Time.deltaTime;
            pitch -= Curve(stick.y) * 1.5f * Mathf.Rad2Deg * Time.deltaTime;
        }
        pitch = Mathf.Clamp(pitch, 0.02f * Mathf.Rad2Deg, 1.3f * Mathf.Rad2Deg);
    }

    static float Curve(float x) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 1.7f);

    void LateUpdate()
    {
        if (target == null) return;
        Quaternion aim = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 side = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * shoulder;
        Vector3 pivot = target.position + Vector3.up * pivotHeight;
        // Slide out to the shoulder first, stopping short of any wall, then pull back.
        if (shoulder != 0f && Physics.SphereCast(pivot, 0.16f, side.normalized, out RaycastHit sideHit, Mathf.Abs(shoulder), walls, QueryTriggerInteraction.Ignore))
            side = side.normalized * Mathf.Max(0f, sideHit.distance - 0.05f);
        pivot += side;
        Vector3 back = aim * Vector3.back;
        float room = distance;
        if (Physics.SphereCast(pivot, 0.16f, back, out RaycastHit hit, distance, walls, QueryTriggerInteraction.Ignore))
            room = Mathf.Max(0.05f, hit.distance - 0.05f);
        actualDistance = room < actualDistance ? room : Mathf.MoveTowards(actualDistance, room, 5f * Time.deltaTime);
        transform.SetPositionAndRotation(pivot + back * actualDistance, aim);
    }
}
