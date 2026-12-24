using UnityEngine;

// Sets "chapels:all" once all ten chapels are free (chapel:0 to chapel:9): the bronze doors of Hellgate's throne hall
// open on it (the finale, menu 30).
public sealed class LuminarAllChapels : MonoBehaviour
{
    public const string Flag = "chapels:all";
    float next;
    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + 1f;
        if (LuminarStory.Flags.Contains(Flag)) return;
        for (int i = 0; i < 10; i++) if (!LuminarStory.Flags.Contains("chapel:" + i)) return;
        LuminarStory.SetFlag(Flag);
        LuminarJournal.Toast("Every chapel in Luminar stands free. Far off in Hellgate, under the crater, the bronze doors of the throne hall stand open.");
    }
}
