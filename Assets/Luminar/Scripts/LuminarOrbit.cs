using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(-20)]
public sealed class LuminarOrbit : MonoBehaviour
{
    public Transform target;
    public LayerMask walls;               // Select ChapelWall. Exclude the knight and enemy.
    public float distance = 3f;           // chapel.js: cam.dist; 1 tile = 1 Unity unit for this slice
    public float pivotHeight = 1.25f;     // starter, sized to the 1.6-unit capsule
    public float yawStart;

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
        Mouse mouse = Mouse.current;
        Keyboard keys = Keyboard.current;
        if (keys != null && keys.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;

        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 delta = mouse.delta.ReadValue();
            // core.js: 0.0024 rad/pixel yaw, 0.0019 pitch, translated to Unity axes.
            yaw += delta.x * 0.0024f * Mathf.Rad2Deg;
            pitch -= delta.y * 0.0019f * Mathf.Rad2Deg;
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
        Vector3 pivot = target.position + Vector3.up * pivotHeight;
        Quaternion aim = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 back = aim * Vector3.back;
        float room = distance;
        if (Physics.SphereCast(pivot, 0.16f, back, out RaycastHit hit, distance, walls, QueryTriggerInteraction.Ignore))
            room = Mathf.Max(0.05f, hit.distance - 0.05f);
        actualDistance = room < actualDistance ? room : Mathf.MoveTowards(actualDistance, room, 5f * Time.deltaTime);
        transform.SetPositionAndRotation(pivot + back * actualDistance, aim);
    }
}
