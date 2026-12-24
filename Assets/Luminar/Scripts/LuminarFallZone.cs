using UnityEngine;

// The forest's gorges (Zak, Dec 2026): miss the log, the rock stack or the vault and you drop in, hurt a little (never
// killed), and scramble back up to where you last stood. Each gorge is a ring: the knight is "in" it when he is between
// its inner and outer radius and has dropped below its lip.
public sealed class LuminarFallZone : MonoBehaviour
{
    public Vector3[] centres;     // x, z of each ring (y unused)
    public float[] inner, outer;  // radii
    public float[] fallY;         // drop below this inside the ring and you're out
    public int damage = 10;
    [TextArea] public string note = "You lose your footing and drop into the gorge — and scramble back up, bruised.";

    LuminarKnight knight; Vector3 lastSafe; float lastYaw; bool haveSafe; float coolUntil;

    void Start() { knight = FindFirstObjectByType<LuminarKnight>(); }

    int Inside(Vector3 p)
    {
        for (int i = 0; i < centres.Length; i++)
        {
            float d = new Vector2(p.x - centres[i].x, p.z - centres[i].z).magnitude;
            if (d > inner[i] && d < outer[i]) return i;
        }
        return -1;
    }

    void Update()
    {
        if (knight == null || centres == null) return;
        Vector3 p = knight.transform.position;
        int ring = Inside(p);
        if (ring >= 0 && p.y < fallY[ring] && p.y > fallY[ring] - 10f && Time.time > coolUntil) { Fell(); return; }   // (far below: a cave under the knoll, not the gorge)
        // somewhere he stood that is not down in a gorge: the log, a stack top, either lip
        if (knight.Grounded && (ring < 0 || p.y > fallY[ring] + 1.2f)) { lastSafe = p; lastYaw = knight.transform.eulerAngles.y; haveSafe = true; }
    }

    void Fell()
    {
        coolUntil = Time.time + 1f;
        if (!haveSafe) return;
        LuminarGame.Place(knight, lastSafe + Vector3.up * 0.15f, lastYaw);
        var hp = knight.Health;
        if (hp != null && hp.HP > 1) hp.Hurt(Mathf.Min(damage, hp.HP - 1));
        LuminarJournal.Toast(note);
    }
}
