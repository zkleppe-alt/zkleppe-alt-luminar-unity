using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

// The Brothers' Rest, behind the great doors: the room the brothers kept for whoever comes up from below. A fire on a stone hearth, a wing chair before it with
// draughts on the table by its side, a bed; and behind a bookcase that rolls aside, their library: what they learned of the guardian overhead, what the General
// kept, and how he fell (the browser game's resting-room and its three books). BuildBrothersRest lays the room and what's used in it, and PaintBrothersRest, called
// by PaintOssuary, everything that's seen.
public static partial class LuminarSceneBuilder
{
    static readonly Vector3 restChair = new Vector3(1.75f, 5f, 28.3f), restTable = new Vector3(1.95f, 5f, 29.45f), restBed = new Vector3(-3.38f, 5f, 30.84f), libTable = new Vector3(-8f, 5f, 28.3f), libStand = new Vector3(-10.75f, 5f, 28.3f);
    const float restChairYaw = 68f; static Transform restCase, restBook, restFlasks;
    // the cases: where each stands (the middle of its back, at the floor), the way it faces, how wide
    static readonly (Vector3 at, Vector3 face, float w)[] restCases = { (new Vector3(-4f, 5f, 26.1f), Vector3.right, 1.4f),
        (new Vector3(-10.4f, 5f, 32f - 0.5f), Vector3.back, 1.6f), (new Vector3(-8f, 5f, 31.5f), Vector3.back, 1.6f), (new Vector3(-5.6f, 5f, 31.5f), Vector3.back, 1.6f),
        (new Vector3(-10.4f, 5f, 25f), Vector3.forward, 1.6f), (new Vector3(-8f, 5f, 25f), Vector3.forward, 1.6f), (new Vector3(-5.6f, 5f, 25f), Vector3.forward, 1.6f),
        (new Vector3(-11.5f, 5f, 26.35f), Vector3.right, 1.3f), (new Vector3(-11.5f, 5f, 30.25f), Vector3.right, 1.3f) };
    const float caseDeep = 0.36f, caseHigh = 2.35f;

    static void Block0(string name, Vector3 c, Vector3 s, float yaw = 0f)   // something solid that's only painted
    {
        var g = Solid(name, cata, c, s, Quaternion.Euler(0, yaw, 0), cWood, cWall); Object.DestroyImmediate(g.GetComponent<MeshRenderer>()); Object.DestroyImmediate(g.GetComponent<MeshFilter>());
    }
    static LuminarUsePoint Point9(string name, Vector3 at, LuminarUsePoint.ActionKind what, string label, float reach)
    {
        var g = new GameObject(name); g.transform.SetParent(cata, false); g.transform.position = at; var p = g.AddComponent<LuminarUsePoint>(); p.action = what; p.label = label; p.reach = reach; cPoints.Add(p); return p;
    }
    static void Book9(Vector3 at, string label, string title, params string[] lines) { var p = Point9("Book: " + title, at, LuminarUsePoint.ActionKind.Talk, label, 1.5f); p.verb = "Read"; p.speaker = title; p.lines = lines; }

    static void BuildBrothersRest()
    {
        const float y = 5f;
        CRoom("The Brothers' Rest", -4f, 24.5f, 4f, 32f, y, 4f, skip: "S", gaps: new[] { new Gap('N', 0f, 2f, 3f), new Gap('W', 27.6f, 1.3f, 2.2f) });
        CRoom("The Brothers' Library", -11.5f, 25f, -4.5f, 31.5f, y, 3.6f, skip: "E");
        // the library's side of the wall between them has the same way through it: tell the painters
        var lib = cShells[cShells.Count - 1]; lib.skip = "E"; cShells[cShells.Count - 1] = lib;

        // ---- the hearth, in the east wall ----
        Block0("Hearth", new Vector3(3.7f, y + 1.7f, 29f), new Vector3(0.6f, 3.4f, 2.3f)); Block0("Hearthstone", new Vector3(3.05f, y + 0.03f, 29f), new Vector3(0.7f, 0.06f, 2.0f));
        var fire = Flame(cata, Vector3.zero, 0.2f, 9f); fire.transform.position = new Vector3(3.34f, y + 0.42f, 29f);
        // ---- the chair, the table by it and what's on it ----
        Quaternion cq = Quaternion.Euler(0, restChairYaw, 0); Block0("Wing Chair", restChair + new Vector3(0, 0.23f, 0), new Vector3(0.9f, 0.46f, 0.72f), restChairYaw); Block0("Wing Chair Back", restChair + cq * new Vector3(0, 0.7f, -0.3f), new Vector3(0.9f, 0.9f, 0.2f), restChairYaw);
        var seat = new GameObject("Fireside Seat").transform; seat.SetParent(cata, false); seat.position = restChair + cq * new Vector3(0, 0.49f, 0.05f);
        var rest = Point9("Rest by the Fire", restChair + cq * new Vector3(0, 0, 0.75f), LuminarUsePoint.ActionKind.Talk, "in the chair by the fire", 1.5f); rest.verb = "Rest";
        var side = rest.gameObject.AddComponent<LuminarFireside>(); side.seat = seat; side.yaw = restChairYaw; rest.custom = side;
        side.first = new[] { "You sink into the chair, and the warmth gets into your bones. The cold of the tombs goes out of them.", "“He maketh me to lie down in green pastures: he leadeth me beside the still waters. He restoreth my soul.” (Psalm 23:2-3)", "Sit as long as you like. The fire will keep." };
        side.again = new[] { "You sit by the brothers' fire a while. Above you, through the stone, something waits in the nave." };
        Block0("Side Table", restTable + new Vector3(0, 0.31f, 0), new Vector3(0.5f, 0.62f, 0.5f));
        restFlasks = new GameObject("The keeper's flasks").transform; restFlasks.SetParent(cata, false); restFlasks.position = restTable + new Vector3(0, 0.64f, 0);
        var gift = Point9("Flasks by the Chair", restTable + new Vector3(-0.35f, 0, 0.35f), LuminarUsePoint.ActionKind.Find, "the flasks by the chair", 1.4f); var find = gift.gameObject.AddComponent<LuminarFind>(); gift.find = find;
        find.id = "cata0:flasks"; find.who = "Three flasks, and a note"; find.place = "The Ossuary"; find.give = "potion"; find.many = 3; find.taken = new[] { restFlasks.gameObject };
        find.lines = new[] { "Three healing draughts, stoppered with wax. The note under them is in a careful hand:", "“For whoever comes up from below. Sit as long as you need. — the keeper of the fire”", "And lower down, smaller: “The candle by the books leans, and there is no wind down here. Think on it.”" };
        find.after = new[] { "Three rings in the dust where the flasks stood, and the note: “The candle by the books leans, and there is no wind down here. Think on it.”" };
        find.journal = "Behind the great doors the shepherd-brothers kept a room for whoever comes up from below: a fire, a chair, a bed made up, and three draughts left with a note. Someone still keeps the fire.";
        // ---- the bed ----
        Block0("Brothers' Bed", restBed + new Vector3(0, 0.3f, 0), new Vector3(1.12f, 0.6f, 2.12f)); var bed = Point9("Lie Here", restBed + new Vector3(0.75f, 0, -0.2f), LuminarUsePoint.ActionKind.Lie, "the bed", 1.5f);
        var on = new GameObject("Bed Top").transform; on.SetParent(cata, false); on.position = restBed + new Vector3(0, 0.70f, 0); bed.seat = on; bed.seatYaw = 180f; Block0("Bedside Stool", new Vector3(-2.42f, y + 0.22f, 31.62f), new Vector3(0.38f, 0.44f, 0.38f));

        // ---- the way through: a bookcase that rolls along the wall when the one false book is pulled ----
        var pull = Point9("The False Book", new Vector3(-3.2f, y, 27.55f), LuminarUsePoint.ActionKind.Talk, "the book that sits proud of the rest", 1.5f); pull.verb = "Pull"; pull.speaker = "The bookcase";
        var secret = pull.gameObject.AddComponent<LuminarSecretBook>(); secret.flag = Cata + ":lock:library"; secret.point = pull; pull.custom = secret; secret.lines = new[] { "It isn't a book. It's a spine glued to a lever, and it comes down under your hand." };
        var way = SlideDoor("Rolling Bookcase", new Vector3(-4f + caseDeep / 2 + 0.01f, y, 27.6f), false, 1.5f, caseHigh, "The bookcase rolls aside. Behind it: lamplight, and the smell of old paper.", secret);
        way.slide.localScale = new Vector3(caseDeep, caseHigh, 1.5f); way.slideBy = new Vector3(0, 0, 1.46f); way.slideSeconds = 2.2f; way.saveAs = Cata + ":lock:library"; restCase = way.slide;
        restBook = new GameObject("False Book").transform; restBook.SetParent(cata, false); restBook.position = way.slide.position + new Vector3(0.10f, 0.02f, 0.12f); restBook.SetParent(way.slide, true); secret.book = restBook;
        foreach (var c in restCases) { Vector3 m = c.at + c.face * (caseDeep / 2) + Vector3.up * caseHigh / 2; Block0("Bookcase", m, Mathf.Abs(c.face.x) > 0.5f ? new Vector3(caseDeep, caseHigh, c.w) : new Vector3(c.w, caseHigh, caseDeep)); }

        // ---- the library: a table to read at, and the great book on its stand ----
        Block0("Reading Table", libTable + new Vector3(0, 0.4f, 0), new Vector3(1.9f, 0.8f, 0.95f)); foreach (int s in new[] { -1, 1 })
        {
            Vector3 c = libTable + new Vector3(s * 0.45f, 0, s * 0.82f); float turn = s > 0 ? 180f : 0f; Block0("Library Chair", c + Vector3.up * 0.24f, new Vector3(0.48f, 0.48f, 0.46f)); var sit = Point9("Sit Here", c + new Vector3(0, 0, s * 0.45f), LuminarUsePoint.ActionKind.Sit, "the chair", 1.0f); var st = new GameObject("Seat").transform; st.SetParent(cata, false); st.position = c + Vector3.up * 0.55f; sit.seat = st; sit.seatYaw = turn;
        }
        Block0("Book Stand", libStand + new Vector3(0, 0.55f, 0), new Vector3(0.6f, 1.1f, 0.7f));
        Book9(libStand + new Vector3(0.75f, 0, 0), "the great book on the stand", "Of the guardian of this place",
            "The brothers set down here what they learned of the Shadow Imp, at the cost you would expect.",
            "THE CLAW. It draws one arm high and back, and the ground before it glows gold. This one can be stopped: keep your guard up, or raise it just as the blow lands and the Imp will reel.",
            "THE TAIL. Hurt, it crouches and spreads its arms, and a red ring lies all about it. No shield will hold. Roll clear, or be out of the ring before it turns.",
            "THE SLAM. Near its end it rears with both arms over its head, and the red lies only before it. Roll past it, never back, and you will be behind it when it lands.",
            "IN ALL OF IT. Read the body, not the blow. When it stoops and hangs its head after a stroke, that is your time, and it is long enough for two.");
        Book9(new Vector3(-8f, y, 30.7f), "a worn book of doctrine", "The doctrine Lumin Aiden kept",
            "The Lumin will ask you what you know. He will not ask it kindly. Read, then.",
            "Scripture is God-breathed. He so carried along the men who wrote it that they wrote freely, in their own voices, and wrote exactly what He meant: wholly from God, and truly from men. (2 Timothy 3:16-17; 2 Peter 1:20-21)",
            "So it is true in all it says, and enough for all of life and godliness.",
            "Learn it; do not only memorise it. He can tell the difference. He died for the difference.");
        // the General's story: a puppet book standing open on the table (LuminarPuppetBook; Tools/story/books/aiden.js). Its last pages change once he's freed
        var show = Point9("Book: How Lumin Aiden Fell", libTable + new Vector3(0.45f, 0, 0.85f), LuminarUsePoint.ActionKind.Talk, "the puppet book: How Lumin Aiden Fell", 1.5f); show.verb = "Open"; show.speaker = "How Lumin Aiden Fell"; show.custom = show.gameObject.AddComponent<LuminarPuppetBook>();
        Book9(libTable + new Vector3(-0.45f, 0, -0.85f), "the keeper's notebook", "The keeper's notebook",
            "“Before you go up: sit by the fire and mend. It keeps your place too, so if you fall, you begin again from here and not from the stair.”",
            "“Fix your eyes on one foe and circle it (R, or the middle mouse). A man who looks at two things is struck by a third.”",
            "“Drink before you need to, not after. And do not chase the thing. It will come to you; that is its whole trouble.”",
            "“Thy word is a lamp unto my feet, and a light unto my path.” (Psalm 119:105)");
        Book9(new Vector3(-9.6f, y, 30.7f), "a little book with a wheel stamped on it", "Of the sign over the door",
            "“You will find it over every chapel in Luminar, and every market, and every court: a wheel, a crown of thorns, and a crown.",
            "“It is not the mark of a house or a king. It is the people's own, and it says that they have put their whole life on God, as a house is put on its foundation.",
            "“The Lumins wear it because they are entrusted with what it stands on. We do not know all that they were told. They say so little.”",
            "“For other foundation can no man lay than that is laid, which is Jesus Christ.” (1 Corinthians 3:11)");
        Tablet(new Vector3(2.7f, y, 31.78f), 180f, "the brothers' last entry, cut in haste",
            "Fifteen years ago the shadow came, and the Lumin fell with Hearthvale. We laid him here. Not a month later we heard the lid of his tomb grind open below us.",
            "In the morning the tomb was empty. Only his crook lay in the dust: the thing would not touch it.", "We do not know where they have laid him. (John 20:13)");
    }

    // ---------- what's seen of it ----------

    static void CasePaint(Brush br, Vector3 back, Vector3 f, float w, float seed)   // a bookcase, full to the top. back: the middle of its back, at its foot
    {
        Vector3 r = Vector3.Cross(f, Vector3.up); Quaternion q = Quaternion.LookRotation(f); Vector3 A(float x, float y, float z) => back + r * x + Vector3.up * y + f * z; const float d = caseDeep, h = caseHigh; const int N = 5; float foot = 0.12f, step = (h - foot - 0.14f) / N;
        foreach (int s in new[] { -1, 1 }) br.Wood("beam", A(s * (w / 2 - 0.035f), h / 2, d / 2), new Vector3(0.07f, h, d), q); br.Tiled("cryptdark", A(0, h / 2, 0.03f), new Vector3(w - 0.1f, h - 0.1f, 0.03f), q, 1f, 1f);
        br.Wood("beam", A(0, h - 0.03f, d / 2 + 0.01f), new Vector3(w + 0.10f, 0.09f, d + 0.07f), q); br.Wood("beam", A(0, foot / 2, d / 2 - 0.01f), new Vector3(w - 0.08f, foot, d - 0.03f), q);
        for (int i = 0; i < N; i++)
        {
            float y = foot + i * step, u = (seed * 0.37f + i * 0.291f) % 1f, bw = w - 0.15f, bh = step - 0.05f, wide = bw / (bh * 4f); br.Wood("board", A(0, y + 0.012f, d / 2), new Vector3(w - 0.12f, 0.034f, d - 0.03f), q);
            br.Card("cryptbooks", A(0, y + 0.03f + bh / 2, d * 0.74f), f, bw, bh, null, u, 0, u + wide, 1); br.Tiled("cryptdark", A(0, y + 0.03f + bh * 0.33f, d * 0.4f), new Vector3(bw, bh * 0.66f, d * 0.6f), q, 1f, 1f);
        }
    }
    static void OpenBook(Brush br, Vector3 at, Quaternion q, float w)   // lying open, its pages arched from the spine
    {
        float h = w * 0.69f; Vector3 A(float x, float y, float z) => at + q * new Vector3(x * w, y * w, z * h); br.Tiled("armcloth", at + q * new Vector3(0, 0.008f, 0), new Vector3(w * 1.04f, 0.016f, h * 1.05f), q, 0.4f, 0.4f); const int N = 9; var p = new Vector3[N * 2]; var n = new Vector3[N * 2]; var uv = new Vector2[N * 2];
        for (int j = 0; j < 2; j++) for (int i = 0; i < N; i++) { float t = i / (N - 1f), x = t - 0.5f, a = Mathf.Abs(x) * 2f, y = 0.03f + 0.075f * Mathf.Sin(Mathf.Min(1f, a * 1.5f) * Mathf.PI * 0.62f) * (1f - a * 0.45f); int k = j * N + i; p[k] = A(x, y, j == 0 ? -0.5f : 0.5f); n[k] = (q * new Vector3(Mathf.Sign(x) * (a - 0.35f) * 0.5f, 1f, 0)).normalized; uv[k] = new Vector2(t, j); } br.Round("cryptpage", p, n, uv, N);
    }
    static void Flask(Brush br, Vector3 p, string tex, float s, float yaw)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0); br.Turned(tex, p, q, new[] { 0f, 0.012f * s, 0.045f * s, 0.085f * s, 0.12f * s, 0.14f * s }, new[] { 0.03f * s, 0.052f * s, 0.068f * s, 0.062f * s, 0.034f * s, 0.02f * s }, 12, 1f); br.Turned("cryptdark", p, q, new[] { 0.138f * s, 0.18f * s, 0.186f * s }, new[] { 0.019f * s, 0.019f * s, 0.025f * s }, 9, 1f); br.Turned("bark", p, q, new[] { 0.184f * s, 0.215f * s, 0.22f * s }, new[] { 0.018f * s, 0.022f * s, 0.004f * s }, 8, 1f); br.Turned("gold", p, q, new[] { 0.128f * s, 0.14f * s }, new[] { 0.031f * s, 0.024f * s }, 10, 1f);
    }

    static void PaintBrothersRest()
    {
        const float y = 5f; Quaternion no = Quaternion.identity; Brush B(float x, float h, float z) => cPaint.At(new Vector3(x, y + h, z));
        // boards laid over the flags, a stride at a time, so that the lamps find them
        void Boards(float x0, float z0, float x1, float z1) { int nx = Mathf.CeilToInt((x1 - x0) / 1.25f), nz = Mathf.CeilToInt((z1 - z0) / 1.25f); for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { float a = Mathf.Lerp(x0, x1, i / (float)nx), b = Mathf.Lerp(x0, x1, (i + 1f) / nx), c = Mathf.Lerp(z0, z1, j / (float)nz), e = Mathf.Lerp(z0, z1, (j + 1f) / nz); Vector2 T(float x, float z) => new Vector2(x / 2.4f, z / 2.4f); B((a + b) / 2, 0.1f, (c + e) / 2).Quad("floor", new Vector3(a, y + 0.012f, c), new Vector3(a, y + 0.012f, e), new Vector3(b, y + 0.012f, e), new Vector3(b, y + 0.012f, c), T(a, c), T(a, e), T(b, e), T(b, c), Vector3.up); } }
        Boards(-4f, 24.5f, 4f, 32f); Boards(-11.5f, 25f, -4.5f, 31.5f);

        // ---- the hearth ----
        {
            Vector3 h = new Vector3(4f, y, 29f); void S(string tex, float x0, float y0, float z0, float x1, float y1, float z1, float t = 1.7f) { Vector3 c = h + new Vector3(-(x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); cPaint.At(c + Vector3.left * 0.3f).Tiled(tex, c, new Vector3(x1 - x0, y1 - y0, z1 - z0), no, t, t, true); }
            foreach (int s in new[] { -1, 1 }) { S("fieldstone", 0, 0, s > 0 ? 0.62f : -1.12f, 0.58f, 1.2f, s > 0 ? 1.12f : -0.62f, 2.2f); S("cstone", 0, 1.2f, s > 0 ? 0.56f : -1.18f, 0.64f, 1.36f, s > 0 ? 1.18f : -0.56f); }
            S("fieldstone", 0, 1.16f, -0.7f, 0.56f, 1.42f, 0.7f, 2.2f); S("fieldstone", 0, 1.36f, -1.1f, 0.54f, 1.5f, 1.1f, 2.2f); B(3.4f, 1.6f, 29f).Wood("beam", h + new Vector3(-0.36f, 1.58f, 0), new Vector3(0.74f, 0.15f, 2.6f), no); S("fieldstone", 0, 1.65f, -0.85f, 0.42f, 3.6f, 0.85f, 2.2f); S("cryptdark", 0, 0, -0.62f, 0.12f, 1.18f, 0.62f, 1f); foreach (int s in new[] { -1, 1 }) S("chimstone", 0.1f, 0, s > 0 ? 0.56f : -0.63f, 0.5f, 1.17f, s > 0 ? 0.63f : -0.56f, 1.4f);
            S("cstone", 0.0f, 0, -1.0f, 1.3f, 0.055f, 1.0f); Archway(h + new Vector3(-0.565f, 0, 0), Vector3.left, 1.16f, 1.16f, 0.3f);
            var br = B(3.3f, 0.2f, 29f); foreach (var (z, a, u, r) in new[] { (-0.16f, 82f, 0.10f, 0.075f), (0.15f, 97f, 0.10f, 0.07f), (0f, 60f, 0.21f, 0.065f), (0.02f, 122f, 0.29f, 0.055f) }) { Quaternion lie = Quaternion.Euler(0, a - 90f, 0) * Quaternion.Euler(90, 0, 0); br.Turned("bark", h + new Vector3(-0.66f, u + 0.02f, z) - lie * Vector3.up * 0.36f, lie, new[] { 0f, 0.72f }, new[] { r, r * 0.9f }, 9, 1f, 1.4f); }
            foreach (var (z, s) in new[] { (-0.2f, 0.42f), (0.02f, 0.68f), (0.22f, 0.46f) }) FlameCard(br, h + new Vector3(-0.66f, 0.16f, z), s); foreach (int s in new[] { -1, 1 }) { br.Beam("cryptiron", h + new Vector3(-0.98f, 0.05f, s * 0.42f), h + new Vector3(-0.98f, 0.46f, s * 0.42f), 0.05f, 0.05f, Vector3.left); Puff(br, "cryptiron", h + new Vector3(-0.98f, 0.5f, s * 0.42f), Vector3.one * 0.1f, no, 2f); br.Beam("cryptiron", h + new Vector3(-0.98f, 0.12f, s * 0.42f), h + new Vector3(-0.4f, 0.12f, s * 0.42f), 0.04f, 0.04f, Vector3.up); }
foreach (var (cy, w, t9) in new[] { (2.12f, 0.085f, 0.62f), (2.24f, 0.38f, 0.085f) }) { B(3.5f, 2.3f, 29f).Tiled("gold", h + new Vector3(-0.45f, cy, 0), new Vector3(0.05f, t9, w), no, 0.5f, 0.5f, true); }
            var mb = B(3.4f, 1.8f, 29f); Flask(mb, h + new Vector3(-0.3f, 1.655f, 0.42f), "cryptblue", 1.1f, 40); mb.Turned("pot", h + new Vector3(-0.32f, 1.655f, -0.36f), no, new[] { 0f, 0.02f, 0.09f, 0.17f, 0.21f, 0.24f }, new[] { 0.05f, 0.07f, 0.10f, 0.075f, 0.05f, 0.065f }, 12, 2f, 0f, true);
        }
        // ---- the chair and what's round it ----
        B(1.7f, 0.05f, 29f).Card("rugA", new Vector3(1.65f, y + 0.022f, 29f), Vector3.up, 3.0f, 1.76f, Vector3.right); PaintArmchair(cPaint.At(restChair + Vector3.up * 0.4f), restChair + Vector3.up * 0.02f, Quaternion.Euler(0, restChairYaw, 0));
        { var br = cPaint.At(restChair + Vector3.up * 0.4f); Quaternion q = Quaternion.Euler(0, restChairYaw, 0); Puff(br, "cryptblue", restChair + q * new Vector3(0.05f, 0.60f, -0.16f), new Vector3(0.42f, 0.16f, 0.38f), q * Quaternion.Euler(-62, 0, 12), 3f); Vector3 f = restChair + q * new Vector3(0.1f, 0, 1.02f); foreach (int a in new[] { 0, 1, 2 }) { Vector3 o = Quaternion.Euler(0, a * 120 + 20, 0) * Vector3.forward; br.Beam("oak", f + o * 0.17f, f + o * 0.12f + Vector3.up * 0.26f, 0.045f, 0.045f, Quaternion.Euler(0, 90, 0) * o); } br.Turned("oak", f, no, new[] { 0.25f, 0.29f }, new[] { 0.19f, 0.19f }, 14, 1f, 1f); Puff(br, "cushion", f + Vector3.up * 0.33f, new Vector3(0.38f, 0.1f, 0.38f), q); }
        {
            Vector3 t = restTable; var br = cPaint.At(t + Vector3.up * 0.4f); br.Turned("oak", t, no, new[] { 0f, 0.03f, 0.06f, 0.10f, 0.32f, 0.54f, 0.60f }, new[] { 0.17f, 0.17f, 0.09f, 0.04f, 0.055f, 0.045f, 0.12f }, 12, 1f, 1.5f); br.Turned("oak", t, no, new[] { 0.595f, 0.61f, 0.632f, 0.64f }, new[] { 0.24f, 0.27f, 0.27f, 0.255f }, 20, 2f, 1f); br.Disc("tabletop", t + Vector3.up * 0.64f, Vector3.up, Vector3.forward, 0.257f, 20, new Vector2(0.5f, 0.5f), new Vector2(0.24f, 0.45f)); Candle(br, t + new Vector3(0.15f, 0.64f, 0.10f), 0.03f, 0.15f); br.Tiled("linen", t + new Vector3(-0.10f, 0.644f, 0.13f), new Vector3(0.16f, 0.006f, 0.11f), Quaternion.Euler(0, 24, 0), 0.3f, 0.3f);
            var fb = new Brush(); Flask(fb, new Vector3(-0.12f, 0, -0.05f), "cryptred", 1.25f, 0); Flask(fb, new Vector3(0.035f, 0, -0.13f), "cryptred", 1.25f, 50); Flask(fb, new Vector3(0.0f, 0, 0.035f), "cryptred", 1.05f, 90); fb.Hang(restFlasks, 0, false);
        }
        // ---- the bed, the stool by it, the pegs ----
        PaintBed(cPaint.At(restBed + Vector3.up * 0.4f), restBed, Quaternion.Euler(0, 180, 0), 1.0f, 2.0f); { Vector3 s = new Vector3(-2.42f, y, 31.62f); var br = cPaint.At(s + Vector3.up * 0.3f); foreach (int a in new[] { 0, 1, 2 }) { Vector3 o = Quaternion.Euler(0, a * 120, 0) * Vector3.forward; br.Beam("oak", s + o * 0.17f, s + o * 0.1f + Vector3.up * 0.42f, 0.045f, 0.045f, Quaternion.Euler(0, 90, 0) * o); } br.Turned("oak", s, no, new[] { 0.40f, 0.45f }, new[] { 0.19f, 0.19f }, 14, 1f, 1f); br.Disc("tabletop", s + Vector3.up * 0.45f, Vector3.up, Vector3.forward, 0.19f, 14, new Vector2(0.5f, 0.5f), new Vector2(0.2f, 0.4f)); Candle(br, s + new Vector3(0.06f, 0.45f, 0.03f), 0.035f, 0.13f); OpenBook(br, s + new Vector3(-0.06f, 0.452f, -0.06f), Quaternion.Euler(0, 160, 0), 0.2f); }
        B(-2.3f, 0.05f, 29.2f).Card("rugB", new Vector3(-2.35f, y + 0.02f, 29.1f), Vector3.up, 1.9f, 1.08f, Vector3.left);
        // hangings, one either side of the stair up
        foreach (float x in new[] { -1.75f, 1.62f }) { Vector3 p = new Vector3(x, y + 2.1f, 31.95f); var br = cPaint.At(p + Vector3.back * 0.2f); br.Card("banner", p, Vector3.back, 0.72f, 1.5f); br.Turned("cryptiron", p + new Vector3(-0.45f, 0.77f, -0.03f), Quaternion.Euler(0, 0, -90), new[] { 0f, 0.9f }, new[] { 0.02f, 0.02f }, 8, 1f); }
        // herbs drying in a row on the wall over the bed
        for (int i = 0; i < 5; i++) { Vector3 p = new Vector3(-3.9f, y + 2.25f, 29.95f + i * 0.4f); var br = cPaint.At(p + Vector3.right * 0.2f); for (int k = 0; k < 3; k++) br.Card(i % 2 == 0 ? "leaf1" : "bush1", p + new Vector3(0.06f + k * 0.02f, -0.22f, 0), Quaternion.Euler(0, 90 + (k - 1) * 40, 0) * Vector3.forward, 0.26f, 0.42f, Vector3.down); } { Vector3 a = new Vector3(-3.88f, y + 2.27f, 29.8f); B(-3.8f, 2.2f, 30.8f).Beam("sack", a, a + Vector3.forward * 1.95f, 0.015f, 0.015f, Vector3.right); }

        // ---- the cases, and the one that rolls ----
        for (int i = 0; i < restCases.Length; i++) { var c = restCases[i]; CasePaint(cPaint.At(c.at + c.face * 0.4f + Vector3.up * 1.2f), c.at + c.face * 0.01f, c.face, c.w, i * 1.7f + 0.4f); }
        PaintMoving(restCase, (br, s) => CasePaint(br, new Vector3(-s.x / 2, -s.y / 2, 0), Vector3.right, s.z, 5.3f)); { var h = new GameObject("Painted").transform; h.SetParent(restBook, false); Vector3 g = restBook.lossyScale; h.localScale = new Vector3(1f / g.x, 1f / g.y, 1f / g.z); var br = new Brush(); br.Tiled("cryptred", new Vector3(0.05f, 0.03f, 0), new Vector3(0.12f, 0.33f, 0.075f), no, 0.4f, 0.4f, true); foreach (float v in new[] { -0.07f, 0.0f, 0.12f }) br.Tiled("gold", new Vector3(0.112f, v, 0), new Vector3(0.006f, 0.022f, 0.077f), no, 0.3f, 0.3f, true); br.Hang(h, 0, false); }
        { Vector3 s = new Vector3(-3.72f, y + caseHigh + 0.015f, 26.5f); var br = cPaint.At(s); Candle(br, s, 0.035f, 0.14f); OpenBook(br, s + new Vector3(0, 0, -0.45f), Quaternion.Euler(0, 80, 0), 0.26f); }

        // ---- the library ----
        B(-8f, 0.05f, 28.3f).Card("rugA", libTable + Vector3.up * 0.022f, Vector3.up, 4.4f, 2.6f, Vector3.forward); PaintTable(cPaint.At(libTable + Vector3.up * 0.5f), libTable, no, 1.9f, 0.95f, 0.8f); foreach (int s in new[] { -1, 1 }) PaintChair(cPaint.At(libTable + new Vector3(s * 0.45f, 0.4f, s * 0.82f)), libTable + new Vector3(s * 0.45f, 0, s * 0.82f), Quaternion.Euler(0, s > 0 ? 180 : 0, 0));
        { var br = cPaint.At(libTable + Vector3.up * 0.9f); Vector3 T(float x, float z) => libTable + new Vector3(x, 0.806f, z);
          Quaternion pop = Quaternion.Euler(0, 186, 0); Vector3 pb = T(0.44f, 0.20f); OpenBook(br, pb, pop, 0.46f); foreach (var (u0, u1, x, z, w, h) in new[] { (0.07f, 0.40f, -0.115f, 0.02f, 0.165f, 0.25f), (0.56f, 0.94f, 0.11f, 0.05f, 0.19f, 0.25f) }) foreach (int e in new[] { -1, 1 }) br.Card("puppets", pb + pop * new Vector3(x, 0.04f + h / 2, z + e * -0.004f), pop * new Vector3(0, 0, e < 0 ? -1 : 1) * 1f, w, h, null, e < 0 ? u0 : u1, 0, e < 0 ? u1 : u0, 1);   // Aiden and the Imp stand up out of the page
           OpenBook(br, T(-0.45f, -0.18f), Quaternion.Euler(0, 6, 0), 0.46f); foreach (var (x, z) in new[] { (0.05f, 0.1f), (0.18f, 0.02f), (0.12f, 0.2f) }) Candle(br, T(x, z), 0.032f, 0.1f + x); int k = 0; foreach (var (tex, h, w) in new[] { ("cryptred", 0.055f, 0.34f), ("cryptblue", 0.045f, 0.30f), ("armcloth", 0.06f, 0.27f) }) { float up = k == 0 ? 0 : k == 1 ? 0.055f : 0.10f; Quaternion q = Quaternion.Euler(0, 14 - k * 19, 0); Vector3 c = T(0.71f, -0.24f) + Vector3.up * (up + h / 2); br.Tiled("linen", c + q * new Vector3(0.012f, 0, 0), new Vector3(w - 0.01f, h * 0.72f, w * 0.7f - 0.02f), q, 0.4f, 0.4f, true); foreach (int e in new[] { -1, 1 }) br.Tiled(tex, c + Vector3.up * (e * h * 0.43f), new Vector3(w, h * 0.14f, w * 0.7f), q, 0.4f, 0.4f, true); br.Tiled(tex, c + q * new Vector3(-w / 2, 0, 0), new Vector3(0.014f, h, w * 0.7f), q, 0.4f, 0.4f, true); k++; } br.Turned("cryptdark", T(-0.02f, -0.24f), no, new[] { 0f, 0.05f, 0.06f }, new[] { 0.035f, 0.03f, 0.02f }, 9, 1f); br.Card("leaf1", T(0.01f, -0.24f) + Vector3.up * 0.13f, new Vector3(-0.4f, 0, -1).normalized, 0.05f, 0.22f); }
        {   // the stand: a turned post, a sloped desk, the great book open on it, a candle either side
            Vector3 s = libStand; var br = cPaint.At(s + new Vector3(0.3f, 0.9f, 0)); br.Tiled("oak", s + Vector3.up * 0.05f, new Vector3(0.62f, 0.1f, 0.62f), no, 2.6f, 0.45f); br.Turned("oak", s, no, new[] { 0.1f, 0.16f, 0.3f, 0.62f, 0.86f, 0.98f }, new[] { 0.17f, 0.12f, 0.075f, 0.095f, 0.07f, 0.13f }, 14, 1f, 1.5f); Quaternion q = Quaternion.LookRotation(Vector3.left) * Quaternion.Euler(-24, 0, 0); br.Wood("oak", s + Vector3.up * 1.06f, new Vector3(0.86f, 0.05f, 0.6f), q); br.Wood("oak", s + Vector3.up * 1.06f + q * new Vector3(0, 0.045f, -0.29f), new Vector3(0.86f, 0.06f, 0.035f), q); OpenBook(br, s + Vector3.up * 1.06f + q * new Vector3(0, 0.028f, 0), q, 0.7f);
            foreach (int e in new[] { -1, 1 }) { Vector3 c = s + new Vector3(-0.3f, 0, e * 0.78f); br.Turned("cryptiron", c, no, new[] { 0f, 0.03f, 0.06f, 1.28f, 1.32f, 1.36f }, new[] { 0.18f, 0.16f, 0.03f, 0.025f, 0.10f, 0.11f }, 12, 1f); Candle(br, c + Vector3.up * 1.36f, 0.045f, 0.24f); }
        }
        foreach (var li in cata.GetComponentsInChildren<Light>(true)) if (li.name == "Fire Light" && (li.transform.position - new Vector3(3.4f, y + 0.5f, 29f)).sqrMagnitude < 1f) { li.transform.position = new Vector3(2.75f, y + 0.75f, 29f); li.intensity = 1.9f; li.range = 9f; }   // (out before the stones, or they'd burn white)
        // the light: the fire's own, and warm lamps in the library
        foreach (var (x, h, z, range, k) in new[] { (1.9f, 1.7f, 28.6f, 7f, 1.5f), (-2.6f, 1.5f, 30.6f, 5f, 1.7f), (-2.6f, 2.4f, 26.6f, 5.5f, 1.5f), (-7.9f, 1.75f, 28.3f, 7.5f, 3.4f), (-9.9f, 1.55f, 28.3f, 4.5f, 1.3f), (-5.5f, 2.5f, 28f, 5f, 1.5f) })
        { var li = new GameObject("Rest Glow").AddComponent<Light>(); li.transform.SetParent(cata, false); li.transform.position = new Vector3(x, y + h, z); li.type = LightType.Point; li.range = range; li.intensity = k; li.color = new Color(1f, 0.76f, 0.46f); li.shadows = LightShadows.None; }
    }
}
