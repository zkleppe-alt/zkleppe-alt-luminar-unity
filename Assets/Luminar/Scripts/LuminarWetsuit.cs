using System;
using System.Collections.Generic;
using UnityEngine;

// The wetsuit on the surfer: his own body in printed panels, and only his helm kept from the armour (menu 33 builds both).
public sealed class LuminarWetsuit : MonoBehaviour
{
    public SkinnedMeshRenderer suit; public Renderer[] armour, spines;
    public void Wear(LuminarSurfPrizes.Prize p)
    {
        bool on = p != null && p.pal != null && suit != null;
        if (suit != null) suit.enabled = on; if (spines != null) foreach (var r in spines) if (r != null) r.enabled = on && p.spines;
        if (armour != null) foreach (var r in armour) if (r != null) r.enabled = !on;
        if (!on) return;
        var m = suit.materials; for (int i = 0; i < m.Length && i < p.pal.Length; i++) m[i].color = p.pal[i]; suit.materials = m;
    }
}
