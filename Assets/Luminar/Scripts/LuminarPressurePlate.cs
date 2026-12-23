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
        // anything resting over the plate: its middle inside the plate's square, its bottom close to the plate
        foreach (var item in LuminarCarryable.All)
        {
            if (item == null || item.Held || item.Socketed || (requireHeavy && !item.heavy)) continue;
            Bounds b = item.WorldBounds;
            if (b.min.y < transform.position.y + size.y && (Over(b.center) || Covers(b))) { on = true; break; }
        }
        var k = LuminarKnight.Main;
        if (!on && !requireHeavy && k != null && Over(k.transform.position) && Mathf.Abs(k.transform.position.y - transform.position.y) < 0.4f) on = true;
        if (on != Pressed) { Pressed = on; Apply(on); if (on) { LuminarJournal.Toast("Click. Something grinds open."); Debug.Log($"[Luminar] {name} pressed."); } }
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
        foreach (var g in hideWhenPressed) if (g != null) g.SetActive(!on);
        foreach (var g in showWhenPressed) if (g != null) g.SetActive(on);
        if (plateVisual != null) plateVisual.localPosition = visualRest + Vector3.down * (on ? 0.05f : 0f);
    }
}
