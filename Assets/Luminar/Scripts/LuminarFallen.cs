using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// When the knight's health is gone: he goes down, the light goes with him, a verse, and he gets up again (E, Y on a pad, or a click). Nothing he has found,
// opened or been told is lost. Out in the realm he wakes whole at the nearest village; down in a dungeon or a nave, where he last rested in there or at the
// way in, with the place's demons and its guardian back on their feet. F9 loads the last save instead.
public sealed class LuminarFallen : MonoBehaviour
{
    static LuminarFallen one;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make() { if (one != null) return; var go = new GameObject("Fallen, and up again"); DontDestroyOnLoad(go); one = go.AddComponent<LuminarFallen>(); }

    const float Drop = 0.7f, Dark = 1.6f, Read = 2.6f;   // seconds: to the ground, to black, until he may rise
    LuminarKnight man; float down = -1f, light; Quaternion stood; bool rising; static Texture2D white; static GUIStyle big, small;
    public static bool Down => one != null && one.down >= 0f;

    void Update()
    {
        var k = LuminarKnight.Main; if (light > 0f && down < 0f) light = Mathf.MoveTowards(light, 0f, Time.unscaledDeltaTime * 0.9f);
        if (k == null || k.Health == null) { if (man == null) down = -1f; return; }
        if (k.Health.Alive) { if (down >= 0f) { if (man == k && !rising) k.transform.rotation = stood; down = -1f; rising = false; } man = k; return; }
        if (down < 0f) { man = k; down = 0f; rising = false; stood = Quaternion.Euler(0f, k.transform.eulerAngles.y, 0f); }
        down += Time.unscaledDeltaTime; float g = Mathf.Clamp01(down / Drop); k.transform.rotation = stood * Quaternion.Euler(82f * g * g, 0f, 0f);   // down on his face
        light = Mathf.Clamp01((down - Drop) / Dark); if (rising || down < Drop + Read) return;
        var kb = Keyboard.current; var pad = Gamepad.current; var mouse = Mouse.current;
        if ((kb != null && (kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) || (pad != null && (pad.buttonNorth.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame)) || (mouse != null && mouse.leftButton.wasPressedThisFrame)) Rise(k);
    }

    void Rise(LuminarKnight k)
    {
        rising = true; k.transform.rotation = stood; var game = LuminarGame.Current; Time.timeScale = 1f;
        if (game == null) { SceneManager.LoadScene(SceneManager.GetActiveScene().name); return; }   // a test scene: from its beginning
        if (LuminarGame.Here != LuminarGame.World) { game.Again(); return; }
        // out in the realm: the nearest village
        k.Health.Rise(); k.Upright(); var travel = k.GetComponent<LuminarTravelKeys>(); Transform best = null; float near = float.MaxValue;
        if (travel != null && travel.stops != null) foreach (var s in travel.stops) { if (s == null) continue; float d = (s.position - k.transform.position).sqrMagnitude; if (d < near) { near = d; best = s; } }
        if (best != null) LuminarGame.Place(k, best.position + Vector3.up * 0.3f, stood.eulerAngles.y);
        down = -1f; rising = false; game.Save(); LuminarJournal.Toast("You were found, and carried here. You're whole again.");
    }

    void OnGUI()
    {
        if (light <= 0f || Event.current.type != EventType.Repaint) return; GUI.depth = -60; var keep = GUI.color; var was = GUI.matrix;
        if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
        GUI.color = new Color(0f, 0f, 0f, light * 0.94f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white);
        if (down >= 0f)
        {
            if (big == null) { big = new GUIStyle(GUI.skin.label) { fontSize = 34, alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Italic }; big.normal.textColor = new Color(0.97f, 0.90f, 0.70f); small = new GUIStyle(big) { fontSize = 22, fontStyle = FontStyle.Normal }; small.normal.textColor = new Color(0.90f, 0.88f, 0.82f); }
            float s = Screen.height / 1080f, wide = Screen.width / s; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f)); GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((down - Drop - 0.8f) / 0.8f));
            GUI.Label(new Rect(wide / 2f - 560f, 400f, 1120f, 110f), "“For a just man falleth seven times, and riseth up again.”", big); GUI.Label(new Rect(wide / 2f - 400f, 505f, 800f, 36f), "Proverbs 24:16", small);
            if (down > Drop + Read) GUI.Label(new Rect(wide / 2f - 500f, 640f, 1000f, 40f), "E / Y   Rise again" + (LuminarGame.HasSaved ? "          F9   Load the last save" : ""), small);
        }
        GUI.color = keep; GUI.matrix = was;
    }
}
