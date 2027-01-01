using UnityEngine;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// Market day (browser V309): once a week in each village, Hearthvale on Mondays, from morning till evening.
// The stalls fill, the sellers and the pedlar come, the fair games open; the rest of the week the stalls stand shuttered.
public sealed class LuminarMarket : MonoBehaviour
{
    public int weekday = 1;                 // Monday
    public float opens = 0.31f, closes = 0.74f;
    public GameObject[] open, shut;         // what shows on market day, and the rest of the week
    public string village = "Hearthvale";
    bool? was;

    public bool Open
    {
        get
        {
            var c = LuminarVillageClock.Main;
            return c != null && c.Weekday == weekday && c.Fraction >= opens && c.Fraction < closes;
        }
    }

    void Update()
    {
        bool now = Open;
        if (was == now) return;
        was = now;
        if (open != null) foreach (var g in open) if (g != null) g.SetActive(now);
        if (shut != null) foreach (var g in shut) if (g != null) g.SetActive(!now);
        if (now) LuminarJournal.Toast($"Market day in {village}! The square is busy.");
    }

    void OnGUI()
    {
        var c = LuminarVillageClock.Main;
        if (c == null) return;
        string text = $"{c.DayName}{(Open ? $" · market day in {village}" : "")}";
        if (!LuminarMenu.IsOpen && LuminarShip.Aboard == null) GUI.Note(0.03f, text, 1f);
    }
}
