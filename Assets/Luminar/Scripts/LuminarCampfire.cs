using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using R = LuminarHuntRules;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// A campfire he has laid himself: a ring of stones, logs, flames, sparks and smoke that lean with the wind, and a light at
// night. It burns nine minutes and sinks to embers. Sit by it (E) and its page opens: put up to three things in the pan and
// cook them (turn it when it's golden, take it off when it's golden again), eat, read a verse, or sleep till morning or evening
// (rested, and saved). Lighting another puts this one out.
public sealed class LuminarCampfire : MonoBehaviour
{
    static LuminarCampfire fire; public static bool IsOpen { get; private set; }
    LuminarInteractor actor; LuminarKnight knight; Light glow; AudioSource crackle, sizzle; GameObject seat; float born, k = 0.05f; const float Burns = 480f, Embers = 60f;
    sealed class Puff { public Transform t; public SpriteRenderer r; public float at, x, z; } readonly List<Puff> flames = new List<Puff>(), smoke = new List<Puff>(), sparks = new List<Puff>();
    readonly List<string> picks = new List<string>(); List<string> cooked; R.Pan pan; string note = ""; CursorLockMode cursorBefore; Vector2 scroll; float flip;

    public static void Light(Vector3 at, LuminarInteractor who)
    {
        if (fire != null) Destroy(fire.gameObject); var g = LuminarHuntArt.Put("Campfire", null, LuminarHuntArt.HearthMesh()); g.transform.position = at; fire = g.AddComponent<LuminarCampfire>(); fire.Build(who); LuminarJournal.Toast("The kindling catches. Sit down by it.");
    }
    void Build(LuminarInteractor who)
    {
        actor = who; knight = who.GetComponent<LuminarKnight>(); born = Time.time;
        Puff Make(string n, float at) { var g = new GameObject(n); g.transform.SetParent(transform, false); var r = g.AddComponent<SpriteRenderer>(); r.sprite = LuminarHuntArt.Puff; r.color = Color.clear; return new Puff { t = g.transform, r = r, at = at }; }
        for (int i = 0; i < 18; i++) flames.Add(Make("Flame", i / 18f)); for (int i = 0; i < 7; i++) smoke.Add(Make("Smoke", i / 7f)); for (int i = 0; i < 8; i++) sparks.Add(Make("Spark", Random.value));
        var l = new GameObject("Firelight"); l.transform.SetParent(transform, false); l.transform.localPosition = new Vector3(0, 0.9f, 0); glow = l.AddComponent<Light>(); glow.type = LightType.Point; glow.color = new Color(1f, 0.55f, 0.24f); glow.range = 11f;
        crackle = LuminarHuntSound.Loop(gameObject, "fire", 0.6f, true); LuminarHuntSpot.Make(who, transform, "Sit by", "the fire", 2.6f, _ => Sit());
    }
    void OnDestroy() { if (fire == this) fire = null; if (seat != null) Destroy(seat); if (IsOpen && actor != null) Close(); }

    void Sit()
    {
        Vector3 to = transform.position - knight.transform.position; to.y = 0f; float d = to.magnitude; Vector3 u = d > 0.05f ? to / d : knight.transform.forward; Vector3 at = transform.position - u * Mathf.Max(1.5f, d + 0.3f);   // behind him, so he sits down facing the fire
        if (Terrain.activeTerrain != null) at.y = Terrain.activeTerrain.SampleHeight(at) + Terrain.activeTerrain.transform.position.y; if (seat != null) Destroy(seat); seat = LuminarHuntArt.Put("Log Seat", null, LuminarHuntArt.LogMesh()); seat.transform.SetPositionAndRotation(at + Vector3.up * 0.22f, Quaternion.LookRotation(u));
        knight.SitOn(at + Vector3.up * 0.45f, float.NaN, false); actor.ExternalLock = true; IsOpen = true; note = ""; picks.Clear(); pan = null; cursorBefore = Cursor.lockState; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }
    void Close() { IsOpen = false; pan = null; if (sizzle != null) Destroy(sizzle); if (actor != null) actor.ExternalLock = false; Cursor.lockState = cursorBefore; if (LuminarGame.Current != null) LuminarGame.Current.Save(); }

    void Update()
    {
        float dt = Time.deltaTime, age = Time.time - born, T = Time.time; if (IsOpen && fire == this) born = Mathf.Max(born, Time.time - Burns + 30f);   // it doesn't go out while he sits by it
        if (age > Burns + Embers) { LuminarJournal.Toast("Your campfire has gone out."); Destroy(gameObject); return; } k = age > Burns ? 1f - (age - Burns) / Embers : Mathf.Min(1f, k + dt * 0.5f);
        var cam = Camera.main; Quaternion face = cam != null ? cam.transform.rotation : Quaternion.identity; Vector3 w = new Vector3(Mathf.Sin(T * 0.13f), 0, Mathf.Cos(T * 0.13f)) * 0.8f;
        for (int i = 0; i < flames.Count; i++) { var p = flames[i]; p.at += dt * (1.15f + i % 4 * 0.2f); if (p.at > 1f) { p.at -= 1f; p.x = Random.Range(-0.13f, 0.13f); p.z = Random.Range(-0.13f, 0.13f); } float u = p.at, s = (0.5f * (1f - u) + 0.1f) * (0.6f + 0.4f * k); p.t.localPosition = new Vector3(p.x * (1f - u) + w.x * u * u * 0.25f, 0.14f + u * 0.95f * (0.35f + 0.65f * k), p.z * (1f - u) + w.z * u * u * 0.25f); p.t.rotation = face; p.t.localScale = new Vector3(s * 0.75f, s * 1.35f, 1f); p.r.color = new Color(1f, 0.80f - u * 0.5f, 0.32f - u * 0.26f, Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.15f + 0.1f)) * 0.8f * k); }
        foreach (var p in smoke) { p.at = Mathf.Repeat(p.at + dt * 0.2f, 1f); float u = p.at; p.t.localPosition = new Vector3(w.x * u * 1.7f, 0.9f + u * 3f, w.z * u * 1.7f); p.t.rotation = face; p.t.localScale = Vector3.one * (0.3f + u * 1.3f); p.r.color = new Color(0.66f, 0.64f, 0.61f, Mathf.Sin(Mathf.PI * u) * 0.2f * (0.3f + 0.7f * k)); }
        foreach (var p in sparks) { p.at += dt * 0.9f; if (p.at > 1f) { p.at = 0f; p.x = Random.value * 6.28f; } float u = p.at; p.t.localPosition = new Vector3(Mathf.Cos(p.x) * 0.3f * u + w.x * u * 0.5f, 0.3f + u * 1.7f, Mathf.Sin(p.x) * 0.3f * u + w.z * u * 0.5f); p.t.rotation = face; p.t.localScale = Vector3.one * 0.035f; p.r.color = new Color(1f, 0.82f, 0.44f, (1f - u) * k); }
        var clock = LuminarVillageClock.Main; bool night = clock != null && clock.Night; glow.intensity = (night ? 3.2f : 0.8f) * k * (0.86f + 0.09f * Mathf.Sin(T * 17f) + 0.06f * Mathf.Sin(T * 29f)); crackle.volume = 0.6f * k;
        if (!IsOpen) return; var kb = Keyboard.current; var pad = Gamepad.current; flip = Mathf.Max(0f, flip - dt * 3f);
        if (pan != null) { pan.Step(dt); if (sizzle != null) sizzle.volume = 0.2f + 0.3f * (float)pan.b; if ((kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame)) Turn(); if (pan != null && pan.over) Plate(); }
        else if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) Close();
    }

    // ---------- the pan ----------
    void Cook() { cooked = new List<string>(picks); foreach (var p in picks) LuminarGear.Add(p, -1); picks.Clear(); pan = new R.Pan(R.Recipe(cooked), () => Random.value); note = "Listen to it. Turn it when it's golden."; sizzle = LuminarHuntSound.Loop(gameObject, "sizzle", 0.2f, false); }
    void Turn() { string r = pan.Press(); if (r == null) return; LuminarHuntSound.Play(r == "golden" ? "golden" : "earth", 0.5f); flip = 1f; note = $"First side: {r}. Now the other."; }
    void Plate()
    {
        string id = pan.id; int q = pan.Quality; pan = null; if (sizzle != null) Destroy(sizzle); string meal = LuminarMeals.Id(id, q); LuminarGear.Add(meal);
        bool fresh = cooked.Count > 1 && id != "plainMeal" && !LuminarStory.Flags.Contains("recipe:" + id); if (fresh) { LuminarStory.SetFlag("recipe:" + id); LuminarJournal.Write("recipe:" + id, "By the campfire", $"I made {R.DishOf(id).name} for the first time ({string.Join(", ", cooked.ConvertAll(c => Name(c).ToLower()))}). It went in my recipe book."); LuminarHuntSound.Play("good", 0.5f); }
        note = (fresh ? "A new recipe for your book! " : "") + LuminarMeals.Name(meal) + (q == 2 ? ": golden on both sides. It will do you half as much good again." : q == 1 ? ": and it smells wonderful." : ": a bit much on the fire. Still, it's food.");
    }
    static string Name(string id) { var it = LuminarGear.Get(id); return it != null ? it.name : id; }
    void Rest(float fraction, string words) { var c = LuminarVillageClock.Main; if (c != null) { if (fraction <= c.Fraction) c.day++; c.dayFraction = fraction; } knight.Health.RestoreFull(); note = words; if (LuminarGame.Current != null) LuminarGame.Current.Save(); }
    static readonly string[] Verses = { "“The LORD is my light and my salvation; whom shall I fear?”  Psalm 27:1", "“And Jesus said unto them, Come and dine.”  John 21:12", "“He maketh me to lie down in green pastures: he leadeth me beside the still waters.”  Psalm 23:2", "“Be still, and know that I am God.”  Psalm 46:10", "“They that wait upon the LORD shall renew their strength; they shall mount up with wings as eagles.”  Isaiah 40:31", "“Come unto me, all ye that labour and are heavy laden, and I will give you rest.”  Matthew 11:28", "“Thy word is a lamp unto my feet, and a light unto my path.”  Psalm 119:105" };

    // ---------- the page ----------
    GUIStyle title, label, small, button; static Texture2D white, blob;
    void OnGUI()
    {
        if (!IsOpen || fire != this || LuminarMenu.IsOpen) return;
        if (title == null)
        {
            white = Texture2D.whiteTexture; blob = new Texture2D(96, 96, TextureFormat.RGBA32, false); for (int j = 0; j < 96; j++) for (int i = 0; i < 96; i++) { float dx = (i - 47.5f) / 47.5f, dy = (j - 47.5f) / 47.5f, a = Mathf.Atan2(dy, dx), r = Mathf.Sqrt(dx * dx + dy * dy); blob.SetPixel(i, j, new Color(1, 1, 1, Mathf.Clamp01((0.86f + 0.08f * Mathf.Sin(a * 3f) + 0.04f * Mathf.Sin(a * 5f) - r) * 24f))); } blob.Apply(false);
            title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold }; title.normal.textColor = new Color(1f, 0.91f, 0.70f); label = new GUIStyle(GUI.skin.label) { fontSize = 23, wordWrap = true, richText = true }; label.normal.textColor = new Color(0.95f, 0.92f, 0.84f); small = new GUIStyle(label) { fontSize = 19 }; small.normal.textColor = new Color(0.72f, 0.67f, 0.57f); button = new GUIStyle(GUI.skin.button) { fontSize = 21, wordWrap = true, richText = true };
        }
        var keep = GUI.matrix; var col = GUI.color; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f)); var p = new Rect(1130, 60, 740, 960); Fill(p, new Color(0.10f, 0.075f, 0.05f, 0.95f)); float X = p.x + 28, W = p.width - 56, y = p.y + 20;
        GUI.Label(new Rect(X, y, W, 46), pan != null ? "In the pan" : "By the fire", title); y += 52; if (note != "") { GUI.Label(new Rect(X, y, W, 96), note, label); } y += 100;
        if (pan != null) { DrawPan(X, y, W); GUI.matrix = keep; GUI.color = col; return; }
        GUI.Label(new Rect(X, y, W, 34), "Into the pan (up to three)", label); y += 38; int n = 0;
        foreach (var id in R.Pantry) { int have = LuminarGear.Count(id); if (have <= 0) continue; int used = picks.FindAll(q => q == id).Count; var r = new Rect(X + n % 4 * (W / 4f), y + n / 4 * 58, W / 4f - 8, 52); GUI.backgroundColor = used > 0 ? new Color(1f, 0.8f, 0.35f) : Color.white; if (GUI.Button(r, $"{Name(id)} × {have - used}" + (used > 0 ? "  (in)" : ""), button)) { if (used > 0) picks.RemoveAll(q => q == id); else if (picks.Count < 3) picks.Add(id); } n++; }
        GUI.backgroundColor = Color.white; if (n == 0) { GUI.Label(new Rect(X, y, W, 60), "Nothing to cook. Hunt, fish, or buy salt, spices and grain at an inn or a store.", small); n = 1; } y += (n + 3) / 4 * 58 + 8;
        if (picks.Count > 0) { string id = R.Recipe(picks); bool known = picks.Count == 1 || id == "plainMeal" || LuminarStory.Flags.Contains("recipe:" + id); GUI.Label(new Rect(X, y, W - 170, 56), known ? $"{R.DishOf(id).name}: {LuminarMeals.Describe(LuminarMeals.Id(id, 1))}" : "Something new? Cook it and see.", small); if (GUI.Button(new Rect(X + W - 160, y, 152, 50), "Cook it", button)) { Cook(); GUI.matrix = keep; return; } } y += 66;
        GUI.Label(new Rect(X, y, W, 34), "Your plate", label); y += 38; var meals = LuminarMeals.Carried(); float room = p.yMax - 190 - y; scroll = GUI.BeginScrollView(new Rect(X, y, W, room), scroll, new Rect(0, 0, W - 24, Mathf.Max(meals.Count, 1) * 58)); if (meals.Count == 0) GUI.Label(new Rect(0, 0, W, 34), "Nothing cooked yet.", small);
        for (int i = 0; i < meals.Count; i++) { GUI.Label(new Rect(0, i * 58, W - 170, 56), $"{LuminarMeals.Name(meals[i])} × {LuminarGear.Count(meals[i])}\n<size=17>{LuminarMeals.Describe(meals[i])}</size>", label); if (GUI.Button(new Rect(W - 160, i * 58 + 4, 130, 46), "Eat", button)) note = LuminarMeals.Eat(meals[i], knight); } GUI.EndScrollView();
        y = p.yMax - 178; float b = W / 4f; if (GUI.Button(new Rect(X, y, b - 8, 62), "Read a verse", button)) note = Verses[Random.Range(0, Verses.Length)];
        if (GUI.Button(new Rect(X + b, y, b - 8, 62), "Sleep till\nmorning", button)) Rest(0.27f, "You sleep under a sky full of stars and wake to birdsong, rested. “I laid me down and slept; I awaked; for the LORD sustained me.” (Psalm 3:5)"); if (GUI.Button(new Rect(X + b * 2, y, b - 8, 62), "Rest till\nevening", button)) Rest(0.80f, "The light goes long and gold, and then goes. The fire is warm. Rested, and saved."); if (GUI.Button(new Rect(X + b * 3, y, b - 8, 62), "Get up", button)) Close();
        int book = 0; foreach (var d in R.Dishes) if (LuminarStory.Flags.Contains("recipe:" + d.id)) book++; GUI.Label(new Rect(X, p.yMax - 104, W, 60), $"Recipes found: {book} of 11. Sticks: {LuminarHunt.Sticks}." + (LuminarMeals.Left > 0 ? $"  {LuminarMeals.Word(LuminarMeals.Fx)}: {LuminarMeals.Left / 60f:0.#} min left." : "") + "\nEsc or B to get up; then walk to stand.", small);
        GUI.matrix = keep; GUI.color = col;
    }
    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }
    static void Blob(float cx, float cy, float rx, float ry, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(cx - rx, cy - ry, rx * 2, ry * 2), blob); GUI.color = o; }
    void DrawPan(float X, float y, float W)
    {
        using var quiet = GUI.Quiet();   // (A turns it: Update)
        float cx = X + W / 2, cy = y + 200, b = (float)pan.b; Color raw = new Color(0.84f, 0.55f, 0.47f), gold = new Color(0.86f, 0.62f, 0.30f), dark = new Color(0.55f, 0.31f, 0.13f), burnt = new Color(0.11f, 0.08f, 0.06f), c = b < 0.62f ? Color.Lerp(raw, gold, b / 0.62f) : b < 0.85f ? Color.Lerp(gold, dark, (b - 0.62f) / 0.23f) : Color.Lerp(dark, burnt, (b - 0.85f) / 0.25f);
        Blob(cx, cy, 300, 170, new Color(1f, 0.45f, 0.12f, 0.16f)); Fill(new Rect(cx + 200, cy - 16, 130, 32), new Color(0.07f, 0.06f, 0.05f)); Blob(cx, cy, 256, 138, new Color(0.07f, 0.06f, 0.05f)); Blob(cx, cy - 6, 234, 120, new Color(0.17f, 0.15f, 0.13f));
        float hop = Mathf.Sin(flip * Mathf.PI), thin = Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(flip * Mathf.PI))); var spots = cooked.Count == 1 ? new[] { new Vector3(0, 0, 128) } : new[] { new Vector3(-92, 14, 84), new Vector3(72, -26, 74), new Vector3(52, 46, 62) }; for (int i = 0; i < Mathf.Min(spots.Length, cooked.Count); i++) { var s = spots[i]; Blob(cx + s.x + 4, cy + s.y + 10, s.z * 1.03f, s.z * 0.52f, new Color(0, 0, 0, 0.45f)); Blob(cx + s.x, cy + s.y - hop * 90f, s.z, s.z * 0.5f * thin, c); Blob(cx + s.x - s.z * 0.25f, cy + s.y - hop * 90f - s.z * 0.14f * thin, s.z * 0.4f, s.z * 0.13f * thin, new Color(1f, 0.94f, 0.8f, 0.18f)); }
        for (int i = 0; i < 12; i++) { float a = Mathf.Repeat(Time.time * (1.2f + i * 0.13f) + i * 0.37f, 1f); Blob(cx + Mathf.Cos(i * 2.4f) * (170 + i * 3), cy + Mathf.Sin(i * 2.4f) * 78 - a * 50, 4, 4, new Color(1f, 0.91f, 0.67f, 0.7f * (1f - a))); }
        float by = cy + 170, bw = W - 60, bx = X + 30; Fill(new Rect(bx - 5, by - 5, bw + 10, 40), new Color(0, 0, 0, 0.6f)); foreach (var (from, to, k2) in new[] { (0f, 0.42f, raw), (0.42f, 0.62f, new Color(0.85f, 0.66f, 0.38f)), (0.62f, 0.80f, new Color(1f, 0.82f, 0.24f)), (0.80f, 0.92f, dark), (0.92f, 1.10f, burnt) }) Fill(new Rect(bx + from / 1.1f * bw, by, (to - from) / 1.1f * bw - 2, 30), k2); Fill(new Rect(bx + Mathf.Min(1.1f, b) / 1.1f * bw - 4, by - 14, 8, 58), Color.white);
        if (GUI.Button(new Rect(cx - 160, by + 80, 320, 76), pan.side == 0 ? "Turn it  (Space / A)" : "Take it off  (Space / A)", button)) Turn();
    }
}
