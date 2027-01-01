using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using S = LuminarSail;

// Paddling out from the ship: the two breaks that are out at sea, Elim Point and the Outer Bank (LuminarSail.Breaks; the surfing itself is LuminarSurf, in its own scene). Slow her down in the channel and press R (A on the pad).
// His ship goes with him, and lies at anchor behind the waves; and when he's done he's back at her wheel, where he left her.
public sealed partial class LuminarShip
{
    public static bool ComingHome;   // he's on his way back from the surf: put him aboard, wherever the world has set him down
    S.Break atBreak; bool asking; int quiet; LuminarSurfer board9; static readonly HashSet<string> told9 = new HashSet<string>();
    void Marks()   // is he by one of them? The first time, it's written on the screen, with its word
    {
        atBreak = he == Where.Helm && !busy ? S.Near(transform.position.x, transform.position.z) : null; if (he == Where.Off) return; foreach (var b in S.Breaks)
        {
            float a = boat.x - b.mx, c = boat.z - b.mz; if (a * a + c * c > (b.mr + 25f) * (b.mr + 25f)) { if (a * a + c * c > 400f * 400f) told9.Remove(b.id); continue; } bool was = LuminarStory.Flags.Contains("sea:seen:" + b.id); if (bannerT > 0.5f || !told9.Add(b.id)) continue; string word = ""; if (!was) foreach (var w in LuminarShipParts.Words) if (w.place == b.id) word = $"   {w.greek}, {w.said}: {w.means}";
            Banner(b.name, b.note + word, "", ""); if (!was) { LuminarStory.Flags.Add("sea:seen:" + b.id); LuminarSounds.Play("levelUp", 0.5f); LuminarJournal.Write("sea:" + b.id, "The southern sea", b.name + ". " + b.note + (word != "" ? " A word to keep:" + word.Substring(2) + "." : "")); }
        }
    }
    void Paddle()
    {
        if (atBreak == null || asking) return; if (Speed >= 5f) { Say("Slow her down first. S takes in sail."); return; } boat.anchor = true; boat.sail = 0f; string key = atBreak.id == "bank" ? "outerbank" : "elimpoint"; if (board9 == null) board9 = gameObject.AddComponent<LuminarSurfer>();
        board9.who = atBreak.name; board9.spot = key; board9.intro = key == "outerbank" ? new[] { "The swell comes out of the deep, feels the bank under it, and stands up. There's no beach here. There's you, and the ship, and that.", "Four knights high, on a small day. Sit wide, pick one, and go as if you meant it." } : new[] { "The swell wraps round the cay and runs, and runs. You can hear the palms from here.", "No hurry in it. Walk to the nose, if you like, and count how long it lasts." };
        board9.leaving = () => { Remember(); Lend(); }; asking = true; quiet = 0; if (actor != null) { actor.ExternalLock = false; board9.Talk(actor); }
    }
    // he has answered, or looked at his boards and his prizes, and is at the wheel again
    void Asked()
    {
        if (!asking || actor == null) return; bool talking = actor.Answers != null || actor.Speaker != null || LuminarBoardShack.IsOpen || LuminarPrizeRoom.IsOpen; quiet = talking ? 0 : quiet + 1; if (quiet > 2) { asking = false; actor.ExternalLock = true; Say("The anchor's down. W makes sail."); }
    }

    // ---------- lent to the surf ---------- her hull, just as she's dressed, carried over into the other scene
    static GameObject lent; static readonly List<Object> lentThings = new List<Object>();
    void Lend()
    {
        if (lent != null) Destroy(lent); Rig(0.02f); lent = Instantiate(hull.gameObject); lent.name = "Your ship, at anchor"; foreach (var c in lent.GetComponentsInChildren<Collider>(true)) Destroy(c); foreach (var l in lent.GetComponentsInChildren<Light>(true)) l.enabled = false; lentThings.Clear(); lentThings.AddRange(cut); lentThings.AddRange(dyed); cut.Clear(); dyed.Clear(); DontDestroyOnLoad(lent); lent.SetActive(false);   // (her shapes are hers now: they mustn't go when this ship does)
    }
    public static Transform Borrow(Transform under) { if (lent == null) return null; var t = lent.transform; lent = null; t.SetParent(under, false); t.gameObject.SetActive(true); return t; }
    static void Settle9() { if (lent != null) Destroy(lent); lent = null; foreach (var o in lentThings) if (o != null) Destroy(o); lentThings.Clear(); }
}
