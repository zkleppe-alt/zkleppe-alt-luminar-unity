using System;
using UnityEngine;

// A place to press E that comes and goes with the hunt: an animal to take up, dead wood, a campfire.
public sealed class LuminarHuntSpot : MonoBehaviour, ILuminarTalk
{
    public Action<LuminarInteractor> act; LuminarInteractor who; LuminarUsePoint point;
    public void Talk(LuminarInteractor actor) => act?.Invoke(actor);
    public static LuminarHuntSpot Make(LuminarInteractor who, Transform under, string verb, string label, float reach, Action<LuminarInteractor> act)
    {
        var g = new GameObject("Use: " + verb + " " + label); g.transform.SetParent(under, false); g.transform.position = under.position; var p = g.AddComponent<LuminarUsePoint>(); p.action = LuminarUsePoint.ActionKind.Talk; p.verb = verb; p.label = label; p.reach = reach; p.lines = new[] { "" };
        var s = g.AddComponent<LuminarHuntSpot>(); s.act = act; s.who = who; s.point = p; p.custom = s; who.AddPoint(p); return s;
    }
    void OnDestroy() { if (who != null) who.RemovePoint(point); }
}
