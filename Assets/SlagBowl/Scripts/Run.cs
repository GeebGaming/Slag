using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlagBowl
{
    public enum Rarity { Common, Rare, Epic }

    /// <summary>Everything upgrades can change about a car. Enemies use the same class for their own scaling.</summary>
    public class Mods
    {
        public float armor = 1, damage = 1, mg = 1, special = 1, speed = 1, accel = 1, ram = 1, turbo = 1, recharge = 1, taken = 1, healOnKill, regen;
        public float crit, critMult = 2, burn, shock, chill, blast, ramHeal, ramBlast, trail, magnet = 1, scrap = 1, slam, thorns, barrier, leech, freeShot, reflex = 1, tire = 1, boostGuard = 1, rage, mineDamage = 1, luck;
        public int flail, xray, scope, mirror, mines, extraShots, drones, charges, mineCluster, predator, oil, sludge;
        public float sparkDmg, miniReload, airDmg, stuntHeal, highGround, driftGuard;
        /// <summary>Machine gun upgrades (MachineGun.cs): directions, bullets in a fan, cars a bullet goes through, bounces, extra speed when wound up, exploding rounds, heat per bullet.</summary>
        public int mgSides, mgFan, mgPierce, mgBounce, mgBoom; public float mgSpin, mgHeat = 1;
        /// <summary>Cards that tie builds together (Builds.cs), and how many cards of each build are fitted.</summary>
        public float heatDmg, deadWeight, slingshot, diveBomb, chem, lastRound, critHeal; public int[] kin = new int[BuildSet.Kinds];
        /// <summary>What bad parts do (BadParts.cs): steering pull, grip kept, armor lost per second, a gang that hears you coming, and artillery that finds you.</summary>
        public float bent, grip = 1, bleed; public bool loud, tracked;
        /// <summary>A Targeting or X-ray Scope: the roof gun gets the targeting screen and lock-on.</summary>
        public bool Scoped { get { return scope > 0 || xray > 0; } }
    }

    public class Upgrade
    {
        public string id, name, text; public Rarity rarity; public int max = 3; public Action<Mods> apply;
        static Upgrade U(Rarity r, string id, string name, string text, Action<Mods> a, int max = 3) { return new Upgrade { rarity = r, id = id, name = name, text = text, apply = a, max = max }; }
        /// <summary>What a second copy does, when that is more than the same again. A car that has the first copy is offered the next one more often.</summary>
        public string next; public string TextAt(int owned) { return owned > 0 && next != null ? next : text; }
        static Upgrade Step(Rarity r, string id, string name, string text, string next, Action<Mods> a) { var u = U(r, id, name, text, a, 2); u.next = next; return u; }
        const Rarity C = Rarity.Common, R = Rarity.Rare, E = Rarity.Epic;

        public static readonly Upgrade[] All =
        {
            U(C, "plate", "BOILERPLATE", "+20% armor", m => m.armor += .2f, 5), U(C, "hot", "HOT LOADS", "+25% machine gun damage", m => m.mg += .25f, 5), U(C, "iron", "BIG IRON", "+20% weapon damage", m => m.special += .2f, 5),
            U(C, "hands", "QUICK HANDS", "Weapons recharge 25% faster", m => m.recharge += .25f, 4), U(C, "ram", "BATTERING RAM", "+40% ramming damage", m => m.ram += .4f, 4), U(C, "nitro", "NITROUS", "Turbo refills 75% faster", m => m.turbo += .75f),
            U(C, "tune", "TUNED ENGINE", "+10% top speed and acceleration", m => { m.speed += .1f; m.accel += .1f; }), U(C, "spall", "SPALL LINER", "Take 10% less damage", m => m.taken *= .9f, 4), U(C, "mines", "MINE LAYER", "+2 mines every fight", m => m.mines += 2),
            U(C, "scope", "IRON SIGHTS", "+10% chance to deal double damage", m => m.crit += .1f, 5), U(C, "magnet", "JUNK MAGNET", "Pull scrap from twice as far, +15% scrap", m => { m.magnet += 1; m.scrap += .15f; }, 2), U(C, "weld", "FIELD WELDS", "Repair 5 armor per kill", m => m.healOnKill += 5, 4),
            U(R, "tracer", "INCENDIARY ROUNDS", "Machine gun has a 12% chance to set rivals on fire", m => m.burn += .12f), U(R, "shock", "ARC CAPACITOR", "Machine gun hits can jump lightning to 3 rivals", m => m.shock += .09f), U(R, "chill", "TIRE SPIKES", "Machine gun hits slow rivals", m => m.chill += .05f, 2),
            U(R, "barrels", "EXTRA BARRELS", "Multi-shot weapons fire more rounds", m => m.extraShots += 1), U(R, "trail", "SCORCHED TIRES", "Turbo leaves a trail of fire", m => m.trail += 1, 2), U(R, "oil", "OIL SLICK", "Press Q (left bumper) to pour oil that rivals slide on. Press T (click the left stick) to set it on fire", m => m.oil += 1, 2), U(R, "sludge", "TOXIC SLUDGE", "Press Q (left bumper) to pour sludge that poisons rivals. Mixes with Oil Slick", m => m.sludge += 1, 2),
            U(R, "blast", "VOLATILE WRECKS", "Rivals explode when wrecked, hurting others", m => m.blast += 26),
            U(R, "slam", "SUSPENSION BOMB", "Landing from a jump sends out a shockwave", m => m.slam += 30), U(R, "rhino", "RHINO PLATING", "Take 45% less damage during turbo", m => m.boostGuard *= .55f, 2), U(R, "eater", "CAR EATER", "Ramming repairs 4 armor", m => m.ramHeal += 4), U(R, "barrier", "SHIELD CELL", "A 40-point shield that recharges out of combat", m => m.barrier += 40),
            U(R, "weldr", "SELF-WELDER", "Repair 1.5 armor per second when out of combat", m => m.regen += 1.5f, 2), U(R, "cluster", "CLUSTER MINES", "Mines burst into 3 bomblets, +40% mine damage", m => { m.mineCluster += 3; m.mineDamage += .4f; }, 2), U(R, "spare", "SPARE MAGAZINE", "Every weapon holds one more charge", m => m.charges += 1, 2), U(R, "dozer", "BLAST PLOW", "Ramming sets off an explosion", m => m.ramBlast += 22), U(R, "spite", "SPITE SPIKES", "Rivals that ram you take the damage back", m => m.thorns += 1, 2),
            Step(R, "rear", "REAR GUNNER", "Your machine gun also fires behind you. Take it twice for all 4 directions", "Your machine gun fires in all 4 directions", m => m.mgSides += 1),
            Step(R, "fan", "SCATTER SHOT", "Machine gun fires 3 weaker bullets in a fan", "Machine gun fires 5 weaker bullets in a wider fan", m => m.mgFan += 1),
            Step(R, "rico", "RICOCHET ROUNDS", "Machine gun bullets bounce off walls toward the nearest rival", "Machine gun bullets bounce twice", m => m.mgBounce += 1),
            Step(R, "pierce", "PUNCH-THROUGH", "Machine gun bullets go through a car and hit what is behind it", "Machine gun bullets go through 3 cars", m => m.mgPierce += 1),
            Step(R, "gatling", "GATLING MOTOR", "Hold the trigger and your machine gun speeds up, to 75% faster", "Your machine gun speeds up to 150% faster", m => m.mgSpin += .75f),
            Step(E, "tips", "EXPLOSIVE TIPS", "Every 12th machine gun shot explodes", "Every 7th machine gun shot explodes", m => m.mgBoom += 1),
            U(C, "cold", "COLD BARRELS", "Machine gun heats up 25% slower", m => m.mgHeat *= .75f, 2),
            U(R, "redhot", "RED HOT", "Machine gun does up to 40% more damage the hotter it gets", m => m.heatDmg += .4f, 2),
            U(R, "weight", "DEAD WEIGHT", "Bonus armor from your upgrades also adds to ramming and flail damage", m => m.deadWeight += 1, 2),
            U(R, "sling", "SLINGSHOT", "Ramming does 60% more damage during a drift boost", m => m.slingshot += .6f, 2),
            U(R, "dive", "DIVE BOMB", "Ramming and flail hits in the air or just after landing do 75% more damage", m => m.diveBomb += .75f, 2),
            U(R, "chem", "BAD CHEMISTRY", "Rivals that are burning and poisoned take double damage from both", m => m.chem += 1, 1),
            U(R, "last", "LAST ROUND", "The last charge in a roof gun does 50% more damage", m => m.lastRound += .5f, 2),
            U(R, "adren", "ADRENALINE", "Double-damage hits repair 2 armor, up to twice a second", m => m.critHeal += 2, 2),
            U(C, "mirror", "REARVIEW CAM", "Live rear view on your screen, with a warning before anyone rams you", m => m.mirror += 1, 1),
            U(R, "tscope", "TARGETING SCOPE", "Your roof gun gets a green targeting screen that locks homing weapons onto rivals in sight", m => m.scope += 1, 1),
            U(R, "xray", "X-RAY SCOPE", "Your roof gun gets a blue night-vision scope that locks on and sees rival cars through walls", m => m.xray += 1, 1),
            U(R, "flail", "WRECKING FLAIL", "Tow a spiked ball on a chain. Whip it into rivals: the faster it swings, the harder it hits. A second copy tows a second ball", m => m.flail += 1, 2),
            U(R, "sparks", "SPARK GRINDER", "Drift sparks grind rivals near your back wheels; orange and red sparks set them alight", m => m.sparkDmg += 7, 2),
            U(R, "loader", "BOOST LOADER", "Every drift boost reloads part of a charge in the gun you have out (more for orange and red)", m => m.miniReload += .15f, 2),
            U(C, "hang", "HANG TIME", "+35% damage while your wheels are off the ground", m => m.airDmg += .35f, 2),
            U(C, "stunt", "STUNT CREDIT", "Landing a flip trick repairs 8 armor and adds 20 turbo", m => m.stuntHeal += 8, 2),
            U(C, "high", "HIGH GROUND", "+25% damage to rivals at least 2.5 m below you", m => m.highGround += .25f, 2),
            U(C, "drifts", "DRIFT GUARD", "Take 30% less damage while drifting", m => m.driftGuard = Mathf.Min(.6f, m.driftGuard + .3f), 2),
            U(R, "predator", "PREDATOR MISSILE", "Once per fight, press G (D-pad down) to fly a missile down from high above: steer it onto rivals, boost to dive. Your car coasts with nobody at the wheel meanwhile", m => m.predator += 1, 1),
            U(R, "runflat", "RUN-FLATS", "Tires take 80% more punishment, and bare rims slow you less", m => m.tire += .8f, 2),
            U(R, "reflex", "QUICK REFLEXES", "Slow motion lasts 50% longer, and close calls repair 10 armor", m => m.reflex += .5f, 2),
            U(E, "drone", "GUN DRONE", "A drone orbits your car and shoots rivals", m => m.drones += 1), U(E, "echo", "ECHO CHAMBER", "30% chance a weapon fires without using a charge", m => m.freeShot += .3f, 2), U(E, "leech", "OIL LEECH", "Repair 3% of all damage you deal", m => m.leech += .03f, 2), U(E, "rage", "REDLINE", "Deal up to 80% more damage as armor drops", m => m.rage += .8f, 2),
            U(E, "glass", "GLASS CHASSIS", "+60% damage, but 25% less armor", m => { m.damage += .6f; m.armor *= .75f; }, 2), U(E, "exec", "KILL SHOT", "+20% double damage chance, doubles become triples", m => { m.crit += .2f; m.critMult += 1; }, 1), U(E, "titan", "TITAN FRAME", "+50% armor and ramming, 8% slower", m => { m.armor += .5f; m.ram += .5f; m.speed -= .08f; }, 2),
        };
        /// <summary>Cards that join the pool once their milestone is reached (Loot, kind Card, same order).</summary>
        public static readonly Upgrade[] Earned =
        {
            U(C, "tank", "FULL TANK", "Turbo refills 50% faster, +5% top speed", m => { m.turbo += .5f; m.speed += .05f; }, 2),
            U(R, "brick", "BRICK WALL", "+20% armor, and rivals that ram you take some of it back", m => { m.armor += .2f; m.thorns += .5f; }, 2),
            U(R, "cuts", "CLEAN CUTS", "+15% weapon damage and +10% chance to deal double damage", m => { m.special += .15f; m.crit += .1f; }, 2),
            U(R, "lucky", "LUCKY NUT", "Better upgrades turn up more often, +20% scrap", m => { m.luck += .1f; m.scrap += .2f; }, 2),
            U(E, "war", "WAR MACHINE", "A gun drone, and every weapon holds one more charge", m => { m.drones += 1; m.charges += 1; }, 1),
            U(E, "core", "MELTER CORE", "Machine gun has a 20% chance to set rivals on fire, turbo leaves a trail of fire, and wrecks explode", m => { m.burn += .2f; m.trail += 1; m.blast += 20; }, 1),
        };
        /// <summary>Everything that can be offered. Daily runs leave earned cards out, so the road is the same for everyone.</summary>
        public static Upgrade[] Pool(bool daily)
        {
            if (daily) return All; var l = new List<Upgrade>(All); for (int i = 0; i < Earned.Length; i++) { var k = Loot.Find(LootKind.Card, i); if (k != null && k.Done) l.Add(Earned[i]); } return l.ToArray();
        }
        public static Upgrade Get(string id) { foreach (var u in All) if (u.id == id) return u; foreach (var u in Earned) if (u.id == id) return u; return All[0]; }
        public static Color Tint(Rarity r) { return District.Rgb(r == Rarity.Common ? 0xABC3D6 : r == Rarity.Rare ? 0x50B5FF : 0xFFAE39); }
    }

    public enum NodeType { Fight, Elite, Event, Shop, Repair, Crate, Boss, Range, Market, Convoy }
    public class MapNode { public int row, col; public NodeType type; /* an unknown stop that turned out to be a trap */ public bool ambush; public List<int> next = new List<int>(); }

    /// <summary>A reward card: either an upgrade, or a weapon to add or level up.</summary>
    public class Offer
    {
        public Upgrade up; public int weapon = -1; public int price; /* bolted to it, at the black market */ public BadPart bad;
        public Rarity Rarity { get { return up != null ? up.rarity : Rarity.Rare; } }
        public string Name { get { return up != null ? up.name : GameTuning.I.weapons[weapon].name; } }
        public string Text(RunState r) { return bad == null ? Plain(r) : Plain(r).TrimEnd('.') + "\n<color=#FF6A4A>PLUS " + bad.name + ": " + bad.text + "</color>"; }
        string Plain(RunState r) { if (up != null) return up.TextAt(r != null ? r.Count(up.id) : 0); int l = r.weapons[weapon]; return l == 0 ? "New weapon. " + GameTuning.I.weapons[weapon].blurb + "." : "Level " + l + " to " + (l + 1) + ": +35% damage" + (weapon == (int)WeaponId.Railgun ? (Vehicle.RailShots(l + 1) > Vehicle.RailShots(l) ? ", holds " + Vehicle.RailShots(l + 1) + " shots" : "") : l == 1 ? ", +1 charge" : "") + "."; }
        public string Tag(RunState r) { if (up == null) return r.weapons[weapon] == 0 ? "WEAPON" : "WEAPON UPGRADE"; int n = r.Count(up.id); return up.rarity.ToString().ToUpper() + (n > 0 ? "   ·   OWNED x" + n : ""); }
    }

    /// <summary>One run. Plain serialisable data, saved every time the map opens.</summary>
    [Serializable]
    public partial class RunState
    {
        public const int Acts = 3, Rows = 10, Cols = 5, MaxWeapons = 3;
        /// <summary>How much harder an act gets from its first stop to its boss, in steps. The road was once 7 stops long; it has more stops now, but the same climb.</summary>
        public const int Span = 7;
        /// <summary>How long the road was when this run was saved. 0: before it was written down, so 7.</summary>
        public int rows; public List<string> curses = new List<string>();
        public int coop, seed, car, paint, heat, act, row = -1, col = 2, scrap, kills, fights, rerolls; public float hp = 1, time; public bool daily, bet, vale, valeSeen, finale; public List<string> ups = new List<string>(); public int[] weapons = new int[GameTuning.Guns]; public List<int> path = new List<int>(); public List<int> seen = new List<int>();

        /// <summary>Which boss is next: one per act, then the mech once all three are wrecked (finale).</summary>
        public int Boss { get { return finale ? Acts : act; } }
        public int Depth { get { return act * Span + Mathf.RoundToInt(Mathf.Max(0, row) * (Span - 1f) / (Rows - 1)); } }
        public int Count(string id) { int n = 0; foreach (var u in ups) if (u == id) n++; if (Net.Crew && GameManager.I && GameManager.I.run == this) n += Net.CrewHas(id); return n; }
        public int WeaponCount { get { int n = 0; foreach (int l in weapons) if (l > 0) n++; return n; } }
        public Mods Build() { var m = new Mods(); foreach (var u in ups) Upgrade.Get(u).apply(m); foreach (var c in curses) { var b = BadPart.Get(c); if (b != null) b.apply(m); } foreach (var s in BuildSet.All) m.kin[(int)s.kin] = s.Count(this); if (coop == 0 && GameTuning.I.vehicles[car].perk == "rich") m.scrap += .3f; m.speed = Mathf.Max(.6f, m.speed); return m; }
        public float MaxHealth { get { return (coop > 0 ? Coop.VanDef.armor : GameTuning.I.vehicles[car].armor) * GameTuning.I.armorScale * Build().armor; } }
        public System.Random Rng(int salt) { unchecked { int h = seed; h = h * 486187739 + act; h = h * 486187739 + row * 7 + col; h = h * 486187739 + salt + (finale ? 7777 : 0); h ^= h >> 13; h *= 1540483477; h ^= h >> 15; return new System.Random(h); } }

        /// <summary>Armor is stored as a fraction, so adding maximum armor also adds that much current armor.</summary>
        /// <summary>One random upgrade at the given rarity luck, never one already at its max copies. Null if nothing is left to give.</summary>
        public Offer Prize(float luck, int salt = 4343) { foreach (var o in Offers(6, salt, luck)) if (o.up != null) return o;
            // the roll found nothing at the rarity it wanted (late in a big run): any upgrade that still has room, best rarity first
            var left = new List<Upgrade>(); foreach (var u in Upgrade.Pool(daily)) if (Count(u.id) < u.max) left.Add(u); if (left.Count == 0) return null; var best = left[0].rarity; foreach (var u in left) if (u.rarity > best) best = u.rarity; left.RemoveAll(u => u.rarity != best); return new Offer { up = left[Rng(salt + 1).Next(left.Count)] }; }
        public void Take(Offer o) { if (o.up != null) ups.Add(o.up.id); else weapons[o.weapon]++; AddBad(o.bad); }
        public void Heal(float f) { hp = Mathf.Clamp(hp + f, .05f, 1); for (float k = f; k > .05f; k -= .12f) panels &= panels - 1; }
        /// <summary>Damage carried between fights, one bit per tire or body panel.</summary>
        public int flats, panels; public int FlatCount { get { int n = 0; for (int m = flats; m != 0; m &= m - 1) n++; return n; } }

        public List<Offer> Offers(int count, int salt, float luck, bool weaponFirst = false)
        {
            var r = Rng(salt + Net.Me * 7919); var l = new List<Offer>(); luck += Build().luck; var pool = Upgrade.Pool(daily); var steps = new List<Upgrade>(); foreach (var u in pool) if (u.next != null && ups.Contains(u.id) && Count(u.id) < u.max) steps.Add(u);
            for (int guard = 0; l.Count < count && guard < 400; guard++)
            {
                Offer o; if (weaponFirst && l.Count == 0 || r.NextDouble() < .17)
                {
                    int w = Gun(r); if (weapons[w] >= 4 || weapons[w] == 0 && WeaponCount >= MaxWeapons) continue; o = new Offer { weapon = w };
                }
                else if (steps.Count > 0 && r.NextDouble() < .06) o = new Offer { up = steps[r.Next(steps.Count)] }; // finish what you started
                else if (r.NextDouble() < BuildSet.Lean && BuildSet.Pick(this, r) is BuildSet set)
                {   /* a card from a build that is under way, at the usual odds for rare and epic */
                    var want = Roll(r, luck); var fit = new List<Upgrade>(); foreach (var u in pool) if (u.rarity == want && set.Has(u.id) && Count(u.id) < u.max) fit.Add(u); if (fit.Count == 0) continue; o = new Offer { up = fit[r.Next(fit.Count)] };
                }
                else
                {
                    var want = Roll(r, luck); var u = pool[r.Next(pool.Length)]; if (u.rarity != want || Count(u.id) >= u.max) { if (guard < 300) { guard++; } if (u.rarity != want || Count(u.id) >= u.max) continue; } o = new Offer { up = u };
                }
                bool dup = false; foreach (var q in l) if (q.up == o.up && q.weapon == o.weapon) dup = true; if (dup) continue;
                o.price = Mathf.RoundToInt((o.up == null ? 70 : o.up.rarity == Rarity.Common ? 40 : o.up.rarity == Rarity.Rare ? 70 : 120) * (1 + act * .25f) * (.9f + (float)r.NextDouble() * .25f)); l.Add(o);
            }
            return l;
        }

        Rarity Roll(System.Random r, float luck) { double x = r.NextDouble() + luck; return x > 1.03 - act * .03 ? Rarity.Epic : x > .68 - act * .05 ? Rarity.Rare : Rarity.Common; }
        static bool Below(MapNode[,] g, int y, int c, NodeType t) { for (int k = 0; k < Cols; k++) { var n = g[y - 1, k]; if (n != null && n.type == t && n.next.Contains(c)) return true; } return false; }

        /// <summary>Layered map: five paths walk upward and never cross, then node types are dealt out.</summary>
        public MapNode[,] Map()
        {
            int keepR = row, keepC = col; row = 0; col = 0; var r = Rng(9001); row = keepR; col = keepC; var g = new MapNode[Rows, Cols];
            for (int p = 0; p < 5; p++)
            {
                int c = p < 3 ? p * 2 : r.Next(Cols);
                for (int y = 0; y < Rows - 1; y++)
                {
                    if (g[y, c] == null) g[y, c] = new MapNode { row = y, col = c }; int n = y == Rows - 2 ? 2 : Mathf.Clamp(c + r.Next(-1, 2), 0, Cols - 1);
                    if (y < Rows - 2 && n != c && g[y, n] != null && g[y, n].next.Contains(c)) n = c; if (!g[y, c].next.Contains(n)) g[y, c].next.Add(n); c = n;
                }
            }
            g[Rows - 1, 2] = new MapNode { row = Rows - 1, col = 2, type = NodeType.Boss };
            for (int y = 0; y < Rows - 1; y++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    if (g[y, c] == null) continue; double x = r.NextDouble(); NodeType t;
                    if (y == 0) t = NodeType.Fight; else if (y == Rows - 2) t = c % 2 == 0 ? NodeType.Repair : NodeType.Shop;
                    else t = x < .41 ? NodeType.Fight : x < .55 ? (y >= 2 && !Below(g, y, c, NodeType.Elite) ? NodeType.Elite : NodeType.Fight) : x < .77 ? NodeType.Event : x < .85 ? NodeType.Shop : x < .92 ? (y >= 2 && !Below(g, y, c, NodeType.Convoy) ? NodeType.Convoy : NodeType.Fight) : x < .96 ? (y >= 2 ? NodeType.Market : NodeType.Event) : NodeType.Crate; g[y, c].type = t;
                }
            }
            // every act has at least one convoy and one black market, swapped in for ordinary fights
            var rs = Rng(4343); foreach (var want in new[] { NodeType.Convoy, NodeType.Market }) { var fights = new List<MapNode>(); bool has = false; for (int y = 1; y < Rows - 2; y++) for (int c = 0; c < Cols; c++) if (g[y, c] != null) { has |= g[y, c].type == want; if (y >= 2 && g[y, c].type == NodeType.Fight) fights.Add(g[y, c]); } if (!has && fights.Count > 0) fights[rs.Next(fights.Count)].type = want; }
            // at most one target range per act, swapped in for an ordinary fight in the middle rows
            var rr = Rng(4242); if (rr.NextDouble() < GameTuning.I.rangeChance) { var fights = new List<MapNode>(); for (int y = 1; y < Rows - 2; y++) for (int c = 0; c < Cols; c++) if (g[y, c] != null && g[y, c].type == NodeType.Fight) fights.Add(g[y, c]); if (fights.Count > 0) fights[rr.Next(fights.Count)].type = NodeType.Range; }
            return g;
        }

        public void Save() { if (Net.On || coop > 0 || Coop.Starting) return; rows = Rows; PlayerPrefs.SetString("run", JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
        public static RunState Load() { var s = PlayerPrefs.GetString("run", ""); if (s.Length < 5) return null; try { var r = JsonUtility.FromJson<RunState>(s); return r == null || r.weapons == null || r.weapons.Length < 6 ? null : r.Fit(); } catch { return null; } }
        /// <summary>Runs saved before the new guns existed have a shorter list.</summary>
        RunState Fit() { if (weapons.Length < GameTuning.Guns) Array.Resize(ref weapons, GameTuning.Guns); if (curses == null) curses = new List<string>(); Stretch(rows == 0 ? 7 : rows); return this; }
        /// <summary>A run saved when the road had another length: put the car at the same share of the way, on the nearest stop of the new map, with a road behind it that leads there.</summary>
        void Stretch(int was)
        {
            rows = Rows; if (was == Rows || was < 3) return; if (finale) { row = Rows - 1; col = 2; path.Clear(); return; } if (row < 0) { path.Clear(); return; }
            int to = row >= was - 2 ? Rows - 2 : Mathf.Clamp(Mathf.RoundToInt(row * (Rows - 1f) / (was - 1)), 0, Rows - 3); var g = Map(); int c = -1; for (int k = 0; k < Cols; k++) if (g[to, k] != null && (c < 0 || Mathf.Abs(k - col) < Mathf.Abs(c - col))) c = k;
            row = to; col = c; path.Clear(); path.Add(c); for (int y = to - 1; y >= 0; y--) { int from = -1; for (int k = 0; k < Cols; k++) if (g[y, k] != null && g[y, k].next.Contains(c) && (from < 0 || Mathf.Abs(k - c) < Mathf.Abs(from - c))) from = k; c = from; path.Insert(0, c); }
        }
        /// <summary>The furthest anyone has come, counted in stops of today's road. Records from the shorter road are converted.</summary>
        public static int Best { get { int old = PlayerPrefs.GetInt("best", 0); return Mathf.Max(PlayerPrefs.GetInt("best_stop", 0), old / 7 * Rows + Mathf.RoundToInt(old % 7 * (Rows - 1) / 6f)); } }
        /// <summary>A random gun to offer. Unlocked ones turn up twice as often; daily runs stay the same for everyone.</summary>
        public int Gun(System.Random r) { if (daily) return r.Next(GameTuning.Base); var x = Career.Exotics(); int i = r.Next(GameTuning.Base + x.Count * 2); return i < GameTuning.Base ? i : x[(i - GameTuning.Base) / 2]; }
        public static void Delete() { if (Net.On) return; /* your solo run is safe */ PlayerPrefs.DeleteKey("run"); PlayerPrefs.Save(); }
    }

    public class Choice { public string label; public Func<RunState, bool> can; public Func<RunState, System.Random, string> act; }
    public partial class RoadEvent
    {
        public string title, text; public Choice[] choices;
        static Choice Ch(string l, Func<RunState, System.Random, string> a, Func<RunState, bool> can = null) { return new Choice { label = l, act = a, can = can }; }
        static string Give(RunState s, System.Random r, Rarity q) { var pool = Upgrade.Pool(s.daily); for (int i = 0; i < 300; i++) { var u = pool[r.Next(pool.Length)]; if (u.rarity == q && s.Count(u.id) < u.max) { int had = s.Count(u.id); s.ups.Add(u.id); return "You got " + u.name + ". " + u.TextAt(had) + "."; } } s.scrap += 60; return "Nothing useful left, so you sold it for 60 scrap."; }

        public static readonly RoadEvent[] All = Join(new[]
        {
            new RoadEvent { title = "STRANDED HAULER", text = "A cargo truck sits jackknifed across the road. The driver waves you down. Its trailer is still full.", choices = new[] {
                Ch("Tow him out. Lose 30 scrap, he'll owe you.", (s, r) => { s.scrap -= 30; return Give(s, r, Rarity.Rare); }, s => s.scrap >= 30), Ch("Rob him. He's armed: lose 12% armor.", (s, r) => { s.Heal(-.12f); s.scrap += 70; return "He got three shots off. You got 70 scrap."; }), Ch("Drive past.", (s, r) => "You keep your eyes on the road.") } },
            new RoadEvent { title = "BACK-ALLEY MECHANIC", text = "\"Give me something off that car,\" she says, \"and I'll bolt on something better. No refunds.\"", choices = new[] {
                Ch("Trade a random upgrade for a better one.", (s, r) => { int i = r.Next(s.ups.Count); var u = Upgrade.Get(s.ups[i]); s.ups.RemoveAt(i); return "She pulls off " + u.name + ". " + Give(s, r, u.rarity == Rarity.Common ? Rarity.Rare : Rarity.Epic); }, s => s.ups.Count > 0), Ch("Pay 25 scrap for a patch job. Repair 20%.", (s, r) => { s.scrap -= 25; s.Heal(.2f); return "Ugly, but it holds."; }, s => s.scrap >= 25), Ch("Leave.", (s, r) => "She shrugs and goes back to welding.") } },
            new RoadEvent { title = "TOLL BOOTH", text = "Somebody built a toll booth out of three buses and a cannon. The sign says forty scrap.", choices = new[] {
                Ch("Pay 40 scrap. They repair 15% as thanks.", (s, r) => { s.scrap -= 40; s.Heal(.15f); return "A receipt, even. Very professional."; }, s => s.scrap >= 40), Ch("Ram straight through. Lose 15% armor.", (s, r) => { s.Heal(-.15f); s.scrap += 55; return "The cash box lands on your hood. +55 scrap."; }) } },
            new RoadEvent { title = "FIGHT PROMOTER", text = "A man in a torn tuxedo leans into your window. \"The crowd wants blood. I can make the next one worth your while.\"", choices = new[] {
                Ch("Take the bet. Next fight is harder, with double scrap.", (s, r) => { s.bet = true; return "\"Beautiful. Break a leg. Ideally somebody else's.\""; }), Ch("Take his tip money instead. +20 scrap.", (s, r) => { s.scrap += 20; return "He looks disappointed in you."; }) } },
            new RoadEvent { title = "WEAPONS CACHE", text = "Behind a collapsed wall you find a crate stenciled PROPERTY OF THE LANDLORD. It's ticking.", choices = new[] {
                Ch("Crack it open. Half the time it blows up for 15% armor.", (s, r) => { bool bad = r.NextDouble() < .5; if (bad) s.Heal(-.15f); for (int i = 0; i < 60; i++) { int w = s.Gun(r); if (s.weapons[w] >= 4 || s.weapons[w] == 0 && s.WeaponCount >= RunState.MaxWeapons) continue; s.weapons[w]++; return (bad ? "It blows up in your face, but " : "The ticking was a wristwatch. ") + GameTuning.I.weapons[w].name + (s.weapons[w] > 1 ? " levels up." : " is yours."); } s.scrap += 80; return "Only spare parts. +80 scrap."; }), Ch("Not a chance.", (s, r) => "It's still ticking as you pull away.") } },
            new RoadEvent { title = "SCRAP SHRINE", text = "Hundreds of hubcaps hang from a dead tree. People leave an offering for luck. The last one left a working engine.", choices = new[] {
                Ch("Offer 50 scrap.", (s, r) => { s.scrap -= 50; return Give(s, r, r.NextDouble() < .35 ? Rarity.Epic : Rarity.Rare); }, s => s.scrap >= 50), Ch("Offer blood. Lose 20% armor.", (s, r) => { s.Heal(-.2f); return Give(s, r, r.NextDouble() < .25 ? Rarity.Epic : Rarity.Rare); }, s => s.hp > .25f), Ch("Take some hubcaps. +25 scrap.", (s, r) => { s.scrap += 25; return "They clink at you accusingly."; }) } },
            new RoadEvent { title = "ABANDONED GARAGE", text = "The lights still work, and so does the lift. You have time to do one thing properly.", choices = new[] {
                Ch("Repair 30% armor.", (s, r) => { s.Heal(.3f); return "Good as almost new."; }), Ch("Strip it for parts. A common upgrade.", (s, r) => Give(s, r, Rarity.Common)), Ch("Sell the lift. +45 scrap.", (s, r) => { s.scrap += 45; return "Somebody is going to be furious."; }) } },
        }, More());
    }

    /// <summary>Gang members. Cost is spent from a fight's threat budget.</summary>
    public class EnemyKind
    {
        public string name; public int car, weapon = -1, minDepth, paint; public float hp, dmg = 1, cost = 1, speed = 1, near = 0; public bool gun, bomb, harpoon; public int heli; public Role role;
        public static readonly EnemyKind[] All =
        {
            new EnemyKind { name = "Scrapper", car = 1, hp = 62, cost = 1, paint = 8, speed = .95f },
            new EnemyKind { name = "Gunner", car = 0, hp = 85, cost = 1.5f, paint = 8, gun = true, near = 14 },
            new EnemyKind { name = "Firecracker", car = 4, hp = 40, cost = 1.4f, paint = 3, bomb = true, minDepth = 2, speed = .92f },
            new EnemyKind { name = "Podder", car = 1, hp = 80, cost = 2, paint = 1, weapon = 1, minDepth = 1, near = 18 },
            new EnemyKind { name = "Shredder", car = 4, hp = 90, cost = 2.2f, paint = 4, weapon = 4, minDepth = 4, near = 20 },
            new EnemyKind { name = "Harpooner", car = 3, hp = 130, cost = 2.4f, paint = 2, harpoon = true, minDepth = 3, near = 22, speed = .95f },
            new EnemyKind { name = "Lobber", car = 3, hp = 150, cost = 2.8f, paint = 8, weapon = 3, minDepth = 5, near = 34 },
            new EnemyKind { name = "Cannoneer", car = 2, hp = 170, cost = 3.2f, paint = 8, weapon = 2, minDepth = 8, near = 32 },
            new EnemyKind { name = "Dune Rat", car = 6, hp = 50, cost = 1.1f, paint = 8, gun = true, minDepth = 1, speed = 1.08f, near = 12 },
            new EnemyKind { name = "Bulldozer", car = 8, hp = 210, cost = 3f, paint = 8, minDepth = 6, speed = .9f },
            new EnemyKind { name = "Chopper", car = 0, hp = 125, cost = 2.8f, paint = 8, heli = 1, minDepth = RunState.Span, near = 25 },
            new EnemyKind { name = "Missile Chopper", car = 0, hp = 165, cost = 3.8f, paint = 8, heli = 2, minDepth = RunState.Span * 2, near = 38 },
            new EnemyKind { name = "Hunter", car = 5, hp = 230, cost = 4, paint = 5, weapon = 5, gun = true, minDepth = 11, near = 28 },
            // the ones with a job (Crafty.cs)
            new EnemyKind { name = "Thief", car = 6, hp = 62, dmg = .45f, cost = 1.7f, paint = 8, role = Role.Thief, minDepth = 2, speed = 1.06f },
            new EnemyKind { name = "Sapper", car = 9, hp = 105, cost = 2.2f, paint = 8, role = Role.Sapper, gun = true, minDepth = 3, speed = 1.04f, near = 16 },
            new EnemyKind { name = "Stalker", car = 7, hp = 115, dmg = 1.35f, cost = 2.4f, paint = 8, role = Role.Stalker, minDepth = 4, speed = 1.04f },
            new EnemyKind { name = "Fixer", car = 3, hp = 125, cost = 2.4f, paint = 8, role = Role.Fixer, minDepth = 5, speed = 1.1f, near = 24 },
            new EnemyKind { name = "Spotter", car = 4, hp = 85, cost = 2.4f, paint = 8, role = Role.Spotter, minDepth = 6, near = 44 },
            new EnemyKind { name = "Aegis", car = 2, hp = 220, cost = 3.4f, paint = 8, role = Role.Aegis, gun = true, minDepth = 9, near = 14 },
        };
        /// <summary>The prize of a convoy. Never picked for an ordinary gang.</summary>
        public static readonly EnemyKind Hauler = new EnemyKind { name = "Hauler", car = 5, hp = 330, cost = 7, paint = 1, role = Role.Hauler, speed = .92f, near = 30 };
        public static readonly string[] Affix = { "ARMORED", "FRENZIED", "BLAZING", "MENDING" };
        public static readonly string[] BossName = { "THE FOREMAN", "THE HARBORMASTER", "THE LANDLORD", "THE MELTER" }; public static readonly int[] BossCar = { 3, 2, 5, 5 }; public static readonly float[] BossHp = { 950, 1700, 2450, 3300 };
    }
}
