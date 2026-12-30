using UnityEngine;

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
