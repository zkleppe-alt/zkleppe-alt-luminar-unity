using UnityEngine;

// A switch that is on while a story flag is set (a lever pulled, a name read), for a LuminarLock.
public sealed class LuminarFlagSwitch : MonoBehaviour, ILuminarSwitch
{
    public string flag;
    public bool On => !string.IsNullOrEmpty(flag) && LuminarStory.Flags.Contains(flag);
}
