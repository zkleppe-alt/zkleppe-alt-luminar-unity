using UnityEngine;

// What an errand is looking for, where it lies (a boy hiding, a carved lamb on a tomb, a psalter behind a stone): shown
// until it's found, then gone (the boy runs home, the lamb's in your keeping).
public sealed class LuminarErrandSpot : MonoBehaviour
{
    public string errand;
    public GameObject[] hideWhenFound;
    void OnEnable() { LuminarGame.Applied += Refresh; LuminarStory.Changed += Refresh; Refresh(); }
    void OnDisable() { LuminarGame.Applied -= Refresh; LuminarStory.Changed -= Refresh; }
    void Refresh()
    {
        bool found = LuminarErrands.Found(errand);
        if (hideWhenFound != null) foreach (var g in hideWhenFound) if (g != null) g.SetActive(!found);
    }
}
