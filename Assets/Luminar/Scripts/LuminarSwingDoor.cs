using UnityEngine;

// A house door that swings open as the knight comes up to it, and closes behind once he's gone (browser: "Go in").
public sealed class LuminarSwingDoor : MonoBehaviour
{
    public Transform hinge;          // the leaf hangs from this; it turns about y
    public float openAngle = 100f;   // swings inward (the leaf hangs from the left jamb, seen from outside)
    public float reach = 2.6f;       // metres from the doorway, either side
    public float speed = 240f;       // degrees a second
    public string requiredFlag;      // stays shut until the story sets this (the chapel, until it's cleansed)
    Transform knight;
    float angle; bool wasNear;

    void Start()
    {
        var k = FindFirstObjectByType<LuminarKnight>();
        if (k != null) knight = k.transform;
    }

    void Update()
    {
        if (hinge == null || knight == null) return;
        Vector3 d = knight.position - transform.position; d.y = 0;
        bool near = d.magnitude < reach && Mathf.Abs(knight.position.y - transform.position.y) < 2f
                    && (string.IsNullOrEmpty(requiredFlag) || LuminarStory.Flags.Contains(requiredFlag));
        if (near != wasNear) { if (near || d.magnitude < reach + 4f) LuminarSounds.Play("door", 0.6f); wasNear = near; }
        angle = Mathf.MoveTowards(angle, near ? openAngle : 0f, speed * Time.deltaTime);
        hinge.localRotation = Quaternion.Euler(0, angle, 0);
    }
}
