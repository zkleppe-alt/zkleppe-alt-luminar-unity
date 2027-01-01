using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// Your father's lyre (the browser's lyre.js): Tobias gives it to you (the flag "lyre"). Take it out anywhere and play. It
// is for rest, not for power: nothing it does wins a fight or changes the world. (David played for Saul, and he was
// refreshed: 1 Samuel 16:23.)
//   keyboard:   L take it out / put it away (Esc too) · 1 2 3 4 the four chords (I, IV, V, vi), Space strums the last again
//               Z X C V B N M , the eight strings (one octave of the key) · Q / E the key down / up a semitone · Tab the songbook
//   controller: d-pad right takes it out, Start puts it away · Y X B A the four chords · RT strum again · LB / RB key down / up
//               d-pad up, left, right, down: strings 1, 3, 5, 8 · Select (View) the songbook
// He holds it in his left arm, and his right hand goes to the strings as they sound. The songs he writes are LuminarSongs, and the book they're written in LuminarSongbook.
[DefaultExecutionOrder(68)]   // his hands close after everything else has had them (LuminarBody, LuminarGrip, LuminarHands)
public sealed class LuminarLyre : MonoBehaviour
{
    static readonly (string key, string pad)[] Slots = { ("1", "Y"), ("2", "X"), ("3", "B"), ("4", "A") };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { var go = new GameObject("Luminar Lyre"); DontDestroyOnLoad(go); go.AddComponent<LuminarLyre>(); }

    public static bool IsOut { get; private set; }
    bool outNow { get => IsOut; set => IsOut = value; }
    public LuminarSongPlayer Player { get; private set; } LuminarSongbook book;
    int key, last = -1; bool upNext; LuminarKnight knight; float shown;
    static GUIStyle label, small; static Texture2D white;

    void Awake() { Player = LuminarSongPlayer.On(gameObject, false); Player.Struck = (c, m) => { if (c >= 0) Sweep(false); else Touch(System.Array.IndexOf(m, true)); if (c >= 0) { last = c; shown = Time.time; } }; book = gameObject.AddComponent<LuminarSongbook>(); book.lyre = this; }

    void Strum(int slot, bool again = false) { bool up = again && (upNext = !upNext); if (!again) upNext = false; last = slot; shown = Time.time; Player.Chord(slot, key, 0, again ? 0.8f : 0.95f, up); Sweep(up); }
    void String(int i) { Player.String(i, key); shown = Time.time; Touch(i); }

    void Away() { Player.Hush(); outNow = false; if (rig != null) rig.after -= Hold; rig = null; if (held != null) held.gameObject.SetActive(false); if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = false; }
    void Update()
    {
        var was = knight; knight = LuminarKnight.Main;
        if (knight == null || (outNow && was != knight)) { if (outNow) Away(); return; }
        if (LuminarSongbook.IsOpen) return;   // the book has the keys
        var k = Keyboard.current; var g = Gamepad.current;
        bool toggle = (k != null && k.lKey.wasPressedThisFrame) || (g != null && (outNow ? g.startButton.wasPressedThisFrame : g.dpad.right.wasPressedThisFrame && !g.leftShoulder.isPressed));   // (with LB held it's the homestead's: build)
        if (!outNow)
        {
            if (!toggle || !LuminarStory.Flags.Contains("lyre")) return;
            var it = knight.interactions;
            if (it == null || it.ControlsLocked || (knight.Move != LuminarKnight.Moves.Free && knight.Move != LuminarKnight.Moves.Sit) || LuminarMenu.IsOpen || !knight.Health.Alive) return;
            if ((knight.Hunt != null && knight.Hunt.Out) || (knight.Mug != null && knight.Mug.InHand) || knight.Carrying) { LuminarJournal.Toast("Your hands are full."); return; }
            outNow = true; it.ExternalLock = true; rig = knight.GetComponentInChildren<LuminarRig>(); if (rig != null) { rig.after -= Hold; rig.after += Hold; } at9 = Rest9;
            return;
        }
        if (toggle || (k != null && k.escapeKey.wasPressedThisFrame) || !knight.Health.Alive) { Away(); return; }
        if ((k != null && k.tabKey.wasPressedThisFrame) || (g != null && g.selectButton.wasPressedThisFrame)) { book.Open(); return; }
        if (k != null)
        {
            var chords = new[] { k.digit1Key, k.digit2Key, k.digit3Key, k.digit4Key };
            for (int i = 0; i < 4; i++) if (chords[i].wasPressedThisFrame) Strum(i);
            if (k.spaceKey.wasPressedThisFrame && last >= 0) Strum(last, true);
            if (k.qKey.wasPressedThisFrame) key = Mathf.Max(-6, key - 1);
            if (k.eKey.wasPressedThisFrame) key = Mathf.Min(6, key + 1);
            var strings = new[] { k.zKey, k.xKey, k.cKey, k.vKey, k.bKey, k.nKey, k.mKey, k.commaKey };
            for (int i = 0; i < 8; i++) if (strings[i].wasPressedThisFrame) String(i);
        }
        if (g != null)
        {
            if (g.buttonNorth.wasPressedThisFrame) Strum(0);
            if (g.buttonWest.wasPressedThisFrame) Strum(1);
            if (g.buttonEast.wasPressedThisFrame) Strum(2);
            if (g.buttonSouth.wasPressedThisFrame) Strum(3);
            if (g.rightTrigger.wasPressedThisFrame && last >= 0) Strum(last, true);
            if (g.leftShoulder.wasPressedThisFrame) key = Mathf.Max(-6, key - 1);
            if (g.rightShoulder.wasPressedThisFrame) key = Mathf.Min(6, key + 1);
            if (g.dpad.up.wasPressedThisFrame) String(0);
            if (g.dpad.left.wasPressedThisFrame) String(2);
            if (g.dpad.right.wasPressedThisFrame) String(4);
            if (g.dpad.down.wasPressedThisFrame) String(7);
        }
    }

    // ---------- in his arms ---------- (the numbers were found on the painted knight: x to his right, y up, z ahead)
    const float Size = 1.25f; static readonly Vector3 Lies = new Vector3(-0.05f, -0.178f, 0.32f), Rest9 = new Vector3(0.03f, -0.03f, 0.085f); static readonly Quaternion Leans = Quaternion.AngleAxis(-10.3f, Vector3.right) * Quaternion.AngleAxis(6.9f, Vector3.up) * Quaternion.AngleAxis(-9.2f, Vector3.forward);
    LuminarRig rig; Transform held; Vector3 at9, to9; float since = 9f; bool sweep, back;   // at9: where his right hand is, over the strings, in the lyre's own space
    void Sweep(bool up) { since = 0f; sweep = true; back = up; }
    void Touch(int n) { if (n < 0) return; since = 0f; sweep = false; to9 = new Vector3(0.084f - n * 0.024f, -0.02f, 0.072f); }   // (the lowest string is the one farthest to his right)
    void Hold()   // the last thing his rig does
    {
        if (!outNow || rig == null || rig.armL == null || rig.handL == null || rig.handR == null) return; if (held == null) held = LuminarHuntArt.Put("Your father's lyre", null, LuminarHuntArt.LyreMesh()).transform; if (!held.gameObject.activeSelf) held.gameObject.SetActive(true);
        Transform me = knight.transform; float dt = Time.deltaTime, sway = Mathf.Sin(Time.time * 1.1f); Vector3 neck = (rig.armL.position + rig.armR.position) * 0.5f; held.SetPositionAndRotation(neck + me.rotation * (Lies + new Vector3(0f, 0.004f * sway, 0f)), me.rotation * Quaternion.Euler(0f, 0f, 1.5f * sway) * Leans); held.localScale = Vector3.one * Size;
        since += dt; Vector3 want = Rest9; if (sweep && since < 0.24f) { float u = Mathf.SmoothStep(0f, 1f, since / 0.2f), x = Mathf.Lerp(0.10f, -0.09f, back ? 1f - u : u); want = new Vector3(x, -0.03f - 0.02f * Mathf.Sin(u * Mathf.PI), 0.070f); } else if (!sweep && since < 0.22f) want = to9 + new Vector3(0f, 0f, since < 0.07f ? -0.006f : 0.02f); at9 = Vector3.Lerp(at9, want, 1f - Mathf.Exp(-(since < 0.24f ? 30f : 7f) * dt));
        Vector3 P(float x, float y, float z) => held.TransformPoint(new Vector3(x, y, z)); Vector3 D(float x, float y, float z) => held.TransformDirection(new Vector3(x, y, z)); Vector3 Pole(float x, float y, float z) => me.TransformDirection(new Vector3(x, y, z));
        LuminarGrip.Hold(rig, false, P(-0.155f, -0.01f, -0.01f), D(0f, 1f, 0f), Pole(-0.8f, -0.7f, -0.2f)); LuminarGrip.Hold(rig, true, P(at9.x, at9.y, at9.z), D(-0.15f, 1f, 0.1f), Pole(0.9f, -0.5f, 0.1f));
    }
    void LateUpdate() { if (!outNow || knight == null) return; var b = knight.GetComponentInChildren<LuminarBody>(); if (b != null) { b.Fist(false, 0.9f); b.Fist(true, 0.35f + (since < 0.2f ? 0.25f : 0f)); } }

    void OnGUI()
    {
        if (!outNow || LuminarSongbook.IsOpen || LuminarMenu.IsOpen) return;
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
        GUI.Label(new Rect(p.x, p.y + 8, p.width, 30), $"Your father's lyre  ·  key of <color=#DDAA4C>{LuminarSongs.KeyName(key)}</color>  ({(GUI.UsingPad ? "LB / RB" : "Q / E")})", label);
        for (int i = 0; i < 4; i++)
        {
            Rect c = new Rect(p.x + 40 + i * 185, p.y + 48, 165, 56);
            GUI.color = i == last && Time.time - shown < 0.4f ? new Color(0.86f, 0.68f, 0.30f, 0.9f) : new Color(0.2f, 0.18f, 0.15f, 0.95f); GUI.DrawTexture(c, white); GUI.color = o;
            GUI.Label(c, $"<b>{LuminarSongs.ChordName(i, key)}</b>   <size=17>{(GUI.UsingPad ? Slots[i].pad : Slots[i].key)}</size>", label);
        }
        GUI.Label(new Rect(p.x, p.y + 112, p.width, 26), GUI.UsingPad ? "D-pad: four of the strings   ·   RT: strum again" : "Z X C V B N M , : the strings   ·   Space: strum again", small);
        GUI.Label(new Rect(p.x, p.y + 136, p.width, 26), GUI.UsingPad ? "Select: your songs   ·   Start: put it away" : "Tab: your songs   ·   L or Esc: put it away", small);
        GUI.matrix = keep;
    }
}
