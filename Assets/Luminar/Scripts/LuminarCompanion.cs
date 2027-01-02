using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using GUI = LuminarUi;   // (words that can be read, and menus a gamepad can use)

// The companion (the browser's pets.js, petfight.js and riding.js; KLK's PETS, PET_TREE and PET_CMD in
// Resources/Story/pets.json from Tools/story/export_pets.py). "A faithful creature will walk with you. As it grows, it will
// carry you across the land. Choose well." A new knight, stepping out of Tobias the miller's door in Hearthvale, is met by
// a hooded stranger who offers him his pick and vanishes (LuminarCompanionMeet; the other lines come later, from Eldan).
// A knight already on the road without one (an older save) gets the same choice wherever he is:
//  - Faithful (offence): Cub → Young Lion → Lion. It darts in and strikes beside you; command Pounce (a great leap that
//    staggers). The Lion carries you at a gallop, faster than any horse.
//  - Grace (support): Dove → Falcon → Great Dove. It mends you as you fight; command Mend (a quarter of your health).
//    The Great Dove flies: over trees, water and cliffs.
//  - Steadfast (defence): Turtle → Tortoise → Sea Dragon. It takes one blow in eight for you ("Shell!"); command Shell Wall
//    (four seconds in which blows land at 30%). The Sea Dragon swims: across lakes, rivers and the sea.
// It grows with you, at levels 6 and 12 (the browser's PET_EVOLVE_LV), and each form lends its bonuses to the knight. Its
// own skill tree (eight skills; the Skills page) takes the same skill points as the knight's three ways.
//  G (or d-pad down): the command, in a fight. H (or d-pad up): ride the final form, in the open world;
//  Z or Ctrl to get down (a flyer comes down first; not in deep water). Riding the Great Dove: Space climbs, Shift dives.
// Saved as flags: pet:<line> (at your side), pet:own:<line> (in Eldan's glade), petgrown:<line> (his gifts, fully grown),
// petform:<line>:<n> (the form it last grew to). The Unicorn (given when the usurper falls) waits for
// the after-game.
public sealed class LuminarCompanion : MonoBehaviour
{
    [Serializable] public class Form { public string name, ability, abilityName, abilityDesc; public LuminarSkills.Bonus bonus; }
    [Serializable] public class Cmd { public string name; public float cd; }
    [Serializable] public class Line { public string key, name, focus, desc; public bool starter; public Form[] forms; public Cmd cmd; public LuminarSkills.Branch tree; }
    [Serializable] class Data { public int[] evolve; public Line[] lines; }

    static Data data;
    static Data D { get { if (data == null) { var t = Resources.Load<TextAsset>("Story/pets"); data = t != null ? JsonUtility.FromJson<Data>(t.text) : new Data { evolve = new[] { 0, 6, 12 }, lines = new Line[0] }; } return data; } }
    public static Line[] Lines => D.lines;

    public static string Key { get { foreach (var l in Lines) if (LuminarStory.Flags.Contains("pet:" + l.key)) return l.key; return null; } }
    // every companion that's yours: the one at your side, and those Eldan keeps for you in his glade (pet:own:<line>)
    public static List<Line> Owned { get { var o = new List<Line>(); foreach (var l in Lines) if (LuminarStory.Flags.Contains("pet:" + l.key) || LuminarStory.Flags.Contains("pet:own:" + l.key)) o.Add(l); return o; } }
    static bool Grown(string key) => LuminarStory.Flags.Contains("petgrown:" + key);   // came fully grown (Eldan's gift)
    public static Line Current { get { string k = Key; if (k == null) return null; foreach (var l in Lines) if (l.key == k) return l; return null; } }
    public static int FormFor(int level) { int f = 0; for (int i = 0; i < D.evolve.Length; i++) if (level >= D.evolve[i]) f = i; return f; }
    public static int FormNow => Key != null && Grown(Key) ? D.evolve.Length - 1 : FormFor(LuminarKnight.Main != null ? LuminarKnight.Main.level : 1);
    public static Form CurrentForm { get { var l = Current; if (l == null || l.forms == null || l.forms.Length == 0) return null; return l.forms[Mathf.Min(FormNow, l.forms.Length - 1)]; } }
    public static int NextAt { get { int f = FormNow; return f + 1 < D.evolve.Length ? D.evolve[f + 1] : 0; } }
    public static float FormSum(Func<LuminarSkills.Bonus, float> f) { var fm = CurrentForm; return fm != null && fm.bonus != null ? f(fm.bonus) : 0f; }
    static float Perk(Func<LuminarSkills.Bonus, float> f) => LuminarSkills.Sum(f);

    public static LuminarCompanion Main { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Main != null) return;
        var go = new GameObject("Luminar Companion"); DontDestroyOnLoad(go);
        Main = go.AddComponent<LuminarCompanion>();
    }

    LuminarKnight knight; LuminarSteed steed; LuminarCompanionBody bodyNow; string builtKey; int builtForm = -1; bool builtBarded;
    float sceneSince, cd, wall, tick, dart, nextGrow; bool choosing, putOff; float stickAt; int openedAt; int pick; bool said;
    bool aboard; Vector3 dartTo; CursorLockMode cursorBefore;

    public Transform Body => steed != null ? steed.transform : null;   // the companion itself, where it stands

    void OnEnable() => SceneManager.sceneLoaded += Loaded;
    void OnDisable() => SceneManager.sceneLoaded -= Loaded;
    void Loaded(Scene s, LoadSceneMode m) { sceneSince = Time.time; builtKey = null; wall = 0f; }

    // ---------- the body: a fresh one in each scene, behind the knight ----------
    void Rebuild()
    {
        if (steed != null) Destroy(steed.gameObject);
        steed = null; bodyNow = null;
        var line = Current; if (line == null || knight == null) return;
        int form = FormNow;
        var go = new GameObject($"Companion ({line.forms[form].name})");
        Vector3 at = knight.transform.position - knight.transform.forward * 1.6f;
        go.transform.SetPositionAndRotation(at, knight.transform.rotation);
        float s = LuminarCompanionBody.Scale(line.key, form);
        var cc = go.AddComponent<CharacterController>();
        bool big = form == 2 || line.key == "unicorn";
        cc.height = big ? 1.6f : Mathf.Max(0.5f, 1.1f * s); cc.radius = big ? 0.5f : Mathf.Clamp(0.45f * s, 0.18f, 0.4f);
        cc.center = new Vector3(0, cc.height / 2f, 0); cc.stepOffset = Mathf.Min(0.45f, cc.height * 0.4f); cc.slopeLimit = 55f;
        steed = go.AddComponent<LuminarSteed>();
        steed.steedName = $"your {line.forms[form].name}";
        steed.ignore = knight.transform;
        string ab = line.forms[form].ability;
        steed.gait = ab == "fly" || (line.key == "grace" && form < 2) ? LuminarSteed.Gait.Fly : ab == "swim" ? LuminarSteed.Gait.Swim : LuminarSteed.Gait.Land;
        steed.hover = line.key == "grace" && form < 2 ? 1.8f : 0f;
        // ridden: the Lion runs faster than any horse; the Great Dove and the Unicorn fly; the Sea Dragon swims (slower ashore)
        if (ab == "ride") { steed.walk = 3.6f; steed.trot = 8f; steed.gallop = 16f; }
        else if (ab == "fly") { steed.walk = 3.2f; steed.trot = 8f; steed.gallop = 15f; }
        else if (ab == "swim") { steed.walk = 2.6f; steed.trot = 5.5f; steed.gallop = 10f; }
        else { steed.walk = 2.6f; steed.trot = 6f; steed.gallop = 10f; }   // a follower keeps up
        steed.jumpHeight = 1.0f;
        bodyNow = go.AddComponent<LuminarCompanionBody>();
        bodyNow.Build(line.key, form);
        steed.saddle = bodyNow.saddle;
        var kc = knight.GetComponent<CharacterController>(); if (kc != null) Physics.IgnoreCollision(cc, kc, true);
        builtKey = line.key; builtForm = form; builtBarded = LuminarCompanionBody.Barded(form);
    }

    void Update()
    {
        knight = LuminarKnight.Main;
        if (knight == null) return;
        float dt = Time.deltaTime;
        if (cd > 0f) cd -= dt; if (wall > 0f) wall -= dt; if (dart > 0f) dart -= dt;
        if (choosing) { ChoiceKeys(); return; }
        var line = Current;
        if (line == null)
        {
            // a new knight meets the stranger outside Tobias's door (LuminarCompanionMeet); a knight already on the road (an
            // older save) is caught up with wherever he is
            bool onTheRoad = !LuminarStory.Flags.Contains("start:mill") && (knight.level > 1 || LuminarStory.Chapels > 0);
            // only out in the realm itself: never in a test scene, a chapel, on the lists or on the waves
            if (onTheRoad && !putOff && LuminarGame.Here == LuminarGame.World && !choosing && Time.time - sceneSince > 2.5f && Ready()) OfferChoice(null);
            return;
        }
        if (Time.time >= nextGrow) { nextGrow = Time.time + 1f; Grow(line); }
        if (steed == null || builtKey != line.key || builtForm != FormNow || builtBarded != LuminarCompanionBody.Barded(FormNow)) { if (!(steed != null && steed.Rider != null)) Rebuild(); }
        if (steed == null) return;

        // aboard the ship each has a place of its own (LuminarShip); when he steps off, it's at his heels again
        if (LuminarShip.Aboard != null && steed.Rider == null) { aboard = true; LuminarShip.Aboard.Mate(steed, line.key); return; } if (aboard) { aboard = false; builtKey = null; return; }
        // at your heels (a bird at your shoulder); if you've gone through a door, a fall or too far, it finds you again
        if (steed.Rider == null)
        {
            Vector3 heel = knight.transform.position - knight.transform.forward * (1.3f + LuminarCompanionBody.Scale(line.key, FormNow)) + knight.transform.right * 0.7f;
            steed.hasLead = true; steed.lead = dart > 0f ? dartTo : heel;
            float far = (steed.transform.position - knight.transform.position).magnitude;
            if (far > 28f || Mathf.Abs(steed.transform.position.y - knight.transform.position.y) > 8f) Warp(heel);
        }
        else steed.hasLead = false;

        var kb = Keyboard.current; var pad = Gamepad.current;
        bool locked = knight.interactions != null && knight.interactions.ControlsLocked;
        if (!locked && ((kb != null && kb.gKey.wasPressedThisFrame) || (pad != null && pad.dpad.down.wasPressedThisFrame))) Command();
        if (!locked && ((kb != null && kb.hKey.wasPressedThisFrame) || (pad != null && pad.dpad.up.wasPressedThisFrame))) Ride();
        Fight(dt);
    }

    bool Ready() => knight.Health != null && knight.Health.Alive && !LuminarMenu.IsOpen && !LuminarShop.IsOpen && !LuminarInnGames.IsOpen
                    && (knight.interactions == null || !knight.interactions.ControlsLocked);

    void Warp(Vector3 at)
    {
        var cc = steed.GetComponent<CharacterController>(); cc.enabled = false;
        steed.transform.position = at + Vector3.up * 0.3f; cc.enabled = true;
    }

    void Grow(Line line)
    {
        int f = FormNow, was = -1;
        for (int i = 0; i < 3; i++) if (LuminarStory.Flags.Contains(FormFlag(line.key, i)) || (i > 0 && LuminarStory.Flags.Contains("petform:" + i) && !Grown(line.key))) was = i;
        if (was < 0) { LuminarStory.SetFlag(FormFlag(line.key, f)); return; }
        if (f <= was) return;
        LuminarStory.SetFlag(FormFlag(line.key, f));
        var fm = line.forms[f];
        LuminarJournal.Toast($"Your companion has grown: the {fm.name}!" + (string.IsNullOrEmpty(fm.ability) ? "" : $"  {fm.abilityName}: press H to mount."));
        LuminarJournal.Write($"pet:grow:{line.key}:{f}", "Luminar", $"My companion has grown into the {fm.name}." + (string.IsNullOrEmpty(fm.abilityDesc) ? "" : " " + fm.abilityDesc));
        LuminarProgress.Recalc(knight);
    }

    // ---------- riding the final form ----------
    void Ride()
    {
        var fm = CurrentForm; if (fm == null || steed == null) return;
        if (knight.Move == LuminarKnight.Moves.Ride)
        {
            if (knight.Steed == steed) knight.Dismount();
            return;
        }
        if (string.IsNullOrEmpty(fm.ability)) { LuminarJournal.Toast($"Your {fm.name} must reach its final form to carry you (level {D.evolve[D.evolve.Length - 1]})."); return; }
        if (Terrain.activeTerrain == null) { LuminarJournal.Toast("You can only ride in the open world."); return; }
        if (knight.Move != LuminarKnight.Moves.Free) return;
        // it comes to you, and you swing up
        var cc = steed.GetComponent<CharacterController>(); cc.enabled = false;
        steed.transform.SetPositionAndRotation(knight.transform.position, Quaternion.Euler(0, knight.transform.eulerAngles.y, 0)); cc.enabled = true;
        steed.hasLead = false;
        knight.MountSteed(steed);
    }

    // ---------- in a fight ----------
    LuminarChapelEncounter Boss => knight.chapel != null && knight.chapel.CanTarget ? knight.chapel : null;
    static bool Fair(LuminarClaw c) => c != null && c.spar == null && c.isActiveAndEnabled && c.Health != null && c.Health.Alive;
    LuminarClaw NearestClaw(float r)
    {
        LuminarClaw best = null; float bd = r;
        foreach (var c in LuminarClaw.Live) { if (!Fair(c)) continue; float d = Vector3.Distance(c.transform.position, knight.transform.position); if (d < bd) { bd = d; best = c; } }
        return best;
    }
    bool BossNear(float r) => Boss != null && Vector3.Distance(Boss.Guardian.position, knight.transform.position) < r + 1.5f;
    public bool InFight => knight != null && (NearestClaw(14f) != null || BossNear(16f));
    float Power => (3f + knight.level * 0.9f + FormNow * 3f) * (1f + Perk(b => b.petDmg));
    float CdOf => Current == null || Current.cmd == null ? 0f : Mathf.Max(6f, Mathf.Round(Current.cmd.cd * (1f - Mathf.Min(0.5f, Perk(b => b.cmdCd)))));

    void Fight(float dt)
    {
        var line = Current; if (line == null || !knight.Health.Alive || steed.Rider != null) return;
        if (!InFight) { tick = 0f; return; }
        tick += dt;
        float every = line.key == "faithful" ? 140f / 60f : line.key == "unicorn" ? 170f / 60f : 200f / 60f;
        if (tick < every) return;
        tick = 0f;
        float reach = line.key == "faithful" || line.key == "unicorn" ? 5.5f : 7f;
        var c = NearestClaw(reach); bool boss = c == null && BossNear(reach);
        if (c == null && !boss) return;
        if (line.key == "faithful") Strike(c, 1f, false);
        else if (line.key == "unicorn") { Strike(c, 0.8f, false); Heal(0.01f * (1f + Perk(b => b.petHeal)), ""); }
        else if (line.key == "grace") Heal(0.02f * (1f + Perk(b => b.petHeal)), "");
        else if ((c != null ? Vector3.Distance(c.transform.position, knight.transform.position) : 99f) < 3f || boss) Strike(c, 0.4f, false);
    }

    // a strike at a demon (or, with none, the guardian): it darts in to make it
    void Strike(LuminarClaw c, float mult, bool stagger)
    {
        int dmg = Mathf.Max(1, Mathf.RoundToInt(Power * mult));
        if (c != null)
        {
            dartTo = c.transform.position - (c.transform.position - knight.transform.position).normalized * 0.8f; dart = 0.55f;
            LuminarFx.Pop(c.gameObject, c.Would(dmg).ToString(), LuminarFx.Damage, false);
            c.ReceiveSword(dmg);
            if (stagger && c.Health.Alive) c.Stagger();
            return;
        }
        var b = Boss; if (b == null) return;
        dartTo = b.Guardian.position - (b.Guardian.position - knight.transform.position).normalized * 1.6f; dart = 0.55f;
        dmg = Mathf.Min(dmg, Mathf.CeilToInt(b.guardianHealth.maxHP * 0.02f * Mathf.Max(1f, mult)));
        int got = b.PetStrike(dmg, stagger ? (Perk(x => x.gbreak) > 0 ? 2.8f : 1.2f) : 0f);
        if (got > 0) LuminarFx.Pop(b.Guardian.gameObject, got.ToString(), LuminarFx.Damage, false);
    }

    void Heal(float frac, string label)
    {
        var h = knight.Health; if (h.HP >= h.maxHP) return;
        int amount = Mathf.Max(1, Mathf.RoundToInt(h.maxHP * frac * (1f + Mathf.Min(1.5f, Perk(b => b.healMult)) * 0.3f)));
        int got = h.Heal(amount);
        if (got > 0) LuminarFx.Pop(knight.gameObject, label + "+" + got, LuminarFx.Heal, false);
    }

    void Command()
    {
        var line = Current; if (line == null || line.cmd == null || steed == null || steed.Rider != null) return;
        if (cd > 0f) { LuminarJournal.Toast($"{line.cmd.name}: ready in {Mathf.CeilToInt(cd)} s."); return; }
        if (!InFight) { LuminarJournal.Toast($"{line.cmd.name} is for a fight: no foe near."); return; }
        var c = NearestClaw(9f); bool boss = c == null && BossNear(9f);
        if (line.key == "faithful" && c == null && !boss) { LuminarJournal.Toast("No foe near enough to pounce on."); return; }
        cd = CdOf;
        LuminarFx.Pop(knight.gameObject, line.cmd.name + "!", LuminarFx.Gold, false);
        if (line.key == "faithful")
        {
            Strike(c, 3f, true);
            if (Perk(b => b.roar) > 0 && c != null)
                foreach (var e in LuminarClaw.Live) if (Fair(e) && e != c && Vector3.Distance(e.transform.position, c.transform.position) < 3.6f) e.Stagger();
        }
        else if (line.key == "grace")
        {
            Heal(0.25f + Perk(b => b.cmdPow), "Mend ");
            if (Perk(b => b.dive) > 0 && (c != null || boss)) Strike(c, 1f, true);
            if (Perk(b => b.cleanse) > 0) knight.Shelter(2f);
        }
        else if (line.key == "steadfast")
        {
            wall = 4f + Perk(b => b.wallT);
            if (Perk(b => b.wallHeal) > 0) Heal(Perk(b => b.wallHeal), "Shell ");
        }
        else
        {
            Heal(0.15f + Perk(b => b.cmdPow), "Radiance ");
            foreach (var e in LuminarClaw.Live) if (Fair(e) && Vector3.Distance(e.transform.position, knight.transform.position) < 4.2f) { Strike(e, 1.5f, true); }
            if (BossNear(4.2f)) Strike(null, 1.5f, true);
        }
        if (!said) { said = true; LuminarJournal.Toast($"{line.cmd.name}! Ready again in {CdOf:0} s. Your companion's tree (I, Skills) makes it stronger."); }
    }

    // a blow on its way to the knight: the turtle's shell takes one now and then, and under the Shell Wall it lands light
    public static int Soak(int damage, bool unblockable, out string word)
    {
        word = null; var m = Main; var line = Current;
        if (m == null || line == null || damage <= 0 || (m.steed != null && m.steed.Rider != null)) return damage;
        if (m.wall > 0f)
        {
            word = "Shell Wall";
            if (unblockable && Perk(b => b.wallShots) > 0) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(damage * (0.3f - Perk(b => b.wallK))));
        }
        if (line.key == "steadfast" && UnityEngine.Random.value < 0.12f + Perk(b => b.petGuard)) { word = "Shell!"; return 0; }
        return damage;
    }

    static string FormFlag(string key, int f) => $"petform:{key}:{f}";   // the form each line last grew to (for the toast)

    // ---------- Eldan's gifts, and changing who walks with you ----------
    // one of the starter lines you don't have, fully grown, to wait in his glade
    public static void Gift(LuminarInteractor actor)
    {
        Line give = null;
        foreach (var l in Lines) if (l.starter && !Owned.Contains(l)) { give = l; break; }
        if (give == null) return;
        LuminarStory.SetFlag("pet:own:" + give.key); LuminarStory.SetFlag("petgrown:" + give.key); LuminarStory.SetFlag(FormFlag(give.key, give.forms.Length - 1));
        var f = give.forms[give.forms.Length - 1];
        LuminarJournal.Toast($"Eldan's gift: the {f.name}, fully grown! It waits in his glade.");
        LuminarJournal.Write("pet:gift:" + give.key, "Forest of Disillusionment", $"Eldan gave me a companion of the {give.name} line, fully grown: the {f.name}. It waits with him in the glade until I want it at my side.");
    }

    public static void OfferSwap(LuminarInteractor actor, string who, string first)
    {
        var owned = Owned; var cur = Current;
        var opts = new List<string>(); var pick = new List<Line>();
        foreach (var l in owned) { if (l == cur) continue; var fm = l.forms[Grown(l.key) ? l.forms.Length - 1 : FormFor(LuminarKnight.Main.level)]; opts.Add($"Take the {fm.name}"); pick.Add(l); if (opts.Count == 3) break; }
        opts.Add(cur != null ? $"Keep the {cur.forms[FormNow].name}" : "Not now");
        void Ask() => actor.Ask("Which companion walks with you?", opts.ToArray(), i =>
        {
            if (i < 0 || i >= pick.Count) return;
            var l = pick[i];
            if (cur != null) { LuminarStory.ClearFlag("pet:" + cur.key); LuminarStory.SetFlag("pet:own:" + cur.key); }
            LuminarStory.ClearFlag("pet:own:" + l.key); LuminarStory.SetFlag("pet:" + l.key);
            var fm = l.forms[FormNow];
            LuminarJournal.Toast($"The {fm.name} walks with you now." + (cur != null ? $" The {cur.forms[Grown(cur.key) ? cur.forms.Length - 1 : FormFor(LuminarKnight.Main.level)].name} stays with Eldan." : ""));
            if (LuminarKnight.Main != null) LuminarProgress.Recalc(LuminarKnight.Main);
            if (LuminarGame.Current != null) LuminarGame.Current.Save();
        });
        if (!string.IsNullOrEmpty(first)) actor.Say(who, new[] { first }, Ask);
        else actor.Say(who, new[] { "The glade keeps your companions well. Who would you have at your side?" }, Ask);
    }

    // ---------- choosing ----------
    Action chosen;
    public bool Choosing => choosing;
    public void OfferChoice(Action then)
    {
        if (choosing || Current != null) { then?.Invoke(); return; }
        knight = LuminarKnight.Main; if (knight == null) return;
        chosen = then;
        choosing = true; pick = 0; openedAt = Time.frameCount;
        if (knight.interactions != null) knight.interactions.ExternalLock = true;
        cursorBefore = Cursor.lockState; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }
    // the window by keys or pad as well as the mouse: 1 to 3 or up and down, Enter to begin, Escape for "not now"
    void ChoiceKeys()
    {
        if (Time.frameCount <= openedAt + 1) return;
        if (knight.Health == null || !knight.Health.Alive) { NotNow(); return; }
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;   // the mouse stays free while it's up
        var st = Array.FindAll(Lines, l => l.starter); if (st.Length == 0) { NotNow(); return; }
        var kb = Keyboard.current; var pad = Gamepad.current; int step = 0; bool go = false, no = false;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame) pick = 0;
            if (kb.digit2Key.wasPressedThisFrame && st.Length > 1) pick = 1;
            if (kb.digit3Key.wasPressedThisFrame && st.Length > 2) pick = 2;
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) step = 1;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) step = -1;
            go = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame; no = kb.escapeKey.wasPressedThisFrame;
        }
        if (pad != null)
        {
            if (pad.dpad.down.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame) step = 1;
            if (pad.dpad.up.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame) step = -1;
            Vector2 s = pad.leftStick.ReadValue(); float lean = Mathf.Abs(s.y) >= Mathf.Abs(s.x) ? -s.y : s.x;   // a push of the stick is one step; held, it goes on
            if (Mathf.Abs(lean) < 0.35f) stickAt = 0f; else if (Mathf.Abs(lean) > 0.55f && Time.unscaledTime >= stickAt) { step = lean > 0f ? 1 : -1; stickAt = Time.unscaledTime + (stickAt == 0f ? 0.42f : 0.22f); }
            go |= pad.buttonSouth.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame; no |= pad.buttonEast.wasPressedThisFrame;
        }
        pick = (pick + step + st.Length) % st.Length;
        if (go) Choose(st[pick]); else if (no) NotNow();
    }

    // put off: the stranger takes them back round the corner and tries again when the knight next leaves the mill
    void NotNow()
    {
        choosing = false; putOff = true; chosen = null;
        if (knight != null && knight.interactions != null) knight.interactions.ExternalLock = false;
        Cursor.lockState = cursorBefore == CursorLockMode.Locked ? CursorLockMode.Locked : CursorLockMode.None;
        if (LuminarCompanionMeet.Here != null) LuminarCompanionMeet.Here.PutOff();
    }

    void Choose(Line l)
    {
        choosing = false;
        if (knight.interactions != null) knight.interactions.ExternalLock = false;
        Cursor.lockState = cursorBefore == CursorLockMode.Locked ? CursorLockMode.Locked : CursorLockMode.None;
        LuminarStory.SetFlag("pet:" + l.key);
        int f = FormNow; LuminarStory.SetFlag(FormFlag(l.key, f));
        var fm = l.forms[f];
        if (chosen == null) LuminarJournal.Write("pet:chosen", "Luminar", $"A {fm.name} has taken up with me on the road, and won't be shooed off. {l.desc}");
        LuminarJournal.Toast($"Your {fm.name} walks with you.  G: {l.cmd.name} in a fight.  It grows at levels 6 and 12.");
        LuminarProgress.Recalc(knight);
        if (LuminarGame.Current != null) LuminarGame.Current.Save();
        var then = chosen; chosen = null; then?.Invoke();
    }

    static Texture2D white; GUIStyle titleS, label, small, head, button;
    static void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }
    void Styles()
    {
        if (titleS != null) return;
        if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
        titleS = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold }; titleS.normal.textColor = new Color(0.86f, 0.68f, 0.30f);
        head = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold }; head.normal.textColor = new Color(0.86f, 0.68f, 0.30f);
        label = new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true, richText = true }; label.normal.textColor = new Color(0.93f, 0.89f, 0.80f);
        small = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, richText = true }; small.normal.textColor = new Color(0.62f, 0.58f, 0.50f);
        button = new GUIStyle(GUI.skin.button) { fontSize = 20, wordWrap = true };
    }

    void OnGUI()
    {
        if (knight == null) return;
        Styles();
        var keep = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));
        if (choosing) DrawChoice();
        else if (Current != null && Current.cmd != null && InFight && steed != null && steed.Rider == null && !LuminarMenu.IsOpen)
        {
            Rect r = new Rect(1920 - 330, 1080 - 340, 300, 56);
            Fill(r, new Color(0.08f, 0.07f, 0.06f, 0.8f));
            GUI.Label(new Rect(r.x + 14, r.y + 12, r.width - 20, 34), cd > 0f ? $"{(GUI.UsingPad ? "D-pad down" : "G")}  {Current.cmd.name}: {Mathf.CeilToInt(cd)} s" : $"{(GUI.UsingPad ? "D-pad down" : "G")}  {Current.cmd.name}: ready", label);
            if (wall > 0f) GUI.Label(new Rect(r.x + 14, r.y - 34, r.width, 30), $"Shell Wall {wall:0.0} s", small);
        }
        GUI.matrix = keep;
    }

    void DrawChoice()
    {
        using var quiet = GUI.Quiet();   // (its own way with the pad: Update)
        Fill(new Rect(0, 0, 1920, 1080), new Color(0, 0, 0, 0.55f));
        Rect p = new Rect(260, 110, 1400, 860);
        Fill(p, new Color(0.08f, 0.07f, 0.06f, 0.97f)); Fill(new Rect(p.x, p.y, p.width, 4), new Color(0.86f, 0.68f, 0.30f));
        GUI.Label(new Rect(p.x + 30, p.y + 18, 900, 50), "Choose your companion", titleS);
        GUI.Label(new Rect(p.x + 30, p.y + 76, p.width - 60, 60), chosen != null ? "“The road can be a lonely one. Take your pick: as it grows, it will carry you across the land. Choose well.”" : "A faithful creature will walk with you. As it grows, it will carry you across the land. Choose well.", label);
        var starters = Array.FindAll(Lines, l => l.starter);
        for (int i = 0; i < starters.Length; i++)
        {
            var l = starters[i]; var f3 = l.forms[l.forms.Length - 1];
            Rect r = new Rect(p.x + 30, p.y + 150 + i * 190, p.width - 60, 172);
            Fill(r, i == pick ? new Color(0.24f, 0.21f, 0.16f) : new Color(0.16f, 0.14f, 0.12f));
            if (i == pick) Fill(new Rect(r.x, r.y, 6, r.height), new Color(0.86f, 0.68f, 0.30f));
            GUI.Label(new Rect(r.x + 24, r.y + 10, 1000, 36), $"{l.name}   <size=19><color=#CFC7B2>{l.focus}</color></size>", head);
            GUI.Label(new Rect(r.x + 24, r.y + 48, 1000, 30), string.Join("  →  ", Array.ConvertAll(l.forms, f => f.name)), label);
            GUI.Label(new Rect(r.x + 24, r.y + 82, r.width - 300, 80), $"{l.desc} Command: {l.cmd.name}. Final form: the {f3.name}, which {(f3.ability == "ride" ? "carries you at a gallop" : f3.ability == "fly" ? "flies over trees, water and cliffs" : "swims across water")}.", small);
            if (GUI.Button(new Rect(r.xMax - 250, r.y + 58, 220, 56), i == pick ? "Chosen ✓" : "Choose", button)) pick = i;
        }
        GUI.Label(new Rect(p.x + 30, p.yMax - 62, 800, 34), GUI.UsingPad ? "Stick or d-pad to look at each  ·  A to begin  ·  B: not now" : "1, 2, 3 to look at each  ·  Enter to begin  ·  Esc: not now", small);
        if (GUI.Button(new Rect(p.xMax - 560, p.yMax - 76, 180, 56), "Not now", button)) { NotNow(); return; }
        if (starters.Length > 0 && GUI.Button(new Rect(p.xMax - 360, p.yMax - 76, 330, 56), $"Begin with the {starters[pick].forms[FormNow].name}", button)) Choose(starters[pick]);
    }
}
