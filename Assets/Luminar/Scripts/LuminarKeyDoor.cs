using System.Collections;
using UnityEngine;

// A locked door: a small key opens it (the key is used up), or for the great doors, the great key. It slides down into the floor.
public sealed class LuminarKeyDoor : MonoBehaviour
{
    public string dungeon = "cata0";
    public string id;
    public bool boss;
    public Transform slide;
    public Vector3 slideBy = new Vector3(0, -4.2f, 0);
    public bool Open => LuminarDungeon.Has(dungeon, "door:" + id);
    Vector3 rest; float u;

    void Awake() { if (slide != null) rest = slide.localPosition; }
    void OnEnable() { LuminarGame.Applied += Snap; Snap(); }
    void OnDisable() => LuminarGame.Applied -= Snap;
    void Snap() { u = Open ? 1f : 0f; Pose(); }
    void Update() { float t = Open ? 1f : 0f; if (u != t) { u = Mathf.MoveTowards(u, t, Time.deltaTime / 1.6f); Pose(); } }
    void Pose() { if (slide != null) slide.localPosition = rest + slideBy * (u * u * (3f - 2f * u)); }

    public void TryUnlock(LuminarInteractor actor)
    {
        if (Open) return;
        if (boss)
        {
            if (!LuminarDungeon.Has(dungeon, "bosskey")) { actor.Say("The great doors", new[] { "Locked fast. A crook and a cross are cut into the lock.", "It wants the great key." }); return; }
            LuminarDungeon.Set(dungeon, "door:" + id);
            LuminarJournal.Toast("The great key turns. The doors grind down into the floor.");
            return;
        }
        if (LuminarDungeon.SmallKeys(dungeon) <= 0) { actor.Say("A locked door", new[] { "Locked. It wants a small key." }); return; }
        LuminarDungeon.Set(dungeon, "unlock:" + id);
        LuminarDungeon.Set(dungeon, "door:" + id);
        LuminarJournal.Toast($"The key turns. (Small keys left: {LuminarDungeon.SmallKeys(dungeon)})");
    }
}
