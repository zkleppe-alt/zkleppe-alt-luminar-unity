using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using S = LuminarSail;
using P = LuminarShipParts;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// Fishing over the ship's side, as the phone's game has it (Web/sail/game.js, rules.js): F (X on the pad) at the wheel once she's slow and has water under her. Cast; wait for the float to go under; strike; then hold to wind
// it in and let go when it runs. What lives where, and what it's worth, is in LuminarShipParts; how he moves is LuminarAngler. Gulls wheel over a shoal: cast among them and they bite quicker, and bigger.
// The catch goes in the hold, and is sold when she ties up.
public sealed partial class LuminarShip
{
    LuminarAngler angler; P.Line line; float cast; Vector3 thrown, bobNow; float sway; bool swayed, kept, holding, tapped; Transform bob, peep; LineRenderer string9; static Mesh[] gullShapes; string catchName = "", catchLine = ""; float back1, high1;
    Vector3 Across(float x, float z) => new Vector3(boat.x, 0f, -boat.z) + Quaternion.Euler(0, Yaw, 0) * new Vector3(x, 0f, z);
    static bool Night { get { var c = LuminarVillageClock.Main; if (c == null) return false; float h = c.Fraction * 24f; return h < 5.5f || h > 20f; } }

    string CantFish() => Mathf.Abs(boat.v) > 3.2f ? "She's going too fast to fish. Take in some sail." : S.Ground(transform.position.x, transform.position.z) > -1.6f ? "Too shallow here." : All9() == null ? "No rod aboard." : null;
    void Fish()
    {
        string no = CantFish(); if (no != null) { Say(no); return; } if (asking || rig == null) return; if (angler == null) angler = gameObject.AddComponent<LuminarAngler>(); he = Where.Fish; leaving = false; boat.anchor = false; boat.sail = 0f; line = null; kept = false; rig.after -= Hands; Stand(); angler.Begin(rig);
        if (bob == null)
        {
            bob = LuminarHuntArt.Put("The float", transform.parent, LuminarHuntArt.Keep("The float", () => new LuminarHuntArt.Shape().Ball(0xe84a34, new Vector3(0, 0.05f, 0), Vector3.one * 0.10f).Ball(0xfff8ec, Vector3.zero, Vector3.one * 0.098f).Rod(0x3a2c22, new Vector3(0, 0.2f, 0), 0.012f, 0.012f, 0.2f))).transform; var g = new GameObject("The line"); g.transform.SetParent(transform.parent, false); string9 = g.AddComponent<LineRenderer>(); string9.sharedMaterial = LuminarFx.Glow(new Color(1f, 0.98f, 0.94f)); string9.positionCount = 14; string9.startWidth = string9.endWidth = 0.014f; string9.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; string9.useWorldSpace = true; peep = new GameObject("The view over her side").transform; peep.SetParent(transform.parent, false);
        }
        if (orbit != null) { back1 = orbit.distance; high1 = orbit.pivotHeight; orbit.target = peep; orbit.distance = 5.4f; orbit.focus = null; orbit.Face(Yaw + 70f); } Peep(99f); Say("Cast when you're ready.");
    }
    void Peep(float dt) { Vector3 at = transform.TransformPoint(kept ? new Vector3(0.95f, 1.05f + 1.45f, -0.35f) : new Vector3(1.7f, 1.05f + 1.8f, -0.2f)); float u = dt > 50f ? 1f : 1f - Mathf.Exp(-dt * 7f); peep.position = Vector3.Lerp(peep.position, at, u); if (orbit != null) { orbit.distance = Mathf.Lerp(orbit.distance, kept ? 3.6f : 5.4f, u); if (kept) orbit.Drift(Yaw + 81f, u, 3f, u); } }
    void StopFishing(bool wheel9) { if (angler != null) angler.End(); line = null; kept = false; if (bob != null) bob.gameObject.SetActive(false); if (string9 != null) string9.gameObject.SetActive(false); if (orbit != null && wheel9) { orbit.target = eyes; orbit.distance = back1; orbit.pivotHeight = high1; orbit.Face(Yaw); } if (wheel9) { he = Where.Helm; if (rig != null) { rig.after -= Hands; rig.after += Hands; } idle = 9f; Stand(); } }

    void FishKeys()
    {
        var k = Keyboard.current; var g = Gamepad.current; var m = Mouse.current; if (m != null && m.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; return; }
        tapped = (k != null && (k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) || (g != null && (g.buttonSouth.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame)) || (m != null && m.leftButton.wasPressedThisFrame); holding = (k != null && (k.spaceKey.isPressed || k.eKey.isPressed)) || (g != null && (g.buttonSouth.isPressed || g.rightTrigger.isPressed)) || (m != null && m.leftButton.isPressed);
        bool done = (k != null && (k.qKey.wasPressedThisFrame || k.fKey.wasPressedThisFrame)) || (g != null && g.buttonEast.wasPressedThisFrame);
        if (kept) { if (tapped || done) { kept = false; line = null; angler.Keep(); tapped = false; } return; }
        if (line == null) { if (tapped) { bool among = shoal && Flat(shoalAt - transform.position) < 45f; line = new P.Line(P.Water(boat.x, boat.z), Night, among); cast = -LuminarAngler.Wind * 1.6f; swayed = false; if (among) Say("Right in among them."); tapped = false; LuminarHuntSound.Play("swish", 0.35f); } else if (done) StopFishing(true); return; }
        if (done && line.ph != P.Ph.Reel) { line = null; Say("You wind it in."); }
    }
    void FishTick(float dt)
    {
        if (he != Where.Fish) return; angler.Step(dt, line, cast, holding); Peep(dt); bool show = !kept; if (bob.gameObject.activeSelf != show) { bob.gameObject.SetActive(show); string9.gameObject.SetActive(show); } if (!show) return; float T = Time.time;
        if (line == null || cast < 0f) { bobNow = angler.Hang(dt); bob.SetPositionAndRotation(bobNow, Quaternion.identity); bob.localScale = Vector3.one * 0.8f; if (line != null) { cast = Mathf.Min(0f, cast + dt * 1.6f); if (cast == 0f) thrown = bobNow; } sag = 0.02f; return; }
        if (cast < 1f) { cast = Mathf.Min(1f, cast + dt * 1.6f); if (cast >= 1f) { LuminarHuntSound.Play("water", 0.25f); Spray(bobNow, 6, 0.6f, 1.8f); } }
        else
        {
            string ev = line.Tick(dt, holding, tapped); tapped = false; if (ev == "bite") { LuminarHuntSound.Play("water", 0.6f); Say("Strike!"); sayT = 1.6f; if (Gamepad.current != null) buzz = 0.22f; } else if (ev == "nibble") LuminarHuntSound.Play("wood", 0.12f); else if (ev == "hooked") Say("Hold to reel. Let go when it runs!"); else if (ev == "run") { LuminarHuntSound.Play("draw", 0.5f); buzz = 0.3f; }
            if (line.ph == P.Ph.Lost) { Say(line.why); line = null; angler.Lost(); LuminarHuntSound.Play("swish", 0.3f); return; } if (line.ph == P.Ph.Landed) { Spray(bobNow, 14, 1f, 3f); Landed(); return; }
        }
        float c = Mathf.Min(1f, cast), d = 1.2f + (float)line.@out * 0.9f, sw = line.ph == P.Ph.Reel ? Mathf.Sin(T * (1.1f + line.f.fight)) * (line.run > 0 ? 4f : 1.8f) * Mathf.Min(1f, (float)line.@out / 8f) : 0f; if (!swayed) { swayed = true; sway = sw; } sway += (sw - sway) * Mathf.Min(1f, dt * 5f);
        Vector3 p = Across(d + 1f, -0.35f + sway); float y = Level + S.Chop(p.x, -p.z, Sky.t, Sky.amp * S.Damp(p.x, p.z)) + S.Rise(p.x, -p.z, Sky.t), dip = line.ph == P.Ph.Bite ? -0.35f + 0.1f * Mathf.Sin(T * 20f) : line.nib > 0 ? -0.12f * Mathf.Sin((float)line.nib * 10f) : line.ph == P.Ph.Reel ? -0.15f : 0f;
        bobNow = c < 1f ? new Vector3(Mathf.Lerp(thrown.x, p.x, c), Mathf.Lerp(thrown.y, y, c * c) + Mathf.Sin(c * Mathf.PI) * 1.7f, Mathf.Lerp(thrown.z, p.z, c)) : new Vector3(p.x, y + dip, p.z); angler.Bob(bobNow); bob.SetPositionAndRotation(bobNow, Quaternion.Euler(0, 0, 11.5f * Mathf.Sin(T * 2f))); bob.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.7f, c);
        if (line.ph == P.Ph.Reel && Random.value < dt * (line.run > 0 ? 16f : 5f)) Spray(new Vector3(p.x, y, p.z), 3, 0.8f, line.run > 0 ? 2.8f : 1.6f); sag = line.ph == P.Ph.Reel ? 0.6f * (1f - (float)line.pull) : line.ph == P.Ph.Bite ? 0.1f : c < 1f ? -0.5f * Mathf.Sin(c * Mathf.PI) : 1.1f;
    }
    float sag, buzz; bool buzzing; void Buzz(float dt) { var g = Gamepad.current; if (g == null) return; buzz -= dt; bool on = buzz > 0f; if (on != buzzing) { buzzing = on; g.SetMotorSpeeds(on ? 0.25f : 0f, on ? 0.5f : 0f); } }
    void StringOut() { if (he != Where.Fish || kept || string9 == null || !string9.gameObject.activeSelf) return; Vector3 a = angler.Tip, b = bobNow + Vector3.up * (0.2f * bob.localScale.x); for (int i = 0; i < 14; i++) { float u = i / 13f; string9.SetPosition(i, Vector3.Lerp(a, b, u) + Vector3.down * (Mathf.Sin(u * Mathf.PI) * sag)); } }   // (after he's moved: LateUpdate)
    Mesh[] fishShapes; Mesh FishShape(string id) { if (fishShapes == null) fishShapes = new Mesh[plans.fish.Length]; int i = System.Array.FindIndex(plans.fish, f => f.id == id); if (i < 0) i = 0; if (fishShapes[i] == null) fishShapes[i] = One("Fish " + id, plans.fish[i].piece); return fishShapes[i]; }
    void Landed()
    {
        var f = line.f; double kg = line.kg; int g = P.Worth(f.id, kg); var (n, best) = P.Stow(line); int all = P.Caught; kept = true; if (LuminarGame.Current != null) Remember(); angler.Landed(bobNow, FishShape(f.id), paint != null ? paint : LuminarHuntArt.Painted, P.Long(kg)); LuminarHuntSound.Play("good", 0.45f);
        catchName = f.name; catchLine = $"{kg:0.#} kg, worth {g} gold." + (best && n > 1 ? "  Your biggest yet!" : n == 1 ? "  New in your log." : "");
        if (all == 1) { knight.gold += 50; Banner(f.name, "There's a coin in its mouth! 50 gold.", "Take up the fish that first cometh up; and when thou hast opened his mouth, thou shalt find a piece of money.", "Matthew 17:27"); } else if (all == 153) { knight.gold += 1530; Banner("An hundred and fifty and three", "1,530 gold, and a net that held.", "And for all there were so many, yet was not the net broken.", "John 21:11"); } if (n == 1) LuminarJournal.Write("fish:" + f.id, "The southern sea", $"Caught off my own ship: {f.name}, {kg:0.#} kg.");
    }

    // ---------- the gulls, and the shoals they find ----------
    sealed class Gull { public Transform g, l, r; public Vector3 p, o; } readonly List<Gull> gulls = new List<Gull>(); bool shoal; Vector3 shoalAt; float shoalT = 6f; static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }
    void Gulls(float dt)
    {
        bool sea = he == Where.Helm || he == Where.Fish; if (!sea) { if (gulls.Count > 0 && gulls[0].g.gameObject.activeSelf) foreach (var q in gulls) q.g.gameObject.SetActive(false); return; } if (All9() == null || paint == null) return; Vector3 me = new Vector3(boat.x, Level, -boat.z); float T = Time.time;
        if (gulls.Count == 0) { if (gullShapes == null || gullShapes[0] == null) { var q = plans.gull; gullShapes = new[] { One("Gull", System.Array.FindAll(q, i => System.Array.IndexOf(q, i) < q.Length - 2)), One("Gull wing", q[q.Length - 2]), One("Gull wing", q[q.Length - 1]) }; } for (int i = 0; i < 10; i++) { var g = LuminarHuntArt.Put("A gull", transform.parent, gullShapes[0], paint); g.transform.localScale = Vector3.one * 1.25f; gulls.Add(new Gull { g = g.transform, l = LuminarHuntArt.Put("Wing", g.transform, gullShapes[1], paint).transform, r = LuminarHuntArt.Put("Wing", g.transform, gullShapes[2], paint).transform, p = me + new Vector3(i, 12f, 0), o = me }); } }
        shoalT -= dt; if (shoal && (Flat(shoalAt - me) > 520f || shoalT < 0f)) { shoal = false; shoalT = 8f; } if (!shoal && shoalT < 0f) { float a = (Yaw + (Random.value - 0.5f) * 115f) * Mathf.Deg2Rad, d = 120f + Random.value * 170f; Vector3 q = me + new Vector3(Mathf.Sin(a) * d, 0, Mathf.Cos(a) * d); shoalT = 1f; if (S.Ground(q.x, q.z) < -3f && q.x > S.West + 150f && q.x < S.West + 3850f && q.z > S.South + 150f) { shoal = true; shoalAt = q; shoalT = 150f; } }
        for (int i = 0; i < gulls.Count; i++)
        {
            var g = gulls[i]; if (!g.g.gameObject.activeSelf) { g.g.gameObject.SetActive(true); g.p = me + new Vector3(i * 3f - 15f, 14f, 20f); } bool on = shoal && i < 6; Vector3 c = on ? shoalAt : me; float w = T * (0.35f + 0.05f * (i % 3)) * (i % 2 == 1 ? 1f : -1f) + i * 1.3f, r = on ? 7f + i * 1.6f : 12f + i % 4 * 5f, hy = on ? 6f + i % 3 * 2f + 1.5f * Mathf.Sin(T * 0.7f + i) : 9f + i % 4 * 2f + Mathf.Sin(T * 0.6f + i * 2f);
            Vector3 to = new Vector3(c.x + Mathf.Cos(w) * r, Level + hy, c.z + Mathf.Sin(w) * r), was9 = g.p; g.p = Vector3.Lerp(g.p, to, 1f - Mathf.Exp(-dt * 0.9f)); Vector3 v = g.p - was9; v.y = 0f; if (v.sqrMagnitude > 1e-6f) g.g.rotation = Quaternion.Slerp(g.g.rotation, Quaternion.LookRotation(v), Mathf.Min(1f, dt * 4f)); g.g.position = g.p; float fl = Mathf.Max(0f, Mathf.Sin(T * 0.8f + i * 1.7f)) > 0.35f ? Mathf.Sin(T * 11f + i) * 0.55f : 0.12f; g.l.localRotation = Quaternion.Euler(0, 0, -fl * Mathf.Rad2Deg); g.r.localRotation = Quaternion.Euler(0, 0, fl * Mathf.Rad2Deg);
        }
        if (shoal && Random.value < dt * 3f && Flat(shoalAt - me) < 260f) { Vector3 q = shoalAt + new Vector3((Random.value - 0.5f) * 22f, 0, (Random.value - 0.5f) * 22f); q.y = Level + S.Chop(q.x, -q.z, Sky.t, Sky.amp); Spray(q, 5, 0.7f, 2.6f); }
    }
    string Birds() { if (!shoal) return null; float d = Flat(shoalAt - transform.position); if (d < 45f) return "Gulls all round you: there are fish under here"; if (d > 320f) return null; Vector3 v = shoalAt - transform.position; float b = Mathf.DeltaAngle(Yaw, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg); return Mathf.Abs(b) > 100f ? null : b < -14f ? "Gulls wheeling, off to the left" : b > 14f ? "Gulls wheeling, off to the right" : "Gulls wheeling, dead ahead"; }

    // ---------- a little water thrown up ----------
    sealed class Drop { public Transform t; public Vector3 v; public float life, max, size; } readonly List<Drop> drops = new List<Drop>(); static Sprite[] spray;
    void Spray(Vector3 at, int n, float wide, float up)
    {
        if (spray == null || spray[0] == null) { spray = new Sprite[3]; for (int i = 0; i < 3; i++) spray[i] = LuminarSurfSky.Burst((i + 1) * 3.1f); } for (int i = 0; i < n; i++) { Drop d = drops.Find(q => q.life <= 0f); if (d == null) { if (drops.Count > 90) return; var g = new GameObject("Spray"); g.transform.SetParent(transform.parent, false); g.AddComponent<SpriteRenderer>().sprite = spray[drops.Count % 3]; drops.Add(d = new Drop { t = g.transform }); } float a = Random.value * 6.283f, r = Random.value * wide; d.t.position = at + new Vector3(Mathf.Cos(a) * r * 0.5f, 0.05f, Mathf.Sin(a) * r * 0.5f); d.v = new Vector3(Mathf.Cos(a) * r, up * (0.5f + 0.5f * Random.value), Mathf.Sin(a) * r); d.life = d.max = 0.45f + Random.value * 0.4f; d.size = 0.25f + 0.35f * Random.value; d.t.gameObject.SetActive(true); }
    }
    void Drops(float dt) { var cam = Camera.main; foreach (var d in drops) { if (d.life <= 0f) continue; if ((d.life -= dt) <= 0f) { d.t.gameObject.SetActive(false); continue; } d.v.y -= 7.5f * dt; d.t.position += d.v * dt; float u = d.life / d.max; d.t.localScale = Vector3.one * (d.size * (1.5f - 0.7f * u)); if (cam != null) d.t.rotation = cam.transform.rotation; d.t.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0.8f * u); } }

    void FishPage(float W, Color cream)
    {
        string a = GUI.UsingPad ? "A" : "Space", b = GUI.UsingPad ? "B" : "Q"; if (kept) { Words(new Rect(0, 760, W, 60), catchName, big, new Color(1f, 0.87f, 0.5f)); Words(new Rect(0, 826, W, 40), catchLine, mid, cream); Words(new Rect(0, 1018, W, 34), $"{a}  Into the hold with it", small, cream); return; }
        if (line != null && line.ph == P.Ph.Reel && cast >= 1f)
        {
            float w = 460f, x = W / 2f - w / 2f, p = (float)line.pull; Words(new Rect(0, 820, W, 40), line.run > 0 ? "It's running! Let go!" : holding ? "Winding in" : $"Hold {a} to reel", mid, line.run > 0 ? new Color(1f, 0.72f, 0.5f) : cream); Fill(new Rect(x - 4, 866, w + 8, 34), new Color(0.05f, 0.14f, 0.22f, 0.8f)); Fill(new Rect(x, 870, w * Mathf.Min(1f, p), 26), p > 0.82f ? new Color(0.91f, 0.29f, 0.20f) : p > 0.6f ? new Color(0.94f, 0.66f, 0.23f) : new Color(0.48f, 0.82f, 0.48f)); Fill(new Rect(x + w * 0.82f, 866, 3, 34), cream);
            Fill(new Rect(x - 4, 906, w + 8, 16), new Color(0.05f, 0.14f, 0.22f, 0.8f)); Fill(new Rect(x, 910, w * Mathf.Clamp01(1f - (float)(line.@out / (line.full + 6))), 8), new Color(0.60f, 0.86f, 0.94f));
        }
        string s = line == null ? $"{a}  Cast   ·   {b}  Back to the wheel" : line.ph == P.Ph.Bite ? $"{a}  STRIKE!" : line.ph == P.Ph.Wait ? $"Wait for the float to go under   ·   {b}  Wind in" : "The top bar is the line's strain: let go before it's full"; Words(new Rect(0, 1018, W, 34), s, small, cream); int n = P.Hold.Count; Words(new Rect(W - 430, 30, 400, 36), $"{knight.gold} gold" + (n > 0 ? $"   ·   {n} in the hold" : ""), small, cream); var birds = Birds(); if (birds != null && line == null) Words(new Rect(0, 980, W, 30), birds, small, new Color(0.7f, 0.9f, 1f));
    }
}
