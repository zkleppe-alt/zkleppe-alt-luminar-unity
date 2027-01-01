using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using R = LuminarHomesteadRules;
using Art = LuminarHomesteadArt;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// Building the Homestead, from above. Mouse: choose a piece from the tray, move it over the meadow, click to set it down (hold and
// sweep for paths); click a thing that's standing to pick it up. R turns it, X puts it away (what it cost comes back), the wheel
// comes closer, W A S D goes about, right click or Esc lets go, and again to be done. Pad: the left stick moves the piece, A sets
// it down or picks up, X turns, Y puts away, the shoulders change the page, the D-pad the piece, the triggers come closer, B lets go.
public sealed partial class LuminarHomestead
{
    bool building, painting, padded; Vector3 focus, eyeAt, lookAt; float high = 30f; int cat; string inHand; R.Thing moving; Art.Look ghost; double gx, gz, fx, fz; int turn, pathI; string whyNot; GameObject pad, reach; readonly Dictionary<string, int> trayAt = new Dictionary<string, int>(); static Texture2D tray; Vector2 slide; int openedAt; LuminarOrbit orbit;
    const float TrayY = 850f;   // the tray's top, of 1080
    R.Item[] Page => R.Items.Where(i => i.cat == cat && !i.home).ToArray();

    void Enter()
    {
        if (building || inn != null || behindVeil != null) return; if (panel == null) cursorWas = Cursor.lockState; Shut(); building = true; openedAt = Time.frameCount; actor.ExternalLock = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; orbit = knight.orbit; if (orbit != null) orbit.enabled = false; focus = new Vector3(Me.x, Ground(Me.x, Me.z), Me.z); var cam = Camera.main; if (cam != null) { eyeAt = cam.transform.position; lookAt = knight.transform.position; }
        if (trayAt.Count == 0) for (int i = 0; i < R.Items.Length; i++) trayAt[R.Items[i].id] = i; if (tray == null) tray = Resources.Load<Texture2D>("Homestead/tray");
        if (pad == null) { pad = LuminarHuntArt.Put("Footprint", root, null); reach = new GameObject("Reach"); reach.transform.SetParent(root, false); var l = reach.AddComponent<LineRenderer>(); l.useWorldSpace = true; l.loop = true; l.positionCount = 72; l.startWidth = l.endWidth = 0.14f; l.sharedMaterial = new Material(LuminarHuntArt.Painted); l.sharedMaterial.color = new Color(1f, 0.88f, 0.5f); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } pad.SetActive(false); reach.SetActive(false);
    }
    void Leave() { if (!building) return; Drop(); building = false; painting = false; if (orbit != null) orbit.enabled = true; actor.ExternalLock = false; Cursor.lockState = cursorWas; Cursor.visible = cursorWas != CursorLockMode.Locked; Refresh(); Clear(); Keep(true); }

    // ---------- what's in hand ----------
    void Take(string k, R.Thing o)
    {
        Drop(); inHand = k; moving = o; ghost = new Art.Look(k, root, true); if (R.Get(k).path) LuminarHuntArt.Put("Tile", ghost.go.transform, Art.Paths(new[] { new R.Thing { i = 1, k = k } }, (a, b) => 0.05f)); if (o != null) { gx = fx = o.x; gz = fz = o.z; turn = o.r; if (looks.TryGetValue(o.i, out var l)) l.go.SetActive(false); if (R.Get(k).path) { pathI = F.items.IndexOf(o); F.items.Remove(o); LayPaths(); } } else { gx = fx = Snap(focus.x, k); gz = fz = Snap(focus.z, k); } LuminarHuntSound.Play("wood", 0.25f); Feel();
    }
    void Drop()
    {
        if (inHand == null) return; Destroy(ghost.go); ghost = null; if (moving != null) { if (!F.items.Contains(moving)) { F.items.Insert(Mathf.Clamp(pathI, 0, F.items.Count), moving); LayPaths(); } if (looks.TryGetValue(moving.i, out var l)) l.go.SetActive(true); } inHand = null; moving = null; pad.SetActive(false); reach.SetActive(false);
    }
    static double Snap(double v, string k) => R.Get(k).path ? Math.Round(v / 2) * 2 : Math.Round(v * 2) / 2;
    void Feel()
    {
        var q = R.Get(inHand); whyNot = F.Why(inHand, gx, gz, turn, moving); if (whyNot == null && moving == null) { if (knight.gold < F.Cost(inHand)) whyNot = $"That's {F.Cost(inHand)} gold"; else if (q.most > 0 && F.Count(inHand) >= q.most) whyNot = q.most > 1 ? "You have all you need" : "You have one already"; }
        Set(ghost, inHand, gx, gz, turn); ghost.go.transform.position += Vector3.up * 0.06f; Color c = whyNot == null ? new Color(0.45f, 0.9f, 0.4f) : new Color(0.95f, 0.35f, 0.28f); ghost.Tint(Color.Lerp(c, Color.white, whyNot == null ? 0.55f : 0.2f));
        var s = R.Farm.Size(inHand, turn); pad.SetActive(true); var f = pad.GetComponent<MeshFilter>(); if (f.sharedMesh != null) Destroy(f.sharedMesh); f.sharedMesh = Frame((float)s.w, (float)s.d, c); pad.transform.position = At(gx, gz, 0.12f);
        reach.SetActive(q.near > 0); if (q.near > 0) { var l = reach.GetComponent<LineRenderer>(); for (int i = 0; i < 72; i++) { float a = i * Mathf.PI / 36f; l.SetPosition(i, At(gx + Math.Cos(a) * q.near, gz + Math.Sin(a) * q.near, 0.25f)); } }
    }
    static Mesh Frame(float w, float d, Color c) { var s = new LuminarHuntArt.Shape(); int h = Mathf.RoundToInt(c.r * 255) << 16 | Mathf.RoundToInt(c.g * 255) << 8 | Mathf.RoundToInt(c.b * 255); foreach (float e in new[] { -1f, 1f }) { s.Box(h, new Vector3(0, 0, e * d / 2), new Vector3(w + 0.12f, 0.08f, 0.12f)); s.Box(h, new Vector3(e * w / 2, 0, 0), new Vector3(0.12f, 0.08f, d + 0.12f)); } return s.Mesh("Footprint"); }
    void PutDown(bool sweep)
    {
        if (whyNot != null) { if (!sweep) LuminarHuntSound.Play("earth", 0.3f); return; } string k = inHand; var q = R.Get(k); if (moving != null) { var o = moving; if (!F.items.Contains(o)) F.items.Insert(Mathf.Clamp(pathI, 0, F.items.Count), o); F.Move(o, gx, gz, turn); Drop(); LuminarHuntSound.Play("wood"); Refresh(); Keep(); return; }
        var put = With(() => F.Place(k, gx, gz, turn)); if (put == null) return; LuminarHuntSound.Play(q.path || q.field ? "dig" : "wood", sweep ? 0.2f : 0.6f); if (q.path) LayPaths(); else Refresh(); Events(true); bool again = (q.cat == 1 || q.cat == 3 || q.cat == 4) && !(q.most > 0 && F.Count(k) >= q.most) && knight.gold >= F.Cost(k);
        if (!again) Drop(); else { if (padded && !sweep) { var s = R.Farm.Size(k, turn); fx = gx += turn % 2 == 0 ? s.w : 0; fz = gz += turn % 2 == 0 ? 0 : s.d; } Feel(); }
    }
    void PutAway() { if (moving == null || R.Get(inHand).home) { Drop(); return; } var o = moving; Drop(); With(() => F.Away(o)); LuminarHuntSound.Play("coin", 0.5f); Refresh(); Keep(); }
    R.Thing Under(double x, double z) { R.Thing b = null; double best = 1e9; foreach (var o in F.items) { var s = R.Farm.Size(o.k, o.r); if (Math.Abs(o.x - x) < s.w / 2 + 0.25 && Math.Abs(o.z - z) < s.d / 2 + 0.25) { double a = s.w * s.d + (R.Get(o.k).path ? 50 : 0); if (a < best) { best = a; b = o; } } } return b; }

    // ---------- each frame ----------
    void Building(float dt)
    {
        var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current; if (Time.frameCount <= openedAt + 1) return; bool K(UnityEngine.InputSystem.Controls.ButtonControl b) => b != null && b.wasPressedThisFrame; bool D(UnityEngine.InputSystem.Controls.ButtonControl b) => b != null && b.isPressed;
        if (K(k?.oKey)) { Leave(); return; } if (K(k?.escapeKey) || K(m?.rightButton) || K(g?.buttonEast)) { if (inHand != null) Drop(); else { Leave(); return; } }
        Vector2 go = new Vector2((D(k?.dKey) ? 1 : 0) - (D(k?.aKey) ? 1 : 0), (D(k?.wKey) ? 1 : 0) - (D(k?.sKey) ? 1 : 0)); focus += new Vector3(go.x, 0, go.y) * high * 0.9f * dt; float zoom = (m != null ? -m.scroll.ReadValue().y * 0.0011f : 0f) + (g != null ? (g.leftTrigger.ReadValue() - g.rightTrigger.ReadValue()) * dt * 1.2f : 0f); high = Mathf.Clamp(high * Mathf.Exp(Mathf.Clamp(zoom, -0.4f, 0.4f)), 12f, 62f);
        if (g != null && g.leftStick.ReadValue().sqrMagnitude > 0.04f) { padded = true; Vector2 s = g.leftStick.ReadValue(); Vector3 step = new Vector3(s.x, 0, s.y) * high * 0.62f * dt; if (inHand != null) { fx += step.x; fz += step.z; focus = Vector3.Lerp(focus, new Vector3((float)fx, 0, (float)fz), 1f - Mathf.Exp(-3f * dt)); } else focus += step; } if (m != null && m.delta.ReadValue().sqrMagnitude > 1f) padded = false;
        focus.x = Mathf.Clamp(focus.x, -66f, 66f); focus.z = Mathf.Clamp(focus.z, -66f, 62f); focus.y = Ground(focus.x, focus.z);
        if (K(g?.leftShoulder)) { cat = (cat + R.Cats.Length - 1) % R.Cats.Length; slide = Vector2.zero; } if (K(g?.rightShoulder)) { cat = (cat + 1) % R.Cats.Length; slide = Vector2.zero; } if (K(g?.dpad.right) || K(g?.dpad.left)) { var p = Page; int at = Array.FindIndex(p, i => i.id == inHand); at = at < 0 ? 0 : (at + (g.dpad.right.wasPressedThisFrame ? 1 : p.Length - 1)) % p.Length; double kx = fx, kz = fz; bool had = inHand != null; Choose(p[at]); if (had && inHand != null && moving == null) { fx = kx; fz = kz; } padded = true; }
        bool over = false; if (!padded && m != null && Spot(m.position.ReadValue(), out double px, out double pz)) { over = true; if (inHand != null) { fx = px; fz = pz; } else { fx = px; fz = pz; } } else if (padded && inHand == null) { fx = focus.x; fz = focus.z; }
        if (inHand != null) { double sx = Snap(fx, inHand), sz = Snap(fz, inHand); if (sx != gx || sz != gz) { gx = sx; gz = sz; Feel(); if (painting && R.Get(inHand).path && moving == null) PutDown(true); } if (K(k?.rKey) || K(g?.buttonWest)) { turn = (turn + 1) % 4; Feel(); LuminarHuntSound.Play("wood", 0.2f); } }
        bool press = (over && K(m?.leftButton)) || K(g?.buttonSouth); painting = (m != null && m.leftButton.isPressed && over) || D(g?.buttonSouth); if (press) { if (inHand != null) PutDown(false); else { var o = Under(fx, fz); if (o != null) Take(o.k, o); } } if (inHand != null && (K(k?.xKey) || K(g?.buttonNorth))) PutAway();
    }
    bool Spot(Vector2 at, out double x, out double z)   // the ground under the pointer, unless it's over the tray
    {
        x = z = 0; float gy = 1080f * (1f - at.y / Screen.height), gui = 1920f * at.x / Screen.width; if (gy > TrayY || (gui > 1640f && gy < 100f)) return false; var cam = Camera.main; if (cam == null) return false; var ray = cam.ScreenPointToRay(at); float y = transform.position.y + focus.y; if (ray.direction.y > -0.05f) return false; Vector3 p = ray.origin + ray.direction * ((y - ray.origin.y) / ray.direction.y) - transform.position; x = p.x; z = p.z; return true;
    }
    void Choose(R.Item q) { if (!F.Open(q.id)) { LuminarHuntSound.Play("earth", 0.3f); Drop(); hint = q.need != null ? q.name + ": " + q.note : $"{q.name} comes when this is {Small(R.Ranks[q.rank].name)}. Every different thing you place brings it nearer."; return; } hint = ""; if (q.most > 0 && F.Count(q.id) >= q.most) { var o = F.items.First(i => i.k == q.id); focus = new Vector3((float)o.x, 0, (float)o.z); Take(q.id, o); return; } int t = turn; Take(q.id, null); turn = t; Feel(); }
    string hint = "";
    void LateUpdate()
    {
        if (balcony) { LookOut(); return; } if (!building) return; var cam = Camera.main; if (cam == null) return; float s = 1f - Mathf.Exp(-7f * Time.deltaTime); Vector3 low = transform.position + focus + Vector3.back * high * 0.16f; eyeAt = Vector3.Lerp(eyeAt, low + new Vector3(0, high, -high * 0.86f), s); lookAt = Vector3.Lerp(lookAt, low, s); cam.transform.SetPositionAndRotation(eyeAt, Quaternion.LookRotation(lookAt - eyeAt));
    }
    void DrawBuild()
    {
        using var quiet = GUI.Quiet();   // (its own way with the pad: Building)
        var q = inHand != null ? R.Get(inHand) : null; string say = q == null ? (hint != "" ? hint : "Choose something below, or " + (GUI.UsingPad ? "press A on" : "click") + " a thing in the meadow to move it") : $"<b>{q.name}</b>" + (whyNot != null ? $": <color=#ffb09a>{whyNot.ToLower()}</color>" : q.note != "" ? ": " + q.note : ""); Rect top = new Rect(460, 20, 1000, 48); Fill(top, Dark); GUI.Label(top, say, new GUIStyle(words) { alignment = TextAnchor.MiddleCenter });
        int r = F.Rank(); Fill(new Rect(20, 20, 400, 84), Dark); GUI.Label(new Rect(36, 26, 370, 34), $"<b><color=#ffe08a>{R.Ranks[r].name}</color></b>" + (r + 1 < R.Ranks.Length ? $"   {(int)F.Comfort()} / {R.Ranks[r + 1].at}" : ""), words); GUI.Label(new Rect(36, 62, 370, 34), $"{knight.gold} gold", words); if (GUI.Button(new Rect(1690, 20, 210, 56), GUI.UsingPad ? "Done (B)" : "Done (O)", button)) { Leave(); return; }
        Fill(new Rect(0, TrayY, 1920, 230), Dark); for (int i = 0; i < R.Cats.Length; i++) { Rect b = new Rect(24 + i * 178, TrayY + 10, 168, 40); Fill(b, i == cat ? new Color(0.72f, 0.54f, 0.24f) : Row); if (GUI.Button(b, R.Cats[i], new GUIStyle(words) { alignment = TextAnchor.MiddleCenter, fontSize = 20 })) { cat = i; slide = Vector2.zero; } }
        GUI.Label(new Rect(1110, TrayY + 12, 790, 36), GUI.UsingPad ? "<color=#DDD2BA>D-pad: choose   LB RB: kind   A: set down   X: turn   Y: put away   RT LT: closer, farther   B: let go</color>" : "<color=#DDD2BA>Click: set down   R: turn   X: put away   Wheel: closer   WASD: go about   Esc: let go</color>", new GUIStyle(small) { alignment = TextAnchor.MiddleRight, fontSize = 17 });
        var page = Page; slide = GUI.BeginScrollView(new Rect(20, TrayY + 56, 1880, 172), slide, new Rect(0, 0, page.Length * 158f, 150), false, false);
        for (int i = 0; i < page.Length; i++)
        {
            var it = page[i]; bool open = F.Open(it.id), full = it.most > 0 && F.Count(it.id) >= it.most; Rect b = new Rect(i * 158f, 0, 150, 150); Fill(b, inHand == it.id ? new Color(0.56f, 0.44f, 0.20f) : Row); int n = trayAt[it.id], rows = Mathf.CeilToInt(R.Items.Length / 8f); var was = GUI.color; if (!open || full || knight.gold < F.Cost(it.id)) GUI.color = new Color(1, 1, 1, 0.45f);
            if (tray != null) GUI.DrawTextureWithTexCoords(new Rect(b.x + 11, b.y + 2, 128, 96), tray, new Rect(n % 8 / 8f, 1f - (n / 8 + 1f) / rows, 1 / 8f, 1f / rows)); GUI.Label(new Rect(b.x, b.y + 98, 150, 24), it.name, tiny); GUI.Label(new Rect(b.x, b.y + 121, 150, 24), "<color=#ffe08a>" + (!open ? it.need == "cave" ? "to be found" : it.need != null ? "to be won" : Small(R.Ranks[it.rank].name) : full ? "placed" : it.cost == 0 ? "yours" : it.cost + " gold") + "</color>", tiny); GUI.color = was; if (GUI.Button(b, GUIContent.none, GUIStyle.none)) { padded = false; Choose(it); }
        }
        GUI.EndScrollView();
    }
}
