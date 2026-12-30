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
    public Transform[] leaves; public float swing = 98f;   // or two leaves on hinges, that swing in
    Quaternion[] shutAt;
    public bool Open => LuminarDungeon.Has(dungeon, "door:" + id);
    Vector3 rest; float u; bool waits;

    void Awake() { if (slide != null) rest = slide.localPosition; if (leaves != null) shutAt = System.Array.ConvertAll(leaves, l => l != null ? l.localRotation : Quaternion.identity); }
    void OnEnable() { LuminarGame.Applied += Snap; Snap(); }
    void OnDisable() => LuminarGame.Applied -= Snap;
    void Snap() { u = Open ? 1f : 0f; Pose(); }
    void Update() { float t = Open && !waits ? 1f : 0f; if (u != t) { u = Mathf.MoveTowards(u, t, Time.deltaTime / 1.6f); Pose(); } }
    void Pose() { if (shutAt != null) for (int i = 0; i < leaves.Length; i++) if (leaves[i] != null) leaves[i].localRotation = shutAt[i] * Quaternion.Euler(0, (i == 0 ? 1f : -1f) * swing * (u * u * (3f - 2f * u)), 0); if (slide != null) slide.localPosition = rest + slideBy * (u * u * (3f - 2f * u)); }

    // what the prompt says of it: whether he has what it takes
    public string Wants => boss ? LuminarDungeon.Has(dungeon, "bosskey") ? "with the great key" : "locked: the great key" : LuminarDungeon.SmallKeys(dungeon) > 0 ? "with a small key" : "locked: a small key";
    public void TryUnlock(LuminarInteractor actor)
    {
        if (Open) return;
        if (boss)
        {
            if (!LuminarDungeon.Has(dungeon, "bosskey")) { actor.Say("The great doors", new[] { "Locked fast. A crook and a cross are cut into the lock, in gold.", LuminarDungeon.SmallKeys(dungeon) > 0 ? "Your small key rattles in it, far too small. It wants the great key: heavy, and gold." : "It wants the great key: heavy, and gold." }); return; }
            LuminarDungeon.Set(dungeon, "door:" + id);
            Swing("The great key turns. The doors swing open.");
            return;
        }
        if (LuminarDungeon.SmallKeys(dungeon) <= 0) { actor.Say("A locked door", new[] { LuminarDungeon.Has(dungeon, "bosskey") ? "Locked. The great key is too big for this one: it wants a small iron key." : "Locked. It wants a small iron key." }); return; }
        LuminarDungeon.Set(dungeon, "unlock:" + id);
        LuminarDungeon.Set(dungeon, "door:" + id);
        Swing($"The key turns. (Small keys left: {LuminarDungeon.SmallKeys(dungeon)})");
    }
    // the view turns to it, and then it opens (LuminarWatch)
    void Swing(string say)
    {
        LuminarHuntSound.Play("lock", 0.6f); void Give() { if (this == null) return; waits = false; LuminarHuntSound.Play("wood", 0.8f); LuminarJournal.Toast(say); }
        waits = LuminarWatch.Begin(leaves != null && leaves.Length > 0 ? LuminarWatch.Around(leaves) : LuminarWatch.Around(slide), 1.6f, Give); if (!waits) Give();
    }
}
