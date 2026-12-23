using System.Collections;
using UnityEngine;

// A rotten plank bridge over an old shaft (the Deepcut, Zak Dec 2026: "a crumbling bridge you have to vault across; if
// you fall you lose some health and start back up on the ledge you jumped from"). Each plank holds for a moment after
// you step on it, shakes, and drops into the dark; so keep running, and vault the broken middle with the staff. Fall,
// and you're put back on the ledge you last stood on, hurt (never killed), and the planks grow back a few seconds later.
public sealed class LuminarCrumbleBridge : MonoBehaviour
{
    public Transform[] planks;
    public float holds = 0.5f;            // seconds a plank bears you before it goes
    public float regrow = 4f;             // seconds before a fallen plank is back
    public Bounds chasm;                  // the shaft: fall below fallY inside it and you're out
    public float fallY;
    public Bounds[] ledges;               // where you can stand safe (the ends)
    public Vector3[] ledgeSpots;          // where you're put back, one per ledge
    public float[] ledgeYaw;
    public int damage = 15;
    [TextArea] public string fallNote = "You drop into the shaft, and climb back up to the ledge, bruised.";

    LuminarKnight knight; CharacterController motor;
    Vector3[] home; Quaternion[] homeRot; float[] steppedAt; bool[] gone;
    int lastLedge;

    void Start()
    {
        knight = FindFirstObjectByType<LuminarKnight>();
        if (knight != null) motor = knight.GetComponent<CharacterController>();
        home = new Vector3[planks.Length]; homeRot = new Quaternion[planks.Length]; steppedAt = new float[planks.Length]; gone = new bool[planks.Length];
        for (int i = 0; i < planks.Length; i++) { home[i] = planks[i].position; homeRot[i] = planks[i].rotation; steppedAt[i] = -1f; }
    }

    void Update()
    {
        if (knight == null) return;
        Vector3 p = knight.transform.position;
        for (int i = 0; i < ledges.Length; i++) if (knight.Grounded && ledges[i].Contains(p + Vector3.up * 0.2f)) lastLedge = i;

        for (int i = 0; i < planks.Length; i++)
        {
            if (gone[i]) continue;
            Transform t = planks[i];
            Vector3 l = Quaternion.Inverse(homeRot[i]) * (p - home[i]);
            Vector3 half = t.localScale * 0.5f;
            bool on = Mathf.Abs(l.x) < half.x + 0.2f && Mathf.Abs(l.z) < half.z + 0.25f && l.y > -0.1f && l.y < 0.6f;
            if (on && steppedAt[i] < 0f) steppedAt[i] = Time.time;
            if (steppedAt[i] >= 0f)
            {
                float age = Time.time - steppedAt[i];
                t.position = home[i] + new Vector3(Mathf.Sin(age * 60f) * 0.03f, 0, Mathf.Cos(age * 47f) * 0.03f);   // shaking
                if (age >= holds) StartCoroutine(Drop(i));
            }
        }

        if (chasm.Contains(new Vector3(p.x, chasm.center.y, p.z)) && p.y < fallY) Fell();
    }

    IEnumerator Drop(int i)
    {
        gone[i] = true;
        Transform t = planks[i];
        var col = t.GetComponent<Collider>(); if (col != null) col.enabled = false;
        float spin = (i % 2 == 0 ? 1f : -1f) * 120f;
        for (float a = 0; a < 1.2f; a += Time.deltaTime)
        {
            t.position = home[i] + Vector3.down * (4.9f * a * a);
            t.rotation = homeRot[i] * Quaternion.Euler(spin * a, 0, spin * 0.4f * a);
            yield return null;
        }
        t.gameObject.SetActive(false);
        yield return new WaitForSeconds(regrow);
        while (Near(i)) yield return new WaitForSeconds(0.5f);   // never grows back under your feet
        Restore(i);
    }

    bool Near(int i) => knight != null && (knight.transform.position - home[i]).sqrMagnitude < 1.5f;

    void Restore(int i)
    {
        Transform t = planks[i];
        t.gameObject.SetActive(true);
        t.SetPositionAndRotation(home[i], homeRot[i]);
        var col = t.GetComponent<Collider>(); if (col != null) col.enabled = true;
        steppedAt[i] = -1f; gone[i] = false;
    }

    void Fell()
    {
        StopAllCoroutines();
        for (int i = 0; i < planks.Length; i++) Restore(i);
        if (motor != null) motor.enabled = false;
        int k = Mathf.Clamp(lastLedge, 0, ledgeSpots.Length - 1);
        knight.transform.SetPositionAndRotation(ledgeSpots[k], Quaternion.Euler(0, ledgeYaw != null && ledgeYaw.Length > k ? ledgeYaw[k] : 0f, 0));
        if (motor != null) motor.enabled = true;
        var hp = knight.Health;
        if (hp != null && hp.HP > 1) hp.Hurt(Mathf.Min(damage, hp.HP - 1));
        LuminarJournal.Toast(fallNote);
    }
}
