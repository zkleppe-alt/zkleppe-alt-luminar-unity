using System.Collections.Generic;
using UnityEngine;

// Dusthaven's cisterns (the browser's V166, "the sun and the mirrors"): noon light comes down a shaft into a bronze bowl
// and is thrown level across the hall. A mirror on its stand turns it a quarter-turn, one slant or the other, and Turn
// swings it to the other slant. The light lights a sun-disc (a gate opens) and breaks the gilded images it rests on.
// An empty bracket lets the light straight past: set General Josiah's Sun Mirror in it (it comes away with you when you
// leave) and it turns the light like the rest.
//
// Like the browser, the light runs on the dungeon's own tile grid (rows of '#' rock and '.' open floor, 1.5 m a tile),
// so it goes exactly where the plan says and never snags on a demon or the knight.
public sealed class LuminarSunBeam : MonoBehaviour
{
    [System.Serializable] public struct Sun { public int gx, gy, dir; public float y; }   // dir 0 north, 1 east, 2 south, 3 west
    public string dungeon = "cata4";
    public string cleanFlag = "chapel:4";
    public string[] rows;                  // '#' stops the light; anything else lets it by
    public float ox, zy;                   // a tile's centre: x = (gx + ox) * 1.5, z = (zy - gy) * 1.5
    public Sun[] suns;
    public LuminarSunMirror[] mirrors;
    public LuminarSunIdol[] idols;
    public LuminarSunDisc[] discs;
    public Material core, halo;
    public float tile = 1.5f;

    readonly List<Transform> pool = new List<Transform>();
    readonly Dictionary<long, LuminarSunMirror> mAt = new Dictionary<long, LuminarSunMirror>();
    readonly Dictionary<long, LuminarSunIdol> iAt = new Dictionary<long, LuminarSunIdol>();
    readonly Dictionary<long, LuminarSunDisc> dAt = new Dictionary<long, LuminarSunDisc>();
    readonly HashSet<LuminarSunIdol> hitIdols = new HashSet<LuminarSunIdol>();
    readonly HashSet<LuminarSunDisc> hitDiscs = new HashSet<LuminarSunDisc>();
    readonly HashSet<LuminarSunMirror> hitMirrors = new HashSet<LuminarSunMirror>();
    float next; string lastKey = "";

    static long K(int x, int y) => ((long)x << 32) ^ (uint)y;
    public bool Clean => !string.IsNullOrEmpty(cleanFlag) && LuminarStory.Flags.Contains(cleanFlag);

    void Start()
    {
        foreach (var m in mirrors) if (m != null) { mAt[K(m.gx, m.gy)] = m; m.beam = this; }
        foreach (var i in idols) if (i != null) { iAt[K(i.gx, i.gy)] = i; i.beam = this; }
        foreach (var d in discs) if (d != null) dAt[K(d.gx, d.gy)] = d;
    }

    bool Rock(int x, int y) => y < 0 || y >= rows.Length || x < 0 || x >= rows[y].Length || rows[y][x] == '#';
    Vector3 At(float gx, float gy, float y) => new Vector3((gx + ox) * tile, y, (zy - gy) * tile);

    public void Poke() { next = 0f; }

    void Update()
    {
        float dt = Time.deltaTime;
        next -= dt;
        if (next <= 0f)
        {
            next = 0.12f;
            hitIdols.Clear(); hitDiscs.Clear(); hitMirrors.Clear();
            var segs = new List<(Vector3 a, Vector3 b)>();
            var key = new System.Text.StringBuilder();
            foreach (var s in suns) Trace(s, segs, key);
            if (key.ToString() != lastKey) { lastKey = key.ToString(); Draw(segs); }
        }
        foreach (var i in idols) if (i != null) i.Shine(hitIdols.Contains(i), dt);
        foreach (var d in discs) if (d != null) d.Shine(hitDiscs.Contains(d) || Clean, dt);
        foreach (var m in mirrors) if (m != null) m.Sheen(hitMirrors.Contains(m));
        float f = 0.85f + Mathf.Sin(Time.time * 9f) * 0.08f;
        if (core != null && core.HasProperty("_EmissionColor")) core.SetColor("_EmissionColor", new Color(1f, 0.96f, 0.85f) * (2.2f * f));
    }

    void Trace(Sun s, List<(Vector3, Vector3)> segs, System.Text.StringBuilder key)
    {
        int dx = s.dir == 1 ? 1 : s.dir == 3 ? -1 : 0, dy = s.dir == 0 ? -1 : s.dir == 2 ? 1 : 0;
        int x = s.gx, y = s.gy; float ax = s.gx, ay = s.gy;
        var seen = new HashSet<long>();
        for (int n = 0; n < 220; n++)
        {
            x += dx; y += dy;
            long vk = K(x, y) * 7 + (dx + 1) * 3 + (dy + 1);
            if (!seen.Add(vk)) break;
            if (Rock(x, y)) { End(ax, ay, x - dx * 0.5f, y - dy * 0.5f, s.y, segs, key); return; }
            if (mAt.TryGetValue(K(x, y), out var m))
            {
                int o = m.State;
                if (o < 0) continue;   // an empty bracket: the light goes straight past
                End(ax, ay, x, y, s.y, segs, key); hitMirrors.Add(m); ax = x; ay = y;
                int t0 = dx;
                if (o == 0) { dx = -dy; dy = -t0; } else { dx = dy; dy = t0; }
                continue;
            }
            if (iAt.TryGetValue(K(x, y), out var idol) && !idol.Gone) { End(ax, ay, x - dx * 0.28f, y - dy * 0.28f, s.y, segs, key); hitIdols.Add(idol); return; }
            if (dAt.TryGetValue(K(x, y), out var disc)) { End(ax, ay, x - dx * 0.2f, y - dy * 0.2f, s.y, segs, key); hitDiscs.Add(disc); return; }
        }
        End(ax, ay, x, y, s.y, segs, key);
    }

    void End(float ax, float ay, float bx, float by, float y, List<(Vector3, Vector3)> segs, System.Text.StringBuilder key)
    {
        segs.Add((At(ax, ay, y), At(bx, by, y)));
        key.Append(ax).Append(',').Append(ay).Append('>').Append(bx).Append(',').Append(by).Append(';');
    }

    void Draw(List<(Vector3 a, Vector3 b)> segs)
    {
        int used = 0;
        foreach (var (a, b) in segs)
        {
            float len = Vector3.Distance(a, b); if (len < 0.01f) continue;
            for (int layer = 0; layer < 2; layer++)
            {
                if (used >= pool.Count)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = "Sunlight";
                    Destroy(go.GetComponent<Collider>()); go.transform.SetParent(transform, false);
                    var r = go.GetComponent<Renderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                    pool.Add(go.transform);
                }
                var t = pool[used++]; t.gameObject.SetActive(true);
                float w = layer == 0 ? 0.08f : 0.3f;
                t.GetComponent<Renderer>().sharedMaterial = layer == 0 ? core : halo;
                t.SetPositionAndRotation((a + b) / 2f, Quaternion.LookRotation(b - a));
                t.localScale = new Vector3(w, w, len);
            }
        }
        for (int i = used; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
    }

    // the vault gate's switch: every image down
    public bool AllIdolsDown { get { foreach (var i in idols) if (i != null && !i.Gone) return false; return true; } }
}

// a bronze mirror on a turning yoke, or the empty bracket where one was prised out
public sealed class LuminarSunMirror : MonoBehaviour
{
    public int gx, gy;
    public int start;                      // 0 or 1: the slant it stands at until turned
    public bool empty;                     // the bracket: needs the Sun Mirror set in it
    public string dungeon = "cata4";
    public Transform yoke;                 // turns to the slant
    public GameObject glass;               // hidden while the bracket is empty
    public Renderer sheen;                 // brightens while the light is on it
    [HideInInspector] public LuminarSunBeam beam;
    static bool setTold;
    int placed = -1;                       // the bracket, this visit
    float ang = float.NaN;

    string Key => dungeon + ":mirror:" + gx + "," + gy + ":";
    public int State
    {
        get
        {
            if (empty) return placed;
            if (LuminarStory.Flags.Contains(Key + "1")) return 1;
            if (LuminarStory.Flags.Contains(Key + "0")) return 0;
            return start;
        }
    }
    public string Prompt => empty ? (placed >= 0 ? "Turn the Sun Mirror" : LuminarDungeon.HasTool("mirror") ? "Set the Sun Mirror in the bracket" : "Look at an empty mirror-bracket") : "Turn the mirror";

    public void Use(LuminarInteractor actor)
    {
        if (empty)
        {
            if (placed >= 0) placed = 1 - placed;
            else if (!LuminarDungeon.HasTool("mirror"))
            {
                actor.Say("An empty mirror-bracket", new[] { "A bronze stand like the others, its yoke empty. The mirror that hung in it has been prised out: you can see the chisel-marks.", "The light goes straight past it now." });
                return;
            }
            else
            {
                placed = start;
                LuminarJournal.Toast(setTold ? "You set the Sun Mirror in the bracket." : "You set the Sun Mirror in the empty bracket. It fits as if it were made for it. Turn it to send the light where you will. (It comes away with you when you go.)");
                setTold = true;
            }
        }
        else
        {
            int now = 1 - State;
            LuminarStory.Flags.Remove(Key + (1 - now));
            LuminarStory.SetFlag(Key + now);
        }
        if (beam != null) beam.Poke();
    }

    public void Sheen(bool lit)
    {
        int o = State;
        if (glass != null && glass.activeSelf != (o >= 0)) glass.SetActive(o >= 0);
        if (yoke != null && o >= 0)
        {
            float want = o == 0 ? 135f : 45f;
            ang = float.IsNaN(ang) ? want : Mathf.LerpAngle(ang, want, Mathf.Min(1f, Time.deltaTime * 7f));
            yoke.localRotation = Quaternion.Euler(0, ang, 0);
        }
        if (sheen != null) sheen.enabled = lit && o >= 0;
    }
}

// a gilded image of "the Teacher": hold the light on it and the gilt blisters and it comes down
public sealed class LuminarSunIdol : MonoBehaviour
{
    public int gx, gy;
    public string dungeon = "cata4";
    public GameObject figure, rubble;
    public Light glow;
    [HideInInspector] public LuminarSunBeam beam;
    static bool told;
    float t; Vector3 home; bool homeSet;

    public bool Gone => LuminarStory.Flags.Contains(dungeon + ":idol:" + gx + "," + gy) || (beam != null && beam.Clean);

    void Start() { Refresh(); }
    void Refresh() { bool g = Gone; if (figure != null) figure.SetActive(!g); if (rubble != null) rubble.SetActive(g); }

    public void Shine(bool on, float dt)
    {
        if (Gone) { if (figure != null && figure.activeSelf) Refresh(); return; }
        if (figure != null && !homeSet) { home = figure.transform.localPosition; homeSet = true; }
        t = on ? t + dt : Mathf.Max(0f, t - dt * 2f);
        if (glow != null) glow.intensity = t * 1.8f;
        if (figure != null) figure.transform.localPosition = home + new Vector3(Mathf.Sin(t * 60f) * 0.03f * t, 0, 0);
        if (t < 0.9f) return;
        t = 0f; if (glow != null) glow.intensity = 0f;
        if (figure != null) figure.transform.localPosition = home;
        LuminarStory.SetFlag(dungeon + ":idol:" + gx + "," + gy);
        Refresh();
        int left = 0; if (beam != null) foreach (var i in beam.idols) if (i != null && !i.Gone) left++;
        if (!told)
        {
            told = true;
            var k = LuminarKnight.Main; var who = k != null ? k.GetComponent<LuminarInteractor>() : null;
            var say = new[] { "The light holds on it, and the gilt blisters, and the plaster under it cracks right through, and the whole kindly figure comes down in a heap.", "It was hollow. They were all hollow.", "“That was the true Light, which lighteth every man that cometh into the world.” (John 1:9)" };
            if (who != null) who.Say("The image falls", say); else LuminarJournal.Toast(say[0]);
        }
        else LuminarJournal.Toast(left > 0 ? $"The image cracks and falls. {left} still standing." : "The image cracks and falls: the last of them.");
    }
}

// the sun-disc: lit by the light, it opens its gate (the gate's lock latches)
public sealed class LuminarSunDisc : MonoBehaviour, ILuminarSwitch
{
    public int gx, gy;
    public Renderer face; public Light glow;
    public Color dim = new Color(0.2f, 0.13f, 0.03f), bright = new Color(1f, 0.75f, 0.3f);
    float lit;
    public bool On => lit > 0.6f;
    public void Shine(bool on, float dt)
    {
        lit = Mathf.Clamp01(lit + (on ? dt * 1.6f : -dt * 2f));
        if (glow != null) glow.intensity = lit * 2.2f;
        if (face != null && face.material.HasProperty("_EmissionColor")) face.material.SetColor("_EmissionColor", Color.Lerp(dim, bright * 2f, lit));
    }
}

// on once every gilded image in the hall has fallen (for the vault gate's LuminarLock)
public sealed class LuminarIdolsDown : MonoBehaviour, ILuminarSwitch
{
    public LuminarSunBeam beam;
    public bool On => beam != null && beam.AllIdolsDown;
}
