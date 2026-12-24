using UnityEngine;

// Water too rough to swim (the swell round the Gull Head, browser: WD.noswim): swim into it and you're put back where you
// last stood, with a word about why. A boat goes through it; a swimmer doesn't.
public sealed class LuminarNoSwimZone : MonoBehaviour
{
    public float radius = 30f;
    [TextArea] public string note = "The swell round the Gull Head is too strong to swim. You'd need a boat.";
    LuminarKnight knight; Vector3 lastSafe; float lastYaw; bool have;

    void Start() { knight = FindFirstObjectByType<LuminarKnight>(); }

    void Update()
    {
        if (knight == null) return;
        Vector3 p = knight.transform.position, c = transform.position;
        bool inside = new Vector2(p.x - c.x, p.z - c.z).magnitude < radius;
        if (knight.Grounded) { lastSafe = p; lastYaw = knight.transform.eulerAngles.y; have = true; }
        if (inside && knight.Move == LuminarKnight.Moves.Swim && have)
        {
            LuminarGame.Place(knight, lastSafe + Vector3.up * 0.1f, lastYaw + 180f);
            LuminarJournal.Toast(note);
        }
    }
}
