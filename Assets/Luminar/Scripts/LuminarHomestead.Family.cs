using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using R = LuminarHomesteadRules;
using Art = LuminarHomesteadArt;

// The Homestead's household: who lives in the house, where each of them is by the hour, the rooms you go into, supper, the balcony,
// and the smithy's anvil. The plans, places and words are Resources/Homestead/home.json, written by Tools/art/homestead.js out of the
// phone version's Web/homestead/home.js; the hours are LuminarHomesteadRules'. The people themselves are made by menu 6 (kin, in the
// order of home.json's names). The rooms stand high over the meadow, out of sight, and only the floor he's on is there at all.
// Princess Madison lives here once the story sets "wedding"; until then she comes for the day, and goes back before dark.
public sealed partial class LuminarHomestead
{
#pragma warning disable 0649
    [Serializable] sealed class HItem { public string k; public float x, z, w, d; public int r, tall; } [Serializable] sealed class HWall { public float x, z, w, d; } [Serializable] sealed class HUse { public string k; public float x, z; public int r; }
    [Serializable] sealed class HFloor { public string name; public float w, d, h, door; public HItem[] items; public HWall[] walls; public float[] flames; public HUse[] use; } [Serializable] sealed class HHouse { public string id; public HFloor[] floors; }
    [Serializable] sealed class HPlace { public string house, who, when, pose; public int fl, face; public float x, z; } [Serializable] sealed class HOut { public string who, when; public string[] kinds; } [Serializable] sealed class HSay { public string who, key; public string[] lines; } [Serializable] sealed class HName { public string id, name; }
    [Serializable] sealed class HLine { public string who, text; } [Serializable] sealed class HGrace { public HLine[] lines; } [Serializable] sealed class HPage { public string[] lines; } [Serializable] sealed class HBook { public HHouse[] houses; public HPlace[] places; public HOut[] outs; public HSay[] says; public HGrace[] grace; public HPage[] books, bible; public HName[] names; public string[] work; }
#pragma warning restore 0649
    public GameObject[] kin;   // menu 6: one for each of home.json's names
    sealed class Goal { public string id = "", pose = "stand", key = "any"; public bool inside, leaving; public int fl; public float x, z, face; }
    sealed class Person { public string who, name; public GameObject go, quilt; public LuminarRig rig; public LuminarBody body; public Collider bump; public LuminarHuntSpot spot; public LuminarUsePoint point; public Goal goal; public bool here, inside, there; public int fl, said; public float x, z, a, v, stuck, detour, way; public float hand = 1f; }
    sealed class Room { public string k; public int fl; public HFloor f; public GameObject go; public Light fire, lamp; public LuminarPrizeShelf shelf; }
    HBook book; readonly List<Person> folk = new List<Person>(); readonly Dictionary<string, Room> rooms = new Dictionary<string, Room>(); Room inn; bool balcony, talking; float outYaw, outPitch, veil, veilWas; Action behindVeil; Material sky; CursorLockMode balconyCursor; const float Up = 150f; readonly List<(Transform t, Vector3 v, float left)> sparks = new List<(Transform, Vector3, float)>();
    Vector3 RoomAt => transform.position + Vector3.up * Up; static bool Wed => LuminarStory.Flags.Contains("wedding"); static readonly float D = Mathf.Rad2Deg;

    void Household()
    {
        if (book != null) return; var a = Resources.Load<TextAsset>("Homestead/home"); if (a == null) { book = new HBook { houses = new HHouse[0], places = new HPlace[0], outs = new HOut[0], says = new HSay[0], names = new HName[0], work = new string[0] }; return; } book = JsonUtility.FromJson<HBook>(a.text);
        for (int i = 0; kin != null && i < kin.Length && i < book.names.Length; i++) { if (kin[i] == null) continue; var p = new Person { who = book.names[i].id, name = book.names[i].name, go = kin[i], rig = kin[i].GetComponent<LuminarRig>(), body = kin[i].GetComponent<LuminarBody>(), bump = kin[i].GetComponent<Collider>(), said = i }; p.spot = LuminarHuntSpot.Make(actor, p.go.transform, "Talk to", p.name, 2.1f, _ => Speak(p)); p.point = p.spot.GetComponent<LuminarUsePoint>(); p.go.SetActive(false); var q = new LuminarHuntArt.Shape(); q.Ball(p.who == "tobias" ? 0x7a5a3a : p.who == "aldric" || p.who == "elara" || p.who == "madison" ? 0x8a3444 : 0x4f6a9a, Vector3.zero, new Vector3(0.44f, 0.17f, 0.76f), Vector3.zero, 0f, 14, 8); p.quilt = LuminarHuntArt.Put("Quilt", transform, q.Mesh("Quilt")); p.quilt.SetActive(false); folk.Add(p); }
    }
    R.Thing House() => F.House(); HFloor[] Floors(string k) => Array.Find(book.houses, h => h.id == k)?.floors; HPlace Place(string who, string when) { string k = House().k; return Array.Find(book.places, p => p.house == k && p.who == who && p.when == when); }
    (float x, float z, float a) Front(R.Thing o, float more) { var s = R.Farm.Size(o.k, 0); float a = o.r * Mathf.PI / 2f, d = (float)s.d / 2f + more; return ((float)o.x - Mathf.Sin(a) * d, (float)o.z - Mathf.Cos(a) * d, a); }

    // ---------- where they ought to be ----------
    void Aim(Person p)
    {
        var o = House(); if (o == null || !owned || !R.Lives(p.who, o.k, F.day, F.Count("barn") > 0)) { p.goal = null; return; } string ph = R.Phase(F.clock / R.Day); bool field = ph == "am" || ph == "pm"; string when = ph;
        if (p.who == "hal" && !field) { p.goal = null; return; } if (p.who == "madison" && !Wed && (ph == "after" || ph == "bed")) { if (p.goal != null && !p.goal.leaving) p.goal = new Goal { id = "leave", leaving = true, x = -30f, z = -27.7f, face = Mathf.PI, key = "leave" }; else if (p.goal != null && !p.here) p.goal = null; return; }
        if (field) { var q = Array.Find(book.outs, u => u.who == p.who && u.when == ph); if (q != null && q.kinds[0] != "in") { string id = ph + F.items.Count + ":" + F.day; if (p.goal != null && p.goal.id == id) return; p.goal = Outside(p, q.kinds); p.goal.id = id; return; } when = "home"; }
        var at = Place(p.who, when); if (at == null) { p.goal = null; return; } string key = when == "supper" ? "supper" : when == "after" ? "after" : when == "bed" ? "wake" : p.who == "madison" ? "desk" : "any"; string gid = "in" + o.k + when; if (p.goal != null && p.goal.id == gid) return; p.goal = new Goal { id = gid, inside = true, fl = at.fl, x = at.x, z = at.z, face = at.face * Mathf.PI / 2f, pose = at.pose, key = key };
    }
    Goal Outside(Person p, string[] kinds)
    {
        int n = Array.FindIndex(book.names, q => q.id == p.who); foreach (string k in kinds)
        {
            if (k == "pond") return new Goal { x = 36.5f - 15f, z = -27.4f + 1.5f - (n - 2) * 1.6f, face = Mathf.PI / 2f, pose = "stand", key = k }; var all = F.items.Where(i => i.k == k).ToList(); if (all.Count == 0) continue; var it = all[(F.day + n) % all.Count]; var s = R.Farm.Size(it.k, it.r);
            if (k == "bench") return new Goal { x = (float)it.x, z = (float)it.z, face = it.r * Mathf.PI / 2f + Mathf.PI, pose = "sit", key = k };
            for (int j = 0; j < 14; j++) { float a = it.r * Mathf.PI / 2f + Mathf.PI + (n - 3) * 0.33f + (j % 2 == 1 ? 1 : -1) * Mathf.Ceil(j / 2f) * 0.45f, dx = Mathf.Sin(a), dz = Mathf.Cos(a), r = Mathf.Min(Mathf.Abs(dx) > 0.01f ? ((float)s.w / 2f + 0.55f) / Mathf.Abs(dx) : 99f, Mathf.Abs(dz) > 0.01f ? ((float)s.d / 2f + 0.55f) / Mathf.Abs(dz) : 99f), x = (float)it.x + dx * r, z = (float)it.z + dz * r; if (Clear(x, z, 0.32f)) return new Goal { x = x, z = z, face = a + Mathf.PI, pose = Array.IndexOf(book.work, k) >= 0 && p.who != "madison" && p.who != "mara" ? "work" : "stand", key = k }; }
        }
        var f = Front(House(), 2f + n % 3 * 0.9f); float e = (n - 4) * 1.1f; return new Goal { x = f.x + Mathf.Cos(f.a) * e, z = f.z - Mathf.Sin(f.a) * e, face = f.a + Mathf.PI + n };
    }
    bool Clear(float x, float z, float m)
    {
        if (R.InPool(x, z, -0.6 + m) || R.InPond(x, z, -0.6 + m) || R.Hyp(x, z) > R.RingR(x, z) - 3.6) return false; foreach (var o in F.items) { var q = R.Get(o.k); if (!q.solid || q.path) continue; var s = R.Farm.Size(o.k, o.r); double cut = q.Tree || q.cat == 3 ? Math.Min(0.9, Math.Min(s.w, s.d) * 0.28) : 0; if (Math.Abs(o.x - x) < s.w / 2 + m - cut && Math.Abs(o.z - z) < s.d / 2 + m - cut) return false; } return true;
    }
    void Snap(Person p) { var g = p.goal; if (g == null || g.leaving) { p.here = false; return; } p.here = true; p.inside = g.inside; p.fl = g.fl; p.x = g.x; p.z = g.z; p.a = g.face; p.v = 0; p.stuck = 0; p.there = true; }
    void Settle() { foreach (var p in folk) { p.goal = null; Aim(p); Snap(p); } }

    // ---------- walking there ----------
    void Go(Person p, float dt)
    {
        Aim(p); var g = p.goal; if (g == null) { p.here = false; return; } if (!p.here) { if (g.leaving) return; Snap(p); } var o = House(); float tx = g.x, tz = g.z; p.v = 0; if (talking && talker == p) return; HFloor f;
        if (p.inside && (!g.inside || g.fl != p.fl))
        {
            if (inn == null || inn.fl != p.fl) { Pass(p, g, o); return; } f = inn.f; var u = Array.Find(f.use, q => q.k == (g.inside && g.fl > p.fl ? "up" : p.fl > 0 ? "down" : "?")); tx = u != null ? u.x : f.door; tz = u != null ? u.z : -f.d / 2f + 0.5f; if (Vector2.Distance(new Vector2(tx, tz), new Vector2(p.x, p.z)) < 0.3f) { Pass(p, g, o); return; }
        }
        else if (!p.inside && g.inside) { var e = Front(o, 0.3f); tx = e.x; tz = e.z; if (Vector2.Distance(new Vector2(tx, tz), new Vector2(p.x, p.z)) < 0.9f) { if (inn == null || inn.fl != 0) { Snap(p); return; } p.inside = true; p.fl = 0; p.x = inn.f.door; p.z = -inn.f.d / 2f + 0.6f; return; } }
        float d = Vector2.Distance(new Vector2(tx, tz), new Vector2(p.x, p.z)); if (d < 0.12f) { p.x = tx; p.z = tz; p.there = true; p.a = Mathf.MoveTowardsAngle(p.a * D, g.face * D, dt * 230f) / D; if (g.leaving) { p.here = false; p.goal = null; } return; }
        p.there = false; float sp = p.who == "mara" || p.who == "tobiah" ? 1.7f : 1.25f, v = Mathf.Min(sp, d * 3f + 0.2f), a = Mathf.Atan2(tx - p.x, tz - p.z);
        if (p.inside) { float ai = inn != null && inn.f.d < 8f ? 0.4f : 0.85f; if (Mathf.Abs(tx - p.x) > 1.1f) a = Mathf.Abs(p.z - ai) > 0.15f ? (p.z < ai ? 0f : Mathf.PI) : tx > p.x ? Mathf.PI / 2f : -Mathf.PI / 2f; } else if (p.detour > 0f) { p.detour -= dt; a = p.way; }
        int i; for (i = 0; i < 7; i++) { float b = a + new[] { 0f, 0.7f, -0.7f, 1.4f, -1.4f, 2.2f, -2.2f }[i] * p.hand; if (!(p.inside || d < 1.6f || Clear(p.x + Mathf.Sin(b) * 0.45f, p.z + Mathf.Cos(b) * 0.45f, 0.3f))) continue; p.x += Mathf.Sin(b) * v * dt; p.z += Mathf.Cos(b) * v * dt; if (i > 0 && !p.inside) { p.detour = 0.7f; p.way = b; } p.a = Mathf.MoveTowardsAngle(p.a * D, b * D, dt * 340f) / D; p.v = v; break; }
        p.stuck += dt; if (d < 2f) p.stuck = 0f; if ((p.stuck > 60f || i == 7) && ((new Vector2(Me.x, Me.z) - new Vector2(p.x, p.z)).magnitude > 18f || p.stuck > 75f)) Snap(p);
    }
    void Pass(Person p, Goal g, R.Thing o) { if (g.inside) { if (inn == null || inn.fl != g.fl) { Snap(p); return; } var u = Array.Find(inn.f.use, q => q.k == (g.fl > p.fl ? "down" : "up")); p.fl = g.fl; p.x = u != null ? u.x : inn.f.door; p.z = u != null ? u.z : -inn.f.d / 2f + 0.6f; } else { if (inn != null) { Snap(p); if (g.leaving) { p.here = false; p.goal = null; } return; } var f = Front(o, 0.9f); p.inside = false; p.x = f.x; p.z = f.z; p.a = f.a + Mathf.PI; } }
    void Family(float dt)
    {
        if (actor == null) return; Household(); if (book.houses.Length == 0) return; if (Me.y > Up - 20f && inn == null && behindVeil == null) { var f = Front(House(), 1.2f); LuminarGame.Place(knight, At(f.x, f.z, 0.1f), (f.a + Mathf.PI) * D); }   // (saved indoors: he wakes on the step)
        foreach (var p in folk)
        {
            Go(p, dt); bool on = p.here && (p.inside ? inn != null && !balcony && inn.fl == p.fl : inn == null || balcony); if (p.go.activeSelf != on) p.go.SetActive(on); string how = p.there && p.goal != null ? p.goal.pose : "stand"; bool lie = how == "lie", sit = how == "sit"; if (p.quilt.activeSelf != (on && lie)) p.quilt.SetActive(on && lie); if (!on) continue; Vector3 at = p.inside ? RoomAt + new Vector3(p.x, 0, p.z) : At(p.x, p.z); if (!p.inside) foreach (var it in F.items) if (it.k == "smithy" && Math.Abs(it.x - p.x) < 4 && Math.Abs(it.z - p.z) < 4) at.y = Mathf.Max(at.y, transform.position.y + Low(it.k, it.x, it.z, it.r) + 0.2f);
            if (lie) { p.quilt.transform.position = at + new Vector3(0, 0.68f, -0.3f); at += new Vector3(0, 0.6f, p.who == "mara" || p.who == "tobiah" ? -0.45f : -0.85f); } p.go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, lie ? 0f : p.a * D, 0)); p.rig.seatHeight = 0.47f; p.rig.pose = lie ? LuminarRig.Pose.Lie : sit ? LuminarRig.Pose.Sit : how == "work" ? LuminarRig.Pose.Work : LuminarRig.Pose.Stand; if (p.bump != null) p.bump.enabled = !lie && !sit; p.point.verb = lie ? "Wake" : "Talk to"; p.point.enabled = !Busy && !balcony && Phase() != "table";
        }
        if (inn != null && inn.fire != null) { inn.fire.intensity = Mathf.Lerp(0.9f, 1.7f, night) * (0.92f + 0.08f * Mathf.Sin(Time.time * 11f) * Mathf.Sin(Time.time * 7.3f)); inn.lamp.intensity = Mathf.Lerp(0.9f, 0.7f, night); float c = clock != null ? clock.Fraction : 0.5f; Color s = night > 0.5f ? new Color(0.05f, 0.08f, 0.18f) : c > 0.68f && c < 0.82f ? new Color(0.94f, 0.68f, 0.44f) : c < 0.33f ? new Color(0.96f, 0.8f, 0.64f) : new Color(0.72f, 0.87f, 0.95f); if (sky != null && sky.HasProperty("_EmissionColor")) sky.SetColor("_EmissionColor", s); }
        for (int i = sparks.Count - 1; i >= 0; i--) { var s = sparks[i]; s.left -= dt; s.v += Vector3.down * 9f * dt; if (s.left <= 0f) { Destroy(s.t.gameObject); sparks.RemoveAt(i); continue; } s.t.position += s.v * dt; if (Camera.main != null) s.t.rotation = Camera.main.transform.rotation; sparks[i] = s; }
    }
    string Phase() => knight.Move == LuminarKnight.Moves.Sit && inn != null && talking ? "table" : R.Phase(F.clock / R.Day);

    // ---------- the rooms ----------
    Room Floor(string k, int n)
    {
        if (rooms.TryGetValue(k + n, out var r)) return r; var f = Floors(k)[n]; r = new Room { k = k, fl = n, f = f, go = new GameObject($"{f.name} ({k})") }; var t = r.go.transform; t.SetParent(transform, false); t.position = RoomAt; string id = $"home:{k}:{n}"; LuminarHuntArt.Put("Room", t, Art.MeshOf(id)); if (Art.MeshOf(id + ":glow") != null) LuminarHuntArt.Put("Embers and candles", t, Art.MeshOf(id + ":glow"), Art.Ember);
        if (sky == null) { sky = new Material(LuminarHuntArt.Painted); sky.mainTexture = null; sky.color = Color.black; sky.EnableKeyword("_EMISSION"); } LuminarHuntArt.Put("Daylight", t, Art.MeshOf(id + ":day"), sky); int walls = LayerMask.NameToLayer("ChapelWall"); void Box(float x, float y, float z, float w, float h, float d, bool tall) { var g = new GameObject("Solid"); g.transform.SetParent(t, false); g.transform.localPosition = new Vector3(x, y, z); if (tall && walls >= 0) g.layer = walls; g.AddComponent<BoxCollider>().size = new Vector3(w, h, d); }
        Box(0, -0.25f, 0, f.w + 1f, 0.5f, f.d + 1f, false); Box(0, f.h / 2f, f.d / 2f + 0.2f, f.w + 1f, f.h + 1f, 0.5f, true); Box(0, f.h / 2f, -f.d / 2f - 0.2f, f.w + 1f, f.h + 1f, 0.5f, true); Box(f.w / 2f + 0.2f, f.h / 2f, 0, 0.5f, f.h + 1f, f.d + 1f, true); Box(-f.w / 2f - 0.2f, f.h / 2f, 0, 0.5f, f.h + 1f, f.d + 1f, true); Box(0, f.h + 0.1f, 0, f.w + 1f, 0.3f, f.d + 1f, true);
        foreach (var i in f.items) if (i.tall > 0) Box(i.x, i.tall > 1 ? 1.1f : 0.4f, i.z, i.w, i.tall > 1 ? 2.2f : 0.8f, i.d, i.tall > 1); foreach (var w in f.walls) Box(w.x, f.h / 2f, w.z, w.w, f.h, w.d, true);
        Light Lamp(string name, Vector3 at, Color c, float range) { var l = new GameObject(name).AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = at; l.type = LightType.Point; l.color = c; l.range = range; l.shadows = LightShadows.None; return l; } r.fire = Lamp("Firelight", f.flames.Length > 2 ? new Vector3(f.flames[0], 1f, f.flames[2] - 1.3f) : new Vector3(0, 1.5f, 0), new Color(1f, 0.68f, 0.4f), 9f); r.lamp = Lamp("Lamplight", new Vector3(0, f.h - 0.5f, 0), new Color(1f, 0.9f, 0.76f), Mathf.Max(f.w, f.d) * 1.1f);
        for (int i = 0; i + 2 < f.flames.Length; i += 3) for (int j = 0; j < 9; j++) Add(0, RoomAt + new Vector3(f.flames[i], f.flames[i + 1], f.flames[i + 2]), j / 9f, t); var sh = Array.Find(f.items, i => i.k == "shelf"); if (sh != null) { r.shelf = new GameObject("What he has won").AddComponent<LuminarPrizeShelf>(); r.shelf.transform.SetParent(t, false); r.shelf.transform.localPosition = new Vector3(sh.x, 1f, sh.z); r.shelf.transform.localRotation = Quaternion.Euler(0, 180f - 90f * sh.r, 0); r.shelf.material = LuminarHuntArt.Painted; r.shelf.upper = 0.7f; r.shelf.size = 0.9f; } r.go.SetActive(false); return rooms[k + n] = r;
    }
    void Veil(Action then) { if (behindVeil != null) return; behindVeil = then; veil = 0f; veilWas = Time.unscaledTime; actor.ExternalLock = true; }   // a moment's dark, going through a door
    void Unveil() { if (behindVeil == null && veil <= 0f) return; float dt = Mathf.Min(0.05f, Time.unscaledTime - veilWas); veilWas = Time.unscaledTime; if (behindVeil != null) { veil += dt * 3.2f; if (veil >= 1f) { var f = behindVeil; behindVeil = null; veil = 1f; actor.ExternalLock = false; f(); } } else veil -= dt * 2.4f; }
    void Step(int n, float x, float z, float yaw) { var r = Floor(House().k, n); if (inn != null) inn.go.SetActive(false); inn = r; r.go.SetActive(true); LuminarGame.Place(knight, RoomAt + new Vector3(x, 0.05f, z), yaw); }
    void GoIn() => Veil(() => { LuminarHuntSound.Play("wood", 0.4f); var f = Floors(House().k)[0]; Step(0, f.door, -f.d / 2f + 1.8f, 0f); });
    void GoOut() => Veil(() => { LuminarHuntSound.Play("wood", 0.4f); inn.go.SetActive(false); inn = null; var f = Front(House(), 1.2f); LuminarGame.Place(knight, At(f.x, f.z, 0.1f), (f.a + Mathf.PI) * D); });
    void Stairs(int n) => Veil(() => { bool up = n > inn.fl; var u = Array.Find(Floors(House().k)[n].use, q => q.k == (up ? "down" : "up")); Step(n, u.x, u.z, 0f); });
    void Indoors()   // what E does, wherever he stands on this floor
    {
        Vector3 p = Me; var f = inn.f; if (f.door < 900f && Mathf.Abs(p.x - f.door) < 0.9f && p.z < -f.d / 2f + 1.1f) { Offer("Go", "out", GoOut); return; }
        if (inn.fl == 0 && R.Phase(F.clock / R.Day) == "supper") { var t = Array.Find(f.items, i => i.k == "longtable" || i.k == "table"); if (t != null && R.Hyp(Math.Max(0, Math.Abs(p.x - t.x) - t.w / 2), Math.Max(0, Math.Abs(p.z - t.z) - t.d / 2)) < 1.5) { Offer("Sit to", "supper", Supper); return; } }
        double best = 1.35; foreach (var u in f.use)
        {
            double d = R.Hyp(p.x - u.x, p.z - u.z); if (d >= best) continue; best = d; switch (u.k)
            {
                case "mybed": Offer("Sleep in", "your bed", Sleep); break; case "up": Offer("Go", "up", () => Stairs(inn.fl + 1)); break; case "down": Offer("Go", "down", () => Stairs(inn.fl - 1)); break; case "fire": Offer("Sit by", "the fire", () => { F.sit++; Seat(u.x, u.z, u.r); LuminarJournal.Toast(Quiet[UnityEngine.Random.Range(0, Quiet.Length)]); }); break;
                case "read": Offer("Read", "the family Bible", () => actor.Say("The family Bible", book.bible[UnityEngine.Random.Range(0, book.bible.Length)].lines)); break; case "books": Offer("Browse", "the bookcase", () => actor.Say("The bookcase", book.books[UnityEngine.Random.Range(0, book.books.Length)].lines)); break;
                case "journal": Offer("Write in", "your journal", () => actor.Say("Your journal", new[] { $"Day {F.day} at home. {F.items.Count} things stand in the meadow, and I put every one of them there.", F.gather > 0 ? $"I've brought in {F.gather} harvests, and sat down {F.sit} times. I mean to do more of the second." : "The fields are waiting. They can wait till I've finished this page." })); break;
                case "shelf": Offer("Look at", "the trophy shelf", () => actor.Say("The trophy shelf", new[] { "Everything you've won, in the order you won it. Your mother dusts them on Saturdays." })); break; case "balcony": Offer("Go out on", "the balcony", Balcony); break;
            }
        }
    }
    void Seat(float x, float z, int face)   // he gets up again on whichever side is clear: in front of a chair, behind a bench at table
    {
        Quaternion q = Quaternion.Euler(0, face * 90f, 0); Vector3 to = q * Vector3.forward * 0.8f; if (inn.f.items.Any(i => i.tall > 0 && Mathf.Abs(x + to.x - i.x) < i.w / 2f + 0.25f && Mathf.Abs(z + to.z - i.z) < i.d / 2f + 0.25f)) to = -to; LuminarGame.Place(knight, RoomAt + new Vector3(x + to.x, 0.05f, z + to.z), face * 90f); knight.SitOn(RoomAt + new Vector3(x, 0.47f, z), float.NaN, false); knight.transform.rotation = q;
    }
    bool Beside(float r) => folk.Any(p => p.go.activeSelf && (p.go.transform.position - knight.transform.position).magnitude < r);   // someone to talk to comes before something to use
    void Sleep() { if (knight.Health != null) knight.Health.RestoreFull(); if (clock != null) clock.SkipToMorning(); LuminarJournal.Toast("“This is the day which the LORD hath made; we will rejoice and be glad in it.” (Psalm 118:24) Your strength is full."); foreach (var p in folk) p.goal = null; resettle = 2; Keep(true); }
    int resettle;

    // ---------- talk, and the table ----------
    Person talker; void Speak(Person p)
    {
        string key = p.goal != null && (p.there || p.goal.leaving) ? p.goal.key : "any"; var a = Array.FindAll(book.says, s => s.who == p.who && s.key == key); if (a.Length == 0) a = Array.FindAll(book.says, s => s.who == p.who && s.key == "any"); if (p.who == "elara" && key == "any" && House().k == "cottage") a = a.Concat(book.says.Where(s => s.who == "elara" && s.key == "cottage")).ToArray(); if (a.Length == 0) return;
        talker = p; talking = true; if (p.rig.pose == LuminarRig.Pose.Stand) { Vector3 d = knight.transform.position - p.go.transform.position; p.a = Mathf.Atan2(d.x, d.z); } if (p.body != null && p.body.folk != null) p.body.folk.Talk(4f); actor.Say(p.name, a[p.said++ % a.Length].lines, () => { talking = false; talker = null; });
    }
    void Supper()
    {
        foreach (var p in folk) if (p.goal != null && p.goal.key == "supper") Snap(p); var y = Place("you", "sup"); if (y == null) return; Seat(y.x, y.z, y.face); var g = book.grace[F.sup % book.grace.Length].lines.Where(l => l.who == "" || folk.Any(p => p.who == l.who && p.here)).ToArray(); F.sup++; if (knight.Health != null) knight.Health.RestoreFull(); talking = true;
        void Next(int i) { if (i >= g.Length) { talking = false; talker = null; Events(true); Keep(true); return; } talker = folk.FirstOrDefault(p => p.who == g[i].who); if (talker != null && talker.body != null && talker.body.folk != null) talker.body.folk.Talk(3f); actor.Say(talker != null ? talker.name : "Supper", new[] { g[i].text }, () => Next(i + 1)); } Next(0);
    }

    // ---------- the balcony ---------- he looks out over all of it; the mouse or the right stick turns his head, E goes in
    void Balcony() => Veil(() => { balcony = true; inn.go.SetActive(false); actor.ExternalLock = true; orbit = knight.orbit; if (orbit != null) orbit.enabled = false; outYaw = House().r * 90f + 180f; outPitch = 8f; openedAt = Time.frameCount; });
    void Overlook(float dt)
    {
        var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current; Vector2 turn = (m != null ? m.delta.ReadValue() * 0.09f : Vector2.zero) + (g != null ? g.rightStick.ReadValue() * 110f * dt : Vector2.zero); outYaw += turn.x; outPitch = Mathf.Clamp(outPitch - turn.y, -14f, 42f);
        if (Time.frameCount > openedAt + 2 && ((k != null && (k.eKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)) || (g != null && (g.buttonNorth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame)))) Veil(InAgain);
    }
    void InAgain() { balcony = false; if (inn != null) inn.go.SetActive(true); if (orbit != null) orbit.enabled = true; actor.ExternalLock = false; }
    void LookOut() { var cam = Camera.main; if (cam == null) return; var o = House(); var f = Front(o, 0.4f); cam.transform.SetPositionAndRotation(transform.position + new Vector3(f.x, Ground((float)o.x, (float)o.z) + (o.k == "manor" ? 7.4f : 5.6f), f.z), Quaternion.Euler(outPitch, outYaw, 0)); }

    // ---------- the smithy ---------- the anvil rings; what's made on it comes with the weapons
    static Vector3 Anvil = new Vector3(-0.7f, 1.1f, 0.3f), Patterns = new Vector3(2f, 1f, -1.4f);
    bool Forge(R.Thing o) { if (!looks.TryGetValue(o.i, out var l)) return false; Vector3 p = l.go.transform.InverseTransformPoint(knight.transform.position); if (new Vector2(p.x - Anvil.x, p.z - Anvil.z).magnitude < 1.7f) { Offer("Work", "the anvil", () => Hammer(l.go.transform.TransformPoint(Anvil))); return true; } if (new Vector2(p.x - Patterns.x, p.z - Patterns.z).magnitude < 1.3f) { Offer("Look at", "the pattern wall", () => actor.Say("The pattern wall", new[] { "A sword, a greatsword, an axe, a spear, a mace and a dagger, each hung on its own nail.", "Every blade begins as one of these. What it becomes is up to the smith." })); return true; } return false; }
    void Hammer(Vector3 at) { if (!knight.Work(LuminarKnight.Chores.Chop, 2.1f, at, () => { if (LuminarStory.Flags.Contains("homestead:anvil")) return; LuminarStory.SetFlag("homestead:anvil"); LuminarJournal.Toast("The anvil rings true. You could make anything here."); })) return; StartCoroutine(Ring(at)); }
    System.Collections.IEnumerator Ring(Vector3 at) { for (int n = 0; n < 3; n++) { yield return new WaitForSeconds(n == 0 ? 0.45f : 0.62f); LuminarHuntSound.Play("clang", 0.6f); for (int i = 0; i < 10; i++) { var s = new GameObject("Spark").AddComponent<SpriteRenderer>(); s.sprite = Art.Puff; s.color = new Color(1f, 0.75f, 0.3f); s.transform.position = at; s.transform.localScale = Vector3.one * 0.05f; sparks.Add((s.transform, new Vector3(UnityEngine.Random.Range(-1.7f, 1.7f), UnityEngine.Random.Range(1f, 3.6f), UnityEngine.Random.Range(-1.7f, 1.7f)), UnityEngine.Random.Range(0.4f, 0.9f))); } } }
}
