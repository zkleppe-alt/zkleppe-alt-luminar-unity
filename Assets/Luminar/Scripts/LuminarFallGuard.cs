using UnityEngine;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// A safety net while the world is being built: if the knight drops through a gap in the ground,
// he is put back on the last spot he stood on, instead of falling forever.
[RequireComponent(typeof(CharacterController))]
public sealed class LuminarFallGuard : MonoBehaviour
{
    public float maxFallSeconds = 2.5f;     // longer than any real drop in the world so far
    CharacterController motor;
    Vector3 lastSafe;
    float fallingFor;
    string note; float noteUntil;

    LuminarKnight knight;
    void Awake() { motor = GetComponent<CharacterController>(); knight = GetComponent<LuminarKnight>(); lastSafe = transform.position; }

    void LateUpdate()
    {
        if (!motor.enabled) { fallingFor = 0; return; }     // carried by the lift, or teleporting
        if (knight != null && knight.Traversing) { fallingFor = 0; return; }   // hanging from a ledge or on the ivy: not falling
        if (motor.isGrounded) { lastSafe = transform.position; fallingFor = 0; return; }
        fallingFor += Time.deltaTime;
        Terrain t = Terrain.activeTerrain;
        bool underWorld = t != null && transform.position.y < t.SampleHeight(transform.position) + t.GetPosition().y - 40f;
        if (fallingFor < maxFallSeconds && !underWorld) return;
        motor.enabled = false;
        transform.position = lastSafe + Vector3.up * 0.3f;
        motor.enabled = true;
        fallingFor = 0;
        Debug.LogWarning($"Luminar: the knight fell out of the world near {lastSafe}; put back on solid ground.");
        note = "You slipped through a gap in the world: back on solid ground."; noteUntil = Time.time + 3f;
    }

    void OnGUI()
    {
        if (Time.time < noteUntil) GUI.Note(0.36f, note);
    }
}
