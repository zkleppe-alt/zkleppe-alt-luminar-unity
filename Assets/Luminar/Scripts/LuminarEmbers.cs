using UnityEngine;

// Ashfield's cellars: the fire still in the floor breathes. Each row of embers flares and dies down in turn (the browser's
// V171 ember floors: heat = max(0, sin(t * 1.6 + phase)), burning above 0.3). Stand on a row while it flares and it burns
// you a little (never to death); watch it breathe and cross when it sleeps. Once the chapel is cleansed the fires go out,
// all at once, like a breath blown out.
public sealed class LuminarEmbers : MonoBehaviour
{
    [System.Serializable] public struct Row { public Bounds box; public float phase; public Renderer glow; }
    public Row[] rows;
    public string cleanFlag = "chapel:6";
    public Color cold = new Color(0.10f, 0.05f, 0.03f), hot = new Color(1f, 0.62f, 0.22f);
    [TextArea] public string tip = "The floor flares under you! Watch it breathe, and cross when it dies down.";

    LuminarKnight knight; float burnT; bool told; MaterialPropertyBlock mpb;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");

    void Start() { knight = FindFirstObjectByType<LuminarKnight>(); mpb = new MaterialPropertyBlock(); }

    float Heat(float phase) => Mathf.Max(0f, Mathf.Sin(Time.time * 1.6f + phase));

    void Update()
    {
        bool clean = LuminarStory.Flags.Contains(cleanFlag);
        if (rows == null) return;
        foreach (var r in rows)
        {
            if (r.glow == null) continue;
            float h = clean ? 0f : Heat(r.phase);
            Color c = Color.Lerp(cold, hot, 0.15f + 0.85f * h);
            r.glow.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColor, c); mpb.SetColor(Emission, c * (clean ? 0f : 0.4f + 2.6f * h));
            r.glow.SetPropertyBlock(mpb);
        }
        if (clean || knight == null || knight.Health == null || !knight.Health.Alive || !knight.Grounded) { burnT = 0f; return; }
        Vector3 p = knight.transform.position;
        bool burning = false;
        foreach (var r in rows)
        {
            var b = r.box; b.Expand(new Vector3(-0.2f, 1.2f, -0.2f));
            if (b.Contains(p) && Heat(r.phase) > 0.3f) { burning = true; break; }
        }
        if (!burning) { burnT = 0f; return; }
        burnT -= Time.deltaTime; if (burnT > 0f) return;
        burnT = 0.45f;
        int dmg = Mathf.Max(1, Mathf.RoundToInt(knight.Health.maxHP * 0.04f));
        if (knight.Health.HP > dmg) knight.Health.Hurt(dmg); else knight.Health.SetHP(1);   // it hurts; it never kills
        if (!told) { told = true; LuminarJournal.Toast(tip); }
    }
}
