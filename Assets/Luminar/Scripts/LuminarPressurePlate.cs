using UnityEngine;

// A stone plate in the floor. Something standing on it (the knight, or a carried thing set down, or only a heavy thing
// if requireHeavy) presses it: it sinks, and its targets switch (a gate opens: shown when pressed / hidden when pressed).
// latch: once pressed it stays pressed (the gate stays open).
public sealed class LuminarPressurePlate : MonoBehaviour, ILuminarSwitch
{
    public Vector3 size = new Vector3(1.4f, 0.4f, 1.4f);   // the space above the plate that counts
    public bool requireHeavy;                               // only a crate or a stone will do (not the knight)
    public bool latch;
    public GameObject[] hideWhenPressed;                    // a gate's bars
    public GameObject[] showWhenPressed;
    public Transform plateVisual;
    public bool Pressed { get; private set; }
    public bool On => Pressed;
    Vector3 visualRest;

    void Awake()
    {
        if (plateVisual != null) visualRest = plateVisual.localPosition;
        Apply(false);
    }

    void FixedUpdate()
    {
        if (latch && Pressed) return;
        bool on = false;
        foreach (Collider c in Physics.OverlapBox(transform.position + Vector3.up * size.y / 2f, size / 2f, transform.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            var item = c.GetComponentInParent<LuminarCarryable>();
            if (item != null && !item.Held && !item.Socketed && (!requireHeavy || item.heavy)) { on = true; break; }
            if (!requireHeavy && c is CharacterController && c.GetComponent<LuminarKnight>() != null) { on = true; break; }
        }
        if (on != Pressed) { Pressed = on; Apply(on); if (on) LuminarJournal.Toast("Click. Something grinds open."); }
    }

    void Apply(bool on)
    {
        foreach (var g in hideWhenPressed) if (g != null) g.SetActive(!on);
        foreach (var g in showWhenPressed) if (g != null) g.SetActive(on);
        if (plateVisual != null) plateVisual.localPosition = visualRest + Vector3.down * (on ? 0.05f : 0f);
    }
}
