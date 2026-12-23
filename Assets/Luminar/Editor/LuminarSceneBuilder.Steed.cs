using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Horses to ride, and a sit / lie point on every bench, chair, settle, pew and bed the villages built.
public static partial class LuminarSceneBuilder
{
    // A jointed horse (about 1.6 m at the withers, 2.4 m long) with a saddle and an E point to mount it; LuminarSteedRig
    // moves its legs (walk, trot, gallop), neck and tail.
    static LuminarSteed MakeSteed(Vector3 at, float yaw, string name, Color coat, List<LuminarUsePoint> points)
    {
        var root = new GameObject(name);
        root.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.7f; cc.radius = 0.55f; cc.center = new Vector3(0, 0.85f, 0); cc.stepOffset = 0.45f;
        Material hide = Matte("Steed Coat " + name, coat);
        Material dark = Matte("Steed Mane", new Color(0.16f, 0.11f, 0.08f));
        Material leather = Matte("Steed Saddle", new Color(0.42f, 0.24f, 0.12f));
        Material cloth = Mat("Knight Cape", new Color(0.19f, 0.24f, 0.42f));
        Material gold = Mat("Knight Gold", new Color(0.83f, 0.66f, 0.29f));
        Material eye = Matte("Rig Dark", new Color(0.08f, 0.07f, 0.07f));
        Material blaze = Matte("Steed Blaze", new Color(0.92f, 0.90f, 0.86f));
        var rig = root.AddComponent<LuminarSteedRig>();

        Transform body = Bone("Body", root.transform, new Vector3(0, 1.22f, 0));
        Bit(body, "Barrel", new Vector3(0, 0, 0), new Vector3(0.62f, 0.66f, 1.6f), hide);
        Bit(body, "Chest", new Vector3(0, 0.02f, 0.72f), new Vector3(0.56f, 0.62f, 0.34f), hide, 0.85f);
        Bit(body, "Rump", new Vector3(0, 0.04f, -0.72f), new Vector3(0.64f, 0.62f, 0.4f), hide, 0.9f);
        Bit(body, "Belly", new Vector3(0, -0.3f, 0), new Vector3(0.5f, 0.12f, 1.2f), hide);
        Transform neck = Bone("Neck", body, new Vector3(0, 0.2f, 0.72f));
        Bit(neck, "Neck", new Vector3(0, 0.32f, 0), new Vector3(0.3f, 0.7f, 0.42f), hide, 1.3f);
        Bit(neck, "Mane", new Vector3(0, 0.34f, -0.2f), new Vector3(0.08f, 0.7f, 0.1f), dark);
        Transform head = Bone("Head", neck, new Vector3(0, 0.64f, 0));
        Bit(head, "Head", new Vector3(0, 0f, 0.2f), new Vector3(0.24f, 0.26f, 0.56f), hide, 1f, new Vector3(0, 0, 0));
        Bit(head, "Muzzle", new Vector3(0, -0.02f, 0.47f), new Vector3(0.2f, 0.2f, 0.12f), hide);
        Bit(head, "Blaze", new Vector3(0, 0.131f, 0.25f), new Vector3(0.06f, 0.01f, 0.4f), blaze);
        foreach (int s in new[] { -1, 1 })
        {
            Bit(head, "Ear", new Vector3(s * 0.08f, 0.17f, -0.03f), new Vector3(0.05f, 0.14f, 0.05f), hide, 0.6f);
            Bit(head, "Eye", new Vector3(s * 0.122f, 0.05f, 0.1f), new Vector3(0.01f, 0.05f, 0.06f), eye);
        }
        Bit(head, "Bridle", new Vector3(0, 0f, 0.36f), new Vector3(0.25f, 0.27f, 0.03f), leather);
        Transform tail = Bone("Tail", body, new Vector3(0, 0.2f, -0.9f));
        Bit(tail, "Tail", new Vector3(0, -0.32f, -0.03f), new Vector3(0.13f, 0.66f, 0.14f), dark, 0.6f);
        // legs: front left, front right, back left, back right
        Vector3[] hipAt = { new Vector3(-0.19f, -0.12f, 0.64f), new Vector3(0.19f, -0.12f, 0.64f), new Vector3(-0.2f, -0.1f, -0.64f), new Vector3(0.2f, -0.1f, -0.64f) };
        for (int i = 0; i < 4; i++)
        {
            bool back = i >= 2;
            Transform up = Bone(back ? "Hind Leg" : "Fore Leg", body, hipAt[i]);
            Bit(up, "Upper Leg", new Vector3(0, -0.25f, 0), back ? new Vector3(0.2f, 0.54f, 0.27f) : new Vector3(0.16f, 0.52f, 0.2f), hide, 0.65f);
            Transform low = Bone("Lower Leg", up, new Vector3(0, -0.52f, 0));
            Bit(low, "Cannon", new Vector3(0, -0.22f, 0), new Vector3(0.1f, 0.44f, 0.11f), hide, 0.9f);
            Bit(low, "Fetlock", new Vector3(0, -0.42f, 0.01f), new Vector3(0.12f, 0.08f, 0.12f), i % 2 == 0 ? blaze : hide);
            Bit(low, "Hoof", new Vector3(0, -0.5f, 0.02f), new Vector3(0.14f, 0.09f, 0.16f), dark, 1.1f);
            rig.upper[i] = up; rig.lower[i] = low;
        }
        // tack
        Bit(body, "Saddle Cloth", new Vector3(0, 0.335f, -0.05f), new Vector3(0.7f, 0.04f, 0.78f), cloth);
        Bit(body, "Saddle Cloth Trim", new Vector3(0, 0.33f, -0.05f), new Vector3(0.74f, 0.03f, 0.82f), gold);
        Bit(body, "Saddle", new Vector3(0, 0.38f, -0.05f), new Vector3(0.44f, 0.09f, 0.58f), leather);
        Bit(body, "Pommel", new Vector3(0, 0.46f, 0.2f), new Vector3(0.14f, 0.12f, 0.08f), leather);
        Bit(body, "Cantle", new Vector3(0, 0.45f, -0.3f), new Vector3(0.3f, 0.1f, 0.06f), leather);
        foreach (int s in new[] { -1, 1 })
        {
            Bit(body, "Stirrup Leather", new Vector3(s * 0.34f, 0.05f, -0.02f), new Vector3(0.03f, 0.6f, 0.05f), leather);
            Bit(body, "Stirrup", new Vector3(s * 0.36f, -0.26f, -0.02f), new Vector3(0.05f, 0.05f, 0.12f), Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f)));
        }
        rig.body = body; rig.neck = neck; rig.head = head; rig.tail = tail;

        var saddle = Bone("Saddle Seat", body, new Vector3(0, 0f, -0.1f));   // the rider's feet hang to here; the rig sits him on the saddle
        var steed = root.AddComponent<LuminarSteed>();
        steed.steedName = name; steed.saddle = saddle;
        var mount = new GameObject("Mount");
        mount.transform.SetParent(root.transform, false);
        var p = mount.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Mount; p.label = name; p.steed = steed; p.reach = 2.4f;
        points.Add(p);
        return steed;
    }

    // every seat and bed under a root: an E point on top of it (sit facing back the way you came; lie along the bed)
    static void AddSeats(Transform root, List<LuminarUsePoint> points)
    {
        var sitNames = new HashSet<string> { "Bench Seat", "Chair Seat", "Settle", "Pew Seat", "Stool", "Bench" };
        var lieNames = new HashSet<string> { "Bed Frame", "Bed" };
        int seats = 0, beds = 0;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            string n = r.gameObject.name;
            bool sit = sitNames.Contains(n), lie = lieNames.Contains(n);
            if (!sit && !lie) continue;
            Bounds b = r.bounds;
            var go = new GameObject(lie ? "Lie Here" : "Sit Here");
            go.transform.SetParent(r.transform.parent, true);
            go.transform.position = new Vector3(b.center.x, b.max.y + (lie ? 0.08f : 0.02f), b.center.z);
            var p = go.AddComponent<LuminarUsePoint>();
            p.action = lie ? LuminarUsePoint.ActionKind.Lie : LuminarUsePoint.ActionKind.Sit;
            p.label = lie ? "the bed" : n.StartsWith("Pew") ? "the pew" : n.StartsWith("Chair") ? "the chair" : n.StartsWith("Settle") ? "the settle" : "the bench";
            p.reach = lie ? 1.9f : 1.5f;
            if (lie)
            {
                // lengthwise along the bed's longer side, head toward whichever end is nearer a wall (the pillow end is good enough unknown)
                Vector3 len = r.transform.lossyScale;
                Vector3 axis = len.z >= len.x ? r.transform.forward : r.transform.right;
                axis.y = 0f;
                p.seatYaw = Quaternion.LookRotation(axis.normalized).eulerAngles.y;
                beds++;
            }
            else seats++;
            points.Add(p);
        }
        Debug.Log($"[Luminar] {seats} seats and {beds} beds can be sat and lain on (E).");
    }

    // something to pick up (E), set down (E) and throw (strike): a pot breaks and gives up what's inside; a crate is heavy
    static LuminarCarryable MakeCarryable(Transform parent, Vector3 at, string label, bool heavy, Material m, List<LuminarUsePoint> points,
                                          int gold = 0, bool potion = false)
    {
        GameObject go = GameObject.CreatePrimitive(heavy ? PrimitiveType.Cube : PrimitiveType.Cylinder);
        go.name = label;
        go.transform.SetParent(parent, false);
        Vector3 size = heavy ? new Vector3(0.75f, 0.75f, 0.75f) : new Vector3(0.42f, 0.25f, 0.42f);   // a cylinder primitive is 2 tall
        go.transform.position = at + Vector3.up * (heavy ? 0.38f : 0.26f);
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!heavy)   // a neck and a rim, so it reads as a pot
        {
            var neck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            neck.name = "Neck"; neck.transform.SetParent(go.transform, false);
            neck.transform.localPosition = new Vector3(0, 1.1f, 0); neck.transform.localScale = new Vector3(0.6f, 0.25f, 0.6f);
            neck.GetComponent<Renderer>().sharedMaterial = m;
            Object.DestroyImmediate(neck.GetComponent<Collider>());
        }
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = heavy ? 30f : 2f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var item = go.AddComponent<LuminarCarryable>();
        item.itemName = label; item.heavy = heavy; item.breakable = !heavy; item.giveGold = gold; item.givePotion = potion;
        var pt = new GameObject("Pick Up");
        pt.transform.SetParent(go.transform, false);
        var p = pt.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.PickUp; p.label = "the " + label; p.carry = item; p.reach = 1.7f;
        points.Add(p);
        return item;
    }
}
