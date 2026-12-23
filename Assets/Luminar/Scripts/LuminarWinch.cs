using System.Collections;
using UnityEngine;

// The two winches in the Deepcut's forge hall: one portcullis, two drums, too far apart for one pair of hands
// (Ecclesiastes 4:9-10). Alone, E at either winch only tells you so. Once the caged man is free (the helper flag), he
// stands at the far winch, and the two of you turn them together: the portcullis goes up, and stays up (kept in the save).
public sealed class LuminarWinch : MonoBehaviour, ILuminarSwitch
{
    public string dungeon = "cata1";
    public string id = "winch";
    public string helperFlag = "cata1:helper";
    public string helperName = "Brother Tubal";
    public Transform[] drums;                 // spun while the gate goes up
    [TextArea] public string[] alone, together;
    public bool On => LuminarDungeon.Has(dungeon, "gate:" + id);
    public bool HelperHere => LuminarStory.Flags.Contains(helperFlag);

    public void Turn(LuminarInteractor actor)
    {
        if (On) return;
        if (!HelperHere) { actor.Say("The winch", alone); return; }
        actor.Say(helperName, together, () => { LuminarDungeon.Set(dungeon, "gate:" + id); StartCoroutine(Spin()); });
    }

    IEnumerator Spin()
    {
        for (float t = 0; t < 1.6f; t += Time.deltaTime)
        {
            if (drums != null) foreach (var d in drums) if (d != null) d.Rotate(Vector3.right, 360f * Time.deltaTime, Space.Self);
            yield return null;
        }
    }
}
