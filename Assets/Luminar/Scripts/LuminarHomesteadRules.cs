using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

// The Homestead's rules, apart from anything on screen. Kept in step with Web/homestead/rules.js. The hidden meadow, measured from
// its middle in metres, x east, z north: old trees round it, one gate in the south-west, Aldric's bluff and falls to the north, a
// rill from his pool to the pond. Everything else is his to place, turn, move and put away again.
//   FIELDS   sow, water, gather. A dry field still grows, slowly.
//   HOMES    hens, sheep, cows, bees and doves come with their houses, and give something each morning.
//   NEIGHBOURS  a well waters the fields near it; a scarecrow saves the crows' share; bees near blossom make more honey and set
//            more fruit; a mill near your grain makes it worth more; a glasshouse hurries what's near it.
//   COMFORT  every different thing placed makes it more of a home, and opens more to place.
public static class LuminarHomesteadRules
{
    public sealed class Item
    {
        public string id, name, note = "", fruit, gives, beast, need; public int cat, cost, rank, most, many, herd; public double w, d, near, grow, every; public bool solid = true, home, field, bloom, path, over, sit;
        // a trunk to walk round, not a box
        public bool Tree => fruit == "apple" || fruit == "pear" || id == "oak" || id == "birch" || id == "willow" || id == "swing";
    }
    public sealed class Crop { public string id, name, col, verse; public double days; public int many, seed; public bool grain; }
    public static readonly Item[] Items = {
        new Item { id = "cottage", name = "The family cottage", w = 9, d = 7, note = "Whitewash, thatch, and a light in the window.", most = 1, home = true },
        new Item { id = "farmhouse", name = "The farmhouse", w = 12, d = 9, cost = 600, rank = 2, note = "Two floors and a porch. Room for everyone.", most = 1, home = true },
        new Item { id = "manor", name = "The old manor", w = 16, d = 11, cost = 2200, rank = 4, note = "Stone below, timber above, and a balcony over the fields.", most = 1, home = true },
        new Item { id = "barn", name = "The barn", w = 10, d = 8, cost = 180, note = "Big red doors. Your harvest sells for a tenth more.", most = 2 },
        new Item { id = "stand", name = "Farm stand", w = 3, d = 2, cost = 40, note = "Sell what you've grown.", most = 2 },
        new Item { id = "mill", name = "Windmill", w = 6, d = 6, cost = 420, rank = 2, note = "Wheat and barley gathered within 30 m are worth half as much again.", most = 2, near = 30 },
        new Item { id = "stable", name = "Stable", w = 9, d = 6, cost = 260, rank = 1, note = "Your white charger lives here.", most = 1 },
        new Item { id = "smithy", name = "Smithy", w = 8, d = 6, cost = 300, rank = 1, note = "Walk in and forge your own weapons. A straw man stands ready.", most = 1 },
        new Item { id = "chapel", name = "Little chapel", w = 6, d = 9, cost = 500, rank = 3, note = "One bell, six pews, and a door that's never locked.", most = 1 },
        new Item { id = "glasshouse", name = "Glasshouse", w = 6, d = 4, cost = 380, rank = 3, note = "Everything in the fields within 15 m grows a quarter faster.", near = 15 },
        new Item { id = "field", cat = 1, name = "Field", w = 5, d = 5, cost = 15, note = "Sow it, water it, gather it.", solid = false, field = true },
        new Item { id = "well", cat = 1, name = "Well", w = 2, d = 2, cost = 60, note = "Waters every field within 14 m.", near = 14 },
        new Item { id = "scarecrow", cat = 1, name = "Scarecrow", w = 1, d = 1, cost = 20, note = "Fields within 14 m give one more. No share for the crows.", near = 14 },
        new Item { id = "apple", cat = 1, name = "Apple tree", w = 3, d = 3, cost = 30, note = "Apples every morning, once it's grown.", fruit = "apple", grow = 2, many = 3 },
        new Item { id = "pear", cat = 1, name = "Pear tree", w = 3, d = 3, cost = 45, rank = 1, note = "Slower than the apples, and sweeter.", fruit = "pear", grow = 3, many = 3 },
        new Item { id = "vine", cat = 1, name = "Vine row", w = 5, d = 1, cost = 35, rank = 1, note = "Grapes, once it's climbed its wires.", fruit = "grape", grow = 2, many = 4 },
        new Item { id = "haycart", cat = 1, name = "Hay cart", w = 3, d = 2, cost = 25 },
        new Item { id = "stook", cat = 1, name = "Wheat stooks", w = 2, d = 2, cost = 10 },
        new Item { id = "trough", cat = 1, name = "Trough", w = 2, d = 1, cost = 15 },
        new Item { id = "barrels", cat = 1, name = "Barrels", w = 2, d = 1, cost = 15 },
        new Item { id = "coop", cat = 2, name = "Henhouse", w = 3, d = 3, cost = 70, note = "Four hens. Eggs every morning.", beast = "hen", herd = 4, gives = "egg", every = 1, many = 4 },
        new Item { id = "fold", cat = 2, name = "Sheepfold", w = 5, d = 4, cost = 120, rank = 1, note = "Three sheep. Wool every other day.", beast = "sheep", herd = 3, gives = "wool", every = 2, many = 3 },
        new Item { id = "byre", cat = 2, name = "Cow byre", w = 6, d = 5, cost = 200, rank = 1, note = "Two cows. Milk every morning.", beast = "cow", herd = 2, gives = "milk", every = 1, many = 2 },
        new Item { id = "hive", cat = 2, name = "Beehive", w = 1, d = 1, cost = 55, rank = 1, note = "Honey every other day; twice as much with blossom within 14 m.", gives = "honey", every = 2, many = 1, near = 14 },
        new Item { id = "dovecote", cat = 2, name = "Dovecote", w = 2, d = 2, cost = 90, rank = 2, note = "White doves, morning and evening.", beast = "dove", herd = 5 },
        new Item { id = "kennel", cat = 2, name = "Dog kennel", w = 2, d = 2, cost = 60, rank = 1, note = "He'll be glad you're home.", most = 1, beast = "dog", herd = 1 },
        new Item { id = "flowers", cat = 3, name = "Flowerbed", w = 2, d = 1, cost = 8, note = "Bees like it.", solid = false, bloom = true },
        new Item { id = "lavender", cat = 3, name = "Lavender", w = 2, d = 1, cost = 10, note = "Bees love it.", solid = false, bloom = true },
        new Item { id = "roses", cat = 3, name = "Rose arch", w = 3, d = 1, cost = 35, rank = 1, note = "Walk through it.", solid = false, bloom = true },
        new Item { id = "oak", cat = 3, name = "Young oak", w = 3, d = 3, cost = 20 },
        new Item { id = "birch", cat = 3, name = "Birch", w = 2, d = 2, cost = 20 },
        new Item { id = "willow", cat = 3, name = "Willow", w = 4, d = 4, cost = 60, rank = 2, note = "It likes to lean over water." },
        new Item { id = "bench", cat = 3, name = "Bench", w = 2, d = 1, cost = 12, note = "Sit a while.", sit = true },
        new Item { id = "swing", cat = 3, name = "Tree swing", w = 4, d = 3, cost = 70, rank = 1, note = "Somebody has to push." },
        new Item { id = "fire", cat = 3, name = "Fire circle", w = 3, d = 3, cost = 30, note = "Stories get told here.", sit = true },
        new Item { id = "lamp", cat = 3, name = "Lamp post", w = 1, d = 1, cost = 18, note = "Lit at dusk." },
        new Item { id = "fountain", cat = 3, name = "Stone fountain", w = 4, d = 4, cost = 160, rank = 2 },
        new Item { id = "pergola", cat = 3, name = "Vine pergola", w = 5, d = 4, cost = 120, rank = 2, note = "Supper outside, all summer.", solid = false, sit = true },
        new Item { id = "table", cat = 3, name = "Long table", w = 4, d = 2, cost = 45, rank = 1, note = "Ten can sit at it." },
        new Item { id = "pumpkins", cat = 3, name = "Pumpkin patch", w = 2, d = 2, cost = 12 },
        new Item { id = "dirt", cat = 4, name = "Dirt path", w = 2, d = 2, cost = 1, solid = false, path = true },
        new Item { id = "stone", cat = 4, name = "Stone path", w = 2, d = 2, cost = 3, solid = false, path = true },
        new Item { id = "fence", cat = 4, name = "Fence", w = 2, d = 0.5, cost = 3 },
        new Item { id = "gate", cat = 4, name = "Fence gate", w = 2, d = 0.5, cost = 6, note = "Open, always.", solid = false },
        new Item { id = "wall", cat = 4, name = "Dry-stone wall", w = 2, d = 0.5, cost = 5 },
        new Item { id = "hedge", cat = 4, name = "Hedge", w = 2, d = 1, cost = 5 },
        new Item { id = "bridge", cat = 4, name = "Footbridge", w = 3, d = 4, cost = 40, note = "Goes over the rill.", solid = false, over = true },
        new Item { id = "steps", cat = 4, name = "Stepping stones", w = 2, d = 4, cost = 10, note = "Goes over the rill.", solid = false, over = true },
        new Item { id = "lantern", cat = 4, name = "Path lantern", w = 0.5, d = 0.5, cost = 8, note = "Lit at dusk." },
        new Item { id = "banner", cat = 5, name = "Kingdom banner", w = 1, d = 1, cost = 25 },
        new Item { id = "angel", cat = 5, name = "Angel statue", w = 2, d = 2, cost = 140, rank = 2 },
        new Item { id = "sundial", cat = 5, name = "Sundial", w = 1, d = 1, cost = 40, rank = 1 },
        new Item { id = "scripture", cat = 5, name = "Scripture stone", w = 1, d = 1, cost = 30, note = "“As for me and my house, we will serve the LORD.” Joshua 24:15" },
        new Item { id = "woodsword", cat = 5, name = "Father's wooden sword", w = 1, d = 1, note = "From his cave behind the falls.", most = 1, need = "cave" },
        new Item { id = "cup0", cat = 5, name = "The Townsman's Cup", w = 1, d = 1, note = "Win it at the Grand Tournament.", most = 1, need = "cup0" },
        new Item { id = "cup1", cat = 5, name = "The Knights' Cup", w = 1, d = 1, note = "Win it at the Grand Tournament.", most = 1, need = "cup1" },
        new Item { id = "cup2", cat = 5, name = "The King's Cup", w = 1, d = 1, note = "Win it at the Grand Tournament.", most = 1, need = "cup2" },
    };
    public static readonly Crop[] Crops = {
        new Crop { id = "wheat", name = "Wheat", days = 0.8, many = 6, seed = 4, grain = true, col = "#e0b848", verse = "“Except a corn of wheat fall into the ground and die, it abideth alone.” John 12:24" },
        new Crop { id = "barley", name = "Barley", days = 0.55, many = 5, seed = 3, grain = true, col = "#cdb469", verse = "“There is a lad here, which hath five barley loaves.” John 6:9" },
        new Crop { id = "mustard", name = "Mustard", days = 0.35, many = 4, seed = 2, grain = false, col = "#ecd21e", verse = "“The least of all seeds: but when it is grown, it is the greatest among herbs.” Matthew 13:32" },
        new Crop { id = "flax", name = "Flax", days = 1, many = 5, seed = 6, grain = false, col = "#7a98e0", verse = "“She seeketh wool, and flax, and worketh willingly with her hands.” Proverbs 31:13" },
        new Crop { id = "carrot", name = "Carrots", days = 0.7, many = 6, seed = 5, grain = false, col = "#e87a28", verse = "“And God said, Behold, I have given you every herb bearing seed.” Genesis 1:29" },
        new Crop { id = "pumpkin", name = "Pumpkins", days = 1.6, many = 3, seed = 10, grain = false, col = "#e07818", verse = "“To every thing there is a season.” Ecclesiastes 3:1" },
    };
    public static readonly (string id, string name, int price)[] Goods = { ("wheat", "Wheat", 3), ("barley", "Barley", 3), ("mustard", "Mustard", 3), ("flax", "Flax", 5), ("carrot", "Carrots", 4), ("pumpkin", "Pumpkins", 15), ("apple", "Apples", 3), ("pear", "Pears", 4), ("grape", "Grapes", 4), ("egg", "Eggs", 3), ("wool", "Wool", 9), ("milk", "Milk", 7), ("honey", "Honey", 14), ("fish", "Fish", 6) };
    public static readonly (int at, string name)[] Ranks = { (0, "A clearing in the woods"), (8, "A smallholding"), (18, "A farm"), (30, "The Homestead"), (44, "A little Eden") };
    public static readonly (string id, string name, int gold)[] Goals = { ("sow", "Sow a field", 30), ("water", "Water it", 20), ("gather", "Gather your first harvest", 40), ("stand", "Put up a farm stand, and sell something", 60), ("hens", "Give some hens a home", 50), ("cave", "Find what your father left behind the falls", 60), ("path", "Lay ten pieces of path", 40), ("orchard", "Plant an orchard: five fruit trees", 80), ("bees", "Keep bees, with blossom near them", 80), ("house", "Raise the farmhouse", 150), ("supper", "Sit down to supper with your family", 60), ("rest", "Sit somewhere, and do nothing", 50), ("eden", "Make it a little Eden", 300) };
    public static readonly string[] Cats = { "Buildings", "Farm", "Animals", "Garden", "Paths", "Keepsakes" };
    static readonly Dictionary<string, Item> byId = Items.ToDictionary(i => i.id); public static Item Get(string k) => byId.TryGetValue(k, out var q) ? q : null;
    public static Crop CropOf(string k) { foreach (var c in Crops) if (c.id == k) return c; return null; }
    public static string NameOf(string k) { foreach (var g in Goods) if (g.id == k.Replace("+", "")) return g.name; return k; }
    static int PriceOf(string k) { foreach (var g in Goods) if (g.id == k) return g.price; return 0; }

    // ---------- the ground ----------
    public const double Day = 480, Ring = 74, Bulge = 18, Edge = 8, Bluff = 65;
    public static readonly double[,] Lane = { { -52.3, -52.3 }, { -36.5, -34.2 }, { -20.5, -18.2 }, { -6.8, -4.5 } }, Rill = { { 8, 54.5 }, { 15, 42 }, { 20, 27 }, { 21, 11 }, { 26, -5 }, { 31, -19 } };
    static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v; public static double Hyp(double x, double z) => Math.Sqrt(x * x + z * z);
    public static double RingR(double x, double z) { double r = Hyp(x, z), c = r < 0.01 ? 0 : Math.Max(0, z / r); return Ring + Bulge * c * c * c; }
    public static double Seg(double x, double z, double[,] P) { double b = 1e9; for (int i = 0; i < P.GetLength(0) - 1; i++) { double ax = P[i, 0], az = P[i, 1], vx = P[i + 1, 0] - ax, vz = P[i + 1, 1] - az, t = Clamp(((x - ax) * vx + (z - az) * vz) / (vx * vx + vz * vz), 0, 1); b = Math.Min(b, Hyp(x - ax - vx * t, z - az - vz * t)); } return b; }
    static bool In(double px, double pz, double rx, double rz, double x, double z, double m) { double a = (x - px) / (rx + m), b = (z - pz) / (rz + m); return a * a + b * b < 1; }
    public static bool InPool(double x, double z, double m) => In(0, 59.3, 11.4, 6.8, x, z, m); public static bool InPond(double x, double z, double m) => In(36.5, -27.4, 13.7, 9.1, x, z, m);
    public static bool Within(double x, double z) => Hyp(x, z) < RingR(x, z);

    public sealed class Thing { public int i, r, d; public string k, c = ""; public double x, z, g, w; public int n; }
    public sealed class Event { public string e, name; public int i, r, gold; public bool rain; }

    public sealed class Farm
    {
        public double gold = 260, clock = Day * 0.32, rain; public int day = 1, next = 3, top, sow, water, gather, sell, sit, cave, sup; public bool dream;
        public List<Thing> items = new List<Thing> { new Thing { i = 1, k = "cottage", x = -8, z = 10 }, new Thing { i = 2, k = "field", x = 7, z = -9 } };
        public readonly SortedDictionary<string, int> bag = new SortedDictionary<string, int>(StringComparer.Ordinal); public readonly HashSet<string> goals = new HashSet<string>(), has = new HashSet<string>(); public readonly List<Event> log = new List<Event>(); readonly Func<double> rnd;
        public Farm(Func<double> random) { rnd = random; }

        public static (double w, double d) Size(string k, int r) { var q = Get(k); return r % 2 != 0 ? (q.d, q.w) : (q.w, q.d); }
        public int Count(string k) { int n = 0; foreach (var i in items) if (i.k == k) n++; return n; }
        public double Comfort() { double t = 0; foreach (var g in items.GroupBy(i => i.k)) { t += g.Key == "manor" ? 6 : g.Key == "farmhouse" ? 3 : 1; if (g.Count() >= 4) t += 0.5; } return t; }
        public int Rank() { double c = Comfort(); int r = 0; for (int i = 0; i < Ranks.Length; i++) if (c >= Ranks[i].at) r = i; return r; }
        public bool Open(string k) { var q = Get(k); if (!string.IsNullOrEmpty(q.need)) return has.Contains(q.need); return dream || q.rank <= Math.Max(Rank(), top); }
        public int Cost(string k) => dream ? 0 : Get(k).cost;

        // can it stand there? null, or why not. but: the piece being moved
        public string Why(string k, double x, double z, int r, Thing but = null)
        {
            var q = Get(k); var s = Size(k, r); double hw = s.w / 2, hd = s.d / 2; int wet = 0; var c = new (double, double)[] { (0, 0), (-hw, -hd), (hw, -hd), (-hw, hd), (hw, hd), (0, -hd), (0, hd), (-hw, 0), (hw, 0) };
            foreach (var (cx, cz) in c)
            {
                double a = x + cx, b = z + cz; if (Hyp(a, b) > RingR(a, b) - Edge) return "Too near the old trees"; if (b > Bluff) return "The bluff's in the way"; if (InPool(a, b, 0.6) || InPond(a, b, 0.6)) return "That's water";
                if (Seg(a, b, Rill) < 0.9) wet++; if (!q.path && q.solid && Seg(a, b, Lane) < 1.5) return "Keep the lane clear";
            }
            if (q.over) { if (Seg(x, z, Rill) > 0.8) return "It goes over the rill"; } else if (wet > 0 && !q.path) return "The rill runs there"; else if (wet > 0) return "Use a footbridge there";
            foreach (var o in items)
            {
                if (but != null && o.i == but.i) continue; var p = Get(o.k); if (p.path != q.path) { if (q.path ? !p.solid && !p.field : !q.solid && !q.field) continue; }
                s = Size(o.k, o.r); if (Math.Abs(o.x - x) < hw + s.w / 2 - 0.05 && Math.Abs(o.z - z) < hd + s.d / 2 - 0.05) return "Something's there already";
            }
            return null;
        }
        public Thing Place(string k, double x, double z, int r)
        {
            var q = Get(k); if (!Open(k) || Why(k, x, z, r) != null || gold < Cost(k) || (q.most > 0 && Count(k) >= q.most)) return null; gold -= Cost(k);
            var o = new Thing { i = next++, k = k, x = x, z = z, r = r }; if (q.gives != null) o.d = day; items.Add(o); Grown(); return o;
        }
        public bool Move(Thing o, double x, double z, int r) { if (Why(o.k, x, z, r, o) != null) return false; o.x = x; o.z = z; o.r = r; return true; }
        public bool Away(Thing o) { if (Get(o.k).home) return false; items.RemoveAll(i => i.i == o.i); gold += Cost(o.k); return true; }   // what he paid comes back
        public Thing House() { foreach (var i in items) if (Get(i.k).home) return i; return null; }
        public string Rebuild(string k) { var old = House(); if (old == null || old.k == k || !Open(k) || gold < Cost(k)) return "no"; string y = Why(k, old.x, old.z, old.r, old); if (y != null) return y; gold -= Cost(k); old.k = k; Grown(); return null; }
        void Grown() { int t = Rank(); if (t > top) { top = t; log.Add(new Event { e = "rank", r = t }); } }
        bool Close(Thing o, string k, double m) { foreach (var i in items) if (i.k == k && Hyp(i.x - o.x, i.z - o.z) <= m) return true; return false; }
        public bool By(Thing o, string k) => Close(o, k, Get(k).near);
        public bool Blossom(Thing o) { foreach (var i in items) { var q = Get(i.k); if ((q.bloom || (q.fruit != null && q.fruit != "grape" && i.g >= q.grow)) && Hyp(i.x - o.x, i.z - o.z) <= 14) return true; } return false; }

        // ---------- the work ----------
        public bool Ripe(Thing o) => o.c != "" && o.g >= CropOf(o.c).days;
        public bool Sow(Thing o, string c) { var q = CropOf(c); if (o.c != "" || (!dream && gold < q.seed)) return false; if (!dream) gold -= q.seed; o.c = c; o.g = 0; o.w = rain > 0 ? 0.5 : 0; sow++; return true; }
        public bool Water(Thing o) { if (o.c == "" || o.w > 0.45) return false; o.w = 0.6; water++; return true; }
        void Put(string k, int n) { bag.TryGetValue(k, out int had); bag[k] = had + n; }
        public (string what, int n) Gather(Thing o) { if (!Ripe(o)) return (null, 0); var q = CropOf(o.c); int n = q.many + (By(o, "scarecrow") ? 1 : 0); string what = o.c; Put(q.grain && By(o, "mill") ? what + "+" : what, n); o.c = ""; o.g = 0; o.w = 0; gather++; return (what, n); }
        public (string what, int n) Pick(Thing o) { var q = Get(o.k); string w = q.fruit ?? q.gives; if (w == null || o.n == 0) return (null, 0); int n = o.n; o.n = 0; Put(w, n); return (w, n); }
        double Price(string k) { string b = k.Replace("+", ""); return PriceOf(b) * (k != b ? 1.5 : 1) * (Count("barn") > 0 ? 1.1 : 1); }
        public int Worth() { double t = 0; foreach (var b in bag) t += b.Value * Price(b.Key); return (int)Math.Floor(t + 0.500001); }
        public int Sell() { int g = Worth(); if (g == 0) return 0; gold += g; bag.Clear(); sell++; return g; }

        // ---------- time ---------- one day is eight minutes. dt in seconds
        public void Tick(double dt)
        {
            double d = dt / Day; clock += dt; if (rain > 0) rain -= dt;
            foreach (var o in items)
            {
                var q = Get(o.k);
                if (q.field && o.c != "") { if (rain > 0 || By(o, "well")) o.w = Math.Max(o.w, 0.12); bool was = Ripe(o); double wet = Math.Min(d, o.w); o.g += (wet + (d - wet) * 0.35) * (By(o, "glasshouse") ? 1.25 : 1); o.w = Math.Max(0, o.w - d); if (!was && Ripe(o)) log.Add(new Event { e = "ripe", i = o.i }); }
                if (q.fruit != null && o.g < q.grow) { o.g = Math.Min(q.grow, o.g + d); if (o.g >= q.grow) { o.n = q.many; log.Add(new Event { e = "ripe", i = o.i }); } }
            }
            while (clock >= Day) { clock -= Day; Dawn(); }
            foreach (var (id, name, pay) in Goals) if (!goals.Contains(id) && Reached(id)) { goals.Add(id); gold += pay; log.Add(new Event { e = "goal", name = name, gold = pay }); }
        }
        bool Reached(string id)
        {
            switch (id)
            {
                case "sow": return sow > 0; case "water": return water > 0; case "gather": return gather > 0; case "stand": return sell > 0; case "hens": return Count("coop") > 0; case "cave": return cave > 0; case "path": return Count("dirt") + Count("stone") >= 10;
                case "orchard": return Count("apple") + Count("pear") >= 5; case "bees": foreach (var i in items) if (i.k == "hive" && Blossom(i)) return true; return false; case "house": return Count("farmhouse") + Count("manor") > 0; case "rest": return sit > 0; case "supper": return sup > 0; case "eden": return Rank() >= 4;
            }
            return false;
        }
        void Dawn()
        {
            day++; foreach (var o in items) { var q = Get(o.k); if (q.fruit != null && o.g >= q.grow) o.n = Math.Min(q.many * 2, o.n + q.many + (Close(o, "hive", 14) ? 1 : 0)); if (q.gives != null && day - o.d >= q.every) { o.d = day; int n = q.many * (o.k == "hive" && Blossom(o) ? 2 : 1); o.n = Math.Min(n * 3, o.n + n); } }
            rain = rnd() < 0.18 ? Day * (0.12 + rnd() * 0.15) : 0; log.Add(new Event { e = "dawn", rain = rain > 0 });
        }

        // ---------- kept in the save as one line ----------
        static string N(double v) => v.ToString("0.####", CultureInfo.InvariantCulture); static double D(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : 0; static int I(string s) => (int)D(s);
        public string Pack()
        {
            var b = new StringBuilder("1|"); b.Append(string.Join(",", new[] { N(clock), N(rain), day.ToString(), next.ToString(), top.ToString(), sow.ToString(), water.ToString(), gather.ToString(), sell.ToString(), sit.ToString(), cave.ToString(), sup.ToString() })).Append('|');
            b.Append(string.Join(",", bag.Select(g => g.Key + "=" + g.Value))).Append('|').Append(string.Join(",", goals)).Append('|').Append(string.Join(",", has)).Append('|');
            b.Append(string.Join(";", items.Select(o => string.Join(",", new[] { o.i.ToString(), o.k, N(o.x), N(o.z), o.r.ToString(), o.c, N(o.g), N(o.w), o.n.ToString(), o.d.ToString() })))); return b.ToString();
        }
        public static Farm Unpack(string s, Func<double> random)
        {
            var p = s.Split('|'); if (p.Length < 6 || p[0] != "1") return null; var f = new Farm(random); var a = p[1].Split(','); if (a.Length < 11) return null;
            f.clock = D(a[0]); f.rain = D(a[1]); f.day = I(a[2]); f.next = I(a[3]); f.top = I(a[4]); f.sow = I(a[5]); f.water = I(a[6]); f.gather = I(a[7]); f.sell = I(a[8]); f.sit = I(a[9]); f.cave = I(a[10]); if (a.Length > 11) f.sup = I(a[11]);
            foreach (var g in p[2].Split(',')) { int e = g.IndexOf('='); if (e > 0) f.bag[g.Substring(0, e)] = I(g.Substring(e + 1)); } foreach (var g in p[3].Split(',')) if (g != "") f.goals.Add(g); foreach (var g in p[4].Split(',')) if (g != "") f.has.Add(g);
            f.items.Clear(); foreach (var t in p[5].Split(';')) { var q = t.Split(','); if (q.Length < 10 || Get(q[1]) == null) continue; f.items.Add(new Thing { i = I(q[0]), k = q[1], x = D(q[2]), z = D(q[3]), r = I(q[4]), c = q[5], g = D(q[6]), w = D(q[7]), n = I(q[8]), d = I(q[9]) }); }
            return f.House() == null ? null : f;
        }
    }

    // ---------- the household's hours (Web/homestead/home.js) ----------
    public const double Wake = 0.275, Out = 0.335, Noon = 0.5, Back = 0.535, Supper = 0.74, After = 0.82, Bed = 0.905;
    public static string Phase(double f) => f >= Bed || f < Wake ? "bed" : f >= After ? "after" : f >= Supper ? "supper" : f < Out ? "home" : f >= Noon && f < Back ? "home" : f < Noon ? "am" : "pm";
    // Father, Mother and Tobias in the cottage; the twins and Madison once there's a farmhouse; a friend at the manor one night in three; Hal with a barn
    public static bool Lives(string who, string house, int day, bool barn) => who == "hal" ? barn : who == "matthew" || who == "joshua" ? house == "manor" && day % 3 == 0 && (who == "joshua") == (day / 3 % 2 == 1) : who == "aldric" || who == "elara" || who == "tobias" || house != "cottage";
}
