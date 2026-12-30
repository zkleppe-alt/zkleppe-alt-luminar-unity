using UnityEngine;

// Somewhere a carried thing goes: a niche in a wall (a skull, a coloured cross), a sheep pen, a wagon's empty axle, a
// statue's open hand. E puts what you're holding there; E takes it back out (unless it locks once right). It's on when
// the right kind of thing is in it, so a LuminarLock can open a door when every socket is right. The first time it's
// right it can pay out: a message, gold, a story flag, things shown or hidden (the wheel appears on the wagon).
public sealed class LuminarSocket : MonoBehaviour, ILuminarSwitch
{
    public string wants = "skull";           // the kind that's right here
    public bool acceptAny = true;            // anything carryable fits (so a wrong guess is possible); false: only `wants`
    public bool lockWhenRight;               // once right, it stays (a mended wagon, a sheep home in its pen)
    public Transform snap;                   // where the thing sits (this object if empty)
    [TextArea] public string rightMessage;
    public int gold;
    public string flag;                      // a story flag to set when it's right (LuminarStory)
    public GameObject[] showWhenRight, hideWhenRight;
    [TextArea] public string wrongMessage;   // what he's told when something else is put here ({0}: what it was)
    [TextArea] public string missing;        // in a set: where to look for this one's thing, said when it's among the last wanted
    public LuminarSocket[] set;              // the niches that go together

    public LuminarCarryable Item { get; private set; }
    public bool On => Item != null && Item.kind == wants;
    public bool CanGiveBack => Item != null && !(lockWhenRight && On);
    bool paid;

    void Awake() => Apply();

    public bool CanTake(LuminarCarryable held) => held != null && Item == null && (acceptAny || held.kind == wants);

    public void Put(LuminarKnight knight)
    {
        if (!CanTake(knight.Carried)) return;
        Item = knight.TakeFromHands();
        Item.SocketInto(snap != null ? snap : transform);
        Apply();
        if (!On && !string.IsNullOrEmpty(wrongMessage)) { LuminarJournal.Toast(string.Format(wrongMessage, Item.itemName) + " (E takes it back.)"); return; }
        if (On && set != null && set.Length > 1)   // how many are right, and what's still wanted
        {
            int right = 0; LuminarSocket next = null; foreach (var s in set) if (s != null) { if (s.On) right++; else if (next == null) next = s; }
            if (next != null) LuminarJournal.Toast($"It fits. {right} of {set.Length} are right. {next.missing}");
        }
        if (On && !paid)
        {
            paid = true;
            if (!string.IsNullOrEmpty(rightMessage)) LuminarJournal.Toast(rightMessage);
            if (gold > 0) { LuminarProgress.AddGold(knight, gold); LuminarFx.Pop(knight.gameObject, $"+{gold} gold", LuminarFx.Gold, false); }
            if (!string.IsNullOrEmpty(flag)) LuminarStory.SetFlag(flag);
        }
    }

    // empty it (a chore starting over): the thing comes loose where it is; its chore puts it back home
    public void Release()
    {
        if (Item == null) return;
        LuminarCarryable it = Item; Item = null;
        it.Unsocket(); it.transform.SetParent(null, true);
        paid = false; Apply();
    }

    public void Take(LuminarKnight knight)
    {
        if (!CanGiveBack || knight.Carried != null) return;
        LuminarCarryable it = Item; Item = null;
        it.Unsocket();
        it.transform.SetParent(null, true);
        knight.PickUp(it);
        Apply();
    }

    void Apply()
    {
        bool right = On;
        if (showWhenRight != null) foreach (var g in showWhenRight) if (g != null) g.SetActive(right);
        if (hideWhenRight != null) foreach (var g in hideWhenRight) if (g != null) g.SetActive(!right);
    }
}
