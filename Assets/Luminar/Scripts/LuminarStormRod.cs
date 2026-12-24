using UnityEngine;

// A copper rod: fed by the lightning from Ruth's shield for a moment, it takes the charge and holds it (a switch).
public sealed class LuminarStormRod : MonoBehaviour, ILuminarSwitch
{
    public string dungeon = "cata7", id = "rod1", cleanFlag = "chapel:7";
    public Renderer coil; public Light glow;
    float fill;
    static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    MaterialPropertyBlock mpb;
    public bool On => LuminarDungeon.Has(dungeon, id) || LuminarStory.Flags.Contains(cleanFlag);

    public void Feed(float dt, LuminarStormRod[] all)
    {
        if (On) return;
        fill += dt / 0.6f;
        if (fill < 1f) return;
        LuminarDungeon.Set(dungeon, id);
        int left = 0; if (all != null) foreach (var r in all) if (r != null && !r.On) left++;
        LuminarJournal.Toast(left > 0 ? $"The rod takes the bolt and rings like a bell, and holds the charge. {left} still dark." : "The rod takes the bolt and rings like a bell: the last of them.");
    }

    void Update()
    {
        float lit = On ? 0.7f + Mathf.Sin(Time.time * 6f) * 0.2f : fill * 0.6f;
        if (glow != null) glow.intensity = lit * 2f;
        if (coil != null)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            coil.GetPropertyBlock(mpb); mpb.SetColor(Emission, new Color(0.35f, 0.65f, 1f) * lit * 2f); coil.SetPropertyBlock(mpb);
        }
        if (!On) fill = Mathf.MoveTowards(fill, 0f, Time.deltaTime * 0.3f);
    }
}
