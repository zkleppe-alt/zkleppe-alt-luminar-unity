using System.Collections.Generic;
using UnityEngine;
using GUI = LuminarUi;

// The Drowned Fold, off the great hall of Hearthvale's crypts (LuminarSceneBuilder.Fold.cs). Five of Amos's lambs have come down through a break in the hill. Each comes to its own name and no
// other; it keeps behind him as he goes, stops where a demon is, and won't set foot in running water. So: learn their names, still the water, and bring them to the fold in the middle. Then a
// stranger comes for them, in three shapes, and only the lambs know which of the three is there: they turn their heads to it, and shrink from it.
public sealed class LuminarFold : MonoBehaviour
{
    public string dungeon = "cata0"; public LuminarLamb[] lambs; public Transform pen; public Vector3 penHalf = new Vector3(3f, 2f, 2.5f); public Vector4 channel; public Vector2 ford;   // channel: x0, z0, x1, z1; ford: x from, to
    public Transform[] foam; public LuminarDoorBar[] paddles; public LuminarClaw[] shapes, hounds; public Transform[] spots; public GameObject stone, set2, gap2, cage; public GameObject[] voices;
    public static readonly string[] Names = { "Bramble", "Thimble", "Barley", "Wren", "Tuppence" };
    public static readonly string[] Ribbons = { "a red ribbon", "a blue ribbon", "a white ribbon", "a gold ribbon", "a green ribbon" };

    bool Has(string s) => LuminarDungeon.Has(dungeon, s); void Set(string s) => LuminarDungeon.Set(dungeon, s);
    public bool Won => Has("clear:stranger"); public bool Fighting => fighting; public Transform Real => fighting && shapes[real] != null ? shapes[real].transform : null;
    public float Flow { get; private set; } = 1f; public bool Still => Flow < 0.05f; int Home { get { int n = 0; foreach (var l in lambs) if (l != null && l.Home) n++; return n; } }
    bool fighting, toldStill, toldWater; int real, full, blows, stage; float swirlAt, sayAt, wantAt; string word = ""; float wordTill; AudioSource run; readonly List<Vector3> trail = new List<Vector3>(); public List<Vector3> Trail => trail;

    void OnEnable() { LuminarGame.Applied += Refresh; Refresh(); }
    void OnDisable() => LuminarGame.Applied -= Refresh;
    void Refresh()
    {
        fighting = false; foreach (var s in shapes) if (s != null) s.gameObject.SetActive(false); foreach (var h in hounds) if (h != null) h.gameObject.SetActive(false); for (int i = 0; i < lambs.Length; i++) if (lambs[i] != null) lambs[i].Begin(this, Has("lamb:" + i)); Flow = Wanted; Show(); round = 0; Deal();
    }
    void Show()
    {
        if (cage != null) cage.SetActive(!Has("voices")); if (stone != null) stone.SetActive(Won && !Has("stone2")); bool up = Has("doorstone2") || Has("door:great"); if (set2 != null) set2.SetActive(up); if (gap2 != null) gap2.SetActive(!up);
    }
    public void Mended() => Show();
    float Wanted { get { int n = 0; foreach (var p in paddles) if (p != null && p.On) n++; return n >= paddles.Length ? 0f : n == 0 ? 1f : 0.5f; } }

    // ---------- where a lamb may set its feet ----------
    public bool InChannel(Vector3 p) => p.x > channel.x && p.x < channel.z && p.z > channel.y && p.z < channel.w;
    public bool May(Vector3 p) => !InChannel(p) || Still && p.x > ford.x && p.x < ford.y;
    public float Ground(Vector3 p) => InChannel(p) ? -0.43f : 0f;
    public bool InPen(Vector3 p) { Vector3 d = p - pen.position; return Mathf.Abs(d.x) < penHalf.x - 0.35f && Mathf.Abs(d.z) < penHalf.z - 0.35f; }
    public void Came(LuminarLamb l)
    {
        int i = System.Array.IndexOf(lambs, l); if (i < 0) return; Set("lamb:" + i); int n = Home; LuminarSounds.Play("levelUp", 0.5f); LuminarJournal.Toast(n < 5 ? $"{Names[i]} is in the fold.   ({n} of 5)" : "All five. Listen… somebody is calling them, and it isn't you.");
        if (n == 5) wantAt = Time.time + 2.6f;
    }
    public void Balked() { if (toldWater) return; toldWater = true; LuminarJournal.Toast("It won't go near running water. Somewhere there'll be paddles to shut it off: two, by the sound of it.", 6f); }

    // ---------- to be used ----------
    public void Use(string what, int n, LuminarInteractor actor)
    {
        if (what == "voice") { Voice(n, actor); return; } if (what != "stone") return; Set("stone2"); Show(); LuminarSounds.Play("levelUp", 0.6f); LuminarJournal.Toast("A stone from beside the great doors: IS GIVEN BY INSPIRATION.");
        LuminarJournal.Write(dungeon + ":stone2", "The drowned fold", "The middle stone from beside the great doors was under the straw in the drowned fold: IS GIVEN BY INSPIRATION. Five lambs knew a stranger's voice when they heard it. “My sheep hear my voice, and I know them, and they follow me.” (John 10:27)");
        actor.Say("The stone", new[] { "Under the straw, where Tuppence has been lying on it: a long stone, cut deep. IS GIVEN BY INSPIRATION.", "Something's been tucked in behind it, out of the wet. You know the hand by now.", "“Old Ezra can't read a word of it. So I read it to him, evenings, and when I get a word wrong he stops me. Every time. I asked him how he knew. He said, how do my sheep know? They've heard me all their lives. I can say it all by heart, and I don't think I have ever once heard it. —Aiden”" });
    }

    // the three stones that speak: one says what is written, and two say what only sounds like it
    static readonly (string yes, string where, string[] no)[] Said = {
        ("The LORD is my shepherd; I shall not want.", "Psalm 23:1", new[] { "God helps them that help themselves.", "Every sheep must find its own way home." }),
        ("All we like sheep have gone astray; we have turned every one to his own way.", "Isaiah 53:6", new[] { "There is good in every heart, if you will only look for it.", "This too shall pass." }),
        ("The good shepherd giveth his life for the sheep.", "John 10:11", new[] { "Follow your own heart, and it will lead you home.", "God will never give you more than you can carry." }) };
    int round; readonly int[] dealt = new int[3];
    void Deal() { int a = Random.Range(0, 3); dealt[a] = 0; dealt[(a + 1) % 3] = 1; dealt[(a + 2) % 3] = 2; if (Random.value < 0.5f) { dealt[(a + 1) % 3] = 2; dealt[(a + 2) % 3] = 1; } }
    void Voice(int i, LuminarInteractor actor)
    {
        if (Has("voices")) { actor.Say("The stone", new[] { "It's quiet. It has said what it had to say." }); return; } var q = Said[Mathf.Min(round, 2)]; string line = dealt[i] == 0 ? q.yes : q.no[dealt[i] - 1];
        actor.Say("A voice in the stone", new[] { "“" + line + "”" }, () => actor.Ask("Is it written?", new[] { "Yes. Follow this voice", "Listen to the others" }, p =>
        {
            if (p != 0) return;
            if (dealt[i] != 0) { round = 0; Deal(); int woke = 0; foreach (var h in hounds) if (h != null && woke < 2 && h.Health == null) { h.gameObject.SetActive(true); woke++; } actor.Say("A voice in the stone", new[] { "It laughs, low down, like water going away under a floor. It was never written. People only say it was.", woke > 0 ? "And something has come to see who answered." : "Listen again, from the beginning." }); return; }
            round++; LuminarSounds.Play("levelUp", 0.35f); if (round < 3) { Deal(); LuminarJournal.Toast($"It is written: {q.where}. A light moves on, and the stones begin again.   ({round} of 3)"); return; }
            Set("voices"); Show(); LuminarHuntSound.Play("earth", 0.5f); LuminarJournal.Toast("It is written: John 10:11. The bars at the back of the chamber slide down into the floor.");
        }));
    }

    // ---------- the stranger ----------
    void Come()
    {
        fighting = true; stage = 0; blows = 0; real = Random.Range(0, 3); for (int i = 0; i < 3; i++) { int me = i; var s = shapes[i]; var cc = s.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false; s.transform.position = spots[(i * spots.Length / 3) % spots.Length].position; if (cc != null) cc.enabled = true; s.gameObject.SetActive(true); s.ward = d => Ward(me, d); s.faded = () => me != real; }
        full = shapes[real].Health.maxHP; left = full; Puffs(); LuminarHuntSound.Play("roar", 0.6f); Say9("“Come away. Come away. You know me.”"); swirlAt = Time.time + 12f; LuminarJournal.Toast("The Stranger. Three shapes, and only one of them is there. You can't tell. They can: watch the lambs.", 7f);
    }
    int left;   // its strength is its own, whichever shape it's in
    int Ward(int i, int damage)
    {
        if (!fighting) return 0; if (i != real) { LuminarFx.Pop(shapes[i].gameObject, "nobody there", LuminarFx.Muted, false); var s = shapes[i]; for (int k = 0; k < 6; k++) LuminarFx.Splinter(s.transform.position + Vector3.up, 0x5a4a78); swirlAt = Mathf.Min(swirlAt, Time.time + 0.25f); return 0; }
        left -= damage; blows++; if (left <= 0) { ending = true; return 0; } if (blows >= (stage > 0 ? 3 : 4)) { blows = 0; swirlAt = Mathf.Min(swirlAt, Time.time + 0.5f); } return 0;
    }
    bool ending;
    void Say9(string s) { word = s; wordTill = Time.time + 3.2f; }
    void Puffs() { foreach (var s in shapes) for (int k = 0; k < 8; k++) LuminarFx.Splinter(s.transform.position + Vector3.up * (0.3f + k * 0.2f), 0x3a3050); }
    static readonly string[] Lures = { "“I know a greener field than this.”", "“He's left you here. I never would.”", "“It's only a little way. Nobody will mind.”", "“Hath he truly said he'd come back for you?”" };
    void Swirl()
    {
        Puffs(); real = Random.Range(0, 3); int a = Random.Range(0, spots.Length), step = spots.Length / 3; for (int i = 0; i < 3; i++) { var s = shapes[i]; var cc = s.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false; Vector3 p = spots[(a + i * step) % spots.Length].position; s.transform.SetPositionAndRotation(p, Quaternion.LookRotation(pen.position - p)); if (cc != null) cc.enabled = true; s.Stagger(); }
        Puffs(); blows = 0; swirlAt = Time.time + (stage > 0 ? 9f : 12f); LuminarHuntSound.Play("swish", 0.6f); Say9(Lures[Random.Range(0, Lures.Length)]);
    }
    void Beaten(LuminarKnight k)
    {
        fighting = ending = false; Puffs(); foreach (var s in shapes) s.gameObject.SetActive(false); Set("clear:stranger"); Show(); LuminarSounds.Play("levelUp", 1f); LuminarProgress.GainXp(k, 120); LuminarProgress.AddGold(k, 40);
        LuminarJournal.Write(dungeon + ":fold", "The drowned fold", "Amos's flock stood round the tomb door because there were lambs inside, crying back. I found five of them in the old fold under the hill, and learned their names, and stilled the water, and brought them in. Something came for them in three shapes at once. I couldn't tell which was real. They could. “And a stranger will they not follow, but will flee from him: for they know not the voice of strangers.” (John 10:5)");
        if (k.interactions != null) k.interactions.Say("Amos the Shepherd, far overhead", new[] { "Hoy! Down there! Is that you, knight? I heard them leave off crying!", "Five? You've five of them? Bramble, and Thimble, and…? Oh, thank God. Thank God. I'd counted them lost.", "Stand clear, I'm letting down a hurdle on a rope. One at a time, now. They'll come for me. They know who it is.", "And knight: there was something under the straw where the little one lay. She wouldn't leave it. You'd best have a look." }, () => { if (LuminarGame.Current != null) LuminarGame.Current.Save(); });
    }

    void Update()
    {
        var k = LuminarKnight.Main; if (k == null) return; float dt = Time.deltaTime, want = Wanted; if (Flow != want) { Flow = Mathf.MoveTowards(Flow, want, dt * 0.4f); if (Still && !toldStill) { toldStill = true; LuminarJournal.Toast("The water slows, and stops, and lies still. “He leadeth me beside the still waters.” (Psalm 23:2)", 6f); } }
        float d9 = Vector3.Distance(k.transform.position, pen.position); if (foam != null && d9 < 60f) for (int i = 0; i < foam.Length; i++) { var f = foam[i]; if (f == null) continue; bool on = Flow > 0.05f; if (f.gameObject.activeSelf != on) f.gameObject.SetActive(on); if (!on) continue; var p = f.position; p.x -= (1.6f + i % 3 * 0.5f) * Flow * dt; if (p.x < channel.x + 0.9f) p.x = channel.z - 0.9f; f.position = p; }
        if (run == null && d9 < 40f) run = LuminarHuntSound.Loop(pen.gameObject, "water", 0f, false); if (run != null) run.volume = 0.22f * Flow * Mathf.Clamp01(1f - (d9 - 14f) / 20f) * LuminarSounds.Effects;
        // the current has him, if he's swimming in it
        if (Flow > 0.05f && k.Move == LuminarKnight.Moves.Swim && InChannel(k.transform.position)) { var cc = k.GetComponent<CharacterController>(); if (cc != null && cc.enabled) cc.Move(Vector3.left * (0.9f * Flow * dt)); }
        // where he's walked, for the lambs to come after
        Vector3 at = k.transform.position; if (k.Grounded && (trail.Count == 0 || (trail[trail.Count - 1] - at).sqrMagnitude > 0.35f)) { trail.Add(at); if (trail.Count > 160) { trail.RemoveAt(0); foreach (var l in lambs) if (l != null) l.Slip(); } }
        if (!fighting) { if (!Won && Home == 5 && Time.time > wantAt && k.Health.Alive && d9 < 11f && !LuminarWatch.On && (k.interactions == null || !k.interactions.ControlsLocked)) Come(); return; }
        if (!k.Health.Alive || d9 > 24f) { fighting = false; foreach (var s in shapes) s.gameObject.SetActive(false); wantAt = Time.time + 3f; return; }
        if (ending) { Beaten(k); return; } if (stage == 0 && left < full / 2) { stage = 1; Swirl(); } if (Time.time > swirlAt) Swirl();
    }

    void OnGUI()
    {
        if (!fighting || LuminarMenu.IsOpen || LuminarWatch.On) return; float w = Screen.width * 0.34f, x = (Screen.width - w) / 2f, y = Screen.height * 0.075f, h = Mathf.Max(5f, Screen.height * 0.009f); GUI.Note(0.045f, "The Stranger"); var c = UnityEngine.GUI.color; UnityEngine.GUI.color = new Color(0f, 0f, 0f, 0.65f); UnityEngine.GUI.DrawTexture(new Rect(x - 2, y - 2, w + 4, h + 4), Texture2D.whiteTexture); UnityEngine.GUI.color = new Color(0.50f, 0.40f, 0.78f); UnityEngine.GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01(left / (float)Mathf.Max(1, full)), h), Texture2D.whiteTexture); UnityEngine.GUI.color = c; if (Time.time < wordTill) GUI.Note(0.80f, word);
    }
}

// one of the five
public sealed class LuminarLamb : MonoBehaviour, ILuminarTalk
{
    public int who; public Transform body; public GameObject call; LuminarFold fold; Vector3 start; bool kept, comes, sits; int crumb; float gait, bleat, shy, v, balk, lastAfraid; Vector3 spot; bool begun;
    public bool Home => kept;
    void Awake() { start = transform.position; }
    public void Begin(LuminarFold f, bool home) { fold = f; if (!begun) { begun = true; start = transform.position; } comes = false; kept = home; transform.position = home ? Place() : start; bleat = Time.time + Random.Range(2f, 8f); gameObject.SetActive(!f.Won);   // (hauled up into the day, once it's over) }
    Vector3 Place() { float a = who * 1.257f + 0.4f; return fold.pen.position + new Vector3(Mathf.Sin(a) * 1.3f, 0f, Mathf.Cos(a) * 1.0f); }
    public void Slip() => crumb = Mathf.Max(0, crumb - 1);

    public void Talk(LuminarInteractor actor)
    {
        if (fold == null) return; if (kept) { actor.Say(LuminarFold.Names[who], new[] { "She looks at you, and goes on chewing." }); return; } if (!Clear(transform.position, actor.transform.position)) { actor.Say("A lamb, behind the bars", new[] { "She comes up to the bars and looks at you through them. She can't get out, and you can't get in." }); return; } if (known) { Come(); return; }
        var names = new List<int> { who }; int k = who; while (names.Count < 4) { k = (k + 2) % 5; if (!names.Contains(k)) names.Add(k); } names.Sort(); actor.Ask($"A lamb, with {LuminarFold.Ribbons[who]} at her neck. She has her ears up. What's her name?", names.ConvertAll(i => LuminarFold.Names[i]).ToArray(), p =>
        {
            if (names[p] == who) { known = true; LuminarFx.Pop(gameObject, LuminarFold.Names[who] + "!", LuminarFx.Gold, false); Come(); if (!told) { told = true; LuminarJournal.Toast("She'll keep behind you now. Lead her to the fold, where the daylight comes down.", 5f); } return; }
            shy = 1.4f; Bleat("baa?"); LuminarJournal.Toast("She doesn't know it, and backs away. Their names are cut on a stone by the way in.");
        });
    }
    bool known; static bool told; void Come() { comes = true; crumb = fold.Trail.Count; balk = 0f; Bleat("Baa!"); }
    void Bleat(string s) { bleat = Time.time + Random.Range(6f, 14f); LuminarFx.Pop(gameObject, s, LuminarFx.Muted, false); if (LuminarKnight.Main != null && Vector3.Distance(LuminarKnight.Main.transform.position, transform.position) < 16f) LuminarHuntSound.Play("sheep", 0.25f); }

    void Update()
    {
        var k = LuminarKnight.Main; if (fold == null || k == null) return; float dt = Mathf.Min(0.05f, Time.deltaTime); Vector3 me = transform.position, him = k.transform.position; float far = Flat(me, him).magnitude; if (far > 45f && !comes) return; if (call != null && call.activeSelf != (!comes && !kept)) call.SetActive(!comes && !kept); Vector3 go = Vector3.zero, face = Vector3.zero;
        if (Time.time > bleat) Bleat("baa");
        if (kept)
        {
            var bad = fold.Real; if (bad != null) { Vector3 d = Flat(me, bad.position); face = d; go = -d.normalized * 1.9f; Vector3 n = me + go * 0.25f; if (!fold.InPen(n)) go = Vector3.zero; bodyDown = 0.06f; }   // it's that one: her head's toward it, and she's as far from it as the hurdles let her be
            else { bodyDown = 0f; if (Time.time > wander) { wander = Time.time + Random.Range(2.5f, 7f); spot = fold.pen.position + new Vector3(Random.Range(-2.2f, 2.2f), 0f, Random.Range(-1.7f, 1.7f)); } Vector3 d = Flat(me, spot); if (d.magnitude > 0.3f) go = d.normalized * 0.5f; }
        }
        else if (shy > 0f) { shy -= dt; go = -Flat(me, him).normalized * 1.1f; face = -go; if (!Clear(me, me + go.normalized * 0.7f)) go = Vector3.zero; }
        else
        {
            bool afraid = false; foreach (var c in LuminarClaw.Live) if (c != null && !c.rooted && (c.transform.position - me).sqrMagnitude < 5.5f * 5.5f) { afraid = true; face = Flat(me, c.transform.position); break; }
            bodyDown = afraid ? 0.10f : 0f; if (afraid) { if (comes && Time.time - lastAfraid > 6f) Bleat("Baa!"); lastAfraid = Time.time; }
            else if (comes)
            {
                if (far > 26f) { comes = false; Bleat("baa?"); }
                int i = System.Array.IndexOf(fold.lambs, this), before = 0; for (int q = 0; q < i; q++) if (fold.lambs[q].comes && !fold.lambs[q].kept) before++; float want = 1.7f + before * 0.95f; var t = fold.Trail; crumb = Mathf.Clamp(crumb, 0, t.Count);
                Vector3 to = him; if (!Clear(me, him) || !Dry(me, him)) { if (crumb >= t.Count) crumb = Mathf.Max(0, t.Count - 1); while (crumb < t.Count - 1 && Flat(me, t[crumb]).magnitude < 0.6f) crumb++; if (t.Count > 0) { if (Flat(me, t[crumb]).magnitude > 9f) Nearest(t); to = t[Mathf.Min(crumb, t.Count - 1)]; want = crumb < t.Count - 1 ? 0f : want; } } else crumb = Mathf.Max(0, t.Count - 1);
                Vector3 d = Flat(me, to); float gap = d.magnitude; if (gap > want + 0.05f && far > want) { float s = Mathf.Clamp((far - want) * 1.8f, 0.6f, 4.6f); go = d / Mathf.Max(0.01f, gap) * s; }
                if (go != Vector3.zero && !Clear(me, me + go.normalized * 0.4f)) go = Vector3.zero; if (go != Vector3.zero && !fold.May(me + go.normalized * 0.45f)) { go = Vector3.zero; face = d; balk += dt; if (balk > 0.8f) { fold.Balked(); if (balk > 5f) { balk = 0.9f; Bleat("Baa!"); } } } else if (go != Vector3.zero) balk = 0f;
                if (fold.InPen(me)) { kept = true; comes = false; spot = me; fold.Came(this); }
            }
            else if (far < 6f) face = Flat(me, him);
        }
        foreach (var o in fold.lambs) if (o != this) { Vector3 x = Flat(o.transform.position, me); float l = x.magnitude; if (l < 0.75f && l > 0.01f) go += x / l * ((0.75f - l) * 2.5f); }
        v = Mathf.Lerp(v, go.magnitude, 1f - Mathf.Exp(-10f * dt)); Vector3 next = me + go * dt; if (!fold.May(next)) next = me; next.y = Mathf.MoveTowards(me.y, fold.Ground(next), 2.2f * dt); transform.position = next; if (face == Vector3.zero && go.sqrMagnitude > 0.04f) face = go; face.y = 0f; if (face.sqrMagnitude > 0.001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face), 420f * dt);
        // she doesn't walk so much as bounce
        gait += dt * (v > 0.1f ? 5f + v * 2.6f : 0f); float hop = Mathf.Abs(Mathf.Sin(gait)) * Mathf.Clamp01(v / 1.2f); down = Mathf.Lerp(down, bodyDown, 1f - Mathf.Exp(-8f * dt)); if (body != null) { body.localPosition = new Vector3(0f, hop * 0.11f - down + (v < 0.1f ? 0.006f * Mathf.Sin(Time.time * 2.3f + who) : 0f), 0f); body.localRotation = Quaternion.Euler(Mathf.Cos(gait) * 9f * Mathf.Clamp01(v / 1.5f) + down * 60f, 0f, bodyDown > 0.08f ? Mathf.Sin(Time.time * 34f) * 1.3f : 0f); }
    }
    float bodyDown, down, wander;
    static Vector3 Flat(Vector3 a, Vector3 b) { Vector3 d = b - a; d.y = 0f; return d; }
    bool Clear(Vector3 a, Vector3 b) { var k = LuminarKnight.Main; Vector3 up = Vector3.up * 0.45f, d = Flat(a, b); if (d.sqrMagnitude < 0.01f) return true; a.y = fold.Ground(a); b.y = fold.Ground(b); Vector3 side = Vector3.Cross(Vector3.up, d.normalized) * 0.22f; return !Physics.Linecast(a + up + side, b + up + side, k.walls, QueryTriggerInteraction.Ignore) && !Physics.Linecast(a + up - side, b + up - side, k.walls, QueryTriggerInteraction.Ignore); }
    bool Dry(Vector3 a, Vector3 b) { if (fold.InChannel(a) || fold.InChannel(b)) return false; float m = (fold.channel.y + fold.channel.w) / 2f; return a.z > m == b.z > m; }   // the same side of the water
    void Nearest(List<Vector3> t) { float best = 9e9f; for (int i = 0; i < t.Count; i++) { float d = Flat(transform.position, t[i]).sqrMagnitude; if (d < best && (t[i].z > (fold.channel.y + fold.channel.w) / 2f) == (transform.position.z > (fold.channel.y + fold.channel.w) / 2f)) { best = d; crumb = i; } } }
}

// one thing to use in the fold
public sealed class LuminarFoldPoint : MonoBehaviour, ILuminarTalk { public LuminarFold fold; public string what; public int n; public void Talk(LuminarInteractor actor) { if (fold != null) fold.Use(what, n, actor); } }
