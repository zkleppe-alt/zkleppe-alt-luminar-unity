using UnityEngine;

// The book that isn't one: pull it, and the case it stands in rolls aside (a LuminarLock waits on it).
public sealed class LuminarSecretBook : MonoBehaviour, ILuminarTalk, ILuminarSwitch
{
    public string flag; public Transform book; public LuminarUsePoint point;   // book: the spine that tips out as it's pulled
    [TextArea] public string[] lines;
    bool pulled; float u; Quaternion rest;
    public bool On => pulled;

    void Awake() { if (book != null) rest = book.localRotation; }
    void OnEnable() { LuminarGame.Applied += Recall; Recall(); }
    void OnDisable() => LuminarGame.Applied -= Recall;
    void Recall() { if (!string.IsNullOrEmpty(flag) && LuminarStory.Flags.Contains(flag)) { pulled = true; u = 1f; Pose(); } if (point != null) point.enabled = !pulled; }
    public void Talk(LuminarInteractor actor) { if (pulled) return; LuminarHuntSound.Play("wood", 0.6f); u = 0.01f; actor.Say("The bookcase", lines, () => { pulled = true; if (point != null) point.enabled = false; }); }
    void Update() { if (u > 0f && u < 1f) { u = Mathf.Min(1f, u + Time.deltaTime * 3f); Pose(); } }
    void Pose() { if (book != null) book.localRotation = rest * Quaternion.Euler(0f, 0f, -24f * u); }
}
