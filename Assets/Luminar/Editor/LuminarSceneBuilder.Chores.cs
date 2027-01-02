using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Hearthvale's chores, done for the folk who live there, every day: the knight serves.
//   Bess: sweep the inn's floor.  Martha: split wood for her ovens.  Keturah: weed the peas.
//   Hannah the goatherd: carry water from the well to the goats' trough.  Grandmother Lois: hang out the washing.
//   Farmer Eli: gather the eggs.  The notice board on the square lists them.
public static partial class LuminarSceneBuilder
{
    static void AddChores(Transform village, List<LuminarUsePoint> points)
    {
        Transform Find(string name, Vector3? near = null)
        {
            Transform best = null; float bestD = float.MaxValue;
            foreach (Transform c in village)
                if (c.name == name)
                {
                    float d = near.HasValue ? (c.position - near.Value).sqrMagnitude : 0f;
                    if (d < bestD) { bestD = d; best = c; }
                }
            return best;
        }
        GameObject Prop(Transform frame, string name, Vector3 local, Vector3 size, Material m, float yaw = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(frame, false);
            go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        LuminarChore Chore(Transform frame, string id, string title, string owner, LuminarChore.Kind kind, int gold, string thanks)
        {
            var c = new GameObject("Chore: " + title).AddComponent<LuminarChore>();
            c.transform.SetParent(frame, false);
            c.id = id; c.title = title; c.owner = owner; c.kind = kind; c.gold = gold; c.thanks = thanks;
            return c;
        }
        // one part of a chore: a spot to do it at, what goes when it's done and what appears
        LuminarChore.Part Part(LuminarChore chore, int index, Transform frame, Vector3 local, string label, GameObject[] hide, GameObject[] show, float reach = 1.6f)
        {
            var spot = new GameObject("Chore Part").transform;
            spot.SetParent(frame, false); spot.localPosition = local;
            var p = spot.gameObject.AddComponent<LuminarUsePoint>();
            p.action = LuminarUsePoint.ActionKind.Chore; p.chore = chore; p.part = index; p.label = label; p.reach = reach;
            points.Add(p);
            return new LuminarChore.Part { spot = spot, hideWhenDone = hide, showWhenDone = show };
        }

        Material dust = Matte("Chore Dust", new Color(0.36f, 0.30f, 0.24f));
        Material weedM = Matte("Chore Weed", new Color(0.22f, 0.36f, 0.12f));
        Material logM = Matte("Village Log", new Color(0.50f, 0.36f, 0.22f));
        Material split = Matte("Chore Split Wood", new Color(0.74f, 0.60f, 0.40f));
        Material eggM = Matte("Chore Egg", new Color(0.95f, 0.92f, 0.84f));
        Material cloth = Matte("Village Cloth", new Color(0.92f, 0.90f, 0.84f));
        int n = 0;

        // Bess: the inn's floor
        Transform inn = Find("Hearth & Home Inn");
        if (inn != null)
        {
            var c = Chore(inn, "inn-sweep", "swept the inn's floor", "Bess the innkeeper", LuminarChore.Kind.Sweep, 6, "Bless you, knight. I've been on my feet since cockcrow.");
            Vector3[] at = { new Vector3(-4.5f, 0.03f, 3.2f), new Vector3(-1.5f, 0.03f, 1.0f), new Vector3(3.5f, 0.03f, 3.4f), new Vector3(5.0f, 0.03f, -2.6f), new Vector3(-2.5f, 0.03f, -3.0f) };
            var parts = new List<LuminarChore.Part>();
            for (int i = 0; i < at.Length; i++) parts.Add(Part(c, i, inn, at[i], "the dust", new[] { Prop(inn, "Dust", at[i], new Vector3(0.9f, 0.01f, 0.7f), dust, i * 37f) }, null));
            c.parts = parts.ToArray(); n++;
        }

        // Martha: wood split for her ovens (the woodpile by her bakehouse)
        Transform bake = Find("Martha's Bakehouse");
        Transform pile = Find("Woodpile", bake != null ? bake.position : (Vector3?)null);
        if (pile != null)
        {
            var c = Chore(pile, "wood-split", "split wood for Martha's ovens", "Martha", LuminarChore.Kind.Chop, 5, "There, the ovens'll be roaring by matins. Come by for a loaf, knight.");
            Vector3[] rounds = { new Vector3(2.8f, 0.25f, 1.4f), new Vector3(1.3f, 0.25f, 1.5f), new Vector3(3.0f, 0.25f, -0.3f), new Vector3(2.6f, 0.25f, 2.3f) };
            var parts = new List<LuminarChore.Part>();
            for (int i = 0; i < rounds.Length; i++)
            {
                var round = Prop(pile, "Log Round", rounds[i], new Vector3(0.42f, 0.5f, 0.42f), logM);
                var halves = new[] { Prop(pile, "Split Wood", new Vector3(-1.0f + i * 0.5f, 1.28f, 0.1f), new Vector3(0.34f, 0.2f, 0.95f), split),
                                     Prop(pile, "Split Wood", new Vector3(-0.8f + i * 0.5f, 1.48f, -0.05f), new Vector3(0.34f, 0.2f, 0.95f), split) };
                parts.Add(Part(c, i, pile, rounds[i] - Vector3.up * 0.25f, "the log", new[] { round }, halves));
            }
            c.parts = parts.ToArray(); n++;
        }

        // Keturah: weeds in the peas
        Transform peas = Find("Keturah's Peas");
        if (peas != null)
        {
            var c = Chore(peas, "peas-weed", "weeded Keturah's peas", "Keturah", LuminarChore.Kind.Weed, 4, "Not a weed left! Eli will think the peas grew themselves.");
            Vector3[] at = { new Vector3(-1.95f, 0.1f, 1.5f), new Vector3(-0.15f, 0.1f, -1.5f), new Vector3(0.75f, 0.1f, 1.5f), new Vector3(1.65f, 0.1f, -1.45f), new Vector3(-1.05f, 0.1f, -1.5f) };
            var parts = new List<LuminarChore.Part>();
            for (int i = 0; i < at.Length; i++)
            {
                var weed = Prop(peas, "Weed", at[i] + Vector3.up * 0.08f, new Vector3(0.28f, 0.26f, 0.28f), weedM, i * 50f);
                parts.Add(Part(c, i, peas, at[i], "the weed", new[] { weed }, null, 2.1f));
            }
            c.parts = parts.ToArray(); n++;
        }

        // Hannah the goatherd: a bucket from the well to the goats' trough
        Transform well = Find("The Well"), pen = Find("The Goat Pen");
        if (well != null && pen != null)
        {
            var c = Chore(pen, "goats-water", "carried water to Hannah's goats", "Hannah the goatherd", LuminarChore.Kind.Carry, 5, "They'll drink that and want more, the greedy things. Thank you!");
            Material wood = Matte("Look Timber", WarmTimber), waterM = Matte("Look Water", Water);
            var bucket = MakeItem(village, well.TransformPoint(new Vector3(1.7f, 0.2f, 0.6f)), "bucket of water", "water", false, 6f, points,
                (Vector3.zero, new Vector3(0.36f, 0.36f, 0.36f), wood), (new Vector3(0, 0.17f, 0), new Vector3(0.3f, 0.02f, 0.3f), waterM),
                (new Vector3(0, 0.3f, 0), new Vector3(0.36f, 0.03f, 0.03f), Mat("Village Iron", new Color(0.30f, 0.30f, 0.32f))));
            bucket.noThrow = true;
            var trough = MakeSocket(pen, pen.TransformPoint(new Vector3(3.8f, 0.6f, -3.2f)), pen.rotation, "water", "in the trough", points, 2.2f);
            trough.acceptAny = false; trough.lockWhenRight = true;
            c.sockets = new[] { trough }; c.returnHome = new[] { bucket };
            n++;
        }

        // Grandmother Lois: the washing (the line's empty until it's hung)
        Transform line = Find("Washing Line");
        if (line != null)
        {
            var c = Chore(line, "washing", "hung out Grandmother Lois's washing", "Grandmother Lois", LuminarChore.Kind.Hang, 4, "Look at that, all out in the sun! My knees thank you, knight.");
            var pieces = new List<GameObject>();
            foreach (Transform t in line) if (t.name == "Washing") pieces.Add(t.gameObject);
            var parts = new List<LuminarChore.Part>();
            for (int i = 0; i < pieces.Count; i++)
            {
                Vector3 local = pieces[i].transform.localPosition; local.y = 0f;
                parts.Add(Part(c, i, line, local + new Vector3(0, 0, 0.6f), "the washing", null, new[] { pieces[i] }, 1.8f));
            }
            Prop(line, "Washing Basket", new Vector3(0, 0.2f, 1.2f), new Vector3(0.6f, 0.35f, 0.45f), Matte("Folk Straw", new Color(0.82f, 0.70f, 0.42f)));
            Prop(line, "Washing in the Basket", new Vector3(0, 0.38f, 1.2f), new Vector3(0.5f, 0.06f, 0.35f), cloth);
            c.parts = parts.ToArray(); n++;
        }

        // Farmer Eli: the eggs, wherever the hens have laid them
        Transform hens = Find("Hen House");
        if (hens != null)
        {
            var c = Chore(hens, "eggs", "gathered Farmer Eli's eggs", "Farmer Eli", LuminarChore.Kind.Gather, 3, "Three eggs and not one cracked. You've a gentle hand, for a knight.");
            Vector3[] at = { new Vector3(1.7f, 0.06f, 0.3f), new Vector3(-1.6f, 0.06f, -0.4f), new Vector3(0.4f, 0.06f, 1.7f) };
            var parts = new List<LuminarChore.Part>();
            for (int i = 0; i < at.Length; i++)
                parts.Add(Part(c, i, hens, at[i], "the egg", new[] { Prop(hens, "Egg", at[i], new Vector3(0.08f, 0.11f, 0.08f), eggM) }, null));
            c.parts = parts.ToArray(); n++;
        }

        // the notice board on the square: what wants doing
        Transform board = Find("The Notice Board");
        if (board != null)
        {
            var go = new GameObject("Help Wanted"); go.transform.SetParent(board, false); go.transform.localPosition = new Vector3(0.6f, 0, 0.9f);
            var p = go.AddComponent<LuminarUsePoint>();
            p.action = LuminarUsePoint.ActionKind.Talk; p.verb = "Read"; p.label = "Help wanted"; p.reach = 2f;
            p.lines = new[] { "HELP WANTED, any day the Lord sends:",
                "The inn's floor wants sweeping (Bess). Wood wants splitting by the bakehouse (Martha). The peas want weeding (Keturah).",
                "The goats want water from the well (Hannah, by the barn). The washing wants hanging out (Lois). The hens have laid all over again (Farmer Eli).",
                "And lower down, in another hand: “Some of the old families remember the crypts. They’ll talk, while you work.”",
                "“Whosoever will be great among you, let him be your minister.” (Matthew 20:26)" };
            points.Add(p);
        }
        Debug.Log($"[Luminar] {n} chores in {village.name}.");
    }
}
