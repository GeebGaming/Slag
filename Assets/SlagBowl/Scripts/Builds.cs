using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    /// <summary>The seven builds. Most upgrade cards belong to one or two of them.</summary>
    public enum Kin { Storm, Ball, Sideways, Tricks, Arsenal, Air, Legs }

    /// <summary>A build: a group of cards that work together. Fitting 3 of its cards (copies count) unlocks a bonus, 6 a second one.
    /// The numbers live here, next to the text that quotes them; what the bonuses do is in Vehicle below.</summary>
    public class BuildSet
    {
        public const int First = 3, Kinds = 7; public static int Second = 6;
        public const float FocusHit = .01f, FocusMax = .5f, FocusKeep = 3, RamTurbo = 12, RamStep = .1f, RamMax = 1, DriftDamage = .25f, DriftTime = 4, DirtyDamage = .2f, MineEvery = 10, SwapDamage = .4f, AirGuard = .5f, LandTime = 2, HurtRecharge = .5f, CheatShield = 2.5f;
        /// <summary>How often a reward slot is drawn from the builds you have started, and how much a finished build still pulls.</summary>
        public static double Lean = .15; const int DonePull = 1;

        public Kin kin; public string name, about, first, second; public Color tint; public string[] ids;
        static BuildSet B(Kin k, string name, int hex, string about, string first, string second, params string[] ids) { return new BuildSet { kin = k, name = name, tint = District.Rgb(hex), about = about, first = first, second = second, ids = ids }; }
        static string P(float f) { return Mathf.RoundToInt(f * 100) + "%"; }

        public static readonly BuildSet[] All =
        {
            B(Kin.Storm, "BULLET STORM", 0xFFD257, "Machine gun", "Machine gun hits on the same rival add " + P(FocusHit) + " damage each, up to " + P(FocusMax), "Your machine gun never overheats", "hot", "cold", "tracer", "shock", "chill", "rear", "fan", "rico", "pierce", "gatling", "tips", "redhot", "core"),
            B(Kin.Ball, "WRECKING BALL", 0xFF7A4A, "Ramming and flail", "Ramming a rival gives back " + RamTurbo + " turbo", "Every ram adds " + P(RamStep) + " ram and flail damage, up to double", "ram", "eater", "dozer", "spite", "titan", "flail", "rhino", "brick", "weight", "sling", "dive"),
            B(Kin.Sideways, "SIDEWAYS", 0x5FE0FF, "Drifting", "+" + P(DriftDamage) + " damage for " + DriftTime + " seconds after a drift boost", "Red drift boosts reload one charge in every gun", "nitro", "sparks", "loader", "drifts", "trail", "rhino", "tank", "sling"),
            B(Kin.Tricks, "DIRTY TRICKS", 0x8BE04E, "Oil, sludge, mines and fire", "+" + P(DirtyDamage) + " damage to rivals that are burning, poisoned, slowed or on oil", "A new mine every " + MineEvery + " seconds, and the oil tank refills twice as fast", "mines", "cluster", "oil", "sludge", "trail", "tracer", "chill", "chem", "core"),
            B(Kin.Arsenal, "HEAVY ARSENAL", 0xC79BFF, "Roof guns", "The first shot after you switch roof guns does " + P(SwapDamage) + " more damage", "Wrecking a rival with a roof gun gives the charge back", "iron", "hands", "barrels", "spare", "echo", "tscope", "xray", "predator", "last", "cuts", "war"),
            B(Kin.Air, "AIR SHOW", 0x7FB2FF, "Jumps and flips", "Landing a flip reloads one charge in the gun you have out", "Take half damage in the air and for " + LandTime + " seconds after you land", "slam", "hang", "stunt", "high", "dive"),
            B(Kin.Legs, "LAST LEGS", 0xFF5C7A, "Low armor, big hits", "Guns recharge " + P(HurtRecharge) + " faster below half armor", "Once a fight, survive a hit that would wreck you", "scope", "glass", "rage", "exec", "reflex", "adren", "cuts", "weld", "leech"),
        };
        public static BuildSet Get(Kin k) { return All[(int)k]; }
        public bool Has(string id) { return System.Array.IndexOf(ids, id) >= 0; }
        /// <summary>The builds a card belongs to: none, one or two.</summary>
        public static List<BuildSet> Of(string id) { var l = new List<BuildSet>(); foreach (var b in All) if (b.Has(id)) l.Add(b); return l; }
        public int Count(RunState r) { int n = 0; foreach (var u in r.ups) if (Has(u)) n++; return n; }
        /// <summary>"2/3", then "4/6", then "COMPLETE".</summary>
        public static string Mark(int n) { return n >= Second ? "COMPLETE" : n + "/" + (n >= First ? Second : First); }

        /// <summary>A started build, picked at random; the more cards it has, the likelier. Null when nothing is started.</summary>
        public static BuildSet Pick(RunState r, System.Random g)
        {
            int total = 0; var w = new int[Kinds]; for (int i = 0; i < Kinds; i++) { int n = All[i].Count(r); w[i] = n >= Second ? DonePull : n; total += w[i]; }
            if (total == 0) return null; int x = g.Next(total); for (int i = 0; i < Kinds; i++) if ((x -= w[i]) < 0) return All[i]; return null;
        }

        /// <summary>The lines about builds on a reward card. add is 1 while the card is still on offer, 0 once it is fitted.</summary>
        public static string CardText(string id, RunState r, int add)
        {
            var sets = Of(id); if (sets.Count == 0) return ""; var b = new System.Text.StringBuilder();
            foreach (var s in sets) { int n = s.Count(r) + add; if (b.Length > 0) b.Append("  ·  "); b.Append("<color=#" + ColorUtility.ToHtmlStringRGB(s.tint) + ">" + s.name + " " + Mark(n) + "</color>"); }
            string next = NextBonus(id, r, add, out bool now); return next == "" ? b.ToString() : b + "\n" + (now ? "<color=#FFAE39>" + next + "</color>" : next);
        }
        /// <summary>The bonus a card unlocks, or else the one it brings closer in the build that has the most cards. now: the card unlocks it. Empty when that build is past its last bonus.</summary>
        public static string NextBonus(string id, RunState r, int add, out bool now)
        {
            BuildSet lead = null; int most = -1, best = -1; foreach (var s in Of(id)) { int n = s.Count(r) + add, worth = n == First || n == Second ? 100 + n : n; if (worth > best) { best = worth; most = n; lead = s; } }
            now = most == First || most == Second; if (lead == null || most > Second) return ""; string what = most <= First ? lead.first : lead.second; return now ? "UNLOCKED: " + what : "At " + (most < First ? First : Second) + ": " + what;
        }
        /// <summary>One line with the builds that are under way, the fullest first.</summary>
        public static string Summary(RunState r)
        {
            var l = new List<BuildSet>(All); l.RemoveAll(s => s.Count(r) < 2); l.Sort((x, y) => { int d = y.Count(r) - x.Count(r); return d != 0 ? d : x.kin - y.kin; }); var b = new System.Text.StringBuilder();
            for (int i = 0; i < l.Count && i < 4; i++) b.Append("<color=#" + ColorUtility.ToHtmlStringRGB(l[i].tint) + ">" + l[i].name + " " + Mark(l[i].Count(r)) + "</color>      "); return b.ToString();
        }
    }

    public partial class Vehicle
    {
        // what the build bonuses remember during a fight; every fight spawns a new car, so all of it starts over
        float focusHits, focusT = -99, driftUntil = -99, landedAt = -99, mineClock, critNext; int rams, lastFired = -1; bool cheated;
        /// <summary>This car has a build's first (tier 1) or second (tier 2) bonus.</summary>
        bool Kit2(Kin k, int tier) { return mods.kin[(int)k] >= (tier == 1 ? BuildSet.First : BuildSet.Second); }
        public bool NoOverheat { get { return Kit2(Kin.Storm, 2); } }
        public float TankSpeed { get { return Kit2(Kin.Tricks, 2) ? 2 : 1; } }
        public float HurtRecharge { get { return Kit2(Kin.Legs, 1) && health < maxHealth * .5f ? 1 + BuildSet.HurtRecharge : 1; } }

        void Reload(int w, float n) { if (w >= 0 && level[w] > 0) charge[w] = Mathf.Min(MaxCharge(w), charge[w] + n); }

        void TickBuild(float dt)
        {
            if (!Kit2(Kin.Tricks, 2) || !GameManager.I || !GameManager.I.Fighting || mines >= GameTuning.I.mineMax) return;
            mineClock += dt; if (mineClock < BuildSet.MineEvery) return; mineClock = 0; mines++; if (isPlayer) AudioMan.UI("pickup", .5f);
        }

        /// <summary>Extra damage this car's build does to a rival. Called once for every hit that lands.</summary>
        public float BuildDamage(Vehicle victim, string source)
        {
            float k = 1, now = Time.time; bool ram = source == "Ramming", heavy = ram || source == "Wrecking flail";
            if (source == "Machine gun")
            {
                if (mods.heatDmg > 0) k *= 1 + mods.heatDmg * heat;
                if (Kit2(Kin.Storm, 1)) { if (now - victim.focusT > BuildSet.FocusKeep) victim.focusHits = 0; k *= 1 + Mathf.Min(BuildSet.FocusMax, victim.focusHits * BuildSet.FocusHit); victim.focusHits++; victim.focusT = now; }
            }
            if (heavy)
            {
                k *= 1 + mods.deadWeight * Mathf.Max(0, mods.armor - 1); if (ram && car.MiniBoost > 0) k *= 1 + mods.slingshot;
                if (mods.diveBomb > 0 && (!car.Grounded || now - landedAt < BuildSet.LandTime)) k *= 1 + mods.diveBomb;
                if (Kit2(Kin.Ball, 2)) k *= 1 + Mathf.Min(BuildSet.RamMax, rams * BuildSet.RamStep);
                if (ram) { rams++; if (Kit2(Kin.Ball, 1)) car.turbo = Mathf.Min(100, car.turbo + BuildSet.RamTurbo); }
            }
            if (mods.chem > 0 && (source == "Fire" || source == "Toxic sludge") && victim.Burning && victim.Poisoned) k *= 1 + mods.chem;
            if (Kit2(Kin.Tricks, 1) && (victim.Burning || victim.Poisoned || victim.car.slow > .05f || victim.car.oily > 0)) k *= 1 + BuildSet.DirtyDamage;
            if (now < driftUntil) k *= 1 + BuildSet.DriftDamage; return k;
        }
        /// <summary>What the car's own build takes off a hit.</summary>
        float BuildGuard() { return Kit2(Kin.Air, 2) && (!car.Grounded || Time.time - landedAt < BuildSet.LandTime) ? BuildSet.AirGuard : 1; }
        /// <summary>Last Legs: the hit that would have wrecked the car leaves it with a sliver of armor and a moment to get away.</summary>
        bool CheatDeath(float dmg)
        {
            if (cheated || dmg < health || !Kit2(Kin.Legs, 2)) return false; cheated = true; shield = BuildSet.CheatShield; burn = poison = 0; if (isPlayer) { HUD.Toast("CHEATED DEATH", BuildSet.Get(Kin.Legs).tint); AudioMan.UI("health"); } return true;
        }
        /// <summary>Extra damage for one pull of the roof gun, worked out after the charge is spent.</summary>
        float RoofBonus()
        {
            float k = 1; if (Kit2(Kin.Arsenal, 1) && lastFired >= 0 && lastFired != current) k *= 1 + BuildSet.SwapDamage; lastFired = current;
            if (mods.lastRound > 0 && Charges(current) == 0) k *= 1 + mods.lastRound; return k;
        }
        void BuildKill(string source) { if (!Kit2(Kin.Arsenal, 2)) return; for (int i = 0; i < GameTuning.Guns; i++) if (level[i] > 0 && GameTuning.I.weapons[i].name == source) { Reload(i, 1); return; } }
        void CritMend() { if (mods.critHeal <= 0 || Time.time < critNext) return; critNext = Time.time + .5f; Mend(mods.critHeal); }
        void BuildDrift(int tier) { if (Kit2(Kin.Sideways, 1)) driftUntil = Time.time + BuildSet.DriftTime; if (tier >= 3 && Kit2(Kin.Sideways, 2)) for (int i = 0; i < GameTuning.Guns; i++) Reload(i, 1); }
        void BuildTrick() { if (Kit2(Kin.Air, 1)) Reload(current, 1); }
    }

    public partial class Menu
    {
        /// <summary>Every build, its two bonuses and how far along this run is.</summary>
        void BuildsPage(System.Action b)
        {
            New(b, .86f); var body = Body(() => BuildsPage(b)); SteelHeader(body, "BUILDS", "Fit cards from the same build to unlock its bonuses. Extra copies of a card count too."); var r = G.run; const float Wide = 1720, Step = 100;
            float free = view.y - 150 - 116, k = Mathf.Min(1.1f, (view.x - 80) / Wide, free / (BuildSet.Kinds * Step)); var list = Kit.Rect(body, "List", Kit.TC, new Vector2(0, -160 - Mathf.Max(0, free - BuildSet.Kinds * Step * k) / 2), new Vector2(Wide, BuildSet.Kinds * Step)); list.localScale = new Vector3(k, k, 1);
            for (int i = 0; i < BuildSet.Kinds; i++)
            {
                var s = BuildSet.All[i]; int n = r != null ? s.Count(r) : 0; var row = Kit.Rect(list, s.name, Kit.TL, new Vector2(0, -i * Step), new Vector2(Wide, 86)); Steel.Glass(row, Kit.CC, Vector2.zero, new Vector2(Wide, 86)); var c = n > 0 ? s.tint : Color.Lerp(s.tint, Steel.Dust, .55f); float on = n > 0 ? 1 : .6f;
                Kit.Img(row, "Tex/menu_cap" + i, new Color(on, on, on, 1), Kit.LC, new Vector2(8, 3), new Vector2(73, 80));
                Steel.Line(row, s.name, 34, n > 0 ? s.tint : Kit.Paper, Kit.LC, new Vector2(94, 15), new Vector2(230, 44)); Kit.Txt(row, s.about, 24, Steel.Dust, Kit.LC, new Vector2(94, -20), new Vector2(300, 32));
                Steel.Lamps(row, Kit.LC, new Vector2(366, 13), new Vector2(22, 14), Mathf.Min(n, BuildSet.Second), 0, BuildSet.Second, s.tint); Steel.Line(row, n >= BuildSet.Second ? "COMPLETE" : n + (n == 1 ? " CARD" : " CARDS"), 20, n > 0 ? Kit.Paper : Steel.Dust, Kit.LC, new Vector2(364, -17), new Vector2(170, 28));
                for (int q = 0; q < 2; q++)
                {
                    int need = q == 0 ? BuildSet.First : BuildSet.Second; bool got = n >= need; float x = 566 + q * 580; Kit.Img(row, null, new Color(1, 1, 1, .1f), Kit.LC, new Vector2(x - 18, 0), new Vector2(2, 58)); if (got) Kit.Img(row, "Tex/fx_glow", Steel.A(Kit.Gold, .55f), Kit.LC, new Vector2(x - 24, 0), new Vector2(92, 92));
                    Steel.Fill(row, got ? Kit.Gold : District.Rgb(0x38322C), Kit.LC, new Vector2(x, 0), new Vector2(44, 44)); Kit.Txt(row, need.ToString(), 30, got ? Kit.Deep : Steel.Dust, Kit.LC, new Vector2(x, 0), new Vector2(44, 44), TextAnchor.MiddleCenter, true); Steel.Para(row, q == 0 ? s.first : s.second, 25, 20, got ? Kit.Paper : Steel.Dust, Kit.LC, new Vector2(x + 60, 0), new Vector2(490, 74), TextAnchor.MiddleLeft);
                }
            }
            string all = ""; if (r != null) { var seen = new List<string>(); foreach (var id in r.ups) if (!seen.Contains(id)) { seen.Add(id); int c = r.Count(id); all += (all == "" ? "" : ",  ") + Upgrade.Get(id).name + (c > 1 ? " x" + c : ""); } } Steel.Para(body, all == "" ? "No upgrades fitted yet." : "<color=#FFAE39>FITTED:</color>  " + all, 25, 16, Steel.Dust, Kit.BL, new Vector2(370, 22), new Vector2(view.x - 420, 86), TextAnchor.MiddleLeft);
            Focus(Steel.Btn(body, "BACK", Kit.BL, new Vector2(60, 34), new Vector2(280, 62), b));
        }
    }
}
