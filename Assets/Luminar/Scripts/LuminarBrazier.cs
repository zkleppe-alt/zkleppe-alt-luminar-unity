using UnityEngine;

// A brazier or a wall sconce. Light it with a lit torch (E), or light an unlit torch at it. A timed one gutters out after
// burnSeconds, so a set of them must all be burning at once to open their lock.
public sealed class LuminarBrazier : MonoBehaviour, ILuminarSwitch
{
    public bool lit;
    public float burnSeconds;                // 0: burns for ever
    public GameObject flame;                 // the fire (and its light)
    public bool On => lit;
    float outAt;

    void Awake() => SetLit(lit, quiet: true);

    public void SetLit(bool on) => SetLit(on, false);

    void SetLit(bool on, bool quiet)
    {
        lit = on;
        if (flame != null) flame.SetActive(on);
        if (on && burnSeconds > 0f) outAt = Time.time + burnSeconds;
        if (on && !quiet && burnSeconds > 0f) LuminarJournal.Toast($"It catches. It won't burn long ({burnSeconds:0} s).");
    }

    void Update()
    {
        if (lit && burnSeconds > 0f && Time.time > outAt) { SetLit(false, true); LuminarJournal.Toast("A brazier gutters out."); }
    }
}
