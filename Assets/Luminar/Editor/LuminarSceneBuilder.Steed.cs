using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Horses to ride, and a sit / lie point on every bench, chair, settle, pew and bed the villages built.
public static partial class LuminarSceneBuilder
{
    // A gray-box horse (about 1.6 m at the withers, 2.4 m long) with a saddle and an E point to mount it.
    static LuminarSteed MakeSteed(Vector3 at, float yaw, string name, Color coat, List<LuminarUsePoint> points)
    {
        var root = new GameObject(name);
        root.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.7f; cc.radius = 0.55f; cc.center = new Vector3(0, 0.85f, 0); cc.stepOffset = 0.45f;
        Material hide = Mat("Steed Coat " + name, coat);
        Material dark = Mat("Steed Mane", new Color(0.16f, 0.11f, 0.08f));
        Material leather = Mat("Steed Saddle", new Color(0.42f, 0.24f, 0.12f));
        Material cloth = Mat("Knight Cape", new Color(0.19f, 0.24f, 0.42f));
        Transform t = root.transform;
        Trim(t, "Barrel", new Vector3(0, 1.22f, 0), new Vector3(0.62f, 0.7f, 1.75f), hide);
        Trim(t, "Neck", new Vector3(0, 1.62f, 0.95f), new Vector3(0.34f, 0.75f, 0.42f), hide).transform.localRotation = Quaternion.Euler(-35, 0, 0);
        Trim(t, "Head", new Vector3(0, 1.92f, 1.35f), new Vector3(0.28f, 0.3f, 0.62f), hide).transform.localRotation = Quaternion.Euler(30, 0, 0);
        Trim(t, "Mane", new Vector3(0, 1.82f, 0.82f), new Vector3(0.08f, 0.62f, 0.42f), dark).transform.localRotation = Quaternion.Euler(-35, 0, 0);
        foreach (int s in new[] { -1, 1 }) Trim(t, "Ear", new Vector3(s * 0.09f, 2.12f, 1.18f), new Vector3(0.06f, 0.14f, 0.06f), hide);
        Trim(t, "Tail", new Vector3(0, 1.15f, -0.98f), new Vector3(0.12f, 0.6f, 0.14f), dark).transform.localRotation = Quaternion.Euler(20, 0, 0);
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                Trim(t, "Leg", new Vector3(sx * 0.2f, 0.45f, sz * 0.68f), new Vector3(0.15f, 0.9f, 0.17f), hide);
                Trim(t, "Hoof", new Vector3(sx * 0.2f, 0.05f, sz * 0.68f), new Vector3(0.18f, 0.1f, 0.2f), dark);
            }
        Trim(t, "Saddle Cloth", new Vector3(0, 1.58f, -0.05f), new Vector3(0.72f, 0.04f, 0.8f), cloth);
        Trim(t, "Saddle", new Vector3(0, 1.62f, -0.05f), new Vector3(0.46f, 0.1f, 0.6f), leather);
        Trim(t, "Pommel", new Vector3(0, 1.72f, 0.22f), new Vector3(0.14f, 0.14f, 0.08f), leather);
        foreach (int s in new[] { -1, 1 }) Trim(t, "Stirrup", new Vector3(s * 0.36f, 1.0f, -0.02f), new Vector3(0.04f, 0.5f, 0.06f), leather);
        var saddle = new GameObject("Saddle Seat").transform;
        saddle.SetParent(t, false);
        saddle.localPosition = new Vector3(0, 1.22f, -0.1f);      // the rider's feet hang to here; his body sits on the saddle
        var steed = root.AddComponent<LuminarSteed>();
        steed.steedName = name; steed.saddle = saddle;
        var mount = new GameObject("Mount");
        mount.transform.SetParent(t, false);
        mount.transform.localPosition = new Vector3(0, 0, 0);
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
}
