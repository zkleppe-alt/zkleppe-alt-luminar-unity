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
    public string saveAs;                    // a story flag: once open it's open for good, whenever he comes back
    public bool Open { get; private set; }
    Vector3 rest; float u; bool waits;       // waits: it's to open, once the view has turned to it (LuminarWatch)

    void Awake() { if (slide != null) rest = slide.localPosition; Apply(); }
    void OnEnable() { LuminarGame.Applied += Recall; Recall(); }
    void OnDisable() => LuminarGame.Applied -= Recall;
    void Recall() { LuminarWatch.Quiet(1.2f); if (!string.IsNullOrEmpty(saveAs) && LuminarStory.Flags.Contains(saveAs)) { Open = true; u = 1f; if (slide != null) slide.localPosition = rest + slideBy; Apply(); } }

    void Update()
    {
        if (!(latch && Open))
        {
            bool all = switches != null && switches.Length > 0;
            if (all) foreach (var s in switches) if (!(s is ILuminarSwitch sw) || !sw.On) { all = false; break; }
            if (all != Open) { Open = all; if (all && !string.IsNullOrEmpty(saveAs)) LuminarStory.SetFlag(saveAs); if (all && latch && LuminarWatch.Begin(Door(), slide != null ? slideSeconds : 0.6f, Give)) waits = true; else if (all) Give(); else Apply(); }
        }
        if (slide != null)
        {
            u = Mathf.MoveTowards(u, Open && !waits ? 1f : 0f, Time.deltaTime / Mathf.Max(0.1f, slideSeconds));
            slide.localPosition = rest + slideBy * (u * u * (3f - 2f * u));
        }
    }

    // it gives: said, heard and seen
    void Give() { if (this == null) return; waits = false; Apply(); if (slide != null) LuminarHuntSound.Play("earth", 0.7f); if (!string.IsNullOrEmpty(message)) LuminarJournal.Toast(message); }
    Bounds Door()
    {
        if (slide != null) return LuminarWatch.Around(slide); var all = new System.Collections.Generic.List<Transform>(); if (hideWhenOpen != null) foreach (var g in hideWhenOpen) if (g != null) all.Add(g.transform);
        if (all.Count == 0 && showWhenOpen != null) foreach (var g in showWhenOpen) if (g != null) return new Bounds(g.transform.position + Vector3.up, Vector3.one * 2f); return LuminarWatch.Around(all.ToArray());
    }

    void Apply()
    {
        if (hideWhenOpen != null) foreach (var g in hideWhenOpen) if (g != null) g.SetActive(!Open);
        if (showWhenOpen != null) foreach (var g in showWhenOpen) if (g != null) g.SetActive(Open);
    }
}
