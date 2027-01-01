using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using R = LuminarHomesteadRules;
using Art = LuminarHomesteadArt;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The Homestead: the hidden meadow, his to build and farm once King Karl has given him the key. The rules are LuminarHomesteadRules
// (the same as the phone's Web/homestead); this keeps what stands there, the animals, the night's lamps, and the work at hand.
//   WORK    walk up to anything and press E: sow, water, gather, pick, sell, sit, or the house (rest, a bigger house, Father's list).
//   BUILD   O anywhere in the meadow, or from the house (on a pad): LuminarHomestead.Build.cs.
//   TIME    a day is eight minutes while he's home, so a crop is worth waiting for; the farm goes on at the world's pace when he's
//           away. It's kept in the save as one flag, homestead:farm=...
// This object stands at the meadow's middle (menu 6 puts it there).
public sealed partial class LuminarHomestead : MonoBehaviour
{
    public static LuminarHomestead Main { get; private set; }
    public Material water;                       // the rill's (menu 6 gives it the ponds')
    public const string Key = "homestead:key", Kept = "homestead:farm=";
    R.Farm F; bool owned, loaded, sought; Transform root; LuminarKnight knight; LuminarInteractor actor; LuminarHuntSpot spot; LuminarUsePoint point; Terrain land; LuminarChest hisChest; LuminarVillageClock clock; float usualDay = -1f; double lastTime = double.NaN, owing; float keepIn = 30f, lookIn, toldRank;
    readonly Dictionary<int, Art.Look> looks = new Dictionary<int, Art.Look>(); readonly Dictionary<int, string> kinds = new Dictionary<int, string>(); GameObject paths; AudioSource tune;
    static readonly System.Random rnd = new System.Random();

    public static bool Busy => Main != null && (Main.building || Main.panel != null || Main.balcony || Main.behindVeil != null);   // (the menu and the bow leave him be)
    void Awake() { Main = this; root = new GameObject("What stands here").transform; root.SetParent(transform, false); LuminarGame.Applied += Again; }
    void OnDestroy() { if (Main == this) Main = null; LuminarGame.Applied -= Again; Usual(); }
    void Again() { if (building) Leave(); if (balcony) InAgain(); if (inn != null) { inn.go.SetActive(false); inn = null; } if (behindVeil != null) { behindVeil = null; if (actor != null) actor.ExternalLock = false; } talking = false; talker = null; Shut(); loaded = false; }

    // ---------- where things are ----------
    float Ground(float x, float z) { var p = transform.position; return land != null ? land.SampleHeight(new Vector3(p.x + x, 0, p.z + z)) + land.transform.position.y - p.y : 0f; }
    Vector3 At(double x, double z, float up = 0f) => transform.position + new Vector3((float)x, Ground((float)x, (float)z) + up, (float)z);
    Vector3 Me { get { var d = knight.transform.position - transform.position; return new Vector3(d.x, d.y, d.z); } }
    bool Home => knight != null && R.Within(Me.x, Me.z) && Me.y > -6f && Me.y < 60f;   // (his father's cave lies under the meadow)
    static Quaternion Turn(int r) => Quaternion.Euler(0, 180f + 90f * r, 0);
    float Low(string k, double x, double z, int r)
    {
        if (R.Get(k).over) return Ground((float)x, (float)z) + 0.06f;
        var s = R.Farm.Size(k, r); float h = 1e9f; for (int a = -1; a < 2; a++) for (int b = -1; b < 2; b++) h = Mathf.Min(h, Ground((float)(x + a * s.w / 2.2), (float)(z + b * s.d / 2.2))); return Mathf.Max(h, Ground((float)x, (float)z) - 0.35f);
    }
    void Set(Art.Look l, string k, double x, double z, int r) { l.go.transform.position = transform.position + new Vector3((float)x, R.Get(k).field ? Ground((float)x, (float)z) + 0.02f : Low(k, x, z, r), (float)z); l.go.transform.rotation = Turn(r); }

    // ---------- the farm, out of the save and back ----------
    void Load()
    {
        loaded = true; owned = LuminarStory.Flags.Contains(Key); F = null; foreach (var f in LuminarStory.Flags) if (f.StartsWith(Kept)) { F = R.Farm.Unpack(f.Substring(Kept.Length), rnd.NextDouble); break; }
        if (F == null) F = new R.Farm(rnd.NextDouble); lastTime = double.NaN; owing = 0; Refresh(); resettle = 3;
    }
    void Keep(bool save = false) { if (!owned || F == null) return; LuminarStory.ClearFlags(Kept); LuminarStory.SetFlag(Kept + F.Pack()); keepIn = 45f; if (save && LuminarGame.Current != null) LuminarGame.Current.Save(); }
    // his purse is the farm's
    T With<T>(Func<T> act) { F.gold = knight.gold; T t = act(); knight.gold = Mathf.Max(0, (int)Math.Round(F.gold)); return t; }

    void Refresh()
    {
        if (land == null) land = Terrain.activeTerrain; var here = new HashSet<int>(); foreach (var o in F.items) { here.Add(o.i); Sync(o); } foreach (int i in looks.Keys.Where(i => !here.Contains(i)).ToList()) { Destroy(looks[i].go); looks.Remove(i); kinds.Remove(i); }
        LayPaths(); Herd(); Lights();
    }
    void LayPaths() { if (paths == null) paths = LuminarHuntArt.Put("Paths", root, new Mesh()); var f = paths.GetComponent<MeshFilter>(); var was = f.sharedMesh; f.sharedMesh = Art.Paths(F.items, Ground); if (was != null) Destroy(was); }
    void Sync(R.Thing o)
    {
        var q = R.Get(o.k); if (q.path) return; if (looks.TryGetValue(o.i, out var l) && kinds[o.i] != o.k) { Destroy(l.go); looks.Remove(o.i); l = null; } if (l == null) { looks[o.i] = l = new Art.Look(o.k, root); kinds[o.i] = o.k; l.Solid(q); } Set(l, o.k, o.x, o.z, o.r); Age(o, l);
    }
    void Age(R.Thing o, Art.Look l)
    {
        var q = R.Get(o.k); if (q.field) { double u = o.c == "" ? 0 : o.g / R.CropOf(o.c).days; l.Field(o.w > 0.05, o.c, u >= 1 ? 4 : Mathf.Min(3, (int)(u * 4))); } if (q.fruit != null) { double u = o.g / q.grow; l.Fruit(o.k, o.n > 0 ? 4 : u >= 1 ? 3 : (int)(u * 3)); }
    }

    // ---------- each frame ----------
    void Update()
    {
        if (knight == null) { knight = LuminarKnight.Main; if (knight == null) return; actor = knight.interactions != null ? knight.interactions : knight.GetComponent<LuminarInteractor>(); if (actor != null && spot == null) { spot = LuminarHuntSpot.Make(actor, transform, "Look at", "it", 2.1f, _ => Use()); point = spot.GetComponent<LuminarUsePoint>(); point.enabled = false; } }
        if (!loaded) Load(); if (!owned && LuminarStory.Flags.Contains(Key)) { owned = true; lastTime = double.NaN; }
        var d = Me; bool close = d.x * d.x + d.z * d.z < 170f * 170f; if (root.gameObject.activeSelf != close) root.gameObject.SetActive(close); float dt = Time.deltaTime; bool home = (Home || inn != null) && owned; Clock(home); Unveil(); if (!close) { Music(false, dt); return; }
        if (home) Welcome(); lookIn -= dt; if (lookIn < 0f) { lookIn = 0.5f; foreach (var o in F.items) if (looks.TryGetValue(o.i, out var l)) Age(o, l); Found(); }
        Family(dt); if (resettle > 0 && --resettle == 0) Settle(); World(dt); if (balcony) { point.enabled = false; Music(true, dt); Overlook(dt); return; } if (behindVeil != null) { point.enabled = false; return; } Music(home || building, dt); if (LuminarMenu.IsOpen) { point.enabled = false; return; }
        if (building) { Building(dt); point.enabled = false; return; } if (panel != null) { Panelled(); point.enabled = false; return; }
        bool free = home && actor != null && !actor.ControlsLocked && !actor.ExternalLock && knight.Move == LuminarKnight.Moves.Free && knight.Carried == null; Look(free); if (inn != null) return;
        var k = Keyboard.current; var g = Gamepad.current; if (free && ((k != null && k.oKey.wasPressedThisFrame) || (g != null && !LuminarLyre.IsOut && g.leftShoulder.isPressed && g.dpad.right.wasPressedThisFrame))) Enter();
    }
    // the farm keeps the world's clock; while he's home the world's days are eight minutes long
    void Usual() { if (clock != null && usualDay > 0f) clock.secondsPerDay = usualDay; usualDay = -1f; }
    void Clock(bool home)
    {
        if (clock == null) { clock = LuminarVillageClock.Main; if (clock == null) return; } if (home && usualDay < 0f) { usualDay = clock.secondsPerDay; clock.secondsPerDay = Mathf.Min(usualDay, (float)R.Day); } else if (!home && usualDay > 0f) Usual(); if (!owned) return;
        double now = clock.day + clock.Fraction; if (double.IsNaN(lastTime)) { lastTime = now; F.clock = clock.Fraction * R.Day; return; } double gone = now - lastTime; if (gone < 0) { lastTime = now; return; } lastTime = now; owing += Math.Min(gone, 3) * R.Day; if (owing < 0.5) return;
        With(() => { while (owing > 0) { double s = Math.Min(10, owing); F.Tick(s); owing -= s; } return 0; }); Events(home); keepIn -= Time.deltaTime * 30f; if (keepIn < 0f) Keep();
    }
    void Events(bool home)
    {
        int ripe = 0; foreach (var e in F.log) { if (e.e == "goal") { LuminarJournal.Toast($"Father's list: {e.name}. Done! (+{e.gold} gold)"); LuminarHuntSound.Play("good"); } else if (e.e == "rank") { LuminarJournal.Toast($"{R.Ranks[e.r].name}. There's more to build now."); LuminarHuntSound.Play("good"); if (e.r >= 3) LuminarJournal.Write("homestead:rank" + e.r, "The Homestead", e.r == 3 ? "It's a home again. Father walked the whole of it this evening, touching the fence posts, and said nothing at all, which is how you know." : "“And the LORD God planted a garden eastward in Eden; and there he put the man whom he had formed.” (Genesis 2:8) I sat by the falls till the lamps came on."); } else if (e.e == "ripe") ripe++; else if (e.e == "dawn" && e.rain && home) LuminarJournal.Toast("Soft rain in the night. The fields are drinking it."); }
        if (ripe > 0 && home) LuminarJournal.Toast(ripe == 1 ? "Something's ready to gather." : $"{ripe} things are ready to gather."); F.log.Clear();
    }
    void Found()   // what he's brought home from elsewhere
    {
        if (!owned) return; if (hisChest == null && !sought) { sought = true; hisChest = Array.Find(FindObjectsByType<LuminarChest>(FindObjectsSortMode.None), c => c.id == "aldric-chest"); } if (hisChest != null && hisChest.Opened && F.has.Add("cave")) { F.cave = 1; LuminarJournal.Toast("Father's wooden sword is with your keepsakes: set it wherever you like."); Keep(); } for (int i = 0; i < 3; i++) if (LuminarTourney.HasCup(i)) F.has.Add("cup" + i);
    }
    void Welcome()
    {
        if (LuminarStory.Flags.Contains("homestead:seen")) return; LuminarStory.SetFlag("homestead:seen"); Keep(); LuminarJournal.Toast("Home. It's yours now, all of it. Press O to build; walk up to the turned field to sow it."); LuminarJournal.Write("homestead:first", "The Homestead", "I turned the King's key and the gate swung in without a sound. The meadow, the falls, the old cottage with its thatch gone green: all as he described it. There's one field turned over by the lane, as though someone had only just gone in to supper.");
    }

    // ---------- the work at hand ----------
    string verb = "", label = ""; Action act;
    void Offer(string v, string l, Action a) { verb = v; label = l; act = a; }
    void Look(bool free)
    {
        act = null; Vector3 at = knight.transform.position; if (free && inn != null) Indoors(); else if (free)
        {
            Vector3 p = Me; double best = 1e9; foreach (var o in F.items)
            {
                var q = R.Get(o.k); var s = R.Farm.Size(o.k, o.r); double dx = Math.Max(0, Math.Abs(p.x - o.x) - s.w / 2), dz = Math.Max(0, Math.Abs(p.z - o.z) - s.d / 2), d = R.Hyp(dx, dz); if (d > 1.6) continue; double rate = d - (q.field || o.n > 0 ? 0.6 : 0); if (rate >= best) continue; var it = o; var keep = act; act = null;
                if (q.field) { if (F.Ripe(o)) Offer("Gather", "the " + R.CropOf(o.c).name.ToLower(), () => Gather(it)); else if (o.c == "") Offer("Sow", "the field", () => Sow(it)); else if (o.w <= 0.12) Offer("Water", "the " + R.CropOf(o.c).name.ToLower(), () => Water(it)); }
                else if (o.n > 0) Offer(q.fruit != null ? "Pick" : "Collect", "the " + R.NameOf(q.fruit ?? q.gives).ToLower(), () => Pick(it)); else if (o.k == "stand") Offer("Sell at", "the farm stand", Stand); else if (q.sit) Offer("Sit at", "the " + q.name.ToLower(), () => Sit(it)); else if (q.home) Offer("Go to", "the house", () => HousePage(it)); else if (o.k == "smithy") { if (Forge(it)) { rate = -1; } } else if (o.k == "scripture") Offer("Read", "the stone", () => actor.Say("The stone", new[] { "“And if it seem evil unto you to serve the LORD, choose you this day whom ye will serve; … but as for me and my house, we will serve the LORD.” — Joshua 24:15" }));
                if (act != null) best = rate; else act = keep;
            }
        }
        if (act != null && verb != "Go" && verb != "Sit to" && Beside(inn != null ? 1.2f : 1.7f)) act = null; point.enabled = act != null; if (act != null) { point.verb = verb; point.label = label; spot.transform.position = at + knight.transform.forward * 0.4f; }
    }
    void Use() { act?.Invoke(); }
    void Work(R.Thing o, LuminarKnight.Chores how, string sound, Action done) { if (knight.Work(how, 0.9f, At(o.x, o.z), () => { done(); if (looks.TryGetValue(o.i, out var l)) Age(o, l); Events(true); Keep(); })) LuminarHuntSound.Play(sound, 0.5f); }
    void Water(R.Thing o) => Work(o, LuminarKnight.Chores.Kneel, "water", () => { F.Water(o); if (F.water < 4) LuminarJournal.Toast("Watered. A well within 14 metres would do that for you."); });
    void Gather(R.Thing o) => Work(o, LuminarKnight.Chores.Kneel, "sticks", () => { var c = R.CropOf(o.c); var g = F.Gather(o); if (g.n == 0) return; LuminarJournal.Toast($"+{g.n} {R.NameOf(g.what).ToLower()}." + (F.gather < 7 && c != null ? " " + c.verse : "")); LuminarHuntSound.Play("golden", 0.5f); if (g.what == "wheat") LuminarStory.SetFlag("has:wheat"); });
    void Pick(R.Thing o) => Work(o, R.Get(o.k).fruit != null ? LuminarKnight.Chores.Reach : LuminarKnight.Chores.Kneel, "sticks", () => { var g = F.Pick(o); if (g.n > 0) { LuminarJournal.Toast($"+{g.n} {R.NameOf(g.what).ToLower()}."); LuminarHuntSound.Play("golden", 0.5f); } });
    void Sow(R.Thing o) => Show("What will you sow?", "Water it once it's sown. It grows dry as well, only slower.", R.Crops.Select(c => new Choice { text = $"{c.name}: seed {c.seed} gold, gives {c.many}, about {Math.Round(c.days * R.Day / 60)} minutes", on = knight.gold >= c.seed, act = () => { Shut(); Work(o, LuminarKnight.Chores.Kneel, "dig", () => With(() => F.Sow(o, c.id))); } }).ToArray());
    static readonly string[] Pantry = { "wheat", "barley", "mustard", "grape" };   // what a campfire's pan can use (LuminarHuntRules.Pantry; there it's "grapes")
    void Stand()
    {
        if (F.bag.Count == 0) { LuminarJournal.Toast("Your baskets are empty. Gather something first."); return; } var some = Pantry.Where(k => F.bag.ContainsKey(k) || F.bag.ContainsKey(k + "+")).ToArray();
        Show("The farm stand", string.Join(", ", F.bag.Select(b => $"{b.Value} {R.NameOf(b.Key).ToLower()}" + (b.Key.EndsWith("+") ? " (milled)" : ""))) + ".", new[] {
            new Choice { text = $"Sell it all for {F.Worth()} gold", on = true, act = () => { int g = With(() => F.Sell()); Shut(); LuminarHuntSound.Play("coin"); LuminarJournal.Toast($"+{g} gold."); Keep(true); } },
            new Choice { text = "Put a little by for the campfire", on = some.Length > 0, act = () => { foreach (string k in some) { string b = F.bag.ContainsKey(k) ? k : k + "+"; int n = Mathf.Min(2, F.bag[b]); if ((F.bag[b] -= n) <= 0) F.bag.Remove(b); LuminarGear.Add(k == "grape" ? "grapes" : k, n); } Shut(); LuminarJournal.Toast("Two of each, in your pack, for the pan."); Keep(true); } } });
    }
    static readonly string[] Quiet = { "“He maketh me to lie down in green pastures: he leadeth me beside the still waters.” (Psalm 23:2)", "“In quietness and in confidence shall be your strength.” (Isaiah 30:15)", "“But they shall sit every man under his vine and under his fig tree; and none shall make them afraid.” (Micah 4:4)", "“Better is an handful with quietness, than both the hands full with travail and vexation of spirit.” (Ecclesiastes 4:6)", "“Consider the lilies of the field, how they grow; they toil not, neither do they spin.” (Matthew 6:28)" };
    void Sit(R.Thing o)
    {
        Vector3 front = Turn(o.r) * Vector3.forward, seat = At(o.x, o.z, 0.5f); if (o.k == "fire") { Vector3 u = knight.transform.position - At(o.x, o.z); u.y = 0; seat = At(o.x, o.z, 0.4f) + (u.sqrMagnitude > 0.01f ? u.normalized : front) * 1.3f; } else if (o.k == "pergola") seat += front * -0.4f;
        if (o.k != "fire") LuminarGame.Place(knight, At(o.x + front.x * 0.9, o.z + front.z * 0.9, 0.05f), Quaternion.LookRotation(-front).eulerAngles.y); knight.SitOn(seat, float.NaN, false); F.sit++; LuminarJournal.Toast(Quiet[UnityEngine.Random.Range(0, Quiet.Length)]); Keep();
    }
    void HousePage(R.Thing o)
    {
        string next = o.k == "cottage" ? "farmhouse" : o.k == "farmhouse" ? "manor" : null; var q = next != null ? R.Get(next) : null; bool open = next != null && F.Open(next); var c = new List<Choice> { new Choice { text = "Go in", on = true, act = () => { Shut(); GoIn(); } }, new Choice { text = "Rest till morning", on = true, act = () => { Shut(); if (knight.Health != null) knight.Health.RestoreFull(); if (clock != null) clock.SkipToMorning(); LuminarJournal.Toast("You sleep under your own roof, and wake to birds. Your strength is full."); Keep(true); } }, new Choice { text = "Build and move things", on = true, act = () => { Shut(); Enter(); } }, new Choice { text = "Father's list", on = true, act = List } };
        if (next != null) c.Add(new Choice { text = open ? $"Raise {q.name.Substring(0, 1).ToLower() + q.name.Substring(1)}: {F.Cost(next)} gold" : $"{q.name}: when this is {Small(R.Ranks[q.rank].name)}", on = open && knight.gold >= F.Cost(next), act = () => { string y = With(() => F.Rebuild(next)); if (y == null) { Shut(); Refresh(); Clear(); Settle(); if (next == "farmhouse") LuminarJournal.Toast("The twins are home, and Princess Madison with them."); LuminarHuntSound.Play("wood"); LuminarHuntSound.Play("good"); LuminarJournal.Toast(q.name + ". " + q.note); Events(true); Keep(true); } else LuminarJournal.Toast("It's bigger than the old house: " + y.ToLower() + " at its edge. Move things back a little, or move the house."); } });
        Show(R.Get(o.k).name, R.Get(o.k).note, c.ToArray());
    }
    static string Small(string s) => s.Substring(0, 1).ToLower() + s.Substring(1);
    void List() => Show("Father's list", string.Join("\n", R.Goals.Select(g => (F.goals.Contains(g.id) ? "<color=#8fd06a>✓  " + g.name + "</color>" : "    " + g.name + $"  <color=#DDD2BA>({g.gold} gold)</color>"))), new Choice[0]);
    void Clear()   // nothing is ever built on top of him
    {
        Vector3 p = Me; foreach (var o in F.items) { var q = R.Get(o.k); if (!q.solid || q.path) continue; var s = R.Farm.Size(o.k, o.r); if (Math.Abs(p.x - o.x) < s.w / 2 + 0.3 && Math.Abs(p.z - o.z) < s.d / 2 + 0.3) { for (int i = 1; i < 60; i++) { double a = i * 2.4, r = 1 + i * 0.35, x = p.x + Math.Cos(a) * r, z = p.z + Math.Sin(a) * r; if (R.Within(x, z) && !R.InPool(x, z, 1) && !R.InPond(x, z, 1) && F.items.All(t => { var e = R.Farm.Size(t.k, t.r); return !R.Get(t.k).solid || Math.Abs(x - t.x) > e.w / 2 + 0.5 || Math.Abs(z - t.z) > e.d / 2 + 0.5; })) { LuminarGame.Place(knight, At(x, z, 0.1f), knight.transform.eulerAngles.y); return; } } } }
    }

    // ---------- a page of choices ---------- (more than the four a conversation allows)
    sealed class Choice { public string text; public bool on; public Action act; } string panel, panelText; Choice[] choices; int pick, shownAt; CursorLockMode cursorWas;
    void Show(string title, string text, Choice[] of) { if (panel == null) cursorWas = Cursor.lockState; panel = title; panelText = text; choices = of; pick = 0; shownAt = Time.frameCount; actor.ExternalLock = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    void Shut() { if (panel == null) return; panel = null; if (actor != null) actor.ExternalLock = false; Cursor.lockState = cursorWas; Cursor.visible = cursorWas != CursorLockMode.Locked; }
    void Panelled()
    {
        if (Time.frameCount <= shownAt + 1) return; var k = Keyboard.current; var g = Gamepad.current; bool K(UnityEngine.InputSystem.Controls.ButtonControl b) => b != null && b.wasPressedThisFrame;
        if (K(k?.escapeKey) || K(g?.buttonEast)) { Shut(); return; } if (choices.Length == 0) { if (K(k?.eKey) || K(g?.buttonNorth) || K(g?.buttonSouth)) Shut(); return; }
        if (K(k?.downArrowKey) || K(k?.sKey)) pick = (pick + 1) % choices.Length; if (K(k?.upArrowKey) || K(k?.wKey)) pick = (pick + choices.Length - 1) % choices.Length; if (K(k?.eKey) || K(k?.enterKey)) Choose(pick);
    }
    void Choose(int i) { var c = choices[i]; if (c.on) c.act(); else LuminarHuntSound.Play("wood", 0.3f); }

    static readonly Color Dark = new Color(0.13f, 0.10f, 0.06f, 0.95f), Row = new Color(0.25f, 0.19f, 0.11f), Gold = new Color(1f, 0.88f, 0.55f); static GUIStyle head, words, small, button, tiny; static Texture2D white;
    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }
    static void Styles() { if (head != null) return; white = Texture2D.whiteTexture; head = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold }; head.normal.textColor = Gold; words = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true, richText = true }; words.normal.textColor = new Color(0.95f, 0.91f, 0.82f); small = new GUIStyle(words) { fontSize = 19 }; tiny = new GUIStyle(words) { fontSize = 16, alignment = TextAnchor.UpperCenter }; button = new GUIStyle(GUI.skin.button) { fontSize = 21, wordWrap = true, richText = true }; }
    void OnGUI()
    {
        if (veil > 0f) { var ink = GUI.color; GUI.color = new Color(0, 0, 0, Mathf.Clamp01(veil)); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = ink; } if (F == null || knight == null || LuminarMenu.IsOpen) return; bool home = Home && owned; if (!home && !building && panel == null) return; Styles(); var keep = GUI.matrix; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));
        if (building) DrawBuild(); else if (panel != null)
        {
            float h = 150 + GUI.Tall(words, panelText, 740) + choices.Length * 62 + 40; Rect p = new Rect(560, Mathf.Max(30, 540 - h / 2), 800, h); Fill(p, Dark); Fill(new Rect(p.x, p.y, p.width, 4), Gold); GUI.Label(new Rect(p.x + 30, p.y + 18, 740, 44), panel, head); float y = p.y + 70, t = GUI.Tall(words, panelText, 740); GUI.Label(new Rect(p.x + 30, y, 740, t + 4), panelText, words); y += t + 18; var on = choices;
            for (int i = 0; i < on.Length; i++) { if (i == pick && !GUI.UsingPad) Fill(new Rect(p.x + 24, y - 3, 752, 58), Gold); var was = GUI.enabled; GUI.enabled = on[i].on; if (GUI.Button(new Rect(p.x + 27, y, 746, 52), on[i].text, button)) { GUI.enabled = was; GUI.matrix = keep; Choose(i); return; } GUI.enabled = was; y += 62; } if (GUI.Button(new Rect(p.xMax - 190, y + 6, 160, 44), GUI.UsingPad ? "Close (B)" : "Close (Esc)", button)) Shut();
        }
        else if (!actor.ControlsLocked) { int r = F.Rank(); GUI.Label(new Rect(1500, 1030, 400, 34), $"<b><color=#ffe08a>{R.Ranks[r].name}</color></b>" + (r + 1 < R.Ranks.Length ? $"   {(int)F.Comfort()} / {R.Ranks[r + 1].at}" : "") + "   <color=#DDD2BA>" + (GUI.UsingPad ? "LB + D-pad right" : "O") + ": build</color>", new GUIStyle(small) { alignment = TextAnchor.MiddleRight }); }
        GUI.matrix = keep;
    }
    void Music(bool on, float dt) { if (tune == null) { if (!on) return; var c = Resources.Load<AudioClip>("Homestead/home-by-evening"); if (c == null) return; tune = gameObject.AddComponent<AudioSource>(); tune.clip = c; tune.loop = true; tune.spatialBlend = 0f; tune.volume = 0f; tune.Play(); } tune.volume = Mathf.MoveTowards(tune.volume, on && !LuminarLyre.IsOut ? 0.34f : 0f, dt * 0.15f); if (tune.volume <= 0f && !on && tune.isPlaying) tune.Pause(); else if (on && !tune.isPlaying) tune.UnPause(); }
}
