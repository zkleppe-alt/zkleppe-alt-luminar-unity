using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using S = LuminarSail;
using D = LuminarDeep;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// Going down from the ship: the Coral Gardens, where the chart has a blue mark. Slow her over the reef and press R (A on the pad). He swims where he looks; his air is in a ring at the corner; when it's gone he's back at her wheel, none the worse.
// The gear is the shipwright's (his sixth page). What's so down there is LuminarDeep, and what's seen LuminarDive. (The phone's game.js: overReef, plunge, climb; deep.js: press, write, dial.)
public sealed partial class LuminarShip
{
    public static bool Below => Aboard != null && Aboard.he == Where.Dive;   // he's under the sea
    LuminarDive dive; bool overReef, toldReef; int reach9 = -1; string what9 = "", air9 = "";
    // is she over the reef? The first time, it's written on the screen, with its word
    void Reef()
    {
        float a = boat.x - D.MarkX, c = boat.z - D.MarkZ, d = Mathf.Sqrt(a * a + c * c); overReef = he == Where.Helm && !busy && d < D.Near; if (he == Where.Off) return; if (d < 900f && (dive == null || !dive.Built)) LuminarDive.Prepare(); if (d > D.MarkR + 25f) { if (d > 400f) toldReef = false; return; } bool was = LuminarStory.Flags.Contains("sea:seen:coral"); if (toldReef || bannerT > 0.5f || he == Where.Dive) return; toldReef = true;
        string word = ""; if (!was) foreach (var w in LuminarShipParts.Words) if (w.place == "coral") word = $"   {w.greek}, {w.said}: {w.means}"; const string note = "Clear water over a reef. Slow down over it, and dive."; Banner("The Coral Gardens", note + word, "", "");
        if (!was) { LuminarStory.Flags.Add("sea:seen:coral"); LuminarSounds.Play("levelUp", 0.5f); LuminarJournal.Write("sea:coral", "The southern sea", "The Coral Gardens. " + note + (word != "" ? " A word to keep:" + word.Substring(2) + "." : "")); }
    }
    void Plunge()
    {
        if (!overReef) return; if (Speed >= 5f) { Say("Slow her down first. S takes in sail."); return; } if (D.Reckon(D.Worn).see == 0) { Say("You can't see a thing down there without a mask. Any shipwright sells one."); sayT = 5f; return; }
        if (dive == null || !dive.Built) LuminarDive.Prepare(); if (LuminarDive.Failed || !LuminarDive.Can) { Say("The water's too dark to dive today."); return; } StartCoroutine(GoDown());   // (the shapes are missing, or can't be drawn here)
    }
    Vector3 FromMark => new Vector3(boat.x - D.MarkX, 0f, boat.z - D.MarkZ);
    IEnumerator GoDown()
    {
        busy = true; leaving = false; boat.anchor = true; boat.sail = 0f; yield return Dark(); if (dive == null) dive = gameObject.AddComponent<LuminarDive>(); while (!dive.Built && !LuminarDive.Ready && !LuminarDive.Failed) yield return null;
        if (!dive.Built && !LuminarDive.Failed) yield return dive.Build(new Vector3(D.MarkX, Level, -D.MarkZ)); if (!dive.Built || he != Where.Helm) { veilTo = 0f; busy = false; Say("The water's too dark to dive today."); yield break; }
        he = Where.Dive; chart = false; dive.say = Hint; dive.wrote = Wrote; dive.Enter(orbit, Sky, hull != null ? hull.gameObject : null, FromMark); LuminarHuntSound.Play("water", 0.7f); what9 = ""; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        if (!LuminarStory.Flags.Contains("deep:told")) { LuminarStory.Flags.Add("deep:told"); Hint("Swim where you look. Get close to a creature and it goes in your book. Streams of bubbles are air."); sayT = 9f; } veilTo = 0f; busy = false;
    }
    void Hint(string s) { Say(s); sayT = 4.5f; }
    void Surface() { if (dive != null && dive.Here) dive.Leave(); float sea = LuminarSmoothness.AtSea; LuminarSmoothness.AtSea = 0f; LuminarSmoothness.AtSea = sea; }   // (and the view is set as it should be for the sea again)
    IEnumerator ComeUp(bool gasping)
    {
        busy = true; yield return Dark(); if (he == Where.Dive) { Surface(); AtWheel(); LuminarHuntSound.Play("water", 0.5f); if (gasping) { Say("Out of air. You came up for some, none the worse."); sayT = 5f; } Remember(); } veilTo = 0f; busy = false;
    }

    // ---------- each frame, down there ----------
    Vector2 owed9; int caught9;
    void DiveTick(float dt)
    {
        if (he != Where.Dive || dive == null || !dive.Here) return; if (knight != null && !knight.Health.Alive) { Surface(); AtWheel(); return; } dive.Under(FromMark, boat.y, transform.rotation); Vector3 want = Vector3.zero; if (LuminarMenu.IsOpen) { caught9 = 3; return; }
        var k = Keyboard.current; var g = Gamepad.current; var m = Mouse.current; bool use = false, kick = false; if (!busy)
        {
            Vector2 a = g != null ? g.leftStick.ReadValue() : Vector2.zero; if (a.magnitude < 0.14f) a = Vector2.zero; float up = 0f; if (k != null) { a.x += (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0); a.y += (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0); up += (k.spaceKey.isPressed ? 1 : 0) - (k.leftCtrlKey.isPressed || k.cKey.isPressed ? 1 : 0); use = k.eKey.wasPressedThisFrame; kick = k.leftShiftKey.wasPressedThisFrame || k.fKey.wasPressedThisFrame; }
            if (g != null) { up += (g.rightTrigger.isPressed || g.rightShoulder.isPressed ? 1 : 0) - (g.leftTrigger.isPressed || g.leftShoulder.isPressed ? 1 : 0); use |= g.buttonNorth.wasPressedThisFrame || g.buttonSouth.wasPressedThisFrame; kick |= g.buttonWest.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame; } want = new Vector3(Mathf.Clamp(a.x, -1f, 1f), Mathf.Clamp(a.y, -1f, 1f), Mathf.Clamp(up, -1f, 1f));
        }
        // looking about: the mouse let out evenly, as LuminarOrbit has it
        if (k != null && k.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } if (m != null && m.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; } float flip = LuminarMenu.InvertY ? -1f : 1f;
        if (m == null || Cursor.lockState != CursorLockMode.Locked) { owed9 = Vector2.zero; caught9 = 3; } else { Vector2 q = m.delta.ReadValue(); if (caught9 > 0) { caught9--; q = Vector2.zero; } if (q.magnitude < 600f) owed9 += q; Vector2 now = owed9 * (1f - Mathf.Exp(-42f * Mathf.Min(Time.unscaledDeltaTime, 0.1f))); owed9 -= now; now *= LuminarMenu.MouseSensitivity; dive.Look(now.x * 0.0024f, -now.y * 0.0019f * flip); }
        if (g != null) { float Curve(float x) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 1.7f); Vector2 r = g.rightStick.ReadValue(); dive.Look(Curve(r.x) * 3.0f * dt, -Curve(r.y) * 1.7f * dt * flip); }
        if (kick && !busy) dive.Kick(); bool gone = dive.Step(dt, want, busy); what9 = dive.What(out reach9); if (busy) return; if (gone) { StartCoroutine(ComeUp(true)); return; } if (use && what9 != "" && what9[0] != '!') Reached();
    }
    void Reached()
    {
        if (what9 == "out") { StartCoroutine(ComeUp(false)); return; } dive.Took(what9, reach9);
        if (what9 == "pearl") { int v = D.Pearl(reach9); knight.gold += v; D.Pearls++; Banner("A pearl", v + " gold", "", ""); bannerT = 2.5f; LuminarHuntSound.Play("coin", 0.5f); if (D.Pearls == 1) LuminarJournal.Write("deep:pearl", "The southern sea", "The clams of the Coral Gardens keep pearls. They open and shut, and given twenty minutes they grow another."); }
        else if (what9 == "chest") { D.Chest = true; D.Own("fins_ray"); D.Wear(D.Of("fins_ray")); dive.Regear(); Banner("Ray Fins", "Broad as a manta's wings. He has them on.", "", ""); LuminarHuntSound.Play("golden", 0.6f); LuminarJournal.Write("deep:chest", "The southern sea", "Under the arch in the Coral Gardens I found a chest, and in it a pair of fins as broad as a manta's wings."); }
        else if (what9 == "great") { D.Great = true; Lantern(); Banner("The pearl of great price", "This one isn't for selling. It will hang in your ship's lantern.", "Who, when he had found one pearl of great price, went and sold all that he had, and bought it.", "Matthew 13:46"); LuminarHuntSound.Play("golden", 0.7f); LuminarJournal.Write("deep:great", "The southern sea", "In a grotto at the foot of the reef wall, a clam as big as a cart, and one pearl. It isn't for selling. It hangs in my ship's lantern now."); } what9 = "";
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }
    void Wrote(int i)   // one more in his book
    {
        var w = D.Who[i]; int n = D.SeenAll; LuminarSounds.Play("levelUp", 0.4f); LuminarJournal.Write("deep:" + w.id, "The reef book", w.name + ". " + w.line);
        if (n < D.Who.Length) { Banner(w.name, w.line + $"   {n} of {D.Who.Length} in your book", "", ""); bannerT = 4.5f; return; }
        knight.gold += 600; LuminarShipParts.Own("sail_fish"); Banner("The reef book is full", w.name + " makes all twelve. 600 gold, and the Ichthus Sail for your ship.", "And God created great whales, and every living creature that moveth.", "Genesis 1:21"); LuminarHuntSound.Play("golden", 0.7f); LuminarJournal.Write("deep:full", "The southern sea", "All twelve of the Coral Gardens' creatures are in my book, and the shipwright has a sail for me with the old sign on it: the fish."); if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }
    void Lantern() { if (lamp == null || !D.Great) return; lamp.localScale = Vector3.one * 1.3f; foreach (var l in lamp.GetComponentsInChildren<Light>(true)) { l.intensity = 2.1f; l.range = 14f; l.color = new Color(1f, 0.88f, 0.64f); } }   // the pearl hangs in it

    // ---------- what's written on the screen, down there ----------
    void DivePage(float W, Color cream)
    {
        if (dive == null || !dive.Here) return; var d = dive.Him; Vector2 c = new Vector2(W - 130, 930); float left9 = Mathf.Clamp01(d.air / d.k.air); bool low = left9 < 0.25f; Color on = low ? new Color(1f, 0.54f, 0.35f) : d.vent ? new Color(0.85f, 1f, 1f) : new Color(0.54f, 0.89f, 0.96f), off = new Color(1f, 1f, 1f, 0.16f); Fill(new Rect(c.x - 62, c.y - 62, 124, 124), new Color(0.03f, 0.16f, 0.24f, 0.45f));
        var keep = UnityEngine.GUI.matrix; const int N = 40; for (int i = 0; i < N; i++) { UnityEngine.GUI.matrix = keep; LuminarUi.Turn(360f / N * i, c); Fill(new Rect(c.x - 5, c.y - 86, 10, 16), i < Mathf.CeilToInt(left9 * N) ? on : off); } UnityEngine.GUI.matrix = keep;
        if (air9 == "" || Time.frameCount % 6 == 0) air9 = Mathf.CeilToInt(d.air).ToString(); Words(new Rect(c.x - 80, c.y - 34, 160, 50), air9, big, cream); Words(new Rect(c.x - 80, c.y + 18, 160, 28), "air", small, cream); Words(new Rect(c.x - 200, c.y - 176, 300, 30), $"{Mathf.Max(0, Mathf.RoundToInt(-d.at.y))} m down", small, cream); Words(new Rect(c.x - 200, c.y - 146, 300, 30), $"{D.SeenAll} of {D.Who.Length} in the book", small, cream);
        // where his ship is
        { float a = Mathf.Atan2(dive.Boat.x - d.at.x, dive.Boat.z - d.at.z), b = -S.Wrap(a - dive.Yaw), x = W / 2f + Mathf.Clamp(b / 1.1f, -1f, 1f) * 420f; Words(new Rect(x - 80, 44, 160, 32), Mathf.Abs(b) > 1.1f ? (b < 0 ? "‹ Ship" : "Ship ›") : "Ship", small, new Color(1f, 0.89f, 0.63f)); }
        if (busy) return; string can = what9 == "" ? "" : what9[0] == '!' ? what9.Substring(1) : "E / A   " + (what9 == "pearl" ? "Take the pearl" : what9 == "great" ? "Take the pearl" : what9 == "chest" ? "Open the chest" : "Climb aboard"); if (can != "") Words(new Rect(0, 840, W, 44), can, mid, new Color(1f, 0.87f, 0.5f)); Words(new Rect(0, 1018, W - 260, 34), "W A S D / left stick swim where you look   ·   Space / RT up   ·   Ctrl / LT down   ·   Shift / X kick", small, cream);
    }

    // ---------- the shipwright's sixth page ----------
    void GearPage(Rect b)
    {
        var l = Array.FindAll(D.Gears, q => q.id != "mask_none" && q.id != "lamp_none"); var w = D.Worn; Rect view = new Rect(b.x, b.y + 222, b.width, b.height - 300); scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, view.width - 22, l.Length * 122f)); for (int i = 0; i < l.Length; i++)
        {
            var q = l[i]; Rect r = new Rect(0, i * 122f, view.width - 28, 112); bool own = D.Owns(q), on = Array.IndexOf(w, q.id) >= 0; Fill(r, Box9); if (on) Fill(new Rect(r.x, r.y, 5, r.height), Gold9); GUI.Label(new Rect(r.x + 18, r.y + 6, r.width - 228, 34), q.name, yHead); GUI.Label(new Rect(r.x + 18, r.y + 40, r.width - 228, 66), q.desc + (!own && q.found != null ? "\n" + q.found + "." : ""), ySmall);
            if (GUI.Button(new Rect(r.xMax - 180, r.y + 28, 168, 56), on ? "Wearing" : own ? "Put on" : q.found != null ? "Find it" : $"{q.cost} gold", on ? yOn : yButton)) { if (!own) { if (q.found != null) { note = q.found + "."; continue; } if (knight.gold < q.cost) { note = $"You need {q.cost - knight.gold} more gold."; continue; } knight.gold -= q.cost; D.Own(q.id); LuminarHuntSound.Play("coin", 0.5f); } note = q.id == "mask_glass" && !own ? "“The Coral Gardens are the blue mark on your chart. Slow down over the reef.”" : ""; D.Wear(q); w = D.Worn; LuminarHuntSound.Play("wood", 0.4f); }
        }
        GUI.EndScrollView(); if (GUI.Button(new Rect(b.x, b.yMax - 62, b.width, 56), "Rebuild her, or give her another name", yButton)) { pick = was = LuminarShipParts.Fitted[0]; Turn(Page.Body); }
    }
}
