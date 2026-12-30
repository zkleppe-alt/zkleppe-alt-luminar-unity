using System.Collections.Generic;
using UnityEngine;

// on once every gilded image in the hall has fallen (for the vault gate's LuminarLock)
public sealed class LuminarIdolsDown : MonoBehaviour, ILuminarSwitch
{
    public LuminarSunBeam beam;
    public bool On => beam != null && beam.AllIdolsDown;
}
