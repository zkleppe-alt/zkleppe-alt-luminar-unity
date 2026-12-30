using UnityEngine;

// The dipper at a well: a drink of cold water, for nothing.
public sealed class LuminarWellDrink : MonoBehaviour, ILuminarTalk
{
    public void Talk(LuminarInteractor actor) { var k = actor.GetComponent<LuminarKnight>(); if (k != null) LuminarMug.Of(k).Take(LuminarMug.Well); }
}
