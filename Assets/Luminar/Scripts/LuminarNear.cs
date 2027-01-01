using System.Collections.Generic;
using UnityEngine;

// Only what's near is drawn, and only those near him stir. The realm is two kilometres by three, with twelve villages in it: every thing in it is
// given a distance by its size (a cup is gone at sixty metres, a house at several hundred, a hall further still), and the folk, the beasts and the
// demons stand asleep until he's close. A few hundred are looked at each frame, in turn, so the looking costs next to nothing. Nothing is taken out
// of the world: quests, doors and walls are all still there. Put in the world's scene by the builder, which has already joined up what never moves.
[DefaultExecutionOrder(200)]
public sealed class LuminarNear : MonoBehaviour
{
    public float reach = 1f;            // draw further (2) or nearer (0.6)
    public const int Newest = 26; public int built;   // which making of the builder this world came from: put Newest up by one when a change needs the worlds built again
    public int drawn, asleep;           // to look at in the Inspector while playing
    sealed class Seen { public Renderer r; public Vector3 at; public float far; public bool still, off; }
    sealed class Living { public Transform t; public Behaviour[] parts; public Renderer[] skin; public float far; public bool off; }
    readonly List<Seen> seen = new List<Seen>(); readonly List<Living> living = new List<Living>(); int next, nextLiving; Transform eye; Vector3 was;
    const string Joined = "Joined ";    // what the builder calls the pieces it has joined (LuminarSceneBuilder.Smooth)

    void Start()
    {
        var mine = new HashSet<Renderer>(); foreach (var k in FindObjectsByType<LuminarKnight>(FindObjectsSortMode.None)) foreach (var r in k.GetComponentsInChildren<Renderer>(true)) mine.Add(r);
        var roots = new HashSet<Transform>(); void Add(Component c) { if (c != null && c.GetComponentInParent<LuminarKnight>() == null) roots.Add(c.transform); }
        foreach (var f in FindObjectsByType<LuminarFolk>(FindObjectsSortMode.None)) Add(f); foreach (var f in FindObjectsByType<LuminarRig>(FindObjectsSortMode.None)) Add(f); foreach (var f in FindObjectsByType<LuminarClaw>(FindObjectsSortMode.None)) Add(f); foreach (var f in FindObjectsByType<LuminarSheep>(FindObjectsSortMode.None)) Add(f);
        foreach (var t in roots)
        {   // (a script that has gone missing from someone comes back as nothing: that mustn't stop the rest)
            bool under = false; for (var p = t.parent; p != null && !under; p = p.parent) under = roots.Contains(p); if (under) continue;   // one entry for each body, the outermost
            var parts = new List<Behaviour>(); bool foe = false; foreach (var b in t.GetComponentsInChildren<Behaviour>(true)) if (b != null && b.enabled && (b is LuminarFolk || b is LuminarRig || b is LuminarBody || b is LuminarSuit || b is LuminarSurcoat || b is LuminarClaw || b is LuminarFoe || b is LuminarSheep || b is Animator)) { parts.Add(b); foe |= b is LuminarClaw; }
            var skin = t.GetComponentsInChildren<Renderer>(true); foreach (var r in skin) mine.Add(r); living.Add(new Living { t = t, parts = parts.ToArray(), skin = System.Array.FindAll(skin, r => !r.forceRenderingOff), far = foe ? 130f : 85f });
        }
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (mine.Contains(r) || r.forceRenderingOff || r.GetComponentInParent<LuminarWaterBody>() != null || r.GetComponentInParent<LuminarSea>() != null || r.GetComponentInParent<LuminarFx>() != null || r.GetComponentInParent<Canvas>() != null) continue; var b = r.bounds; float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)); bool still = r.name.StartsWith(Joined, System.StringComparison.Ordinal);
            seen.Add(new Seen { r = r, at = b.center, still = still, far = still ? Far(r.name) + size * 0.5f : Mathf.Clamp(size * 70f, 55f, 1400f) });
        }
        foreach (var m in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (m != null && m.GetType().Name.StartsWith("Luminar", System.StringComparison.Ordinal)) m.useGUILayout = false;   // none of the words on the screen need Unity to lay them out, and it did it twice a frame for each
        Look(true); Debug.Log($"[Luminar] {seen.Count} things and {living.Count} living in the realm: drawn and stirring only as he comes near.");
    }
    static float Far(string name) => name.EndsWith("inside", System.StringComparison.Ordinal) ? 26f : name.EndsWith("small", System.StringComparison.Ordinal) ? 90f : name.EndsWith("middling", System.StringComparison.Ordinal) ? 260f : 1300f;

    // LuminarSmoothness draws it all in: the large and far things most, the small near ones only a little
    float Near(float far) => Mathf.Min(far * reach * Mathf.Lerp(1f, LuminarSmoothness.Reach, Mathf.Clamp01(far / 400f)), LuminarSmoothness.View + 60f);
    int turn = -1;
    void LateUpdate() { bool all = turn != LuminarSmoothness.Turn; turn = LuminarSmoothness.Turn; Look(all); }
    void Look(bool all)
    {
        if (eye == null) { var c = Camera.main; if (c == null) return; eye = c.transform; } Vector3 e = eye.position; if ((e - was).sqrMagnitude > 60f * 60f) all = true; was = e;   // carried across the realm: see to everything at once
        for (int n = all ? seen.Count : Mathf.Min(400, seen.Count); n > 0; n--)
        {
            if (next >= seen.Count) next = 0; if (seen.Count == 0) break; var s = seen[next]; if (s.r == null) { seen[next] = seen[seen.Count - 1]; seen.RemoveAt(seen.Count - 1); continue; } next++;
            float far = Near(s.far) * (s.off ? 1f : 1.08f); bool off = ((s.still ? s.at : s.r.transform.position) - e).sqrMagnitude > far * far; if (off == s.off) continue; s.off = off; s.r.forceRenderingOff = off; drawn += off ? -1 : 1;
        }
        for (int n = all ? living.Count : Mathf.Min(12, living.Count); n > 0; n--)
        {
            if (nextLiving >= living.Count) nextLiving = 0; if (living.Count == 0) break; var l = living[nextLiving]; if (l.t == null) { living[nextLiving] = living[living.Count - 1]; living.RemoveAt(living.Count - 1); continue; } nextLiving++;
            float far = Near(l.far) * (l.off ? 1f : 1.12f); bool off = (l.t.position - e).sqrMagnitude > far * far; if (off == l.off) continue; l.off = off; asleep += off ? 1 : -1;
            foreach (var b in l.parts) if (b != null) b.enabled = !off; foreach (var r in l.skin) if (r != null) r.forceRenderingOff = off;
        }
    }
}
