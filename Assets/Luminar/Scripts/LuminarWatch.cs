using System;
using UnityEngine;
using UnityEngine.InputSystem;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The door he has just opened, watched: the view leaves the knight, finds the door, sees it open, and comes back to him. LuminarLock (a puzzle's door)
// and LuminarKeyDoor call Begin; the door waits for the view to reach it before it stirs. Nothing can hurt him meanwhile: he, the demons and the
// guardians stand still. If the door is in sight the view flies to it; if it's round a corner or in another room it cuts there. E, the strike or Escape cuts it short.
public sealed class LuminarWatch : MonoBehaviour
{
    public static bool On => one != null;
    static LuminarWatch one; static float quiet = -9f;
    // a save being put back, or a scene just begun: doors that stand open are simply open
    public static void Quiet(float seconds) => quiet = Mathf.Max(quiet, Time.time + seconds);

    enum Part { Go, See, Back }
    Part part; float t, opens; bool cut, told; Action atDoor; LuminarOrbit orbit; LuminarInteractor actor; Vector3 eye, at; Quaternion look; Vector3 drift; Texture2D white;
    const float Fly = 0.75f, Blink = 0.2f, Before = 0.3f, After = 0.75f;

    // what: the door as it stands shut; opens: how long it takes; atDoor: what to do when the view is there. False: there's nothing to watch it with, so open it now
    public static bool Begin(Bounds what, float opens, Action atDoor)
    {
        var knight = LuminarKnight.Main; if (one != null || knight == null || knight.orbit == null || knight.interactions == null || knight.Health == null || !knight.Health.Alive) return false;
        if (knight.interactions.ExternalLock || LuminarMenu.IsOpen || Time.time < quiet || Time.timeSinceLevelLoad < 1.5f || what.size.sqrMagnitude < 0.01f) return false;   // (something else has him: a lift, a cart, a window)
        var w = new GameObject("Watching a door").AddComponent<LuminarWatch>(); one = w; w.orbit = knight.orbit; w.actor = knight.interactions; w.opens = opens; w.atDoor = atDoor;
        Place(what, knight.transform.position + Vector3.up * 1.2f, w.orbit.walls, out w.eye, out w.at); w.look = Quaternion.LookRotation(w.at - w.eye); Vector3 from = w.orbit.transform.position; w.drift = (w.at - w.eye).normalized * 0.45f;
        w.cut = (w.eye - from).magnitude > 16f || Physics.Linecast(from, w.eye, w.orbit.walls, QueryTriggerInteraction.Ignore); w.actor.ExternalLock = true; return true;
    }

    // a scene, played out while he and everything else stands still: shot says where it's seen from and what's looked at, moment by moment; done is called once, at the end or when it's cut short
    public delegate void Shot(float at, out Vector3 eye, out Vector3 look, out bool cut);
    public static float White; Shot shot; float runs; Action done; Vector3 sEye, sLook; bool shown;
    public static bool Film(float secs, Shot shot, Action done)
    {
        var knight = LuminarKnight.Main; if (knight == null || knight.orbit == null || knight.interactions == null) return false; if (one != null) one.Done(); White = 0f; var w = new GameObject("A scene").AddComponent<LuminarWatch>(); one = w; w.orbit = knight.orbit; w.actor = knight.interactions; w.shot = shot; w.runs = secs; w.done = done; w.told = true; w.part = Part.See; w.actor.ExternalLock = true; return true;
    }
    void Finish() { var d = done; done = null; d?.Invoke(); }

    // where to see it from: square on or a little to one side, on the side he's on, as far back as the room allows, and not through his back
    public static void Place(Bounds b, Vector3 man, LayerMask walls, out Vector3 eye, out Vector3 at)
    {
        bool thinX = b.size.x < b.size.z; Vector3 n = thinX ? Vector3.right : Vector3.forward, r = thinX ? Vector3.forward : Vector3.right; float thick = thinX ? b.size.x : b.size.z, wide = Mathf.Max(thinX ? b.size.z : b.size.x, Mathf.Min(b.size.y, 4f)); if (Vector3.Dot(man - b.center, n) < 0f) n = -n;
        at = new Vector3(b.center.x, b.min.y + Mathf.Min(b.size.y, 3.6f) * 0.5f, b.center.z); float want = Mathf.Clamp(wide * 1.7f, 3.4f, 7.5f), best = float.NegativeInfinity; eye = at + n * want;
        foreach (int side in new[] { 1, -1 }) foreach (float slant in new[] { 0.35f, -0.35f, 0.7f, -0.7f, 0f })
            {
                Vector3 d = (n * side + r * slant).normalized, o = new Vector3(at.x, b.min.y + 1.75f, at.z) + n * (side * (thick / 2f + 0.4f)); float far = want; if (Physics.SphereCast(o, 0.2f, d, out var hit, want, walls, QueryTriggerInteraction.Ignore)) far = Mathf.Max(0f, hit.distance - 0.15f);
                Vector3 e = o + d * far, line = at - e; float s = far - Mathf.Abs(Mathf.Abs(slant) - 0.35f) * 1.4f - (side < 0 ? 3f : 0f); float u = Mathf.Clamp01(Vector3.Dot(man - e, line) / Mathf.Max(0.01f, line.sqrMagnitude)); Vector3 off = man - (e + line * u); off.y *= 0.5f; if (off.magnitude < 0.5f) s -= 2.5f;
                if (s > best) { best = s; eye = e; }
            }
    }

    static bool Pressed() { Keyboard k = Keyboard.current; Mouse m = Mouse.current; Gamepad g = Gamepad.current; return k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame) || m != null && m.leftButton.wasPressedThisFrame || g != null && (g.buttonNorth.wasPressedThisFrame || g.buttonSouth.wasPressedThisFrame); }
    void Tell() { if (told) return; told = true; var a = atDoor; atDoor = null; a?.Invoke(); }
    void Update()
    {
        if (one != this) { Destroy(gameObject); return; }
        t += Time.deltaTime; if (shot != null) { if (t > 1f && Pressed()) t = Mathf.Max(t, runs); if (t >= runs && done != null) Finish(); if (t >= runs + 0.7f) Done(); return; } float go = cut ? Blink * 2f : Fly;
        if (part != Part.Back && t > 0.35f && Pressed()) { Tell(); part = Part.Back; t = 0f; cut = true; return; }
        if (part == Part.Go && t >= go) { part = Part.See; t = 0f; }
        else if (part == Part.See) { if (t >= Before) Tell(); if (t >= Before + opens + After) { part = Part.Back; t = 0f; } }
        else if (part == Part.Back && t >= go) Done();
    }
    void Done() { Finish(); Tell(); if (one == this) one = null; if (actor != null) actor.ExternalLock = false; actor = null; Destroy(gameObject); }
    void OnDestroy() { if (one == this) one = null; if (actor != null) actor.ExternalLock = false; if (white != null) Destroy(white); }

    // LuminarOrbit calls this last thing, once it has put the camera behind him
    public static void Frame(Transform cam) { if (one != null) one.Shoot(cam); }
    void Shoot(Transform cam)
    {
        if (shot != null) { if (t < runs || !shown) { shot(Mathf.Min(t, runs), out sEye, out sLook, out _); shown = true; } float w9 = Mathf.Clamp01(t / 0.7f) * (1f - Mathf.Clamp01((t - runs) / 0.7f)); w9 = w9 * w9 * (3f - 2f * w9); Vector3 line = sLook - sEye; if (line.sqrMagnitude > 0.001f) cam.SetPositionAndRotation(Vector3.Lerp(cam.position, sEye, w9), Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(line), w9)); return; }
        float u = part == Part.See ? 1f : cut ? (part == Part.Go ? (t >= Blink ? 1f : 0f) : t >= Blink ? 0f : 1f) : part == Part.Go ? Mathf.Clamp01(t / Fly) : 1f - Mathf.Clamp01(t / Fly); u = u * u * (3f - 2f * u); if (u <= 0f) return;
        Vector3 e = eye + drift * Mathf.Clamp01(part == Part.See ? t / (Before + opens + After) : part == Part.Back ? 1f : 0f); cam.SetPositionAndRotation(Vector3.Lerp(cam.position, e, u), Quaternion.Slerp(cam.rotation, look, u));
    }

    // the bars above and below, and the blink of a cut
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return; if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
        float go = cut ? Blink * 2f : Fly, k = part == Part.Go ? Mathf.Clamp01(t / go) : part == Part.Back ? 1f - Mathf.Clamp01(t / go) : 1f, h = Screen.height * 0.095f * (shot != null ? Mathf.Clamp01(t / 0.5f) * (1f - Mathf.Clamp01((t - runs) / 0.5f)) : k); var keep = GUI.color; GUI.depth = -50; GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, h), white); GUI.DrawTexture(new Rect(0, Screen.height - h, Screen.width, h), white);
        if (shot != null && White > 0.005f) { GUI.color = new Color(1f, 0.97f, 0.88f, White); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white); }
        if (cut && part != Part.See) { GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(1f - Mathf.Abs(t - Blink) / Blink)); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white); } GUI.color = keep;
    }

    // how much room a door takes up as it stands: its solid parts, or what's seen of it
    public static Bounds Around(params Transform[] doors)
    {
        Bounds all = default; bool any = false; void Add(Bounds b) { if (b.size.sqrMagnitude < 1e-4f) return; if (any) all.Encapsulate(b); else { all = b; any = true; } }
        foreach (var d in doors) if (d != null) { foreach (var c in d.GetComponentsInChildren<Collider>()) if (!c.isTrigger) Add(c.bounds); if (!any) foreach (var r in d.GetComponentsInChildren<Renderer>()) if (r.enabled) Add(r.bounds); } return all;
    }
}
