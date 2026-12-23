using UnityEngine;

// A stone plate in the floor. Something standing on it (the knight, or a carried thing set down, or only a heavy thing
// if requireHeavy) presses it: it sinks, and its targets switch (a gate opens: shown when pressed / hidden when pressed).
// latch: once pressed it stays pressed (the gate stays open).
public sealed class LuminarPressurePlate : MonoBehaviour, ILuminarSwitch
{
    public Vector3 size = new Vector3(1.6f, 0.4f, 1.6f);   // the space above the plate that counts
    public bool requireHeavy;                               // only a crate or a stone will do (not the knight)
    public bool latch;
    public GameObject[] hideWhenPressed = new GameObject[0];   // a gate's bars
    public GameObject[] showWhenPressed = new GameObject[0];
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
        bool on = Weighed();
        if (on != Pressed)
        {
            Pressed = on; Apply(on);
            LuminarJournal.Toast(on ? "Click. Something grinds open." : "The plate rises, and something grinds shut again.");
            Debug.Log($"[Luminar] {name} {(on ? "pressed" : "released")}.");
        }
    }

    // anything resting on the plate: a carried thing set down (by its bounds, and by what the physics finds there),
    // or the knight standing on it
    bool Weighed()
    {
        foreach (var item in LuminarCarryable.All)
        {
            if (item == null || item.Held || item.Socketed || (requireHeavy && !item.heavy)) continue;
            Bounds b = item.WorldBounds;
            if (b.min.y < transform.position.y + size.y + 0.3f && (Over(b.center) || Covers(b))) return true;
        }
        foreach (Collider c in Physics.OverlapBox(transform.position + Vector3.up * (size.y / 2f + 0.05f), new Vector3(size.x / 2f, size.y / 2f + 0.15f, size.z / 2f), transform.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore))
        {
            var item = c.GetComponentInParent<LuminarCarryable>();
            if (item != null && !item.Held && !item.Socketed && (!requireHeavy || item.heavy)) return true;
        }
        var k = LuminarKnight.Main;
        if (!requireHeavy && k != null && Over(k.transform.position) && Mathf.Abs(k.transform.position.y - transform.position.y) < 0.5f) return true;
        return false;
    }

    // a good part of its footprint on the plate (a crate set down a little off-centre still counts)
    bool Covers(Bounds b)
    {
        Vector3 c = transform.position;
        float ox = Mathf.Min(b.max.x, c.x + size.x / 2f) - Mathf.Max(b.min.x, c.x - size.x / 2f);
        float oz = Mathf.Min(b.max.z, c.z + size.z / 2f) - Mathf.Max(b.min.z, c.z - size.z / 2f);
        return ox > 0.25f && oz > 0.25f;
    }

    bool Over(Vector3 p)
    {
        Vector3 l = transform.InverseTransformPoint(p);
        return Mathf.Abs(l.x) < size.x / 2f + 0.15f && Mathf.Abs(l.z) < size.z / 2f + 0.15f;
    }

    void Apply(bool on)
    {
        if (hideWhenPressed != null) foreach (var g in hideWhenPressed) if (g != null) g.SetActive(!on);
        if (showWhenPressed != null) foreach (var g in showWhenPressed) if (g != null) g.SetActive(on);
        if (plateVisual != null) plateVisual.localPosition = visualRest + Vector3.down * (on ? 0.05f : 0f);
    }
}
