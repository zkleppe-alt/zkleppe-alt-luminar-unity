using UnityEngine;

// A switch that is on while a story flag is set (a lever pulled, a name read), for a LuminarLock.
public sealed class LuminarFlagSwitch : MonoBehaviour, ILuminarSwitch
{
    public string flag;
    public bool On => !string.IsNullOrEmpty(flag) && LuminarStory.Flags.Contains(flag);
}

// On once enough flags with this beginning are set (Saltmere's ledger-vault: five names read, every one).
public sealed class LuminarFlagCount : MonoBehaviour, ILuminarSwitch
{
    public string prefix = "cata2:name:";
    public int need = 5;
    public bool On
    {
        get { int n = 0; foreach (var f in LuminarStory.Flags) if (f.StartsWith(prefix)) n++; return n >= need; }
    }
}
