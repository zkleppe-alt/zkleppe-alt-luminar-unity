using UnityEngine;

// A named place the story can send you to ("Hearthvale Chapel", "Ironhold"): reaching it passes a quest's go step.
public sealed class LuminarPlace : MonoBehaviour
{
    public string placeName;
    public float radius = 12f;
}
