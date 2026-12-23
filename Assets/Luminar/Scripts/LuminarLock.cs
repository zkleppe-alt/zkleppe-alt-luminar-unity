using UnityEngine;

// A door (or bars, or a gate) that opens when every one of its switches is on: plates pressed, braziers lit, the right
// skull or cross in every niche. The door slab can slide (down into the floor, say); other things can be hidden or shown.
// latch: once open it stays open, even if a brazier then gutters out.
public sealed class LuminarLock : MonoBehaviour
{
    public MonoBehaviour[] switches;         // each must be an ILuminarSwitch
    public Transform slide;                  // the door that moves
    public Vector3 slideBy = new Vector3(0, -3.2f, 0);
    public float slideSeconds = 1.4f;
    public GameObject[] hideWhenOpen, showWhenOpen;
    public bool latch = true;
    public string message = "Somewhere close, stone grinds on stone.";
    public bool Open { get; private set; }
    Vector3 rest; float u;

    void Awake() { if (slide != null) rest = slide.localPosition; Apply(); }

    void Update()
    {
        if (!(latch && Open))
        {
            bool all = switches != null && switches.Length > 0;
            if (all) foreach (var s in switches) if (!(s is ILuminarSwitch sw) || !sw.On) { all = false; break; }
            if (all != Open) { Open = all; Apply(); if (all && !string.IsNullOrEmpty(message)) LuminarJournal.Toast(message); }
        }
        if (slide != null)
        {
            u = Mathf.MoveTowards(u, Open ? 1f : 0f, Time.deltaTime / Mathf.Max(0.1f, slideSeconds));
            slide.localPosition = rest + slideBy * (u * u * (3f - 2f * u));
        }
    }

    void Apply()
    {
        if (hideWhenOpen != null) foreach (var g in hideWhenOpen) if (g != null) g.SetActive(!Open);
        if (showWhenOpen != null) foreach (var g in showWhenOpen) if (g != null) g.SetActive(Open);
    }
}
