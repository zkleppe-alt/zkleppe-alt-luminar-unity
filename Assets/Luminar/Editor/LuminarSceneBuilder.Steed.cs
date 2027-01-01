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

    // a bench is sat on across its length; which side of it: the one with the more room before it
    static float OpenSide(Transform bench, Vector3 top)
    {
        Vector3 size = bench.lossyScale, f = Vector3.ProjectOnPlane(size.x >= size.z ? bench.forward : bench.right, Vector3.up).normalized; Physics.SyncTransforms();
        float Room(Vector3 d) => Physics.Raycast(top + Vector3.up * 0.45f, d, out RaycastHit h, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? h.distance : 6f; return Quaternion.LookRotation(Room(f) + 0.01f >= Room(-f) ? f : -f).eulerAngles.y;
    }

    // every seat and bed under a root: an E point on top of it (sit facing back the way you came; lie along the bed)
    static void AddSeats(Transform root, List<LuminarUsePoint> points)
    {
        var sitNames = new HashSet<string> { "Bench Seat", "Chair Seat", "Settle", "Pew Seat", "Stool", "Bench" };
        var lieNames = new HashSet<string> { "Bed Frame", "Bed", "Bunk" };
        int seats = 0, beds = 0; var sitters = new List<Transform>(); foreach (var g in root.GetComponentsInChildren<LuminarRig>(true)) if (g.pose == LuminarRig.Pose.Sit) sitters.Add(g.transform);
        foreach (Transform r in root.GetComponentsInChildren<Transform>(true))   // (by the piece, not by what draws it: a painted one is drawn by its house)
        {
            string n = r.name;
            bool sit = sitNames.Contains(n), lie = lieNames.Contains(n);
            if (!sit && !lie) continue; if (n == "Bunk" && r.localPosition.y % 5f > 1f) continue; if (lie && r.parent != null && (r.parent.name.Contains("Garden") || r.parent.name.Contains("Peas"))) continue;   // (a bed of peas isn't for lying in)
            var drawn = r.GetComponent<Renderer>(); Bounds b; if (drawn != null && r.GetComponent<MeshFilter>() != null) b = drawn.bounds; else { if (r.GetComponent<Collider>() == null && r.lossyScale == Vector3.one) continue; Vector3 z = r.lossyScale, x9 = r.right * z.x, y9 = r.up * z.y, z9 = r.forward * z.z; b = new Bounds(r.position, new Vector3(Mathf.Abs(x9.x) + Mathf.Abs(y9.x) + Mathf.Abs(z9.x), Mathf.Abs(x9.y) + Mathf.Abs(y9.y) + Mathf.Abs(z9.y), Mathf.Abs(x9.z) + Mathf.Abs(y9.z) + Mathf.Abs(z9.z))); }
            if (n == "Bed") { bool made = false; if (r.parent != null) foreach (Transform o in r.parent) if (o.name.Contains("Pillow")) made = true; if (!made) continue; }   // a sown bed in a field
            // a long bench or a pew has a place to sit every little way along it
            Vector3 size = r.lossyScale; int places = sit && size.x > 1.9f ? Mathf.Clamp(Mathf.FloorToInt(size.x / 0.85f), 2, 6) : 1; for (int k = 0; k < places; k++) {
            var go = new GameObject(lie ? "Lie Here" : "Sit Here");
            go.transform.SetParent(r.transform.parent, true);
            go.transform.position = new Vector3(b.center.x, b.max.y + (lie ? 0.08f : 0.02f), b.center.z) + r.transform.right * (places == 1 ? 0f : ((k + 0.5f) / places - 0.5f) * (size.x - 0.2f));
            if (sit && places == 1 && size.x >= 1.5f) foreach (var who in sitters) { Vector3 d = who.position - b.center; if (Mathf.Abs(d.y) < 1f && new Vector2(d.x, d.z).magnitude < 1f) { go.transform.position -= r.transform.right * (Mathf.Sign(Vector3.Dot(d, r.transform.right)) * (size.x / 2 - 0.4f)); break; } }   // someone at one end of it: the other end is his
            if (sit && places > 1) { bool taken = false; foreach (var who in sitters) { Vector3 d = who.position - go.transform.position; if (Mathf.Abs(d.y) < 1f && new Vector2(d.x, d.z).magnitude < 0.55f) taken = true; } if (taken) { Object.DestroyImmediate(go); continue; } }   // someone is sitting there
            var p = go.AddComponent<LuminarUsePoint>();
            p.action = lie ? LuminarUsePoint.ActionKind.Lie : LuminarUsePoint.ActionKind.Sit;
            p.label = lie ? "the bed" : n.StartsWith("Pew") ? "the pew" : n.StartsWith("Chair") ? "the chair" : n.StartsWith("Settle") ? "the settle" : n == "Stool" ? "the stool" : "the bench";
            p.reach = lie ? 1.9f : 1.5f;
            // what sort of seat it is, and where its top really is now it's painted (the settle's block is as high as its back; cushions stand a little proud)
            p.seatKind = lie ? LuminarSeat.Bed : n.StartsWith("Pew") ? LuminarSeat.Pew : n == "Settle" ? LuminarSeat.Settle : n == "Stool" ? LuminarSeat.Stool : !n.StartsWith("Chair") ? LuminarSeat.Bench : drawn == null && r.parent != null && !r.parent.name.Contains("Inn") && Mathf.Abs(Mathf.DeltaAngle(r.localEulerAngles.y, 225f)) < 1f ? LuminarSeat.Armchair : LuminarSeat.Chair;
            if (n == "Settle") { p.seatYaw = (r.parent == null ? 0f : r.parent.eulerAngles.y) + (r.localPosition.z < 0f ? 0f : 180f); if (drawn == null) go.transform.position = new Vector3(go.transform.position.x, b.min.y + 0.355f * 1.75f / Its("settle").aspect + 0.01f, go.transform.position.z); }
            else if (p.seatKind == LuminarSeat.Armchair) go.transform.position += Quaternion.Euler(0, r.eulerAngles.y, 0) * new Vector3(0f, -0.03f, 0.05f) + r.parent.TransformVector(new Vector3(0.18f, 0f, 0.12f)); else if (n == "Chair Seat" && drawn == null) go.transform.position += Vector3.up * 0.02f;
            if (n == "Bunk" && drawn == null) go.transform.position += Vector3.up * 0.27f;   // (his mattress is thicker than the block was)
            if (lie)
            {
                // lengthwise along the bed's longer side, head toward whichever end is nearer a wall (the pillow end is good enough unknown)
                Vector3 len = r.transform.lossyScale;
                Vector3 axis = len.z >= len.x ? r.transform.forward : r.transform.right; p.seatHalf = Mathf.Min(len.x, len.z) * 0.5f;
                float best9 = float.MaxValue; Transform pillow = null; if (r.parent != null) foreach (Transform o in r.parent) if (o.name.Contains("Pillow") || o.name == "Headboard") { float d9 = (o.position - r.position).sqrMagnitude; if (d9 < best9 && d9 < 4f) { best9 = d9; pillow = o; } }
                if (pillow != null ? Vector3.Dot(pillow.position - r.position, axis) < 0f : n == "Bed Frame") axis = -axis;   // his head to the pillow: a bed frame's is always at its back end, though the painted bed has taken the block itself away
                axis.y = 0f;
                p.seatYaw = Quaternion.LookRotation(axis.normalized).eulerAngles.y;
                beds++;
            }
            else { seats++; if (n != "Settle" && n != "Bench") p.seatYaw = r.transform.eulerAngles.y + (n == "Pew Seat" ? 180f : 0f); }   // facing the table, the bar or the altar
            if (n == "Bench") p.seatYaw = OpenSide(r, go.transform.position);   // (left to face the way he'd come, he sat along it when he came from its end: Zak, Dec 31)
            if (n == "Bench Seat" && r.parent != null && r.parent.Find("Lamp Post") != null)   // the square's: they stand with their backs to its edge, and he sits looking in. The two at the front are the ones with backs to lean on
            { p.seatYaw = Quaternion.LookRotation(Vector3.ProjectOnPlane(r.parent.right * -Mathf.Sign(r.localPosition.x), Vector3.up)).eulerAngles.y; if (drawn == null && r.localPosition.z >= 0f) { p.seatKind = LuminarSeat.Settle; go.transform.position += Quaternion.Euler(0, p.seatYaw, 0) * Vector3.forward * 0.03f; } }
            points.Add(p); }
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

    // ---------- puzzle things: torches, braziers, lambs, wheels, skulls, crosses, and the sockets they go in ----------

    // a carryable built from boxes: the first box carries the collider; the rest are looks
    static LuminarCarryable MakeItem(Transform parent, Vector3 at, string label, string kind, bool heavy, float mass,
                                     List<LuminarUsePoint> points, params (Vector3 pos, Vector3 size, Material m)[] boxes)
    {
        var root = new GameObject(label);
        root.transform.SetParent(parent, false);
        root.transform.position = at;
        for (int i = 0; i < boxes.Length; i++)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = i == 0 ? "Body" : "Part";
            b.transform.SetParent(root.transform, false);
            b.transform.localPosition = boxes[i].pos; b.transform.localScale = boxes[i].size;
            b.GetComponent<Renderer>().sharedMaterial = boxes[i].m;
            if (i > 0) Object.DestroyImmediate(b.GetComponent<Collider>());
        }
        var rb = root.AddComponent<Rigidbody>();
        rb.mass = mass; rb.interpolation = RigidbodyInterpolation.Interpolate;
        var item = root.AddComponent<LuminarCarryable>();
        item.itemName = label; item.kind = kind; item.heavy = heavy; item.breakable = false;
        var pt = new GameObject("Pick Up");
        pt.transform.SetParent(root.transform, false);
        var p = pt.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.PickUp; p.label = "the " + label; p.carry = item; p.reach = 1.7f;
        points.Add(p);
        return item;
    }

    static GameObject Flame(Transform parent, Vector3 local, float size, float range)
    {
        var f = new GameObject("Flame");
        f.transform.SetParent(parent, false);
        f.transform.localPosition = local;
        var core = GameObject.CreatePrimitive(PrimitiveType.Cube);
        core.name = "Fire"; core.transform.SetParent(f.transform, false);
        core.transform.localScale = new Vector3(size, size * 1.6f, size); core.transform.localRotation = Quaternion.Euler(0, 45, 0);
        core.GetComponent<Renderer>().sharedMaterial = Glow("Yard Fire", new Color(1f, 0.55f, 0.18f), 3f);
        Object.DestroyImmediate(core.GetComponent<Collider>());
        var tip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tip.name = "Fire Tip"; tip.transform.SetParent(f.transform, false);
        tip.transform.localPosition = new Vector3(0, size * 1.1f, 0); tip.transform.localScale = new Vector3(size * 0.55f, size * 0.9f, size * 0.55f);
        tip.GetComponent<Renderer>().sharedMaterial = Glow("Yard Fire Tip", new Color(1f, 0.85f, 0.35f), 3f);
        Object.DestroyImmediate(tip.GetComponent<Collider>());
        var light = new GameObject("Fire Light").AddComponent<Light>();
        light.transform.SetParent(f.transform, false); light.transform.localPosition = Vector3.up * size;
        light.type = LightType.Point; light.range = range; light.intensity = 2.2f; light.color = new Color(1f, 0.7f, 0.4f); light.shadows = LightShadows.None;
        return f;
    }

    static LuminarCarryable MakeTorch(Transform parent, Vector3 at, bool lit, List<LuminarUsePoint> points)
    {
        Material wood = Matte("Look Timber", WarmTimber), pitch = Matte("Torch Pitch", new Color(0.18f, 0.13f, 0.10f));
        var t = MakeItem(parent, at + Vector3.up * 0.06f, "torch", "torch", false, 1f, points,
            (new Vector3(0, 0, 0), new Vector3(0.07f, 0.7f, 0.07f), wood), (new Vector3(0, 0.38f, 0), new Vector3(0.12f, 0.14f, 0.12f), pitch));
        t.transform.rotation = Quaternion.Euler(0, 0, 90);           // lying on the ground; it stands up in his hands
        t.flame = Flame(t.transform, new Vector3(0, 0.5f, 0), 0.12f, 7f);
        t.lit = lit; t.flame.SetActive(lit);
        return t;
    }

    static LuminarBrazier MakeBrazier(Transform parent, Vector3 at, bool lit, float burnSeconds, string label, List<LuminarUsePoint> points)
    {
        Material iron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f)), coal = Matte("Torch Pitch", new Color(0.18f, 0.13f, 0.10f));
        var root = new GameObject(label);
        root.transform.SetParent(parent, false); root.transform.position = at;
        Solid("Brazier Stand", root.transform, at + Vector3.up * 0.45f, new Vector3(0.16f, 0.9f, 0.16f), Quaternion.identity, iron);
        Solid("Brazier Bowl", root.transform, at + Vector3.up * 0.98f, new Vector3(0.6f, 0.18f, 0.6f), Quaternion.Euler(0, 45, 0), iron);
        Solid("Brazier Coals", root.transform, at + Vector3.up * 1.08f, new Vector3(0.44f, 0.06f, 0.44f), Quaternion.identity, coal).GetComponent<Collider>().enabled = false;
        var b = root.AddComponent<LuminarBrazier>();
        b.flame = Flame(root.transform, new Vector3(0, 1.2f, 0), 0.22f, 9f);
        b.lit = lit; b.burnSeconds = burnSeconds; b.flame.SetActive(lit);
        var pt = new GameObject("Light Point"); pt.transform.SetParent(root.transform, false);
        var p = pt.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Light; p.label = label; p.brazier = b; p.reach = 1.8f;
        points.Add(p);
        return b;
    }

    // a socket: E puts what you're holding there (and takes it out again unless it locks once right)
    static LuminarSocket MakeSocket(Transform parent, Vector3 snapAt, Quaternion facing, string wants, string label, List<LuminarUsePoint> points, float reach = 1.8f)
    {
        var root = new GameObject("Socket (" + wants + ")");
        root.transform.SetParent(parent, false);
        root.transform.SetPositionAndRotation(snapAt, facing);
        var sock = root.AddComponent<LuminarSocket>();
        sock.wants = wants; sock.snap = root.transform;
        var put = new GameObject("Put Here"); put.transform.SetParent(root.transform, false);
        var p = put.AddComponent<LuminarUsePoint>();
        p.action = LuminarUsePoint.ActionKind.Place; p.label = label; p.socket = sock; p.reach = reach;
        var take = new GameObject("Take Out"); take.transform.SetParent(root.transform, false);
        var q = take.AddComponent<LuminarUsePoint>();
        q.action = LuminarUsePoint.ActionKind.Take; q.label = label; q.socket = sock; q.reach = reach;
        points.Add(p); points.Add(q);
        return sock;
    }

    static LuminarCarryable MakeSkull(Transform parent, Vector3 at, List<LuminarUsePoint> points)
    {
        Material bone = Matte("Yard Bone", new Color(0.86f, 0.82f, 0.70f)), dark = Matte("Rig Dark", new Color(0.08f, 0.07f, 0.07f));
        return MakeItem(parent, at + Vector3.up * 0.13f, "skull", "skull", false, 1.5f, points,
            (Vector3.zero, new Vector3(0.22f, 0.22f, 0.25f), bone), (new Vector3(0, -0.12f, 0.04f), new Vector3(0.15f, 0.06f, 0.14f), bone),
            (new Vector3(-0.05f, 0.01f, 0.126f), new Vector3(0.06f, 0.06f, 0.01f), dark), (new Vector3(0.05f, 0.01f, 0.126f), new Vector3(0.06f, 0.06f, 0.01f), dark));
    }

    static LuminarCarryable MakeCross(Transform parent, Vector3 at, string colourName, Color colour, List<LuminarUsePoint> points)
    {
        Material m = Mat("Yard Cross " + colourName, colour);
        return MakeItem(parent, at + Vector3.up * 0.2f, colourName + " cross", "cross-" + colourName, false, 1f, points,
            (Vector3.zero, new Vector3(0.08f, 0.4f, 0.06f), m), (new Vector3(0, 0.07f, 0), new Vector3(0.28f, 0.08f, 0.06f), m));
    }

    static LuminarCarryable MakeWheel(Transform parent, Vector3 at, List<LuminarUsePoint> points)
    {
        Material wood = Matte("Look Timber", WarmTimber), iron = Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f));
        var w = MakeItem(parent, at + Vector3.up * 0.47f, "cart wheel", "wheel", true, 15f, points,
            (Vector3.zero, new Vector3(0.12f, 0.9f, 0.9f), wood), (Vector3.zero, new Vector3(0.14f, 0.95f, 0.18f), iron),
            (Vector3.zero, new Vector3(0.14f, 0.18f, 0.95f), iron), (Vector3.zero, new Vector3(0.2f, 0.22f, 0.22f), iron));
        return w;
    }

    static LuminarCarryable MakeLamb(Transform parent, Vector3 at, List<LuminarUsePoint> points)
    {
        Material wool = Matte("Yard Wool", new Color(0.93f, 0.92f, 0.86f)), face = Matte("Yard Lamb Face", new Color(0.22f, 0.18f, 0.16f));
        var l = MakeItem(parent, at + Vector3.up * 0.32f, "lost lamb", "sheep", false, 6f, points,
            (Vector3.zero, new Vector3(0.42f, 0.34f, 0.62f), wool), (new Vector3(0, 0.12f, 0.36f), new Vector3(0.17f, 0.18f, 0.2f), face),
            (new Vector3(-0.12f, -0.24f, 0.2f), new Vector3(0.06f, 0.18f, 0.06f), face), (new Vector3(0.12f, -0.24f, 0.2f), new Vector3(0.06f, 0.18f, 0.06f), face),
            (new Vector3(-0.12f, -0.24f, -0.2f), new Vector3(0.06f, 0.18f, 0.06f), face), (new Vector3(0.12f, -0.24f, -0.2f), new Vector3(0.06f, 0.18f, 0.06f), face));
        l.noThrow = true;
        l.gameObject.AddComponent<LuminarSheep>();
        return l;
    }
}
