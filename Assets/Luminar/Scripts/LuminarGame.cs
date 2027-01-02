using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The save (browser state.js, in Unity): the knight, the clock, the journal and finds, the story and its quests.
// One file per slot in Application.persistentDataPath (luminar-slot1.json). It saves itself when the story moves on,
// on a find, a rest or a purchase, every minute, when you go through a door to another scene, and when you quit.
// F5 saves now; F9 loads the last save. It carries the knight from scene to scene (the chapel and back).
[DefaultExecutionOrder(-50)]
public sealed class LuminarGame : MonoBehaviour
{
    [Serializable] public class SaveData
    {
        public int version = 1;
        public string scene;
        public float[] pos;            // where the knight stood (world scene)
        public float yaw;
        public int day = 1;
        public float dayFraction = 0.42f;
        public int level = 1, xp, gold, potions, hp = -1;
        public int chapels;
        public List<string> flags = new List<string>();
        public List<string> items = new List<string>();   // what the knight carries (LuminarGear: bread, greater draughts, elixirs)
        public List<LuminarJournal.Entry> journal = new List<LuminarJournal.Entry>();
        public List<LuminarStory.QuestState> quests = new List<LuminarStory.QuestState>();
        public string savedAt;
    }

    public static LuminarGame Current { get; private set; }
    public const string NewGameStart = "New Game Start (Tobias's)";
    public int slot = 1;
    const string FirstQuest = "c0";   // waking at Tobias's (then chapter 1)
    public float autosaveSeconds = 60f;

    // set when going through a door: the scene to arrive in and where
    static string arriveScene, arriveAt;
    float autosaveAt, saveSoon = -1f;
    string toast;
    float toastUntil;

    // one village built by itself for testing (menu 6b) stands in for the whole world: doors lead back to it, and the save calls it the world
    public const string World = "LuminarWorld", QuickWorld = "LuminarQuick"; static bool quick;
    static string Real(string scene) => scene == QuickWorld ? World : scene;
    public static string Here => Real(SceneManager.GetActiveScene().name);
    public static string To(string scene) => scene == World && quick && Application.CanStreamedLevelBeLoaded(QuickWorld) ? QuickWorld : scene;

    public static event Action Applied;   // a save was just applied (things that show the story's flags refresh)
    public static string PathFor(int slot) => Path.Combine(Application.persistentDataPath, $"luminar-slot{slot}.json");
    public bool HasSave => File.Exists(PathFor(slot));

    void Awake()
    {
        if (Current != null && Current != this) { Destroy(gameObject); return; }   // the one from the scene before carries on
        Current = this; slot = PlayerPrefs.GetInt(SlotKey, slot); if (!HasSave) slot = LuminarChapters.Mine;   // (playing from a chapter: carry on with it)
        if (!HasSave && Here == World) LuminarIntro.Curtain();
        quick = SceneManager.GetActiveScene().name == QuickWorld;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        LuminarStory.Changed += SaveSoon;
        LuminarJournal.Written += SaveSoon;
    }

    const string SlotKey = "luminar.slot";
    public void Slot(int which) { slot = which; saveSoon = -1f; PlayerPrefs.SetInt(SlotKey, which); PlayerPrefs.Save(); }

    // start from a knight made for it (LuminarChapters): the world is opened afresh, and he stands at a named place or a spot on the land
    Vector3? spotAt; float spotYaw; bool opening;
    public void Begin(SaveData d, string at, Vector3? spot, float yaw, bool whole, bool intro)
    {
        Save(d); pending = d; spotAt = spot; spotYaw = yaw; opening = intro; arriveScene = World; arriveAt = at; Time.timeScale = 1f; Tell(d); LuminarIntro.Curtain();
        if (whole) quick = false; SceneManager.LoadScene(whole || !Application.CanStreamedLevelBeLoaded(To(World)) ? World : To(World));
    }
    // his own game again, where he left it
    public void Home()
    {
        var d = Read(slot); Time.timeScale = 1f; string to = d != null && !string.IsNullOrEmpty(d.scene) && Application.CanStreamedLevelBeLoaded(To(d.scene)) ? To(d.scene) : SceneManager.GetActiveScene().name;
        fresh = d == null; pending = d; back = true; Tell(d); LuminarIntro.Curtain(); SceneManager.LoadScene(to);
    }
    bool fresh, back;
    // the new scene's people look at the story as they wake, before the save is put on: let them see the one that's coming, not the one that's gone
    void Tell(SaveData d) { LuminarStory.Reset(); if (d != null) { LuminarStory.Chapels = d.chapels; foreach (var f in d.flags) LuminarStory.Flags.Add(f); } saveSoon = -1f; autosaveAt = Time.time + 1000f; }

    void OnDestroy()
    {
        if (Current != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        LuminarStory.Changed -= SaveSoon;
        LuminarJournal.Written -= SaveSoon;
    }

    void Start() { if (Current == this) StartCoroutine(Arrive(SceneManager.GetActiveScene(), true)); }   // a duplicate from the new scene does nothing

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) { if (scene.name == QuickWorld) quick = true; else if (scene.name == World) quick = false; if (Current == this) StartCoroutine(Arrive(scene, false)); }

    IEnumerator Arrive(Scene scene, bool first)
    {
        yield return null;   // let the scene's own Start run (knight, clock)
        var knight = FindFirstObjectByType<LuminarKnight>();
        if (first || fresh)
        {
            fresh = false;
            if (HasSave) Apply(Read(slot), knight, true);
            else
            {
                LuminarStory.Reset(); LuminarJournal.Restore(null); LuminarStory.Begin(FirstQuest);   // a new game
                // the storybook, and he wakes at Tobias the miller's, in Hearthvale (as in the browser game); out of the door, someone is waiting
                var bed = GameObject.Find(NewGameStart);
                if (bed != null && knight != null) { Place(knight, bed.transform.position, bed.transform.eulerAngles.y); opening = true; }
            }
        }
        else if (pending != null) Apply(pending, knight, back);
        back = false; bool begun = opening; opening = false;
        pending = null;
        // arriving through a door: stand at its spot
        if (!string.IsNullOrEmpty(arriveAt) && arriveScene == Real(scene.name) && knight != null)
        {
            var spot = GameObject.Find(arriveAt);
            if (spot != null && arriveAt == NewGameStart) Place(knight, spot.transform.position, spot.transform.eulerAngles.y);   // (indoors: no looking for the ground from above the ceiling)
            else if (spot != null)
            {
                // stand on whatever ground is there (the spot may sit a little above or below it)
                Vector3 at = spot.transform.position;
                if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit ground, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && !(ground.collider is CharacterController)) at = ground.point + Vector3.up * 0.05f;
                Place(knight, at, spot.transform.eulerAngles.y);
            }
            arriveAt = null;
        }
        if (spotAt != null && knight != null)
        {
            Vector3 at = spotAt.Value; var land = Terrain.activeTerrain; if (land != null) at.y = land.SampleHeight(at) + land.transform.position.y + 0.1f; Place(knight, at, spotYaw);
            LuminarJournal.Toast($"Chapter {LuminarChapters.Now}: {LuminarStory.CurrentTitle}" + (LuminarSkills.Points(knight) > 0 ? $".  You have {LuminarSkills.Points(knight)} skill points to spend (I, then Skills)." : "."));
        }
        spotAt = null; if (upAt != null) { if (knight != null) Place(knight, upAt.Value + Vector3.up * 0.1f, upYaw); upAt = null; }
        if (begun) { LuminarStory.SetFlag("start:mill"); LuminarIntro.Play(() => LuminarJournal.Toast("You wake at your grandfather Tobias's house in Hearthvale.")); }
        else LuminarIntro.Lift();
        // the sanctum is fought at the strength of a knight who cleared its maze (the maze isn't built yet)
        if (knight != null && knight.chapel != null && knight.level < 3) { LuminarProgress.SetLevel(knight, 3); knight.potions = Mathf.Max(knight.potions, 2); }
        autosaveAt = Time.time + autosaveSeconds;
    }

    SaveData pending;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.f5Key.wasPressedThisFrame) { Save(); Notify("Saved."); }
        if (kb != null && kb.f9Key.wasPressedThisFrame && HasSave) { LoadSaved(); }
        if (saveSoon > 0 && Time.time > saveSoon) { saveSoon = -1f; Save(); }
        if (Time.time > autosaveAt) { autosaveAt = Time.time + autosaveSeconds; Save(); }
        // go steps: is the knight at the place the quest wants?
        var step = LuminarStory.CurrentStep;
        if (step != null && step.kind == "go" && Time.time > lookAt)
        {
            lookAt = Time.time + 0.3f;   // looking the whole world through every frame was costly
            if (walker == null) { walker = FindFirstObjectByType<LuminarKnight>(); places = FindObjectsByType<LuminarPlace>(FindObjectsSortMode.None); }
            var knight = walker;
            if (knight != null)
                foreach (var p in places)
                    if (p != null && string.Equals(p.placeName, step.who, StringComparison.OrdinalIgnoreCase)
                        && Vector3.Distance(Flat(p.transform.position), Flat(knight.transform.position)) < p.radius)
                    { LuminarStory.Reached(p.placeName, knight.GetComponent<LuminarInteractor>()); break; }
        }
    }

    LuminarKnight walker; LuminarPlace[] places; float lookAt;

    void OnApplicationQuit() { if (Current == this) Save(); }

    void SaveSoon() => saveSoon = Time.time + 0.5f;

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

    // ---------- going through a door to another scene ----------
    public void Travel(string scene, string arriveAtObject)
    {
        if (!Application.CanStreamedLevelBeLoaded(To(scene))) { Notify($"The scene “{scene}” isn't in File > Build Profiles yet. Run menu 6 again (it adds it)."); return; }
        pending = Capture(includePosition: Here != scene);
        Save(pending);
        arriveScene = scene; arriveAt = arriveAtObject; cameIn = scene; cameBy = arriveAtObject; if (restedIn != scene) restedIn = null;
        SceneManager.LoadScene(To(scene));
    }

    // he fell down here: the same place again, with all he's found and done, whole; where he last rested in it, or at the way he came in
    string cameIn, cameBy, restedIn; Vector3 restedAt; float restedYaw;
    public void Rested(LuminarKnight k) { if (k == null || k.chapel != null) return; restedIn = Here; restedAt = k.transform.position; restedYaw = k.transform.eulerAngles.y; }
    public void Again()
    {
        var d = Capture(false); d.hp = -1; pending = d; back = false; if (restedIn == Here) { upAt = restedAt; upYaw = restedYaw; } else if (cameIn == Here && !string.IsNullOrEmpty(cameBy)) { arriveScene = Here; arriveAt = cameBy; }
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    Vector3? upAt; float upYaw;
    public static bool HasSaved => Current != null && Current.HasSave;

    // ---------- save and load ----------
    public void Save() { if (LuminarSpar.Running) return; var k = LuminarKnight.Main; if (k != null && k.Health != null && !k.Health.Alive) return; Save(Capture(true)); }   // (never as he lies there)

    void Save(SaveData d)
    {
        try
        {
            d.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            File.WriteAllText(PathFor(slot), JsonUtility.ToJson(d, true));
        }
        catch (Exception e) { Debug.LogWarning("Luminar: couldn't save: " + e.Message); }
    }

    public static SaveData Read(int slot)
    {
        try { return JsonUtility.FromJson<SaveData>(File.ReadAllText(PathFor(slot))); }
        catch { return null; }
    }

    public void LoadSaved()
    {
        var d = Read(slot);
        if (d == null) return;
        if (!string.IsNullOrEmpty(d.scene) && d.scene != Here && Application.CanStreamedLevelBeLoaded(To(d.scene)))
        { pending = d; SceneManager.LoadScene(To(d.scene)); return; }
        Apply(d, FindFirstObjectByType<LuminarKnight>(), true);
        Notify("Loaded the last save.");
    }

    SaveData Capture(bool includePosition)
    {
        var d = new SaveData { scene = Here };
        var knight = FindFirstObjectByType<LuminarKnight>();
        if (knight != null)
        {
            d.level = knight.level; d.xp = knight.xp; d.gold = knight.gold; d.potions = knight.potions;
            d.hp = knight.Health != null ? knight.Health.HP : -1;
            if (includePosition && knight.chapel == null)   // never save a spot inside a chapel scene
            {
                Vector3 p = knight.transform.position;
                d.pos = new[] { p.x, p.y, p.z }; d.yaw = knight.transform.eulerAngles.y;
            }
            else { var old = HasSave ? Read(slot) : null; if (old != null) { d.pos = old.pos; d.yaw = old.yaw; d.scene = old.scene; } }
        }
        var clock = LuminarVillageClock.Main;
        if (clock != null) { d.day = clock.day; d.dayFraction = clock.dayFraction; }
        d.chapels = LuminarStory.Chapels;
        d.flags = new List<string>(LuminarStory.Flags);
        d.items = LuminarGear.Capture();
        d.quests = new List<LuminarStory.QuestState>(LuminarStory.Quests);
        d.journal = new List<LuminarJournal.Entry>(LuminarJournal.Entries);
        return d;
    }

    void Apply(SaveData d, LuminarKnight knight, bool position)
    {
        if (d == null) return;
        LuminarStory.Reset();
        LuminarStory.Chapels = d.chapels;
        foreach (var f in d.flags) LuminarStory.Flags.Add(f);
        LuminarGear.Restore(d.items);
        LuminarStory.Quests.AddRange(d.quests);
        if (LuminarStory.Quests.Count == 0) LuminarStory.Begin(FirstQuest);
        LuminarStory.Refresh();   // a save from before the steps learned to skip: catch up
        Applied?.Invoke();        // dungeon doors, chests and cleared rooms catch up with the save
        LuminarJournal.Restore(d.journal);
        var clock = LuminarVillageClock.Main;
        if (clock != null) { clock.day = d.day; clock.dayFraction = d.dayFraction; }
        if (knight == null) return;
        LuminarProgress.SetLevel(knight, d.level);
        knight.xp = d.xp; knight.gold = d.gold; knight.potions = d.potions;
        if (d.hp > 0 && knight.Health != null) knight.Health.SetHP(d.hp);
        if (position && d.pos != null && d.pos.Length == 3 && d.scene == Here && !(SceneManager.GetActiveScene().name == QuickWorld && Vector3.Distance(Flat(knight.transform.position), Flat(new Vector3(d.pos[0], 0, d.pos[2]))) > 420f))   // (testing one village: a save made far off leaves him where he starts)
            Place(knight, OnLand(new Vector3(d.pos[0], d.pos[1] + 0.2f, d.pos[2])), d.yaw);
    }

    // the land may have been reshaped since the save: no knight wakes under a hill or up in the air. A place with a floor
    // close under it (a house, a bridge, a cave) is left alone.
    static Vector3 OnLand(Vector3 at)
    {
        var land = Terrain.activeTerrain; if (land == null) return at;
        Physics.SyncTransforms();
        if (Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, 3.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return at;
        float y = land.SampleHeight(at) + land.transform.position.y;
        foreach (var w in UnityEngine.Object.FindObjectsByType<LuminarWaterBody>(FindObjectsSortMode.None)) if (w.kind == LuminarWaterBody.Kind.Sea && y < w.level) return at;   // swimming, or in his boat
        at.y = y + 0.3f; return at;
    }

    public static void Place(LuminarKnight knight, Vector3 at, float yaw)
    {
        var cc = knight.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        knight.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        if (cc != null) cc.enabled = true;
        if (knight.orbit != null) knight.orbit.Face(yaw);   // looking the way he does
    }

    void Notify(string text) { toast = text; toastUntil = Time.time + 2.5f; }

    void OnGUI()
    {
        if (Time.time < toastUntil) GUI.Note(0.18f, toast);
    }
}
