using UnityEngine;

// A place to press E that has to do with the ship: going aboard, taking the wheel, stepping off, calling her round to a pier, rowing back to her.
public sealed class LuminarShipPoint : MonoBehaviour, ILuminarTalk
{
    public LuminarShip ship; public string what; public int which;
    public void Talk(LuminarInteractor actor) { if (ship != null) ship.Use(what, which, actor, GetComponent<LuminarUsePoint>()); }
}
