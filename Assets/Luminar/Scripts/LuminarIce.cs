using System.Collections.Generic;
using UnityEngine;

// Ice underfoot (Crystalpeak's frost-crypts, the browser's '_' tiles): step onto it and the knight slides the way he set off,
// straight along the dungeon's grid, until something stops him (a pillar, a wall) or he runs off it onto stone. Only
// then can he choose a new way. The pillars standing in the ice are what the puzzles are made of.
public sealed class LuminarIce : MonoBehaviour
{
    public Bounds[] boxes = new Bounds[0];   // each: the ice's top face, as min..max (y: the ice surface; counted up to 1.2 m above)
    public string cleanFlag = "";
    public float grid = 1.5f;                // the dungeon's tiles: a slide runs down the middle of a row of them (centres on multiples of this)
    public static float Grid { get; private set; } = 1.5f;            // once the chapel is free the ice is only frost (walkable)
    static readonly List<LuminarIce> all = new List<LuminarIce>();
    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    public static bool Under(Vector3 feet)
    {
        foreach (var z in all)
        {
            if (!string.IsNullOrEmpty(z.cleanFlag) && LuminarStory.Flags.Contains(z.cleanFlag)) continue;
            foreach (var b in z.boxes)
                if (feet.x >= b.min.x && feet.x <= b.max.x && feet.z >= b.min.z && feet.z <= b.max.z && feet.y >= b.min.y - 0.3f && feet.y <= b.min.y + 1.2f)
                { Grid = z.grid; return true; }
        }
        return false;
    }
}
