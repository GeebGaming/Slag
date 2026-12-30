using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    public enum LootKind { Paint, Flame, Topper, Start, Card, Car }

    /// <summary>Everything besides guns that a player can earn or buy: special paints, boost flames, car toppers, head starts, upgrade cards
    /// and the secret car. Milestones read the lifetime counts in Career, so nothing here is lost when a run ends.</summary>
    public static class Loot
    {
        public class Item
        {
            public LootKind kind; public int id; public string name, text, stat = "", how = ""; public int goal, cost; public Color tint = Color.white;
            /// <summary>Never change a key after release: it is what the save remembers.</summary>
            public string Key { get { return kind.ToString().ToLower() + id; } }
            public int Have { get { return Mathf.Min(goal, Career.Get(stat)); } }
            public bool Done { get { return cost > 0 ? PlayerPrefs.GetInt("own_" + Key, 0) == 1 : goal == 0 || Career.Get(stat) >= goal; } }
            public bool New { get { return Done && (goal > 0 || cost > 0) && !(";" + PlayerPrefs.GetString("loot_seen", "") + ";").Contains(";" + Key + ";"); } }
        }
        static Item M(LootKind k, int id, string name, int tint, string text, string stat, int goal, string how) { return new Item { kind = k, id = id, name = name, text = text, stat = stat, goal = goal, how = how, tint = District.Rgb(tint) }; }
        static Item B(LootKind k, int id, string name, int tint, string text, int cost) { return new Item { kind = k, id = id, name = name, text = text, cost = cost, tint = District.Rgb(tint) }; }
        const LootKind P = LootKind.Paint, F = LootKind.Flame, T = LootKind.Topper, S = LootKind.Start, C = LootKind.Card;

        public static readonly Item[] All =
        {
            M(P, 10, "CANDY RED", 0xC01028, "Deep metallic red", "wrecks", 100, "Wreck 100 rivals"),
            M(P, 11, "MIDNIGHT", 0x16265E, "Metallic navy", "runs", 10, "Finish 10 runs"),
            M(P, 12, "PEARL", 0xE9E4F5, "White with a soft shine", "tricks", 25, "Land 25 flip tricks"),
            M(P, 13, "HOT PINK", 0xFF3FA0, "Impossible to miss", "rams", 20, "Wreck 20 rivals by ramming"),
            M(P, 14, "ROSE COPPER", 0xC9745A, "Polished copper", "range", 1, "Hit every target in a range"),
            M(P, 15, "BLACKOUT", 0x15171A, "Flat black, no shine at all", "dm", 3, "Win 3 deathmatches"),
            B(P, 16, "CHROME", 0xD9DEE4, "Mirror-polished steel", 300),
            M(P, 17, "TOXIC", 0x9DFF1F, "Glows in the dark", "bosses", 6, "Beat 6 bosses"),
            M(P, 18, "MOLTEN", 0x3B1C14, "Still hot from the furnace", "wins", 2, "Win 2 runs"),
            B(P, 19, "SOLID GOLD", 0xFFC23D, "Tasteful? No. Gold? Yes.", 1000),

            M(F, 0, "TORCH BLUE", 0x3A7BFF, "The standard burn", "", 0, ""),
            M(F, 1, "GREEN", 0x28FF4A, "Copper in the fuel", "wrecks", 200, "Wreck 200 rivals"),
            M(F, 2, "PURPLE", 0x9A35FF, "Looks expensive", "clean", 50, "Land 50 clean kills"),
            B(F, 3, "PINK", 0xFF3FB4, "Goes with everything", 150),
            M(F, 4, "GOLD", 0xFFAA1C, "A champion's exhaust", "dm", 10, "Win 10 deathmatches"),
            M(F, 5, "BLOOD RED", 0xFF1C12, "Bosses see this last", "bosses", 10, "Beat 10 bosses"),
            M(F, 6, "WHITE HOT", 0xD6E6FF, "Hotter than hot", "tricks", 100, "Land 100 flip tricks"),

            M(T, 1, "TRAFFIC CONE", 0xFF6A1A, "Stolen, obviously", "runs", 1, "Finish a run"),
            M(T, 2, "WIND-UP KEY", 0xE0B040, "Never stops turning", "tricks", 10, "Land 10 flip tricks"),
            M(T, 3, "BULL HORNS", 0xEADFC4, "Point them at people", "rams", 50, "Wreck 50 rivals by ramming"),
            M(T, 4, "SPIKES", 0xD02A2A, "A mohawk for your car", "wrecks", 500, "Wreck 500 rivals"),
            B(T, 5, "DISCO BALL", 0xC8D4E6, "Every fight is a party", 200),
            M(T, 6, "RUNE STONE", 0x4FF0C0, "Dug up in the Green Vale", "vale", 1, "Follow a mossy old stone"),
            M(T, 7, "CROWN", 0xFFC23D, "For whoever beats Magnus Vance", "wins", 1, "Win a run"),
            M(T, 8, "CHAMPION'S CUP", 0xFFD25A, "Trophy number 413", "heat", 3, "Win a run at Heat 2"),

            M(S, 1, "POCKET CHANGE", 0xFFAE39, "Start every run with 40 extra scrap", "runs", 5, "Finish 5 runs"),
            M(S, 2, "TOOLBOX", 0xABC3D6, "Start every run with a random common upgrade", "wrecks", 150, "Wreck 150 rivals"),
            M(S, 3, "MINE CRATE", 0xFF6630, "Start every run with the Mine Layer upgrade", "range", 2, "Clear 2 target ranges"),
            M(S, 4, "WELDER'S BAG", 0x60DFBB, "Start every run with the Field Welds upgrade", "bosses", 5, "Beat 5 bosses"),
            M(S, 5, "SPARE GUN", 0x5FE0FF, "Start every run with a second random gun", "clean", 200, "Land 200 clean kills"),
            B(S, 6, "TROPHY CASE", 0x50B5FF, "Start every run with a random rare upgrade", 500),

            M(C, 0, "FULL TANK", 0xABC3D6, "", "runs", 15, "Finish 15 runs"),
            M(C, 1, "BRICK WALL", 0x50B5FF, "", "rams", 35, "Wreck 35 rivals by ramming"),
            M(C, 2, "CLEAN CUTS", 0x50B5FF, "", "clean", 75, "Land 75 clean kills"),
            M(C, 3, "LUCKY NUT", 0x50B5FF, "", "chrome", 4000, "Earn 4000 chrome in total"),
            M(C, 4, "WAR MACHINE", 0xFFAE39, "", "bosses", 8, "Beat 8 bosses"),
            M(C, 5, "MELTER CORE", 0xFFAE39, "", "wins", 1, "Win a run"),

            M(LootKind.Car, 10, "KINGPIN", 0xFFC23D, "Magnus Vance's own limousine", "wins", 1, "Win a run"),
        };
        public static Item Find(LootKind k, int id) { foreach (var i in All) if (i.kind == k && i.id == id) return i; return null; }
        /// <summary>How many are earned, out of how many, and how many the player has not looked at yet.</summary>
        public static void Count(out int done, out int total, out int fresh) { done = total = fresh = 0; foreach (var i in All) { if (i.goal == 0 && i.cost == 0) continue; total++; if (i.Done) done++; if (i.kind != LootKind.Car && i.New) fresh++; } }
        public static bool AnyNew(LootKind k) { foreach (var i in All) if (i.kind == k && i.New) return true; return false; }
        public static void Seen(LootKind k) { string s = PlayerPrefs.GetString("loot_seen", ""); foreach (var i in All) if (i.kind == k && i.New) s += (s == "" ? "" : ";") + i.Key; PlayerPrefs.SetString("loot_seen", s); }

        /// <summary>Earned since the last results screen.</summary>
        public static readonly List<Item> Fresh = new List<Item>();
        /// <summary>Career calls this whenever a lifetime count goes up.</summary>
        public static void Reached(string stat, int was, int now)
        {
            Item last = null; int n = 0; foreach (var i in All) if (i.goal > 0 && i.stat == stat && was < i.goal && now >= i.goal) { Fresh.Add(i); last = i; n++; }
            if (last == null) return; PlayerPrefs.Save(); HUD.Toast("NEW " + Label(last.kind) + ": " + last.name + (n > 1 ? " AND " + (n - 1) + " MORE" : ""), Kit.Gold); AudioMan.UI("win", .7f);
        }
        public static string Label(LootKind k) { return k == LootKind.Flame ? "BOOST FLAME" : k == LootKind.Start ? "HEAD START" : k == LootKind.Card ? "UPGRADE CARD" : k.ToString().ToUpper(); }
        /// <summary>The unfinished milestone the player is closest to, by share done. Null when everything is earned.</summary>
        public static Item Next() { Item best = null; float b = -1; foreach (var i in All) { if (i.goal == 0 || i.Done) continue; float f = i.Have / (float)i.goal; if (f > b) { b = f; best = i; } } return best; }
        public static bool Buy(Item i) { if (i.cost <= 0 || i.Done || GameManager.Chrome < i.cost) return false; GameManager.Chrome -= i.cost; PlayerPrefs.SetInt("own_" + i.Key, 1); PlayerPrefs.Save(); return true; }

        // ---- what is fitted
        /// <summary>The Arsenal shows an item on the car while it is highlighted, earned or not. Always null outside that page.</summary>
        public static Item Try;
        static string Slot(LootKind k) { return k == LootKind.Flame ? "flame" : k == LootKind.Topper ? "topper" : "headstart"; }
        /// <summary>The fitted flame, topper or head start; 0 for none (or the standard flame).</summary>
        public static int Fitted(LootKind k) { int id = PlayerPrefs.GetInt(Slot(k), 0); var i = Find(k, id); return i != null && i.Done ? id : 0; }
        public static void Fit(LootKind k, int id) { PlayerPrefs.SetInt(Slot(k), id); PlayerPrefs.Save(); }
        static int Shown(LootKind k) { return Try != null && Try.kind == k ? Try.id : Fitted(k); }

        /// <summary>Puts the player's flame and topper on a car. rig.skin still holds the whole body, so the topper finds the trunk or hood surface.
        /// In a fight it rides on the panel that can fall off, and goes with it.</summary>
        public static void Dress(VehicleRig rig) { Dress(rig, Shown(LootKind.Flame), Shown(LootKind.Topper)); }
        public static void Dress(VehicleRig rig, int flame, int id)
        {
            rig.flame = flame; if (id == 0 || !rig.skin) return; bool front = id == 3; var b = rig.bounds; float fz = -99, rz = 99; foreach (var p in rig.pivots) { fz = Mathf.Max(fz, p.z); rz = Mathf.Min(rz, p.z); }
            float z = front ? Mathf.Lerp(fz, b.max.z, .2f) : Mathf.Lerp(rz, b.min.z, .25f), y = Top(rig.skin, z), wing = Mathf.Lerp(rz, b.min.z, .65f); if (!front && Top(rig.skin, wing) > y + .3f) { z = wing; y = Top(rig.skin, z); } /* on top of a spoiler, not through it */ float size = rig.socket && y > rig.socket.localPosition.y - .3f ? .6f : 1; /* tall backs get a small one, so the gun can swing over it */
            Transform on = rig.body; foreach (Transform t in rig.body) if (t.name == (front ? "HOOD" : "TRUNK")) on = t;
            var root = new GameObject("Topper").transform; root.SetParent(rig.body, false); root.localPosition = new Vector3(0, y - .03f, z); root.localScale = Vector3.one * size; if (on != rig.body) root.SetParent(on, true); Build(id, root);
        }
        /// <summary>Height of the body surface on the centre line.</summary>
        static float Top(Mesh m, float z)
        {
            string k = m.GetInstanceID() + "/" + z; if (tops.TryGetValue(k, out float y)) return y; var v = m.vertices; var t = m.triangles; y = -9; const float X = .013f;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-7f) continue;
                float u = ((b.z - c.z) * (X - c.x) + (c.x - b.x) * (z - c.z)) / d, w = ((c.z - a.z) * (X - c.x) + (a.x - c.x) * (z - c.z)) / d; if (u < -.001f || w < -.001f || u + w > 1.001f) continue; y = Mathf.Max(y, u * a.y + w * b.y + (1 - u - w) * c.y);
            }
            if (y < -8) y = m.bounds.center.y; return tops[k] = y;
        }
        static readonly Dictionary<string, float> tops = new Dictionary<string, float>();

        static Mesh box, ball; static readonly Dictionary<string, Mesh> rods = new Dictionary<string, Mesh>();
        static void Block(Transform p, Material m, Vector3 at, Vector3 size, float yaw = 0) { if (!box) box = Geo.Box(Vector3.one); Geo.Obj("Topper part", box, m, p, at, Quaternion.Euler(0, yaw, 0)).transform.localScale = size; }
        /// <summary>A tapering rod from a to b.</summary>
        static void Rod(Transform p, Material m, Vector3 a, Vector3 b, float r0, float r1, int sides = 10)
        {
            float h = (b - a).magnitude; string k = r0 + "/" + r1 + "/" + h.ToString("0.000") + "/" + sides; if (!rods.TryGetValue(k, out var mesh) || !mesh) rods[k] = mesh = Geo.Cylinder(r0, h, sides, r1);
            Geo.Obj("Topper part", mesh, m, p, (a + b) / 2, Quaternion.FromToRotation(Vector3.up, b - a));
        }
        static void Ball(Transform p, Material m, Vector3 at, float r) { if (!ball) ball = Geo.Puff(); Geo.Obj("Topper part", ball, m, p, at, Quaternion.identity).transform.localScale = Vector3.one * (r / Mathf.Max(.01f, ball.bounds.extents.y)); }

        static void Build(int id, Transform p)
        {
            Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); } var gold = Assets.Surface("", new Color(1, .72f, .2f), .8f, .9f); var steel = Assets.Surface("", new Color(.62f, .66f, .72f), .7f, .8f); var dark = Assets.Flat(0x1B222B, 0, .4f);
            switch (id)
            {
                case 1: { var o = Assets.Flat(0xFF6A1A); var w = Assets.Flat(0xF2F2EE, 0, .5f); Block(p, o, V(0, .05f, 0), V(.62f, .08f, .62f)); Rod(p, o, V(0, .08f, 0), V(0, .32f, 0), .23f, .165f, 14); Rod(p, w, V(0, .32f, 0), V(0, .5f, 0), .165f, .115f, 14); Rod(p, o, V(0, .5f, 0), V(0, .78f, 0), .115f, .045f, 14); break; }
                case 2: { Rod(p, steel, V(0, 0, 0), V(0, .16f, 0), .16f, .13f); var k = new GameObject("Key").transform; k.SetParent(p, false); k.gameObject.AddComponent<Twirl>().speed = 120; Rod(k, gold, V(0, .1f, 0), V(0, .6f, 0), .055f, .055f); for (int s = -1; s <= 1; s += 2) { Rod(k, gold, V(s * .25f, .72f, -.05f), V(s * .25f, .72f, .05f), .24f, .24f, 16); Rod(k, dark, V(s * .25f, .72f, -.056f), V(s * .25f, .72f, .056f), .11f, .11f, 12); } break; }
                case 3: { var bone = Assets.Flat(0xEADFC4, 0, .45f); var tip = Assets.Flat(0x3A2E26, 0, .5f); Rod(p, dark, V(-.24f, .12f, 0), V(.24f, .12f, 0), .13f, .13f); for (int s = -1; s <= 1; s += 2) { Rod(p, bone, V(s * .2f, .12f, 0), V(s * .56f, .2f, .04f), .115f, .1f); Rod(p, bone, V(s * .54f, .18f, .04f), V(s * .78f, .46f, .1f), .1f, .07f); Rod(p, tip, V(s * .77f, .44f, .1f), V(s * .74f, .8f, .2f), .07f, .008f); } break; }
                case 4: { var red = Assets.Flat(0xD02A2A, 0, .5f); Block(p, dark, V(0, .05f, 0), V(.2f, .08f, 1.1f)); for (int i = 0; i < 5; i++) { float z = (i - 2) * .22f, h = .72f - Mathf.Abs(i - 2) * .11f; Rod(p, red, V(0, .06f, z), V(0, h, z - .12f), .1f, .008f, 8); } break; }
                case 5: { Rod(p, steel, V(0, 0, 0), V(0, .3f, 0), .05f, .05f); var k = new GameObject("Disco").transform; k.SetParent(p, false); k.localPosition = V(0, .6f, 0); k.gameObject.AddComponent<Twirl>().speed = 70; Ball(k, Assets.Surface("", new Color(.3f, .33f, .4f), .7f, .9f), Vector3.zero, .31f);
                    Color[] c = { new Color(.95f, .97f, 1), new Color(1, .45f, .75f), new Color(.45f, .85f, 1), new Color(1, .82f, .35f) }; int n = 0; for (int r = -2; r <= 2; r++) { float e = r * 32 * Mathf.Deg2Rad; int q = r == 0 ? 10 : Mathf.Abs(r) == 1 ? 8 : 5; for (int i = 0; i < q; i++) { float a = (i + (r & 1) * .5f) / q * 360; var d = Quaternion.Euler(0, a, 0) * V(0, Mathf.Sin(e), Mathf.Cos(e)); int j = n++ % 7; if (!box) box = Geo.Box(Vector3.one); var col = c[j == 2 ? 1 : j == 4 ? 2 : j == 6 ? 3 : 0]; Geo.Obj("Topper part", box, Assets.Surface("", col, .8f, .5f, j == 0 || col != c[0] ? .9f : 0), k, d * .3f, Quaternion.LookRotation(d)).transform.localScale = V(.12f, .12f, .05f); } } break; }
                case 6: { var stone = Assets.Flat(0x6F7A72); var glow = Assets.Flat(0x4FF0C0, 2.2f); Block(p, Assets.Flat(0x4F6B3E), V(0, .05f, 0), V(.62f, .1f, .5f)); Rod(p, stone, V(0, .06f, 0), V(.03f, .95f, 0), .3f, .19f, 5); for (int s = -1; s <= 1; s += 2) { Block(p, glow, V(.01f, .5f, s * .235f), V(.05f, .42f, .05f)); Block(p, glow, V(.07f, .6f, s * .23f), V(.16f, .05f, .05f)); Block(p, glow, V(-.05f, .42f, s * .235f), V(.14f, .05f, .05f)); } break; }
                case 7: { Rod(p, Assets.Flat(0x7A1F3D), V(0, 0, 0), V(0, .3f, 0), .29f, .27f, 14); Rod(p, gold, V(0, 0, 0), V(0, .2f, 0), .33f, .35f, 14); for (int i = 0; i < 6; i++) { var d = Quaternion.Euler(0, i * 60, 0) * Vector3.forward; Rod(p, gold, d * .3f + Vector3.up * .16f, d * .39f + Vector3.up * .5f, .1f, .02f, 6); Ball(p, i % 2 == 0 ? Assets.Flat(0xE0203A, .8f, .8f) : Assets.Flat(0x2E7BFF, .8f, .8f), d * .4f + Vector3.up * .53f, .05f); } break; }
                case 8: { Block(p, dark, V(0, .08f, 0), V(.42f, .16f, .42f)); Block(p, gold, V(0, .08f, 0), V(.3f, .08f, .44f)); Rod(p, gold, V(0, .16f, 0), V(0, .36f, 0), .1f, .05f); Rod(p, gold, V(0, .36f, 0), V(0, .52f, 0), .08f, .25f, 16); Rod(p, gold, V(0, .52f, 0), V(0, .82f, 0), .25f, .3f, 16); for (int s = -1; s <= 1; s += 2) { Rod(p, gold, V(s * .27f, .74f, 0), V(s * .46f, .7f, 0), .032f, .032f, 6); Rod(p, gold, V(s * .46f, .72f, 0), V(s * .4f, .5f, 0), .032f, .032f, 6); Rod(p, gold, V(s * .4f, .5f, 0), V(s * .2f, .45f, 0), .032f, .032f, 6); } break; }
            }
        }

        /// <summary>The fitted head start, applied once to a brand-new run. Daily runs and co-op never get one, so they stay fair.</summary>
        public static void HeadStart(RunState r)
        {
            var g = r.Rng(8181); Upgrade Any(Rarity q) { var l = new List<Upgrade>(); foreach (var u in Upgrade.Pool(false)) if (u.rarity == q && u.id != "mirror") l.Add(u); return l[g.Next(l.Count)]; }
            switch (Fitted(LootKind.Start))
            {
                case 1: r.scrap += 40; break; case 2: r.ups.Add(Any(Rarity.Common).id); break; case 3: r.ups.Add("mines"); break; case 4: r.ups.Add("weld"); break; case 6: r.ups.Add(Any(Rarity.Rare).id); break;
                case 5: for (int i = 0; i < 200; i++) { int w = r.Gun(g); if (r.weapons[w] == 0) { r.weapons[w] = 1; break; } } break;
            }
        }
    }

    /// <summary>Turns a topper part around its own upright axis.</summary>
    public class Twirl : MonoBehaviour { public float speed = 90; void Update() { transform.Rotate(0, speed * Time.deltaTime, 0, Space.Self); } }
}
