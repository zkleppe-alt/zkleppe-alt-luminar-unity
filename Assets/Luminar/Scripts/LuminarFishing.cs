using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// Sitting on a bank with a line in the water (the browser's pastimes.js fishing, cut down to what Eldan's first trial needs).
// Talk to the spot to cast: you sit, the float rides the water, and after a while (four to thirteen seconds) a fish bites.
// Press E (Y) within the moment and you land it; too slow, and it's gone. Common fish go in his bag, to cook at a
// campfire (LuminarCampfire). While Eldan's first trial is on, Old Abiel's pond holds the Golden Fish: a bite there is it about one
// time in four (has:goldenfish). Esc, B or moving off ends it.
public sealed class LuminarFishing : MonoBehaviour
{
    public string place = "the pond";
    public bool golden = true;                    // the Golden Fish swims here
    public string[] fish = { "a pond perch", "a little trout", "a fat roach", "a silver dace" };
    public Transform bob;                          // the float (shown while fishing)

    enum Phase { Off, Wait, Bite }
    Phase phase; float at, since; LuminarInteractor actor; string say = "";
    static GUIStyle style; static Texture2D white;

    public void Cast(LuminarInteractor by)
    {
        if (phase != Phase.Off || by == null) return;
        actor = by; actor.ExternalLock = true;
        phase = Phase.Wait; at = Time.time + Random.Range(4f, 13f); since = Time.time;
        say = $"You sit on the bank and cast into {place}. The float rides the water... (Esc to stop)";
        if (bob != null) bob.gameObject.SetActive(true);
    }

    void End(string toast)
    {
        phase = Phase.Off;
        if (actor != null) actor.ExternalLock = false;
        if (bob != null) bob.gameObject.SetActive(false);
        if (!string.IsNullOrEmpty(toast)) LuminarJournal.Toast(toast);
    }

    void Update()
    {
        if (phase == Phase.Off) return;
        var k = Keyboard.current; var g = Gamepad.current;
        if ((k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame)) { End("You reel in your line."); return; }
        bool pull = Time.time - since > 0.3f && ((k != null && k.eKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame));
        if (bob != null) bob.localPosition = new Vector3(bob.localPosition.x, (phase == Phase.Bite ? -0.12f : 0f) + Mathf.Sin(Time.time * (phase == Phase.Bite ? 18f : 1.6f)) * (phase == Phase.Bite ? 0.06f : 0.02f), bob.localPosition.z);
        if (phase == Phase.Wait)
        {
            if (pull) { at = Time.time + Random.Range(4f, 10f); say = "Too soon: nothing there yet. Wait for the float to dip..."; }
            else if (Time.time >= at) { phase = Phase.Bite; at = Time.time + 1.3f; say = "A bite! Press E (Y) now!"; }
            return;
        }
        if (pull)
        {
            var f = LuminarStory.Flags;
            if (golden && f.Contains("eldan:fish:on") && !f.Contains("has:goldenfish") && Random.value < 0.28f)
            {
                LuminarStory.SetFlag("has:goldenfish");
                End("A Golden Fish! It gleams in the light: surely the one Eldan spoke of.");
                LuminarJournal.Write("fish:golden", "Forest of Disillusionment", "I caught the Golden Fish in Old Abiel's pond. Abiel says forty years and never once. I must take it to Eldan.");
                if (LuminarGame.Current != null) LuminarGame.Current.Save();
            }
            else { int i = Random.Range(0, fish.Length); if (i < LuminarHuntRules.Fish.Length) LuminarGear.Add(LuminarHuntRules.Fish[i]); End($"You land {fish[i]}. It'll do for the pan."); }
        }
        else if (Time.time >= at) { phase = Phase.Wait; at = Time.time + Random.Range(4f, 12f); say = "It got away. You cast again and wait..."; }
    }

    void OnGUI()
    {
        if (phase == Phase.Off) return;
        if (style == null) { style = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter, wordWrap = true }; style.normal.textColor = new Color(0.95f, 0.92f, 0.84f); }
        if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));
        Rect r = new Rect(560, 820, 800, 80);
        var o = GUI.color; GUI.color = phase == Phase.Bite ? new Color(0.45f, 0.25f, 0.08f, 0.9f) : new Color(0.08f, 0.07f, 0.06f, 0.85f); GUI.DrawTexture(r, white); GUI.color = o;
        GUI.Label(new Rect(r.x + 16, r.y, r.width - 32, r.height), say, style);
        GUI.matrix = keep;
    }
}
