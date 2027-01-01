using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// Test helper for the big world: T jumps to the next village plot, Shift+T to the previous one.
// Saves walking two kilometres between checks. Not part of the real game.
public sealed class LuminarTravelKeys : MonoBehaviour
{
    public Transform[] stops;   // village plots in chapter order
    public string[] names;
    int index;
    string shown;
    float shownUntil;

    void Update()
    {
        Keyboard k = Keyboard.current;
        if (k == null || stops == null || stops.Length == 0 || !k.tKey.wasPressedThisFrame) return;
        index = (index + (k.shiftKey.isPressed ? stops.Length - 1 : 1)) % stops.Length;
        var knight = GetComponent<LuminarKnight>();
        if (knight != null && knight.Traversing) return;        // get down off the horse, out of the water, off the bench first
        var motor = GetComponent<CharacterController>();
        if (motor != null) motor.enabled = false;              // a CharacterController ignores teleports while enabled
        transform.position = stops[index].position + Vector3.up * 0.3f;
        if (motor != null) motor.enabled = true;
        shown = names != null && index < names.Length ? names[index] : stops[index].name;
        shownUntil = Time.time + 2.5f;
    }

    void OnGUI()
    {
        if (Time.time > shownUntil || string.IsNullOrEmpty(shown)) return;
        GUI.Note(0.3f, "Travelled to " + shown);
    }
}
