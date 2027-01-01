using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// Your father's lyre (the browser's lyre.js): Tobias gives it to you (the flag "lyre"). Take it out anywhere and play. It
// is for rest, not for power: nothing it does wins a fight or changes the world. (David played for Saul, and he was
// refreshed: 1 Samuel 16:23.)
//   keyboard:   L take it out / put it away (Esc too) · 1 2 3 4 the four chords (I, IV, V, vi), Space strums the last again
//               Z X C V B N M , the eight strings (one octave of the key) · Q / E the key down / up a semitone
//   controller: d-pad right takes it out, Start puts it away · Y X B A the four chords · RT strum again · LB / RB key down / up
//               d-pad up, left, right, down: strings 1, 3, 5, 8
// While it's out the knight stands and plays (the controls are the lyre's). The songwriter and songbook come later.
public sealed class LuminarLyre : MonoBehaviour
{
    static readonly string[] Names = { "C", "D♭", "D", "E♭", "E", "F", "F♯", "G", "A♭", "A", "B♭", "B" };
    static readonly int[] Scale = { 0, 2, 4, 5, 7, 9, 11, 12 };
    static readonly (int deg, bool minor, string role, string key, string pad)[] Slots = { (0, false, "I", "1", "Y"), (5, false, "IV", "2", "X"), (7, false, "V", "3", "B"), (9, true, "vi", "4", "A") };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { var go = new GameObject("Luminar Lyre"); DontDestroyOnLoad(go); go.AddComponent<LuminarLyre>(); }

    public static bool IsOut { get; private set; }
    bool outNow { get => IsOut; set => IsOut = value; }
    int key, last = -1; AudioSource[] voices; int next; LuminarKnight knight; float shown;
    static GUIStyle label, small; static Texture2D white;

    void Awake()
    {
        voices = new AudioSource[8];
        for (int i = 0; i < voices.Length; i++) { voices[i] = gameObject.AddComponent<AudioSource>(); voices[i].playOnAwake = false; voices[i].spatialBlend = 0f; voices[i].volume = 0.8f; }
    }

    void Sound(int midi, float vol = 0.8f) { var v = voices[next]; next = (next + 1) % voices.Length; v.PlayOneShot(LuminarMusic.Pluck(midi), vol); }
    IEnumerator Strum(int slot)
    {
        last = slot; shown = Time.time;
        var s = Slots[slot]; int root = 48 + key + s.deg;
        int[] notes = { root, root + (s.minor ? 3 : 4), root + 7, root + 12 };
        foreach (int n in notes) { Sound(n, 0.6f); yield return new WaitForSecondsRealtime(0.028f); }
    }
    void String(int i) { Sound(60 + key + Scale[i], 0.85f); shown = Time.time; }

    void Update()
    {
        knight = LuminarKnight.Main;
        if (knight == null) { outNow = false; return; }
        var k = Keyboard.current; var g = Gamepad.current;
        bool toggle = (k != null && k.lKey.wasPressedThisFrame) || (g != null && (outNow ? g.startButton.wasPressedThisFrame : g.dpad.right.wasPressedThisFrame && !g.leftShoulder.isPressed));   // (with LB held it's the homestead's: build)
        if (!outNow)
        {
            if (!toggle || !LuminarStory.Flags.Contains("lyre")) return;
            var it = knight.interactions;
            if (it == null || it.ControlsLocked || knight.Move != LuminarKnight.Moves.Free || LuminarMenu.IsOpen || !knight.Health.Alive) return;
            outNow = true; it.ExternalLock = true;
            return;
        }
        if (toggle || (k != null && k.escapeKey.wasPressedThisFrame) || !knight.Health.Alive) { outNow = false; if (knight.interactions != null) knight.interactions.ExternalLock = false; return; }
        if (k != null)
        {
            var chords = new[] { k.digit1Key, k.digit2Key, k.digit3Key, k.digit4Key };
            for (int i = 0; i < 4; i++) if (chords[i].wasPressedThisFrame) StartCoroutine(Strum(i));
            if (k.spaceKey.wasPressedThisFrame && last >= 0) StartCoroutine(Strum(last));
            if (k.qKey.wasPressedThisFrame) { key = (key + 11) % 12; shown = Time.time; }
            if (k.eKey.wasPressedThisFrame) { key = (key + 1) % 12; shown = Time.time; }
            var strings = new[] { k.zKey, k.xKey, k.cKey, k.vKey, k.bKey, k.nKey, k.mKey, k.commaKey };
            for (int i = 0; i < 8; i++) if (strings[i].wasPressedThisFrame) String(i);
        }
        if (g != null)
        {
            if (g.buttonNorth.wasPressedThisFrame) StartCoroutine(Strum(0));
            if (g.buttonWest.wasPressedThisFrame) StartCoroutine(Strum(1));
            if (g.buttonEast.wasPressedThisFrame) StartCoroutine(Strum(2));
            if (g.buttonSouth.wasPressedThisFrame) StartCoroutine(Strum(3));
            if (g.rightTrigger.wasPressedThisFrame && last >= 0) StartCoroutine(Strum(last));
            if (g.leftShoulder.wasPressedThisFrame) key = (key + 11) % 12;
            if (g.rightShoulder.wasPressedThisFrame) key = (key + 1) % 12;
            if (g.dpad.up.wasPressedThisFrame) String(0);
            if (g.dpad.left.wasPressedThisFrame) String(2);
            if (g.dpad.right.wasPressedThisFrame) String(4);
            if (g.dpad.down.wasPressedThisFrame) String(7);
        }
    }

    static string Chord(int key, int slot) { var s = Slots[slot]; return Names[(key + s.deg) % 12] + (s.minor ? "m" : ""); }

    void OnGUI()
    {
        if (!outNow) return;
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, richText = true }; label.normal.textColor = new Color(0.95f, 0.91f, 0.82f);
            small = new GUIStyle(label) { fontSize = 17 }; small.normal.textColor = new Color(0.70f, 0.66f, 0.58f);
            white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply();
        }
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));
        Rect p = new Rect(560, 860, 800, 170);
        var o = GUI.color; GUI.color = new Color(0.08f, 0.07f, 0.06f, 0.86f); GUI.DrawTexture(p, white); GUI.color = o;
        GUI.Label(new Rect(p.x, p.y + 8, p.width, 30), $"Your father's lyre  ·  key of <color=#DDAA4C>{Names[key]}</color>  (Q / E, LB / RB)", label);
        for (int i = 0; i < 4; i++)
        {
            Rect c = new Rect(p.x + 40 + i * 185, p.y + 48, 165, 56);
            GUI.color = i == last && Time.time - shown < 0.4f ? new Color(0.86f, 0.68f, 0.30f, 0.9f) : new Color(0.2f, 0.18f, 0.15f, 0.95f); GUI.DrawTexture(c, white); GUI.color = o;
            GUI.Label(c, $"<b>{Chord(key, i)}</b>  <size=15>{Slots[i].key} · {Slots[i].pad}</size>", label);
        }
        GUI.Label(new Rect(p.x, p.y + 112, p.width, 26), "Strings: Z X C V B N M ,  (d-pad 1 3 5 8)   ·   Space / RT strum again", small);
        GUI.Label(new Rect(p.x, p.y + 136, p.width, 26), "L or Esc (Start) to put it away", small);
        GUI.matrix = keep;
    }
}
