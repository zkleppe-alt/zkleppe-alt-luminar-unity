using UnityEngine;

// One of the six page-lamps of Hearthvale's sanctum: a candle over an open book. While it burns the page can be read, and raised high it burns the Imp off the wall; the Imp, hurt, goes about to
// snuff them (LuminarChapelEncounter.Imp).
public sealed class LuminarPageLamp : MonoBehaviour
{
    public Light glow; public GameObject flame; [System.NonSerialized] public bool threat; float full = -1f, flare; Vector3 size = Vector3.one; bool lit = true;
    public bool Lit { get => lit; set { lit = value; if (flame != null) flame.SetActive(value); if (glow != null) glow.enabled = value; if (!value) threat = false; } }
    public void Flare() => flare = 1f;
    void Awake() { if (glow != null) full = glow.intensity; if (flame != null) size = flame.transform.localScale; }
    void Update()
    {
        if (!lit || glow == null) return; if (full < 0f) full = glow.intensity; flare = Mathf.MoveTowards(flare, 0f, Time.deltaTime / 0.8f); float t = Time.time;
        glow.intensity = full * (threat ? 0.35f + 0.5f * Mathf.Abs(Mathf.Sin(t * 17f)) : 1f + 0.05f * Mathf.Sin(t * 4.7f + transform.position.x)) * (1f + flare * 4f); if (flame != null) flame.transform.localScale = size * (1f + flare * 2.2f);
    }
}
