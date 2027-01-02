using System.Collections.Generic;
using UnityEngine;
using GUI = LuminarUi;

// The brothers' copying room, off the great hall of Hearthvale's crypts (LuminarSceneBuilder.Copying.cs). Five leaves of one verse, scattered through the wing: on a desk, at the end of the loft,
// at the bottom of a vat of ink, with the true copy in the correctors' cell, and in the bindery. Put in their order they bring the words back on the wall, and then the thing that blotted them
// comes up out of the floor for them again. It can only be struck where a lamp is burning, so it goes about to snuff them, and every lamp it snuffs is a line of the verse gone. Beaten, it gives up
// what it took from beside the great doors: the last stone, OF GOD.
public sealed class LuminarCopying : MonoBehaviour
{
    public string dungeon = "cata0"; public GameObject[] leaves, blots; public LuminarPageLamp[] lamps; public LuminarClaw shade; public LuminarClaw[] spills, woken; public GameObject inkLid, stone, stoneSet, stoneGap; public LuminarArena bindery; public Transform wall; public Light wallLight; public Renderer pool;
    public static readonly string[] Words = { "The grass withereth,", "the flower fadeth:", "but the word", "of our God", "shall stand for ever." };
    static readonly string[] Found = { "On the nearest desk, under a dead man's pen", "At the far end of the loft", "From the bottom of the great vat", "With the one true copy", "From the binder's press" };
    const float Glow = 4.3f;   // how far a lamp's light reaches along the floor

    bool Has(string s) => LuminarDungeon.Has(dungeon, s); void Set(string s) => LuminarDungeon.Set(dungeon, s);
    int Leaves { get { int n = 0; for (int i = 0; i < 5; i++) if (Has("leaf:" + i)) n++; return n; } }
    bool fighting, born, warned; float t, nextErrand, badUntil, darkSaid = -9f, standing; int hits, stage; LuminarPageLamp going, kindling; readonly bool[] gone = new bool[5]; float[] blotAt; Vector3 home; int full; Light edge; LuminarInteractor reader;

    void Awake() { if (shade != null) home = shade.transform.position; blotAt = new float[5]; }
    void OnEnable() { LuminarGame.Applied += Refresh; Refresh(); }
    void OnDisable() => LuminarGame.Applied -= Refresh;
    void Refresh()
    {
        bool done = Has("clear:blot"), set = Has("leaves"); fighting = false; if (shade != null) shade.gameObject.SetActive(false); foreach (var s in spills) if (s != null) s.gameObject.SetActive(false); foreach (var s in woken) if (s != null) s.gameObject.SetActive(false);
        for (int i = 0; i < 5; i++) { gone[i] = !set; if (blots[i] != null) { blots[i].SetActive(!set); blots[i].transform.localScale = Vector3.one; } } foreach (var l in lamps) if (l != null) l.Lit = true;
        Show(); if (wallLight != null) wallLight.enabled = set; if (pool != null) pool.enabled = false;
    }
    // which of the leaves and stones can be seen
    void Show()
    {
        for (int i = 0; i < 5; i++) if (leaves[i] != null) leaves[i].SetActive(!Has("leaf:" + i) && (i != 2 || Has("ink")) && (i != 3 || Has("copies")) && (i != 4 || bindery == null || bindery.On));
        if (inkLid != null) inkLid.SetActive(!Has("ink")); if (stone != null) stone.SetActive(Has("clear:blot") && !Has("stone")); if (stoneSet != null) stoneSet.SetActive(Has("doorstone") || Has("door:great")); if (stoneGap != null) stoneGap.SetActive(!Has("doorstone") && !Has("door:great"));
    }

    public void Mended() => Show();

    // ---------- the things in it ----------
    public void Use(string what, int n, LuminarInteractor actor)
    {
        switch (what)
        {
            case "leaf": Take(n, actor); break;
            case "stand": Stand(actor); break;
            case "tap": Tap(n, actor); break;
            case "copy": Copy(n, actor); break;
            case "stone": Set("stone"); Show(); LuminarSounds.Play("levelUp", 0.6f); LuminarJournal.Toast("A stone from beside the great doors: OF GOD."); LuminarJournal.Write(dungeon + ":stone", "The brothers' copying room", "The shade had the last stone from the wall by the great doors: OF GOD. That was the end of the sentence, and the end was what it couldn't abide.");
                actor.Say("The stone", new[] { "It's heavier than it looks. Two words, cut deep: OF GOD.", "By the great doors the sentence breaks off after ALL SCRIPTURE. This is how it ends. You can see why something down here couldn't abide it.", "Under the stone there's a page, folded small, in a hand you've seen before, and older now.", "“Brother Hollis says I ought to open it again. He says a man can know a letter by heart and never write back. I told him, tomorrow. —Aiden”" }); break;
        }
    }
    void Take(int i, LuminarInteractor actor)
    {
        if (Has("leaf:" + i)) return; Set("leaf:" + i); Show(); LuminarSounds.Play("blip", 0.9f); int n = Leaves; LuminarJournal.Toast($"A torn leaf: “{Words[i]}”   ({n} of 5)");
        var say = new List<string> { $"{Found[i]}: a leaf of the brothers' own work, torn down one side. “{Words[i]}”" }; if (i == 1) say.Add("It was never finished. The ink stops, and the same neat hand begins again in the margin: “I have this by heart now. No more need to copy it. —Aiden.” Every page beneath it is blank."); if (n == 5) say.Add("That's the last of them: five leaves. They'll want putting in their order, on the stand before the wall."); else if (n == 1) say.Add("There are four more, by the look of the tear. And a bare stand, before the blotted wall, with room for five."); actor.Say("A torn leaf", say.ToArray());
    }

    // the stand before the wall: the five of them, in their order
    void Stand(LuminarInteractor actor)
    {
        reader = actor; if (Has("clear:blot")) { actor.Say("The wall", new[] { "“The grass withereth, the flower fadeth: but the word of our God shall stand for ever.” (Isaiah 40:8)", "Fifteen years under the ink, and not a letter lost." }); return; } if (fighting) return;
        if (Has("leaves")) { actor.Ask("The words are on the wall again. Read them aloud?", new[] { "Read them aloud", "Not yet" }, p => { if (p == 0) Begin(); }); return; }
        int n = Leaves; if (n < 5) { actor.Say("The stand before the wall", new[] { "A long oak stand, with five places for five leaves, side by side. Behind it the whole wall is black with ink. Somebody, or something, has gone over every line.", n == 0 ? "Five leaves. They'll be lying about the brothers' rooms somewhere." : $"You have {n} of the five. The rest will be somewhere in the brothers' rooms: a loft, a cell, a cellar, a bindery." }); return; }
        Place(actor, new List<int>());
    }
    void Place(LuminarInteractor actor, List<int> put)
    {
        var left = new List<int>(); foreach (int i in new[] { 3, 0, 4, 2, 1 }) if (!put.Contains(i)) left.Add(i); string so = ""; foreach (int i in put) so += Words[i] + " "; string[] nth = { "first", "second", "third", "fourth", "last" };
        actor.Ask((so == "" ? "Five leaves, five places." : "“" + so.Trim() + "…”") + $"\nWhich goes {nth[put.Count]}?", System.Array.ConvertAll(left.ToArray(), i => Words[i]), p =>
        {
            put.Add(left[p]); LuminarSounds.Play("blip", 0.6f); if (put.Count < 5) { Place(actor, put); return; } bool right = true; for (int i = 0; i < 5; i++) if (put[i] != i) right = false;
            if (!right) { actor.Say("The stand before the wall", new[] { "You step back to read it, and it doesn't read. The leaves lift off the stand, one after another, and drift down to the floor.", "Somewhere behind the wall, something wet laughs. Read them over, and try again." }); return; }
            Set("leaves"); Begin();
        });
    }

    // the three taps over the great vat: what goes first, what goes next
    readonly List<int> poured = new List<int>(); static readonly string[] Taps = { "the galls of the oak", "the green vitriol", "the gum of the thorn", "the old wine" };
    void Tap(int i, LuminarInteractor actor)
    {
        if (Has("ink")) { actor.Say("The taps", new[] { "They've nothing more to give. The vat's run clear." }); return; }
        poured.Add(i); LuminarHuntSound.Play("water", 0.6f); int n = poured.Count; if (n < 3) { LuminarJournal.Toast($"You let in {Taps[i]}. " + (n == 1 ? "It lies there, and waits for the next." : "It darkens.")); return; }
        bool right = poured[0] == 0 && poured[1] == 1 && poured[2] == 2; poured.Clear(); if (!right) { LuminarJournal.Toast("It curdles, and stinks, and drains away grey. Not in that order."); LuminarFx.Splinter(actor.transform.position + Vector3.up, 0x3a3a40); return; }
        Set("ink"); Show(); LuminarSounds.Play("levelUp", 0.5f); LuminarJournal.Toast("Black, and bright, and true: good ink. It runs away down the brothers' pipes, and leaves the vat empty but for one thing.");
    }

    // five copies, and one of them true
    static readonly string[] Copies = {
        "“The words of the LORD are pure words: as silver tried in a furnace of earth, purified six times.”",
        "“The words of the LORD are pure words: as gold tried in a furnace of earth, purified seven times.”",
        "“The words of the LORD are poor words: as silver tried in a furnace of earth, purified seven times.”",
        "“The words of the LORD are pure words: as silver tried in a furnace of earth, purified seven times.”",
        "“The words of the lords are pure words: as silver tried in a furnace of earth, purified seven times.”" };
    void Copy(int i, LuminarInteractor actor)
    {
        if (Has("copies")) { actor.Say("The correctors' stand", new[] { Copies[i], i == 3 ? "The true copy. Beside it in the margin, very small: “compared with the stone.”" : "One word wrong. It would be easy to miss, if you thought you knew it." }); return; }
        actor.Say("A copy, in a fair hand", new[] { Copies[i] }, () => actor.Ask("Is this the true copy?", new[] { "This is the one. Take it", "Leave it, and look again" }, p =>
        {
            if (p != 0) return; if (i == 3) { Set("copies"); Show(); LuminarSounds.Play("levelUp", 0.5f); LuminarJournal.Toast("True, to the last letter. Something slips out from behind it."); return; }
            bool rise = false; foreach (var w in woken) if (w != null && !w.gameObject.activeSelf && w.Health == null) { w.gameObject.SetActive(true); rise = true; }
            actor.Say("A copy, in a fair hand", new[] { "You lift it, and the ink on it is wet. It runs down over your fingers, every word of it.", rise ? "Behind you something scrapes on the stone." : "You wipe your hand, and it's a fair copy again, as if nobody had touched it.", "There was a stone by the way in, with the true words cut in it. Don't trust to what you remember. Go and look." });
        }));
    }

    // ---------- the shade ----------
    void Begin()
    {
        fighting = born = false; if (wallLight != null) wallLight.enabled = true; for (int i = 0; i < 5; i++) gone[i] = true; t = 0f; Vector3 w = wall.position, n = wall.forward, side = wall.right; LuminarHuntSound.Play("earth", 0.4f);
        bool film = LuminarWatch.Film(8.6f, (float at, out Vector3 eye, out Vector3 look, out bool cut) =>
        {
            for (int i = 0; i < 5; i++) if (at > 0.6f + i * 0.75f && gone[i]) { gone[i] = false; if (blots[i] != null) blots[i].SetActive(false); LuminarSounds.Play("blip", 0.5f); }
            cut = false; if (at < 5f) { float u = Mathf.SmoothStep(0f, 1f, at / 5f); look = w + Vector3.up * Mathf.Lerp(2.0f, -1.2f, u); eye = w + n * Mathf.Lerp(6.2f, 7.4f, u) + side * 0.8f + Vector3.up * 0.2f; }
            else { if (!born) Born(); float u = Mathf.SmoothStep(0f, 1f, (at - 5f) / 3.4f); eye = home + n * -5.2f + side * 2.4f + Vector3.up * Mathf.Lerp(1.0f, 2.1f, u); eye.x = Mathf.Min(eye.x, w.x - 0.8f); look = home + Vector3.up * Mathf.Lerp(0.3f, 1.5f, u); cut = at < 5.1f; }
        }, () => { for (int i = 0; i < 5; i++) { gone[i] = false; if (blots[i] != null) blots[i].SetActive(false); } if (!born) Born(); fighting = true; nextErrand = Time.time + 7f; LuminarJournal.Toast("It's only ink, in the dark. Strike it where the lamps are burning, and don't let it snuff them.", 6f); }); if (!film) { for (int i = 0; i < 5; i++) { gone[i] = false; if (blots[i] != null) blots[i].SetActive(false); } Born(); fighting = true; nextErrand = Time.time + 7f; }
    }
    void Born()
    {
        born = true; stage = 0; hits = 0; going = null; standing = 0f; foreach (var l in lamps) l.Lit = true; var cc = shade.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false; shade.transform.SetPositionAndRotation(home, Quaternion.LookRotation(-wall.forward)); if (cc != null) cc.enabled = true; shade.gameObject.SetActive(true); full = shade.Health.maxHP; shade.Health.SetHP(full); shade.errand = null; shade.ward = Ward; shade.faded = () => !InLight(shade.transform.position); shade.reached = Snuffed;
        if (edge == null) { edge = new GameObject("Edge of light").AddComponent<Light>(); edge.transform.SetParent(shade.transform, false); edge.transform.localPosition = Vector3.up * 1.5f; edge.type = LightType.Point; edge.range = 3.4f; edge.color = new Color(1f, 0.82f, 0.5f); } if (pool != null) { pool.enabled = true; pool.transform.position = home + Vector3.up * 0.03f; } LuminarHuntSound.Play("roar", 0.8f); LuminarSounds.Play("bossTelegraph");
    }
    static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
    bool InLight(Vector3 p) { foreach (var l in lamps) if (l.Lit && Flat(l.transform.position, p) < Glow) return true; return false; }
    // how much of a blow gets to it
    int Ward(int damage)
    {
        if (!fighting) return 0; if (!InLight(shade.transform.position)) { if (Time.time - darkSaid > 1.5f) { darkSaid = Time.time; LuminarFx.Pop(shade.gameObject, "only ink", LuminarFx.Muted, false); } return 0; }
        if (going != null && ++hits >= 2) { going.threat = false; going = null; shade.errand = null; nextErrand = Time.time + (stage > 0 ? 7f : 9.5f); shade.Stagger(); LuminarFx.Pop(shade.gameObject, "driven off!", LuminarFx.Gold, false); } return damage;
    }
    void Snuffed()   // it has got to the lamp
    {
        if (going == null) return; going.Lit = false; going = null; nextErrand = Time.time + (stage > 0 ? 7f : 9.5f); LuminarHuntSound.Play("water", 0.7f); Blot();
    }
    void Blot() { var free = new List<int>(); for (int i = 0; i < 5; i++) if (!gone[i]) free.Add(i); if (free.Count == 0) return; int n = free[free.Count - 1]; gone[n] = true; blotAt[n] = Time.time; if (blots[n] != null) blots[n].SetActive(true); LuminarJournal.Toast($"The ink runs over “{Words[n]}”"); if (free.Count == 1) Lost(); }
    void Lost()
    {
        fighting = false; Calm(); LuminarHuntSound.Play("roar", 0.6f); LuminarJournal.Toast("The wall is black again, and it has gone back into it. The leaves are still on the stand: read them aloud, and it will have to come out.", 7f);
    }
    void Calm() { if (going != null) going.threat = false; going = null; if (shade != null) { shade.errand = null; shade.gameObject.SetActive(false); } foreach (var s in spills) if (s != null) s.gameObject.SetActive(false); foreach (var l in lamps) { l.Lit = true; } if (pool != null) pool.enabled = false; }

    void Update()
    {
        if (bindery != null && leaves[4] != null && !leaves[4].activeSelf && bindery.On && !Has("leaf:4")) Show();
        for (int i = 0; i < 5; i++) if (blots[i] != null && blots[i].activeSelf && blotAt[i] > 0f) { float u = Mathf.Clamp01((Time.time - blotAt[i]) / 0.9f); blots[i].transform.localScale = new Vector3(1f, 0.15f + 0.85f * u, 0.3f + 0.7f * u); if (u >= 1f) blotAt[i] = 0f; }
        if (!fighting || LuminarWatch.On) return; var k = LuminarKnight.Main; if (k == null) return; float dt = Time.deltaTime;
        if (!shade.Health.Alive) { Won(k); return; }
        if (!k.Health.Alive || Flat(k.transform.position, transform.position) > 17f) { fighting = false; Calm(); for (int i = 0; i < 5; i++) { gone[i] = false; if (blots[i] != null) blots[i].SetActive(false); } return; }
        bool lit = InLight(shade.transform.position); if (edge != null) edge.intensity = Mathf.MoveTowards(edge.intensity, lit ? 2.6f : 0f, dt * 9f); float hp = shade.Health.HP / (float)Mathf.Max(1, full);
        if (stage == 0 && hp < 0.66f) { stage = 1; LuminarJournal.Toast("It spills."); foreach (var s in spills) if (s != null && (s.Health == null || s.Health.Alive)) { s.transform.position = shade.transform.position + new Vector3(Random.Range(-1.5f, 1.5f), 0.1f, Random.Range(-1.5f, 1.5f)); s.gameObject.SetActive(true); } }
        if (stage == 1 && hp < 0.33f) { stage = 2; LuminarHuntSound.Play("roar", 0.9f); int keep = -1; float best = -1f; for (int i = 0; i < lamps.Length; i++) { float d = Flat(lamps[i].transform.position, shade.transform.position); if (d > best) { best = d; keep = i; } } for (int i = 0; i < lamps.Length; i++) if (i != keep) lamps[i].Lit = false; if (going != null) { going.threat = false; going = null; shade.errand = null; } nextErrand = Time.time + 9f; LuminarJournal.Toast("It breathes in, and the lamps go with it. Stand at one a moment, and it will take light again.", 5f); }
        // it goes for a lamp: the lit one furthest from him
        int burning = 0; foreach (var l in lamps) if (l.Lit) burning++;
        if (going == null && Time.time > nextErrand && burning > 0 && !shade.Staggered) { float best = -1f; foreach (var l in lamps) if (l.Lit) { float d = Flat(l.transform.position, k.transform.position) - 0.4f * Flat(l.transform.position, shade.transform.position); if (d > best || going == null) { best = d; going = l; } } going.threat = true; hits = 0; shade.errand = going.transform.position; LuminarSounds.Play("bossTelegraph"); if (!warned) { warned = true; LuminarJournal.Toast("It's making for a lamp! Two blows will drive it off.", 4f); } }
        // and he lights them again, standing by
        LuminarPageLamp at = null; foreach (var l in lamps) if (!l.Lit && Flat(l.transform.position, k.transform.position) < 1.9f) at = l; if (at != kindling) { kindling = at; standing = 0f; }
        if (at != null && (standing += dt) > 1.6f) { at.Lit = true; at.Flare(); kindling = null; LuminarSounds.Play("blip", 0.7f); for (int i = 0; i < 5; i++) if (gone[i]) { gone[i] = false; if (blots[i] != null) blots[i].SetActive(false); break; } }
    }
    void Won(LuminarKnight k)
    {
        fighting = false; Set("clear:blot"); Calm(); for (int i = 0; i < 5; i++) { gone[i] = false; if (blots[i] != null) blots[i].SetActive(false); } foreach (var l in lamps) l.Flare(); LuminarSounds.Play("levelUp", 1f); Show(); LuminarProgress.AddGold(k, 60); LuminarProgress.GainXp(k, 120);
        LuminarJournal.Write(dungeon + ":blot", "The brothers' copying room", "Under the chapel the brothers wrote one verse right across the wall, and a shade had gone over every line of it in ink. I put their torn leaves in order and the words came back, and when it came to blot them out again I kept the lamps lit. “The grass withereth, the flower fadeth: but the word of our God shall stand for ever.” (Isaiah 40:8)"); Vector3 w = wall.position, n = wall.forward; if (LuminarGame.Current != null) LuminarGame.Current.Save();
        LuminarWatch.Film(5.2f, (float a, out Vector3 eye, out Vector3 look, out bool cut) => { cut = false; float u = Mathf.SmoothStep(0f, 1f, a / 5f); eye = w + n * Mathf.Lerp(5f, 8.4f, u) + Vector3.up * Mathf.Lerp(-1.4f, -0.6f, u); look = w + Vector3.up * Mathf.Lerp(0.6f, -0.7f, u); }, () => LuminarJournal.Toast("It runs out across the floor, and is only ink. Something heavy is left lying on the stand.", 6f));
    }

    void OnGUI()
    {
        if (!fighting || LuminarMenu.IsOpen || LuminarWatch.On) return; string s = ""; for (int i = 0; i < 5; i++) s += gone[i] ? "○" : "●"; float w = Screen.width * 0.34f, x = (Screen.width - w) / 2f, y = Screen.height * 0.075f, h = Mathf.Max(5f, Screen.height * 0.009f); GUI.Note(0.045f, "The Blotting Shade");
        var c = UnityEngine.GUI.color; UnityEngine.GUI.color = new Color(0f, 0f, 0f, 0.65f); UnityEngine.GUI.DrawTexture(new Rect(x - 2, y - 2, w + 4, h + 4), Texture2D.whiteTexture); UnityEngine.GUI.color = new Color(0.50f, 0.40f, 0.78f); UnityEngine.GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01(shade.Health.HP / (float)Mathf.Max(1, full)), h), Texture2D.whiteTexture); UnityEngine.GUI.color = c; GUI.Note(0.115f, "The words on the wall  " + s);
    }
}

// one thing to use in the copying room
public sealed class LuminarCopyPoint : MonoBehaviour, ILuminarTalk { public LuminarCopying room; public string what; public int n; public void Talk(LuminarInteractor actor) { if (room != null) room.Use(what, n, actor); } }

// a bar on the far side of a door, or a sluice's paddle: moved once, and that's that for good
public sealed class LuminarDoorBar : MonoBehaviour, ILuminarTalk, ILuminarSwitch
{
    public string flag, title = "The bar", already = "It leans against the wall. Nobody has barred this door for a long while, and nobody needs to now.", toast, sound = "wood"; public GameObject bar, when; bool up; public bool On => up || LuminarStory.Flags.Contains(flag); void Update() { if (bar != null && bar.activeSelf == On) bar.SetActive(!On); if (when != null && when.activeSelf != On) when.SetActive(On); }
    public void Talk(LuminarInteractor actor) { if (On) { actor.Say(title, new[] { already }); return; } up = true; LuminarHuntSound.Play(sound, 0.8f); if (!string.IsNullOrEmpty(toast)) { LuminarStory.SetFlag(flag); LuminarJournal.Toast(toast); } }
}
