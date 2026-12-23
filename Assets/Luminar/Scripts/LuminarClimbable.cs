using UnityEngine;

// Ivy, a trellis, a ladder: walk into it (or jump onto it) and the knight climbs. Put it on the object with the collider
// (or a parent of it). A ladder goes straight up and down; ivy lets him move sideways too.
public sealed class LuminarClimbable : MonoBehaviour
{
    public bool ladder;
}
