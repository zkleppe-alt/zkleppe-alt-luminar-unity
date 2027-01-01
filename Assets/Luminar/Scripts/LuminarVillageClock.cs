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
    public bool testKeys;                             // N jumps to dusk or dawn, M to the next market morning (world test scene)
    public int day = 1;                               // browser S.day: day % 7 == 1 is Monday, 0 the Lord's Day
    static readonly string[] DayNames = { "the Lord's Day", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
    public string DayName => DayNames[((day % 7) + 7) % 7];
    public int Weekday => ((day % 7) + 7) % 7;
    float sunDay = -1f;

    public static LuminarVillageClock Main { get; private set; }
    public bool Night => IsNight(Fraction, 0.80f, 0.27f);
    void Awake() { if (Main == null) Main = this; }

    public bool Paused => interactions != null && interactions.ControlsLocked && !LuminarShip.HandsFull;   // (sailing takes time, though his own feet are still)
    [System.NonSerialized] public float dim = 1f;   // cloud over the sun (LuminarWeather)
    public float Fraction => Mathf.Repeat(dayFraction, 1f);

    void Update()
    {
        if (advance && !Paused)
        {
            float next = dayFraction + Time.deltaTime / Mathf.Max(1f, secondsPerDay);
            if (next >= 1f) day++;
            dayFraction = Mathf.Repeat(next, 1f);
        }
        if (testKeys && Keyboard.current != null && LuminarShip.Aboard == null)
        {
            if (Keyboard.current.nKey.wasPressedThisFrame) { if (Night) SkipToMorning(); else dayFraction = 0.81f; }
            if (Keyboard.current.mKey.wasPressedThisFrame)
            {
                // the next Monday morning (today, if it's Monday before the market opens)
                if (!(Weekday == 1 && Fraction < 0.32f)) { day++; while (Weekday != 1) day++; }
                dayFraction = 0.33f;
            }
        }
        if (sun != null)
        {
            if (sunDay < 0) sunDay = sun.intensity;
            sun.intensity = Mathf.MoveTowards(sun.intensity, (Night ? sunDay * 0.12f : sunDay) * dim, Time.deltaTime * sunDay);
        }
    }

    // sleep: if it's evening, the next day's morning; after midnight, this morning
    public void SkipToMorning()
    {
        if (Fraction >= 0.5f) day++;
        dayFraction = 0.30f;
    }

    public static bool IsNight(float fraction, float go, float back) =>
        go > back ? fraction >= go || fraction < back : fraction >= go && fraction < back;
}
