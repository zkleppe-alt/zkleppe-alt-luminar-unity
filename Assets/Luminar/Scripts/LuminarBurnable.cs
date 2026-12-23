using UnityEngine;

// Cobwebs, brambles, a rotten tapestry: they burn away when a lit torch comes near (held or thrown).
public sealed class LuminarBurnable : MonoBehaviour
{
    public float radius = 1.5f;
    public string burnMessage = "The cobweb shrivels in the flame.";
    float nextCheck;

    void Update()
    {
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + 0.2f;
        foreach (var c in LuminarCarryable.All)
            if (c != null && c.lit && c.kind == "torch" && Vector3.Distance(c.transform.position, transform.position) < radius)
            {
                if (!string.IsNullOrEmpty(burnMessage)) LuminarJournal.Toast(burnMessage);
                LuminarFx.Pop(gameObject, "Fwoosh", LuminarFx.Gold, false);
                gameObject.SetActive(false);
                return;
            }
    }
}
