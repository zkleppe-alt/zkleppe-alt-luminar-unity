using UnityEngine;

// One of the brothers' wind-vanes in Ashfield's burnt galleries: four sooty canvas sails on a hub under a shaft up through
// the rock, standing still since the fire. Blow Gideon's horn at it (its LuminarToolGate, tool "horn") and the sails fill
// and it turns, and keeps turning. A switch for the lock on the great key's vault: when all three turn, it opens.
public sealed class LuminarVane : MonoBehaviour, ILuminarSwitch
{
    public string dungeon = "cata6";
    public string id = "vane1";
    public string cleanFlag = "chapel:6";
    public Transform hub;                 // spins about its local z
    public float speed = 300f;            // degrees a second, once turning
    float spin;

    public bool On => LuminarDungeon.Has(dungeon, "gate:" + id) || LuminarStory.Flags.Contains(cleanFlag);

    void Update()
    {
        spin = Mathf.MoveTowards(spin, On ? speed : 0f, Time.deltaTime * speed * 0.6f);
        if (hub != null && spin > 0.01f) hub.Rotate(0f, 0f, -spin * Time.deltaTime, Space.Self);
    }
}
