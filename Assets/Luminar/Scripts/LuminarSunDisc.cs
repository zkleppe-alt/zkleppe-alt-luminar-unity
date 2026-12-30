using System.Collections.Generic;
using UnityEngine;

// the sun-disc: lit by the light, it opens its gate (the gate's lock latches)
public sealed class LuminarSunDisc : MonoBehaviour, ILuminarSwitch
{
    public int gx, gy;
    public Renderer face; public Light glow;
    public Color dim = new Color(0.2f, 0.13f, 0.03f), bright = new Color(1f, 0.75f, 0.3f);
    float lit;
    public bool On => lit > 0.6f;
    public void Shine(bool on, float dt)
    {
        lit = Mathf.Clamp01(lit + (on ? dt * 1.6f : -dt * 2f));
        if (glow != null) glow.intensity = lit * 2.2f;
        if (face != null && face.material.HasProperty("_EmissionColor")) face.material.SetColor("_EmissionColor", Color.Lerp(dim, bright * 2f, lit));
    }
}
