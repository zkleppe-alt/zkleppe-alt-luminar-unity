using UnityEngine;

// Shows its children only once a story flag is set (a reward chest that appears when the chapel is freed), or, inverted,
// only until it is.
public sealed class LuminarFlagShow : MonoBehaviour
{
    public string flag = "chapel:0";
    public bool invert;                       // shown until the flag is set instead (the man in the cage, before he's free)
    float next;
    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + 0.25f;
        bool on = LuminarStory.Flags.Contains(flag) != invert;
        foreach (Transform c in transform) if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
    }
}
