using System;
using System.Collections.Generic;
using UnityEngine;

// The knight's hands on what he holds: his fists close on the grip, the weapon lies through them, and his arms bend to it. It works on the
// bones you see (LuminarBody), after they have taken their pose from the rig: the rig's own hand joints lie 11 cm lower than the hands do,
// so a thing hung from them never sat in his palm. Where an arm can't stretch so far the weapon comes to him; no hand leaves the grip.
// LuminarForgeLoadout puts it on him. The same sums as the phone's (Web/forge/bench.js).
[DefaultExecutionOrder(60)]
public sealed class LuminarGrip : MonoBehaviour
{
    sealed class Arm { public Transform up, low, hand; public Quaternion rest; public float side; }   // rest: how the hand's bone is turned when he stands with his arms down; side: -1 right, 1 left
    static readonly Vector3 Hollow = new Vector3(0.032f, -0.074f, 0.022f);   // from his wrist to the middle of his fist: inward, down, toward the thumb
    LuminarKnight knight; LuminarRig rig; LuminarBody body; Arm right, left; bool ready, posed, wasTwo; Vector3 swordAt; Quaternion swordTurn; Renderer[] shield;
    readonly float[] grip = new float[7], from = new float[7], home = new float[7]; string kindWas = "", blowWas = ""; float timeWas = -1f, speed; Vector3 turnOn = Vector3.right, last;

    void Awake() { knight = GetComponent<LuminarKnight>(); last = transform.position; }
    bool Ready()
    {
        if (ready) return true; if (rig == null) rig = GetComponentInChildren<LuminarRig>(); if (rig == null || rig.sword == null || rig.handR == null || rig.handL == null) return false; body = GetComponentInChildren<LuminarBody>();
        Arm Make(string n, float s, Transform u, Transform l, Transform h) { int a = Find("upperarm_" + n), b = Find("lowerarm_" + n), c = Find("hand_" + n); return a >= 0 && b >= 0 && c >= 0 ? new Arm { up = body.bones[a], low = body.bones[b], hand = body.bones[c], rest = body.offsets[c], side = s } : new Arm { up = u, low = l, hand = h, rest = Quaternion.identity, side = s }; }
        right = Make("r", -1f, rig.armR, rig.foreR, rig.handR); left = Make("l", 1f, rig.armL, rig.foreL, rig.handL); swordAt = rig.sword.transform.localPosition; swordTurn = rig.sword.transform.localRotation;
        shield = rig.foreL == null ? new Renderer[0] : Array.FindAll(rig.foreL.GetComponentsInChildren<Renderer>(true), r => r.name.IndexOf("shield", StringComparison.OrdinalIgnoreCase) >= 0); return ready = true;
    }
    int Find(string bone) => body == null || body.bones == null || body.offsets == null ? -1 : Array.FindIndex(body.bones, b => b != null && b.name == bone);
    Vector3 W(float x, float y, float z) => transform.TransformDirection(turned * new Vector3(-x, y, z)); Quaternion turned = Quaternion.identity;   // his left is Unity's -x

    void LateUpdate()
    {
        if (!Ready()) return; float dt = Mathf.Max(Time.deltaTime, 1e-4f); Vector3 v = (transform.position - last) / dt; last = transform.position; v.y = 0f; speed = Mathf.Lerp(speed, Mathf.Min(v.magnitude, 12f), 1f - Mathf.Exp(-10f * dt));
        turned = Quaternion.Euler(0f, knight.Spin, 0f); bool two = knight.TwoHanded; if (carry == null) carry = GetComponent<LuminarCarry>(); bool kept = carry != null && carry.enabled && carry.Works; if (!kept && two != wasTwo) { wasTwo = two; foreach (var r in shield) if (r != null) r.forceRenderingOff = two; }   // no arm for the shield
        if (knight.Hunt != null && knight.Hunt.Out && !knight.Traversing) { Rest(); BowHands(); return; }
        var kind = LuminarSwing.Of(knight.WeaponId); bool on = !LuminarLyre.IsOut && !LuminarShip.HandsFull && kind != null && rig.sword.activeInHierarchy && !knight.Traversing && !knight.Vaulting && knight.RollT < 0f && !knight.IsSliding && knight.Move == LuminarKnight.Moves.Free && (!kept || carry.InHand);
        if (!on) { Rest(); return; }
        if (!posed || kindWas != kind.id) { posed = true; kindWas = kind.id; kind.rest.CopyTo(grip, 0); timeWas = -1f; blowWas = ""; }
        float h = kind.heft, u = knight.BlowTime, at = knight.BlowAt; kind.rest.CopyTo(home, 0); Vector3 turn = Vector3.right;
        if (speed > 0.3f) { float run = Mathf.Clamp01(speed / 4f), s = Time.time * (6f + speed * 1.3f); home[1] += ((0.012f + 0.014f * h) * Mathf.Sin(s) - 0.03f) * run; home[0] += 0.012f * run * Mathf.Sin(s * 0.5f); }
        if (u >= 0f)
        {
            var b = kind.Of(knight.PoseId); turn = b.Turn; if (u < timeWas || timeWas < 0f || blowWas != knight.BlowId) { grip.CopyTo(from, 0); blowWas = knight.BlowId; }
            if (knight.Charging) Ease(b.back, 1f - Mathf.Exp(-10f * dt));
            else if (!LuminarSwing.Pose(grip, b, h, u, at, from, knight.Met, knight.Straight)) Ease(knight.MoreToCome ? b.through : home, 1f - Mathf.Exp(-dt * (knight.MoreToCome ? 2f : 4.2f / Mathf.Max(0.12f, knight.BlowSwing - at - LuminarSwing.Past(h) - LuminarSwing.Stop(h)))));
        }
        else if (knight.Guarding && two) { var w = LuminarSwing.Ward; w.CopyTo(home, 0); home[6] = kind.rest[6]; Ease(home, 1f - Mathf.Exp(-18f * dt)); }
        else Ease(home, 1f - Mathf.Exp(-(12f - 6f * h) * dt));
        timeWas = u; turnOn = Vector3.Lerp(turnOn, turn, 1f - Mathf.Exp(-14f * dt));

        Vector3 d0 = new Vector3(grip[3], grip[4], grip[5]), e0 = Vector3.Cross(turnOn, d0); if (e0.sqrMagnitude < 0.0001f) e0 = Vector3.forward; Vector3 d = W(d0.x, d0.y, d0.z).normalized, e = W(e0.x, e0.y, e0.z).normalized, g = transform.TransformPoint(turned * new Vector3(-grip[0], grip[1] + rig.Lift + rig.HipDrop * 0.6f, grip[2]));
        Vector3 poleR = W(-0.62f, -0.72f, -0.25f + 0.9f * Mathf.Clamp01((grip[0] + 0.28f) / 0.3f)), poleL = W(0.62f, -0.6f, -0.25f + Mathf.Clamp01((0.3f - grip[0] - grip[3] * grip[6]) / 0.3f));
        for (int n = 0; n < 4; n++)
        {
            Grab(right, g, d, poleR, two ? 0.95f : 0.6f); Vector3 off = Fist(right) - g; if (two) { Vector3 l = g + d * grip[6]; Grab(left, l, d, poleL, 0.95f); off += Fist(left) - l; } if (off.magnitude < 0.004f) break; g += off;
        }
        Close(right, 1f); if (two) Close(left, 1f); if (body != null) body.Pauldrons();
        rig.sword.transform.SetPositionAndRotation(g + d * kind.slide, Quaternion.LookRotation(d, -e));   // the blade lies along its +z, the edge toward its -y
    }
    // for LuminarCarry: where he'd hold it, ready; where his fist is; and one hand sent somewhere
    LuminarCarry carry;
    public void Ready(string id, out Vector3 g, out Vector3 d, out Vector3 e) { var r = LuminarSwing.Of(id).rest; Vector3 d0 = new Vector3(r[3], r[4], r[5]), e0 = Vector3.Cross(Vector3.right, d0); if (e0.sqrMagnitude < 0.0001f) e0 = Vector3.forward; d = W(d0.x, d0.y, d0.z).normalized; e = W(e0.x, e0.y, e0.z).normalized; g = transform.TransformPoint(new Vector3(-r[0], r[1] + rig.Lift + rig.HipDrop * 0.6f, r[2])) + d * LuminarSwing.Of(id).slide; }
    public float Second(string id) => LuminarSwing.Of(id).rest[6];
    public bool Has => ready;
    public Vector3 Palm(bool his) => Fist(his ? right : left);
    public void Take(bool his, Vector3 at, Vector3 along, Vector3 pole, float bend, float close) { var a = his ? right : left; Grab(a, at, along, pole, bend); Close(a, close); if (body != null) body.Pauldrons(); }
    void Ease(float[] to, float u) { for (int i = 0; i < 7; i++) grip[i] += (to[i] - grip[i]) * u; }
    void Rest() { if (posed && rig.sword != null) { rig.sword.transform.localPosition = swordAt; rig.sword.transform.localRotation = swordTurn; } posed = false; }

    // the bow in his left fist, the string in his right fingers, where the rig worked out they should be
    void BowHands()
    {
        var bow = knight.Hunt.BowAt; if (bow == null) return; Vector3 g = bow.position, up = bow.up; Grab(left, g, up, W(0.6f, -0.7f, -0.2f), 0.95f); Close(left, 1f); bow.position = Fist(left);
        if (knight.Hunt.Aim > 0.02f) { Vector3 dir = knight.Hunt.AimDirection, side = Vector3.Cross(Vector3.up, dir).normalized; Grab(right, Vector3.Lerp(Fist(right), rig.Nock, knight.Hunt.Aim), up, side * 0.3f - dir + Vector3.up * 0.1f, 0.95f); Close(right, 0.75f); } if (body != null) body.Pauldrons();
    }

    Vector3 Fist(Arm a) => a.hand.position + a.hand.rotation * Quaternion.Inverse(a.rest) * Vector3.Scale(new Vector3(Hollow.x * a.side, Hollow.y, Hollow.z), transform.lossyScale);
    void Grab(Arm a, Vector3 at, Vector3 d, Vector3 pole, float bend) => Bend(a.up, a.low, a.hand, a.rest, a.side, transform, at, d, pole, bend);
    // one hand on it: the middle of the fist to `at`, the weapon through it along d, thumb toward its head. bend: how far his wrist will turn (radians)
    static void Bend(Transform up, Transform low, Transform end, Quaternion rest, float side, Transform man, Vector3 at, Vector3 d, Vector3 pole, float bend)
    {
        Vector3 fore = (at - up.position).normalized, palm = Vector3.Scale(new Vector3(Hollow.x * side, Hollow.y, Hollow.z), man.lossyScale); Quaternion hand = Quaternion.identity;
        for (int i = 0; i < 3; i++)
        {
            Vector3 f = fore - man.up * 0.18f; f = (f - d * Vector3.Dot(f, d)).normalized; float t = Vector3.Angle(fore, f) * Mathf.Deg2Rad; if (t > 0.0001f) f = Vector3.Lerp(fore, f, Mathf.Min(1f, bend / t)).normalized;
            hand = Quaternion.LookRotation((d - f * Vector3.Dot(d, f)).normalized, -f); LuminarRig.Reach(up, low, end, at - hand * palm, pole); fore = (end.position - low.position).normalized;
        }
        end.rotation = hand * rest;
    }
    // the same for a rider or a duellist, on the rig's own joints (the bones you see follow them). Gives where his fist came to: hang the thing there
    public static Vector3 Hold(LuminarRig rig, bool right, Vector3 at, Vector3 d, Vector3 pole, float bend = 0.95f)
    {
        Transform hand = right ? rig.handR : rig.handL; float side = right ? -1f : 1f; Bend(right ? rig.armR : rig.armL, right ? rig.foreR : rig.foreL, hand, Quaternion.identity, side, rig.transform, at, d.normalized, pole, bend);
        return hand.position + hand.rotation * Vector3.Scale(new Vector3(Hollow.x * side, Hollow.y, Hollow.z), rig.transform.lossyScale);
    }
    // and for a villager, on the bones you see (LuminarPike). Gives where his fist came to
    public static Vector3 Bones(LuminarBody body, Transform man, bool right, Vector3 at, Vector3 d, Vector3 pole, float bend = 0.95f)
    {
        string s = right ? "_r" : "_l"; int a = Array.FindIndex(body.bones, b => b != null && b.name == "upperarm" + s), l = Array.FindIndex(body.bones, b => b != null && b.name == "lowerarm" + s), h = Array.FindIndex(body.bones, b => b != null && b.name == "hand" + s); if (a < 0 || l < 0 || h < 0) return at;
        float side = right ? -1f : 1f; Transform hand = body.bones[h]; Quaternion rest = body.offsets[h]; Bend(body.bones[a], body.bones[l], hand, rest, side, man, at, d.normalized, pole, bend); return hand.position + hand.rotation * Quaternion.Inverse(rest) * Vector3.Scale(new Vector3(Hollow.x * side, Hollow.y, Hollow.z), man.lossyScale);
    }
    void Close(Arm a, float u) { if (body != null) body.Fist(a.side < 0f, u); }
}
