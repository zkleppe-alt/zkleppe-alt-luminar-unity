using System.Collections.Generic;
using UnityEngine;

// A chapel bell he can ring. The rope hangs in the porch: each press of E is a pull on it. The bell is a real weight on a beam: a pull as it swings his way sends it higher, one against it slows it, and
// left alone it settles. It sounds as it turns at the top of its swing, louder the higher it goes, and softer the farther off he is. The first time it's rung after the chapel's made clean is a scene:
// the bell, the vale below it, and everyone in the street stopping to look up (LuminarFolk turns their heads). Zak, Jan 1 2027.
public sealed class LuminarBell : MonoBehaviour, ILuminarTalk
{
    public int chapel; public string town = "Hearthvale"; public Transform swing, clapper, rope; public float high = 16.1f;   // high: how far up the bell hangs
    float a, v, c, cv, pull, rest = 9f; bool first; float scene = -1f; int beat;
    public static Vector3 From; public static float HeardAt = -99f;   // where a bell last sounded, and when
    public string Flag => "bell:" + chapel;
    Vector3 Up => transform.position + Vector3.up * (high - transform.localPosition.y);

    public void Talk(LuminarInteractor actor)
    {
        var k = actor.GetComponent<LuminarKnight>(); if (k != null && !k.Work(LuminarKnight.Chores.Reach, 0.45f, transform.position, null)) return; LuminarHuntSound.Play("wood", 0.25f);
        if (!LuminarStory.Flags.Contains(Flag)) { First(k); return; } Pull(1f);
    }
    // helped along if it's going his way, held back if it isn't
    void Pull(float much) { pull = 1f; rest = 0f; float way = Mathf.Abs(v) > 0.05f ? Mathf.Sign(v) : 1f; v += 1.15f * much * (v * way >= 0f && Mathf.Abs(a) < 1.25f ? way : -way * 0.5f); }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f); rest += dt; if (scene >= 0f) { scene += dt; if (scene > beat * 0.95f && beat < 9) { beat++; if (Mathf.Abs(a) < 1.0f) Pull(1f); } }
        if (rest > 40f && Mathf.Abs(a) < 0.002f && Mathf.Abs(v) < 0.002f) return;
        float was = v; for (int i = 0; i < 2; i++) { float h = dt / 2f; v += (-10.9f * Mathf.Sin(a) - 0.16f * v) * h; a += v * h; cv += (-10.9f * 1.15f * Mathf.Sin(c) - 0.3f * cv) * h; c += cv * h; }
        // the clapper lags behind, until the lip of the bell takes it along
        float gap = c - a; if (Mathf.Abs(gap) > 0.34f) { c = a + Mathf.Sign(gap) * 0.34f; cv = v; }
        if (was != 0f && Mathf.Sign(v) != Mathf.Sign(was) && Mathf.Abs(a) > 0.13f) Sound(Mathf.InverseLerp(0.10f, 0.85f, Mathf.Abs(a)));
        if (swing != null) swing.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg); if (clapper != null) clapper.localRotation = Quaternion.Euler(0f, 0f, (c - a) * Mathf.Rad2Deg);
        pull = Mathf.MoveTowards(pull, 0f, dt / 0.55f); if (rope != null) rope.localPosition = Vector3.down * (0.30f * Mathf.Sin(pull * Mathf.PI) + 0.10f * a);
    }

    void Sound(float much)
    {
        From = Up; HeardAt = Time.time; var k = LuminarKnight.Main; float d = k != null ? (k.transform.position - From).magnitude : 30f; float near = 1f - Mathf.Clamp01((d - 40f) / 420f); near *= near; if (near > 0.01f) LuminarHuntSound.Play("churchbell", Mathf.Lerp(0.25f, 0.95f, much) * near);
    }

    // ---------- the first time in fifteen years ----------
    void First(LuminarKnight k)
    {
        scene = 0f; beat = 0; first = true; Pull(1.1f); Vector3 at = Up, o = transform.parent != null ? transform.parent.forward : Vector3.forward; o.y = 0f; o.Normalize(); Vector3 side = Vector3.Cross(Vector3.up, o);
        // someone in the street, to see them hear it
        LuminarFolk one = null; float best = 1e9f; foreach (var f in FindObjectsByType<LuminarFolk>(FindObjectsSortMode.None)) { float d = (f.transform.position - transform.position).magnitude; if (d < 16f || d > 140f || Mathf.Abs(f.transform.position.y - transform.position.y) > 25f || Covered(f.transform.position)) continue; if (d < best) { best = d; one = f; } }
        bool played = LuminarWatch.Film(one != null ? 12.2f : 8.6f, (float t, out Vector3 eye, out Vector3 look, out bool cut) =>
        {
            cut = false; if (t < 4.4f) { look = at + Vector3.down * 0.9f; eye = at + o * (8.2f - 0.35f * t) + side * (3.4f - 0.5f * t) + Vector3.down * 0.6f; }                                                  // the bell
            else if (t < 8.6f || one == null) { float u = (t - 4.4f) / 4.2f; look = at + o * 60f + Vector3.down * (16f + 3f * u); eye = at - o * (7f + 2f * u) + side * (6.5f + u) + Vector3.up * 3.4f; }              // the vale, over the tower's shoulder
            else { Vector3 p = one.transform.position, f = at - p; f.y = 0f; f.Normalize(); look = p + Vector3.up * 1.45f; eye = look + Quaternion.Euler(0f, 28f, 0f) * f * 2.9f - Vector3.up * 0.25f; if (Physics.Raycast(look, (eye - look).normalized, out var h, (eye - look).magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.distance > 0.6f) eye = look + (eye - look).normalized * (h.distance - 0.15f); }   // and somebody, looking up
        }, Rung); if (!played) Rung();
    }
    static bool Covered(Vector3 p) => Physics.Raycast(p + Vector3.up * 2.3f, Vector3.up, 7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    void Rung()
    {
        if (!first) return; first = false; scene = -1f; LuminarStory.SetFlag(Flag); var k = LuminarKnight.Main; if (k != null) LuminarProgress.GainXp(k, 25);
        LuminarJournal.Write(Flag, town, $"I rang the bell of {town}'s chapel. It has hung still for fifteen years. All over the town people came out of their doors and stood in the street, and nobody said a word until it stopped."); LuminarJournal.Toast($"The bell of {town} rings again. Pull as it swings your way, and it goes higher."); if (LuminarGame.Current != null) LuminarGame.Current.Save();
    }
}
