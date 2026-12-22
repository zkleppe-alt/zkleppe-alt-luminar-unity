using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(5)]
public sealed class LuminarVillageClock : MonoBehaviour
{
    [Range(0f, 1f)] public float dayFraction = 9f / 24f;
    [Min(1f)] public float secondsPerDay = 72f * 60f; // state.js
    public bool advance = true;
    public LuminarInteractor interactions;            // Freeze the clock during conversation or the trial.
    public Light sun;                                 // optional: dimmed at night
    public bool testKeys;                             // N jumps to dusk or dawn (world test scene)
    float sunDay = -1f;

    public static LuminarVillageClock Main { get; private set; }
    public bool Night => IsNight(Fraction, 0.80f, 0.27f);
    void Awake() { if (Main == null) Main = this; }

    public bool Paused => interactions != null && interactions.ControlsLocked;
    public float Fraction => Mathf.Repeat(dayFraction, 1f);

    void Update()
    {
        if (advance && !Paused) dayFraction = Mathf.Repeat(dayFraction + Time.deltaTime / Mathf.Max(1f, secondsPerDay), 1f);
        if (testKeys && Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame)
            dayFraction = Night ? 0.30f : 0.81f;
        if (sun != null)
        {
            if (sunDay < 0) sunDay = sun.intensity;
            sun.intensity = Mathf.MoveTowards(sun.intensity, Night ? sunDay * 0.12f : sunDay, Time.deltaTime * sunDay);
        }
    }

    public static bool IsNight(float fraction, float go, float back) =>
        go > back ? fraction >= go || fraction < back : fraction >= go && fraction < back;
}
