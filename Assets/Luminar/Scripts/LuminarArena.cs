using System.Collections;
using UnityEngine;

// A fight that shuts you in: walk into the area and the gates come down until every foe in it has fallen.
public sealed class LuminarArena : MonoBehaviour, ILuminarSwitch
{
    public string dungeon = "cata0";
    public string id;
    public Vector3 size = new Vector3(10, 6, 10);   // the area, about this object
    public LuminarClaw[] foes;
    public GameObject[] gates;
    [TextArea] public string startMessage, endMessage;
    bool active, done;
    public bool On => done;

    void OnEnable() { LuminarGame.Applied += Refresh; Refresh(); }
    void OnDisable() => LuminarGame.Applied -= Refresh;
    void Refresh()
    {
        done = LuminarDungeon.Has(dungeon, "clear:" + id);
        if (done && foes != null) foreach (var f in foes) if (f != null) f.gameObject.SetActive(false);
        SetGates(false);
    }

    void SetGates(bool on) { if (gates != null) foreach (var g in gates) if (g != null) g.SetActive(on); }

    void Update()
    {
        if (done) return;
        var k = LuminarKnight.Main;
        if (!active)
        {
            if (k == null) return;
            Vector3 p = transform.InverseTransformPoint(k.transform.position);
            if (Mathf.Abs(p.x) > size.x / 2f || Mathf.Abs(p.z) > size.z / 2f || p.y < -1f || p.y > size.y) return;
            active = true; SetGates(true);
            if (!string.IsNullOrEmpty(startMessage)) LuminarJournal.Toast(startMessage);
            return;
        }
        if (foes != null) foreach (var f in foes) if (f != null && f.gameObject.activeInHierarchy && f.Health != null && f.Health.Alive) return;
        active = false; done = true; SetGates(false);
        LuminarDungeon.Set(dungeon, "clear:" + id);
        if (!string.IsNullOrEmpty(endMessage)) LuminarJournal.Toast(endMessage);
    }
}
