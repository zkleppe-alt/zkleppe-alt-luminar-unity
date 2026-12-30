using UnityEngine;
using UnityEngine.InputSystem;

// A drink in his hand: ordered at an inn's bar or dipped from a well. He carries the mug about, sits down with it if he likes, and sips
// (J, click or X); the last sip does him a little good and he sets the mug by. Drawing up his guard, climbing, swimming or riding puts it down.
public sealed class LuminarMug : MonoBehaviour
{
    public sealed class Drink { public string id, name, good, where; public int price, heal, sips; public Color colour; }
    public static readonly Drink[] Bar =
    {
        new Drink { id = "water", name = "Well water", price = 0, heal = 4, sips = 3, colour = new Color(0.62f, 0.80f, 0.86f), good = "Cold and clean." },
        new Drink { id = "milk", name = "Fresh milk", price = 1, heal = 8, sips = 3, colour = new Color(0.96f, 0.94f, 0.88f), good = "Still warm from the morning." },
        new Drink { id = "cider", name = "Apple cider", price = 2, heal = 10, sips = 4, colour = new Color(0.80f, 0.52f, 0.18f), good = "Sweet, and sharp at the end of it." },
        new Drink { id = "honeymilk", name = "Honey-milk", price = 3, heal = 14, sips = 4, colour = new Color(0.95f, 0.84f, 0.58f), good = "Like something your mother made." },
    };
    public static readonly Drink Well = new Drink { id = "well", name = "Cold water", heal = 4, sips = 2, colour = new Color(0.62f, 0.80f, 0.86f), good = "So cold it makes your teeth ache." };

    LuminarKnight knight; Transform mug, level; Drink drink; int left; float sip = -1f, putBy = -1f, up;
    public bool InHand => drink != null;

    public static LuminarMug Of(LuminarKnight k) { var m = k.GetComponent<LuminarMug>(); if (m == null) { m = k.gameObject.AddComponent<LuminarMug>(); m.knight = k; } k.Mug = m; return m; }

    public void Take(Drink d)
    {
        PutBy(); drink = d; left = d.sips; sip = putBy = -1f; up = 0f; mug = Build(d, out level); knight.Hint($"{d.name}. J / click / X to sip · sit down with it (E at a seat, Z on the ground)"); LuminarHuntSound.Play("water", 0.25f);
    }
    public void PutBy() { drink = null; if (mug != null) Destroy(mug.gameObject); mug = null; }

    void Update()
    {
        if (drink == null) return; var mv = knight.Move;
        bool may = mv == LuminarKnight.Moves.Free || mv == LuminarKnight.Moves.Sit; if (!may || knight.Guarding || knight.RollT >= 0f || knight.Carrying || !knight.Health.Alive || (knight.Hunt != null && knight.Hunt.Out)) { PutBy(); return; }
        if (putBy >= 0f) { putBy += Time.deltaTime; if (putBy > 0.7f) PutBy(); return; }
        if (sip >= 0f)
        {
            float was = sip; sip += Time.deltaTime; if (was < 0.75f && sip >= 0.75f) { left--; if (level != null) { var p = level.localPosition; p.y = Mathf.Lerp(-0.045f, 0.045f, left / (float)drink.sips); level.localPosition = p; } LuminarHuntSound.Play("water", 0.12f); }
            if (sip < 1.7f) return; sip = -1f; if (left > 0) return;
            int got = knight.Health.Heal(drink.heal); if (got > 0) LuminarFx.Pop(knight.gameObject, $"+{got}", LuminarFx.Heal, false); LuminarJournal.Toast(drink.good); putBy = 0f; return;
        }
        if (LuminarMenu.IsOpen || LuminarShop.IsOpen || (knight.interactions != null && knight.interactions.ControlsLocked)) return;
        var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
        if ((k != null && k.jKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame) || (g != null && (g.buttonWest.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame))) sip = 0f;
    }

    // his arm, worked out after the rest of him has settled (LuminarRig calls this last)
    public void Arm(LuminarRig rig)
    {
        if (mug == null) return; Transform t = transform; float want = sip < 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(sip / 0.5f)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((sip - 1.15f) / 0.5f))); up = want;
        Vector3 neck = (rig.armL.position + rig.armR.position) * 0.5f, fwd = rig.chest.forward, side = t.right, rest = neck + fwd * 0.34f + side * 0.20f + Vector3.down * 0.30f, mouth = neck + fwd * 0.25f + side * 0.13f + Vector3.up * 0.07f;
        Vector3 at = Vector3.Lerp(rest, mouth, up) + fwd * (0.06f * Mathf.Sin(Mathf.PI * up)); LuminarRig.Reach(rig.armR, rig.foreR, rig.handR, at, side * 0.8f + Vector3.down * 0.7f - fwd * 0.2f);
        Vector3 palm = (rig.handR.position - rig.foreR.position).normalized * 0.095f;   // his hand joint is the wrist: the mug is in his fist
        mug.SetPositionAndRotation(rig.handR.position + palm + fwd * 0.035f, Quaternion.AngleAxis(-62f * up, side) * Quaternion.Euler(0f, t.eulerAngles.y, 0f));
    }

    static Transform Build(Drink d, out Transform level)
    {
        var root = new GameObject("Mug").transform; bool dipper = d.id == "well"; Color wood = new Color(0.50f, 0.33f, 0.18f), iron = new Color(0.33f, 0.33f, 0.35f);
        Transform Bit(PrimitiveType k, string n, Vector3 at, Vector3 size, Color c, Vector3 rot = default)
        { var go = GameObject.CreatePrimitive(k); go.name = n; Destroy(go.GetComponent<Collider>()); go.transform.SetParent(root, false); go.transform.localPosition = at; go.transform.localScale = size; go.transform.localEulerAngles = rot; go.GetComponent<Renderer>().sharedMaterial = LuminarCompanionBody.M(c); return go.transform; }
        Bit(PrimitiveType.Cylinder, "Mug Side", Vector3.zero, new Vector3(0.115f, 0.065f, 0.115f), wood);
        level = Bit(PrimitiveType.Cylinder, "Drink", new Vector3(0f, 0.045f, 0f), new Vector3(0.098f, 0.022f, 0.098f), d.colour);
        foreach (float y in new[] { -0.042f, 0.036f }) Bit(PrimitiveType.Cylinder, "Mug Hoop", new Vector3(0f, y, 0f), new Vector3(0.121f, 0.008f, 0.121f), iron);
        if (dipper) Bit(PrimitiveType.Cube, "Dipper Handle", new Vector3(0f, 0.03f, -0.17f), new Vector3(0.022f, 0.016f, 0.26f), wood);
        else { Bit(PrimitiveType.Cube, "Mug Handle", new Vector3(0.082f, 0f, 0f), new Vector3(0.016f, 0.075f, 0.02f), wood); foreach (int s in new[] { -1, 1 }) Bit(PrimitiveType.Cube, "Mug Handle", new Vector3(0.068f, s * 0.034f, 0f), new Vector3(0.036f, 0.014f, 0.02f), wood); }
        return root;
    }
    void OnDisable() => PutBy();
}
