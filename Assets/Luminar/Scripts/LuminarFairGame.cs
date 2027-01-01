using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The fair games on market day (browser V309, no betting):
//   Test of Strength: a meter rises and falls; strike (E / Y) past 92% and the bell rings.
//   Ring Toss: a marker sweeps under five pegs; six rings; three ringers wins.
// A win gives a honey cake (it heals like a draught), once per market day.
public sealed class LuminarFairGame : MonoBehaviour
{
    public enum Kind { Strength, Rings }
    public Kind kind;
    public Transform bell;            // Strength: rung on a win (it swings)
    public Transform puck;            // Strength: rides up the post
    public float postHeight = 4.5f;

    bool playing;
    float meter;                      // 0..1 shown on screen
    string line = "";
    int ringers, rings;
    int wonOnDay = -1;

    public void Play(LuminarInteractor who)
    {
        if (!playing) StartCoroutine(kind == Kind.Strength ? Strength(who) : RingToss(who));
    }

    static bool Pressed() =>
        (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
        || (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);

    IEnumerator Begin(LuminarInteractor who)
    {
        playing = true;
        who.ExternalLock = true;
        yield return null;            // let go of the key that started it
        yield return null;
    }

    void End(LuminarInteractor who, bool won)
    {
        var clock = LuminarVillageClock.Main;
        int today = clock != null ? clock.day : 0;
        if (won && wonOnDay != today)
        {
            wonOnDay = today;
            var k = who.GetComponent<LuminarKnight>();
            if (k != null) k.potions++;
            LuminarJournal.Toast("You won a honey cake! (+1 healing)");
        }
        else if (won) LuminarJournal.Toast("Well struck! (One prize a market day.)");
        who.ExternalLock = false;
        playing = false;
    }

    IEnumerator Strength(LuminarInteractor who)
    {
        yield return Begin(who);
        line = "Test of Strength: strike when the meter is high!  (E / Y)";
        float t = Random.value * 3f;
        while (!Pressed()) { t += Time.deltaTime; meter = Mathf.Abs(Mathf.Sin(t * 2.6f)); yield return null; }
        float hit = meter;
        // the puck flies up the post
        if (puck != null)
        {
            Vector3 low = puck.localPosition;
            for (float u = 0; u < 1f; u += Time.deltaTime * 2.5f) { puck.localPosition = low + Vector3.up * (postHeight * hit * Mathf.Sin(u * Mathf.PI)); yield return null; }
            puck.localPosition = low;
        }
        bool won = hit >= 0.92f;
        if (won && bell != null) StartCoroutine(Ring());
        line = won ? $"DING! {Mathf.RoundToInt(hit * 100)}% — the bell rings!" : $"{Mathf.RoundToInt(hit * 100)}%. So close. Try again!";
        yield return new WaitForSeconds(1.6f);
        line = "";
        End(who, won);
    }

    IEnumerator Ring()
    {
        Quaternion rest = bell.localRotation;
        for (float u = 0; u < 1.5f; u += Time.deltaTime) { bell.localRotation = rest * Quaternion.Euler(0, 0, Mathf.Sin(u * 20f) * 25f * (1.5f - u)); yield return null; }
        bell.localRotation = rest;
    }

    IEnumerator RingToss(LuminarInteractor who)
    {
        yield return Begin(who);
        ringers = 0;
        for (rings = 6; rings > 0; rings--)
        {
            line = $"Ring Toss: throw when the marker is under a peg!  Rings {rings}, ringers {ringers}/3  (E / Y)";
            float t = Random.value * 2f;
            while (!Pressed()) { t += Time.deltaTime; meter = Mathf.PingPong(t * 0.9f, 1f); yield return null; }
            // five pegs at 0.1, 0.3, 0.5, 0.7, 0.9: a ringer within 0.035 of one
            float d = Mathf.Repeat(meter - 0.1f, 0.2f), nearest = Mathf.Min(d, 0.2f - d);
            bool ringer = nearest < 0.035f;
            if (ringer) ringers++;
            line = ringer ? "A ringer!" : "Clink — off the peg.";
            yield return new WaitForSeconds(0.7f);
            if (ringers >= 3) break;
        }
        bool won = ringers >= 3;
        line = won ? "Three ringers! A prize!" : $"{ringers} ringer{(ringers == 1 ? "" : "s")}. Better luck next time!";
        yield return new WaitForSeconds(1.6f);
        line = "";
        End(who, won);
    }

    static GUIStyle words; static GUIStyle Words() => words ?? (words = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter });
    void OnGUI()
    {
        if (!playing && line == "") return;
        var keep = GUI.matrix; float k9 = Screen.height / 1080f * 1.5f, w = 420, x = (Screen.width / k9 - w) / 2, y = 720f * 0.72f; GUI.matrix = Matrix4x4.Scale(new Vector3(k9, k9, 1f));
        GUI.Box(new Rect(x - 10, y - 34, w + 20, 76), "");
        GUI.Label(new Rect(x, y - 32, w, 28), line, Words());
        if (!playing) { GUI.matrix = keep; return; }
        GUI.Box(new Rect(x, y, w, 22), "");
        if (kind == Kind.Strength)
        {
            GUI.Box(new Rect(x + w * 0.92f, y, w * 0.08f, 22), "");   // the bell zone
            GUI.Box(new Rect(x, y, w * meter, 22), "");
        }
        else
        {
            for (int k = 0; k < 5; k++) GUI.Box(new Rect(x + w * (0.1f + k * 0.2f) - 3, y, 6, 22), "");
            GUI.Box(new Rect(x + w * meter - 2, y - 4, 4, 30), "");
        }
        GUI.matrix = keep;
    }
}
