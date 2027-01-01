using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// Test helper for looking over the world: F (or the controller's View button) takes off and lands.
// While flying: WASD / left stick to move, mouse / right stick to look, Space / RT up, Ctrl / LT down,
// hold Shift / click the left stick to go 5x faster, mouse wheel changes speed.
// Landing puts the knight on the ground right under the camera. Not part of the real game.
[RequireComponent(typeof(Camera))]
public sealed class LuminarFlyCam : MonoBehaviour
{
    public LuminarKnight knight;
    public LuminarOrbit orbit;
    [Min(1f)] public float speed = 40f;       // metres per second
    public float fastMultiplier = 5f;

    public bool Flying { get; private set; }
    float yaw, pitch;

    void Update()
    {
        Keyboard k = Keyboard.current; Mouse m = Mouse.current; Gamepad g = Gamepad.current;
        bool toggle = (k != null && k.fKey.wasPressedThisFrame) || (g != null && g.selectButton.wasPressedThisFrame);
        if (LuminarLyre.IsOut || LuminarSongbook.IsOpen || LuminarBible.IsOpen) toggle = false;   // (Select and F are the songbook's then)
        if (LuminarShip.Aboard != null && !Flying) toggle = false;   // (and at the ship's wheel F fishes)
        if (toggle) { if (Flying) Land(); else TakeOff(); }
        if (!Flying) return;

        float dt = Time.unscaledDeltaTime;
        if (k != null && k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
        if (m != null && m.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
        if (m != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 d = m.delta.ReadValue();
            yaw += d.x * 0.12f; pitch -= d.y * 0.12f;
        }
        if (g != null)
        {
            Vector2 r = g.rightStick.ReadValue();
            yaw += r.x * 110f * dt; pitch -= r.y * 80f * dt;
        }
        pitch = Mathf.Clamp(pitch, -89f, 89f);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        if (m != null)
        {
            float wheel = m.scroll.ReadValue().y;
            if (wheel > 0.01f) speed = Mathf.Min(400f, speed * 1.25f);
            if (wheel < -0.01f) speed = Mathf.Max(5f, speed / 1.25f);
        }

        Vector3 move = Vector3.zero;
        if (k != null)
        {
            move.x += (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
            move.z += (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
            move.y += (k.spaceKey.isPressed ? 1 : 0) - (k.leftCtrlKey.isPressed ? 1 : 0);
        }
        if (g != null)
        {
            Vector2 l = g.leftStick.ReadValue();
            move.x += l.x; move.z += l.y;
            move.y += (g.rightTrigger.isPressed ? 1 : 0) - (g.leftTrigger.isPressed ? 1 : 0);
        }
        bool fast = (k != null && k.leftShiftKey.isPressed) || (g != null && g.leftStickButton.isPressed);
        Vector3 forward = transform.forward * move.z;           // W follows where you look, so you can dive
        Vector3 step = (transform.right * move.x + forward + Vector3.up * move.y);
        if (step.sqrMagnitude > 1f) step.Normalize();
        transform.position += step * speed * (fast ? fastMultiplier : 1f) * dt;
    }

    void TakeOff()
    {
        Flying = true;
        if (orbit != null) orbit.enabled = false;
        if (knight != null) knight.enabled = false;
        Vector3 e = transform.eulerAngles;
        yaw = e.y; pitch = e.x > 180f ? e.x - 360f : e.x;
        transform.position += Vector3.up * 25f;
    }

    void Land()
    {
        Flying = false;
        if (knight != null)
        {
            Vector3 p = transform.position;
            Terrain t = Terrain.activeTerrain;
            if (t != null) p.y = t.SampleHeight(p) + t.GetPosition().y;   // the ground itself, not a treetop
            else if (Physics.Raycast(p, Vector3.down, out RaycastHit hit, 5000f, ~0, QueryTriggerInteraction.Ignore)) p = hit.point;
            var motor = knight.GetComponent<CharacterController>();
            if (motor != null) motor.enabled = false;
            knight.transform.position = p + Vector3.up * 0.3f;
            knight.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (motor != null) motor.enabled = true;
            knight.enabled = true;
        }
        if (orbit != null) orbit.enabled = true;
    }

    void OnGUI()
    {
        if (!Flying) return;
        GUI.Note(0.93f, $"Flying at {speed:0} m/s ({transform.position.y:0} m up).  WASD move, mouse look, Space/Ctrl up/down, Shift fast, wheel speed.  F to land here.");
    }
}
