using UnityEngine;

// A tide room in Saltmere's sea-caves (browser V158): its water stands high or low, and the Tide Bell, rung at one of its
// bell-posts, turns it. At high water the roped crates float up into a bridge (or up to a high niche); at low water the
// floor is yours to walk. The state keeps in the save as a story flag: <dungeon>:low:<id> or <dungeon>:high:<id> (neither:
// the room's start).
public sealed class LuminarTide : MonoBehaviour
{
    public string dungeon = "cata2";
    public string id = "gallery";
    public bool startLow;
    public float low = -3.4f, high = -0.3f;     // water heights
    public Transform water;                     // the surface (moves)
    public LuminarWaterBody body;               // what the knight swims in (its level follows)
    public Transform[] crates;                  // ride the water: their tops at water + 0.25, never below where they rest
    public float speed = 0.7f;                  // metres a second
    [TextArea] public string[] noBell = { "A post over the water with an iron bracket at the top. The bell that hung from it is gone.", "“They say the General rang a bell here once, to call the tide.”" };

    float level; float[] restY;
    public bool Low => LuminarStory.Flags.Contains(dungeon + ":low:" + id) || (startLow && !LuminarStory.Flags.Contains(dungeon + ":high:" + id));
    float Want => Low ? low : high;

    void Start()
    {
        level = Want;
        restY = new float[crates != null ? crates.Length : 0];
        for (int i = 0; i < restY.Length; i++) restY[i] = crates[i].position.y;
        Apply();
    }

    void Update()
    {
        float w = Want;
        if (Mathf.Abs(level - w) > 0.0005f) { level = Mathf.MoveTowards(level, w, speed * Time.deltaTime); Apply(); }
    }

    void Apply()
    {
        if (water != null) { var p = water.position; p.y = level; water.position = p; }
        if (body != null) body.level = level;
        if (crates != null)
            for (int i = 0; i < crates.Length; i++)
            {
                if (crates[i] == null) continue;
                var p = crates[i].position; p.y = Mathf.Max(restY[i], level);   // a crate's middle rides at the water: its top 0.25 over it
                crates[i].position = p;
            }
    }

    public void Ring(LuminarInteractor actor)
    {
        if (!LuminarDungeon.HasTool("bell")) { actor.Say("A bell-post", noBell); return; }
        bool toLow = !Low;
        LuminarStory.Flags.Remove(dungeon + (toLow ? ":high:" : ":low:") + id);
        LuminarStory.SetFlag(dungeon + (toLow ? ":low:" : ":high:") + id);
        LuminarJournal.Toast(toLow ? "The note rolls out over the water, and the tide answers. It is going out."
                                   : "The note rolls out over the water, and the tide answers. It is coming in; the crates rise with it.");
    }
}
