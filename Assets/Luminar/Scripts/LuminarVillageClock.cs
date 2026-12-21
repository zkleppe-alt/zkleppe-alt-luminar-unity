using UnityEngine;

[DefaultExecutionOrder(5)]
public sealed class LuminarVillageClock : MonoBehaviour
{
    [Range(0f, 1f)] public float dayFraction = 9f / 24f;
    [Min(1f)] public float secondsPerDay = 72f * 60f; // state.js
    public bool advance = true;
    public LuminarInteractor interactions;            // Freeze the clock during conversation or the trial.

    public bool Paused => interactions != null && interactions.ControlsLocked;
    public float Fraction => Mathf.Repeat(dayFraction, 1f);

    void Update()
    {
        if (advance && !Paused) dayFraction = Mathf.Repeat(dayFraction + Time.deltaTime / Mathf.Max(1f, secondsPerDay), 1f);
    }

    public static bool IsNight(float fraction, float go, float back) =>
        go > back ? fraction >= go || fraction < back : fraction >= go && fraction < back;
}
